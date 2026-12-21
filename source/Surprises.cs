using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Dragon {
 static readonly Dictionary<string,string[]> LocalEggs=new Dictionary<string,string[]>{
  {"head",new[]{"刚刚那一下，呆毛忘记站岗了。","等一下，先把这份摸摸存个档。","发顶这块小小的地方，给你留着。","头发乱了。嗯……还可以再乱一点。","我闭眼啦，你负责看着光标。"}},
  {"horn",new[]{"左边收好运，右边收悄悄话。","龙角不是旋钮，调不出第二只我啦。","别碰尖尖，那里藏着一颗小星星。","咦，你也听见角角里的风声了吗？","角上落了点月光，分你一半。"}},
  {"ear",new[]{"耳朵借你一会儿，慢慢说。","我听见啦。还有一句没说出口，对吧？","这一边，专门听你的小秘密。","嘘，键盘都在偷听。","靠近一点，我把风声关小了。"}},
  {"cheek",new[]{"今天的脸颊是糯米口味。","这一戳，笑意就藏不住了。","你是不是想试试两边一样软吗？","抗议！小龙也有脸面的。","凉凉的手指，刚好给脸降温。"}},
  {"hand",new[]{"手心碰手心，勇气就传过去了。","借你一只手，另一只还得敲键盘。","拉钩，今天的难题一起想。","掌心里藏着一小颗糖，猜哪只？","你先别松，我数到三……二……二……"}},
  {"idle",new[]{"空格键这么长，够我们两个并排坐。","刚刚看你停了一下，我也跟着发了会儿呆。","如果有个小想法，先写在手账里吧。","今天想从最有意思的那件事开始吗？","我在屏幕边上，替你留了一块安静的地方。"}},
  {"finish",new[]{"这一轮收尾啦，回来看一眼结果吧。","叮，你等的回复到了。","这一轮结束啦，最后一眼交给你。","我把铃摇响啦，看看刚才的结果吧。","新回复已经落在窗口里啦。"}},
  {"return",new[]{"你来了，今天的窗边也有两个人了。","又碰面啦，要从昨天停下的地方开始吗？","我把第一声铃响留到了现在。","你一回来，光标就像在跟我眨眼。","今天也坐这里，好不好？"}},
  {"curl",new[]{"信号满格！收到一份摸摸。","呆毛在指北，你怎么把它拨歪啦？","别按，这是我藏灵感的小天线。","小心，它会绕住你的手指哦。"}},
  {"laptop",new[]{"我按住回车，你来检查最后一眼。","你的手指也想加入这轮工作吗？","键盘上有颗星星，原来是你的光标。","这块键盘，只够两只小龙爪呀。"}},
  {"pat",new[]{"可以就这样，安静地坐一会儿。","我数了三下，你还在呢。","不用找话题，陪着就很好。","今天如果很累，先在这里靠一会儿。"}},
  {"wake",new[]{"唔，我刚梦见光标长出了翅膀。","醒啦醒啦，刚刚是在闭眼想事情。","枕头呢？哦，原来是你的手。","梦里最后那行代码，还差一个括号。"}},
  {"rapid",new[]{"你在我脑袋上敲摩斯密码吗？","一二三，抓住这根捣蛋的手指啦！","连击到这里，换我反击啦。","等等，给小龙留一点反应时间。"}}
 };
 readonly Dictionary<string,Queue<string>> decks=new Dictionary<string,Queue<string>>();
 string PackFile{get{return Path.Combine(Path.GetDirectoryName(settings),"surprises-v1.json");}}
 Capsule pack;
 void LoadPack(){
  pack=null;decks.Clear();
  try{if(File.Exists(PackFile)&&new FileInfo(PackFile).Length<=48000)pack=Capsule.Parse(File.ReadAllText(PackFile));}
  catch(Exception){}
 }
 void StorePack(string json){
  var candidate=Capsule.Parse(json);Directory.CreateDirectory(Path.GetDirectoryName(settings));
  File.WriteAllText(PackFile+".new",json,new UTF8Encoding(false));
  if(File.Exists(PackFile))File.Replace(PackFile+".new",PackFile,null);else File.Move(PackFile+".new",PackFile);
  pack=candidate;decks.Clear();book.LocalOnly=false;SaveBook();
 }
 string Season(string kind,string fallback){
  string[] choices=null;
  bool personal=pack!=null&&!book.LocalOnly&&pack.Lines.TryGetValue(kind,out choices);
  int roll=rng.Next(100);
  if(roll>=75)return fallback;
  if(!personal||roll>=45){personal=false;if(!LocalEggs.TryGetValue(kind,out choices))return fallback;}
  var key=(personal?"m":"l")+kind;
  Queue<string> q;if(!decks.TryGetValue(key,out q)||q.Count==0){
   var shuffled=choices.OrderBy(v=>rng.Next()).ToList();
   if(shuffled[0]==lastEgg){shuffled.Add(shuffled[0]);shuffled.RemoveAt(0);}
   q=decks[key]=new Queue<string>(shuffled);
  }
  return lastEgg=q.Dequeue();
 }
 string lastEgg="";
 string Surprise(Hit hit,string fallback){
  string key=hit==Hit.LeftCheek||hit==Hit.RightCheek?"cheek":hit.ToString().ToLowerInvariant();
  return Season(key,fallback);
 }
 static string ModelPrompt(string style,string level,string preference,bool memory){
  return "你给银白小龙桌宠银铃写中文互动气泡。性格："+style+"。关系："+level+"。近期互动偏好："+preference+"。"+
   (memory?"仅可参考已提供的普通兴趣和表达偏好，化成轻微的梗，不复述个人事实。没有可用记忆就按以上设定。":"只按以上设定，不引用外部背景。")+
   "不要调用工具、读文件或联网。每类三句，互不重复，每句 6 到 24 个汉字。仅短句和中文标点。不要称呼、姓名、账号、地点、项目细节、数字、链接、命令或表情符号。不索取关注、不指责离开、不假装任务成功。head摸头，horn摸角，ear耳朵，cheek戳脸，hand牵手，idle空闲，finish任务结束请查看结果，return隔日重逢。只输出指定结构。";
 }
 static string CliArgs(bool memory){
  return "exec --ephemeral --skip-git-repo-check --sandbox read-only --disable shell_tool --disable unified_exec --disable apps --disable hooks --disable multi_agent "+
   (memory?"":"--disable memories -c memories.use_memories=false ")+"--output-schema schema.json -o result.json -";
 }
 static string MakePack(string prompt,bool memory,CancellationToken cancel){
  string bin=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"OpenAI\Codex\bin");
  var cli=Directory.Exists(bin)?Directory.GetFiles(bin,"codex.exe",SearchOption.AllDirectories).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault():null;
  if(cli==null)throw new IOException("Codex");
  string temp=Path.Combine(Path.GetTempPath(),"SilverBell-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(temp);
  string schema=Path.Combine(temp,"schema.json"),result=Path.Combine(temp,"result.json");
  try{
   File.WriteAllText(schema,Capsule.Schema(),new UTF8Encoding(false));
   var info=new ProcessStartInfo(cli,CliArgs(memory)){WorkingDirectory=temp,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
   using(var child=Process.Start(info)){
    child.BeginOutputReadLine();child.BeginErrorReadLine();
    var bytes=Encoding.UTF8.GetBytes(prompt);
    try{
     child.StandardInput.BaseStream.Write(bytes,0,bytes.Length);child.StandardInput.Close();
     var timer=Stopwatch.StartNew();
     while(!child.WaitForExit(200)){
      cancel.ThrowIfCancellationRequested();
      if(timer.ElapsedMilliseconds>120000)throw new TimeoutException();
     }
     if(child.ExitCode!=0||!File.Exists(result)||new FileInfo(result).Length>48000)throw new InvalidDataException();
     return File.ReadAllText(result);
    }finally{if(!child.HasExited){child.Kill();child.WaitForExit(1500);}}
   }
  }finally{try{File.Delete(schema);File.Delete(result);Directory.Delete(temp,false);}catch(IOException){}catch(UnauthorizedAccessException){}}
 }
 void SurpriseDialog(Form parent){
  using(var d=new Form{Text="银铃 · 定制彩蛋",StartPosition=FormStartPosition.CenterParent,ShowInTaskbar=false,TopMost=true,MaximizeBox=false,MinimizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog,AutoScaleMode=AutoScaleMode.None,ClientSize=new Size(414,320),BackColor=Col("F7F5FF"),ForeColor=Col("423354")}){
   float z=Math.Min(scale,Screen.FromControl(parent).WorkingArea.Width/460f);
   var title=new Label{Text=pack==null?"给银铃写一封秘密来信":book.LocalOnly?"已收藏 24 句 · 暂停使用":"已收藏 24 句 · 随机出现",Bounds=new Rectangle(22,15,378,38)};
   var info=new Label{Text="将性格、关系阶段和互动偏好交给本机 Codex 默认模型，生成 24 句新台词。会使用你的额度，成功后替换旧彩蛋。银铃不会附加聊天、称呼或便签。",Bounds=new Rectangle(24,64,367,85)};
   var memory=new CheckBox{Text="允许将可用的 Codex 本地记忆提供给模型",Bounds=new Rectangle(24,148,363,31)};
   var status=new Label{Text="生成后保存在本机。无需逐次请求，不会定时调用。",Bounds=new Rectangle(25,188,363,52),ForeColor=Col("785C9E")};
   var remove=new Button{Text="删除定制",Enabled=pack!=null,Bounds=new Rectangle(23,257,99,39)};
   var close=new Button{Text="返回",Bounds=new Rectangle(143,257,94,39)};
   var create=new Button{Text="确认生成一次",Bounds=new Rectangle(249,257,142,39)};
   d.Controls.AddRange(new Control[]{title,info,memory,status,remove,close,create});
   d.Scale(new SizeF(z,z));d.Font=new Font("Microsoft YaHei UI",13*z,GraphicsUnit.Pixel);title.Font=new Font("Microsoft YaHei UI",19*z,FontStyle.Bold,GraphicsUnit.Pixel);
   foreach(var b in d.Controls.OfType<Button>()){b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.BackColor=b==create?Col("7355A5"):Col("EAE5F7");b.ForeColor=b==create?Color.White:Col("594572");Pill(b,10*z);}
   CancellationTokenSource pending=null;
   close.Click+=(s,e)=>{if(pending!=null)pending.Cancel();else d.Close();};
   d.FormClosing+=(s,e)=>{if(pending!=null){pending.Cancel();if(e.CloseReason==CloseReason.UserClosing)e.Cancel=true;}};
   remove.Click+=(s,e)=>{
    if(MessageBox.Show(d,"删除这 24 句定制台词？内置彩蛋和手账会保留。","银铃",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
    try{File.Delete(PackFile);LoadPack();d.Close();}catch(Exception){status.Text="文件暂时无法删除，请稍后重试。";}
   };
   create.Click+=async(s,e)=>{
    bool use=memory.Checked;
    string prompt=ModelPrompt(styles[Style],Bond,styles[InferredStyle()],use);
    pending=new CancellationTokenSource();var token=pending.Token;
    memory.Enabled=create.Enabled=remove.Enabled=false;close.Text="取消";status.Text="正在写信，内容先保密。取消后保留原有彩蛋。";
    try{
     string json=await Task.Run(()=>MakePack(prompt,use,token));
     token.ThrowIfCancellationRequested();if(d.IsDisposed)return;
     StorePack(json);title.Text="新彩蛋已收好";status.Text="24 句新台词会在互动和闲聊时悄悄出现。";Sound(10);
    }catch(OperationCanceledException){if(!d.IsDisposed)status.Text="已取消，没有替换旧彩蛋。";}
    catch(Exception){if(!d.IsDisposed)status.Text="未收到可用台词，保留原有内容。请检查登录、额度与网络。";}
    finally{
     pending.Dispose();pending=null;
     if(!d.IsDisposed){create.Enabled=memory.Enabled=true;remove.Enabled=pack!=null;close.Text="返回";}
    }
   };
   d.Name="capsule";d.ShowDialog(parent);
  }
 }
}
