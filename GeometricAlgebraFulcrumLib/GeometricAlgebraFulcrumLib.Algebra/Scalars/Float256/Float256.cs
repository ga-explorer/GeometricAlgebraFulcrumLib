using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256
{
    /// <summary>
    /// A quad-double floating point number: the unevaluated sum X0 + X1 + X2 + X3 of four IEEE
    /// doubles, each at most half an ulp of the previous one, giving about 212 bits (63 decimal
    /// digits) of precision with the exponent range of double.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Algorithms follow Hida, Li &amp; Bailey (qd library). The default operators use the
    /// accurate variants (Shewchuk/Boldo addition, full quad-double multiplication and
    /// five-term long division), so every basic operation has a relative error of a few
    /// units of 2^-212 even under heavy cancellation. The faster "Sloppy" variants are
    /// available as methods. Full precision is only available while all components stay normal
    /// doubles, i.e. for magnitudes roughly in [2^-862, 2^1023].
    /// </para>
    /// <para>
    /// Parsing and formatting are exact (BigInteger based) and culture invariant by default.
    /// </para>
    /// </remarks>
    public readonly partial struct Float256(double x0, double x1 = 0, double x2 = 0, double x3 = 0)
        : IComparable<Float256>,
          IComparable,
          IEquatable<Float256>,
          IConvertible,
          IFormattable,
          IParsable<Float256>,
          IAdditionOperators<Float256, Float256, Float256>,
          ISubtractionOperators<Float256, Float256, Float256>,
          IMultiplyOperators<Float256, Float256, Float256>,
          IDivisionOperators<Float256, Float256, Float256>,
          IModulusOperators<Float256, Float256, Float256>,
          IUnaryNegationOperators<Float256, Float256>,
          IUnaryPlusOperators<Float256, Float256>,
          IIncrementOperators<Float256>,
          IDecrementOperators<Float256>,
          IComparisonOperators<Float256, Float256, bool>,
          IAdditiveIdentity<Float256, Float256>,
          IMultiplicativeIdentity<Float256, Float256>,
          IMinMaxValue<Float256>
    {
        /// <summary>
        /// Number of significant decimal digits used by the default "G" format.
        /// </summary>
        public const int DefaultDigits = 63;

        /// <summary>
        /// Number of significant decimal digits used by the "R" (round-trip) format.
        /// </summary>
        public const int RoundTripDigits = 66;

        internal readonly double X0 = x0;
        internal readonly double X1 = x1;
        internal readonly double X2 = x2;
        internal readonly double X3 = x3;

        #region Special values

        public static Float256 Zero => new(0.0);
        public static Float256 One => new(1.0);
        public static Float256 NegativeOne => new(-1.0);
        public static Float256 Two => new(2.0);
        public static Float256 Half => new(0.5);

        public static Float256 NaN => new(double.NaN);
        public static Float256 PositiveInfinity => new(double.PositiveInfinity);
        public static Float256 NegativeInfinity => new(double.NegativeInfinity);

        /// <summary>
        /// Largest finite Float256 value.
        /// </summary>
        public static Float256 MaxValue => new(
            1.7976931348623157e+308, 9.979201547673598e+291, 5.5395696628011126e+275, 3.075078893078405e+259
        );

        /// <summary>
        /// Most negative finite Float256 value.
        /// </summary>
        public static Float256 MinValue => new(
            -1.7976931348623157e+308, -9.979201547673598e+291, -5.5395696628011126e+275, -3.075078893078405e+259
        );

        /// <summary>
        /// Relative precision 2^-209 (same convention as the qd library).
        /// </summary>
        public static Float256 Epsilon => new(1.2154326714572542e-63);

        static Float256 IAdditiveIdentity<Float256, Float256>.AdditiveIdentity => Zero;
        static Float256 IMultiplicativeIdentity<Float256, Float256>.MultiplicativeIdentity => One;
        static Float256 IMinMaxValue<Float256>.MaxValue => MaxValue;
        static Float256 IMinMaxValue<Float256>.MinValue => MinValue;

        #endregion

        #region Addition

        /// <summary>
        /// Accurate (IEEE-style) addition: the first four components of the exact sum are
        /// computed correctly (Shewchuk / Boldo merge with double-length accumulator).
        /// </summary>
        public static Float256 operator +(Float256 left, Float256 right)
        {
            if (!double.IsFinite(left.X0) || !double.IsFinite(right.X0))
                return new Float256(left.X0 + right.X0);

            if (right.X0 == 0.0)
                return left.X0 == 0.0 ? new Float256(left.X0 + right.X0) : left;

            if (left.X0 == 0.0)
                return right;

            Span<double> a = stackalloc double[] { left.X0, left.X1, left.X2, left.X3 };
            Span<double> b = stackalloc double[] { right.X0, right.X1, right.X2, right.X3 };
            Span<double> x = stackalloc double[4];
            x.Clear();

            int i = 0, j = 0, k = 0;

            var u = Math.Abs(a[i]) > Math.Abs(b[j]) ? a[i++] : b[j++];
            var v = Math.Abs(a[i]) > Math.Abs(b[j]) ? a[i++] : b[j++];

            (u, v) = Float256Utils.QuickTwoSum(u, v);

            while (k < 4)
            {
                if (i >= 4 && j >= 4)
                {
                    x[k] = u;
                    if (k < 3)
                        x[++k] = v;

                    break;
                }

                double t;
                if (i >= 4)
                    t = b[j++];
                else if (j >= 4)
                    t = a[i++];
                else if (Math.Abs(a[i]) > Math.Abs(b[j]))
                    t = a[i++];
                else
                    t = b[j++];

                var s = QuickThreeAccum(ref u, ref v, t);

                if (s != 0.0)
                    x[k++] = s;
            }

            // Add the remaining (tiny) terms
            for (var m = i; m < 4; m++)
                x[3] += a[m];

            for (var m = j; m < 4; m++)
                x[3] += b[m];

            return Renormalize(x[0], x[1], x[2], x[3]);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 operator +(Float256 left, Float128 right) => left + (Float256)right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 operator +(Float128 left, Float256 right) => right + (Float256)left;

        /// <summary>
        /// Exact grow-expansion of a quad-double by a double, then renormalized.
        /// </summary>
        public static Float256 operator +(Float256 left, double right)
        {
            if (!double.IsFinite(left.X0) || !double.IsFinite(right))
                return new Float256(left.X0 + right);

            var (c0, e) = Float256Utils.TwoSum(left.X0, right);
            (var c1, e) = Float256Utils.TwoSum(left.X1, e);
            (var c2, e) = Float256Utils.TwoSum(left.X2, e);
            (var c3, e) = Float256Utils.TwoSum(left.X3, e);

            return Renormalize(c0, c1, c2, c3, e);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 operator +(double left, Float256 right) => right + left;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 operator +(Float256 value) => value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 operator ++(Float256 value) => value + 1.0;

        /// <summary>
        /// Exact sum of two doubles.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 Add(double left, double right) => Float256Utils.TwoSumD(left, right);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float256 Add(Float256 other) => this + other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float256 Add(Float128 other) => this + other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float256 Add(double other) => this + other;

        /// <summary>
        /// Faster addition satisfying only the weaker (Cray-style) error bound
        /// |error| &lt;= 2^-211 max(|a|, |b|); may lose accuracy under heavy cancellation.
        /// </summary>
        public Float256 AddSloppy(Float256 other)
        {
            if (!double.IsFinite(X0) || !double.IsFinite(other.X0))
                return new Float256(X0 + other.X0);

            var (s0, t0) = Float256Utils.TwoSum(X0, other.X0);
            var (s1, t1) = Float256Utils.TwoSum(X1, other.X1);
            var (s2, t2) = Float256Utils.TwoSum(X2, other.X2);
            var (s3, t3) = Float256Utils.TwoSum(X3, other.X3);

            (s1, t0) = Float256Utils.TwoSum(s1, t0);
            Float256Utils.ThreeSum(ref s2, ref t0, ref t1);
            Float256Utils.ThreeSum2(ref s3, ref t0, ref t2);
            t0 = t0 + t1 + t3;

            return Renormalize(s0, s1, s2, s3, t0);
        }

        #endregion

        #region Subtraction

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 operator -(Float256 value)
            => new(-value.X0, -value.X1, -value.X2, -value.X3);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 operator -(Float256 left, Float256 right) => left + -right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 operator -(Float256 left, Float128 right) => left + -(Float256)right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 operator -(Float128 left, Float256 right) => (Float256)left + -right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 operator -(Float256 left, double right) => left + -right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 operator -(double left, Float256 right) => -right + left;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 operator --(Float256 value) => value - 1.0;

        /// <summary>
        /// Exact difference of two doubles.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 Subtract(double left, double right) => Float256Utils.TwoSumD(left, -right);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float256 Subtract(Float256 other) => this - other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float256 Subtract(Float128 other) => this - other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float256 Subtract(double other) => this - other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float256 SubtractSloppy(Float256 other) => AddSloppy(-other);

        #endregion

        #region Multiplication

        /// <summary>
        /// Accurate quad-double multiplication (all terms down to O(eps^4) are accumulated).
        /// </summary>
        public static Float256 operator *(Float256 left, Float256 right)
        {
            var (p0, q0) = Float256Utils.TwoProd(left.X0, right.X0);
            if (!double.IsFinite(p0) || p0 == 0.0)
                return new Float256(p0);

            var (p1, q1) = Float256Utils.TwoProd(left.X0, right.X1);
            var (p2, q2) = Float256Utils.TwoProd(left.X1, right.X0);

            var (p3, q3) = Float256Utils.TwoProd(left.X0, right.X2);
            var (p4, q4) = Float256Utils.TwoProd(left.X1, right.X1);
            var (p5, q5) = Float256Utils.TwoProd(left.X2, right.X0);

            /* Start Accumulation */
            Float256Utils.ThreeSum(ref p1, ref p2, ref q0);

            /* Six-Three Sum  of p2, q1, q2, p3, p4, p5. */
            Float256Utils.ThreeSum(ref p2, ref q1, ref q2);
            Float256Utils.ThreeSum(ref p3, ref p4, ref p5);

            /* compute (s0, s1, s2) = (p2, q1, q2) + (p3, p4, p5). */
            var (s0, t0) = Float256Utils.TwoSum(p2, p3);
            var (s1, t1) = Float256Utils.TwoSum(q1, p4);
            var s2 = q2 + p5;
            (s1, t0) = Float256Utils.TwoSum(s1, t0);
            s2 += t0 + t1;

            /* O(eps^3) order terms */
            var (p6, q6) = Float256Utils.TwoProd(left.X0, right.X3);
            var (p7, q7) = Float256Utils.TwoProd(left.X1, right.X2);
            var (p8, q8) = Float256Utils.TwoProd(left.X2, right.X1);
            var (p9, q9) = Float256Utils.TwoProd(left.X3, right.X0);

            /* Nine-Two-Sum of q0, s1, q3, q4, q5, p6, p7, p8, p9. */
            (q0, q3) = Float256Utils.TwoSum(q0, q3);
            (q4, q5) = Float256Utils.TwoSum(q4, q5);
            (p6, p7) = Float256Utils.TwoSum(p6, p7);
            (p8, p9) = Float256Utils.TwoSum(p8, p9);

            /* Compute (t0, t1) = (q0, q3) + (q4, q5). */
            (t0, t1) = Float256Utils.TwoSum(q0, q4);
            t1 += q3 + q5;

            /* Compute (r0, r1) = (p6, p7) + (p8, p9). */
            var (r0, r1) = Float256Utils.TwoSum(p6, p8);
            r1 += p7 + p9;

            /* Compute (q3, q4) = (t0, t1) + (r0, r1). */
            (q3, q4) = Float256Utils.TwoSum(t0, r0);
            q4 += t1 + r1;

            /* Compute (t0, t1) = (q3, q4) + s1. */
            (t0, t1) = Float256Utils.TwoSum(q3, s1);
            t1 += q4;

            /* O(eps^4) terms -- Nine-One-Sum */
            t1 += left.X1 * right.X3 +
                  left.X2 * right.X2 +
                  left.X3 * right.X1 +
                  q6 + q7 + q8 + q9 +
                  s2;

            return Renormalize(p0, p1, s0, t0, t1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 operator *(Float256 left, Float128 right) => left * (Float256)right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 operator *(Float128 left, Float256 right) => right * (Float256)left;

        public static Float256 operator *(Float256 left, double right)
        {
            var (p0, q0) = Float256Utils.TwoProd(left.X0, right);
            if (!double.IsFinite(p0) || p0 == 0.0)
                return new Float256(p0);

            var (p1, q1) = Float256Utils.TwoProd(left.X1, right);
            var (p2, q2) = Float256Utils.TwoProd(left.X2, right);
            var p3 = left.X3 * right;

            var s0 = p0;
            var (s1, s2) = Float256Utils.TwoSum(q0, p1);

            Float256Utils.ThreeSum(ref s2, ref q1, ref p2);
            Float256Utils.ThreeSum2(ref q1, ref q2, ref p3);

            var s3 = q1;
            var s4 = q2 + p2;

            return Renormalize(s0, s1, s2, s3, s4);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 operator *(double left, Float256 right) => right * left;

        /// <summary>
        /// Exact product of two doubles.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 Multiply(double left, double right) => Float128.Multiply(left, right);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float256 Multiply(Float256 other) => this * other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float256 Multiply(Float128 other) => this * other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float256 Multiply(double other) => this * other;

        /// <summary>
        /// Faster multiplication that skips the exact O(eps^3) products (slightly less accurate).
        /// </summary>
        public Float256 MultiplySloppy(Float256 other)
        {
            var (p0, q0) = Float256Utils.TwoProd(X0, other.X0);
            if (!double.IsFinite(p0) || p0 == 0.0)
                return new Float256(p0);

            var (p1, q1) = Float256Utils.TwoProd(X0, other.X1);
            var (p2, q2) = Float256Utils.TwoProd(X1, other.X0);

            var (p3, q3) = Float256Utils.TwoProd(X0, other.X2);
            var (p4, q4) = Float256Utils.TwoProd(X1, other.X1);
            var (p5, q5) = Float256Utils.TwoProd(X2, other.X0);

            /* Start Accumulation */
            Float256Utils.ThreeSum(ref p1, ref p2, ref q0);

            /* Six-Three Sum  of p2, q1, q2, p3, p4, p5. */
            Float256Utils.ThreeSum(ref p2, ref q1, ref q2);
            Float256Utils.ThreeSum(ref p3, ref p4, ref p5);

            /* compute (s0, s1, s2) = (p2, q1, q2) + (p3, p4, p5). */
            var (s0, t0) = Float256Utils.TwoSum(p2, p3);
            var (s1, t1) = Float256Utils.TwoSum(q1, p4);
            var s2 = q2 + p5;
            (s1, t0) = Float256Utils.TwoSum(s1, t0);
            s2 += t0 + t1;

            /* O(eps^3) order terms */
            s1 += X0 * other.X3 + X1 * other.X2 + X2 * other.X1 + X3 * other.X0 + q0 + q3 + q4 + q5;

            return Renormalize(p0, p1, s0, s1, s2);
        }

        /// <summary>
        /// Multiplies by a power of two p (exact, component-wise).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal Float256 MulPwr2(double p) => new(X0 * p, X1 * p, X2 * p, X3 * p);

        #endregion

        #region Division

        /// <summary>
        /// Accurate long division producing five quotient terms.
        /// </summary>
        public static Float256 operator /(Float256 left, Float256 right)
        {
            var q0 = left.X0 / right.X0;
            if (!double.IsFinite(q0) || !double.IsFinite(right.X0) || q0 == 0.0)
                return new Float256(q0);

            var r = left - right * q0;

            var q1 = r.X0 / right.X0;
            r -= right * q1;

            var q2 = r.X0 / right.X0;
            r -= right * q2;

            var q3 = r.X0 / right.X0;
            r -= right * q3;

            var q4 = r.X0 / right.X0;

            return Renormalize(q0, q1, q2, q3, q4);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 operator /(Float256 left, Float128 right) => left / (Float256)right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 operator /(Float128 left, Float256 right) => (Float256)left / right;

        public static Float256 operator /(Float256 left, double right)
        {
            /* Strategy: compute approximate quotient using high order doubles,
               and then correct it using the remainder (analogous to long division). */

            var q0 = left.X0 / right;
            if (!double.IsFinite(q0) || !double.IsFinite(right) || q0 == 0.0)
                return new Float256(q0);

            /* Compute the remainder a - q0 * b exactly */
            var r = left - Float128.Multiply(q0, right);

            /* Corrections */
            var q1 = r.X0 / right;
            r -= Float128.Multiply(q1, right);

            var q2 = r.X0 / right;
            r -= Float128.Multiply(q2, right);

            var q3 = r.X0 / right;
            r -= Float128.Multiply(q3, right);

            var q4 = r.X0 / right;

            return Renormalize(q0, q1, q2, q3, q4);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 operator /(double left, Float256 right) => new Float256(left) / right;

        /// <summary>
        /// Quotient of two doubles to quad-double accuracy.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 Divide(double left, double right) => new Float256(left) / right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float256 Divide(Float256 other) => this / other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float256 Divide(Float128 other) => this / other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float256 Divide(double other) => this / other;

        /// <summary>
        /// Faster division producing four quotient terms with sloppy arithmetic.
        /// </summary>
        public Float256 DivideSloppy(Float256 other)
        {
            var q0 = X0 / other.X0;
            if (!double.IsFinite(q0) || !double.IsFinite(other.X0) || q0 == 0.0)
                return new Float256(q0);

            var r = SubtractSloppy(other.MultiplySloppy(q0));

            var q1 = r.X0 / other.X0;
            r = r.SubtractSloppy(other.MultiplySloppy(q1));

            var q2 = r.X0 / other.X0;
            r = r.SubtractSloppy(other.MultiplySloppy(q2));

            var q3 = r.X0 / other.X0;

            return Renormalize(q0, q1, q2, q3);
        }

        /// <summary>
        /// Remainder with the same semantics as the C# % operator on doubles (result has the
        /// sign of the dividend and magnitude less than |right|). Accuracy degrades when
        /// |left / right| is very large because the integer quotient times right is rounded.
        /// </summary>
        public static Float256 operator %(Float256 left, Float256 right)
        {
            if (!double.IsFinite(left.X0) || double.IsNaN(right.X0) || right.X0 == 0.0)
                return NaN;

            if (double.IsInfinity(right.X0) || left.X0 == 0.0)
                return left;

            var n = Truncate(left / right);
            var r = left - n * right;
            var b = Abs(right);

            if (left.X0 > 0)
            {
                if (r.X0 < 0) r += b;
                else if (r >= b) r -= b;
            }
            else
            {
                if (r.X0 > 0) r -= b;
                else if (-r >= b) r += b;
            }

            return r;
        }

        #endregion

        #region Classification

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNaN() => double.IsNaN(X0) | double.IsNaN(X1) | double.IsNaN(X2) | double.IsNaN(X3);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsInfinity() => double.IsInfinity(X0);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsFinite() => double.IsFinite(X0) & double.IsFinite(X1) & double.IsFinite(X2) & double.IsFinite(X3);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsPositiveInfinity() => double.IsPositiveInfinity(X0);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNegativeInfinity() => double.IsNegativeInfinity(X0);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsZero() => X0 == 0.0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsOne() => X0 == 1.0 && X1 == 0.0 && X2 == 0.0 && X3 == 0.0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsPositive() => X0 > 0.0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNegative() => X0 < 0.0;

        /// <summary>
        /// True if the value is a finite integer.
        /// </summary>
        public bool IsInteger() => IsFinite() && Floor(this) == this;

        #endregion

        #region Conversions

        // To Float256

        public static implicit operator Float256(Float128 value) => new(value.X0, value.X1);

        /// <summary>
        /// Exact conversion from decimal (rounded to the nearest Float256).
        /// </summary>
        public static explicit operator Float256(decimal value)
        {
            Span<double> c = stackalloc double[5];
            MultiDoubleExact.FromDecimal(value, c);
            return Renormalize(c[0], c[1], c[2], c[3], c[4]);
        }

        public static explicit operator Float256(BigInteger value)
        {
            Span<double> c = stackalloc double[5];
            MultiDoubleExact.FromBigInteger(value, c);
            return Renormalize(c[0], c[1], c[2], c[3], c[4]);
        }

        public static implicit operator Float256(double value) => new(value);

        public static implicit operator Float256(float value) => new(value);

        /// <summary>
        /// Exact conversion (all 64 bits are kept).
        /// </summary>
        public static implicit operator Float256(ulong value) => (Float128)value;

        /// <summary>
        /// Exact conversion (all 64 bits are kept).
        /// </summary>
        public static implicit operator Float256(long value) => (Float128)value;

        public static implicit operator Float256(uint value) => new(value);

        public static implicit operator Float256(int value) => new(value);

        public static implicit operator Float256(short value) => new(value);

        public static implicit operator Float256(ushort value) => new(value);

        public static implicit operator Float256(byte value) => new(value);

        public static implicit operator Float256(sbyte value) => new(value);

        public static implicit operator Float256(char value) => new(value);

        // From Float256

        /// <summary>
        /// Correctly rounded (to nearest, ties to even) double.
        /// </summary>
        public static explicit operator double(Float256 value)
            => Float256Utils.RoundToDouble(value.X0, value.X1, value.X2, value.X3);

        /// <summary>
        /// Nearest decimal (ties to even). Throws OverflowException when out of range.
        /// </summary>
        public static explicit operator decimal(Float256 value)
        {
            Span<double> c = stackalloc double[] { value.X0, value.X1, value.X2, value.X3 };
            return MultiDoubleExact.ToDecimal(c);
        }

        /// <summary>
        /// Integer part (truncation toward zero). Throws OverflowException for NaN / Infinity.
        /// </summary>
        public static explicit operator BigInteger(Float256 value)
        {
            Span<double> c = stackalloc double[] { value.X0, value.X1, value.X2, value.X3 };
            return MultiDoubleExact.ToBigInteger(c);
        }

        /// <summary>
        /// Correctly rounded (to nearest, ties to even) float, free of double-rounding errors.
        /// </summary>
        public static explicit operator float(Float256 value)
        {
            var d = (double)value;
            return Float256Utils.RoundToSingle(d, (value - d).X0);
        }

        // Integer conversions truncate toward zero and saturate (NaN gives 0). Every integer
        // that fits in 64 bits is exactly representable as a Float128, so we go through it.

        public static explicit operator ulong(Float256 value) => (ulong)(Float128)Truncate(value);

        public static explicit operator long(Float256 value) => (long)(Float128)Truncate(value);

        public static explicit operator uint(Float256 value) => (uint)(Float128)Truncate(value);

        public static explicit operator int(Float256 value) => (int)(Float128)Truncate(value);

        public static explicit operator short(Float256 value) => (short)(Float128)Truncate(value);

        public static explicit operator ushort(Float256 value) => (ushort)(Float128)Truncate(value);

        public static explicit operator byte(Float256 value) => (byte)(Float128)Truncate(value);

        public static explicit operator sbyte(Float256 value) => (sbyte)(Float128)Truncate(value);

        public static explicit operator char(Float256 value) => (char)(Float128)Truncate(value);

        TypeCode IConvertible.GetTypeCode() => TypeCode.Object;

        bool IConvertible.ToBoolean(IFormatProvider? provider) => !IsZero();

        byte IConvertible.ToByte(IFormatProvider? provider) => (byte)this;

        char IConvertible.ToChar(IFormatProvider? provider) => (char)this;

        DateTime IConvertible.ToDateTime(IFormatProvider? provider)
            => throw new InvalidCastException("Cannot cast Float256 to DateTime");

        decimal IConvertible.ToDecimal(IFormatProvider? provider) => (decimal)this;

        double IConvertible.ToDouble(IFormatProvider? provider) => (double)this;

        short IConvertible.ToInt16(IFormatProvider? provider) => (short)this;

        int IConvertible.ToInt32(IFormatProvider? provider) => (int)this;

        long IConvertible.ToInt64(IFormatProvider? provider) => (long)this;

        sbyte IConvertible.ToSByte(IFormatProvider? provider) => (sbyte)this;

        float IConvertible.ToSingle(IFormatProvider? provider) => (float)this;

        string IConvertible.ToString(IFormatProvider? provider) => ToString(provider);

        object IConvertible.ToType(Type conversionType, IFormatProvider? provider)
        {
            if (conversionType == typeof(Float256) || conversionType == typeof(object))
                return this;

            if (conversionType == typeof(Float128))
                return (Float128)this;

            if (conversionType == typeof(BigInteger))
                return (BigInteger)this;

            var typeCode = Type.GetTypeCode(conversionType);
            if (typeCode != TypeCode.Object)
                return Convert.ChangeType(this, typeCode, provider);

            throw new InvalidCastException($"Converting type \"{typeof(Float256)}\" to type \"{conversionType.Name}\" is not supported.");
        }

        ushort IConvertible.ToUInt16(IFormatProvider? provider) => (ushort)this;

        uint IConvertible.ToUInt32(IFormatProvider? provider) => (uint)this;

        ulong IConvertible.ToUInt64(IFormatProvider? provider) => (ulong)this;

        #endregion

        #region Relational Operators

        // IEEE semantics: any comparison involving NaN is false (except !=).

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(Float256 left, Float256 right)
            => left.X0 == right.X0 && left.X1 == right.X1 && left.X2 == right.X2 && left.X3 == right.X3;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(Float256 left, Float256 right) => !(left == right);

        /// <summary>
        /// Lexicographic comparison of the components; -1, 0, 1, or null when NaN is involved.
        /// </summary>
        private static int? CompareIeee(Float256 left, Float256 right)
        {
            if (left.IsNaN() || right.IsNaN())
                return null;

            if (left.X0 != right.X0) return left.X0 < right.X0 ? -1 : 1;
            if (left.X1 != right.X1) return left.X1 < right.X1 ? -1 : 1;
            if (left.X2 != right.X2) return left.X2 < right.X2 ? -1 : 1;
            if (left.X3 != right.X3) return left.X3 < right.X3 ? -1 : 1;
            return 0;
        }

        public static bool operator <(Float256 left, Float256 right) => CompareIeee(left, right) is < 0;

        public static bool operator >(Float256 left, Float256 right) => CompareIeee(left, right) is > 0;

        public static bool operator <=(Float256 left, Float256 right) => CompareIeee(left, right) is <= 0;

        public static bool operator >=(Float256 left, Float256 right) => CompareIeee(left, right) is >= 0;

        /// <summary>
        /// Total ordering (NaN sorts first, like double.CompareTo).
        /// </summary>
        public int CompareTo(Float256 other)
        {
            var cmp = X0.CompareTo(other.X0);
            if (cmp != 0) return cmp;

            cmp = X1.CompareTo(other.X1);
            if (cmp != 0) return cmp;

            cmp = X2.CompareTo(other.X2);
            if (cmp != 0) return cmp;

            return X3.CompareTo(other.X3);
        }

        public int CompareTo(object? obj)
        {
            if (obj is null)
                return 1;

            return obj is Float256 other
                ? CompareTo(other)
                : throw new ArgumentException($"Object must be of type {nameof(Float256)}");
        }

        /// <summary>
        /// Component-wise equality where NaN equals NaN (like double.Equals), suitable for hashing.
        /// </summary>
        public bool Equals(Float256 other)
            => X0.Equals(other.X0) &&
               X1.Equals(other.X1) &&
               X2.Equals(other.X2) &&
               X3.Equals(other.X3);

        public override bool Equals(object? obj) => obj is Float256 other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(X0, X1, X2, X3);

        #endregion

        #region Parsing and printing

        /// <summary>
        /// Parses a decimal string exactly (culture invariant).
        /// </summary>
        public static Float256 Parse(string s) => Parse(s, CultureInfo.InvariantCulture);

        public static Float256 Parse(string s, IFormatProvider? provider)
        {
            ArgumentNullException.ThrowIfNull(s);

            if (TryParse(s.AsSpan(), provider, out var value))
                return value;

            throw new FormatException($"The input string '{s}' was not in a correct format.");
        }

        public static bool TryParse([NotNullWhen(true)] string? s, out Float256 value)
            => TryParse(s, CultureInfo.InvariantCulture, out value);

        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Float256 result)
        {
            if (s is null)
            {
                result = Zero;
                return false;
            }

            return TryParse(s.AsSpan(), provider, out result);
        }

        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Float256 result)
        {
            Span<double> c = stackalloc double[5];

            if (!MultiDoubleExact.TryParse(s, provider, c))
            {
                result = Zero;
                return false;
            }

            result = Renormalize(c[0], c[1], c[2], c[3], c[4]);
            return true;
        }

        /// <summary>
        /// Formats with 63 significant digits ("G"), culture invariant.
        /// </summary>
        public override string ToString() => ToString("G", CultureInfo.InvariantCulture);

        public string ToString(IFormatProvider? provider) => ToString("G", provider);

        public string ToString(string? format) => ToString(format, CultureInfo.InvariantCulture);

        /// <summary>
        /// Exact decimal formatting. Formats: G[n] (default 63 digits), R (66 digits),
        /// E[n] (scientific), F[n] (fixed point).
        /// </summary>
        public string ToString(string? format, IFormatProvider? formatProvider)
        {
            Span<double> c = stackalloc double[] { X0, X1, X2, X3 };
            return MultiDoubleExact.Format(c, format, formatProvider, DefaultDigits, RoundTripDigits);
        }

        /// <summary>
        /// The exact decimal expansion of the stored binary value (may be hundreds of digits).
        /// </summary>
        public string ToExactString()
        {
            Span<double> c = stackalloc double[] { X0, X1, X2, X3 };
            return MultiDoubleExact.FormatExact(c);
        }

        #endregion

        public void Deconstruct(out double x0, out double x1, out double x2, out double x3)
        {
            x0 = X0;
            x1 = X1;
            x2 = X2;
            x3 = X3;
        }

        #region Normalization

        /// <summary>
        /// Renormalizes a five-term expansion with limited overlap into four components
        /// (variant of Priest's renormalization, as in the qd library).
        /// </summary>
        internal static Float256 Renormalize(double c0, double c1, double c2, double c3, double c4)
        {
            if (!double.IsFinite(c0))
                return new Float256(c0);

            (var s0, c4) = Float256Utils.QuickTwoSum(c3, c4);
            (s0, c3) = Float256Utils.QuickTwoSum(c2, s0);
            (s0, c2) = Float256Utils.QuickTwoSum(c1, s0);
            (c0, c1) = Float256Utils.QuickTwoSum(c0, s0);

            if (!double.IsFinite(c0))
                return new Float256(c0);

            s0 = c0;
            var s1 = c1;
            double s2 = 0.0, s3 = 0.0;

            if (s1 != 0.0)
            {
                (s1, s2) = Float256Utils.QuickTwoSum(s1, c2);
                if (s2 != 0.0)
                {
                    (s2, s3) = Float256Utils.QuickTwoSum(s2, c3);
                    if (s3 != 0.0)
                        s3 += c4;
                    else
                        (s2, s3) = Float256Utils.QuickTwoSum(s2, c4);
                }
                else
                {
                    (s1, s2) = Float256Utils.QuickTwoSum(s1, c3);
                    if (s2 != 0.0)
                        (s2, s3) = Float256Utils.QuickTwoSum(s2, c4);
                    else
                        (s1, s2) = Float256Utils.QuickTwoSum(s1, c4);
                }
            }
            else
            {
                (s0, s1) = Float256Utils.QuickTwoSum(s0, c2);
                if (s1 != 0.0)
                {
                    (s1, s2) = Float256Utils.QuickTwoSum(s1, c3);
                    if (s2 != 0.0)
                        (s2, s3) = Float256Utils.QuickTwoSum(s2, c4);
                    else
                        (s1, s2) = Float256Utils.QuickTwoSum(s1, c4);
                }
                else
                {
                    (s0, s1) = Float256Utils.QuickTwoSum(s0, c3);
                    if (s1 != 0.0)
                        (s1, s2) = Float256Utils.QuickTwoSum(s1, c4);
                    else
                        (s0, s1) = Float256Utils.QuickTwoSum(s0, c4);
                }
            }

            return new Float256(s0, s1, s2, s3);
        }

        /// <summary>
        /// Renormalizes a four-term expansion with limited overlap.
        /// </summary>
        internal static Float256 Renormalize(double c0, double c1, double c2, double c3)
        {
            if (!double.IsFinite(c0))
                return new Float256(c0);

            (var s0, c3) = Float256Utils.QuickTwoSum(c2, c3);
            (s0, c2) = Float256Utils.QuickTwoSum(c1, s0);
            (c0, c1) = Float256Utils.QuickTwoSum(c0, s0);

            if (!double.IsFinite(c0))
                return new Float256(c0);

            s0 = c0;
            var s1 = c1;
            double s2 = 0.0, s3 = 0.0;

            if (s1 != 0.0)
            {
                (s1, s2) = Float256Utils.QuickTwoSum(s1, c2);
                if (s2 != 0.0)
                    (s2, s3) = Float256Utils.QuickTwoSum(s2, c3);
                else
                    (s1, s2) = Float256Utils.QuickTwoSum(s1, c3);
            }
            else
            {
                (s0, s1) = Float256Utils.QuickTwoSum(s0, c2);
                if (s1 != 0.0)
                    (s1, s2) = Float256Utils.QuickTwoSum(s1, c3);
                else
                    (s0, s1) = Float256Utils.QuickTwoSum(s0, c3);
            }

            return new Float256(s0, s1, s2, s3);
        }

        /// <summary>
        /// Adds c to the double-length accumulator (a, b) and returns the significant part
        /// that can be emitted, or 0 if nothing can be emitted yet (Double-Accumulate).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static double QuickThreeAccum(ref double a, ref double b, double c)
        {
            (var s, b) = Float256Utils.TwoSum(b, c);
            (s, a) = Float256Utils.TwoSum(a, s);

            var za = a != 0.0;
            var zb = b != 0.0;

            if (za && zb)
                return s;

            if (!zb)
            {
                b = a;
                a = s;
            }
            else
            {
                a = s;
            }

            return 0.0;
        }

        #endregion

        internal double this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                return index switch
                {
                    0 => X0,
                    1 => X1,
                    2 => X2,
                    3 => X3,
                    _ => throw new IndexOutOfRangeException()
                };
            }
        }
    }
}
