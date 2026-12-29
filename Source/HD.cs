using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.IO;
partial class Studio {
 static BitmapSource[] poses=new BitmapSource[4];
 static Canvas magic;
 static Grid petRoot;
 static TranslateTransform floating=new TranslateTransform();
 static RotateTransform tilt=new RotateTransform();
 static System.Windows.Shapes.Path[] sparks=new System.Windows.Shapes.Path[13];
 static BitmapSource Pose(BitmapSource src,int x,int y){
  var img=new CroppedBitmap(src,new Int32Rect(x,y,612,596));img.Freeze();return img;
 }
 static void HDInit(){
  var sheet=new BitmapImage(new Uri(Asset("petHD.png")));
  poses[0]=Pose(sheet,6,0);poses[1]=Pose(sheet,627,0);
  poses[2]=Pose(sheet,6,622);poses[3]=Pose(sheet,627,622);
  win.Icon=poses[0];if(!official)Ui<Image>("Avatar").Source=poses[0];
  petRoot=new Grid{Background=Brushes.Transparent,ClipToBounds=true,UseLayoutRounding=true};
  chibi.Stretch=Stretch.Uniform;
  var trans=new TransformGroup();trans.Children.Add(tilt);trans.Children.Add(floating);
  chibi.RenderTransform=trans;chibi.RenderTransformOrigin=new Point(.5,.86);
  petRoot.Children.Add(chibi);
  magic=new Canvas{IsHitTestVisible=false,Width=200,Height=200};
  var stars=new Viewbox{Child=magic,IsHitTestVisible=false};
  petRoot.Children.Add(stars);
  var cut=Geometry.Parse("M 0,-8 Q 1,-1 6,0 Q 1,1 0,8 Q -1,1 -6,0 Q -1,-1 0,-8 Z");cut.Freeze();
  for(int i=0;i<sparks.Length;i++){
   var star=new System.Windows.Shapes.Path{Data=cut,Fill=Brush(i%3==0?"#FFF2C4":"#F8ECFF"),Stroke=Brush("#9671DA"),StrokeThickness=0.9,Opacity=0};
   sparks[i]=star;magic.Children.Add(star);
  }
  Frame(pos);
 }
 static void Frame(int n){
  if(!opts.HD){
   chibi.Source=sprite;chibi.Margin=new Thickness(0);floating.Y=0;tilt.Angle=0;
   magic.Visibility=Visibility.Collapsed;
   sprite.WritePixels(new Int32Rect(0,0,140,140),motion,560,78400*n);return;
  }
  double size=opts.Size;
  chibi.Margin=new Thickness(size*.062);
  bool wink=(n>=28&&n<=30)||(n>=92&&n<=94)||(n>=185&&n<=187)||(n>=229&&n<=231);
  bool wave=(n>=137&&n<=154)||(n>=204&&n<=215);
  bool work=n>=275&&n<334;
  int cell=work?3:wave?2:wink?1:0;
  chibi.Source=poses[cell];
  double a=(n-12)*Math.PI*2/251;
  double lift=work?.7*Math.Cos(n*Math.PI/8.5):1.4*Math.Sin(a*5);
  double u=(n-135)/26.0;
  bool cast=u>=0&&u<1;
  if(cast)lift-=5.8*Math.Sin(u*Math.PI);
  floating.Y=Math.Round(lift*size/140*1.5)/1.5;
  tilt.Angle=wave?1.9*Math.Sin(Math.PI*(n-137)/8.5):0;
  magic.Visibility=cast||work?Visibility.Visible:Visibility.Collapsed;
  if(!cast&&!work)return;
  for(int i=0;i<sparks.Length;i++){
   var star=sparks[i];
   if(work){
    star.Opacity=i<3?.60+.40*Math.Cos(n*.45-i*1.55):0;
    Canvas.SetLeft(star,93+6*i);Canvas.SetTop(star,114);
    star.RenderTransform=new ScaleTransform(.38,.38);
   }else{
    double b=i*2.39996+u*1.94;
    double radius=(32+58*Math.Sqrt(u))*(.92+.08*Math.Sin(4*i));
    Canvas.SetLeft(star,100+radius*Math.Cos(b));
    Canvas.SetTop(star,109+radius*.90*Math.Sin(b)-14*u);
    double scale=(.64+.30*Math.Sin(i*1.2+u*8))*Math.Sin(Math.PI*u);
    star.RenderTransform=new ScaleTransform(scale,scale);star.Opacity=Math.Min(1,scale*2);
   }
  }
 }
 static void PetPreview(){
  int w=210;
  var preview=new System.Windows.Media.DrawingVisual();
  var back=Brush("#F9F9FC");
  using(var dc=preview.RenderOpen()){
   dc.DrawRectangle(back,null,new Rect(0,0,4*w,w));
   for(int j=0;j<4;j++){
    Frame(new int[]{12,29,147,300}[j]);
    petRoot.Measure(new Size(140,140));petRoot.Arrange(new Rect(0,0,140,140));petRoot.UpdateLayout();
    var bmp=new RenderTargetBitmap(w,w,144,144,PixelFormats.Pbgra32);bmp.Render(petRoot);
    dc.DrawImage(bmp,new Rect(j*w,0,w,w));
   }
  }
  var sheet=new RenderTargetBitmap(w*4,w,96,96,PixelFormats.Pbgra32);sheet.Render(preview);
  var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(sheet));
  using(var output=File.Create(System.IO.Path.Combine(root,"检查","pet-preview.png")))enc.Save(output);
  Frame(pos);
 }
}

