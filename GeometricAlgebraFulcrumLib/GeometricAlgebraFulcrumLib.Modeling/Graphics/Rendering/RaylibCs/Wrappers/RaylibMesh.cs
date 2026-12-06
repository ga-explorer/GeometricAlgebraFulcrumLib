// using System.Numerics;
// using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;
// using Raylib_cs;
//
// namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Wrappers;
//
// /// <summary>
// /// Safe IDisposable wrapper for Raylib_cs.Mesh.
// /// Ensures meshes, materials, and internal VRAM allocations are explicitly released.
// /// </summary>
// public record RaylibMesh : IDisposable
// {
//     #region Static Generation Methods
//
//     public static RaylibMesh Cube(float width, float height, float length) =>
//         new RaylibMesh(RaylibMeshUtils.Cube(width, height, length));
//
//     public static RaylibMesh Sphere(float radius, int rings, int slices) =>
//         new RaylibMesh(RaylibMeshUtils.Sphere(radius, rings, slices));
//
//     public static RaylibMesh Torus(float radius, float size, int radSeg, int sides) =>
//         new RaylibMesh(RaylibMeshUtils.Torus(radius, size, radSeg, sides));
//
//     public static RaylibMesh Cone(float radius, float height, int slices) =>
//         new RaylibMesh(RaylibMeshUtils.Cone(radius, height, slices));
//
//     public static RaylibMesh Cylinder(float radius, float height, int slices) =>
//         new RaylibMesh(RaylibMeshUtils.Cylinder(radius, height, slices));
//
//     public static RaylibMesh HemiSphere(float radius, int rings, int slices) =>
//         new RaylibMesh(RaylibMeshUtils.HemiSphere(radius, rings, slices));
//
//     public static RaylibMesh TrefoilKnot(float radius, float size, int radSeg, int sides) =>
//         new RaylibMesh(RaylibMeshUtils.TrefoilKnot(radius, size, radSeg, sides));
//
//     public static RaylibMesh Rectangle(float width, float length, int resX, int resZ) =>
//         new RaylibMesh(RaylibMeshUtils.Rectangle(width, length, resX, resZ));
//
//     public static RaylibMesh RegularPolygon(int sides, float radius) =>
//         new RaylibMesh(RaylibMeshUtils.RegularPolygon(sides, radius));
//
//     public static RaylibMesh Ground(float width, float length, int subdivisionsX, int subdivisionsZ) =>
//         new RaylibMesh(RaylibMeshUtils.Ground(width, length, subdivisionsX, subdivisionsZ));
//
//     public static RaylibMesh Disc(float radius, int tessellation, float arc = MathF.PI * 2.0f) =>
//         new RaylibMesh(RaylibMeshUtils.Disc(radius, tessellation, arc));
//
//     public static RaylibMesh Polygon(Vector2[] points) => new RaylibMesh(RaylibMeshUtils.Polygon(points));
//
//     public static RaylibMesh Capsule(float radius, float height, int slices, int rings) =>
//         new RaylibMesh(RaylibMeshUtils.Capsule(radius, height, slices, rings));
//
//     public static RaylibMesh TorusKnot(float radius, float tubeRadius, int tubularSegments, int radialSegments, int p, int q) =>
//         new RaylibMesh(RaylibMeshUtils.TorusKnot(radius, tubeRadius, tubularSegments, radialSegments, p, q));
//
//     public static RaylibMesh Lathe(Vector2[] profile, int segments, float arc = MathF.PI * 2.0f) =>
//         new RaylibMesh(RaylibMeshUtils.Lathe(profile, segments, arc));
//
//     public static RaylibMesh Tube(Vector3[] path, float radius, int radialSegments) =>
//         new RaylibMesh(RaylibMeshUtils.Tube(path, radius, radialSegments));
//
//     public static RaylibMesh Extrusion(Vector2[] shape, Vector3[] path) =>
//         new RaylibMesh(RaylibMeshUtils.Extrusion(shape, path));
//
//     public static RaylibMesh Ribbon(Vector3[][] paths) => new RaylibMesh(RaylibMeshUtils.Ribbon(paths));
//
//     public static RaylibMesh Tetrahedron(float radius) => new RaylibMesh(RaylibMeshUtils.Tetrahedron(radius));
//
//     public static RaylibMesh Octahedron(float radius) => new RaylibMesh(RaylibMeshUtils.Octahedron(radius));
//
//     public static RaylibMesh Icosahedron(float radius) => new RaylibMesh(RaylibMeshUtils.Icosahedron(radius));
//
//     public static RaylibMesh HeightMap(Image heightmap, Vector3 size) =>
//         new RaylibMesh(RaylibMeshUtils.HeightMap(heightmap, size));
//
//     public static RaylibMesh CubicMap(Image cubicMap, Vector3 cubeSize) =>
//         new RaylibMesh(RaylibMeshUtils.CubicMap(cubicMap, cubeSize));
//
//     #endregion
//     
//     
//     /// <summary>
//     /// Allows the wrapper to be passed directly to Raylib API methods expecting a Mesh.
//     /// </summary>
//     public static implicit operator Mesh(RaylibMesh wrapper) => wrapper.MeshStruct;
//         
//         
//     #region Properties (Safe Data Access)
//
//     public bool IsDisposed { get; private set; }
//
//     public Mesh MeshStruct { get; private set; }
//
//     /// <summary>
//     /// Number of vertices stored in arrays.
//     /// </summary>
//     public int VertexCount => MeshStruct.VertexCount;
//
//     /// <summary>
//     /// Number of triangles stored (indexed or not).
//     /// </summary>
//     public int TriangleCount => MeshStruct.TriangleCount;
//
//     /// <summary>
//     /// OpenGL Vertex Array Object id.
//     /// </summary>
//     public uint VaoId => MeshStruct.VaoId;
//
//     public Span<float> Vertices => MeshStruct.VerticesAs<float>();
//     
//     public Span<float> TexCoords => MeshStruct.TexCoordsAs<float>();
//     
//     public Span<float> TexCoords2 => MeshStruct.TexCoords2As<float>();
//     
//     public Span<float> Normals => MeshStruct.NormalsAs<float>();
//     
//     public Span<float> Tangents => MeshStruct.TangentsAs<float>();
//     
//     public Span<byte> Colors => MeshStruct.ColorsAs<byte>();
//     
//     public Span<ushort> Indices => MeshStruct.IndicesAs<ushort>();
//     
//     #endregion
//     
//     /// <summary>
//     /// Safe IDisposable wrapper for Raylib_cs.Mesh.
//     /// Ensures meshes, materials, and internal VRAM allocations are explicitly released.
//     /// </summary>
//     public RaylibMesh(Mesh mesh)
//     {
//         MeshStruct = mesh;
//     }
//
//
//     #region Allocation Methods
//
//     public RaylibMesh AllocateVertices()
//     {
//         var mesh = MeshStruct;
//         mesh.AllocVertices();
//         MeshStruct = mesh;
//         return this;
//     }
//
//     public RaylibMesh AllocateTexCoords()
//     {
//         var mesh = MeshStruct;
//         mesh.AllocTexCoords();
//         MeshStruct = mesh;
//         return this;
//     }
//
//     public RaylibMesh AllocateTexCoords2()
//     {
//         var mesh = MeshStruct;
//         mesh.AllocTexCoords2();
//         MeshStruct = mesh;
//         return this;
//     }
//
//     public RaylibMesh AllocateNormals()
//     {
//         var mesh = MeshStruct;
//         mesh.AllocNormals();
//         MeshStruct = mesh;
//         return this;
//     }
//
//     public RaylibMesh AllocateTangents()
//     {
//         var mesh = MeshStruct;
//         mesh.AllocTangents();
//         MeshStruct = mesh;
//         return this;
//     }
//
//     public RaylibMesh AllocateColors()
//     {
//         var mesh = MeshStruct;
//         mesh.AllocColors();
//         MeshStruct = mesh;
//         return this;
//     }
//
//     public RaylibMesh AllocateIndices()
//     {
//         var mesh = MeshStruct;
//         mesh.AllocIndices();
//         MeshStruct = mesh;
//         return this;
//     }
//
//     #endregion
//
//     #region Management & Operations
//
//     /// <summary>
//     /// Upload vertex data into GPU and create/update VAO/VBO ids.
//     /// </summary>
//     public RaylibMesh Upload(bool dynamic)
//     {
//         var mesh = MeshStruct;
//         mesh.Upload(dynamic);
//         MeshStruct = mesh;
//         return this;
//     }
//
//     /// <summary>
//     /// Update mesh vertex data in GPU for a specific buffer index.
//     /// </summary>
//     public RaylibMesh UpdateBuffer(int index, byte[] data, int dataSize, int offset)
//     {
//         var mesh = MeshStruct;
//         mesh.UpdateBuffer(index, data, dataSize, offset);
//         MeshStruct = mesh;
//         return this;
//     }
//
//     /// <summary>
//     /// Update mesh vertex data in GPU for a specific buffer index using a Span.
//     /// </summary>
//     public RaylibMesh UpdateBuffer(int index, Span<byte> data, int dataSize, int offset)
//     {
//         var mesh = MeshStruct;
//         mesh.UpdateBuffer(index, data, dataSize, offset);
//         MeshStruct = mesh;
//         return this;
//     }
//
//     /// <summary>
//     /// Update mesh vertex data in GPU for a specific buffer index using a generic array.
//     /// </summary>
//     public RaylibMesh UpdateBuffer<T>(int index, T[] data, int offset) where T : unmanaged
//     {
//         var mesh = MeshStruct;
//         mesh.UpdateBuffer(index, data, offset);
//         MeshStruct = mesh;
//         return this;
//     }
//
//     /// <summary>
//     /// Load a model from this generated mesh (using default material).
//     /// </summary>
//     public Model LoadModel()
//     {
//         var mesh = MeshStruct;
//         return mesh.LoadModel();
//     }
//
//     /// <summary>
//     /// Draw a 3D mesh with a material and transform matrix.
//     /// </summary>
//     public RaylibMesh Draw(Material material, Matrix4x4 transform)
//     {
//         var mesh = MeshStruct;
//         mesh.Draw(material, transform);
//         return this;
//     }
//
//     /// <summary>
//     /// Draw multiple mesh instances with a material and different transforms.
//     /// </summary>
//     public RaylibMesh DrawInstance(Material material, Matrix4x4[] transforms)
//     {
//         var mesh = MeshStruct;
//         mesh.DrawInstance(material, transforms);
//         return this;
//     }
//
//     /// <summary>
//     /// Export mesh data to a file. Returns true on success.
//     /// </summary>
//     public bool ExportToFile(string fileName)
//     {
//         var mesh = MeshStruct;
//         return mesh.ExportToFile(fileName);
//     }
//
//     /// <summary>
//     /// Export mesh as a code file (.h) defining multiple arrays of vertex attributes.
//     /// </summary>
//     public bool ExportToCodeFile(string fileName)
//     {
//         var mesh = MeshStruct;
//         return mesh.ExportToCodeFile(fileName);
//     }
//
//     /// <summary>
//     /// Compute the mesh's bounding box limits.
//     /// </summary>
//     public BoundingBox GetBoundingBox()
//     {
//         var mesh = MeshStruct;
//         return mesh.GetBoundingBox();
//     }
//
//     /// <summary>
//     /// Compute tangents for the mesh (requires vertex positions, normals, and UVs).
//     /// </summary>
//     public RaylibMesh GenTangents()
//     {
//         var mesh = MeshStruct;
//         mesh.GenTangents();
//         MeshStruct = mesh;
//         return this;
//     }
//
//     #endregion
//
//     public void Dispose()
//     {
//         if (IsDisposed) return;
//             
//         Raylib.UnloadMesh(MeshStruct);
//         IsDisposed = true;
//             
//         GC.SuppressFinalize(this);
//     }
// }