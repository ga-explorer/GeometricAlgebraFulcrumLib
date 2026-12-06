using System.Runtime.CompilerServices;
using ILGPU;

// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

public static class GpuFloat32
{
    // --- Constants ---
    
    /// <summary>
    /// The E constant.
    /// </summary>
    public const float E = MathF.E;

    /// <summary>
    /// The log2(E) constant.
    /// </summary>
    public const float Log2E = 1.44269504f;

    /// <summary>
    /// The 1/log2(2) constant.
    /// </summary>
    public const float OneOverLog2E = 1.0f / Log2E;

    /// <summary>
    /// The log10(E) constant.
    /// </summary>
    public const float Log10E = 0.43429448f;

    /// <summary>
    /// The ln(2) constant.
    /// </summary>
    public const float Ln2 = 0.69314718f;

    /// <summary>
    /// The 1/ln(2) constant.
    /// </summary>
    public const float OneOverLn2 = 1.0f / Ln2;

    /// <summary>
    /// The ln(10) constant.
    /// </summary>
    public const float Ln10 = 2.30258509f;

    /// <summary>
    /// The 1/ln(10) constant.
    /// </summary>
    public const float OneOverLn10 = 1.0f / Ln10;

    /// <summary>
    /// The PI constant.
    /// </summary>
    public const float Pi = MathF.PI;

    /// <summary>
    /// The 2 * PI constant.
    /// </summary>
    public const float Tau = MathF.Tau;

    /// <summary>
    /// The PI/2 constant.
    /// </summary>
    public const float PiHalf = Pi / 2.0f;

    /// <summary>
    /// The PI/4 constant.
    /// </summary>
    public const float PiFourth = Pi / 4.0f;

    /// <summary>
    /// The 1/PI constant.
    /// </summary>
    public const float OneOverPi = 1.0f / Pi;

    /// <summary>
    /// The 2/PI constant.
    /// </summary>
    public const float TwoOverPi = 2.0f / Pi;

    /// <summary>
    /// The sqrt(2) constant.
    /// </summary>
    public const float Sqrt2 = 1.41421356f;

    /// <summary>
    /// The 1/sqrt(2) constant.
    /// </summary>
    public const float OneOverSqrt2 = 1.0f / Sqrt2;

    /// <summary>
    /// The 1.0f / 3.0f constant.
    /// </summary>
    public const float OneThird = 1.0f / 3.0f;
    
    public const float DegToRad = Pi / 180f; // 0.0174532925f
    
    public const float RadToDeg = 180f / Pi; // 57.2957795f
    
    // --- Comparison Operations ---
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNaN(float value) => float.IsNaN(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsFinite(float value) => float.IsFinite(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsInfinity(float value) => float.IsInfinity(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsPositiveInfinity(float value) => float.IsInfinity(value) & value > 0f;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNegativeInfinity(float value) => float.IsInfinity(value) & value < 0f;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsInteger(float x) => (int)x == x;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsEvenInteger(float x)
    {
        int i = (int)x;
        return i == x & (i & 1) == 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsOddInteger(float x)
    {
        int i = (int)x;
        return i == x & (i & 1) != 0;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsZero(float value) => value == 0f;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsZero(float value, float tolerance)
    {
        return Abs(value) < Abs(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsPositive(float value) => value > 0f;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNegative(float value) => value < 0f;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsZeroOrPositive(float value) => value >= 0f;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsZeroOrNegative(float value) => value <= 0f;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsEqual(float value1, float value2) => value1.Equals(value2);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsLessThan(float value1, float value2) => value1 < value2;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsEqualOrLessThan(float value1, float value2) => value1 <= value2;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsMoreThan(float value1, float value2) => value1 > value2;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsEqualOrMoreThan(float value1, float value2) => value1 >= value2;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ConditionalSelect(bool condition, float left, float right) => condition ? left : right;
    
    // --- Math Operations ---
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float DegreesToRadians(float value) => value * DegToRad;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float RadiansToDegrees(float value) => value * RadToDeg;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Floor(float value) => MathF.Floor(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Ceiling(float value) => MathF.Ceiling(value);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Truncate(float value) => value < 0.0f ? Ceiling(value) : Floor(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Round(float value)
    {
        // This represents the boundary at which point we can only represent whole integers
        const float integerBoundary = 8388608.0f; // 2^23

        if (Abs(value) >= integerBoundary)
        {
            // Values above this boundary don't have a fractional
            // portion, and so we can simply return them as-is.
            return value;
        }

        // Otherwise, since floating-point takes the inputs, performs
        // the computation as if to infinite precision and unbounded
        // range, and then rounds to the nearest representable result
        // using the current rounding mode, we can rely on this to
        // cheaply round.
        //
        // In particular, .NET doesn't support changing the rounding
        // mode and defaults to "round to nearest, ties to even", thus
        // by adding the original value to the IntegerBoundary we get
        // an exactly represented whole integer that is precisely the
        // IntegerBoundary greater in magnitude than the answer we want.
        //
        // We can then simply remove that offset to get the correct answer,
        // noting that we also need to copy back the original sign to
        // correctly handle -0.0

        float temp = CopySign(integerBoundary, value);
        return CopySign((value + temp) - temp, value);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Round(float x, MidpointRounding mode)
    {
        switch (mode)
        {
            // Rounds to the nearest value; if the number falls midway,
            // it is rounded to the nearest value above (for positive numbers) or below (for negative numbers)
            case MidpointRounding.AwayFromZero:
                return Truncate(x + CopySign(0.49999997f, x));

            // Rounds to the nearest value; if the number falls midway,
            // it is rounded to the nearest value with an even least significant digit
            case MidpointRounding.ToEven:
                return Round(x);
            
            // Directed rounding: Round to the nearest value, toward to zero
            case MidpointRounding.ToZero:
                return Truncate(x);
            
            // Directed Rounding: Round down to the next value, toward negative infinity
            case MidpointRounding.ToNegativeInfinity:
                return Floor(x);
            
            // Directed rounding: Round up to the next value, toward positive infinity
            case MidpointRounding.ToPositiveInfinity:
                return Ceiling(x);

            default:
                return 0;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float FusedMultiplyAdd(float left, float right, float addend) 
        => MathF.FusedMultiplyAdd(left, right, addend);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float MultiplyAddEstimate(float left, float right, float addend) 
        => MathF.FusedMultiplyAdd(left, right, addend);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Sign(float value) => (value > 0f ? 1 : 0) - (value < 0f ? 1 : 0);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Step(float value) => value <= 0f ? 0f : 1f;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Step(float value, float edge) => value <= edge ? 0f : 1f;
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Wrap(float value, float min, float max) 
        => value - (max - min) * Floor((value - min) / (max - min));
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Abs(float value) => IntrinsicMath.Abs(value);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Clamp(float value, float min, float max) => IntrinsicMath.Clamp(value, min, max);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float CopySign(float x, float y) => IntrinsicMath.CopySign(x, y);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Min(float x, float y) => IntrinsicMath.Min(x, y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Max(float x, float y) => IntrinsicMath.Max(x, y);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float MinMagnitude(float x, float y)
    {
        // This matches the IEEE 754:2019 `minimumMagnitude` function
        //
        // It propagates NaN inputs back to the caller and
        // otherwise returns the input with a lesser magnitude.
        // It treats +0 as greater than -0 as per the specification.

        float ax = Abs(x);
        float ay = Abs(y);

        if (ax < ay | IsNaN(ax))
            return x;

        if (ax == ay)
            return IsNegative(x) ? x : y;
        
        return y;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float MaxMagnitude(float x, float y)
    {
        // This matches the IEEE 754:2019 `maximumMagnitude` function
        //
        // It propagates NaN inputs back to the caller and
        // otherwise returns the input with a larger magnitude.
        // It treats +0 as greater than -0 as per the specification.

        float ax = Abs(x);
        float ay = Abs(y);

        if (ax > ay | IsNaN(ax))
            return x;

        if (ax == ay)
            return IsNegative(x) ? y : x;
        
        return y;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Hypot(float x, float y) => Sqrt(x * x + y * y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Sqrt(float value) => MathF.Sqrt(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float SquareRoot(float value) => MathF.Sqrt(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Power(float value, float pow) => MathF.Pow(value, pow);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Exp(float value) => MathF.Exp(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Exp2(float value) => float.Exp2(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Log(float value) => MathF.Log(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Log2(float value) => MathF.Log2(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Log10(float value) => MathF.Log10(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Cos(float value) => MathF.Cos(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Sin(float value) => MathF.Sin(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static (float, float) CosSin(float value)
    {
        return (MathF.Cos(value), MathF.Sin(value));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static (float, float) SinCos(float value)
    {
        return (MathF.Sin(value), MathF.Cos(value));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Tan(float value) => MathF.Tan(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ArcCos(float value) => MathF.Acos(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ArcSin(float value) => MathF.Asin(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ArcTan(float value) => MathF.Atan(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ArcTan(float x, float y) => MathF.Atan2(y, x);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Cosh(float value) => MathF.Cosh(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Sinh(float value) => MathF.Sinh(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Tanh(float value) => MathF.Tanh(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Lerp(float value1, float value2, float amount)
    {
        return (1f - amount) * value1 + amount * value2;
    }
    
    /// <summary>
    /// Returns the interpolation factor (t) that would produce the specified value 
    /// when linearly interpolating between a start and end values.
    /// </summary>
    /// <param name="start">The starting value.</param>
    /// <param name="end">The ending value.</param>
    /// <param name="value">The interpolated value.</param>
    /// <returns>The interpolation factor (t).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float InverseLerp(float start, float end, float value)
    {
        return (value - start) / (end - start);
    }

    /// <summary>
    /// Performs a smooth Hermite interpolation between 0 and 1 when the given amount is between min and max.
    /// </summary>
    /// <param name="min">The minimum edge of the interpolation.</param>
    /// <param name="max">The maximum edge of the interpolation.</param>
    /// <param name="amount">The value to interpolate.</param>
    /// <returns>The smoothly interpolated vector.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float SmoothStep(float min, float max, float amount)
    {
        float t = Clamp(InverseLerp(min, max, amount), 0f, 1f);

        return t * t * (3.0f - 2.0f * t);
    }

    /// <summary>
    /// Returns a point in space defined by the barycentric coordinates of a triangle.
    /// Evaluates: value1 + (amount1 * (value2 - value1)) + (amount2 * (value3 - value1))
    /// </summary>
    /// <param name="value1">The first vertex of the triangle.</param>
    /// <param name="value2">The second vertex of the triangle.</param>
    /// <param name="value3">The third vertex of the triangle.</param>
    /// <param name="amount1">The weighting factor (U) toward the second vertex.</param>
    /// <param name="amount2">The weighting factor (V) toward the third vertex.</param>
    /// <returns>The interpolated vector.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Barycentric(float value1, float value2, float value3, float amount1, float amount2)
    {
        return FusedMultiplyAdd(
            amount2, value3 - value1, 
            FusedMultiplyAdd(amount1, value2 - value1, value1)
        );
    }

    // --- Conversion Operations ---
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint AsUInt(float value) => BitConverter.SingleToUInt32Bits(value);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int AsInt(float value) => BitConverter.SingleToInt32Bits(value);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float AsFloat(uint value) => BitConverter.UInt32BitsToSingle(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float AsFloat(int value) => BitConverter.Int32BitsToSingle(value);

    // --- Bit-wise Operations ---

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float AllBitsSet() => AsFloat(uint.MaxValue);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float OnesComplement(float a) => AsFloat(~AsUInt(a));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float BitwiseNot(float a) => AsFloat(~AsUInt(a));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float BitwiseAnd(float a, float b) => AsFloat(AsUInt(a) & AsUInt(b));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float BitwiseOr(float a, float b) => AsFloat(AsUInt(a) | AsUInt(b));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float BitwiseXOr(float a, float b) => AsFloat(AsUInt(a) ^ AsUInt(b));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float BitwiseAndNot(float a, float b) => AsFloat(AsUInt(a) & ~AsUInt(b));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float BitwiseOrNot(float a, float b) => AsFloat(AsUInt(a) | ~AsUInt(b));

    // --- Shift Operations ---

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ShiftLeft(float a, int positions) => AsFloat(AsUInt(a) << positions);

    /// <summary>
    /// Logical Shift Right (zeros shifted into most significant bits)
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ShiftRight(float a, int positions) => AsFloat(AsUInt(a) >> positions);

    /// <summary>
    /// Arithmetic Shift Right (preserves the sign bit of the float's binary representation)
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ShiftRightSigned(float a, int positions) => AsFloat(AsInt(a) >> positions);

    // --- Rotate (Roll) Operations ---

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float RotateLeft(float a, int positions)
    {
        // Masking positions with 31 handles counts >= 32 gracefully
        positions &= 31; 

        uint val = AsUInt(a);
        uint result = (val << positions) | (val >> (32 - positions));
        return AsFloat(result);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float RotateRight(float a, int positions)
    {
        // Masking positions with 31 handles counts >= 32 gracefully
        positions &= 31; 

        uint val = AsUInt(a);
        uint result = (val >> positions) | (val << (32 - positions));
        return AsFloat(result);
    }
}