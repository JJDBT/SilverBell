using System;
using System.IO;
using System.Threading;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Map=System.Collections.Generic.Dictionary<string,object>;

partial class Dragon {
 // This is the plugin's local stdio endpoint. It never runs at Windows login.
 static class LocalBridge {
  static readonly JavaScriptSerializer json=new JavaScriptSerializer();
  static bool Running(){
   EventWaitHandle e;
   if(!EventWaitHandle.TryOpenExisting(Label+"stop",out e))return false;
   e.Dispose();return true;
  }
  // Stdio servers can receive a minimal environment. Resolve only the standard
  // installed tree of this plugin, never a working directory supplied by a tool.
  internal static void SetHome(){
   var d=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
   if(d.Name!="bin"||d.Parent==null)return;
   d=d.Parent.Parent;
   foreach(string part in new[]{"silverbell","silverbell-local","cache","plugins"}){
    if(d==null||!part.Equals(d.Name,StringComparison.OrdinalIgnoreCase))return;
    d=d.Parent;
   }
   if(d!=null)Environment.SetEnvironmentVariable("CODEX_HOME",d.FullName);
  }
  internal static bool OpenTogether(){
   if(!PluginEnabled()){
    MessageBox.Show("请先安装并启用银铃插件。","银铃");return false;
   }
   if(Desktop()==""){
#if SILVER_HOST_TEST
    File.WriteAllText(Path.Combine(Environment.GetEnvironmentVariable("CODEX_HOME"),"requested"),"");
#else
    try{
     string explorer=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");
     using(var launcher=Process.Start(new ProcessStartInfo(explorer,@"shell:AppsFolder\OpenAI.Codex_2p2nqsd0c76g0!App"){UseShellExecute=false})){}
    }catch(System.ComponentModel.Win32Exception){MessageBox.Show("未能打开 Codex。请检查桌面版安装。","银铃");return false;}
#endif
    var delay=Stopwatch.StartNew();
    while(Desktop()==""){
     if(delay.ElapsedMilliseconds>=30000){
      MessageBox.Show("没有找到 Codex 窗口，银铃将退出。","银铃");return false;
     }
     Thread.Sleep(250);
    }
   }
   return true;
  }
  static EventWaitHandle ended;
  internal static void Detached(){
   EventWaitHandle e;
   if(EventWaitHandle.TryOpenExisting(Label+"host-ended",out e))using(e)e.Set();
  }
  static void Attach(){
   if(!PluginEnabled())return;
   // Never stall MCP ping/list while the host is still opening its first window.
   var elapsed=Stopwatch.StartNew();
   ThreadPool.QueueUserWorkItem(_=>{
    try{WaitForWindow(elapsed);}
    catch(UnauthorizedAccessException){}
    catch(IOException){}
    catch(System.ComponentModel.Win32Exception){}
   });
  }
  static void WaitForWindow(Stopwatch elapsed){
   int budget=30000;
#if SILVER_HOST_TEST
   if(File.Exists(Path.Combine(Environment.GetEnvironmentVariable("CODEX_HOME"),"short-timeout")))budget=1200;
#endif
   using(var gate=new Mutex(false,Label+"launch")){
    while(elapsed.ElapsedMilliseconds<budget){
     string host=Desktop();
     if(host!=""){
      if(Paused(host)||!PluginEnabled()){Environment.Exit(0);return;}
      if(ended==null){
       ended=new EventWaitHandle(false,EventResetMode.ManualReset,Label+"host-ended");
       ThreadPool.RegisterWaitForSingleObject(ended,(state,timeout)=>Environment.Exit(0),null,Timeout.Infinite,true);
      }
      // Serialize creation until the UI has published its control events.
      bool owned=false;
      try{
       try{owned=gate.WaitOne(0);}catch(AbandonedMutexException){owned=true;}
       if(Running())return;
       if(owned&&Desktop()==host){
        using(var child=StartSession()){
         while(elapsed.ElapsedMilliseconds<budget&&!child.WaitForExit(70)){
          if(Running())return;
         }
        }
        if(Running()||Desktop()==host)return;
       }
      }finally{if(owned)gate.ReleaseMutex();}
     }
     Thread.Sleep(elapsed.ElapsedMilliseconds<3000?200:500);
    }
   }
   if(!Running())Environment.Exit(0);
  }
  static Process StartSession(){
   var file=System.Reflection.Assembly.GetExecutingAssembly().Location;
   var start=new ProcessStartInfo(file,"--session"){
    UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(file),CreateNoWindow=true,
    RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
   // Give the UI its own streams so it cannot keep the MCP transport open.
   var p=Process.Start(start);
   p.StandardInput.Close();p.StandardOutput.Close();p.StandardError.Close();
   return p;
  }
  static object Error(object id,int code,string message){
   return new {jsonrpc="2.0",id=id,error=new {code=code,message=message}};
  }
  static object Reply(Map msg,ref bool ready,ref bool attached){
   object id,method,parameters;
   if(!msg.TryGetValue("method",out method))return null;
   var op=method as string;
   var args=msg.TryGetValue("params",out parameters)?parameters as Map:null;
   if(!msg.TryGetValue("id",out id)){
    if(ready&&!attached&&op=="notifications/initialized"){attached=true;Attach();}
    return null;
   }
   object result;
   if(op=="initialize"){
    object v;string version=args!=null&&args.TryGetValue("protocolVersion",out v)?v as string:null;
    if(version!="2024-11-05"&&version!="2025-03-26"&&version!="2025-06-18")version="2025-11-25";
    ready=true;
    result=new {protocolVersion=version,capabilities=new {tools=new{}},serverInfo=new {name="silverbell",version=System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3)}};
   }else if(op=="ping")result=new{};
   else if(op=="tools/list"&&ready){
    result=new {tools=new[]{new {name="silverbell_status",description="Check whether the local SilverBell pet and Codex window are running. Does not read conversations.",inputSchema=new {type="object",properties=new{},additionalProperties=false}}}};
   }else if(op=="tools/call"&&ready){
    object tool;
    if(args==null||!args.TryGetValue("name",out tool)||(tool as string)!="silverbell_status")return Error(id,-32602,"Unknown tool");
    result=new {content=new[]{new {type="text",text=json.Serialize(new {window=Desktop()!="",pet=Running()})}}};
   }else if(op=="resources/list")result=new {resources=new object[0]};
   else if(op=="resources/templates/list")result=new {resourceTemplates=new object[0]};
   else return Error(id,-32601,"Method not found");
   return new {jsonrpc="2.0",id=id,result=result};
  }
  internal static void Run(){
   bool ready=false,attached=false;
   try{
    using(var input=new StreamReader(Console.OpenStandardInput(),Encoding.UTF8))
    using(var output=new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)){AutoFlush=true}){
     string line;
     while((line=input.ReadLine())!=null){
      object reply;
      try{
       var msg=json.Deserialize<Map>(line);
       reply=msg==null?Error(null,-32600,"Invalid request"):Reply(msg,ref ready,ref attached);
      }catch(ArgumentException){reply=Error(null,-32700,"Parse error");}
      catch(InvalidOperationException){reply=Error(null,-32600,"Invalid request");}
      catch(System.ComponentModel.Win32Exception){reply=null;}
      if(reply!=null)output.WriteLine(json.Serialize(reply));
     }
    }
   }catch(IOException){}
  }
 }
}
