using System.Numerics;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core
{
    /// <summary>
    /// Safe C# wrapper for raylib model loading, management, and drawing functions.
    /// All methods map directly to the underlying Raylib API, using standard C# types
    /// (string, bool, Vector3, etc.) instead of unsafe pointers or CBool.
    /// </summary>
    public static class RaylibModelUtils
    {
        // ========================================================================
        // Model Management
        // ========================================================================

        /// <summary>
        /// Load a model from a file (meshes and materials).
        /// </summary>
        /// <param name="fileName">Path to the model file.</param>
        /// <returns>The loaded Model.</returns>
        public static unsafe Model LoadFromFile(string fileName)
        {
            return string.IsNullOrEmpty(fileName) 
                ? new Model() // Return empty/invalid model
                : Raylib.LoadModel(RaylibUtils.StringToSBytePtr(fileName));
        }

        /// <summary>
        /// Load a model from a generated mesh (using default material).
        /// </summary>
        public static Model LoadFromMesh(ref Mesh mesh)
        {
            return Raylib.LoadModelFromMesh(mesh);
        }

        /// <summary>
        /// Check if a model is valid (loaded in GPU, VAO/VBOs).
        /// </summary>
        public static bool IsValid(this Model model)
        {
            return Raylib.IsModelValid(model);
        }

        /// <summary>
        /// Unload a model from memory (RAM and/or VRAM).
        /// </summary>
        public static void Unload(this ref Model model)
        {
            Raylib.UnloadModel(model);
        }


        /// <summary>
        /// Compute the model's bounding box limits (considers all meshes).
        /// </summary>
        public static BoundingBox GetBoundingBox(this ref Model model)
        {
            return Raylib.GetModelBoundingBox(model);
        }

        // ========================================================================
        // Model Drawing
        // ========================================================================

        /// <summary>
        /// Draw a model (with texture if set) at a given position with uniform scaling.
        /// </summary>
        public static ref Model Draw(this ref Model model, Vector3 position, float scale, Color tint)
        {
            Raylib.DrawModel(model, position, scale, tint);
            return ref model;
        }

        /// <summary>
        /// Draw a model with extended parameters (position, rotation axis/angle, scale, tint).
        /// </summary>
        public static ref Model DrawModel(
            this ref Model model,
            Vector3 position,
            Vector3 rotationAxis,
            float rotationAngle,
            Vector3 scale,
            Color tint
        )
        {
            Raylib.DrawModelEx(model, position, rotationAxis, rotationAngle, scale, tint);
            return ref model;
        }

        /// <summary>
        /// Draw a model in wireframe mode (with texture if set) at a given position with uniform scaling.
        /// </summary>
        public static ref Model DrawWires(this ref Model model, Vector3 position, float scale, Color tint)
        {
            Raylib.DrawModelWires(model, position, scale, tint);
            return ref model;
        }

        /// <summary>
        /// Draw a model in wireframe mode with extended parameters (position, rotation axis/angle,
        /// scale, tint).
        /// </summary>
        public static ref Model DrawWires(
            this ref Model model,
            Vector3 position,
            Vector3 rotationAxis,
            float rotationAngle,
            Vector3 scale,
            Color tint
        )
        {
            Raylib.DrawModelWiresEx(model, position, rotationAxis, rotationAngle, scale, tint);
            return ref model;
        }
        
        // ========================================================================
        // Model Animation Updates
        // ========================================================================

        /// <summary>
        /// Update model animation pose by applying a single animation frame.
        /// This updates vertex buffers and bone matrices in the model.
        /// </summary>
        /// <param name="model">The model to animate.</param>
        /// <param name="anim">The animation data.</param>
        /// <param name="frame">The frame index (float, can be interpolated).</param>
        public static ref Model UpdateAnimation(this ref Model model, ModelAnimation anim, float frame)
        {
            Raylib.UpdateModelAnimation(model, anim, frame);
            return ref model;
        }

        /// <summary>
        /// Update model animation pose by blending two animations.
        /// Useful for transitions between animations.
        /// </summary>
        /// <param name="model">The model to animate.</param>
        /// <param name="animA">First animation data.</param>
        /// <param name="frameA">Frame index for the first animation.</param>
        /// <param name="animB">Second animation data.</param>
        /// <param name="frameB">Frame index for the second animation.</param>
        /// <param name="blend">Blend factor (0.0 = full A, 1.0 = full B).</param>
        public static ref Model UpdateAnimation(
            this ref Model model,
            ModelAnimation animA,
            float frameA,
            ModelAnimation animB,
            float frameB,
            float blend
        )
        {
            Raylib.UpdateModelAnimationEx(model, animA, frameA, animB, frameB, blend);
            return ref model;
        }

        // ========================================================================
        // Validation
        // ========================================================================

        /// <summary>
        /// Check if a model animation is valid for a given model.
        /// This verifies that the skeleton (bone count and hierarchy) matches.
        /// </summary>
        /// <param name="model">The model to check.</param>
        /// <param name="anim">The animation to validate.</param>
        /// <returns>True if the animation can be applied to the model.</returns>
        public static bool IsAnimationValid(this ref Model model, ModelAnimation anim)
        {
            return Raylib.IsModelAnimationValid(model, anim);
        }
    }
}