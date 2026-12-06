using System.Globalization;
using System.Numerics;
using System.Text;

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256
{
    /// <summary>
    /// Measures the accuracy of binary64 <see cref="Complex"/> results against high-precision
    /// references computed with <see cref="Float256Complex"/> or <see cref="Float128Complex"/>
    /// (a Float128Complex reference converts implicitly to Float256Complex without loss).
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Norm-wise metrics measure |approx - exact| relative to |exact|; this is the usual
    /// accuracy criterion for complex arithmetic and functions.</item>
    /// <item>Component-wise metrics measure each part in its own ulps; they are stricter and can
    /// be large for a tiny component produced by cancellation even when the result is norm-wise
    /// accurate.</item>
    /// <item>Special values: when a part of either value is NaN or infinite, the norm-wise
    /// metrics fall back to the component-wise ulp error (0 when the special values match,
    /// +Infinity otherwise).</item>
    /// </list>
    /// </remarks>
    public static class ComplexAccuracy
    {
        private static bool IsFinite(Complex z) => double.IsFinite(z.Real) && double.IsFinite(z.Imaginary);

        private static bool TryGetSpecialError(Complex approx, Float256Complex exact, out double error)
        {
            if (exact.IsFinite() && IsFinite(approx) && double.IsFinite((double)exact.Re) && double.IsFinite((double)exact.Im))
            {
                error = 0.0;
                return false;
            }

            var componentwise = ComponentwiseUlpError(approx, exact);
            error = double.IsFinite(componentwise) ? componentwise : double.PositiveInfinity;
            return true;
        }

        #region Component-wise

        public static double RealUlpError(Complex approx, Float256Complex exact)
            => FloatAccuracy.UlpError(approx.Real, exact.Re);

        public static double ImaginaryUlpError(Complex approx, Float256Complex exact)
            => FloatAccuracy.UlpError(approx.Imaginary, exact.Im);

        /// <summary>max(ulp error of the real part, ulp error of the imaginary part).</summary>
        public static double ComponentwiseUlpError(Complex approx, Float256Complex exact)
            => Math.Max(RealUlpError(approx, exact), ImaginaryUlpError(approx, exact));

        /// <summary>max of the relative errors of the two parts.</summary>
        public static double ComponentwiseRelativeError(Complex approx, Float256Complex exact)
            => Math.Max(
                FloatAccuracy.RelativeError(approx.Real, exact.Re),
                FloatAccuracy.RelativeError(approx.Imaginary, exact.Im)
            );

        /// <summary>True if both parts are the correctly rounded doubles of the exact parts.</summary>
        public static bool IsCorrectlyRounded(Complex approx, Float256Complex exact)
            => FloatAccuracy.IsCorrectlyRounded(approx.Real, exact.Re) &&
               FloatAccuracy.IsCorrectlyRounded(approx.Imaginary, exact.Im);

        /// <summary>True if both parts are faithfully rounded (error below 1 ulp each).</summary>
        public static bool IsFaithfullyRounded(Complex approx, Float256Complex exact)
            => FloatAccuracy.IsFaithfullyRounded(approx.Real, exact.Re) &&
               FloatAccuracy.IsFaithfullyRounded(approx.Imaginary, exact.Im);

        #endregion

        #region Norm-wise

        /// <summary>|approx - exact|.</summary>
        public static double NormwiseAbsoluteError(Complex approx, Float256Complex exact)
        {
            if (TryGetSpecialError(approx, exact, out var error))
                return error == 0.0 ? 0.0 : double.PositiveInfinity;

            return (double)((Float256Complex)approx - exact).Abs();
        }

        /// <summary>|approx - exact| / |exact| (0 when both are zero, +Infinity when only exact is zero).</summary>
        public static double NormwiseRelativeError(Complex approx, Float256Complex exact)
        {
            if (TryGetSpecialError(approx, exact, out var error))
                return error == 0.0 ? 0.0 : double.PositiveInfinity;

            var exactAbs = exact.Abs();
            var diffAbs = ((Float256Complex)approx - exact).Abs();

            if (exactAbs.IsZero())
                return diffAbs.IsZero() ? 0.0 : double.PositiveInfinity;

            return (double)(diffAbs / exactAbs);
        }

        /// <summary>
        /// |approx - exact| / ulp(|exact|): the norm-wise error in units of the last place of
        /// the largest component's binade (a well-implemented double complex function typically
        /// stays below a few units).
        /// </summary>
        public static double NormwiseUlpError(Complex approx, Float256Complex exact)
        {
            if (TryGetSpecialError(approx, exact, out var error))
                return error;

            var exactAbs = exact.Abs();
            var diffAbs = ((Float256Complex)approx - exact).Abs();
            var ulp = FloatAccuracy.Ulp(exactAbs);

            return (double)(diffAbs / ulp);
        }

        /// <summary>Number of correct bits, -log2(norm-wise relative error); +Infinity when exact.</summary>
        public static double CorrectBits(Complex approx, Float256Complex exact)
        {
            var rel = NormwiseRelativeError(approx, exact);
            if (rel == 0.0)
                return double.PositiveInfinity;

            return double.IsInfinity(rel) || double.IsNaN(rel) ? 0.0 : Math.Max(0.0, -Math.Log2(rel));
        }

        #endregion

        #region Vectors

        /// <summary>
        /// Norm-wise relative error ||approx - exact||_2 / ||exact||_2 of a complex vector result.
        /// </summary>
        public static double NormwiseRelativeError(ReadOnlySpan<Complex> approx, ReadOnlySpan<Float256Complex> exact)
        {
            if (approx.Length != exact.Length)
                throw new ArgumentException("Spans must have the same length.");

            var errorNorm2 = Float256.Zero;
            var exactNorm2 = Float256.Zero;

            for (var i = 0; i < approx.Length; i++)
            {
                errorNorm2 += ((Float256Complex)approx[i] - exact[i]).AbsSquared();
                exactNorm2 += exact[i].AbsSquared();
            }

            if (exactNorm2.IsZero())
                return errorNorm2.IsZero() ? 0.0 : double.PositiveInfinity;

            return (double)Float256.Sqrt(errorNorm2 / exactNorm2);
        }

        /// <summary>Largest component-wise ulp error over corresponding entries.</summary>
        public static double MaxComponentwiseUlpError(ReadOnlySpan<Complex> approx, ReadOnlySpan<Float256Complex> exact)
        {
            if (approx.Length != exact.Length)
                throw new ArgumentException("Spans must have the same length.");

            var max = 0.0;
            for (var i = 0; i < approx.Length; i++)
                max = Math.Max(max, ComponentwiseUlpError(approx[i], exact[i]));

            return max;
        }

        #endregion
    }

    /// <summary>
    /// Accumulates error statistics of many <see cref="Complex"/> results compared with
    /// high-precision references. Not thread safe; use one instance per thread and
    /// <see cref="Merge"/> them.
    /// </summary>
    public sealed class ComplexErrorStatistics
    {
        private double _sumNormwiseUlp;
        private double _sumNormwiseUlpSquared;
        private double _sumNormwiseRelative;

        public string Name { get; }

        public long Count { get; private set; }

        /// <summary>Samples with a finite norm-wise error (used for means).</summary>
        public long FiniteCount { get; private set; }

        /// <summary>Samples whose two parts are both correctly rounded.</summary>
        public long CorrectlyRoundedCount { get; private set; }

        /// <summary>Samples whose two parts are both faithfully rounded.</summary>
        public long FaithfullyRoundedCount { get; private set; }

        /// <summary>Samples whose NaN / Infinity status does not match the reference.</summary>
        public long SpecialMismatchCount { get; private set; }

        public double MaxNormwiseUlpError { get; private set; }

        public double MaxComponentwiseUlpError { get; private set; }

        public double MaxNormwiseRelativeError { get; private set; }

        public double MeanNormwiseUlpError => FiniteCount == 0 ? 0.0 : _sumNormwiseUlp / FiniteCount;

        public double RmsNormwiseUlpError => FiniteCount == 0 ? 0.0 : Math.Sqrt(_sumNormwiseUlpSquared / FiniteCount);

        public double MeanNormwiseRelativeError => FiniteCount == 0 ? 0.0 : _sumNormwiseRelative / FiniteCount;

        /// <summary>Minimum number of correct bits (norm-wise) over all samples.</summary>
        public double MinCorrectBits => MaxNormwiseRelativeError == 0.0
            ? double.PositiveInfinity
            : double.IsInfinity(MaxNormwiseRelativeError) ? 0.0 : Math.Max(0.0, -Math.Log2(MaxNormwiseRelativeError));

        public double CorrectlyRoundedFraction => Count == 0 ? 1.0 : (double)CorrectlyRoundedCount / Count;

        /// <summary>Input of the sample with the largest norm-wise ulp error (null if not supplied).</summary>
        public Complex? WorstInput { get; private set; }

        public Complex WorstApproximation { get; private set; } = new(double.NaN, double.NaN);

        public Float256Complex WorstExact { get; private set; } = Float256Complex.NaN;

        public ComplexErrorStatistics(string name = "")
        {
            Name = name;
        }

        /// <summary>
        /// Adds one sample. The optional input is only recorded to report the worst case.
        /// </summary>
        public void Add(Complex approx, Float256Complex exact, Complex? input = null)
        {
            Count++;

            var normUlp = ComplexAccuracy.NormwiseUlpError(approx, exact);
            var normRel = ComplexAccuracy.NormwiseRelativeError(approx, exact);
            var compUlp = ComplexAccuracy.ComponentwiseUlpError(approx, exact);

            if (ComplexAccuracy.IsCorrectlyRounded(approx, exact))
                CorrectlyRoundedCount++;

            if (ComplexAccuracy.IsFaithfullyRounded(approx, exact))
                FaithfullyRoundedCount++;

            var anySpecial =
                !exact.IsFinite() ||
                !double.IsFinite(approx.Real) || !double.IsFinite(approx.Imaginary);

            if (double.IsInfinity(normUlp) && anySpecial)
                SpecialMismatchCount++;

            if (double.IsFinite(normUlp))
            {
                FiniteCount++;
                _sumNormwiseUlp += normUlp;
                _sumNormwiseUlpSquared += normUlp * normUlp;

                if (double.IsFinite(normRel))
                    _sumNormwiseRelative += normRel;
            }

            if (normUlp > MaxNormwiseUlpError || Count == 1)
            {
                MaxNormwiseUlpError = Math.Max(MaxNormwiseUlpError, normUlp);
                WorstInput = input;
                WorstApproximation = approx;
                WorstExact = exact;
            }

            if (compUlp > MaxComponentwiseUlpError)
                MaxComponentwiseUlpError = compUlp;

            if (normRel > MaxNormwiseRelativeError)
                MaxNormwiseRelativeError = normRel;
        }

        public void Merge(ComplexErrorStatistics other)
        {
            ArgumentNullException.ThrowIfNull(other);

            if (other.Count == 0)
                return;

            if (other.MaxNormwiseUlpError > MaxNormwiseUlpError || Count == 0)
            {
                MaxNormwiseUlpError = Math.Max(MaxNormwiseUlpError, other.MaxNormwiseUlpError);
                WorstInput = other.WorstInput;
                WorstApproximation = other.WorstApproximation;
                WorstExact = other.WorstExact;
            }

            Count += other.Count;
            FiniteCount += other.FiniteCount;
            CorrectlyRoundedCount += other.CorrectlyRoundedCount;
            FaithfullyRoundedCount += other.FaithfullyRoundedCount;
            SpecialMismatchCount += other.SpecialMismatchCount;
            MaxComponentwiseUlpError = Math.Max(MaxComponentwiseUlpError, other.MaxComponentwiseUlpError);
            MaxNormwiseRelativeError = Math.Max(MaxNormwiseRelativeError, other.MaxNormwiseRelativeError);

            _sumNormwiseUlp += other._sumNormwiseUlp;
            _sumNormwiseUlpSquared += other._sumNormwiseUlpSquared;
            _sumNormwiseRelative += other._sumNormwiseRelative;
        }

        public void Reset()
        {
            Count = FiniteCount = CorrectlyRoundedCount = FaithfullyRoundedCount = SpecialMismatchCount = 0;
            MaxNormwiseUlpError = MaxComponentwiseUlpError = MaxNormwiseRelativeError = 0.0;
            _sumNormwiseUlp = _sumNormwiseUlpSquared = _sumNormwiseRelative = 0.0;
            WorstInput = null;
            WorstApproximation = new Complex(double.NaN, double.NaN);
            WorstExact = Float256Complex.NaN;
        }

        public override string ToString()
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();

            sb.Append(string.IsNullOrEmpty(Name) ? "Complex error statistics" : Name).AppendLine(":");
            sb.AppendLine(string.Format(ci, "  samples                 : {0}", Count));
            sb.AppendLine(string.Format(ci, "  max norm-wise ulp error : {0:G6}", MaxNormwiseUlpError));
            sb.AppendLine(string.Format(ci, "  mean / rms norm-wise ulp: {0:G6} / {1:G6}", MeanNormwiseUlpError, RmsNormwiseUlpError));
            sb.AppendLine(string.Format(ci, "  max component-wise ulp  : {0:G6}", MaxComponentwiseUlpError));
            sb.AppendLine(string.Format(ci, "  max norm-wise rel error : {0:G6} ({1:F2} correct bits)", MaxNormwiseRelativeError, MinCorrectBits));
            sb.AppendLine(string.Format(ci, "  correctly rounded       : {0} ({1:P3})", CorrectlyRoundedCount, CorrectlyRoundedFraction));
            sb.AppendLine(string.Format(ci, "  faithfully rounded      : {0}", FaithfullyRoundedCount));
            sb.AppendLine(string.Format(ci, "  special mismatches      : {0}", SpecialMismatchCount));

            if (Count > 0)
            {
                var input = WorstInput.HasValue
                    ? string.Format(ci, "({0:R}, {1:R})", WorstInput.Value.Real, WorstInput.Value.Imaginary)
                    : "n/a";

                sb.AppendLine(string.Format(
                    ci,
                    "  worst case              : input {0}, got ({1:R}, {2:R}), expected {3}",
                    input,
                    WorstApproximation.Real,
                    WorstApproximation.Imaginary,
                    WorstExact.ToString("G40", ci)
                ));
            }

            return sb.ToString();
        }
    }
}
