using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Similitudes;

using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

// ReSharper disable InconsistentNaming
public class WittSimilitudeAccuracyEvaluator(WittQuadraticSpace space,
    string spaceName,
    int trials = 1000,
    int seed = 42)
{
    /// <summary>Independent reference metric (not read back from the space under test).</summary>
    private ReferenceMetricContext Reference
        => field ??= ReferenceMetricContext.FromWitt(Space.PositiveDimensions, Space.NegativeDimensions);

    private QuadraticSimilitudeAccuracyEvaluator<WittQuadraticSpace, WittSubspace, WittBivector, WittSimilitude> Suite
        => field ??= new QuadraticSimilitudeAccuracyEvaluator<WittQuadraticSpace, WittSubspace, WittBivector, WittSimilitude>(Space, Reference, _random, Trials, PrintResults);


    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: WittSimilitude [{SpaceName}] (dim={Dimensions}, p={Space.PositiveDimensions}, q={Space.NegativeDimensions}) over {Trials} trials ---");

        // Checks kept from the original evaluator
        RunBasicPropertiesBenchmark();
        RunMapSubspaceZeroGradeBenchmark();
        RunOperatorsComposeBenchmark();
        RunTolerancesValidBenchmark();

        // Reference-based geometric / algebraic / numerical checks (shared)
        Suite.RunAll();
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
            new WittSimilitudeAccuracyEvaluator(s, name, trials, seed).RunFullBenchmark();
    }

    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
        foreach (var (name, s) in GetSpaces(n, n))
            new WittSimilitudeAccuracyEvaluator(s, name, trials, seed).RunFullBenchmark();
    }


    private readonly Random _random = new(seed + space.Dimensions);

    public WittQuadraticSpace Space { get; } = space;
    public string SpaceName { get; } = spaceName;
    public int Dimensions { get; } = space.Dimensions;
    public int Trials { get; } = trials;
    public double DisplayTolerance { get; set; } = 1e-7;


// ---------------------------------------------------------------------
    // Helpers (NEW)
    // ---------------------------------------------------------------------

    /// <summary>‖H‖₂ of the metric reflection H = I − 2·n·(Mn)ᵀ/⟨n,n⟩ (1 for a Euclidean metric).</summary>
    private double ReflectionNorm(RealVector normal)
    {
        var normSq = Space.InnerProduct(normal, normal);
        var reflection = DenseMatrix.CreateIdentity(Dimensions)
                         - (2.0 / normSq) * normal.OuterProduct(Space.GetMetricWeightedVector(normal));

        return reflection.L2Norm();
    }

    /// <summary>
    /// Π‖H_i‖₂ over the reflections of a similitude, without the scaling factor. The versor kernel applies
    /// the reflections one at a time, so its rounding error grows with this product, not with ‖R‖.
    /// </summary>
    private double IsometryChainNorm(WittSimilitude sim)
    {
        var chain = 1.0;
        for (var i = 0; i < sim.Count; i++)
            chain *= ReflectionNorm(sim.GetReflectionVector(i));

        return chain;
    }

    /// <summary>
    /// A rotor (identity component, s = 1) with 2m independently drawn normals, |⟨n,n⟩| ≥ ¼‖n‖² (so
    /// ‖H‖₂ ≤ 9), and an even number of negative-norm normals. Unlike Space.RandomSimilitude, whose
    /// normals are mutually metric-orthogonal (so R² = I and every even product has the eigenvalue −1),
    /// the result is a generic element of the identity component.
    /// </summary>
    private WittSimilitude? RandomWellConditionedRotor()
    {
        var pairs = 1 + _random.Next(0, Math.Max(1, Dimensions / 2));
        var k = 2 * pairs;

        for (var attempt = 0; attempt < 100; attempt++)
        {
            var normals = new DenseMatrix(Dimensions, k);
            var negativeCount = 0;
            var valid = true;

            for (var c = 0; c < k && valid; c++)
            {
                valid = false;
                for (var draw = 0; draw < 1000; draw++)
                {
                    var v = MathNetNumericsRandomMatrixUtils.GetMathNetRealVector(_random, Dimensions);
                    var euclideanSq = v.DotProduct(v);
                    var normSq = Space.NormSquared(v);

                    if (!(euclideanSq > 0.0) || !(Math.Abs((double)normSq) >= 0.25 * euclideanSq))
                        continue;

                    if (normSq < 0.0) negativeCount++;
                    normals.SetColumn(c, v / Math.Sqrt(Math.Abs((double)normSq)));
                    valid = true;
                    break;
                }
            }

            if (valid && negativeCount % 2 == 0)
                return Space.Similitude(normals, 1.0);
        }

        return null;
    }


    // ---------------------------------------------------------------------
    // 10. Conjugation (REPLACE)
    // ---------------------------------------------------------------------

    // The error was absolute. A·B·A⁻¹ is applied as up to 2·|A| + |B| reflections, each one rounded, so
    // the error grows like (Π‖H_A‖)²·Π‖H_B‖·s_B·‖v‖. In indefinite signatures that product reaches 1e4–1e8,
    // which made rounding-level errors look like 1e-7 … 8e-6. The error is now relative to that bound.


    // ---------------------------------------------------------------------
    // 17. Log bivector matches matrix (REPLACE)
    // ---------------------------------------------------------------------

    // Space.RandomSimilitude orthogonalizes its normals (⟨n_i, n_j⟩ = 0), and a product of reflections in
    // mutually orthogonal hyperplanes is an involution: R = −I on span{n_i}, +I on its complement. Every
    // rotor the old test drew therefore had the eigenvalue −1 (multiplicity k), which lies on the branch
    // cut of the logarithm. In an indefinite metric R is not normal, so rounding splits that eigenvalue
    // into −1 ± δ (no real logarithm) or −1 ± iδ at random: the results were O(1)…1e9 or an exception (10),
    // and the median was 0 only because skipped trials were padded with zeros. Both measures were also
    // absolute.
    //
    // Part A: known generator. B₀ = 0.3·random bivector, S = s·exp(B₀); log S must return L₀ = C₀·M (its
    //         eigenvalues are well inside the principal strip), and the bivector must return C₀.
    // Part B: generic rotors from RandomWellConditionedRotor (independent normals); exp(log R) = R, relative
    //         to ‖R‖. Trials without a real logarithm are not counted.
    
    
    // ---------------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------------
    private RealVector GetRandomNonNullVector()
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var v = MathNetNumericsRandomMatrixUtils.GetMathNetRealVector(_random, Dimensions);
            if (Math.Abs((double)Space.NormSquared(v)) > Space.Tolerances.Zero)
                return v;
        }
        for (var i = 0; i < Dimensions; i++)
            if (Math.Abs((double)Space.MetricMatrixDiagonalItem(i)) > Space.Tolerances.Zero)
            {
                var e = DenseVector.Build.Dense((int)Dimensions);
                e[i] = 1.0;
                return e;
            }
        // Witt can have all-null basis pairs; fall back to any vector
        return MathNetNumericsRandomMatrixUtils.GetMathNetRealVector(_random, Dimensions);
    }

    private WittSimilitude RandomSimilitude()
    {
        var r = _random.Next(0, Dimensions + 1);
        var scale = 1.0 + 0.5 * _random.NextDouble();
        try { return Space.RandomSimilitude(_random, r, scale); }
        catch { return Space.IdentitySimilitude(scale); }
    }


    // ---------------------------------------------------------------------
    // 1. Constructor rejects null reflection
    // ---------------------------------------------------------------------

    // ---------------------------------------------------------------------
    // 2. Basic properties
    // ---------------------------------------------------------------------
    public void RunBasicPropertiesBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var sim = RandomSimilitude();
            var count = sim.Count;
            var err = 0.0;
            if (sim.SpaceDimensions != Dimensions) err += 1.0;
            if (sim.IsProperRotation != (count % 2 == 0)) err += 1.0;
            if (sim.ToList().Count != count) err += 1.0;
            for (var i = 0; i < count; i++)
            {
                if (sim[i].Count != Dimensions) err += 1.0;
                err += (sim[i] - sim.GetReflectionVector(i)).L2Norm();
            }
            var m = sim.GetReflectionVectorsMatrix();
            if (m.RowCount != Dimensions) err += 1.0;
            if (m.ColumnCount != count) err += 1.0;
            stats.Add(err);
        }
        PrintResults("Basic Structural Properties", stats);
    }

    // ---------------------------------------------------------------------
    // 3. Determinant
    // ---------------------------------------------------------------------

    // ---------------------------------------------------------------------
    // 4. NormalizeReflections
    // ---------------------------------------------------------------------

    // ---------------------------------------------------------------------
    // 5. MapVector preserves inner product
    // ---------------------------------------------------------------------

    // ---------------------------------------------------------------------
    // 6. MapColumnVectors
    // ---------------------------------------------------------------------

    // ---------------------------------------------------------------------
    // 7. GetSimilarityMatrix vs MapVector
    // ---------------------------------------------------------------------

    // ---------------------------------------------------------------------
    // 8. MapSubspace
    // ---------------------------------------------------------------------

    // ---------------------------------------------------------------------
    // 9. MapSubspace grade 0
    // ---------------------------------------------------------------------
    public void RunMapSubspaceZeroGradeBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var sim = RandomSimilitude();
            var scalar = Space.Scalar(2.5);
            var mapped = sim.MapSubspace(scalar);
            var err = mapped.SubspaceDimensions == 0 ? 0.0 : 1.0;
            err += Math.Abs(mapped.Weight - scalar.Weight);
            stats.Add(err);
        }
        PrintResults("MapSubspace Grade 0", stats);
    }

    // ---------------------------------------------------------------------
    // 10. Conjugation
    // ---------------------------------------------------------------------
    

    // ---------------------------------------------------------------------
    // 11. Compose order
    // ---------------------------------------------------------------------

    // ---------------------------------------------------------------------
    // 12. Compose algebraic identities
    // ---------------------------------------------------------------------

    // ---------------------------------------------------------------------
    // 13. GetInverse composition identity
    // ---------------------------------------------------------------------

    // ---------------------------------------------------------------------
    // 14. Reflect in hyperplane
    // ---------------------------------------------------------------------

    // ---------------------------------------------------------------------
    // 15. Reflect in subspace
    // ---------------------------------------------------------------------

    // ---------------------------------------------------------------------
    // 16. Logarithm bivector matrix
    // ---------------------------------------------------------------------

    // ---------------------------------------------------------------------
    // 17. Log bivector matches matrix
    // ---------------------------------------------------------------------
    

    // ---------------------------------------------------------------------
    // 18. Primary decomposition
    // ---------------------------------------------------------------------

    // ---------------------------------------------------------------------
    // 19. Eigenvectors
    // ---------------------------------------------------------------------

    // ---------------------------------------------------------------------
    // 20-21. Invariant subspace dimension checks
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 22. Operators compose
    // ---------------------------------------------------------------------
    public void RunOperatorsComposeBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var a = RandomSimilitude();
            var b = RandomSimilitude();
            var c1 = a * b;
            var c2 = a.Compose(b);
            var err = 0.0;
            if (c1.Count != c2.Count) err += 1.0;
            err += Math.Abs(c1.ScalingFactor - c2.ScalingFactor);
            err += (c1.GetSimilarityMatrix() - c2.GetSimilarityMatrix()).FrobeniusNorm();
            var div = a / b;
            var expected = a * b.GetInverse();
            err += (div.GetSimilarityMatrix() - expected.GetSimilarityMatrix()).FrobeniusNorm();
            stats.Add(err);
        }
        PrintResults("Operators * and / vs methods", stats);
    }

    // ---------------------------------------------------------------------
    // 23. Tolerances valid
    // ---------------------------------------------------------------------
    public void RunTolerancesValidBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var sim = RandomSimilitude();
            var err = sim.Tolerances is null ? 1.0 : 0.0;
            if (sim.Tolerances is not null && !sim.Tolerances.IsValid()) err += 1.0;
            stats.Add(err);
        }
        PrintResults("Tolerances Validity", stats);
    }

    // ---------------------------------------------------------------------
    // 24. Reflection hyperplanes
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
