using System;
internal static class GreetingClock {
 // 09:00, 12:00, 21:00 local time. Only during that hour, once per slot.
 public static long Due(DateTime now,long last,bool enabled,bool available){
  if(!enabled||!available||(now.Hour!=9&&now.Hour!=12&&now.Hour!=21))return 0;
  long slot=now.Date.Ticks/TimeSpan.TicksPerHour+now.Hour;
  return slot>last?slot:0;
 }
}
