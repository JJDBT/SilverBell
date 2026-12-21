using System;
using System.Drawing;
using System.Windows.Forms;
using System.Drawing.Drawing2D;
using System.Linq;
partial class Dragon{
 sealed class JournalWindow:Form{
  public JournalWindow(){DoubleBuffered=true;}
 }
 Action refreshJournal;
 void OpenJournal(){
  if(journal!=null&&!journal.IsDisposed){PresentPreferences(journal);return;}
  var area=Screen.FromPoint(anchor).WorkingArea;
  float z=Math.Min(UiScale,Math.Min(area.Height/690f,area.Width/480f));
  var d=journal=new JournalWindow{Text="银铃  ·  陪伴手账",ClientSize=new Size(444,626),StartPosition=FormStartPosition.Manual,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,TopMost=true,AutoScaleMode=AutoScaleMode.None,BackColor=Col("F5F3FC"),ForeColor=Col("433557"),Font=new Font("Microsoft YaHei UI",13*z,GraphicsUnit.Pixel)};
  Func<string,int,int,int,int,Label> label=(text,x,y,w,h)=>{
   var l=new Label{Text=text,AutoSize=false,Bounds=new Rectangle(x,y,w,h),BackColor=Color.Transparent,TextAlign=ContentAlignment.MiddleLeft};d.Controls.Add(l);return l;};
  Func<string,int,int,int,Button> button=(text,x,y,w)=>{
   var b=new Button{Text=text,Bounds=new Rectangle(x,y,w,32),BackColor=Col("EDE8FC"),ForeColor=Col("61468D"),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};b.FlatAppearance.BorderSize=0;d.Controls.Add(b);return b;};
  Func<int,int,int,ComboBox> combo=(x,y,w)=>{
   var c=new ComboBox{Bounds=new Rectangle(x,y,w,28),DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=Col("F3F0FC"),ForeColor=Col("594774")};d.Controls.Add(c);return c;};
  d.Paint+=(sender,args)=>{
   var g=args.Graphics;g.ScaleTransform(z,z);g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var p=Round(14,14,416,118,18))using(var b=new LinearGradientBrush(new Rectangle(14,14,416,118),Col("393254"),Col("735899"),15))g.FillPath(b,p);
   var day=book.Day(DateTime.Today);
   int lev=book.Level(),lo=BondBook.Goals[lev];
   int next=lev+1<Levels.Length?BondBook.Goals[lev+1]:lo;
   Heart(g,45,43,18,Col("FFC2DF"));
   TextAt(g,Bond,58,25,94,36,20,"FFF7FF",true);
   TextAt(g,"好感度  "+book.Points,245,29,170,28,15,"EADFFF",true);
   Box(g,36,70,372,8,4,"82749C");
   Box(g,36,70,next==lo?372:Math.Max(8,372*(book.Points-lo)/(next-lo)),8,4,"B9E8FA");
   TextAt(g,"相伴 "+book.Days+" 天",24,88,116,28,13,"F4F0FF",false);
   TextAt(g,next==lo?"所有来信已解锁":"距「"+Levels[lev+1]+"」还差 "+(next-book.Points)+" 点",170,88,250,28,13,"F4F0FF",false);
   Box(g,14,143,416,150,16,"FFFFFF");
   TextAt(g,"最近七天",24,153,86,26,15,"453660",true);
   TextAt(g,"今天 +"+day.Points+" / 17",275,153,143,26,13,"8269A8",true);
   for(int i=0;i<7;i++){
    var date=DateTime.Today.AddDays(i-6);var v=book.Day(date);int x=36+55*i;
    Box(g,x,188,40,34,10,i==6?"7155A1":v.Points>0?"E8DFFA":"F5F3FA");
    TextAt(g,v.Points>0?"+"+v.Points:"·",x,188,40,34,13,i==6?"FFFFFF":"796595",true);
    TextAt(g,i==6?"今天":date.ToString("M/d"),x-4,223,48,25,11,"7A718D",false);
   }
   TextAt(g,day.Touches+" 次互动     ·     "+day.Turns+" 轮完成     ·     "+day.Minutes+" 分钟共同工作",21,251,402,30,13,"675685",false);
   Box(g,14,304,416,105,16,"FFFFFF");Box(g,14,420,416,188,16,"FFFFFF");
  };
  label("银铃来信",34,314,110,30);
  var letters=combo(237,315,169);
  var message=label("",34,347,373,53);
  refreshJournal=()=>{
   while(letters.Items.Count<=book.Level())letters.Items.Add("第 "+(letters.Items.Count+1)+" 封  ·  "+Levels[letters.Items.Count]);
   // Only the bond summary and seven-day chart change during a visit.
   d.Invalidate(new Rectangle(0,0,d.ClientSize.Width,(int)Math.Ceiling(300*z)));
  };
  letters.SelectedIndexChanged+=(s,e)=>message.Text=Letters[letters.SelectedIndex];
  refreshJournal();letters.SelectedIndex=book.Level();
  label("明日便签",34,429,90,27);label("次日首次空闲时提醒，仅本机",143,429,270,27).ForeColor=Col("88779E");
  var memo=new TextBox{Bounds=new Rectangle(33,460,376,29),MaxLength=46,Text=book.Memo,BorderStyle=BorderStyle.FixedSingle,BackColor=Col("FAF8FF")};d.Controls.Add(memo);
  label("铃音",34,498,50,32);var sound=combo(82,500,113);sound.Items.AddRange(new[]{"水晶铃","木琴","星光"});sound.SelectedIndex=book.Melody;
  var preview=button("试听",205,497,73);var surprises=button("定制彩蛋",288,497,121);surprises.Name="surprises";
  var noteLabel=label(saveIssue==""?"见面 +2 · 互动最多 +5 · 完成最多 +6 · 工作最多 +4":saveIssue,32,537,380,25);
  noteLabel.Font=new Font("Microsoft YaHei UI",11*z,GraphicsUnit.Pixel);noteLabel.ForeColor=Col("75618E");
  preview.Click+=(s,e)=>{if(volume==0)noteLabel.Text="已静音，请先到偏好设置调高音量。";else PlayChime(10,sound.SelectedIndex,volume);};
  surprises.Click+=(s,e)=>SurpriseDialog(d);
  var clear=button("清空便签",33,565,101);clear.Click+=(s,e)=>memo.Clear();
  var ok=button("保存手账",285,565,124);ok.BackColor=Col("7158A6");ok.ForeColor=Color.White;
  ok.Click+=(s,e)=>{
   if(memo.Text.Trim()!=book.Memo){book.Memo=memo.Text.Trim();book.MemoDate=BondBook.Key(DateTime.Now);}
   book.Melody=sound.SelectedIndex;
   if(!SaveBook()){noteLabel.Text=saveIssue;return;}d.Close();Sound(10);Say(book.Memo==""?"收好啦，下次见。":"下次过了零点再见面，我会提醒你。");
  };

  d.FormClosed+=(s,e)=>{refreshJournal=null;journal=null;};
  d.Scale(new SizeF(z,z));foreach(var b in d.Controls.OfType<Button>())Pill(b,9*z);
  PresentPreferences(d);
 }
}
