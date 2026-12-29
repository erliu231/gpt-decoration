using System;
using System.IO;
using System.Reflection;
using System.Globalization;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Input;

namespace MoonKeys {
 static class Paint {
  public static bool Warm=DragonStyle.Amber;
  public static void Switch(bool warm){
   Warm=warm;ink.Clear();
  }
  static Color Tint(Color c){
   if(!Warm||c.B<=c.R||c.B<c.G)return c;
   double l=(.24*c.R+.55*c.G+.21*c.B)/255.0;
   double s=Math.Min(1,(c.B-c.R)/64.0);
   double r=l+(1-l)*s*.62, g=l*(.87+.08*l), b=l*(1-.65*s);
   if(l<.38)r=l*(1.15+.21*s);
   return Color.FromArgb(c.A,(byte)(Math.Min(1,r)*255),(byte)(Math.Min(1,g)*255),(byte)(Math.Min(1,b)*255));
  }
  static readonly Dictionary<string,SolidColorBrush> ink=new Dictionary<string,SolidColorBrush>();
  static readonly Dictionary<string,Geometry> paths=new Dictionary<string,Geometry>();
  public static SolidColorBrush B(string hex){
   SolidColorBrush b;
   if(!ink.TryGetValue(hex,out b)){b=new SolidColorBrush(Tint((Color)ColorConverter.ConvertFromString("#"+hex)));b.Freeze();ink[hex]=b;}
   return b;
  }
  public static Pen P(string col,double width){
   var p=new Pen(B(col),width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
   p.Freeze();return p;
  }
  public static LinearGradientBrush Grad(string a,string b,double angle=90){
   var g=new LinearGradientBrush(B(a).Color,B(b).Color,angle);g.Freeze();return g;
  }
  public static void Glow(DrawingContext d,double x,double y,double w,double h,string color){
   var g=new RadialGradientBrush(B(color).Color,B("000E0D30").Color);
   d.DrawEllipse(g,null,new Point(x,y),w,h);
  }
  public static void Line(DrawingContext d,string color,double width,double x1,double y1,double x2,double y2){
   d.DrawLine(P(color,width),new Point(x1,y1),new Point(x2,y2));
  }
  public static void Text(DrawingContext d,string value,double x,double y,double size,string color,bool bold=false,string font="Segoe UI"){
   var text=new FormattedText(value,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
    new Typeface(new FontFamily(font),FontStyles.Normal,bold?FontWeights.SemiBold:FontWeights.Normal,FontStretches.Normal),size,B(color),1.5);
   d.DrawText(text,new Point(x-text.Width*.5,y-text.Height*.5));
  }
  public static void Path(DrawingContext d,string path,Brush fill,Pen pen){
   Geometry g;if(!paths.TryGetValue(path,out g)){g=Geometry.Parse(path);g.Freeze();paths[path]=g;}
   d.DrawGeometry(fill,pen,g);
  }
  public static void Star(DrawingContext d,double x,double y,double r,string c){
   d.PushTransform(new TranslateTransform(x,y));d.PushTransform(new ScaleTransform(r,r));
   Path(d,"M0,-1 Q0.08,-0.09 0.8,0 Q0.08,0.08 0,1 Q-0.08,0.08 -0.8,0 Q-0.08,-0.09 0,-1 Z",B(c),null);
   d.Pop();d.Pop();
  }
  public static void Knot(DrawingContext d,double x,double y,double r,string c,string seam){
   d.PushTransform(new TranslateTransform(x,y));d.PushTransform(new ScaleTransform(r/16,r/16));
   for(int j=0;j<6;j++){
    d.PushTransform(new RotateTransform(60*j));
    Path(d,"M-4,2.31 V-6.928 L2.9,-10.912 A5.851,5.851 0 0 1 10.9,-2.945",null,P(c,1.95));
    d.Pop();
   }
   d.Pop();d.Pop();
  }
  public static BitmapImage Asset(string id){
   if(Warm&&(id=="night"||id=="silver")){
    var path=System.IO.Path.GetFullPath(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"..\Assets\Amber",id=="night"?"Amber.png":"avatar.png"));
    if(File.Exists(path))return new BitmapImage(new Uri(path));
   }
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(id)){
    var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.StreamSource=stream;b.EndInit();b.Freeze();return b;
   }
  }
  public static void Icon(DrawingContext d,string name,double x,double y,double scale,string c){
   d.PushTransform(new TranslateTransform(x,y));d.PushTransform(new ScaleTransform(scale,scale));
   var pen=P(c,1.65);
   switch(name){
    case "back":Path(d,"M-12,0 L-5,-7.7 H9 Q11,-7.7 11,-5.7 V5.7 Q11,7.7 9,7.7 H-5 Z M-1,-3 L5,3 M-1,3 L5,-3",null,pen);break;
    case "enter":Path(d,"M10,-6 V3 H-9 M-4,-2 L-9,3 L-4,8",null,pen);break;
    case "shift":Path(d,"M-10,1 L0,-9 L10,1 H5 V8 H-5 V1 Z",null,pen);break;
    case "tab":Path(d,"M-8,-3 H7 L3,-7 M8,-7 V-1 M8,3 H-7 L-3,7 M-8,7 V1",null,pen);break;
    case "up":case "down":case "left":case "right":
     d.PushTransform(new RotateTransform(name=="up"?0:name=="down"?180:name=="left"?-90:90));
     Path(d,"M0,8 V-8 M-6,-2 L0,-8 L6,-2",null,pen);d.Pop();break;
    case "plus":Path(d,"M-6,0 H6 M0,-6 V6",null,pen);break;
    case "minus":Path(d,"M-6,0 H6",null,pen);break;
    case "close":Path(d,"M-6,-6 L6,6 M-6,6 L6,-6",null,pen);break;
    case "fold":Path(d,"M-7,-3 L0,4 L7,-3",null,pen);break;
    case "unfold":Path(d,"M-7,3 L0,-4 L7,3",null,pen);break;
    case "spark":Star(d,-2,0,10,c);Star(d,6,-6,4,c);Star(d,6,5,3,c);break;
    case "globe":
     d.DrawEllipse(null,pen,new Point(0,0),9,9);d.DrawEllipse(null,P(c,1.3),new Point(0,0),4,9);
     Line(d,c,1.2,-8.6,-2.8,8.6,-2.8);Line(d,c,1.2,-8.6,2.8,8.6,2.8);break;
    case "edit":Path(d,"M-8,7 L-7,2 L3,-8 L7,-4 L-3,6 Z M1,-6 L5,-2 M0,8 H8",null,pen);break;
    case "language":Path(d,"M-10,-6 H2 M-4,-9 V-6 M-1,-6 Q-3,3 -10,5 M-7,-2 Q-5,2 -2,3 M0,8 L5,-4 L10,8 M2,4 H8",null,pen);break;
    case "list":Path(d,"M-7,-6 H7 M-7,0 H7 M-7,6 H2",null,pen);break;
    case "ask":Path(d,"M-8,-4 Q-8,-8 -4,-8 H4 Q8,-8 8,-4 V2 Q8,6 4,6 H0 L-5,9 V6 Q-8,6 -8,2 Z M-4,-2 H4 M-4,2 H1",null,pen);break;
   }
   d.Pop();d.Pop();
  }
 }
 class Case : FrameworkElement {
  static ImageSource portrait=Paint.Asset("silver"),night=Paint.Asset("night");
  public static void Reload(){portrait=Paint.Asset("silver");night=Paint.Asset("night");}
  protected override void OnRender(DrawingContext d){
   double w=Board.W,h=Board.H;
   for(int k=6;k>=1;k--)d.DrawRoundedRectangle(Paint.B("20050613"),null,new Rect(8-k,9-k,w-16+2*k,h-16+2*k),23+k,23+k);
   var rect=new Rect(7,5,w-14,h-14);
   d.PushClip(new RectangleGeometry(rect,23,23));
   d.DrawRectangle(Paint.Grad("272344","111125",80),null,rect);
   d.PushOpacity(.39);d.DrawImage(night,new Rect(-111,-13,1232,771));d.Pop();
   d.DrawRectangle(Paint.Grad("EC17152F","97202144",5),null,rect);
   Paint.Glow(d,284,22,266,320,"454F438F");
   Paint.Glow(d,999,308,400,230,"4A6650CC");
   Paint.Glow(d,109,160,185,218,"ADB89DFF");
   d.PushClip(new RectangleGeometry(new Rect(6,6,210,368)));
   var rnd=new Random(638);
   for(int i=0;i<137;i++){
    double sx=rnd.Next(6,217),sy=rnd.Next(4,346);
    d.DrawEllipse(Paint.B(i%3==0?"CCCCEBFF":"7BAE9ADE"),null,new Point(sx,sy),i%4==1?1:.58,i%4==1?1:.58);
   }
   var center=new Point(108,132);
   d.DrawEllipse(Paint.Grad("494045A1","177E62A5",93),Paint.P("83C6B9FF",.75),center,86,86);
   d.DrawEllipse(null,Paint.P("85EFF1FF",.9),center,94,94);
   d.DrawEllipse(null,Paint.P("6AA098FB",.6),center,99,99);
   for(int i=0;i<72;i++){
    d.PushTransform(new RotateTransform(i*5,108,132));
    Paint.Line(d,i%3==0?"9CE6E2FF":"4FD2C2FF",i%3==0?1:.7,108,32,108,i%3==0?37:34);d.Pop();
   }
   d.PushTransform(new RotateTransform(-40,109,145));
   d.DrawEllipse(null,Paint.P("ABD0B4FF",.9),new Point(109,145),151,44);
   d.DrawEllipse(null,Paint.P("54D2C4FF",.8),new Point(109,145),152,38);d.Pop();
   Paint.Glow(d,112,135,93,99,"99E1DEFD");
   d.DrawImage(portrait,Paint.Warm?new Rect(4,12,207,268):new Rect(-98,18,326,978));
   d.DrawRectangle(Paint.Grad("00181634","FF17152F",0),null,new Rect(175,5,42,h));
   d.DrawRectangle(Paint.Grad("00151332","FF121129",90),null,new Rect(7,233,211,142));
   Paint.Star(d,56,49,7,"EDD8D4FF");Paint.Star(d,179,64,5,"FFF8F0FF");Paint.Star(d,34,173,5,"FFF6F3FF");
   Paint.Star(d,177,252,8,"FFE5DCFF");Paint.Star(d,41,267,3,"FFFEFDFF");
   Paint.Star(d,46,326,5,"D5C2B5FF");Paint.Star(d,165,326,5,"D5C2B5FF");
   Paint.Text(d,Paint.Warm?"琥 珀 龙 娘":"月 影 白 龙",105,325,18,"F2EFFF",true,"Microsoft YaHei UI");
   Paint.Line(d,"5AC6B3FF",.8,39,347,66,347);Paint.Line(d,"5AC6B3FF",.8,144,347,171,347);
   Paint.Text(d,Paint.Warm?"A M B E R   G P T":"M O O N   G P T",105,347,9,"C3B6EE",true);
   d.Pop();
   Paint.Knot(d,222,32,13.4,"E7E2FC","272443");
   Paint.Text(d,"ChatGPT",281,31,18,"F2F0FF",true);
   Paint.Line(d,"51C4BCFF",1,336,22,336,42);
   Paint.Line(d,"27C0B9F7",.85,207,55,1096,55);
   for(int i=0;i<6;i++)d.DrawEllipse(Paint.B("8DACA7D3"),null,new Point(712+(i%3)*6,29+(i/3)*6),1.28,1.28);
   d.Pop();
   d.DrawRoundedRectangle(null,new Pen(Paint.Grad("BECCC6FE","646666A4",78),1.1),rect,23,23);
   d.DrawRoundedRectangle(null,Paint.P("287F83BC",1),new Rect(10,8,w-20,h-20),21,21);
  }
 }

 sealed class Key : FrameworkElement {
  public string Id,Label,Small,Symbol;
  public int VK,Function;
  public string FnLabel;
  public bool Top,Modifier,Repeat;
  public string Phrase;
  public bool Held,Over;
  public Board Owner;
  public Key(Board owner,string id,string label,double x,double y,double w,double h,int vk,string symbol,string help){
   Owner=owner;Label=label;Id=id;Width=w;Height=h;VK=vk;Symbol=symbol;
   Canvas.SetLeft(this,x);Canvas.SetTop(this,y);
   Cursor=Cursors.Hand;Focusable=false;
   if(help!=null){
    ToolTip=new ToolTip{Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(0),Content=new Border{CornerRadius=new CornerRadius(6),Background=Paint.B("211E3B"),Padding=new Thickness(9,5,9,5),Child=new TextBlock{Text=help,Foreground=Paint.B("F0EFFF"),FontSize=13,FontFamily=new FontFamily("Microsoft YaHei UI")}}};
    ToolTipService.SetInitialShowDelay(this,660);
   }
   System.Windows.Automation.AutomationProperties.SetName(this,help??label??id);
   MouseEnter+=delegate{Over=true;InvalidateVisual();};
   MouseLeave+=delegate{Over=false;InvalidateVisual();};
   MouseLeftButtonDown+=(s,e)=>{e.Handled=true;Owner.Press(this);};
   MouseLeftButtonUp+=(s,e)=>{e.Handled=true;Owner.Release(this,e.GetPosition(this));};
   LostMouseCapture+=delegate{if(Held)Owner.AbortPress();};
  }
  void WingBar(DrawingContext d,double x,double y){
   Paint.Glow(d,x,y,122,29,"885D4CE2");
   Paint.Knot(d,x,y,13,"F4F0FF","45347F");
   for(int i=0;i<2;i++){
    d.PushTransform(new TranslateTransform(x,y));d.PushTransform(new ScaleTransform(i==0?1:-1,1));
    Paint.Path(d,"M18,-1 C34,2 37,-14 73,-10 C55,-8 46,-1 33,1 Q26,3 18,-1 Z",Paint.B("E7F1E8FF"),null);
    Paint.Path(d,"M21,3 C38,7 42,-5 62,-4 Q50,-1 43,3 C35,7 30,8 21,3 Z",Paint.B("CABFB9FF"),null);
    Paint.Path(d,"M20,6 Q31,12 48,5 C37,13 28,13 20,6 Z",Paint.B("B5DCD2FF"),null);
    Paint.Line(d,"70BEA9F4",.8,62,1,121,1);
    Paint.Star(d,87,1,5.2,"F2E7DDFF");Paint.Star(d,127,1,3.2,"D2C8BAFF");
    Paint.Star(d,75,-6,2,"EED8CDFF");
    d.Pop();d.Pop();
   }
  }
  protected override void OnRender(DrawingContext d){
   double w=Width,h=Height,x=w/2,y=h/2;
   bool active=Owner.Active(Id),fun=Owner.Fn&&FnLabel!=null;
   var rect=new Rect(0,0,w,h);
   if(Top){
    bool hot=Held||Over;
    Brush bg=hot?Paint.B(Id=="close"?"A863465D":"854E4978"):Paint.B("00FFFFFF");
    d.DrawRoundedRectangle(bg,null,rect,7,7);
    string c=hot||active?"FAF8FF":(Id=="spark"?"D1BAFF":"CAC6E7");
    if(Id=="spark"&&!active)c="827D9C";
    if(Symbol!=null)Paint.Icon(d,Symbol,Label==""?x:14,y,Label==""?1:.83,c);
    if(Label!="")Paint.Text(d,Label,Symbol==null?x:x+10,y-.4,Id=="size"?12:13.3,c,true,"Microsoft YaHei UI");
    return;
   }
   bool enter=Id=="enter",space=Id=="space";
   bool special=enter||active;
   double down=Held?2.2:0;
   var front=new Rect(.5,down+.3,w-1,h-3.6);
   string top=Modifier?"4C496D":"3D395C",bottom=Modifier?"313050":"262442",outline=Modifier?"8D8883B2":"786F6D98";
   if(space){top="524A91";bottom="332C66";outline="B98477CE";}
   if(Over){top="605789";bottom="393360";outline="D2AD9CFF";}
   if(special){top=Over?"E9E6FF":"D8D0FF";bottom=enter?"A998EF":"9889EA";outline="EBE5FF";}
   if(Held){top="EAE6FF";bottom="BFA7FF";outline="FFFFFF";}
   d.DrawRoundedRectangle(Paint.B("D70C0B1C"),null,new Rect(0,2.2,w,h-1.5),9.5,9.5);
   d.DrawRoundedRectangle(Paint.B(special?"6B59AD":"262641"),null,new Rect(.5,2.1,w-.9,h-2.8),9,9);
   d.DrawRoundedRectangle(Paint.Grad(top,bottom,83),Paint.P(outline,1),front,9,9);
   d.PushClip(new RectangleGeometry(front,9,9));
   d.DrawRoundedRectangle(null,Paint.P(special?"BAFFFFFF":"30DED9FF",1),new Rect(1.2,1+down,w-2.4,h-4.7),8.6,8.6);
   if(space||enter){
    var rand=new Random(326);
    for(int j=0;j<(space?63:23);j++)d.DrawEllipse(Paint.B(j%3==0?"A5FFF4FF":"66A5A1ED"),null,new Point(rand.Next(1,(int)w),rand.Next(1,(int)h)),.65,.65);
    if(enter){Paint.Star(d,w-13,10,5,"F7FFFFFF");Paint.Star(d,13,h-14,3,"C6FFF7FF");}
   }
   d.Pop();
   y+=down-2;
   string primary=special||Held?"272047":Modifier?"ECEBFF":"F8F6FF";
   if(space){WingBar(d,x,y);return;}
   string display=fun?FnLabel:Label;
   string icon=fun?null:Symbol;
   if(icon!=null)Paint.Icon(d,icon,display.Length==0?x:(enter?x+27:x-23),y,Id=="back"?1.1:display.Length==0?.95:.83,primary);
   if(Id=="caps")d.DrawEllipse(Paint.B(active?"F9FCFF":"9B93C7"),null,new Point(w-13,y),2.4,2.4);
   if(display.Length==0)return;
   if(Small!=null&&!fun){
    bool flip=Owner.Shift;
    Paint.Text(d,flip?Small:Label,x-4.4,y+2.5,20.2,primary,true);
    Paint.Text(d,flip?Label:Small,w-11,11.7,12.4,Held?"514478":"C4BEEB",true);
   }else{
    double txtsize=display.Length==1?20.6:Id=="lang"?15.2:display.Length>5?13.2:15.8;
    Paint.Text(d,display,x+(icon==null?0:enter?-11:12)-(Id=="caps"?3:0),y-.3,txtsize,primary,true,Id=="lang"?"Microsoft YaHei UI":"Segoe UI");
   }
  }
 }
 sealed class Twinkles : FrameworkElement {
  readonly Random rng=new Random(725);
  readonly List<Point> dots=new List<Point>();
  readonly List<Point> sparks=new List<Point>();
  public Twinkles(){
   Width=205;Height=300;IsHitTestVisible=false;
   for(int i=0;i<21;i++){double x=rng.Next(19,199);dots.Add(new Point(x,rng.Next(18,280)));}
   sparks.Add(new Point(40,108));sparks.Add(new Point(181,149));sparks.Add(new Point(68,236));sparks.Add(new Point(132,37));
  }
  public double Phase;
  protected override void OnRender(DrawingContext d){
   for(int i=0;i<dots.Count;i++){
    Point p=dots[i];double y=280-((Phase*(3+i%5)+p.Y)%262);
    if(y<129&&p.X>60&&p.X<160)continue;
    d.PushOpacity(Math.Min(1,Math.Min((y-18)/24,(280-y)/25))*(.54+.38*Math.Sin(1.8*Phase+i)));
    d.DrawEllipse(Paint.B("FBF2FF"),null,new Point(p.X+5*Math.Sin(Phase*.5+i),y),1.15,1.15);
    d.Pop();
   }
   for(int i=0;i<sparks.Count;i++){
    Point p=sparks[i];double a=.5+.44*Math.Sin(Phase*1.5+2*i);
    d.PushOpacity(a);Paint.Glow(d,p.X,p.Y,15,15,"BFBE86FF");Paint.Star(d,p.X,p.Y,5+4*a,"FFF6F4FF");d.Pop();
   }
  }
 }
}
