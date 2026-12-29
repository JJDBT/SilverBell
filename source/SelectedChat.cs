using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Text;
using System.Collections.Generic;

internal static partial class SelectedChat {
 const string Lib="winsqlite3.dll";
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_open_v2(byte[] name,out IntPtr db,int flags,IntPtr vfs);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_prepare_v2(IntPtr db,byte[] sql,int length,out IntPtr statement,IntPtr tail);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_step(IntPtr statement);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr sqlite3_column_text16(IntPtr statement,int col);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_finalize(IntPtr statement);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_close(IntPtr db);
 static byte[] Utf(string s){return Encoding.UTF8.GetBytes(s+"\0");}
 internal static string Id(string value){
  if(string.IsNullOrWhiteSpace(value))return "";
  string route=value.Trim();
  if(route.StartsWith("\"")||route.StartsWith("{")){
   try{
    var parsed=new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(route);
    var obj=parsed as Dictionary<string,object>;object raw;
    route=obj!=null&&obj.TryGetValue("route",out raw)?raw as string:parsed as string;
   }catch(ArgumentException){return "";}catch(InvalidOperationException){return "";}
  }
  var m=Regex.Match(route??"",@"^/local/([0-9a-fA-F]{8}-(?:[0-9a-fA-F]{4}-){3}[0-9a-fA-F]{12})(?:[/?#]|$)",RegexOptions.CultureInvariant);
  return m.Success?m.Groups[1].Value.ToLowerInvariant():"";
 }
 internal static string Resolve(IEnumerable<string> rows,int windows){
  if(windows!=1)return "";
  string chosen="";
  foreach(var row in rows){
   string id=Id(row);
   if(id==""||chosen!=""&&chosen!=id)return "";
   chosen=id;
  }
  return chosen;
 }
 internal static string Read(string dbFile){
  IntPtr db=IntPtr.Zero,st=IntPtr.Zero;
  try{
   if(sqlite3_open_v2(Utf(dbFile),out db,1,IntPtr.Zero)!=0)return null;
   var query=Utf("SELECT value FROM settings WHERE key='desktop-last-route-v1'");
   if(sqlite3_prepare_v2(db,query,-1,out st,IntPtr.Zero)!=0)return null;
   var routes=new List<string>();int result;
   while((result=sqlite3_step(st))==100)routes.Add(Marshal.PtrToStringUni(sqlite3_column_text16(st,0)));
   return result==101?Resolve(routes,1):null;
  }catch(DllNotFoundException){return "";}catch(EntryPointNotFoundException){return "";}
  finally{if(st!=IntPtr.Zero)sqlite3_finalize(st);if(db!=IntPtr.Zero)sqlite3_close(db);}
 }
}
partial class Dragon{
 string selected="";
 DateTime retry,latestRow;
 string pathForSelection="";
 void ResetMetrics(){
  typingPreview=false;
  doneAt=-10000;turnSerial++;turnId=null;ClearTools();
  latestRow=DateTime.MinValue;unread=false;lowUntil=0;pendingAlert="";began=-10000;ClearSpeed();countedAt=DateTime.MinValue;pos=used=cap=0;speed=0;note=pending=file="";finish=activity=start=last=eventTime=celebrate=bonusEnd=DateTime.MinValue;
  active=aborted=false;limits=new Limits();
 }
 void Follow(string id){
  var now=DateTime.UtcNow;
  if(id==null)id="";
  if(selected!=id){
   ResetMetrics();awake=clock.ElapsedMilliseconds;selected=id;pathForSelection="";retry=DateTime.MinValue;
  }
  if(id.Length==0)return;
  if(pathForSelection==""&&now>=retry){
   retry=now.AddSeconds(1);
   if(Directory.Exists(root)){
    foreach(var f in Directory.EnumerateFiles(root,"rollout-*-"+id+".jsonl",SearchOption.AllDirectories)){
     if(pathForSelection!=""){pathForSelection="";return;}
     pathForSelection=f;
    }
   }
  }
  if(pathForSelection!=""){
   bool wasActive=active;DateTime priorEnd=finish,before=eventTime;bool wasLow=limits.Low;long oldUsed=used;bool fresh=file==pathForSelection;long priorGeneration=logGeneration;
   try{ReadLog(pathForSelection);}catch(FileNotFoundException){ResetMetrics();pathForSelection="";return;}
   if(Busy)awake=clock.ElapsedMilliseconds;
   Measure();
   if(!fresh&&limits.Low)lowUntil=clock.ElapsedMilliseconds+7000;
   if(fresh&&priorGeneration==logGeneration)Observe(wasActive||finish>priorEnd,before,wasLow,oldUsed);
  }
 }
}



