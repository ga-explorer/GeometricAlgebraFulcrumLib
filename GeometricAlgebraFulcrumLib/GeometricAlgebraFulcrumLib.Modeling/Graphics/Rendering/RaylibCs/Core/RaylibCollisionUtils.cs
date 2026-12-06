using System.Numerics;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;

public static class RaylibCollisionUtils
{
    // ========================================================================
    // Simple Collision Checks (returns bool)
    // ========================================================================

    /// <summary>
    /// Detects collision between two spheres.
    /// </summary>
    /// <param name="center1">Centre of the first sphere.</param>
    /// <param name="radius1">Radius of the first sphere.</param>
    /// <param name="center2">Centre of the second sphere.</param>
    /// <param name="radius2">Radius of the second sphere.</param>
    /// <returns>True if the spheres intersect.</returns>
    public static bool TestSpheres(Vector3 center1, float radius1, Vector3 center2, float radius2)
    {
        return Raylib.CheckCollisionSpheres(center1, radius1, center2, radius2);
    }

    /// <summary>
    /// Detects collision between two axis‑aligned bounding boxes.
    /// </summary>
    public static bool TestBoxes(BoundingBox box1, BoundingBox box2)
    {
        return Raylib.CheckCollisionBoxes(box1, box2);
    }

    /// <summary>
    /// Detects collision between a box and a sphere.
    /// </summary>
    public static bool TestBoxSphere(BoundingBox box, Vector3 center, float radius)
    {
        return Raylib.CheckCollisionBoxSphere(box, center, radius);
    }

    // ========================================================================
    // Ray Collision Queries (returns RayCollision)
    // ========================================================================

    /// <summary>
    /// Gets collision information between a ray and a sphere.
    /// </summary>
    public static RayCollision RaySphere(Ray ray, Vector3 center, float radius)
    {
        return Raylib.GetRayCollisionSphere(ray, center, radius);
    }

    /// <summary>
    /// Gets collision information between a ray and an axis‑aligned bounding box.
    /// </summary>
    public static RayCollision RayBox(Ray ray, BoundingBox box)
    {
        return Raylib.GetRayCollisionBox(ray, box);
    }

    /// <summary>
    /// Gets collision information between a ray and a triangle defined by three points.
    /// </summary>
    public static RayCollision RayTriangle(Ray ray, Vector3 p1, Vector3 p2, Vector3 p3)
    {
        return Raylib.GetRayCollisionTriangle(ray, p1, p2, p3);
    }

    /// <summary>
    /// Gets collision information between a ray and a quad defined by four points (two triangles).
    /// </summary>
    public static RayCollision RayQuad(Ray ray, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 p4)
    {
        return Raylib.GetRayCollisionQuad(ray, p1, p2, p3, p4);
    }

    /// <summary>
    /// High-performance pure C# 3D ray-mesh collision detection.
    /// Gets collision information between a ray and a mesh, applying the given transform.
    /// </summary>
    /// <param name="ray"></param>
    /// <param name="mesh"></param>
    /// <param name="transform"></param>
    /// <returns></returns>
    public static RayCollision RayMesh(Ray ray, Mesh mesh, Matrix4x4 transform)
    {
        unsafe
        {
            // return Raylib.GetRayCollisionMesh(ray, mesh, transform);
        
            RayCollision collision = new RayCollision
            {
                Hit = false,
                Distance = float.MaxValue
            };

            if (mesh.Vertices == null) return collision;

            int triangleCount = mesh.TriangleCount;

            for (int i = 0; i < triangleCount; i++)
            {
                Vector3 v0, v1, v2;

                if (mesh.Indices != null)
                {
                    int idx0 = mesh.Indices[i * 3];
                    int idx1 = mesh.Indices[i * 3 + 1];
                    int idx2 = mesh.Indices[i * 3 + 2];

                    v0 = new Vector3(mesh.Vertices[idx0 * 3], mesh.Vertices[idx0 * 3 + 1], mesh.Vertices[idx0 * 3 + 2]);
                    v1 = new Vector3(mesh.Vertices[idx1 * 3], mesh.Vertices[idx1 * 3 + 1], mesh.Vertices[idx1 * 3 + 2]);
                    v2 = new Vector3(mesh.Vertices[idx2 * 3], mesh.Vertices[idx2 * 3 + 1], mesh.Vertices[idx2 * 3 + 2]);
                }
                else
                {
                    int idx0 = i * 3;
                    int idx1 = i * 3 + 1;
                    int idx2 = i * 3 + 2;

                    v0 = new Vector3(mesh.Vertices[idx0 * 3], mesh.Vertices[idx0 * 3 + 1], mesh.Vertices[idx0 * 3 + 2]);
                    v1 = new Vector3(mesh.Vertices[idx1 * 3], mesh.Vertices[idx1 * 3 + 1], mesh.Vertices[idx1 * 3 + 2]);
                    v2 = new Vector3(mesh.Vertices[idx2 * 3], mesh.Vertices[idx2 * 3 + 1], mesh.Vertices[idx2 * 3 + 2]);
                }

                // Bring mesh vertices into world space
                v0 = Vector3.Transform(v0, transform);
                v1 = Vector3.Transform(v1, transform);
                v2 = Vector3.Transform(v2, transform);

                // Perform the intersection check
                if (RayTriangleIntersect(ray.Position, ray.Direction, v0, v1, v2, out float t))
                {
                    if (t < collision.Distance)
                    {
                        collision.Hit = true;
                        collision.Distance = t;
                        collision.Point = ray.Position + ray.Direction * t;
                    }
                }
            }

            return collision;
        
            // Möller–Trumbore Ray-Triangle intersection algorithm
            static bool RayTriangleIntersect(Vector3 rayOrigin, Vector3 rayDir, Vector3 v0, Vector3 v1, Vector3 v2, out float t)
            {
                t = 0;
                Vector3 edge1 = v1 - v0;
                Vector3 edge2 = v2 - v0;
                Vector3 h = Vector3.Cross(rayDir, edge2);
                float a = Vector3.Dot(edge1, h);

                if (a > -0.00001f && a < 0.00001f)
                    return false; // Ray is parallel to the triangle

                float f = 1.0f / a;
                Vector3 s = rayOrigin - v0;
                float u = f * Vector3.Dot(s, h);

                if (u < 0.0f || u > 1.0f)
                    return false;

                Vector3 q = Vector3.Cross(s, edge1);
                float v = f * Vector3.Dot(rayDir, q);

                if (v < 0.0f || u + v > 1.0f)
                    return false;

                t = f * Vector3.Dot(edge2, q);
                return t > 0.00001f; // Hit detected!
            }
        }
    }
}