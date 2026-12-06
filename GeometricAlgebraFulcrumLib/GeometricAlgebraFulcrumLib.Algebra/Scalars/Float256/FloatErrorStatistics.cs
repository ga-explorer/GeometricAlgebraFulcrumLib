using System.Globalization;
using System.Text;

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256;

/// <summary>
/// Accumulates error statistics of many double results compared with high-precision
/// references (typically one instance per tested function or algorithm). Not thread safe;
/// use one instance per thread and <see cref="Merge"/> them.
/// </summary>
public sealed class FloatErrorStatistics(string name = "")
{
    private double _sumUlp;
    private double _sumUlpSquared;
    private double _sumRelative;

    public string Name { get; } = name;

    /// <summary>Total number of samples.</summary>
    public long Count { get; private set; }

    /// <summary>Samples with a finite error (used for means).</summary>
    public long FiniteCount { get; private set; }

    public long CorrectlyRoundedCount { get; private set; }

    public long FaithfullyRoundedCount { get; private set; }

    /// <summary>Samples whose NaN / Infinity status does not match the reference.</summary>
    public long SpecialMismatchCount { get; private set; }

    public double MaxUlpError { get; private set; }

    public double MaxRelativeError { get; private set; }

    public double MeanUlpError => FiniteCount == 0 ? 0.0 : _sumUlp / FiniteCount;

    public double RmsUlpError => FiniteCount == 0 ? 0.0 : Math.Sqrt(_sumUlpSquared / FiniteCount);

    public double MeanRelativeError => FiniteCount == 0 ? 0.0 : _sumRelative / FiniteCount;

    /// <summary>Minimum number of correct bits over all samples.</summary>
    public double MinCorrectBits => MaxRelativeError == 0.0
        ? double.PositiveInfinity
        : double.IsInfinity(MaxRelativeError) ? 0.0 : Math.Max(0.0, -Math.Log2(MaxRelativeError));

    public double CorrectlyRoundedFraction => Count == 0 ? 1.0 : (double)CorrectlyRoundedCount / Count;

    /// <summary>Input recorded with the largest ulp error (NaN if none was supplied).</summary>
    public double WorstInput { get; private set; } = double.NaN;

    public double WorstApproximation { get; private set; } = double.NaN;

    public Float256 WorstExact { get; private set; } = Float256.NaN;

    /// <summary>
    /// Adds one sample. The optional input is only recorded to report the worst case.
    /// </summary>
    public void Add(double approx, Float256 exact, double input = double.NaN)
    {
        Count++;

        var ulp = FloatAccuracy.UlpError(approx, exact);
        var rel = FloatAccuracy.RelativeError(approx, exact);

        if (FloatAccuracy.IsCorrectlyRounded(approx, exact))
            CorrectlyRoundedCount++;

        if (FloatAccuracy.IsFaithfullyRounded(approx, exact))
            FaithfullyRoundedCount++;

        if (double.IsInfinity(ulp) && (exact.IsNaN() || exact.IsInfinity() || double.IsNaN(approx) || double.IsInfinity(approx)))
            SpecialMismatchCount++;

        if (double.IsFinite(ulp))
        {
            FiniteCount++;
            _sumUlp += ulp;
            _sumUlpSquared += ulp * ulp;

            if (double.IsFinite(rel))
                _sumRelative += rel;
        }

        if (ulp > MaxUlpError || Count == 1)
        {
            MaxUlpError = Math.Max(MaxUlpError, ulp);
            WorstInput = input;
            WorstApproximation = approx;
            WorstExact = exact;
        }

        if (rel > MaxRelativeError)
            MaxRelativeError = rel;
    }

    /// <summary>
    /// Adds the statistics of another instance into this one.
    /// </summary>
    public void Merge(FloatErrorStatistics other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (other.Count == 0)
            return;

        if (other.MaxUlpError > MaxUlpError || Count == 0)
        {
            MaxUlpError = Math.Max(MaxUlpError, other.MaxUlpError);
            WorstInput = other.WorstInput;
            WorstApproximation = other.WorstApproximation;
            WorstExact = other.WorstExact;
        }

        Count += other.Count;
        FiniteCount += other.FiniteCount;
        CorrectlyRoundedCount += other.CorrectlyRoundedCount;
        FaithfullyRoundedCount += other.FaithfullyRoundedCount;
        SpecialMismatchCount += other.SpecialMismatchCount;
        MaxRelativeError = Math.Max(MaxRelativeError, other.MaxRelativeError);

        _sumUlp += other._sumUlp;
        _sumUlpSquared += other._sumUlpSquared;
        _sumRelative += other._sumRelative;
    }

    public void Reset()
    {
        Count = FiniteCount = CorrectlyRoundedCount = FaithfullyRoundedCount = SpecialMismatchCount = 0;
        MaxUlpError = MaxRelativeError = 0.0;
        _sumUlp = _sumUlpSquared = _sumRelative = 0.0;
        WorstInput = WorstApproximation = double.NaN;
        WorstExact = Float256.NaN;
    }

    public override string ToString()
    {
        var ci = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();

        sb.Append(string.IsNullOrEmpty(Name) ? "Error statistics" : Name).AppendLine(":");
        sb.AppendLine(string.Format(ci, "  samples            : {0}", Count));
        sb.AppendLine(string.Format(ci, "  max ulp error      : {0:G6}", MaxUlpError));
        sb.AppendLine(string.Format(ci, "  mean / rms ulp     : {0:G6} / {1:G6}", MeanUlpError, RmsUlpError));
        sb.AppendLine(string.Format(ci, "  max relative error : {0:G6} ({1:F2} correct bits)", MaxRelativeError, MinCorrectBits));
        sb.AppendLine(string.Format(ci, "  correctly rounded  : {0} ({1:P3})", CorrectlyRoundedCount, CorrectlyRoundedFraction));
        sb.AppendLine(string.Format(ci, "  faithfully rounded : {0}", FaithfullyRoundedCount));
        sb.AppendLine(string.Format(ci, "  special mismatches : {0}", SpecialMismatchCount));

        if (Count > 0)
        {
            sb.AppendLine(string.Format(
                ci,
                "  worst case         : input {0:R}, got {1:R}, expected {2}",
                WorstInput,
                WorstApproximation,
                WorstExact.ToString("G40", ci)
            ));
        }

        return sb.ToString();
    }
}