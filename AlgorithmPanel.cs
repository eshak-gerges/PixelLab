using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace PixelLab;

/// <summary>
/// Manages and renders the right-hand Rasterization Algorithms Visualizer panel.
/// Uses one shared coordinate mapping (GridToWorld / WorldToGrid) so mouse clicks
/// always align accurately with the plotted raster grid and circles stay circular.
/// </summary>
internal sealed class AlgorithmPanel
{
    public int AlgorithmIndex { get; private set; }
    public Vector2 StartPoint { get; private set; } = new(-28, -18);
    public Vector2 EndPoint { get; private set; } = new(28, 18);
    public int CircleRadius { get; private set; } = 22;
    public int EllipseRx { get; private set; } = 32;
    public int EllipseRy { get; private set; } = 18;
    public float RevealTime { get; private set; }

    public string AlgorithmName => AlgorithmIndex switch
    {
        0 => "[1] DDA Line",
        1 => "[2] Bresenham Line",
        2 => "[3] Composite Bresenham",
        3 => "[4] Midpoint Circle",
        _ => "[5] Midpoint Ellipse"
    };

    public string ParametersSummary => AlgorithmIndex switch
    {
        < 3 => $"Start({StartPoint.X:0},{StartPoint.Y:0}) -> End({EndPoint.X:0},{EndPoint.Y:0})",
        3 => $"Center(0,0) R={CircleRadius}",
        _ => $"Center(0,0) Rx={EllipseRx} Ry={EllipseRy}"
    };

    public void SelectAlgorithm(int index)
    {
        AlgorithmIndex = Math.Clamp(index, 0, 4);
        RevealTime = 0f;
    }

    public void RestartReveal() => RevealTime = 0f;

    public void AdvanceReveal(float dt) => RevealTime += dt;

    private readonly struct PanelLayout
    {
        public readonly float PanelLeft;
        public readonly float PanelRight;
        public readonly float CenterX;
        public readonly float CenterY;
        public readonly float CellSize;
        public readonly float HeaderY;
        public readonly float HeaderHeight;
        public readonly float PillStartX;
        public readonly float PillY;
        public readonly float PillWidth;
        public readonly float PillHeight;
        public readonly float PillGap;
        public readonly Vector2 StatusDotPos;

        public PanelLayout(float aspect)
        {
            PanelLeft = 0.055f;
            PanelRight = aspect - 0.055f;
            float panelWidth = MathF.Max(0.4f, PanelRight - PanelLeft);

            // Top header bar sits cleanly near the top of the panel (no wasted space!)
            HeaderY = 0.70f;
            HeaderHeight = 0.145f;

            // Leave right room in the header bar for the LIVE/PAUSED indicator dot
            float buttonsAreaWidth = MathF.Max(0.30f, panelWidth - 0.24f);
            PillStartX = PanelLeft + 0.065f;
            PillY = HeaderY + 0.025f;
            PillHeight = HeaderHeight - 0.05f;
            PillGap = buttonsAreaWidth / 5f;
            PillWidth = MathF.Max(0.05f, PillGap - 0.024f);
            StatusDotPos = new Vector2(PanelRight - 0.105f, HeaderY + HeaderHeight * 0.5f);

            // Coordinate grid fills the large balanced center area (-0.70 .. +0.64)
            CenterX = (PanelLeft + PanelRight) * 0.5f;
            CenterY = -0.03f;

            // Uniform square cell size guarantees Midpoint Circle looks like a true circle.
            float availHalfW = MathF.Max(0.15f, (panelWidth - 0.14f) * 0.5f);
            float availHalfH = 0.63f;
            CellSize = MathF.Min(availHalfW / 40f, availHalfH / 30f);
        }

        public Vector2 GridToWorld(Vector2 grid) =>
            new(CenterX + grid.X * CellSize, CenterY + grid.Y * CellSize);

        public Vector2 WorldToGrid(Vector2 world) =>
            new(MathF.Round((world.X - CenterX) / CellSize),
                MathF.Round((world.Y - CenterY) / CellSize));
    }

    /// <summary>
    /// Handles left/right mouse clicks in world coordinates on the right panel.
    /// Supports clicking the 5 top algorithm buttons (Mouse Picking)
    /// and editing line endpoints / circle radius / ellipse radii directly on the grid.
    /// </summary>
    public void HandleClick(Vector2 worldPos, float aspect, bool isRightClick)
    {
        var layout = new PanelLayout(aspect);
        if (worldPos.X < layout.PanelLeft || worldPos.X > layout.PanelRight)
        {
            return;
        }

        // Check if user clicked one of the 5 algorithm selector buttons in the top bar
        if (!isRightClick && worldPos.Y >= layout.PillY - 0.015f && worldPos.Y <= layout.PillY + layout.PillHeight + 0.015f)
        {
            for (int i = 0; i < 5; i++)
            {
                float px = layout.PillStartX + i * layout.PillGap;
                if (worldPos.X >= px && worldPos.X <= px + layout.PillWidth)
                {
                    SelectAlgorithm(i);
                    return;
                }
            }
        }

        // Ignore clicks outside the vertical plot area (header/footer)
        if (worldPos.Y > layout.HeaderY - 0.02f || worldPos.Y < -0.73f)
        {
            return;
        }

        // Map click accurately to the raster grid
        Vector2 grid = layout.WorldToGrid(worldPos);
        grid.X = Math.Clamp(grid.X, -38f, 38f);
        grid.Y = Math.Clamp(grid.Y, -28f, 28f);

        if (AlgorithmIndex < 3)
        {
            if (isRightClick)
            {
                StartPoint = grid;
            }
            else
            {
                EndPoint = grid;
            }
        }
        else if (AlgorithmIndex == 3)
        {
            int r = (int)MathF.Round(grid.Length);
            CircleRadius = Math.Clamp(r, 4, 28);
        }
        else
        {
            EllipseRx = Math.Clamp((int)MathF.Abs(grid.X), 5, 38);
            EllipseRy = Math.Clamp((int)MathF.Abs(grid.Y), 4, 26);
        }

        RestartReveal();
    }

    public void Draw(
        Renderer renderer,
        Matrix4 projection,
        float aspect,
        int windowWidth,
        float time,
        bool paused,
        float themeBlend)
    {
        Matrix4 identity = Matrix4.Identity;
        var layout = new PanelLayout(aspect);

        Vector4 ink = new(0.18f, 0.92f, 0.96f, 1f);
        Vector4 mint = new(0.24f, 0.96f, 0.66f, 1f);
        Vector4 gold = new(1.0f, 0.74f, 0.28f, 1f);
        Vector4 panelBg = Vector4.Lerp(new(0.065f, 0.10f, 0.155f, 1f), new(0.11f, 0.16f, 0.24f, 1f), themeBlend);
        Vector4 frameBar = Vector4.Lerp(new(0.105f, 0.16f, 0.235f, 1f), new(0.16f, 0.23f, 0.34f, 1f), themeBlend);
        Vector4 axisColor = new(0.32f, 0.44f, 0.58f, 0.90f);
        Vector4 subGridColor = new(0.17f, 0.25f, 0.36f, 0.38f);

        // 1) Panel background & compact header/footer frames
        var frames = new Geometry();
        frames.Rect(layout.PanelLeft, -0.89f, layout.PanelRight - layout.PanelLeft, 1.78f, panelBg);
        frames.Rect(layout.PanelLeft + 0.04f, layout.HeaderY, layout.PanelRight - layout.PanelLeft - 0.08f, layout.HeaderHeight, frameBar);
        frames.Rect(layout.PanelLeft + 0.04f, -0.845f, layout.PanelRight - layout.PanelLeft - 0.08f, 0.08f, frameBar);
        renderer.Draw(frames, PrimitiveType.Triangles, projection, identity);

        // 2) Coordinate grid lines (every 10 units) & X/Y axes (PrimitiveType.Lines)
        var gridLines = new Geometry();
        for (int gx = -40; gx <= 40; gx += 10)
        {
            Vector2 bottom = layout.GridToWorld(new Vector2(gx, -30));
            Vector2 top = layout.GridToWorld(new Vector2(gx, 30));
            gridLines.Line(bottom, top, gx == 0 ? axisColor : subGridColor);
        }
        for (int gy = -30; gy <= 30; gy += 10)
        {
            Vector2 left = layout.GridToWorld(new Vector2(-40, gy));
            Vector2 right = layout.GridToWorld(new Vector2(40, gy));
            gridLines.Line(left, right, gy == 0 ? axisColor : subGridColor);
        }
        renderer.Draw(gridLines, PrimitiveType.Lines, projection, identity);

        // 3) Ideal continuous reference line (so rasterization error is clearly visible)
        if (AlgorithmIndex < 3)
        {
            var ideal = new Geometry();
            ideal.Line(
                layout.GridToWorld(StartPoint),
                layout.GridToWorld(EndPoint),
                new Vector4(mint.X, mint.Y, mint.Z, 0.40f),
                new Vector4(gold.X, gold.Y, gold.Z, 0.40f));
            renderer.Draw(ideal, PrimitiveType.Lines, projection, identity);
        }

        // 4) Compute raster points for the selected algorithm
        List<Vector2> path = AlgorithmIndex switch
        {
            0 => RasterAlgorithms.Dda(StartPoint, EndPoint),
            1 => RasterAlgorithms.Bresenham(StartPoint, EndPoint),
            2 => RasterAlgorithms.CompositeBresenham(StartPoint, EndPoint),
            3 => RasterAlgorithms.MidpointCircle(Vector2.Zero, CircleRadius),
            _ => RasterAlgorithms.MidpointEllipse(Vector2.Zero, EllipseRx, EllipseRy)
        };

        float pixelsPerSecond = AlgorithmIndex < 3 ? 28f : 72f;
        int shownCount = Math.Clamp((int)(RevealTime * pixelsPerSecond) + 1, 1, Math.Max(1, path.Count));

        var pixels = new Geometry();
        var markers = new Geometry();

        for (int i = 0; i < path.Count; i++)
        {
            Vector2 world = layout.GridToWorld(path[i]);
            bool revealed = i < shownCount;

            float t = path.Count > 1 ? i / (float)(path.Count - 1) : 1f;
            Vector4 activeColor = Vector4.Lerp(mint, ink, t);
            Vector4 pendingColor = new(0.24f, 0.35f, 0.48f, 0.55f);

            pixels.Point(world, revealed ? activeColor : pendingColor);

            if (revealed && i % 6 == 0)
            {
                markers.Circle(world, 0.008f, new Vector4(0.30f, 0.88f, 0.85f, 0.25f), 10);
            }
        }

        // Highlight Start / End markers (for lines) or Origin (for Circle / Ellipse)
        if (AlgorithmIndex < 3)
        {
            markers.Circle(layout.GridToWorld(StartPoint), 0.018f, mint, 16);
            markers.Ring(layout.GridToWorld(EndPoint), 0.026f, 0.006f, new Vector4(1f, 0.45f, 0.35f, 0.9f), 20);
        }
        else
        {
            markers.Circle(layout.GridToWorld(Vector2.Zero), 0.016f, mint, 16);
        }

        // Active plotting cursor ring
        if (path.Count > 0)
        {
            Vector2 cursor = layout.GridToWorld(path[Math.Min(shownCount - 1, path.Count - 1)]);
            markers.Ring(cursor, 0.030f, 0.006f, gold, 20);
        }

        renderer.Draw(markers, PrimitiveType.Triangles, projection, identity);

        // Draw rasterized pixels using OpenGL Points
        float pointSize = Math.Clamp(windowWidth / 165f, 5.0f, 9.5f);
        renderer.Draw(pixels, PrimitiveType.Points, projection, identity, pointSize);

        // 5) HUD: 5 clickable algorithm selector buttons with pure-OpenGL icons + status dot + progress bar
        var hudShapes = new Geometry();
        var hudLines = new Geometry();
        var hudDots = new Geometry();

        for (int i = 0; i < 5; i++)
        {
            float px = layout.PillStartX + i * layout.PillGap;
            bool active = i == AlgorithmIndex;
            Vector4 pillColor = active ? gold : new Vector4(0.20f, 0.30f, 0.42f, 1f);
            Vector4 iconColor = active ? new Vector4(0.05f, 0.08f, 0.14f, 1f) : new Vector4(0.76f, 0.88f, 0.98f, 1f);

            hudShapes.Rect(px, layout.PillY, layout.PillWidth, layout.PillHeight, pillColor);

            // Draw a mini vector icon inside each button so all 5 algorithms are visually clear
            float icx = px + layout.PillWidth * 0.5f;
            float icy = layout.PillY + layout.PillHeight * 0.5f;
            float rx = MathF.Min(layout.PillWidth * 0.30f, 0.055f);
            float ry = layout.PillHeight * 0.28f;

            switch (i)
            {
                case 0: // DDA: dotted diagonal line
                    for (int d = 0; d < 5; d++)
                    {
                        float f = -1f + d * 0.5f;
                        hudDots.Point(new Vector2(icx + f * rx, icy + f * ry), iconColor);
                    }
                    break;
                case 1: // Bresenham: stepped staircase line
                    hudLines.Line(new(icx - rx, icy - ry), new(icx - rx * 0.3f, icy - ry), iconColor);
                    hudLines.Line(new(icx - rx * 0.3f, icy - ry), new(icx - rx * 0.3f, icy), iconColor);
                    hudLines.Line(new(icx - rx * 0.3f, icy), new(icx + rx * 0.3f, icy), iconColor);
                    hudLines.Line(new(icx + rx * 0.3f, icy), new(icx + rx * 0.3f, icy + ry), iconColor);
                    hudLines.Line(new(icx + rx * 0.3f, icy + ry), new(icx + rx, icy + ry), iconColor);
                    break;
                case 2: // Composite Bresenham: multi-octant X lines
                    hudLines.Line(new(icx - rx, icy - ry), new(icx + rx, icy + ry), iconColor);
                    hudLines.Line(new(icx - rx, icy + ry), new(icx + rx, icy - ry), iconColor);
                    hudLines.Line(new(icx, icy - ry * 1.1f), new(icx, icy + ry * 1.1f), iconColor);
                    break;
                case 3: // Midpoint Circle: crisp little circle ring
                    hudShapes.Ring(new Vector2(icx, icy), ry * 1.15f, 0.006f, iconColor, 24);
                    break;
                default: // Midpoint Ellipse: crisp little horizontal ellipse ring
                    hudShapes.EllipseRing(new Vector2(icx, icy), rx * 0.95f, ry * 0.95f, 0.006f, iconColor, 28);
                    break;
            }
        }

        // Status indicator pulse neatly inside the right end of the header bar
        float pulseRadius = 0.024f + 0.006f * MathF.Sin(time * 3.5f);
        Vector4 statusColor = paused ? new Vector4(0.96f, 0.44f, 0.28f, 1f) : mint;
        hudShapes.Circle(layout.StatusDotPos, pulseRadius, statusColor, 20);

        // Progress bar at bottom
        float progress = path.Count == 0 ? 0f : shownCount / (float)path.Count;
        float barMaxWidth = layout.PanelRight - layout.PanelLeft - 0.14f;
        hudShapes.GradientRect(
            layout.PanelLeft + 0.07f,
            -0.818f,
            MathF.Max(0.02f, barMaxWidth * progress),
            0.026f,
            mint,
            gold);

        renderer.Draw(hudShapes, PrimitiveType.Triangles, projection, identity);
        renderer.Draw(hudLines, PrimitiveType.Lines, projection, identity);
        renderer.Draw(hudDots, PrimitiveType.Points, projection, identity, 4.5f);
    }
}
