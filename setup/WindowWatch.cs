using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using Microsoft.Win32;
partial class Dragon {
 static bool Exists(string name){
  EventWaitHandle h;
  if(!EventWaitHandle.TryOpenExisting(Label+name,out h))return false;
  h.Dispose();return true;
 }
 static void Main(string[] args){
  if(args.Length!=1)return;
  string home=Path.GetFullPath(args[0]);
  Environment.SetEnvironmentVariable("CODEX_HOME",home);
  string pet=Path.Combine(home,@"plugins\cache\silverbell-local\silverbell\1.5.4\bin\DragonDock.exe");
  bool first;
  using(var mutex=new Mutex(true,Label+"window-watch",out first)){
   if(!first)return;
   using(var quit=new EventWaitHandle(false,EventResetMode.AutoReset,Label+"end-watch")){
    var state=new WindowState();var clock=Stopwatch.StartNew();
    int failures=0;long missing=-1;
    do{
     try{
      long now=clock.ElapsedMilliseconds;
      if(!File.Exists(pet)){
       if(missing<0)missing=now;
       if(now-missing>90000){
        using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",true)){
         string value=key==null?null:key.GetValue("SilverBellWindow") as string;
         if(value!=null&&value.Equals("\""+System.Reflection.Assembly.GetExecutingAssembly().Location+"\" \""+home+"\"",StringComparison.OrdinalIgnoreCase))key.DeleteValue("SilverBellWindow",false);
        }
        return;
       }
       continue;
      }
      missing=-1;
      bool running=Exists("stop");
      if(running){failures=0;continue;}
      string desktop=Desktop();
      if(state.ShouldLaunch(desktop,false,Paused(desktop),desktop!=""&&PluginEnabled(),now)){
       using(var child=Process.Start(new ProcessStartInfo(pet,"--session"){WorkingDirectory=Path.GetDirectoryName(pet),UseShellExecute=false,CreateNoWindow=true})){}
       failures++;
      }
     }catch(IOException){failures++;}catch(UnauthorizedAccessException){failures++;}catch(System.ComponentModel.Win32Exception){failures++;}
    }while(!quit.WaitOne(failures>=4?30000:700));
   }
  }
 }
}
