using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

[StructLayout(LayoutKind.Sequential, Pack = 1, Size = 4)]
public readonly partial struct GpuBoolVector3 : 
    IEquatable<GpuBoolVector3>,
    IFormattable
{
    internal const int Alignment = 4;
    internal const int ElementCount = 3;

// ------------------------------------------------------------------------
    // Static properties
    // ------------------------------------------------------------------------
    public static GpuBoolVector3 True
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(true);
    }

    public static GpuBoolVector3 False
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(false);
    }

    public static GpuBoolVector3 TrueX
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(true, false, false);
    }

    public static GpuBoolVector3 TrueY
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(false, true, false);
    }

    public static GpuBoolVector3 TrueZ
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(false, false, true);
    }

    public static GpuBoolVector3 FalseX
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(false, true, true);
    }

    public static GpuBoolVector3 FalseY
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(true, false, true);
    }

    public static GpuBoolVector3 FalseZ
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(true, true, false);
    }

    // ------------------------------------------------------------------------
    // Static factory methods
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 FromUInt32(uint packed)
    {
        return new GpuBoolVector3(
            (packed & 0xFF) != 0,
            ((packed >> 8) & 0xFF) != 0,
            ((packed >> 16) & 0xFF) != 0
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 Create(bool value)
    {
        return new GpuBoolVector3(value, value, value);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 Create(bool x, bool y, bool z)
    {
        return new GpuBoolVector3(x, y, z);
    }

    // ------------------------------------------------------------------------
    // Static reduction & logic
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool All(GpuBoolVector3 vector)
    {
        return vector.X & vector.Y & vector.Z;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Any(GpuBoolVector3 vector)
    {
        return vector.X | vector.Y | vector.Z;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 Not(GpuBoolVector3 vector)
    {
        return new GpuBoolVector3(!vector.X, !vector.Y, !vector.Z);
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 And(GpuBoolVector3 vector, GpuBoolVector3 other)
    {
        return new GpuBoolVector3(
            vector.X & other.X, 
            vector.Y & other.Y, 
            vector.Z & other.Z
        );
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 Or(GpuBoolVector3 vector, GpuBoolVector3 other)
    {
        return new GpuBoolVector3(
            vector.X | other.X, 
            vector.Y | other.Y, 
            vector.Z | other.Z
        );
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 Xor(GpuBoolVector3 vector, GpuBoolVector3 other)
    {
        return new GpuBoolVector3(
            vector.X ^ other.X, 
            vector.Y ^ other.Y, 
            vector.Z ^ other.Z
        );
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 AndNot(GpuBoolVector3 vector, GpuBoolVector3 other)
    {
        return new GpuBoolVector3(
            vector.X & !other.X, 
            vector.Y & !other.Y, 
            vector.Z & !other.Z
        );
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 OrNot(GpuBoolVector3 vector, GpuBoolVector3 other)
    {
        return new GpuBoolVector3(
            vector.X | !other.X, 
            vector.Y | !other.Y, 
            vector.Z | !other.Z
        );
    } 

    // ------------------------------------------------------------------------
    // Static conversions
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuFloat32Vector3 ToFloat32Vector(GpuBoolVector3 vector)
    {
        return new GpuFloat32Vector3(
            vector.X ? 1f : 0f, 
            vector.Y ? 1f : 0f, 
            vector.Z ? 1f : 0f
        );
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuFloat32Vector3 ToFloat32Vector(GpuBoolVector3 vector, float trueValue, float falseValue)
    {
        return new GpuFloat32Vector3(
            vector.X ? trueValue : falseValue, 
            vector.Y ? trueValue : falseValue, 
            vector.Z ? trueValue : falseValue
        );
    } 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuInt32Vector3 Select(GpuBoolVector3 mask, GpuInt32Vector3 trueValues, GpuInt32Vector3 falseValues)
    {
        return new GpuInt32Vector3(
            mask.X ? trueValues.X : falseValues.X,
            mask.Y ? trueValues.Y : falseValues.Y,
            mask.Z ? trueValues.Z : falseValues.Z
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuFloat32Vector3 Select(GpuBoolVector3 mask, GpuFloat32Vector3 trueValues, GpuFloat32Vector3 falseValues)
    {
        return new GpuFloat32Vector3(
            mask.X ? trueValues.X : falseValues.X,
            mask.Y ? trueValues.Y : falseValues.Y,
            mask.Z ? trueValues.Z : falseValues.Z
        );
    }

    // ------------------------------------------------------------------------
    // Implicit conversions
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator GpuBoolVector3((bool x, bool y, bool z) tuple) 
        => new GpuBoolVector3(tuple.x, tuple.y, tuple.z);

    // ------------------------------------------------------------------------
    // Operators
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 operator !(GpuBoolVector3 vector)
    {
        return new GpuBoolVector3(!vector.X, !vector.Y, !vector.Z);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 operator &(GpuBoolVector3 left, GpuBoolVector3 right)
    {
        return new GpuBoolVector3(left.X & right.X, left.Y & right.Y, left.Z & right.Z);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 operator |(GpuBoolVector3 left, GpuBoolVector3 right)
    {
        return new GpuBoolVector3(left.X | right.X, left.Y | right.Y, left.Z | right.Z);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuBoolVector3 operator ^(GpuBoolVector3 left, GpuBoolVector3 right)
    {
        return new GpuBoolVector3(left.X ^ right.X, left.Y ^ right.Y, left.Z ^ right.Z);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(GpuBoolVector3 left, GpuBoolVector3 right) => left.Equals(right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator !=(GpuBoolVector3 left, GpuBoolVector3 right) => !left.Equals(right);

    
    // Blittable backing fields (1 byte each) + 1 byte padding to reach Size=4
    private readonly byte _x;
    private readonly byte _y;
    private readonly byte _z;
    private readonly byte _padding;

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

    public GpuBoolVector2 Xz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector2(X, Z);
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

    public GpuBoolVector2 Yz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector2(Y, Z);
    }

    public GpuBoolVector2 Zx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector2(Z, X);
    }

    public GpuBoolVector2 Zy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector2(Z, Y);
    }

    public GpuBoolVector2 Zz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector2(Z, Z);
    }

    // ------------------------------------------------------------------------
    // 3-element swizzles (GpuBoolVector3)
    // ------------------------------------------------------------------------

    public GpuBoolVector3 Xxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(X, X, X);
    }

    public GpuBoolVector3 Xxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(X, X, Y);
    }

    public GpuBoolVector3 Xxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(X, X, Z);
    }

    public GpuBoolVector3 Xyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(X, Y, X);
    }

    public GpuBoolVector3 Xyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(X, Y, Y);
    }

    public GpuBoolVector3 Xyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(X, Y, Z);
    }

    public GpuBoolVector3 Xzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(X, Z, X);
    }

    public GpuBoolVector3 Xzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(X, Z, Y);
    }

    public GpuBoolVector3 Xzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(X, Z, Z);
    }

    public GpuBoolVector3 Yxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(Y, X, X);
    }

    public GpuBoolVector3 Yxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(Y, X, Y);
    }

    public GpuBoolVector3 Yxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(Y, X, Z);
    }

    public GpuBoolVector3 Yyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(Y, Y, X);
    }

    public GpuBoolVector3 Yyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(Y, Y, Y);
    }

    public GpuBoolVector3 Yyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(Y, Y, Z);
    }

    public GpuBoolVector3 Yzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(Y, Z, X);
    }

    public GpuBoolVector3 Yzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(Y, Z, Y);
    }

    public GpuBoolVector3 Yzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(Y, Z, Z);
    }

    public GpuBoolVector3 Zxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(Z, X, X);
    }

    public GpuBoolVector3 Zxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(Z, X, Y);
    }

    public GpuBoolVector3 Zxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(Z, X, Z);
    }

    public GpuBoolVector3 Zyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(Z, Y, X);
    }

    public GpuBoolVector3 Zyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(Z, Y, Y);
    }

    public GpuBoolVector3 Zyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(Z, Y, Z);
    }

    public GpuBoolVector3 Zzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(Z, Z, X);
    }

    public GpuBoolVector3 Zzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(Z, Z, Y);
    }

    public GpuBoolVector3 Zzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuBoolVector3(Z, Z, Z);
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
    public GpuBoolVector3(bool x, bool y, bool z)
    {
        _x = (byte)(x ? 1 : 0);
        _y = (byte)(y ? 1 : 0);
        _z = (byte)(z ? 1 : 0);
        _padding = 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector3(bool value)
    {
        _x = (byte)(value ? 1 : 0);
        _y = (byte)(value ? 1 : 0);
        _z = (byte)(value ? 1 : 0);
        _padding = 0;
    }

    // ------------------------------------------------------------------------
    // Instance methods
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out bool x, out bool y, out bool z)
    {
        x = X;
        y = Y;
        z = Z;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int TrueCount()
    {
        return (X ? 1 : 0) + (Y ? 1 : 0) + (Z ? 1 : 0);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool GetElement(int index)
    {
        return index switch
        {
            0 => X,
            1 => Y,
            2 => Z,
            _ => false
        };
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector3 WithElement(int index, bool value)
    {
        return index switch
        {
            0 => new GpuBoolVector3(value, Y, Z),
            1 => new GpuBoolVector3(X, value, Z),
            2 => new GpuBoolVector3(X, Y, value),
            _ => new GpuBoolVector3(X, Y, Z)
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool And() => X & Y & Z;
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Or() => X | Y | Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool XOr() => X ^ Y ^ Z;
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool All() => X & Y & Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Any() => X | Y | Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector3 Not() => new GpuBoolVector3(!X, !Y, !Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector3 And(GpuBoolVector3 other) => new GpuBoolVector3(X & other.X, Y & other.Y, Z & other.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector3 Or(GpuBoolVector3 other) => new GpuBoolVector3(X | other.X, Y | other.Y, Z | other.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector3 Xor(GpuBoolVector3 other) => new GpuBoolVector3(X ^ other.X, Y ^ other.Y, Z ^ other.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector3 AndNot(GpuBoolVector3 other) => new GpuBoolVector3(X & !other.X, Y & !other.Y, Z & !other.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuBoolVector3 OrNot(GpuBoolVector3 other) => new GpuBoolVector3(X | !other.X, Y | !other.Y, Z | !other.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuFloat32Vector3 Select(GpuFloat32Vector3 trueValues, GpuFloat32Vector3 falseValues)
    {
        return new GpuFloat32Vector3(
            X ? trueValues.X : falseValues.X,
            Y ? trueValues.Y : falseValues.Y,
            Z ? trueValues.Z : falseValues.Z
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 Select(GpuInt32Vector3 trueValues, GpuInt32Vector3 falseValues)
    {
        return new GpuInt32Vector3(
            X ? trueValues.X : falseValues.X,
            Y ? trueValues.Y : falseValues.Y,
            Z ? trueValues.Z : falseValues.Z
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuFloat32Vector3 ToFloat32Vector()
    {
        return new GpuFloat32Vector3(X ? 1f : 0f, Y ? 1f : 0f, Z ? 1f : 0f);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuFloat32Vector3 ToFloat32Vector(float trueValue, float falseValue)
    {
        return new GpuFloat32Vector3(X ? trueValue : falseValue, Y ? trueValue : falseValue, Z ? trueValue : falseValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 ToInt32Vector()
    {
        return new GpuInt32Vector3(X ? -1 : 0, Y ? -1 : 0, Z ? -1 : 0);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuInt32Vector3 ToInt32Vector(int trueValue, int falseValue)
    {
        return new GpuInt32Vector3(X ? trueValue : falseValue, Y ? trueValue : falseValue, Z ? trueValue : falseValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint ToUInt32()
    {
        return (X ? 1u : 0u) |
               ((Y ? 1u : 0u) << 8) |
               ((Z ? 1u : 0u) << 16);
    }

    // ------------------------------------------------------------------------
    // Equality and hashing
    // ------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(GpuBoolVector3 other)
    {
        return X == other.X & Y == other.Y & Z == other.Z;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Equals(object? obj)
    {
        if (obj is GpuBoolVector3 other)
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
        return $"<{xStr}, {yStr}, {zStr}>";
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