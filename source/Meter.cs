using System;
using System.Runtime.InteropServices;
using System.IO;
using System.Threading.Tasks;

internal static partial class SelectedChat {
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern long sqlite3_column_int64(IntPtr stmt,int index);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_bind_text(IntPtr stmt,int index,byte[] text,int length,IntPtr destructor);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_bind_int64(IntPtr stmt,int index,long value);
 // Only event timestamps and start/end flags leave SQLite.
 internal static long StreamMs(string file,string id,long from,long until){
  if(string.IsNullOrEmpty(id)||until<=from||until-from>1800000)return 0;
  IntPtr db=IntPtr.Zero,st=IntPtr.Zero;
  try{
   if(sqlite3_open_v2(Utf(file),out db,1,IntPtr.Zero)!=0)return 0;
   const string sql=@"SELECT ts*1000+ts_nanos/1000000, instr(feedback_log_body,'}:handle_output_item_done: ')>0,
      CASE WHEN instr(feedback_log_body,'}:handle_output_item_done: ToolCall:')>0 THEN 3
           WHEN instr(feedback_log_body,'Output item item_type=""message""')>0 THEN 1
           WHEN instr(feedback_log_body,'Output item item_type=""reasoning""')>0 THEN 2
           WHEN instr(feedback_log_body,'Output item item_type=""custom_tool_call""')>0
             OR instr(feedback_log_body,'Output item item_type=""function_call""')>0 THEN 3 ELSE 0 END
     FROM logs WHERE thread_id=?1 AND ts BETWEEN ?2 AND ?3
     AND target='codex_core::stream_events_utils'
     AND (instr(feedback_log_body,'Output item item_type=')>0 OR instr(feedback_log_body,'}:handle_output_item_done: ToolCall:')>0)
     ORDER BY ts,ts_nanos,id LIMIT 129";
   if(sqlite3_prepare_v2(db,Utf(sql),-1,out st,IntPtr.Zero)!=0)return 0;
   if(sqlite3_bind_text(st,1,Utf(id),-1,new IntPtr(-1))!=0||sqlite3_bind_int64(st,2,from/1000)!=0||sqlite3_bind_int64(st,3,until/1000)!=0)return 0;
   long begin=0,end=0,total=0,kind=0;int rc,rows=0;
   while((rc=sqlite3_step(st))==100){
    long at=sqlite3_column_int64(st,0);
    if(++rows>128)return 0;
    if(at<from||at>until)continue;
    long type=sqlite3_column_int64(st,2);
    if(type==0)return 0;
    if(sqlite3_column_int64(st,1)==0){
     if(kind!=0)return 0;
     kind=type;begin=at;
    }else{
     if(kind!=type||at<begin)return 0;
     total+=at-begin;end=at;kind=0;
    }
   }
   if(rc!=101||kind!=0||total<250||until-end>1500)return 0;
   return total;
  }catch(DllNotFoundException){return 0;}catch(EntryPointNotFoundException){return 0;}
  finally{if(st!=IntPtr.Zero)sqlite3_finalize(st);if(db!=IntPtr.Zero)sqlite3_close(db);}
 }
}
partial class Dragon {
 readonly RateWindow rates=new RateWindow();
 long outCount,measuredMs,reasoning;
 int serial;
 DateTime countedAt,accepted;
 bool waitingTool,measuring;
 sealed class Sample {
  public long from,to,tokens,thought;
  public DateTime time;
 }
 readonly System.Collections.Generic.Queue<Sample> samples=new System.Collections.Generic.Queue<Sample>();
 void ClearSpeed(){
  workShown=workPending=false;spokeAt=DateTime.MinValue;serial++;last=accepted=DateTime.MinValue;measuredMs=outCount=reasoning=0;speed=0;waitingTool=false;
  rates.Reset();samples.Clear();
 }
 void Record(long count,long thought,DateTime until){
  var from=start;
  if(count<=0||until<=last)return;
  last=until;
  if(count<8||from==DateTime.MinValue||until<=from||thought>count)return;
  long end=new DateTimeOffset(until).ToUnixTimeMilliseconds(),begin=new DateTimeOffset(from).ToUnixTimeMilliseconds();
  if(end-begin<250||end-begin>1800000)return;
  if(samples.Count>=5)samples.Dequeue();
  samples.Enqueue(new Sample{from=begin,to=end,tokens=count,thought=thought,time=until});
 }
 async void Measure(){
  if(measuring||samples.Count==0)return;
  measuring=true;
  try{
   string db=Path.Combine(Path.GetDirectoryName(root),"logs_2.sqlite");
   while(!IsDisposed&&samples.Count>0){
    int captured=serial;string id=selected;var part=samples.Dequeue();
    for(int attempt=0;attempt<3;attempt++){
     if(attempt>0)await Task.Delay(attempt*400);
     if(IsDisposed||captured!=serial||id!=selected)break;
     long duration=await Task.Run(()=>SelectedChat.StreamMs(db,id,part.from,part.to));
     if(IsDisposed||captured!=serial||id!=selected)break;
     if(duration>0){
      if(rates.Add(part.to,part.tokens,duration)){
       measuredMs=duration;outCount=part.tokens;reasoning=part.thought;accepted=part.time;speed=rates.Rate;
      }
      break;
     }
     if(samples.Count>0||(DateTime.UtcNow-part.time).TotalSeconds>12)break;
    }
   }
  }finally{measuring=false;}
 }
 string Rate{
  get{
   if(sample>=0&&speed>0)return "≈"+speed.ToString("0.#")+" t/s";
   double elapsed=(DateTime.UtcNow-accepted).TotalSeconds;
   if(speed<=0||accepted!=last||aborted||elapsed<0||elapsed>(active?12:5))return "— t/s";
   return "≈"+speed.ToString(speed>=100?"0":"0.0")+" t/s";
  }
 }
}


