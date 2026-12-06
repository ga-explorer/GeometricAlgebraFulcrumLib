using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

[StructLayout(LayoutKind.Sequential, Pack = 1, Size = 2)]
public readonly struct GpuBoolVector2 : 
    IEquatable<GpuBoolVector2>,
    IFormattable
{
    internal const int Alignment = 2;
    internal const int ElementCount = 2;

    // ------------------------------------------------------------------------
    // Static properties
    // ------------------------------------------------------------------------
    public static GpuBoolVector2 True
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector2(true);
    }

    public static GpuBoolVector2 False
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector2(false);
    }

    public static GpuBoolVector2 TrueX
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector2(true, false);
    }

    public static GpuBoolVector2 TrueY
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector2(false, true);
    }

    public static GpuBoolVector2 FalseX
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector2(false, true);
    }

    public static GpuBoolVector2 FalseY
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector2(true, false);
    }

    // ------------------------------------------------------------------------
    // Static factory methods
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 FromUInt16(ushort packed)
    {
        return new GpuBoolVector2(
            (packed & 0xFF) != 0,
            ((packed >> 8) & 0xFF) != 0
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 FromUInt32(uint packed)
    {
        return new GpuBoolVector2(
            (packed & 0xFF) != 0,
            ((packed >> 8) & 0xFF) != 0
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 Create(bool value)
    {
        return new GpuBoolVector2(value, value);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 Create(bool x, bool y)
    {
        return new GpuBoolVector2(x, y);
    }

    // ------------------------------------------------------------------------
    // Static reduction & logic
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool All(GpuBoolVector2 vector)
    {
        return vector.X & vector.Y;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Any(GpuBoolVector2 vector)
    {
        return vector.X | vector.Y;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 Not(GpuBoolVector2 vector)
    {
        return new GpuBoolVector2(!vector.X, !vector.Y);
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 And(GpuBoolVector2 vector, GpuBoolVector2 other)
    {
        return new GpuBoolVector2(
            vector.X & other.X, 
            vector.Y & other.Y
        );
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 Or(GpuBoolVector2 vector, GpuBoolVector2 other)
    {
        return new GpuBoolVector2(
            vector.X | other.X, 
            vector.Y | other.Y
        );
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 Xor(GpuBoolVector2 vector, GpuBoolVector2 other)
    {
        return new GpuBoolVector2(
            vector.X ^ other.X, 
            vector.Y ^ other.Y
        );
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 AndNot(GpuBoolVector2 vector, GpuBoolVector2 other)
    {
        return new GpuBoolVector2(
            vector.X & !other.X, 
            vector.Y & !other.Y
        );
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 OrNot(GpuBoolVector2 vector, GpuBoolVector2 other)
    {
        return new GpuBoolVector2(
            vector.X | !other.X, 
            vector.Y | !other.Y
        );
    } 

    // ------------------------------------------------------------------------
    // Static conversions
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuFloat32Vector2 ToFloat32Vector(GpuBoolVector2 vector)
    {
        return new GpuFloat32Vector2(
            vector.X ? 1f : 0f, 
            vector.Y ? 1f : 0f
        );
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuFloat32Vector2 ToFloat32Vector(GpuBoolVector2 vector, float trueValue, float falseValue)
    {
        return new GpuFloat32Vector2(
            vector.X ? trueValue : falseValue, 
            vector.Y ? trueValue : falseValue
        );
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector2 Select(GpuBoolVector2 mask, GpuInt32Vector2 trueValues, GpuInt32Vector2 falseValues)
    {
        return new GpuInt32Vector2(
            mask.X ? trueValues.X : falseValues.X,
            mask.Y ? trueValues.Y : falseValues.Y
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuFloat32Vector2 Select(GpuBoolVector2 mask, GpuFloat32Vector2 trueValues, GpuFloat32Vector2 falseValues)
    {
        return new GpuFloat32Vector2(
            mask.X ? trueValues.X : falseValues.X,
            mask.Y ? trueValues.Y : falseValues.Y
        );
    }

    // ------------------------------------------------------------------------
    // Implicit conversions
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator GpuBoolVector2((bool x, bool y) tuple) 
        => new GpuBoolVector2(tuple.x, tuple.y);

    // ------------------------------------------------------------------------
    // Operators
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 operator !(GpuBoolVector2 vector)
    {
        return new GpuBoolVector2(!vector.X, !vector.Y);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 operator &(GpuBoolVector2 left, GpuBoolVector2 right)
    {
        return new GpuBoolVector2(left.X & right.X, left.Y & right.Y);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 operator |(GpuBoolVector2 left, GpuBoolVector2 right)
    {
        return new GpuBoolVector2(left.X | right.X, left.Y | right.Y);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector2 operator ^(GpuBoolVector2 left, GpuBoolVector2 right)
    {
        return new GpuBoolVector2(left.X ^ right.X, left.Y ^ right.Y);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(GpuBoolVector2 left, GpuBoolVector2 right) => left.Equals(right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator !=(GpuBoolVector2 left, GpuBoolVector2 right) => !left.Equals(right);

    
    // Blittable backing fields (1 byte each)
    private readonly byte _x;
    private readonly byte _y;

    // Public properties – exposed as bool
    public bool X
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _x != 0;
    }

    public bool Y
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _y != 0;
    }

    // ------------------------------------------------------------------------
    // 2-element swizzles (GpuBoolVector2)
    // ------------------------------------------------------------------------

    public GpuBoolVector2 Xx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector2(X, X);
    }

    public GpuBoolVector2 Xy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector2(X, Y);
    }

    public GpuBoolVector2 Yx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector2(Y, X);
    }

    public GpuBoolVector2 Yy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector2(Y, Y);
    }

    // ------------------------------------------------------------------------
    // Indexer
    // ------------------------------------------------------------------------
    public bool this[int index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => GetElement(index);
    }

    // ------------------------------------------------------------------------
    // Constructors
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector2(bool x, bool y)
    {
        _x = (byte)(x ? 1 : 0);
        _y = (byte)(y ? 1 : 0);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector2(bool value)
    {
        _x = (byte)(value ? 1 : 0);
        _y = (byte)(value ? 1 : 0);
    }
    
    
    // ------------------------------------------------------------------------
    // Instance methods
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out bool x, out bool y)
    {
        x = X;
        y = Y;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int TrueCount()
    {
        return (X ? 1 : 0) + (Y ? 1 : 0);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool GetElement(int index)
    {
        return index switch
        {
            0 => X,
            1 => Y,
            _ => false
        };
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector2 WithElement(int index, bool value)
    {
        return index switch
        {
            0 => new GpuBoolVector2(value, Y),
            1 => new GpuBoolVector2(X, value),
            _ => new GpuBoolVector2(X, Y)
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool And() => X & Y;
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Or() => X | Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool XOr() => X ^ Y;
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool All() => X & Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Any() => X | Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector2 Not() => new GpuBoolVector2(!X, !Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector2 And(GpuBoolVector2 other) => new GpuBoolVector2(X & other.X, Y & other.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector2 Or(GpuBoolVector2 other) => new GpuBoolVector2(X | other.X, Y | other.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector2 Xor(GpuBoolVector2 other) => new GpuBoolVector2(X ^ other.X, Y ^ other.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector2 AndNot(GpuBoolVector2 other) => new GpuBoolVector2(X & !other.X, Y & !other.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector2 OrNot(GpuBoolVector2 other) => new GpuBoolVector2(X | !other.X, Y | !other.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuFloat32Vector2 Select(GpuFloat32Vector2 trueValues, GpuFloat32Vector2 falseValues)
    {
        return new GpuFloat32Vector2(
            X ? trueValues.X : falseValues.X,
            Y ? trueValues.Y : falseValues.Y
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 Select(GpuInt32Vector2 trueValues, GpuInt32Vector2 falseValues)
    {
        return new GpuInt32Vector2(
            X ? trueValues.X : falseValues.X,
            Y ? trueValues.Y : falseValues.Y
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuFloat32Vector2 ToFloat32Vector()
    {
        return new GpuFloat32Vector2(X ? 1f : 0f, Y ? 1f : 0f);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuFloat32Vector2 ToFloat32Vector(float trueValue, float falseValue)
    {
        return new GpuFloat32Vector2(X ? trueValue : falseValue, Y ? trueValue : falseValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 ToInt32Vector()
    {
        return new GpuInt32Vector2(X ? -1 : 0, Y ? -1 : 0);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector2 ToInt32Vector(int trueValue, int falseValue)
    {
        return new GpuInt32Vector2(X ? trueValue : falseValue, Y ? trueValue : falseValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort ToUInt16()
    {
        return (ushort)((X ? 1u : 0u) | ((Y ? 1u : 0u) << 8));
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint ToUInt32()
    {
        return (X ? 1u : 0u) | ((Y ? 1u : 0u) << 8);
    }

    // ------------------------------------------------------------------------
    // Equality and hashing
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(GpuBoolVector2 other)
    {
        return X == other.X & Y == other.Y;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Equals(object? obj)
    {
        if (obj is GpuBoolVector2 other)
            return Equals(other);
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override int GetHashCode()
    {
        return (int)ToUInt32();
    }

    // ------------------------------------------------------------------------
    // Formatting
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string ToString(string trueString, string falseString)
    {
        string xStr = X ? trueString : falseString;
        string yStr = Y ? trueString : falseString;
        return $"<{xStr}, {yStr}>";
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        return ToString("True", "False");
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override string ToString()
    {
        return ToString("True", "False");
    }
}