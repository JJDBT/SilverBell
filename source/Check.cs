using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
partial class Dragon{
 static void Require(bool good,string label){if(!good){Console.WriteLine("FAILED "+label);Environment.Exit(1);}}
 static void Snap(Control d,string file){using(var b=new Bitmap(d.Width,d.Height)){d.DrawToBitmap(b,new Rectangle(0,0,d.Width,d.Height));b.Save(file+".png");}}
 void ClickAt(int x,int y){
  var pos=new IntPtr((Px(y)<<16)|Px(x));
  var d=Message.Create(Handle,513,new IntPtr(1),pos);WndProc(ref d);
  var u=Message.Create(Handle,514,IntPtr.Zero,pos);WndProc(ref u);
 }
 void ClickCheck(){
  selected="test-ui";
  int[] xs={88,82,43,136,70,108,75,63};
  int[] ys={52,20,40,82,98,97,123,138};
  int[] expected={11,7,2,9,13,10,12,15};
  foreach(float dpi in new[]{1f,1.5f}){
   scale=dpi;surfaceKey="";
   using(var img=new Bitmap(4*Px(180),2*Px(198)))
   using(var g=Graphics.FromImage(img)){
    g.Clear(dpi==1?Color.White:Color.FromArgb(41,36,56));
    for(mood=0;mood<=4;mood++){
     for(int i=0;i<8;i++){
      if(i==7){reactAt=-10000;active=executing=true;start=DateTime.UtcNow;WorkPose(clock.ElapsedMilliseconds-500,true);}
      ClickAt(xs[i],ys[i]);
      Require(State(clock.ElapsedMilliseconds)==14&&reaction.At(0)==expected[i]&&reaction.At(900)==expected[i],"pointer "+i+" style "+mood);
      if(mood==0)using(var b=Effects(reactAt+350,350))g.DrawImageUnscaled(b,i%4*Px(180),i/4*Px(198));
      active=executing=false;
     }
    }
    img.Save(dpi==1?"clicks.png":"clicks150.png");
   }
   for(int i=0;i<3;i++)ClickAt(90,65);
   Require(reaction.At(0)==4,"rapid");
   Record(251,50,DateTime.UtcNow);
   measuredMs=5123;outCount=251;reasoning=50;accepted=last=DateTime.UtcNow;
   rates.Add(1,251,5123);speed=rates.Rate;
   ClickAt(90,180);Application.DoEvents();Snap(details.DropDown,"rates");ClearSpeed();Require(details.DropDown.Visible,"meter");details.DropDown.Close();
  }
  Console.WriteLine("PASS 80 mouse message pairs, same-spot triple and usage panel");
  surfaceKey="";scale=1;reactAt=-10000;Follow("");
 }
 public static void MainCheck(){
  SetProcessDPIAware();Application.EnableVisualStyles();
  Require(Rise(0)==164&&Rise(220)>0&&Rise(460)==-2&&Rise(640)==0,"entry reveal timing");
  using(var r=new Dragon()){
   r.bounds=new Rectangle(0,0,800,800);r.anchor=new Point(800-r.PetSize.Width,0);
   r.flipPeek=true;r.Arrive(800);Require(r.entry==800,"matched right edge");
   r.flipPeek=false;r.Arrive(800);Require(r.entry<0,"mismatched grip");
   r.revealAt=r.clock.ElapsedMilliseconds;r.revealPending=true;
   var fixedAt=r.anchor;r.Press(new MouseEventArgs(MouseButtons.Left,1,20,30,0));
   Require(!r.revealPending&&r.RevealAlpha(r.clock.ElapsedMilliseconds)==255&&r.anchor==fixedAt,"instant entrance interruption");
   r.Capture=false;
  }
  Console.WriteLine("PASS clipped entrance, matched edge only, interruption with no anchor shift");
  using(var session=new Dragon())session.SessionChecks();
  var a=new Dragon();
  a.SetZoom(100);a.timedGreeting=true;a.settings=Path.GetFullPath("test-only/position.txt");a.book=new BondBook();a.habits="";a.petting=a.teas=a.cakes=0;a.nickname="";a.custom="";a.mood=1;a.volume=0;a.follow=true;
  a.FindHost();a.Home(1);Console.WriteLine("Host "+a.host+" "+a.bounds+" "+a.anchor+" DPI "+a.scale);
  for(int round=0;round<3;round++){
   a.menu.Show(new Point(20,30));Application.DoEvents();a.menu.Items["preferences"].PerformClick();a.menu.Close();Application.DoEvents();
   Require(a.prefs!=null&&a.prefs.Visible&&IsWindowVisible(a.prefs.Handle)&&Screen.FromControl(a.prefs).WorkingArea.IntersectsWith(a.prefs.Bounds),"settings visible "+round);
   if(round==0){Snap(a.prefs,"settings");a.prefs.Hide();}else a.prefs.Close();
  }
  Console.WriteLine("PASS preferences menu open, unhide and reopen");
  a.menu.Show(new Point(20,30));Application.DoEvents();Snap(a.menu,"menu");a.menu.Close();
  Require(a.menu.Items["buildInfo"].Text.Contains(ReleaseInfo.Version+" · 手动启动"),"actual menu version and entry");
  Require(!a.menu.Items["typingPreview"].Enabled,"no typing preview for empty pack");
  foreach(ToolStripItem item in a.menu.Items)Require(!item.Text.Contains("蛋糕")&&!item.Text.Contains("喝茶"),"menu");
  a.menu.Show(new Point(20,30));Application.DoEvents();a.menu.Items["toBell"].PerformClick();a.menu.Close();Application.DoEvents();Require(a.collapsed&&!a.Visible,"collapsed");
  using(var window=new Form{FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,Opacity=0,Size=new Size(700,500),StartPosition=FormStartPosition.CenterScreen}){
  window.Show();Application.DoEvents();a.host=window.Handle;
  a.PlaceBell(IntPtr.Zero);Require(!a.bell.Visible,"background hide");
  a.PlaceBell(a.host);a.waitUntil=0;a.PlaceBell(a.host);Application.DoEvents();Require(a.bell.Visible,"bell shown on host");
  Snap(a.bell,"bell");
  var mid=new IntPtr((a.bell.Height/2<<16)|a.bell.Width/2);
  Message downMsg=Message.Create(a.bell.Handle,513,new IntPtr(1),mid),upMsg=Message.Create(a.bell.Handle,514,IntPtr.Zero,mid);
  a.bell.Dispatch(ref downMsg);a.bell.Dispatch(ref upMsg);
  Require(!a.collapsed&&!a.bell.Visible,"restored");
  }
  a.FindHost();Console.WriteLine("PASS exit-to-bell, background hide, foreground restore and left click");
  a.Snapshot();a.active=true;a.start=DateTime.UtcNow;a.executing=true;a.entry=-10000;
  Require(a.State(5)==10,"short tool ignored");a.executing=false;
  Require(a.State(360)==10,"brief tool done");a.executing=true;
  Require(a.State(500)==10&&a.State(920)==1,"sustained work");a.executing=false;
  Require(a.State(950)==1&&a.State(1800)==1&&a.State(1900)==10,"stable return to thinking");
  a.last=DateTime.UtcNow;Require(a.State(2300)==10&&a.State(3000)==10,"usage settlement does not switch poses");
  a.last=DateTime.MinValue;
  a.active=false;a.awake=0;Require(a.State(400000)==12,"sleep");Require(a.State(50000)!=11,"no idle peek");
  a.attached=true;a.Arrive(200);Require(a.State(1350)==11&&a.State(1800)!=11,"entry");
  a.drag=a.moved=true;Require(a.State(330)==13,"drag overrides peek");a.drag=false;a.landed=1000;Require(a.State(1100)==15,"land");
  a.mood=0;a.teas=9;a.cakes=a.petting=0;Require(a.Style==2,"memory");a.mood=4;Require(a.Style==4,"override");
  a.mood=1;a.scale=1f;a.speed=34.1;a.used=42100;a.cap=100000;
  a.CheckThinking();a.ClickCheck();a.mood=1;
  int[] xs={88,82,43,150,60,116,75,63,88,88,88};
  int[] ys={52,15,22,78,95,94,123,138,54,54,53};
  int[] expressions={11,7,2,9,13,10,12,15,8,4,14};
  using(var img=new Bitmap(180*6,198*5))using(var g=Graphics.FromImage(img)){
   g.Clear(Color.FromArgb(46,39,64));
   for(int i=0;i<30;i++){
    long ms=900;
    if(i<11){
     a.contact=a.previousContact=new Point(xs[i],ys[i]);a.previousHit=Hit.Head;a.pressedFace=i==7?1:i==10?12:0;
     a.lastTap=i==9?a.clock.ElapsedMilliseconds:-10000;a.taps=2;
     a.pressed=a.clock.ElapsedMilliseconds-(i==8?600:100);
     a.Tap();ms=a.reactAt+910;
     Require(a.State(ms)==14&&a.reaction.At(910)==expressions[i],"hit "+i);
    }else if(i<16){a.sample=13;a.pressedFace=0;a.lifted=0;ms=(i-11)*145;}
    else if(i<28){a.sample=i<22?0:1;ms=new[]{100,1150,1780,2200,2750,3600}[(i-16)%6];}
    else {a.sample=11;a.entry=0;a.flipPeek=i==28;}
    using(var b=a.Effects(ms,9000))g.DrawImageUnscaled(b,i%6*180,i/6*198);
   }
   img.Save("poses.png");
  }
  Console.WriteLine("PASS 11 taps, entry, drag, landing, sleep, work, mood, think");
  a.scale=1.5f;a.surface.Dispose();a.surface=null;
  using(var img=new Bitmap(5*270,3*297))using(var g=Graphics.FromImage(img)){
   g.Clear(Color.FromArgb(41,36,56));
   for(int j=0;j<15;j++){
    int id=new[]{0,11,2,13,10,7,9,4,12,15,8,14,3,5,1}[j];
    a.sample=id==0||id==1?id:id==5?11:id==3?13:id==14?10:14;
    a.entry=a.lifted=a.reactAt=0;if(id>1)a.reaction=new CelTiming(new[]{id},new[]{62});
    using(var b=a.Effects(810,9000))g.DrawImageUnscaled(b,j%5*270,j/5*297);
   }
   img.Save("review.png");
   g.Clear(Color.White);
   for(int j=0;j<15;j++){
    int id=new[]{0,11,2,13,10,7,9,4,12,15,8,14,3,5,1}[j];
    a.sample=id==0||id==1?id:id==5?11:id==3?13:id==14?10:14;
    a.entry=a.lifted=a.reactAt=0;if(id>1)a.reaction=new CelTiming(new[]{id},new[]{62});
    using(var b=a.Effects(810,9000))g.DrawImageUnscaled(b,j%5*270,j/5*297);
   }
   img.Save("light.png");
  }
  a.Behavior();a.CheckBond();a.CheckPreferences();if(!Directory.Exists("frames"))return;
  a.scale=2;a.surface.Dispose();a.surface=null;a.lifted=11800;a.landed=13500;a.entry=0;a.reaction=new CelTiming(new[]{2},new[]{42});a.reactAt=14167;
  for(int i=0;i<504;i++){
   long ms=(long)Math.Round(i*1000d/30);
   a.sample=i<47?11:i<89?0:i<281?14:i<354?10:i<405?13:i<425?15:i<467?14:0;
   if(i==89||i==153||i==217||i==425){
    a.Act(i==89?11:i==153?2:i==217?13:12);a.reactAt=ms;
   }
   using(var b=a.Effects(ms,a.sample==14?ms-a.reactAt:9000))b.Save("frames/f"+i.ToString("000")+".png",System.Drawing.Imaging.ImageFormat.Png);
  }
 }
}
class Check{[STAThread]static void Main(){Dragon.MainCheck();}}

