using System.Diagnostics;
using System.Runtime.CompilerServices;

// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;

/// <summary>
/// Represents a scalar value defined over an arbitrary periodic domain.
/// Applies an affine map (Period and Offset) to a normalized internal representation.
/// Implemented as a 32-byte readonly record struct for high-performance computing.
/// </summary>
public readonly record struct PeriodicFloat64 :
    IEquatable<double>,
    IComparable<double>,
    IComparable<PeriodicFloat64>
{
    // --- Properties ---

    /// <summary>
    /// The length of one complete period. Can be any non-zero real number.
    /// </summary>
    public double Period { get; }

    /// <summary>
    /// The starting offset of the periodic sequence.
    /// </summary>
    public double Offset { get; }

    /// <summary>
    /// The number of complete cycles (whole periods).
    /// </summary>
    public int Cycles { get; }

    /// <summary>
    /// The internal phase/remainder, strictly bound to [0.0, 1.0).
    /// </summary>
    public double Remainder { get; }

    /// <summary>
    /// The reconstructed continuous real number represented by this periodic value.
    /// V = Offset + Period * (Cycles + Remainder)
    /// </summary>
    public double Value
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Offset + Period * (Cycles + Remainder);
    }

    // --- Constructors ---

    /// <summary>
    /// Fast-path private constructor for internal arithmetic where bounds are already mathematically guaranteed.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private PeriodicFloat64(int cycles, double remainder, double period, double offset, bool bypassChecks)
    {
        Cycles = cycles;
        Remainder = remainder;
        Period = period;
        Offset = offset;

        Debug.Assert(IsValid());
    }

    /// <summary>
    /// Initializes a new instance mapped from a continuous real number into a specific periodic domain.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public PeriodicFloat64(double value, double period, double offset = 0d)
    {
        if (!double.IsFinite(value))
            throw new ArgumentException("Value must be a finite number.", nameof(value));
        if (!double.IsFinite(period) || period == 0d)
            throw new ArgumentException("Period must be a finite, non-zero number.", nameof(period));
        if (!double.IsFinite(offset))
            throw new ArgumentException("Offset must be a finite number.", nameof(offset));

        Period = period;
        Offset = offset;

        // Apply inverse affine map to find normalized value
        double normalized = (value - offset) / period;
        double floor = Math.Floor(normalized);

        if (floor > int.MaxValue || floor < int.MinValue)
            throw new OverflowException("Cycle count exceeds representable 32-bit integer range.");

        Cycles = (int)floor;
        double remainder = normalized - floor;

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
    public PeriodicFloat64(int cycles, double remainder, double period, double offset = 0d)
    {
        if (remainder >= 0.0 && remainder < 1.0)
        {
            Cycles = cycles;
            Remainder = remainder;
            Period = period;
            Offset = offset;
        }
        else
        {
            // Slow path: Calculate the continuous value and re-normalize
            double value = offset + period * (cycles + remainder);
            this = new PeriodicFloat64(value, period, offset);
        }
    }

    // --- Type Conversions ---

    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static implicit operator double(PeriodicFloat64 scalar) => scalar.Value;
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static explicit operator float(PeriodicFloat64 scalar) => (float)scalar.Value;
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static explicit operator int(PeriodicFloat64 scalar) => (int)scalar.Value;
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static explicit operator long(PeriodicFloat64 scalar) => (long)scalar.Value;

    public void Deconstruct(out int cycles, out double remainder, out double period, out double offset)
    {
        cycles = Cycles;
        remainder = Remainder;
        period = Period;
        offset = Offset;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsValid()
    {
        return !double.IsNaN(Remainder) && Remainder >= 0.0 && Remainder < 1.0 && 
               double.IsFinite(Period) && Period != 0d && 
               double.IsFinite(Offset);
    }

    // --- Mathematics & Operator Overloads ---

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PeriodicFloat64 operator +(PeriodicFloat64 scalar) => scalar;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PeriodicFloat64 operator -(PeriodicFloat64 scalar) => new(-scalar.Value, scalar.Period, scalar.Offset);

    // Periodic + Periodic: Calculates continuous sum, maps back to the left operand's domain.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PeriodicFloat64 operator +(PeriodicFloat64 a, PeriodicFloat64 b) => new(a.Value + b.Value, a.Period, a.Offset);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PeriodicFloat64 operator -(PeriodicFloat64 a, PeriodicFloat64 b) => new(a.Value - b.Value, a.Period, a.Offset);

    // Interactions with Double
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PeriodicFloat64 operator +(PeriodicFloat64 a, double b) => new(a.Value + b, a.Period, a.Offset);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PeriodicFloat64 operator +(double a, PeriodicFloat64 b) => new(a + b.Value, b.Period, b.Offset);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PeriodicFloat64 operator -(PeriodicFloat64 a, double b) => new(a.Value - b, a.Period, a.Offset);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PeriodicFloat64 operator -(double a, PeriodicFloat64 b) => new(a - b.Value, b.Period, b.Offset);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PeriodicFloat64 operator *(PeriodicFloat64 a, double scalar) => new(a.Value * scalar, a.Period, a.Offset);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PeriodicFloat64 operator *(double scalar, PeriodicFloat64 a) => new(scalar * a.Value, a.Period, a.Offset);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PeriodicFloat64 operator /(PeriodicFloat64 a, double divisor) => new(a.Value / divisor, a.Period, a.Offset);

    // Interactions with Int: Extremely fast cycle-shifting. Changes the value by integer multiples of Period.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PeriodicFloat64 operator +(PeriodicFloat64 a, int cycleShift) => 
        new(unchecked(a.Cycles + cycleShift), a.Remainder, a.Period, a.Offset, true);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PeriodicFloat64 operator -(PeriodicFloat64 a, int cycleShift) => 
        new(unchecked(a.Cycles - cycleShift), a.Remainder, a.Period, a.Offset, true);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PeriodicFloat64 operator ++(PeriodicFloat64 a) => 
        new(unchecked(a.Cycles + 1), a.Remainder, a.Period, a.Offset, true);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PeriodicFloat64 operator --(PeriodicFloat64 a) => 
        new(unchecked(a.Cycles - 1), a.Remainder, a.Period, a.Offset, true);

    // --- Relational Operators ---

    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static bool operator <(PeriodicFloat64 left, PeriodicFloat64 right) => left.CompareTo(right) < 0;
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static bool operator >(PeriodicFloat64 left, PeriodicFloat64 right) => left.CompareTo(right) > 0;
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static bool operator <=(PeriodicFloat64 left, PeriodicFloat64 right) => left.CompareTo(right) <= 0;
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static bool operator >=(PeriodicFloat64 left, PeriodicFloat64 right) => left.CompareTo(right) >= 0;

    // --- Comparisons & Interfaces ---

    public int CompareTo(PeriodicFloat64 other) => Value.CompareTo(other.Value);

    public int CompareTo(double other) => Value.CompareTo(other);

    public bool Equals(double other) => Value == other;

    // --- Validation & Analysis Helpers ---

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearZero(double tolerance = Float64Utils.DefaultTolerance) => Math.Abs(Value) <= tolerance;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearEqual(PeriodicFloat64 other, double tolerance = Float64Utils.DefaultTolerance) => Math.Abs(Value - other.Value) <= tolerance;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearEqual(double other, double tolerance = Float64Utils.DefaultTolerance) => Math.Abs(Value - other) <= tolerance;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Sign() => Math.Sign(Value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public PeriodicFloat64 Abs() => Value < 0 ? new PeriodicFloat64(-Value, Period, Offset) : this;

    // --- Domain-Specific Truncation ---

    /// <summary>
    /// Snaps the continuous value to the starting bound of the current period cycle.
    /// Extremely fast as it simply zeroes out the remainder.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public PeriodicFloat64 CycleFloor() => new(Cycles, 0.0, Period, Offset, true);

    /// <summary>
    /// Snaps the continuous value to the starting bound of the next sequential period cycle.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public PeriodicFloat64 CycleCeiling() => 
        Remainder == 0.0 ? this : new PeriodicFloat64(unchecked(Cycles + 1), 0.0, Period, Offset, true);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public PeriodicFloat64 Round() => new(Math.Round(Value), Period, Offset);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public PeriodicFloat64 Round(int digits, MidpointRounding mode = MidpointRounding.ToEven) => 
        new(Math.Round(Value, digits, mode), Period, Offset);

    // --- System.Math: Bounds & Magnitude ---

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PeriodicFloat64 Min(PeriodicFloat64 val1, PeriodicFloat64 val2) => val1 <= val2 ? val1 : val2;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PeriodicFloat64 Max(PeriodicFloat64 val1, PeriodicFloat64 val2) => val1 >= val2 ? val1 : val2;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PeriodicFloat64 Clamp(PeriodicFloat64 value, PeriodicFloat64 min, PeriodicFloat64 max) =>
        value < min ? min : (value > max ? max : value);

    // --- System.Double: State Classification ---
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public bool IsFinite() => double.IsFinite(Value);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public bool IsNaN() => double.IsNaN(Value);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public bool IsInfinity() => double.IsInfinity(Value);

    // --- System.Math: Trigonometric (Assumes Domain mapped values represent Radians) ---

    [MethodImpl(MethodImplOptions.AggressiveInlining)] public PeriodicFloat64 Cos() => new(Math.Cos(Value), Period, Offset);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public PeriodicFloat64 Sin() => new(Math.Sin(Value), Period, Offset);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public PeriodicFloat64 Tan() => new(Math.Tan(Value), Period, Offset);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public PeriodicFloat64 Asin() => new(Math.Asin(Value), Period, Offset);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public PeriodicFloat64 Acos() => new(Math.Acos(Value), Period, Offset);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public PeriodicFloat64 Atan() => new(Math.Atan(Value), Period, Offset);

    // --- System.Math: Hyperbolic & Logarithmic ---
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public PeriodicFloat64 Sinh() => new(Math.Sinh(Value), Period, Offset);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public PeriodicFloat64 Cosh() => new(Math.Cosh(Value), Period, Offset);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public PeriodicFloat64 Tanh() => new(Math.Tanh(Value), Period, Offset);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public PeriodicFloat64 Exp() => new(Math.Exp(Value), Period, Offset);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public PeriodicFloat64 Log() => new(Math.Log(Value), Period, Offset);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public PeriodicFloat64 Log10() => new(Math.Log10(Value), Period, Offset);

    // --- System.Math: Power & Root ---

    [MethodImpl(MethodImplOptions.AggressiveInlining)] public PeriodicFloat64 Sqrt() => new(Math.Sqrt(Value), Period, Offset);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public PeriodicFloat64 Pow(double exponent) => new(Math.Pow(Value, exponent), Period, Offset);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public PeriodicFloat64 Pow(PeriodicFloat64 exponent) => new(Math.Pow(Value, exponent.Value), Period, Offset);
}