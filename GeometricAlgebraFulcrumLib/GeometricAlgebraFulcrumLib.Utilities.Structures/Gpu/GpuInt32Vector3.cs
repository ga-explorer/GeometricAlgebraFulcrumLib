using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

[StructLayout(LayoutKind.Sequential, Pack = 4, Size = 12)]
public readonly struct GpuInt32Vector3 :
    IEquatable<GpuInt32Vector3>,
    IFormattable
{
    internal const int Alignment = 12;
    internal const int ElementCount = 3;

    // ------------------------------------------------------------------------
    // Static properties
    // ------------------------------------------------------------------------

    public static GpuInt32Vector3 Zero
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => default;
    }

    public static GpuInt32Vector3 One
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(1);
    }

    public static GpuInt32Vector3 MinusOne
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(-1);
    }

    public static GpuInt32Vector3 UnitX
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(1, 0, 0);
    }

    public static GpuInt32Vector3 UnitY
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(0, 1, 0);
    }

    public static GpuInt32Vector3 UnitZ
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(0, 0, 1);
    }

    public static GpuInt32Vector3 MaxValue
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(int.MaxValue);
    }

    public static GpuInt32Vector3 MinValue
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(int.MinValue);
    }

    public static GpuInt32Vector3 AllBitsSet
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(-1);
    }

    // ------------------------------------------------------------------------
    // Static factory methods
    // ------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 Create(int value)
        => new GpuInt32Vector3(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 Create(int x, int y, int z)
        => new GpuInt32Vector3(x, y, z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 Create(ReadOnlySpan<int> values)
        => new GpuInt32Vector3(values);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 Create(GpuInt32Vector2 vector, int z)
        => new GpuInt32Vector3(vector, z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 CreateX(int x)
        => new GpuInt32Vector3(x, 0, 0);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 CreateY(int y)
        => new GpuInt32Vector3(0, y, 0);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 CreateZ(int z)
        => new GpuInt32Vector3(0, 0, z);

    // ------------------------------------------------------------------------
    // Static reduction & logic (element‑wise comparisons and reductions)
    // ------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 Equals(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuBoolVector3(left.X == right.X, left.Y == right.Y, left.Z == right.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 LessThan(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuBoolVector3(left.X < right.X, left.Y < right.Y, left.Z < right.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 EqualOrLessThan(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuBoolVector3(left.X <= right.X, left.Y <= right.Y, left.Z <= right.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 MoreThan(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuBoolVector3(left.X > right.X, left.Y > right.Y, left.Z > right.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 EqualOrMoreThan(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuBoolVector3(left.X >= right.X, left.Y >= right.Y, left.Z >= right.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AllEquals(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => left.X == right.X & left.Y == right.Y & left.Z == right.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AnyEquals(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => left.X == right.X | left.Y == right.Y | left.Z == right.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AllMoreThan(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => left.X > right.X & left.Y > right.Y & left.Z > right.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AnyMoreThan(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => left.X > right.X | left.Y > right.Y | left.Z > right.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AllEqualOrMoreThan(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => left.X >= right.X & left.Y >= right.Y & left.Z >= right.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AnyEqualOrMoreThan(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => left.X >= right.X | left.Y >= right.Y | left.Z >= right.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AllLessThan(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => left.X < right.X & left.Y < right.Y & left.Z < right.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AnyLessThan(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => left.X < right.X | left.Y < right.Y | left.Z < right.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AllEqualOrLessThan(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => left.X <= right.X & left.Y <= right.Y & left.Z <= right.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AnyEqualOrLessThan(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => left.X <= right.X | left.Y <= right.Y | left.Z <= right.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool All(GpuInt32Vector3 vector, int value)
        => vector.X == value & vector.Y == value & vector.Z == value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Any(GpuInt32Vector3 vector, int value)
        => vector.X == value | vector.Y == value | vector.Z == value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool None(GpuInt32Vector3 vector, int value)
        => vector.X != value & vector.Y != value & vector.Z != value;

    // ------------------------------------------------------------------------
    // Static math & bitwise functions
    // ------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 Abs(GpuInt32Vector3 vector)
        => new GpuInt32Vector3(
            Math.Abs(vector.X),
            Math.Abs(vector.Y),
            Math.Abs(vector.Z)
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 Add(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(
            left.X + right.X,
            left.Y + right.Y,
            left.Z + right.Z
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 AndNot(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(
            left.X & ~right.X,
            left.Y & ~right.Y,
            left.Z & ~right.Z
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 OrNot(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(
            left.X | ~right.X,
            left.Y | ~right.Y,
            left.Z | ~right.Z
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 BitwiseAndNot(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => AndNot(left, right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 BitwiseAnd(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(
            left.X & right.X,
            left.Y & right.Y,
            left.Z & right.Z
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 BitwiseOr(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(
            left.X | right.X,
            left.Y | right.Y,
            left.Z | right.Z
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 Clamp(GpuInt32Vector3 value, GpuInt32Vector3 min, GpuInt32Vector3 max)
        => Min(Max(value, min), max);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 Divide(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(
            left.X / right.X,
            left.Y / right.Y,
            left.Z / right.Z
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 Divide(GpuInt32Vector3 left, int right)
        => new GpuInt32Vector3(
            left.X / right,
            left.Y / right,
            left.Z / right
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static long Dot(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => (long)left.X * right.X +
           (long)left.Y * right.Y +
           (long)left.Z * right.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 Max(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(
            left.X > right.X ? left.X : right.X,
            left.Y > right.Y ? left.Y : right.Y,
            left.Z > right.Z ? left.Z : right.Z
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 Min(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(
            left.X < right.X ? left.X : right.X,
            left.Y < right.Y ? left.Y : right.Y,
            left.Z < right.Z ? left.Z : right.Z
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 Multiply(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(
            left.X * right.X,
            left.Y * right.Y,
            left.Z * right.Z
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 Multiply(GpuInt32Vector3 left, int right)
        => new GpuInt32Vector3(
            left.X * right,
            left.Y * right,
            left.Z * right
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 Multiply(int left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(
            left * right.X,
            left * right.Y,
            left * right.Z
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 MultiplyAdd(GpuInt32Vector3 a, GpuInt32Vector3 b, GpuInt32Vector3 c)
        => new GpuInt32Vector3(
            a.X * b.X + c.X,
            a.Y * b.Y + c.Y,
            a.Z * b.Z + c.Z
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 Negate(GpuInt32Vector3 value)
        => new GpuInt32Vector3(-value.X, -value.Y, -value.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 OnesComplement(GpuInt32Vector3 vector)
        => new GpuInt32Vector3(~vector.X, ~vector.Y, ~vector.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 Sign(GpuInt32Vector3 vector)
        => new GpuInt32Vector3(
            vector.X > 0 ? 1 : vector.X < 0 ? -1 : 0,
            vector.Y > 0 ? 1 : vector.Y < 0 ? -1 : 0,
            vector.Z > 0 ? 1 : vector.Z < 0 ? -1 : 0
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 RotateLeft(GpuInt32Vector3 vector, int count)
        => new GpuInt32Vector3(
            (vector.X << count) | (vector.X >>> (32 - count)),
            (vector.Y << count) | (vector.Y >>> (32 - count)),
            (vector.Z << count) | (vector.Z >>> (32 - count))
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 RotateRight(GpuInt32Vector3 vector, int count)
        => new GpuInt32Vector3(
            (vector.X >>> count) | (vector.X << (32 - count)),
            (vector.Y >>> count) | (vector.Y << (32 - count)),
            (vector.Z >>> count) | (vector.Z << (32 - count))
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 Shuffle(GpuInt32Vector3 vector, byte xIndex, byte yIndex, byte zIndex)
        => new GpuInt32Vector3(
            vector[xIndex],
            vector[yIndex],
            vector[zIndex]
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Distance(GpuInt32Vector3 value1, GpuInt32Vector3 value2)
        => GpuFloat32.Sqrt(DistanceSquared(value1, value2));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static long DistanceSquared(GpuInt32Vector3 value1, GpuInt32Vector3 value2)
    {
        long dx = (long)value1.X - value2.X;
        long dy = (long)value1.Y - value2.Y;
        long dz = (long)value1.Z - value2.Z;
        return dx * dx + dy * dy + dz * dz;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Length(GpuInt32Vector3 vector)
        => GpuFloat32.Sqrt(LengthSquared(vector));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static long LengthSquared(GpuInt32Vector3 vector)
        => (long)vector.X * vector.X +
           (long)vector.Y * vector.Y +
           (long)vector.Z * vector.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int IndexOf(GpuInt32Vector3 vector, int value)
    {
        if (vector.X == value) return 0;
        if (vector.Y == value) return 1;
        if (vector.Z == value) return 2;
        return -1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int LastIndexOf(GpuInt32Vector3 vector, int value)
    {
        if (vector.Z == value) return 2;
        if (vector.Y == value) return 1;
        if (vector.X == value) return 0;
        return -1;
    }

    // ------------------------------------------------------------------------
    // Static conversions
    // ------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuFloat32Vector3 ToFloat32Vector(GpuInt32Vector3 vector)
        => new GpuFloat32Vector3(vector.X, vector.Y, vector.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 ToBoolVector(GpuInt32Vector3 vector)
        => new GpuBoolVector3(vector.X != 0, vector.Y != 0, vector.Z != 0);

    // ------------------------------------------------------------------------
    // Implicit conversions
    // ------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator GpuInt32Vector3((int x, int y, int z) tuple)
        => new GpuInt32Vector3(tuple.x, tuple.y, tuple.z);

    // ------------------------------------------------------------------------
    // Operators
    // ------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator +(GpuInt32Vector3 value) => value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator -(GpuInt32Vector3 value)
        => new GpuInt32Vector3(-value.X, -value.Y, -value.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator +(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(left.X + right.X, left.Y + right.Y, left.Z + right.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator -(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(left.X - right.X, left.Y - right.Y, left.Z - right.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator *(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(left.X * right.X, left.Y * right.Y, left.Z * right.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator *(GpuInt32Vector3 left, int right)
        => new GpuInt32Vector3(left.X * right, left.Y * right, left.Z * right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator *(int left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(left * right.X, left * right.Y, left * right.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator /(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(left.X / right.X, left.Y / right.Y, left.Z / right.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator /(GpuInt32Vector3 left, int right)
        => new GpuInt32Vector3(left.X / right, left.Y / right, left.Z / right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator %(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(left.X % right.X, left.Y % right.Y, left.Z % right.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator ++(GpuInt32Vector3 value)
        => new GpuInt32Vector3(value.X + 1, value.Y + 1, value.Z + 1);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator --(GpuInt32Vector3 value)
        => new GpuInt32Vector3(value.X - 1, value.Y - 1, value.Z - 1);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator ~(GpuInt32Vector3 value)
        => new GpuInt32Vector3(~value.X, ~value.Y, ~value.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator &(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(left.X & right.X, left.Y & right.Y, left.Z & right.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator |(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(left.X | right.X, left.Y | right.Y, left.Z | right.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator ^(GpuInt32Vector3 left, GpuInt32Vector3 right)
        => new GpuInt32Vector3(left.X ^ right.X, left.Y ^ right.Y, left.Z ^ right.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator <<(GpuInt32Vector3 value, int shiftAmount)
        => new GpuInt32Vector3(value.X << shiftAmount, value.Y << shiftAmount, value.Z << shiftAmount);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator >>(GpuInt32Vector3 value, int shiftAmount)
        => new GpuInt32Vector3(value.X >> shiftAmount, value.Y >> shiftAmount, value.Z >> shiftAmount);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 operator >>>(GpuInt32Vector3 value, int shiftAmount)
        => new GpuInt32Vector3(value.X >>> shiftAmount, value.Y >>> shiftAmount, value.Z >>> shiftAmount);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(GpuInt32Vector3 left, GpuInt32Vector3 right) => left.Equals(right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator !=(GpuInt32Vector3 left, GpuInt32Vector3 right) => !left.Equals(right);

    // ------------------------------------------------------------------------
    // Fields
    // ------------------------------------------------------------------------

    public readonly int X;
    public readonly int Y;
    public readonly int Z;

    // ------------------------------------------------------------------------
    // 2-element swizzles (GpuInt32Vector2)
    // ------------------------------------------------------------------------

    public GpuInt32Vector2 Xx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector2(X, X);
    }

    public GpuInt32Vector2 Xy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector2(X, Y);
    }

    public GpuInt32Vector2 Xz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector2(X, Z);
    }

    public GpuInt32Vector2 Yx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector2(Y, X);
    }

    public GpuInt32Vector2 Yy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector2(Y, Y);
    }

    public GpuInt32Vector2 Yz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector2(Y, Z);
    }

    public GpuInt32Vector2 Zx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector2(Z, X);
    }

    public GpuInt32Vector2 Zy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector2(Z, Y);
    }

    public GpuInt32Vector2 Zz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector2(Z, Z);
    }

    // ------------------------------------------------------------------------
    // 3-element swizzles (GpuInt32Vector3)
    // ------------------------------------------------------------------------

    public GpuInt32Vector3 Xxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(X, X, X);
    }

    public GpuInt32Vector3 Xxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(X, X, Y);
    }

    public GpuInt32Vector3 Xxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(X, X, Z);
    }

    public GpuInt32Vector3 Xyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(X, Y, X);
    }

    public GpuInt32Vector3 Xyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(X, Y, Y);
    }

    public GpuInt32Vector3 Xyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(X, Y, Z);
    }

    public GpuInt32Vector3 Xzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(X, Z, X);
    }

    public GpuInt32Vector3 Xzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(X, Z, Y);
    }

    public GpuInt32Vector3 Xzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(X, Z, Z);
    }

    public GpuInt32Vector3 Yxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(Y, X, X);
    }

    public GpuInt32Vector3 Yxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(Y, X, Y);
    }

    public GpuInt32Vector3 Yxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(Y, X, Z);
    }

    public GpuInt32Vector3 Yyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(Y, Y, X);
    }

    public GpuInt32Vector3 Yyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(Y, Y, Y);
    }

    public GpuInt32Vector3 Yyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(Y, Y, Z);
    }

    public GpuInt32Vector3 Yzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(Y, Z, X);
    }

    public GpuInt32Vector3 Yzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(Y, Z, Y);
    }

    public GpuInt32Vector3 Yzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(Y, Z, Z);
    }

    public GpuInt32Vector3 Zxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(Z, X, X);
    }

    public GpuInt32Vector3 Zxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(Z, X, Y);
    }

    public GpuInt32Vector3 Zxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(Z, X, Z);
    }

    public GpuInt32Vector3 Zyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(Z, Y, X);
    }

    public GpuInt32Vector3 Zyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(Z, Y, Y);
    }

    public GpuInt32Vector3 Zyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(Z, Y, Z);
    }

    public GpuInt32Vector3 Zzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(Z, Z, X);
    }

    public GpuInt32Vector3 Zzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(Z, Z, Y);
    }

    public GpuInt32Vector3 Zzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector3(Z, Z, Z);
    }

    // ------------------------------------------------------------------------
    // Indexer
    // ------------------------------------------------------------------------

    public int this[int index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => GetElement(index);
    }

    // ------------------------------------------------------------------------
    // Constructors
    // ------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3(int x, int y, int z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3(int value)
        : this(value, value, value)
    {
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3(ReadOnlySpan<int> values)
        : this(values[0], values[1], values[2])
    {
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3(GpuInt32Vector2 value, int z)
        : this(value.X, value.Y, z)
    {
    }

    // ------------------------------------------------------------------------
    // Instance methods
    // ------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out int x, out int y, out int z)
    {
        x = X;
        y = Y;
        z = Z;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetElement(int index)
    {
        return index switch
        {
            0 => X,
            1 => Y,
            2 => Z,
            _ => 0
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 WithElement(int index, int value)
    {
        return index switch
        {
            0 => new GpuInt32Vector3(value, Y, Z),
            1 => new GpuInt32Vector3(X, value, Z),
            2 => new GpuInt32Vector3(X, Y, value),
            _ => this
        };
    }

    // Reductions

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Sum() => X + Y + Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Product() => X * Y * Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int MinElement()
    {
        int minXy = X < Y ? X : Y;
        return minXy < Z ? minXy : Z;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int MaxElement()
    {
        int maxXy = X > Y ? X : Y;
        return maxXy > Z ? maxXy : Z;
    }

    // Comparison instance methods

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector3 ElementWiseEquals(GpuInt32Vector3 other)
        => new GpuBoolVector3(X == other.X, Y == other.Y, Z == other.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AnyEquals(GpuInt32Vector3 other)
        => X == other.X | Y == other.Y | Z == other.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector3 MoreThan(GpuInt32Vector3 other)
        => new GpuBoolVector3(X > other.X, Y > other.Y, Z > other.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AllMoreThan(GpuInt32Vector3 other)
        => X > other.X & Y > other.Y & Z > other.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AnyMoreThan(GpuInt32Vector3 other)
        => X > other.X | Y > other.Y | Z > other.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector3 EqualOrMoreThan(GpuInt32Vector3 other)
        => new GpuBoolVector3(X >= other.X, Y >= other.Y, Z >= other.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AllEqualOrMoreThan(GpuInt32Vector3 other)
        => X >= other.X & Y >= other.Y & Z >= other.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AnyEqualOrMoreThan(GpuInt32Vector3 other)
        => X >= other.X | Y >= other.Y | Z >= other.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector3 LessThan(GpuInt32Vector3 other)
        => new GpuBoolVector3(X < other.X, Y < other.Y, Z < other.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AllLessThan(GpuInt32Vector3 other)
        => X < other.X & Y < other.Y & Z < other.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AnyLessThan(GpuInt32Vector3 other)
        => X < other.X | Y < other.Y | Z < other.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector3 EqualOrLessThan(GpuInt32Vector3 other)
        => new GpuBoolVector3(X <= other.X, Y <= other.Y, Z <= other.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AllEqualOrLessThan(GpuInt32Vector3 other)
        => X <= other.X & Y <= other.Y & Z <= other.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AnyEqualOrLessThan(GpuInt32Vector3 other)
        => X <= other.X | Y <= other.Y | Z <= other.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool All(int value) => X == value & Y == value & Z == value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Any(int value) => X == value | Y == value | Z == value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool None(int value) => X != value & Y != value & Z != value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsZero() => X == 0 & Y == 0 & Z == 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector3 IsNegative()
        => new GpuBoolVector3(X < 0, Y < 0, Z < 0);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector3 IsPositive()
        => new GpuBoolVector3(X > 0, Y > 0, Z > 0);

    // Math instance methods

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 Abs() => Abs(this);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 Add(GpuInt32Vector3 other) => Add(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 AndNot(GpuInt32Vector3 other) => AndNot(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 OrNot(GpuInt32Vector3 other) => OrNot(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 BitwiseAndNot(GpuInt32Vector3 other) => BitwiseAndNot(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 BitwiseAnd(GpuInt32Vector3 other) => BitwiseAnd(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 BitwiseOr(GpuInt32Vector3 other) => BitwiseOr(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 Clamp(GpuInt32Vector3 min, GpuInt32Vector3 max) => Clamp(this, min, max);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 Divide(GpuInt32Vector3 other) => Divide(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 Divide(int divisor) => Divide(this, divisor);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 Max(GpuInt32Vector3 other) => Max(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 Min(GpuInt32Vector3 other) => Min(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 Multiply(GpuInt32Vector3 other) => Multiply(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 Multiply(int scalar) => Multiply(this, scalar);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 MultiplyAdd(GpuInt32Vector3 b, GpuInt32Vector3 c) => MultiplyAdd(this, b, c);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 Negate() => Negate(this);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 OnesComplement() => OnesComplement(this);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 Sign() => Sign(this);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 RotateLeft(int count) => RotateLeft(this, count);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 RotateRight(int count) => RotateRight(this, count);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 Shuffle(byte xIndex, byte yIndex, byte zIndex)
        => Shuffle(this, xIndex, yIndex, zIndex);

    // Geometric instance methods

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long LengthSquared() => (long)X * X + (long)Y * Y + (long)Z * Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public float Length() => GpuFloat32.Sqrt(LengthSquared());

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public float DistanceTo(GpuInt32Vector3 other)
        => Distance(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long DistanceSquaredTo(GpuInt32Vector3 other)
        => DistanceSquared(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long Dot(GpuInt32Vector3 other) => Dot(this, other);

    // Search instance methods

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int IndexOf(int value)
    {
        if (X == value) return 0;
        if (Y == value) return 1;
        if (Z == value) return 2;
        return -1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int LastIndexOf(int value)
    {
        if (Z == value) return 2;
        if (Y == value) return 1;
        if (X == value) return 0;
        return -1;
    }

    // Conversions

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuFloat32Vector3 ToFloat32Vector() => new GpuFloat32Vector3(X, Y, Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector3 ToBoolVector() => new GpuBoolVector3(X != 0, Y != 0, Z != 0);

    // CopyTo

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CopyTo(int[] array)
    {
        array[0] = X;
        array[1] = Y;
        array[2] = Z;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CopyTo(int[] array, int index)
    {
        array[index] = X;
        array[index + 1] = Y;
        array[index + 2] = Z;
    }

    // ------------------------------------------------------------------------
    // Equality and hashing
    // ------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(GpuInt32Vector3 other)
    {
        return X == other.X & Y == other.Y & Z == other.Z;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Equals([NotNullWhen(true)] object? obj)
    {
        if (obj is GpuInt32Vector3 other)
            return Equals(other);
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override int GetHashCode()
    {
        return HashCode.Combine(X, Y, Z);
    }

    // ------------------------------------------------------------------------
    // Formatting
    // ------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        string separator = NumberFormatInfo.GetInstance(formatProvider).NumberGroupSeparator;
        DefaultInterpolatedStringHandler handler =
            new DefaultInterpolatedStringHandler(
                literalLength: 4 + (separator.Length * 2),
                formattedCount: 3,
                formatProvider,
                stackalloc char[512]);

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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override string ToString()
    {
        return ToString("G", CultureInfo.CurrentCulture);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string ToString(string? format)
    {
        return ToString(format, CultureInfo.CurrentCulture);
    }
}