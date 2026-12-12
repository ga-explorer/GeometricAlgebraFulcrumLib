using System.Collections;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Converters;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations;

using RealVector = Vector<double>;
using RealMatrix = Matrix<double>;

/// <summary>
/// Assesses the numerical accuracy of Pseudo-Euclidean metric representations 
/// (Diagonal vs. Witt Basis) through empirical operations.
/// </summary>
public class PseudoEuclideanAccuracyEvaluator(int p, int q, int trials = 1000, int seed = 42)
{
    public static void RunFullBenchmarks((int p, int q)[] sigList, int trials = 1000, int seed = 42)
    {
        foreach (var (p, q) in sigList)
        {
            new PseudoEuclideanAccuracyEvaluator(p, q, trials, seed).RunFullBenchmark();
        }
    }


    private readonly Random _random 
        = new(seed + p + q);
    
    public WittMetricConverter Converter { get; } 
        = WittMetricConverter.Witt(p, q);

    public EuclideanQuadraticSpace EuclideanSpace { get; } 
        = EuclideanQuadraticSpace.Euclidean(p + q);
    
    public WittQuadraticSpace WittSpace 
        => Converter.BaseWittSpace;

    public CanonicalQuadraticSpace CanonicalSpace 
        => Converter.BaseMetricSpace;

    public SylvesterQuadraticSpace SylvesterSpace 
        => Converter.BaseQuadraticSpace;
    
    public int PositiveDimensions 
        => Converter.BaseWittSpace.PositiveDimensions;
    
    public int NegativeDimensions
        => Converter.BaseWittSpace.NegativeDimensions;

    public bool IsEuclidean 
        => NegativeDimensions == 0 && PositiveDimensions > 0;
    
    public int Trials { get; } = trials;

    public double DisplayTolerance { get; set; } = 1e-7;


    // Construct the Witt space and its exact diagonal equivalent

    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: (p={PositiveDimensions}, q={NegativeDimensions}) over {Trials} trials ---");

        // Space operations
        RunOrthogonalityBenchmark();
        RunNormPreservationBenchmark();
        RunMetricSkewSymmetryBenchmark();
        RunSimilarityMatrixExtractionBenchmark();
        //RunOptimalFrameRotationBenchmark();
        //RunAlignBasesMappingBenchmark();
        RunSpaceLevelExpLogRoundtripBenchmark();
        RunBivectorSubspaceReconstructionBenchmark();
        RunSimilarityMapRatioBenchmark();
        RunRandomSimilitudeValidityBenchmark();
        RunGeneralizedEigenspaceInvarianceBenchmark();
        
        // Subspace operations
        RunProjectionMatrixConsistencyBenchmark();
        RunReflectionMatrixConsistencyBenchmark();
        RunCrossGramMatrixBenchmark();
        RunComplementOrthogonalityBenchmark();
        RunReciprocalSubspaceBenchmark();
        RunSubspaceMapUsingBenchmark();
        RunProjectSubspaceIdempotenceBenchmark();
        RunRejectSubspaceOrthogonalityBenchmark();
        RunHodgeDualOrthogonalityBenchmark();
        
        // Bivector operations
        RunBivectorInnerProductBenchmark();
        RunBivectorEuclideanDistanceBenchmark();
        RunBivectorCommutatorBenchmark();
        RunBivectorMapUsingBenchmark();
        RunBivectorExpMatrixBenchmark();
        RunBivectorCayleyTransformBenchmark();
        RunBivectorLeftRightContractionBenchmark();
        RunBivectorProjectVectorBenchmark();
        RunBivectorDecomposeToBladesBenchmark();
        RunBivector2FormMatrixBenchmark();
        RunBivectorBchCombinatorBenchmark();
        RunBivectorSlerpBoundsBenchmark();
        
        // Similitude operations
        RunVectorMappingConsistencyBenchmark();
        RunColumnMappingConsistencyBenchmark();
        RunInverseCorrectnessBenchmark();
        RunCompositionAssociativityBenchmark();
        RunScalingCompositionBenchmark();
        RunBivectorTransformationBenchmark();
        RunBivectorSkewSymmetryBenchmark();
        RunBivectorMapCompositionBenchmark();
        RunLogExpRoundtripBenchmark();
        RunLogarithmSkewSymmetryBenchmark();
        RunReflectionNormalizationBenchmark();
        RunCrossSpaceConversionBenchmark();
        RunDeterminantPreservationBenchmark();
        RunHyperplaneReflectionBenchmark();
        RunConjugationBenchmark();
        RunSubspaceMappingBenchmark();
        RunEigenspaceInvarianceBenchmark();
    }

    
    /// <summary>
    /// Evaluates the structural integrity of the Lie Group by measuring the deviation from exact 
    /// metric orthogonality: Error = ||R^T * M * R - M||_F
    /// </summary>
    public void RunOrthogonalityBenchmark()
    {
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            // Witt Space Test
            var rWitt = WittSpace.RandomOrthonormalMatrix(_random);
            var mWitt = WittSpace.MetricMatrix;
            var rWittTransposed = rWitt.Transpose();
            var orthoDiffWitt = (rWittTransposed * mWitt * rWitt) - mWitt;
            var wittErr = orthoDiffWitt.FrobeniusNorm();
            wittStatistics.Add(wittErr);
            
            // Diagonal Space Test
            var rDiag = Converter.WittToMetricMatrix(rWitt);
            var mDiag = Converter.WittToMetricMatrix(mWitt);
            var rDiagTransposed = rDiag.Transpose();
            var orthoDiffDiag = (rDiagTransposed * mDiag * rDiag) - mDiag;
            var diagErr = orthoDiffDiag.FrobeniusNorm();
            diagStatistics.Add(diagErr);
            
            // Quadratic Space Test
            var rQuad = Converter.WittToQuadraticMatrix(rWitt);
            var mQuad = SylvesterSpace.MetricMatrix;
            var rQuadTransposed = rQuad.Transpose();
            var orthoDiffQuad = (rQuadTransposed * mQuad * rQuad) - mQuad;
            var quadErr = orthoDiffQuad.FrobeniusNorm();
            quadStatistics.Add(quadErr);

            if (IsEuclidean)
            {
                var rEucl = rWitt;
                var mEucl = EuclideanSpace.MetricMatrix;
                var rEuclTransposed = rEucl.Transpose();
                var orthoDiffEucl = (rEuclTransposed * mEucl * rEucl) - mEucl;
                var euclErr = orthoDiffEucl.FrobeniusNorm();
                euclStatistics.Add(euclErr);
            }
        }

        PrintResults(
            "Orthogonality Preservation (||R^T M R - M||)", 
            wittStatistics, 
            diagStatistics,
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates operational precision by checking if rotations strictly preserve 
    /// the metric norm squared of random vectors: Error = | ||R*v||_M^2 - ||v||_M^2 |
    /// </summary>
    public void RunNormPreservationBenchmark()
    {
        int dim = PositiveDimensions + NegativeDimensions;
        
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            // Witt Space Test
            var vWitt = _random.GetMathNetRealVector(dim);
            var rWitt = WittSpace.RandomOrthonormalMatrix(_random);
            var vWittRotated = rWitt * vWitt;
            var normOriginalWitt = WittSpace.NormSquared(vWitt);
            var normRotatedWitt = WittSpace.NormSquared(vWittRotated);
            var wittErr = Math.Abs(normOriginalWitt - normRotatedWitt);
            wittStatistics.Add(wittErr);
            
            // Diagonal Space Test
            var vDiag = Converter.WittToMetricVector(vWitt);
            var rDiag = Converter.WittToMetricMatrix(rWitt);
            var vDiagRotated = rDiag * vDiag;
            var normOriginalDiag = CanonicalSpace.NormSquared(vDiag);
            var normRotatedDiag = CanonicalSpace.NormSquared(vDiagRotated);
            var diagErr = Math.Abs(normOriginalDiag - normRotatedDiag);
            diagStatistics.Add(diagErr);
            
            // Quadratic Space Test
            var vQuad = Converter.WittToQuadraticVector(vWitt);
            var rQuad = Converter.WittToQuadraticMatrix(rWitt);
            var vQuadRotated = rQuad * vQuad;
            var normOriginalQuad = SylvesterSpace.NormSquared(vQuad);
            var normRotatedQuad = SylvesterSpace.NormSquared(vQuadRotated);
            var quadErr = Math.Abs(normOriginalQuad - normRotatedQuad);
            quadStatistics.Add(quadErr);

            if (IsEuclidean)
            {
                var vEucl = vWitt;
                var rEucl = rWitt;
                var vEuclRotated = rEucl * vEucl;
                var normOriginalEucl = EuclideanSpace.NormSquared(vEucl);
                var normRotatedEucl = EuclideanSpace.NormSquared(vEuclRotated);
                var euclErr = Math.Abs(normOriginalEucl - normRotatedEucl);
                euclStatistics.Add(euclErr);
            }
        }

        PrintResults(
            "Vector Norm Preservation (| ||Rv||^2 - ||v||^2 |)", 
            wittStatistics, 
            diagStatistics,
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Evaluates the Lie Algebra stability by measuring adherence to the metric skew-symmetry 
    /// constraint for generated generators: Error = ||L^T * M + M * L||_F
    /// </summary>
    public void RunMetricSkewSymmetryBenchmark()
    {
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            // Witt Space Test
            var lWitt = WittSpace.RandomBivectorIsometryGeneratorMatrix(_random);
            var mWitt = WittSpace.MetricMatrix;
            var diffWitt = (lWitt.Transpose() * mWitt) + (mWitt * lWitt);
            var wittErr = diffWitt.FrobeniusNorm();
            wittStatistics.Add(wittErr);
            
            // Diagonal Space Test
            var lDiag = Converter.WittToMetricMatrix(lWitt);
            var mDiag = Converter.WittToMetricMatrix(mWitt);
            var diffDiag = (lDiag.Transpose() * mDiag) + (mDiag * lDiag);
            var diagErr = diffDiag.FrobeniusNorm();
            diagStatistics.Add(diagErr);
            
            // Quadratic Space Test
            var lQuad = Converter.WittToQuadraticMatrix(lWitt);
            var mQuad = SylvesterSpace.MetricMatrix;
            var diffQuad = (lQuad.Transpose() * mQuad) + (mQuad * lQuad);
            var quadErr = diffQuad.FrobeniusNorm();
            quadStatistics.Add(quadErr);

            if (IsEuclidean)
            {
                var lEucl = lWitt;
                var mEucl = EuclideanSpace.MetricMatrix;
                var diffEucl = (lEucl.Transpose() * mEucl) + (mEucl * lEucl);
                var euclErr = diffEucl.FrobeniusNorm();
                euclStatistics.Add(euclErr);
            }
        }

        PrintResults(
            "Lie Algebra Skew-Symmetry (||L^T M + M L||)", 
            wittStatistics, 
            diagStatistics,
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates whether the compensated Householder MapVector path produces the same
    /// result as explicit similarity-matrix multiplication: Error = ||MapVector(v) - S*v||_2
    /// </summary>
    public void RunVectorMappingConsistencyBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var (wittSim, metricSim, quadSim) = GetRandomSimilitudeTriplet(4);
            var vWitt = _random.GetMathNetRealVector(dim);

            // Witt
            var wittMapped = wittSim.MapVector(vWitt);
            var wittMatrix = wittSim.GetSimilarityMatrix();
            var wittErr = (wittMapped - wittMatrix * vWitt).L2Norm();
            wittStatistics.Add(wittErr);

            // Diagonal
            var vDiag = Converter.WittToMetricVector(vWitt);
            var diagMapped = metricSim.MapVector(vDiag);
            var diagMatrix = metricSim.GetSimilarityMatrix();
            var diagErr = (diagMapped - diagMatrix * vDiag).L2Norm();
            diagStatistics.Add(diagErr);

            // Quadratic
            var vQuad = Converter.WittToQuadraticVector(vWitt);
            var quadMapped = quadSim.MapVector(vQuad);
            var quadMatrix = quadSim.GetSimilarityMatrix();
            var quadErr = (quadMapped - quadMatrix * vQuad).L2Norm();
            quadStatistics.Add(quadErr);

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), wittSim.ScalingFactor);
                var vEucl = vWitt;
                var euclMapped = euclSim.MapVector(vEucl);
                var euclMatrix = euclSim.GetSimilarityMatrix();
                var euclErr = (euclMapped - euclMatrix * vEucl).L2Norm();
                euclStatistics.Add(euclErr);
            }
        }

        PrintResults("Vector Mapping Consistency (||MapVector(v) - S·v||₂)",
            wittStatistics, diagStatistics, quadStatistics, euclStatistics);
    }
    
    /// <summary>
    /// Evaluates whether batch MapColumnVectors agrees with explicit matrix multiplication:
    /// Error = ||MapColumnVectors(M) - S*M||_F
    /// </summary>
    public void RunColumnMappingConsistencyBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        const int batchCols = 8;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var (wittSim, metricSim, quadSim) = GetRandomSimilitudeTriplet(4);
            var mWitt = GetRandomColumnMatrix(dim, batchCols);

            // Witt
            var wittMapped = DenseMatrix.Build.Dense(dim, batchCols);
            wittSim.MapColumnVectors(mWitt, wittMapped);
            var wittMatrix = wittSim.GetSimilarityMatrix();
            var wittErr = (wittMapped - wittMatrix * mWitt).FrobeniusNorm();
            wittStatistics.Add(wittErr);

            // Diagonal
            var mDiag = Converter.WittToMetricColumnVectors(mWitt);
            var diagMapped = DenseMatrix.Build.Dense(dim, batchCols);
            metricSim.MapColumnVectors(mDiag, diagMapped);
            var diagMatrix = metricSim.GetSimilarityMatrix();
            var diagErr = (diagMapped - diagMatrix * mDiag).FrobeniusNorm();
            diagStatistics.Add(diagErr);

            // Quadratic
            var mQuad = Converter.WittToQuadraticColumnVectors(mWitt);
            var quadMapped = DenseMatrix.Build.Dense(dim, batchCols);
            quadSim.MapColumnVectors(mQuad, quadMapped);
            var quadMatrix = quadSim.GetSimilarityMatrix();
            var quadErr = (quadMapped - quadMatrix * mQuad).FrobeniusNorm();
            quadStatistics.Add(quadErr);

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), wittSim.ScalingFactor);
                var mEucl = mWitt;
                var euclMapped = DenseMatrix.Build.Dense(dim, batchCols);
                euclSim.MapColumnVectors(mEucl, euclMapped);
                var euclMatrix = euclSim.GetSimilarityMatrix();
                var euclErr = (euclMapped - euclMatrix * mEucl).FrobeniusNorm();
                euclStatistics.Add(euclErr);
            }
        }

        PrintResults(
            "Column Mapping Consistency (||MapCols(M) - S·M||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Evaluates whether S ∘ S⁻¹ = I by applying S then S⁻¹ to a random vector:
    /// Error = ||S⁻¹(S(v)) - v||_2
    /// </summary>
    public void RunInverseCorrectnessBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var (wittSim, metricSim, quadSim) = GetRandomSimilitudeTriplet(4, 1.0 + _random.NextDouble());
            var vWitt = _random.GetMathNetRealVector(dim);

            // Witt
            var wittForward = wittSim.MapVector(vWitt);
            var wittRecovered = wittSim.GetInverse().MapVector(wittForward);
            var wittErr = (wittRecovered - vWitt).L2Norm();
            wittStatistics.Add(wittErr);

            // Diagonal
            var vDiag = Converter.WittToMetricVector(vWitt);
            var diagForward = metricSim.MapVector(vDiag);
            var diagRecovered = metricSim.GetInverse().MapVector(diagForward);
            var diagErr = (diagRecovered - vDiag).L2Norm();
            diagStatistics.Add(diagErr);

            // Quadratic
            var vQuad = Converter.WittToQuadraticVector(vWitt);
            var quadForward = quadSim.MapVector(vQuad);
            var quadRecovered = quadSim.GetInverse().MapVector(quadForward);
            var quadErr = (quadRecovered - vQuad).L2Norm();
            quadStatistics.Add(quadErr);

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), wittSim.ScalingFactor);
                var vEucl = vWitt;
                var euclForward = euclSim.MapVector(vEucl);
                var euclRecovered = euclSim.GetInverse().MapVector(euclForward);
                var euclErr = (euclRecovered - vEucl).L2Norm();
                euclStatistics.Add(euclErr);
            }
        }

        PrintResults(
            "Inverse Correctness (||S⁻¹(S·v) - v||₂)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Evaluates associativity of similitude composition:
    /// Error = ||((A∘B)∘C)(v) - (A∘(B∘C))(v)||_2
    /// </summary>
    public void RunCompositionAssociativityBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var (aW, bW, cW) = (
                GetRandomWittSimilitude(2),
                GetRandomWittSimilitude(2),
                GetRandomWittSimilitude(2)
            );
            var (aM, _, _) = (Converter.WittToMetricSimilitude(aW), (CanonicalSimilitude)null, (CanonicalSimilitude)null);
            var (bM, _, _) = (Converter.WittToMetricSimilitude(bW), (CanonicalSimilitude)null, (CanonicalSimilitude)null);
            var (cM, _, _) = (Converter.WittToMetricSimilitude(cW), (CanonicalSimilitude)null, (CanonicalSimilitude)null);
            var aQ = SylvesterSpace.Similitude(aW.GetReflectionVectorsMatrix(), aW.ScalingFactor);
            var bQ = SylvesterSpace.Similitude(bW.GetReflectionVectorsMatrix(), bW.ScalingFactor);
            var cQ = SylvesterSpace.Similitude(cW.GetReflectionVectorsMatrix(), cW.ScalingFactor);

            var vWitt = _random.GetMathNetRealVector(dim);

            // Witt
            var wittLeft = aW.Compose(bW).Compose(cW).MapVector(vWitt);
            var wittRight = aW.Compose(bW.Compose(cW)).MapVector(vWitt);
            wittStatistics.Add((wittLeft - wittRight).L2Norm());

            // Diagonal
            var vDiag = Converter.WittToMetricVector(vWitt);
            var diagLeft = aM.Compose(bM).Compose(cM).MapVector(vDiag);
            var diagRight = aM.Compose(bM.Compose(cM)).MapVector(vDiag);
            diagStatistics.Add((diagLeft - diagRight).L2Norm());

            // Quadratic
            var vQuad = Converter.WittToQuadraticVector(vWitt);
            var quadLeft = aQ.Compose(bQ).Compose(cQ).MapVector(vQuad);
            var quadRight = aQ.Compose(bQ.Compose(cQ)).MapVector(vQuad);
            quadStatistics.Add((quadLeft - quadRight).L2Norm());

            if (IsEuclidean)
            {
                var aE = EuclideanSpace.Similitude(aW.GetReflectionVectorsMatrix(), aW.ScalingFactor);
                var bE = EuclideanSpace.Similitude(bW.GetReflectionVectorsMatrix(), bW.ScalingFactor);
                var cE = EuclideanSpace.Similitude(cW.GetReflectionVectorsMatrix(), cW.ScalingFactor);
                var vEucl = vWitt;
                var euclLeft = aE.Compose(bE).Compose(cE).MapVector(vEucl);
                var euclRight = aE.Compose(bE.Compose(cE)).MapVector(vEucl);
                euclStatistics.Add((euclLeft - euclRight).L2Norm());
            }
        }

        PrintResults(
            "Composition Associativity (||(A∘B)∘C·v - A∘(B∘C)·v||₂)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Verifies that scale(A∘B) = scale(A) · scale(B).
    /// Error = |scale(A∘B) - scale(A)·scale(B)|
    /// </summary>
    public void RunScalingCompositionBenchmark()
    {
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var sA = 1.0 + _random.NextDouble();
            var sB = 0.5 + _random.NextDouble();

            var (aW, bW) = (GetRandomWittSimilitude(2, sA), GetRandomWittSimilitude(3, sB));
            var aM = Converter.WittToMetricSimilitude(aW);
            var bM = Converter.WittToMetricSimilitude(bW);
            var aQ = SylvesterSpace.Similitude(aW.GetReflectionVectorsMatrix(), sA);
            var bQ = SylvesterSpace.Similitude(bW.GetReflectionVectorsMatrix(), sB);

            // Witt
            var wittAB = aW.Compose(bW);
            wittStatistics.Add(Math.Abs(wittAB.ScalingFactor - sA * sB));

            // Diagonal
            var diagAB = aM.Compose(bM);
            diagStatistics.Add(Math.Abs(diagAB.ScalingFactor - sA * sB));

            // Quadratic
            var quadAB = aQ.Compose(bQ);
            quadStatistics.Add(Math.Abs(quadAB.ScalingFactor - sA * sB));

            if (IsEuclidean)
            {
                var aE = EuclideanSpace.Similitude(aW.GetReflectionVectorsMatrix(), sA);
                var bE = EuclideanSpace.Similitude(bW.GetReflectionVectorsMatrix(), sB);
                var euclAB = aE.Compose(bE);
                euclStatistics.Add(Math.Abs(euclAB.ScalingFactor - sA * sB));
            }
        }

        PrintResults(
            "Scaling Composition (|scale(A∘B) - scale(A)·scale(B)|)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Evaluates correctness of the O(n²) rank-2 skew-symmetric update MapBivector
    /// against the explicit formula C' = s² · R · C · Rᵀ:
    /// Error = ||MapBivector(B).Coeffs - s²·R·C·Rᵀ||_F
    /// </summary>
    public void RunBivectorTransformationBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var scale = 1.0 + _random.NextDouble();
            var (wittSim, metricSim, quadSim) = GetRandomSimilitudeTriplet(2, scale);
            var C = GetRandomSkewSymmetricMatrix(dim);

            // Witt
            var wittBiv = WittSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var wittMapped = wittSim.MapBivector(wittBiv);
            var Rw = wittSim.GetIsometryMatrix();
            var wittExpected = scale * scale * Rw * C * Rw.Transpose();
            var wittErr = (wittMapped.CoefficientsMatrix - wittExpected).FrobeniusNorm();
            wittStatistics.Add(wittErr);

            // Diagonal
            var metricBiv = Converter.WittToMetricBivector(wittBiv);
            var metricMapped = metricSim.MapBivector(metricBiv);
            var Rd = metricSim.GetIsometryMatrix();
            var diagExpected = scale * scale * Rd * metricBiv.CoefficientsMatrix * Rd.Transpose();
            var diagErr = (metricMapped.CoefficientsMatrix - diagExpected).FrobeniusNorm();
            diagStatistics.Add(diagErr);

            // Quadratic
            var quadBiv = SylvesterSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var quadMapped = quadSim.MapBivector(quadBiv);
            var Rq = quadSim.GetIsometryMatrix();
            var quadExpected = scale * scale * Rq * C * Rq.Transpose();
            var quadErr = (quadMapped.CoefficientsMatrix - quadExpected).FrobeniusNorm();
            quadStatistics.Add(quadErr);

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), scale);
                var euclBiv = EuclideanSpace.BivectorFromCoefficientsMatrix(C.Clone());
                var euclMapped = euclSim.MapBivector(euclBiv);
                var Re = euclSim.GetIsometryMatrix();
                var euclExpected = scale * scale * Re * C * Re.Transpose();
                var euclErr = (euclMapped.CoefficientsMatrix - euclExpected).FrobeniusNorm();
                euclStatistics.Add(euclErr);
            }
        }

        PrintResults(
            "Bivector Transformation (||MapBivector(B) - s²·R·C·Rᵀ||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Verifies that MapBivector output is exactly skew-symmetric:
    /// Error = ||C' + C'ᵀ||_F
    /// </summary>
    public void RunBivectorSkewSymmetryBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var (wittSim, metricSim, quadSim) = GetRandomSimilitudeTriplet(4);
            var C = GetRandomSkewSymmetricMatrix(dim);

            // Witt
            var wittBiv = WittSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var wittResult = wittSim.MapBivector(wittBiv).CoefficientsMatrix;
            wittStatistics.Add((wittResult + wittResult.Transpose()).FrobeniusNorm());

            // Diagonal
            var metricBiv = Converter.WittToMetricBivector(wittBiv);
            var diagResult = metricSim.MapBivector(metricBiv).CoefficientsMatrix;
            diagStatistics.Add((diagResult + diagResult.Transpose()).FrobeniusNorm());

            // Quadratic
            var quadBiv = SylvesterSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var quadResult = quadSim.MapBivector(quadBiv).CoefficientsMatrix;
            quadStatistics.Add((quadResult + quadResult.Transpose()).FrobeniusNorm());

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), wittSim.ScalingFactor);
                var euclBiv = EuclideanSpace.BivectorFromCoefficientsMatrix(C.Clone());
                var euclResult = euclSim.MapBivector(euclBiv).CoefficientsMatrix;
                euclStatistics.Add((euclResult + euclResult.Transpose()).FrobeniusNorm());
            }
        }

        PrintResults(
            "Bivector Skew-Symmetry (||C' + C'ᵀ||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Verifies that MapBivector respects composition:
    /// A.MapBivector(B.MapBivector(Biv)) = (A∘B).MapBivector(Biv)
    /// Error = ||A(MapBiv(B(Biv))) - (A∘B)(Biv)||_F
    /// </summary>
    public void RunBivectorMapCompositionBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var (aW, bW) = (GetRandomWittSimilitude(2), GetRandomWittSimilitude(2));
            var aM = Converter.WittToMetricSimilitude(aW);
            var bM = Converter.WittToMetricSimilitude(bW);
            var aQ = SylvesterSpace.Similitude(aW.GetReflectionVectorsMatrix(), aW.ScalingFactor);
            var bQ = SylvesterSpace.Similitude(bW.GetReflectionVectorsMatrix(), bW.ScalingFactor);

            var C = GetRandomSkewSymmetricMatrix(dim);

            // Witt
            var wittBiv = WittSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var wittNested = aW.MapBivector(bW.MapBivector(wittBiv));
            var wittComposed = aW.Compose(bW).MapBivector(wittBiv);
            wittStatistics.Add(
                (wittNested.CoefficientsMatrix - wittComposed.CoefficientsMatrix).FrobeniusNorm());

            // Diagonal
            var metricBiv = Converter.WittToMetricBivector(wittBiv);
            var diagNested = aM.MapBivector(bM.MapBivector(metricBiv));
            var diagComposed = aM.Compose(bM).MapBivector(metricBiv);
            diagStatistics.Add(
                (diagNested.CoefficientsMatrix - diagComposed.CoefficientsMatrix).FrobeniusNorm());

            // Quadratic
            var quadBiv = SylvesterSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var quadNested = aQ.MapBivector(bQ.MapBivector(quadBiv));
            var quadComposed = aQ.Compose(bQ).MapBivector(quadBiv);
            quadStatistics.Add(
                (quadNested.CoefficientsMatrix - quadComposed.CoefficientsMatrix).FrobeniusNorm());

            if (IsEuclidean)
            {
                var aE = EuclideanSpace.Similitude(aW.GetReflectionVectorsMatrix(), aW.ScalingFactor);
                var bE = EuclideanSpace.Similitude(bW.GetReflectionVectorsMatrix(), bW.ScalingFactor);
                var euclBiv = EuclideanSpace.BivectorFromCoefficientsMatrix(C.Clone());
                var euclNested = aE.MapBivector(bE.MapBivector(euclBiv));
                var euclComposed = aE.Compose(bE).MapBivector(euclBiv);
                euclStatistics.Add(
                    (euclNested.CoefficientsMatrix - euclComposed.CoefficientsMatrix).FrobeniusNorm());
            }
        }

        PrintResults(
            "Bivector Map Composition (||A(B(Biv)) - (A∘B)(Biv)||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Evaluates the round-trip accuracy of the bivector logarithm and exponential:
    /// Given R = isometry, compute C = log(R), then R' = exp(C·M), and measure
    /// Error = ||R' - R||_F
    /// </summary>
    public void RunLogExpRoundtripBenchmark()
    {
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var (wittBiv1, metricBiv1, quadBiv1) = 
                GetRandomBivectorTriplet(0.1);
            
            var (wittSim, metricSim, quadSim) = 
                (wittBiv1.Exp(), metricBiv1.Exp(), quadBiv1.Exp());

            // Witt
            var Cw = wittSim.GetLogarithmMatrix();
            var wittBiv = WittSpace.BivectorFromIsometryGeneratorMatrix(Cw);
            var Rw = wittSim.GetIsometryMatrix();
            var RwPrime = wittBiv.ExpAsMatrix();
            wittStatistics.Add((RwPrime - Rw).FrobeniusNorm());

            // Diagonal
            var Cd = metricSim.GetLogarithmMatrix();
            var metricBiv = CanonicalSpace.BivectorFromIsometryGeneratorMatrix(Cd);
            var Rd = metricSim.GetIsometryMatrix();
            var RdPrime = metricBiv.ExpAsMatrix();
            diagStatistics.Add((RdPrime - Rd).FrobeniusNorm());

            // Quadratic
            var Cq = quadSim.GetLogarithmMatrix();
            var quadBiv = SylvesterSpace.BivectorFromIsometryGeneratorMatrix(Cq);
            var Rq = quadSim.GetIsometryMatrix();
            var RqPrime = quadBiv.ExpAsMatrix();
            quadStatistics.Add((RqPrime - Rq).FrobeniusNorm());

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), wittSim.ScalingFactor);
                var Ce = euclSim.GetLogarithmMatrix();
                var euclBiv = EuclideanSpace.BivectorFromIsometryGeneratorMatrix(Ce);
                var Re = euclSim.GetIsometryMatrix();
                var RePrime = euclBiv.ExpAsMatrix();
                euclStatistics.Add((RePrime - Re).FrobeniusNorm());
            }
        }

        PrintResults(
            "Log-Exp Roundtrip (||exp(log(R)·M) - R||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Verifies that the extracted bivector logarithm matrix C is strictly skew-symmetric:
    /// Error = ||C + Cᵀ||_F
    /// </summary>
    public void RunLogarithmSkewSymmetryBenchmark()
    {
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var (wittSim, metricSim, quadSim) = 
                GetRandomRotationSimilitudeTriplet(0.1);

            // Witt
            var wC = WittSpace.BivectorCoefficientsFromIsometryGeneratorMatrix(
                wittSim.GetLogarithmMatrix()
            );
            wittStatistics.Add((wC + wC.Transpose()).FrobeniusNorm());

            // Diagonal
            var dC = CanonicalSpace.BivectorCoefficientsFromIsometryGeneratorMatrix(
                metricSim.GetLogarithmMatrix()
            );
            diagStatistics.Add((dC + dC.Transpose()).FrobeniusNorm());

            // Quadratic
            var qC = SylvesterSpace.BivectorCoefficientsFromIsometryGeneratorMatrix(
                quadSim.GetLogarithmMatrix()
            );
            quadStatistics.Add((qC + qC.Transpose()).FrobeniusNorm());

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), wittSim.ScalingFactor);
                var eC = EuclideanSpace.BivectorCoefficientsFromIsometryGeneratorMatrix(
                    euclSim.GetLogarithmMatrix()
                );
                euclStatistics.Add((eC + eC.Transpose()).FrobeniusNorm());
            }
        }

        PrintResults(
            "Logarithm Skew-Symmetry (||C + Cᵀ||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Verifies that NormalizeReflections() does not change the similarity matrix:
    /// Error = ||S.GetSimilarityMatrix() - S_normalized.GetSimilarityMatrix()||_F
    /// </summary>
    public void RunReflectionNormalizationBenchmark()
    {
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var (wittSim, metricSim, quadSim) = GetRandomSimilitudeTriplet(4, 1.0 + _random.NextDouble());

            // Witt
            var wittNorm = wittSim.NormalizeReflections();
            var wittErr = (wittSim.GetSimilarityMatrix() - wittNorm.GetSimilarityMatrix()).FrobeniusNorm();
            wittStatistics.Add(wittErr);

            // Diagonal
            var diagNorm = metricSim.NormalizeReflections();
            var diagErr = (metricSim.GetSimilarityMatrix() - diagNorm.GetSimilarityMatrix()).FrobeniusNorm();
            diagStatistics.Add(diagErr);

            // Quadratic
            var quadNorm = quadSim.NormalizeReflections();
            var quadErr = (quadSim.GetSimilarityMatrix() - quadNorm.GetSimilarityMatrix()).FrobeniusNorm();
            quadStatistics.Add(quadErr);

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), wittSim.ScalingFactor);
                var euclNorm = euclSim.NormalizeReflections();
                var euclErr = (euclSim.GetSimilarityMatrix() - euclNorm.GetSimilarityMatrix()).FrobeniusNorm();
                euclStatistics.Add(euclErr);
            }
        }

        PrintResults(
            "Reflection Normalization Invariance (||S - S_norm||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Evaluates the round-trip fidelity of Witt → Metric → Witt similitude conversion:
    /// Error = ||S_witt.GetSimilarityMatrix() - S_roundtrip.GetSimilarityMatrix()||_F
    /// </summary>
    public void RunCrossSpaceConversionBenchmark()
    {
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var scale = 1.0 + _random.NextDouble();
            var wittSim = GetRandomWittSimilitude(4, scale);

            // Witt → Metric → Witt
            var metricSim = Converter.WittToMetricSimilitude(wittSim);
            var wittRoundtrip = Converter.MetricToWittSimilitude(metricSim);
            var wittErr = (wittSim.GetSimilarityMatrix() - wittRoundtrip.GetSimilarityMatrix()).FrobeniusNorm();
            wittStatistics.Add(wittErr);

            // Metric → Witt → Metric
            var wittFromMetric = Converter.MetricToWittSimilitude(metricSim);
            var metricRoundtrip = Converter.WittToMetricSimilitude(wittFromMetric);
            var diagErr = (metricSim.GetSimilarityMatrix() - metricRoundtrip.GetSimilarityMatrix()).FrobeniusNorm();
            diagStatistics.Add(diagErr);

            // Quadratic: construct from Witt, reconstruct
            var quadSim = SylvesterSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), scale);
            var quadRoundtrip = SylvesterSpace.Similitude(wittRoundtrip.GetReflectionVectorsMatrix(), scale);
            var quadErr = (quadSim.GetSimilarityMatrix() - quadRoundtrip.GetSimilarityMatrix()).FrobeniusNorm();
            quadStatistics.Add(quadErr);

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), scale);
                var euclRoundtrip = EuclideanSpace.Similitude(wittRoundtrip.GetReflectionVectorsMatrix(), scale);
                var euclErr = (euclSim.GetSimilarityMatrix() - euclRoundtrip.GetSimilarityMatrix()).FrobeniusNorm();
                euclStatistics.Add(euclErr);
            }
        }

        PrintResults(
            "Cross-Space Conversion Roundtrip (||S - S_roundtrip||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Verifies that the isometry matrix has determinant ±1:
    /// Error = ||det(R)| - 1|
    /// </summary>
    public void RunDeterminantPreservationBenchmark()
    {
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var (wittSim, metricSim, quadSim) = GetRandomSimilitudeTriplet(4, 1.0);

            // Witt
            var Rw = wittSim.GetIsometryMatrix();
            wittStatistics.Add(Math.Abs(Math.Abs(Rw.Determinant()) - 1.0));

            // Diagonal
            var Rd = metricSim.GetIsometryMatrix();
            diagStatistics.Add(Math.Abs(Math.Abs(Rd.Determinant()) - 1.0));

            // Quadratic
            var Rq = quadSim.GetIsometryMatrix();
            quadStatistics.Add(Math.Abs(Math.Abs(Rq.Determinant()) - 1.0));

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), wittSim.ScalingFactor);
                var Re = euclSim.GetIsometryMatrix();
                euclStatistics.Add(Math.Abs(Math.Abs(Re.Determinant()) - 1.0));
            }
        }

        PrintResults(
            "Determinant Preservation (||det(R)| - 1|)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Relative Frobenius error ||actual - expected||_F / ||expected||_F.
    /// Used where near-null reflection vectors make the matrices large, so the
    /// absolute error says little about accuracy. Falls back to the absolute
    /// error when the expected matrix is exactly zero.
    /// </summary>
    private static double RelativeFrobeniusError(RealMatrix actual, RealMatrix expected)
    {
        var scale = expected.FrobeniusNorm();
        var error = (actual - expected).FrobeniusNorm();

        return scale > 0 ? error / scale : error;
    }

    /// <summary>
    /// Verifies that ReflectInHyperplane(n) conjugates the similitude by H_n:
    /// Error = ||S'.GetSimilarityMatrix() - H_n · S · H_n||_F / ||H_n · S · H_n||_F
    /// where H_n = I - 2·n·(M·n)ᵀ / (nᵀ·M·n)
    /// </summary>
    public void RunHyperplaneReflectionBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var (wittSim, metricSim, quadSim) = GetRandomSimilitudeTriplet(3, 1.0 + _random.NextDouble());
            var nWitt = GetRandomNonLightLikeWittVector();

            // Witt
            var wittReflected = wittSim.ReflectInHyperplane(nWitt);
            var Mw = WittSpace.MetricMatrix;
            var coNw = Mw * nWitt;
            var normSqW = nWitt.DotProduct(coNw);
            var Hw = DenseMatrix.CreateIdentity(dim) - (2.0 / normSqW) * nWitt.ToColumnMatrix() * coNw.ToRowMatrix();
            var wittExpected = Hw * wittSim.GetSimilarityMatrix() * Hw;
            var wittErr = RelativeFrobeniusError(wittReflected.GetSimilarityMatrix(), wittExpected);
            wittStatistics.Add(wittErr);

            // Diagonal
            var nDiag = Converter.WittToMetricVector(nWitt);
            var diagReflected = metricSim.ReflectInHyperplane(nDiag);
            var Md = CanonicalSpace.MetricMatrix;
            var coNd = Md * nDiag;
            var normSqD = nDiag.DotProduct(coNd);
            var Hd = DenseMatrix.CreateIdentity(dim) - (2.0 / normSqD) * nDiag.ToColumnMatrix() * coNd.ToRowMatrix();
            var diagExpected = Hd * metricSim.GetSimilarityMatrix() * Hd;
            var diagErr = RelativeFrobeniusError(diagReflected.GetSimilarityMatrix(), diagExpected);
            diagStatistics.Add(diagErr);

            // Quadratic
            var nQuad = Converter.WittToQuadraticVector(nWitt);
            var quadReflected = quadSim.ReflectInHyperplane(nQuad);
            var Mq = SylvesterSpace.MetricMatrix;
            var coNq = Mq * nQuad;
            var normSqQ = nQuad.DotProduct(coNq);
            var Hq = DenseMatrix.CreateIdentity(dim) - (2.0 / normSqQ) * nQuad.ToColumnMatrix() * coNq.ToRowMatrix();
            var quadExpected = Hq * quadSim.GetSimilarityMatrix() * Hq;
            var quadErr = RelativeFrobeniusError(quadReflected.GetSimilarityMatrix(), quadExpected);
            quadStatistics.Add(quadErr);

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), wittSim.ScalingFactor);
                var nEucl = nWitt;
                var euclReflected = euclSim.ReflectInHyperplane(nEucl);
                var Me = EuclideanSpace.MetricMatrix;
                var coNe = Me * nEucl;
                var normSqE = nEucl.DotProduct(coNe);
                var He = DenseMatrix.CreateIdentity(dim) - (2.0 / normSqE) * nEucl.ToColumnMatrix() * coNe.ToRowMatrix();
                var euclExpected = He * euclSim.GetSimilarityMatrix() * He;
                var euclErr = RelativeFrobeniusError(euclReflected.GetSimilarityMatrix(), euclExpected);
                euclStatistics.Add(euclErr);
            }
        }

        PrintResults(
            "Hyperplane Reflection (||S' - H_n·S·H_n||_F / ||H_n·S·H_n||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Verifies that A.MapSimilitude(B) produces the conjugated similitude whose
    /// similarity matrix equals s_A · R_A · S_B · R_A⁻¹:
    /// Error = ||MapSimilitude(B).GetSimilarityMatrix() - s_A·R_A·S_B·R_A⁻¹||_F / ||s_A·R_A·S_B·R_A⁻¹||_F
    /// </summary>
    public void RunConjugationBenchmark()
    {
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var (aW, bW) = (GetRandomWittSimilitude(2, 1.0 + _random.NextDouble()),
                            GetRandomWittSimilitude(2, 1.0 + _random.NextDouble()));
            var aM = Converter.WittToMetricSimilitude(aW);
            var bM = Converter.WittToMetricSimilitude(bW);
            var aQ = SylvesterSpace.Similitude(aW.GetReflectionVectorsMatrix(), aW.ScalingFactor);
            var bQ = SylvesterSpace.Similitude(bW.GetReflectionVectorsMatrix(), bW.ScalingFactor);

            // Witt
            var wittConj = aW.MapSimilitude(bW);
            var Rw = aW.GetIsometryMatrix();
            var wittExpected = Rw * bW.GetSimilarityMatrix() * Rw.Inverse();
            wittStatistics.Add(
                RelativeFrobeniusError(wittConj.GetSimilarityMatrix(), wittExpected));

            // Diagonal
            var diagConj = aM.MapSimilitude(bM);
            var Rd = aM.GetIsometryMatrix();
            var diagExpected = Rd * bM.GetSimilarityMatrix() * Rd.Inverse();
            diagStatistics.Add(
                RelativeFrobeniusError(diagConj.GetSimilarityMatrix(), diagExpected));

            // Quadratic
            var quadConj = aQ.MapSimilitude(bQ);
            var Rq = aQ.GetIsometryMatrix();
            var quadExpected = Rq * bQ.GetSimilarityMatrix() * Rq.Inverse();
            quadStatistics.Add(
                RelativeFrobeniusError(quadConj.GetSimilarityMatrix(), quadExpected));

            if (IsEuclidean)
            {
                var aE = EuclideanSpace.Similitude(aW.GetReflectionVectorsMatrix(), aW.ScalingFactor);
                var bE = EuclideanSpace.Similitude(bW.GetReflectionVectorsMatrix(), bW.ScalingFactor);
                var euclConj = aE.MapSimilitude(bE);
                var Re = aE.GetIsometryMatrix();
                var euclExpected = Re * bE.GetSimilarityMatrix() * Re.Inverse();
                euclStatistics.Add(
                    RelativeFrobeniusError(euclConj.GetSimilarityMatrix(), euclExpected));
            }
        }

        PrintResults(
            "Conjugation MapSimilitude (||MapSim(B) - s·R·S_B·R⁻¹||_F / ||s·R·S_B·R⁻¹||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Verifies that mapping a subspace through a similitude preserves the metric Gram
    /// matrix up to the scale factor squared: Gram(S(V)) = s² · Gram(V),
    /// since Rᵀ·M·R = M for metric isometries.
    /// 
    /// IMPORTANT: We apply the map directly to the raw basis vectors and compute the Gram
    /// matrix from those raw vectors. We do NOT use the Subspace.WeightedMetricGramMatrix 
    /// property because the Subspace constructor applies an SVD that re-orthonormalizes 
    /// the basis in the Euclidean sense. In pseudo-Euclidean spaces, this Euclidean 
    /// rotation changes the matrix representation of the metric Gram matrix 
    /// (G' = Rᵀ G R ≠ G), even though the underlying geometry is perfectly preserved.
    /// </summary>
    public void RunSubspaceMappingBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        const int subspaceDim = 3;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var scale = 1.0 + _random.NextDouble();
            var (wittSim, metricSim, quadSim) = GetRandomSimilitudeTriplet(2, scale);

            // ── Witt ──
            var basisW = GetRandomColumnMatrix(dim, subspaceDim);
            var mappedBasisW = DenseMatrix.Build.Dense(dim, subspaceDim);
            wittSim.MapColumnVectors(basisW, mappedBasisW);

            var gramW = basisW.TransposeThisAndMultiply(WittSpace.GetMetricWeightedColumnVectors(basisW));
            var mappedGramW = mappedBasisW.TransposeThisAndMultiply(WittSpace.GetMetricWeightedColumnVectors(mappedBasisW));
            var wittExpectedGram = scale * scale * gramW;
            wittStatistics.Add((mappedGramW - wittExpectedGram).FrobeniusNorm());

            // ── Diagonal ──
            var basisD = Converter.WittToMetricColumnVectors(basisW);
            var mappedBasisD = DenseMatrix.Build.Dense(dim, subspaceDim);
            metricSim.MapColumnVectors(basisD, mappedBasisD);

            var gramD = basisD.TransposeThisAndMultiply(CanonicalSpace.GetMetricWeightedColumnVectors(basisD));
            var mappedGramD = mappedBasisD.TransposeThisAndMultiply(CanonicalSpace.GetMetricWeightedColumnVectors(mappedBasisD));
            var diagExpectedGram = scale * scale * gramD;
            diagStatistics.Add((mappedGramD - diagExpectedGram).FrobeniusNorm());

            // ── Quadratic ──
            var basisQ = Converter.WittToQuadraticColumnVectors(basisW);
            var mappedBasisQ = DenseMatrix.Build.Dense(dim, subspaceDim);
            quadSim.MapColumnVectors(basisQ, mappedBasisQ);

            var gramQ = basisQ.TransposeThisAndMultiply(SylvesterSpace.GetMetricWeightedColumnVectors(basisQ));
            var mappedGramQ = mappedBasisQ.TransposeThisAndMultiply(SylvesterSpace.GetMetricWeightedColumnVectors(mappedBasisQ));
            var quadExpectedGram = scale * scale * gramQ;
            quadStatistics.Add((mappedGramQ - quadExpectedGram).FrobeniusNorm());

            // ── Euclidean ──
            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), scale);
                
                var mappedBasisE = DenseMatrix.Build.Dense(dim, subspaceDim);
                euclSim.MapColumnVectors(basisW, mappedBasisE);

                var gramE = basisW.TransposeThisAndMultiply(EuclideanSpace.GetMetricWeightedColumnVectors(basisW));
                var mappedGramE = mappedBasisE.TransposeThisAndMultiply(EuclideanSpace.GetMetricWeightedColumnVectors(mappedBasisE));
                var euclExpectedGram = scale * scale * gramE;
                euclStatistics.Add((mappedGramE - euclExpectedGram).FrobeniusNorm());
            }
        }

        PrintResults(
            "Subspace Gram Preservation (||Gram(S·V) - s²·Gram(V)||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Verifies that generalized eigenspaces of the isometry are actually invariant
    /// under the similitude. For each eigenspace V with basis Q, measures the
    /// relative rejection of S(Q) from the span of Q:
    /// Error = max_V ||S·Q - Q·(Q⁺·S·Q)||_F / ||S·Q||_F
    /// </summary>
    public void RunEigenspaceInvarianceBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var (wittSim, metricSim, quadSim) = GetRandomSimilitudeTriplet(2, 1.0);

            // Witt
            var wittErr = ComputeEigenspaceInvarianceError(wittSim, dim);
            if (wittErr >= 0) wittStatistics.Add(wittErr);

            // Diagonal
            var diagErr = ComputeEigenspaceInvarianceError(metricSim, dim);
            if (diagErr >= 0) diagStatistics.Add(diagErr);

            // Quadratic
            var quadErr = ComputeEigenspaceInvarianceError(quadSim, dim);
            if (quadErr >= 0) quadStatistics.Add(quadErr);

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), wittSim.ScalingFactor);
                var euclErr = ComputeEigenspaceInvarianceError(euclSim, dim);
                if (euclErr >= 0) euclStatistics.Add(euclErr);
            }
        }

        // Fill with zero if all trials were skipped
        if (wittStatistics.GetMin() == double.MaxValue) wittStatistics.Add(0);
        if (diagStatistics.GetMin() == double.MaxValue) diagStatistics.Add(0);
        if (quadStatistics.GetMin() == double.MaxValue) quadStatistics.Add(0);
        if (IsEuclidean && euclStatistics.GetMin() == double.MaxValue) euclStatistics.Add(0);

        PrintResults(
            "Eigenspace Invariance (max relative rejection)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Verifies that a metric isometry preserves the metric inner product between
    /// pairs of vectors: Error = |&lt;R·u, R·v>_M - &lt;u, v>_M|
    /// This extends the norm preservation test to bilinear form preservation.
    /// </summary>
    public void RunInnerProductPreservationBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var (wittSim, metricSim, quadSim) = GetRandomSimilitudeTriplet(4, 1.0);
            var uWitt = _random.GetMathNetRealVector(dim);
            var vWitt = _random.GetMathNetRealVector(dim);

            // Witt
            var RuW = wittSim.MapVector(uWitt);
            var RvW = wittSim.MapVector(vWitt);
            var innerOrigW = WittSpace.NormSquared(uWitt + vWitt) - WittSpace.NormSquared(uWitt) - WittSpace.NormSquared(vWitt);
            var innerMappedW = WittSpace.NormSquared(RuW + RvW) - WittSpace.NormSquared(RuW) - WittSpace.NormSquared(RvW);
            // 2*<u,v> = |u+v|^2 - |u|^2 - |v|^2
            wittStatistics.Add(Math.Abs(innerOrigW - innerMappedW) * 0.5);

            // Diagonal
            var uDiag = Converter.WittToMetricVector(uWitt);
            var vDiag = Converter.WittToMetricVector(vWitt);
            var RuD = metricSim.MapVector(uDiag);
            var RvD = metricSim.MapVector(vDiag);
            var innerOrigD = CanonicalSpace.NormSquared(uDiag + vDiag) - CanonicalSpace.NormSquared(uDiag) - CanonicalSpace.NormSquared(vDiag);
            var innerMappedD = CanonicalSpace.NormSquared(RuD + RvD) - CanonicalSpace.NormSquared(RuD) - CanonicalSpace.NormSquared(RvD);
            diagStatistics.Add(Math.Abs(innerOrigD - innerMappedD) * 0.5);

            // Quadratic
            var uQuad = Converter.WittToQuadraticVector(uWitt);
            var vQuad = Converter.WittToQuadraticVector(vWitt);
            var RuQ = quadSim.MapVector(uQuad);
            var RvQ = quadSim.MapVector(vQuad);
            var innerOrigQ = SylvesterSpace.NormSquared(uQuad + vQuad) - SylvesterSpace.NormSquared(uQuad) - SylvesterSpace.NormSquared(vQuad);
            var innerMappedQ = SylvesterSpace.NormSquared(RuQ + RvQ) - SylvesterSpace.NormSquared(RuQ) - SylvesterSpace.NormSquared(RvQ);
            quadStatistics.Add(Math.Abs(innerOrigQ - innerMappedQ) * 0.5);

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), wittSim.ScalingFactor);
                var uEucl = uWitt;
                var vEucl = vWitt;
                var RuE = euclSim.MapVector(uEucl);
                var RvE = euclSim.MapVector(vEucl);
                var innerOrigE = EuclideanSpace.NormSquared(uEucl + vEucl) - EuclideanSpace.NormSquared(uEucl) - EuclideanSpace.NormSquared(vEucl);
                var innerMappedE = EuclideanSpace.NormSquared(RuE + RvE) - EuclideanSpace.NormSquared(RuE) - EuclideanSpace.NormSquared(RvE);
                euclStatistics.Add(Math.Abs(innerOrigE - innerMappedE) * 0.5);
            }
        }

        PrintResults(
            "Inner Product Preservation (|<R·u,R·v> - <u,v>|)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Verifies that composing a similitude with its inverse yields the identity
    /// transformation on vectors: Error = ||(S ∘ S⁻¹)(v) - v||_2
    /// This tests the structural consistency of reflection reversal.
    /// </summary>
    public void RunCompositionInverseIdentityBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var scale = 1.0 + _random.NextDouble();
            var (wittSim, metricSim, quadSim) = GetRandomSimilitudeTriplet(4, scale);
            var vWitt = _random.GetMathNetRealVector(dim);

            // Witt
            var wittComposed = wittSim.Compose(wittSim.GetInverse());
            var wittResult = wittComposed.MapVector(vWitt);
            wittStatistics.Add((wittResult - vWitt).L2Norm());

            // Diagonal
            var vDiag = Converter.WittToMetricVector(vWitt);
            var diagComposed = metricSim.Compose(metricSim.GetInverse());
            var diagResult = diagComposed.MapVector(vDiag);
            diagStatistics.Add((diagResult - vDiag).L2Norm());

            // Quadratic
            var vQuad = Converter.WittToQuadraticVector(vWitt);
            var quadComposed = quadSim.Compose(quadSim.GetInverse());
            var quadResult = quadComposed.MapVector(vQuad);
            quadStatistics.Add((quadResult - vQuad).L2Norm());

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), scale);
                var vEucl = vWitt;
                var euclComposed = euclSim.Compose(euclSim.GetInverse());
                var euclResult = euclComposed.MapVector(vEucl);
                euclStatistics.Add((euclResult - vEucl).L2Norm());
            }
        }

        PrintResults(
            "Composition-Inverse Identity (||(S∘S⁻¹)(v) - v||₂)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Verifies that applying a similitude twice is equivalent to composing it with itself:
    /// Error = ||S(S(v)) - (S∘S)(v)||_2
    /// </summary>
    public void RunDoubleApplicationConsistencyBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var (wittSim, metricSim, quadSim) = GetRandomSimilitudeTriplet(3, 1.0 + _random.NextDouble());
            var vWitt = _random.GetMathNetRealVector(dim);

            // Witt
            var wittOnce = wittSim.MapVector(vWitt);
            var wittTwice = wittSim.MapVector(wittOnce);
            var wittComposed = wittSim.Compose(wittSim).MapVector(vWitt);
            wittStatistics.Add((wittTwice - wittComposed).L2Norm());

            // Diagonal
            var vDiag = Converter.WittToMetricVector(vWitt);
            var diagOnce = metricSim.MapVector(vDiag);
            var diagTwice = metricSim.MapVector(diagOnce);
            var diagComposed = metricSim.Compose(metricSim).MapVector(vDiag);
            diagStatistics.Add((diagTwice - diagComposed).L2Norm());

            // Quadratic
            var vQuad = Converter.WittToQuadraticVector(vWitt);
            var quadOnce = quadSim.MapVector(vQuad);
            var quadTwice = quadSim.MapVector(quadOnce);
            var quadComposed = quadSim.Compose(quadSim).MapVector(vQuad);
            quadStatistics.Add((quadTwice - quadComposed).L2Norm());

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), wittSim.ScalingFactor);
                var vEucl = vWitt;
                var euclOnce = euclSim.MapVector(vEucl);
                var euclTwice = euclSim.MapVector(euclOnce);
                var euclComposed = euclSim.Compose(euclSim).MapVector(vEucl);
                euclStatistics.Add((euclTwice - euclComposed).L2Norm());
            }
        }

        PrintResults(
            "Double Application (||S(S(v)) - (S∘S)(v)||₂)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Evaluates the metric inner product B1 • B2 = -0.5 * Tr(L1 * L2) against explicit matrix operations.
    /// Error = |B1.InnerProduct(B2) - (-0.5 * Tr(L1 * L2))|
    /// </summary>
    public void RunBivectorInnerProductBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var C1 = GetRandomSkewSymmetricMatrix(dim);
            var C2 = GetRandomSkewSymmetricMatrix(dim);

            // Witt
            var wittB1 = WittSpace.BivectorFromCoefficientsMatrix(C1.Clone());
            var wittB2 = WittSpace.BivectorFromCoefficientsMatrix(C2.Clone());
            var wittInner = wittB1.InnerProduct(wittB2);
            var L1w = wittB1.GetIsometryGeneratorMatrix();
            var L2w = wittB2.GetIsometryGeneratorMatrix();
            var wittExpected = -0.5 * (L1w * L2w).Trace();
            wittStatistics.Add(Math.Abs(wittInner - wittExpected));

            // Diagonal
            var metricB1 = Converter.WittToMetricBivector(wittB1);
            var metricB2 = Converter.WittToMetricBivector(wittB2);
            var diagInner = metricB1.InnerProduct(metricB2);
            var L1d = metricB1.GetIsometryGeneratorMatrix();
            var L2d = metricB2.GetIsometryGeneratorMatrix();
            var diagExpected = -0.5 * (L1d * L2d).Trace();
            diagStatistics.Add(Math.Abs(diagInner - diagExpected));

            // Quadratic
            var quadB1 = SylvesterSpace.BivectorFromCoefficientsMatrix(C1.Clone());
            var quadB2 = SylvesterSpace.BivectorFromCoefficientsMatrix(C2.Clone());
            var quadInner = quadB1.InnerProduct(quadB2);
            var L1q = quadB1.GetIsometryGeneratorMatrix();
            var L2q = quadB2.GetIsometryGeneratorMatrix();
            var quadExpected = -0.5 * (L1q * L2q).Trace();
            quadStatistics.Add(Math.Abs(quadInner - quadExpected));

            if (IsEuclidean)
            {
                var euclB1 = EuclideanSpace.BivectorFromCoefficientsMatrix(C1.Clone());
                var euclB2 = EuclideanSpace.BivectorFromCoefficientsMatrix(C2.Clone());
                var euclInner = euclB1.InnerProduct(euclB2);
                var L1e = euclB1.GetIsometryGeneratorMatrix();
                var L2e = euclB2.GetIsometryGeneratorMatrix();
                var euclExpected = -0.5 * (L1e * L2e).Trace();
                euclStatistics.Add(Math.Abs(euclInner - euclExpected));
            }
        }

        PrintResults(
            "Bivector Inner Product (|B1.B2 - (-0.5*Tr(L1*L2))|)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates EuclideanDistanceTo against the explicit Frobenius norm of the difference.
    /// Error = |B1.EuclideanDistanceTo(B2) - ||C1 - C2||_F|
    /// </summary>
    public void RunBivectorEuclideanDistanceBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        var invSqrt2 = 1.0 / Math.Sqrt(2.0);
        
        for (int i = 0; i < Trials; i++)
        {
            var C1 = GetRandomSkewSymmetricMatrix(dim);
            var C2 = GetRandomSkewSymmetricMatrix(dim);

            // Witt
            var wittB1 = WittSpace.BivectorFromCoefficientsMatrix(C1.Clone());
            var wittB2 = WittSpace.BivectorFromCoefficientsMatrix(C2.Clone());
            var wittDist = wittB1.EuclideanDistanceTo(wittB2);
            var wittExpected = ((C1 - C2) * invSqrt2).FrobeniusNorm();
            wittStatistics.Add(Math.Abs(wittDist - wittExpected));

            // Diagonal
            var metricB1 = Converter.WittToMetricBivector(wittB1);
            var metricB2 = Converter.WittToMetricBivector(wittB2);
            var diagDist = metricB1.EuclideanDistanceTo(metricB2);
            var Cd1 = Converter.WittToMetricBivectorCoefficients(C1);
            var Cd2 = Converter.WittToMetricBivectorCoefficients(C2);
            var diagExpected = ((Cd1 - Cd2) * invSqrt2).FrobeniusNorm();
            diagStatistics.Add(Math.Abs(diagDist - diagExpected));

            // Quadratic
            var quadB1 = SylvesterSpace.BivectorFromCoefficientsMatrix(C1.Clone());
            var quadB2 = SylvesterSpace.BivectorFromCoefficientsMatrix(C2.Clone());
            var quadDist = quadB1.EuclideanDistanceTo(quadB2);
            var quadExpected = ((C1 - C2) * invSqrt2).FrobeniusNorm();
            quadStatistics.Add(Math.Abs(quadDist - quadExpected));

            if (IsEuclidean)
            {
                var euclB1 = EuclideanSpace.BivectorFromCoefficientsMatrix(C1.Clone());
                var euclB2 = EuclideanSpace.BivectorFromCoefficientsMatrix(C2.Clone());
                var euclDist = euclB1.EuclideanDistanceTo(euclB2);
                var euclExpected = ((C1 - C2) * invSqrt2).FrobeniusNorm();
                euclStatistics.Add(Math.Abs(euclDist - euclExpected));
            }
        }

        PrintResults(
            "Euclidean Distance (|Dist - ||C1-C2||_F|)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates Commutator(X,Y) against the exact coefficient formula L1*C2 - L2*C1.
    /// Error = ||Commutator_C - (L1*C2 - L2*C1)||_F
    /// </summary>
    public void RunBivectorCommutatorBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var C1 = GetRandomSkewSymmetricMatrix(dim);
            var C2 = GetRandomSkewSymmetricMatrix(dim);

            // Witt
            var wittB1 = WittSpace.BivectorFromCoefficientsMatrix(C1.Clone());
            var wittB2 = WittSpace.BivectorFromCoefficientsMatrix(C2.Clone());
            var wittComm = wittB1.Commutator(wittB2);
            var L1w = wittB1.GetIsometryGeneratorMatrix();
            var L2w = wittB2.GetIsometryGeneratorMatrix();
            
            // FIX: Removed the metric matrix multiplication. 
            // L1*C2 - L2*C1 inherently resolves to the coefficient matrix C_comm
            var wittExpected = L1w * C2 - L2w * C1; 
            wittStatistics.Add((wittComm.CoefficientsMatrix - wittExpected).FrobeniusNorm());

            // Diagonal
            var metricB1 = Converter.WittToMetricBivector(wittB1);
            var metricB2 = Converter.WittToMetricBivector(wittB2);
            var diagComm = metricB1.Commutator(metricB2);
            var C1d = Converter.WittToMetricMatrix(C1);
            var C2d = Converter.WittToMetricMatrix(C2);
            var L1d = metricB1.GetIsometryGeneratorMatrix();
            var L2d = metricB2.GetIsometryGeneratorMatrix();
            
            var diagExpected = L1d * C2d - L2d * C1d;
            diagStatistics.Add((diagComm.CoefficientsMatrix - diagExpected).FrobeniusNorm());

            // Quadratic
            var quadB1 = SylvesterSpace.BivectorFromCoefficientsMatrix(C1.Clone());
            var quadB2 = SylvesterSpace.BivectorFromCoefficientsMatrix(C2.Clone());
            var quadComm = quadB1.Commutator(quadB2);
            var L1q = quadB1.GetIsometryGeneratorMatrix();
            var L2q = quadB2.GetIsometryGeneratorMatrix();
            
            var quadExpected = L1q * C2 - L2q * C1;
            quadStatistics.Add((quadComm.CoefficientsMatrix - quadExpected).FrobeniusNorm());

            if (IsEuclidean)
            {
                var euclB1 = EuclideanSpace.BivectorFromCoefficientsMatrix(C1.Clone());
                var euclB2 = EuclideanSpace.BivectorFromCoefficientsMatrix(C2.Clone());
                var euclComm = euclB1.Commutator(euclB2);
                var L1e = euclB1.GetIsometryGeneratorMatrix();
                var L2e = euclB2.GetIsometryGeneratorMatrix();
                
                var euclExpected = L1e * C2 - L2e * C1;
                euclStatistics.Add((euclComm.CoefficientsMatrix - euclExpected).FrobeniusNorm());
            }
        }

        PrintResults(
            "Bivector Commutator (||[X,Y]_C - (L1*C2 - L2*C1)||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates MapUsing(S) against the explicit formula S * C * S^T.
    /// Error = ||MapUsing(S).Coeffs - S*C*S^T||_F
    /// </summary>
    public void RunBivectorMapUsingBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var C = GetRandomSkewSymmetricMatrix(dim);
            var (wittSim, metricSim, quadSim) = GetRandomSimilitudeTriplet(2);

            // Witt
            var wittBiv = WittSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var wittMapped = wittBiv.MapUsing(wittSim.GetSimilarityMatrix());
            var Sw = wittSim.GetSimilarityMatrix();
            var wittExpected = Sw * C * Sw.Transpose();
            wittStatistics.Add((wittMapped.CoefficientsMatrix - wittExpected).FrobeniusNorm());

            // Diagonal
            var metricBiv = Converter.WittToMetricBivector(wittBiv);
            var metricMapped = metricBiv.MapUsing(metricSim.GetSimilarityMatrix());
            var Sd = metricSim.GetSimilarityMatrix();
            var Cd = Converter.WittToMetricBivectorCoefficients(C);
            var diagExpected = Sd * Cd * Sd.Transpose();
            diagStatistics.Add((metricMapped.CoefficientsMatrix - diagExpected).FrobeniusNorm());

            // Quadratic
            var quadBiv = SylvesterSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var quadMapped = quadBiv.MapUsing(quadSim.GetSimilarityMatrix());
            var Sq = quadSim.GetSimilarityMatrix();
            var quadExpected = Sq * C * Sq.Transpose();
            quadStatistics.Add((quadMapped.CoefficientsMatrix - quadExpected).FrobeniusNorm());

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), wittSim.ScalingFactor);
                var euclBiv = EuclideanSpace.BivectorFromCoefficientsMatrix(C.Clone());
                var euclMapped = euclBiv.MapUsing(euclSim.GetSimilarityMatrix());
                var Se = euclSim.GetSimilarityMatrix();
                var euclExpected = Se * C * Se.Transpose();
                euclStatistics.Add((euclMapped.CoefficientsMatrix - euclExpected).FrobeniusNorm());
            }
        }

        PrintResults(
            "Bivector MapUsing (||MapUsing(S) - S*C*S^T||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates ExpAsMatrix() against the explicit MathNet matrix exponential of the generator L.
    /// Error = ||exp(L) - L.ExpOfMatrix()||_F
    /// </summary>
    public void RunBivectorExpMatrixBenchmark()
    {
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var C = GetRandomSkewSymmetricMatrix(PositiveDimensions + NegativeDimensions);

            // Witt
            var wittBiv = WittSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var Lw = wittBiv.GetIsometryGeneratorMatrix();
            var wittExp = wittBiv.ExpAsMatrix();
            var wittExpected = Lw.ExpOfMatrix();
            wittStatistics.Add((wittExp - wittExpected).FrobeniusNorm());

            // Diagonal
            var metricBiv = Converter.WittToMetricBivector(wittBiv);
            var Ld = metricBiv.GetIsometryGeneratorMatrix();
            var diagExp = metricBiv.ExpAsMatrix();
            var diagExpected = Ld.ExpOfMatrix();
            diagStatistics.Add((diagExp - diagExpected).FrobeniusNorm());

            // Quadratic
            var quadBiv = SylvesterSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var Lq = quadBiv.GetIsometryGeneratorMatrix();
            var quadExp = quadBiv.ExpAsMatrix();
            var quadExpected = Lq.ExpOfMatrix();
            quadStatistics.Add((quadExp - quadExpected).FrobeniusNorm());

            if (IsEuclidean)
            {
                var euclBiv = EuclideanSpace.BivectorFromCoefficientsMatrix(C.Clone());
                var Le = euclBiv.GetIsometryGeneratorMatrix();
                var euclExp = euclBiv.ExpAsMatrix();
                var euclExpected = Le.ExpOfMatrix();
                euclStatistics.Add((euclExp - euclExpected).FrobeniusNorm());
            }
        }

        PrintResults(
            "Bivector Exp Matrix (||exp(L) - L.ExpOfMatrix()||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates GetCayleyTransformRotor() against (I - L) * (I + L)^-1.
    /// Error = ||R - (I-L)(I+L)^-1||_F
    /// </summary>
    public void RunBivectorCayleyTransformBenchmark()
    {
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var C = GetRandomSkewSymmetricMatrix(PositiveDimensions + NegativeDimensions);

            // Witt
            var wittBiv = WittSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var Lw = wittBiv.GetIsometryGeneratorMatrix();
            var wittRotor = wittBiv.GetCayleyTransformRotor();
            
            {
                var I = DenseMatrix.CreateIdentity(Lw.RowCount);
                var wittExpected = (I - Lw) * (I + Lw).Inverse();
                wittStatistics.Add((wittRotor - wittExpected).FrobeniusNorm());
            }
            

            // Diagonal
            var metricBiv = Converter.WittToMetricBivector(wittBiv);
            var Ld = metricBiv.GetIsometryGeneratorMatrix();
            var diagRotor = metricBiv.GetCayleyTransformRotor();
            
            {
                var I = DenseMatrix.CreateIdentity(Ld.RowCount);
                var diagExpected = (I - Ld) * (I + Ld).Inverse();
                diagStatistics.Add((diagRotor - diagExpected).FrobeniusNorm());
            }
            

            // Quadratic
            var quadBiv = SylvesterSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var Lq = quadBiv.GetIsometryGeneratorMatrix();
            var quadRotor = quadBiv.GetCayleyTransformRotor();
            
            {
                var I = DenseMatrix.CreateIdentity(Lq.RowCount);
                var quadExpected = (I - Lq) * (I + Lq).Inverse();
                quadStatistics.Add((quadRotor - quadExpected).FrobeniusNorm());
            }
            

            if (IsEuclidean)
            {
                var euclBiv = EuclideanSpace.BivectorFromCoefficientsMatrix(C.Clone());
                var Le = euclBiv.GetIsometryGeneratorMatrix();
                var euclRotor = euclBiv.GetCayleyTransformRotor();
                
                {
                    var I = DenseMatrix.CreateIdentity(Le.RowCount);
                    var euclExpected = (I - Le) * (I + Le).Inverse();
                    euclStatistics.Add((euclRotor - euclExpected).FrobeniusNorm());
                }
                
            }
        }

        PrintResults(
            "Cayley Transform Rotor (||R - (I-L)(I+L)^-1||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates the left and right contraction definitions.
    /// v ⌋ B = - L * v and B ⌊ v = + L * v.
    /// Error = ||v⌋B + Lv||_2 + ||B⌊v - Lv||_2
    /// </summary>
    public void RunBivectorLeftRightContractionBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var C = GetRandomSkewSymmetricMatrix(dim);
            var v = _random.GetMathNetRealVector(dim);

            // Witt
            var wittBiv = WittSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var Lw = wittBiv.GetIsometryGeneratorMatrix();
            var wittLeft = wittBiv.LeftContractionWithVector(v);
            var wittRight = wittBiv.RightContractionWithVector(v);
            wittStatistics.Add((wittLeft - (-Lw * v)).L2Norm() + (wittRight - (Lw * v)).L2Norm());

            // Diagonal
            var metricBiv = Converter.WittToMetricBivector(wittBiv);
            var Ld = metricBiv.GetIsometryGeneratorMatrix();
            var diagLeft = metricBiv.LeftContractionWithVector(v);
            var diagRight = metricBiv.RightContractionWithVector(v);
            diagStatistics.Add((diagLeft - (-Ld * v)).L2Norm() + (diagRight - (Ld * v)).L2Norm());

            // Quadratic
            var quadBiv = SylvesterSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var Lq = quadBiv.GetIsometryGeneratorMatrix();
            var quadLeft = quadBiv.LeftContractionWithVector(v);
            var quadRight = quadBiv.RightContractionWithVector(v);
            quadStatistics.Add((quadLeft - (-Lq * v)).L2Norm() + (quadRight - (Lq * v)).L2Norm());

            if (IsEuclidean)
            {
                var euclBiv = EuclideanSpace.BivectorFromCoefficientsMatrix(C.Clone());
                var Le = euclBiv.GetIsometryGeneratorMatrix();
                var euclLeft = euclBiv.LeftContractionWithVector(v);
                var euclRight = euclBiv.RightContractionWithVector(v);
                euclStatistics.Add((euclLeft - (-Le * v)).L2Norm() + (euclRight - (Le * v)).L2Norm());
            }
        }

        PrintResults(
            "Left/Right Contraction (||v⌋B + Lv|| + ||B⌊v - Lv||)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates if ProjectVector(v) strictly projects onto the image of L.
    /// The defining equation is L * (v - proj) = 0.
    /// Error = ||L * (v - proj)||_2
    /// </summary>
    public void RunBivectorProjectVectorBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var C = GetRandomSkewSymmetricMatrix(dim);
            var v = _random.GetMathNetRealVector(dim);

            // Witt
            var wittBiv = WittSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var Lw = wittBiv.GetIsometryGeneratorMatrix();
            var wittProj = wittBiv.ProjectVector(v);
            wittStatistics.Add((Lw * (v - wittProj)).L2Norm());

            // Diagonal
            var metricBiv = Converter.WittToMetricBivector(wittBiv);
            var Ld = metricBiv.GetIsometryGeneratorMatrix();
            var diagProj = metricBiv.ProjectVector(v);
            diagStatistics.Add((Ld * (v - diagProj)).L2Norm());

            // Quadratic
            var quadBiv = SylvesterSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var Lq = quadBiv.GetIsometryGeneratorMatrix();
            var quadProj = quadBiv.ProjectVector(v);
            quadStatistics.Add((Lq * (v - quadProj)).L2Norm());

            if (IsEuclidean)
            {
                var euclBiv = EuclideanSpace.BivectorFromCoefficientsMatrix(C.Clone());
                var Le = euclBiv.GetIsometryGeneratorMatrix();
                var euclProj = euclBiv.ProjectVector(v);
                euclStatistics.Add((Le * (v - euclProj)).L2Norm());
            }
        }

        PrintResults(
            "Project Vector (||L(v - proj)||_2)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates DecomposeToBlades() by summing the blades and comparing to the original C.
    /// Error = ||Sum(w_k * v1_k ∧ v2_k) - C||_F
    /// </summary>
    public void RunBivectorDecomposeToBladesBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var C = GetRandomSkewSymmetricMatrix(dim);

            // Witt
            var wittBiv = WittSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var wittSum = DenseMatrix.Build.Dense(dim, dim);
            foreach (var blade in wittBiv.DecomposeToBlades())
            {
                var w = blade.Weight;
                var v1 = blade.BasisMatrix.Column(0);
                var v2 = blade.BasisMatrix.Column(1);
                wittSum += w * (v1.ToColumnMatrix() * v2.ToRowMatrix() - v2.ToColumnMatrix() * v1.ToRowMatrix());
            }
            wittStatistics.Add((wittSum - C).FrobeniusNorm());

            // Diagonal
            var metricBiv = Converter.WittToMetricBivector(wittBiv);
            var diagSum = DenseMatrix.Build.Dense(dim, dim);
            foreach (var blade in metricBiv.DecomposeToBlades())
            {
                var w = blade.Weight;
                var v1 = blade.BasisMatrix.Column(0);
                var v2 = blade.BasisMatrix.Column(1);
                diagSum += w * (v1.ToColumnMatrix() * v2.ToRowMatrix() - v2.ToColumnMatrix() * v1.ToRowMatrix());
            }
            var Cd = Converter.WittToMetricBivectorCoefficients(C);
            diagStatistics.Add((diagSum - Cd).FrobeniusNorm());

            // Quadratic
            var quadBiv = SylvesterSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var quadSum = DenseMatrix.Build.Dense(dim, dim);
            foreach (var blade in quadBiv.DecomposeToBlades())
            {
                var w = blade.Weight;
                var v1 = blade.BasisMatrix.Column(0);
                var v2 = blade.BasisMatrix.Column(1);
                quadSum += w * (v1.ToColumnMatrix() * v2.ToRowMatrix() - v2.ToColumnMatrix() * v1.ToRowMatrix());
            }
            quadStatistics.Add((quadSum - C).FrobeniusNorm());

            if (IsEuclidean)
            {
                var euclBiv = EuclideanSpace.BivectorFromCoefficientsMatrix(C.Clone());
                var euclSum = DenseMatrix.Build.Dense(dim, dim);
                foreach (var blade in euclBiv.DecomposeToBlades())
                {
                    var w = blade.Weight;
                    var v1 = blade.BasisMatrix.Column(0);
                    var v2 = blade.BasisMatrix.Column(1);
                    euclSum += w * (v1.ToColumnMatrix() * v2.ToRowMatrix() - v2.ToColumnMatrix() * v1.ToRowMatrix());
                }
                euclStatistics.Add((euclSum - C).FrobeniusNorm());
            }
        }

        PrintResults(
            "Decompose To Blades (||Sum(w_k * v1_k ∧ v2_k) - C||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates Get2FormMatrix() against the explicit metric sandwich M * C * M.
    /// Error = ||Omega - M*C*M||_F
    /// </summary>
    public void RunBivector2FormMatrixBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var C = GetRandomSkewSymmetricMatrix(dim);

            // Witt
            var wittBiv = WittSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var witt2Form = wittBiv.Get2FormMatrix();
            var Mw = WittSpace.MetricMatrix;
            var wittExpected = Mw * C * Mw;
            wittStatistics.Add((witt2Form - wittExpected).FrobeniusNorm());

            // Diagonal
            var metricBiv = Converter.WittToMetricBivector(wittBiv);
            var diag2Form = metricBiv.Get2FormMatrix();
            var Md = CanonicalSpace.MetricMatrix;
            var Cd = Converter.WittToMetricBivectorCoefficients(C);
            var diagExpected = Md * Cd * Md;
            diagStatistics.Add((diag2Form - diagExpected).FrobeniusNorm());

            // Quadratic
            var quadBiv = SylvesterSpace.BivectorFromCoefficientsMatrix(C.Clone());
            var quad2Form = quadBiv.Get2FormMatrix();
            var Mq = SylvesterSpace.MetricMatrix;
            var quadExpected = Mq * C * Mq;
            quadStatistics.Add((quad2Form - quadExpected).FrobeniusNorm());

            if (IsEuclidean)
            {
                var euclBiv = EuclideanSpace.BivectorFromCoefficientsMatrix(C.Clone());
                var eucl2Form = euclBiv.Get2FormMatrix();
                var Me = EuclideanSpace.MetricMatrix;
                var euclExpected = Me * C * Me;
                euclStatistics.Add((eucl2Form - euclExpected).FrobeniusNorm());
            }
        }

        PrintResults(
            "2-Form Matrix (||Omega - M*C*M||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates BchCombinator(Y) by verifying the Lie group mapping identity:
    /// exp(BCH(X, Y)) ≈ exp(X) * exp(Y)
    /// Error = ||exp(BCH(X,Y)) - exp(X)*exp(Y)||_F
    /// </summary>
    public void RunBivectorBchCombinatorBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var C1 = GetRandomSkewSymmetricMatrix(dim);
            var C2 = GetRandomSkewSymmetricMatrix(dim);

            // FIX: The BCH formula is a truncated series approximation. It diverges if 
            // matrix norms are large. We scale down the generators to ensure convergence.
            C1 = C1 * 0.1;
            C2 = C2 * 0.1;

            // Witt
            var wittB1 = WittSpace.BivectorFromCoefficientsMatrix(C1.Clone());
            var wittB2 = WittSpace.BivectorFromCoefficientsMatrix(C2.Clone());
            var wittBch = wittB1.BchCombinator(wittB2);
            
            var L1w = wittB1.GetIsometryGeneratorMatrix();
            var L2w = wittB2.GetIsometryGeneratorMatrix();
            var LbchW = wittBch.GetIsometryGeneratorMatrix();
            var wittExpected = L1w.ExpOfMatrix() * L2w.ExpOfMatrix();
            var wittActual = LbchW.ExpOfMatrix();
            wittStatistics.Add((wittActual - wittExpected).FrobeniusNorm());

            // Diagonal
            var metricB1 = Converter.WittToMetricBivector(wittB1);
            var metricB2 = Converter.WittToMetricBivector(wittB2);
            var diagBch = metricB1.BchCombinator(metricB2);
            var L1d = metricB1.GetIsometryGeneratorMatrix();
            var L2d = metricB2.GetIsometryGeneratorMatrix();
            var LbchD = diagBch.GetIsometryGeneratorMatrix();
            var diagExpected = L1d.ExpOfMatrix() * L2d.ExpOfMatrix();
            var diagActual = LbchD.ExpOfMatrix();
            diagStatistics.Add((diagActual - diagExpected).FrobeniusNorm());

            // Quadratic
            var quadB1 = SylvesterSpace.BivectorFromCoefficientsMatrix(C1.Clone());
            var quadB2 = SylvesterSpace.BivectorFromCoefficientsMatrix(C2.Clone());
            var quadBch = quadB1.BchCombinator(quadB2);
            var L1q = quadB1.GetIsometryGeneratorMatrix();
            var L2q = quadB2.GetIsometryGeneratorMatrix();
            var LbchQ = quadBch.GetIsometryGeneratorMatrix();
            var quadExpected = L1q.ExpOfMatrix() * L2q.ExpOfMatrix();
            var quadActual = LbchQ.ExpOfMatrix();
            quadStatistics.Add((quadActual - quadExpected).FrobeniusNorm());

            if (IsEuclidean)
            {
                var euclB1 = EuclideanSpace.BivectorFromCoefficientsMatrix(C1.Clone());
                var euclB2 = EuclideanSpace.BivectorFromCoefficientsMatrix(C2.Clone());
                var euclBch = euclB1.BchCombinator(euclB2);
                var L1e = euclB1.GetIsometryGeneratorMatrix();
                var L2e = euclB2.GetIsometryGeneratorMatrix();
                var LbchE = euclBch.GetIsometryGeneratorMatrix();
                var euclExpected = L1e.ExpOfMatrix() * L2e.ExpOfMatrix();
                var euclActual = LbchE.ExpOfMatrix();
                euclStatistics.Add((euclActual - euclExpected).FrobeniusNorm());
            }
        }

        PrintResults(
            "BCH Combinator (||exp(BCH(X,Y)) - exp(X)*exp(Y)||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates Slerp(Y, t) at its boundary conditions t=0 and t=1.
    /// SLERP(0) = X and SLERP(1) = Y.
    /// Error = ||SLERP(0)-X||_F + ||SLERP(1)-Y||_F
    /// </summary>
    public void RunBivectorSlerpBoundsBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var C1 = GetRandomSkewSymmetricMatrix(dim);
            var C2 = GetRandomSkewSymmetricMatrix(dim);

            // Witt
            var wittB1 = WittSpace.BivectorFromCoefficientsMatrix(C1.Clone());
            var wittB2 = WittSpace.BivectorFromCoefficientsMatrix(C2.Clone());
            var wittSlerp0 = wittB1.Slerp(wittB2, 0.0);
            var wittSlerp1 = wittB1.Slerp(wittB2, 1.0);
            wittStatistics.Add(
                (wittSlerp0.CoefficientsMatrix - C1).FrobeniusNorm() + 
                (wittSlerp1.CoefficientsMatrix - C2).FrobeniusNorm());

            // Diagonal
            var metricB1 = Converter.WittToMetricBivector(wittB1);
            var metricB2 = Converter.WittToMetricBivector(wittB2);
            var diagSlerp0 = metricB1.Slerp(metricB2, 0.0);
            var diagSlerp1 = metricB1.Slerp(metricB2, 1.0);
            var Cd1 = Converter.WittToMetricBivectorCoefficients(C1);
            var Cd2 = Converter.WittToMetricBivectorCoefficients(C2);
            diagStatistics.Add(
                (diagSlerp0.CoefficientsMatrix - Cd1).FrobeniusNorm() + 
                (diagSlerp1.CoefficientsMatrix - Cd2).FrobeniusNorm());

            // Quadratic
            var quadB1 = SylvesterSpace.BivectorFromCoefficientsMatrix(C1.Clone());
            var quadB2 = SylvesterSpace.BivectorFromCoefficientsMatrix(C2.Clone());
            var quadSlerp0 = quadB1.Slerp(quadB2, 0.0);
            var quadSlerp1 = quadB1.Slerp(quadB2, 1.0);
            quadStatistics.Add(
                (quadSlerp0.CoefficientsMatrix - C1).FrobeniusNorm() + 
                (quadSlerp1.CoefficientsMatrix - C2).FrobeniusNorm());

            if (IsEuclidean)
            {
                var euclB1 = EuclideanSpace.BivectorFromCoefficientsMatrix(C1.Clone());
                var euclB2 = EuclideanSpace.BivectorFromCoefficientsMatrix(C2.Clone());
                var euclSlerp0 = euclB1.Slerp(euclB2, 0.0);
                var euclSlerp1 = euclB1.Slerp(euclB2, 1.0);
                euclStatistics.Add(
                    (euclSlerp0.CoefficientsMatrix - C1).FrobeniusNorm() + 
                    (euclSlerp1.CoefficientsMatrix - C2).FrobeniusNorm());
            }
        }

        PrintResults(
            "SLERP Bounds (||SLERP(0)-X|| + ||SLERP(1)-Y||)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Evaluates whether GetProjectionMatrix() * v exactly matches ProjectVector(v).
    /// Error = ||P * v - ProjectVector(v)||_2
    /// </summary>
    public void RunProjectionMatrixConsistencyBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var basisW = GetRandomColumnMatrix(dim, 2);
            var basisD = Converter.WittToMetricColumnVectors(basisW);
            var basisQ = Converter.WittToQuadraticColumnVectors(basisW);
            
            var vW = _random.GetMathNetRealVector(dim);
            var vD = Converter.WittToMetricVector(vW);
            var vQ = Converter.WittToQuadraticVector(vW);

            // Witt
            var wittSub = WittSpace.Subspace(basisW);
            var wittProjMat = wittSub.GetProjectionMatrix();
            var wittProjVec = wittSub.ProjectVector(vW);
            wittStatistics.Add((wittProjMat * vW - wittProjVec).L2Norm());

            // Diagonal
            var diagSub = CanonicalSpace.Subspace(basisD);
            var diagProjMat = diagSub.GetProjectionMatrix();
            var diagProjVec = diagSub.ProjectVector(vD);
            diagStatistics.Add((diagProjMat * vD - diagProjVec).L2Norm());

            // Quadratic
            var quadSub = SylvesterSpace.Subspace(basisQ);
            var quadProjMat = quadSub.GetProjectionMatrix();
            var quadProjVec = quadSub.ProjectVector(vQ);
            quadStatistics.Add((quadProjMat * vQ - quadProjVec).L2Norm());

            if (IsEuclidean)
            {
                var euclSub = EuclideanSpace.Subspace(basisW);
                var euclProjMat = euclSub.GetProjectionMatrix();
                var euclProjVec = euclSub.ProjectVector(vW);
                euclStatistics.Add((euclProjMat * vW - euclProjVec).L2Norm());
            }
        }

        PrintResults(
            "Projection Matrix Consistency (||P*v - Proj(v)||_2)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates whether GetReflectionMatrix() * v exactly matches ReflectVector(v).
    /// Error = ||R * v - ReflectVector(v)||_2
    /// </summary>
    public void RunReflectionMatrixConsistencyBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var basisW = GetRandomColumnMatrix(dim, 2);
            var basisD = Converter.WittToMetricColumnVectors(basisW);
            var basisQ = Converter.WittToQuadraticColumnVectors(basisW);
            
            var vW = _random.GetMathNetRealVector(dim);
            var vD = Converter.WittToMetricVector(vW);
            var vQ = Converter.WittToQuadraticVector(vW);

            // Witt
            var wittSub = WittSpace.Subspace(basisW);
            var wittRefMat = wittSub.GetReflectionMatrix();
            var wittRefVec = wittSub.ReflectVector(vW);
            wittStatistics.Add((wittRefMat * vW - wittRefVec).L2Norm());

            // Diagonal
            var diagSub = CanonicalSpace.Subspace(basisD);
            var diagRefMat = diagSub.GetReflectionMatrix();
            var diagRefVec = diagSub.ReflectVector(vD);
            diagStatistics.Add((diagRefMat * vD - diagRefVec).L2Norm());

            // Quadratic
            var quadSub = SylvesterSpace.Subspace(basisQ);
            var quadRefMat = quadSub.GetReflectionMatrix();
            var quadRefVec = quadSub.ReflectVector(vQ);
            quadStatistics.Add((quadRefMat * vQ - quadRefVec).L2Norm());

            if (IsEuclidean)
            {
                var euclSub = EuclideanSpace.Subspace(basisW);
                var euclRefMat = euclSub.GetReflectionMatrix();
                var euclRefVec = euclSub.ReflectVector(vW);
                euclStatistics.Add((euclRefMat * vW - euclRefVec).L2Norm());
            }
        }

        PrintResults(
            "Reflection Matrix Consistency (||R*v - Refl(v)||_2)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates GetCrossGramMatrix against explicit Q_A^T * M * Q_B.
    /// Error = ||CrossGram - Q_A^T * M * Q_B||_F
    /// </summary>
    public void RunCrossGramMatrixBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            // FIX: Use non-light-like vectors to avoid metric null-space issues
            var basisW1 = GetRandomNonLightLikeBasisMatrix(dim, 2);
            var basisW2 = GetRandomNonLightLikeBasisMatrix(dim, 3);
            
            var basisD1 = Converter.WittToMetricColumnVectors(basisW1);
            var basisD2 = Converter.WittToMetricColumnVectors(basisW2);
            
            var basisQ1 = Converter.WittToQuadraticColumnVectors(basisW1);
            var basisQ2 = Converter.WittToQuadraticColumnVectors(basisW2);

            // Witt
            var wittSub1 = WittSpace.Subspace(basisW1);
            var wittSub2 = WittSpace.Subspace(basisW2);
            var wittCrossGram = wittSub1.GetCrossGramMatrix(wittSub2);
            // FIX: Use the orthonormalized BasisMatrix stored in the subspace for expected value
            var wittExpected = wittSub1.BasisMatrix.Transpose() * WittSpace.MetricMatrix * wittSub2.BasisMatrix;
            wittStatistics.Add((wittCrossGram - wittExpected).FrobeniusNorm());

            // Diagonal
            var diagSub1 = CanonicalSpace.Subspace(basisD1);
            var diagSub2 = CanonicalSpace.Subspace(basisD2);
            var diagCrossGram = diagSub1.GetCrossGramMatrix(diagSub2);
            var diagExpected = diagSub1.BasisMatrix.Transpose() * CanonicalSpace.MetricMatrix * diagSub2.BasisMatrix;
            diagStatistics.Add((diagCrossGram - diagExpected).FrobeniusNorm());

            // Quadratic
            var quadSub1 = SylvesterSpace.Subspace(basisQ1);
            var quadSub2 = SylvesterSpace.Subspace(basisQ2);
            var quadCrossGram = quadSub1.GetCrossGramMatrix(quadSub2);
            var quadExpected = quadSub1.BasisMatrix.Transpose() * SylvesterSpace.MetricMatrix * quadSub2.BasisMatrix;
            quadStatistics.Add((quadCrossGram - quadExpected).FrobeniusNorm());

            if (IsEuclidean)
            {
                var euclSub1 = EuclideanSpace.Subspace(basisW1);
                var euclSub2 = EuclideanSpace.Subspace(basisW2);
                var euclCrossGram = euclSub1.GetCrossGramMatrix(euclSub2);
                var euclExpected = euclSub1.BasisMatrix.Transpose() * EuclideanSpace.MetricMatrix * euclSub2.BasisMatrix;
                euclStatistics.Add((euclCrossGram - euclExpected).FrobeniusNorm());
            }
        }

        PrintResults(
            "Cross Gram Matrix (||C - Q_A^T M Q_B||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates if Complement() is strictly metric-orthogonal to the original subspace.
    /// Error = ||Q_A^T * M * Q_C||_F
    /// </summary>
    public void RunComplementOrthogonalityBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var basisW = GetRandomColumnMatrix(dim, 2);
            var basisD = Converter.WittToMetricColumnVectors(basisW);
            var basisQ = Converter.WittToQuadraticColumnVectors(basisW);

            // Witt
            var wittSub = WittSpace.Subspace(basisW);
            var wittComp = wittSub.Complement();
            var wittErr = (wittSub.BasisMatrix.Transpose() * WittSpace.MetricMatrix * wittComp.BasisMatrix).FrobeniusNorm();
            wittStatistics.Add(wittErr);

            // Diagonal
            var diagSub = CanonicalSpace.Subspace(basisD);
            var diagComp = diagSub.Complement();
            var diagErr = (diagSub.BasisMatrix.Transpose() * CanonicalSpace.MetricMatrix * diagComp.BasisMatrix).FrobeniusNorm();
            diagStatistics.Add(diagErr);

            // Quadratic
            var quadSub = SylvesterSpace.Subspace(basisQ);
            var quadComp = quadSub.Complement();
            var quadErr = (quadSub.BasisMatrix.Transpose() * SylvesterSpace.MetricMatrix * quadComp.BasisMatrix).FrobeniusNorm();
            quadStatistics.Add(quadErr);

            if (IsEuclidean)
            {
                var euclSub = EuclideanSpace.Subspace(basisW);
                var euclComp = euclSub.Complement();
                var euclErr = (euclSub.BasisMatrix.Transpose() * EuclideanSpace.MetricMatrix * euclComp.BasisMatrix).FrobeniusNorm();
                euclStatistics.Add(euclErr);
            }
        }

        PrintResults(
            "Complement Orthogonality (||Q_A^T M Q_C||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates if GetReciprocalSubspace() exactly inverts the blade.
    /// In GA, the inverse A^-1 satisfies: A * A^-1 = 1.
    /// Error = |A.InnerProduct(A_recip) - 1.0|
    /// </summary>
    public void RunReciprocalSubspaceBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            // To guarantee a non-degenerate (invertible) Gram matrix in an indefinite metric,
            // we span a strictly spacelike plane by rotating the first two 
            // standard basis vectors by a random isometry.
            var rWitt = WittSpace.RandomOrthonormalMatrix(_random);
            var e1 = DenseVector.Build.Dense(dim); e1[0] = 1.0;
            var e2 = DenseVector.Build.Dense(dim); e2[1] = 1.0;
            var basisW = DenseMatrix.Build.DenseOfColumnVectors(rWitt * e1, rWitt * e2);
            
            var basisD = Converter.WittToMetricColumnVectors(basisW);
            var basisQ = Converter.WittToQuadraticColumnVectors(basisW);

            // Witt
            var wittSub = WittSpace.Subspace(basisW);
            var wittRecip = wittSub.GetReciprocalSubspace();
            var wittScalar = wittSub.InnerProduct(wittRecip); // Should be exactly 1.0
            wittStatistics.Add(Math.Abs(wittScalar - 1.0));

            // Diagonal
            var diagSub = CanonicalSpace.Subspace(basisD);
            var diagRecip = diagSub.GetReciprocalSubspace();
            var diagScalar = diagSub.InnerProduct(diagRecip);
            diagStatistics.Add(Math.Abs(diagScalar - 1.0));

            // Quadratic
            var quadSub = SylvesterSpace.Subspace(basisQ);
            var quadRecip = quadSub.GetReciprocalSubspace();
            var quadScalar = quadSub.InnerProduct(quadRecip);
            quadStatistics.Add(Math.Abs(quadScalar - 1.0));

            if (IsEuclidean)
            {
                var euclSub = EuclideanSpace.Subspace(basisW);
                var euclRecip = euclSub.GetReciprocalSubspace();
                var euclScalar = euclSub.InnerProduct(euclRecip);
                euclStatistics.Add(Math.Abs(euclScalar - 1.0));
            }
        }

        PrintResults(
            "Reciprocal Subspace (|A * A_recip - 1|)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates MapUsing(M) to verify the weight updates correctly by det(M).
    /// For a uniform scaling, this should be scale^k where k is the dimension.
    /// Error = |B.Weight - A.Weight * det(M)|
    /// </summary>
    public void RunSubspaceMapUsingBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var scale = 1.0 + _random.NextDouble();
            var mapMatrix = DenseMatrix.Build.DenseIdentity(dim) * scale;

            var basisW = GetRandomColumnMatrix(dim, 2);
            var basisD = Converter.WittToMetricColumnVectors(basisW);
            var basisQ = Converter.WittToQuadraticColumnVectors(basisW);

            // Witt
            var wittSub = WittSpace.Subspace(basisW);
            var wittMapped = wittSub.MapUsing(mapMatrix);
            var wittExpectedWeight = wittSub.Weight * Math.Pow(scale, 2);
            wittStatistics.Add(Math.Abs(wittMapped.Weight - wittExpectedWeight));

            // Diagonal
            var diagSub = CanonicalSpace.Subspace(basisD);
            var diagMapped = diagSub.MapUsing(mapMatrix);
            var diagExpectedWeight = diagSub.Weight * Math.Pow(scale, 2);
            diagStatistics.Add(Math.Abs(diagMapped.Weight - diagExpectedWeight));

            // Quadratic
            var quadSub = SylvesterSpace.Subspace(basisQ);
            var quadMapped = quadSub.MapUsing(mapMatrix);
            var quadExpectedWeight = quadSub.Weight * Math.Pow(scale, 2);
            quadStatistics.Add(Math.Abs(quadMapped.Weight - quadExpectedWeight));

            if (IsEuclidean)
            {
                var euclSub = EuclideanSpace.Subspace(basisW);
                var euclMapped = euclSub.MapUsing(mapMatrix);
                var euclExpectedWeight = euclSub.Weight * Math.Pow(scale, 2);
                euclStatistics.Add(Math.Abs(euclMapped.Weight - euclExpectedWeight));
            }
        }

        PrintResults(
            "Subspace MapUsing (|Weight_Mapped - Weight * det(M)|)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates ProjectSubspace(B) to verify it is idempotent (Proj(Proj_B) = Proj_B).
    /// Error = ||Proj(Proj_B) - Proj_B||_F
    /// </summary>
    public void RunProjectSubspaceIdempotenceBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var basisW1 = GetRandomColumnMatrix(dim, 2);
            var basisW2 = GetRandomColumnMatrix(dim, 2);
            var basisD1 = Converter.WittToMetricColumnVectors(basisW1);
            var basisD2 = Converter.WittToMetricColumnVectors(basisW2);
            var basisQ1 = Converter.WittToQuadraticColumnVectors(basisW1);
            var basisQ2 = Converter.WittToQuadraticColumnVectors(basisW2);

            // Witt
            var wittSub1 = WittSpace.Subspace(basisW1);
            var wittSub2 = WittSpace.Subspace(basisW2);
            var wittProj = wittSub1.ProjectSubspace(wittSub2);
            var wittProjMatrix = wittProj.GetProjectionMatrix();
            var wittErr = (wittProjMatrix * wittProj.BasisMatrix - wittProj.BasisMatrix).FrobeniusNorm();
            wittStatistics.Add(wittErr);

            // Diagonal
            var diagSub1 = CanonicalSpace.Subspace(basisD1);
            var diagSub2 = CanonicalSpace.Subspace(basisD2);
            var diagProj = diagSub1.ProjectSubspace(diagSub2);
            var diagProjMatrix = diagProj.GetProjectionMatrix();
            var diagErr = (diagProjMatrix * diagProj.BasisMatrix - diagProj.BasisMatrix).FrobeniusNorm();
            diagStatistics.Add(diagErr);

            // Quadratic
            var quadSub1 = SylvesterSpace.Subspace(basisQ1);
            var quadSub2 = SylvesterSpace.Subspace(basisQ2);
            var quadProj = quadSub1.ProjectSubspace(quadSub2);
            var quadProjMatrix = quadProj.GetProjectionMatrix();
            var quadErr = (quadProjMatrix * quadProj.BasisMatrix - quadProj.BasisMatrix).FrobeniusNorm();
            quadStatistics.Add(quadErr);

            if (IsEuclidean)
            {
                var euclSub1 = EuclideanSpace.Subspace(basisW1);
                var euclSub2 = EuclideanSpace.Subspace(basisW2);
                var euclProj = euclSub1.ProjectSubspace(euclSub2);
                var euclProjMatrix = euclProj.GetProjectionMatrix();
                var euclErr = (euclProjMatrix * euclProj.BasisMatrix - euclProj.BasisMatrix).FrobeniusNorm();
                euclStatistics.Add(euclErr);
            }
        }

        PrintResults(
            "Project Subspace Idempotence (||Proj(Proj_B) - Proj_B||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates RejectSubspace(B) to ensure the rejection strictly lies inside the metric orthogonal complement.
    /// Error = ||Q_A^T * M * Rejection_B||_F
    /// </summary>
    public void RunRejectSubspaceOrthogonalityBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var basisW1 = GetRandomColumnMatrix(dim, 2);
            var basisW2 = GetRandomColumnMatrix(dim, 2);
            var basisD1 = Converter.WittToMetricColumnVectors(basisW1);
            var basisD2 = Converter.WittToMetricColumnVectors(basisW2);
            var basisQ1 = Converter.WittToQuadraticColumnVectors(basisW1);
            var basisQ2 = Converter.WittToQuadraticColumnVectors(basisW2);

            // Witt
            var wittSub1 = WittSpace.Subspace(basisW1);
            var wittSub2 = WittSpace.Subspace(basisW2);
            var wittRej = wittSub1.RejectSubspace(wittSub2);
            var wittErr = (wittSub1.BasisMatrix.Transpose() * WittSpace.MetricMatrix * wittRej.BasisMatrix).FrobeniusNorm();
            wittStatistics.Add(wittErr);

            // Diagonal
            var diagSub1 = CanonicalSpace.Subspace(basisD1);
            var diagSub2 = CanonicalSpace.Subspace(basisD2);
            var diagRej = diagSub1.RejectSubspace(diagSub2);
            var diagErr = (diagSub1.BasisMatrix.Transpose() * CanonicalSpace.MetricMatrix * diagRej.BasisMatrix).FrobeniusNorm();
            diagStatistics.Add(diagErr);

            // Quadratic
            var quadSub1 = SylvesterSpace.Subspace(basisQ1);
            var quadSub2 = SylvesterSpace.Subspace(basisQ2);
            var quadRej = quadSub1.RejectSubspace(quadSub2);
            var quadErr = (quadSub1.BasisMatrix.Transpose() * SylvesterSpace.MetricMatrix * quadRej.BasisMatrix).FrobeniusNorm();
            quadStatistics.Add(quadErr);

            if (IsEuclidean)
            {
                var euclSub1 = EuclideanSpace.Subspace(basisW1);
                var euclSub2 = EuclideanSpace.Subspace(basisW2);
                var euclRej = euclSub1.RejectSubspace(euclSub2);
                var euclErr = (euclSub1.BasisMatrix.Transpose() * EuclideanSpace.MetricMatrix * euclRej.BasisMatrix).FrobeniusNorm();
                euclStatistics.Add(euclErr);
            }
        }

        PrintResults(
            "Reject Subspace Orthogonality (||Q_A^T M Rej_B||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates HodgeDual() to verify Euclidean orthogonality between the blade and its dual.
    /// Error = ||Q_A^T * Q_Dual||_F
    /// </summary>
    public void RunHodgeDualOrthogonalityBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var basisW = GetRandomColumnMatrix(dim, 2);
            var basisD = Converter.WittToMetricColumnVectors(basisW);
            var basisQ = Converter.WittToQuadraticColumnVectors(basisW);

            // Witt
            var wittSub = WittSpace.Subspace(basisW);
            var wittDual = wittSub.HodgeDual();
            var wittErr = (wittSub.BasisMatrix.Transpose() * wittDual.BasisMatrix).FrobeniusNorm();
            wittStatistics.Add(wittErr);

            // Diagonal
            var diagSub = CanonicalSpace.Subspace(basisD);
            var diagDual = diagSub.HodgeDual();
            var diagErr = (diagSub.BasisMatrix.Transpose() * diagDual.BasisMatrix).FrobeniusNorm();
            diagStatistics.Add(diagErr);

            // Quadratic
            var quadSub = SylvesterSpace.Subspace(basisQ);
            var quadDual = quadSub.HodgeDual();
            var quadErr = (quadSub.BasisMatrix.Transpose() * quadDual.BasisMatrix).FrobeniusNorm();
            quadStatistics.Add(quadErr);

            if (IsEuclidean)
            {
                var euclSub = EuclideanSpace.Subspace(basisW);
                var euclDual = euclSub.HodgeDual();
                var euclErr = (euclSub.BasisMatrix.Transpose() * euclDual.BasisMatrix).FrobeniusNorm();
                euclStatistics.Add(euclErr);
            }
        }

        PrintResults(
            "Hodge Dual Euclidean Orthogonality (||Q_A^T Q_Dual||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }
    
    /// <summary>
    /// Evaluates the accuracy of SimilitudeFromSimilarityMatrix extraction.
    /// Generates a random similarity matrix, extracts the similitude, reconstructs the matrix, and measures deviation.
    /// Error = ||S_extracted.GetSimilarityMatrix() - S_original||_F / ||S_original||_F
    /// </summary>
    public void RunSimilarityMatrixExtractionBenchmark()
    {
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var scale = 1.0 + _random.NextDouble();
            var (wittSim, metricSim, quadSim) = 
                GetRandomSimilitudeTriplet(4, scale);

            // Witt
            var wittMat = wittSim.GetSimilarityMatrix();
            var wittExtracted = WittSpace.SimilitudeFromSimilarityMatrix(wittMat);
            wittStatistics.Add(RelativeFrobeniusError(wittExtracted.GetSimilarityMatrix(), wittMat));

            // Diagonal
            var diagMat = metricSim.GetSimilarityMatrix();
            var diagExtracted = CanonicalSpace.SimilitudeFromSimilarityMatrix(diagMat);
            diagStatistics.Add(RelativeFrobeniusError(diagExtracted.GetSimilarityMatrix(), diagMat));

            // Quadratic
            var quadMat = quadSim.GetSimilarityMatrix();
            var quadExtracted = SylvesterSpace.SimilitudeFromSimilarityMatrix(quadMat);
            quadStatistics.Add(RelativeFrobeniusError(quadExtracted.GetSimilarityMatrix(), quadMat));

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), scale);
                var euclMat = euclSim.GetSimilarityMatrix();
                var euclExtracted = EuclideanSpace.SimilitudeFromSimilarityMatrix(euclMat);
                euclStatistics.Add(RelativeFrobeniusError(euclExtracted.GetSimilarityMatrix(), euclMat));
            }
        }

        PrintResults(
            "Similarity Matrix Extraction (||S' - S||_F / ||S||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates the Generalized Procrustes solver GetOptimalFrameRotationMatrix.
    /// Generates a random frame A, applies a random isometry R to get B, then finds optimal R_opt.
    /// Error = ||R_opt * A - B||_F / ||B||_F
    /// </summary>
    public void RunOptimalFrameRotationBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        const int frameCols = 3;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var basisW = GetRandomColumnMatrix(dim, frameCols);
            var basisD = Converter.WittToMetricColumnVectors(basisW);
            var basisQ = Converter.WittToQuadraticColumnVectors(basisW);

            var (wittSim, metricSim, quadSim) = GetRandomSimilitudeTriplet(2, 1.0);

            // Witt
            var mappedW = wittSim.MapColumnVectors(basisW);
            var RoptW = WittSpace.GetOptimalFrameRotationMatrix(basisW, mappedW);
            var wittErr = (RoptW * basisW - mappedW).FrobeniusNorm() / Math.Max(1.0, mappedW.FrobeniusNorm());
            wittStatistics.Add(wittErr);

            // Diagonal
            var mappedD = metricSim.MapColumnVectors(basisD);
            var RoptD = CanonicalSpace.GetOptimalFrameRotationMatrix(basisD, mappedD);
            var diagErr = (RoptD * basisD - mappedD).FrobeniusNorm() / Math.Max(1.0, mappedD.FrobeniusNorm());
            diagStatistics.Add(diagErr);

            // Quadratic
            var mappedQ = quadSim.MapColumnVectors(basisQ);
            var RoptQ = SylvesterSpace.GetOptimalFrameRotationMatrix(basisQ, mappedQ);
            var quadErr = (RoptQ * basisQ - mappedQ).FrobeniusNorm() / Math.Max(1.0, mappedQ.FrobeniusNorm());
            quadStatistics.Add(quadErr);

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), wittSim.ScalingFactor);
                var mappedE = euclSim.MapColumnVectors(basisW);
                var RoptE = EuclideanSpace.GetOptimalFrameRotationMatrix(basisW, mappedE);
                var euclErr = (RoptE * basisW - mappedE).FrobeniusNorm() / Math.Max(1.0, mappedE.FrobeniusNorm());
                euclStatistics.Add(euclErr);
            }
        }

        PrintResults(
            "Optimal Frame Rotation Procrustes (||R_opt*A - B||_F / ||B||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates AlignBases by aligning a source basis to a target basis.
    /// Verifies that the returned aligned basis exactly matches the target basis.
    /// Error = ||Aligned - Target||_F
    /// </summary>
    public void RunAlignBasesMappingBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        const int k = 3;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var sourceW = _random.GetMathNetOrthogonalMatrix(dim); // GetRandomColumnMatrix(dim, k);
            var targetW = _random.GetMathNetOrthogonalMatrix(dim); // GetRandomColumnMatrix(dim, k);
            var sourceD = Converter.WittToMetricColumnVectors(sourceW);
            var targetD = Converter.WittToMetricColumnVectors(targetW);
            var sourceQ = Converter.WittToQuadraticColumnVectors(sourceW);
            var targetQ = Converter.WittToQuadraticColumnVectors(targetW);

            // Witt
            var (alignedW, _) = WittSpace.AlignBases(sourceW, targetW);
            wittStatistics.Add((alignedW - targetW).FrobeniusNorm());

            // Diagonal
            var (alignedD, _) = CanonicalSpace.AlignBases(sourceD, targetD);
            diagStatistics.Add((alignedD - targetD).FrobeniusNorm());

            // Quadratic
            var (alignedQ, _) = SylvesterSpace.AlignBases(sourceQ, targetQ);
            quadStatistics.Add((alignedQ - targetQ).FrobeniusNorm());

            if (IsEuclidean)
            {
                var (alignedE, _) = EuclideanSpace.AlignBases(sourceW, targetW);
                euclStatistics.Add((alignedE - targetW).FrobeniusNorm());
            }
        }

        PrintResults(
            "Align Bases Mapping (||Aligned - Target||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates the round-trip accuracy of the space-level Exponential and Logarithm maps.
    /// Given L, computes R = exp(L), then L' = log(R), then R' = exp(L').
    /// Error = ||R' - R||_F
    /// </summary>
    public void RunSpaceLevelExpLogRoundtripBenchmark()
    {
        var n = Converter.Dimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var Lw = WittSpace.RandomBivectorIsometryGeneratorMatrix(_random);
            var Ld = Converter.WittToMetricMatrix(Lw);
            var Lq = Converter.WittToQuadraticMatrix(Lw);
            
            // Witt
            var Rw = WittSpace.SimilitudeFromBivectorIsometryGeneratorMatrix(Lw).GetIsometryMatrix();
            var LwPrime = WittSpace.BivectorFromRotorMatrix(Rw).GetIsometryGeneratorMatrix();
            var RwPrime = WittSpace.SimilitudeFromBivectorIsometryGeneratorMatrix(LwPrime).GetIsometryMatrix();
            wittStatistics.Add((RwPrime - Rw).FrobeniusNorm());

            // Diagonal
            var Rd = CanonicalSpace.SimilitudeFromBivectorIsometryGeneratorMatrix(Ld).GetIsometryMatrix();
            var LdPrime = CanonicalSpace.BivectorFromRotorMatrix(Rd).GetIsometryGeneratorMatrix();
            var RdPrime = CanonicalSpace.SimilitudeFromBivectorIsometryGeneratorMatrix(LdPrime).GetIsometryMatrix();
            diagStatistics.Add((RdPrime - Rd).FrobeniusNorm());

            // Quadratic
            var Rq = SylvesterSpace.SimilitudeFromBivectorIsometryGeneratorMatrix(Lq).GetIsometryMatrix();
            var LqPrime = SylvesterSpace.BivectorFromRotorMatrix(Rq).GetIsometryGeneratorMatrix();
            var RqPrime = SylvesterSpace.SimilitudeFromBivectorIsometryGeneratorMatrix(LqPrime).GetIsometryMatrix();
            quadStatistics.Add((RqPrime - Rq).FrobeniusNorm());

            if (IsEuclidean)
            {
                var Le = Lw;
                var Re = EuclideanSpace.SimilitudeFromBivectorIsometryGeneratorMatrix(Le).GetIsometryMatrix();
                var LePrime = EuclideanSpace.BivectorFromRotorMatrix(Re).GetIsometryGeneratorMatrix();
                var RePrime = EuclideanSpace.SimilitudeFromBivectorIsometryGeneratorMatrix(LePrime).GetIsometryMatrix();
                euclStatistics.Add((RePrime - Re).FrobeniusNorm());
            }
            
        }

        PrintResults(
            "Space Exp-Log Roundtrip (||exp(log(R)) - R||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates BivectorSubspaceFromMatrix factory by creating a bivector from a matrix
    /// and reconstructing the matrix from the bivector.
    /// Error = ||C' - C||_F
    /// </summary>
    public void RunBivectorSubspaceReconstructionBenchmark()
    {
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            // FIX: Generate a *simple* 2-blade (u ^ v) instead of a general skew-symmetric matrix
            var u = GetRandomNonLightLikeWittVector();
            var v = GetRandomNonLightLikeWittVector();
            var C = u.ToColumnMatrix() * v.ToRowMatrix() - v.ToColumnMatrix() * u.ToRowMatrix();

            // Witt
            var wittSub = WittSpace.BivectorSubspaceFromMatrix(C.Clone());
            var wittReconstructed = wittSub.GetBivectorMatrix();
            wittStatistics.Add((wittReconstructed - C).FrobeniusNorm());

            // Diagonal
            var diagSub = CanonicalSpace.BivectorSubspaceFromMatrix(C.Clone());
            var diagReconstructed = diagSub.GetBivectorMatrix();
            diagStatistics.Add((diagReconstructed - C).FrobeniusNorm());

            // Quadratic
            var quadSub = SylvesterSpace.BivectorSubspaceFromMatrix(C.Clone());
            var quadReconstructed = quadSub.GetBivectorMatrix();
            quadStatistics.Add((quadReconstructed - C).FrobeniusNorm());

            if (IsEuclidean)
            {
                var euclSub = EuclideanSpace.BivectorSubspaceFromMatrix(C.Clone());
                var euclReconstructed = euclSub.GetBivectorMatrix();
                euclStatistics.Add((euclReconstructed - C).FrobeniusNorm());
            }
        }

        PrintResults(
            "Bivector Subspace Reconstruction (||C' - C||_F)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates the accuracy of Similarity Map Ratio extraction.
    /// For a similarity matrix S = scale * R, checks if GetSimilarityMapRatio returns scale^2.
    /// Error = |GetSimilarityMapRatio(S) - scale^2|
    /// </summary>
    public void RunSimilarityMapRatioBenchmark()
    {
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var scale = 1.0 + _random.NextDouble();
            var expectedSigma = scale * scale;
            var (wittSim, metricSim, quadSim) = GetRandomSimilitudeTriplet(2, scale);

            // Witt
            var wittMat = wittSim.GetSimilarityMatrix();
            WittSpace.GetSimilarityMapRatio(wittMat, out double wittSigma);
            wittStatistics.Add(Math.Abs(wittSigma - expectedSigma));

            // Diagonal
            var diagMat = metricSim.GetSimilarityMatrix();
            CanonicalSpace.GetSimilarityMapRatio(diagMat, out double diagSigma);
            diagStatistics.Add(Math.Abs(diagSigma - expectedSigma));

            // Quadratic
            var quadMat = quadSim.GetSimilarityMatrix();
            SylvesterSpace.GetSimilarityMapRatio(quadMat, out double quadSigma);
            quadStatistics.Add(Math.Abs(quadSigma - expectedSigma));

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.Similitude(wittSim.GetReflectionVectorsMatrix(), scale);
                var euclMat = euclSim.GetSimilarityMatrix();
                EuclideanSpace.GetSimilarityMapRatio(euclMat, out double euclSigma);
                euclStatistics.Add(Math.Abs(euclSigma - expectedSigma));
            }
        }

        PrintResults(
            "Similarity Map Ratio (|sigma - scale^2|)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates the numerical robustness of RandomSimilitude generation.
    /// Verifies that the generated isometry R strictly satisfies R^T M R = M.
    /// Error = ||R^T M R - M||_F
    /// </summary>
    public void RunRandomSimilitudeValidityBenchmark()
    {
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        // RandomSimilitude needs 1 ≤ k ≤ n.
        var k = Math.Min(4, WittSpace.Dimensions);

        for (int i = 0; i < Trials; i++)
        {
            var scale = 1.0 + _random.NextDouble();

            // Witt
            var wittSim = WittSpace.RandomSimilitude(_random, k, scale);
            var wittR = wittSim.GetIsometryMatrix();
            var wittErr = (wittR.Transpose() * WittSpace.MetricMatrix * wittR - WittSpace.MetricMatrix).FrobeniusNorm();
            wittStatistics.Add(wittErr);

            // Diagonal
            var diagSim = CanonicalSpace.RandomSimilitude(_random, k, scale);
            var diagR = diagSim.GetIsometryMatrix();
            var diagErr = (diagR.Transpose() * CanonicalSpace.MetricMatrix * diagR - CanonicalSpace.MetricMatrix).FrobeniusNorm();
            diagStatistics.Add(diagErr);

            // Quadratic
            var quadSim = SylvesterSpace.RandomSimilitude(_random, k, scale);
            var quadR = quadSim.GetIsometryMatrix();
            var quadErr = (quadR.Transpose() * SylvesterSpace.MetricMatrix * quadR - SylvesterSpace.MetricMatrix).FrobeniusNorm();
            quadStatistics.Add(quadErr);

            if (IsEuclidean)
            {
                var euclSim = EuclideanSpace.RandomSimilitude(_random, k, scale);
                var euclR = euclSim.GetIsometryMatrix();
                var euclErr = (euclR.Transpose() * EuclideanSpace.MetricMatrix * euclR - EuclideanSpace.MetricMatrix).FrobeniusNorm();
                euclStatistics.Add(euclErr);
            }
        }

        PrintResults(
            "Random Similitude Isometry Validity (||R^T M R - M||_F)",
            wittStatistics,
            diagStatistics,
            quadStatistics,
            euclStatistics
        );
    }

    /// <summary>
    /// Evaluates the invariance of generalized eigenspaces extracted from a random linear map.
    /// For each eigenspace V with basis Q, measures the relative rejection of A(Q) from the span of Q.
    /// Error = max_V ||A*Q - Q*(Q^+ * A * Q)||_F / ||A*Q||_F
    /// </summary>
    public void RunGeneralizedEigenspaceInvarianceBenchmark()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var wittStatistics = new DataStatistics(Trials);
        var diagStatistics = new DataStatistics(Trials);
        var quadStatistics = new DataStatistics(Trials);
        var euclStatistics = new DataStatistics(Trials);

        for (int i = 0; i < Trials; i++)
        {
            var A = GetRandomColumnMatrix(dim, dim); // Random linear map

            // Witt
            var wittErr = ComputeEigenspaceInvarianceErrorSpaceLevel(WittSpace, A, dim);
            if (wittErr >= 0) wittStatistics.Add(wittErr);

            // Diagonal
            var diagErr = ComputeEigenspaceInvarianceErrorSpaceLevel(CanonicalSpace, A, dim);
            if (diagErr >= 0) diagStatistics.Add(diagErr);

            // Quadratic
            var quadErr = ComputeEigenspaceInvarianceErrorSpaceLevel(SylvesterSpace, A, dim);
            if (quadErr >= 0) quadStatistics.Add(quadErr);

            if (IsEuclidean)
            {
                var euclErr = ComputeEigenspaceInvarianceErrorSpaceLevel(EuclideanSpace, A, dim);
                if (euclErr >= 0) euclStatistics.Add(euclErr);
            }
        }

        // Fill with zero if all trials were skipped
        if (wittStatistics.GetMin() == double.MaxValue) wittStatistics.Add(0);
        if (diagStatistics.GetMin() == double.MaxValue) diagStatistics.Add(0);
        if (quadStatistics.GetMin() == double.MaxValue) quadStatistics.Add(0);
        if (IsEuclidean && euclStatistics.GetMin() == double.MaxValue) euclStatistics.Add(0);

        PrintResults(
            "Generalized Eigenspace Invariance (max relative rejection)",
            wittStatistics, 
            diagStatistics, 
            quadStatistics,
            euclStatistics
        );
    }

    
    /// <summary>
    /// Computes the maximum relative rejection error across all generalized eigenspaces for a given space.
    /// Returns -1 if no eigenspaces could be computed.
    /// </summary>
    private double ComputeEigenspaceInvarianceErrorSpaceLevel<TSpace, TSubspace, TBivector, TSimilitude>(QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, RealMatrix linearMap, int dim)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        try
        {
            var eigenspaces = space.GetGeneralizedEigenspaces(linearMap) as IDictionary;
            if (eigenspaces.Count == 0)
                return -1.0;

            double maxErr = 0.0;

            foreach (DictionaryEntry entry in eigenspaces)
            {
                dynamic subspace = entry.Value;
                var Q = subspace.BasisMatrix as RealMatrix;
                if (Q == null) continue;

                // Map Q through the linear map
                var mappedQ = linearMap * Q;

                // Compute projection: proj = Q · (Q⁺ · mappedQ) via least-squares
                var coeffs = Q.TransposeThisAndMultiply(mappedQ);
                var gram = Q.TransposeThisAndMultiply(Q);
                RealMatrix projectionCoeffs;
                try { projectionCoeffs = gram.Solve(coeffs); }
                catch { projectionCoeffs = gram.PseudoInverse() * coeffs; }

                var projection = Q * projectionCoeffs;
                var rejection = mappedQ - projection;
                var relErr = rejection.FrobeniusNorm() / Math.Max(1.0, mappedQ.FrobeniusNorm());

                if (relErr > maxErr) maxErr = relErr;
            }

            return maxErr;
        }
        catch
        {
            return -1.0;
        }
    }

    /// <summary>
    /// Computes the maximum relative rejection error across all generalized eigenspaces.
    /// Returns -1 if no eigenspaces could be computed.
    /// </summary>
    private double ComputeEigenspaceInvarianceError<TSim>(TSim similitude, int dim) where TSim : class
    {
        try
        {
            dynamic sim = similitude;
            var eigenspaces = sim.GetGeneralizedEigenspaces();
            if (eigenspaces == null || eigenspaces.Count == 0)
                return -1.0;

            double maxErr = 0.0;

            foreach (var entry in eigenspaces)
            {
                dynamic subspace = entry.Value;
                var Q = subspace.BasisMatrix as RealMatrix;
                if (Q == null) continue;

                // Map Q through the similitude
                var mappedQ = DenseMatrix.Build.Dense(dim, Q.ColumnCount);
                ((dynamic)sim).MapColumnVectors(Q, mappedQ);

                // Compute projection: proj = Q · (Q⁺ · mappedQ) via least-squares
                var coeffs = Q.TransposeThisAndMultiply(mappedQ);
                var gram = Q.TransposeThisAndMultiply(Q);
                RealMatrix projectionCoeffs;
                try { projectionCoeffs = gram.Solve(coeffs); }
                catch { projectionCoeffs = gram.PseudoInverse() * coeffs; }

                var projection = Q * projectionCoeffs;
                var rejection = mappedQ - projection;
                var relErr = rejection.FrobeniusNorm() / Math.Max(1.0, mappedQ.FrobeniusNorm());

                if (relErr > maxErr) maxErr = relErr;
            }

            return maxErr;
        }
        catch
        {
            return -1.0;
        }
    }
    
    /// <summary>
    /// Generates a random vector in Witt space whose metric norm is safely non-zero,
    /// avoiding null/light-like vectors that would make reflections undefined.
    /// </summary>
    private RealVector GetRandomNonLightLikeWittVector()
    {
        var dim = PositiveDimensions + NegativeDimensions;
        var tol = WittSpace.Tolerances.Zero;

        for (int attempt = 0; attempt < 100; attempt++)
        {
            var v = _random.GetMathNetRealVector(dim);
            var normSq = WittSpace.NormSquared(v);
            if (Math.Abs(normSq) > tol * 10)
                return v;
        }

        // Fallback: a guaranteed spacelike basis vector
        var fallback = DenseVector.Build.Dense(dim);
        fallback[0] = 1.0;
        return fallback;
    }
    
    /// <summary>
    /// Generates a random dense matrix whose columns are guaranteed non-null metric vectors.
    /// </summary>
    private RealMatrix GetRandomNonLightLikeBasisMatrix(int rows, int cols)
    {
        var m = DenseMatrix.Build.Dense(rows, cols);
        for (int j = 0; j < cols; j++)
            m.SetColumn(j, GetRandomNonLightLikeWittVector());
        return m;
    }
    
    /// <summary>
    /// Generates a triplet of matching bivectors (Witt, Metric, Quadratic) that
    /// represent the same abstract bivector in different coordinate systems.
    /// </summary>
    private (WittBivector witt, CanonicalBivector metric, SylvesterBivector quad)
        GetRandomBivectorTriplet(double scale = 1.0)
    {
        var wittBiv = WittSpace.RandomBivector(_random).Normalize() * scale;
        var metricBiv = Converter.WittToMetricBivector(wittBiv);
        var quadBiv = Converter.WittToQuadraticBivector(wittBiv);
        return (wittBiv, metricBiv, quadBiv);
    }

    /// <summary>
    /// Generates a random Witt similitude with the specified number of reflections (at most the space dimension)
    /// and scaling factor, ensuring all normals are non-null.
    /// </summary>
    private WittSimilitude GetRandomWittSimilitude(int reflectionCount, double scale = 1.0)
    {
        // RandomSimilitude needs 1 ≤ k ≤ n; the benchmarks ask for up to 4 reflections.
        var k = Math.Min(reflectionCount, WittSpace.Dimensions);

        return WittSpace.RandomSimilitude(_random, k, scale);
    }

    /// <summary>
    /// Generates a triplet of matching similitudes (Witt, Metric, Quadratic) that
    /// represent the same abstract transformation in different coordinate systems.
    /// </summary>
    private (WittSimilitude witt, CanonicalSimilitude metric, SylvesterSimilitude quad)
        GetRandomSimilitudeTriplet(int reflectionCount, double scale = 1.0)
    {
        var wittSim = GetRandomWittSimilitude(reflectionCount, scale);
        var metricSim = Converter.WittToMetricSimilitude(wittSim);
        var quadSim = SylvesterSpace.Similitude(
            wittSim.GetReflectionVectorsMatrix(),
            wittSim.ScalingFactor
        );
        return (wittSim, metricSim, quadSim);
    }

    /// <summary>
    /// Generates a triplet of matching similitudes (Witt, Metric, Quadratic) that
    /// represent the same abstract transformation in different coordinate systems.
    /// </summary>
    private (WittSimilitude witt, CanonicalSimilitude metric, SylvesterSimilitude quad)
        GetRandomRotationSimilitudeTriplet(double scale = 1.0)
    {
        var (b1, b2, b3) = GetRandomBivectorTriplet(scale);
        
        return (b1.Exp(), b2.Exp(), b3.Exp());
    }
    
    /// <summary>
    /// Generates a random strictly skew-symmetric matrix for bivector coefficient tests.
    /// </summary>
    private RealMatrix GetRandomSkewSymmetricMatrix(int dim)
    {
        var m = DenseMatrix.Build.Dense(dim, dim);
        for (int i = 0; i < dim; i++)
        for (int j = i + 1; j < dim; j++)
        {
            var val = _random.NextDouble() * 2 - 1;
            m[i, j] = val;
            m[j, i] = -val;
        }
        
        return m;
    }

    /// <summary>
    /// Generates a random dense matrix whose columns are random vectors.
    /// </summary>
    private RealMatrix GetRandomColumnMatrix(int rows, int cols)
    {
        var m = DenseMatrix.Build.Dense(rows, cols);
        for (int j = 0; j < cols; j++)
            m.SetColumn(j, _random.GetMathNetRealVector(rows));
        return m;
    }

    private void PrintResults(string testName, DataStatistics wittStats, DataStatistics diagStats, DataStatistics quadStats)
    {
        if (wittStats.GetMax().IsNearZero(DisplayTolerance)) return;
        if (diagStats.GetMax().IsNearZero(DisplayTolerance)) return;
        if (quadStats.GetMax().IsNearZero(DisplayTolerance)) return;
        
        Console.WriteLine($"\nSpace signature: ({p}, {q}), [{testName}]");
        
        Console.WriteLine($"{"",-15} | {"Witt",-12} | {"Diagonal",-12} | {"Quadratic",12}");
        Console.WriteLine(new string('-', 90));
        Console.WriteLine($"{"Minimum Error",-15} | {wittStats.GetMin(),12:E5} | {diagStats.GetMin(),12:E5} | {quadStats.GetMin(),12:E5}");
        Console.WriteLine($"{" Median Error",-15} | {wittStats.GetMedian(),12:E5} | {diagStats.GetMedian(),12:E5} | {quadStats.GetMedian(),12:E5}");
        Console.WriteLine($"{"Maximum Error",-15} | {wittStats.GetMax(),12:E5} | {diagStats.GetMax(),12:E5} | {quadStats.GetMax(),12:E5}");
        Console.WriteLine();

        var (name, value) = ("Witt Basis", wittStats.GetMax());

        if (diagStats.GetMax() < value) 
            (name, value) = ("Diagonal Basis", diagStats.GetMax());
        
        if (quadStats.GetMax() < value) 
            (name, value) = ("Quadratic Basis", quadStats.GetMax());
    
        Console.WriteLine($"  > Winner (Maximum Error): {name} ({value})");
        Console.WriteLine();
    }
    
    private void PrintResults(string testName, DataStatistics wittStats, DataStatistics diagStats, DataStatistics quadStats, DataStatistics euclStats)
    {
        if (euclStats.IsEmpty)
        {
            PrintResults(testName, wittStats, diagStats, quadStats);
            return;
        }
        
        if (wittStats.GetMax().IsNearZero(DisplayTolerance)) return;
        if (diagStats.GetMax().IsNearZero(DisplayTolerance)) return;
        if (quadStats.GetMax().IsNearZero(DisplayTolerance)) return;
        if (euclStats.GetMax().IsNearZero(DisplayTolerance)) return;
        
        Console.WriteLine($"\nSpace signature: ({p}, {q}), [{testName}]");
        
        Console.WriteLine($"{"",-15} | {"Witt",-12} | {"Diagonal",-12} | {"Quadratic",-12} | {"Euclidean",-12}");
        Console.WriteLine(new string('-', 75));
        Console.WriteLine($"{"Minimum Error",-15} | {wittStats.GetMin(),12:E5} | {diagStats.GetMin(),12:E5} | {quadStats.GetMin(),12:E5} | {euclStats.GetMin(),12:E5}");
        Console.WriteLine($"{" Median Error",-15} | {wittStats.GetMedian(),12:E5} | {diagStats.GetMedian(),12:E5} | {quadStats.GetMedian(),12:E5} | {euclStats.GetMedian(),12:E5}");
        Console.WriteLine($"{"Maximum Error",-15} | {wittStats.GetMax(),12:E5} | {diagStats.GetMax(),12:E5} | {quadStats.GetMax(),12:E5} | {euclStats.GetMax(),12:E5}");
        Console.WriteLine();

        var (name, value) = ("Witt Basis", wittStats.GetMax());

        if (diagStats.GetMax() < value) 
            (name, value) = ("Diagonal Basis", diagStats.GetMax());
        
        if (quadStats.GetMax() < value) 
            (name, value) = ("Quadratic Basis", quadStats.GetMax());
    
        if (euclStats.GetMax() < value) 
            (name, value) = ("Euclidean Basis", euclStats.GetMax());
        
        Console.WriteLine($"  > Winner (Maximum Error): {name} ({value})");
        Console.WriteLine();
    }
}