using System;
internal sealed class CelTiming {
 readonly int[] ids,ends;
 public readonly int Duration;
 public CelTiming(int[] frames,int[] ticks){
  if(frames==null||ticks==null||frames.Length==0||frames.Length!=ticks.Length)throw new ArgumentException();
  ids=(int[])frames.Clone();ends=new int[ticks.Length];int total=0;
  for(int i=0;i<ids.Length;i++){
   if(ids[i]<1||ids[i]>16||ticks[i]<=0)throw new ArgumentException();
   total=checked(total+ticks[i]);ends[i]=checked((total*1000+29)/30);
  }
  Duration=ends[ends.Length-1];
 }
 public int At(long ms,bool repeat=false){
  if(ms<0)ms=0;if(repeat)ms%=Duration;
  for(int i=0;i<ends.Length;i++)if(ms<ends[i])return ids[i];
  return ids[ids.Length-1];
 }
}
