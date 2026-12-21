using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
partial class Dragon {
 sealed class BellButton:Form {
  readonly ToolTip tip=new ToolTip();
  bool over;
  public BellButton(int size,Action restore){
   Text="叫出银铃";AccessibleName=Text;AccessibleRole=AccessibleRole.PushButton;
   FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
   TopMost=true;DoubleBuffered=true;ClientSize=new Size(size,size);Cursor=Cursors.Hand;
   using(var path=new GraphicsPath()){path.AddEllipse(0,0,size,size);Region=new Region(path);}
   tip.SetToolTip(this,"单击叫出银铃 · 右键更多选项");
   var actions=new ContextMenuStrip{ShowImageMargin=false};
   actions.Items.Add("叫出银铃",null,(s,e)=>restore());
   actions.Items.Add("完全退出并关闭铃铛",null,(s,e)=>{Pause(true);Application.Exit();});
   actions.BackColor=Col("F3E7FF");actions.ForeColor=Col("352E50");
   ContextMenuStrip=actions;Disposed+=(s,e)=>actions.Dispose();
   MouseEnter+=(s,e)=>{over=true;Invalidate();};MouseLeave+=(s,e)=>{over=false;Invalidate();};
   bool armed=false;
   MouseDown+=(s,e)=>{armed=e.Button==MouseButtons.Left;};
   MouseUp+=(s,e)=>{
    bool recall=armed&&e.Button==MouseButtons.Left&&ClientRectangle.Contains(e.Location);
    armed=false;if(recall)restore();
   };
   VisibleChanged+=(s,e)=>{if(!Visible)armed=false;};
   Disposed+=(s,e)=>tip.Dispose();
  }
  internal void Dispatch(ref Message m){WndProc(ref m);}
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x08000080;return cp;}}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Col("E1DAF6"));
   int d=ClientSize.Width;
   using(var b=new LinearGradientBrush(ClientRectangle,Col(over?"695988":"493F67"),Col("352E50"),65)){
    float inset=d*.045f;
    g.FillEllipse(b,inset,inset,d-2*inset,d-2*inset);
   }
   using(var font=new Font("Segoe MDL2 Assets",d*.51f,GraphicsUnit.Pixel))
    TextRenderer.DrawText(g,"\uEA8F",font,ClientRectangle,Col(over?"BEEBFF":"F3E7FF"),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
   using(var dot=new SolidBrush(Col("BEEBFF")))g.FillEllipse(dot,d*.68f,d*.16f,d*.15f,d*.15f);
  }
 }
 BellButton bell;bool collapsed;long findAt;IntPtr lastForeground;
 void Collapse(){
  if(bell==null)bell=new BellButton((int)Math.Round(UiScale*26),Recall);
  if(stopSignal!=null)Pause(false);
  collapsed=true;findAt=0;began=-10000;pendingAlert="";balloon.Hide();Hide();
  anchorHost=IntPtr.Zero;pulse.Interval=16;TrackButton(clock.ElapsedMilliseconds);
 }
 void Recall(){
  if(bell!=null)bell.Hide();
  if(stopSignal!=null)Pause(false);
  collapsed=false;scan=track=nextPoll=0;awake=clock.ElapsedMilliseconds;attached=false;pulse.Interval=16;
 }
 void TrackButton(long now){
  if(bell.ContextMenuStrip.Visible)return;
  var fg=GetForegroundWindow();
  if(fg!=lastForeground||(fg!=host&&now>=findAt)){lastForeground=fg;FindHost();findAt=now+500;}
  PlaceBell(fg);
 }
 void PlaceBell(IntPtr fg){
  if(host==IntPtr.Zero||fg!=host||!IsWindowVisible(host)||IsIconic(host)){bell.Hide();return;}
  RECT r;if(DwmGetWindowAttribute(host,9,out r,16)!=0&&!GetWindowRect(host,out r)){bell.Hide();return;}
  var a=Rectangle.Intersect(Rectangle.FromLTRB(r.l,r.t,r.r,r.b),Screen.FromHandle(host).WorkingArea);
  if(a.Height<Px(160)||a.Width<Px(180)){bell.Hide();return;}
  Point location;if(!AnchorBell(a,out location)){bell.Hide();return;}
  if(bell.Location!=location)bell.Location=location;
  if(!bell.Visible)bell.Show();
 }
}

