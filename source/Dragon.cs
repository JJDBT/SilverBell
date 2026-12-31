using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Reflection;
partial class Dragon {
 [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dc,ref Point p,ref Size size,IntPtr source,ref Point origin,int key,ref int blend,int flags);
 [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
 Bitmap sheet=new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("pet.png"));
 Timer pulse=new Timer();
 ContextMenuStrip menu=new ContextMenuStrip();
 bool moved,only;
 static string launchMode="手动启动";

 DateTime celebrate;
 Point anchor,down,initial;
 float scale;
 string settings=Path.Combine(dataFolder,"position.txt");
 static Color Col(string hex){return ColorTranslator.FromHtml("#"+hex);}
 static void Box(Graphics g,int x,int y,int w,int h,int r,string color){
 using(var path=new GraphicsPath()){
 int d=2*r;
 path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);
 path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);path.CloseFigure();
 using(var b=new SolidBrush(Col(color)))g.FillPath(b,path);
 }}
 static void TextAt(Graphics g,string text,int x,int y,int w,int h,int sz,string color,bool bold){
 using(var f=new Font("Microsoft YaHei UI",sz,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
 using(var b=new SolidBrush(Col(color)))
 using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
 g.DrawString(text,f,b,new RectangleF(x,y,w,h),fmt);
 }
 int Px(int n){return (int)Math.Round(n*scale);}
 string StatusText(){
 if(aborted)return "任务已中止";if((executing||waitingTool)&&Busy)return "正在执行工具";
 if(Busy)return "正在处理任务";
 if(active)return "等候新的进度";
 if(eventTime!=DateTime.MinValue)return "这一轮已结束";
 return "等你开始新任务";
 }
 bool Busy{get{return active&&(DateTime.UtcNow-(activity>start?activity:start)).TotalMinutes<60;}}
 int sample=-1;
 int Face {get{return State(clock.ElapsedMilliseconds);}}
 Size PetSize{get{return new Size(Px(180),Px(198));}}
 Bitmap PaintPet(){
 var b=new Bitmap(PetSize.Width,PetSize.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
 using(var g=Graphics.FromImage(b)){
 g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
 g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
 g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
 Box(g,16,168,148,28,14,"E1DAF6");Box(g,17,169,146,26,13,unread?(aborted?"694252":"215755"):"352E50");
 TextAt(g,Strip,18,169,80,25,unread?13:11,unread?(aborted?"FFE2E8":"B8FFDF"):"BEEBFF",true);
 using(var pen=new Pen(Col("726589"),1.8f)){
 g.DrawEllipse(pen,101,177,10,10);
 if(cap>0){pen.Color=Col("E4CDFF");g.DrawArc(pen,101,177,10,10,-90,(float)Math.Min(360,360d*used/cap));}}
 TextAt(g,ContextPct,112,169,48,25,12,"F3E7FF",true);
 }return b;
 }
 bool Foreground(){
 int id;GetWindowThreadProcessId(GetForegroundWindow(),out id);
 try{using(var p=Process.GetProcessById(id))return p.ProcessName=="ChatGPT"||p.ProcessName=="Codex"||p.ProcessName=="DragonDock";}
 catch(ArgumentException){return false;}catch(System.ComponentModel.Win32Exception){return false;}
 }
 void Poll(){
 try{
#if !SILVER_TEST
  if(UniqueHost()==IntPtr.Zero){Follow("");return;}
#endif
  Follow(SelectedChat.Read(Path.Combine(Path.GetDirectoryName(root),".codex-global-state.sqlite")));
 }
 catch(IOException){Follow(null);}catch(UnauthorizedAccessException){Follow(null);}
 }
 void Save(){
 try{Directory.CreateDirectory(Path.GetDirectoryName(settings));File.WriteAllText(settings,anchor.X+","+anchor.Y+","+(only?"1":"0"));}
 catch(IOException){}catch(UnauthorizedAccessException){}
 }
#if SILVER_TEST
 Dragon():this(Path.GetFullPath("test-only/no-assets")){}
#else
 Dragon():this(FramePlayer.Location(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
  AppDomain.CurrentDomain.BaseDirectory,Environment.GetEnvironmentVariable("SILVERBELL_ANIMATIONS"))){}
#endif
 Dragon(string animationRoot){
 frames=new FramePlayer(animationRoot);
 Disposed+=(s,e)=>{
  pulse.Dispose();frames.Dispose();sheet.Dispose();bonus.Dispose();
  if(surface!=null)surface.Dispose();
  if(visibleBubble!=null)visibleBubble.Dispose();
  balloon.Dispose();if(bell!=null)bell.Dispose();
 };
 foreach(string warning in frames.Warnings)Trace.TraceWarning("SilverBell animation: "+warning);
 LoadProfile();Text="银铃 · DragonDock";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;
 using(var g=CreateGraphics())scale=Math.Max(1,g.DpiX/96f);
 var a=Screen.PrimaryScreen.WorkingArea;
 anchor=new Point(a.Right-PetSize.Width,a.Top+(int)(a.Height*.58));
 try{if(File.Exists(settings)){var v=File.ReadAllText(settings).Split(',');int x,y;if(v.Length==3&&int.TryParse(v[0],out x)&&int.TryParse(v[1],out y)){anchor=new Point(x,y);only=v[2]=="1";}}}
 catch(IOException){}catch(UnauthorizedAccessException){}
 anchor=global::Dock.Snap(anchor,PetSize,Screen.FromPoint(anchor).WorkingArea,0);
 Bounds=new Rectangle(anchor,PetSize);
 
 
 MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left)Press(e);};
 MouseMove+=(s,e)=>{if(!drag){Cursor=e.Y>=Px(168)?Cursors.Hand:Cursors.Default;return;}var p=PointToScreen(e.Location);int dx=p.X-down.X,dy=p.Y-down.Y;
 if(!moved&&Math.Max(Math.Abs(dx),Math.Abs(dy))<Px(6))return;
 if(!moved)Lift();moved=true;anchor=new Point(initial.X+dx,initial.Y+dy);Display();};
 MouseUp+=(s,e)=>{if(!drag||e.Button!=MouseButtons.Left)return;drag=false;Capture=false;if(!moved)Tap();else Land();Display();};
 MouseCaptureChanged+=(s,e)=>{if(drag&&!Capture){drag=false;if(moved)Land();}};
 Studio();
 pulse.Tick+=(s,e)=>Step();
 }
 [STAThread] static void Main(string[] args){
 LocalBridge.SetHome();
 if(args.Length==1&&args[0]=="--mcp"){LocalBridge.Run();return;}
 SetProcessDPIAware();Application.EnableVisualStyles();
 string op=args.Length==0?"--together":args[0];
 bool activation=op=="--codex-open";
 if(activation){if(!WaitForActivation())return;op="--session";}
 launchMode=activation?"跟随 Codex":op=="--session"?"插件唤起":op=="--together"?"联合启动":"手动启动";
 bool autoEntry=op=="--session"||op=="--together";
 if(op=="--together"){if(!LocalBridge.OpenTogether())return;op="--show";}
 if(!activation&&!HandleEntry(op))return;
#if SILVER_HOST_TEST
 string instance=Label+"instance";
#else
 string instance=@"Local\DragonDock-v1";
#endif
 bool first;using(var mutex=new System.Threading.Mutex(true,instance,out first)){
 if(!first&&op!="--preview")return;
 using(var app=new Dragon()){
 if(autoEntry)app.PrepareEntrance();
 if(args.Length==1&&args[0]=="--preview"){
 app.frames.Prepare("work");app.sample=1;app.active=true;app.start=DateTime.UtcNow;app.note="正在检查任务进度和额度提示，稍后会把结果告诉你。";app.speed=32.5;app.used=28000;app.cap=100000;app.limits.shortTerm.pct=82;app.limits.weekly.pct=64;app.last=DateTime.Today.AddHours(12);
 using(var b=app.Effects(0,9999))b.Save("preview.png",System.Drawing.Imaging.ImageFormat.Png);return;}
#if SILVER_HOST_TEST
 if(!File.Exists(Path.Combine(Environment.GetEnvironmentVariable("CODEX_HOME"),"render"))){
  app.StartControl(false);
  string marker=Path.Combine(Environment.GetEnvironmentVariable("CODEX_HOME"),"shown");
  string pid=Process.GetCurrentProcess().Id.ToString();
  app.pulse.Dispose();app.pulse=new Timer();
  app.pulse.Interval=50;
  bool displayed=false;
  app.pulse.Tick+=(s,e)=>{
   bool show=app.ControlTick(app.clock.ElapsedMilliseconds);
   if(show&&!displayed){
    File.WriteAllText(marker+"-"+pid,pid);
    File.WriteAllText(marker,pid);
   }
   if(displayed&&!show)File.WriteAllText(marker+".hidden",pid);
   displayed=show;
  };
  app.pulse.Start();
  try{Application.Run();}finally{LocalBridge.Detached();}
  return;
 }
#endif
 app.StartControl(op=="--settings");app.pulse.Interval=40;
 if(op=="--bell")app.Collapse();
 app.Step();app.pulse.Start();

 try{Application.Run();}finally{LocalBridge.Detached();}}
 }}
}














