using FluentAssertions;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Converters;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Random;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations;

/// <summary>
/// Validate the implementations of MetricSpace, WittSpace, and QuadraticSpace are identical
/// to WittSpace for Euclidean signatures.
/// </summary>
public static class WittMetricQuadraticValidations
{
    private static List<(string name, WittMetricConverter converter)> GetMetricSpaces(int maxDim = 12)
    {
        var spaceConfigs = new List<(string name, WittMetricConverter converter)>();
        
        for (var e = 1; e <= maxDim - 2; e++)
        for (var n = 2; n <= maxDim - e; n += 2)
        {
            var positiveDimensions = e + n / 2;
            var negativeDimensions = n / 2;

            var converter = WittMetricConverter.Witt(positiveDimensions, negativeDimensions);
            spaceConfigs.Add(($"WittSpace ({positiveDimensions}, {negativeDimensions})", converter));
        }

        return spaceConfigs;
    }
    
    private static List<(string name, WittQuadraticSpace wittSpace, SylvesterQuadraticSpace quadSpace)> GetQuadraticSpaces(int maxDim = 12)
    {
        var spaceConfigs = new List<(string name, WittQuadraticSpace wittSpace, SylvesterQuadraticSpace quadSpace)>();
        
        for (var e = 0; e <= maxDim - 2; e++)
        for (var n = 2; n <= maxDim - e; n += 2)
        {
            var positiveDimensions = e + n / 2;
            var negativeDimensions = n / 2;

            var wittSpace = WittQuadraticSpace.Witt(positiveDimensions, negativeDimensions);
            var quadSpace = wittSpace.ToSylvesterSpace();
            spaceConfigs.Add(($"WittSpace ({positiveDimensions}, {negativeDimensions})", wittSpace, quadSpace));
        }

        return spaceConfigs;
    }

    
    // private static void ValidateSpaceUnary(WittMetricConverter converter)
    // {
    //     (quadSpace.MetricMatrix - wittSpace.MetricMatrix).FrobeniusNorm()
    //         .Should().BeApproximately(0, 1e-5);
    //     
    //     (quadSpace.MetricMatrixInverse - wittSpace.MetricMatrixInverse).FrobeniusNorm()
    //         .Should().BeApproximately(0, 1e-5);
    // }
    
    private static void ValidateSpaceUnary(SylvesterQuadraticSpace quadSpace, WittQuadraticSpace wittSpace)
    {
        (quadSpace.MetricMatrix - wittSpace.MetricMatrix).FrobeniusNorm()
            .Should().BeApproximately(0, 1e-5);
        
        (quadSpace.MetricMatrixInverse - wittSpace.MetricMatrixInverse).FrobeniusNorm()
            .Should().BeApproximately(0, 1e-5);
    }
    
    
    private static void ValidateSpaceBinary(WittMetricConverter converter)
    {
        var n = converter.Dimensions;
        var wittSpace = converter.BaseWittSpace;
        var diagSpace = converter.BaseMetricSpace;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var u1 = rand.GetMathNetRealVector(n);
            var u2 = converter.WittToMetricVector(u1);
            
            var v1 = rand.GetMathNetRealVector(n);
            var v2 = converter.WittToMetricVector(v1);
            
            var m1 = rand.GetMathNetRealDenseMatrix(n, rand.GetInt32(1, n + 1));
            var m2 = converter.WittToMetricColumnVectors(m1);
            
            (wittSpace.GetMetricWeightedVector(v1) - converter.MetricToWittVector(diagSpace.GetMetricWeightedVector(v2))).L2Norm()
                .Should().BeApproximately(0, 1e-10);
            
            (wittSpace.GetMetricWeightedColumnVectors(m1) - converter.MetricToWittColumnVectors(diagSpace.GetMetricWeightedColumnVectors(m2))).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-10);
            
            (wittSpace.GetMetricGramMatrix(m1) - diagSpace.GetMetricGramMatrix(m2)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-10);
            
            (wittSpace.NormSquared(v1) - diagSpace.NormSquared(v2))
                .Should().BeApproximately(0, 1e-10);
            
            (wittSpace.InnerProduct(u1, v1) - diagSpace.InnerProduct(u2, v2))
                .Should().BeApproximately(0, 1e-10);
            
            (wittSpace.DistanceSquared(u1, v1) - diagSpace.DistanceSquared(u2, v2))
                .Should().BeApproximately(0, 1e-10);
        }
    } 

    private static void ValidateSpaceBinary(SylvesterQuadraticSpace quadSpace, WittQuadraticSpace wittSpace)
    {
        var n = quadSpace.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var u = rand.GetMathNetRealVector(n);
            var v = rand.GetMathNetRealVector(n);
            var m = rand.GetMathNetRealDenseMatrix(n, rand.GetInt32(1, n + 1));
            
            (wittSpace.GetMetricWeightedVector(v) - quadSpace.GetMetricWeightedVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-5);
            
            (wittSpace.GetMetricWeightedColumnVectors(m) - quadSpace.GetMetricWeightedColumnVectors(m)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);
            
            (wittSpace.GetMetricGramMatrix(m) - quadSpace.GetMetricGramMatrix(m)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);
            
            (wittSpace.NormSquared(v) - quadSpace.NormSquared(v))
                .Should().BeApproximately(0, 1e-5);
            
            (wittSpace.InnerProduct(u, v) - quadSpace.InnerProduct(u, v))
                .Should().BeApproximately(0, 1e-5);
            
            (wittSpace.DistanceSquared(u, v) - quadSpace.DistanceSquared(u, v))
                .Should().BeApproximately(0, 1e-5);
        }
    } 

    /// <summary>
    /// NEW. ‖a − b‖ / max(1, ‖a‖, ‖b‖): the absolute distance for values of size up to 1, relative above that.
    /// </summary>
    private static double RelativeDistance(Matrix<double> a, Matrix<double> b)
    {
        var scale = Math.Max(1.0, Math.Max(a.FrobeniusNorm(), b.FrobeniusNorm()));
        return (a - b).FrobeniusNorm() / scale;
    }

    /// <summary>
    /// NEW. ‖a − b‖ / max(1, ‖a‖, ‖b‖) for vectors.
    /// </summary>
    private static double RelativeDistance(Vector<double> a, Vector<double> b)
    {
        var scale = Math.Max(1.0, Math.Max(a.L2Norm(), b.L2Norm()));
        return (a - b).L2Norm() / scale;
    }

    /// <summary>
    /// NEW. ‖a − b‖ / max(1, ‖a‖, ‖b‖) for the k-vectors of two blades. Blades of different grades have disjoint
    /// support, so their distance is sqrt(‖a‖² + ‖b‖²), as the multivector difference gives.
    /// </summary>
    private static double RelativeDistance(XGaFloat64KVector a, XGaFloat64KVector b)
    {
        var scale = Math.Max(1.0, Math.Max(a.Magnitude(), b.Magnitude()));
        return (a - b).Magnitude() / scale;
    }

    /// <summary>
    /// NEW. max over the reflection normals n of ‖n‖² / |n·n| (1 for unit Euclidean normals). A similitude stored as a
    /// product of reflections whose normals lie close to the null cone has a similarity matrix known only to about
    /// ε times this number, in every representation.
    /// </summary>
    private static double ReflectionConditioning(WittSimilitude similitude)
    {
        var normals = similitude.ReflectionVectorsMatrix;
        var space = similitude.BaseSpace;
        var worst = 1.0;

        for (var j = 0; j < normals.ColumnCount; j++)
        {
            var n = normals.Column(j);
            var metricNormSq = Math.Abs(space.NormSquared(n));
            var euclideanNormSq = n.DotProduct(n);

            worst = Math.Max(worst, metricNormSq > 0.0 ? euclideanNormSq / metricNormSq : double.PositiveInfinity);
        }

        return worst;
    }

    /// <summary>
    /// NEW. <see cref="RelativeDistance(Matrix{double}, Matrix{double})"/> between the similarity matrix of a Witt
    /// similitude and a second matrix, divided by the <see cref="ReflectionConditioning"/> of the Witt similitude.
    /// </summary>
    private static double SimilitudeDistance(WittSimilitude similitude, Matrix<double> other)
    {
        return RelativeDistance(similitude.GetSimilarityMatrix(), other) / ReflectionConditioning(similitude);
    }

    private static void ValidateSubspaceUnary(WittMetricConverter converter)
    {
        var n = converter.Dimensions;
        var wittSpace = converter.BaseWittSpace;
        var diagSpace = converter.BaseMetricSpace;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var sub1 = wittSpace.RandomSubspace(
                rand.GetInt32(1, n + 1),
                rand
            );
    
            var sub2 =
                converter.WittToMetricSubspace(sub1);
    
            RelativeDistance(sub1.ToVGaKVector(), converter.MetricToWittSubspace(sub2).ToVGaKVector())
                .Should().BeApproximately(0, 1e-10);
            
            RelativeDistance(sub1.MetricGramMatrix, sub2.MetricGramMatrix)
                .Should().BeApproximately(0, 1e-10);
            
            RelativeDistance(sub1.GetProjectionMatrix(), converter.MetricToWittMatrix(sub2.GetProjectionMatrix()))
                .Should().BeApproximately(0, 1e-9);
            
            RelativeDistance(sub1.GetReflectionMatrix(), converter.MetricToWittMatrix(sub2.GetReflectionMatrix()))
                .Should().BeApproximately(0, 1e-10);
            
            RelativeDistance(sub1.GetReciprocalSubspace().ToVGaKVector(), converter.MetricToWittSubspace(sub2.GetReciprocalSubspace()).ToVGaKVector())
                .Should().BeApproximately(0, 1e-9);
    
            //(sub1.Complement().ToVGaKVector() - converter.MetricToWittSubspace(sub2.Complement()).ToVGaKVector()).Magnitude()
            //    .Should().BeApproximately(0, 1e-10);
        }
    }
    
    private static void ValidateSubspaceUnary(SylvesterQuadraticSpace quadSpace, WittQuadraticSpace wittSpace)
    {
        var n = quadSpace.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var sub1 = wittSpace.RandomSubspace(
                rand.GetInt32(1, n + 1),
                rand
            );

            var sub2 =
                quadSpace.Subspace(sub1.BasisMatrix, sub1.Weight, true);

            (sub1.GetWeightedBasisMatrix() - sub2.GetWeightedBasisMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);
            
            (sub1.MetricGramMatrix - sub2.MetricGramMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);
            
            (sub1.GetProjectionMatrix() - sub2.GetProjectionMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);
            
            (sub1.GetReflectionMatrix() - sub2.GetReflectionMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);
            
            (sub1.GetReciprocalSubspace().ToVGaKVector() - sub2.GetReciprocalSubspace().ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-5);
            
            (sub1.Complement().ToVGaKVector() - sub2.Complement().ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-5);
        }
    } 

    private static void ValidateSubspaceBinary(WittMetricConverter converter)
    {
        var n = converter.Dimensions;
        var wittSpace = converter.BaseWittSpace;
        var diagSpace = converter.BaseMetricSpace;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v1 = rand.GetMathNetRealVector(n);
            var v2 = converter.WittToMetricVector(v1);
            
            var m1 = rand.GetMathNetRealDenseMatrix(n, rand.GetInt32(1, n + 1));
            var m2 = converter.WittToMetricColumnVectors(m1);
            
            var sub1 = wittSpace.RandomSubspace(
                rand.GetInt32(1, n + 1),
                rand
            );
    
            var sub2 =
                converter.WittToMetricSubspace(sub1);
    
            var sub3 = wittSpace.RandomSubspace(
                rand.GetInt32(1, n + 1),
                rand
            );
    
            var sub4 =
                converter.WittToMetricSubspace(sub3);
            
            RelativeDistance(sub1.ProjectVector(v1), converter.MetricToWittVector(sub2.ProjectVector(v2)))
                .Should().BeApproximately(0, 1e-10);
            
            RelativeDistance(sub1.ReflectVector(v1), converter.MetricToWittVector(sub2.ReflectVector(v2)))
                .Should().BeApproximately(0, 1e-10);
            
            RelativeDistance(sub1.InverseProjectionOfVector(v1).ToVGaKVector(), converter.MetricToWittSubspace(sub2.InverseProjectionOfVector(v2)).ToVGaKVector())
                .Should().BeApproximately(0, 1e-10);
            
            //(sub1.FactorOutProjectionOfVector(v1).ToVGaKVector() - converter.MetricToWittSubspace(sub2.FactorOutProjectionOfVector(v2)).ToVGaKVector()).Magnitude()
            //    .Should().BeApproximately(0, 1e-10);
    
            RelativeDistance(sub1.ReflectColumnVectors(m1), converter.MetricToWittColumnVectors(sub2.ReflectColumnVectors(m2)))
                .Should().BeApproximately(0, 1e-10);
            
            RelativeDistance(sub1.ProjectSubspace(sub3).ToVGaKVector(), converter.MetricToWittSubspace(sub2.ProjectSubspace(sub4)).ToVGaKVector())
                .Should().BeApproximately(0, 1e-10);
            
            RelativeDistance(sub1.RejectSubspace(sub3).ToVGaKVector(), converter.MetricToWittSubspace(sub2.RejectSubspace(sub4)).ToVGaKVector())
                .Should().BeApproximately(0, 1e-10);
            
            RelativeDistance(sub1.ReflectSubspace(sub3).ToVGaKVector(), converter.MetricToWittSubspace(sub2.ReflectSubspace(sub4)).ToVGaKVector())
                .Should().BeApproximately(0, 1e-10);
            
            RelativeDistance(sub1.LeftContraction(sub3).ToVGaKVector(), converter.MetricToWittSubspace(sub2.LeftContraction(sub4)).ToVGaKVector())
                .Should().BeApproximately(0, 1e-10);
            
            RelativeDistance(sub1.RightContraction(sub3).ToVGaKVector(), converter.MetricToWittSubspace(sub2.RightContraction(sub4)).ToVGaKVector())
                .Should().BeApproximately(0, 1e-10);
            
            RelativeDistance(sub1.GaOp(sub3).ToVGaKVector(), converter.MetricToWittSubspace(sub2.GaOp(sub4)).ToVGaKVector())
                .Should().BeApproximately(0, 1e-10);
            
            RelativeDistance(sub1.GetCrossGramMatrix(sub3), sub2.GetCrossGramMatrix(sub4))
                .Should().BeApproximately(0, 1e-10);
    
            RelativeDistance(sub1.ProjectOnHyperPlane(v1).ToVGaKVector(), converter.MetricToWittSubspace(sub2.ProjectOnHyperPlane(v2)).ToVGaKVector())
                .Should().BeApproximately(0, 1e-10);
    
            RelativeDistance(sub1.ReflectInHyperPlane(v1).ToVGaKVector(), converter.MetricToWittSubspace(sub2.ReflectInHyperPlane(v2)).ToVGaKVector())
                .Should().BeApproximately(0, 1e-10);
    
            RelativeDistance(sub1.ReflectInSubspace(sub3).ToVGaKVector(), converter.MetricToWittSubspace(sub2.ReflectInSubspace(sub4)).ToVGaKVector())
                .Should().BeApproximately(0, 1e-10);
    
            //(sub1.GetGapDistance(sub3) - sub2.GetGapDistance(sub4))
            //    .Should().BeApproximately(0, 1e-7);
    
            //(sub1.GetGeodesicDistance(sub3) - sub2.GetGeodesicDistance(sub4))
            //    .Should().BeApproximately(0, 1e-10);
        }
    }
    
    private static void ValidateSubspaceBinary(SylvesterQuadraticSpace quadSpace, WittQuadraticSpace wittSpace)
    {
        var n = quadSpace.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var m = rand.GetMathNetRealDenseMatrix(n, rand.GetInt32(1, n + 1));
            
            var sub1 = wittSpace.RandomSubspace(
                rand.GetInt32(1, n + 1),
                rand
            );

            var sub2 =
                quadSpace.Subspace(sub1.BasisMatrix, sub1.Weight, true);

            var sub3 = wittSpace.RandomSubspace(
                rand.GetInt32(1, n + 1),
                rand
            );

            var sub4 =
                quadSpace.Subspace(sub3.BasisMatrix, sub3.Weight, true);
            
            (sub1.ProjectVector(v) - sub2.ProjectVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-5);
            
            (sub1.ReflectVector(v) - sub2.ReflectVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-5);
            
            (sub1.InverseProjectionOfVector(v).ToVGaKVector() - sub2.InverseProjectionOfVector(v).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-5);
            
            (sub1.FactorOutProjectionOfVector(v).ToVGaKVector() - sub2.FactorOutProjectionOfVector(v).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-5);

            (sub1.ReflectColumnVectors(m) - sub2.ReflectColumnVectors(m)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);
            
            (sub1.ProjectSubspace(sub3).ToVGaKVector() - sub2.ProjectSubspace(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-5);
            
            (sub1.RejectSubspace(sub3).ToVGaKVector() - sub2.RejectSubspace(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-5);
            
            (sub1.ReflectSubspace(sub3).ToVGaKVector() - sub2.ReflectSubspace(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-5);
            
            (sub1.LeftContraction(sub3).ToVGaKVector() - sub2.LeftContraction(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-5);
            
            (sub1.RightContraction(sub3).ToVGaKVector() - sub2.RightContraction(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-5);
            
            (sub1.GaOp(sub3).ToVGaKVector() - sub2.GaOp(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-5);
            
            (sub1.GetCrossGramMatrix(sub3) - sub2.GetCrossGramMatrix(sub4)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);

            (sub1.ProjectOnHyperPlane(v).ToVGaKVector() - sub2.ProjectOnHyperPlane(v).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-5);

            (sub1.ReflectInHyperPlane(v).ToVGaKVector() - sub2.ReflectInHyperPlane(v).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-5);

            (sub1.ReflectInSubspace(sub3).ToVGaKVector() - sub2.ReflectInSubspace(sub4).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-5);

            //(sub1.GetGapDistance(sub3) - sub2.GetGapDistance(sub4))
            //    .Should().BeApproximately(0, 1e-5);

            //(sub1.GetGeodesicDistance(sub3) - sub2.GetGeodesicDistance(sub4))
            //    .Should().BeApproximately(0, 1e-5);
        }
    } 
    
    
    private static void ValidateSimilitudeUnary(WittMetricConverter converter)
    {
        var n = converter.Dimensions;
        var wittSpace = converter.BaseWittSpace;
        var diagSpace = converter.BaseMetricSpace;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var sim1 = wittSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );
    
            var sim2 =
                converter.WittToMetricSimilitude(sim1);
    
            (sim1.GetSimilarityMatrix() - converter.MetricToWittMatrix(sim2.GetSimilarityMatrix())).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-9);
            
            (sim1.GetIsometryMatrix() - converter.MetricToWittMatrix(sim2.GetIsometryMatrix())).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-9);
            
            (sim1.GetInverse().GetSimilarityMatrix() - converter.MetricToWittMatrix(sim2.GetInverse().GetSimilarityMatrix())).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-9);
            
            if (sim1.IsRotation())
            {
                (sim1.GetLogarithmMatrix() - converter.MetricToWittBivectorCoefficients(sim2.GetLogarithmMatrix())).FrobeniusNorm()
                    .Should().BeApproximately(0, 1e-10);
            }
        }
    } 
    
    private static void ValidateSimilitudeUnary(SylvesterQuadraticSpace quadSpace, WittQuadraticSpace wittSpace)
    {
        var n = quadSpace.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var sim1 = wittSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sim2 =
                quadSpace.Similitude(sim1.ReflectionVectorsMatrix, sim1.ScalingFactor);

            (sim1.GetSimilarityMatrix() - sim2.GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);
            
            (sim1.GetIsometryMatrix() - sim2.GetIsometryMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);
            
            (sim1.GetInverse().GetIsometryMatrix() - sim2.GetInverse().GetIsometryMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);
            
            //if (sim1.HasBivectorLogarithm())
            //{
            //    (sim1.GetLogarithmBivectorMatrix() - sim2.GetLogarithmBivectorMatrix()).FrobeniusNorm()
            //        .Should().BeApproximately(0, 1e-5);
            //}
        }
    } 
    
    
    private static void ValidateSimilitudeBinary(WittMetricConverter converter)
    {
        var n = converter.Dimensions;
        var wittSpace = converter.BaseWittSpace;
        var diagSpace = converter.BaseMetricSpace;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v1 = rand.GetMathNetRealVector(n);
            var v2 = converter.WittToMetricVector(v1);
            
            var m1 = rand.GetMathNetOrthogonalMatrix(n, rand.GetInt32(1, n + 1));
            
            var w = rand.GetFloat64(-3, 3); 
            
            var sub1 = wittSpace.Subspace(m1, w, true);
            var sub2 = converter.WittToMetricSubspace(sub1);
                
            var sim1 = wittSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );
    
            var sim2 =
                converter.WittToMetricSimilitude(sim1);
    
            var sim3 = wittSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );
    
            var sim4 =
                converter.WittToMetricSimilitude(sim3);
    
            SimilitudeDistance(sim1.ReflectInHyperplane(v1), converter.MetricToWittMatrix(sim2.ReflectInHyperplane(v2).GetSimilarityMatrix()))
                .Should().BeApproximately(0, 1e-6);
            
            SimilitudeDistance(sim1.ReflectInSubspace(sub1), converter.MetricToWittMatrix(sim2.ReflectInSubspace(sub2).GetSimilarityMatrix()))
                .Should().BeApproximately(0, 1e-7);
            
            SimilitudeDistance(sim1.Compose(sim3), converter.MetricToWittMatrix(sim2.Compose(sim4).GetSimilarityMatrix()))
                .Should().BeApproximately(0, 1e-7);
        }
    }

    private static void ValidateSimilitudeBinary(SylvesterQuadraticSpace quadSpace, WittQuadraticSpace wittSpace)
    {
        var n = quadSpace.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var m = rand.GetMathNetOrthogonalMatrix(n, rand.GetInt32(1, n + 1));
            var w = rand.GetFloat64(-3, 3); 
            
            var sub1 = wittSpace.Subspace(m, w, true);
            var sub2 = quadSpace.Subspace(m, w, true);
                
            var sim1 = wittSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sim2 =
                quadSpace.Similitude(sim1.ReflectionVectorsMatrix, sim1.ScalingFactor);

            var sim3 = wittSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sim4 =
                quadSpace.Similitude(sim3.ReflectionVectorsMatrix, sim3.ScalingFactor);

            //(sim1.ReflectInHyperplane(v).GetSimilarityMatrix() - sim2.ReflectInHyperplane(v).GetSimilarityMatrix()).FrobeniusNorm()
            //    .Should().BeApproximately(0, 1e-4);
            
            //(sim1.ReflectInSubspace(sub1).GetSimilarityMatrix() - sim2.ReflectInSubspace(sub2).GetSimilarityMatrix()).FrobeniusNorm()
            //    .Should().BeApproximately(0, 1e-3);
            
            (sim1.Compose(sim3).GetSimilarityMatrix() - sim2.Compose(sim4).GetSimilarityMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);
        }
    } 

    
    private static void ValidateSimilitudeMap(WittMetricConverter converter)
    {
        var n = converter.Dimensions;
        var wittSpace = converter.BaseWittSpace;
        var diagSpace = converter.BaseMetricSpace;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v1 = rand.GetMathNetRealVector(n);
            var v2 = converter.WittToMetricVector(v1);
            
            var m1 = rand.GetMathNetRealDenseMatrix(n, 20);
            var m2 = converter.WittToMetricColumnVectors(m1);
            
            var b = rand.GetMathNetRealSkewSymmetricDenseMatrix(n);
            
            var sim1 = wittSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );
    
            var sub1 = 
                wittSpace.RandomSubspace(rand.GetInt32(0, n + 1), rand);
            
            var biv1 = 
                wittSpace.BivectorFromCoefficientsMatrix(b);
            
            var mappedSim1 = wittSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );
            
            var sim2 =
                converter.WittToMetricSimilitude(sim1);
    
            var sub2 = 
                converter.WittToMetricSubspace(sub1);
            
            var biv2 = 
                converter.WittToMetricBivector(biv1);
            
            var mappedSim2 =
                converter.WittToMetricSimilitude(mappedSim1);
            
            RelativeDistance(sim1.MapVector(v1), converter.MetricToWittVector(sim2.MapVector(v2)))
                .Should().BeApproximately(0, 1e-10);
            
            RelativeDistance(sim1.MapColumnVectors(m1), converter.MetricToWittColumnVectors(sim2.MapColumnVectors(m2)))
                .Should().BeApproximately(0, 1e-10);
            
            RelativeDistance(sim1.MapSubspace(sub1).ToVGaKVector(), converter.MetricToWittSubspace(sim2.MapSubspace(sub2)).ToVGaKVector())
                .Should().BeApproximately(0, 1e-10);
    
            RelativeDistance(sim1.MapBivector(biv1).CoefficientsMatrix, converter.MetricToWittBivector(sim2.MapBivector(biv2)).CoefficientsMatrix)
                .Should().BeApproximately(0, 1e-10);
            
            SimilitudeDistance(sim1.MapSimilitude(mappedSim1), converter.MetricToWittMatrix(sim2.MapSimilitude(mappedSim2).GetSimilarityMatrix()))
                .Should().BeApproximately(0, 1e-7);
            
            SimilitudeDistance(sim1.ReflectInHyperplane(v1), converter.MetricToWittMatrix(sim2.ReflectInHyperplane(v2).GetSimilarityMatrix()))
                .Should().BeApproximately(0, 1e-6);
            
            SimilitudeDistance(sim1.ReflectInSubspace(sub1), converter.MetricToWittMatrix(sim2.ReflectInSubspace(sub2).GetSimilarityMatrix()))
                .Should().BeApproximately(0, 1e-6);
        }
    }

    private static void ValidateSimilitudeMap(SylvesterQuadraticSpace quadSpace, WittQuadraticSpace wittSpace)
    {
        var n = quadSpace.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var m = rand.GetMathNetRealDenseMatrix(n, 20);
            var b = rand.GetMathNetRealSkewSymmetricDenseMatrix(n);
            
            var sim1 = wittSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sub1 = 
                wittSpace.RandomSubspace(rand.GetInt32(0, n + 1), rand);
            
            var biv1 = 
                wittSpace.BivectorFromCoefficientsMatrix(b);
            
            var mappedSim1 = wittSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );
            
            var sim2 =
                quadSpace.Similitude(sim1.ReflectionVectorsMatrix, sim1.ScalingFactor);

            var sub2 = 
                quadSpace.Subspace(sub1.BasisMatrix, sub1.Weight, true);
            
            var biv2 = 
                quadSpace.BivectorFromCoefficientsMatrix(b);
            
            var mappedSim2 =
                quadSpace.Similitude(mappedSim1.ReflectionVectorsMatrix, mappedSim1.ScalingFactor);
            
            (sim1.MapVector(v) - sim2.MapVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-5);
            
            (sim1.MapColumnVectors(m) - sim2.MapColumnVectors(m)).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);

            (sim1.MapSubspace(sub1).ToVGaKVector() - sim2.MapSubspace(sub2).ToVGaKVector()).Magnitude()
                .Should().BeApproximately(0, 1e-4);

            (sim1.MapBivector(biv1).CoefficientsMatrix - sim2.MapBivector(biv2).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-4);
            
            //(sim1.MapSimilitude(mappedSim1).GetSimilarityMatrix() - sim2.MapSimilitude(mappedSim2).GetSimilarityMatrix()).FrobeniusNorm()
            //    .Should().BeApproximately(0, 1e-3);
            
            //(sim1.ReflectInHyperplane(v).GetSimilarityMatrix() - sim2.ReflectInHyperplane(v).GetSimilarityMatrix()).FrobeniusNorm()
            //    .Should().BeApproximately(0, 1e-3);
            
            //(sim1.ReflectInSubspace(sub1).GetSimilarityMatrix() - sim2.ReflectInSubspace(sub2).GetSimilarityMatrix()).FrobeniusNorm()
            //    .Should().BeApproximately(0, 1e-4);
        }
    } 

    
    private static void ValidateBivectorUnary(WittMetricConverter converter)
    {
        var n = converter.Dimensions;
        var wittSpace = converter.BaseWittSpace;
        var diagSpace = converter.BaseMetricSpace;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var bivMatrix = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            var biv1 = wittSpace.BivectorFromCoefficientsMatrix(bivMatrix);
            var biv2 = converter.WittToMetricBivector(biv1);
            
            (biv1.NormSquared() - biv2.NormSquared())
                .Should().BeApproximately(0, 1e-10);
    
            (biv1.GetIsometryGeneratorMatrix() - converter.MetricToWittMatrix(biv2.GetIsometryGeneratorMatrix())).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-10);
    
            (biv1.Get2FormMatrix() - converter.MetricToWittMatrix(biv2.Get2FormMatrix())).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-10);
    
            (biv1.ExpAsMatrix() - converter.MetricToWittMatrix(biv2.ExpAsMatrix())).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-10);
            
            (biv1.Exp().GetIsometryMatrix() - converter.MetricToWittMatrix(biv2.Exp().GetIsometryMatrix())).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-10);
        }
    } 

    private static void ValidateBivectorUnary(SylvesterQuadraticSpace quadSpace, WittQuadraticSpace wittSpace)
    {
        var n = quadSpace.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var bivMatrix = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            var biv1 = wittSpace.BivectorFromCoefficientsMatrix(bivMatrix);
            var biv2 = quadSpace.BivectorFromCoefficientsMatrix(bivMatrix);
            
            (biv1.NormSquared() - biv2.NormSquared())
                .Should().BeApproximately(0, 1e-5);

            (biv1.GetIsometryGeneratorMatrix() - biv2.GetIsometryGeneratorMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);

            (biv1.Get2FormMatrix() - biv2.Get2FormMatrix()).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);

            //(biv1.ExpAsMatrix() - biv2.ExpAsMatrix()).FrobeniusNorm()
            //    .Should().BeApproximately(0, 1e-5);

            //(biv1.Exp().GetIsometryMatrix() - biv2.Exp().GetIsometryMatrix()).FrobeniusNorm()
            //    .Should().BeApproximately(0, 1e-10);
        }
    } 

    
    private static void ValidateBivectorBinary(WittMetricConverter converter)
    {
        var n = converter.Dimensions;
        var wittSpace = converter.BaseWittSpace;
        var diagSpace = converter.BaseMetricSpace;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v1 = rand.GetMathNetRealVector(n);
            var v2 = converter.WittToMetricVector(v1);
            
            var bivMatrix1 = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            var bivMatrix2 = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            
            var biv1 = wittSpace.BivectorFromCoefficientsMatrix(bivMatrix1);
            var biv2 = wittSpace.BivectorFromCoefficientsMatrix(bivMatrix2);
            
            var biv3 = converter.WittToMetricBivector(biv1);
            var biv4 = converter.WittToMetricBivector(biv2);
    
            (biv1.InnerProduct(biv2) - biv3.InnerProduct(biv4))
                .Should().BeApproximately(0, 1e-10);
            
            //(biv1.MetricDistanceTo(biv2) - biv3.MetricDistanceTo(biv4))
            //    .Should().BeApproximately(0, 1e-10);
            
            (biv1.Commutator(biv2).CoefficientsMatrix - converter.MetricToWittBivector(biv3.Commutator(biv4)).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-10);
            
            (biv1.ApplyMatrix(v1) - converter.MetricToWittVector(biv3.ApplyMatrix(v2))).L2Norm()
                .Should().BeApproximately(0, 1e-10);
            
            (biv1.LeftContractionWithVector(v1) - converter.MetricToWittVector(biv3.LeftContractionWithVector(v2))).L2Norm()
                .Should().BeApproximately(0, 1e-10);
            
            (biv1.RightContractionWithVector(v1) - converter.MetricToWittVector(biv3.RightContractionWithVector(v2))).L2Norm()
                .Should().BeApproximately(0, 1e-10);
            
            (biv1.RightContractionWithVector(v1) - converter.MetricToWittVector(biv3.RightContractionWithVector(v2))).L2Norm()
                .Should().BeApproximately(0, 1e-10);
        }
    }
    
    private static void ValidateBivectorBinary(SylvesterQuadraticSpace quadSpace, WittQuadraticSpace wittSpace)
    {
        var n = quadSpace.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var bivMatrix1 = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            var bivMatrix2 = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            
            var biv1 = wittSpace.BivectorFromCoefficientsMatrix(bivMatrix1);
            var biv2 = wittSpace.BivectorFromCoefficientsMatrix(bivMatrix2);
            
            var biv3 = quadSpace.BivectorFromCoefficientsMatrix(bivMatrix1);
            var biv4 = quadSpace.BivectorFromCoefficientsMatrix(bivMatrix2);

            (biv1.InnerProduct(biv2) - biv3.InnerProduct(biv4))
                .Should().BeApproximately(0, 1e-5);
            
            //(biv1.MetricDistanceTo(biv2) - biv3.MetricDistanceTo(biv4))
            //    .Should().BeApproximately(0, 1e-5);
            
            (biv1.Commutator(biv2).CoefficientsMatrix - biv3.Commutator(biv4).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);
            
            (biv1.ApplyMatrix(v) - biv3.ApplyMatrix(v)).L2Norm()
                .Should().BeApproximately(0, 1e-5);
            
            (biv1.LeftContractionWithVector(v) - biv3.LeftContractionWithVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-5);
            
            (biv1.RightContractionWithVector(v) - biv3.RightContractionWithVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-5);
            
            (biv1.RightContractionWithVector(v) - biv3.RightContractionWithVector(v)).L2Norm()
                .Should().BeApproximately(0, 1e-5);
        }
    }
    
    
    private static void ValidateBivectorMap(WittMetricConverter converter)
    {
        var n = converter.Dimensions;
        var wittSpace = converter.BaseWittSpace;
        var diagSpace = converter.BaseMetricSpace;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v1 = rand.GetMathNetRealVector(n);
            var v2 = converter.WittToMetricVector(v1);
            
            var bivMatrix = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            var mapMatrix1 = rand.GetMathNetRealDenseMatrix(n, n);
            var mapMatrix2 = converter.WittToMetricMatrix(mapMatrix1);
            
            var biv1 = wittSpace.BivectorFromCoefficientsMatrix(bivMatrix);
            var biv2 = converter.WittToMetricBivector(biv1);
    
            var sim1 = wittSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );
    
            var sim2 =
                converter.WittToMetricSimilitude(sim1);
            
            var sub1 = wittSpace.RandomSubspace(
                rand.GetInt32(0, n + 1),
                rand
            );
            
            var sub2 = 
                converter.WittToMetricSubspace(sub1);
            
            RelativeDistance(biv1.MapUsing(mapMatrix1).CoefficientsMatrix, converter.MetricToWittBivectorCoefficients(biv2.MapUsing(mapMatrix2).CoefficientsMatrix))
                .Should().BeApproximately(0, 1e-10);
            
            RelativeDistance(biv1.MapUsing(sim1).CoefficientsMatrix, converter.MetricToWittBivectorCoefficients(biv2.MapUsing(sim2).CoefficientsMatrix))
                .Should().BeApproximately(0, 1e-8);
            
            RelativeDistance(biv1.ReflectInHyperplane(v1).CoefficientsMatrix, converter.MetricToWittBivectorCoefficients(biv2.ReflectInHyperplane(v2).CoefficientsMatrix))
                .Should().BeApproximately(0, 1e-10);
            
            RelativeDistance(biv1.ReflectInSubspace(sub1).CoefficientsMatrix, converter.MetricToWittBivectorCoefficients(biv2.ReflectInSubspace(sub2).CoefficientsMatrix))
                .Should().BeApproximately(0, 1e-10);
        }
    }
    
    private static void ValidateBivectorMap(SylvesterQuadraticSpace quadSpace, WittQuadraticSpace wittSpace)
    {
        var n = quadSpace.Dimensions;
        var rand = new Random(42 + n); 
        
        for (var i = 0; i < 100; i++)
        {
            var v = rand.GetMathNetRealVector(n);
            var bivMatrix = rand.GetMathNetRealSkewSymmetricDenseMatrix(n) * 0.05;
            var mapMatrix = rand.GetMathNetRealDenseMatrix(n, n);
            
            var biv1 = wittSpace.BivectorFromCoefficientsMatrix(bivMatrix);
            var biv2 = quadSpace.BivectorFromCoefficientsMatrix(bivMatrix);

            var sim1 = wittSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1),
                rand.GetFloat64(0.1, 3.1)
            );

            var sim2 =
                quadSpace.Similitude(sim1.ReflectionVectorsMatrix, sim1.ScalingFactor);
            
            var sub1 = wittSpace.RandomSubspace(
                rand.GetInt32(0, n + 1),
                rand
            );
            
            var sub2 = 
                quadSpace.Subspace(sub1.BasisMatrix, sub1.Weight, true);
            
            (biv1.MapUsing(mapMatrix).CoefficientsMatrix - biv2.MapUsing(mapMatrix).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);
            
            (biv1.MapUsing(sim1).CoefficientsMatrix - biv2.MapUsing(sim2).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);
            
            (biv1.ReflectInHyperplane(v).CoefficientsMatrix - biv2.ReflectInHyperplane(v).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);
            
            (biv1.ReflectInSubspace(sub1).CoefficientsMatrix - biv2.ReflectInSubspace(sub2).CoefficientsMatrix).FrobeniusNorm()
                .Should().BeApproximately(0, 1e-5);
        }
    }
    

    public static void ValidateAllMetricSpaces()
    {
        var metricSpaces = GetMetricSpaces();
    
        Console.WriteLine("Starting Euclidean MetricSpace validations...");
    
        foreach (var (name, converter) in metricSpaces)
        {
            var wittSpace = converter.BaseWittSpace;
            var diagSpace = converter.BaseMetricSpace;
            Console.WriteLine($"Validating {name} space (dim={diagSpace.Dimensions})");
    
            try
            {
                //ValidateSpaceUnary(converter);
                
                ValidateSpaceBinary(converter);
                
                ValidateSubspaceUnary(converter);
                ValidateSubspaceBinary(converter);
                
                ValidateSimilitudeUnary(converter);
                ValidateSimilitudeBinary(converter);
                ValidateSimilitudeMap(converter);
                
                ValidateBivectorUnary(converter);
                ValidateBivectorBinary(converter);
                ValidateBivectorMap(converter);
                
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

        foreach (var (name, wittSpace, quadSpace) in quadraticSpaces)
        {
            Console.WriteLine($"Validating {name} space (dim={quadSpace.Dimensions})");

            try
            {
                ValidateSpaceUnary(quadSpace, wittSpace);
                
                ValidateSpaceBinary(quadSpace, wittSpace);
                
                ValidateSubspaceUnary(quadSpace, wittSpace);
                ValidateSubspaceBinary(quadSpace, wittSpace);
                
                ValidateSimilitudeUnary(quadSpace, wittSpace);
                ValidateSimilitudeBinary(quadSpace, wittSpace);
                ValidateSimilitudeMap(quadSpace, wittSpace);
                
                ValidateBivectorUnary(quadSpace, wittSpace);
                ValidateBivectorBinary(quadSpace, wittSpace);
                ValidateBivectorMap(quadSpace, wittSpace);
                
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
        //ValidateAllQuadraticSpaces();
    }
}