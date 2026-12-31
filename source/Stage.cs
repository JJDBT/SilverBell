using System;
partial class Dragon {
 long awake,hover;
 static double Ease(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
 // Filter brief tool bursts and pauses only. Completion, drag and taps bypass this.
 bool workShown,workPending;
 long workSince;
 DateTime spokeAt;
 int WorkPose(long now,bool requested){
  if(requested!=workPending||now<workSince){workPending=requested;workSince=now;}
  if(now-workSince>=(requested?420:950))workShown=requested;
  return workShown?1:10;
 }
 long doneAt=-10000;
 bool typingPreview;
 long previewSerial;
 void PreviewTyping(){
  if(collapsed||frames.Duration("work",0)<=0)return;
  // Only change the displayed action. Session metrics and rewards stay untouched.
  typingPreview=true;previewSerial--;
  frames.Prefetch("work");
  pulse.Interval=15;
 }

 void InterruptEvents(){
  typingPreview=false;
  reactAt=landed=entry=greetingAt=doneAt=-10000;
  celebrate=bonusEnd=DateTime.MinValue;
 }
 int State(long now){
  if(sample>=0)return sample;
  if(drag&&moved)return 13;
  if(typingPreview){
   if(!frames.PreviewEnded("work",previewSerial,now))return 1;
   typingPreview=false;
  }
  if(reaction!=null&&frames.InEvent(ReactionName(reaction.At(0)),reactionSerial,now,reactAt,reaction.Duration))return 14;
  if(frames.InEvent("land",landed,now,landed,settle.Duration))return 15;
  if(follow&&attached&&frames.InEvent("entry",entry,now,entry,1580))return 11;
  if(doneAt>=0&&frames.Duration("done",0)>0){
   if(frames.InEvent("done",turnSerial,now,doneAt,5000))return 3;
   doneAt=-10000;celebrate=bonusEnd=DateTime.MinValue;
  }
  if(Special)return bonusFace;
  if(limits.Low&&(!Busy||now<lowUntil))return 2;
  if(Busy){
   double elapsed=(DateTime.UtcNow-spokeAt).TotalSeconds;
   return WorkPose(now,executing||waitingTool||(elapsed>=0&&elapsed<2.3));
  }
  workPending=workShown=false;
  if(DateTime.UtcNow<celebrate)return 3;
  if(greetingAt>=0&&greetingAt<=began&&now-greetingAt<life&&frames.Duration("happy",0)>0)return 4;
  if(now-awake>360000)return 12;

  return Late?5:0;
 }
}
