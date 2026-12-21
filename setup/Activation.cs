using System;
using System.IO;
using System.Threading;
using System.Diagnostics;
using Microsoft.Win32;
partial class Setup{
 const string RunPath=@"Software\Microsoft\Windows\CurrentVersion\Run",RunName="SilverBellWindow";
 static string watch{get{return Path.Combine(local,@"SilverBell\1.5.4\SilverBellWindow.exe");}}
 static string command{get{return "\""+watch+"\" \""+home+"\"";}}
 static bool WatchEnabled(){
  using(var key=Registry.CurrentUser.OpenSubKey(RunPath))return key!=null&&String.Equals(key.GetValue(RunName) as string,command,StringComparison.OrdinalIgnoreCase);
 }
 static void StopWatcher(){
  EventWaitHandle q;
  if(EventWaitHandle.TryOpenExisting(@"Local\SilverBell-v1-end-watch",out q)){
   using(q)q.Set();
   for(int i=0;i<40;i++){
    if(!EventWaitHandle.TryOpenExisting(@"Local\SilverBell-v1-end-watch",out q))return;
    q.Dispose();Thread.Sleep(60);
   }
   throw new Exception("旧监听器没有退出，请稍后重试。");
  }
 }
 static void Disable(){
  if(WatchEnabled())using(var key=Registry.CurrentUser.OpenSubKey(RunPath,true))key.DeleteValue(RunName,false);
  StopWatcher();
 }
 static void Enable(){
  Install();CheckFiles(cache,false);
  if(command.Length>=260)throw new Exception("本机路径超过登录启动项长度限制。");
  using(var current=Registry.CurrentUser.OpenSubKey(RunPath)){
   string prior=current==null?null:current.GetValue(RunName) as string;
   if(prior!=null&&prior!=command&&!prior.StartsWith("\""+Path.Combine(local,"SilverBell")+"\\",StringComparison.OrdinalIgnoreCase))throw new Exception("存在同名的其他启动项，未停止监听器。");
  }
  bool upgrading=false;
  using(var current=Registry.CurrentUser.OpenSubKey(RunPath)){
   var old=current==null?null:current.GetValue(RunName) as string;
   upgrading=old!=null&&old!=command&&old.EndsWith("\" \""+home+"\"",StringComparison.OrdinalIgnoreCase);
  }
  StopWatcher();
  if(upgrading){
   EventWaitHandle stop;
   if(EventWaitHandle.TryOpenExisting(@"Local\SilverBell-v1-stop",out stop)){
    using(stop)stop.Set();
    for(int i=0;i<50;i++){
     if(!EventWaitHandle.TryOpenExisting(@"Local\SilverBell-v1-stop",out stop))break;
     stop.Dispose();Thread.Sleep(60);
    }
   }
  }
  Directory.CreateDirectory(Path.GetDirectoryName(watch));
  File.Copy(Path.Combine(cache,@"bin\SilverBellWindow.exe"),watch,true);
  using(var key=Registry.CurrentUser.CreateSubKey(RunPath)){
   string old=key.GetValue(RunName) as string;
   if(old!=null&&old!=command&&!old.StartsWith("\""+Path.Combine(local,"SilverBell")+"\\",StringComparison.OrdinalIgnoreCase))throw new Exception("检测到同名的其他启动项，未覆盖。");
   key.SetValue(RunName,command,RegistryValueKind.String);
  }
  using(var p=Process.Start(new ProcessStartInfo(watch,"\""+home+"\""){UseShellExecute=false,CreateNoWindow=true})){
   if(p.WaitForExit(650)||!WatchEnabled())throw new Exception("未能启动窗口监听器。");
  }
 }
 static void ShowPet(){
  CheckFiles(cache,false);
  using(var p=Process.Start(new ProcessStartInfo(exe,"--show"){UseShellExecute=false,CreateNoWindow=true})){}
 }
}

