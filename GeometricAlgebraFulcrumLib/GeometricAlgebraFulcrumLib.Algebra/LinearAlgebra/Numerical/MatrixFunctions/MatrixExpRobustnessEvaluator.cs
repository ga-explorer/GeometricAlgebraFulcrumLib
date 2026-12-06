using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using MathNet.Numerics.LinearAlgebra;
using System.Diagnostics;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;

using RealVector = Vector<double>;
using RealMatrix = Matrix<double>;

public class MatrixExpRobustnessEvaluator
{
    /// <summary>
    /// Encapsulates the results of a matrix exponential accuracy test.
    /// </summary>
    public record Metrics(
        double FrobeniusNormError,
        double SpectralNormError,
        bool RetainedStructure,
        double StructuralError
    );

    /// <summary>
    /// One row of the robustness sweep: structure under test, method invoked, metrics, validity.
    /// </summary>
    public record EvaluationRecord(
        MatrixStructureKind Structure,
        string Method,
        Metrics Metrics,
        bool IsValid,
        bool Failed
    );

    /// <summary>
    /// Aggregated statistics for a (Structure, Method) pair across all trials.
    /// </summary>
    public record AggregateStats(
        MatrixStructureKind Structure,
        string Method,
        int SampleCount,
        double MaxFrobeniusError,
        double MeanFrobeniusError,
        double MaxSpectralError,
        double MeanSpectralError,
        int StructuralViolationCount,
        double MaxStructuralError,
        int InvalidCount,
        int FailureCount
    );

    /// <summary>
    /// Evaluates the Frobenius norm error, Spectral norm (L2) error, and structural accuracy 
    /// of a computed matrix exponential against its known ground-truth.
    /// </summary>
    public static Metrics EvaluateExponentialMetrics(RealMatrix computedExp, RealMatrix exactExp, MatrixStructureKind structure, double tolerance = 1e-10)
    {
        // 1. Calculate the residual (error) matrix
        var residual = computedExp - exactExp;

        // 2. Compute Norm Errors
        var frobeniusError = residual.FrobeniusNorm();

        // Math.NET's L2Norm() on a matrix computes the maximum singular value, 
        // which represents the spectral norm.
        var spectralError = residual.L2Norm();

        // 3. Structural Accuracy Checks based on the generator's Lie algebra properties
        var (retainedStructure, structuralError) =
            ValidateStructuralProperties(computedExp, structure, tolerance);

        return new Metrics(
            frobeniusError,
            spectralError,
            retainedStructure,
            structuralError
        );
    }

    /// <summary>
    /// Evaluates the metrics for metric-skew-symmetric generators, where the resulting 
    /// matrix exponential must reside on the metric-orthogonal Lie group.
    /// </summary>
    public static Metrics EvaluateMetricExponentialMetrics(RealMatrix computedExp, RealMatrix exactExp, RealVector metricDiagonal, double tolerance = 1e-10)
    {
        var residual = computedExp - exactExp;

        var frobeniusError = residual.FrobeniusNorm();
        var spectralError = residual.L2Norm();

        // Exp(metric-skew-symmetric) -> metric-orthogonal
        bool isMetricOrthogonal = computedExp.IsMetricOrthogonal(metricDiagonal, tolerance);

        return new Metrics(
            frobeniusError,
            spectralError,
            isMetricOrthogonal,
            isMetricOrthogonal ? 0.0 : double.NaN // Structural error magnitude for generic metrics requires custom derivation
        );
    }

    private static (bool isValid, double maxError) ValidateStructuralProperties(RealMatrix computedExp, MatrixStructureKind structure, double tolerance)
    {
        return structure switch
        {
            // Exp(Diagonal) is strictly Diagonal
            MatrixStructureKind.Diagonal => (
                computedExp.IsNearDiagonal(tolerance),
                0.0 // Handled cleanly via exact boolean check
            ),

            // Exp(Symmetric) is strictly Symmetric Positive Definite
            MatrixStructureKind.Symmetric => (
                computedExp.IsNearSymmetric(tolerance),
                ComputeSymmetryError(computedExp)
            ),

            // Exp(Skew-Symmetric) is strictly Orthogonal (Q^T * Q = I)
            MatrixStructureKind.SkewSymmetric =>
                computedExp.VerifyOrthogonality(tolerance),

            // General matrices have no rigid structural group constraints 
            MatrixStructureKind.General or MatrixStructureKind.GeneralDefective => (true, 0.0),

            _ => throw new ArgumentOutOfRangeException(nameof(structure), structure, null)
        };
    }

    /// <summary>
    /// Computes the maximum absolute difference between mirrored off-diagonal elements ||A - A^T||_max.
    /// </summary>
    private static double ComputeSymmetryError(RealMatrix matrix)
    {
        var maxError = 0.0;
        var n = matrix.RowCount;

        for (var i = 0; i < n; i++)
        for (var j = i + 1; j < n; j++)
        {
            var diff = Math.Abs(matrix[i, j] - matrix[j, i]);
            if (diff > maxError) maxError = diff;
        }

        return maxError;
    }


    private readonly Random _random;

    /// <summary>Number of independent random trials per structure/method.</summary>
    public int IterationCount { get; set; } = 100;

    /// <summary>Dimension of the test matrices.</summary>
    public int Dimension { get; set; } = 10;

    /// <summary>Numerical tolerance used by both the algorithms and the validators.</summary>
    public double Tolerance { get; set; } = 1e-10;

    /// <summary>If true, each individual trial's metrics are echoed to the console.</summary>
    public bool PrintVerbose { get; set; } = false;


    public MatrixExpRobustnessEvaluator()
    {
        _random = new Random(42);
    }

    public MatrixExpRobustnessEvaluator(int seed)
    {
        _random = new Random(seed);
    }

    /// <summary>
    /// Runs the full robustness sweep over every supported structure kind and every
    /// applicable exponential method, returning one <see cref="EvaluationRecord"/> per
    /// (trial, structure, method).
    /// </summary>
    public List<EvaluationRecord> EvaluateAll()
    {
        var n = Dimension;
        var tolerance = Tolerance;
        var records = new List<EvaluationRecord>();

        for (var i = 0; i < IterationCount; i++)
        {
            // ── Diagonal structure: compare generic Schur–Parlett vs. O(n) scalar Exp path
            var (diagB, diagExact) = _random.GetDiagonalMatrixExpPair(n);
            EvaluateAndRecord(
                records, MatrixStructureKind.Diagonal, diagB, diagExact, tolerance,
                ("ExpOfMatrix",    b => b.ExpOfMatrix(tolerance)),
                ("ExpOfDiagonal",  b => b.ExpOfDiagonal(tolerance)),
                ("ExpViaScalingAndSquaring",  b => b.ExpViaScalingAndSquaring()),
                ("ExpViaPade",  b => b.ExpViaPade().Result)
            );

            // ── Symmetric structure: compare generic Schur–Parlett vs. symmetric EVD path
            var (symB, symExact) = _random.GetSymmetricMatrixExpPair(n);
            EvaluateAndRecord(
                records, MatrixStructureKind.Symmetric, symB, symExact, tolerance,
                ("ExpOfMatrix",    b => b.ExpOfMatrix(tolerance)),
                ("ExpOfSymmetric", b => b.ExpOfSymmetric(tolerance)),
                ("ExpViaScalingAndSquaring",  b => b.ExpViaScalingAndSquaring()),
                ("ExpViaPade",  b => b.ExpViaPade().Result)
            );

            // ── Skew-Symmetric structure: compare generic Schur–Parlett vs. block-Schur trig path
            var (skewB, skewExact) = _random.GetSkewSymmetricMatrixExpPair(n);
            EvaluateAndRecord(
                records, MatrixStructureKind.SkewSymmetric, skewB, skewExact, tolerance,
                ("ExpOfMatrix",       b => b.ExpOfMatrix(tolerance)),
                ("ExpOfSkewSymmetric", b => b.ExpOfSkewSymmetric(tolerance)),
                ("ExpViaScalingAndSquaring",  b => b.ExpViaScalingAndSquaring()),
                ("ExpViaPade",  b => b.ExpViaPade().Result)
            );

            // ── General (mixed real + complex-conjugate eigenvalue blocks)
            var (genB, genExact) = _random.GetGeneralMatrixExpPair(n);
            EvaluateAndRecord(
                records, MatrixStructureKind.General, genB, genExact, tolerance,
                ("ExpOfMatrix", b => b.ExpOfMatrix(tolerance)),
                ("ExpViaScalingAndSquaring",  b => b.ExpViaScalingAndSquaring()),
                ("ExpViaPade",  b => b.ExpViaPade().Result)
            );

            // ── General Defective (non-trivial Jordan blocks; the canonical stress test for Parlett)
            var (defB, defExact) = _random.GetGeneralDefectiveMatrixExpPair(n);
            EvaluateAndRecord(
                records, MatrixStructureKind.GeneralDefective, defB, defExact, tolerance,
                ("ExpOfMatrix", b => b.ExpOfMatrix(tolerance)),
                ("ExpViaScalingAndSquaring",  b => b.ExpViaScalingAndSquaring()),
                ("ExpViaPade",  b => b.ExpViaPade().Result)
            );

            // ── Metric-Skew on a Positive-Definite metric: PD fast path is valid here
            var pdMetric = CreateRandomPositiveDefiniteMetricDiagonal(n);
            var (pdMskB, pdMskExact) = _random.GetMetricSkewSymmetricMatrixExpPair(pdMetric);
            EvaluateMetricAndRecord(
                records, "", pdMskB, pdMskExact, pdMetric, tolerance,
                ("ExpOfMetricSkewSymmetric", b => b.ExpOfMetricSkewSymmetric(pdMetric, false, tolerance)),
                ("ExpOfMetricSkewSymmetric(PD)", b => b.ExpOfMetricSkewSymmetric(pdMetric, true, tolerance))
            );

            // ── Metric-Skew on an Indefinite metric: PD fast path is mathematically invalid here
            var indefMetric = CreateRandomIndefiniteMetricDiagonal(n);
            var (indefMskB, indefMskExact) = _random.GetMetricSkewSymmetricMatrixExpPair(indefMetric);
            EvaluateMetricAndRecord(
                records, "MetricSkew(Indef)", indefMskB, indefMskExact, indefMetric, tolerance,
                ("ExpOfMetricSkewSymmetric", b => b.ExpOfMetricSkewSymmetric(indefMetric, false, tolerance))
            );
        }

        return records;
    }

    /// <summary>
    /// Aggregates a stream of <see cref="EvaluationRecord"/>s into per-(structure,method) statistics.
    /// </summary>
    public IReadOnlyList<AggregateStats> Aggregate(IEnumerable<EvaluationRecord> records)
    {
        return records
            .GroupBy(r => (r.Structure, r.Method))
            .Select(g =>
            {
                var items = g.ToList();
                var validFrob = items.Where(r => !double.IsNaN(r.Metrics.FrobeniusNormError)).ToList();
                var validSpec = items.Where(r => !double.IsNaN(r.Metrics.SpectralNormError)).ToList();
                var validStruct = items
                    .Where(r => !double.IsNaN(r.Metrics.StructuralError))
                    .Select(r => r.Metrics.StructuralError)
                    .ToList();

                return new AggregateStats(
                    g.Key.Structure,
                    g.Key.Method,
                    items.Count,
                    validFrob.Count > 0 ? validFrob.Max(r => r.Metrics.FrobeniusNormError) : double.NaN,
                    validFrob.Count > 0 ? validFrob.Average(r => r.Metrics.FrobeniusNormError) : double.NaN,
                    validSpec.Count > 0 ? validSpec.Max(r => r.Metrics.SpectralNormError) : double.NaN,
                    validSpec.Count > 0 ? validSpec.Average(r => r.Metrics.SpectralNormError) : double.NaN,
                    items.Count(r => !r.Metrics.RetainedStructure),
                    validStruct.Count > 0 ? validStruct.Max() : 0.0,
                    items.Count(r => !r.IsValid),
                    items.Count(r => r.Failed)
                );
            })
            .OrderBy(s => s.Structure.ToString())
            .ThenBy(s => s.Method)
            .ToList();
    }

    /// <summary>
    /// Prints a formatted robustness report to the console.
    /// </summary>
    public void PrintReport(IEnumerable<EvaluationRecord> records)
    {
        var stats = Aggregate(records).ToList();

        Console.WriteLine();
        Console.WriteLine("═══════════════════════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine("  Matrix Exponential Robustness Report");
        Console.WriteLine($"  Dimension: {Dimension}   Iterations: {IterationCount}   Tolerance: {Tolerance:G3}");
        Console.WriteLine("═══════════════════════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(
            $"{"Structure",-22}{"Method",-34}{"MaxFrob",-13}{"MeanFrob",-13}{"MaxSpec",-13}{"MeanSpec",-13}{"StructFail",-12}{"Invalid",-9}{"Failed",-7}");
        Console.WriteLine("───────────────────────────────────────────────────────────────────────────────────────────────────");

        foreach (var s in stats)
        {
            Console.WriteLine(
                $"{s.Structure,-22}{s.Method,-34}" +
                $"{s.MaxFrobeniusError,13:G5}{s.MeanFrobeniusError,13:G5}" +
                $"{s.MaxSpectralError,13:G5}{s.MeanSpectralError,13:G5}" +
                $"{s.StructuralViolationCount,12}{s.InvalidCount,9}{s.FailureCount,7}"
            );
        }

        Console.WriteLine("═══════════════════════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine("  Structural violation = result left its target Lie group (e.g. exp(skew) not orthogonal).");
        Console.WriteLine("  Invalid = commutator/inverse soundness check (ValidateMatrixExp) failed.");
        Console.WriteLine("  Failed  = algorithm threw an exception.");
        Console.WriteLine();
    }

    /// <summary>
    /// Convenience entry point: run the sweep and print the report.
    /// </summary>
    public void RunAndPrint()
    {
        var records = EvaluateAll();
        PrintReport(records);
    }

    // ─────────────────────────────────────────────────────────────────────────────
    //  Internal helpers
    // ─────────────────────────────────────────────────────────────────────────────

    private void EvaluateAndRecord(
        List<EvaluationRecord> records,
        MatrixStructureKind structure,
        RealMatrix generator,
        RealMatrix exactExp,
        double tolerance,
        params (string Name, Func<RealMatrix, RealMatrix> Method)[] methods)
    {
        foreach (var (name, method) in methods)
        {
            Metrics metrics;
            bool isValid;
            bool failed = false;

            try
            {
                var computed = method(generator);
                metrics = EvaluateExponentialMetrics(computed, exactExp, structure, tolerance);
                isValid = computed.ValidateMatrixExp(generator, tolerance);
            }
            catch (Exception ex)
            {
                metrics = new Metrics(double.NaN, double.NaN, false, double.NaN);
                isValid = false;
                failed = true;
                if (PrintVerbose)
                    Console.WriteLine($"[FAIL] {structure}/{name}: {ex.GetType().Name}: {ex.Message}");
            }

            records.Add(new EvaluationRecord(structure, name, metrics, isValid, failed));

            if (PrintVerbose)
            {
                Console.WriteLine(
                    $"[{structure}/{name}] " +
                    $"Frob={metrics.FrobeniusNormError:G5} " +
                    $"Spec={metrics.SpectralNormError:G5} " +
                    $"StructOK={metrics.RetainedStructure} " +
                    $"Valid={isValid} Failed={failed}"
                );
            }
        }
    }

    private void EvaluateMetricAndRecord(
        List<EvaluationRecord> records,
        string structureLabel,
        RealMatrix generator,
        RealMatrix exactExp,
        RealVector metricDiagonal,
        double tolerance,
        params (string Name, Func<RealMatrix, RealMatrix> Method)[] methods)
    {
        foreach (var (name, method) in methods)
        {
            Metrics metrics;
            bool isValid;
            bool failed = false;

            try
            {
                var computed = method(generator);
                metrics = EvaluateMetricExponentialMetrics(computed, exactExp, metricDiagonal, tolerance);
                isValid = computed.ValidateMatrixExp(generator, tolerance);
            }
            catch (Exception ex)
            {
                metrics = new Metrics(double.NaN, double.NaN, false, double.NaN);
                isValid = false;
                failed = true;
                if (PrintVerbose)
                    Console.WriteLine($"[FAIL] {structureLabel}/{name}: {ex.GetType().Name}: {ex.Message}");
            }

            // Re-use SkewSymmetric as the closest structural bucket; the method name already
            // carries the metric context so the report stays unambiguous.
            records.Add(new EvaluationRecord(MatrixStructureKind.SkewSymmetric, $"[{structureLabel}] {name}", metrics, isValid, failed));

            if (PrintVerbose)
            {
                Console.WriteLine(
                    $"[{structureLabel}/{name}] " +
                    $"Frob={metrics.FrobeniusNormError:G5} " +
                    $"Spec={metrics.SpectralNormError:G5} " +
                    $"MetricOrtho={metrics.RetainedStructure} " +
                    $"Valid={isValid} Failed={failed}"
                );
            }
        }
    }

    /// <summary>
    /// Random positive-definite diagonal metric with entries in [0.5, 2.0].
    /// </summary>
    private RealVector CreateRandomPositiveDefiniteMetricDiagonal(int n)
    {
        var values = new double[n];
        for (var i = 0; i < n; i++)
            values[i] = 0.5 + _random.NextDouble() * 1.5;
        return RealVector.Build.Dense(values);
    }

    /// <summary>
    /// Random indefinite diagonal metric with mixed ±entries of magnitude in [0.5, 2.0].
    /// </summary>
    private RealVector CreateRandomIndefiniteMetricDiagonal(int n)
    {
        var values = new double[n];
        for (var i = 0; i < n; i++)
        {
            var sign = _random.Next(2) == 0 ? 1.0 : -1.0;
            var magnitude = 0.5 + _random.NextDouble() * 1.5;
            values[i] = sign * magnitude;
        }
        return RealVector.Build.Dense(values);
    }

    // ─────────────────────────────────────────────────────────────────────────────
    //  Timing data model
    // ─────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// One row of the timing sweep: structure under test, method invoked, elapsed time (ms).
    /// </summary>
    public record TimingRecord(
        MatrixStructureKind Structure,
        string Method,
        double ElapsedMilliseconds
    );

    /// <summary>
    /// Aggregated timing statistics for a (Structure, Method) pair across all trials.
    /// </summary>
    public record TimingStats(
        MatrixStructureKind Structure,
        string Method,
        int SampleCount,
        double TotalTimeMs,
        double MeanTimeMs,
        double MinTimeMs,
        double MaxTimeMs,
        double MedianTimeMs,
        double StdDevTimeMs
    );

    // ─────────────────────────────────────────────────────────────────────────────
    //  Public timing API
    // ─────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Number of warmup repetitions (per method) executed before measurement begins,
    /// used to amortise JIT compilation and CPU branch‑prediction / cache effects.
    /// </summary>
    public int TimingWarmupIterations { get; set; } = 3;

    /// <summary>
    /// Runs the full timing sweep over every supported structure kind and every
    /// applicable exponential method, returning one <see cref="TimingRecord"/> per
    /// (trial, structure, method). Matrix generation is performed up front and is
    /// therefore not included in any reported time.
    /// </summary>
    public List<TimingRecord> MeasureAllTimings()
    {
        var n = Dimension;
        var tolerance = Tolerance;
        var records = new List<TimingRecord>();

        // Pre-generate every test case so that random matrix construction is never
        // charged against the algorithm under test.
        var diagCases  = Enumerable.Range(0, IterationCount).Select(_ => _random.GetDiagonalMatrixExpPair(n)).ToList();
        var symCases   = Enumerable.Range(0, IterationCount).Select(_ => _random.GetSymmetricMatrixExpPair(n)).ToList();
        var skewCases  = Enumerable.Range(0, IterationCount).Select(_ => _random.GetSkewSymmetricMatrixExpPair(n)).ToList();
        var genCases   = Enumerable.Range(0, IterationCount).Select(_ => _random.GetGeneralMatrixExpPair(n)).ToList();
        var defCases   = Enumerable.Range(0, IterationCount).Select(_ => _random.GetGeneralDefectiveMatrixExpPair(n)).ToList();

        var pdMetric    = CreateRandomPositiveDefiniteMetricDiagonal(n);
        var indefMetric = CreateRandomIndefiniteMetricDiagonal(n);

        var pdMskCases    = Enumerable.Range(0, IterationCount).Select(_ => _random.GetMetricSkewSymmetricMatrixExpPair(pdMetric)).ToList();
        var indefMskCases = Enumerable.Range(0, IterationCount).Select(_ => _random.GetMetricSkewSymmetricMatrixExpPair(indefMetric)).ToList();

        // ── Diagonal
        TimeAndRecord(records, MatrixStructureKind.Diagonal,
            diagCases.Select(c => c.matrix).ToList(), tolerance,
            ("ExpOfMatrix",                b => b.ExpOfMatrix(tolerance)),
            ("ExpOfDiagonal",              b => b.ExpOfDiagonal(tolerance)),
            ("ExpViaScalingAndSquaring",   b => b.ExpViaScalingAndSquaring()),
            ("ExpViaPade",                 b => b.ExpViaPade().Result));

        // ── Symmetric
        TimeAndRecord(records, MatrixStructureKind.Symmetric,
            symCases.Select(c => c.matrix).ToList(), tolerance,
            ("ExpOfMatrix",                b => b.ExpOfMatrix(tolerance)),
            ("ExpOfSymmetric",             b => b.ExpOfSymmetric(tolerance)),
            ("ExpViaScalingAndSquaring",   b => b.ExpViaScalingAndSquaring()),
            ("ExpViaPade",                 b => b.ExpViaPade().Result));

        // ── Skew-Symmetric
        TimeAndRecord(records, MatrixStructureKind.SkewSymmetric,
            skewCases.Select(c => c.matrix).ToList(), tolerance,
            ("ExpOfMatrix",                b => b.ExpOfMatrix(tolerance)),
            ("ExpOfSkewSymmetric",         b => b.ExpOfSkewSymmetric(tolerance)),
            ("ExpViaScalingAndSquaring",   b => b.ExpViaScalingAndSquaring()),
            ("ExpViaPade",                 b => b.ExpViaPade().Result));

        // ── General
        TimeAndRecord(records, MatrixStructureKind.General,
            genCases.Select(c => c.matrix).ToList(), tolerance,
            ("ExpOfMatrix",                b => b.ExpOfMatrix(tolerance)),
            ("ExpViaScalingAndSquaring",   b => b.ExpViaScalingAndSquaring()),
            ("ExpViaPade",                 b => b.ExpViaPade().Result));

        // ── General Defective
        TimeAndRecord(records, MatrixStructureKind.GeneralDefective,
            defCases.Select(c => c.matrix).ToList(), tolerance,
            ("ExpOfMatrix",                b => b.ExpOfMatrix(tolerance)),
            ("ExpViaScalingAndSquaring",   b => b.ExpViaScalingAndSquaring()),
            ("ExpViaPade",                 b => b.ExpViaPade().Result));

        // ── Metric-Skew on a Positive-Definite metric
        TimeAndRecord(records, MatrixStructureKind.SkewSymmetric,
            pdMskCases.Select(c => c.matrix).ToList(), tolerance,
            ("[MetricSkew(PD)] ExpOfMetricSkewSymmetric",       b => b.ExpOfMetricSkewSymmetric(pdMetric, false, tolerance)),
            ("[MetricSkew(PD)] ExpOfMetricSkewSymmetric(PD)",   b => b.ExpOfMetricSkewSymmetric(pdMetric, true,  tolerance)));

        // ── Metric-Skew on an Indefinite metric
        TimeAndRecord(records, MatrixStructureKind.SkewSymmetric,
            indefMskCases.Select(c => c.matrix).ToList(), tolerance,
            ("[MetricSkew(Indef)] ExpOfMetricSkewSymmetric",    b => b.ExpOfMetricSkewSymmetric(indefMetric, false, tolerance)));

        return records;
    }

    /// <summary>
    /// Aggregates a stream of <see cref="TimingRecord"/>s into per-(structure,method)
    /// timing statistics: total, mean, min, max, median, and sample standard deviation.
    /// </summary>
    public IReadOnlyList<TimingStats> AggregateTimings(IEnumerable<TimingRecord> records)
    {
        return records
            .GroupBy(r => (r.Structure, r.Method))
            .Select(g =>
            {
                // Drop NaNs that may have been produced if a call threw inside the
                // timing loop; we still want to count the sample so the user sees
                // that a method was attempted.
                var raw = g.Select(r => r.ElapsedMilliseconds).ToList();
                var finite = raw.Where(t => !double.IsNaN(t)).OrderBy(t => t).ToList();
                var count = finite.Count;

                double mean    = count > 0 ? finite.Average()              : double.NaN;
                double stdDev  = count > 1 ? Math.Sqrt(finite.Select(t => (t - mean) * (t - mean)).Sum() / (count - 1)) : 0.0;
                double median  = count == 0 ? double.NaN :
                                 count % 2  == 1 ? finite[count / 2]
                                                 : (finite[count / 2 - 1] + finite[count / 2]) / 2.0;
                double total   = count > 0 ? finite.Sum()                  : double.NaN;

                return new TimingStats(
                    g.Key.Structure,
                    g.Key.Method,
                    count,
                    total,
                    mean,
                    count > 0 ? finite.Min() : double.NaN,
                    count > 0 ? finite.Max() : double.NaN,
                    median,
                    stdDev);
            })
            .OrderBy(s => s.Structure.ToString())
            .ThenBy(s => s.Method)
            .ToList();
    }

    /// <summary>
    /// Prints a formatted timing report to the console, mirroring the layout of
    /// <see cref="PrintReport"/>.
    /// </summary>
    public void PrintTimingReport(IEnumerable<TimingRecord> records)
    {
        var stats = AggregateTimings(records).ToList();

        Console.WriteLine();
        Console.WriteLine("═══════════════════════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine("  Matrix Exponential Timing Report");
        Console.WriteLine($"  Dimension: {Dimension}   Iterations: {IterationCount}   Tolerance: {Tolerance:G3}   Warmup: {TimingWarmupIterations}");
        Console.WriteLine("═══════════════════════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(
            $"{"Structure",-22}{"Method",-38}{"Total(ms)",-13}{"Mean(ms)",-13}{"Min(ms)",-13}{"Max(ms)",-13}{"Median(ms)",-13}{"StdDev(ms)",-12}");
        Console.WriteLine("───────────────────────────────────────────────────────────────────────────────────────────────────");

        foreach (var s in stats)
        {
            Console.WriteLine(
                $"{s.Structure,-22}{s.Method,-38}" +
                $"{s.TotalTimeMs,13:G5}{s.MeanTimeMs,13:G5}" +
                $"{s.MinTimeMs,13:G5}{s.MaxTimeMs,13:G5}" +
                $"{s.MedianTimeMs,13:G5}{s.StdDevTimeMs,12:G5}");
        }

        Console.WriteLine("═══════════════════════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine("  All times in milliseconds. Matrix generation excluded; JIT amortised by warmup pass.");
        Console.WriteLine("  NaN in a column indicates the method threw on every trial for that (structure, method).");
        Console.WriteLine();
    }

    /// <summary>
    /// Convenience entry point: run the timing sweep and print the report.
    /// </summary>
    public void RunTimingAndPrint()
    {
        var records = MeasureAllTimings();
        PrintTimingReport(records);
    }

    // ─────────────────────────────────────────────────────────────────────────────
    //  Internal timing helper
    // ─────────────────────────────────────────────────────────────────────────────

    private void TimeAndRecord(
        List<TimingRecord> records,
        MatrixStructureKind structure,
        IReadOnlyList<RealMatrix> generators,
        double tolerance,
        params (string Name, Func<RealMatrix, RealMatrix> Method)[] methods)
    {
        foreach (var (name, method) in methods)
        {
            // Warmup: run the method a few times on the first generator so the
            // CLR has tiered‑compiled it and the CPU has warmed its caches /
            // branch predictor before we start measuring.
            for (var w = 0; w < TimingWarmupIterations; w++)
            {
                try { method(generators[0]); }
                catch
                {
                    // Warmup failures are non-fatal; the measurement loop will
                    // surface them as NaN samples below.
                    break;
                }
            }

            for (var i = 0; i < generators.Count; i++)
            {
                var sw = Stopwatch.StartNew();
                try
                {
                    method(generators[i]);
                    sw.Stop();
                    records.Add(new TimingRecord(structure, name, sw.Elapsed.TotalMilliseconds));
                }
                catch
                {
                    sw.Stop();
                    // We still record a sample so that the aggregate is honest
                    // about a method that consistently fails: count = 0, all
                    // stats NaN except SampleCount.
                    records.Add(new TimingRecord(structure, name, double.NaN));
                }
            }
        }
    }

    public static void RunEvaluations()
    {
        var evaluator = new MatrixExpRobustnessEvaluator(seed: 42)
        {
            Dimension                = 12,
            IterationCount           = 100,
            Tolerance                = 1e-12,
            PrintVerbose             = false,
            TimingWarmupIterations   = 5
        };

        evaluator.RunAndPrint();
        evaluator.RunTimingAndPrint();
    }
}