using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace MoonKeys {
 static class Tests {
  internal static string FileName(string f){return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,f);}
  static void Require(bool ok,string name){if(!ok)throw new Exception(name);}
  static int Tone(FrameworkElement view){
   var size=new Size(view.Width,view.Height);view.Measure(size);view.Arrange(new Rect(size));view.UpdateLayout();
   int w=(int)view.Width,h=(int)view.Height;
   var pic=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);pic.Render(view);
   byte[] pixels=new byte[w*h*4];pic.CopyPixels(pixels,w*4,0);
   int score=0;
   for(int i=0;i<pixels.Length;i+=4)score+=pixels[i+2]-pixels[i];
   return score/(w*h);
  }
  static void CheckLiveStyles(){
   bool initial=Paint.Warm;
   var shell=new Shell(true);
   try{
    shell.board.Fn=true;
    foreach(bool warm in new[]{!initial,initial}){
     shell.ApplyStyle(warm);
     int full=Tone(shell.board);
     Require(warm?full>4:full< -4,"board tint "+full);
     Require(shell.board.Fn&&shell.Title.Contains(DragonStyle.Name(warm)),"retained keyboard state");
     shell.Fold(true);
     shell.ApplyStyle(!warm);
     int compact=Tone(shell.mini);
     Require(warm?compact< -4:compact>4,"collapsed tint "+compact);
     shell.Restore();
     int unfolded=Tone(shell.board);
     Require(warm?unfolded< -4:unfolded>4,"restored tint "+unfolded);
     shell.ApplyStyle(warm);shell.board.Fn=true;
    }
   }finally{shell.Close();}
  }
  static void Snapshot(FrameworkElement b,string name){
   var size=new Size(b.Width,b.Height);b.Measure(size);b.Arrange(new Rect(size));b.UpdateLayout();
   var image=new RenderTargetBitmap((int)(b.Width*1.5),(int)(b.Height*1.5),144,144,PixelFormats.Pbgra32);
   image.Render(b);var p=new PngBitmapEncoder();p.Frames.Add(BitmapFrame.Create(image));
   using(var file=File.Create(FileName((Paint.Warm?"琥珀-"+name.Replace("月影白龙",""):name)+".png")))p.Save(file);
  }
  internal static int Check(){
   var board=new Board(null);board.Motion=false;board.RefreshMotion();
   Require(board.Keys.Select(k=>k.Id).Distinct().Count()==board.Keys.Count,"duplicate id");
   var rects=new List<Rect>();
   foreach(Key k in board.Keys){
    var r=new Rect(Canvas.GetLeft(k),Canvas.GetTop(k),k.Width,k.Height);
    Require(r.Right<Board.W&&r.Bottom<Board.H&&rects.All(old=>Rect.Intersect(old,r).IsEmpty||Rect.Intersect(old,r).Width==0),"layout "+k.Id);
    rects.Add(r);
    if(k.Phrase!=null)Require(!k.Phrase.Any(Char.IsControl),"newline");
    if((k.Top&&k.Phrase==null)||k.VK==0&&k.Phrase==null)continue;
    var seq=board.BuildSequence(k);
    Require(seq.Length>=2&&seq.Length%2==0&&seq.All(e=>e.kind==1),"input "+k.Id);
   }
   Require(Marshal.SizeOf(typeof(Input.Event))==40,"native size");
   Snapshot(board,"月影白龙键盘");
   board.Fn=true;foreach(var k in board.Keys)k.InvalidateVisual();
   Require(board.BuildSequence(board.Get("oem49"))[0].vk==112,"Fn");
   Require(board.BuildSequence(board.Get("left"))[0].vk==36,"Home");
   Snapshot(board,"功能键预览");
   board.Fn=false;board.Ctrl=true;
   var ctrl=board.BuildSequence(board.Get("kC"));
   Require(ctrl.Length==4&&ctrl[0].vk==17&&ctrl[3].flags==2,"ctrl");
   board.Ctrl=false;board.Shift=true;Require(board.BuildSequence(board.Get("kG"))[0].vk==16,"shift");
   Snapshot(new Mini(),"收起预览");
   CheckLiveStyles();
   File.WriteAllText(FileName("键盘检查.txt"),"Layout and local input sequence checks passed. Controls: "+board.Keys.Count+", keycaps: "+board.Keys.Count(k=>!k.Top)+"\r\nBoth theme directions passed on the same keyboard, including Fn, folded and restored views.\r\n");
   return 0;
  }
  [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
  static async Task Tap(Shell shell,string id){
   Require(Input.GetForegroundWindow()==shell.AllowedTestWindow,"lost test target before "+id);
   var key=shell.board.Get(id);
   shell.board.Press(key);
   shell.board.Release(key,new Point(12,14));
   await Task.Delay(90);
   Require(Input.GetForegroundWindow()==shell.AllowedTestWindow,"focus changed "+id);
  }
  internal static int InputCheck(Application app){
   var report=FileName("输入测试.txt");
   File.WriteAllText(report,"Input verification\n");
   var box=new TextBox{AcceptsReturn=true};
   System.Windows.Input.InputMethod.SetIsInputMethodEnabled(box,false);
   var target=new Window{Title="MoonKeys local input test",Width=140,Height=52,Left=25,Top=50,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
    WindowStartupLocation=WindowStartupLocation.Manual,ShowInTaskbar=false,Content=box,Opacity=.015};
   var shell=new Shell(true){Opacity=.01};
   shell.Topmost=false;
   shell.Left=SystemParameters.WorkArea.Right-3;shell.Top=SystemParameters.WorkArea.Bottom-3;
   app.Startup+=async delegate{
    int exit=1;
    try{
     target.Show();target.Activate();box.Focus();
     shell.AllowedTestWindow=new WindowInteropHelper(target).Handle;
     target.Hide();target.Show();target.Activate();box.Focus();
     for(int i=0;i<36&&Input.GetForegroundWindow()!=shell.AllowedTestWindow;i++){await Task.Delay(100);if(i==2)File.AppendAllText(report,"Waiting for local window "+shell.AllowedTestWindow+"\n");}
     box.Focus();await Task.Delay(120);
     Require(Input.GetForegroundWindow()==shell.AllowedTestWindow&&box.IsKeyboardFocused,"test window unavailable");
     shell.Show();await Task.Delay(200);
     Require(Input.GetForegroundWindow()==shell.AllowedTestWindow,"show stole focus");
     Require((Input.GetWindowLong(shell.Handle,-20)&0x08000000)!=0,"WS_EX_NOACTIVATE");
     Require(SendMessage(shell.Handle,0x21,shell.AllowedTestWindow,new IntPtr(1))==new IntPtr(3),"mouse focus");
     var gpt=Input.CapsOn()?"GPT":"gpt";
     await Tap(shell,"kG");await Tap(shell,"kP");await Tap(shell,"kT");
     Require(box.Text==gpt,"letters");
     await Tap(shell,"left");await Tap(shell,"back");
     Require(box.Text==gpt.Remove(1,1),"editing");
     await Tap(shell,"ctrl");await Tap(shell,"kA");
     Require(box.SelectedText==box.Text,"ctrl+a");
     await Tap(shell,"shift");await Tap(shell,"kG");
     Require(box.Text==(gpt=="GPT"?"g":"G"),"single shift");
     await Tap(shell,"space");Require(box.Text.EndsWith(" "),"space");
     await Tap(shell,"summary");
     Require(box.Text.EndsWith(shell.board.Get("summary").Phrase)&&box.LineCount==1,"unicode / auto submit");
     File.AppendAllText(report,"Focus, letters, arrow, backspace, Ctrl+A, Shift, space, Chinese prompt and no auto-submit passed.\n");
     box.Clear();
     System.Windows.Input.InputMethod.SetIsInputMethodEnabled(box,true);
     System.Windows.Input.InputMethod.SetPreferredImeState(box,System.Windows.Input.InputMethodState.On);
     System.Windows.Input.Keyboard.ClearFocus();box.Focus();await Task.Delay(280);
     foreach(var c in "NIHAO")await Tap(shell,"k"+c);
     await Task.Delay(250);await Tap(shell,"space");await Task.Delay(230);
     File.AppendAllText(report,box.Text.Any(c=>c>='\u4E00'&&c<='\u9FFF')?"Pinyin conversion confirmed.\n":"Pinyin conversion not observed.\n");
     shell.Fold(true);await Task.Delay(90);Require(shell.Width<200&&shell.Collapsed,"fold");
     shell.Restore();shell.Zoom(70);await Task.Delay(110);
     Require(!shell.Collapsed&&Math.Abs(shell.Width-Board.W*.7)<2,"zoom");
     File.AppendAllText(report,"Fold, restore and resize passed.\n");
     exit=0;
    }catch(Exception e){File.AppendAllText(report,e.ToString());}
    finally{shell.Close();target.Close();app.Shutdown(exit);}
   };
   return app.Run();
  }
 }
}
