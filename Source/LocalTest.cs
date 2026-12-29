using System;
using System.Text;
using System.Threading;
using System.Linq;
class LocalTest{
 static int Main(string[] argv){
  Console.OutputEncoding=new UTF8Encoding(false);
  var input=new System.IO.StreamReader(Console.OpenStandardInput(),Encoding.UTF8).ReadToEnd().Trim();
  if(!argv.Contains("read-only")||!argv.Contains("--json")||argv.Last()!="-")return 1;
  if(input=="停止测试"){Thread.Sleep(7500);return 1;}
  if(input=="你好，龙娘。"){
   if(!argv.Contains("--image")||!System.IO.File.Exists(argv[Array.IndexOf(argv,"--image")+1]))return 2;
  }else if(input=="第二条"){
   if(!argv.Contains("resume")||!argv.Contains("00000000-0000-0000-0000-000000000002"))return 3;
  }else return 4;
  Console.WriteLine("{\"type\":\"thread.started\",\"thread_id\":\"00000000-0000-0000-0000-000000000002\"}");
  Console.WriteLine("{\"type\":\"item.completed\",\"item\":{\"type\":\"agent_message\",\"text\":\"本机测试已收到"+input+"\"}}");
  Console.WriteLine("{\"type\":\"turn.completed\"}");
  return 0;
 }
}
