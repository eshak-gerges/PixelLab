using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace PixelLab;

/// <summary>
/// Manages the OpenGL shader program, VAO, and VBO used to render 2D geometry
/// with per-vertex colors and shader-side transformation matrices.
/// </summary>
internal sealed class Renderer : IDisposable
{
    private readonly int _program;
    private readonly int _vao;
    private readonly int _vbo;

    private readonly int _projectionLoc;
    private readonly int _modelLoc;
    private readonly int _pointSizeLoc;

    public Renderer()
    {
        string vertexSource = LoadShaderFile("basic.vert");
        string fragmentSource = LoadShaderFile("basic.frag");

        int vertexShader = CompileShader(ShaderType.VertexShader, vertexSource);
        int fragmentShader = CompileShader(ShaderType.FragmentShader, fragmentSource);

        _program = GL.CreateProgram();
        GL.AttachShader(_program, vertexShader);
        GL.AttachShader(_program, fragmentShader);
        GL.LinkProgram(_program);

        GL.GetProgram(_program, GetProgramParameterName.LinkStatus, out int linked);
        if (linked == 0)
        {
            throw new InvalidOperationException($"Shader link error: {GL.GetProgramInfoLog(_program)}");
        }

        // Individual shaders are no longer needed once linked into the program.
        GL.DeleteShader(vertexShader);
        GL.DeleteShader(fragmentShader);

        _projectionLoc = GL.GetUniformLocation(_program, "uProjection");
        _modelLoc = GL.GetUniformLocation(_program, "uModel");
        _pointSizeLoc = GL.GetUniformLocation(_program, "uPointSize");

        // Create and configure the Vertex Array Object (VAO) and Vertex Buffer Object (VBO).
        _vao = GL.GenVertexArray();
        _vbo = GL.GenBuffer();

        GL.BindVertexArray(_vao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);

        const int stride = 6 * sizeof(float);

        // Attribute 0: vec2 aPosition (starts at byte offset 0)
        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, stride, 0);

        // Attribute 1: vec4 aColor (starts after 2 position floats)
        GL.EnableVertexAttribArray(1);
        GL.VertexAttribPointer(1, 4, VertexAttribPointerType.Float, false, stride, 2 * sizeof(float));

        GL.BindVertexArray(0);
    }

    private static string LoadShaderFile(string fileName)
    {
        // Load using a relative path from the application base directory.
        string path = Path.Combine(AppContext.BaseDirectory, "Shaders", fileName);
        if (!File.Exists(path))
        {
            path = Path.Combine("Shaders", fileName);
        }

        return File.ReadAllText(path);
    }

    private static int CompileShader(ShaderType type, string source)
    {
        int shader = GL.CreateShader(type);
        GL.ShaderSource(shader, source);
        GL.CompileShader(shader);

        GL.GetShader(shader, ShaderParameter.CompileStatus, out int ok);
        if (ok == 0)
        {
            throw new InvalidOperationException($"{type} compile error: {GL.GetShaderInfoLog(shader)}");
        }

        return shader;
    }

    /// <summary>
    /// Uploads vertex data to the GPU and draws it using the requested OpenGL primitive.
    /// </summary>
    public void Draw(
        Geometry geometry,
        PrimitiveType primitive,
        Matrix4 projection,
        Matrix4 model,
        float pointSize = 4f)
    {
        if (geometry.Count == 0)
        {
            return;
        }

        GL.UseProgram(_program);
        GL.UniformMatrix4(_projectionLoc, false, ref projection);
        GL.UniformMatrix4(_modelLoc, false, ref model);
        GL.Uniform1(_pointSizeLoc, pointSize);

        GL.BindVertexArray(_vao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
        GL.BufferData(
            BufferTarget.ArrayBuffer,
            geometry.Data.Count * sizeof(float),
            geometry.Data.ToArray(),
            BufferUsageHint.DynamicDraw);

        GL.DrawArrays(primitive, 0, geometry.Count);
    }

    public void Dispose()
    {
        GL.DeleteBuffer(_vbo);
        GL.DeleteVertexArray(_vao);
        GL.DeleteProgram(_program);
    }
}
