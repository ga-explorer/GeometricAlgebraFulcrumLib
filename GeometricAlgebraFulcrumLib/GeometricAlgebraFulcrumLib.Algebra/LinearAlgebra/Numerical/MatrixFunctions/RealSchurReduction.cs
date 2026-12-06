using System.Runtime.CompilerServices;
using FluentAssertions;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Orthogonal;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;


namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;

using RealMatrix = Matrix<double>;

/// <summary>
/// Real Schur reduction utilities. The decomposition itself is delegated to ALGLIB's
/// <c>rmatrixschur</c>, which reduces A to upper Hessenberg form by Householder reflections and
/// then applies the Francis implicit double-shift QR iteration with deflation until the matrix is
/// upper quasi-triangular (1ï뾽1 and 2ï뾽2 diagonal blocks), accumulating the orthogonal factor Q so
/// that A = Qï뾽Tï뾽Qᵀ. This class adds cleanup, block detection and clustering, reordering of the
/// diagonal blocks, a Sylvester equation solver, and validation helpers around that kernel.
/// </summary>
public static class RealSchurReduction
{
    /// <summary>
    /// Tuning parameters of the real Schur reduction and of the post-processing applied to its output.
    /// </summary>
    public sealed class Config
    {
        /// <summary>
        /// Base tolerance for the reduction; defaults to <see cref="Float64Utils.DefaultTolerance"/>.
        /// Used as the deflation threshold in <see cref="RealSchurReduction.ValidateRealSchurDecomposition"/>
        /// style checks and as the small-rotation cutoff when extracting 2ï뾽2 rotation planes.
        /// </summary>
        public double Tolerance { get; set; } = Float64Utils.DefaultTolerance;

        /// <summary>
        /// Lower bound of the eigenvalue gap below which two diagonal blocks are merged into one
        /// cluster; defaults to 10⁴ ï뾽 <see cref="Float64Utils.DefaultTolerance"/>.
        /// </summary>
        public double ClusteringGapTolerance { get; set; } = 1e4 * Float64Utils.DefaultTolerance;

        /// <summary>
        /// Maximum number of square roots permitted in downstream consumers of the result
        /// (e.g. matrix function evaluation); not used by the reduction itself.
        /// </summary>
        public int MaxSquareRoots { get; set; } = 100;

        /// <summary>
        /// Condition-number threshold above which a Sylvester equation is considered ill-conditioned;
        /// defaults to 10ï뾽⁰.
        /// </summary>
        public double SylvesterIllConditionThreshold { get; set; } = 1e10;

        /// <summary>
        /// Tolerance for Padï뾽 approximants used by downstream matrix-function code;
        /// defaults to 10⁻ï뾽 ï뾽 <see cref="Float64Utils.DefaultTolerance"/>.
        /// </summary>
        public double PadeTolerance { get; set; } = 1e-3 * Float64Utils.DefaultTolerance;

        /// <summary>
        /// Returns a size-scaled tolerance: <c>Tolerance ï뾽 max(1, dimension / 10)</c>.
        /// </summary>
        /// <param name="dimension">Matrix dimension used to relax the base tolerance.</param>
        /// <returns>The effective tolerance, growing linearly with the dimension beyond 10.</returns>
        public double GetTolerance(int dimension)
        {
            return Tolerance * Math.Max(1, dimension / 10.0);
        }
    }


    /// <summary>
    /// Outcome of a real Schur reduction: A = Qï뾽Tï뾽Qᵀ with Q orthogonal and T upper quasi-triangular.
    /// </summary>
    public sealed class Result
    {
        /// <summary>
        /// The configuration the reduction was run with.
        /// </summary>
        public Config Config { get; }

        /// <summary>
        /// The base tolerance; equal to <c>Config.Tolerance</c>.
        /// </summary>
        public double Tolerance => Config.Tolerance;

        /// <summary>
        /// Matrix dimension n, i.e. <c>SchurVectors.Size()</c>.
        /// </summary>
        public int Dimensions => SchurVectors.Size();

        /// <summary>
        /// True when the Schur iteration converged; false when ALGLIB reported failure.
        /// </summary>
        public bool Success { get; }

        /// <summary>
        /// The orthogonal matrix Q of Schur vectors (columns are the invariant-subspace basis).
        /// </summary>
        public RealMatrix SchurVectors { get; }

        /// <summary>
        /// The upper quasi-triangular matrix T with 1ï뾽1 and 2ï뾽2 diagonal blocks.
        /// </summary>
        public RealMatrix QuasiTriangularMatrix { get; }

        /// <summary>
        /// Sizes of the diagonal block clusters (each a contiguous run of elementary 1ï뾽1/2ï뾽2 blocks
        /// with nearby eigenvalues), top-left to bottom-right; ϯ뾽 sizes = n.
        /// </summary>
        public List<int> BlockSizes { get; }

        /// <summary>
        /// Row/column index at which each entry of <see cref="BlockSizes"/> starts;
        /// BlockStarts[0] = 0 and BlockStarts[k] = BlockSizes[0] + ⋯뾽 + BlockSizes[k−1].
        /// </summary>
        public int[] BlockStarts { get; }


        /// <summary>
        /// Assembles the result and derives <see cref="BlockStarts"/> as the prefix sums of the block sizes.
        /// </summary>
        /// <param name="config">Configuration used for the reduction.</param>
        /// <param name="success">Whether the Schur iteration converged.</param>
        /// <param name="q">Orthogonal matrix of Schur vectors.</param>
        /// <param name="t">Upper quasi-triangular matrix.</param>
        /// <param name="blockSizes">Clustered diagonal block sizes.</param>
        public Result(Config config, bool success, RealMatrix q, RealMatrix t, List<int> blockSizes)
        {
            Config = config;
            Success = success;
            SchurVectors = q;
            QuasiTriangularMatrix = t;
            BlockSizes = blockSizes;

            // prefix sums: each cluster starts where the previous one ends
            BlockStarts = new int[blockSizes.Count];
            int currentStart = 0;
            for (int i = 0; i < blockSizes.Count; i++)
            {
                BlockStarts[i] = currentStart;
                currentStart += blockSizes[i];
            }
        }

        /// <summary>
        /// Reconstructs the original matrix from the decomposition: Qï뾽Tï뾽Qᵀ.
        /// </summary>
        /// <returns>The matrix A = Qï뾽Tï뾽Qᵀ (equal to the input up to rounding).</returns>
        public RealMatrix GetOriginalMatrix()
        {
            return SchurVectors * QuasiTriangularMatrix.TransposeAndMultiply(SchurVectors);
        }

        /// <summary>
        /// Asserts (via FluentAssertions) that Q is orthogonal to within <c>Config.GetTolerance(n)</c>,
        /// that Qï뾽Tï뾽Qᵀ recovers <paramref name="matrix"/> to within <c>Config.GetTolerance(n) ï뾽 scale</c>,
        /// and that every entry of T below the first sub-diagonal is below <c>Tolerance ï뾽 scale</c>,
        /// where scale = max(1, ‖matrix‖∞).
        /// </summary>
        /// <param name="matrix">The matrix the decomposition was computed from.</param>
        /// <exception cref="Xunit.Sdk.XunitException">Thrown indirectly when an assertion fails.</exception>
        public void Validate(RealMatrix matrix)
        {
            var n = SchurVectors.RowCount;
            var Q = SchurVectors;
            var T = QuasiTriangularMatrix;
            // reference scale: never below 1 so that tiny matrices are not over-penalized
            var scale = Math.Max(1.0, matrix.InfinityNorm());

            // orthogonality check: ‖QᵀQ − I‖∞ against the size-scaled tolerance
            var I = DenseMatrix.CreateIdentity(n);
            var qOrthogonalityError = (Q.TransposeAndMultiply(Q) - I).InfinityNorm();
            qOrthogonalityError.Should().BeLessThan(
                Config.GetTolerance(n),
                $"Schur vectors Q must form an orthogonal matrix for size {n}x{n}"
            );

            // reconstruction check: ‖Qï뾽Tï뾽Qᵀ − A‖∞ against tolerance ï뾽 scale
            var recoveryError = (GetOriginalMatrix() - matrix).InfinityNorm();
            recoveryError.Should().BeLessThan(
                Config.GetTolerance(n) * scale,
                $"Schur decomposition Q * T * Q^T must recover the original matrix M for size {n}x{n}"
            );

            // structure check: largest |T[i,j]| below the first sub-diagonal must be negligible
            var subDiagError = 0.0;
            for (var j = 0; j < n - 2; j++)
            for (var i = j + 2; i < n; i++)
                subDiagError = Math.Max(subDiagError, Math.Abs(T[i, j]));

            subDiagError.Should().BeLessThan(
                Tolerance * scale,
                $"Schur matrix T must be upper quasi-triangular for size {n}x{n}"
            );
        }


        /// <summary>
        /// Extracts the elementary 2ï뾽2 rotation structure of the decomposition. Q is factorized as
        /// Q = Gï뾽D with G a product of Givens rotations and D = diag(ï뾽1); each elementary 2ï뾽2 block
        /// of T (i.e. T[i+1, i] ≠ 0) contributes a rotation plane (i, i+1, ϯ뾽) with
        /// ϯ뾽 = T[i, i+1] ï뾽 dᵢ ï뾽 dᵢ⃯뾽⃯뾽, kept only when |ϯ뾽| > Tolerance. Planes are sorted by
        /// descending |ϯ뾽|. Unlike <see cref="BlockSizes"/>, this walks the elementary blocks, so no
        /// 2ï뾽2 block inside a cluster is dropped.
        /// </summary>
        /// <returns>The Givens rotations of Q and the sorted rotation planes of Dï뾽Tï뾽D.</returns>
        public (GivensRotation[], GivensRotationPlane[]) GetGivensRotationsAndPlanes()
        {
            var n = Dimensions;
            var t = QuasiTriangularMatrix;

            // Q = Gï뾽D: G a product of Givens rotations, D a diagonal signature of ï뾽1
            var (rotations, signatureD) = SchurVectors.FactorizeOrthogonalMatrix();

            var planes = new List<GivensRotationPlane>();

            // walk the diagonal; a non-zero sub-diagonal entry starts an elementary 2ï뾽2 block
            var i = 0;
            while (i < n)
            {
                if (i + 1 < n && t[i + 1, i] != 0.0)
                {
                    // canonical block of Dï뾽Tï뾽D: the off-diagonal entry of block i is t[i, i+1]ï뾽dᵢï뾽dᵢ⃯뾽⃯뾽
                    var omega = t[i, i + 1] * signatureD[i] * signatureD[i + 1];

                    if (Math.Abs(omega) > Tolerance)
                        planes.Add(new GivensRotationPlane(i, i + 1, omega));

                    i += 2;
                }
                else
                {
                    i++;
                }
            }

            return (
                rotations.ToArray(),
                planes.OrderByDescending(p => Math.Abs(p.Omega)).ToArray()
            );
        }

        /// <summary>
        /// Converts this dense Schur result into the result type of the sparse skew-symmetric Schur
        /// pipeline, marked as a fallback. Builds the canonical sparse skew-symmetric matrix from the
        /// elementary 2ï뾽2 blocks of Dï뾽Tï뾽D (ϯ뾽 = T[i, i+1]ï뾽dᵢï뾽dᵢ⃯뾽⃯뾽 for each block with T[i+1, i] ≠ 0 and
        /// |ϯ뾽| > Tolerance), records the pairing of block indices, and computes the norm-preservation
        /// and (optionally) the Frobenius recovery error against <paramref name="input"/>.
        /// </summary>
        /// <param name="input">The original sparse skew-symmetric matrix.</param>
        /// <param name="options">Options of the sparse pipeline; only <c>ValidateRecovery</c> is consulted.</param>
        /// <returns>A <see cref="SparseSkewSymmetricMatrixSchurReduction.Result"/> with <c>UsedFallback = true</c>.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="input"/> or <paramref name="options"/> is null.</exception>
        public SparseSkewSymmetricMatrixSchurReduction.Result ToSparseSkewSymmetricResult(SparseSkewSymmetricMatrix input, SparseSkewSymmetricMatrixSchurReduction.Config options)
        {
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(options);

            var n = Dimensions;
            var t = QuasiTriangularMatrix;

            var canonical = new SparseSkewSymmetricMatrix(n);
            var planes = new List<GivensRotationPlane>();
            var pair = new int[n];
            Array.Fill(pair, -1);

            var (rotations, signatureD) = SchurVectors.FactorizeOrthogonalMatrix();

            // walk the elementary 2ï뾽2 blocks (not the clusters) of T
            var i = 0;
            while (i < n)
            {
                if (i + 1 < n && t[i + 1, i] != 0.0)
                {
                    var row = i;
                    var col = i + 1;
                    var omega = t[row, col] * signatureD[row] * signatureD[col];

                    // store the block as a signed 2ï뾽2 skew entry when it is not negligible
                    if (Math.Abs(omega) > Tolerance)
                    {
                        canonical.SetSigned(row, col, omega);
                        planes.Add(new GivensRotationPlane(row, col, omega));
                    }

                    pair[row] = col;
                    pair[col] = row;
                    i += 2;
                }
                else
                {
                    i++;
                }
            }

            canonical.RemoveSmallTerms(Tolerance * 0.1);
            planes = planes.OrderByDescending(p => Math.Abs(p.Omega)).ToList();

            var finalOffSq = canonical.OffBlockSquared(pair);

            // | ‖canonical‖F − ‖input‖F |: an orthogonal similarity must preserve the Frobenius norm
            var normPreservationError = Math.Abs(
                Math.Sqrt(Math.Max(0.0, canonical.NormSquared())) -
                Math.Sqrt(Math.Max(0.0, input.NormSquared()))
            );

            var recoveryError = double.NaN;
            if (options.ValidateRecovery)
                recoveryError = (GetOriginalMatrix() - input.ToMatrix()).FrobeniusNorm();

            return new SparseSkewSymmetricMatrixSchurReduction.Result
            {
                Success = Success,
                UsedFallback = true,
                Dimension = n,
                Original = input,
                Canonical = canonical,
                Rotations = rotations,
                Planes = planes,
                FinalPairing = pair,
                OffBlockError = Math.Sqrt(finalOffSq),
                NormPreservationError = normPreservationError,
                RecoveryError = recoveryError,
                Message = "Computed via dense RealSchur fallback."
            };
        }
    }

    /// <summary>
    /// Machine epsilon of double precision (2⁻⁵ï뾽 ≈ 2.220446049250313 ï뾽 10⁻ï뾽⁶), used for deflation
    /// and stability thresholds.
    /// </summary>
    private const double SchurMachineEpsilon = 2.220446049250313e-16;


    /// <summary>
    /// Computes the real Schur decomposition A = Qï뾽Tï뾽Qᵀ using the given tolerance as
    /// <see cref="Config.Tolerance"/> (all other settings default).
    /// </summary>
    /// <param name="matrix">The square matrix A to reduce.</param>
    /// <param name="tolerance">Tolerance stored in the configuration of the result.</param>
    /// <returns>The reduction result; check <c>Success</c> before use.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result RealSchur(this RealMatrix matrix, double tolerance)
    {
        return RealSchur(
            matrix,
            new Config { Tolerance = tolerance }
        );
    }

    /// <summary>
    /// Enforces the exact upper quasi-triangular shape of T: zeros every entry below the first
    /// sub-diagonal, then deflates each sub-diagonal entry T[i+1, i] to exactly 0 when
    /// |T[i+1, i]| ≤ ϯ뾽ï뾽(|T[i, i]| + |T[i+1, i+1]|) with ϯ뾽 the machine epsilon.
    /// </summary>
    /// <param name="t">Upper quasi-triangular matrix, modified in place.</param>
    private static void CleanupQuasiTriangularStructure(RealMatrix t)
    {
        var n = t.RowCount;

        // below the first sub-diagonal every entry must be exactly zero
        for (var j = 0; j < n - 2; j++)
            for (var i = j + 2; i < n; i++)
                t[i, j] = 0.0;

        // deflation: a sub-diagonal entry negligible relative to its diagonal neighbours is set to 0,
        // which makes the 1ï뾽1/2ï뾽2 block detection by exact comparison against 0 reliable
        for (var i = 0; i + 1 < n; i++)
        {
            var sub = Math.Abs(t[i + 1, i]);
            if (sub == 0.0) continue;

            var diagonalScale = Math.Abs(t[i, i]) + Math.Abs(t[i + 1, i + 1]);
            if (sub <= SchurMachineEpsilon * diagonalScale)
                t[i + 1, i] = 0.0;
        }
    }

    /// <summary>
    /// Detects the elementary diagonal blocks of T (2ï뾽2 iff T[i+1, i] ≠ 0, otherwise 1ï뾽1) and
    /// clusters them: two clusters are merged whenever any eigenvalue of one lies within
    /// max(ClusteringGapTolerance, 0.1ï뾽max(1, n/20)) of an eigenvalue of the other, compared in the
    /// complex plane and modulo complex conjugation. Merging is repeated until stable, so each
    /// resulting cluster is a contiguous run of blocks with mutually close eigenvalues.
    /// </summary>
    /// <param name="T">Upper quasi-triangular matrix with exactly zero negligible sub-diagonals.</param>
    /// <param name="config">Configuration supplying <c>ClusteringGapTolerance</c>.</param>
    /// <returns>Sizes of the clustered diagonal blocks, top-left to bottom-right.</returns>
    private static List<int> IdentifyAndClusterBlocks(RealMatrix T, Config config)
    {
        var n = T.RowCount;

        var blockSizes = new List<int>();
        var evSets = new List<List<(double real, double imag)>>();

        // pass 1: elementary blocks and one representative eigenvalue per block
        var i = 0;
        while (i < n)
        {
            if (i + 1 < n && T[i + 1, i] != 0.0)
            {
                blockSizes.Add(2);
                evSets.Add([GetBlockEigenvalue(T, i, 2)]);
                i += 2;
            }
            else
            {
                blockSizes.Add(1);
                evSets.Add([GetBlockEigenvalue(T, i, 1)]);
                i++;
            }
        }

        // gap threshold, relaxed for larger dimensions: 0.1 per 20 extra rows
        var dynamicGap = Math.Max(config.ClusteringGapTolerance, 0.1 * Math.Max(1.0, n / 20.0));

        // pass 2: repeat merges until no pair of clusters is close any more
        bool merged;
        do
        {
            merged = false;
            for (var b1 = 0; b1 < blockSizes.Count; b1++)
            {
                for (var b2 = b1 + 1; b2 < blockSizes.Count; b2++)
                {
                    if (ShouldMergeClusters(evSets[b1], evSets[b2], dynamicGap))
                    {
                        // clusters are contiguous index ranges: merging b1 and b2 absorbs every
                        // cluster in between, so the union of eigenvalues is collected as well
                        var newSize = 0;
                        var count = b2 - b1 + 1;

                        for (var k = b1; k <= b2; k++)
                        {
                            newSize += blockSizes[k];
                            if (k != b1)
                                evSets[b1].AddRange(evSets[k]);
                        }

                        blockSizes[b1] = newSize;

                        // drop the absorbed clusters b1+1 .. b2
                        for (var k = 0; k < count - 1; k++)
                        {
                            blockSizes.RemoveAt(b1 + 1);
                            evSets.RemoveAt(b1 + 1);
                        }

                        merged = true;
                        break;
                    }
                }

                if (merged) break;
            }
        } while (merged);

        return blockSizes;

        /// <summary>
        /// Eigenvalue of the diagonal block of size <paramref name="n"/> starting at index
        /// <paramref name="i"/>. For n = 1 it is T[i, i]; for n = 2 the block is
        /// [a b; c d] with a = T[i,i], b = T[i,i+1], c = T[i+1,i], d = T[i+1,i+1] and the result is
        /// ((a + d)/2, ï뾽ï뾽√(−disc)) with disc = (a − d)ï뾽 + 4ï뾽bï뾽c, the imaginary part being 0 when
        /// disc ≥ 0 (only one member of a complex-conjugate pair is reported).
        /// </summary>
        /// <param name="T">Upper quasi-triangular matrix.</param>
        /// <param name="i">Start index of the block.</param>
        /// <param name="n">Block size, 1 or 2.</param>
        /// <returns>The (real, imaginary) eigenvalue pair.</returns>
        static (double real, double imag) GetBlockEigenvalue(RealMatrix T, int i, int n)
        {
            if (n == 1) return (T[i, i], 0.0);

            double a = T[i, i], b = T[i, i + 1], c = T[i + 1, i], d = T[i + 1, i + 1];
            // real part (a + d)/2; discriminant (a − d)ï뾽 + 4bc, negative for a complex pair
            var real = 0.5 * (a + d);
            var disc = (a - d) * (a - d) + 4.0 * b * c;
            var imag = disc < 0 ? 0.5 * Math.Sqrt(-disc) : 0.0;

            return (real, imag);
        }

        /// <summary>
        /// Decides whether two eigenvalue sets should be merged: true when some ϯ뾽⃯뾽 ∈ set1 and
        /// ϯ뾽⃯뾽 ∈ set2 satisfy (ϯ뾽re)ï뾽 + (ϯ뾽im)ï뾽 &lt; toleranceï뾽, where ϯ뾽im is taken both as
        /// im⃯뾽 − im⃯뾽 and im⃯뾽 + im⃯뾽 so that a complex eigenvalue matches its conjugate.
        /// </summary>
        /// <param name="set1">Eigenvalues of the first cluster.</param>
        /// <param name="set2">Eigenvalues of the second cluster.</param>
        /// <param name="tolerance">Eigenvalue gap threshold.</param>
        /// <returns>True when the clusters contain eigenvalues within the gap.</returns>
        static bool ShouldMergeClusters(List<(double real, double imag)> set1, List<(double real, double imag)> set2, double tolerance)
        {
            // squared distances avoid square roots
            var tol2 = tolerance * tolerance;
            foreach (var ev1 in set1)
            {
                foreach (var ev2 in set2)
                {
                    var dr = ev1.real - ev2.real;
                    var dimMinus = ev1.imag - ev2.imag;
                    var dimPlus = ev1.imag + ev2.imag;

                    var dist1 = dr * dr + dimMinus * dimMinus;
                    var dist2 = dr * dr + dimPlus * dimPlus;

                    if (dist1 < tol2 || dist2 < tol2) return true;
                }
            }

            return false;
        }
    }


    /// <summary>
    /// Exchanges the adjacent 1ï뾽1 diagonal blocks at (p, p) and (p+1, p+1) of T by an orthogonal
    /// similarity with a Givens rotation G in the (p, p+1) plane: with x = T[p, p+1] and
    /// scale = T[p, p] − T[p+1, p+1], the rotation uses c = x/√(xï뾽 + scaleï뾽),
    /// s = −scale/√(xï뾽 + scaleï뾽), chosen so that the transformed matrix Gᵀï뾽Tï뾽G has
    /// T[p+1, p] = 0, and the two eigenvalues appear in swapped order. When Q is non-null its
    /// columns p and p+1 are updated as well (Q ⇯뾽 Qï뾽G). Nothing is done when
    /// max(|x|, |scale|) ≤ tolerance, i.e. when the two eigenvalues coincide and the rotation
    /// is degenerate.
    /// </summary>
    /// <param name="T">Upper quasi-triangular matrix, modified in place.</param>
    /// <param name="Q">Accumulated orthogonal transform, updated in place; may be null.</param>
    /// <param name="p">Index of the first 1ï뾽1 block.</param>
    /// <param name="tolerance">Degeneracy tolerance below which the swap is skipped.</param>
    private static void Swap1x1(RealMatrix T, RealMatrix Q, int p, double tolerance)
    {
        var t11 = T[p, p];
        var t12 = T[p, p + 1];
        var t22 = T[p + 1, p + 1];

        var x     = t12;
        var scale = t11 - t22;

        // degenerate case: equal eigenvalues, the annihilating rotation is undefined
        var maxAbs = Math.Max(Math.Abs(x), Math.Abs(scale));
        if (maxAbs <= tolerance)
            return;

        // ‖(x, scale)‖ computed with pre-scaling to avoid overflow/underflow in the squares
        var xR = x     / maxAbs;
        var sR = scale / maxAbs;
        var norm = maxAbs * Math.Sqrt(xR * xR + sR * sR);

        var c =  x      / norm;
        var s = -scale  / norm;

        // rows p, p+1 (columns p onward): T ⇯뾽 Gᵀï뾽T restricted to the rotation plane
        for (var j = p; j < T.ColumnCount; j++)
        {
            var t0 = T[p,     j];
            var t1 = T[p + 1, j];
            T[p,     j] =  c * t0 + s * t1;
            T[p + 1, j] = -s * t0 + c * t1;
        }

        // columns p, p+1 (rows up to the first sub-diagonal of the block): T ⇯뾽 Tï뾽G
        var maxRow = Math.Min(p + 2, T.RowCount);
        for (var i = 0; i < maxRow; i++)
        {
            var t0 = T[i, p];
            var t1 = T[i, p + 1];
            T[i, p]     =  c * t0 + s * t1;
            T[i, p + 1] = -s * t0 + c * t1;
        }

        if (Q != null)
        {
            for (var i = 0; i < Q.RowCount; i++)
            {
                var q0 = Q[i, p];
                var q1 = Q[i, p + 1];
                Q[i, p]     =  c * q0 + s * q1;
                Q[i, p + 1] = -s * q0 + c * q1;
            }
        }

        T[p + 1, p] = 0.0;
    }

    /// <summary>
    /// Solves the Sylvester equation T11ï뾽X − Xï뾽T22 = −T12, where T11 (pSizeï뾽pSize), T12 and T22
    /// (qSizeï뾽qSize) are the blocks of the dimï뾽dim window stored row-major in <paramref name="localT"/>,
    /// and writes M = [X; I] ((pSize + qSize) ï뾽 qSize, row-major) into <paramref name="M"/>. The
    /// pSizeï뾽qSize unknowns are stacked column-wise (index i + jï뾽pSize) into a dense linear system
    /// solved by Gaussian elimination with partial pivoting. When the largest pivot falls below
    /// <paramref name="tolerance"/> the equation is treated as singular (T11 and T22 share an
    /// eigenvalue) and X = 0 is used as a fallback.
    /// </summary>
    /// <param name="localT">Row-major dimï뾽dim window containing T11, T12 and T22.</param>
    /// <param name="M">Output buffer, cleared and filled with [X; I].</param>
    /// <param name="pSize">Row/column count of T11.</param>
    /// <param name="qSize">Row/column count of T22.</param>
    /// <param name="dim">pSize + qSize, the storage dimension of <paramref name="localT"/>.</param>
    /// <param name="tolerance">Pivot threshold below which the system is declared singular.</param>
    private static void SolveSylvesterInline(
        Span<double> localT,
        Span<double> M,
        int pSize,
        int qSize,
        int dim,
        double tolerance)
    {
        var sysDim = pSize * qSize;
        Span<double> A = stackalloc double[sysDim * sysDim];
        Span<double> b = stackalloc double[sysDim];

        // assemble the Kronecker system: entry (i, j) of the equation reads
        // ϯ뾽⃯뾽 T11[i,k]ï뾽X[k,j] − ϯ뾽⃯뾽 X[i,l]ï뾽T22[l,j] = −T12[i,j],
        // so A[(i + jï뾽pSize), (k + lï뾽pSize)] = ϯ뾽ⱼ⃯뾽ï뾽T11[i,k] − ϯ뾽ᵢ⃯뾽ï뾽T22[l,j]
        for (var j = 0; j < qSize; j++)
        {
            for (var i = 0; i < pSize; i++)
            {
                var eqIdx = i + j * pSize;

                b[eqIdx] = -localT[i * dim + (pSize + j)];

                for (var l = 0; l < qSize; l++)
                {
                    for (var k = 0; k < pSize; k++)
                    {
                        var varIdx = k + l * pSize;
                        var coef = 0.0;
                        if (j == l) coef += localT[i * dim + k];
                        if (i == k) coef -= localT[(pSize + l) * dim + (pSize + j)];
                        A[eqIdx * sysDim + varIdx] = coef;
                    }
                }
            }
        }

        // Gaussian elimination with partial pivoting; a tiny pivot means the Sylvester equation
        // is singular (ϯ뾽(T11) ∩ ϯ뾽(T22) ≠ ∅), in which case X = 0 is returned
        for (var k = 0; k < sysDim; k++)
        {
            var pivotRow = k;
            var maxVal = Math.Abs(A[k * sysDim + k]);

            for (var i = k + 1; i < sysDim; i++)
            {
                var val = Math.Abs(A[i * sysDim + k]);
                if (val > maxVal)
                {
                    maxVal = val;
                    pivotRow = i;
                }
            }

            if (maxVal < tolerance)
            {
                M.Clear();
                for (var j = 0; j < qSize; j++)
                    M[(pSize + j) * qSize + j] = 1.0;
                return;
            }

            if (pivotRow != k)
            {
                for (var j = k; j < sysDim; j++)
                {
                    var temp = A[k * sysDim + j];
                    A[k * sysDim + j] = A[pivotRow * sysDim + j];
                    A[pivotRow * sysDim + j] = temp;
                }
                var tempB = b[k];
                b[k] = b[pivotRow];
                b[pivotRow] = tempB;
            }

            for (var i = k + 1; i < sysDim; i++)
            {
                var factor = A[i * sysDim + k] / A[k * sysDim + k];
                for (var j = k + 1; j < sysDim; j++)
                    A[i * sysDim + j] -= factor * A[k * sysDim + j];
                b[i] -= factor * b[k];
            }
        }

        // back substitution on the upper-triangular system
        for (var i = sysDim - 1; i >= 0; i--)
        {
            var sum = 0.0;
            for (var j = i + 1; j < sysDim; j++)
                sum += A[i * sysDim + j] * b[j];
            b[i] = (b[i] - sum) / A[i * sysDim + i];
        }

        // pack the solution as M = [X; I]: X in the first pSize rows, identity below
        M.Clear();
        for (var j = 0; j < qSize; j++)
        {
            for (var i = 0; i < pSize; i++)
            {
                M[i * qSize + j] = b[i + j * pSize];
            }
            M[(pSize + j) * qSize + j] = 1.0;
        }
    }

    /// <summary>
    /// Applies the block exchange transform Z (dimï뾽dim, row-major in <paramref name="Z"/>) to the
    /// window starting at <paramref name="pStart"/>: T ⇯뾽 Zᵀï뾽Tï뾽Z and Q ⇯뾽 Qï뾽Z. Row updates touch
    /// columns pStart..n−1 only and column updates touch rows 0..min(pStart + dim + 1, n) only,
    /// which is exactly where the quasi-triangular structure allows non-zero entries.
    /// </summary>
    /// <param name="T">Quasi-triangular matrix, modified in place.</param>
    /// <param name="Q">Accumulated orthogonal transform, modified in place; may be null.</param>
    /// <param name="Z">Row-major dimï뾽dim exchange transform.</param>
    /// <param name="pStart">Start index of the window.</param>
    /// <param name="dim">Size of the window.</param>
    private static void ApplyTransformation(RealMatrix T, RealMatrix Q, Span<double> Z, int pStart, int dim)
    {
        var n = T.RowCount;
        Span<double> temp = stackalloc double[dim];

        // left multiplication: rows pStart..pStart+dim−1, restricted to columns pStart..n−1
        for (var j = pStart; j < n; j++)
        {
            for (var i = 0; i < dim; i++) temp[i] = T[pStart + i, j];
            for (var i = 0; i < dim; i++)
            {
                var sum = 0.0;
                for (var k = 0; k < dim; k++) sum += Z[k * dim + i] * temp[k];
                T[pStart + i, j] = sum;
            }
        }

        // right multiplication: columns pStart..pStart+dim−1, rows 0..min(pStart+dim+1, n)
        var maxRow = Math.Min(pStart + dim + 1, n);
        for (var i = 0; i < maxRow; i++)
        {
            for (var j = 0; j < dim; j++) temp[j] = T[i, pStart + j];
            for (var j = 0; j < dim; j++)
            {
                var sum = 0.0;
                for (var k = 0; k < dim; k++) sum += temp[k] * Z[k * dim + j];
                T[i, pStart + j] = sum;
            }
        }

        if (Q != null)
        {
            for (var i = 0; i < n; i++)
            {
                for (var j = 0; j < dim; j++) temp[j] = Q[i, pStart + j];
                for (var j = 0; j < dim; j++)
                {
                    var sum = 0.0;
                    for (var k = 0; k < dim; k++) sum += temp[k] * Z[k * dim + j];
                    Q[i, pStart + j] = sum;
                }
            }
        }
    }


    /// <summary>
    /// Solves the Sylvester equation T11ï뾽X − Xï뾽T22 = RHS column-block by column-block, exploiting
    /// that T22 is upper quasi-triangular: column k (or the pair k, k+1 for a 2ï뾽2 block of T22)
    /// is determined from the already computed columns j &lt; k by moving Xï뾽T22 to the right-hand
    /// side. Each block reduces to a dense mï뾽m or 2mï뾽2m linear system solved by LU with an
    /// SVD-based truncated pseudo-inverse fallback.
    /// </summary>
    /// <param name="T11">mï뾽m coefficient matrix (general, not necessarily triangular).</param>
    /// <param name="T22">nï뾽n coefficient matrix; must be upper quasi-triangular.</param>
    /// <param name="RHS">mï뾽n right-hand side.</param>
    /// <param name="tolerance">Pivot/singularity tolerance, floored at 10⁻ï뾽⁵.</param>
    /// <returns>The mï뾽n solution X; zero when m = 0 or n = 0.</returns>
    /// <exception cref="ArgumentNullException">Thrown when any argument is null.</exception>
    /// <exception cref="ArgumentException">Thrown when T11, T22 are not square or RHS has inconsistent dimensions.</exception>
    public static RealMatrix SolveSylvester(RealMatrix T11, RealMatrix T22, RealMatrix RHS, double tolerance = 1e-14)
    {
        if (T11 is null) throw new ArgumentNullException(nameof(T11));
        if (T22 is null) throw new ArgumentNullException(nameof(T22));
        if (RHS is null) throw new ArgumentNullException(nameof(RHS));

        var m = T11.RowCount;
        var n = T22.RowCount;

        if (T11.ColumnCount != m || T22.ColumnCount != n)
            throw new ArgumentException("T11 and T22 must be square.");

        if (RHS.RowCount != m || RHS.ColumnCount != n)
            throw new ArgumentException("RHS dimensions are inconsistent.");

        var X = DenseMatrix.Create(m, n, 0.0);

        if (m == 0 || n == 0)
            return X;

        var effectiveTolerance = Math.Max(tolerance, 1e-15);

        // reusable mï뾽m system matrix: a copy of T11 with a diagonal shift applied and undone per column
        var lhs1 = DenseMatrix.Create(m, m, 0.0);

        for (var r = 0; r < m; r++)
        {
            for (var c = 0; c < m; c++)
                lhs1[r, c] = T11[r, c];
        }

        var rhsK = Vector<double>.Build.Dense(m);
        var rhsK1 = Vector<double>.Build.Dense(m);

        var lhs2 = DenseMatrix.Create(0, 0, 0);
        var b2 = Vector<double>.Build.Dense(0);

        var k = 0;

        while (k < n)
        {
            // a 2ï뾽2 block of T22 starts at k iff the sub-diagonal entry is non-negligible
            var is2X2 = k + 1 < n && Math.Abs(T22[k + 1, k]) > effectiveTolerance;

            if (!is2X2)
            {
                // 1ï뾽1 case: (T11 − T22[k,k]ï뾽I)ï뾽x⃯뾽 = RHS[:,k] + ϯ뾽ⱼ (j = 0..k−1) xⱼï뾽T22[j,k]
                for (var i = 0; i < m; i++)
                    rhsK[i] = RHS[i, k];

                for (var j = 0; j < k; j++)
                {
                    var t22_jk = T22[j, k];

                    if (Math.Abs(t22_jk) <= double.Epsilon)
                        continue;

                    for (var i = 0; i < m; i++)
                        rhsK[i] += X[i, j] * t22_jk;
                }

                // shift the diagonal: lhs1 ⇯뾽 T11 − T22[k,k]ï뾽I
                var t22_kk = T22[k, k];

                for (var i = 0; i < m; i++)
                    lhs1[i, i] -= t22_kk;

                var xK = SolveLinearSystem(lhs1, rhsK, effectiveTolerance);
                X.SetColumn(k, xK);

                // restore lhs1 for the next column
                for (var i = 0; i < m; i++)
                    lhs1[i, i] += t22_kk;

                k++;
            }
            else
            {
                // 2ï뾽2 case: build the 2mï뾽2m system diag(T11, T11) − [[aï뾽I, cï뾽I], [bï뾽I, dï뾽I]]
                // once, with [a b; c d] the 2ï뾽2 block of T22; the block entries are subtracted and
                // re-added per block so the structure can be reused
                if (lhs2.RowCount == 0)
                {
                    lhs2 = DenseMatrix.Create(2 * m, 2 * m, 0.0);

                    for (var r = 0; r < m; r++)
                    {
                        for (var c1 = 0; c1 < m; c1++)
                        {
                            var value = T11[r, c1];
                            lhs2[r, c1] = value;
                            lhs2[r + m, c1 + m] = value;
                        }
                    }

                    b2 = Vector<double>.Build.Dense(2 * m);
                }

                for (var i = 0; i < m; i++)
                {
                    rhsK[i] = RHS[i, k];
                    rhsK1[i] = RHS[i, k + 1];
                }

                for (var j = 0; j < k; j++)
                {
                    var t22_jk = T22[j, k];
                    var t22_jk1 = T22[j, k + 1];

                    if (Math.Abs(t22_jk) <= double.Epsilon &&
                        Math.Abs(t22_jk1) <= double.Epsilon)
                    {
                        continue;
                    }

                    for (var i = 0; i < m; i++)
                    {
                        var x_ij = X[i, j];
                        rhsK[i] += x_ij * t22_jk;
                        rhsK1[i] += x_ij * t22_jk1;
                    }
                }

                double a = T22[k, k];
                double b = T22[k, k + 1];
                double c = T22[k + 1, k];
                double d = T22[k + 1, k + 1];

                for (var i = 0; i < m; i++)
                {
                    b2[i] = rhsK[i];
                    b2[i + m] = rhsK1[i];

                    lhs2[i, i] -= a;
                    lhs2[i, i + m] = -c;

                    lhs2[i + m, i] = -b;
                    lhs2[i + m, i + m] -= d;
                }

                var x2 = SolveLinearSystem(lhs2, b2, effectiveTolerance);

                for (var i = 0; i < m; i++)
                {
                    X[i, k] = x2[i];
                    X[i, k + 1] = x2[i + m];

                    // restore the block structure of lhs2 for the next 2ï뾽2 block
                    lhs2[i, i] += a;
                    lhs2[i, i + m] = 0.0;

                    lhs2[i + m, i] = 0.0;
                    lhs2[i + m, i + m] += d;
                }

                k += 2;
            }
        }

        return X;


        /// <summary>
        /// Solves the square linear system Aï뾽x = b by MathNet's LU solver; when that fails or
        /// produces non-finite values, falls back to a truncated-SVD pseudo-inverse
        /// x = Vï뾽ϯ뾽⁺ï뾽Uᵀï뾽b with singular values below max(tolerance, toleranceï뾽ϯ뾽_max) treated as zero.
        /// </summary>
        /// <param name="A">Square coefficient matrix.</param>
        /// <param name="b">Right-hand side.</param>
        /// <param name="tolerance">Relative singular-value cut-off.</param>
        /// <returns>The solution, or the pseudo-inverse solution when A is singular.</returns>
        static Vector<double> SolveLinearSystem(RealMatrix A, Vector<double> b, double tolerance)
        {
            try
            {
                var x = A.Solve(b);

                if (x.IsFinite())
                    return x;
            }
            catch
            {
            }

            // SVD fallback: x = Vï뾽y with yᵢ = (Uᵀb)ᵢ / ϯ뾽ᵢ for ϯ뾽ᵢ above the cut-off
            var svd = A.Svd();
            var s = svd.S;
            var columnCount = A.ColumnCount;
            var xFallback = Vector<double>.Build.Dense(columnCount);

            if (s.Count == 0)
                return xFallback;

            var maxS = 0.0;
            for (var i = 0; i < s.Count; i++)
                maxS = Math.Max(maxS, Math.Abs(s[i]));

            var threshold = Math.Max(tolerance, tolerance * maxS);
            var utb = svd.U.Transpose() * b;
            var y = Vector<double>.Build.Dense(s.Count);
            var limit = Math.Min(s.Count, utb.Count);

            for (var i = 0; i < limit; i++)
            {
                if (Math.Abs(s[i]) > threshold)
                    y[i] = utb[i] / s[i];
            }

            return svd.VT.Transpose() * y;
        }
    }


    /// <summary>
    /// Measures the quality of a real Schur decomposition: returns
    /// max( ‖A − Qï뾽Tï뾽Qᵀ‖F / max(‖A‖F, 1), ‖Qï뾽Qᵀ − I‖F ). Returns +∞ when the check cannot be
    /// computed (e.g. dimension mismatch causing an exception).
    /// </summary>
    /// <param name="original">The matrix A the decomposition was computed from.</param>
    /// <param name="Q">Orthogonal matrix of Schur vectors.</param>
    /// <param name="T">Upper quasi-triangular matrix.</param>
    /// <returns>The larger of the relative reconstruction error and the orthogonality error.</returns>
    public static double ValidateRealSchurDecomposition(this RealMatrix original, RealMatrix Q, RealMatrix T)
    {
        try
        {
            // reconstruction residual, relative to a norm floor of 1
            var reconstructed = Q * T * Q.Transpose();
            var reconstructionError = (original - reconstructed).FrobeniusNorm();

            var identity = DenseMatrix.CreateIdentity(Q.RowCount);
            var QtQ = Q * Q.Transpose();
            var orthogonalityError = (QtQ - identity).FrobeniusNorm();

            double originalNorm = Math.Max(original.FrobeniusNorm(), 1.0);
            double relativeReconstructionError = reconstructionError / originalNorm;

            return Math.Max(relativeReconstructionError, orthogonalityError);
        }
        catch
        {
            return double.PositiveInfinity;
        }
    }

    /// <summary>
    /// Heuristic condition estimate for a matrix that should be orthogonal: returns 1 when
    /// ‖QᵀQ − I‖F &lt; <paramref name="tolerance"/>, otherwise 1 + ‖QᵀQ − I‖F ï뾽 10ï뾽ï뾽, and 10ï뾽⁵
    /// when the computation throws. This is a penalty score, not a true condition number.
    /// </summary>
    /// <param name="matrixQ">The matrix to assess.</param>
    /// <param name="tolerance">Orthogonality tolerance.</param>
    /// <returns>The estimated condition value.</returns>
    public static double EstimateOrthogonalMatrixCondition(this RealMatrix matrixQ, double tolerance)
    {
        int n = matrixQ.RowCount;
        try
        {
            var QtQ = matrixQ.Transpose() * matrixQ;
            var identity = DenseMatrix.CreateIdentity(n);
            var orthogonalityError = (QtQ - identity).FrobeniusNorm();

            if (orthogonalityError < tolerance)
            {
                return 1.0;
            }
            return 1.0 + orthogonalityError * 1e12;
        }
        catch
        {
            return 1e15;
        }
    }


    /// <summary>
    /// Returns the sizes (1 or 2) of the elementary diagonal blocks of an upper quasi-triangular
    /// matrix, top-left to bottom-right. A 2ï뾽2 block starts at i iff T[i+1, i] ≠ 0, an exact test
    /// that is valid for the output of <see cref="RealSchur(RealMatrix, Config)"/> because
    /// negligible sub-diagonal entries have been deflated to exact zeros.
    /// </summary>
    /// <param name="quasiTriangularMatrix">Upper quasi-triangular matrix.</param>
    /// <returns>List of block sizes whose sum equals the matrix dimension.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="quasiTriangularMatrix"/> is null.</exception>
    public static List<int> GetElementaryBlockSizes(RealMatrix quasiTriangularMatrix)
    {
        ArgumentNullException.ThrowIfNull(quasiTriangularMatrix);

        var n = quasiTriangularMatrix.RowCount;
        var sizes = new List<int>(n);

        var i = 0;
        while (i < n)
        {
            // non-zero sub-diagonal entry: the diagonal entry belongs to a 2ï뾽2 block
            if (i + 1 < n && quasiTriangularMatrix[i + 1, i] != 0.0)
            {
                sizes.Add(2);
                i += 2;
            }
            else
            {
                sizes.Add(1);
                i++;
            }
        }

        return sizes;
    }

    /// <summary>
    /// Computes the real Schur decomposition A = Qï뾽Tï뾽Qᵀ of a square matrix. The core iteration
    /// (Householder reduction to upper Hessenberg form followed by the Francis implicit double-shift
    /// QR iteration with deflation) is performed by ALGLIB's <c>rmatrixschur</c>, which returns the
    /// upper quasi-triangular T (1ï뾽1 and 2ï뾽2 diagonal blocks) and the accumulated orthogonal Q. If
    /// the iteration fails, up to two retries are made on a randomly rotated copy B = Pï뾽Aï뾽P with
    /// P = I − 2wwᵀ a Householder reflection built from a seeded random unit vector; since P is
    /// symmetric and orthogonal, B = Q′ï뾽Tï뾽Q′ᵀ implies A = (Pï뾽Q′)ï뾽Tï뾽(Pï뾽Q′)ᵀ, so Q′ is corrected by a
    /// left multiplication with P. The result is then cleaned (negligible sub-diagonals set to zero)
    /// and its diagonal blocks are detected and clustered.
    /// </summary>
    /// <param name="matrix">The square matrix A; must be finite.</param>
    /// <param name="config">Tolerances and settings of the reduction.</param>
    /// <returns>The reduction result; <c>Success</c> reports whether the Schur iteration converged.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="matrix"/> or <paramref name="config"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="matrix"/> contains NaN or infinity.</exception>
    public static Result RealSchur(this RealMatrix matrix, Config config)
    {
        ArgumentNullException.ThrowIfNull(matrix);
        ArgumentNullException.ThrowIfNull(config);

        var n = matrix.Size();

        if (!matrix.IsFinite())
            throw new ArgumentException("Matrix contains NaN or infinity.", nameof(matrix));

        var quasiTriangularArray = matrix.ToArray();
        var schurVectorsArray = new double[n, n];

        // core step: ALGLIB reduces A to upper Hessenberg form and iterates (Francis double-shift QR
        // with deflation) until T is upper quasi-triangular, accumulating Q with A = Qï뾽Tï뾽Qᵀ
        var success = alglib.schur.rmatrixschur(ref quasiTriangularArray, n, ref schurVectorsArray, alglib.parallel);

        // retry on failure: a random orthogonal similarity B = Pï뾽Aï뾽P changes the iteration path
        // without changing the spectrum; P = I − 2wwᵀ is symmetric orthogonal, so from
        // B = Q′ï뾽Tï뾽Q′ᵀ it follows that A = (Pï뾽Q′)ï뾽Tï뾽(Pï뾽Q′)ᵀ
        for (var attempt = 0; !success && attempt < 2 && n > 1; attempt++)
        {
            var w = CreateRandomUnitVector(n, 0x5EED + attempt);

            quasiTriangularArray = matrix.ToArray();
            ApplyHouseholderFromLeft(quasiTriangularArray, w);
            ApplyHouseholderFromRight(quasiTriangularArray, w);

            schurVectorsArray = new double[n, n];
            success = alglib.schur.rmatrixschur(ref quasiTriangularArray, n, ref schurVectorsArray, alglib.parallel);

            if (success)
                ApplyHouseholderFromLeft(schurVectorsArray, w);
        }

        var schurVectors = schurVectorsArray.ToMathNetDenseMatrix();
        var quasiTriangularMatrix = quasiTriangularArray.ToMathNetDenseMatrix();

        // deflate negligible sub-diagonals so the block structure is exact
        CleanupQuasiTriangularStructure(quasiTriangularMatrix);

        var blocks = IdentifyAndClusterBlocks(quasiTriangularMatrix, config);
        return new Result(config, success, schurVectors, quasiTriangularMatrix, blocks);

        /// <summary>
        /// Generates a deterministic pseudo-random unit vector w ∈ ℝⁿ with entries uniform in
        /// [−ï뾽, ï뾽), normalized so that ‖w‖⃯뾽 = 1.
        /// </summary>
        /// <param name="size">Length of the vector.</param>
        /// <param name="seed">Seed of the generator.</param>
        /// <returns>The unit vector w.</returns>
        static double[] CreateRandomUnitVector(int size, int seed)
        {
            var random = new Random(seed);
            var w = new double[size];
            var normSq = 0.0;

            // entries in [−ï뾽, ï뾽), accumulating ‖w‖ï뾽 for the normalization
            for (var i = 0; i < size; i++)
            {
                w[i] = random.NextDouble() - 0.5;
                normSq += w[i] * w[i];
            }

            var invNorm = 1.0 / Math.Sqrt(normSq);
            for (var i = 0; i < size; i++)
                w[i] *= invNorm;

            return w;
        }

        /// <summary>
        /// Applies the Householder reflection P = I − 2wwᵀ from the left: a ⇯뾽 Pï뾽a, column by column,
        /// using a ⇯뾽 a − 2w(wᵀa).
        /// </summary>
        /// <param name="a">Matrix, modified in place.</param>
        /// <param name="w">Unit vector defining the reflection.</param>
        static void ApplyHouseholderFromLeft(double[,] a, double[] w)
        {
            var rows = a.GetLength(0);
            var cols = a.GetLength(1);

            for (var j = 0; j < cols; j++)
            {
                var dot = 0.0;
                for (var i = 0; i < rows; i++) dot += w[i] * a[i, j];

                dot *= 2.0;
                for (var i = 0; i < rows; i++) a[i, j] -= dot * w[i];
            }
        }

        /// <summary>
        /// Applies the Householder reflection P = I − 2wwᵀ from the right: a ⇯뾽 aï뾽P, row by row,
        /// using a ⇯뾽 a − 2(aï뾽w)wᵀ.
        /// </summary>
        /// <param name="a">Matrix, modified in place.</param>
        /// <param name="w">Unit vector defining the reflection.</param>
        static void ApplyHouseholderFromRight(double[,] a, double[] w)
        {
            var rows = a.GetLength(0);
            var cols = a.GetLength(1);

            for (var i = 0; i < rows; i++)
            {
                var dot = 0.0;
                for (var j = 0; j < cols; j++) dot += a[i, j] * w[j];

                dot *= 2.0;
                for (var j = 0; j < cols; j++) a[i, j] -= dot * w[j];
            }
        }
    }

    /// <summary>
    /// Reorders the real Schur decomposition A = Qï뾽Tï뾽Qᵀ so that the selected diagonal blocks come
    /// first on the diagonal of T, preserving their relative order: the result satisfies
    /// A = Q_newï뾽T_newï뾽Q_newᵀ, and the leading columns of Q_new span the invariant subspace of the
    /// selected blocks. Blocks are the elementary ones of T (2ï뾽2 iff T[i+1, i] ≠ 0); a block is
    /// selected iff the flag at its first index is set. Each selected block is bubbled to its target
    /// position by a sequence of adjacent block exchanges. The inputs are not mutated.
    /// </summary>
    /// <param name="T">Upper quasi-triangular factor.</param>
    /// <param name="Q">Orthogonal factor of the Schur vectors.</param>
    /// <param name="select">Per-index selection flags (length n).</param>
    /// <param name="tolerance">Degeneracy tolerance of the elementary exchanges, floored at 10⁻ï뾽⁵.</param>
    /// <returns>The reordered pair (Schur vectors, quasi-triangular matrix).</returns>
    /// <exception cref="ArgumentNullException">Thrown when any argument is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the dimensions are inconsistent or T, Q are not finite.</exception>
    /// <exception cref="InvalidOperationException">Thrown when an exchange is numerically unstable (blocks with (nearly) equal eigenvalues).</exception>
    public static (RealMatrix SchurVectors, RealMatrix QuasiTriangularMatrix) OrderRealSchur(this RealMatrix T, RealMatrix Q, bool[] select, double tolerance)
    {
        ArgumentNullException.ThrowIfNull(T);
        ArgumentNullException.ThrowIfNull(Q);
        ArgumentNullException.ThrowIfNull(select);

        var n = T.RowCount;

        if (T.ColumnCount != n || Q.RowCount != n || Q.ColumnCount != n || select.Length != n)
            throw new ArgumentException("Inconsistent dimensions in Schur reordering.");

        if (!T.IsFinite() || !Q.IsFinite())
            throw new ArgumentException("Schur input contains NaN or infinity.");

        // work on copies: the inputs are never mutated
        var currentT = T.Clone();
        var currentQ = Q.Clone();

        if (n == 0)
            return (currentQ, currentT);

        var effectiveTolerance = Math.Max(tolerance, 1e-15);

        var blockSizes = GetElementaryBlockSizes(currentT);
        var blockCount = blockSizes.Count;

        // per-block bookkeeping: start index, selection flag (taken from the first index of the block)
        var blockStarts = new int[blockCount];
        var blockSelected = new bool[blockCount];
        var selectedBlockCount = 0;

        for (int b = 0, start = 0; b < blockCount; start += blockSizes[b], b++)
        {
            blockStarts[b] = start;
            blockSelected[b] = select[start];
            if (blockSelected[b]) selectedBlockCount++;
        }

        // nothing to do when no block or every block is selected
        if (selectedBlockCount == 0 || selectedBlockCount == blockCount)
            return (currentQ, currentT);

        var targetPosition = 0;

        // bubble each selected block left to the next free leading position
        for (var i = 0; i < blockCount; i++)
        {
            if (!blockSelected[i])
                continue;

            for (var j = i; j > targetPosition; j--)
            {
                var idx1 = blockStarts[j - 1];
                var n1 = blockSizes[j - 1];
                var n2 = blockSizes[j];

                SwapAdjacentBlocks(currentT, currentQ, idx1, n1, n2, effectiveTolerance);

                // mirror the exchange in the bookkeeping arrays
                (blockSizes[j - 1], blockSizes[j]) = (n2, n1);
                (blockSelected[j - 1], blockSelected[j]) = (blockSelected[j], blockSelected[j - 1]);
                blockStarts[j] = idx1 + n2;
            }

            targetPosition++;
        }

        // rounding residue below the first sub-diagonal is cleared; the structure is exact again
        for (var j = 0; j < n - 2; j++)
            for (var i = j + 2; i < n; i++)
                currentT[i, j] = 0.0;

        return (currentQ, currentT);
    }

    /// <summary>
    /// Exchanges the adjacent Schur blocks T11 (pSizeï뾽pSize, at index <paramref name="pStart"/>) and
    /// T22 (qSizeï뾽qSize) by an orthogonal similarity T ⇯뾽 Zᵀï뾽Tï뾽Z, Q ⇯뾽 Qï뾽Z. The 1ï뾽1/1ï뾽1 case uses a
    /// Givens rotation; otherwise Z is obtained from a Householder QR of M = [X; I] with X the
    /// solution of the Sylvester equation T11ï뾽X − Xï뾽T22 = −T12. Before applying Z, the exchange is
    /// simulated on the dimï뾽dim window and rejected when the resulting lower-left block exceeds
    /// 10ï뾽dimï뾽ϯ뾽ï뾽‖T_window‖F (ϯ뾽 the machine epsilon), i.e. when ϯ뾽(T11) and ϯ뾽(T22) are too close for a
    /// stable exchange; T and Q are then left untouched. Q may be null, in which case only T is updated.
    /// </summary>
    /// <param name="T">Upper quasi-triangular matrix, modified in place on success.</param>
    /// <param name="Q">Accumulated orthogonal transform, modified in place on success; may be null.</param>
    /// <param name="pStart">Start index of the first block.</param>
    /// <param name="pSize">Size of the first block, 1 or 2.</param>
    /// <param name="qSize">Size of the second block, 1 or 2.</param>
    /// <param name="tolerance">Degeneracy tolerance of the Sylvester solve and the 1ï뾽1 exchange.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="T"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a block size is not 1 or 2 or the window exceeds the matrix.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the exchange is numerically unstable.</exception>
    public static void SwapAdjacentBlocks(RealMatrix T, RealMatrix Q, int pStart, int pSize, int qSize, double tolerance)
    {
        ArgumentNullException.ThrowIfNull(T);

        if (pSize is < 1 or > 2 || qSize is < 1 or > 2)
            throw new ArgumentOutOfRangeException(nameof(pSize), "Schur blocks must be 1ï뾽1 or 2ï뾽2.");

        var dim = pSize + qSize;
        if (pStart < 0 || pStart + dim > T.RowCount)
            throw new ArgumentOutOfRangeException(nameof(pStart));

        if (pSize == 1 && qSize == 1)
        {
            Swap1x1(T, Q, pStart, tolerance);
            return;
        }

        // copy the dimï뾽dim window row-major into a stack buffer
        Span<double> localT = stackalloc double[dim * dim];
        Span<double> localZ = stackalloc double[dim * dim];

        for (var i = 0; i < dim; i++)
            for (var j = 0; j < dim; j++)
                localT[i * dim + j] = T[pStart + i, pStart + j];

        ComputeOrthogonalBasisSpan(localT, localZ, pSize, qSize, dim, tolerance);

        // stability test on the window: S = Zᵀï뾽T_wï뾽Z, lower-left qSizeï뾽pSize block of the result
        Span<double> tz = stackalloc double[dim * dim];
        for (var i = 0; i < dim; i++)
            for (var j = 0; j < dim; j++)
            {
                var sum = 0.0;
                for (var k = 0; k < dim; k++) sum += localT[i * dim + k] * localZ[k * dim + j];
                tz[i * dim + j] = sum;
            }

        var windowNormSq = 0.0;
        for (var i = 0; i < dim * dim; i++) windowNormSq += localT[i] * localT[i];

        var residualSq = 0.0;
        for (var r = qSize; r < dim; r++)
            for (var c = 0; c < qSize; c++)
            {
                var sum = 0.0;
                for (var k = 0; k < dim; k++) sum += localZ[k * dim + r] * tz[k * dim + c];
                residualSq += sum * sum;
            }

        // reject the exchange when the would-be zero block is not negligible:
        // ‖S⃯뾽⃯뾽‖F ≤ 10ï뾽dimï뾽ϯ뾽ï뾽‖T_w‖F is required
        var threshold = 10.0 * dim * SchurMachineEpsilon * Math.Sqrt(windowNormSq);
        if (!(Math.Sqrt(residualSq) <= Math.Max(threshold, double.Epsilon)))
            throw new InvalidOperationException(
                $"Schur block exchange at index {pStart} ({pSize}ï뾽{pSize} with {qSize}ï뾽{qSize}) is numerically unstable " +
                "(the blocks have (nearly) equal eigenvalues).");

        ApplyTransformation(T, Q, localZ, pStart, dim);

        // the new lower-left block is zero to rounding (checked above)
        for (var r = pStart + qSize; r < pStart + dim; r++)
            for (var c = pStart; c < pStart + qSize; c++)
                T[r, c] = 0.0;
    }

    /// <summary>
    /// Computes the exchange transform Z of a block swap as the orthogonal factor of a Householder
    /// QR of M = [X; I] (dimï뾽qSize, row-major with stride qSize), where X solves
    /// T11ï뾽X − Xï뾽T22 = −T12 for the blocks of the window <paramref name="localT"/>. The first qSize
    /// columns of Z span range(M), the invariant subspace of the window belonging to ϯ뾽(T22), so
    /// Zᵀï뾽T_wï뾽Z exhibits T22 in the leading position. Z is accumulated as H⃯뾽ï뾽H⃯뾽⋯뾽H_(qSize−1) by
    /// right-multiplying the identity with each reflector.
    /// </summary>
    /// <param name="localT">Row-major dimï뾽dim window containing T11, T12 and T22.</param>
    /// <param name="localZ">Output buffer, overwritten with the row-major dimï뾽dim matrix Z.</param>
    /// <param name="pSize">Size of T11.</param>
    /// <param name="qSize">Size of T22.</param>
    /// <param name="dim">pSize + qSize.</param>
    /// <param name="tolerance">Sylvester pivot threshold.</param>
    private static void ComputeOrthogonalBasisSpan(Span<double> localT, Span<double> localZ, int pSize, int qSize, int dim, double tolerance)
    {
        // Z starts as the identity and accumulates the reflectors by right multiplication
        localZ.Slice(0, dim * dim).Clear();
        for (var i = 0; i < dim; i++) localZ[i * dim + i] = 1.0;

        // M = [X; I], X from the inline Sylvester solve of the window
        Span<double> M = stackalloc double[dim * qSize];
        SolveSylvesterInline(localT, M, pSize, qSize, dim, tolerance);

        Span<double> v = stackalloc double[dim];
        for (var j = 0; j < qSize; j++)
        {
            // ‖x‖ of the pending column segment M[j..dim−1, j]
            var normX = 0.0;
            for (var i = j; i < dim; i++)
            {
                var val = M[i * qSize + j];
                normX += val * val;
            }
            normX = Math.Sqrt(normX);

            // Householder vector v = x + sign(x⃯뾽)ï뾽‖x‖ï뾽eⱼ (sign chosen to avoid cancellation)
            var u1 = M[j * qSize + j];
            var sign = u1 >= 0.0 ? 1.0 : -1.0;

            v.Clear();
            v[j] = u1 + sign * normX;
            for (var i = j + 1; i < dim; i++) v[i] = M[i * qSize + j];

            var vNormSq = 0.0;
            for (var i = j; i < dim; i++) vNormSq += v[i] * v[i];

            // ‖v‖ ≥ ‖x‖ ≥ 1 for the columns of [X; I] after earlier reflections (orthogonal maps keep norms)
            if (vNormSq == 0.0) continue;

            // complete the QR on the remaining columns of M: M ⇯뾽 H_jï뾽M
            for (var col = j + 1; col < qSize; col++)
            {
                var dot = 0.0;
                for (var i = j; i < dim; i++) dot += v[i] * M[i * qSize + col];
                var tau = 2.0 * dot / vNormSq;
                for (var i = j; i < dim; i++) M[i * qSize + col] -= tau * v[i];
            }

            // Z ⇯뾽 Zï뾽H_j  (acts on columns j..dim−1 of every row of Z)
            for (var row = 0; row < dim; row++)
            {
                var dot = 0.0;
                for (var i = j; i < dim; i++) dot += localZ[row * dim + i] * v[i];
                var tau = 2.0 * dot / vNormSq;
                for (var i = j; i < dim; i++) localZ[row * dim + i] -= tau * v[i];
            }
        }
    }
}
