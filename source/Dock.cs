using System.Drawing;

public static class Dock
{
    public static Point Snap(Point p, Size pet, Rectangle area, int threshold)
    {
        long left = area.Left;
        long top = area.Top;
        long right = (long)area.Left + area.Width;
        long bottom = (long)area.Top + area.Height;
        long width = pet.Width > 0 ? pet.Width : 0;
        long height = pet.Height > 0 ? pet.Height : 0;

        long minX = left;
        long maxX = right - width;
        long minY = top;
        long maxY = bottom - height;

        long x = Clamp(p.X, minX, maxX);
        long y = Clamp(p.Y, minY, maxY);

        if (threshold >= 0)
        {
            if (maxX >= minX)
            {
                long leftDistance = x - minX;
                long rightDistance = maxX - x;
                long bestDistance = long.MaxValue;

                if (leftDistance <= threshold && leftDistance < bestDistance)
                {
                    bestDistance = leftDistance;
                    x = minX;
                }

                if (rightDistance <= threshold && rightDistance < bestDistance)
                {
                    x = maxX;
                }
            }

            if (maxY >= minY)
            {
                long topDistance = y - minY;
                long bottomDistance = maxY - y;
                long bestDistance = long.MaxValue;

                if (topDistance <= threshold && topDistance < bestDistance)
                {
                    bestDistance = topDistance;
                    y = minY;
                }

                if (bottomDistance <= threshold && bottomDistance < bestDistance)
                {
                    y = maxY;
                }
            }
        }

        return new Point((int)x, (int)y);
    }

    private static long Clamp(long value, long min, long max)
    {
        if (max < min)
        {
            return min;
        }

        if (value < min)
        {
            return min;
        }

        if (value > max)
        {
            return max;
        }

        return value;
    }
}
