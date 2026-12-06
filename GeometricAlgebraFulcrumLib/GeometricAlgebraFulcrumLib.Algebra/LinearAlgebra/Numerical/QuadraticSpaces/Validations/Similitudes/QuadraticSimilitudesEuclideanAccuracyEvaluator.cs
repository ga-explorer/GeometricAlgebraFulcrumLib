using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Similitudes;

using RealMatrix = Matrix<double>;
using RealVector = Vector<double>;

/// <summary>
/// Cross-representation accuracy evaluator for the Euclidean metric, operating on similitude classes:
/// EuclideanSimilitude, CanonicalSimilitude, SylvesterSimilitude and WittSimilitude over EuclideanQuadraticSpace(n),
/// CanonicalQuadraticSpace.Euclidean(n), SylvesterQuadraticSpace.Euclidean(n) and WittQuadraticSpace.Euclidean(n).
/// All four carry the metric M = I, so every similitude computation they expose must agree with the Euclidean class.
/// Each trial draws one set of inputs (reflection normals, scales, skew coefficients, a rotation, a two-frame, vectors,
/// a block of columns, a hyperplane normal and a seed) and feeds identical data to the Euclidean class and to each of
/// the three representations. Errors are kept per representation; exceptions and non-finite errors are counted and
/// reported with their first message rather than folded into the statistics.
/// Covered: construction and the structural accessors, including the normal indexer, the enumeration of the normals
/// and GetReflectionVector at every index; the identity, isometry, similarity, bivector-based and random factories;
/// vector, column-block (both overloads), subspace and bivector mappings; hyperplane and subspace reflections,
/// including the single-index reflection hyperplane accessor, and the normalisation of reflections; composition,
/// inverse, conjugation, the operators and the normalisation of reflections; the rotation predicates, the bivector
/// logarithm and its round trip; the invariant vector and bivector subspaces; and the Euclidean-only
/// GetPrimaryRotationAngle, which is checked against an independent eigenvalue reference, including its NaN result
/// on an odd number of reflections.
/// Not covered, because it has no counterpart on the other three classes: the complex-valued eigen-decompositions
/// GetStandardEigenspaces (covered indirectly through the invariant subspace methods), GetGeneralizedEigenspaces and
/// GetEigenvectors, whose results are not real; the internal error-free kernels of SimilitudeAccuracy, which belong
/// in unit tests of their own.
/// </summary>
public sealed class QuadraticSimilitudesEuclideanAccuracyEvaluator
{
    private static readonly string[] RepresentationNames = ["Canonical", "Sylvester", "Witt"];

    private readonly Random _random;

    /// <summary>Creates an evaluator for similitudes of the given dimension (at least two).</summary>
    public QuadraticSimilitudesEuclideanAccuracyEvaluator(int dimensions, int trials = 1000, int seed = 42)
    {
        if (dimensions < 2)
            throw new ArgumentOutOfRangeException(nameof(dimensions), "Similitude frames require at least two dimensions.");
        if (trials <= 0)
            throw new ArgumentOutOfRangeException(nameof(trials), "The number of trials must be positive.");

        Dimensions = dimensions;
        Trials = trials;
        _random = new Random(seed + dimensions);

        EuclideanSpace = EuclideanQuadraticSpace.Euclidean(dimensions);
        CanonicalSpace = CanonicalQuadraticSpace.Euclidean(dimensions);
        SylvesterSpace = SylvesterQuadraticSpace.Euclidean(dimensions);
        WittSpace = WittQuadraticSpace.Euclidean(dimensions);
    }

    /// <summary>The reference space: every computation of the other three is compared against this one.</summary>
    public EuclideanQuadraticSpace EuclideanSpace { get; }

    public CanonicalQuadraticSpace CanonicalSpace { get; }

    public SylvesterQuadraticSpace SylvesterSpace { get; }

    public WittQuadraticSpace WittSpace { get; }

    public int Dimensions { get; }

    public int Trials { get; }

    /// <summary>Errors above this value are flagged on the printed line.</summary>
    public double DisplayTolerance { get; set; } = 1e-7;

    /// <summary>Runs the full benchmark suite for each dimension in the list.</summary>
    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
            new QuadraticSimilitudesEuclideanAccuracyEvaluator(n, trials, seed).RunFullBenchmark();
    }

    /// <summary>Runs the full benchmark suite for every dimension from <paramref name="minDimensions"/> to <paramref name="maxDimensions"/>.</summary>
    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 13)
    {
        var dimensionsList = Enumerable.Range(minDimensions, maxDimensions - minDimensions + 1).ToArray();
        RunFullBenchmarks(dimensionsList, trials, seed);
    }

    /// <summary>Runs all eight benchmark sections for this dimension and prints one block per section.</summary>
    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: Euclidean Metric Cross-Representation, Similitudes (dim={Dimensions}) over {Trials} trials ---");
        Console.WriteLine("    EuclideanSimilitude vs CanonicalSimilitude / SylvesterSimilitude / WittSimilitude");
        Console.WriteLine();

        RunConstructionBenchmark();
        RunFactoryBenchmark();
        RunMappingBenchmark();
        RunReflectionBenchmark();
        RunCompositionBenchmark();
        RunLogarithmBenchmark();
        RunInvariantSubspaceBenchmark();
        RunRotationAngleBenchmark();
    }

    // ---------------------------------------------------------------------
    // 1. Construction and structural accessors
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies a similitude built from reflection normals agrees with the Euclidean class in its structure: the
    /// reflection count, the dimension, the proper-rotation flag, the scale, the normal matrix, the column accessor
    /// at every index, the normal indexer, the enumeration of the normals, and the isometry and similarity matrices.
    /// Error = mismatches + relative deviations, one sample per representation.
    /// </summary>
    public void RunConstructionBenchmark()
    {
        var statistics = new RepresentationStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var inputs = DrawInputs();
            Record(statistics, "Canonical", () => ConstructionErrors(CanonicalSpace, inputs));
            Record(statistics, "Sylvester", () => ConstructionErrors(SylvesterSpace, inputs));
            Record(statistics, "Witt", () => ConstructionErrors(WittSpace, inputs));
        }

        PrintResults("Construction & Structural Accessors vs Euclidean (mismatches + deviations)", statistics);
    }

    private double ConstructionErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        SimilitudeInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var similitude = space.Similitude(inputs.Normals.Clone(), inputs.Scale);
        var expected = EuclideanSpace.Similitude(inputs.Normals.Clone(), inputs.Scale);

        var err = 0.0;
        err += Flag(similitude.Count == expected.Count);
        err += Flag(similitude.SpaceDimensions == expected.SpaceDimensions);
        err += Flag(similitude.IsProperRotation == expected.IsProperRotation);
        err += RelativeDeviation(similitude.ScalingFactor, expected.ScalingFactor);
        err += RelativeDeviation(similitude.GetReflectionVectorsMatrix(), expected.GetReflectionVectorsMatrix());

        // Column access: every index through both the indexer and GetReflectionVector, not only the first normal.
        for (var i = 0; i < Math.Min(similitude.Count, expected.Count); i++)
        {
            err += RelativeDeviation(similitude[i], expected[i]);
            err += RelativeDeviation(similitude.GetReflectionVector(i), expected.GetReflectionVector(i));
        }

        // Enumeration: the read-only list enumerates the same normals, in index order.
        var normals = similitude.ToList();
        var expectedNormals = expected.ToList();
        err += Flag(normals.Count == expectedNormals.Count);
        for (var i = 0; i < Math.Min(normals.Count, expectedNormals.Count); i++)
            err += RelativeDeviation(normals[i], expectedNormals[i]);

        err += RelativeDeviation(similitude.GetIsometryMatrix(), expected.GetIsometryMatrix());
        err += RelativeDeviation(similitude.GetSimilarityMatrix(), expected.GetSimilarityMatrix());
        return err;
    }

    // ---------------------------------------------------------------------
    // 2. Factories
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the factories agree with the Euclidean class: IdentitySimilitude, SimilitudeFromIsometryMatrix,
    /// SimilitudeFromSimilarityMatrix, the bivector-based factories (from coefficients, from an isometry generator,
    /// from a bivector, from a subspace) and RandomSimilitude with an identically seeded generator. Error = sum of
    /// relative deviations of the resulting similarity matrices, one sample per representation.
    /// </summary>
    public void RunFactoryBenchmark()
    {
        var statistics = new RepresentationStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var inputs = DrawInputs();
            Record(statistics, "Canonical", () => FactoryErrors(CanonicalSpace, inputs));
            Record(statistics, "Sylvester", () => FactoryErrors(SylvesterSpace, inputs));
            Record(statistics, "Witt", () => FactoryErrors(WittSpace, inputs));
        }

        PrintResults("Factories vs Euclidean (relative deviations of similarity matrices)", statistics);
    }

    private double FactoryErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        SimilitudeInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var bivector = space.BivectorFromCoefficientsMatrix(inputs.Skew.Clone());
        var expectedBivector = EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.Skew.Clone());
        var subspace = space.Subspace(inputs.Frame.Clone(), inputs.Scale);
        var expectedSubspace = EuclideanSpace.Subspace(inputs.Frame.Clone(), inputs.Scale);

        // A random similitude takes between 1 and the space dimension many reflections.
        var randomReflections = Math.Min(3, Dimensions);

        var err = 0.0;
        err += RelativeDeviation(space.IdentitySimilitude(inputs.Scale).GetSimilarityMatrix(),
                                 EuclideanSpace.IdentitySimilitude(inputs.Scale).GetSimilarityMatrix());
        err += RelativeDeviation(space.SimilitudeFromIsometryMatrix(inputs.Rotation.Clone(), inputs.Scale).GetSimilarityMatrix(),
                                 EuclideanSpace.SimilitudeFromIsometryMatrix(inputs.Rotation.Clone(), inputs.Scale).GetSimilarityMatrix());
        err += RelativeDeviation(space.SimilitudeFromSimilarityMatrix((inputs.Rotation * inputs.Scale).Clone()).GetSimilarityMatrix(),
                                 EuclideanSpace.SimilitudeFromSimilarityMatrix((inputs.Rotation * inputs.Scale).Clone()).GetSimilarityMatrix());
        err += RelativeDeviation(space.SimilitudeFromBivectorCoefficientsMatrix(inputs.Skew.Clone()).GetSimilarityMatrix(),
                                 EuclideanSpace.SimilitudeFromBivectorCoefficientsMatrix(inputs.Skew.Clone()).GetSimilarityMatrix());
        err += RelativeDeviation(space.SimilitudeFromBivectorIsometryGeneratorMatrix(inputs.Skew.Clone()).GetSimilarityMatrix(),
                                 EuclideanSpace.SimilitudeFromBivectorIsometryGeneratorMatrix(inputs.Skew.Clone()).GetSimilarityMatrix());
        err += RelativeDeviation(space.SimilitudeFromBivector(bivector).GetSimilarityMatrix(),
                                 EuclideanSpace.SimilitudeFromBivector(expectedBivector).GetSimilarityMatrix());
        err += RelativeDeviation(space.SimilitudeFromBivector(subspace, inputs.Scale).GetSimilarityMatrix(),
                                 EuclideanSpace.SimilitudeFromBivector(expectedSubspace, inputs.Scale).GetSimilarityMatrix());
        err += RelativeDeviation(space.RandomSimilitude(new Random(inputs.Seed), randomReflections, inputs.Scale).GetSimilarityMatrix(),
                                 EuclideanSpace.RandomSimilitude(new Random(inputs.Seed), randomReflections, inputs.Scale).GetSimilarityMatrix());
        return err;
    }

    // ---------------------------------------------------------------------
    // 3. Mappings of vectors, column blocks, subspaces and bivectors
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the mappings agree with the Euclidean class: MapVector (returning and writing into an output),
    /// MapColumnVectors (returning and writing into an output), MapSubspace (compared by span and weight),
    /// MapBivector (compared by coefficients) and WithScalingFactor (compared by similarity matrix). Error = sum of
    /// relative deviations and span mismatches, one sample per representation.
    /// </summary>
    public void RunMappingBenchmark()
    {
        var statistics = new RepresentationStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var inputs = DrawInputs();
            Record(statistics, "Canonical", () => MappingErrors(CanonicalSpace, inputs));
            Record(statistics, "Sylvester", () => MappingErrors(SylvesterSpace, inputs));
            Record(statistics, "Witt", () => MappingErrors(WittSpace, inputs));
        }

        PrintResults("Vector, Block, Subspace & Bivector Mappings vs Euclidean (deviations + span mismatches)", statistics);
    }

    private double MappingErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        SimilitudeInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var similitude = space.Similitude(inputs.Normals.Clone(), inputs.Scale);
        var expected = EuclideanSpace.Similitude(inputs.Normals.Clone(), inputs.Scale);
        var bivector = space.BivectorFromCoefficientsMatrix(inputs.Skew.Clone());
        var expectedBivector = EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.Skew.Clone());
        var subspace = space.Subspace(inputs.Frame.Clone(), 1.0);
        var expectedSubspace = EuclideanSpace.Subspace(inputs.Frame.Clone(), 1.0);

        var err = 0.0;

        // Vectors: the returning overload and the output-parameter overload.
        err += RelativeDeviation(similitude.MapVector(inputs.Probe), expected.MapVector(inputs.Probe));

        RealVector output = new DenseVector(Dimensions);
        RealVector expectedOutput = new DenseVector(Dimensions);
        similitude.MapVector(inputs.Probe, output);
        expected.MapVector(inputs.Probe, expectedOutput);
        err += RelativeDeviation(output, expectedOutput);

        // Column block: the returning overload and the output-parameter overload.
        err += RelativeDeviation(similitude.MapColumnVectors(inputs.Block.Clone()),
                                 expected.MapColumnVectors(inputs.Block.Clone()));

        RealMatrix outputBlock = new DenseMatrix(Dimensions, inputs.Block.ColumnCount);
        RealMatrix expectedOutputBlock = new DenseMatrix(Dimensions, inputs.Block.ColumnCount);
        similitude.MapColumnVectors(inputs.Block.Clone(), outputBlock);
        expected.MapColumnVectors(inputs.Block.Clone(), expectedOutputBlock);
        err += RelativeDeviation(outputBlock, expectedOutputBlock);

        // Subspace, compared by span and weight, since the mapped basis may differ by an orthonormal change.
        err += SubspaceError(similitude.MapSubspace(subspace), expected.MapSubspace(expectedSubspace));

        // Bivector, compared by coefficients.
        err += RelativeDeviation(similitude.MapBivector(bivector).CoefficientsMatrix,
                                 expected.MapBivector(expectedBivector).CoefficientsMatrix);

        // Rescaling keeps the reflections and replaces the scale.
        err += RelativeDeviation(similitude.WithScalingFactor(inputs.Scale2).GetSimilarityMatrix(),
                                 expected.WithScalingFactor(inputs.Scale2).GetSimilarityMatrix());
        return err;
    }

    // ---------------------------------------------------------------------
    // 4. Reflections and hyperplanes
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the reflection family agrees with the Euclidean class: ReflectInHyperplane and ReflectInSubspace
    /// (compared by similarity matrix), the reflection hyperplanes by count and by span and weight, both through the
    /// plural accessor and through GetReflectionHyperplane at every index, and NormalizeReflections (compared by
    /// similarity matrix). Error = sum of deviations and mismatches, one sample per representation.
    /// </summary>
    public void RunReflectionBenchmark()
    {
        var statistics = new RepresentationStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var inputs = DrawInputs();
            Record(statistics, "Canonical", () => ReflectionErrors(CanonicalSpace, inputs));
            Record(statistics, "Sylvester", () => ReflectionErrors(SylvesterSpace, inputs));
            Record(statistics, "Witt", () => ReflectionErrors(WittSpace, inputs));
        }

        PrintResults("Reflections & Hyperplanes vs Euclidean (deviations + mismatches)", statistics);
    }

    private double ReflectionErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        SimilitudeInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var similitude = space.Similitude(inputs.Normals.Clone(), inputs.Scale);
        var expected = EuclideanSpace.Similitude(inputs.Normals.Clone(), inputs.Scale);
        var subspace = space.Subspace(inputs.Frame.Clone(), 1.0);
        var expectedSubspace = EuclideanSpace.Subspace(inputs.Frame.Clone(), 1.0);

        var err = 0.0;
        err += RelativeDeviation(similitude.ReflectInHyperplane(inputs.Normal).GetSimilarityMatrix(),
                                 expected.ReflectInHyperplane(inputs.Normal).GetSimilarityMatrix());
        err += RelativeDeviation(similitude.ReflectInSubspace(subspace).GetSimilarityMatrix(),
                                 expected.ReflectInSubspace(expectedSubspace).GetSimilarityMatrix());

        var hyperplanes = similitude.GetReflectionHyperplanes();
        var expectedHyperplanes = expected.GetReflectionHyperplanes();
        err += Flag(hyperplanes.Length == expectedHyperplanes.Length);
        for (var k = 0; k < Math.Min(hyperplanes.Length, expectedHyperplanes.Length); k++)
        {
            err += SubspaceError(hyperplanes[k], expectedHyperplanes[k]);

            // The single-index accessor, which must agree with the entry of the plural method.
            err += SubspaceError(similitude.GetReflectionHyperplane(k), expected.GetReflectionHyperplane(k));
        }

        err += RelativeDeviation(similitude.NormalizeReflections().GetSimilarityMatrix(),
                                 expected.NormalizeReflections().GetSimilarityMatrix());
        return err;
    }

    // ---------------------------------------------------------------------
    // 5. Composition, inverse, conjugation and operators
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies composition, inversion and conjugation agree with the Euclidean class: Compose, GetInverse,
    /// MapSimilitude and the operators. The operators are passed in as delegates, since generic code cannot apply them
    /// to a type parameter; their reference is Compose on the Euclidean class, which is what the operators call.
    /// The self-consistency check s·R·(s·R)⁻¹ = I is also included. Error = sum of relative deviations, one sample per
    /// representation.
    /// </summary>
    public void RunCompositionBenchmark()
    {
        var statistics = new RepresentationStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var inputs = DrawInputs();
            Record(statistics, "Canonical", () => CompositionErrors(CanonicalSpace, inputs,
                (x, y) => x * y, (x, y) => x / y));
            Record(statistics, "Sylvester", () => CompositionErrors(SylvesterSpace, inputs,
                (x, y) => x * y, (x, y) => x / y));
            Record(statistics, "Witt", () => CompositionErrors(WittSpace, inputs,
                (x, y) => x * y, (x, y) => x / y));
        }

        PrintResults("Composition, Inverse, Conjugation & Operators vs Euclidean (relative deviations)", statistics);
    }

    private double CompositionErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        SimilitudeInputs inputs,
        Func<TSimilitude, TSimilitude, TSimilitude> multiply,
        Func<TSimilitude, TSimilitude, TSimilitude> divide)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var similitude = space.Similitude(inputs.Normals.Clone(), inputs.Scale);
        var other = space.Similitude(inputs.Normals2.Clone(), inputs.Scale2);
        var expected = EuclideanSpace.Similitude(inputs.Normals.Clone(), inputs.Scale);
        var expectedOther = EuclideanSpace.Similitude(inputs.Normals2.Clone(), inputs.Scale2);

        var err = 0.0;

        // Composition and the operators.
        err += RelativeDeviation(similitude.Compose(other).GetSimilarityMatrix(),
                                 expected.Compose(expectedOther).GetSimilarityMatrix());
        err += RelativeDeviation(multiply(similitude, other).GetSimilarityMatrix(),
                                 expected.Compose(expectedOther).GetSimilarityMatrix());
        err += RelativeDeviation(divide(similitude, other).GetSimilarityMatrix(),
                                 expected.Compose(expectedOther.GetInverse()).GetSimilarityMatrix());

        // Inverse, and the identity check s·R·(s·R)⁻¹ = I.
        err += RelativeDeviation(similitude.GetInverse().GetSimilarityMatrix(),
                                 expected.GetInverse().GetSimilarityMatrix());
        err += RelativeDeviation(similitude.Compose(similitude.GetInverse()).GetSimilarityMatrix(),
                                 DenseMatrix.CreateIdentity(Dimensions));

        // Conjugation of one similitude by another.
        err += RelativeDeviation(similitude.MapSimilitude(other).GetSimilarityMatrix(),
                                 expected.MapSimilitude(expectedOther).GetSimilarityMatrix());
        return err;
    }

    // ---------------------------------------------------------------------
    // 6. Rotation predicates and logarithms
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the rotation predicates agree with the Euclidean class (IsRotation, IsScaledRotation,
    /// IsInIdentityComponent, HasBivectorLogarithm), and, where both classes report a logarithm, that GetLogarithmMatrix
    /// and GetLogarithmBivector agree and that the logarithm rebuilds the isometry part. Error = decision mismatches +
    /// relative deviations, one sample per representation.
    /// </summary>
    public void RunLogarithmBenchmark()
    {
        var statistics = new RepresentationStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var inputs = DrawInputs();
            Record(statistics, "Canonical", () => LogarithmErrors(CanonicalSpace, inputs));
            Record(statistics, "Sylvester", () => LogarithmErrors(SylvesterSpace, inputs));
            Record(statistics, "Witt", () => LogarithmErrors(WittSpace, inputs));
        }

        PrintResults("Rotation Predicates & Logarithms vs Euclidean (mismatches + deviations)", statistics);
    }

    private double LogarithmErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        SimilitudeInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        // A proper rotation drawn from the rotation input, scaled to one, so the logarithm predicates are exercised.
        var similitude = space.SimilitudeFromIsometryMatrix(inputs.Rotation.Clone(), 1.0);
        var expected = EuclideanSpace.SimilitudeFromIsometryMatrix(inputs.Rotation.Clone(), 1.0);

        var err = 0.0;
        err += Flag(similitude.IsRotation() == expected.IsRotation());
        err += Flag(similitude.IsScaledRotation() == expected.IsScaledRotation());
        err += Flag(similitude.IsInIdentityComponent() == expected.IsInIdentityComponent());
        err += Flag(similitude.HasBivectorLogarithm() == expected.HasBivectorLogarithm());

        // The logarithm is compared only where both classes report one; a decision mismatch is counted above.
        if (similitude.HasBivectorLogarithm() && expected.HasBivectorLogarithm())
        {
            var logarithm = similitude.GetLogarithmMatrix();
            err += RelativeDeviation(logarithm, expected.GetLogarithmMatrix());
            err += RelativeDeviation(similitude.GetLogarithmBivector().CoefficientsMatrix,
                                     expected.GetLogarithmBivector().CoefficientsMatrix);

            // Round trip: the logarithm, read back as an isometry generator, rebuilds the isometry part.
            var rebuilt = space.SimilitudeFromBivectorIsometryGeneratorMatrix(logarithm.Clone());
            err += RelativeDeviation(rebuilt.GetIsometryMatrix(), similitude.GetIsometryMatrix());
        }

        return err;
    }

    // ---------------------------------------------------------------------
    // 7. Invariant subspaces
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the invariant subspace family agrees with the Euclidean class: the counts of the invariant vector and
    /// bivector subspaces, that every subspace reported by a representation is invariant under its own similitude, and
    /// that IsInvariantSubspace agrees with the Euclidean decision on the frame. Error = count mismatches + invariance
    /// failures + decision mismatches, one sample per representation.
    /// </summary>
    public void RunInvariantSubspaceBenchmark()
    {
        var statistics = new RepresentationStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var inputs = DrawInputs();
            Record(statistics, "Canonical", () => InvariantSubspaceErrors(CanonicalSpace, inputs));
            Record(statistics, "Sylvester", () => InvariantSubspaceErrors(SylvesterSpace, inputs));
            Record(statistics, "Witt", () => InvariantSubspaceErrors(WittSpace, inputs));
        }

        PrintResults("Invariant Subspaces vs Euclidean (count mismatches + invariance failures)", statistics);
    }

    private double InvariantSubspaceErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        SimilitudeInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var similitude = space.Similitude(inputs.Normals.Clone(), inputs.Scale);
        var expected = EuclideanSpace.Similitude(inputs.Normals.Clone(), inputs.Scale);
        var subspace = space.Subspace(inputs.Frame.Clone(), 1.0);
        var expectedSubspace = EuclideanSpace.Subspace(inputs.Frame.Clone(), 1.0);

        var err = 0.0;
        err += Flag(similitude.IsInvariantSubspace(subspace) == expected.IsInvariantSubspace(expectedSubspace));

        var vectorSubspaces = similitude.GetInvariantVectorSubspaces();
        var expectedVectorSubspaces = expected.GetInvariantVectorSubspaces();
        err += Flag(vectorSubspaces.Count == expectedVectorSubspaces.Count);
        foreach (var invariant in vectorSubspaces)
            err += similitude.IsInvariantSubspace(invariant) ? 0.0 : 1.0;

        var bivectorSubspaces = similitude.GetInvariantBivectorSubspaces();
        var expectedBivectorSubspaces = expected.GetInvariantBivectorSubspaces();
        err += Flag(bivectorSubspaces.Count == expectedBivectorSubspaces.Count);
        foreach (var invariant in bivectorSubspaces)
            err += similitude.IsInvariantSubspace(invariant) ? 0.0 : 1.0;

        return err;
    }

    // ---------------------------------------------------------------------
    // 8. The Euclidean-only principal rotation angle
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies GetPrimaryRotationAngle on the Euclidean class against an independent reference: the largest angle
    /// atan2(|Im λ|, Re λ) over the complex eigenvalue pairs of the isometry matrix, which is the largest rotation rate
    /// among the planes of the rotation. The method is defined on the Euclidean class only, so this section reports a
    /// single line instead of one per representation. The odd-reflection case, which must return NaN, and the even case
    /// are both exercised; the odd case is drawn from the random reflection normals, whose count is odd half the time.
    /// Error = NaN mismatches + relative deviations, one sample per trial.
    /// </summary>
    public void RunRotationAngleBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var successes = 0;
        var failures = 0;
        var firstFailure = string.Empty;

        for (var trial = 0; trial < Trials; trial++)
        {
            var inputs = DrawInputs();
            try
            {
                var error = RotationAngleErrors(inputs);
                if (!double.IsFinite(error))
                    throw new InvalidOperationException("Non-finite error value.");

                statistics.Add(error);
                successes++;
            }
            catch (Exception exception)
            {
                failures++;
                if (firstFailure.Length == 0)
                    firstFailure = $"{exception.GetType().Name}: {exception.Message}";
            }
        }

        Console.WriteLine($"\nDimension: {Dimensions}, [GetPrimaryRotationAngle on Euclidean vs Eigenvalue Reference (mismatches + deviations)]");

        if (successes == 0)
        {
            Console.WriteLine($"  {"Euclidean",-9} | no successful trials, {failures} failed: {firstFailure}");
        }
        else
        {
            var maxError = statistics.GetMax();
            var flag = maxError > DisplayTolerance ? "  [> display tolerance]" : string.Empty;
            var failureNote = failures > 0 ? $"  [{failures} failed, first: {firstFailure}]" : string.Empty;

            Console.WriteLine(
                $"  {"Euclidean",-9} | min {statistics.GetMin(),12:E5} | median {statistics.GetMedian(),12:E5} | max {maxError,12:E5} | outlier-ratio {statistics.GetModifiedZScoreOutlierRatio(),9:E5}{flag}{failureNote}");
        }

        Console.WriteLine();
    }

    private double RotationAngleErrors(SimilitudeInputs inputs)
    {
        var err = 0.0;

        // An odd number of reflections is not a rotation, so the angle must be NaN.
        if (inputs.Normals.ColumnCount % 2 != 0)
        {
            var odd = EuclideanSpace.Similitude(inputs.Normals.Clone(), inputs.Scale);
            err += Flag(double.IsNaN(odd.GetPrimaryRotationAngle()));
            return err;
        }

        // An even case: a proper rotation with scale one, so the isometry part lies in the identity component.
        var rotation = EuclideanSpace.SimilitudeFromIsometryMatrix(inputs.Rotation.Clone(), 1.0);
        var actual = rotation.GetPrimaryRotationAngle();
        var expected = ReferencePrimaryRotationAngle(rotation.GetIsometryMatrix());

        err += Flag(double.IsFinite(actual));
        err += RelativeDeviation(actual, expected);
        return err;
    }

    // ---------------------------------------------------------------------
    // Shared inputs
    // ---------------------------------------------------------------------

    /// <summary>Inputs drawn once per trial and fed identically to the Euclidean class and to every representation.</summary>
    private readonly record struct SimilitudeInputs(
        RealMatrix Normals,
        RealMatrix Normals2,
        double Scale,
        double Scale2,
        RealMatrix Skew,
        RealMatrix Frame,
        RealMatrix Rotation,
        RealVector Probe,
        RealMatrix Block,
        RealVector Normal,
        int Seed);

    private SimilitudeInputs DrawInputs()
    {
        var n = Dimensions;
        var k = 1 + _random.Next(4);
        var k2 = 1 + _random.Next(4);

        return new SimilitudeInputs(
            RandomMatrix(_random, n, k),
            RandomMatrix(_random, n, k2),
            0.5 + 1.5 * _random.NextDouble(),
            0.5 + 1.5 * _random.NextDouble(),
            RandomSkew(_random, n, 1.0),
            RandomFrame(_random, n, 2),
            ReferenceExp(0.3 * RandomSkew(_random, n, 0.5)),
            RandomVector(_random, n),
            RandomMatrix(_random, n, 3),
            RandomVector(_random, n),
            _random.Next());
    }

    // ---------------------------------------------------------------------
    // Reference implementations (independent of the code under test)
    // ---------------------------------------------------------------------

    /// <summary>
    /// exp(A) by scaling and squaring a Taylor series: A is scaled by 2⁻ˢ so that ‖A·2⁻ˢ‖₁ ≤ ½, the series is summed
    /// until the next term is negligible, and the result is squared s times.
    /// </summary>
    private static RealMatrix ReferenceExp(RealMatrix a)
    {
        var n = a.RowCount;
        var norm = a.L1Norm();

        var squarings = norm > 0.5 ? (int)Math.Ceiling(Math.Log2(norm / 0.5)) : 0;
        var scaled = a / Math.Pow(2.0, squarings);

        RealMatrix result = DenseMatrix.CreateIdentity(n);
        RealMatrix term = DenseMatrix.CreateIdentity(n);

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

    /// <summary>
    /// The principal rotation angle of an orthogonal matrix with determinant +1, computed independently of the class
    /// under test: it is the largest angle atan2(|Im λ|, Re λ) over the complex eigenvalue pairs of the matrix. Every
    /// eigenvalue of an orthogonal matrix lies on the unit circle, so a complex pair is e^{±iθ} and the maximum over
    /// the pairs is the largest rotation rate among the planes. A real eigenvalue ±1 contributes no rotation.
    /// </summary>
    private static double ReferencePrimaryRotationAngle(RealMatrix rotation)
    {
        var angle = 0.0;

        foreach (var lambda in rotation.Evd().EigenValues)
        {
            // Real eigenvalues ±1 contribute no rotation; a pair with an angle below 1e-12 changes the
            // reference by at most 1e-12, far below the display tolerance.
            if (Math.Abs(lambda.Imaginary) <= 1e-12)
                continue;

            angle = Math.Max(angle, Math.Atan2(Math.Abs(lambda.Imaginary), lambda.Real));
        }

        return angle;
    }

    /// <summary>Random vector with entries uniform in [−1, 1).</summary>
    private static RealVector RandomVector(Random random, int n)
    {
        var v = new DenseVector(n);
        for (var i = 0; i < n; i++)
            v[i] = 2.0 * random.NextDouble() - 1.0;
        return v;
    }

    /// <summary>Random matrix with entries uniform in [−1, 1).</summary>
    private static RealMatrix RandomMatrix(Random random, int rows, int columns)
    {
        var m = new DenseMatrix(rows, columns);
        for (var j = 0; j < columns; j++)
            for (var i = 0; i < rows; i++)
                m[i, j] = 2.0 * random.NextDouble() - 1.0;
        return m;
    }

    /// <summary>Random skew-symmetric matrix scaled to the given Frobenius norm.</summary>
    private static RealMatrix RandomSkew(Random random, int n, double frobeniusNorm)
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
        return norm > 0.0 ? c * (frobeniusNorm / norm) : c;
    }

    /// <summary>Random n × columns frame with orthonormal columns, by modified Gram–Schmidt on random vectors.</summary>
    private static RealMatrix RandomFrame(Random random, int rows, int columns)
    {
        var basis = new List<RealVector>(columns);
        for (var j = 0; j < columns; j++)
        {
            var v = RandomVector(random, rows);
            foreach (var u in basis)
                v = v - u.DotProduct(v) * u;
            v = v / v.L2Norm();
            basis.Add(v);
        }

        return DenseMatrix.OfColumnVectors(basis);
    }

    // ---------------------------------------------------------------------
    // Comparison helpers
    // ---------------------------------------------------------------------

    /// <summary>‖actual − expected‖_F / max(1, ‖expected‖_F): 0 exactly when the matrices are identical.</summary>
    private static double RelativeDeviation(RealMatrix actual, RealMatrix expected)
        => (actual - expected).FrobeniusNorm() / Math.Max(1.0, expected.FrobeniusNorm());

    /// <summary>‖actual − expected‖₂ / max(1, ‖expected‖₂): 0 exactly when the vectors are identical.</summary>
    private static double RelativeDeviation(RealVector actual, RealVector expected)
        => (actual - expected).L2Norm() / Math.Max(1.0, expected.L2Norm());

    /// <summary>|actual − expected| / max(1, |expected|).</summary>
    private static double RelativeDeviation(double actual, double expected)
        => Math.Abs(actual - expected) / Math.Max(1.0, Math.Abs(expected));

    /// <summary>0 when the decision holds, 1 when it does not.</summary>
    private static double Flag(bool agrees) => agrees ? 0.0 : 1.0;

    /// <summary>
    /// Subspace comparison by span and weight: 1 when the spans differ, plus the relative weight deviation. The basis
    /// itself may differ by an orthonormal change, so the basis is not compared.
    /// </summary>
    private static double SubspaceError(QuadraticSubspaceBase actual, QuadraticSubspaceBase expected)
        => Flag(actual.IsSameSpan(expected)) + RelativeDeviation(actual.Weight, expected.Weight);

    /// <summary>Runs one trial for one representation; a failure is recorded with its message rather than as a value.</summary>
    private static void Record(RepresentationStatistics statistics, string name, Func<double> measure)
    {
        try
        {
            var error = measure();
            if (!double.IsFinite(error))
                throw new InvalidOperationException("Non-finite error value.");

            statistics.Add(name, error);
        }
        catch (Exception exception)
        {
            statistics.AddFailure(name, exception);
        }
    }

    // ---------------------------------------------------------------------
    // Reporting
    // ---------------------------------------------------------------------

    /// <summary>
    /// Error statistics and failure counts per compared representation. Only successful trials enter the
    /// <see cref="DataStatistics"/>; failures are counted separately with the first message.
    /// </summary>
    private sealed class RepresentationStatistics
    {
        private readonly Dictionary<string, DataStatistics> _errors;
        private readonly Dictionary<string, int> _successes;
        private readonly Dictionary<string, int> _failures;
        private readonly Dictionary<string, string> _firstFailure;

        public RepresentationStatistics(int capacity)
        {
            _errors = RepresentationNames.ToDictionary(name => name, _ => new DataStatistics(capacity), StringComparer.Ordinal);
            _successes = RepresentationNames.ToDictionary(name => name, _ => 0, StringComparer.Ordinal);
            _failures = RepresentationNames.ToDictionary(name => name, _ => 0, StringComparer.Ordinal);
            _firstFailure = RepresentationNames.ToDictionary(name => name, _ => string.Empty, StringComparer.Ordinal);
        }

        public void Add(string name, double error)
        {
            _errors[name].Add(error);
            _successes[name]++;
        }

        public void AddFailure(string name, Exception exception)
        {
            _failures[name]++;
            if (_firstFailure[name].Length == 0)
                _firstFailure[name] = $"{exception.GetType().Name}: {exception.Message}";
        }

        public DataStatistics Errors(string name) => _errors[name];

        public int SuccessCount(string name) => _successes[name];

        public int FailureCount(string name) => _failures[name];

        public string FirstFailure(string name) => _firstFailure[name];
    }

    /// <summary>Prints the measured error of each compared representation on its own line, always, including zero.</summary>
    private void PrintResults(string testName, RepresentationStatistics statistics)
    {
        Console.WriteLine($"\nDimension: {Dimensions}, [{testName}]");

        foreach (var name in RepresentationNames)
        {
            var successes = statistics.SuccessCount(name);
            var failures = statistics.FailureCount(name);

            if (successes == 0)
            {
                Console.WriteLine($"  {name,-9} | no successful trials, {failures} failed: {statistics.FirstFailure(name)}");
                continue;
            }

            var stats = statistics.Errors(name);
            var maxError = stats.GetMax();
            var flag = maxError > DisplayTolerance ? "  [> display tolerance]" : string.Empty;
            var failureNote = failures > 0 ? $"  [{failures} failed, first: {statistics.FirstFailure(name)}]" : string.Empty;

            Console.WriteLine(
                $"  {name,-9} | min {stats.GetMin(),12:E5} | median {stats.GetMedian(),12:E5} | max {maxError,12:E5} | outlier-ratio {stats.GetModifiedZScoreOutlierRatio(),9:E5}{flag}{failureNote}");
        }

        Console.WriteLine();
    }
}
