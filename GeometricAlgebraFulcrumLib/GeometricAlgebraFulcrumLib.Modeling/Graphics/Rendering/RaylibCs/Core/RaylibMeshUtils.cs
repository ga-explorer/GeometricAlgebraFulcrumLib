using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;

public static unsafe class RaylibMeshUtils
{
    // ========================================================================
    // Mesh Management
    // ========================================================================

    /// <summary>
    /// Upload vertex data into GPU and create/update VAO/VBO ids.
    /// </summary>
    /// <param name="mesh">Mesh to upload (passed by reference).</param>
    /// <param name="dynamic">True if mesh data is dynamic (frequent updates).</param>
    public static void Upload(this ref Mesh mesh, bool dynamic)
    {
        fixed (Mesh* ptr = &mesh)
        {
            Raylib.UploadMesh(ptr, dynamic);
        }
    }

    /// <summary>
    /// Update mesh vertex data in GPU for a specific buffer index.
    /// </summary>
    /// <param name="mesh">The mesh to update.</param>
    /// <param name="index">Buffer index (e.g., 0 for vertices, 1 for normals, etc.).</param>
    /// <param name="data">Byte array containing the new data.</param>
    /// <param name="dataSize">Size of the data in bytes.</param>
    /// <param name="offset">Offset in bytes from the start of the buffer.</param>
    public static ref Mesh UpdateBuffer(this ref Mesh mesh, int index, byte[] data, int dataSize, int offset)
    {
        if (data.Length == 0) return ref mesh;
        
        fixed (byte* ptr = data)
        {
            Raylib.UpdateMeshBuffer(mesh, index, ptr, dataSize, offset);
        }

        return ref mesh;
    }

    /// <summary>
    /// Update mesh vertex data in GPU for a specific buffer index.
    /// </summary>
    /// <param name="mesh">The mesh to update.</param>
    /// <param name="index">Buffer index.</param>
    /// <param name="data">Span of bytes containing the new data.</param>
    /// <param name="dataSize">Size of the data in bytes.</param>
    /// <param name="offset">Offset in bytes from the start of the buffer.</param>
    public static ref Mesh UpdateBuffer(this ref Mesh mesh, int index, Span<byte> data, int dataSize, int offset)
    {
        if (data.IsEmpty) return ref mesh;
        
        fixed (byte* ptr = data)
        {
            Raylib.UpdateMeshBuffer(mesh, index, ptr, dataSize, offset);
        }
        
        return ref mesh;
    }

    /// <summary>
    /// Update mesh vertex data in GPU for a specific buffer index using a generic array.
    /// The size is automatically calculated as the total bytes of the array.
    /// </summary>
    /// <typeparam name="T">Type of the data (must be unmanaged).</typeparam>
    /// <param name="mesh">The mesh to update.</param>
    /// <param name="index">Buffer index.</param>
    /// <param name="data">Array of data to upload.</param>
    /// <param name="offset">Offset in bytes from the start of the buffer.</param>
    public static ref Mesh UpdateBuffer<T>(this ref Mesh mesh, int index, T[] data, int offset) where T : unmanaged
    {
        if (data.Length == 0) return ref mesh;
        
        int dataSize = data.Length * sizeof(T);
        fixed (T* ptr = data)
        {
            Raylib.UpdateMeshBuffer(mesh, index, ptr, dataSize, offset);
        }

        return ref mesh;
    }

    /// <summary>
    /// Unload mesh from memory (RAM and/or VRAM).
    /// </summary>
    public static void Unload(this ref Mesh mesh)
    {
        Raylib.UnloadMesh(mesh);
    }

    /// <summary>
    /// Load a model from a generated mesh (using default material).
    /// </summary>
    public static Model LoadModel(this ref Mesh mesh)
    {
        return Raylib.LoadModelFromMesh(mesh);
    }

    // ========================================================================
    // Mesh Drawing
    // ========================================================================

    /// <summary>
    /// Draw a 3D mesh with a material and transform matrix.
    /// </summary>
    public static ref Mesh Draw(this ref Mesh mesh, Material material, Matrix4x4 transform)
    {
        Raylib.DrawMesh(mesh, material, transform);
        return ref mesh;
    }

    /// <summary>
    /// Draw multiple mesh instances with a material and different transforms.
    /// </summary>
    /// <param name="mesh">The mesh to instance.</param>
    /// <param name="material">Material to use.</param>
    /// <param name="transforms">Array of transform matrices, one per instance.</param>
    public static ref Mesh DrawInstance(this ref Mesh mesh, Material material, Matrix4x4[] transforms)
    {
        if (transforms.Length == 0) return ref mesh;
        
        fixed (Matrix4x4* ptr = transforms)
        {
            Raylib.DrawMeshInstanced(mesh, material, ptr, transforms.Length);
        }

        return ref mesh;
    }

    // ========================================================================
    // Mesh Export
    // ========================================================================

    /// <summary>
    /// Export mesh data to a file. Returns true on success.
    /// </summary>
    public static bool ExportToFile(this ref Mesh mesh, string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
            return false;
        
        byte[] bytes = Encoding.UTF8.GetBytes(fileName + "\0");
        fixed (byte* ptr = bytes)
        {
            return Raylib.ExportMesh(mesh, (sbyte*)ptr);
        }
    }

    /// <summary>
    /// Export mesh as a code file (.h) defining multiple arrays of vertex attributes.
    /// Returns true on success.
    /// </summary>
    public static bool ExportToCodeFile(this ref Mesh mesh, string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
            return false;
        
        byte[] bytes = Encoding.UTF8.GetBytes(fileName + "\0");
        fixed (byte* ptr = bytes)
        {
            return Raylib.ExportMeshAsCode(mesh, (sbyte*)ptr);
        }
    }
 
    // ========================================================================
    // Mesh Queries and Generation
    // ========================================================================

    /// <summary>
    /// Compute the mesh's bounding box limits.
    /// </summary>
    public static BoundingBox GetBoundingBox(this ref Mesh mesh)
    {
        return Raylib.GetMeshBoundingBox(mesh);
    }

    /// <summary>
    /// Compute tangents for the mesh (requires vertex positions, normals, and UVs).
    /// </summary>
    public static ref Mesh GenTangents(this ref Mesh mesh)
    {
        fixed (Mesh* ptr = &mesh)
        {
            Raylib.GenMeshTangents(ptr);
        }

        return ref mesh;
    }
        
    /// <summary>
    /// Generates a Cube mesh
    /// </summary>
    /// <param name="width"></param>
    /// <param name="height"></param>
    /// <param name="length"></param>
    /// <returns></returns>
    public static Mesh Cube(float width, float height, float length)
    {
        return Raylib.GenMeshCube(width, height, length);
    }

    /// <summary>
    /// Generates a Sphere mesh
    /// </summary>
    /// <param name="radius"></param>
    /// <param name="rings"></param>
    /// <param name="slices"></param>
    /// <returns></returns>
    public static Mesh Sphere(float radius, int rings, int slices)
    {
        return Raylib.GenMeshSphere(radius, rings, slices);
    }

    /// <summary>
    /// Generates a Torus mesh
    /// </summary>
    /// <param name="radius"></param>
    /// <param name="size"></param>
    /// <param name="radSeg"></param>
    /// <param name="sides"></param>
    /// <returns></returns>
    public static Mesh Torus(float radius, float size, int radSeg, int sides)
    {
        return Raylib.GenMeshTorus(radius, size, radSeg, sides);
    }

    /// <summary>
    /// Generates a Cone mesh
    /// </summary>
    /// <param name="radius"></param>
    /// <param name="height"></param>
    /// <param name="slices"></param>
    /// <returns></returns>
    public static Mesh Cone(float radius, float height, int slices)
    {
        return Raylib.GenMeshCone(radius, height, slices);
    }

    /// <summary>
    /// Generates a Cylinder mesh
    /// </summary>
    /// <param name="radius"></param>
    /// <param name="height"></param>
    /// <param name="slices"></param>
    /// <returns></returns>
    public static Mesh Cylinder(float radius, float height, int slices)
    {
        return Raylib.GenMeshCylinder(radius, height, slices);
    }

    /// <summary>
    /// Generates a Cylinder mesh
    /// </summary>
    /// <param name="radius"></param>
    /// <param name="rings"></param>
    /// <param name="slices"></param>
    /// <returns></returns>
    public static Mesh HemiSphere(float radius, int rings, int slices)
    {
        return Raylib.GenMeshHemiSphere(radius, rings, slices);
    }

    /// <summary>
    /// Generates a Trefoil Knot mesh
    /// </summary>
    /// <param name="radius"></param>
    /// <param name="size"></param>
    /// <param name="radSeg"></param>
    /// <param name="sides"></param>
    /// <returns></returns>
    public static Mesh TrefoilKnot(float radius, float size, int radSeg, int sides)
    {
        return Raylib.GenMeshKnot(radius, size, radSeg, sides);
    }

    /// <summary>
    /// Generates a Rectangle mesh
    /// </summary>
    /// <param name="width"></param>
    /// <param name="length"></param>
    /// <param name="resX"></param>
    /// <param name="resZ"></param>
    /// <returns></returns>
    public static Mesh Rectangle(float width, float length, int resX, int resZ)
    {
        return Raylib.GenMeshPlane(width, length, resX, resZ);
    }

    /// <summary>
    /// Generates a Regular Polygon mesh
    /// </summary>
    /// <param name="sides"></param>
    /// <param name="radius"></param>
    /// <returns></returns>
    public static Mesh RegularPolygon(int sides, float radius)
    {
        return Raylib.GenMeshPoly(sides, radius);
    }

    /// <summary>
    /// Generates a highly subdivided flat ground mesh. 
    /// Useful for terrain mapping, displacement shaders, and physics surfaces.
    /// </summary>
    /// <param name="width">Total width (X axis)</param>
    /// <param name="length">Total length (Z axis)</param>
    /// <param name="subdivisionsX">Number of face segments along the X axis</param>
    /// <param name="subdivisionsZ">Number of face segments along the Z axis</param>
    public static Mesh Ground(float width, float length, int subdivisionsX, int subdivisionsZ)
    {
        if (subdivisionsX < 1) subdivisionsX = 1;
        if (subdivisionsZ < 1) subdivisionsZ = 1;

        int resX = subdivisionsX + 1;
        int resZ = subdivisionsZ + 1;

        int numVertices = resX * resZ;
        int numTriangles = subdivisionsX * subdivisionsZ * 2;

        Mesh mesh = new Mesh
        {
            VertexCount = numVertices,
            TriangleCount = numTriangles,
            Vertices = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            Normals = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            TexCoords = (float*)NativeMemory.Alloc((nuint)(numVertices * 2 * sizeof(float))),
            Indices = (ushort*)NativeMemory.Alloc((nuint)(numTriangles * 3 * sizeof(ushort)))
        };

        float halfWidth = width / 2.0f;
        float halfLength = length / 2.0f;

        int vIndex = 0;
        for (int z = 0; z < resZ; z++)
        {
            float zPos = ((float)z / subdivisionsZ) * length - halfLength;
            float v = (float)z / subdivisionsZ;

            for (int x = 0; x < resX; x++)
            {
                float xPos = ((float)x / subdivisionsX) * width - halfWidth;
                float u = (float)x / subdivisionsX;

                mesh.Vertices[vIndex * 3 + 0] = xPos;
                mesh.Vertices[vIndex * 3 + 1] = 0.0f;
                mesh.Vertices[vIndex * 3 + 2] = zPos;

                mesh.Normals[vIndex * 3 + 0] = 0.0f;
                mesh.Normals[vIndex * 3 + 1] = 1.0f;
                mesh.Normals[vIndex * 3 + 2] = 0.0f;

                mesh.TexCoords[vIndex * 2 + 0] = u;
                mesh.TexCoords[vIndex * 2 + 1] = v;

                vIndex++;
            }
        }

        int iIndex = 0;
        for (int z = 0; z < subdivisionsZ; z++)
        {
            for (int x = 0; x < subdivisionsX; x++)
            {
                int first = (z * resX) + x;
                int second = first + resX;

                // Standard CCW winding so the normal faces directly UP (+Y)
                mesh.Indices[iIndex++] = (ushort)first;
                mesh.Indices[iIndex++] = (ushort)second;
                mesh.Indices[iIndex++] = (ushort)(first + 1);

                mesh.Indices[iIndex++] = (ushort)(first + 1);
                mesh.Indices[iIndex++] = (ushort)second;
                mesh.Indices[iIndex++] = (ushort)(second + 1);
            }
        }

        Raylib.UploadMesh(ref mesh, false);
        return mesh;
    }

    /// <summary>
    /// Generates a flat circular disc or sector mapped to the XZ plane.
    /// </summary>
    /// <param name="radius">The radius of the disc.</param>
    /// <param name="tessellation">Number of edge segments.</param>
    /// <param name="arc">The sweep angle in radians (Default is 2 * PI for a full circle).</param>
    public static Mesh Disc(float radius, int tessellation, float arc = MathF.PI * 2.0f)
    {
        if (tessellation < 3) tessellation = 3;
        bool isFullCircle = MathF.Abs(arc - (MathF.PI * 2.0f)) < 0.001f;

        int numVertices = tessellation + 1 + (isFullCircle ? 0 : 1);
        int numTriangles = tessellation;

        Mesh mesh = new Mesh
        {
            VertexCount = numVertices,
            TriangleCount = numTriangles,
            Vertices = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            Normals = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            TexCoords = (float*)NativeMemory.Alloc((nuint)(numVertices * 2 * sizeof(float))),
            Indices = (ushort*)NativeMemory.Alloc((nuint)(numTriangles * 3 * sizeof(ushort)))
        };

        // Center vertex
        mesh.Vertices[0] = 0; mesh.Vertices[1] = 0; mesh.Vertices[2] = 0;
        mesh.Normals[0] = 0; mesh.Normals[1] = 1; mesh.Normals[2] = 0;
        mesh.TexCoords[0] = 0.5f; mesh.TexCoords[1] = 0.5f;

        int perimeterVertices = isFullCircle ? tessellation : tessellation + 1;

        for (int i = 0; i < perimeterVertices; i++)
        {
            float angle = ((float)i / tessellation) * arc;
            float cos = MathF.Cos(angle);
            float sin = MathF.Sin(angle);

            int vIdx = i + 1;
            mesh.Vertices[vIdx * 3 + 0] = radius * cos;
            mesh.Vertices[vIdx * 3 + 1] = 0;
            mesh.Vertices[vIdx * 3 + 2] = radius * sin;

            mesh.Normals[vIdx * 3 + 0] = 0;
            mesh.Normals[vIdx * 3 + 1] = 1;
            mesh.Normals[vIdx * 3 + 2] = 0;

            mesh.TexCoords[vIdx * 2 + 0] = cos * 0.5f + 0.5f;
            mesh.TexCoords[vIdx * 2 + 1] = sin * 0.5f + 0.5f;
        }

        for (int i = 0; i < tessellation; i++)
        {
            mesh.Indices[i * 3 + 0] = 0;
            
            // Standard CCW face winding for Y-Up orientations
            mesh.Indices[i * 3 + 1] = (ushort)(isFullCircle && i == tessellation - 1 ? 1 : i + 2);
            mesh.Indices[i * 3 + 2] = (ushort)(i + 1);
        }

        Raylib.UploadMesh(ref mesh, false);
        return mesh;
    }

    /// <summary>
    /// Generates a flat 2D polygon in 3D space from a continuous ordered array of 2D points. 
    /// Assumes the polygon is convex and points are wound counter-clockwise.
    /// </summary>
    /// <param name="points">Array of 2D coordinates forming the polygon perimeter.</param>
    public static Mesh Polygon(Vector2[] points)
    {
        if (points == null || points.Length < 3)
            throw new ArgumentException("A polygon requires at least 3 points.");

        int numVertices = points.Length + 1; 
        int numTriangles = points.Length;

        Mesh mesh = new Mesh
        {
            VertexCount = numVertices,
            TriangleCount = numTriangles,
            Vertices = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            Normals = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            TexCoords = (float*)NativeMemory.Alloc((nuint)(numVertices * 2 * sizeof(float))),
            Indices = (ushort*)NativeMemory.Alloc((nuint)(numTriangles * 3 * sizeof(ushort)))
        };

        // Calculate centroid to act as the central hub for the triangle fan
        Vector2 centroid = Vector2.Zero;
        float minX = points[0].X, maxX = points[0].X;
        float minY = points[0].Y, maxY = points[0].Y;

        for (int i = 0; i < points.Length; i++)
        {
            centroid += points[i];
            if (points[i].X < minX) minX = points[i].X;
            if (points[i].X > maxX) maxX = points[i].X;
            if (points[i].Y < minY) minY = points[i].Y;
            if (points[i].Y > maxY) maxY = points[i].Y;
        }
        
        centroid /= points.Length;
        float width = maxX - minX;
        float height = maxY - minY;

        // Set centroid vertex
        mesh.Vertices[0] = centroid.X; mesh.Vertices[1] = 0; mesh.Vertices[2] = centroid.Y;
        mesh.Normals[0] = 0; mesh.Normals[1] = 1; mesh.Normals[2] = 0;
        mesh.TexCoords[0] = (centroid.X - minX) / width; 
        mesh.TexCoords[1] = (centroid.Y - minY) / height; 

        // Apply outer perimeter
        for (int i = 0; i < points.Length; i++)
        {
            int vIdx = i + 1;
            mesh.Vertices[vIdx * 3 + 0] = points[i].X;
            mesh.Vertices[vIdx * 3 + 1] = 0;
            mesh.Vertices[vIdx * 3 + 2] = points[i].Y;

            mesh.Normals[vIdx * 3 + 0] = 0;
            mesh.Normals[vIdx * 3 + 1] = 1;
            mesh.Normals[vIdx * 3 + 2] = 0;

            mesh.TexCoords[vIdx * 2 + 0] = (points[i].X - minX) / width;
            mesh.TexCoords[vIdx * 2 + 1] = (points[i].Y - minY) / height;
        }

        // Apply CCW fan indices
        for (int i = 0; i < points.Length; i++)
        {
            mesh.Indices[i * 3 + 0] = 0;
            mesh.Indices[i * 3 + 1] = (ushort)(i == points.Length - 1 ? 1 : i + 2);
            mesh.Indices[i * 3 + 2] = (ushort)(i + 1);
        }

        Raylib.UploadMesh(ref mesh, false);
        return mesh;
    }
    
    /// <summary>
    /// Generates a Capsule mesh (a cylinder capped by two hemispheres).
    /// </summary>
    /// <param name="radius">Radius of the capsule.</param>
    /// <param name="height">Total height of the capsule (tip to tip).</param>
    /// <param name="slices">Radial subdivisions (longitude).</param>
    /// <param name="rings">Vertical subdivisions (latitude) for the hemispheres. Should be an even number.</param>
    public static Mesh Capsule(float radius, float height, int slices, int rings)
    {
        if (rings % 2 != 0) rings++; // Ensure rings is even to create a clean equator

        // +1 ring to duplicate the equator and separate the hemispheres by 'cylinderHeight'
        int numRings = rings + 1;
        int numVertices = (numRings + 1) * (slices + 1);
        int numTriangles = numRings * slices * 2;

        Mesh mesh = new Mesh
        {
            VertexCount = numVertices,
            TriangleCount = numTriangles,
            // Allocate unmanaged memory safely (NativeMemory matches standard C malloc/free used by raylib)
            Vertices = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            Normals = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            TexCoords = (float*)NativeMemory.Alloc((nuint)(numVertices * 2 * sizeof(float))),
            Indices = (ushort*)NativeMemory.Alloc((nuint)(numTriangles * 3 * sizeof(ushort)))
        };

        float cylinderHeight = MathF.Max(0, height - (2.0f * radius));

        int vIndex = 0;
        for (int i = 0; i <= numRings; i++)
        {
            // Determine if we are plotting the top or bottom hemisphere
            int sphereRing = (i <= rings / 2) ? i : i - 1;
            float theta = sphereRing * MathF.PI / rings;
            
            float sinTheta = MathF.Sin(theta);
            float cosTheta = MathF.Cos(theta);
            
            // Shift vertices up or down to create the cylindrical body
            float yOffset = (i <= rings / 2) ? (cylinderHeight / 2.0f) : (-cylinderHeight / 2.0f);

            for (int j = 0; j <= slices; j++)
            {
                float phi = ((float)j / slices) * 2.0f * MathF.PI;
                float sinPhi = MathF.Sin(phi);
                float cosPhi = MathF.Cos(phi);

                float nx = cosPhi * sinTheta;
                float ny = cosTheta;
                float nz = sinPhi * sinTheta;

                float vy = radius * ny + yOffset;

                mesh.Vertices[vIndex * 3 + 0] = radius * nx;
                mesh.Vertices[vIndex * 3 + 1] = vy;
                mesh.Vertices[vIndex * 3 + 2] = radius * nz;

                mesh.Normals[vIndex * 3 + 0] = nx;
                mesh.Normals[vIndex * 3 + 1] = ny;
                mesh.Normals[vIndex * 3 + 2] = nz;

                mesh.TexCoords[vIndex * 2 + 0] = (float)j / slices;
                mesh.TexCoords[vIndex * 2 + 1] = 1.0f - ((vy + height / 2.0f) / height);

                vIndex++;
            }
        }

        int iIndex = 0;
        for (int i = 0; i < numRings; i++)
        {
            for (int j = 0; j < slices; j++)
            {
                int first = (i * (slices + 1)) + j;
                int second = first + slices + 1;

                // Standard CCW winding for outward-facing normals
                mesh.Indices[iIndex++] = (ushort)first;
                mesh.Indices[iIndex++] = (ushort)(first + 1);
                mesh.Indices[iIndex++] = (ushort)second;

                mesh.Indices[iIndex++] = (ushort)(first + 1);
                mesh.Indices[iIndex++] = (ushort)(second + 1);
                mesh.Indices[iIndex++] = (ushort)second;
            }
        }

        // Upload CPU arrays to GPU VAO/VBOs
        Raylib.UploadMesh(ref mesh, false);
        return mesh;
    }

    /// <summary>
    /// Generates a Torus Knot parametric mesh.
    /// </summary>
    public static Mesh TorusKnot(float radius, float tubeRadius, int tubularSegments, int radialSegments, int p, int q)
    {
        int numVertices = (tubularSegments + 1) * (radialSegments + 1);
        int numTriangles = tubularSegments * radialSegments * 2;

        Mesh mesh = new Mesh
        {
            VertexCount = numVertices,
            TriangleCount = numTriangles,
            Vertices = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            Normals = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            TexCoords = (float*)NativeMemory.Alloc((nuint)(numVertices * 2 * sizeof(float))),
            Indices = (ushort*)NativeMemory.Alloc((nuint)(numTriangles * 3 * sizeof(ushort)))
        };

        int vIndex = 0;
        for (int i = 0; i <= tubularSegments; i++)
        {
            float u = (float)i / tubularSegments * p * 2.0f * MathF.PI;

            // Sample points along the parametric curve to construct a Frenet-Serret frame
            Vector3 p0 = GetKnotPoint(u - 0.01f, p, q, radius);
            Vector3 p1 = GetKnotPoint(u, p, q, radius);
            Vector3 p2 = GetKnotPoint(u + 0.01f, p, q, radius);

            Vector3 tangent = Vector3.Normalize(p2 - p0);
            Vector3 normal = Vector3.Normalize(p0 - 2.0f * p1 + p2); // 2nd derivative points to center of curvature

            // Fallback for inflection points
            if (normal.LengthSquared() < 0.0001f)
            {
                normal = Vector3.Normalize(Vector3.Cross(tangent, Vector3.UnitY));
                if (normal.LengthSquared() < 0.0001f)
                    normal = Vector3.Normalize(Vector3.Cross(tangent, Vector3.UnitX));
            }

            Vector3 binormal = Vector3.Normalize(Vector3.Cross(tangent, normal));
            normal = Vector3.Normalize(Vector3.Cross(binormal, tangent)); // Recalculate to enforce orthogonality

            for (int j = 0; j <= radialSegments; j++)
            {
                float vAngle = ((float)j / radialSegments) * 2.0f * MathF.PI;
                float cosV = MathF.Cos(vAngle);
                float sinV = MathF.Sin(vAngle);

                Vector3 ringDir = normal * cosV + binormal * sinV;
                Vector3 vertexPos = p1 + ringDir * tubeRadius;
                Vector3 vertexNormal = Vector3.Normalize(ringDir);

                mesh.Vertices[vIndex * 3 + 0] = vertexPos.X;
                mesh.Vertices[vIndex * 3 + 1] = vertexPos.Y;
                mesh.Vertices[vIndex * 3 + 2] = vertexPos.Z;

                mesh.Normals[vIndex * 3 + 0] = vertexNormal.X;
                mesh.Normals[vIndex * 3 + 1] = vertexNormal.Y;
                mesh.Normals[vIndex * 3 + 2] = vertexNormal.Z;

                mesh.TexCoords[vIndex * 2 + 0] = (float)i / tubularSegments;
                mesh.TexCoords[vIndex * 2 + 1] = (float)j / radialSegments;

                vIndex++;
            }
        }

        int iIndex = 0;
        for (int i = 0; i < tubularSegments; i++)
        {
            for (int j = 0; j < radialSegments; j++)
            {
                int first = (i * (radialSegments + 1)) + j;
                int second = first + radialSegments + 1;

                mesh.Indices[iIndex++] = (ushort)first;
                mesh.Indices[iIndex++] = (ushort)(first + 1);
                mesh.Indices[iIndex++] = (ushort)second;

                mesh.Indices[iIndex++] = (ushort)(first + 1);
                mesh.Indices[iIndex++] = (ushort)(second + 1);
                mesh.Indices[iIndex++] = (ushort)second;
            }
        }

        Raylib.UploadMesh(ref mesh, false);
        return mesh;
        
        // Helper math for the Torus Knot path
        static Vector3 GetKnotPoint(float u, int p, int q, float radius)
        {
            float quOverP = q * u / p;
            float cs = MathF.Cos(u);
            float sn = MathF.Sin(u);
            float csq = MathF.Cos(quOverP);
            float snq = MathF.Sin(quOverP);

            float r = radius * (2.0f + csq) * 0.5f;
            return new Vector3(r * cs, r * sn, radius * snq * 0.5f);
        }
    }

    /// <summary>
    /// Generates a mesh by revolving a 2D profile around the Y-axis.
    /// </summary>
    /// <param name="profile">Array of 2D points (X represents the radius, Y represents the height).</param>
    /// <param name="segments">Number of radial subdivisions.</param>
    /// <param name="arc">The sweep angle in radians (Default is 2 * PI for a full revolution).</param>
    public static Mesh Lathe(Vector2[] profile, int segments, float arc = MathF.PI * 2.0f)
    {
        if (profile == null || profile.Length < 2)
            throw new ArgumentException("Profile must have at least 2 points.");
        if (segments < 3) segments = 3;

        int profileLen = profile.Length;
        int numVertices = profileLen * (segments + 1);
        int numTriangles = (profileLen - 1) * segments * 2;

        Mesh mesh = new Mesh
        {
            VertexCount = numVertices,
            TriangleCount = numTriangles,
            Vertices = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            Normals = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            TexCoords = (float*)NativeMemory.Alloc((nuint)(numVertices * 2 * sizeof(float))),
            Indices = (ushort*)NativeMemory.Alloc((nuint)(numTriangles * 3 * sizeof(ushort)))
        };

        // Precompute normals for the 2D profile curve
        Vector2[] profileNormals = new Vector2[profileLen];
        for (int i = 0; i < profileLen; i++)
        {
            Vector2 tangent;
            if (i == 0) tangent = profile[1] - profile[0];
            else if (i == profileLen - 1) tangent = profile[i] - profile[i - 1];
            else tangent = profile[i + 1] - profile[i - 1];

            tangent = Vector2.Normalize(tangent);
            // Rotate 90 degrees to get the outward 2D normal
            profileNormals[i] = new Vector2(tangent.Y, -tangent.X);
        }

        int vIndex = 0;
        for (int s = 0; s <= segments; s++)
        {
            float angle = ((float)s / segments) * arc;
            float cosAngle = MathF.Cos(angle);
            float sinAngle = MathF.Sin(angle);

            for (int p = 0; p < profileLen; p++)
            {
                float x = profile[p].X * cosAngle;
                float y = profile[p].Y;
                float z = profile[p].X * -sinAngle;

                float nx = profileNormals[p].X * cosAngle;
                float ny = profileNormals[p].Y;
                float nz = profileNormals[p].X * -sinAngle;

                mesh.Vertices[vIndex * 3 + 0] = x;
                mesh.Vertices[vIndex * 3 + 1] = y;
                mesh.Vertices[vIndex * 3 + 2] = z;

                mesh.Normals[vIndex * 3 + 0] = nx;
                mesh.Normals[vIndex * 3 + 1] = ny;
                mesh.Normals[vIndex * 3 + 2] = nz;

                mesh.TexCoords[vIndex * 2 + 0] = (float)s / segments;
                mesh.TexCoords[vIndex * 2 + 1] = (float)p / (profileLen - 1);

                vIndex++;
            }
        }

        int iIndex = 0;
        for (int s = 0; s < segments; s++)
        {
            for (int p = 0; p < profileLen - 1; p++)
            {
                int first = (s * profileLen) + p;
                int second = first + profileLen;

                mesh.Indices[iIndex++] = (ushort)first;
                mesh.Indices[iIndex++] = (ushort)(first + 1);
                mesh.Indices[iIndex++] = (ushort)second;

                mesh.Indices[iIndex++] = (ushort)(first + 1);
                mesh.Indices[iIndex++] = (ushort)(second + 1);
                mesh.Indices[iIndex++] = (ushort)second;
            }
        }

        Raylib.UploadMesh(ref mesh, false);
        return mesh;
    }

    /// <summary>
    /// Generates a continuous 3D tube swept along a designated 3D path.
    /// </summary>
    /// <param name="path">Array of 3D points representing the core path.</param>
    /// <param name="radius">Radius of the circular cross-section.</param>
    /// <param name="radialSegments">Number of subdivisions for the circular cross-section.</param>
    public static Mesh Tube(Vector3[] path, float radius, int radialSegments)
    {
        if (path == null || path.Length < 2)
            throw new ArgumentException("Path must have at least 2 points.");
        if (radialSegments < 3) radialSegments = 3;

        int pathLen = path.Length;
        int numVertices = pathLen * (radialSegments + 1);
        int numTriangles = (pathLen - 1) * radialSegments * 2;

        Mesh mesh = new Mesh
        {
            VertexCount = numVertices,
            TriangleCount = numTriangles,
            Vertices = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            Normals = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            TexCoords = (float*)NativeMemory.Alloc((nuint)(numVertices * 2 * sizeof(float))),
            Indices = (ushort*)NativeMemory.Alloc((nuint)(numTriangles * 3 * sizeof(ushort)))
        };

        // Compute Parallel Transport Frame (Bishop Frame)
        Vector3[] tangents = new Vector3[pathLen];
        Vector3[] normals = new Vector3[pathLen];
        Vector3[] binormals = new Vector3[pathLen];

        for (int i = 0; i < pathLen; i++)
        {
            if (i == 0) tangents[i] = Vector3.Normalize(path[1] - path[0]);
            else if (i == pathLen - 1) tangents[i] = Vector3.Normalize(path[i] - path[i - 1]);
            else tangents[i] = Vector3.Normalize(path[i + 1] - path[i - 1]);
        }

        Vector3 n0 = Vector3.Cross(tangents[0], Vector3.UnitY);
        if (n0.LengthSquared() < 0.001f) n0 = Vector3.Cross(tangents[0], Vector3.UnitX);
        normals[0] = Vector3.Normalize(n0);
        binormals[0] = Vector3.Normalize(Vector3.Cross(tangents[0], normals[0]));

        for (int i = 1; i < pathLen; i++)
        {
            Vector3 axis = Vector3.Cross(tangents[i - 1], tangents[i]);
            float dot = Vector3.Dot(tangents[i - 1], tangents[i]);
            Vector3 nCurr = normals[i - 1];

            if (axis.LengthSquared() > 0.0001f)
            {
                float angle = MathF.Acos(Math.Clamp(dot, -1f, 1f));
                Quaternion rot = Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), angle);
                nCurr = Vector3.Transform(nCurr, rot);
            }
            
            normals[i] = Vector3.Normalize(nCurr);
            binormals[i] = Vector3.Normalize(Vector3.Cross(tangents[i], normals[i]));
        }

        int vIndex = 0;
        for (int i = 0; i < pathLen; i++)
        {
            for (int j = 0; j <= radialSegments; j++)
            {
                float angle = ((float)j / radialSegments) * 2.0f * MathF.PI;
                float cosAngle = MathF.Cos(angle);
                float sinAngle = MathF.Sin(angle);

                Vector3 ringDir = normals[i] * cosAngle + binormals[i] * sinAngle;
                Vector3 vertexPos = path[i] + ringDir * radius;

                mesh.Vertices[vIndex * 3 + 0] = vertexPos.X;
                mesh.Vertices[vIndex * 3 + 1] = vertexPos.Y;
                mesh.Vertices[vIndex * 3 + 2] = vertexPos.Z;

                mesh.Normals[vIndex * 3 + 0] = ringDir.X;
                mesh.Normals[vIndex * 3 + 1] = ringDir.Y;
                mesh.Normals[vIndex * 3 + 2] = ringDir.Z;

                mesh.TexCoords[vIndex * 2 + 0] = (float)i / (pathLen - 1);
                mesh.TexCoords[vIndex * 2 + 1] = (float)j / radialSegments;

                vIndex++;
            }
        }

        int iIndex = 0;
        for (int i = 0; i < pathLen - 1; i++)
        {
            for (int j = 0; j < radialSegments; j++)
            {
                int first = (i * (radialSegments + 1)) + j;
                int second = first + radialSegments + 1;

                mesh.Indices[iIndex++] = (ushort)first;
                mesh.Indices[iIndex++] = (ushort)(first + 1);
                mesh.Indices[iIndex++] = (ushort)second;

                mesh.Indices[iIndex++] = (ushort)(first + 1);
                mesh.Indices[iIndex++] = (ushort)(second + 1);
                mesh.Indices[iIndex++] = (ushort)second;
            }
        }

        Raylib.UploadMesh(ref mesh, false);
        return mesh;
    }

    /// <summary>
    /// Extrudes a custom 2D shape along a 3D path. 
    /// </summary>
    /// <param name="shape">The 2D profile shape to extrude.</param>
    /// <param name="path">Array of 3D points representing the core path.</param>
    public static Mesh Extrusion(Vector2[] shape, Vector3[] path)
    {
        if (shape == null || shape.Length < 2) throw new ArgumentException("Shape must have at least 2 points.");
        if (path == null || path.Length < 2) throw new ArgumentException("Path must have at least 2 points.");

        int pathLen = path.Length;
        int shapeLen = shape.Length;
        int numVertices = pathLen * shapeLen;
        int numTriangles = (pathLen - 1) * (shapeLen - 1) * 2;

        Mesh mesh = new Mesh
        {
            VertexCount = numVertices,
            TriangleCount = numTriangles,
            Vertices = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            Normals = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            TexCoords = (float*)NativeMemory.Alloc((nuint)(numVertices * 2 * sizeof(float))),
            Indices = (ushort*)NativeMemory.Alloc((nuint)(numTriangles * 3 * sizeof(ushort)))
        };

        // Compute pre-calculated shape normals in 2D
        Vector2[] shapeNormals = new Vector2[shapeLen];
        for (int i = 0; i < shapeLen; i++)
        {
            Vector2 tangent;
            if (i == 0) tangent = shape[1] - shape[0];
            else if (i == shapeLen - 1) tangent = shape[i] - shape[i - 1];
            else tangent = shape[i + 1] - shape[i - 1];

            tangent = Vector2.Normalize(tangent);
            shapeNormals[i] = new Vector2(tangent.Y, -tangent.X);
        }

        // Compute Parallel Transport Frame
        Vector3[] tangents = new Vector3[pathLen];
        Vector3[] normals = new Vector3[pathLen];
        Vector3[] binormals = new Vector3[pathLen];

        for (int i = 0; i < pathLen; i++)
        {
            if (i == 0) tangents[i] = Vector3.Normalize(path[1] - path[0]);
            else if (i == pathLen - 1) tangents[i] = Vector3.Normalize(path[i] - path[i - 1]);
            else tangents[i] = Vector3.Normalize(path[i + 1] - path[i - 1]);
        }

        Vector3 n0 = Vector3.Cross(tangents[0], Vector3.UnitY);
        if (n0.LengthSquared() < 0.001f) n0 = Vector3.Cross(tangents[0], Vector3.UnitX);
        normals[0] = Vector3.Normalize(n0);
        binormals[0] = Vector3.Normalize(Vector3.Cross(tangents[0], normals[0]));

        for (int i = 1; i < pathLen; i++)
        {
            Vector3 axis = Vector3.Cross(tangents[i - 1], tangents[i]);
            float dot = Vector3.Dot(tangents[i - 1], tangents[i]);
            Vector3 nCurr = normals[i - 1];

            if (axis.LengthSquared() > 0.0001f)
            {
                float angle = MathF.Acos(Math.Clamp(dot, -1f, 1f));
                Quaternion rot = Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), angle);
                nCurr = Vector3.Transform(nCurr, rot);
            }
            
            normals[i] = Vector3.Normalize(nCurr);
            binormals[i] = Vector3.Normalize(Vector3.Cross(tangents[i], normals[i]));
        }

        int vIndex = 0;
        for (int i = 0; i < pathLen; i++)
        {
            for (int j = 0; j < shapeLen; j++)
            {
                Vector3 vertexPos = path[i] + normals[i] * shape[j].X + binormals[i] * shape[j].Y;
                Vector3 vertexNormal = Vector3.Normalize(normals[i] * shapeNormals[j].X + binormals[i] * shapeNormals[j].Y);

                mesh.Vertices[vIndex * 3 + 0] = vertexPos.X;
                mesh.Vertices[vIndex * 3 + 1] = vertexPos.Y;
                mesh.Vertices[vIndex * 3 + 2] = vertexPos.Z;

                mesh.Normals[vIndex * 3 + 0] = vertexNormal.X;
                mesh.Normals[vIndex * 3 + 1] = vertexNormal.Y;
                mesh.Normals[vIndex * 3 + 2] = vertexNormal.Z;

                mesh.TexCoords[vIndex * 2 + 0] = (float)i / (pathLen - 1);
                mesh.TexCoords[vIndex * 2 + 1] = (float)j / (shapeLen - 1);

                vIndex++;
            }
        }

        int iIndex = 0;
        for (int i = 0; i < pathLen - 1; i++)
        {
            for (int j = 0; j < shapeLen - 1; j++)
            {
                int first = (i * shapeLen) + j;
                int second = first + shapeLen;

                mesh.Indices[iIndex++] = (ushort)first;
                mesh.Indices[iIndex++] = (ushort)(first + 1);
                mesh.Indices[iIndex++] = (ushort)second;

                mesh.Indices[iIndex++] = (ushort)(first + 1);
                mesh.Indices[iIndex++] = (ushort)(second + 1);
                mesh.Indices[iIndex++] = (ushort)second;
            }
        }

        Raylib.UploadMesh(ref mesh, false);
        return mesh;
    }

    /// <summary>
    /// Generates a Ribbon surface bridging an array of contiguous 3D paths together.
    /// All nested paths must have the exact same number of points.
    /// </summary>
    /// <param name="paths">A 2D array / jagged array of Vector3 paths to bridge.</param>
    public static Mesh Ribbon(Vector3[][] paths)
    {
        if (paths == null || paths.Length < 2) 
            throw new ArgumentException("Ribbon requires at least 2 paths to bridge.");
        
        int pathLen = paths[0].Length;
        for(int i = 1; i < paths.Length; i++)
        {
            if (paths[i].Length != pathLen)
                throw new ArgumentException("All paths in the Ribbon must have the identical number of points.");
        }

        int pathCount = paths.Length;
        int numVertices = pathCount * pathLen;
        int numTriangles = (pathCount - 1) * (pathLen - 1) * 2;

        Mesh mesh = new Mesh
        {
            VertexCount = numVertices,
            TriangleCount = numTriangles,
            Vertices = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            Normals = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            TexCoords = (float*)NativeMemory.Alloc((nuint)(numVertices * 2 * sizeof(float))),
            Indices = (ushort*)NativeMemory.Alloc((nuint)(numTriangles * 3 * sizeof(ushort)))
        };

        int vIndex = 0;
        for (int i = 0; i < pathCount; i++)
        {
            for (int j = 0; j < pathLen; j++)
            {
                Vector3 current = paths[i][j];
                
                // Calculate simple surface normal using forward/right approximations
                Vector3 forward = j < pathLen - 1 ? paths[i][j + 1] - current : current - paths[i][j - 1];
                Vector3 right = i < pathCount - 1 ? paths[i + 1][j] - current : current - paths[i - 1][j];
                Vector3 normal = Vector3.Normalize(Vector3.Cross(forward, right));

                mesh.Vertices[vIndex * 3 + 0] = current.X;
                mesh.Vertices[vIndex * 3 + 1] = current.Y;
                mesh.Vertices[vIndex * 3 + 2] = current.Z;

                mesh.Normals[vIndex * 3 + 0] = normal.X;
                mesh.Normals[vIndex * 3 + 1] = normal.Y;
                mesh.Normals[vIndex * 3 + 2] = normal.Z;

                mesh.TexCoords[vIndex * 2 + 0] = (float)j / (pathLen - 1);
                mesh.TexCoords[vIndex * 2 + 1] = (float)i / (pathCount - 1);

                vIndex++;
            }
        }

        int iIndex = 0;
        for (int i = 0; i < pathCount - 1; i++)
        {
            for (int j = 0; j < pathLen - 1; j++)
            {
                int first = (i * pathLen) + j;
                int second = first + pathLen;

                mesh.Indices[iIndex++] = (ushort)first;
                mesh.Indices[iIndex++] = (ushort)(first + 1);
                mesh.Indices[iIndex++] = (ushort)second;

                mesh.Indices[iIndex++] = (ushort)(first + 1);
                mesh.Indices[iIndex++] = (ushort)(second + 1);
                mesh.Indices[iIndex++] = (ushort)second;
            }
        }

        Raylib.UploadMesh(ref mesh, false);
        return mesh;
    }

    /// <summary>
    /// Helper method to unroll mathematically defined polyhedra into flat-shaded meshes.
    /// Allocates unique vertices per face to ensure sharp normals.
    /// </summary>
    private static Mesh BuildFlatPolyhedron(float radius, Vector3[] baseVertices, int[] indices)
    {
        int numTriangles = indices.Length / 3;
        int numVertices = indices.Length; // Unrolled for flat shading

        Mesh mesh = new Mesh
        {
            VertexCount = numVertices,
            TriangleCount = numTriangles,
            Vertices = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            Normals = (float*)NativeMemory.Alloc((nuint)(numVertices * 3 * sizeof(float))),
            TexCoords = (float*)NativeMemory.Alloc((nuint)(numVertices * 2 * sizeof(float))),
            Indices = (ushort*)NativeMemory.Alloc((nuint)(numTriangles * 3 * sizeof(ushort)))
        };

        for (int i = 0; i < numTriangles; i++)
        {
            // Normalize to sphere surface, then scale by radius
            Vector3 v0 = Vector3.Normalize(baseVertices[indices[i * 3 + 0]]) * radius;
            Vector3 v1 = Vector3.Normalize(baseVertices[indices[i * 3 + 1]]) * radius;
            Vector3 v2 = Vector3.Normalize(baseVertices[indices[i * 3 + 2]]) * radius;

            // Calculate the perpendicular normal for flat shading
            Vector3 normal = Vector3.Normalize(Vector3.Cross(v1 - v0, v2 - v0));

            Vector3[] faceVerts = [v0, v1, v2];
            for (int j = 0; j < 3; j++)
            {
                int vIdx = i * 3 + j;
                mesh.Vertices[vIdx * 3 + 0] = faceVerts[j].X;
                mesh.Vertices[vIdx * 3 + 1] = faceVerts[j].Y;
                mesh.Vertices[vIdx * 3 + 2] = faceVerts[j].Z;

                mesh.Normals[vIdx * 3 + 0] = normal.X;
                mesh.Normals[vIdx * 3 + 1] = normal.Y;
                mesh.Normals[vIdx * 3 + 2] = normal.Z;

                // Spherical UV mapping calculation
                Vector3 n = Vector3.Normalize(faceVerts[j]);
                mesh.TexCoords[vIdx * 2 + 0] = 0.5f + MathF.Atan2(n.Z, n.X) / (2.0f * MathF.PI);
                mesh.TexCoords[vIdx * 2 + 1] = 0.5f - MathF.Asin(n.Y) / MathF.PI;

                mesh.Indices[vIdx] = (ushort)vIdx;
            }
        }

        Raylib.UploadMesh(ref mesh, false);
        return mesh;
    }
    
    /// <summary>
    /// Generates a flat-shaded Tetrahedron mesh (4 triangular faces).
    /// </summary>
    /// <param name="radius">The radius of the bounding sphere.</param>
    public static Mesh Tetrahedron(float radius)
    {
        Vector3[] vertices =
        [
            new Vector3(1, 1, 1), 
            new Vector3(-1, -1, 1), 
            new Vector3(-1, 1, -1), 
            new Vector3(1, -1, -1)
        ];
        
        int[] indices =
        [
            0, 1, 2,  
            0, 2, 3,  
            0, 3, 1,  
            1, 3, 2
        ];
        
        return BuildFlatPolyhedron(radius, vertices, indices);
    }
    
    /// <summary>
    /// Generates a flat-shaded Octahedron mesh (8 triangular faces).
    /// </summary>
    /// <param name="radius">The radius of the bounding sphere.</param>
    public static Mesh Octahedron(float radius)
    {
        Vector3[] vertices =
        [
            new Vector3(1, 0, 0), new Vector3(-1, 0, 0),
            new Vector3(0, 1, 0), new Vector3(0, -1, 0),
            new Vector3(0, 0, 1), new Vector3(0, 0, -1)
        ];
        
        int[] indices =
        [
            0, 2, 4,  0, 4, 3,  0, 3, 5,  0, 5, 2,
            1, 4, 2,  1, 3, 4,  1, 5, 3,  1, 2, 5
        ];
        
        return BuildFlatPolyhedron(radius, vertices, indices);
    }
    
    /// <summary>
    /// Generates a flat-shaded Icosahedron mesh (20 triangular faces).
    /// </summary>
    /// <param name="radius">The radius of the bounding sphere.</param>
    public static Mesh Icosahedron(float radius)
    {
        float t = (1.0f + MathF.Sqrt(5.0f)) / 2.0f; // Golden ratio
        
        Vector3[] vertices =
        [
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
        ];

        int[] indices =
        [
            0, 11, 5,  0, 5, 1,   0, 1, 7,   0, 7, 10,  0, 10, 11,
            1, 5, 9,   5, 11, 4,  11, 10, 2, 10, 7, 6,  7, 1, 8,
            3, 9, 4,   3, 4, 2,   3, 2, 6,   3, 6, 8,   3, 8, 9,
            4, 9, 5,   2, 4, 11,  6, 2, 10,  8, 6, 7,   9, 8, 1
        ];

        return BuildFlatPolyhedron(radius, vertices, indices);
    }
    
    /// <summary>
    /// 
    /// </summary>
    /// <param name="heightmap"></param>
    /// <param name="size"></param>
    /// <returns></returns>
    public static Mesh HeightMap(Image heightmap, Vector3 size)
    {
        return Raylib.GenMeshHeightmap(heightmap, size);
    }
    
    /// <summary>
    /// 
    /// </summary>
    /// <param name="cubicMap"></param>
    /// <param name="cubeSize"></param>
    /// <returns></returns>
    public static Mesh CubicMap(Image cubicMap, Vector3 cubeSize)
    {
        return Raylib.GenMeshCubicmap(cubicMap, cubeSize);
    }
}