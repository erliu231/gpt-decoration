using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Interop;
using System.Diagnostics;
using System.Windows.Media.Animation;

namespace MoonKeys {
 sealed class Board: Canvas {
  public const double W=1124,H=380;
  public const int Pitch=60;
  public readonly List<Key> Keys=new List<Key>();
  readonly Shell host;
  public bool Shift,Ctrl,Alt,Fn,Caps,Motion=true;
  public Key Held;
  readonly DispatcherTimer repeat=new DispatcherTimer(),twinkle=new DispatcherTimer(),notice=new DispatcherTimer();
  readonly Stopwatch phase=Stopwatch.StartNew();
  readonly Twinkles stars=new Twinkles();
  readonly TextBlock msg=new TextBlock{FontSize=13,Foreground=Paint.B("F4F1FF"),FontFamily=new FontFamily("Microsoft YaHei UI")};
  readonly Border toast=new Border{Background=Paint.B("F330294F"),BorderBrush=Paint.B("987D71B0"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(6),Padding=new Thickness(10,5,10,5),Visibility=Visibility.Hidden,IsHitTestVisible=false};
  bool repeating;
  IntPtr target;
  public Board(Shell shell){
   host=shell;Width=W;Height=H;
   Background=Brushes.Transparent;
   Children.Add(new Case{Width=W,Height=H,IsHitTestVisible=false});Children.Add(stars);
   BuildKeys();Caps=Input.CapsOn();
   toast.Child=msg;SetTop(toast,15);SetLeft(toast,399);Children.Add(toast);
   notice.Interval=TimeSpan.FromSeconds(2.2);
   notice.Tick+=delegate{toast.Visibility=Visibility.Hidden;notice.Stop();};
   repeat.Tick+=delegate{
    if(Held==null||!Held.Repeat||!Held.IsMouseOver||Input.GetForegroundWindow()!=target){repeat.Stop();return;}
    repeating=true;repeat.Interval=TimeSpan.FromMilliseconds(77);Perform(Held);
   };
   twinkle.Interval=TimeSpan.FromMilliseconds(60);
   twinkle.Tick+=delegate{stars.Phase=phase.Elapsed.TotalSeconds;stars.InvalidateVisual();};
   IsVisibleChanged+=delegate{RefreshMotion();};
  }
  public Key Get(string id){return Keys.First(k=>k.Id==id);}
  public void SetScale(int num){Get("size").Label=num+"%";Get("size").InvalidateVisual();}
  public void RefreshMotion(){
   bool enabled=Motion&&IsVisible;stars.Visibility=Motion?Visibility.Visible:Visibility.Hidden;
   if(enabled)twinkle.Start();else twinkle.Stop();
   Get("spark").InvalidateVisual();
  }
  internal void RepaintTheme(){
   msg.Foreground=Paint.B("F4F1FF");
   toast.Background=Paint.B("F330294F");toast.BorderBrush=Paint.B("987D71B0");
   foreach(UIElement child in Children)child.InvalidateVisual();
   InvalidateVisual();
  }
  public void Notify(string s){notice.Stop();msg.Text=s;toast.Visibility=Visibility.Visible;notice.Start();}
  public void AbortPress(){
   repeat.Stop();Key key=Held;Held=null;
   if(key!=null){key.Held=false;key.InvalidateVisual();if(key.IsMouseCaptured)key.ReleaseMouseCapture();}
  }
  public void Press(Key key){
   AbortPress();
   target=Input.GetForegroundWindow();Held=key;repeating=false;
   key.Held=true;key.InvalidateVisual();key.CaptureMouse();
   if(key.Repeat&&!Ctrl&&!Alt&&!Shift&&!Fn){repeat.Interval=TimeSpan.FromMilliseconds(420);repeat.Start();}
  }
  public void Release(Key key,Point point){
   if(key!=Held)return;
   bool ok=new Rect(0,0,key.Width,key.Height).Contains(point);
   AbortPress();
   if(!ok||repeating)return;
   if(Motion&&!key.Top)Shine(key);
   Perform(key);
  }
  void Shine(Key key){
   var glint=new Border{Width=key.Width,Height=key.Height-2,CornerRadius=new CornerRadius(9),IsHitTestVisible=false,
    Background=Paint.Grad("7DE5D9FF","1C9F8BF2"),BorderBrush=Paint.B("C9EBDBFF"),BorderThickness=new Thickness(1.1)};
   SetLeft(glint,GetLeft(key));SetTop(glint,GetTop(key));Children.Add(glint);
   var fade=new DoubleAnimation(1,0,TimeSpan.FromMilliseconds(210));
   fade.Completed+=delegate{Children.Remove(glint);};glint.BeginAnimation(OpacityProperty,fade);
  }
  public bool Active(string id){
   return id=="shift"?Shift:id=="ctrl"?Ctrl:id=="alt"?Alt:id=="fn"?Fn:id=="caps"?Caps:id=="spark"&&Motion;
  }
  void UpdateKeys(){foreach(var k in Keys)k.InvalidateVisual();}
  public void Clear(){AbortPress();Ctrl=Alt=Shift=Fn=false;UpdateKeys();}
  internal Input.Event[] BuildSequence(Key key){
   if(key.Phrase!=null)return Input.Sequence(0,false,false,false,false,key.Phrase);
   if(key.Id=="lang")return Input.Sequence(16,false,false,false,false,null);
   if(key.Id=="globe")return Input.Sequence(32,false,false,false,true,null);
   if(key.Id=="caps")return Input.Sequence(20,false,false,false,false,null);
   return Input.Sequence(Fn&&key.Function!=0?key.Function:key.VK,Shift,Ctrl,Alt,false,null);
  }
  void Perform(Key key){
   switch(key.Id){
    case "shift":Shift=!Shift;UpdateKeys();return;
    case "ctrl":Ctrl=!Ctrl;UpdateKeys();return;
    case "alt":Alt=!Alt;UpdateKeys();return;
    case "fn":Fn=!Fn;UpdateKeys();return;
    case "close":host.Close();return;
    case "fold":host.Fold(true);return;
    case "plus":host.Zoom(host.Scale+10);return;
    case "minus":host.Zoom(host.Scale-10);return;
    case "size":host.Zoom(100);return;
    case "spark":Motion=!Motion;RefreshMotion();host.Store();return;
   }
   var seq=BuildSequence(key);
   bool repaint=Ctrl||Alt||Shift||Fn;
   Ctrl=Alt=Shift=Fn=false;
   bool delivered=host!=null&&host.CanTarget(target)&&Input.Dispatch(target,seq);
   if(!delivered)Notify("请先点击目标输入框，再点键盘");
   else if(key.Id=="caps"){Caps=!Caps;repaint=true;}
   if(repaint)UpdateKeys();
  }
  Key Tool(string id,string label,double x,double w,string icon,string help,string phrase=null){
   var key=new Key(this,id,label,x,14,w,36,0,icon,help){Top=true,Phrase=phrase};
   Keys.Add(key);Children.Add(key);return key;
  }
  double offset;
  int row;
  Key Add(string id,string label,double units,int vk,bool special=false,string icon=null,string help=null){
   var key=new Key(this,id,label,205+offset*Pitch,62+row*Pitch,units*Pitch-6,54,vk,icon,help);
   key.Modifier=special;key.Repeat=id=="back"||id=="del"||vk>=37&&vk<=40;
   Keys.Add(key);Children.Add(key);offset+=units;return key;
  }
  void EndRow(){if(Math.Abs(offset-15)>.001)throw new Exception("键盘行宽错误 "+row+" "+offset);offset=0;row++;}
  void Letters(string text){foreach(char c in text)Add("k"+c,c.ToString(),1,(int)c);}
  Key Dual(int vk,string primary,string second,double w=1){
   var k=Add("oem"+vk,primary,w,vk);k.Small=second;return k;
  }
  void BuildKeys(){
   Tool("polish","润色",351,69,"edit","仅插入润色提示语","请帮我润色下面这段文字，保留原意，让表达更自然。");
   Tool("translate","翻译",425,69,"language","仅插入翻译提示语","请把下面的内容翻译成中文。如果原文是中文，请翻译成英文。");
   Tool("summary","总结",499,69,"list","仅插入总结提示语","请用三条要点总结下面的内容。");
   Tool("explain","解释",573,69,"ask","仅插入解释提示语","请用通俗的语言解释下面的内容，并举一个例子。");
   Tool("globe","",790,36,"globe","切换 Windows 输入法  ·  Win + 空格");
   Tool("spark","",830,36,"spark","开关星光和按键特效");
   Tool("minus","",881,33,"minus","缩小键盘");
   Tool("size","100%",914,50,null,"还原到 100%");
   Tool("plus","",964,33,"plus","放大键盘");
   Tool("fold","",1019,36,"fold","收起成迷你键盘条");
   Tool("close","",1060,36,"close","关闭悬浮键盘");
   var esc=Dual(192,"\u0060","~");esc.Function=27;esc.FnLabel="Esc";
   string nums="1234567890",syms="!@#$%^&*()";
   for(int i=0;i<10;i++)Dual(nums[i],nums[i].ToString(),syms[i].ToString());
   Dual(189,"-","_");Dual(187,"=","+");
   for(int i=0;i<12;i++){var k=Keys[Keys.Count-12+i];k.Function=112+i;k.FnLabel="F"+(i+1);}
   Add("back","",2,8,true,"back","退格  ·  长按连续删除");EndRow();
   Add("tab","Tab",1.5,9,true,"tab");Letters("QWERTYUIOP");Dual(219,"[","{");Dual(221,"]","}");Dual(220,"\\","|",1.5);EndRow();
   Add("caps","Caps",1.75,20,true,null,"大写锁定");Letters("ASDFGHJKL");Dual(186,";",":");Dual(222,"'","\"");
   Add("enter","Enter",2.25,13,true,"enter","回车");EndRow();
   Add("shift","Shift",2.5,16,true,"shift","下一个键使用 Shift");Letters("ZXCVBNM");Dual(188,",","<");Dual(190,".",">");Dual(191,"/","?");
   Add("up","",1.25,38,true,"up","上移").FnLabel="PgUp";
   Add("del","Del",1.25,46,true,null,"向后删除");EndRow();
   Add("ctrl","Ctrl",1.5,17,true,null,"下一个键组合 Ctrl");Add("alt","Alt",1.25,18,true,null,"下一个键组合 Alt");
   Add("lang","中 / 英",1.5,16,true,null,"微软拼音中英切换  ·  Shift");
   Add("space","",5.5,32,true,null,"空格  ·  拼音选词");
   Add("fn","Fn",1.5,0,true,null,"显示 Esc、F1–F12 和导航键");
   Add("left","",1.25,37,true,"left","左移").FnLabel="Home";
   Add("down","",1.25,40,true,"down","下移").FnLabel="PgDn";
   Add("right","",1.25,39,true,"right","右移").FnLabel="End";
   Get("left").Function=36;Get("right").Function=35;Get("up").Function=33;Get("down").Function=34;EndRow();
  }
 }

 sealed class Mini : FrameworkElement {
  public Mini(){Width=152;Height=54;Cursor=Cursors.Hand;}
  protected override void OnRender(DrawingContext d){
   d.DrawRoundedRectangle(Paint.Grad("383560","191830",74),Paint.P("D5B2ABEE",1.2),new Rect(3,3,146,47),22,22);
   Paint.Knot(d,26,26,12,"E8E1FF","332F56");
   Paint.Text(d,"键盘",65,26,14,"F2EFFF",true,"Microsoft YaHei UI");
   Paint.Icon(d,"unfold",98,27,.85,"DAD1FF");
   Paint.Line(d,"661E1941",1,113,15,113,38);
   Paint.Icon(d,"close",129,26,.72,"D8CFEF");
  }
 }
 sealed class Shell:Window{
  internal readonly Board board;
  internal readonly Mini mini=new Mini();
  readonly Viewbox dock=new Viewbox{Stretch=Stretch.Uniform};
  internal IntPtr Handle;
  internal IntPtr AllowedTestWindow;
  internal bool CanTarget(IntPtr target){return target!=Handle&&(!test||(AllowedTestWindow!=IntPtr.Zero&&target==AllowedTestWindow));}
  internal int Scale=90;
  internal bool Collapsed;
  bool moving,moved;
  private Point origin;
  private Input.CursorPoint mouseStart;
  readonly bool test;
  readonly string pref=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MoonKeys","layout.txt");
  public Shell(bool testing){
   test=testing;
   WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;
   Topmost=true;ShowInTaskbar=false;ShowActivated=false;Focusable=false;IsTabStop=false;
   WindowStartupLocation=WindowStartupLocation.Manual;Title=DragonStyle.Name(Paint.Warm)+" · GPT 悬浮键盘";
   SourceInitialized+=delegate{Handle=new WindowInteropHelper(this).Handle;Input.StayInactive(Handle);};
   board=new Board(this);dock.Child=board;Content=dock;
   board.Cursor=Cursors.SizeAll;
   var work=SystemParameters.WorkArea;
   Scale=Math.Min(MaxScale(),90);
   SetSize();
   Left=work.X+(work.Width-Width)/2;Top=work.Bottom-Height-Math.Min(144,work.Height*.17);
   if(!test)LoadSettings();
   Bound();
   Closing+=delegate{board.Clear();Store();};
   MouseLeftButtonDown+=(s,e)=>{
    if(e.Handled)return;
    moving=true;moved=false;origin=new Point(Left,Top);
    Input.GetCursorPos(out mouseStart);CaptureMouse();e.Handled=true;
   };
   MouseMove+=(s,e)=>{
    if(!moving||e.LeftButton!=MouseButtonState.Pressed)return;
    Input.CursorPoint c;Input.GetCursorPos(out c);
    var matrix=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
    var delta=matrix.Transform(new Vector(c.X-mouseStart.X,c.Y-mouseStart.Y));
    if(!moved&&delta.Length<4)return;
    moved=true;Left=origin.X+delta.X;Top=origin.Y+delta.Y;Bound();
   };
   MouseLeftButtonUp+=(s,e)=>{
    if(!moving)return;
    moving=false;ReleaseMouseCapture();
    if(Collapsed&&!moved){
     if(e.GetPosition(mini).X>=113)Close();else Fold(false);
    }else Store();
   };
   LostMouseCapture+=delegate{moving=false;};
  }
  int MaxScale(){
   var w=SystemParameters.WorkArea;
   return Math.Min(130,(int)Math.Floor(10*Math.Min(w.Width/Board.W,w.Height/Board.H))*10);
  }
  void SetSize(){
   Width=Collapsed?mini.Width:Board.W*Scale/100.0;Height=Collapsed?mini.Height:Board.H*Scale/100.0;
   board.SetScale(Scale);
  }
  void Bound(){
   Rect area=SystemParameters.WorkArea;
   if(IsVisible&&Handle!=IntPtr.Zero){
    var src=PresentationSource.FromVisual(this);
    if(src!=null&&src.CompositionTarget!=null){
     var screen=System.Windows.Forms.Screen.FromHandle(Handle).WorkingArea;
     area=Rect.Transform(new Rect(screen.X,screen.Y,screen.Width,screen.Height),src.CompositionTarget.TransformFromDevice);
    }
   }
   Left=Math.Round(Math.Max(area.X,Math.Min(area.Right-Width,Left)));
   Top=Math.Round(Math.Max(area.Y,Math.Min(area.Bottom-Height,Top)));
  }
  public void Zoom(int percent){
   double cx=Left+Width/2,baseY=Top+Height;
   Scale=Math.Min(MaxScale(),Math.Max(60,percent));SetSize();
   Left=cx-Width/2;Top=baseY-Height;Bound();Store();
  }
  public void Fold(bool collapse){
   if(collapse==Collapsed)return;
   board.Clear();
   double right=Left+Width,bottom=Top+Height;
   Collapsed=collapse;dock.Child=collapse?(UIElement)mini:board;
   SetSize();Left=right-Width;Top=bottom-Height;Bound();
  }
  public void ApplyStyle(bool warm){
   if(warm==Paint.Warm)return;
   Paint.Switch(warm);Case.Reload();
   Title=DragonStyle.Name(warm)+" · GPT 悬浮键盘";
   board.RepaintTheme();mini.InvalidateVisual();dock.InvalidateVisual();InvalidateVisual();
  }
  public void Restore(){if(!test)ApplyStyle(Program.KeyboardStyle());Fold(false);Bound();Topmost=true;}
  internal void Store(){
   if(test||Collapsed)return;
   try{
    Directory.CreateDirectory(System.IO.Path.GetDirectoryName(pref));
    File.WriteAllText(pref,string.Join(" ",(int)Math.Round(Left),(int)Math.Round(Top),Scale,board.Motion?1:0));
   }catch(IOException){}catch(UnauthorizedAccessException){}
  }
  void LoadSettings(){
   try{
    if(!File.Exists(pref))return;
    int[] p=File.ReadAllText(pref).Split(' ').Select(x=>int.Parse(x,CultureInfo.InvariantCulture)).ToArray();
    if(p.Length==4){
     Left=p[0];Top=p[1];Scale=Math.Min(MaxScale(),Math.Max(60,p[2]));board.Motion=p[3]!=0;board.RefreshMotion();SetSize();
    }
   }catch(Exception){}
  }
 }
 static class Program {
  static EventWaitHandle wake;
  static readonly string marker=Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"..\拼音皮肤\当前底图.txt"));
  static DateTime stamp;
  static bool? current;
  internal static bool KeyboardStyle(){
   try{
    var now=File.GetLastWriteTimeUtc(marker);
    if(!current.HasValue||now!=stamp){
     using(var file=new FileStream(marker,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
     using(var reader=new StreamReader(file)){
      string label=reader.ReadLine();
      if(label=="Amber"||label=="Moon"){current=label=="Amber";stamp=now;}
     }
    }
    using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\TabletTip\1.7")){
     if(k!=null&&k.GetValue("SelectedThemeName") as string=="CustomTheme"&&current.HasValue){
      using(var c=k.OpenSubKey("UserCustomTheme")){
       string chosen=c==null?null:c.GetValue("ChineseSimplifiedImeBackgroundImagePath") as string;
       if(string.Equals(chosen,Path.Combine(Path.GetDirectoryName(marker),"月影白龙-候选窗.png"),StringComparison.OrdinalIgnoreCase))return current.Value;
      }
     }
    }
   }catch(IOException){}catch(UnauthorizedAccessException){}
   return DragonStyle.Amber;
  }
  [STAThread]static int Main(string[] args){
   bool check=args.Contains("--check")||args.Contains("--test-input");
   try{
    if(!check){
     bool first;
     wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\MoonWhiteDragon.Keyboard.v1",out first);
     if(!first){wake.Set();return 0;}
    }
    var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
    if(args.Contains("--check")){Paint.Switch(args.Contains("--amber"));return Tests.Check();}
    if(args.Contains("--test-input"))return Tests.InputCheck(app);
    Paint.Switch(KeyboardStyle());Case.Reload();
    var shell=new Shell(false);app.MainWindow=shell;
    var refresh=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(170)};
    refresh.Tick+=delegate{shell.ApplyStyle(KeyboardStyle());};
    refresh.Start();
    shell.Closed+=delegate{app.Shutdown(0);};
    ThreadPool.RegisterWaitForSingleObject(wake,(s,t)=>app.Dispatcher.BeginInvoke(new Action(shell.Restore)),null,-1,false);
    shell.Show();return app.Run();
   }catch(Exception e){
    try{File.WriteAllText(Tests.FileName("键盘检查.txt"),e.ToString());}catch{}
    if(!check)MessageBox.Show("键盘启动失败。"+e.Message,"月影白龙");
    return 1;
   }
  }
 }
}
