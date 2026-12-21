using System;

internal static class WindowStateTest
{
    private static int passed;
    private static int failed;

    private static int Main()
    {
        Run("absent desktop clears memory only after three misses", TestAbsent);
        Run("changed desktop resets retry", TestChangedDesktop);
        Run("retry timing gates launch", TestRetryTiming);
        Run("disabled blocks launch without consuming retry", TestDisabled);
        Run("running blocks launch without consuming retry", TestRunning);
        Run("paused blocks launch without consuming retry", TestPaused);

        Console.WriteLine("RESULT passed=" + passed + " failed=" + failed);
        return failed == 0 ? 0 : 1;
    }

    private static void Run(string name, Action test)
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

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new Exception(message);
        }
    }

    private static void TestAbsent()
    {
        WindowState state = new WindowState();

        Check(!state.ShouldLaunch(null, false, false, true, 100), "null desktop must not launch");
        Check(!state.ShouldLaunch("", false, false, true, 200), "empty desktop must not launch");
        Check(state.ShouldLaunch("A", false, false, true, 300), "non-empty desktop launches");
        Check(!state.ShouldLaunch("", false, false, true, 400), "absent 1 returns false");
        Check(!state.ShouldLaunch("", false, false, true, 500), "absent 2 returns false");
        Check(!state.ShouldLaunch("A", false, false, true, 400), "two absents keep retry");

        Check(!state.ShouldLaunch("", false, false, true, 500), "absent 1 returns false");
        Check(!state.ShouldLaunch("", false, false, true, 600), "absent 2 returns false");
        Check(!state.ShouldLaunch("", false, false, true, 700), "absent 3 returns false");
        Check(state.ShouldLaunch("A", false, false, true, 400), "three absents clear previous and retry");
        Check(!state.ShouldLaunch("A", false, false, true, 6399), "retry re-armed after relaunch");
    }

    private static void TestChangedDesktop()
    {
        WindowState state = new WindowState();

        Check(state.ShouldLaunch("A", false, false, true, 1000), "A launches");
        Check(!state.ShouldLaunch("A", false, false, true, 2000), "A blocked before retry");
        Check(state.ShouldLaunch("B", false, false, true, 2000), "B launches on change before old retry");
        Check(!state.ShouldLaunch("B", false, false, true, 7999), "B blocked before own retry");
        Check(state.ShouldLaunch("A", false, false, true, 7999), "A relaunches on change before B retry");
        Check(!state.ShouldLaunch("A", false, false, true, 13998), "A blocked before new retry");
        Check(state.ShouldLaunch("A", false, false, true, 13999), "A launches at exact retry");
    }

    private static void TestRetryTiming()
    {
        WindowState state = new WindowState();

        Check(state.ShouldLaunch("A", false, false, true, 1000), "launch at t=1000");
        Check(!state.ShouldLaunch("A", false, false, true, 6999), "blocked one ms before retry");
        Check(state.ShouldLaunch("A", false, false, true, 7000), "launch at exact retry boundary");
        Check(!state.ShouldLaunch("A", false, false, true, 12999), "blocked before second retry");
        Check(state.ShouldLaunch("A", false, false, true, 13000), "launch at second boundary");
        Check(!state.ShouldLaunch("A", false, false, true, 18999), "blocked before third retry");
        Check(state.ShouldLaunch("A", false, false, true, 19000), "launch at third boundary");

        WindowState large = new WindowState();
        Check(large.ShouldLaunch("A", false, false, true, 3000000000L), "launch with long timestamp");
        Check(!large.ShouldLaunch("A", false, false, true, 3000005999L), "blocked before long retry");
        Check(large.ShouldLaunch("A", false, false, true, 3000006000L), "launch at long retry boundary");
    }

    private static void TestDisabled()
    {
        WindowState state = new WindowState();

        Check(!state.ShouldLaunch("A", false, false, false, 1000), "disabled cannot launch");
        Check(state.ShouldLaunch("A", false, false, true, 1000), "enabled launches at same time");
        Check(!state.ShouldLaunch("A", false, false, false, 7000), "disabled blocked at retry boundary");
        Check(state.ShouldLaunch("A", false, false, true, 7000), "enabled launches at boundary");
        Check(!state.ShouldLaunch("A", false, false, false, 8000), "disabled during cooldown");
        Check(!state.ShouldLaunch("A", false, false, true, 12999), "cooldown preserved while disabled");
        Check(state.ShouldLaunch("A", false, false, true, 13000), "launch after cooldown");
    }

    private static void TestRunning()
    {
        WindowState state = new WindowState();

        Check(!state.ShouldLaunch("A", true, false, true, 500), "running cannot launch");
        Check(state.ShouldLaunch("A", false, false, true, 500), "not running launches at same time");
        Check(!state.ShouldLaunch("A", true, false, true, 6500), "running blocked at retry boundary");
        Check(state.ShouldLaunch("A", false, false, true, 6500), "not running launches at boundary");
        Check(!state.ShouldLaunch("A", true, false, true, 7000), "running during cooldown");
        Check(!state.ShouldLaunch("A", false, false, true, 12499), "cooldown preserved while running");
        Check(state.ShouldLaunch("A", false, false, true, 12500), "launch after cooldown");
    }

    private static void TestPaused()
    {
        WindowState state = new WindowState();

        Check(!state.ShouldLaunch("A", false, true, true, 500), "paused cannot launch");
        Check(state.ShouldLaunch("A", false, false, true, 500), "unpaused launches at same time");
        Check(!state.ShouldLaunch("A", false, true, true, 6500), "paused blocked at retry boundary");
        Check(state.ShouldLaunch("A", false, false, true, 6500), "unpaused launches at boundary");
        Check(!state.ShouldLaunch("A", false, true, true, 7000), "paused during cooldown");
        Check(!state.ShouldLaunch("A", false, false, true, 12499), "cooldown preserved while paused");
        Check(state.ShouldLaunch("A", false, false, true, 12500), "launch after cooldown");
    }
}
