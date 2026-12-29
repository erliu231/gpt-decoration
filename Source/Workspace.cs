using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UI=System.Windows.Automation;
using System.IO;
using System.Collections.Generic;
using System.Linq;
partial class Studio{
 [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int i);
 [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int i,int v);
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr hwnd,IntPtr insert,int x,int y,int w,int h,uint flags);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Bounds b);
 [DllImport("user32.dll")]static extern int GetWindowThreadProcessId(IntPtr h,out int pid);
 [StructLayout(LayoutKind.Sequential)]struct Bounds { public int X,Y,R,B; }
 [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,uint cmd);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);


 class DeskSpace {
  public bool SuppressLeft,SuppressRight,Preview;
  public readonly List<Rect> Pictures=new List<Rect>();
  public IntPtr Handle;
  public Bounds Window;
  public int Left,Right,Width,Height,Y;
  public readonly List<Rect>[] Cutouts={new List<Rect>(),new List<Rect>()};
 }

 static Window[] margins=new Window[2];
 static DispatcherTimer deskTimer;
 static bool measuring;
 static DeskSpace lastSpace;
 static long nextMeasure;
 static Stopwatch deskClock=Stopwatch.StartNew();
 static LinearGradientBrush Veil(bool across,params double[] stops){
  var g=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=across?new Point(1,0):new Point(0,1)};
  for(int i=0;i<stops.Length;i+=2)g.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(255*stops[i+1]),255,255,255),stops[i]));
  return g;
 }
 // Detect a viewer even when the chat toolbar and composer are no longer in the tree.
 static bool IsViewer(Bounds frame,UI.ControlType type,Rect r,string cls){
  if(r.IsEmpty||r.Width<2||r.Height<2)return false;
  double w=frame.R-frame.X,h=frame.B-frame.Y;
  Rect inFrame=Rect.Intersect(new Rect(frame.X,frame.Y,w,h),r);
  if(inFrame.IsEmpty)return false;
  if(type==UI.ControlType.Window)return inFrame.Width>=.80*w&&inFrame.Height>=.76*h;
  if(type!=UI.ControlType.Image)return false;
  return (cls??"").IndexOf("ZoomableImage",StringComparison.OrdinalIgnoreCase)>=0||
    (inFrame.Width>=.79*w&&inFrame.Height>=.61*h);
 }
 static DeskSpace ViewerSpace(IntPtr handle,Bounds frame){
  return new DeskSpace{Handle=handle,Window=frame,Preview=true,SuppressLeft=true,SuppressRight=true};
 }
 // Only use UI metadata. Do not inspect messages, picture data, names or input values.
 static DeskSpace MeasureArt(IntPtr handle){
  try{
   int pid;GetWindowThreadProcessId(handle,out pid);
   using(var p=Process.GetProcessById(pid)){
    if(!p.ProcessName.Equals("ChatGPT",StringComparison.OrdinalIgnoreCase)||!p.MainModule.FileName.Contains(@"\OpenAI.Codex_"))return null;
   }
   Bounds frame;if(!GetWindowRect(handle,out frame)||frame.R-frame.X<1100||frame.B-frame.Y<580)return null;
   var root=UI.AutomationElement.FromHandle(handle);
   var props=new UI.CacheRequest{AutomationElementMode=UI.AutomationElementMode.None,TreeScope=UI.TreeScope.Element};
   props.Add(UI.AutomationElement.ProcessIdProperty);props.Add(UI.AutomationElement.ControlTypeProperty);props.Add(UI.AutomationElement.BoundingRectangleProperty);
   props.Add(UI.AutomationElement.ClassNameProperty);props.Add(UI.AutomationElement.IsOffscreenProperty);
   var wanted=new[]{UI.ControlType.ToolBar,UI.ControlType.Edit,UI.ControlType.Menu,UI.ControlType.Window,UI.ControlType.List,UI.ControlType.Table,UI.ControlType.Image};
   UI.AutomationElementCollection matches;
   using(props.Activate())matches=root.FindAll(UI.TreeScope.Descendants,new UI.OrCondition(wanted.Select(t=>(UI.Condition)new UI.PropertyCondition(UI.AutomationElement.ControlTypeProperty,t)).ToArray()));
   Rect bar=Rect.Empty,box=Rect.Empty;
   var content=new List<Rect>();var popups=new List<Rect>();var pictures=new List<Rect>();
   foreach(UI.AutomationElement el in matches){
    var c=el.Cached;
    // The artwork belongs to the ChatGPT window, so UIA also lists it among the descendants.
    if(c.ProcessId!=pid)continue;
    Rect r=c.BoundingRectangle;
    if(r.IsEmpty||r.Width<2||r.Height<2||r.Top>frame.B||r.Bottom<frame.Y)continue;
    if(!c.IsOffscreen&&(c.ControlType==UI.ControlType.Window||c.ControlType==UI.ControlType.Image)){
     if(IsViewer(frame,c.ControlType,r,c.ClassName))return ViewerSpace(handle,frame);
     if(c.ControlType==UI.ControlType.Image&&r.Width>=60&&r.Height>=54)pictures.Add(r);
    }
    if(c.ControlType==UI.ControlType.Window||c.ControlType==UI.ControlType.Menu)popups.Add(r);
    if(c.ControlType==UI.ControlType.ToolBar&&r.Top<frame.Y+190&&r.Width>850&&r.Height>25&&r.Height<140&&(bar.IsEmpty||r.Width>bar.Width))bar=r;
    if(c.ControlType==UI.ControlType.Edit&&r.Width>530&&r.Bottom>frame.B-320&&r.Height<660&&(box.IsEmpty||r.Bottom>box.Bottom))box=r;
    if((c.ControlType==UI.ControlType.List||c.ControlType==UI.ControlType.Table||c.ControlType==UI.ControlType.Image)&&r.Width>200)content.Add(r);
   }
   var result=PlanSpace(handle,frame,bar,box,content.Concat(popups));
   if(result!=null&&!bar.IsEmpty){
    var visible=new Rect(bar.Left,bar.Bottom,bar.Width,Math.Max(0,frame.B-bar.Bottom));
    foreach(var r in pictures){
     var hit=Rect.Intersect(r,visible);
     if(!hit.IsEmpty&&hit.Width>=24&&hit.Height>=20)result.Pictures.Add(hit);
    }
   }
   return result;
  }catch{return null;}
 }
 static DeskSpace PlanSpace(IntPtr handle,Bounds frame,Rect bar,Rect box,IEnumerable<Rect> obstacles){
   if(box.IsEmpty||bar.IsEmpty||bar.Left>box.Left||bar.Right<box.Right)return null;
   double scale=Math.Max(1,Math.Min(2.75,bar.Height/46));
   double left=bar.Left+63*scale,right=bar.Right-22*scale;
   double colL=box.Left-35*scale,colR=box.Right+35*scale;

   double height=frame.B-bar.Bottom-34*scale, y=bar.Bottom+12*scale;
   double w=Math.Min(Math.Min(colL-left,right-colR),height/3);
   if(w<118*scale)return new DeskSpace{Handle=handle,Window=frame,SuppressLeft=true,SuppressRight=true};
   var space=new DeskSpace{Window=frame,Handle=handle,Left=(int)(left+(colL-left-w)*.5),Right=(int)(colR+(right-colR-w)*.5),Width=(int)w,Height=(int)(3*w),Y=(int)(y+(height-3*w)*.52)};
   var artL=new Rect(space.Left,space.Y,space.Width,space.Height);
   var artR=new Rect(space.Right,space.Y,space.Width,space.Height);
   // Subtract the occupied area instead of toggling the entire pair for a popup.
   foreach(var obstacle in obstacles){
    var r=obstacle;
    r.Inflate(3*scale,3*scale);
    for(int side=0;side<2;side++){
     var rect=side==0?artL:artR;
     Rect cut=Rect.Intersect(r,rect);
     if(cut.IsEmpty||cut.Width<1||cut.Height<1)continue;
     if(cut.Contains(rect)){
      if(side==0)space.SuppressLeft=true;else space.SuppressRight=true;
     }else{
      cut.Offset(-rect.X,-rect.Y);
      space.Cutouts[side].Add(cut);
     }
    }
   }
   return space;
 }
}
