using System.Numerics;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Wrappers
{
    /// <summary>
    /// Safe IDisposable wrapper for Raylib_cs.Model.
    /// Ensures meshes, materials, and internal VRAM allocations are explicitly released.
    /// </summary>
    public record RaylibModel : IDisposable
    {
        #region Static Loading Methods

        /// <summary>
        /// Load a model from a file (meshes and materials).
        /// </summary>
        public static RaylibModel LoadFromFile(string fileName)
        {
            return new RaylibModel(RaylibModelUtils.LoadFromFile(fileName));
        }

        /// <summary>
        /// Load a model from a generated mesh (using default material).
        /// </summary>
        public static RaylibModel LoadFromMesh(Mesh mesh)
        {
            var meshStruct = mesh;
            return new RaylibModel(RaylibModelUtils.LoadFromMesh(ref meshStruct));
        }

        #endregion
    
        /// <summary>
        /// Allows the wrapper to be passed directly to Raylib API methods expecting a Model.
        /// </summary>
        public static implicit operator Model(RaylibModel wrapper) => wrapper.ModelStruct;
        
        
        #region Properties (Safe Data Access)

        public Model ModelStruct { get; private set; }

        public bool IsDisposed { get; private set; }

        /// <summary>
        /// Local transform matrix.
        /// </summary>
        public Matrix4x4 LocalTransform
        {
            get => ModelStruct.Transform;
            set
            {
                var model = ModelStruct;
                model.Transform = value;
                ModelStruct = model;
            }
        }

        /// <summary>
        /// Number of meshes in the model.
        /// </summary>
        public int MeshCount => ModelStruct.MeshCount;

        /// <summary>
        /// Number of materials in the model.
        /// </summary>
        public int MaterialCount => ModelStruct.MaterialCount;

        /// <summary>
        /// Skeleton for animation.
        /// </summary>
        public ModelSkeleton Skeleton => ModelStruct.Skeleton;

        /// <summary>
        /// Bones animated transformation matrices as a managed span.
        /// </summary>
        public Span<Matrix4x4> BoneMatrices => ModelStruct.BoneMatricesAsSpan();

        /// <summary>
        /// Current animation pose as a managed span.
        /// </summary>
        public Span<Transform> CurrentPose => ModelStruct.CurrentPoseAsSpan();

        /// <summary>
        /// Mesh material number as a managed span.
        /// </summary>
        public Span<int> MeshMaterialNumber => ModelStruct.MeshMaterialAsSpan();

        /// <summary>
        /// Meshes array as a managed span.
        /// </summary>
        public Span<Mesh> Meshes => ModelStruct.MeshesAsSpan();

        #endregion
        
        
        /// <summary>
        /// Safe IDisposable wrapper for Raylib_cs.Model.
        /// Ensures meshes, materials, and internal VRAM allocations are explicitly released.
        /// </summary>
        public RaylibModel(Model model)
        {
            ModelStruct = model;
        }


        #region Management & Operations

        /// <summary>
        /// Check if the model is valid (loaded in GPU, VAO/VBOs).
        /// </summary>
        public bool IsValid()
        {
            return ModelStruct.IsValid();
        }

        /// <summary>
        /// Compute the model's bounding box limits (considers all meshes).
        /// </summary>
        public BoundingBox GetBoundingBox()
        {
            var model = ModelStruct;
            return model.GetBoundingBox();
        }

        #endregion

        #region Drawing Methods

        /// <summary>
        /// Draw a model (with texture if set) at a given position with uniform scaling.
        /// </summary>
        public RaylibModel Draw(Vector3 position, float scale, Color tint)
        {
            var model = ModelStruct;
            model.Draw(position, scale, tint);
            ModelStruct = model;
            return this;
        }

        /// <summary>
        /// Draw a model with extended parameters (position, rotation axis/angle, scale, tint).
        /// </summary>
        public RaylibModel Draw(Vector3 position, Vector3 rotationAxis, float rotationAngle, Vector3 scale, Color tint)
        {
            var model = ModelStruct;
            model.DrawModel(position, rotationAxis, rotationAngle, scale, tint);
            ModelStruct = model;
            return this;
        }

        /// <summary>
        /// Draw a model in wireframe mode (with texture if set) at a given position with uniform scaling.
        /// </summary>
        public RaylibModel DrawWires(Vector3 position, float scale, Color tint)
        {
            var model = ModelStruct;
            model.DrawWires(position, scale, tint);
            ModelStruct = model;
            return this;
        }

        /// <summary>
        /// Draw a model in wireframe mode with extended parameters (position, rotation axis/angle, scale, tint).
        /// </summary>
        public RaylibModel DrawWires(Vector3 position, Vector3 rotationAxis, float rotationAngle, Vector3 scale, Color tint)
        {
            var model = ModelStruct;
            model.DrawWires(position, rotationAxis, rotationAngle, scale, tint);
            ModelStruct = model;
            return this;
        }

        #endregion

        #region Animation Updates

        /// <summary>
        /// Update model animation pose by applying a single animation frame.
        /// </summary>
        public RaylibModel UpdateAnimation(ModelAnimation anim, float frame)
        {
            var model = ModelStruct;
            model.UpdateAnimation(anim, frame);
            ModelStruct = model;
            return this;
        }

        /// <summary>
        /// Update model animation pose by blending two animations.
        /// </summary>
        public RaylibModel UpdateAnimation(ModelAnimation animA, float frameA, ModelAnimation animB, float frameB, float blend)
        {
            var model = ModelStruct;
            model.UpdateAnimation(animA, frameA, animB, frameB, blend);
            ModelStruct = model;
            return this;
        }

        /// <summary>
        /// Check if a model animation is valid for this model.
        /// </summary>
        public bool IsAnimationValid(ModelAnimation anim)
        {
            var model = ModelStruct;
            return model.IsAnimationValid(anim);
        }

        #endregion

        public void Dispose()
        {
            if (IsDisposed) return;
            
            Raylib.UnloadModel(ModelStruct);
            IsDisposed = true;
            
            GC.SuppressFinalize(this);
        }
    }
}