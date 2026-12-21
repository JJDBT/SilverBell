using System;

internal static class GreetingClockTest
{
 private static int _passed;
 private static int _failed;

 private static long SlotOf(DateTime t)
 {
  return t.Date.Ticks / TimeSpan.TicksPerHour + t.Hour;
 }

 private static void Check(string name, bool ok)
 {
  if (ok) { _passed++; Console.WriteLine("PASS " + name); }
  else { _failed++; Console.WriteLine("FAIL " + name); }
 }

 private static void Expect(string name, DateTime now, long last, bool enabled, bool available, long expected)
 {
  long actual = GreetingClock.Due(now, last, enabled, available);
  if (actual == expected) { _passed++; Console.WriteLine("PASS " + name); }
  else
  {
   _failed++;
   Console.WriteLine("FAIL " + name + " expected=" + expected + " actual=" + actual);
  }
 }

 private static void ExpectZero(string name, DateTime now, long last, bool enabled, bool available)
 {
  Expect(name, now, last, enabled, available, 0);
 }

 private static void HourBoundaries()
 {
  DateTime d = new DateTime(2026, 1, 5);

  Expect("08:59:59.9999999 before 09", d.AddHours(8).AddMinutes(59).AddSeconds(59).AddTicks(TimeSpan.TicksPerSecond - 1), 0, true, true, 0);
  Expect("09:00:00.0000001 at 09", d.AddHours(9).AddTicks(1), 0, true, true, SlotOf(d.AddHours(9)));
  Expect("09:30 inside 09", d.AddHours(9).AddMinutes(30), 0, true, true, SlotOf(d.AddHours(9)));
  Expect("09:59:59.9999999 end of 09", d.AddHours(9).AddMinutes(59).AddSeconds(59).AddTicks(TimeSpan.TicksPerSecond - 1), 0, true, true, SlotOf(d.AddHours(9)));
  Expect("10:00:00.0000001 after 09", d.AddHours(10).AddTicks(1), 0, true, true, 0);

  Expect("11:59 before 12", d.AddHours(11).AddMinutes(59), 0, true, true, 0);
  Expect("12:00:00.0000001 at 12", d.AddHours(12).AddTicks(1), 0, true, true, SlotOf(d.AddHours(12)));
  Expect("12:59:59.9999999 end of 12", d.AddHours(12).AddMinutes(59).AddSeconds(59).AddTicks(TimeSpan.TicksPerSecond - 1), 0, true, true, SlotOf(d.AddHours(12)));
  Expect("13:00:00.0000001 after 12", d.AddHours(13).AddTicks(1), 0, true, true, 0);

  Expect("20:59 before 21", d.AddHours(20).AddMinutes(59), 0, true, true, 0);
  Expect("21:00:00.0000001 at 21", d.AddHours(21).AddTicks(1), 0, true, true, SlotOf(d.AddHours(21)));
  Expect("21:59:59.9999999 end of 21", d.AddHours(21).AddMinutes(59).AddSeconds(59).AddTicks(TimeSpan.TicksPerSecond - 1), 0, true, true, SlotOf(d.AddHours(21)));
  Expect("22:00:00.0000001 after 21", d.AddHours(22).AddTicks(1), 0, true, true, 0);

  Expect("00:00 midnight", d, 0, true, true, 0);
  Expect("08:00 start of day", d.AddHours(8), 0, true, true, 0);
  Expect("23:59 end of day", d.AddHours(23).AddMinutes(59), 0, true, true, 0);
 }

 private static void BusyDeferral()
 {
  DateTime nine = new DateTime(2026, 1, 5, 9, 15, 0);
  DateTime nineLate = new DateTime(2026, 1, 5, 9, 45, 0);

  ExpectZero("busy at 09 returns 0", nine, 0, true, false);
  Expect("retry later same hour after busy sends", nineLate, 0, true, true, SlotOf(nine));

  DateTime twelve = new DateTime(2026, 1, 6, 12, 0, 0);
  DateTime twelveLate = new DateTime(2026, 1, 6, 12, 30, 0);
  ExpectZero("busy at 12 returns 0", twelve, 0, true, false);
  Expect("busy at 12 does not consume slot", twelveLate, 0, true, true, SlotOf(twelve));

  long nineSlot = SlotOf(nine);
  ExpectZero("busy at 12 after 09 send returns 0", twelve, nineSlot, true, false);
  Expect("deferred 12 sends once free", twelveLate, nineSlot, true, true, SlotOf(twelve));

  ExpectZero("busy at 21 returns 0", new DateTime(2026, 1, 6, 21, 0, 0), 0, true, false);
 }

 private static void Disabled()
 {
  DateTime nine = new DateTime(2026, 1, 5, 9, 0, 0);
  DateTime twelve = new DateTime(2026, 1, 5, 12, 0, 0);
  DateTime nineNext = new DateTime(2026, 1, 6, 9, 0, 0);

  ExpectZero("disabled at 09", nine, 0, false, true);
  ExpectZero("disabled at 12", twelve, 0, false, true);
  ExpectZero("disabled at 21", new DateTime(2026, 1, 5, 21, 0, 0), 0, false, true);
  ExpectZero("disabled and busy", nine, 0, false, false);
  ExpectZero("disabled next day after prior day send", nineNext, SlotOf(nine), false, true);
 }

 private static void DuplicatePrevention()
 {
  DateTime nine = new DateTime(2026, 1, 5, 9, 0, 0);
  DateTime nineLater = new DateTime(2026, 1, 5, 9, 45, 0);
  long slot = SlotOf(nine);

  long first = GreetingClock.Due(nine, 0, true, true);
  Check("first call at 09 returns slot", first == slot);

  ExpectZero("same timestamp twice", nine, first, true, true);
  ExpectZero("later in same hour after send", nineLater, first, true, true);
  ExpectZero("last equal to slot", nine, slot, true, true);
  ExpectZero("last ahead of slot", nine, slot + 1, true, true);

  DateTime noon = new DateTime(2026, 1, 5, 12, 0, 0);
  long noonSlot = GreetingClock.Due(noon, first, true, true);
  Check("12 after 09 returns next slot", noonSlot == SlotOf(noon) && noonSlot > first);
  ExpectZero("12 duplicate blocked", new DateTime(2026, 1, 5, 12, 20, 0), noonSlot, true, true);

  DateTime night = new DateTime(2026, 1, 5, 21, 0, 0);
  long nightSlot = GreetingClock.Due(night, noonSlot, true, true);
  Check("21 after 12 returns next slot", nightSlot == SlotOf(night) && nightSlot > noonSlot);
  ExpectZero("21 duplicate blocked", new DateTime(2026, 1, 5, 21, 59, 0), nightSlot, true, true);
 }

 private static void NextDay()
 {
  DateTime day1Nine = new DateTime(2026, 1, 5, 9, 0, 0);
  DateTime day2Nine = new DateTime(2026, 1, 6, 9, 0, 0);
  long s1 = SlotOf(day1Nine);

  Expect("next day 09 returns new slot", day2Nine, s1, true, true, SlotOf(day2Nine));
  Check("next day slot is 24 ahead", SlotOf(day2Nine) == s1 + 24);

  DateTime day1NineLater = new DateTime(2026, 1, 5, 9, 30, 0);
  Expect("next day after 09:30 send still returns slot", day2Nine, SlotOf(day1NineLater), true, true, SlotOf(day2Nine));

  long night = SlotOf(new DateTime(2026, 1, 5, 21, 0, 0));
  Expect("day1 21 then day2 09", day2Nine, night, true, true, SlotOf(day2Nine));
  Check("day2 09 slot is 12 after day1 21", SlotOf(day2Nine) == night + 12);

  Expect("day2 12 after day2 09", new DateTime(2026, 1, 6, 12, 0, 0), SlotOf(day2Nine), true, true, SlotOf(new DateTime(2026, 1, 6, 12, 0, 0)));
 }

 private static void ClockRollback()
 {
  DateTime day1Nine = new DateTime(2026, 1, 5, 9, 0, 0);
  DateTime day1Night = new DateTime(2026, 1, 5, 21, 0, 0);
  DateTime day2Nine = new DateTime(2026, 1, 6, 9, 0, 0);

  long day2Slot = SlotOf(day2Nine);
  ExpectZero("clock back one day to 09", day1Nine, day2Slot, true, true);
  ExpectZero("clock back one day to 21", day1Night, day2Slot, true, true);

  long nightSlot = SlotOf(day1Night);
  ExpectZero("clock back 21 to 12 same day", new DateTime(2026, 1, 5, 12, 0, 0), nightSlot, true, true);
  ExpectZero("clock back 21 to 09 same day", day1Nine, nightSlot, true, true);

  long twelveSlot = SlotOf(new DateTime(2026, 1, 5, 12, 0, 0));
  ExpectZero("clock back 12 to 09 same day", day1Nine, twelveSlot, true, true);

  ExpectZero("last far future blocks", day1Nine, long.MaxValue, true, true);
 }

 private static int Main()
 {
  HourBoundaries();
  BusyDeferral();
  Disabled();
  DuplicatePrevention();
  NextDay();
  ClockRollback();

  Console.WriteLine("Tests passed: " + _passed + ", failed: " + _failed);
  return _failed == 0 ? 0 : 1;
 }
}
