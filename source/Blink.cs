using System;

public static class Blink
{
    private const long FirstBlinkMs = 1150L;
    private const int CloseMs = 85;
    private const int HoldMs = 48;
    private const int OpenMs = 130;
    private const int BlinkMs = CloseMs + HoldMs + OpenMs;
    private const int DoubleGapMs = 330;
    private const int PrimaryBlinkCount = 32;

    private static readonly long[] Starts;
    private static readonly long CycleMs;

    static Blink()
    {
        long[] starts = new long[PrimaryBlinkCount * 2];
        int count = 0;
        long cursor = 0L;
        uint state = 0x6D2B79F5u;

        for (int i = 0; i < PrimaryBlinkCount; i++)
        {
            starts[count++] = cursor;

            if ((i % 7) == 3)
            {
                starts[count++] = cursor + DoubleGapMs;
            }

            long gap = 2300L + (long)(Next(ref state) % 2501u);
            cursor += gap;
        }

        Starts = new long[count];
        Array.Copy(starts, Starts, count);
        CycleMs = cursor;
    }

    public static double Closure(long ms)
    {
        if (ms < FirstBlinkMs)
        {
            return 0.0;
        }

        long position = (ms - FirstBlinkMs) % CycleMs;
        int index = FindLatestStart(position);
        long elapsed = position - Starts[index];

        if (elapsed >= BlinkMs)
        {
            return 0.0;
        }

        if (elapsed < CloseMs)
        {
            double x = (double)elapsed / CloseMs;
            return 0.5 - 0.5 * Math.Cos(Math.PI * x);
        }

        if (elapsed < CloseMs + HoldMs)
        {
            return 1.0;
        }

        double y = (double)(elapsed - CloseMs - HoldMs) / OpenMs;
        return 0.5 + 0.5 * Math.Cos(Math.PI * y);
    }

    private static uint Next(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return state;
    }

    private static int FindLatestStart(long position)
    {
        int low = 0;
        int high = Starts.Length - 1;
        int result = 0;

        while (low <= high)
        {
            int middle = low + ((high - low) / 2);

            if (Starts[middle] <= position)
            {
                result = middle;
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return result;
    }
}
