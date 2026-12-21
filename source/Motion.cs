using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
partial class Dragon {
 Cels cels=new Cels();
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
   Scene(g,ms);
   g.DrawImageUnscaled(surface,0,0);g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
   double t=ms*.001;
   for(int i=0;i<4;i++){
    double v=(.5+.5*Math.Sin(t*(1.8+.25*i)+2*i));
    float x=(i%2==0?14:165)+(float)Math.Cos(t*1.7+i)*4;
    float y=26+31*i+(float)Math.Sin(t*1.8+3*i)*6;
    Twinkle(g,x,y,(float)(2+5*v),(int)(38+190*v));
   }
   if(age>=0&&age<1450&&(State(ms)==14||State(ms)==8||State(ms)==9)){
    for(int i=0;i<7;i++){
     double u=(age-i*72)/1000d;if(u<0||u>=1)continue;
     int sign=(i%2==0?1:-1);
     float x=90+sign*(float)(44+23*(1-Math.Exp(-5*u))+Math.Sin(u*6+i)*7);
     float y=(float)(90-70*u-14*Math.Sin(u*2.8)+i%3*6);
     float size=(float)((12+i%3*3)*Math.Sin(Math.PI*Math.Pow(u,.62)));
     if(size>.1)Heart(g,x,y,size,Color.FromArgb((int)(245*(1-u*u)),i%2==0?Col("F18BB0"):Col("B99AFF")));
    }
   }
  }return b;
 }
 void Display(){
  long now=clock.ElapsedMilliseconds,age=now-began;
  using(var b=Effects(now,age))Blit(Handle,b,anchor,(int)(255*Ease((now-swapAt)/250d)));
  SpeechTick();
 }
 bool querying;
 async void PollSelected(){
  if(querying)return;
  querying=true;
  try{
   string id=await System.Threading.Tasks.Task.Run(()=>SelectedChat.Read(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(root),".codex-global-state.sqlite")));
   if(!IsDisposed)Follow(id);
  }catch(System.IO.IOException){Follow(null);}catch(UnauthorizedAccessException){Follow(null);}
  finally{querying=false;}
 }
 void Step(){
  long now=clock.ElapsedMilliseconds;
  if(!ControlTick(now))return;
  if(collapsed){TrackButton(now);return;}
  bool visibleNow=Home(now);
  if(!drag&&now>=nextPoll){
   nextPoll=now+360;Chatter(now);if(details.DropDown.Visible)Snapshot();

   if(Application.MessageLoop)PollSelected();else Poll();
  }
  if(!visibleNow||(!menu.Visible&&!details.DropDown.Visible&&only&&away)){balloon.Hide();Hide();pulse.Interval=250;return;}
  if(!Visible){if(attached&&follow)Arrive(now);Show();}
  KeepAbove(now);FlushNotice();MoveDock(now);
  var age=now-began;
  int interval=Face==1||Face==8||Face==9?15:snapping||drag||age<1450||(age>=life-300&&age<=life+100)?16:22;
  if(pulse.Interval!=interval)pulse.Interval=interval;
  Display();
 }
}








