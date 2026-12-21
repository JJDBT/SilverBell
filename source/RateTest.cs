using System;

internal static class RateTest
{
    static int passed;
    static int failed;

    static void Check(bool condition, string name)
    {
        if (condition) { passed++; }
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    static void CheckEq(long actual, long expected, string name)
    {
        Check(actual == expected, name + " (expected " + expected + ", got " + actual + ")");
    }

    static void CheckClose(double actual, double expected, double eps, string name)
    {
        Check(Math.Abs(actual - expected) <= eps, name + " (expected " + expected + ", got " + actual + ")");
    }

    static void Run(string name, Action test)
    {
        try { test(); }
        catch (Exception ex) { failed++; Console.WriteLine("ERROR: " + name + ": " + ex.Message); }
    }

    static void TestInitialState()
    {
        var w = new RateWindow();
        CheckEq(w.Tokens, 0, "initial Tokens");
        CheckEq(w.Ms, 0, "initial Ms");
        CheckEq(w.Count, 0, "initial Count");
        CheckClose(w.Rate, 0, 1e-9, "initial Rate");
    }

    static void TestBoundaryAcceptance()
    {
        var w = new RateWindow();
        Check(w.Add(1, 8, 250), "accept min tokens/ms and end=1");
        CheckEq(w.Count, 1, "count after min add");
        CheckEq(w.Tokens, 8, "tokens after min add");
        CheckEq(w.Ms, 250, "ms after min add");
        CheckClose(w.Rate, 32.0, 1e-9, "rate min add");
    }

    static void TestMaxMsBoundary()
    {
        var w = new RateWindow();
        Check(w.Add(10, 100, 1800000), "accept ms==1800000");
        CheckEq(w.Ms, 1800000, "ms at max boundary");
    }

    static void TestNegativeSamples()
    {
        var w = new RateWindow();
        Check(!w.Add(1, 7, 250), "reject tokens<8");
        Check(!w.Add(1, 0, 250), "reject tokens==0");
        Check(!w.Add(1, -5, 250), "reject negative tokens");
        Check(!w.Add(1, 8, 249), "reject ms<250");
        Check(!w.Add(1, 8, 0), "reject ms==0");
        Check(!w.Add(1, 8, -1), "reject negative ms");
        Check(!w.Add(1, 8, 1800001), "reject ms>1800000");
        CheckEq(w.Count, 0, "no slices after rejected samples");
        CheckEq(w.Tokens, 0, "no tokens after rejected samples");
        CheckEq(w.Ms, 0, "no ms after rejected samples");
    }

    static void TestMonotonicEnd()
    {
        var w = new RateWindow();
        Check(!w.Add(0, 10, 300), "reject end==0 against initial latest 0");
        Check(!w.Add(-5, 10, 300), "reject negative end");
        Check(w.Add(100, 10, 300), "accept end=100");
        Check(!w.Add(100, 10, 300), "reject duplicate end");
        Check(!w.Add(99, 10, 300), "reject decreasing end");
        CheckEq(w.Count, 1, "count unchanged after monotonic rejects");
        CheckEq(w.Tokens, 10, "tokens unchanged after monotonic rejects");
        CheckEq(w.Ms, 300, "ms unchanged after monotonic rejects");
    }

    static void TestRollingWindow()
    {
        var w = new RateWindow();
        Check(w.Add(1000, 100, 1000), "rolling first");
        Check(w.Add(61000, 50, 500), "accept exactly 60000 gap");
        CheckEq(w.Count, 2, "exact 60000 gap retained");
        CheckEq(w.Tokens, 150, "tokens retained at 60000 gap");
        CheckEq(w.Ms, 1500, "ms retained at 60000 gap");

        Check(w.Add(61001, 20, 250), "accept 60001 gap from oldest");
        CheckEq(w.Count, 2, "oldest evicted when gap>60000");
        CheckEq(w.Tokens, 70, "tokens after eviction");
        CheckEq(w.Ms, 750, "ms after eviction");
    }

    static void TestMaxFiveSlices()
    {
        var w = new RateWindow();
        for (int i = 1; i <= 6; i++)
        {
            Check(w.Add(i * 1000, i * 10, 250 + i), "add slice " + i);
        }
        CheckEq(w.Count, 5, "count capped at 5");
        CheckEq(w.Tokens, 20 + 30 + 40 + 50 + 60, "tokens reflect last five");
        CheckEq(w.Ms, 252 + 253 + 254 + 255 + 256, "ms reflect last five");
    }

    static void TestWeightedRate()
    {
        var w = new RateWindow();
        Check(w.Add(1000, 100, 1000), "weighted first");
        Check(w.Add(2000, 300, 3000), "weighted second");
        CheckClose(w.Rate, 100.0, 1e-9, "weighted aggregate rate");

        w.Reset();
        Check(w.Add(1000, 10, 1000), "weighted asymmetric first");
        Check(w.Add(2000, 1000, 250), "weighted asymmetric second");
        CheckClose(w.Rate, 808.0, 1e-9, "weighted rate != simple average");
    }

    static void TestReset()
    {
        var w = new RateWindow();
        w.Add(100000, 500, 1000);
        w.Reset();
        CheckEq(w.Count, 0, "reset clears Count");
        CheckEq(w.Tokens, 0, "reset clears Tokens");
        CheckEq(w.Ms, 0, "reset clears Ms");
        CheckClose(w.Rate, 0, 1e-9, "reset rate zero");
        Check(w.Add(1, 10, 500), "after reset end may restart lower");
        CheckEq(w.Count, 1, "count after reset add");
    }

    static int Main()
    {
        Run("InitialState", TestInitialState);
        Run("BoundaryAcceptance", TestBoundaryAcceptance);
        Run("MaxMsBoundary", TestMaxMsBoundary);
        Run("NegativeSamples", TestNegativeSamples);
        Run("MonotonicEnd", TestMonotonicEnd);
        Run("RollingWindow", TestRollingWindow);
        Run("MaxFiveSlices", TestMaxFiveSlices);
        Run("WeightedRate", TestWeightedRate);
        Run("Reset", TestReset);

        Console.WriteLine("passed=" + passed + " failed=" + failed);
        return failed == 0 ? 0 : 1;
    }
}
