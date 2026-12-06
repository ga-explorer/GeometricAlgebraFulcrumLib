using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;
// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256
{
    /// <summary>
    /// Error-free transformations (EFTs) on IEEE-754 binary64 numbers. These are the
    /// building blocks of double-double (<see cref="Float128"/>) and quad-double
    /// (<see cref="Float256"/>) arithmetic, following Hida, Li &amp; Bailey,
    /// "Library for Double-Double and Quad-Double Arithmetic" (2007).
    /// </summary>
    /// <remarks>
    /// All routines assume round-to-nearest-even binary64 arithmetic without extended
    /// precision intermediates (always true for RyuJIT on x64 / ARM64, which never contracts
    /// a*b+c into an FMA on its own). Results are exact as long as no overflow or underflow
    /// occurs in the intermediate operations.
    /// </remarks>
    public static class Float256Utils
    {
        /// <summary>
        /// True when the hardware has a fused multiply-add instruction, in which case
        /// <see cref="TwoProd"/> uses a single FMA instead of Dekker's splitting.
        /// </summary>
        public static readonly bool HasHardwareFma = Fma.IsSupported || AdvSimd.IsSupported;

        private const double Splitter = 134217729.0;                  // 2^27 + 1
        private const double SplitThreshold = 6.69692879491417e+299;  // 2^996
        private const double SplitDownScale = 3.7252902984619140625e-09; // 2^-28
        private const double SplitUpScale = 268435456.0;              // 2^28

        #region Additions

        /// <summary>
        /// Computes s = fl(a + b) and e = (a + b) - s exactly, assuming |a| >= |b| (or a == 0).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static (double sum, double error) QuickTwoSum(double a, double b)
        {
            var sum = a + b;
            return (sum, b - (sum - a));
        }

        /// <summary>
        /// Computes the sum of two doubles as a <see cref="Float128"/>, assuming |a| >= |b|.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 QuickTwoSumD(double a, double b)
        {
            return Float128.FromQuickTwoSum(a, b);
        }

        /// <summary>
        /// Computes s = fl(a + b) and e = (a + b) - s exactly, without any assumption on the operands.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static (double sum, double error) TwoSum(double a, double b)
        {
            var sum = a + b;
            var bb = sum - a;
            return (sum, (a - (sum - bb)) + (b - bb));
        }

        /// <summary>
        /// Computes the exact sum of two doubles as a <see cref="Float128"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 TwoSumD(double a, double b)
        {
            var sum = a + b;
            if (!double.IsFinite(sum))
                return new Float128(sum);

            var bb = sum - a;
            return new Float128(sum, (a - (sum - bb)) + (b - bb));
        }

        #endregion

        #region Subtractions

        /// <summary>
        /// Computes d = fl(a - b) and e = (a - b) - d exactly, assuming |a| >= |b|.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static (double diff, double error) QuickTwoDiff(double a, double b)
        {
            var diff = a - b;
            return (diff, (a - diff) - b);
        }

        /// <summary>
        /// Computes d = fl(a - b) and e = (a - b) - d exactly.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static (double diff, double error) TwoDiff(double a, double b)
        {
            var diff = a - b;
            var bb = diff - a;
            return (diff, (a - (diff - bb)) - (b + bb));
        }

        #endregion

        #region Multiplications

        /// <summary>
        /// Splits a into two non-overlapping halves of at most 26 significant bits each,
        /// so that a == high + low exactly. Safe for |a| up to double.MaxValue.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static (double high, double low) Split(double a)
        {
            if (a > SplitThreshold || a < -SplitThreshold)
            {
                a *= SplitDownScale;
                var t1 = Splitter * a;
                var hi1 = t1 - (t1 - a);
                var lo1 = a - hi1;
                return (hi1 * SplitUpScale, lo1 * SplitUpScale);
            }

            var t = Splitter * a;
            var hi = t - (t - a);
            return (hi, a - hi);
        }

        /// <summary>
        /// Computes p = fl(a * b) and e = a * b - p exactly (barring underflow of e).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static (double product, double error) TwoProd(double a, double b)
        {
            var product = a * b;

            if (HasHardwareFma)
                return (product, Math.FusedMultiplyAdd(a, b, -product));

            var (ahi, alo) = Split(a);
            var (bhi, blo) = Split(b);
            return (product, ((ahi * bhi - product) + ahi * blo + alo * bhi) + alo * blo);
        }

        /// <summary>
        /// Computes p = fl(a * a) and e = a * a - p exactly (barring underflow of e).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static (double sqr, double error) Square(double a)
        {
            var q = a * a;

            if (HasHardwareFma)
                return (q, Math.FusedMultiplyAdd(a, a, -q));

            var (hi, lo) = Split(a);
            return (q, ((hi * hi - q) + 2.0 * hi * lo) + lo * lo);
        }

        #endregion

        #region Three-term sums

        /// <summary>
        /// Renormalizes the three-term sum (a, b, c) in place: on exit a + b + c is unchanged
        /// and a holds the leading part.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void ThreeSum(ref double a, ref double b, ref double c)
        {
            var (t1, t2) = TwoSum(a, b);
            var (s, t3) = TwoSum(c, t1);
            a = s;
            (b, c) = TwoSum(t2, t3);
        }

        /// <summary>
        /// Like <see cref="ThreeSum"/> but only produces two output components (a, b).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void ThreeSum2(ref double a, ref double b, ref double c)
        {
            var (t1, t2) = TwoSum(a, b);
            var (s, t3) = TwoSum(c, t1);
            a = s;
            b = t2 + t3;
        }

        #endregion

        #region Rounding helpers

        /// <summary>
        /// Rounds the exact value x0 + x1 + x2 + x3 of a normalized multi-double expansion
        /// to the nearest double (ties to even), including the tie cases that a plain
        /// "return x0" gets wrong.
        /// </summary>
        public static double RoundToDouble(double x0, double x1, double x2 = 0, double x3 = 0)
        {
            var (c, e) = TwoSum(x0, x1);
            if (!double.IsFinite(c) || e == 0.0)
                return double.IsFinite(c) ? c : x0 + x1;

            var next = e > 0 ? Math.BitIncrement(c) : Math.BitDecrement(c);

            double half;
            if (double.IsInfinity(next))
            {
                // Gap beyond double.MaxValue is the same as the gap below it.
                var prev = e > 0 ? Math.BitDecrement(c) : Math.BitIncrement(c);
                half = Math.Abs(c - prev) * 0.5;
            }
            else
            {
                half = Math.Abs(next - c) * 0.5;
            }

            var ae = Math.Abs(e);
            if (ae < half) return c;
            if (ae > half) return next;

            // Exact tie between c and next on the first two components: decided by the tail.
            var tail = x2 != 0.0 ? x2 : x3;
            if (tail == 0.0)
            {
                // True tie: round half to even.
                var cBits = BitConverter.DoubleToInt64Bits(c);
                return (cBits & 1) == 0 ? c : next;
            }

            return (tail > 0) == (e > 0) ? next : c;
        }

        /// <summary>
        /// Rounds the exact value hi + tail to the nearest float (ties to even), where hi is a
        /// double and tail is a value much smaller than ulp(hi) whose sign breaks exact ties.
        /// Avoids the double rounding error of (float)(double)value.
        /// </summary>
        public static float RoundToSingle(double hi, double tail)
        {
            var f = (float)hi;
            if (!float.IsFinite(f) || tail == 0.0)
                return f;

            double back = f;
            var diff = hi - back; // exact (Sterbenz)
            if (diff == 0.0)
                return f; // tail far smaller than half a float ulp

            var other = diff > 0 ? MathF.BitIncrement(f) : MathF.BitDecrement(f);
            var halfGap = Math.Abs((double)other - back) * 0.5;

            if (Math.Abs(diff) != halfGap)
                return f; // not a tie in double precision, (float)hi already correct

            // hi is exactly half-way between f and other: the tail decides.
            return (tail > 0) == (diff > 0) ? other : f;
        }

        #endregion
    }
}
