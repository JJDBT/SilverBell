using System;
using System.IO;
using Map=System.Collections.Generic.Dictionary<string,object>;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Linq;
using System.Globalization;
partial class Dragon:Form {
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x08080080;return p;}}
 string root=Path.Combine(Path.GetDirectoryName(Config),"sessions");
 string file="",pending="";
 long pos,used,cap,logGeneration;
 DateTime start,last,activity,finish;
 bool executing;
 readonly System.Collections.Generic.HashSet<string> calls=new System.Collections.Generic.HashSet<string>();
 string turnId;
 void ClearTools(){calls.Clear();executing=waitingTool=false;}
 double speed;
 bool active,drag;
 static object Field(Map m,string key){
  object v;return m!=null&&m.TryGetValue(key,out v)?v:null;
 }
 static long Num(Map m,string key){
  object v=Field(m,key);return v is long||v is int?Convert.ToInt64(v):-1;
 }
 readonly System.Web.Script.Serialization.JavaScriptSerializer logJson=new System.Web.Script.Serialization.JavaScriptSerializer{RecursionLimit=64};
 void Parse(string s,bool replay=false){
  Map row;
  try{row=logJson.DeserializeObject(s) as Map;}
  catch(ArgumentException){return;}catch(InvalidOperationException){return;}
  catch(FormatException){return;}catch(OverflowException){return;}
  var p=Field(row,"payload") as Map;DateTime t;
  if(p==null||!DateTime.TryParse(Field(row,"timestamp") as string,CultureInfo.InvariantCulture,
    DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out t)||t<latestRow)return;
  string kind=Field(row,"type") as string,type=Field(p,"type") as string;
  string turn=Field(p,"turn_id") as string;
  if(!(kind=="event_msg"&&(type=="task_started"||type=="turn_started"))&&
     !string.IsNullOrEmpty(turnId)&&!string.IsNullOrEmpty(turn)&&turnId!=turn)return;
  if(kind=="event_msg"){
   switch(type){
    case "task_started":case "turn_started":
     if(!replay)InterruptEvents();
     turnSerial++;turnId=turn;ClearTools();ClearSpeed();activity=start=t;active=true;aborted=false;eventTime=t;note="";
     bonusEnd=celebrate=DateTime.MinValue;break;
    case "task_complete":case "turn_complete":case "turn_aborted":case "task_aborted":
     bool stopped=type.EndsWith("aborted");
     if(!active&&finish!=DateTime.MinValue&&aborted==stopped)return;
     typingPreview=false;finish=t;active=false;ClearTools();aborted=stopped;if(aborted)ClearSpeed();eventTime=t;break;
    case "token_count":
     waitingTool=false;limits.Apply(p,t);
     if(pendingQuota)pendingAlert="";
     var info=Field(p,"info") as Map;
     long c=Num(info,"model_context_window"),u=Num(Field(info,"last_token_usage") as Map,"total_tokens");
     if(c>0&&u>=0){cap=c;used=u;countedAt=t;}
     else {cap=used=0;countedAt=DateTime.MinValue;}
     start=t;break;
    default:return;
   }
  }else if(kind=="response_item"){
   if(!active&&finish!=DateTime.MinValue)return;
   string call=Field(p,"call_id") as string??"";
   switch(type){
    case "custom_tool_call":case "function_call":case "local_shell_call":
     calls.Add(call);executing=waitingTool=true;break;
    case "custom_tool_call_output":case "function_call_output":case "local_shell_call_output":
     calls.Remove(call);executing=waitingTool=calls.Count!=0;break;
    case "reasoning":break;
    case "message":
     if(s.Length>=80000||(Field(p,"role") as string)!="assistant"||(Field(p,"phase") as string)!="commentary")return;
     spokeAt=t;ReadNote(s,t);break;
    default:return;
   }
   active=true;aborted=false;activity=t;
  }else if(kind=="token_usage_record"){
   var usage=Field(p,"usage") as Map;if(usage==null)return;
   activity=t;if(!aborted&&eventTime==DateTime.MinValue)active=true;
   Record(Num(usage,"output_tokens"),Math.Max(0,Num(usage,"reasoning_output_tokens")),t);start=t;
  }else return;
  latestRow=t;
 }
 // Use the opened handle, so an atomic replacement at the same path cannot reuse the old cursor.
 [StructLayout(LayoutKind.Sequential)]
 struct FileInfoByHandle {
  public uint attributes;
  public System.Runtime.InteropServices.ComTypes.FILETIME creation,access,write;
  public uint volume,sizeHigh,sizeLow,links,indexHigh,indexLow;
 }
 [DllImport("kernel32.dll",SetLastError=true)]
 static extern bool GetFileInformationByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle handle,out FileInfoByHandle info);
 FileInfoByHandle logIdentity;
 void ReadLog(string path){
 using(var fs=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
 FileInfoByHandle current;
 if(!GetFileInformationByHandle(fs.SafeFileHandle,out current))throw new IOException("Cannot identify session file");
 long generation=logGeneration;
 if(path!=file || fs.Length<pos || current.volume!=logIdentity.volume ||
    current.indexHigh!=logIdentity.indexHigh || current.indexLow!=logIdentity.indexLow){
  logGeneration++;ResetMetrics();logIdentity=current;file=path;
 }
 if(fs.Length==pos)return;
 bool skipped=fs.Length-pos>2097152;
 if(skipped){logGeneration++;ResetMetrics();file=path;pos=fs.Length-2097152;}
 fs.Position=pos;
 // Advance only through complete UTF-8 records. A writer may split a character.
 long end=fs.Length;
 fs.Position=end-1;
 if(fs.ReadByte()!=10){
  long cursor=end;
  byte[] chunk=new byte[8192];
  while(cursor>pos){
   int size=(int)Math.Min(cursor-pos,chunk.Length);cursor-=size;fs.Position=cursor;
   if(fs.Read(chunk,0,size)!=size)return;
   int sep=Array.LastIndexOf(chunk,(byte)10,size-1,size);
   if(sep>=0){end=cursor+sep+1;break;}
   if(cursor==pos)return;
  }
 }
 fs.Position=pos;
 using(var sr=new BinaryReader(fs)){
 var block=sr.ReadBytes((int)(end-pos));if(block.Length!=end-pos)return;string[] parts=System.Text.Encoding.UTF8.GetString(block).Split('\n');pos=end;
 pending=parts.Last();
 for(int i=skipped?1:0;i<parts.Length-1;i++)Parse(parts[i],generation!=logGeneration);
 }}
 }
 string ContextPct {get{return cap>0?(100d*used/cap).ToString("0.#")+"%":"—";}}
}






