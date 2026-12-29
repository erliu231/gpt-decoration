using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

partial class Studio {
 // Both panels sample one persistent bitmap. Decode off-thread and commit a complete
 // frame in one write. A slow or damaged frame never clears the visible surface.
 sealed class ComicFrames {
  const int Width=840,Height=1260,Rate=24,Count=288,Stride=Width*3;
  readonly List<int> offsets=new List<int>(Count+1);
  readonly byte[] bytes, pixels=new byte[Height*Stride];
  readonly Stopwatch time=new Stopwatch();
  readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Render);
  public readonly WriteableBitmap Surface;
  int shown=-1;
  bool pending;
  public bool Running {get{return time.IsRunning;}}
  public ComicFrames(string file) {
   bytes=File.ReadAllBytes(file);
   for(int i=0;i+1<bytes.Length;i++)if(bytes[i]==255&&bytes[i+1]==216)offsets.Add(i);
   if(offsets.Count!=Count)throw new InvalidDataException("漫画帧数错误");
   offsets.Add(bytes.Length);
   Surface=new WriteableBitmap(Width,Height,96,96,PixelFormats.Bgr24,null);
   DecodeFrame(0);Present(0);
   timer.Tick+=OnTick;
  }
  void DecodeFrame(int index){
   using(var stream=new MemoryStream(bytes,offsets[index],offsets[index+1]-offsets[index],false)){
    var decoder=new JpegBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.None);
    BitmapSource b=decoder.Frames[0];
    if(b.PixelWidth!=Width||b.PixelHeight!=Height)throw new InvalidDataException("漫画尺寸错误");
    if(b.Format!=PixelFormats.Bgr24)b=new FormatConvertedBitmap(b,PixelFormats.Bgr24,null,0);
    b.CopyPixels(pixels,Stride,0);
   }
  }
  void Present(int index){
   Surface.WritePixels(new Int32Rect(0,0,Width,Height),pixels,Stride,0);
   shown=index;
  }
  public void Run(bool play){
   if(play==Running)return;
   if(play){
    time.Start();timer.Interval=TimeSpan.FromMilliseconds(1);timer.Start();
   }else{timer.Stop();time.Stop();}
  }
  async void OnTick(object sender,EventArgs e){
   timer.Stop();
   if(pending||!Running)return;
   pending=true;
   try{
    int index=(int)((long)(time.Elapsed.TotalSeconds*Rate)%Count);
    if(index!=shown){
     await Task.Run(()=>DecodeFrame(index));
     if(Running)Present(index);
    }
   }catch(Exception){/* Keep the last complete frame. */}
   finally{
    pending=false;
    if(Running){
     double pos=time.Elapsed.TotalSeconds*Rate;
     double until=(Math.Floor(pos)+1-pos)*1000/Rate;
     timer.Interval=TimeSpan.FromMilliseconds(Math.Max(1,Math.Ceiling(until)));
     timer.Start();
    }
   }
  }
  public void Close(){Run(false);timer.Tick-=OnTick;}
  public void Verify(){
   if(Running||pending)throw new InvalidOperationException();
   // Check every source frame, including both sides of the wrap, using a sparse grid.
   byte[] last=new byte[2*36*96];
   for(int i=0;i<=Count;i++){
    DecodeFrame(i%Count);
    for(int side=0;side<2;side++){
     int total=0,delta=0;
     for(int y=0;y<96;y++)for(int x=0;x<36;x++){
      int k=(side*96+y)*36+x;
      int p=(y*13+5)*Stride+(side*420+x*11+10)*3+1;
      byte c=pixels[p];total+=c;delta+=Math.Abs(c-last[k]);last[k]=c;
     }
     if(total<36*96*26||(i>0&&delta>36*96*15))throw new InvalidDataException("漫画异常帧 "+i+" / "+side);
    }
    if(i==Count-1||i==Count)Present(i%Count);
   }
  }
 }
}
