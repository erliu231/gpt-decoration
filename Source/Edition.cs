using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Windows.Shapes;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
partial class Studio{
 // Preload the original score from a local WAV. Playback never adjusts system audio.
 static MediaPlayer score;
 static Button soundButton;
 static bool scoreReady;
 static void ScoreInit(){
  soundButton=new Button{Content=opts.Music?"♫  音乐开":"♫  音乐关",Padding=new Thickness(14,6,14,6),Margin=new Thickness(16),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,Background=Brush("#D52E2C41"),Foreground=Brushes.White,BorderThickness=new Thickness(0),Cursor=System.Windows.Input.Cursors.Hand};
  soundButton.Click+=delegate{ToggleMusic();};
  try{
   score=new MediaPlayer();score.Volume=check?0:.65;
   score.MediaOpened+=delegate{scoreReady=true;if(playing&&opts.Music)PlayScore();};
   score.MediaFailed+=delegate{scoreReady=false;soundButton.Content="音乐不可用";};
   score.Open(new Uri(Asset("Moonrise.wav")));
  }catch{scoreReady=false;}
 }
 static void ToggleMusic(){
  opts.Music=!opts.Music;
  soundButton.Content=opts.Music?"♫  音乐开":"♫  音乐关";
  if(opts.Music&&playing)PlayScore();else StopScore();
  SaveOpts();
 }
 static void PlayScore(){
  if(!scoreReady||!playing||!opts.Music)return;
  try{score.Position=watch.Elapsed;score.Play();}catch{}
 }
 static void StopScore(){try{if(score!=null)score.Stop();}catch{}}
 static ComicFrames reel;
 static BitmapSource comicSource;
 static IntPtr currentOwner;
 static long pausedSince,lastGood;
 static void PrepareReel(){
  try{
   reel=new ComicFrames(Asset("comic.mjpg"));
   comicSource=reel.Surface;
  }catch{
   comicSource=new BitmapImage(new Uri(Asset("comic-fallback.jpg")));
  }
 }
 static void UpdateReel(){
  if(reel==null)return;
  IntPtr active=GetForegroundWindow();
  bool focused=currentOwner!=IntPtr.Zero&&(active==currentOwner||(pausedSince==0&&RelatedToOwner(active)));
  reel.Run(focused&&!exiting&&opts.Animate&&opts.Art&&!playing&&margins.Any(p=>p!=null&&p.IsVisible));
 }
 static FrameworkElement Comic(int side){
  var deck=new Grid{Opacity=.79,IsHitTestVisible=false,ClipToBounds=true,OpacityMask=Veil(true,0,0,.053,.98,.16,1,.84,1,.947,.98,1,0)};
  var scene=new Grid{OpacityMask=Veil(false,0,0,.071,1,.92,1,1,0)};
  var brush=new ImageBrush(comicSource){ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,Viewbox=new Rect(.5*side,0,.5,1),Stretch=Stretch.Fill};
  scene.Children.Add(new Rectangle{Fill=brush});
  deck.Children.Add(scene);
  return deck;
 }
 static void FreeMargins(){
  StopPreviewWatch();
  lastSpace=null;currentOwner=IntPtr.Zero;
  for(int i=0;i<2;i++){
   var m=margins[i];margins[i]=null;
   if(m!=null)try{m.Close();}catch{}
  }
 }
 static Window AttachArt(IntPtr owner,int index){
  var view=new Window{Title=MarginName(index),WindowStyle=WindowStyle.None,WindowStartupLocation=WindowStartupLocation.Manual,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,ShowActivated=false,AllowsTransparency=true,IsHitTestVisible=false,Focusable=false,Background=Brushes.Transparent,Content=Comic(index),Width=1,Height=1,Left=-5000,Top=-5000};
  // Use Win32 owner ordering. The host itself is never modified or reparented.
  var helper=new WindowInteropHelper(view);
  helper.Owner=owner;
  view.SourceInitialized+=delegate{IntPtr h=helper.Handle;SetWindowLong(h,-20,GetWindowLong(h,-20)|0x20|0x80|0x08000000);};
  view.Closed+=delegate{if(margins[index]==view){margins[index]=null;lastSpace=null;}};
  return view;
 }
 static void HideArt(){
  lastSpace=null;
  foreach(var panel in margins)if(panel!=null&&panel.IsVisible)panel.Hide();
  RefreshPressWatch();
  UpdateReel();
 }
 static void CutAround(Window panel,DeskSpace space,int side){
  var host=(FrameworkElement)panel.Content;
  if(space.Cutouts[side].Count==0){host.Clip=null;return;}
  var source=PresentationSource.FromVisual(panel);
  if(source==null||source.CompositionTarget==null)return;
  var transform=source.CompositionTarget.TransformFromDevice;
  Geometry area=new RectangleGeometry(Rect.Transform(new Rect(0,0,space.Width,space.Height),transform));
  foreach(Rect obstacle in space.Cutouts[side])
   area=Geometry.Combine(area,new RectangleGeometry(Rect.Transform(obstacle,transform)),GeometryCombineMode.Exclude,null);
  area.Freeze();host.Clip=area;
 }
 // A single bad inspection, a momentary focus handoff or tiny frame jitter
 // must not tear down the artwork. Never retain it on a different layout.
 static bool SameFrame(Bounds a,Bounds b){
  return Math.Abs(a.X-b.X)<=2&&Math.Abs(a.Y-b.Y)<=2&&Math.Abs(a.R-b.R)<=2&&Math.Abs(a.B-b.B)<=2;
 }
 static bool Match(DeskSpace s){
  Bounds f;return s!=null&&IsWindowVisible(s.Handle)&&!IsIconic(s.Handle)&&GetWindowRect(s.Handle,out f)&&SameFrame(f,s.Window);
 }
 static bool CanHold(DeskSpace s,long now,long good){
  return s!=null&&now-good<3300&&Match(s);
 }
 static void DisplayArt(DeskSpace box){
  if(!opts.Art||exiting||playing){HideArt();return;}
  if(box!=null){
   if(!Match(box)||(GetForegroundWindow()!=box.Handle&&!(box.Preview&&box.Handle==currentOwner)))return;
   if(currentOwner!=box.Handle){
    FreeMargins();currentOwner=box.Handle;pausedSince=0;StartPreviewWatch(box.Handle);
   }
  }
  if(!viewerGuard.Accept(box,deskClock.ElapsedMilliseconds)){
   if(lastSpace!=null)HideArt();
   return;
  }
  if(box==null){
   if(CanHold(lastSpace,deskClock.ElapsedMilliseconds,lastGood))return;
   HideArt();return;
  }
  lastGood=deskClock.ElapsedMilliseconds;
  var old=lastSpace;
  for(int i=0;i<2;i++){
   if(i==0?box.SuppressLeft:box.SuppressRight){
    if(margins[i]!=null&&margins[i].IsVisible)margins[i].Hide();
    continue;
   }
   if(margins[i]==null)margins[i]=AttachArt(box.Handle,i);
   var panel=margins[i];
   int x=i==0?box.Left:box.Right;
   bool unchanged=panel.IsVisible&&old!=null&&old.Handle==box.Handle&&Math.Abs(old.Y-box.Y)<2&&old.Width==box.Width&&old.Height==box.Height&&x==(i==0?old.Left:old.Right);
   if(!unchanged){
    var helper=new WindowInteropHelper(panel);
    if(!panel.IsVisible)panel.Show();
    SetWindowPos(helper.Handle,IntPtr.Zero,x,box.Y,box.Width,box.Height,0x0214);
   }
   if(!unchanged||!old.Cutouts[i].SequenceEqual(box.Cutouts[i]))CutAround(panel,box,i);
  }
  lastSpace=box;
  RefreshPressWatch();
  UpdateReel();
 }
 // Focus alone is not a reason to hide owned artwork. Windows places other
 // applications in front of the owner and its two non-topmost companions.
 static bool RelatedToOwner(IntPtr h){
  if(h==IntPtr.Zero||currentOwner==IntPtr.Zero)return false;
  int id,ownerId;
  GetWindowThreadProcessId(h,out id);GetWindowThreadProcessId(currentOwner,out ownerId);
  return id==accessoryPid||GetWindow(h,4)==currentOwner||(id==ownerId&&GetWindow(h,4)!=IntPtr.Zero);
 }
 static readonly int accessoryPid=Process.GetCurrentProcess().Id;
 static async void CheckDesk(object sender,EventArgs args){
  if(exiting)return;
  try{
   long now=deskClock.ElapsedMilliseconds;
   IntPtr active=GetForegroundWindow();
   if(playing||!opts.Art){ReleasePicturePress();if(lastSpace!=null)HideArt();nextMeasure=0;return;}
   if(currentOwner!=IntPtr.Zero&&!IsWindow(currentOwner)){FreeMargins();UpdateReel();}
   if(currentOwner!=IntPtr.Zero&&active!=currentOwner){
    ReleasePicturePress();RefreshPressWatch();
    if(lastSpace!=null&&!Match(lastSpace))HideArt();
    if(RelatedToOwner(active))return;
    if(pausedSince==0)pausedSince=now;
    if(reel!=null&&reel.Running)UpdateReel();
    // Only a second top-level ChatGPT window could replace the current owner.
    int currentPid,foregroundPid;
    GetWindowThreadProcessId(currentOwner,out currentPid);
    GetWindowThreadProcessId(active,out foregroundPid);
    if(currentPid!=foregroundPid)return;
   }else if(pausedSince!=0){pausedSince=0;nextMeasure=0;RefreshPressWatch();UpdateReel();}
   else if(pressTimer!=null&&!pressTimer.IsEnabled&&lastSpace!=null)RefreshPressWatch();
   if(active==IntPtr.Zero||IsIconic(active))return;
   if(lastSpace!=null&&lastSpace.Handle==active&&!Match(lastSpace)){
    Bounds nowAt;
    if(GetWindowRect(active,out nowAt)){
     var o=lastSpace.Window;
     if(nowAt.R-nowAt.X==o.R-o.X&&nowAt.B-nowAt.Y==o.B-o.Y){
      int dx=nowAt.X-o.X,dy=nowAt.Y-o.Y;
      for(int i=0;i<2;i++)if(margins[i]!=null&&margins[i].IsVisible)SetWindowPos(new WindowInteropHelper(margins[i]).Handle,IntPtr.Zero,(i==0?lastSpace.Left:lastSpace.Right)+dx,lastSpace.Y+dy,0,0,0x0215);
      lastSpace.Left+=dx;lastSpace.Right+=dx;lastSpace.Y+=dy;lastSpace.Window=nowAt;
      for(int j=0;j<lastSpace.Pictures.Count;j++){
       Rect r=lastSpace.Pictures[j];r.Offset(dx,dy);lastSpace.Pictures[j]=r;
      }
     }else HideArt();
    }
    nextMeasure=0;
   }
   if(measuring||now<nextMeasure)return;
   measuring=true;
   int revision=viewerGuard.Revision;
   try{
    var result=await Task.Run(()=>MeasureArt(active));
    bool ownerPreview=result!=null&&result.Preview&&active==currentOwner;
    if(!exiting&&(ownerPreview||(revision==viewerGuard.Revision&&GetForegroundWindow()==active&&(result!=null||active==currentOwner))))DisplayArt(result);
   }finally{
    measuring=false;
    long end=deskClock.ElapsedMilliseconds;
    nextMeasure=end+(end<fastUntil?0:pausedSince!=0?1600:viewerGuard.Waiting?155:lastSpace==null?300:525);
   }
  }catch{
   if(!CanHold(lastSpace,deskClock.ElapsedMilliseconds,lastGood))HideArt();
   nextMeasure=deskClock.ElapsedMilliseconds+500;
  }
 }
 [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
 static void StartDesk(){
  try{
   PrepareReel();
   deskTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(90)};
   deskTimer.Tick+=CheckDesk;deskTimer.Start();
  }catch{HideArt();}
 }
}
