using FluentAssertions;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Random;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Geometry;

public static class CGaGeometricSpaceValidations
{
    private const int Iterations = 10;

    public static Random RandomGenerator { get; } = new Random(10);
    
    public static CanonicalCGaGeometricSpace GeometricSpace { get; private set; }

    public static int VSpaceDimensions => GeometricSpace.EuclideanSpaceBase.Dimensions;
    
    public static CanonicalQuadraticSpace MinkowskiSpaceBase => GeometricSpace.MinkowskiSpaceBase;
    
    public static EuclideanQuadraticSpace EuclideanSpaceBase => GeometricSpace.EuclideanSpaceBase;
    
    public static NumericalLinearAlgebraTolerances Tolerances => GeometricSpace.Tolerances;
    
    
    private static void InitSpaces(int n)
    {
        Console.WriteLine($"Validating {n} dimensions");

        var tolerances = NumericalLinearAlgebraTolerances.FromDimensions(n, 1e-9);
        var minkowskiSpace = CanonicalQuadraticSpace.Minkowski(n + 2, tolerances);
        var euclideanSpace = EuclideanQuadraticSpace.Euclidean(n, tolerances);

        GeometricSpace = CanonicalCGaGeometricSpace.Create(minkowskiSpace, euclideanSpace);
    }

    private static void ValidateHodgeDuals()
    {
        var n = VSpaceDimensions;

        for (var i = 0; i < Iterations; i++)
        {
            for (var k = 0; k <= VSpaceDimensions; k++)
            {
                var attitude1 = EuclideanSpaceBase.RandomSubspace(k, RandomGenerator, -5, 5);

                var normal1 = attitude1.GaDual();
                var attitude2 = normal1.GaUndual();

                var scale = attitude2.GetRelativeScale(attitude1);

                scale.Should().BeApproximately(1, Tolerances.Equivalence);

                var doubleHodgeScale = Math.Pow(-1, k * (n - k));
                attitude1.HodgeDual().HodgeDual().GetRelativeScale(attitude1)
                    .Should().BeApproximately(doubleHodgeScale, 1e-12);

                //Console.WriteLine($"{n}, {k} => {scale}");
            }
        }
    }

    private static void ValidateEuclideanNormals()
    {
        var n = VSpaceDimensions;

        for (var i = 0; i < Iterations; i++)
        {
            for (var k = 0; k <= VSpaceDimensions; k++)
            {
                var attitude1 = EuclideanSpaceBase.RandomSubspace(k, RandomGenerator, -5, 5);

                var normal1 = attitude1.GaDual();
                var attitude2 = normal1.GaUndual();

                var scale = attitude2.GetRelativeScale(attitude1);

                scale.Should().BeApproximately(1, Tolerances.Equivalence);

                var doubleGaDualScale = Math.Pow(-1, n * (n - 1) / 2d);
                attitude1.GaDual().GaDual().GetRelativeScale(attitude1)
                    .Should().BeApproximately(doubleGaDualScale, 1e-12);

                //scale = attitude1.GaDual().GaDual().GetRelativeScale(attitude1);
                //Console.WriteLine($"{n}, {k} => {scale}");
            }
        }
    }

    private static void ValidateIpnsPoints()
    {
        for (var i = 0; i < Iterations; i++)
        {
            var vgaP = RandomGenerator.GetMathNetRealVector(VSpaceDimensions) * 3;
            var w = RandomGenerator.GetFloat64(-3, 3);
            var cgaP = GeometricSpace.Point(vgaP, w);
            var components = GeometricSpace.DecodeIpnsTangent(cgaP);

            cgaP.Magnitude().Should().BeApproximately(0, Tolerances.Geometric);
            
            GeometricSpace.IsIpnsPointOrHyperSphere(cgaP).Should().BeTrue();

            w = w.Abs();
            var weight = GeometricSpace.DecodeIpnsTangentWeight(cgaP);
            weight.Should().BeApproximately(w, Tolerances.Equivalence);
            (components.GetWeight() - w).Should().BeApproximately(0, Tolerances.Equivalence);
            
            var center = GeometricSpace.DecodeIpnsTangentCenter(cgaP);
            (center - vgaP).L2Norm().Should().BeApproximately(0, Tolerances.Equivalence);
            (components.Center - vgaP).L2Norm().Should().BeApproximately(0, Tolerances.Equivalence);
            
            var attitude = GeometricSpace.DecodeIpnsTangentVGaAttitude(cgaP);
            attitude.SubspaceDimensions.Should().Be(VSpaceDimensions);
            components.GetVGaAttitude().SubspaceDimensions.Should().Be(VSpaceDimensions);
        }
    }

    private static void ValidateIpnsSpheres()
    {
        for (var i = 0; i < Iterations; i++)
        {
            var vgaP = RandomGenerator.GetMathNetRealVector(VSpaceDimensions) * 3;
            var w = RandomGenerator.GetFloat64(-3, 3);
            var radius2 = RandomGenerator.GetFloat64(-10, 10);
            var cgaP = GeometricSpace.IpnsHyperSphere(vgaP, radius2, w);
            var components = GeometricSpace.DecodeIpnsRound(cgaP);
            
            GeometricSpace.IsIpnsPointOrHyperSphere(cgaP).Should().BeTrue();

            w = w.Abs();
            var weight = GeometricSpace.DecodeIpnsRoundWeight(cgaP);
            weight.Should().BeApproximately(w, Tolerances.Equivalence);
            (components.GetWeight() - w).Should().BeApproximately(0, Tolerances.Equivalence);
            
            var squaredRadius = GeometricSpace.DecodeIpnsRoundSquaredRadius(cgaP);
            squaredRadius.Should().BeApproximately(radius2, Tolerances.Equivalence);
            components.SquaredRadius.Should().BeApproximately(radius2, Tolerances.Equivalence);
            
            var center = GeometricSpace.DecodeIpnsRoundCenter(cgaP);
            (center - vgaP).L2Norm().Should().BeApproximately(0, Tolerances.Equivalence);
            (components.Center - vgaP).L2Norm().Should().BeApproximately(0, Tolerances.Equivalence);
            
            var attitude = GeometricSpace.DecodeIpnsRoundVGaAttitude(cgaP);
            attitude.SubspaceDimensions.Should().Be(VSpaceDimensions);
            components.GetVGaAttitude().SubspaceDimensions.Should().Be(VSpaceDimensions);
        }
    }

    private static void ValidateEmbedEuclideanSubspace()
    {
        for (var i = 0; i < Iterations; i++)
        {
            for (var k = 1; k < VSpaceDimensions; k++)
            {
                var vgaE = EuclideanSpaceBase.RandomSubspace(k, RandomGenerator, -5, 5);
                var cgaE = GeometricSpace.EuclideanSubspace(vgaE);

                vgaE.ToGaText().Should().Be(cgaE.ToGaText());

                //Console.WriteLine(vgaE.ToGaText());
                //Console.WriteLine(cgaE.ToGaText());
                //Console.WriteLine("");
            }
        }
    }

    private static void ValidateOpnsIpnsBladeDuality()
    {
        var n = VSpaceDimensions;

        for (var i = 0; i < Iterations; i++)
        {
            for (var k = 0; k <= VSpaceDimensions; k++)
            {
                var center = RandomGenerator.GetMathNetRealVector(VSpaceDimensions) * 3;
                var weight = RandomGenerator.GetFloat64(-3, 3);
                var radiusSquared = RandomGenerator.GetFloat64(-10, 10);
                var attitude = EuclideanSpaceBase.RandomSubspace(k, RandomGenerator, 0.1, 10.1);
                
                var opnsDirection = GeometricSpace.OpnsDirection(attitude, weight);
                var opnsTangent = GeometricSpace.OpnsTangent(center, attitude, weight);
                var opnsFlat = GeometricSpace.OpnsFlat(center, attitude, weight);
                var opnsRound = GeometricSpace.OpnsRound(center, attitude, radiusSquared, weight);

                var ipnsDirection = GeometricSpace.IpnsDirection(attitude, weight);
                var ipnsTangent = GeometricSpace.IpnsTangent(center, attitude, weight);
                var ipnsFlat = GeometricSpace.IpnsFlat(center, attitude, weight);
                var ipnsRound = GeometricSpace.IpnsRound(center, attitude, radiusSquared, weight);

                opnsDirection.GaDual().IsSameSubspace(ipnsDirection).Should().BeTrue();
                ipnsDirection.GaUndual().IsSameSubspace(opnsDirection).Should().BeTrue();

                opnsTangent.GaDual().IsSameSubspace(ipnsTangent).Should().BeTrue();
                ipnsTangent.GaUndual().IsSameSubspace(opnsTangent).Should().BeTrue();

                opnsFlat.GaDual().IsSameSubspace(ipnsFlat).Should().BeTrue();
                ipnsFlat.GaUndual().IsSameSubspace(opnsFlat).Should().BeTrue();

                opnsRound.GaDual().IsSameSubspace(ipnsRound).Should().BeTrue();
                ipnsRound.GaUndual().IsSameSubspace(opnsRound).Should().BeTrue();

                //if (opnsRound.GaDual().IsSameSubspace(ipnsRound))
                //    Console.WriteLine($"{n}, {k} => +1");
                //else
                //    Console.WriteLine($"{n}, {k} => -1");

            }
        }
    }

    private static void ValidateOpnsIpnsBladeKinds()
    {
        var n = VSpaceDimensions;

        for (var i = 0; i < Iterations; i++)
        {
            for (var k = 0; k <= n; k++)
            {
                var center = RandomGenerator.GetMathNetRealVector(VSpaceDimensions) * 3;
                var radiusSquared = RandomGenerator.GetFloat64(-10, 10);
                var attitude = EuclideanSpaceBase.RandomSubspace(k, RandomGenerator, 0.1, 10.1);
                var weight = attitude.Magnitude();

                var opnsDirection = GeometricSpace.OpnsDirection(attitude, weight);
                var ipnsDirection = GeometricSpace.IpnsDirection(attitude, weight);
                var opnsFlat = GeometricSpace.OpnsFlat(center, attitude, weight);
                var ipnsFlat = GeometricSpace.IpnsFlat(center, attitude, weight);
                var opnsTangent = GeometricSpace.OpnsTangent(center, attitude, weight);
                var ipnsTangent = GeometricSpace.IpnsTangent(center, attitude, weight);
                var opnsRound = GeometricSpace.OpnsRound(center, attitude, radiusSquared, weight);
                var ipnsRound = GeometricSpace.IpnsRound(center, attitude, radiusSquared, weight);

                GeometricSpace.IsOpnsDirection(opnsDirection).Should().BeTrue();
                GeometricSpace.IsIpnsDirection(ipnsDirection).Should().BeTrue();
                GeometricSpace.IsDirection(opnsDirection).Should().BeTrue();
                GeometricSpace.IsDirection(ipnsDirection).Should().BeTrue();
                GeometricSpace.GetOpnsBladeKind(opnsDirection).Should().Be(CGaBladeKind.Direction);
                GeometricSpace.GetIpnsBladeKind(ipnsDirection).Should().Be(CGaBladeKind.Direction);
                GeometricSpace.GetBladeKind(opnsDirection).Should().Be(CGaBladeKind.Direction);
                GeometricSpace.GetBladeKind(ipnsDirection).Should().Be(CGaBladeKind.Direction);
                
                GeometricSpace.IsOpnsFlat(opnsFlat).Should().BeTrue();
                GeometricSpace.IsIpnsFlat(ipnsFlat).Should().BeTrue();
                GeometricSpace.IsFlat(opnsFlat).Should().BeTrue();
                GeometricSpace.IsFlat(ipnsFlat).Should().BeTrue();
                GeometricSpace.GetOpnsBladeKind(opnsFlat).Should().Be(CGaBladeKind.Flat);
                GeometricSpace.GetIpnsBladeKind(ipnsFlat).Should().Be(CGaBladeKind.Flat);
                GeometricSpace.GetBladeKind(opnsFlat).Should().Be(CGaBladeKind.Flat);
                GeometricSpace.GetBladeKind(ipnsFlat).Should().Be(CGaBladeKind.Flat);
                
                GeometricSpace.IsOpnsTangent(opnsTangent).Should().BeTrue();
                GeometricSpace.IsIpnsTangent(ipnsTangent).Should().BeTrue();
                GeometricSpace.IsTangent(opnsTangent).Should().BeTrue();
                GeometricSpace.IsTangent(ipnsTangent).Should().BeTrue();
                GeometricSpace.GetOpnsBladeKind(opnsTangent).Should().Be(CGaBladeKind.Tangent);
                GeometricSpace.GetIpnsBladeKind(ipnsTangent).Should().Be(CGaBladeKind.Tangent);
                GeometricSpace.GetBladeKind(opnsTangent).Should().Be(CGaBladeKind.Tangent);
                GeometricSpace.GetBladeKind(ipnsTangent).Should().Be(CGaBladeKind.Tangent);

                GeometricSpace.IsOpnsRound(opnsRound).Should().BeTrue();
                GeometricSpace.IsIpnsRound(ipnsRound).Should().BeTrue();
                GeometricSpace.IsRound(opnsRound).Should().BeTrue();
                GeometricSpace.IsRound(ipnsRound).Should().BeTrue();
                GeometricSpace.GetOpnsBladeKind(opnsRound).Should().Be(CGaBladeKind.Round);
                GeometricSpace.GetIpnsBladeKind(ipnsRound).Should().Be(CGaBladeKind.Round);
                GeometricSpace.GetBladeKind(opnsRound).Should().Be(CGaBladeKind.Round);
                GeometricSpace.GetBladeKind(ipnsRound).Should().Be(CGaBladeKind.Round);

                if (!GeometricSpace.IsOpnsRound(opnsRound))
                {
                    //Console.WriteLine($"{n}, {k} => -1");
                    
                    var ei = GeometricSpace.Ei();

                    Console.WriteLine(opnsRound.MagnitudeSquared());
                    Console.WriteLine(ei.GaOp(opnsRound).ToCGaEpnText());
                    Console.WriteLine(ei.GaLcp(opnsRound).ToCGaEpnText());

                    false.Should().BeTrue();
                }
                //else Console.WriteLine($"{n}, {k} => 1");
            }
        }
    }
    
    private static void ValidateOpnsIpnsDecoding()
    {
        var n = VSpaceDimensions;

        for (var i = 0; i < Iterations; i++)
        {
            for (var k = 0; k <= VSpaceDimensions; k++)
            {
                var center = RandomGenerator.GetMathNetRealVector(VSpaceDimensions) * 3;
                var weight = RandomGenerator.GetFloat64(-3, 3);
                var radiusSquared = RandomGenerator.GetFloat64(-10, 10);
                var attitude = EuclideanSpaceBase.RandomSubspace(k, RandomGenerator, 0.1, 10.1);

                var attitudeMagnitude = attitude.Magnitude();
                attitude = attitude.Divide(attitudeMagnitude);
                weight *= attitudeMagnitude;

                var opnsDirection = GeometricSpace.OpnsDirection(attitude, weight);
                var ipnsDirection = GeometricSpace.IpnsDirection(attitude, weight);
                var opnsFlat = GeometricSpace.OpnsFlat(center, attitude, weight);
                var ipnsFlat = GeometricSpace.IpnsFlat(center, attitude, weight);
                var opnsTangent = GeometricSpace.OpnsTangent(center, attitude, weight);
                var ipnsTangent = GeometricSpace.IpnsTangent(center, attitude, weight);
                var opnsRound = GeometricSpace.OpnsRound(center, attitude, radiusSquared, weight);
                var ipnsRound = GeometricSpace.IpnsRound(center, attitude, radiusSquared, weight);

                var opnsDirectionComponents = GeometricSpace.DecodeOpnsDirection(opnsDirection);
                var ipnsDirectionComponents = GeometricSpace.DecodeIpnsDirection(ipnsDirection);
                var opnsFlatComponents = GeometricSpace.DecodeOpnsFlat(opnsFlat);
                var ipnsFlatComponents = GeometricSpace.DecodeIpnsFlat(ipnsFlat);
                var opnsRoundComponents = GeometricSpace.DecodeOpnsRound(opnsRound);
                var ipnsRoundComponents = GeometricSpace.DecodeIpnsRound(ipnsRound);
                var opnsTangentComponents = GeometricSpace.DecodeOpnsTangent(opnsTangent);
                var ipnsTangentComponents = GeometricSpace.DecodeIpnsTangent(ipnsTangent);

                opnsDirectionComponents.IsSameAs(ipnsDirectionComponents, 1e-9).Should().BeTrue();
                opnsFlatComponents.IsSameAs(ipnsFlatComponents, 1e-9).Should().BeTrue();
                opnsTangentComponents.IsSameAs(ipnsTangentComponents, 1e-9).Should().BeTrue();
                opnsRoundComponents.IsSameAs(ipnsRoundComponents, 1e-9).Should().BeTrue();

                GeometricSpace.IsDirection(opnsDirection).Should().BeTrue();
                GeometricSpace.IsFlat(opnsFlat).Should().BeTrue();
                GeometricSpace.IsTangent(opnsTangent).Should().BeTrue();
                GeometricSpace.IsRound(opnsRound).Should().BeTrue();
                
                GeometricSpace.IsDirection(ipnsDirection).Should().BeTrue();
                GeometricSpace.IsFlat(ipnsFlat).Should().BeTrue();
                GeometricSpace.IsTangent(ipnsTangent).Should().BeTrue();
                GeometricSpace.IsRound(ipnsRound).Should().BeTrue();

                GeometricSpace.IsOpnsDirection(opnsDirection).Should().BeTrue();
                GeometricSpace.IsOpnsFlat(opnsFlat).Should().BeTrue();
                GeometricSpace.IsOpnsTangent(opnsTangent).Should().BeTrue();
                GeometricSpace.IsOpnsRound(opnsRound).Should().BeTrue();

                GeometricSpace.IsIpnsDirection(ipnsDirection).Should().BeTrue();
                GeometricSpace.IsIpnsFlat(ipnsFlat).Should().BeTrue();
                GeometricSpace.IsIpnsTangent(ipnsTangent).Should().BeTrue();
                GeometricSpace.IsIpnsRound(ipnsRound).Should().BeTrue();

                //if (!center.Subtract(opnsRoundComponents.Center).L2Norm().IsNearZero() || !center.Subtract(ipnsRoundComponents.Center).L2Norm().IsNearZero())
                //if (!radiusSquared.IsNearEqual(opnsRoundComponents.SquaredRadius))
                //if (!attitude.Times(weight).IsSameSubspace(ipnsRoundComponents.GetVGaAttitude()))
                //if (!opnsRoundComponents.IsSameAs(ipnsRoundComponents))
                //if (!opnsRoundComponents.IsSameAs(ipnsRoundComponents, 1e-9))
                //{
                //    Console.WriteLine($"{n}, {k} => -1");

                //    var dict1 = opnsRoundComponents.GetOpnsRoundBlade().GetGaBasisScalarDictionary();
                //    var dict2 = ipnsRoundComponents.GetOpnsRoundBlade().GetGaBasisScalarDictionary();

                //    var diff = dict1.SubtractTerms(dict2);

                //    Console.WriteLine(opnsRoundComponents.GetOpnsRoundBlade().ToCGaEoiText());
                //    Console.WriteLine();

                //    Console.WriteLine(ipnsRoundComponents.GetOpnsRoundBlade().ToCGaEoiText());
                //    Console.WriteLine();

                //    Console.WriteLine(opnsRoundComponents.ToString());
                //    Console.WriteLine();

                //    Console.WriteLine(ipnsRoundComponents.ToString());
                //    Console.WriteLine();

                //    false.Should().BeTrue();
                //}
                //else Console.WriteLine($"{n}, {k} => 1");
            }
        }
    }

    private static void ValidateOpnsIpnsComponentsDecoding()
    {
        var n = VSpaceDimensions;

        for (var i = 0; i < Iterations; i++)
        {
            for (var k = 0; k <= VSpaceDimensions; k++)
            {
                var center = RandomGenerator.GetMathNetRealVector(VSpaceDimensions) * 3;
                var radiusSquared = RandomGenerator.GetFloat64(-10, 10);
                var vgaAttitude = EuclideanSpaceBase.RandomSubspace(k, RandomGenerator, -5, 5);
                var cgaAttitude = GeometricSpace.EuclideanSubspace(vgaAttitude);
                var vgaNormal = vgaAttitude.GaDual();
                var cgaNormal = GeometricSpace.EuclideanSubspace(vgaNormal);
                var weight = vgaAttitude.Magnitude();

                var opnsDirection = GeometricSpace.OpnsDirection(vgaAttitude);
                var ipnsDirection = GeometricSpace.IpnsDirection(vgaAttitude);
                var opnsFlat = GeometricSpace.OpnsFlat(center, vgaAttitude);
                var ipnsFlat = GeometricSpace.IpnsFlat(center, vgaAttitude);
                var opnsTangent = GeometricSpace.OpnsTangent(center, vgaAttitude);
                var ipnsTangent = GeometricSpace.IpnsTangent(center, vgaAttitude);
                var opnsRound = GeometricSpace.OpnsRound(center, vgaAttitude, radiusSquared);
                var ipnsRound = GeometricSpace.IpnsRound(center, vgaAttitude, radiusSquared);

                var opnsDirectionComponents = GeometricSpace.DecodeOpnsDirection(opnsDirection);
                var ipnsDirectionComponents = GeometricSpace.DecodeIpnsDirection(ipnsDirection);
                var opnsFlatComponents = GeometricSpace.DecodeOpnsFlat(opnsFlat);
                var ipnsFlatComponents = GeometricSpace.DecodeIpnsFlat(ipnsFlat);
                var opnsTangentComponents = GeometricSpace.DecodeOpnsTangent(opnsTangent);
                var ipnsTangentComponents = GeometricSpace.DecodeIpnsTangent(ipnsTangent);
                var opnsRoundComponents = GeometricSpace.DecodeOpnsRound(opnsRound);
                var ipnsRoundComponents = GeometricSpace.DecodeIpnsRound(ipnsRound);

                opnsDirectionComponents.IsSameAs(ipnsDirectionComponents, 1e-9).Should().BeTrue();
                opnsFlatComponents.IsSameAs(ipnsFlatComponents, 1e-9).Should().BeTrue();
                opnsTangentComponents.IsSameAs(ipnsTangentComponents, 1e-9).Should().BeTrue();
                opnsRoundComponents.IsSameAs(ipnsRoundComponents, 1e-9).Should().BeTrue();

                // Validate attitudes and normals
                opnsDirectionComponents.GetVGaAttitude().IsSameSubspace(vgaAttitude).Should().BeTrue();
                ipnsDirectionComponents.GetVGaAttitude().IsSameSubspace(vgaAttitude).Should().BeTrue();
                opnsDirectionComponents.GetVGaNormal().IsSameSubspace(vgaNormal).Should().BeTrue();
                ipnsDirectionComponents.GetVGaNormal().IsSameSubspace(vgaNormal).Should().BeTrue();
                opnsDirectionComponents.GetCGaAttitude().IsSameSubspace(cgaAttitude).Should().BeTrue();
                ipnsDirectionComponents.GetCGaAttitude().IsSameSubspace(cgaAttitude).Should().BeTrue();
                opnsDirectionComponents.GetCGaNormal().IsSameSubspace(cgaNormal).Should().BeTrue();
                ipnsDirectionComponents.GetCGaNormal().IsSameSubspace(cgaNormal).Should().BeTrue();

                GeometricSpace.DecodeOpnsDirectionVGaAttitude(opnsDirection).IsSameSubspace(vgaAttitude).Should().BeTrue();
                GeometricSpace.DecodeIpnsDirectionVGaAttitude(ipnsDirection).IsSameSubspace(vgaAttitude).Should().BeTrue();
                GeometricSpace.DecodeOpnsDirectionVGaNormal(opnsDirection).IsSameSubspace(vgaNormal).Should().BeTrue();
                GeometricSpace.DecodeIpnsDirectionVGaNormal(ipnsDirection).IsSameSubspace(vgaNormal).Should().BeTrue();
                GeometricSpace.DecodeOpnsDirectionCGaAttitude(opnsDirection).IsSameSubspace(cgaAttitude).Should().BeTrue();
                GeometricSpace.DecodeIpnsDirectionCGaAttitude(ipnsDirection).IsSameSubspace(cgaAttitude).Should().BeTrue();
                GeometricSpace.DecodeOpnsDirectionCGaNormal(opnsDirection).IsSameSubspace(cgaNormal).Should().BeTrue();
                GeometricSpace.DecodeIpnsDirectionCGaNormal(ipnsDirection).IsSameSubspace(cgaNormal).Should().BeTrue();

                opnsFlatComponents.GetVGaAttitude().IsSameSubspace(vgaAttitude).Should().BeTrue();
                ipnsFlatComponents.GetVGaAttitude().IsSameSubspace(vgaAttitude).Should().BeTrue();
                opnsFlatComponents.GetVGaNormal().IsSameSubspace(vgaNormal).Should().BeTrue();
                ipnsFlatComponents.GetVGaNormal().IsSameSubspace(vgaNormal).Should().BeTrue();
                opnsFlatComponents.GetCGaAttitude().IsSameSubspace(cgaAttitude).Should().BeTrue();
                ipnsFlatComponents.GetCGaAttitude().IsSameSubspace(cgaAttitude).Should().BeTrue();
                opnsFlatComponents.GetCGaNormal().IsSameSubspace(cgaNormal).Should().BeTrue();
                ipnsFlatComponents.GetCGaNormal().IsSameSubspace(cgaNormal).Should().BeTrue();

                GeometricSpace.DecodeOpnsFlatVGaAttitude(opnsFlat).IsSameSubspace(vgaAttitude).Should().BeTrue();
                GeometricSpace.DecodeIpnsFlatVGaAttitude(ipnsFlat).IsSameSubspace(vgaAttitude).Should().BeTrue();
                GeometricSpace.DecodeOpnsFlatVGaNormal(opnsFlat).IsSameSubspace(vgaNormal).Should().BeTrue();
                GeometricSpace.DecodeIpnsFlatVGaNormal(ipnsFlat).IsSameSubspace(vgaNormal).Should().BeTrue();
                GeometricSpace.DecodeOpnsFlatCGaAttitude(opnsFlat).IsSameSubspace(cgaAttitude).Should().BeTrue();
                GeometricSpace.DecodeIpnsFlatCGaAttitude(ipnsFlat).IsSameSubspace(cgaAttitude).Should().BeTrue();
                GeometricSpace.DecodeOpnsFlatCGaNormal(opnsFlat).IsSameSubspace(cgaNormal).Should().BeTrue();
                GeometricSpace.DecodeIpnsFlatCGaNormal(ipnsFlat).IsSameSubspace(cgaNormal).Should().BeTrue();

                opnsTangentComponents.GetVGaAttitude().IsSameSubspace(vgaAttitude).Should().BeTrue();
                ipnsTangentComponents.GetVGaAttitude().IsSameSubspace(vgaAttitude).Should().BeTrue();
                opnsTangentComponents.GetVGaNormal().IsSameSubspace(vgaNormal).Should().BeTrue();
                ipnsTangentComponents.GetVGaNormal().IsSameSubspace(vgaNormal).Should().BeTrue();
                opnsTangentComponents.GetCGaAttitude().IsSameSubspace(cgaAttitude).Should().BeTrue();
                ipnsTangentComponents.GetCGaAttitude().IsSameSubspace(cgaAttitude).Should().BeTrue();
                opnsTangentComponents.GetCGaNormal().IsSameSubspace(cgaNormal).Should().BeTrue();
                ipnsTangentComponents.GetCGaNormal().IsSameSubspace(cgaNormal).Should().BeTrue();

                GeometricSpace.DecodeOpnsTangentVGaAttitude(opnsTangent).IsSameSubspace(vgaAttitude).Should().BeTrue();
                GeometricSpace.DecodeIpnsTangentVGaAttitude(ipnsTangent).IsSameSubspace(vgaAttitude).Should().BeTrue();
                GeometricSpace.DecodeOpnsTangentVGaNormal(opnsTangent).IsSameSubspace(vgaNormal).Should().BeTrue();
                GeometricSpace.DecodeIpnsTangentVGaNormal(ipnsTangent).IsSameSubspace(vgaNormal).Should().BeTrue();
                GeometricSpace.DecodeOpnsTangentCGaAttitude(opnsTangent).IsSameSubspace(cgaAttitude).Should().BeTrue();
                GeometricSpace.DecodeIpnsTangentCGaAttitude(ipnsTangent).IsSameSubspace(cgaAttitude).Should().BeTrue();
                GeometricSpace.DecodeOpnsTangentCGaNormal(opnsTangent).IsSameSubspace(cgaNormal).Should().BeTrue();
                GeometricSpace.DecodeIpnsTangentCGaNormal(ipnsTangent).IsSameSubspace(cgaNormal).Should().BeTrue();

                opnsRoundComponents.GetVGaAttitude().IsSameSubspace(vgaAttitude).Should().BeTrue();
                ipnsRoundComponents.GetVGaAttitude().IsSameSubspace(vgaAttitude).Should().BeTrue();
                opnsRoundComponents.GetVGaNormal().IsSameSubspace(vgaNormal).Should().BeTrue();
                ipnsRoundComponents.GetVGaNormal().IsSameSubspace(vgaNormal).Should().BeTrue();
                opnsRoundComponents.GetCGaAttitude().IsSameSubspace(cgaAttitude).Should().BeTrue();
                ipnsRoundComponents.GetCGaAttitude().IsSameSubspace(cgaAttitude).Should().BeTrue();
                opnsRoundComponents.GetCGaNormal().IsSameSubspace(cgaNormal).Should().BeTrue();
                ipnsRoundComponents.GetCGaNormal().IsSameSubspace(cgaNormal).Should().BeTrue();

                GeometricSpace.DecodeOpnsRoundVGaAttitude(opnsRound).IsSameSubspace(vgaAttitude).Should().BeTrue();
                GeometricSpace.DecodeIpnsRoundVGaAttitude(ipnsRound).IsSameSubspace(vgaAttitude).Should().BeTrue();
                GeometricSpace.DecodeOpnsRoundVGaNormal(opnsRound).IsSameSubspace(vgaNormal).Should().BeTrue();
                GeometricSpace.DecodeIpnsRoundVGaNormal(ipnsRound).IsSameSubspace(vgaNormal).Should().BeTrue();
                GeometricSpace.DecodeOpnsRoundCGaAttitude(opnsRound).IsSameSubspace(cgaAttitude).Should().BeTrue();
                GeometricSpace.DecodeIpnsRoundCGaAttitude(ipnsRound).IsSameSubspace(cgaAttitude).Should().BeTrue();
                GeometricSpace.DecodeOpnsRoundCGaNormal(opnsRound).IsSameSubspace(cgaNormal).Should().BeTrue();
                GeometricSpace.DecodeIpnsRoundCGaNormal(ipnsRound).IsSameSubspace(cgaNormal).Should().BeTrue();

                // Validate weights
                GeometricSpace.DecodeOpnsDirectionWeight(opnsDirection).IsNearEqual(weight).Should().BeTrue();
                GeometricSpace.DecodeIpnsDirectionWeight(ipnsDirection).IsNearEqual(weight).Should().BeTrue();
                GeometricSpace.DecodeOpnsFlatWeight(opnsFlat).IsNearEqual(weight).Should().BeTrue();
                GeometricSpace.DecodeIpnsFlatWeight(ipnsFlat).IsNearEqual(weight).Should().BeTrue();
                GeometricSpace.DecodeOpnsTangentWeight(opnsTangent).IsNearEqual(weight).Should().BeTrue();
                GeometricSpace.DecodeIpnsTangentWeight(ipnsTangent).IsNearEqual(weight).Should().BeTrue();
                GeometricSpace.DecodeOpnsRoundWeight(opnsRound).IsNearEqual(weight).Should().BeTrue();
                GeometricSpace.DecodeIpnsRoundWeight(ipnsRound).IsNearEqual(weight).Should().BeTrue();

                // Validate points on flats
                GeometricSpace.OpnsFlatContainsPoint(opnsFlat, GeometricSpace.DecodeOpnsFlatCenter(opnsFlat)).Should().BeTrue();
                GeometricSpace.IpnsFlatContainsPoint(ipnsFlat, GeometricSpace.DecodeIpnsFlatCenter(ipnsFlat)).Should().BeTrue();
                GeometricSpace.OpnsFlatDistanceToPoint(opnsFlat, center).Should().BeApproximately(0, 1e-10);
                GeometricSpace.IpnsFlatDistanceToPoint(ipnsFlat, center).Should().BeApproximately(0, 1e-10);

                // Validate centers
                GeometricSpace.DecodeOpnsTangentCenter(opnsTangent).IsNearEqual(center, 1e-10).Should().BeTrue();
                GeometricSpace.DecodeIpnsTangentCenter(ipnsTangent).IsNearEqual(center, 1e-10).Should().BeTrue();
                GeometricSpace.DecodeOpnsRoundCenter(opnsRound).IsNearEqual(center, 1e-10).Should().BeTrue();
                GeometricSpace.DecodeIpnsRoundCenter(ipnsRound).IsNearEqual(center, 1e-10).Should().BeTrue();
                GeometricSpace.DecodeOpnsRoundCenterAndSquaredRadius(opnsRound).Center.IsNearEqual(center, 1e-10).Should().BeTrue();
                GeometricSpace.DecodeIpnsRoundCenterAndSquaredRadius(ipnsRound).Center.IsNearEqual(center, 1e-10).Should().BeTrue();

                // Validate squared radius
                GeometricSpace.DecodeOpnsRoundSquaredRadius(opnsRound).IsNearEqual(radiusSquared, 1e-10).Should().BeTrue();
                GeometricSpace.DecodeIpnsRoundSquaredRadius(ipnsRound).IsNearEqual(radiusSquared, 1e-10).Should().BeTrue();
                GeometricSpace.DecodeOpnsRoundCenterAndSquaredRadius(opnsRound).SquaredRadius.IsNearEqual(radiusSquared, 1e-10).Should().BeTrue();
                GeometricSpace.DecodeIpnsRoundCenterAndSquaredRadius(ipnsRound).SquaredRadius.IsNearEqual(radiusSquared, 1e-10).Should().BeTrue();

                //if (!Decoder.DecodeIpnsTangentVGaAttitude(ipnsTangent).IsSameSubspace(vgaAttitude))
                //{
                //    Console.WriteLine($"{n:00}, {k:00} => -1");

                //    //Console.WriteLine("   True Value: " + vgaAttitude.ToString());
                //    //Console.WriteLine();

                //    //var vgaAttitude2 = Decoder.DecodeIpnsDirectionVGaAttitude(ipnsDirection);
                //    //Console.WriteLine("Decoded Value: " + vgaAttitude2.ToString());
                //    //Console.WriteLine();

                //    //false.Should().BeTrue();
                //}
                //else Console.WriteLine($"{n:00}, {k:00} => 1");
            }
        }
    }

    private static void ValidateOpnsIpnsHyperSphereComponentsDecoding()
    {
        var n = VSpaceDimensions;

        for (var i = 0; i < Iterations; i++)
        {
            var center = RandomGenerator.GetMathNetRealVector(VSpaceDimensions) * 3;
            var radiusSquared = RandomGenerator.GetFloat64(-10, 10);
            var vgaAttitude = EuclideanSpaceBase.RandomSubspace(n, RandomGenerator, -5, 5);
            var cgaAttitude = GeometricSpace.EuclideanSubspace(vgaAttitude);
            var vgaNormal = vgaAttitude.GaDual();
            var cgaNormal = GeometricSpace.EuclideanSubspace(vgaNormal);
            var weight = vgaAttitude.Magnitude();

            //var opnsRound = MinkowskiSpace.CGaOpnsRound(center, vgaAttitude, radiusSquared);
            //var ipnsRound = MinkowskiSpace.CGaIpnsRound(center, vgaAttitude, radiusSquared);
            var ipnsRound = GeometricSpace.IpnsHyperSphere(center, radiusSquared, vgaAttitude.Weight);
            var opnsRound = ipnsRound.GaUndual();

            //var sign = vgaAttitude.Weight / vgaNormal.Weight;
            //Console.WriteLine($"{n:00} => {sign}");
            //Console.WriteLine(vgaAttitude.Weight);
            //Console.WriteLine(vgaNormal.Weight);
            ////Console.WriteLine(ipnsRound2.ToCGaEoiText());
            //Console.WriteLine();

            //opnsRound.IsSameSubspace(opnsRound2).Should().BeTrue();
            //ipnsRound.IsSameSubspace(ipnsRound2).Should().BeTrue();

            var opnsRoundComponents = GeometricSpace.DecodeOpnsHyperSphere(opnsRound);
            var ipnsRoundComponents = GeometricSpace.DecodeIpnsHyperSphere(ipnsRound);

            opnsRoundComponents.IsSameAs(ipnsRoundComponents, 1e-9).Should().BeTrue();

            // Validate attitudes and normals
            GeometricSpace.DecodeOpnsHyperSphereVGaAttitude(opnsRound).IsSameSubspace(vgaAttitude).Should().BeTrue();
            GeometricSpace.DecodeIpnsHyperSphereVGaAttitude(ipnsRound).IsSameSubspace(vgaAttitude).Should().BeTrue();
            GeometricSpace.DecodeOpnsHyperSphereVGaNormal(opnsRound).IsSameSubspace(vgaNormal).Should().BeTrue();
            GeometricSpace.DecodeIpnsHyperSphereVGaNormal(ipnsRound).IsSameSubspace(vgaNormal).Should().BeTrue();
            GeometricSpace.DecodeOpnsHyperSphereCGaAttitude(opnsRound).IsSameSubspace(cgaAttitude).Should().BeTrue();
            GeometricSpace.DecodeIpnsHyperSphereCGaAttitude(ipnsRound).IsSameSubspace(cgaAttitude).Should().BeTrue();
            GeometricSpace.DecodeOpnsHyperSphereCGaNormal(opnsRound).IsSameSubspace(cgaNormal).Should().BeTrue();
            GeometricSpace.DecodeIpnsHyperSphereCGaNormal(ipnsRound).IsSameSubspace(cgaNormal).Should().BeTrue();

            // Validate weights
            GeometricSpace.DecodeOpnsHyperSphereWeight(opnsRound).IsNearEqual(weight).Should().BeTrue();
            GeometricSpace.DecodeIpnsHyperSphereWeight(ipnsRound).IsNearEqual(weight).Should().BeTrue();

            // Validate centers
            GeometricSpace.DecodeOpnsHyperSphereCenter(opnsRound).IsNearEqual(center, 1e-10).Should().BeTrue();
            GeometricSpace.DecodeIpnsHyperSphereCenter(ipnsRound).IsNearEqual(center, 1e-10).Should().BeTrue();
            GeometricSpace.DecodeOpnsHyperSphereCenterAndSquaredRadius(opnsRound).Center.IsNearEqual(center, 1e-10).Should().BeTrue();
            GeometricSpace.DecodeIpnsHyperSphereCenterAndSquaredRadius(ipnsRound).Center.IsNearEqual(center, 1e-10).Should().BeTrue();

            // Validate squared radius
            GeometricSpace.DecodeOpnsHyperSphereSquaredRadius(opnsRound).IsNearEqual(radiusSquared, 1e-10).Should().BeTrue();
            GeometricSpace.DecodeIpnsHyperSphereSquaredRadius(ipnsRound).IsNearEqual(radiusSquared, 1e-10).Should().BeTrue();
            GeometricSpace.DecodeOpnsHyperSphereCenterAndSquaredRadius(opnsRound).SquaredRadius.IsNearEqual(radiusSquared, 1e-10).Should().BeTrue();
            GeometricSpace.DecodeIpnsHyperSphereCenterAndSquaredRadius(ipnsRound).SquaredRadius.IsNearEqual(radiusSquared, 1e-10).Should().BeTrue();

            //if (!ipnsRound.IsSameSubspace(ipnsRound2))
            //{
            //    Console.WriteLine($"{n:00} => -1");

            //    Console.WriteLine("   True Attitude: " + ipnsRound.ToGaText());
            //    Console.WriteLine();

            //    //var decoded = Decoder.DecodeOpnsHyperSphereVGaNormal(opnsRound);
            //    Console.WriteLine("Decoded Attitude: " + ipnsRound2.ToGaText());
            //    Console.WriteLine();

            //    //false.Should().BeTrue();
            //}
            //else Console.WriteLine($"{n:00} => 1");
        }
    }

    private static void ValidateOpnsIpnsBladeConversion()
    {
        var n = VSpaceDimensions;

        for (var i = 0; i < Iterations; i++)
        {
            for (var k = 1; k <= VSpaceDimensions; k++)
            {
                var center = RandomGenerator.GetMathNetRealVector(VSpaceDimensions) * 3;
                var radiusSquared = RandomGenerator.GetFloat64(-10, 10);
                var vgaAttitude = EuclideanSpaceBase.RandomSubspace(k, RandomGenerator, -5, 5);
                //var cgaAttitude = MinkowskiSpace.CGaEmbedEuclideanSubspace(vgaAttitude);
                //var vgaNormal = vgaAttitude.GaDual();
                //var cgaNormal = MinkowskiSpace.CGaEmbedEuclideanSubspace(vgaNormal);
                //var weight = vgaAttitude.Magnitude();

                var opnsDirection = GeometricSpace.OpnsDirection(vgaAttitude);
                var ipnsDirection = GeometricSpace.IpnsDirection(vgaAttitude);
                var opnsFlat = GeometricSpace.OpnsFlat(center, vgaAttitude);
                var ipnsFlat = GeometricSpace.IpnsFlat(center, vgaAttitude);
                var opnsTangent = GeometricSpace.OpnsTangent(center, vgaAttitude);
                var ipnsTangent = GeometricSpace.IpnsTangent(center, vgaAttitude);
                var opnsRound = GeometricSpace.OpnsRound(center, vgaAttitude, radiusSquared);
                var ipnsRound = GeometricSpace.IpnsRound(center, vgaAttitude, radiusSquared);

                GeometricSpace.DecodeOpnsDirection(opnsDirection).GetOpnsDirectionBlade().IsSameSubspace(opnsDirection).Should().BeTrue();
                GeometricSpace.DecodeOpnsDirection(opnsDirection).GetIpnsDirectionBlade().IsSameSubspace(ipnsDirection).Should().BeTrue();
                GeometricSpace.DecodeIpnsDirection(ipnsDirection).GetOpnsDirectionBlade().IsSameSubspace(opnsDirection).Should().BeTrue();
                GeometricSpace.DecodeIpnsDirection(ipnsDirection).GetIpnsDirectionBlade().IsSameSubspace(ipnsDirection).Should().BeTrue();

                GeometricSpace.DecodeOpnsFlat(opnsFlat).GetOpnsFlatBlade().IsSameSubspace(opnsFlat).Should().BeTrue();
                GeometricSpace.DecodeOpnsFlat(opnsFlat).GetIpnsFlatBlade().IsSameSubspace(ipnsFlat).Should().BeTrue();
                GeometricSpace.DecodeIpnsFlat(ipnsFlat).GetOpnsFlatBlade().IsSameSubspace(opnsFlat).Should().BeTrue();
                GeometricSpace.DecodeIpnsFlat(ipnsFlat).GetIpnsFlatBlade().IsSameSubspace(ipnsFlat).Should().BeTrue();

                GeometricSpace.DecodeOpnsTangent(opnsTangent).GetOpnsTangentBlade().IsSameSubspace(opnsTangent).Should().BeTrue();
                GeometricSpace.DecodeOpnsTangent(opnsTangent).GetIpnsTangentBlade().IsSameSubspace(ipnsTangent).Should().BeTrue();
                GeometricSpace.DecodeIpnsTangent(ipnsTangent).GetOpnsTangentBlade().IsSameSubspace(opnsTangent).Should().BeTrue();
                GeometricSpace.DecodeIpnsTangent(ipnsTangent).GetIpnsTangentBlade().IsSameSubspace(ipnsTangent).Should().BeTrue();

                GeometricSpace.DecodeOpnsRound(opnsRound).GetOpnsRoundBlade().IsSameSubspace(opnsRound).Should().BeTrue();
                GeometricSpace.DecodeOpnsRound(opnsRound).GetIpnsRoundBlade().IsSameSubspace(ipnsRound).Should().BeTrue();
                GeometricSpace.DecodeIpnsRound(ipnsRound).GetOpnsRoundBlade().IsSameSubspace(opnsRound).Should().BeTrue();
                GeometricSpace.DecodeIpnsRound(ipnsRound).GetIpnsRoundBlade().IsSameSubspace(ipnsRound).Should().BeTrue();

                GeometricSpace.OpnsDirectionToFlat(opnsDirection, center).IsSameSubspace(opnsFlat).Should().BeTrue();
                GeometricSpace.IpnsDirectionToFlat(ipnsDirection, center).IsSameSubspace(ipnsFlat).Should().BeTrue();
                GeometricSpace.OpnsDirectionToTangent(opnsDirection, center).IsSameSubspace(opnsTangent).Should().BeTrue();
                GeometricSpace.IpnsDirectionToTangent(ipnsDirection, center).IsSameSubspace(ipnsTangent).Should().BeTrue();
                GeometricSpace.OpnsDirectionToRound(opnsDirection, center, radiusSquared).IsSameSubspace(opnsRound).Should().BeTrue();
                GeometricSpace.IpnsDirectionToRound(ipnsDirection, center, radiusSquared).IsSameSubspace(ipnsRound).Should().BeTrue();

                GeometricSpace.OpnsFlatToDirection(opnsFlat).IsSameSubspace(opnsDirection).Should().BeTrue();
                GeometricSpace.IpnsFlatToDirection(ipnsFlat).IsSameSubspace(ipnsDirection).Should().BeTrue();
                GeometricSpace.OpnsFlatToTangent(opnsFlat, center).IsSameSubspace(opnsTangent).Should().BeTrue();
                GeometricSpace.IpnsFlatToTangent(ipnsFlat, center).IsSameSubspace(ipnsTangent).Should().BeTrue();
                GeometricSpace.OpnsFlatToRound(opnsFlat, radiusSquared, center).IsSameSubspace(opnsRound).Should().BeTrue();
                GeometricSpace.IpnsFlatToRound(ipnsFlat, radiusSquared, center).IsSameSubspace(ipnsRound).Should().BeTrue();

                GeometricSpace.OpnsTangentToDirection(opnsTangent).IsSameSubspace(opnsDirection).Should().BeTrue();
                GeometricSpace.IpnsTangentToDirection(ipnsTangent).IsSameSubspace(ipnsDirection).Should().BeTrue();
                GeometricSpace.OpnsTangentToFlat(opnsTangent).IsSameSubspace(opnsFlat).Should().BeTrue();
                GeometricSpace.IpnsTangentToFlat(ipnsTangent).IsSameSubspace(ipnsFlat).Should().BeTrue();
                GeometricSpace.OpnsTangentToRound(opnsTangent, radiusSquared).IsSameSubspace(opnsRound).Should().BeTrue();
                GeometricSpace.IpnsTangentToRound(ipnsTangent, radiusSquared).IsSameSubspace(ipnsRound).Should().BeTrue();

                //if (!Decoder.OpnsFlatToTangent(opnsFlat, center).IsSameSubspace(opnsTangent))
                //{
                //    Console.WriteLine($"{n:00}, {k:00} => -1");

                //    Console.WriteLine("   True Blade: " + Decoder.DecodeOpnsTangent(opnsTangent));
                //    Console.WriteLine();

                //    Console.WriteLine("Decoded Blade: " + Decoder.DecodeOpnsFlat(opnsFlat));
                //    Console.WriteLine();

                //    false.Should().BeTrue();
                //}
                //else Console.WriteLine($"{n:00}, {k:00} => 1");
            }
        }
    }

    private static void ValidateSupportingSimplex()
    {
        var n = VSpaceDimensions;

        for (var i = 0; i < Iterations; i++)
        {
            for (var k = 1; k <= VSpaceDimensions; k++)
            {
                var center = RandomGenerator.GetMathNetRealVector(VSpaceDimensions) * 3;
                var radiusSquared = RandomGenerator.GetFloat64(-10, 10).Abs();
                var attitude = EuclideanSpaceBase.RandomSubspace(k, RandomGenerator, 0.1, 10.1);
                
                var opnsFlat = GeometricSpace.OpnsFlat(center, attitude);
                var opnsRound = GeometricSpace.OpnsRound(center, attitude, radiusSquared);
                
                //opnsFlat = opnsFlat.Divide(Decoder.DecodeOpnsFlatWeight(opnsFlat));
                //opnsRound = opnsRound.Divide(Decoder.DecodeOpnsRoundWeight(opnsRound));

                var opnsFlatComponents = GeometricSpace.DecodeOpnsFlat(opnsFlat);
                var opnsRoundComponents = GeometricSpace.DecodeOpnsRound(opnsRound);

                var opnsFlatSimplex = opnsFlatComponents.GetSupportingSimplexPoints();
                var opnsRoundSimplex = opnsRoundComponents.GetSupportingSimplexPoints();

                opnsFlatSimplex.All(p => GeometricSpace.OpnsFlatContainsPoint(opnsFlat, p)).Should().BeTrue();
                opnsRoundSimplex.All(p => GeometricSpace.OpnsRoundContainsPoint(opnsRound, p)).Should().BeTrue();
                
                var opnsFlat2 = GeometricSpace.OpnsFlat(EuclideanSpaceBase, opnsFlatSimplex);
                //var opnsRound2 = Decoder.CGaOpnsRound(opnsRoundSimplex);
                var opnsRound2 = GeometricSpace.OpnsRealRound(EuclideanSpaceBase, opnsRoundSimplex);
                
                opnsFlat.IsSameSpan(opnsFlat2).Should().BeTrue();
                opnsRound.IsSameSpan(opnsRound2).Should().BeTrue();

                //opnsFlat2 = opnsFlat2.Divide(Decoder.DecodeOpnsFlatWeight(opnsFlat2));
                //opnsRound2 = opnsRound2.Divide(Decoder.DecodeOpnsRoundWeight(opnsRound2));

                //if (!opnsRound.IsSameSpan(opnsRound2))
                //{
                //    Console.WriteLine($"{n:00}, {k:00} => -1");

                //    Console.WriteLine("Original Round: " + opnsRound.ToCGaEoiText());
                //    Console.WriteLine();

                //    Console.WriteLine(" Decoded Round: " + opnsRound2.ToCGaEoiText());
                //    Console.WriteLine();

                //    //Console.WriteLine("Original Round Radius2: " + opnsRoundComponents.SquaredRadius);
                //    //Console.WriteLine();

                //    //Console.WriteLine(" Decoded Round Radius2: " + Decoder.DecodeOpnsRoundSquaredRadius(opnsRound2));
                //    //Console.WriteLine();

                //    false.Should().BeTrue();
                //}
                ////else Console.WriteLine($"{n:00}, {k:00} => +1");


            }
        }
    }

    private static void ValidateTranslationVersor()
    {
        var n = VSpaceDimensions;

        for (var i = 0; i < Iterations; i++)
        {
            var translationVector = RandomGenerator.GetMathNetRealVector(n, 10);
            var versor = GeometricSpace.Translation(translationVector);

            var center = RandomGenerator.GetMathNetRealVector(VSpaceDimensions) * 3;
            var points1 = n.GetRange(_ =>
                center + RandomGenerator.GetMathNetRealVector(n)
            ).ToArray();

            var points2 =
                points1.Select(p => 
                    p.ApplyTranslation(translationVector)
                ).ToArray();

            for (var k = 1; k < n; k++)
            {
                var pointArray1 = points1.Take(k).ToArray();
                var pointArray2 = points2.Take(k).ToArray();
                
                var opnsFlat1 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsFlat(EuclideanSpaceBase, pointArray1));
                var ipnsFlat1 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsFlat(EuclideanSpaceBase, pointArray1));
                var opnsRound1 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsRealRound(EuclideanSpaceBase, pointArray1));
                var ipnsRound1 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsRealRound(EuclideanSpaceBase, pointArray1));

                var opnsFlat2 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsFlat(EuclideanSpaceBase, pointArray2));
                var ipnsFlat2 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsFlat(EuclideanSpaceBase, pointArray2));
                var opnsRound2 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsRealRound(EuclideanSpaceBase, pointArray2));
                var ipnsRound2 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsRealRound(EuclideanSpaceBase, pointArray2));

                var opnsFlat3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(opnsFlat1));
                var ipnsFlat3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(ipnsFlat1));
                var opnsRound3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(opnsRound1));
                var ipnsRound3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(ipnsRound1));

                opnsFlat2.IsSameSubspace(opnsFlat3).Should().BeTrue();
                ipnsFlat2.IsSameSubspace(ipnsFlat3).Should().BeTrue();
                opnsRound2.IsSameSubspace(opnsRound3).Should().BeTrue();
                ipnsRound2.IsSameSubspace(ipnsRound3).Should().BeTrue();

                if (!ipnsFlat2.IsSameSubspace(ipnsFlat3))
                {
                    //Console.WriteLine($"{n:00}, {k:00} => -1");

                    Console.WriteLine("Original Blade: " + ipnsFlat2.ToCGaEoiText());
                    Console.WriteLine();

                    Console.WriteLine(" Decoded Blade: " + ipnsFlat3.ToCGaEoiText());
                    Console.WriteLine();

                    false.Should().BeTrue();
                }
                ////else Console.WriteLine($"{n:00}, {k:00} => +1");


            }
        }
    }

    private static void ValidateScalingVersor()
    {
        var n = VSpaceDimensions;

        for (var i = 0; i < Iterations; i++)
        {
            var scalingFactor = RandomGenerator.GetFloat64(VSpaceDimensions, 10);
            var scalingCenter = RandomGenerator.GetMathNetRealVector(VSpaceDimensions) * 3;
            var versor = GeometricSpace.Scaling(scalingCenter, scalingFactor);
            
            var center = RandomGenerator.GetMathNetRealVector(VSpaceDimensions) * 3;
            var points1 = n.GetRange(_ => 
                center + RandomGenerator.GetMathNetRealVector(n)
            ).ToArray();

            var points2 = 
                points1.Select(p => 
                    p.ApplyUniformScaling(scalingFactor, scalingCenter)
                ).ToArray();
            
            for (var k = 1; k < n; k++)
            {
                var pointArray1 = points1.Take(k).ToArray();
                var pointArray2 = points2.Take(k).ToArray();

                var opnsFlat1 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsFlat(EuclideanSpaceBase, pointArray1));
                var ipnsFlat1 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsFlat(EuclideanSpaceBase, pointArray1));
                var opnsRound1 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsRealRound(EuclideanSpaceBase, pointArray1));
                var ipnsRound1 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsRealRound(EuclideanSpaceBase, pointArray1));

                var opnsFlat2 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsFlat(EuclideanSpaceBase, pointArray2));
                var ipnsFlat2 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsFlat(EuclideanSpaceBase, pointArray2));
                var opnsRound2 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsRealRound(EuclideanSpaceBase, pointArray2));
                var ipnsRound2 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsRealRound(EuclideanSpaceBase, pointArray2));

                var opnsFlat3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(opnsFlat1));
                var ipnsFlat3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(ipnsFlat1));
                var opnsRound3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(opnsRound1));
                var ipnsRound3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(ipnsRound1));

                opnsFlat2.IsSameSubspace(opnsFlat3).Should().BeTrue();
                ipnsFlat2.IsSameSubspace(ipnsFlat3).Should().BeTrue();
                opnsRound2.IsSameSubspace(opnsRound3).Should().BeTrue();
                ipnsRound2.IsSameSubspace(ipnsRound3).Should().BeTrue();

                //Decoder.IsSameOpnsBlade(opnsFlat2, opnsFlat3, true, 1e-9).Should().BeTrue();
                //Decoder.IsSameIpnsBlade(ipnsFlat2, ipnsFlat3, true, 1e-9).Should().BeTrue();
                //Decoder.IsSameOpnsBlade(opnsRound2, opnsRound3, true, 1e-9).Should().BeTrue();
                //Decoder.IsSameIpnsBlade(ipnsRound2, ipnsRound3, true, 1e-9).Should().BeTrue();

                //if (!opnsRound2.IsSameSubspace(opnsRound3))
                //{
                //    Console.WriteLine($"{n:00}, {k:00} => -1");

                //    Console.WriteLine("Original: " + opnsRound2.ToCGaEpnText());
                //    Console.WriteLine();

                //    Console.WriteLine(" Decoded: " + opnsRound3.ToCGaEpnText());
                //    Console.WriteLine();

                //    false.Should().BeTrue();
                //}
                //else Console.WriteLine($"{n:00}, {k:00} => +1");


            }
        }
    }
    
    private static void ValidateRotationVersor()
    {
        var n = VSpaceDimensions;

        for (var i = 0; i < Iterations; i++)
        {
            var rotMat = RandomGenerator.GetMathNetRotationMatrix(n);
            var versor = GeometricSpace.EuclideanRotation(rotMat);

            var center = RandomGenerator.GetMathNetRealVector(n) * 3;
            var points1 = n.GetRange(_ => 
                center + RandomGenerator.GetMathNetRealVector(n)
            ).ToArray();

            // Native Euclidean mapping: p' = R * p
            var points2 = points1.Select(p => 
                p.ApplyLinearMap(rotMat)
            ).ToArray();

            for (var k = 1; k < n; k++)
            {
                var pointArray1 = points1.Take(k).ToArray();
                var pointArray2 = points2.Take(k).ToArray();

                var opnsFlat1 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsFlat(EuclideanSpaceBase, pointArray1));
                var ipnsFlat1 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsFlat(EuclideanSpaceBase, pointArray1));
                var opnsRound1 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsRealRound(EuclideanSpaceBase, pointArray1));
                var ipnsRound1 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsRealRound(EuclideanSpaceBase, pointArray1));

                var opnsFlat2 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsFlat(EuclideanSpaceBase, pointArray2));
                var ipnsFlat2 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsFlat(EuclideanSpaceBase, pointArray2));
                var opnsRound2 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsRealRound(EuclideanSpaceBase, pointArray2));
                var ipnsRound2 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsRealRound(EuclideanSpaceBase, pointArray2));

                var opnsFlat3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(opnsFlat1));
                var ipnsFlat3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(ipnsFlat1));
                var opnsRound3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(opnsRound1));
                var ipnsRound3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(ipnsRound1));

                opnsFlat2.IsSameSubspace(opnsFlat3).Should().BeTrue();
                ipnsFlat2.IsSameSubspace(ipnsFlat3).Should().BeTrue();
                opnsRound2.IsSameSubspace(opnsRound3).Should().BeTrue();
                ipnsRound2.IsSameSubspace(ipnsRound3).Should().BeTrue();

                //if (!opnsRound2.IsSameSubspace(opnsRound3))
                //{
                //    Console.WriteLine($"{n:00}, {k:00} => -1");

                //    Console.WriteLine("Original: " + opnsRound2.ToCGaEpnText());
                //    Console.WriteLine();

                //    Console.WriteLine(" Decoded: " + opnsRound3.ToCGaEpnText());
                //    Console.WriteLine();

                //    false.Should().BeTrue();
                //}
                //else Console.WriteLine($"{n:00}, {k:00} => +1");
            }
        }
    }
    
    private static void ValidateHyperPlaneReflectionVersor()
    {
        var n = VSpaceDimensions;

        for (var i = 0; i < Iterations; i++)
        {
            var normal = RandomGenerator.GetMathNetRealVector(n, 1);
            var dist = RandomGenerator.GetFloat64(-5, 5);
            var mirrorPoint = dist * normal;

            var versor = GeometricSpace.HyperPlaneReflection(normal, dist);

            var center = RandomGenerator.GetMathNetRealVector(n) * 3;
            var points1 = n.GetRange(_ =>
                center + RandomGenerator.GetMathNetRealVector(n)
            ).ToArray();

            // Native Euclidean mapping: p' = p - 2 * (p·n - d) * n
            var points2 = points1.Select(p =>
                p.ApplyHyperPlaneReflection(dist, normal)
            ).ToArray();

            for (var k = 1; k < n; k++)
            {
                var pointArray1 = points1.Take(k).ToArray();
                var pointArray2 = points2.Take(k).ToArray();

                var opnsFlat1 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsFlat(EuclideanSpaceBase, pointArray1));
                var ipnsFlat1 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsFlat(EuclideanSpaceBase, pointArray1));
                var opnsRound1 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsRealRound(EuclideanSpaceBase, pointArray1));
                var ipnsRound1 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsRealRound(EuclideanSpaceBase, pointArray1));

                var opnsFlat2 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsFlat(EuclideanSpaceBase, pointArray2));
                var ipnsFlat2 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsFlat(EuclideanSpaceBase, pointArray2));
                var opnsRound2 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsRealRound(EuclideanSpaceBase, pointArray2));
                var ipnsRound2 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsRealRound(EuclideanSpaceBase, pointArray2));

                var opnsFlat3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(opnsFlat1));
                var ipnsFlat3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(ipnsFlat1));
                var opnsRound3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(opnsRound1));
                var ipnsRound3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(ipnsRound1));

                opnsFlat2.IsSameSubspace(opnsFlat3).Should().BeTrue();
                ipnsFlat2.IsSameUnorientedSubspace(ipnsFlat3).Should().BeTrue();
                opnsRound2.IsSameSubspace(opnsRound3).Should().BeTrue();
                ipnsRound2.IsSameUnorientedSubspace(ipnsRound3).Should().BeTrue();

                // if (!ipnsFlat2.IsSameSubspace(ipnsFlat3))
                // {
                //     Console.WriteLine($"{n:00}, {k:00} => -1");
                //
                //     //Console.WriteLine("Original: " + ipnsFlat2.ToCGaEpnText());
                //     //Console.WriteLine();
                //
                //     //Console.WriteLine(" Decoded: " + ipnsFlat3.ToCGaEpnText());
                //     //Console.WriteLine();
                //
                //     //false.Should().BeTrue();
                // }
                // else Console.WriteLine($"{n:00}, {k:00} => +1");
            }
        }
    }
    
    private static void ValidatePointReflectionVersor()
    {
        var n = VSpaceDimensions;

        for (var i = 0; i < Iterations; i++)
        {
            var reflectionCenter = RandomGenerator.GetMathNetRealVector(n, 5);
            var versor = GeometricSpace.PointReflection(reflectionCenter);

            var center = RandomGenerator.GetMathNetRealVector(n) * 3;
            var points1 = n.GetRange(_ => 
                center + RandomGenerator.GetMathNetRealVector(n)
            ).ToArray();

            // Native Euclidean mapping: p' = 2c - p
            var points2 = points1.Select(p => 
                p.ApplyPointReflection(reflectionCenter)
            ).ToArray();

            for (var k = 1; k < n; k++)
            {
                var pointArray1 = points1.Take(k).ToArray();
                var pointArray2 = points2.Take(k).ToArray();

                var opnsFlat1 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsFlat(EuclideanSpaceBase, pointArray1));
                var ipnsFlat1 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsFlat(EuclideanSpaceBase, pointArray1));
                var opnsRound1 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsRealRound(EuclideanSpaceBase, pointArray1));
                var ipnsRound1 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsRealRound(EuclideanSpaceBase, pointArray1));

                var opnsFlat2 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsFlat(EuclideanSpaceBase, pointArray2));
                var ipnsFlat2 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsFlat(EuclideanSpaceBase, pointArray2));
                var opnsRound2 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsRealRound(EuclideanSpaceBase, pointArray2));
                var ipnsRound2 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsRealRound(EuclideanSpaceBase, pointArray2));

                var opnsFlat3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(opnsFlat1));
                var ipnsFlat3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(ipnsFlat1));
                var opnsRound3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(opnsRound1));
                var ipnsRound3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(ipnsRound1));

                opnsFlat2.IsSameSubspace(opnsFlat3).Should().BeTrue();
                ipnsFlat2.IsSameUnorientedSubspace(ipnsFlat3).Should().BeTrue();
                opnsRound2.IsSameSubspace(opnsRound3).Should().BeTrue();
                ipnsRound2.IsSameUnorientedSubspace(ipnsRound3).Should().BeTrue();

                //if (!opnsRound2.IsSameSubspace(opnsRound3))
                //{
                //    Console.WriteLine($"{n:00}, {k:00} => -1");

                //    Console.WriteLine("Original: " + opnsRound2.ToCGaEpnText());
                //    Console.WriteLine();

                //    Console.WriteLine(" Decoded: " + opnsRound3.ToCGaEpnText());
                //    Console.WriteLine();

                //    false.Should().BeTrue();
                //}
                //else Console.WriteLine($"{n:00}, {k:00} => +1");
            }
        }
    }
    
    private static void ValidateSphericalInversionVersor()
    {
        var n = VSpaceDimensions;

        for (var i = 0; i < Iterations; i++)
        {
            var invCenter = RandomGenerator.GetMathNetRealVector(n) * 2;
            var invRadiusSq = RandomGenerator.GetFloat64(1, 5);

            var versor = 
                GeometricSpace.SphericalInversion(invCenter, invRadiusSq);

            var center = RandomGenerator.GetMathNetRealVector(n) * 3;
            
            // Keep random points away from the exact center of inversion to prevent dividing by zero
            var points1 = n.GetRange(_ => 
                center + RandomGenerator.GetMathNetRealVector(n, 1) * RandomGenerator.GetFloat64(1, 3)
            ).ToArray();

            for (var k = 1; k < n; k++)
            {
                var pointArray1 = points1.Take(k).ToArray();

                var opnsFlat1 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsFlat(EuclideanSpaceBase, pointArray1));
                var ipnsFlat1 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsFlat(EuclideanSpaceBase, pointArray1));
                var opnsRound1 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsRealRound(EuclideanSpaceBase, pointArray1));
                var ipnsRound1 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsRealRound(EuclideanSpaceBase, pointArray1));

                var opnsFlat2 = GeometricSpace.NormalizeBlade(versor.MapSubspace(opnsFlat1));
                var ipnsFlat2 = GeometricSpace.NormalizeBlade(versor.MapSubspace(ipnsFlat1));
                var opnsRound2 = GeometricSpace.NormalizeBlade(versor.MapSubspace(opnsRound1));
                var ipnsRound2 = GeometricSpace.NormalizeBlade(versor.MapSubspace(ipnsRound1));

                var opnsFlat3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(opnsFlat2));
                var ipnsFlat3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(ipnsFlat2));
                var opnsRound3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(opnsRound2));
                var ipnsRound3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(ipnsRound2));

                GeometricSpace.IsRound(opnsFlat2).Should().BeTrue();
                GeometricSpace.IsRound(ipnsFlat2).Should().BeTrue();
                GeometricSpace.IsRoundOrTangent(opnsRound2).Should().BeTrue();
                GeometricSpace.IsRoundOrTangent(ipnsRound2).Should().BeTrue();
                
                opnsFlat3.IsSameSubspace(opnsFlat1).Should().BeTrue();
                ipnsFlat3.IsSameSubspace(ipnsFlat1).Should().BeTrue();
                opnsRound3.IsSameSubspace(opnsRound1).Should().BeTrue();
                ipnsRound3.IsSameSubspace(ipnsRound1).Should().BeTrue();

                //if (!Decoder.IsRoundOrTangent(opnsRound2))
                //{
                //    //Console.WriteLine($"{n:00}, {k:00} => -1");

                //    Console.WriteLine("Original: " + Decoder.DecodeOpnsBlade(opnsRound1));
                //    Console.WriteLine();

                //    Console.WriteLine(" Decoded: " + Decoder.DecodeOpnsBlade(opnsRound2));
                //    Console.WriteLine();

                //    false.Should().BeTrue();
                //}
                //else Console.WriteLine($"{n:00}, {k:00} => +1");
            }
        }
    }
    
    private static void ValidateTransversionVersor()
    {
        var n = VSpaceDimensions;

        for (var i = 0; i < 1; i++)
        {
            var tVec = RandomGenerator.GetMathNetRealVector(n);
            var versor = GeometricSpace.Transversion(tVec);

            var center = RandomGenerator.GetMathNetRealVector(n) * 3;
            var points1 = n.GetRange(_ => 
                center + RandomGenerator.GetMathNetRealVector(n)
            ).ToArray();

            var points2 = points1.Select(p => 
                p.ApplyConformalTransversion(tVec)
            ).ToArray();

            //var points3 = points1.Select(p => 
            //    Decoder.DecodeIpnsBlade(
            //        versor.MapSubspace(MinkowskiSpace.CGaPoint(p))
            //    ).Center
            //).ToArray();

            //for (var k = 0; k < points1.Length; k++)
            //{
            //    (points2[k] - points3[k]).L2Norm().Should().BeApproximately(0, 1e-9);

            //    //Console.WriteLine(EuclideanSpace.ToGaText(points2[k]));
            //    //Console.WriteLine(EuclideanSpace.ToGaText(points3[k]));
            //    //Console.WriteLine();
            //}

            for (var k = 1; k < n; k++)
            {
                var pointArray1 = points1.Take(k).ToArray();
                var pointArray2 = points2.Take(k).ToArray();

                var opnsRound1 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsRealRound(EuclideanSpaceBase, pointArray1));
                var ipnsRound1 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsRealRound(EuclideanSpaceBase, pointArray1));

                var opnsRound2 = GeometricSpace.NormalizeBlade(GeometricSpace.OpnsRealRound(EuclideanSpaceBase, pointArray2));
                var ipnsRound2 = GeometricSpace.NormalizeBlade(GeometricSpace.IpnsRealRound(EuclideanSpaceBase, pointArray2));

                var opnsRound3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(opnsRound1));
                var ipnsRound3 = GeometricSpace.NormalizeBlade(versor.MapSubspace(ipnsRound1));

                //opnsRound2.IsSameSubspace(opnsRound3).Should().BeTrue();
                //ipnsRound2.IsSameSubspace(ipnsRound3).Should().BeTrue();

                if (!opnsRound2.IsSameSubspace(opnsRound3))
                {
                    Console.WriteLine($"{n:00}, {k:00} => -1");

                    //Console.WriteLine("Original: " + opnsRound2.ToCGaEoiText());
                    //Console.WriteLine();

                    //Console.WriteLine(" Decoded: " + opnsRound3.ToCGaEoiText());
                    //Console.WriteLine();

                    //false.Should().BeTrue();
                }
                //else Console.WriteLine($"{n:00}, {k:00} => +1");
            }
        }
    }
    
    private static CanonicalSubspace GetRandomTangent(int k)
    {
        var n = VSpaceDimensions;
        
        var center = 
            RandomGenerator.GetMathNetRealVector(n);
        
        var attitude = 
            EuclideanSpaceBase.RandomSubspace(k, RandomGenerator, 0.1, 10.1);
        
        return GeometricSpace.IpnsTangent(center, attitude);
    }
    
    private static void ValidateFactorOutVector()
    {
        var n = VSpaceDimensions;

        // var tangentList = new List<DiagonalQuadraticSubspace>();
        // for (var k = 1; k < n; k++)
        // for (var i = 0; i < 1000; i++)
        // {
        //     tangentList.Add(GetRandomTangent(k));
        // }
        //
        // DiagonalQuadraticSubspace result = tangentList[0];
        // var ei = MinkowskiSpace.CGaEi(-1).ToVector();
        //
        // var t1 = DateTime.Now;
        // foreach  (var tangent in tangentList)
        // {
        //     //result = tangent.AlgebraicInverseProjectionOf(ei);
        // }
        // var t2 = DateTime.Now;
        //
        // Console.WriteLine((t2 - t1).TotalMilliseconds);
        //
        // t1 = DateTime.Now;
        // foreach  (var tangent in tangentList)
        // {
        //     result = tangent.GaRcp(tangent.VectorLeftContraction(ei).GaInverse());
        // }
        // t2 = DateTime.Now;
        //
        // Console.WriteLine((t2 - t1).TotalMilliseconds);
        //
        // return;
        //var space = EuclideanQuadraticSpace.Euclidean(VSpaceDimensions);

        // var space = DiagonalQuadraticSpace.Diagonal(
        //     RandomGenerator.GetFloat64Array1D(VSpaceDimensions)
        // );

        var space = SylvesterQuadraticSpace.Sylvester(
            RandomGenerator.GetMathNetRealSymmetricDenseMatrix(VSpaceDimensions)
        );

        //var space = MinkowskiSpace;

        for (var i = 0; i < Iterations; i++)
        {
            for (var k = 1; k <= n; k++)
            {
                var center = RandomGenerator.GetMathNetRealVector(n) * 5;
                var centerCGa = GeometricSpace.Point(center);
                var radiusSquared = RandomGenerator.GetFloat64(-3, 3);
                var attitude = EuclideanSpaceBase.RandomSubspace(k, RandomGenerator, 0.1, 10.1);

                var blade =
                    //space.CGaIpnsTangent(center, attitude, weight);
                    //space.CGaIpnsHyperSphere(center, radiusSquared, weight);
                    space.RandomSubspace(k, RandomGenerator, -5, 5);

                var vector = 
                    //space.CGaEi(-1);
                    space.RandomVector(RandomGenerator, -5, 5);
                
                var result1 = 
                    blade.GaRcp(
                        blade.VectorLeftContraction(vector.ToVector()).GaInverse()
                    );

                var result2 = 
                    blade.InverseProjectionOfVector(vector.ToVector());
                //result2 = result2 / result2.GetCGaVectorEoScalar();

                result1.IsSameSubspace(result2).Should().BeTrue();

                //if (!result1.IsSameSubspace(result2))
                //{
                //    Console.WriteLine(centerCGa.ToCGaEoiText());
                //    Console.WriteLine();

                //    Console.WriteLine(result1.ToCGaEoiText());
                //    Console.WriteLine();

                //    Console.WriteLine(result2.ToCGaEoiText());
                //    Console.WriteLine();

                //    false.Should().BeTrue();
                //}
            }
        }
    }
    
    public static void ValidateAll()
    {
        true.Should().BeTrue();
        Console.Clear();
        
        for (var n = 2; n <= 15; n++)
        {
            InitSpaces(n);

            //ValidateFactorOutVector();
            ValidateHodgeDuals();
            ValidateEuclideanNormals();
            ValidateEmbedEuclideanSubspace();

            ValidateOpnsIpnsBladeKinds();
            ValidateIpnsPoints();
            ValidateIpnsSpheres();
            ValidateOpnsIpnsBladeDuality();
            ValidateOpnsIpnsDecoding();
            ValidateOpnsIpnsComponentsDecoding();
            ValidateOpnsIpnsHyperSphereComponentsDecoding();
            ValidateSupportingSimplex();
            ValidateOpnsIpnsBladeConversion();

            ValidateTranslationVersor();
            ValidateScalingVersor();
            ValidateRotationVersor();
            ValidateHyperPlaneReflectionVersor();
            ValidatePointReflectionVersor();
            ValidateSphericalInversionVersor();
            //ValidateTransversionVersor();
        }
    }
}