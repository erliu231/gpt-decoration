using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Runtime.InteropServices;


partial class Studio {
 // Migrate the old shared file to a fixed Moon image only once.
 // The two registry paths must alternate so the native IME can reload in place.
 static string CandidatePath{get{return Path.Combine(skinDirectory,"月影白龙-候选窗.png");}}
 static string CandidateMaster(bool warm){return Path.Combine(skinDirectory,warm?"琥珀龙娘-候选窗.png":"星海之约-底图.png");}
 static bool EnsureMoonPicture(){
  byte[] source=File.ReadAllBytes(CandidateMaster(false));
  if(source.Length<1000||source[0]!=137||source[1]!=80||source[2]!=78||source[3]!=71)throw new InvalidDataException("候选框底图不完整");
  var current=File.Exists(CandidatePath)?File.ReadAllBytes(CandidatePath):null;
  if(current!=null&&current.SequenceEqual(source))return false;
  if(current!=null&&!current.SequenceEqual(File.ReadAllBytes(CandidateMaster(true))))throw new IOException("检测到其他候选框图片，已保留原文件");
  string temp=Path.Combine(skinDirectory,"candidate-"+Guid.NewGuid().ToString("N")+".png");
  try{
   File.WriteAllBytes(temp,source);
   if(current==null)File.Move(temp,CandidatePath);
   else File.Replace(temp,CandidatePath,null);
   return true;
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 static class InputRefresh {
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr p,IntPtr prev,string cls,string title);
  [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
  [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int key,out int v,int count);
  delegate bool Each(IntPtr h,IntPtr param);
  [DllImport("user32.dll")]static extern bool EnumWindows(Each callback,IntPtr param);
  static readonly string expected=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),@"SystemApps\MicrosoftWindows.Client.CBS_cw5n1h2txyewy\TextInputHost.exe");
  static readonly int session=Process.GetCurrentProcess().SessionId;
  static string Published{get{return Path.Combine(skinDirectory,"当前底图.txt");}}
  static string Label(bool warm){return warm?"Amber":"Moon";}
  public static bool Pending(bool warm){
   try{return !File.Exists(Published)||File.ReadAllText(Published).Trim()!=Label(warm);}
   catch(IOException){return true;}
  }
  public static void Ready(bool warm){
   if(exiting)return;
   string tmp=Published+"."+Guid.NewGuid().ToString("N");
   try{
    File.WriteAllText(tmp,Label(warm));
    if(File.Exists(Published))File.Replace(tmp,Published,null);
    else File.Move(tmp,Published);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
   EventWaitHandle pulse;
   if(EventWaitHandle.TryOpenExisting(@"Local\MoonPinyin.PictureReady",out pulse))using(pulse)pulse.Set();
   Report(DragonStyle.Name(warm)+" · 底图、选中条与龙娘已更新");
  }
  static bool Hidden(IntPtr h){
   int v;return !IsWindowVisible(h)||(DwmGetWindowAttribute(h,14,out v,4)==0&&v!=0);
  }
  static bool NoPanel(Process p){
   p.Refresh();
   if(p.MainWindowHandle==IntPtr.Zero||!Hidden(p.MainWindowHandle))return false;
   if(RibbonVisible())return false;
   int id=p.Id;
   // The emoji, handwriting, IME and voice panels can be hosted by a separate frame.
   return EnumWindows(delegate(IntPtr hwnd,IntPtr unused){
    if(!IsWindowVisible(hwnd))return true;
    int owner;GetWindowThreadProcessId(hwnd,out owner);
    if(owner==id&&!Hidden(hwnd))return false;
    IntPtr child=FindWindowEx(hwnd,IntPtr.Zero,"Windows.UI.Core.CoreWindow",null);
    if(child!=IntPtr.Zero){
     GetWindowThreadProcessId(child,out owner);
     if(owner==id&&(!Hidden(hwnd)||!Hidden(child)))return false;
    }
    return true;
   },IntPtr.Zero);
  }
  static Process Current(){
   Process match=null;
   foreach(var p in Process.GetProcessesByName("TextInputHost")){
    try{if(match==null&&p.SessionId==session&&String.Equals(p.MainModule.FileName,expected,StringComparison.OrdinalIgnoreCase)){match=p;continue;}}catch(Exception){}
    p.Dispose();
   }
   return match;
  }
  static bool RibbonVisible(){
   IntPtr layer=FindWindowEx(IntPtr.Zero,IntPtr.Zero,null,"月影白龙 · 候选框星光");
   return layer!=IntPtr.Zero&&IsWindowVisible(layer);
  }
  public static bool Selecting(){
   // A wallpaper or theme notification may dismiss an active IME. Hold the entire
   // change, including the call to Lively, until the user's selection has ended.
   if(RibbonVisible())return true;
   try{
    using(var p=Current()){
     if(p==null||p.MainWindowHandle==IntPtr.Zero)return false;
     return !NoPanel(p);
    }
   }catch(InvalidOperationException){return false;}
  }
  static void Report(string status){
   try{File.WriteAllText(Path.Combine(root,@"检查\候选底图.txt"),DateTime.Now.ToString("s")+" "+status);}catch(IOException){}catch(UnauthorizedAccessException){}
  }
 }
}

