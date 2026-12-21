using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Threading.Tasks;
partial class Setup {
 Label heading,note,status;Button consent,cancel,details,showPet;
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
  Caption("S I L V E R B E L L     /     1.5.4",29,23,338,23,12,true).ForeColor=C("8364B6");
  heading=Caption("正在检查银铃…",26,53,350,44,24,true);
  note=Caption("检查 Codex 和本地插件状态",29,102,339,49,14);
  Caption("打开 Codex 就见面",29,164,260,26,16,true);
  Caption("不用先发消息。关闭最后一个 Codex 窗口后，桌宠会自动退出。",29,191,485,38,14);
  Caption("当前 Windows 用户",29,231,270,25,16,true);
  Caption("确认后安装本地插件，并在登录时启动窗口监听器。桌宠读取本机对话记录来显示进度与用量。定制彩蛋另行确认并使用模型额度。",29,258,480,59,14);
  status=Caption("不需要管理员权限，无需终端或桌面快捷方式。",29,319,490,34,13);
  details=ActionButton("关闭自启",28,105);showPet=ActionButton("叫出银铃",144,112);
  cancel=ActionButton("取消",265,70);consent=ActionButton("检查中",344,170,true);
  details.Visible=showPet.Visible=false;consent.Enabled=false;
  details.Click+=(s,e)=>Apply(true);
  showPet.Click+=(s,e)=>{try{ShowPet();status.Text="已请求显示银铃，请切回 Codex 窗口。";}catch(Exception err){Fail(err);}};
  cancel.Click+=(s,e)=>Close();CancelButton=cancel;
  consent.Click+=(s,e)=>{if(done)Close();else Apply(false);};
  FormClosing+=(s,e)=>{if(busy)e.Cancel=true;};
  Shown+=(s,e)=>ReadState();
 }
 void Fail(Exception e){
  heading.Text="暂时无法完成";note.Text="请检查本机 Codex 安装和插件状态。";
  status.Text=e.Message;status.ForeColor=C("963A50");done=true;consent.Text="关闭";consent.Enabled=true;cancel.Visible=false;
 }
 async void ReadState(){
  try{
   bool enabled=await Task.Run(()=>{Init();missing=!Directory.Exists(cache);return WatchEnabled();});
   if(IsDisposed)return;
   heading.Text=enabled?"窗口陪伴已启用":"开启银铃陪伴？";
   note.Text=enabled?"当前账户登录后，银铃会等候 Codex 窗口。":"只需确认一次，下次打开 Codex 即可自动出现。";
   consent.Text=enabled?"修复启动":missing?"确认安装并启用":"确认启用";
   details.Visible=enabled;showPet.Visible=!missing;consent.Enabled=true;
  }catch(Exception err){if(!IsDisposed)Fail(err);}
 }
 async void Apply(bool off){
  if(busy)return;
  busy=true;consent.Enabled=cancel.Enabled=details.Enabled=showPet.Enabled=false;status.Text="正在检查本地插件和窗口监听器…";
  try{
   await Task.Run(()=>{if(off)Disable();else Enable();});
   heading.Text=off?"已关闭自动启动":"已开启窗口陪伴";
   note.Text=off?"监听器已退出，当前桌宠可继续使用。":"打开 Codex 即可看到银铃，无需开始对话。";
   status.Text="再次打开向导可管理窗口陪伴。";done=true;consent.Text="完成";consent.Enabled=true;
   cancel.Visible=showPet.Visible=details.Visible=false;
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



