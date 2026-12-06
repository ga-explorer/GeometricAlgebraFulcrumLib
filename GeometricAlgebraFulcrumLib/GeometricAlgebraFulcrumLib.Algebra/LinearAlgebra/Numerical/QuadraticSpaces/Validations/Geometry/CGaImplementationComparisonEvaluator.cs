using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Geometry;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

/// <summary>
/// Side-by-side accuracy comparison of the two CGA implementations, <see cref="CanonicalCGaGeometricSpace"/> (diagonal
/// e₊, e₋ layout) and <see cref="WittCGaGeometricSpace"/> (Witt null-pair layout), for a given number of Euclidean dimensions.
/// </summary>
/// <remarks>
/// <para>
/// Every test is written once against <see cref="CGaBackend"/>, a thin adapter with one implementation per space. Each
/// trial draws its random inputs once and evaluates both backends on exactly the same inputs, alternating which one runs
/// first, so the two error distributions and timings are directly comparable.
/// </para>
/// <para>
/// Errors are measured against analytic expectations in Euclidean terms (centers, radii, attitudes, point images), which
/// do not depend on the layout. Where a raw conformal vector has to be compared, it is first converted to canonical
/// coordinates, so both backends are judged with the same yardstick. A trial that throws, or returns a non-finite error,
/// scores <see cref="FailureScore"/> and is counted as a failure.
/// </para>
/// <para>
/// Blades are compared without kind-asserting calls whenever a misclassification is possible (stress tests), so a
/// classification difference is reported as an error instead of terminating the process through Debug.Assert.
/// </para>
/// </remarks>
public sealed class CGaImplementationComparisonEvaluator
{
    /// <summary>Error recorded when an operation throws or returns a non-finite error.</summary>
    private const double FailureScore = 10.0;

    /// <summary>A "max error" ratio beyond this factor (or its inverse) marks one implementation as more accurate.</summary>
    private const double SignificantRatio = 2.0;

    private readonly Random _random;

    private readonly CanonicalBackend _canonical;

    private readonly WittBackend _witt;

    private readonly EuclideanQuadraticSpace _euclidean;

    public int EuclideanDimensions { get; }

    public int Trials { get; }

    /// <summary>Errors at or below this value are reported as "≤ tol" and count as a tie.</summary>
    public double DisplayTolerance { get; set; } = 1e-12;

    public CanonicalCGaGeometricSpace CanonicalSpace => _canonical.Space;

    public WittCGaGeometricSpace WittSpace => _witt.Space;

    /// <summary>The results of the last <see cref="RunFullComparison"/>, in test order.</summary>
    public List<ComparisonResult> Results { get; } = [];


    public CGaImplementationComparisonEvaluator(int euclideanDimensions, int trials = 1000, int seed = 42)
    {
        if (euclideanDimensions < 2)
            throw new ArgumentOutOfRangeException(nameof(euclideanDimensions));

        if (trials < 1)
            throw new ArgumentOutOfRangeException(nameof(trials));

        EuclideanDimensions = euclideanDimensions;
        Trials = trials;

        _random = new Random(seed + euclideanDimensions);

        var canonicalSpace = CanonicalCGaGeometricSpace.Create(euclideanDimensions);
        _canonical = new CanonicalBackend(canonicalSpace);
        _witt = new WittBackend(WittCGaGeometricSpace.Create(euclideanDimensions), canonicalSpace.MinkowskiSpaceBase);
        _euclidean = canonicalSpace.EuclideanSpaceBase;
    }


    public static void RunFullComparisons(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 12)
    {
        for (var n = Math.Max(2, minDimensions); n <= maxDimensions; n++)
            new CGaImplementationComparisonEvaluator(n, trials, seed).RunFullComparison();
    }

    public static void RunFullComparisons(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
            new CGaImplementationComparisonEvaluator(n, trials, seed).RunFullComparison();
    }


    public void RunFullComparison()
    {
        Results.Clear();

        Console.WriteLine();
        Console.WriteLine($"=== CGA implementation comparison: Canonical vs Witt (Euclidean dim = {EuclideanDimensions}, {Trials} trials) ===");
        Console.WriteLine($"    geometric tolerance: Canonical {CanonicalSpace.Tolerances.Geometric:E3}, Witt {WittSpace.Tolerances.Geometric:E3}");

        WarmUp();

        CompareEncodingPrimitives();
        CompareEncodeDecodeRoundTrip();
        CompareDualityConsistency();
        CompareWeightCovariance();
        CompareWeightsAndNormalization();
        CompareBladeConversions();
        CompareConstructionFromPoints();
        CompareContainmentAndDistances();
        CompareRigidMotionCovariance();
        CompareSimilitudeCovariance();
        CompareEuclideanMotions();
        CompareConformalMaps();
        ComparePlaneAlignment();
        CompareVersorMetricConsistency();
        CompareFarFromOriginStress();
        CompareSmallRadiusStress();

        PrintResultsTable();
        RunCrossImplementationAgreement();
    }


    // =================================================================================================================
    //  Comparison driver
    // =================================================================================================================

    /// <summary>Summary of one backend's run of one test.</summary>
    public readonly record struct BackendSummary(double Median, double Max, int Failures, double ElapsedMilliseconds);

    /// <summary>Summary of one test for both backends.</summary>
    public readonly record struct ComparisonResult(string TestName, BackendSummary Canonical, BackendSummary Witt);

    /// <summary>Accumulates the errors, failures and time of one backend for one test.</summary>
    private sealed class BackendRun(int capacity)
    {
        private readonly DataStatistics _stats = new(capacity);
        private readonly Stopwatch _stopwatch = new();
        private int _failures;

        public void Run<TInput>(CGaBackend backend, TInput input, Func<CGaBackend, TInput, double> trial)
        {
            double error;

            _stopwatch.Start();
            try
            {
                error = trial(backend, input);
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                error = FailureScore;
            }
            _stopwatch.Stop();

            if (!double.IsFinite(error) || error >= FailureScore)
            {
                error = FailureScore;
                _failures++;
            }

            _stats.Add(error);
        }

        public BackendSummary Summarize()
            => new(_stats.GetMedian(), _stats.GetMax(), _failures, _stopwatch.Elapsed.TotalMilliseconds);
    }

    /// <summary>
    /// Runs one test on both backends. <paramref name="generate"/> draws the inputs of a trial once; both backends then
    /// evaluate <paramref name="trial"/> on the same inputs, alternating which backend runs first.
    /// </summary>
    private void Compare<TInput>(string testName, Func<TInput> generate, Func<CGaBackend, TInput, double> trial, int trialCount = 0)
    {
        var count = trialCount > 0 ? trialCount : Trials;
        var canonical = new BackendRun(count);
        var witt = new BackendRun(count);

        for (var i = 0; i < count; i++)
        {
            var input = generate();

            if ((i & 1) == 0)
            {
                canonical.Run(_canonical, input, trial);
                witt.Run(_witt, input, trial);
            }
            else
            {
                witt.Run(_witt, input, trial);
                canonical.Run(_canonical, input, trial);
            }
        }

        Results.Add(new ComparisonResult(testName, canonical.Summarize(), witt.Summarize()));
    }

    /// <summary>Exercises both backends once so that JIT compilation does not distort the first timings.</summary>
    private void WarmUp()
    {
        foreach (CGaBackend backend in new CGaBackend[] { _canonical, _witt })
        {
            try
            {
                var x = RandomPoint();
                var attitude = RandomAttitude(1);
                backend.DecodeOpns(backend.OpnsRound(x, attitude, 1.0));
                backend.DecodeIpns(backend.IpnsFlat(x, attitude));
                backend.MapVector(backend.Translation(x), backend.BladeVector(backend.Point(x)));
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                // Warm-up only; failures are reported by the tests themselves.
            }
        }
    }


    // =================================================================================================================
    //  Reporting
    // =================================================================================================================

    private string FormatError(double value)
        => value <= DisplayTolerance ? "≤ tol" : value.ToString("E2");

    private void PrintResultsTable()
    {
        const int nameWidth = 46;

        Console.WriteLine();
        Console.WriteLine(
            $"{"Test",-nameWidth} | {"Canonical median",16} {"max",9} {"fail",4} {"ms",8} | {"Witt median",11} {"max",9} {"fail",4} {"ms",8} | {"more accurate",13}");
        Console.WriteLine(new string('-', nameWidth + 104));

        int canonicalWins = 0, wittWins = 0, ties = 0;
        double canonicalTime = 0, wittTime = 0;

        foreach (var (name, c, w) in Results)
        {
            canonicalTime += c.ElapsedMilliseconds;
            wittTime += w.ElapsedMilliseconds;

            string verdict;
            if (c.Failures != w.Failures)
            {
                verdict = c.Failures < w.Failures ? "Canonical (f)" : "Witt (f)";
                if (c.Failures < w.Failures) canonicalWins++; else wittWins++;
            }
            else if (c.Max <= DisplayTolerance && w.Max <= DisplayTolerance)
            {
                verdict = "tie (≤ tol)";
                ties++;
            }
            else
            {
                var ratio = Math.Max(w.Max, double.Epsilon) / Math.Max(c.Max, double.Epsilon);
                if (ratio > SignificantRatio) { verdict = $"Canonical ×{ratio:G2}"; canonicalWins++; }
                else if (ratio < 1.0 / SignificantRatio) { verdict = $"Witt ×{1.0 / ratio:G2}"; wittWins++; }
                else { verdict = "tie"; ties++; }
            }

            var shortName = name.Length > nameWidth ? name[..(nameWidth - 1)] + "…" : name;

            Console.WriteLine(
                $"{shortName,-nameWidth} | {FormatError(c.Median),16} {FormatError(c.Max),9} {c.Failures,4} {c.ElapsedMilliseconds,8:F1} | " +
                $"{FormatError(w.Median),11} {FormatError(w.Max),9} {w.Failures,4} {w.ElapsedMilliseconds,8:F1} | {verdict,13}");
        }

        Console.WriteLine(new string('-', nameWidth + 104));
        Console.WriteLine(
            $"Summary (dim {EuclideanDimensions}): Canonical more accurate in {canonicalWins}, Witt in {wittWins}, tie in {ties} " +
            $"(factor > {SignificantRatio} in max error, or fewer failures).  Total time: Canonical {canonicalTime:F0} ms, Witt {wittTime:F0} ms.");
    }


    // =================================================================================================================
    //  Random inputs
    // =================================================================================================================

    private Vector<double> RandomVector(double scale = 1.0)
        => _random.GetMathNetRealVector(EuclideanDimensions, scale);

    private Vector<double> RandomPoint()
        => _random.GetMathNetRealVector(EuclideanDimensions, 5.0);

    private Vector<double> RandomUnitVector()
    {
        while (true)
        {
            var v = RandomVector();
            var norm = v.L2Norm();
            if (norm > 1e-3) return v / norm;
        }
    }

    private Vector<double> RandomUnitVector(int k)
    {
        while (true)
        {
            var y = _random.GetMathNetRealVector(k, 1.0);
            var norm = y.L2Norm();
            if (norm > 1e-3) return y / norm;
        }
    }

    private Vector<double> RandomNonZeroVector(double scale = 1.0)
    {
        while (true)
        {
            var v = RandomVector(scale);
            if (v.L2Norm() > 1e-6) return v;
        }
    }

    private double RandomSquaredRadius()
        => _random.NextDouble() * 10.0 + 0.1;

    private double LogUniform(double minExponent, double maxExponent)
        => Math.Pow(10.0, minExponent + (maxExponent - minExponent) * _random.NextDouble());

    private int RandomFlatGrade() => 1 + _random.Next(EuclideanDimensions - 1);

    private int RandomRoundGrade() => 1 + _random.Next(EuclideanDimensions);

    /// <summary>A random weighted Euclidean k-blade (the span of k random vectors; its weight is their volume).</summary>
    private EuclideanSubspace RandomAttitude(int k)
        => _euclidean.Subspace(
            Matrix<double>.Build.Dense(EuclideanDimensions, k, (_, _) => 2.0 * _random.NextDouble() - 1.0)
        );

    /// <summary>Random n×k matrix with orthonormal columns (modified Gram–Schmidt, redrawn if degenerate).</summary>
    private Matrix<double> RandomOrthonormalBasis(int k)
    {
        var n = EuclideanDimensions;
        while (true)
        {
            var q = Matrix<double>.Build.Dense(n, k, (_, _) => 2.0 * _random.NextDouble() - 1.0);
            var ok = true;

            for (var j = 0; j < k && ok; j++)
            {
                var v = q.Column(j);
                for (var i = 0; i < j; i++)
                    v -= v.DotProduct(q.Column(i)) * q.Column(i);

                var norm = v.L2Norm();
                if (norm < 1e-3) { ok = false; break; }

                q.SetColumn(j, v / norm);
            }

            if (ok) return q;
        }
    }

    private Vector<double> RandomUnitOrthogonalTo(Vector<double> unitNormal)
    {
        while (true)
        {
            var t = RandomVector();
            t -= t.DotProduct(unitNormal) * unitNormal;
            var norm = t.L2Norm();
            if (norm > 1e-3) return t / norm;
        }
    }

    private (Vector<double> U, Vector<double> V) RandomOrthonormalPair()
    {
        var u = RandomUnitVector();
        return (u, RandomUnitOrthogonalTo(u));
    }

    /// <summary>Affinely independent points: origin, then origin + sᵢ·qᵢ with |sᵢ| ∈ [1, 5].</summary>
    private Vector<double>[] AffinelyIndependentPoints(Vector<double> origin, Matrix<double> basis)
    {
        var k = basis.ColumnCount;
        var points = new Vector<double>[k + 1];
        points[0] = origin.Clone();

        for (var i = 1; i <= k; i++)
        {
            var s = (1.0 + 4.0 * _random.NextDouble()) * (_random.NextDouble() < 0.5 ? -1.0 : 1.0);
            points[i] = origin + s * basis.Column(i - 1);
        }

        return points;
    }

    private Vector<double> UnitBasisVector(int index)
    {
        var e = Vector<double>.Build.Dense(EuclideanDimensions);
        e[index] = 1.0;
        return e;
    }


    // =================================================================================================================
    //  Error measures (layout independent)
    // =================================================================================================================

    private static double Flag(bool condition) => condition ? 0.0 : 1.0;

    /// <summary>‖actual − expected‖ / max(1, ‖expected‖).</summary>
    private static double RelativeError(Vector<double> actual, Vector<double> expected)
        => (actual - expected).L2Norm() / Math.Max(1.0, expected.L2Norm());

    /// <summary>|actual − expected| / max(1, |expected|).</summary>
    private static double ScalarError(double actual, double expected)
        => Math.Abs(actual - expected) / Math.Max(1.0, Math.Abs(expected));

    /// <summary>|actual − expected| / |expected| (strictly relative; for small quantities such as tiny radii).</summary>
    private static double StrictRelativeError(double actual, double expected)
        => Math.Abs(actual - expected) / Math.Abs(expected);

    /// <summary>
    /// Oriented, weighted error between two Euclidean blades, linear in the perturbation: ‖Q_e − Q_a(Q_aᵀQ_e)‖_F plus the
    /// relative weight error after aligning orientation with sign det(Q_aᵀQ_e).
    /// </summary>
    private static double AttitudeError(EuclideanSubspace actual, EuclideanSubspace expected)
    {
        var k = expected.SubspaceDimensions;
        if (actual.SubspaceDimensions != k)
            return 1.0;

        var scale = Math.Max(1.0, Math.Abs(expected.Weight));
        if (k == 0)
            return Math.Abs(actual.Weight - expected.Weight) / scale;

        var qa = actual.BasisMatrix;
        var qe = expected.BasisMatrix;
        var cross = qa.TransposeThisAndMultiply(qe);

        var orientedWeight = actual.Weight * Math.Sign(cross.Determinant());
        return (qe - qa * cross).FrobeniusNorm() + Math.Abs(orientedWeight - expected.Weight) / scale;
    }

    /// <summary>Unoriented, unweighted distance between span(actual) and span(expectedBasis).</summary>
    private static double SubspaceError(EuclideanSubspace actual, Matrix<double> expectedBasis)
    {
        if (actual.SubspaceDimensions != expectedBasis.ColumnCount)
            return 1.0;

        if (expectedBasis.ColumnCount == 0)
            return 0.0;

        var qa = actual.BasisMatrix;
        return (expectedBasis - qa * qa.TransposeThisAndMultiply(expectedBasis)).FrobeniusNorm();
    }

    /// <summary>Kind (1 if wrong), oriented weighted attitude, center (skipped when null) and squared radius.</summary>
    private static double ComponentsError(
        Decoded components,
        CGaBladeKind expectedKind,
        EuclideanSubspace expectedAttitude,
        Vector<double>? expectedCenter,
        double expectedSquaredRadius)
    {
        var err = Flag(components.Kind == expectedKind);
        err += AttitudeError(components.Attitude, expectedAttitude);

        if (expectedCenter is not null)
            err += RelativeError(components.Center, expectedCenter);

        err += ScalarError(components.SquaredRadius, expectedSquaredRadius);
        return err;
    }

    private static Vector<double> ProjectOnto(Matrix<double> q, Vector<double> v)
        => q * q.TransposeThisAndMultiply(v);

    private static Vector<double> FootPoint(Matrix<double> q, Vector<double> c)
        => c - ProjectOnto(q, c);

    private static double DistanceToRound(Matrix<double> q, Vector<double> c, double radius, Vector<double> x)
    {
        var v = x - c;
        var parallel = ProjectOnto(q, v);
        var perpendicularSq = (v - parallel).DotProduct(v - parallel);
        var radial = parallel.L2Norm() - radius;
        return Math.Sqrt(perpendicularSq + radial * radial);
    }

    /// <summary>Rotates x by angle in the plane of the orthonormal pair (u, v), taking u towards v.</summary>
    private static Vector<double> RotateInPlane(Vector<double> x, Vector<double> u, Vector<double> v, double angle)
    {
        var xu = x.DotProduct(u);
        var xv = x.DotProduct(v);
        var (s, c) = Math.SinCos(angle);
        return x + ((c - 1.0) * xu - s * xv) * u + (s * xu + (c - 1.0) * xv) * v;
    }

    private EuclideanSubspace RotateAttitude(EuclideanSubspace attitude, Vector<double> u, Vector<double> v, double angle)
    {
        var basis = attitude.BasisMatrix;
        var rotated = Matrix<double>.Build.Dense(basis.RowCount, basis.ColumnCount);

        for (var j = 0; j < basis.ColumnCount; j++)
            rotated.SetColumn(j, RotateInPlane(basis.Column(j), u, v, angle));

        return _euclidean.Subspace(rotated, attitude.Weight, assumeOrthonormal: true);
    }

    /// <summary>Image of the Euclidean point x under a versor, as a Euclidean point.</summary>
    private static Vector<double> MapPoint(CGaBackend b, object versor, Vector<double> x)
        => b.ToEuclidean(b.MapVector(versor, b.BladeVector(b.Point(x))));


    // =================================================================================================================
    //  Tests (each runs on both backends with identical inputs)
    // =================================================================================================================

    /// <summary>
    /// Primitive encodings: Point (null, decodes to its location), IpnsHyperSphere (center, radius², and its weight),
    /// IpnsHyperPlane (foot point δn̂ and carrier n̂⊥).
    /// </summary>
    private void CompareEncodingPrimitives()
    {
        Compare(
            "Primitives (point, hypersphere, hyperplane)",
            () => (
                X: RandomPoint(),
                C: RandomPoint(),
                RSq: RandomSquaredRadius(),
                Weight: (0.5 + 2.0 * _random.NextDouble()) * (_random.NextDouble() < 0.5 ? -1.0 : 1.0),
                Normal: RandomUnitVector(),
                Delta: 6.0 * _random.NextDouble() - 3.0
            ),
            (b, i) =>
            {
                // Point: null vector whose Euclidean image is x
                var p = b.BladeVector(b.Point(i.X));
                var err = Math.Abs(b.InnerProduct(p, p)) / Math.Max(1.0, i.X.DotProduct(i.X));
                err += RelativeError(b.ToEuclidean(p), i.X);

                // Hypersphere
                var sphere = b.IpnsHyperSphere(i.C, i.RSq);
                if (b.GetBladeKind(sphere) != CGaBladeKind.Round) return FailureScore;
                var sphereComponents = b.DecodeIpns(sphere);
                err += RelativeError(sphereComponents.Center, i.C);
                err += ScalarError(sphereComponents.SquaredRadius, i.RSq);
                err += Flag(sphereComponents.Attitude.SubspaceDimensions == EuclideanDimensions);
                err += ScalarError(b.DecodeIpnsWeight(b.Times(sphere, i.Weight)), Math.Abs(i.Weight) * b.DecodeIpnsWeight(sphere));

                // Points of the sphere are contained, its center is not
                var onSphere = i.C + Math.Sqrt(i.RSq) * i.Normal;
                err += Flag(b.IpnsRoundContainsPoint(sphere, onSphere)) + Flag(!b.IpnsRoundContainsPoint(sphere, i.C));

                // Hyperplane n̂·x = δ
                var plane = b.IpnsHyperPlane(i.Normal, i.Delta);
                if (!b.IsIpnsFlat(plane)) return FailureScore;
                var planeComponents = b.DecodeIpns(plane);
                err += RelativeError(planeComponents.Center, i.Delta * i.Normal);
                err += Flag(planeComponents.Attitude.SubspaceDimensions == EuclideanDimensions - 1);
                err += planeComponents.Attitude.BasisMatrix.TransposeThisAndMultiply(i.Normal).L2Norm();
                err += ScalarError(b.IpnsFlatDistanceToPoint(plane, i.X), Math.Abs(i.Normal.DotProduct(i.X) - i.Delta));
                return err;
            });
    }

    /// <summary>
    /// Encode → decode for every kind (direction, flat, tangent, real and imaginary round) in OPNS and IPNS, with weighted
    /// random attitudes: kind, oriented weighted attitude, center (foot point for flats) and squared radius.
    /// </summary>
    private void CompareEncodeDecodeRoundTrip()
    {
        Compare(
            "Encode → decode round trip (all kinds, OPNS & IPNS)",
            () => (
                C: RandomPoint(),
                RSq: RandomSquaredRadius(),
                Flat: RandomAttitude(RandomFlatGrade()),
                Round: RandomAttitude(RandomRoundGrade())
            ),
            (b, i) =>
            {
                var foot = i.C - i.Flat.ProjectVector(i.C);
                var err = 0.0;

                err += ComponentsError(b.DecodeOpns(b.OpnsDirection(i.Flat)), CGaBladeKind.Direction, i.Flat, null, 0.0);
                err += ComponentsError(b.DecodeIpns(b.IpnsDirection(i.Flat)), CGaBladeKind.Direction, i.Flat, null, 0.0);
                err += ComponentsError(b.DecodeOpns(b.OpnsFlat(i.C, i.Flat)), CGaBladeKind.Flat, i.Flat, foot, 0.0);
                err += ComponentsError(b.DecodeIpns(b.IpnsFlat(i.C, i.Flat)), CGaBladeKind.Flat, i.Flat, foot, 0.0);
                err += ComponentsError(b.DecodeOpns(b.OpnsTangent(i.C, i.Round)), CGaBladeKind.Tangent, i.Round, i.C, 0.0);
                err += ComponentsError(b.DecodeIpns(b.IpnsTangent(i.C, i.Round)), CGaBladeKind.Tangent, i.Round, i.C, 0.0);
                err += ComponentsError(b.DecodeOpns(b.OpnsRound(i.C, i.Round, i.RSq)), CGaBladeKind.Round, i.Round, i.C, i.RSq);
                err += ComponentsError(b.DecodeIpns(b.IpnsRound(i.C, i.Round, i.RSq)), CGaBladeKind.Round, i.Round, i.C, i.RSq);
                err += ComponentsError(b.DecodeOpns(b.OpnsRound(i.C, i.Round, -i.RSq)), CGaBladeKind.Round, i.Round, i.C, -i.RSq);
                err += ComponentsError(b.DecodeIpns(b.IpnsRound(i.C, i.Round, -i.RSq)), CGaBladeKind.Round, i.Round, i.C, -i.RSq);
                return err;
            });
    }

    /// <summary>Decode_OPNS(X) = Decode_IPNS(X*) for every kind.</summary>
    private void CompareDualityConsistency()
    {
        Compare(
            "OPNS / IPNS duality (Decode(X) = Decode(X*))",
            () => (
                C: RandomPoint(),
                RSq: RandomSquaredRadius(),
                Flat: RandomAttitude(RandomFlatGrade()),
                Round: RandomAttitude(RandomRoundGrade())
            ),
            (b, i) =>
            {
                var blades = new[]
                {
                    b.OpnsDirection(i.Flat),
                    b.OpnsFlat(i.C, i.Flat),
                    b.OpnsTangent(i.C, i.Round),
                    b.OpnsRound(i.C, i.Round, i.RSq),
                    b.OpnsRound(i.C, i.Round, -i.RSq)
                };

                var err = 0.0;
                foreach (var blade in blades)
                {
                    var opns = b.DecodeOpns(blade);
                    var dual = b.Dual(blade);

                    // Kind check before the asserting IPNS decoder
                    if (b.GetBladeKind(dual) != opns.Kind) { err += 1.0; continue; }

                    var ipns = b.DecodeIpns(dual);
                    err += AttitudeError(ipns.Attitude, opns.Attitude);
                    err += ScalarError(ipns.SquaredRadius, opns.SquaredRadius);
                    if (opns.Kind != CGaBladeKind.Direction)
                        err += RelativeError(ipns.Center, opns.Center);
                }

                return err;
            });
    }

    /// <summary>Decode(sX), s = ±10^[−3, 3]: same geometry, attitude scaled by s.</summary>
    private void CompareWeightCovariance()
    {
        Compare(
            "Weight covariance (Decode(sX), s = ±10^[−3, 3])",
            () => (
                C: RandomPoint(),
                RSq: RandomSquaredRadius(),
                Flat: RandomAttitude(RandomFlatGrade()),
                Round: RandomAttitude(RandomRoundGrade()),
                S: LogUniform(-3.0, 3.0) * (_random.NextDouble() < 0.5 ? -1.0 : 1.0)
            ),
            (b, i) =>
            {
                var s = i.S;
                var foot = i.C - i.Flat.ProjectVector(i.C);
                var flat = i.Flat.Times(s);
                var round = i.Round.Times(s);

                var err = 0.0;
                err += ComponentsError(b.DecodeOpns(b.Times(b.OpnsDirection(i.Flat), s)), CGaBladeKind.Direction, flat, null, 0.0);
                err += ComponentsError(b.DecodeIpns(b.Times(b.IpnsDirection(i.Flat), s)), CGaBladeKind.Direction, flat, null, 0.0);
                err += ComponentsError(b.DecodeOpns(b.Times(b.OpnsFlat(i.C, i.Flat), s)), CGaBladeKind.Flat, flat, foot, 0.0);
                err += ComponentsError(b.DecodeIpns(b.Times(b.IpnsFlat(i.C, i.Flat), s)), CGaBladeKind.Flat, flat, foot, 0.0);
                err += ComponentsError(b.DecodeOpns(b.Times(b.OpnsTangent(i.C, i.Round), s)), CGaBladeKind.Tangent, round, i.C, 0.0);
                err += ComponentsError(b.DecodeIpns(b.Times(b.IpnsTangent(i.C, i.Round), s)), CGaBladeKind.Tangent, round, i.C, 0.0);
                err += ComponentsError(b.DecodeOpns(b.Times(b.OpnsRound(i.C, i.Round, i.RSq), s)), CGaBladeKind.Round, round, i.C, i.RSq);
                err += ComponentsError(b.DecodeIpns(b.Times(b.IpnsRound(i.C, i.Round, i.RSq), s)), CGaBladeKind.Round, round, i.C, i.RSq);
                return err;
            });
    }

    /// <summary>Decoded weight equals |E|; Normalize* gives weight 1 and keeps center and radius.</summary>
    private void CompareWeightsAndNormalization()
    {
        Compare(
            "Blade weights and Normalize*",
            () => (
                C: RandomPoint(),
                RSq: RandomSquaredRadius(),
                Flat: RandomAttitude(RandomFlatGrade()),
                Round: RandomAttitude(RandomRoundGrade())
            ),
            (b, i) =>
            {
                var flatWeight = i.Flat.Magnitude();
                var roundWeight = i.Round.Magnitude();
                var err = 0.0;

                foreach (var (blade, weight, isIpns) in new[]
                         {
                             (b.OpnsDirection(i.Flat), flatWeight, false),
                             (b.OpnsFlat(i.C, i.Flat), flatWeight, false),
                             (b.OpnsTangent(i.C, i.Round), roundWeight, false),
                             (b.OpnsRound(i.C, i.Round, i.RSq), roundWeight, false),
                             (b.IpnsDirection(i.Flat), flatWeight, true),
                             (b.IpnsFlat(i.C, i.Flat), flatWeight, true),
                             (b.IpnsTangent(i.C, i.Round), roundWeight, true),
                             (b.IpnsRound(i.C, i.Round, i.RSq), roundWeight, true)
                         })
                {
                    var normalized = isIpns ? b.NormalizeIpns(blade) : b.NormalizeOpns(blade);

                    err += ScalarError(isIpns ? b.DecodeIpnsWeight(blade) : b.DecodeOpnsWeight(blade), weight);
                    err += ScalarError(isIpns ? b.DecodeIpnsWeight(normalized) : b.DecodeOpnsWeight(normalized), 1.0);

                    var before = isIpns ? b.DecodeIpns(blade) : b.DecodeOpns(blade);
                    var after = isIpns ? b.DecodeIpns(normalized) : b.DecodeOpns(normalized);

                    err += ScalarError(after.SquaredRadius, before.SquaredRadius);
                    if (before.Kind != CGaBladeKind.Direction)
                        err += RelativeError(after.Center, before.Center);
                }

                return err;
            });
    }

    /// <summary>All 24 Opns*To* / Ipns*To* conversions: attitude kept, expected center and radius.</summary>
    private void CompareBladeConversions()
    {
        Compare(
            "Blade conversions (24, OPNS & IPNS)",
            () => (
                C: RandomPoint(),
                RSq: RandomSquaredRadius(),
                E: RandomAttitude(RandomFlatGrade())
            ),
            (b, i) =>
            {
                var (c, rSq, e) = i;
                var foot = c - e.ProjectVector(c);
                const CGaBladeKind dir = CGaBladeKind.Direction, flat = CGaBladeKind.Flat;
                const CGaBladeKind tan = CGaBladeKind.Tangent, round = CGaBladeKind.Round;

                var err = 0.0;

                var oDir = b.OpnsDirection(e);
                var oFlat = b.OpnsFlat(c, e);
                var oTan = b.OpnsTangent(c, e);
                var oRound = b.OpnsRound(c, e, rSq);

                err += ComponentsError(b.DecodeOpns(b.OpnsDirectionToFlat(oDir, c)), flat, e, foot, 0.0);
                err += ComponentsError(b.DecodeOpns(b.OpnsDirectionToTangent(oDir, c)), tan, e, c, 0.0);
                err += ComponentsError(b.DecodeOpns(b.OpnsDirectionToRound(oDir, c, rSq)), round, e, c, rSq);
                err += ComponentsError(b.DecodeOpns(b.OpnsFlatToDirection(oFlat)), dir, e, null, 0.0);
                err += ComponentsError(b.DecodeOpns(b.OpnsFlatToTangent(oFlat)), tan, e, foot, 0.0);
                err += ComponentsError(b.DecodeOpns(b.OpnsFlatToRound(oFlat, rSq)), round, e, foot, rSq);
                err += ComponentsError(b.DecodeOpns(b.OpnsTangentToDirection(oTan)), dir, e, null, 0.0);
                err += ComponentsError(b.DecodeOpns(b.OpnsTangentToFlat(oTan)), flat, e, foot, 0.0);
                err += ComponentsError(b.DecodeOpns(b.OpnsTangentToRound(oTan, rSq)), round, e, c, rSq);
                err += ComponentsError(b.DecodeOpns(b.OpnsRoundToDirection(oRound)), dir, e, null, 0.0);
                err += ComponentsError(b.DecodeOpns(b.OpnsRoundToFlat(oRound)), flat, e, foot, 0.0);
                err += ComponentsError(b.DecodeOpns(b.OpnsRoundToTangent(oRound)), tan, e, c, 0.0);

                var iDir = b.IpnsDirection(e);
                var iFlat = b.IpnsFlat(c, e);
                var iTan = b.IpnsTangent(c, e);
                var iRound = b.IpnsRound(c, e, rSq);

                err += ComponentsError(b.DecodeIpns(b.IpnsDirectionToFlat(iDir, c)), flat, e, foot, 0.0);
                err += ComponentsError(b.DecodeIpns(b.IpnsDirectionToTangent(iDir, c)), tan, e, c, 0.0);
                err += ComponentsError(b.DecodeIpns(b.IpnsDirectionToRound(iDir, c, rSq)), round, e, c, rSq);
                err += ComponentsError(b.DecodeIpns(b.IpnsFlatToDirection(iFlat)), dir, e, null, 0.0);
                err += ComponentsError(b.DecodeIpns(b.IpnsFlatToTangent(iFlat)), tan, e, foot, 0.0);
                err += ComponentsError(b.DecodeIpns(b.IpnsFlatToRound(iFlat, rSq)), round, e, foot, rSq);
                err += ComponentsError(b.DecodeIpns(b.IpnsTangentToDirection(iTan)), dir, e, null, 0.0);
                err += ComponentsError(b.DecodeIpns(b.IpnsTangentToFlat(iTan)), flat, e, foot, 0.0);
                err += ComponentsError(b.DecodeIpns(b.IpnsTangentToRound(iTan, rSq)), round, e, c, rSq);
                err += ComponentsError(b.DecodeIpns(b.IpnsRoundToDirection(iRound)), dir, e, null, 0.0);
                err += ComponentsError(b.DecodeIpns(b.IpnsRoundToFlat(iRound)), flat, e, foot, 0.0);
                err += ComponentsError(b.DecodeIpns(b.IpnsRoundToTangent(iRound)), tan, e, c, 0.0);

                return err;
            });
    }

    /// <summary>
    /// Rounds through k+1 points of a known k-sphere (real and imaginary, OPNS and IPNS), flats through k+1 affinely
    /// independent points, and IpnsFlat(δ, normal). Kinds are checked before any kind-asserting call.
    /// </summary>
    private void CompareConstructionFromPoints()
    {
        Compare(
            "Construction from points (rounds, flats, IpnsFlat(δ, N))",
            () =>
            {
                var kRound = RandomRoundGrade();
                var qRound = RandomOrthonormalBasis(kRound);
                var c = RandomPoint();
                var radius = Math.Sqrt(RandomSquaredRadius());

                var roundPoints = new Vector<double>[kRound + 1];
                for (var j = 0; j <= kRound; j++)
                {
                    var y = kRound == 1 ? Vector<double>.Build.Dense(1, j == 0 ? 1.0 : -1.0) : RandomUnitVector(kRound);
                    roundPoints[j] = c + radius * (qRound * y);
                }

                var qFlat = RandomOrthonormalBasis(RandomFlatGrade());
                var flatPoint = RandomPoint();
                var flatPoints = AffinelyIndependentPoints(flatPoint, qFlat);

                var qNormal = RandomOrthonormalBasis(1 + _random.Next(EuclideanDimensions - 1));
                var delta = 6.0 * _random.NextDouble() - 3.0;

                return (QRound: qRound, C: c, Radius: radius, RoundPoints: roundPoints,
                        QFlat: qFlat, Foot: FootPoint(qFlat, flatPoint), FlatPoints: flatPoints,
                        QNormal: qNormal, Delta: delta);
            },
            (b, i) =>
            {
                var rSq = i.Radius * i.Radius;
                var err = 0.0;

                // Real rounds (OPNS, IPNS): center, radius, carrier, incidence
                foreach (var isIpns in new[] { false, true })
                {
                    var real = isIpns ? b.IpnsRealRound(i.RoundPoints) : b.OpnsRealRound(i.RoundPoints);
                    if (b.GetBladeKind(real) != CGaBladeKind.Round) return FailureScore;

                    var components = isIpns ? b.DecodeIpns(real) : b.DecodeOpns(real);
                    err += RelativeError(components.Center, i.C);
                    err += ScalarError(components.SquaredRadius, rSq);
                    err += SubspaceError(components.Attitude, i.QRound);

                    foreach (var p in i.RoundPoints)
                        err += Flag(isIpns ? b.IpnsRoundContainsPoint(real, p) : b.OpnsRoundContainsPoint(real, p));

                    var imaginary = isIpns ? b.IpnsImaginaryRound(i.RoundPoints) : b.OpnsImaginaryRound(i.RoundPoints);
                    if (b.GetBladeKind(imaginary) != CGaBladeKind.Round) return FailureScore;

                    var imaginaryComponents = isIpns ? b.DecodeIpns(imaginary) : b.DecodeOpns(imaginary);
                    err += RelativeError(imaginaryComponents.Center, i.C);
                    err += ScalarError(imaginaryComponents.SquaredRadius, -rSq);
                }

                // Flats through points
                var opnsFlat = b.OpnsFlatFromPoints(i.FlatPoints);
                if (!b.IsOpnsFlat(opnsFlat)) return FailureScore;
                var opnsFlatComponents = b.DecodeOpns(opnsFlat);
                err += RelativeError(opnsFlatComponents.Center, i.Foot);
                err += SubspaceError(opnsFlatComponents.Attitude, i.QFlat);
                foreach (var p in i.FlatPoints)
                    err += Flag(b.OpnsFlatContainsPoint(opnsFlat, p));

                var ipnsFlat = b.IpnsFlatFromPoints(i.FlatPoints);
                if (!b.IsIpnsFlat(ipnsFlat)) return FailureScore;
                var ipnsFlatComponents = b.DecodeIpns(ipnsFlat);
                err += RelativeError(ipnsFlatComponents.Center, i.Foot);
                err += SubspaceError(ipnsFlatComponents.Attitude, i.QFlat);
                foreach (var p in i.FlatPoints)
                    err += Flag(b.IpnsFlatContainsPoint(ipnsFlat, p));

                // IpnsFlat(δ, N): {x : q₀·x = δ, qᵢ·x = 0 (i > 0)}
                var normal = _euclidean.Subspace(i.QNormal, 1.0, assumeOrthonormal: true);
                var byDistance = b.IpnsFlatFromNormal(i.Delta, normal);
                if (!b.IsIpnsFlat(byDistance)) return FailureScore;
                var byDistanceComponents = b.DecodeIpns(byDistance);
                err += RelativeError(byDistanceComponents.Center, i.Delta * i.QNormal.Column(0));
                err += Flag(byDistanceComponents.Attitude.SubspaceDimensions == EuclideanDimensions - i.QNormal.ColumnCount);
                if (byDistanceComponents.Attitude.SubspaceDimensions > 0)
                    err += i.QNormal.TransposeThisAndMultiply(byDistanceComponents.Attitude.BasisMatrix).FrobeniusNorm();

                return err;
            });
    }

    /// <summary>Containment predicates and point distances for rounds, flats and tangents.</summary>
    private void CompareContainmentAndDistances()
    {
        Compare(
            "Containment and point distances",
            () =>
            {
                var kRound = RandomRoundGrade();
                var qRound = RandomOrthonormalBasis(kRound);
                var kFlat = RandomFlatGrade();
                var qFlat = RandomOrthonormalBasis(kFlat);

                return (C: RandomPoint(), X: RandomPoint(), QRound: qRound, Radius: Math.Sqrt(RandomSquaredRadius()),
                        RoundDirection: RandomUnitVector(kRound), QFlat: qFlat,
                        FlatOffset: _random.GetMathNetRealVector(kFlat, 5.0), Tangent: RandomAttitude(RandomRoundGrade()));
            },
            (b, i) =>
            {
                var err = 0.0;

                // Rounds
                var roundAttitude = _euclidean.Subspace(i.QRound, 1.0, assumeOrthonormal: true);
                var opnsRound = b.OpnsRound(i.C, roundAttitude, i.Radius * i.Radius);
                var ipnsRound = b.IpnsRound(i.C, roundAttitude, i.Radius * i.Radius);
                var onRound = i.C + i.Radius * (i.QRound * i.RoundDirection);
                var roundDistance = DistanceToRound(i.QRound, i.C, i.Radius, i.X);

                err += Flag(b.OpnsRoundContainsPoint(opnsRound, onRound)) + Flag(!b.OpnsRoundContainsPoint(opnsRound, i.X));
                err += Flag(b.IpnsRoundContainsPoint(ipnsRound, onRound)) + Flag(!b.IpnsRoundContainsPoint(ipnsRound, i.X));
                err += ScalarError(b.OpnsRoundDistanceToPoint(opnsRound, i.X), roundDistance);
                err += ScalarError(b.IpnsRoundDistanceToPoint(ipnsRound, i.X), roundDistance);
                err += b.OpnsRoundDistanceToPoint(opnsRound, onRound) + b.IpnsRoundDistanceToPoint(ipnsRound, onRound);

                // Flats
                var flatAttitude = _euclidean.Subspace(i.QFlat, 1.0, assumeOrthonormal: true);
                var opnsFlat = b.OpnsFlat(i.C, flatAttitude);
                var ipnsFlat = b.IpnsFlat(i.C, flatAttitude);
                var onFlat = i.C + i.QFlat * i.FlatOffset;
                var offset = i.X - i.C;
                var flatDistance = (offset - ProjectOnto(i.QFlat, offset)).L2Norm();

                err += Flag(b.OpnsFlatContainsPoint(opnsFlat, onFlat)) + Flag(!b.OpnsFlatContainsPoint(opnsFlat, i.X));
                err += Flag(b.IpnsFlatContainsPoint(ipnsFlat, onFlat)) + Flag(!b.IpnsFlatContainsPoint(ipnsFlat, i.X));
                err += ScalarError(b.OpnsFlatDistanceToPoint(opnsFlat, i.X), flatDistance);
                err += ScalarError(b.IpnsFlatDistanceToPoint(ipnsFlat, i.X), flatDistance);

                // Tangents
                var tangentDistance = (i.X - i.C).L2Norm();
                err += ScalarError(b.OpnsTangentDistanceToPoint(b.OpnsTangent(i.C, i.Tangent), i.X), tangentDistance);
                err += ScalarError(b.IpnsTangentDistanceToPoint(b.IpnsTangent(i.C, i.Tangent), i.X), tangentDistance);

                return err;
            });
    }

    /// <summary>Inputs of a rigid motion or similitude x ↦ s·(p + R(x − p)) + t.</summary>
    private (double Scale, Vector<double> Translation, EuclideanSubspace Plane, double PivotDistance, double Radians) RandomMotion(bool withScale)
    {
        var scale = withScale ? _random.NextDouble() * 2.0 + 0.5 : 1.0;
        var translation = RandomVector(2.0);
        var radians = _random.NextDouble() * Math.PI;
        var pivotDistance = withScale ? 0.0 : 2.0 * _random.NextDouble() - 1.0;
        var (a, b) = RandomOrthonormalPair();
        var plane = _euclidean.Subspace(Matrix<double>.Build.DenseOfColumnVectors(a, b));
        return (scale, translation, plane, pivotDistance, radians);
    }

    /// <summary>Decode(M X) equals the moved components for a rigid motion M (oriented, weighted).</summary>
    private void CompareRigidMotionCovariance()
    {
        Compare(
            "Rigid-motion covariance (Decode(MX) = M(Decode X))",
            () => (
                Motion: RandomMotion(false),
                C: RandomPoint(),
                RSq: RandomSquaredRadius(),
                Flat: RandomAttitude(RandomFlatGrade()),
                Round: RandomAttitude(RandomRoundGrade())
            ),
            (b, i) =>
            {
                var (_, t, plane, delta, radians) = i.Motion;
                var motion = b.ScaledRigidBodyMotion(1.0, t, plane, delta, LinFloat64PolarAngle.FromRadians(radians));

                var u = plane.BasisVector(0);
                var v = plane.BasisVector(1);
                var signedAngle = Math.Sign(plane.Weight) * radians;
                var pivot = delta * u;

                var movedFlat = RotateAttitude(i.Flat, u, v, signedAngle);
                var movedRound = RotateAttitude(i.Round, u, v, signedAngle);
                var movedCenter = pivot + RotateInPlane(i.C - pivot, u, v, signedAngle) + t;
                var movedFoot = movedCenter - movedFlat.ProjectVector(movedCenter);

                var err = 0.0;
                err += ComponentsError(b.DecodeOpns(b.MapSubspace(motion, b.OpnsDirection(i.Flat))), CGaBladeKind.Direction, movedFlat, null, 0.0);
                err += ComponentsError(b.DecodeIpns(b.MapSubspace(motion, b.IpnsDirection(i.Flat))), CGaBladeKind.Direction, movedFlat, null, 0.0);
                err += ComponentsError(b.DecodeOpns(b.MapSubspace(motion, b.OpnsFlat(i.C, i.Flat))), CGaBladeKind.Flat, movedFlat, movedFoot, 0.0);
                err += ComponentsError(b.DecodeIpns(b.MapSubspace(motion, b.IpnsFlat(i.C, i.Flat))), CGaBladeKind.Flat, movedFlat, movedFoot, 0.0);
                err += ComponentsError(b.DecodeOpns(b.MapSubspace(motion, b.OpnsTangent(i.C, i.Round))), CGaBladeKind.Tangent, movedRound, movedCenter, 0.0);
                err += ComponentsError(b.DecodeIpns(b.MapSubspace(motion, b.IpnsTangent(i.C, i.Round))), CGaBladeKind.Tangent, movedRound, movedCenter, 0.0);
                err += ComponentsError(b.DecodeOpns(b.MapSubspace(motion, b.OpnsRound(i.C, i.Round, i.RSq))), CGaBladeKind.Round, movedRound, movedCenter, i.RSq);
                err += ComponentsError(b.DecodeIpns(b.MapSubspace(motion, b.IpnsRound(i.C, i.Round, i.RSq))), CGaBladeKind.Round, movedRound, movedCenter, i.RSq);
                return err;
            });
    }

    /// <summary>
    /// Similitude covariance for x ↦ s·R(x) + t: rounds keep their kind with center sR(c) + t and radius² s²ρ², flats
    /// and tangents keep kind, moved center and carrier (weights are not compared: dilations rescale them).
    /// </summary>
    private void CompareSimilitudeCovariance()
    {
        Compare(
            "Similitude covariance (center sR(c)+t, radius² s²ρ²)",
            () => (
                Motion: RandomMotion(true),
                C: RandomPoint(),
                RSq: RandomSquaredRadius(),
                QRound: RandomOrthonormalBasis(RandomRoundGrade()),
                QFlat: RandomOrthonormalBasis(RandomFlatGrade())
            ),
            (b, i) =>
            {
                var (s, t, plane, _, radians) = i.Motion;
                var map = b.ScaledRigidBodyMotion(s, t, plane, 0.0, LinFloat64PolarAngle.FromRadians(radians));

                var u = plane.BasisVector(0);
                var v = plane.BasisVector(1);
                var signedAngle = Math.Sign(plane.Weight) * radians;

                var roundAttitude = _euclidean.Subspace(i.QRound, 1.0, assumeOrthonormal: true);
                var flatAttitude = _euclidean.Subspace(i.QFlat, 1.0, assumeOrthonormal: true);
                var movedRoundBasis = RotateAttitude(roundAttitude, u, v, signedAngle).BasisMatrix;
                var movedFlatBasis = RotateAttitude(flatAttitude, u, v, signedAngle).BasisMatrix;
                var movedCenter = s * RotateInPlane(i.C, u, v, signedAngle) + t;
                var movedFoot = FootPoint(movedFlatBasis, movedCenter);

                var err = 0.0;
                foreach (var components in new[]
                         {
                             b.DecodeOpns(b.MapSubspace(map, b.OpnsRound(i.C, roundAttitude, i.RSq))),
                             b.DecodeIpns(b.MapSubspace(map, b.IpnsRound(i.C, roundAttitude, i.RSq)))
                         })
                {
                    err += Flag(components.Kind == CGaBladeKind.Round);
                    err += RelativeError(components.Center, movedCenter);
                    err += ScalarError(components.SquaredRadius, s * s * i.RSq);
                    err += SubspaceError(components.Attitude, movedRoundBasis);
                }

                foreach (var components in new[]
                         {
                             b.DecodeOpns(b.MapSubspace(map, b.OpnsFlat(i.C, flatAttitude))),
                             b.DecodeIpns(b.MapSubspace(map, b.IpnsFlat(i.C, flatAttitude)))
                         })
                {
                    err += Flag(components.Kind == CGaBladeKind.Flat);
                    err += RelativeError(components.Center, movedFoot);
                    err += SubspaceError(components.Attitude, movedFlatBasis);
                }

                foreach (var components in new[]
                         {
                             b.DecodeOpns(b.MapSubspace(map, b.OpnsTangent(i.C, roundAttitude))),
                             b.DecodeIpns(b.MapSubspace(map, b.IpnsTangent(i.C, roundAttitude)))
                         })
                {
                    err += Flag(components.Kind == CGaBladeKind.Tangent);
                    err += RelativeError(components.Center, movedCenter);
                    err += SubspaceError(components.Attitude, movedRoundBasis);
                }

                return err;
            });
    }

    /// <summary>
    /// Euclidean motions on points: translations (and composition / inverse), rotations (two plane overloads and the
    /// matrix overload), ScaledRigidBodyMotion, embedded Euclidean similitudes, PGA aliases, and the 2D / 3D specific
    /// constructors.
    /// </summary>
    private void CompareEuclideanMotions()
    {
        Compare(
            "Euclidean motions on points (T, R, sRx+t, PGA, 2D/3D)",
            () =>
            {
                var (u, v) = RandomOrthonormalPair();
                var (a, c) = RandomOrthonormalPair();

                var isometry = Matrix<double>.Build.DenseIdentity(EuclideanDimensions);
                var theta = _random.NextDouble() * Math.PI;
                isometry[0, 0] = Math.Cos(theta); isometry[0, 1] = -Math.Sin(theta);
                isometry[1, 0] = Math.Sin(theta); isometry[1, 1] = Math.Cos(theta);

                return (X: RandomPoint(), T1: RandomVector(2.0), T2: RandomVector(2.0), U: u, V: v,
                        Radians: _random.NextDouble() * Math.PI * 2.0,
                        Plane: _euclidean.Subspace(Matrix<double>.Build.DenseOfColumnVectors(a, c)),
                        Rotation: _euclidean.RandomOrthonormalMatrix(_random),
                        Scale: _random.NextDouble() * 2.0 + 0.5, Pivot: 2.0 * _random.NextDouble() - 1.0,
                        Isometry: isometry, SimilitudeScale: (_random.NextDouble() * 2.0 + 0.5) * (_random.NextDouble() < 0.5 ? -1.0 : 1.0),
                        From: RandomPoint(), To: RandomPoint(), Axis: RandomUnitVector(), Center: RandomPoint(),
                        ScrewDistance: 4.0 * _random.NextDouble() - 2.0);
            },
            (b, i) =>
            {
                var x = i.X;
                var angle = LinFloat64PolarAngle.FromRadians(i.Radians);
                var err = 0.0;

                // Translations, composition, inverse
                var t1 = b.Translation(i.T1);
                var t2 = b.Translation(i.T2);
                err += RelativeError(MapPoint(b, t1, x), x + i.T1);
                err += RelativeError(MapPoint(b, b.Compose(t1, t2), x), x + i.T1 + i.T2);
                err += RelativeError(MapPoint(b, b.Inverse(t1), x), x - i.T1);
                err += RelativeError(MapPoint(b, b.TranslationFromPoints(i.From, i.To), i.From), i.To);
                err += RelativeError(MapPoint(b, b.PGaTranslationFromPoints(i.From, i.To), i.From), i.To);
                err += Flag(b.ReflectionCount(t1) % 2 == 0);

                // Rotations
                err += RelativeError(MapPoint(b, b.Rotation(i.U, i.V, angle), x), RotateInPlane(x, i.U, i.V, i.Radians));

                var p0 = i.Plane.BasisVector(0);
                var p1 = i.Plane.BasisVector(1);
                var signedAngle = Math.Sign(i.Plane.Weight) * i.Radians;
                err += RelativeError(MapPoint(b, b.RotationInPlane(i.Plane, angle), x), RotateInPlane(x, p0, p1, signedAngle));
                err += RelativeError(MapPoint(b, b.RotationFromMatrix(i.Rotation), x), i.Rotation * x);

                // Scaled rigid body motion and its PGA alias
                var pivot = i.Pivot * p0;
                var expected = i.Scale * (pivot + RotateInPlane(x - pivot, p0, p1, signedAngle)) + i.T1;
                err += RelativeError(MapPoint(b, b.ScaledRigidBodyMotion(i.Scale, i.T1, i.Plane, i.Pivot, angle), x), expected);
                err += RelativeError(
                    MapPoint(b, b.PGaRigidBodyMotion(i.T1, i.Plane, i.Pivot, angle), x),
                    pivot + RotateInPlane(x - pivot, p0, p1, signedAngle) + i.T1);

                // Embedded Euclidean similitude x ↦ sQx (origin fixed)
                var similitude = _euclidean.SimilitudeFromIsometryMatrix(i.Isometry, i.SimilitudeScale);
                err += RelativeError(MapPoint(b, b.EmbedEuclideanSimilitude(similitude), x), i.SimilitudeScale * (i.Isometry * x));

                // Dimension-specific constructors
                if (EuclideanDimensions == 2)
                {
                    var c2 = LinFloat64Vector2D.Create(i.Center[0], i.Center[1]);
                    err += RelativeError(MapPoint(b, b.Rotation2D(angle), x),
                        RotateInPlane(x, UnitBasisVector(0), UnitBasisVector(1), i.Radians));
                    err += RelativeError(MapPoint(b, b.RotationAroundPoint2D(c2, angle), x),
                        i.Center + RotateInPlane(x - i.Center, UnitBasisVector(0), UnitBasisVector(1), i.Radians));
                }
                else if (EuclideanDimensions == 3)
                {
                    var axis = LinFloat64Vector3D.Create(i.Axis[0], i.Axis[1], i.Axis[2]);
                    var point = LinFloat64Vector3D.Create(i.Center[0], i.Center[1], i.Center[2]);
                    var (e1, e2) = PlaneOrthogonalTo3D(i.Axis);

                    // Right-handed rotation about the axis: e1 → e2 with e1 × e2 = axis
                    var rotated = RotateInPlane(x, e1, e2, i.Radians);
                    err += RelativeError(MapPoint(b, b.Rotation3D(axis, angle), x), rotated);

                    var aroundAxis = i.Center + RotateInPlane(x - i.Center, e1, e2, i.Radians);
                    err += RelativeError(MapPoint(b, b.RotationAroundAxis3D(point, axis, angle), x), aroundAxis);

                    // Screw: rotation about the axis, then translation along it
                    err += RelativeError(
                        MapPoint(b, b.ScrewMotion3D(point, axis, angle, i.ScrewDistance), x),
                        aroundAxis + i.ScrewDistance * i.Axis);

                    // Line reflection: half-turn about the line
                    var offset = x - i.Center;
                    var along = offset.DotProduct(i.Axis) * i.Axis;
                    err += RelativeError(MapPoint(b, b.PGaLineReflection3D(point, axis), x), i.Center + 2.0 * along - offset);
                }

                return err;
            });
    }

    /// <summary>
    /// Conformal and reflection maps on points: scaling, dilation, transversion, spherical inversion, loxodromic maps,
    /// hyperplane / point / origin reflections, glide reflection, circular rotation and circle reflection.
    /// </summary>
    private void CompareConformalMaps()
    {
        Compare(
            "Conformal and reflection maps on points",
            () =>
            {
                var source = RandomPoint();
                var sink = source + RandomUnitVector() * (1.0 + 4.0 * _random.NextDouble());
                var unitNormal = RandomUnitVector();
                var x = RandomPoint();
                var center = RandomPoint();
                while ((x - center).L2Norm() < 1e-2 || (x - sink).L2Norm() < 1e-2)
                    x = RandomPoint();

                return (X: x, Center: center, RSq: RandomSquaredRadius(), Scale: _random.NextDouble() * 2.0 + 0.5,
                        Transversion: RandomVector(0.2), Near: RandomVector(2.0), Source: source, Sink: sink,
                        Factor: 2.0 * _random.NextDouble() - 1.0, Normal: RandomNonZeroVector(2.0), UnitNormal: unitNormal,
                        Distance: 6.0 * _random.NextDouble() - 3.0, Glide: 2.0 * _random.NextDouble() * RandomUnitOrthogonalTo(unitNormal),
                        Radians: _random.NextDouble() * Math.PI, CircleDirection: RandomUnitOrthogonalTo(unitNormal));
            },
            (b, i) =>
            {
                var x = i.X;
                var err = 0.0;

                // Scalings
                err += RelativeError(MapPoint(b, b.Scaling(i.Scale), x), i.Scale * x);
                err += RelativeError(MapPoint(b, b.ScalingAbout(i.Center, i.Scale), x), i.Center + i.Scale * (x - i.Center));
                var dilation = b.Dilation(i.Scale, i.Center);
                err += RelativeError(MapPoint(b, dilation, i.Center), i.Center);
                err += ScalarError((MapPoint(b, dilation, x) - i.Center).L2Norm(), i.Scale * (x - i.Center).L2Norm());

                // Transversion: x ↦ (x + v|x|²)/(1 + 2v·x + |v|²|x|²)
                var y = i.Near;
                var ySq = y.DotProduct(y);
                var v = i.Transversion;
                var transversion = b.Transversion(v);
                err += RelativeError(MapPoint(b, transversion, y), (y + ySq * v) / (1.0 + 2.0 * v.DotProduct(y) + v.DotProduct(v) * ySq));
                err += Flag(b.ReflectionCount(transversion) % 2 == 0);

                // Spherical inversion
                var offset = x - i.Center;
                err += RelativeError(MapPoint(b, b.SphericalInversion(i.Center, i.RSq), x), i.Center + i.RSq / offset.DotProduct(offset) * offset);

                // Loxodromic transformations
                var loxodromic = b.Loxodromic(i.Source, i.Sink, i.Factor);
                err += RelativeError(MapPoint(b, loxodromic, i.Source), i.Source);
                err += RelativeError(MapPoint(b, loxodromic, i.Sink), i.Sink);
                var image = MapPoint(b, loxodromic, x);
                var ratioX = (x - i.Source).L2Norm() / (x - i.Sink).L2Norm();
                var ratioY = (image - i.Source).L2Norm() / (image - i.Sink).L2Norm();
                err += Math.Abs(ratioY / ratioX - Math.Exp(i.Factor));

                err += RelativeError(
                    MapPoint(b, b.LoxodromicScaleShift(i.Normal, i.Distance, i.Scale), x),
                    i.Scale * x + i.Distance / i.Normal.L2Norm() * i.Normal);

                // Reflections
                var n = i.UnitNormal;
                err += RelativeError(MapPoint(b, b.HyperPlaneReflection(n, i.Distance), x), x - 2.0 * (n.DotProduct(x) - i.Distance) * n);
                err += RelativeError(MapPoint(b, b.OriginHyperPlaneReflection(i.Normal), x),
                    x - 2.0 * i.Normal.DotProduct(x) / i.Normal.DotProduct(i.Normal) * i.Normal);
                err += RelativeError(MapPoint(b, b.PointReflection(i.Center), x), 2.0 * i.Center - x);
                err += RelativeError(MapPoint(b, b.OriginReflection(), x), -x);
                err += RelativeError(MapPoint(b, b.PGaGlideReflection(n, i.Distance, i.Glide), x),
                    x - 2.0 * (n.DotProduct(x) - i.Distance) * n + i.Glide);

                // Circle maps (circle in the plane n·y = n·c through c, radius r)
                if (EuclideanDimensions >= 3)
                {
                    var radius = Math.Sqrt(i.RSq);
                    var circlePoint = i.Center + radius * i.CircleDirection;
                    var angle = LinFloat64PolarAngle.FromRadians(i.Radians);
                    var planeBlade = _euclidean.Vector(n).GaUndual();
                    var planeDistance = n.DotProduct(i.Center);

                    var rotor = b.CircularRotation(i.Center, radius, n, angle);
                    var rotor2 = b.CircularRotation(i.Center, radius, n, LinFloat64PolarAngle.FromRadians(2.0 * i.Radians));
                    err += RelativeError(MapPoint(b, rotor, circlePoint), circlePoint);
                    err += RelativeError(MapPoint(b, rotor, MapPoint(b, rotor, x)), MapPoint(b, rotor2, x));
                    err += RelativeError(
                        MapPoint(b, b.CircularRotationFromPlane(i.Center, i.RSq, planeBlade, planeDistance, angle), x),
                        MapPoint(b, rotor, x));

                    var reflector = b.CircleReflection(i.Center, i.RSq, planeBlade, planeDistance);
                    err += RelativeError(MapPoint(b, reflector, circlePoint), circlePoint);
                    err += RelativeError(MapPoint(b, reflector, MapPoint(b, reflector, x)), x);
                }

                return err;
            });
    }

    /// <summary>PGaMotorToAlignPlanes maps oriented plane A onto oriented plane B (10% antiparallel cases).</summary>
    private void ComparePlaneAlignment()
    {
        var trial = 0;
        Compare(
            "PGA motor aligning planes (A ↦ B, oriented)",
            () =>
            {
                var normalA = RandomUnitVector();
                var normalB = trial++ % 10 == 0 ? -normalA : RandomUnitVector();
                return (NA: normalA, DA: 3.0 * _random.NextDouble(), NB: normalB, DB: 3.0 * _random.NextDouble());
            },
            (b, i) =>
            {
                var motor = b.PGaMotorToAlignPlanes(i.NA, i.DA, i.NB, i.DB);
                var err = Flag(b.ReflectionCount(motor) % 2 == 0);

                // Compared in canonical coordinates, rescaled to a unit Euclidean normal (positive factor keeps orientation)
                var image = b.ToCanonicalVector(b.MapVector(motor, b.BladeVector(b.IpnsHyperPlane(i.NA, i.DA))));
                image /= image.SubVector(0, EuclideanDimensions).L2Norm();

                err += RelativeError(image, b.ToCanonicalVector(b.BladeVector(b.IpnsHyperPlane(i.NB, i.DB))));
                return err;
            });
    }

    /// <summary>
    /// For every versor constructor: ⟨Va, Vb⟩ = s²⟨a, b⟩ and V⁻¹(Va) = a, on the same random conformal vectors (drawn in
    /// canonical coordinates and converted to each layout). Errors are relative to ‖V‖² of the canonical-coordinate
    /// matrix, so the two layouts are normalized identically.
    /// </summary>
    private void CompareVersorMetricConsistency()
    {
        Compare(
            "Versor metric consistency (⟨Va,Vb⟩ = s²⟨a,b⟩, V⁻¹V = 1)",
            () =>
            {
                var (u, v) = RandomOrthonormalPair();
                var normal = RandomUnitVector();
                var source = RandomPoint();

                var count = 32;
                var p = new Vector<double>[count];
                var q = new Vector<double>[count];
                for (var j = 0; j < count; j++)
                {
                    p[j] = _random.GetMathNetRealVector(EuclideanDimensions + 2, 1.0);
                    q[j] = _random.GetMathNetRealVector(EuclideanDimensions + 2, 1.0);
                }

                return (U: u, V: v, Radians: _random.NextDouble() * Math.PI * 2.0,
                        Plane: _euclidean.Subspace(Matrix<double>.Build.DenseOfColumnVectors(u, v)),
                        Normal: normal, Center: RandomPoint(), Source: source,
                        Sink: source + RandomUnitVector() * (1.0 + _random.NextDouble()),
                        T: RandomVector(2.0), W: RandomVector(0.2), Scale: _random.NextDouble() * 2.0 + 0.5,
                        RSq: RandomSquaredRadius(), Factor: 2.0 * _random.NextDouble() - 1.0,
                        Rotation: _euclidean.RandomOrthonormalMatrix(_random), Glide: 2.0 * RandomUnitOrthogonalTo(normal),
                        NormalB: RandomUnitVector(), P: p, Q: q);
            },
            (b, i) =>
            {
                var angle = LinFloat64PolarAngle.FromRadians(i.Radians);
                var versors = VersorZoo(b, i.U, i.V, angle, i.Plane, i.Normal, i.Center, i.Source, i.Sink, i.T, i.W,
                    i.Scale, i.RSq, i.Factor, i.Rotation, i.Glide, i.NormalB);

                var err = 0.0;
                var j = 0;
                foreach (var versor in versors)
                {
                    var pc = i.P[j];
                    var qc = i.Q[j];
                    j = (j + 1) % i.P.Length;

                    var p = b.FromCanonicalVector(pc);
                    var q = b.FromCanonicalVector(qc);
                    var vp = b.MapVector(versor, p);
                    var vq = b.MapVector(versor, q);

                    var s = b.ScalingFactor(versor);
                    var vNormSq = Math.Max(1.0, Math.Pow(b.CanonicalSimilarityMatrix(versor).FrobeniusNorm(), 2));

                    err += Math.Abs(b.InnerProduct(vp, vq) - s * s * b.InnerProduct(p, q))
                           / (vNormSq * Math.Max(1.0, pc.L2Norm() * qc.L2Norm()));

                    err += b.ToCanonicalVector(b.MapVector(b.Inverse(versor), vp) - p).L2Norm()
                           / (vNormSq * Math.Max(1.0, pc.L2Norm()));
                }

                return err;
            });
    }

    /// <summary>All versor constructors of the space, built from the given inputs.</summary>
    private List<object> VersorZoo(
        CGaBackend b, Vector<double> u, Vector<double> v, LinFloat64PolarAngle angle, EuclideanSubspace plane,
        Vector<double> normal, Vector<double> center, Vector<double> source, Vector<double> sink, Vector<double> t,
        Vector<double> w, double scale, double rSq, double factor, Matrix<double> rotation, Vector<double> glide,
        Vector<double> normalB)
    {
        var versors = new List<object>
        {
            b.Translation(t),
            b.TranslationFromPoints(source, sink),
            b.Transversion(w),
            b.Scaling(scale),
            b.ScalingAbout(center, scale),
            b.Dilation(scale, center),
            b.Rotation(u, v, angle),
            b.RotationInPlane(plane, angle),
            b.RotationFromMatrix(rotation),
            b.HyperPlaneReflection(normal, 1.5),
            b.OriginHyperPlaneReflection(normal),
            b.PointReflection(center),
            b.OriginReflection(),
            b.SphericalInversion(center, rSq),
            b.Loxodromic(source, sink, factor),
            b.LoxodromicScaleShift(normal, factor, scale),
            b.ScaledRigidBodyMotion(scale, t, plane, 0.5, angle),
            b.MusicalIsomorphism(),
            b.PGaGlideReflection(normal, 1.0, glide),
            b.PGaMotorToAlignPlanes(normal, 1.0, normalB, 2.0),
            b.PGaTranslationFromPoints(source, sink),
            b.PGaRigidBodyMotion(t, plane, 0.5, angle)
        };

        if (EuclideanDimensions >= 3)
        {
            var planeBlade = _euclidean.Vector(normal).GaUndual();
            versors.Add(b.CircularRotation(center, Math.Sqrt(rSq), normal, angle));
            versors.Add(b.CircularRotationFromPlane(center, rSq, planeBlade, normal.DotProduct(center), angle));
            versors.Add(b.CircleReflection(center, rSq, planeBlade, normal.DotProduct(center)));
        }

        if (EuclideanDimensions == 2)
        {
            versors.Add(b.Rotation2D(angle));
            versors.Add(b.RotationAroundPoint2D(LinFloat64Vector2D.Create(center[0], center[1]), angle));
        }

        if (EuclideanDimensions == 3)
        {
            var point = LinFloat64Vector3D.Create(center[0], center[1], center[2]);
            var axis = LinFloat64Vector3D.Create(normal[0], normal[1], normal[2]);
            versors.Add(b.Rotation3D(axis, angle));
            versors.Add(b.RotationAroundAxis3D(point, axis, angle));
            versors.Add(b.ScrewMotion3D(point, axis, angle, 1.5));
            versors.Add(b.PGaLineReflection3D(point, axis));
        }

        return versors;
    }

    /// <summary>
    /// Conditioning stress far from the origin: centers at |c| = 10^[1, 6]. Rounds and flats are encoded and decoded
    /// (center relative to |c|, radius² relative to max(1, |c|²) — the scale of the e∞ coefficient the radius is read
    /// from), and a point is translated by a vector of the same size. Both layouts lose digits here; the test shows which
    /// loses fewer.
    /// </summary>
    private void CompareFarFromOriginStress()
    {
        Compare(
            "Stress: far from origin (|c| = 10^[1, 6])",
            () => (
                C: RandomUnitVector() * LogUniform(1.0, 6.0),
                RSq: RandomSquaredRadius(),
                Round: RandomAttitude(RandomRoundGrade()),
                Flat: RandomAttitude(RandomFlatGrade()),
                T: RandomUnitVector() * LogUniform(1.0, 6.0)
            ),
            (b, i) =>
            {
                var cNorm = i.C.L2Norm();
                var radiusScale = Math.Max(1.0, cNorm * cNorm);
                var err = 0.0;

                foreach (var isIpns in new[] { false, true })
                {
                    var round = isIpns ? b.IpnsRound(i.C, i.Round, i.RSq) : b.OpnsRound(i.C, i.Round, i.RSq);
                    if (b.GetBladeKind(round) != CGaBladeKind.Round) { err += 1.0; continue; }

                    var components = isIpns ? b.DecodeIpns(round) : b.DecodeOpns(round);
                    err += (components.Center - i.C).L2Norm() / cNorm;
                    err += Math.Abs(components.SquaredRadius - i.RSq) / radiusScale;
                    err += AttitudeError(components.Attitude, i.Round);

                    var flat = isIpns ? b.IpnsFlat(i.C, i.Flat) : b.OpnsFlat(i.C, i.Flat);
                    if (b.GetBladeKind(flat) != CGaBladeKind.Flat) { err += 1.0; continue; }

                    var flatComponents = isIpns ? b.DecodeIpns(flat) : b.DecodeOpns(flat);
                    var foot = i.C - i.Flat.ProjectVector(i.C);
                    err += (flatComponents.Center - foot).L2Norm() / cNorm;
                    err += AttitudeError(flatComponents.Attitude, i.Flat);
                }

                var image = MapPoint(b, b.Translation(i.T), i.C);
                err += (image - (i.C + i.T)).L2Norm() / Math.Max(cNorm, i.T.L2Norm());
                return err;
            });
    }

    /// <summary>
    /// Conditioning stress for small quantities: rounds with radius² = 10^[−10, 0] (strictly relative radius error) and
    /// the squared distance −2⟨P, Q⟩ of nearby points |x − y| = 10^[−8, 0] (strictly relative), the classic CGA
    /// cancellation.
    /// </summary>
    private void CompareSmallRadiusStress()
    {
        Compare(
            "Stress: small radii and nearby points (strict relative)",
            () => (
                C: RandomPoint(),
                RSq: LogUniform(-10.0, 0.0),
                Round: RandomAttitude(RandomRoundGrade()),
                X: RandomPoint(),
                Offset: RandomUnitVector() * LogUniform(-8.0, 0.0)
            ),
            (b, i) =>
            {
                var err = 0.0;

                foreach (var isIpns in new[] { false, true })
                {
                    var round = isIpns ? b.IpnsRound(i.C, i.Round, i.RSq) : b.OpnsRound(i.C, i.Round, i.RSq);
                    if (b.GetBladeKind(round) != CGaBladeKind.Round) { err += 1.0; continue; }

                    var components = isIpns ? b.DecodeIpns(round) : b.DecodeOpns(round);
                    err += StrictRelativeError(components.SquaredRadius, i.RSq);
                    err += RelativeError(components.Center, i.C);
                }

                var y = i.X + i.Offset;
                var p = b.BladeVector(b.Point(i.X));
                var q = b.BladeVector(b.Point(y));
                var dSq = i.Offset.DotProduct(i.Offset);
                err += StrictRelativeError(-2.0 * b.InnerProduct(p, q), dSq);
                return err;
            });
    }


    // =================================================================================================================
    //  Cross-implementation agreement
    // =================================================================================================================

    /// <summary>
    /// Direct agreement of the two implementations on identical inputs: every Witt blade, converted to canonical
    /// coordinates, is the same oriented weighted multivector as the canonical blade; both are classified alike and decode
    /// to the same components; and every Witt versor has the same canonical-coordinate matrix as the canonical versor.
    /// </summary>
    public void RunCrossImplementationAgreement()
    {
        var bladeStats = new DataStatistics(Trials);
        var kindStats = new DataStatistics(Trials);
        var componentStats = new DataStatistics(Trials);
        var versorStats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var center = RandomPoint();
            var rSq = RandomSquaredRadius();
            var flat = RandomAttitude(RandomFlatGrade());
            var round = RandomAttitude(RandomRoundGrade());
            var normal = RandomNonZeroVector(2.0);
            var distance = 6.0 * _random.NextDouble() - 3.0;

            var constructors = new (Func<CGaBackend, object> Build, bool IsIpns)[]
            {
                (b => b.OpnsDirection(flat), false),
                (b => b.IpnsDirection(flat), true),
                (b => b.OpnsFlat(center, flat), false),
                (b => b.IpnsFlat(center, flat), true),
                (b => b.OpnsTangent(center, round), false),
                (b => b.IpnsTangent(center, round), true),
                (b => b.OpnsRound(center, round, rSq), false),
                (b => b.IpnsRound(center, round, rSq), true),
                (b => b.OpnsRound(center, round, -rSq), false),
                (b => b.IpnsRound(center, round, -rSq), true),
                (b => b.IpnsHyperSphere(center, rSq), true),
                (b => b.IpnsHyperPlane(normal, distance), true)
            };

            double bladeErr = 0, kindErr = 0, componentErr = 0;

            foreach (var (build, isIpns) in constructors)
            {
                object canonicalBlade, wittBlade;
                try
                {
                    canonicalBlade = build(_canonical);
                    wittBlade = build(_witt);
                }
                catch (Exception e) when (e is not OutOfMemoryException)
                {
                    bladeErr += FailureScore;
                    continue;
                }

                bladeErr += BladeError(_witt.ToCanonicalBlade(wittBlade), _canonical.ToCanonicalBlade(canonicalBlade));

                var kind = _canonical.GetBladeKind(canonicalBlade);
                if (_witt.GetBladeKind(wittBlade) != kind)
                {
                    kindErr += 1.0;
                    continue;
                }

                try
                {
                    var c = isIpns ? _canonical.DecodeIpns(canonicalBlade) : _canonical.DecodeOpns(canonicalBlade);
                    var w = isIpns ? _witt.DecodeIpns(wittBlade) : _witt.DecodeOpns(wittBlade);

                    componentErr += Flag(c.Kind == w.Kind);
                    componentErr += AttitudeError(w.Attitude, c.Attitude);
                    componentErr += ScalarError(w.SquaredRadius, c.SquaredRadius);
                    if (c.Kind != CGaBladeKind.Direction)
                        componentErr += RelativeError(w.Center, c.Center);
                }
                catch (Exception e) when (e is not OutOfMemoryException)
                {
                    componentErr += FailureScore;
                }
            }

            bladeStats.Add(bladeErr);
            kindStats.Add(kindErr);
            componentStats.Add(componentErr);

            // Versors: identical canonical-coordinate matrices (independent of the overall sign of the versor)
            var (u, v) = RandomOrthonormalPair();
            var angle = LinFloat64PolarAngle.FromRadians(_random.NextDouble() * Math.PI * 2.0);
            var plane = _euclidean.Subspace(Matrix<double>.Build.DenseOfColumnVectors(u, v));
            var unitNormal = RandomUnitVector();
            var source = RandomPoint();
            var sink = source + RandomUnitVector() * (1.0 + _random.NextDouble());
            var t = RandomVector(2.0);
            var w0 = RandomVector(0.2);
            var scale = _random.NextDouble() * 2.0 + 0.5;
            var factor = 2.0 * _random.NextDouble() - 1.0;
            var rotation = _euclidean.RandomOrthonormalMatrix(_random);
            var glide = 2.0 * RandomUnitOrthogonalTo(unitNormal);
            var normalB = RandomUnitVector();

            double versorErr;
            try
            {
                var canonicalVersors = VersorZoo(_canonical, u, v, angle, plane, unitNormal, center, source, sink, t, w0, scale, rSq, factor, rotation, glide, normalB);
                var wittVersors = VersorZoo(_witt, u, v, angle, plane, unitNormal, center, source, sink, t, w0, scale, rSq, factor, rotation, glide, normalB);

                versorErr = 0.0;
                for (var j = 0; j < canonicalVersors.Count; j++)
                {
                    var mc = _canonical.CanonicalSimilarityMatrix(canonicalVersors[j]);
                    var mw = _witt.CanonicalSimilarityMatrix(wittVersors[j]);
                    versorErr += (mw - mc).FrobeniusNorm() / Math.Max(1.0, Math.Pow(mc.FrobeniusNorm(), 2));
                }
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                versorErr = FailureScore;
            }

            versorStats.Add(versorErr);
        }

        Console.WriteLine();
        Console.WriteLine($"Cross-implementation agreement (Witt → canonical coordinates, dim {EuclideanDimensions}, {Trials} trials):");
        PrintAgreement("Same blade multivector (12 constructors)", bladeStats);
        PrintAgreement("Same classification (mismatches)", kindStats);
        PrintAgreement("Same decoded components", componentStats);
        PrintAgreement("Same versor matrix (all constructors, /‖V‖²)", versorStats);
    }

    private void PrintAgreement(string name, DataStatistics stats)
    {
        var max = stats.GetMax();
        var status = max <= DisplayTolerance ? "OK" : "DIFFERS";
        Console.WriteLine($"  {name,-48} median {FormatError(stats.GetMedian()),9}   max {FormatError(max),9}   {status}");
    }

    /// <summary>Oriented, weighted distance between two blades stored with Euclidean-orthonormal bases.</summary>
    private static double BladeError(QuadraticSubspaceBase actual, QuadraticSubspaceBase expected)
    {
        var k = expected.SubspaceDimensions;
        if (actual.SubspaceDimensions != k)
            return 1.0;

        var scale = Math.Max(1.0, Math.Abs(expected.Weight));
        if (k == 0)
            return Math.Abs(actual.Weight - expected.Weight) / scale;

        var qa = actual.BasisMatrix;
        var qe = expected.BasisMatrix;
        var cross = qa.TransposeThisAndMultiply(qe);

        var orientedWeight = actual.Weight * Math.Sign(cross.Determinant());
        return (qe - qa * cross).FrobeniusNorm() + Math.Abs(orientedWeight - expected.Weight) / scale;
    }

    /// <summary>An orthonormal pair (e1, e2) with e1 × e2 = axis (axis a unit 3-vector).</summary>
    private static (Vector<double> E1, Vector<double> E2) PlaneOrthogonalTo3D(Vector<double> axis)
    {
        var helper = Math.Abs(axis[0]) < 0.9
            ? Vector<double>.Build.DenseOfArray([1.0, 0.0, 0.0])
            : Vector<double>.Build.DenseOfArray([0.0, 1.0, 0.0]);

        var e1 = helper - helper.DotProduct(axis) * axis;
        e1 /= e1.L2Norm();

        // e2 = axis × e1
        var e2 = Vector<double>.Build.DenseOfArray(
        [
            axis[1] * e1[2] - axis[2] * e1[1],
            axis[2] * e1[0] - axis[0] * e1[2],
            axis[0] * e1[1] - axis[1] * e1[0]
        ]);

        return (e1, e2);
    }


    // =================================================================================================================
    //  Backends
    // =================================================================================================================

    /// <summary>Layout-neutral decoded components (attitude as a weighted, oriented Euclidean blade).</summary>
    private readonly record struct Decoded(CGaBladeKind Kind, EuclideanSubspace Attitude, Vector<double> Center, double SquaredRadius);

    /// <summary>
    /// The operations under test, with blades and versors passed as <see cref="object"/> so that each test is written
    /// once. Every member forwards to the method of the same name on the wrapped space; nothing is computed here except
    /// the coordinate conversions used to compare raw conformal vectors on a common (canonical) footing.
    /// </summary>
    private abstract class CGaBackend
    {
        public abstract string Name { get; }

        // ---- Layout

        /// <summary>Conformal vector of this layout → canonical (x, e₊, e₋) coordinates.</summary>
        public abstract Vector<double> ToCanonicalVector(Vector<double> v);

        /// <summary>Canonical (x, e₊, e₋) coordinates → conformal vector of this layout.</summary>
        public abstract Vector<double> FromCanonicalVector(Vector<double> v);

        /// <summary>Euclidean point of a (non-zero-weight) conformal point vector of this layout.</summary>
        public abstract Vector<double> ToEuclidean(Vector<double> conformal);

        /// <summary>The blade expressed in canonical coordinates.</summary>
        public abstract CanonicalSubspace ToCanonicalBlade(object blade);

        /// <summary>The (n+2)×(n+2) matrix of the versor's action, in canonical coordinates.</summary>
        public abstract Matrix<double> CanonicalSimilarityMatrix(object versor);

        // ---- Constructors
        public abstract object Point(Vector<double> x);
        public abstract object IpnsHyperSphere(Vector<double> center, double squaredRadius);
        public abstract object IpnsHyperPlane(Vector<double> normal, double distance);
        public abstract object OpnsDirection(EuclideanSubspace attitude);
        public abstract object IpnsDirection(EuclideanSubspace attitude);
        public abstract object OpnsFlat(Vector<double> center, EuclideanSubspace attitude);
        public abstract object IpnsFlat(Vector<double> center, EuclideanSubspace attitude);
        public abstract object IpnsFlatFromNormal(double signedDistance, EuclideanSubspace normal);
        public abstract object OpnsTangent(Vector<double> center, EuclideanSubspace attitude);
        public abstract object IpnsTangent(Vector<double> center, EuclideanSubspace attitude);
        public abstract object OpnsRound(Vector<double> center, EuclideanSubspace attitude, double squaredRadius);
        public abstract object IpnsRound(Vector<double> center, EuclideanSubspace attitude, double squaredRadius);
        public abstract object OpnsFlatFromPoints(Vector<double>[] points);
        public abstract object IpnsFlatFromPoints(Vector<double>[] points);
        public abstract object OpnsRealRound(Vector<double>[] points);
        public abstract object OpnsImaginaryRound(Vector<double>[] points);
        public abstract object IpnsRealRound(Vector<double>[] points);
        public abstract object IpnsImaginaryRound(Vector<double>[] points);

        // ---- Blade algebra, classification, decoding
        public abstract object Dual(object blade);
        public abstract object Times(object blade, double scalar);
        public abstract Vector<double> BladeVector(object blade);
        public abstract CGaBladeKind GetBladeKind(object blade);
        public abstract bool IsOpnsFlat(object blade);
        public abstract bool IsIpnsFlat(object blade);
        public abstract Decoded DecodeOpns(object blade);
        public abstract Decoded DecodeIpns(object blade);
        public abstract double DecodeOpnsWeight(object blade);
        public abstract double DecodeIpnsWeight(object blade);
        public abstract object NormalizeOpns(object blade);
        public abstract object NormalizeIpns(object blade);

        // ---- Conversions
        public abstract object OpnsDirectionToFlat(object blade, Vector<double> center);
        public abstract object OpnsDirectionToTangent(object blade, Vector<double> center);
        public abstract object OpnsDirectionToRound(object blade, Vector<double> center, double squaredRadius);
        public abstract object OpnsFlatToDirection(object blade);
        public abstract object OpnsFlatToTangent(object blade);
        public abstract object OpnsFlatToRound(object blade, double squaredRadius);
        public abstract object OpnsTangentToDirection(object blade);
        public abstract object OpnsTangentToFlat(object blade);
        public abstract object OpnsTangentToRound(object blade, double squaredRadius);
        public abstract object OpnsRoundToDirection(object blade);
        public abstract object OpnsRoundToFlat(object blade);
        public abstract object OpnsRoundToTangent(object blade);
        public abstract object IpnsDirectionToFlat(object blade, Vector<double> center);
        public abstract object IpnsDirectionToTangent(object blade, Vector<double> center);
        public abstract object IpnsDirectionToRound(object blade, Vector<double> center, double squaredRadius);
        public abstract object IpnsFlatToDirection(object blade);
        public abstract object IpnsFlatToTangent(object blade);
        public abstract object IpnsFlatToRound(object blade, double squaredRadius);
        public abstract object IpnsTangentToDirection(object blade);
        public abstract object IpnsTangentToFlat(object blade);
        public abstract object IpnsTangentToRound(object blade, double squaredRadius);
        public abstract object IpnsRoundToDirection(object blade);
        public abstract object IpnsRoundToFlat(object blade);
        public abstract object IpnsRoundToTangent(object blade);

        // ---- Incidence and distances
        public abstract bool OpnsRoundContainsPoint(object blade, Vector<double> x);
        public abstract bool OpnsFlatContainsPoint(object blade, Vector<double> x);
        public abstract double OpnsRoundDistanceToPoint(object blade, Vector<double> x);
        public abstract double OpnsFlatDistanceToPoint(object blade, Vector<double> x);
        public abstract double OpnsTangentDistanceToPoint(object blade, Vector<double> x);
        public abstract bool IpnsRoundContainsPoint(object blade, Vector<double> x);
        public abstract bool IpnsFlatContainsPoint(object blade, Vector<double> x);
        public abstract double IpnsRoundDistanceToPoint(object blade, Vector<double> x);
        public abstract double IpnsFlatDistanceToPoint(object blade, Vector<double> x);
        public abstract double IpnsTangentDistanceToPoint(object blade, Vector<double> x);

        // ---- Versor constructors
        public abstract object Translation(Vector<double> translation);
        public abstract object TranslationFromPoints(Vector<double> from, Vector<double> to);
        public abstract object Transversion(Vector<double> v);
        public abstract object Scaling(double scale);
        public abstract object ScalingAbout(Vector<double> center, double scale);
        public abstract object Dilation(double scale, Vector<double> center);
        public abstract object Rotation(Vector<double> u, Vector<double> v, LinFloat64PolarAngle angle);
        public abstract object RotationInPlane(EuclideanSubspace plane, LinFloat64PolarAngle angle);
        public abstract object RotationFromMatrix(Matrix<double> rotation);
        public abstract object HyperPlaneReflection(Vector<double> normal, double distance);
        public abstract object OriginHyperPlaneReflection(Vector<double> normal);
        public abstract object PointReflection(Vector<double> center);
        public abstract object OriginReflection();
        public abstract object SphericalInversion(Vector<double> center, double squaredRadius);
        public abstract object Loxodromic(Vector<double> source, Vector<double> sink, double factor);
        public abstract object LoxodromicScaleShift(Vector<double> direction, double distance, double scale);
        public abstract object ScaledRigidBodyMotion(double scale, Vector<double> translation, EuclideanSubspace plane, double pivotDistance, LinFloat64PolarAngle angle);
        public abstract object CircularRotation(Vector<double> center, double radius, Vector<double> normal, LinFloat64PolarAngle angle);
        public abstract object CircularRotationFromPlane(Vector<double> sphereCenter, double sphereSquaredRadius, EuclideanSubspace planeBlade, double planeDistance, LinFloat64PolarAngle angle);
        public abstract object CircleReflection(Vector<double> center, double squaredRadius, EuclideanSubspace planeBlade, double planeDistance);
        public abstract object MusicalIsomorphism();
        public abstract object EmbedEuclideanSimilitude(EuclideanSimilitude similitude);
        public abstract object PGaGlideReflection(Vector<double> normal, double distance, Vector<double> translation);
        public abstract object PGaMotorToAlignPlanes(Vector<double> normalA, double distanceA, Vector<double> normalB, double distanceB);
        public abstract object PGaTranslationFromPoints(Vector<double> from, Vector<double> to);
        public abstract object PGaRigidBodyMotion(Vector<double> translation, EuclideanSubspace plane, double pivotDistance, LinFloat64PolarAngle angle);
        public abstract object Rotation2D(LinFloat64PolarAngle angle);
        public abstract object RotationAroundPoint2D(LinFloat64Vector2D point, LinFloat64PolarAngle angle);
        public abstract object Rotation3D(LinFloat64Vector3D axis, LinFloat64PolarAngle angle);
        public abstract object RotationAroundAxis3D(LinFloat64Vector3D point, LinFloat64Vector3D axis, LinFloat64PolarAngle angle);
        public abstract object ScrewMotion3D(LinFloat64Vector3D point, LinFloat64Vector3D axis, LinFloat64PolarAngle angle, double distance);
        public abstract object PGaLineReflection3D(LinFloat64Vector3D point, LinFloat64Vector3D direction);

        // ---- Versor algebra
        public abstract object Compose(object outer, object inner);
        public abstract object Inverse(object versor);
        public abstract int ReflectionCount(object versor);
        public abstract double ScalingFactor(object versor);
        public abstract Vector<double> MapVector(object versor, Vector<double> x);
        public abstract object MapSubspace(object versor, object blade);
        public abstract double InnerProduct(Vector<double> a, Vector<double> b);
    }

    /// <summary>Adapter for <see cref="CanonicalCGaGeometricSpace"/>.</summary>
    private sealed class CanonicalBackend(CanonicalCGaGeometricSpace space) : CGaBackend
    {
        public CanonicalCGaGeometricSpace Space { get; } = space;

        public override string Name => "Canonical";

        private static CanonicalSubspace Blade(object blade) => (CanonicalSubspace)blade;

        private static CanonicalSimilitude Versor(object versor) => (CanonicalSimilitude)versor;

        private static Decoded ToDecoded(CanonicalCGaBladeComponents components)
            => new(components.Kind, components.GetVGaAttitude(), components.Center, components.SquaredRadius);

        public override Vector<double> ToCanonicalVector(Vector<double> v) => v;

        public override Vector<double> FromCanonicalVector(Vector<double> v) => v;

        public override Vector<double> ToEuclidean(Vector<double> conformal)
        {
            var dim = conformal.Count;
            var w = conformal[dim - 1] - conformal[dim - 2];
            return conformal.SubVector(0, dim - 2) / w;
        }

        public override CanonicalSubspace ToCanonicalBlade(object blade) => Blade(blade);

        public override Matrix<double> CanonicalSimilarityMatrix(object versor)
            => Versor(versor).GetSimilarityMatrix();


        // ---- Constructors
        public override object Point(Vector<double> x)
            => Space.Point(x);
        public override object IpnsHyperSphere(Vector<double> center, double squaredRadius)
            => Space.IpnsHyperSphere(center, squaredRadius);
        public override object IpnsHyperPlane(Vector<double> normal, double distance)
            => Space.IpnsHyperPlane(normal, distance);
        public override object OpnsDirection(EuclideanSubspace attitude)
            => Space.OpnsDirection(attitude);
        public override object IpnsDirection(EuclideanSubspace attitude)
            => Space.IpnsDirection(attitude);
        public override object OpnsFlat(Vector<double> center, EuclideanSubspace attitude)
            => Space.OpnsFlat(center, attitude);
        public override object IpnsFlat(Vector<double> center, EuclideanSubspace attitude)
            => Space.IpnsFlat(center, attitude);
        public override object IpnsFlatFromNormal(double signedDistance, EuclideanSubspace normal)
            => Space.IpnsFlat(signedDistance, normal);
        public override object OpnsTangent(Vector<double> center, EuclideanSubspace attitude)
            => Space.OpnsTangent(center, attitude);
        public override object IpnsTangent(Vector<double> center, EuclideanSubspace attitude)
            => Space.IpnsTangent(center, attitude);
        public override object OpnsRound(Vector<double> center, EuclideanSubspace attitude, double squaredRadius)
            => Space.OpnsRound(center, attitude, squaredRadius);
        public override object IpnsRound(Vector<double> center, EuclideanSubspace attitude, double squaredRadius)
            => Space.IpnsRound(center, attitude, squaredRadius);
        public override object OpnsFlatFromPoints(Vector<double>[] points)
            => Space.OpnsFlat(Space.EuclideanSpaceBase, points);
        public override object IpnsFlatFromPoints(Vector<double>[] points)
            => Space.IpnsFlat(Space.EuclideanSpaceBase, points);
        public override object OpnsRealRound(Vector<double>[] points)
            => Space.OpnsRealRound(Space.EuclideanSpaceBase, points);
        public override object OpnsImaginaryRound(Vector<double>[] points)
            => Space.OpnsImaginaryRound(Space.EuclideanSpaceBase, points);
        public override object IpnsRealRound(Vector<double>[] points)
            => Space.IpnsRealRound(Space.EuclideanSpaceBase, points);
        public override object IpnsImaginaryRound(Vector<double>[] points)
            => Space.IpnsImaginaryRound(Space.EuclideanSpaceBase, points);

        // ---- Blade algebra, classification, decoding
        public override object Dual(object blade)
            => Blade(blade).GaDual();
        public override object Times(object blade, double scalar)
            => Blade(blade).Times(scalar);
        public override Vector<double> BladeVector(object blade)
            => Blade(blade).ToVector();
        public override CGaBladeKind GetBladeKind(object blade)
            => Space.GetBladeKind(Blade(blade));
        public override bool IsOpnsFlat(object blade)
            => Space.IsOpnsFlat(Blade(blade));
        public override bool IsIpnsFlat(object blade)
            => Space.IsIpnsFlat(Blade(blade));
        public override Decoded DecodeOpns(object blade)
            => ToDecoded(Space.DecodeOpnsBlade(Blade(blade)));
        public override Decoded DecodeIpns(object blade)
            => ToDecoded(Space.DecodeIpnsBlade(Blade(blade)));
        public override double DecodeOpnsWeight(object blade)
            => Space.DecodeOpnsBladeWeight(Blade(blade));
        public override double DecodeIpnsWeight(object blade)
            => Space.DecodeIpnsBladeWeight(Blade(blade));
        public override object NormalizeOpns(object blade)
            => Space.NormalizeOpnsBlade(Blade(blade));
        public override object NormalizeIpns(object blade)
            => Space.NormalizeIpnsBlade(Blade(blade));

        // ---- Conversions
        public override object OpnsDirectionToFlat(object blade, Vector<double> center)
            => Space.OpnsDirectionToFlat(Blade(blade), center);
        public override object OpnsDirectionToTangent(object blade, Vector<double> center)
            => Space.OpnsDirectionToTangent(Blade(blade), center);
        public override object OpnsDirectionToRound(object blade, Vector<double> center, double squaredRadius)
            => Space.OpnsDirectionToRound(Blade(blade), center, squaredRadius);
        public override object OpnsFlatToDirection(object blade)
            => Space.OpnsFlatToDirection(Blade(blade));
        public override object OpnsFlatToTangent(object blade)
            => Space.OpnsFlatToTangent(Blade(blade));
        public override object OpnsFlatToRound(object blade, double squaredRadius)
            => Space.OpnsFlatToRound(Blade(blade), squaredRadius);
        public override object OpnsTangentToDirection(object blade)
            => Space.OpnsTangentToDirection(Blade(blade));
        public override object OpnsTangentToFlat(object blade)
            => Space.OpnsTangentToFlat(Blade(blade));
        public override object OpnsTangentToRound(object blade, double squaredRadius)
            => Space.OpnsTangentToRound(Blade(blade), squaredRadius);
        public override object OpnsRoundToDirection(object blade)
            => Space.OpnsRoundToDirection(Blade(blade));
        public override object OpnsRoundToFlat(object blade)
            => Space.OpnsRoundToFlat(Blade(blade));
        public override object OpnsRoundToTangent(object blade)
            => Space.OpnsRoundToTangent(Blade(blade));
        public override object IpnsDirectionToFlat(object blade, Vector<double> center)
            => Space.IpnsDirectionToFlat(Blade(blade), center);
        public override object IpnsDirectionToTangent(object blade, Vector<double> center)
            => Space.IpnsDirectionToTangent(Blade(blade), center);
        public override object IpnsDirectionToRound(object blade, Vector<double> center, double squaredRadius)
            => Space.IpnsDirectionToRound(Blade(blade), center, squaredRadius);
        public override object IpnsFlatToDirection(object blade)
            => Space.IpnsFlatToDirection(Blade(blade));
        public override object IpnsFlatToTangent(object blade)
            => Space.IpnsFlatToTangent(Blade(blade));
        public override object IpnsFlatToRound(object blade, double squaredRadius)
            => Space.IpnsFlatToRound(Blade(blade), squaredRadius);
        public override object IpnsTangentToDirection(object blade)
            => Space.IpnsTangentToDirection(Blade(blade));
        public override object IpnsTangentToFlat(object blade)
            => Space.IpnsTangentToFlat(Blade(blade));
        public override object IpnsTangentToRound(object blade, double squaredRadius)
            => Space.IpnsTangentToRound(Blade(blade), squaredRadius);
        public override object IpnsRoundToDirection(object blade)
            => Space.IpnsRoundToDirection(Blade(blade));
        public override object IpnsRoundToFlat(object blade)
            => Space.IpnsRoundToFlat(Blade(blade));
        public override object IpnsRoundToTangent(object blade)
            => Space.IpnsRoundToTangent(Blade(blade));

        // ---- Incidence and distances
        public override bool OpnsRoundContainsPoint(object blade, Vector<double> x)
            => Space.OpnsRoundContainsPoint(Blade(blade), x);
        public override bool OpnsFlatContainsPoint(object blade, Vector<double> x)
            => Space.OpnsFlatContainsPoint(Blade(blade), x);
        public override double OpnsRoundDistanceToPoint(object blade, Vector<double> x)
            => Space.OpnsRoundDistanceToPoint(Blade(blade), x);
        public override double OpnsFlatDistanceToPoint(object blade, Vector<double> x)
            => Space.OpnsFlatDistanceToPoint(Blade(blade), x);
        public override double OpnsTangentDistanceToPoint(object blade, Vector<double> x)
            => Space.OpnsTangentDistanceToPoint(Blade(blade), x);
        public override bool IpnsRoundContainsPoint(object blade, Vector<double> x)
            => Space.IpnsRoundContainsPoint(Blade(blade), x);
        public override bool IpnsFlatContainsPoint(object blade, Vector<double> x)
            => Space.IpnsFlatContainsPoint(Blade(blade), x);
        public override double IpnsRoundDistanceToPoint(object blade, Vector<double> x)
            => Space.IpnsRoundDistanceToPoint(Blade(blade), x);
        public override double IpnsFlatDistanceToPoint(object blade, Vector<double> x)
            => Space.IpnsFlatDistanceToPoint(Blade(blade), x);
        public override double IpnsTangentDistanceToPoint(object blade, Vector<double> x)
            => Space.IpnsTangentDistanceToPoint(Blade(blade), x);

        // ---- Versor constructors
        public override object Translation(Vector<double> translation)
            => Space.Translation(translation);
        public override object TranslationFromPoints(Vector<double> from, Vector<double> to)
            => Space.TranslationFromPoints(from, to);
        public override object Transversion(Vector<double> v)
            => Space.Transversion(v);
        public override object Scaling(double scale)
            => Space.Scaling(scale);
        public override object ScalingAbout(Vector<double> center, double scale)
            => Space.Scaling(center, scale);
        public override object Dilation(double scale, Vector<double> center)
            => Space.Dilation(scale, center);
        public override object Rotation(Vector<double> u, Vector<double> v, LinFloat64PolarAngle angle)
            => Space.EuclideanRotationFromPlaneAngle(u, v, angle);
        public override object RotationInPlane(EuclideanSubspace plane, LinFloat64PolarAngle angle)
            => Space.EuclideanRotationFromPlaneAngle(plane, angle);
        public override object RotationFromMatrix(Matrix<double> rotation)
            => Space.EuclideanRotation(rotation);
        public override object HyperPlaneReflection(Vector<double> normal, double distance)
            => Space.HyperPlaneReflection(normal, distance);
        public override object OriginHyperPlaneReflection(Vector<double> normal)
            => Space.OriginHyperPlaneReflection(normal);
        public override object PointReflection(Vector<double> center)
            => Space.PointReflection(center);
        public override object OriginReflection()
            => Space.OriginReflection();
        public override object SphericalInversion(Vector<double> center, double squaredRadius)
            => Space.SphericalInversion(center, squaredRadius);
        public override object Loxodromic(Vector<double> source, Vector<double> sink, double factor)
            => Space.LoxodromicTransformation(source, sink, factor);
        public override object LoxodromicScaleShift(Vector<double> direction, double distance, double scale)
            => Space.LoxodromicTransformation(direction, distance, scale);
        public override object ScaledRigidBodyMotion(double scale, Vector<double> translation, EuclideanSubspace plane, double pivotDistance, LinFloat64PolarAngle angle)
            => Space.ScaledRigidBodyMotion(scale, translation, plane, pivotDistance, angle);
        public override object CircularRotation(Vector<double> center, double radius, Vector<double> normal, LinFloat64PolarAngle angle)
            => Space.CircularRotation(center, radius, normal, angle);
        public override object CircularRotationFromPlane(Vector<double> sphereCenter, double sphereSquaredRadius, EuclideanSubspace planeBlade, double planeDistance, LinFloat64PolarAngle angle)
            => Space.CircularRotation(sphereCenter, sphereSquaredRadius, planeBlade, planeDistance, angle);
        public override object CircleReflection(Vector<double> center, double squaredRadius, EuclideanSubspace planeBlade, double planeDistance)
            => Space.CircleReflection(center, squaredRadius, planeBlade, planeDistance);
        public override object MusicalIsomorphism()
            => Space.MusicalIsomorphism();
        public override object EmbedEuclideanSimilitude(EuclideanSimilitude similitude)
            => Space.EuclideanSimilitude(similitude);
        public override object PGaGlideReflection(Vector<double> normal, double distance, Vector<double> translation)
            => Space.PGaGlideReflection(normal, distance, translation);
        public override object PGaMotorToAlignPlanes(Vector<double> normalA, double distanceA, Vector<double> normalB, double distanceB)
            => Space.PGaMotorToAlignPlanes(normalA, distanceA, normalB, distanceB);
        public override object PGaTranslationFromPoints(Vector<double> from, Vector<double> to)
            => Space.PGaTranslationFromPoints(from, to);
        public override object PGaRigidBodyMotion(Vector<double> translation, EuclideanSubspace plane, double pivotDistance, LinFloat64PolarAngle angle)
            => Space.PGaRigidBodyMotion(translation, plane, pivotDistance, angle);
        public override object Rotation2D(LinFloat64PolarAngle angle)
            => Space.EuclideanRotation2D(angle);
        public override object RotationAroundPoint2D(LinFloat64Vector2D point, LinFloat64PolarAngle angle)
            => Space.EuclideanRotationAroundPoint2D(point, angle);
        public override object Rotation3D(LinFloat64Vector3D axis, LinFloat64PolarAngle angle)
            => Space.EuclideanRotation3D(axis, angle);
        public override object RotationAroundAxis3D(LinFloat64Vector3D point, LinFloat64Vector3D axis, LinFloat64PolarAngle angle)
            => Space.EuclideanRotationAroundAxis3D(point, axis, angle);
        public override object ScrewMotion3D(LinFloat64Vector3D point, LinFloat64Vector3D axis, LinFloat64PolarAngle angle, double distance)
            => Space.ScrewMotion3D(point, axis, angle, distance);
        public override object PGaLineReflection3D(LinFloat64Vector3D point, LinFloat64Vector3D direction)
            => Space.PGaLineReflection3D(point, direction);

        // ---- Versor algebra
        public override object Compose(object outer, object inner)
            => Versor(outer).Compose(Versor(inner));
        public override object Inverse(object versor)
            => Versor(versor).GetInverse();
        public override int ReflectionCount(object versor)
            => Versor(versor).Count;
        public override double ScalingFactor(object versor)
            => Versor(versor).ScalingFactor;
        public override Vector<double> MapVector(object versor, Vector<double> x)
            => Versor(versor).MapVector(x);
        public override object MapSubspace(object versor, object blade)
            => Versor(versor).MapSubspace(Blade(blade));
        public override double InnerProduct(Vector<double> a, Vector<double> b)
            => Space.MinkowskiSpaceBase.InnerProduct(a, b);
    }

    /// <summary>
    /// Adapter for <see cref="WittCGaGeometricSpace"/>. Witt coordinates (a, b, x) = a·e_o − b·e_∞ + x map to canonical
    /// (x, e₊, e₋) = (x, −½a − b, ½a − b), an isometry between the two Minkowski metrics.
    /// </summary>
    private sealed class WittBackend : CGaBackend
    {
        private const int EuclideanOffset = 2;

        private readonly CanonicalQuadraticSpace _canonicalMinkowski;

        private readonly Matrix<double> _toCanonical;

        private readonly Matrix<double> _fromCanonical;

        public WittCGaGeometricSpace Space { get; }

        public override string Name => "Witt";

        public WittBackend(WittCGaGeometricSpace space, CanonicalQuadraticSpace canonicalMinkowski)
        {
            Space = space;
            _canonicalMinkowski = canonicalMinkowski;

            var dim = space.MinkowskiSpaceBase.Dimensions;
            _toCanonical = Matrix<double>.Build.Dense(dim, dim);
            _fromCanonical = Matrix<double>.Build.Dense(dim, dim);

            for (var j = 0; j < dim; j++)
            {
                var e = Vector<double>.Build.Dense(dim);
                e[j] = 1.0;
                _toCanonical.SetColumn(j, ToCanonicalVector(e));
                _fromCanonical.SetColumn(j, FromCanonicalVector(e));
            }
        }

        private static WittSubspace Blade(object blade) => (WittSubspace)blade;

        private static WittSimilitude Versor(object versor) => (WittSimilitude)versor;

        private static Decoded ToDecoded(WittCGaBladeComponents components)
            => new(components.Kind, components.GetVGaAttitude(), components.Center, components.SquaredRadius);

        public override Vector<double> ToCanonicalVector(Vector<double> v)
        {
            var n = v.Count - EuclideanOffset;
            var result = Vector<double>.Build.Dense(n + 2);

            for (var i = 0; i < n; i++)
                result[i] = v[EuclideanOffset + i];

            var a = v[0];
            var b = v[1];
            result[n] = -0.5 * a - b;
            result[n + 1] = 0.5 * a - b;

            return result;
        }

        public override Vector<double> FromCanonicalVector(Vector<double> v)
        {
            var n = v.Count - 2;
            var result = Vector<double>.Build.Dense(n + 2);

            var ePlus = v[n];
            var eMinus = v[n + 1];
            result[0] = eMinus - ePlus;
            result[1] = -0.5 * (ePlus + eMinus);

            for (var i = 0; i < n; i++)
                result[EuclideanOffset + i] = v[i];

            return result;
        }

        public override Vector<double> ToEuclidean(Vector<double> conformal)
            => conformal.SubVector(EuclideanOffset, conformal.Count - EuclideanOffset) / conformal[0];

        public override CanonicalSubspace ToCanonicalBlade(object blade)
        {
            var wittBlade = Blade(blade);
            return _canonicalMinkowski.Subspace(_toCanonical * wittBlade.BasisMatrix, wittBlade.Weight, assumeOrthonormal: false);
        }

        public override Matrix<double> CanonicalSimilarityMatrix(object versor)
            => _toCanonical * Versor(versor).GetSimilarityMatrix() * _fromCanonical;


        // ---- Constructors
        public override object Point(Vector<double> x)
            => Space.Point(x);
        public override object IpnsHyperSphere(Vector<double> center, double squaredRadius)
            => Space.IpnsHyperSphere(center, squaredRadius);
        public override object IpnsHyperPlane(Vector<double> normal, double distance)
            => Space.IpnsHyperPlane(normal, distance);
        public override object OpnsDirection(EuclideanSubspace attitude)
            => Space.OpnsDirection(attitude);
        public override object IpnsDirection(EuclideanSubspace attitude)
            => Space.IpnsDirection(attitude);
        public override object OpnsFlat(Vector<double> center, EuclideanSubspace attitude)
            => Space.OpnsFlat(center, attitude);
        public override object IpnsFlat(Vector<double> center, EuclideanSubspace attitude)
            => Space.IpnsFlat(center, attitude);
        public override object IpnsFlatFromNormal(double signedDistance, EuclideanSubspace normal)
            => Space.IpnsFlat(signedDistance, normal);
        public override object OpnsTangent(Vector<double> center, EuclideanSubspace attitude)
            => Space.OpnsTangent(center, attitude);
        public override object IpnsTangent(Vector<double> center, EuclideanSubspace attitude)
            => Space.IpnsTangent(center, attitude);
        public override object OpnsRound(Vector<double> center, EuclideanSubspace attitude, double squaredRadius)
            => Space.OpnsRound(center, attitude, squaredRadius);
        public override object IpnsRound(Vector<double> center, EuclideanSubspace attitude, double squaredRadius)
            => Space.IpnsRound(center, attitude, squaredRadius);
        public override object OpnsFlatFromPoints(Vector<double>[] points)
            => Space.OpnsFlat(Space.EuclideanSpaceBase, points);
        public override object IpnsFlatFromPoints(Vector<double>[] points)
            => Space.IpnsFlat(Space.EuclideanSpaceBase, points);
        public override object OpnsRealRound(Vector<double>[] points)
            => Space.OpnsRealRound(Space.EuclideanSpaceBase, points);
        public override object OpnsImaginaryRound(Vector<double>[] points)
            => Space.OpnsImaginaryRound(Space.EuclideanSpaceBase, points);
        public override object IpnsRealRound(Vector<double>[] points)
            => Space.IpnsRealRound(Space.EuclideanSpaceBase, points);
        public override object IpnsImaginaryRound(Vector<double>[] points)
            => Space.IpnsImaginaryRound(Space.EuclideanSpaceBase, points);

        // ---- Blade algebra, classification, decoding
        public override object Dual(object blade)
            => Blade(blade).GaDual();
        public override object Times(object blade, double scalar)
            => Blade(blade).Times(scalar);
        public override Vector<double> BladeVector(object blade)
            => Blade(blade).ToVector();
        public override CGaBladeKind GetBladeKind(object blade)
            => Space.GetBladeKind(Blade(blade));
        public override bool IsOpnsFlat(object blade)
            => Space.IsOpnsFlat(Blade(blade));
        public override bool IsIpnsFlat(object blade)
            => Space.IsIpnsFlat(Blade(blade));
        public override Decoded DecodeOpns(object blade)
            => ToDecoded(Space.DecodeOpnsBlade(Blade(blade)));
        public override Decoded DecodeIpns(object blade)
            => ToDecoded(Space.DecodeIpnsBlade(Blade(blade)));
        public override double DecodeOpnsWeight(object blade)
            => Space.DecodeOpnsBladeWeight(Blade(blade));
        public override double DecodeIpnsWeight(object blade)
            => Space.DecodeIpnsBladeWeight(Blade(blade));
        public override object NormalizeOpns(object blade)
            => Space.NormalizeOpnsBlade(Blade(blade));
        public override object NormalizeIpns(object blade)
            => Space.NormalizeIpnsBlade(Blade(blade));

        // ---- Conversions
        public override object OpnsDirectionToFlat(object blade, Vector<double> center)
            => Space.OpnsDirectionToFlat(Blade(blade), center);
        public override object OpnsDirectionToTangent(object blade, Vector<double> center)
            => Space.OpnsDirectionToTangent(Blade(blade), center);
        public override object OpnsDirectionToRound(object blade, Vector<double> center, double squaredRadius)
            => Space.OpnsDirectionToRound(Blade(blade), center, squaredRadius);
        public override object OpnsFlatToDirection(object blade)
            => Space.OpnsFlatToDirection(Blade(blade));
        public override object OpnsFlatToTangent(object blade)
            => Space.OpnsFlatToTangent(Blade(blade));
        public override object OpnsFlatToRound(object blade, double squaredRadius)
            => Space.OpnsFlatToRound(Blade(blade), squaredRadius);
        public override object OpnsTangentToDirection(object blade)
            => Space.OpnsTangentToDirection(Blade(blade));
        public override object OpnsTangentToFlat(object blade)
            => Space.OpnsTangentToFlat(Blade(blade));
        public override object OpnsTangentToRound(object blade, double squaredRadius)
            => Space.OpnsTangentToRound(Blade(blade), squaredRadius);
        public override object OpnsRoundToDirection(object blade)
            => Space.OpnsRoundToDirection(Blade(blade));
        public override object OpnsRoundToFlat(object blade)
            => Space.OpnsRoundToFlat(Blade(blade));
        public override object OpnsRoundToTangent(object blade)
            => Space.OpnsRoundToTangent(Blade(blade));
        public override object IpnsDirectionToFlat(object blade, Vector<double> center)
            => Space.IpnsDirectionToFlat(Blade(blade), center);
        public override object IpnsDirectionToTangent(object blade, Vector<double> center)
            => Space.IpnsDirectionToTangent(Blade(blade), center);
        public override object IpnsDirectionToRound(object blade, Vector<double> center, double squaredRadius)
            => Space.IpnsDirectionToRound(Blade(blade), center, squaredRadius);
        public override object IpnsFlatToDirection(object blade)
            => Space.IpnsFlatToDirection(Blade(blade));
        public override object IpnsFlatToTangent(object blade)
            => Space.IpnsFlatToTangent(Blade(blade));
        public override object IpnsFlatToRound(object blade, double squaredRadius)
            => Space.IpnsFlatToRound(Blade(blade), squaredRadius);
        public override object IpnsTangentToDirection(object blade)
            => Space.IpnsTangentToDirection(Blade(blade));
        public override object IpnsTangentToFlat(object blade)
            => Space.IpnsTangentToFlat(Blade(blade));
        public override object IpnsTangentToRound(object blade, double squaredRadius)
            => Space.IpnsTangentToRound(Blade(blade), squaredRadius);
        public override object IpnsRoundToDirection(object blade)
            => Space.IpnsRoundToDirection(Blade(blade));
        public override object IpnsRoundToFlat(object blade)
            => Space.IpnsRoundToFlat(Blade(blade));
        public override object IpnsRoundToTangent(object blade)
            => Space.IpnsRoundToTangent(Blade(blade));

        // ---- Incidence and distances
        public override bool OpnsRoundContainsPoint(object blade, Vector<double> x)
            => Space.OpnsRoundContainsPoint(Blade(blade), x);
        public override bool OpnsFlatContainsPoint(object blade, Vector<double> x)
            => Space.OpnsFlatContainsPoint(Blade(blade), x);
        public override double OpnsRoundDistanceToPoint(object blade, Vector<double> x)
            => Space.OpnsRoundDistanceToPoint(Blade(blade), x);
        public override double OpnsFlatDistanceToPoint(object blade, Vector<double> x)
            => Space.OpnsFlatDistanceToPoint(Blade(blade), x);
        public override double OpnsTangentDistanceToPoint(object blade, Vector<double> x)
            => Space.OpnsTangentDistanceToPoint(Blade(blade), x);
        public override bool IpnsRoundContainsPoint(object blade, Vector<double> x)
            => Space.IpnsRoundContainsPoint(Blade(blade), x);
        public override bool IpnsFlatContainsPoint(object blade, Vector<double> x)
            => Space.IpnsFlatContainsPoint(Blade(blade), x);
        public override double IpnsRoundDistanceToPoint(object blade, Vector<double> x)
            => Space.IpnsRoundDistanceToPoint(Blade(blade), x);
        public override double IpnsFlatDistanceToPoint(object blade, Vector<double> x)
            => Space.IpnsFlatDistanceToPoint(Blade(blade), x);
        public override double IpnsTangentDistanceToPoint(object blade, Vector<double> x)
            => Space.IpnsTangentDistanceToPoint(Blade(blade), x);

        // ---- Versor constructors
        public override object Translation(Vector<double> translation)
            => Space.Translation(translation);
        public override object TranslationFromPoints(Vector<double> from, Vector<double> to)
            => Space.TranslationFromPoints(from, to);
        public override object Transversion(Vector<double> v)
            => Space.Transversion(v);
        public override object Scaling(double scale)
            => Space.Scaling(scale);
        public override object ScalingAbout(Vector<double> center, double scale)
            => Space.Scaling(center, scale);
        public override object Dilation(double scale, Vector<double> center)
            => Space.Dilation(scale, center);
        public override object Rotation(Vector<double> u, Vector<double> v, LinFloat64PolarAngle angle)
            => Space.EuclideanRotationFromPlaneAngle(u, v, angle);
        public override object RotationInPlane(EuclideanSubspace plane, LinFloat64PolarAngle angle)
            => Space.EuclideanRotationFromPlaneAngle(plane, angle);
        public override object RotationFromMatrix(Matrix<double> rotation)
            => Space.EuclideanRotation(rotation);
        public override object HyperPlaneReflection(Vector<double> normal, double distance)
            => Space.HyperPlaneReflection(normal, distance);
        public override object OriginHyperPlaneReflection(Vector<double> normal)
            => Space.OriginHyperPlaneReflection(normal);
        public override object PointReflection(Vector<double> center)
            => Space.PointReflection(center);
        public override object OriginReflection()
            => Space.OriginReflection();
        public override object SphericalInversion(Vector<double> center, double squaredRadius)
            => Space.SphericalInversion(center, squaredRadius);
        public override object Loxodromic(Vector<double> source, Vector<double> sink, double factor)
            => Space.LoxodromicTransformation(source, sink, factor);
        public override object LoxodromicScaleShift(Vector<double> direction, double distance, double scale)
            => Space.LoxodromicTransformation(direction, distance, scale);
        public override object ScaledRigidBodyMotion(double scale, Vector<double> translation, EuclideanSubspace plane, double pivotDistance, LinFloat64PolarAngle angle)
            => Space.ScaledRigidBodyMotion(scale, translation, plane, pivotDistance, angle);
        public override object CircularRotation(Vector<double> center, double radius, Vector<double> normal, LinFloat64PolarAngle angle)
            => Space.CircularRotation(center, radius, normal, angle);
        public override object CircularRotationFromPlane(Vector<double> sphereCenter, double sphereSquaredRadius, EuclideanSubspace planeBlade, double planeDistance, LinFloat64PolarAngle angle)
            => Space.CircularRotation(sphereCenter, sphereSquaredRadius, planeBlade, planeDistance, angle);
        public override object CircleReflection(Vector<double> center, double squaredRadius, EuclideanSubspace planeBlade, double planeDistance)
            => Space.CircleReflection(center, squaredRadius, planeBlade, planeDistance);
        public override object MusicalIsomorphism()
            => Space.MusicalIsomorphism();
        public override object EmbedEuclideanSimilitude(EuclideanSimilitude similitude)
            => Space.EuclideanSimilitude(similitude);
        public override object PGaGlideReflection(Vector<double> normal, double distance, Vector<double> translation)
            => Space.PGaGlideReflection(normal, distance, translation);
        public override object PGaMotorToAlignPlanes(Vector<double> normalA, double distanceA, Vector<double> normalB, double distanceB)
            => Space.PGaMotorToAlignPlanes(normalA, distanceA, normalB, distanceB);
        public override object PGaTranslationFromPoints(Vector<double> from, Vector<double> to)
            => Space.PGaTranslationFromPoints(from, to);
        public override object PGaRigidBodyMotion(Vector<double> translation, EuclideanSubspace plane, double pivotDistance, LinFloat64PolarAngle angle)
            => Space.PGaRigidBodyMotion(translation, plane, pivotDistance, angle);
        public override object Rotation2D(LinFloat64PolarAngle angle)
            => Space.EuclideanRotation2D(angle);
        public override object RotationAroundPoint2D(LinFloat64Vector2D point, LinFloat64PolarAngle angle)
            => Space.EuclideanRotationAroundPoint2D(point, angle);
        public override object Rotation3D(LinFloat64Vector3D axis, LinFloat64PolarAngle angle)
            => Space.EuclideanRotation3D(axis, angle);
        public override object RotationAroundAxis3D(LinFloat64Vector3D point, LinFloat64Vector3D axis, LinFloat64PolarAngle angle)
            => Space.EuclideanRotationAroundAxis3D(point, axis, angle);
        public override object ScrewMotion3D(LinFloat64Vector3D point, LinFloat64Vector3D axis, LinFloat64PolarAngle angle, double distance)
            => Space.ScrewMotion3D(point, axis, angle, distance);
        public override object PGaLineReflection3D(LinFloat64Vector3D point, LinFloat64Vector3D direction)
            => Space.PGaLineReflection3D(point, direction);

        // ---- Versor algebra
        public override object Compose(object outer, object inner)
            => Versor(outer).Compose(Versor(inner));
        public override object Inverse(object versor)
            => Versor(versor).GetInverse();
        public override int ReflectionCount(object versor)
            => Versor(versor).Count;
        public override double ScalingFactor(object versor)
            => Versor(versor).ScalingFactor;
        public override Vector<double> MapVector(object versor, Vector<double> x)
            => Versor(versor).MapVector(x);
        public override object MapSubspace(object versor, object blade)
            => Versor(versor).MapSubspace(Blade(blade));
        public override double InnerProduct(Vector<double> a, Vector<double> b)
            => Space.MinkowskiSpaceBase.InnerProduct(a, b);
    }
}
