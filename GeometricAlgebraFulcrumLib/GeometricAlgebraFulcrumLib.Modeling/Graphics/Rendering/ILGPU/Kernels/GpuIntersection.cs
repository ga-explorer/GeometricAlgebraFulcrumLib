using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Primitives;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;
using ILGPU;
// ReSharper disable SwapViaDeconstruction

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Kernels;

public static class GpuIntersection
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IntersectBBox(GpuRay ray, GpuFloat32Vector3 min, GpuFloat32Vector3 max, float tMin, float tMax)
    {
        // Prevent 0 * Infinity = NaN by clamping the zero vector
        GpuFloat32Vector3 invDir = new GpuFloat32Vector3(
            1.0f / (GpuFloat32.Abs(ray.Direction.X) < 1e-7f ? (ray.Direction.X < 0.0f ? -1e-7f : 1e-7f) : ray.Direction.X),
            1.0f / (GpuFloat32.Abs(ray.Direction.Y) < 1e-7f ? (ray.Direction.Y < 0.0f ? -1e-7f : 1e-7f) : ray.Direction.Y),
            1.0f / (GpuFloat32.Abs(ray.Direction.Z) < 1e-7f ? (ray.Direction.Z < 0.0f ? -1e-7f : 1e-7f) : ray.Direction.Z)
        );

        GpuFloat32Vector3 t0 = (min - ray.Origin) * invDir;
        GpuFloat32Vector3 t1 = (max - ray.Origin) * invDir;

        GpuFloat32Vector3 tMinV = GpuFloat32Vector3.Min(t0, t1);
        GpuFloat32Vector3 tMaxV = GpuFloat32Vector3.Max(t0, t1);

        float tNear = GpuFloat32.Max(GpuFloat32.Max(tMinV.X, tMinV.Y), tMinV.Z);
        float tFar  = GpuFloat32.Min(GpuFloat32.Min(tMaxV.X, tMaxV.Y), tMaxV.Z);

        return tNear <= tFar && tFar >= tMin && tNear <= tMax;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IntersectInstance(
        GpuRay worldRay,
        GpuInstance inst,
        GpuSceneBufferViews scene,
        ref GpuRayHitRecord bestRec,
        ref float closestT,
        ref uint rngState) // not used, kept for consistency
    {
        GpuFloat32Vector3 localOrigin = inst.InverseTransform.TransformPoint(worldRay.Origin);
        GpuFloat32Vector3 localDirection = inst.InverseTransform.TransformVector(worldRay.Direction);
        GpuRay localRay = new GpuRay(localOrigin, localDirection);

        GpuRayHitRecord rec = default;
        bool hit = false;
        GpuFloat32Vector2 localUv = GpuFloat32Vector2.Zero;

        switch (inst.Type)
        {
            case GpuPrimitiveType.Sphere:
                if (IntersectSphere(localRay, scene.Spheres[inst.PrimitiveIndex], 0.001f, closestT, out rec))
                {
                    localUv = GpuUvMapping.GetSphereUv(GpuFloat32Vector3.Normalize(rec.Point));
                    hit = true;
                }
                break;
            case GpuPrimitiveType.Ellipsoid:
                if (IntersectEllipsoid(localRay, scene.Ellipsoids[inst.PrimitiveIndex], 0.001f, closestT, out rec))
                {
                    localUv = GpuUvMapping.GetSphereUv(GpuFloat32Vector3.Normalize(rec.Point / scene.Ellipsoids[inst.PrimitiveIndex].Radii));
                    hit = true;
                }
                break;
            case GpuPrimitiveType.Capsule:
                if (IntersectCapsule(localRay, scene.Capsules[inst.PrimitiveIndex], 0.001f, closestT, out rec))
                {
                    localUv = GpuUvMapping.GetCylinderUv(rec.Point, scene.Capsules[inst.PrimitiveIndex].HalfHeight);
                    hit = true;
                }
                break;
            case GpuPrimitiveType.Box:
                if (IntersectBox(localRay, scene.Boxes[inst.PrimitiveIndex], 0.001f, closestT, out rec))
                {
                    localUv = GpuUvMapping.GetBoxUv(rec.Point, rec.Normal, scene.Boxes[inst.PrimitiveIndex].HalfExtents);
                    hit = true;
                }
                break;
            case GpuPrimitiveType.Plane:
                if (IntersectPlane(localRay, scene.Planes[inst.PrimitiveIndex], 0.001f, closestT, out rec))
                {
                    localUv = GpuUvMapping.GetPlanarUv(rec.Point, 1);
                    hit = true;
                }
                break;
            case GpuPrimitiveType.Triangle:
                if (IntersectTriangle(localRay, scene.Triangles[inst.PrimitiveIndex], 0.001f, closestT, out rec))
                {
                    localUv = rec.Uv;
                    hit = true;
                }
                break;
            case GpuPrimitiveType.Quad:
                if (IntersectQuad(localRay, scene.Quads[inst.PrimitiveIndex], 0.001f, closestT, out rec))
                {
                    localUv = new GpuFloat32Vector2(rec.Point.X / scene.Quads[inst.PrimitiveIndex].HalfExtents.X,
                                                    rec.Point.Z / scene.Quads[inst.PrimitiveIndex].HalfExtents.Y) * 0.5f + new GpuFloat32Vector2(0.5f);
                    hit = true;
                }
                break;
            case GpuPrimitiveType.Disk:
                if (IntersectDisk(localRay, scene.Disks[inst.PrimitiveIndex], 0.001f, closestT, out rec))
                {
                    localUv = new GpuFloat32Vector2(rec.Point.X / scene.Disks[inst.PrimitiveIndex].Radius,
                                                    rec.Point.Z / scene.Disks[inst.PrimitiveIndex].Radius) * 0.5f + new GpuFloat32Vector2(0.5f);
                    hit = true;
                }
                break;
            case GpuPrimitiveType.Ring:
                if (IntersectRing(localRay, scene.Rings[inst.PrimitiveIndex], 0.001f, closestT, out rec))
                {
                    localUv = new GpuFloat32Vector2(rec.Point.X / scene.Rings[inst.PrimitiveIndex].OuterRadius,
                                                    rec.Point.Z / scene.Rings[inst.PrimitiveIndex].OuterRadius) * 0.5f + new GpuFloat32Vector2(0.5f);
                    hit = true;
                }
                break;
            case GpuPrimitiveType.Cylinder:
                if (IntersectCylinder(localRay, scene.Cylinders[inst.PrimitiveIndex], 0.001f, closestT, out rec))
                {
                    localUv = GpuUvMapping.GetCylinderUv(rec.Point, scene.Cylinders[inst.PrimitiveIndex].HalfHeight);
                    hit = true;
                }
                break;
            case GpuPrimitiveType.Cone:
                if (IntersectCone(localRay, scene.Cones[inst.PrimitiveIndex], 0.001f, closestT, out rec))
                {
                    localUv = GpuUvMapping.GetCylinderUv(rec.Point, scene.Cones[inst.PrimitiveIndex].HalfHeight);
                    hit = true;
                }
                break;
            case GpuPrimitiveType.Sdf:
                if (IntersectSdf(localRay, scene.SdfNodes, inst.PrimitiveIndex, 0.001f, closestT, out rec))
                {
                    localUv = GpuUvMapping.GetBoxUv(rec.Point, rec.Normal, new GpuFloat32Vector3(1.0f));
                    hit = true;
                }
                break;
        }

        if (!hit) return false;

        float worldT = rec.T;
        if (worldT >= closestT) return false;

        closestT = worldT;

        bestRec.T = worldT;
        bestRec.MaterialIndex = inst.MaterialIndex;
        bestRec.Uv = localUv;
        bestRec.Point = worldRay.At(worldT);
        bestRec.DidHit = GpuInt32.True;

        // Transform normal from local to world using inverse transpose (correct for non‑uniform scaling)
        GpuMatrix4X4 inv = inst.InverseTransform;
        GpuFloat32Vector3 worldNormal = new GpuFloat32Vector3(
            rec.Normal.X * inv.M11 + rec.Normal.Y * inv.M21 + rec.Normal.Z * inv.M31,
            rec.Normal.X * inv.M12 + rec.Normal.Y * inv.M22 + rec.Normal.Z * inv.M32,
            rec.Normal.X * inv.M13 + rec.Normal.Y * inv.M23 + rec.Normal.Z * inv.M33
        );
        worldNormal = GpuFloat32Vector3.Normalize(worldNormal);
        bestRec.SetFaceNormal(worldRay, worldNormal);

        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void IntersectLinear(GpuRay worldRay, GpuSceneBufferViews scene, ref GpuRayHitRecord bestRec)
    {
        float closestT = bestRec.T;

        for (int i = 0; i < scene.Instances.IntLength; i++)
        {
            GpuInstance inst = scene.Instances[i];
            uint dummySeed = 0; // not used
            IntersectInstance(worldRay, inst, scene, ref bestRec, ref closestT, ref dummySeed);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void IntersectBvh(GpuRay worldRay, GpuSceneBufferViews scene, ref GpuRayHitRecord bestRec)
    {
        if (scene.BvhNodes.Length == 0) return;

        // Use a local copy to avoid ILGPU ref‑tracking issues
        GpuRayHitRecord localBestRec = bestRec;
        float closestT = localBestRec.T;

        int[] stack = new int[64];
        int stackPtr = 0;
        stack[stackPtr++] = 0;

        while (stackPtr > 0)
        {
            int nodeIdx = stack[--stackPtr];
            GpuBvhNode node = scene.BvhNodes[nodeIdx];

            // Bounding box test – skip if no intersection with current closest T
            if (!IntersectBBox(worldRay, node.BBoxMin, node.BBoxMax, 0.0f, closestT))
                continue;

            if (node.InstanceCount > 0)   // leaf node
            {
                for (int i = 0; i < node.InstanceCount; i++)
                {
                    int instIdx = node.FirstInstanceIndex + i;
                    GpuInstance inst = scene.Instances[instIdx];
                    uint dummySeed = 0;
                    // Use the shared intersection helper
                    IntersectInstance(worldRay, inst, scene, ref localBestRec, ref closestT, ref dummySeed);
                }
            }
            else   // interior node – push children
            {
                if (stackPtr < 62)   // prevent stack overflow
                {
                    stack[stackPtr++] = node.RightChild;
                    stack[stackPtr++] = node.LeftChild;
                }
            }
        }

        // Write back the final result
        bestRec = localBestRec;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IntersectQuad(GpuRay localRay, GpuQuadData quad, float tMin, float tMax, out GpuRayHitRecord rec)
    {
        rec = default;
        if (GpuFloat32.Abs(localRay.Direction.Y) < 1e-6f) return false;
        float t = -localRay.Origin.Y / localRay.Direction.Y;
        if (t < tMin || t > tMax) return false;

        GpuFloat32Vector3 hit = localRay.At(t);
        if (GpuFloat32.Abs(hit.X) > quad.HalfExtents.X || GpuFloat32.Abs(hit.Z) > quad.HalfExtents.Y) 
            return false;
        
        rec.T = t;
        rec.Point = hit;
        rec.Normal = GpuFloat32Vector3.UnitY;
        rec.DidHit = GpuInt32.True;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IntersectBox(GpuRay localRay, GpuBoxData box, float tMin, float tMax, out GpuRayHitRecord rec)
    {
        rec = default;
        
        // FIX: Added epsilon clamp to prevent 0 * Infinity = NaN on exact axis-aligned hits
        GpuFloat32Vector3 invDir = new GpuFloat32Vector3(
            1.0f / (GpuFloat32.Abs(localRay.Direction.X) < 1e-7f ? (localRay.Direction.X < 0.0f ? -1e-7f : 1e-7f) : localRay.Direction.X),
            1.0f / (GpuFloat32.Abs(localRay.Direction.Y) < 1e-7f ? (localRay.Direction.Y < 0.0f ? -1e-7f : 1e-7f) : localRay.Direction.Y),
            1.0f / (GpuFloat32.Abs(localRay.Direction.Z) < 1e-7f ? (localRay.Direction.Z < 0.0f ? -1e-7f : 1e-7f) : localRay.Direction.Z)
        );
        
        GpuFloat32Vector3 t0 = (-box.HalfExtents - localRay.Origin) * invDir;
        GpuFloat32Vector3 t1 = (box.HalfExtents - localRay.Origin) * invDir;

        GpuFloat32Vector3 tMinV = GpuFloat32Vector3.Min(t0, t1);
        GpuFloat32Vector3 tMaxV = GpuFloat32Vector3.Max(t0, t1);

        float tNear = GpuFloat32.Max(GpuFloat32.Max(tMinV.X, tMinV.Y), tMinV.Z);
        float tFar = GpuFloat32.Min(GpuFloat32.Min(tMaxV.X, tMaxV.Y), tMaxV.Z);

        if (tNear > tFar || tFar < 0.0f) return false;

        float t = tNear < tMin ? tFar : tNear;
        if (t < tMin || t > tMax) return false;

        rec.T = t;
        rec.Point = localRay.At(t);

        GpuFloat32Vector3 d = rec.Point / box.HalfExtents;
        GpuFloat32Vector3 absD = new GpuFloat32Vector3(GpuFloat32.Abs(d.X), GpuFloat32.Abs(d.Y), GpuFloat32.Abs(d.Z));

        if (absD.X >= absD.Y && absD.X >= absD.Z)
            rec.Normal = new GpuFloat32Vector3(GpuFloat32.Sign(d.X), 0.0f, 0.0f);
        else if (absD.Y >= absD.X && absD.Y >= absD.Z)
            rec.Normal = new GpuFloat32Vector3(0.0f, GpuFloat32.Sign(d.Y), 0.0f);
        else
            rec.Normal = new GpuFloat32Vector3(0.0f, 0.0f, GpuFloat32.Sign(d.Z));

        rec.DidHit = GpuInt32.True;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IntersectSphere(GpuRay localRay, GpuSphereData sphere, float tMin, float tMax, out GpuRayHitRecord rec)
    {
        rec = default;
        GpuFloat32Vector3 oc = localRay.Origin;
        float a = GpuFloat32Vector3.Dot(localRay.Direction, localRay.Direction);
        float halfB = GpuFloat32Vector3.Dot(oc, localRay.Direction);
        float c = GpuFloat32Vector3.Dot(oc, oc) - sphere.Radius * sphere.Radius;
        float disc = halfB * halfB - a * c;
        if (disc < 0) return false;
        float sqrtD = GpuFloat32.Sqrt(disc);
        float root = (-halfB - sqrtD) / a;
        if (root < tMin || root > tMax)
        {
            root = (-halfB + sqrtD) / a;
            if (root < tMin || root > tMax) return false;
        }
        rec.T = root;
        rec.Point = localRay.At(root);
        rec.Normal = rec.Point / sphere.Radius;
        rec.DidHit = GpuInt32.True;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IntersectEllipsoid(GpuRay localRay, GpuEllipsoidData ell, float tMin, float tMax, out GpuRayHitRecord rec)
    {
        rec = default;
        GpuFloat32Vector3 invRadii = new GpuFloat32Vector3(1.0f / ell.Radii.X, 1.0f / ell.Radii.Y, 1.0f / ell.Radii.Z);
        GpuFloat32Vector3 oc = localRay.Origin * invRadii;
        GpuFloat32Vector3 dir = localRay.Direction * invRadii;

        float a = GpuFloat32Vector3.Dot(dir, dir);
        float halfB = GpuFloat32Vector3.Dot(oc, dir);
        float c = GpuFloat32Vector3.Dot(oc, oc) - 1.0f;
        float disc = halfB * halfB - a * c;

        if (disc < 0) return false;
        float sqrtD = GpuFloat32.Sqrt(disc);
        float t0 = (-halfB - sqrtD) / a;
        float t1 = (-halfB + sqrtD) / a;

        float tHit = t0;
        if (tHit < tMin) tHit = t1;
        if (tHit < tMin || tHit > tMax) return false;

        rec.T = tHit;
        rec.Point = localRay.At(tHit);
        rec.Normal = GpuFloat32Vector3.Normalize(rec.Point * invRadii * invRadii);
        rec.DidHit = GpuInt32.True;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IntersectPlane(GpuRay localRay, GpuPlaneData plane, float tMin, float tMax, out GpuRayHitRecord rec)
    {
        rec = default;
        float denom = GpuFloat32Vector3.Dot(localRay.Direction, plane.Normal);
        if (GpuFloat32.Abs(denom) < 1e-6f) return false;

        float t = (plane.Distance - GpuFloat32Vector3.Dot(localRay.Origin, plane.Normal)) / denom;
        if (t < tMin || t > tMax) return false;

        rec.T = t;
        rec.Point = localRay.At(t);
        rec.Normal = plane.Normal;
        rec.DidHit = GpuInt32.True;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IntersectTriangle(GpuRay localRay, GpuTriangleData tri, float tMin, float tMax, out GpuRayHitRecord rec)
    {
        rec = default;
        GpuFloat32Vector3 edge1 = tri.V1 - tri.V0;
        GpuFloat32Vector3 edge2 = tri.V2 - tri.V0;
        GpuFloat32Vector3 h = GpuFloat32Vector3.Cross(localRay.Direction, edge2);
        float a = GpuFloat32Vector3.Dot(edge1, h);
        if (GpuFloat32.Abs(a) < 1e-6f) return false;

        float f = 1.0f / a;
        GpuFloat32Vector3 s = localRay.Origin - tri.V0;
        float u = f * GpuFloat32Vector3.Dot(s, h);
        if (u < 0.0f || u > 1.0f) return false;

        GpuFloat32Vector3 q = GpuFloat32Vector3.Cross(s, edge1);
        float v = f * GpuFloat32Vector3.Dot(localRay.Direction, q);
        if (v < 0.0f || u + v > 1.0f) return false;

        float t = f * GpuFloat32Vector3.Dot(edge2, q);
        if (t < tMin || t > tMax) return false;

        rec.T = t;
        rec.Point = localRay.At(t);
        rec.Normal = tri.Normal;
        rec.Uv = new GpuFloat32Vector2(u, v);
        rec.DidHit = GpuInt32.True;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IntersectDisk(GpuRay localRay, GpuDiskData disk, float tMin, float tMax, out GpuRayHitRecord rec)
    {
        rec = default;
        if (GpuFloat32.Abs(localRay.Direction.Y) < 1e-6f) return false;
        float t = -localRay.Origin.Y / localRay.Direction.Y;
        if (t < tMin || t > tMax) return false;

        GpuFloat32Vector3 hit = localRay.At(t);
        if (hit.X * hit.X + hit.Z * hit.Z > disk.Radius * disk.Radius) return false;

        rec.T = t;
        rec.Point = hit;
        rec.Normal = GpuFloat32Vector3.UnitY;
        rec.DidHit = GpuInt32.True;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IntersectRing(GpuRay localRay, GpuRingData ring, float tMin, float tMax, out GpuRayHitRecord rec)
    {
        rec = default;
        if (GpuFloat32.Abs(localRay.Direction.Y) < 1e-6f) return false;
        float t = -localRay.Origin.Y / localRay.Direction.Y;
        if (t < tMin || t > tMax) return false;

        GpuFloat32Vector3 hit = localRay.At(t);
        float distSq = hit.X * hit.X + hit.Z * hit.Z;
        if (distSq > ring.OuterRadius * ring.OuterRadius || distSq < ring.InnerRadius * ring.InnerRadius) 
            return false;

        rec.T = t;
        rec.Point = hit;
        rec.Normal = GpuFloat32Vector3.UnitY;
        rec.DidHit = GpuInt32.True;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IntersectCylinder(GpuRay localRay, GpuCylinderData cyl, float tMin, float tMax, out GpuRayHitRecord rec)
    {
        rec = default;
        bool hit = false;
        float tHit = tMax;
        GpuFloat32Vector3 normal = GpuFloat32Vector3.Zero;

        // 1. Curved body
        float a = localRay.Direction.X * localRay.Direction.X + localRay.Direction.Z * localRay.Direction.Z;
        if (a > 1e-8f)
        {
            float halfB = localRay.Origin.X * localRay.Direction.X + localRay.Origin.Z * localRay.Direction.Z;
            float c = localRay.Origin.X * localRay.Origin.X + localRay.Origin.Z * localRay.Origin.Z - cyl.Radius * cyl.Radius;
            float disc = halfB * halfB - a * c;
            if (disc >= 0.0f)
            {
                float sqrtD = GpuFloat32.Sqrt(disc);
                float t0 = (-halfB - sqrtD) / a;
                float t1 = (-halfB + sqrtD) / a;

                float y0 = localRay.Origin.Y + t0 * localRay.Direction.Y;
                if (t0 > tMin && t0 < tHit && GpuFloat32.Abs(y0) <= cyl.HalfHeight)
                {
                    tHit = t0;
                    hit = true;
                    normal = GpuFloat32Vector3.Normalize(new GpuFloat32Vector3(localRay.Origin.X + t0 * localRay.Direction.X, 0.0f, localRay.Origin.Z + t0 * localRay.Direction.Z));
                }
                else
                {
                    float y1 = localRay.Origin.Y + t1 * localRay.Direction.Y;
                    if (t1 > tMin && t1 < tHit && GpuFloat32.Abs(y1) <= cyl.HalfHeight)
                    {
                        tHit = t1;
                        hit = true;
                        normal = GpuFloat32Vector3.Normalize(new GpuFloat32Vector3(localRay.Origin.X + t1 * localRay.Direction.X, 0.0f, localRay.Origin.Z + t1 * localRay.Direction.Z));
                    }
                }
            }
        }

        // 2. Planar base caps
        if (GpuFloat32.Abs(localRay.Direction.Y) > 1e-8f)
        {
            float tTop = (cyl.HalfHeight - localRay.Origin.Y) / localRay.Direction.Y;
            if (tTop > tMin && tTop < tHit)
            {
                GpuFloat32Vector3 p = localRay.At(tTop);
                if (p.X * p.X + p.Z * p.Z <= cyl.Radius * cyl.Radius)
                {
                    tHit = tTop;
                    hit = true;
                    normal = GpuFloat32Vector3.UnitY;
                }
            }

            float tBot = (-cyl.HalfHeight - localRay.Origin.Y) / localRay.Direction.Y;
            if (tBot > tMin && tBot < tHit)
            {
                GpuFloat32Vector3 p = localRay.At(tBot);
                if (p.X * p.X + p.Z * p.Z <= cyl.Radius * cyl.Radius)
                {
                    tHit = tBot;
                    hit = true;
                    normal = -GpuFloat32Vector3.UnitY;
                }
            }
        }

        if (hit)
        {
            rec.T = tHit;
            rec.Point = localRay.At(tHit);
            rec.Normal = normal;
            rec.DidHit = GpuInt32.True;
            return true;
        }
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IntersectCone(GpuRay localRay, GpuConeData cone, float tMin, float tMax, out GpuRayHitRecord rec)
    {
        rec = default;
        bool hit = false;
        float tHit = tMax;
        GpuFloat32Vector3 normal = GpuFloat32Vector3.Zero;

        float h = 2.0f * cone.HalfHeight;
        float k = cone.Radius / h;
        float yTip = cone.HalfHeight;

        float dy = yTip - localRay.Origin.Y;
        float a = localRay.Direction.X * localRay.Direction.X + localRay.Direction.Z * localRay.Direction.Z - k * k * localRay.Direction.Y * localRay.Direction.Y;
        float b = 2.0f * (localRay.Origin.X * localRay.Direction.X + localRay.Origin.Z * localRay.Direction.Z + k * k * dy * localRay.Direction.Y);
        float c = localRay.Origin.X * localRay.Origin.X + localRay.Origin.Z * localRay.Origin.Z - k * k * dy * dy;

        float disc = b * b - 4.0f * a * c;
        if (disc >= 0.0f)
        {
            float sqrtD = GpuFloat32.Sqrt(disc);
            float t0 = (-b - sqrtD) / (2.0f * a);
            float t1 = (-b + sqrtD) / (2.0f * a);

            if (t0 > t1) { float tmp = t0; t0 = t1; t1 = tmp; }

            float y0 = localRay.Origin.Y + t0 * localRay.Direction.Y;
            if (t0 > tMin && t0 < tHit && y0 >= -cone.HalfHeight && y0 <= cone.HalfHeight)
            {
                tHit = t0;
                hit = true;
                float r = GpuFloat32.Sqrt(localRay.Origin.X * localRay.Origin.X + localRay.Origin.Z * localRay.Origin.Z);
                normal = GpuFloat32Vector3.Normalize(new GpuFloat32Vector3(localRay.Origin.X + t0 * localRay.Direction.X, k * r, localRay.Origin.Z + t0 * localRay.Direction.Z));
            }
            else
            {
                float y1 = localRay.Origin.Y + t1 * localRay.Direction.Y;
                if (t1 > tMin && t1 < tHit && y1 >= -cone.HalfHeight && y1 <= cone.HalfHeight)
                {
                    tHit = t1;
                    hit = true;
                    float r = GpuFloat32.Sqrt(localRay.Origin.X * localRay.Origin.X + localRay.Origin.Z * localRay.Origin.Z);
                    normal = GpuFloat32Vector3.Normalize(new GpuFloat32Vector3(localRay.Origin.X + t1 * localRay.Direction.X, k * r, localRay.Origin.Z + t1 * localRay.Direction.Z));
                }
            }
        }

        // Flat bottom base
        if (GpuFloat32.Abs(localRay.Direction.Y) > 1e-8f)
        {
            float tCap = (-cone.HalfHeight - localRay.Origin.Y) / localRay.Direction.Y;
            if (tCap > tMin && tCap < tHit)
            {
                GpuFloat32Vector3 p = localRay.At(tCap);
                if (p.X * p.X + p.Z * p.Z <= cone.Radius * cone.Radius)
                {
                    tHit = tCap;
                    hit = true;
                    normal = -GpuFloat32Vector3.UnitY;
                }
            }
        }

        if (hit)
        {
            rec.T = tHit;
            rec.Point = localRay.At(tHit);
            rec.Normal = normal;
            rec.DidHit = GpuInt32.True;
            return true;
        }
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IntersectCapsule(GpuRay localRay, GpuCapsuleData capsule, float tMin, float tMax, out GpuRayHitRecord rec)
    {
        rec = default;
        bool hit = false;
        float tHit = tMax;
        GpuFloat32Vector3 normal = GpuFloat32Vector3.Zero;

        // 1. Curved central cylinder
        float a = localRay.Direction.X * localRay.Direction.X + localRay.Direction.Z * localRay.Direction.Z;
        if (a > 1e-8f)
        {
            float halfB = localRay.Origin.X * localRay.Direction.X + localRay.Origin.Z * localRay.Direction.Z;
            float c = localRay.Origin.X * localRay.Origin.X + localRay.Origin.Z * localRay.Origin.Z - capsule.Radius * capsule.Radius;
            float disc = halfB * halfB - a * c;
            if (disc >= 0.0f)
            {
                float sqrtD = GpuFloat32.Sqrt(disc);
                float t0 = (-halfB - sqrtD) / a;
                float t1 = (-halfB + sqrtD) / a;

                float y0 = localRay.Origin.Y + t0 * localRay.Direction.Y;
                if (t0 > tMin && t0 < tHit && GpuFloat32.Abs(y0) <= capsule.HalfHeight)
                {
                    tHit = t0;
                    hit = true;
                    normal = GpuFloat32Vector3.Normalize(new GpuFloat32Vector3(localRay.Origin.X + t0 * localRay.Direction.X, 0.0f, localRay.Origin.Z + t0 * localRay.Direction.Z));
                }
                else
                {
                    float y1 = localRay.Origin.Y + t1 * localRay.Direction.Y;
                    if (t1 > tMin && t1 < tHit && GpuFloat32.Abs(y1) <= capsule.HalfHeight)
                    {
                        tHit = t1;
                        hit = true;
                        normal = GpuFloat32Vector3.Normalize(new GpuFloat32Vector3(localRay.Origin.X + t1 * localRay.Direction.X, 0.0f, localRay.Origin.Z + t1 * localRay.Direction.Z));
                    }
                }
            }
        }

        // 2. Top hemispherical cap
        GpuFloat32Vector3 ocTop = localRay.Origin - new GpuFloat32Vector3(0, capsule.HalfHeight, 0);
        float aTop = GpuFloat32Vector3.Dot(localRay.Direction, localRay.Direction);
        float halfBTop = GpuFloat32Vector3.Dot(ocTop, localRay.Direction);
        float cTop = GpuFloat32Vector3.Dot(ocTop, ocTop) - capsule.Radius * capsule.Radius;
        float discTop = halfBTop * halfBTop - aTop * cTop;
        if (discTop >= 0.0f)
        {
            float sqrtD = GpuFloat32.Sqrt(discTop);
            float t0 = (-halfBTop - sqrtD) / aTop;
            float t1 = (-halfBTop + sqrtD) / aTop;

            float y0 = localRay.Origin.Y + t0 * localRay.Direction.Y;
            if (t0 > tMin && t0 < tHit && y0 > capsule.HalfHeight)
            {
                tHit = t0;
                hit = true;
                normal = GpuFloat32Vector3.Normalize(localRay.At(t0) - new GpuFloat32Vector3(0, capsule.HalfHeight, 0));
            }
            else
            {
                float y1 = localRay.Origin.Y + t1 * localRay.Direction.Y;
                if (t1 > tMin && t1 < tHit && y1 > capsule.HalfHeight)
                {
                    tHit = t1;
                    hit = true;
                    normal = GpuFloat32Vector3.Normalize(localRay.At(t1) - new GpuFloat32Vector3(0, capsule.HalfHeight, 0));
                }
            }
        }

        // 3. Bottom hemispherical cap
        GpuFloat32Vector3 ocBot = localRay.Origin - new GpuFloat32Vector3(0, -capsule.HalfHeight, 0);
        float aBot = GpuFloat32Vector3.Dot(localRay.Direction, localRay.Direction);
        float halfBBot = GpuFloat32Vector3.Dot(ocBot, localRay.Direction);
        float cBot = GpuFloat32Vector3.Dot(ocBot, ocBot) - capsule.Radius * capsule.Radius;
        float discBot = halfBBot * halfBBot - aBot * cBot;
        if (discBot >= 0.0f)
        {
            float sqrtD = GpuFloat32.Sqrt(discBot);
            float t0 = (-halfBBot - sqrtD) / aBot;
            float t1 = (-halfBBot + sqrtD) / aBot;

            float y0 = localRay.Origin.Y + t0 * localRay.Direction.Y;
            if (t0 > tMin && t0 < tHit && y0 < -capsule.HalfHeight)
            {
                tHit = t0;
                hit = true;
                normal = GpuFloat32Vector3.Normalize(localRay.At(t0) - new GpuFloat32Vector3(0, -capsule.HalfHeight, 0));
            }
            else
            {
                float y1 = localRay.Origin.Y + t1 * localRay.Direction.Y;
                if (t1 > tMin && t1 < tHit && y1 < -capsule.HalfHeight)
                {
                    tHit = t1;
                    hit = true;
                    normal = GpuFloat32Vector3.Normalize(localRay.At(t1) - new GpuFloat32Vector3(0, -capsule.HalfHeight, 0));
                }
            }
        }

        if (hit)
        {
            rec.T = tHit;
            rec.Point = localRay.At(tHit);
            rec.Normal = normal;
            rec.DidHit = GpuInt32.True;
            return true;
        }
        return false;
    }

    // =========================================================================
    // SDF SPHERE-TRACING (RAY MARCHING) PIPELINE
    // =========================================================================

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float EvaluateSdf(GpuFloat32Vector3 p, ArrayView<GpuSdfNode> sdfNodes, int startNodeIndex)
    {
        // Safe fixed register layout to evaluate compiled SDF binary stacks
        float[] stack = new float[8]; 
        int stackPtr = 0;

        int instructionCount = sdfNodes[startNodeIndex].InstructionCount;
        for (int i = 0; i < instructionCount; i++)
        {
            GpuSdfNode node = sdfNodes[startNodeIndex + i];
            
            if (node.Type == GpuSdfNodeType.Sphere)
            {
                float d = GpuFloat32Vector3.Distance(p, GpuFloat32Vector3.Zero) - node.Param1;
                stack[stackPtr++] = d;
            }
            else if (node.Type == GpuSdfNodeType.Box)
            {
                GpuFloat32Vector3 d = new GpuFloat32Vector3(
                    GpuFloat32.Abs(p.X) - node.Param1,
                    GpuFloat32.Abs(p.Y) - node.Param2,
                    GpuFloat32.Abs(p.Z) - node.Param3
                );
                float outsideDist = GpuFloat32Vector3.Distance(GpuFloat32Vector3.Max(d, GpuFloat32Vector3.Zero), GpuFloat32Vector3.Zero);
                float insideDist = GpuFloat32.Min(GpuFloat32.Max(d.X, GpuFloat32.Max(d.Y, d.Z)), 0.0f);
                stack[stackPtr++] = outsideDist + insideDist;
            }
            else if (node.Type == GpuSdfNodeType.RoundedBox) // NEW PRIMITIVE
            {
                // Param1,2,3 = Half extents, Param4 = Corner Radius
                GpuFloat32Vector3 d = new GpuFloat32Vector3(
                    GpuFloat32.Abs(p.X) - node.Param1,
                    GpuFloat32.Abs(p.Y) - node.Param2,
                    GpuFloat32.Abs(p.Z) - node.Param3
                );
                float outsideDist = GpuFloat32Vector3.Distance(GpuFloat32Vector3.Max(d, GpuFloat32Vector3.Zero), GpuFloat32Vector3.Zero);
                float insideDist = GpuFloat32.Min(GpuFloat32.Max(d.X, GpuFloat32.Max(d.Y, d.Z)), 0.0f);
                stack[stackPtr++] = outsideDist + insideDist - node.Param4;
            }
            else if (node.Type == GpuSdfNodeType.Plane)
            {
                GpuFloat32Vector3 n = new GpuFloat32Vector3(node.Param1, node.Param2, node.Param3);
                stack[stackPtr++] = GpuFloat32Vector3.Dot(p, n) - node.Param4;
            }
            else if (node.Type == GpuSdfNodeType.Cylinder)
            {
                GpuFloat32Vector2 d = new GpuFloat32Vector2(
                    GpuFloat32.Sqrt(p.X * p.X + p.Z * p.Z) - node.Param1,
                    GpuFloat32.Abs(p.Y) - node.Param2
                );
                float outsideDist = GpuFloat32Vector2.Distance(GpuFloat32Vector2.Max(d, GpuFloat32Vector2.Zero), GpuFloat32Vector2.Zero);
                float insideDist = GpuFloat32.Min(GpuFloat32.Max(d.X, d.Y), 0.0f);
                stack[stackPtr++] = outsideDist + insideDist;
            }
            else if (node.Type == GpuSdfNodeType.Cone)
            {
                float r = node.Param1;
                float h = node.Param2;
                GpuFloat32Vector2 q = new GpuFloat32Vector2(GpuFloat32.Sqrt(p.X * p.X + p.Z * p.Z), p.Y);
                GpuFloat32Vector2 c = new GpuFloat32Vector2(r, -h);
                float d1 = GpuFloat32Vector2.Distance(q - new GpuFloat32Vector2(0, h), c * GpuFloat32.Clamp(GpuFloat32Vector2.Dot(q - new GpuFloat32Vector2(0, h), c) / GpuFloat32Vector2.Dot(c, c), 0.0f, 1.0f));
                float d2 = q.Y < -h ? GpuFloat32.Abs(q.Y + h) - r : 0.0f;
                stack[stackPtr++] = GpuFloat32.Max(d1, d2);
            }
            else if (node.Type == GpuSdfNodeType.Torus) // NEW PRIMITIVE
            {
                // Param1 = Major Radius, Param2 = Minor Radius
                GpuFloat32Vector2 q = new GpuFloat32Vector2(GpuFloat32.Sqrt(p.X * p.X + p.Z * p.Z) - node.Param1, p.Y);
                stack[stackPtr++] = GpuFloat32Vector2.Distance(q, GpuFloat32Vector2.Zero) - node.Param2;
            }
            else if (node.Type == GpuSdfNodeType.Union)
            {
                float b = stack[--stackPtr];
                float a = stack[--stackPtr];
                stack[stackPtr++] = GpuFloat32.Min(a, b);
            }
            else if (node.Type == GpuSdfNodeType.Intersection)
            {
                float b = stack[--stackPtr];
                float a = stack[--stackPtr];
                stack[stackPtr++] = GpuFloat32.Max(a, b);
            }
            else if (node.Type == GpuSdfNodeType.Subtraction)
            {
                float b = stack[--stackPtr];
                float a = stack[--stackPtr];
                stack[stackPtr++] = GpuFloat32.Max(a, -b);
            }
        }
        return stack[0];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuFloat32Vector3 ComputeSdfNormal(GpuFloat32Vector3 p, ArrayView<GpuSdfNode> sdfNodes, int startNodeIndex)
    {
        // Tetrahedral gradient calculation: highly accurate, avoids directional bias on sharp SDF edges, 
        // and evaluates exactly 4 times (same computational cost as the forward difference method).
        const float eps = 0.0005f;
        
        GpuFloat32Vector3 k1 = new GpuFloat32Vector3(1.0f, -1.0f, -1.0f);
        GpuFloat32Vector3 k2 = new GpuFloat32Vector3(-1.0f, -1.0f, 1.0f);
        GpuFloat32Vector3 k3 = new GpuFloat32Vector3(-1.0f, 1.0f, -1.0f);
        GpuFloat32Vector3 k4 = new GpuFloat32Vector3(1.0f, 1.0f, 1.0f);

        float d1 = EvaluateSdf(p + k1 * eps, sdfNodes, startNodeIndex);
        float d2 = EvaluateSdf(p + k2 * eps, sdfNodes, startNodeIndex);
        float d3 = EvaluateSdf(p + k3 * eps, sdfNodes, startNodeIndex);
        float d4 = EvaluateSdf(p + k4 * eps, sdfNodes, startNodeIndex);

        return GpuFloat32Vector3.Normalize(k1 * d1 + k2 * d2 + k3 * d3 + k4 * d4);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IntersectSdf(GpuRay localRay, ArrayView<GpuSdfNode> sdfNodes, int startNodeIndex, float tMin, float tMax, out GpuRayHitRecord rec)
    {
        rec = default;
        float t = tMin;
        const int maxSteps = 100;
        const float eps = 0.0005f;
    
        // Calculate the length of the unnormalized local direction
        float dirLength = GpuFloat32Vector3.Distance(localRay.Direction, GpuFloat32Vector3.Zero);

        for (int i = 0; i < maxSteps; i++)
        {
            if (t > tMax) return false;
            GpuFloat32Vector3 p = localRay.At(t);
        
            float d = EvaluateSdf(p, sdfNodes, startNodeIndex);
            if (d < eps)
            {
                rec.T = t;
                rec.Point = p;
                rec.Normal = ComputeSdfNormal(p, sdfNodes, startNodeIndex);
                rec.DidHit = GpuInt32.True;
                return true;
            }
        
            // Correctly scale the parameter advancement by the directional length
            t += (d / dirLength);
        }
        return false;
    }
}