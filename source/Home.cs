using System;
using System.Diagnostics;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Linq;
using System.Media;
partial class Dragon{
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out RECT r);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int a,out RECT r,int sz);
 struct RECT{public int l,t,r,b;}
 IntPtr host;
 bool useCustom;
 bool follow=true,attached,flipPeek,leftSide,inside;
 long swapAt=-5000;
 long scan,track,nextTalk;
 double heightRatio=.55;
 Rectangle bounds;
 int mood,frequency=1,volume=2,petting,teas,cakes;
 static readonly int[] ZoomLevels={75,90,100,115,130};
 int zoom=100;
 bool timedGreeting=true;
 float UiScale{get{return scale*100f/zoom;}}
 void SetZoom(int percent){
  if(!ZoomLevels.Contains(percent)||percent==zoom)return;
  var area=Screen.FromPoint(anchor).WorkingArea;
  var prior=PetSize;
  float baseScale=UiScale;zoom=percent;scale=baseScale*zoom/100f;
  surfaceKey="";
  anchor.Offset((prior.Width-PetSize.Width)/2,prior.Height-PetSize.Height);
  anchor=global::Dock.Snap(anchor,PetSize,area,0);
  snapping=false;track=0;
  Bounds=new Rectangle(anchor,PetSize);
 }
 int Familiarity{get{return petting+teas+cakes;}}
 string MemoryFile{get{return Path.Combine(Path.GetDirectoryName(settings),"local-v10.txt");}}
 string HabitFile{get{return Path.Combine(Path.GetDirectoryName(settings),"interaction-style.txt");}}
 string habits="";
 int Style{get{
  return mood==0?InferredStyle():mood;
 }}
 int InferredStyle(){
  if(habits.Length<4)return teas>cakes&&teas>=petting&&Familiarity>=4?2:cakes>petting&&Familiarity>=4?3:1;
  // Ties go to the most recent interaction, independently of manual overrides.
  return habits.Reverse().GroupBy(c=>c).OrderByDescending(g=>g.Count()).First().Key-'0';
 }
 void Learn(Hit hit){
  int kind=hit==Hit.Pat||hit==Hit.Hand||hit==Hit.Wake?2:
   hit==Hit.Curl||hit==Hit.LeftCheek||hit==Hit.RightCheek?3:
   hit==Hit.Rapid||hit==Hit.Laptop||hit==Hit.Horn?4:1;
  habits+=kind.ToString();if(habits.Length>24)habits=habits.Substring(habits.Length-24);
 }
 string[] styles={"自动","软萌黏人","温柔治愈","活泼调皮","傲娇助手"};
 void Restore(){
  try{var lines=File.ReadAllLines(File.Exists(MemoryFile)?MemoryFile:Path.Combine(Path.GetDirectoryName(settings),"local-v9.txt")).ToArray();
   var a=lines.Take(9).Select(int.Parse).ToArray();
   if(a.Length!=9||a.Any(x=>x<0)||a[1]>4||a[2]>3||a[3]>5||a[4]>100)return;

   follow=a[0]==1;mood=a[1];frequency=a[2];volume=a[3];heightRatio=a[4]*.01;petting=a[5];teas=a[6];cakes=a[7];useCustom=a[8]==1;
   int percent;
   if(lines.Length>9&&int.TryParse(lines[9],out percent))SetZoom(percent);
   timedGreeting=lines.Length>10?lines[10]=="1":frequency>0;
   if(File.Exists(HabitFile)){
    string recent=File.ReadAllText(HabitFile);
    if(recent.Length<=24&&recent.All(c=>c>='1'&&c<='4'))habits=recent;
   }
  }catch(Exception){}
 }
 void Remember(int k){
  if(k==0)petting++;if(k==1)teas++;if(k==2)cakes++;
  try{Directory.CreateDirectory(Path.GetDirectoryName(settings));File.WriteAllLines(MemoryFile,new[]{follow?1:0,mood,frequency,volume,(int)Math.Round(heightRatio*100),petting,teas,cakes,useCustom?1:0,zoom,timedGreeting?1:0}.Select(i=>i.ToString()));File.WriteAllText(HabitFile,habits);}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
 string Pick(params string[] lines){var l=lines.Where(x=>x!=lastSaid).ToArray();return lastSaid=l.Length>0?l[rng.Next(l.Length)]:lines[0];}
 string Personality(bool idle){
  switch(Style){
   case 2:return idle?Pick("你慢慢来，我陪你。","肩膀放松一点，喝口水吧。","今天也辛苦啦。"):Pick("手给我，帮你暖一暖。","嗯，我在听呢。","累了就靠一会儿吧。");
   case 3:return idle?Pick("猜猜我藏了几颗草莓？","呆毛雷达，一切正常！","我去窗口那边巡逻啦。"):Pick("叮！抓到一只摸龙的人！","摸一下，赠送好运一整天。","交换！现在轮到我摸你啦。");
   case 4:return idle?Pick("我可没偷懒，一直在值班。","顺便提醒你，水要凉了。","没等你啦，刚好路过。"):Pick("才没在等你摸头呢。","只准再摸一下，听到没？","哼，手法倒是进步了。");
   default:return idle?Pick("我在这里，给你留了点位置。","偷偷冒个头，想你啦。","今天也可以贴着你吗？"):Pick(normal);
  }
 }
 [StructLayout(LayoutKind.Sequential)]struct InputTick{public uint size,tick;}
 [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref InputTick info);
 bool RecentlyActive(){
  var i=new InputTick{size=8};
  return GetLastInputInfo(ref i)&&unchecked((uint)Environment.TickCount-i.tick)<90000;
 }
 bool CanTalk(long now,bool inUse){
  return frequency>0&&!Busy&&inUse&&!menu.Visible&&!details.DropDown.Visible&&!drag&&
   (prefs==null||prefs.IsDisposed)&&now-began>30000&&pendingAlert==""&&!Special&&!limits.Low;
 }
 delegate bool WindowVisitor(IntPtr window,IntPtr data);
 [DllImport("user32.dll")] static extern bool EnumWindows(WindowVisitor visitor,IntPtr data);
 IntPtr UniqueHost(){
  var ids=new System.Collections.Generic.HashSet<int>();
  foreach(string name in new[]{"ChatGPT","Codex"})foreach(var p in Process.GetProcessesByName(name))using(p){
   try{if(p.SessionId==localSession&&p.MainModule.FileName.IndexOf("OpenAI.Codex",StringComparison.OrdinalIgnoreCase)>=0)ids.Add(p.Id);}
   catch(Exception){}
  }
  int count=0;IntPtr onlyHost=IntPtr.Zero;
  bool ok=EnumWindows(delegate(IntPtr h,IntPtr data){
   int pid;GetWindowThreadProcessId(h,out pid);RECT r;
   if(ids.Contains(pid)&&IsWindowVisible(h)&&GetWindowRect(h,out r)&&(IsIconic(h)||r.r-r.l>340&&r.b-r.t>240)){count++;onlyHost=h;}
   return true;
  },IntPtr.Zero);
  return ok&&count==1?onlyHost:IntPtr.Zero;
 }
 bool hadHost;
 void ChooseHost(IntPtr foreground,bool remembered,IntPtr initial){
  // Only bootstrap from a background window once. Never pick a sibling on focus loss.
  if(foreground!=IntPtr.Zero)host=foreground;
  else if(!remembered)host=hadHost?IntPtr.Zero:initial;
  if(host!=IntPtr.Zero)hadHost=true;
 }
 void FindHost(){
#if SILVER_TEST
  host=IntPtr.Zero;
#else
  IntPtr fg=GetForegroundWindow(),candidate=IntPtr.Zero;
  int pid,previous;GetWindowThreadProcessId(fg,out pid);GetWindowThreadProcessId(host,out previous);
  bool remembered=false;
  foreach(string name in new[]{"ChatGPT","Codex"})foreach(var p in Process.GetProcessesByName(name))using(p){
   try{
    if(p.SessionId!=localSession||p.MainModule.FileName.IndexOf("OpenAI.Codex",StringComparison.OrdinalIgnoreCase)<0)continue;
    RECT r;
    if(pid==p.Id&&IsWindowVisible(fg)&&!IsIconic(fg)&&GetWindowRect(fg,out r)&&r.r-r.l>340&&r.b-r.t>240){
     ChooseHost(fg,false,IntPtr.Zero);return;
    }
    if(previous==p.Id)remembered=true;
    var h=p.MainWindowHandle;
    if(h!=IntPtr.Zero&&IsWindowVisible(h)&&!IsIconic(h)&&candidate==IntPtr.Zero)candidate=h;
   }catch(Exception){}
  }
  ChooseHost(IntPtr.Zero,remembered,candidate);
#endif
 }
 [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,System.Text.StringBuilder name,int count);
 bool DesktopWindow(IntPtr h){
  var name=new System.Text.StringBuilder(100);GetClassName(h,name,100);return name.ToString()=="WorkerW"||name.ToString()=="Progman";
 }
 long fullCheck;bool fullscreen;
 static bool ChooseSide(bool current,int left,int right,int width){
  if(left>=width&&right<width)return true;
  if(right>=width&&left<width)return false;
  return current;
 }
 bool Home(long now){
  if(drag||menu.Visible||details.DropDown.Visible||snapping)return true;
  if(now>=fullCheck){
   fullCheck=now+380;var fg=GetForegroundWindow();
   away=!Foreground();movieScreen=Screen.FromHandle(fg).Bounds;
   fullscreen=away&&IsMovie(fg,movieScreen);
  }
  if(!follow){Unpark();return true;}
  if(now>=scan){FindHost();scan=now+950;}
  if(host!=IntPtr.Zero&&(IsIconic(host)||!IsWindowVisible(host))){
   Unpark();attached=false;return !only;
  }
  var homeScreen=Screen.FromRectangle(new Rectangle(parked?returnPoint:anchor,PetSize));
  if(!only&&fullscreen&&homeScreen.Bounds==movieScreen&&
     (host==IntPtr.Zero||Screen.FromHandle(host).Bounds==movieScreen)){
   if(!parked)Park(homeScreen.WorkingArea);
   return true;
  }
  Unpark();
  if(host==IntPtr.Zero){attached=false;return !only;}
  if(now<track)return true;track=now+32;
  RECT r;if(DwmGetWindowAttribute(host,9,out r,16)!=0&&!GetWindowRect(host,out r))return true;
  bounds=Rectangle.FromLTRB(r.l,r.t,r.r,r.b);
  var screen=Screen.FromHandle(host).WorkingArea;int w=PetSize.Width,h=PetSize.Height;
  int l=r.l-screen.Left,b=screen.Right-r.r;
  bool old=leftSide;
  leftSide=ChooseSide(leftSide,l,b,w);
  bool wasInside=inside;inside=(leftSide?l:b)<w;
  int x=leftSide?(inside?r.l:r.l-w):(inside?r.r-w:r.r);
  int y=r.t+(int)(Math.Max(0,bounds.Height-h)*heightRatio);
  flipPeek=leftSide!=inside;
  var target=global::Dock.Snap(new Point(x,y),PetSize,screen,0);
  if(!attached||old!=leftSide||inside!=wasInside){
   anchor=target;
   Arrive(now);
   if(attached)swapAt=now;
  }
  attached=true;anchor=target;
  if(new Rectangle(anchor,PetSize).Contains(Cursor.Position))hover=now;
  return true;
 }
 bool TryAttach(){
  FindHost();RECT r;
  if(host==IntPtr.Zero||IsIconic(host)||!IsWindowVisible(host)||
     Screen.FromHandle(host).Bounds!=Screen.FromRectangle(new Rectangle(anchor,PetSize)).Bounds||
     DwmGetWindowAttribute(host,9,out r,16)!=0)return false;
  int w=PetSize.Width,h=PetSize.Height;
  if(anchor.Y+h/2<r.t||anchor.Y+h/2>r.b)return false;
  int dl=Math.Min(Math.Abs(anchor.X+w-r.l),Math.Abs(anchor.X-r.l));
  int dr=Math.Min(Math.Abs(anchor.X-r.r),Math.Abs(anchor.X+w-r.r));
  if(Math.Min(dl,dr)>Px(20))return false;
  leftSide=dl<dr;follow=true;attached=false;track=scan=0;
  heightRatio=Math.Min(1,Math.Max(0,(anchor.Y-r.t)/(double)Math.Max(1,r.b-r.t-h)));
  Remember(-1);Save();return true;
 }
 void Drop(){
  if(follow&&(!attached||Screen.FromRectangle(new Rectangle(anchor,PetSize)).Bounds!=Screen.FromRectangle(new Rectangle(initial,PetSize)).Bounds)){
   follow=attached=only=false;Remember(-1);
  }
  if(follow&&attached){
   if(Math.Abs(anchor.X-initial.X)>Px(75)){follow=false;attached=false;only=false;}
   else {
    heightRatio=Math.Min(1,Math.Max(0,(anchor.Y-bounds.Top)/(double)Math.Max(1,bounds.Height-PetSize.Height)));
    if(Math.Abs(anchor.X-initial.X)>Px(24))Arrive(clock.ElapsedMilliseconds);
   }
   Remember(-1);Save();if(follow)return;
  }
  if(!follow&&TryAttach())return;
  SnapTo(global::Dock.Snap(anchor,PetSize,Screen.FromRectangle(new Rectangle(anchor,PetSize)).WorkingArea,Px(38)));
 }
}

