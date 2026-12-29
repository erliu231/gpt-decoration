using System;
using System.Windows;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using UI=System.Windows.Automation;

partial class Studio {
 // A temporary press guard covers the animation between thumbnail and viewer.
 // A confirmed viewer wins over every stale normal layout. Only a new, valid
 // conversation layout can release it, never a failed accessibility request.
 sealed class PictureGuard {
  public int Revision {get;private set;}
  public bool Waiting {get;private set;}
  bool pressed,confirmed;
  long earliest;
  public void Clear(){
   Revision++;pressed=confirmed=Waiting=false;earliest=0;
  }
  public void Press(){
   Revision++;pressed=Waiting=true;confirmed=false;earliest=0;
  }
  public void Release(long now){
   if(!pressed)return;
   pressed=false;earliest=now+430;Revision++;
  }
  public bool Accept(DeskSpace sample,long now){
   if(sample!=null&&sample.Preview){
    confirmed=Waiting=true;pressed=false;return false;
   }
   if(!Waiting)return true;
   if(sample==null||pressed||(!confirmed&&now<earliest))return false;
   Waiting=confirmed=false;return true;
  }
 }
 static readonly PictureGuard viewerGuard=new PictureGuard();
 [StructLayout(LayoutKind.Sequential)]struct DesktopPoint {public int X,Y;}
 [DllImport("user32.dll")]static extern bool GetCursorPos(out DesktopPoint pt);
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int button);
 [DllImport("user32.dll")]static extern int GetSystemMetrics(int index);
 delegate void FocusNotice(IntPtr hook,uint what,IntPtr window,int obj,int child,uint thread,uint time);
 [DllImport("user32.dll")]static extern IntPtr SetWinEventHook(uint from,uint to,IntPtr library,FocusNotice callback,uint pid,uint thread,uint flags);
 [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr hook);
 static readonly FocusNotice previewCallback=OnPreviewNotice;
 static IntPtr focusWatch,dialogWatch,foregroundWatch;
 static DispatcherTimer pressTimer;
 static bool wasDown,watchingPress;
 static long fastUntil;
 static void StopPreviewWatch(){
  if(pressTimer!=null)pressTimer.Stop();
  if(focusWatch!=IntPtr.Zero)UnhookWinEvent(focusWatch);
  if(dialogWatch!=IntPtr.Zero)UnhookWinEvent(dialogWatch);
  if(foregroundWatch!=IntPtr.Zero)UnhookWinEvent(foregroundWatch);
  focusWatch=dialogWatch=foregroundWatch=IntPtr.Zero;
  viewerGuard.Clear();watchingPress=wasDown=false;fastUntil=0;
 }
 static void StartPreviewWatch(IntPtr handle){
  if(check||handle==IntPtr.Zero)return;
  int pid;GetWindowThreadProcessId(handle,out pid);
  if(pid<=0||pid==accessoryPid)return;
  // Out-of-context, scoped to this one ChatGPT process; no input interception.
  focusWatch=SetWinEventHook(0x8005,0x8005,IntPtr.Zero,previewCallback,(uint)pid,0,2);
  dialogWatch=SetWinEventHook(0x0010,0x0011,IntPtr.Zero,previewCallback,(uint)pid,0,2);
  foregroundWatch=SetWinEventHook(0x0003,0x0003,IntPtr.Zero,previewCallback,(uint)pid,0,2);
  if(pressTimer==null){
   pressTimer=new DispatcherTimer(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(12)};
   pressTimer.Tick+=CheckPicturePress;
  }
 }
 static void RefreshPressWatch(){
  if(pressTimer==null)return;
  bool watching=watchingPress||(lastSpace!=null&&!lastSpace.Preview&&lastSpace.Pictures.Count>0&&
   (!lastSpace.SuppressLeft||!lastSpace.SuppressRight));
  if(watching&&opts.Art&&!playing&&!exiting&&currentOwner==GetForegroundWindow())pressTimer.Start();
  else {pressTimer.Stop();wasDown=false;}
 }
 static void OnPreviewNotice(IntPtr hook,uint what,IntPtr h,int obj,int child,uint thread,uint time){
  if(exiting||playing||!opts.Art||currentOwner==IntPtr.Zero||GetForegroundWindow()!=currentOwner)return;
  if(hook!=focusWatch&&hook!=dialogWatch&&hook!=foregroundWatch)return;
  // No UIA calls inside an accessibility callback. Coalesce focus changes.
  fastUntil=deskClock.ElapsedMilliseconds+350;
  nextMeasure=0;
  if(!focusPending&&app!=null){
   focusPending=true;
   app.Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(delegate{
    focusPending=false;
    if(exiting||playing||!opts.Art||currentOwner==IntPtr.Zero||GetForegroundWindow()!=currentOwner)return;
    RefreshPressWatch();
    if(pressTimer!=null&&pressTimer.IsEnabled)CheckPicturePress(null,EventArgs.Empty);
    if(!measuring)CheckDesk(null,EventArgs.Empty);
   }));
  }
 }
 static bool focusPending;
 static bool OverPicture(DeskSpace layout,Point pt){
  if(layout==null||layout.Preview)return false;
  foreach(var hit in layout.Pictures)if(hit.Contains(pt))return true;
  return false;
 }
 static bool NewPicturePress(bool down,ref bool previous,bool alreadyWaiting,DeskSpace layout,IntPtr owner){
  bool fresh=down&&!previous;previous=down;
  return fresh&&!alreadyWaiting&&layout!=null&&!layout.Preview&&layout.Handle==owner;
 }
 static void CheckPicturePress(object sender,EventArgs e){
  if(!opts.Art||playing||exiting||currentOwner==IntPtr.Zero||GetForegroundWindow()!=currentOwner){
   ReleasePicturePress();pressTimer.Stop();wasDown=false;return;
  }
  // Only test the primary mouse button while an image is visible in the owner.
  bool down=GetAsyncKeyState(GetSystemMetrics(23)!=0?2:1)<0;
  bool initial=NewPicturePress(down,ref wasDown,watchingPress,lastSpace,currentOwner);
  if(!down){ReleasePicturePress();return;}
  if(!initial)return;
  DesktopPoint pt;
  if(!GetCursorPos(out pt)||!OverPicture(lastSpace,new Point(pt.X,pt.Y)))return;
  if(!Match(lastSpace))return;
  watchingPress=true;viewerGuard.Press();nextMeasure=0;
  HideArt();
 }
 static void ReleasePicturePress(){
  if(!watchingPress)return;
  watchingPress=false;viewerGuard.Release(deskClock.ElapsedMilliseconds);
  fastUntil=deskClock.ElapsedMilliseconds+560;nextMeasure=0;
  RefreshPressWatch();
 }
 static void CheckPictureRules(){
  Bounds f=new Bounds{X=0,Y=0,R=2560,B=1528};
  if(!IsViewer(f,UI.ControlType.Window,new Rect(0,0,2561,1529),"codex-dialog")||
     !IsViewer(f,UI.ControlType.Image,new Rect(1060,151,401,840),"Image-other ZoomableImage-new")||
     !IsViewer(f,UI.ControlType.Image,new Rect(135,84,2291,1145),"")||
     IsViewer(f,UI.ControlType.Menu,new Rect(0,0,2561,1529),"")||
     IsViewer(f,UI.ControlType.Window,new Rect(500,240,540,601),"codex-dialog")||
     IsViewer(f,UI.ControlType.Image,new Rect(924,124,996,499),"ImageTransparencyBackdrop")||
     IsViewer(f,UI.ControlType.Image,new Rect(0,-900,2446,960),""))
   throw new Exception("Viewer detection");
  var g=new PictureGuard();
  var chat=new DeskSpace();chat.Pictures.Add(new Rect(924,124,996,499));
  var full=ViewerSpace(IntPtr.Zero,f);
  chat.Handle=new IntPtr(22);
  bool down=false;
  if(!NewPicturePress(true,ref down,false,chat,chat.Handle)||NewPicturePress(true,ref down,false,chat,chat.Handle))
   throw new Exception("First click returning from companion");
  down=false;
  if(NewPicturePress(true,ref down,false,chat,new IntPtr(23)))throw new Exception("Different owner");
  int revision=g.Revision;
  if(!OverPicture(chat,new Point(934,310))||OverPicture(chat,new Point(200,300)))throw new Exception("Thumbnail");
  g.Press();
  if(g.Revision==revision||g.Accept(chat,4000))throw new Exception("Pressed");
  g.Release(4070);
  if(g.Accept(chat,4080)||g.Accept(full,4190)||g.Accept(null,8040)||!g.Accept(chat,8100)||g.Waiting)throw new Exception("Preview lifecycle");
  g.Press();g.Release(9100);
  if(g.Accept(chat,9150)||!g.Accept(chat,9600))throw new Exception("Cancelled press");
  if(g.Accept(full,10300)||g.Accept(null,10400)||!g.Accept(chat,10500))throw new Exception("Keyboard open");
  g.Press();g.Clear();if(!g.Accept(chat,10700))throw new Exception("Owner change");
 }
}
