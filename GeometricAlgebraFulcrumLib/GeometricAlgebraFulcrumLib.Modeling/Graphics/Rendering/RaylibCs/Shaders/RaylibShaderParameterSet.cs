using System.Numerics;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders;

/// <summary>
/// A CPU-side cache of uniform values. Represents a single "Material" instance 
/// that shares a common RaylibShader.
/// </summary>
public class RaylibShaderParameterSet(RaylibShader baseShader)
{
    public RaylibShader BaseShader { get; } = baseShader;

    // Strongly-typed dictionaries to prevent boxing and GC allocation per frame
    private readonly Dictionary<int, float> _floats = new Dictionary<int, float>();
    private readonly Dictionary<int, int> _ints = new Dictionary<int, int>();
    private readonly Dictionary<int, Vector2> _vec2S = new Dictionary<int, Vector2>();
    private readonly Dictionary<int, Vector3> _vec3S = new Dictionary<int, Vector3>();
    private readonly Dictionary<int, Vector4> _vec4S = new Dictionary<int, Vector4>();
    private readonly Dictionary<int, Texture2D> _textures = new Dictionary<int, Texture2D>();
    private readonly Dictionary<int, float[]> _floatArrays = new Dictionary<int, float[]>();

    // ========================================================================
    // Parametric Setters
    // ========================================================================

    public void SetValue(string uniformName, float value) => _floats[BaseShader.GetUniformLocation(uniformName)] = value;
    
    public void SetValue(string uniformName, int value) => _ints[BaseShader.GetUniformLocation(uniformName)] = value;
    
    public void SetValue(string uniformName, Vector2 value) => _vec2S[BaseShader.GetUniformLocation(uniformName)] = value;
    
    public void SetValue(string uniformName, Vector3 value) => _vec3S[BaseShader.GetUniformLocation(uniformName)] = value;
    
    public void SetValue(string uniformName, Vector4 value) => _vec4S[BaseShader.GetUniformLocation(uniformName)] = value;
    
    public void SetValue(string uniformName, Color color) => _vec4S[BaseShader.GetUniformLocation(uniformName)] = new Vector4(color.R / 255f, color.G / 255f, color.B / 255f, color.A / 255f);
    
    public void SetTexture(string uniformName, Texture2D texture) => _textures[BaseShader.GetUniformLocation(uniformName)] = texture;
    
    public void SetValue(string uniformName, float[] values) => _floatArrays[BaseShader.GetUniformLocation(uniformName)] = values;

    // ========================================================================
    // Render Execution
    // ========================================================================

    /// <summary>
    /// Uploads all cached parameters to the GPU. 
    /// Call this IMMEDIATELY BEFORE drawing the model/mesh associated with this material.
    /// </summary>
    public void ApplyShaderParameters()
    {
        Shader shader = BaseShader.Shader;

        foreach (var kvp in _floats)
        {
            unsafe
            {
                float val = kvp.Value;
                Raylib.SetShaderValue(shader, kvp.Key, &val, ShaderUniformDataType.Float);
            }
        }

        foreach (var kvp in _ints)
        {
            unsafe
            {
                int val = kvp.Value;
                Raylib.SetShaderValue(shader, kvp.Key, &val, ShaderUniformDataType.Int);
            }
        }

        foreach (var kvp in _vec2S)
        {
            unsafe
            {
                Vector2 val = kvp.Value;
                Raylib.SetShaderValue(shader, kvp.Key, &val, ShaderUniformDataType.Vec2);
            }
        }

        foreach (var kvp in _vec3S)
        {
            unsafe
            {
                Vector3 val = kvp.Value;
                Raylib.SetShaderValue(shader, kvp.Key, &val, ShaderUniformDataType.Vec3);
            }
        }

        foreach (var kvp in _vec4S)
        {
            unsafe
            {
                Vector4 val = kvp.Value;
                Raylib.SetShaderValue(shader, kvp.Key, &val, ShaderUniformDataType.Vec4);
            }
        }

        foreach (var kvp in _floatArrays)
        {
            unsafe
            {
                fixed (float* ptr = kvp.Value)
                {
                    Raylib.SetShaderValueV(shader, kvp.Key, ptr, ShaderUniformDataType.Float, kvp.Value.Length);
                }
            }
        }

        foreach (var kvp in _textures)
        {
            Raylib.SetShaderValueTexture(shader, kvp.Key, kvp.Value);
        }
    }

    /// <summary>
    /// Binds the base shader to a Raylib Material struct, preparing it for DrawModel().
    /// </summary>
    public void AssignToMaterial(ref Material raylibMaterial)
    {
        raylibMaterial.Shader = BaseShader.Shader;
    }
}