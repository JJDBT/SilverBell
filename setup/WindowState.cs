using System;
internal sealed class WindowState {
 string previous="";
 long retry;
 int absent;
 public bool ShouldLaunch(string desktop,bool running,bool paused,bool enabled,long now){
  if(String.IsNullOrEmpty(desktop)){
   if(++absent>=3){previous="";retry=0;}
   return false;
  }
  absent=0;
  if(desktop!=previous){previous=desktop;retry=0;}
  if(!enabled||running||paused||now<retry)return false;
  retry=now+6000;
  return true;
 }
}
