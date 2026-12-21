using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
partial class Dragon {
 void CheckPreferences(){
  settings=Path.GetFullPath("test-only/preferences/position.txt");Directory.CreateDirectory(Path.GetDirectoryName(settings));
  volume=0;scale=1.5f;zoom=100;sample=10;originals.Clear();surfaceKey="";
  foreach(int percent in ZoomLevels){
   SetZoom(percent);
   using(var b=Effects(540,5000)){
    Require(b.Size==PetSize&&b.Width==(int)Math.Round(270*percent/100d),"zoom "+percent);
    b.Save("zoom"+percent+".png",System.Drawing.Imaging.ImageFormat.Png);
   }
   Require(Zone(Px(80)/scale,Px(50)/scale,false)==Hit.Head,"scaled tap");
  }
  timedGreeting=false;Remember(-1);SetZoom(100);timedGreeting=true;Restore();
  Require(zoom==130&&!timedGreeting,"settings restored");SetZoom(100);
  book=new BondBook{LocalOnly=true};active=false;limits=new Limits();bonusEnd=DateTime.MinValue;
  nickname="";var noon=new DateTime(2026,1,2,12,30,0);
  Require(!TimedHello(noon,60000),"greeting off");timedGreeting=true;
  active=true;activity=DateTime.UtcNow;Require(!TimedHello(noon,60000),"busy suppresses greeting");
  active=false;Show();Application.DoEvents();
  Require(TimedHello(noon,61000)&&speech.Contains("午"),"noon greeting");
  began-=500;SpeechTick();Require(balloon.Visible&&visibleBubble!=null,"greeting bubble");
  visibleBubble.Save("greeting.png",System.Drawing.Imaging.ImageFormat.Png);
  LoadBook();Require(!TimedHello(noon,62000),"no repeat after reload");
  foreach(var item in LocalEggs){
   var seen=new System.Collections.Generic.HashSet<string>();
   for(int i=0;i<80;i++){var line=Season(item.Key,"");if(line!="")seen.Add(line);}
   Require(item.Value.All(seen.Contains),"egg deck "+item.Key);
  }
  sample=0;useCustom=false;taps=0;reactAt=-10000;
  for(int i=0;i<32&&!LocalEggs["head"].Contains(speech);i++){
   taps=0;ClickAt(88,52);
  }
  Require(LocalEggs["head"].Contains(speech),"real tap egg");
  began-=500;SpeechTick();visibleBubble.Save("egg.png",System.Drawing.Imaging.ImageFormat.Png);
  balloon.Hide();Hide();Console.WriteLine("PASS zoom, persistence, real tap egg, 60 lines, greeting bubble and busy suppression");
 }
 void CheckBond(){
  Require(!typeof(Dragon).Assembly.GetReferencedAssemblies().Any(a=>a.Name=="System.Speech"),"speech removed");
  Require(LocalEggs.Values.Sum(a=>a.Length)==60,"built-in eggs");
  Require(CliArgs(false).Contains("memories.use_memories=false")&&!CliArgs(true).Contains("memories.use_memories=false"),"consent boundaries");
  var date=new DateTime(2026,1,1);
  var b=new BondBook{Points=184};
  Require(b.Level()==3&&b.Visit(date)==2&&b.Visit(date)==0,"legacy and visit");
  for(int i=0;i<120;i++){
   b.Add(date,"touch",i%11);b.Add(date,"turn");b.Add(date,"minute");
  }
  Require(b.Day(date).Points==17&&b.Points==201&&b.Day(date).Touches==120,"daily max");
  Require(b.Visit(date.AddDays(-2))==0&&b.Visit(date.AddDays(7))==2&&b.Days==2,"date rollback and absence");
  for(int i=8;i<=111;i++)b.Visit(date.AddDays(i));
  Require(b.History.Count==90&&b.Days==106,"history");
  for(int i=0;i<BondBook.Goals.Length;i++){b.Points=BondBook.Goals[i];Require(b.Level()==i,"levels "+i);}
  var backup=settings;settings=Path.GetFullPath("test-only/journal/position.txt");book=new BondBook{Points=184};
  for(int j=6;j>=0;j--)if(j!=4){
   var t=DateTime.Today.AddDays(-j);book.Visit(t);
   for(int k=0;k<j+2;k++)book.Add(t,"touch",k);
   for(int k=0;k<j+1;k++)book.Add(t,"turn");
   for(int k=0;k<16+j;k++)book.Add(t,"minute");
  }
  book.Memo="明天记得看一下昨天的测试结果。";book.MemoDate=BondBook.Key(DateTime.Now);
  int pts=book.Points;
  Require(SaveBook(),"save");book=null;LoadBook();Require(book.Points==pts&&book.Memo.StartsWith("明天"),"reload");
  var originalScale=scale;
  foreach(float factor in new[]{1f,1.5f}){
   scale=factor;
   menu.Show(new Point(20,30));Application.DoEvents();menu.Items["journal"].PerformClick();menu.Close();Application.DoEvents();
   Require(journal.Visible,"open journal");
   if(scale==1f){
    var memo=journal.Controls.OfType<TextBox>().Single();
    var letters=journal.Controls.OfType<ComboBox>().OrderByDescending(c=>c.Width).First();
    string before=memo.Text;memo.Text="草稿";memo.SelectionStart=1;
    var prior=book.Points;int selectedIndex=letters.SelectedIndex;
    int full=0,partialPaint=0;
    journal.Invalidated+=(s,e)=>{if(e.InvalidRect==journal.ClientRectangle)full++;else if(e.InvalidRect.Height>0&&e.InvalidRect.Bottom<=300)partialPaint++;};
    var idle=System.Diagnostics.Stopwatch.StartNew();
    while(idle.ElapsedMilliseconds<2250){Application.DoEvents();System.Threading.Thread.Sleep(10);}
    Require(full==0,"no periodic full journal redraw");
    book.Points=BondBook.Goals[book.Level()+1];refreshJournal();Application.DoEvents();
    Require(full==0&&partialPaint>0&&letters.Items.Count==book.Level()+1,"partial journal redraw and unlock");
    Require(letters.SelectedIndex==selectedIndex&&memo.Text=="草稿"&&memo.SelectionStart==1,"preserve journal draft");
    Console.WriteLine("PASS journal idle, partial redraw, letter unlock and draft");
    book.Points=prior;memo.Text=before;
   }
   if(scale==1.5f){
    var timer=new System.Windows.Forms.Timer{Interval=220};
    timer.Tick+=(sender,args)=>{timer.Stop();var dialog=Application.OpenForms["capsule"];Require(dialog!=null,"capsule dialog");Snap(dialog,"capsule");dialog.Close();};
    timer.Start();((Button)journal.Controls["surprises"]).PerformClick();timer.Dispose();
   }
   Snap(journal,scale==1?"journal":"journal150");journal.Close();
  }
  scale=originalScale;
  for(int k=0;k<3;k++){
   var wave=Notes(10,k,2);File.WriteAllBytes("tone"+k+".wav",wave);
   Require(BitConverter.ToInt32(wave,40)==wave.Length-44&&wave.Skip(44).Any(x=>x>0),"audio");
   if(k>0)Require(!Notes(10,k-1,2).SequenceEqual(wave),"distinct melodies");
  }
  Require(Notes(10,1,0).Skip(44).All(x=>x==0),"silent");
  active=false;aborted=false;away=true;notifications.Checked=true;volume=0;sample=-1;
  Observe(true,DateTime.MinValue,false,0);
  Require(unread&&Strip=="已完成","done badge");
  using(var image=Effects(400000,9000))image.Save("done.png");
  active=true;Observe(false,DateTime.MinValue,false,0);
  Require(!unread,"next turn clears");
  active=false;aborted=true;Observe(true,DateTime.MinValue,false,0);Require(Strip=="已中止","abort");
  unread=aborted=false;ResetMetrics();away=true;selected="demo";pathForSelection=Path.Combine(Path.GetDirectoryName(settings),"events.jsonl");
  string prefix="{\"timestamp\":\"2026-12-21T03:00:00.000Z\",\"type\":\"event_msg\",\"payload\":{\"type\":\"";
  File.WriteAllText(pathForSelection,prefix+"task_started\"}}\n");
  Follow("demo");Require(active,"background started");
  File.AppendAllText(pathForSelection,prefix+"task_complete\"}}\n");
  Follow("demo");Require(!active&&unread&&Strip=="已完成","background done");
  Follow("demo");Require(unread,"retained");
  File.AppendAllText(pathForSelection,prefix+"task_started\"}}\n");
  Follow("demo");Require(!unread,"cleared by next turn");
  away=false;Follow("");settings=backup;book=new BondBook();bonusEnd=celebrate=DateTime.MinValue;pendingAlert="";
  Console.WriteLine("PASS bond migration, 90 days, 17 point cap, journal, local save, three sounds, mute, completion, abort");
 }
}
