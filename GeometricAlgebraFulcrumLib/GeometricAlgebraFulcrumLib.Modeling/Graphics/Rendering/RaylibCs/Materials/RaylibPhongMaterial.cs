using System.Numerics;
using Raylib_cs;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Materials;

/// <summary>
/// A strongly-typed data material for the Phong lighting model.
/// </summary>
public class RaylibPhongMaterial : RaylibMaterial
{
    // --- Strongly Typed Shader Uniforms ---
    public Vector3 Ka { get; set; } = new Vector3(0.1f);
    
    public Vector3 Kd { get; set; } = new Vector3(0.8f);
    
    public Vector3 Ks { get; set; } = new Vector3(1.0f);
    
    public float Kn { get; set; } = 32.0f;
    
    public Vector3 LightPos { get; set; } = Vector3.Zero;
    
    public Vector3 ViewPos { get; set; } = Vector3.Zero;
    
    // --- Textures ---
    public Texture2D? DiffuseMap { get; set; }

    // --- Cached GPU Locations ---
    private readonly int _locKa;
    private readonly int _locKd;
    private readonly int _locKs;
    private readonly int _locKn;
    private readonly int _locLightPos;
    private readonly int _locViewPos;

    public RaylibPhongMaterial(RaylibPhongShader baseShader) : base(baseShader.Shader)
    {
        // Cache locations at instantiation to guarantee zero string-lookups per frame
        _locKa = Raylib.GetShaderLocation(Shader, "Ka");
        _locKd = Raylib.GetShaderLocation(Shader, "Kd");
        _locKs = Raylib.GetShaderLocation(Shader, "Ks");
        _locKn = Raylib.GetShaderLocation(Shader, "Kn");
        _locLightPos = Raylib.GetShaderLocation(Shader, "lightPos");
        _locViewPos = Raylib.GetShaderLocation(Shader, "viewPos");
    }

    public override void ApplyUniforms()
    {
        unsafe
        {
            // Direct, zero-allocation uniform data upload to the GPU 
            Vector3 ka = Ka; 
            Raylib.SetShaderValue(Shader, _locKa, &ka, ShaderUniformDataType.Vec3);
        
            Vector3 kd = Kd; 
            Raylib.SetShaderValue(Shader, _locKd, &kd, ShaderUniformDataType.Vec3);
        
            Vector3 ks = Ks; 
            Raylib.SetShaderValue(Shader, _locKs, &ks, ShaderUniformDataType.Vec3);
        
            float kn = Kn;   
            Raylib.SetShaderValue(Shader, _locKn, &kn, ShaderUniformDataType.Float);
        
            Vector3 lightPos = LightPos; 
            Raylib.SetShaderValue(Shader, _locLightPos, &lightPos, ShaderUniformDataType.Vec3);
        
            Vector3 viewPos = ViewPos;   
            Raylib.SetShaderValue(Shader, _locViewPos, &viewPos, ShaderUniformDataType.Vec3);
        }
    }
}