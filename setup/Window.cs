using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Threading.Tasks;
partial class Setup {
 Label heading,note,status;Button consent,cancel,showPet;
 bool busy,done,missing;
 static Color C(string hex){return ColorTranslator.FromHtml("#"+hex);}
 Label Caption(string text,int x,int y,int w,int h,int sz,bool bold=false){
  var v=new Label{Text=text,Bounds=new Rectangle(x,y,w,h),Font=new Font("Microsoft YaHei UI",sz,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel),ForeColor=C(bold?"3D3059":"625776"),BackColor=Color.Transparent};
  Controls.Add(v);return v;
 }
 Button ActionButton(string text,int x,int w,bool main=false){
  var v=new Button{Text=text,Bounds=new Rectangle(x,363,w,44),FlatStyle=FlatStyle.Flat,BackColor=C(main?"7051AC":"F0EAFB"),ForeColor=main?Color.White:C("60468D"),Cursor=Cursors.Hand};
  v.FlatAppearance.BorderSize=0;Controls.Add(v);return v;
 }
 Setup(){
  AutoScaleMode=AutoScaleMode.None;Text="银铃  ·  Codex 插件";ClientSize=new Size(542,435);
  StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;BackColor=Color.White;
  Font=new Font("Microsoft YaHei UI",14,GraphicsUnit.Pixel);
  var art=new PictureBox{Image=Image.FromStream(Resource(prefix+"assets/silverbell.png")),SizeMode=PictureBoxSizeMode.Zoom,Bounds=new Rectangle(370,9,148,143)};
  Controls.Add(art);
  Caption("S I L V E R B E L L     /     "+ReleaseInfo.Version,29,23,338,23,12,true).ForeColor=C("8364B6");
  heading=Caption("正在检查银铃…",26,53,350,44,24,true);
  note=Caption("检查 Codex 和本地插件状态",29,102,339,49,14);
  Caption("一起打开，无需发消息",29,164,260,26,16,true);
  Caption("用「一起打开」直达首页。插件连接时也会尝试唤起银铃。",29,191,485,38,14);
  Caption("当前 Windows 用户",29,231,270,25,16,true);
  Caption("安装本地插件，移除本账户旧版银铃登录项。银铃读取本地会话来显示进度与用量。关闭最后一个 Codex 窗口后自动退出。",29,258,480,59,14);
  status=Caption("不随 Windows 登录启动。",29,319,490,34,13);
  showPet=ActionButton("一起打开",28,198);
  cancel=ActionButton("取消",265,70);consent=ActionButton("检查中",344,170,true);
  showPet.Visible=false;consent.Enabled=false;
  showPet.Click+=(s,e)=>{try{ShowPet();status.Text="已请求显示银铃，请切回 Codex 窗口。";}catch(Exception err){Fail(err);}};
  cancel.Click+=(s,e)=>Close();CancelButton=cancel;
  consent.Click+=(s,e)=>{if(done)Close();else Apply();};
  FormClosing+=(s,e)=>{if(busy)e.Cancel=true;};
  Shown+=(s,e)=>ReadState();
 }
 void Fail(Exception e){
  heading.Text="暂时无法完成";note.Text="请检查本机 Codex 安装和插件状态。";
  status.Text=e.Message;status.ForeColor=C("963A50");done=true;consent.Text="关闭";consent.Enabled=true;cancel.Visible=false;
 }
 async void ReadState(){
  try{
   await Task.Run(()=>{Init();missing=!Directory.Exists(cache);});
   if(IsDisposed)return;
   heading.Text=missing?"安装银铃插件":"银铃插件已安装";
   note.Text="也可以在 Codex 的插件目录中管理银铃。";
   consent.Text=missing?"确认安装":"检查安装";
   showPet.Visible=!missing;consent.Enabled=true;
  }catch(Exception err){if(!IsDisposed)Fail(err);}
 }
 async void Apply(){
  if(busy)return;
  busy=true;consent.Enabled=cancel.Enabled=showPet.Enabled=false;
  status.Text="正在复制和校验插件及动画，可能需要一两分钟…";
  try{
   await Task.Run(()=>Enable());
   heading.Text="安装完成";
   note.Text="选择「一起打开」即可启动 Codex 和银铃。";
   status.Text="若插件尚未加载，请重启 Codex。";
   done=true;consent.Text="完成";consent.Enabled=true;cancel.Visible=false;
   showPet.Visible=showPet.Enabled=true;
  }catch(Exception e){Fail(e);}finally{busy=false;}
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 [STAThread]static void Main(){
  SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  var f=new Setup();using(var g=f.CreateGraphics()){
   float z=Math.Min(g.DpiX/96f,Math.Min(Screen.PrimaryScreen.WorkingArea.Height/500f,Screen.PrimaryScreen.WorkingArea.Width/562f));
   f.Scale(new SizeF(z,z));
   foreach(Control c in f.Controls)c.Font=new Font("Microsoft YaHei UI",c.Font.Size*z,c.Font.Style,GraphicsUnit.Pixel);
  }
  Application.Run(f);
 }
}
