using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace PixelLab;

/// <summary>
/// Main OpenTK GameWindow coordinating input, time-based updates, and 2D OpenGL rendering
/// for both the interactive Space Scene (left) and Rasterization Visualizer (right).
/// </summary>
internal sealed class PixelLabWindow : GameWindow
{
    private Renderer? _renderer;
    private readonly SpaceScene _spaceScene = new();
    private readonly AlgorithmPanel _algorithmPanel = new();

    private float _time;
    private bool _paused;
    private bool _dayTheme;
    private float _themeBlend; // Smooth 0 -> 1 transition between Night and Twilight Day

    private int _width = 1100;
    private int _height = 720;

    public PixelLabWindow(GameWindowSettings gameSettings, NativeWindowSettings nativeSettings)
        : base(gameSettings, nativeSettings)
    {
    }

    protected override void OnLoad()
    {
        base.OnLoad();

        _renderer = new Renderer();
        GL.ClearColor(0.035f, 0.055f, 0.095f, 1f);

        // Enable alpha blending for smooth glows, trails, and fading particles
        GL.Enable(EnableCap.Blend);
        GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

        // Allow Vertex Shader to control gl_PointSize via uPointSize uniform
        GL.Enable(EnableCap.ProgramPointSize);

        UpdateWindowTitle();
    }

    protected override void OnResize(ResizeEventArgs e)
    {
        base.OnResize(e);
        _width = Math.Max(1, e.Width);
        _height = Math.Max(1, e.Height);
        GL.Viewport(0, 0, _width, _height);
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        _spaceScene.CameraZoom = Math.Clamp(_spaceScene.CameraZoom + e.OffsetY * 0.1f, 0.65f, 1.85f);
        UpdateWindowTitle();
    }

    protected override void OnUpdateFrame(FrameEventArgs e)
    {
        base.OnUpdateFrame(e);

        var keyboard = KeyboardState;
        if (keyboard.IsKeyDown(Keys.Escape))
        {
            Close();
            return;
        }

        // Clamp deltaTime to avoid huge jumps if the window is dragged
        float dt = (float)Math.Min(e.Time, 0.05);
        bool titleNeedsUpdate = false;

        // --- Algorithm selection (Keys 1-5) ---
        if (keyboard.IsKeyPressed(Keys.D1)) { _algorithmPanel.SelectAlgorithm(0); titleNeedsUpdate = true; }
        if (keyboard.IsKeyPressed(Keys.D2)) { _algorithmPanel.SelectAlgorithm(1); titleNeedsUpdate = true; }
        if (keyboard.IsKeyPressed(Keys.D3)) { _algorithmPanel.SelectAlgorithm(2); titleNeedsUpdate = true; }
        if (keyboard.IsKeyPressed(Keys.D4)) { _algorithmPanel.SelectAlgorithm(3); titleNeedsUpdate = true; }
        if (keyboard.IsKeyPressed(Keys.D5)) { _algorithmPanel.SelectAlgorithm(4); titleNeedsUpdate = true; }

        // --- Playback & Theme controls ---
        if (keyboard.IsKeyPressed(Keys.Space)) { _paused = !_paused; titleNeedsUpdate = true; }
        if (keyboard.IsKeyPressed(Keys.P)) { _algorithmPanel.RestartReveal(); }
        if (keyboard.IsKeyPressed(Keys.T)) { _dayTheme = !_dayTheme; titleNeedsUpdate = true; }
        if (keyboard.IsKeyPressed(Keys.H)) { _spaceScene.ResetTransforms(); titleNeedsUpdate = true; }

        // --- Spacecraft 5 Geometric Transformations ---
        bool shipMoved = false;

        // 1. Translation (Arrow keys)
        if (keyboard.IsKeyDown(Keys.Left))  { _spaceScene.MoveX -= dt * 0.70f; shipMoved = true; }
        if (keyboard.IsKeyDown(Keys.Right)) { _spaceScene.MoveX += dt * 0.70f; shipMoved = true; }
        if (keyboard.IsKeyDown(Keys.Up))    { _spaceScene.MoveY += dt * 0.70f; shipMoved = true; }
        if (keyboard.IsKeyDown(Keys.Down))  { _spaceScene.MoveY -= dt * 0.70f; shipMoved = true; }

        // 2. Rotation (A / D)
        if (keyboard.IsKeyDown(Keys.A)) { _spaceScene.Angle += dt * 1.4f; shipMoved = true; }
        if (keyboard.IsKeyDown(Keys.D)) { _spaceScene.Angle -= dt * 1.4f; shipMoved = true; }

        // 3. Scaling (+ / -)
        if (keyboard.IsKeyDown(Keys.Equal) || keyboard.IsKeyDown(Keys.KeyPadAdd))
        {
            _spaceScene.Scale = Math.Min(1.8f, _spaceScene.Scale + dt * 0.65f);
        }
        if (keyboard.IsKeyDown(Keys.Minus) || keyboard.IsKeyDown(Keys.KeyPadSubtract))
        {
            _spaceScene.Scale = Math.Max(0.55f, _spaceScene.Scale - dt * 0.65f);
        }

        // 4. Reflection (R)
        if (keyboard.IsKeyPressed(Keys.R))
        {
            _spaceScene.Reflected = !_spaceScene.Reflected;
        }

        // 5. Shearing (Q / E)
        if (keyboard.IsKeyDown(Keys.Q)) { _spaceScene.ShearX = Math.Max(-0.65f, _spaceScene.ShearX - dt * 0.8f); }
        if (keyboard.IsKeyDown(Keys.E)) { _spaceScene.ShearX = Math.Min(0.65f, _spaceScene.ShearX + dt * 0.8f); }

        // Camera Zoom with keyboard (Z / X) in addition to Mouse Wheel
        if (keyboard.IsKeyDown(Keys.Z))
        {
            _spaceScene.CameraZoom = Math.Min(1.85f, _spaceScene.CameraZoom + dt * 0.7f);
            titleNeedsUpdate = true;
        }
        if (keyboard.IsKeyDown(Keys.X))
        {
            _spaceScene.CameraZoom = Math.Max(0.65f, _spaceScene.CameraZoom - dt * 0.7f);
            titleNeedsUpdate = true;
        }

        // --- Mouse Interaction on the right panel ---
        float aspect = _width / (float)_height;
        bool leftClick = MouseState.IsButtonPressed(MouseButton.Left);
        bool rightClick = MouseState.IsButtonPressed(MouseButton.Right);
        if (leftClick || rightClick)
        {
            Vector2 screenPos = MouseState.Position;
            Vector2 worldPos = new(
                (screenPos.X / _width * 2f - 1f) * aspect,
                1f - screenPos.Y / _height * 2f);

            _algorithmPanel.HandleClick(worldPos, aspect, isRightClick: rightClick && !leftClick);
            titleNeedsUpdate = true;
        }

        // Smooth Day/Night transition using deltaTime
        float targetTheme = _dayTheme ? 1f : 0f;
        _themeBlend += (targetTheme - _themeBlend) * Math.Min(1f, dt * 4.5f);

        // Advance time-based animations when not paused
        if (!_paused)
        {
            _time += dt;
            _algorithmPanel.AdvanceReveal(dt);
            _spaceScene.Update(dt, aspect, shipMoved);
        }

        if (titleNeedsUpdate)
        {
            UpdateWindowTitle();
        }
    }

    protected override void OnRenderFrame(FrameEventArgs e)
    {
        base.OnRenderFrame(e);

        GL.Clear(ClearBufferMask.ColorBufferBit);
        if (_renderer is null)
        {
            SwapBuffers();
            return;
        }

        float aspect = _width / (float)_height;
        Matrix4 projection = Matrix4.CreateOrthographicOffCenter(-aspect, aspect, -1f, 1f, -1f, 1f);

        DrawOuterFrame(aspect, projection);
        _spaceScene.Draw(_renderer, projection, aspect, _width, _height, _time, _themeBlend);
        _algorithmPanel.Draw(_renderer, projection, aspect, _width, _time, _paused, _themeBlend);

        SwapBuffers();
    }

    private void DrawOuterFrame(float aspect, Matrix4 projection)
    {
        Matrix4 identity = Matrix4.Identity;
        Vector4 bg = Vector4.Lerp(new(0.035f, 0.055f, 0.095f, 1f), new(0.09f, 0.14f, 0.22f, 1f), _themeBlend);
        Vector4 divider = new(0.16f, 0.24f, 0.34f, 1f);

        var frame = new Geometry();
        frame.Rect(-aspect, -1f, aspect * 2f, 2f, bg);
        frame.Rect(-0.015f, -1f, 0.03f, 2f, divider);
        _renderer!.Draw(frame, PrimitiveType.Triangles, projection, identity);

        // Decorative header accent lines on both panels
        var accents = new Geometry();
        accents.Line(new Vector2(-aspect + 0.12f, 0.925f), new Vector2(-0.12f, 0.925f), new Vector4(0.18f, 0.92f, 0.96f, 1f));
        accents.Line(new Vector2(0.12f, 0.925f), new Vector2(aspect - 0.12f, 0.925f), new Vector4(0.24f, 0.96f, 0.66f, 1f));
        _renderer.Draw(accents, PrimitiveType.Lines, projection, identity);
    }

    private void UpdateWindowTitle()
    {
        string state = _paused ? "PAUSED" : "LIVE";
        string theme = _dayTheme ? "Twilight" : "Night";
        Title = $"Pixel Lab | {_algorithmPanel.AlgorithmName} | {_algorithmPanel.ParametersSummary} | Zoom {_spaceScene.CameraZoom:0.0}x | {theme} | {state}";
    }

    protected override void OnUnload()
    {
        _renderer?.Dispose();
        base.OnUnload();
    }
}
