using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Threading;
using System.Collections.Generic;

partial class Studio {
 // Keep a complete staged copy until the committed file has been verified.
 static void Commit(string path, string content) {
  string pending=path+".tmp";
  var bytes=new UTF8Encoding(false,true).GetBytes(content);
  using(var stream=new FileStream(pending,FileMode.Create,FileAccess.Write,FileShare.None)){
   stream.Write(bytes,0,bytes.Length);
   stream.Flush(true);
  }
  if(!File.ReadAllBytes(pending).SequenceEqual(bytes))throw new IOException("暂存文件校验失败。");
  if(File.Exists(path)){
   try {File.Replace(pending,path,null);return;}
   catch(IOException e) {
    int code=e.HResult & 65535;
    if(code!=87 && code!=17 && code!=50 && code!=1)throw;
   }
   catch(ArgumentException){if(!File.Exists(pending))throw;}
  }else{
   try{File.Move(pending,path);return;}
   catch(IOException e){if((e.HResult & 65535)!=17)throw;}
  }
  File.Copy(pending,path,true);
  if(!File.ReadAllBytes(path).SequenceEqual(bytes))throw new IOException("写入后校验失败，已保留暂存文件。");
  File.Delete(pending);
 }
 static T ReadLatest<T>(string path,T empty) where T:class{
  string pending=path+".tmp";
  bool prefer=File.Exists(pending)&&(!File.Exists(path)||File.GetLastWriteTimeUtc(pending)>=File.GetLastWriteTimeUtc(path));
  Exception failure=null;
  foreach(string candidate in prefer?new[]{pending,path}:new[]{path,pending}){
   if(!File.Exists(candidate))continue;
   T found;
   try{
    string content=File.ReadAllText(candidate,new UTF8Encoding(false,true));
    found=json.Deserialize<T>(content);
    if(found==null)throw new InvalidDataException("记录为空");
   }catch(Exception e){failure=e;continue;}
   if(candidate==pending){
    // Leave the last good staged file intact even when recovery is interrupted.
    File.Copy(pending,path,true);
    if(File.ReadAllBytes(pending).SequenceEqual(File.ReadAllBytes(path)))File.Delete(pending);
   }
   return found;
  }
  if(failure!=null)throw new InvalidDataException("无法读取 "+Path.GetFileName(path)+"，原文件已保留。",failure);
  return empty;
 }
 static void StorageTest(){
  string dir=Local("storage-test-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  var s=Path.Combine(dir,"settings.json");var c=Path.Combine(dir,"conversations.json");
  try{
   var ch=new Chat{Title="对话保存测试",Dir=dir};
   var list=new List<Chat>{ch};
   for(int i=0;i<20;i++){
    Commit(s,json.Serialize(new Settings{Size=100+i,X=i,Y=i*2,Top=i%2==0}));
    ch.Messages.Add(new Line("我","本机测试 "+i+" 🌙\n第二行"));
    Commit(c,json.Serialize(list));
    var settings=ReadLatest<Settings>(s,null);
    var chats=ReadLatest<List<Chat>>(c,null);
    if(settings.X!=i||settings.Top!=(i%2==0)||chats[0].Messages.Count!=i+1||chats[0].Messages[i].Text!=ch.Messages[i].Text)throw new IOException("roundtrip error");
   }
   File.WriteAllText(s+".tmp",json.Serialize(new Settings{X=1666}));
   if(ReadLatest<Settings>(s,null).X!=1666||File.Exists(s+".tmp"))throw new IOException("staging recovery failed");
   File.WriteAllText(c+".tmp","[{");
   if(ReadLatest<List<Chat>>(c,null)[0].Messages.Count!=20)throw new IOException("invalid staging fallback failed");
   File.WriteAllText(c,"[");
   File.WriteAllText(c+".tmp",json.Serialize(list));
   if(ReadLatest<List<Chat>>(c,null)[0].Messages.Count!=20||File.Exists(c+".tmp"))throw new IOException("damaged primary recovery failed");
   File.WriteAllText(Path.Combine(root,"检查","storage-test.txt"),"20 settings + 20 history roundtrips passed. Recovered latest, rejected truncated staging, recovered damaged main. "+File.GetAttributes(c));
  }finally{foreach(string file in new[]{s,s+".tmp",c,c+".tmp"})File.Delete(file);Directory.Delete(dir);}
 }
}

