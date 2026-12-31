using System;
using System.IO;
using System.Windows.Forms;
sealed class TestRunKey:IDisposable {
 internal static readonly TestRunKey CurrentUser=new TestRunKey();
 internal static object value;
 internal TestRunKey OpenSubKey(string path,bool write=false){return this;}

 internal object GetValue(string name){return value;}
 internal Microsoft.Win32.RegistryValueKind GetValueKind(string name){
  return value is string?Microsoft.Win32.RegistryValueKind.String:Microsoft.Win32.RegistryValueKind.DWord;
 }
 internal void DeleteValue(string name,bool missing){value=null;}

 public void Dispose(){}
}
sealed class TestSignal:IDisposable {
 internal static bool TryOpenExisting(string name,out TestSignal handle){handle=null;return false;}
 internal void Set(){throw new Exception("unexpected signal");}
 public void Dispose(){}
}
sealed class TestWatcher:IDisposable {
 internal static TestWatcher Start(System.Diagnostics.ProcessStartInfo info){throw new Exception("Unexpected installer launch");}
 public void Dispose(){}
}
partial class Setup {
 static string market;
 enum Failure { None, Before, Partial, After, Foreign }
 static Failure reject;
 static string Simulate(string args){
  if(args=="plugin marketplace list --json"&&market==null)return "{\"marketplaces\":[]}";
  if(args=="plugin marketplace list --json")
   return json.Serialize(new {marketplaces=new[]{new {name="silverbell-local",root=market}}});
  if(args.StartsWith("plugin marketplace add \"")&&market==null){
   market=args.Substring("plugin marketplace add ".Length).Trim('"');
   return "{}";
  }
  if(args!="plugin add "+id+" --json")throw new Exception("unexpected CLI request");
  if(reject==Failure.Before)throw new IOException("mock CLI rejected");
  string folder=Path.Combine(market,"plugins","silverbell");
  foreach(string path in Directory.GetFiles(folder,"*",SearchOption.AllDirectories)){
   var copy=Path.Combine(cache,path.Substring(folder.Length+1));
   Directory.CreateDirectory(Path.GetDirectoryName(copy));File.Copy(path,copy);
   if(reject==Failure.Partial)throw new IOException("mock CLI interrupted");
  }
  if(reject==Failure.After)throw new IOException("mock CLI failed after copy");
  if(reject==Failure.Foreign)File.WriteAllText(Path.Combine(cache,"unexpected"),"keep");
  return "{}";
 }
 static void Isolate(){
  local=home=Path.Combine(Path.GetTempPath(),"SilverBell isolated "+Guid.NewGuid().ToString("N"));
  cache=Path.Combine(home,"cache",ReleaseInfo.Version);
  market=null;reject=Failure.None;
 }
 static void SeedSidecar(){
  var sidecar=Path.Combine(local,@"SilverBell\animations\v1");
  Directory.CreateDirectory(sidecar);
  File.WriteAllText(Path.Combine(sidecar,"manifest.json"),"keep");
 }
 static void CheckSidecar(){
  if(File.ReadAllText(Path.Combine(local,@"SilverBell\animations\v1\manifest.json"))!="keep")
   throw new Exception("private sidecar modified");
 }
 static void Upgrade(Failure failure,bool custom,bool packaged=false){
  Isolate();SeedSidecar();
  string parent=packaged?Path.Combine(local,@"Packages\OpenAI.Codex_2p2nqsd0c76g0\LocalCache\Local\SilverBell"):Path.Combine(local,custom?"checkout":"SilverBell");
  market=Path.Combine(parent,"marketplace-1.5.4");
  InstallFrom(market);
  var manifest=Path.Combine(market,"plugins","silverbell",".codex-plugin","plugin.json");
  var old=File.ReadAllText(manifest).Replace(ReleaseInfo.Version,"1.5.4");
  File.WriteAllText(manifest,old);
  if(custom){
   try{Install();}catch(Exception){
    if(File.ReadAllText(manifest)==old&&!Directory.Exists(cache))return;
   }
   throw new Exception("changed custom marketplace");
  }
  var profile=Path.Combine(home,"position.txt");
  File.WriteAllText(profile,"100,200,1");
  reject=failure;
  try{Install();throw new Exception("Expected failed upgrade");}catch(IOException){}
  if(File.ReadAllText(manifest)!=old)throw new Exception("rollback failed");
  if(Directory.Exists(cache))throw new Exception(failure+" failure left a new version cache after source rollback");
  reject=Failure.None;Install();Install();CheckFiles(cache,false);
  CheckFiles(Path.Combine(market,prefix),true);
  if(File.ReadAllText(profile)!="100,200,1")throw new Exception("profile changed");
  var backups=Directory.GetFiles(parent,"plugin.json",SearchOption.AllDirectories);
  if(!Array.Exists(backups,p=>File.ReadAllText(p)==old))throw new Exception("old source not retained");
 }
 static string PackagedManifest(){
  using(var src=Resource(".agents/plugins/marketplace.json"))
  using(var reader=new StreamReader(src,new System.Text.UTF8Encoding(false,true),false))
   return reader.ReadToEnd();
 }
 static void UpgradeManifestLineEndings(){
  var utf8=new System.Text.UTF8Encoding(false,true);
  string packaged=PackagedManifest();
  string lf=packaged.Replace("\r\n","\n").Replace('\r','\n');
  string opposite=packaged.IndexOf("\r\n",StringComparison.Ordinal)>=0?lf:lf.Replace("\n","\r\n");
  if(opposite==packaged)throw new Exception("manifest has no line endings to vary");
  Isolate();SeedSidecar();
  market=Path.Combine(local,"SilverBell","marketplace-2.0.0");
  InstallFrom(market);
  var manifest=Path.Combine(market,".agents","plugins","marketplace.json");
  File.WriteAllText(manifest,opposite,utf8);
  var plugin=Path.Combine(market,"plugins","silverbell",".codex-plugin","plugin.json");
  string old=File.ReadAllText(plugin).Replace(ReleaseInfo.Version,"2.0.0");
  File.WriteAllText(plugin,old,utf8);
  var profile=Path.Combine(home,"position.txt");
  File.WriteAllText(profile,"100,200,1",utf8);
  Install();Install();CheckFiles(cache,false);
  CheckFiles(Path.Combine(market,prefix),true);
  if(File.ReadAllText(profile)!="100,200,1")throw new Exception("profile changed on line-ending upgrade");
  CheckSidecar();
  var backups=Directory.GetFiles(Path.Combine(local,"SilverBell"),"plugin.json",SearchOption.AllDirectories);
  if(!Array.Exists(backups,p=>File.ReadAllText(p)==old))throw new Exception("previous source not retained on line-ending upgrade");
  if(File.ReadAllText(manifest)!=opposite)throw new Exception("previous marketplace source rewritten");
  Isolate();SeedSidecar();
  market=Path.Combine(local,"SilverBell","marketplace-2.0.0");
  InstallFrom(market);
  manifest=Path.Combine(market,".agents","plugins","marketplace.json");
  string altered=opposite.Replace("silverbell-local","silverbell-loca1");
  if(altered==opposite)altered=opposite+" ";
  File.WriteAllText(manifest,altered,utf8);
  plugin=Path.Combine(market,"plugins","silverbell",".codex-plugin","plugin.json");
  old=File.ReadAllText(plugin).Replace(ReleaseInfo.Version,"2.0.0");
  File.WriteAllText(plugin,old,utf8);
  profile=Path.Combine(home,"position.txt");
  File.WriteAllText(profile,"100,200,1",utf8);
  bool refused=false;
  try{Install();}catch(Exception){refused=true;}
  if(!refused||Directory.Exists(cache)||File.ReadAllText(manifest)!=altered||File.ReadAllText(plugin)!=old||File.ReadAllText(profile)!="100,200,1")
   throw new Exception("altered marketplace source not refused cleanly");
  CheckSidecar();
  Console.WriteLine("PASS opposite line-ending marketplace upgrade and altered-content refusal");
 }
 static void CheckActivation(){
  Isolate();
  if(!OurAction(exe,Wake,SourceId)||OurAction(exe,"--show",SourceId)||
   OurAction(exe,Wake,"other")||OurAction(exe+"x",Wake,SourceId)||
   OurAction(exe.Replace(ReleaseInfo.Version,"99.0.0"),Wake,SourceId)||
   !Subscription().Contains("OpenAI.Codex_2p2nqsd0c76g0!App")||!Subscription().Contains("EventID=201"))
   throw new Exception("unexpected task ownership or application event");
  Console.WriteLine("PASS task ownership, downgrade refusal and exact Codex event filter");
  using(var form=new Setup()){
   form.Show();
   var limit=DateTime.UtcNow.AddSeconds(5);
   while(!form.consent.Enabled&&DateTime.UtcNow<limit){Application.DoEvents();System.Threading.Thread.Sleep(10);}
   if(!form.consent.Enabled||form.done)throw new Exception("isolated wizard did not open");
   form.cancel.PerformClick();
   if(form.Visible||Directory.Exists(home)||TestRunKey.value!=null)throw new Exception("cancel changed setup state");
  }
  SeedSidecar();
  string prior="\""+Path.Combine(local,@"SilverBell\1.5.4\SilverBellWindow.exe")+"\" \""+home+"\"";
  TestRunKey.value=prior;
  reject=Failure.Before;
  try{Enable();throw new Exception("Expected install failure");}catch(IOException){}
  if(!object.Equals(TestRunKey.value,prior))throw new Exception("Lost old login entry on failed install");
  reject=Failure.None;
  Enable(); Enable();
  if(TestRunKey.value!=null)throw new Exception("Legacy watcher retained or recreated");
  string latest=prior.Replace("1.5.4","2.0.2");
  TestRunKey.value=latest;Enable();
  if(TestRunKey.value!=null)throw new Exception("2.0.2 login watcher persisted");
  TestRunKey.value=latest;RemoveFollow();RemoveFollow();
  if(TestRunKey.value!=null)throw new Exception("2.0.2 watcher persisted after removal");
  Console.WriteLine("PASS 2.0.2 login entry cleanup on upgrade and idempotent removal");
  foreach(object other in new object[]{prior.Replace("1.5.4","2.0.3"),latest.Replace(home+"\"",home+"-other\""),prior.Replace(home+"\"",home+"-other\""),prior.Replace("SilverBellWindow.exe","other.exe"),prior.Replace("1.5.4","3.0.0"),123}){
   TestRunKey.value=other;
   Enable();
   if(!object.Equals(TestRunKey.value,other))throw new Exception("Changed unrelated login entry");
   RemoveFollow();
   if(!object.Equals(TestRunKey.value,other))throw new Exception("Removed unrelated login entry");
  }
  TestRunKey.value=null;
  CheckSidecar();
  Console.WriteLine("PASS wizard cancel, no login startup, owned legacy cleanup after install only, foreign values kept");
 }
 public static void RunTest(){
  var expected=new[]{".agents/plugins/marketplace.json",prefix+".codex-plugin/plugin.json",
   prefix+"assets/silverbell.png",prefix+"bin/DragonDock.exe",prefix+".mcp.json",
   prefix+"skills/silverbell/SKILL.md"};
  if(files.Length!=expected.Length||!Array.TrueForAll(expected,item=>Array.IndexOf(files,item)>=0))
   throw new Exception("Unexpected installer payload");
  Console.WriteLine("PASS exact installer payload (6 files)");
  CheckActivation();
  Isolate();Install();CheckFiles(cache,false);
  Isolate();reject=Failure.Foreign;
  bool refused=false;
  try{Install();}catch(Exception){refused=true;}
  if(!refused||File.ReadAllText(Path.Combine(cache,"unexpected"))!="keep")throw new Exception("foreign file not protected");
  Upgrade(Failure.None,true);
  Upgrade(Failure.After,false,true);
  Console.WriteLine("PASS redirected marketplace upgrade, rollback and private data retained");
  UpgradeManifestLineEndings();
  int failures=0;
  foreach(var mode in new[]{Failure.Before,Failure.Partial,Failure.After}){
   try{Upgrade(mode,false);CheckSidecar();}catch(Exception e){Console.Error.WriteLine("FAIL "+e.Message);failures++;}
  }
  if(failures!=0)throw new Exception("upgrade rollback paths failed: "+failures);
  Console.WriteLine("PASS private animation sidecar retained across install and upgrade retries");
  File.WriteAllText(Path.Combine(cache,"unexpected"),"");
  try{Install();}catch(Exception){
   if(!File.Exists(Path.Combine(cache,"unexpected")))throw new Exception("removed unknown data");
   Console.WriteLine("PASS isolated new install, custom source refusal, rollback before/during/after copy, retry, backup, reinstall and extra file rejection (mock CLI)");
   return;
  }
  throw new Exception("unexpected file accepted");
 }
}
class Tester{[STAThread]static int Main(){try{Setup.RunTest();return 0;}catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}}
