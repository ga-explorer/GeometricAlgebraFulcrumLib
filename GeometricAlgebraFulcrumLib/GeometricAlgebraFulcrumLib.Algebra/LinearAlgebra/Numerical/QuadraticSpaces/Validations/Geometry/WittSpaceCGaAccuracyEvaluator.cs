using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Random;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Geometry;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

/// <summary>
/// Empirical accuracy evaluator for Conformal Geometric Algebra (CGa) operations on the Witt layout
/// (<see cref="WittCGaGeometricSpace"/>, e₀ = e_o, e₁ = −e_∞, Euclidean coordinates 2 … n+1) in a space with
/// <paramref name="euclideanDimensions"/> Euclidean dimensions (conformal dimension = Euclidean + 2).
/// Each check runs over random trials and records errors: absolute differences for numeric checks,
/// 1 for each failed boolean condition, and <see cref="FailureScore"/> when an operation throws.
/// Covers: element construction, geometric decoding, dualities, versor transformations, subspace
/// relations, PGA subalgebra, decoder round-trips, and agreement with the canonical-layout <see cref="CanonicalCGaGeometricSpace"/>.
/// </summary>
public class WittSpaceCGaAccuracyEvaluator(
    int euclideanDimensions,
    int trials = 1000,
    int seed = 42)
{
    /// <summary>Error recorded when an operation throws (a failed construction or decode).</summary>
    private const double FailureScore = 10.0;

    private readonly Random _random = new(seed + euclideanDimensions);

    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 12)
    {
        for (var n = Math.Max(2, minDimensions); n <= maxDimensions; n++)
            new WittSpaceCGaAccuracyEvaluator(n, trials, seed).RunFullBenchmark();
    }

    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
            new WittSpaceCGaAccuracyEvaluator(n, trials, seed).RunFullBenchmark();
    }


    public WittCGaGeometricSpace Space { get; } = WittCGaGeometricSpace.Create(euclideanDimensions);

    public int EuclideanDimensions { get; } = euclideanDimensions;

    public string SpaceName { get; } = $"Witt CGa {euclideanDimensions}+2";

    public int Trials { get; } = trials;

    public double DisplayTolerance { get; set; } = 1e-7;


    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: Witt CGa [{SpaceName}] (Euclidean dim={EuclideanDimensions}) over {Trials} trials, geometric tolerance {Space.Tolerances.Geometric:E3} ---");

        // 1. Basic CGa element construction
        RunIpnsPointsRenderBenchmark();
        RunCgaBasisVectorsBenchmark();
        RunCgaPointConstructionBenchmark();
        RunCgaPointNullConditionBenchmark();

        // 2. Hyperplane construction and decoding
        RunIpnsHyperPlaneConstructionBenchmark();
        RunOpnsHyperPlaneConstructionBenchmark();
        RunHyperPlaneRoundTripBenchmark();

        // 3. Classification invariants
        RunBladeClassificationBenchmark();
        RunDirectionClassificationBenchmark();
        RunFlatClassificationBenchmark();
        RunTangentClassificationBenchmark();

        // 4. Component extraction consistency
        RunAttitudeExtractionBenchmark();
        RunWeightExtractionBenchmark();
        RunCenterExtractionBenchmark();
        RunRadiusExtractionBenchmark();

        // 5. Versor operations
        RunTranslationVersorBenchmark();
        RunRotationVersorBenchmark();
        RunDilationVersorBenchmark();
        RunVersorCompositionBenchmark();
        RunVersorInverseBenchmark();
        RunBivectorSimilitudeBenchmark();

        // 6. Geometric transformations
        RunMusicalIsomorphismBenchmark();
        RunPointTranslationBenchmark();
        RunEmbedEuclideanSimilitudeBenchmark();
        RunTranslationFromPointsBenchmark();
        RunSphereDilationBenchmark();
        RunDilationAboutArbitraryCenterBenchmark();
        RunPlaneReflectionBenchmark();
        RunPointReflectionBenchmark();
        RunPointInversionBenchmark();
        RunOriginReflectionBenchmark();
        RunCircularRotationBenchmark();
        RunScaledRigidBodyMotionBenchmark();
        RunCircleReflectionBenchmark();
        RunRotationAroundPoint2DBenchmark();
        RunRotationAroundAxis3DBenchmark();
        RunRotationFromQuaternionBenchmark();
        RunMotorFromDualQuaternionBenchmark();

        // 7. Special conformal transformations
        RunScrewMotionBenchmark();
        RunLoxodromicTransformationBenchmark();
        RunTransversionBenchmark();

        // 8. Subspace relations
        RunProjectionOnPlaneBenchmark();
        RunRejectionFromPlaneBenchmark();
        RunPointPlaneDistanceBenchmark();
        RunContractionConsistencyBenchmark();

        // 9. Advanced CGa objects
        RunCircleConstructionBenchmark();
        RunPointPairConstructionBenchmark();
        RunLineConstructionBenchmark();

        // 10. PGA subalgebra
        RunPgaTranslationBenchmark();
        RunPgaRotationBenchmark();
        RunPgaPlaneReflectionBenchmark();
        RunPgaPointReflectionBenchmark();
        RunPgaLineReflectionBenchmark();
        RunPgaGlideReflectionBenchmark();
        RunPgaMotorToAlignPlanesBenchmark();
        RunPgaScrewMotionBenchmark();
        RunPgaRotationAroundAxis3DBenchmark();
        RunPgaMotorFromDualQuaternionBenchmark();

        // 11. Decoder consistency
        RunDecoderKindConsistencyBenchmark();
        RunDecodeEncodeSymmetryBenchmark();
        RunHyperSphereVsRoundDecoderBenchmark();
        RunEncodeDecodeRoundTripBenchmark();

        // 12. Coverage of the remaining CGa geometry features
        RunRepresentationClassificationBenchmark();
        RunDualityConsistencyBenchmark();
        RunScaleInvarianceBenchmark();
        RunWeightAndNormalizationBenchmark();
        RunBladeConversionBenchmark();
        RunConstructionFromPointsBenchmark();
        RunContainmentAndDistanceBenchmark();
        RunRigidMotionCovarianceBenchmark();
        RunSimilitudeCovarianceBenchmark();
        RunBladeComponentsReencodeBenchmark();
        RunPointPairAndSupportingPointsBenchmark();
        RunVersorMetricConsistencyBenchmark();
        RunAdditionalVersorMapsBenchmark();

        // 13. Agreement with the canonical-layout implementation
        RunWittCanonicalAgreementBenchmark();
    }


    // =================================================================================================
    //  Random inputs and helpers
    // =================================================================================================

    private static double Flag(bool condition) => condition ? 0.0 : 1.0;

    private static double Guard(Func<double> trial)
    {
        try
        {
            return trial();
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return FailureScore;
        }
    }

    private static Vector<double> Coordinates(LinFloat64Vector3D p)
        => Vector<double>.Build.DenseOfArray([p.X, p.Y, p.Z]);

    private Vector<double> RandomVector(double scale = 1.0)
        => _random.GetMathNetRealVector(EuclideanDimensions, scale);

    private Vector<double> RandomPoint()
        => _random.GetMathNetRealVector(EuclideanDimensions, 5.0);

    private Vector<double> RandomUnitVector()
    {
        var v = RandomVector(1.0);
        return v / v.L2Norm();
    }

    /// <summary>Random unit vector of ℝᵏ.</summary>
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
        Vector<double> vec;
        do
        {
            vec = RandomVector(scale);
        } while (vec.L2Norm() < 1e-6);

        return vec;
    }

    private double RandomSquaredRadius()
        => _random.NextDouble() * 10.0 + 0.1;

    /// <summary>
    /// Euclidean point of a homogeneous conformal vector in the Witt layout (a, b, x) = a·e_o − b·e_∞ + x: x / a.
    /// </summary>
    private static Vector<double> ToEuclidean(Vector<double> conformal)
        => conformal.SubVector(EuclideanOffset, conformal.Count - EuclideanOffset) / conformal[EoIndex];

    /// <summary>Applies a versor to the conformal point of x and returns the image as a Euclidean point.</summary>
    private Vector<double> MapPoint(WittSimilitude versor, Vector<double> x)
        => ToEuclidean(versor.MapVector(Space.Point(x).ToVector()));

    /// <summary>‖actual − expected‖ / max(1, ‖expected‖).</summary>
    private static double RelativeError(Vector<double> actual, Vector<double> expected)
        => (actual - expected).L2Norm() / Math.Max(1.0, expected.L2Norm());

    /// <summary>Rotates x by angle in the plane of the orthonormal pair (u, v), taking u towards v.</summary>
    private static Vector<double> RotateInPlane(Vector<double> x, Vector<double> u, Vector<double> v, double angle)
    {
        var xu = x.DotProduct(u);
        var xv = x.DotProduct(v);
        var (s, c) = Math.SinCos(angle);
        return x + ((c - 1.0) * xu - s * xv) * u + (s * xu + (c - 1.0) * xv) * v;
    }

    /// <summary>A random unit vector orthogonal to the unit vector n.</summary>
    private Vector<double> RandomUnitOrthogonalTo(Vector<double> n)
    {
        Vector<double> t;
        do
        {
            t = RandomVector();
            t -= t.DotProduct(n) * n;
        } while (t.L2Norm() < 1e-3);

        return t / t.L2Norm();
    }

    /// <summary>A random orthonormal pair (u, v).</summary>
    private (Vector<double> U, Vector<double> V) RandomOrthonormalPair()
    {
        var u = RandomUnitVector();
        return (u, RandomUnitOrthogonalTo(u));
    }

    private Vector<double> UnitBasisVector(int index)
    {
        var e = Vector<double>.Build.Dense(EuclideanDimensions);
        e[index] = 1.0;
        return e;
    }

    // ============================================================
    // 1. Basic CGa element construction
    // ============================================================

    /// <summary>Renders an OPNS point pair as text and LaTeX, with the default and with the Witt (o, ē∞, 1 … n) basis labels.</summary>
    public void RunIpnsPointsRenderBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var pair = Space.Point(RandomVector()).GaOp(Space.Point(RandomVector()));
                return Flag(!string.IsNullOrWhiteSpace(pair.ToGaText()))
                     + Flag(!string.IsNullOrWhiteSpace(pair.ToGaLaTeX()))
                     + Flag(!string.IsNullOrWhiteSpace(pair.ToGaText(WittBasisSubscripts(latex: false))))
                     + Flag(!string.IsNullOrWhiteSpace(pair.ToGaLaTeX(WittBasisSubscripts(latex: true))));
            }));
        }
        PrintResults("OPNS point pair rendering (empty output counts 1 per format)", stats);
    }

    /// <summary>e_o and e_∞ are null with e_o · e_∞ = -1.</summary>
    public void RunCgaBasisVectorsBenchmark()
    {
        var stats = new DataStatistics(1);
        stats.Add(Guard(() =>
        {
            var eo = Space.Eo();
            var ei = Space.Ei();
            var metric = Space.MinkowskiSpaceBase;
            var err = Math.Abs(metric.InnerProduct(eo.ToVector(), eo.ToVector()));
            err += Math.Abs(metric.InnerProduct(ei.ToVector(), ei.ToVector()));
            err += Math.Abs(metric.InnerProduct(eo.ToVector(), ei.ToVector()) + 1.0);
            return err;
        }));
        PrintResults("e_o, e_∞ null and e_o · e_∞ = -1", stats);
    }

    /// <summary>A CGa point is grade 1 and its Euclidean part equals the original point.</summary>
    public void RunCgaPointConstructionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var p = RandomPoint();
                var cgaPoint = Space.Point(p);
                var err = Flag(cgaPoint.SubspaceDimensions == 1);
                var extracted = Space.GetCGaEuclideanPart(cgaPoint).ToVector();
                for (var i = 0; i < EuclideanDimensions; i++)
                    err += Math.Abs(extracted[i] - p[i]);
                return err;
            }));
        }
        PrintResults("CGa point construction (grade 1, Euclidean part)", stats);
    }

    /// <summary>CGa points are null vectors: p · p = 0.</summary>
    public void RunCgaPointNullConditionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var pointVector = Space.Point(RandomPoint()).ToVector();
                return Math.Abs(Space.MinkowskiSpaceBase.InnerProduct(pointVector, pointVector));
            }));
        }
        PrintResults("CGa point null condition p · p = 0", stats);
    }


    // ============================================================
    // 2. Hyperplane construction and decoding
    // ============================================================

    /// <summary>IPNS hyperplane decodes as Flat with zero squared radius.</summary>
    public void RunIpnsHyperPlaneConstructionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var normal = _random.GetMathNetRealVector(EuclideanDimensions, 1.0);
                var distance = _random.NextDouble() * 5.0;
                var plane = Space.HyperPlaneReflection(normal, distance);
                var planeBlade = Space.MinkowskiSpaceBase.Vector(plane.ReflectionVectorsMatrix.Column(0));

                var components = Space.DecodeIpnsHyperPlane(planeBlade);
                return Flag(components.Kind == CGaBladeKind.Flat)
                     + Math.Abs(components.SquaredRadius);
            }));
        }
        PrintResults("IPNS hyperplane construction (Flat, zero radius)", stats);
    }

    /// <summary>
    /// An OPNS hyperplane (IPNS plane undualised) decodes as Flat with foot point δ·n̂ and normal ∥ n̂.
    /// (The old test used GaDual for IPNS → OPNS and checked only the kind, so it missed that every OPNS hyperplane
    /// decoded through the origin.)
    /// </summary>
    public void RunOpnsHyperPlaneConstructionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var normal = RandomUnitVector();
                var distance = _random.NextDouble() * 5.0;
                var opnsPlane = Space.IpnsHyperPlane(normal, distance).GaUndual();

                var components = Space.DecodeOpnsHyperPlane(opnsPlane);
                var err = Flag(components.Kind == CGaBladeKind.Flat);
                err += RelativeError(components.Center, normal * distance);

                var decodedNormal = components.GetVGaNormal().ToVector();
                err += (decodedNormal - decodedNormal.DotProduct(normal) * normal).L2Norm() / decodedNormal.L2Norm();
                return err;
            }));
        }
        PrintResults("OPNS hyperplane (Flat, foot point, normal)", stats);
    }

    /// <summary>IPNS and OPNS decodings of the same hyperplane are identical (kind, weight, center, attitude).</summary>
    public void RunHyperPlaneRoundTripBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var normal = RandomNonZeroVector();
                var distance = _random.NextDouble() * 5.0;
                var ipnsBlade = Space.IpnsHyperPlane(normal, distance);
                var opnsBlade = ipnsBlade.GaUndual();

                var ipnsComponents = Space.DecodeIpnsHyperPlane(ipnsBlade);
                var opnsComponents = Space.DecodeOpnsHyperPlane(opnsBlade);

                return Flag(ipnsComponents.Kind == opnsComponents.Kind)
                     + Math.Abs(ipnsComponents.GetWeight() - opnsComponents.GetWeight())
                     + RelativeError(opnsComponents.Center, ipnsComponents.Center)
                     + Flag(ipnsComponents.IsSameAs(opnsComponents, Space.Tolerances.Geometric));
            }));
        }
        PrintResults("IPNS / OPNS hyperplane round trip (kind, weight, center, attitude)", stats);
    }


    // ============================================================
    // 3. Classification invariants
    // ============================================================

    /// <summary>
    /// Spheres are Round, points are Tangent, E∧e_∞ is a Direction, and the classification does not change when the
    /// blade weight is scaled by 10^±9. (The old test expected a point to be a Round, so it failed every trial.)
    /// </summary>
    public void RunBladeClassificationBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var center = RandomPoint();
                var sphere = Space.IpnsHyperSphere(center, RandomSquaredRadius());

                var err = Flag(Space.IsRound(sphere));
                err += Flag(!Space.IsFlat(sphere));
                err += Flag(!Space.IsTangent(sphere));
                err += Flag(!Space.IsDirection(sphere));

                var point = Space.IpnsHyperSphere(center, 0.0);
                err += Flag(Space.GetIpnsBladeKind(point) == CGaBladeKind.Tangent);

                // Scale invariance
                err += Flag(Space.IsRound(sphere.Times(1e-9)));
                err += Flag(Space.IsRound(sphere.Times(1e9)));
                err += Flag(Space.IsTangent(point.Times(1e-9)));
                err += Flag(Space.IsTangent(point.Times(1e9)));

                var dirBlade = Space.Ei().GaOp(Space.EuclideanPseudoscalar());
                err += Flag(Space.IsDirection(dirBlade));
                return err;
            }));
        }
        PrintResults("Blade classification (sphere, point, direction, weight invariance)", stats);
    }

    /// <summary>A pure direction E ∧ e_∞ satisfies ∞ ∧ X = 0 and contains e_∞, and is neither Flat, Round nor Tangent.</summary>
    public void RunDirectionClassificationBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var euclideanDir = EuclideanQuadraticSpace.Euclidean(EuclideanDimensions).Vector(RandomVector(1.0));
                var cgaDir = Space.EuclideanSubspace(euclideanDir);
                var direction = cgaDir.GaOp(Space.Ei());

                var err = Flag(Space.IsDirection(direction));
                err += Flag(!Space.IsFlat(direction));
                err += Flag(!Space.IsRound(direction));
                err += Flag(!Space.IsTangent(direction));

                var infWedgeDir = Space.Ei().GaOp(direction);
                err += Math.Abs(infWedgeDir.MagnitudeSquared());
                err += Flag(direction.Contains(Space.Ei()));
                return err;
            }));
        }
        PrintResults("Direction classification (E ∧ e_∞)", stats);
    }

    /// <summary>A hyperplane is Flat and not Direction, Round or Tangent.</summary>
    public void RunFlatClassificationBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var normal = _random.GetMathNetRealVector(EuclideanDimensions, 1.0);
                var distance = _random.NextDouble() * 5.0;
                var plane = Space.HyperPlaneReflection(normal, distance);
                var planeBlade = Space.MinkowskiSpaceBase.Vector(plane.ReflectionVectorsMatrix.Column(0));

                var err = Flag(Space.IsFlat(planeBlade));
                err += Flag(!Space.IsDirection(planeBlade));
                err += Flag(!Space.IsRound(planeBlade));
                err += Flag(!Space.IsTangent(planeBlade));
                return err;
            }));
        }
        PrintResults("Flat classification (hyperplane)", stats);
    }

    /// <summary>
    /// Exact tangents p ∧ T_p[E] (OPNS and IPNS) classify as Tangent and decode their center; rounds with the same
    /// carrier classify as Round. (The old test accepted either kind for an untranslated p ∧ E.)
    /// </summary>
    public void RunTangentClassificationBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var center = RandomPoint();
                var k = 1 + _random.Next(EuclideanDimensions);
                var attitude = Space.EuclideanSpaceBase.Subspace(
                    Matrix<double>.Build.Dense(EuclideanDimensions, k, (_, _) => 2.0 * _random.NextDouble() - 1.0)
                );

                var opnsTangent = Space.OpnsTangent(center, attitude);
                var err = Flag(Space.GetOpnsBladeKind(opnsTangent) == CGaBladeKind.Tangent);
                err += RelativeError(Space.DecodeOpnsTangentCenter(opnsTangent), center);

                var ipnsTangent = Space.IpnsTangent(center, attitude);
                err += Flag(Space.GetIpnsBladeKind(ipnsTangent) == CGaBladeKind.Tangent);

                var opnsRound = Space.OpnsRound(center, attitude, RandomSquaredRadius());
                err += Flag(Space.GetOpnsBladeKind(opnsRound) == CGaBladeKind.Round);
                return err;
            }));
        }
        PrintResults("Tangent classification (exact tangents vs rounds)", stats);
    }


    // ============================================================
    // 4. Component extraction consistency
    // ============================================================

    /// <summary>The attitude of a sphere spans the full Euclidean space.</summary>
    public void RunAttitudeExtractionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var sphere = Space.IpnsHyperSphere(RandomPoint(), RandomSquaredRadius());
                var attitude = Space.DecodeIpnsHyperSphereVGaAttitude(sphere);
                return Flag(attitude.SubspaceDimensions == EuclideanDimensions);
            }));
        }
        PrintResults("Sphere attitude spans Euclidean space", stats);
    }

    /// <summary>The decoded sphere weight matches the encoded weight.</summary>
    public void RunWeightExtractionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var weight = _random.NextDouble() * 2.0 + 0.5;
                var sphere = Space.IpnsHyperSphere(RandomPoint(), RandomSquaredRadius(), weight);
                var decodedWeight = Space.DecodeIpnsHyperSphereWeight(sphere);
                return Math.Abs(decodedWeight - weight);
            }));
        }
        PrintResults("Sphere weight extraction", stats);
    }

    /// <summary>The decoded sphere center matches the encoded center.</summary>
    public void RunCenterExtractionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var center = RandomPoint();
                var sphere = Space.IpnsHyperSphere(center, RandomSquaredRadius());
                var extractedCenter = Space.DecodeIpnsHyperSphereCenter(sphere);

                var err = 0.0;
                for (var i = 0; i < EuclideanDimensions; i++)
                    err += Math.Abs(extractedCenter[i] - center[i]);
                return err;
            }));
        }
        PrintResults("Sphere center extraction", stats);
    }

    /// <summary>Real, imaginary (negative squared radius) and point spheres decode their squared radius correctly.</summary>
    public void RunRadiusExtractionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var center = RandomPoint();
                var rSq = RandomSquaredRadius();

                var realSphere = Space.IpnsHyperSphere(center, rSq);
                var err = Math.Abs(Space.DecodeIpnsHyperSphereSquaredRadius(realSphere) - rSq);

                var imagRSq = -RandomSquaredRadius();
                var imagSphere = Space.IpnsHyperSphere(center, imagRSq);
                err += Math.Abs(Space.DecodeIpnsHyperSphereSquaredRadius(imagSphere) - imagRSq);

                var pointSphere = Space.IpnsHyperSphere(center, 0.0);
                err += Math.Abs(Space.DecodeIpnsHyperSphereSquaredRadius(pointSphere));
                return err;
            }));
        }
        PrintResults("Sphere squared radius extraction (real, imaginary, point)", stats);
    }


    // ============================================================
    // 5. Versor operations
    // ============================================================

    /// <summary>A translation versor is even and preserves scale.</summary>
    public void RunTranslationVersorBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var translator = Space.Translation(_random.GetMathNetRealVector(EuclideanDimensions, 3.0));
                var err = Flag(translator.Count % 2 == 0);
                err += Math.Abs(translator.ScalingFactor - 1.0);
                return err;
            }));
        }
        PrintResults("Translation versor (even, unit scale)", stats);
    }

    /// <summary>
    /// Rotations are even, unit scale, and rotate u towards v (counter-clockwise / right-handed) by the given angle.
    /// </summary>
    public void RunRotationVersorBenchmark()
    {
        if (EuclideanDimensions < 2) return;

        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var radians = _random.NextDouble() * Math.PI * 2;
                var angle = LinFloat64PolarAngle.FromRadians(radians);
                var x = RandomPoint();

                var (u, v) = RandomOrthonormalPair();
                var rotor = Space.EuclideanRotationFromPlaneAngle(u, v, angle);
                var err = Flag(rotor.Count % 2 == 0) + Math.Abs(rotor.ScalingFactor - 1.0);
                err += RelativeError(MapPoint(rotor, x), RotateInPlane(x, u, v, radians));

                var e1 = UnitBasisVector(0);
                var e2 = UnitBasisVector(1);

                if (EuclideanDimensions == 2)
                {
                    var rotor2 = Space.EuclideanRotation2D(angle);
                    err += Flag(rotor2.Count % 2 == 0);
                    err += RelativeError(MapPoint(rotor2, x), RotateInPlane(x, e1, e2, radians));
                }

                if (EuclideanDimensions == 3)
                {
                    var rotor3 = Space.EuclideanRotation3D(LinFloat64Vector3D.Create(0, 0, 1), angle);
                    err += Flag(rotor3.Count % 2 == 0);
                    err += RelativeError(MapPoint(rotor3, x), RotateInPlane(x, e1, e2, radians));
                }

                return err;
            }));
        }
        PrintResults("Rotation versor (even, unit scale, rotates u → v)", stats);
    }

    /// <summary>A dilation versor is even and scales distances from the origin by the scale factor.</summary>
    public void RunDilationVersorBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var scale = _random.NextDouble() * 3.0 + 0.5;
                var dilator = Space.Scaling(scale);
                var err = Flag(dilator.Count % 2 == 0);

                var point = RandomPoint();
                var originalDist = point.L2Norm();
                if (originalDist > 1e-6)
                {
                    var cgaPoint = Space.Point(point);
                    var mapped = cgaPoint.ToVector().Clone();
                    dilator.MapVector(cgaPoint.ToVector(), mapped);

                    // In the e+, e- basis, e_o = 0.5(e_- - e_+)
                    var conformalDim = Space.MinkowskiSpaceBase.Dimensions;
                    var eoCoeff = mapped[EoIndex];
                    if (Math.Abs(eoCoeff) > Space.Tolerances.Zero)
                    {
                        var mappedEuclidean = mapped.SubVector(EuclideanOffset, EuclideanDimensions) / eoCoeff;
                        err += Math.Abs(mappedEuclidean.L2Norm() - originalDist * scale);
                    }
                }

                return err;
            }));
        }
        PrintResults("Dilation versor (even; distances scale from origin)", stats);
    }

    /// <summary>T(t₁) ∘ T(t₂) is even and translates by t₁ + t₂.</summary>
    public void RunVersorCompositionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var t1 = RandomVector(2.0);
                var t2 = RandomVector(2.0);
                var composed = Space.Translation(t1).Compose(Space.Translation(t2));
                var x = RandomPoint();

                return Flag(composed.Count % 2 == 0)
                     + RelativeError(MapPoint(composed, x), x + t1 + t2);
            }));
        }
        PrintResults("Versor composition (T(t₁)∘T(t₂) = T(t₁ + t₂))", stats);
    }

    /// <summary>V · V⁻¹ acts as the identity on points (V = translation ∘ rotation).</summary>
    public void RunVersorInverseBenchmark()
    {
        if (EuclideanDimensions < 2) return;

        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var (u, v) = RandomOrthonormalPair();
                var angle = LinFloat64PolarAngle.FromRadians(_random.NextDouble() * Math.PI * 2);
                var versor = Space.Translation(RandomVector(2.0))
                    .Compose(Space.EuclideanRotationFromPlaneAngle(u, v, angle));

                var identity = versor.Compose(versor.GetInverse());
                var x = RandomPoint();

                return Math.Abs(identity.ScalingFactor - 1.0)
                     + RelativeError(MapPoint(identity, x), x);
            }));
        }
        PrintResults("Versor inverse (V·V⁻¹ = identity on points)", stats);
    }

    /// <summary>
    /// A bivector similitude exp(θ·e₁∧e₂) is even, has unit scale, and rotates points by θ in the e₁e₂-plane.
    /// (The old test checked only that the image of the origin was null, which every isometry satisfies. The sense of
    /// the rotation is set by the library's bivector convention, so both senses are accepted.)
    /// </summary>
    public void RunBivectorSimilitudeBenchmark()
    {
        if (EuclideanDimensions < 2) return;

        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var conformalDim = Space.MinkowskiSpaceBase.Dimensions;
                var bivectorBasis = Matrix<double>.Build.Dense(conformalDim, 2);
                bivectorBasis[EuclideanOffset, 0] = 1.0;
                bivectorBasis[EuclideanOffset + 1, 1] = 1.0;

                var radians = _random.NextDouble() * Math.PI;
                var bivector = Space.MinkowskiSpaceBase.Subspace(bivectorBasis, radians, assumeOrthonormal: true);
                var similitude = Space.MinkowskiSpaceBase.SimilitudeFromBivector(bivector);

                var err = Math.Abs(similitude.ScalingFactor - 1.0);
                err += Flag(similitude.Count % 2 == 0);

                var x = RandomPoint();
                var image = MapPoint(similitude, x);
                var e1 = UnitBasisVector(0);
                var e2 = UnitBasisVector(1);

                err += Math.Min(
                    RelativeError(image, RotateInPlane(x, e1, e2, radians)),
                    RelativeError(image, RotateInPlane(x, e1, e2, -radians)));

                return err;
            }));
        }
        PrintResults("Bivector similitude (even, scale 1, rotation by θ in e₁e₂)", stats);
    }


    // ============================================================
    // 6. Geometric transformations
    // ============================================================

    /// <summary>The musical isomorphism maps e_∞ to -e_o and e_o to -e_∞.</summary>
    public void RunMusicalIsomorphismBenchmark()
    {
        var stats = new DataStatistics(1);
        stats.Add(Guard(() =>
        {
            var musicalIso = Space.MusicalIsomorphism();
            var ei = Space.Ei();
            var eo = Space.Eo();
            var conformalDim = Space.MinkowskiSpaceBase.Dimensions;

            var mappedEi = ei.ToVector().Clone();
            musicalIso.MapVector(ei.ToVector(), mappedEi);
            var expectedEiMap = eo.ToVector().Multiply(-1.0);

            var mappedEo = eo.ToVector().Clone();
            musicalIso.MapVector(eo.ToVector(), mappedEo);
            var expectedEoMap = ei.ToVector().Multiply(-1.0);

            var err = 0.0;
            for (var i = 0; i < conformalDim; i++)
            {
                err += Math.Abs(mappedEi[i] - expectedEiMap[i]);
                err += Math.Abs(mappedEo[i] - expectedEoMap[i]);
            }
            return err;
        }));
        PrintResults("Musical isomorphism e_∞ ↦ -e_o, e_o ↦ -e_∞", stats);
    }

    /// <summary>A rigid point translation maps the point to its translated position.</summary>
    public void RunPointTranslationBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var p = _random.GetMathNetRealVector(EuclideanDimensions, 1.0) * _random.GetFloat64(-10, 10);
                var t = _random.GetMathNetRealVector(EuclideanDimensions, 1.0) * _random.GetFloat64(-10, 10);
                var q = p + t;

                var cgaQ = Space.Translation(t).MapSubspace(Space.Point(p));
                var cgaQeoScalar = cgaQ.ToVector()[EoIndex];

                var err = Flag(cgaQ.Grade == 1);
                err += Flag(cgaQeoScalar > 1e-8);

                var q1 = cgaQ.ToVector().SubVector(EuclideanOffset, EuclideanDimensions) / cgaQeoScalar;
                var p1 = q1 - t;
                err += (q1 - q).L2Norm();
                err += (p1 - p).L2Norm();
                return err;
            }));
        }
        PrintResults("Point translation (grade 1, recovered positions)", stats);
    }

    /// <summary>
    /// An embedded Euclidean similitude x ↦ s·R·x (including s &lt; 0) acts as such on CGA points and fixes the origin.
    /// (The old test used s = 1, so it could not see that the scale was dropped.)
    /// </summary>
    public void RunEmbedEuclideanSimilitudeBenchmark()
    {
        if (EuclideanDimensions < 2) return;

        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var euclideanSpace = EuclideanQuadraticSpace.Euclidean(EuclideanDimensions);
                var angle = LinFloat64PolarAngle.FromRadians(_random.NextDouble() * Math.PI);

                var rotationMatrix = Matrix<double>.Build.DenseIdentity(EuclideanDimensions);
                rotationMatrix[0, 0] = angle.CosValue;
                rotationMatrix[0, 1] = -angle.SinValue;
                rotationMatrix[1, 0] = angle.SinValue;
                rotationMatrix[1, 1] = angle.CosValue;

                var scale = (_random.NextDouble() * 2.0 + 0.5) * (_random.NextDouble() < 0.5 ? -1.0 : 1.0);
                var euclideanSimilitude = euclideanSpace.SimilitudeFromIsometryMatrix(rotationMatrix, scale);
                var cgaSimilitude = Space.EuclideanSimilitude(euclideanSimilitude);

                var x = RandomPoint();
                var err = RelativeError(MapPoint(cgaSimilitude, x), scale * (rotationMatrix * x));

                var origin = Vector<double>.Build.Dense(EuclideanDimensions);
                var mappedOrigin = cgaSimilitude.MapVector(Space.Point(origin).ToVector());
                err += Math.Abs(Space.MinkowskiSpaceBase.InnerProduct(mappedOrigin, mappedOrigin));
                err += ToEuclidean(mappedOrigin).L2Norm();
                return err;
            }));
        }
        PrintResults("Embedded Euclidean similitude (x ↦ sRx, origin fixed)", stats);
    }

    /// <summary>A translation built from two points maps the first onto the second.</summary>
    public void RunTranslationFromPointsBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var fromPoint = RandomPoint();
                var toPoint = RandomPoint();

                var translator = Space.TranslationFromPoints(fromPoint, toPoint);
                var cgaFrom = Space.Point(fromPoint);
                var mapped = cgaFrom.ToVector().Clone();
                translator.MapVector(cgaFrom.ToVector(), mapped);

                var mappedEuclidean = mapped.SubVector(EuclideanOffset, EuclideanDimensions);
                var err = 0.0;
                for (var i = 0; i < EuclideanDimensions; i++)
                    err += Math.Abs(mappedEuclidean[i] - toPoint[i]);
                return err;
            }));
        }
        PrintResults("Translation from points (fromPoint ↦ toPoint)", stats);
    }

    /// <summary>Scaling a sphere about the origin scales its radius and center by the factor.</summary>
    public void RunSphereDilationBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var rSq = RandomSquaredRadius();
                var scale = _random.NextDouble() * 2.0 + 0.5;
                var expectedRSq = rSq * scale * scale;
                var dilator = Space.Scaling(scale);

                // Origin-centered sphere: center stays at origin
                var originCenter = Vector<double>.Build.Dense(EuclideanDimensions);
                var originSphere = Space.IpnsHyperSphere(originCenter, rSq);
                var mappedOriginSphere = dilator.MapSubspace(originSphere);

                var err = Flag(mappedOriginSphere.SubspaceDimensions == originSphere.SubspaceDimensions);
                var originComponents = Space.DecodeIpnsHyperSphere(mappedOriginSphere);
                err += Math.Abs(originComponents.SquaredRadius - expectedRSq);
                for (var i = 0; i < EuclideanDimensions; i++)
                    err += Math.Abs(originComponents.Center[i]);

                // Off-center sphere: center scales from origin
                var offCenter = RandomPoint();
                var offCenterSphere = Space.IpnsHyperSphere(offCenter, rSq);
                var mappedOffCenterSphere = dilator.MapSubspace(offCenterSphere);
                var offCenterComponents = Space.DecodeIpnsHyperSphere(mappedOffCenterSphere);

                err += Math.Abs(offCenterComponents.SquaredRadius - expectedRSq);
                var expectedCenter = offCenter * scale;
                for (var i = 0; i < EuclideanDimensions; i++)
                    err += Math.Abs(offCenterComponents.Center[i] - expectedCenter[i]);
                return err;
            }));
        }
        PrintResults("Sphere dilation about origin (radius and center scale)", stats);
    }

    /// <summary>Dilation about an arbitrary center preserves that center and scales the radius.</summary>
    public void RunDilationAboutArbitraryCenterBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var center = RandomPoint();
                var scale = _random.NextDouble() * 2.0 + 0.5;
                var rSq = RandomSquaredRadius();

                var sphere = Space.IpnsHyperSphere(center, rSq);
                var dilator = Space.Dilation(scale, center);
                var mappedSphere = dilator.MapSubspace(sphere);
                var components = Space.DecodeIpnsHyperSphere(mappedSphere);

                var err = 0.0;
                for (var i = 0; i < EuclideanDimensions; i++)
                    err += Math.Abs(components.Center[i] - center[i]);
                err += Math.Abs(components.SquaredRadius - rSq * scale * scale);
                return err;
            }));
        }
        PrintResults("Dilation about arbitrary center (center kept, radius scales)", stats);
    }

    /// <summary>A hyperplane reflection keeps points null and reflects them across the plane.</summary>
    public void RunPlaneReflectionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var normal = RandomUnitVector();
                var distance = _random.NextDouble() * 3.0;
                var point = RandomPoint();

                var reflector = Space.HyperPlaneReflection(normal, distance);
                var cgaPoint = Space.Point(point);
                var reflected = cgaPoint.ToVector().Clone();
                reflector.MapVector(cgaPoint.ToVector(), reflected);

                var err = Math.Abs(Space.MinkowskiSpaceBase.InnerProduct(reflected, reflected));

                // The midpoint lies on the plane n · x = d
                var reflectedEuclidean = reflected.SubVector(EuclideanOffset, EuclideanDimensions);
                var midpoint = (point + reflectedEuclidean) / 2.0;
                err += Math.Abs(normal.DotProduct(midpoint) - distance);

                // The displacement is parallel to the normal
                var diff = reflectedEuclidean - point;
                var diffPerp = diff - diff.DotProduct(normal) * normal;
                err += diffPerp.L2Norm();
                return err;
            }));
        }
        PrintResults("Hyperplane reflection (null kept, midpoint on plane)", stats);
    }

    /// <summary>Point reflection through a center keeps points null and makes the center the midpoint.</summary>
    public void RunPointReflectionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var center = RandomPoint();
                var target = RandomPoint();

                var reflector = Space.PointReflection(center);
                var cgaTarget = Space.Point(target);
                var reflected = cgaTarget.ToVector().Clone();
                reflector.MapVector(cgaTarget.ToVector(), reflected);

                var err = Math.Abs(Space.MinkowskiSpaceBase.InnerProduct(reflected, reflected));

                var reflectedEuclidean = reflected.SubVector(EuclideanOffset, EuclideanDimensions);
                var midpoint = (target + reflectedEuclidean) / 2.0;
                for (var i = 0; i < EuclideanDimensions; i++)
                    err += Math.Abs(midpoint[i] - center[i]);
                return err;
            }));
        }
        PrintResults("Point reflection (center is midpoint)", stats);
    }

    /// <summary>
    /// Spherical inversion keeps points null and maps p to the point on ray c→p with |p′ − c|·|p − c| = r².
    /// (The old test read the coordinates of the un-normalised image.)
    /// </summary>
    public void RunPointInversionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var center = RandomPoint();
                var rSq = RandomSquaredRadius();
                var point = RandomPoint();

                while ((point - center).L2Norm() < 1e-3)
                    point = RandomPoint();

                var inversion = Space.SphericalInversion(center, rSq);
                var inverted = inversion.MapVector(Space.Point(point).ToVector());
                var err = Math.Abs(Space.MinkowskiSpaceBase.InnerProduct(inverted, inverted)) / inverted.DotProduct(inverted);

                var offset = point - center;
                var expected = center + rSq / offset.DotProduct(offset) * offset;
                err += RelativeError(ToEuclidean(inverted), expected);
                return err;
            }));
        }
        PrintResults("Spherical inversion (p′ = c + r²(p − c)/|p − c|²)", stats);
    }

    /// <summary>Reflection through the origin negates the Euclidean point.</summary>
    public void RunOriginReflectionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var reflector = Space.OriginReflection();
                var point1 = RandomPoint();

                var p = Space.Point(point1);
                var q = reflector.MapSubspace(p);
                q /= q.ToVector()[EoIndex];

                var point2 = Space.GetCGaEuclideanPart(q).ToVector();
                return (point1 + point2).L2Norm();
            }));
        }
        PrintResults("Origin reflection (x ↦ -x)", stats);
    }

    /// <summary>
    /// A circular rotation fixes every point of its circle and R(θ)∘R(θ) = R(2θ). (The old test expected the circle's
    /// center to be fixed, which is false for a rotation about a circle.)
    /// </summary>
    public void RunCircularRotationBenchmark()
    {
        if (EuclideanDimensions < 3) return;

        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var center = RandomPoint();
                var radius = Math.Sqrt(RandomSquaredRadius());
                var normal = RandomNonZeroVector();
                var radians = _random.NextDouble() * Math.PI;

                var rotor = Space.CircularRotation(center, radius, normal, LinFloat64PolarAngle.FromRadians(radians));
                var rotor2 = Space.CircularRotation(center, radius, normal, LinFloat64PolarAngle.FromRadians(2.0 * radians));
                var err = Flag(rotor.Count % 2 == 0);

                var circlePoint = center + radius * RandomUnitOrthogonalTo(normal / normal.L2Norm());
                err += RelativeError(MapPoint(rotor, circlePoint), circlePoint);

                var x = Space.Point(RandomPoint()).ToVector();
                var twice = ToEuclidean(rotor.MapVector(rotor.MapVector(x)));
                err += RelativeError(twice, ToEuclidean(rotor2.MapVector(x)));
                return err;
            }));
        }
        PrintResults("Circular rotation (circle fixed, R(θ)² = R(2θ))", stats);
    }

    /// <summary>ScaledRigidBodyMotion maps x ↦ s·R(x) + t, with R a rotation about the flat through δ·u.</summary>
    public void RunScaledRigidBodyMotionBenchmark()
    {
        if (EuclideanDimensions < 2) return;

        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var scale = _random.NextDouble() * 2.0 + 0.5;
                var translation = RandomVector(2.0);
                var radians = _random.NextDouble() * Math.PI;
                var pivotDistance = 2.0 * _random.NextDouble() - 1.0;

                var (a, b) = RandomOrthonormalPair();
                var rotationPlane = EuclideanQuadraticSpace.Euclidean(EuclideanDimensions)
                    .Subspace(Matrix<double>.Build.DenseOfColumnVectors(a, b));

                var trs = Space.ScaledRigidBodyMotion(
                    scale, translation, rotationPlane, pivotDistance, LinFloat64PolarAngle.FromRadians(radians));

                // Expected map, read from the stored (orthonormal, oriented) plane basis.
                var u = rotationPlane.BasisVector(0);
                var v = rotationPlane.BasisVector(1);
                var signedAngle = Math.Sign(rotationPlane.Weight) * radians;
                var pivot = pivotDistance * u;

                var x = RandomPoint();
                var expected = scale * (pivot + RotateInPlane(x - pivot, u, v, signedAngle)) + translation;
                return RelativeError(MapPoint(trs, x), expected);
            }));
        }
        PrintResults("Scaled rigid body motion (x ↦ sR(x) + t)", stats);
    }

    /// <summary>A circle reflection is an involution that fixes its circle.</summary>
    public void RunCircleReflectionBenchmark()
    {
        if (EuclideanDimensions < 3) return;

        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var sphereCenter = RandomPoint();
                var sphereRSq = RandomSquaredRadius();
                var planeNormal = RandomUnitVector();
                var planeDist = sphereCenter.DotProduct(planeNormal);

                var planeBivector = EuclideanQuadraticSpace
                    .Euclidean(EuclideanDimensions)
                    .Vector(planeNormal).GaUndual();

                var reflector = Space.CircleReflection(sphereCenter, sphereRSq, planeBivector, planeDist);

                var circlePoint = sphereCenter + Math.Sqrt(sphereRSq) * RandomUnitOrthogonalTo(planeNormal);
                var err = RelativeError(MapPoint(reflector, circlePoint), circlePoint);

                var x = Space.Point(RandomPoint()).ToVector();
                var twice = reflector.MapVector(reflector.MapVector(x));
                err += RelativeError(ToEuclidean(twice), ToEuclidean(x));
                return err;
            }));
        }
        PrintResults("Circle reflection (involution, circle fixed)", stats);
    }

    /// <summary>A 2D rotation about p fixes p and maps p + e₁ to p + (cos θ, sin θ).</summary>
    public void RunRotationAroundPoint2DBenchmark()
    {
        if (EuclideanDimensions != 2) return;

        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var px = _random.NextDouble() * 5.0;
                var py = _random.NextDouble() * 5.0;
                var radians = _random.NextDouble() * Math.PI * 2;

                var rotor = Space.EuclideanRotationAroundPoint2D(LinFloat64Vector2D.Create(px, py), LinFloat64PolarAngle.FromRadians(radians));
                var err = Flag(rotor.Count % 2 == 0);

                var p = Vector<double>.Build.DenseOfArray([px, py]);
                err += RelativeError(MapPoint(rotor, p), p);

                var (s, c) = Math.SinCos(radians);
                err += RelativeError(MapPoint(rotor, p + UnitBasisVector(0)), p + Vector<double>.Build.DenseOfArray([c, s]));
                return err;
            }));
        }
        PrintResults("2D rotation around point (point fixed, counter-clockwise)", stats);
    }

    /// <summary>A 3D rotation about an axis fixes axis points and is right-handed.</summary>
    public void RunRotationAroundAxis3DBenchmark()
    {
        if (EuclideanDimensions != 3) return;

        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var axisPoint = LinFloat64Vector3D.Create(
                    _random.NextDouble() * 5.0,
                    _random.NextDouble() * 5.0,
                    _random.NextDouble() * 5.0);
                var axisDir = LinFloat64Vector3D.Create(0, 0, 1);
                var radians = _random.NextDouble() * Math.PI * 2;

                var rotor = Space.EuclideanRotationAroundAxis3D(axisPoint, axisDir, LinFloat64PolarAngle.FromRadians(radians));
                var err = Flag(rotor.Count % 2 == 0);

                var p = Coordinates(axisPoint);
                var onAxis = p + 2.0 * UnitBasisVector(2);
                err += RelativeError(MapPoint(rotor, onAxis), onAxis);

                var (s, c) = Math.SinCos(radians);
                err += RelativeError(MapPoint(rotor, p + UnitBasisVector(0)), p + Vector<double>.Build.DenseOfArray([c, s, 0.0]));
                return err;
            }));
        }
        PrintResults("3D rotation around axis (axis fixed, right-handed)", stats);
    }

    /// <summary>
    /// The quaternion rotation and the reflection-based axis–angle rotation agree (they had opposite senses before).
    /// </summary>
    public void RunRotationFromQuaternionBenchmark()
    {
        if (EuclideanDimensions != 3) return;

        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var axis = RandomUnitVector();
                var radians = _random.NextDouble() * Math.PI * 2;
                var (sinHalf, cosHalf) = Math.SinCos(0.5 * radians);

                var quaternion = LinFloat64Quaternion.Create(cosHalf, sinHalf * axis[0], sinHalf * axis[1], sinHalf * axis[2]);
                var fromQuaternion = Space.EuclideanRotationFromQuaternion3D(quaternion);
                var fromAxisAngle = Space.EuclideanRotationFromAxisAngle3D(
                    LinFloat64Vector3D.Create(axis[0], axis[1], axis[2]),
                    LinFloat64PolarAngle.FromRadians(radians));

                var x = RandomPoint();
                return RelativeError(MapPoint(fromQuaternion, x), MapPoint(fromAxisAngle, x));
            }));
        }
        PrintResults("Rotation from quaternion vs axis–angle (same map)", stats);
    }

    /// <summary>A motor from a dual quaternion (rotation plus translation) maps the origin to (1, 2, 3).</summary>
    public void RunMotorFromDualQuaternionBenchmark()
    {
        if (EuclideanDimensions != 3) return;

        var stats = new DataStatistics(1);
        stats.Add(Guard(() =>
        {
            var rotation = LinFloat64Quaternion.Create(1, 0, 0, 0).Normalize();
            var translation = LinFloat64Vector3D.Create(1, 2, 3);
            var dualQuaternion = LinFloat64DualQuaternion.TranslationRotation(translation, rotation);

            var motor = Space.MotorFromDualQuaternion3D(dualQuaternion);

            var point = Vector<double>.Build.DenseOfArray([0.0, 0.0, 0.0]);
            var cgaPoint = Space.Point(point);
            var mapped = cgaPoint.ToVector().Clone();
            motor.MapVector(cgaPoint.ToVector(), mapped);

            // Normalize the mapped conformal point to get its Euclidean coordinates
            var conformalDim = Space.MinkowskiSpaceBase.Dimensions;
            var eoScalar = mapped[EoIndex];
            var mappedEuclidean = mapped.SubVector(EuclideanOffset, 3) / eoScalar;

            return Math.Abs(mappedEuclidean[0] - 1.0)
                 + Math.Abs(mappedEuclidean[1] - 2.0)
                 + Math.Abs(mappedEuclidean[2] - 3.0);
        }));
        PrintResults("Motor from dual quaternion (origin ↦ (1, 2, 3))", stats);
    }


    // ============================================================
    // 7. Special conformal transformations
    // ============================================================

    /// <summary>A screw motion is even and translates axis points along the axis.</summary>
    public void RunScrewMotionBenchmark()
    {
        if (EuclideanDimensions != 3) return;

        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var axisPoint = LinFloat64Vector3D.Create(
                    _random.NextDouble(),
                    _random.NextDouble(),
                    _random.NextDouble());
                var axisDir = LinFloat64Vector3D.Create(0, 0, 1);
                var angle = LinFloat64PolarAngle.FromRadians(_random.NextDouble() * Math.PI);
                var distance = _random.NextDouble() * 2.0;

                var screw = Space.ScrewMotion3D(axisPoint, axisDir, angle, distance);
                var err = Flag(screw.Count % 2 == 0);

                var testPoint = axisPoint + 1.0 * axisDir;
                var cgaPoint = Space.Point(Coordinates(testPoint));
                var mapped = cgaPoint.ToVector().Clone();
                screw.MapVector(cgaPoint.ToVector(), mapped);

                var mappedEuclidean = mapped.SubVector(EuclideanOffset, 3);
                var expectedZ = testPoint.Z + distance;
                err += Math.Abs(mappedEuclidean[0] - testPoint.X);
                err += Math.Abs(mappedEuclidean[1] - testPoint.Y);
                err += Math.Abs(mappedEuclidean[2] - expectedZ);
                return err;
            }));
        }
        PrintResults("Screw motion (even; axis points translated)", stats);
    }

    /// <summary>
    /// The loxodromic map fixes source and sink and multiplies the Apollonian ratio |x − a|/|x − b| by e^f.
    /// </summary>
    public void RunLoxodromicTransformationBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var source = RandomPoint();
                var sink = RandomPoint();
                while ((source - sink).L2Norm() < 1e-2)
                    sink = RandomPoint();

                var factor = 2.0 * _random.NextDouble() - 1.0;
                var loxodromic = Space.LoxodromicTransformation(source, sink, factor);

                var err = RelativeError(MapPoint(loxodromic, source), source);
                err += RelativeError(MapPoint(loxodromic, sink), sink);

                var x = RandomPoint();
                var y = MapPoint(loxodromic, x);
                var ratioX = (x - source).L2Norm() / (x - sink).L2Norm();
                var ratioY = (y - source).L2Norm() / (y - sink).L2Norm();
                err += Math.Abs(ratioY / ratioX - Math.Exp(factor));
                return err;
            }));
        }
        PrintResults("Loxodromic transformation (fixed points, multiplier e^f)", stats);
    }

    /// <summary>The transversion maps x ↦ (x + v|x|²)/(1 + 2v·x + |v|²|x|²) (inversion ∘ translation ∘ inversion).</summary>
    public void RunTransversionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var v = RandomVector(0.2);
                var transversor = Space.Transversion(v);
                var x = RandomVector(2.0);

                var xSq = x.DotProduct(x);
                var expected = (x + xSq * v) / (1.0 + 2.0 * v.DotProduct(x) + v.DotProduct(v) * xSq);

                return Flag(transversor.Count % 2 == 0)
                     + RelativeError(MapPoint(transversor, x), expected);
            }));
        }
        PrintResults("Transversion (even, special conformal map)", stats);
    }


    // ============================================================
    // 8. Subspace relations
    // ============================================================

    /// <summary>Metric projection of a point onto an OPNS hyperplane gives its foot point.</summary>
    public void RunProjectionOnPlaneBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var normal = RandomUnitVector();
                var distance = _random.NextDouble() * 3.0;
                var x = RandomPoint();

                var opnsPlane = Space.IpnsHyperPlane(normal, distance).GaUndual();
                var foot = ToEuclidean(opnsPlane.ProjectVector(Space.Point(x).ToVector()));

                var expected = x - (normal.DotProduct(x) - distance) * normal;
                return RelativeError(foot, expected);
            }));
        }
        PrintResults("Projection onto plane (foot point)", stats);
    }

    /// <summary>The rejection of a point from an OPNS hyperplane is parallel to the dual plane vector π.</summary>
    public void RunRejectionFromPlaneBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var normal = RandomUnitVector();
                var distance = _random.NextDouble() * 3.0;

                var ipnsPlane = Space.IpnsHyperPlane(normal, distance);
                var opnsPlane = ipnsPlane.GaUndual();

                var rejected = opnsPlane.RejectVector(Space.Point(RandomPoint()).ToVector());
                return Flag(ipnsPlane.ContainsVector(rejected));
            }));
        }
        PrintResults("Rejection from plane (along the plane's dual vector)", stats);
    }

    /// <summary>X·π = n̂·x − δ: the CGA inner product of a point and a unit IPNS plane is the signed distance.</summary>
    public void RunPointPlaneDistanceBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var normal = RandomUnitVector();
                var distance = _random.NextDouble() * 3.0 + 1.0;
                var x = RandomPoint();

                var plane = Space.IpnsHyperPlane(normal, distance).ToVector();
                var signedDistance = Space.MinkowskiSpaceBase.InnerProduct(Space.Point(x).ToVector(), plane);

                return Math.Abs(signedDistance - (normal.DotProduct(x) - distance));
            }));
        }
        PrintResults("Point-to-plane signed distance (X·π)", stats);
    }

    /// <summary>a⌋b equals the inner product, and c⌋(a∧b) = (c·a)b − (c·b)a.</summary>
    public void RunContractionConsistencyBenchmark()
    {
        if (EuclideanDimensions < 2) return;

        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var metric = Space.MinkowskiSpaceBase;
                var p1 = Space.Point(RandomPoint());
                var p2 = Space.Point(RandomPoint());
                var p3 = Space.Point(RandomPoint());
                var a = p1.ToVector();
                var b = p2.ToVector();
                var c = p3.ToVector();

                var leftContraction = p1.LeftContraction(p2);
                var innerProduct = metric.InnerProduct(a, b);

                var err = Flag(leftContraction.SubspaceDimensions == 0);
                err += Math.Abs(leftContraction.Weight - innerProduct) / Math.Max(1.0, Math.Abs(innerProduct));

                var contracted = p3.LeftContraction(p1.GaOp(p2));
                var expected = metric.InnerProduct(c, a) * b - metric.InnerProduct(c, b) * a;

                err += Flag(contracted.SubspaceDimensions == 1);
                err += (contracted.ToVector() - expected).L2Norm() / Math.Max(1.0, expected.L2Norm());
                return err;
            }));
        }
        PrintResults("Contraction consistency (a⌋b, c⌋(a∧b))", stats);
    }


    // ============================================================
    // 9. Advanced CGa objects
    // ============================================================

    /// <summary>A circle, built as sphere ∧ plane, decodes as Round with the sphere's center and radius.</summary>
    public void RunCircleConstructionBenchmark()
    {
        if (EuclideanDimensions < 3) return;

        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var center = RandomPoint();
                var rSq = RandomSquaredRadius();
                var normal = RandomUnitVector();

                var sphere = Space.IpnsHyperSphere(center, rSq);
                var plane = Space.HyperPlaneReflection(normal, center.DotProduct(normal));
                var planeBlade = Space.MinkowskiSpaceBase.Vector(plane.ReflectionVectorsMatrix.Column(0));

                var circle = sphere.GaOp(planeBlade);
                var err = Flag(circle.SubspaceDimensions == 2);

                var components = Space.DecodeIpnsRound(circle);
                err += Flag(components.Kind == CGaBladeKind.Round);
                err += Math.Abs(components.SquaredRadius - rSq);
                for (var i = 0; i < EuclideanDimensions; i++)
                    err += Math.Abs(components.Center[i] - center[i]);
                return err;
            }));
        }
        PrintResults("Circle construction (sphere ∧ plane, Round)", stats);
    }

    /// <summary>An OPNS point pair decodes as Round with squared radius (distance / 2)² and the original endpoints.</summary>
    public void RunPointPairConstructionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var p1 = RandomPoint();
                var p2 = RandomPoint();

                // Ensure the points are strictly distinct
                while ((p1 - p2).L2Norm() < 1e-3)
                    p2 = RandomPoint();

                var cp1 = Space.Point(p1);
                var cp2 = Space.Point(p2);
                var opnsPointPair = cp1.GaOp(cp2);

                var err = Flag(opnsPointPair.SubspaceDimensions == 2);

                var components = Space.DecodeOpnsRound(opnsPointPair);
                err += Flag(components.Kind == CGaBladeKind.Round);

                var expectedDistSq = (p1 - p2).DotProduct(p1 - p2);
                err += Math.Abs(components.SquaredRadius - expectedDistSq / 4.0);

                // The endpoint order is not guaranteed, so take the better of the two pairings
                var endpoints = components.GetPointPairEndpoints();
                var dist1 = (endpoints.Item1 - p1).L2Norm() + (endpoints.Item2 - p2).L2Norm();
                var dist2 = (endpoints.Item1 - p2).L2Norm() + (endpoints.Item2 - p1).L2Norm();
                err += Math.Min(dist1, dist2);
                return err;
            }));
        }
        PrintResults("Point pair construction (OPNS Round, endpoints)", stats);
    }

    /// <summary>A line p ∧ direction ∧ e_∞ is grade 3 and decodes as Flat.</summary>
    public void RunLineConstructionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var point = RandomPoint();
                var direction = RandomUnitVector();

                var cgaPoint = Space.Point(point);
                var euclideanDir = EuclideanQuadraticSpace.Euclidean(EuclideanDimensions).Vector(direction);
                var cgaDir = Space.EuclideanSubspace(euclideanDir);
                var line = cgaPoint.GaOp(cgaDir).GaOp(Space.Ei());

                var err = Flag(line.SubspaceDimensions == 3);

                var components = Space.DecodeOpnsFlat(line);
                err += Flag(components.Kind == CGaBladeKind.Flat);
                return err;
            }));
        }
        PrintResults("Line construction (grade 3, Flat)", stats);
    }


    // ============================================================
    // 10. PGA subalgebra
    // ============================================================

    /// <summary>A PGA translation is even and translates CGA points by a.</summary>
    public void RunPgaTranslationBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var a = RandomVector(2.0);
                var translator = Space.PGaTranslation(a);
                var x = RandomPoint();

                return Flag(translator.Count % 2 == 0)
                     + RelativeError(MapPoint(translator, x), x + a);
            }));
        }
        PrintResults("PGA translation (even, x ↦ x + a)", stats);
    }

    /// <summary>
    /// A PGA 2D rotation about p fixes p and maps p + e₁ to p + (cos θ, sin θ). (The old test only checked that the
    /// object was constructed.)
    /// </summary>
    public void RunPgaRotationBenchmark()
    {
        if (EuclideanDimensions != 2) return;

        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var radians = _random.NextDouble() * Math.PI * 2;
                var px = _random.NextDouble() * 5.0;
                var py = _random.NextDouble() * 5.0;

                var rotor = Space.PGaEuclideanRotationAroundPoint2D(
                    LinFloat64Vector2D.Create(px, py),
                    LinFloat64PolarAngle.FromRadians(radians));

                var err = Flag(rotor.Count % 2 == 0);

                var p = Vector<double>.Build.DenseOfArray([px, py]);
                err += RelativeError(MapPoint(rotor, p), p);

                var (s, c) = Math.SinCos(radians);
                err += RelativeError(MapPoint(rotor, p + UnitBasisVector(0)), p + Vector<double>.Build.DenseOfArray([c, s]));
                return err;
            }));
        }
        PrintResults("PGA 2D rotation around point (point fixed, counter-clockwise)", stats);
    }

    /// <summary>
    /// A PGA hyperplane reflection is odd and maps x ↦ x − 2(n·x − δ)/|n|²·n for the plane n·x = δ (n not unit).
    /// (The old test only checked the parity.)
    /// </summary>
    public void RunPgaPlaneReflectionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var normal = RandomNonZeroVector(2.0);
                var distance = _random.NextDouble() * 3.0;
                var reflector = Space.PGaHyperPlaneReflection(normal, distance);

                var x = RandomPoint();
                var nSq = normal.DotProduct(normal);
                var expected = x - 2.0 * (normal.DotProduct(x) - distance) / nSq * normal;

                return Flag(reflector.Count % 2 == 1)
                     + RelativeError(MapPoint(reflector, x), expected);
            }));
        }
        PrintResults("PGA plane reflection (odd, x ↦ x − 2(n·x − δ)n/|n|²)", stats);
    }

    /// <summary>
    /// A PGA point reflection keeps points null, fixes its center p, and maps x ↦ 2p − x.
    /// (Fix: the old expected image of x = p + o was 2p − o instead of 2p − x = p − o, so every trial failed.)
    /// </summary>
    public void RunPgaPointReflectionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var point = RandomPoint();
                var reflector = Space.PGaPointReflection(point);

                var mappedCenter = reflector.MapVector(Space.Point(point).ToVector());
                var err = Math.Abs(Space.MinkowskiSpaceBase.InnerProduct(mappedCenter, mappedCenter))
                          / mappedCenter.DotProduct(mappedCenter);
                err += RelativeError(ToEuclidean(mappedCenter), point);

                var x = point + _random.GetMathNetRealVector(EuclideanDimensions, 1.0);
                err += RelativeError(MapPoint(reflector, x), 2.0 * point - x);
                return err;
            }));
        }
        PrintResults("PGA point reflection (fixes center, x ↦ 2p − x)", stats);
    }

    /// <summary>A PGA line reflection (half-turn about a line in 3D) fixes points on the line.</summary>
    public void RunPgaLineReflectionBenchmark()
    {
        if (EuclideanDimensions != 3) return;

        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var pointOnLine = LinFloat64Vector3D.Create(
                    _random.NextDouble() * 5.0,
                    _random.NextDouble() * 5.0,
                    _random.NextDouble() * 5.0);
                var lineDir = LinFloat64Vector3D.Create(0, 0, 1);

                var lineReflector = Space.PGaLineReflection3D(pointOnLine, lineDir);

                var testPoint = pointOnLine + 2.0 * lineDir;
                var cgaPoint = Space.Point(Coordinates(testPoint));
                var mapped = cgaPoint.ToVector().Clone();
                lineReflector.MapVector(cgaPoint.ToVector(), mapped);

                var mappedEuclidean = mapped.SubVector(EuclideanOffset, 3);
                return Math.Abs(mappedEuclidean[0] - testPoint.X)
                     + Math.Abs(mappedEuclidean[1] - testPoint.Y)
                     + Math.Abs(mappedEuclidean[2] - testPoint.Z);
            }));
        }
        PrintResults("PGA line reflection 3D (line points fixed)", stats);
    }

    /// <summary>
    /// A PGA glide reflection reflects in the plane and translates parallel to it. (The old test built its translation
    /// from two different random vectors, so it was not orthogonal to the normal.)
    /// </summary>
    public void RunPgaGlideReflectionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var normal = RandomUnitVector();
                var distance = _random.NextDouble() * 3.0;
                var translation = 2.0 * RandomUnitOrthogonalTo(normal) * _random.NextDouble();

                var glide = Space.PGaGlideReflection(normal, distance, translation);
                var x = RandomPoint();
                var expected = x - 2.0 * (normal.DotProduct(x) - distance) * normal + translation;

                return RelativeError(MapPoint(glide, x), expected);
            }));
        }
        PrintResults("PGA glide reflection (reflect + parallel translation)", stats);
    }

    /// <summary>The motor maps oriented plane A onto oriented plane B (including the antiparallel case).</summary>
    public void RunPgaMotorToAlignPlanesBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var normalA = RandomUnitVector();
                var distA = _random.NextDouble() * 3.0;
                var normalB = trial % 10 == 0 ? -normalA : RandomUnitVector();
                var distB = _random.NextDouble() * 3.0;

                var motor = Space.PGaMotorToAlignPlanes(normalA, distA, normalB, distB);
                var err = Flag(motor.Count % 2 == 0);

                // Image of the IPNS plane A, rescaled to a unit Euclidean normal (positive factor keeps orientation).
                var image = motor.MapVector(Space.IpnsHyperPlane(normalA, distA).ToVector());
                image /= image.SubVector(EuclideanOffset, EuclideanDimensions).L2Norm();

                err += RelativeError(image, Space.IpnsHyperPlane(normalB, distB).ToVector());
                return err;
            }));
        }
        PrintResults("PGA motor aligning planes (A ↦ B, oriented)", stats);
    }

    /// <summary>A PGA screw motion in 3D is even and translates axis points along the axis.</summary>
    public void RunPgaScrewMotionBenchmark()
    {
        if (EuclideanDimensions != 3) return;

        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var axisPoint = LinFloat64Vector3D.Create(
                    _random.NextDouble() * 5.0,
                    _random.NextDouble() * 5.0,
                    _random.NextDouble() * 5.0);
                var axisDir = LinFloat64Vector3D.Create(0, 0, 1);
                var angle = LinFloat64PolarAngle.FromRadians(_random.NextDouble() * Math.PI);
                var distance = _random.NextDouble() * 2.0;

                var screw = Space.PGaScrewMotion3D(axisPoint, axisDir, angle, distance);
                var err = Flag(screw.Count % 2 == 0);

                var testPoint = axisPoint + 1.0 * axisDir;
                var cgaPoint = Space.Point(Coordinates(testPoint));
                var mapped = cgaPoint.ToVector().Clone();
                screw.MapVector(cgaPoint.ToVector(), mapped);

                var mappedEuclidean = mapped.SubVector(EuclideanOffset, 3);
                var expectedZ = testPoint.Z + distance;
                err += Math.Abs(mappedEuclidean[0] - testPoint.X);
                err += Math.Abs(mappedEuclidean[1] - testPoint.Y);
                err += Math.Abs(mappedEuclidean[2] - expectedZ);
                return err;
            }));
        }
        PrintResults("PGA screw motion 3D (even; axis points translated)", stats);
    }

    /// <summary>A PGA rotation about an axis in 3D is even and fixes points on the axis.</summary>
    public void RunPgaRotationAroundAxis3DBenchmark()
    {
        if (EuclideanDimensions != 3) return;

        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var axisPoint = LinFloat64Vector3D.Create(
                    _random.NextDouble() * 5.0,
                    _random.NextDouble() * 5.0,
                    _random.NextDouble() * 5.0);
                var axisDir = LinFloat64Vector3D.Create(0, 0, 1);
                var angle = LinFloat64PolarAngle.FromRadians(_random.NextDouble() * Math.PI);

                var rotor = Space.PGaEuclideanRotationAroundAxis3D(axisPoint, axisDir, angle);
                var err = Flag(rotor.Count % 2 == 0);

                var testPoint = axisPoint + 2.0 * axisDir;
                var cgaPoint = Space.Point(Coordinates(testPoint));
                var mapped = cgaPoint.ToVector().Clone();
                rotor.MapVector(cgaPoint.ToVector(), mapped);

                var mappedEuclidean = mapped.SubVector(EuclideanOffset, 3);
                err += Math.Abs(mappedEuclidean[0] - testPoint.X);
                err += Math.Abs(mappedEuclidean[1] - testPoint.Y);
                err += Math.Abs(mappedEuclidean[2] - testPoint.Z);
                return err;
            }));
        }
        PrintResults("PGA rotation around axis 3D (even; axis points fixed)", stats);
    }

    /// <summary>A PGA motor from a dual quaternion maps the origin to (1, 2, 3).</summary>
    public void RunPgaMotorFromDualQuaternionBenchmark()
    {
        if (EuclideanDimensions != 3) return;

        var stats = new DataStatistics(1);
        stats.Add(Guard(() =>
        {
            var rotation = LinFloat64Quaternion.Create(1, 0, 0, 0).Normalize();
            var translation = LinFloat64Vector3D.Create(1, 2, 3);
            var dualQuaternion = LinFloat64DualQuaternion.TranslationRotation(translation, rotation);

            var motor = Space.PGaMotorFromDualQuaternion3D(dualQuaternion);

            var point = Vector<double>.Build.DenseOfArray([0.0, 0.0, 0.0]);
            var cgaPoint = Space.Point(point);
            var mapped = cgaPoint.ToVector().Clone();
            motor.MapVector(cgaPoint.ToVector(), mapped);

            // Normalize the mapped conformal point to get its Euclidean coordinates
            var conformalDim = Space.MinkowskiSpaceBase.Dimensions;
            var eoScalar = mapped[EoIndex];
            var mappedEuclidean = mapped.SubVector(EuclideanOffset, 3) / eoScalar;

            return Math.Abs(mappedEuclidean[0] - 1.0)
                 + Math.Abs(mappedEuclidean[1] - 2.0)
                 + Math.Abs(mappedEuclidean[2] - 3.0);
        }));
        PrintResults("PGA motor from dual quaternion (origin ↦ (1, 2, 3))", stats);
    }


    // ============================================================
    // 11. Decoder consistency
    // ============================================================

    /// <summary>GetBladeKind and the IsRound / IsFlat / IsDirection / IsTangent predicates agree, and IPNS and OPNS kinds correspond.</summary>
    public void RunDecoderKindConsistencyBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var ipnsSphere = Space.IpnsHyperSphere(RandomPoint(), RandomSquaredRadius());
                var kind = Space.GetBladeKind(ipnsSphere);

                var err = 0.0;
                if (kind == CGaBladeKind.Round)
                {
                    err += Flag(Space.IsRound(ipnsSphere));
                    err += Flag(!Space.IsFlat(ipnsSphere));
                    err += Flag(!Space.IsDirection(ipnsSphere));
                    err += Flag(!Space.IsTangent(ipnsSphere));
                }

                var opnsSphere = ipnsSphere.GaUndual();
                err += Flag(Space.GetIpnsBladeKind(ipnsSphere) == Space.GetOpnsBladeKind(opnsSphere));
                return err;
            }));
        }
        PrintResults("Decoder kind consistency (predicates, IPNS vs OPNS)", stats);
    }

    /// <summary>Decoding a sphere, re-encoding its components and decoding again reproduces the object.</summary>
    public void RunDecodeEncodeSymmetryBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var ipnsSphere = Space.IpnsHyperSphere(RandomPoint(), RandomSquaredRadius());

                var components = Space.DecodeIpnsHyperSphere(ipnsSphere);
                var reconstructed = components.GetIpnsRoundBlade();
                var reComponents = Space.DecodeIpnsRound(reconstructed);

                var err = Flag(reComponents.Kind == components.Kind);
                err += Math.Abs(reComponents.SquaredRadius - components.SquaredRadius);
                for (var i = 0; i < EuclideanDimensions; i++)
                    err += Math.Abs(reComponents.Center[i] - components.Center[i]);

                // The reconstructed blade must be proportional to the original
                var reconstructedVector = reconstructed.ToVector();
                var originalVector = ipnsSphere.ToVector();

                var scaleRatio = 0.0;
                for (var i = 0; i < originalVector.Count; i++)
                {
                    if (Math.Abs(originalVector[i]) > Space.Tolerances.Zero)
                    {
                        scaleRatio = reconstructedVector[i] / originalVector[i];
                        break;
                    }
                }

                for (var i = 0; i < originalVector.Count; i++)
                {
                    if (Math.Abs(originalVector[i]) > Space.Tolerances.Zero)
                    {
                        var ratio = reconstructedVector[i] / originalVector[i];
                        err += Math.Abs(ratio - scaleRatio);
                    }
                }
                return err;
            }));
        }
        PrintResults("Decode / encode symmetry (kind, radius, center, proportionality)", stats);
    }

    /// <summary>The specialised hypersphere decoder and the general round decoder agree, attitude included.</summary>
    public void RunHyperSphereVsRoundDecoderBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var sphere = Space.IpnsHyperSphere(RandomPoint(), RandomSquaredRadius());

                var hyperSphereComponents = Space.DecodeIpnsHyperSphere(sphere);
                var roundComponents = Space.DecodeIpnsRound(sphere);

                var err = Flag(hyperSphereComponents.Kind == roundComponents.Kind);
                err += Math.Abs(hyperSphereComponents.SquaredRadius - roundComponents.SquaredRadius);
                err += RelativeError(hyperSphereComponents.Center, roundComponents.Center);
                err += Flag(hyperSphereComponents.GetVGaAttitude().IsSameSubspace(roundComponents.GetVGaAttitude()));
                return err;
            }));
        }
        PrintResults("Hypersphere decoder vs round decoder (agree, attitude included)", stats);
    }


    // =================================================================================================
    //  Reporting
    // =================================================================================================

    private void PrintResults(string testName, DataStatistics stats)
    {
        if (stats.GetMax().IsNearZero(DisplayTolerance)) return;

        Console.WriteLine($"\n[{SpaceName}] Dimension: {EuclideanDimensions}, [{testName}]");
        Console.WriteLine($"{"Minimum Error",-15}: {stats.GetMin(),12:E5}");
        Console.WriteLine($"{" Median Error",-15}: {stats.GetMedian(),12:E5}");
        Console.WriteLine($"{"Maximum Error",-15}: {stats.GetMax(),12:E5}");
        Console.WriteLine($"{"Modified Z-Score Outlier Ratio",-15}: {stats.GetModifiedZScoreOutlierRatio(),12:E5}");
        Console.WriteLine();
    }

    /// <summary>NEW. A random weighted Euclidean k-blade (the span of k random vectors; its weight is their volume).</summary>
    private EuclideanSubspace RandomAttitude(int k)
        => Space.EuclideanSpaceBase.Subspace(
            Matrix<double>.Build.Dense(EuclideanDimensions, k, (_, _) => 2.0 * _random.NextDouble() - 1.0)
        );

    /// <summary>
    /// NEW. Error of decoded components against the encoded ones: kind (1 if wrong), oriented and weighted attitude
    /// (blade distance relative to max(1, |weight|)), center (relative; skipped when null), squared radius (relative).
    /// </summary>
    private static double ComponentsError(
        WittCGaBladeComponents components,
        CGaBladeKind expectedKind,
        EuclideanSubspace expectedAttitude,
        Vector<double>? expectedCenter,
        double expectedSquaredRadius)
    {
        var err = Flag(components.Kind == expectedKind);

        err += AttitudeError(components.GetVGaAttitude(), expectedAttitude);

        if (expectedCenter is not null)
            err += RelativeError(components.Center, expectedCenter);

        err += Math.Abs(components.SquaredRadius - expectedSquaredRadius)
               / Math.Max(1.0, Math.Abs(expectedSquaredRadius));

        return err;
    }

    /// <summary>
    /// NEW. Encode → decode round trip for every blade family, OPNS and IPNS: kind, oriented weighted attitude,
    /// center (foot point from the origin for flats), and squared radius. This covers the sign conventions of the
    /// dual encoders and decoders, which the other benchmarks only test up to orientation or not at all.
    /// </summary>
    public void RunEncodeDecodeRoundTripBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var n = EuclideanDimensions;
                var center = RandomPoint();
                var rSq = RandomSquaredRadius();

                var flatAttitude = RandomAttitude(1 + _random.Next(n - 1));   // 1 … n−1
                var roundAttitude = RandomAttitude(1 + _random.Next(n));      // 1 … n
                var foot = center - flatAttitude.ProjectVector(center);

                const CGaBladeKind direction = CGaBladeKind.Direction;
                const CGaBladeKind flat = CGaBladeKind.Flat;
                const CGaBladeKind tangent = CGaBladeKind.Tangent;
                const CGaBladeKind round = CGaBladeKind.Round;

                var err = 0.0;

                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsDirection(flatAttitude)), direction, flatAttitude, null, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsDirection(flatAttitude)), direction, flatAttitude, null, 0.0);

                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsFlat(center, flatAttitude)), flat, flatAttitude, foot, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsFlat(center, flatAttitude)), flat, flatAttitude, foot, 0.0);

                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsTangent(center, roundAttitude)), tangent, roundAttitude, center, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsTangent(center, roundAttitude)), tangent, roundAttitude, center, 0.0);

                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsRound(center, roundAttitude, rSq)), round, roundAttitude, center, rSq);
                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsRound(center, roundAttitude, rSq)), round, roundAttitude, center, rSq);
                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsRound(center, roundAttitude, -rSq)), round, roundAttitude, center, -rSq);

                return err;
            }));
        }
        PrintResults("Encode / decode round trip (all kinds, OPNS & IPNS, oriented attitude)", stats);
    }

    private const CGaBladeKind KindDirection = CGaBladeKind.Direction;

    private const CGaBladeKind KindFlat = CGaBladeKind.Flat;

    private const CGaBladeKind KindTangent = CGaBladeKind.Tangent;

    private const CGaBladeKind KindRound = CGaBladeKind.Round;

    /// <summary>Random grade for flats and directions: 1 … n−1.</summary>
    private int RandomFlatGrade() => 1 + _random.Next(EuclideanDimensions - 1);

    /// <summary>Random grade for tangents and rounds: 1 … n.</summary>
    private int RandomRoundGrade() => 1 + _random.Next(EuclideanDimensions);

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

    /// <summary>Orthogonal projection of v onto the column span of the orthonormal basis q.</summary>
    private static Vector<double> ProjectOnto(Matrix<double> q, Vector<double> v)
        => q * q.TransposeThisAndMultiply(v);

    /// <summary>Foot point (closest point to the origin) of the flat through c with orthonormal direction basis q.</summary>
    private static Vector<double> FootPoint(Matrix<double> q, Vector<double> c)
        => c - ProjectOnto(q, c);

    /// <summary>
    /// Unoriented, unweighted distance between span(actual) and span(expectedBasis): ‖Q_e − Q_a(Q_aᵀQ_e)‖_F, or 1 if
    /// the dimensions differ.
    /// </summary>
    private static double SubspaceError(EuclideanSubspace actual, Matrix<double> expectedBasis)
    {
        if (actual.SubspaceDimensions != expectedBasis.ColumnCount)
            return 1.0;

        if (expectedBasis.ColumnCount == 0)
            return 0.0;

        var qa = actual.BasisMatrix;
        return (expectedBasis - qa * qa.TransposeThisAndMultiply(expectedBasis)).FrobeniusNorm();
    }

    /// <summary>Euclidean distance from x to the k-sphere with center c, radius ρ, and orthonormal carrier basis q.</summary>
    private static double DistanceToRound(Matrix<double> q, Vector<double> c, double radius, Vector<double> x)
    {
        var v = x - c;
        var parallel = ProjectOnto(q, v);
        var perpendicularSq = (v - parallel).DotProduct(v - parallel);
        var radial = parallel.L2Norm() - radius;
        return Math.Sqrt(perpendicularSq + radial * radial);
    }

    /// <summary>The attitude E with its basis vectors rotated by angle in the oriented plane (u, v); weight kept.</summary>
    private EuclideanSubspace RotateAttitude(EuclideanSubspace attitude, Vector<double> u, Vector<double> v, double angle)
    {
        var basis = attitude.BasisMatrix;
        var rotated = Matrix<double>.Build.Dense(basis.RowCount, basis.ColumnCount);

        for (var j = 0; j < basis.ColumnCount; j++)
            rotated.SetColumn(j, RotateInPlane(basis.Column(j), u, v, angle));

        return Space.EuclideanSpaceBase.Subspace(rotated, attitude.Weight, assumeOrthonormal: true);
    }

    /// <summary>Relative error |a − b| / max(1, |b|).</summary>
    private static double ScalarError(double actual, double expected)
        => Math.Abs(actual - expected) / Math.Max(1.0, Math.Abs(expected));

    /// <summary>
    /// Representation-specific predicates: IsOpns*/IsIpns* accept their own encoding and reject the dual one, the
    /// hyperplane and hypersphere predicates match their constructors, and e_∞ is not a hyperplane.
    /// </summary>
    public void RunRepresentationClassificationBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var center = RandomPoint();
                var rSq = RandomSquaredRadius();
                var flatAttitude = RandomAttitude(RandomFlatGrade());
                var roundAttitude = RandomAttitude(RandomRoundGrade());

                var err = 0.0;

                var opnsFlat = Space.OpnsFlat(center, flatAttitude);
                err += Flag(Space.IsOpnsFlat(opnsFlat)) + Flag(!Space.IsIpnsFlat(opnsFlat));
                err += Flag(Space.GetOpnsBladeKind(opnsFlat) == KindFlat);

                var ipnsFlat = Space.IpnsFlat(center, flatAttitude);
                err += Flag(Space.IsIpnsFlat(ipnsFlat)) + Flag(!Space.IsOpnsFlat(ipnsFlat));
                err += Flag(Space.GetIpnsBladeKind(ipnsFlat) == KindFlat);

                err += Flag(Space.IsOpnsDirection(Space.OpnsDirection(flatAttitude)));
                err += Flag(Space.IsIpnsDirection(Space.IpnsDirection(flatAttitude)));

                var opnsTangent = Space.OpnsTangent(center, roundAttitude);
                err += Flag(Space.IsOpnsTangent(opnsTangent)) + Flag(!Space.IsRound(opnsTangent));
                err += Flag(Space.GetOpnsBladeKind(opnsTangent) == KindTangent);

                var ipnsTangent = Space.IpnsTangent(center, roundAttitude);
                err += Flag(Space.IsIpnsTangent(ipnsTangent));
                err += Flag(Space.GetIpnsBladeKind(ipnsTangent) == KindTangent);

                var opnsRound = Space.OpnsRound(center, roundAttitude, rSq);
                err += Flag(Space.IsOpnsRound(opnsRound)) + Flag(!Space.IsTangent(opnsRound));
                err += Flag(Space.GetOpnsBladeKind(opnsRound) == KindRound);

                var ipnsRound = Space.IpnsRound(center, roundAttitude, -rSq);
                err += Flag(Space.IsIpnsRound(ipnsRound));
                err += Flag(Space.GetIpnsBladeKind(ipnsRound) == KindRound);

                var ipnsPlane = Space.IpnsHyperPlane(RandomUnitVector(), _random.NextDouble() * 3.0);
                var opnsPlane = ipnsPlane.GaUndual();
                err += Flag(Space.IsIpnsHyperPlane(ipnsPlane)) + Flag(Space.IsHyperPlane(ipnsPlane)) + Flag(!Space.IsOpnsHyperPlane(ipnsPlane));
                err += Flag(Space.IsOpnsHyperPlane(opnsPlane)) + Flag(Space.IsHyperPlane(opnsPlane)) + Flag(!Space.IsIpnsHyperPlane(opnsPlane));
                err += Flag(!Space.IsHyperPlane(Space.Ei()));

                var ipnsSphere = Space.IpnsHyperSphere(center, rSq);
                err += Flag(Space.IsIpnsHyperSphere(ipnsSphere)) + Flag(Space.IsPointOrHyperSphere(ipnsSphere));
                err += Flag(Space.IsOpnsHyperSphere(ipnsSphere.GaUndual()));

                var ipnsPoint = Space.IpnsHyperSphere(center, 0.0);
                err += Flag(Space.IsIpnsPointOrHyperSphere(ipnsPoint)) + Flag(!Space.IsIpnsHyperSphere(ipnsPoint));

                return err;
            }));
        }
        PrintResults("Representation-specific classification (OPNS vs IPNS predicates)", stats);
    }

    /// <summary>DecodeOpnsBlade(X) and DecodeIpnsBlade(X*) give the same components for every kind.</summary>
    public void RunDualityConsistencyBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var center = RandomPoint();
                var rSq = RandomSquaredRadius();
                var flatAttitude = RandomAttitude(RandomFlatGrade());
                var roundAttitude = RandomAttitude(RandomRoundGrade());

                var blades = new[]
                {
                    Space.OpnsDirection(flatAttitude),
                    Space.OpnsFlat(center, flatAttitude),
                    Space.OpnsTangent(center, roundAttitude),
                    Space.OpnsRound(center, roundAttitude, rSq),
                    Space.OpnsRound(center, roundAttitude, -rSq)
                };

                var err = 0.0;
                foreach (var blade in blades)
                {
                    var opns = Space.DecodeOpnsBlade(blade);
                    var ipns = Space.DecodeIpnsBlade(blade.GaDual());

                    err += Flag(opns.Kind == ipns.Kind);
                    err += AttitudeError(ipns.GetVGaAttitude(), opns.GetVGaAttitude());
                    err += ScalarError(ipns.SquaredRadius, opns.SquaredRadius);

                    if (opns.Kind != KindDirection)
                        err += RelativeError(ipns.Center, opns.Center);
                }

                return err;
            }));
        }
        PrintResults("OPNS / IPNS duality (Decode(X) = Decode(X*))", stats);
    }

    /// <summary>
    /// Decoding is covariant with the blade weight: for X·s (s = ±10^[−3, 3]) the kind, center and radius are unchanged
    /// and the attitude is scaled by s.
    /// </summary>
    public void RunScaleInvarianceBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var center = RandomPoint();
                var rSq = RandomSquaredRadius();
                var flatAttitude = RandomAttitude(RandomFlatGrade());
                var roundAttitude = RandomAttitude(RandomRoundGrade());

                var s = Math.Pow(10.0, 6.0 * _random.NextDouble() - 3.0) * (_random.NextDouble() < 0.5 ? -1.0 : 1.0);
                var flatFoot = center - flatAttitude.ProjectVector(center);

                var err = 0.0;

                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsDirection(flatAttitude).Times(s)), KindDirection, flatAttitude.Times(s), null, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsDirection(flatAttitude).Times(s)), KindDirection, flatAttitude.Times(s), null, 0.0);
                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsFlat(center, flatAttitude).Times(s)), KindFlat, flatAttitude.Times(s), flatFoot, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsFlat(center, flatAttitude).Times(s)), KindFlat, flatAttitude.Times(s), flatFoot, 0.0);
                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsTangent(center, roundAttitude).Times(s)), KindTangent, roundAttitude.Times(s), center, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsTangent(center, roundAttitude).Times(s)), KindTangent, roundAttitude.Times(s), center, 0.0);
                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsRound(center, roundAttitude, rSq).Times(s)), KindRound, roundAttitude.Times(s), center, rSq);
                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsRound(center, roundAttitude, rSq).Times(s)), KindRound, roundAttitude.Times(s), center, rSq);

                return err;
            }));
        }
        PrintResults("Weight covariance (Decode(sX): same geometry, attitude × s)", stats);
    }

    /// <summary>
    /// The decoded weight equals |E| for every kind (OPNS, IPNS and kind-agnostic decoders), and every Normalize*
    /// method gives weight 1 without changing the center or radius.
    /// </summary>
    public void RunWeightAndNormalizationBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var center = RandomPoint();
                var rSq = RandomSquaredRadius();
                var flatAttitude = RandomAttitude(RandomFlatGrade());
                var roundAttitude = RandomAttitude(RandomRoundGrade());

                var opnsBlades = new[]
                {
                    (Space.OpnsDirection(flatAttitude), flatAttitude.Magnitude()),
                    (Space.OpnsFlat(center, flatAttitude), flatAttitude.Magnitude()),
                    (Space.OpnsTangent(center, roundAttitude), roundAttitude.Magnitude()),
                    (Space.OpnsRound(center, roundAttitude, rSq), roundAttitude.Magnitude())
                };

                var ipnsBlades = new[]
                {
                    (Space.IpnsDirection(flatAttitude), flatAttitude.Magnitude()),
                    (Space.IpnsFlat(center, flatAttitude), flatAttitude.Magnitude()),
                    (Space.IpnsTangent(center, roundAttitude), roundAttitude.Magnitude()),
                    (Space.IpnsRound(center, roundAttitude, rSq), roundAttitude.Magnitude())
                };

                var err = 0.0;

                foreach (var (blade, weight) in opnsBlades)
                {
                    err += ScalarError(Space.DecodeOpnsBladeWeight(blade), weight);
                    err += ScalarError(Space.DecodeBladeWeight(blade), weight);

                    var normalized = Space.NormalizeOpnsBlade(blade);
                    err += ScalarError(Space.DecodeOpnsBladeWeight(normalized), 1.0);
                    err += ScalarError(Space.DecodeBladeWeight(Space.NormalizeBlade(blade)), 1.0);

                    var before = Space.DecodeOpnsBlade(blade);
                    var after = Space.DecodeOpnsBlade(normalized);
                    err += ScalarError(after.SquaredRadius, before.SquaredRadius);
                    if (before.Kind != KindDirection)
                        err += RelativeError(after.Center, before.Center);
                }

                foreach (var (blade, weight) in ipnsBlades)
                {
                    err += ScalarError(Space.DecodeIpnsBladeWeight(blade), weight);

                    var normalized = Space.NormalizeIpnsBlade(blade);
                    err += ScalarError(Space.DecodeIpnsBladeWeight(normalized), 1.0);

                    var before = Space.DecodeIpnsBlade(blade);
                    var after = Space.DecodeIpnsBlade(normalized);
                    err += ScalarError(after.SquaredRadius, before.SquaredRadius);
                    if (before.Kind != KindDirection)
                        err += RelativeError(after.Center, before.Center);
                }

                return err;
            }));
        }
        PrintResults("Blade weights and Normalize* (weight |E|, then 1; geometry kept)", stats);
    }

    /// <summary>
    /// Every Opns*To* and Ipns*To* conversion keeps the attitude and produces the expected center (foot point for
    /// flats) and squared radius.
    /// </summary>
    public void RunBladeConversionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var c = RandomPoint();
                var rSq = RandomSquaredRadius();
                var e = RandomAttitude(RandomFlatGrade());
                var foot = c - e.ProjectVector(c);

                var err = 0.0;

                // OPNS
                var oDir = Space.OpnsDirection(e);
                var oFlat = Space.OpnsFlat(c, e);
                var oTan = Space.OpnsTangent(c, e);
                var oRound = Space.OpnsRound(c, e, rSq);

                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsDirectionToFlat(oDir, c)), KindFlat, e, foot, 0.0);
                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsDirectionToTangent(oDir, c)), KindTangent, e, c, 0.0);
                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsDirectionToRound(oDir, c, rSq)), KindRound, e, c, rSq);

                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsFlatToDirection(oFlat)), KindDirection, e, null, 0.0);
                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsFlatToTangent(oFlat)), KindTangent, e, foot, 0.0);
                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsFlatToRound(oFlat, rSq)), KindRound, e, foot, rSq);

                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsTangentToDirection(oTan)), KindDirection, e, null, 0.0);
                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsTangentToFlat(oTan)), KindFlat, e, foot, 0.0);
                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsTangentToRound(oTan, rSq)), KindRound, e, c, rSq);

                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsRoundToDirection(oRound)), KindDirection, e, null, 0.0);
                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsRoundToFlat(oRound)), KindFlat, e, foot, 0.0);
                err += ComponentsError(Space.DecodeOpnsBlade(Space.OpnsRoundToTangent(oRound)), KindTangent, e, c, 0.0);

                // IPNS
                var iDir = Space.IpnsDirection(e);
                var iFlat = Space.IpnsFlat(c, e);
                var iTan = Space.IpnsTangent(c, e);
                var iRound = Space.IpnsRound(c, e, rSq);

                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsDirectionToFlat(iDir, c)), KindFlat, e, foot, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsDirectionToTangent(iDir, c)), KindTangent, e, c, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsDirectionToRound(iDir, c, rSq)), KindRound, e, c, rSq);

                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsFlatToDirection(iFlat)), KindDirection, e, null, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsFlatToTangent(iFlat)), KindTangent, e, foot, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsFlatToRound(iFlat, rSq)), KindRound, e, foot, rSq);

                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsTangentToDirection(iTan)), KindDirection, e, null, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsTangentToFlat(iTan)), KindFlat, e, foot, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsTangentToRound(iTan, rSq)), KindRound, e, c, rSq);

                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsRoundToDirection(iRound)), KindDirection, e, null, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsRoundToFlat(iRound)), KindFlat, e, foot, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(Space.IpnsRoundToTangent(iRound)), KindTangent, e, c, 0.0);

                return err;
            }));
        }
        PrintResults("Blade conversions (direction / flat / tangent / round, OPNS & IPNS)", stats);
    }

    /// <summary>
    /// Affinely independent sample points: y₀ = 0 and yᵢ = sᵢ·eᵢ (i = 1…k) with |sᵢ| ∈ [1, 5] and random signs, mapped
    /// to center + basis·yᵢ. Independence holds by construction, whatever the random generator returns.
    /// </summary>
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

    /// <summary>
    /// Constructors from points: Opns/Ipns Real/Imaginary rounds through k+1 points of a known k-sphere, Opns/Ipns
    /// flats through k+1 points of a known k-flat, and IpnsFlat(signedDistance, normal). The decoded center, radius and
    /// carrier must match, and every input point must lie on the real objects.
    /// </summary>
    /// <remarks>
    /// Fixes: (1) the flat points were c + Q·y with y from GetMathNetRealVector(k, 5), which for k = 1 can repeat a value,
    /// giving coincident points and a zero blade; they are now affinely independent by construction. (2) The kind is
    /// checked before any kind-asserting call (Contains/Decode*), so a wrong construction is scored as a failure
    /// instead of terminating the process through Debug.Assert.
    /// </remarks>
    public void RunConstructionFromPointsBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var n = EuclideanDimensions;
                var euclidean = Space.EuclideanSpaceBase;
                var err = 0.0;

                // --- Rounds through k+1 points of a known k-sphere
                var kRound = RandomRoundGrade();
                var qRound = RandomOrthonormalBasis(kRound);
                var c = RandomPoint();
                var radius = Math.Sqrt(RandomSquaredRadius());

                var roundPoints = new Vector<double>[kRound + 1];
                for (var i = 0; i <= kRound; i++)
                {
                    // For k = 1 the only unit "directions" are ±1, so use both to keep the two points distinct.
                    var y = kRound == 1 ? Vector<double>.Build.Dense(1, i == 0 ? 1.0 : -1.0) : RandomUnitVector(kRound);
                    roundPoints[i] = c + radius * (qRound * y);
                }

                var opnsReal = Space.OpnsRealRound(euclidean, roundPoints);
                if (Space.GetBladeKind(opnsReal) != KindRound) return FailureScore;

                var opnsRealComponents = Space.DecodeOpnsBlade(opnsReal);
                err += RelativeError(opnsRealComponents.Center, c);
                err += ScalarError(opnsRealComponents.SquaredRadius, radius * radius);
                err += SubspaceError(opnsRealComponents.GetVGaAttitude(), qRound);
                foreach (var p in roundPoints)
                    err += Flag(Space.OpnsRoundContainsPoint(opnsReal, p));

                var opnsImaginary = Space.OpnsImaginaryRound(euclidean, roundPoints);
                if (Space.GetBladeKind(opnsImaginary) != KindRound) return FailureScore;

                var opnsImaginaryComponents = Space.DecodeOpnsBlade(opnsImaginary);
                err += RelativeError(opnsImaginaryComponents.Center, c);
                err += ScalarError(opnsImaginaryComponents.SquaredRadius, -radius * radius);

                var ipnsReal = Space.IpnsRealRound(euclidean, roundPoints);
                if (Space.GetBladeKind(ipnsReal) != KindRound) return FailureScore;

                var ipnsRealComponents = Space.DecodeIpnsBlade(ipnsReal);
                err += RelativeError(ipnsRealComponents.Center, c);
                err += ScalarError(ipnsRealComponents.SquaredRadius, radius * radius);
                err += SubspaceError(ipnsRealComponents.GetVGaAttitude(), qRound);
                foreach (var p in roundPoints)
                    err += Flag(Space.IpnsRoundContainsPoint(ipnsReal, p));

                var ipnsImaginary = Space.IpnsImaginaryRound(euclidean, roundPoints);
                if (Space.GetBladeKind(ipnsImaginary) != KindRound) return FailureScore;

                var ipnsImaginaryComponents = Space.DecodeIpnsBlade(ipnsImaginary);
                err += RelativeError(ipnsImaginaryComponents.Center, c);
                err += ScalarError(ipnsImaginaryComponents.SquaredRadius, -radius * radius);

                // --- Flats through k+1 affinely independent points of a known k-flat
                var kFlat = RandomFlatGrade();
                var qFlat = RandomOrthonormalBasis(kFlat);
                var flatPoint = RandomPoint();
                var foot = FootPoint(qFlat, flatPoint);
                var flatPoints = AffinelyIndependentPoints(flatPoint, qFlat);

                var opnsFlat = Space.OpnsFlat(euclidean, flatPoints);
                if (!Space.IsOpnsFlat(opnsFlat)) return FailureScore;

                var opnsFlatComponents = Space.DecodeOpnsBlade(opnsFlat);
                err += RelativeError(opnsFlatComponents.Center, foot);
                err += SubspaceError(opnsFlatComponents.GetVGaAttitude(), qFlat);
                foreach (var p in flatPoints)
                    err += Flag(Space.OpnsFlatContainsPoint(opnsFlat, p));

                var ipnsFlat = Space.IpnsFlat(euclidean, flatPoints);
                if (!Space.IsIpnsFlat(ipnsFlat)) return FailureScore;

                var ipnsFlatComponents = Space.DecodeIpnsBlade(ipnsFlat);
                err += RelativeError(ipnsFlatComponents.Center, foot);
                err += SubspaceError(ipnsFlatComponents.GetVGaAttitude(), qFlat);
                foreach (var p in flatPoints)
                    err += Flag(Space.IpnsFlatContainsPoint(ipnsFlat, p));

                // --- IpnsFlat(signedDistance, normal): {x : q₀·x = δ, qᵢ·x = 0 (i > 0)}
                var m = 1 + _random.Next(n - 1);
                var qNormal = RandomOrthonormalBasis(m);
                var delta = 6.0 * _random.NextDouble() - 3.0;
                var normal = euclidean.Subspace(qNormal, 1.0, assumeOrthonormal: true);

                var byDistanceBlade = Space.IpnsFlat(delta, normal);
                if (!Space.IsIpnsFlat(byDistanceBlade)) return FailureScore;

                var byDistance = Space.DecodeIpnsBlade(byDistanceBlade);
                err += RelativeError(byDistance.Center, delta * qNormal.Column(0));

                var attitude = byDistance.GetVGaAttitude();
                err += Flag(attitude.SubspaceDimensions == n - m);
                if (attitude.SubspaceDimensions > 0)
                    err += qNormal.TransposeThisAndMultiply(attitude.BasisMatrix).FrobeniusNorm();

                return err;
            }));
        }
        PrintResults("Construction from points (rounds, flats, IpnsFlat(δ, normal))", stats);
    }

    /// <summary>
    /// Containment predicates and point distances for OPNS/IPNS rounds, flats and tangents, against independently
    /// computed Euclidean distances. Points on the object must be contained; random points must not.
    /// </summary>
    public void RunContainmentAndDistanceBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var err = 0.0;
                var c = RandomPoint();
                var x = RandomPoint();

                // Rounds
                var kRound = RandomRoundGrade();
                var qRound = RandomOrthonormalBasis(kRound);
                var roundAttitude = Space.EuclideanSpaceBase.Subspace(qRound, 1.0, assumeOrthonormal: true);
                var radius = Math.Sqrt(RandomSquaredRadius());

                var opnsRound = Space.OpnsRound(c, roundAttitude, radius * radius);
                var ipnsRound = Space.IpnsRound(c, roundAttitude, radius * radius);
                var onRound = c + radius * (qRound * RandomUnitVector(kRound));
                var roundDistance = DistanceToRound(qRound, c, radius, x);

                err += Flag(Space.OpnsRoundContainsPoint(opnsRound, onRound)) + Flag(!Space.OpnsRoundContainsPoint(opnsRound, x));
                err += Flag(Space.IpnsRoundContainsPoint(ipnsRound, onRound)) + Flag(!Space.IpnsRoundContainsPoint(ipnsRound, x));
                err += ScalarError(Space.OpnsRoundDistanceToPoint(opnsRound, x), roundDistance);
                err += ScalarError(Space.IpnsRoundDistanceToPoint(ipnsRound, x), roundDistance);
                err += Space.OpnsRoundDistanceToPoint(opnsRound, onRound) + Space.IpnsRoundDistanceToPoint(ipnsRound, onRound);

                // Flats
                var kFlat = RandomFlatGrade();
                var qFlat = RandomOrthonormalBasis(kFlat);
                var flatAttitude = Space.EuclideanSpaceBase.Subspace(qFlat, 1.0, assumeOrthonormal: true);

                var opnsFlat = Space.OpnsFlat(c, flatAttitude);
                var ipnsFlat = Space.IpnsFlat(c, flatAttitude);
                var onFlat = c + qFlat * _random.GetMathNetRealVector(kFlat, 5.0);
                var offset = x - c;
                var flatDistance = (offset - ProjectOnto(qFlat, offset)).L2Norm();

                err += Flag(Space.OpnsFlatContainsPoint(opnsFlat, onFlat)) + Flag(!Space.OpnsFlatContainsPoint(opnsFlat, x));
                err += Flag(Space.IpnsFlatContainsPoint(ipnsFlat, onFlat)) + Flag(!Space.IpnsFlatContainsPoint(ipnsFlat, x));
                err += ScalarError(Space.OpnsFlatDistanceToPoint(opnsFlat, x), flatDistance);
                err += ScalarError(Space.IpnsFlatDistanceToPoint(ipnsFlat, x), flatDistance);

                // Tangents
                var tangentAttitude = RandomAttitude(RandomRoundGrade());
                var tangentDistance = (x - c).L2Norm();
                err += ScalarError(Space.OpnsTangentDistanceToPoint(Space.OpnsTangent(c, tangentAttitude), x), tangentDistance);
                err += ScalarError(Space.IpnsTangentDistanceToPoint(Space.IpnsTangent(c, tangentAttitude), x), tangentDistance);

                return err;
            }));
        }
        PrintResults("Containment and point distances (rounds, flats, tangents)", stats);
    }

    /// <summary>
    /// Rigid-motion covariance: for M = ScaledRigidBodyMotion(1, t, plane, δ, θ), Decode(M(X)) equals the moved
    /// components (moved center or foot point, same radius, rotated attitude with the same orientation and weight),
    /// for OPNS and IPNS directions, flats, tangents and rounds.
    /// </summary>
    public void RunRigidMotionCovarianceBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var translation = RandomVector(2.0);
                var radians = _random.NextDouble() * Math.PI;
                var pivotDistance = 2.0 * _random.NextDouble() - 1.0;
                var (a, b) = RandomOrthonormalPair();
                var plane = Space.EuclideanSpaceBase.Subspace(Matrix<double>.Build.DenseOfColumnVectors(a, b));

                var motion = Space.ScaledRigidBodyMotion(1.0, translation, plane, pivotDistance, LinFloat64PolarAngle.FromRadians(radians));

                var u = plane.BasisVector(0);
                var v = plane.BasisVector(1);
                var signedAngle = Math.Sign(plane.Weight) * radians;
                var pivot = pivotDistance * u;
                Vector<double> Move(Vector<double> p) => pivot + RotateInPlane(p - pivot, u, v, signedAngle) + translation;

                var c = RandomPoint();
                var rSq = RandomSquaredRadius();
                var flatAttitude = RandomAttitude(RandomFlatGrade());
                var roundAttitude = RandomAttitude(RandomRoundGrade());

                var movedFlatAttitude = RotateAttitude(flatAttitude, u, v, signedAngle);
                var movedRoundAttitude = RotateAttitude(roundAttitude, u, v, signedAngle);
                var movedCenter = Move(c);
                var movedFoot = movedCenter - movedFlatAttitude.ProjectVector(movedCenter);

                var err = 0.0;

                err += ComponentsError(Space.DecodeOpnsBlade(motion.MapSubspace(Space.OpnsDirection(flatAttitude))), KindDirection, movedFlatAttitude, null, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(motion.MapSubspace(Space.IpnsDirection(flatAttitude))), KindDirection, movedFlatAttitude, null, 0.0);
                err += ComponentsError(Space.DecodeOpnsBlade(motion.MapSubspace(Space.OpnsFlat(c, flatAttitude))), KindFlat, movedFlatAttitude, movedFoot, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(motion.MapSubspace(Space.IpnsFlat(c, flatAttitude))), KindFlat, movedFlatAttitude, movedFoot, 0.0);
                err += ComponentsError(Space.DecodeOpnsBlade(motion.MapSubspace(Space.OpnsTangent(c, roundAttitude))), KindTangent, movedRoundAttitude, movedCenter, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(motion.MapSubspace(Space.IpnsTangent(c, roundAttitude))), KindTangent, movedRoundAttitude, movedCenter, 0.0);
                err += ComponentsError(Space.DecodeOpnsBlade(motion.MapSubspace(Space.OpnsRound(c, roundAttitude, rSq))), KindRound, movedRoundAttitude, movedCenter, rSq);
                err += ComponentsError(Space.DecodeIpnsBlade(motion.MapSubspace(Space.IpnsRound(c, roundAttitude, rSq))), KindRound, movedRoundAttitude, movedCenter, rSq);

                return err;
            }));
        }
        PrintResults("Rigid-motion covariance (Decode(M X) = M(Decode X), oriented)", stats);
    }

    /// <summary>
    /// Similitude covariance: for x ↦ s·R(x) + t, rounds map to rounds with center s·R(c) + t, squared radius s²ρ²
    /// and carrier R(E); flats keep their kind with the moved foot point. The attitude weight is not checked, because
    /// the dilation reflections rescale homogeneous weights.
    /// </summary>
    public void RunSimilitudeCovarianceBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var scale = _random.NextDouble() * 2.0 + 0.5;
                var translation = RandomVector(2.0);
                var radians = _random.NextDouble() * Math.PI;
                var (a, b) = RandomOrthonormalPair();
                var plane = Space.EuclideanSpaceBase.Subspace(Matrix<double>.Build.DenseOfColumnVectors(a, b));

                var map = Space.ScaledRigidBodyMotion(scale, translation, plane, 0.0, LinFloat64PolarAngle.FromRadians(radians));

                var u = plane.BasisVector(0);
                var v = plane.BasisVector(1);
                var signedAngle = Math.Sign(plane.Weight) * radians;
                Vector<double> Move(Vector<double> p) => scale * RotateInPlane(p, u, v, signedAngle) + translation;

                var c = RandomPoint();
                var rSq = RandomSquaredRadius();
                var kRound = RandomRoundGrade();
                var kFlat = RandomFlatGrade();
                var qRound = RandomOrthonormalBasis(kRound);
                var qFlat = RandomOrthonormalBasis(kFlat);
                var roundAttitude = Space.EuclideanSpaceBase.Subspace(qRound, 1.0, assumeOrthonormal: true);
                var flatAttitude = Space.EuclideanSpaceBase.Subspace(qFlat, 1.0, assumeOrthonormal: true);

                var movedRoundBasis = RotateAttitude(roundAttitude, u, v, signedAngle).BasisMatrix;
                var movedFlatBasis = RotateAttitude(flatAttitude, u, v, signedAngle).BasisMatrix;
                var movedCenter = Move(c);
                var movedFoot = FootPoint(movedFlatBasis, movedCenter);

                var err = 0.0;

                foreach (var components in new[]
                         {
                             Space.DecodeOpnsBlade(map.MapSubspace(Space.OpnsRound(c, roundAttitude, rSq))),
                             Space.DecodeIpnsBlade(map.MapSubspace(Space.IpnsRound(c, roundAttitude, rSq)))
                         })
                {
                    err += Flag(components.Kind == KindRound);
                    err += RelativeError(components.Center, movedCenter);
                    err += ScalarError(components.SquaredRadius, scale * scale * rSq);
                    err += SubspaceError(components.GetVGaAttitude(), movedRoundBasis);
                }

                foreach (var components in new[]
                         {
                             Space.DecodeOpnsBlade(map.MapSubspace(Space.OpnsFlat(c, flatAttitude))),
                             Space.DecodeIpnsBlade(map.MapSubspace(Space.IpnsFlat(c, flatAttitude)))
                         })
                {
                    err += Flag(components.Kind == KindFlat);
                    err += RelativeError(components.Center, movedFoot);
                    err += SubspaceError(components.GetVGaAttitude(), movedFlatBasis);
                }

                foreach (var components in new[]
                         {
                             Space.DecodeOpnsBlade(map.MapSubspace(Space.OpnsTangent(c, roundAttitude))),
                             Space.DecodeIpnsBlade(map.MapSubspace(Space.IpnsTangent(c, roundAttitude)))
                         })
                {
                    err += Flag(components.Kind == KindTangent);
                    err += RelativeError(components.Center, movedCenter);
                    err += SubspaceError(components.GetVGaAttitude(), movedRoundBasis);
                }

                return err;
            }));
        }
        PrintResults("Similitude covariance (center sR(c)+t, radius² s²ρ², carrier R(E))", stats);
    }

    /// <summary>
    /// WittCGaBladeComponents: Get{Opns|Ipns}{Direction|Flat|Tangent|Round}Blade re-encode to blades that decode to the same
    /// components; GetVGaNormal and GetVGaAttitude are dual to each other; Normalize gives weight 1 and keeps the
    /// geometry; IsSameAs and IsAttitudeSameAs accept the re-decoded components.
    /// </summary>
    public void RunBladeComponentsReencodeBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var c = RandomPoint();
                var rSq = RandomSquaredRadius();
                var flatAttitude = RandomAttitude(RandomFlatGrade());
                var roundAttitude = RandomAttitude(RandomRoundGrade());

                var direction = Space.DecodeOpnsBlade(Space.OpnsDirection(flatAttitude));
                var flat = Space.DecodeOpnsBlade(Space.OpnsFlat(c, flatAttitude));
                var tangent = Space.DecodeOpnsBlade(Space.OpnsTangent(c, roundAttitude));
                var round = Space.DecodeOpnsBlade(Space.OpnsRound(c, roundAttitude, rSq));

                var err = 0.0;

                // Re-encoding, OPNS and IPNS
                err += ComponentsError(Space.DecodeOpnsBlade(direction.GetOpnsDirectionBlade()), KindDirection, flatAttitude, null, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(direction.GetIpnsDirectionBlade()), KindDirection, flatAttitude, null, 0.0);
                err += ComponentsError(Space.DecodeOpnsBlade(flat.GetOpnsFlatBlade()), KindFlat, flatAttitude, flat.Center, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(flat.GetIpnsFlatBlade()), KindFlat, flatAttitude, flat.Center, 0.0);
                err += ComponentsError(Space.DecodeOpnsBlade(tangent.GetOpnsTangentBlade()), KindTangent, roundAttitude, c, 0.0);
                err += ComponentsError(Space.DecodeIpnsBlade(tangent.GetIpnsTangentBlade()), KindTangent, roundAttitude, c, 0.0);
                err += ComponentsError(Space.DecodeOpnsBlade(round.GetOpnsRoundBlade()), KindRound, roundAttitude, c, rSq);
                err += ComponentsError(Space.DecodeIpnsBlade(round.GetIpnsRoundBlade()), KindRound, roundAttitude, c, rSq);
                err += ComponentsError(Space.DecodeOpnsBlade(round.GetOpnsRoundBlade(-rSq)), KindRound, roundAttitude, c, -rSq);
                err += ComponentsError(Space.DecodeIpnsBlade(round.GetIpnsRoundBlade(-rSq)), KindRound, roundAttitude, c, -rSq);

                foreach (var components in new[] { direction, flat, tangent, round })
                {
                    // Attitude / normal duality
                    err += AttitudeError(components.GetVGaNormal().GaUndual(), components.GetVGaAttitude());
                    err += AttitudeError(components.GetVGaAttitude().GaDual(), components.GetVGaNormal());

                    // Normalize
                    var normalized = components.Normalize();
                    err += ScalarError(normalized.GetWeight(), 1.0);
                    err += ScalarError(normalized.SquaredRadius, components.SquaredRadius);
                    err += RelativeError(normalized.Center, components.Center);
                    err += AttitudeError(normalized.GetVGaAttitude(), components.GetVGaAttitude(normalize: true));

                    // Comparison helpers
                    err += Flag(components.IsAttitudeSameAs(components.GetVGaAttitude()));
                }

                var roundAgain = Space.DecodeIpnsBlade(round.GetIpnsRoundBlade());
                err += Flag(round.IsSameAs(roundAgain, 1e-8));
                err += Flag(!round.IsSameAs(Space.DecodeOpnsBlade(Space.OpnsRound(c + RandomUnitVector(), roundAttitude, rSq)), 1e-8));

                return err;
            }));
        }
        PrintResults("WittCGaBladeComponents (re-encode, normal/attitude duality, Normalize, IsSameAs)", stats);
    }

    /// <summary>
    /// GetPointPairEndpoints (order c ± ρ·d̂, OPNS and IPNS; imaginary pairs throw), GetSupportingSimplexPoints (regular
    /// simplex on the round / flat, centroid at the center), and GetSupportingPoints (all points on the round).
    /// </summary>
    public void RunPointPairAndSupportingPointsBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var err = 0.0;
                var c = RandomPoint();
                var rSq = RandomSquaredRadius();
                var radius = Math.Sqrt(rSq);

                // Point pairs
                var d = RandomUnitVector();
                var pairAttitude = Space.EuclideanSpaceBase.Vector(d);

                foreach (var pair in new[]
                         {
                             Space.DecodeOpnsBlade(Space.OpnsRound(c, pairAttitude, rSq)),
                             Space.DecodeIpnsBlade(Space.IpnsRound(c, pairAttitude, rSq))
                         })
                {
                    var endpoints = pair.GetPointPairEndpoints();
                    err += RelativeError(endpoints.Item1, c + radius * d);
                    err += RelativeError(endpoints.Item2, c - radius * d);
                }

                var imaginaryPair = Space.DecodeOpnsBlade(Space.OpnsRound(c, pairAttitude, -rSq));
                var threw = false;
                try { imaginaryPair.GetPointPairEndpoints(); }
                catch (InvalidOperationException) { threw = true; }
                err += Flag(threw);

                // Supporting points of a round
                var k = RandomRoundGrade();
                var opnsRound = Space.OpnsRound(c, RandomAttitude(k), rSq);
                var round = Space.DecodeOpnsBlade(opnsRound);

                var simplex = round.GetSupportingSimplexPoints();
                err += Flag(simplex.Length == k + 1);

                var expectedEdge = radius * Math.Sqrt(2.0 * (k + 1) / k);
                var centroid = Vector<double>.Build.Dense(EuclideanDimensions);
                for (var i = 0; i < simplex.Length; i++)
                {
                    centroid += simplex[i] / simplex.Length;
                    err += Space.OpnsRoundDistanceToPoint(opnsRound, simplex[i]) / radius;

                    for (var j = i + 1; j < simplex.Length; j++)
                        err += ScalarError((simplex[i] - simplex[j]).L2Norm(), expectedEdge);
                }
                err += RelativeError(centroid, c);

                var points = round.GetSupportingPoints(k + 5);
                err += Flag(points.Length == k + 5);
                foreach (var p in points)
                    err += Space.OpnsRoundDistanceToPoint(opnsRound, p) / radius;

                // Supporting simplex of a flat: points on the flat, unit circumradius around the foot point
                var opnsFlat = Space.OpnsFlat(c, RandomAttitude(RandomFlatGrade()));
                var flat = Space.DecodeOpnsBlade(opnsFlat);
                foreach (var p in flat.GetSupportingSimplexPoints())
                {
                    err += Space.OpnsFlatDistanceToPoint(opnsFlat, p);
                    err += ScalarError((p - flat.Center).L2Norm(), 1.0);
                }

                return err;
            }));
        }
        PrintResults("Point-pair endpoints and supporting points", stats);
    }

    /// <summary>
    /// Every versor constructor yields a metric similitude: ⟨V a, V b⟩ = s²⟨a, b⟩ for random conformal vectors (relative
    /// to ‖Va‖‖Vb‖), and V⁻¹(V a) = a. Covers all constructors available in the current dimension.
    /// </summary>
    public void RunVersorMetricConsistencyBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var n = EuclideanDimensions;
                var angle = LinFloat64PolarAngle.FromRadians(_random.NextDouble() * Math.PI * 2);
                var (u, v) = RandomOrthonormalPair();
                var plane = Space.EuclideanSpaceBase.Subspace(Matrix<double>.Build.DenseOfColumnVectors(u, v));
                var normal = RandomUnitVector();
                var center = RandomPoint();
                var source = RandomPoint();
                var sink = source + RandomUnitVector() * (1.0 + _random.NextDouble());

                var versors = new List<WittSimilitude>
                {
                    Space.Translation(RandomVector(2.0)),
                    Space.Transversion(RandomVector(0.2)),
                    Space.Scaling(_random.NextDouble() * 2.0 + 0.5),
                    Space.Scaling(center, _random.NextDouble() * 2.0 + 0.5),
                    Space.Dilation(_random.NextDouble() * 2.0 + 0.5, center),
                    Space.EuclideanRotationFromPlaneAngle(u, v, angle),
                    Space.EuclideanRotationFromPlaneAngle(plane, angle),
                    Space.EuclideanRotation(Space.EuclideanSpaceBase.RandomOrthonormalMatrix(_random)),
                    Space.HyperPlaneReflection(normal, _random.NextDouble() * 3.0),
                    Space.OriginHyperPlaneReflection(normal),
                    Space.PointReflection(center),
                    Space.OriginReflection(),
                    Space.SphericalInversion(center, RandomSquaredRadius()),
                    Space.LoxodromicTransformation(source, sink, 2.0 * _random.NextDouble() - 1.0),
                    Space.LoxodromicTransformation(normal, 2.0 * _random.NextDouble() - 1.0, _random.NextDouble() * 2.0 + 0.5),
                    Space.ScaledRigidBodyMotion(_random.NextDouble() * 2.0 + 0.5, RandomVector(2.0), plane, 0.5, angle),
                    Space.MusicalIsomorphism(),
                    Space.PGaGlideReflection(normal, 1.0, 2.0 * RandomUnitOrthogonalTo(normal)),
                    Space.PGaMotorToAlignPlanes(normal, 1.0, RandomUnitVector(), 2.0),
                    Space.TranslationFromPoints(source, sink)
                };

                if (n >= 3)
                {
                    versors.Add(Space.CircularRotation(center, Math.Sqrt(RandomSquaredRadius()), normal, angle));
                    versors.Add(Space.CircleReflection(
                        center, RandomSquaredRadius(),
                        Space.EuclideanSpaceBase.Vector(normal).GaUndual(), normal.DotProduct(center)));
                }

                if (n == 2)
                {
                    versors.Add(Space.EuclideanRotation2D(angle));
                    versors.Add(Space.EuclideanRotationAroundPoint2D(LinFloat64Vector2D.Create(center[0], center[1]), angle));
                }

                if (n == 3)
                {
                    var axisPoint = LinFloat64Vector3D.Create(center[0], center[1], center[2]);
                    var axis = LinFloat64Vector3D.Create(normal[0], normal[1], normal[2]);
                    versors.Add(Space.EuclideanRotation3D(axis, angle));
                    versors.Add(Space.EuclideanRotationAroundAxis3D(axisPoint, axis, angle));
                    versors.Add(Space.ScrewMotion3D(axisPoint, axis, angle, 1.5));
                    versors.Add(Space.PGaLineReflection3D(axisPoint, axis));
                }

                var metric = Space.MinkowskiSpaceBase;
                var err = 0.0;

                foreach (var versor in versors)
                {
                    var p = _random.GetMathNetRealVector(metric.Dimensions, 1.0);
                    var q = _random.GetMathNetRealVector(metric.Dimensions, 1.0);

                    var vp = versor.MapVector(p);
                    var vq = versor.MapVector(q);
                    var s2 = versor.ScalingFactor * versor.ScalingFactor;

                    // Errors are relative to ‖V‖²: a Minkowski isometry with large entries (e.g. a near-half-turn about a
                    // distant axis) amplifies rounding by ‖V‖·‖V⁻¹‖ = ‖V‖², which is conditioning, not inaccuracy.
                    var vNormSq = Math.Max(1.0, Math.Pow(versor.GetSimilarityMatrix().FrobeniusNorm(), 2));

                    err += Math.Abs(metric.InnerProduct(vp, vq) - s2 * metric.InnerProduct(p, q))
                           / (vNormSq * Math.Max(1.0, p.L2Norm() * q.L2Norm()));

                    err += (versor.GetInverse().MapVector(vp) - p).L2Norm()
                           / (vNormSq * Math.Max(1.0, p.L2Norm()));
                }

                return err;
            }));
        }
        PrintResults("Versor metric consistency (⟨Va,Vb⟩ = s²⟨a,b⟩, V⁻¹V = 1) for all constructors", stats);
    }

    /// <summary>
    /// Point maps of the versors not covered elsewhere: OriginHyperPlaneReflection, EuclideanRotation(matrix),
    /// Scaling(center, s), LoxodromicTransformation(direction, distance, s), EuclideanRotationFromPlaneAngle(bivector),
    /// PGaTranslationFromPoints, PGaRigidBodyMotion, and agreement of the two CircularRotation overloads.
    /// </summary>
    public void RunAdditionalVersorMapsBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var x = RandomPoint();
                var err = 0.0;

                // Reflection in a hyperplane through the origin (normal not unit)
                var normal = RandomNonZeroVector(2.0);
                err += RelativeError(
                    MapPoint(Space.OriginHyperPlaneReflection(normal), x),
                    x - 2.0 * normal.DotProduct(x) / normal.DotProduct(normal) * normal);

                // Isometry matrix about the origin
                var rotation = Space.EuclideanSpaceBase.RandomOrthonormalMatrix(_random);
                err += RelativeError(MapPoint(Space.EuclideanRotation(rotation), x), rotation * x);

                // Dilation about a center
                var center = RandomPoint();
                var scale = _random.NextDouble() * 2.0 + 0.5;
                err += RelativeError(MapPoint(Space.Scaling(center, scale), x), center + scale * (x - center));

                // x ↦ s·x + d·ŵ
                var direction = RandomNonZeroVector();
                var distance = 4.0 * _random.NextDouble() - 2.0;
                err += RelativeError(
                    MapPoint(Space.LoxodromicTransformation(direction, distance, scale), x),
                    scale * x + distance / direction.L2Norm() * direction);

                // Rotation in an oriented plane blade (basis and orientation read from the stored blade)
                var radians = _random.NextDouble() * Math.PI * 2;
                var angle = LinFloat64PolarAngle.FromRadians(radians);
                var (a, b) = RandomOrthonormalPair();
                var plane = Space.EuclideanSpaceBase.Subspace(Matrix<double>.Build.DenseOfColumnVectors(a, b));
                var signedAngle = Math.Sign(plane.Weight) * radians;
                err += RelativeError(
                    MapPoint(Space.EuclideanRotationFromPlaneAngle(plane, angle), x),
                    RotateInPlane(x, plane.BasisVector(0), plane.BasisVector(1), signedAngle));

                // PGA aliases
                var from = RandomPoint();
                var to = RandomPoint();
                err += RelativeError(MapPoint(Space.PGaTranslationFromPoints(from, to), from), to);

                var translation = RandomVector(2.0);
                var rigid = Space.PGaRigidBodyMotion(translation, plane, 0.0, angle);
                err += RelativeError(
                    MapPoint(rigid, x),
                    RotateInPlane(x, plane.BasisVector(0), plane.BasisVector(1), signedAngle) + translation);

                // The two CircularRotation overloads describe the same circle and sense
                if (EuclideanDimensions >= 3)
                {
                    var unitNormal = RandomUnitVector();
                    var r = Math.Sqrt(RandomSquaredRadius());
                    var byNormal = Space.CircularRotation(center, r, unitNormal, angle);
                    var byPlane = Space.CircularRotation(
                        center, r * r,
                        Space.EuclideanSpaceBase.Vector(unitNormal).GaUndual(), unitNormal.DotProduct(center),
                        angle);

                    err += RelativeError(MapPoint(byPlane, x), MapPoint(byNormal, x));
                }

                return err;
            }));
        }
        PrintResults("Additional versor maps (origin plane, matrix, centred scaling, loxodromic, PGA aliases)", stats);
    }

    /// <summary>
    /// Oriented, weighted error between two Euclidean blades, linear in the perturbation (no √ε floor):
    /// ‖Q_e − Q_a(Q_aᵀQ_e)‖_F (sines of the principal angles) plus the relative error of the weight, after
    /// aligning orientation with sign det(Q_aᵀQ_e).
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

        // k×k cross matrix; orthogonal (det ±1) when the two subspaces coincide.
        var cross = qa.TransposeThisAndMultiply(qe);
        var subspaceError = (qe - qa * cross).FrobeniusNorm();

        var orientedWeight = actual.Weight * Math.Sign(cross.Determinant());
        return subspaceError + Math.Abs(orientedWeight - expected.Weight) / scale;
    }

    // =================================================================================================
    //  Witt layout helpers and the canonical-layout reference
    // =================================================================================================

    /// <summary>Index of e₀ = e_o in the Witt layout (the e_o coefficient of a vector).</summary>
    private const int EoIndex = 0;

    /// <summary>Index of the first Euclidean coordinate in the Witt layout.</summary>
    private const int EuclideanOffset = 2;

    /// <summary>The same geometry on the canonical (diagonal e₊, e₋) layout, used as an independent reference.</summary>
    public CanonicalCGaGeometricSpace CanonicalSpace { get; } = CanonicalCGaGeometricSpace.Create(euclideanDimensions);

    /// <summary>Basis labels for the Witt layout: o, ē∞ (= −∞), then 1 … n.</summary>
    private string[] WittBasisSubscripts(bool latex)
    {
        var labels = new string[EuclideanDimensions + 2];
        labels[0] = "o";
        labels[1] = latex ? @"\bar{\infty}" : "-∞";

        for (var i = 0; i < EuclideanDimensions; i++)
            labels[EuclideanOffset + i] = (i + 1).ToString();

        return labels;
    }

    /// <summary>
    /// Witt coordinates (a, b, x) = a·e_o − b·e_∞ + x → canonical coordinates (x, e₊, e₋), using e_o = (−½, ½) and
    /// e_∞ = (1, 1) in (e₊, e₋).
    /// </summary>
    private Vector<double> WittToCanonicalVector(Vector<double> v)
    {
        var n = EuclideanDimensions;
        var result = Vector<double>.Build.Dense(n + 2);

        for (var i = 0; i < n; i++)
            result[i] = v[EuclideanOffset + i];

        var a = v[0];
        var b = v[1];
        result[n] = -0.5 * a - b;
        result[n + 1] = 0.5 * a - b;

        return result;
    }

    /// <summary>Applies <see cref="WittToCanonicalVector"/> to every column.</summary>
    private Matrix<double> WittToCanonicalColumns(Matrix<double> columns)
    {
        var result = Matrix<double>.Build.Dense(EuclideanDimensions + 2, columns.ColumnCount);
        for (var j = 0; j < columns.ColumnCount; j++)
            result.SetColumn(j, WittToCanonicalVector(columns.Column(j)));

        return result;
    }

    /// <summary>
    /// Oriented, weighted error between two blades of the same space (both stored with Euclidean-orthonormal bases), linear
    /// in the perturbation: ‖Q_e − Q_a(Q_aᵀQ_e)‖_F plus the relative weight error after aligning orientation.
    /// </summary>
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

    /// <summary>
    /// Witt ↔ canonical agreement. For every blade family (OPNS and IPNS directions, flats, tangents, rounds, plus
    /// IpnsHyperSphere, IpnsHyperPlane and Point): the Witt blade, mapped to canonical coordinates, is the same oriented
    /// weighted multivector as the canonical blade, both are classified alike, and both decode to the same components.
    /// For every versor constructor: the Witt and canonical maps agree on random vectors (errors relative to ‖V‖²).
    /// </summary>
    public void RunWittCanonicalAgreementBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(Guard(() =>
            {
                var w = Space;
                var c = CanonicalSpace;

                var center = RandomPoint();
                var rSq = RandomSquaredRadius();
                var flatAttitude = RandomAttitude(RandomFlatGrade());
                var roundAttitude = RandomAttitude(RandomRoundGrade());
                var normal = RandomNonZeroVector(2.0);
                var distance = 6.0 * _random.NextDouble() - 3.0;

                var blades = new (WittSubspace Witt, CanonicalSubspace Canonical, bool IsIpns)[]
                {
                    (w.OpnsDirection(flatAttitude), c.OpnsDirection(flatAttitude), false),
                    (w.IpnsDirection(flatAttitude), c.IpnsDirection(flatAttitude), true),
                    (w.OpnsFlat(center, flatAttitude), c.OpnsFlat(center, flatAttitude), false),
                    (w.IpnsFlat(center, flatAttitude), c.IpnsFlat(center, flatAttitude), true),
                    (w.OpnsTangent(center, roundAttitude), c.OpnsTangent(center, roundAttitude), false),
                    (w.IpnsTangent(center, roundAttitude), c.IpnsTangent(center, roundAttitude), true),
                    (w.OpnsRound(center, roundAttitude, rSq), c.OpnsRound(center, roundAttitude, rSq), false),
                    (w.IpnsRound(center, roundAttitude, -rSq), c.IpnsRound(center, roundAttitude, -rSq), true),
                    (w.IpnsHyperSphere(center, rSq), c.IpnsHyperSphere(center, rSq), true),
                    (w.IpnsHyperPlane(normal, distance), c.IpnsHyperPlane(normal, distance), true),
                    (w.Point(center), c.Point(center), true)
                };

                var err = 0.0;

                foreach (var (wittBlade, canonicalBlade, isIpns) in blades)
                {
                    // Same multivector
                    var mapped = c.MinkowskiSpaceBase.Subspace(
                        WittToCanonicalColumns(wittBlade.BasisMatrix), wittBlade.Weight, assumeOrthonormal: false);
                    err += BladeError(mapped, canonicalBlade);

                    // Same classification; decoding is skipped on a mismatch so that no kind-asserting call runs.
                    var kind = w.GetBladeKind(wittBlade);
                    if (kind != c.GetBladeKind(canonicalBlade))
                    {
                        err += 1.0;
                        continue;
                    }

                    var wittComponents = isIpns ? w.DecodeIpnsBlade(wittBlade) : w.DecodeOpnsBlade(wittBlade);
                    var canonicalComponents = isIpns ? c.DecodeIpnsBlade(canonicalBlade) : c.DecodeOpnsBlade(canonicalBlade);

                    err += Flag(wittComponents.Kind == canonicalComponents.Kind);
                    err += AttitudeError(wittComponents.GetVGaAttitude(), canonicalComponents.GetVGaAttitude());
                    err += ScalarError(wittComponents.SquaredRadius, canonicalComponents.SquaredRadius);

                    if (canonicalComponents.Kind != CGaBladeKind.Direction)
                        err += RelativeError(wittComponents.Center, canonicalComponents.Center);
                }

                // Versors
                var angle = LinFloat64PolarAngle.FromRadians(_random.NextDouble() * Math.PI * 2);
                var (u, v) = RandomOrthonormalPair();
                var plane = w.EuclideanSpaceBase.Subspace(Matrix<double>.Build.DenseOfColumnVectors(u, v));
                var unitNormal = RandomUnitVector();
                var translation = RandomVector(2.0);
                var transversion = RandomVector(0.2);
                var scale = _random.NextDouble() * 2.0 + 0.5;
                var sink = center + RandomUnitVector() * (1.0 + _random.NextDouble());
                var factor = 2.0 * _random.NextDouble() - 1.0;
                var glide = 2.0 * RandomUnitOrthogonalTo(unitNormal);

                var versors = new List<(WittSimilitude Witt, CanonicalSimilitude Canonical)>
                {
                    (w.Translation(translation), c.Translation(translation)),
                    (w.Transversion(transversion), c.Transversion(transversion)),
                    (w.Scaling(scale), c.Scaling(scale)),
                    (w.Scaling(center, scale), c.Scaling(center, scale)),
                    (w.Dilation(scale, center), c.Dilation(scale, center)),
                    (w.EuclideanRotationFromPlaneAngle(u, v, angle), c.EuclideanRotationFromPlaneAngle(u, v, angle)),
                    (w.EuclideanRotationFromPlaneAngle(plane, angle), c.EuclideanRotationFromPlaneAngle(plane, angle)),
                    (w.HyperPlaneReflection(normal, distance), c.HyperPlaneReflection(normal, distance)),
                    (w.OriginHyperPlaneReflection(normal), c.OriginHyperPlaneReflection(normal)),
                    (w.PointReflection(center), c.PointReflection(center)),
                    (w.OriginReflection(), c.OriginReflection()),
                    (w.SphericalInversion(center, rSq), c.SphericalInversion(center, rSq)),
                    (w.LoxodromicTransformation(center, sink, factor), c.LoxodromicTransformation(center, sink, factor)),
                    (w.LoxodromicTransformation(unitNormal, distance, scale), c.LoxodromicTransformation(unitNormal, distance, scale)),
                    (w.ScaledRigidBodyMotion(scale, translation, plane, 0.5, angle), c.ScaledRigidBodyMotion(scale, translation, plane, 0.5, angle)),
                    (w.MusicalIsomorphism(), c.MusicalIsomorphism()),
                    (w.PGaGlideReflection(unitNormal, distance, glide), c.PGaGlideReflection(unitNormal, distance, glide)),
                    (w.PGaMotorToAlignPlanes(unitNormal, 1.0, normal, distance), c.PGaMotorToAlignPlanes(unitNormal, 1.0, normal, distance))
                };

                if (EuclideanDimensions >= 3)
                {
                    var radius = Math.Sqrt(rSq);
                    versors.Add((w.CircularRotation(center, radius, unitNormal, angle), c.CircularRotation(center, radius, unitNormal, angle)));
                    versors.Add((w.CircleReflection(center, rSq, w.EuclideanSpaceBase.Vector(unitNormal).GaUndual(), unitNormal.DotProduct(center)),
                                 c.CircleReflection(center, rSq, c.EuclideanSpaceBase.Vector(unitNormal).GaUndual(), unitNormal.DotProduct(center))));
                }

                foreach (var (wittVersor, canonicalVersor) in versors)
                {
                    var p = _random.GetMathNetRealVector(EuclideanDimensions + 2, 1.0);

                    var wittImage = WittToCanonicalVector(wittVersor.MapVector(p));
                    var canonicalImage = canonicalVersor.MapVector(WittToCanonicalVector(p));

                    // The two maps are the same linear map up to an overall sign of the versor, which acts on vectors
                    // identically; the error is measured relative to ‖V‖² as in RunVersorMetricConsistencyBenchmark.
                    var vNormSq = Math.Max(1.0, Math.Pow(canonicalVersor.GetSimilarityMatrix().FrobeniusNorm(), 2));
                    err += (wittImage - canonicalImage).L2Norm() / (vNormSq * Math.Max(1.0, p.L2Norm()));
                }

                return err;
            }));
        }
        PrintResults("Witt ↔ canonical agreement (blades, decoded components, versor maps)", stats);
    }
}
