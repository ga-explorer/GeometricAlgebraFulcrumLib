using System.Diagnostics;
using System.Runtime.CompilerServices;
// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;

/// <summary>
/// Represents a scalar value defined over a normalized [0, 1) periodic domain.
/// Implemented as a 16-byte readonly record struct for zero-allocation, 
/// cache-friendly mathematical operations in high-performance loops.
/// </summary>
public readonly record struct NormalizedPeriodicFloat64 :
    IEquatable<double>,
    IComparable<double>,
    IComparable<NormalizedPeriodicFloat64>
{
    // --- Useful Constants (Normalized) ---
    public static readonly NormalizedPeriodicFloat64 Zero = new(0, 0.0, true);
    
    /// <summary>
    /// The constant PI mapped into the normalized periodic domain.
    /// </summary>
    public static readonly NormalizedPeriodicFloat64 Pi = new(Math.PI);
    
    /// <summary>
    /// PI / 2.0 mapped into the normalized periodic domain.
    /// </summary>
    public static readonly NormalizedPeriodicFloat64 PiOver2 = new(Math.PI / 2.0);

    /// <summary>
    /// PI / 4.0 mapped into the normalized periodic domain.
    /// </summary>
    public static readonly NormalizedPeriodicFloat64 PiOver4 = new(Math.PI / 4.0);

    /// <summary>
    /// 2.0 * PI mapped into the normalized periodic domain (a full rotation).
    /// </summary>
    public static readonly NormalizedPeriodicFloat64 TwoPi = new(Math.Tau);

    /// <summary>
    /// PI / 180.0 (Degrees to Radians conversion factor).
    /// </summary>
    public static readonly NormalizedPeriodicFloat64 DegreesToRadians = new(Math.PI / 180.0);

    /// <summary>
    /// 180.0 / PI (Radians to Degrees conversion factor).
    /// </summary>
    public static readonly NormalizedPeriodicFloat64 RadiansToDegrees = new(180.0 / Math.PI);

    /// <summary>
    /// Euler's number E mapped into the normalized periodic domain.
    /// </summary>
    public static readonly NormalizedPeriodicFloat64 E = new(Math.E);
    
    // --- Static Factories ---

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 FromValue(double value) => new(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 FromCycles(int cycles, double remainder = 0d) => new(cycles, remainder);


    /// <summary>
    /// The number of complete cycles (whole periods).
    /// </summary>
    public int Cycles { get; }

    /// <summary>
    /// The phase/remainder, strictly bound to [0.0, 1.0).
    /// </summary>
    public double Remainder { get; }

    /// <summary>
    /// The reconstructed continuous real number represented by this periodic value.
    /// </summary>
    public double Value 
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Cycles + Remainder;
    }

    
    /// <summary>
    /// Fast-path private constructor for internal arithmetic where bounds are already mathematically guaranteed.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private NormalizedPeriodicFloat64(int cycles, double remainder, bool bypassChecks)
    {
        Cycles = cycles;
        Remainder = remainder;
        
        Debug.Assert(IsValid());
    }

    /// <summary>
    /// Initializes a new instance mapped from a continuous real number.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64(double value)
    {
        if (!double.IsFinite(value))
            throw new ArgumentException("Value must be a finite number.", nameof(value));

        double floor = Math.Floor(value);
        
        if (floor > int.MaxValue || floor < int.MinValue)
            throw new OverflowException("Cycle count exceeds representable 32-bit integer range.");

        Cycles = (int)floor;
        double remainder = value - floor;

        // Defensive corrections for IEEE 754 precision issues
        if (remainder >= 1.0)
        {
            remainder = 0.0;
            Cycles = unchecked(Cycles + 1);
        }
        else if (remainder < 0.0)
        {
            remainder = 0.0;
        }

        Remainder = remainder;
    }

    /// <summary>
    /// Initializes a new instance with a specific cycle count and remainder, normalizing it if necessary.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64(int cycles, double remainder)
    {
        if (remainder >= 0.0 && remainder < 1.0)
        {
            Cycles = cycles;
            Remainder = remainder;
        }
        else
        {
            // Slow path: normalize using the scalar value
            this = new NormalizedPeriodicFloat64(cycles + remainder);
        }
    }

    
    // --- Type Conversions ---

    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static implicit operator double(NormalizedPeriodicFloat64 scalar) => scalar.Value;
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static explicit operator float(NormalizedPeriodicFloat64 scalar) => (float)scalar.Value;
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static explicit operator int(NormalizedPeriodicFloat64 scalar) => (int)scalar.Value;
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static explicit operator long(NormalizedPeriodicFloat64 scalar) => (long)scalar.Value;

    public void Deconstruct(out int cycles, out double remainder)
    {
        cycles = Cycles;
        remainder = Remainder;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsValid()
    {
        return !double.IsNaN(Remainder) && Remainder >= 0.0 && Remainder < 1.0;
    }
    
    // --- Mathematics & Operator Overloads ---

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 operator +(NormalizedPeriodicFloat64 scalar) => scalar;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 operator -(NormalizedPeriodicFloat64 scalar) => new(-scalar.Value);

    // Periodic + Periodic: Uses fast-path carry logic instead of Math.Floor
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 operator +(NormalizedPeriodicFloat64 a, NormalizedPeriodicFloat64 b)
    {
        double newRemainder = a.Remainder + b.Remainder;
        int cycleCarry = 0;

        if (newRemainder >= 1.0)
        {
            newRemainder -= 1.0;
            cycleCarry = 1;
        }

        return new NormalizedPeriodicFloat64(unchecked(a.Cycles + b.Cycles + cycleCarry), newRemainder, true);
    }

    // Periodic - Periodic: Uses fast-path borrow logic instead of Math.Floor
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 operator -(NormalizedPeriodicFloat64 a, NormalizedPeriodicFloat64 b)
    {
        double newRemainder = a.Remainder - b.Remainder;
        int cycleBorrow = 0;

        if (newRemainder < 0.0)
        {
            newRemainder += 1.0;
            cycleBorrow = 1;
        }

        return new NormalizedPeriodicFloat64(unchecked(a.Cycles - b.Cycles - cycleBorrow), newRemainder, true);
    }

    // Interactions with Double
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 operator +(NormalizedPeriodicFloat64 a, double b) => new(a.Value + b);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 operator +(double a, NormalizedPeriodicFloat64 b) => new(a + b.Value);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 operator -(NormalizedPeriodicFloat64 a, double b) => new(a.Value - b);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 operator -(double a, NormalizedPeriodicFloat64 b) => new(a - b.Value);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 operator *(NormalizedPeriodicFloat64 a, double scalar) => new(a.Value * scalar);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 operator *(double scalar, NormalizedPeriodicFloat64 a) => new(scalar * a.Value);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 operator /(NormalizedPeriodicFloat64 a, double divisor) => new(a.Value / divisor);

    // Interactions with Int (extremely fast as they only affect cycles)
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 operator +(NormalizedPeriodicFloat64 a, int b) => new(unchecked(a.Cycles + b), a.Remainder, true);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 operator -(NormalizedPeriodicFloat64 a, int b) => new(unchecked(a.Cycles - b), a.Remainder, true);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 operator ++(NormalizedPeriodicFloat64 a) => new(unchecked(a.Cycles + 1), a.Remainder, true);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 operator --(NormalizedPeriodicFloat64 a) => new(unchecked(a.Cycles - 1), a.Remainder, true);

    // --- Relational Operators ---

    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static bool operator <(NormalizedPeriodicFloat64 left, NormalizedPeriodicFloat64 right) => left.CompareTo(right) < 0;
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static bool operator >(NormalizedPeriodicFloat64 left, NormalizedPeriodicFloat64 right) => left.CompareTo(right) > 0;
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static bool operator <=(NormalizedPeriodicFloat64 left, NormalizedPeriodicFloat64 right) => left.CompareTo(right) <= 0;
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static bool operator >=(NormalizedPeriodicFloat64 left, NormalizedPeriodicFloat64 right) => left.CompareTo(right) >= 0;

    // --- Comparisons & Interfaces ---

    public int CompareTo(NormalizedPeriodicFloat64 other)
    {
        int cmp = Cycles.CompareTo(other.Cycles);
        return cmp != 0 ? cmp : Remainder.CompareTo(other.Remainder);
    }

    public int CompareTo(double other) => Value.CompareTo(other);

    public bool Equals(double other) => Value == other;

    // --- Validation & Analysis Helpers ---

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsZero() => Cycles == 0 && Remainder == 0d;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearZero(double tolerance = Float64Utils.DefaultTolerance) 
        => Math.Abs(Value) <= tolerance;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearEqual(NormalizedPeriodicFloat64 other, double tolerance = Float64Utils.DefaultTolerance)
        => Math.Abs(Value - other.Value) <= tolerance;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearEqual(double other, double tolerance = Float64Utils.DefaultTolerance)
        => Math.Abs(Value - other) <= tolerance;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsPositive() => Cycles >= 0 && (Cycles > 0 || Remainder > 0);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNegative() => Cycles < 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Sign() => Math.Sign(Value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Sign(double tolerance)
    {
        double val = Value;
        if (val < -tolerance) return -1;
        if (val > tolerance) return 1;
        return 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 FractionalPart() => new(0, Remainder, true);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 IntegerPart() => new(Cycles, 0.0, true);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Abs() => Cycles < 0 ? new NormalizedPeriodicFloat64(-Value) : this;
    
    // --- System.Math: Rounding & Truncation ---

    /// <summary>
    /// Returns the largest whole cycle less than or equal to the scalar.
    /// Extremely fast as it simply zeroes out the remainder.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Floor() => new(Cycles, 0.0, true);

    /// <summary>
    /// Returns the smallest whole cycle greater than or equal to the scalar.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Ceiling() => 
        Remainder == 0.0 ? this : new NormalizedPeriodicFloat64(unchecked(Cycles + 1), 0.0, true);

    /// <summary>
    /// Discards the fractional remainder. Rounds towards zero.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Truncate() => 
        Cycles < 0 ? Ceiling() : Floor();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Round() => 
        new(Math.Round(Value));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Round(int digits, MidpointRounding mode = MidpointRounding.ToEven) => 
        new(Math.Round(Value, digits, mode));

    // --- System.Math: Bounds & Magnitude ---

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 Min(NormalizedPeriodicFloat64 val1, NormalizedPeriodicFloat64 val2) => 
        val1 <= val2 ? val1 : val2;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 Max(NormalizedPeriodicFloat64 val1, NormalizedPeriodicFloat64 val2) => 
        val1 >= val2 ? val1 : val2;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 Clamp(NormalizedPeriodicFloat64 value, NormalizedPeriodicFloat64 min, NormalizedPeriodicFloat64 max) =>
        value < min ? min : (value > max ? max : value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 MinMagnitude(NormalizedPeriodicFloat64 x, NormalizedPeriodicFloat64 y) =>
        Math.Abs(x.Value) < Math.Abs(y.Value) ? x : y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 MaxMagnitude(NormalizedPeriodicFloat64 x, NormalizedPeriodicFloat64 y) =>
        Math.Abs(x.Value) > Math.Abs(y.Value) ? x : y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 CopySign(NormalizedPeriodicFloat64 value, NormalizedPeriodicFloat64 sign) =>
        new(Math.CopySign(value.Value, sign.Value));

    // --- System.Double: State Classification ---
    // Note: While the public constructor guarantees finiteness, the fast-path constructor 
    // bypasses checks. Exposing these methods fulfills standard scalar library requirements.

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsFinite() => double.IsFinite(Value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNaN() => double.IsNaN(Value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsInfinity() => double.IsInfinity(Value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNegativeInfinity() => double.IsNegativeInfinity(Value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsPositiveInfinity() => double.IsPositiveInfinity(Value);
    
    // --- System.Math: Trigonometric ---

    /// <summary>
    /// Returns the cosin of the scalar value (in radians).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Cos() => new(Math.Cos(Value));

    /// <summary>
    /// Returns the sin of the scalar value (in radians).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Sin() => new(Math.Sin(Value));

    /// <summary>
    /// Returns the tangent of the scalar value (in radians).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Tan() => new(Math.Tan(Value));

    /// <summary>
    /// Returns the angle whose sine is the scalar value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Asin() => new(Math.Asin(Value));

    /// <summary>
    /// Returns the angle whose cosine is the scalar value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Acos() => new(Math.Acos(Value));

    /// <summary>
    /// Returns the angle whose tangent is the scalar value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Atan() => new(Math.Atan(Value));

    /// <summary>
    /// Returns the angle whose tangent is the quotient of two specified numbers.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NormalizedPeriodicFloat64 Atan2(NormalizedPeriodicFloat64 y, NormalizedPeriodicFloat64 x)
        => new(Math.Atan2(y.Value, x.Value));

    // --- System.Math: Hyperbolic ---

    /// <summary>
    /// Returns the hyperbolic sine of the scalar value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Sinh() => new(Math.Sinh(Value));

    /// <summary>
    /// Returns the hyperbolic cosine of the scalar value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Cosh() => new(Math.Cosh(Value));

    /// <summary>
    /// Returns the hyperbolic tangent of the scalar value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Tanh() => new(Math.Tanh(Value));

    /// <summary>
    /// Returns the inverse hyperbolic sine of the scalar value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Asinh() => new(Math.Asinh(Value));

    /// <summary>
    /// Returns the inverse hyperbolic cosine of the scalar value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Acosh() => new(Math.Acosh(Value));

    /// <summary>
    /// Returns the inverse hyperbolic tangent of the scalar value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Atanh() => new(Math.Atanh(Value));

    // --- System.Math: Exponential & Logarithmic ---

    /// <summary>
    /// Returns e raised to the power of the scalar value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Exp() => new(Math.Exp(Value));

    /// <summary>
    /// Returns the natural (base e) logarithm of the scalar value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Log() => new(Math.Log(Value));

    /// <summary>
    /// Returns the base 10 logarithm of the scalar value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Log10() => new(Math.Log10(Value));

    /// <summary>
    /// Returns the base 2 logarithm of the scalar value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Log2() => new(Math.Log2(Value));

    // --- System.Math: Power & Root ---

    /// <summary>
    /// Returns the square root of the scalar value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Sqrt() => new(Math.Sqrt(Value));

    /// <summary>
    /// Returns the scalar value raised to the specified power.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Pow(double exponent) => new(Math.Pow(Value, exponent));

    /// <summary>
    /// Returns the scalar value raised to the power represented by another periodic scalar.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NormalizedPeriodicFloat64 Pow(NormalizedPeriodicFloat64 exponent)
        => new(Math.Pow(Value, exponent.Value));
}