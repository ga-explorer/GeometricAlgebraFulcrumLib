using FluentAssertions;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

// ReSharper disable InconsistentNaming

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations
{
    using RealVector = Vector<double>;

    /// <summary>
    /// Comprehensive validation suite for DiagonalQuadraticSpace and its base QuadraticSpace.
    /// </summary>
    public static class QuadraticSpaceValidations
    {
        // ---------------------------------------------------------------------
        // 1. Quadratic properties and matrix consistency
        // ---------------------------------------------------------------------

        public static void QuadraticProperties_Consistent(SylvesterQuadraticSpace space)
        {
            var dim = space.Dimensions;

            // This is the spectral/eigenvalue diagonal used by the symmetric-space implementation.
            var diag = space.BaseMetricSpace.MetricMatrixDiagonal;

            // Do not assume the space is diagonal unless the test data is diagonal-only.
            // Only validate logical consistency here.
            space.IsNonDiagonal.Should().Be(!space.IsDiagonal);

            // IsEuclidean: all spectral entries equal to 1.
            var expectedEuclidean = diag.All(
                x => Math.Abs(x - 1.0) <= space.Tolerances.Equivalence
            );

            space.IsEuclidean.Should().Be(expectedEuclidean);

            // IsMinkowski: first n-1 entries = 1, last = -1.
            if (dim >= 2)
            {
                var expectedMinkowski =
                    diag.Take(dim - 1).All(
                        x => Math.Abs(x - 1.0) <= space.Tolerances.Equivalence
                    )
                    && Math.Abs(diag[dim - 1] + 1.0) <= space.Tolerances.Equivalence;

                space.IsMinkowski.Should().Be(expectedMinkowski);
            }
            else
            {
                space.IsMinkowski.Should().BeFalse();
            }

            // IsGalilean: first n-1 entries = 1, last = 0.
            if (dim >= 2)
            {
                var expectedGalilean =
                    diag.Take(dim - 1).All(
                        x => Math.Abs(x - 1.0) <= space.Tolerances.Equivalence
                    )
                    && Math.Abs(diag[dim - 1]) <= space.Tolerances.Equivalence;

                space.IsGalilean.Should().Be(expectedGalilean);
            }
            else
            {
                space.IsGalilean.Should().BeFalse();
            }

            // IsPositiveDefinite: all spectral entries > zero tolerance.
            var expectedPositiveDefinite = diag.All(x => x > space.Tolerances.Zero);
            space.IsPositiveDefinite.Should().Be(expectedPositiveDefinite);

            // IsDegenerate:
            // For symmetric spaces represented spectrally, degeneracy is equivalent to
            // having an eigenvalue/spectral diagonal entry numerically equal to zero.
            var expectedDegenerate = diag.Any(
                x => Math.Abs(x) <= space.Tolerances.Rank
            );

            space.IsDegenerate.Should().Be(expectedDegenerate);

            // Derived properties.
            space.IsNonEuclidean.Should().Be(!space.IsEuclidean);
            space.IsNonEuclideanDiagonal.Should().Be(space.IsDiagonal && !space.IsEuclidean);
        }

        public static void MetricMatrix_IsConsistent(SylvesterQuadraticSpace space)
        {
            var M = space.MetricMatrix;
            var dim = space.Dimensions;

            M.RowCount.Should().Be(dim);
            M.ColumnCount.Should().Be(dim);

            // The metric matrix must be symmetric.
            var symmetryError = (M - M.Transpose()).FrobeniusNorm();
            symmetryError.Should().BeLessThan(space.Tolerances.Equivalence);

            // If the space is diagonal, validate the diagonal structure.
            if (space.IsDiagonal)
            {
                var diag = space.GetMetricMatrixDiagonal();

                for (int i = 0; i < dim; i++)
                {
                    for (int j = 0; j < dim; j++)
                    {
                        if (i == j)
                        {
                            Math.Abs(M[i, j] - diag[i])
                                .Should().BeLessThan(space.Tolerances.Equivalence);
                        }
                        else
                        {
                            Math.Abs(M[i, j])
                                .Should().BeLessThan(space.Tolerances.Equivalence);
                        }
                    }
                }

                return;
            }

            // For non-diagonal symmetric spaces, validate that the metric matrix
            // has the same spectrum as the underlying diagonal/base metric space.
            var evd = M.Evd(Symmetricity.Symmetric);

            var actualEigenValues = evd.EigenValues
                .Select(z => z.Real)
                .ToArray();

            var expectedEigenValues = space.BaseMetricSpace.MetricMatrixDiagonal
                .ToArray();

            Array.Sort(actualEigenValues);
            Array.Sort(expectedEigenValues);

            for (int i = 0; i < dim; i++)
            {
                Math.Abs(actualEigenValues[i] - expectedEigenValues[i])
                    .Should().BeLessThan(space.Tolerances.Geometric);
            }
        }

        public static void MetricMatrixInverse_Correct(SylvesterQuadraticSpace space)
        {
            // For non-degenerate, M * M_inv = I
            if (!space.IsDegenerate)
            {
                var M = space.MetricMatrix;
                var Minv = space.MetricMatrixInverse;
                var prod = M * Minv;
                var I = DenseMatrix.CreateIdentity(space.Dimensions);
                var diff = prod - I;
                diff.FrobeniusNorm().Should().BeLessThan(space.Tolerances.Geometric);
            }
            else
            {
                // For degenerate, Inverse() throws or returns pseudo-inverse; we just check no exception
                Action act = () => { var _ = space.MetricMatrixInverse; };
                act.Should().NotThrow<Exception>();
            }
        }

        public static void MetricMatrixDeterminant_Correct(SylvesterQuadraticSpace space)
        {
            var detData = space.BaseMetricSpace.MetricMatrixDeterminant;
            var diag = space.BaseMetricSpace.MetricMatrixDiagonal;
            double expectedDet = space.MetricMatrix.Determinant();

            Math.Abs(detData.Value - expectedDet).Should().BeLessThan(space.Tolerances.Equivalence);
            
            // Check inverse
            if (Math.Abs(expectedDet) > space.Tolerances.Zero)
            {
                Math.Abs(detData.ValueInverse - 1.0 / expectedDet).Should().BeLessThan(10000 * space.Tolerances.Equivalence);
            }
            else
            {
                double.IsInfinity(detData.ValueInverse).Should().BeTrue();
            }
            
            // Check logarithmic
            if (expectedDet > 0)
            {
                Math.Abs(detData.LogOfAbs - Math.Log(expectedDet.Abs())).Should().BeLessThan(space.Tolerances.Equivalence);
            }
        }

        // ---------------------------------------------------------------------
        // 2. Inner product, norm, distance
        // ---------------------------------------------------------------------

        public static void InnerProduct_MatchesFormula(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);
            var M = space.MetricMatrix;

            for (int trial = 0; trial < 10; trial++)
            {
                var u = rng.GetMathNetRealVector(space.Dimensions);
                var v = rng.GetMathNetRealVector(space.Dimensions);

                var expected = u.DotProduct(M * v);
                var actual = space.InnerProduct(u, v);

                Math.Abs(actual - expected)
                    .Should().BeLessThan(space.Tolerances.Equivalence);
            }
        }

        public static void NormSquared_MatchesInnerProduct(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);
            for (int trial = 0; trial < 10; trial++)
            {
                var v = rng.GetMathNetRealVector(space.Dimensions);
                var inner = space.InnerProduct(v, v);
                var normSq = space.NormSquared(v);
                Math.Abs(normSq - inner).Should().BeLessThan(space.Tolerances.Equivalence);
            }
        }

        public static void DistanceSquared_MatchesFormula(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);
            for (int trial = 0; trial < 10; trial++)
            {
                var u = rng.GetMathNetRealVector(space.Dimensions);
                var v = rng.GetMathNetRealVector(space.Dimensions);
                var diff = u - v;
                var expected = space.InnerProduct(diff, diff);
                var actual = space.DistanceSquared(u, v);
                Math.Abs(actual - expected).Should().BeLessThan(space.Tolerances.Equivalence);
            }
        }

        public static void DistanceAndNorm_Relations(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);
            for (int trial = 0; trial < 10; trial++)
            {
                var u = rng.GetMathNetRealVector(space.Dimensions);
                var v = rng.GetMathNetRealVector(space.Dimensions);
                var distSq = space.DistanceSquared(u, v);
                var dist = space.Distance(u, v);
                Math.Abs(dist - Math.Sqrt(Math.Abs(distSq))).Should().BeLessThan(space.Tolerances.Equivalence);

                var normSq = space.NormSquared(u);
                var norm = space.Norm(u);
                Math.Abs(norm - Math.Sqrt(Math.Abs(normSq))).Should().BeLessThan(space.Tolerances.Equivalence);
            }
        }

        public static void IsNullVector_Correct(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);

            for (int trial = 0; trial < 10; trial++)
            {
                var v = rng.GetMathNetRealVector(space.Dimensions);

                var normSq = space.NormSquared(v);

                // Must match QuadraticSpace.IsNullVector:
                // sqrt(abs(v^T M v)) is near zero.
                var expected = Math.Sqrt(Math.Abs(normSq)) <= space.Tolerances.Zero;

                space.IsNullVector(v).Should().Be(expected);
            }

            // Explicit basis-vector null check.
            // For a basis vector e_i, norm squared is M_ii.
            for (int i = 0; i < space.Dimensions; i++)
            {
                var e = space.BasisVector(i);
                var normSq = space.NormSquared(e);

                if (Math.Sqrt(Math.Abs(normSq)) <= space.Tolerances.Zero)
                {
                    space.IsNullVector(e).Should().BeTrue();
                }
            }
        }

        // ---------------------------------------------------------------------
        // 3. Basis and subspace construction
        // ---------------------------------------------------------------------

        public static void BasisVector_Correct(SylvesterQuadraticSpace space)
        {
            for (int i = 0; i < space.Dimensions; i++)
            {
                var e = space.BasisVector(i);
                e.Count.Should().Be(space.Dimensions);
                for (int j = 0; j < space.Dimensions; j++)
                {
                    if (j == i)
                        Math.Abs(e[j] - 1.0).Should().BeLessThan(space.Tolerances.Equivalence);
                    else
                        Math.Abs(e[j]).Should().BeLessThan(space.Tolerances.Equivalence);
                }
            }
        }

        public static void BasisColumnVectors_Correct(SylvesterQuadraticSpace space)
        {
            var indices = Enumerable.Range(0, Math.Min(space.Dimensions, 3)).ToArray();
            var mat = space.BasisColumnVectors(indices);
            mat.RowCount.Should().Be(space.Dimensions);
            mat.ColumnCount.Should().Be(indices.Length);
            for (int col = 0; col < indices.Length; col++)
            {
                var idx = indices[col];
                for (int row = 0; row < space.Dimensions; row++)
                {
                    if (row == idx)
                        Math.Abs(mat[row, col] - 1.0).Should().BeLessThan(space.Tolerances.Equivalence);
                    else
                        Math.Abs(mat[row, col]).Should().BeLessThan(space.Tolerances.Equivalence);
                }
            }
        }

        public static void ConcatenateBases_Correct(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);
            var subspaces = new List<QuadraticSubspaceBase>();
            int totalCols = 0;
            for (int k = 1; k <= Math.Min(space.Dimensions, 4); k++)
            {
                var basis = rng.GetMathNetOrthogonalMatrix(space.Dimensions, k);
                var sub = space.Subspace(basis, 1.0, true);
                subspaces.Add(sub);
                totalCols += k;
            }
            var combined = space.ConcatenateBases(subspaces.ToArray());
            combined.RowCount.Should().Be(space.Dimensions);
            combined.ColumnCount.Should().Be(totalCols);
            // Check that columns are the same as from each subspace
            int colOffset = 0;
            foreach (var sub in subspaces)
            {
                var subMat = sub.BasisMatrix;
                for (int c = 0; c < sub.SubspaceDimensions; c++)
                {
                    for (int r = 0; r < space.Dimensions; r++)
                    {
                        Math.Abs(combined[r, colOffset + c] - subMat[r, c]).Should().BeLessThan(space.Tolerances.Equivalence);
                    }
                }
                colOffset += sub.SubspaceDimensions;
            }
        }

        // ---------------------------------------------------------------------
        // 4. Quadratic-weighted operations
        // ---------------------------------------------------------------------

        public static void GetQuadraticWeightedVector_MatchesMultiplication(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);
            var v = rng.GetMathNetRealVector(space.Dimensions);
            var expected = space.MetricMatrix * v;
            var actual = space.GetMetricWeightedVector(v);
            var diff = actual - expected;
            diff.L2Norm().Should().BeLessThan(space.Tolerances.Equivalence);
        }

        public static void GetQuadraticWeightedColumns_MatchesMultiplication(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);
            int cols = Math.Min(space.Dimensions, 5);
            var B = rng.GetMathNetRealDenseMatrix(space.Dimensions, cols);
            var expected = space.MetricMatrix * B;
            var actual = space.GetMetricWeightedColumnVectors(B);
            var diff = actual - expected;
            diff.FrobeniusNorm().Should().BeLessThan(space.Tolerances.Equivalence);
        }

        public static void GetQuadraticGramMatrix_MatchesFormula(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);
            int cols = Math.Min(space.Dimensions, 4);
            var B = rng.GetMathNetRealDenseMatrix(space.Dimensions, cols);
            var G = space.GetMetricGramMatrix(B);
            var expected = B.TransposeThisAndMultiply(space.MetricMatrix) * B;
            var diff = G - expected;
            diff.FrobeniusNorm().Should().BeLessThan(space.Tolerances.Equivalence);
        }

        public static void GetReciprocalFrame_Property(SylvesterQuadraticSpace space)
        {
            // Reciprocal frame logic is only well-behaved for non-degenerate ambient metrics.
            if (space.IsDegenerate)
                return;

            int cols = Math.Min(space.Dimensions, 4);

            // Use a metric-orthogonal frame so that the restricted Gram matrix is nonsingular.
            var Q = space.RandomOrthonormalMatrix();

            var A = Q.SubMatrix(0, space.Dimensions, 0, cols);

            var A_rec = space.GetReciprocalFrame(A);

            // Check:
            // A^T * M * A_rec = I
            var check = A.TransposeThisAndMultiply(space.MetricMatrix) * A_rec;

            var I = DenseMatrix.CreateIdentity(cols);

            var diff = check - I;

            diff.FrobeniusNorm()
                .Should().BeLessThan(space.Tolerances.Geometric);
        }

        // ---------------------------------------------------------------------
        // 5. Orthogonality and alignment
        // ---------------------------------------------------------------------

        public static void IsMetricIsometry_Check(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);
            // Build an orthonormal basis for the metric (if possible)
            if (space.IsPositiveDefinite || !space.IsDegenerate)
            {
                // For indefinite metrics, we can still build a basis that is metric-orthogonal via Gram-Schmidt with sign
                // But it's easier to test with a known orthonormal set: for diagonal, basis vectors are orthogonal if metric entries are non-zero.
                // We'll create a basis with random vectors and then orthonormalize using the metric.
                int k = Math.Min(space.Dimensions, 3);
                var basis = rng.GetMathNetRealDenseMatrix(space.Dimensions, k);
                // Try to orthonormalize using Modified Gram-Schmidt for the metric
                var ortho = basis.Clone();
                for (int j = 0; j < k; j++)
                {
                    // orthogonalize against previous
                    for (int i = 0; i < j; i++)
                    {
                        var dot = space.InnerProduct(ortho.Column(j), ortho.Column(i));
                        // subtract projection: v_j = v_j - dot * v_i / norm_i^2
                        var normI = space.NormSquared(ortho.Column(i));
                        if (Math.Abs(normI) > space.Tolerances.Zero)
                        {
                            var factor = dot / normI;
                            for (int r = 0; r < space.Dimensions; r++)
                                ortho[r, j] -= factor * ortho[r, i];
                        }
                    }
                    // normalize: v_j = v_j / sqrt(|norm|)
                    var normJ = space.NormSquared(ortho.Column(j));
                    if (Math.Abs(normJ) > space.Tolerances.Zero)
                    {
                        var factor = 1.0 / Math.Sqrt(Math.Abs(normJ));
                        for (int r = 0; r < space.Dimensions; r++)
                            ortho[r, j] *= factor;
                    }
                }
                // Now the columns should be metric-orthogonal (but may have zero norm if degenerate)
                space.IsMetricIsometry(ortho).Should().BeTrue();
            }
            else
            {
                // For degenerate metrics, skip or just check that a non-orthogonal set fails
                var basis = rng.GetMathNetRealDenseMatrix(space.Dimensions, 2);
                // Since the metric is degenerate, we cannot guarantee orthogonality; we just check that the method doesn't throw.
                Action act = () => space.IsMetricIsometry(basis);
                act.Should().NotThrow();
            }
        }

        public static void AlignBases_Check(SylvesterQuadraticSpace space)
        {
            if (!space.IsPseudoEuclidean) return;

            var rng = new Random(space.Dimensions);
            int k = Math.Min(space.Dimensions, 3);

            // 1. Metric-orthogonal source basis (columns of a rotor matrix are metric-orthonormal)
            var sourceBiv = space.RandomBivector(rng) * 1.5;
            var sourceRotorMatrix = sourceBiv.ExpAsMatrix();
            var source = sourceRotorMatrix.SubMatrix(0, space.Dimensions, 0, k);

            // 2. Valid metric isometry mapping source to target
            var biv = space.RandomBivector(rng) * 0.1;
            var R = biv.ExpAsMatrix();
            var target = R * source;

            var (aligned, reflectionNormals) = space.AlignBases(source, target);

            // Structural assertions
            aligned.RowCount.Should().Be(space.Dimensions);
            aligned.ColumnCount.Should().Be(k);
            reflectionNormals.RowCount.Should().Be(space.Dimensions);

            // FIX: functional assertion — the aligned basis must reproduce the target
            (aligned - target).FrobeniusNorm()
                .Should().BeLessThan(10000 * space.Tolerances.Geometric);

            if (!space.IsDegenerate)
            {
                var similitudeMap = new SylvesterSimilitude(space, reflectionNormals, 1.0);
                var transformationMatrix = similitudeMap.GetSimilarityMatrix();

                // FIX: the composed reflection map must send source onto target
                var mappedSource = transformationMatrix * source;
                (mappedSource - target).FrobeniusNorm()
                    .Should().BeLessThan(1000 * space.Tolerances.Geometric);

                // Column norms equal the metric diagonal entries
                for (int j = 0; j < transformationMatrix.ColumnCount; j++)
                {
                    var normSq = space.NormSquared(transformationMatrix.Column(j));
                    var expectedNormSq = space.MetricMatrixDiagonalItem(j);
                    Math.Abs(normSq - expectedNormSq).Should().BeLessThan(1000 * space.Tolerances.Geometric);
                }

                // Column orthogonality
                for (int i = 0; i < transformationMatrix.ColumnCount; i++)
                for (int j = i + 1; j < transformationMatrix.ColumnCount; j++)
                {
                    var dot = space.InnerProduct(transformationMatrix.Column(i), transformationMatrix.Column(j));
                    Math.Abs(dot).Should().BeLessThan(1000 * space.Tolerances.Geometric);
                }
            }
        }

        // ---------------------------------------------------------------------
        // 6. Isometry and similarity checks
        // ---------------------------------------------------------------------

        public static void IsIsometryMap_Check(SylvesterQuadraticSpace space)
        {
            if (!space.IsPseudoEuclidean) return;

            var rng = new Random(space.Dimensions);
            // Build a proper rotation (e.g., from a bivector) and check isometry
            var biv = space.RandomBivector(rng) * 0.1;
            var R = biv.ExpAsMatrix();
            space.IsIsometryMap(R).Should().BeTrue();

            // A random matrix is unlikely to be an isometry
            var A = rng.GetMathNetRealDenseMatrix(space.Dimensions, space.Dimensions);
            space.IsIsometryMap(A).Should().BeFalse();
        }

        public static void IsAntiIsometryMap_Check(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);

            if (space.IsPositiveDefinite)
            {
                // For Euclidean (and any positive definite) space, a real anti-isometry is mathematically impossible.
                // An anti-isometry requires A^T * M * A = -M. 
                // If M is positive definite, A^T * M * A is positive semi-definite, which can never equal negative M.
                var negI = -DenseMatrix.CreateIdentity(space.Dimensions);
        
                // -I is a point reflection (an isometry), so it is NOT an anti-isometry.
                space.IsAntiIsometryMap(negI).Should().BeFalse();
            }

            // For any space, evaluate a random matrix to ensure the method executes without throwing exceptions.
            var A = rng.GetMathNetRealDenseMatrix(space.Dimensions, space.Dimensions);
            Action act = () => space.IsAntiIsometryMap(A);
            act.Should().NotThrow();
        }

        public static void GetSimilarityMapRatio_Check(SylvesterQuadraticSpace space)
        {
            double scale = 2.0;

            var S = scale * DenseMatrix.CreateIdentity(space.Dimensions);

            var error = space.GetSimilarityMapRatio(S, out var sigma);

            error.Should().BeLessThan(space.Tolerances.Geometric);

            // For S = scale * I:
            // S^T M S = scale^2 M
            Math.Abs(sigma - scale * scale)
                .Should().BeLessThan(space.Tolerances.Equivalence);

            // Random matrix: just ensure the API executes and produces a finite value.
            var rng = new Random(space.Dimensions);
            var A = rng.GetMathNetRealDenseMatrix(space.Dimensions, space.Dimensions);

            error = space.GetSimilarityMapRatio(A, out sigma);

            sigma.Should().NotBe(double.NaN);
            double.IsFinite(sigma).Should().BeTrue();
        }

        public static void EstimateSimilarityScale_Check(SylvesterQuadraticSpace space)
        {
            double scale = 1.5;

            var S = scale * DenseMatrix.CreateIdentity(space.Dimensions);

            var est = space.EstimateSimilarityScale(S);

            // For S = scale * I:
            // S^T M S = scale^2 M
            Math.Abs(est - scale * scale)
                .Should().BeLessThan(space.Tolerances.Geometric);
        }

        // ---------------------------------------------------------------------
        // 7. Optimal rotation methods
        // ---------------------------------------------------------------------

        public static void GetOptimalFrameRotationMatrix_Check(SylvesterQuadraticSpace space)
        {
            //if (!space.IsEuclidean) return;

            var rng = new Random(space.Dimensions);
            int k = Math.Min(space.Dimensions, 5);
    
            // 1. Generate a random frame A
            var A = rng.GetMathNetRealDenseMatrix(space.Dimensions, k);
    
            // If the metric is non-degenerate, we can use the Newton method.
            if (space.IsPositiveDefinite)
            {
                // 2. Generate a valid, random isometry to act as our ground truth
                var randomFrame1 = rng.GetMathNetRealDenseMatrix(space.Dimensions, space.Dimensions);
                var randomFrame2 = rng.GetMathNetRealDenseMatrix(space.Dimensions, space.Dimensions);
                var trueIsometry = space.GetOptimalFrameRotationMatrix(randomFrame1, randomFrame2);
        
                // 3. Construct B such that an exact mapping actually exists
                var B = trueIsometry * A;

                var R = space.GetOptimalFrameRotationMatrix(A, B);
        
                // R should be an isometry: R^T M R = M (or for similarity, it preserves metric up to scale)
                // But GetOptimalFrameRotationMatrix returns an isometry.
                var check = R.TransposeThisAndMultiply(space.MetricMatrix) * R;
                var diff = check - space.MetricMatrix;
                diff.FrobeniusNorm().Should().BeLessThan(space.Tolerances.Geometric);
        
                // The product R*A should be close to B (in metric sense)
                var RA = R * A;
                var diffB = RA - B;
        
                // The metric norm of diffB should be small relative to norm of B.
                // We can't directly check because metric could be indefinite; just check Frobenius.
                diffB.FrobeniusNorm().Should().BeLessThan(space.Tolerances.Geometric * B.FrobeniusNorm());
            }
            else
            {
                //// For degenerate, method falls back to Euclidean; we just check no exception.
                //var B = rng.GetMathNetRealDenseMatrix(space.Dimensions, k);
                //Action act = () => space.GetOptimalFrameRotationMatrix(A, B);
                //act.Should().NotThrow();
            }
        }

        public static void GetOptimalSubspaceRotationMatrix_Check(SylvesterQuadraticSpace space)
        {
            if (!space.IsPseudoEuclidean) return;

            var rng = new Random(space.Dimensions);
            int k = Math.Min(space.Dimensions, 3);
            var A = rng.GetMathNetRealDenseMatrix(space.Dimensions, k);
            var B = rng.GetMathNetRealDenseMatrix(space.Dimensions, k);
            if (space.IsPositiveDefinite)
            {
                var R = space.GetOptimalSubspaceRotationMatrix(A, B);
                // R should be isometry
                var check = R.TransposeThisAndMultiply(space.MetricMatrix) * R;
                var diff = check - space.MetricMatrix;
                diff.FrobeniusNorm().Should().BeLessThan(space.Tolerances.Geometric);
            }
            else
            {
                //Action act = () => space.GetOptimalSubspaceRotationMatrix(A, B);
                //act.Should().NotThrow();
            }
        }

        public static void GetOptimalFrameRotationMatrixViaNewton_Check(SylvesterQuadraticSpace space)
        {
            if (!space.IsEuclidean) return;

            var rng = new Random(space.Dimensions);
            int k = Math.Min(space.Dimensions, 4);
            var A = rng.GetMathNetRealDenseMatrix(space.Dimensions, k);
            var B = rng.GetMathNetRealDenseMatrix(space.Dimensions, k);
            var R = space.GetOptimalFrameRotationMatrixViaNewton(A, B);
            // Check isometry
            var check = R.TransposeThisAndMultiply(space.MetricMatrix) * R;
            var diff = check - space.MetricMatrix;
            diff.FrobeniusNorm().Should().BeLessThan(space.Tolerances.Geometric);
        }

        // ---------------------------------------------------------------------
        // 8. Subspace creation methods
        // ---------------------------------------------------------------------

        public static void ScalarAndPseudoscalar_Correct(SylvesterQuadraticSpace space)
        {
            var scalar = space.Scalar(2.5);
            scalar.SubspaceDimensions.Should().Be(0);
            Math.Abs(scalar.Weight - 2.5).Should().BeLessThan(space.Tolerances.Equivalence);

            var ps = space.Pseudoscalar(3.0);
            ps.SubspaceDimensions.Should().Be(space.Dimensions);
            Math.Abs(ps.Weight - 3.0).Should().BeLessThan(space.Tolerances.Equivalence);
            // Basis matrix should be identity
            var I = DenseMatrix.CreateIdentity(space.Dimensions);
            var diff = ps.BasisMatrix - I;
            diff.FrobeniusNorm().Should().BeLessThan(space.Tolerances.Equivalence);
        }

        public static void Subspace_And_Vector_Correct(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);
            // Vector
            var v = rng.GetMathNetRealVector(space.Dimensions);
            var vecSub = space.Vector(v, 2.0);
            vecSub.SubspaceDimensions.Should().Be(1);
            Math.Abs(vecSub.Weight - 2.0 * v.L2Norm()).Should().BeLessThan(space.Tolerances.Equivalence);
            // basis vector should be normalized
            var basisVec = vecSub.BasisMatrix.Column(0);
            var norm = basisVec.L2Norm();
            Math.Abs(norm - 1.0).Should().BeLessThan(space.Tolerances.Equivalence);

            // Subspace from matrix
            int k = Math.Min(space.Dimensions, 3);
            var B = rng.GetMathNetRealDenseMatrix(space.Dimensions, k);
            var sub = space.Subspace(B, 1.5);
            sub.SubspaceDimensions.Should().Be(k);
            // The basis matrix should be orthonormalized (after SVD)
            // Check that the columns are orthonormal in Euclidean sense (since Subspace does that)
            var cols = sub.BasisMatrix.EnumerateColumns().ToList();
            for (int i = 0; i < k; i++)
            {
                for (int j = i; j < k; j++)
                {
                    var dot = cols[i].DotProduct(cols[j]);
                    if (i == j)
                        Math.Abs(dot - 1.0).Should().BeLessThan(space.Tolerances.Equivalence);
                    else
                        Math.Abs(dot).Should().BeLessThan(space.Tolerances.Equivalence);
                }
            }
        }

        public static void HyperplaneFromEuclideanNormal_Correct(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);
            var normal = rng.GetMathNetRealVector(space.Dimensions);
            var weight = 2.0;
            var hyper = space.HyperplaneFromEuclideanNormal(normal, weight);
            hyper.SubspaceDimensions.Should().Be(space.Dimensions - 1);
            // The basis should be orthogonal to normal in Euclidean sense
            var basis = hyper.BasisMatrix;
            for (int c = 0; c < basis.ColumnCount; c++)
            {
                var dot = normal.DotProduct(basis.Column(c));
                Math.Abs(dot).Should().BeLessThan(space.Tolerances.Geometric);
            }
            // Weight should be weight * norm(normal)
            var expectedWeight = weight * normal.L2Norm();
            Math.Abs(hyper.Weight - expectedWeight).Should().BeLessThan(space.Tolerances.Equivalence);
        }

        public static void BivectorSubspaceFromMatrix_Correct(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);

            var biv = space.RandomBivectorSubspace(rng);

            // Avoid zero-weight cases where the bivector matrix is numerically zero.
            if (Math.Abs(biv.Weight) <= space.Tolerances.Zero)
                return;

            var originalMatrix = biv.GetBivectorMatrix();

            var sub = space.BivectorSubspaceFromMatrix(originalMatrix);

            sub.SubspaceDimensions.Should().Be(2);

            var reconstructedMatrix = sub.GetBivectorMatrix();

            // Allow for possible orientation/sign reversal.
            var sameOrientationError = (reconstructedMatrix - originalMatrix).FrobeniusNorm();
            var oppositeOrientationError = (reconstructedMatrix + originalMatrix).FrobeniusNorm();

            Math.Min(sameOrientationError, oppositeOrientationError)
                .Should().BeLessThan(space.Tolerances.Geometric);

            // The recovered weight magnitude should match the original weight magnitude.
            Math.Abs(Math.Abs(sub.Weight) - Math.Abs(biv.Weight))
                .Should().BeLessThan(space.Tolerances.Equivalence);
        }

        // ---------------------------------------------------------------------
        // 9. Similitude and bivector methods
        // ---------------------------------------------------------------------

        public static void SimilitudeFromBivectorMatrix_Check(SylvesterQuadraticSpace space)
        {
            if (!space.IsPseudoEuclidean) return;

            var rng = new Random(space.Dimensions);
            var biv = space.RandomBivector(rng) * 0.1;

            // FIX: Pass the valid isometry generator matrix L = C * M
            var sim = space.SimilitudeFromBivectorIsometryGeneratorMatrix(biv.GetIsometryGeneratorMatrix());

            // The similitude should be an isometry (or similarity) of the metric
            var R = sim.GetSimilarityMatrix();
            if (Math.Abs(sim.ScalingFactor - 1.0) < space.Tolerances.Equivalence)
            {
                // If scale is 1, it's an isometry
                var check = R.TransposeThisAndMultiply(space.MetricMatrix) * R;
                var diff = check - space.MetricMatrix;
                diff.FrobeniusNorm().Should().BeLessThan(space.Tolerances.Geometric);
            }
            else
            {
                // Otherwise, it's a similarity: R^T M R = scale^2 * M
                var check = R.TransposeThisAndMultiply(space.MetricMatrix) * R;
                var expected = sim.ScalingFactor * sim.ScalingFactor * space.MetricMatrix;
                var diff = check - expected;
                diff.FrobeniusNorm().Should().BeLessThan(space.Tolerances.Geometric);
            }
        }

        public static void SimilitudeFromIsometryMatrix_Check(SylvesterQuadraticSpace space)
        {
            if (!space.IsPseudoEuclidean) return;

            var rng = new Random(space.Dimensions);

            // Create a random isometry (e.g., from bivector)
            var biv = space.RandomBivector(rng) * 0.1;
            var R = biv.ExpAsMatrix();
            var sim = space.SimilitudeFromIsometryMatrix(R, 1.0);
            
            // The returned similitude should have the same matrix (up to decomposition)
            var R2 = sim.GetSimilarityMatrix();
            var diff = R - R2;
            diff.FrobeniusNorm().Should().BeLessThan(space.Tolerances.Geometric);
        }

        public static void SimilitudeFromSimilarityMatrix_Check(SylvesterQuadraticSpace space)
        {
            if (!space.IsPseudoEuclidean) return;

            var rng = new Random(space.Dimensions);
            if (space.IsDegenerate) return;
            // Create a similarity (scale * isometry)
            var biv = space.RandomBivector(rng) * 0.1;
            var R = biv.ExpAsMatrix();
            double scale = 1.5;
            var S = scale * R;
            var sim = space.SimilitudeFromSimilarityMatrix(S);
            var S2 = sim.GetSimilarityMatrix();
            var diff = S - S2;
            diff.FrobeniusNorm().Should().BeLessThan(10 * space.Tolerances.Geometric);
            Math.Abs(sim.ScalingFactor - scale).Should().BeLessThan(space.Tolerances.Equivalence);
        }

        public static void SimilitudeFromBivector_Check(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);
            // Create a bivector subspace (2-blade)
            var u = space.RandomVector(rng);
            var v = space.RandomVector(rng);
            var sub = space.BivectorSubspace(u.BasisMatrix.Column(0), v.BasisMatrix.Column(0), 2.0);
            var sim = space.SimilitudeFromBivector(sub, 1.5);
            // The similitude should be an isometry (or similarity) of the metric
            var R = sim.GetSimilarityMatrix();
            var check = R.TransposeThisAndMultiply(space.MetricMatrix) * R;
            var expected = sim.ScalingFactor * sim.ScalingFactor * space.MetricMatrix;
            var diff = check - expected;
            diff.FrobeniusNorm().Should().BeLessThan(10 * space.Tolerances.Geometric);
        }

        public static void IdentitySimilitude_Check(SylvesterQuadraticSpace space)
        {
            var scalingFactor = 2.435;
            var sim = space.IdentitySimilitude(scalingFactor);
            var R = sim.GetSimilarityMatrix();
            var I = scalingFactor * DenseMatrix.CreateIdentity(space.Dimensions);
            var diff = R - I;
            diff.FrobeniusNorm().Should().BeLessThan(space.Tolerances.Equivalence);
            Math.Abs(sim.ScalingFactor - scalingFactor).Should().BeLessThan(space.Tolerances.Equivalence);
        }

        // ---------------------------------------------------------------------
        // 10. BivectorFromRotorMatrix and BivectorFromRotorSimilitude
        // ---------------------------------------------------------------------
        
        public static void BivectorSubspaceFromRotorMatrix_Roundtrip(SylvesterQuadraticSpace space)
        {
            //if (!space.IsEuclidean) return;

            var rng = new Random(space.Dimensions);
            // For proper rotations (non-degenerate)
            if (space.IsDegenerate) return;
    
            // FIX: Use a simple bivector (single 2-blade) to ensure stable and unambiguous 
            // logarithm extraction. General bivectors (sums of multiple blades) can suffer 
            // from branch cut ambiguities and numerical instability during the matrix 
            // logarithm phase of BivectorFromRotorMatrix in indefinite metric spaces.
            var simpleBivectorSubspace = space.RandomBivectorSubspace(rng);
            var biv = space.BivectorFromSubspace(simpleBivectorSubspace) * 0.05;
    
            var R = biv.ExpAsMatrix();
            var recovered = space.BivectorFromRotorMatrix(R);
            var R2 = recovered.ExpAsMatrix();
    
            // Compare R and R2
            var diff = R - R2;
            diff.FrobeniusNorm().Should().BeLessThan(space.Tolerances.Geometric);
    
            // Also compare the bivector coefficients (up to sign)
            var diffB = biv.CoefficientsMatrix - recovered.CoefficientsMatrix;
            diffB.FrobeniusNorm().Should().BeLessThan(space.Tolerances.Geometric * 10); // tolerance may be higher due to branch cuts
        }
        
        public static void BivectorFromRotorMatrix_Roundtrip(SylvesterQuadraticSpace space)
        {
            if (!space.IsEuclidean) return;

            var rng = new Random(space.Dimensions);

            // For proper rotations (non-degenerate)
            if (space.IsDegenerate) return;
            var biv = space.RandomBivector(rng) * 0.05;
            var R = biv.ExpAsMatrix();
            var recovered = space.BivectorFromRotorMatrix(R);
            var R2 = recovered.ExpAsMatrix();

            // Compare R and R2
            var diff = R - R2;
            diff.FrobeniusNorm().Should().BeLessThan(space.Tolerances.Geometric);

            // Also compare the bivector coefficients (up to sign)
            var diffB = biv.CoefficientsMatrix - recovered.CoefficientsMatrix;
            diffB.FrobeniusNorm().Should().BeLessThan(space.Tolerances.Geometric * 10); // tolerance may be higher due to branch cuts
        }

        public static void BivectorFromRotorSimilitude_Check(SylvesterQuadraticSpace space)
        {
            //if (!space.IsEuclidean) return;
            var rng = new Random(space.Dimensions);
            var biv = space.RandomBivector(rng) * 0.05;
            var sim = biv.Exp();
            var recovered = space.BivectorFromRotorSimilitude(sim);
            var diff = biv.CoefficientsMatrix - recovered.CoefficientsMatrix;
            diff.FrobeniusNorm().Should().BeLessThan(space.Tolerances.Geometric * 10);
        }

        // ---------------------------------------------------------------------
        // 12. Eigenspace methods (generic)
        // ---------------------------------------------------------------------

        public static void GetEigenspaces_Check(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);
            var A = rng.GetMathNetRealDenseMatrix(space.Dimensions, space.Dimensions);
            var eigenspaces = space.GetStandardEigenspaces(A);
            // Check that each subspace has dimension matching algebraic multiplicity
            // We can't check exactly, but we can ensure the method runs and returns subspaces.
            eigenspaces.Should().NotBeNull();
            foreach (var kv in eigenspaces)
            {
                kv.Value.Should().NotBeNull();
                kv.Value.SubspaceDimensions.Should().BeGreaterThanOrEqualTo(1);
            }
        }

        // public static void GetInvariantEigenspaces_Check(QuadraticSpace space)
        // {
        //     var rng = new Random(space.Dimensions);
        //     var A = rng.GetMathNetRealDenseMatrix(space.Dimensions, space.Dimensions);
        //
        //     // FIX: validate the invariant-eigenspace API, not a duplicate call to
        //     // GetGeneralizedEigenspaces (that is already covered by GetGeneralizedEigenspaces_Check).
        //     var invSpaces = space.GetInvariantEigenspaces(A);
        //     invSpaces.Should().NotBeNull();
        //
        //     foreach (var kv in invSpaces)
        //     {
        //         kv.Value.Should().NotBeNull();
        //         kv.Value.SubspaceDimensions.Should().BeGreaterThanOrEqualTo(1);
        //
        //         // A genuine invariant subspace must satisfy: A * B stays inside span(B)
        //         var B = kv.Value.BasisMatrix;
        //         var AB = A * B;
        //
        //         // Coordinates of A*B relative to B (B has orthonormal columns)
        //         var coord = B.TransposeThisAndMultiply(AB);
        //         var resid = AB - B * coord;
        //
        //         resid.FrobeniusNorm().Should().BeLessThan(
        //             space.Tolerances.Geometric * (1.0 + AB.FrobeniusNorm()));
        //     }
        // }

        public static void GetGeneralizedEigenspaces_Check(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);
            var A = rng.GetMathNetRealDenseMatrix(space.Dimensions, space.Dimensions);
            var genSpaces = space.GetGeneralizedEigenspaces(A);
            genSpaces.Should().NotBeNull();
            foreach (var kv in genSpaces)
            {
                kv.Value.SubspaceDimensions.Should().BeGreaterThanOrEqualTo(1);
            }
        }

        // ---------------------------------------------------------------------
        // 13. Quadratic coordinate transform (positive definite)
        // ---------------------------------------------------------------------

        public static void GetQuadraticCoordinateTransform_Check(SylvesterQuadraticSpace space)
        {
            if (!space.IsPositiveDefinite)
                return;

            var LT = space.GetMetricCoordinateTransform();

            LT.Should().NotBeNull();

            var transform = LT!;

            // Essential property: LT^T * LT = M.
            var prod = transform.TransposeThisAndMultiply(transform);
            var error = (prod - space.MetricMatrix).FrobeniusNorm();

            error.Should().BeLessThan(space.Tolerances.Equivalence);

            // Optional stronger check for diagonal spaces.
            if (space.IsDiagonal)
            {
                var diag = space.GetMetricMatrixDiagonal();

                for (int i = 0; i < space.Dimensions; i++)
                {
                    Math.Abs(transform[i, i] - Math.Sqrt(diag[i]))
                        .Should().BeLessThan(space.Tolerances.Equivalence);

                    for (int j = 0; j < space.Dimensions; j++)
                    {
                        if (i == j)
                            continue;

                        Math.Abs(transform[i, j])
                            .Should().BeLessThan(space.Tolerances.Equivalence);
                    }
                }
            }
        }

        // ---------------------------------------------------------------------
        // 14. Additional: ToGaText, ToGaLaTeX (just check no exception)
        // ---------------------------------------------------------------------

        public static void ToGaText_And_LaTeX_NoException(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);
            var v = rng.GetMathNetRealVector(space.Dimensions);
            Action text = () => space.ToGaText(v);
            text.Should().NotThrow();
            Action latex = () => space.ToGaLaTeX(v);
            latex.Should().NotThrow();
        }

        // ---------------------------------------------------------------------
        // 15. Base Space Properties & Quadratics Checks
        // ---------------------------------------------------------------------

        public static void IsValid_And_MatrixItems_Check(SylvesterQuadraticSpace space)
        {
            space.IsValid().Should().BeTrue();

            var M = space.MetricMatrix;

            for (int i = 0; i < space.Dimensions; i++)
            {
                Math.Abs(space.MetricMatrixDiagonalItem(i) - M[i, i])
                    .Should().BeLessThan(space.Tolerances.Equivalence);

                for (int j = 0; j < space.Dimensions; j++)
                {
                    Math.Abs(space.MetricMatrixItem(i, j) - M[i, j])
                        .Should().BeLessThan(space.Tolerances.Equivalence);
                }
            }

            // If the space is supposed to be diagonal, then also validate zero off-diagonal entries.
            if (space.IsDiagonal)
            {
                for (int i = 0; i < space.Dimensions; i++)
                {
                    for (int j = 0; j < space.Dimensions; j++)
                    {
                        if (i == j)
                            continue;

                        Math.Abs(space.MetricMatrixItem(i, j))
                            .Should().BeLessThan(space.Tolerances.Equivalence);
                    }
                }
            }
        }

        public static void GetMetricMatrix_And_Inverse_Check(SylvesterQuadraticSpace space)
        {
            var M1 = space.GetMetricMatrix();
            var M2 = space.MetricMatrix;
            (M1 - M2).FrobeniusNorm().Should().BeLessThan(space.Tolerances.Equivalence);

            if (!space.IsDegenerate)
            {
                var Minv1 = space.GetMetricMatrixInverse();
                var Minv2 = space.MetricMatrixInverse;
                (Minv1 - Minv2).FrobeniusNorm().Should().BeLessThan(space.Tolerances.Equivalence);
            }
        }

        public static void InversePseudoscalarWeight_Check(SylvesterQuadraticSpace space)
        {
            var weight = space.InversePseudoscalarWeight();
            var detInv = space.MetricMatrixDeterminant.ValueInverse;
            var expected = space.Dimensions.ReverseIsNegativeOfGrade() ? -detInv : detInv;
            
            if (!double.IsInfinity(expected))
            {
                Math.Abs(weight - expected).Should().BeLessThan(space.Tolerances.Equivalence);
            }
        }

        public static void IsSameQuadratic_Check(SylvesterQuadraticSpace space)
        {
            space.IsSameMetric(space).Should().BeTrue();
        }

        public static void IsSimilarityMap_Check(SylvesterQuadraticSpace space)
        {
            var S = 2.0 * DenseMatrix.CreateIdentity(space.Dimensions);

            var isSimilarity = space.IsSimilarityMap(S, out var sigma);

            isSimilarity.Should().BeTrue();

            sigma.Should().NotBe(double.NaN);
            double.IsFinite(sigma).Should().BeTrue();

            // For 2*I, the similarity ratio is 4.
            Math.Abs(sigma - 4.0)
                .Should().BeLessThan(space.Tolerances.Equivalence);
        }

        // ---------------------------------------------------------------------
        // 16. Utility Subspaces & Alternate Basis Subspaces
        // ---------------------------------------------------------------------

        public static void ScalarZero_And_VectorZero_Check(SylvesterQuadraticSpace space)
        {
            var sz = space.ScalarZero();
            sz.SubspaceDimensions.Should().Be(0);
            Math.Abs(sz.Weight).Should().BeLessThan(space.Tolerances.Zero);

            var vz = space.VectorZero();
            vz.SubspaceDimensions.Should().Be(0); 
            Math.Abs(vz.Weight).Should().BeLessThan(space.Tolerances.Zero);
        }

        public static void BasisSubspaces_Check(SylvesterQuadraticSpace space)
        {
            var b0 = space.BasisSubspace(0);
            b0.SubspaceDimensions.Should().Be(1);

            if (space.Dimensions >= 2)
            {
                var b01 = space.BasisSubspace(0, 1);
                b01.SubspaceDimensions.Should().Be(2);
            }

            var all = space.BasisSubspaces().ToList();
            var expectedCount = Math.Pow(2, space.Dimensions);
            all.Count.Should().Be((int)expectedCount);

            if (space.Dimensions >= 2)
            {
                var grade2 = space.BasisSubspaces(2).ToList();
                grade2.ForEach(s => s.SubspaceDimensions.Should().Be(2));
            }
        }

        public static void SubspaceFromRows_Columns_Enumerable_Check(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);
            var k = Math.Min(space.Dimensions, 2);
            var matrix = rng.GetMathNetRealDenseMatrix(space.Dimensions, k);
            
            var subCols = space.SubspaceFromColumns(matrix.ToArray());
            subCols.SubspaceDimensions.Should().Be(k);

            var subRows = space.SubspaceFromRows(matrix.Transpose().ToArray());
            subRows.SubspaceDimensions.Should().Be(k);

            var vectors = matrix.EnumerateColumns().ToList();
            var subEnum = space.Subspace(vectors);
            subEnum.SubspaceDimensions.Should().Be(k);
        }

        public static void SubspaceFromDictionary_Check(SylvesterQuadraticSpace space)
        {
            // An empty dictionary should resolve to a scalar zero
            var emptyDict = new Dictionary<GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets.IndexSet, double>();
            var sub = space.Subspace(emptyDict);
            sub.SubspaceDimensions.Should().Be(0);
            Math.Abs(sub.Weight).Should().BeLessThan(space.Tolerances.Zero);
        }

        // ---------------------------------------------------------------------
        // 17. Bivector & Multivector Dimensional Operations
        // ---------------------------------------------------------------------

        public static void BivectorAndMultivector_Check(SylvesterQuadraticSpace space)
        {
            var z = space.ZeroBivector();
            z.Should().NotBeNull();
            
            var rng = new Random(space.Dimensions);
            var u = space.RandomVector(rng).BasisMatrix.Column(0);
            var v = space.RandomVector(rng).BasisMatrix.Column(0);
            
            var b = space.BivectorFromOuterProduct(u, v);
            b.Should().NotBeNull();

            var sub = space.BivectorSubspace(u, v);
            var b2 = space.BivectorFromSubspace(sub);
            b2.Should().NotBeNull();

            var b3 = space.BivectorFromSubspaceSum([sub, sub]);
            b3.Should().NotBeNull();

            // Dimensional Specific Multivectors
            if (space.Dimensions == 2)
            {
                var b2d = space.BivectorSubspace2D(2.0);
                b2d.SubspaceDimensions.Should().Be(2);
            }

            if (space.Dimensions == 3)
            {
                var b3d = space.BivectorSubspace3D(1.0, 2.0, 3.0);
                b3d.SubspaceDimensions.Should().Be(2);

                var t3d = space.Trivector3D(LinFloat64Trivector3D.Create(5.0));
                t3d.SubspaceDimensions.Should().Be(3);
            }
        }

        // ---------------------------------------------------------------------
        // 18. Random Generators Checks
        // ---------------------------------------------------------------------

        public static void RandomGenerators_Check(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);

            var rs = space.RandomScalar(rng);
            rs.SubspaceDimensions.Should().Be(0);

            var rv = space.RandomVector(rng);
            rv.SubspaceDimensions.Should().Be(1);

            if (space.Dimensions >= 2)
            {
                var rb = space.RandomBivectorSubspace(rng);
                rb.SubspaceDimensions.Should().Be(2);
            }

            if (space.Dimensions >= 1)
            {
                var rh = space.RandomHyperplane(rng);
                rh.SubspaceDimensions.Should().Be(space.Dimensions - 1);
            }

            var k = Math.Min(space.Dimensions, 3);
            var randSub = space.RandomSubspace(k, rng);
            randSub.SubspaceDimensions.Should().Be(k);
        }

        public static void StorageKind_IsSymmetric(SylvesterQuadraticSpace space)
        {
            space.MetricMatrixKind.Should().Be(QuadraticSpaceMetricMatrixKind.Symmetric);
        }

        public static void Tolerances_IsValid(SylvesterQuadraticSpace space)
        {
            space.Tolerances.Should().NotBeNull();
            space.Tolerances.IsValid().Should().BeTrue();
        }

        public static void VectorFromDoubleArray_Works(SylvesterQuadraticSpace space)
        {
            var rng = new Random(space.Dimensions);
            var dim = space.Dimensions;

            // Case 1: exact length
            var array = Enumerable.Range(0, dim).Select(_ => rng.NextDouble()).ToArray();
            var sub = space.Vector(array);
            sub.SubspaceDimensions.Should().Be(1);
            var vec = sub.BasisMatrix.Column(0);
            var norm = Math.Sqrt(array.Sum(x => x * x));
            if (norm > space.Tolerances.Zero)
            {
                var normalized = array.Select(x => x / norm).ToArray();
                var dot = vec.DotProduct(RealVector.Build.DenseOfArray(normalized));
                Math.Abs(dot - 1.0).Should().BeLessThan(space.Tolerances.Equivalence);
            }
            else
            {
                sub.SubspaceDimensions.Should().Be(0);
            }

            // Case 2: shorter array → padded with zeros
            if (dim >= 2)
            {
                var shortArray = array.Take(dim - 1).ToArray();
                var sub2 = space.Vector(shortArray);
                sub2.SubspaceDimensions.Should().Be(1);  // unless the short part is zero
                var vec2 = sub2.BasisMatrix.Column(0);
                // The last component should be zero
                Math.Abs(vec2[dim - 1]).Should().BeLessThan(space.Tolerances.Zero);
            }

            // Case 3: empty array → zero vector
            var sub3 = space.Vector();
            sub3.SubspaceDimensions.Should().Be(0);
        }

        public static void BasisSubspaceParams_Works(SylvesterQuadraticSpace space)
        {
            var indices = new int[] { 0, 2, 3 };
            if (indices.All(i => i < space.Dimensions))
            {
                var sub = space.BasisSubspace(indices);
                sub.SubspaceDimensions.Should().Be(indices.Length);
                var basis = sub.BasisMatrix;
                for (int r = 0; r < space.Dimensions; r++)
                {
                    for (int c = 0; c < indices.Length; c++)
                    {
                        if (r == indices[c])
                            Math.Abs(basis[r, c] - 1.0).Should().BeLessThan(space.Tolerances.Equivalence);
                        else
                            Math.Abs(basis[r, c]).Should().BeLessThan(space.Tolerances.Equivalence);
                    }
                }
            }
        }

        public static void SimilitudeWithNormals_Works(SylvesterQuadraticSpace space)
        {
            if (!space.IsPseudoEuclidean) return; // may be ill-conditioned

            var rng = new Random(space.Dimensions);
            int k = Math.Min(space.Dimensions, 3);
            var normals = rng.GetMathNetRealDenseMatrix(space.Dimensions, k);
            double scale = 1.5;
            var sim = space.Similitude(normals, scale);

            var R = sim.GetSimilarityMatrix();
            var M = space.MetricMatrix;
            var check = R.TransposeThisAndMultiply(M) * R;
            var expected = scale * scale * M;
            var diff = check - expected;
            diff.FrobeniusNorm().Should().BeLessThan(100 * space.Tolerances.Geometric);
        }

        public static void DerivedProperties_AreCorrect(SylvesterQuadraticSpace space)
        {
            space.IsNonEuclidean.Should().Be(!space.IsEuclidean);
            space.IsNonEuclideanDiagonal.Should().Be(space.IsDiagonal && !space.IsEuclidean);
            space.IsNonDiagonal.Should().Be(!space.IsDiagonal);
        }

        // ---------------------------------------------------------------------
        // Aggregate validation
        // ---------------------------------------------------------------------

        private static List<(string name, SylvesterQuadraticSpace space)> GetSpaces(int maxDim = 11)
        {
            // Define a set of diagonal spaces to test
            var spaceConfigs = new List<(string name, SylvesterQuadraticSpace space)>();
            
            for (var n = 2; n <= maxDim; n++)
                spaceConfigs.Add(("Euclidean", SylvesterQuadraticSpace.Euclidean(n)));

            for (var n = 4; n <= maxDim; n++)
                spaceConfigs.Add(("Minkowski", SylvesterQuadraticSpace.Minkowski(n)));

            for (var n = 3; n <= maxDim; n++)
                spaceConfigs.Add(("Galilean", SylvesterQuadraticSpace.Galilean(n)));

            for (var n = 2; n <= maxDim; n++)
                spaceConfigs.Add((
                    "Random Positive",
                    SylvesterQuadraticSpace.Diagonal(
                        Enumerable.Range(0, n).Select(_ => 1.0 + 0.5 * Random.Shared.NextDouble()).ToArray()
                    )
                ));

            for (var n = 4; n <= maxDim; n++)
                spaceConfigs.Add((
                    "Random Indefinite",
                    SylvesterQuadraticSpace.Diagonal(
                        Enumerable.Range(0, n).Select(_ => Random.Shared.NextDouble() * 2 - 1).ToArray()
                    )
                ));

            for (var n = 3; n <= maxDim; n++)
                spaceConfigs.Add((
                    "Degenerate",
                    SylvesterQuadraticSpace.Diagonal(
                        Enumerable.Range(0, n).Select(i => i == 0 ? 0.0 : 1.0).ToArray()
                    )
                ));

            var denseSpaces = spaceConfigs.Select(sc => (
                "Dense " + sc.name,
                sc.space.ToSylvesterSpace(Random.Shared.GetMathNetOrthogonalMatrix(sc.space.Dimensions))
            )).ToArray();
            
            spaceConfigs.AddRange(denseSpaces);
                
            return spaceConfigs;
        }

        public static void ValidateAll()
        {
            true.Should().BeTrue();
            Console.Clear();
            Console.WriteLine("Starting QuadraticSpace validations...");

            // Define a set of diagonal spaces to test
            var spaceConfigs = GetSpaces();

            foreach (var (name, space) in spaceConfigs)
            {
                Console.WriteLine($"Validating {name} space (dim={space.Dimensions})");

                // Run all validations
                try
                {
                    QuadraticProperties_Consistent(space);
                    MetricMatrix_IsConsistent(space);
                    MetricMatrixInverse_Correct(space);
                    MetricMatrixDeterminant_Correct(space);

                    InnerProduct_MatchesFormula(space);
                    NormSquared_MatchesInnerProduct(space);
                    DistanceSquared_MatchesFormula(space);
                    DistanceAndNorm_Relations(space);
                    IsNullVector_Correct(space);

                    BasisVector_Correct(space);
                    BasisColumnVectors_Correct(space);
                    ConcatenateBases_Correct(space);

                    GetQuadraticWeightedVector_MatchesMultiplication(space);
                    GetQuadraticWeightedColumns_MatchesMultiplication(space);
                    GetQuadraticGramMatrix_MatchesFormula(space);
                    GetReciprocalFrame_Property(space);

                    IsMetricIsometry_Check(space);
                    AlignBases_Check(space);

                    IsIsometryMap_Check(space);
                    IsAntiIsometryMap_Check(space);
                    GetSimilarityMapRatio_Check(space);
                    EstimateSimilarityScale_Check(space);

                    GetOptimalFrameRotationMatrix_Check(space);
                    GetOptimalSubspaceRotationMatrix_Check(space);
                    GetOptimalFrameRotationMatrixViaNewton_Check(space);

                    ScalarAndPseudoscalar_Correct(space);
                    Subspace_And_Vector_Correct(space);
                    HyperplaneFromEuclideanNormal_Correct(space);
                    BivectorSubspaceFromMatrix_Correct(space);

                    SimilitudeFromBivectorMatrix_Check(space);
                    SimilitudeFromIsometryMatrix_Check(space);
                    SimilitudeFromSimilarityMatrix_Check(space);
                    SimilitudeFromBivector_Check(space);
                    IdentitySimilitude_Check(space);

                    //BivectorFromRotorMatrix_Roundtrip(space);
                    //BivectorFromRotorSimilitude_Check(space);

                    GetEigenspaces_Check(space);
                    //GetInvariantEigenspaces_Check(space);
                    GetGeneralizedEigenspaces_Check(space);
                    GetQuadraticCoordinateTransform_Check(space);

                    ToGaText_And_LaTeX_NoException(space);

                    IsValid_And_MatrixItems_Check(space);
                    GetMetricMatrix_And_Inverse_Check(space);
                    InversePseudoscalarWeight_Check(space);
                    IsSameQuadratic_Check(space);
                    IsSimilarityMap_Check(space);
                    
                    ScalarZero_And_VectorZero_Check(space);
                    BasisSubspaces_Check(space);
                    SubspaceFromRows_Columns_Enumerable_Check(space);
                    SubspaceFromDictionary_Check(space);
                    
                    BivectorAndMultivector_Check(space);
                    RandomGenerators_Check(space);

                    StorageKind_IsSymmetric(space);
                    Tolerances_IsValid(space);
                    VectorFromDoubleArray_Works(space);
                    BasisSubspaceParams_Works(space);
                    SimilitudeWithNormals_Works(space);
                    DerivedProperties_AreCorrect(space);
                    
                    Console.WriteLine($"  {name} validation passed.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  {name} validation FAILED: {ex.Message}");
                    throw;
                }
            }

            Console.WriteLine("All DiagonalQuadraticSpace validations passed.");
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine();
        }
        
    }
}