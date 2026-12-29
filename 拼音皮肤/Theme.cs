using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MoonKeys;

namespace MoonRibbon {
 // Layout for Windows' own Chinese candidate text, numbers and navigation buttons.
 sealed class Ribbon : FrameworkElement {
  const double W=1000,H=136;
  public Ribbon(){Width=W;Height=H;}
  protected override void OnRender(DrawingContext d){
   var all=new Rect(0,0,W,H);
   d.PushClip(new RectangleGeometry(all));
   d.DrawRectangle(Paint.Grad("111329","272147",4),null,all);
   var night=Paint.Asset("night");
   d.PushOpacity(.82);d.DrawImage(night,new Rect(-932,-235,1985,1180));d.Pop();
   d.DrawRectangle(Paint.Grad("BF191731","00191731",0),null,new Rect(0,0,270,136));
   d.DrawRectangle(Paint.Grad("17182854","E320174D",5),null,all);
   Paint.Glow(d,104,11,193,88,"7242438E");
   Paint.Glow(d,560,8,215,62,"5A5D48AC");
   Paint.Glow(d,881,35,150,97,"A59376F0");
   Paint.Glow(d,440,148,485,82,"89514897");
   var rnd=new Random(86);
   for(int i=0;i<360;i++){
    double x=rnd.NextDouble()*1000,y=rnd.NextDouble()*136;
    if(y<90&&y>47)continue;
    double a=.25+rnd.NextDouble()*.75;
    d.DrawEllipse(Paint.B(i%5==0?"D3F7EFFF":"88CBC6FF"),null,new Point(x,y),a,a);
   }
   var astro=new Point(853,48);
   d.DrawEllipse(Paint.Grad("28463D9C","08B594FA"),Paint.P("AFC0B2EC",.7),astro,68,72);
   d.DrawEllipse(null,Paint.P("80DED4FF",.7),astro,73,78);
   d.PushTransform(new RotateTransform(-16,842,42));d.DrawEllipse(null,Paint.P("77D6B6FC",.95),new Point(842,42),161,33);d.Pop();
   Paint.Path(d,"M-4 11 C103 119 228 -32 382 20 S646 26 782 5",null,Paint.P("85BAAFFD",.85));
   Paint.Path(d,"M-8 17 C147 109 220 -27 389 24 S563 29 709 1",null,Paint.P("47B285FA",.65));
   Paint.Path(d,"M10 126 C190 107 199 166 437 113 M545 123 C747 167 745 80 1026 113",null,Paint.P("7FBBA7FF",.85));
   Paint.Glow(d,87,22,62,43,"8CA497FF");
   d.PushTransform(new TranslateTransform(90,23));d.PushTransform(new RotateTransform(-25));
   Paint.Path(d,"M6,-15.9 A17,17 0 1 0 14,9.64 A15.1,15.1 0 0 1 6,-15.9Z",Paint.B("FFF1E9FF"),null);
   Paint.Star(d,8,0,6,"FFE5DBFF");d.Pop();d.Pop();
   d.PushOpacityMask(new LinearGradientBrush(Paint.B("FFFFFFFF").Color,Paint.B("00FFFFFF").Color,new Point(0,.15),new Point(0,.31)));
   d.DrawImage(Paint.Asset("silver"),Paint.Warm?new Rect(749,-9,130,168):new Rect(715,-24,180,540));d.Pop();
   Paint.Glow(d,876,120,104,52,"875644AB");
   var band=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(0,1)};
   double[] stops={0,.21,.288,.34,.42,.57,.665,.715,.83,1};
   string[] tint={"0614142A","081E143B","4214112A","DA17142F","F916142E","FA17142F","DA17162F","8A151327","10151936","1D211732"};
   for(int i=0;i<tint.Length;i++)band.GradientStops.Add(new GradientStop(Paint.B(tint[i]).Color,stops[i]));
   d.DrawRectangle(band,null,all);
   for(int i=0;i<2;i++){
    d.PushTransform(new TranslateTransform(500,114));d.PushTransform(new ScaleTransform(i==0?1:-1,1));
    Paint.Path(d,"M18,-1 C34,2 37,-14 73,-10 C55,-8 46,-1 33,1 Q26,3 18,-1 Z",Paint.B("E7F1E8FF"),null);
    Paint.Path(d,"M21,3 C38,7 42,-5 62,-4 Q50,-1 43,3 C35,7 30,8 21,3 Z",Paint.B("CABFB9FF"),null);
    Paint.Path(d,"M20,6 Q31,12 48,5 C37,13 28,13 20,6 Z",Paint.B("B5DCD2FF"),null);
    Paint.Line(d,"84BEA9F4",.85,62,1,148,1);
    Paint.Star(d,87,1,5.2,"F2E7DDFF");Paint.Star(d,149,1,3,"D2C8BAFF");
    d.Pop();d.Pop();
   }
   Paint.Glow(d,500,115,63,25,"A5855CE7");
   Paint.Knot(d,500,114,15,"FAF9F2FF","332D58");
   Paint.Line(d,"63AEA2E6",.65,33,46,967,46);
   Paint.Line(d,"66A393ED",.65,33,90,967,90);
   foreach(var x in new double[]{18,982}){
    Paint.Star(d,x,68,6,"D8CFBAFF");
    Paint.Line(d,"88B7AFF3",.7,x,40,x,59);Paint.Line(d,"88B7AFF3",.7,x,77,x,96);
   }
   foreach(var p in new Point[]{new Point(54,31),new Point(198,21),new Point(378,19),new Point(641,28),new Point(746,14),new Point(903,16),new Point(958,36),new Point(236,112),new Point(765,121),new Point(916,108),new Point(66,108)}){
    Paint.Glow(d,p.X,p.Y,14,15,"9C977AFF");
    Paint.Star(d,p.X,p.Y,4+rnd.Next(5),"F2EFE4FF");
   }
   d.DrawRoundedRectangle(null,Paint.P("BC9F95D3",1.8),new Rect(.5,.5,999,135),6,6);
   d.Pop();
  }
  [STAThread] static void Main(string[] args){
   Paint.Switch(Array.IndexOf(args,"--amber")>=0);
   var view=new Ribbon();view.Measure(new Size(W,H));view.Arrange(new Rect(0,0,W,H));view.UpdateLayout();
   var pic=new RenderTargetBitmap(2500,340,240,240,PixelFormats.Pbgra32);pic.Render(view);
   var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(pic));
   using(var f=File.Create(args[0]))png.Save(f);
  }
 }
}
