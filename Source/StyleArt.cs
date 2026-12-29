using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Studio {
 static bool amber,styleBusy;
 static void ReadAmberPeople(){
  var small=ReadCelFile(@"Amber\Chibi.png");
  var big=ReadCelFile(@"Amber\Lady.png");
  if(small.PixelWidth!=1254||small.PixelHeight!=1254||big.PixelWidth!=1086||big.PixelHeight!=1448)
   throw new InvalidDataException("琥珀立绘尺寸异常");
  for(int i=0;i<4;i++)poses[i]=CutTravelCel(small,i%2*627+12,i/2*627,610,616);
  for(int i=0;i<6;i++)ladyFrames[i]=CutTravelCel(big,(i%3)*357,i/3*720,357,718);
 }
 static void ReadMoonPeople(){
  var sheet=ReadCelFile("petHD.png");
  poses[0]=Pose(sheet,6,0);poses[1]=Pose(sheet,627,0);
  poses[2]=Pose(sheet,6,622);poses[3]=Pose(sheet,627,622);
  for(int r=0;r<2;r++){
   var im=ReadCelFile(r==0?"lady.png":"lady-more.png");
   for(int k=0;k<3;k++)ladyFrames[3*r+k]=CutTravelCel(im,k*im.PixelWidth/3,0,im.PixelWidth/3,im.PixelHeight);
  }
 }
 static readonly int[] amberTop={0,312,579,962},amberBottom={311,578,961,1424};
 static readonly int[,] amberSide={{0,278,542,815,1086},{0,263,541,814,1086},{0,282,542,814,1086},{0,266,554,816,1086}};
 static readonly int[,] amberCentre={{143,417,686,950},{151,423,695,965},{150,421,684,956},{157,425,694,963}};
 static void ReadAmberTravel(){
  var sheet=ReadCelFile(@"Amber\Travel.png");
  if(sheet.PixelWidth!=1086||sheet.PixelHeight!=1448)throw new InvalidDataException("琥珀飞行分镜尺寸异常");
  for(int r=0;r<4;r++)for(int k=0;k<4;k++){
   int x=amberSide[r,k],y=amberTop[r],w=amberSide[r,k+1]-x,h=amberBottom[r]-y;
   if(r==3&&k==1){x=244;w=310;}
   var src=new FormatConvertedBitmap(new CroppedBitmap(sheet,new Int32Rect(x,y,w,h)),PixelFormats.Bgra32,null,0);
   var raw=new byte[4*w*h];src.CopyPixels(raw,4*w,0);
   for(int j=0;j<h;j++)for(int i=0;i<w;i++){
    int pixel=(j*w+i)*4+3;
    bool border=r==3&&((k==1&&x+i<266&&(j<67||j>170))||(k==0&&x+i>=244&&j>67&&j<170));
    raw[pixel]=border?(byte)0:(byte)Math.Min(255,Math.Max(0,(raw[pixel]-76)*255/174));
   }
   var cel=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,raw,4*w);
   cel.Freeze();cels[r/2,(r%2)*4+k]=cel;
  }
 }
 static void AmberScale(bool tall,bool air,int k,ref double scale,ref double anchor,ref double feet){
  int row=(tall?2:0)+(air?1:0);
  anchor=amberCentre[row,k]-((row==3&&k==1)?244:amberSide[row,k]);
  scale=opts.Size*(tall?(air?1.69/444:1.64/366):(air?.79/230:.816/289));
  feet=(tall?(air?1406:954):(air?561:300))-amberTop[row];
 }
 static void ColorMagic(){ColorMagic(amber);}
 static void ColorMagic(bool warm){
  if(bloom==null)return;
  var g=new RadialGradientBrush();
  g.GradientStops.Add(new GradientStop(warm?Color.FromArgb(245,255,248,217):Color.FromArgb(245,255,253,255),0));
  g.GradientStops.Add(new GradientStop(warm?Color.FromArgb(184,255,161,45):Color.FromArgb(181,193,171,255),.37));
  g.GradientStops.Add(new GradientStop(warm?Color.FromArgb(0,240,88,5):Color.FromArgb(0,186,142,255),1));
  g.Freeze();bloom.Fill=g;
  var colors=warm?new[]{"#FFF8C7","#FFA032","#FFDE7B","#FFF9E2"}:new[]{"#FFF1C9","#CDFFF5","#F9E0FF","#FFFFFF"};
  rings[0].Stroke=Brush(warm?"#FFD372":"#C8FFF4");rings[1].Stroke=Brush(warm?"#FF943A":"#EFE1FF");
  for(int i=0;i<motes.Length;i++){motes[i].Fill=Brush(colors[i%4]);motes[i].Stroke=Brush(warm?"#BF934412":"#AA9062CD");}
  for(int i=0;i<trail.Length;i++)if(trail[i]!=null){
   trail[i].Fill=Brush(warm?colors[i%4]:(i%2==0?"#EDFDFF":"#FFE9FF"));
   trail[i].Stroke=Brush(warm?"#B5904517":"#A28153CB");
  }
 }
 static string MarginName(int side){
  return amber?(side==1?"琥珀龙娘 · 书阁":"琥珀龙娘 · 金翼"):(side==1?"月影白龙 · 夜城":"月影白龙 · 银翼");
 }
 static void SetStyleTitles(){
  if(win!=null)win.Title=DragonStyle.Name(amber)+" · 登场";
  if(pet!=null)pet.Title=DragonStyle.Name(amber)+" · 桌宠";
  for(int i=0;i<2;i++)if(margins[i]!=null)margins[i].Title=MarginName(i);
 }
 sealed class Cast {
  readonly BitmapSource[] small=(BitmapSource[])poses.Clone(),large=(BitmapSource[])ladyFrames.Clone();
  readonly BitmapSource[,] travel=(BitmapSource[,])cels.Clone();
  public void Restore(){
   Array.Copy(small,poses,small.Length);
   Array.Copy(large,ladyFrames,large.Length);
   Array.Copy(travel,cels,travel.Length);
  }
 }
 static readonly Cast[] casts=new Cast[2];
 static void LoadStyle(bool warm){
  if(playing)throw new InvalidOperationException("请等待开场结束");
  if(dualForm&&roamReady&&casts[amber?1:0]==null)casts[amber?1:0]=new Cast();
  int slot=warm?1:0;
  if(casts[slot]!=null)casts[slot].Restore();
  else{
   if(warm){ReadAmberPeople();ReadAmberTravel();}else{ReadMoonPeople();ReadMoonTravel();}
   casts[slot]=new Cast();
  }
  if(travelling)StopTrip(2.6);
  amber=warm;
  win.Icon=poses[0];ColorMagic();SetStyleTitles();
  gesture=0;blinkEnd=0;gestureEnd=0;nextMove=nowPet+1.25;
  RenderForms();
  if(reel!=null)reel.Close();
  reel=null;PrepareReel();
  for(int i=0;i<2;i++)if(margins[i]!=null){
   margins[i].Content=Comic(i);
   if(lastSpace!=null)CutAround(margins[i],lastSpace,i);
  }
  nextMeasure=0;UpdateReel();
  if(score!=null){score.Stop();score.Close();scoreReady=false;score.Open(new Uri(Asset("Moonrise.wav")));}
 }
}

