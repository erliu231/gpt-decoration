using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Diagnostics;
partial class Studio{
 static void Snap(string name){
  var size=new Size(1190,744);var rootGrid=Ui<Grid>("Root");
  rootGrid.Measure(size);rootGrid.Arrange(new Rect(size));rootGrid.UpdateLayout();
  var pic=new RenderTargetBitmap(1190,744,96,96,PixelFormats.Pbgra32);pic.Render(rootGrid);
  var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(pic));
  using(var f=File.Create(Path.Combine(root,"检查",name+".png")))png.Save(f);
 }
 static int Smoke(bool full){
  string report=Path.Combine(root,"检查","smoke.txt");
  File.WriteAllText(report,"Window smoke test\n");
  win.WindowStartupLocation=WindowStartupLocation.Manual;win.Left=-5500;win.Top=0;win.ShowInTaskbar=false;win.ShowActivated=false;
  pet.Topmost=false;pet.Left=-4700;pet.Top=0;
  win.Loaded+=async delegate{
   try{
    PlayIntro();await System.Threading.Tasks.Task.Delay(470);
    if(!playing)throw new Exception("intro");
    File.AppendAllText(report,"intro started, pet frame "+pos+"\n");
    if(full){
     await System.Threading.Tasks.Task.Delay(14100);
     if(playing||Ui<Grid>("Intro").IsVisible||!Ui<Grid>("Shell").IsVisible)throw new Exception("intro transition");
     File.AppendAllText(report,"Full intro ended successfully\n");
    }else EndIntro(true);
    await System.Threading.Tasks.Task.Delay(2100);
    File.AppendAllText(report,"loop ready="+ready+", failed="+loopFailed+", position="+loop.Position+"\n");
    Snap("window");
    HideWindow();await System.Threading.Tasks.Task.Delay(200);
    if(win.IsVisible||!pet.IsVisible)throw new Exception("hide window");
    win.Show();await System.Threading.Tasks.Task.Delay(600);
    File.AppendAllText(report,"window restored, pet frame "+pos+", position="+loop.Position+"\n");
    if(!win.IsVisible||!ready||loop.Position.TotalSeconds<0.1)throw new Exception("video unavailable");
    if(full){
     if(!File.Exists(Path.Combine(root,"检查","LocalTest.exe")))throw new Exception("Missing offline test");
     current.Dir=root;SetImage(Asset("night.png"));entry.Text="你好，龙娘。";Send();
     for(int i=0;busy&&i<100;i++)await System.Threading.Tasks.Task.Delay(50);
     if(busy||current.Messages.Count!=2||current.Messages[1].Text!="本机测试已收到你好，龙娘。")throw new Exception("UTF8 offline initial prompt "+T("Status").Text);
     entry.Text="第二条";Send();
     for(int i=0;busy&&i<100;i++)await System.Threading.Tasks.Task.Delay(50);
     if(busy||current.Messages.Count!=4||current.Messages[3].Text!="本机测试已收到第二条")throw new Exception("offline resume "+T("Status").Text);
     entry.Text="停止测试";Send();await System.Threading.Tasks.Task.Delay(400);
     if(!busy||pos<270)throw new Exception("pet did not switch");
     Stop();
     for(int i=0;busy&&i<50;i++)await System.Threading.Tasks.Task.Delay(50);
     if(busy||!stopping||current.Messages.Count!=5)throw new Exception("offline stop");
     File.AppendAllText(report,"Offline mock OK: UTF8, image argument, resume, pet reaction, cancellation\n");
     var loaded=json.Deserialize<System.Collections.Generic.List<Chat>>(json.Serialize(all));
     if(loaded.Count!=1||loaded[0].Messages.Count!=5)throw new Exception("history");
     File.AppendAllText(report,"History serialization OK\n");
    }
    exiting=true;loop.Close();app.Shutdown(0);
   }catch(Exception e){Fail(e);exiting=true;app.Shutdown(1);}
  };
  pet.Show();win.Show();return app.Run();
 }
 static void Check(){
  StorageTest();PetPreview();string report="testing";
  Snap("home");PlayIntro();
  report+="\nIntro frames "+(starts.Count-1);
  if(starts.Count<395)throw new Exception("Bad clip");
  for(int j=0;j<starts.Count-1;j++){var f=Decode(j);if(j==120)Ui<Image>("Movie").Source=f;}
  Snap("introCheck");EndIntro(true);
  for(int j=0;j<375;j++)Frame(j);
  for(int k=0;k<700;k++){busy=(k>280&&k<475);Frame(Step());}busy=false;
  var answer=new Answer();
  answer.Take("{\"type\":\"thread.started\",\"thread_id\":\"00000000-0000-0000-0000-000000000001\"}");
  answer.Take("{\"type\":\"item.completed\",\"item\":{\"type\":\"agent_message\",\"text\":\"这是一条本地测试回复。\\n\\n\u0060\u0060\u0060python\\nprint('hello')\\n\u0060\u0060\u0060\"}}");
  if(answer.Id.Length!=36||answer.Last.Length==0)throw new Exception("JSON error");
  current.Title="主题测试";current.Messages.Add(new Line("我","你好"));current.Messages.Add(new Line("月影白龙  ·  Codex",answer.Last));all.Add(current);SelectChat(current);
  Snap("replyCheck");
  report+="\nPet: 375 frames\nCLI: "+Cli()+"\n"+Arguments("", "")+"\n"+Arguments(answer.Id,Asset("night.png"));
  using(var proc=Process.Start(new ProcessStartInfo(Cli(),"login status"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true})){
   proc.WaitForExit();report+="\nStatus exit: "+proc.ExitCode;
  }
  File.WriteAllText(Path.Combine(root,"检查","passed.txt"),report);
 }

 // --check --edition runs the entry player on a silent dispatcher, without showing a window.
 static int CheckEdition(){
  var report=Path.Combine(root,"检查","edition.txt");
  File.WriteAllText(report,"Moonlight comic\n");
  app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  BuildEntry();
  app.Startup+=async delegate {
   try{
    if(!json.Deserialize<Settings>("{\"Art\":true}").Music||!json.Deserialize<Settings>("{}").Animate)throw new Exception("defaults");
    var frame=new Bounds{X=-12,Y=-12,R=2572,B=1541};
    var bar=new Rect(399,54,2143,69);var input=new Rect(942,1379,1068,60);
    var no=new Rect[0];var usage=new[]{new Rect(96,1181,391,280)};
    var normal=PlanSpace(IntPtr.Zero,frame,bar,input,usage);
    if(normal==null||normal.SuppressLeft||normal.SuppressRight||normal.Cutouts[0].Count!=0||normal.Left+normal.Width>=input.Left||normal.Right<=input.Right)throw new Exception("normal layout");
    var left=PlanSpace(IntPtr.Zero,frame,bar,input,new[]{new Rect(175,300,500,500)});
    if(left.SuppressLeft||left.SuppressRight||left.Cutouts[0].Count!=1||left.Cutouts[1].Count!=0)throw new Exception("overlap");
    var popup=PlanSpace(IntPtr.Zero,frame,bar,input,new[]{new Rect(1400,290,200,200)});
    if(popup.SuppressLeft||popup.SuppressRight||popup.Cutouts[0].Count+popup.Cutouts[1].Count!=0)throw new Exception("central popup");
    var modal=PlanSpace(IntPtr.Zero,frame,bar,input,new[]{new Rect(0,0,2560,1530)});
    if(!modal.SuppressLeft||!modal.SuppressRight)throw new Exception("full cover");
    var narrow=PlanSpace(IntPtr.Zero,frame,new Rect(399,54,1440,69),new Rect(515,1379,1068,60),no);
    if(!narrow.SuppressRight||!narrow.SuppressLeft)throw new Exception("narrow");
    if(!SameFrame(frame,new Bounds{X=-12,Y=-12,R=2571,B=1541})||SameFrame(frame,new Bounds{X=0,Y=0,R=1550,B=1300}))throw new Exception("frame drift");
    int cases=0;
    foreach(double zoom in new double[]{1,1.25,1.5,1.75,2,2.5}){
     for(int w=1150;w<=4096;w+=50){
      int offset=w>2000?-w:0;
      var f=new Bounds{X=offset,Y=0,R=w+offset,B=(int)(w*.65)};
      var t=new Rect(offset+260*zoom,35*zoom,w-270*zoom,46*zoom);
      double mw=Math.Min(712*zoom,t.Width-80*zoom);
      var edit=new Rect(t.Left+(t.Width-mw)*.5,f.B-95*zoom,mw,40*zoom);
      var q=PlanSpace(IntPtr.Zero,f,t,edit,no);
      if(q==null||(!q.SuppressLeft&&(q.Left<t.Left||q.Left+q.Width>=edit.Left||q.Right<=edit.Right||q.Right+q.Width>t.Right||q.Y<t.Bottom||q.Y+q.Height>f.B)))throw new Exception("DPI: "+w+" / "+zoom);
      cases++;
     }
    }
    File.AppendAllText(report,"Usage, single-side occlusion, narrow mode and "+cases+" sizes passed.\n");
    CheckPictureRules();
    File.AppendAllText(report,"Preview guard: full-window, zoom, keyboard, press/cancel, stale layout, restore and menu regression passed.\n");
    PrepareReel();
    if(reel==null)throw new Exception("comic fallback");
    reel.Verify();
    var firstSurface=reel.Surface;
    reel.Run(true);await System.Threading.Tasks.Task.Delay(250);reel.Run(false);
    reel.Run(true);await System.Threading.Tasks.Task.Delay(250);reel.Run(false);
    if(firstSurface!=reel.Surface)throw new Exception("lost shared surface");
    reel.Close();
    File.AppendAllText(report,"Verified 288 frames, loop boundary, persistent surface and resume.\n");
    for(int i=0;i<50&&!scoreReady;i++)await System.Threading.Tasks.Task.Delay(100);
    if(!scoreReady||score.Volume!=0||!score.HasAudio)throw new Exception("WAV unavailable");
    EntryPlay(true);
    await System.Threading.Tasks.Task.Delay(820);
    if(!playing||score.Position.TotalSeconds<.35||screenMovie.Source==null)throw new Exception("score start "+score.Position);
    File.AppendAllText(report,"A/V started at "+score.Position+" / "+watch.Elapsed+"\n");
    ToggleMusic();await System.Threading.Tasks.Task.Delay(310);
    if(opts.Music||score.Position.TotalSeconds>.1)throw new Exception("mute "+score.Position);
    ToggleMusic();await System.Threading.Tasks.Task.Delay(620);
    File.AppendAllText(report,"A/V resumed at "+score.Position+" / "+watch.Elapsed+"\n");
    if(!opts.Music||Math.Abs((score.Position-watch.Elapsed).TotalSeconds)>.35)throw new Exception("resume");
    EndEntry();await System.Threading.Tasks.Task.Delay(300);
    if(playing||film.IsEnabled||score.Position.TotalSeconds>.1||screenMovie.Source!=null)throw new Exception("skip");
    File.AppendAllText(report,"Mute, unmute and skip passed.\n");
    EntryPlay(true);await System.Threading.Tasks.Task.Delay(11400);
    if(!playing||Math.Abs((score.Position-watch.Elapsed).TotalSeconds)>.35)throw new Exception("sync at "+watch.Elapsed+" / "+score.Position);
    File.AppendAllText(report,"A/V near end "+score.Position+" / "+watch.Elapsed+"\n");
    await System.Threading.Tasks.Task.Delay(2400);
    if(playing||film.IsEnabled||score.Position.TotalSeconds>.1||watch.Elapsed.TotalSeconds<13.3||screenMovie.Source!=null)throw new Exception("replay or end");
    File.AppendAllText(report,"Replay and natural stop passed. Video: "+watch.Elapsed+" Audio: "+score.NaturalDuration+"\n");
    exiting=true;score.Close();app.Shutdown(0);
   }catch(Exception e){exiting=true;File.AppendAllText(report,e.ToString());app.Shutdown(1);}
  };
  return app.Run();
 }
}
