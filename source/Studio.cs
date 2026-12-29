using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
partial class Dragon{
 sealed class Lilac:ToolStripProfessionalRenderer{
  public Lilac(){RoundedEdges=false;}
  protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){
   e.Graphics.Clear(Col("FCFAFF"));
   using(var b=new LinearGradientBrush(e.ToolStrip.ClientRectangle,Col("F2EEFF"),Col("FFFDFE"),70f))e.Graphics.FillRectangle(b,e.ToolStrip.ClientRectangle);
  }
  protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
   if(e.Item.Name=="buildInfo"){
    using(var font=new Font(e.TextFont.FontFamily,9f))
    using(var brush=new SolidBrush(Col("6D6083")))
    using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
     e.Graphics.DrawString(e.Text,font,brush,new RectangleF(0,0,e.Item.Width,e.Item.Height),fmt);
    return;
   }
   if(e.ToolStrip is ContextMenuStrip){
    var v=e.Text.Trim().Split(new[]{"  "},StringSplitOptions.RemoveEmptyEntries);
    if(v.Length>=2){
     int h=e.Item.Height;float k=e.Graphics.DpiX/96f;
     TextAt(e.Graphics,v[0].Trim(),(int)(10*k),0,(int)(28*k),h,(int)(18*k),e.Item.Enabled?"8567B4":"A6A0B5",false);
     using(var brush=new SolidBrush(Col(e.Item.Enabled?"493B64":"928A9F")))using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center})
      e.Graphics.DrawString(v[1].Trim(),e.TextFont,brush,new RectangleF(44*k,0,e.Item.Width-46*k,h),fmt);
     return;
    }
   }
   base.OnRenderItemText(e);
  }
  protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
  protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
   e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
   if(e.Item.Selected&&e.Item.Enabled)Box(e.Graphics,5,1,e.Item.Width-10,e.Item.Height-2,9,"E5DEFB");
  }
  protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
   e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
   using(var p=Round(0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1,13))using(var pen=new Pen(Col("DBD2F2")))e.Graphics.DrawPath(pen,p);
  }
  protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
   using(var p=new Pen(Col("E4DCF2")))e.Graphics.DrawLine(p,16,3,e.Item.Width-16,3);
  }
 }
 void Skin(ToolStrip m){
  m.Renderer=new Lilac();m.Padding=new Padding(3,7,3,7);m.ForeColor=Col("46365F");m.Font=new Font("Microsoft YaHei UI",10f);
  m.SizeChanged+=(s,e)=>{if(m.Width<30||m.Height<30)return;using(var p=Round(0,0,m.Width,m.Height,13)){var old=m.Region;m.Region=new Region(p);if(old!=null)old.Dispose();}};
 }
 void Studio(){
  Restore();LoadBook();LoadPack();Options();menu.Items.Clear();Skin(menu);
  menu.ShowImageMargin=false;
  var version=typeof(Dragon).Assembly.GetName().Version.ToString(3);
  var info=menu.Items.Add("银铃 "+version+" · "+launchMode);
  info.Name="buildInfo";info.Enabled=false;
  menu.Items.Add(new ToolStripSeparator());
  details.Text="  ◷     用量与进度";menu.Items.Add(details);Skin(details.DropDown);
  menu.Items.Add("  ♡     陪伴手账",null,(s,e)=>BeginInvoke((Action)OpenJournal)).Name="journal";
  var mode=new ToolStripMenuItem();menu.Items.Add(mode);
  mode.Click+=(s,e)=>{follow=!follow;attached=false;only=false;scan=0;hover=awake=clock.ElapsedMilliseconds;Save();Remember(-1);Say(follow?"好啦，我跟着窗口走。":"自由活动！把我拖到喜欢的地方吧。");};
  menu.Opening+=(s,e)=>mode.Text=follow?"  ◇     切为自由桌宠":"  ✓     跟随 Codex";
  var preview=menu.Items.Add("  ▷     试播双手打字",null,(s,e)=>PreviewTyping());
  preview.Name="typingPreview";
  menu.Opening+=(s,e)=>preview.Enabled=frames.Duration("work",0)>0;
  menu.Items.Add("  ⚙     偏好设置",null,(s,e)=>BeginInvoke((Action)Preferences)).Name="preferences";
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add("  ◌     收起到输入框",null,(s,e)=>Collapse()).Name="toBell";
  foreach(ToolStripItem i in menu.Items)if(!(i is ToolStripSeparator))i.Padding=new Padding(Px(8),Px(8),Px(56),Px(8));
  foreach(ToolStripItem entry in menu.Items)if(!(entry is ToolStripSeparator)){entry.AutoSize=false;entry.Size=new Size(Px(188),Px(37));};
  info.Height=Px(28);
  ContextMenuStrip=menu;
 }
 static void Pill(Control c,float radius){
  using(var path=Round(0,0,c.Width,c.Height,radius))c.Region=new Region(path);
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd,int cmd);
 void PresentPreferences(Form d){
  var area=Screen.FromPoint(anchor).WorkingArea;
  if(d.WindowState!=FormWindowState.Normal)d.WindowState=FormWindowState.Normal;
  d.Location=new Point(area.X+Math.Max(0,(area.Width-d.Width)/2),area.Y+Math.Max(0,(area.Height-d.Height)/2));
  if(!d.Visible)d.Show();
  if(!IsWindowVisible(d.Handle))ShowWindow(d.Handle,5);
  d.TopMost=true;d.BringToFront();d.Activate();
 }
 void Preferences(){
  if(prefs!=null&&!prefs.IsDisposed){PresentPreferences(prefs);return;}
  float z=Math.Min(UiScale,Math.Min(Screen.FromPoint(anchor).WorkingArea.Height/736f,Screen.FromPoint(anchor).WorkingArea.Width/470f));
  var d=prefs=new Form{Text="银铃  ·  陪伴设置",ClientSize=new Size(438,676),StartPosition=FormStartPosition.Manual,FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false,TopMost=true,BackColor=Col("F5F3FC"),ForeColor=Col("433557"),AutoScaleMode=AutoScaleMode.None,Font=new Font("Microsoft YaHei UI",14*z,GraphicsUnit.Pixel)};
  var header=new Panel{Bounds=new Rectangle(16,14,406,94)};
  header.Paint+=(s,e)=>{
   using(var b=new LinearGradientBrush(header.ClientRectangle,Col("E3DBFF"),Col("FFECF2"),15f))e.Graphics.FillRectangle(b,header.ClientRectangle);
   var g=e.Graphics;g.ScaleTransform(z,z);g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.DrawImage(sheet,new Rectangle(277,-2,115,115),0,0,627,627,GraphicsUnit.Pixel);
   TextAt(g,"银铃的陪伴偏好",15,14,183,36,21,"483664",true);
   TextAt(g,Bond+"   ·   "+styles[Style]+"   ·   "+(petting+teas+cakes)+" 次互动",9,50,232,27,13,"776493",false);
  };
  d.Controls.Add(header);
  var tips=new ToolTip{AutoPopDelay=9000};
  tips.SetToolTip(header,"近 24 次互动影响自动性格。摸头偏软萌，牵手偏温柔，戳脸偏活泼，碰角偏傲娇。只保存在本机。");
  d.FormClosed+=(s,e)=>tips.Dispose();
  d.Paint+=(s,e)=>{
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(z,z);
   Box(g,16,115,406,282,15,"FFFFFF");Box(g,16,401,406,195,15,"FFFFFF");
   for(int i=0;i<4;i++)Box(g,144,124+41*i,263,34,8,"F4F1FB");
   Box(g,28,321,380,72,9,"F4F1FB");
  };
  Action<string,int,int,int> label=(t,x,y,w)=>d.Controls.Add(new Label{Text=t,Bounds=new Rectangle(x,y,w,30),TextAlign=ContentAlignment.MiddleLeft});
  Func<int,string[],int,ComboBox> combo=(y,items,n)=>{
   var c=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,Bounds=new Rectangle(151,y,248,30),BackColor=Col("F4F1FB"),ForeColor=Col("51416D")};c.Items.AddRange(items);c.SelectedIndex=n;d.Controls.Add(c);return c;
  };
  label("陪伴性格",34,128,110);var style=combo(128,new[]{"自动  ·  按近期互动","软萌黏人","温柔治愈","活泼调皮","傲娇助手"},mood);
  label("主动搭话",34,169,110);var freq=combo(169,new[]{"关闭","偶尔  ·  约 38 分钟","适中  ·  约 18 分钟","经常  ·  约 7 分钟"},frequency);
  label("互动音量",34,210,110);var vol=combo(210,new[]{"静音","很轻","轻柔","适中","清晰","响亮"},volume);
  label("怎么称呼你",34,251,110);var name=new TextBox{Text=nickname,MaxLength=14,Bounds=new Rectangle(151,255,248,29),BackColor=Col("F4F1FB"),ForeColor=Col("51416D"),BorderStyle=BorderStyle.None};d.Controls.Add(name);
  var own=new CheckBox{Text="自定义摸头台词",Checked=useCustom,Bounds=new Rectangle(34,289,174,30)};d.Controls.Add(own);
  label("关闭时使用性格台词",225,289,180);
  var lines=new TextBox{Multiline=true,Text=custom,ScrollBars=ScrollBars.Vertical,Bounds=new Rectangle(34,325,365,65),BackColor=Col("F4F1FB"),ForeColor=Col("51416D"),BorderStyle=BorderStyle.None,MaxLength=900};d.Controls.Add(lines);lines.Enabled=own.Checked;own.CheckedChanged+=(s,e)=>lines.Enabled=own.Checked;
  Func<string,int,int,bool,CheckBox> check=(t,x,y,v)=>{var c=new CheckBox{Text=t,Checked=v,Bounds=new Rectangle(x,y,185,32)};d.Controls.Add(c);return c;};
  var notify=check("完成和用量提醒",34,402,notifications.Checked);var prog=check("气泡显示进度",223,402,progress.Checked);
  var front=check("仅 Codex 前台显示",34,438,only);var dock=check("跟随 Codex",223,438,follow);
  prog.Enabled=notify.Checked;notify.CheckedChanged+=(s,e)=>prog.Enabled=notify.Checked;
  var localLines=check("只用内置彩蛋",34,476,book.LocalOnly);label("手账里可定制",223,476,172);
  label("桌宠大小",34,518,110);
  var sizeChoice=combo(518,new[]{"迷你  ·  75%","小巧  ·  90%","标准  ·  100%","大号  ·  115%","特大  ·  130%"},Array.IndexOf(ZoomLevels,zoom));sizeChoice.Name="petZoom";
  label("定时问候",34,559,110);
  var greeting=combo(559,new[]{"关闭","每天 09、12、21 点"},timedGreeting?1:0);greeting.Name="timedGreeting";
  tips.SetToolTip(greeting,"当地时间，每个时段首次空闲时问候，错过该小时不补发。与主动搭话分别设置。");
  Func<string,int,int,string,string,Button> button=(t,x,w,b,f)=>{
   var c=new Button{Text=t,Bounds=new Rectangle(x,613,w,42),FlatStyle=FlatStyle.Flat,BackColor=Col(b),ForeColor=Col(f),Cursor=Cursors.Hand};c.FlatAppearance.BorderSize=0;d.Controls.Add(c);return c;};
  var clear=button("清除互动记录",25,139,"EAE5F6","675383");
  clear.Click+=(s,e)=>{if(MessageBox.Show(d,"清除好感度、手账、便签和互动记录？称呼和台词会保留。","银铃",MessageBoxButtons.OKCancel)==DialogResult.OK){habits="";petting=teas=cakes=0;ResetBook();Remember(-1);header.Invalidate();}};
  var cancel=button("取消",207,80,"FFFFFF","675383");cancel.Click+=(s,e)=>d.Close();d.CancelButton=cancel;
  var ok=button("保存偏好",295,116,"7158A6","FFFFFF");
  ok.Click+=(s,e)=>{
   if(lines.Lines.Any(v=>v.Length>32)){MessageBox.Show(d,"每句最多 32 个字哦。");return;}
   try{Directory.CreateDirectory(Path.GetDirectoryName(settings));File.WriteAllText(SpeechFile,name.Text.Trim()+Environment.NewLine+lines.Text.Trim());}
   catch(Exception ex){MessageBox.Show(d,ex.Message);return;}
   useCustom=own.Checked;nickname=name.Text.Trim();custom=lines.Text.Trim();mood=style.SelectedIndex;frequency=freq.SelectedIndex;volume=vol.SelectedIndex;book.LocalOnly=localLines.Checked;SaveBook();if(volume==0&&player!=null)player.Stop();
   notifications.Checked=notify.Checked;progress.Checked=prog.Checked;only=front.Checked;if(follow!=dock.Checked)attached=false;follow=dock.Checked;scan=nextTalk=0;
   SetZoom(ZoomLevels[sizeChoice.SelectedIndex]);timedGreeting=greeting.SelectedIndex==1;
   SaveOptions();Save();Remember(-1);d.Close();Sound(0);Say(NameForYou+"记住啦。"+Personality(false));
  };
  foreach(Control c in d.Controls)if(c is Label||c is CheckBox)c.BackColor=Color.Transparent;
  d.Scale(new SizeF(z,z));Pill(header,16*z);Pill(ok,12*z);Pill(clear,12*z);Pill(cancel,12*z);
  d.FormClosed+=(sender,args)=>{if(prefs==d)prefs=null;};
  PresentPreferences(d);
 }
}


