using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

partial class Studio {
 const string AppId=@"shell:AppsFolder\OpenAI.Codex_2p2nqsd0c76g0!App";
 static bool official, petOnly;
 static Image screenMovie;
 static EventWaitHandle replay;
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
 [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr hwnd,int cmd);
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int processId);
 static void WakeEntry(){
  // Pass the shortcut process's foreground permission only to the same installed app.
  using(var me=Process.GetCurrentProcess()){
   foreach(var other in Process.GetProcessesByName(me.ProcessName))using(other){
    if(other.Id==me.Id||other.SessionId!=me.SessionId)continue;
    try{if(String.Equals(other.MainModule.FileName,me.MainModule.FileName,StringComparison.OrdinalIgnoreCase))AllowSetForegroundWindow(other.Id);}catch{}
   }
  }
  replay.Set();
 }
 static bool FocusExisting(){
  foreach(Process p in Process.GetProcessesByName("ChatGPT"))using(p){
   try{
    IntPtr h=p.MainWindowHandle;
    if(h==IntPtr.Zero || !p.MainModule.FileName.Contains(@"\OpenAI.Codex_"))continue;
    if(IsIconic(h))ShowWindowAsync(h,9);
    if(GetForegroundWindow()==h||SetForegroundWindow(h))return true;
   }catch{}
  }
  return false;
 }
 static void ActivateOfficial(){
  if(FocusExisting())return;
  Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),AppId);
 }
 static void EndEntry(){
  if(film!=null)film.Stop();
  StopScore();watch.Stop();playing=false;filmBytes=null;
  if(win!=null&&win.IsVisible){win.Hide();win.Topmost=false;}
  if(screenMovie!=null)screenMovie.Source=null;
  if(check)return;
  try{ActivateOfficial();}catch(Exception ex){MessageBox.Show("请从开始菜单打开 ChatGPT。\n"+ex.Message,"月影白龙");}
  if(pet==null||!pet.IsVisible)ExitEntry();
 }
 static void ExitEntry(){
  if(styleClock!=null)styleClock.Stop();
  exiting=true;if(deskTimer!=null)deskTimer.Stop();StopScore();if(score!=null)score.Close();FreeMargins();if(reel!=null)reel.Close();
  if(film!=null)film.Stop();
  if(tick!=null)tick.Stop();
  app.Shutdown();
 }
 static void EntryPlay(bool force){
  if(exiting)return;
  if(styleBusy){deferredIntro=true;return;}
  if(playing){win.Topmost=true;if(win.Activate())win.Topmost=false;return;}
  if(!opts.Intro&&!force){ EndEntry();return;}
  try{
   HideArt();LoadFilm();
   var area=SystemParameters.WorkArea;
   double width=Math.Floor(Math.Min(1150,Math.Min(area.Width*.81,area.Height*.82*860/482)));
   win.Width=width;win.Height=Math.Round(width*482/860);
   win.Left=area.Left+(area.Width-win.Width)/2;win.Top=area.Top+(area.Height-win.Height)/2;
   screenMovie.Source=Decode(0);
   playing=true;if(!check){win.Topmost=true;win.Show();win.Activate();win.Focus();}watch.Restart();PlayScore();film.Start();
  }catch{EndEntry();}
 }
 static void EntryMenu(){
  var menu=Menu();menu.PlacementTarget=petRoot;
  StyleMenu(menu);
  Item(menu,"打开 ChatGPT",()=>EndEntry());
  if(dualForm)AddFormItems(menu);
  Item(menu,"动态漫画",()=>{opts.Animate=!opts.Animate;UpdateReel();SaveOpts();},opts.Animate);
  Item(menu,"工作台插画",()=>{opts.Art=!opts.Art;if(!opts.Art)HideArt();nextMeasure=0;SaveOpts();},opts.Art);
  Item(menu,"开场音乐",ToggleMusic,opts.Music);
  Item(menu,"重播登场",()=>EntryPlay(true));
  Item(menu,"桌面图标播放登场动画",()=>{opts.Intro=!opts.Intro;SaveOpts();},opts.Intro);
  menu.Items.Add(new Separator());
  Item(menu,"施展魔法",()=>spell=1);
  if(!amber)Item(menu,dualForm?"Q 版高清重绘":"高清重绘",()=>{opts.HD=!opts.HD;if(dualForm)RenderForms();else Frame(pos);SaveOpts();},opts.HD);
  Item(menu,"始终置顶",()=>{opts.Top=!opts.Top;pet.Topmost=opts.Top;SaveOpts();},opts.Top);
  foreach(int px in new[]{100,140,190}){int sz=px;Item(menu,px==100?"小号":px==140?"标准":"大号",()=>{ResizeCompanion(sz);SaveOpts();},Math.Abs(opts.Size-px)<1);}
  menu.Items.Add(new Separator());
  Item(menu,"退出桌宠",ExitEntry);
  menu.IsOpen=true;
 }
 static void BuildEntry(){
  win=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Background=Brushes.White,ShowInTaskbar=false,Title="月影白龙 · 登场",WindowStartupLocation=WindowStartupLocation.Manual,FontFamily=new FontFamily("Microsoft YaHei UI")};
  var panel=new Grid();screenMovie=new Image{Stretch=Stretch.Fill};
  var skip=new Button{Content="跳过   Esc",Padding=new Thickness(14,6,14,6),Margin=new Thickness(16),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Background=Brush("#D52E2C41"),Foreground=Brushes.White,BorderThickness=new Thickness(0),Cursor=Cursors.Hand};
  skip.Click+=delegate{EndEntry();};
  ScoreInit();panel.Children.Add(screenMovie);panel.Children.Add(skip);panel.Children.Add(soundButton);win.Content=panel;
  screenMovie.MouseLeftButtonDown+=delegate{if(Mouse.LeftButton==MouseButtonState.Pressed)win.DragMove();};
  win.Activated+=delegate{if(playing)win.Topmost=false;};
  win.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.M){if(!e.IsRepeat)ToggleMusic();e.Handled=true;return;}if(e.Key==Key.Escape||e.Key==Key.Space||e.Key==Key.Enter){e.Handled=true;EndEntry();}};
  win.Closing+=(s,e)=>{if(!exiting){e.Cancel=true;win.Dispatcher.BeginInvoke(new Action(EndEntry));}};
  film=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(16)};int last=-1;
  film.Tick+=delegate{
   if(!playing)return;
   int i=(int)(watch.Elapsed.TotalSeconds*30);
   if(i>=starts.Count-1){last=-1;EndEntry();return;}
   if(last!=i){last=i;try{screenMovie.Source=Decode(i);}catch{EndEntry();}}
  };
 }
 static int EntryMain(string[] args){
  bool first;
  replay=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\MoonDragon_ChatGPT_Entry_YZ",out first);
  petOnly=args.Contains("--pet-only");
  if(!first){if(!petOnly)WakeEntry();return 0;}
  official=true;
  Directory.CreateDirectory(data);
  opts=ReadLatest(Local("settings.json"),opts);
  InitialStyle();
  app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  BuildEntry();
  if(opts.Pet){BuildPet();pet.Show();} StartDesk();
  StyleCommands();
  ThreadPool.RegisterWaitForSingleObject(replay,(s,timeout)=>app.Dispatcher.BeginInvoke(new Action(()=>EntryPlay(false))),null,-1,false);
  app.Startup+=delegate{if(!petOnly)EntryPlay(false);else if(!opts.Pet)ExitEntry();};
  return app.Run();
 }
}
