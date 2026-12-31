using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
partial class Dragon {

 // Move only the live character behind the strip. The layered window, the
 // hit target and the saved desktop location never move during this reveal.
 bool revealPending,finishingPeek;
 long revealAt=-10000;
 static double Rise(long age){
  if(age<460)return 164-166*Ease((age-60)/400d);
  return -2*(1-Ease((age-460)/180d));
 }
 int RevealAlpha(long now){
  return (int)(255*Ease((now-swapAt)/250d)*Ease((now-revealAt)/180d));
 }
 void DrawArrival(Graphics g,long ms,int state){
  bool edge=state==11&&attached&&flipPeek&&!bounds.IsEmpty;
  if(finishingPeek&&!edge&&!drag&&state!=14&&state!=13&&state!=15&&entry>=0){
   // Transition back through the strip rather than cutting to a different face.
   revealAt=ms;revealPending=true;
  }
  finishingPeek=edge;
  long age=ms-revealAt;
  if(!edge&&(age<0||age>=700)){DrawCharacter(g,ms,state);return;}
  var saved=g.Save();
  g.SetClip(new Rectangle(0,0,PetSize.Width,Px(168)));
  if(edge){
   // The right-hand grip of the original entry art sits at x=310/384.
   // Keep the asymmetric ornaments unchanged. Slide out along the same edge.
   int duration=frames.Duration("entry",1125);
   double away=1-Ease((ms-entry)/420d)+Ease((ms-entry-duration+170)/170d);
   g.TranslateTransform((float)(scale*(40+118*away)),0);
  }else g.TranslateTransform(0,(float)(scale*Rise(age)));
  DrawCharacter(g,ms,state);
  g.Restore(saved);
  if(!edge&&age>=210&&age<690){
   var stars=g.Save();g.ScaleTransform(scale,scale);
   for(int i=0;i<3;i++){
    double phase=Math.PI*Math.Min(1,Math.Max(0,(age-210-i*62)/340d));
    float r=(float)Math.Sin(phase);
    if(r>.02f)Twinkle(g,i==1?157:17+i*6, (i==1?68:92+i*18)-(float)phase*5, (i==2?3:4.3f)*r,(int)(200*r));
   }
   g.Restore(stars);
  }
 }
 Bitmap surface;
 string surfaceKey="";
 long nextPoll,snapStart=-10000;
 Point snapFrom,snapTo;
 bool snapping;
 void SnapTo(Point target){
  snapStart=clock.ElapsedMilliseconds;snapFrom=anchor;snapTo=target;snapping=anchor!=target;
  if(!snapping)Save();else pulse.Interval=16;
 }
 void MoveDock(long now){
  if(!snapping)return;
  double u=(now-snapStart)/1000d;
  if(u>=.42){anchor=snapTo;snapping=false;Save();return;}
  double delta=Math.Exp(-13*u)*(Math.Cos(16*u)+.8125*Math.Sin(16*u));
  anchor=new Point(snapTo.X+(int)Math.Round((snapFrom.X-snapTo.X)*delta),snapTo.Y+(int)Math.Round((snapFrom.Y-snapTo.Y)*delta));
 }
 static void Blit(IntPtr window,Bitmap bm,Point position,int opacity){
  var dc=CreateCompatibleDC(IntPtr.Zero);var handle=bm.GetHbitmap(Color.FromArgb(0));var prev=SelectObject(dc,handle);
  var zero=Point.Empty;var size=bm.Size;int alpha=0x01000000|(Math.Min(255,Math.Max(0,opacity))<<16);
  try{UpdateLayeredWindow(window,IntPtr.Zero,ref position,ref size,dc,ref zero,0,ref alpha,2);}
  finally{SelectObject(dc,prev);DeleteObject(handle);DeleteDC(dc);}
 }
 static void Twinkle(Graphics g,float x,float y,float r,int opacity){
  using(var b=new SolidBrush(Color.FromArgb(opacity,255,212,137)))
  using(var p=new GraphicsPath()){
   p.AddBezier(x,y-r,x+r*.12f,y-r*.28f,x+r*.18f,y-r*.16f,x+r*.78f,y);
   p.AddBezier(x+r*.78f,y,x+r*.18f,y+r*.16f,x+r*.12f,y+r*.28f,x,y+r);
   p.AddBezier(x,y+r,x-r*.12f,y+r*.28f,x-r*.18f,y+r*.16f,x-r*.78f,y);
   p.AddBezier(x-r*.78f,y,x-r*.18f,y-r*.16f,x-r*.12f,y-r*.28f,x,y-r);
   g.FillPath(b,p);
  }
 }
 Bitmap Effects(long ms,long age){
  string key=scale+"|"+Strip+"|"+ContextPct;
  if(surface==null||key!=surfaceKey){
   if(surface!=null)surface.Dispose();
   surface=PaintPet();surfaceKey=key;
  }
  var b=new Bitmap(surface.Width,surface.Height,PixelFormat.Format32bppPArgb);
  using(var g=Graphics.FromImage(b)){
   int state=State(ms);var background=g.Save();
   g.DrawImageUnscaled(surface,0,0);g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
   double t=ms*.001;
   if(frames.Count==0)for(int i=0;i<4;i++){
    double v=(.5+.5*Math.Sin(t*(1.8+.25*i)+2*i));
    float x=(i%2==0?14:165)+(float)Math.Cos(t*1.7+i)*4;
    float y=26+31*i+(float)Math.Sin(t*1.8+3*i)*6;
    Twinkle(g,x,y,(float)(2+5*v),(int)(38+190*v));
   }
   if(frames.Count==0&&age>=0&&age<1450&&(state==14||state==8||state==9)){
    for(int i=0;i<7;i++){
     double u=(age-i*72)/1000d;if(u<0||u>=1)continue;
     int sign=(i%2==0?1:-1);
     float x=90+sign*(float)(44+23*(1-Math.Exp(-5*u))+Math.Sin(u*6+i)*7);
     float y=(float)(90-70*u-14*Math.Sin(u*2.8)+i%3*6);
     float size=(float)((12+i%3*3)*Math.Sin(Math.PI*Math.Pow(u,.62)));
     if(size>.1)Heart(g,x,y,size,Color.FromArgb((int)(245*(1-u*u)),i%2==0?Col("F18BB0"):Col("B99AFF")));
    }
   }
   g.Restore(background);
   DrawArrival(g,ms,state);
  }return b;
 }
 void Display(){
  long now=clock.ElapsedMilliseconds,age=now-began;
  if(revealPending)revealAt=now;
  using(var b=Effects(now,age)){
   if(!waitingForPose){
    revealPending=false;Blit(Handle,b,anchor,RevealAlpha(now));
   }
   else if(Location!=anchor)Location=anchor;
  }
  if(!revealPending&&now-revealAt>=500)SpeechTick();
 }
 bool querying;
 async void PollSelected(){
  if(querying)return;
  querying=true;
  try{
   var db=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(root),".codex-global-state.sqlite");
   string id=await System.Threading.Tasks.Task.Run(()=>{
    var window=UniqueHost();
    if(window==IntPtr.Zero)return "";
    var route=SelectedChat.Read(db);
    return UniqueHost()==window?route:"";
   });
   if(!IsDisposed){Follow(id);if(!collapsed&&details.DropDown.Visible)Snapshot();}
  }catch(System.IO.IOException){Follow(null);}catch(UnauthorizedAccessException){Follow(null);}
  finally{querying=false;}
 }
 void PollDue(long now,Action read){
  if(now<nextPoll)return;
  nextPoll=now+360;read();
  if(!collapsed&&!drag){Chatter(now);if(details.DropDown.Visible)Snapshot();}
 }
 void Step(){
  long now=clock.ElapsedMilliseconds;
  if(!ControlTick(now))return;
  PollDue(now,()=>{if(Application.MessageLoop)PollSelected();else Poll();});
  if(collapsed){bell.Indicate(unread,aborted);TrackButton(now);return;}
  bool visibleNow=Home(now);
  if(!visibleNow||(!menu.Visible&&!details.DropDown.Visible&&only&&away)){frames.Cancel();if(Visible)InterruptEvents();balloon.Hide();Hide();pulse.Interval=250;return;}
  if(!Visible){
   if(attached&&follow)Arrive(now);
   if(revealPending)using(var blank=new Bitmap(PetSize.Width,PetSize.Height))Blit(Handle,blank,anchor,0);
   Show();
  }
  KeepAbove(now);FlushNotice();MoveDock(now);
  var age=now-began;
  int interval=frames.Count>0||Face==1||Face==8||Face==9?15:snapping||drag||age<1450||(age>=life-300&&age<=life+100)?16:22;
  if(pulse.Interval!=interval)pulse.Interval=interval;
  Display();
 }
}








