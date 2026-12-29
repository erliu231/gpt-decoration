using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MoonPinyin {
 // The eyes come from the second hand-drawn cel. The outline, desk and keys stay registered.
 sealed class Sprite : FrameworkElement {
  ImageSource open,closed;
  Pen rimLight,softLight;
  public bool Warm;
  readonly Geometry sparkle;
  Brush halo;
  public double Phase,Flash;
  public bool Below;
  // Work-area clipping changes only the viewport. Keep the original scale and anchor.
  public Int32Rect View;
  public int FullWidth,FullHeight;
  public void SetViewport(int w,int h,int left,int top,int visibleWidth,int visibleHeight){
   FullWidth=w;FullHeight=h;View=new Int32Rect(left,top,visibleWidth,visibleHeight);
  }
  public const double Headroom=95;
  public const double Rim=14;
  public const double RowH=85.3333;
  public static bool Shut(double t){
   double s=t%6.6;
   return s>=.55&&s<.72||s>=3.18&&s<3.32||s>=3.48&&s<3.595||s>=5.91&&s<6.04;
  }
  public Sprite(){
   IsHitTestVisible=false;ClipToBounds=true;
   Cache(false);Cache(true);LoadTheme(DragonStyle.Amber);
   RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
   sparkle=Geometry.Parse("M0,-1 C0.07,-0.18 0.14,-0.08 0.8,0 C0.14,0.08 0.07,0.18 0,1 C-0.07,0.18 -0.14,0.08 -0.8,0 C-0.14,-0.08 -0.07,-0.18 0,-1 Z");sparkle.Freeze();
  }

  readonly ImageSource[] awake=new ImageSource[2],asleep=new ImageSource[2];
  static BitmapSource ReadImage(string path){
   using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
    var img=new PngBitmapDecoder(f,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames[0];
    img.Freeze();return img;
   }
  }
  void Cache(bool warm){
   int i=warm?1:0;
   string dir=AppDomain.CurrentDomain.BaseDirectory;
   try{

    if(warm){
     var sheet=ReadImage(Path.GetFullPath(Path.Combine(dir,@"..\Assets\Amber\Keys.png")));
     awake[i]=Cel(sheet,0,124);asleep[i]=Cel(sheet,627,124);
    }else using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("sprite")){
     var sheet=new PngBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames[0];
     if(sheet.PixelWidth!=1217||sheet.PixelHeight!=1293)throw new InvalidDataException("Unexpected sprite sheet");
     awake[i]=Cel(sheet,3);asleep[i]=Cel(sheet,649);
    }
   }catch(IOException){}catch(UnauthorizedAccessException){}catch(FileFormatException){}
  }
  public void LoadTheme(bool warm){
   int index=warm?1:0;
   open=awake[index];closed=asleep[index];
   Color tint=warm?Color.FromArgb(236,255,183,74):Color.FromArgb(191,188,169,255);
   rimLight=new Pen(new SolidColorBrush(tint),1.05);rimLight.Freeze();
   tint.A=36;softLight=new Pen(new SolidColorBrush(tint),4.6);softLight.Freeze();
   Warm=warm;halo=warm?new RadialGradientBrush(Color.FromArgb(205,255,173,57),Color.FromArgb(0,230,98,10)):new RadialGradientBrush(Color.FromArgb(190,184,132,255),Color.FromArgb(0,118,79,255));halo.Freeze();
   InvalidateVisual();
  }
  static BitmapSource Cel(BitmapSource full,int y,int x=143){
   var cel=new CroppedBitmap(full,new Int32Rect(x,y,x==143?972:994,x==143?635:620));cel.Freeze();
   var smaller=new TransformedBitmap(cel,new ScaleTransform(.4,.4));smaller.Freeze();return smaller;
  }
  void Star(DrawingContext d,double x,double y,double r,double a){
   if(a<.02||r<=0)return;
   d.PushOpacity(Math.Min(1,a));d.PushTransform(new TranslateTransform(x,y));
   d.DrawEllipse(halo,null,new Point(0,0),r*1.95,r*1.95);
   d.PushTransform(new ScaleTransform(r,r));d.DrawGeometry(Brushes.AliceBlue,null,sparkle);
   d.Pop();d.Pop();d.Pop();
  }
  static readonly double[] xs={54,183,239,328,378,466,548,641,713,765,905,958,66,168,236,342,413,587,646,735,827,915,964};
  static readonly double[] ys={31,16,31,15,19,27,13,28,18,28,16,36,108,121,112,103,115,115,111,119,106,108,112};
  public void Draw(DrawingContext d,double width,double rowY,double t,bool below,double glow){

   if(open==null||closed==null)return;
   var outside=new Rect(-.46,rowY-.5,width+.92,RowH+1);
   d.PushOpacity(.87+.13*Math.Sin(t*2.2));
   d.DrawRoundedRectangle(null,softLight,outside,4,4);
   d.DrawRoundedRectangle(null,rimLight,outside,4,4);d.Pop();
   double scale=Math.Min(1,width/310.0);
   double h=67*scale,w=h*972/635;
   double px=Math.Min(width-w/2-8,Math.Max(w/2+8,Math.Min(width*.705,467)));
   double py=below?rowY+RowH-1:rowY+1-h;
   double cursor=t/3.2;
   for(int j=0;j<xs.Length;j++){
    bool high=ys[j]<68;
    double x=width*xs[j]/1000,edge=high?rowY:rowY+RowH;
    double f=.5+.5*Math.Cos(t*(2.2+(j*7%9)*.25)+2.35*j);
    double wave=Math.Pow(.5+.5*Math.Cos(6.283*(cursor-xs[j]*.001)),14);
    double a=.10+.76*f*f+.17*wave;
    double dist=1.8+(j%4)*1.32+.95*Math.Cos(t*1.7+j);
    double y=edge+(high?-dist:dist);
    if(Math.Abs(x-px)<w/2&&high!=below)continue;
    Star(d,x,y,1.5+(2.6+(j*13%7)*.48)*a+.8*wave,a);
   }
   for(int side=0;side<2;side++){
    double dir=side==0?-1:1;
    double f=(Math.Sin(t*3.4+side*2)+1)*.5;
    Star(d,(side==0?0:width)+dir*4,rowY+RowH*.5,2.4+3.2*f,.42+.57*f);
   }
   double dockY=below?rowY+RowH:rowY;
   d.PushOpacity(.43+.12*Math.Cos(t*2.4));
   d.DrawEllipse(halo,null,new Point(px,dockY),w*.84,8);d.Pop();
   double lift=Math.Min(1.6,glow*1.65);
   py-=lift;
   d.DrawEllipse(halo,null,new Point(px,py+h*.71),w*.65,h*.45);
   var dest=new Rect(px-w/2,py,w,h);
   d.DrawImage(Warm&&Shut(t)?closed:open,dest);
   if(!Warm&&Shut(t)){
    d.PushClip(new EllipseGeometry(new Point(dest.X+.454*w,dest.Y+.526*h),w*.158,h*.095));
    d.DrawImage(closed,dest);d.Pop();
   }
   for(int j=0;j<7;j++){
    double f=Math.Pow(Math.Max(0,Math.Cos(t*5-j*.88)),6)*.75+.2*glow;
    d.PushOpacity(f);
    d.DrawEllipse(halo,null,new Point(px+w*((j-3)*.077-.04),py+h*.91),.067*w,.072*h);
    d.Pop();
   }
   Star(d,px-w*.40,py+h*.24,4.5+1.85*Math.Cos(t*3.8),.72+.26*Math.Cos(t*3.8));
   Star(d,px+w*.34,py+h*.18,3.7+1.6*Math.Sin(t*3.8),.65+.32*Math.Sin(t*3.8));
   Star(d,px+w*.19,py+h*.38,1.8+glow*1.5,.66);
  }
  protected override void OnRender(DrawingContext d){
   if(ActualHeight<1||ActualWidth<1)return;
   if(View.Width<=0||View.Height<=0||FullHeight<=0)return;
   double k=FullHeight/(RowH+Headroom);
   double sx=ActualWidth/View.Width,sy=ActualHeight/View.Height;
   d.PushTransform(new MatrixTransform(k*sx,0,0,k*sy,(Rim*k-View.X)*sx,-View.Y*sy));
   Draw(d,FullWidth/k-2*Rim,Below?Rim:Headroom-Rim,Phase,Below,Flash);
   d.Pop();
  }
 }
}



