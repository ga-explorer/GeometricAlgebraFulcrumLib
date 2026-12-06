using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Orthogonal;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Random;
using MathNet.Numerics.LinearAlgebra.Double;
using MathNet.Numerics.Statistics;
using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Modeling.Statistics.Continuous.Kde;

namespace GeometricAlgebraFulcrumLib.Samples.Algebra.GeometricAlgebra.Numerical
{
    /// <summary>
    /// https://en.wikipedia.org/wiki/Orthogonal_Procrustes_problem
    /// </summary>
    public static class OrthogonalProcrustesProblemSamples
    {
        public static void Example1()
        {
            const int n = 7;
            var randGen = new Random(10);

            var matrix = 
                randGen.GetMathNetOrthogonalMatrix(n);
            
            var versor = 
                matrix.OrthogonalMatrixToVersor();

            var matrixR = versor.VersorToMatrix(n);
            var error = (matrix - matrixR).FrobeniusNorm();

            Console.WriteLine($"Original matrix: {matrix}");
            Console.WriteLine($"Reconstructed matrix: {matrixR}");
            Console.WriteLine($"Reconstruction error: {error}");
        }
        
        public static void UniformVectorGenerationExample()
        {
            const int n = 10;
            var randGen = new Random(10);
            //var angle = LinFloat64PolarAngle.CreateFromDegrees(47);

            for (var i = 0; i < 100000; i++)
            {
                var angle = randGen.GetFloat64(0, 180).DegreesToPolarAngle();

                var vector = randGen.GetMathNetRealVector(n, 20d);
                var v = randGen.GetMathNetRealVectorWithAngle(vector, angle);

                var a = vector.GetAngle(v);

                Debug.Assert(vector.L2Norm().IsNearEqual(v.L2Norm()));
                Debug.Assert(a.IsNearEqual(angle, 1e-10));
            }
        }

        public static void RotationSolverExample()
        {
            const int n = 100;
            var randGen = new Random(10);
            
            var angle = randGen.GetFloat64(5, 85).DegreesToPolarAngle();

            var u1 = randGen.GetMathNetRealVector(n);
            var v1 = randGen.GetMathNetRealVector(n);

            var u2 = randGen.GetMathNetRealVectorWithAngle(u1, angle);
            var v2 = randGen.GetMathNetRealVectorWithAngle(v1, angle);

            var uMatrix = Matrix.Build.DenseOfColumnVectors(u1, u2);
            var vMatrix = Matrix.Build.DenseOfColumnVectors(v1, v2);

            var rotationPlanes = 
                uMatrix.GetOptimalEuclideanFramePlaneRotations(vMatrix);

            Debug.Assert(rotationPlanes.IsValidMinimal());

            for (var i = 0; i < rotationPlanes.Count; i++)
            {
                var r = rotationPlanes[i];
                
                //Console.WriteLine($"Rx = {r.BasisA}");
                //Console.WriteLine($"Ry = {r.BasisA}");
                Console.WriteLine($"Ra = {r.Angle}");
            }
        }
        
        public static void RotationComposerExample()
        {
            const int n = 10;
            const int k = 10000;
            var randGen = new Random(10);
            
            var angle = randGen.GetFloat64(5, 85).DegreesToPolarAngle();

            var u1 = randGen.GetMathNetRealVector(n);
            var v1 = randGen.GetMathNetRealVector(n);

            var u2 = randGen.GetMathNetRealVectorWithAngle(u1, angle);
            var v2 = randGen.GetMathNetRealVectorWithAngle(v1, angle);

            var uMatrix = Matrix.Build.DenseOfColumnVectors(u1, u2);
            var vMatrix = Matrix.Build.DenseOfColumnVectors(v1, v2);

            var refRotationPlanes1 = 
                uMatrix.GetOptimalEuclideanFramePlaneRotations(vMatrix);
            
            Debug.Assert(refRotationPlanes1.IsValidMinimal());
            
            var refAngleRms1 = 
                refRotationPlanes1.Select(p => p.Angle.DegreesValue).RootMeanSquare();

            Console.WriteLine(refAngleRms1);
            Console.WriteLine();

            var refRotationPlanes2 = 
                uMatrix.GetOptimalEuclideanSubspacePlaneRotations(vMatrix);
            
            Debug.Assert(refRotationPlanes2.IsValidMinimal());

            var refAngleRms2 = 
                refRotationPlanes2.Select(p => p.Angle.DegreesValue).RootMeanSquare();

            Console.WriteLine(refAngleRms2);
            Console.WriteLine();

            var rotationSampler = new SubspaceRotationComposer(uMatrix, vMatrix);

            var angleRmsList = new List<double>(k);
            var minAngleRms = refAngleRms2;
            for (var i = 0; i < k; i++)
            {
                var rotationPlanes = 
                    rotationSampler.GetRandomRotationPlanesList();
                
                Debug.Assert(rotationPlanes.IsValidMinimal());

                var angleRms = 
                    rotationPlanes.Select(p => p.Angle.DegreesValue).RootMeanSquare();

                angleRmsList.Add(angleRms);

                if (angleRms < minAngleRms) 
                    minAngleRms = angleRms;
            }

            if (minAngleRms < refAngleRms2)
                Console.WriteLine(minAngleRms);

            var pdf1 = new GaussianKde(angleRmsList);
            var pdf2 = new ChebyshevKde(angleRmsList);
            var (xMin, xMax) = angleRmsList.GetMinMax();

            pdf1.SavePdfPlot(xMin, xMax, @"D:\PDF1.png");
            pdf1.SaveCdfPlot(xMin, xMax, @"D:\CDF1.png");
            
            pdf2.SavePdfPlot(xMin, xMax, @"D:\PDF2.png");
            pdf2.SaveCdfPlot(xMin, xMax, @"D:\CDF2.png");
        }

    }
}
