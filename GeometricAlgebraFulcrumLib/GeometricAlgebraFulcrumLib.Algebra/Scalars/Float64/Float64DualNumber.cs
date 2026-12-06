using System.Diagnostics;
using System.Runtime.CompilerServices;

// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;

public readonly record struct Float64DualNumber : 
    IComparable<Float64DualNumber>, 
    IComparable<double>
{
    #region Constants
    
    // Precomputed constants to guarantee no runtime overhead in logs/exps
    private const double Ln2 = 0.6931471805599453;
    private const double Ln10 = 2.302585092994046;

    public static Float64DualNumber Zero { get; } = new(0d, 0d);
    
    public static Float64DualNumber One { get; } = new(1d, 0d);
    
    public static Float64DualNumber MinusOne { get; } = new(-1d, 0d);
    
    public static Float64DualNumber Epsilon { get; } = new(0d, 1d);
    
    public static Float64DualNumber PositiveInfinity { get; } = new(double.PositiveInfinity, double.PositiveInfinity);
    
    public static Float64DualNumber NegativeInfinity { get; } = new(double.NegativeInfinity, double.NegativeInfinity);
    
    public static Float64DualNumber NaN { get; } = new(double.NaN, double.NaN);
    
    public static Float64DualNumber E { get; } = new(Math.E, 0d);
    
    public static Float64DualNumber Pi { get; } = new(Math.PI, 0d);
    
    public static Float64DualNumber TwoPi { get; } = new(2d * Math.PI, 0d);
    
    public static Float64DualNumber PiOver2 { get; } = new(Math.PI / 2d, 0d);
    
    public static Float64DualNumber PiOver4 { get; } = new(Math.PI / 4d, 0d);
    #endregion


    #region Factory Methods
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64DualNumber Create(double real, double dual)
    {
        return new Float64DualNumber(real, dual);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64DualNumber FromReal(double real)
    {
        return new Float64DualNumber(real, 0d);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64DualNumber FromDual(double dual)
    {
        return new Float64DualNumber(0d, dual);
    }
    #endregion


    #region Conversions
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator Float64DualNumber(double real)
    {
        return new Float64DualNumber(real, 0d);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator Float64DualNumber(int real)
    {
        return new Float64DualNumber(real, 0d);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator Float64DualNumber(float real)
    {
        return new Float64DualNumber(real, 0d);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static explicit operator double(Float64DualNumber d)
    {
        return d.Real;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static explicit operator float(Float64DualNumber d)
    {
        return (float)d.Real;
    }
    #endregion


    #region Arithmetic Operators
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64DualNumber operator +(Float64DualNumber a, Float64DualNumber b)
    {
        return new Float64DualNumber(a.Real + b.Real, a.Dual + b.Dual);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64DualNumber operator +(Float64DualNumber a, double b)
    {
        return new Float64DualNumber(a.Real + b, a.Dual);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64DualNumber operator +(double a, Float64DualNumber b)
    {
        return new Float64DualNumber(a + b.Real, b.Dual);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64DualNumber operator -(Float64DualNumber a, Float64DualNumber b)
    {
        return new Float64DualNumber(a.Real - b.Real, a.Dual - b.Dual);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64DualNumber operator -(Float64DualNumber a, double b)
    {
        return new Float64DualNumber(a.Real - b, a.Dual);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64DualNumber operator -(double a, Float64DualNumber b)
    {
        return new Float64DualNumber(a - b.Real, -b.Dual);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64DualNumber operator -(Float64DualNumber a)
    {
        return new Float64DualNumber(-a.Real, -a.Dual);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64DualNumber operator *(Float64DualNumber a, Float64DualNumber b)
    {
        // (a + bε)(c + dε) = ac + (ad + bc)ε
        return new Float64DualNumber(
            a.Real * b.Real,
            a.Real * b.Dual + a.Dual * b.Real
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64DualNumber operator *(Float64DualNumber a, double b)
    {
        return new Float64DualNumber(a.Real * b, a.Dual * b);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64DualNumber operator *(double a, Float64DualNumber b)
    {
        return new Float64DualNumber(a * b.Real, a * b.Dual);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64DualNumber operator /(Float64DualNumber a, Float64DualNumber b)
    {
        var real = a.Real / b.Real;
        
        // Reuses 'real' to prevent premature overflow/underflow from squaring b.Real
        var dual = (a.Dual - real * b.Dual) / b.Real;
        return new Float64DualNumber(real, dual);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64DualNumber operator /(double a, Float64DualNumber b)
    {
        var real = a / b.Real;
        
        // Reuses 'real' to prevent premature overflow/underflow from squaring b.Real
        var dual = (-real * b.Dual) / b.Real;
        return new Float64DualNumber(real, dual);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64DualNumber operator /(Float64DualNumber a, double b)
    {
        return new Float64DualNumber(a.Real / b, a.Dual / b);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64DualNumber operator %(Float64DualNumber a, Float64DualNumber b)
    {
        var real = a.Real % b.Real;
        
        // n is the quotient, treated as a constant for the derivative
        var n = Math.Truncate(a.Real / b.Real); 
        var dual = a.Dual - n * b.Dual;
        
        return new Float64DualNumber(real, dual);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64DualNumber operator %(Float64DualNumber a, double b)
    {
        return new Float64DualNumber(a.Real % b, a.Dual);
    }
    #endregion


    #region Comparison Operators
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator >(Float64DualNumber a, Float64DualNumber b) => a.CompareTo(b) > 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator <(Float64DualNumber a, Float64DualNumber b) => a.CompareTo(b) < 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator >=(Float64DualNumber a, Float64DualNumber b) => a.CompareTo(b) >= 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator <=(Float64DualNumber a, Float64DualNumber b) => a.CompareTo(b) <= 0;

    #endregion

    
    public double Real { get; }
    
    public double Dual { get; }


    #region Constructors
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Float64DualNumber(double real, double dual)
    {
        if (real.IsNaN() || dual.IsNaN())
            throw new ArgumentException();
        
        Real = real;
        Dual = dual;
        
        Debug.Assert(IsValid());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out double real, out double dual)
    {
        real = Real;
        dual = Dual;
    }
    #endregion


    #region Validation
    public bool IsValid()
    {
        return Real.IsValid() && Dual.IsValid();
    }
    #endregion


    #region Properties

    public bool IsZero()
    {
        return Real.IsZero() && Dual.IsZero();
    }

    public bool IsNearZero(double tolerance = Float64Utils.DefaultTolerance)
    {
        return Real.IsNearZero(tolerance) && Dual.IsNearZero(tolerance);
    }

    public bool IsOne()
    {
        return Real.IsOne() && Dual.IsZero();
    }

    public bool IsMinusOne()
    {
        return Real.IsMinusOne() && Dual.IsZero();
    }

    public bool IsEpsilon()
    {
        return Real.IsZero() && Dual.IsOne();
    }

    public bool IsReal()
    {
        return Dual.IsZero();
    }

    public bool IsPureDual()
    {
        return Real.IsZero();
    }

    public bool IsInfinity()
    {
        return double.IsInfinity(Real) || double.IsInfinity(Dual);
    }

    public bool IsPositiveInfinity()
    {
        return double.IsPositiveInfinity(Real) || double.IsPositiveInfinity(Dual);
    }

    public bool IsNegativeInfinity()
    {
        return double.IsNegativeInfinity(Real) || double.IsNegativeInfinity(Dual);
    }

    public bool IsFinite()
    {
        return double.IsFinite(Real) && double.IsFinite(Dual);
    }

    public bool IsPositive()
    {
        return Real > 0;
    }

    public bool IsNegative()
    {
        return Real < 0;
    }

    public bool IsNearOne()
    {
        return Real.IsNearOne() && Dual.IsNearZero();
    }

    public Float64DualNumber Conjugate()
    {
        return new Float64DualNumber(Real, -Dual);
    }

    public double Norm()
    {
        return Math.Abs(Real);
    }

    public double NormSquared()
    {
        return Real * Real;
    }

    public Float64DualNumber Abs()
    {
        return new Float64DualNumber(Math.Abs(Real), Dual * Math.Sign(Real));
    }

    #endregion


    #region Comparison Methods
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CompareTo(Float64DualNumber other)
    {
        var realComparison = Real.CompareTo(other.Real);
        return realComparison != 0 ? realComparison : Dual.CompareTo(other.Dual);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CompareTo(double other)
    {
        var realComparison = Real.CompareTo(other);
        return realComparison != 0 ? realComparison : Dual.CompareTo(0d);
    }
    #endregion


    #region Elementary Functions
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Sqrt()
    {
        var sqrtReal = Math.Sqrt(Real);
        return new Float64DualNumber(sqrtReal, Dual / (2d * sqrtReal));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Cbrt()
    {
        var cbrtReal = Math.Cbrt(Real);
        return new Float64DualNumber(cbrtReal, Dual / (3d * cbrtReal * cbrtReal));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Exp()
    {
        var expReal = Math.Exp(Real);
        return new Float64DualNumber(expReal, Dual * expReal);
    }

    public Float64DualNumber Exp2()
    {
        var exp2Real = Math.Pow(2d, Real);
        return new Float64DualNumber(exp2Real, Dual * exp2Real * Ln2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Exp10()
    {
        var exp10Real = Math.Pow(10d, Real);
        return new Float64DualNumber(exp10Real, Dual * exp10Real * Ln10);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Log()
    {
        return new Float64DualNumber(Math.Log(Real), Dual / Real);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Log2()
    {
        return new Float64DualNumber(Math.Log2(Real), Dual / (Real * Ln2));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Log10()
    {
        return new Float64DualNumber(Math.Log10(Real), Dual / (Real * Ln10));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Log(double newBase)
    {
        var lnBase = Math.Log(newBase);
        return new Float64DualNumber(Math.Log(Real) / lnBase, Dual / (Real * lnBase));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Pow(double exponent)
    {
        if (exponent == 0d)
            return new Float64DualNumber(1d, 0d);
            
        if (exponent == 1d)
            return this;

        var powReal = Math.Pow(Real, exponent);
        var dual = Dual * exponent * Math.Pow(Real, exponent - 1d);
        
        // Prevent 0 * Infinity = NaN when evaluating limits at Real = 0 for constants
        if (Real == 0d && Dual == 0d)
            dual = 0d;

        return new Float64DualNumber(powReal, dual);
    }

    public Float64DualNumber Pow(Float64DualNumber exponent)
    {
        var powReal = Math.Pow(Real, exponent.Real);
        double dual;

        if (Real == 0d)
        {
            if (exponent.Real > 1d)
            {
                dual = 0d;
            }
            else if (exponent.Real == 1d)
            {
                dual = Dual;
            }
            else if (exponent.Real > 0d)
            {
                // For 0 < y < 1, the derivative approach infinity.
                // Multiplying by PositiveInfinity correctly applies the sign of Dual,
                // and Dual == 0 correctly catches the 0 * Infinity NaN case.
                dual = Dual == 0d ? 0d : double.PositiveInfinity * Dual;
            }
            else
            {
                // For y <= 0, 0^y is indeterminate or singular.
                dual = double.NaN;
            }
        }
        else if (Real > 0d)
        {
            // Standard chain rule works for positive base
            dual = exponent.Real * Math.Pow(Real, exponent.Real - 1d) * Dual +
                   powReal * Math.Log(Real) * exponent.Dual;
        }
        else // Real < 0
        {
            var expReal = exponent.Real;
            if (Math.Truncate(expReal) == expReal && double.IsFinite(expReal))
            {
                if (exponent.Dual == 0d)
                {
                    // Exponent is constant integer → derivative only from base
                    dual = exponent.Real * Math.Pow(Real, exponent.Real - 1d) * Dual;
                }
                else
                {
                    // Exponent varies continuously, but log(negative) is complex
                    dual = double.NaN;
                }
            }
            else
            {
                // Noninteger exponent → result is complex
                dual = double.NaN;
            }
        }

        return new Float64DualNumber(powReal, dual);
    }
    #endregion


    #region Trigonometric Functions
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Sin()
    {
        var (sin, cos) = Math.SinCos(Real);
        return new Float64DualNumber(sin, Dual * cos);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Cos()
    {
        var (sin, cos) = Math.SinCos(Real);
        return new Float64DualNumber(cos, -Dual * sin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (Float64DualNumber Sin, Float64DualNumber Cos) SinCos()
    {
        var (sin, cos) = Math.SinCos(Real);
        return (
            new Float64DualNumber(sin, Dual * cos), 
            new Float64DualNumber(cos, -Dual * sin)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Tan()
    {
        var tanReal = Math.Tan(Real);
        
        // d/dx tan(x) = 1 + tan²(x). Reusing tanReal avoids an expensive Math.Cos call.
        return new Float64DualNumber(tanReal, Dual * (1d + tanReal * tanReal));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Cot()
    {
        var cotReal = 1d / Math.Tan(Real);
        
        // d/dx cot(x) = -(1 + cot²(x)). Reusing cotReal avoids Sin/Cos calls.
        return new Float64DualNumber(cotReal, -Dual * (1d + cotReal * cotReal));
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Sec()
    {
        var (sin, cos) = Math.SinCos(Real);
        return new Float64DualNumber(1d / cos, Dual * sin / (cos * cos));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Csc()
    {
        var (sin, cos) = Math.SinCos(Real);
        return new Float64DualNumber(1d / sin, -Dual * cos / (sin * sin));
    }
    #endregion


    #region Inverse Trigonometric Functions
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber ArcSin()
    {
        return new Float64DualNumber(Math.Asin(Real), Dual / Math.Sqrt(1d - Real * Real));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber ArcCos()
    {
        return new Float64DualNumber(Math.Acos(Real), -Dual / Math.Sqrt(1d - Real * Real));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber ArcTan()
    {
        return new Float64DualNumber(Math.Atan(Real), Dual / (1d + Real * Real));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber ArcCot()
    {
        return new Float64DualNumber(Math.PI / 2d - Math.Atan(Real), -Dual / (1d + Real * Real));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber ArcSec()
    {
        return new Float64DualNumber(Math.Acos(1d / Real), Dual / (Math.Abs(Real) * Math.Sqrt(Real * Real - 1d)));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber ArcCsc()
    {
        return new Float64DualNumber(Math.Asin(1d / Real), -Dual / (Math.Abs(Real) * Math.Sqrt(Real * Real - 1d)));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber ArcTan2(Float64DualNumber x)
    {
        var denom = Real * Real + x.Real * x.Real;
        return new Float64DualNumber(
            Math.Atan2(Real, x.Real),
            (x.Real * Dual - Real * x.Dual) / denom
        );
    }
    #endregion


    #region Hyperbolic Functions
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Sinh()
    {
        return new Float64DualNumber(Math.Sinh(Real), Dual * Math.Cosh(Real));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Cosh()
    {
        return new Float64DualNumber(Math.Cosh(Real), Dual * Math.Sinh(Real));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Tanh()
    {
        var tanhReal = Math.Tanh(Real);
        
        // d/dx tanh(x) = 1 - tanh²(x). Reusing tanhReal avoids an expensive Math.Cosh call.
        return new Float64DualNumber(tanhReal, Dual * (1d - tanhReal * tanhReal));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Coth()
    {
        var cothReal = 1d / Math.Tanh(Real);
        
        // d/dx coth(x) = 1 - coth²(x).
        return new Float64DualNumber(cothReal, Dual * (1d - cothReal * cothReal));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Sech()
    {
        var cosh = Math.Cosh(Real);
        return new Float64DualNumber(1d / cosh, -Dual * Math.Sinh(Real) / (cosh * cosh));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Csch()
    {
        var sinh = Math.Sinh(Real);
        return new Float64DualNumber(1d / sinh, -Dual * Math.Cosh(Real) / (sinh * sinh));
    }
    #endregion


    #region Inverse Hyperbolic Functions
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber ArcSinh()
    {
        return new Float64DualNumber(Math.Asinh(Real), Dual / Math.Sqrt(Real * Real + 1d));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber ArcCosh()
    {
        return new Float64DualNumber(Math.Acosh(Real), Dual / Math.Sqrt(Real * Real - 1d));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber ArcTanh()
    {
        return new Float64DualNumber(Math.Atanh(Real), Dual / (1d - Real * Real));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber ArcCoth()
    {
        return new Float64DualNumber(Math.Atanh(1d / Real), -Dual / (Real * Real - 1d));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber ArcSech()
    {
        return new Float64DualNumber(Math.Acosh(1d / Real), -Dual / (Real * Math.Sqrt(1d - Real * Real)));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber ArcCsch()
    {
        return new Float64DualNumber(Math.Asinh(1d / Real), -Dual / (Math.Abs(Real) * Math.Sqrt(1d + Real * Real)));
    }
    #endregion


    #region Utility Methods
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Clamp(double min, double max)
    {
        var clampedReal = Math.Clamp(Real, min, max);
        
        // If the value was clamped to a boundary, the derivative with respect to the input is 0.
        var clampedDual = (clampedReal == Real) ? Dual : 0d; 
        return new Float64DualNumber(clampedReal, clampedDual);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Clamp(Float64DualNumber min, Float64DualNumber max)
    {
        var clampedReal = Math.Clamp(Real, min.Real, max.Real);
        
        // If clamped to a boundary, it inherits the derivative (dual) of that boundary.
        var clampedDual = clampedReal == min.Real ? min.Dual :
            clampedReal == max.Real ? max.Dual : 
            Dual;
        return new Float64DualNumber(clampedReal, clampedDual);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Lerp(Float64DualNumber other, double t)
    {
        return this + t * (other - this);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Ceiling()
    {
        return new Float64DualNumber(Math.Ceiling(Real), 0d);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Floor()
    {
        return new Float64DualNumber(Math.Floor(Real), 0d);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Round()
    {
        return new Float64DualNumber(Math.Round(Real), 0d);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Round(int digits)
    {
        return new Float64DualNumber(Math.Round(Real, digits), 0d);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Truncate()
    {
        return new Float64DualNumber(Math.Truncate(Real), 0d);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber CopySign(Float64DualNumber sign)
    {
        // If the sign bit of this number matches the target sign bit, derivative is positive.
        // Otherwise, inverted.
        var sameSign = double.IsNegative(Real) == double.IsNegative(sign.Real);
        return new Float64DualNumber(Math.CopySign(Real, sign.Real), sameSign ? Dual : -Dual);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber CopySign(double sign)
    {
        var sameSign = double.IsNegative(Real) == double.IsNegative(sign);
        return new Float64DualNumber(Math.CopySign(Real, sign), sameSign ? Dual : -Dual);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Max(Float64DualNumber other)
    {
        return Real >= other.Real ? this : other;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Min(Float64DualNumber other)
    {
        return Real <= other.Real ? this : other;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber Inverse()
    {
        var invReal = 1d / Real;
        return new Float64DualNumber(invReal, -Dual * invReal * invReal);
    }
    #endregion


    #region String Representation
    public override string ToString()
    {
        return $"({Real:G}, {Dual:G})";
    }

    public string ToString(string format)
    {
        return $"({Real.ToString(format)}, {Dual.ToString(format)})";
    }

    public string ToString(IFormatProvider provider)
    {
        return $"({Real.ToString(provider)}, {Dual.ToString(provider)})";
    }

    public string ToString(string format, IFormatProvider provider)
    {
        return $"({Real.ToString(format, provider)}, {Dual.ToString(format, provider)})";
    }
    #endregion
}