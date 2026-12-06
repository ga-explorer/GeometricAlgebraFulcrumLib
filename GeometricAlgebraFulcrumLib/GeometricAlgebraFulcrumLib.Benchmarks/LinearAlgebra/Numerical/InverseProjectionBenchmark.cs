using System;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Benchmarks.LinearAlgebra.Numerical
{
    /// <summary>
    /// Benchmarks the performance of inverse projection methodologies 
    /// across varying ambient dimensions.
    /// </summary>
    [MemoryDiagnoser] // Tracks memory allocations and garbage collection
    [RankColumn]      // Ranks the methods from fastest to slowest
    [Orderer(SummaryOrderPolicy.FastestToSlowest)]
    public class InverseProjectionBenchmark
    {
        // Sweep through ambient dimensions N = 2 to 12
        [Params(3, 7, 11)]
        public int N { get; set; }

        private CanonicalQuadraticSpace _spaceBase;
        private CanonicalSubspace _blade;
        private DenseVector _vector;

        [GlobalSetup]
        public void Setup()
        {
            // 1. Deterministic seed ensures fair comparisons across runs
            var random = new Random(42);
            
            // 2. Initialize Space
            _spaceBase = CanonicalQuadraticSpace.Canonical(random.GetFloat64Array1D(N, -5, 5));

            // 3. Generate a random dense vector of dimension N
            _vector = _spaceBase.RandomVector(random).ToVector().ToMathNetDenseVector();

            // 4. Generate a random Subspace (Blade)
            // We use K = ceil(N / 2) to represent a solidly mid-grade blade, 
            // which typically stresses GA operations the most.
            var k = Math.Max(1, (int)Math.Ceiling(N / 2.0));
            
            _blade = _spaceBase.RandomSubspace(k, random);
        }

        [Benchmark(Baseline = true)]
        public CanonicalSubspace Method1_InverseProjectionOf()
        {
            // The coordinate-locked metric projection method.
            // Expected scaling: O(N * K)
            return _blade.InverseProjectionOfVector(_vector);
        }

        [Benchmark]
        public CanonicalSubspace Method3_PureGaPipeline()
        {
            // The pure multivector abstraction pipeline via generic extensions.
            // Expected scaling: Similar to Method 2, but tests virtual dispatch 
            // and abstraction overhead.
            return _blade.GaRcp(_blade.VectorLeftContraction(_vector).GaInverse());
        }
        
        [Benchmark]
        public CanonicalSubspace Method4_PureGaPipeline()
        {
            // The pure multivector abstraction pipeline via generic extensions.
            // Expected scaling: Similar to Method 2, but tests virtual dispatch 
            // and abstraction overhead.
            return _spaceBase.Vector(
                   -0.5 / _blade.VectorLeftContraction(_vector).Squared() * 
                   _blade.ReflectVector(_vector)
            );
        }
    }

}