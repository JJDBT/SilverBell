using System;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;

partial class Setup {
 const string Channel="Microsoft-Windows-AppModel-Runtime/Admin";
 const string EventFilter="*[System[Provider[@Name='Microsoft-Windows-AppModel-Runtime'] and EventID=201] and EventData[Data[@Name='ApplicationName']='OpenAI.Codex_2p2nqsd0c76g0!App']]";
 const string SourceId="SilverBell/silverbell-local/Windows-Codex-activation-v1";
 const string Wake="--codex-open";
 static string Subscription(){
  return "<QueryList><Query Id=\"0\" Path=\""+Channel+"\"><Select Path=\""+Channel+"\">"+EventFilter+"</Select></Query></QueryList>";
 }
 // Refuse to take over a foreign or newer registration, including other CODEX_HOMEs.
 static bool OurAction(string path,string arguments,string source){
  if(source!=SourceId||arguments!=Wake||String.IsNullOrEmpty(path))return false;
  var root=Path.GetDirectoryName(cache);
  var bin=Path.GetDirectoryName(path);
  if(String.IsNullOrEmpty(bin))return false;
  var versionFolder=Path.GetDirectoryName(bin);
  if(String.IsNullOrEmpty(versionFolder))return false;
  string v=Path.GetFileName(versionFolder);
  Version prior;
  return Version.TryParse(v,out prior)&&prior<=new Version(ReleaseInfo.Version)&&
   string.Equals(path,Path.Combine(root,v,"bin","DragonDock.exe"),StringComparison.OrdinalIgnoreCase);
 }
#if !SETUP_TEST
 static void Follow(bool remove,bool preflight){
  string sid=WindowsIdentity.GetCurrent().User.Value;
  string name="SilverBell - Codex - "+sid;
  dynamic service=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service",true));
  service.Connect();
  dynamic folder=service.GetFolder("\\");
  dynamic existing=null;
  try{existing=folder.GetTask(name);}
  catch(COMException ex){if(ex.ErrorCode!=unchecked((int)0x80070002))throw;}
  catch(FileNotFoundException){}
  if(existing!=null){
   dynamic old=existing.Definition;
   if(old.Actions.Count!=1||old.Actions[1].Type!=0||
    !OurAction((string)old.Actions[1].Path,(string)old.Actions[1].Arguments,(string)old.RegistrationInfo.Source))
    throw new Exception("已有同名任务与当前银铃不匹配，未覆盖。");
  }
  if(remove){if(existing!=null)folder.DeleteTask(name,0);return;}
  using(var log=new EventLogConfiguration(Channel)){
   if(!log.IsEnabled)throw new Exception("Windows 应用启动事件未启用，无法自动跟随。系统日志设置未改动。");
  }
  if(preflight)return;
  dynamic d=service.NewTask(0);
  d.RegistrationInfo.Source=SourceId;
  d.RegistrationInfo.Description="只在打开 Codex 桌面版时显示银铃。关闭最后一个窗口后退出，无开机、登录或定时触发。";
  d.Principal.UserId=sid;
  d.Principal.LogonType=3; // interactive token only
  d.Principal.RunLevel=0;
  d.Settings.DisallowStartIfOnBatteries=false;
  d.Settings.StopIfGoingOnBatteries=false;
  d.Settings.ExecutionTimeLimit="PT0S"; // no default three-day cutoff
  // The scheduler only retries an abnormal failure. Normal close/pause returns 0.
  d.Settings.RestartInterval="PT1M";
  d.Settings.RestartCount=1;
  d.Settings.MultipleInstances=0; // parallel events hand off to the UI singleton
  d.Settings.StartWhenAvailable=false;
  d.Settings.WakeToRun=false;
  d.Settings.Hidden=false;
  dynamic trigger=d.Triggers.Create(0); // event, not time/logon
  trigger.Subscription=Subscription();
  dynamic action=d.Actions.Create(0);
  action.Path=exe;
  action.Arguments=Wake;
  action.WorkingDirectory=Path.GetDirectoryName(exe);
  dynamic registered=folder.RegisterTaskDefinition(name,d,existing==null?2:4,sid,null,3,null);
  dynamic ready=registered.Definition;
  if(!registered.Enabled||ready.Triggers.Count!=1||ready.Triggers[1].Type!=0||
   (string)ready.Actions[1].Path!=exe||(string)ready.Actions[1].Arguments!=Wake||
   ready.Principal.RunLevel!=0||ready.Principal.LogonType!=3)
   throw new Exception("Windows 没有确认银铃的跟随任务，请重新检查。");
 }
#endif
}
