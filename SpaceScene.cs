using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace PixelLab;

/// <summary>
/// Manages and renders the interactive 2D space scene on the left panel.
/// Demonstrates:
/// - 5 OpenGL primitives (Points, Lines, LineStrip, LineLoop, Triangles)
/// - Line, Circle, and Ellipse helpers + Vertex Color gradients
/// - All 5 geometric transformations (Translation, Rotation, Scaling, Reflection, Shearing)
/// - Time-based animation (3 planet speeds + hierarchical moon + thruster particles)
/// - Camera Zoom and smooth Day/Night theme transitions
/// </summary>
internal sealed class SpaceScene
{
    private struct ThrusterParticle
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Age;
        public float Lifetime;
    }

    private readonly List<ThrusterParticle> _particles = new();
    private float _particleSpawnTimer;

    // Spacecraft transformation parameters (sent to Vertex Shader via uModel)
    public float MoveX { get; set; }
    public float MoveY { get; set; }
    public float Angle { get; set; }
    public float Scale { get; set; } = 1.0f;
    public bool Reflected { get; set; }
    public float ShearX { get; set; }

    // Camera zoom around the space scene center
    public float CameraZoom { get; set; } = 1.0f;

    public void ResetTransforms()
    {
        MoveX = 0f;
        MoveY = 0f;
        Angle = 0f;
        Scale = 1.0f;
        Reflected = false;
        ShearX = 0f;
        CameraZoom = 1.0f;
    }

    public void Update(float dt, float aspect, bool isMovingShip)
    {
        // Update existing engine particles using deltaTime
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            ThrusterParticle p = _particles[i];
            p.Age += dt;
            if (p.Age >= p.Lifetime)
            {
                _particles.RemoveAt(i);
                continue;
            }

            p.Position += p.Velocity * dt;
            _particles[i] = p;
        }

        // Spawn glowing exhaust particles behind the spacecraft tail
        float spawnInterval = isMovingShip ? 0.025f : 0.075f;
        _particleSpawnTimer += dt;

        if (_particleSpawnTimer >= spawnInterval)
        {
            _particleSpawnTimer = 0f;
            Matrix4 shipModel = BuildShipModelMatrix(aspect);

            // Engine nozzle is at local (-0.105, 0); transform it into world space
            Vector4 tailWorld = new Vector4(-0.105f, 0f, 0f, 1f) * shipModel;
            Vector4 backDir = new Vector4(-1f, 0f, 0f, 0f) * shipModel;
            Vector2 dir = new Vector2(backDir.X, backDir.Y);
            if (dir.LengthSquared > 0.0001f)
            {
                dir.Normalize();
            }

            // Slight deterministic spread for natural flame motion
            float spread = MathF.Sin(_particles.Count * 2.3f + MoveX * 15f) * 0.14f;
            Vector2 perp = new Vector2(-dir.Y, dir.X);

            _particles.Add(new ThrusterParticle
            {
                Position = new Vector2(tailWorld.X, tailWorld.Y),
                Velocity = (dir * (isMovingShip ? 0.42f : 0.24f)) + (perp * spread),
                Age = 0f,
                Lifetime = isMovingShip ? 0.55f : 0.40f
            });

            if (_particles.Count > 60)
            {
                _particles.RemoveAt(0);
            }
        }
    }

    private Matrix4 BuildShipModelMatrix(float aspect)
    {
        float baseX = -aspect * 0.50f;
        float baseY = 0.48f;

        // OpenTK Matrix4 is row-major (v * M) and uploaded with transpose = false.
        // Order: Scale (+ Reflection) -> Shear -> Rotate -> Translate.
        Matrix4 scaleMatrix = Matrix4.CreateScale(Scale, Reflected ? -Scale : Scale, 1f);

        Matrix4 shearMatrix = Matrix4.Identity;
        shearMatrix.M21 = ShearX; // Horizontal shear: x' = x + ShearX * y

        Matrix4 rotationMatrix = Matrix4.CreateRotationZ(Angle);
        Matrix4 translationMatrix = Matrix4.CreateTranslation(baseX + MoveX, baseY + MoveY, 0f);

        return scaleMatrix * shearMatrix * rotationMatrix * translationMatrix;
    }

    public void Draw(
        Renderer renderer,
        Matrix4 projection,
        float aspect,
        int windowWidth,
        int windowHeight,
        float time,
        float themeBlend)
    {
        // Clip drawing strictly to the left panel rectangle using OpenGL Scissor Test.
        float panelLeft = -aspect + 0.045f;
        float panelRight = -0.055f;
        float panelBottom = -0.89f;
        float panelTop = 0.89f;

        int sx = Math.Clamp((int)((panelLeft / aspect + 1f) * 0.5f * windowWidth), 0, windowWidth);
        int ex = Math.Clamp((int)((panelRight / aspect + 1f) * 0.5f * windowWidth), 0, windowWidth);
        int sy = Math.Clamp((int)((panelBottom + 1f) * 0.5f * windowHeight), 0, windowHeight);
        int ey = Math.Clamp((int)((panelTop + 1f) * 0.5f * windowHeight), 0, windowHeight);

        GL.Enable(EnableCap.ScissorTest);
        GL.Scissor(sx, sy, Math.Max(1, ex - sx), Math.Max(1, ey - sy));

        float cx = -aspect * 0.52f;
        float cy = -0.05f;

        // 1) Smooth vertical gradient backdrop (demonstrates Vertex Colors + Day/Night Theme)
        Vector4 nightBottom = new(0.04f, 0.06f, 0.12f, 1f);
        Vector4 nightTop = new(0.08f, 0.13f, 0.22f, 1f);
        Vector4 dayBottom = new(0.14f, 0.25f, 0.42f, 1f);
        Vector4 dayTop = new(0.32f, 0.52f, 0.74f, 1f);

        Vector4 bgBottom = Vector4.Lerp(nightBottom, dayBottom, themeBlend);
        Vector4 bgTop = Vector4.Lerp(nightTop, dayTop, themeBlend);

        var backdrop = new Geometry();
        backdrop.GradientRect(panelLeft, panelBottom, panelRight - panelLeft, panelTop - panelBottom, bgBottom, bgTop);
        renderer.Draw(backdrop, PrimitiveType.Triangles, projection, Matrix4.Identity);

        // Build Camera Zoom matrix centered around (cx, cy)
        Matrix4 cameraModel =
            Matrix4.CreateTranslation(-cx, -cy, 0f)
            * Matrix4.CreateScale(CameraZoom, CameraZoom, 1f)
            * Matrix4.CreateTranslation(cx, cy, 0f);

        // 2) Twinkling starfield (PrimitiveType.Points)
        var stars = new Geometry();
        float starAlpha = MathHelper.Lerp(1.0f, 0.35f, themeBlend);
        for (int i = 0; i < 24; i++)
        {
            float x = -aspect + 0.11f + (i * 37 % 97) / 100f * (aspect - 0.22f);
            float y = -0.80f + (i * 53 % 91) / 100f * 1.60f;
            float flicker = 0.45f + 0.55f * MathF.Abs(MathF.Sin(time * (0.7f + (i % 4) * 0.35f) + i));
            stars.Point(new Vector2(x, y), new Vector4(0.65f * flicker, 0.82f * flicker, 1.0f * flicker, starAlpha));
        }
        renderer.Draw(stars, PrimitiveType.Points, projection, cameraModel, 4.0f);

        // 3) Sun & Elliptical Orbit Rings (EllipseRing matches actual elliptical planet paths!)
        var solarSystem = new Geometry();
        Vector4 orbitColor = Vector4.Lerp(new(0.28f, 0.46f, 0.72f, 0.65f), new(0.85f, 0.92f, 1.0f, 0.50f), themeBlend);
        solarSystem.EllipseRing(new Vector2(cx, cy), 0.17f, 0.17f * 0.72f, 0.008f, orbitColor);
        solarSystem.EllipseRing(new Vector2(cx, cy), 0.34f, 0.34f * 0.72f, 0.008f, orbitColor);
        solarSystem.EllipseRing(new Vector2(cx, cy), 0.52f, 0.52f * 0.72f, 0.008f, orbitColor);

        // Glowing sun with radial Vertex Color gradient + animated corona pulse
        float sunPulse = 0.115f + 0.008f * MathF.Sin(time * 2.5f);
        solarSystem.GradientCircle(new Vector2(cx, cy), sunPulse, new Vector4(1.0f, 0.96f, 0.65f, 1f), new Vector4(0.98f, 0.42f, 0.18f, 0.9f));
        solarSystem.Ring(new Vector2(cx, cy), sunPulse + 0.015f, 0.009f, new Vector4(1.0f, 0.86f, 0.45f, 0.65f));

        // 4) Three Orbiting Planets moving at 3 different speeds + Hierarchical Moon
        Vector2 p1 = OrbitPosition(cx, cy, 0.17f, -time * 2.15f);
        Vector2 p2 = OrbitPosition(cx, cy, 0.34f, time * 1.25f + 0.5f);
        Vector2 p3 = OrbitPosition(cx, cy, 0.52f, time * 0.65f + 2.1f);

        // Planet 1 (fast inner amber planet)
        solarSystem.GradientCircle(p1, 0.028f, new Vector4(1.0f, 0.88f, 0.48f, 1f), new Vector4(0.92f, 0.52f, 0.18f, 1f), 24);

        // Planet 2 (medium emerald planet + orbiting Moon -> Hierarchical Animation)
        solarSystem.GradientCircle(p2, 0.044f, new Vector4(0.45f, 1.0f, 0.78f, 1f), new Vector4(0.12f, 0.62f, 0.48f, 1f), 28);
        Vector2 moon = p2 + new Vector2(MathF.Cos(time * 4.2f) * 0.075f, MathF.Sin(time * 4.2f) * 0.075f);
        solarSystem.Circle(moon, 0.014f, new Vector4(0.88f, 0.91f, 0.96f, 1f), 16);

        // Planet 3 (slow outer blue ringed planet using EllipseRing)
        solarSystem.EllipseRing(p3, 0.095f, 0.032f, 0.010f, new Vector4(0.75f, 0.86f, 1.0f, 0.75f), 32);
        solarSystem.GradientCircle(p3, 0.055f, new Vector4(0.58f, 0.82f, 1.0f, 1f), new Vector4(0.22f, 0.42f, 0.85f, 1f), 28);

        renderer.Draw(solarSystem, PrimitiveType.Triangles, projection, cameraModel);

        // 5) Closed Constellation Polygon (PrimitiveType.LineLoop) + Corner Stars
        Vector2[] constPts =
        {
            new(-aspect + 0.14f, 0.62f),
            new(-aspect + 0.25f, 0.72f),
            new(-aspect + 0.37f, 0.66f),
            new(-aspect + 0.33f, 0.54f),
            new(-aspect + 0.20f, 0.52f)
        };
        var constellation = new Geometry();
        Vector4 gold = new(1.0f, 0.80f, 0.38f, 0.85f);
        Vector4 cyan = new(0.30f, 0.92f, 0.96f, 0.85f);
        for (int i = 0; i < constPts.Length; i++)
        {
            constellation.Vertex(constPts[i], i % 2 == 0 ? gold : cyan);
        }
        renderer.Draw(constellation, PrimitiveType.LineLoop, projection, cameraModel, 2f);

        var constStars = new Geometry();
        foreach (Vector2 pt in constPts)
        {
            constStars.Point(pt, new Vector4(1.0f, 0.95f, 0.75f, 1.0f));
        }
        renderer.Draw(constStars, PrimitiveType.Points, projection, cameraModel, 5.5f);

        // 6) Smooth Comet Trail Arc (PrimitiveType.LineStrip with Vertex Color Gradient)
        var cometArc = new Geometry();
        for (int i = 0; i <= 14; i++)
        {
            float t = i / 14f;
            float a = -1.6f + t * 2.1f + MathF.Sin(time * 0.5f) * 0.2f;
            Vector2 pos = new(cx + MathF.Cos(a) * 0.58f, cy + MathF.Sin(a) * 0.58f * 0.72f);
            Vector4 c = Vector4.Lerp(new Vector4(0.25f, 0.65f, 1.0f, 0.15f), new Vector4(0.95f, 0.98f, 1.0f, 0.95f), t);
            cometArc.Vertex(pos, c);
        }
        renderer.Draw(cometArc, PrimitiveType.LineStrip, projection, cameraModel, 2f);

        // 7) Spacecraft Exhaust Particle System (PrimitiveType.Points with Alpha Blending)
        if (_particles.Count > 0)
        {
            var exhaust = new Geometry();
            foreach (ThrusterParticle p in _particles)
            {
                float lifeRatio = 1f - (p.Age / p.Lifetime);
                Vector4 color = Vector4.Lerp(
                    new Vector4(1.0f, 0.30f, 0.15f, 0.0f),
                    new Vector4(1.0f, 0.88f, 0.35f, 0.95f),
                    lifeRatio);
                exhaust.Point(p.Position, color);
            }
            renderer.Draw(exhaust, PrimitiveType.Points, projection, cameraModel, 5.5f);
        }

        // 8) Controllable Spacecraft (pointing right: nose at +0.18, engine nozzle at -0.105)
        // Demonstrates Vertex Color Gradients + All 5 Shader Transformations
        var ship = new Geometry();

        // Rear engine nozzle + glowing core
        ship.Rect(-0.105f, -0.024f, 0.045f, 0.048f, new Vector4(0.28f, 0.34f, 0.44f, 1f));
        ship.Circle(new Vector2(-0.102f, 0.0f), 0.018f, new Vector4(1.0f, 0.75f, 0.25f, 0.95f), 14);

        // Sleek rear stabilizer fins (cyan -> mint gradient)
        ship.Triangle(
            new Vector2(-0.12f, 0.115f),
            new Vector2(-0.02f, 0.055f),
            new Vector2(-0.085f, 0.025f),
            new Vector4(0.18f, 0.92f, 0.96f, 1f),
            new Vector4(0.32f, 0.98f, 0.72f, 1f),
            new Vector4(0.16f, 0.78f, 0.90f, 1f));
        ship.Triangle(
            new Vector2(-0.12f, -0.115f),
            new Vector2(-0.085f, -0.025f),
            new Vector2(-0.02f, -0.055f),
            new Vector4(0.18f, 0.92f, 0.96f, 1f),
            new Vector4(0.16f, 0.78f, 0.90f, 1f),
            new Vector4(0.32f, 0.98f, 0.72f, 1f));

        // Upper hull wing (gold -> warm orange gradient toward nose)
        ship.Triangle(
            new Vector2(0.18f, 0.0f),
            new Vector2(-0.09f, 0.085f),
            new Vector2(-0.055f, 0.0f),
            new Vector4(1.0f, 0.92f, 0.45f, 1f),
            new Vector4(1.0f, 0.52f, 0.20f, 1f),
            new Vector4(0.98f, 0.70f, 0.26f, 1f));

        // Lower hull wing (warm orange -> crimson gradient)
        ship.Triangle(
            new Vector2(0.18f, 0.0f),
            new Vector2(-0.055f, 0.0f),
            new Vector2(-0.09f, -0.085f),
            new Vector4(1.0f, 0.72f, 0.28f, 1f),
            new Vector4(0.95f, 0.42f, 0.22f, 1f),
            new Vector4(0.84f, 0.22f, 0.28f, 1f));

        // Glowing cockpit ellipse (uses Geometry.Ellipse helper!)
        ship.Ellipse(new Vector2(0.025f, 0.0f), 0.046f, 0.021f, new Vector4(0.32f, 0.95f, 1.0f, 0.95f), 20);

        Matrix4 shipWorldModel = BuildShipModelMatrix(aspect) * cameraModel;
        renderer.Draw(ship, PrimitiveType.Triangles, projection, shipWorldModel);

        GL.Disable(EnableCap.ScissorTest);
    }

    private static Vector2 OrbitPosition(float cx, float cy, float rx, float angle)
    {
        return new Vector2(cx + MathF.Cos(angle) * rx, cy + MathF.Sin(angle) * rx * 0.72f);
    }
}
