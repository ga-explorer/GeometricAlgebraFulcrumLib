using System.Numerics;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;

/// <summary>
/// Safe C# wrapper for raylib camera and screen‑space utility functions.
/// All methods map directly to the underlying Raylib API, using standard C# types
/// (bool, string, ref struct) instead of unsafe pointers or CBool.
/// </summary>
public static class RaylibCameraUtils
{
    // ========================================================================
    // 2D Camera Support (from core)
    // ========================================================================

    /// <summary>
    /// Initialize 2D mode with a custom camera.
    /// </summary>
    public static ref Camera2D BeginDrawing(this ref Camera2D camera)
    {
        Raylib.BeginMode2D(camera);
        return ref camera;
    }

    /// <summary>
    /// Ends 2D mode with custom camera.
    /// </summary>
    public static void EndDrawing(this ref Camera2D camera)
    {
        Raylib.EndMode2D();
    }

    /// <summary>
    /// Returns the camera transform matrix for a 2D camera.
    /// </summary>
    public static Matrix4x4 GetMatrix2D(this ref Camera2D camera)
    {
        return Raylib.GetCameraMatrix2D(camera);
    }

    /// <summary>
    /// Converts a world position (2D) to screen space (2D) using a 2D camera.
    /// </summary>
    public static Vector2 GetWorldToScreen2D(this ref Camera2D camera, Vector2 position)
    {
        return Raylib.GetWorldToScreen2D(position, camera);
    }

    /// <summary>
    /// Converts a screen position (2D) to world space (2D) using a 2D camera.
    /// </summary>
    public static Vector2 GetScreenToWorld2D(this ref Camera2D camera, Vector2 position)
    {
        return Raylib.GetScreenToWorld2D(position, camera);
    }

    // ========================================================================
    // Camera System Functions (Module: camera)
    // ========================================================================

    /// <summary>
    /// Initialize 3D mode with a custom camera.
    /// </summary>
    public static ref Camera3D BeginDrawing(this ref Camera3D camera)
    {
        Raylib.BeginMode3D(camera);
        
        return ref camera;
    }

    /// <summary>
    /// Ends 3D mode with custom camera.
    /// </summary>
    public static void EndDrawing(this ref Camera3D camera)
    {
        Raylib.EndMode3D();
    }

    /// <summary>
    /// Update camera position for a given camera mode.
    /// </summary>
    /// <param name="camera">Camera reference to update.</param>
    /// <param name="mode">Camera mode (free, orbital, first person, etc.).</param>
    public static ref Camera3D Update(this ref Camera3D camera, CameraMode mode)
    {
        unsafe
        {
            fixed (Camera3D* ptr = &camera)
            {
                Raylib.UpdateCamera(ptr, mode);
            }
        }
        
        return ref camera;
    }

    /// <summary>
    /// Update camera movement, rotation and zoom manually.
    /// </summary>
    /// <param name="camera">Camera reference to update.</param>
    /// <param name="movement">Delta movement vector.</param>
    /// <param name="rotation">Delta rotation angles (pitch, yaw, roll).</param>
    /// <param name="zoom">Delta zoom (field of view or distance).</param>
    public static ref Camera3D Update(this ref Camera3D camera, Vector3 movement, Vector3 rotation, float zoom)
    {
        unsafe
        {
            fixed (Camera3D* ptr = &camera)
            {
                Raylib.UpdateCameraPro(ptr, movement, rotation, zoom);
            }
        }
        
        return ref camera;
    }

    /// <summary>
    /// Returns the camera's forward direction vector (normalized).
    /// </summary>
    public static Vector3 GetForward(this ref Camera3D camera)
    {
        unsafe
        {
            fixed (Camera3D* ptr = &camera)
            {
                return Raylib.GetCameraForward(ptr);
            }
        }
    }

    /// <summary>
    /// Returns the camera's up direction vector (normalized).
    /// Note: may not be perpendicular to the forward vector.
    /// </summary>
    public static Vector3 GetUp(this ref Camera3D camera)
    {
        unsafe
        {
            fixed (Camera3D* ptr = &camera)
            {
                return Raylib.GetCameraUp(ptr);
            }
        }
    }

    /// <summary>
    /// Returns the camera's right direction vector (normalized).
    /// </summary>
    public static Vector3 GetRight(this ref Camera3D camera)
    {
        unsafe
        {
            fixed (Camera3D* ptr = &camera)
            {
                return Raylib.GetCameraRight(ptr);
            }
        }
    }

    /// <summary>
    /// Moves the camera forward (along its forward axis).
    /// </summary>
    /// <param name="camera">Camera reference.</param>
    /// <param name="distance">Distance to move.</param>
    /// <param name="moveInWorldPlane">If true, movement is constrained to the XZ plane.</param>
    public static ref Camera3D MoveForward(this ref Camera3D camera, float distance, bool moveInWorldPlane)
    {
        unsafe
        {
            fixed (Camera3D* ptr = &camera)
            {
                Raylib.CameraMoveForward(ptr, distance, moveInWorldPlane ? 1 : 0);
            }
        }
        
        return ref camera;
    }

    /// <summary>
    /// Moves the camera up (along its up axis).
    /// </summary>
    public static ref Camera3D MoveUp(this ref Camera3D camera, float distance)
    {
        unsafe
        {
            fixed (Camera3D* ptr = &camera)
            {
                Raylib.CameraMoveUp(ptr, distance);
            }
        }
        
        return ref camera;
    }

    /// <summary>
    /// Moves the camera right (along its right axis).
    /// </summary>
    /// <param name="camera">Camera reference.</param>
    /// <param name="distance">Distance to move.</param>
    /// <param name="moveInWorldPlane">If true, movement is constrained to the XZ plane.</param>
    public static ref Camera3D MoveRight(this ref Camera3D camera, float distance, bool moveInWorldPlane)
    {
        unsafe
        {
            fixed (Camera3D* ptr = &camera)
            {
                Raylib.CameraMoveRight(ptr, distance, moveInWorldPlane ? 1 : 0);
            }
        }
        
        return ref camera;
    }

    /// <summary>
    /// Moves the camera position closer/farther to/from its target.
    /// </summary>
    public static ref Camera3D MoveToTarget(this ref Camera3D camera, float delta)
    {
        unsafe
        {
            fixed (Camera3D* ptr = &camera)
            {
                Raylib.CameraMoveToTarget(ptr, delta);
            }
        }
        
        return ref camera;
    }

    /// <summary>
    /// Rotates the camera around its up vector (yaw).
    /// </summary>
    /// <param name="camera">Camera reference.</param>
    /// <param name="angle">Rotation angle in radians.</param>
    /// <param name="rotateAroundTarget">If true, rotates around target; otherwise around position.</param>
    public static ref Camera3D Yaw(this ref Camera3D camera, float angle, bool rotateAroundTarget)
    {
        unsafe
        {
            fixed (Camera3D* ptr = &camera)
            {
                Raylib.CameraYaw(ptr, angle, rotateAroundTarget ? 1 : 0);
            }
        }
        
        return ref camera;
    }

    /// <summary>
    /// Rotates the camera around its right vector (pitch).
    /// </summary>
    /// <param name="camera">Camera reference.</param>
    /// <param name="angle">Rotation angle in radians.</param>
    /// <param name="lockView">If true, prevents pitch from exceeding ±90°.</param>
    /// <param name="rotateAroundTarget">If true, rotates around target; otherwise around position.</param>
    /// <param name="rotateUp">If true, rotates the up vector as well.</param>
    public static ref Camera3D Pitch(this ref Camera3D camera, float angle, bool lockView, bool rotateAroundTarget, bool rotateUp)
    {
        unsafe
        {
            fixed (Camera3D* ptr = &camera)
            {
                Raylib.CameraPitch(ptr, angle,
                    lockView ? 1 : 0,
                    rotateAroundTarget ? 1 : 0,
                    rotateUp ? 1 : 0);
            }
        }
        
        return ref camera;
    }

    /// <summary>
    /// Rotates the camera around its forward vector (roll).
    /// </summary>
    public static ref Camera3D Roll(this ref Camera3D camera, float angle)
    {
        unsafe
        {
            fixed (Camera3D* ptr = &camera)
            {
                Raylib.CameraRoll(ptr, angle);
            }
        }
        
        return ref camera;
    }

    /// <summary>
    /// Returns the camera view matrix (for 3D cameras).
    /// </summary>
    public static Matrix4x4 GetViewMatrix(this ref Camera3D camera)
    {
        unsafe
        {
            fixed (Camera3D* ptr = &camera)
            {
                return Raylib.GetCameraViewMatrix(ptr);
            }
        }
    }

    /// <summary>
    /// Returns the camera projection matrix (for 3D cameras).
    /// </summary>
    /// <param name="camera">Camera reference.</param>
    /// <param name="aspect">Aspect ratio (width/height).</param>
    public static Matrix4x4 GetProjectionMatrix(this ref Camera3D camera, float aspect)
    {
        unsafe
        {
            fixed (Camera3D* ptr = &camera)
            {
                return Raylib.GetCameraProjectionMatrix(ptr, aspect);
            }
        }
    }

    // ========================================================================
    // Screen‑Space Functions (3D Camera)
    // ========================================================================

    /// <summary>
    /// Get a ray trace from screen position (e.g., mouse) for a 3D camera.
    /// Uses current screen size.
    /// </summary>
    public static Ray GetScreenToWorldRay(this ref Camera3D camera, Vector2 position)
    {
        return Raylib.GetScreenToWorldRay(position, camera);
    }

    /// <summary>
    /// Get a ray trace from screen position (e.g., mouse) for a 3D camera,
    /// using a custom viewport size.
    /// </summary>
    public static Ray GetScreenToWorldRay(this ref Camera3D camera, Vector2 position, int width, int height)
    {
        return Raylib.GetScreenToWorldRayEx(position, camera, width, height);
    }

    /// <summary>
    /// Returns the view matrix for a 3D camera (equivalent to GetCameraMatrix).
    /// </summary>
    public static Matrix4x4 GetMatrix(this ref Camera3D camera)
    {
        return Raylib.GetCameraMatrix(camera);
    }

    /// <summary>
    /// Converts a world position (3D) to screen space (2D) using a 3D camera.
    /// Uses current screen size.
    /// </summary>
    public static Vector2 GetWorldToScreen(this ref Camera3D camera, Vector3 position)
    {
        return Raylib.GetWorldToScreen(position, camera);
    }

    /// <summary>
    /// Converts a world position (3D) to screen space (2D) using a 3D camera,
    /// with a custom viewport size.
    /// </summary>
    public static Vector2 GetWorldToScreen(this ref Camera3D camera, Vector3 position, int width, int height)
    {
        return Raylib.GetWorldToScreenEx(position, camera, width, height);
    }

    // ========================================================================
    // Drawing Functions (3D Camera)
    // ========================================================================

    public static ref Camera3D DrawBillboard(this ref Camera3D camera, Texture2D texture, Vector3 position, float size, Color tint)
    {
        Raylib.DrawBillboard(camera, texture, position, size, tint);
        return ref camera;
    }

    public static ref Camera3D DrawBillboard(this ref Camera3D camera, Texture2D texture, Rectangle source, Vector3 position, Vector2 size, Color tint)
    {
        Raylib.DrawBillboardRec(camera, texture, source, position, size, tint);
        return ref camera;
    }

    public static ref Camera3D DrawBillboard(this ref Camera3D camera, Texture2D texture, Rectangle source, Vector3 position, Vector3 up, Vector2 size, Vector2 origin, float rotation, Color tint)
    {
        Raylib.DrawBillboardPro(camera, texture, source, position, up, size, origin, rotation, tint);
        return ref camera;
    }
}