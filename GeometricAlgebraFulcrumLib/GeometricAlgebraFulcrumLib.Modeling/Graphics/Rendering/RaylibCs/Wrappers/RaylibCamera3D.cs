using System.Numerics;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Wrappers
{
    /// <summary>
    /// An IDisposable wrapper for Camera3D that manages rendering scopes and delegates 3D math and movement operations.
    /// </summary>
    public record RaylibCamera3D : IDisposable
    {
        public static implicit operator Camera3D(RaylibCamera3D cameraWrapper) 
            => cameraWrapper.CameraStruct;
        
        
        // ========================================================================
        // Camera Properties Mapping
        // ========================================================================

        /// <summary>
        /// The underlying Raylib Camera3D structure.
        /// </summary>
        public Camera3D CameraStruct;

        public bool IsDrawing { get; private set; }

        public Vector3 Position { get => CameraStruct.Position; set => CameraStruct.Position = value; }
        
        public Vector3 Target { get => CameraStruct.Target; set => CameraStruct.Target = value; }
        
        public Vector3 Up { get => CameraStruct.Up; set => CameraStruct.Up = value; }
        
        public float FovY { get => CameraStruct.FovY; set => CameraStruct.FovY = value; }
        
        public CameraProjection Projection { get => CameraStruct.Projection; set => CameraStruct.Projection = value; }
        

        public RaylibCamera3D(Vector3 position, Vector3 target, Vector3 up, float fovY, CameraProjection projection)
            : this(new Camera3D(position, target, up, fovY, projection)) { }

        /// <summary>
        /// An IDisposable wrapper for Camera3D that manages rendering scopes and delegates 3D math and movement operations.
        /// </summary>
        public RaylibCamera3D(Camera3D camera)
        {
            CameraStruct = camera;
        }


        // ========================================================================
        // Scope Management
        // ========================================================================

        /// <summary>
        /// Begins the 3D drawing mode and returns the wrapper to be used in a 'using' statement.
        /// </summary>
        public RaylibCamera3D BeginDrawing()
        {
            if (IsDrawing) return this;
            
            CameraStruct.BeginDrawing();
            IsDrawing = true;
            
            return this;
        }

        // ========================================================================
        // Updates & Movement
        // ========================================================================

        public RaylibCamera3D Update(CameraMode mode)
        {
            CameraStruct.Update(mode);
            return this;
        }

        public RaylibCamera3D Update(Vector3 movement, Vector3 rotation, float zoom)
        {
            CameraStruct.Update(movement, rotation, zoom);
            return this;
        }

        public RaylibCamera3D MoveForward(float distance, bool moveInWorldPlane)
        {
            CameraStruct.MoveForward(distance, moveInWorldPlane);
            return this;
        }

        public RaylibCamera3D MoveUp(float distance)
        {
            CameraStruct.MoveUp(distance);
            return this;
        }

        public RaylibCamera3D MoveRight(float distance, bool moveInWorldPlane)
        {
            CameraStruct.MoveRight(distance, moveInWorldPlane);
            return this;
        }

        public RaylibCamera3D MoveToTarget(float delta)
        {
            CameraStruct.MoveToTarget(delta);
            return this;
        }

        public RaylibCamera3D Yaw(float angle, bool rotateAroundTarget)
        {
            CameraStruct.Yaw(angle, rotateAroundTarget);
            return this;
        }

        public RaylibCamera3D Pitch(float angle, bool lockView, bool rotateAroundTarget, bool rotateUp)
        {
            CameraStruct.Pitch(angle, lockView, rotateAroundTarget, rotateUp);
            return this;
        }

        public RaylibCamera3D Roll(float angle)
        {
            CameraStruct.Roll(angle);
            return this;
        }

        // ========================================================================
        // Space Transformations & Matrices
        // ========================================================================

        public Vector3 GetForward() 
            => CameraStruct.GetForward();
        
        public Vector3 GetUp() 
            => CameraStruct.GetUp();
        
        public Vector3 GetRight() 
            => CameraStruct.GetRight();
        
        public Matrix4x4 GetViewMatrix() 
            => CameraStruct.GetViewMatrix();
        
        public Matrix4x4 GetProjectionMatrix(float aspect) 
            => CameraStruct.GetProjectionMatrix(aspect);
        
        public Matrix4x4 GetMatrix() 
            => CameraStruct.GetMatrix();
        
        public Ray GetScreenToWorldRay(Vector2 position) 
            => CameraStruct.GetScreenToWorldRay(position);
        
        public Ray GetScreenToWorldRay(Vector2 position, int width, int height) 
            => CameraStruct.GetScreenToWorldRay(position, width, height);
        
        public Vector2 GetWorldToScreen(Vector3 position) 
            => CameraStruct.GetWorldToScreen(position);
        
        public Vector2 GetWorldToScreen(Vector3 position, int width, int height) 
            => CameraStruct.GetWorldToScreen(position, width, height);

        // ========================================================================
        // 3D Specific Drawing Utilities
        // ========================================================================

        public RaylibCamera3D DrawBillboard(Texture2D texture, Vector3 position, float size, Color tint)
        {
            CameraStruct.DrawBillboard(texture, position, size, tint);
            return this;
        }

        public RaylibCamera3D DrawBillboard(Texture2D texture, Rectangle source, Vector3 position, Vector2 size, Color tint)
        {
            CameraStruct.DrawBillboard(texture, source, position, size, tint);
            return this;
        }

        public RaylibCamera3D DrawBillboard(Texture2D texture, Rectangle source, Vector3 position, Vector3 up, Vector2 size, Vector2 origin, float rotation, Color tint)
        {
            CameraStruct.DrawBillboard(texture, source, position, up, size, origin, rotation, tint);
            return this;
        }
        
        
        /// <summary>
        /// Ends the 3D drawing mode manually.
        /// </summary>
        public void EndDrawing()
        {
            if (!IsDrawing) return;
            
            CameraStruct.EndDrawing();
            IsDrawing = false;
        }
        
        /// <summary>
        /// Ends the 3D drawing mode automatically when the 'using' block concludes.
        /// </summary>
        public void Dispose()
        {
            if (!IsDrawing) return;
            
            CameraStruct.EndDrawing();
            IsDrawing = false;
        }
    }
}