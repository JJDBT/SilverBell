using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;
partial class Dragon {
 static bool Signal(string what){
  EventWaitHandle e;
  if(!EventWaitHandle.TryOpenExisting(Label+what,out e))return false;
  using(e)e.Set();return true;
 }
 EventWaitHandle stopSignal,settingsSignal,showSignal,bellSignal;
 long nextHealth,windowMissing=-1,configMissing=-1;
 int disabled;
 string boundHost;
 IntPtr boundWindow;
 long nextWindowCheck;
 bool HostSurface(long now){
  bool refresh=now>=nextHealth;
  if(now>=nextWindowCheck){
   nextWindowCheck=now+65;
   if(boundWindow==IntPtr.Zero||!IsWindowVisible(boundWindow))refresh=true;
  }
  if(refresh){
   IntPtr h;
   var desktop=Desktop(out h);
   boundWindow=h;
   if(desktop==""){
    if(windowMissing<0){
     windowMissing=now;
     // Hide immediately. Debounce only the process exit, never a stale overlay.
     if(Visible){InterruptEvents();Hide();}
     if(bell!=null)bell.Hide();
     balloon.Hide();
     if(menu.Visible)menu.Close();
     if(details.DropDown.Visible)details.DropDown.Close();
     frames.Cancel();attached=false;scan=track=0;
     PrepareEntrance();
    }
   }else{
    if(boundHost!=""&&boundHost!=desktop)PrepareEntrance();
    boundHost=desktop;windowMissing=-1;
   }
  }
  return windowMissing<0&&ReadyToShow(boundWindow,now);
 }
 static bool WaitForActivation(){
  // Windows may dispatch the activation event before the desktop has a HWND.
  // This path must never launch Codex (which would retrigger the task).
  int budget=60000;
#if SILVER_HOST_TEST
  if(File.Exists(Path.Combine(Environment.GetEnvironmentVariable("CODEX_HOME"),"short-timeout")))budget=1200;
#endif
  var elapsed=Stopwatch.StartNew();
  do{
   var state=ReadPluginState();
   if(state==PluginState.Off)return false;
   if(state==PluginState.Missing&&elapsed.ElapsedMilliseconds>=5000)return false;
   if(state==PluginState.On){
    string host=Desktop();
    if(host!="")return !Paused(host);
   }
   if(elapsed.ElapsedMilliseconds>=3500&&!StartingDesktop())return false;
   Thread.Sleep(elapsed.ElapsedMilliseconds<3000?150:450);
  }while(elapsed.ElapsedMilliseconds<budget);
  return false;
 }
 void StartControl(bool settingsRequested){
  boundHost=Desktop(out boundWindow);
  stopSignal=new EventWaitHandle(false,EventResetMode.AutoReset,Label+"stop");
  bellSignal=new EventWaitHandle(false,EventResetMode.AutoReset,Label+"bell");
  showSignal=new EventWaitHandle(false,EventResetMode.AutoReset,Label+"show");
  settingsSignal=new EventWaitHandle(settingsRequested,EventResetMode.AutoReset,Label+"settings");
 }
 bool ControlTick(long now){
  if(stopSignal==null)return true;
  if(stopSignal.WaitOne(0)){Application.Exit();return false;}
  if(Application.MessageLoop){
   if(settingsSignal.WaitOne(0)){waitForInput=false;Preferences();}
   if(bellSignal.WaitOne(0)){waitForInput=false;Collapse();}
   if(showSignal.WaitOne(0)){waitForInput=false;Recall();}
  }
  bool present=HostSurface(now);
  if(!present)pulse.Interval=65;
  if(now<nextHealth)return present;
  nextHealth=now+900;
  // Require confirmed absence twice with a short grace on process exit.
  // Recreating a window in the same process gets a longer grace.
  bool gone=windowMissing>=0&&now-windowMissing>=(SameProcess(boundHost)?6200:1500);
  var state=ReadPluginState();
  disabled=state==PluginState.Off?disabled+1:0;
  if(state==PluginState.On)configMissing=-1;
  else if(configMissing<0)configMissing=now;
  bool removed=configMissing>=0&&now-configMissing>=(state==PluginState.Unknown?30000:12000);
  if(!gone&&disabled<2&&!removed)return present;
  LocalBridge.Detached();
  Application.Exit();return false;
 }
 static bool HandleEntry(string op){
  if(op=="--preview")return true;
  if(op=="--stop"){Pause(true);Signal("stop");return false;}
  if(op!="--bell"&&op!="--session"&&op!="--show"&&op!="--settings")return false;
  var desktop=Desktop();if(desktop==""||!PluginEnabled())return false;
  if(op=="--session")return !Paused(desktop);
  if(op=="--bell"){Pause(false);return !Signal("bell");}
  Pause(false);
  return !Signal(op=="--settings"?"settings":"show");
 }
}


