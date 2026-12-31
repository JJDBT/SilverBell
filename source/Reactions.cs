using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;


partial class Dragon {
 enum Hit { Head, Curl, Horn, Ear, LeftCheek, RightCheek, Hand, Laptop, Pat, Rapid, Wake }
 static Hit Zone(float x,float y,bool typing){
  if(typing&&y>=109&&x<92)return Hit.Laptop;
  if(y>=121||(typing&&y>=115))return Hit.Hand;
  if(y<36&&x>=66&&x<=112)return Hit.Curl;
  if(y<62&&(x<61||x>115))return Hit.Horn;
  if(y>=62&&y<102&&(x<48||x>=128))return Hit.Ear;
  if(!typing&&y>=107&&(x<=77||x>=103))return Hit.Hand;
  if(y>=81&&x<87)return Hit.LeftCheek;
  if(y>=81&&x>93)return Hit.RightCheek;
  return Hit.Head;
 }
 Point contact,previousContact;
 Hit previousHit;
 void Press(MouseEventArgs e){
  finishingPeek=revealPending=false;revealAt=swapAt=-10000;
  pressed=clock.ElapsedMilliseconds;
  pressedFace=State(pressed);
  contact=e.Location;
  snapping=false;drag=true;Capture=true;moved=false;
  down=PointToScreen(contact);initial=anchor;
 }
 void InspectUsage(){
  taps=0;
  Snapshot();
  var panel=details.DropDown;
  var size=panel.GetPreferredSize(Size.Empty);
  var area=Screen.FromPoint(anchor).WorkingArea;
  int left=anchor.X+Px(90)-size.Width/2;
  int top=anchor.Y+Px(166)-size.Height;
  panel.Show(new Point(Math.Max(area.Left,Math.Min(left,area.Right-size.Width)),Math.Max(area.Top,Math.Min(top,area.Bottom-size.Height))));
 }
 long pressed,lifted,reactAt=-10000,entry=-10000,landed=-10000;
 int pressedFace;
 CelTiming reaction;
 void Reply(string line,int sound){Say(line);Sound(sound);}
 static readonly CelTiming settle=new CelTiming(new[]{7},new[]{20});
 void Act(int id){
  reactionSerial++;frames.Prefetch(ReactionName(id));
  reaction=new CelTiming(new[]{id},new[]{90});reactAt=clock.ElapsedMilliseconds;
 }
 void Tap(){
  unread=false;if(pendingAlert!=""&&!pendingAlertIsNote)pendingAlert="";
  long now=clock.ElapsedMilliseconds;
  if(contact.Y>=Px(168)){InspectUsage();return;}
  bool hold=now-pressed>=550;
  var hit=Zone(contact.X/scale,contact.Y/scale,pressedFace==1);
  bool near=Math.Abs(contact.X-previousContact.X)<=Px(13)&&Math.Abs(contact.Y-previousContact.Y)<=Px(13);
  taps=near&&previousHit==hit&&now-lastTap<850?taps+1:1;
  previousHit=hit;previousContact=contact;lastTap=now;
  if(pressedFace==12){hit=Hit.Wake;taps=0;}
  else if(hold){hit=Hit.Pat;taps=0;}
  else if(taps>=3){hit=Hit.Rapid;taps=0;}
  awake=now;InterruptEvents();
  Learn(hit);Remember(0);Grow("touch",(int)hit);
  string line;int sound=0;
  switch(hit){
   case Hit.Curl: Act(7);sound=5;line=Pick("哇！天线收到你的信号啦。","别拔，这是我的呆毛呀！");break;
   case Hit.Horn: Act(2);sound=1;line=Pick("角角会痒的……你看，脸都热了。","脸红了？你什么都没看到哦。");break;
   case Hit.Ear: Act(9);sound=6;line=Pick("呜，耳朵怕痒，轻一点嘛。","悄悄话说小声点，我听得到。");break;
   case Hit.LeftCheek: Act(13);sound=7;line=Pick("再戳就变成小汤圆了！","哼，这边的脸要鼓起来啦。");break;
   case Hit.RightCheek: Act(10);sound=8;line=Pick("你猜我在偷笑什么？","被你发现我在偷笑了。");break;
   case Hit.Laptop: Act(15);sound=9;line=Pick("等一等，这行让我敲完！","小心，别碰到回车啦。");break;
   case Hit.Hand: Act(12);sound=10;line=Pick("击掌！今天也一起加油。","手给你，要牵好哦。");break;
   case Hit.Pat: Act(8);sound=8;line=Pick("怎么摸了这么久……有心事吗？","手还没拿开呀？那就再陪我一会儿。");break;
   case Hit.Rapid: Act(4);sound=5;line="再戳一下，我可要生气啦！";break;
   case Hit.Wake: Act(14);sound=6;line="唔……我的草莓蛋糕呢？";break;
   default:
    Act(11);
    var lines=custom.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(v=>v.Trim()).Where(v=>v.Length>0).ToArray();
    line=useCustom&&lines.Length>0?Pick(lines):Busy&&Style==1?Pick("摸摸收到，继续敲键盘啦！","先借我一点点好运。"):Personality(false);break;
  }
  bool customHead=hit==Hit.Head&&useCustom&&!String.IsNullOrWhiteSpace(custom);
  if(!customHead)line=Surprise(hit,line);
  if(now<inviteUntil&&invitation=="hand"&&hit==Hit.Hand)line="击掌成功！这份好运我们一人一半。";
  else if(!customHead&&now<inviteUntil&&invitation=="head"&&hit==Hit.Head)line="你真的摸啦……还想再赖一会儿。";
  else if(!customHead&&milestone){
   line="我们是「"+Bond+"」啦。手账里有封新信哦。";milestone=false;sound=12;
  }else if(!customHead&&hit==Hit.Head&&book.Level()>=2&&rng.Next(3)==0)
   line=book.Level()>=4?Pick("下次也要把窗边的位置留给我哦。","你的手心，我闭着眼都能认出来。"):Pick("我都认得你摸头的节奏了。","这次换我给你打气啦。");
  invitation="";inviteUntil=0;
  reactAt=now; // Include local bookkeeping in the gesture deadline.
  Reply(NameForYou+line,sound);
 }
 void Lift(){
  if(parked){parked=false;attached=false;}
  taps=0;lifted=awake=clock.ElapsedMilliseconds;Cursor=Cursors.SizeAll;
  began=-10000;InterruptEvents();
  Sound(5);
 }
 void Land(){
  Cursor=Cursors.Default;reactAt=-10000;landed=awake=clock.ElapsedMilliseconds;
  Drop();
 }
 void Arrive(long now){
  // Only use the right-grip pose when a real boundary meets the right edge.
  // The opposite side keeps the complete character instead of mirroring her.
  bool aligned=bounds.IsEmpty||(flipPeek&&Math.Abs(anchor.X+PetSize.Width-(leftSide?bounds.Left:bounds.Right))<=Px(2));
  entry=aligned?(now-landed<settle.Duration?landed+settle.Duration:now):-10000;
  snapping=false;
 }
}
