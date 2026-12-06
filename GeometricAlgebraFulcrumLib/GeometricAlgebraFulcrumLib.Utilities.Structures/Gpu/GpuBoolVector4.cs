using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

[StructLayout(LayoutKind.Sequential, Pack = 1, Size = 4)]
public readonly partial struct GpuBoolVector4 : 
    IEquatable<GpuBoolVector4>,
    IFormattable
{
    internal const int Alignment = 4;
    internal const int ElementCount = 4;

// ------------------------------------------------------------------------
    // Static properties
    // ------------------------------------------------------------------------
    public static GpuBoolVector4 True
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector4(true);
    }

    public static GpuBoolVector4 False
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector4(false);
    }

    public static GpuBoolVector4 TrueX
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector4(true, false, false, false);
    }

    public static GpuBoolVector4 TrueY
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector4(false, true, false, false);
    }

    public static GpuBoolVector4 TrueZ
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector4(false, false, true, false);
    }

    public static GpuBoolVector4 TrueW
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector4(false, false, false, true);
    }

    public static GpuBoolVector4 FalseX
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector4(false, true, true, true);
    }

    public static GpuBoolVector4 FalseY
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector4(true, false, true, true);
    }

    public static GpuBoolVector4 FalseZ
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector4(true, true, false, true);
    }

    public static GpuBoolVector4 FalseW
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector4(true, true, true, false);
    }

    // ------------------------------------------------------------------------
    // Static factory methods
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector4 FromUInt32(uint packed)
    {
        return new GpuBoolVector4(
            (packed & 0xFF) != 0,
            ((packed >> 8) & 0xFF) != 0,
            ((packed >> 16) & 0xFF) != 0,
            ((packed >> 24) & 0xFF) != 0
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector4 Create(bool value)
    {
        return new GpuBoolVector4(value, value, value, value);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector4 Create(bool x, bool y, bool z, bool w)
    {
        return new GpuBoolVector4(x, y, z, w);
    }

    // ------------------------------------------------------------------------
    // Static reduction & logic
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool All(GpuBoolVector4 vector)
    {
        return vector.X & vector.Y & vector.Z & vector.W;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Any(GpuBoolVector4 vector)
    {
        return vector.X | vector.Y | vector.Z | vector.W;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector4 Not(GpuBoolVector4 vector)
    {
        return new GpuBoolVector4(!vector.X, !vector.Y, !vector.Z, !vector.W);
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector4 And(GpuBoolVector4 vector, GpuBoolVector4 other)
    {
        return new GpuBoolVector4(
            vector.X & other.X, 
            vector.Y & other.Y, 
            vector.Z & other.Z, 
            vector.W & other.W
        );
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector4 Or(GpuBoolVector4 vector, GpuBoolVector4 other)
    {
        return new GpuBoolVector4(
            vector.X | other.X, 
            vector.Y | other.Y, 
            vector.Z | other.Z, 
            vector.W | other.W
        );
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector4 Xor(GpuBoolVector4 vector, GpuBoolVector4 other)
    {
        return new GpuBoolVector4(
            vector.X ^ other.X, 
            vector.Y ^ other.Y, 
            vector.Z ^ other.Z, 
            vector.W ^ other.W
        );
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector4 AndNot(GpuBoolVector4 vector, GpuBoolVector4 other)
    {
        return new GpuBoolVector4(
            vector.X & !other.X, 
            vector.Y & !other.Y, 
            vector.Z & !other.Z, 
            vector.W & !other.W
        );
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector4 OrNot(GpuBoolVector4 vector, GpuBoolVector4 other)
    {
        return new GpuBoolVector4(
            vector.X | !other.X, 
            vector.Y | !other.Y, 
            vector.Z | !other.Z, 
            vector.W | !other.W
        );
    } 

    // ------------------------------------------------------------------------
    // Static conversions
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuFloat32Vector4 ToFloat32Vector(GpuBoolVector4 vector)
    {
        return new GpuFloat32Vector4(
            vector.X ? 1f : 0f, 
            vector.Y ? 1f : 0f, 
            vector.Z ? 1f : 0f, 
            vector.W ? 1f : 0f
        );
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuFloat32Vector4 ToFloat32Vector(GpuBoolVector4 vector, float trueValue, float falseValue)
    {
        return new GpuFloat32Vector4(
            vector.X ? trueValue : falseValue, 
            vector.Y ? trueValue : falseValue, 
            vector.Z ? trueValue : falseValue, 
            vector.W ? trueValue : falseValue
        );
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector4 Select(GpuBoolVector4 mask, GpuInt32Vector4 trueValues, GpuInt32Vector4 falseValues)
    {
        return new GpuInt32Vector4(
            mask.X ? trueValues.X : falseValues.X,
            mask.Y ? trueValues.Y : falseValues.Y,
            mask.Z ? trueValues.Z : falseValues.Z,
            mask.W ? trueValues.W : falseValues.W
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuFloat32Vector4 Select(GpuBoolVector4 mask, GpuFloat32Vector4 trueValues, GpuFloat32Vector4 falseValues)
    {
        return new GpuFloat32Vector4(
            mask.X ? trueValues.X : falseValues.X,
            mask.Y ? trueValues.Y : falseValues.Y,
            mask.Z ? trueValues.Z : falseValues.Z,
            mask.W ? trueValues.W : falseValues.W
        );
    }

    // ------------------------------------------------------------------------
    // Implicit conversions
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator GpuBoolVector4((bool x, bool y, bool z, bool w) tuple) 
        => new GpuBoolVector4(tuple.x, tuple.y, tuple.z, tuple.w);

    // ------------------------------------------------------------------------
    // Operators
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector4 operator !(GpuBoolVector4 vector)
    {
        return new GpuBoolVector4(!vector.X, !vector.Y, !vector.Z, !vector.W);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector4 operator &(GpuBoolVector4 left, GpuBoolVector4 right)
    {
        return new GpuBoolVector4(left.X & right.X, left.Y & right.Y, left.Z & right.Z, left.W & right.W);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector4 operator |(GpuBoolVector4 left, GpuBoolVector4 right)
    {
        return new GpuBoolVector4(left.X | right.X, left.Y | right.Y, left.Z | right.Z, left.W | right.W);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector4 operator ^(GpuBoolVector4 left, GpuBoolVector4 right)
    {
        return new GpuBoolVector4(left.X ^ right.X, left.Y ^ right.Y, left.Z ^ right.Z, left.W ^ right.W);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(GpuBoolVector4 left, GpuBoolVector4 right) => left.Equals(right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator !=(GpuBoolVector4 left, GpuBoolVector4 right) => !left.Equals(right);

    
    // Blittable backing fields (1 byte each)
    private readonly byte _x;
    private readonly byte _y;
    private readonly byte _z;
    private readonly byte _w;

    // Public properties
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
    
    public bool Z
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _z != 0;
    }

    public bool W
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _w != 0;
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
    public GpuBoolVector4(bool x, bool y, bool z, bool w)
    {
        _x = (byte)(x ? 1 : 0);
        _y = (byte)(y ? 1 : 0);
        _z = (byte)(z ? 1 : 0);
        _w = (byte)(w ? 1 : 0);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector4(bool value)
    {
        _x = (byte)(value ? 1 : 0);
        _y = (byte)(value ? 1 : 0);
        _z = (byte)(value ? 1 : 0);
        _w = (byte)(value ? 1 : 0);
    }

    // ------------------------------------------------------------------------
    // Instance methods
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out bool x, out bool y, out bool z, out bool w)
    {
        x = X;
        y = Y;
        z = Z;
        w = W;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int TrueCount()
    {
        return (X ? 1 : 0) + (Y ? 1 : 0) + (Z ? 1 : 0) + (W ? 1 : 0);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool GetElement(int index)
    {
        return index switch
        {
            0 => X,
            1 => Y,
            2 => Z,
            3 => W,
            _ => false
        };
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector4 WithElement(int index, bool value)
    {
        return index switch
        {
            0 => new GpuBoolVector4(value, Y, Z, W),
            1 => new GpuBoolVector4(X, value, Z, W),
            2 => new GpuBoolVector4(X, Y, value, W),
            3 => new GpuBoolVector4(X, Y, Z, value),
            _ => new GpuBoolVector4(X, Y, Z, W)
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool And() => X & Y & Z & W;
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Or() => X | Y | Z | W;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool XOr() => X ^ Y ^ Z ^ W;
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool All() => X & Y & Z & W;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Any() => X | Y | Z | W;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector4 Not() => new GpuBoolVector4(!X, !Y, !Z, !W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector4 And(GpuBoolVector4 other) => new GpuBoolVector4(X & other.X, Y & other.Y, Z & other.Z, W & other.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector4 Or(GpuBoolVector4 other) => new GpuBoolVector4(X | other.X, Y | other.Y, Z | other.Z, W | other.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector4 Xor(GpuBoolVector4 other) => new GpuBoolVector4(X ^ other.X, Y ^ other.Y, Z ^ other.Z, W ^ other.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector4 AndNot(GpuBoolVector4 other) => new GpuBoolVector4(X & !other.X, Y & !other.Y, Z & !other.Z, W & !other.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector4 OrNot(GpuBoolVector4 other) => new GpuBoolVector4(X | !other.X, Y | !other.Y, Z | !other.Z, W | !other.W);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuFloat32Vector4 Select(GpuFloat32Vector4 trueValues, GpuFloat32Vector4 falseValues)
    {
        return new GpuFloat32Vector4(
            X ? trueValues.X : falseValues.X,
            Y ? trueValues.Y : falseValues.Y,
            Z ? trueValues.Z : falseValues.Z,
            W ? trueValues.W : falseValues.W
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 Select(GpuInt32Vector4 trueValues, GpuInt32Vector4 falseValues)
    {
        return new GpuInt32Vector4(
            X ? trueValues.X : falseValues.X,
            Y ? trueValues.Y : falseValues.Y,
            Z ? trueValues.Z : falseValues.Z,
            W ? trueValues.W : falseValues.W
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuFloat32Vector4 ToFloat32Vector()
    {
        return new GpuFloat32Vector4(X ? 1f : 0f, Y ? 1f : 0f, Z ? 1f : 0f, W ? 1f : 0f);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuFloat32Vector4 ToFloat32Vector(float trueValue, float falseValue)
    {
        return new GpuFloat32Vector4(X ? trueValue : falseValue, Y ? trueValue : falseValue, Z ? trueValue : falseValue, W ? trueValue : falseValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 ToInt32Vector()
    {
        return new GpuInt32Vector4(X ? -1 : 0, Y ? -1 : 0, Z ? -1 : 0, W ? -1 : 0);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector4 ToInt32Vector(int trueValue, int falseValue)
    {
        return new GpuInt32Vector4(X ? trueValue : falseValue, Y ? trueValue : falseValue, Z ? trueValue : falseValue, W ? trueValue : falseValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint ToUInt32()
    {
        return (X ? 1u : 0u) |
               ((Y ? 1u : 0u) << 8) |
               ((Z ? 1u : 0u) << 16) |
               ((W ? 1u : 0u) << 24);
    }

    // ------------------------------------------------------------------------
    // Equality and hashing
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(GpuBoolVector4 other)
    {
        return X == other.X & Y == other.Y & Z == other.Z & W == other.W;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Equals(object? obj)
    {
        if (obj is GpuBoolVector4 other)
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
        string zStr = Z ? trueString : falseString;
        string wStr = W ? trueString : falseString;
        return $"<{xStr}, {yStr}, {zStr}, {wStr}>";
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