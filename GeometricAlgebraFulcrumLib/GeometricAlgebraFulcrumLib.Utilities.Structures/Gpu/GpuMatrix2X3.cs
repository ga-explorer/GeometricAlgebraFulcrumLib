using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu
{
    /// <summary>
    /// Represents a 2×3 affine transformation matrix (2 rows, 3 columns) stored in column‑major order.
    /// The matrix is used with column vectors: v' = M * v, where v = (x, y, 1)^T.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct GpuMatrix2X3 : IEquatable<GpuMatrix2X3>
    {
        internal const int RowCount = 2;
        internal const int ColumnCount = 3;
        internal const int ElementCount = 6;

        private const float InverseEpsilon = 2.938737E-39f;
        private const float RotationEpsilon = 1.7453292E-05f; // 0.1% of a degree

        // ---------- Static properties ----------

        /// <summary>Gets the multiplicative identity matrix.</summary>
        public static GpuMatrix2X3 Identity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuMatrix2X3(
                GpuFloat32Vector2.UnitX,
                GpuFloat32Vector2.UnitY,
                GpuFloat32Vector2.Zero
            );
        }

        // ---------- Fields (column‑major) ----------

        /// <summary>First column of the matrix: (M11, M21).</summary>
        public readonly GpuFloat32Vector2 Column0;

        /// <summary>Second column of the matrix: (M12, M22).</summary>
        public readonly GpuFloat32Vector2 Column1;

        /// <summary>Third column of the matrix: (M31, M32) = translation.</summary>
        public readonly GpuFloat32Vector2 Column2;

        // ---------- Element access properties ----------

        /// <summary>Element (0,0).</summary>
        public float M11 => Column0.X;

        /// <summary>Element (0,1).</summary>
        public float M12 => Column1.X;

        /// <summary>Element (0,2) = translation X.</summary>
        public float M13 => Column2.X;

        /// <summary>Element (1,0).</summary>
        public float M21 => Column0.Y;

        /// <summary>Element (1,1).</summary>
        public float M22 => Column1.Y;

        /// <summary>Element (1,2) = translation Y.</summary>
        public float M23 => Column2.Y;

        // Original naming kept for compatibility: M31 = translation X, M32 = translation Y.
        /// <summary>Translation X (element (0,2)).</summary>
        public float M31 => Column2.X;

        /// <summary>Translation Y (element (1,2)).</summary>
        public float M32 => Column2.Y;

        /// <summary>Gets the translation component.</summary>
        public GpuFloat32Vector2 Translation => Column2;

        /// <summary>Gets the first row (not stored, computed from columns).</summary>
        public GpuFloat32Vector2 Row0 => new GpuFloat32Vector2(M11, M12);

        /// <summary>Gets the second row (not stored, computed from columns).</summary>
        public GpuFloat32Vector2 Row1 => new GpuFloat32Vector2(M21, M22);

        /// <summary>Gets the element at the specified row and column.</summary>
        public float this[int row, int column]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => column switch
            {
                0 => Column0[row],
                1 => Column1[row],
                2 => Column2[row],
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
                    0 => Column0.X,
                    1 => Column0.Y,
                    2 => Column1.X,
                    3 => Column1.Y,
                    4 => Column2.X,
                    5 => Column2.Y,
                    _ => 0f // GPU‑safe fallback
                };
            }
        }

        // ---------- Constructors ----------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix2X3(GpuFloat32Vector2 col0, GpuFloat32Vector2 col1, GpuFloat32Vector2 col2)
        {
            Column0 = col0;
            Column1 = col1;
            Column2 = col2;
        }

        /// <summary>Constructs from the six elements in row‑major order.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix2X3(float m11, float m12, float m13,
                            float m21, float m22, float m23)
        {
            Column0 = new GpuFloat32Vector2(m11, m21);
            Column1 = new GpuFloat32Vector2(m12, m22);
            Column2 = new GpuFloat32Vector2(m13, m23);
        }

        // ---------- Factory methods ----------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 Create(float value)
        {
            return new GpuMatrix2X3(
                new GpuFloat32Vector2(value),
                new GpuFloat32Vector2(value),
                new GpuFloat32Vector2(value)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 Create(GpuFloat32Vector2 col0, GpuFloat32Vector2 col1, GpuFloat32Vector2 col2)
            => new GpuMatrix2X3(col0, col1, col2);

        /// <summary>Creates a translation matrix.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 CreateTranslation(GpuFloat32Vector2 position)
            => new GpuMatrix2X3(
                GpuFloat32Vector2.UnitX,
                GpuFloat32Vector2.UnitY,
                position
            );

        /// <summary>Creates a scaling matrix.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 CreateScale(GpuFloat32Vector2 scales)
            => new GpuMatrix2X3(
                new GpuFloat32Vector2(scales.X, 0f),
                new GpuFloat32Vector2(0f, scales.Y),
                GpuFloat32Vector2.Zero
            );

        /// <summary>Creates a rotation matrix (clockwise).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 CreateRotation(float radians)
        {
            (float s, float c) = GpuFloat32.SinCos(radians);
            return new GpuMatrix2X3(
                new GpuFloat32Vector2(c, -s),
                new GpuFloat32Vector2(s, c),
                GpuFloat32Vector2.Zero
            );
        }

        /// <summary>Creates a rotation matrix about a center point.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 CreateRotation(float radians, GpuFloat32Vector2 center)
        {
            (float s, float c) = GpuFloat32.SinCos(radians);
            float tx = center.X * (1f - c) + center.Y * s;
            float ty = center.Y * (1f - c) - center.X * s;
            return new GpuMatrix2X3(
                new GpuFloat32Vector2(c, -s),
                new GpuFloat32Vector2(s, c),
                new GpuFloat32Vector2(tx, ty)
            );
        }

        // ---------- Operators ----------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 operator +(GpuMatrix2X3 left, GpuMatrix2X3 right)
            => new GpuMatrix2X3(
                left.Column0 + right.Column0,
                left.Column1 + right.Column1,
                left.Column2 + right.Column2
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 operator -(GpuMatrix2X3 left, GpuMatrix2X3 right)
            => new GpuMatrix2X3(
                left.Column0 - right.Column0,
                left.Column1 - right.Column1,
                left.Column2 - right.Column2
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 operator -(GpuMatrix2X3 value)
            => new GpuMatrix2X3(-value.Column0, -value.Column1, -value.Column2);

        /// <summary>Matrix multiplication (composition).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 operator *(GpuMatrix2X3 left, GpuMatrix2X3 right)
        {
            // Extend to 3x3 homogeneous, multiply, take first two rows.
            float a1 = left.M11, b1 = left.M12, t1X = left.M13;
            float c1 = left.M21, d1 = left.M22, t1Y = left.M23;

            float a2 = right.M11, b2 = right.M12, t2X = right.M13;
            float c2 = right.M21, d2 = right.M22, t2Y = right.M23;

            return new GpuMatrix2X3(
                a1 * a2 + b1 * c2,
                a1 * b2 + b1 * d2,
                a1 * t2X + b1 * t2Y + t1X,
                c1 * a2 + d1 * c2,
                c1 * b2 + d1 * d2,
                c1 * t2X + d1 * t2Y + t1Y
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 operator *(GpuMatrix2X3 left, float right)
            => new GpuMatrix2X3(
                left.Column0 * right,
                left.Column1 * right,
                left.Column2 * right
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 operator *(float left, GpuMatrix2X3 right)
            => right * left;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(GpuMatrix2X3 left, GpuMatrix2X3 right)
            => left.Column0 == right.Column0 &&
               left.Column1 == right.Column1 &&
               left.Column2 == right.Column2;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(GpuMatrix2X3 left, GpuMatrix2X3 right)
            => !(left == right);

        // ---------- Static methods ----------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 Add(GpuMatrix2X3 left, GpuMatrix2X3 right) => left + right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 Subtract(GpuMatrix2X3 left, GpuMatrix2X3 right) => left - right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 Multiply(GpuMatrix2X3 left, GpuMatrix2X3 right) => left * right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 Multiply(GpuMatrix2X3 left, float right) => left * right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 Multiply(float left, GpuMatrix2X3 right) => left * right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 Negate(GpuMatrix2X3 value) => -value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryInvert(in GpuMatrix2X3 matrix, out GpuMatrix2X3 result)
        {
            float det = matrix.M11 * matrix.M22 - matrix.M21 * matrix.M12;
            if (GpuFloat32.Abs(det) < InverseEpsilon)
            {
                result = new GpuMatrix2X3(float.NaN, float.NaN, float.NaN, float.NaN, float.NaN, float.NaN);
                return false;
            }

            float invDet = 1f / det;
            result = new GpuMatrix2X3(
                matrix.M22 * invDet,
                -matrix.M12 * invDet,
                (matrix.M12 * matrix.M23 - matrix.M22 * matrix.M13) * invDet,
                -matrix.M21 * invDet,
                matrix.M11 * invDet,
                (matrix.M21 * matrix.M13 - matrix.M11 * matrix.M23) * invDet
            );
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuMatrix2X3 Lerp(GpuMatrix2X3 left, GpuMatrix2X3 right, float amount)
            => new GpuMatrix2X3(
                GpuFloat32Vector2.Lerp(left.Column0, right.Column0, amount),
                GpuFloat32Vector2.Lerp(left.Column1, right.Column1, amount),
                GpuFloat32Vector2.Lerp(left.Column2, right.Column2, amount)
            );

        /// <summary>Transforms a 2D column vector by this matrix (M * v).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 TransformPoint(GpuMatrix2X3 matrix, GpuFloat32Vector2 point)
        {
            return new GpuFloat32Vector2(
                matrix.M11 * point.X + matrix.M12 * point.Y + matrix.M13,
                matrix.M21 * point.X + matrix.M22 * point.Y + matrix.M23
            );
        }

        /// <summary>Transforms a 2D column vector by this matrix (M * v).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 TransformVector(GpuMatrix2X3 matrix, GpuFloat32Vector2 vector)
        {
            return new GpuFloat32Vector2(
                matrix.M11 * vector.X + matrix.M12 * vector.Y,
                matrix.M21 * vector.X + matrix.M22 * vector.Y
            );
        }

        // ---------- Instance methods ----------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 TransformPoint(GpuFloat32Vector2 point) => TransformPoint(this, point);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 TransformVector(GpuFloat32Vector2 vector) => TransformVector(this, vector);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix2X3 Add(GpuMatrix2X3 other) => this + other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix2X3 Subtract(GpuMatrix2X3 other) => this - other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix2X3 Multiply(GpuMatrix2X3 other) => this * other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix2X3 Multiply(float scalar) => this * scalar;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix2X3 Negate() => -this;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryInvert(out GpuMatrix2X3 result) => TryInvert(this, out result);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetDeterminant() => M11 * M22 - M12 * M21;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix2X3 Lerp(GpuMatrix2X3 other, float amount) => Lerp(this, other, amount);

        // ---------- Equality ----------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(GpuMatrix2X3 other)
            => Column0 == other.Column0 && Column1 == other.Column1 && Column2 == other.Column2;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override bool Equals([NotNullWhen(true)] object? obj)
            => obj is GpuMatrix2X3 other && Equals(other);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => HashCode.Combine(Column0, Column1, Column2);

        public override string ToString()
            => $"{{ {{M11:{M11} M12:{M12} M13:{M13}}} {{M21:{M21} M22:{M22} M23:{M23}}} }}";
    }
}