using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Windows.Forms;
using System.Web.Script.Serialization;
partial class Dragon {
 static readonly string[] Levels={"初相识","好朋友","默契搭档","知心搭档","心有灵犀","并肩同行","长久相伴","星河挚友","岁月知己"};
 static readonly string[] Letters={
  "初见那天我有点紧张，假装一直在看屏幕。其实我在等你先打招呼。",
  "后来我发现，你只要伸手碰碰我的角，就会看见我脸红。这个秘密只告诉你。",
  "我已经认得你敲键盘的节奏了。你停下来想事情的时候，我会把声音放轻一点。",
  "每次任务结束，我最喜欢的那一小段时间，是等你回来看看结果。",
  "有时候你只来一会儿就走了。我也喜欢这样，打个招呼就够啦。",
  "还记得我们第一次击掌吗？以后遇到难题，手伸过来，我分一半勇气给你。",
  "一起做过的那些小事，单独看都很普通。排成一行，原来我们已经走了这么远。",
  "偶尔离开几天也没关系。你回来时，窗边这个老位置还给你留着。",
  "如果把每天的铃声都连起来，大概已经是一首很长很长的歌了。"};
 BondBook book=new BondBook();
 string Bond{get{return Levels[book.Level()];}}
 string BookPath{get{return Path.Combine(Path.GetDirectoryName(settings),"companionship.json");}}
 string saveIssue="",invitation="";
 long inviteUntil,activeMs,lastBeat;
 bool milestone;
 Form journal;
 void LoadBook(){
  book=new BondBook{Points=Familiarity};
  foreach(string path in new[]{BookPath,BookPath+".bak"}){
   if(!File.Exists(path))continue;
   try{
    var b=new JavaScriptSerializer().Deserialize<BondBook>(File.ReadAllText(path));
    if(b!=null&&b.History!=null&&b.Points>=0&&b.Melody>=0&&b.Melody<3&&b.Memo!=null&&b.History.Values.All(v=>v!=null)){book=b;return;}
   }catch(Exception){}
   saveIssue="上次记录无法读取，已尝试恢复。";
  }
 }
 bool SaveBook(){
  try{
   var path=BookPath;Directory.CreateDirectory(Path.GetDirectoryName(path));
   File.WriteAllText(path+".tmp",new JavaScriptSerializer().Serialize(book));
   if(File.Exists(path))File.Replace(path+".tmp",path,path+".bak");else File.Move(path+".tmp",path);
   saveIssue="";return true;
  }catch(IOException){}catch(UnauthorizedAccessException){}
  saveIssue="未能保存，请检查本机存储空间。";return false;
 }
 void ResetBook(){
  book=new BondBook{Melody=book.Melody};activeMs=inviteUntil=0;milestone=false;
  SaveBook();
  try{File.Delete(BookPath+".bak");}catch(IOException){}catch(UnauthorizedAccessException){}
  if(journal!=null)journal.Close();
 }
 void Grow(string kind,int part){
  int old=book.Level();
  var today=DateTime.Today;
  if(kind=="visit"){if(book.Visit(today)==0)return;}
  else book.Add(today,kind,part);
  if(old<book.Level())milestone=true;
  SaveBook();if(refreshJournal!=null)refreshJournal();
 }
 string Welcome(DateTime now){
  DateTime lastDay;
  if(DateTime.TryParseExact(book.Yesterday,"yyyyMMdd",CultureInfo.InvariantCulture,DateTimeStyles.None,out lastDay)){
   var prior=book.Day(lastDay);
   if((now.Date-lastDay).Days>1)return "好久不见！你的座位我一直留着呢。";
   if(prior.Turns>0)return "昨天一起收尾了 "+prior.Turns+" 轮。今天先从哪件小事开始？";
  }
  if(book.Days==1&&Familiarity>0)return "以前的 "+Familiarity+" 次互动我都记着。今天开始一起写手账吧！";
  return now.Hour<11?"早呀，今天的第一声铃响送给你。":now.Hour<18?"来啦！今天想一起弄点什么？":"晚上好，今天也有个位置留给我呀。";
 }
 string Spark(DateTime now){
  var today=book.Day(now);int choice=rng.Next(7);
  invitation="";inviteUntil=0;
  if(choice<=1){
   invitation=choice==0?"hand":"head";inviteUntil=clock.ElapsedMilliseconds+20000;
   return choice==0?"来，碰一下我的手，交换一点好运？":"今天的摸头名额还在，想试试吗？";
  }
  if(choice==2&&today.Turns>0)return "今天一起做完 "+today.Turns+" 轮了。要不要把下一步留在手账里？";
  if(choice==3&&today.Minutes>=15)return "都一起忙了 "+today.Minutes+" 分钟啦，陪我望一会儿远处吧。";
  if(choice==4&&book.Level()>=2)return Pick("我认得你的脚步声啦，一打开窗口就知道是你。","窗边的老位置，还是挨着你最舒服。","哪怕今天只写一行，我也想和你一起写。");
  if(choice==5&&habits.Length>=4)return new[]{"","你总爱摸我的头，呆毛都快认得你了。","今天也要牵一下手吗？","我的脸颊才不是解压按钮呢。","这回先说好，碰角角要轻一点。"}[InferredStyle()];
  return Late?Pick("夜深啦，我陪你慢慢收尾。","看了这么久屏幕，眨眨眼呀。"):Personality(true);
 }
 bool TimedHello(DateTime current,long now){
  long slot=GreetingClock.Due(current,book.LastGreetingSlot,timedGreeting,!Busy&&!Special&&!limits.Low);
  if(slot==0)return false;
  string line=current.Hour==9?Pick("早呀，今天先挑一件想做的小事吧。","早安！窗边的位置我占好啦。"):
    current.Hour==12?Pick("到午饭时间啦，今天吃点什么？","中午好！先去吃饭吧，我替你守一会儿。"):
    Pick("晚上好，今天最满意的是哪一件事呀？","九点啦，伸个懒腰再继续吧。");
  book.LastGreetingSlot=slot;book.Greeting=BondBook.Key(current);SaveBook();
  nextTalk=now+new[]{0,38,18,7}[frequency]*60000L;
  awake=now;Say(NameForYou+line);Sound(11);return true;
 }
 void Chatter(long now){
  long dt=Math.Min(1500,Math.Max(0,now-lastBeat));lastBeat=now;
  bool here=Visible&&!away&&RecentlyActive()&&Foreground();
  if(Busy)awake=hover=now;
  if(!here)return;
  var current=DateTime.Now;var key=BondBook.Key(current);
  if(now>3500&&String.CompareOrdinal(key,book.Last)>0)Grow("visit",0);
  if(Busy){
   activeMs+=dt;
   if(activeMs>=60000){activeMs-=60000;Grow("minute",0);}
   return;
  }
  if(!Visible||drag||menu.Visible||details.DropDown.Visible||pendingAlert!=""||unread&&now-began<15000||
     prefs!=null&&!prefs.IsDisposed||journal!=null&&!journal.IsDisposed||now-began<life+800||now<5000)return;
  if(book.Memo!=""&&String.CompareOrdinal(book.MemoDate,key)<0){
   awake=now;Say("你留给今天的话："+book.Memo);book.MemoDate=key;book.Memo="";SaveBook();nextTalk=now+180000;return;
  }
  if((began<0||now-began>30000)&&TimedHello(current,now))return;
  if(frequency==0||Special||limits.Low)return;
  bool hello=book.Greeting!=key;
  if(!hello&&nextTalk==0){nextTalk=now+new[]{0,38,18,7}[frequency]*60000L;return;}
  if(!hello&&(now<nextTalk||!CanTalk(now,true)))return;
  string line=hello?Welcome(current):Spark(current);
  if(hello&&book.Days>1)line=Season("return",line);
  if(!hello&&String.IsNullOrEmpty(invitation))line=Season("idle",line);
  if(!hello&&line==book.LastLine){invitation="";line=Personality(true);}
  if(milestone){line="我们是「"+Bond+"」啦！我在手账里留了封信。";milestone=false;invitation="";}
  book.Greeting=key;book.LastLine=pack!=null&&pack.Lines.Values.Any(a=>a.Contains(line))?"":line;SaveBook();
  awake=now;nextTalk=now+new[]{0,38,18,7}[frequency]*60000L+rng.Next(30000);
  Say(NameForYou+line);if(!Late)Sound(11);

 }
}
