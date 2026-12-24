using OpenTK.Mathematics;

namespace PixelLab;

/// <summary>
/// Rasterization algorithms studied in IT381 Computer Graphics labs:
/// DDA, Bresenham, Composite (All-Octant) Bresenham, Midpoint Circle, and Midpoint Ellipse.
/// Each method returns integer grid coordinates representing rasterized pixels.
/// </summary>
internal static class RasterAlgorithms
{
    /// <summary>
    /// DDA (Digital Differential Analyzer) Line Algorithm.
    /// Increments along the dominant axis with floating-point steps and rounds each point.
    /// </summary>
    public static List<Vector2> Dda(Vector2 start, Vector2 end)
    {
        float dx = end.X - start.X;
        float dy = end.Y - start.Y;
        int steps = Math.Max(1, (int)MathF.Ceiling(MathF.Max(MathF.Abs(dx), MathF.Abs(dy))));

        float xInc = dx / steps;
        float yInc = dy / steps;

        float x = start.X;
        float y = start.Y;

        var points = new List<Vector2>(steps + 1);
        for (int i = 0; i <= steps; i++)
        {
            points.Add(new Vector2(MathF.Round(x), MathF.Round(y)));
            x += xInc;
            y += yInc;
        }

        return points;
    }

    /// <summary>
    /// Classic integer Bresenham Line Algorithm.
    /// Handles steep slopes and reversed endpoints while preserving start -> end order.
    /// </summary>
    public static List<Vector2> Bresenham(Vector2 start, Vector2 end)
    {
        int x0 = (int)MathF.Round(start.X);
        int y0 = (int)MathF.Round(start.Y);
        int x1 = (int)MathF.Round(end.X);
        int y1 = (int)MathF.Round(end.Y);

        bool steep = Math.Abs(y1 - y0) > Math.Abs(x1 - x0);
        if (steep)
        {
            (x0, y0) = (y0, x0);
            (x1, y1) = (y1, x1);
        }

        bool reversed = x0 > x1;
        if (reversed)
        {
            (x0, x1) = (x1, x0);
            (y0, y1) = (y1, y0);
        }

        int dx = x1 - x0;
        int dy = Math.Abs(y1 - y0);
        int stepY = y0 < y1 ? 1 : -1;

        // Initial decision parameter: p = 2*dy - dx
        int p = 2 * dy - dx;
        int y = y0;

        var points = new List<Vector2>(dx + 1);
        for (int x = x0; x <= x1; x++)
        {
            points.Add(steep ? new Vector2(y, x) : new Vector2(x, y));

            if (p >= 0)
            {
                y += stepY;
                p -= 2 * dx;
            }
            p += 2 * dy;
        }

        if (reversed)
        {
            points.Reverse();
        }

        return points;
    }

    /// <summary>
    /// Composite (All-Octant) Bresenham Line Algorithm.
    /// Uses signed steps (sx, sy) and a single error term to handle all 8 octants directly.
    /// </summary>
    public static List<Vector2> CompositeBresenham(Vector2 start, Vector2 end)
    {
        int x0 = (int)MathF.Round(start.X);
        int y0 = (int)MathF.Round(start.Y);
        int x1 = (int)MathF.Round(end.X);
        int y1 = (int)MathF.Round(end.Y);

        int dx = Math.Abs(x1 - x0);
        int dy = Math.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1;
        int sy = y0 < y1 ? 1 : -1;
        int error = dx - dy;

        var points = new List<Vector2>();
        while (true)
        {
            points.Add(new Vector2(x0, y0));
            if (x0 == x1 && y0 == y1)
            {
                break;
            }

            int e2 = 2 * error;
            if (e2 > -dy)
            {
                error -= dy;
                x0 += sx;
            }
            if (e2 < dx)
            {
                error += dx;
                y0 += sy;
            }
        }

        return points;
    }

    /// <summary>
    /// Midpoint Circle Algorithm.
    /// Computes points in one octant using integer decision parameter p = 1 - r,
    /// then plots all 8 symmetric points around the center.
    /// </summary>
    public static List<Vector2> MidpointCircle(Vector2 center, int radius)
    {
        radius = Math.Max(1, radius);
        int cx = (int)MathF.Round(center.X);
        int cy = (int)MathF.Round(center.Y);

        int x = 0;
        int y = radius;
        int p = 1 - radius;

        var visited = new HashSet<(int, int)>();
        var points = new List<Vector2>();

        void AddPoint(int px, int py)
        {
            if (visited.Add((px, py)))
            {
                points.Add(new Vector2(cx + px, cy + py));
            }
        }

        while (x <= y)
        {
            // 8-way circle symmetry
            AddPoint(x, y);
            AddPoint(y, x);
            AddPoint(-x, y);
            AddPoint(-y, x);
            AddPoint(x, -y);
            AddPoint(y, -x);
            AddPoint(-x, -y);
            AddPoint(-y, -x);

            x++;
            if (p < 0)
            {
                p += 2 * x + 1;
            }
            else
            {
                y--;
                p += 2 * (x - y) + 1;
            }
        }

        return points;
    }

    /// <summary>
    /// Midpoint Ellipse Algorithm.
    /// Splits the first quadrant into Region 1 (slope > -1) and Region 2 (slope <= -1),
    /// then reflects every sample across all 4 quadrants.
    /// </summary>
    public static List<Vector2> MidpointEllipse(Vector2 center, int rx, int ry)
    {
        rx = Math.Max(1, rx);
        ry = Math.Max(1, ry);
        int cx = (int)MathF.Round(center.X);
        int cy = (int)MathF.Round(center.Y);

        long rx2 = (long)rx * rx;
        long ry2 = (long)ry * ry;

        double x = 0;
        double y = ry;
        double dx = 0;
        double dy = 2.0 * rx2 * y;

        var visited = new HashSet<(int, int)>();
        var points = new List<Vector2>();

        void AddSymmetry(int px, int py)
        {
            foreach (var q in new[] { (px, py), (-px, py), (px, -py), (-px, -py) })
            {
                if (visited.Add(q))
                {
                    points.Add(new Vector2(cx + q.Item1, cy + q.Item2));
                }
            }
        }

        // Region 1: move primarily along X until tangent slope reaches -1
        double p1 = ry2 - rx2 * ry + 0.25 * rx2;
        while (dx < dy)
        {
            AddSymmetry((int)x, (int)y);
            x++;
            dx += 2.0 * ry2;

            if (p1 < 0)
            {
                p1 += ry2 + dx;
            }
            else
            {
                y--;
                dy -= 2.0 * rx2;
                p1 += ry2 + dx - dy;
            }
        }

        // Region 2: move primarily along Y until y reaches 0
        double p2 = ry2 * (x + 0.5) * (x + 0.5) + rx2 * (y - 1) * (y - 1) - rx2 * ry2;
        while (y >= 0)
        {
            AddSymmetry((int)x, (int)y);
            y--;
            dy -= 2.0 * rx2;

            if (p2 > 0)
            {
                p2 += rx2 - dy;
            }
            else
            {
                x++;
                dx += 2.0 * ry2;
                p2 += rx2 - dy + dx;
            }
        }

        return points;
    }
}
