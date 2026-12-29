using System;
using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
partial class Studio {
 static Image chibi;
 static WriteableBitmap sprite;
 static byte[] motion;
 static int pos=8,spell=0;
 
 static int Step(){
  if(busy){
   if(pos<270 || pos>329)pos=270;
   else if(pos==329)pos=296;else pos++;
  }else if(pos>=270){
   if(pos<295)pos++;
   else if(pos<330)pos=330;
   else if(pos>=353)pos=12;
   else pos++;
  }else if(spell>0){pos=135;spell=0;}
  else if(pos>=262)pos=12;
  else pos++;
  return pos;
 }
 static void PlacePet(){
  var b=SystemParameters.WorkArea;double size=Math.Max(80,Math.Min(255,opts.Size));
  if(travelling)StopTrip(5);
  pet.Width=roamReady?size*RoamWidth:size;pet.Height=dualForm?size*FormHeight:size;
  if(dualForm)SizeForms(size);
  pet.Left=Math.Max(b.Left,Math.Min(b.Right-pet.Width,opts.X-(pet.Width-size)*.5));
  double top=opts.Y<0?b.Top+b.Height*.40:opts.Y;
  pet.Top=Math.Max(b.Top,Math.Min(b.Bottom-pet.Height,top+size-pet.Height));
  pet.Topmost=opts.Top;
 }
 static void SetPetText(){
  T("PetLabel").Text=opts.Pet?"隐藏桌宠":"显示桌宠";
  B("CloseBtn").ToolTip=opts.Pet?"收起到桌宠":"退出月影白龙";
 }
 static void TogglePet(){
  opts.Pet=!opts.Pet;
  if(opts.Pet){PlacePet();pet.Show();}
  else {if(!win.IsVisible)Open(false);pet.Hide();}
  SetPetText();SaveOpts();
 }
 static void BuildPet(){
  motion=new byte[375*78400];int off=0;
  using(var z=new DeflateStream(File.OpenRead(Asset("pet.dat")),CompressionMode.Decompress)){
   while(off<motion.Length){int n=z.Read(motion,off,motion.Length-off);if(n==0)throw new IOException("桌宠动画不完整");off+=n;}
  }
  sprite=new WriteableBitmap(140,140,96,96,PixelFormats.Bgra32,null);
  chibi=new Image{Source=sprite,Stretch=Stretch.Uniform,Cursor=Cursors.Hand,ToolTip="双击聊天  ·  拖动移位  ·  右键菜单"};
  RenderOptions.SetBitmapScalingMode(chibi,BitmapScalingMode.HighQuality);
  HDInit();
  if(official)InitForms();
  pet=new Window{Title="月影白龙 · 桌宠",WindowStyle=WindowStyle.None,AllowsTransparency=true,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,ShowActivated=false,Background=Brushes.Transparent,Content=petRoot};
  pet.Closing+=(s,e)=>{if(!exiting){e.Cancel=true;if(official)pet.Dispatcher.BeginInvoke(new Action(ExitEntry));else TogglePet();}};
  PlacePet();if(!official)SetPetText();
  Point down=new Point();
  bool dragging=false,shifted=false;
  petRoot.MouseLeftButtonDown+=(s,e)=>{
   if(e.ClickCount>=2){dragging=false;petRoot.ReleaseMouseCapture();if(official)EndEntry();else Open(false);return;}
   down=e.GetPosition(petRoot);dragging=true;shifted=false;petRoot.CaptureMouse();
  };
  petRoot.MouseMove+=(s,e)=>{
   if(!dragging || e.LeftButton!=MouseButtonState.Pressed)return;
   Point pt=e.GetPosition(petRoot);
   if(!shifted&&(pt-down).Length<3)return;
   shifted=true;pet.Left+=pt.X-down.X;pet.Top+=pt.Y-down.Y;
  };
  petRoot.MouseLeftButtonUp+=delegate{
   if(!dragging)return;
   dragging=false;petRoot.ReleaseMouseCapture();if(!shifted)return;
   if(roamReady){StopTrip(8);firstTrip=false;}
   opts.X=pet.Left+(pet.Width-opts.Size)*.5;opts.Y=pet.Top+pet.Height-opts.Size;PlacePet();SaveOpts();
  };
  petRoot.LostMouseCapture+=delegate{dragging=false;};
  petRoot.MouseRightButtonUp+=delegate{
   if(official){EntryMenu();return;}
   var menu=Menu();menu.PlacementTarget=chibi;
   Item(menu,"打开聊天",()=>Open(false));
   Item(menu,"施展魔法",()=>spell=1);
   Item(menu,"重播登场",()=>{Open(false);PlayIntro();});
   menu.Items.Add(new Separator());
   Item(menu,"高清重绘",()=>{opts.HD=!opts.HD;Frame(pos);SaveOpts();},opts.HD);
   Item(menu,"始终置顶",()=>{opts.Top=!opts.Top;PlacePet();SaveOpts();},opts.Top);
   foreach(int px in new[]{100,140,190}){int sz=px;Item(menu,px==100?"小号":px==140?"标准":"大号",()=>{opts.Size=sz;PlacePet();SaveOpts();},Math.Abs(opts.Size-px)<1);}
   menu.Items.Add(new Separator());
   Item(menu,"隐藏桌宠",TogglePet);Item(menu,"退出月影白龙",Quit);menu.IsOpen=true;
  };
  tick=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(dualForm?33:66)};
  tick.Tick+=delegate{if(pet.IsVisible){if(dualForm)TickForms(dragging);else Frame(Step());}};
  pet.IsVisibleChanged+=delegate{if(pet.IsVisible){if(dualForm)formClock.Restart();tick.Start();}else tick.Stop();};
 }
}


