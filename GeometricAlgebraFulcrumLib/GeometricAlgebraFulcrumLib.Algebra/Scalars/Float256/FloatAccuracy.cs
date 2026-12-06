
// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256
{
    /// <summary>
    /// Measures the accuracy of binary64 (double) and binary32 (float) results against
    /// high-precision references computed with <see cref="Float256"/> or <see cref="Float128"/>
    /// (a Float128 reference converts implicitly to Float256 without loss).
    /// </summary>
    /// <remarks>
    /// Conventions:
    /// <list type="bullet">
    /// <item>ulp(x) is the spacing of doubles in the binade containing |x| (Goldberg / Harrison
    /// definition), 2^-1074 in the subnormal range.</item>
    /// <item>Special values: NaN matches NaN and an infinity matches the same infinity (error 0);
    /// any other mismatch involving NaN or an infinity gives +Infinity. A finite reference beyond
    /// the double range is compared against its correctly rounded value (+-Infinity).</item>
    /// </list>
    /// </remarks>
    public static class FloatAccuracy
    {
        private const int DoubleMantissaBits = 53;
        private const int DoubleMinExponent = -1022;
        private const int SingleMantissaBits = 24;
        private const int SingleMinExponent = -126;

        #region ulp

        /// <summary>
        /// Exponent e such that ulp(x) = 2^e for a format with the given precision.
        /// </summary>
        private static int UlpExponent(Float256 exact, int mantissaBits, int minExponent)
        {
            if (exact.IsZero())
                return minExponent - (mantissaBits - 1);

            var e = Float256.ILogB(exact);
            if (e < minExponent)
                e = minExponent;

            return e - (mantissaBits - 1);
        }

        /// <summary>
        /// ulp of the double format at the magnitude of the exact value.
        /// </summary>
        public static double Ulp(Float256 exact)
        {
            if (exact.IsNaN()) return double.NaN;
            if (exact.IsInfinity()) return double.PositiveInfinity;

            return Math.ScaleB(1.0, UlpExponent(exact, DoubleMantissaBits, DoubleMinExponent));
        }

        /// <summary>
        /// ulp of the float format at the magnitude of the exact value.
        /// </summary>
        public static double UlpSingle(Float256 exact)
        {
            if (exact.IsNaN()) return double.NaN;
            if (exact.IsInfinity()) return double.PositiveInfinity;

            return Math.ScaleB(1.0, UlpExponent(exact, SingleMantissaBits, SingleMinExponent));
        }

        #endregion

        #region Special values

        private static bool TryGetSpecialError(double approx, Float256 exact, double rounded, out double error)
        {
            var approxNaN = double.IsNaN(approx);
            var exactNaN = exact.IsNaN();

            if (approxNaN || exactNaN)
            {
                error = approxNaN && exactNaN ? 0.0 : double.PositiveInfinity;
                return true;
            }

            if (double.IsInfinity(approx) || double.IsInfinity(rounded) || exact.IsInfinity())
            {
                error = approx == rounded ? 0.0 : double.PositiveInfinity;
                return true;
            }

            error = 0.0;
            return false;
        }

        #endregion

        #region Errors of doubles

        /// <summary>
        /// Signed error approx - exact, computed in Float256 (exact for every double approx
        /// whose magnitude is not far from the reference).
        /// </summary>
        public static Float256 Error(double approx, Float256 exact) => (Float256)approx - exact;

        /// <summary>
        /// |approx - exact|.
        /// </summary>
        public static double AbsoluteError(double approx, Float256 exact)
        {
            if (TryGetSpecialError(approx, exact, (double)exact, out var error))
                return error;

            return Math.Abs((double)((Float256)approx - exact));
        }

        /// <summary>
        /// |approx - exact| / |exact| (0 when both are zero, +Infinity when only exact is zero).
        /// </summary>
        public static double RelativeError(double approx, Float256 exact)
        {
            if (TryGetSpecialError(approx, exact, (double)exact, out var error))
                return error;

            if (exact.IsZero())
                return approx == 0.0 ? 0.0 : double.PositiveInfinity;

            return Math.Abs((double)(((Float256)approx - exact) / exact));
        }

        /// <summary>
        /// |approx - exact| / ulp(exact) in units of the last place of the double format.
        /// A correctly rounded result has an error of at most 0.5.
        /// </summary>
        public static double UlpError(double approx, Float256 exact)
        {
            if (TryGetSpecialError(approx, exact, (double)exact, out var error))
                return error;

            var diff = (Float256)approx - exact;
            var e = UlpExponent(exact, DoubleMantissaBits, DoubleMinExponent);

            return Math.Abs((double)Float256.ScaleB(diff, -e));
        }

        /// <summary>
        /// Signed error in ulps (positive when approx is above the exact value).
        /// </summary>
        public static double SignedUlpError(double approx, Float256 exact)
        {
            if (TryGetSpecialError(approx, exact, (double)exact, out var error))
                return error;

            var diff = (Float256)approx - exact;
            var e = UlpExponent(exact, DoubleMantissaBits, DoubleMinExponent);

            return (double)Float256.ScaleB(diff, -e);
        }

        /// <summary>
        /// Number of correct significant bits, -log2(relative error); +Infinity when exact.
        /// </summary>
        public static double CorrectBits(double approx, Float256 exact)
        {
            var rel = RelativeError(approx, exact);
            if (rel == 0.0)
                return double.PositiveInfinity;

            return double.IsInfinity(rel) || double.IsNaN(rel) ? 0.0 : Math.Max(0.0, -Math.Log2(rel));
        }

        /// <summary>
        /// True if approx is the double nearest to exact (ties to even), including the sign of zero.
        /// </summary>
        public static bool IsCorrectlyRounded(double approx, Float256 exact)
        {
            if (exact.IsNaN())
                return double.IsNaN(approx);

            var nearest = (double)exact;
            return approx == nearest && double.IsNegative(approx) == double.IsNegative(nearest);
        }

        /// <summary>
        /// True if approx is one of the two doubles bracketing exact (error below 1 ulp).
        /// </summary>
        public static bool IsFaithfullyRounded(double approx, Float256 exact)
        {
            if (exact.IsNaN())
                return double.IsNaN(approx);

            var nearest = (double)exact;
            if (approx == nearest)
                return true;

            if (!double.IsFinite(nearest) || !double.IsFinite(approx))
                return false;

            var diff = exact - nearest;
            if (diff.IsZero())
                return false;

            var other = diff.IsPositive() ? Math.BitIncrement(nearest) : Math.BitDecrement(nearest);
            return approx == other;
        }

        #endregion

        #region Errors of floats

        /// <summary>
        /// |approx - exact| / |exact| for a float result.
        /// </summary>
        public static double RelativeError(float approx, Float256 exact)
        {
            if (TryGetSpecialError(approx, exact, (float)exact, out var error))
                return error;

            if (exact.IsZero())
                return approx == 0.0f ? 0.0 : double.PositiveInfinity;

            return Math.Abs((double)(((Float256)(double)approx - exact) / exact));
        }

        /// <summary>
        /// |approx - exact| / ulp(exact) in units of the last place of the float format.
        /// </summary>
        public static double UlpError(float approx, Float256 exact)
        {
            if (TryGetSpecialError(approx, exact, (float)exact, out var error))
                return error;

            var diff = (Float256)(double)approx - exact;
            var e = UlpExponent(exact, SingleMantissaBits, SingleMinExponent);

            return Math.Abs((double)Float256.ScaleB(diff, -e));
        }

        /// <summary>
        /// True if approx is the float nearest to exact (ties to even).
        /// </summary>
        public static bool IsCorrectlyRounded(float approx, Float256 exact)
        {
            if (exact.IsNaN())
                return float.IsNaN(approx);

            var nearest = (float)exact;
            return approx == nearest && float.IsNegative(approx) == float.IsNegative(nearest);
        }

        #endregion

        #region Vectors

        /// <summary>
        /// Largest ulp error over corresponding entries.
        /// </summary>
        public static double MaxUlpError(ReadOnlySpan<double> approx, ReadOnlySpan<Float256> exact)
        {
            if (approx.Length != exact.Length)
                throw new ArgumentException("Spans must have the same length.");

            var max = 0.0;
            for (var i = 0; i < approx.Length; i++)
                max = Math.Max(max, UlpError(approx[i], exact[i]));

            return max;
        }

        /// <summary>
        /// Normwise relative error ||approx - exact||_2 / ||exact||_2 of a vector result.
        /// </summary>
        public static double NormwiseRelativeError(ReadOnlySpan<double> approx, ReadOnlySpan<Float256> exact)
        {
            if (approx.Length != exact.Length)
                throw new ArgumentException("Spans must have the same length.");

            var errorNorm2 = Float256.Zero;
            var exactNorm2 = Float256.Zero;

            for (var i = 0; i < approx.Length; i++)
            {
                var d = (Float256)approx[i] - exact[i];
                errorNorm2 += Float256.Sqr(d);
                exactNorm2 += Float256.Sqr(exact[i]);
            }

            if (exactNorm2.IsZero())
                return errorNorm2.IsZero() ? 0.0 : double.PositiveInfinity;

            return (double)Float256.Sqrt(errorNorm2 / exactNorm2);
        }

        #endregion
    }
}
