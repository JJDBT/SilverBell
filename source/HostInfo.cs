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
 enum PluginState { Unknown, Missing, Off, On }
 static bool PluginEnabled(){return ReadPluginState()==PluginState.On;}
 static PluginState ReadPluginState(){
  bool section=false;
  try{
   using(var stream=new FileStream(Config,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
   using(var input=new StreamReader(stream)){
    string line;
    while((line=input.ReadLine())!=null){
     string s=line.Split('#')[0].Replace(" ","").Replace("\t","").Replace("\"","").Replace("'","");
     if(s.StartsWith("["))section=s=="[plugins.silverbell@silverbell-local]";
     if(section&&s.StartsWith("enabled=")){
      if(s=="enabled=true")return PluginState.On;
      if(s=="enabled=false")return PluginState.Off;
      return PluginState.Unknown;
     }
    }
   }
   return PluginState.Missing;
  }catch(FileNotFoundException){return PluginState.Missing;}
  catch(DirectoryNotFoundException){return PluginState.Missing;}
  catch(IOException){return PluginState.Unknown;}
  catch(UnauthorizedAccessException){return PluginState.Unknown;}
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,uint cmd);
 static string Identity(Process p){return p.Id+"-"+p.StartTime.ToUniversalTime().Ticks;}
 static bool SameProcess(string identity){
#if SILVER_HOST_TEST
  if(identity=="lab")return File.Exists(Path.Combine(Environment.GetEnvironmentVariable("CODEX_HOME"),"alive"));
#endif
  int pid;
  if(String.IsNullOrEmpty(identity)||!Int32.TryParse(identity.Split('-')[0],out pid))return false;
  try{using(var p=Process.GetProcessById(pid))return !p.HasExited&&Identity(p)==identity;}
  catch(ArgumentException){return false;}catch(InvalidOperationException){return false;}
  catch(System.ComponentModel.Win32Exception){return true;} // allow the longer, bounded window grace
 }
 // An activation can be cancelled before the first window. Do not leave an
 // invisible helper waiting for the full startup deadline after the app died.
 static bool StartingDesktop(){
#if SILVER_HOST_TEST
  if(!File.Exists(Path.Combine(Environment.GetEnvironmentVariable("CODEX_HOME"),"real-window")))
   return SameProcess("lab")||Desktop()!="";
#endif
  foreach(string name in new[]{"ChatGPT","Codex"}){
   var processes=Process.GetProcessesByName(name);
   try{
    foreach(var p in processes)try{
     if(p.SessionId==localSession&&p.MainModule.FileName.IndexOf(@"\OpenAI.Codex_",StringComparison.OrdinalIgnoreCase)>=0)
      return true;
    }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
   }finally{foreach(var p in processes)p.Dispose();}
  }
  return false;
 }
 static string Desktop(){IntPtr ignored;return Desktop(out ignored);}
 static string Desktop(out IntPtr window){
  window=IntPtr.Zero;
#if SILVER_HOST_TEST
  if(!File.Exists(Path.Combine(Environment.GetEnvironmentVariable("CODEX_HOME"),"real-window")))
   return File.Exists(Path.Combine(Environment.GetEnvironmentVariable("CODEX_HOME"),"window"))?"lab":"";
#endif
  // Enumerate top-level windows. MainWindowHandle can be zero or a transient
  // owned popup while another desktop window in the same process is alive.
  string found="";IntPtr selected=IntPtr.Zero;
  var cls=new System.Text.StringBuilder(64);
  EnumWindows(delegate(IntPtr h,IntPtr unused){
   if(!IsWindowVisible(h)||GetWindow(h,4)!=IntPtr.Zero)return true;
   RECT r;
   if(!IsIconic(h)&&(!GetWindowRect(h,out r)||r.r-r.l<=340||r.b-r.t<=240))return true;
   if(GetClassName(h,cls,cls.Capacity)==0||cls.ToString()!="Chrome_WidgetWin_1")return true;
   int pid;GetWindowThreadProcessId(h,out pid);
   try{
    using(var p=Process.GetProcessById(pid)){
     if(p.SessionId!=localSession)return true;
     string name=p.ProcessName;
     if(!name.Equals("ChatGPT",StringComparison.OrdinalIgnoreCase)&&!name.Equals("Codex",StringComparison.OrdinalIgnoreCase))return true;
     if(p.MainModule.FileName.IndexOf(@"\OpenAI.Codex_",StringComparison.OrdinalIgnoreCase)<0)return true;
     if(selected==IntPtr.Zero||!IsIconic(h)){found=Identity(p);selected=h;}
     return IsIconic(h);
    }
   }catch(ArgumentException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
   return true;
  },IntPtr.Zero);
  window=selected;return found;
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
