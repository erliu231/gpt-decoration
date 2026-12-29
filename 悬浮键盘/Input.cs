using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace MoonKeys {
 static class Input {
  [StructLayout(LayoutKind.Explicit,Size=40)] internal struct Event {
   [FieldOffset(0)]public uint kind;
   [FieldOffset(8)]public ushort vk;
   [FieldOffset(10)]public ushort scan;
   [FieldOffset(12)]public uint flags;
  }
  [DllImport("user32.dll",SetLastError=true)]static extern uint SendInput(uint count,Event[] events,int size);
  [DllImport("user32.dll")]static extern uint MapVirtualKey(uint code,uint mode);
  [DllImport("user32.dll")]internal static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")]internal static extern bool IsWindow(IntPtr handle);
  [DllImport("user32.dll")]internal static extern int GetWindowLong(IntPtr h,int index);
  [DllImport("user32.dll")]internal static extern int SetWindowLong(IntPtr h,int index,int value);
  [DllImport("user32.dll")]static extern short GetKeyState(int vk);
  [DllImport("user32.dll")]internal static extern bool GetCursorPos(out CursorPoint p);
  [StructLayout(LayoutKind.Sequential)]public struct CursorPoint {public int X,Y;}
  public static bool CapsOn(){return (GetKeyState(20)&1)!=0;}
  public static void StayInactive(IntPtr window){
   SetWindowLong(window,-20,GetWindowLong(window,-20)|0x08000000|0x80);
   HwndSource.FromHwnd(window).AddHook(NoFocus);
  }
  static IntPtr NoFocus(IntPtr h,int message,IntPtr w,IntPtr l,ref bool handled){
   if(message==0x21||message==0x024B){handled=true;return new IntPtr(3);}
   return IntPtr.Zero;
  }
  static Event Stroke(int key,bool up){
   bool extended=key>=0x21&&key<=0x28||key==0x2D||key==0x2E||key==0x5B;
   return new Event{kind=1,vk=(ushort)key,scan=(ushort)(MapVirtualKey((uint)key,0)&255),flags=(extended?1u:0u)|(up?2u:0u)};
  }
  internal static Event[] Sequence(int vk,bool shift,bool ctrl,bool alt,bool win,string text){
   var list=new List<Event>();
   if(text!=null){
    foreach(char c in text){
     if(Char.IsControl(c))continue;
     list.Add(new Event{kind=1,scan=c,flags=4});
     list.Add(new Event{kind=1,scan=c,flags=6});
    }
   }else{
    if(win)list.Add(Stroke(0x5B,false));
    if(ctrl)list.Add(Stroke(17,false));
    if(alt)list.Add(Stroke(18,false));
    if(shift)list.Add(Stroke(16,false));
    list.Add(Stroke(vk,false));list.Add(Stroke(vk,true));
    if(shift)list.Add(Stroke(16,true));
    if(alt)list.Add(Stroke(18,true));
    if(ctrl)list.Add(Stroke(17,true));
    if(win)list.Add(Stroke(0x5B,true));
   }
   return list.ToArray();
  }
  // Only dispatch an explicit on-screen click, and only if the original recipient still has focus.
  public static bool Dispatch(IntPtr target,Event[] keys){
   if(target==IntPtr.Zero||keys.Length==0||!IsWindow(target)||GetForegroundWindow()!=target)return false;
   return SendInput((uint)keys.Length,keys,Marshal.SizeOf(typeof(Event)))==keys.Length;
  }
 }
}
