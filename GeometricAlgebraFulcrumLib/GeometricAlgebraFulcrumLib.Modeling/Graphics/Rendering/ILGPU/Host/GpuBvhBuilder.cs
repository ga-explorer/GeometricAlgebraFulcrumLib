using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Primitives;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Host
{
    public class GpuBvhBuilder
    {
        public GpuBvhNode[] Build(GpuInstance[] instances, GpuSphereData[] spheres, GpuEllipsoidData[] ellipsoids, 
            GpuCapsuleData[] capsules, GpuBoxData[] boxes, GpuPlaneData[] planes, GpuTriangleData[] triangles, 
            GpuQuadData[] quads, GpuDiskData[] disks, GpuRingData[] rings, GpuCylinderData[] cylinders, 
            GpuConeData[] cones, GpuSdfNode[] sdfNodes)
        {
            if (instances.Length == 0)
                return [];

            Aabb[] aabbs = new Aabb[instances.Length];
            for (int i = 0; i < instances.Length; i++)
            {
                aabbs[i] = ComputeAabb(
                    instances[i], 
                    spheres, 
                    ellipsoids, 
                    capsules, 
                    boxes, 
                    planes, 
                    triangles, 
                    quads, 
                    disks, 
                    rings, 
                    cylinders, 
                    cones, 
                    sdfNodes
                );
            }

            // Build using a simple mid-split (or SAH for better quality)
            List<GpuBvhNode> nodes = [];
            int[] indices = new int[instances.Length];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;

            int root = BuildRecursive(nodes, indices, aabbs, 0, indices.Length);
            
            // REORDER THE INSTANCES IN-PLACE TO MATCH THE BVH INDEX REARRANGEMENT
            GpuInstance[] sortedInstances = new GpuInstance[instances.Length];
            for (int i = 0; i < instances.Length; i++) 
                sortedInstances[i] = instances[indices[i]];
            Array.Copy(sortedInstances, instances, instances.Length);
            
            return nodes.ToArray();
        }

        private int BuildRecursive(List<GpuBvhNode> nodes, int[] indices, Aabb[] aabbs, int start, int count)
        {
            GpuFloat32Vector3 boundsMin = new GpuFloat32Vector3(float.MaxValue);
            GpuFloat32Vector3 boundsMax = new GpuFloat32Vector3(float.MinValue);
            GpuFloat32Vector3 centroidMin = new GpuFloat32Vector3(float.MaxValue);
            GpuFloat32Vector3 centroidMax = new GpuFloat32Vector3(float.MinValue);

            for (int i = start; i < start + count; i++)
            {
                Aabb aabb = aabbs[indices[i]];
                boundsMin = GpuFloat32Vector3.Min(boundsMin, aabb.Min);
                boundsMax = GpuFloat32Vector3.Max(boundsMax, aabb.Max);

                GpuFloat32Vector3 centroid = (aabb.Min + aabb.Max) * 0.5f;
                centroidMin = GpuFloat32Vector3.Min(centroidMin, centroid);
                centroidMax = GpuFloat32Vector3.Max(centroidMax, centroid);
            }

            int nodeIdx = nodes.Count;
            nodes.Add(new GpuBvhNode 
            { 
                BBoxMin = boundsMin, 
                BBoxMax = boundsMax, 
                LeftChild = -1, 
                RightChild = -1, 
                FirstInstanceIndex = start, 
                InstanceCount = count 
            });

            if (count <= 2)
                return nodeIdx;

            int bestAxis = -1;
            int bestSplitIndex = -1;
            float bestCost = count; 
            const int BUCKET_COUNT = 12;

            for (int axis = 0; axis < 3; axis++)
            {
                if (centroidMin[axis] >= centroidMax[axis]) continue;

                GpuFloat32Vector3[] bucketsMin = new GpuFloat32Vector3[BUCKET_COUNT];
                GpuFloat32Vector3[] bucketsMax = new GpuFloat32Vector3[BUCKET_COUNT];
                int[] bucketCounts = new int[BUCKET_COUNT];

                for (int i = 0; i < BUCKET_COUNT; i++)
                {
                    bucketsMin[i] = new GpuFloat32Vector3(float.MaxValue);
                    bucketsMax[i] = new GpuFloat32Vector3(float.MinValue);
                }

                float scale = BUCKET_COUNT / (centroidMax[axis] - centroidMin[axis]);

                for (int i = start; i < start + count; i++)
                {
                    Aabb aabb = aabbs[indices[i]];
                    float centroid = (aabb.Min[axis] + aabb.Max[axis]) * 0.5f;
                    
                    // FIX: Added Math.Clamp to prevent Float-drift OutOfRange Exceptions
                    int b = Math.Clamp((int)((centroid - centroidMin[axis]) * scale), 0, BUCKET_COUNT - 1);

                    bucketCounts[b]++;
                    bucketsMin[b] = GpuFloat32Vector3.Min(bucketsMin[b], aabb.Min);
                    bucketsMax[b] = GpuFloat32Vector3.Max(bucketsMax[b], aabb.Max);
                }

                for (int i = 0; i < BUCKET_COUNT - 1; i++)
                {
                    GpuFloat32Vector3 leftMin = new GpuFloat32Vector3(float.MaxValue);
                    GpuFloat32Vector3 leftMax = new GpuFloat32Vector3(float.MinValue);
                    int leftCount = 0;
                    
                    for (int j = 0; j <= i; j++)
                    {
                        if (bucketCounts[j] == 0) continue;
                        leftMin = GpuFloat32Vector3.Min(leftMin, bucketsMin[j]);
                        leftMax = GpuFloat32Vector3.Max(leftMax, bucketsMax[j]);
                        leftCount += bucketCounts[j];
                    }

                    GpuFloat32Vector3 rightMin = new GpuFloat32Vector3(float.MaxValue);
                    GpuFloat32Vector3 rightMax = new GpuFloat32Vector3(float.MinValue);
                    int rightCount = 0;
                    
                    for (int j = i + 1; j < BUCKET_COUNT; j++)
                    {
                        if (bucketCounts[j] == 0) continue;
                        rightMin = GpuFloat32Vector3.Min(rightMin, bucketsMin[j]);
                        rightMax = GpuFloat32Vector3.Max(rightMax, bucketsMax[j]);
                        rightCount += bucketCounts[j];
                    }

                    if (leftCount == 0 || rightCount == 0) continue;

                    float leftArea = SurfaceArea(leftMin, leftMax);
                    float rightArea = SurfaceArea(rightMin, rightMax);
                    float boundsArea = SurfaceArea(boundsMin, boundsMax);
                    
                    // Protect against coplanar zero-area bounds
                    if (boundsArea <= 0.0f) continue; 

                    float cost = 0.5f + (leftArea * leftCount + rightArea * rightCount) / boundsArea;

                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        bestAxis = axis;
                        bestSplitIndex = i;
                    }
                }
            }

            if (bestAxis == -1) 
                return nodeIdx;

            int mid = start;
            float splitScale = BUCKET_COUNT / (centroidMax[bestAxis] - centroidMin[bestAxis]);

            for (int i = start; i < start + count; i++)
            {
                float centroid = (aabbs[indices[i]].Min[bestAxis] + aabbs[indices[i]].Max[bestAxis]) * 0.5f;
                int b = Math.Clamp((int)((centroid - centroidMin[bestAxis]) * splitScale), 0, BUCKET_COUNT - 1);

                if (b <= bestSplitIndex)
                {
                    int tmp = indices[mid]; indices[mid] = indices[i]; indices[i] = tmp;
                    mid++;
                }
            }

            if (mid == start || mid == start + count)
            {
                mid = start + count / 2;
                Array.Sort(indices, start, count, new CentroidComparer(aabbs, bestAxis));
            }

            int leftChild = BuildRecursive(nodes, indices, aabbs, start, mid - start);
            int rightChild = BuildRecursive(nodes, indices, aabbs, mid, count - (mid - start));

            GpuBvhNode node = nodes[nodeIdx];
            node.LeftChild = leftChild;
            node.RightChild = rightChild;
            node.InstanceCount = 0; 
            nodes[nodeIdx] = node;

            return nodeIdx;
        }

        private static float SurfaceArea(GpuFloat32Vector3 min, GpuFloat32Vector3 max)
        {
            GpuFloat32Vector3 d = GpuFloat32Vector3.Max(GpuFloat32Vector3.Zero, max - min);
            return 2.0f * (d.X * d.Y + d.Y * d.Z + d.Z * d.X);
        }

        private class CentroidComparer(Aabb[] aabbs, int axis) : IComparer<int>
        {
            public int Compare(int a, int b)
            {
                float ca = (aabbs[a].Min[axis] + aabbs[a].Max[axis]) * 0.5f;
                float cb = (aabbs[b].Min[axis] + aabbs[b].Max[axis]) * 0.5f;
                return ca.CompareTo(cb);
            }
        }

        private struct Aabb { public GpuFloat32Vector3 Min; public GpuFloat32Vector3 Max; }

        private Aabb ComputeAabb(GpuInstance inst, GpuSphereData[] spheres, GpuEllipsoidData[] ellipsoids, 
            GpuCapsuleData[] capsules, GpuBoxData[] boxes, GpuPlaneData[] planes, GpuTriangleData[] triangles, 
            GpuQuadData[] quads, GpuDiskData[] disks, GpuRingData[] rings, GpuCylinderData[] cylinders, 
            GpuConeData[] cones, GpuSdfNode[] sdfNodes)
        {
            // Compute local AABB for primitive, then transform to world.
            GpuFloat32Vector3 localMin, localMax;
            switch (inst.Type)
            {
                case GpuPrimitiveType.Sphere:
                    float r = spheres[inst.PrimitiveIndex].Radius;
                    localMin = new GpuFloat32Vector3(-r, -r, -r);
                    localMax = new GpuFloat32Vector3(r, r, r);
                    break;
                case GpuPrimitiveType.Box:
                    GpuFloat32Vector3 he = boxes[inst.PrimitiveIndex].HalfExtents;
                    localMin = -he;
                    localMax = he;
                    break;
                case GpuPrimitiveType.Plane:
                    // Infinite plane: large bounds
                    localMin = new GpuFloat32Vector3(-1000, -1000, -1000);
                    localMax = new GpuFloat32Vector3(1000, 1000, 1000);
                    break;
                case GpuPrimitiveType.Triangle:
                    GpuTriangleData tri = triangles[inst.PrimitiveIndex];
                    localMin = GpuFloat32Vector3.Min(GpuFloat32Vector3.Min(tri.V0, tri.V1), tri.V2);
                    localMax = GpuFloat32Vector3.Max(GpuFloat32Vector3.Max(tri.V0, tri.V1), tri.V2);
                    break;
                case GpuPrimitiveType.Disk:
                    float rad = disks[inst.PrimitiveIndex].Radius;
                    localMin = new GpuFloat32Vector3(-rad, -0.01f, -rad);
                    localMax = new GpuFloat32Vector3(rad, 0.01f, rad);
                    break;
                case GpuPrimitiveType.Cylinder:
                    GpuCylinderData cyl = cylinders[inst.PrimitiveIndex];
                    localMin = new GpuFloat32Vector3(-cyl.Radius, -cyl.HalfHeight, -cyl.Radius);
                    localMax = new GpuFloat32Vector3(cyl.Radius, cyl.HalfHeight, cyl.Radius);
                    break;
                case GpuPrimitiveType.Cone:
                    GpuConeData cone = cones[inst.PrimitiveIndex];
                    localMin = new GpuFloat32Vector3(-cone.Radius, -cone.HalfHeight, -cone.Radius);
                    localMax = new GpuFloat32Vector3(cone.Radius, cone.HalfHeight, cone.Radius);
                    break;
                case GpuPrimitiveType.Sdf:
                    // For SDF, use a conservative large AABB
                    localMin = new GpuFloat32Vector3(-10, -10, -10);
                    localMax = new GpuFloat32Vector3(10, 10, 10);
                    break;
                case GpuPrimitiveType.Ellipsoid:
                    GpuFloat32Vector3 e = ellipsoids[inst.PrimitiveIndex].Radii;
                    localMin = -e;
                    localMax = e;
                    break;
                case GpuPrimitiveType.Capsule:
                    GpuCapsuleData cap = capsules[inst.PrimitiveIndex];
                    localMin = new GpuFloat32Vector3(-cap.Radius, -cap.HalfHeight - cap.Radius, -cap.Radius);
                    localMax = new GpuFloat32Vector3(cap.Radius, cap.HalfHeight + cap.Radius, cap.Radius);
                    break;
                case GpuPrimitiveType.Quad:
                    GpuFloat32Vector2 q = quads[inst.PrimitiveIndex].HalfExtents;
                    localMin = new GpuFloat32Vector3(-q.X, -0.01f, -q.Y);
                    localMax = new GpuFloat32Vector3(q.X, 0.01f, q.Y);
                    break;
                case GpuPrimitiveType.Ring:
                    float ring = rings[inst.PrimitiveIndex].OuterRadius;
                    localMin = new GpuFloat32Vector3(-ring, -0.01f, -ring);
                    localMax = new GpuFloat32Vector3(ring, 0.01f, ring);
                    break;
                default:
                    localMin = GpuFloat32Vector3.Zero; localMax = GpuFloat32Vector3.Zero;
                    break;
            }

            // Transform 8 corners
            GpuFloat32Vector3[] corners = new GpuFloat32Vector3[8];
            corners[0] = new GpuFloat32Vector3(localMin.X, localMin.Y, localMin.Z);
            corners[1] = new GpuFloat32Vector3(localMax.X, localMin.Y, localMin.Z);
            corners[2] = new GpuFloat32Vector3(localMin.X, localMax.Y, localMin.Z);
            corners[3] = new GpuFloat32Vector3(localMax.X, localMax.Y, localMin.Z);
            corners[4] = new GpuFloat32Vector3(localMin.X, localMin.Y, localMax.Z);
            corners[5] = new GpuFloat32Vector3(localMax.X, localMin.Y, localMax.Z);
            corners[6] = new GpuFloat32Vector3(localMin.X, localMax.Y, localMax.Z);
            corners[7] = new GpuFloat32Vector3(localMax.X, localMax.Y, localMax.Z);

            GpuFloat32Vector3 worldMin = new GpuFloat32Vector3(float.MaxValue);
            GpuFloat32Vector3 worldMax = new GpuFloat32Vector3(float.MinValue);
            for (int i = 0; i < 8; i++)
            {
                GpuFloat32Vector3 w = inst.Transform.TransformPoint(corners[i]);
                worldMin = GpuFloat32Vector3.Min(worldMin, w);
                worldMax = GpuFloat32Vector3.Max(worldMax, w);
            }
            return new Aabb { Min = worldMin, Max = worldMax };
        }
    }
}