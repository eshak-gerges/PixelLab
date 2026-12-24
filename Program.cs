using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;

namespace PixelLab;

internal static class Program
{
    private static void Main()
    {
        var nativeSettings = new NativeWindowSettings
        {
            ClientSize = new Vector2i(1100, 720),
            Title = "Pixel Lab | Computer Graphics IT381",
            APIVersion = new Version(3, 3),
            Profile = ContextProfile.Core,
            Flags = ContextFlags.ForwardCompatible
        };

        using var window = new PixelLabWindow(GameWindowSettings.Default, nativeSettings);
        window.Run();
    }
}
