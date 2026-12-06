using BenchmarkDotNet.Attributes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using MathNet.Numerics.LinearAlgebra;
using System;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;

namespace GeometricAlgebraFulcrumLib.Benchmarks.LinearAlgebra.Numerical
{
    // [MemoryDiagnoser] tracks the GC allocations, which is crucial when testing .Clone()
    [MemoryDiagnoser]
    [RankColumn]
    public class MathNetCloningBenchmarks
    {
        //// 0, 10, 100, 1K, 10K, 100K, 1M elements
        //[Params(0, 1, 10, 100, 1000, 10000, 100000, 1000000)]
        //public int VectorSize { get; set; }

        // 0x0, 3x3 (9 elements), 10x10 (100 elements), 100x100 (10K elements), 1000x1000 (1M elements)
        [Params(0, 1, 5, 10, 100, 1000)]
        public int MatrixDimension { get; set; }

        //private Vector<double> _denseVector;
        //private Vector<double> _sparseVector;
        private Matrix<double> _denseMatrix;
        private Matrix<double> _sparseMatrix;

        [GlobalSetup]
        public void Setup()
        {
            var random = new Random(10);

            //// --- Vector Setup ---
            //_denseVector = Vector<double>.Build.Dense(VectorSize, 1.0);
            //_sparseVector = Vector<double>.Build.Sparse(VectorSize);

            //// Populate Sparse Vector with ~10% fill rate
            //if (VectorSize > 0)
            //{
            //    for (int i = 0; i < VectorSize; i += 10)
            //    {
            //        _sparseVector[i] = 1.0;
            //    }
            //}

            // --- Matrix Setup ---
            _denseMatrix = Matrix<double>.Build.DenseOfArray(random.GetFloat64Array2D(MatrixDimension, MatrixDimension, -2, 2));
            _sparseMatrix = Matrix<double>.Build.Sparse(MatrixDimension, MatrixDimension);
            
            // Populate Sparse Matrix with ~10% fill rate
            if (MatrixDimension > 0)
            {
                for (int i = 0; i < MatrixDimension; i++)
                {
                    for (int j = 0; j < MatrixDimension; j += 10)
                    {
                        _sparseMatrix[i, j] = 1.0;
                    }
                }
            }
        }

        //[Benchmark(Description = "Dense Vector")]
        //public Vector<double> CloneDenseVector() => _denseVector.Clone();

        //[Benchmark(Description = "Sparse Vector")]
        //public Vector<double> CloneSparseVector() => _sparseVector.Clone();

        [Benchmark(Description = "Dense Matrix")]
        public Matrix<double> CloneDenseMatrix() => _denseMatrix.Clone();

        [Benchmark(Description = "Sparse Matrix")]
        public Matrix<double> CloneSparseMatrix() => _sparseMatrix.Clone();
    }
}