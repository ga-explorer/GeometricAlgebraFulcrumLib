using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Subspaces;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator
public class WittSubspaceAccuracyEvaluator(WittQuadraticSpace space,
    string spaceName,
    int trials = 1000,
    int seed = 42)
{
    /// <summary>Independent reference metric (not read back from the space under test).</summary>
    private ReferenceMetricContext Reference
        => field ??= ReferenceMetricContext.FromWitt(Space.PositiveDimensions, Space.NegativeDimensions);

    private QuadraticSubspaceAccuracyEvaluator<WittQuadraticSpace, WittSubspace, WittBivector, WittSimilitude> Suite
        => field ??= new QuadraticSubspaceAccuracyEvaluator<WittQuadraticSpace, WittSubspace, WittBivector, WittSimilitude>(Space, Reference, _random, Trials, PrintResults);


    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: WittSubspace [{SpaceName}] (dim={Dimensions}, p={Space.PositiveDimensions}, q={Space.NegativeDimensions}) over {Trials} trials ---");

        // Structural and API checks kept from the original evaluator
        RunConstructorBenchmark();
        RunConstructorAssumeOrthonormalBenchmark();
        RunScalarSubspaceBenchmark();
        RunVectorSubspaceBenchmark();
        RunZeroVectorBenchmark();
        RunGradeQueriesBenchmark();
        RunDualSubspaceDimensionsBenchmark();
        RunSetWeightBenchmark();
        RunNegativeBenchmark();
        RunTimesDivideBenchmark();
        RunLocalWorldCoordinateRoundtripBenchmark();
        RunToWorldCoordinatesInSubspaceBenchmark();
        RunOperatorsMatchMethodsBenchmark();
        RunOperatorsUnaryPlusBenchmark();
        RunGetBivectorMatrixSkewBenchmark();
        RunToGaTextBenchmark();
        RunPseudoscalarBenchmark();
        RunToVectorBenchmark();
        RunSpanningVectorsBenchmark();
        RunEnumerationBenchmark();
        RunEuclideanHyperplaneNormalBenchmark();
        RunSetSpaceBenchmark();
        RunFilterBasisVectorsBenchmark();
        RunBasisVectorsAsSubspacesBenchmark();

        // Reference-based geometric / algebraic / numerical checks (shared)
        Suite.RunAll();

        // Representation-specific checks
        RunWittNullPairStructureBenchmark();
    }


    // =================================================================================================
    //  Witt-specific
    // =================================================================================================

    /// <summary>
    /// Coordinate structure of the Witt metric (exact entries): r = NullPairCount = min(p, q) null pairs on axes (2i, 2i+1),
    /// then a tail of |p − q| axes of sign TailSign = (p ≥ q ? +1 : −1). For i &lt; r: e_(2i) and e_(2i+1) are null with
    /// MagnitudeSquared exactly 0, ⟨e_(2i) ± e_(2i+1)⟩² = ±2, span(e_(2i), e_(2i+1)) is not null with Squared = +1; every tail
    /// axis has MagnitudeSquared = TailSign. Error = wrong decisions + |value errors|. Replaces
    /// RunWittNullPairMagnitudeBenchmark, which looped over q pairs (wrong for q &gt; p) and only tested e_(2i).
    /// </summary>
    public void RunWittNullPairStructureBenchmark()
    {
        var stats = new DataStatistics(1);
        var err = 0.0;

        try
        {
            var p = Space.PositiveDimensions;
            var q = Space.NegativeDimensions;
            var r = Space.NullPairCount;

            err += r == Math.Min(p, q) ? 0.0 : 1.0;
            err += Space.TailDimensions == Math.Abs(p - q) ? 0.0 : 1.0;
            err += Space.TailSign == (p >= q ? 1.0 : -1.0) ? 0.0 : 1.0;

            for (var i = 0; i < r; i++)
            {
                var a = Space.BasisVector(2 * i);
                var b = Space.BasisVector(2 * i + 1);

                foreach (var e in new[] { a, b })
                {
                    var line = Space.Vector(e);
                    err += line.IsNull() ? 0.0 : 1.0;
                    err += Math.Abs(line.MagnitudeSquared());
                }

                err += Math.Abs(Space.Vector(a + b).MagnitudeSquared() - 2.0);
                err += Math.Abs(Space.Vector(a - b).MagnitudeSquared() + 2.0);

                var plane = Space.BasisSubspace(2 * i, 2 * i + 1);
                err += plane.IsNull() ? 1.0 : 0.0;
                err += Math.Abs(plane.Squared() - 1.0);
            }

            for (var j = 2 * r; j < Dimensions; j++)
            {
                var axis = Space.BasisSubspace(j);
                err += axis.IsNull() ? 1.0 : 0.0;
                err += Math.Abs(axis.MagnitudeSquared() - Space.TailSign);
            }
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            err += 10.0;
        }

        stats.Add(err);
        PrintResults("Witt null-pair / tail structure (r = min(p, q), TailSign)", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    // Adds the signatures the old catalogue never contained: p < q (negative tail: Lorentzian ordering), p = 0
    // (anti-Euclidean, metric −I), p = q (split: no tail), and (2, n − 2).
    private static List<(string name, WittQuadraticSpace space)> GetSpaces(int minDim, int maxDim)
    {
        var configs = new List<(string, WittQuadraticSpace)>();

        for (var n = Math.Max(2, minDim); n <= maxDim; n++)
            configs.Add(("Euclidean", WittQuadraticSpace.Euclidean(n)));

        for (var n = Math.Max(2, minDim); n <= maxDim; n++)
            configs.Add(($"AntiEuclidean Witt(0,{n})", WittQuadraticSpace.Witt(0, n)));

        for (var n = Math.Max(2, minDim); n <= maxDim; n++)
            configs.Add(("Minkowski", WittQuadraticSpace.Minkowski(n)));

        for (var n = Math.Max(3, minDim); n <= maxDim; n++)
            configs.Add(($"Lorentzian Witt(1,{n - 1})", WittQuadraticSpace.Witt(1, n - 1)));

        for (var n = Math.Max(2, minDim); n <= maxDim; n++)
            if (n % 2 == 0)
                configs.Add(($"Split Witt({n / 2},{n / 2})", WittQuadraticSpace.Witt(n / 2, n / 2)));

        for (var n = Math.Max(5, minDim); n <= maxDim; n++)
        {
            configs.Add(($"Witt({n - 2},2)", WittQuadraticSpace.Witt(n - 2, 2)));
            configs.Add(($"Witt(2,{n - 2})", WittQuadraticSpace.Witt(2, n - 2)));
        }

        for (var n = Math.Max(7, minDim); n <= maxDim; n++)
            configs.Add(($"Witt({n - 3},3)", WittQuadraticSpace.Witt(n - 3, 3)));

        return configs;
    }

    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 12)
    {
        foreach (var (name, s) in GetSpaces(minDimensions, maxDimensions))
            new WittSubspaceAccuracyEvaluator(s, name, trials, seed).RunFullBenchmark();
    }

    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
        foreach (var (name, s) in GetSpaces(n, n))
            new WittSubspaceAccuracyEvaluator(s, name, trials, seed).RunFullBenchmark();
    }


    private readonly Random _random = new(seed + space.Dimensions);

    public WittQuadraticSpace Space { get; } = space;
    
    public string SpaceName { get; } = spaceName;
    
    public int Dimensions { get; } = space.Dimensions;
    
    public int Trials { get; } = trials;
    
    public double DisplayTolerance { get; set; } = 1e-6;


    // ---------------------------------------------------------------------
    // 1. Construction
    // ---------------------------------------------------------------------
    public void RunConstructorBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 3);
        for (var trial = 0; trial < Trials; trial++)
        {
            var m = MathNetNumericsRandomMatrixUtils.GetMathNetRealDenseMatrix(_random, Dimensions, k);
            var sub = Space.Subspace(m, 2.0);
            double err = (sub.IsValid() ? 0.0 : 1.0);
            if (sub.SubspaceDimensions != k) err += 1.0;
            if (sub.SpaceDimensions != Dimensions) err += 1.0;
            if (double.IsNaN(sub.Weight) || double.IsInfinity(sub.Weight)) err += 1.0;
            err += (sub.BasisMatrix.TransposeThisAndMultiply(sub.BasisMatrix)
                    - DenseMatrix.CreateIdentity(k)).FrobeniusNorm();
            stats.Add(err);
        }
        PrintResults("Constructor (QᵀQ = I)", stats);
    }

    public void RunConstructorAssumeOrthonormalBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 2);
        for (var trial = 0; trial < Trials; trial++)
        {
            var m = MathNetNumericsRandomMatrixUtils.GetMathNetRealDenseMatrix(_random, Dimensions, k);
            var q = m.QR().Q.SubMatrix(0, Dimensions, 0, k);
            var w = 1.0 + 3.0 * _random.NextDouble();
            var sub = Space.Subspace(q, w, true);
            stats.Add(Math.Abs(sub.Weight - w) + (sub.IsValid() ? 0.0 : 1.0));
        }
        PrintResults("Constructor With AssumeOrthonormal", stats);
    }

    public void RunScalarSubspaceBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var w = 1.0 + 5.0 * _random.NextDouble();
            var s = Space.Scalar(w);
            double err = 0.0;
            if (s.SubspaceDimensions != 0) err += 1.0;
            if (s.SpaceDimensions != Dimensions) err += 1.0;
            if (!s.IsScalar()) err += 1.0;
            err += Math.Abs(s.Weight - w);
            stats.Add(err);
        }
        PrintResults("Scalar Subspace", stats);
    }

    public void RunVectorSubspaceBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var v = MathNetNumericsRandomMatrixUtils.GetMathNetRealVector(_random, Dimensions);
            var w = 1.0 + 2.0 * _random.NextDouble();
            var sub = Space.Vector(v, w);
            double err = 0.0;
            if (sub.SubspaceDimensions != 1) err += 1.0;
            if (!sub.IsVector()) err += 1.0;
            err += Math.Abs(sub.Weight - w * v.L2Norm());
            err += Math.Abs(sub.BasisMatrix.Column(0).L2Norm() - 1.0);
            stats.Add(err);
        }
        PrintResults("Vector Subspace", stats);
    }

    public void RunZeroVectorBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.Vector(DenseVector.Build.Dense(Dimensions, 0.0));
            stats.Add(Math.Abs((double)sub.Weight));
        }
        PrintResults("Zero Vector Subspace", stats);
    }


    // ---------------------------------------------------------------------
    // 2. Grade
    // ---------------------------------------------------------------------
    public void RunGradeQueriesBenchmark()
    {
        var stats = new DataStatistics(1);
        double err = 0.0;
        var scalar = Space.Scalar();
        if (!scalar.IsScalar() || scalar.IsVector() || scalar.Grade != 0) err += 1.0;
        if (Dimensions >= 1)
        {
            var v = Space.BasisSubspace(0);
            if (!v.IsVector() || v.IsScalar() || v.IsBivector() || v.Grade != 1) err += 1.0;
        }
        if (Dimensions >= 2)
        {
            var b = Space.BasisSubspace(0, 1);
            if (!b.IsBivector() || b.IsVector() || b.Grade != 2) err += 1.0;
        }
        if (Dimensions >= 3)
        {
            var t = Space.BasisSubspace(0, 1, 2);
            if (!t.IsTrivector() || t.Grade != 3) err += 1.0;
        }
        stats.Add(err);
        PrintResults("Grade Queries", stats);
    }

    public void RunDualSubspaceDimensionsBenchmark()
    {
        var stats = new DataStatistics(1);
        var k = Math.Min((int)Dimensions, 3);
        var sub = Space.BasisSubspace(Enumerable.Range(0, k).ToArray());
        stats.Add(Math.Abs(sub.DualSubspaceDimensions - (Dimensions - k)));
        PrintResults("DualSubspaceDimensions", stats);
    }


    // ---------------------------------------------------------------------
    // 3. Weight and magnitude
    // ---------------------------------------------------------------------
    public void RunSetWeightBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 2);
        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var w = 1.0 + 10.0 * _random.NextDouble();
            var m = sub.WithWeight(w);
            double err = Math.Abs(m.Weight - w) + (m.IsSameSpan(sub) ? 0.0 : 1.0);
            stats.Add(err);
        }
        PrintResults("WithWeight", stats);
    }

    public void RunNegativeBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 2);
        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var neg = sub.Negative();
            double err = Math.Abs((double)(neg.Weight + sub.Weight));
            if (!neg.IsSameSpan(sub)) err += 1.0;
            if (!neg.IsNegativeSubspace(sub)) err += 1.0;
            stats.Add(err);
        }
        PrintResults("Negative", stats);
    }

    public void RunTimesDivideBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 2);
        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var s = 0.5 + 3.0 * _random.NextDouble();
            double err = Math.Abs(sub.Times(s).Weight - sub.Weight * s);
            err += Math.Abs(sub.Divide(s).Weight - sub.Weight / s);
            stats.Add(err);
        }
        PrintResults("Times/Divide", stats);
    }


    // ---------------------------------------------------------------------
    // 4. Span / relative scale
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 5. Metric Gram
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 6. Projection / reflection of vectors
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 7. Subspace projection / reflection / rejection
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 8. GA operations
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 9. Inner product / contractions
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 10. Complement / duality
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 11. Coordinates
    // ---------------------------------------------------------------------
    public void RunLocalWorldCoordinateRoundtripBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 3);
        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var local = MathNetNumericsRandomMatrixUtils.GetMathNetRealVector(_random, k);
            var world = sub.ToWorldCoordinates(local);
            stats.Add((sub.ToLocalCoordinates(world) - local).L2Norm());
        }
        PrintResults("Local ↔ World Roundtrip", stats);
    }

    public void RunToWorldCoordinatesInSubspaceBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 3);
        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var world = sub.ToWorldCoordinates(MathNetNumericsRandomMatrixUtils.GetMathNetRealVector(_random, k));
            stats.Add(sub.ContainsVector(world) ? 0.0 : 1.0);
        }
        PrintResults("ToWorldCoordinates ∈ Subspace", stats);
    }


    // ---------------------------------------------------------------------
    // 12. Reciprocal
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 13. Distances and angles
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 14. Set operations
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 15. Addition / subtraction
    // ---------------------------------------------------------------------


    public void RunOperatorsMatchMethodsBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 2);
        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var s = 0.5 + 3.0 * _random.NextDouble();
            double err = Math.Abs((double)((-sub).Weight - sub.Negative().Weight));
            err += Math.Abs((double)((sub * s).Weight - sub.Times(s).Weight));
            err += Math.Abs((double)((sub / s).Weight - sub.Divide(s).Weight));
            stats.Add(err);
        }
        PrintResults("Operators vs methods", stats);
    }

    public void RunOperatorsUnaryPlusBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 2);
        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var plus = +sub;
            double err = plus.IsSameSpan(sub) ? 0.0 : 1.0;
            err += Math.Abs((double)(plus.Weight - sub.Weight));
            stats.Add(err);
        }
        PrintResults("Unary Plus", stats);
    }


    // ---------------------------------------------------------------------
    // 16-17. Factorization / inverse projection
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 18-20. MapUsing / Slerp / Karcher
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 21-22. Contains / orthogonality
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 23-25. ZeroOut / bivector matrix / plücker
    // ---------------------------------------------------------------------

    public void RunGetBivectorMatrixSkewBenchmark()
    {
        if (Dimensions < 2) return;
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var m = Space.RandomBivectorSubspace(_random).GetBivectorMatrix();
            double err = (m + m.Transpose()).FrobeniusNorm();
            try { _ = Space.BasisSubspace(0).GetBivectorMatrix(); err += 1.0; }
            catch (InvalidOperationException) { }
            stats.Add(err);
        }
        PrintResults("GetBivectorMatrix Skew", stats);
    }


    // ---------------------------------------------------------------------
    // 26-30. Export / pseudoscalar / tovector / spanning / variance
    // ---------------------------------------------------------------------
    public void RunToGaTextBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 2);
        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            double err = 0.0;
            try { if (string.IsNullOrEmpty(sub.ToGaText())) err += 1.0; } catch { err += 1.0; }
            try { if (string.IsNullOrEmpty(sub.ToGaLaTeX())) err += 1.0; } catch { err += 1.0; }
            try { if (Space.ScalarZero().ToGaText() != "0") err += 1.0; } catch { err += 1.0; }
            stats.Add(err);
        }
        PrintResults("ToGaText / ToGaLaTeX", stats);
    }

    public void RunPseudoscalarBenchmark()
    {
        if (Space.IsDegenerate) return;
        var stats = new DataStatistics(1);
        double err = 0.0;
        var o = Space.Pseudoscalar().PseudoscalarOrientation();
        if (o != IntegerSign.Positive && o != IntegerSign.Negative && o != IntegerSign.Zero) err += 1.0;
        var f = Space.Pseudoscalar(2.0).PseudoscalarScalingFactor();
        if (double.IsNaN(f) || Math.Abs((double)f) < 1e-300) err += 1.0;
        stats.Add(err);
        PrintResults("Pseudoscalar", stats);
    }

    public void RunToVectorBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var v = MathNetNumericsRandomMatrixUtils.GetMathNetRealVector(_random, Dimensions);
            var sub = Space.Vector(v, 2.0);
            double err = (sub.ToVector() - v * 2.0).L2Norm();
            var arr = sub.ToVectorAsArray1D();
            var vec = sub.ToVector();
            for (var i = 0; i < Dimensions; i++)
                err += Math.Abs((double)(arr[i] - vec[i]));

            if (Dimensions >= 2)
            {
                try { _ = Space.BasisSubspace(0, 1).ToVector(); err += 1.0; }
                catch (InvalidOperationException) { }
            }
            stats.Add(err);
        }
        PrintResults("ToVector", stats);
    }

    public void RunSpanningVectorsBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 3);
        if (k == 0) return;
        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var span = Enumerable.ToList<Vector<double>>(sub.SpanningVectors());
            double err = Math.Abs(span.Count - k);
            if (k > 0)
            {
                var rec = Space.Subspace(DenseMatrix.Build.DenseOfColumnVectors(span));
                if (!rec.IsSameSpan(sub)) err += 1.0;
            }
            stats.Add(err);
        }
        PrintResults("SpanningVectors Reconstruction", stats);
    }


    // ---------------------------------------------------------------------
    // 31-40. Remaining
    // ---------------------------------------------------------------------

    public void RunEnumerationBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 3);
        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            double err = Math.Abs(sub.Count - k);
            for (var i = 0; i < k; i++)
                err += (sub[i] - sub.BasisMatrix.Column(i)).L2Norm();
            stats.Add(err);
        }
        PrintResults("IReadOnlyList Enumeration", stats);
    }


    public void RunEuclideanHyperplaneNormalBenchmark()
    {
        if (Dimensions < 2) return;
        var stats = new DataStatistics(1);
        var indices = Enumerable.Range(0, Dimensions - 1).ToArray();
        var hyper = Space.BasisSubspace(indices);
        var n = hyper.GetEuclideanOrientedHyperplaneNormal();
        double err = 0.0;
        for (var c = 0; c < hyper.SubspaceDimensions; c++)
            err += Math.Abs((double)n.DotProduct(hyper.BasisMatrix.Column(c)));

        if (Dimensions >= 3)
        {
            try { _ = Space.BasisSubspace(0).GetEuclideanOrientedHyperplaneNormal(); err += 1.0; }
            catch (InvalidOperationException) { }
        }
        stats.Add(err);
        PrintResults("Euclidean Hyperplane Normal", stats);
    }


    public void RunSetSpaceBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 2);
        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var moved = sub.SetSpace(WittQuadraticSpace.Euclidean(Dimensions));
            double err = Math.Abs((int)(moved.SubspaceDimensions - sub.SubspaceDimensions));
            err += Math.Abs((int)(moved.SpaceDimensions - sub.SpaceDimensions));
            stats.Add(err);
        }
        PrintResults("SetSpace", stats);
    }

    public void RunFilterBasisVectorsBenchmark()
    {
        if (Dimensions < 3) return;
        var stats = new DataStatistics(1);
        var filtered = Space.BasisSubspace(0, 1, 2)
            .FilterBasisVectors(v => v.DotProduct(Space.BasisVector(0)) > 0.5);
        stats.Add(filtered.SubspaceDimensions <= 3 ? 0.0 : 1.0);
        PrintResults("FilterBasisVectors", stats);
    }

    public void RunBasisVectorsAsSubspacesBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 3);
        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var basis = Enumerable.ToList<WittSubspace>(sub.BasisVectorsAsSubspaces());
            double err = Math.Abs(basis.Count - k);
            foreach (var bs in basis) if (!bs.IsVector()) err += 1.0;
            var span = Enumerable.ToList<WittSubspace>(sub.SpanningVectorsAsSubspaces());
            err += Math.Abs(span.Count - k);
            stats.Add(err);
        }
        PrintResults("Basis/Spanning Vectors as Subspaces", stats);
    }


    // ---------------------------------------------------------------------
    // 41-43. Metric-specific
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // Factory + reporting
    // ---------------------------------------------------------------------

    private void PrintResults(string testName, DataStatistics stats)
    {
        if (stats.GetMax().IsNearZero(DisplayTolerance)) return;

        Console.WriteLine($"\n[{SpaceName}] Dimension: {Dimensions}, [{testName}]");
        Console.WriteLine($"{"Minimum Error",-15}: {stats.GetMin(),12:E5}");
        Console.WriteLine($"{" Median Error",-15}: {stats.GetMedian(),12:E5}");
        Console.WriteLine($"{"Maximum Error",-15}: {stats.GetMax(),12:E5}");
        Console.WriteLine($"{"Modified Z-Score Outlier Ratio",-15}: {stats.GetModifiedZScoreOutlierRatio(),12:E5}");
        Console.WriteLine();
    }
}
