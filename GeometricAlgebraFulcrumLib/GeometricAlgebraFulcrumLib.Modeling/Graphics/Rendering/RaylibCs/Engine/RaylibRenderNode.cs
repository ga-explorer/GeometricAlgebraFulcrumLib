using System.Numerics;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Materials;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Engine;

/// <summary>
/// Represents a single drawable entity in the scene, decoupled from Raylib's internal Model struct.
/// </summary>
public class RaylibRenderNode
{
    public Mesh Mesh { get; set; }
    
    public RaylibMaterial Material { get; set; }
    
    public Matrix4x4 Transform { get; set; } = Matrix4x4.Identity;
    
    // --- Added BaseColor to replicate Raylib's native tinting ---
    public Color BaseColor { get; set; } = Color.White;
    
    // --- Production Features ---
    
    /// <summary>
    /// Determines if this node should be submitted to the render queue.
    /// </summary>
    public bool IsVisible { get; set; } = true;

    /// <summary>
    /// Transparent nodes must be drawn back-to-front after all opaque nodes are drawn.
    /// </summary>
    public bool IsTransparent { get; set; } = false;

    /// <summary>
    /// Pre-calculated world-space bounding box for Frustum Culling.
    /// </summary>
    public BoundingBox WorldBounds { get; set; }
}