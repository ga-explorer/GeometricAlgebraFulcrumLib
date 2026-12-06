using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Spaces;

using RealVector = Vector<double>;

/// <summary>
/// Cross-representation accuracy evaluator for the Euclidean metric. EuclideanQuadraticSpace(n),
/// CanonicalQuadraticSpace.Euclidean(n), SylvesterQuadraticSpace.Euclidean(n) and WittQuadraticSpace.Euclidean(n)
/// carry the same metric matrix M = I, so every computation they expose must agree: bit-for-bit where the library
/// documents a shared kernel (inner products, Gram matrices, the coefficient and generator conversions of
/// bivectors, reflection normals), and otherwise within rounding of the Euclidean class, which this evaluator
/// takes as the reference. Each benchmark compares one computation of the Canonical, Sylvester and Witt classes
/// against the same computation of the Euclidean class on identical inputs (wide-range vectors where a one-ulp
/// difference becomes visible, and inputs placed around the predicates' decision thresholds where a one-ulp
/// difference flips a decision).
/// Errors: bit mismatches count differing entries (0 expected wherever the kernel is shared); relative
/// deviations are 0 exactly when the results are identical; decision disagreements count differing predicates.
/// Every benchmark keeps a separate DataStatistics for each compared representation and prints them side by
/// side (one line per space kind with min / median / max / outlier-ratio), so the actual error of the Canonical,
/// Sylvester and Witt class against the Euclidean class is measured and displayed separately — including zeros,
/// which confirm agreement; a maximum error above DisplayTolerance is flagged on the line.
/// Not covered, because they have no counterpart on the other three classes: the Euclidean-only geometric API
/// (Rotation, Reflection, CompositeRotation/CompositeReflection, RandomSimilitudeWithLog, SubspaceFromPoints,
/// GetAffineFlatAttitudeCenter, GetAffineFlatNormalDistance, GetSubspaceSphere, ToCanonicalSpace — covered by
/// EuclideanSpaceAccuracyEvaluator), IsSameMetric (its parameter type is the concrete space class, so it cannot
/// be called across classes), Subspace(GrassmannSubspace) and the LinFloat64Bivector2D/3D overloads (thin
/// wrappers of the double overloads compared here), MetricMatrixKind (a storage classification that
/// legitimately differs per representation), and the factory methods that build non-Euclidean metrics
/// (AntiEuclidean, SemiEuclidean, Minkowski, Lorentzian, Galilean, FromSignature, Witt, WittMinkowski,
/// WittLorentzian, Canonical, Diagonal, Sylvester — every overload that does not produce M = I), which are
/// outside this evaluator's Euclidean-metric scope; the Euclidean factories with an explicit tolerance are
/// compared in the metric-data benchmark. The Sylvester-only base-space maps and metric-orthogonalization
/// members have no Euclidean counterpart either, so they are verified against their own contract in the
/// representation-specific benchmark: for M = I every base-space map must be a bit-exact identity, and the
/// orthogonalization must return mutually M-orthogonal columns spanning the input columns.
/// </summary>
public class QuadraticSpacesEuclideanAccuracyEvaluator(int dimensions, int trials = 1000, int seed = 42)
{
    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
            new QuadraticSpacesEuclideanAccuracyEvaluator(n, trials, seed).RunFullBenchmark();
    }

    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 13)
    {
        var dimensionsList =
            Enumerable.Range(minDimensions, maxDimensions - minDimensions + 1).ToArray();

        RunFullBenchmarks(dimensionsList, trials, seed);
    }


    private readonly Random _random
        = new Random(seed + dimensions);

    /// <summary>The reference space: every computation of the other three is compared against this one.</summary>
    public EuclideanQuadraticSpace EuclideanSpace { get; }
        = EuclideanQuadraticSpace.Euclidean(dimensions);

    public CanonicalQuadraticSpace CanonicalSpace { get; }
        = CanonicalQuadraticSpace.Euclidean(dimensions);

    public SylvesterQuadraticSpace SylvesterSpace { get; }
        = SylvesterQuadraticSpace.Euclidean(dimensions);

    public WittQuadraticSpace WittSpace { get; }
        = WittQuadraticSpace.Euclidean(dimensions);

    public int Dimensions { get; } = dimensions;

    public int Trials { get; } = trials;

    public double DisplayTolerance { get; set; } = 1e-7;

    /// <summary>
    /// The three representations whose computations are compared with <see cref="EuclideanSpace"/>, each with
    /// the name that labels its column of results.
    /// </summary>
    private (string Name, QuadraticSpaceBase Space)[] NamedOthers
        => field ??=
        [
            ("Canonical", CanonicalSpace),
            ("Sylvester", SylvesterSpace),
            ("Witt", WittSpace)
        ];


    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: Euclidean Metric Cross-Representation (dim={Dimensions}) over {Trials} trials ---");
        Console.WriteLine("    EuclideanQuadraticSpace vs CanonicalQuadraticSpace / SylvesterQuadraticSpace / WittQuadraticSpace");
        Console.WriteLine();

        // 1. Constant metric data and classification flags
        RunMetricDataBenchmark();

        // 2. Kernel arithmetic (inner products, norms, distances, Gram matrices)
        RunKernelArithmeticBenchmark();

        // 3. Null-vector decisions near the zero tolerance
        RunNullVectorDecisionBenchmark();

        // 4. Basis vectors, basis columns, concatenation, reciprocal frames
        RunBasisFrameBenchmark();

        // 5. Metric predicate decisions (isometry, orthonormality, skew symmetry, exp image)
        RunPredicateDecisionBenchmark();

        // 6. Similarity-map detection and scale estimation
        RunSimilarityDetectionBenchmark();

        // 7. Optimal maps, weighted variants, frame validation and basis alignment
        RunOptimalMapsBenchmark();

        // 8. Subspace construction (scalars, vectors, blades, hyperplanes, general subspaces)
        RunSubspaceConstructionBenchmark();

        // 9. Complete basis-subspace catalogues
        RunBasisSubspacesCatalogBenchmark();

        // 10. Subspace construction from blade terms (Plücker coordinates)
        RunSubspaceFromDictionaryBenchmark();

        // 11. Bivector construction
        RunBivectorConstructionBenchmark();

        // 12. Similitude construction
        RunSimilitudeConstructionBenchmark();

        // 13. Generator ↔ coefficient conversion and rotor logarithms
        RunGeneratorConversionBenchmark();

        // 14. Eigenspace decompositions
        RunEigenspacesBenchmark();

        // 15. Random generators (same seed, bit-for-bit)
        RunRandomGeneratorBenchmark();

        // 16. Metric coordinate transforms and GA text export
        RunCoordinateTransformTextBenchmark();

        // 17. Representation-specific members (Sylvester base-space maps and metric orthogonalization)
        RunRepresentationSpecificApiBenchmark();
    }


    // ---------------------------------------------------------------------
    // 1. Constant metric data and classification flags
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the constant metric data of the three representations against the Euclidean class:
    /// GetMetricMatrix, GetMetricMatrixInverse, GetMetricMatrixDiagonal, MetricMatrixItem(i, j),
    /// MetricMatrixDiagonalItem(i), MetricMatrixDeterminant (value / inverse / log), MetricRank,
    /// MetricEntryScale, IsValid, the ten classification flags and their three derived negations
    /// (IsNonEuclidean, IsNonEuclideanDiagonal, IsNonDiagonal), MetricCheckTolerance, the inner
    /// BaseGrassmannSpace (its dimension and tolerances), InversePseudoscalarWeight, Tolerances,
    /// and the precondition of every other benchmark (IsEuclidean, i.e. M = I). Also compared:
    /// the Euclidean(dimensions, zeroTolerance) and Euclidean(dimensions, tolerances) factory
    /// overloads of each class, ToSylvesterSpace() of each class (the metric must be carried over), the
    /// Sylvester decomposition data (BaseMetricSpace, IsUnitScaling) and the Witt layout data
    /// (PositiveDimensions, NegativeDimensions, NullPairCount, TailDimensions, EuclideanDimensions,
    /// TailSign, GetHadamardMatrix, GetHadamardMatrixInverse, ToMetricSpace).
    /// Error = bit mismatches + deviations + wrong flags, one sample per representation
    /// </summary>
    public void RunMetricDataBenchmark()
    {
        var statistics = new PerSpaceStatistics(1);

        var metric = EuclideanSpace.GetMetricMatrix();
        var metricInverse = EuclideanSpace.GetMetricMatrixInverse();
        var metricDiagonal = EuclideanSpace.GetMetricMatrixDiagonal();
        var determinant = EuclideanSpace.MetricMatrixDeterminant;
        var identity = DenseMatrix.CreateIdentity(Dimensions);

        foreach (var (name, other) in NamedOthers)
        {
            var err = 0.0;

            // Precondition: the metric is Euclidean, so this comparison is meaningful.
            err += other.IsEuclidean == EuclideanSpace.IsEuclidean ? 0.0 : 10.0;

            err += BitMismatches(other.GetMetricMatrix(), metric);
            err += BitMismatches(other.GetMetricMatrixInverse(), metricInverse);
            err += BitMismatches(other.GetMetricMatrixDiagonal(), metricDiagonal);

            var otherDeterminant = other.MetricMatrixDeterminant;
            err += Math.Abs(otherDeterminant.Value - determinant.Value);
            err += Math.Abs(otherDeterminant.ValueInverse - determinant.ValueInverse);
            err += Math.Abs(otherDeterminant.LogOfAbs - determinant.LogOfAbs);

            for (var i = 0; i < Dimensions; i++)
            {
                err += Math.Abs(other.MetricMatrixDiagonalItem(i) - EuclideanSpace.MetricMatrixDiagonalItem(i));

                for (var j = 0; j < Dimensions; j++)
                    err += Math.Abs(other.MetricMatrixItem(i, j) - EuclideanSpace.MetricMatrixItem(i, j));
            }

            err += other.MetricRank == EuclideanSpace.MetricRank ? 0.0 : 1.0;
            err += Math.Abs(other.MetricEntryScale - EuclideanSpace.MetricEntryScale);
            err += other.IsValid() == EuclideanSpace.IsValid() ? 0.0 : 1.0;

            err += other.IsPositiveDefinite == EuclideanSpace.IsPositiveDefinite ? 0.0 : 1.0;
            err += other.IsNegativeDefinite == EuclideanSpace.IsNegativeDefinite ? 0.0 : 1.0;
            err += other.IsDefinite == EuclideanSpace.IsDefinite ? 0.0 : 1.0;
            err += other.IsDegenerate == EuclideanSpace.IsDegenerate ? 0.0 : 1.0;
            err += other.IsGalilean == EuclideanSpace.IsGalilean ? 0.0 : 1.0;
            err += other.IsMinkowski == EuclideanSpace.IsMinkowski ? 0.0 : 1.0;
            err += other.IsPseudoEuclidean == EuclideanSpace.IsPseudoEuclidean ? 0.0 : 1.0;
            err += other.IsDiagonal == EuclideanSpace.IsDiagonal ? 0.0 : 1.0;
            err += other.IsCanonical == EuclideanSpace.IsCanonical ? 0.0 : 1.0;

            // The derived negations of the classification flags, shared by all four classes.
            err += other.IsNonEuclidean == EuclideanSpace.IsNonEuclidean ? 0.0 : 1.0;
            err += other.IsNonEuclideanDiagonal == EuclideanSpace.IsNonEuclideanDiagonal ? 0.0 : 1.0;
            err += other.IsNonDiagonal == EuclideanSpace.IsNonDiagonal ? 0.0 : 1.0;

            // The shared Gram-check tolerance and the inner Grassmann space must be the same in every class.
            err += other.MetricCheckTolerance == EuclideanSpace.MetricCheckTolerance ? 0.0 : 1.0;
            err += other.BaseGrassmannSpace.Dimensions == EuclideanSpace.BaseGrassmannSpace.Dimensions ? 0.0 : 1.0;
            err += other.BaseGrassmannSpace.Tolerances.Zero == EuclideanSpace.BaseGrassmannSpace.Tolerances.Zero ? 0.0 : 1.0;
            err += other.BaseGrassmannSpace.Tolerances.Geometric == EuclideanSpace.BaseGrassmannSpace.Tolerances.Geometric ? 0.0 : 1.0;

            err += Math.Abs(other.InversePseudoscalarWeight() - EuclideanSpace.InversePseudoscalarWeight());
            err += other.Tolerances.Zero == EuclideanSpace.Tolerances.Zero ? 0.0 : 1.0;
            err += other.Tolerances.Geometric == EuclideanSpace.Tolerances.Geometric ? 0.0 : 1.0;

            // The explicit-tolerance factory overloads must build the same M = I with the same tolerances.
            err += FactoryOverloadErrors(name);

            // ToSylvesterSpace of the class must carry the same metric back out, and the class-specific
            // decomposition and layout data must describe the same M = I.
            err += RepresentationMetricDataErrors(name, metric, identity);

            statistics[name].Add(err);
        }

        PrintResults("Metric Data & Classification Flags vs Euclidean (mismatches + deviations)", statistics);
    }

    /// <summary>
    /// Verifies the Euclidean factory overloads that take an explicit tolerance: every class must build a space
    /// whose metric matrix is bit-identical to the one built by the Euclidean class with the same argument, with
    /// the same zero tolerance and the same Euclidean flag. The parameterless-tolerance Euclidean factory used
    /// by the evaluator itself is exercised by every other benchmark; the factories that build non-Euclidean
    /// metrics are out of this evaluator's scope (see the class summary).
    /// Error = bit mismatches of M + tolerance and flag disagreements, one sample per representation
    /// </summary>
    private double FactoryOverloadErrors(string name)
    {
        // An explicit zero tolerance, distinct from the default one, so the overload is a distinct code path.
        var zeroTolerance = 2.0 * EuclideanSpace.Tolerances.Zero;

        // The reference spaces built by the Euclidean class with the same explicit arguments.
        var euclideanByZeroTolerance = EuclideanQuadraticSpace.Euclidean(Dimensions, zeroTolerance);
        var euclideanByTolerances = EuclideanQuadraticSpace.Euclidean(Dimensions, EuclideanSpace.Tolerances);

        var err = 0.0;

        QuadraticSpaceBase byZeroTolerance = name switch
        {
            "Canonical" => CanonicalQuadraticSpace.Euclidean(Dimensions, zeroTolerance),
            "Sylvester" => SylvesterQuadraticSpace.Euclidean(Dimensions, zeroTolerance),
            _ => WittQuadraticSpace.Euclidean(Dimensions, zeroTolerance)
        };

        err += BitMismatches(byZeroTolerance.GetMetricMatrix(), euclideanByZeroTolerance.GetMetricMatrix());
        err += byZeroTolerance.Tolerances.Zero == euclideanByZeroTolerance.Tolerances.Zero ? 0.0 : 1.0;
        err += byZeroTolerance.IsEuclidean == euclideanByZeroTolerance.IsEuclidean ? 0.0 : 1.0;

        QuadraticSpaceBase byTolerances = name switch
        {
            "Canonical" => CanonicalQuadraticSpace.Euclidean(Dimensions, EuclideanSpace.Tolerances),
            "Sylvester" => SylvesterQuadraticSpace.Euclidean(Dimensions, EuclideanSpace.Tolerances),
            _ => WittQuadraticSpace.Euclidean(Dimensions, EuclideanSpace.Tolerances)
        };

        err += BitMismatches(byTolerances.GetMetricMatrix(), euclideanByTolerances.GetMetricMatrix());
        err += byTolerances.Tolerances.Zero == euclideanByTolerances.Tolerances.Zero ? 0.0 : 1.0;
        err += byTolerances.IsEuclidean == euclideanByTolerances.IsEuclidean ? 0.0 : 1.0;

        return err;
    }

    /// <summary>
    /// Per-representation metric data: ToSylvesterSpace() carries the metric over; the Sylvester class must
    /// have unit scales on a Euclidean base, and the Witt class must have no null pairs (diagonal +1 layout,
    /// identity Hadamard matrices, Euclidean ToMetricSpace, tail of full dimension with sign +1).
    /// </summary>
    private double RepresentationMetricDataErrors(string name, Matrix<double> metric, Matrix<double> identity)
    {
        switch (name)
        {
            case "Canonical":
                return RelativeDeviation(CanonicalSpace.ToSylvesterSpace().GetMetricMatrix(), metric);

            case "Sylvester":
                return RelativeDeviation(SylvesterSpace.ToSylvesterSpace().GetMetricMatrix(), metric)
                     + (SylvesterSpace.IsUnitScaling ? 0.0 : 1.0)
                     + BitMismatches(SylvesterSpace.BaseMetricSpace.GetMetricMatrix(), CanonicalSpace.GetMetricMatrix())
                     + (SylvesterSpace.BaseMetricSpace.IsEuclidean == CanonicalSpace.IsEuclidean ? 0.0 : 1.0);

            default:
                return RelativeDeviation(WittSpace.ToSylvesterSpace().GetMetricMatrix(), metric)
                     + (WittSpace.PositiveDimensions == Dimensions ? 0.0 : 1.0)
                     + (WittSpace.NegativeDimensions == 0 ? 0.0 : 1.0)
                     + (WittSpace.NullPairCount == 0 ? 0.0 : 1.0)
                     + (WittSpace.TailDimensions == Dimensions ? 0.0 : 1.0)
                     + (WittSpace.EuclideanDimensions == Dimensions ? 0.0 : 1.0)
                     + (WittSpace.TailSign == 1.0 ? 0.0 : 1.0)
                     + BitMismatches(WittSpace.GetHadamardMatrix(), identity)
                     + BitMismatches(WittSpace.GetHadamardMatrixInverse(), identity)
                     + BitMismatches(WittSpace.ToCanonicalSpace().GetMetricMatrix(), CanonicalSpace.GetMetricMatrix())
                     + (WittSpace.ToCanonicalSpace().IsEuclidean == CanonicalSpace.IsEuclidean ? 0.0 : 1.0);
        }
    }


    // ---------------------------------------------------------------------
    // 2. Kernel arithmetic
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies InnerProduct, NormSquared, DistanceSquared and every entry of GetMetricGramMatrix agree
    /// bit-for-bit (the library documents a shared summation kernel, so agreement of all four classes
    /// implies the documented lane order in each of them), and that Distance, Norm,
    /// GetMetricWeightedVector and GetMetricWeightedColumnVectors agree to rounding. The inputs are
    /// wide-range vectors (random sign and magnitude 10^[−8, 8]), where any other summation order or a
    /// different metric layout rounds differently.
    /// First report: bit mismatches; second report: relative deviations — one line per representation.
    /// </summary>
    public void RunKernelArithmeticBenchmark()
    {
        var bitStatistics = new PerSpaceStatistics(Trials);
        var deviationStatistics = new PerSpaceStatistics(Trials);
        var columns = Math.Min(Dimensions, 4);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var u = DenseVector.OfArray(RandomWideRangeArray(_random, Dimensions));
                var v = DenseVector.OfArray(RandomWideRangeArray(_random, Dimensions));
                var b = RandomDense(_random, Dimensions, columns);

                foreach (var (name, other) in NamedOthers)
                {
                    var bits = 0.0;
                    bits += EuclideanSpace.InnerProduct(u, v) == other.InnerProduct(u, v) ? 0.0 : 1.0;
                    bits += EuclideanSpace.NormSquared(v) == other.NormSquared(v) ? 0.0 : 1.0;
                    bits += EuclideanSpace.DistanceSquared(u, v) == other.DistanceSquared(u, v) ? 0.0 : 1.0;
                    bits += BitMismatches(EuclideanSpace.GetMetricGramMatrix(b), other.GetMetricGramMatrix(b));
                    bitStatistics[name].Add(bits);

                    var deviation = 0.0;
                    deviation += RelativeDeviation(other.Distance(u, v), EuclideanSpace.Distance(u, v));
                    deviation += RelativeDeviation(other.Norm(u), EuclideanSpace.Norm(u));
                    deviation += RelativeDeviation(other.GetMetricWeightedVector(u), EuclideanSpace.GetMetricWeightedVector(u));
                    deviation += RelativeDeviation(
                        other.GetMetricWeightedColumnVectors(b), EuclideanSpace.GetMetricWeightedColumnVectors(b));
                    deviationStatistics[name].Add(deviation);
                }
            }
            catch
            {
                bitStatistics.AddAll(10.0);
                deviationStatistics.AddAll(10.0);
            }
        }

        PrintResults("Kernel Arithmetic vs Euclidean (bit mismatches)", bitStatistics);
        PrintResults("Kernel Arithmetic vs Euclidean (relative deviations)", deviationStatistics);
    }


    // ---------------------------------------------------------------------
    // 3. Null-vector decisions
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies IsNullVector decisions agree on inputs placed around the Zero threshold (where a one-ulp
    /// difference in NormSquared flips the decision): the zero vector, a vector of norm Zero/2 (null), a
    /// vector of norm (2 + 2·r)·Zero (not null) and a random vector (not null).
    /// Error = number of disagreeing decisions per trial and representation (0–4)
    /// </summary>
    public void RunNullVectorDecisionBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var zeroTolerance = EuclideanSpace.Tolerances.Zero;
        var zeroVector = RealVector.Build.Dense(Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var v = _random.GetMathNetRealVector(Dimensions);
                var direction = v / v.L2Norm();
                var nearNull = direction * (2.0 * _random.NextDouble() * zeroTolerance);
                var nearNonNull = direction * ((2.0 + 2.0 * _random.NextDouble()) * zeroTolerance);

                foreach (var (name, other) in NamedOthers)
                {
                    var errors = 0.0;
                    errors += EuclideanSpace.IsNullVector(zeroVector) == other.IsNullVector(zeroVector) ? 0.0 : 1.0;
                    errors += EuclideanSpace.IsNullVector(nearNull) == other.IsNullVector(nearNull) ? 0.0 : 1.0;
                    errors += EuclideanSpace.IsNullVector(nearNonNull) == other.IsNullVector(nearNonNull) ? 0.0 : 1.0;
                    errors += EuclideanSpace.IsNullVector(v) == other.IsNullVector(v) ? 0.0 : 1.0;
                    statistics[name].Add(errors);
                }
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Null Vector Decisions vs Euclidean (disagreements)", statistics);
    }


    // ---------------------------------------------------------------------
    // 4. Basis vectors, basis columns, reciprocal frames
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies BasisVector(i) for every i, BasisColumnVectors(i, j) and BasisColumnVectors(params) are
    /// bit-identical to the Euclidean class, and GetReciprocalFrame agrees to rounding.
    /// Error = bit mismatches + relative deviations, one sample per representation
    /// </summary>
    public void RunBasisFrameBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var columns = Math.Min(Dimensions, 4);
        var indices = new[] { 0, Dimensions / 2, Dimensions - 1 }.Distinct().ToArray();

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var frame = RandomDense(_random, Dimensions, columns);

                foreach (var (name, other) in NamedOthers)
                {
                    var err = 0.0;

                    for (var i = 0; i < Dimensions; i++)
                        err += BitMismatches(other.BasisVector(i), EuclideanSpace.BasisVector(i));

                    if (Dimensions >= 2)
                        err += BitMismatches(other.BasisColumnVectors(0, Dimensions - 1), EuclideanSpace.BasisColumnVectors(0, Dimensions - 1));

                    err += BitMismatches(other.BasisColumnVectors(indices), EuclideanSpace.BasisColumnVectors(indices));
                    err += RelativeDeviation(other.GetReciprocalFrame(frame), EuclideanSpace.GetReciprocalFrame(frame));

                    statistics[name].Add(err);
                }
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Basis Frames & Reciprocal Frames vs Euclidean (bit mismatches + deviations)", statistics);
    }


    // ---------------------------------------------------------------------
    // 5. Metric predicate decisions
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the predicate decisions agree with the Euclidean class on inputs that select every branch:
    /// IsMetricIsometry and IsIsometryMap on a rotor exponential, an improper reflection product, a random
    /// matrix (rejected) and a matrix perturbed around the isometry tolerance; IsAntiIsometryMap on −I and
    /// a random matrix; IsMetricOrthonormal, IsMetricPseudoOrthonormal and CheckColumnEuclideanGram on an
    /// orthonormal frame and a random matrix; GramMatchesEuclidean on a rotation, ±1 sign and random
    /// matrices; IsMetricSkewSymmetric on skew, symmetric and near-skew matrices; IsBivectorExp on a rotor
    /// exponential (yes), a reflection product (no) and −I.
    /// Error = number of disagreeing decisions per trial and representation
    /// </summary>
    public void RunPredicateDecisionBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var columns = Math.Min(Dimensions, 3);
        var identity = DenseMatrix.CreateIdentity(Dimensions);
        var negIdentity = -1.0 * identity;
        var isometryTolerance = Math.Max(EuclideanSpace.Tolerances.Geometric, 64.0 * Float64Utils.MachineEpsilon * Math.Max(1, Dimensions));

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var skew = RandomSkew(_random, Dimensions, 1.0);
                var rotor = ReferenceExp(skew);
                var reflectionCount = 1 + _random.Next(Math.Max(1, Dimensions));
                var improper = ReferenceReflectionProduct(RandomDense(_random, Dimensions, reflectionCount));
                var nearIsometry = (1.0 + 2.0 * _random.NextDouble() * isometryTolerance) * rotor;
                var dense = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
                var orthonormal = _random.GetMathNetOrthogonalMatrix(Dimensions, columns);
                var symmetric = RandomDense(_random, Dimensions, Dimensions) + RandomDense(_random, Dimensions, Dimensions).Transpose();
                var nearSkew = skew + (_random.NextDouble() * EuclideanSpace.Tolerances.Zero) * symmetric;

                foreach (var (name, other) in NamedOthers)
                {
                    var errors = 0.0;

                    // Isometry / anti-isometry
                    errors += EuclideanSpace.IsMetricIsometry(nearIsometry) == other.IsMetricIsometry(nearIsometry) ? 0.0 : 1.0;
                    errors += EuclideanSpace.IsIsometryMap(rotor) == other.IsIsometryMap(rotor) ? 0.0 : 1.0;
                    errors += EuclideanSpace.IsIsometryMap(improper) == other.IsIsometryMap(improper) ? 0.0 : 1.0;
                    errors += EuclideanSpace.IsIsometryMap(dense) == other.IsIsometryMap(dense) ? 0.0 : 1.0;
                    errors += EuclideanSpace.IsAntiIsometryMap(negIdentity) == other.IsAntiIsometryMap(negIdentity) ? 0.0 : 1.0;
                    errors += EuclideanSpace.IsAntiIsometryMap(dense) == other.IsAntiIsometryMap(dense) ? 0.0 : 1.0;

                    // Orthonormality and Gram patterns
                    errors += EuclideanSpace.IsMetricOrthonormal(orthonormal) == other.IsMetricOrthonormal(orthonormal) ? 0.0 : 1.0;
                    errors += EuclideanSpace.IsMetricOrthonormal(dense) == other.IsMetricOrthonormal(dense) ? 0.0 : 1.0;
                    errors += EuclideanSpace.IsMetricPseudoOrthonormal(orthonormal) == other.IsMetricPseudoOrthonormal(orthonormal) ? 0.0 : 1.0;
                    errors += EuclideanSpace.CheckColumnEuclideanGram(orthonormal, false) == other.CheckColumnEuclideanGram(orthonormal, false) ? 0.0 : 1.0;
                    errors += EuclideanSpace.CheckColumnEuclideanGram(orthonormal, true) == other.CheckColumnEuclideanGram(orthonormal, true) ? 0.0 : 1.0;
                    errors += EuclideanSpace.GramMatchesEuclidean(rotor, 1.0) == other.GramMatchesEuclidean(rotor, 1.0) ? 0.0 : 1.0;
                    errors += EuclideanSpace.GramMatchesEuclidean(dense, 1.0) == other.GramMatchesEuclidean(dense, 1.0) ? 0.0 : 1.0;
                    errors += EuclideanSpace.GramMatchesEuclidean(dense, -1.0) == other.GramMatchesEuclidean(dense, -1.0) ? 0.0 : 1.0;

                    // Metric skew symmetry
                    errors += EuclideanSpace.IsMetricSkewSymmetric(skew) == other.IsMetricSkewSymmetric(skew) ? 0.0 : 1.0;
                    errors += EuclideanSpace.IsMetricSkewSymmetric(symmetric) == other.IsMetricSkewSymmetric(symmetric) ? 0.0 : 1.0;
                    errors += EuclideanSpace.IsMetricSkewSymmetric(nearSkew) == other.IsMetricSkewSymmetric(nearSkew) ? 0.0 : 1.0;

                    // Exp image
                    errors += EuclideanSpace.IsBivectorExp(rotor) == other.IsBivectorExp(rotor) ? 0.0 : 1.0;
                    errors += EuclideanSpace.IsBivectorExp(improper) == other.IsBivectorExp(improper) ? 0.0 : 1.0;
                    errors += EuclideanSpace.IsBivectorExp(negIdentity) == other.IsBivectorExp(negIdentity) ? 0.0 : 1.0;

                    statistics[name].Add(errors);
                }
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Metric Predicate Decisions vs Euclidean (disagreements)", statistics);
    }


    // ---------------------------------------------------------------------
    // 6. Similarity-map detection and scale estimation
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies GetSimilarityMapRatio, GetEuclideanSimilarityMapRatio, IsSimilarityMap,
    /// EstimateSimilarityScale and EstimateSimilarityScaleSquared agree with the Euclidean class on
    /// S = scale·Q (Q random orthogonal, possibly improper) and on a random matrix (rejected).
    /// Error = |residual − residual_Euclidean|/scale² + |σ − σ_Euclidean|/σ_Euclidean +
    /// decision disagreements + |estimate − estimate_Euclidean|/scale, one sample per representation
    /// </summary>
    public void RunSimilarityDetectionBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var scale = 1.0 + _random.NextDouble();
                var scaleSquared = scale * scale;
                var s = scale * _random.GetMathNetOrthogonalMatrix(Dimensions);
                var dense = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);

                var ratioResidual = EuclideanSpace.GetSimilarityMapRatio(s, out var ratioSigma);
                var euclideanResidual = EuclideanSpace.GetEuclideanSimilarityMapRatio(s, out var euclideanSigma);
                var isSimilarity = EuclideanSpace.IsSimilarityMap(s, out var similaritySigma);
                var rejectSimilarity = EuclideanSpace.IsSimilarityMap(dense, out _);
                var scaleEstimate = EuclideanSpace.EstimateSimilarityScale(s);
                var scaleSquaredEstimate = EuclideanSpace.EstimateSimilarityScaleSquared(s);

                foreach (var (name, other) in NamedOthers)
                {
                    var err = 0.0;

                    err += Math.Abs(other.GetSimilarityMapRatio(s, out var sigma) - ratioResidual) / Math.Max(1.0, scaleSquared);
                    err += Math.Abs(sigma - ratioSigma) / ratioSigma;

                    err += Math.Abs(other.GetEuclideanSimilarityMapRatio(s, out var euclideanSigmaOther) - euclideanResidual) / Math.Max(1.0, scaleSquared);
                    err += Math.Abs(euclideanSigmaOther - euclideanSigma) / euclideanSigma;

                    err += other.IsSimilarityMap(s, out var similaritySigmaOther) == isSimilarity ? 0.0 : 1.0;
                    err += Math.Abs(similaritySigmaOther - similaritySigma) / similaritySigma;
                    err += other.IsSimilarityMap(dense, out _) == rejectSimilarity ? 0.0 : 1.0;

                    err += Math.Abs(other.EstimateSimilarityScale(s) - scaleEstimate) / scale;
                    err += Math.Abs(other.EstimateSimilarityScaleSquared(s) - scaleSquaredEstimate) / scaleSquared;

                    statistics[name].Add(err);
                }
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Similarity Detection vs Euclidean (deviations + decision disagreements)", statistics);
    }


    // ---------------------------------------------------------------------
    // 7. Optimal maps and basis alignment
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies GetOptimalFrameRotationMatrix, GetOptimalSubspaceRotationMatrix,
    /// GetOptimalFrameIsometryMatrix (both with default and with explicit column weights),
    /// both ...ViaNewton variants, AlignBases, and the ValidateFramePair accept / reject
    /// decisions agree with the Euclidean class. The frames are exactly related (B = exp(L)·A with a
    /// reference exponential, or B = H·A with an improper reflection product) so each class sees the same fitting
    /// problem; since every class has IsEuclidean = true, AlignBases takes the same orthonormal-frame branch in all
    /// four, and ValidateFramePair must accept the valid pair and reject the same malformed pairs (a wrong row
    /// count, a wrong column count and a null frame) in all four.
    /// Note: a nonzero deviation on GetOptimalSubspaceRotationMatrix flags a different computational
    /// path — the action on the orthogonal complement of span(A) is not pinned by the contract, so two
    /// valid optima may differ there; the other five maps are fully determined on their inputs.
    /// Error = Σ ‖R − R_Euclidean‖_F / max(1, ‖R_Euclidean‖_F) + validation disagreements,
    /// one sample per representation
    /// </summary>
    public void RunOptimalMapsBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var columns = Math.Min(Dimensions, 4);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var a = RandomDense(_random, Dimensions, columns);
                var b = RandomDense(_random, Dimensions, columns);
                var rotor = ReferenceExp(RandomSkew(_random, Dimensions, 0.3));
                var aRotated = RandomDense(_random, Dimensions, columns);
                var bRotated = rotor * aRotated;
                var improper = ReferenceReflectionProduct(RandomDense(_random, Dimensions, 1 + _random.Next(Math.Max(1, Dimensions))));
                var bImproper = improper * aRotated;

                // Column weights, so the weighted code paths of the three solvers are also compared.
                var weights = Enumerable.Range(0, columns).Select(_ => 0.25 + _random.NextDouble()).ToArray();

                // Malformed frame pairs for ValidateFramePair: a wrong row count, a wrong column count, a null frame.
                var tallFrame = RandomDense(_random, Dimensions + 1, columns);
                var narrowFrame = RandomDense(_random, Dimensions, Math.Max(0, columns - 1));

                // The accept / reject decisions of the reference class on the four frame pairs.
                var euclideanAcceptsValid = !Throws(() => EuclideanSpace.ValidateFramePair(aRotated, bRotated));
                var euclideanRejectsTall = Throws(() => EuclideanSpace.ValidateFramePair(tallFrame, bRotated));
                var euclideanRejectsNarrow = Throws(() => EuclideanSpace.ValidateFramePair(aRotated, narrowFrame));
                var euclideanRejectsNull = Throws(() => EuclideanSpace.ValidateFramePair(null!, bRotated));

                foreach (var (name, other) in NamedOthers)
                {
                    var err = 0.0;

                    err += RelativeDeviation(
                        other.GetOptimalFrameRotationMatrix(aRotated, bRotated),
                        EuclideanSpace.GetOptimalFrameRotationMatrix(aRotated, bRotated));
                    err += RelativeDeviation(
                        other.GetOptimalSubspaceRotationMatrix(a, b),
                        EuclideanSpace.GetOptimalSubspaceRotationMatrix(a, b));
                    err += RelativeDeviation(
                        other.GetOptimalFrameIsometryMatrix(aRotated, bImproper),
                        EuclideanSpace.GetOptimalFrameIsometryMatrix(aRotated, bImproper));
                    err += RelativeDeviation(
                        other.GetOptimalFrameRotationMatrixViaNewton(aRotated, bRotated),
                        EuclideanSpace.GetOptimalFrameRotationMatrixViaNewton(aRotated, bRotated));
                    err += RelativeDeviation(
                        other.GetOptimalFrameIsometryMatrixViaNewton(aRotated, bImproper),
                        EuclideanSpace.GetOptimalFrameIsometryMatrixViaNewton(aRotated, bImproper));

                    // Weighted variants of the three solvers (IsEuclidean = true takes the same branch everywhere).
                    err += RelativeDeviation(
                        other.GetOptimalFrameRotationMatrix(aRotated, bRotated, weights),
                        EuclideanSpace.GetOptimalFrameRotationMatrix(aRotated, bRotated, weights));
                    err += RelativeDeviation(
                        other.GetOptimalSubspaceRotationMatrix(a, b, weights),
                        EuclideanSpace.GetOptimalSubspaceRotationMatrix(a, b, weights));
                    err += RelativeDeviation(
                        other.GetOptimalFrameIsometryMatrix(aRotated, bImproper, weights),
                        EuclideanSpace.GetOptimalFrameIsometryMatrix(aRotated, bImproper, weights));

                    // ValidateFramePair: the accept / reject decisions must agree on valid and malformed pairs.
                    err += !Throws(() => other.ValidateFramePair(aRotated, bRotated)) == euclideanAcceptsValid ? 0.0 : 1.0;
                    err += Throws(() => other.ValidateFramePair(tallFrame, bRotated)) == euclideanRejectsTall ? 0.0 : 1.0;
                    err += Throws(() => other.ValidateFramePair(aRotated, narrowFrame)) == euclideanRejectsNarrow ? 0.0 : 1.0;
                    err += Throws(() => other.ValidateFramePair(null!, bRotated)) == euclideanRejectsNull ? 0.0 : 1.0;

                    var (aligned, similitudeMatrix) = other.AlignBases(aRotated, bRotated);
                    var (alignedExpected, similitudeExpected) = EuclideanSpace.AlignBases(aRotated, bRotated);
                    err += RelativeDeviation(aligned, alignedExpected);
                    err += RelativeDeviation(similitudeMatrix, similitudeExpected);

                    statistics[name].Add(err);
                }
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Optimal Maps, Validation & Alignment vs Euclidean (relative deviations + disagreements)", statistics);
    }


    // ---------------------------------------------------------------------
    // 8. Subspace construction
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies every subspace constructor shared by the four classes returns the same subspace as the
    /// Euclidean class on identical inputs: Scalar, ScalarZero, Pseudoscalar, VectorZero, Vector(vector, w),
    /// Vector(double[]) (exact, shortened and empty arrays), BasisSubspace (single, two-index and params
    /// overloads), HyperplaneFromEuclideanNormal, Subspace (non-orthonormal input, i.e. the orthonormalization
    /// path, and the assumeOrthonormal path), SubspaceFromColumns, SubspaceFromRows, Subspace(IEnumerable),
    /// BivectorSubspace (Vector and double[] overloads), BivectorSubspaceFromMatrix, BivectorSubspace2D (n = 2),
    /// BivectorSubspace3D and Trivector3D (n = 3), and ConcatenateBases.
    /// First report: dimension mismatch + weight deviation + span mismatch (the represented subspace);
    /// second report: bit mismatches of dimensions, weight and basis entries (0 wherever the kernel is
    /// shared) — one line per representation in each.
    /// </summary>
    public void RunSubspaceConstructionBenchmark()
    {
        var mismatchStatistics = new PerSpaceStatistics(Trials);
        var bitStatistics = new PerSpaceStatistics(Trials);
        var columns = Math.Min(Dimensions, 3);
        var planeColumns = Math.Min(2, Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var planeBasis = _random.GetMathNetOrthogonalMatrix(Dimensions, planeColumns);

                Matrix<double> planeSkew;
                if (Dimensions >= 2)
                {
                    var a = planeBasis.Column(0);
                    var b1 = planeBasis.Column(1);
                    planeSkew = a.OuterProduct(b1) - b1.OuterProduct(a);
                }
                else
                {
                    planeSkew = new DenseMatrix(1, 1);
                }

                var vectorArray = Enumerable.Range(0, Dimensions).Select(_ => 2.0 * _random.NextDouble() - 1.0).ToArray();

                var inputs = new SubspaceInputs(
                    1.5 + _random.NextDouble(),
                    _random.GetMathNetRealVector(Dimensions),
                    _random.GetMathNetRealVector(Dimensions),
                    _random.GetMathNetRealVector(Dimensions),
                    vectorArray,
                    vectorArray.Take(Math.Max(1, Dimensions - 1)).ToArray(),
                    _random.GetMathNetRealDenseMatrix(Dimensions, columns),
                    planeBasis,
                    planeSkew);

                var (m, b) = SubspaceConstructionErrors(CanonicalSpace, inputs);
                mismatchStatistics["Canonical"].Add(m);
                bitStatistics["Canonical"].Add(b);

                (m, b) = SubspaceConstructionErrors(SylvesterSpace, inputs);
                mismatchStatistics["Sylvester"].Add(m);
                bitStatistics["Sylvester"].Add(b);

                (m, b) = SubspaceConstructionErrors(WittSpace, inputs);
                mismatchStatistics["Witt"].Add(m);
                bitStatistics["Witt"].Add(b);
            }
            catch
            {
                mismatchStatistics.AddAll(10.0);
                bitStatistics.AddAll(10.0);
            }
        }

        PrintResults("Subspace Construction vs Euclidean (dimensions / weight / span)", mismatchStatistics);
        PrintResults("Subspace Construction vs Euclidean (bit mismatches)", bitStatistics);
    }

    /// <summary>Runs one trial of <see cref="RunSubspaceConstructionBenchmark"/> for one representation.</summary>
    private (double Mismatch, double Bits) SubspaceConstructionErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        SubspaceInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var mismatch = 0.0;
        var bits = 0.0;

        void Compare(QuadraticSubspaceBase actual, QuadraticSubspaceBase expected)
        {
            mismatch += SubspaceMismatch(actual, expected);
            bits += SubspaceBitMismatches(actual, expected);
        }

        Compare(space.Scalar(inputs.Weight), EuclideanSpace.Scalar(inputs.Weight));
        Compare(space.ScalarZero(), EuclideanSpace.ScalarZero());
        Compare(space.Pseudoscalar(inputs.Weight), EuclideanSpace.Pseudoscalar(inputs.Weight));
        Compare(space.VectorZero(), EuclideanSpace.VectorZero());
        Compare(space.Vector(inputs.Vector, inputs.Weight), EuclideanSpace.Vector(inputs.Vector, inputs.Weight));
        Compare(space.Vector(inputs.VectorArray), EuclideanSpace.Vector(inputs.VectorArray));
        Compare(space.Vector(inputs.ShortArray), EuclideanSpace.Vector(inputs.ShortArray));
        Compare(space.Vector(), EuclideanSpace.Vector());

        Compare(space.BasisSubspace(0), EuclideanSpace.BasisSubspace(0));
        Compare(space.BasisSubspace(1, inputs.Weight), EuclideanSpace.BasisSubspace(1, inputs.Weight));
        if (Dimensions >= 2)
            Compare(space.BasisSubspace(0, Dimensions - 1), EuclideanSpace.BasisSubspace(0, Dimensions - 1));

        var indices = new[] { 0, Dimensions / 2, Dimensions - 1 }.Distinct().ToArray();
        Compare(space.BasisSubspace(indices), EuclideanSpace.BasisSubspace(indices));

        Compare(
            space.HyperplaneFromEuclideanNormal(inputs.Normal, inputs.Weight),
            EuclideanSpace.HyperplaneFromEuclideanNormal(inputs.Normal, inputs.Weight));

        Compare(space.Subspace(inputs.Basis, inputs.Weight), EuclideanSpace.Subspace(inputs.Basis, inputs.Weight));
        Compare(
            space.Subspace(inputs.OrthonormalBasis, inputs.Weight, assumeOrthonormal: true),
            EuclideanSpace.Subspace(inputs.OrthonormalBasis, inputs.Weight, assumeOrthonormal: true));

        var columnArray = inputs.Basis.ToArray();
        var rowArray = inputs.Basis.Transpose().ToArray();
        Compare(space.SubspaceFromColumns(columnArray), EuclideanSpace.SubspaceFromColumns(columnArray));
        Compare(space.SubspaceFromRows(rowArray), EuclideanSpace.SubspaceFromRows(rowArray));

        var vectors = inputs.Basis.EnumerateColumns().ToList();
        Compare(space.Subspace(vectors), EuclideanSpace.Subspace(vectors));

        if (Dimensions >= 2)
        {
            Compare(
                space.BivectorSubspace(inputs.Vector, inputs.SecondVector, inputs.Weight),
                EuclideanSpace.BivectorSubspace(inputs.Vector, inputs.SecondVector, inputs.Weight));

            // BivectorSubspace double[] overload: the same plane from plain coordinate arrays.
            var firstArray = inputs.Vector.ToArray();
            var secondArray = inputs.SecondVector.ToArray();
            Compare(
                space.BivectorSubspace(firstArray, secondArray, inputs.Weight),
                EuclideanSpace.BivectorSubspace(firstArray, secondArray, inputs.Weight));

            Compare(
                space.BivectorSubspaceFromMatrix(inputs.PlaneSkewMatrix),
                EuclideanSpace.BivectorSubspaceFromMatrix(inputs.PlaneSkewMatrix));
        }

        if (Dimensions == 2)
            Compare(space.BivectorSubspace2D(1.5), EuclideanSpace.BivectorSubspace2D(1.5));

        if (Dimensions == 3)
        {
            Compare(space.BivectorSubspace3D(1.0, 2.0, 3.0), EuclideanSpace.BivectorSubspace3D(1.0, 2.0, 3.0));
            Compare(space.Trivector3D(LinFloat64Trivector3D.Create(5.0)), EuclideanSpace.Trivector3D(LinFloat64Trivector3D.Create(5.0)));
        }

        // ConcatenateBases stacks the per-class subspaces exactly as the Euclidean class does.
        var concatenation = space.ConcatenateBases(
            space.Subspace(inputs.OrthonormalBasis, 1.0, assumeOrthonormal: true),
            space.Vector(inputs.Vector, inputs.Weight));
        var expectedConcatenation = EuclideanSpace.ConcatenateBases(
            EuclideanSpace.Subspace(inputs.OrthonormalBasis, 1.0, assumeOrthonormal: true),
            EuclideanSpace.Vector(inputs.Vector, inputs.Weight));
        bits += BitMismatches(concatenation, expectedConcatenation);

        return (mismatch, bits);
    }


    // ---------------------------------------------------------------------
    // 9. Basis-subspace catalogues
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies BasisSubspaces() enumerates all 2ⁿ basis subspaces, and BasisSubspaces(grade) the ones of
    /// each grade, in the same order with the same dimensions, weights and basis matrices as the Euclidean
    /// class (the bases are exact coordinate selectors, so bit comparison applies).
    /// Error = count mismatches + bit mismatches of dimensions / weights / basis entries,
    /// one sample per representation
    /// </summary>
    public void RunBasisSubspacesCatalogBenchmark()
    {
        var statistics = new PerSpaceStatistics(1);

        statistics["Canonical"].Add(BasisSubspacesCatalogErrors(CanonicalSpace));
        statistics["Sylvester"].Add(BasisSubspacesCatalogErrors(SylvesterSpace));
        statistics["Witt"].Add(BasisSubspacesCatalogErrors(WittSpace));

        PrintResults("Basis Subspace Catalogues vs Euclidean (bit mismatches)", statistics);
    }

    /// <summary>Runs <see cref="RunBasisSubspacesCatalogBenchmark"/> for one representation.</summary>
    private double BasisSubspacesCatalogErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var err = 0.0;

        var expectedAll = EuclideanSpace.BasisSubspaces().ToList();
        var actualAll = space.BasisSubspaces().ToList<TSubspace>();
        err += actualAll.Count == expectedAll.Count ? 0.0 : 1.0;
        for (var i = 0; i < Math.Min(actualAll.Count, expectedAll.Count); i++)
            err += SubspaceBitMismatches(actualAll[i], expectedAll[i]);

        for (var grade = 0; grade <= Dimensions; grade++)
        {
            var expectedGrade = EuclideanSpace.BasisSubspaces(grade).ToList();
            var actualGrade = space.BasisSubspaces(grade).ToList<TSubspace>();
            err += actualGrade.Count == expectedGrade.Count ? 0.0 : 1.0;
            for (var i = 0; i < Math.Min(actualGrade.Count, expectedGrade.Count); i++)
                err += SubspaceBitMismatches(actualGrade[i], expectedGrade[i]);
        }

        return err;
    }


    // ---------------------------------------------------------------------
    // 10. Subspace from blade terms (Plücker coordinates)
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies Subspace(IReadOnlyDictionary) reconstructs the same blade as the Euclidean class from the
    /// exact Plücker coordinates w·det(B[mask, :]) of a random k-frame, for k = 0…n (cycling), and from an
    /// empty dictionary (zero subspace). This exercises the pivot reconstruction and its sign logic in
    /// every representation.
    /// First report: dimension mismatch + weight deviation + span mismatch; second report: bit mismatches
    /// — one line per representation in each.
    /// </summary>
    public void RunSubspaceFromDictionaryBenchmark()
    {
        var mismatchStatistics = new PerSpaceStatistics(Trials);
        var bitStatistics = new PerSpaceStatistics(Trials);
        var trials = Math.Min(Trials, 20 * (Dimensions + 1));

        if (Dimensions > 62)
        {
            Console.WriteLine($"\nDimension: {Dimensions}, [Subspace From Blade Terms vs Euclidean] skipped (dimension above the 62-bit mask range).");
            return;
        }

        for (var trial = 0; trial < trials; trial++)
        {
            try
            {
                var grade = trial % (Dimensions + 1);
                var weight = (_random.Next(2) == 0 ? -1.0 : 1.0) * (0.5 + 1.5 * _random.NextDouble());
                var basis = RandomDense(_random, Dimensions, grade);

                var masks = new List<ulong>();
                for (var mask = 0UL; mask < 1UL << Dimensions; mask++)
                    if (System.Numerics.BitOperations.PopCount(mask) == grade)
                        masks.Add(mask);

                var terms = new Dictionary<IndexSet, double>(masks.Count);
                foreach (var mask in masks)
                    terms[IndexSet.CreateFromUInt64Pattern(mask)] = weight * Minor(basis, mask, grade);

                var (m, b) = SubspaceFromDictionaryErrors(CanonicalSpace, terms);
                mismatchStatistics["Canonical"].Add(m);
                bitStatistics["Canonical"].Add(b);

                (m, b) = SubspaceFromDictionaryErrors(SylvesterSpace, terms);
                mismatchStatistics["Sylvester"].Add(m);
                bitStatistics["Sylvester"].Add(b);

                (m, b) = SubspaceFromDictionaryErrors(WittSpace, terms);
                mismatchStatistics["Witt"].Add(m);
                bitStatistics["Witt"].Add(b);
            }
            catch
            {
                mismatchStatistics.AddAll(10.0);
                bitStatistics.AddAll(10.0);
            }
        }

        PrintResults("Subspace From Blade Terms vs Euclidean (dimensions / weight / span)", mismatchStatistics);
        PrintResults("Subspace From Blade Terms vs Euclidean (bit mismatches)", bitStatistics);
    }

    /// <summary>Runs one trial of <see cref="RunSubspaceFromDictionaryBenchmark"/> for one representation.</summary>
    private (double Mismatch, double Bits) SubspaceFromDictionaryErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        Dictionary<IndexSet, double> terms)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var subspace = space.Subspace(terms);
        var expectedSubspace = EuclideanSpace.Subspace(terms);

        var mismatch = SubspaceMismatch(subspace, expectedSubspace);
        var bits = SubspaceBitMismatches(subspace, expectedSubspace);

        // Empty dictionary: the zero subspace, in every representation.
        var empty = new Dictionary<IndexSet, double>();
        var emptySubspace = space.Subspace(empty);
        var expectedEmpty = EuclideanSpace.Subspace(empty);
        mismatch += SubspaceMismatch(emptySubspace, expectedEmpty);
        bits += SubspaceBitMismatches(emptySubspace, expectedEmpty);

        return (mismatch, bits);
    }


    // ---------------------------------------------------------------------
    // 11. Bivector construction
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies every bivector constructor shared by the four classes returns the same coefficients matrix
    /// as the Euclidean class: ZeroBivector, BivectorFromCoefficientsMatrix, BivectorFromIsometryGeneratorMatrix,
    /// BivectorFromOuterProduct, BivectorFromSubspace, BivectorFromSubspaceSum, BivectorFromRotorMatrix, and
    /// BivectorFromRotorSimilitude (of a proper-rotation similitude of the rotor).
    /// Error = Σ ‖C − C_Euclidean‖_F / max(1, ‖C_Euclidean‖_F) (0 exactly when bit-identical),
    /// one sample per representation
    /// </summary>
    public void RunBivectorConstructionBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var inputs = new BivectorInputs(
                    RandomSkew(_random, Dimensions, 1.0),
                    ReferenceExp(0.5 * RandomSkew(_random, Dimensions, 1.0)),
                    _random.GetMathNetRealVector(Dimensions),
                    _random.GetMathNetRealVector(Dimensions),
                    0.5 + 1.5 * _random.NextDouble());

                statistics["Canonical"].Add(BivectorConstructionErrors(CanonicalSpace, inputs));
                statistics["Sylvester"].Add(BivectorConstructionErrors(SylvesterSpace, inputs));
                statistics["Witt"].Add(BivectorConstructionErrors(WittSpace, inputs));
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Bivector Construction vs Euclidean (relative deviations)", statistics);
    }

    /// <summary>Runs one trial of <see cref="RunBivectorConstructionBenchmark"/> for one representation.</summary>
    private double BivectorConstructionErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        BivectorInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var err = 0.0;

        double CoefficientsDeviation(TBivector actual, EuclideanBivector expected)
            => RelativeDeviation(actual.CoefficientsMatrix, expected.CoefficientsMatrix);

        err += CoefficientsDeviation(space.ZeroBivector(), EuclideanSpace.ZeroBivector());
        err += CoefficientsDeviation(
            space.BivectorFromCoefficientsMatrix(inputs.Coefficients),
            EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.Coefficients));
        err += CoefficientsDeviation(
            space.BivectorFromIsometryGeneratorMatrix(inputs.Coefficients),
            EuclideanSpace.BivectorFromIsometryGeneratorMatrix(inputs.Coefficients));
        err += CoefficientsDeviation(
            space.BivectorFromOuterProduct(inputs.U, inputs.V),
            EuclideanSpace.BivectorFromOuterProduct(inputs.U, inputs.V));

        if (Dimensions >= 2)
        {
            var plane = space.BivectorSubspace(inputs.U, inputs.V, inputs.PlaneWeight);
            var expectedPlane = EuclideanSpace.BivectorSubspace(inputs.U, inputs.V, inputs.PlaneWeight);
            err += CoefficientsDeviation(
                space.BivectorFromSubspace(plane),
                EuclideanSpace.BivectorFromSubspace(expectedPlane));
            err += CoefficientsDeviation(
                space.BivectorFromSubspaceSum(new[] { plane, plane }),
                EuclideanSpace.BivectorFromSubspaceSum(new[] { expectedPlane, expectedPlane }));
        }

        err += CoefficientsDeviation(
            space.BivectorFromRotorMatrix(inputs.Rotor),
            EuclideanSpace.BivectorFromRotorMatrix(inputs.Rotor));

        // BivectorFromRotorSimilitude: the logarithm of a proper-rotation similitude of the rotor.
        var rotorSimilitude = space.SimilitudeFromIsometryMatrix(inputs.Rotor, 1.0);
        var expectedRotorSimilitude = EuclideanSpace.SimilitudeFromIsometryMatrix(inputs.Rotor, 1.0);
        err += CoefficientsDeviation(
            space.BivectorFromRotorSimilitude(rotorSimilitude),
            EuclideanSpace.BivectorFromRotorSimilitude(expectedRotorSimilitude));

        return err;
    }


    // ---------------------------------------------------------------------
    // 12. Similitude construction
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies every similitude constructor shared by the four classes returns the same transformation as
    /// the Euclidean class: IdentitySimilitude, Similitude(normals, s), SimilitudeFromBivectorCoefficientsMatrix,
    /// SimilitudeFromBivectorIsometryGeneratorMatrix (L an arbitrary metric-skew generator, not just a plane),
    /// SimilitudeFromIsometryMatrix (a rotor exponential and an improper reflection product),
    /// SimilitudeFromSimilarityMatrix (s·rotor), SimilitudeFromBivector(plane, s) and
    /// SimilitudeFromBivector(TBivector).
    /// Error = Σ [‖R − R_Euclidean‖_F/max(1, ‖R_Euclidean‖_F) + |s − s_Euclidean|/s +
    /// bit mismatches of the reflection normals], one sample per representation
    /// </summary>
    public void RunSimilitudeConstructionBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var planeColumns = Math.Min(2, Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var planeBasis = _random.GetMathNetOrthogonalMatrix(Dimensions, planeColumns);

                Matrix<double> planeSkew;
                if (Dimensions >= 2)
                {
                    var a = planeBasis.Column(0);
                    var b = planeBasis.Column(1);
                    planeSkew = 0.4 * (a.OuterProduct(b) - b.OuterProduct(a));
                }
                else
                {
                    planeSkew = new DenseMatrix(1, 1);
                }

                var inputs = new SimilitudeInputs(
                    0.5 + _random.NextDouble(),
                    0.5 + _random.NextDouble(),
                    _random.GetMathNetRealVector(Dimensions),
                    _random.GetMathNetRealVector(Dimensions),
                    RandomSkew(_random, Dimensions, 0.5),
                    planeSkew,
                    _random.GetMathNetRealDenseMatrix(Dimensions, Math.Min(Dimensions, 3)),
                    ReferenceExp(RandomSkew(_random, Dimensions, 0.5)),
                    ReferenceReflectionProduct(
                        _random.GetMathNetRealDenseMatrix(Dimensions, Math.Min(Dimensions, 3))));

                statistics["Canonical"].Add(SimilitudeConstructionErrors(CanonicalSpace, inputs));
                statistics["Sylvester"].Add(SimilitudeConstructionErrors(SylvesterSpace, inputs));
                statistics["Witt"].Add(SimilitudeConstructionErrors(WittSpace, inputs));
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Similitude Construction vs Euclidean (relative deviations + normal bit mismatches)", statistics);
    }

    /// <summary>Runs one trial of <see cref="RunSimilitudeConstructionBenchmark"/> for one representation.</summary>
    private double SimilitudeConstructionErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        SimilitudeInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        double Compare(TSimilitude actual, EuclideanSimilitude expected)
        {
            return RelativeDeviation(actual.GetSimilarityMatrix(), expected.GetSimilarityMatrix())
                 + RelativeDeviation(actual.ScalingFactor, expected.ScalingFactor)
                 + BitMismatches(actual.ReflectionVectorsMatrix, expected.ReflectionVectorsMatrix);
        }

        var err = 0.0;

        err += Compare(space.IdentitySimilitude(inputs.Scale), EuclideanSpace.IdentitySimilitude(inputs.Scale));
        err += Compare(space.Similitude(inputs.Normals, inputs.Scale), EuclideanSpace.Similitude(inputs.Normals, inputs.Scale));
        err += Compare(
            space.SimilitudeFromBivectorCoefficientsMatrix(inputs.PlaneSkew),
            EuclideanSpace.SimilitudeFromBivectorCoefficientsMatrix(inputs.PlaneSkew));
        err += Compare(
            space.SimilitudeFromBivectorIsometryGeneratorMatrix(inputs.Generator),
            EuclideanSpace.SimilitudeFromBivectorIsometryGeneratorMatrix(inputs.Generator));
        err += Compare(
            space.SimilitudeFromIsometryMatrix(inputs.Rotor, inputs.Scale),
            EuclideanSpace.SimilitudeFromIsometryMatrix(inputs.Rotor, inputs.Scale));
        err += Compare(
            space.SimilitudeFromIsometryMatrix(inputs.Improper, inputs.Scale),
            EuclideanSpace.SimilitudeFromIsometryMatrix(inputs.Improper, inputs.Scale));
        err += Compare(
            space.SimilitudeFromSimilarityMatrix(inputs.Scale * inputs.Rotor),
            EuclideanSpace.SimilitudeFromSimilarityMatrix(inputs.Scale * inputs.Rotor));

        if (Dimensions >= 2)
        {
            var plane = space.BivectorSubspace(inputs.U, inputs.V, inputs.PlaneWeight);
            var expectedPlane = EuclideanSpace.BivectorSubspace(inputs.U, inputs.V, inputs.PlaneWeight);
            err += Compare(
                space.SimilitudeFromBivector(plane, inputs.Scale),
                EuclideanSpace.SimilitudeFromBivector(expectedPlane, inputs.Scale));
            err += Compare(
                space.SimilitudeFromBivector(space.BivectorFromCoefficientsMatrix(inputs.PlaneSkew)),
                EuclideanSpace.SimilitudeFromBivector(EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.PlaneSkew)));
        }

        return err;
    }


    // ---------------------------------------------------------------------
    // 13. Generator ↔ coefficient conversion and rotor logarithms
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the conversions shared by the four classes agree with the Euclidean class:
    /// BivectorIsometryGeneratorFromCoefficientsMatrix(C), BivectorCoefficientsFromIsometryGeneratorMatrix(L)
    /// (also for L plus a symmetric perturbation, whose metric-symmetric part must be discarded the same
    /// way), BivectorCoefficientsMatrixFromRotorMatrix(exp(0.2·C)) (the principal logarithm branch) and
    /// BivectorIsometryGeneratorMatrixFromRotorMatrix(exp(C)).
    /// Error = Σ ‖result − result_Euclidean‖_F / max(1, ‖result_Euclidean‖_F), one sample per representation
    /// </summary>
    public void RunGeneratorConversionBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var coefficients = RandomSkew(_random, Dimensions, 1.0);
                var symmetric = RandomDense(_random, Dimensions, Dimensions) + RandomDense(_random, Dimensions, Dimensions).Transpose();
                var perturbed = coefficients + 1e-3 * symmetric;
                var smallRotor = ReferenceExp(0.2 * coefficients);
                var rotor = ReferenceExp(coefficients);

                foreach (var (name, other) in NamedOthers)
                {
                    var err = 0.0;

                    err += RelativeDeviation(
                        other.BivectorIsometryGeneratorFromCoefficientsMatrix(coefficients),
                        EuclideanSpace.BivectorIsometryGeneratorFromCoefficientsMatrix(coefficients));
                    err += RelativeDeviation(
                        other.BivectorCoefficientsFromIsometryGeneratorMatrix(coefficients),
                        EuclideanSpace.BivectorCoefficientsFromIsometryGeneratorMatrix(coefficients));
                    err += RelativeDeviation(
                        other.BivectorCoefficientsFromIsometryGeneratorMatrix(perturbed),
                        EuclideanSpace.BivectorCoefficientsFromIsometryGeneratorMatrix(perturbed));
                    err += RelativeDeviation(
                        other.BivectorCoefficientsMatrixFromRotorMatrix(smallRotor),
                        EuclideanSpace.BivectorCoefficientsMatrixFromRotorMatrix(smallRotor));
                    err += RelativeDeviation(
                        other.BivectorIsometryGeneratorMatrixFromRotorMatrix(rotor),
                        EuclideanSpace.BivectorIsometryGeneratorMatrixFromRotorMatrix(rotor));

                    statistics[name].Add(err);
                }
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Generator Conversion & Rotor Logarithms vs Euclidean (relative deviations)", statistics);
    }


    // ---------------------------------------------------------------------
    // 14. Eigenspace decompositions
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies GetStandardEigenspaces, GetInvariantEigenspaces and GetGeneralizedEigenspaces return the
    /// same decomposition as the Euclidean class on a random linear map and on a defective map (a 2×2
    /// Jordan block at 0.5 under a random orthogonal similarity): eigenvalues must match pairwise within
    /// 10⁻⁶ and the paired subspaces must have the same dimensions, weights and spans.
    /// Error = unmatched eigenvalues (1 each) + subspace mismatches of the matched pairs,
    /// one sample per representation
    /// </summary>
    public void RunEigenspacesBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var map = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
                var defective = DefectiveMap();

                statistics["Canonical"].Add(EigenspaceErrors(CanonicalSpace, map) + EigenspaceErrors(CanonicalSpace, defective));
                statistics["Sylvester"].Add(EigenspaceErrors(SylvesterSpace, map) + EigenspaceErrors(SylvesterSpace, defective));
                statistics["Witt"].Add(EigenspaceErrors(WittSpace, map) + EigenspaceErrors(WittSpace, defective));
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Eigenspace Decompositions vs Euclidean (eigenvalue pairs + subspace mismatches)", statistics);
    }

    /// <summary>Runs one decomposition set of <see cref="RunEigenspacesBenchmark"/> for one representation.</summary>
    private double EigenspaceErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        Matrix<double> linearMap)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var err = 0.0;

        err += EigenspaceMismatch(EuclideanSpace.GetStandardEigenspaces(linearMap), space.GetStandardEigenspaces(linearMap));
        err += EigenspaceMismatch(EuclideanSpace.GetInvariantEigenspaces(linearMap), space.GetInvariantEigenspaces(linearMap));
        err += EigenspaceMismatch(EuclideanSpace.GetGeneralizedEigenspaces(linearMap), space.GetGeneralizedEigenspaces(linearMap));

        return err;
    }

    /// <summary>
    /// Greedily pairs each expected eigenvalue with an unused actual key within 10⁻⁶ (relative to the
    /// eigenvalue magnitude) and compares the paired subspaces; unpaired keys count 1 each.
    /// </summary>
    private static double EigenspaceMismatch<TExpectedSubspace, TActualSubspace>(
        Dictionary<System.Numerics.Complex, TExpectedSubspace> expected,
        Dictionary<System.Numerics.Complex, TActualSubspace> actual)
        where TExpectedSubspace : QuadraticSubspaceBase
        where TActualSubspace : QuadraticSubspaceBase
    {
        var err = 0.0;
        var actualEntries = actual.ToList();
        var used = new bool[actualEntries.Count];

        foreach (var (lambda, expectedSubspace) in expected)
        {
            var tolerance = 1e-6 * Math.Max(1.0, System.Numerics.Complex.Abs(lambda));

            var index = -1;
            for (var j = 0; j < actualEntries.Count; j++)
            {
                if (used[j]) continue;
                if (System.Numerics.Complex.Abs(actualEntries[j].Key - lambda) <= tolerance)
                {
                    index = j;
                    break;
                }
            }

            if (index < 0)
            {
                err += 1.0;
                continue;
            }

            used[index] = true;
            err += SubspaceMismatch(actualEntries[index].Value, expectedSubspace);
        }

        for (var j = 0; j < actualEntries.Count; j++)
            if (!used[j]) err += 1.0;

        return err;
    }


    // ---------------------------------------------------------------------
    // 15. Random generators
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the random generators produce identical results in every representation when driven by
    /// identically seeded Random instances (the generators are documented to delegate to a shared kernel,
    /// so the drawn stream and the result must be the same): RandomScalar, RandomVector,
    /// RandomBivectorSubspace, RandomHyperplane, RandomSubspace(grade), RandomBivector,
    /// RandomBivectorIsometryGeneratorMatrix, RandomOrthonormalMatrix(rng) (bit-for-bit) and
    /// RandomSimilitude(rng, k, s) (matrix, ScalingFactor, reflection normals). The parameterless
    /// RandomOrthonormalMatrix() has no shared seed and cannot be compared class against class; only its
    /// isometry property is checked there.
    /// Error = bit mismatches of weights / bases / coefficients + relative deviations + wrong isometry,
    /// one sample per representation
    /// </summary>
    public void RunRandomGeneratorBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var grade = Math.Min(2, Math.Max(1, Dimensions - 1));

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                statistics["Canonical"].Add(RandomGeneratorErrors(CanonicalSpace, trial, grade));
                statistics["Sylvester"].Add(RandomGeneratorErrors(SylvesterSpace, trial, grade));
                statistics["Witt"].Add(RandomGeneratorErrors(WittSpace, trial, grade));
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Random Generators vs Euclidean (same seed: bit mismatches + deviations)", statistics);
    }

    /// <summary>Runs one trial of <see cref="RunRandomGeneratorBenchmark"/> for one representation.</summary>
    private double RandomGeneratorErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        int trial,
        int grade)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var seed = 7919 * (trial + 1) + Dimensions;
        var reflectionCount = Math.Max(1, Math.Min(Dimensions, 1 + trial % 3));
        var scale = 0.5 + _random.NextDouble();
        var err = 0.0;

        // RandomScalar / RandomVector / RandomHyperplane / RandomSubspace(grade)
        err += space.RandomScalar(new Random(seed)).Weight == EuclideanSpace.RandomScalar(new Random(seed)).Weight ? 0.0 : 1.0;

        err += SubspaceBitMismatches(
            space.RandomVector(new Random(seed), -2.0, 3.0),
            EuclideanSpace.RandomVector(new Random(seed), -2.0, 3.0));

        if (Dimensions >= 2)
            err += SubspaceBitMismatches(
                space.RandomBivectorSubspace(new Random(seed)),
                EuclideanSpace.RandomBivectorSubspace(new Random(seed)));

        err += SubspaceBitMismatches(
            space.RandomHyperplane(new Random(seed)),
            EuclideanSpace.RandomHyperplane(new Random(seed)));

        err += SubspaceBitMismatches(
            space.RandomSubspace(grade, new Random(seed)),
            EuclideanSpace.RandomSubspace(grade, new Random(seed)));

        // RandomBivector: identical coefficients
        err += BitMismatches(
            space.RandomBivector(new Random(seed)).CoefficientsMatrix,
            EuclideanSpace.RandomBivector(new Random(seed)).CoefficientsMatrix);

        // RandomBivectorIsometryGeneratorMatrix / RandomOrthonormalMatrix(rng): identical matrices
        err += BitMismatches(
            space.RandomBivectorIsometryGeneratorMatrix(new Random(seed), -1.0, 1.0),
            EuclideanSpace.RandomBivectorIsometryGeneratorMatrix(new Random(seed), -1.0, 1.0));
        err += BitMismatches(
            space.RandomOrthonormalMatrix(new Random(seed), -1.0, 1.0),
            EuclideanSpace.RandomOrthonormalMatrix(new Random(seed), -1.0, 1.0));

        // RandomSimilitude: identical transformation, scale and normals
        var similitude = space.RandomSimilitude(new Random(seed), reflectionCount, scale);
        var similitudeExpected = EuclideanSpace.RandomSimilitude(new Random(seed), reflectionCount, scale);
        err += RelativeDeviation(similitude.GetSimilarityMatrix(), similitudeExpected.GetSimilarityMatrix());
        err += similitude.ScalingFactor == similitudeExpected.ScalingFactor ? 0.0 : 1.0;
        err += BitMismatches(similitude.ReflectionVectorsMatrix, similitudeExpected.ReflectionVectorsMatrix);

        // RandomOrthonormalMatrix() (no seed): no cross-comparison possible; check the isometry property.
        var unseeded = space.RandomOrthonormalMatrix();
        err += (unseeded.TransposeThisAndMultiply(unseeded) - DenseMatrix.CreateIdentity(Dimensions)).FrobeniusNorm() / Dimensions;

        return err;
    }


    // ---------------------------------------------------------------------
    // 16. Metric coordinate transforms and GA text export
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies GetMetricCoordinateTransform returns the same transform as the Euclidean class (the
    /// identity L for M = I, satisfying LᵀL = M), and that ToGaText and ToGaLaTeX produce exactly the
    /// same strings, both with the default and with explicit basis subscripts.
    /// Error = relative transform deviation + ‖LᵀL − M‖_F + 1 per differing text, one sample per representation
    /// </summary>
    public void RunCoordinateTransformTextBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var vector = _random.GetMathNetRealVector(Dimensions);

                statistics["Canonical"].Add(CoordinateTransformTextErrors(CanonicalSpace, vector));
                statistics["Sylvester"].Add(CoordinateTransformTextErrors(SylvesterSpace, vector));
                statistics["Witt"].Add(CoordinateTransformTextErrors(WittSpace, vector));
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Coordinate Transform & GA Text vs Euclidean (deviations + text mismatches)", statistics);
    }

    /// <summary>Runs one trial of <see cref="RunCoordinateTransformTextBenchmark"/> for one representation.</summary>
    private double CoordinateTransformTextErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        RealVector vector)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var err = 0.0;

        var transform = space.GetMetricCoordinateTransform();
        var expectedTransform = EuclideanSpace.GetMetricCoordinateTransform();

        if (transform is null || expectedTransform is null)
        {
            err += 1.0;
        }
        else
        {
            err += RelativeDeviation(transform, expectedTransform);
            err += (transform.TransposeThisAndMultiply(transform) - EuclideanSpace.GetMetricMatrix()).FrobeniusNorm();
        }

        err += space.ToGaText(vector) == EuclideanSpace.ToGaText(vector) ? 0.0 : 1.0;
        err += space.ToGaLaTeX(vector) == EuclideanSpace.ToGaLaTeX(vector) ? 0.0 : 1.0;

        // With explicit basis subscripts: the same labels must reach the same strings in every representation.
        var subscripts = Enumerable.Range(0, Dimensions).Select(i => $"e{i}").ToArray();
        err += space.ToGaText(vector, subscripts) == EuclideanSpace.ToGaText(vector, subscripts) ? 0.0 : 1.0;
        err += space.ToGaLaTeX(vector, subscripts) == EuclideanSpace.ToGaLaTeX(vector, subscripts) ? 0.0 : 1.0;

        return err;
    }


    // ---------------------------------------------------------------------
    // 17. Representation-specific members (NEW)
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the members that only one representation exposes. The Sylvester class carries its metric in a
    /// canonical base space linked by T = diag(√s)·Qᵀ; for the Euclidean metric s = 1 and Q = I, so T = I, and
    /// every base-space map — MapVectorToBaseSpace / MapVectorFromBaseSpace, MapColumnVectorsToBaseSpace /
    /// MapColumnVectorsFromBaseSpace, MapOperatorToBaseSpace / MapOperatorFromBaseSpace,
    /// MapBilinearFormToBaseSpace / MapBilinearFormFromBaseSpace, MapBivectorToBaseSpace /
    /// MapBivectorFromBaseSpace, and the MapToDiagonal / MapFromDiagonal aliases — must return its input
    /// bit-for-bit, and each To / From pair must compose to the identity. GetMetricOrthogonalBasis and
    /// GetMetricOrthogonalBasisViaMgs have no Euclidean counterpart either; they are checked against their
    /// contract: the returned columns must be mutually M-orthogonal (zero off-diagonal metric Gram entries) and
    /// span exactly the input columns. The Canonical and Witt classes expose no representation-specific public
    /// members beyond the layout data compared in the metric-data benchmark, so their measured error is zero by
    /// construction, which their line confirms.
    /// Error = bit mismatches of the identity maps + Gram off-diagonal residual + span mismatch,
    /// one sample per representation
    /// </summary>
    public void RunRepresentationSpecificApiBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var columns = Math.Min(Dimensions, 4);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var vector = _random.GetMathNetRealVector(Dimensions);
                var frame = RandomDense(_random, Dimensions, columns);
                var squareMap = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
                var bilinearForm = RandomDense(_random, Dimensions, Dimensions) + RandomDense(_random, Dimensions, Dimensions).Transpose();
                var bivectorMatrix = RandomSkew(_random, Dimensions, 1.0);

                var sylvesterErrors = SylvesterApiErrors(vector, frame, squareMap, bilinearForm, bivectorMatrix);

                // Canonical and Witt expose no representation-specific public members: zero by construction.
                statistics["Canonical"].Add(0.0);
                statistics["Sylvester"].Add(sylvesterErrors);
                statistics["Witt"].Add(0.0);
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Representation-Specific Members vs Euclidean Metric (identity maps + orthogonalization)", statistics);
    }

    /// <summary>Runs one trial of <see cref="RunRepresentationSpecificApiBenchmark"/> on the Sylvester class.</summary>
    private double SylvesterApiErrors(
        RealVector vector,
        Matrix<double> frame,
        Matrix<double> squareMap,
        Matrix<double> bilinearForm,
        Matrix<double> bivectorMatrix)
    {
        var err = 0.0;

        // The ten base-space maps: T = I for the Euclidean metric, so each must be the bit-exact identity.
        err += BitMismatches(SylvesterSpace.MapVectorToBaseSpace(vector), vector);
        err += BitMismatches(SylvesterSpace.MapVectorFromBaseSpace(vector), vector);
        err += BitMismatches(SylvesterSpace.MapColumnVectorsToBaseSpace(frame), frame);
        err += BitMismatches(SylvesterSpace.MapColumnVectorsFromBaseSpace(frame), frame);
        err += BitMismatches(SylvesterSpace.MapOperatorToBaseSpace(squareMap), squareMap);
        err += BitMismatches(SylvesterSpace.MapOperatorFromBaseSpace(squareMap), squareMap);
        err += BitMismatches(SylvesterSpace.MapBilinearFormToBaseSpace(bilinearForm), bilinearForm);
        err += BitMismatches(SylvesterSpace.MapBilinearFormFromBaseSpace(bilinearForm), bilinearForm);
        err += BitMismatches(SylvesterSpace.MapBivectorToBaseSpace(bivectorMatrix), bivectorMatrix);
        err += BitMismatches(SylvesterSpace.MapBivectorFromBaseSpace(bivectorMatrix), bivectorMatrix);

        // The MapToDiagonal / MapFromDiagonal aliases of the vector and column maps.
        err += BitMismatches(SylvesterSpace.MapToDiagonal(vector), vector);
        err += BitMismatches(SylvesterSpace.MapFromDiagonal(vector), vector);
        err += BitMismatches(SylvesterSpace.MapToDiagonal(frame), frame);
        err += BitMismatches(SylvesterSpace.MapFromDiagonal(frame), frame);

        // To / From round trips: each pair of maps must compose to the identity.
        err += BitMismatches(
            SylvesterSpace.MapVectorFromBaseSpace(SylvesterSpace.MapVectorToBaseSpace(vector)), vector);
        err += BitMismatches(
            SylvesterSpace.MapColumnVectorsFromBaseSpace(SylvesterSpace.MapColumnVectorsToBaseSpace(frame)), frame);
        err += BitMismatches(
            SylvesterSpace.MapOperatorFromBaseSpace(SylvesterSpace.MapOperatorToBaseSpace(squareMap)), squareMap);

        // Metric orthogonalization: mutually M-orthogonal columns spanning the input columns.
        err += MetricOrthogonalizationErrors(SylvesterSpace.GetMetricOrthogonalBasis(frame), frame);
        err += MetricOrthogonalizationErrors(SylvesterSpace.GetMetricOrthogonalBasisViaMgs(frame), frame);

        return err;
    }

    /// <summary>
    /// Contract check of one metric-orthogonalized basis: the off-diagonal entries of its metric Gram matrix
    /// (which must vanish for mutually M-orthogonal columns) plus the span mismatch against the input columns
    /// (which the orthogonalization must preserve).
    /// </summary>
    private double MetricOrthogonalizationErrors(Matrix<double> orthogonalBasis, Matrix<double> basis)
    {
        var gram = SylvesterSpace.GetMetricGramMatrix(orthogonalBasis);

        var offDiagonal = 0.0;
        for (var i = 0; i < gram.RowCount; i++)
            for (var j = 0; j < i; j++)
                offDiagonal += Math.Abs(gram[i, j]);

        return offDiagonal + SpanMismatch(orthogonalBasis, basis);
    }


    // ---------------------------------------------------------------------
    // Shared inputs of the generic per-representation helpers
    // ---------------------------------------------------------------------

    /// <summary>Inputs of <see cref="SubspaceConstructionErrors"/>, drawn once per trial in user coordinates.</summary>
    private readonly record struct SubspaceInputs(
        double Weight,
        RealVector Vector,
        RealVector SecondVector,
        RealVector Normal,
        double[] VectorArray,
        double[] ShortArray,
        Matrix<double> Basis,
        Matrix<double> OrthonormalBasis,
        Matrix<double> PlaneSkewMatrix);

    /// <summary>Inputs of <see cref="BivectorConstructionErrors"/>.</summary>
    private readonly record struct BivectorInputs(
        Matrix<double> Coefficients,
        Matrix<double> Rotor,
        RealVector U,
        RealVector V,
        double PlaneWeight);

    /// <summary>Inputs of <see cref="SimilitudeConstructionErrors"/>.</summary>
    private readonly record struct SimilitudeInputs(
        double Scale,
        double PlaneWeight,
        RealVector U,
        RealVector V,
        Matrix<double> Generator,
        Matrix<double> PlaneSkew,
        Matrix<double> Normals,
        Matrix<double> Rotor,
        Matrix<double> Improper);


    // ---------------------------------------------------------------------
    // Reference implementations (independent of the code under test)
    // ---------------------------------------------------------------------

    /// <summary>
    /// exp(A) by scaling and squaring a Taylor series: A is scaled by 2⁻ˢ so that ‖A·2⁻ˢ‖₁ ≤ ½, the series
    /// is summed until the next term is negligible, and the result is squared s times.
    /// </summary>
    private static Matrix<double> ReferenceExp(Matrix<double> a)
    {
        var n = a.RowCount;
        var norm = a.L1Norm();

        var squarings = norm > 0.5 ? (int)Math.Ceiling(Math.Log2(norm / 0.5)) : 0;
        var scaled = a / Math.Pow(2.0, squarings);

        Matrix<double> result = DenseMatrix.CreateIdentity(n);
        Matrix<double> term = DenseMatrix.CreateIdentity(n);

        for (var k = 1; k <= 40; k++)
        {
            term = term * scaled / k;
            result += term;

            if (term.FrobeniusNorm() <= 1e-18 * result.FrobeniusNorm())
                break;
        }

        for (var i = 0; i < squarings; i++)
            result *= result;

        return result;
    }

    /// <summary>H(n₀)·H(n₁)⋯H(n_{k−1}) with H(n) = I − 2nnᵀ/(nᵀn) (Euclidean hyperplane reflections).</summary>
    private Matrix<double> ReferenceReflectionProduct(Matrix<double> normals)
    {
        var result = DenseMatrix.CreateIdentity(Dimensions);

        for (var c = 0; c < normals.ColumnCount; c++)
        {
            var normal = normals.Column(c);
            var reflection = DenseMatrix.CreateIdentity(Dimensions)
                             - (2.0 / normal.DotProduct(normal)) * normal.OuterProduct(normal);
            result *= reflection.ToDense();
        }

        return result;
    }

    /// <summary>Uniform skew matrix scaled to the given Frobenius norm.</summary>
    private static DenseMatrix RandomSkew(Random random, int n, double frobeniusNorm)
    {
        var c = new DenseMatrix(n, n);
        for (var j = 1; j < n; j++)
            for (var i = 0; i < j; i++)
            {
                var x = 2.0 * random.NextDouble() - 1.0;
                c[i, j] = x;
                c[j, i] = -x;
            }

        var norm = c.FrobeniusNorm();
        if (norm > 0.0)
            c.Multiply(frobeniusNorm / norm, c);

        return c;
    }

    /// <summary>Uniform matrix with entries in [−1, 1].</summary>
    private static DenseMatrix RandomDense(Random random, int rows, int columns)
    {
        var a = new DenseMatrix(rows, columns);
        for (var j = 0; j < columns; j++)
            for (var i = 0; i < rows; i++)
                a[i, j] = 2.0 * random.NextDouble() - 1.0;

        return a;
    }

    /// <summary>Random entries of random sign and magnitude 10^[−8, 8]: summation-order differences become visible.</summary>
    private static double[] RandomWideRangeArray(Random random, int n)
    {
        var values = new double[n];
        for (var i = 0; i < n; i++)
        {
            var sign = random.Next(2) == 0 ? -1.0 : 1.0;
            values[i] = sign * (0.5 + random.NextDouble()) * Math.Pow(10.0, 16.0 * random.NextDouble() - 8.0);
        }

        return values;
    }

    /// <summary>det of the k×k submatrix of rows in mask (ascending), all k columns; 1 for k = 0.</summary>
    private static double Minor(Matrix<double> basis, ulong mask, int k)
    {
        if (k == 0)
            return 1.0;

        var rows = new int[k];
        var count = 0;
        for (var i = 0; i < 64 && count < k; i++)
            if ((mask & (1UL << i)) != 0)
                rows[count++] = i;

        var sub = new DenseMatrix(k, k);
        for (var c = 0; c < k; c++)
            for (var r = 0; r < k; r++)
                sub[r, c] = basis[rows[r], c];

        return sub.Determinant();
    }

    /// <summary>
    /// Q·J·Qᵀ with J upper triangular: a 2×2 Jordan block at 0.5 followed by the distinct eigenvalues
    /// 2, 3, …, and Q a random orthogonal matrix. The eigenvalue 0.5 has algebraic multiplicity 2 and
    /// geometric multiplicity 1.
    /// </summary>
    private Matrix<double> DefectiveMap()
    {
        var n = Dimensions;
        var j = new DenseMatrix(n, n);

        j[0, 0] = 0.5;
        if (n >= 2)
        {
            j[1, 1] = 0.5;
            j[0, 1] = 1.0;
        }

        for (var i = 2; i < n; i++)
            j[i, i] = i;

        var q = _random.GetMathNetOrthogonalMatrix(n);
        return q * j.TransposeAndMultiply(q);
    }


    // ---------------------------------------------------------------------
    // Comparison helpers
    // ---------------------------------------------------------------------

    /// <summary>‖actual − expected‖_F / max(1, ‖expected‖_F): 0 exactly when the matrices are identical.</summary>
    private static double RelativeDeviation(Matrix<double> actual, Matrix<double> expected)
        => (actual - expected).FrobeniusNorm() / Math.Max(1.0, expected.FrobeniusNorm());

    /// <summary>‖actual − expected‖₂ / max(1, ‖expected‖₂): 0 exactly when the vectors are identical.</summary>
    private static double RelativeDeviation(Vector<double> actual, Vector<double> expected)
        => (actual - expected).L2Norm() / Math.Max(1.0, expected.L2Norm());

    /// <summary>|actual − expected| / max(1, |expected|).</summary>
    private static double RelativeDeviation(double actual, double expected)
        => Math.Abs(actual - expected) / Math.Max(1.0, Math.Abs(expected));

    /// <summary>Number of entries of two matrices that differ in any bit (plus the size difference).</summary>
    private static double BitMismatches(Matrix<double> a, Matrix<double> b)
    {
        if (a.RowCount != b.RowCount || a.ColumnCount != b.ColumnCount)
            return 1.0 + Math.Max(a.RowCount * a.ColumnCount, b.RowCount * b.ColumnCount);

        var mismatches = 0.0;
        for (var j = 0; j < a.ColumnCount; j++)
        for (var i = 0; i < a.RowCount; i++)
            if (a[i, j] != b[i, j]) mismatches += 1.0;

        return mismatches;
    }

    /// <summary>Number of entries of two vectors that differ in any bit (plus the size difference).</summary>
    private static double BitMismatches(Vector<double> a, Vector<double> b)
    {
        if (a.Count != b.Count)
            return 1.0 + Math.Max(a.Count, b.Count);

        var mismatches = 0.0;
        for (var i = 0; i < a.Count; i++)
            if (a[i] != b[i]) mismatches += 1.0;

        return mismatches;
    }

    /// <summary>
    /// Residual of span equality: ‖(I − P_B)X‖/‖X‖ + ‖(I − P_X)B‖/‖B‖ (+1 if the dimensions differ).
    /// </summary>
    private static double SpanMismatch(Matrix<double> basis, Matrix<double> expected)
    {
        if (basis.ColumnCount != expected.ColumnCount)
            return 1.0;

        if (expected.ColumnCount == 0)
            return 0.0;

        static double Residual(Matrix<double> b, Matrix<double> x)
            => (x - b * (b.PseudoInverse() * x)).FrobeniusNorm() / Math.Max(x.FrobeniusNorm(), double.Epsilon);

        return Residual(basis, expected) + Residual(expected, basis);
    }

    /// <summary>
    /// Subspace equality: dimension mismatch + relative weight deviation + span mismatch of the bases
    /// (the basis itself may be any orthonormal basis of the span).
    /// </summary>
    private static double SubspaceMismatch(QuadraticSubspaceBase actual, QuadraticSubspaceBase expected)
    {
        return (actual.SubspaceDimensions == expected.SubspaceDimensions ? 0.0 : 1.0)
             + RelativeDeviation(actual.Weight, expected.Weight)
             + SpanMismatch(actual.BasisMatrix, expected.BasisMatrix);
    }

    /// <summary>
    /// Bit-level subspace comparison: dimension mismatch + weight difference + basis entry mismatches
    /// (0 wherever the construction goes through the shared kernel).
    /// </summary>
    private static double SubspaceBitMismatches(QuadraticSubspaceBase actual, QuadraticSubspaceBase expected)
    {
        return (actual.SubspaceDimensions == expected.SubspaceDimensions ? 0.0 : 1.0)
             + (actual.Weight == expected.Weight ? 0.0 : 1.0)
             + BitMismatches(actual.BasisMatrix, expected.BasisMatrix);
    }


    /// <summary>
    /// True when the action throws. Used to compare the accept / reject decisions of the void validation
    /// member (ValidateFramePair) between the representations and the Euclidean class.
    /// </summary>
    private static bool Throws(Action action)
    {
        try { action(); }
        catch { return true; }
        return false;
    }


    // ---------------------------------------------------------------------
    // Reporting
    // ---------------------------------------------------------------------

    /// <summary>
    /// One <see cref="DataStatistics"/> per compared representation, so the error of each space kind
    /// against the Euclidean class is measured and displayed separately.
    /// </summary>
    private sealed class PerSpaceStatistics(int capacity)
    {
        public Dictionary<string, DataStatistics> Items { get; }
            = new(StringComparer.Ordinal)
            {
                { "Canonical", new DataStatistics(capacity) },
                { "Sylvester", new DataStatistics(capacity) },
                { "Witt", new DataStatistics(capacity) }
            };

        public DataStatistics this[string name]
            => Items[name];

        /// <summary>Adds the same value to every representation's statistics (exception path).</summary>
        public void AddAll(double value)
        {
            foreach (var stats in Items.Values)
                stats.Add(value);
        }
    }

    /// <summary>
    /// Prints the measured error of each compared representation on its own line — always, also when the
    /// error is zero, so the actual agreement of every space kind with the Euclidean class is visible.
    /// A representation whose maximum error exceeds DisplayTolerance is flagged.
    /// </summary>
    private void PrintResults(string testName, PerSpaceStatistics statistics)
    {
        Console.WriteLine($"\nDimension: {Dimensions}, [{testName}]");

        foreach (var (name, _) in NamedOthers)
        {
            var stats = statistics[name];
            var maxError = stats.GetMax();
            var flag = maxError > DisplayTolerance ? "  [> display tolerance]" : string.Empty;

            Console.WriteLine(
                $"  {name,-9} | min {stats.GetMin(),12:E5} | median {stats.GetMedian(),12:E5} | max {maxError,12:E5} | outlier-ratio {stats.GetModifiedZScoreOutlierRatio(),9:E5}{flag}");
        }

        Console.WriteLine();
    }
}
