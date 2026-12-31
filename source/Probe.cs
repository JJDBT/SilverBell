using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Dragon {
 static void AssertFrame(bool ok,string label){if(!ok)throw new Exception(label);}
 static Bitmap CharacterSample(Dragon a,int state,long t){
  var b=new Bitmap(a.Px(180),a.Px(198),PixelFormat.Format32bppPArgb);
  using(var g=Graphics.FromImage(b))a.DrawCharacter(g,t,state);
  return b;
 }
 static byte[] Pixels(Bitmap image){
  using(var mem=new MemoryStream()){image.Save(mem,ImageFormat.Png);return mem.ToArray();}
 }
 static void Synthetic(string dir,string file,Color color){
  using(var b=new Bitmap(32,16)){
   using(var g=Graphics.FromImage(b))g.Clear(color);
   b.SetPixel(0,0,Color.Transparent);
   b.Save(Path.Combine(dir,file),ImageFormat.Png);
  }
 }
 static void ExpectColor(Dragon a,int state,long time,Color color){
  using(var b=CharacterSample(a,state,time)){
   AssertFrame(b.GetPixel(a.Px(90),a.Px(125)).ToArgb()==color.ToArgb(),"frame "+state+" at "+time);
   AssertFrame(b.GetPixel(a.Px(90),a.Px(65)).A==0&&b.GetPixel(a.Px(90),a.Px(175)).A==0,"full aspect and strip space");
  }
 }
 static void PreviewFrames(Dragon a,float dpi){
  a.scale=dpi;
  int w=a.Px(180),h=a.Px(198);
  using(var sheet=new Bitmap(4*w,2*h))
  using(var g=Graphics.FromImage(sheet)){
   for(int row=0;row<2;row++){
    g.FillRectangle(row==0?Brushes.White:Brushes.MidnightBlue,0,row*h,4*w,h);
    a.sample=0;
    using(var idle=a.Effects(0,9000))g.DrawImageUnscaled(idle,3*w,row*h);
    a.sample=1;
    int i=0;
    foreach(int ms in new[]{0,80,120}){
     ExpectColor(a,1,ms,ms==80?Color.Blue:Color.Red);
     using(var b=a.Effects(ms,9000)){
      AssertFrame(b.Size==a.PetSize&&b.GetPixel(a.Px(80),a.Px(185)).A==255,"status strip missing");
      g.DrawImageUnscaled(b,i++*w,row*h);
     }
    }
   }
   sheet.Save(dpi==1?"synthetic100.png":"synthetic150.png",ImageFormat.Png);
  }
  a.sample=-1;
 }
 static void ActionTable(string root){
  var json=new System.Web.Script.Serialization.JavaScriptSerializer();
  var spec=(System.Collections.Generic.Dictionary<string,object>)json.DeserializeObject(File.ReadAllText("frames.json"));
  var clips=new System.Collections.Generic.Dictionary<string,object>();
  var poses=new System.Collections.Generic.Dictionary<string,int>();
  var rows=new[]{new {file="a.png",ms=30},new {file="b.png",ms=70}};
  foreach(object[] group in (object[])spec["poses"])foreach(string name in group.Skip(2)){
   clips.Add(name,new {fallback=group[0],loop=false,frames=rows});
   poses.Add(name,(int)group[1]);
  }
  File.WriteAllText(Path.Combine(root,"manifest.json"),json.Serialize(new {version=1,clips=clips}));
  using(var a=new Dragon(root)){
    a.frames.ValidateAll();
   a.scale=1;
   var states=new[]{0,1,2,3,4,5,7,10,11,12,13,15,2};
   var names=new[]{"idle","work","low","done","happy","night","medal","thinking","entry","sleep","drag","land","stopped"};
   Action<int,string> verify=(state,name)=>{
    long token=0;int pose;
    AssertFrame(a.ActionName(state,0,out token,out pose)==name&&pose==poses[name]&&a.frames.Pose(name,-1)==pose,"default cell "+name);
    ExpectColor(a,state,0,Color.Red);ExpectColor(a,state,30,Color.Blue);
    AssertFrame(a.frames.Sample(name,100,token)==null,"one-shot "+name);
   };
   for(int i=0;i<states.Length;i++){
    if(names[i]=="stopped"){a.aborted=true;a.Treat(2,"",4);}
    verify(states[i],names[i]);
   }
   var ids=new[]{11,7,2,9,13,10,12,15,8,4,14};
   var actions=new[]{"tap_head","tap_curl","tap_horn","tap_ear","tap_left_cheek","tap_right_cheek","tap_hand","tap_laptop","tap_hold","tap_rapid","tap_wake"};
   for(int i=0;i<ids.Length;i++){
    a.Act(ids[i]);a.reactAt=0;verify(14,actions[i]);
   }
   AssertFrame(a.frames.Count==states.Length+ids.Length,"incomplete action set");
   Console.WriteLine("PASS 24 action mappings, full-frame boundaries and 7 fallback cells");
  }
 }
 static void TimedEvents(Dragon a){
  a.Act(11);a.reactAt=100;
  AssertFrame(a.State(1099)==14&&a.State(1100)!=14,"tap must end at trigger + 1000 ms");
  a.attached=a.follow=true;a.Arrive(5000);
  AssertFrame(a.State(6199)==11&&a.State(6200)!=11,"1200 ms entry lifetime");
  foreach(string key in new[]{"tap_rapid","tap_wake","land"}){
   int span=key=="land"?667:1200;
   AssertFrame(a.frames.InEvent(key,1,span-1,0,3000)&&!a.frames.InEvent(key,1,span,0,3000),"limit "+key);
  }
  a.Act(11);a.reactAt=9500;
  a.Parse("{\"timestamp\":\""+DateTime.UtcNow.ToString("o")+"\",\"type\":\"event_msg\",\"payload\":{\"type\":\"task_started\"}}");
  AssertFrame(a.State(9600)==10,"new task interrupts tap");
  a.active=false;a.doneAt=10000;
  AssertFrame(a.State(10000)==3,"done starts");
  AssertFrame(a.frames.Sample("done",10200,a.turnSerial)!=null,"done ready");
  AssertFrame(a.State(11999)==3&&a.State(12000)!=3,"done clock");
  a.frames.Sample("idle",14659,0);
  AssertFrame(a.State(14660)!=3,"done only once");
  a.GreetPet("hello");
  AssertFrame(a.State(a.clock.ElapsedMilliseconds)==4,"happy on greeting");
  a.Act(11);a.Collapse();a.Recall();
  AssertFrame(!a.collapsed&&a.State(a.clock.ElapsedMilliseconds)!=14,"collapse and recall cancel tap");
  Console.WriteLine("PASS manifest timed tap/entry, task interruption, done once and recall");
 }
 internal static void PrivateProbe(string root){
  SetProcessDPIAware();Application.EnableVisualStyles();
  var json=new System.Web.Script.Serialization.JavaScriptSerializer();
  var spec=json.Deserialize<dynamic>(File.ReadAllText(Path.Combine(root,"manifest.json")));
  var timer=Stopwatch.StartNew();
  var local=Directory.GetParent(root).Parent.Parent.FullName;
  var side=FramePlayer.Location(local,AppDomain.CurrentDomain.BaseDirectory,null);
  var source=String.Equals(root,side,StringComparison.OrdinalIgnoreCase)?side:FramePlayer.Location(local,AppDomain.CurrentDomain.BaseDirectory,root);
  Console.WriteLine("Private path route="+(source==side?"LocalAppData":"explicit"));
  using(var a=new Dragon(source)){
   Console.WriteLine("Startup including WinForms "+timer.ElapsedMilliseconds+"ms, clips="+a.frames.Count+" cache="+a.frames.Reserved);
   AssertFrame(a.frames.Reserved==0&&a.frames.Count==spec["clips"].Count,"cold catalog");
   var states=new[]{"idle","work","low","done","happy","night","","medal","","","thinking","entry","sleep","drag","","land"};
   int count=0;long maxSample=0;
   var times=new System.Collections.Generic.List<double>();
   foreach(string name in a.frames.Names){
    int state=Array.IndexOf(states,name);
    if(name=="stopped"){state=2;a.aborted=true;a.Treat(2,"",30);}
    if(name.StartsWith("tap_")){
     state=14;a.Act(Enumerable.Range(1,15).First(id=>ReactionName(id)==name));a.reactAt=0;
    }
    long token=0;int pose;
    AssertFrame(state>=0&&a.ActionName(state,0,out token,out pose)==name,"action "+name);
    timer.Restart();Bitmap frame;
    do{
     long start=timer.ElapsedTicks;
     frame=a.frames.Sample(name,0,token);
     maxSample=Math.Max(maxSample,timer.ElapsedTicks-start);
     if(frame==null)System.Threading.Thread.Sleep(2);
    }while(frame==null&&a.frames.Loading&&timer.ElapsedMilliseconds<15000);
    if(frame==null)frame=a.frames.Sample(name,0,token);
    AssertFrame(frame!=null,"cold "+name+" "+String.Join(",",a.frames.Warnings));
    long ms=0,load=timer.ElapsedMilliseconds;
    var variants=new System.Collections.Generic.HashSet<int>();
    foreach(var row in spec["clips"][name]["frames"]){
     var picture=a.frames.Sample(name,ms,token);
     AssertFrame(picture!=null,"unexpected fallback "+name);
       AssertFrame(picture.Size==frame.Size,"canvas changed within "+name);
     foreach(float dpi in new[]{1f,1.5f}){
      a.scale=dpi;
      timer.Restart();
      using(var b=CharacterSample(a,state,ms)){
       times.Add(timer.Elapsed.TotalMilliseconds);
       int hash=0;
       for(int y=7;y<a.Px(168);y+=9)for(int x=8;x<b.Width;x+=9)hash=unchecked(hash*31+b.GetPixel(x,y).ToArgb());
       if(dpi==1)variants.Add(hash);
       if(count==0||ms==0&&name=="tap_head")b.Save(name+"-"+b.Width+".png",ImageFormat.Png);
      }
     }
     count++;ms+=(int)row["ms"];
    }
    AssertFrame(variants.Count>1,"static "+name);
    AssertFrame((a.frames.Sample(name,ms,token)!=null)==(bool)spec["clips"][name]["loop"],"end "+name);
    Console.WriteLine(name+" ms="+ms+" load="+load+"ms variants="+variants.Count+" cache="+a.frames.Reserved);
    a.aborted=false;
   }
   // Exercise the same UI state and sample clock in real time, including cold latency.
   a.Collapse();
   AssertFrame(System.Threading.SpinWait.SpinUntil(()=>!a.frames.Loading,5000)&&a.frames.Reserved==0,"hidden cache");
   a.Recall();
   a.sample=-1;a.scale=1f;a.InterruptEvents();
   for(int run=0;run<2;run++){
    long first=-1;var seen=new System.Collections.Generic.HashSet<Bitmap>();
    a.volume=0;a.scale=run==0?1:1.5f;a.testPose=null;
    var point=new IntPtr((a.Px(52)<<16)|a.Px(88));
    var downMsg=Message.Create(a.Handle,513,new IntPtr(1),point);
    var upMsg=Message.Create(a.Handle,514,IntPtr.Zero,point);
    a.WndProc(ref downMsg);
    timer.Restart();a.WndProc(ref upMsg);
    AssertFrame(a.State(a.clock.ElapsedMilliseconds)==14&&a.reaction.At(0)==11,"actual head click");
    if(a.testPose!=null){first=timer.ElapsedMilliseconds;seen.Add(a.testPose);}
    else AssertFrame(a.waitingForPose,"legacy on mouse up");
    bool ended=false,saved=false;
    using(var loop=new ApplicationContext())
    using(var ui=new Timer{Interval=15}){
     ui.Tick+=(s,e)=>{
      long now=a.clock.ElapsedMilliseconds;
      if(a.State(now)!=14||timer.ElapsedMilliseconds>=6000){ended=timer.ElapsedMilliseconds<6000;ui.Stop();loop.ExitThread();return;}
      using(var rendered=a.Effects(now,now-a.reactAt)){
       if(!a.waitingForPose)Blit(a.Handle,rendered,a.anchor,0);
       if(!saved&&a.testPose!=null&&timer.ElapsedMilliseconds>=160){
        rendered.Save("click-"+run+".png",ImageFormat.Png);saved=true;
       }
      }
      var next=a.testPose;
      AssertFrame(next!=null||a.waitingForPose,"legacy flash");
      if(next!=null){if(first<0)first=timer.ElapsedMilliseconds;seen.Add(next);}
     };
     ui.Start();Application.Run(loop);
    }
    Console.WriteLine("WALL run="+run+" first_ms="+first+" end_ms="+timer.ElapsedMilliseconds+" visible="+seen.Count);
    AssertFrame(ended&&first>=0&&first<100&&timer.ElapsedMilliseconds>=1000&&timer.ElapsedMilliseconds<1100&&seen.Count>=18,"responsive gesture");
   }
   a.InterruptEvents();a.awake=a.clock.ElapsedMilliseconds;
   long resume=a.clock.ElapsedMilliseconds;
   using(var idle=CharacterSample(a,0,resume))AssertFrame(a.testPose!=null||a.waitingForPose,"legacy on return");
   AssertFrame(a.frames.Prepare("idle"),"return idle");
   using(var idle=CharacterSample(a,0,resume+200))idle.Save("resume.png",ImageFormat.Png);
   a.Act(4);var serial=a.reactionSerial;
   a.Act(11);AssertFrame(a.reactionSerial==serial+1&&a.State(a.reactAt)==14,"interrupt rapid");
   using(var head=CharacterSample(a,14,a.reactAt))AssertFrame(a.testPose==a.frames.Sample("tap_head",a.reactAt,a.reactionSerial),"warm restart wrong pose");
   times.Sort();
   AssertFrame(a.frames.Warnings.Count==0&&a.frames.Peak<=192L*1024*1024,"peak or fallback");
   Console.WriteLine("PASS frames="+count+" draws="+times.Count+" render_p95_ms="+times[times.Count*95/100].ToString("F2")+" max_cold_poll_ms="+(maxSample*1000d/Stopwatch.Frequency).ToString("F2")+" peak="+a.frames.Peak+" processPeak="+Process.GetCurrentProcess().PeakWorkingSet64);
  }
 }
 internal static void Probe(){
  SetProcessDPIAware();Application.EnableVisualStyles();
  string root=Path.Combine(Path.GetTempPath(),"silver-probe-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(root);
  try {
   Bitmap strip,tip;
   using(var a=new Dragon(root)){
    a.frames.ValidateAll();
    AssertFrame(a.frames.Count==0,"empty pack");
    foreach(float dpi in new[]{1f,1.5f}){
     a.scale=dpi;
     foreach(int state in new[]{0,1,2,3,4,5,7,10,11,12,13,14,15}){
      byte[] first;
      using(var b=CharacterSample(a,state,0))first=Pixels(b);
      foreach(int t in new[]{16,500,1984,3999,10000})
       using(var b=CharacterSample(a,state,t))AssertFrame(first.SequenceEqual(Pixels(b)),"static drift "+state);
     }
    }
    a.sample=1;
    var timer=Stopwatch.StartNew();
    for(int i=0;i<120;i++)using(var b=a.Effects(i*16,9000))AssertFrame(b.Size==a.PetSize,"status canvas");
    Console.WriteLine("PASS static 13 states x 2 scales. 120 UI frames: "+timer.ElapsedMilliseconds+"ms");
    strip=a.surface;
    a.speech="Test";
    tip=a.visibleBubble=a.MakeBubble(new Rectangle(0,0,1920,1080));
   }
   AssertFrame(Released(strip)&&Released(tip),"retained UI bitmaps after window disposal");
   Synthetic(root,"a.png",Color.Red);Synthetic(root,"b.png",Color.Blue);
   var clip=@"{'fallback':'idle','loop':true,'frames':[{'file':'a.png','ms':80},{'file':'b.png','ms':40}]}";
   string onceClip=clip.Replace("true","false");
   File.WriteAllText(Path.Combine(root,"manifest.json"),("{'version':1,'clips':{'work':"+clip+",'tap_head':"+onceClip+",'thinking':"+onceClip+"}}").Replace('\'','"'));
   using(var a=new Dragon(root)){
    a.frames.ValidateAll();
    a.scale=1;
    var preview=a.menu.Items["typingPreview"];
    preview.PerformClick();
    AssertFrame(a.typingPreview&&!a.active&&a.State(0)==1&&a.Strip=="试播中","typing menu starts without a turn");
    ExpectColor(a,a.State(0),0,Color.Red);
    ExpectColor(a,a.State(119),119,Color.Blue);
    AssertFrame(a.State(120)!=1&&!a.typingPreview&&!a.active&&a.turnSerial==0,"one loop without metrics changes");
    preview.PerformClick();
    ExpectColor(a,a.State(200),200,Color.Red);
    ExpectColor(a,a.State(280),280,Color.Blue);
    preview.PerformClick();
    ExpectColor(a,a.State(290),290,Color.Red);
    a.InterruptEvents();
    AssertFrame(!a.typingPreview,"cancel typing on interrupt");
    Console.WriteLine("PASS menu typing once, replay, interrupt, no synthetic task");
    ExpectColor(a,1,0,Color.Red);ExpectColor(a,1,80,Color.Blue);ExpectColor(a,1,120,Color.Red);
    a.Act(11);long t=a.reactAt;ExpectColor(a,14,t,Color.Red);ExpectColor(a,14,t+81,Color.Blue);
    a.Act(11);a.reactAt=t+82;ExpectColor(a,14,t+82,Color.Red);
    using(var once=CharacterSample(a,14,t+202))
    using(var idle=CharacterSample(a,0,t+202))AssertFrame(Pixels(once).SequenceEqual(Pixels(idle)),"once fallback");
    ExpectColor(a,1,t+300,Color.Red);
    Console.WriteLine("PASS render integration, timed work, tap replay, full-frame fallback");
    PreviewFrames(a,1f);PreviewFrames(a,1.5f);
    Console.WriteLine("PASS 100/150% synthetic full canvas, strip, two backgrounds and UI bitmap disposal");
    a.reactAt=-10000;
    Action<string> send=type=>a.Parse("{\"timestamp\":\""+DateTime.UtcNow.ToString("o")+"\",\"type\":\"event_msg\",\"payload\":{\"type\":\""+type+"\"}}");
    preview.PerformClick();
    send("task_started");
    AssertFrame(!a.typingPreview&&a.active,"real task wins over preview");
    ExpectColor(a,a.State(1000),1000,Color.Red);
    ExpectColor(a,a.State(1080),1080,Color.Blue);
    // Both rows can arrive in one poll. No intermediate draw changes the action name.
    preview.PerformClick();send("task_complete");
    AssertFrame(!a.typingPreview&&!a.active,"completion wins over preview");
    send("task_started");
    ExpectColor(a,a.State(1100),1100,Color.Red);
    Console.WriteLine("PASS new turn restarts thinking even without an intermediate paint");
   }
   ActionTable(root);
   string timed=onceClip.Replace(":80",":4418");
   File.WriteAllText(Path.Combine(root,"manifest.json"),("{'version':1,'clips':{'entry':"+timed+",'tap_rapid':"+timed+",'tap_wake':"+timed+",'land':"+timed+",'happy':"+timed+",'done':"+timed+",'tap_head':"+timed+"}}").Replace('\'','"'));
   using(var a=new Dragon(root)){a.frames.ValidateAll();TimedEvents(a);}
  } finally {Directory.Delete(root,true);}
 }
 static bool Released(Bitmap b){
  try{b.GetPixel(0,0);return false;}catch(ArgumentException){return true;}
 }
}
class TestAnim{[STAThread]static int Main(string[] args){
 try{if(args.Length==1)Dragon.PrivateProbe(args[0]);else Dragon.Probe();return 0;}catch(Exception e){Console.Error.WriteLine("FAIL "+e.Message);return 1;}
}}
