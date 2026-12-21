using System;

internal static class TimingTest
{
    static int passed, failed;

    static void Check(string name, bool ok)
    {
        if (ok) { passed++; Console.WriteLine("PASS " + name); }
        else { failed++; Console.WriteLine("FAIL " + name); }
    }

    static void ExpectAt(string name, CelTiming t, long ms, bool repeat, int expected)
    {
        int actual = t.At(ms, repeat);
        Check(name + " [" + ms + (repeat ? ", repeat" : "") + "] => " + expected,
              actual == expected);
    }

    static void ExpectThrows(string name, Action action)
    {
        try
        {
            action();
            Check(name + " throws ArgumentException", false);
        }
        catch (ArgumentException)
        {
            Check(name + " throws ArgumentException", true);
        }
        catch (Exception ex)
        {
            Check(name + " throws ArgumentException (got " + ex.GetType().Name + ")", false);
        }
    }

    static void Main()
    {
        CelTiming basic = new CelTiming(new int[] { 1, 2, 3 }, new int[] { 30, 15, 15 });
        Check("Duration == 2000", basic.Duration == 2000);

        ExpectAt("negative clamps to 0", basic, -5, false, 1);
        ExpectAt("start", basic, 0, false, 1);
        ExpectAt("last ms of first", basic, 999, false, 1);
        ExpectAt("first ms of second", basic, 1000, false, 2);
        ExpectAt("last ms of second", basic, 1499, false, 2);
        ExpectAt("first ms of third", basic, 1500, false, 3);
        ExpectAt("last ms of clip", basic, 1999, false, 3);

        ExpectAt("hold-last at Duration", basic, 2000, false, 3);
        ExpectAt("hold-last far past", basic, 999999, false, 3);

        ExpectAt("loop at Duration wraps", basic, 2000, true, 1);
        ExpectAt("loop mid", basic, 3500, true, 3);
        ExpectAt("loop exact multiple", basic, 4000, true, 1);
        ExpectAt("loop negative", basic, -100, true, 1);
        ExpectAt("loop far", basic, 10000001500L, true, 3);

        CelTiming rounded = new CelTiming(new int[] { 5, 6, 7 }, new int[] { 1, 1, 1 });
        Check("rounded Duration == 100", rounded.Duration == 100);
        ExpectAt("rounded boundary before", rounded, 33, false, 5);
        ExpectAt("rounded boundary at 34", rounded, 34, false, 6);
        ExpectAt("rounded boundary at 66", rounded, 66, false, 6);
        ExpectAt("rounded boundary at 67", rounded, 67, false, 7);
        ExpectAt("rounded end", rounded, 99, false, 7);
        ExpectAt("rounded hold-last", rounded, 100, false, 7);
        ExpectAt("rounded loop wrap", rounded, 134, true, 6);

        CelTiming single = new CelTiming(new int[] { 16 }, new int[] { 3 });
        Check("single Duration == 100", single.Duration == 100);
        ExpectAt("single hold-last", single, 500, false, 16);
        ExpectAt("single loop", single, 350, true, 16);

        ExpectThrows("null frames", delegate { new CelTiming(null, new int[] { 1 }); });
        ExpectThrows("null ticks", delegate { new CelTiming(new int[] { 1 }, null); });
        ExpectThrows("empty arrays", delegate { new CelTiming(new int[0], new int[0]); });
        ExpectThrows("length mismatch", delegate { new CelTiming(new int[] { 1, 2 }, new int[] { 1 }); });
        ExpectThrows("id 0", delegate { new CelTiming(new int[] { 0 }, new int[] { 1 }); });
        ExpectThrows("id 17", delegate { new CelTiming(new int[] { 17 }, new int[] { 1 }); });
        ExpectThrows("tick 0", delegate { new CelTiming(new int[] { 1 }, new int[] { 0 }); });
        ExpectThrows("negative tick", delegate { new CelTiming(new int[] { 1 }, new int[] { -1 }); });

        Console.WriteLine("Passed: " + passed + " Failed: " + failed);
        Environment.ExitCode = failed == 0 ? 0 : 1;
    }
}
