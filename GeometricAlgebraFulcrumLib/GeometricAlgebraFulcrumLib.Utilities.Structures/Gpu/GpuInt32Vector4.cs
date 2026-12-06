using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

[StructLayout(LayoutKind.Sequential, Pack = 4, Size = 16)]
public readonly partial struct GpuInt32Vector4
    : IEquatable<GpuInt32Vector4>, IFormattable
{
    internal const int Alignment = 16;
    internal const int ElementCount = 4;

    // ------------------------------------------------------------------------
    // Static Properties
    // ------------------------------------------------------------------------

    public static GpuInt32Vector4 Zero
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => default;
    }

    public static GpuInt32Vector4 One
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector4(1);
    }

    public static GpuInt32Vector4 MinusOne
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector4(-1);
    }

    public static GpuInt32Vector4 UnitX
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector4(1, 0, 0, 0);
    }

    public static GpuInt32Vector4 UnitY
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector4(0, 1, 0, 0);
    }

    public static GpuInt32Vector4 UnitZ
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector4(0, 0, 1, 0);
    }

    public static GpuInt32Vector4 UnitW
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector4(0, 0, 0, 1);
    }

    public static GpuInt32Vector4 MaxValue
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector4(int.MaxValue);
    }

    public static GpuInt32Vector4 MinValue
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector4(int.MinValue);
    }

    /// <summary>Gets a vector with all bits set to <c>1</c> (i.e. <c>-1</c> in each component).</summary>
    public static GpuInt32Vector4 AllBitsSet
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector4(-1);
    }

    // ------------------------------------------------------------------------
    // Static Factory Methods
    // ------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Create(int value) => new GpuInt32Vector4(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Create(int x, int y, int z, int w) => new GpuInt32Vector4(x, y, z, w);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Create(ReadOnlySpan<int> values) => new GpuInt32Vector4(values);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Create(GpuInt32Vector2 vector, int z, int w) => new GpuInt32Vector4(vector, z, w);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Create(GpuInt32Vector3 vector, int w) => new GpuInt32Vector4(vector, w);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 CreateX(int x) => new GpuInt32Vector4(x, 0, 0, 0);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 CreateY(int y) => new GpuInt32Vector4(0, y, 0, 0);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 CreateZ(int z) => new GpuInt32Vector4(0, 0, z, 0);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 CreateW(int w) => new GpuInt32Vector4(0, 0, 0, w);

    // ------------------------------------------------------------------------
    // Static Arithmetic & Logic
    // ------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Abs(GpuInt32Vector4 vector)
        => new GpuInt32Vector4(Math.Abs(vector.X), Math.Abs(vector.Y), Math.Abs(vector.Z), Math.Abs(vector.W));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Add(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(left.X + right.X, left.Y + right.Y, left.Z + right.Z, left.W + right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool All(GpuInt32Vector4 vector, int value)
        => vector.X == value & vector.Y == value & vector.Z == value & vector.W == value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AllEquals(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => left.X == right.X & left.Y == right.Y & left.Z == right.Z & left.W == right.W;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AllEqualOrLessThan(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => left.X <= right.X & left.Y <= right.Y & left.Z <= right.Z & left.W <= right.W;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AllEqualOrMoreThan(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => left.X >= right.X & left.Y >= right.Y & left.Z >= right.Z & left.W >= right.W;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AllLessThan(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => left.X < right.X & left.Y < right.Y & left.Z < right.Z & left.W < right.W;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AllMoreThan(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => left.X > right.X & left.Y > right.Y & left.Z > right.Z & left.W > right.W;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Any(GpuInt32Vector4 vector, int value)
        => vector.X == value | vector.Y == value | vector.Z == value | vector.W == value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AnyEquals(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => left.X == right.X | left.Y == right.Y | left.Z == right.Z | left.W == right.W;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AnyEqualOrLessThan(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => left.X <= right.X | left.Y <= right.Y | left.Z <= right.Z | left.W <= right.W;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AnyEqualOrMoreThan(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => left.X >= right.X | left.Y >= right.Y | left.Z >= right.Z | left.W >= right.W;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AnyLessThan(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => left.X < right.X | left.Y < right.Y | left.Z < right.Z | left.W < right.W;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AnyMoreThan(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => left.X > right.X | left.Y > right.Y | left.Z > right.Z | left.W > right.W;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 AndNot(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(left.X & ~right.X, left.Y & ~right.Y, left.Z & ~right.Z, left.W & ~right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 BitwiseAnd(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(left.X & right.X, left.Y & right.Y, left.Z & right.Z, left.W & right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 BitwiseAndNot(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => AndNot(left, right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 BitwiseOr(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(left.X | right.X, left.Y | right.Y, left.Z | right.Z, left.W | right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Clamp(GpuInt32Vector4 value, GpuInt32Vector4 min, GpuInt32Vector4 max)
        => Min(Max(value, min), max);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Distance(GpuInt32Vector4 value1, GpuInt32Vector4 value2)
        => GpuFloat32.Sqrt(DistanceSquared(value1, value2));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static long DistanceSquared(GpuInt32Vector4 value1, GpuInt32Vector4 value2)
    {
        long dx = (long)value1.X - value2.X;
        long dy = (long)value1.Y - value2.Y;
        long dz = (long)value1.Z - value2.Z;
        long dw = (long)value1.W - value2.W;
        return dx * dx + dy * dy + dz * dz + dw * dw;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Divide(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(left.X / right.X, left.Y / right.Y, left.Z / right.Z, left.W / right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Divide(GpuInt32Vector4 left, int right)
        => new GpuInt32Vector4(left.X / right, left.Y / right, left.Z / right, left.W / right);

    /// <summary>Computes the dot product using 64‑bit accumulation to prevent overflow.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static long Dot(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => (long)left.X * right.X + (long)left.Y * right.Y + (long)left.Z * right.Z + (long)left.W * right.W;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector4 EqualOrLessThan(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuBoolVector4(left.X <= right.X, left.Y <= right.Y, left.Z <= right.Z, left.W <= right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector4 EqualOrMoreThan(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuBoolVector4(left.X >= right.X, left.Y >= right.Y, left.Z >= right.Z, left.W >= right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector4 Equals(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuBoolVector4(left.X == right.X, left.Y == right.Y, left.Z == right.Z, left.W == right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int IndexOf(GpuInt32Vector4 vector, int value)
    {
        if (vector.X == value) return 0;
        if (vector.Y == value) return 1;
        if (vector.Z == value) return 2;
        if (vector.W == value) return 3;
        return -1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int LastIndexOf(GpuInt32Vector4 vector, int value)
    {
        if (vector.W == value) return 3;
        if (vector.Z == value) return 2;
        if (vector.Y == value) return 1;
        if (vector.X == value) return 0;
        return -1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Length(GpuInt32Vector4 vector)
        => GpuFloat32.Sqrt(LengthSquared(vector));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static long LengthSquared(GpuInt32Vector4 vector)
        => (long)vector.X * vector.X + (long)vector.Y * vector.Y + (long)vector.Z * vector.Z + (long)vector.W * vector.W;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector4 LessThan(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuBoolVector4(left.X < right.X, left.Y < right.Y, left.Z < right.Z, left.W < right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Max(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(
            left.X > right.X ? left.X : right.X,
            left.Y > right.Y ? left.Y : right.Y,
            left.Z > right.Z ? left.Z : right.Z,
            left.W > right.W ? left.W : right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Min(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(
            left.X < right.X ? left.X : right.X,
            left.Y < right.Y ? left.Y : right.Y,
            left.Z < right.Z ? left.Z : right.Z,
            left.W < right.W ? left.W : right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector4 MoreThan(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuBoolVector4(left.X > right.X, left.Y > right.Y, left.Z > right.Z, left.W > right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Multiply(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(left.X * right.X, left.Y * right.Y, left.Z * right.Z, left.W * right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Multiply(GpuInt32Vector4 left, int right)
        => new GpuInt32Vector4(left.X * right, left.Y * right, left.Z * right, left.W * right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Multiply(int left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(left * right.X, left * right.Y, left * right.Z, left * right.W);

    /// <summary>Computes (a * b) + c element‑wise.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 MultiplyAdd(GpuInt32Vector4 a, GpuInt32Vector4 b, GpuInt32Vector4 c)
        => new GpuInt32Vector4(a.X * b.X + c.X, a.Y * b.Y + c.Y, a.Z * b.Z + c.Z, a.W * b.W + c.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Negate(GpuInt32Vector4 value)
        => new GpuInt32Vector4(-value.X, -value.Y, -value.Z, -value.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool None(GpuInt32Vector4 vector, int value)
        => vector.X != value & vector.Y != value & vector.Z != value & vector.W != value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 OnesComplement(GpuInt32Vector4 vector)
        => new GpuInt32Vector4(~vector.X, ~vector.Y, ~vector.Z, ~vector.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 OrNot(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(left.X | ~right.X, left.Y | ~right.Y, left.Z | ~right.Z, left.W | ~right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 RotateLeft(GpuInt32Vector4 vector, int count)
        => new GpuInt32Vector4(
            (vector.X << count) | (vector.X >>> (32 - count)),
            (vector.Y << count) | (vector.Y >>> (32 - count)),
            (vector.Z << count) | (vector.Z >>> (32 - count)),
            (vector.W << count) | (vector.W >>> (32 - count)));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 RotateRight(GpuInt32Vector4 vector, int count)
        => new GpuInt32Vector4(
            (vector.X >>> count) | (vector.X << (32 - count)),
            (vector.Y >>> count) | (vector.Y << (32 - count)),
            (vector.Z >>> count) | (vector.Z << (32 - count)),
            (vector.W >>> count) | (vector.W << (32 - count)));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Sign(GpuInt32Vector4 vector)
        => new GpuInt32Vector4(
            vector.X > 0 ? 1 : vector.X < 0 ? -1 : 0,
            vector.Y > 0 ? 1 : vector.Y < 0 ? -1 : 0,
            vector.Z > 0 ? 1 : vector.Z < 0 ? -1 : 0,
            vector.W > 0 ? 1 : vector.W < 0 ? -1 : 0);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Shuffle(GpuInt32Vector4 vector, byte xIndex, byte yIndex, byte zIndex, byte wIndex)
        => new GpuInt32Vector4(vector[xIndex], vector[yIndex], vector[zIndex], vector[wIndex]);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Subtract(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(left.X - right.X, left.Y - right.Y, left.Z - right.Z, left.W - right.W);

    // ------------------------------------------------------------------------
    // Static Conversions
    // ------------------------------------------------------------------------
    // (No static conversions beyond implicit operators; they are placed below.)

    // ------------------------------------------------------------------------
    // Implicit Conversions
    // ------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator GpuInt32Vector4((int x, int y, int z, int w) tuple)
        => new GpuInt32Vector4(tuple.x, tuple.y, tuple.z, tuple.w);

    // ------------------------------------------------------------------------
    // Operators
    // ------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator +(GpuInt32Vector4 value) => value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator -(GpuInt32Vector4 value)
        => new GpuInt32Vector4(-value.X, -value.Y, -value.Z, -value.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator +(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(left.X + right.X, left.Y + right.Y, left.Z + right.Z, left.W + right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator -(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(left.X - right.X, left.Y - right.Y, left.Z - right.Z, left.W - right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator *(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(left.X * right.X, left.Y * right.Y, left.Z * right.Z, left.W * right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator *(GpuInt32Vector4 left, int right)
        => new GpuInt32Vector4(left.X * right, left.Y * right, left.Z * right, left.W * right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator *(int left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(left * right.X, left * right.Y, left * right.Z, left * right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator /(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(left.X / right.X, left.Y / right.Y, left.Z / right.Z, left.W / right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator /(GpuInt32Vector4 left, int right)
        => new GpuInt32Vector4(left.X / right, left.Y / right, left.Z / right, left.W / right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator %(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(left.X % right.X, left.Y % right.Y, left.Z % right.Z, left.W % right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator ++(GpuInt32Vector4 value)
        => new GpuInt32Vector4(value.X + 1, value.Y + 1, value.Z + 1, value.W + 1);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator --(GpuInt32Vector4 value)
        => new GpuInt32Vector4(value.X - 1, value.Y - 1, value.Z - 1, value.W - 1);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator ~(GpuInt32Vector4 value)
        => new GpuInt32Vector4(~value.X, ~value.Y, ~value.Z, ~value.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator &(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(left.X & right.X, left.Y & right.Y, left.Z & right.Z, left.W & right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator |(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(left.X | right.X, left.Y | right.Y, left.Z | right.Z, left.W | right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator ^(GpuInt32Vector4 left, GpuInt32Vector4 right)
        => new GpuInt32Vector4(left.X ^ right.X, left.Y ^ right.Y, left.Z ^ right.Z, left.W ^ right.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator <<(GpuInt32Vector4 value, int shiftAmount)
        => new GpuInt32Vector4(value.X << shiftAmount, value.Y << shiftAmount, value.Z << shiftAmount, value.W << shiftAmount);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator >>(GpuInt32Vector4 value, int shiftAmount)
        => new GpuInt32Vector4(value.X >> shiftAmount, value.Y >> shiftAmount, value.Z >> shiftAmount, value.W >> shiftAmount);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 operator >>>(GpuInt32Vector4 value, int shiftAmount)
        => new GpuInt32Vector4(value.X >>> shiftAmount, value.Y >>> shiftAmount, value.Z >>> shiftAmount, value.W >>> shiftAmount);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(GpuInt32Vector4 left, GpuInt32Vector4 right) => left.Equals(right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator !=(GpuInt32Vector4 left, GpuInt32Vector4 right) => !left.Equals(right);

    // ------------------------------------------------------------------------
    // Public Fields
    // ------------------------------------------------------------------------

    public readonly int X;
    public readonly int Y;
    public readonly int Z;
    public readonly int W;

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
    public GpuInt32Vector4(int x, int y, int z, int w)
    {
        X = x;
        Y = y;
        Z = z;
        W = w;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4(int value) : this(value, value, value, value) { }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4(ReadOnlySpan<int> values) : this(values[0], values[1], values[2], values[3]) { }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4(GpuInt32Vector2 value, int z, int w) : this(value.X, value.Y, z, w) { }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4(GpuInt32Vector3 value, int w) : this(value.X, value.Y, value.Z, w) { }

    // ------------------------------------------------------------------------
    // Instance Methods
    // ------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out int x, out int y, out int z, out int w)
    {
        x = X;
        y = Y;
        z = Z;
        w = W;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetElement(int index)
    {
        return index switch
        {
            0 => X,
            1 => Y,
            2 => Z,
            3 => W,
            _ => 0 // safe fallback
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 WithElement(int index, int value)
    {
        return index switch
        {
            0 => new GpuInt32Vector4(value, Y, Z, W),
            1 => new GpuInt32Vector4(X, value, Z, W),
            2 => new GpuInt32Vector4(X, Y, value, W),
            3 => new GpuInt32Vector4(X, Y, Z, value),
            _ => this
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 Abs() => Abs(this);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 Add(GpuInt32Vector4 other) => Add(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool All(int value) => All(this, value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AllEqualOrLessThan(GpuInt32Vector4 other) => AllEqualOrLessThan(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AllEqualOrMoreThan(GpuInt32Vector4 other) => AllEqualOrMoreThan(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AllLessThan(GpuInt32Vector4 other) => AllLessThan(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AllMoreThan(GpuInt32Vector4 other) => AllMoreThan(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Any(int value) => Any(this, value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AnyEquals(GpuInt32Vector4 other) => AnyEquals(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AnyEqualOrLessThan(GpuInt32Vector4 other) => AnyEqualOrLessThan(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AnyEqualOrMoreThan(GpuInt32Vector4 other) => AnyEqualOrMoreThan(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AnyLessThan(GpuInt32Vector4 other) => AnyLessThan(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AnyMoreThan(GpuInt32Vector4 other) => AnyMoreThan(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 AndNot(GpuInt32Vector4 other) => AndNot(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 BitwiseAnd(GpuInt32Vector4 other) => BitwiseAnd(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 BitwiseAndNot(GpuInt32Vector4 other) => BitwiseAndNot(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 BitwiseOr(GpuInt32Vector4 other) => BitwiseOr(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 Clamp(GpuInt32Vector4 min, GpuInt32Vector4 max) => Clamp(this, min, max);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CopyTo(int[] array)
    {
        array[0] = X;
        array[1] = Y;
        array[2] = Z;
        array[3] = W;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CopyTo(int[] array, int index)
    {
        array[index] = X;
        array[index + 1] = Y;
        array[index + 2] = Z;
        array[index + 3] = W;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public float DistanceTo(GpuInt32Vector4 other) => Distance(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long DistanceSquaredTo(GpuInt32Vector4 other) => DistanceSquared(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 Divide(GpuInt32Vector4 other) => Divide(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 Divide(int divisor) => Divide(this, divisor);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long Dot(GpuInt32Vector4 other) => Dot(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector4 ElementWiseEquals(GpuInt32Vector4 other)
        => new GpuBoolVector4(X == other.X, Y == other.Y, Z == other.Z, W == other.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector4 EqualOrLessThan(GpuInt32Vector4 other)
        => new GpuBoolVector4(X <= other.X, Y <= other.Y, Z <= other.Z, W <= other.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector4 EqualOrMoreThan(GpuInt32Vector4 other)
        => new GpuBoolVector4(X >= other.X, Y >= other.Y, Z >= other.Z, W >= other.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int IndexOf(int value) => IndexOf(this, value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector4 IsNegative()
        => new GpuBoolVector4(X < 0, Y < 0, Z < 0, W < 0);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector4 IsPositive()
        => new GpuBoolVector4(X > 0, Y > 0, Z > 0, W > 0);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsZero() => X == 0 & Y == 0 & Z == 0 & W == 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int LastIndexOf(int value) => LastIndexOf(this, value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public float Length() => Length(this);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long LengthSquared() => LengthSquared(this);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector4 LessThan(GpuInt32Vector4 other)
        => new GpuBoolVector4(X < other.X, Y < other.Y, Z < other.Z, W < other.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 Max(GpuInt32Vector4 other) => Max(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int MaxElement()
    {
        int maxXy = X > Y ? X : Y;
        int maxZw = Z > W ? Z : W;
        return maxXy > maxZw ? maxXy : maxZw;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 Min(GpuInt32Vector4 other) => Min(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int MinElement()
    {
        int minXy = X < Y ? X : Y;
        int minZw = Z < W ? Z : W;
        return minXy < minZw ? minXy : minZw;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector4 MoreThan(GpuInt32Vector4 other)
        => new GpuBoolVector4(X > other.X, Y > other.Y, Z > other.Z, W > other.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 Multiply(GpuInt32Vector4 other) => Multiply(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 Multiply(int scalar) => Multiply(this, scalar);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 MultiplyAdd(GpuInt32Vector4 b, GpuInt32Vector4 c) => MultiplyAdd(this, b, c);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 Negate() => Negate(this);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool None(int value) => None(this, value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 OnesComplement() => OnesComplement(this);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 OrNot(GpuInt32Vector4 other) => OrNot(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Product() => X * Y * Z * W;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 RotateLeft(int count) => RotateLeft(this, count);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 RotateRight(int count) => RotateRight(this, count);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 Shuffle(byte xIndex, byte yIndex, byte zIndex, byte wIndex)
        => Shuffle(this, xIndex, yIndex, zIndex, wIndex);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 Sign() => Sign(this);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 Subtract(GpuInt32Vector4 other) => Subtract(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Sum() => X + Y + Z + W;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuFloat32Vector4 ToFloat32Vector() => new GpuFloat32Vector4(X, Y, Z, W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector4 ToBoolVector() => new GpuBoolVector4(X != 0, Y != 0, Z != 0, W != 0);

    // ------------------------------------------------------------------------
    // Equality and Hashing
    // ------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(GpuInt32Vector4 other)
        => X == other.X & Y == other.Y & Z == other.Z & W == other.W;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Equals([NotNullWhen(true)] object? obj)
        => obj is GpuInt32Vector4 other && Equals(other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override int GetHashCode() => HashCode.Combine(X, Y, Z, W);

    // ------------------------------------------------------------------------
    // Formatting
    // ------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override string ToString() => ToString("G", CultureInfo.CurrentCulture);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string ToString([StringSyntax(StringSyntaxAttribute.NumericFormat)] string? format)
        => ToString(format, CultureInfo.CurrentCulture);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        string separator = NumberFormatInfo.GetInstance(formatProvider).NumberGroupSeparator;
        DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(
            literalLength: 5 + (separator.Length * 3),
            formattedCount: 4,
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
        handler.AppendLiteral(separator);
        handler.AppendLiteral(" ");
        handler.AppendFormatted(W, format);
        handler.AppendLiteral(">");

        return handler.ToStringAndClear();
    }
}