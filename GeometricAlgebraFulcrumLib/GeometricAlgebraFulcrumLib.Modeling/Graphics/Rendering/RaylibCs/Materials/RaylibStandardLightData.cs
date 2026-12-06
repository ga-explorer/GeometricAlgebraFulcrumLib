using System.Numerics;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Materials;

/// <summary>
/// A C# struct representing the standard lighting structure used in multiple shaders.
/// </summary>
public struct RaylibStandardLightData
{
    public bool Enabled;
    
    public int Type;
    
    public Vector3 Position;
    
    public Vector3 Target;
    
    public Vector4 Color;
}