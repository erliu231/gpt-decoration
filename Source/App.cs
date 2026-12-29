using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Shell;
using System.Windows.Threading;
using System.Web.Script.Serialization;
using System.Text;
using System.Threading.Tasks;
using W=System.Windows;
using IO=System.IO.Path;
using D=System.Windows.Threading.DispatcherTimer;

public class Settings {
 public bool Intro=true,Moving=true,Pet=true,Top=true,HD=true,Art=true,Music=true,Animate=true;
 public double X=18,Y=-1,Size=140;
 public int PetForm=0; // 0 automatic, 1 chibi, 2 grown
 public int RoamMode=0; // 0 walk + fly, 1 walk, 2 stay
}
public class Line {
 public string Role, Text;
 public Line(){}
 public Line(string r,string s){Role=r;Text=s;}
}
public class Chat {
 public string Id="",Title="",Dir="";
 public List<Line> Messages=new List<Line>();
}
partial class Studio {
 static Application app;
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 static string data=IO.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MoonDragonDesk");
 static string Asset(string f){
  if(amber&&(f=="intro.mjpg"||f=="Moonrise.wav"||f=="comic.mjpg"||f=="comic-fallback.jpg"))return IO.Combine(root,"Assets","Amber",f);
  return IO.Combine(root,"Assets",f);
 }
 static string Local(string f){return IO.Combine(data,f);}
 static string Home{get{return Local("Workspace");}}
 static JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=64000000};
 static Settings opts=new Settings();
 static List<Chat> all=new List<Chat>();
 static Chat current;
 static Window win,pet;
 static DispatcherTimer tick,film;
 static bool check,exiting,playing,loopFailed,ready;
 static EventWaitHandle wake;
 static T Ui<T>(string key) where T:class {return (T)win.FindName(key);}
 static Button B(string key){return Ui<Button>(key);}
 static TextBlock T(string key){return Ui<TextBlock>(key);}
 static TextBox entry {get{return Ui<TextBox>("Input");}}
 static MediaElement loop{get{return Ui<MediaElement>("Motion");}}
 static void Show(string name,bool yes){Ui<UIElement>(name).Visibility=yes?Visibility.Visible:Visibility.Collapsed;}
 static SolidColorBrush Brush(string color){return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));}
 static void On(string key,Action a){B(key).Click+=delegate{a();};}
 static void Note(string text){if(official){MessageBox.Show(text,"月影白龙");return;}T("Status").Text=text;Show("Status",text.Length>0);}
 static void Save(string name,object obj){
  if(check)return;
  try{Commit(Local(name),json.Serialize(obj));}
  catch(Exception e){Note((name=="settings.json"?"未能保存设置，":"未能保存聊天记录，")+e.Message);}
 }
 static void SaveOpts(){Save("settings.json",opts);}
 static void SaveChats(){Save("conversations.json",all);}
 static void Load(){
  if(check)return;
  Directory.CreateDirectory(Home);
  opts=ReadLatest(Local("settings.json"),opts);
  all=ReadLatest(Local("conversations.json"),all);
 }
 static void Fail(Exception ex){
  try{File.WriteAllText(check?IO.Combine(root,"检查","error.txt"):Local("error.txt"),ex.ToString());}catch{}
  if(!check)MessageBox.Show("无法完成操作。"+ex.Message,"月影白龙");
 }
 [STAThread] static int Main(string[] args){
  check=args.Contains("--check");
  try{
   if(check&&args.Contains("--amber"))amber=true;
   if(check&&args.Contains("--styles"))return CheckStyles();
   if(check&&args.Contains("--roam"))return CheckRoam(args.Contains("--reel"));
   if(check&&args.Contains("--forms"))return CheckForms();
   if(check&&args.Contains("--edition"))return CheckEdition();
   if(!check&&args.Contains("--chatgpt"))return EntryMain(args);
   if(!check){
    bool first;wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\MoonDragonDesk_YZ_261226",out first);
    if(!first){wake.Set();return 0;}
   }
   Load();
   app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))win=(Window)XamlReader.Load(stream);
   app.MainWindow=win;
   var screen=SystemParameters.WorkArea;
   win.Width=Math.Min(win.Width,screen.Width*.86);
   win.Height=Math.Min(win.Height,screen.Height*.86);
   win.MaxHeight=screen.Height;
   win.MaxWidth=screen.Width;
   win.Icon=new BitmapImage(new Uri(Asset("avatar.png")));
   WindowChrome.SetWindowChrome(win,new WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(5),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false});
   Ui<Image>("Scene").Source=new BitmapImage(new Uri(Asset("night.png")));
   Ui<Image>("Avatar").Source=win.Icon;
   loop.MediaOpened+=delegate{ready=true;UpdateLoop();};
   loop.MediaEnded+=delegate{loop.Position=TimeSpan.Zero;UpdateLoop();};
   loop.MediaFailed+=delegate{loopFailed=true;loop.Opacity=0;B("Pause").Visibility=Visibility.Collapsed;};
   loop.Source=new Uri(Asset("loop.mp4"));
   win.StateChanged+=delegate{B("Max").Content=win.WindowState==WindowState.Maximized?"\uE923":"\uE922";UpdateLoop();};
   win.IsVisibleChanged+=delegate{UpdateLoop();};
   win.Closing+=(s,e)=>{if(!exiting){e.Cancel=true;win.Dispatcher.BeginInvoke(new Action(HideWindow));}};
   win.PreviewKeyDown+=Keys;
   foreach(string n in new[]{"Bar","Brand","Movie"})Ui<FrameworkElement>(n).MouseLeftButtonDown+=(s,e)=>{if(e.ClickCount==2)Maximize();else if(e.ButtonState==MouseButtonState.Pressed)win.DragMove();};
   On("CloseBtn",HideWindow);On("Max",Maximize);On("Min",()=>win.WindowState=WindowState.Minimized);
   On("Collapse",()=>{bool open=Ui<Border>("Rail").IsVisible;Show("Rail",!open);Ui<ColumnDefinition>("RailWidth").Width=new GridLength(open?0:217);});
   On("Pause",()=>{opts.Moving=!opts.Moving;SaveOpts();UpdateLoop();});
   On("Options",SettingsMenu);On("ShowPet",TogglePet);On("Skip",()=>EndIntro(true));
   On("Native",Native);
   BuildPet(); WireChat();NewChat();
   if(check){if(args.Contains("--smoke"))return Smoke(args.Contains("--full"));Check();return 0;}
   if(opts.Pet)pet.Show();
   if(!opts.Pet||!args.Contains("--pet-only")){win.Loaded+=delegate{if(opts.Intro&&!args.Contains("--restore"))PlayIntro();else entry.Focus();};win.Show();}
   ThreadPool.RegisterWaitForSingleObject(wake,(s,timeout)=>app.Dispatcher.BeginInvoke(new Action(()=>Open(true))),null,-1,false);
   return app.Run();
  } catch(Exception e){if(official){try{ActivateOfficial();}catch{} }Fail(e);return 1;}
 }
 static void Keys(object s,KeyEventArgs e){
  if(playing){if(e.Key==Key.Escape||e.Key==Key.Space||e.Key==Key.Enter){EndIntro(true);e.Handled=true;}return;}
  if(e.Key==Key.N && Keyboard.Modifiers==ModifierKeys.Control){NewChat();e.Handled=true;}
  if(e.Key==Key.Escape&&busy){Stop();e.Handled=true;}
 }
 static void Native(){try{Process.Start("explorer.exe",@"shell:AppsFolder\OpenAI.Codex_2p2nqsd0c76g0!App");}catch(Exception e){Note(e.Message);}}
 static void Maximize(){win.WindowState=win.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;}
 static void Open(bool intro){
  bool hidden=!win.IsVisible;
  if(hidden)win.Show();
  if(win.WindowState==WindowState.Minimized)win.WindowState=WindowState.Normal;
  win.Activate();if(intro&&opts.Intro&&hidden&&!busy)PlayIntro();else if(!playing)entry.Focus();
 }
 static void HideWindow(){EndIntro(true);if(opts.Pet)win.Hide();else Quit();}
 static void Quit(){
  if(busy && MessageBox.Show("正在等待回复。要停止对话并退出吗？","月影白龙",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
  exiting=true;Stop();SaveOpts();tick.Stop();if(film!=null)film.Stop();loop.Close();app.Shutdown();
 }
 static void UpdateLoop(){
  B("Pause").Content=opts.Moving?"\uE769":"\uE768";
  if(loopFailed)return;
  bool go=opts.Moving&&win.IsVisible&&win.WindowState!=WindowState.Minimized&&!playing;
  if(go){loop.Play();if(ready)loop.Opacity=1;}else{loop.Pause();if(!opts.Moving)loop.Opacity=0;}
 }
 static void Item(ContextMenu menu,string name,Action act,bool? value=null){
  MenuItem mi=new MenuItem{Header=name,Padding=new Thickness(10,6,18,6)};
  if(value.HasValue)mi.IsChecked=value.Value;
  mi.Click+=delegate{act();};menu.Items.Add(mi);
 }
 static ContextMenu Menu(){return new ContextMenu{FontFamily=win.FontFamily,FontSize=14,Padding=new Thickness(4)};}
 static void SettingsMenu(){
  var menu=Menu();menu.PlacementTarget=B("Options");menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Right;
  Item(menu,"显示启动动画",()=>{opts.Intro=!opts.Intro;SaveOpts();},opts.Intro);
  Item(menu,"重播龙娘登场",PlayIntro);
  Item(menu,"动态背景",()=>{opts.Moving=!opts.Moving;UpdateLoop();SaveOpts();},opts.Moving);
  Item(menu,"设为桌面壁纸（Lively）",Wallpaper);
  menu.Items.Add(new Separator());
  Item(menu,"打开素材目录",()=>Process.Start("explorer.exe","\""+root.TrimEnd('\\')+"\""));
  Item(menu,"退出月影白龙",Quit);menu.IsOpen=true;
 }
 static void Wallpaper(){
  string f=@"D:\壁纸\Lively Wallpaper\Lively.exe";
  if(!File.Exists(f)){var lively=Process.GetProcessesByName("Lively").FirstOrDefault();if(lively!=null)f=lively.MainModule.FileName;}
  if(!File.Exists(f)){Note("未找到 Lively，请打开 Lively 后重试。");return;}
  try{Process.Start(f,"setwp --file \""+IO.Combine(root,"月影白龙.mp4")+"\"");}
  catch(Exception e){Note(e.Message);}
 }
 // MJPEG presentation uses a monotonic clock. Slow frames are skipped instead of stretching the intro.
 static byte[] filmBytes;
 static List<int> starts=new List<int>();
 static Stopwatch watch=new Stopwatch();
 static void LoadFilm(){
  filmBytes=File.ReadAllBytes(Asset("intro.mjpg"));starts.Clear();
  for(int i=0;i<filmBytes.Length-1;i++)if(filmBytes[i]==255&&filmBytes[i+1]==216)starts.Add(i);
  starts.Add(filmBytes.Length);
 }
 static BitmapSource Decode(int i){
  using(var stream=new MemoryStream(filmBytes,starts[i],starts[i+1]-starts[i],false)){
   var bmp=new BitmapImage();bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.StreamSource=stream;bmp.EndInit();bmp.Freeze();return bmp;
  }
 }
 static void PlayIntro(){
  if(playing)return;
  try{
   LoadFilm();playing=true;UpdateLoop();
   var layer=Ui<Grid>("Intro");layer.BeginAnimation(UIElement.OpacityProperty,null);layer.Opacity=1;
   Show("Intro",true);Show("Shell",false);
   var frame=Ui<Image>("Movie");frame.Stretch=win.ActualWidth/Math.Max(1,win.ActualHeight)>1.46?Stretch.UniformToFill:Stretch.Uniform;frame.Source=Decode(0);
   var timer=new D{Interval=TimeSpan.FromMilliseconds(16)};film=timer;int last=0;
   timer.Tick+=delegate{
    int i=(int)(watch.Elapsed.TotalSeconds*30);
    if(i>=starts.Count-1){EndIntro(false);return;}
    if(i!=last){last=i;try{frame.Source=Decode(i);}catch{EndIntro(true);}}
   };
   watch.Restart();timer.Start();
  }catch{EndIntro(true);}
 }
 static void EndIntro(bool instant){
  if(!playing)return;
  if(film!=null)film.Stop();watch.Stop();filmBytes=null;
  playing=false;Show("Shell",true);UpdateLoop();entry.Focus();
  Action finish=()=>{if(!playing){Show("Intro",false);Ui<Image>("Movie").Source=null;}};
  if(instant)finish();
  else {var fade=new DoubleAnimation(1,0,TimeSpan.FromMilliseconds(580));fade.Completed+=delegate{finish();};Ui<Grid>("Intro").BeginAnimation(UIElement.OpacityProperty,fade);}
 }
}
