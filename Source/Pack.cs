using System;
using System.IO;
using System.IO.Compression;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
class Pack{
 static void Main(){
 byte[] data=File.ReadAllBytes("检查/sprite.raw");
 for(int i=0;i<data.Length;i+=4){
 double m=(data[i+2]+data[i+1])*.5;
 if(m<24){data[i]=data[i+1]=data[i+2]=data[i+3]=0;continue;}
 double a=Math.Min(1,(m-23)/96);
 if(a<1){
 for(int j=0;j<3;j++){
 double b=j==0?34:j==1?14:2;
 data[i+j]=(byte)Math.Min(255,Math.Max(0,(data[i+j]-b*(1-a))/a));
 }}
 data[i+3]=(byte)(255*a);
 }
 using(var f=File.Create("Assets/pet.dat"))using(var z=new DeflateStream(f,CompressionLevel.Optimal))z.Write(data,0,data.Length);
 using(var bmp=new Bitmap(140,140,PixelFormat.Format32bppArgb)){
 var bits=bmp.LockBits(new Rectangle(0,0,140,140),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
 Marshal.Copy(data,78400*38,bits.Scan0,78400);
 bmp.UnlockBits(bits);bmp.Save("Assets/avatar.png",ImageFormat.Png);
 using(var f=File.Create("Assets/moon.ico"))using(var bw=new BinaryWriter(f)){
 var png=File.ReadAllBytes("Assets/avatar.png");
 bw.Write((ushort)0);bw.Write((ushort)1);bw.Write((ushort)1);bw.Write((byte)140);bw.Write((byte)140);bw.Write((ushort)0);bw.Write((ushort)1);bw.Write((ushort)32);bw.Write(png.Length);bw.Write(22);bw.Write(png);
 }}
 }
}

