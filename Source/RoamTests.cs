using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
partial class Studio{
 static int CheckRoam(bool reelPreview){
  official=true;testingRoam=true;
  app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  opts=json.Deserialize<Settings>("{\"HD\":true,\"Size\":140,\"X\":1659,\"Y\":353}");
  BuildEntry();BuildPet();
  if(!roamReady||opts.RoamMode!=0||!dualForm)throw new Exception("Missing sprites or settings");
  if(reelPreview){ShowRehearsal();if(score!=null)score.Close();return 0;}
  double homeX=opts.X,homeY=opts.Y;
  int count=0;var seen=new HashSet<int>();
  foreach(int size in new[]{100,140,190}){
   ResizeCompanion(size);
   simArea=new Rect(0,0,size==140?1706:1150,size==140?1018:720);
   pet.Left=simArea.Right-pet.Width;pet.Top=135;
   firstTrip=true;departAt=nowPet+1;flightAt=nowPet+9.4;
   double x0=pet.Left,y0=pet.Top;
   int initial=flightsTaken,walks=stepsTaken;
   for(int j=0;j<7200;j++){
    AdvanceForms(1.0/30);
    if(pet.Left<-.001||pet.Top<-.001||pet.Left+pet.Width>simArea.Right+.01||pet.Top+pet.Height>simArea.Bottom+.01)
     throw new Exception("Desktop bounds failed");
    if(Math.Abs(pet.Left-x0)>31||Math.Abs(pet.Top-y0)>31)throw new Exception("Jump in path "+j);
    if(travelling){
     if(Math.Abs(roaming.Opacity+idleLayer.Opacity-1)>.01)throw new Exception("Blank cel");
     if(Math.Abs(Canvas.GetLeft(traveller))+traveller.Width>pet.Width+22||Canvas.GetTop(traveller)<-3)throw new Exception("Sprite overflow "+currentCel);
     seen.Add((grown?10:0)+currentCel);
     var saved=nowPet;menuHeld=true;TickForms(false);menuHeld=false;TickForms(true);
     if(saved!=nowPet)throw new Exception("Pause");
    }
    count++;x0=pet.Left;y0=pet.Top;
   }
   if(stepsTaken-walks<8||flightsTaken-initial<3)throw new Exception("Insufficient movement");
   StopTrip(1);
  }
  foreach(int mode in new[]{1,2}){
   opts.RoamMode=mode;int before=flightsTaken;int n=stepsTaken;
   for(int i=0;i<1200;i++)AdvanceForms(.05);
   if(flightsTaken!=before||(mode==2&&n!=stepsTaken)||(mode==1&&n==stepsTaken))throw new Exception("Motion menu");
   StopTrip(2);
  }
  foreach(bool tall in new[]{false,true}){
   ChooseForm(tall?2:1);AdvanceForms(1.5);
   foreach(bool air in new[]{false,true}){
    CommandTrip(air);
    for(int j=0;j<300;j++){
     AdvanceForms(1.0/30);if(travelling)seen.Add((grown?10:0)+currentCel);
    }
   }
  }
  if(seen.Count!=16||homeX!=opts.X||homeY!=opts.Y)throw new Exception("Cels or anchor "+seen.Count);
  CommandTrip(true);AdvanceForms(.40);simArea=new Rect(0,0,800,600);AdvanceForms(.05);
  if(travelling||pet.Left+pet.Width>800.01||pet.Top+pet.Height>600.01)throw new Exception("Resolution change");
  string result=count+" samples; "+stepsTaken+" walks, "+flightsTaken+" flights, "+seen.Count+" walking/flying cels. Bounds, continuity, pause, resize, controls, saved anchor OK.";
  File.WriteAllText(Path.Combine(root,"检查","roam.txt"),result);
  if(score!=null)score.Close();return 0;
 }
 static void ShowRehearsal(){
  // A compact rehearsal stage reuses the pet's actual WPF layers and movement clock.
  const int w=896,h=540;
  simArea=new Rect(0,0,w,h);
  pet.Left=w-pet.Width-20;pet.Top=h-pet.Height-22;
  opts.RoamMode=2;opts.PetForm=1;nextChange=Double.PositiveInfinity;
  var start=new ProcessStartInfo(Environment.GetEnvironmentVariable("PET_PREVIEW_ENCODER"),
   "-y -loglevel error -f rawvideo -pix_fmt bgra -s 896x540 -r 24 -i - -an -c:v libx264 -preset veryfast -threads 5 -crf 16 -pix_fmt yuv420p -movflags +faststart \""+
    Path.Combine(root,"双形态桌宠","散步与飞行.mp4")+"\"");
  start.UseShellExecute=false;start.CreateNoWindow=true;start.RedirectStandardInput=true;
  var bg=new DrawingVisual();
  using(var c=bg.RenderOpen()){
   c.DrawRectangle(new LinearGradientBrush(Color.FromRgb(14,16,45),Color.FromRgb(59,48,91),80),null,new Rect(0,0,w,h));
   var rng=new Random(135);
   var dots=Brush("#51C5DAFF");
   for(int j=0;j<75;j++){
    double r=.35+1.1*rng.NextDouble();
    c.DrawEllipse(dots,null,new Point(w*rng.NextDouble(),h*rng.NextDouble()),r,r);
   }
   c.DrawLine(new Pen(Brush("#53828BE0"),1),new Point(0,h-12),new Point(w,h-12));
  }
  var bytes=new byte[w*h*4];
  var view=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
  using(var p=Process.Start(start)){
   var child=new RenderTargetBitmap((int)Math.Ceiling(pet.Width),(int)Math.Ceiling(pet.Height),96,96,PixelFormats.Pbgra32);
   for(int i=0;i<528;i++){
    if(i==12||i==294)CommandTrip(false);
    if(i==121||i==380)CommandTrip(true);
    if(i==253)ChooseForm(2);
    AdvanceForms(1.0/24);
    var size=new Size(pet.Width,pet.Height);
    petRoot.Measure(size);petRoot.Arrange(new Rect(size));petRoot.UpdateLayout();
    child.Clear();child.Render(petRoot);
    var draw=new DrawingVisual();
    using(var c=draw.RenderOpen()){
     c.DrawImage(child,new Rect(Math.Round(pet.Left),Math.Round(pet.Top),child.PixelWidth,child.PixelHeight));
    }
    view.Clear();view.Render(bg);view.Render(draw);
    view.CopyPixels(bytes,w*4,0);
    p.StandardInput.BaseStream.Write(bytes,0,bytes.Length);
   }
   p.StandardInput.Close();p.WaitForExit();
   if(p.ExitCode!=0)throw new Exception("Preview encoding failed");
  }
 }
}
