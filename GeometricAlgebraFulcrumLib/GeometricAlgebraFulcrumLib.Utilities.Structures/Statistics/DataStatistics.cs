using System.Collections;

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;

public class DataStatistics : 
    IReadOnlyList<double>
{
    // Consistency constant to make MAD a consistent estimator for standard deviation
    // under a normal distribution: 1 / Phi^(-1)(0.75) ≈ 1.4826
    private const double MadNormalScaleFactor = 1.482602218505602;

    private readonly List<double> _data;
    
    // Cache for sorted data to avoid re-sorting on every quantile/median read
    private double[] _sortedData;
    private bool _isSortedDirty;

    // Running values for Welford's Algorithm
    private double _mean;
    private double _m2; // Sum of squares of differences from the mean
    private double _min;
    private double _max;

    
    // --- IReadOnlyList<double> Implementation ---
    public int Count => _data.Count;
    
    public double this[int index] => _data[index];
    
    public bool IsEmpty => _data.Count == 0;
    
    
    public DataStatistics(int capacity = 0)
    {
        _data = new List<double>(capacity);
        _sortedData = Array.Empty<double>();
        _isSortedDirty = false;
        
        ResetStats();
    }

    
    // --- Data Insertion ---
    public void Add(double value)
    {
        _data.Add(value);
        UpdateRunningStats(value);
        _isSortedDirty = true;
    }

    public void AddRange(IEnumerable<double> values)
    {
        foreach (var value in values)
        {
            Add(value);
        }
    }

    public void Clear()
    {
        _data.Clear();
        _sortedData = Array.Empty<double>();
        _isSortedDirty = false;
        ResetStats();
    }

    // --- Basic Statistics Computation ---
    
    public double GetMean()
    {
        EnsureNotEmpty();
        return _mean;
    }

    /// <summary>
    /// Computes the Sample Variance.
    /// </summary>
    public double GetVariance()
    {
        EnsureNotEmpty();
        if (Count == 1) return 0;
        return _m2 / (Count - 1); // For Population Variance, divide by Count instead
    }

    public double GetStandardDeviation()
    {
        return Math.Sqrt(GetVariance());
    }

    public double GetMin()
    {
        EnsureNotEmpty();
        return _min;
    }

    public double GetMax()
    {
        EnsureNotEmpty();
        return _max;
    }

    public double GetRange()
    {
        return GetMax() - GetMin();
    }

    public double GetMedian()
    {
        EnsureSorted();
        return ComputeMedian(_sortedData, 0, Count);
    }

    // --- Quantiles & Tukey's Fences (IQR) ---

    /// <summary>
    /// Computes the first quartile (Q1), median (Q2), and third quartile (Q3).
    /// </summary>
    public (double Q1, double Q2, double Q3) GetQuartiles()
    {
        EnsureSorted();

        var q2 = ComputeMedian(_sortedData, 0, Count);
        
        if (Count == 1)
            return (q2, q2, q2);

        var halfLength = Count / 2;
        var q1 = ComputeMedian(_sortedData, 0, halfLength);
        var q3 = ComputeMedian(_sortedData, Count - halfLength, halfLength);

        return (q1, q2, q3);
    }

    /// <summary>
    /// Computes the Interquartile Range (IQR = Q3 - Q1).
    /// </summary>
    public double GetInterquartileRange()
    {
        var (q1, _, q3) = GetQuartiles();
        return q3 - q1;
    }

    /// <summary>
    /// Computes Tukey's lower and upper fences: [Q1 - k * IQR, Q3 + k * IQR].
    /// </summary>
    /// <param name="k">Fence multiplier (1.5 for mild outliers, 3.0 for extreme outliers).</param>
    public (double LowerFence, double UpperFence) GetTukeyFences(double k = 1.5)
    {
        var (q1, _, q3) = GetQuartiles();
        var iqr = q3 - q1;

        return (q1 - k * iqr, q3 + k * iqr);
    }

    /// <summary>
    /// Computes Tukey's upper fence: Q3 + k * IQR.
    /// </summary>
    /// <param name="k">Fence multiplier (1.5 for mild outliers, 3.0 for extreme outliers).</param>
    public double GetTukeyUpperFence(double k = 1.5)
    {
        var (_, _, q3) = GetQuartiles();
        var iqr = GetInterquartileRange();
        return q3 + k * iqr;
    }

    /// <summary>
    /// Computes the ratio (0.0 to 1.0) of values exceeding Tukey's fences.
    /// </summary>
    /// <param name="k">Fence multiplier (default 1.5).</param>
    /// <param name="upperTailOnly">If true, only counts values strictly greater than the upper fence (ideal for non-negative errors).</param>
    public double GetTukeyOutlierRatio(double k = 1.5, bool upperTailOnly = true)
    {
        var (lowerFence, upperFence) = GetTukeyFences(k);
        return upperTailOnly 
            ? GetUpperTailRatio(upperFence) 
            : GetTwoTailedOutlierRatio(lowerFence, upperFence);
    }

    // --- Median Absolute Deviation (MAD) & Modified Z-Score ---

    /// <summary>
    /// Computes the Median Absolute Deviation: median(|x_i - median(X)|).
    /// </summary>
    /// <param name="scaleToNormal">If true, multiplies raw MAD by 1.4826 to match standard deviation on normal data.</param>
    public double GetMedianAbsoluteDeviation(bool scaleToNormal = true)
    {
        var median = GetMedian();
        var deviations = new double[Count];

        for (var i = 0; i < Count; i++)
        {
            deviations[i] = Math.Abs(_sortedData[i] - median);
        }

        Array.Sort(deviations);
        var mad = ComputeMedian(deviations, 0, Count);

        return scaleToNormal ? mad * MadNormalScaleFactor : mad;
    }

    /// <summary>
    /// Computes Lower Semi-MAD: median(|x_i - median(X)|) over values x_i &lt;= median(X).
    /// </summary>
    /// <param name="scaleToNormal">If true, multiplies raw Lower Semi-MAD by 1.4826 to match standard deviation on normal data.</param>
    public double GetLowerSemiMad(bool scaleToNormal = true)
    {
        var median = GetMedian();

        // Count values <= median (elements in _sortedData with index < upperBoundIndex)
        var lowerCount = Count - CountStrictlyGreaterThan(median);
        var lowerDeviations = new double[lowerCount];

        // Since _sortedData is ascending and x_i <= median, median - _sortedData[i] is non-negative
        // and already sorted in descending order; sorting ensures ascending order for ComputeMedian.
        for (var i = 0; i < lowerCount; i++)
        {
            lowerDeviations[i] = median - _sortedData[i];
        }

        Array.Sort(lowerDeviations);
        var semiMad = ComputeMedian(lowerDeviations, 0, lowerCount);

        return scaleToNormal ? semiMad * MadNormalScaleFactor : semiMad;
    }

    /// <summary>
    /// Computes an upper threshold anchored at the median using Lower Semi-MAD: median + k * LowerSemiMAD.
    /// </summary>
    /// <param name="k">Multiplier applied to Lower Semi-MAD (default 3.5).</param>
    /// <param name="scaleToNormal">If true, uses the normal-scaled Lower Semi-MAD.</param>
    public double GetLowerSemiMadUpperThreshold(double k = 3.5, bool scaleToNormal = true)
    {
        var median = GetMedian();
        var semiMad = GetLowerSemiMad(scaleToNormal);
        return median + k * semiMad;
    }

    /// <summary>
    /// Computes the ratio (0.0 to 1.0) of values strictly greater than median + k * LowerSemiMAD.
    /// </summary>
    /// <param name="k">Multiplier applied to Lower Semi-MAD (default 3.5).</param>
    /// <param name="scaleToNormal">If true, uses the normal-scaled Lower Semi-MAD.</param>
    public double GetLowerSemiMadOutlierRatio(double k = 3.5, bool scaleToNormal = true)
    {
        var threshold = GetLowerSemiMadUpperThreshold(k, scaleToNormal);
        return GetUpperTailRatio(threshold);
    }

    /// <summary>
    /// Computes the Modified Z-Score for a single value: (x - median) / (1.4826 * MAD).
    /// </summary>
    public double GetModifiedZScore(double value)
    {
        var median = GetMedian();
        var scaledMad = GetMedianAbsoluteDeviation(scaleToNormal: true);

        if (scaledMad == 0)
        {
            if (value == median) return 0.0;
            return value > median ? double.PositiveInfinity : double.NegativeInfinity;
        }

        return (value - median) / scaledMad;
    }

    /// <summary>
    /// Computes the Modified Z-Scores for all elements in insertion order.
    /// </summary>
    public double[] GetModifiedZScores()
    {
        var median = GetMedian();
        var scaledMad = GetMedianAbsoluteDeviation(scaleToNormal: true);
        var scores = new double[Count];

        if (scaledMad == 0)
        {
            for (var i = 0; i < Count; i++)
            {
                scores[i] = _data[i] == median 
                    ? 0.0 
                    : (_data[i] > median ? double.PositiveInfinity : double.NegativeInfinity);
            }
            return scores;
        }

        for (var i = 0; i < Count; i++)
        {
            scores[i] = (_data[i] - median) / scaledMad;
        }

        return scores;
    }

    /// <summary>
    /// Computes the upper threshold corresponding to a Modified Z-Score cutoff: median + threshold * (1.4826 * MAD).
    /// </summary>
    /// <param name="zThreshold">Modified Z-Score cutoff (3.5 is the standard Iglewicz &amp; Hoaglin threshold).</param>
    public double GetModifiedZScoreUpperThreshold(double zThreshold = 3.5)
    {
        var median = GetMedian();
        var scaledMad = GetMedianAbsoluteDeviation(scaleToNormal: true);
        return median + zThreshold * scaledMad;
    }

    /// <summary>
    /// Computes the ratio (0.0 to 1.0) of values exceeding the Modified Z-Score threshold.
    /// </summary>
    /// <param name="zThreshold">Modified Z-Score cutoff (default 3.5).</param>
    /// <param name="upperTailOnly">If true, only counts values with Modified Z-Score &gt; zThreshold.</param>
    public double GetModifiedZScoreOutlierRatio(double zThreshold = 3.5, bool upperTailOnly = true)
    {
        var median = GetMedian();
        var scaledMad = GetMedianAbsoluteDeviation(scaleToNormal: true);
        var offset = zThreshold * scaledMad;

        return upperTailOnly
            ? GetUpperTailRatio(median + offset)
            : GetTwoTailedOutlierRatio(median - offset, median + offset);
    }

    // --- General Threshold Helpers ---

    /// <summary>
    /// Computes the ratio (0.0 to 1.0) of elements strictly greater than <paramref name="upperThreshold"/>.
    /// </summary>
    public double GetUpperTailRatio(double upperThreshold)
    {
        EnsureSorted();
        var countAbove = CountStrictlyGreaterThan(upperThreshold);
        return (double)countAbove / Count;
    }

    /// <summary>
    /// Computes the ratio (0.0 to 1.0) of elements strictly outside [<paramref name="lowerThreshold"/>, <paramref name="upperThreshold"/>].
    /// </summary>
    public double GetTwoTailedOutlierRatio(double lowerThreshold, double upperThreshold)
    {
        EnsureSorted();
        var countBelow = CountStrictlyLessThan(lowerThreshold);
        var countAbove = CountStrictlyGreaterThan(upperThreshold);
        return (double)(countBelow + countAbove) / Count;
    }

    // --- Private Helpers ---

    private void EnsureSorted()
    {
        EnsureNotEmpty();

        if (_isSortedDirty)
        {
            _sortedData = _data.ToArray();
            Array.Sort(_sortedData);
            _isSortedDirty = false;
        }
    }

    private static double ComputeMedian(double[] sortedArray, int start, int length)
    {
        var mid = start + length / 2;
        if (length % 2 == 0)
        {
            return (sortedArray[mid - 1] + sortedArray[mid]) / 2.0;
        }

        return sortedArray[mid];
    }

    private int CountStrictlyGreaterThan(double threshold)
    {
        // Find index of first element > threshold
        int left = 0, right = Count;
        while (left < right)
        {
            var mid = left + (right - left) / 2;
            if (_sortedData[mid] <= threshold)
                left = mid + 1;
            else
                right = mid;
        }

        return Count - left;
    }

    private int CountStrictlyLessThan(double threshold)
    {
        // Find index of first element >= threshold
        int left = 0, right = Count;
        while (left < right)
        {
            var mid = left + (right - left) / 2;
            if (_sortedData[mid] < threshold)
                left = mid + 1;
            else
                right = mid;
        }

        return left;
    }

    private void UpdateRunningStats(double value)
    {
        if (Count == 1)
        {
            _min = value;
            _max = value;
        }
        else
        {
            if (value < _min) _min = value;
            if (value > _max) _max = value;
        }

        // Welford's algorithm for online mean and variance
        double delta = value - _mean;
        _mean += delta / Count;
        double delta2 = value - _mean;
        _m2 += delta * delta2;
    }

    private void ResetStats()
    {
        _mean = 0;
        _m2 = 0;
        _min = double.MaxValue;
        _max = double.MinValue;
    }

    private void EnsureNotEmpty()
    {
        if (Count == 0)
        {
            throw new InvalidOperationException("The collection is empty.");
        }
    }
    
    
    public IEnumerator<double> GetEnumerator() => _data.GetEnumerator();
    
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    
    public static string GetHeaderString(string prefix = "")
    {
        return $"{prefix}{"Min",-13}{"Max",-13}{"Median",-13}{"Mean",-13}{"Std. Dev.",-13}";
    }

    public string ToString(string prefix)
    {
        return $"{prefix}{GetMin(),-13:G5}{GetMax(),-13:G5}{GetMedian(),-13:G5}{GetMean(),-13:G5}{GetStandardDeviation(),-13:G5}";
    }
    
    public override string ToString()
    {
        return $"{GetMin(),-13:G5}{GetMax(),-13:G5}{GetMedian(),-13:G5}{GetMean(),-13:G5}{GetStandardDeviation(),-13:G5}";
    }
}