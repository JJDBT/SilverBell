using System;
public static class KeyRhythm {
 // Time-based strokes. A short relaxed contact followed by a slower lift and a quick press.
 public const int Steps=48;
 static readonly int[] beats={0,224,432,656,871,1110,1327,1531,1770,1990,2236,2442,2650};
 static readonly double[] heights={.83,1,.85,.92,.76,.96,1,.82,.91,.96,.84,.78};
 public static int Frame(long ms,bool right){
  int cycle=beats[beats.Length-1], t=(int)((ms%cycle+cycle)%cycle);
  int i=right?1:0;
  while(i+2<beats.Length-1 && t>=beats[i+2])i+=2;
  int start=beats[i],end=i+2<beats.Length?beats[i+2]:cycle+beats[1];
  if(t<start){i=beats.Length-2;start=beats[i]-cycle;end=beats[1];}
  double v=(t-start)/(double)(end-start);
  double u=v<.57?v/.57:(1-v)/.43;
  return (int)Math.Round(Steps*heights[i]*(.5-.5*Math.Cos(Math.PI*u)));
 }
}
