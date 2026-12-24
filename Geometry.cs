using OpenTK.Mathematics;

namespace PixelLab;

/// <summary>
/// Builds CPU-side vertex arrays where each vertex stores 6 floats:
/// (X, Y) position + (R, G, B, A) vertex color.
/// </summary>
internal sealed class Geometry
{
    public readonly List<float> Data = new();

    // Every vertex occupies 6 floats (2 for position + 4 for RGBA color).
    public int Count => Data.Count / 6;

    /// <summary>
    /// Adds a single colored vertex to the buffer.
    /// </summary>
    public void Vertex(Vector2 position, Vector4 color)
    {
        Data.Add(position.X);
        Data.Add(position.Y);
        Data.Add(color.X);
        Data.Add(color.Y);
        Data.Add(color.Z);
        Data.Add(color.W);
    }

    public void Point(Vector2 position, Vector4 color) => Vertex(position, color);

    /// <summary>
    /// Adds a line segment (2 vertices) with a uniform color.
    /// </summary>
    public void Line(Vector2 a, Vector2 b, Vector4 color)
    {
        Vertex(a, color);
        Vertex(b, color);
    }

    /// <summary>
    /// Adds a line segment with per-vertex colors (smooth gradient in Fragment Shader).
    /// </summary>
    public void Line(Vector2 a, Vector2 b, Vector4 colorA, Vector4 colorB)
    {
        Vertex(a, colorA);
        Vertex(b, colorB);
    }

    /// <summary>
    /// Adds a filled triangle with a single color.
    /// </summary>
    public void Triangle(Vector2 a, Vector2 b, Vector2 c, Vector4 color)
    {
        Vertex(a, color);
        Vertex(b, color);
        Vertex(c, color);
    }

    /// <summary>
    /// Adds a filled triangle with different Vertex Colors at each corner.
    /// </summary>
    public void Triangle(
        Vector2 a, Vector2 b, Vector2 c,
        Vector4 colorA, Vector4 colorB, Vector4 colorC)
    {
        Vertex(a, colorA);
        Vertex(b, colorB);
        Vertex(c, colorC);
    }

    /// <summary>
    /// Adds a filled quad built from two triangles.
    /// </summary>
    public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Vector4 color)
    {
        Triangle(a, b, c, color);
        Triangle(a, c, d, color);
    }

    /// <summary>
    /// Adds an axis-aligned filled rectangle.
    /// </summary>
    public void Rect(float x, float y, float width, float height, Vector4 color)
    {
        Quad(
            new Vector2(x, y),
            new Vector2(x + width, y),
            new Vector2(x + width, y + height),
            new Vector2(x, y + height),
            color);
    }

    /// <summary>
    /// Adds a rectangle with a smooth vertical Vertex Color gradient.
    /// </summary>
    public void GradientRect(
        float x, float y, float width, float height,
        Vector4 bottomColor, Vector4 topColor)
    {
        var bl = new Vector2(x, y);
        var br = new Vector2(x + width, y);
        var tr = new Vector2(x + width, y + height);
        var tl = new Vector2(x, y + height);

        Triangle(bl, br, tr, bottomColor, bottomColor, topColor);
        Triangle(bl, tr, tl, bottomColor, topColor, topColor);
    }

    /// <summary>
    /// Adds a filled circle approximated by triangles around its center.
    /// </summary>
    public void Circle(Vector2 center, float radius, Vector4 color, int sides = 48)
    {
        Ellipse(center, radius, radius, color, sides);
    }

    /// <summary>
    /// Adds a filled circle with a radial Vertex Color gradient (center -> edge).
    /// </summary>
    public void GradientCircle(
        Vector2 center, float radius,
        Vector4 centerColor, Vector4 edgeColor,
        int sides = 48)
    {
        for (int i = 0; i < sides; i++)
        {
            float a = MathHelper.TwoPi * i / sides;
            float b = MathHelper.TwoPi * (i + 1) / sides;

            Vector2 pA = center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * radius;
            Vector2 pB = center + new Vector2(MathF.Cos(b), MathF.Sin(b)) * radius;

            Triangle(center, pA, pB, centerColor, edgeColor, edgeColor);
        }
    }

    /// <summary>
    /// Adds a filled ellipse with horizontal radius rx and vertical radius ry.
    /// </summary>
    public void Ellipse(Vector2 center, float rx, float ry, Vector4 color, int sides = 56)
    {
        for (int i = 0; i < sides; i++)
        {
            float a = MathHelper.TwoPi * i / sides;
            float b = MathHelper.TwoPi * (i + 1) / sides;

            Vector2 pA = center + new Vector2(MathF.Cos(a) * rx, MathF.Sin(a) * ry);
            Vector2 pB = center + new Vector2(MathF.Cos(b) * rx, MathF.Sin(b) * ry);

            Triangle(center, pA, pB, color);
        }
    }

    /// <summary>
    /// Adds a hollow circular ring with the given thickness.
    /// </summary>
    public void Ring(Vector2 center, float radius, float width, Vector4 color, int sides = 56)
    {
        EllipseRing(center, radius, radius, width, color, sides);
    }

    /// <summary>
    /// Adds a hollow elliptical ring (used for matching elliptical planet orbits).
    /// </summary>
    public void EllipseRing(
        Vector2 center, float rx, float ry, float width,
        Vector4 color, int sides = 64)
    {
        float innerRx = MathF.Max(0.001f, rx - width);
        float innerRy = MathF.Max(0.001f, ry - width);

        for (int i = 0; i < sides; i++)
        {
            float a = MathHelper.TwoPi * i / sides;
            float b = MathHelper.TwoPi * (i + 1) / sides;

            float cosA = MathF.Cos(a), sinA = MathF.Sin(a);
            float cosB = MathF.Cos(b), sinB = MathF.Sin(b);

            Vector2 outerA = center + new Vector2(cosA * rx, sinA * ry);
            Vector2 outerB = center + new Vector2(cosB * rx, sinB * ry);
            Vector2 innerA = center + new Vector2(cosA * innerRx, sinA * innerRy);
            Vector2 innerB = center + new Vector2(cosB * innerRx, sinB * innerRy);

            Quad(outerA, outerB, innerB, innerA, color);
        }
    }

    /// <summary>
    /// Connects a sequence of points into line segments.
    /// </summary>
    public void Polyline(IReadOnlyList<Vector2> points, Vector4 color, bool close = false)
    {
        for (int i = 0; i < points.Count - 1; i++)
        {
            Line(points[i], points[i + 1], color);
        }

        if (close && points.Count > 2)
        {
            Line(points[^1], points[0], color);
        }
    }
}
