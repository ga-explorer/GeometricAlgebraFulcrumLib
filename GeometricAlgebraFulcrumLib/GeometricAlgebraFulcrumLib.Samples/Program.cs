using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Samples;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256;
using GeometricAlgebraFulcrumLib.Samples.Research;

namespace GeometricAlgebraFulcrumLib.Samples
{
    internal class Program
    {
        public static void RunUtilitiesSamples()
        {
            //KaTeXSamples1.Example1();
            //Samples.SortingNetworkCodeSamples.BenchmarkExample1();
            //CombinationGeneratorSamples.Example1();
            Utilities.Structures.IndexSets.BasicSamples.GetPrevSameSizeExample1();
            //Samples.IndexSets.Samples1.GetPrevSameSizeExample();
        }

        public static void RunAlgebraSamples()
        {
            //IntegrationExamples.RunAllExamples();

            //LinFloat64BivectorAlignment.Example();
            //LinFloat64BivectorUtils.Example();

            //BivectorSchurDecompositionSamples.TridiagonalBivectorEigenDecompositionExample4();
            //HouseholderReflectionUtils.FactorizationExample4();
            //RealSchurReductionUtils.SkewSymmetricTriDiagonalExample2();
            //HouseholderReflectionUtils.ReductionExample4();
            //Samples.Matlab.GeometricAlgebra.Samples1.Example1();
            //Samples.Algebra.GeometricAlgebra.MultivectorInverseSamples.Example4();
            //Samples.Algebra.GeometricAlgebra.ERationalMultivectorSamples.Example1();
            //Samples.Algebra.GeometricAlgebra.BivectorRotationSamples.MultivectorFunctionsExample1();
            //Samples.Algebra.GeometricAlgebra.BivectorSchurDecomposition.Example1();
            //Samples.Algebra.GeometricAlgebra.Numerical.Samples1.Example1();
            //Samples.Algebra.LinearAlgebra.BasisVectorSamples.ValidateVectorPairsNormals();
            //Samples.Algebra.LinearAlgebra.RotationSamples.ValidateVectorToVectorRotationAxisAngle();
            //Samples.Algebra.LinearAlgebra.RotationSamples.ValidateVectorToVectorRotationQuaternion();

            //Samples.Algebra.Polynomials.BernsteinPolynomialSamples.PeriodicExample2();

            //Samples.Algebra.Scalars.DecimalScalarsSamples.Example1();
            //Algebra.GeometricAlgebra.Numerical.OrthogonalProcrustesProblemSamples.RotationComposerExample();

            MinkowskiQuadraticSpaceSamples.BasicOperationsExample();
        }
        
        public static void RunModelingSamples()
        {
            //var testClass = new BasisBladeTests();
            //testClass.TestGpReverse();

            //var testClass = new MultivectorStoragesTests();
            //testClass.ClassInit();

            //testClass.AssertCorrectInitialization();

            //testClass.AssertBinaryWithSelfOperations();

            //var functionNames = new[] { "add", "subtract", "op", "gp", "lcp", "rcp", "fdp", "hip", "cp", "acp" };
            //foreach (var functionName in functionNames)
            //    testClass.AssertCorrectBinaryOperations(functionName);

            //var functionNames = new[] { "leftTimesScalar", "rightTimesScalar", "divideByScalar", "gpSquared", "gpReverse" };
            //foreach (var functionName in functionNames)
            //    testClass.AssertCorrectUnaryOperations(functionName);

            //var functionNames = new[] { "spSquared", "spReverse" };
            //foreach (var functionName in functionNames)
            //    testClass.AssertCorrectUnaryOperationsWithScalarOutput(functionName);

            //CodeComposer.Sample1.Execute2();
            //EuclideanMultivectorOperations3D.Execute();

            //HilbertTransform.Execute();

            //MultiDerivativeSample.Execute();

            //Symbolic.AngouriMath.Sample1.Execute();
            //CodeComposer.Sample1.Execute();

            //Symbolic.SymbolicRotorsSample.Example11();
            //Browser.Sample1.Example5();

            //AutoDiff.AutoDiffSamples.Example1();
            //AutoDiff.AutoDiffSamples.Example2();
            //AutoDiff.AutoDiffSamples.Example3();
            //AutoDiff.AutoDiffSamples.Example4();
            //AutoDiff.AutoDiffSamples.Example5();

            //Numeric.ChebyshevSamples.Example3();
            //DifferentialGeometry.DifferentialFunctionSamples.Example3();
            //DifferentialGeometry.DifferentialCurveSamples.Example1();

            //PowerSystems.SystemIdentification.DFIGTest1OpenLoopSample.Example2();
            //PowerSignalVisualizationSample1.Execute();

            //Samples.Modeling.Geometry.Parametric.Path3DSamples.SignalScalingExample();
            //Samples.Modeling.Temporal.Float64ScalarSignalSamples.BasicSignalsExample();

            //Graphics.KonvaJs.Sample1.Example1();
            //Graphics.KonvaJs.Sample1.Example2();
            //Samples.Modeling.Geometry.Parametric.ParametricCurve3DSamples.Example1();
            //Samples.Modeling.Graphics.BabylonJs.DifferentialCurveAnimationSample.Example1();
            //Graphics.BabylonJs.AnimationSamples.Example1();
            //Graphics.BabylonJs.AnimationSamples.Example2();
            //Graphics.BabylonJs.AnimationSamples.Example3();
            //Graphics.BabylonJs.AnimationSamples.Example4();
            //Graphics.BabylonJs.RotorFamilySamples.Example2();
            //Graphics.BabylonJs.CurveSamples.Example3();
            //Graphics.Basic.QuaternionRotationSample.Example4();
            //Graphics.BabylonJs.Sample1.Example2();
            //Graphics.BabylonJsSnapshotsSample.TakeSnapshots();
            //Graphics.Animations.Sample1.Example2();

            //Numeric.SnelliusPothenotProblem.Execute();
            //Numeric.ComplexSnelliusPothenotProblem.BenchmarkComplexTriangulation();

            //Numeric.InterpolationSample.Example9();
            //EuclideanGeometry.RotationSamples.Example1();
            //Symbolic.SymbolicGramSchmidtSample.Example1();
            //EigenSubspaceSamples.Example1();
            //ReflectionSamples.ReflectionMatrixToHyperPlaneReflectionsSample(5, 3);

            //for (var n = 3; n <= 8; n++)
            //    EuclideanGeometry.RotationSamples.CirculantMatrixToSimpleRotationsSample(n);

            //Numeric.XGaMultivectorValidationSamples.Example1();
            //Numeric.XGaMultivectorValidationSamples.Example2();
            //Numeric.XGaMultivectorValidationSamples.Example3();
            //Numeric.XGaMultivectorValidationSamples.Example4();
            //Numeric.XGaMultivectorValidationSamples.Example5();
            //Numeric.XGaMultivectorValidationSamples.Example6();
            //Numeric.XGaMultivectorValidationSamples.Example7();
            //Numeric.XGaMultivectorValidationSamples.Example8();
            //Numeric.XGaMultivectorValidationSamples.Example9();
            //Numeric.XGaMultivectorValidationSamples.Example10();
            //Numeric.XGaMultivectorValidationSamples.Example11();
            //Numeric.XGaMultivectorValidationSamples.Example12();

            //EuclideanGeometry.QuaternionSamples.Validations();
            //EuclideanGeometry.GramSchmidtSamples.Example2();
            //EuclideanGeometry.GramSchmidtSamples.Example3();
            //EuclideanGeometry.GramSchmidtSamples.Example4();
            //EuclideanGeometry.RotationSamples.ValidationsExample3D();
            //EuclideanGeometry.RotationSamples.Validations();
            //EuclideanGeometry.RotationSamples.OutermorphismMatrixToRotationsSample(5);
            //EuclideanGeometry.ReflectionSamples.Example4();
            //EuclideanGeometry.OrthogonalLinearMapSequenceSamples.Example4();
            //EuclideanGeometry.VectorRotationSamples.NumericExample1();

            //GAPoT.SimpleKirchhoffRotationSamples.Example3();
            //GAPoT.SymmetricHarmonicsSymbolicSample.Execute();
            //GAPoT.SymmetricalComponentsSamples.SymbolicSymmetricalComponentsSample(3);

            //PowerSystems.GeometricFrequency.NumericGeometricFrequencySample.Example2();
            //PowerSystems.GeometricFrequency.SymbolicAngularVelocitySample.Example1();
            //PowerSystems.GeometricFrequency.NumericGeometricFrequencySample.SymbolicNumericValidationExample2();
            //PowerSystems.GeometricFrequency.SymbolicGeometricFrequencySample.Example1();
            //PowerSystems.GeometricFrequency.SymbolicHarmonicsSample.Example2();
            //PowerSystems.GeometricFrequency.LargeDataSetSample.GenerateDownSampledSignal(8);
            //PowerSystems.GeometricFrequency.LargeDataSetSample.PlotData();
            //PowerSystems.GeometricFrequency.RlCircuitPaperSample.Example4();
            //PowerSystems.GeometricFrequency.SymbolicValidationSample.Example3D();
            //PowerSystems.GeometricFrequency.NumericValidationSample.Example1();

            //PowerSystems.SystemIdentification.Model3Samples.Example2();

            //SymbolicBSplineSample.Example2();
            //NumericPhCurveSamples.Example3();
            //SymbolicBernsteinPolynomialsSample.Example5();
            //SymbolicPhConstruction3DSample.Example2();
            //SymbolicPhConstruction2DSample.Example2();
            //SymbolicRotorsSample.Example9();
            //NumericRotorsSample.Example12();
            //SymbolicScalingRotors3DSample.Example3();
            //SymbolicScalingRotors2DSample.Example3();
            //NumericPhSplineCurveSamples.Example1();

            //MetaProgramming.CSharp.GradedMultivectorLibSample.GenerateCode();
            //MetaProgramming.Matlab.GradedMultivectorLibSample.GenerateCode();

            //CGa5DBasicSamples.BasisInfoTableExample();

            //PGaSamples.PGaBasisExample();

            //Samples.Modeling.Graphics.PovRay.Sample1.Example3();
            //Samples.Modeling.Graphics.PovRay.Sample2.Example1();
            //Samples.Modeling.Graphics.BabylonJs.RotorFamilySamples.BabylonJsExample();
            //Samples.Modeling.Graphics.PovRay.VisualizationSamples.ParametricCurveExample();
            //Samples.Modeling.Graphics.PovRay.VisualizationSamples.RotorFamilyExample();
            //Samples.Modeling.Temporal.Sample1.Example2();
            //Samples.Modeling.Graphics.PovRay.PolarGridGenerator.GenerateImage();
            
            //UavTrajectoryOptimization.IllustratedExample();
            //PolygonRenderingSamples.Example3();

            //PhCurve2DSamples.ConstrainedPositionsExample();
            //PhCurve2DSamples.ConstrainedTangentsExample();
            //PhCurve2DSamples.ConstrainedAccelerationsExample2();
            //PhCurve2DSamples.CuspDetectionExample();
            //PhCurve2DSamples.GetAreaExample1();
            //PhCurve2DSamples.LineJoinExample1();

            Samples.Modeling.Geometry.CGa.CGaVoronoiSamples.Example2D();

        }

        public static void RunGraphicsSamples()
        {
            Modeling.Graphics.Blender.Samples.Example1();
        }

        public static void RunMatlabSamples()
        {
            Algebra.Matlab.GeometricAlgebra.Samples1.Example3();
        }

        static void Main(string[] args)
        {
            //for (var i = 0; i < 10; i++)
            //    UavTrajectoryOptimization.IllustratedExample();

            //RunAlgebraSamples();

            //EdlMultiPointGeneticOptimizer.Example1();
            //DiagonalCGaValidations.ValidateAll();
            //DiagonalCGaDecoderValidations.ValidateAll();
            //new RealSchurMatrixFunctionsValidator().RunAllValidations();
            // new SparseSkewSymmetricMatrixSchurReductionValidations2().ValidateAll();

            //WittMetricQuadraticValidations.ValidateAll();
            //MatrixExpRobustnessEvaluator.RunEvaluations();
            //RotorPipelineTracer.Trace();
            //WittSpaceRobustnessEvaluator.TestEvaluation();
            //WittMetricConverterValidations.ValidateAll();

            // MultiDoubleSelfTest.Run(Console.WriteLine);
                
            const int trials = 100;
            var dimensionList = new[] {2, 3, 4, 5, 6, 7};
            
            // CGaImplementationComparisonEvaluator.RunFullComparisons(dimensionList, trials);
            // WittSpaceCGaAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            
            // GrassmannSpaceAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // GrassmannSubspaceAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // GrassmannBivectorAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // GrassmannSimilitudeAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            
            // EuclideanSpaceAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // EuclideanSubspaceAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // EuclideanBivectorAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // EuclideanSimilitudeAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            
            // CanonicalSpaceAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // CanonicalSubspaceAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // CanonicalBivectorAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // CanonicalSimilitudeAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            
            // WittSpaceAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // WittSubspaceAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // WittBivectorAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // WittSimilitudeAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);

            // SylvesterSpaceAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // SylvesterSubspaceAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // SylvesterBivectorAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // SylvesterSimilitudeAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);

            // QuadraticSpacesEuclideanAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // QuadraticSubspacesEuclideanAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // QuadraticBivectorsEuclideanAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // QuadraticSimilitudesEuclideanAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
                
            // QuadraticSpacesWittAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // QuadraticSubspacesWittAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // QuadraticBivectorsWittAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // QuadraticSimilitudesWittAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            
            // SpacesAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            // SubspacesAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            BivectorsAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            SimilitudesAccuracyEvaluator.RunFullBenchmarks(dimensionList, trials);
            
            // PseudoEuclideanAccuracyEvaluator.RunFullBenchmarks(
            //     [(10, 0), (0, 10), (7, 3), (3, 7), (5, 5)],
            //     trials
            // );

            //QuadraticSpaceValidations.ValidateAll();

            //GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu.Samples2.RunSamples();
            //GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Samples.SceneSamples.RenderAllPrimitivesScene();
            //GeometricAlgebraFulcrumLib.Samples.Modeling.Graphics.HelixToolkit.Samples1.Example1();
            //RenderEngineSamples.Example2();
            //Samples3.Example1();
        }
    }
}
