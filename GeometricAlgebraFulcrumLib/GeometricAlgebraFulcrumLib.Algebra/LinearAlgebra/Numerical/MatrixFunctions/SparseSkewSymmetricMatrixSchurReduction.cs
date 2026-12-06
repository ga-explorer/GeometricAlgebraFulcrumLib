using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Orthogonal;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;
// ReSharper disable InconsistentNaming

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions
{
    using RealVector = Vector<double>;
    using RealMatrix = Matrix<double>;
    using RealDenseMatrix = MathNet.Numerics.LinearAlgebra.Double.DenseMatrix;

    /// <summary>
    /// Structure-preserving Schur (canonical plane) decomposition of sparse real
    /// skew-symmetric matrices representing Euclidean bivectors: A = Q·T·Qᵀ, where Q
    /// is orthogonal (a product of Givens rotations) and T is block diagonal with
    /// canonical 2×2 blocks [0, ω; −ω, 0] plus a zero 1×1 block when n is odd.
    /// The reduction uses a Jacobi-like iteration in which each step applies a
    /// compound of two Givens rotations to zero the off-block entries A[p,k] and
    /// A[q,k] of a canonical pair (p, q). Every compound preserves ‖A‖F and
    /// concentrates energy into the blocks by increasing |A[p,q]|.
    /// The full decomposition is computed (all eigenplanes). Schur vector accuracy
    /// degrades for clustered eigenvalues, and a dense real Schur decomposition is
    /// used as a fallback when the sparse iteration does not converge.
    /// </summary>
    public sealed class SparseSkewSymmetricMatrixSchurReduction
    {
        /// <summary>
        /// Tunable parameters for the sparse skew-symmetric Schur reduction.
        /// </summary>
        public sealed class Config
        {
            /// <summary>
            /// Base numerical tolerance; scaled internally by max(1, ‖A‖F) to give the
            /// effective tolerance used for convergence and pruning decisions.
            /// </summary>
            public double Tolerance { get; set; } = Float64Utils.DefaultTolerance;

            /// <summary>
            /// Maximum number of global Jacobi sweeps before the iteration stops.
            /// </summary>
            public int MaxSweeps { get; set; } = 100;

            /// <summary>
            /// Safety limit on the total number of recorded Givens rotations.
            /// </summary>
            public int MaxRotations { get; set; } = 1_000_000;

            /// <summary>
            /// If > 0, only this many largest off-block terms are processed per sweep;
            /// if 0, all off-block terms above the sweep threshold are processed.
            /// </summary>
            public int MaxCandidatesPerSweep { get; set; } = 0;

            /// <summary>
            /// Number of sweeps between periodic greedy re-pairings; a recomputed pairing
            /// is kept only if it lowers the off-block energy.
            /// </summary>
            public int RepairFrequency { get; set; } = 2;

            /// <summary>
            /// Number of consecutive sweeps without sufficient progress before a full
            /// re-pairing of the blocks is forced.
            /// </summary>
            public int MaxStagnantSweeps { get; set; } = 5;

            /// <summary>
            /// Minimum relative decrease (E_before − E_after)/E_before of the off-block
            /// energy E = Σ A[i,j]² over pair[i] ≠ j for a sweep to count as progress.
            /// </summary>
            public double MinRelativeImprovement { get; set; } = 1e-8;

            /// <summary>
            /// Enables validation of the norm-preservation and (optional) recovery invariants.
            /// </summary>
            public bool Validate { get; set; } = true;

            /// <summary>
            /// If true, the original bivector is reconstructed from the final transformed
            /// form and compared against the input; expensive, intended for tests.
            /// </summary>
            public bool ValidateRecovery { get; set; } = false;

            /// <summary>
            /// If true, failure throws; if false, a result with Success = false is returned.
            /// </summary>
            public bool ThrowOnFailure { get; set; } = true;
        }

        /// <summary>
        /// Outcome of the sparse skew-symmetric Schur decomposition A = Q·T·Qᵀ.
        /// </summary>
        public sealed class Result
        {
            /// <summary>
            /// Creates a successful result for a numerically zero input: the canonical
            /// form is the zero matrix, no rotations are needed, and consecutive indices
            /// (0, 1), (2, 3), … are paired; for odd n the last index stays unpaired
            /// (pair[i] = −1, a zero 1×1 block).
            /// </summary>
            /// <param name="input">The numerically zero input matrix.</param>
            /// <param name="options">The configuration; only ValidateRecovery is consulted.</param>
            /// <returns>A result with Success = true and UsedFallback = false.</returns>
            public static Result ZeroResult(SparseSkewSymmetricMatrix input, Config options)
            {
                var n = input.Size;
                var pair = new int[n];

                // All indices start unpaired
                for (var i = 0; i < n; i++)
                    pair[i] = -1;

                // Pair consecutive indices (0, 1), (2, 3), …; an odd trailing index remains -1
                for (var i = 0; i + 1 < n; i += 2)
                {
                    pair[i] = i + 1;
                    pair[i + 1] = i;
                }

                // Canonical form and rotation list are empty; error metrics are exactly 0
                return new Result
                {
                    Success = true,
                    UsedFallback = false,
                    Dimension = n,
                    Original = input,
                    Canonical = new SparseSkewSymmetricMatrix(n),
                    Rotations = [],
                    Planes = [],
                    FinalPairing = pair,
                    OffBlockError = 0.0,
                    NormPreservationError = 0.0,
                    RecoveryError = options.ValidateRecovery ? 0.0 : double.NaN,
                    Message = "Input bivector is numerically zero."
                };
            }
            
            /// <summary>
            /// Converts a dense real Schur result A = Q·T·Qᵀ into the sparse canonical
            /// form. Q is factorized into a sequence of Givens rotations and a residual
            /// signature diagonal D with ±1 entries; each 2×2 quasi-triangular block is
            /// corrected by ω = T[row, col]·D[row]·D[col] because the block seen through
            /// the rotations equals D·T·D; the two rows of every 2×2 block are paired,
            /// and the planes are sorted by |ω| descending.
            /// </summary>
            /// <param name="input">The original input matrix A.</param>
            /// <param name="options">The configuration; only ValidateRecovery is consulted.</param>
            /// <param name="res">A dense real Schur result.</param>
            /// <returns>A result with UsedFallback = true.</returns>
            public static Result FromRealSchurResult(SparseSkewSymmetricMatrix input, Config options, RealSchurReduction.Result res)
            {
                var n = res.Dimensions;
                var canonical = new SparseSkewSymmetricMatrix(n);
                var planes = new List<GivensRotationPlane>();
                var pair = new int[n];
                Array.Fill(pair, -1);

                // Factor Q into Givens rotations and a residual ±1 signature diagonal D
                var (rotations, signatureD) = 
                    res.SchurVectors.FactorizeOrthogonalMatrix();

                // Walk the quasi-triangular blocks; only 2×2 blocks carry a plane ω
                for (var i = 0; i < res.BlockSizes.Count; i++)
                {
                    var blockSize = res.BlockSizes[i];
                    var start = res.BlockStarts[i];

                    if (blockSize == 2)
                    {
                        var row = start;
                        var col = start + 1;
                        
                        // The signature congruence gives T_new = D·T·D, so the block
                        // value is ω = T[row, col]·D[row]·D[col]
                        var omega = res.QuasiTriangularMatrix[row, col] * signatureD[row] * signatureD[col];

                        // Keep the plane only when ω is significant; pair the rows regardless
                        if (Math.Abs(omega) > res.Tolerance)
                        {
                            canonical.SetSigned(row, col, omega);
                            planes.Add(new GivensRotationPlane(row, col, omega));
                        }

                        pair[row] = col;
                        pair[col] = row;
                    }
                }

                // Prune negligible terms, then order planes by |ω| descending
                canonical.RemoveSmallTerms(res.Tolerance * 0.1);
                planes = planes.OrderByDescending(p => Math.Abs(p.Omega)).ToList();

                // Off-block energy of the canonical form and norm check |‖T‖F − ‖A‖F|,
                // which should be 0 since Q is orthogonal
                var finalOffSq = canonical.OffBlockSquared(pair);
                var normPreservationError = Math.Abs(
                    Math.Sqrt(Math.Max(0.0, canonical.NormSquared())) -
                    Math.Sqrt(Math.Max(0.0, input.NormSquared()))
                );

                var recoveryError = double.NaN;
                if (options.ValidateRecovery)
                {
                    // Baseline error of the dense decomposition: ‖Q·T·Qᵀ − A‖F
                    var reconstructed = res.SchurVectors * res.QuasiTriangularMatrix * res.SchurVectors.Transpose();
                    recoveryError = (reconstructed - input.ToMatrix()).FrobeniusNorm();
                }

                return new Result
                {
                    Success = res.Success,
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
            
            
            /// <summary>
            /// True when the sparse reduction converged (and passed validation, if enabled).
            /// </summary>
            public required bool Success { get; init; }

            /// <summary>
            /// Dimension n of the input matrix.
            /// </summary>
            public required int Dimension { get; init; }

            /// <summary>
            /// True when the result was produced by the dense real Schur decomposition
            /// instead of the sparse iteration.
            /// </summary>
            public required bool UsedFallback { get; init; }

            /// <summary>
            /// The original input matrix A.
            /// </summary>
            public required SparseSkewSymmetricMatrix Original { get; init; }

            /// <summary>
            /// The final canonical block-diagonal matrix T = Qᵀ·A·Q in the transformed
            /// coordinate system; only the paired plane terms T[i, pair[i]] are retained.
            /// </summary>
            public required SparseSkewSymmetricMatrix Canonical { get; init; }

            /// <summary>
            /// The accumulated Givens rotations G₁, …, Gₖ. The Schur vectors are
            /// Q = G₁·G₂·…·Gₖ and A = Q·T·Qᵀ (equivalently T = Qᵀ·A·Q).
            /// </summary>
            public required IReadOnlyList<GivensRotation> Rotations { get; init; }

            /// <summary>
            /// The canonical planes (i, j, ω) with ω = T[i, j], sorted by |ω| descending.
            /// </summary>
            public required IReadOnlyList<GivensRotationPlane> Planes { get; init; }

            /// <summary>
            /// The final index pairing that defines the canonical blocks:
            /// pair[i] = j means (i, j) is a 2×2 block; pair[i] = −1 means i is a
            /// zero 1×1 block.
            /// </summary>
            public required IReadOnlyList<int> FinalPairing { get; init; }

            /// <summary>
            /// √(Σ A[i,j]²) over all off-block entries (pair[i] ≠ j) of the final working
            /// matrix; measures how block-diagonal the reduced form is.
            /// </summary>
            public required double OffBlockError { get; init; }

            /// <summary>
            /// |‖T‖F − ‖A‖F|; ideally 0 because every Givens rotation preserves
            /// the Frobenius norm.
            /// </summary>
            public required double NormPreservationError { get; init; }

            /// <summary>
            /// Recovery error ‖Q·T·Qᵀ − A‖F when ValidateRecovery was enabled, otherwise NaN.
            /// </summary>
            public required double RecoveryError { get; init; }

            /// <summary>
            /// Diagnostic message describing a failure or fallback; null on clean success.
            /// </summary>
            public required string? Message { get; init; }

            
            /// <summary>
            /// Computes the dense orthogonal matrix Q of Schur vectors (columns are the
            /// canonical basis vectors) such that A = Q·T·Qᵀ. Q = G₁·G₂·…·Gₖ is built by
            /// right-multiplying the identity with each stored rotation in forward order.
            /// Works directly on the column-major storage so that each right-multiplication
            /// updates two contiguous columns; cost O(k·n).
            /// </summary>
            /// <returns>The n × n matrix Q.</returns>
            public RealDenseMatrix GetSchurVectors()
            {
                var qMatrix = RealDenseMatrix.CreateIdentity(Dimension);
                
                // Underlying column-major array: column c occupies values[c·n … c·n + n − 1]
                var values = qMatrix.Values; 
                var n = Dimension;

                // Build Q = I·G₁·G₂·…·Gₖ: iterating forward and right-multiplying
                // blends columns p and q of Q at every step
                foreach (var r in Rotations)
                {
                    int p = r.RowIndex;
                    int q = r.ColIndex;
                    double c = r.AngleCos;
                    double s = r.AngleSin;

                    // Base offsets of columns p and q in the flat array
                    int pOffset = p * n;
                    int qOffset = q * n;

                    // Right multiplication by G: Col_p ← c·Col_p − s·Col_q,
                    // Col_q ← s·Col_p + c·Col_q
                    for (int i = 0; i < n; i++)
                    {
                        int idxP = pOffset + i;
                        int idxQ = qOffset + i;

                        double mp = values[idxP];
                        double mq = values[idxQ];

                        values[idxP] = c * mp - s * mq;
                        values[idxQ] = s * mp + c * mq;
                    }
                }

                return qMatrix;
            }
            
            /// <summary>
            /// Computes Qᵀ·v, mapping coordinates from the original basis to the
            /// canonical (Schur) basis. Since Qᵀ = Gₖᵀ·…·G₁ᵀ, the rotations are visited
            /// in forward order, each applied with its transposed convention
            /// x ← c·x − s·y, y ← s·x + c·y.
            /// </summary>
            /// <param name="vector">Vector of length Dimension in the original basis.</param>
            /// <returns>A new array holding Qᵀ·v; the input is not modified.</returns>
            /// <exception cref="ArgumentException">Thrown when the vector length ≠ Dimension.</exception>
            public double[] ApplyForwardToVector(double[] vector)
            {
                if (vector.Length != Dimension)
                    throw new ArgumentException("Vector dimension mismatch.");

                // Work on a copy; the input array is left untouched
                var v = (double[])vector.Clone();

                // Forward order: apply G₁ᵀ first, …, Gₖᵀ last
                foreach (var r in Rotations)
                {
                    var x = v[r.RowIndex];
                    var y = v[r.ColIndex];

                    v[r.RowIndex] = r.AngleCos * x - r.AngleSin * y;
                    v[r.ColIndex] = r.AngleSin * x + r.AngleCos * y;
                }

                return v;
            }

            /// <summary>
            /// Computes Qᵀ·v, mapping coordinates from the original basis to the
            /// canonical (Schur) basis, by applying the rotations in forward order with
            /// the transposed convention (see the array overload).
            /// </summary>
            /// <param name="vector">Vector of length Dimension in the original basis.</param>
            /// <returns>A new vector holding Qᵀ·v; the input is not modified.</returns>
            /// <exception cref="ArgumentException">Thrown when the vector count ≠ Dimension.</exception>
            public RealVector ApplyForwardToVector(RealVector vector)
            {
                if (vector.Count != Dimension)
                    throw new ArgumentException("Vector dimension mismatch.");

                // Work on a copy; the input vector is left untouched
                var v = vector.Clone();

                // Forward order: apply G₁ᵀ first, …, Gₖᵀ last
                foreach (var r in Rotations)
                {
                    var x = v[r.RowIndex];
                    var y = v[r.ColIndex];

                    v[r.RowIndex] = r.AngleCos * x - r.AngleSin * y;
                    v[r.ColIndex] = r.AngleSin * x + r.AngleCos * y;
                }

                return v;
            }

            /// <summary>
            /// Computes Q·v, mapping coordinates from the canonical (Schur) basis back
            /// to the original basis. Since Q = G₁·…·Gₖ, the rotations are visited in
            /// reverse order, each applied with its inverse (conjugate) convention
            /// x ← c·x + s·y, y ← −s·x + c·y.
            /// </summary>
            /// <param name="vector">Vector of length Dimension in the canonical basis.</param>
            /// <returns>A new array holding Q·v; the input is not modified.</returns>
            /// <exception cref="ArgumentException">Thrown when the vector length ≠ Dimension.</exception>
            public double[] ApplyInverseToVector(double[] vector)
            {
                if (vector.Length != Dimension)
                    throw new ArgumentException("Vector dimension mismatch.");

                // Work on a copy; the input array is left untouched
                var v = (double[])vector.Clone();

                // Reverse order: apply Gₖ first, …, G₁ last
                for (var i = Rotations.Count - 1; i >= 0; i--)
                {
                    var r = Rotations[i];

                    var x = v[r.RowIndex];
                    var y = v[r.ColIndex];

                    v[r.RowIndex] = r.AngleCos * x + r.AngleSin * y;
                    v[r.ColIndex] = -r.AngleSin * x + r.AngleCos * y;
                }

                return v;
            }

            /// <summary>
            /// Computes Q·v, mapping coordinates from the canonical (Schur) basis back
            /// to the original basis, by applying the inverse (conjugate) rotations in
            /// reverse order (see the array overload).
            /// </summary>
            /// <param name="vector">Vector of length Dimension in the canonical basis.</param>
            /// <returns>A new vector holding Q·v; the input is not modified.</returns>
            /// <exception cref="ArgumentException">Thrown when the vector count ≠ Dimension.</exception>
            public RealVector ApplyInverseToVector(RealVector vector)
            {
                if (vector.Count != Dimension)
                    throw new ArgumentException("Vector dimension mismatch.");

                // Work on a copy; the input vector is left untouched
                var v = vector.Clone();

                // Reverse order: apply Gₖ first, …, G₁ last
                for (var i = Rotations.Count - 1; i >= 0; i--)
                {
                    var r = Rotations[i];

                    var x = v[r.RowIndex];
                    var y = v[r.ColIndex];

                    v[r.RowIndex] = r.AngleCos * x + r.AngleSin * y;
                    v[r.ColIndex] = -r.AngleSin * x + r.AngleCos * y;
                }

                return v;
            }

            /// <summary>
            /// Reconstructs A ≈ Q·B·Qᵀ from a matrix B expressed in the canonical basis.
            /// The stored rotations are undone in reverse order, each with the negated
            /// sine (the inverse rotation), so the last applied rotation is removed first.
            /// </summary>
            /// <param name="transformedBivector">The matrix B in the canonical basis.</param>
            /// <returns>A new bivector approximating the original input A.</returns>
            public SparseSkewSymmetricMatrix ReconstructOriginal(SparseSkewSymmetricMatrix transformedBivector)
            {
                // Work on a copy; the input bivector is left untouched
                var result = transformedBivector.Clone();

                // Undo Gₖ, …, G₁ in reverse order using the inverse angle (c, −s)
                for (var i = Rotations.Count - 1; i >= 0; i--)
                {
                    var r = Rotations[i];
                    result.ApplyPlaneRotation(r.RowIndex, r.ColIndex, r.AngleCos, -r.AngleSin);
                }

                return result;
            }

            /// <summary>
            /// Computes the matrix exponential f(A) = exp(A). Each canonical block
            /// [0, ω; −ω, 0] squares to −ω²·I, so its exponential is the rotation
            /// [cos ω, sin ω; −sin ω, cos ω].
            /// </summary>
            /// <returns>The orthogonal matrix exp(A) = Q·exp(T)·Qᵀ.</returns>
            public RealDenseMatrix GetExp()
            {
                // Start from the identity: unpaired (zero) blocks map to 1 on the diagonal
                var matrix = RealDenseMatrix.CreateIdentity(Dimension);

                // Evaluate exp on every canonical plane: cos ω on the diagonal, ±sin ω off-diagonal
                foreach (var (rowIndex, colIndex, omega) in Planes)
                {
                    var c = Math.Cos(omega);
                    var s = Math.Sin(omega);

                    matrix[rowIndex, rowIndex] = c;
                    matrix[colIndex, colIndex] = c;

                    matrix[rowIndex, colIndex] = s;
                    matrix[colIndex, rowIndex] = -s;
                }

                // Rotate back to the original basis
                return ApplyRotations(matrix, Rotations);
            }

            /// <summary>
            /// Computes the matrix square f(A) = A². Each canonical block
            /// [0, ω; −ω, 0] squares to −ω²·I, so the result is symmetric and
            /// negative semi-definite.
            /// </summary>
            /// <returns>The matrix A² = Q·T²·Qᵀ.</returns>
            public RealDenseMatrix GetSquare()
            {
                // Zero matrix: unpaired (zero) blocks square to 0
                var matrix = new RealDenseMatrix(Dimension);

                // Evaluate the square on every canonical plane: −ω² on the diagonal
                foreach (var (rowIndex, colIndex, omega) in Planes)
                {
                    var squaredOmega = -(omega * omega);

                    matrix[rowIndex, rowIndex] = squaredOmega;
                    matrix[colIndex, colIndex] = squaredOmega;
                }

                // Rotate back to the original basis
                return ApplyRotations(matrix, Rotations);
            }
            
            /// <summary>
            /// Computes the symmetric positive semi-definite matrix f(A) = Aᵀ·A.
            /// Since A is skew-symmetric (Aᵀ = −A), this equals −A²; each canonical
            /// block [0, ω; −ω, 0] maps to ω²·I.
            /// </summary>
            /// <returns>The matrix Aᵀ·A = −A² = Q·(−T²)·Qᵀ.</returns>
            public RealDenseMatrix GetNegativeSquare()
            {
                // Zero matrix: unpaired (zero) blocks contribute nothing
                var matrix = new RealDenseMatrix(Dimension);

                // Evaluate −(block)² on every canonical plane: +ω² on the diagonal
                foreach (var (rowIndex, colIndex, omega) in Planes)
                {
                    var squaredOmega = omega * omega;

                    matrix[rowIndex, rowIndex] = squaredOmega;
                    matrix[colIndex, colIndex] = squaredOmega;
                }

                // Rotate back to the original basis
                return ApplyRotations(matrix, Rotations);
            }

            /// <summary>
            /// Computes an arbitrary integer power f(A) = Aᵏ using the closed form of
            /// each canonical block. Writing J = [0, 1; −1, 0], the block is ω·J and
            /// J cycles with period 4 (J² = −I, J³ = −J, J⁴ = I), so
            /// (ω·J)ᵏ = |ω|ᵏ·(phase sign)·(sign(ω)ᵏ if k odd)·J^(k mod 4) with the
            /// residue taken non-negative; the result is diagonal for even residues and
            /// off-diagonal for odd ones.
            /// </summary>
            /// <param name="power">Integer exponent k (may be negative or zero).</param>
            /// <returns>The matrix Aᵏ = Q·Tᵏ·Qᵀ.</returns>
            public RealDenseMatrix GetPower(int power)
            {
                // Zero matrix: unpaired (zero) blocks contribute nothing
                var matrix = new RealDenseMatrix(Dimension);
            
                if (power == 0)
                    return RealDenseMatrix.CreateIdentity(Dimension);
            
                // Residue of k in {0, 1, 2, 3} via the non-negative mathematical modulo;
                // works for negative k as well
                int mod4 = (power % 4 + 4) % 4;
            
                // Even residues give a diagonal block ±|ω|ᵏ·I, odd ones ±|ω|ᵏ·J
                bool isEven = mod4 % 2 == 0;
            
                // Residues 0 and 1 carry a + sign, residues 2 and 3 a − sign
                int phaseSign = (mod4 == 0 || mod4 == 1) ? 1 : -1;
            
                foreach (var (rowIndex, colIndex, omega) in Planes)
                {
                    // Separate magnitude and sign: |ω|ᵏ is computed from |ω| and the sign
                    // of ω is applied only for odd k, avoiding sign artefacts of
                    // Math.Pow with a negative base
                    var signPower = (power % 2 != 0) ? Math.Sign(omega) : 1.0;
                    var magnitudePow = Math.Pow(Math.Abs(omega), power);
            
                    var val = phaseSign * signPower * magnitudePow;
            
                    // Diagonal block for even residues, off-diagonal block for odd residues
                    if (isEven)
                    {
                        matrix[rowIndex, rowIndex] = val;
                        matrix[colIndex, colIndex] = val;
                    }
                    else
                    {
                        matrix[rowIndex, colIndex] = val;
                        matrix[colIndex, rowIndex] = -val;
                    }
                }
            
                // Rotate back to the original basis
                return ApplyRotations(matrix, Rotations);
            }

            /// <summary>
            /// Computes the principal square root f(A) = A^(1/2). Each canonical block
            /// [0, ω; −ω, 0] maps to √(|ω|/2)·[1, sgn(ω); −sgn(ω), 1], whose square is
            /// the block itself. The result is a real matrix that is neither symmetric
            /// nor skew-symmetric (it combines a rotation with a scaling).
            /// </summary>
            /// <returns>The matrix A^(1/2) = Q·T^(1/2)·Qᵀ.</returns>
            public RealDenseMatrix GetSquareRoot()
            {
                // Zero matrix: unpaired (zero) blocks have square root 0
                var matrix = new RealDenseMatrix(Dimension);

                // Evaluate the square root on every canonical plane
                foreach (var (rowIndex, colIndex, omega) in Planes)
                {
                    var halfSqrt = Math.Sqrt(Math.Abs(omega) / 2.0);
                    var sign = Math.Sign(omega);

                    // Block image: √(|ω|/2)·[1, sgn(ω); −sgn(ω), 1]
                    matrix[rowIndex, rowIndex] = halfSqrt;
                    matrix[colIndex, colIndex] = halfSqrt;

                    matrix[rowIndex, colIndex] = sign * halfSqrt;
                    matrix[colIndex, rowIndex] = -sign * halfSqrt;
                }

                // Rotate back to the original basis
                return ApplyRotations(matrix, Rotations);
            }

            /// <summary>
            /// Computes the Moore–Penrose pseudo-inverse of A. Each canonical block
            /// [0, ω; −ω, 0] with |ω| > tolerance inverts to [0, −1/ω; 1/ω, 0]; blocks
            /// with |ω| ≤ tolerance are treated as zero and skipped. Useful for
            /// constrained systems, since skew-symmetric matrices of odd dimension
            /// are always singular.
            /// </summary>
            /// <param name="tolerance">Entries with |ω| ≤ tolerance are considered zero.</param>
            /// <returns>The pseudo-inverse A⁺ = Q·T⁺·Qᵀ.</returns>
            public RealDenseMatrix GetPseudoInverse(double tolerance = Float64Utils.DefaultTolerance)
            {
                // Zero matrix: singular blocks contribute nothing (the pseudo-inverse of 0 is 0)
                var matrix = new RealDenseMatrix(Dimension);

                foreach (var (rowIndex, colIndex, omega) in Planes)
                {
                    // Numerical safeguard: avoid dividing by a numerically zero ω
                    if (Math.Abs(omega) <= tolerance)
                        continue;

                    var invOmega = 1.0 / omega;

                    // Block image: [0, −1/ω; 1/ω, 0]
                    matrix[rowIndex, colIndex] = -invOmega;
                    matrix[colIndex, rowIndex] = invOmega;
                }

                // Rotate back to the original basis
                return ApplyRotations(matrix, Rotations);
            }

            /// <summary>
            /// Computes the Cayley transform C = (I − A)·(I + A)⁻¹, a rational algebraic
            /// substitute for exp(A). Each canonical block [0, ω; −ω, 0] maps to a
            /// block with (1 − ω²)/(1 + ω²) on the diagonal and ∓2ω/(1 + ω²) off-diagonal;
            /// the result is orthogonal whenever A has no eigenvalue ±1.
            /// </summary>
            /// <returns>The orthogonal matrix C = Q·C_T·Qᵀ.</returns>
            public RealDenseMatrix GetCayleyTransform()
            {
                // Start from the identity: unpaired (zero) blocks map to 1 on the diagonal
                var matrix = RealDenseMatrix.CreateIdentity(Dimension);

                // Evaluate the Cayley transform on every canonical plane; 1 + ω² ≥ 1
                // so the denominator never vanishes
                foreach (var (rowIndex, colIndex, omega) in Planes)
                {
                    var denom = 1.0 + omega * omega;
                    var diag = (1.0 - omega * omega) / denom;
                    var offDiag = (2.0 * omega) / denom;

                    matrix[rowIndex, rowIndex] = diag;
                    matrix[colIndex, colIndex] = diag;

                    matrix[rowIndex, colIndex] = -offDiag;
                    matrix[colIndex, rowIndex] = offDiag;
                }

                // Rotate back to the original basis
                return ApplyRotations(matrix, Rotations);
            }

            /// <summary>
            /// Computes the absolute value |A| = √(Aᵀ·A), the positive semi-definite
            /// factor of the polar decomposition. Each canonical block [0, ω; −ω, 0]
            /// maps to |ω|·I.
            /// </summary>
            /// <returns>The symmetric matrix |A| = Q·|T|·Qᵀ.</returns>
            public RealDenseMatrix GetAbsoluteValue()
            {
                // Zero matrix: unpaired (zero) blocks have absolute value 0
                var matrix = new RealDenseMatrix(Dimension);

                // Evaluate |·| on every canonical plane: |ω| on the diagonal
                foreach (var (rowIndex, colIndex, omega) in Planes)
                {
                    var abs = Math.Abs(omega);

                    // Block image: |ω|·I
                    matrix[rowIndex, rowIndex] = abs;
                    matrix[colIndex, colIndex] = abs;
                }

                return ApplyRotations(matrix, Rotations);
            }
            
            /// <summary>
            /// Transforms a matrix M given in the canonical basis back to the original
            /// basis: M ← Q·M·Qᵀ. Since Q·M·Qᵀ = G₁·…·Gₖ·M·Gₖᵀ·…·G₁ᵀ, the rotations are
            /// visited in reverse order and each step applies Gᵢ·M (row updates) followed
            /// by ·Gᵢᵀ (column updates). Operates directly on the column-major storage.
            /// </summary>
            /// <param name="matrix">The matrix M in the canonical basis.</param>
            /// <param name="rotations">The accumulated Givens rotations G₁, …, Gₖ.</param>
            /// <returns>A new matrix Q·M·Qᵀ; the input is not modified.</returns>
            private static RealDenseMatrix ApplyRotations(RealDenseMatrix matrix, IReadOnlyList<GivensRotation> rotations)
            {
                // Work on a copy; the input matrix is left untouched
                var result = (RealDenseMatrix)matrix.Clone();
                var n = result.RowCount;
                var values = result.Values;

                // Innermost (last) rotation must be applied first, hence reverse order
                for (var i = rotations.Count - 1; i >= 0; i--)
                {
                    var rIdx = rotations[i].RowIndex;
                    var cIdx = rotations[i].ColIndex;
                    var c = rotations[i].AngleCos;
                    var s = rotations[i].AngleSin;

                    // Left multiplication Gᵢ·M: row rIdx ← c·row rIdx + s·row cIdx,
                    // row cIdx ← −s·row rIdx + c·row cIdx; column-major access strides by n
                    for (int j = 0; j < n; j++)
                    {
                        int colOffset = j * n;
                        int idxP = colOffset + rIdx;
                        int idxQ = colOffset + cIdx;

                        double mp = values[idxP];
                        double mq = values[idxQ];

                        values[idxP] = c * mp + s * mq;
                        values[idxQ] = -s * mp + c * mq;
                    }

                    // Right multiplication ·Gᵢᵀ: col rIdx ← c·col rIdx + s·col cIdx,
                    // col cIdx ← −s·col rIdx + c·col cIdx; columns are contiguous
                    int pColOffset = rIdx * n;
                    int qColOffset = cIdx * n;
                    for (int j = 0; j < n; j++)
                    {
                        int idxP = pColOffset + j;
                        int idxQ = qColOffset + j;

                        double mp = values[idxP];
                        double mq = values[idxQ];

                        values[idxP] = c * mp + s * mq;
                        values[idxQ] = -s * mp + c * mq;
                    }
                }

                return result;
            }
        }

        /// <summary>
        /// Dimension n of the vectors and matrices this reduction operates on.
        /// </summary>
        public int Dimensions { get; }

        /// <summary>
        /// The default configuration used by the overloads that do not take an explicit Config.
        /// </summary>
        public Config Options { get; }

        /// <summary>
        /// Creates a Schur reduction for n-dimensional vectors.
        /// </summary>
        /// <param name="vSpaceDimensions">Dimension n of the vector space; must be at least 2.</param>
        /// <param name="options">Optional configuration; a default Config is created when null.</param>
        /// <exception cref="ArgumentException">Thrown when vSpaceDimensions &lt; 2.</exception>
        public SparseSkewSymmetricMatrixSchurReduction(int vSpaceDimensions, Config? options = null)
        {
            // Minimum meaningful dimension for a skew-symmetric block
            if (vSpaceDimensions < 2)
                throw new ArgumentException("Vector space dimension must be at least 2.");

            Dimensions = vSpaceDimensions;
            Options = options ?? new Config();
        }

        /// <summary>
        /// Decomposes a dense matrix, interpreted as skew-symmetric, using the default Options.
        /// </summary>
        /// <param name="matrix">The n × n input matrix; converted to sparse form with tolerance Options.Tolerance.</param>
        /// <returns>The decomposition result A = Q·T·Qᵀ.</returns>
        /// <exception cref="InvalidOperationException">Thrown on failure when ThrowOnFailure is true.</exception>
        public Result Decompose(RealMatrix matrix)
        {
            // Convert to the sparse skew-symmetric representation using the default tolerance
            var input = SparseSkewSymmetricMatrix.FromMatrix(matrix, Options.Tolerance);
            return Decompose(input);
        }

        /// <summary>
        /// Decomposes a dense matrix, interpreted as skew-symmetric, with an explicit configuration.
        /// </summary>
        /// <param name="matrix">The n × n input matrix; converted to sparse form with tolerance options.Tolerance.</param>
        /// <param name="options">The configuration controlling tolerances, limits and validation.</param>
        /// <returns>The decomposition result A = Q·T·Qᵀ.</returns>
        /// <exception cref="InvalidOperationException">Thrown on failure when ThrowOnFailure is true.</exception>
        public Result Decompose(RealMatrix matrix, Config options)
        {
            // Convert to the sparse skew-symmetric representation using the given tolerance
            var input = SparseSkewSymmetricMatrix.FromMatrix(matrix, options.Tolerance);
            return Decompose(input, options);
        }

        /// <summary>
        /// Decomposes the matrix of a Euclidean geometric-algebra bivector using the default Options.
        /// </summary>
        /// <param name="bivector">The input bivector; its n × n coefficient matrix is extracted with tolerance Options.Tolerance.</param>
        /// <returns>The decomposition result A = Q·T·Qᵀ.</returns>
        /// <exception cref="InvalidOperationException">Thrown on failure when ThrowOnFailure is true.</exception>
        public Result Decompose(XGaFloat64Bivector bivector)
        {
            // Extract the coefficient matrix in an n-dimensional frame using the default tolerance
            var input = SparseSkewSymmetricMatrix.FromBivector(bivector, Dimensions, Options.Tolerance);
            return Decompose(input);
        }

        /// <summary>
        /// Decomposes the matrix of a Euclidean geometric-algebra bivector with an explicit configuration.
        /// </summary>
        /// <param name="bivector">The input bivector; its n × n coefficient matrix is extracted with tolerance options.Tolerance.</param>
        /// <param name="options">The configuration controlling tolerances, limits and validation.</param>
        /// <returns>The decomposition result A = Q·T·Qᵀ.</returns>
        /// <exception cref="InvalidOperationException">Thrown on failure when ThrowOnFailure is true.</exception>
        public Result Decompose(XGaFloat64Bivector bivector, Config options)
        {
            // Extract the coefficient matrix in an n-dimensional frame using the given tolerance
            var input = SparseSkewSymmetricMatrix.FromBivector(bivector, Dimensions, options.Tolerance);
            return Decompose(input, options);
        }

        /// <summary>
        /// Decomposes the matrix of a Euclidean bivector using the default Options.
        /// </summary>
        /// <param name="bivector">The input bivector; its coefficient matrix is extracted with tolerance Options.Tolerance.</param>
        /// <returns>The decomposition result A = Q·T·Qᵀ.</returns>
        /// <exception cref="InvalidOperationException">Thrown on failure when ThrowOnFailure is true.</exception>
        public Result Decompose(EuclideanBivector bivector)
        {
            // Extract the coefficient matrix using the default tolerance
            var input = SparseSkewSymmetricMatrix.FromBivector(bivector, Options.Tolerance);
            return Decompose(input);
        }

        /// <summary>
        /// Decomposes the matrix of a Euclidean bivector with an explicit configuration.
        /// </summary>
        /// <param name="bivector">The input bivector; its coefficient matrix is extracted with tolerance options.Tolerance.</param>
        /// <param name="options">The configuration controlling tolerances, limits and validation.</param>
        /// <returns>The decomposition result A = Q·T·Qᵀ.</returns>
        /// <exception cref="InvalidOperationException">Thrown on failure when ThrowOnFailure is true.</exception>
        public Result Decompose(EuclideanBivector bivector, Config options)
        {
            // Extract the coefficient matrix using the given tolerance
            var input = SparseSkewSymmetricMatrix.FromBivector(bivector, options.Tolerance);
            return Decompose(input, options);
        }

        /// <summary>
        /// Decomposes the matrix of a canonical-frame bivector using the default Options.
        /// </summary>
        /// <param name="bivector">The input bivector; its coefficient matrix is extracted with tolerance Options.Tolerance.</param>
        /// <returns>The decomposition result A = Q·T·Qᵀ.</returns>
        /// <exception cref="InvalidOperationException">Thrown on failure when ThrowOnFailure is true.</exception>
        public Result Decompose(CanonicalBivector bivector)
        {
            // Extract the coefficient matrix using the default tolerance
            var input = SparseSkewSymmetricMatrix.FromBivector(bivector, Options.Tolerance);
            return Decompose(input);
        }

        /// <summary>
        /// Decomposes the matrix of a canonical-frame bivector with an explicit configuration.
        /// </summary>
        /// <param name="bivector">The input bivector; its coefficient matrix is extracted with tolerance options.Tolerance.</param>
        /// <param name="options">The configuration controlling tolerances, limits and validation.</param>
        /// <returns>The decomposition result A = Q·T·Qᵀ.</returns>
        /// <exception cref="InvalidOperationException">Thrown on failure when ThrowOnFailure is true.</exception>
        public Result Decompose(CanonicalBivector bivector, Config options)
        {
            // Extract the coefficient matrix using the given tolerance
            var input = SparseSkewSymmetricMatrix.FromBivector(bivector, options.Tolerance);
            return Decompose(input, options);
        }

        /// <summary>
        /// Decomposes the matrix of a Sylvester-frame bivector using the default Options.
        /// </summary>
        /// <param name="bivector">The input bivector; its coefficient matrix is extracted with tolerance Options.Tolerance.</param>
        /// <returns>The decomposition result A = Q·T·Qᵀ.</returns>
        /// <exception cref="InvalidOperationException">Thrown on failure when ThrowOnFailure is true.</exception>
        public Result Decompose(SylvesterBivector bivector)
        {
            // Extract the coefficient matrix using the default tolerance
            var input = SparseSkewSymmetricMatrix.FromBivector(bivector, Options.Tolerance);
            return Decompose(input);
        }

        /// <summary>
        /// Decomposes the matrix of a Sylvester-frame bivector with an explicit configuration.
        /// </summary>
        /// <param name="bivector">The input bivector; its coefficient matrix is extracted with tolerance options.Tolerance.</param>
        /// <param name="options">The configuration controlling tolerances, limits and validation.</param>
        /// <returns>The decomposition result A = Q·T·Qᵀ.</returns>
        /// <exception cref="InvalidOperationException">Thrown on failure when ThrowOnFailure is true.</exception>
        public Result Decompose(SylvesterBivector bivector, Config options)
        {
            // Extract the coefficient matrix using the given tolerance
            var input = SparseSkewSymmetricMatrix.FromBivector(bivector, options.Tolerance);
            return Decompose(input, options);
        }

        /// <summary>
        /// Decomposes a sparse skew-symmetric matrix using the default Options.
        /// </summary>
        /// <param name="input">The n × n sparse skew-symmetric input matrix A.</param>
        /// <returns>The decomposition result A = Q·T·Qᵀ.</returns>
        /// <exception cref="InvalidOperationException">Thrown on failure when ThrowOnFailure is true.</exception>
        public Result Decompose(SparseSkewSymmetricMatrix input)
        {
            // Delegate to the core routine with the default configuration
            return Decompose(input, Options);
        }

        /// <summary>
        /// Core routine: computes the Schur decomposition A = Q·T·Qᵀ of a sparse
        /// skew-symmetric matrix. The tolerance is scaled by max(1, ‖A‖F), negligible
        /// entries are pruned, a numerically zero input short-circuits, and otherwise a
        /// Jacobi-like iteration of two-rotation compounds reduces the off-block energy.
        /// The canonical form is then extracted from the paired planes, the norm
        /// preservation and (optionally) recovery errors are validated, and a dense real
        /// Schur decomposition is used as a safety net when the sparse iteration fails.
        /// </summary>
        /// <param name="input">The n × n sparse skew-symmetric input matrix A (not modified).</param>
        /// <param name="options">The configuration controlling tolerances, limits and validation.</param>
        /// <returns>The decomposition result; on failure either a result with Success = false
        /// or a dense-fallback result, depending on the configuration.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the reduction fails and
        /// options.ThrowOnFailure is true.</exception>
        public Result Decompose(SparseSkewSymmetricMatrix input, Config options)
        {
            // The working copy is rotated in place; the input is kept for validation
            var work = input.Clone();

            // Effective tolerance is relative for large inputs (scaled by max(1, ‖A‖F));
            // the pruning threshold is 1000× smaller so entries are dropped conservatively
            var initialNormSq = work.NormSquared();
            var initialNorm = Math.Sqrt(Math.Max(0.0, initialNormSq));
            var normScale = Math.Max(1.0, initialNorm);
            var effectiveTolerance = options.Tolerance * normScale;
            var pruneTolerance = effectiveTolerance * 1e-3;

            // Prune negligible entries before starting
            work.RemoveSmallTerms(pruneTolerance);

            // Zero check: ‖A‖F ≤ effectiveTolerance is treated as a numerically zero input
            if (work.NormSquared() <= effectiveTolerance * effectiveTolerance)
                return Result.ZeroResult(input, options);

            // Every applied rotation is recorded here so Q can be rebuilt later
            var rotations = new List<GivensRotation>();

            // Jacobi-like iteration: concentrate energy into the paired planes while preserving ‖A‖F
            var success = TryRunJacobiIterations(
                work, rotations, options, effectiveTolerance, pruneTolerance,
                out var pair, out var finalOffSq, out var message);

            // Extract the canonical form: keep only entries on paired planes (i, pair[i])
            // with i < pair[i] whose |ω| exceeds the pruning threshold
            var canonical = new SparseSkewSymmetricMatrix(Dimensions);
            var planes = new List<GivensRotationPlane>();

            for (var i = 0; i < Dimensions; i++)
            {
                if (pair[i] > i)
                {
                    var omega = work.GetSigned(i, pair[i]);

                    if (Math.Abs(omega) > pruneTolerance)
                    {
                        canonical.SetSigned(i, pair[i], omega);
                        planes.Add(new GivensRotationPlane(i, pair[i], omega));
                    }
                }
            }

            // Final pruning and ordering of planes by |ω| descending
            canonical.RemoveSmallTerms(pruneTolerance);
            planes = planes.OrderByDescending(p => Math.Abs(p.Omega)).ToList();

            // Validation metric 1: |‖T‖F − ‖A‖F|, which should be ≈ 0 since rotations
            // preserve the Frobenius norm
            var finalNormSq = work.NormSquared();

            var normPreservationError = Math.Abs(
                Math.Sqrt(Math.Max(0.0, finalNormSq)) -
                initialNorm
            );

            // Validation metric 2 (optional): undo every rotation in reverse order on a
            // copy of the reduced matrix and measure ‖Q·T·Qᵀ − A‖F against the input
            var recoveryError = double.NaN;

            if (options.ValidateRecovery)
            {
                var recovered = work.Clone();

                for (var i = rotations.Count - 1; i >= 0; i--)
                {
                    var r = rotations[i];
                    recovered.ApplyPlaneRotation(r.RowIndex, r.ColIndex, r.AngleCos, -r.AngleSin);
                }

                recoveryError = Math.Sqrt(recovered.DifferenceNormSquared(input));
            }

            // Compare both metrics against a validation tolerance of at least
            // 50·effectiveTolerance and never below the default machine tolerance
            if (options.Validate)
            {
                var validationTolerance = Math.Max(
                    50.0 * effectiveTolerance,
                    Float64Utils.DefaultTolerance
                );

                if (normPreservationError > validationTolerance)
                {
                    success = false;
                    message = $"Norm preservation failed: {normPreservationError:E3}.";
                }

                if (options.ValidateRecovery && recoveryError > validationTolerance)
                {
                    success = false;
                    message = $"Recovery validation failed: {recoveryError:E3}.";
                }
            }

            // Assemble the sparse result
            var result = new Result
            {
                Success = success,
                UsedFallback = false,
                Dimension = Dimensions,
                Original = input,
                Canonical = canonical,
                Rotations = rotations,
                Planes = planes,
                FinalPairing = pair,
                OffBlockError = Math.Sqrt(finalOffSq),
                NormPreservationError = normPreservationError,
                RecoveryError = recoveryError,
                Message = message
            };

            if (success) return result;

            // Safety net: the sparse iteration failed, so recompute with a dense real Schur
            // decomposition of the skew-symmetrized input and convert it to the sparse form
            var denseMatrix = input.ToDenseMatrix(0.0);
            denseMatrix.EnforceSkewSymmetryInPlace();
            var schurTol = Math.Min(options.Tolerance, 64.0 * 2.220446049250313e-16);
            var res = denseMatrix.RealSchur(schurTol);

            if (res.Success)
                return res.ToSparseSkewSymmetricResult(input, options);

            // Dense path failed too: honor the ThrowOnFailure setting
            if (!options.ThrowOnFailure)
                return result;

            throw new InvalidOperationException(
                message ?? "Sparse bivector Schur decomposition failed."
            );
        }

        
        /// <summary>
        /// Computes √(a² + b²) in an overflow- and underflow-safe way by factoring out
        /// the larger magnitude before squaring the ratio.
        /// </summary>
        /// <param name="a">First operand.</param>
        /// <param name="b">Second operand.</param>
        /// <returns>√(a² + b²); 0 when both operands are 0.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static double Hypot(double a, double b)
        {
            a = Math.Abs(a);
            b = Math.Abs(b);
            // |a| dominates: factor it out so (b/a)² ≤ 1 cannot overflow
            if (a > b)
            {
                var t = b / a;
                return a * Math.Sqrt(1.0 + t * t);
            }
            // |b| dominates (and is positive): symmetric formula
            if (b > 0.0)
            {
                var t = a / b;
                return b * Math.Sqrt(1.0 + t * t);
            }
            // Both operands are 0
            return 0.0;
        }

        /// <summary>
        /// Jacobi-like iteration that drives the off-block energy E = Σ A[i,j]²
        /// (over pair[i] ≠ j) below the target effectiveTolerance² while preserving
        /// ‖A‖F. Each sweep selects the largest off-block candidates (p, k), and for
        /// each one applies a compound of two Givens rotations: first in plane (p, q)
        /// with c₁ = A[q,k]/r, s₁ = A[p,k]/r (r = ‖(A[p,k], A[q,k])‖) which zeros
        /// A[p,k], then in plane (p, k) with c₂ = σ/‖(σ, r)‖, s₂ = r/‖(σ, r)‖
        /// (σ = A[p,q]) which zeros A[q,k]. Negligible entries are pruned after every
        /// sweep; the pairing is recomputed greedily every RepairFrequency sweeps (kept
        /// only if it lowers E) and forced after MaxStagnantSweeps sweeps without
        /// progress. The loop stops when E reaches the target, MaxSweeps is exhausted,
        /// or the MaxRotations budget is used up.
        /// </summary>
        /// <param name="work">Working matrix; rotated in place to the (nearly) block-diagonal form.</param>
        /// <param name="rotations">List receiving every applied Givens rotation, in order.</param>
        /// <param name="options">Configuration with sweep, rotation, repair and stagnation limits.</param>
        /// <param name="effectiveTolerance">Norm-scaled tolerance; the target energy is effectiveTolerance².</param>
        /// <param name="pruneTolerance">Entries with |A[i,j]| ≤ pruneTolerance are dropped.</param>
        /// <param name="pair">Final greedy pairing; pair[i] = j for a 2×2 block, −1 for a zero block.</param>
        /// <param name="finalOffSq">Off-block energy E under the final pairing.</param>
        /// <param name="message">Diagnostic message when the target was not reached; otherwise null.</param>
        /// <returns>True when E ≤ target (either inside the loop or with the final pairing).</returns>
        private bool TryRunJacobiIterations(
            SparseSkewSymmetricMatrix work,
            List<GivensRotation> rotations,
            Config options,
            double effectiveTolerance,
            double pruneTolerance,
            out int[] pair,
            out double finalOffSq,
            out string? message)
        {
            message = null;
            // Initial greedy pairing from scratch
            pair = GreedyPairing(work, pruneTolerance, null);

            // Target off-block energy: effectiveTolerance², but capped at (1e-12·‖A‖F)²
            // so the target always stays relative to the input norm
            var initialNormSq = Math.Max(work.NormSquared(), double.Epsilon);
            var targetOffSq = Math.Min(
                effectiveTolerance * effectiveTolerance,
                1e-24 * initialNormSq
            );

            var success = false;
            var stagnation = 0;
            var prevOffSq = double.MaxValue;

            for (var sweep = 0; sweep < options.MaxSweeps; sweep++)
            {
                // Rotation budget exhausted: stop early
                if (rotations.Count >= options.MaxRotations)
                {
                    message = "Maximum number of rotations exceeded.";
                    break;
                }

                // Periodic repair every RepairFrequency sweeps: recompute the greedy
                // pairing and keep it only if it lowers the off-block energy
                if (sweep > 0 && sweep % Math.Max(1, options.RepairFrequency) == 0)
                {
                    var newPair = GreedyPairing(work, pruneTolerance, pair);
                    if (work.OffBlockSquared(newPair) < work.OffBlockSquared(pair))
                        pair = newPair;
                }

                // E at the start of the sweep
                var offBefore = work.OffBlockSquared(pair);

                // Already block-diagonal to within the target: done
                if (offBefore <= targetOffSq)
                {
                    success = true;
                    break;
                }

                // Per-sweep threshold: spread the current error evenly over the 2n
                // directed entries; candidates must exceed it
                var sweepThreshold = Math.Max(pruneTolerance, Math.Sqrt(offBefore) / (Dimensions * 2));
                var candidates = GetCandidates(work, pair, sweepThreshold, options.MaxCandidatesPerSweep);

                // Process candidates in descending |A[p,k]|
                foreach (var (p, k, _) in candidates)
                {
                    if (rotations.Count >= options.MaxRotations)
                        break;

                    // q is the partner of p; skip if p is unpaired or k coincides with the pair
                    var q = pair[p];

                    if (q < 0 || q == k || p == k)
                        continue;

                    // The two off-block entries to annihilate in this compound
                    var apk = work.GetSigned(p, k);
                    var aqk = work.GetSigned(q, k);

                    // Both already negligible: nothing to do
                    if (Math.Abs(apk) <= pruneTolerance && Math.Abs(aqk) <= pruneTolerance)
                        continue;

                    // σ is the current block value, r the off-block magnitude ‖(A[p,k], A[q,k])‖
                    var sigma = work.GetSigned(p, q);
                    var r = Hypot(apk, aqk);

                    if (r <= pruneTolerance)
                        continue;

                    // Rotation 1 in plane (p, q): c₁ = A[q,k]/r, s₁ = A[p,k]/r zeroes A[p,k]
                    // and folds its energy into the (p, q) block
                    var c1 = aqk / r;
                    var s1 = apk / r;
                    ApplyRotation(work, rotations, p, q, c1, s1);

                    // Rotation 2 in plane (p, k): c₂ = σ/‖(σ, r)‖, s₂ = r/‖(σ, r)‖ zeroes
                    // A[q,k]; skipped only when both σ and r are negligible
                    var denom = Hypot(sigma, r);

                    if (denom > pruneTolerance)
                    {
                        var c2 = sigma / denom;
                        var s2 = r / denom;
                        ApplyRotation(work, rotations, p, k, c2, s2);
                    }
                }

                // Prune after the sweep, then re-measure E
                work.RemoveSmallTerms(pruneTolerance);
                var offAfter = work.OffBlockSquared(pair);

                if (offAfter <= targetOffSq)
                {
                    success = true;
                    break;
                }

                // Stagnation detection: progress requires E to drop by at least
                // MinRelativeImprovement relative to the previous sweep; after
                // MaxStagnantSweeps non-improving sweeps force a full re-pairing
                if (offAfter < prevOffSq * (1.0 - options.MinRelativeImprovement))
                {
                    stagnation = 0;
                }
                else
                {
                    stagnation++;
                    if (stagnation >= options.MaxStagnantSweeps)
                    {
                        pair = GreedyPairing(work, pruneTolerance, null);
                        stagnation = 0;
                    }
                }

                prevOffSq = offAfter;
            }

            // Final pairing from scratch and the off-block energy it yields
            pair = GreedyPairing(work, pruneTolerance, null);
            finalOffSq = work.OffBlockSquared(pair);

            // Accept if the final pairing already meets the target
            if (!success && finalOffSq <= targetOffSq)
                success = true;

            if (!success && string.IsNullOrEmpty(message))
                message = $"Sparse Jacobi did not reach target off-block energy (finalOffSq={finalOffSq:E3}, target={targetOffSq:E3}).";

            return success;
        }

        /// <summary>
        /// Applies the Givens rotation Gᵀ·A·G in the (i, j) plane with cosine c and
        /// sine s to the working matrix and records it. The plane is canonicalized so
        /// the stored rotation always has rowIndex &lt; colIndex: when i &gt; j the call is
        /// rewritten as (j, i) with the negated sine, which is the same rotation.
        /// </summary>
        /// <param name="work">Working matrix; rotated in place.</param>
        /// <param name="rotations">List receiving the canonicalized rotation.</param>
        /// <param name="i">First plane index.</param>
        /// <param name="j">Second plane index.</param>
        /// <param name="c">Cosine of the rotation angle.</param>
        /// <param name="s">Sine of the rotation angle.</param>
        private static void ApplyRotation(
            SparseSkewSymmetricMatrix work,
            List<GivensRotation> rotations,
            int i, int j,
            double c, double s)
        {
            // Plane already in canonical order
            if (i <= j)
            {
                work.ApplyPlaneRotation(i, j, c, s);
                rotations.Add(new GivensRotation(i, j, c, s));
            }
            else
            {
                // Swapping (i, j) → (j, i) with s → −s represents the same rotation
                work.ApplyPlaneRotation(j, i, c, -s);
                rotations.Add(new GivensRotation(j, i, c, -s));
            }
        }

        /// <summary>
        /// Collects the off-block entries A[i, j] (pair[i] ≠ j) whose magnitude exceeds
        /// the sweep threshold, sorted by |A[i, j]| descending. When maxCount &gt; 0 only
        /// the maxCount largest terms are kept using a bounded min-priority queue.
        /// </summary>
        /// <param name="bivector">The current working matrix.</param>
        /// <param name="pair">Current pairing defining the blocks.</param>
        /// <param name="threshold">Entries with |A[i, j]| ≤ threshold are ignored.</param>
        /// <param name="maxCount">Maximum number of candidates; 0 means unlimited.</param>
        /// <returns>Candidates (I, J, Value) ordered by |Value| descending.</returns>
        private static List<(int I, int J, double Value)> GetCandidates(
            SparseSkewSymmetricMatrix bivector,
            int[] pair,
            double threshold,
            int maxCount)
        {
            // Unlimited case: gather every off-block term above the threshold, then sort
            if (maxCount <= 0)
            {
                var allCandidates = new List<(int I, int J, double Value)>();

                foreach (var (i, j, value) in bivector.EnumerateIndexed())
                {
                    if (pair[i] != j && Math.Abs(value) > threshold)
                        allCandidates.Add((i, j, value));
                }

                // Descending by magnitude
                allCandidates.Sort((a, b) => Math.Abs(b.Value).CompareTo(Math.Abs(a.Value)));
                return allCandidates;
            }

            // Bounded case: min-heap keyed by |value| always holds the maxCount largest so far
            var pq = new PriorityQueue<(int I, int J, double Value), double>(maxCount);

            foreach (var (i, j, value) in bivector.EnumerateIndexed())
            {
                // Skip block entries and negligible terms
                if (pair[i] == j)
                    continue;

                var absVal = Math.Abs(value);
                if (absVal <= threshold)
                    continue;

                // Fill the heap first, then replace the smallest element when a larger one arrives
                if (pq.Count < maxCount)
                {
                    pq.Enqueue((i, j, value), absVal);
                }
                else if (pq.TryPeek(out _, out double minPriority) && absVal > minPriority)
                {
                    pq.Dequeue();
                    pq.Enqueue((i, j, value), absVal);
                }
            }

            // Dequeue into a pre-sized list; the heap yields ascending priority
            var candidates = new List<(int I, int J, double Value)>(pq.Count);
            while (pq.Count > 0)
            {
                candidates.Add(pq.Dequeue());
            }
    
            // In-place reversal gives the required descending order in O(maxCount)
            candidates.Reverse(); 

            return candidates;
        }

        /// <summary>
        /// Computes a pairing of indices into 2×2 blocks. Previous pairs whose entry
        /// is still above the tolerance are preserved; the remaining stored terms are
        /// sorted by |A[i, j]| descending and paired greedily (largest first, skipping
        /// indices already paired); leftover indices are paired arbitrarily in index
        /// order. pair[i] = −1 marks an index that is a zero 1×1 block.
        /// </summary>
        /// <param name="bivector">The current working matrix.</param>
        /// <param name="tolerance">Entries with |A[i, j]| ≤ tolerance are treated as zero.</param>
        /// <param name="previousPairing">Optional previous pairing to preserve when still significant.</param>
        /// <returns>Array of length n with pair[i] = j for a block (i, j) and −1 for unpaired i.</returns>
        private static int[] GreedyPairing(
            SparseSkewSymmetricMatrix bivector,
            double tolerance,
            int[]? previousPairing)
        {
            var n = bivector.Size;
            var pair = new int[n];
            // All indices start unpaired
            Array.Fill(pair, -1);

            // Stage 1: preserve previous pairs whose value is still significant
            if (previousPairing is not null)
            {
                for (var i = 0; i < n; i++)
                {
                    var j = previousPairing[i];

                    // Visit each pair once (j > i) and guard the index range
                    if (j > i && j < n)
                    {
                        var value = bivector.GetSigned(i, j);

                        if (Math.Abs(value) > tolerance)
                        {
                            pair[i] = j;
                            pair[j] = i;
                        }
                    }
                }
            }

            // Stage 2: greedy pairing of the largest remaining terms
            // Collect stored terms above the tolerance
            var terms = bivector.EnumerateIndexed(tolerance).ToList();

            // Sort by magnitude descending
            terms.Sort((a, b) => Math.Abs(b.Value).CompareTo(Math.Abs(a.Value)));

            // Invariant: after this loop every index in a term above tolerance that
            // can be paired with another free index of equal-or-larger magnitude is paired
            foreach (var (i, j, _) in terms)
            {
                if (pair[i] != -1 || pair[j] != -1)
                    continue;

                pair[i] = j;
                pair[j] = i;
            }

            // Stage 3: pair the remaining unpaired indices arbitrarily (ascending order)
            var unmatchedCount = 0;
            var unmatched = new int[n];

            for (var i = 0; i < n; i++)
            {
                if (pair[i] == -1)
                {
                    unmatched[unmatchedCount++] = i;
                }
            }

            // Consecutive unmatched indices form (numerically zero) blocks; an odd
            // leftover index stays unpaired
            for (var k = 0; k + 1 < unmatchedCount; k += 2)
            {
                pair[unmatched[k]] = unmatched[k + 1];
                pair[unmatched[k + 1]] = unmatched[k];
            }

            return pair;
        }
    }
}