using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

partial class Studio {
 static readonly EventWaitHandle[] styleSignals=new EventWaitHandle[3];
 static System.Windows.Threading.DispatcherTimer styleClock;
 static long temporaryPeriod, appliedPeriod;
 static DateTime nextRetry=DateTime.MinValue;
 static bool deferredIntro,chargingTheme;
 const string ClockKey=@"Software\MoonDragonDesk";
 // Anchor night at 19:00 on the preceding date, so midnight never cancels an override.
 static long ThemePeriod(DateTime now){
  return now.Date.AddHours(now.Hour<7?-5:now.Hour<19?7:19).Ticks;
 }
 static bool Daytime(DateTime now){return now.Hour>=7&&now.Hour<19;}
 static bool DueStyle(DateTime now,long selected,bool current){
  return selected==ThemePeriod(now)?current:Daytime(now);
 }
 static void RememberPeriod(long period){
  using(var k=Registry.CurrentUser.CreateSubKey(ClockKey)){
   k.SetValue("ManualPeriod",period,RegistryValueKind.QWord);
  }
  temporaryPeriod=period;
 }
 static void InitialStyle(){
  amber=DragonStyle.Amber;
  try{
   using(var key=Registry.CurrentUser.OpenSubKey(ClockKey))
    if(key!=null)temporaryPeriod=Convert.ToInt64(key.GetValue("ManualPeriod",0L));
   var now=DateTime.Now;
   if(temporaryPeriod!=0&&temporaryPeriod!=ThemePeriod(now))RememberPeriod(0);
   var desired=DueStyle(now,temporaryPeriod,amber);
   ValidateAssets(desired);
   amber=desired;
  }catch(Exception){ /* The timer will retry when the wallpaper library is ready. */ }
 }
 static void FollowClock(){
  if(styleBusy||exiting||playing||menuHeld||pet==null||petRoot.IsMouseCaptureWithin)return;
  var now=DateTime.Now;
  if(appliedPeriod==ThemePeriod(now)||DateTime.UtcNow<nextRetry)return;
  SwitchScene(DueStyle(now,temporaryPeriod,amber),false,true);
 }
 static string skinDirectory{get{return Path.Combine(root,"拼音皮肤");}}
 static string EditionName(bool warm){return warm?"琥珀龙娘 · 烬金书阁":"月影白龙 · 星海之约";}
 static void StyleCommands(){
  SetStyleTitles();
  if(amber)ColorMagic();
  for(int j=0;j<3;j++){
   int index=j;
   var signal=styleSignals[j]=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\MoonDragon.Switch."+new[]{"Moon","Amber","Auto"}[index]);
   ThreadPool.RegisterWaitForSingleObject(signal,(s,t)=>app.Dispatcher.BeginInvoke(new Action(()=>{
    if(index==2)SwitchScene(Daytime(DateTime.Now),false,false);else SwitchScene(index==1);
   })),null,-1,false);
  }
  styleClock=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(10)};
  styleClock.Tick+=delegate{FollowClock();};styleClock.Start();
  app.Startup+=delegate{app.Dispatcher.BeginInvoke(new Action(FollowClock));};
 }
 static void StyleMenu(ContextMenu menu){
  var themes=new MenuItem{Header=styleBusy?"正在切换整套主题…":"整套主题 · "+DragonStyle.Name(amber),IsEnabled=!styleBusy&&!playing,Padding=new Thickness(10,6,18,6)};
  var now=DateTime.Now;
  bool manual=temporaryPeriod==ThemePeriod(now);
  var auto=new MenuItem{Header="跟随时间    07:00 琥珀  /  19:00 月影",IsChecked=!manual,Padding=new Thickness(10,6,18,6)};
  auto.Click+=delegate{SwitchScene(Daytime(DateTime.Now),false,false);};
  themes.Items.Add(auto);
  themes.Items.Add(new Separator());
  themes.Items.Add(new MenuItem{Header="临时切换至 "+(Daytime(now)?"19:00":"07:00"),IsEnabled=false,Padding=new Thickness(10,4,18,4)});
  for(int i=0;i<2;i++){
   bool warm=i==1;
   var option=new MenuItem{Header=EditionName(warm),IsChecked=manual&&amber==warm,Padding=new Thickness(10,6,18,6)};
   option.Click+=delegate{SwitchScene(warm);};themes.Items.Add(option);
  }
  menu.Items.Add(themes);
  menu.Items.Add(new Separator());
 }
 static string LivelyFolder(bool warm){
  return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Lively Wallpaper\Library\wallpapers",warm?"MoonGPT-AmberLibrary-20261228":"MoonGPT-StarLake-20261227");
 }
 static void ValidateAssets(bool warm){
  string dir=Path.Combine(root,"Assets",warm?"Amber":"");
  string[] sprites=warm?new[]{"Lady.png","Chibi.png","Travel.png","Keys.png"}:new[]{"petHD.png","lady.png","lady-more.png","travel-q.png","travel-lady.png"};
  foreach(var item in sprites.Concat(new[]{"comic.mjpg","intro.mjpg","Moonrise.wav"})){
   var f=new FileInfo(Path.Combine(dir,item));
   if(!f.Exists||f.Length<1000)throw new FileNotFoundException("缺少主题素材 "+item);
  }
  if(!File.Exists(CandidateMaster(warm)))throw new IOException("缺少输入法皮肤");
  if(!File.Exists(Path.Combine(LivelyFolder(warm),"LivelyInfo.json"))||!File.Exists(Path.Combine(LivelyFolder(warm),warm?"烬金书阁.mp4":"星海之约.mp4")))throw new IOException("未找到 Lively 动态壁纸");
 }
 static bool PlayingWallpaper(string folder){
  var layout=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Lively Wallpaper\WallpaperLayout.json");
  try{return File.ReadAllText(layout).Replace(@"\\",@"\").IndexOf(folder,StringComparison.OrdinalIgnoreCase)>=0;}catch(IOException){return false;}
 }
 static void SetMovingWallpaper(bool warm,bool skipCurrent=false){
  string requested=LivelyFolder(warm);
  string appPath=@"D:\壁纸\Lively Wallpaper\Lively.exe";
  using(var running=Process.GetProcessesByName("Lively").FirstOrDefault()){
   if(running!=null){
    if(PlayingWallpaper(requested))return;
    appPath=running.MainModule.FileName;
   }
   else{
    if(!File.Exists(appPath))throw new IOException("未找到 Lively");
    using(var launched=Process.Start(new ProcessStartInfo(appPath,"--showApp false"){WindowStyle=ProcessWindowStyle.Hidden}))Thread.Sleep(3000);
   }
  }
  using(var control=Process.Start(new ProcessStartInfo(appPath,"setwp --file \""+requested+"\" --monitor 1"){WindowStyle=ProcessWindowStyle.Hidden})){
   for(int j=0;j<145;j++){
    if(PlayingWallpaper(requested))return;
    Thread.Sleep(j<20?35:80);
   }
  }
  throw new IOException("Lively 没有确认切换，请检查壁纸库");
 }
 // Use the custom text-input theme only. Writing a different path and accent
 // in one update lets Windows refresh its native selection indicator in place.
 static void SetCandidate(bool warm){
  const string bg="ChineseSimplifiedImeBackgroundImagePath",updating="KeyboardTheme_Updating";
  string amberPath=CandidateMaster(true),desired=warm?amberPath:CandidatePath;
  string[] fields={"AccentColor","ChineseSimplifiedImeTextColor","KeyLabelColor","SuggestionTextColor","KeyColor","KeyboardBackgroundSolidColor"};
  string[] cool={"187,165,255","251,250,255","238,234,254","238,234,254","61,56,92","25,24,47"};
  string[] gold={"255,210,66","255,246,224","255,240,221","255,240,221","89,60,43","33,25,22"};
  string[] target=warm?gold:cool;
  bool changed=false;
  using(var host=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\TabletTip\1.7",true)){
   if(host==null||!String.Equals(host.GetValue("SelectedThemeName") as string,"CustomTheme",StringComparison.OrdinalIgnoreCase))return;
   if(Convert.ToInt32(host.GetValue(updating,0))!=0)throw new IOException("输入法主题正在更新");
   bool marked=false;
   try{
    foreach(string id in new[]{"UserCustomTheme","SelectedThemeDark","SelectedThemeLight"}){
     using(var k=host.OpenSubKey(id,true)){
      string current=k==null?null:k.GetValue(bg) as string;
      if(!String.Equals(current,CandidatePath,StringComparison.OrdinalIgnoreCase)&&!String.Equals(current,amberPath,StringComparison.OrdinalIgnoreCase)){
       if(id=="UserCustomTheme")return;
       continue;
      }
      if(id=="UserCustomTheme"&&!warm)changed=EnsureMoonPicture();
      bool pathChange=!String.Equals(current,desired,StringComparison.OrdinalIgnoreCase);
      var edit=new bool[fields.Length];
      for(int i=0;i<fields.Length;i++){
       string existing=k.GetValue(fields[i]) as string;
       bool ours=existing==cool[i]||existing==gold[i]||(i==0&&existing=="255,180,88");
       edit[i]=ours&&existing!=target[i];
      }
      if(!pathChange&&!edit.Any(v=>v))continue;
      if(!marked){host.SetValue(updating,1,RegistryValueKind.DWord);marked=true;}
      if(pathChange)k.SetValue(bg,desired,RegistryValueKind.String);
      for(int i=0;i<fields.Length;i++)if(edit[i])k.SetValue(fields[i],target[i],RegistryValueKind.String);
      changed=true;
     }
    }
   }finally{if(marked)host.SetValue(updating,0,RegistryValueKind.DWord);}
  }
  if(changed||InputRefresh.Pending(warm))InputRefresh.Ready(warm);
 }
 // Only replace the palette fields in the existing dark theme. Never replace unrelated TOML.
 static string Palette(string content,bool warm){
  var section=new Regex(@"(?ms)^\[desktop\.appearanceDarkChromeTheme(?<semantic>\.semanticColors)?\][^\r\n]*\r?\n.*?(?=^\[|\z)");
  return section.Replace(content,delegate(Match m){
   bool semantic=m.Groups["semantic"].Success;
   return Regex.Replace(m.Value,@"(?m)^(?<start>\s*(?<key>accent|ink|surface|diffAdded|diffRemoved|skill)\s*=\s*""\#)[A-Fa-f0-9]{6}(?="")",delegate(Match k){
    string id=k.Groups["key"].Value;
    if(semantic!=(id=="diffAdded"||id=="diffRemoved"||id=="skill"))return k.Value;
    string code=id=="accent"?(warm?"ffb458":"bea6ff"):id=="ink"?(warm?"fff0dd":"edeefa"):id=="surface"?(warm?"211916":"141527"):id=="diffAdded"?(warm?"9ddfa1":"78e4ca"):id=="diffRemoved"?(warm?"ffa189":"ff91ae"):(warm?"ffc17b":"c99afa");
    return k.Groups["start"].Value+code;
   });
  });
 }
 static void SetAppearance(bool warm){
  string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),@".codex\config.toml");
  if(!File.Exists(path))return;
  for(int attempt=0;attempt<3;attempt++){
   string original=File.ReadAllText(path),updated=Palette(original,warm);
   if(updated==original)return;
   string staging=path+".theme-"+Guid.NewGuid().ToString("N");
   try{
    File.WriteAllText(staging,updated,new UTF8Encoding(false));
    if(File.ReadAllText(path)!=original)continue;
    File.Replace(staging,path,null);return;
   }finally{if(File.Exists(staging))File.Delete(staging);}
  }
  throw new IOException("外观配置正在更新，请稍后再切换");
 }
 static async void SwitchScene(bool warm,bool manual=true,bool silent=false){
  if(styleBusy||playing||exiting)return;
  bool previous=DragonStyle.Amber;bool applied=false;
  var period=ThemePeriod(DateTime.Now);
  styleBusy=true;
  Exception failure=null;
  try{
   try{
   while(InputRefresh.Selecting()){
    await Task.Delay(40);
    if(exiting)return;
    if(ThemePeriod(DateTime.Now)!=period)return;
   }
   ValidateAssets(warm);
   if(!silent){
    chargingTheme=warm!=amber;
    if(chargingTheme)ColorMagic(warm);
    NewGesture(true);
   }
   applied=true;
   var wallpaper=Task.Run(()=>SetMovingWallpaper(warm,silent));
   var candidate=Task.Run(()=>SetCandidate(warm));
   var palette=Task.Run(()=>SetAppearance(warm));
   try{
    await candidate;
    if(exiting)return;
    chargingTheme=false;
    if(amber!=warm){LoadStyle(warm);if(!silent)NewGesture(true);}
    DragonStyle.Amber=warm;
   }catch(Exception applyError){failure=applyError;}
   await Task.WhenAll(wallpaper,palette);
   if(failure!=null)throw failure;
   if(exiting)return;
   RememberPeriod(manual?period:temporaryPeriod==period&&silent?period:0);
   appliedPeriod=period;nextRetry=DateTime.MinValue;

   }catch(Exception error){failure=error;}
   if(failure==null)return;
   string status="";
   if(applied&&!exiting){
    try{LoadStyle(previous);DragonStyle.Amber=previous;
     await Task.Run(delegate{SetCandidate(previous);SetMovingWallpaper(previous);SetAppearance(previous);});
    }catch(Exception undo){status="\n恢复时请检查 "+undo.Message;}
   }
   nextRetry=DateTime.UtcNow.AddMinutes(1);
   if(!exiting&&!silent)MessageBox.Show(failure.Message+status,"主题切换未完成");
   if(silent)try{File.WriteAllText(Path.Combine(root,@"检查\自动切换异常.txt"),DateTime.Now+" "+failure.Message+status);}catch(Exception){}
  }finally{
   chargingTheme=false;styleBusy=false;
   if(deferredIntro&&!exiting){deferredIntro=false;EntryPlay(false);}
  }
 }
 static int CheckStyles(){
  var start=new DateTime(2026,12,31,7,0,0);
  for(int i=-1;i<2881;i++){
   var now=start.AddMinutes(i);
   bool day=i>=0&&i%1440<720;
   if(DueStyle(now,0,!day)!=day||DueStyle(now,ThemePeriod(now),!day)==day||
      (ThemePeriod(now)!=ThemePeriod(now.AddMinutes(-1)))!=(i%720==0))throw new Exception("time boundary "+now);
  }
  if(ThemePeriod(start.AddHours(12))!=ThemePeriod(start.AddHours(23))||ThemePeriod(start)==ThemePeriod(start.AddDays(1)))throw new Exception("resume");
  official=true;app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  BuildEntry();BuildPet();PrepareReel();
  var test="[desktop.appearanceDarkChromeTheme]\naccent = \"#bea6ff\"\nsurface = \"#141527\"\n[other]\naccent = \"#aaccdd\"\n";
  if(!Palette(test,true).Contains("#ffb458")||!Palette(test,true).Contains("#aaccdd")||Palette(Palette(test,true),false)!=test)throw new Exception("palette");
  foreach(bool warm in new[]{true,false,true}){
   ValidateAssets(warm);LoadStyle(warm);
   if(reel==null||poses[0]==null||ladyFrames[5]==null||cels[1,7]==null||amber!=warm)throw new Exception("sprites");
   LoadFilm();if(starts.Count!=401)throw new Exception("intro "+starts.Count);
   Decode(0);Decode(399);filmBytes=null;
   var t=Menu();StyleMenu(t);if(((MenuItem)t.Items[0]).Items.Count!=5)throw new Exception("menu");
  }
  var drawing=new DrawingVisual();int w=225,h=395;
  using(var dc=drawing.RenderOpen()){
   dc.DrawRectangle(Brush("#251A15"),null,new Rect(0,0,w*6,h*2));
   for(int i=0;i<12;i++){
    bool travel=i>=6;
    grown=travel?i>=9:i>=2;
    changeFrom=-20;gesture=i==1?2:i==3?1:i==4?4:i==5?5:0;
    nowPet=2.1;gestureFrom=1;gestureEnd=3.3;blinkEnd=0;
    RenderForms();
    if(travel){
     idleLayer.Visibility=Visibility.Hidden;roaming.Visibility=Visibility.Visible;roaming.Opacity=1;
     flying=i%3!=0;strideCount=2;ShowTravel(.2,.0,(i%3==2?.56:.02),.9);
    }
    var size=new Size(pet.Width,pet.Height);
    petRoot.InvalidateMeasure();roaming.InvalidateMeasure();roaming.InvalidateArrange();
    petRoot.Measure(size);petRoot.Arrange(new Rect(size));petRoot.UpdateLayout();
    if(travel){
     traveller.Measure(new Size(traveller.Width,traveller.Height));
     traveller.Arrange(new Rect(Canvas.GetLeft(traveller),Canvas.GetTop(traveller),traveller.Width,traveller.Height));
    }
    var b=new RenderTargetBitmap(300,h,144,144,PixelFormats.Pbgra32);b.Render(petRoot);
    dc.DrawImage(b,new Rect(w*(i%6)-37,h*(i/6),300,h));
   }
  }
  var bmp=new RenderTargetBitmap(w*6,h*2,96,96,PixelFormats.Pbgra32);bmp.Render(drawing);
  var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
  using(var f=File.Create(Path.Combine(root,@"双龙主题\预览\琥珀动作.png")))enc.Save(f);
  reel.Close();score.Close();
  File.WriteAllText(Path.Combine(root,@"检查\styles.txt"),"07:00 / 19:00, 2882 minute samples, manual override, midnight, resume and new year OK. Moon > Amber > Moon > Amber, menu, sprites, 400 intro frames and palette roundtrip OK.");
  return 0;
 }
}





