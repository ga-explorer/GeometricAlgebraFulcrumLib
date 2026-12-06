using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs;

/// <summary>
/// Configuration record for the Raylib application.
/// </summary>
public record RaylibAppConfig
{
    public int WindowWidth { get; init; } = 800;
        
    public int WindowHeight { get; init; } = 600;
        
    public string WindowTitle { get; init; } = "Raylib Application";
        
    public int TargetFps { get; init; } = 60;
        
    public bool InitAudio { get; init; } = true;
        
    public float MasterVolume { get; init; } = 1.0f;
        
    public KeyboardKey ExitKey { get; init; } = KeyboardKey.Escape;
        
    public Color BackgroundColor { get; init; } = RaylibColorUtils.RayWhite;
}