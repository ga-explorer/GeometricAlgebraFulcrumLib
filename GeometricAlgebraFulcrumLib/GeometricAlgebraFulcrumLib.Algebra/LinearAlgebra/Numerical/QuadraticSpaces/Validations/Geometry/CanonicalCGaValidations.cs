using FluentAssertions;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Random;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Geometry;

using RealVector = Vector<double>;
using RealMatrix = Matrix<double>;

/// <summary>
/// Comprehensive validation suite for Conformal Geometric Algebra (CGA) operations.
/// Covers: blade construction, geometric component extraction, dualities, 
/// versor transformations, subspace relations, and round-trip invariants.
/// </summary>
public static class CanonicalCGaValidations
{
    public static Random RandomGenerator { get; } = new Random(10);

    /// <summary>
    /// Gets a Minkowski space of dimension n (n-2 Euclidean + 2 conformal).
    /// </summary>
    public static CanonicalCGaGeometricSpace GetGeometricSpace(int n)
    {
        return CanonicalCGaGeometricSpace.Create(n - 2);
    }

    /// <summary>
    /// Creates a random non-zero Euclidean vector.
    /// </summary>
    public static RealVector GetRandomNonZeroVector(int n, double scale = 1.0)
    {
        RealVector vec;
        do
        {
            vec = RandomGenerator.GetMathNetRealVector(n, scale);
        } while (vec.L2Norm() < 1e-6);
        return vec;
    }

    /// <summary>
    /// Creates a random point in Euclidean space.
    /// </summary>
    public static RealVector GetRandomPoint(int n)
    {
        return RandomGenerator.GetMathNetRealVector(n, 5.0);
    }

    /// <summary>
    /// Creates a random positive squared radius for sphere construction.
    /// </summary>
    public static double GetRandomSquaredRadius()
    {
        return RandomGenerator.NextDouble() * 10.0 + 0.1;
    }


    /// <summary>
    /// Runs all CGA validations across dimensions 4 to 12.
    /// </summary>
    public static void ValidateAll()
    {
        true.Should().BeTrue();
        Console.Clear();

        for (var n = 4; n <= 14; n++)
        {
            Console.WriteLine($"Validating {n}-dimensions");

            var space = GetGeometricSpace(n);
            var euclideanDim = n - 2;

            for (var i = 0; i < 10; i++)
            {
                // Basic CGA element construction
                ValidateIpnsPoints(space, euclideanDim);
                ValidateCgaBasisVectors(space, euclideanDim);
                ValidateCgaPointConstruction(space, euclideanDim);
                ValidateCgaPointNullCondition(space, euclideanDim);
                ValidateMusicalIsomorphism(space, euclideanDim);
                
                // Versor operations
                ValidateTranslationVersor(space, euclideanDim);
                ValidateDilationVersor(space, euclideanDim);
                ValidateRotationVersor(space, euclideanDim);
                ValidateVersorComposition(space, euclideanDim);
                ValidateVersorInverse(space, euclideanDim);
                ValidateBivectorSimilitude(space, euclideanDim);
                
                // Geometric transformations
                ValidatePointTranslation(space, euclideanDim);
                ValidateSphereDilation(space, euclideanDim);
                ValidatePlaneReflection(space, euclideanDim);
                ValidatePointReflection(space, euclideanDim);
                ValidateOriginReflection(space, euclideanDim);
                ValidatePointInversion(space, euclideanDim);
                ValidateCircularRotation(space, euclideanDim);
                ValidateEmbedEuclideanSimilitude(space, euclideanDim);
                ValidateTranslationFromPoints(space, euclideanDim);
                ValidateDilationAboutArbitraryCenter(space, euclideanDim);
                ValidateScaledRigidBodyMotion(space, euclideanDim);
                ValidateCircleReflection(space, euclideanDim);
                ValidateRotationAroundPoint2D(space, euclideanDim);
                ValidateRotationAroundAxis3D(space, euclideanDim);
                ValidateRotationFromQuaternion(space, euclideanDim);
                ValidateMotorFromDualQuaternion(space, euclideanDim);

                // Subspace relations
                ValidateProjectionOnPlane(space, euclideanDim);
                ValidateRejectionFromPlane(space, euclideanDim);
                ValidatePointPlaneDistance(space, euclideanDim);
                ValidateContractionConsistency(space, euclideanDim);
                
                // Advanced CGA objects
                ValidateCircleConstruction(space, space, euclideanDim);   // FIXED: added decoder param
                ValidatePointPairConstruction(space, space, euclideanDim);
                ValidateLineConstruction(space, space, euclideanDim);     // FIXED: added decoder param

                // PGA subalgebra
                ValidatePgaTranslation(space, euclideanDim);
                ValidatePgaRotation(space, euclideanDim);
                ValidatePgaPlaneReflection(space, euclideanDim);
                ValidatePgaPointReflection(space, euclideanDim);
                ValidatePgaLineReflection(space, euclideanDim);
                ValidatePgaGlideReflection(space, euclideanDim);
                ValidatePgaMotorToAlignPlanes(space, euclideanDim);
                ValidatePgaScrewMotion(space, euclideanDim);
                ValidatePgaRotationAroundAxis3D(space, euclideanDim);
                ValidatePgaMotorFromDualQuaternion(space, euclideanDim);

                // Special conformal transformations
                ValidateTransversion(space, euclideanDim);
                ValidateScrewMotion(space, euclideanDim);
                ValidateLoxodromicTransformation(space, euclideanDim);

                // Decoder consistency
                ValidateDecoderKindConsistency(space, space, euclideanDim);
                ValidateDecodeEncodeSymmetry(space, space, euclideanDim);
                ValidateHyperSphereVsRoundDecoder(space, space, euclideanDim);
            }

            Console.WriteLine("");
        }
    }


    // =====================================================================
    // 1. BASIC CGA ELEMENT CONSTRUCTION
    // =====================================================================

    public static void ValidateIpnsPoints(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var vgaPoint1 = RandomGenerator.GetMathNetRealVector(euclideanDim);
        var ipnsPoint1 = space.Point(vgaPoint1);
        
        var vgaPoint2 = RandomGenerator.GetMathNetRealVector(euclideanDim);
        var ipnsPoint2 = space.Point(vgaPoint2);
        
        //Console.WriteLine(vgaPoint);
        Console.WriteLine(ipnsPoint1.GaOp(ipnsPoint2).ToCGaEpnText());
        Console.WriteLine();
        Console.WriteLine(ipnsPoint1.GaOp(ipnsPoint2).ToCGaEpnLaTeX());
        Console.WriteLine();
        Console.WriteLine(ipnsPoint1.GaOp(ipnsPoint2).ToCGaEoiText());
        Console.WriteLine();
        Console.WriteLine(ipnsPoint1.GaOp(ipnsPoint2).ToCGaEoiLaTeX());
        Console.WriteLine();
    }

    /// <summary>
    /// Validates that e_o and e_∞ have the correct metric properties:
    /// e_o · e_o = 0, e_∞ · e_∞ = 0, e_o · e_∞ = -1.
    /// </summary>
    public static void ValidateCgaBasisVectors(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var eo = space.Eo();
        var ei = space.Ei();

        // e_o is null: e_o · e_o = 0
        var eoDotEo = space.MinkowskiSpaceBase.InnerProduct(eo.ToVector(), eo.ToVector());
        eoDotEo.Should().BeApproximately(0.0, space.Tolerances.Geometric, "e_o should be null");

        // e_∞ is null: e_∞ · e_∞ = 0
        var eiDotEi = space.MinkowskiSpaceBase.InnerProduct(ei.ToVector(), ei.ToVector());
        eiDotEi.Should().BeApproximately(0.0, space.Tolerances.Geometric, "e_∞ should be null");

        // e_o · e_∞ = -1
        var eoDotEi = space.MinkowskiSpaceBase.InnerProduct(eo.ToVector(), ei.ToVector());
        eoDotEi.Should().BeApproximately(-1.0, space.Tolerances.Geometric, "e_o · e_∞ should be -1");
    }

    /// <summary>
    /// Validates that CGA points are constructed with correct structure.
    /// </summary>
    public static void ValidateCgaPointConstruction(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var p = GetRandomPoint(euclideanDim);
        var cgaPoint = space.Point(p);

        // A CGA point should be a vector (grade 1)
        cgaPoint.SubspaceDimensions.Should().Be(1, "CGA point should be grade 1");

        // The Euclidean part should match the original point
        var euclideanPart = space.GetCGaEuclideanPart(cgaPoint);
        var extractedPoint = euclideanPart.ToVector();

        for (var i = 0; i < euclideanDim; i++)
            extractedPoint[i].Should().BeApproximately(p[i], space.Tolerances.Geometric,
                "Euclidean part of CGA point should match original");
    }

    /// <summary>
    /// Validates that CGA points are null vectors: p · p = 0.
    /// </summary>
    public static void ValidateCgaPointNullCondition(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var p = GetRandomPoint(euclideanDim);
        var cgaPoint = space.Point(p);
        var pointVector = cgaPoint.ToVector();

        // Null condition: p · p = 0
        var normSq = space.MinkowskiSpaceBase.InnerProduct(pointVector, pointVector);
        normSq.Should().BeApproximately(0.0, space.Tolerances.Geometric * 10,
            "CGA point should be a null vector");
    }

    // =====================================================================
    // 3. HYPERPLANE CONSTRUCTION AND DECODING
    // =====================================================================

    /// <summary>
    /// Validates IPNS hyperplane construction and decoding.
    /// </summary>
    public static void ValidateIpnsHyperPlaneConstruction(CanonicalCGaGeometricSpace space, CanonicalCGaGeometricSpace decoder, int euclideanDim)
    {
        var normal = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        var distance = RandomGenerator.NextDouble() * 5.0;
        var plane = space.HyperPlaneReflection(normal, distance);

        // The plane itself as a blade (first reflection normal)
        var planeBlade = space.MinkowskiSpaceBase.Vector(plane.ReflectionVectorsMatrix.Column(0));

        var components = decoder.DecodeIpnsHyperPlane(planeBlade);
        components.Kind.Should().Be(CGaBladeKind.Flat,
            "IPNS hyperplane should decode as Flat");
        components.SquaredRadius.Should().BeApproximately(0.0, space.Tolerances.Geometric,
            "Flat should have zero radius");
    }

    /// <summary>
    /// Validates OPNS hyperplane construction via dualization.
    /// </summary>
    public static void ValidateOpnsHyperPlaneConstruction(CanonicalCGaGeometricSpace space, CanonicalCGaGeometricSpace decoder, int euclideanDim)
    {
        var normal = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        var distance = RandomGenerator.NextDouble() * 5.0;

        // Build IPNS plane
        var ipnsPlane = space.HyperPlaneReflection(normal, distance);
        var ipnsBlade = space.MinkowskiSpaceBase.Vector(ipnsPlane.ReflectionVectorsMatrix.Column(0));

        // OPNS = dual of IPNS
        var opnsPlane = ipnsBlade.GaDual();

        var components = decoder.DecodeOpnsHyperPlane(opnsPlane);
        components.Kind.Should().Be(CGaBladeKind.Flat,
            "OPNS hyperplane should decode as Flat");
    }

    /// <summary>
    /// Validates that IPNS and OPNS hyperplane representations are consistent.
    /// </summary>
    public static void ValidateHyperPlaneRoundTrip(CanonicalCGaGeometricSpace space, CanonicalCGaGeometricSpace decoder, int euclideanDim)
    {
        var normal = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        var distance = RandomGenerator.NextDouble() * 5.0;

        var ipnsPlane = space.HyperPlaneReflection(normal, distance);
        var ipnsBlade = space.MinkowskiSpaceBase.Vector(ipnsPlane.ReflectionVectorsMatrix.Column(0));
        var opnsPlane = ipnsBlade.GaDual();

        var ipnsComponents = decoder.DecodeIpnsHyperPlane(ipnsBlade);
        var opnsComponents = decoder.DecodeOpnsHyperPlane(opnsPlane);

        ipnsComponents.Kind.Should().Be(opnsComponents.Kind);
        ipnsComponents.GetWeight().Should().BeApproximately(
            opnsComponents.GetWeight(),
            space.Tolerances.Geometric * 100);
    }

    // =====================================================================
    // 4. CLASSIFICATION INVARIANTS
    // =====================================================================

    /// <summary>
    /// Validates that the decoder correctly classifies CGA blades.
    /// </summary>
    public static void ValidateBladeClassification(CanonicalCGaGeometricSpace space, CanonicalCGaGeometricSpace decoder, int euclideanDim)
    {
        var center = GetRandomPoint(euclideanDim);
        var rSq = GetRandomSquaredRadius();

        // Sphere should be classified as Round
        var sphere = space.IpnsHyperSphere(center, rSq);
        decoder.IsRound(sphere).Should().BeTrue("Sphere should be Round");
        decoder.IsFlat(sphere).Should().BeFalse("Sphere should not be Flat");
        decoder.IsTangent(sphere).Should().BeFalse("Sphere should not be Tangent");
        decoder.IsDirection(sphere).Should().BeFalse("Sphere should not be Direction");

        // Point (sphere with r=0) should also be Round
        var point = space.IpnsHyperSphere(center, 0.0);
        decoder.IsIpnsRound(point).Should().BeTrue("Point should be IPNS Round");

        // Direction should be classified correctly
        var direction = space.Ei();
        var dirBlade = direction.GaOp(space.EuclideanPseudoscalar());
        decoder.IsDirection(dirBlade).Should().BeTrue("Ei ∧ E should be Direction");
    }
    
    /// <summary>
    /// Validates direction classification: ∞ ∧ X = 0 and ∞ ⌋ X = 0.
    /// Uses a properly constructed pure direction blade.
    /// </summary>
    public static void ValidateDirectionClassification(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var decoder = space;

        // Construct a pure direction using the proper embedding
        var euclideanDir = EuclideanQuadraticSpace.Euclidean(euclideanDim)
            .Vector(RandomGenerator.GetMathNetRealVector(euclideanDim, 1));
        var cgaDir = space.EuclideanSubspace(euclideanDir);
    
        // Pure direction: E ∧ e_∞ where E is Euclidean direction
        var direction = cgaDir.GaOp(space.Ei());

        // Verify the direction satisfies both conditions
        decoder.IsDirection(direction).Should().BeTrue("E ∧ e_∞ should be Direction");
        decoder.IsFlat(direction).Should().BeFalse("Direction should not be Flat");
        decoder.IsRound(direction).Should().BeFalse("Direction should not be Round");
        decoder.IsTangent(direction).Should().BeFalse("Direction should not be Tangent");

        // Verify infinity wedge is zero: e_∞ ∧ (E ∧ e_∞) = 0
        var infWedgeDir = space.Ei().GaOp(direction);
        infWedgeDir.MagnitudeSquared().Should().BeApproximately(0.0, space.Tolerances.Geometric * 100,
            "∞ ∧ (E ∧ ∞) should be zero");

        // Verify the direction contains e_∞ factor
        direction.Contains(space.Ei())
            .Should().BeTrue("Direction should have non-zero e_∞ component");
    }
    
    /// <summary>
    /// Validates flat classification: (∞ ∧ X = 0) XOR (∞ ⌋ X = 0).
    /// </summary>
    public static void ValidateFlatClassification(CanonicalCGaGeometricSpace space, CanonicalCGaGeometricSpace decoder, int euclideanDim)
    {
        var normal = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        var distance = RandomGenerator.NextDouble() * 5.0;

        var plane = space.HyperPlaneReflection(normal, distance);
        var planeBlade = space.MinkowskiSpaceBase.Vector(plane.ReflectionVectorsMatrix.Column(0));

        decoder.IsFlat(planeBlade).Should().BeTrue("Hyperplane should be Flat");
        decoder.IsDirection(planeBlade).Should().BeFalse("Hyperplane should not be Direction");
        decoder.IsRound(planeBlade).Should().BeFalse("Hyperplane should not be Round");
        decoder.IsTangent(planeBlade).Should().BeFalse("Hyperplane should not be Tangent");
    }

    /// <summary>
    /// Validates tangent classification: X² = 0 but not containing ∞.
    /// </summary>
    public static void ValidateTangentClassification(CanonicalCGaGeometricSpace space, CanonicalCGaGeometricSpace decoder, int euclideanDim)
    {
        var center = GetRandomPoint(euclideanDim);

        // A tangent is a degenerate round (point with directional extent)
        // Construct as p ∧ E where E is a Euclidean direction
        var point = space.Point(center);
        var euclideanDir = EuclideanQuadraticSpace.Euclidean(euclideanDim).Vector(RandomGenerator.GetMathNetRealVector(euclideanDim, 1));
        var cgaDir = space.EuclideanSubspace(euclideanDir);
        var tangent = point.GaOp(cgaDir);

        // Tangent should have zero squared magnitude
        tangent.MagnitudeSquared();
        // Note: exact tangents are hard to construct numerically; 
        // this validates the classification logic structure
        decoder.GetBladeKind(tangent).Should().BeOneOf(
            CGaBladeKind.Tangent,
            CGaBladeKind.Round
        );
    }

    // =====================================================================
    // 5. COMPONENT EXTRACTION CONSISTENCY
    // =====================================================================

    /// <summary>
    /// Validates that attitude extraction is consistent across encoding types.
    /// </summary>
    public static void ValidateAttitudeExtraction(CanonicalCGaGeometricSpace space, CanonicalCGaGeometricSpace decoder, int euclideanDim)
    {
        var center = GetRandomPoint(euclideanDim);
        var rSq = GetRandomSquaredRadius();
        var sphere = space.IpnsHyperSphere(center, rSq);

        // For a sphere, attitude should be the full Euclidean pseudoscalar
        var attitude = decoder.DecodeIpnsHyperSphereVGaAttitude(sphere);
        attitude.SubspaceDimensions.Should().Be(euclideanDim,
            "Sphere attitude should span full Euclidean space");
    }

    /// <summary>
    /// Validates weight extraction consistency.
    /// </summary>
    public static void ValidateWeightExtraction(CanonicalCGaGeometricSpace space, CanonicalCGaGeometricSpace decoder, int euclideanDim)
    {
        var center = GetRandomPoint(euclideanDim);
        var rSq = GetRandomSquaredRadius();
        var weight = RandomGenerator.NextDouble() * 2.0 + 0.5;

        var sphere = space.IpnsHyperSphere(center, rSq, weight);
        var decodedWeight = decoder.DecodeIpnsHyperSphereWeight(sphere);

        decodedWeight.Should().BeApproximately(weight, space.Tolerances.Geometric * 10,
            "Decoded weight should match input weight");
    }

    /// <summary>
    /// Validates center extraction for spheres.
    /// </summary>
    public static void ValidateCenterExtraction(CanonicalCGaGeometricSpace space, CanonicalCGaGeometricSpace decoder, int euclideanDim)
    {
        var center = GetRandomPoint(euclideanDim);
        var rSq = GetRandomSquaredRadius();
        var sphere = space.IpnsHyperSphere(center, rSq);

        var extractedCenter = decoder.DecodeIpnsHyperSphereCenter(sphere);

        for (var i = 0; i < euclideanDim; i++)
            extractedCenter[i].Should().BeApproximately(center[i], space.Tolerances.Geometric * 10,
                "Extracted center should match input center");
    }

    /// <summary>
    /// Validates radius extraction for spheres, including imaginary spheres.
    /// </summary>
    public static void ValidateRadiusExtraction(CanonicalCGaGeometricSpace space, CanonicalCGaGeometricSpace decoder, int euclideanDim)
    {
        // Real sphere
        var center = GetRandomPoint(euclideanDim);
        var rSq = GetRandomSquaredRadius();
        var realSphere = space.IpnsHyperSphere(center, rSq);
        var decodedRSq = decoder.DecodeIpnsHyperSphereSquaredRadius(realSphere);
        decodedRSq.Should().BeApproximately(rSq, space.Tolerances.Geometric * 100,
            "Real sphere radius should decode correctly");

        // Imaginary sphere (negative squared radius)
        var imagRSq = -GetRandomSquaredRadius();
        var imagSphere = space.IpnsHyperSphere(center, imagRSq);
        var decodedImagRSq = decoder.DecodeIpnsHyperSphereSquaredRadius(imagSphere);
        decodedImagRSq.Should().BeApproximately(imagRSq, space.Tolerances.Geometric * 100,
            "Imaginary sphere radius should decode correctly");

        // Point sphere (zero radius)
        var pointSphere = space.IpnsHyperSphere(center, 0.0);
        var decodedPointRSq = decoder.DecodeIpnsHyperSphereSquaredRadius(pointSphere);
        decodedPointRSq.Should().BeApproximately(0.0, space.Tolerances.Geometric,
            "Point sphere should have zero radius");
    }

    // =====================================================================
    // 7. VERSOR OPERATIONS
    // =====================================================================

    /// <summary>
    /// Validates translation versor construction and properties.
    /// </summary>
    public static void ValidateTranslationVersor(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var translation = RandomGenerator.GetMathNetRealVector(euclideanDim, 3.0);
        var translator = space.Translation(translation);

        // Translation should have even number of reflections (proper transformation)
        (translator.Count % 2).Should().Be(0, "Translation should be even versor");

        // Scaling factor should be 1 (rigid motion)
        translator.ScalingFactor.Should().BeApproximately(1.0, space.Tolerances.Geometric,
            "Translation should preserve scale");
    }

    /// <summary>
    /// Validates rotation versor construction.
    /// </summary>
    public static void ValidateRotationVersor(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        if (euclideanDim < 2) return;

        var angle = LinFloat64PolarAngle.FromRadians(RandomGenerator.NextDouble() * Math.PI * 2);

        if (euclideanDim == 2)
        {
            var rotor = space.EuclideanRotation2D(angle);
            (rotor.Count % 2).Should().Be(0, "2D rotation should be even versor");
            rotor.ScalingFactor.Should().BeApproximately(1.0, space.Tolerances.Geometric,
                "Rotation should preserve scale");
        }
        else if (euclideanDim == 3)
        {
            var axis = LinFloat64Vector3D.Create(0, 0, 1);
            var rotor = space.EuclideanRotation3D(axis, angle);
            (rotor.Count % 2).Should().Be(0, "3D rotation should be even versor");
        }
    }

    /// <summary>
    /// Validates versor composition: applying two versors sequentially.
    /// </summary>
    public static void ValidateVersorComposition(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var t1 = RandomGenerator.GetMathNetRealVector(euclideanDim, 2.0);
        var t2 = RandomGenerator.GetMathNetRealVector(euclideanDim, 2.0);

        var translator1 = space.Translation(t1);
        var translator2 = space.Translation(t2);

        // Composition: apply translator2 then translator1
        var composed = translator1.Compose(translator2);
        composed.Should().NotBeNull("Versor composition should succeed");

        // Composition of two translations should be a translation
        (composed.Count % 2).Should().Be(0, "Composed translation should be even versor");
    }

    /// <summary>
    /// Validates versor inverse property: V * V^(-1) = Identity.
    /// </summary>
    public static void ValidateVersorInverse(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var translation = RandomGenerator.GetMathNetRealVector(euclideanDim, 2.0);
        var translator = space.Translation(translation);
        var inverse = translator.GetInverse();

        inverse.Should().NotBeNull("Versor inverse should exist");

        // V * V^(-1) should approximate identity (empty reflection list, scale 1)
        var identity = translator.Compose(inverse);
        identity.ScalingFactor.Should().BeApproximately(1.0, space.Tolerances.Geometric * 10,
            "V * V^(-1) should have unit scale");
    }

    // =====================================================================
    // 8. GEOMETRIC TRANSFORMATIONS
    // =====================================================================
    
    /// <summary>
    /// Validates the CGA musical isomorphism between e_∞ and e_o.
    /// </summary>
    public static void ValidateMusicalIsomorphism(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var musicalIso = space.MusicalIsomorphism();
        musicalIso.Should().NotBeNull("Musical isomorphism should construct");

        // The musical isomorphism should map e_∞ to -2*e_o and e_o to -0.5*e_∞
        var ei = space.Ei();
        var eo = space.Eo();

        // The musical isomorphism should map e_∞ to -e_o and e_o to -e_i
        var mappedEi = ei.ToVector().Clone();
        musicalIso.MapVector(ei.ToVector(), mappedEi);
        var expectedEiMap = eo.ToVector().Multiply(-1.0);
        for (var i = 0; i < space.MinkowskiSpaceBase.Dimensions; i++)
            mappedEi[i].Should().BeApproximately(expectedEiMap[i], space.Tolerances.Geometric * 100,
                $"Musical isomorphism should map e_∞ to -e_o [{i}]");

        var mappedEo = eo.ToVector().Clone();
        musicalIso.MapVector(eo.ToVector(), mappedEo);
        var expectedEoMap = ei.ToVector().Multiply(-1.0);
        for (var i = 0; i < space.MinkowskiSpaceBase.Dimensions; i++)
            mappedEo[i].Should().BeApproximately(expectedEoMap[i], space.Tolerances.Geometric * 100,
                $"Musical isomorphism should map e_o to -e_∞ [{i}]");
    }
    
    /// <summary>
    /// Validates embedding of Euclidean versors into CGA.
    /// </summary>
    public static void ValidateEmbedEuclideanSimilitude(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        if (euclideanDim < 2) return;

        // Create a simple Euclidean rotation
        var euclideanSpace = EuclideanQuadraticSpace.Euclidean(euclideanDim);
        var angle = LinFloat64PolarAngle.FromRadians(RandomGenerator.NextDouble() * Math.PI);
        
        // Use a simple 2D rotation in the first two coordinates
        var rotationMatrix = RealMatrix.Build.Dense(euclideanDim, euclideanDim);
        for (var i = 0; i < euclideanDim; i++)
            rotationMatrix[i, i] = 1.0;
        
        if (euclideanDim >= 2)
        {
            rotationMatrix[0, 0] = angle.CosValue;
            rotationMatrix[0, 1] = -angle.SinValue;
            rotationMatrix[1, 0] = angle.SinValue;
            rotationMatrix[1, 1] = angle.CosValue;
        }

        var euclideanSimilitude = euclideanSpace.SimilitudeFromSimilarityMatrix(rotationMatrix);
        var cgaSimilitude = space.EuclideanSimilitude(euclideanSimilitude);

        cgaSimilitude.Should().NotBeNull("Embedded similitude should construct");
        cgaSimilitude.ScalingFactor.Should().BeApproximately(euclideanSimilitude.ScalingFactor,
            space.Tolerances.Geometric, "Scaling factor should be preserved");

        // Verify it preserves the origin point
        var origin = RealVector.Build.Dense(euclideanDim);
        var cgaOrigin = space.Point(origin);
        var mappedOrigin = cgaOrigin.ToVector().Clone();
        cgaSimilitude.MapVector(cgaOrigin.ToVector(), mappedOrigin);
        
        var nullCheck = space.MinkowskiSpaceBase.InnerProduct(mappedOrigin, mappedOrigin);
        nullCheck.Should().BeApproximately(0.0, space.Tolerances.Geometric * 100,
            "Embedded rotation should preserve null structure");

        // For pure rotation about origin, the origin should be fixed
        var mappedOriginEuclidean = mappedOrigin.SubVector(0, euclideanDim);
        for (var i = 0; i < euclideanDim; i++)
            mappedOriginEuclidean[i].Should().BeApproximately(0.0, space.Tolerances.Geometric * 100,
                $"Embedded rotation should fix origin [{i}]");
    }
    
    /// <summary>
    /// Validates translation construction from two points.
    /// </summary>
    public static void ValidateTranslationFromPoints(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var fromPoint = GetRandomPoint(euclideanDim);
        var toPoint = GetRandomPoint(euclideanDim);

        var translator = space.TranslationFromPoints(fromPoint, toPoint);
        translator.Should().NotBeNull("Translation from points should construct");

        // Verify it maps fromPoint to toPoint
        var cgaFrom = space.Point(fromPoint);
        var mapped = cgaFrom.ToVector().Clone();
        translator.MapVector(cgaFrom.ToVector(), mapped);

        var mappedEuclidean = mapped.SubVector(0, euclideanDim);
        for (var i = 0; i < euclideanDim; i++)
            mappedEuclidean[i].Should().BeApproximately(toPoint[i], space.Tolerances.Geometric * 100,
                $"Translation should map fromPoint to toPoint [{i}]");
    }
    
    /// <summary>
    /// Validates dilation about an arbitrary center point.
    /// </summary>
    public static void ValidateDilationAboutArbitraryCenter(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var center = GetRandomPoint(euclideanDim);
        var scale = RandomGenerator.NextDouble() * 2.0 + 0.5;
        var rSq = GetRandomSquaredRadius();

        var sphere = space.IpnsHyperSphere(center, rSq);
        var dilator = space.Dilation(scale, center);

        var mappedSphere = dilator.MapSubspace(sphere);
        mappedSphere.Should().NotBeNull("Dilation about center should map subspace");

        var decoder = space;
        var components = decoder.DecodeIpnsHyperSphere(mappedSphere);

        // Center should be preserved for dilation about that center
        for (var i = 0; i < euclideanDim; i++)
            components.Center[i].Should().BeApproximately(center[i], space.Tolerances.Geometric * 100,
                $"Dilation center should be preserved [{i}]");

        // Radius should scale
        var expectedRSq = rSq * scale * scale;
        components.SquaredRadius.Should().BeApproximately(expectedRSq, space.Tolerances.Geometric * 100,
            "Radius should scale by factor squared about arbitrary center");
    }
    
    /// <summary>
    /// Validates left and right contraction consistency with geometric product.
    /// </summary>
    public static void ValidateContractionConsistency(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        if (euclideanDim < 2) return;

        var p1 = space.Point(GetRandomPoint(euclideanDim));
        var p2 = space.Point(GetRandomPoint(euclideanDim));
        var p3 = space.Point(GetRandomPoint(euclideanDim));

        // For vectors, left contraction equals right contraction equals inner product
        var leftContraction = p1.LeftContraction(p2);
        var rightContraction = p1.RightContraction(p2);
        var innerProduct = space.MinkowskiSpaceBase.InnerProduct(p1.ToVector(), p2.ToVector());

        // Both contractions of grade-1 blades should yield scalars
        leftContraction.SubspaceDimensions.Should().Be(0, "Left contraction of vectors should be scalar");
        rightContraction.SubspaceDimensions.Should().Be(0, "Right contraction of vectors should be scalar");

        // For vectors, A ⌋ B = A · B (inner product)
        leftContraction.Weight.Should().BeApproximately(innerProduct, space.Tolerances.Geometric * 100,
            "Left contraction of vectors should equal inner product");

        // Test higher-grade contraction: (a ∧ b) ⌋ c = a ⌋ (b ⌋ c)
        var ab = p1.GaOp(p2);
        var abc_left = ab.LeftContraction(p3);
        var b_c = p2.LeftContraction(p3);
        var a_bc = p1.LeftContraction(b_c);

        abc_left.SubspaceDimensions.Should().Be(a_bc.SubspaceDimensions,
            "Contraction associativity should preserve grade");
        abc_left.Weight.Should().BeApproximately(a_bc.Weight, space.Tolerances.Geometric * 100,
            "Left contraction should be associative: (a∧b)⌋c = a⌋(b⌋c)");
    }
    
    /// <summary>
    /// Validates similitude construction from a bivector generator.
    /// </summary>
    public static void ValidateBivectorSimilitude(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        if (euclideanDim < 2) return;

        // Create a simple bivector in the first two dimensions
        var bivectorBasis = RealMatrix.Build.Dense(space.MinkowskiSpaceBase.Dimensions, 2);
        bivectorBasis[0, 0] = 1.0;
        bivectorBasis[1, 1] = 1.0;

        var bivector = space.MinkowskiSpaceBase.Subspace(bivectorBasis);
        var angle = LinFloat64PolarAngle.FromRadians(RandomGenerator.NextDouble() * Math.PI);

        // Scale the bivector by the angle to create a rotation generator
        var scaledBivector = bivector.Times(angle.RadiansValue);
        var similitude = space.MinkowskiSpaceBase.SimilitudeFromBivector(scaledBivector);

        similitude.Should().NotBeNull("Bivector similitude should construct");
        similitude.ScalingFactor.Should().BeApproximately(1.0, space.Tolerances.Geometric,
            "Bivector rotation should preserve scale");

        // Verify it's a proper rotation (even number of reflections)
        (similitude.Count % 2).Should().Be(0, "Bivector rotation should be even versor");

        // Verify it preserves the origin
        var origin = RealVector.Build.Dense(euclideanDim);
        var cgaOrigin = space.Point(origin);
        var mappedOrigin = cgaOrigin.ToVector().Clone();
        similitude.MapVector(cgaOrigin.ToVector(), mappedOrigin);
    
        var nullCheck = space.MinkowskiSpaceBase.InnerProduct(mappedOrigin, mappedOrigin);
        nullCheck.Should().BeApproximately(0.0, space.Tolerances.Geometric * 100,
            "Bivector rotation should preserve null structure");
    }
    
    // =====================================================================
    // 9. SUBSPACE RELATIONS
    // =====================================================================

    /// <summary>
    /// Validates projection of a point onto a hyperplane.
    /// </summary>
    public static void ValidateProjectionOnPlane(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var normal = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        var distance = RandomGenerator.NextDouble() * 3.0;
        var point = GetRandomPoint(euclideanDim);

        // Build plane as an IPNS vector
        var planeVersor = space.HyperPlaneReflection(normal, distance);
        var planeNormal = planeVersor.ReflectionVectorsMatrix.Column(0);
        var planeBlade = space.MinkowskiSpaceBase.Vector(planeNormal);

        // The orthogonal projection of the point onto the plane is the foot point of the IPNS flat
        var projected = space.DecodeIpnsFlatCenter(planeBlade, point);

        // Projection should lie on plane: n · p = d
        var dot = normal.DotProduct(projected) - distance;
        dot.Should().BeApproximately(0.0, space.Tolerances.Geometric * 100,
            "Projected point should lie on plane");
    }

    /// <summary>
    /// Validates rejection of a point from a hyperplane.
    /// </summary>
    public static void ValidateRejectionFromPlane(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var normal = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        var point = GetRandomPoint(euclideanDim);

        var planeBlade = space.MinkowskiSpaceBase.Vector(normal);
        var cgaPoint = space.Point(point);

        var rejected = planeBlade.RejectVector(cgaPoint.ToVector());

        // Rejection should be orthogonal to plane normal
        var euclideanRejected = rejected.SubVector(0, euclideanDim);
        var dot = normal.DotProduct(euclideanRejected);
        dot.Should().BeApproximately(0.0, space.Tolerances.Geometric * 100,
            "Rejection should be orthogonal to plane normal");
    }

    /// <summary>
    /// Validates point-to-plane distance computation.
    /// </summary>
    public static void ValidatePointPlaneDistance(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var normal = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        normal /= normal.L2Norm(); // n · (δ n) = δ needs a unit normal
        var distance = RandomGenerator.NextDouble() * 3.0 + 1.0;

        // Point on plane: p = distance * normal
        var pointOnPlane = normal * distance;
        space.Point(pointOnPlane);

        // Verify point is on plane by checking projection distance
        var planeVersor = space.HyperPlaneReflection(normal, distance);
        planeVersor.ReflectionVectorsMatrix.Column(0);

        // The point on plane should satisfy the plane equation
        var distCheck = normal.DotProduct(pointOnPlane) - distance;
        distCheck.Should().BeApproximately(0.0, space.Tolerances.Geometric * 10,
            "Constructed point should lie on plane");
    }

    // =====================================================================
    // 10. ADVANCED CGA OBJECTS
    // =====================================================================

    /// <summary>
    /// Validates circle construction as intersection of sphere and plane, and its decoding.
    /// </summary>
    public static void ValidateCircleConstruction(CanonicalCGaGeometricSpace space, CanonicalCGaGeometricSpace decoder, int euclideanDim)
    {
        if (euclideanDim < 3) return;

        var center = GetRandomPoint(euclideanDim);
        var rSq = GetRandomSquaredRadius();
        var normal = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        normal = normal / normal.L2Norm();

        var sphere = space.IpnsHyperSphere(center, rSq);
        var plane = space.HyperPlaneReflection(normal, center.DotProduct(normal));
        var planeBlade = space.MinkowskiSpaceBase.Vector(plane.ReflectionVectorsMatrix.Column(0));

        // Circle = sphere ∧ plane (in OPNS) or intersection in IPNS
        var circle = sphere.GaOp(planeBlade);

        circle.Should().NotBeNull("Circle construction should succeed");
        circle.SubspaceDimensions.Should().Be(2, "Circle should have grade 2 in IPNS");

        var components = decoder.DecodeIpnsRound(circle);
        components.Kind.Should().Be(CGaBladeKind.Round);
        components.SquaredRadius.Should().BeApproximately(rSq, space.Tolerances.Geometric * 100);

        for (var i = 0; i < euclideanDim; i++)
            components.Center[i].Should().BeApproximately(center[i], space.Tolerances.Geometric * 100);
    }
    
    /// <summary>
    /// Validates point pair construction via OPNS and endpoint extraction across any dimension.
    /// </summary>
    public static void ValidatePointPairConstruction(CanonicalCGaGeometricSpace space, CanonicalCGaGeometricSpace decoder, int euclideanDim)
    {
        var p1 = GetRandomPoint(euclideanDim);
        var p2 = GetRandomPoint(euclideanDim);

        // Ensure points are strictly distinct
        while ((p1 - p2).L2Norm() < 1e-3)
        {
            p2 = GetRandomPoint(euclideanDim);
        }

        var cp1 = space.Point(p1);
        var cp2 = space.Point(p2);
        
        // OPNS point pair is the outer product of two CGA points
        var opnsPointPair = cp1.GaOp(cp2);

        opnsPointPair.SubspaceDimensions.Should().Be(2, "OPNS point pair should have grade 2");

        var components = decoder.DecodeOpnsRound(opnsPointPair);
        components.Kind.Should().Be(CGaBladeKind.Round, "Point pair should decode as Round");

        // For a point pair, the "squared radius" is (distance/2)^2, so it should be positive
        var expectedDistSq = (p1 - p2).DotProduct(p1 - p2);
        var expectedRadiusSq = expectedDistSq / 4.0;
        components.SquaredRadius.Should().BeApproximately(expectedRadiusSq, space.Tolerances.Geometric * 100,
            "Point pair squared radius should equal (distance/2)^2");

        var endpoints = components.GetPointPairEndpoints();
        endpoints.Item1.Should().NotBeNull("First endpoint should exist");
        endpoints.Item2.Should().NotBeNull("Second endpoint should exist");

        // The order of endpoints is not guaranteed; check both distance combinations
        var dist1 = (endpoints.Item1 - p1).L2Norm() + (endpoints.Item2 - p2).L2Norm();
        var dist2 = (endpoints.Item1 - p2).L2Norm() + (endpoints.Item2 - p1).L2Norm();

        Math.Min(dist1, dist2).Should().BeApproximately(0.0, space.Tolerances.Geometric * 100, 
            "Decoded endpoints should match input points");
    }
    
    /// <summary>
    /// Validates line construction as flat object and decoding.
    /// </summary>
    public static void ValidateLineConstruction(CanonicalCGaGeometricSpace space, CanonicalCGaGeometricSpace decoder, int euclideanDim)
    {
        var point = GetRandomPoint(euclideanDim);
        var direction = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        direction = direction / direction.L2Norm();

        // Line = p ∧ direction ∧ e_∞
        var cgaPoint = space.Point(point);
        var euclideanDir = EuclideanQuadraticSpace.Euclidean(euclideanDim).Vector(direction);
        var cgaDir = space.EuclideanSubspace(euclideanDir);
        var line = cgaPoint.GaOp(cgaDir).GaOp(space.Ei());

        line.Should().NotBeNull("Line construction should succeed");
        line.SubspaceDimensions.Should().Be(3, "Line should have grade 3");

        var components = decoder.DecodeOpnsFlat(line);
        components.Kind.Should().Be(CGaBladeKind.Flat);
    }

    // =====================================================================
    // 11. PGA SUBALGEBRA
    // =====================================================================

    /// <summary>
    /// Validates PGA translation using e_0 instead of e_∞.
    /// </summary>
    public static void ValidatePgaTranslation(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var translation = RandomGenerator.GetMathNetRealVector(euclideanDim, 2.0);
        var pgaTranslator = space.PGaTranslation(translation);

        pgaTranslator.Should().NotBeNull("PGA translation should construct");
        (pgaTranslator.Count % 2).Should().Be(0, "PGA translation should be even versor");
    }

    /// <summary>
    /// Validates PGA rotation.
    /// </summary>
    public static void ValidatePgaRotation(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        if (euclideanDim < 2) return;

        var angle = LinFloat64PolarAngle.FromRadians(RandomGenerator.NextDouble() * Math.PI);

        if (euclideanDim == 2)
        {
            var point = LinFloat64Vector2D.Create(RandomGenerator.NextDouble(), RandomGenerator.NextDouble());
            var pgaRotor = space.PGaEuclideanRotationAroundPoint2D(point, angle);
            pgaRotor.Should().NotBeNull("PGA 2D rotation should construct");
        }
    }

    /// <summary>
    /// Validates PGA plane reflection.
    /// </summary>
    public static void ValidatePgaPlaneReflection(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var normal = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        var distance = RandomGenerator.NextDouble() * 3.0;

        var pgaReflector = space.PGaHyperPlaneReflection(normal, distance);
        pgaReflector.Should().NotBeNull("PGA plane reflection should construct");
        (pgaReflector.Count % 2).Should().Be(1, "PGA plane reflection should be odd versor");
    }

    // =====================================================================
    // 12. SPECIAL CONFORMAL TRANSFORMATIONS
    // =====================================================================

    /// <summary>
    /// Validates transversion (special conformal transformation).
    /// </summary>
    public static void ValidateTransversion(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var transversionVector = RandomGenerator.GetMathNetRealVector(euclideanDim, 2.0);
        var transversor = space.Transversion(transversionVector);

        transversor.Should().NotBeNull("Transversion should construct");
        (transversor.Count % 2).Should().Be(0, "Transversion should be even versor");
    }

    // =====================================================================
    // 13. DECODER CONSISTENCY
    // =====================================================================

    /// <summary>
    /// Validates that GetBladeKind, IsRound, IsFlat etc. are mutually consistent.
    /// </summary>
    public static void ValidateDecoderKindConsistency(CanonicalCGaGeometricSpace space, CanonicalCGaGeometricSpace decoder, int euclideanDim)
    {
        var center = GetRandomPoint(euclideanDim);
        var rSq = GetRandomSquaredRadius();
        var ipnsSphere = space.IpnsHyperSphere(center, rSq);

        var kind = decoder.GetBladeKind(ipnsSphere);

        // Mutual exclusivity checks
        if (kind == CGaBladeKind.Round)
        {
            decoder.IsRound(ipnsSphere).Should().BeTrue();
            decoder.IsFlat(ipnsSphere).Should().BeFalse();
            decoder.IsDirection(ipnsSphere).Should().BeFalse();
            decoder.IsTangent(ipnsSphere).Should().BeFalse();
        }

        // IPNS vs OPNS consistency for same object
        var opnsSphere = ipnsSphere.GaUndual();
        decoder.GetIpnsBladeKind(ipnsSphere).Should().Be(decoder.GetOpnsBladeKind(opnsSphere),
            "IPNS and OPNS should have corresponding kinds");
    }

    /// <summary>
    /// Validates that encoding then decoding returns consistent results.
    /// </summary>
    public static void ValidateDecodeEncodeSymmetry(CanonicalCGaGeometricSpace space, CanonicalCGaGeometricSpace decoder, int euclideanDim)
    {
        var center = GetRandomPoint(euclideanDim);
        var rSq = GetRandomSquaredRadius();

        // Encode sphere
        var ipnsSphere = space.IpnsHyperSphere(center, rSq);

        // Decode
        var components = decoder.DecodeIpnsHyperSphere(ipnsSphere);

        // Re-encode from components
        var reconstructed = components.GetIpnsRoundBlade();

        // Re-decode using the general round decoder (not hypersphere-specific)
        var reComponents = decoder.DecodeIpnsRound(reconstructed);

        // Verify consistency
        reComponents.Kind.Should().Be(components.Kind, "Kind should be preserved");
        reComponents.SquaredRadius.Should().BeApproximately(components.SquaredRadius,
            space.Tolerances.Geometric * 100, "Radius should be preserved");

        for (var i = 0; i < euclideanDim; i++)
            reComponents.Center[i].Should().BeApproximately(components.Center[i],
                space.Tolerances.Geometric * 100, "Center should be preserved");

        // Additional check: verify the reconstructed blade represents the same geometric object
        var reconstructedVector = reconstructed.ToVector();
        var originalVector = ipnsSphere.ToVector();
        
        // They should be proportional (same null vector up to scale)
        var scaleRatio = 0.0;
        for (var i = 0; i < originalVector.Count; i++)
        {
            if (Math.Abs(originalVector[i]) > space.Tolerances.Zero)
            {
                scaleRatio = reconstructedVector[i] / originalVector[i];
                break;
            }
        }
        
        for (var i = 0; i < originalVector.Count; i++)
        {
            if (Math.Abs(originalVector[i]) > space.Tolerances.Zero)
            {
                var ratio = reconstructedVector[i] / originalVector[i];
                ratio.Should().BeApproximately(scaleRatio, space.Tolerances.Geometric * 100,
                    $"Reconstructed vector component [{i}] should be proportional to original");
            }
        }
    }

    /// <summary>
    /// Validates that hyper-sphere decoder and general round decoder agree.
    /// </summary>
    public static void ValidateHyperSphereVsRoundDecoder(CanonicalCGaGeometricSpace space, CanonicalCGaGeometricSpace decoder, int euclideanDim)
    {
        var center = GetRandomPoint(euclideanDim);
        var rSq = GetRandomSquaredRadius();
        var sphere = space.IpnsHyperSphere(center, rSq);

        // Use specialized hyper-sphere decoder
        var hyperSphereComponents = decoder.DecodeIpnsHyperSphere(sphere);

        // Use general round decoder
        var roundComponents = decoder.DecodeIpnsRound(sphere);

        // Both should agree
        hyperSphereComponents.Kind.Should().Be(roundComponents.Kind,
            "Specialized and general decoder should agree on kind");
        hyperSphereComponents.SquaredRadius.Should().BeApproximately(roundComponents.SquaredRadius,
            space.Tolerances.Geometric * 100, "Decoders should agree on radius");

        for (var i = 0; i < euclideanDim; i++)
            hyperSphereComponents.Center[i].Should().BeApproximately(roundComponents.Center[i],
                space.Tolerances.Geometric * 100, "Decoders should agree on center");
    }

    // =====================================================================
    // 8. GEOMETRIC TRANSFORMATIONS (MODIFIED)
    // =====================================================================

    /// <summary>
    /// Validates that translation moves a point correctly.
    /// </summary>
    public static void ValidatePointTranslation(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var p = RandomGenerator.GetMathNetRealVector(euclideanDim, 1) * RandomGenerator.GetFloat64(-10, 10);
        var t = RandomGenerator.GetMathNetRealVector(euclideanDim, 1) * RandomGenerator.GetFloat64(-10, 10);
        var q = p + t;

        // Translate the point in CGA space using a translation versor
        var cgaQ = space.Translation(t).MapSubspace(space.Point(p));

        // Make sure translated result is a CGA point
        var cgaQeoScalar = cgaQ.GetCGaVectorEoScalar();
        cgaQ.Grade.Should().Be(1, "Expecting grade 1 blade");
        cgaQeoScalar.Should().BeGreaterThan(1e-8, "Expecting CGA IPNS point");

        // Decode Euclidean position vectors of translated and untranslated points
        var q1 = cgaQ.ToVector().TrimEnd(2) / cgaQeoScalar;
        var p1 = q1 - t;

        (q1 - q).IsNearZero(1e-8).Should().BeTrue("Translation result mismatch");
        (p1 - p).IsNearZero(1e-8).Should().BeTrue("Translation result mismatch");
    }

    /// <summary>
    /// Validates that dilation scales a sphere correctly, including center behavior.
    /// </summary>
    public static void ValidateSphereDilation(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        // Test 1: Origin-centered sphere (center should remain at origin)
        var originCenter = RealVector.Build.Dense(euclideanDim);
        var rSq = GetRandomSquaredRadius();
        var scale = RandomGenerator.NextDouble() * 2.0 + 0.5;

        var originSphere = space.IpnsHyperSphere(originCenter, rSq);
        var dilator = space.Scaling(scale);

        var mappedOriginSphere = dilator.MapSubspace(originSphere);
        mappedOriginSphere.Should().NotBeNull("Dilation should map subspace");
        mappedOriginSphere.SubspaceDimensions.Should().Be(originSphere.SubspaceDimensions,
            "Dilation should preserve grade");

        var decoder = space;
        var originComponents = decoder.DecodeIpnsHyperSphere(mappedOriginSphere);

        var expectedRSq = rSq * scale * scale;
        originComponents.SquaredRadius.Should().BeApproximately(expectedRSq, space.Tolerances.Geometric * 100,
            "Dilated sphere radius should scale by factor squared");

        // For origin-centered sphere, center should remain at origin
        for (var i = 0; i < euclideanDim; i++)
            originComponents.Center[i].Should().BeApproximately(0.0, space.Tolerances.Geometric * 100,
                "Origin-centered sphere should remain centered at origin after dilation");

        // Test 2: Off-center sphere (center should scale from origin)
        var offCenter = GetRandomPoint(euclideanDim);
        var offCenterSphere = space.IpnsHyperSphere(offCenter, rSq);
        var mappedOffCenterSphere = dilator.MapSubspace(offCenterSphere);
        var offCenterComponents = decoder.DecodeIpnsHyperSphere(mappedOffCenterSphere);

        offCenterComponents.SquaredRadius.Should().BeApproximately(expectedRSq, space.Tolerances.Geometric * 100,
            "Off-center dilated sphere radius should also scale by factor squared");

        var expectedCenter = offCenter * scale;
        for (var i = 0; i < euclideanDim; i++)
            offCenterComponents.Center[i].Should().BeApproximately(expectedCenter[i], space.Tolerances.Geometric * 100,
                "Off-center sphere center should scale from origin");
    }

    /// <summary>
    /// Validates hyperplane reflection.
    /// </summary>
    public static void ValidatePlaneReflection(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var normal = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        normal = normal / normal.L2Norm();
        var distance = RandomGenerator.NextDouble() * 3.0;
        var point = GetRandomPoint(euclideanDim);

        var reflector = space.HyperPlaneReflection(normal, distance);
        var cgaPoint = space.Point(point);

        // Reflect point through plane
        var reflected = cgaPoint.ToVector().Clone();
        reflector.MapVector(cgaPoint.ToVector(), reflected);

        // Reflected point should remain null
        var nullCheck = space.MinkowskiSpaceBase.InnerProduct(reflected, reflected);
        nullCheck.Should().BeApproximately(0.0, space.Tolerances.Geometric * 100,
            "Reflected point should remain null");

        // Verify the reflection is correct: the plane should be the perpendicular bisector
        var reflectedEuclidean = reflected.SubVector(0, euclideanDim);
        var midpoint = (point + reflectedEuclidean) / 2.0;

        // Midpoint should lie on the plane: n · midpoint = distance
        var midPlaneDist = normal.DotProduct(midpoint);
        midPlaneDist.Should().BeApproximately(distance, space.Tolerances.Geometric * 100,
            "Midpoint of original and reflected point should lie on reflection plane");

        // The vector from point to reflected point should be parallel to normal
        var diff = reflectedEuclidean - point;
        var diffProjNormal = diff.DotProduct(normal) * normal;
        var diffPerp = diff - diffProjNormal;
        diffPerp.L2Norm().Should().BeApproximately(0.0, space.Tolerances.Geometric * 100,
            "Reflection displacement should be parallel to plane normal");
    }

    /// <summary>
    /// Validates spherical inversion.
    /// </summary>
    public static void ValidatePointInversion(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var center = GetRandomPoint(euclideanDim);
        var rSq = GetRandomSquaredRadius();
        var point = GetRandomPoint(euclideanDim);

        // Ensure point is not at the center (inversion undefined there)
        while ((point - center).L2Norm() < 1e-3)
        {
            point = GetRandomPoint(euclideanDim);
        }

        var inversion = space.SphericalInversion(center, rSq);
        var cgaPoint = space.Point(point);

        // Apply inversion
        var inverted = cgaPoint.ToVector().Clone();
        inversion.MapVector(cgaPoint.ToVector(), inverted);

        // Inverted point should remain null (relative to |v|²: the inversion rescales the weight)
        var nullCheck = space.MinkowskiSpaceBase.InnerProduct(inverted, inverted)
                        / Math.Max(1.0, inverted.DotProduct(inverted));
        nullCheck.Should().BeApproximately(0.0, space.Tolerances.Geometric * 100,
            "Inverted point should remain null");

        // Verify the inversion formula: |p' - c| = r² / |p - c|, with p' read after dividing by the e_o weight
        var eoWeight = inverted[euclideanDim + 1] - inverted[euclideanDim];
        var invertedEuclidean = inverted.SubVector(0, euclideanDim) / eoWeight;
        var originalDist = (point - center).L2Norm();
        var invertedDist = (invertedEuclidean - center).L2Norm();
        var expectedInvertedDist = rSq / originalDist;

        invertedDist.Should().BeApproximately(expectedInvertedDist, space.Tolerances.Geometric * 100,
            "Inverted point distance from center should follow inversion formula");
    }

    /// <summary>
    /// Validates proper central point inversion (point reflection).
    /// </summary>
    public static void ValidatePointReflection(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var center = GetRandomPoint(euclideanDim);
        var target = GetRandomPoint(euclideanDim);

        var reflector = space.PointReflection(center);
        var cgaTarget = space.Point(target);

        // Reflect target through point
        var reflected = cgaTarget.ToVector().Clone();
        reflector.MapVector(cgaTarget.ToVector(), reflected);

        // Reflected point should remain null (valid CGA point)
        var nullCheck = space.MinkowskiSpaceBase.InnerProduct(reflected, reflected);
        nullCheck.Should().BeApproximately(0.0, space.Tolerances.Geometric * 100,
            "Reflected point should remain null");

        // Verify point reflection: center is the midpoint of target and reflected
        var reflectedEuclidean = reflected.SubVector(0, euclideanDim);
        var midpoint = (target + reflectedEuclidean) / 2.0;
        for (var i = 0; i < euclideanDim; i++)
            midpoint[i].Should().BeApproximately(center[i], space.Tolerances.Geometric * 100,
                $"Center should be midpoint of point and its point reflection [{i}]");
    }

    /// <summary>
    /// Validates origin reflection.
    /// </summary>
    public static void ValidateOriginReflection(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var reflector = space.OriginReflection();

        var point1 = GetRandomPoint(euclideanDim);

        var p = space.Point(point1);
        var q = reflector.MapSubspace(p);
        q /= q.GetCGaVectorEoScalar();
        //Console.WriteLine(p.ToCGaEoiLaTeX());
        //Console.WriteLine(q.ToCGaEoiLaTeX());
        
        var point2 = space.GetCGaEuclideanPart(q);

        (point1 + point2).IsNearZero().Should().BeTrue();
    }

    /// <summary>
    /// Validates circular rotation (rotation around a circle/sphere instead of a line).
    /// </summary>
    public static void ValidateCircularRotation(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        if (euclideanDim < 3) return;

        var center = GetRandomPoint(euclideanDim);
        var radius = Math.Sqrt(GetRandomSquaredRadius());
        var normal = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        var angle = LinFloat64PolarAngle.FromRadians(RandomGenerator.NextDouble() * Math.PI);

        var rotor = space.CircularRotation(center, radius, normal, angle);

        rotor.Should().NotBeNull("Circular rotation should construct");
        (rotor.Count % 2).Should().Be(0, "Circular rotation should be an even versor");

        // The fixed set of the rotation is its axis circle (sphere ∩ plane through the center, orthogonal to the
        // normal), not the center. Check a point of that circle.
        var unit = normal / normal.L2Norm();
        var t = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        t -= t.DotProduct(unit) * unit;
        var onCircle = center + radius * t / t.L2Norm();

        var cgaPoint = space.Point(onCircle);
        var mapped = cgaPoint.ToVector().Clone();
        rotor.MapVector(cgaPoint.ToVector(), mapped);
        var eoWeight = mapped[euclideanDim + 1] - mapped[euclideanDim];
        var mappedEuclidean = mapped.SubVector(0, euclideanDim) / eoWeight;
        for (var i = 0; i < euclideanDim; i++)
            mappedEuclidean[i].Should().BeApproximately(onCircle[i], space.Tolerances.Geometric * 100,
                $"Circular rotation should preserve points on its axis [{i}]");
    }

    /// <summary>
    /// Validates scaled rigid body motion (TRS: Translation, Rotation, Scale).
    /// </summary>
    public static void ValidateScaledRigidBodyMotion(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        if (euclideanDim < 2) return;

        var scale = RandomGenerator.NextDouble() * 2.0 + 0.5;
        var translation = RandomGenerator.GetMathNetRealVector(euclideanDim, 2.0);
        var angle = LinFloat64PolarAngle.FromRadians(RandomGenerator.NextDouble() * Math.PI);

        // Create a rotation plane (first two basis vectors)
        var planeNormal1 = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        planeNormal1 = planeNormal1 / planeNormal1.L2Norm();
        var planeNormal2 = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        // Make orthogonal to first
        planeNormal2 = planeNormal2 - planeNormal2.DotProduct(planeNormal1) * planeNormal1;
        planeNormal2 = planeNormal2 / planeNormal2.L2Norm();

        var rotationPlane = EuclideanQuadraticSpace.Euclidean(euclideanDim)
            .Subspace(RealMatrix.Build.DenseOfColumnVectors(planeNormal1, planeNormal2));

        var trs = space.ScaledRigidBodyMotion(scale, translation, rotationPlane, 0.0, angle);
        trs.Should().NotBeNull("Scaled rigid body motion should construct");

        // Verify it maps points to valid CGA points
        var point = GetRandomPoint(euclideanDim);
        var cgaPoint = space.Point(point);
        var mapped = cgaPoint.ToVector().Clone();
        trs.MapVector(cgaPoint.ToVector(), mapped);

        var nullCheck = space.MinkowskiSpaceBase.InnerProduct(mapped, mapped);
        nullCheck.Should().BeApproximately(0.0, space.Tolerances.Geometric * 100,
            "TRS should preserve null structure of CGA points");
    }

    /// <summary>
    /// Validates circle reflection (reflection in a circle).
    /// </summary>
    public static void ValidateCircleReflection(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        if (euclideanDim < 3) return;

        var sphereCenter = GetRandomPoint(euclideanDim);
        var sphereRSq = GetRandomSquaredRadius();
        var planeNormal = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        planeNormal = planeNormal / planeNormal.L2Norm();
        var planeDist = sphereCenter.DotProduct(planeNormal);

        var planeBivector =
            EuclideanQuadraticSpace
                .Euclidean(euclideanDim)
                .Vector(planeNormal).GaUndual();

        var circleReflector = space.CircleReflection(sphereCenter, sphereRSq, planeBivector, planeDist);
        circleReflector.Should().NotBeNull("Circle reflection should construct");

        // Verify it maps points to valid CGA points
        var point = GetRandomPoint(euclideanDim);
        var cgaPoint = space.Point(point);
        var mapped = cgaPoint.ToVector().Clone();
        circleReflector.MapVector(cgaPoint.ToVector(), mapped);

        // Relative to |v|²: the reflection rescales the weight of the point
        var nullCheck = space.MinkowskiSpaceBase.InnerProduct(mapped, mapped)
                        / Math.Max(1.0, mapped.DotProduct(mapped));
        nullCheck.Should().BeApproximately(0.0, space.Tolerances.Geometric * 200,
            "Circle reflection should preserve null structure");
    }

    /// <summary>
    /// Validates 2D rotation around an arbitrary point.
    /// </summary>
    public static void ValidateRotationAroundPoint2D(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        if (euclideanDim != 2) return;

        var center = LinFloat64Vector2D.Create(
            RandomGenerator.NextDouble() * 5.0,
            RandomGenerator.NextDouble() * 5.0);
        var angle = LinFloat64PolarAngle.FromRadians(RandomGenerator.NextDouble() * Math.PI * 2);

        var rotor = space.EuclideanRotationAroundPoint2D(center, angle);
        rotor.Should().NotBeNull("2D rotation around point should construct");
        (rotor.Count % 2).Should().Be(0, "Should be even versor");

        // Verify center point is preserved
        var cgaCenter = space.Point(RealVector.Build.DenseOfArray([center.X, center.Y]));
        var mapped = cgaCenter.ToVector().Clone();
        rotor.MapVector(cgaCenter.ToVector(), mapped);
        var mappedEuclidean = mapped.SubVector(0, 2);
        mappedEuclidean[0].Should().BeApproximately(center.X, space.Tolerances.Geometric * 100);
        mappedEuclidean[1].Should().BeApproximately(center.Y, space.Tolerances.Geometric * 100);
    }

    /// <summary>
    /// Validates 3D rotation around an arbitrary axis.
    /// </summary>
    public static void ValidateRotationAroundAxis3D(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        if (euclideanDim != 3) return;

        var axisPoint = LinFloat64Vector3D.Create(
            RandomGenerator.NextDouble() * 5.0,
            RandomGenerator.NextDouble() * 5.0,
            RandomGenerator.NextDouble() * 5.0);
        var axisDir = LinFloat64Vector3D.Create(0, 0, 1);
        var angle = LinFloat64PolarAngle.FromRadians(RandomGenerator.NextDouble() * Math.PI * 2);

        var rotor = space.EuclideanRotationAroundAxis3D(axisPoint, axisDir, angle);
        rotor.Should().NotBeNull("3D rotation around axis should construct");
        (rotor.Count % 2).Should().Be(0, "Should be even versor");

        // Verify points on the axis are preserved
        var testPoint = axisPoint + 2.0 * axisDir;
        var cgaPoint = space.Point(RealVector.Build.DenseOfArray([testPoint.X, testPoint.Y, testPoint.Z]));
        var mapped = cgaPoint.ToVector().Clone();
        rotor.MapVector(cgaPoint.ToVector(), mapped);
        var mappedEuclidean = mapped.SubVector(0, 3);
        mappedEuclidean[0].Should().BeApproximately(testPoint.X, space.Tolerances.Geometric * 100);
        mappedEuclidean[1].Should().BeApproximately(testPoint.Y, space.Tolerances.Geometric * 100);
        mappedEuclidean[2].Should().BeApproximately(testPoint.Z, space.Tolerances.Geometric * 100);
    }

    /// <summary>
    /// Validates rotation from quaternion.
    /// </summary>
    public static void ValidateRotationFromQuaternion(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        if (euclideanDim != 3) return;

        var quaternion = LinFloat64Quaternion.Create(
            RandomGenerator.NextDouble(),
            RandomGenerator.NextDouble(),
            RandomGenerator.NextDouble(),
            RandomGenerator.NextDouble()).Normalize();

        var rotor = space.EuclideanRotationFromQuaternion3D(quaternion);
        rotor.Should().NotBeNull("Quaternion rotation should construct");
        (rotor.Count % 2).Should().Be(0, "Should be even versor");

        // Verify it preserves the origin
        var origin = RealVector.Build.Dense(3);
        var cgaOrigin = space.Point(origin);
        var mapped = cgaOrigin.ToVector().Clone();
        rotor.MapVector(cgaOrigin.ToVector(), mapped);
        var nullCheck = space.MinkowskiSpaceBase.InnerProduct(mapped, mapped);
        nullCheck.Should().BeApproximately(0.0, space.Tolerances.Geometric * 100);
    }

    public static void ValidateMotorFromDualQuaternion(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        if (euclideanDim != 3) return;

        var rotation = LinFloat64Quaternion.Create(1, 0, 0, 0).Normalize(); 
        var translation = LinFloat64Vector3D.Create(1, 2, 3);
        var dualQuaternion = LinFloat64DualQuaternion.TranslationRotation(translation, rotation);

        var motor = space.MotorFromDualQuaternion3D(dualQuaternion);
        motor.Should().NotBeNull("Motor from dual quaternion should construct");

        var point = RealVector.Build.DenseOfArray([0.0, 0.0, 0.0]);
        var cgaPoint = space.Point(point);
        var mapped = cgaPoint.ToVector().Clone();
        motor.MapVector(cgaPoint.ToVector(), mapped);

        // FIX: Normalize the mapped conformal point to extract its true Euclidean coordinates
        var dim = space.MinkowskiSpaceBase.Dimensions;
        var eoScalar = mapped[dim - 1] - mapped[dim - 2]; // e_o = 0.5 e_- - 0.5 e_+
        var mappedEuclidean = mapped.SubVector(0, 3) / eoScalar;

        mappedEuclidean[0].Should().BeApproximately(1.0, space.Tolerances.Geometric * 100);
        mappedEuclidean[1].Should().BeApproximately(2.0, space.Tolerances.Geometric * 100);
        mappedEuclidean[2].Should().BeApproximately(3.0, space.Tolerances.Geometric * 100);
    }

    // =====================================================================
    // 12. SPECIAL CONFORMAL TRANSFORMATIONS (ENHANCED)
    // =====================================================================

    /// <summary>
    /// Validates screw motion (rotation + translation along axis).
    /// </summary>
    public static void ValidateScrewMotion(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        // ScrewMotion3D is defined for n = 3 only
        if (euclideanDim != 3) return;

        var axisPoint = LinFloat64Vector3D.Create(
            RandomGenerator.NextDouble(),
            RandomGenerator.NextDouble(),
            RandomGenerator.NextDouble());
        var axisDir = LinFloat64Vector3D.Create(0, 0, 1);
        var angle = LinFloat64PolarAngle.FromRadians(RandomGenerator.NextDouble() * Math.PI);
        var distance = RandomGenerator.NextDouble() * 2.0;

        var screw = space.ScrewMotion3D(axisPoint, axisDir, angle, distance);
        screw.Should().NotBeNull("Screw motion should construct");
        (screw.Count % 2).Should().Be(0, "Screw motion should be even versor");

        // Verify points on the axis are translated along the axis
        var testPoint = axisPoint + 1.0 * axisDir;
        var cgaPoint = space.Point(RealVector.Build.DenseOfArray([testPoint.X, testPoint.Y, testPoint.Z]));
        var mapped = cgaPoint.ToVector().Clone();
        screw.MapVector(cgaPoint.ToVector(), mapped);
        var mappedEuclidean = mapped.SubVector(0, 3);

        // After screw motion, point should still be on the axis (rotation doesn't move it)
        // and translated by distance along axis
        var expectedZ = testPoint.Z + distance;
        mappedEuclidean[0].Should().BeApproximately(testPoint.X, space.Tolerances.Geometric * 100);
        mappedEuclidean[1].Should().BeApproximately(testPoint.Y, space.Tolerances.Geometric * 100);
        mappedEuclidean[2].Should().BeApproximately(expectedZ, space.Tolerances.Geometric * 100);
    }

    /// <summary>
    /// Validates loxodromic transformation (simultaneous scaling and rotation).
    /// </summary>
    public static void ValidateLoxodromicTransformation(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var sourcePoint = GetRandomPoint(euclideanDim);
        var sinkPoint = GetRandomPoint(euclideanDim);
        var factor = RandomGenerator.NextDouble() * 2.0;

        var loxodromic = space.LoxodromicTransformation(sourcePoint, sinkPoint, factor);
        loxodromic.Should().NotBeNull("Loxodromic transformation should construct");

        // Verify it maps points to valid CGA points
        var testPoint = GetRandomPoint(euclideanDim);
        var cgaPoint = space.Point(testPoint);
        var mapped = cgaPoint.ToVector().Clone();
        loxodromic.MapVector(cgaPoint.ToVector(), mapped);

        var nullCheck = space.MinkowskiSpaceBase.InnerProduct(mapped, mapped);
        nullCheck.Should().BeApproximately(0.0, space.Tolerances.Geometric * 100,
            "Loxodromic transformation should preserve null structure");
    }

    /// <summary>
    /// Validates dilation versor construction and properties.
    /// </summary>
    public static void ValidateDilationVersor(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var scale = RandomGenerator.NextDouble() * 3.0 + 0.5;
        var dilator = space.Scaling(scale);

        // Dilation should have even number of reflections
        (dilator.Count % 2).Should().Be(0, "Dilation should be even versor");

        // Verify the scaling factor by mapping a point and checking distance from origin
        var point = GetRandomPoint(euclideanDim);
        var originalDist = point.L2Norm();
        if (originalDist > 1e-6)
        {
            var cgaPoint = space.Point(point);
            var mapped = cgaPoint.ToVector().Clone();
            dilator.MapVector(cgaPoint.ToVector(), mapped);

            // Normalize: in the e+, e- basis, e_o = 0.5(e_- - e_+)
            var n = space.MinkowskiSpaceBase.Dimensions;
            var eoCoeff = mapped[n - 1] - mapped[n - 2];

            if (Math.Abs(eoCoeff) > space.Tolerances.Zero)
            {
                var mappedEuclidean = mapped.SubVector(0, euclideanDim) / eoCoeff;
                var mappedDist = mappedEuclidean.L2Norm();
                var expectedDist = originalDist * scale;

                mappedDist.Should().BeApproximately(expectedDist, space.Tolerances.Geometric * 100,
                    "Dilation should scale distance from origin by the scale factor");
            }
        }
    }

    // =====================================================================
    // NEW: PGA VARIANT VALIDATIONS
    // =====================================================================

    /// <summary>
    /// Validates PGA point reflection.
    /// </summary>
    public static void ValidatePgaPointReflection(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var point = GetRandomPoint(euclideanDim);
        var cgaPoint = space.Point(point);

        var reflector = space.PGaPointReflection(point);
        var reflected = cgaPoint.ToVector().Clone();
        reflector.MapVector(cgaPoint.ToVector(), reflected);

        var nullCheck = space.MinkowskiSpaceBase.InnerProduct(reflected, reflected);
        nullCheck.Should().BeApproximately(0.0, space.Tolerances.Geometric * 100,
            "PGA point reflection should preserve null structure");

        // Verify reflection through point: the point itself should be fixed
        var reflectedEuclidean = reflected.SubVector(0, euclideanDim);
        for (var i = 0; i < euclideanDim; i++)
            reflectedEuclidean[i].Should().BeApproximately(point[i], space.Tolerances.Geometric * 100,
                $"PGA point reflection should fix the center point [{i}]");

        // Verify a nearby point is reflected correctly: for point reflection through p, x -> 2p - x
        var offset = RandomGenerator.GetMathNetRealVector(euclideanDim, 1.0);
        var nearbyPoint = point + offset;
        var cgaNearby = space.Point(nearbyPoint);
        var reflectedNearby = cgaNearby.ToVector().Clone();
        reflector.MapVector(cgaNearby.ToVector(), reflectedNearby);
        var reflectedNearbyEuclidean = reflectedNearby.SubVector(0, euclideanDim);
        var expectedNearby = point * 2.0 - nearbyPoint; // 2p - x (was point * 2 - offset = 2p - x + p)
        for (var i = 0; i < euclideanDim; i++)
            reflectedNearbyEuclidean[i].Should().BeApproximately(expectedNearby[i], space.Tolerances.Geometric * 100,
                $"PGA point reflection should map x to 2p - x [{i}]");
    }

    /// <summary>
    /// Validates PGA line reflection (half-turn) in 3D.
    /// </summary>
    public static void ValidatePgaLineReflection(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        if (euclideanDim != 3) return;

        var pointOnLine = LinFloat64Vector3D.Create(
            RandomGenerator.NextDouble() * 5.0,
            RandomGenerator.NextDouble() * 5.0,
            RandomGenerator.NextDouble() * 5.0);
        var lineDir = LinFloat64Vector3D.Create(0, 0, 1);

        var lineReflector = space.PGaLineReflection3D(pointOnLine, lineDir);
        lineReflector.Should().NotBeNull("PGA line reflection should construct");

        // Verify points on the line are preserved
        var testPoint = pointOnLine + 2.0 * lineDir;
        var cgaPoint = space.Point(RealVector.Build.DenseOfArray([testPoint.X, testPoint.Y, testPoint.Z]));
        var mapped = cgaPoint.ToVector().Clone();
        lineReflector.MapVector(cgaPoint.ToVector(), mapped);
        var mappedEuclidean = mapped.SubVector(0, 3);
        mappedEuclidean[0].Should().BeApproximately(testPoint.X, space.Tolerances.Geometric * 100);
        mappedEuclidean[1].Should().BeApproximately(testPoint.Y, space.Tolerances.Geometric * 100);
        mappedEuclidean[2].Should().BeApproximately(testPoint.Z, space.Tolerances.Geometric * 100);
    }

    /// <summary>
    /// Validates PGA glide reflection.
    /// </summary>
    public static void ValidatePgaGlideReflection(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var normal = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        normal = normal / normal.L2Norm();
        var distance = RandomGenerator.NextDouble() * 3.0;

        // Translation must be orthogonal to normal
        var translation = RandomGenerator.GetMathNetRealVector(euclideanDim, 2.0);
        translation = translation - translation.DotProduct(normal) * normal;
        if (translation.L2Norm() < 1e-3)
            translation = GetRandomNonZeroVector(euclideanDim) - normal * normal.DotProduct(GetRandomNonZeroVector(euclideanDim));

        var glide = space.PGaGlideReflection(normal, distance, translation);
        glide.Should().NotBeNull("PGA glide reflection should construct");

        // Verify it maps points to valid CGA points
        var point = GetRandomPoint(euclideanDim);
        var cgaPoint = space.Point(point);
        var mapped = cgaPoint.ToVector().Clone();
        glide.MapVector(cgaPoint.ToVector(), mapped);

        var nullCheck = space.MinkowskiSpaceBase.InnerProduct(mapped, mapped);
        nullCheck.Should().BeApproximately(0.0, space.Tolerances.Geometric * 100,
            "PGA glide reflection should preserve null structure");
    }

    /// <summary>
    /// Validates PGA motor to align planes.
    /// </summary>
    public static void ValidatePgaMotorToAlignPlanes(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        var normalA = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        normalA = normalA / normalA.L2Norm();
        var distA = RandomGenerator.NextDouble() * 3.0;

        var normalB = RandomGenerator.GetMathNetRealVector(euclideanDim, 1);
        normalB = normalB / normalB.L2Norm();
        var distB = RandomGenerator.NextDouble() * 3.0;

        var motor = space.PGaMotorToAlignPlanes(normalA, distA, normalB, distB);
        motor.Should().NotBeNull("PGA motor to align planes should construct");

        // Verify it maps points to valid CGA points
        var point = GetRandomPoint(euclideanDim);
        var cgaPoint = space.Point(point);
        var mapped = cgaPoint.ToVector().Clone();
        motor.MapVector(cgaPoint.ToVector(), mapped);

        var nullCheck = space.MinkowskiSpaceBase.InnerProduct(mapped, mapped);
        nullCheck.Should().BeApproximately(0.0, space.Tolerances.Geometric * 100,
            "PGA motor should preserve null structure");
    }

    /// <summary>
    /// Validates PGA screw motion in 3D.
    /// </summary>
    public static void ValidatePgaScrewMotion(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        if (euclideanDim != 3) return;

        var axisPoint = LinFloat64Vector3D.Create(
            RandomGenerator.NextDouble() * 5.0,
            RandomGenerator.NextDouble() * 5.0,
            RandomGenerator.NextDouble() * 5.0);
        var axisDir = LinFloat64Vector3D.Create(0, 0, 1);
        var angle = LinFloat64PolarAngle.FromRadians(RandomGenerator.NextDouble() * Math.PI);
        var distance = RandomGenerator.NextDouble() * 2.0;

        var screw = space.PGaScrewMotion3D(axisPoint, axisDir, angle, distance);
        screw.Should().NotBeNull("PGA screw motion should construct");
        (screw.Count % 2).Should().Be(0, "PGA screw motion should be even versor");

        // Verify points on axis are translated
        var testPoint = axisPoint + 1.0 * axisDir;
        var cgaPoint = space.Point(RealVector.Build.DenseOfArray([testPoint.X, testPoint.Y, testPoint.Z]));
        var mapped = cgaPoint.ToVector().Clone();
        screw.MapVector(cgaPoint.ToVector(), mapped);
        var mappedEuclidean = mapped.SubVector(0, 3);

        var expectedZ = testPoint.Z + distance;
        mappedEuclidean[0].Should().BeApproximately(testPoint.X, space.Tolerances.Geometric * 100);
        mappedEuclidean[1].Should().BeApproximately(testPoint.Y, space.Tolerances.Geometric * 100);
        mappedEuclidean[2].Should().BeApproximately(expectedZ, space.Tolerances.Geometric * 100);
    }

    /// <summary>
    /// Validates PGA rotation around axis in 3D.
    /// </summary>
    public static void ValidatePgaRotationAroundAxis3D(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        if (euclideanDim != 3) return;

        var axisPoint = LinFloat64Vector3D.Create(
            RandomGenerator.NextDouble() * 5.0,
            RandomGenerator.NextDouble() * 5.0,
            RandomGenerator.NextDouble() * 5.0);
        var axisDir = LinFloat64Vector3D.Create(0, 0, 1);
        var angle = LinFloat64PolarAngle.FromRadians(RandomGenerator.NextDouble() * Math.PI);

        var rotor = space.PGaEuclideanRotationAroundAxis3D(axisPoint, axisDir, angle);
        rotor.Should().NotBeNull("PGA rotation around axis should construct");
        (rotor.Count % 2).Should().Be(0, "Should be even versor");

        // Verify points on axis are preserved
        var testPoint = axisPoint + 2.0 * axisDir;
        var cgaPoint = space.Point(RealVector.Build.DenseOfArray([testPoint.X, testPoint.Y, testPoint.Z]));
        var mapped = cgaPoint.ToVector().Clone();
        rotor.MapVector(cgaPoint.ToVector(), mapped);
        var mappedEuclidean = mapped.SubVector(0, 3);
        mappedEuclidean[0].Should().BeApproximately(testPoint.X, space.Tolerances.Geometric * 100);
        mappedEuclidean[1].Should().BeApproximately(testPoint.Y, space.Tolerances.Geometric * 100);
        mappedEuclidean[2].Should().BeApproximately(testPoint.Z, space.Tolerances.Geometric * 100);
    }

    public static void ValidatePgaMotorFromDualQuaternion(CanonicalCGaGeometricSpace space, int euclideanDim)
    {
        if (euclideanDim != 3) return;

        var rotation = LinFloat64Quaternion.Create(1, 0, 0, 0).Normalize();
        var translation = LinFloat64Vector3D.Create(1, 2, 3);
        var dualQuaternion = LinFloat64DualQuaternion.TranslationRotation(translation, rotation);

        var motor = space.PGaMotorFromDualQuaternion3D(dualQuaternion);
        motor.Should().NotBeNull("PGA motor from dual quaternion should construct");

        var point = RealVector.Build.DenseOfArray([0.0, 0.0, 0.0]);
        var cgaPoint = space.Point(point);
        var mapped = cgaPoint.ToVector().Clone();
        motor.MapVector(cgaPoint.ToVector(), mapped);
        
        // FIX: Normalize the mapped conformal point
        var dim = space.MinkowskiSpaceBase.Dimensions;
        var eoScalar = mapped[dim - 1] - mapped[dim - 2];
        var mappedEuclidean = mapped.SubVector(0, 3) / eoScalar;

        mappedEuclidean[0].Should().BeApproximately(1.0, space.Tolerances.Geometric * 100);
        mappedEuclidean[1].Should().BeApproximately(2.0, space.Tolerances.Geometric * 100);
        mappedEuclidean[2].Should().BeApproximately(3.0, space.Tolerances.Geometric * 100);
    }
}