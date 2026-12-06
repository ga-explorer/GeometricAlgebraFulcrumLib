using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256
{
    /// <summary>
    /// Complex number with Float128 real and imaginary parts, intended as a high-precision
    /// reference ("ground truth") for binary64 <see cref="Complex"/> computations.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Multiplication and division accumulate the cross terms (a c - b d, ...) in
    /// <see cref="Float256"/>, so each component is accurate to about 2^-106 relative even
    /// under heavy cancellation (component-wise accuracy, not only norm-wise).</item>
    /// <item>Products and quotients are computed with exact power-of-two scaling, so they
    /// overflow / underflow only when the true result does.</item>
    /// <item>Infinities and NaNs follow C99 Annex G (an infinite part makes the value
    /// infinite even if the other part is NaN). Elementary functions use the principal
    /// branches and the branch-cut conventions (signed zeros) of C99 / Kahan.</item>
    /// <item>Parsing and formatting are exact and culture invariant by default.</item>
    /// </list>
    /// </remarks>
    public readonly struct Float128Complex(Float128 re, Float128 im)
        : IEquatable<Float128Complex>,
          IFormattable,
          IParsable<Float128Complex>,
          IAdditionOperators<Float128Complex, Float128Complex, Float128Complex>,
          ISubtractionOperators<Float128Complex, Float128Complex, Float128Complex>,
          IMultiplyOperators<Float128Complex, Float128Complex, Float128Complex>,
          IDivisionOperators<Float128Complex, Float128Complex, Float128Complex>,
          IUnaryNegationOperators<Float128Complex, Float128Complex>,
          IUnaryPlusOperators<Float128Complex, Float128Complex>,
          IEqualityOperators<Float128Complex, Float128Complex, bool>,
          IAdditiveIdentity<Float128Complex, Float128Complex>,
          IMultiplicativeIdentity<Float128Complex, Float128Complex>
    {
        /// <summary>|x| above which tanh(x + iy) is evaluated asymptotically.</summary>
        private const double TanhLargeArgument = 40.0;

        /// <summary>|z| above which atanh(z) is evaluated asymptotically.</summary>
        private const double AtanhLargeArgument = 1e150;

        public readonly Float128 Re = re;
        public readonly Float128 Im = im;

        #region Constants

        public static Float128Complex Zero => new(Float128.Zero, Float128.Zero);
        public static Float128Complex One => new(Float128.One, Float128.Zero);
        public static Float128Complex ImaginaryOne => new(Float128.Zero, Float128.One);
        public static Float128Complex I => ImaginaryOne;
        public static Float128Complex NaN => new(Float128.NaN, Float128.NaN);

        /// <summary>Complex infinity (+Infinity + 0i).</summary>
        public static Float128Complex Infinity => new(Float128.PositiveInfinity, Float128.Zero);

        static Float128Complex IAdditiveIdentity<Float128Complex, Float128Complex>.AdditiveIdentity => Zero;
        static Float128Complex IMultiplicativeIdentity<Float128Complex, Float128Complex>.MultiplicativeIdentity => One;

        #endregion

        #region Properties and classification

        public Float128 Real => Re;
        public Float128 Imaginary => Im;

        /// <summary>|z| (overflow-free).</summary>
        public Float128 Magnitude => Float128.Hypot(Re, Im);

        /// <summary>arg(z) in [-Pi, Pi].</summary>
        public Float128 Phase => Float128.Atan2(Im, Re);

        public bool IsZero => Re.IsZero() && Im.IsZero();
        public bool IsReal => Im.IsZero();
        public bool IsImaginary => Re.IsZero();

        /// <summary>True if either part is infinite (even if the other one is NaN), as in C99.</summary>
        public bool IsInfinity() => Re.IsInfinity() || Im.IsInfinity();

        /// <summary>True if a part is NaN and no part is infinite.</summary>
        public bool IsNaN() => !IsInfinity() && (Re.IsNaN() || Im.IsNaN());

        public bool IsFinite() => Re.IsFinite() && Im.IsFinite();

        #endregion

        #region Conversions

        public static implicit operator Float128Complex(Float128 re) => new(re, Float128.Zero);

        public static implicit operator Float128Complex(double re) => new(re, Float128.Zero);

        /// <summary>Exact conversion.</summary>
        public static implicit operator Float128Complex(Complex z) => new(z.Real, z.Imaginary);

        /// <summary>Rounds both parts to the nearest Float128.</summary>
        public static explicit operator Float128Complex(Float256Complex z) => new((Float128)z.Re, (Float128)z.Im);

        /// <summary>Both parts correctly rounded to double.</summary>
        public static explicit operator Complex(Float128Complex z) => new((double)z.Re, (double)z.Im);

        public static Float128Complex FromComplex(Complex z) => z;

        /// <summary>Both parts correctly rounded to double.</summary>
        public Complex ToComplex() => (Complex)this;

        public static Float128Complex FromPolarCoordinates(Float128 magnitude, Float128 phase)
        {
            var (s, c) = Float128.SinCos(phase);
            return new(magnitude * c, magnitude * s);
        }

        /// <summary>cos(theta) + i sin(theta).</summary>
        public static Float128Complex Cis(Float128 theta)
        {
            var (s, c) = Float128.SinCos(theta);
            return new(c, s);
        }

        public void Deconstruct(out Float128 re, out Float128 im)
        {
            re = Re;
            im = Im;
        }

        #endregion

        #region Helpers

        /// <summary>a * b keeping the IEEE sign of zero products.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Float128 MulZ(Float128 a, Float128 b)
            => a.IsZero() || b.IsZero() ? new Float128(a.X0 * b.X0) : a * b;

        /// <summary>a b - c d with the products and difference formed in Float256.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Float128 DotDiff(Float128 a, Float128 b, Float128 c, Float128 d)
            => (Float128)((Float256)a * b - (Float256)c * d);

        /// <summary>a b + c d with the products and sum formed in Float256.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Float128 DotSum(Float128 a, Float128 b, Float128 c, Float128 d)
            => (Float128)((Float256)a * b + (Float256)c * d);

        /// <summary>x^2 + y^2 - 1 without cancellation error (exact for double inputs).</summary>
        private static Float128 AbsSquaredMinusOne(Float128 x, Float128 y)
            => (Float128)(((Float256)x - 1.0) * ((Float256)x + 1.0) + (Float256)y * y);

        private static Float128Complex FromAccumulators(Float256 re, Float256 im)
            => new((Float128)re, (Float128)im);

        /// <summary>Exponent of max(|re|, |im|) when it is extreme (else 0), for exact rescaling.</summary>
        private static int ScalingExponent(Float128Complex z)
        {
            var m = Math.Max(Math.Abs(z.Re.X0), Math.Abs(z.Im.X0));
            if (!double.IsFinite(m) || m == 0.0)
                return 0;

            var e = Math.ILogB(m);
            return e > 400 || e < -400 ? e : 0;
        }

        /// <summary>z * 2^n (exact barring overflow / underflow).</summary>
        public static Float128Complex ScaleB(Float128Complex z, int n)
            => n == 0 ? z : new(Float128.ScaleB(z.Re, n), Float128.ScaleB(z.Im, n));

        private static double CopySignOneOrZero(double v)
            => Math.CopySign(double.IsInfinity(v) ? 1.0 : 0.0, v);

        private static double NaNToSignedZero(double v)
            => double.IsNaN(v) ? Math.CopySign(0.0, v) : v;

        #endregion

        #region Arithmetic

        public static Float128Complex operator +(Float128Complex value) => value;

        public static Float128Complex operator -(Float128Complex value) => new(-value.Re, -value.Im);

        public static Float128Complex operator +(Float128Complex a, Float128Complex b) => new(a.Re + b.Re, a.Im + b.Im);
        public static Float128Complex operator +(Float128Complex a, Float128 b) => new(a.Re + b, a.Im);
        public static Float128Complex operator +(Float128 a, Float128Complex b) => new(a + b.Re, b.Im);
        public static Float128Complex operator +(Float128Complex a, double b) => new(a.Re + b, a.Im);
        public static Float128Complex operator +(double a, Float128Complex b) => new(b.Re + a, b.Im);

        public static Float128Complex operator -(Float128Complex a, Float128Complex b) => new(a.Re - b.Re, a.Im - b.Im);
        public static Float128Complex operator -(Float128Complex a, Float128 b) => new(a.Re - b, a.Im);
        public static Float128Complex operator -(Float128 a, Float128Complex b) => new(a - b.Re, -b.Im);
        public static Float128Complex operator -(Float128Complex a, double b) => new(a.Re - b, a.Im);
        public static Float128Complex operator -(double a, Float128Complex b) => new(a - b.Re, -b.Im);

        /// <summary>
        /// Complex product with exact rescaling of extreme operands and C99 Annex G recovery of
        /// infinities.
        /// </summary>
        public static Float128Complex operator *(Float128Complex a, Float128Complex b)
        {
            var ka = ScalingExponent(a);
            var kb = ScalingExponent(b);

            if (ka != 0) a = ScaleB(a, -ka);
            if (kb != 0) b = ScaleB(b, -kb);

            var re = DotDiff(a.Re, b.Re, a.Im, b.Im);
            var im = DotSum(a.Re, b.Im, a.Im, b.Re);

            if (re.IsNaN() && im.IsNaN())
                return MultiplyRecover(a, b);

            return ScaleB(new Float128Complex(re, im), ka + kb);
        }

        public static Float128Complex operator *(Float128Complex a, Float128 b) => new(MulZ(a.Re, b), MulZ(a.Im, b));
        public static Float128Complex operator *(Float128 a, Float128Complex b) => new(MulZ(a, b.Re), MulZ(a, b.Im));
        public static Float128Complex operator *(Float128Complex a, double b) => a * (Float128)b;
        public static Float128Complex operator *(double a, Float128Complex b) => (Float128)a * b;

        private static Float128Complex MultiplyRecover(Float128Complex za, Float128Complex zb)
        {
            double a = za.Re.X0, b = za.Im.X0, c = zb.Re.X0, d = zb.Im.X0;
            var recalc = false;

            if (double.IsInfinity(a) || double.IsInfinity(b))
            {
                a = CopySignOneOrZero(a);
                b = CopySignOneOrZero(b);
                c = NaNToSignedZero(c);
                d = NaNToSignedZero(d);
                recalc = true;
            }

            if (double.IsInfinity(c) || double.IsInfinity(d))
            {
                c = CopySignOneOrZero(c);
                d = CopySignOneOrZero(d);
                a = NaNToSignedZero(a);
                b = NaNToSignedZero(b);
                recalc = true;
            }

            if (!recalc)
                return NaN;

            return new(double.PositiveInfinity * (a * c - b * d), double.PositiveInfinity * (a * d + b * c));
        }

        /// <summary>
        /// Complex quotient with exact power-of-two scaling of both operands (no premature
        /// overflow / underflow) and C99 Annex G handling of zeros and infinities.
        /// </summary>
        public static Float128Complex operator /(Float128Complex a, Float128Complex b)
        {
            var c = b.Re;
            var d = b.Im;
            var kb = 0;

            var m = Math.Max(Math.Abs(c.X0), Math.Abs(d.X0));
            if (double.IsFinite(m) && m != 0.0)
            {
                kb = Math.ILogB(m);
                c = Float128.ScaleB(c, -kb);
                d = Float128.ScaleB(d, -kb);
            }

            var ka = ScalingExponent(a);
            if (ka != 0) a = ScaleB(a, -ka);

            var denominator = Float128.Sqr(c) + Float128.Sqr(d);
            var re = DotSum(a.Re, c, a.Im, d) / denominator;
            var im = DotDiff(a.Im, c, a.Re, d) / denominator;

            if (re.IsNaN() && im.IsNaN())
                return DivideRecover(a.Re.X0, a.Im.X0, c.X0, d.X0, denominator.X0);

            return ScaleB(new Float128Complex(re, im), ka - kb);
        }

        private static Float128Complex DivideRecover(double a, double b, double c, double d, double denominator)
        {
            if (denominator == 0.0 && (!double.IsNaN(a) || !double.IsNaN(b)))
            {
                var inf = Math.CopySign(double.PositiveInfinity, c);
                return new(inf * a, inf * b);
            }

            if ((double.IsInfinity(a) || double.IsInfinity(b)) && double.IsFinite(c) && double.IsFinite(d))
            {
                a = CopySignOneOrZero(a);
                b = CopySignOneOrZero(b);
                return new(double.PositiveInfinity * (a * c + b * d), double.PositiveInfinity * (b * c - a * d));
            }

            if ((double.IsInfinity(c) || double.IsInfinity(d)) && double.IsFinite(a) && double.IsFinite(b))
            {
                c = CopySignOneOrZero(c);
                d = CopySignOneOrZero(d);
                return new(0.0 * (a * c + b * d), 0.0 * (b * c - a * d));
            }

            return NaN;
        }

        public static Float128Complex operator /(Float128Complex a, Float128 b) => new(a.Re / b, a.Im / b);
        public static Float128Complex operator /(Float128Complex a, double b) => new(a.Re / b, a.Im / b);
        public static Float128Complex operator /(Float128 a, Float128Complex b) => new Float128Complex(a, Float128.Zero) / b;
        public static Float128Complex operator /(double a, Float128Complex b) => new Float128Complex(a, Float128.Zero) / b;

        public static Float128Complex Add(Float128Complex a, Float128Complex b) => a + b;
        public static Float128Complex Subtract(Float128Complex a, Float128Complex b) => a - b;
        public static Float128Complex Multiply(Float128Complex a, Float128Complex b) => a * b;
        public static Float128Complex Divide(Float128Complex a, Float128Complex b) => a / b;
        public static Float128Complex Negate(Float128Complex z) => -z;

        /// <summary>
        /// Faster product evaluated directly in Float128 arithmetic (no rescaling, no special
        /// value recovery).
        /// </summary>
        public static Float128Complex MultiplyFast(Float128Complex a, Float128Complex b)
            => new(a.Re * b.Re - a.Im * b.Im, a.Re * b.Im + a.Im * b.Re);

        public static Float128Complex Reciprocal(Float128Complex z) => One / z;

        public static Float128Complex Square(Float128Complex z) => z * z;

        #endregion

        #region Norms and related

        public Float128Complex Conjugate() => new(Re, -Im);

        public static Float128Complex Conjugate(Float128Complex z) => new(z.Re, -z.Im);

        /// <summary>|z|^2 = re^2 + im^2 (no cancellation).</summary>
        public Float128 AbsSquared() => Float128.Sqr(Re) + Float128.Sqr(Im);

        /// <summary>|z|^2 = re^2 + im^2.</summary>
        public static Float128 Norm(Float128Complex z) => z.AbsSquared();

        /// <summary>|z| without intermediate overflow / underflow (+Infinity if a part is infinite).</summary>
        public Float128 Abs() => Float128.Hypot(Re, Im);

        public static Float128 Abs(Float128Complex z) => Float128.Hypot(z.Re, z.Im);

        /// <summary>|z| correctly rounded to double.</summary>
        public double AbsDouble() => (double)Abs();

        /// <summary>arg(z) in [-Pi, Pi] (signed zeros select the branch on the negative real axis).</summary>
        public static Float128 Arg(Float128Complex z) => Float128.Atan2(z.Im, z.Re);

        #endregion

        #region Exponential, logarithm, powers, roots

        public static Float128Complex Exp(Float128Complex z)
        {
            var x = z.Re;
            var y = z.Im;

            if (y.IsZero())
                return new(Float128.Exp(x), y);

            if (x.IsNaN())
                return NaN;

            if (x.IsInfinity())
            {
                if (x.X0 < 0.0)
                {
                    if (!y.IsFinite())
                        return Zero;

                    var (s0, c0) = Float128.SinCos(y);
                    return new(MulZ(Float128.Zero, c0), MulZ(Float128.Zero, s0));
                }

                if (!y.IsFinite())
                    return new(x, Float128.NaN);

                var (s1, c1) = Float128.SinCos(y);
                return new(x * c1, x * s1);
            }

            if (!y.IsFinite())
                return NaN;

            var (s, c) = Float128.SinCos(y);

            if (x.X0 > 700.0)
            {
                // e^x overflows before the product with cos / sin does
                var h = Float128.Exp(x * 0.5);
                return new(h * c * h, h * s * h);
            }

            var e = Float128.Exp(x);
            return new(e * c, e * s);
        }

        /// <summary>
        /// Principal natural logarithm: ln|z| + i arg(z), arg in [-Pi, Pi]. ln|z| is computed as
        /// log1p(|z|^2 - 1) / 2 near the unit circle, so it keeps full relative accuracy there.
        /// </summary>
        public static Float128Complex Log(Float128Complex z)
        {
            var x = z.Re;
            var y = z.Im;

            if (z.IsInfinity())
                return new(Float128.PositiveInfinity, x.IsNaN() || y.IsNaN() ? Float128.NaN : Float128.Atan2(y, x));

            if (z.IsNaN())
                return NaN;

            var theta = Float128.Atan2(y, x);
            var ax = Float128.Abs(x);
            var ay = Float128.Abs(y);

            if (ay > ax)
                (ax, ay) = (ay, ax);

            if (ax.IsZero())
                return new(Float128.NegativeInfinity, theta);

            Float128 re;
            var approxAbs2 = ax.X0 * ax.X0 + ay.X0 * ay.X0;

            if (approxAbs2 > 0.5 && approxAbs2 < 2.0)
                re = Float128.Log1P(AbsSquaredMinusOne(ax, ay)) * 0.5;
            else
                re = Float128.Log(Float128.Hypot(ax, ay));

            return new(re, theta);
        }

        public static Float128Complex Log10(Float128Complex z) => Log(z) * Float128.Log10E;

        public static Float128Complex Log2(Float128Complex z) => Log(z) * Float128.Log2E;

        public static Float128Complex Log(Float128Complex z, Float128Complex newBase) => Log(z) / Log(newBase);

        /// <summary>
        /// Principal square root (Kahan): non-negative real part, imaginary part with the sign
        /// of Im(z) (signed zeros select the side of the branch cut on the negative real axis).
        /// </summary>
        public static Float128Complex Sqrt(Float128Complex z)
        {
            var x = z.Re;
            var y = z.Im;

            if (y.IsInfinity())
                return new(Float128.PositiveInfinity, y);

            if (x.IsNaN())
                return NaN;

            if (x.IsInfinity())
            {
                if (x.X0 > 0.0)
                    return new(x, y.IsNaN() ? y : Float128.CopySign(Float128.Zero, y));

                return y.IsNaN()
                    ? new Float128Complex(Float128.NaN, Float128.PositiveInfinity)
                    : new Float128Complex(Float128.Zero, Float128.CopySign(Float128.PositiveInfinity, y));
            }

            if (y.IsNaN())
                return NaN;

            if (x.IsZero() && y.IsZero())
                return new(Float128.Zero, y);

            // Exact rescaling by an even power of two for huge / tiny arguments
            var j = 0;
            var e = Math.ILogB(Math.Max(Math.Abs(x.X0), Math.Abs(y.X0)));
            if (e > 1000 || e < -1000)
            {
                j = e / 2;
                x = Float128.ScaleB(x, -2 * j);
                y = Float128.ScaleB(y, -2 * j);
            }

            var t = Float128.Sqrt((Float128.Abs(x) + Float128.Hypot(x, y)) * 0.5);
            var twoT = t * 2.0;

            var r = x.X0 >= 0.0
                ? new Float128Complex(t, y / twoT)
                : new Float128Complex(Float128.Abs(y) / twoT, Float128.CopySign(t, y));

            return ScaleB(r, j);
        }

        /// <summary>z^n by binary powering (z^0 == 1).</summary>
        public static Float128Complex Pow(Float128Complex z, int n)
        {
            if (n == 0)
                return One;

            var count = Math.Abs((long)n);
            var result = One;
            var p = z;

            while (true)
            {
                if ((count & 1) != 0)
                    result *= p;

                count >>= 1;
                if (count == 0)
                    break;

                p *= p;
            }

            return n < 0 ? One / result : result;
        }

        /// <summary>
        /// Principal power exp(w log z). Integer real exponents use binary powering. The accuracy
        /// is limited by the condition number |w log z|.
        /// </summary>
        public static Float128Complex Pow(Float128Complex z, Float128Complex w)
        {
            if (w.IsZero)
                return One;

            if (z.IsZero)
                return w.Re.X0 > 0.0 ? Zero : NaN;

            if (w.Im.IsZero() && w.Re.IsInteger() && Math.Abs(w.Re.X0) <= int.MaxValue)
                return Pow(z, (int)w.Re.X0);

            return Exp(w * Log(z));
        }

        public static Float128Complex Pow(Float128Complex z, Float128 x) => Pow(z, new Float128Complex(x, Float128.Zero));

        public static Float128Complex Pow(Float128Complex z, double x) => Pow(z, new Float128Complex(x, Float128.Zero));

        #endregion

        #region Trigonometric and hyperbolic functions

        public static Float128Complex Sinh(Float128Complex z)
        {
            var x = z.Re;
            var y = z.Im;

            if (y.IsZero())
                return new(Float128.Sinh(x), y);

            if (x.IsZero())
                return new(MulZ(x, Float128.Cos(y)), Float128.Sin(y));

            var (s, c) = Float128.SinCos(y);
            return new(MulZ(Float128.Sinh(x), c), MulZ(Float128.Cosh(x), s));
        }

        public static Float128Complex Cosh(Float128Complex z)
        {
            var x = z.Re;
            var y = z.Im;

            if (y.IsZero())
                return new(Float128.Cosh(x), MulZ(Float128.Sinh(x), y));

            if (x.IsZero())
                return new(Float128.Cos(y), MulZ(x, Float128.Sin(y)));

            var (s, c) = Float128.SinCos(y);
            return new(MulZ(Float128.Cosh(x), c), MulZ(Float128.Sinh(x), s));
        }

        /// <summary>
        /// tanh(z) by Kahan's cancellation-free formula, with an asymptotic form for large |Re z|.
        /// </summary>
        public static Float128Complex Tanh(Float128Complex z)
        {
            var x = z.Re;
            var y = z.Im;

            if (x.IsNaN())
                return y.IsZero() ? new Float128Complex(x, y) : NaN;

            if (x.IsInfinity())
            {
                var im = y.IsFinite()
                    ? Float128.CopySign(Float128.Zero, Float128.Sin(y) * Float128.Cos(y))
                    : Float128.Zero;

                return new(Float128.CopySign(Float128.One, x), im);
            }

            if (y.IsZero())
                return new(Float128.Tanh(x), y);

            if (!y.IsFinite())
                return NaN;

            var ax = Float128.Abs(x);
            if (ax.X0 > TanhLargeArgument)
            {
                // Im = sin(2y) / (cosh 2x + cos 2y) = 2 sin(2y) e^{-2|x|} (1 + O(e^{-2|x|}))
                var e = Float128.Exp(ax * -2.0);
                return new(Float128.CopySign(Float128.One, x), Float128.Sin(y * 2.0) * e * 2.0);
            }

            var t = Float128.Tan(y);
            var beta = Float128.One + Float128.Sqr(t);
            var s = Float128.Sinh(x);
            var rho = Float128.Sqrt(Float128.One + Float128.Sqr(s));
            var denominator = Float128.One + beta * Float128.Sqr(s);

            return new(beta * rho * s / denominator, t / denominator);
        }

        /// <summary>sin(z) = -i sinh(iz).</summary>
        public static Float128Complex Sin(Float128Complex z)
        {
            var w = Sinh(new Float128Complex(-z.Im, z.Re));
            return new(w.Im, -w.Re);
        }

        /// <summary>cos(z) = cosh(iz).</summary>
        public static Float128Complex Cos(Float128Complex z) => Cosh(new Float128Complex(-z.Im, z.Re));

        /// <summary>tan(z) = -i tanh(iz).</summary>
        public static Float128Complex Tan(Float128Complex z)
        {
            var w = Tanh(new Float128Complex(-z.Im, z.Re));
            return new(w.Im, -w.Re);
        }

        /// <summary>Computes sin(z) and cos(z).</summary>
        public static (Float128Complex Sin, Float128Complex Cos) SinCos(Float128Complex z) => (Sin(z), Cos(z));

        #endregion

        #region Inverse trigonometric and hyperbolic functions

        /// <summary>
        /// Principal arcsine (Kahan): Re in [-Pi/2, Pi/2]; branch cuts (-inf, -1] and [1, +inf)
        /// on the real axis, continuous with the quadrant selected by the sign of Im z.
        /// </summary>
        public static Float128Complex Asin(Float128Complex z)
        {
            if (!z.IsFinite())
            {
                if (!z.IsInfinity()) return NaN;

                var w = Asinh(new Float128Complex(-z.Im, z.Re));
                return new(w.Im, -w.Re);
            }

            if (z.Im.IsZero() && Float128.Abs(z.Re) <= 1.0)
                return new(Float128.Asin(z.Re), z.Im);

            var s1 = Sqrt(new Float128Complex(1.0 - z.Re, -z.Im)); // sqrt(1 - z)
            var s2 = Sqrt(new Float128Complex(1.0 + z.Re, z.Im));  // sqrt(1 + z)

            // Both expressions below add terms of equal sign: no cancellation.
            var re = Float128.Atan2(z.Re, s1.Re * s2.Re - s1.Im * s2.Im);
            var im = Float128.Asinh(s1.Re * s2.Im - s1.Im * s2.Re);

            return new(re, im);
        }

        /// <summary>
        /// Principal arccosine (Kahan): Re in [0, Pi]; same branch cuts as Asin.
        /// </summary>
        public static Float128Complex Acos(Float128Complex z)
        {
            if (!z.IsFinite())
            {
                if (!z.IsInfinity()) return NaN;

                var re0 = Float128.Atan2(Float128.Abs(z.Im), z.Re);
                return new(re0, -Float128.CopySign(Float128.PositiveInfinity, z.Im));
            }

            if (z.Im.IsZero() && Float128.Abs(z.Re) <= 1.0)
                return new(Float128.Acos(z.Re), -z.Im);

            var s1 = Sqrt(new Float128Complex(1.0 - z.Re, -z.Im)); // sqrt(1 - z)
            var s2 = Sqrt(new Float128Complex(1.0 + z.Re, z.Im));  // sqrt(1 + z)

            var re = Float128.Atan2(s1.Re, s2.Re) * 2.0;
            var im = Float128.Asinh(s2.Re * s1.Im - s2.Im * s1.Re);

            return new(re, im);
        }

        /// <summary>
        /// Principal arctangent: atan(z) = -i atanh(iz); branch cuts on the imaginary axis
        /// outside [-i, i].
        /// </summary>
        public static Float128Complex Atan(Float128Complex z)
        {
            if (z.Im.IsZero())
                return new(Float128.Atan(z.Re), z.Im);

            var w = Atanh(new Float128Complex(-z.Im, z.Re));
            return new(w.Im, -w.Re);
        }

        /// <summary>
        /// Principal inverse hyperbolic sine: asinh(z) = -i asin(iz); branch cuts on the
        /// imaginary axis outside [-i, i].
        /// </summary>
        public static Float128Complex Asinh(Float128Complex z)
        {
            if (!z.IsFinite())
            {
                if (!z.IsInfinity()) return NaN;

                return new(
                    Float128.CopySign(Float128.PositiveInfinity, z.Re),
                    z.Re.IsNaN() || z.Im.IsNaN() ? Float128.NaN : Float128.Atan2(z.Im, Float128.Abs(z.Re))
                );
            }

            if (z.Im.IsZero())
                return new(Float128.Asinh(z.Re), z.Im);

            var w = Asin(new Float128Complex(-z.Im, z.Re));
            return new(w.Im, -w.Re);
        }

        /// <summary>
        /// Principal inverse hyperbolic cosine (Kahan): Re >= 0, Im in [-Pi, Pi];
        /// branch cut (-inf, 1] on the real axis.
        /// </summary>
        public static Float128Complex Acosh(Float128Complex z)
        {
            if (!z.IsFinite())
            {
                if (!z.IsInfinity()) return NaN;

                var im0 = z.Re.IsNaN() || z.Im.IsNaN()
                    ? Float128.NaN
                    : Float128.CopySign(Float128.Atan2(Float128.Abs(z.Im), z.Re), z.Im);

                return new(Float128.PositiveInfinity, im0);
            }

            if (z.Im.IsZero() && z.Re >= 1.0)
                return new(Float128.Acosh(z.Re), z.Im);

            var s1 = Sqrt(new Float128Complex(z.Re - 1.0, z.Im)); // sqrt(z - 1)
            var s2 = Sqrt(new Float128Complex(z.Re + 1.0, z.Im)); // sqrt(z + 1)

            var re = Float128.Asinh(s1.Re * s2.Re + s1.Im * s2.Im);
            var im = Float128.Atan2(s1.Im, s2.Re) * 2.0;

            return new(re, im);
        }

        /// <summary>
        /// Principal inverse hyperbolic tangent: Im in [-Pi/2, Pi/2]; branch cuts (-inf, -1]
        /// and [1, +inf) on the real axis. The real part uses log1p for full relative accuracy.
        /// </summary>
        public static Float128Complex Atanh(Float128Complex z)
        {
            var x = z.Re;
            var y = z.Im;

            if (!z.IsFinite())
            {
                if (!z.IsInfinity()) return NaN;

                return new(Float128.CopySign(Float128.Zero, x), y.IsNaN() ? Float128.NaN : Float128.CopySign(Float128.PiOver2, y));
            }

            if (y.IsZero() && Float128.Abs(x) < 1.0)
                return new(Float128.Atanh(x), y);

            // atanh is odd: work with Re z >= 0 so that the log1p argument is non-negative
            if (double.IsNegative(x.X0))
                return -Atanh(-z);

            if (Float128.Max(x, Float128.Abs(y)).X0 > AtanhLargeArgument)
            {
                // atanh(z) = 1/z + i sign(y) Pi/2 + O(1/z^3)
                var r = Reciprocal(z);
                return new(r.Re, Float128.CopySign(Float128.PiOver2, y));
            }

            var oneMinusX = 1.0 - x;
            var y2 = Float128.Sqr(y);

            var re = Float128.Log1P(x * 4.0 / (Float128.Sqr(oneMinusX) + y2)) * 0.25;
            var im = Float128.Atan2(y * 2.0, oneMinusX * (1.0 + x) - y2) * 0.5;

            return new(re, im);
        }

        #endregion

        #region Accurate accumulation of double data

        /// <summary>Sum of double complex values, accumulated in Float256.</summary>
        public static Float128Complex Sum(ReadOnlySpan<Complex> values)
        {
            var re = Float256.Zero;
            var im = Float256.Zero;

            foreach (var v in values)
            {
                re += v.Real;
                im += v.Imaginary;
            }

            return FromAccumulators(re, im);
        }

        /// <summary>
        /// Bilinear dot product sum(a_i b_i) of double complex vectors; every product is exact and
        /// the sums are accumulated in Float256.
        /// </summary>
        public static Float128Complex Dot(ReadOnlySpan<Complex> a, ReadOnlySpan<Complex> b)
        {
            if (a.Length != b.Length)
                throw new ArgumentException("Vectors must have the same length.");

            var re = Float256.Zero;
            var im = Float256.Zero;

            for (var i = 0; i < a.Length; i++)
            {
                double ar = a[i].Real, ai = a[i].Imaginary, br = b[i].Real, bi = b[i].Imaginary;

                re += Float128.Multiply(ar, br);
                re -= Float128.Multiply(ai, bi);
                im += Float128.Multiply(ar, bi);
                im += Float128.Multiply(ai, br);
            }

            return FromAccumulators(re, im);
        }

        /// <summary>
        /// Hermitian dot product sum(conj(a_i) b_i) of double complex vectors (exact products,
        /// Float256 accumulation).
        /// </summary>
        public static Float128Complex DotConjugate(ReadOnlySpan<Complex> a, ReadOnlySpan<Complex> b)
        {
            if (a.Length != b.Length)
                throw new ArgumentException("Vectors must have the same length.");

            var re = Float256.Zero;
            var im = Float256.Zero;

            for (var i = 0; i < a.Length; i++)
            {
                double ar = a[i].Real, ai = a[i].Imaginary, br = b[i].Real, bi = b[i].Imaginary;

                re += Float128.Multiply(ar, br);
                re += Float128.Multiply(ai, bi);
                im += Float128.Multiply(ar, bi);
                im -= Float128.Multiply(ai, br);
            }

            return FromAccumulators(re, im);
        }

        #endregion

        #region Equality

        /// <summary>IEEE semantics: false if any part is NaN.</summary>
        public static bool operator ==(Float128Complex left, Float128Complex right) => left.Re == right.Re && left.Im == right.Im;

        public static bool operator !=(Float128Complex left, Float128Complex right) => !(left == right);

        /// <summary>Component-wise equality where NaN equals NaN, suitable for hashing.</summary>
        public bool Equals(Float128Complex other) => Re.Equals(other.Re) && Im.Equals(other.Im);

        public override bool Equals(object? obj) => obj is Float128Complex other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Re, Im);

        #endregion

        #region Parsing and formatting

        /// <summary>
        /// Formats as "(re, im)" ("(re; im)" when the culture uses ',' as decimal separator) with
        /// both parts in the given real format (G, R, E, F; exact decimal conversion).
        /// </summary>
        public string ToString(string? format, IFormatProvider? formatProvider)
        {
            var nfi = NumberFormatInfo.GetInstance(formatProvider);
            var separator = nfi.NumberDecimalSeparator == "," ? "; " : ", ";

            return "(" + Re.ToString(format, formatProvider) + separator + Im.ToString(format, formatProvider) + ")";
        }

        public override string ToString() => ToString("G", CultureInfo.InvariantCulture);

        public string ToString(string? format) => ToString(format, CultureInfo.InvariantCulture);

        public string ToString(IFormatProvider? provider) => ToString("G", provider);

        public static Float128Complex Parse(string s) => Parse(s, CultureInfo.InvariantCulture);

        public static Float128Complex Parse(string s, IFormatProvider? provider)
        {
            ArgumentNullException.ThrowIfNull(s);

            if (TryParse(s.AsSpan(), provider, out var result))
                return result;

            throw new FormatException($"The input string '{s}' was not in a correct complex number format.");
        }

        public static bool TryParse([NotNullWhen(true)] string? s, out Float128Complex result)
            => TryParse(s, CultureInfo.InvariantCulture, out result);

        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Float128Complex result)
        {
            if (s is null)
            {
                result = Zero;
                return false;
            }

            return TryParse(s.AsSpan(), provider, out result);
        }

        /// <summary>
        /// Accepts "(re, im)", "(re; im)", "&lt;re; im&gt;" (System.Numerics.Complex formats) and
        /// algebraic forms such as "1.5-2i", "-3e-5i", "2 + 1j", "i", "-i" or a plain real number.
        /// </summary>
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Float128Complex result)
        {
            result = Zero;
            s = s.Trim();

            if (s.IsEmpty)
                return false;

            if ((s[0] == '(' && s[^1] == ')') || (s[0] == '<' && s[^1] == '>'))
            {
                var inner = s[1..^1];
                var sep = inner.IndexOf(';');
                if (sep < 0) sep = inner.LastIndexOf(',');
                if (sep < 0) return false;

                if (!Float128.TryParse(inner[..sep], provider, out var reTuple) ||
                    !Float128.TryParse(inner[(sep + 1)..], provider, out var imTuple))
                    return false;

                result = new(reTuple, imTuple);
                return true;
            }

            var last = s[^1];
            if (last != 'i' && last != 'j' && last != 'I' && last != 'J')
            {
                if (!Float128.TryParse(s, provider, out var realOnly))
                    return false;

                result = new(realOnly, Float128.Zero);
                return true;
            }

            var body = s[..^1].TrimEnd();
            if (body.Length > 0 && body[^1] == '*')
                body = body[..^1].TrimEnd();

            // Split at the last sign that is not the leading sign or an exponent sign
            var split = -1;
            for (var k = body.Length - 1; k > 0; k--)
            {
                var ch = body[k];
                if ((ch == '+' || ch == '-') && body[k - 1] != 'e' && body[k - 1] != 'E')
                {
                    split = k;
                    break;
                }
            }

            var rePart = split < 0 ? ReadOnlySpan<char>.Empty : body[..split].TrimEnd();
            var imPart = (split < 0 ? body : body[split..]).Trim();

            Float128 imValue;
            if (imPart.IsEmpty || (imPart.Length == 1 && imPart[0] == '+'))
            {
                imValue = Float128.One;
            }
            else if (imPart.Length == 1 && imPart[0] == '-')
            {
                imValue = Float128.NegativeOne;
            }
            else if (imPart[0] == '+' || imPart[0] == '-')
            {
                if (!Float128.TryParse(imPart[1..].TrimStart(), provider, out imValue))
                    return false;

                if (imPart[0] == '-')
                    imValue = -imValue;
            }
            else if (!Float128.TryParse(imPart, provider, out imValue))
            {
                return false;
            }

            var reValue = Float128.Zero;
            if (!rePart.IsEmpty && !Float128.TryParse(rePart, provider, out reValue))
                return false;

            result = new(reValue, imValue);
            return true;
        }

        #endregion
    }
}
