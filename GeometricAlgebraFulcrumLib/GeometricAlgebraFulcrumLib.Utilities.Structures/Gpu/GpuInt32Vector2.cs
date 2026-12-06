using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

[StructLayout(LayoutKind.Sequential, Pack = 4, Size = 8)]
public readonly struct GpuInt32Vector2 : 
    IEquatable<GpuInt32Vector2>,
    IFormattable
{
    internal const int Alignment = 8;
    internal const int ElementCount = 2;

    // ------------------------------------------------------------------------
    // Static properties
    // ------------------------------------------------------------------------
    public static GpuInt32Vector2 Zero
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => default;
    }

    public static GpuInt32Vector2 One
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector2(1);
    }

    public static GpuInt32Vector2 MinusOne
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector2(-1);
    }

    public static GpuInt32Vector2 UnitX
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector2(1, 0);
    }

    public static GpuInt32Vector2 UnitY
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector2(0, 1);
    }

    public static GpuInt32Vector2 MaxValue
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector2(int.MaxValue);
    }

    public static GpuInt32Vector2 MinValue
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector2(int.MinValue);
    }

    public static GpuInt32Vector2 AllBitsSet
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuInt32Vector2(-1);
    }

    // ------------------------------------------------------------------------
    // Static factory methods
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 Create(int value) => new GpuInt32Vector2(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 Create(int x, int y) => new GpuInt32Vector2(x, y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 Create(ReadOnlySpan<int> values) => new GpuInt32Vector2(values);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 CreateX(int x) => new GpuInt32Vector2(x, 0);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 CreateY(int y) => new GpuInt32Vector2(0, y);

    // ------------------------------------------------------------------------
    // Static reductions & logic (arithmetic, bitwise, comparisons)
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 Abs(GpuInt32Vector2 vector)
        => new GpuInt32Vector2(Math.Abs(vector.X), Math.Abs(vector.Y));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 Add(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(left.X + right.X, left.Y + right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 AndNot(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(left.X & ~right.X, left.Y & ~right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 OrNot(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(left.X | ~right.X, left.Y | ~right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 BitwiseAnd(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(left.X & right.X, left.Y & right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 BitwiseOr(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(left.X | right.X, left.Y | right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 Clamp(GpuInt32Vector2 value, GpuInt32Vector2 min, GpuInt32Vector2 max)
        => Min(Max(value, min), max);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 Divide(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(left.X / right.X, left.Y / right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 Divide(GpuInt32Vector2 left, int right)
        => new GpuInt32Vector2(left.X / right, left.Y / right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static long Dot(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => (long)left.X * right.X + (long)left.Y * right.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 Max(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(Math.Max(left.X, right.X), Math.Max(left.Y, right.Y));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 Min(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(Math.Min(left.X, right.X), Math.Min(left.Y, right.Y));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 Multiply(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(left.X * right.X, left.Y * right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 Multiply(GpuInt32Vector2 left, int right)
        => new GpuInt32Vector2(left.X * right, left.Y * right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 Multiply(int left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(left * right.X, left * right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 MultiplyAdd(GpuInt32Vector2 a, GpuInt32Vector2 b, GpuInt32Vector2 c)
        => new GpuInt32Vector2(a.X * b.X + c.X, a.Y * b.Y + c.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 Negate(GpuInt32Vector2 value)
        => new GpuInt32Vector2(-value.X, -value.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 OnesComplement(GpuInt32Vector2 vector)
        => new GpuInt32Vector2(~vector.X, ~vector.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 RotateLeft(GpuInt32Vector2 vector, int count)
        => new GpuInt32Vector2(
            (vector.X << count) | (vector.X >>> (32 - count)),
            (vector.Y << count) | (vector.Y >>> (32 - count)));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 RotateRight(GpuInt32Vector2 vector, int count)
        => new GpuInt32Vector2(
            (vector.X >>> count) | (vector.X << (32 - count)),
            (vector.Y >>> count) | (vector.Y << (32 - count)));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 Sign(GpuInt32Vector2 vector)
        => new GpuInt32Vector2(
            vector.X > 0 ? 1 : vector.X < 0 ? -1 : 0,
            vector.Y > 0 ? 1 : vector.Y < 0 ? -1 : 0);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 Subtract(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(left.X - right.X, left.Y - right.Y);

    // ------------------------------------------------------------------------
    // Static comparisons (vectorised)
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 Equals(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuBoolVector2(left.X == right.X, left.Y == right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 LessThan(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuBoolVector2(left.X < right.X, left.Y < right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 EqualOrLessThan(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuBoolVector2(left.X <= right.X, left.Y <= right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 MoreThan(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuBoolVector2(left.X > right.X, left.Y > right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 EqualOrMoreThan(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuBoolVector2(left.X >= right.X, left.Y >= right.Y);

    // ------------------------------------------------------------------------
    // Static scalar reductions from comparisons
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AllEquals(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => left.X == right.X & left.Y == right.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AnyEquals(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => left.X == right.X | left.Y == right.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AllMoreThan(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => left.X > right.X & left.Y > right.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AnyMoreThan(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => left.X > right.X | left.Y > right.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AllEqualOrMoreThan(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => left.X >= right.X & left.Y >= right.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AnyEqualOrMoreThan(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => left.X >= right.X | left.Y >= right.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AllLessThan(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => left.X < right.X & left.Y < right.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AnyLessThan(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => left.X < right.X | left.Y < right.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AllEqualOrLessThan(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => left.X <= right.X & left.Y <= right.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AnyEqualOrLessThan(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => left.X <= right.X | left.Y <= right.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool All(GpuInt32Vector2 vector, int value)
        => vector.X == value & vector.Y == value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Any(GpuInt32Vector2 vector, int value)
        => vector.X == value | vector.Y == value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool None(GpuInt32Vector2 vector, int value)
        => vector.X != value & vector.Y != value;

    // ------------------------------------------------------------------------
    // Static geometric functions
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Distance(GpuInt32Vector2 value1, GpuInt32Vector2 value2)
        => GpuFloat32.Sqrt(DistanceSquared(value1, value2));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static long DistanceSquared(GpuInt32Vector2 value1, GpuInt32Vector2 value2)
    {
        long dx = (long)value1.X - value2.X;
        long dy = (long)value1.Y - value2.Y;
        return dx * dx + dy * dy;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Length(GpuInt32Vector2 vector)
        => GpuFloat32.Sqrt(LengthSquared(vector));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static long LengthSquared(GpuInt32Vector2 vector)
        => (long)vector.X * vector.X + (long)vector.Y * vector.Y;

    // ------------------------------------------------------------------------
    // Static search functions
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int IndexOf(GpuInt32Vector2 vector, int value)
    {
        if (vector.X == value) return 0;
        if (vector.Y == value) return 1;
        return -1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int LastIndexOf(GpuInt32Vector2 vector, int value)
    {
        if (vector.Y == value) return 1;
        if (vector.X == value) return 0;
        return -1;
    }

    // ------------------------------------------------------------------------
    // Static shuffle
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 Shuffle(GpuInt32Vector2 vector, byte xIndex, byte yIndex)
        => new GpuInt32Vector2(vector[xIndex], vector[yIndex]);

    // ------------------------------------------------------------------------
    // Static conversions
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuFloat32Vector2 ToFloat32Vector(GpuInt32Vector2 vector)
        => new GpuFloat32Vector2(vector.X, vector.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 ToBoolVector(GpuInt32Vector2 vector)
        => new GpuBoolVector2(vector.X != 0, vector.Y != 0);

    // ------------------------------------------------------------------------
    // Implicit conversions
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator GpuInt32Vector2((int x, int y) tuple)
        => new GpuInt32Vector2(tuple.x, tuple.y);

    // ------------------------------------------------------------------------
    // Operators
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator +(GpuInt32Vector2 value) => value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator -(GpuInt32Vector2 value)
        => new GpuInt32Vector2(-value.X, -value.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator +(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(left.X + right.X, left.Y + right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator -(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(left.X - right.X, left.Y - right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator *(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(left.X * right.X, left.Y * right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator *(GpuInt32Vector2 left, int right)
        => new GpuInt32Vector2(left.X * right, left.Y * right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator *(int left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(left * right.X, left * right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator /(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(left.X / right.X, left.Y / right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator /(GpuInt32Vector2 left, int right)
        => new GpuInt32Vector2(left.X / right, left.Y / right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator %(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(left.X % right.X, left.Y % right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator ++(GpuInt32Vector2 value)
        => new GpuInt32Vector2(value.X + 1, value.Y + 1);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator --(GpuInt32Vector2 value)
        => new GpuInt32Vector2(value.X - 1, value.Y - 1);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator ~(GpuInt32Vector2 value)
        => new GpuInt32Vector2(~value.X, ~value.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator &(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(left.X & right.X, left.Y & right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator |(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(left.X | right.X, left.Y | right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator ^(GpuInt32Vector2 left, GpuInt32Vector2 right)
        => new GpuInt32Vector2(left.X ^ right.X, left.Y ^ right.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator <<(GpuInt32Vector2 value, int shiftAmount)
        => new GpuInt32Vector2(value.X << shiftAmount, value.Y << shiftAmount);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator >>(GpuInt32Vector2 value, int shiftAmount)
        => new GpuInt32Vector2(value.X >> shiftAmount, value.Y >> shiftAmount);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 operator >>>(GpuInt32Vector2 value, int shiftAmount)
        => new GpuInt32Vector2(value.X >>> shiftAmount, value.Y >>> shiftAmount);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(GpuInt32Vector2 left, GpuInt32Vector2 right) => left.Equals(right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator !=(GpuInt32Vector2 left, GpuInt32Vector2 right) => !left.Equals(right);

    // ------------------------------------------------------------------------
    // Fields
    // ------------------------------------------------------------------------
    public readonly int X;
    public readonly int Y;

    // ------------------------------------------------------------------------
    // 2‑element swizzles (GpuInt32Vector2)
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
    public GpuInt32Vector2(int x, int y)
    {
        X = x;
        Y = y;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2(int value) : this(value, value) { }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2(ReadOnlySpan<int> values) : this(values[0], values[1]) { }

    // ------------------------------------------------------------------------
    // Instance methods
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out int x, out int y)
    {
        x = X;
        y = Y;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetElement(int index)
    {
        return index switch
        {
            0 => X,
            1 => Y,
            _ => 0 // safe fallback
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 WithElement(int index, int value)
    {
        return index switch
        {
            0 => new GpuInt32Vector2(value, Y),
            1 => new GpuInt32Vector2(X, value),
            _ => this
        };
    }

    // Reductions
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Sum() => X + Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Product() => X * Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int MinElement() => X < Y ? X : Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int MaxElement() => X > Y ? X : Y;

    // Geometric
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long LengthSquared() => LengthSquared(this);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public float Length() => Length(this);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public float DistanceTo(GpuInt32Vector2 other) => Distance(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long DistanceSquaredTo(GpuInt32Vector2 other) => DistanceSquared(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long Dot(GpuInt32Vector2 other) => Dot(this, other);

    // Validation
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsZero() => X == 0 & Y == 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector2 IsNegative() => new GpuBoolVector2(X < 0, Y < 0);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector2 IsPositive() => new GpuBoolVector2(X > 0, Y > 0);

    // Comparison instance methods
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector2 ElementWiseEquals(GpuInt32Vector2 other)
        => new GpuBoolVector2(X == other.X, Y == other.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AnyEquals(GpuInt32Vector2 other)
        => X == other.X | Y == other.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector2 MoreThan(GpuInt32Vector2 other)
        => new GpuBoolVector2(X > other.X, Y > other.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AllMoreThan(GpuInt32Vector2 other)
        => X > other.X & Y > other.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AnyMoreThan(GpuInt32Vector2 other)
        => X > other.X | Y > other.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector2 EqualOrMoreThan(GpuInt32Vector2 other)
        => new GpuBoolVector2(X >= other.X, Y >= other.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AllEqualOrMoreThan(GpuInt32Vector2 other)
        => X >= other.X & Y >= other.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AnyEqualOrMoreThan(GpuInt32Vector2 other)
        => X >= other.X | Y >= other.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector2 LessThan(GpuInt32Vector2 other)
        => new GpuBoolVector2(X < other.X, Y < other.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AllLessThan(GpuInt32Vector2 other)
        => X < other.X & Y < other.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AnyLessThan(GpuInt32Vector2 other)
        => X < other.X | Y < other.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector2 EqualOrLessThan(GpuInt32Vector2 other)
        => new GpuBoolVector2(X <= other.X, Y <= other.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AllEqualOrLessThan(GpuInt32Vector2 other)
        => X <= other.X & Y <= other.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AnyEqualOrLessThan(GpuInt32Vector2 other)
        => X <= other.X | Y <= other.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool All(int value) => X == value & Y == value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Any(int value) => X == value | Y == value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool None(int value) => X != value & Y != value;

    // Math instance methods (wrap static)
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 Abs() => Abs(this);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 Add(GpuInt32Vector2 other) => Add(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 AndNot(GpuInt32Vector2 other) => AndNot(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 OrNot(GpuInt32Vector2 other) => OrNot(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 BitwiseAnd(GpuInt32Vector2 other) => BitwiseAnd(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 BitwiseOr(GpuInt32Vector2 other) => BitwiseOr(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 Clamp(GpuInt32Vector2 min, GpuInt32Vector2 max) => Clamp(this, min, max);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 Divide(GpuInt32Vector2 other) => Divide(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 Divide(int divisor) => Divide(this, divisor);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 Max(GpuInt32Vector2 other) => Max(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 Min(GpuInt32Vector2 other) => Min(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 Multiply(GpuInt32Vector2 other) => Multiply(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 Multiply(int scalar) => Multiply(this, scalar);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 MultiplyAdd(GpuInt32Vector2 b, GpuInt32Vector2 c) => MultiplyAdd(this, b, c);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 Negate() => Negate(this);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 OnesComplement() => OnesComplement(this);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 Sign() => Sign(this);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 Subtract(GpuInt32Vector2 other) => Subtract(this, other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 RotateLeft(int count) => RotateLeft(this, count);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 RotateRight(int count) => RotateRight(this, count);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 Shuffle(byte xIndex, byte yIndex) => Shuffle(this, xIndex, yIndex);

    // Search
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int IndexOf(int value) => IndexOf(this, value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int LastIndexOf(int value) => LastIndexOf(this, value);

    // CopyTo
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CopyTo(int[] array)
    {
        array[0] = X;
        array[1] = Y;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CopyTo(int[] array, int index)
    {
        array[index] = X;
        array[index + 1] = Y;
    }

    // Conversions
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuFloat32Vector2 ToFloat32Vector() => ToFloat32Vector(this);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector2 ToBoolVector() => ToBoolVector(this);

    // ------------------------------------------------------------------------
    // Equality and hashing
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(GpuInt32Vector2 other)
        => X == other.X & Y == other.Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Equals([NotNullWhen(true)] object? obj)
        => obj is GpuInt32Vector2 other && Equals(other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override int GetHashCode() => HashCode.Combine(X, Y);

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
        DefaultInterpolatedStringHandler handler = new(
            literalLength: 3 + separator.Length,
            formattedCount: 2,
            formatProvider,
            stackalloc char[512]);

        handler.AppendLiteral("<");
        handler.AppendFormatted(X, format);
        handler.AppendLiteral(separator);
        handler.AppendLiteral(" ");
        handler.AppendFormatted(Y, format);
        handler.AppendLiteral(">");

        return handler.ToStringAndClear();
    }
}