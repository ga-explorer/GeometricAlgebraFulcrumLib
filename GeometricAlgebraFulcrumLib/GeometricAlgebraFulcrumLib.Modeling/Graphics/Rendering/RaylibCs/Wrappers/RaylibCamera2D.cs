using System.Numerics;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Wrappers;

/// <summary>
/// An IDisposable wrapper for Camera2D that manages rendering scopes and delegates math operations.
/// </summary>
public record RaylibCamera2D : IDisposable
{
    public static implicit operator Camera2D(RaylibCamera2D cameraWrapper) 
        => cameraWrapper.CameraStruct;
        
    // ========================================================================
    // Camera Properties Mapping
    // ========================================================================

    /// <summary>
    /// The underlying Raylib Camera2D structure.
    /// </summary>
    public Camera2D CameraStruct;

    public bool IsDrawing { get; private set; }

    public Vector2 Offset { get => CameraStruct.Offset; set => CameraStruct.Offset = value; }
    
    public Vector2 Target { get => CameraStruct.Target; set => CameraStruct.Target = value; }
    
    public float Rotation { get => CameraStruct.Rotation; set => CameraStruct.Rotation = value; }
    
    public float Zoom { get => CameraStruct.Zoom; set => CameraStruct.Zoom = value; }


    public RaylibCamera2D(Vector2 offset, Vector2 target, float rotation, float zoom)
        : this(new Camera2D(offset, target, rotation, zoom))
    {
    }

    /// <summary>
    /// An IDisposable wrapper for Camera2D that manages rendering scopes and delegates math operations.
    /// </summary>
    public RaylibCamera2D(Camera2D camera)
    {
        CameraStruct = camera;
    }


    // ========================================================================
    // Scope Management
    // ========================================================================

    /// <summary>
    /// Begins the 2D drawing mode and returns the wrapper to be used in a 'using' statement.
    /// </summary>
    public RaylibCamera2D BeginDrawing()
    {
        if (IsDrawing) return this;
            
        CameraStruct.BeginDrawing();
        IsDrawing = true;
            
        return this;
    }

    // ========================================================================
    // Space Transformations & Matrices
    // ========================================================================

    public Matrix4x4 GetMatrix() => CameraStruct.GetMatrix2D();
        
    public Vector2 GetWorldToScreen(Vector2 position) => CameraStruct.GetWorldToScreen2D(position);
        
    public Vector2 GetScreenToWorld(Vector2 position) => CameraStruct.GetScreenToWorld2D(position);
    
    /// <summary>
    /// Ends the 2D drawing mode manually.
    /// </summary>
    public void EndDrawing()
    {
        if (!IsDrawing) return;
            
        CameraStruct.EndDrawing();
        IsDrawing = false;
    }

    /// <summary>
    /// Ends the 2D drawing mode automatically when the 'using' block concludes.
    /// </summary>
    public void Dispose()
    {
        if (!IsDrawing) return;
            
        CameraStruct.EndDrawing();
        IsDrawing = false;
    }
}