using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
using Draw=System.Drawing;

namespace MoonPinyin {
 [StructLayout(LayoutKind.Sequential)] struct R {
  public int L,T,Rt,B;
  public int Width{get{return Rt-L;}}
  public int Height{get{return B-T;}}
 }
 static class Windows{
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]public static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
  [DllImport("user32.dll")]public static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
  [DllImport("user32.dll")]public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")]public static extern bool IsWindow(IntPtr h);
  [DllImport("user32.dll")]public static extern int GetWindowLong(IntPtr h,int i);
  [DllImport("user32.dll")]public static extern int SetWindowLong(IntPtr h,int i,int v);
  [DllImport("user32.dll")]public static extern bool GetWindowRect(IntPtr h,out R r);
  [DllImport("user32.dll")]public static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int ht,uint flags);
  [DllImport("user32.dll")]public static extern uint GetDpiForWindow(IntPtr h);
  [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int a,out int v,int sz);
  public static bool Shown(IntPtr h){int v;return IsWindowVisible(h)&&DwmGetWindowAttribute(h,14,out v,4)==0&&v==0;}
  public static bool TextHost(IntPtr child){
   int id;GetWindowThreadProcessId(child,out id);
   if(id==0)return false;
   try{using(var p=Process.GetProcessById(id))return p.ProcessName.Equals("TextInputHost",StringComparison.OrdinalIgnoreCase);}catch{return false;}
  }
  public static bool IsSkin(){
   try{
    using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\TabletTip\1.7")){
     if(k==null||!String.Equals(k.GetValue("SelectedThemeName") as string,"CustomTheme",StringComparison.OrdinalIgnoreCase))return false;
     using(var c=k.OpenSubKey("UserCustomTheme")){
      string file=c==null?null:c.GetValue("ChineseSimplifiedImeBackgroundImagePath") as string;
      return file!=null&&(Path.GetFileName(file).StartsWith("月影白龙-",StringComparison.Ordinal)||Path.GetFileName(file).StartsWith("琥珀龙娘-",StringComparison.Ordinal));
     }
    }
   }catch{return false;}
  }
 }
 sealed class Follower:Window{
  // Accessibility notifications only signal that a candidate surface appeared.
  // Do not read UI elements, text or input events.
  delegate void PanelEvent(IntPtr hook,uint code,IntPtr hwnd,int obj,int child,uint thread,uint time);
  [DllImport("user32.dll")]static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr dll,PanelEvent callback,uint pid,uint tid,uint flags);
  [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr hook);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr hwnd,System.Text.StringBuilder cls,int size);
  PanelEvent callback;
  IntPtr shownHook,cloakHook;
  bool scheduled;
  long fastUntil;
  void OnPanelEvent(IntPtr hook,uint code,IntPtr hwnd,int obj,int child,uint thread,uint time){
   if(scheduled||Paused||hwnd==IntPtr.Zero||obj!=0||child!=0||Dispatcher.HasShutdownStarted)return;
   if(hwnd!=frame&&hwnd!=core){
    var cls=new System.Text.StringBuilder(80);GetClassName(hwnd,cls,cls.Capacity);
    if(cls.ToString()!="ApplicationFrameWindow"&&cls.ToString()!="Windows.UI.Core.CoreWindow")return;
   }
   scheduled=true;
   Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(delegate{
    scheduled=false;nextScan=0;fastUntil=this.time.ElapsedMilliseconds+600;
    Tick(null,EventArgs.Empty);
   }));
  }
  public void StopWatch(){
   if(shownHook!=IntPtr.Zero)UnhookWinEvent(shownHook);
   if(cloakHook!=IntPtr.Zero)UnhookWinEvent(cloakHook);
   clock.Stop();GC.KeepAlive(callback);
  }
  readonly Sprite sprite=new Sprite();
  // Read the theme that finished loading in the input panel. A switch requested
  // mid-composition must not change just the character above the old background.
  static readonly string marker=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"当前底图.txt");
  static DateTime markerTime;
  static bool? active;
  public static bool LoadedStyle(){
   try{
    var stamp=File.GetLastWriteTimeUtc(marker);
    if(!active.HasValue||stamp!=markerTime){
     using(var f=new FileStream(marker,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
     using(var reader=new StreamReader(f)){
      string v=reader.ReadLine();
      if(v=="Amber"||v=="Moon"){active=v=="Amber";markerTime=stamp;}
     }
    }
   }catch(IOException){}catch(UnauthorizedAccessException){}
   return active??DragonStyle.Amber;
  }
  public void RefreshStyle(bool warm){
   if(warm==sprite.Warm)return;
   sprite.LoadTheme(warm);
   frame=core=IntPtr.Zero;nextTheme=nextScan=0;
   fastUntil=time.ElapsedMilliseconds+1700;
  }
  readonly DispatcherTimer clock=new DispatcherTimer(DispatcherPriority.Normal);
  readonly Stopwatch time=Stopwatch.StartNew();
  IntPtr frame,core,handle;
  long nextScan,nextTheme,appeared,changed;
  bool skin,below;
  public bool Paused;
  R last;
  double lastDpi;
  Draw.Rectangle lastArea;
  public Follower(){
   Title="月影白龙 · 候选框星光";ShowInTaskbar=false;ShowActivated=false;Focusable=false;
   WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
   AllowsTransparency=true;Topmost=true;Background=Brushes.Transparent;IsHitTestVisible=false;
   Left=-6000;Top=-6000;Width=1;Height=1;WindowStartupLocation=WindowStartupLocation.Manual;
   Content=sprite;
   SourceInitialized+=delegate{
    handle=new WindowInteropHelper(this).Handle;
    Windows.SetWindowLong(handle,-20,Windows.GetWindowLong(handle,-20)|0x08000000|0x20|0x80);
   };
   callback=OnPanelEvent;
   shownHook=SetWinEventHook(0x8002,0x8003,IntPtr.Zero,callback,0,0,2);
   cloakHook=SetWinEventHook(0x8017,0x8018,IntPtr.Zero,callback,0,0,2);
   clock.Tick+=Tick;clock.Interval=TimeSpan.FromMilliseconds(32);clock.Start();
  }
  // A modern Chinese candidate panel stays visible to Win32 even while DWM cloaks it.
  // Inspect its geometry and cloak flags only. No input hooks, UI text or clipboard.
  bool Candidate(IntPtr f,IntPtr c,out R r,out double dpi){
   r=new R();dpi=1;
   if(f==IntPtr.Zero||c==IntPtr.Zero||!Windows.Shown(f)||!Windows.Shown(c))return false;
   if(!Windows.GetWindowRect(c,out r))return false;
   dpi=Windows.GetDpiForWindow(f)/96.0;
   if(dpi<.7||dpi>5)return false;
   return Math.Abs(r.Height/dpi-124)<2.6&&r.Width>200*dpi&&r.Width<3500*dpi;
  }
  bool Locate(long now,out R r,out double dpi){
   if(Candidate(frame,core,out r,out dpi))return true;
   if(frame!=IntPtr.Zero&&(!Windows.IsWindow(frame)||!Windows.IsWindow(core))){
    frame=core=IntPtr.Zero;nextScan=0;
   }
   if(now<nextScan)return false;
   nextScan=now+(now<fastUntil?24:frame==IntPtr.Zero?95:160);
   IntPtr f=IntPtr.Zero;
   for(int n=0;n<64;n++){
    f=Windows.FindWindowEx(IntPtr.Zero,f,"ApplicationFrameWindow",null);if(f==IntPtr.Zero)break;
    if((Windows.GetWindowLong(f,-20)&0x08000008)!=0x08000008)continue;
    var c=Windows.FindWindowEx(f,IntPtr.Zero,"Windows.UI.Core.CoreWindow",null);
    if(c==IntPtr.Zero||!Windows.TextHost(c))continue;
    if(Candidate(f,c,out r,out dpi)){frame=f;core=c;return true;}
   }
   return false;
  }
  void Rest(){if(IsVisible)Hide();}
  void Tick(object sender,EventArgs args){
   long now=time.ElapsedMilliseconds;
   int interval=now<fastUntil?16:42;
   try{
    if(now>=nextTheme){skin=Windows.IsSkin();nextTheme=now+2500;}
    R r;double dpi;
    if(Paused||!skin){interval=400;Rest();return;}
    if(!Locate(now,out r,out dpi)){Rest();return;}
    interval=31;
    bool fresh=!IsVisible;
    if(fresh)RefreshStyle(LoadedStyle());
    var monitor=Forms.Screen.FromHandle(frame).WorkingArea;
    if(fresh||!last.Equals(r)||lastArea!=monitor||lastDpi!=dpi){
     int x=r.L+(int)Math.Round(11.33*dpi),top=r.T+(int)Math.Round(19.33*dpi);
     int head=(int)Math.Round(Sprite.Headroom*dpi);
     below=top-(head-(int)Math.Round(Sprite.Rim*dpi))<monitor.Top;
     int pad=(int)Math.Round(Sprite.Rim*dpi);
     x-=pad;
     int y=below?top-pad:top-head+pad;
     int w=r.Width-(int)Math.Round(22.66*dpi)+2*pad,h=head+(int)Math.Round(Sprite.RowH*dpi);
     // The Windows IME may occupy the taskbar area. Keep the visible part of our
     // window instead of discarding the entire dragon for a few off-screen pixels.
     Draw.Rectangle visible=Draw.Rectangle.Intersect(new Draw.Rectangle(x,y,w,h),monitor);
     if(visible.Width<1||visible.Height<1){Rest();return;}
     sprite.SetViewport(w,h,visible.Left-x,visible.Top-y,visible.Width,visible.Height);
     x=visible.X;y=visible.Y;w=visible.Width;h=visible.Height;
     sprite.Below=below;
     if(fresh){
      appeared=now;
      if(handle==IntPtr.Zero)new WindowInteropHelper(this).EnsureHandle();
      Windows.SetWindowPos(handle,new IntPtr(-1),x,y,w,h,0x0210);
      Show();
     }
     Windows.SetWindowPos(handle,new IntPtr(-1),x,y,w,h,0x0210);
     changed=now;last=r;lastArea=monitor;lastDpi=dpi;
    }
    sprite.Phase=(now-appeared)/1000.0;
    sprite.Flash=Math.Exp(-(now-changed)/165.0);
    sprite.InvalidateVisual();
   }catch{Rest();interval=250;}
   finally{if(clock.Interval.TotalMilliseconds!=interval)clock.Interval=TimeSpan.FromMilliseconds(interval);}
  }
 }
 static class Entry{
  static Mutex instance;
  static EventWaitHandle stop,ready;
  static string startLink=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"月影白龙 · 动态候选框.lnk");
  static string parked=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"登录启动.lnk");
  [STAThread]static int Main(string[] args){
   if(args.Length>0&&args[0]=="--exit"){
    EventWaitHandle h;if(EventWaitHandle.TryOpenExisting(@"Local\MoonPinyin.End",out h))using(h)h.Set();return 0;
   }
   bool first;instance=new Mutex(true,@"Local\MoonPinyin.Overlay",out first);
   if(!first)return 0;
   var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
   var layer=new Follower();
   stop=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\MoonPinyin.End");
   using(var icon=Draw.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath))
   using(var tray=new Forms.NotifyIcon{Icon=icon,Text=DragonStyle.Name(Follower.LoadedStyle())+" · 动态候选框"})
   using(var menu=new Forms.ContextMenuStrip()){
    var refresh=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(260)};
    Action update=delegate{if(layer.IsVisible)return;bool warm=Follower.LoadedStyle();layer.RefreshStyle(warm);string name=DragonStyle.Name(warm)+" · 动态候选框";if(tray.Text!=name)tray.Text=name;};
    ready=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\MoonPinyin.PictureReady");
    var reload=ThreadPool.RegisterWaitForSingleObject(ready,(s,t)=>app.Dispatcher.BeginInvoke(DispatcherPriority.Input,update),null,-1,false);
    refresh.Tick+=delegate{update();};
    refresh.Start();
    var pause=new Forms.ToolStripMenuItem("暂停动画"){CheckOnClick=true};
    pause.CheckedChanged+=delegate{layer.Paused=pause.Checked;};
    menu.Items.Add(pause);
    var login=new Forms.ToolStripMenuItem("登录时启动");
    menu.Opening+=delegate{login.Checked=File.Exists(startLink);login.Enabled=login.Checked||File.Exists(parked);};
    login.Click+=delegate{
     try{
      if(File.Exists(startLink))File.Move(startLink,parked);
      else if(File.Exists(parked))File.Move(parked,startLink);
     }catch{Forms.MessageBox.Show("无法移动启动快捷方式，请检查启动文件夹。","月影白龙");}
    };
    menu.Items.Add(login);
    menu.Items.Add("文本输入设置",null,delegate{Process.Start("explorer.exe","ms-settings:personalization-textinput");});
    menu.Items.Add(new Forms.ToolStripSeparator());
    menu.Items.Add("退出动态效果",null,delegate{app.Shutdown();});
    tray.ContextMenuStrip=menu;tray.Visible=true;
    tray.DoubleClick+=delegate{pause.Checked=!pause.Checked;};
    var signal=ThreadPool.RegisterWaitForSingleObject(stop,(s,t)=>app.Dispatcher.BeginInvoke(new Action(()=>app.Shutdown())),null,-1,true);
    app.Exit+=delegate{layer.StopWatch();signal.Unregister(null);reload.Unregister(null);ready.Dispose();tray.Visible=false;};
    int result=app.Run();
    GC.KeepAlive(instance);GC.KeepAlive(stop);return result;
   }
  }
 }
}

