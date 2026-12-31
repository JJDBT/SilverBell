using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Linq;
using System.Web.Script.Serialization;
using System.Security.Cryptography;
using Map = System.Collections.Generic.Dictionary<string,object>;

sealed partial class Setup:Form {
 const string id="silverbell@silverbell-local",prefix="plugins/silverbell/";

 static readonly Assembly asm=Assembly.GetExecutingAssembly();
 static readonly string[] files=asm.GetManifestResourceNames().Where(s=>s.StartsWith("pkg/")).Select(s=>s.Substring(4)).ToArray();
 static string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
 static readonly JavaScriptSerializer json=new JavaScriptSerializer(){MaxJsonLength=8000000};
 static string home,cache;
#if !SETUP_TEST
 static string cli;
#endif
 static string exe{get{return Path.Combine(cache,"bin","DragonDock.exe");}}
 static Stream Resource(string name){return asm.GetManifestResourceStream("pkg/"+name);}
 static void Init(bool requireCli=true){
#if !SETUP_TEST
  home=Environment.GetEnvironmentVariable("CODEX_HOME");
  if(string.IsNullOrEmpty(home))home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
  cache=Path.Combine(home,@"plugins\cache\silverbell-local\silverbell",ReleaseInfo.Version);
  var bin=Path.Combine(local,@"OpenAI\Codex\bin");
  if(Directory.Exists(bin))cli=Directory.GetFiles(bin,"codex.exe",SearchOption.AllDirectories).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
  if(requireCli&&cli==null&&!Directory.Exists(cache))throw new Exception("未找到 Codex 桌面端附带的命令行工具，请先安装或更新 Codex。");
#endif
 }
#if !SETUP_TEST
 static Process Start(string args){
  var p=new Process{StartInfo=new ProcessStartInfo(cli,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(cli),CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8}};
  p.Start();p.BeginErrorReadLine();return p;
 }
#endif
 static string Command(string args){
#if SETUP_TEST
  return Simulate(args);
#else
  using(var p=Start(args)){
   p.StandardInput.Close();var output=p.StandardOutput.ReadToEndAsync();
   // Copying a full animation set can take longer on slow disks.
   int timeout=args.StartsWith("plugin add ",StringComparison.Ordinal)?120000:30000;
   if(!p.WaitForExit(timeout)){p.Kill();throw new Exception("Codex 响应超时，请稍后重试。");}
   if(p.ExitCode!=0)throw new Exception("Codex 未完成插件操作，请在插件目录检查银铃。");
   return output.Result;
  }
#endif
 }
 static void CheckFiles(string root,bool package){
  var paths=files.Where(f=>f.StartsWith(prefix)).ToArray();
  if(paths.Length==0||Directory.GetFiles(root,"*",SearchOption.AllDirectories).Length!=paths.Length)throw new Exception("插件目录有缺失或额外的文件，已停止授权。");
  foreach(var f in paths){
   using(var a=Resource(f))using(var b=File.OpenRead(Path.Combine(root,f.Substring(prefix.Length))))using(var sha=SHA256.Create())
    if(!sha.ComputeHash(a).SequenceEqual(sha.ComputeHash(b)))throw new Exception("本机银铃和安装包版本不一致，未修改授权。");
  }
 }
 static string ManifestText(Stream stream){
  if(stream.Length>65536)throw new InvalidDataException("插件市场清单过大。");
  using(var buffer=new MemoryStream()){
   stream.CopyTo(buffer);
   try{
    return new UTF8Encoding(false,true).GetString(buffer.ToArray()).Replace("\r\n","\n");
   }catch(DecoderFallbackException){
    throw new Exception("本地插件源与向导版本不一致，未执行安装。");
   }
  }
 }
 static void InstallFrom(string root){
  foreach(string file in files){
   string dest=Path.GetFullPath(Path.Combine(root,file));
   if(!dest.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new Exception("安装目录异常。");
   Directory.CreateDirectory(Path.GetDirectoryName(dest));
   using(var src=Resource(file))using(var dst=new FileStream(dest,FileMode.CreateNew))src.CopyTo(dst);
  }
  CheckFiles(Path.Combine(root,prefix),true);
 }
 // Only quarantine a new cache made entirely of verified package files.
 // A failed CLI can leave a partial or even a complete copy before it exits.
 static bool PackageSubset(string dir){
  if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)return false;
  foreach(string path in Directory.EnumerateFileSystemEntries(dir)){
   var attrs=File.GetAttributes(path);
   if((attrs&FileAttributes.ReparsePoint)!=0)return false;
   string name=prefix+path.Substring(cache.Length+1).Replace('\\','/');
   if((attrs&FileAttributes.Directory)!=0){
    if(!files.Any(f=>f.StartsWith(name+"/",StringComparison.Ordinal))||!PackageSubset(path))return false;
   }else{
    if(!files.Contains(name))return false;
    using(var a=Resource(name))using(var b=File.OpenRead(path))using(var sha=SHA256.Create())
     if(!sha.ComputeHash(a).SequenceEqual(sha.ComputeHash(b)))return false;
   }
  }
  return true;
 }
 static void AddPlugin(){
  if(Directory.Exists(cache))throw new IOException("安装期间插件缓存已变化，请重新检查。");
  try{
   Command("plugin add "+id+" --json");CheckFiles(cache,false);
  }catch(Exception error){
   if(Directory.Exists(cache)){
    if(!PackageSubset(cache))throw new IOException("安装未完成，缓存含无法确认的内容，已原样保留。请先在 Codex 中检查插件。",error);
    Directory.Move(cache,Path.Combine(home,".silverbell-recovery-"+Guid.NewGuid().ToString("N")));
   }
   throw;
  }
 }
 // Only upgrade sources previously created by this wizard. Keep the old
 // plugin directory for recovery and never rewrite a developer checkout.
 static void InstallExisting(string existing){
  var folder=Path.Combine(existing,"plugins","silverbell");
  var metadata=json.Deserialize<Map>(File.ReadAllText(Path.Combine(folder,".codex-plugin","plugin.json")));
  Version previous;
  if((string)metadata["name"]!="silverbell"||!Version.TryParse((string)metadata["version"],out previous))
   throw new Exception("本地插件源标识异常。");
  if(previous>=new Version(ReleaseInfo.Version)){
   CheckFiles(folder,true);AddPlugin();return;
  }
  var parent=Path.Combine(local,"SilverBell");
  // Codex returns the resolved absolute path for marketplaces created inside
  // its MSIX container, even when installed from the regular LocalAppData path.
  var redirected=Path.Combine(local,@"Packages\OpenAI.Codex_2p2nqsd0c76g0\LocalCache\Local\SilverBell");
  if(String.Equals(Path.GetDirectoryName(existing),redirected,StringComparison.OrdinalIgnoreCase)){
   for(var d=new DirectoryInfo(redirected); d!=null&&!String.Equals(local,d.FullName,StringComparison.OrdinalIgnoreCase); d=d.Parent)
    if((d.Attributes&FileAttributes.ReparsePoint)!=0)throw new Exception("插件源目录包含链接，已停止更新。");
   parent=redirected;
  }
  if(!String.Equals(Path.GetDirectoryName(existing),parent,StringComparison.OrdinalIgnoreCase)||
     !System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(existing),@"^marketplace-\d+\.\d+\.\d+(-[0-9a-f]{32})?$"))
   throw new Exception("请先更新自定义银铃插件源。向导只会更新自己创建的目录。");
  foreach(var path in new[]{parent,existing,Path.Combine(existing,"plugins"),folder})
   if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new Exception("插件源目录包含链接，已停止更新。");
  string staged=Path.Combine(parent,"stage-"+Guid.NewGuid().ToString("N"));
  InstallFrom(staged);
  var next=Path.Combine(staged,"plugins","silverbell");
  var backup=Path.Combine(staged,"previous");
  Directory.Move(folder,backup);
  try{
   Directory.Move(next,folder);
   CheckFiles(folder,true);AddPlugin();
  }catch{
   if(Directory.Exists(folder)&&!Directory.Exists(next))Directory.Move(folder,next);
   Directory.Move(backup,folder);throw;
  }
 }
 static void Install(){
  if(Directory.Exists(cache)){CheckFiles(cache,false);return;}
  var sources=json.Deserialize<Map>(Command("plugin marketplace list --json"));
  foreach(Map source in (System.Collections.IEnumerable)sources["marketplaces"]){
   if((string)source["name"]!="silverbell-local")continue;
   string existing=Path.GetFullPath((string)source["root"]);

   const string manifest=".agents/plugins/marketplace.json";
   string packaged,installed;
   using(var src=Resource(manifest))packaged=ManifestText(src);
   using(var dst=File.OpenRead(Path.Combine(existing,manifest)))installed=ManifestText(dst);
   if(!string.Equals(packaged,installed,StringComparison.Ordinal))throw new Exception("本地插件源与向导版本不一致，未执行安装。");
   InstallExisting(existing);return;
  }
  var root=Path.Combine(local,"SilverBell","marketplace-"+ReleaseInfo.Version);
  if(Directory.Exists(root))root+="-"+Guid.NewGuid().ToString("N");
  InstallFrom(root);
  Command("plugin marketplace add \""+root+"\"");
  AddPlugin();
 }
}
