using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Star=System.Windows.Shapes.Path;
using Oval=System.Windows.Shapes.Ellipse;
partial class Studio {
 const double FormHeight=1.86, Period=30, ChangeTime=1.24;
 static readonly Stopwatch formClock=new Stopwatch();
 static readonly Random gestures=new Random();
 static readonly BitmapSource[] ladyFrames=new BitmapSource[6];
 static readonly int[][] poseBag={new[]{2,3,6},new[]{1,2,4,5}};
 static readonly int[] bagCursor={3,4},lastGesture={-1,-1};
 static Grid little;
 static Image lady;
 static Canvas dust;
 static bool dualForm, grown, menuHeld;
 static double nowPet, nextChange, nextMove, nextBlink, blinkEnd, gestureFrom, gestureEnd, changeFrom=-100;
 static int gesture, oldFrame;
 static readonly TranslateTransform bob=new TranslateTransform();
 static readonly RotateTransform sway=new RotateTransform();
 static readonly ScaleTransform littleScale=new ScaleTransform(), tallScale=new ScaleTransform();
 static readonly Star[] motes=new Star[26];
 static readonly ScaleTransform[] moteSize=new ScaleTransform[26];
 static readonly RotateTransform[] moteSpin=new RotateTransform[26];
 static readonly Oval[] rings=new Oval[2];
 static Oval bloom;
 static BitmapSource ReadCelFile(string name){
  var im=new BitmapImage();
  im.BeginInit();im.CacheOption=BitmapCacheOption.OnLoad;im.UriSource=new Uri(Asset(name));im.EndInit();im.Freeze();
  if(im.PixelWidth<900||im.PixelHeight<600)throw new InvalidDataException("角色立绘尺寸异常");
  return im;
 }
 static void InitForms(){
  // If optional sprites have been moved, the existing pet still starts.
  try{
   if(amber)ReadAmberPeople();else for(int row=0;row<2;row++){
    var sheet=ReadCelFile(row==0?"lady.png":"lady-more.png");
    for(int i=0;i<3;i++){
     int x=i*sheet.PixelWidth/3;
     var tile=new CroppedBitmap(sheet,new Int32Rect(x,0,(i+1)*sheet.PixelWidth/3-x,sheet.PixelHeight));
     tile.Freeze();ladyFrames[row*3+i]=tile;
    }
   }
  }catch(Exception){if(check)throw;return;}
  dualForm=true;
  little=petRoot;
  little.Background=null;little.VerticalAlignment=VerticalAlignment.Bottom;
  little.RenderTransformOrigin=new Point(.5,.90);little.RenderTransform=littleScale;
  petRoot=new Grid{ClipToBounds=true,UseLayoutRounding=true};
  petRoot.Children.Add(little);
  var move=new TransformGroup();
  move.Children.Add(tallScale);move.Children.Add(sway);move.Children.Add(bob);
  lady=new Image{Source=ladyFrames[0],Stretch=Stretch.Uniform,Cursor=Cursors.Hand,
   RenderTransformOrigin=new Point(.5,.98),RenderTransform=move,ToolTip="双击打开 ChatGPT  ·  拖动移位  ·  右键变身"};
  RenderOptions.SetBitmapScalingMode(lady,BitmapScalingMode.HighQuality);
  petRoot.Children.Add(lady);
  dust=new Canvas{Width=200,Height=372,IsHitTestVisible=false};
  petRoot.Children.Add(new Viewbox{Child=dust,Stretch=Stretch.Fill,IsHitTestVisible=false});
  var glow=new RadialGradientBrush();
  glow.GradientStops.Add(new GradientStop(Color.FromArgb(245,255,253,255),0));
  glow.GradientStops.Add(new GradientStop(Color.FromArgb(181,193,171,255),.37));
  glow.GradientStops.Add(new GradientStop(Color.FromArgb(0,186,142,255),1));
  glow.Freeze();
  bloom=new Oval{Width=192,Height=238,Fill=glow,Opacity=0};dust.Children.Add(bloom);Canvas.SetLeft(bloom,4);
  for(int i=0;i<2;i++){
   var ring=new Oval{Stroke=Brush(i==0?"#C8FFF4":"#EFE1FF"),StrokeThickness=1.9,Opacity=0,
    RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform(i==0?-12:10)};
   rings[i]=ring;dust.Children.Add(ring);
  }
  var shape=Geometry.Parse("M0,-10 C1,-2 2,-1 7,0 C2,1 1,2 0,10 C-1,2 -2,1 -7,0 C-2,-1 -1,-2 0,-10 Z");shape.Freeze();
  for(int i=0;i<motes.Length;i++){
   var t=new TransformGroup();
   t.Children.Add(moteSize[i]=new ScaleTransform());
   t.Children.Add(moteSpin[i]=new RotateTransform());
   var s=new Star{Data=shape,Fill=Brush(new[]{"#FFF1C9","#CDFFF5","#F9E0FF","#FFFFFF"}[i%4]),
    Stroke=Brush("#AA9062CD"),StrokeThickness=1.1,Opacity=0,RenderTransform=t};
   motes[i]=s;dust.Children.Add(s);
  }
  if(opts.PetForm<0||opts.PetForm>2)opts.PetForm=0;
  if(amber)ColorMagic();
  grown=opts.PetForm==2;
  nextChange=opts.PetForm==0?5.5:Double.PositiveInfinity;
  nextMove=2;nextBlink=1.11;
  InitRoam();
  SizeForms(opts.Size);RenderForms();
 }
 static void SizeForms(double w){
  // Both figures share a baseline. The transparent window never resizes mid-transition.
  little.Width=little.Height=w;
  if(roamReady)idleLayer.Width=w;
  lady.Margin=new Thickness(w*.068,w*.048,w*.068,w*.077);
  chibi.Margin=new Thickness(amber||opts.HD?w*.062:0);
 }
 static double Clamp01(double t){return Math.Min(1,Math.Max(0,t));}
 static double EasePet(double t){t=Clamp01(t);return t*t*(3-2*t);}
 static double BetweenPet(double lo,double hi){return lo+(hi-lo)*gestures.NextDouble();}
 static int PickPose(){
  int k=grown?1:0;
  int[] bag=poseBag[k];
  if(bagCursor[k]>=bag.Length){
   for(int j=bag.Length-1;j>0;j--){
    int r=gestures.Next(j+1);int v=bag[j];bag[j]=bag[r];bag[r]=v;
   }
   if(bag[0]==lastGesture[k]){int v=bag[0];bag[0]=bag[1];bag[1]=v;}
   bagCursor[k]=0;
  }
  return lastGesture[k]=bag[bagCursor[k]++];
 }
 static void NewGesture(bool cast){
  if(travelling)StopTrip(5);
  gesture=cast?6:PickPose();
  gestureFrom=nowPet;
  double seconds=gesture==4?BetweenPet(3.7,4.6):gesture==3?BetweenPet(2.6,3.9):gesture==1?1.83:gesture==5?2.45:2.14;
  gestureEnd=nowPet+seconds;
  nextMove=gestureEnd+BetweenPet(2.6,4.1);
  nextBlink=gestureEnd+BetweenPet(.75,1.65);blinkEnd=0;
 }
 static void SetForm(bool adult){
  if(adult!=grown){
   if(travelling)StopTrip(4);
   changeFrom=nowPet;grown=adult;
   gesture=0;gestureEnd=0;blinkEnd=0;spell=0;
   nextMove=nowPet+2.6;nextBlink=nowPet+1.89;
  }
  nextChange=opts.PetForm==0?nowPet+Period:Double.PositiveInfinity;
 }
 static void ChooseForm(int mode){
  opts.PetForm=mode;SetForm(mode==0?grown:mode==2);SaveOpts();
 }
 static void AddFormItems(ContextMenu menu){
  menu.Opened+=delegate{menuHeld=true;};
  menu.Closed+=delegate{menuHeld=false;formClock.Restart();};
  Item(menu,grown?"变成 Q 版":"变成成年龙女",delegate{
   if(opts.PetForm!=0)opts.PetForm=grown?1:2;
   SetForm(!grown);SaveOpts();
  });
  Item(menu,"换个动作",()=>NewGesture(false));
  var mode=new MenuItem{Header="变身方式",Padding=new Thickness(10,6,18,6)};
  string[] title={"自动变身 · 每 30 秒","固定为 Q 版","固定为成年龙女"};
  for(int i=0;i<3;i++){
   int v=i;
   var item=new MenuItem{Header=title[i],IsChecked=opts.PetForm==v,Padding=new Thickness(10,6,18,6)};
   item.Click+=delegate{ChooseForm(v);};mode.Items.Add(item);
  }
  menu.Items.Add(mode);
  if(roamReady)AddRoamItems(menu);
  menu.Items.Add(new Separator());
 }
 static void TickForms(bool held){
  double delta=formClock.Elapsed.TotalSeconds;formClock.Restart();
  if(held||menuHeld||PauseForPointer(delta))return;
  AdvanceForms(Math.Min(delta,.24));
 }
 static void AdvanceForms(double seconds){
  nowPet+=seconds;
  if(opts.PetForm==0&&nowPet>=nextChange)SetForm(!grown);
  bool changing=nowPet-changeFrom<ChangeTime;
  if(roamReady&&(!check||testingRoam)&&!changing&&spell==0&&AdvanceRoam(seconds))return;
  if(!changing){
   if(gesture!=0&&nowPet>=gestureEnd)gesture=0;
   if(spell!=0){spell=0;NewGesture(true);}
   else if(nowPet>=nextMove&&nextChange-nowPet>2.0)NewGesture(false);
   if(nowPet>=nextBlink&&gesture==0){
    blinkEnd=nowPet+.165;nextBlink=nowPet+BetweenPet(2.8,4.9);
   }
  }
  RenderForms();
 }

 static void RenderForms(){
  double u=Clamp01((nowPet-changeFrom)/ChangeTime);
  double mix=EasePet((u-.23)/.54);
  double tall=grown?mix:1-mix;
  double lift=Math.Sin(2.02*nowPet)+.24*Math.Sin(3.6*nowPet);
  double beat=gesture==0?0:Clamp01((nowPet-gestureFrom)/Math.Max(.01,gestureEnd-gestureFrom));
  double accent=gesture==0?0:Math.Sin(Math.PI*beat);
  bool blink=nowPet<blinkEnd&&gesture==0;
  double scale=opts.Size/140;
  little.Opacity=1-tall;lady.Opacity=tall;
  little.IsHitTestVisible=tall<.5;lady.IsHitTestVisible=tall>=.5;
  little.Visibility=tall==1?Visibility.Hidden:Visibility.Visible;
  lady.Visibility=tall==0?Visibility.Hidden:Visibility.Visible;
  littleScale.ScaleX=littleScale.ScaleY=1-.30*tall;
  tallScale.ScaleX=tallScale.ScaleY=.68+.32*tall;
  if(tall<1){
   if(!opts.HD&&!amber){
    int f=(int)(nowPet*15);if(f!=oldFrame||chibi.Source!=sprite){oldFrame=f;Frame(Step());}
   }else{
    magic.Visibility=Visibility.Collapsed;
    chibi.Margin=new Thickness(opts.Size*.062);
    int pose=blink?1:(gesture==2||gesture==6)?2:gesture==3?3:0;
    chibi.Source=poses[pose];
    double bounce=gesture==3?.75*Math.Cos(15*nowPet):gesture==2?Math.Abs(Math.Sin(beat*Math.PI*2))*3.3:gesture==6?5.6*accent:0;
    floating.Y=scale*(1.53*lift-bounce);
    tilt.Angle=gesture==2?2.2*Math.Sin(beat*Math.PI*4):gesture==3?1.3*accent:0;
   }
  }
  if(tall>0){
   int pose=blink?3:(gesture==6?0:gesture);
   lady.Source=ladyFrames[pose];
   double bow=gesture==1?4.5*accent:0;
   double rise=gesture==6?4*accent:gesture==5?1.7*accent:0;
   bob.Y=scale*(2.15*lift+bow-rise);
   sway.Angle=.46*Math.Sin(nowPet*1.44)+(gesture==2?1.25*Math.Sin(beat*Math.PI*4):gesture==1?-1.22*accent:0);
  }
  DrawPetStars(u,beat,accent,tall);
 }
 static void Light(int i,double x,double y,double radius,double opacity,double rotation){
  Star star=motes[i];star.Opacity=Clamp01(opacity);
  if(star.Opacity<.01)return;
  Canvas.SetLeft(star,x);Canvas.SetTop(star,y);
  moteSize[i].ScaleX=moteSize[i].ScaleY=radius;
  moteSpin[i].Angle=rotation;
 }
 static void DrawPetStars(double u,double beat,double accent,double tall){
  bool changing=u<1;
  double flash=changing?Math.Pow(Math.Sin(u*Math.PI),2):0;
  // Use the destination colour from the first frame of a manual theme change.
  bool charge=chargingTheme&&!changing;
  if(charge)flash=.42+.24*Math.Sin(beat*Math.PI);
  bloom.Opacity=flash*.87;Canvas.SetTop(bloom,135-73*tall);
  for(int i=0;i<rings.Length;i++){
   var o=rings[i];o.Opacity=flash*.89;
   if(charge){
    double radiusNow=70+12*Math.Cos(beat*9+i*Math.PI);
    o.Width=radiusNow*2;o.Height=radiusNow*.48;
    Canvas.SetLeft(o,100-radiusNow);
    Canvas.SetTop(o,320-(grown?260:116)*(.5+.5*Math.Cos(beat*5+i*.8))-o.Height*.5);
    continue;
   }
   if(!changing)continue;
   double h=EasePet((u-.11*i)/.89);
   double radius=54+40*flash-14*i;
   o.Width=radius*2;o.Height=radius*.49;
   Canvas.SetLeft(o,100-radius);
   Canvas.SetTop(o,(grown?328-286*h:45+282*h)-o.Height*.5);
  }
  for(int i=0;i<motes.Length;i++){
   double seed=i*2.399963;
   if(changing||gesture==6){
    double v=changing?u:beat;
    double energy=changing?Math.Sin(v*Math.PI):accent;
    double phi=seed+v*4.45;
    double drift=(i*.618034+v*.69)%1;
    double bottom=350-(grown?302:155)*drift;
    double cy=changing?(grown?322-243*v:77+243*v):bottom;
    double y=cy+Math.Sin(phi*2.1)*(changing?65:17)+38*((i%5)*.25-.5);
    double r=(38+49*energy)*(.91+.09*Math.Cos(seed*6));
    Light(i,100+r*Math.Cos(phi),y,(.43+.64*Math.Abs(Math.Cos(seed)))*energy,2*energy*Math.Sin(drift*Math.PI),seed*45+v*170);
   }else if(i<7){
    double tw=.5+.5*Math.Cos(nowPet*(2.18+i*.18)+seed*4);
    double x=100+(i%2==0?-1:1)*(75+14*Math.Sin(nowPet*1.33+seed));
    double y=341-(grown?291:142)*((i*.618034+nowPet*.11)%1);
    double edge=Clamp01((341-y)/30)*Clamp01((y-(grown?50:199))/27);
    Light(i,x,y,.21+.41*tw,edge*tw*.84,20*Math.Sin(nowPet+seed));
   }else if(i==7&&grown&&(gesture==0||gesture==6)){
    Light(i,47,64+bob.Y*200/opts.Size,.56+.36*Math.Sin(nowPet*3.8),.74,nowPet*37);
   }else if(i<11&&i>=7&&grown&&gesture==5){
    double f=(beat*1.38+(i-7)*.25)%1;
    Light(i,99+(i-8.5)*(7+12*f),95-68*f,(.5+.33*f)*accent,Math.Sin(f*Math.PI)*accent,20*Math.Sin(seed+nowPet));
   }else if(i<11&&i>=7&&(gesture==3||gesture==4)){
    Light(i,88+(i-7)*8,grown?118:284,.32,.5+.48*Math.Sin(nowPet*6-i*1.3),0);
   }else motes[i].Opacity=0;
  }
 }
}


