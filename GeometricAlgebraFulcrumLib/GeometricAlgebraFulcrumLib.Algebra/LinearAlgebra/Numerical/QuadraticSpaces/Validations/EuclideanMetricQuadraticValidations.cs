using FluentAssertions;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Random;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations;

/// <summary>
/// Validate the implementations of MetricSpace, WittSpace, and QuadraticSpace are identical
/// to EuclideanSpace for Euclidean signatures.
/// </summary>
public static class EuclideanMetricQuadraticValidations
{
    private static List<(string name, CanonicalQuadraticSpace space)> GetMetricSpaces(int maxDim = 12)
    {
        // Define a set of diagonal spaces to test
        var spaceConfigs = new List<(string name, CanonicalQuadraticSpace space)>();
            
        for (var n = 2; n <= maxDim; n++)
            spaceConfigs.Add(("Euclidean Metric Space", CanonicalQuadraticSpace.Euclidean(n)));

        return spaceConfigs;
    }
    
    private static List<(string name, WittQuadraticSpace space)> GetWittSpaces(int maxDim = 12)
    {
        // Define a set of diagonal spaces to test
        var spaceConfigs = new List<(string name, WittQuadraticSpace space)>();
            
        for (var n = 2; n <= maxDim; n++)
            spaceConfigs.Add(("Euclidean WittSpace", WittQuadraticSpace.Euclidean(n)));

        return spaceConfigs;
    }
    
    private static List<(string name, SylvesterQuadraticSpace space)> GetQuadraticSpaces(int maxDim = 12)
    {
        // Define a set of diagonal spaces to test
        var spaceConfigs = new List<(string name, SylvesterQuadraticSpace space)>();
            
        for (var n = 2; n <= maxDim; n++)
            spaceConfigs.Add(("Euclidean Quadratic Space", SylvesterQuadraticSpace.Euclidean(n)));

        return spaceConfigs;
    }

    
    private static void ValidateSpaceUnary(QuadraticSpaceBase space, EuclideanQuadraticSpace euclideanSpace)
    {
        (space.MetricMatrix - euclideanSpace.MetricMatrix).FrobeniusNorm()
            .Should().BeApproximately(0, 1e-12);
        
        (space.MetricMatrixInverse - euclideanSpace.MetricMatrixInverse).FrobeniusNorm()
            .Should().BeApproximately(0, 1e-12);
    }
    
    
    private static void ValidateSpaceBinary(WittQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var u = rand.GetMathNetRealVector(n);
            var v = rand.GetMathNetRealVector(n);
            var m = rand.GetMathNetRealDenseMatrix(n, rand.GetInt32(1, n + 1));
            
            (euclideanSpace.GetMetricWeightedVector(v) - space.GetMetricWeightedVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (euclideanSpace.GetMetricWeightedColumnVectors(m) - space.GetMetricWeightedColumnVectors(m)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (euclideanSpace.GetMetricGramMatrix(m) - space.GetMetricGramMatrix(m)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (euclideanSpace.NormSquared(v) - space.NormSquared(v))
                .Should().BeApproximately(0, 1e-12);
            
            (euclideanSpace.InnerProduct(u, v) - space.InnerProduct(u, v))
                .Should().BeApproximately(0, 1e-12);
            
            (euclideanSpace.DistanceSquared(u, v) - space.DistanceSquared(u, v))
                .Should().BeApproximately(0, 1e-12);
        }
    } 

    private static void ValidateSpaceBinary(CanonicalQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var u = rand.GetMathNetRealVector(n);
            var v = rand.GetMathNetRealVector(n);
            var m = rand.GetMathNetRealDenseMatrix(n, rand.GetInt32(1, n + 1));
            
            (euclideanSpace.GetMetricWeightedVector(v) - space.GetMetricWeightedVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (euclideanSpace.GetMetricWeightedColumnVectors(m) - space.GetMetricWeightedColumnVectors(m)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (euclideanSpace.GetMetricGramMatrix(m) - space.GetMetricGramMatrix(m)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (euclideanSpace.NormSquared(v) - space.NormSquared(v))
                .Should().BeApproximately(0, 1e-12);
            
            (euclideanSpace.InnerProduct(u, v) - space.InnerProduct(u, v))
                .Should().BeApproximately(0, 1e-12);
            
            (euclideanSpace.DistanceSquared(u, v) - space.DistanceSquared(u, v))
                .Should().BeApproximately(0, 1e-12);
        }
    } 

    private static void ValidateSpaceBinary(SylvesterQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var u = rand.GetMathNetRealVector(n);
            var v = rand.GetMathNetRealVector(n);
            var m = rand.GetMathNetRealDenseMatrix(n, rand.GetInt32(1, n + 1));
            
            (euclideanSpace.GetMetricWeightedVector(v) - space.GetMetricWeightedVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (euclideanSpace.GetMetricWeightedColumnVectors(m) - space.GetMetricWeightedColumnVectors(m)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (euclideanSpace.GetMetricGramMatrix(m) - space.GetMetricGramMatrix(m)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (euclideanSpace.NormSquared(v) - space.NormSquared(v))
                .Should().BeApproximately(0, 1e-12);
            
            (euclideanSpace.InnerProduct(u, v) - space.InnerProduct(u, v))
                .Should().BeApproximately(0, 1e-12);
            
            (euclideanSpace.DistanceSquared(u, v) - space.DistanceSquared(u, v))
                .Should().BeApproximately(0, 1e-12);
        }
    } 

    
    private static void ValidateSubspaceUnary(WittQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var sub1 = euclideanSpace.RandomSubspace(
                rand.GetInt32(1, n + 1),
                rand
            );

            var sub2 =
                space.Subspace(sub1.BasisMatrix, sub1.Weight, true);

            (sub1.GetWeightedBasisMatrix() - sub2.GetWeightedBasisMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.MetricGramMatrix - sub2.MetricGramMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.GetProjectionMatrix() - sub2.GetProjectionMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.GetReflectionMatrix() - sub2.GetReflectionMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.GetReciprocalSubspace().ToVGaKVector() - sub2.GetReciprocalSubspace().ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.Complement().ToVGaKVector() - sub2.Complement().ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
        }
    } 

    private static void ValidateSubspaceUnary(CanonicalQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var sub1 = euclideanSpace.RandomSubspace(
                rand.GetInt32(1, n + 1),
                rand
            );

            var sub2 =
                space.Subspace(sub1.BasisMatrix, sub1.Weight, true);

            (sub1.GetWeightedBasisMatrix() - sub2.GetWeightedBasisMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.MetricGramMatrix - sub2.MetricGramMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.GetProjectionMatrix() - sub2.GetProjectionMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.GetReflectionMatrix() - sub2.GetReflectionMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.GetReciprocalSubspace().ToVGaKVector() - sub2.GetReciprocalSubspace().ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);

            (sub1.Complement().ToVGaKVector() - sub2.Complement().ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
        }
    } 

    private static void ValidateSubspaceUnary(SylvesterQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var sub1 = euclideanSpace.RandomSubspace(
                rand.GetInt32(1, n + 1),
                rand
            );

            var sub2 =
                space.Subspace(sub1.BasisMatrix, sub1.Weight, true);

            (sub1.GetWeightedBasisMatrix() - sub2.GetWeightedBasisMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.MetricGramMatrix - sub2.MetricGramMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.GetProjectionMatrix() - sub2.GetProjectionMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.GetReflectionMatrix() - sub2.GetReflectionMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.GetReciprocalSubspace().ToVGaKVector() - sub2.GetReciprocalSubspace().ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.Complement().ToVGaKVector() - sub2.Complement().ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
        }
    } 

    
    private static void ValidateSubspaceBinary(WittQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var m = rand.GetMathNetRealDenseMatrix(n, rand.GetInt32(1, n + 1));
            
            var sub1 = euclideanSpace.RandomSubspace(
                rand.GetInt32(1, n + 1),
                rand
            );

            var sub2 =
                space.Subspace(sub1.BasisMatrix, sub1.Weight, true);

            var sub3 = euclideanSpace.RandomSubspace(
                rand.GetInt32(1, n + 1),
                rand
            );

            var sub4 =
                space.Subspace(sub3.BasisMatrix, sub3.Weight, true);
            
            (sub1.ProjectVector(v) - sub2.ProjectVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.ReflectVector(v) - sub2.ReflectVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.InverseProjectionOfVector(v).ToVGaKVector() - sub2.InverseProjectionOfVector(v).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.FactorOutProjectionOfVector(v).ToVGaKVector() - sub2.FactorOutProjectionOfVector(v).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);

            (sub1.ReflectColumnVectors(m) - sub2.ReflectColumnVectors(m)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);

            (sub1.ProjectSubspace(sub3).ToVGaKVector() - sub2.ProjectSubspace(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);

            (sub1.RejectSubspace(sub3).ToVGaKVector() - sub2.RejectSubspace(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.ReflectSubspace(sub3).ToVGaKVector() - sub2.ReflectSubspace(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.LeftContraction(sub3).ToVGaKVector() - sub2.LeftContraction(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.RightContraction(sub3).ToVGaKVector() - sub2.RightContraction(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.GaOp(sub3).ToVGaKVector() - sub2.GaOp(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.GetCrossGramMatrix(sub3) - sub2.GetCrossGramMatrix(sub4)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);

            (sub1.ProjectOnHyperPlane(v).ToVGaKVector() - sub2.ProjectOnHyperPlane(v).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);

            (sub1.ReflectInHyperPlane(v).ToVGaKVector() - sub2.ReflectInHyperPlane(v).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);

            (sub1.ReflectInSubspace(sub3).ToVGaKVector() - sub2.ReflectInSubspace(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.GetGapDistance(sub3) - sub2.GetGapDistance(sub4))
                .Should().BeApproximately(0, 1e-12);

            (sub1.GetGeodesicDistance(sub3) - sub2.GetGeodesicDistance(sub4))
                .Should().BeApproximately(0, 1e-12);
        }
    } 

    private static void ValidateSubspaceBinary(CanonicalQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var m = rand.GetMathNetRealDenseMatrix(n, rand.GetInt32(1, n + 1));
            
            var sub1 = euclideanSpace.RandomSubspace(
                rand.GetInt32(1, n + 1),
                rand
            );

            var sub2 =
                space.Subspace(sub1.BasisMatrix, sub1.Weight, true);

            var sub3 = euclideanSpace.RandomSubspace(
                rand.GetInt32(1, n + 1),
                rand
            );

            var sub4 =
                space.Subspace(sub3.BasisMatrix, sub3.Weight, true);
            
            (sub1.ProjectVector(v) - sub2.ProjectVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.ReflectVector(v) - sub2.ReflectVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.InverseProjectionOfVector(v).ToVGaKVector() - sub2.InverseProjectionOfVector(v).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.FactorOutProjectionOfVector(v).ToVGaKVector() - sub2.FactorOutProjectionOfVector(v).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);

            (sub1.ReflectColumnVectors(m) - sub2.ReflectColumnVectors(m)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.ProjectSubspace(sub3).ToVGaKVector() - sub2.ProjectSubspace(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.RejectSubspace(sub3).ToVGaKVector() - sub2.RejectSubspace(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.ReflectSubspace(sub3).ToVGaKVector() - sub2.ReflectSubspace(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.LeftContraction(sub3).ToVGaKVector() - sub2.LeftContraction(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.RightContraction(sub3).ToVGaKVector() - sub2.RightContraction(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.GaOp(sub3).ToVGaKVector() - sub2.GaOp(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.GetCrossGramMatrix(sub3) - sub2.GetCrossGramMatrix(sub4)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);

            (sub1.ProjectOnHyperPlane(v).ToVGaKVector() - sub2.ProjectOnHyperPlane(v).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);

            (sub1.ReflectInHyperPlane(v).ToVGaKVector() - sub2.ReflectInHyperPlane(v).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);

            (sub1.ReflectInSubspace(sub3).ToVGaKVector() - sub2.ReflectInSubspace(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);

            (sub1.GetGapDistance(sub3) - sub2.GetGapDistance(sub4))
                .Should().BeApproximately(0, 1e-7);

            (sub1.GetGeodesicDistance(sub3) - sub2.GetGeodesicDistance(sub4))
                .Should().BeApproximately(0, 1e-7);
        }
    } 
    
    private static void ValidateSubspaceBinary(SylvesterQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var m = rand.GetMathNetRealDenseMatrix(n, rand.GetInt32(1, n + 1));
            
            var sub1 = euclideanSpace.RandomSubspace(
                rand.GetInt32(1, n + 1),
                rand
            );

            var sub2 =
                space.Subspace(sub1.BasisMatrix, sub1.Weight, true);

            var sub3 = euclideanSpace.RandomSubspace(
                rand.GetInt32(1, n + 1),
                rand
            );

            var sub4 =
                space.Subspace(sub3.BasisMatrix, sub3.Weight, true);
            
            (sub1.ProjectVector(v) - sub2.ProjectVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.ReflectVector(v) - sub2.ReflectVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.InverseProjectionOfVector(v).ToVGaKVector() - sub2.InverseProjectionOfVector(v).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.FactorOutProjectionOfVector(v).ToVGaKVector() - sub2.FactorOutProjectionOfVector(v).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);

            (sub1.ReflectColumnVectors(m) - sub2.ReflectColumnVectors(m)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.ProjectSubspace(sub3).ToVGaKVector() - sub2.ProjectSubspace(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.RejectSubspace(sub3).ToVGaKVector() - sub2.RejectSubspace(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.ReflectSubspace(sub3).ToVGaKVector() - sub2.ReflectSubspace(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.LeftContraction(sub3).ToVGaKVector() - sub2.LeftContraction(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.RightContraction(sub3).ToVGaKVector() - sub2.RightContraction(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.GaOp(sub3).ToVGaKVector() - sub2.GaOp(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);
            
            (sub1.GetCrossGramMatrix(sub3) - sub2.GetCrossGramMatrix(sub4)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);

            (sub1.ProjectOnHyperPlane(v).ToVGaKVector() - sub2.ProjectOnHyperPlane(v).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);

            (sub1.ReflectInHyperPlane(v).ToVGaKVector() - sub2.ReflectInHyperPlane(v).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);

            (sub1.ReflectInSubspace(sub3).ToVGaKVector() - sub2.ReflectInSubspace(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-12);

            (sub1.GetGapDistance(sub3) - sub2.GetGapDistance(sub4))
                .Should().BeApproximately(0, 1e-7);

            (sub1.GetGeodesicDistance(sub3) - sub2.GetGeodesicDistance(sub4))
                .Should().BeApproximately(0, 1e-7);
        }
    } 
    
    
    private static void ValidateSimilitudeUnary(WittQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var sim1 = euclideanSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sim2 =
                space.Similitude(sim1.ReflectionVectorsMatrix, sim1.ScalingFactor);

            (sim1.GetSimilarityMatrix() - sim2.GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.GetIsometryMatrix() - sim2.GetIsometryMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.GetInverse().GetIsometryMatrix() - sim2.GetInverse().GetIsometryMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            if (sim1.IsProperRotation)
            {
                (sim1.GetLogarithmMatrix() - sim2.GetLogarithmMatrix()).FrobeniusNorm()
                    .Should().BeApproximately(0, 1e-12);
            }
        }
    } 
    
    private static void ValidateSimilitudeUnary(CanonicalQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var sim1 = euclideanSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sim2 =
                space.Similitude(sim1.ReflectionVectorsMatrix, sim1.ScalingFactor);

            (sim1.GetSimilarityMatrix() - sim2.GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.GetIsometryMatrix() - sim2.GetIsometryMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.GetInverse().GetIsometryMatrix() - sim2.GetInverse().GetIsometryMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            if (sim1.IsProperRotation)
            {
                (sim1.GetLogarithmMatrix() - sim2.GetLogarithmMatrix()).FrobeniusNorm()
                    .Should().BeApproximately(0, 1e-12);
            }
        }
    } 
    
    private static void ValidateSimilitudeUnary(SylvesterQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var sim1 = euclideanSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sim2 =
                space.Similitude(sim1.ReflectionVectorsMatrix, sim1.ScalingFactor);

            (sim1.GetSimilarityMatrix() - sim2.GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.GetIsometryMatrix() - sim2.GetIsometryMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.GetInverse().GetIsometryMatrix() - sim2.GetInverse().GetIsometryMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            if (sim1.IsProperRotation)
            {
                (sim1.GetLogarithmMatrix() - sim2.GetLogarithmMatrix()).FrobeniusNorm()
                    .Should().BeApproximately(0, 1e-12);
            }
        }
    } 
    
    
    private static void ValidateSimilitudeBinary(WittQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var m = rand.GetMathNetOrthogonalMatrix(n, rand.GetInt32(1, n + 1));
            var w = rand.GetFloat64(-3, 3); 
            
            var sub1 = euclideanSpace.Subspace(m, w, true);
            var sub2 = space.Subspace(m, w, true);
                
            var sim1 = euclideanSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sim2 =
                space.Similitude(sim1.ReflectionVectorsMatrix, sim1.ScalingFactor);

            var sim3 = euclideanSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sim4 =
                space.Similitude(sim3.ReflectionVectorsMatrix, sim3.ScalingFactor);

            (sim1.ReflectInHyperplane(v).GetSimilarityMatrix() - sim2.ReflectInHyperplane(v).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.ReflectInSubspace(sub1).GetSimilarityMatrix() - sim2.ReflectInSubspace(sub2).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.Compose(sim3).GetSimilarityMatrix() - sim2.Compose(sim4).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
        }
    } 

    private static void ValidateSimilitudeBinary(CanonicalQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var m = rand.GetMathNetOrthogonalMatrix(n, rand.GetInt32(1, n + 1));
            var w = rand.GetFloat64(-3, 3); 
            
            var sub1 = euclideanSpace.Subspace(m, w, true);
            var sub2 = space.Subspace(m, w, true);
                
            var sim1 = euclideanSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sim2 =
                space.Similitude(sim1.ReflectionVectorsMatrix, sim1.ScalingFactor);

            var sim3 = euclideanSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sim4 =
                space.Similitude(sim3.ReflectionVectorsMatrix, sim3.ScalingFactor);

            (sim1.ReflectInHyperplane(v).GetSimilarityMatrix() - sim2.ReflectInHyperplane(v).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.ReflectInSubspace(sub1).GetSimilarityMatrix() - sim2.ReflectInSubspace(sub2).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.Compose(sim3).GetSimilarityMatrix() - sim2.Compose(sim4).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
        }
    } 

    private static void ValidateSimilitudeBinary(SylvesterQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var m = rand.GetMathNetOrthogonalMatrix(n, rand.GetInt32(1, n + 1));
            var w = rand.GetFloat64(-3, 3); 
            
            var sub1 = euclideanSpace.Subspace(m, w, true);
            var sub2 = space.Subspace(m, w, true);
                
            var sim1 = euclideanSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sim2 =
                space.Similitude(sim1.ReflectionVectorsMatrix, sim1.ScalingFactor);

            var sim3 = euclideanSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sim4 =
                space.Similitude(sim3.ReflectionVectorsMatrix, sim3.ScalingFactor);

            (sim1.ReflectInHyperplane(v).GetSimilarityMatrix() - sim2.ReflectInHyperplane(v).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.ReflectInSubspace(sub1).GetSimilarityMatrix() - sim2.ReflectInSubspace(sub2).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.Compose(sim3).GetSimilarityMatrix() - sim2.Compose(sim4).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
        }
    } 

    
    private static void ValidateSimilitudeMap(WittQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var m = rand.GetMathNetRealDenseMatrix(n, 20);
            var b = rand.GetMathNetRealSkewSymmetricDenseMatrix(n);
            
            var sim1 = euclideanSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sub1 = 
                euclideanSpace.RandomSubspace(rand.GetInt32(0, n + 1), rand);
            
            var biv1 = 
                euclideanSpace.BivectorFromCoefficientsMatrix(b);
            
            var mappedSim1 = euclideanSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );
            
            var sim2 =
                space.Similitude(sim1.ReflectionVectorsMatrix, sim1.ScalingFactor);

            var sub2 = 
                space.Subspace(sub1.BasisMatrix, sub1.Weight, true);
            
            var biv2 = 
                space.BivectorFromCoefficientsMatrix(b);
            
            var mappedSim2 =
                space.Similitude(mappedSim1.ReflectionVectorsMatrix, mappedSim1.ScalingFactor);
            
            (sim1.MapVector(v) - sim2.MapVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.MapColumnVectors(m) - sim2.MapColumnVectors(m)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.MapSubspace(sub1).GetWeightedBasisMatrix() - sim2.MapSubspace(sub2).GetWeightedBasisMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);

            (sim1.MapBivector(biv1).CoefficientsMatrix - sim2.MapBivector(biv2).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.MapSimilitude(mappedSim1).GetSimilarityMatrix() - sim2.MapSimilitude(mappedSim2).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.ReflectInHyperplane(v).GetSimilarityMatrix() - sim2.ReflectInHyperplane(v).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.ReflectInSubspace(sub1).GetSimilarityMatrix() - sim2.ReflectInSubspace(sub2).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
        }
    } 

    private static void ValidateSimilitudeMap(CanonicalQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var m = rand.GetMathNetRealDenseMatrix(n, 20);
            var b = rand.GetMathNetRealSkewSymmetricDenseMatrix(n);
            
            var sim1 = euclideanSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sub1 = 
                euclideanSpace.RandomSubspace(rand.GetInt32(0, n + 1), rand);
            
            var biv1 = 
                euclideanSpace.BivectorFromCoefficientsMatrix(b);
            
            var mappedSim1 = euclideanSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );
            
            var sim2 =
                space.Similitude(sim1.ReflectionVectorsMatrix, sim1.ScalingFactor);

            var sub2 = 
                space.Subspace(sub1.BasisMatrix, sub1.Weight, true);
            
            var biv2 = 
                space.BivectorFromCoefficientsMatrix(b);
            
            var mappedSim2 =
                space.Similitude(mappedSim1.ReflectionVectorsMatrix, mappedSim1.ScalingFactor);
            
            (sim1.MapVector(v) - sim2.MapVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.MapColumnVectors(m) - sim2.MapColumnVectors(m)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.MapSubspace(sub1).GetWeightedBasisMatrix() - sim2.MapSubspace(sub2).GetWeightedBasisMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);

            (sim1.MapBivector(biv1).CoefficientsMatrix - sim2.MapBivector(biv2).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.MapSimilitude(mappedSim1).GetSimilarityMatrix() - sim2.MapSimilitude(mappedSim2).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.ReflectInHyperplane(v).GetSimilarityMatrix() - sim2.ReflectInHyperplane(v).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.ReflectInSubspace(sub1).GetSimilarityMatrix() - sim2.ReflectInSubspace(sub2).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
        }
    } 

    private static void ValidateSimilitudeMap(SylvesterQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var m = rand.GetMathNetRealDenseMatrix(n, 20);
            var b = rand.GetMathNetRealSkewSymmetricDenseMatrix(n);
            
            var sim1 = euclideanSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sub1 = 
                euclideanSpace.RandomSubspace(rand.GetInt32(0, n + 1), rand);
            
            var biv1 = 
                euclideanSpace.BivectorFromCoefficientsMatrix(b);
            
            var mappedSim1 = euclideanSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );
            
            var sim2 =
                space.Similitude(sim1.ReflectionVectorsMatrix, sim1.ScalingFactor);

            var sub2 = 
                space.Subspace(sub1.BasisMatrix, sub1.Weight, true);
            
            var biv2 = 
                space.BivectorFromCoefficientsMatrix(b);
            
            var mappedSim2 =
                space.Similitude(mappedSim1.ReflectionVectorsMatrix, mappedSim1.ScalingFactor);
            
            (sim1.MapVector(v) - sim2.MapVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.MapColumnVectors(m) - sim2.MapColumnVectors(m)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.MapSubspace(sub1).GetWeightedBasisMatrix() - sim2.MapSubspace(sub2).GetWeightedBasisMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);

            (sim1.MapBivector(biv1).CoefficientsMatrix - sim2.MapBivector(biv2).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.MapSimilitude(mappedSim1).GetSimilarityMatrix() - sim2.MapSimilitude(mappedSim2).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.ReflectInHyperplane(v).GetSimilarityMatrix() - sim2.ReflectInHyperplane(v).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (sim1.ReflectInSubspace(sub1).GetSimilarityMatrix() - sim2.ReflectInSubspace(sub2).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
        }
    } 

    
    private static void ValidateBivectorUnary(WittQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var bivMatrix = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            var biv1 = euclideanSpace.BivectorFromCoefficientsMatrix(bivMatrix);
            var biv2 = space.BivectorFromCoefficientsMatrix(bivMatrix);
            
            (biv1.NormSquared() - biv2.NormSquared())
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.GetIsometryGeneratorMatrix() - biv2.GetIsometryGeneratorMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);

            (biv1.Get2FormMatrix() - biv2.Get2FormMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.ExpAsMatrix() - biv2.ExpAsMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.Exp().GetIsometryMatrix() - biv2.Exp().GetIsometryMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
        }
    } 
    
    private static void ValidateBivectorUnary(CanonicalQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var bivMatrix = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            var biv1 = euclideanSpace.BivectorFromCoefficientsMatrix(bivMatrix);
            var biv2 = space.BivectorFromCoefficientsMatrix(bivMatrix);
            
            (biv1.NormSquared() - biv2.NormSquared())
                .Should().BeApproximately(0, 1e-12);

            (biv1.GetIsometryGeneratorMatrix() - biv2.GetIsometryGeneratorMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);

            (biv1.Get2FormMatrix() - biv2.Get2FormMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);

            (biv1.ExpAsMatrix() - biv2.ExpAsMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.Exp().GetIsometryMatrix() - biv2.Exp().GetIsometryMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-11);
        }
    } 

    private static void ValidateBivectorUnary(SylvesterQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var bivMatrix = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            var biv1 = euclideanSpace.BivectorFromCoefficientsMatrix(bivMatrix);
            var biv2 = space.BivectorFromCoefficientsMatrix(bivMatrix);
            
            (biv1.NormSquared() - biv2.NormSquared())
                .Should().BeApproximately(0, 1e-12);

            (biv1.GetIsometryGeneratorMatrix() - biv2.GetIsometryGeneratorMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);

            (biv1.Get2FormMatrix() - biv2.Get2FormMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);

            (biv1.ExpAsMatrix() - biv2.ExpAsMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);

            (biv1.Exp().GetIsometryMatrix() - biv2.Exp().GetIsometryMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-11);
        }
    } 

    
    private static void ValidateBivectorBinary(WittQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var bivMatrix1 = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            var bivMatrix2 = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            
            var biv1 = euclideanSpace.BivectorFromCoefficientsMatrix(bivMatrix1);
            var biv2 = euclideanSpace.BivectorFromCoefficientsMatrix(bivMatrix2);
            
            var biv3 = space.BivectorFromCoefficientsMatrix(bivMatrix1);
            var biv4 = space.BivectorFromCoefficientsMatrix(bivMatrix2);

            (biv1.InnerProduct(biv2) - biv3.InnerProduct(biv4))
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.MetricDistanceTo(biv2) - biv3.MetricDistanceTo(biv4))
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.Commutator(biv2).CoefficientsMatrix - biv3.Commutator(biv4).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.ApplyMatrix(v) - biv3.ApplyMatrix(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.LeftContractionWithVector(v) - biv3.LeftContractionWithVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.RightContractionWithVector(v) - biv3.RightContractionWithVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.RightContractionWithVector(v) - biv3.RightContractionWithVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
        }
    }

    private static void ValidateBivectorBinary(CanonicalQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var bivMatrix1 = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            var bivMatrix2 = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            
            var biv1 = euclideanSpace.BivectorFromCoefficientsMatrix(bivMatrix1);
            var biv2 = euclideanSpace.BivectorFromCoefficientsMatrix(bivMatrix2);
            
            var biv3 = space.BivectorFromCoefficientsMatrix(bivMatrix1);
            var biv4 = space.BivectorFromCoefficientsMatrix(bivMatrix2);

            (biv1.InnerProduct(biv2) - biv3.InnerProduct(biv4))
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.MetricDistanceTo(biv2) - biv3.MetricDistanceTo(biv4))
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.Commutator(biv2).CoefficientsMatrix - biv3.Commutator(biv4).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.ApplyMatrix(v) - biv3.ApplyMatrix(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.LeftContractionWithVector(v) - biv3.LeftContractionWithVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.RightContractionWithVector(v) - biv3.RightContractionWithVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.RightContractionWithVector(v) - biv3.RightContractionWithVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
        }
    }
    
    private static void ValidateBivectorBinary(SylvesterQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var bivMatrix1 = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            var bivMatrix2 = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            
            var biv1 = euclideanSpace.BivectorFromCoefficientsMatrix(bivMatrix1);
            var biv2 = euclideanSpace.BivectorFromCoefficientsMatrix(bivMatrix2);
            
            var biv3 = space.BivectorFromCoefficientsMatrix(bivMatrix1);
            var biv4 = space.BivectorFromCoefficientsMatrix(bivMatrix2);

            (biv1.InnerProduct(biv2) - biv3.InnerProduct(biv4))
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.MetricDistanceTo(biv2) - biv3.MetricDistanceTo(biv4))
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.Commutator(biv2).CoefficientsMatrix - biv3.Commutator(biv4).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.ApplyMatrix(v) - biv3.ApplyMatrix(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.LeftContractionWithVector(v) - biv3.LeftContractionWithVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.RightContractionWithVector(v) - biv3.RightContractionWithVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.RightContractionWithVector(v) - biv3.RightContractionWithVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-12);
        }
    }
    
    
    private static void ValidateBivectorMap(WittQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var bivMatrix = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            var mapMatrix = rand.GetMathNetRealDenseMatrix(n, n);
            
            var biv1 = euclideanSpace.BivectorFromCoefficientsMatrix(bivMatrix);
            var biv2 = space.BivectorFromCoefficientsMatrix(bivMatrix);

            var sim1 = euclideanSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sim2 =
                space.Similitude(sim1.ReflectionVectorsMatrix, sim1.ScalingFactor);
            
            var sub1 = euclideanSpace.RandomSubspace(
                rand.GetInt32(0, n + 1),
                rand
            );
            
            var sub2 = 
                space.Subspace(sub1.BasisMatrix, sub1.Weight, true);
            
            (biv1.MapUsing(mapMatrix).CoefficientsMatrix - biv2.MapUsing(mapMatrix).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.MapUsing(sim1).CoefficientsMatrix - biv2.MapUsing(sim2).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.ReflectInHyperplane(v).CoefficientsMatrix - biv2.ReflectInHyperplane(v).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.ReflectInSubspace(sub1).CoefficientsMatrix - biv2.ReflectInSubspace(sub2).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
        }
    }

    private static void ValidateBivectorMap(CanonicalQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var bivMatrix = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            var mapMatrix = rand.GetMathNetRealDenseMatrix(n, n);
            
            var biv1 = euclideanSpace.BivectorFromCoefficientsMatrix(bivMatrix);
            var biv2 = space.BivectorFromCoefficientsMatrix(bivMatrix);

            var sim1 = euclideanSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sim2 =
                space.Similitude(sim1.ReflectionVectorsMatrix, sim1.ScalingFactor);
            
            var sub1 = euclideanSpace.RandomSubspace(
                rand.GetInt32(0, n + 1),
                rand
            );
            
            var sub2 = 
                space.Subspace(sub1.BasisMatrix, sub1.Weight, true);
            
            (biv1.MapUsing(mapMatrix).CoefficientsMatrix - biv2.MapUsing(mapMatrix).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.MapUsing(sim1).CoefficientsMatrix - biv2.MapUsing(sim2).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.ReflectInHyperplane(v).CoefficientsMatrix - biv2.ReflectInHyperplane(v).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.ReflectInSubspace(sub1).CoefficientsMatrix - biv2.ReflectInSubspace(sub2).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
        }
    }
    
    private static void ValidateBivectorMap(SylvesterQuadraticSpace space, EuclideanQuadraticSpace euclideanSpace)
    {
        var n = space.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var bivMatrix = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            var mapMatrix = rand.GetMathNetRealDenseMatrix(n, n);
            
            var biv1 = euclideanSpace.BivectorFromCoefficientsMatrix(bivMatrix);
            var biv2 = space.BivectorFromCoefficientsMatrix(bivMatrix);

            var sim1 = euclideanSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sim2 =
                space.Similitude(sim1.ReflectionVectorsMatrix, sim1.ScalingFactor);
            
            var sub1 = euclideanSpace.RandomSubspace(
                rand.GetInt32(0, n + 1),
                rand
            );
            
            var sub2 = 
                space.Subspace(sub1.BasisMatrix, sub1.Weight, true);
            
            (biv1.MapUsing(mapMatrix).CoefficientsMatrix - biv2.MapUsing(mapMatrix).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.MapUsing(sim1).CoefficientsMatrix - biv2.MapUsing(sim2).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.ReflectInHyperplane(v).CoefficientsMatrix - biv2.ReflectInHyperplane(v).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
            
            (biv1.ReflectInSubspace(sub1).CoefficientsMatrix - biv2.ReflectInSubspace(sub2).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-12);
        }
    }
    

    public static void ValidateAllWittSpaces()
    {
        var wittSpaces = GetWittSpaces();

        Console.WriteLine("Starting Euclidean WittSpace validations...");

        foreach (var (name, space) in wittSpaces)
        {
            Console.WriteLine($"Validating {name} space (dim={space.Dimensions})");

            try
            {
                var euclideanSpace = 
                    EuclideanQuadraticSpace.Euclidean(space.Dimensions, space.Tolerances);
                
                ValidateSpaceUnary(space, euclideanSpace);
                
                ValidateSpaceBinary(space, euclideanSpace);
                
                ValidateSubspaceUnary(space, euclideanSpace);
                ValidateSubspaceBinary(space, euclideanSpace);
                
                ValidateSimilitudeUnary(space, euclideanSpace);
                ValidateSimilitudeBinary(space, euclideanSpace);
                ValidateSimilitudeMap(space, euclideanSpace);
                
                ValidateBivectorUnary(space, euclideanSpace);
                ValidateBivectorBinary(space, euclideanSpace);
                ValidateBivectorMap(space, euclideanSpace);
                
                Console.WriteLine($"  {name} validation passed.");
                Console.WriteLine();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  {name} validation FAILED: {ex.Message}");
                throw;
            }
        }

        Console.WriteLine();
    }

    public static void ValidateAllMetricSpaces()
    {
        var metricSpaces = GetMetricSpaces();

        Console.WriteLine("Starting Euclidean MetricSpace validations...");

        foreach (var (name, space) in metricSpaces)
        {
            Console.WriteLine($"Validating {name} space (dim={space.Dimensions})");

            try
            {
                var euclideanSpace = 
                    EuclideanQuadraticSpace.Euclidean(space.Dimensions, space.Tolerances);
                
                ValidateSpaceUnary(space, euclideanSpace);
                
                ValidateSpaceBinary(space, euclideanSpace);
                
                ValidateSubspaceUnary(space, euclideanSpace);
                ValidateSubspaceBinary(space, euclideanSpace);
                
                ValidateSimilitudeUnary(space, euclideanSpace);
                ValidateSimilitudeBinary(space, euclideanSpace);
                ValidateSimilitudeMap(space, euclideanSpace);
                
                ValidateBivectorUnary(space, euclideanSpace);
                ValidateBivectorBinary(space, euclideanSpace);
                ValidateBivectorMap(space, euclideanSpace);
                
                Console.WriteLine($"  {name} validation passed.");
                Console.WriteLine();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  {name} validation FAILED: {ex.Message}");
                throw;
            }
        }

        Console.WriteLine();
    }

    public static void ValidateAllQuadraticSpaces()
    {
        var quadraticSpaces = GetQuadraticSpaces();

        Console.WriteLine("Starting Euclidean Quadratic validations...");

        foreach (var (name, space) in quadraticSpaces)
        {
            Console.WriteLine($"Validating {name} space (dim={space.Dimensions})");

            try
            {
                var euclideanSpace = 
                    EuclideanQuadraticSpace.Euclidean(space.Dimensions, space.Tolerances);
                
                ValidateSpaceUnary(space, euclideanSpace);
                
                ValidateSpaceBinary(space, euclideanSpace);
                
                ValidateSubspaceUnary(space, euclideanSpace);
                ValidateSubspaceBinary(space, euclideanSpace);
                
                ValidateSimilitudeUnary(space, euclideanSpace);
                ValidateSimilitudeBinary(space, euclideanSpace);
                ValidateSimilitudeMap(space, euclideanSpace);
                
                ValidateBivectorUnary(space, euclideanSpace);
                ValidateBivectorBinary(space, euclideanSpace);
                ValidateBivectorMap(space, euclideanSpace);
                
                Console.WriteLine($"  {name} validation passed.");
                Console.WriteLine();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  {name} validation FAILED: {ex.Message}");
                throw;
            }
        }

        Console.WriteLine();
    }

    public static void ValidateAll()
    {
        true.Should().BeTrue();
        Console.Clear();
        
        ValidateAllMetricSpaces();
        ValidateAllWittSpaces();
        ValidateAllQuadraticSpaces();
    }
}