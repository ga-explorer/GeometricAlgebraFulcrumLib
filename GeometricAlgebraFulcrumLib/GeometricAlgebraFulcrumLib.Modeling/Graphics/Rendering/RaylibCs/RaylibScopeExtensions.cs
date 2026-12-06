using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs;

/// <summary>
/// Extension methods for even cleaner syntax directly on objects.
/// </summary>
public static class RaylibScopeExtensions
{
    public static RaylibScopes.Camera2DScope BeginScoped(this ref Camera2D camera) => new RaylibScopes.Camera2DScope(ref camera);
    public static RaylibScopes.Camera3DScope BeginScoped(this ref Camera3D camera) => new RaylibScopes.Camera3DScope(ref camera);
    public static RaylibScopes.TextureScope BeginScoped(this RenderTexture2D target) => new RaylibScopes.TextureScope(target);
    public static RaylibScopes.ShaderScope BeginScoped(this Shader shader) => new RaylibScopes.ShaderScope(shader);
    public static RaylibScopes.BlendScope BeginScoped(this BlendMode blendMode) => new RaylibScopes.BlendScope(blendMode);
}