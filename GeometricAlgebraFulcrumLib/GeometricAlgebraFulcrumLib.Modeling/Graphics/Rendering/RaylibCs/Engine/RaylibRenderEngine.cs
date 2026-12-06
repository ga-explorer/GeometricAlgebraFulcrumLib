using System.Numerics;
using System.Runtime.InteropServices;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Materials;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Engine;

/// <summary>
/// A high-performance renderer supporting Frustum Culling, Hardware Instancing, 
/// Centralized Lighting, and a Post-Processing Pipeline. Optimized for Zero-GC allocations during rendering.
/// </summary>
public class RaylibRenderEngine : IDisposable
{
    // --- Render Queues ---
    private readonly List<RaylibRenderNode> _opaqueQueue = [];
    private readonly List<RaylibRenderNode> _transparentQueue = [];
    
    // --- Hardware Instancing (Pooled) ---
    private readonly Dictionary<InstanceKey, List<Matrix4x4>> _instanceBatches =
        new Dictionary<InstanceKey, List<Matrix4x4>>();

    // --- Native Allocations ---
    private Material _batchMaterial;
    private readonly Texture2D _defaultWhiteTexture;
    
    // Add a field to hold the default native shader
    private readonly Shader _defaultShader;
    
    // --- Post-Processing Targets ---
    private RenderTexture2D _renderTargetA;
    private RenderTexture2D _renderTargetB;

    // --- Centralized Lighting Settings ---
    public Vector3 GlobalLightPosition { get; set; } = new Vector3(8.0f, 8.0f, 8.0f);
    
    public Vector3 GlobalAmbientColor { get; set; } = new Vector3(0.15f, 0.15f, 0.15f);

    public RaylibRenderEngine()
    {
        unsafe
        {
            // Allocate unmanaged material maps exactly once at startup
            _batchMaterial = Raylib.LoadMaterialDefault();
            
            // Cache the default shader immediately after loading!
            _defaultShader = _batchMaterial.Shader; 
            
            _defaultWhiteTexture = _batchMaterial.Maps[(int)MaterialMapIndex.Albedo].Texture;

            // Initialize Render Targets for Post-Processing
            ValidateRenderTargets();
        }
    }

    /// <summary>
    /// Submits a node for rendering this frame.
    /// </summary>
    public void Submit(RaylibRenderNode node)
    {
        if (!node.IsVisible) return;

        if (node.IsTransparent)
            _transparentQueue.Add(node);
        else
            _opaqueQueue.Add(node);
    }

    /// <summary>
    /// Processes culling, sorting, instancing, and drawing, followed by post-processing.
    /// </summary>
    /// <summary>
    /// Processes culling, sorting, instancing, and drawing, followed by post-processing.
    /// </summary>
    public void Draw(Camera3D camera, Action? customDebugDraw3D = null, params ReadOnlySpan<RaylibShader> postProcessShaders)
    {
        ValidateRenderTargets();

        // 1. Generate Camera Frustum for Culling
        BoundingFrustum frustum = new BoundingFrustum(GetViewProjectionMatrix(camera));

        // 2. Sort Queues (Zero-Allocation)
        SortQueues(camera.Position);

        // 3. Begin Base Scene Pass
        Raylib.BeginTextureMode(_renderTargetA);
        Raylib.ClearBackground(Color.DarkGray);
        Raylib.BeginMode3D(camera);

        DrawQueue(_opaqueQueue, frustum, camera.Position);
        DrawQueue(_transparentQueue, frustum, camera.Position);

        // Execute immediate-mode 3D drawing inside the RenderTarget
        // WARNING: Ensure the caller uses static methods or cached delegates here to prevent closure allocations.
        customDebugDraw3D?.Invoke();

        Raylib.EndMode3D();
        Raylib.EndTextureMode();

        // 4. Post-Processing Pipeline
        ExecutePostProcessing(postProcessShaders);

        // 5. Clear for next frame (retains internal capacity)
        _opaqueQueue.Clear();
        _transparentQueue.Clear();
    }

    // ========================================================================
    // Post-Processing Logic
    // ========================================================================

    private void ExecutePostProcessing(ReadOnlySpan<RaylibShader> postProcessShaders)
    {
        if (postProcessShaders.Length == 0)
        {
            DrawRenderTarget(_renderTargetA, null);
            return;
        }

        RenderTexture2D source = _renderTargetA;
        RenderTexture2D dest = _renderTargetB;

        for (int i = 0; i < postProcessShaders.Length; i++)
        {
            bool isLastPass = (i == postProcessShaders.Length - 1);

            if (!isLastPass)
            {
                Raylib.BeginTextureMode(dest);
                DrawRenderTarget(source, postProcessShaders[i]);
                Raylib.EndTextureMode();
                (source, dest) = (dest, source);
            }
            else
            {
                DrawRenderTarget(source, postProcessShaders[i]);
            }
        }
    }

    // ========================================================================
    // Utility & Core Render Functions
    // ========================================================================

    private void SortQueues(Vector3 cameraPos)
    {
        // Zero-allocation sorting by casting the List<T> backing array to a Span<T>.
        // This leverages generic constraints to prevent the readonly struct from boxing into an IComparer object.
        CollectionsMarshal.AsSpan(_transparentQueue).Sort(new TransparentComparer(cameraPos));
    }

    private unsafe void DrawQueue(List<RaylibRenderNode> queue, BoundingFrustum frustum, Vector3 cameraPos)
    {
        foreach (var batch in _instanceBatches.Values)
        {
            batch.Clear();
        }

        // A. Frustum Culling & Batching
        foreach (var node in queue)
        {
            if (!frustum.Contains(node.WorldBounds))
                continue; 

            // Color is removed from the key, allowing all colors to share a single batch
            var key = new InstanceKey(node.Mesh, node.Material);
            
            if (!_instanceBatches.TryGetValue(key, out var transforms))
            {
                transforms = new List<Matrix4x4>(128);
                _instanceBatches[key] = transforms;
            }
            
            Matrix4x4 transform = node.Transform;
            
            // Pack RGBA values (0.0f - 1.0f) into the unused 4th column
            transform.M14 = node.BaseColor.R / 255f;
            transform.M24 = node.BaseColor.G / 255f;
            transform.M34 = node.BaseColor.B / 255f;
            transform.M44 = node.BaseColor.A / 255f;

            transforms.Add(transform);
        }

        // B. Dispatch Draw Calls
        foreach (var kvp in _instanceBatches)
        {
            var key = kvp.Key;
            var transforms = kvp.Value;

            if (transforms.Count == 0) continue;

            key.Material.ApplyUniforms();
            ApplyGlobalLighting(key.Material, cameraPos);

            _batchMaterial.Shader = key.Material.Shader;

            Raylib.SetMaterialTexture(ref _batchMaterial, MaterialMapIndex.Albedo, _defaultWhiteTexture);
            Raylib.SetMaterialTexture(ref _batchMaterial, MaterialMapIndex.Normal, _defaultWhiteTexture);
            Raylib.SetMaterialTexture(ref _batchMaterial, MaterialMapIndex.Roughness, _defaultWhiteTexture);
            Raylib.SetMaterialTexture(ref _batchMaterial, MaterialMapIndex.Emission, _defaultWhiteTexture);

            // Remove the BaseColor material assignment here, as it is now handled via instancing attributes
            _batchMaterial.Maps[(int)MaterialMapIndex.Albedo].Color = Color.White;
            BindMaterialTextures(key.Material, ref _batchMaterial);

            Span<Matrix4x4> span = CollectionsMarshal.AsSpan(transforms);
            for (int i = 0; i < span.Length; i++)
            {
                span[i] = Matrix4x4.Transpose(span[i]);
            }
            
            fixed (Matrix4x4* ptr = span)
            {
                Raylib.DrawMeshInstanced(key.Mesh, _batchMaterial, ptr, transforms.Count);
            }
            
            // // ✅ PASS THE UN-TRANSPOSED SPAN DIRECTLY TO THE POINTER
            // fixed (Matrix4x4* ptr = CollectionsMarshal.AsSpan(transforms))
            // {
            //     Raylib.DrawMeshInstanced(key.Mesh, _batchMaterial, ptr, transforms.Count);
            // }
            
        }
    }

    // ========================================================================
    // Post-Processing Logic
    // ========================================================================

    private void DrawRenderTarget(RenderTexture2D target, RaylibShader? shader)
    {
        Rectangle srcRec = new Rectangle(0, 0, target.Texture.Width, -target.Texture.Height);
        Rectangle destRec = new Rectangle(0, 0, Raylib.GetScreenWidth(), Raylib.GetScreenHeight());

        if (shader != null) Raylib.BeginShaderMode(shader.Shader);
        
        Raylib.DrawTexturePro(target.Texture, srcRec, destRec, Vector2.Zero, 0.0f, Color.White);
        
        if (shader != null) Raylib.EndShaderMode();
    }

    private void ValidateRenderTargets()
    {
        int w = Raylib.GetScreenWidth();
        int h = Raylib.GetScreenHeight();

        if (_renderTargetA.Texture.Width != w || _renderTargetA.Texture.Height != h)
        {
            if (_renderTargetA.Id != 0) Raylib.UnloadRenderTexture(_renderTargetA);
            if (_renderTargetB.Id != 0) Raylib.UnloadRenderTexture(_renderTargetB);

            _renderTargetA = Raylib.LoadRenderTexture(w, h);
            _renderTargetB = Raylib.LoadRenderTexture(w, h);
        }
    }

    // ========================================================================
    // Centralized Lighting Management
    // ========================================================================

    private unsafe void ApplyGlobalLighting(RaylibMaterial material, Vector3 cameraPos)
    {
        int lightPosLoc = Raylib.GetShaderLocation(material.Shader, "lightPos");
        if (lightPosLoc != -1)
        {
            Vector3 lPos = GlobalLightPosition;
            Raylib.SetShaderValue(material.Shader, lightPosLoc, &lPos, ShaderUniformDataType.Vec3);
        }

        int viewPosLoc = Raylib.GetShaderLocation(material.Shader, "viewPos");
        if (viewPosLoc != -1)
        {
            Vector3 vPos = cameraPos;
            Raylib.SetShaderValue(material.Shader, viewPosLoc, &vPos, ShaderUniformDataType.Vec3);
        }

        int ambientLoc = Raylib.GetShaderLocation(material.Shader, "Ka");
        if (ambientLoc != -1)
        {
            Vector3 aColor = GlobalAmbientColor;
            Raylib.SetShaderValue(material.Shader, ambientLoc, &aColor, ShaderUniformDataType.Vec3);
        }
    }

    // ========================================================================
    // Utility & Core Render Functions
    // ========================================================================

    private void BindMaterialTextures(RaylibMaterial material, ref Material nativeMat)
    {
        switch (material)
        {
            case RaylibPhongMaterial phong:
                if (phong.DiffuseMap.HasValue)
                    Raylib.SetMaterialTexture(ref nativeMat, MaterialMapIndex.Albedo, phong.DiffuseMap.Value);
                break;

            case RaylibPbrMaterial pbr:
                if (pbr.AlbedoMap.HasValue)
                    Raylib.SetMaterialTexture(ref nativeMat, MaterialMapIndex.Albedo, pbr.AlbedoMap.Value);
                if (pbr.NormalMap.HasValue)
                    Raylib.SetMaterialTexture(ref nativeMat, MaterialMapIndex.Normal, pbr.NormalMap.Value);
                if (pbr.MraMap.HasValue)
                    Raylib.SetMaterialTexture(ref nativeMat, MaterialMapIndex.Roughness, pbr.MraMap.Value);
                if (pbr.EmissiveMap.HasValue)
                    Raylib.SetMaterialTexture(ref nativeMat, MaterialMapIndex.Emission, pbr.EmissiveMap.Value);
                break;

            case RaylibNormalmapMaterial normalMapMat:
                if (normalMapMat.NormalMap.HasValue)
                    Raylib.SetMaterialTexture(ref nativeMat, MaterialMapIndex.Normal, normalMapMat.NormalMap.Value);
                break;

            case RaylibGBufferMaterial gBuffer:
                if (gBuffer.DiffuseTexture.HasValue)
                    Raylib.SetMaterialTexture(ref nativeMat, MaterialMapIndex.Albedo, gBuffer.DiffuseTexture.Value);
                if (gBuffer.SpecularTexture.HasValue)
                    Raylib.SetMaterialTexture(ref nativeMat, MaterialMapIndex.Metalness, gBuffer.SpecularTexture.Value);
                break;
        }
    }

    private Matrix4x4 GetViewProjectionMatrix(Camera3D camera)
    {
        Matrix4x4 view = Matrix4x4.CreateLookAt(camera.Position, camera.Target, camera.Up);
        float aspect = (float)Raylib.GetScreenWidth() / Raylib.GetScreenHeight();
        Matrix4x4 proj = camera.Projection == CameraProjection.Perspective 
            ? Matrix4x4.CreatePerspectiveFieldOfView(camera.FovY * (MathF.PI / 180f), aspect, 0.1f, 1000f)
            : Matrix4x4.CreateOrthographic(camera.FovY * aspect, camera.FovY, 0.1f, 1000f);

        return view * proj;
    }

    public void Dispose()
    {
        // Restore the default shader so Raylib doesn't inadvertently destroy our custom shaders
        _batchMaterial.Shader = _defaultShader;Raylib.UnloadMaterial(_batchMaterial);
        
        if (_renderTargetA.Id != 0) Raylib.UnloadRenderTexture(_renderTargetA);
        if (_renderTargetB.Id != 0) Raylib.UnloadRenderTexture(_renderTargetB);
    }

    // ========================================================================
    // Structs for Culling and Batching
    // ========================================================================

    // Zero-allocation Comparer for Transparent Queue (Back-to-Front)
    private readonly struct TransparentComparer(Vector3 cameraPos) : IComparer<RaylibRenderNode>
    {
        public int Compare(RaylibRenderNode? x, RaylibRenderNode? y)
        {
            if (x == null || y == null) return 0;
            float distX = Vector3.DistanceSquared(cameraPos, x.Transform.Translation);
            float distY = Vector3.DistanceSquared(cameraPos, y.Transform.Translation);
            return distY.CompareTo(distX);
        }
    }

    /// <summary>
    /// Identifies a unique grouping of Mesh and Material traits to allow Hardware Instancing.
    /// </summary>
    private readonly struct InstanceKey(Mesh mesh, RaylibMaterial material) : IEquatable<InstanceKey>
    {
        public readonly Mesh Mesh = mesh;
        public readonly RaylibMaterial Material = material;

        public bool Equals(InstanceKey other)
        {
            return Mesh.VaoId == other.Mesh.VaoId && 
                   ReferenceEquals(Material, other.Material);
        }

        public override int GetHashCode() => HashCode.Combine(Mesh.VaoId, Material);
    }
    
    /// <summary>
    /// Extracts the 6 bounding planes from the Camera's View-Projection matrix for AABB culling.
    /// Optimized for Zero-GC stack allocation with unrolled plane evaluations.
    /// </summary>
    private readonly struct BoundingFrustum(Matrix4x4 vp)
    {
        private readonly Vector4 _plane0 = NormalizePlane(new Vector4(vp.M14 + vp.M11, vp.M24 + vp.M21, vp.M34 + vp.M31, vp.M44 + vp.M41));
        private readonly Vector4 _plane1 = NormalizePlane(new Vector4(vp.M14 - vp.M11, vp.M24 - vp.M21, vp.M34 - vp.M31, vp.M44 - vp.M41));
        private readonly Vector4 _plane2 = NormalizePlane(new Vector4(vp.M14 + vp.M12, vp.M24 + vp.M22, vp.M34 + vp.M32, vp.M44 + vp.M42));
        private readonly Vector4 _plane3 = NormalizePlane(new Vector4(vp.M14 - vp.M12, vp.M24 - vp.M22, vp.M34 - vp.M32, vp.M44 - vp.M42));
        private readonly Vector4 _plane4 = NormalizePlane(new Vector4(vp.M13, vp.M23, vp.M33, vp.M43));
        private readonly Vector4 _plane5 = NormalizePlane(new Vector4(vp.M14 - vp.M13, vp.M24 - vp.M23, vp.M34 - vp.M33, vp.M44 - vp.M43));

        // Extract and normalize the 6 frustum planes directly into fields

        private static Vector4 NormalizePlane(Vector4 plane)
        {
            float length = new Vector3(plane.X, plane.Y, plane.Z).Length();
            return plane / length;
        }

        /// <summary>
        /// Performs an AABB vs Frustum intersection test across all 6 unrolled planes.
        /// </summary>
        public bool Contains(BoundingBox box)
        {
            return IsBoxInPlane(in _plane0, in box) &&
                   IsBoxInPlane(in _plane1, in box) &&
                   IsBoxInPlane(in _plane2, in box) &&
                   IsBoxInPlane(in _plane3, in box) &&
                   IsBoxInPlane(in _plane4, in box) &&
                   IsBoxInPlane(in _plane5, in box);
        }

        private static bool IsBoxInPlane(in Vector4 plane, in BoundingBox box)
        {
            Vector3 p = new Vector3(
                plane.X > 0 ? box.Max.X : box.Min.X,
                plane.Y > 0 ? box.Max.Y : box.Min.Y,
                plane.Z > 0 ? box.Max.Z : box.Min.Z
            );

            return (plane.X * p.X + plane.Y * p.Y + plane.Z * p.Z + plane.W) >= 0;
        }
    }
}