using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
partial class Studio {
 static int CheckForms(){
  official=true;
  app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  opts=json.Deserialize<Settings>("{\"Pet\":true,\"HD\":true,\"Size\":140,\"X\":1659,\"Y\":353}");
  BuildEntry();BuildPet();
  if(!dualForm||grown||opts.PetForm!=0||!opts.HD)throw new Exception("旧设置兼容性");
  var allMotions=new HashSet<string>();int changes=0;
  for(int i=0;i<7200;i++){
   bool before=grown;AdvanceForms(1.0/30);
   if(grown!=before)changes++;
   if(little.Opacity+lady.Opacity<.99)throw new Exception("空帧");
   if(nowPet-changeFrom>ChangeTime&&gesture!=0)allMotions.Add((grown?"L":"Q")+gesture);
  }
  if(changes!=8||allMotions.Count!=7)throw new Exception("变身次数或动作不完整 "+changes+" "+String.Join(", ",allMotions));
  for(int k=1;k<=2;k++){
   ChooseForm(k);
   for(int j=0;j<600;j++)AdvanceForms(.10);
   if(grown!=(k==2))throw new Exception("锁定失败");
   if(json.Deserialize<Settings>(json.Serialize(opts)).PetForm!=k)throw new Exception("保存失败");
  }
  double frozen=nowPet;
  TickForms(true);menuHeld=true;TickForms(false);menuHeld=false;
  if(nowPet!=frozen)throw new Exception("菜单或拖动未暂停");
  ChooseForm(1);
  opts.HD=false;AdvanceForms(3);if((chibi.Source==sprite)==amber)throw new Exception("sprite fallback");
  opts.HD=true;AdvanceForms(.05);if(chibi.Source==sprite)throw new Exception("HD");
  ChooseForm(0);AdvanceForms(31);AdvanceForms(2);
  if(!grown)throw new Exception("恢复自动");
  spell=1;AdvanceForms(.1);if(gesture!=6)throw new Exception("施展魔法");
  var menu=Menu();AddFormItems(menu);
  if(menu.Items.Count<3||((MenuItem)menu.Items[2]).Items.Count!=3)throw new Exception("菜单");
  foreach(int size in new[]{100,140,190}){
   opts.Size=size;PlacePet();
   if(pet.Left+pet.Width>SystemParameters.WorkArea.Right+.01||Math.Abs(pet.Top+pet.Height-opts.Y-size)>.01)throw new Exception("大小与脚下锚点");
  }
  opts.Size=140;PlacePet();
  int w=210,h=391;
  var preview=new DrawingVisual();
  using(var dc=preview.RenderOpen()){
   var back=new LinearGradientBrush(Color.FromRgb(23,23,50),Color.FromRgb(61,46,93),90);
   dc.DrawRectangle(back,null,new Rect(0,0,w*5,h*2));
   int[] shots={0,2,3,6,-1,0,1,2,4,5};
   for(int j=0;j<shots.Length;j++){
    grown=j>=4;gesture=Math.Max(0,shots[j]);blinkEnd=0;
    gestureFrom=nowPet-1;gestureEnd=nowPet+1;changeFrom=shots[j]<0?nowPet-.62:nowPet-4;
    RenderForms();
    var size=new Size(140,140*FormHeight);
    petRoot.Measure(size);petRoot.Arrange(new Rect(size));petRoot.UpdateLayout();
    var b=new RenderTargetBitmap(w,h,144,144,PixelFormats.Pbgra32);
    b.Render(petRoot);
    dc.DrawImage(b,new Rect(w*(j%5),h*(j/5),w,h));
   }
  }
  var sheet=new RenderTargetBitmap(w*5,h*2,96,96,PixelFormats.Pbgra32);sheet.Render(preview);
  var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(sheet));
  using(var file=File.Create(Path.Combine(root,"检查",amber?"琥珀双形态动作.png":"双形态动作.png")))enc.Save(file);
  File.WriteAllText(Path.Combine(root,"检查",amber?"forms-amber.txt":"forms.txt"),changes+" automatic transformations in 240 s; "+String.Join(", ",allMotions)+"; pin/unpin, pause, sprite selection, gestures, magic, sizing OK.");
  if(score!=null)score.Close();
  return 0;
 }
}
