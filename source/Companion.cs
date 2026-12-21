using System;
using System.IO;
using System.Windows.Forms;
using System.Globalization;
using System.Linq;

partial class Dragon {
 readonly ToolStripMenuItem details=new ToolStripMenuItem("用量与测速");
 readonly ToolStripMenuItem notifications=new ToolStripMenuItem("完成和用量提醒"){CheckOnClick=true,Checked=true};
 readonly ToolStripMenuItem progress=new ToolStripMenuItem("自动显示进度原文"){CheckOnClick=true};
 string OptionsPath{get{return Path.Combine(Path.GetDirectoryName(settings),"options.txt");}}
 long lowUntil;
 long lastNotice=-60000;
 string pendingAlert="";
 bool pendingAlertIsNote;
 DateTime alertExpiry;
 string RecentProgress(){
  if(string.IsNullOrWhiteSpace(note))return StatusText();
  string s=note;
  int limit=Math.Min(54,s.Length);
  if(limit<s.Length&&char.IsHighSurrogate(s[limit-1]))limit--;
  return s.Substring(0,limit)+(limit<s.Length?"…":"");
 }
 void Notify(string text,bool fromNote=false){
  if(!notifications.Checked||!Visible)return;
  pendingAlert=text;pendingAlertIsNote=fromNote;alertExpiry=DateTime.UtcNow.AddSeconds(14);
 }
 void FlushNotice(){
  if(pendingAlert==""||journal!=null&&journal.Visible||menu.Visible||details.DropDown.Visible||drag||!Visible)return;
  if(pendingAlertIsNote&&!Foreground()){pendingAlert="";return;}
  if(DateTime.UtcNow> alertExpiry||!notifications.Checked){pendingAlert="";return;}
  if(clock.ElapsedMilliseconds-began<life+350)return;
  string text=pendingAlert;pendingAlert="";lastNotice=clock.ElapsedMilliseconds;Say(text);
 }
 void Observe(bool wasActive,DateTime before,bool wasLow,long oldUsed){
  bool ended=wasActive&&!active;
  if(active&&unread){unread=false;pendingAlert="";began=-10000;}
  if(ended){
   unread=notifications.Checked;awake=clock.ElapsedMilliseconds;
   if(!aborted)Grow("turn",0);
  }
  if(ended&&!aborted){if(notifications.Checked&&(!only||!away))Sound(4);if(!Special)Reward();}else if(ended)Treat(2,"",4);
  if(limits.Low&&!wasLow)lowUntil=clock.ElapsedMilliseconds+7000;
  if(limits.Low&&!wasLow)Notify("额度快用完啦。"+(limits.shortTerm.Valid&&limits.shortTerm.pct<=15?"5 小时还剩 "+five:"本周还剩 "+week)+"。");
  else if(cap>0&&oldUsed>0&&oldUsed<cap*.85&&used>=cap*.85)Notify("上下文已用 "+ContextPct+"，要不要整理一下进度？");
  else if(ended&&away)Notify(aborted?"任务已中止。":"这轮已经完成，结果在 Codex 里等你。");
  else if(ended)Notify(aborted?"这一轮停下啦，我先陪你歇一会儿。":Special&&bonusFace==7?bonusText:Season("finish","这一轮结束啦，去看看结果吧。"));
  else if(active&&progress.Checked&&before!=eventTime&&note!=""&&Foreground()&&clock.ElapsedMilliseconds-lastNotice>25000)
   Notify(RecentProgress(),true);
 }
 string ResetTime(Limits.Window w){
  if(!w.Valid||w.reset<=0||w.reset>253402300799L)return "";
  return "  ·  "+DateTimeOffset.FromUnixTimeSeconds(w.reset).ToLocalTime().ToString("MM/dd HH:mm")+" 重置";
 }
 readonly ToolStripMenuItem[] readings=new ToolStripMenuItem[9];
 void Reading(int index,string text){
  var item=readings[index];
  if(text!=null&&item.Text!=text)item.Text=text;
  if(item.Available!=(text!=null))item.Available=text!=null;
 }
 void Snapshot(){
  var panel=details.DropDown;
  panel.SuspendLayout();
  try{
   if(readings[0]==null){
    details.DropDownItems.Clear();
    var recent=details.DropDownItems.Add("查看最近进度",null,(s,e)=>Say(RecentProgress()));
    recent.ForeColor=Col("734CA9");
    for(int i=0;i<readings.Length;i++){
     if(i==1||i==5)panel.Items.Add(new ToolStripSeparator());
     var row=readings[i]=new ToolStripMenuItem{Padding=new Padding(Px(5),Px(4),Px(5),Px(4))};
     row.Click+=(s,e)=>Say(row.Text);
     panel.Items.Add(row);
    }
   }
   Reading(0,selected.Length==0?"等待选择本地对话":StatusText()+"   ·   "+selected.Substring(0,Math.Min(8,selected.Length)));
   bool valid=speed>0&&measuredMs>0;
   Reading(1,valid?(Rate.StartsWith("—")?"上次估速":"最近 "+rates.Count+" 段")+"  ≈"+speed.ToString("0.0")+" t/s   ·   "+accepted.ToLocalTime().ToString("HH:mm:ss"):
     last==DateTime.MinValue?"等待输出结算":"片段过短或计时不完整");
   Reading(2,valid?"合计  "+rates.Tokens+" Token  /  "+(rates.Ms/1000.0).ToString("0.000")+" 秒":null);
   Reading(3,valid&&rates.Count>1?"末段  "+outCount+" Token  /  "+(measuredMs/1000.0).ToString("0.000")+" 秒  ≈"+(1000d*outCount/measuredMs).ToString("0.0")+" t/s":null);
   Reading(4,valid?"末段含推理 "+reasoning+" Token  ·  不计工具执行等待":null);
   Reading(5,cap>0?"上下文  "+used.ToString("N0")+" / "+cap.ToString("N0")+"  ·  "+ContextPct:"上下文暂无数据");
   Reading(6,"5 小时剩余  "+five+ResetTime(limits.shortTerm));
   Reading(7,"本周剩余  "+week+ResetTime(limits.weekly));
   Reading(8,countedAt!=DateTime.MinValue?"用量快照  "+countedAt.ToLocalTime().ToString("MM/dd HH:mm:ss"):null);
   readings[1].ForeColor=Col("684AA4");
   readings[5].ForeColor=Col(cap>0&&used>=cap*.85?"AB485B":"684AA4");
   readings[6].ForeColor=Col(limits.shortTerm.Valid&&limits.shortTerm.pct<=15?"AB485B":"46365F");
   readings[7].ForeColor=Col(limits.weekly.Valid&&limits.weekly.pct<=15?"AB485B":"46365F");
  }finally{panel.ResumeLayout(true);}
 }
 void SaveOptions(){
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(settings));
   File.WriteAllLines(OptionsPath,new[]{notifications.Checked?"1":"0",progress.Checked?"1":"0","0"});
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void Options(){
  try{
   if(File.Exists(OptionsPath)){
    var opts=File.ReadAllLines(OptionsPath);
    if(opts.Length>=2){notifications.Checked=opts[0]=="1";progress.Checked=opts[1]=="1";}
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}
  details.DropDownOpening+=(s,e)=>Snapshot();
  details.DropDownItems.Add("刷新中…");
  progress.Enabled=notifications.Checked;
  notifications.CheckedChanged+=(s,e)=>{if(!notifications.Checked)unread=false;pendingAlert="";progress.Enabled=notifications.Checked;SaveOptions();};
  progress.CheckedChanged+=(s,e)=>{pendingAlert="";SaveOptions();};
 }
}
