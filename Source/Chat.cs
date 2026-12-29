using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Documents;
using System.Text;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using Forms=System.Windows.Forms;
using IO=System.IO.Path;
partial class Studio {
 static string attachment="";
 static bool busy,stopping;
 static Process child;
 static void WireChat(){
  On("NewChat",NewChat);On("QuickNew",NewChat);
  On("Attach",()=>{
   var dialog=new Microsoft.Win32.OpenFileDialog{Title="附加图片",Filter="图片|*.png;*.jpg;*.jpeg;*.webp"};
   if(dialog.ShowDialog(win)==true)SetImage(dialog.FileName);
  });
  On("Attachment",()=>SetImage(""));
  On("Folder",()=>{
   using(var dlg=new Forms.FolderBrowserDialog{Description="为新对话选择只读工作目录",SelectedPath=current.Dir,ShowNewFolderButton=false}){
    if(dlg.ShowDialog()==Forms.DialogResult.OK){string q=entry.Text,pic=attachment;SelectChat(new Chat{Dir=dlg.SelectedPath});entry.Text=q;SetImage(pic);}
   }
  });
  entry.TextChanged+=delegate{Show("Hint",entry.Text.Length==0);EnableSend();};
  entry.PreviewKeyDown+=(s,e)=>{
   if(e.Key==Key.Enter&&(Keyboard.Modifiers&ModifierKeys.Shift)==0){e.Handled=true;if(!busy)Send();}
  };
  On("Send",()=>{if(busy)Stop();else Send();});
 }
 static void EnableSend(){B("Send").IsEnabled=busy||entry.Text.Trim().Length>0;}
 static void SetImage(string path){
  attachment=path;Show("Attachment",path.Length>0);
  B("Attachment").Content=IO.GetFileName(path)+"   ×";EnableSend();
 }
 static void NewChat(){if(!busy)SelectChat(new Chat{Dir=Home});}
 static void SelectChat(Chat chat){
  if(busy)return;
  current=chat;entry.Clear();SetImage("");Note("");
  T("Dir").Text=chat.Dir==Home?"默认目录":new DirectoryInfo(chat.Dir).Name;
  B("Folder").ToolTip="更换工作目录会新建对话\n"+chat.Dir;
  Ui<StackPanel>("Log").Children.Clear();
  foreach(var l in chat.Messages)Message(l.Role,l.Text);
  Refresh();entry.Focus();
 }
 static void Refresh(){
  T("ChatTitle").Text=current.Title;bool h=current.Messages.Count>0;
  Show("History",h);Show("Landing",!h);
  var recent=Ui<StackPanel>("Recent");recent.Children.Clear();
  if(all.Count==0)recent.Children.Add(new TextBlock{Text="还没有对话",FontSize=12,Foreground=Brush("#ABA7BB"),Margin=new Thickness(12,3,0,0)});
  foreach(var item in all){
   var c=item;
   var b=new Button{Content=new TextBlock{Text=c.Title,TextTrimming=TextTrimming.CharacterEllipsis,MaxWidth=155,FontSize=13},HorizontalContentAlignment=HorizontalAlignment.Left,ToolTip=c.Title,Margin=new Thickness(0,1,0,2)};
   if(current==c)b.Background=Brush("#435D5777");b.Click+=delegate{SelectChat(c);};
   b.ContextMenu=Menu();Item(b.ContextMenu,"从本机列表移除",()=>{
    if(busy)return;
    if(MessageBox.Show(win,"从月影白龙移除这段对话？Codex 自己保存的会话不受影响。","移除记录",MessageBoxButton.OKCancel)==MessageBoxResult.OK){
     all.Remove(c);if(current==c)NewChat();else Refresh();SaveChats();
    }
   });
   recent.Children.Add(b);
  }
  Ui<ScrollViewer>("Scroll").ScrollToEnd();
  EnableSend();
 }
 static void Message(string role,string text){
  var log=Ui<StackPanel>("Log");bool mine=role=="我";
  var pack=new StackPanel{Margin=new Thickness(4,6,4,16)};
  var top=new DockPanel{Margin=new Thickness(0,0,0,5)};
  var copy=new Button{Content="复制",FontSize=11,Padding=new Thickness(6,3,6,3),Foreground=Brush("#C8C0D9")};
  copy.Click+=delegate{try{Clipboard.SetText(text);copy.Content="已复制";}catch{copy.Content="重试";}};
  DockPanel.SetDock(copy,Dock.Right);top.Children.Add(copy);
  top.Children.Add(new TextBlock{Text=role,FontWeight=FontWeights.DemiBold,FontSize=13,Foreground=Brush(mine?"#C5CFED":"#DCC2FF")});
  pack.Children.Add(top);
  foreach(var part in Regex.Split(text,@"(" + "\x60\x60\x60" + @"[\s\S]*?" + "\x60\x60\x60"+ @")")){
   bool code=part.StartsWith("\x60\x60\x60")&&part.Length>=6;
   string body=code?part.Substring(3,part.Length-6).Trim('\r','\n'):part.Trim('\r','\n');
   if(body.Length==0)continue;
   TextBox t=new TextBox{Text=body,TextWrapping=TextWrapping.Wrap,Foreground=Brush("#FAF8FF"),IsReadOnly=true,IsReadOnlyCaretVisible=false,Focusable=true,BorderThickness=new Thickness(0),Background=Brushes.Transparent,FontSize=15,Padding=new Thickness(0),IsTabStop=false};
   TextBlock.SetLineHeight(t,24);
   if(code){t.Background=Brush("#D0080B15");t.Padding=new Thickness(10);t.FontFamily=new FontFamily("Consolas, Microsoft YaHei UI");t.Margin=new Thickness(0,6,0,6);t.FontSize=14;}
   pack.Children.Add(t);
  }
  log.Children.Add(pack);
 }
 static void Busy(bool on){
  busy=on;B("Send").Content=on?"\uE71A":"\uE74A";
  B("Send").ToolTip=on?"停止生成":"发送消息";
  foreach(string k in new[]{"NewChat","QuickNew","Folder","Attach"})B(k).IsEnabled=!on;
  Ui<StackPanel>("Recent").IsEnabled=!on;EnableSend();
 }
 static void Stop(){
  stopping=true;
  if(child!=null)try{if(!child.HasExited)child.Kill();}catch{}
 }
 static string Cli(){
  foreach(var p in Process.GetProcessesByName("ChatGPT")){
   try{
    string f=IO.Combine(IO.GetDirectoryName(p.MainModule.FileName),"resources","codex.exe");
    if(File.Exists(f)&&f.IndexOf(@"\OpenAI.Codex_",StringComparison.OrdinalIgnoreCase)>=0)return f;
   }catch{}
  }
  const string installed=@"C:\Program Files\WindowsApps\OpenAI.Codex_26.1218.6710.0_x64__2p2nqsd0c76g0\app\resources\codex.exe";
  if(File.Exists(installed))return installed;
  var ps=new ProcessStartInfo(IO.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),"-NoProfile -NonInteractive -Command \"(Get-AppxPackage -Name OpenAI.Codex).InstallLocation\""){UseShellExecute=false,RedirectStandardOutput=true,CreateNoWindow=true};
  using(var task=Process.Start(ps)){
   string dir=task.StandardOutput.ReadToEnd().Trim();task.WaitForExit();
   if(!string.IsNullOrEmpty(dir)&&IO.IsPathRooted(dir)){
    string candidate=IO.Combine(dir,"app","resources","codex.exe");if(File.Exists(candidate))return candidate;
   }
  }
  throw new FileNotFoundException("未找到 Codex，请先打开并登录 ChatGPT 客户端。");
 }
 class Answer{
  public string Id="",Last="",Error="";
  public void Take(string row){
   if(string.IsNullOrWhiteSpace(row)||row[0]!='{')return;
   try{
    var d=json.Deserialize<Dictionary<string,object>>(row);
    string kind=Convert.ToString(d["type"]);
    if(kind=="thread.started"){Guid g;if(Guid.TryParse(Convert.ToString(d["thread_id"]),out g))Id=g.ToString();}
    if(kind=="item.completed"){
     var item=(Dictionary<string,object>)d["item"];
     if((string)item["type"]=="agent_message"&&item.ContainsKey("text"))Last=Convert.ToString(item["text"]);
    }
    if(kind=="error"&&d.ContainsKey("message"))Error=Convert.ToString(d["message"]);
    if(kind=="turn.failed"&&d.ContainsKey("error")){var er=d["error"] as Dictionary<string,object>;if(er!=null)Error=Convert.ToString(er["message"]);}
   }catch(ArgumentException){}catch(KeyNotFoundException){}catch(InvalidCastException){}
  }
 }
 static string Arguments(string id,string img){
  string s="exec --skip-git-repo-check --sandbox read-only -c approval_policy=\\\"never\\\" --json";
  Guid g;
  if(Guid.TryParse(id,out g))s+=" resume "+g.ToString();
  if(img.Length>0)s+=" --image \""+img+"\" --";
  return s+" -";
 }
 static async Task<Answer> Run(string dir,string id,string input,string img){
  var info=new ProcessStartInfo(check?IO.Combine(root,"检查","LocalTest.exe"):Cli(),Arguments(id,img)){WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=new UTF8Encoding(false),StandardErrorEncoding=new UTF8Encoding(false)};
  var ans=new Answer();
  using(var proc=new Process{StartInfo=info}){
   proc.Start();child=proc;
   try{
    Task<string> err=proc.StandardError.ReadToEndAsync();
    var bytes=Encoding.UTF8.GetBytes(input+"\n");
    await proc.StandardInput.BaseStream.WriteAsync(bytes,0,bytes.Length);
    proc.StandardInput.Close();
    string line;while((line=await proc.StandardOutput.ReadLineAsync())!=null)ans.Take(line);
    string message=await err;await Task.Run(()=>proc.WaitForExit());
    if(proc.ExitCode!=0||ans.Last.Length==0){
     ans.Last="";
     if(ans.Error.Length==0){
      string summary=message.Split('\r','\n').FirstOrDefault(t=>t.StartsWith("error:",StringComparison.OrdinalIgnoreCase));
      ans.Error=summary??"Codex 没有返回内容，请检查登录状态或网络后重试。";
     }
    }
   }finally{child=null;}
  }
  return ans;
 }
 static async void Send(){
  if(playing||busy)return;
  string prompt=entry.Text.Trim(),image=attachment;
  if(prompt.Length==0)return;
  if(!Directory.Exists(current.Dir)){Note("工作目录不可用，请重新选择。");return;}
  if(image.Length>0&&!File.Exists(image)){Note("找不到图片，请重新选择。");return;}
  if(current.Title.Length==0)current.Title=Regex.Replace(prompt,@"\s+"," ");
  if(current.Title.Length>50)current.Title=current.Title.Substring(0,50)+"…";
  all.Remove(current);all.Insert(0,current);
  var question=new Line("我",prompt+(image.Length==0?"":"\n[图片] "+IO.GetFileName(image)));
  current.Messages.Add(question);Message(question.Role,question.Text);
  entry.Clear();SetImage("");stopping=false;Busy(true);Refresh();SaveChats();Note("龙娘正在思考…");
  try{
   var ans=await Run(current.Dir,current.Id,prompt,image);
   if(stopping){Note("已停止生成");return;}
   if(ans.Id.Length>0)current.Id=ans.Id;
   if(ans.Last.Length==0)throw new InvalidOperationException(ans.Error);
   var result=new Line("月影白龙  ·  Codex",ans.Last);current.Messages.Add(result);Message(result.Role,result.Text);Note("");
  }catch(Exception e){
   if(!stopping){Note("发送失败  ·  "+e.Message);if(entry.Text.Length==0){entry.Text=prompt;SetImage(image);}}
   else Note("已停止生成");
  }finally{Busy(false);SaveChats();Refresh();if(win.IsVisible)entry.Focus();}
 }
}

