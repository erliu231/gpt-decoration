using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Spark=System.Windows.Shapes.Path;
partial class Studio {
 const double RoamWidth=1.42;
 static bool roamReady,testingRoam,travelling,flying,firstTrip=true;
 static Grid idleLayer;
 static Canvas roaming;
 static Image traveller;
 static readonly ScaleTransform direction=new ScaleTransform();
 static readonly Spark[] trail=new Spark[11];
 static readonly ScaleTransform[] trailScale=new ScaleTransform[11];
 static readonly BitmapSource[,] cels=new BitmapSource[2,8];
 static readonly int[] qAnchor={218,662,1105,1548};
 static readonly int[] ladyAnchor={200,564,929,1293};
 static double tripTime,tripLength,departAt=1.0,flightAt=9.4,pointerWait,pointerCooldown;
 static double startX,startY,endX,endY,arcHeight,strideCount,beatCycles;
 static int forcedTrip,stepsTaken,flightsTaken,currentCel;
 static Rect routeArea,simArea=Rect.Empty;
 static Rect DesktopBounds(){return testingRoam&&!simArea.IsEmpty?simArea:SystemParameters.WorkArea;}
 static double InRange(double v,double lo,double hi){return Math.Max(lo,Math.Min(hi,v));}
 static BitmapSource CutTravelCel(BitmapSource sheet,int x,int y,int w,int h){
  // Alpha values close to zero in the outer margin should never catch a click.
  var crop=new CroppedBitmap(sheet,new Int32Rect(x,y,w,h));
  var p=new FormatConvertedBitmap(crop,PixelFormats.Pbgra32,null,0);
  int[] cells=new int[w*h];p.CopyPixels(cells,4*w,0);
  for(int k=0;k<cells.Length;k++)if(((uint)cells[k]>>24)<15)cells[k]=0;
  var image=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,cells,4*w);
  image.Freeze();return image;
 }
 static void ReadMoonTravel(){
   var tiny=ReadCelFile("travel-q.png");var adult=ReadCelFile("travel-lady.png");
   if(tiny.PixelWidth!=1774||tiny.PixelHeight!=887||adult.PixelWidth!=1457||adult.PixelHeight!=1080)
    throw new InvalidDataException("动画尺寸有变化");
   // Same origin on every cel; wings extend past nominal quarter-sheet boundaries.
   for(int j=0;j<4;j++){
    cels[0,j]=CutTravelCel(tiny,qAnchor[j]-196,1,392,434);
    cels[1,j]=CutTravelCel(adult,ladyAnchor[j]-188,0,350,504);
   }
   int[] qa=flightOriginQ,qb={404,902,1296,1766};
   int[] la=flightOriginL,lb={338,737,1098,1453};
   for(int j=0;j<4;j++){
    cels[0,j+4]=CutTravelCel(tiny,qa[j],448,qb[j]-qa[j],428);
    cels[1,j+4]=CutTravelCel(adult,la[j],515,lb[j]-la[j],552);
   }
 }
 static void InitRoam(){
  try{if(amber)ReadAmberTravel();else ReadMoonTravel();}
  catch(Exception){if(check)throw;return;}
  if(opts.RoamMode<0||opts.RoamMode>2)opts.RoamMode=0;
  idleLayer=petRoot;
  idleLayer.HorizontalAlignment=HorizontalAlignment.Center;
  petRoot=new Grid{ClipToBounds=true,UseLayoutRounding=true};
  petRoot.Children.Add(idleLayer);
  roaming=new Canvas{Visibility=Visibility.Hidden,ClipToBounds=true,RenderTransform=direction,RenderTransformOrigin=new Point(.5,.5)};
  petRoot.Children.Add(roaming);
  var cut=Geometry.Parse("M0,-7 Q1,-1 5,0 Q1,1 0,7 Q-1,1 -5,0 Q-1,-1 0,-7 Z");cut.Freeze();
  for(int j=0;j<trail.Length;j++){
   trailScale[j]=new ScaleTransform();
   var spark=new Spark{Data=cut,Fill=Brush(j%2==0?"#EDFDFF":"#FFE9FF"),Stroke=Brush("#A28153CB"),
    StrokeThickness=.9,Opacity=0,IsHitTestVisible=false,RenderTransform=trailScale[j]};
   trail[j]=spark;roaming.Children.Add(spark);
  }
  traveller=new Image{Stretch=Stretch.Fill,Cursor=Cursors.Hand,ToolTip="拖动移位  ·  右键控制散步和飞行"};
  RenderOptions.SetBitmapScalingMode(traveller,BitmapScalingMode.HighQuality);
  roaming.Children.Add(traveller);roamReady=true;
  petRoot.MouseEnter+=delegate{
   if(travelling&&pointerCooldown<=0){pointerWait=.95;pointerCooldown=3.2;}
  };
 }
 static bool PauseForPointer(double seconds){
  if(!roamReady)return false;
  pointerWait-=seconds;pointerCooldown-=seconds;
  if(!petRoot.IsMouseOver){pointerWait=0;return false;}
  return Mouse.RightButton==MouseButtonState.Pressed||pointerWait>0;
 }
 static void ResizeCompanion(int size){
  double x=pet.Left+pet.Width*.5,bottom=pet.Top+pet.Height;
  double savedX=opts.X,savedY=opts.Y;
  opts.Size=size;opts.X=x-size*.5;opts.Y=Math.Max(0,bottom-size);
  PlacePet();opts.X=savedX;opts.Y=savedY;
 }
 static void AddRoamItems(ContextMenu menu){
  var section=new MenuItem{Header="散步与飞行",Padding=new Thickness(10,6,18,6)};
  string[] names={"自由散步，偶尔飞行","只散步","停在原地"};
  for(int k=0;k<3;k++){
   int mode=k;
   var option=new MenuItem{Header=names[k],IsChecked=opts.RoamMode==k,Padding=new Thickness(10,6,18,6)};
   option.Click+=delegate{
    opts.RoamMode=mode;forcedTrip=0;firstTrip=false;StopTrip(1.2);
    flightAt=nowPet+BetweenPet(11,18);SaveOpts();
   };
   section.Items.Add(option);
  }
  section.Items.Add(new Separator());
  var walk=new MenuItem{Header="走几步"};walk.Click+=delegate{CommandTrip(false);};
  var fly=new MenuItem{Header="飞一圈"};fly.Click+=delegate{CommandTrip(true);};
  var home=new MenuItem{Header="回到上次拖放的位置"};home.Click+=delegate{
   firstTrip=false;forcedTrip=0;StopTrip(10);PlacePet();
  };
  section.Items.Add(walk);section.Items.Add(fly);section.Items.Add(home);menu.Items.Add(section);
 }
 static void CommandTrip(bool air){
  StopTrip(0);gesture=0;spell=0;firstTrip=false;
  forcedTrip=air?2:1;
 }
 static void StopTrip(double rest){
  if(!roamReady)return;
  travelling=false;roaming.Visibility=Visibility.Hidden;roaming.Opacity=0;
  idleLayer.Visibility=Visibility.Visible;idleLayer.Opacity=1;
  departAt=nowPet+rest;nextMove=nowPet+BetweenPet(.87,1.88);nextBlink=nowPet+BetweenPet(.42,2);
  pointerWait=0;
 }
 static bool PlanTrip(bool air,bool manual){
  var b=DesktopBounds();
  double w=pet.Width,h=pet.Height,size=opts.Size;
  double xmax=b.Right-w,ymax=b.Bottom-h;
  if(xmax-b.Left<20||ymax<b.Top)return false;
  routeArea=b;
  startX=InRange(pet.Left,b.Left,xmax);startY=InRange(pet.Top,b.Top,ymax);
  double left=startX-b.Left,right=xmax-startX;
  double sign=left<1.55*size?1:right<1.55*size?-1:BetweenPet(0,1)<.51?-1:1;
  if(air||Math.Min(left,right)<30)sign=left>right?-1:1;
  double room=sign<0?left:right;
  double distance;
  if(air){
   distance=Math.Min(room,BetweenPet(.36,.66)*b.Width);
   endY=ymax;
   // Vary altitude without leaving the usable monitor rectangle.
   arcHeight=Math.Min(BetweenPet(.24,.46)*b.Height,Math.Max(0,Math.Min(startY,endY)-b.Top-8));
   tripLength=InRange(3.35+distance/420+Math.Abs(endY-startY)/670,3.8,7.0);
   beatCycles=Math.Round((grown?1.52:1.88)*tripLength);
  }else{
   double step=size*(grown?.558:.303);
   double requested=firstTrip?size*1.32:BetweenPet(1.12,3.04)*size;
   strideCount=Math.Max(1,Math.Round(Math.Min(room,requested)/step));
   distance=Math.Min(room,strideCount*step);
   endY=startY;
   tripLength=InRange(.53+distance/(size*(grown?1.03:.77)),1.35,4.8);
  }
  if(!manual&&nowPet+tripLength+.18>nextChange){departAt=nextChange+1.65;return false;}
  if(manual&&nowPet+tripLength+.18>nextChange)nextChange=nowPet+tripLength+.36;
  endX=InRange(startX+sign*distance,b.Left,xmax);
  direction.ScaleX=sign;
  flying=air;travelling=true;firstTrip=false;tripTime=0;
  if(air){flightsTaken++;flightAt=nowPet+BetweenPet(30,49);}
  else stepsTaken++;
  gesture=0;blinkEnd=0;
  roaming.Visibility=Visibility.Visible;roaming.Opacity=0;
  return true;
 }
 static bool AdvanceRoam(double dt){
  if(!travelling){
   bool manual=forcedTrip!=0;
   if(!manual&&(opts.RoamMode==2||nowPet<departAt||gesture!=0||playing))return false;
   bool air=manual?forcedTrip==2:opts.RoamMode==0&&nowPet>=flightAt;
   forcedTrip=0;
   if(!PlanTrip(air,manual))return false;
  }
  var area=DesktopBounds();
  if(area!=routeArea){
   StopTrip(4);
   pet.Left=InRange(pet.Left,area.Left,area.Right-pet.Width);
   pet.Top=InRange(pet.Top,area.Top,area.Bottom-pet.Height);
   return false;
  }
  tripTime=Math.Min(tripLength,tripTime+dt);
  double t=tripTime/tripLength;
  // Ease in and out at contact; use a constant cruising speed between strides.
  double ramp=.16;
  double d=t<ramp?t*t/(2*ramp):t>1-ramp?1-ramp-(1-t)*(1-t)/(2*ramp):t-.5*ramp;
  double progress=flying?EasePet(t):d/(1-ramp);
  double x=startX+(endX-startX)*progress;
  double y=startY;
  double power=Math.Sin(t*Math.PI);
  double phase=beatCycles*t+.18*Math.Sin(2*Math.PI*t);
  if(flying){
   double peak=Math.Min(startY,endY)-arcHeight;
   double climb=InRange(.5-(endY-startY)/area.Height*.22,.32,.5);
   y=t<climb?startY+(peak-startY)*EasePet(t/climb):peak+(endY-peak)*EasePet((t-climb)/(1-climb));
   double rise=power*Math.Cos(phase*Math.PI*2)*opts.Size*.026;
   y-=rise;
  }
  pet.Left=InRange(x,area.Left,area.Right-pet.Width);
  pet.Top=InRange(y,area.Top,area.Bottom-pet.Height);
  if(t>=1){
   StopTrip(BetweenPet(4.6,8.4));
   if(!flying&&flightAt<12)departAt=Math.Min(departAt,flightAt);
   return false;
  }
  double fade=EasePet(Math.Min(tripTime,tripLength-tripTime)/.135);
  idleLayer.Opacity=1-fade;idleLayer.Visibility=fade>=1?Visibility.Hidden:Visibility.Visible;
  roaming.Opacity=fade;
  ShowTravel(t,progress,phase,power);
  return true;
 }

 static readonly int[] flightOriginQ={15,407,906,1312},flightOriginL={6,341,738,1102};
 static void ShowTravel(double t,double progress,double phase,double air){
  int group=grown?1:0;
  double steps=strideCount*progress;
  double step=steps-Math.Floor(steps);
  // A brief level glide breaks up the stronger strokes at lift-off and landing.
  int pose=flying?4+(int)Math.Floor(phase*4)%4:(int)Math.Floor(steps*2+.50)%4;
  if(flying&&t>.42&&t<.54)pose=5;
  int k=pose%4;
  var tile=cels[group,pose];
  currentCel=pose;
  double scale=opts.Size*(grown?(flying?1.67/518:1.67/484):(flying?.808/381:.808/397));
  double anchor=grown?188:196;
  if(flying)anchor=grown?ladyAnchor[k]-flightOriginL[k]:qAnchor[k]-flightOriginQ[k];
  double feet=grown?(flying?536:494):(flying?395:414);
  if(amber)AmberScale(grown,flying,k,ref scale,ref anchor,ref feet);
  double bounce=flying?0:Math.Pow(Math.Sin(Math.PI*step),2)*opts.Size*(grown?.031:.037);
  double baseline=pet.Height-opts.Size*(grown?.105:.095)-bounce;
  traveller.Source=tile;traveller.Width=tile.PixelWidth*scale;traveller.Height=tile.PixelHeight*scale;
  Canvas.SetLeft(traveller,pet.Width*.5-anchor*scale);
  Canvas.SetTop(traveller,baseline-feet*scale);
  for(int j=0;j<trail.Length;j++){
   var p=trail[j];if(!flying){p.Opacity=0;continue;}
   double seed=j*2.39996;
   double age=(tripTime*(.83+.08*(j%4))+j*.618034)%1;
   double radius=.18+.57*Math.Sin(Math.PI*age);
   p.Opacity=.93*air*Math.Sin(Math.PI*age);
   trailScale[j].ScaleX=trailScale[j].ScaleY=radius*opts.Size/140;
   Canvas.SetLeft(p,pet.Width*.5-opts.Size*(.15+.50*age));
   Canvas.SetTop(p,baseline-opts.Size*((grown?.76:.38)+.17*Math.Sin(seed)-age*.32+.058*Math.Sin(seed+age*5)));
  }
 }
}

