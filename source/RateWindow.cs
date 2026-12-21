using System;
using System.Collections.Generic;
internal sealed class RateWindow {
 struct Slice {public long end,tokens,ms;}
 readonly Queue<Slice> recent=new Queue<Slice>();
 public long Tokens{get;private set;}
 public long Ms{get;private set;}
 public int Count{get{return recent.Count;}}
 public double Rate{get{return Ms==0?0:1000.0*Tokens/Ms;}}
 long latest;
 public void Reset(){recent.Clear();Tokens=Ms=latest=0;}
 public bool Add(long end,long tokens,long ms){
  if(end<=latest||tokens<8||ms<250||ms>1800000)return false;
  while(Count>=5||(Count>0&&end-recent.Peek().end>60000)){
   var old=recent.Dequeue();Tokens-=old.tokens;Ms-=old.ms;
  }
  latest=end;Tokens+=tokens;Ms+=ms;
  recent.Enqueue(new Slice{end=end,tokens=tokens,ms=ms});return true;
 }
}
