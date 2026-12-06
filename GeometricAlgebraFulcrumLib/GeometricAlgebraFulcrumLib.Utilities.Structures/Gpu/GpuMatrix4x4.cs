using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu
{
    /// <summary>Represents a 4×4 matrix stored in column‑major order.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct GpuMatrix4X4 : IEquatable<GpuMatrix4X4>, IFormattable
    {
        internal const int RowCount = 4;
        internal const int ColumnCount = 4;
        internal const int ElementCount = 16;

        // ---------- Static properties ----------

        public static GpuMatrix4X4 Identity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuMatrix4X4(
                GpuFloat32Vector4.UnitX,
                GpuFloat32Vector4.UnitY,
                GpuFloat32Vector4.UnitZ,
                GpuFloat32Vector4.UnitW
            );
        }

        public static GpuMatrix4X4 Zero
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => default;
        }

        // ---------- Fields (column‑major) ----------

        /// <summary>First column: (M11, M21, M31, M41).</summary>
        public readonly GpuFloat32Vector4 Column0;

        /// <summary>Second column: (M12, M22, M32, M42).</summary>
        public readonly GpuFloat32Vector4 Column1;

        /// <summary>Third column: (M13, M23, M33, M43).</summary>
        public readonly GpuFloat32Vector4 Column2;

        /// <summary>Fourth column: (M14, M24, M34, M44).</summary>
        public readonly GpuFloat32Vector4 Column3;

        public GpuFloat32Vector4 Row0 
            => new GpuFloat32Vector4(Column0.X, Column1.X, Column2.X, Column3.X);

        public GpuFloat32Vector4 Row1 
            => new GpuFloat32Vector4(Column0.Y, Column1.Y, Column2.Y, Column3.Y);

        public GpuFloat32Vector4 Row2 
            => new GpuFloat32Vector4(Column0.Z, Column1.Z, Column2.Z, Column3.Z);

        public GpuFloat32Vector4 Row3 
            => new GpuFloat32Vector4(Column0.W, Column1.W, Column2.W, Column3.W);

        // ---------- Element properties ----------

        public float M11 => Column0.X;
        public float M12 => Column1.X;
        public float M13 => Column2.X;
        public float M14 => Column3.X;

        public float M21 => Column0.Y;
        public float M22 => Column1.Y;
        public float M23 => Column2.Y;
        public float M24 => Column3.Y;

        public float M31 => Column0.Z;
        public float M32 => Column1.Z;
        public float M33 => Column2.Z;
        public float M34 => Column3.Z;

        public float M41 => Column0.W;
        public float M42 => Column1.W;
        public float M43 => Column2.W;
        public float M44 => Column3.W;

        /// <summary>Translation component (first three elements of the fourth column).</summary>
        public GpuFloat32Vector3 Translation => new GpuFloat32Vector3(Column3.X, Column3.Y, Column3.Z);

        /// <summary>Gets the element at the specified row and column.</summary>
        public float this[int row, int column]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => column switch
            {
                0 => Column0[row],
                1 => Column1[row],
                2 => Column2[row],
                3 => Column3[row],
                _ => 0f
            };
        }

        /// <summary>Gets the element at the specified linear index (column‑major order).</summary>
        public float this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                return index switch
                {
                    0  => Column0.X, 1  => Column1.X, 2  => Column2.X, 3  => Column3.X,
                    4  => Column0.Y, 5  => Column1.Y, 6  => Column2.Y, 7  => Column3.Y,
                    8  => Column0.Z, 9  => Column1.Z, 10 => Column2.Z, 11 => Column3.Z,
                    12 => Column0.W, 13 => Column1.W, 14 => Column2.W, 15 => Column3.W,
                    _ => 0f
                };
            }
        }

        // ---------- Constructors ----------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix4X4(float value)
        {
            Column0 = new GpuFloat32Vector4(value);
            Column1 = new GpuFloat32Vector4(value);
            Column2 = new GpuFloat32Vector4(value);
            Column3 = new GpuFloat32Vector4(value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix4X4(GpuFloat32Vector4 col0, GpuFloat32Vector4 col1, GpuFloat32Vector4 col2, GpuFloat32Vector4 col3)
        {
            Column0 = col0;
            Column1 = col1;
            Column2 = col2;
            Column3 = col3;
        }

        /// <summary>Constructs from 16 elements in row‑major order.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix4X4(
            float m11, float m12, float m13, float m14,
            float m21, float m22, float m23, float m24,
            float m31, float m32, float m33, float m34,
            float m41, float m42, float m43, float m44)
        {
            Column0 = new GpuFloat32Vector4(m11, m21, m31, m41);
            Column1 = new GpuFloat32Vector4(m12, m22, m32, m42);
            Column2 = new GpuFloat32Vector4(m13, m23, m33, m43);
            Column3 = new GpuFloat32Vector4(m14, m24, m34, m44);
        }

        // ---------- Factory methods ----------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 Create(float value)
            => new GpuMatrix4X4(
                new GpuFloat32Vector4(value),
                new GpuFloat32Vector4(value),
                new GpuFloat32Vector4(value),
                new GpuFloat32Vector4(value)
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 Create(GpuFloat32Vector4 col0, GpuFloat32Vector4 col1, GpuFloat32Vector4 col2, GpuFloat32Vector4 col3)
            => new GpuMatrix4X4(col0, col1, col2, col3);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 CreateScale(float x, float y, float z)
            => new GpuMatrix4X4(
                new GpuFloat32Vector4(x, 0, 0, 0),
                new GpuFloat32Vector4(0, y, 0, 0),
                new GpuFloat32Vector4(0, 0, z, 0),
                new GpuFloat32Vector4(0, 0, 0, 1)
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 CreateScale(GpuFloat32Vector3 scales)
            => CreateScale(scales.X, scales.Y, scales.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 CreateScale(float scale)
            => CreateScale(scale, scale, scale);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 CreateTranslation(float x, float y, float z)
            => new GpuMatrix4X4(
                GpuFloat32Vector4.UnitX,
                GpuFloat32Vector4.UnitY,
                GpuFloat32Vector4.UnitZ,
                new GpuFloat32Vector4(x, y, z, 1)
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 CreateTranslation(GpuFloat32Vector3 position)
            => CreateTranslation(position.X, position.Y, position.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 CreateRotationX(float radians)
        {
            (float s, float c) = float.SinCos(radians);
            return new GpuMatrix4X4(
                new GpuFloat32Vector4(1, 0, 0, 0),
                new GpuFloat32Vector4(0, c, -s, 0),
                new GpuFloat32Vector4(0, s, c, 0),
                GpuFloat32Vector4.UnitW
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 CreateRotationY(float radians)
        {
            (float s, float c) = float.SinCos(radians);
            return new GpuMatrix4X4(
                new GpuFloat32Vector4(c, 0, s, 0),
                new GpuFloat32Vector4(0, 1, 0, 0),
                new GpuFloat32Vector4(-s, 0, c, 0),
                GpuFloat32Vector4.UnitW
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 CreateRotationZ(float radians)
        {
            (float s, float c) = float.SinCos(radians);
            return new GpuMatrix4X4(
                new GpuFloat32Vector4(c, -s, 0, 0),
                new GpuFloat32Vector4(s, c, 0, 0),
                new GpuFloat32Vector4(0, 0, 1, 0),
                GpuFloat32Vector4.UnitW
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 CreateFromQuaternion(GpuQuaternion q)
        {
            float xx = q.X * q.X;
            float yy = q.Y * q.Y;
            float zz = q.Z * q.Z;
            float xy = q.X * q.Y;
            float xz = q.X * q.Z;
            float yz = q.Y * q.Z;
            float wx = q.W * q.X;
            float wy = q.W * q.Y;
            float wz = q.W * q.Z;

            return new GpuMatrix4X4(
                new GpuFloat32Vector4(1f - 2f * (yy + zz), 2f * (xy + wz), 2f * (xz - wy), 0),
                new GpuFloat32Vector4(2f * (xy - wz), 1f - 2f * (xx + zz), 2f * (yz + wx), 0),
                new GpuFloat32Vector4(2f * (xz + wy), 2f * (yz - wx), 1f - 2f * (xx + yy), 0),
                GpuFloat32Vector4.UnitW
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 CreateFromYawPitchRoll(float yaw, float pitch, float roll)
            => CreateFromQuaternion(GpuQuaternion.CreateFromYawPitchRoll(yaw, pitch, roll));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 CreateLookAt(GpuFloat32Vector3 eye, GpuFloat32Vector3 target, GpuFloat32Vector3 up)
        {
            GpuFloat32Vector3 z = (eye - target).Normalize();
            GpuFloat32Vector3 x = GpuFloat32Vector3.Cross(up, z).Normalize();
            GpuFloat32Vector3 y = GpuFloat32Vector3.Cross(z, x);

            return new GpuMatrix4X4(
                new GpuFloat32Vector4(x.X, y.X, z.X, 0),
                new GpuFloat32Vector4(x.Y, y.Y, z.Y, 0),
                new GpuFloat32Vector4(x.Z, y.Z, z.Z, 0),
                new GpuFloat32Vector4(-GpuFloat32Vector3.Dot(x, eye), -GpuFloat32Vector3.Dot(y, eye), -GpuFloat32Vector3.Dot(z, eye), 1)
            );
        }

        // ---------- Operators ----------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 operator +(GpuMatrix4X4 left, GpuMatrix4X4 right)
            => new GpuMatrix4X4(
                left.Column0 + right.Column0,
                left.Column1 + right.Column1,
                left.Column2 + right.Column2,
                left.Column3 + right.Column3
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 operator -(GpuMatrix4X4 left, GpuMatrix4X4 right)
            => new GpuMatrix4X4(
                left.Column0 - right.Column0,
                left.Column1 - right.Column1,
                left.Column2 - right.Column2,
                left.Column3 - right.Column3
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 operator -(GpuMatrix4X4 value)
            => new GpuMatrix4X4(-value.Column0, -value.Column1, -value.Column2, -value.Column3);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 operator *(GpuMatrix4X4 left, GpuMatrix4X4 right)
        {
            // Compute result columns: result_col_j = sum_k left_col_k * right[k,j]
            return new GpuMatrix4X4(
                left.Column0 * right.M11 + left.Column1 * right.M21 + left.Column2 * right.M31 + left.Column3 * right.M41,
                left.Column0 * right.M12 + left.Column1 * right.M22 + left.Column2 * right.M32 + left.Column3 * right.M42,
                left.Column0 * right.M13 + left.Column1 * right.M23 + left.Column2 * right.M33 + left.Column3 * right.M43,
                left.Column0 * right.M14 + left.Column1 * right.M24 + left.Column2 * right.M34 + left.Column3 * right.M44
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 operator *(GpuMatrix4X4 left, float right)
            => new GpuMatrix4X4(
                left.Column0 * right,
                left.Column1 * right,
                left.Column2 * right,
                left.Column3 * right
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 operator *(float left, GpuMatrix4X4 right)
            => right * left;

        /// <summary>Transforms a 4D column vector by the matrix (M * v).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator *(GpuMatrix4X4 matrix, GpuFloat32Vector4 vector)
            => Transform(matrix, vector);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(GpuMatrix4X4 left, GpuMatrix4X4 right)
            => left.Column0 == right.Column0 &&
               left.Column1 == right.Column1 &&
               left.Column2 == right.Column2 &&
               left.Column3 == right.Column3;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(GpuMatrix4X4 left, GpuMatrix4X4 right)
            => !(left == right);

        // ---------- Static methods ----------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 Add(GpuMatrix4X4 left, GpuMatrix4X4 right) => left + right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 Subtract(GpuMatrix4X4 left, GpuMatrix4X4 right) => left - right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 Multiply(GpuMatrix4X4 left, GpuMatrix4X4 right) => left * right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 Multiply(GpuMatrix4X4 left, float right) => left * right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 Multiply(float left, GpuMatrix4X4 right) => left * right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 Negate(GpuMatrix4X4 value) => -value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 Transpose(GpuMatrix4X4 matrix)
            => new GpuMatrix4X4(
                new GpuFloat32Vector4(matrix.M11, matrix.M12, matrix.M13, matrix.M14),
                new GpuFloat32Vector4(matrix.M21, matrix.M22, matrix.M23, matrix.M24),
                new GpuFloat32Vector4(matrix.M31, matrix.M32, matrix.M33, matrix.M34),
                new GpuFloat32Vector4(matrix.M41, matrix.M42, matrix.M43, matrix.M44)
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float GetDeterminant(GpuMatrix4X4 matrix)
        {
            float a = matrix.M11, b = matrix.M12, c = matrix.M13, d = matrix.M14;
            float e = matrix.M21, f = matrix.M22, g = matrix.M23, h = matrix.M24;
            float i = matrix.M31, j = matrix.M32, k = matrix.M33, l = matrix.M34;
            float m = matrix.M41, n = matrix.M42, o = matrix.M43, p = matrix.M44;

            float kpLo = k * p - l * o;
            float jpLn = j * p - l * n;
            float joKn = j * o - k * n;
            float ipLm = i * p - l * m;
            float ioKm = i * o - k * m;
            float inJm = i * n - j * m;

            return a * (f * kpLo - g * jpLn + h * joKn)
                 - b * (e * kpLo - g * ipLm + h * ioKm)
                 + c * (e * jpLn - f * ipLm + h * inJm)
                 - d * (e * joKn - f * ioKm + g * inJm);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Invert(GpuMatrix4X4 matrix, out GpuMatrix4X4 result)
        {
            float a = matrix.M11, b = matrix.M12, c = matrix.M13, d = matrix.M14;
            float e = matrix.M21, f = matrix.M22, g = matrix.M23, h = matrix.M24;
            float i = matrix.M31, j = matrix.M32, k = matrix.M33, l = matrix.M34;
            float m = matrix.M41, n = matrix.M42, o = matrix.M43, p = matrix.M44;

            float kpLo = k * p - l * o;
            float jpLn = j * p - l * n;
            float joKn = j * o - k * n;
            float ipLm = i * p - l * m;
            float ioKm = i * o - k * m;
            float inJm = i * n - j * m;

            float det = a * (f * kpLo - g * jpLn + h * joKn)
                      - b * (e * kpLo - g * ipLm + h * ioKm)
                      + c * (e * jpLn - f * ipLm + h * inJm)
                      - d * (e * joKn - f * ioKm + g * inJm);

            if (GpuFloat32.Abs(det) < 1e-6f)
            {
                result = new GpuMatrix4X4(float.NaN);
                return false;
            }

            float invDet = 1f / det;

            float a11 = +(f * kpLo - g * jpLn + h * joKn);
            float a12 = -(e * kpLo - g * ipLm + h * ioKm);
            float a13 = +(e * jpLn - f * ipLm + h * inJm);
            float a14 = -(e * joKn - f * ioKm + g * inJm);

            float gpHo = g * p - h * o;
            float fpHn = f * p - h * n;
            float foGn = f * o - g * n;
            float epHm = e * p - h * m;
            float eoGm = e * o - g * m;
            float enFm = e * n - f * m;

            float glHk = g * l - h * k;
            float flHj = f * l - h * j;
            float fkGj = f * k - g * j;
            float elHi = e * l - h * i;
            float ekGi = e * k - g * i;
            float ejFi = e * j - f * i;

            result = new GpuMatrix4X4(
                a11 * invDet,
                -(b * kpLo - c * jpLn + d * joKn) * invDet,
                +(b * gpHo - c * fpHn + d * foGn) * invDet,
                -(b * glHk - c * flHj + d * fkGj) * invDet,

                a12 * invDet,
                +(a * kpLo - c * ipLm + d * ioKm) * invDet,
                -(a * gpHo - c * epHm + d * eoGm) * invDet,
                +(a * glHk - c * elHi + d * ekGi) * invDet,

                a13 * invDet,
                -(a * jpLn - b * ipLm + d * inJm) * invDet,
                +(a * fpHn - b * epHm + d * enFm) * invDet,
                -(a * flHj - b * elHi + d * ejFi) * invDet,

                a14 * invDet,
                +(a * joKn - b * ioKm + c * inJm) * invDet,
                -(a * foGn - b * eoGm + c * enFm) * invDet,
                +(a * fkGj - b * ekGi + c * ejFi) * invDet
            );

            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix4X4 Lerp(GpuMatrix4X4 left, GpuMatrix4X4 right, float amount)
            => new GpuMatrix4X4(
                GpuFloat32Vector4.Lerp(left.Column0, right.Column0, amount),
                GpuFloat32Vector4.Lerp(left.Column1, right.Column1, amount),
                GpuFloat32Vector4.Lerp(left.Column2, right.Column2, amount),
                GpuFloat32Vector4.Lerp(left.Column3, right.Column3, amount)
            );

        /// <summary>Transforms a 4D column vector by the matrix (M * v).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Transform(GpuMatrix4X4 matrix, GpuFloat32Vector4 vector)
        {
            return new GpuFloat32Vector4(
                matrix.M11 * vector.X + matrix.M12 * vector.Y + matrix.M13 * vector.Z + matrix.M14 * vector.W,
                matrix.M21 * vector.X + matrix.M22 * vector.Y + matrix.M23 * vector.Z + matrix.M24 * vector.W,
                matrix.M31 * vector.X + matrix.M32 * vector.Y + matrix.M33 * vector.Z + matrix.M34 * vector.W,
                matrix.M41 * vector.X + matrix.M42 * vector.Y + matrix.M43 * vector.Z + matrix.M44 * vector.W
            );
        }

        /// <summary>Transforms a 3D point (w=1) with perspective division.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 TransformPoint(GpuMatrix4X4 matrix, GpuFloat32Vector3 point)
        {
            float x = matrix.M11 * point.X + matrix.M12 * point.Y + matrix.M13 * point.Z + matrix.M14;
            float y = matrix.M21 * point.X + matrix.M22 * point.Y + matrix.M23 * point.Z + matrix.M24;
            float z = matrix.M31 * point.X + matrix.M32 * point.Y + matrix.M33 * point.Z + matrix.M34;
            float w = matrix.M41 * point.X + matrix.M42 * point.Y + matrix.M43 * point.Z + matrix.M44;

            if (GpuFloat32.Abs(w - 1f) > 1e-7f && GpuFloat32.Abs(w) > 1e-30f)
            {
                float invW = 1f / w;
                return new GpuFloat32Vector3(x * invW, y * invW, z * invW);
            }
            return new GpuFloat32Vector3(x, y, z);
        }

        /// <summary>Transforms a 3D direction vector (ignores translation).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 TransformVector(GpuMatrix4X4 matrix, GpuFloat32Vector3 direction)
        {
            return new GpuFloat32Vector3(
                matrix.M11 * direction.X + matrix.M12 * direction.Y + matrix.M13 * direction.Z,
                matrix.M21 * direction.X + matrix.M22 * direction.Y + matrix.M23 * direction.Z,
                matrix.M31 * direction.X + matrix.M32 * direction.Y + matrix.M33 * direction.Z
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuPlane TransformPlane(GpuMatrix4X4 matrix, GpuPlane plane)
        {
            // For column‑vector: n' = (M^{-1})^T * n
            // We compute the inverse‑transpose directly.
            if (!Invert(matrix, out GpuMatrix4X4 inv))
                return new GpuPlane(0, 0, 0, 0); // fallback

            GpuMatrix4X4 invT = Transpose(inv);
            float nx = plane.Normal.X;
            float ny = plane.Normal.Y;
            float nz = plane.Normal.Z;
            float d = plane.D;

            return new GpuPlane(
                nx * invT.M11 + ny * invT.M12 + nz * invT.M13 + d * invT.M14,
                nx * invT.M21 + ny * invT.M22 + nz * invT.M23 + d * invT.M24,
                nx * invT.M31 + ny * invT.M32 + nz * invT.M33 + d * invT.M34,
                nx * invT.M41 + ny * invT.M42 + nz * invT.M43 + d * invT.M44
            );
        }

        // ---------- Instance methods ----------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Transform(GpuFloat32Vector4 vector) => Transform(this, vector);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 TransformPoint(GpuFloat32Vector3 point) => TransformPoint(this, point);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 TransformVector(GpuFloat32Vector3 direction) => TransformVector(this, direction);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuPlane TransformPlane(GpuPlane plane) => TransformPlane(this, plane);
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix4X4 Add(GpuMatrix4X4 other) => this + other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix4X4 Subtract(GpuMatrix4X4 other) => this - other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix4X4 Multiply(GpuMatrix4X4 other) => this * other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix4X4 Multiply(float scalar) => this * scalar;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix4X4 Negate() => -this;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix4X4 Transpose() => Transpose(this);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetDeterminant() => GetDeterminant(this);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Invert(out GpuMatrix4X4 result) => Invert(this, out result);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix4X4 Lerp(GpuMatrix4X4 other, float amount) => Lerp(this, other, amount);

        // ---------- Equality ----------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(GpuMatrix4X4 other)
            => Column0 == other.Column0 &&
               Column1 == other.Column1 &&
               Column2 == other.Column2 &&
               Column3 == other.Column3;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override bool Equals([NotNullWhen(true)] object? obj)
            => obj is GpuMatrix4X4 other && Equals(other);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => HashCode.Combine(Column0, Column1, Column2, Column3);

        public override string ToString() => ToString("G", CultureInfo.CurrentCulture);

        public string ToString([StringSyntax(StringSyntaxAttribute.NumericFormat)] string? format)
            => ToString(format, CultureInfo.CurrentCulture);

        public string ToString([StringSyntax(StringSyntaxAttribute.NumericFormat)] string? format, IFormatProvider? formatProvider)
        {
            string sep = NumberFormatInfo.GetInstance(formatProvider).NumberGroupSeparator;
            return $"{{ {{M11:{M11.ToString(format, formatProvider)}{sep} M12:{M12.ToString(format, formatProvider)}{sep} M13:{M13.ToString(format, formatProvider)}{sep} M14:{M14.ToString(format, formatProvider)}}} " +
                   $"{{M21:{M21.ToString(format, formatProvider)}{sep} M22:{M22.ToString(format, formatProvider)}{sep} M23:{M23.ToString(format, formatProvider)}{sep} M24:{M24.ToString(format, formatProvider)}}} " +
                   $"{{M31:{M31.ToString(format, formatProvider)}{sep} M32:{M32.ToString(format, formatProvider)}{sep} M33:{M33.ToString(format, formatProvider)}{sep} M34:{M34.ToString(format, formatProvider)}}} " +
                   $"{{M41:{M41.ToString(format, formatProvider)}{sep} M42:{M42.ToString(format, formatProvider)}{sep} M43:{M43.ToString(format, formatProvider)}{sep} M44:{M44.ToString(format, formatProvider)}}} }}";
        }
    }
}