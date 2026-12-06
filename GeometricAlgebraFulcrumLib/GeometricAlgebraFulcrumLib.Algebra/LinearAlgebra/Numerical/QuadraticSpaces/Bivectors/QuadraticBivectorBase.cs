using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;


namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors
{
    using RealMatrix = Matrix<double>;
    using RealVector = Vector<double>;

    /// <summary>
    /// Metric-independent core of a bivector B = Σ_{i&lt;j} Cᵢⱼ·eᵢ∧eⱼ in a quadratic space. It stores the skew
    /// coefficient matrix C and provides operations that depend only on C: the sparse form, the Pfaffian,
    /// the Cayley transform, simple-blade tests, and the exponential action on vectors. The metric-dependent
    /// operations are implemented by the derived <c>QuadraticBivector</c> class, which uses the isometry generator L = C·M.
    /// </summary>
    public abstract class QuadraticBivectorBase(RealMatrix coefficientMatrix)
    {

        /// <summary>Scratch buffers for <see cref="QuadraticBivectorBase.IsSimpleBlade"/>: a probe vector, the first three powers of C applied to it, the expected third power, and the residual.</summary>
        public sealed class SimpleBladeWorkspace(int dim)
        {
            /// <summary>Random ±1 probe vector.</summary>
            public RealVector V { get; } = DenseVector.Build.Dense(dim);

            /// <summary>Holds C·v.</summary>
            public RealVector U1 { get; } = DenseVector.Build.Dense(dim);

            /// <summary>Holds C·(C·v).</summary>
            public RealVector U2 { get; } = DenseVector.Build.Dense(dim);

            /// <summary>Holds C·(C·(C·v)).</summary>
            public RealVector U3 { get; } = DenseVector.Build.Dense(dim);

            /// <summary>Holds the expected value −(‖C‖_F²/2)·C·v of the third power, for a simple bivector.</summary>
            public RealVector ExpectedU3 { get; } = DenseVector.Build.Dense(dim);

            /// <summary>Holds the difference between the actual and expected third powers.</summary>
            public RealVector DiffVector { get; } = DenseVector.Build.Dense(dim);
        }

        /// <summary>Scratch buffers for the Taylor evaluation of exp(t·L)·v in <see cref="ApplyExponential"/>.</summary>
        public sealed class TaylorWorkspace(int dim)
        {
            /// <summary>The current Taylor term.</summary>
            public RealVector CurrentTerm { get; } = DenseVector.Build.Dense(dim);

            /// <summary>The next Taylor term, filled by the matrix-vector product.</summary>
            public RealVector NextTerm { get; } = DenseVector.Build.Dense(dim);

            /// <summary>The running sum of the Taylor series.</summary>
            public RealVector TaylorSum { get; } = DenseVector.Build.Dense(dim);

            /// <summary>Holds the vector being advanced through each sub-step.</summary>
            public RealVector SquaringCurrentBuf { get; } = DenseVector.Build.Dense(dim);

            /// <summary>Holds the vector produced by one sub-step before it is copied back.</summary>
            public RealVector SquaringNextBuf { get; } = DenseVector.Build.Dense(dim);
        }

        /// <summary>Scratch buffers for the projection of a vector onto the support of a bivector.</summary>
        public sealed class ProjectionWorkspace(int dim)
        {
            /// <summary>First work vector.</summary>
            public RealVector U1 { get; } = DenseVector.Build.Dense(dim);

            /// <summary>Second work vector.</summary>
            public RealVector U2 { get; } = DenseVector.Build.Dense(dim);

            /// <summary>Third work vector.</summary>
            public RealVector U3 { get; } = DenseVector.Build.Dense(dim);

            /// <summary>Expected value of the third work vector.</summary>
            public RealVector ExpectedU3 { get; } = DenseVector.Build.Dense(dim);

            /// <summary>Difference between the actual and expected third work vectors.</summary>
            public RealVector DiffVector { get; } = DenseVector.Build.Dense(dim);
        }

        /// <summary>Scratch buffers for the Arnoldi (Krylov) evaluation of exp(t·L)·v.</summary>
        public sealed class KrylovWorkspace(int n, int m)
        {
            /// <summary>Orthonormal Krylov basis, an n×(m+1) matrix whose columns are vₖ.</summary>
            public RealMatrix V { get; } = RealMatrix.Build.Dense(n, m + 1);

            /// <summary>Upper Hessenberg matrix of the Arnoldi process, an (m+1)×m matrix.</summary>
            public RealMatrix H { get; } = RealMatrix.Build.Dense(m + 1, m);

            /// <summary>Work vector for the next Krylov direction.</summary>
            public RealVector W { get; } = RealVector.Build.Dense(n);
        }

        /// <summary>Scratch buffers for the Baker–Campbell–Hausdorff combination of two bivectors, in both coefficient and generator form.</summary>
        public sealed class BchWorkspace(int dim)
        {
            /// <summary>Coefficients of [X, Y].</summary>
            public RealMatrix XY_C { get; } = DenseMatrix.Build.Dense(dim, dim);

            /// <summary>Generator of [X, Y].</summary>
            public RealMatrix XY_L { get; } = DenseMatrix.Build.Dense(dim, dim);

            /// <summary>Coefficients of [X, [X, Y]].</summary>
            public RealMatrix X_XY_C { get; } = DenseMatrix.Build.Dense(dim, dim);

            /// <summary>Generator of [X, [X, Y]].</summary>
            public RealMatrix X_XY_L { get; } = DenseMatrix.Build.Dense(dim, dim);

            /// <summary>Coefficients of [Y, [X, Y]].</summary>
            public RealMatrix Y_XY_C { get; } = DenseMatrix.Build.Dense(dim, dim);

            /// <summary>Generator of [Y, [X, Y]].</summary>
            public RealMatrix Y_XY_L { get; } = DenseMatrix.Build.Dense(dim, dim);

            /// <summary>Coefficients of [Y, [X, [X, Y]]].</summary>
            public RealMatrix Y_X_XY_C { get; } = DenseMatrix.Build.Dense(dim, dim);

            /// <summary>Generator of [Y, [X, [X, Y]]].</summary>
            public RealMatrix Y_X_XY_L { get; } = DenseMatrix.Build.Dense(dim, dim);

            /// <summary>General-purpose scratch matrix.</summary>
            public RealMatrix TempA { get; } = DenseMatrix.Build.Dense(dim, dim);

            /// <summary>Second general-purpose scratch matrix.</summary>
            public RealMatrix TempB { get; } = DenseMatrix.Build.Dense(dim, dim);
        }

        /// <summary>The maximum number of Taylor terms used when evaluating the exponential by series.</summary>
        private const int ExpTaylorMaxTerms = 30;

        /// <summary>
        /// Copies a square matrix and projects it onto exact skew-symmetry as C ← (C − Cᵀ)/2, storing the result
        /// column-major. The diagonal is set to zero.
        /// </summary>
        /// <exception cref="ArgumentException">The matrix is not square.</exception>
        private static DenseMatrix ToExactSkewDense(RealMatrix matrix)
        {
            ArgumentNullException.ThrowIfNull(matrix);

            if (matrix.RowCount != matrix.ColumnCount)
                throw new ArgumentException("Bivector coefficient matrix must be square.", nameof(matrix));

            var result = DenseMatrix.OfMatrix(matrix);
            var v = result.Values;
            var n = result.RowCount;

            // Visit each pair (i, j) with i < j in the upper triangle. The pair is replaced by its skew average
            // (Cᵢⱼ − Cⱼᵢ)/2, the mirror entry is set to its negative, and the diagonal is zeroed.
            for (var j = 0; j < n; j++)
            {
                v[j * n + j] = 0.0;
                for (var i = 0; i < j; i++)
                {
                    var s = 0.5 * (v[j * n + i] - v[i * n + j]);
                    v[j * n + i] = s;
                    v[i * n + j] = -s;
                }
            }

            return result;
        }

        /// <summary>Cached sparse skew-symmetric form of the coefficients; null until first requested and reset on mutation.</summary>
        private SparseSkewSymmetricMatrix? _sparseCache;

        /// <summary>The dimension n of the ambient space; supplied by the derived class.</summary>
        public abstract int Dimensions { get; }

        /// <summary>The grade of a bivector, which is always 2.</summary>
        public int Grade => 2;

        /// <summary>
        /// The coefficient matrix C, stored as a dense matrix that is exactly skew-symmetric: the diagonal is zero, and
        /// Cⱼᵢ = −Cᵢⱼ bit for bit. Every formula that reads the upper triangle, the lower triangle, or both therefore
        /// gives the same value. This is the live internal matrix, so mutating it directly bypasses <see cref="InvalidateCaches"/>.
        /// </summary>
        public RealMatrix CoefficientsMatrix { get; } = ToExactSkewDense(coefficientMatrix);

        /// <summary>The numerical tolerance set used by the space that owns this bivector.</summary>
        public abstract NumericalLinearAlgebraTolerances Tolerances { get; }

        /// <summary>
        /// Clears the cached sparse form. Derived classes override this to clear their own caches, and must call the base implementation.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected virtual void InvalidateCaches() => _sparseCache = null;

        /// <summary>Returns the squared norm ⟨B, B⟩ of the bivector, in the form the derived class defines.</summary>
        public abstract double NormSquared();

        /// <summary>Returns the magnitude √|⟨B, B⟩| of the bivector.</summary>
        public double Magnitude()
        {
            return Math.Sqrt(Math.Abs(NormSquared()));
        }

        /// <summary>
        /// Returns the blade norm of the quadratic form of the bivector, 2·⟨B,B⟩² − tr(L⁴). Its value is zero when B is a
        /// simple bivector, because a simple bivector satisfies tr(L⁴) = 2·⟨B,B⟩².
        /// </summary>
        public double QuadBladeNormSquared()
        {
            var normSq = NormSquared();
            var matrixL = GetIsometryGeneratorMatrix();

            var matrixL2 = matrixL * matrixL;

            var dim = Dimensions;
            var trL4 = 0.0;

            // Compute tr(L⁴) = Σᵢⱼ (L²)ᵢⱼ·(L²)ⱼᵢ, reading from column-major storage when the matrix is dense.
            if (matrixL2 is DenseMatrix denseL2)
            {
                var values = denseL2.Values;
                for (int j = 0; j < dim; j++)
                {
                    var colOffsetJ = j * dim;
                    for (int i = 0; i < dim; i++)
                    {
                        var val_ij = values[colOffsetJ + i];
                        var val_ji = values[i * dim + j];
                        trL4 += val_ij * val_ji;
                    }
                }
            }
            else
            {
                for (int j = 0; j < dim; j++)
                for (int i = 0; i < dim; i++)
                    trL4 += matrixL2[i, j] * matrixL2[j, i];
            }

            return 2.0 * normSq * normSq - trL4;
        }

        /// <summary>
        /// Computes the Euclidean distance between the coefficient matrices, using only the strictly upper triangle:
        /// √(Σ_{i&lt;j} (Cᵢⱼ − Dᵢⱼ)²).
        /// </summary>
        /// <param name="other">The bivector to compare with.</param>
        /// <exception cref="ArgumentException">The two bivectors have different dimensions.</exception>
        public double EuclideanDistanceTo(QuadraticBivectorBase other)
        {
            if (other.Dimensions != Dimensions)
                throw new ArgumentException("Bivectors must have the same dimensions.");

            var dim = Dimensions;
            var sumSq = 0.0;

            // Dense fast path that reads both upper triangles directly from column-major storage.
            if (CoefficientsMatrix is DenseMatrix matrixA && other.CoefficientsMatrix is DenseMatrix matrixB)
            {
                var valsA = matrixA.Values;
                var valsB = matrixB.Values;

                for (var j = 1; j < dim; j++)
                {
                    var colOffset = j * dim;
                    for (var i = 0; i < j; i++)
                    {
                        var diff = valsA[colOffset + i] - valsB[colOffset + i];
                        sumSq += diff * diff;
                    }
                }
            }
            // General path that uses the indexed accessor.
            else
            {
                for (var j = 1; j < dim; j++)
                {
                    for (var i = 0; i < j; i++)
                    {
                        var diff = CoefficientsMatrix[i, j] - other.CoefficientsMatrix[i, j];
                        sumSq += diff * diff;
                    }
                }
            }

            return Math.Sqrt(sumSq);
        }

        /// <summary>
        /// Returns the distance from this bivector to another. It is equivalent to <see cref="EuclideanDistanceTo"/>.
        /// </summary>
        /// <param name="b2">The bivector to compare with.</param>
        public double GetDistanceTo(QuadraticBivectorBase b2)
            => EuclideanDistanceTo(b2);

        /// <summary>
        /// Returns the coefficients as a sparse skew-symmetric matrix that holds only the upper-triangular entries whose
        /// magnitude exceeds the tolerance. The result is cached when the default tolerance is used.
        /// </summary>
        /// <param name="zeroTolerance">Entries with magnitude at or below this value are dropped; the space's zero tolerance is used when null.</param>
        public SparseSkewSymmetricMatrix AsSparseSkewSymmetric(double? zeroTolerance = null)
        {
            var tol = zeroTolerance ?? Tolerances.Zero;
            var useCache = tol == Tolerances.Zero;

            if (useCache && _sparseCache is not null && _sparseCache.Size == Dimensions)
                return _sparseCache;

            var result = new SparseSkewSymmetricMatrix(Dimensions);
            var dim = Dimensions;

            // Dense fast path: read the upper triangle directly from the column-major storage.
            if (CoefficientsMatrix is DenseMatrix dense)
            {
                var vals = dense.Values;
                for (var j = 1; j < dim; j++)
                {
                    var off = j * dim;
                    for (var i = 0; i < j; i++)
                    {
                        var w = vals[off + i];
                        if (!w.IsNearZero(tol))
                            result.SetSigned(i, j, w);
                    }
                }
            }
            // General path for other matrix types, which uses the indexed enumerator.
            else
            {
                foreach (var (i, j, scalar) in CoefficientsMatrix.EnumerateIndexed())
                {
                    if (i < j && !scalar.IsNaN() && !scalar.IsNearZero(tol))
                        result.SetSigned(i, j, scalar);
                }
            }

            if (useCache)
                _sparseCache = result;

            return result;
        }

        /// <summary>Returns the isometry generator L = C·M of this bivector, in the form the derived class defines.</summary>
        public abstract RealMatrix GetIsometryGeneratorMatrix();

        /// <summary>
        /// Computes the determinant of the coefficient matrix as a log-sign pair, using the space's zero tolerance.
        /// </summary>
        public DeterminantData Determinant()
        {
            return CoefficientsMatrix.GetSquareMatrixDeterminantData(Tolerances.Zero);
        }

        /// <summary>
        /// Computes the Pfaffian of the coefficient matrix by skew-symmetric Gaussian elimination with partial pivoting.
        /// The computation takes O(n³) operations and accumulates the result in log-sign form to avoid overflow.
        /// Returns <see cref="DeterminantData.Zero"/> for odd dimensions, and when a pivot is at or below
        /// Tolerances.Zero·max|C|, as <see cref="Determinant"/> does with the same tolerance. Without that threshold a
        /// rank-deficient bivector (a simple blade with n ≥ 4) returned an exact zero in one coordinate system and a
        /// round-off value with an arbitrary sign in another.
        /// </summary>
        public DeterminantData Pfaffian()
        {
            var n = Dimensions;
            if ((n & 1) == 1)
                return DeterminantData.Zero;

            // Copy the coefficients into a flat column-major array.
            var a = DenseMatrix.OfMatrix(CoefficientsMatrix);
            var v = a.Values;

            // Pivots at or below this value are treated as zero.
            var maxAbs = 0.0;
            foreach (var value in v)
                maxAbs = Math.Max(maxAbs, Math.Abs(value));

            if (maxAbs == 0.0)
                return DeterminantData.Zero;

            var zeroPivot = Tolerances.Zero * maxAbs;

            var logAbs = 0.0;
            var negative = false;
            var tau = new double[n];

            // Eliminate two rows and columns per step, pivoting on the largest entry of row k.
            for (var k = 0; k < n - 1; k += 2)
            {
                var pivotRow = k + 1;
                var best = Math.Abs(v[k * n + k + 1]);
                for (var r = k + 2; r < n; r++)
                {
                    var value = Math.Abs(v[k * n + r]);
                    if (value > best)
                    {
                        best = value;
                        pivotRow = r;
                    }
                }

                // A pivot column at round-off level means the Pfaffian vanishes.
                if (!(best > zeroPivot))
                    return DeterminantData.Zero;

                // Swapping rows and columns k+1 and pivotRow changes the sign of the Pfaffian.
                if (pivotRow != k + 1)
                {
                    SwapRowsAndColumns(v, n, k + 1, pivotRow);
                    negative = !negative;
                }

                // Accumulate the pivot into the log-magnitude and track its sign.
                var pivot = v[(k + 1) * n + k];
                logAbs += Math.Log(Math.Abs(pivot));
                if (pivot < 0.0) negative = !negative;

                if (k + 2 >= n)
                    continue;

                // Elimination multipliers τⱼ = a_{j,k} / pivot for the trailing indices.
                for (var j = k + 2; j < n; j++)
                    tau[j] = v[j * n + k] / pivot;

                // Congruence update of the trailing block, which keeps it skew-symmetric.
                for (var j = k + 2; j < n; j++)
                {
                    var colJ = j * n;
                    var ajk1 = v[(k + 1) * n + j];
                    var tauJ = tau[j];

                    for (var i = k + 2; i < n; i++)
                        v[colJ + i] += tau[i] * ajk1 - v[(k + 1) * n + i] * tauJ;
                }
            }

            return new DeterminantData(negative ? IntegerSign.Negative : IntegerSign.Positive, logAbs);

            // Swaps rows p and q and the corresponding columns of a column-major square matrix in place.
            static void SwapRowsAndColumns(double[] values, int size, int p, int q)
            {
                for (var c = 0; c < size; c++)
                    (values[c * size + p], values[c * size + q]) = (values[c * size + q], values[c * size + p]);

                for (var r = 0; r < size; r++)
                    (values[p * size + r], values[q * size + r]) = (values[q * size + r], values[p * size + r]);
            }
        }

        /// <summary>
        /// Enumerates the strictly upper-triangular entries of the coefficient matrix as (row, column, value) triples.
        /// Entries are not filtered by magnitude.
        /// </summary>
        public IEnumerable<(int, int, double)> EnumerateIndexed()
        {
            return CoefficientsMatrix
                .EnumerateIndexed()
                .Where(indexScalar =>
                    indexScalar.Item1 < indexScalar.Item2 // && !indexScalar.Item3.IsNearZero(Tolerances.Zero)
                );
        }

        /// <summary>
        /// Decides whether the bivector is a simple blade, that is, B∧B = 0. The test is metric-free and works on C alone.
        /// For a simple blade C³ = −(‖C‖_F²/2)·C, which is checked on random ±1 probe vectors. The check is repeated for
        /// up to four probes, and a probe fails when the residual exceeds the equivalence tolerance.
        /// </summary>
        /// <param name="workspace">Optional scratch buffers. They are allocated when null or of the wrong size.</param>
        public bool IsSimpleBlade(SimpleBladeWorkspace? workspace = null)
        {
            var dim = Dimensions;
            var c = CoefficientsMatrix;

            var frobenius = c.FrobeniusNorm();
            if (frobenius == 0.0)
                return true;

            if (!double.IsFinite(frobenius))
                return false;

            var halfFrobeniusSq = 0.5 * frobenius * frobenius;

            if (workspace == null || workspace.V.Count != dim)
                workspace = new SimpleBladeWorkspace(dim);

            var v = workspace.V;
            var u1 = workspace.U1;
            var u2 = workspace.U2;
            var u3 = workspace.U3;
            var expectedU3 = workspace.ExpectedU3;
            var diffVector = workspace.DiffVector;

            // A fixed seed makes the probe sequence reproducible.
            var random = new Random(0x5EED);
            var samples = Math.Min(dim, 4);

            for (var k = 0; k < samples; k++)
            {
                // Random ±1 probe vector v.
                for (var i = 0; i < dim; i++)
                    v[i] = random.NextDouble() < 0.5 ? -1.0 : 1.0;

                // Compute C·v, C²·v and C³·v.
                c.Multiply(v, u1);
                c.Multiply(u1, u2);
                c.Multiply(u2, u3);

                // For a simple blade C³ = −(‖C‖²/2)·C, so C³·v should equal −(‖C‖²/2)·(C·v). Compare the two.
                u1.Multiply(-halfFrobeniusSq, expectedU3);
                u3.Subtract(expectedU3, diffVector);

                var scale = halfFrobeniusSq * frobenius * v.L2Norm();
                if (diffVector.L2Norm() > Tolerances.Equivalence * scale)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Cayley transform R = (I + L)⁻¹(I − L) of the isometry generator L. The result is an isometry, but it is not
        /// exp(L). An eigenvalue iθ of L maps to e^(−2i·arctan θ), so R ≈ exp(−2L) for small L. This is the opposite
        /// orientation and twice the angle of <c>Exp()</c>, which should be used for the library's rotor convention.
        /// Throws when −1 is an eigenvalue of L.
        /// </summary>
        /// <exception cref="InvalidOperationException">I + L is numerically singular.</exception>
        public RealMatrix GetCayleyTransformRotor()
        {
            var matrixL = GetIsometryGeneratorMatrix();
            var dim = matrixL.RowCount;
            var identity = RealMatrix.Build.DenseIdentity(dim);

            // Factor A = I + L, then check that its smallest pivot is clearly nonzero.
            var a = identity + matrixL;
            var lu = a.LU();

            var upper = lu.U;
            var minPivot = double.PositiveInfinity;
            for (var i = 0; i < dim; i++)
                minPivot = Math.Min(minPivot, Math.Abs(upper[i, i]));

            var threshold = 64.0 * 2.220446049250313e-16 * dim * Math.Max(1.0, a.InfinityNorm());
            if (!(minPivot > threshold))
                throw new InvalidOperationException(
                    "Cayley transform singularity: the isometry generator has an eigenvalue at −1.");

            // Solve (I + L)·R = (I − L) for R.
            return lu.Solve(identity - matrixL);
        }

        /// <summary>Evaluates exp(L)·vector, which is <see cref="ApplyExponential"/> with t = 1.</summary>
        /// <param name="vector">The input vector.</param>
        /// <param name="result">The output vector; it may be the same instance as <paramref name="vector"/>.</param>
        /// <param name="workspace">Optional scratch buffers.</param>
        public void ApplyExponentialViaTaylor(RealVector vector, RealVector result, TaylorWorkspace? workspace = null)
        {
            ApplyExponential(1.0, vector, result, workspace);
        }

        /// <summary>
        /// Evaluates exp(t·L)·v by Arnoldi iteration. The Krylov basis is built with classical Gram–Schmidt applied twice,
        /// and the breakdown test is relative to ‖L‖_F. The Krylov dimension m is capped at the space dimension and must be
        /// at least 1. The Hessenberg matrix is exponentiated, and the result is mapped back through the basis. Only v = 0 is
        /// special-cased, and it returns 0.
        /// </summary>
        /// <param name="v">The input vector.</param>
        /// <param name="t">The exponent.</param>
        /// <param name="m">The requested Krylov dimension.</param>
        /// <param name="workspace">Scratch buffers with dimensions matching n and m.</param>
        /// <exception cref="ArgumentException">Input sizes are inconsistent, or the exponent or input is not finite.</exception>
        public RealVector ApplyExponentialViaKrylov(RealVector v, double t, int m, KrylovWorkspace workspace)
        {
            ArgumentNullException.ThrowIfNull(v);
            ArgumentNullException.ThrowIfNull(workspace);

            var n = Dimensions;
            if (v.Count != n)
                throw new ArgumentException("Vector dimensions must match the space dimensions.", nameof(v));
            if (!double.IsFinite(t))
                throw new ArgumentException("The exponent t must be a finite number.", nameof(t));
            if (m < 1)
                throw new ArgumentOutOfRangeException(nameof(m), "The Krylov dimension must be at least 1.");

            m = Math.Min(m, n);

            // Check that the workspace matrices are large enough for the requested dimension.
            if (workspace.V is not DenseMatrix basisMatrix || basisMatrix.RowCount != n || basisMatrix.ColumnCount < m + 1 ||
                workspace.H.RowCount < m + 1 || workspace.H.ColumnCount < m ||
                workspace.W is not DenseVector wVector || wVector.Count != n)
                throw new ArgumentException("Krylov workspace dimensions do not match (n, m).", nameof(workspace));

            // The zero vector maps to zero. A nonfinite input is rejected.
            var vIn = QuadraticSpacesUtils.ValuesOf(v);
            var beta = QuadraticSpacesUtils.SafeNorm(vIn);
            if (beta == 0.0)
                return new DenseVector(n);
            if (!double.IsFinite(beta))
                throw new ArgumentException("Vector contains NaN or infinity.", nameof(v));

            // If the generator or the time is zero, the exponential is the identity and the input is returned unchanged.
            var l = DenseMatrix.OfMatrix(GetIsometryGeneratorMatrix());
            var lValues = l.Values;
            var lNorm = l.FrobeniusNorm();
            if (lNorm == 0.0 || t == 0.0)
                return DenseVector.OfVector(v);

            var basis = basisMatrix.Values;
            var w = wVector.Values;
            var h = new double[(m + 1) * m];             // column-major (m+1) × m
            var breakdown = 64.0 * 2.220446049250313e-16 * lNorm;

            // Start the basis with the normalised input v₀ = v/β.
            var invBeta = 1.0 / beta;
            for (var i = 0; i < n; i++) basis[i] = vIn[i] * invBeta;

            // Arnoldi loop: form w = L·vₖ, orthogonalise it against v₀…vₖ twice, and normalise to obtain vₖ₊₁.
            var k = 0;
            for (; k < m; k++)
            {
                var vk = basis.AsSpan(k * n, n);

                // w = L·vₖ, computed column by column.
                Array.Clear(w, 0, n);
                for (var j = 0; j < n; j++)
                {
                    var c = vk[j];
                    if (c == 0.0) continue;

                    var offset = j * n;
                    for (var i = 0; i < n; i++)
                        w[i] += lValues[offset + i] * c;
                }

                // Classical Gram–Schmidt applied in two passes to keep the basis orthonormal to round-off.
                for (var pass = 0; pass < 2; pass++)
                {
                    for (var j = 0; j <= k; j++)
                    {
                        var vj = basis.AsSpan(j * n, n);
                        var hjk = QuadraticSpacesUtils.Dot(vj, w);
                        h[k * (m + 1) + j] += hjk;

                        for (var i = 0; i < n; i++)
                            w[i] -= hjk * vj[i];
                    }
                }

                // Record the subdiagonal entry h_{k+1,k} = ‖w‖. If it is at round-off, the Krylov space is invariant and the loop stops.
                var hNext = QuadraticSpacesUtils.SafeNorm(w);
                h[k * (m + 1) + k + 1] = hNext;

                if (hNext <= breakdown)
                {
                    k++;
                    break;
                }

                // Normalise w to obtain the next basis vector.
                var next = basis.AsSpan((k + 1) * n, n);
                var invH = 1.0 / hNext;
                for (var i = 0; i < n; i++)
                    next[i] = w[i] * invH;
            }

            // Copy the k×k leading block of the Hessenberg matrix, scale it by t, and exponentiate it.
            var hm = new DenseMatrix(k, k);
            for (var col = 0; col < k; col++)
                for (var row = 0; row < k; row++)
                    hm.Values[col * k + row] = h[col * (m + 1) + row];

            hm.Multiply(t, hm);
            var expHm = hm.ExpOfMatrix();

            // Assemble exp(t·L)·v ≈ β·Σⱼ (exp(t·H))ⱼ,₀ · vⱼ over the Krylov basis.
            var result = new DenseVector(n);
            var r = result.Values;
            for (var col = 0; col < k; col++)
            {
                var coefficient = expHm[col, 0] * beta;
                if (coefficient == 0.0) continue;

                var offset = col * n;
                for (var i = 0; i < n; i++)
                    r[i] += basis[offset + i] * coefficient;
            }

            return result;
        }

        /// <summary>
        /// Computes result = exp(t·L)·vector, where L is the isometry generator. The method uses one of two strategies.
        /// When the scaled norm ‖t·L‖∞ is at most n/2, it applies a sub-stepped Taylor series to the vector, at cost O(s·n²)
        /// with s = ⌈‖tL‖∞⌉ sub-steps. Otherwise it applies Padé scaling and squaring to the matrix, at cost O(n³·log s).
        /// The vector and the result may be the same instance.
        /// </summary>
        /// <param name="t">The exponent.</param>
        /// <param name="vector">The input vector.</param>
        /// <param name="result">The output vector.</param>
        /// <param name="workspace">Optional scratch buffers.</param>
        /// <exception cref="OverflowException">The result is not representable in double precision.</exception>
        public void ApplyExponential(double t, RealVector vector, RealVector result, TaylorWorkspace? workspace = null)
        {
            ArgumentNullException.ThrowIfNull(vector);
            ArgumentNullException.ThrowIfNull(result);

            var dim = Dimensions;

            if (vector.Count != dim)
                throw new ArgumentException("Vector dimensions must match the space dimensions.", nameof(vector));
            if (result.Count != dim)
                throw new ArgumentException("Result vector dimensions must match the space dimensions.", nameof(result));
            if (!double.IsFinite(t))
                throw new ArgumentException("The exponent t must be a finite number.", nameof(t));

            // exp(0·L) is the identity.
            if (t == 0.0)
            {
                vector.CopyTo(result);
                return;
            }

            // Form the scaled generator A = t·L.
            var matrixA = DenseMatrix.OfMatrix(GetIsometryGeneratorMatrix());
            if (t != 1.0)
                matrixA.Multiply(t, matrixA);

            var normInf = matrixA.InfinityNorm();
            if (!double.IsFinite(normInf))
                throw new InvalidOperationException(
                    "The isometry generator matrix contains non-finite entries; the exponential is undefined.");

            if (workspace is null || workspace.CurrentTerm.Count != dim)
                workspace = new TaylorWorkspace(dim);

            var stepLimit = Math.Max(1, dim / 2);

            // Taylor path: split A into s sub-steps of size A/s, and sum the series of exp(A/s) on the vector for each sub-step.
            if (normInf <= stepLimit)
            {
                var steps = Math.Max(1, (int)Math.Ceiling(normInf));
                if (steps > 1)
                    matrixA.Multiply(1.0 / steps, matrixA);

                var current = workspace.SquaringCurrentBuf;
                var term = workspace.CurrentTerm;
                var next = workspace.NextTerm;
                var sum = workspace.TaylorSum;

                vector.CopyTo(current);

                for (var step = 0; step < steps; step++)
                {
                    // Accumulate the series Σₖ (A/s)ᵏ·current / k! until the term is negligible relative to the sum.
                    current.CopyTo(term);
                    current.CopyTo(sum);

                    for (var k = 1; k <= ExpTaylorMaxTerms; k++)
                    {
                        matrixA.Multiply(term, next);
                        next.Divide(k, term);
                        sum.Add(term, sum);

                        if (term.InfinityNorm() <= 2.220446049250313e-16 * sum.InfinityNorm())
                            break;
                    }

                    sum.CopyTo(current);

                    if (!double.IsFinite(current.InfinityNorm()))
                        throw new OverflowException(
                            $"exp(t*L)·v is not representable in double precision (||t*L||_inf = {normInf:G6}).");
                }

                current.CopyTo(result);
                return;
            }

            // Padé path: compute exp(A) by scaling and squaring, then apply the resulting matrix to the vector.
            var expMatrix = RealSchurMatrixFunctions.ExpViaPade(matrixA, new RealSchurReduction.Config());

            // Reject the result if any of its entries overflowed.
            if (expMatrix is DenseMatrix denseExp)
            {
                foreach (var value in denseExp.Values)
                    if (!double.IsFinite(value))
                        throw new OverflowException(
                            $"exp(t*L) is not representable in double precision (||t*L||_inf = {normInf:G6}).");
            }

            var buffer = workspace.TaylorSum;
            vector.CopyTo(buffer);
            expMatrix.Multiply(buffer, result);
        }

        /// <summary>Returns the contraction v⌋B of a vector with the bivector, in the form the derived class defines.</summary>
        /// <param name="vector">The input vector.</param>
        /// <param name="result">Optional output buffer.</param>
        public abstract RealVector LeftContractionWithVector(RealVector vector, RealVector? result = null);

        /// <summary>Returns the contraction B⌊v of the bivector with a vector, in the form the derived class defines.</summary>
        /// <param name="vector">The input vector.</param>
        /// <param name="result">Optional output buffer.</param>
        public abstract RealVector RightContractionWithVector(RealVector vector, RealVector? result = null);

        /// <summary>Applies the isometry generator L to a vector, in the form the derived class defines.</summary>
        /// <param name="vector">The input vector.</param>
        /// <param name="result">Optional output buffer.</param>
        public abstract RealVector ApplyMatrix(RealVector vector, RealVector? result = null);

        /// <summary>Applies the isometry generator L to a span, writing the result into the output span.</summary>
        /// <param name="input">The input span.</param>
        /// <param name="output">The output span.</param>
        public abstract void ApplyMatrix(ReadOnlySpan<double> input, Span<double> output);

        /// <summary>Projects a vector onto the support of the bivector, in the form the derived class defines.</summary>
        /// <param name="vector">The input vector.</param>
        /// <param name="workspace">Optional scratch buffers.</param>
        public abstract RealVector ProjectVector(RealVector vector, ProjectionWorkspace? workspace = null);

        /// <summary>
        /// Returns the component of a vector orthogonal to the support of the bivector, computed as v − P(v), where P is the projection.
        /// </summary>
        /// <param name="vector">The input vector.</param>
        /// <param name="workspace">Optional scratch buffers.</param>
        public RealVector RejectionOfVector(RealVector vector, ProjectionWorkspace? workspace = null)
        {
            return vector - ProjectVector(vector, workspace);
        }

    }
}
