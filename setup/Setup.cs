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
 static string cli,home,cache;
 static string exe{get{return Path.Combine(cache,"bin","DragonDock.exe");}}
 static Stream Resource(string name){return asm.GetManifestResourceStream("pkg/"+name);}
 static void Init(){
  home=Environment.GetEnvironmentVariable("CODEX_HOME");
  if(string.IsNullOrEmpty(home))home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
  cache=Path.Combine(home,@"plugins\cache\silverbell-local\silverbell\1.5.4");
  var bin=Path.Combine(local,@"OpenAI\Codex\bin");
  if(Directory.Exists(bin))cli=Directory.GetFiles(bin,"codex.exe",SearchOption.AllDirectories).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
  if(cli==null&&!Directory.Exists(cache))throw new Exception("未找到 Codex 桌面端附带的命令行工具，请先安装或更新 Codex。");
 }
 static Process Start(string args){
  var p=new Process{StartInfo=new ProcessStartInfo(cli,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(cli),CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8}};
  p.Start();p.BeginErrorReadLine();return p;
 }
 static string Command(string args){
  using(var p=Start(args)){
   p.StandardInput.Close();var output=p.StandardOutput.ReadToEndAsync();
   if(!p.WaitForExit(30000)){p.Kill();throw new Exception("Codex 响应超时，请稍后重试。");}
   if(p.ExitCode!=0)throw new Exception("Codex 未完成插件操作，请在插件目录检查银铃。");
   return output.Result;
  }
 }
 static void CheckFiles(string root,bool package){
  var paths=files.Where(f=>f.StartsWith(prefix)).ToArray();
  if(paths.Length!=5||Directory.GetFiles(root,"*",SearchOption.AllDirectories).Length!=5)throw new Exception("插件目录有缺失或额外的文件，已停止授权。");
  foreach(var f in paths){
   using(var a=Resource(f))using(var b=File.OpenRead(Path.Combine(root,f.Substring(prefix.Length))))using(var sha=SHA256.Create())
    if(!sha.ComputeHash(a).SequenceEqual(sha.ComputeHash(b)))throw new Exception("本机银铃和安装包版本不一致，未修改授权。");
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
 // Only upgrade sources previously created by this wizard. Keep the old
 // plugin directory for recovery and never rewrite a developer checkout.
 static void InstallExisting(string existing){
  var folder=Path.Combine(existing,"plugins","silverbell");
  var metadata=json.Deserialize<Map>(File.ReadAllText(Path.Combine(folder,".codex-plugin","plugin.json")));
  Version previous;
  if((string)metadata["name"]!="silverbell"||!Version.TryParse((string)metadata["version"],out previous))
   throw new Exception("本地插件源标识异常。");
  if(previous>=new Version("1.5.4")){
   CheckFiles(folder,true);Command("plugin add "+id+" --json");CheckFiles(cache,false);return;
  }
  var parent=Path.Combine(local,"SilverBell");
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
   CheckFiles(folder,true);Command("plugin add "+id+" --json");CheckFiles(cache,false);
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
   using(var src=Resource(manifest))using(var dst=File.OpenRead(Path.Combine(existing,manifest)))using(var sha=SHA256.Create())
    if(!sha.ComputeHash(src).SequenceEqual(sha.ComputeHash(dst)))throw new Exception("本地插件源与向导版本不一致，未执行安装。");
   InstallExisting(existing);return;
  }
  var root=Path.Combine(local,"SilverBell","marketplace-1.5.4");
  if(Directory.Exists(root))root+="-"+Guid.NewGuid().ToString("N");
  InstallFrom(root);
  Command("plugin marketplace add \""+root+"\"");
  Command("plugin add "+id+" --json");CheckFiles(cache,false);
 }
}
