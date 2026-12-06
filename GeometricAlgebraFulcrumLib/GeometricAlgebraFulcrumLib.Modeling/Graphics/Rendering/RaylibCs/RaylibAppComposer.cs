using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs;

/// <summary>
/// Fluent composer for configuring and initializing a Raylib application.
/// </summary>
public class RaylibAppComposer
{
    private int _windowWidth = 800;
    private int _windowHeight = 600;
    private string _windowTitle = "Raylib Application";
    private int _targetFps = 0; // Free FPS
    private bool _initAudio = true;
    private float _masterVolume = 1.0f;
    private KeyboardKey _exitKey = KeyboardKey.Escape;
    private Color _backgroundColor = RaylibColorUtils.RayWhite;

    public RaylibAppComposer WithWindow(int width, int height, string title)
    {
        _windowWidth = width;
        _windowHeight = height;
        _windowTitle = title;
        return this;
    }

    public RaylibAppComposer WithoutTargetFps()
    {
        _targetFps = 0;
        return this;
    }

    public RaylibAppComposer WithTargetFps(int fps)
    {
        _targetFps = fps;
        return this;
    }

    public RaylibAppComposer WithAudio(bool enable, float masterVolume = 1.0f)
    {
        _initAudio = enable;
        _masterVolume = masterVolume;
        return this;
    }

    public RaylibAppComposer WithExitKey(KeyboardKey key)
    {
        _exitKey = key;
        return this;
    }

    public RaylibAppComposer WithBackgroundColor(Color color)
    {
        _backgroundColor = color;
        return this;
    }

    /// <summary>
    /// Builds the configuration and initializes the application context.
    /// </summary>
    public RaylibApp Compose()
    {
        var config = new RaylibAppConfig
        {
            WindowWidth = _windowWidth,
            WindowHeight = _windowHeight,
            WindowTitle = _windowTitle,
            TargetFps = _targetFps,
            InitAudio = _initAudio,
            MasterVolume = _masterVolume,
            ExitKey = _exitKey,
            BackgroundColor = _backgroundColor
        };

        return new RaylibApp(config);
    }
}