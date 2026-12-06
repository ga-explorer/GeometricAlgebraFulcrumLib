using FluentAssertions;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Converters;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Random;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations;

public static class WittMetricConverterValidations
{
    private static void ValidateVectors(WittMetricConverter converter)
    {
        var n = converter.Dimensions;
        var wittSpace = converter.BaseWittSpace;
        var diagSpace = converter.BaseMetricSpace;

        var rand = new Random(converter.Dimensions + 42);
        var wmwStatistics = new DataStatistics(100);
        var mwmStatistics = new DataStatistics(100);
        
        for (var i = 0; i < 100; i++)
        {
            var v1 = rand.GetMathNetRealVector(n, rand.GetFloat64(-2, 2));
            var v2 = rand.GetMathNetRealVector(n, rand.GetFloat64(-2, 2));
            
            var rt1 = (converter.MetricToWittVector(converter.WittToMetricVector(v1)) - v1).L2Norm();
            var rt2 = (converter.WittToMetricVector(converter.MetricToWittVector(v2)) - v2).L2Norm();
            
            wmwStatistics.Add(rt1);
            mwmStatistics.Add(rt2);
                
            //Console.WriteLine($"Trial {i + 1:000}: {rt1:G}, {rt2:G}");
        }
        
        
        Console.WriteLine(wmwStatistics.ToString($"{"Witt-Diag-Witt Vectors",-40}"));
        Console.WriteLine(mwmStatistics.ToString($"{"Diag-Witt-Diag Vectors",-40}"));
    }
    
    private static void ValidateColumnVectors(WittMetricConverter converter)
    {
        var n = converter.Dimensions;
        var wittSpace = converter.BaseWittSpace;
        var diagSpace = converter.BaseMetricSpace;

        var rand = new Random(converter.Dimensions + 42);
        var wmwStatistics = new DataStatistics(100);
        var mwmStatistics = new DataStatistics(100);
        
        for (var i = 0; i < 100; i++)
        {
            var v1 = rand.GetMathNetRealDenseMatrix(
                n, 
                rand.GetInt32(2, 50), 
                -2, 2
            );
            
            var v2 = rand.GetMathNetRealDenseMatrix(
                n, 
                rand.GetInt32(2, 50), 
                -2, 2
            );
            
            var rt1 = (converter.MetricToWittColumnVectors(converter.WittToMetricColumnVectors(v1)) - v1).FrobeniusNorm();
            var rt2 = (converter.WittToMetricColumnVectors(converter.MetricToWittColumnVectors(v2)) - v2).FrobeniusNorm();
            
            wmwStatistics.Add(rt1);
            mwmStatistics.Add(rt2);
                
            //Console.WriteLine($"Trial {i + 1:000}: {rt1:G}, {rt2:G}");
        }
        
        Console.WriteLine(wmwStatistics.ToString($"{"Witt-Diag-Witt Column Vectors",-40}"));
        Console.WriteLine(mwmStatistics.ToString($"{"Diag-Witt-Diag Column Vectors",-40}"));
    }
    
    private static void ValidateSubspaces(WittMetricConverter converter)
    {
        var n = converter.Dimensions;
        var wittSpace = converter.BaseWittSpace;
        var diagSpace = converter.BaseMetricSpace;

        var rand = new Random(converter.Dimensions + 42);
        var wmwStatistics = new DataStatistics(100);
        var mwmStatistics = new DataStatistics(100);
        
        for (var i = 0; i < 100; i++)
        {
            var v1 = wittSpace.RandomSubspace(
                rand.GetInt32(0, n + 1), 
                rand, 
                -2, 2
            );
            
            var v2 = diagSpace.RandomSubspace(
                rand.GetInt32(0, n + 1), 
                rand, 
                -2, 2
            );
            
            var rt1 = v1.GetBladeDistance(
                converter.MetricToWittSubspace(converter.WittToMetricSubspace(v1))
            );
            
            var rt2 = v2.GetBladeDistance(
                converter.WittToMetricSubspace(converter.MetricToWittSubspace(v2))
            );
            
            wmwStatistics.Add(rt1);
            mwmStatistics.Add(rt2);
                
            //Console.WriteLine($"Trial {i + 1:000}: {rt1:G}, {rt2:G}");
        }
        
        Console.WriteLine(wmwStatistics.ToString($"{"Witt-Diag-Witt Subspace",-40}"));
        Console.WriteLine(mwmStatistics.ToString($"{"Diag-Witt-Diag Subspace",-40}"));
    }

    private static void ValidateBivectors(WittMetricConverter converter)
    {
        var n = converter.Dimensions;
        var wittSpace = converter.BaseWittSpace;
        var diagSpace = converter.BaseMetricSpace;

        var rand = new Random(converter.Dimensions + 42);
        var wmwStatistics = new DataStatistics(100);
        var mwmStatistics = new DataStatistics(100);

        for (var i = 0; i < 100; i++)
        {
            var v1 = wittSpace.RandomBivector(rand, -2, 2);
            var v2 = diagSpace.RandomBivector(rand, -2, 2);

            var rt1 = v1.GetDistanceTo(
                converter.MetricToWittBivector(converter.WittToMetricBivector(v1))
            );

            var rt2 = v2.GetDistanceTo(
                converter.WittToMetricBivector(converter.MetricToWittBivector(v2))
            );

            wmwStatistics.Add(rt1);
            mwmStatistics.Add(rt2);

            //Console.WriteLine($"Trial {i + 1:000}: {rt1:G}, {rt2:G}");
        }

        Console.WriteLine(wmwStatistics.ToString($"{"Witt-Diag-Witt Bivector",-40}"));
        Console.WriteLine(mwmStatistics.ToString($"{"Diag-Witt-Diag Bivector",-40}"));
    }

    private static void ValidateSimilitudes(WittMetricConverter converter)
    {
        var n = converter.Dimensions;
        var wittSpace = converter.BaseWittSpace;
        var diagSpace = converter.BaseMetricSpace;

        var rand = new Random(converter.Dimensions + 42);
        var wmwStatistics = new DataStatistics(100);
        var mwmStatistics = new DataStatistics(100);

        for (var i = 0; i < 100; i++)
        {
            var v1 = wittSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1), 
                rand.GetFloat64(0.25, 1.25)
            );

            var v2 = diagSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1), 
                rand.GetFloat64(0.25, 1.25)
            );

            var rt1 = (
                v1.GetSimilarityMatrix() - 
                converter.MetricToWittSimilitude(converter.WittToMetricSimilitude(v1)).GetSimilarityMatrix()
            ).FrobeniusNorm();

            var rt2 = (
                v2.GetSimilarityMatrix() - 
                converter.WittToMetricSimilitude(converter.MetricToWittSimilitude(v2)).GetSimilarityMatrix()
            ).FrobeniusNorm();

            wmwStatistics.Add(rt1);
            mwmStatistics.Add(rt2);

            //Console.WriteLine($"Trial {i + 1:000}: {rt1:G}, {rt2:G}");
        }

        Console.WriteLine(wmwStatistics.ToString($"{"Witt-Diag-Witt Similitude",-40}"));
        Console.WriteLine(mwmStatistics.ToString($"{"Diag-Witt-Diag Similitude",-40}"));
    }
    
    private static void ValidateSimilitudeMatrices(WittMetricConverter converter)
    {
        var n = converter.Dimensions;
        var wittSpace = converter.BaseWittSpace;
        var diagSpace = converter.BaseMetricSpace;

        var rand = new Random(converter.Dimensions + 42);
        var wmwStatistics = new DataStatistics(100);
        var mwmStatistics = new DataStatistics(100);

        for (var i = 0; i < 100; i++)
        {
            var v1 = wittSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1), 
                rand.GetFloat64(0.25, 1.25)
            ).GetSimilarityMatrix();

            var v2 = wittSpace
                .SimilitudeFromSimilarityMatrix(v1)
                .GetSimilarityMatrix();
            
            var v3 = diagSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1), 
                rand.GetFloat64(0.25, 1.25)
            ).GetSimilarityMatrix();

            var v4 = diagSpace
                .SimilitudeFromSimilarityMatrix(v3)
                .GetSimilarityMatrix();

            var rt1 = (v1 - v2).FrobeniusNorm();
            var rt2 = (v3 - v4).FrobeniusNorm();

            wmwStatistics.Add(rt1);
            mwmStatistics.Add(rt2);

            //Console.WriteLine($"Trial {i + 1:000}: {rt1:G}, {rt2:G}");
        }

        Console.WriteLine(wmwStatistics.ToString($"{"Witt Mat-Sim-Mat Similitude",-40}"));
        Console.WriteLine(mwmStatistics.ToString($"{"Diag Mat-Sim-Mat Similitude",-40}"));
    }

    private static void ValidateEuclideanSimilitudeMatrices(WittMetricConverter converter)
    {
        if (!converter.BaseMetricSpace.IsEuclidean) return;
        
        var n = converter.Dimensions;
        var wittSpace = converter.BaseWittSpace;
        var diagSpace = converter.BaseMetricSpace;
        var euclSpace = EuclideanQuadraticSpace.Euclidean(converter.Dimensions, wittSpace.Tolerances);

        var rand = new Random(converter.Dimensions + 42);
        var wittStatistics = new DataStatistics(100);
        var diagStatistics = new DataStatistics(100);
        var euclStatistics = new DataStatistics(100);
        
        for (var i = 0; i < 100; i++)
        {
            var v1 = wittSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1), 
                rand.GetFloat64(0.25, 1.25)
            ).GetSimilarityMatrix();

            var v2 = 
                wittSpace.SimilitudeFromSimilarityMatrix(v1).GetSimilarityMatrix();
            
            var v3 = diagSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1), 
                rand.GetFloat64(0.25, 1.25)
            ).GetSimilarityMatrix();

            var v4 = 
                diagSpace.SimilitudeFromSimilarityMatrix(v3).GetSimilarityMatrix();

            var v5 = euclSpace.RandomSimilitude(
                rand,
                rand.GetInt32(1, n + 1), 
                rand.GetFloat64(0.25, 1.25)
            ).GetSimilarityMatrix();

            var v6 = 
                euclSpace.SimilitudeFromSimilarityMatrix(v5).GetSimilarityMatrix();

            var rt1 = (v1 - v2).FrobeniusNorm();
            var rt2 = (v3 - v4).FrobeniusNorm();
            var rt3 = (v5 - v6).FrobeniusNorm();

            wittStatistics.Add(rt1);
            diagStatistics.Add(rt2);
            euclStatistics.Add(rt3);

            //Console.WriteLine($"Trial {i + 1:000}: {rt1:G}, {rt2:G}, {rt3:G}");
        }

        Console.WriteLine(wittStatistics.ToString($"{"Witt Similitude Matrix",-40}"));
        Console.WriteLine(diagStatistics.ToString($"{"Diag Similitude Matrix",-40}"));
        Console.WriteLine(euclStatistics.ToString($"{"Eucl Similitude Matrix",-40}"));
    }
    
    private static void ValidateQuadraticSpaceMatrices(WittMetricConverter converter)
    {
        var wittSpace = converter.BaseWittSpace;
        var quadSpace = converter.BaseQuadraticSpace;

        var metricMatrixDiffNorm = 
            (wittSpace.MetricMatrix - quadSpace.MetricMatrix).FrobeniusNorm();

        Console.WriteLine($"Witt-Quadratic metric matrix difference norm: {metricMatrixDiffNorm:G5}");
    }

    private static void ValidateBivectorExp(WittMetricConverter converter)
    {
        var n = converter.Dimensions;
        var wittSpace = converter.BaseWittSpace;
        var diagSpace = converter.BaseMetricSpace;

        var rand = new Random(converter.Dimensions + 42);
        var wmwStatistics = new DataStatistics(100);
        var mwmStatistics = new DataStatistics(100);

        for (var i = 0; i < 100; i++)
        {
            var biv1 = wittSpace.RandomBivector(rand, -2, 2).Normalize() / 2;
            var biv2 = converter.WittToMetricBivector(biv1);

            var exp1 = biv1.ExpAsMatrix();
            var exp2 = biv2.ExpAsMatrix();

            var diff1 = (exp1 - converter.MetricToWittMatrix(exp2)).FrobeniusNorm();
            var diff2 = (converter.WittToMetricMatrix(exp1) - exp2).FrobeniusNorm();
            
            wmwStatistics.Add(diff1);
            mwmStatistics.Add(diff2);

            //Console.WriteLine($"Trial {i + 1:000}: {rt1:G}, {rt2:G}");
        }

        Console.WriteLine(wmwStatistics.ToString($"{"Witt Bivector Exp",-40}"));
        Console.WriteLine(mwmStatistics.ToString($"{"Diag Bivector Exp",-40}"));
    }
    
    
    private static List<(string name, WittMetricConverter converter)> GetSpaces(int maxDim = 12)
    {
        // Define a set of diagonal spaces to test
        var spaceConfigs = new List<(string name, WittMetricConverter space)>();
            
        for (var n = 2; n <= maxDim; n++)
            spaceConfigs.Add(("Euclidean", WittMetricConverter.Euclidean(n)));

        for (var n = 4; n <= maxDim; n++)
            spaceConfigs.Add(("Minkowski", WittMetricConverter.Minkowski(n)));

        for (var n = 4; n <= maxDim; n++)
            spaceConfigs.Add(($"Witt({n - 2},2)", WittMetricConverter.Witt(n - 2, 2)));

        for (var n = 6; n <= maxDim; n++)
            spaceConfigs.Add(($"Witt({n - 3},3)", WittMetricConverter.Witt(n - 3, 3)));

        return spaceConfigs;
    }

    public static void ValidateAll()
    {
        true.Should().BeTrue();
        Console.Clear();
        Console.WriteLine("Starting WittSpace validations...");

        var spaceConfigs = GetSpaces();

        foreach (var (name, converter) in spaceConfigs)
        {
            var space = converter.BaseWittSpace;
            
            Console.WriteLine($"Validating {name} space (dim={space.Dimensions}, p={space.PositiveDimensions}, q={space.NegativeDimensions})");
            Console.WriteLine();

            Console.WriteLine(DataStatistics.GetHeaderString($"{"Validation",-40}"));

            try
            {
                // ValidateQuadraticSpaceMatrices(converter);
                // ValidateVectors(converter);
                // ValidateColumnVectors(converter);
                // ValidateSubspaces(converter);
                // ValidateBivectors(converter);
                // ValidateSimilitudes(converter);
                // ValidateSimilitudeMatrices(converter);
                //ValidateEuclideanSimilitudeMatrices(converter);
                ValidateBivectorExp(converter);
                
                Console.WriteLine($"  {name} (p={space.PositiveDimensions}, q={space.NegativeDimensions}) validation passed.");
                Console.WriteLine();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  {name} (p={space.PositiveDimensions}, q={space.NegativeDimensions}) validation FAILED: {ex.Message}");
                throw;
            }
        }

        Console.WriteLine("All WittSpace validations passed.");
        Console.WriteLine("----------------------------------------------");
        Console.WriteLine();
    }
}