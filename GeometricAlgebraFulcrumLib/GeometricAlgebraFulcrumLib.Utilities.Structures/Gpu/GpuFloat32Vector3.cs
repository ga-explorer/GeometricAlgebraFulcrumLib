using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu
{
    /// <summary>Represents a vector with three single-precision floating-point values.</summary>
    [StructLayout(LayoutKind.Sequential)]
    [method: MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly struct GpuFloat32Vector3(float x, float y, float z) :
        IEquatable<GpuFloat32Vector3>,
        IFormattable
    {
        internal const int Alignment = 4;   // 12 bytes total, 4-byte float alignment
        internal const int ElementCount = 3;

        // ------------------------------------------------------------------------
        // Static properties
        // ------------------------------------------------------------------------

        /// <summary>Gets a vector where all bits are set to <c>1</c>.</summary>
        public static GpuFloat32Vector3 AllBitsSet
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(GpuFloat32.AllBitsSet());
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.E" />.</summary>
        public static GpuFloat32Vector3 E
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(float.E);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.Epsilon" />.</summary>
        public static GpuFloat32Vector3 Epsilon
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(float.Epsilon);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.NaN" />.</summary>
        public static GpuFloat32Vector3 NaN
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(float.NaN);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.NegativeInfinity" />.</summary>
        public static GpuFloat32Vector3 NegativeInfinity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(float.NegativeInfinity);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.NegativeZero" />.</summary>
        public static GpuFloat32Vector3 NegativeZero
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(float.NegativeZero);
        }

        /// <summary>Gets a vector whose elements are equal to one.</summary>
        public static GpuFloat32Vector3 One
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(1f);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.Pi" />.</summary>
        public static GpuFloat32Vector3 Pi
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(float.Pi);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.PositiveInfinity" />.</summary>
        public static GpuFloat32Vector3 PositiveInfinity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(float.PositiveInfinity);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.Tau" />.</summary>
        public static GpuFloat32Vector3 Tau
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(float.Tau);
        }

        /// <summary>Gets the vector (1,0,0).</summary>
        public static GpuFloat32Vector3 UnitX
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(1.0f, 0.0f, 0.0f);
        }

        /// <summary>Gets the vector (0,1,0).</summary>
        public static GpuFloat32Vector3 UnitY
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(0.0f, 1.0f, 0.0f);
        }

        /// <summary>Gets the vector (0,0,1).</summary>
        public static GpuFloat32Vector3 UnitZ
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(0.0f, 0.0f, 1.0f);
        }

        /// <summary>Gets a vector whose elements are equal to zero.</summary>
        public static GpuFloat32Vector3 Zero
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => default;
        }

        // ------------------------------------------------------------------------
        // Static factory methods
        // ------------------------------------------------------------------------

        /// <summary>Creates a new <see cref="GpuFloat32Vector3" /> object whose three elements have the same value.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Create(float value) => new GpuFloat32Vector3(value);

        /// <summary>Creates a new <see cref="GpuFloat32Vector3" /> object from the specified <see cref="GpuFloat32Vector2" /> object and a Z component.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Create(GpuFloat32Vector2 vector, float z) => new GpuFloat32Vector3(vector.X, vector.Y, z);

        /// <summary>Creates a vector whose elements have the specified values.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Create(float x, float y, float z) => new GpuFloat32Vector3(x, y, z);

        /// <summary>Constructs a vector from the given <see cref="ReadOnlySpan{Single}" />. The span must contain at least 3 elements.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Create(ReadOnlySpan<float> values) => new GpuFloat32Vector3(values[0], values[1], values[2]);

        /// <summary>Creates a vector with <see cref="X" /> initialized to the specified value and the remaining elements initialized to zero.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 CreateX(float x) => new GpuFloat32Vector3(x, 0, 0);

        /// <summary>Creates a vector with <see cref="Y" /> initialized to the specified value and the remaining elements initialized to zero.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 CreateY(float y) => new GpuFloat32Vector3(0, y, 0);

        /// <summary>Creates a vector with <see cref="Z" /> initialized to the specified value and the remaining elements initialized to zero.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 CreateZ(float z) => new GpuFloat32Vector3(0, 0, z);

        // ------------------------------------------------------------------------
        // Static methods
        // ------------------------------------------------------------------------

        // --- Arithmetic ---

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Sum(GpuFloat32Vector3 value) => value.X + value.Y + value.Z;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Add(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuFloat32Vector3(left.X + right.X, left.Y + right.Y, left.Z + right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Subtract(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuFloat32Vector3(left.X - right.X, left.Y - right.Y, left.Z - right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Multiply(GpuFloat32Vector3 vector1, GpuFloat32Vector3 vector2) =>
            new GpuFloat32Vector3(vector1.X * vector2.X, vector1.Y * vector2.Y, vector1.Z * vector2.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Multiply(GpuFloat32Vector3 vector, float value) =>
            new GpuFloat32Vector3(vector.X * value, vector.Y * value, vector.Z * value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Multiply(float value, GpuFloat32Vector3 vector) =>
            new GpuFloat32Vector3(value * vector.X, value * vector.Y, value * vector.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 MultiplyAdd(GpuFloat32Vector3 a, GpuFloat32Vector3 b, GpuFloat32Vector3 c) =>
            new GpuFloat32Vector3(
                GpuFloat32.FusedMultiplyAdd(a.X, b.X, c.X),
                GpuFloat32.FusedMultiplyAdd(a.Y, b.Y, c.Y),
                GpuFloat32.FusedMultiplyAdd(a.Z, b.Z, c.Z)
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Divide(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuFloat32Vector3(left.X / right.X, left.Y / right.Y, left.Z / right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Divide(GpuFloat32Vector3 left, float divisor) =>
            new GpuFloat32Vector3(left.X / divisor, left.Y / divisor, left.Z / divisor);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Negate(GpuFloat32Vector3 value) =>
            new GpuFloat32Vector3(-value.X, -value.Y, -value.Z);

        // --- Math functions ---

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Abs(GpuFloat32Vector3 value) =>
            new GpuFloat32Vector3(GpuFloat32.Abs(value.X), GpuFloat32.Abs(value.Y), GpuFloat32.Abs(value.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Clamp(GpuFloat32Vector3 value1, GpuFloat32Vector3 min, GpuFloat32Vector3 max) =>
            new GpuFloat32Vector3(
                GpuFloat32.Clamp(value1.X, min.X, max.X),
                GpuFloat32.Clamp(value1.Y, min.Y, max.Y),
                GpuFloat32.Clamp(value1.Z, min.Z, max.Z)
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 CopySign(GpuFloat32Vector3 value, GpuFloat32Vector3 sign) =>
            new GpuFloat32Vector3(GpuFloat32.CopySign(value.X, sign.X), GpuFloat32.CopySign(value.Y, sign.Y), GpuFloat32.CopySign(value.Z, sign.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Hypot(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuFloat32Vector3(GpuFloat32.Hypot(left.X, right.X), GpuFloat32.Hypot(left.Y, right.Y), GpuFloat32.Hypot(left.Z, right.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 DegreesToRadians(GpuFloat32Vector3 vector) =>
            new GpuFloat32Vector3(GpuFloat32.DegreesToRadians(vector.X), GpuFloat32.DegreesToRadians(vector.Y), GpuFloat32.DegreesToRadians(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 RadiansToDegrees(GpuFloat32Vector3 vector) =>
            new GpuFloat32Vector3(GpuFloat32.RadiansToDegrees(vector.X), GpuFloat32.RadiansToDegrees(vector.Y), GpuFloat32.RadiansToDegrees(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Cos(GpuFloat32Vector3 vector) =>
            new GpuFloat32Vector3(GpuFloat32.Cos(vector.X), GpuFloat32.Cos(vector.Y), GpuFloat32.Cos(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Sin(GpuFloat32Vector3 vector) =>
            new GpuFloat32Vector3(GpuFloat32.Sin(vector.X), GpuFloat32.Sin(vector.Y), GpuFloat32.Sin(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Exp(GpuFloat32Vector3 vector) =>
            new GpuFloat32Vector3(GpuFloat32.Exp(vector.X), GpuFloat32.Exp(vector.Y), GpuFloat32.Exp(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Log(GpuFloat32Vector3 vector) =>
            new GpuFloat32Vector3(GpuFloat32.Log(vector.X), GpuFloat32.Log(vector.Y), GpuFloat32.Log(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Log2(GpuFloat32Vector3 vector) =>
            new GpuFloat32Vector3(GpuFloat32.Log2(vector.X), GpuFloat32.Log2(vector.Y), GpuFloat32.Log2(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 SquareRoot(GpuFloat32Vector3 vector) =>
            new GpuFloat32Vector3(GpuFloat32.SquareRoot(vector.X), GpuFloat32.SquareRoot(vector.Y), GpuFloat32.SquareRoot(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Round(GpuFloat32Vector3 vector) =>
            new GpuFloat32Vector3(GpuFloat32.Round(vector.X), GpuFloat32.Round(vector.Y), GpuFloat32.Round(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Round(GpuFloat32Vector3 vector, MidpointRounding mode) =>
            new GpuFloat32Vector3(MathF.Round(vector.X, mode), MathF.Round(vector.Y, mode), MathF.Round(vector.Z, mode));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Lerp(GpuFloat32Vector3 value1, GpuFloat32Vector3 value2, float amount) =>
            new GpuFloat32Vector3(
                GpuFloat32.Lerp(value1.X, value2.X, amount),
                GpuFloat32.Lerp(value1.Y, value2.Y, amount),
                GpuFloat32.Lerp(value1.Z, value2.Z, amount)
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Lerp(GpuFloat32Vector3 value1, GpuFloat32Vector3 value2, GpuFloat32Vector3 amount) =>
            new GpuFloat32Vector3(
                GpuFloat32.Lerp(value1.X, value2.X, amount.X),
                GpuFloat32.Lerp(value1.Y, value2.Y, amount.Y),
                GpuFloat32.Lerp(value1.Z, value2.Z, amount.Z)
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 InverseLerp(GpuFloat32Vector3 start, GpuFloat32Vector3 end, GpuFloat32Vector3 value) =>
            new GpuFloat32Vector3(
                GpuFloat32.InverseLerp(start.X, end.X, value.X),
                GpuFloat32.InverseLerp(start.Y, end.Y, value.Y),
                GpuFloat32.InverseLerp(start.Z, end.Z, value.Z)
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Barycentric(GpuFloat32Vector3 value1, GpuFloat32Vector3 value2, GpuFloat32Vector3 value3, float amount1, float amount2) =>
            new GpuFloat32Vector3(
                GpuFloat32.Barycentric(value1.X, value2.X, value3.X, amount1, amount2),
                GpuFloat32.Barycentric(value1.Y, value2.Y, value3.Y, amount1, amount2),
                GpuFloat32.Barycentric(value1.Z, value2.Z, value3.Z, amount1, amount2)
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 SmoothStep(GpuFloat32Vector3 min, GpuFloat32Vector3 max, GpuFloat32Vector3 amount) =>
            new GpuFloat32Vector3(
                GpuFloat32.SmoothStep(min.X, max.X, amount.X),
                GpuFloat32.SmoothStep(min.Y, max.Y, amount.Y),
                GpuFloat32.SmoothStep(min.Z, max.Z, amount.Z)
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Max(GpuFloat32Vector3 value1, GpuFloat32Vector3 value2) =>
            new GpuFloat32Vector3(GpuFloat32.Max(value1.X, value2.X), GpuFloat32.Max(value1.Y, value2.Y), GpuFloat32.Max(value1.Z, value2.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 MaxMagnitude(GpuFloat32Vector3 value1, GpuFloat32Vector3 value2) =>
            new GpuFloat32Vector3(GpuFloat32.MaxMagnitude(value1.X, value2.X), GpuFloat32.MaxMagnitude(value1.Y, value2.Y), GpuFloat32.MaxMagnitude(value1.Z, value2.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Min(GpuFloat32Vector3 value1, GpuFloat32Vector3 value2) =>
            new GpuFloat32Vector3(GpuFloat32.Min(value1.X, value2.X), GpuFloat32.Min(value1.Y, value2.Y), GpuFloat32.Min(value1.Z, value2.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 MinMagnitude(GpuFloat32Vector3 value1, GpuFloat32Vector3 value2) =>
            new GpuFloat32Vector3(GpuFloat32.MinMagnitude(value1.X, value2.X), GpuFloat32.MinMagnitude(value1.Y, value2.Y), GpuFloat32.MinMagnitude(value1.Z, value2.Z));

        // --- Vector operations ---

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Dot(GpuFloat32Vector3 vector1, GpuFloat32Vector3 vector2) =>
            vector1.X * vector2.X + vector1.Y * vector2.Y + vector1.Z * vector2.Z;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Cross(GpuFloat32Vector3 vector1, GpuFloat32Vector3 vector2) =>
            new GpuFloat32Vector3(
                vector1.Y * vector2.Z - vector1.Z * vector2.Y,
                vector1.Z * vector2.X - vector1.X * vector2.Z,
                vector1.X * vector2.Y - vector1.Y * vector2.X
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Distance(GpuFloat32Vector3 value1, GpuFloat32Vector3 value2)
        {
            float dx = value2.X - value1.X;
            float dy = value2.Y - value1.Y;
            float dz = value2.Z - value1.Z;
            return GpuFloat32.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float DistanceSquared(GpuFloat32Vector3 value1, GpuFloat32Vector3 value2)
        {
            float dx = value2.X - value1.X;
            float dy = value2.Y - value1.Y;
            float dz = value2.Z - value1.Z;
            return dx * dx + dy * dy + dz * dz;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Normalize(GpuFloat32Vector3 vector)
        {
            float sqLen = vector.LengthSquared();
            return GpuFloat32.IsZero(sqLen) ? Zero : vector / GpuFloat32.Sqrt(sqLen);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Normalize(GpuFloat32Vector3 vector, float tolerance)
        {
            float sqLen = vector.LengthSquared();
            return sqLen <= tolerance ? Zero : vector / GpuFloat32.Sqrt(sqLen);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Reflect(GpuFloat32Vector3 vector, GpuFloat32Vector3 normal)
        {
            float dot = vector.X * normal.X + vector.Y * normal.Y + vector.Z * normal.Z;
            float tempX = normal.X * dot * 2f;
            float tempY = normal.Y * dot * 2f;
            float tempZ = normal.Z * dot * 2f;
            return new GpuFloat32Vector3(vector.X - tempX, vector.Y - tempY, vector.Z - tempZ);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 RotateX(GpuFloat32Vector3 p, float angleRad)
        {
            float c = GpuFloat32.Cos(angleRad);
            float s = GpuFloat32.Sin(angleRad);
            return new GpuFloat32Vector3(p.X, c * p.Y - s * p.Z, s * p.Y + c * p.Z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 RotateY(GpuFloat32Vector3 p, float angleRad)
        {
            float c = GpuFloat32.Cos(angleRad);
            float s = GpuFloat32.Sin(angleRad);
            return new GpuFloat32Vector3(c * p.X + s * p.Z, p.Y, -s * p.X + c * p.Z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 RotateZ(GpuFloat32Vector3 p, float angleRad)
        {
            float c = GpuFloat32.Cos(angleRad);
            float s = GpuFloat32.Sin(angleRad);
            return new GpuFloat32Vector3(c * p.X - s * p.Y, s * p.X + c * p.Y, p.Z);
        }

        // --- Comparisons and predicates (returning GpuBoolVector3) ---

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector3 Equals(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuBoolVector3(left.X == right.X, left.Y == right.Y, left.Z == right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector3 MoreThan(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuBoolVector3(GpuFloat32.IsMoreThan(left.X, right.X), GpuFloat32.IsMoreThan(left.Y, right.Y), GpuFloat32.IsMoreThan(left.Z, right.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector3 EqualOrMoreThan(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuBoolVector3(GpuFloat32.IsEqualOrMoreThan(left.X, right.X), GpuFloat32.IsEqualOrMoreThan(left.Y, right.Y), GpuFloat32.IsEqualOrMoreThan(left.Z, right.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector3 LessThan(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuBoolVector3(GpuFloat32.IsLessThan(left.X, right.X), GpuFloat32.IsLessThan(left.Y, right.Y), GpuFloat32.IsLessThan(left.Z, right.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector3 EqualOrLessThan(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuBoolVector3(GpuFloat32.IsEqualOrLessThan(left.X, right.X), GpuFloat32.IsEqualOrLessThan(left.Y, right.Y), GpuFloat32.IsEqualOrLessThan(left.Z, right.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector3 IsInteger(GpuFloat32Vector3 vector) =>
            new GpuBoolVector3(GpuFloat32.IsInteger(vector.X), GpuFloat32.IsInteger(vector.Y), GpuFloat32.IsInteger(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector3 IsEvenInteger(GpuFloat32Vector3 vector) =>
            new GpuBoolVector3(GpuFloat32.IsEvenInteger(vector.X), GpuFloat32.IsEvenInteger(vector.Y), GpuFloat32.IsEvenInteger(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector3 IsOddInteger(GpuFloat32Vector3 vector) =>
            new GpuBoolVector3(GpuFloat32.IsOddInteger(vector.X), GpuFloat32.IsOddInteger(vector.Y), GpuFloat32.IsOddInteger(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector3 IsFinite(GpuFloat32Vector3 vector) =>
            new GpuBoolVector3(GpuFloat32.IsFinite(vector.X), GpuFloat32.IsFinite(vector.Y), GpuFloat32.IsFinite(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector3 IsInfinity(GpuFloat32Vector3 vector) =>
            new GpuBoolVector3(GpuFloat32.IsInfinity(vector.X), GpuFloat32.IsInfinity(vector.Y), GpuFloat32.IsInfinity(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector3 IsNaN(GpuFloat32Vector3 vector) =>
            new GpuBoolVector3(GpuFloat32.IsNaN(vector.X), GpuFloat32.IsNaN(vector.Y), GpuFloat32.IsNaN(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector3 IsNegative(GpuFloat32Vector3 vector) =>
            new GpuBoolVector3(GpuFloat32.IsNegative(vector.X), GpuFloat32.IsNegative(vector.Y), GpuFloat32.IsNegative(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector3 IsPositive(GpuFloat32Vector3 vector) =>
            new GpuBoolVector3(GpuFloat32.IsPositive(vector.X), GpuFloat32.IsPositive(vector.Y), GpuFloat32.IsPositive(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector3 IsNegativeInfinity(GpuFloat32Vector3 vector) =>
            new GpuBoolVector3(GpuFloat32.IsNegativeInfinity(vector.X), GpuFloat32.IsNegativeInfinity(vector.Y), GpuFloat32.IsNegativeInfinity(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector3 IsPositiveInfinity(GpuFloat32Vector3 vector) =>
            new GpuBoolVector3(GpuFloat32.IsPositiveInfinity(vector.X), GpuFloat32.IsPositiveInfinity(vector.Y), GpuFloat32.IsPositiveInfinity(vector.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector3 IsZero(GpuFloat32Vector3 vector) =>
            new GpuBoolVector3(GpuFloat32.IsZero(vector.X), GpuFloat32.IsZero(vector.Y), GpuFloat32.IsZero(vector.Z));

        // --- Reductions (returning bool) ---

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool All(GpuFloat32Vector3 vector, float value) =>
            vector.X == value & vector.Y == value & vector.Z == value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Any(GpuFloat32Vector3 vector, float value) =>
            vector.X == value | vector.Y == value | vector.Z == value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool None(GpuFloat32Vector3 vector, float value) =>
            vector.X != value & vector.Y != value & vector.Z != value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AllEquals(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            left.X == right.X & left.Y == right.Y & left.Z == right.Z;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AnyEquals(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            left.X == right.X | left.Y == right.Y | left.Z == right.Z;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AllMoreThan(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            GpuFloat32.IsMoreThan(left.X, right.X) & GpuFloat32.IsMoreThan(left.Y, right.Y) & GpuFloat32.IsMoreThan(left.Z, right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AnyMoreThan(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            GpuFloat32.IsMoreThan(left.X, right.X) | GpuFloat32.IsMoreThan(left.Y, right.Y) | GpuFloat32.IsMoreThan(left.Z, right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AllEqualOrMoreThan(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            GpuFloat32.IsEqualOrMoreThan(left.X, right.X) & GpuFloat32.IsEqualOrMoreThan(left.Y, right.Y) & GpuFloat32.IsEqualOrMoreThan(left.Z, right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AnyEqualOrMoreThan(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            GpuFloat32.IsEqualOrMoreThan(left.X, right.X) | GpuFloat32.IsEqualOrMoreThan(left.Y, right.Y) | GpuFloat32.IsEqualOrMoreThan(left.Z, right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AllLessThan(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            GpuFloat32.IsLessThan(left.X, right.X) & GpuFloat32.IsLessThan(left.Y, right.Y) & GpuFloat32.IsLessThan(left.Z, right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AnyLessThan(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            GpuFloat32.IsLessThan(left.X, right.X) | GpuFloat32.IsLessThan(left.Y, right.Y) | GpuFloat32.IsLessThan(left.Z, right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AllEqualOrLessThan(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            GpuFloat32.IsEqualOrLessThan(left.X, right.X) & GpuFloat32.IsEqualOrLessThan(left.Y, right.Y) & GpuFloat32.IsEqualOrLessThan(left.Z, right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AnyEqualOrLessThan(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            GpuFloat32.IsEqualOrLessThan(left.X, right.X) | GpuFloat32.IsEqualOrLessThan(left.Y, right.Y) | GpuFloat32.IsEqualOrLessThan(left.Z, right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsNormalized(GpuFloat32Vector3 vector) =>
            GpuFloat32.IsZero(vector.LengthSquared() - 1f);

        // --- Bitwise operations ---

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 BitwiseAnd(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuFloat32Vector3(GpuFloat32.BitwiseAnd(left.X, right.X), GpuFloat32.BitwiseAnd(left.Y, right.Y), GpuFloat32.BitwiseAnd(left.Z, right.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 BitwiseOr(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuFloat32Vector3(GpuFloat32.BitwiseOr(left.X, right.X), GpuFloat32.BitwiseOr(left.Y, right.Y), GpuFloat32.BitwiseOr(left.Z, right.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 BitwiseAndNot(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuFloat32Vector3(GpuFloat32.BitwiseAndNot(left.X, right.X), GpuFloat32.BitwiseAndNot(left.Y, right.Y), GpuFloat32.BitwiseAndNot(left.Z, right.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 OnesComplement(GpuFloat32Vector3 vector) =>
            new GpuFloat32Vector3(GpuFloat32.OnesComplement(vector.X), GpuFloat32.OnesComplement(vector.Y), GpuFloat32.OnesComplement(vector.Z));

        // --- Utilities ---

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int IndexOf(GpuFloat32Vector3 vector, float value)
        {
            if (vector.X == value) return 0;
            if (vector.Y == value) return 1;
            if (vector.Z == value) return 2;
            return -1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int LastIndexOf(GpuFloat32Vector3 vector, float value)
        {
            if (vector.Z == value) return 2;
            if (vector.Y == value) return 1;
            if (vector.X == value) return 0;
            return -1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Shuffle(GpuFloat32Vector3 vector, byte xIndex, byte yIndex, byte zIndex) =>
            new GpuFloat32Vector3(vector[xIndex], vector[yIndex], vector[zIndex]);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static (GpuFloat32Vector3 Cos, GpuFloat32Vector3 Sin) CosSin(GpuFloat32Vector3 vector) =>
            (Cos(vector), Sin(vector));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static (GpuFloat32Vector3 Sin, GpuFloat32Vector3 Cos) SinCos(GpuFloat32Vector3 vector) =>
            (Sin(vector), Cos(vector));

        // ------------------------------------------------------------------------
        // Operators
        // ------------------------------------------------------------------------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator +(GpuFloat32Vector3 value) =>
            new GpuFloat32Vector3(value.X, value.Y, value.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator -(GpuFloat32Vector3 value) =>
            new GpuFloat32Vector3(-value.X, -value.Y, -value.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator +(GpuFloat32Vector3 left, float right) =>
            new GpuFloat32Vector3(left.X + right, left.Y + right, left.Z + right);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator +(float left, GpuFloat32Vector3 right) =>
            new GpuFloat32Vector3(left + right.X, left + right.Y, left + right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator +(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuFloat32Vector3(left.X + right.X, left.Y + right.Y, left.Z + right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator -(GpuFloat32Vector3 left, float right) =>
            new GpuFloat32Vector3(left.X - right, left.Y - right, left.Z - right);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator -(float left, GpuFloat32Vector3 right) =>
            new GpuFloat32Vector3(left - right.X, left - right.Y, left - right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator -(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuFloat32Vector3(left.X - right.X, left.Y - right.Y, left.Z - right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator *(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuFloat32Vector3(left.X * right.X, left.Y * right.Y, left.Z * right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator *(GpuFloat32Vector3 left, float right) =>
            new GpuFloat32Vector3(left.X * right, left.Y * right, left.Z * right);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator *(float left, GpuFloat32Vector3 right) =>
            new GpuFloat32Vector3(left * right.X, left * right.Y, left * right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator /(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuFloat32Vector3(left.X / right.X, left.Y / right.Y, left.Z / right.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator /(GpuFloat32Vector3 value1, float value2) => 
            new GpuFloat32Vector3(value1.X / value2, value1.Y / value2, value1.Z / value2);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator ~(GpuFloat32Vector3 value) =>
            new GpuFloat32Vector3(GpuFloat32.BitwiseNot(value.X), GpuFloat32.BitwiseNot(value.Y), GpuFloat32.BitwiseNot(value.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator &(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuFloat32Vector3(GpuFloat32.BitwiseAnd(left.X, right.X), GpuFloat32.BitwiseAnd(left.Y, right.Y), GpuFloat32.BitwiseAnd(left.Z, right.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator |(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuFloat32Vector3(GpuFloat32.BitwiseOr(left.X, right.X), GpuFloat32.BitwiseOr(left.Y, right.Y), GpuFloat32.BitwiseOr(left.Z, right.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator ^(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            new GpuFloat32Vector3(GpuFloat32.BitwiseXOr(left.X, right.X), GpuFloat32.BitwiseXOr(left.Y, right.Y), GpuFloat32.BitwiseXOr(left.Z, right.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator <<(GpuFloat32Vector3 value, int shiftAmount) =>
            new GpuFloat32Vector3(GpuFloat32.ShiftLeft(value.X, shiftAmount), GpuFloat32.ShiftLeft(value.Y, shiftAmount), GpuFloat32.ShiftLeft(value.Z, shiftAmount));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator >>(GpuFloat32Vector3 value, int shiftAmount) =>
            new GpuFloat32Vector3(GpuFloat32.ShiftRightSigned(value.X, shiftAmount), GpuFloat32.ShiftRightSigned(value.Y, shiftAmount), GpuFloat32.ShiftRightSigned(value.Z, shiftAmount));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 operator >>>(GpuFloat32Vector3 value, int shiftAmount) =>
            new GpuFloat32Vector3(GpuFloat32.ShiftRight(value.X, shiftAmount), GpuFloat32.ShiftRight(value.Y, shiftAmount), GpuFloat32.ShiftRight(value.Z, shiftAmount));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            left.X == right.X & left.Y == right.Y & left.Z == right.Z;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(GpuFloat32Vector3 left, GpuFloat32Vector3 right) =>
            left.X != right.X | left.Y != right.Y | left.Z != right.Z;

        // ------------------------------------------------------------------------
        // Fields
        // ------------------------------------------------------------------------

        /// <summary>The X component of the vector.</summary>
        public readonly float X = x;

        /// <summary>The Y component of the vector.</summary>
        public readonly float Y = y;

        /// <summary>The Z component of the vector.</summary>
        public readonly float Z = z;

        // ------------------------------------------------------------------------
        // 2-element swizzles (GpuFloat32Vector2)
        // ------------------------------------------------------------------------

        public GpuFloat32Vector2 Xx
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(X, X);
        }

        public GpuFloat32Vector2 Xy
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(X, Y);
        }

        public GpuFloat32Vector2 Xz
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(X, Z);
        }

        public GpuFloat32Vector2 Yx
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(Y, X);
        }

        public GpuFloat32Vector2 Yy
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(Y, Y);
        }

        public GpuFloat32Vector2 Yz
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(Y, Z);
        }

        public GpuFloat32Vector2 Zx
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(Z, X);
        }

        public GpuFloat32Vector2 Zy
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(Z, Y);
        }

        public GpuFloat32Vector2 Zz
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(Z, Z);
        }

        // ------------------------------------------------------------------------
        // 3-element swizzles (GpuFloat32Vector3)
        // ------------------------------------------------------------------------

        public GpuFloat32Vector3 Xxx
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(X, X, X);
        }

        public GpuFloat32Vector3 Xxy
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(X, X, Y);
        }

        public GpuFloat32Vector3 Xxz
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(X, X, Z);
        }

        public GpuFloat32Vector3 Xyx
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(X, Y, X);
        }

        public GpuFloat32Vector3 Xyy
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(X, Y, Y);
        }

        public GpuFloat32Vector3 Xyz
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(X, Y, Z);
        }

        public GpuFloat32Vector3 Xzx
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(X, Z, X);
        }

        public GpuFloat32Vector3 Xzy
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(X, Z, Y);
        }

        public GpuFloat32Vector3 Xzz
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(X, Z, Z);
        }

        public GpuFloat32Vector3 Yxx
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(Y, X, X);
        }

        public GpuFloat32Vector3 Yxy
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(Y, X, Y);
        }

        public GpuFloat32Vector3 Yxz
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(Y, X, Z);
        }

        public GpuFloat32Vector3 Yyx
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(Y, Y, X);
        }

        public GpuFloat32Vector3 Yyy
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(Y, Y, Y);
        }

        public GpuFloat32Vector3 Yyz
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(Y, Y, Z);
        }

        public GpuFloat32Vector3 Yzx
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(Y, Z, X);
        }

        public GpuFloat32Vector3 Yzy
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(Y, Z, Y);
        }

        public GpuFloat32Vector3 Yzz
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(Y, Z, Z);
        }

        public GpuFloat32Vector3 Zxx
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(Z, X, X);
        }

        public GpuFloat32Vector3 Zxy
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(Z, X, Y);
        }

        public GpuFloat32Vector3 Zxz
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(Z, X, Z);
        }

        public GpuFloat32Vector3 Zyx
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(Z, Y, X);
        }

        public GpuFloat32Vector3 Zyy
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(Z, Y, Y);
        }

        public GpuFloat32Vector3 Zyz
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(Z, Y, Z);
        }

        public GpuFloat32Vector3 Zzx
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(Z, Z, X);
        }

        public GpuFloat32Vector3 Zzy
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(Z, Z, Y);
        }

        public GpuFloat32Vector3 Zzz
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(Z, Z, Z);
        }

        // ------------------------------------------------------------------------
        // Indexer
        // ------------------------------------------------------------------------

        /// <summary>Gets the element at the specified index.</summary>
        public float this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => GetElement(index);
        }

        // ------------------------------------------------------------------------
        // Constructors
        // ------------------------------------------------------------------------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3(float value) : this(value, value, value)
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3(GpuFloat32Vector2 value, float z) : this(value.X, value.Y, z)
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3(ReadOnlySpan<float> values) : this(values[0], values[1], values[2])
        {
        }

        // ------------------------------------------------------------------------
        // Instance methods
        // ------------------------------------------------------------------------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetElement(int index)
        {
            return index switch
            {
                0 => X,
                1 => Y,
                2 => Z,
                _ => 0f // Safe boundary fallback for GPU execution
            };
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 WithElement(int index, float value)
        {
            return index switch
            {
                0 => new GpuFloat32Vector3(value, Y, Z),
                1 => new GpuFloat32Vector3(X, value, Z),
                2 => new GpuFloat32Vector3(X, Y, value),
                _ => new GpuFloat32Vector3(X, Y, Z) // Safe fallback for GPU execution
            };
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsZero() => GpuFloat32.IsZero(Length());

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsZero(float tolerance) => GpuFloat32.IsZero(Length(), tolerance);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNormalized() => GpuFloat32.IsZero(Length() - 1f);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNormalized(float tolerance) => GpuFloat32.IsZero(Length() - 1f, tolerance);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float MinElement() => GpuFloat32.Min(GpuFloat32.Min(X, Y), Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float MaxElement() => GpuFloat32.Max(GpuFloat32.Max(X, Y), Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo(float[] array) { array[0] = X; array[1] = Y; array[2] = Z; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo(float[] array, int index) { array[index] = X; array[index + 1] = Y; array[index + 2] = Z; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Normalize()
        {
            float sqLen = LengthSquared();
            return GpuFloat32.IsZero(sqLen) ? Zero : this / GpuFloat32.Sqrt(sqLen);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Normalize(float tolerance)
        {
            float sqLen = LengthSquared();
            return sqLen <= tolerance ? Zero : this / GpuFloat32.Sqrt(sqLen);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Sum() => X + Y + Z;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Abs() => new GpuFloat32Vector3(GpuFloat32.Abs(X), GpuFloat32.Abs(Y), GpuFloat32.Abs(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Clamp(GpuFloat32Vector3 min, GpuFloat32Vector3 max) =>
            new GpuFloat32Vector3(GpuFloat32.Clamp(X, min.X, max.X), GpuFloat32.Clamp(Y, min.Y, max.Y), GpuFloat32.Clamp(Z, min.Z, max.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Add(GpuFloat32Vector3 other) =>
            new GpuFloat32Vector3(X + other.X, Y + other.Y, Z + other.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 CopySign(GpuFloat32Vector3 sign) =>
            new GpuFloat32Vector3(GpuFloat32.CopySign(X, sign.X), GpuFloat32.CopySign(Y, sign.Y), GpuFloat32.CopySign(Z, sign.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Hypot(GpuFloat32Vector3 other) =>
            new GpuFloat32Vector3(GpuFloat32.Hypot(X, other.X), GpuFloat32.Hypot(Y, other.Y), GpuFloat32.Hypot(Z, other.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Dot(GpuFloat32Vector3 other) => X * other.X + Y * other.Y + Z * other.Z;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Cross(GpuFloat32Vector3 other) =>
            new GpuFloat32Vector3(Y * other.Z - Z * other.Y, Z * other.X - X * other.Z, X * other.Y - Y * other.X);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float DistanceTo(GpuFloat32Vector3 other)
        {
            float dx = other.X - X;
            float dy = other.Y - Y;
            float dz = other.Z - Z;
            return GpuFloat32.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float DistanceSquaredTo(GpuFloat32Vector3 other)
        {
            float dx = other.X - X;
            float dy = other.Y - Y;
            float dz = other.Z - Z;
            return dx * dx + dy * dy + dz * dz;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 DegreesToRadians() =>
            new GpuFloat32Vector3(GpuFloat32.DegreesToRadians(X), GpuFloat32.DegreesToRadians(Y), GpuFloat32.DegreesToRadians(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 RadiansToDegrees() =>
            new GpuFloat32Vector3(GpuFloat32.RadiansToDegrees(X), GpuFloat32.RadiansToDegrees(Y), GpuFloat32.RadiansToDegrees(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Cos() =>
            new GpuFloat32Vector3(GpuFloat32.Cos(X), GpuFloat32.Cos(Y), GpuFloat32.Cos(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Sin() =>
            new GpuFloat32Vector3(GpuFloat32.Sin(X), GpuFloat32.Sin(Y), GpuFloat32.Sin(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool All(float value) => X == value & Y == value & Z == value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Any(float value) => X == value | Y == value | Z == value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool None(float value) => X != value & Y != value & Z != value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 BitwiseAndNot(GpuFloat32Vector3 other) =>
            new GpuFloat32Vector3(GpuFloat32.BitwiseAndNot(X, other.X), GpuFloat32.BitwiseAndNot(Y, other.Y), GpuFloat32.BitwiseAndNot(Z, other.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 BitwiseAnd(GpuFloat32Vector3 other) =>
            new GpuFloat32Vector3(GpuFloat32.BitwiseAnd(X, other.X), GpuFloat32.BitwiseAnd(Y, other.Y), GpuFloat32.BitwiseAnd(Z, other.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 BitwiseOr(GpuFloat32Vector3 other) =>
            new GpuFloat32Vector3(GpuFloat32.BitwiseOr(X, other.X), GpuFloat32.BitwiseOr(Y, other.Y), GpuFloat32.BitwiseOr(Z, other.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Divide(GpuFloat32Vector3 divisor) =>
            new GpuFloat32Vector3(X / divisor.X, Y / divisor.Y, Z / divisor.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Divide(float divisor) =>
            new GpuFloat32Vector3(X / divisor, Y / divisor, Z / divisor);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Exp() =>
            new GpuFloat32Vector3(GpuFloat32.Exp(X), GpuFloat32.Exp(Y), GpuFloat32.Exp(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector3 ElementWiseEquals(GpuFloat32Vector3 other) =>
            new GpuBoolVector3(X == other.X, Y == other.Y, Z == other.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AllEquals(GpuFloat32Vector3 other) =>
            X == other.X & Y == other.Y & Z == other.Z;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AnyEquals(GpuFloat32Vector3 other) =>
            X == other.X | Y == other.Y | Z == other.Z;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector3 MoreThan(GpuFloat32Vector3 other) =>
            new GpuBoolVector3(GpuFloat32.IsMoreThan(X, other.X), GpuFloat32.IsMoreThan(Y, other.Y), GpuFloat32.IsMoreThan(Z, other.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AllMoreThan(GpuFloat32Vector3 other) =>
            GpuFloat32.IsMoreThan(X, other.X) & GpuFloat32.IsMoreThan(Y, other.Y) & GpuFloat32.IsMoreThan(Z, other.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AnyMoreThan(GpuFloat32Vector3 other) =>
            GpuFloat32.IsMoreThan(X, other.X) | GpuFloat32.IsMoreThan(Y, other.Y) | GpuFloat32.IsMoreThan(Z, other.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector3 EqualOrMoreThan(GpuFloat32Vector3 other) =>
            new GpuBoolVector3(GpuFloat32.IsEqualOrMoreThan(X, other.X), GpuFloat32.IsEqualOrMoreThan(Y, other.Y), GpuFloat32.IsEqualOrMoreThan(Z, other.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AllEqualOrMoreThan(GpuFloat32Vector3 other) =>
            GpuFloat32.IsEqualOrMoreThan(X, other.X) & GpuFloat32.IsEqualOrMoreThan(Y, other.Y) & GpuFloat32.IsEqualOrMoreThan(Z, other.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AnyEqualOrMoreThan(GpuFloat32Vector3 other) =>
            GpuFloat32.IsEqualOrMoreThan(X, other.X) | GpuFloat32.IsEqualOrMoreThan(Y, other.Y) | GpuFloat32.IsEqualOrMoreThan(Z, other.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector3 LessThan(GpuFloat32Vector3 other) =>
            new GpuBoolVector3(GpuFloat32.IsLessThan(X, other.X), GpuFloat32.IsLessThan(Y, other.Y), GpuFloat32.IsLessThan(Z, other.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AllLessThan(GpuFloat32Vector3 other) =>
            GpuFloat32.IsLessThan(X, other.X) & GpuFloat32.IsLessThan(Y, other.Y) & GpuFloat32.IsLessThan(Z, other.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AnyLessThan(GpuFloat32Vector3 other) =>
            GpuFloat32.IsLessThan(X, other.X) | GpuFloat32.IsLessThan(Y, other.Y) | GpuFloat32.IsLessThan(Z, other.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector3 EqualOrLessThan(GpuFloat32Vector3 other) =>
            new GpuBoolVector3(GpuFloat32.IsEqualOrLessThan(X, other.X), GpuFloat32.IsEqualOrLessThan(Y, other.Y), GpuFloat32.IsEqualOrLessThan(Z, other.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AllEqualOrLessThan(GpuFloat32Vector3 other) =>
            GpuFloat32.IsEqualOrLessThan(X, other.X) & GpuFloat32.IsEqualOrLessThan(Y, other.Y) & GpuFloat32.IsEqualOrLessThan(Z, other.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AnyEqualOrLessThan(GpuFloat32Vector3 other) =>
            GpuFloat32.IsEqualOrLessThan(X, other.X) | GpuFloat32.IsEqualOrLessThan(Y, other.Y) | GpuFloat32.IsEqualOrLessThan(Z, other.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector3 IsInteger() =>
            new GpuBoolVector3(GpuFloat32.IsInteger(X), GpuFloat32.IsInteger(Y), GpuFloat32.IsInteger(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector3 IsEvenInteger() =>
            new GpuBoolVector3(GpuFloat32.IsEvenInteger(X), GpuFloat32.IsEvenInteger(Y), GpuFloat32.IsEvenInteger(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector3 IsOddInteger() =>
            new GpuBoolVector3(GpuFloat32.IsOddInteger(X), GpuFloat32.IsOddInteger(Y), GpuFloat32.IsOddInteger(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector3 IsFinite() =>
            new GpuBoolVector3(GpuFloat32.IsFinite(X), GpuFloat32.IsFinite(Y), GpuFloat32.IsFinite(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector3 IsInfinity() =>
            new GpuBoolVector3(GpuFloat32.IsInfinity(X), GpuFloat32.IsInfinity(Y), GpuFloat32.IsInfinity(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector3 IsNaN() =>
            new GpuBoolVector3(GpuFloat32.IsNaN(X), GpuFloat32.IsNaN(Y), GpuFloat32.IsNaN(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector3 IsNegative() =>
            new GpuBoolVector3(GpuFloat32.IsNegative(X), GpuFloat32.IsNegative(Y), GpuFloat32.IsNegative(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector3 IsPositive() =>
            new GpuBoolVector3(GpuFloat32.IsPositive(X), GpuFloat32.IsPositive(Y), GpuFloat32.IsPositive(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector3 IsNegativeInfinity() =>
            new GpuBoolVector3(GpuFloat32.IsNegativeInfinity(X), GpuFloat32.IsNegativeInfinity(Y), GpuFloat32.IsNegativeInfinity(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector3 IsPositiveInfinity() =>
            new GpuBoolVector3(GpuFloat32.IsPositiveInfinity(X), GpuFloat32.IsPositiveInfinity(Y), GpuFloat32.IsPositiveInfinity(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Lerp(GpuFloat32Vector3 end, float amount) =>
            new GpuFloat32Vector3(GpuFloat32.Lerp(X, end.X, amount), GpuFloat32.Lerp(Y, end.Y, amount), GpuFloat32.Lerp(Z, end.Z, amount));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Lerp(GpuFloat32Vector3 end, GpuFloat32Vector3 amount) =>
            new GpuFloat32Vector3(GpuFloat32.Lerp(X, end.X, amount.X), GpuFloat32.Lerp(Y, end.Y, amount.Y), GpuFloat32.Lerp(Z, end.Z, amount.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 InverseLerp(GpuFloat32Vector3 end, GpuFloat32Vector3 value) =>
            new GpuFloat32Vector3(GpuFloat32.InverseLerp(X, end.X, value.X), GpuFloat32.InverseLerp(Y, end.Y, value.Y), GpuFloat32.InverseLerp(Z, end.Z, value.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Barycentric(GpuFloat32Vector3 value2, GpuFloat32Vector3 value3, float amount1, float amount2) =>
            new GpuFloat32Vector3(GpuFloat32.Barycentric(X, value2.X, value3.X, amount1, amount2),
                                  GpuFloat32.Barycentric(Y, value2.Y, value3.Y, amount1, amount2),
                                  GpuFloat32.Barycentric(Z, value2.Z, value3.Z, amount1, amount2));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Log() =>
            new GpuFloat32Vector3(GpuFloat32.Log(X), GpuFloat32.Log(Y), GpuFloat32.Log(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Log2() =>
            new GpuFloat32Vector3(GpuFloat32.Log2(X), GpuFloat32.Log2(Y), GpuFloat32.Log2(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Max(GpuFloat32Vector3 other) =>
            new GpuFloat32Vector3(GpuFloat32.Max(X, other.X), GpuFloat32.Max(Y, other.Y), GpuFloat32.Max(Z, other.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 MaxMagnitude(GpuFloat32Vector3 other) =>
            new GpuFloat32Vector3(GpuFloat32.MaxMagnitude(X, other.X), GpuFloat32.MaxMagnitude(Y, other.Y), GpuFloat32.MaxMagnitude(Z, other.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Min(GpuFloat32Vector3 other) =>
            new GpuFloat32Vector3(GpuFloat32.Min(X, other.X), GpuFloat32.Min(Y, other.Y), GpuFloat32.Min(Z, other.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 MinMagnitude(GpuFloat32Vector3 other) =>
            new GpuFloat32Vector3(GpuFloat32.MinMagnitude(X, other.X), GpuFloat32.MinMagnitude(Y, other.Y), GpuFloat32.MinMagnitude(Z, other.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Multiply(GpuFloat32Vector3 other) =>
            new GpuFloat32Vector3(X * other.X, Y * other.Y, Z * other.Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Multiply(float scalar) =>
            new GpuFloat32Vector3(X * scalar, Y * scalar, Z * scalar);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 MultiplyAdd(GpuFloat32Vector3 b, GpuFloat32Vector3 c) =>
            new GpuFloat32Vector3(GpuFloat32.FusedMultiplyAdd(X, b.X, c.X),
                                  GpuFloat32.FusedMultiplyAdd(Y, b.Y, c.Y),
                                  GpuFloat32.FusedMultiplyAdd(Z, b.Z, c.Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Negate() =>
            new GpuFloat32Vector3(-X, -Y, -Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 OnesComplement() =>
            new GpuFloat32Vector3(GpuFloat32.OnesComplement(X), GpuFloat32.OnesComplement(Y), GpuFloat32.OnesComplement(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Round() =>
            new GpuFloat32Vector3(GpuFloat32.Round(X), GpuFloat32.Round(Y), GpuFloat32.Round(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Round(MidpointRounding mode) =>
            new GpuFloat32Vector3(MathF.Round(X, mode), MathF.Round(Y, mode), MathF.Round(Z, mode));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Shuffle(byte xIndex, byte yIndex, byte zIndex) =>
            new GpuFloat32Vector3(this[xIndex], this[yIndex], this[zIndex]);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (GpuFloat32Vector3 Cos, GpuFloat32Vector3 Sin) CosSin() => (Cos(), Sin());

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (GpuFloat32Vector3 Sin, GpuFloat32Vector3 Cos) SinCos() => (Sin(), Cos());

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 SquareRoot() =>
            new GpuFloat32Vector3(GpuFloat32.SquareRoot(X), GpuFloat32.SquareRoot(Y), GpuFloat32.SquareRoot(Z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Subtract(GpuFloat32Vector3 other) =>
            new GpuFloat32Vector3(X - other.X, Y - other.Y, Z - other.Z);

        /// <summary>Transforms this vector by a 4x4 matrix (point, w = 1, perspective division applied).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 PointTransform(GpuMatrix4X4 matrix) =>
            matrix.TransformPoint(this);

        /// <summary>Transforms this vector by a 4x4 matrix (vector, w = 0).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 VectorTransform(GpuMatrix4X4 matrix) =>
            matrix.TransformVector(this);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int IndexOf(float value)
        {
            if (X == value) return 0;
            if (Y == value) return 1;
            if (Z == value) return 2;
            return -1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int LastIndexOf(float value)
        {
            if (Z == value) return 2;
            if (Y == value) return 1;
            if (X == value) return 0;
            return -1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Length() => GpuFloat32.Sqrt(X * X + Y * Y + Z * Z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float LengthSquared() => X * X + Y * Y + Z * Z;

        // ------------------------------------------------------------------------
        // Equality and hashing
        // ------------------------------------------------------------------------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(GpuFloat32Vector3 other) => X == other.X & Y == other.Y & Z == other.Z;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override bool Equals([NotNullWhen(true)] object? obj)
        {
            if (obj is GpuFloat32Vector3 other)
                return Equals(other);

            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => HashCode.Combine(X, Y, Z);

        // ------------------------------------------------------------------------
        // Formatting
        // ------------------------------------------------------------------------

        public override string ToString() => ToString("G", CultureInfo.CurrentCulture);

        public string ToString([StringSyntax(StringSyntaxAttribute.NumericFormat)] string? format) =>
            ToString(format, CultureInfo.CurrentCulture);

        public string ToString([StringSyntax(StringSyntaxAttribute.NumericFormat)] string? format, IFormatProvider? formatProvider)
        {
            string decimalSeparator = NumberFormatInfo.GetInstance(formatProvider).NumberDecimalSeparator;
            string separator = decimalSeparator == "," ? ";" : ",";

            DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(literalLength: 4 + 2 * separator.Length, formattedCount: 3, formatProvider, stackalloc char[256]);
            handler.AppendLiteral("<");
            handler.AppendFormatted(X, format);
            handler.AppendLiteral(separator);
            handler.AppendLiteral(" ");
            handler.AppendFormatted(Y, format);
            handler.AppendLiteral(separator);
            handler.AppendLiteral(" ");
            handler.AppendFormatted(Z, format);
            handler.AppendLiteral(">");
            return handler.ToStringAndClear();
        }
    }
}