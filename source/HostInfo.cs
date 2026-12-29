using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;
partial class Dragon {
 static readonly int localSession=System.Diagnostics.Process.GetCurrentProcess().SessionId;
#if SILVER_HOST_TEST
 static readonly string Label=@"Local\SilverBell-Lab-"+Path.GetFileName(Path.GetDirectoryName(Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory).TrimEnd(Path.DirectorySeparatorChar)))+"-";
 static readonly string dataFolder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-profile");
#else
 const string Label=@"Local\SilverBell-v1-";
#if SILVER_TEST
 static readonly string dataFolder=Path.GetFullPath("test-only/profile");
#else
 static readonly string dataFolder=ProfileFolder();
 static string ProfileFolder(){
  string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
  var direct=Path.Combine(local,"DragonDock");
  var packaged=Path.Combine(local,@"Packages\OpenAI.Codex_2p2nqsd0c76g0\LocalCache\Local\DragonDock");
  if(!File.Exists(Path.Combine(direct,"companionship.json"))&&File.Exists(Path.Combine(packaged,"companionship.json")))
   return packaged;
  return direct;
 }
#endif
#endif
 static string PauseFile{get{return Path.Combine(dataFolder,"session-pause.txt");}}
 static string Config{
  get{
#if SILVER_TEST
   string root=Path.Combine(dataFolder,"codex");
#else
   string root=Environment.GetEnvironmentVariable("CODEX_HOME");
#endif
   if(String.IsNullOrEmpty(root))root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
   return Path.Combine(root,"config.toml");
  }
 }
 static bool PluginEnabled(){
  bool section=false;
  try{
   foreach(var line in File.ReadLines(Config)){
    string s=line.Split('#')[0].Replace(" ","").Replace("\t","").Replace("\"","").Replace("'","");
    if(s.StartsWith("["))section=s=="[plugins.silverbell@silverbell-local]";
    if(section&&s.StartsWith("enabled="))return s=="enabled=true";
   }
  }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
  return false;
 }
 static string Desktop(){
#if SILVER_HOST_TEST
  if(!File.Exists(Path.Combine(Environment.GetEnvironmentVariable("CODEX_HOME"),"real-window")))
   return File.Exists(Path.Combine(Environment.GetEnvironmentVariable("CODEX_HOME"),"window"))?"lab":"";
#endif
  foreach(var name in new[]{"ChatGPT","Codex"}){
   var processes=Process.GetProcessesByName(name);
   try{
    foreach(var p in processes)try{
     if(p.SessionId!=localSession||p.MainWindowHandle==IntPtr.Zero||!IsWindowVisible(p.MainWindowHandle))continue;
     string path=p.MainModule.FileName;
     if(name=="ChatGPT"&&path.IndexOf("OpenAI.Codex",StringComparison.OrdinalIgnoreCase)<0)continue;
     if(name=="Codex"&&path.IndexOf("OpenAI.Codex",StringComparison.OrdinalIgnoreCase)<0)continue;
     return p.Id+"-"+p.StartTime.ToUniversalTime().Ticks;
    }catch(Exception){}
   }finally{foreach(var p in processes)p.Dispose();}
  }
  return "";
 }
 static void Pause(bool pause){
  try{Directory.CreateDirectory(dataFolder);File.WriteAllText(PauseFile,pause?Desktop():"");}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
 static bool Paused(string id){
  try{return id!=""&&File.Exists(PauseFile)&&File.ReadAllText(PauseFile)==id;}
  catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
 }
}
