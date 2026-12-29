using Microsoft.Win32;
using System;
internal static class DragonStyle {
 const string Key=@"Software\MoonDragonDesk";
 public static bool Amber {
  get {
   try { using(var k=Registry.CurrentUser.OpenSubKey(Key))return k!=null&&"Amber"==k.GetValue("ActiveStyle") as string; }
   catch{return false;}
  }
  set{using(var k=Registry.CurrentUser.CreateSubKey(Key))k.SetValue("ActiveStyle",value?"Amber":"Moon",RegistryValueKind.String);}
 }
 public static string Name(bool warm){return warm?"琥珀龙娘":"月影白龙";}
}
