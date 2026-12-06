using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu
{
    /// <summary>Represents a vector with two single-precision floating-point values.</summary>
    [StructLayout(LayoutKind.Sequential)]
    [method: MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly struct GpuFloat32Vector2(float x, float y) :
        IEquatable<GpuFloat32Vector2>,
        IFormattable
    {
        internal const int Alignment = 8;
        internal const int ElementCount = 2;

        // ------------------------------------------------------------------------
        // Vector2 Additions: Transformations & Fast Normalization
        // ------------------------------------------------------------------------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Transform(GpuFloat32Vector2 position, GpuMatrix2X3 matrix) =>
            new GpuFloat32Vector2(
                position.X * matrix.M11 + position.Y * matrix.M21 + matrix.M31,
                position.X * matrix.M12 + position.Y * matrix.M22 + matrix.M32
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 TransformNormal(GpuFloat32Vector2 normal, GpuMatrix2X3 matrix) =>
            new GpuFloat32Vector2(
                normal.X * matrix.M11 + normal.Y * matrix.M21,
                normal.X * matrix.M12 + normal.Y * matrix.M22
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Transform(GpuMatrix2X3 matrix) => 
            Transform(this, matrix);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 TransformNormal(GpuMatrix2X3 matrix) => 
            TransformNormal(this, matrix);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Normalize() => 
            this / GpuFloat32.Sqrt(LengthSquared());
        
        // ------------------------------------------------------------------------
        // Static properties
        // ------------------------------------------------------------------------

        /// <summary>Gets a vector where all bits are set to <c>1</c>.</summary>
        public static GpuFloat32Vector2 AllBitsSet
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(GpuFloat32.AllBitsSet());
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.E" />.</summary>
        public static GpuFloat32Vector2 E
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(float.E);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.Epsilon" />.</summary>
        public static GpuFloat32Vector2 Epsilon
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(float.Epsilon);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.NaN" />.</summary>
        public static GpuFloat32Vector2 NaN
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(float.NaN);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.NegativeInfinity" />.</summary>
        public static GpuFloat32Vector2 NegativeInfinity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(float.NegativeInfinity);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.NegativeZero" />.</summary>
        public static GpuFloat32Vector2 NegativeZero
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(float.NegativeZero);
        }

        /// <summary>Gets a vector whose elements are equal to one.</summary>
        public static GpuFloat32Vector2 One
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(1f);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.Pi" />.</summary>
        public static GpuFloat32Vector2 Pi
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(float.Pi);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.PositiveInfinity" />.</summary>
        public static GpuFloat32Vector2 PositiveInfinity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(float.PositiveInfinity);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.Tau" />.</summary>
        public static GpuFloat32Vector2 Tau
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(float.Tau);
        }

        /// <summary>Gets the vector (1,0).</summary>
        public static GpuFloat32Vector2 UnitX
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(1.0f, 0.0f);
        }

        /// <summary>Gets the vector (0,1).</summary>
        public static GpuFloat32Vector2 UnitY
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector2(0.0f, 1.0f);
        }

        /// <summary>Gets a vector whose elements are equal to zero.</summary>
        public static GpuFloat32Vector2 Zero
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => default;
        }

        // ------------------------------------------------------------------------
        // Static factory methods
        // ------------------------------------------------------------------------

        /// <summary>Creates a new <see cref="GpuFloat32Vector2" /> object whose two elements have the same value.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Create(float value) => new GpuFloat32Vector2(value);

        /// <summary>Creates a vector whose elements have the specified values.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Create(float x, float y) => new GpuFloat32Vector2(x, y);

        /// <summary>Constructs a vector from the given <see cref="ReadOnlySpan{Single}" />. The span must contain at least 2 elements.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Create(ReadOnlySpan<float> values) => new GpuFloat32Vector2(values[0], values[1]);

        /// <summary>Creates a vector with <see cref="X" /> initialized to the specified value and the remaining element initialized to zero.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 CreateX(float x) => new GpuFloat32Vector2(x, 0);

        /// <summary>Creates a vector with <see cref="Y" /> initialized to the specified value and the remaining element initialized to zero.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 CreateY(float y) => new GpuFloat32Vector2(0, y);

        // ------------------------------------------------------------------------
        // Static methods
        // ------------------------------------------------------------------------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Sum(GpuFloat32Vector2 value) => value.X + value.Y;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Abs(GpuFloat32Vector2 value) =>
            new GpuFloat32Vector2(GpuFloat32.Abs(value.X), GpuFloat32.Abs(value.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Clamp(GpuFloat32Vector2 value1, GpuFloat32Vector2 min, GpuFloat32Vector2 max) =>
            new GpuFloat32Vector2(
                GpuFloat32.Clamp(value1.X, min.X, max.X),
                GpuFloat32.Clamp(value1.Y, min.Y, max.Y)
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Add(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuFloat32Vector2(left.X + right.X, left.Y + right.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 CopySign(GpuFloat32Vector2 value, GpuFloat32Vector2 sign) =>
            new GpuFloat32Vector2(GpuFloat32.CopySign(value.X, sign.X), GpuFloat32.CopySign(value.Y, sign.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Hypot(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuFloat32Vector2(GpuFloat32.Hypot(left.X, right.X), GpuFloat32.Hypot(left.Y, right.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Dot(GpuFloat32Vector2 vector1, GpuFloat32Vector2 vector2) =>
            vector1.X * vector2.X + vector1.Y * vector2.Y;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Distance(GpuFloat32Vector2 value1, GpuFloat32Vector2 value2)
        {
            float dx = value2.X - value1.X;
            float dy = value2.Y - value1.Y;
            return GpuFloat32.Sqrt(dx * dx + dy * dy);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float DistanceSquared(GpuFloat32Vector2 value1, GpuFloat32Vector2 value2)
        {
            float dx = value2.X - value1.X;
            float dy = value2.Y - value1.Y;
            return dx * dx + dy * dy;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 DegreesToRadians(GpuFloat32Vector2 vector) =>
            new GpuFloat32Vector2(GpuFloat32.DegreesToRadians(vector.X), GpuFloat32.DegreesToRadians(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 RadiansToDegrees(GpuFloat32Vector2 vector) =>
            new GpuFloat32Vector2(GpuFloat32.RadiansToDegrees(vector.X), GpuFloat32.RadiansToDegrees(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Cos(GpuFloat32Vector2 vector) =>
            new GpuFloat32Vector2(GpuFloat32.Cos(vector.X), GpuFloat32.Cos(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Sin(GpuFloat32Vector2 vector) =>
            new GpuFloat32Vector2(GpuFloat32.Sin(vector.X), GpuFloat32.Sin(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool All(GpuFloat32Vector2 vector, float value) => vector.X == value & vector.Y == value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Any(GpuFloat32Vector2 vector, float value) => vector.X == value | vector.Y == value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 BitwiseAndNot(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuFloat32Vector2(GpuFloat32.BitwiseAndNot(left.X, right.X), GpuFloat32.BitwiseAndNot(left.Y, right.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 BitwiseAnd(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuFloat32Vector2(GpuFloat32.BitwiseAnd(left.X, right.X), GpuFloat32.BitwiseAnd(left.Y, right.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 BitwiseOr(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuFloat32Vector2(GpuFloat32.BitwiseOr(left.X, right.X), GpuFloat32.BitwiseOr(left.Y, right.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Divide(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuFloat32Vector2(left.X / right.X, left.Y / right.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Divide(GpuFloat32Vector2 left, float divisor) =>
            new GpuFloat32Vector2(left.X / divisor, left.Y / divisor);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Exp(GpuFloat32Vector2 vector) =>
            new GpuFloat32Vector2(GpuFloat32.Exp(vector.X), GpuFloat32.Exp(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector2 Equals(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuBoolVector2(left.X == right.X, left.Y == right.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AllEquals(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            left.X == right.X & left.Y == right.Y;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AnyEquals(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            left.X == right.X | left.Y == right.Y;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector2 MoreThan(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuBoolVector2(GpuFloat32.IsMoreThan(left.X, right.X), GpuFloat32.IsMoreThan(left.Y, right.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AllMoreThan(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            GpuFloat32.IsMoreThan(left.X, right.X) & GpuFloat32.IsMoreThan(left.Y, right.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AnyMoreThan(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            GpuFloat32.IsMoreThan(left.X, right.X) | GpuFloat32.IsMoreThan(left.Y, right.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector2 EqualOrMoreThan(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuBoolVector2(GpuFloat32.IsEqualOrMoreThan(left.X, right.X), GpuFloat32.IsEqualOrMoreThan(left.Y, right.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AllEqualOrMoreThan(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            GpuFloat32.IsEqualOrMoreThan(left.X, right.X) & GpuFloat32.IsEqualOrMoreThan(left.Y, right.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AnyEqualOrMoreThan(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            GpuFloat32.IsEqualOrMoreThan(left.X, right.X) | GpuFloat32.IsEqualOrMoreThan(left.Y, right.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector2 LessThan(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuBoolVector2(GpuFloat32.IsLessThan(left.X, right.X), GpuFloat32.IsLessThan(left.Y, right.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AllLessThan(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            GpuFloat32.IsLessThan(left.X, right.X) & GpuFloat32.IsLessThan(left.Y, right.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AnyLessThan(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            GpuFloat32.IsLessThan(left.X, right.X) | GpuFloat32.IsLessThan(left.Y, right.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector2 EqualOrLessThan(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuBoolVector2(GpuFloat32.IsEqualOrLessThan(left.X, right.X), GpuFloat32.IsEqualOrLessThan(left.Y, right.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AllEqualOrLessThan(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            GpuFloat32.IsEqualOrLessThan(left.X, right.X) & GpuFloat32.IsEqualOrLessThan(left.Y, right.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AnyEqualOrLessThan(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            GpuFloat32.IsEqualOrLessThan(left.X, right.X) | GpuFloat32.IsEqualOrLessThan(left.Y, right.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int IndexOf(GpuFloat32Vector2 vector, float value)
        {
            if (vector.X == value) return 0;
            if (vector.Y == value) return 1;
            return -1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int LastIndexOf(GpuFloat32Vector2 vector, float value)
        {
            if (vector.Y == value) return 1;
            if (vector.X == value) return 0;
            return -1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector2 IsInteger(GpuFloat32Vector2 vector) =>
            new GpuBoolVector2(GpuFloat32.IsInteger(vector.X), GpuFloat32.IsInteger(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector2 IsEvenInteger(GpuFloat32Vector2 vector) =>
            new GpuBoolVector2(GpuFloat32.IsEvenInteger(vector.X), GpuFloat32.IsEvenInteger(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector2 IsOddInteger(GpuFloat32Vector2 vector) =>
            new GpuBoolVector2(GpuFloat32.IsOddInteger(vector.X), GpuFloat32.IsOddInteger(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector2 IsFinite(GpuFloat32Vector2 vector) =>
            new GpuBoolVector2(GpuFloat32.IsFinite(vector.X), GpuFloat32.IsFinite(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector2 IsInfinity(GpuFloat32Vector2 vector) =>
            new GpuBoolVector2(GpuFloat32.IsInfinity(vector.X), GpuFloat32.IsInfinity(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector2 IsNaN(GpuFloat32Vector2 vector) =>
            new GpuBoolVector2(GpuFloat32.IsNaN(vector.X), GpuFloat32.IsNaN(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector2 IsNegative(GpuFloat32Vector2 vector) =>
            new GpuBoolVector2(GpuFloat32.IsNegative(vector.X), GpuFloat32.IsNegative(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector2 IsPositive(GpuFloat32Vector2 vector) =>
            new GpuBoolVector2(GpuFloat32.IsPositive(vector.X), GpuFloat32.IsPositive(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector2 IsNegativeInfinity(GpuFloat32Vector2 vector) =>
            new GpuBoolVector2(GpuFloat32.IsNegativeInfinity(vector.X), GpuFloat32.IsNegativeInfinity(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector2 IsPositiveInfinity(GpuFloat32Vector2 vector) =>
            new GpuBoolVector2(GpuFloat32.IsPositiveInfinity(vector.X), GpuFloat32.IsPositiveInfinity(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector2 IsZero(GpuFloat32Vector2 vector) =>
            new GpuBoolVector2(GpuFloat32.IsZero(vector.X), GpuFloat32.IsZero(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsNormalized(GpuFloat32Vector2 vector) =>
            GpuFloat32.IsZero(vector.LengthSquared() - 1f);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Lerp(GpuFloat32Vector2 value1, GpuFloat32Vector2 value2, float amount) =>
            new GpuFloat32Vector2(
                GpuFloat32.Lerp(value1.X, value2.X, amount),
                GpuFloat32.Lerp(value1.Y, value2.Y, amount)
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Lerp(GpuFloat32Vector2 value1, GpuFloat32Vector2 value2, GpuFloat32Vector2 amount) =>
            new GpuFloat32Vector2(
                GpuFloat32.Lerp(value1.X, value2.X, amount.X),
                GpuFloat32.Lerp(value1.Y, value2.Y, amount.Y)
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 InverseLerp(GpuFloat32Vector2 start, GpuFloat32Vector2 end, GpuFloat32Vector2 value) =>
            new GpuFloat32Vector2(
                GpuFloat32.InverseLerp(start.X, end.X, value.X),
                GpuFloat32.InverseLerp(start.Y, end.Y, value.Y)
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Barycentric(GpuFloat32Vector2 value1, GpuFloat32Vector2 value2, GpuFloat32Vector2 value3, float amount1, float amount2) =>
            new GpuFloat32Vector2(
                GpuFloat32.Barycentric(value1.X, value2.X, value3.X, amount1, amount2),
                GpuFloat32.Barycentric(value1.Y, value2.Y, value3.Y, amount1, amount2)
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 SmoothStep(GpuFloat32Vector2 min, GpuFloat32Vector2 max, GpuFloat32Vector2 amount) =>
            new GpuFloat32Vector2(
                GpuFloat32.SmoothStep(min.X, max.X, amount.X),
                GpuFloat32.SmoothStep(min.Y, max.Y, amount.Y)
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Log(GpuFloat32Vector2 vector) =>
            new GpuFloat32Vector2(GpuFloat32.Log(vector.X), GpuFloat32.Log(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Log2(GpuFloat32Vector2 vector) =>
            new GpuFloat32Vector2(GpuFloat32.Log2(vector.X), GpuFloat32.Log2(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Max(GpuFloat32Vector2 value1, GpuFloat32Vector2 value2) =>
            new GpuFloat32Vector2(GpuFloat32.Max(value1.X, value2.X), GpuFloat32.Max(value1.Y, value2.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 MaxMagnitude(GpuFloat32Vector2 value1, GpuFloat32Vector2 value2) =>
            new GpuFloat32Vector2(GpuFloat32.MaxMagnitude(value1.X, value2.X), GpuFloat32.MaxMagnitude(value1.Y, value2.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Min(GpuFloat32Vector2 value1, GpuFloat32Vector2 value2) =>
            new GpuFloat32Vector2(GpuFloat32.Min(value1.X, value2.X), GpuFloat32.Min(value1.Y, value2.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 MinMagnitude(GpuFloat32Vector2 value1, GpuFloat32Vector2 value2) =>
            new GpuFloat32Vector2(GpuFloat32.MinMagnitude(value1.X, value2.X), GpuFloat32.MinMagnitude(value1.Y, value2.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Multiply(GpuFloat32Vector2 vector1, GpuFloat32Vector2 vector2) =>
            new GpuFloat32Vector2(vector1.X * vector2.X, vector1.Y * vector2.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Multiply(GpuFloat32Vector2 vector, float value) =>
            new GpuFloat32Vector2(vector.X * value, vector.Y * value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Multiply(float value, GpuFloat32Vector2 vector) =>
            new GpuFloat32Vector2(value * vector.X, value * vector.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 MultiplyAdd(GpuFloat32Vector2 a, GpuFloat32Vector2 b, GpuFloat32Vector2 c) =>
            new GpuFloat32Vector2(
                GpuFloat32.FusedMultiplyAdd(a.X, b.X, c.X),
                GpuFloat32.FusedMultiplyAdd(a.Y, b.Y, c.Y)
            );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Negate(GpuFloat32Vector2 value) =>
            new GpuFloat32Vector2(-value.X, -value.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool None(GpuFloat32Vector2 vector, float value) =>
            vector.X != value & vector.Y != value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 OnesComplement(GpuFloat32Vector2 vector) =>
            new GpuFloat32Vector2(GpuFloat32.OnesComplement(vector.X), GpuFloat32.OnesComplement(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Round(GpuFloat32Vector2 vector) =>
            new GpuFloat32Vector2(GpuFloat32.Round(vector.X), GpuFloat32.Round(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Round(GpuFloat32Vector2 vector, MidpointRounding mode) =>
            new GpuFloat32Vector2(MathF.Round(vector.X, mode), MathF.Round(vector.Y, mode));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Shuffle(GpuFloat32Vector2 vector, byte xIndex, byte yIndex) =>
            new GpuFloat32Vector2(vector[xIndex], vector[yIndex]);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static (GpuFloat32Vector2 Cos, GpuFloat32Vector2 Sin) CosSin(GpuFloat32Vector2 vector) =>
            (Cos(vector), Sin(vector));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static (GpuFloat32Vector2 Sin, GpuFloat32Vector2 Cos) SinCos(GpuFloat32Vector2 vector) =>
            (Sin(vector), Cos(vector));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 SquareRoot(GpuFloat32Vector2 vector) =>
            new GpuFloat32Vector2(GpuFloat32.SquareRoot(vector.X), GpuFloat32.SquareRoot(vector.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 Subtract(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuFloat32Vector2(left.X - right.X, left.Y - right.Y);

        // ------------------------------------------------------------------------
        // Operators
        // ------------------------------------------------------------------------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator +(GpuFloat32Vector2 value) => new GpuFloat32Vector2(value.X, value.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator -(GpuFloat32Vector2 value) => new GpuFloat32Vector2(-value.X, -value.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator +(GpuFloat32Vector2 left, float right) =>
            new GpuFloat32Vector2(left.X + right, left.Y + right);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator +(float left, GpuFloat32Vector2 right) =>
            new GpuFloat32Vector2(left + right.X, left + right.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator +(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuFloat32Vector2(left.X + right.X, left.Y + right.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator -(GpuFloat32Vector2 left, float right) =>
            new GpuFloat32Vector2(left.X - right, left.Y - right);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator -(float left, GpuFloat32Vector2 right) =>
            new GpuFloat32Vector2(left - right.X, left - right.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator -(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuFloat32Vector2(left.X - right.X, left.Y - right.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator *(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuFloat32Vector2(left.X * right.X, left.Y * right.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator *(GpuFloat32Vector2 left, float right) =>
            new GpuFloat32Vector2(left.X * right, left.Y * right);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator *(float left, GpuFloat32Vector2 right) =>
            new GpuFloat32Vector2(left * right.X, left * right.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator /(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuFloat32Vector2(left.X / right.X, left.Y / right.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator /(GpuFloat32Vector2 value1, float value2)
        {
            float inv = 1f / value2;
            return new GpuFloat32Vector2(value1.X * inv, value1.Y * inv);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator ~(GpuFloat32Vector2 value) =>
            new GpuFloat32Vector2(GpuFloat32.BitwiseNot(value.X), GpuFloat32.BitwiseNot(value.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator &(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuFloat32Vector2(GpuFloat32.BitwiseAnd(left.X, right.X), GpuFloat32.BitwiseAnd(left.Y, right.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator |(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuFloat32Vector2(GpuFloat32.BitwiseOr(left.X, right.X), GpuFloat32.BitwiseOr(left.Y, right.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator ^(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            new GpuFloat32Vector2(GpuFloat32.BitwiseXOr(left.X, right.X), GpuFloat32.BitwiseXOr(left.Y, right.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator <<(GpuFloat32Vector2 value, int shiftAmount) =>
            new GpuFloat32Vector2(GpuFloat32.ShiftLeft(value.X, shiftAmount), GpuFloat32.ShiftLeft(value.Y, shiftAmount));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator >>(GpuFloat32Vector2 value, int shiftAmount) =>
            new GpuFloat32Vector2(GpuFloat32.ShiftRightSigned(value.X, shiftAmount), GpuFloat32.ShiftRightSigned(value.Y, shiftAmount));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector2 operator >>>(GpuFloat32Vector2 value, int shiftAmount) =>
            new GpuFloat32Vector2(GpuFloat32.ShiftRight(value.X, shiftAmount), GpuFloat32.ShiftRight(value.Y, shiftAmount));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            left.X == right.X & left.Y == right.Y;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(GpuFloat32Vector2 left, GpuFloat32Vector2 right) =>
            left.X != right.X | left.Y != right.Y;

        // ------------------------------------------------------------------------
        // Fields
        // ------------------------------------------------------------------------

        /// <summary>The X component of the vector.</summary>
        public readonly float X = x;

        /// <summary>The Y component of the vector.</summary>
        public readonly float Y = y;

        // ------------------------------------------------------------------------
        // Swizzles (GpuFloat32Vector2)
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
        public GpuFloat32Vector2(float value) : this(value, value)
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2(ReadOnlySpan<float> values) : this(values[0], values[1])
        {
        }

        // ------------------------------------------------------------------------
        // Instance methods
        // ------------------------------------------------------------------------

        /// <summary>Gets the element at the specified index.</summary>
        /// <param name="index">The index of the element to get or set.</param>
        /// <returns>The element at <paramref name="index" />.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetElement(int index)
        {
            return index switch
            {
                0 => X,
                1 => Y,
                _ => 0f // Safe boundary fallback for GPU execution
            };
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 WithElement(int index, float value) =>
            index switch
            {
                0 => new GpuFloat32Vector2(value, Y),
                1 => new GpuFloat32Vector2(X, value),
                _ => new GpuFloat32Vector2(X, Y)
            };

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsZero() => GpuFloat32.IsZero(Length());

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsZero(float tolerance) => GpuFloat32.IsZero(Length(), tolerance);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNormalized() => GpuFloat32.IsZero(Length() - 1f);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNormalized(float tolerance) => GpuFloat32.IsZero(Length() - 1f, tolerance);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float MinElement() => Math.Min(X, Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float MaxElement() => Math.Max(X, Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo(float[] array) { array[0] = X; array[1] = Y; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo(float[] array, int index) { array[index] = X; array[index + 1] = Y; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 NormalizeSafe()
        {
            float sqLen = LengthSquared();
            return GpuFloat32.IsZero(sqLen) ? Zero : this / GpuFloat32.Sqrt(sqLen);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 NormalizeSafe(float tolerance)
        {
            float sqLen = LengthSquared();
            return sqLen <= tolerance ? Zero : this / GpuFloat32.Sqrt(sqLen);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Sum() => X + Y;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Abs() => new GpuFloat32Vector2(GpuFloat32.Abs(X), GpuFloat32.Abs(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Clamp(GpuFloat32Vector2 min, GpuFloat32Vector2 max) =>
            new GpuFloat32Vector2(GpuFloat32.Clamp(X, min.X, max.X), GpuFloat32.Clamp(Y, min.Y, max.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Add(GpuFloat32Vector2 other) => new GpuFloat32Vector2(X + other.X, Y + other.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 CopySign(GpuFloat32Vector2 sign) =>
            new GpuFloat32Vector2(GpuFloat32.CopySign(X, sign.X), GpuFloat32.CopySign(Y, sign.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Hypot(GpuFloat32Vector2 other) =>
            new GpuFloat32Vector2(GpuFloat32.Hypot(X, other.X), GpuFloat32.Hypot(Y, other.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Dot(GpuFloat32Vector2 other) => X * other.X + Y * other.Y;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float DistanceTo(GpuFloat32Vector2 other)
        {
            float dx = other.X - X;
            float dy = other.Y - Y;
            return GpuFloat32.Sqrt(dx * dx + dy * dy);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float DistanceSquaredTo(GpuFloat32Vector2 other)
        {
            float dx = other.X - X;
            float dy = other.Y - Y;
            return dx * dx + dy * dy;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 DegreesToRadians() =>
            new GpuFloat32Vector2(GpuFloat32.DegreesToRadians(X), GpuFloat32.DegreesToRadians(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 RadiansToDegrees() =>
            new GpuFloat32Vector2(GpuFloat32.RadiansToDegrees(X), GpuFloat32.RadiansToDegrees(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Cos() => new GpuFloat32Vector2(GpuFloat32.Cos(X), GpuFloat32.Cos(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Sin() => new GpuFloat32Vector2(GpuFloat32.Sin(X), GpuFloat32.Sin(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool All(float value) => X == value & Y == value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Any(float value) => X == value | Y == value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 BitwiseAndNot(GpuFloat32Vector2 other) =>
            new GpuFloat32Vector2(GpuFloat32.BitwiseAndNot(X, other.X), GpuFloat32.BitwiseAndNot(Y, other.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 BitwiseAnd(GpuFloat32Vector2 other) =>
            new GpuFloat32Vector2(GpuFloat32.BitwiseAnd(X, other.X), GpuFloat32.BitwiseAnd(Y, other.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 BitwiseOr(GpuFloat32Vector2 other) =>
            new GpuFloat32Vector2(GpuFloat32.BitwiseOr(X, other.X), GpuFloat32.BitwiseOr(Y, other.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Divide(GpuFloat32Vector2 divisor) =>
            new GpuFloat32Vector2(X / divisor.X, Y / divisor.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Divide(float divisor) =>
            new GpuFloat32Vector2(X / divisor, Y / divisor);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Exp() =>
            new GpuFloat32Vector2(GpuFloat32.Exp(X), GpuFloat32.Exp(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector2 ElementWiseEquals(GpuFloat32Vector2 other) =>
            new GpuBoolVector2(X == other.X, Y == other.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AnyEquals(GpuFloat32Vector2 other) =>
            X == other.X | Y == other.Y;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector2 MoreThan(GpuFloat32Vector2 other) =>
            new GpuBoolVector2(GpuFloat32.IsMoreThan(X, other.X), GpuFloat32.IsMoreThan(Y, other.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AllMoreThan(GpuFloat32Vector2 other) =>
            GpuFloat32.IsMoreThan(X, other.X) & GpuFloat32.IsMoreThan(Y, other.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AnyMoreThan(GpuFloat32Vector2 other) =>
            GpuFloat32.IsMoreThan(X, other.X) | GpuFloat32.IsMoreThan(Y, other.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector2 EqualOrMoreThan(GpuFloat32Vector2 other) =>
            new GpuBoolVector2(GpuFloat32.IsEqualOrMoreThan(X, other.X), GpuFloat32.IsEqualOrMoreThan(Y, other.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AllEqualOrMoreThan(GpuFloat32Vector2 other) =>
            GpuFloat32.IsEqualOrMoreThan(X, other.X) & GpuFloat32.IsEqualOrMoreThan(Y, other.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AnyEqualOrMoreThan(GpuFloat32Vector2 other) =>
            GpuFloat32.IsEqualOrMoreThan(X, other.X) | GpuFloat32.IsEqualOrMoreThan(Y, other.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector2 LessThan(GpuFloat32Vector2 other) =>
            new GpuBoolVector2(GpuFloat32.IsLessThan(X, other.X), GpuFloat32.IsLessThan(Y, other.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AllLessThan(GpuFloat32Vector2 other) =>
            GpuFloat32.IsLessThan(X, other.X) & GpuFloat32.IsLessThan(Y, other.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AnyLessThan(GpuFloat32Vector2 other) =>
            GpuFloat32.IsLessThan(X, other.X) | GpuFloat32.IsLessThan(Y, other.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector2 EqualOrLessThan(GpuFloat32Vector2 other) =>
            new GpuBoolVector2(GpuFloat32.IsEqualOrLessThan(X, other.X), GpuFloat32.IsEqualOrLessThan(Y, other.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AllEqualOrLessThan(GpuFloat32Vector2 other) =>
            GpuFloat32.IsEqualOrLessThan(X, other.X) & GpuFloat32.IsEqualOrLessThan(Y, other.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AnyEqualOrLessThan(GpuFloat32Vector2 other) =>
            GpuFloat32.IsEqualOrLessThan(X, other.X) | GpuFloat32.IsEqualOrLessThan(Y, other.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector2 IsInteger() =>
            new GpuBoolVector2(GpuFloat32.IsInteger(X), GpuFloat32.IsInteger(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector2 IsEvenInteger() =>
            new GpuBoolVector2(GpuFloat32.IsEvenInteger(X), GpuFloat32.IsEvenInteger(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector2 IsOddInteger() =>
            new GpuBoolVector2(GpuFloat32.IsOddInteger(X), GpuFloat32.IsOddInteger(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector2 IsFinite() =>
            new GpuBoolVector2(GpuFloat32.IsFinite(X), GpuFloat32.IsFinite(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector2 IsInfinity() =>
            new GpuBoolVector2(GpuFloat32.IsInfinity(X), GpuFloat32.IsInfinity(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector2 IsNaN() =>
            new GpuBoolVector2(GpuFloat32.IsNaN(X), GpuFloat32.IsNaN(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector2 IsNegative() =>
            new GpuBoolVector2(GpuFloat32.IsNegative(X), GpuFloat32.IsNegative(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector2 IsPositive() =>
            new GpuBoolVector2(GpuFloat32.IsPositive(X), GpuFloat32.IsPositive(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector2 IsNegativeInfinity() =>
            new GpuBoolVector2(GpuFloat32.IsNegativeInfinity(X), GpuFloat32.IsNegativeInfinity(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector2 IsPositiveInfinity() =>
            new GpuBoolVector2(GpuFloat32.IsPositiveInfinity(X), GpuFloat32.IsPositiveInfinity(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Lerp(GpuFloat32Vector2 end, float amount) =>
            new GpuFloat32Vector2(GpuFloat32.Lerp(X, end.X, amount), GpuFloat32.Lerp(Y, end.Y, amount));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Lerp(GpuFloat32Vector2 end, GpuFloat32Vector2 amount) =>
            new GpuFloat32Vector2(GpuFloat32.Lerp(X, end.X, amount.X), GpuFloat32.Lerp(Y, end.Y, amount.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 InverseLerp(GpuFloat32Vector2 end, GpuFloat32Vector2 value) =>
            new GpuFloat32Vector2(GpuFloat32.InverseLerp(X, end.X, value.X), GpuFloat32.InverseLerp(Y, end.Y, value.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Barycentric(GpuFloat32Vector2 value2, GpuFloat32Vector2 value3, float amount1, float amount2) =>
            new GpuFloat32Vector2(GpuFloat32.Barycentric(X, value2.X, value3.X, amount1, amount2),
                                  GpuFloat32.Barycentric(Y, value2.Y, value3.Y, amount1, amount2));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Log() =>
            new GpuFloat32Vector2(GpuFloat32.Log(X), GpuFloat32.Log(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Log2() =>
            new GpuFloat32Vector2(GpuFloat32.Log2(X), GpuFloat32.Log2(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Max(GpuFloat32Vector2 other) =>
            new GpuFloat32Vector2(GpuFloat32.Max(X, other.X), GpuFloat32.Max(Y, other.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 MaxMagnitude(GpuFloat32Vector2 other) =>
            new GpuFloat32Vector2(GpuFloat32.MaxMagnitude(X, other.X), GpuFloat32.MaxMagnitude(Y, other.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Min(GpuFloat32Vector2 other) =>
            new GpuFloat32Vector2(GpuFloat32.Min(X, other.X), GpuFloat32.Min(Y, other.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 MinMagnitude(GpuFloat32Vector2 other) =>
            new GpuFloat32Vector2(GpuFloat32.MinMagnitude(X, other.X), GpuFloat32.MinMagnitude(Y, other.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Multiply(GpuFloat32Vector2 other) =>
            new GpuFloat32Vector2(X * other.X, Y * other.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Multiply(float scalar) =>
            new GpuFloat32Vector2(X * scalar, Y * scalar);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 MultiplyAdd(GpuFloat32Vector2 b, GpuFloat32Vector2 c) =>
            new GpuFloat32Vector2(GpuFloat32.FusedMultiplyAdd(X, b.X, c.X),
                                  GpuFloat32.FusedMultiplyAdd(Y, b.Y, c.Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Negate() =>
            new GpuFloat32Vector2(-X, -Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool None(float value) => X != value & Y != value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 OnesComplement() =>
            new GpuFloat32Vector2(GpuFloat32.OnesComplement(X), GpuFloat32.OnesComplement(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Round() =>
            new GpuFloat32Vector2(GpuFloat32.Round(X), GpuFloat32.Round(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Round(MidpointRounding mode) =>
            new GpuFloat32Vector2(MathF.Round(X, mode), MathF.Round(Y, mode));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Shuffle(byte xIndex, byte yIndex) =>
            new GpuFloat32Vector2(this[xIndex], this[yIndex]);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (GpuFloat32Vector2 Cos, GpuFloat32Vector2 Sin) CosSin() => (Cos(), Sin());

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (GpuFloat32Vector2 Sin, GpuFloat32Vector2 Cos) SinCos() => (Sin(), Cos());

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 SquareRoot() =>
            new GpuFloat32Vector2(GpuFloat32.SquareRoot(X), GpuFloat32.SquareRoot(Y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector2 Subtract(GpuFloat32Vector2 other) =>
            new GpuFloat32Vector2(X - other.X, Y - other.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int IndexOf(float value)
        {
            if (X == value) return 0;
            if (Y == value) return 1;
            return -1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int LastIndexOf(float value)
        {
            if (Y == value) return 1;
            if (X == value) return 0;
            return -1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Length() => GpuFloat32.Sqrt(X * X + Y * Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float LengthSquared() => X * X + Y * Y;

        // ------------------------------------------------------------------------
        // Equality and hashing
        // ------------------------------------------------------------------------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(GpuFloat32Vector2 other) => X == other.X & Y == other.Y;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override bool Equals([NotNullWhen(true)] object? obj)
        {
            if (obj is GpuFloat32Vector2 other)
                return Equals(other);

            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => HashCode.Combine(X, Y);

        // ------------------------------------------------------------------------
        // Formatting
        // ------------------------------------------------------------------------

        public override string ToString() => ToString("G", CultureInfo.CurrentCulture);

        public string ToString([StringSyntax(StringSyntaxAttribute.NumericFormat)] string? format) =>
            ToString(format, CultureInfo.CurrentCulture);

        public string ToString([StringSyntax(StringSyntaxAttribute.NumericFormat)] string? format, IFormatProvider? formatProvider)
        {
            string separator = NumberFormatInfo.GetInstance(formatProvider).NumberGroupSeparator;
            DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(literalLength: 4 + separator.Length, formattedCount: 2, formatProvider, stackalloc char[256]);
            handler.AppendLiteral("<");
            handler.AppendFormatted(X, format);
            handler.AppendLiteral(separator);
            handler.AppendLiteral(" ");
            handler.AppendFormatted(Y, format);
            handler.AppendLiteral(">");
            return handler.ToStringAndClear();
        }
    }
}