using System;

public static class BubbleEase
{
    private const double RestScale = 0.78;
    private const double ScaleDurationMs = 320.0;
    private const double AlphaInMs = 120.0;
    private const double AlphaOutMs = 280.0;
    private const double Overshoot = 0.14;

    public static float Scale(double ageMs)
    {
        if (double.IsNaN(ageMs) || ageMs <= 0.0)
        {
            return (float)RestScale;
        }

        if (ageMs >= ScaleDurationMs)
        {
            return 1f;
        }

        double t = ageMs / ScaleDurationMs;
        double bump = Math.Sin(Math.PI * t);
        bump *= bump;

        double value = RestScale
            + (1.0 - RestScale) * SmoothStep(t)
            + Overshoot * bump;

        if (value > 1.06)
        {
            value = 1.06;
        }

        return (float)value;
    }

    public static float Alpha(double ageMs, double totalMs)
    {
        if (double.IsNaN(ageMs) || double.IsNaN(totalMs)
            || totalMs <= 0.0 || ageMs <= 0.0 || ageMs >= totalMs)
        {
            return 0f;
        }

        double fadeIn = SmoothStep(ageMs / AlphaInMs);
        double fadeOut = SmoothStep((totalMs - ageMs) / AlphaOutMs);
        double alpha = Math.Min(fadeIn, fadeOut);

        if (alpha <= 0.0)
        {
            return 0f;
        }

        if (alpha >= 1.0)
        {
            return 1f;
        }

        return (float)alpha;
    }

    private static double SmoothStep(double t)
    {
        if (double.IsNaN(t) || t <= 0.0)
        {
            return 0.0;
        }

        if (t >= 1.0)
        {
            return 1.0;
        }

        return t * t * (3.0 - 2.0 * t);
    }
}
