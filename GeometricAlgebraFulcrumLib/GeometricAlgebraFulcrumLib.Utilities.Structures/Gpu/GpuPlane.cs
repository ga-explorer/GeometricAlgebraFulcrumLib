using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu
{
    /// <summary>Represents a plane in three-dimensional space.</summary>
    /// <remarks><format type="text/markdown"><![CDATA[
    /// [!INCLUDE[vectors-are-rows-paragraph](~/includes/system-numerics-vectors-are-rows.md)]
    /// ]]></format></remarks>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct GpuPlane : IEquatable<GpuPlane>
    {
        /// <summary>The normal vector of the plane.</summary>
        public readonly GpuFloat32Vector3 Normal;

        /// <summary>The distance of the plane along its normal from the origin.</summary>
        public readonly float D;

        /// <summary>Initializes a <see cref="GpuPlane" /> from the X, Y, and Z components of its normal, and its distance from the origin on that normal.</summary>
        /// <param name="x">The X component of the normal.</param>
        /// <param name="y">The Y component of the normal.</param>
        /// <param name="z">The Z component of the normal.</param>
        /// <param name="d">The distance of the plane along its normal from the origin.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuPlane(float x, float y, float z, float d)
        {
            Normal = new GpuFloat32Vector3(x, y, z);
            D = d;
        }

        /// <summary>Initializes a <see cref="GpuPlane" /> from a specified normal and the distance along the normal from the origin.</summary>
        /// <param name="normal">The plane's normal vector.</param>
        /// <param name="d">The plane's distance from the origin along its normal vector.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuPlane(GpuFloat32Vector3 normal, float d)
        {
            Normal = normal;
            D = d;
        }

        /// <summary>Initializes a <see cref="GpuPlane" /> from a specified four-dimensional vector.</summary>
        /// <param name="value">A vector whose first three elements describe the normal vector, and whose <see cref="GpuFloat32Vector4.W" /> defines the distance along that normal from the origin.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuPlane(GpuFloat32Vector4 value)
        {
            Normal = new GpuFloat32Vector3(value.X, value.Y, value.Z);
            D = value.W;
        }

        /// <summary>Creates a <see cref="GpuPlane" /> from a specified four-dimensional vector.</summary>
        /// <param name="value">A vector whose first three elements describe the normal vector, and whose <see cref="GpuFloat32Vector4.W" /> defines the distance along that normal from the origin.</param>
        /// <returns>A <see cref="GpuPlane" /> created using <paramref name="value" />.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuPlane Create(GpuFloat32Vector4 value) => new GpuPlane(value);

        /// <summary>Creates a <see cref="GpuPlane" /> from a specified normal and the distance along the normal from the origin.</summary>
        /// <param name="normal">The plane's normal vector.</param>
        /// <param name="d">The plane's distance from the origin along its normal vector.</param>
        /// <returns>A <see cref="GpuPlane" /> created from a specified normal and the distance along the normal from the origin.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuPlane Create(GpuFloat32Vector3 normal, float d) => new GpuPlane(normal, d);

        /// <summary>Creates a <see cref="GpuPlane" /> from the X, Y, and Z components of its normal, and its distance from the origin on that normal.</summary>
        /// <param name="x">The X component of the normal.</param>
        /// <param name="y">The Y component of the normal.</param>
        /// <param name="z">The Z component of the normal.</param>
        /// <param name="d">The distance of the plane along its normal from the origin.</param>
        /// <returns>A <see cref="GpuPlane" /> created from the X, Y, and Z components of its normal, and its distance from the origin on that normal.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuPlane Create(float x, float y, float z, float d) => new GpuPlane(x, y, z, d);

        /// <summary>Calculates the dot product of a plane and a 4-dimensional vector.</summary>
        /// <param name="plane">The plane.</param>
        /// <param name="value">The four-dimensional vector.</param>
        /// <returns>The dot product.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Dot(GpuPlane plane, GpuFloat32Vector4 value)
        {
            return plane.Normal.X * value.X +
                   plane.Normal.Y * value.Y +
                   plane.Normal.Z * value.Z +
                   plane.D * value.W;
        }

        /// <summary>Returns the dot product of a specified three-dimensional vector and the normal vector of this plane plus the distance (<see cref="D" />) value of the plane.</summary>
        /// <param name="plane">The plane.</param>
        /// <param name="value">The 3-dimensional vector.</param>
        /// <returns>The dot product.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float DotCoordinate(GpuPlane plane, GpuFloat32Vector3 value)
        {
            return plane.Normal.X * value.X +
                   plane.Normal.Y * value.Y +
                   plane.Normal.Z * value.Z +
                   plane.D;
        }

        /// <summary>Returns the dot product of a specified three-dimensional vector and the <see cref="Normal" /> vector of this plane.</summary>
        /// <param name="plane">The plane.</param>
        /// <param name="value">The three-dimensional vector.</param>
        /// <returns>The dot product.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float DotNormal(GpuPlane plane, GpuFloat32Vector3 value)
        {
            return plane.Normal.X * value.X +
                   plane.Normal.Y * value.Y +
                   plane.Normal.Z * value.Z;
        }

        /// <summary>Transforms a normalized plane by a 4x4 matrix.</summary>
        /// <param name="plane">The normalized plane to transform.</param>
        /// <param name="matrix">The transformation matrix to apply to <paramref name="plane" />.</param>
        /// <returns>The transformed plane.</returns>
        /// <remarks><paramref name="plane" /> must already be normalized so that its <see cref="Normal" /> vector is of unit length before this method is called.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuPlane Transform(GpuPlane plane, GpuMatrix4X4 matrix)
        {
            // A plane (n, d) transforms by the inverse-transpose of the matrix.
            GpuMatrix4X4.Invert(matrix, out GpuMatrix4X4 inverse);
            GpuMatrix4X4 invT = GpuMatrix4X4.Transpose(inverse);

            float nx = plane.Normal.X;
            float ny = plane.Normal.Y;
            float nz = plane.Normal.Z;
            float d = plane.D;

            return new GpuPlane(
                nx * invT.M11 + ny * invT.M21 + nz * invT.M31 + d * invT.M41,
                nx * invT.M12 + ny * invT.M22 + nz * invT.M32 + d * invT.M42,
                nx * invT.M13 + ny * invT.M23 + nz * invT.M33 + d * invT.M43,
                nx * invT.M14 + ny * invT.M24 + nz * invT.M34 + d * invT.M44
            );
        }

        /// <summary>Transforms a normalized plane by a Quaternion rotation.</summary>
        /// <param name="plane">The normalized plane to transform.</param>
        /// <param name="rotation">The Quaternion rotation to apply to the plane.</param>
        /// <returns>A new plane that results from applying the Quaternion rotation.</returns>
        /// <remarks><paramref name="plane" /> must already be normalized so that its <see cref="Normal" /> vector is of unit length before this method is called.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuPlane Transform(GpuPlane plane, GpuQuaternion rotation)
        {
            // Pre-calculate common rotation values to avoid redundant multiplications
            float x2 = rotation.X + rotation.X;
            float y2 = rotation.Y + rotation.Y;
            float z2 = rotation.Z + rotation.Z;

            float wx2 = rotation.W * x2;
            float wy2 = rotation.W * y2;
            float wz2 = rotation.W * z2;

            float xx2 = rotation.X * x2;
            float xy2 = rotation.X * y2;
            float xz2 = rotation.X * z2;

            float yy2 = rotation.Y * y2;
            float yz2 = rotation.Y * z2;
            float zz2 = rotation.Z * z2;

            float nx = plane.Normal.X;
            float ny = plane.Normal.Y;
            float nz = plane.Normal.Z;

            return new GpuPlane(
                nx * (1.0f - yy2 - zz2) + ny * (xy2 - wz2) + nz * (xz2 + wy2),
                nx * (xy2 + wz2) + ny * (1.0f - xx2 - zz2) + nz * (yz2 - wx2),
                nx * (xz2 - wy2) + ny * (yz2 + wx2) + nz * (1.0f - xx2 - yy2),
                plane.D
            );
        }

        /// <summary>Returns a value that indicates whether two planes are equal.</summary>
        /// <param name="value1">The first plane to compare.</param>
        /// <param name="value2">The second plane to compare.</param>
        /// <returns><see langword="true" /> if <paramref name="value1" /> and <paramref name="value2" /> are equal; otherwise, <see langword="false" />.</returns>
        /// <remarks>Two <see cref="GpuPlane" /> objects are equal if their <see cref="Normal" /> and <see cref="D" /> fields are equal.
        /// The <see cref="op_Equality" /> method defines the operation of the equality operator for <see cref="GpuPlane" /> objects.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(GpuPlane value1, GpuPlane value2)
            => value1.Normal == value2.Normal && value1.D == value2.D;

        /// <summary>Returns a value that indicates whether two planes are not equal.</summary>
        /// <param name="value1">The first plane to compare.</param>
        /// <param name="value2">The second plane to compare.</param>
        /// <returns><see langword="true" /> if <paramref name="value1" /> and <paramref name="value2" /> are not equal; otherwise, <see langword="false" />.</returns>
        /// <remarks>The <see cref="op_Inequality" /> method defines the operation of the inequality operator for <see cref="GpuPlane" /> objects.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(GpuPlane value1, GpuPlane value2)
            => value1.Normal != value2.Normal || value1.D != value2.D;

        /// <summary>Returns a value that indicates whether this instance and a specified object are equal.</summary>
        /// <param name="obj">The object to compare with the current instance.</param>
        /// <returns><see langword="true" /> if the current instance and <paramref name="obj" /> are equal; otherwise, <see langword="false" />. If <paramref name="obj" /> is <see langword="null" />, the method returns <see langword="false" />.</returns>
        /// <remarks>The current instance and <paramref name="obj" /> are equal if <paramref name="obj" /> is a <see cref="GpuPlane" /> object and their <see cref="Normal" /> and <see cref="D" /> fields are equal.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override bool Equals([NotNullWhen(true)] object? obj)
            => obj is GpuPlane other && Equals(other);

        /// <summary>Returns a value that indicates whether this instance and another plane object are equal.</summary>
        /// <param name="other">The other plane.</param>
        /// <returns><see langword="true" /> if the two planes are equal; otherwise, <see langword="false" />.</returns>
        /// <remarks>Two <see cref="GpuPlane" /> objects are equal if their <see cref="Normal" /> and <see cref="D" /> fields are equal.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(GpuPlane other)
            => Normal.Equals(other.Normal) && D == other.D;

        /// <summary>Returns the hash code for this instance.</summary>
        /// <returns>The hash code.</returns>
        public override int GetHashCode()
            => HashCode.Combine(Normal, D);

        /// <summary>Returns the string representation of this plane object.</summary>
        /// <returns>A string that represents this <see cref="GpuPlane" /> object.</returns>
        /// <remarks>The string representation of a <see cref="GpuPlane" /> object use the formatting conventions of the current culture to format the numeric values in the returned string. For example, a <see cref="GpuPlane" /> object whose string representation is formatted by using the conventions of the en-US culture might appear as <c>{Normal:&lt;1.1, 2.2, 3.3&gt; D:4.4}</c>.</remarks>
        public override string ToString()
            => $"{{Normal:{Normal} D:{D}}}";

        // ---------------------------------------------------------
        // Instance methods mirroring the static API
        // ---------------------------------------------------------

        /// <summary>Calculates the dot product of this plane and a 4-dimensional vector.</summary>
        /// <param name="value">The four-dimensional vector.</param>
        /// <returns>The dot product.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Dot(GpuFloat32Vector4 value)
            => Dot(this, value);

        /// <summary>Returns the dot product of a specified three-dimensional vector and the normal vector of this plane plus the distance (<see cref="D" />) value of the plane.</summary>
        /// <param name="value">The 3-dimensional vector.</param>
        /// <returns>The dot product.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float DotCoordinate(GpuFloat32Vector3 value)
            => DotCoordinate(this, value);

        /// <summary>Returns the dot product of a specified three-dimensional vector and the <see cref="Normal" /> vector of this plane.</summary>
        /// <param name="value">The three-dimensional vector.</param>
        /// <returns>The dot product.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float DotNormal(GpuFloat32Vector3 value)
            => DotNormal(this, value);

        /// <summary>Creates a new <see cref="GpuPlane" /> object whose normal vector is this plane's normal vector normalized.</summary>
        /// <returns>The normalized plane.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuPlane Normalize()
            => Normalize(this);

        /// <summary>Transforms this normalized plane by a 4x4 matrix.</summary>
        /// <param name="matrix">The transformation matrix to apply.</param>
        /// <returns>The transformed plane.</returns>
        /// <remarks>This plane must already be normalized so that its <see cref="Normal" /> vector is of unit length before this method is called.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuPlane Transform(GpuMatrix4X4 matrix)
            => Transform(this, matrix);

        /// <summary>Transforms this normalized plane by a Quaternion rotation.</summary>
        /// <param name="rotation">The Quaternion rotation to apply to the plane.</param>
        /// <returns>A new plane that results from applying the Quaternion rotation.</returns>
        /// <remarks>This plane must already be normalized so that its <see cref="Normal" /> vector is of unit length before this method is called.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuPlane Transform(GpuQuaternion rotation)
            => Transform(this, rotation);

        /// <summary>Returns this plane as a four-dimensional vector.</summary>
        /// <returns>A <see cref="GpuFloat32Vector4"/> with the normal components in X, Y, Z and the distance in W.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 AsVector4()
            => new GpuFloat32Vector4(Normal.X, Normal.Y, Normal.Z, D);
        
        
        
        // ---------------------------------------------------------
        // Modified Methods for Numerical Safety
        // ---------------------------------------------------------

        /// <summary>Creates a <see cref="GpuPlane" /> object that contains three specified points. Safely handles collinear or coincident points.</summary>
        /// <param name="point1">The first point defining the plane.</param>
        /// <param name="point2">The second point defining the plane.</param>
        /// <param name="point3">The third point defining the plane.</param>
        /// <returns>The plane containing the three points, or a zero-plane if the points are collinear.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuPlane CreateFromVertices(GpuFloat32Vector3 point1, GpuFloat32Vector3 point2, GpuFloat32Vector3 point3)
        {
            // Edge vectors
            float ux = point2.X - point1.X;
            float uy = point2.Y - point1.Y;
            float uz = point2.Z - point1.Z;

            float vx = point3.X - point1.X;
            float vy = point3.Y - point1.Y;
            float vz = point3.Z - point1.Z;

            // Cross product u x v
            float nx = uy * vz - uz * vy;
            float ny = uz * vx - ux * vz;
            float nz = ux * vy - uy * vx;

            // Normalize the normal safely
            float lengthSq = nx * nx + ny * ny + nz * nz;
            if (lengthSq < 1e-10f)
            {
                return new GpuPlane(0.0f, 0.0f, 0.0f, 0.0f);
            }

            float invLength = 1.0f / GpuFloat32.Sqrt(lengthSq);

            nx *= invLength;
            ny *= invLength;
            nz *= invLength;

            // D = -dot(normal, point1)
            float d = -(nx * point1.X + ny * point1.Y + nz * point1.Z);

            return new GpuPlane(nx, ny, nz, d);
        }

        /// <summary>Creates a new <see cref="GpuPlane" /> object whose normal vector is the source plane's normal vector normalized. Safely handles degenerate zero-length normals.</summary>
        /// <param name="value">The source plane.</param>
        /// <returns>The normalized plane, or a zero-plane if the normal is too close to zero.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuPlane Normalize(GpuPlane value)
        {
            float nx = value.Normal.X;
            float ny = value.Normal.Y;
            float nz = value.Normal.Z;

            float lengthSq = nx * nx + ny * ny + nz * nz;
            if (lengthSq < 1e-10f)
            {
                return new GpuPlane(0.0f, 0.0f, 0.0f, 0.0f);
            }

            float invLength = 1.0f / GpuFloat32.Sqrt(lengthSq);

            return new GpuPlane(
                nx * invLength,
                ny * invLength,
                nz * invLength,
                value.D * invLength
            );
        }

        // ---------------------------------------------------------
        // New Features: High-Performance Transformations
        // ---------------------------------------------------------

        /// <summary>Transforms a plane by a pre-computed inverse-transpose matrix. Recommended for GPU kernels to bypass expensive runtime matrix inversion.</summary>
        /// <param name="plane">The plane to transform.</param>
        /// <param name="inverseTranspose">The pre-computed inverse-transpose of the transformation matrix.</param>
        /// <returns>The transformed plane.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuPlane TransformInverseTranspose(GpuPlane plane, GpuMatrix4X4 inverseTranspose)
        {
            float nx = plane.Normal.X;
            float ny = plane.Normal.Y;
            float nz = plane.Normal.Z;
            float d = plane.D;

            return new GpuPlane(
                nx * inverseTranspose.M11 + ny * inverseTranspose.M21 + nz * inverseTranspose.M31 + d * inverseTranspose.M41,
                nx * inverseTranspose.M12 + ny * inverseTranspose.M22 + nz * inverseTranspose.M32 + d * inverseTranspose.M42,
                nx * inverseTranspose.M13 + ny * inverseTranspose.M23 + nz * inverseTranspose.M33 + d * inverseTranspose.M43,
                nx * inverseTranspose.M14 + ny * inverseTranspose.M24 + nz * inverseTranspose.M34 + d * inverseTranspose.M44
            );
        }

        /// <summary>Transforms this plane by a pre-computed inverse-transpose matrix. Recommended for GPU kernels to bypass expensive runtime matrix inversion.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuPlane TransformInverseTranspose(GpuMatrix4X4 inverseTranspose)
            => TransformInverseTranspose(this, inverseTranspose);

        // ---------------------------------------------------------
        // New Features: Spatial & Raytracing Utilities
        // ---------------------------------------------------------

        /// <summary>Returns the signed distance from this plane to a specified 3D point.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetSignedDistance(GpuFloat32Vector3 point)
            => DotCoordinate(this, point);

        /// <summary>Projects a specified 3D point onto this plane.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 ProjectPoint(GpuFloat32Vector3 point)
        {
            float dist = DotCoordinate(this, point);
            return new GpuFloat32Vector3(
                point.X - Normal.X * dist,
                point.Y - Normal.Y * dist,
                point.Z - Normal.Z * dist
            );
        }

        /// <summary>Classifies the relation of a point to this plane.</summary>
        /// <param name="point">The point to test.</param>
        /// <param name="epsilon">Numerical epsilon to tolerate floating point errors.</param>
        /// <returns>1 if the point lies in front of the plane, -1 if behind, and 0 if coplanar.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int ClassifyPoint(GpuFloat32Vector3 point, float epsilon = 1e-5f)
        {
            float distance = DotCoordinate(this, point);
            if (distance > epsilon) return 1;
            if (distance < -epsilon) return -1;
            return 0;
        }

        /// <summary>Calculates the intersection of a ray with this plane.</summary>
        /// <param name="rayStart">The starting point of the ray.</param>
        /// <param name="rayDir">The direction vector of the ray.</param>
        /// <param name="t">The computed distance along the ray to the intersection point.</param>
        /// <returns>True if the ray intersects the plane; false if they are parallel.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IntersectsRay(GpuFloat32Vector3 rayStart, GpuFloat32Vector3 rayDir, out float t)
        {
            float denom = DotNormal(this, rayDir);
            float absDenom = denom < 0f ? -denom : denom;

            // If denominator is extremely small, the ray is parallel to the plane
            if (absDenom < 1e-6f)
            {
                t = 0f;
                return false;
            }

            t = -(DotNormal(this, rayStart) + D) / denom;
            return true;
        }
        
        
        // ---------------------------------------------------------
        // Modifications: Robust Equality
        // ---------------------------------------------------------

        /// <summary>Returns a value that indicates whether this instance and another plane are nearly equal within a specified tolerance.</summary>
        /// <param name="other">The other plane.</param>
        /// <param name="tolerance">The maximum difference allowed between components.</param>
        /// <returns><see langword="true" /> if the planes are nearly equal; otherwise, <see langword="false" />.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(GpuPlane other, float tolerance)
        {
            return GpuFloat32.Abs(Normal.X - other.Normal.X) <= tolerance &&
                   GpuFloat32.Abs(Normal.Y - other.Normal.Y) <= tolerance &&
                   GpuFloat32.Abs(Normal.Z - other.Normal.Z) <= tolerance &&
                   GpuFloat32.Abs(D - other.D) <= tolerance;
        }

        // ---------------------------------------------------------
        // New Features: CSG & Normal Manipulation
        // ---------------------------------------------------------

        /// <summary>Reverses the direction of the plane.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuPlane operator -(GpuPlane plane) =>
            new GpuPlane(-plane.Normal.X, -plane.Normal.Y, -plane.Normal.Z, -plane.D);

        /// <summary>Returns a new plane with its normal and distance reversed.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuPlane Flip() => 
            new GpuPlane(-Normal.X, -Normal.Y, -Normal.Z, -D);

        // ---------------------------------------------------------
        // New Features: Spatial Culling & Intersection
        // ---------------------------------------------------------

        /// <summary>Tests for intersection between this plane and a bounding sphere.</summary>
        /// <param name="center">The center of the sphere.</param>
        /// <param name="radius">The radius of the sphere.</param>
        /// <returns>1 if the sphere is completely in front of the plane, -1 if completely behind, and 0 if intersecting.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int IntersectsSphere(GpuFloat32Vector3 center, float radius)
        {
            float distance = DotCoordinate(this, center);
            if (distance > radius) return 1;
            if (distance < -radius) return -1;
            return 0;
        }

        /// <summary>Tests for intersection between this plane and an Axis-Aligned Bounding Box (AABB).</summary>
        /// <param name="min">The minimum coordinates of the AABB.</param>
        /// <param name="max">The maximum coordinates of the AABB.</param>
        /// <returns>1 if the box is completely in front of the plane, -1 if completely behind, and 0 if intersecting.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int IntersectsAabb(GpuFloat32Vector3 min, GpuFloat32Vector3 max)
        {
            // Find the positive vertex (the corner furthest along the normal's direction)
            float pX = Normal.X >= 0.0f ? max.X : min.X;
            float pY = Normal.Y >= 0.0f ? max.Y : min.Y;
            float pZ = Normal.Z >= 0.0f ? max.Z : min.Z;

            // Find the negative vertex (the corner furthest opposite the normal's direction)
            float nX = Normal.X >= 0.0f ? min.X : max.X;
            float nY = Normal.Y >= 0.0f ? min.Y : max.Y;
            float nZ = Normal.Z >= 0.0f ? min.Z : max.Z;

            // Check if completely behind
            float distanceToP = Normal.X * pX + Normal.Y * pY + Normal.Z * pZ + D;
            if (distanceToP < 0.0f) return -1;

            // Check if completely in front
            float distanceToN = Normal.X * nX + Normal.Y * nY + Normal.Z * nZ + D;
            if (distanceToN > 0.0f) return 1;

            // Otherwise, the plane intersects the AABB
            return 0; 
        }

        /// <summary>Calculates the intersection of a line segment with this plane.</summary>
        /// <param name="start">The start point of the segment.</param>
        /// <param name="end">The end point of the segment.</param>
        /// <param name="t">The interpolation factor along the segment where intersection occurs ($t \in [0, 1]$).</param>
        /// <returns>True if the segment intersects the plane; otherwise, false.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IntersectsLineSegment(GpuFloat32Vector3 start, GpuFloat32Vector3 end, out float t)
        {
            float distStart = DotCoordinate(this, start);
            float distEnd = DotCoordinate(this, end);

            // If both points are on the same side of the plane, there is no intersection.
            if ((distStart > 0.0f && distEnd > 0.0f) || (distStart < 0.0f && distEnd < 0.0f))
            {
                t = 0.0f;
                return false;
            }

            float denom = distStart - distEnd;
            float absDenom = denom < 0f ? -denom : denom;

            if (absDenom < 1e-6f)
            {
                t = 0f;
                return false; // Segment is effectively parallel to the plane
            }

            t = distStart / denom;
            return true;
        }
    }
}