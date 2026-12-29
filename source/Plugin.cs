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
 long nextHealth;int lost,disabled;
 void StartControl(bool settingsRequested){
  stopSignal=new EventWaitHandle(false,EventResetMode.AutoReset,Label+"stop");
  bellSignal=new EventWaitHandle(false,EventResetMode.AutoReset,Label+"bell");
  showSignal=new EventWaitHandle(false,EventResetMode.AutoReset,Label+"show");
  settingsSignal=new EventWaitHandle(settingsRequested,EventResetMode.AutoReset,Label+"settings");
 }
 bool ControlTick(long now){
  if(stopSignal==null)return true;
  if(stopSignal.WaitOne(0)){Application.Exit();return false;}
  if(Application.MessageLoop){
   if(settingsSignal.WaitOne(0))Preferences();
   if(bellSignal.WaitOne(0))Collapse();
   if(showSignal.WaitOne(0))Recall();
  }
  if(now<nextHealth)return true;
  nextHealth=now+1500;
  lost=Desktop().Length==0?lost+1:0;
  disabled=PluginEnabled()?0:disabled+1;
  if(lost<3&&disabled<2)return true;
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


