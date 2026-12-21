using System;
using System.Globalization;

static class LimitTests
{
    static int passed;
    static int failed;
    delegate void TestCase();

    static int Main()
    {
        Run("CompactJsonMapsWindowsAndTimestamps", CompactJsonMapsWindowsAndTimestamps);
        Run("OlderSamplesAndEqualTimestamps", OlderSamplesAndEqualTimestamps);
        Run("ExpiredSamplesDoNotCount", ExpiredSamplesDoNotCount);
        Run("PrimaryWeeklyOrderAndOrderIndependence", PrimaryWeeklyOrderAndOrderIndependence);
        Run("UnknownAndInvalidValuesIgnored", UnknownAndInvalidValuesIgnored);
        Run("MalformedResetFallsBackToZero", MalformedResetFallsBackToZero);
        Run("LowBoundaryAtFifteenPercent", LowBoundaryAtFifteenPercent);

        Console.WriteLine("Passed: " + passed + ", Failed: " + failed);
        return failed == 0 ? 0 : 1;
    }

    static void Run(string name, TestCase test)
    {
        try
        {
            test();
            passed++;
            Console.WriteLine("PASS " + name);
        }
        catch (Exception ex)
        {
            failed++;
            Console.WriteLine("FAIL " + name + ": " + ex.Message);
        }
    }

    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    static void CheckDouble(double expected, double actual, string label)
    {
        if (Math.Abs(expected - actual) > 0.000001)
            throw new Exception(label + ": expected " + expected.ToString(CultureInfo.InvariantCulture) + ", got " + actual.ToString(CultureInfo.InvariantCulture));
    }

    static void CheckLong(long expected, long actual, string label)
    {
        if (expected != actual)
            throw new Exception(label + ": expected " + expected.ToString(CultureInfo.InvariantCulture) + ", got " + actual.ToString(CultureInfo.InvariantCulture));
    }

    static void CheckTime(DateTime expected, DateTime actual, string label)
    {
        if (expected != actual)
            throw new Exception(label + ": expected " + expected.ToString("o", CultureInfo.InvariantCulture) + ", got " + actual.ToString("o", CultureInfo.InvariantCulture));
    }

    static void CheckText(string expected, string actual, string label)
    {
        if (expected != actual)
            throw new Exception(label + ": expected '" + expected + "', got '" + actual + "'");
    }

    static void CheckWindow(Limits.Window window, double pct, long reset, DateTime stamp, bool valid, string label)
    {
        CheckDouble(pct, window.pct, label + " pct");
        CheckLong(reset, window.reset, label + " reset");
        CheckTime(stamp, window.stamp, label + " stamp");
        Check(valid == window.Valid, label + " Valid: expected " + valid + ", got " + window.Valid);
    }

    static void CompactJsonMapsWindowsAndTimestamps()
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        long shortReset = now + 600;
        long weeklyReset = now + 7200;
        DateTime t1 = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        Limits limits = new Limits();

        Check(!limits.Low, "fresh Limits should not be low");
        CheckText("\u2014", limits.shortTerm.ToString(), "fresh short text");
        CheckText("\u2014", limits.weekly.ToString(), "fresh weekly text");

        string line = "{\"type\":\"synthetic\",\"rate_limits\":{\"primary\":{\"used_percent\":25.5,\"window_minutes\":300,\"resets_at\":" + shortReset + "},\"secondary\":{\"used_percent\":40,\"window_minutes\":10080,\"resets_at\":" + weeklyReset + "}}}";
        limits.Read(line, t1);

        CheckWindow(limits.shortTerm, 74.5, shortReset, t1, true, "short");
        CheckText("74.5%", limits.shortTerm.ToString(), "short text");
        CheckWindow(limits.weekly, 60, weeklyReset, t1, true, "weekly");
        CheckText("60%", limits.weekly.ToString(), "weekly text");
        Check(!limits.Low, "74.5% and 60% should not be low");
    }

    static void OlderSamplesAndEqualTimestamps()
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        long shortReset = now + 600;
        long weeklyReset = now + 7200;
        long laterShortReset = now + 900;
        long laterWeeklyReset = now + 9000;
        DateTime t1 = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        DateTime tOld = t1.AddSeconds(-1);
        DateTime tMid = t1.AddSeconds(5);
        DateTime t2 = t1.AddSeconds(10);
        Limits limits = new Limits();

        string initial = "{\"rate_limits\":{\"primary\":{\"used_percent\":20,\"window_minutes\":300,\"resets_at\":" + shortReset + "},\"secondary\":{\"used_percent\":30,\"window_minutes\":10080,\"resets_at\":" + weeklyReset + "}}}";
        limits.Read(initial, t1);

        string older = "{\"rate_limits\":{\"primary\":{\"used_percent\":99,\"window_minutes\":300,\"resets_at\":" + laterShortReset + "},\"secondary\":{\"used_percent\":99,\"window_minutes\":10080,\"resets_at\":" + laterWeeklyReset + "}}}";
        limits.Read(older, tOld);
        CheckWindow(limits.shortTerm, 80, shortReset, t1, true, "short after older sample");
        CheckWindow(limits.weekly, 70, weeklyReset, t1, true, "weekly after older sample");

        string shortOnlyAtT2 = "{\"rate_limits\":{\"primary\":{\"used_percent\":25,\"window_minutes\":300,\"resets_at\":" + shortReset + "}}}";
        limits.Read(shortOnlyAtT2, t2);
        CheckWindow(limits.shortTerm, 75, shortReset, t2, true, "short at t2");
        CheckWindow(limits.weekly, 70, weeklyReset, t1, true, "weekly untouched by short-only sample");

        string mixedTime = "{\"rate_limits\":{\"primary\":{\"used_percent\":80,\"window_minutes\":300,\"resets_at\":" + laterShortReset + "},\"secondary\":{\"used_percent\":80,\"window_minutes\":10080,\"resets_at\":" + laterWeeklyReset + "}}}";
        limits.Read(mixedTime, tMid);
        CheckWindow(limits.shortTerm, 75, shortReset, t2, true, "short rejects sample older than t2");
        CheckWindow(limits.weekly, 20, laterWeeklyReset, tMid, true, "weekly accepts sample newer than t1");

        string equalTime = "{\"rate_limits\":{\"primary\":{\"used_percent\":10,\"window_minutes\":300,\"resets_at\":" + laterShortReset + "},\"secondary\":{\"used_percent\":10,\"window_minutes\":10080,\"resets_at\":" + laterWeeklyReset + "}}}";
        limits.Read(equalTime, t2);
        CheckWindow(limits.shortTerm, 90, laterShortReset, t2, true, "short accepts equal timestamp");
        CheckWindow(limits.weekly, 90, laterWeeklyReset, t2, true, "weekly accepts newer timestamp");
    }

    static void ExpiredSamplesDoNotCount()
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        long pastReset = now - 3600;
        long futureReset = now + 3600;
        DateTime t1 = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        DateTime t2 = t1.AddMinutes(1);
        DateTime t3 = t1.AddMinutes(2);

        Limits limits = new Limits();
        string expired = "{\"rate_limits\":{\"primary\":{\"used_percent\":95,\"window_minutes\":300,\"resets_at\":" + pastReset + "},\"secondary\":{\"used_percent\":90,\"window_minutes\":10080,\"resets_at\":" + pastReset + "}}}";
        limits.Read(expired, t1);

        CheckWindow(limits.shortTerm, 5, pastReset, t1, false, "expired short");
        CheckWindow(limits.weekly, 10, pastReset, t1, false, "expired weekly");
        CheckText("\u2014", limits.shortTerm.ToString(), "expired short text");
        CheckText("\u2014", limits.weekly.ToString(), "expired weekly text");
        Check(!limits.Low, "expired low readings should not set Low");

        string recovered = "{\"rate_limits\":{\"primary\":{\"used_percent\":95,\"window_minutes\":300,\"resets_at\":" + futureReset + "},\"secondary\":{\"used_percent\":90,\"window_minutes\":10080,\"resets_at\":" + futureReset + "}}}";
        limits.Read(recovered, t2);
        CheckWindow(limits.shortTerm, 5, futureReset, t2, true, "recovered short");
        CheckWindow(limits.weekly, 10, futureReset, t2, true, "recovered weekly");
        Check(limits.Low, "valid 5% short reading should be low");

        Limits mixed = new Limits();
        string expiredLowWithValidWeekly = "{\"rate_limits\":{\"primary\":{\"used_percent\":95,\"window_minutes\":300,\"resets_at\":" + pastReset + "},\"secondary\":{\"used_percent\":80,\"window_minutes\":10080,\"resets_at\":" + futureReset + "}}}";
        mixed.Read(expiredLowWithValidWeekly, t3);
        CheckWindow(mixed.shortTerm, 5, pastReset, t3, false, "expired low short");
        CheckWindow(mixed.weekly, 20, futureReset, t3, true, "valid weekly");
        Check(!mixed.Low, "expired short must not contribute to Low");
    }

    static void PrimaryWeeklyOrderAndOrderIndependence()
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        long shortReset = now + 600;
        long weeklyReset = now + 7200;
        DateTime t1 = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        Limits primaryWeekly = new Limits();
        string weeklyPrimary = "{\"rate_limits\":{\"primary\":{\"used_percent\":70,\"window_minutes\":10080,\"resets_at\":" + weeklyReset + "},\"secondary\":{\"used_percent\":10,\"window_minutes\":300,\"resets_at\":" + shortReset + "}}}";
        primaryWeekly.Read(weeklyPrimary, t1);
        CheckWindow(primaryWeekly.shortTerm, 90, shortReset, t1, true, "primary-weekly short");
        CheckWindow(primaryWeekly.weekly, 30, weeklyReset, t1, true, "primary-weekly weekly");

        Limits secondaryWeekly = new Limits();
        string weeklySecondary = "{\"rate_limits\":{\"primary\":{\"used_percent\":10,\"window_minutes\":300,\"resets_at\":" + shortReset + "},\"secondary\":{\"used_percent\":70,\"window_minutes\":10080,\"resets_at\":" + weeklyReset + "}}}";
        secondaryWeekly.Read(weeklySecondary, t1);
        CheckWindow(secondaryWeekly.shortTerm, 90, shortReset, t1, true, "secondary-weekly short");
        CheckWindow(secondaryWeekly.weekly, 30, weeklyReset, t1, true, "secondary-weekly weekly");
    }

    static void UnknownAndInvalidValuesIgnored()
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        long shortReset = now + 600;
        long weeklyReset = now + 7200;
        DateTime t1 = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        DateTime t2 = t1.AddMinutes(1);
        Limits limits = new Limits();

        string baseline = "{\"rate_limits\":{\"primary\":{\"used_percent\":20,\"window_minutes\":300,\"resets_at\":" + shortReset + "},\"secondary\":{\"used_percent\":30,\"window_minutes\":10080,\"resets_at\":" + weeklyReset + "}}}";
        limits.Read(baseline, t1);

        string highPercentAndUnknownWindow = "{\"rate_limits\":{\"primary\":{\"used_percent\":101,\"window_minutes\":300,\"resets_at\":" + shortReset + "},\"secondary\":{\"used_percent\":30,\"window_minutes\":60,\"resets_at\":" + weeklyReset + "}}}";
        limits.Read(highPercentAndUnknownWindow, t2);
        CheckWindow(limits.shortTerm, 80, shortReset, t1, true, "short after >100 percent");
        CheckWindow(limits.weekly, 70, weeklyReset, t1, true, "weekly after unknown window");

        string negativeAndQuoted = "{\"rate_limits\":{\"primary\":{\"used_percent\":-1,\"window_minutes\":300,\"resets_at\":" + shortReset + "},\"secondary\":{\"used_percent\":\"30\",\"window_minutes\":10080,\"resets_at\":" + weeklyReset + "}}}";
        limits.Read(negativeAndQuoted, t2);
        CheckWindow(limits.shortTerm, 80, shortReset, t1, true, "short after negative percent");
        CheckWindow(limits.weekly, 70, weeklyReset, t1, true, "weekly after quoted percent");

        string malformedAndMissing = "{\"rate_limits\":{\"primary\":{\"used_percent\":25.5.6,\"window_minutes\":300,\"resets_at\":" + shortReset + "},\"secondary\":{\"used_percent\":30,\"resets_at\":" + weeklyReset + "}}}";
        limits.Read(malformedAndMissing, t2);
        CheckWindow(limits.shortTerm, 80, shortReset, t1, true, "short after malformed percent");
        CheckWindow(limits.weekly, 70, weeklyReset, t1, true, "weekly after missing window");

        string badWindowForms = "{\"rate_limits\":{\"primary\":{\"used_percent\":20,\"window_minutes\":0300,\"resets_at\":" + shortReset + "},\"secondary\":{\"used_percent\":30,\"window_minutes\":-10080,\"resets_at\":" + weeklyReset + "}}}";
        limits.Read(badWindowForms, t2);
        CheckWindow(limits.shortTerm, 80, shortReset, t1, true, "short after zero-padded window");
        CheckWindow(limits.weekly, 70, weeklyReset, t1, true, "weekly after negative window");

        string missingRateLimits = "{\"type\":\"synthetic\",\"payload\":{\"primary\":{\"used_percent\":99,\"window_minutes\":300,\"resets_at\":" + shortReset + "}}}";
        limits.Read(missingRateLimits, t2);
        CheckWindow(limits.shortTerm, 80, shortReset, t1, true, "short after missing rate_limits");
        CheckWindow(limits.weekly, 70, weeklyReset, t1, true, "weekly after missing rate_limits");
    }

    static void MalformedResetFallsBackToZero()
    {
        DateTime t1 = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        Limits limits = new Limits();

        string line = "{\"rate_limits\":{\"primary\":{\"used_percent\":20,\"window_minutes\":300,\"resets_at\":\"later\"}}}";
        limits.Read(line, t1);

        CheckWindow(limits.shortTerm, 80, 0, t1, true, "malformed reset short");
        CheckText("80%", limits.shortTerm.ToString(), "malformed reset text");
        Check(!limits.weekly.Valid, "weekly should remain unset");

        string zeroReset = "{\"rate_limits\":{\"primary\":{\"used_percent\":20,\"window_minutes\":300,\"resets_at\":0}}}";
        limits.Read(zeroReset, t1);
        CheckWindow(limits.shortTerm, 80, 0, t1, true, "explicit zero reset short");
    }

    static void LowBoundaryAtFifteenPercent()
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        long shortReset = now + 600;
        long weeklyReset = now + 7200;
        DateTime t1 = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        Limits atBoundary = new Limits();
        string exactlyFifteen = "{\"rate_limits\":{\"primary\":{\"used_percent\":85,\"window_minutes\":300,\"resets_at\":" + shortReset + "},\"secondary\":{\"used_percent\":84,\"window_minutes\":10080,\"resets_at\":" + weeklyReset + "}}}";
        atBoundary.Read(exactlyFifteen, t1);
        CheckWindow(atBoundary.shortTerm, 15, shortReset, t1, true, "exact 15 short");
        CheckWindow(atBoundary.weekly, 16, weeklyReset, t1, true, "16 weekly");
        Check(atBoundary.Low, "15% short should be low");
        CheckText("15%", atBoundary.shortTerm.ToString(), "15% text");

        Limits above = new Limits();
        string aboveFifteen = "{\"rate_limits\":{\"primary\":{\"used_percent\":84.99,\"window_minutes\":300,\"resets_at\":" + shortReset + "},\"secondary\":{\"used_percent\":84,\"window_minutes\":10080,\"resets_at\":" + weeklyReset + "}}}";
        above.Read(aboveFifteen, t1);
        CheckWindow(above.shortTerm, 15.01, shortReset, t1, true, "15.01 short");
        CheckWindow(above.weekly, 16, weeklyReset, t1, true, "16 weekly with short above");
        Check(!above.Low, "15.01% short should not be low");

        Limits below = new Limits();
        string belowFifteen = "{\"rate_limits\":{\"primary\":{\"used_percent\":85.01,\"window_minutes\":300,\"resets_at\":" + shortReset + "},\"secondary\":{\"used_percent\":84,\"window_minutes\":10080,\"resets_at\":" + weeklyReset + "}}}";
        below.Read(belowFifteen, t1);
        CheckWindow(below.shortTerm, 14.99, shortReset, t1, true, "14.99 short");
        Check(below.Low, "14.99% short should be low");

        Limits weeklyAtBoundary = new Limits();
        string weeklyFifteen = "{\"rate_limits\":{\"primary\":{\"used_percent\":84,\"window_minutes\":300,\"resets_at\":" + shortReset + "},\"secondary\":{\"used_percent\":85,\"window_minutes\":10080,\"resets_at\":" + weeklyReset + "}}}";
        weeklyAtBoundary.Read(weeklyFifteen, t1);
        CheckWindow(weeklyAtBoundary.shortTerm, 16, shortReset, t1, true, "16 short with weekly boundary");
        CheckWindow(weeklyAtBoundary.weekly, 15, weeklyReset, t1, true, "exact 15 weekly");
        Check(weeklyAtBoundary.Low, "15% weekly should be low");

        Limits weeklyAbove = new Limits();
        string weeklyAboveFifteen = "{\"rate_limits\":{\"primary\":{\"used_percent\":84,\"window_minutes\":300,\"resets_at\":" + shortReset + "},\"secondary\":{\"used_percent\":84.99,\"window_minutes\":10080,\"resets_at\":" + weeklyReset + "}}}";
        weeklyAbove.Read(weeklyAboveFifteen, t1);
        CheckWindow(weeklyAbove.shortTerm, 16, shortReset, t1, true, "16 short with weekly above");
        CheckWindow(weeklyAbove.weekly, 15.01, weeklyReset, t1, true, "15.01 weekly");
        Check(!weeklyAbove.Low, "15.01% weekly should not be low");

        Limits zero = new Limits();
        string zeroPercent = "{\"rate_limits\":{\"primary\":{\"used_percent\":100,\"window_minutes\":300,\"resets_at\":" + shortReset + "}}}";
        zero.Read(zeroPercent, t1);
        CheckWindow(zero.shortTerm, 0, shortReset, t1, true, "exact 0 short");
        Check(zero.Low, "0% valid short should be low");
    }
}
