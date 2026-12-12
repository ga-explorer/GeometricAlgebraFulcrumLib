using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Orthogonal;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;


namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;

using RealMatrix = Matrix<double>;
using RealVector = Vector<double>;

/// <summary>
/// Abstract base of every quadratic space of dimension n. The space carries a symmetric, possibly singular
/// metric matrix M, and the inner product is ⟨u, v⟩ = uᵀMv. This class implements the tests and operations
/// that depend only on M: isometry, anti-isometry, similarity, metric skewness, metric orthonormality,
/// optimal frame rotations and isometries computed by Newton polar iteration, metric complement completion,
/// and the exponential-image test for isometries. Concrete subclasses supply M, its pseudo-inverse M⁺ and the
/// representation-specific members.
/// </summary>
public abstract class QuadraticSpaceBase
{

    /// <summary>Orthogonal polar factor U·Vᵀ of a square matrix, which is the nearest orthogonal matrix in the Frobenius norm.</summary>
    /// <param name="matrix">Square matrix with SVD U·Σ·Vᵀ.</param>
    /// <returns>The orthogonal matrix U·Vᵀ.</returns>
    private static RealMatrix NearestOrthogonalMatrix(RealMatrix matrix)
    {
        var svd = matrix.Svd(computeVectors: true);
        return svd.U * svd.VT;
    }

    public GrassmannSpace BaseGrassmannSpace { get; }

    /// <summary>Dimension n of the space. The metric M is n × n.</summary>
    public int Dimensions => BaseGrassmannSpace.Dimensions;

    /// <summary>Tolerance set of the space, validated by the constructor. Every relative test in this class uses it.</summary>
    public NumericalLinearAlgebraTolerances Tolerances => BaseGrassmannSpace.Tolerances;

    /// <summary>
    /// Relative tolerance of all metric Gram tests. It is the larger of the geometric tolerance and
    /// 64 ε max(1, n), where ε is the double-precision machine epsilon. The second term covers the rounding
    /// error of a dot product of length n.
    /// </summary>
    public double MetricCheckTolerance => BaseGrassmannSpace.MetricCheckTolerance;

    /// <summary>The representation of M used by the concrete space, for example diagonal, Witt or Sylvester.</summary>
    public abstract QuadraticSpaceMetricMatrixKind MetricMatrixKind { get; }

    /// <summary>The metric matrix M, returned by the subclass without a copy. Callers outside the class receive clones.</summary>
    protected internal abstract RealMatrix MetricMatrix { get; }

    /// <summary>The Moore–Penrose pseudo-inverse M⁺ of the metric matrix, returned by the subclass without a copy.</summary>
    protected internal abstract RealMatrix MetricMatrixInverse { get; }

    /// <summary>Determinant data of M. The pseudoscalar weight of the space is derived from its inverse value.</summary>
    public abstract DeterminantData MetricMatrixDeterminant { get; }

    /// <summary>
    /// max |M_ij| over the entries of M. It is 1 for every non-zero canonical, Witt or Euclidean metric, and it
    /// is the scale used by the relative tests when M has other magnitudes.
    /// </summary>
    public double MetricEntryScale
    {
        get
        {
            if (_metricEntryScale.HasValue)
                return _metricEntryScale.Value;

            // Scan the stored non-zero entries of M for the largest absolute value.
            var max = 0.0;
            foreach (var x in MetricMatrix.Enumerate(Zeros.AllowSkip))
                max = Math.Max(max, Math.Abs(x));

            _metricEntryScale = max;
            return max;
        }
    }

    /// <summary>
    /// rank(M), computed as tr(M⁺M) and rounded to an integer. The pseudo-inverse M⁺ is the Moore–Penrose inverse in
    /// every space, so the trace equals the rank. The value is cached.
    /// </summary>
    public int MetricRank
    {
        get
        {
            if (_metricRank.HasValue)
                return _metricRank.Value;

            // Accumulate Σ M_ij · (M⁺)_ij over the stored non-zero entries of M, which is tr(M⁺M).
            var inverse = MetricMatrixInverse;
            var trace = 0.0;
            foreach (var (i, j, x) in MetricMatrix.EnumerateIndexed(Zeros.AllowSkip))
                trace += x * inverse[i, j];

            _metricRank = (int)Math.Round(trace);
            return _metricRank.Value;
        }
    }

    /// <summary>Cached largest absolute entry of M. Null until the first request.</summary>
    private double? _metricEntryScale;

    /// <summary>Cached rank of M. Null until the first request.</summary>
    private int? _metricRank;

    /// <summary>Cached result of the degeneracy test on M. Null until the first request.</summary>
    private bool? _isDegenerate;

    /// <summary>
    /// True when M is numerically singular, that is when the space has a radical: non-zero vectors r with Mr = 0.
    /// The test uses the rank tolerance of the space and is computed once.
    /// </summary>
    public virtual bool IsDegenerate
    {
        get
        {
            // Rank test on M with the space rank tolerance, cached for later calls.
            _isDegenerate ??= MetricMatrix.IsNumericallyDegenerate(Tolerances.Rank);
            return _isDegenerate.Value;
        }
    }

    /// <summary>True when M is positive definite, so ⟨v, v⟩ &gt; 0 for every non-zero v.</summary>
    public abstract bool IsPositiveDefinite { get; }

    /// <summary>True when −M is positive definite, so ⟨v, v⟩ &lt; 0 for every non-zero v.</summary>
    public abstract bool IsNegativeDefinite { get; }

    /// <summary>True when M is positive definite or negative definite.</summary>
    public abstract bool IsDefinite { get; }

    /// <summary>True when M is the identity matrix, so the space is Euclidean.</summary>
    public abstract bool IsEuclidean { get; }

    /// <summary>True when the concrete space is of the Galilean type, as the subclass defines it.</summary>
    public abstract bool IsGalilean { get; }

    /// <summary>True when the concrete space is of the Minkowski type, as the subclass defines it.</summary>
    public abstract bool IsMinkowski { get; }

    /// <summary>True when the concrete space is of the pseudo-Euclidean type, as the subclass defines it.</summary>
    public abstract bool IsPseudoEuclidean { get; }

    /// <summary>True when M is diagonal with entries in {−1, 0, +1}, so the space is canonical.</summary>
    public abstract bool IsCanonical { get; }

    /// <summary>True when M is not the identity matrix.</summary>
    public bool IsNonEuclidean => !IsEuclidean;

    /// <summary>True when M is diagonal in the coordinates of this space.</summary>
    public abstract bool IsDiagonal { get; }

    /// <summary>True when M is diagonal and not the identity.</summary>
    public bool IsNonEuclideanDiagonal => IsDiagonal && !IsEuclidean;

    /// <summary>True when M is not diagonal.</summary>
    public bool IsNonDiagonal => !IsDiagonal;

    /// <summary>Creates the base state of a quadratic space and stores its tolerance set.</summary>
    /// <param name="dimensions">Dimensions of the quadratic space</param>
    /// <param name="tolerances">Tolerance set to use for all relative tests. Must pass its own validity check.</param>
    /// <exception>ArgumentOutOfRangeException: Thrown when <paramref name="tolerances"/> is not valid.</exception>
    protected QuadraticSpaceBase(int dimensions, NumericalLinearAlgebraTolerances tolerances)
    {
        if (dimensions < 1)
            throw new ArgumentOutOfRangeException(nameof(dimensions));

        if (!tolerances.IsValid())
            throw new ArgumentOutOfRangeException(nameof(tolerances));

        BaseGrassmannSpace = GrassmannSpace.Grassmann(dimensions, tolerances);
    }

    /// <summary>
    /// Shared core of the Newton-based optimal frame solvers. It forms X = B·A*ᵀ·M, completes X on the M-complement
    /// of span(A) when A has fewer than n columns, and then takes the nearest metric isometry to X by Newton
    /// iteration. It falls back to the Euclidean map when M is degenerate or Newton does not converge. When
    /// properRotation is true and M is definite, a result with non-positive determinant is replaced by the nearest
    /// proper rotation.
    /// </summary>
    /// <param name="frameA">Source frame with n rows.</param>
    /// <param name="frameB">Target frame with n rows.</param>
    /// <param name="euclideanFallback">Euclidean solver used when the metric method cannot proceed. It receives frameA and frameB.</param>
    /// <param name="properRotation">True to return a proper rotation, false to allow an improper isometry.</param>
    /// <returns>An n × n metric isometry, or a rotation when properRotation is true.</returns>
    private RealMatrix GetOptimalFrameIsometryViaNewtonCore(
        RealMatrix frameA,
        RealMatrix frameB,
        Func<RealMatrix, RealMatrix, RealMatrix> euclideanFallback,
        bool properRotation)
    {
        ArgumentNullException.ThrowIfNull(frameA);
        ArgumentNullException.ThrowIfNull(frameB);
        ArgumentNullException.ThrowIfNull(euclideanFallback);

        // Frames that already agree, relative to the frame size, have the identity as their optimal isometry.
        if ((frameB - frameA).FrobeniusNorm() <= Tolerances.Geometric * Math.Max(1.0, frameA.FrobeniusNorm()))
            return RealMatrix.Build.DenseIdentity(Dimensions);

        var n = Dimensions;
        var metric = MetricMatrix;

        // A degenerate metric cannot use the metric reciprocal frame, so the Euclidean map is returned.
        if (IsDegenerate)
            return euclideanFallback(frameA, frameB);

        RealMatrix x;
        try
        {
            // Starting matrix X = B·A*ᵀ·M. Its values on the M-complement of span(A) are zero.
            var reciprocalA = GetReciprocalFrame(frameA);
            var xa = frameB * reciprocalA.TransposeThisAndMultiply(metric);

            if (frameA.ColumnCount < n)
            {
                // A is a partial frame, so X must be completed on the M-complement of span(A).
                var euclideanMap = euclideanFallback(frameA, frameB);
                var completion = TryMetricComplementCompletion(frameA, frameB, euclideanMap, out var flipNormal);

                if (completion is not null)
                {
                    // The complement completion succeeded. For a proper rotation, a non-positive determinant is fixed
                    // by a reflection along the flip normal, which fixes span(A).
                    x = xa + completion;

                    if (properRotation && flipNormal is not null && !(x.Determinant() > 0.0))
                        x = x * MetricReflectionMatrix(flipNormal);
                }
                else
                {
                    // Projector-based completion, used when the complement completion is not available.
                    var reciprocalB = GetReciprocalFrame(frameB);
                    var projectorA = frameA * reciprocalA.TransposeThisAndMultiply(metric);
                    var projectorB = frameB * reciprocalB.TransposeThisAndMultiply(metric);
                    var identity = RealMatrix.Build.DenseIdentity(n);

                    x = xa + (identity - projectorB) * euclideanMap * (identity - projectorA);
                }
            }
            else
            {
                // A spans the whole space, so X = B·A*ᵀ·M needs no completion.
                x = xa;
            }
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // Pseudo-inverse fallback when the reciprocal frame cannot be formed.
            x = frameB * frameA.PseudoInverse();
        }

        // Metric polar factor of X by Newton iteration. A null result falls back to the Euclidean map.
        var polar = NearestMetricIsometryByNewton(x);
        if (polar is null)
            return euclideanFallback(frameA, frameB);

        // For a definite metric, a rotation must have positive determinant, so the nearest proper rotation replaces an improper polar factor.
        if (properRotation && IsDefinite && !(polar.Determinant() > 0.0))
            return NearestDefiniteRotation(x);

        return polar;
    }

    /// <summary>
    /// Matrix K with K·A = 0 that maps the M-complement of span(A) isometrically onto the M-complement of span(B).
    /// It is K = P_B·U·P_Aᵀ·M − N_B·V·N_Aᵀ·M, where (P, N) are the positive and negative metric-orthonormal blocks
    /// of each complement, and U and V are the orthogonal factors nearest to P_Bᵀ·F·P_A and N_Bᵀ·F·N_A. Here F is
    /// the Euclidean fallback map. Returns null when a complement is degenerate or the two signatures differ.
    /// </summary>
    /// <param name="frameA">Source frame of size n × k with k &lt; n.</param>
    /// <param name="frameB">Target frame of size n × k.</param>
    /// <param name="euclideanMap">The Euclidean fallback map F of size n × n.</param>
    /// <param name="flipNormal">
    /// Receives a non-null vector of the M-complement of span(A), if one exists. A reflection along this vector fixes span(A).
    /// </param>
    /// <returns>The n × n completion matrix K, or null when no completion is available.</returns>
    private RealMatrix? TryMetricComplementCompletion(RealMatrix frameA, RealMatrix frameB, RealMatrix euclideanMap, out RealVector? flipNormal)
    {
        flipNormal = null;

        // Metric-orthonormal bases of the complements of A and B, split by sign. Either complement may be unavailable.
        var complementA = MetricOrthonormalComplement(frameA);
        var complementB = MetricOrthonormalComplement(frameB);
        if (complementA is null || complementB is null)
            return null;

        var (positiveA, negativeA) = complementA.Value;
        var (positiveB, negativeB) = complementB.Value;

        // The two complements must have the same signature, otherwise no isometry maps one onto the other.
        if (positiveA.ColumnCount != positiveB.ColumnCount || negativeA.ColumnCount != negativeB.ColumnCount)
            return null;

        var n = Dimensions;
        RealMatrix completion = new DenseMatrix(n, n);

        // Positive block: rotate the positive complement of A onto the positive complement of B, then map back with M.
        if (positiveA.ColumnCount > 0)
        {
            var u = NearestOrthogonalMatrix(positiveB.TransposeThisAndMultiply(euclideanMap * positiveA));
            completion += positiveB * u * GetMetricWeightedColumnVectors(positiveA).Transpose();
            flipNormal = positiveA.Column(positiveA.ColumnCount - 1);
        }

        // Negative block: the same construction with a minus sign, because its metric norms are −1.
        if (negativeA.ColumnCount > 0)
        {
            var v = NearestOrthogonalMatrix(negativeB.TransposeThisAndMultiply(euclideanMap * negativeA));
            completion -= negativeB * v * GetMetricWeightedColumnVectors(negativeA).Transpose();
            flipNormal ??= negativeA.Column(negativeA.ColumnCount - 1);
        }

        return completion;
    }

    /// <summary>
    /// Metric-orthonormal basis of the M-complement of span(frame). The complement is null(frameᵀ·M), and it is
    /// split by the sign of the metric: PᵀMP = I for the positive block and NᵀMN = −I for the negative block. The
    /// result is null when the frame is rank-deficient, has no complement, or the complement is numerically degenerate.
    /// </summary>
    /// <param name="frame">Frame of size n × k with 0 &lt; k &lt; n.</param>
    /// <returns>The positive block P and negative block N, or null when they cannot be formed.</returns>
    private (RealMatrix Positive, RealMatrix Negative)? MetricOrthonormalComplement(RealMatrix frame)
    {
        var n = Dimensions;
        var k = frame.ColumnCount;
        if (k == 0 || k >= n)
            return null;

        // The right singular vectors of (MA)ᵀ beyond rank k span the null space of AᵀM, which is the M-complement.
        var svd = GetMetricWeightedColumnVectors(frame).Transpose().Svd(computeVectors: true);
        var s = svd.S;
        if (!(s[0] > 0.0) || !(s[k - 1] > Tolerances.Rank * s[0]))
            return null;

        var m = n - k;
        var complement = svd.VT.SubMatrix(k, m, 0, n).Transpose();     // Euclidean-orthonormal, n×m

        // Diagonalise the metric Gram matrix of the complement, then scale each eigenvector to unit metric norm.
        var evd = GetMetricGramMatrix(complement).Evd(Symmetricity.Symmetric);
        var vectors = complement * evd.EigenVectors;

        var maxAbs = 0.0;
        for (var i = 0; i < m; i++)
            maxAbs = Math.Max(maxAbs, Math.Abs(evd.EigenValues[i].Real));

        var positive = new List<RealVector>(m);
        var negative = new List<RealVector>(m);

        // Each eigenvalue must be clearly away from zero, otherwise the complement is degenerate.
        for (var i = 0; i < m; i++)
        {
            var lambda = evd.EigenValues[i].Real;
            if (!(Math.Abs(lambda) > Tolerances.Rank * Math.Max(1.0, maxAbs)))
                return null;

            // Divide by √|λ| so the column has metric norm ±1, and sort it by the sign of λ.
            var column = vectors.Column(i) / Math.Sqrt(Math.Abs(lambda));
            if (lambda > 0.0) positive.Add(column);
            else negative.Add(column);
        }

        return (ColumnsToMatrix(positive, n), ColumnsToMatrix(negative, n));

        // Packs a list of column vectors into a matrix, with an empty matrix when the list is empty.
        static RealMatrix ColumnsToMatrix(List<RealVector> columns, int rows)
            => columns.Count == 0 ? new DenseMatrix(rows, 0) : DenseMatrix.OfColumnVectors(columns);
    }

    /// <summary>
    /// Metric reflection H = I − 2·w·(Mw)ᵀ/⟨w, w⟩ in the direction of a non-null vector w. It satisfies HᵀMH = M and
    /// det H = −1, and it fixes every vector that is M-orthogonal to w.
    /// </summary>
    /// <param name="w">Non-null vector of length n, so ⟨w, w⟩ ≠ 0.</param>
    /// <returns>The n × n reflection matrix H.</returns>
    private RealMatrix MetricReflectionMatrix(RealVector w)
    {
        var mw = GetMetricWeightedVector(w);
        return RealMatrix.Build.DenseIdentity(Dimensions) - (2.0 / InnerProduct(w, w)) * w.OuterProduct(mw);
    }

    /// <summary>
    /// Nearest proper metric isometry to x for a definite metric. Write s·M = L·Lᵀ, where s = +1 for positive definite
    /// M and s = −1 for negative definite M, so that isometries of M and −M coincide. Then X̃ = Lᵀ·x·L⁻ᵀ = U·Σ·Vᵀ,
    /// R̃ = U·diag(1, …, 1, sign det(U·Vᵀ))·Vᵀ, and R = L⁻ᵀ·R̃·Lᵀ. The result satisfies RᵀMR = M and det R = +1.
    /// When det x is positive, the result equals the M-polar factor of x.
    /// </summary>
    /// <param name="x">Square matrix of size n × n.</param>
    /// <returns>A proper metric isometry R with det R = +1.</returns>
    private RealMatrix NearestDefiniteRotation(RealMatrix x)
    {
        var n = Dimensions;
        var sign = IsPositiveDefinite ? 1.0 : -1.0;

        // Cholesky factor L of s·M, so that s·M = L·Lᵀ.
        var lower = DenseMatrix.OfMatrix(MetricMatrix.Multiply(sign)).Cholesky().Factor;
        var lowerTranspose = lower.Transpose();

        // X̃ = Lᵀ·x·L⁻ᵀ = (L⁻¹·xᵀ·L)ᵀ
        var xTilde = lower.Solve(x.TransposeThisAndMultiply(lower)).Transpose();

        // SVD of X̃ in the Euclidean coordinates given by L.
        var svd = xTilde.Svd(computeVectors: true);
        var u = svd.U;
        var vt = svd.VT;

        // Flip the sign of the weakest singular direction when U·Vᵀ has negative determinant, to make the result proper.
        var correction = DenseMatrix.CreateIdentity(n);
        if ((u * vt).Determinant() < 0.0)
            correction[n - 1, n - 1] = -1.0;    // singular values are descending: flip the weakest direction

        // Form the orthogonal factor R̃ and map it back to the metric coordinates.
        var rotationTilde = u * correction * vt;

        return lowerTranspose.Solve(rotationTilde * lowerTranspose);
    }

    /// <summary>
    /// Nearest metric isometry to x, computed as the M-polar factor by Newton iteration. Each step averages Q and
    /// M⁻¹·Q⁻ᵀ·M, with a determinant scaling μ that is switched off once it is close to 1. The iteration returns
    /// null when it diverges, when a pivot is zero or not finite, or when the matrices are too ill-conditioned.
    /// </summary>
    /// <param name="x">Square matrix of size n × n.</param>
    /// <returns>The metric polar factor of x, or null when the iteration does not converge.</returns>
    private RealMatrix? NearestMetricIsometryByNewton(RealMatrix x)
    {
        // Iteration cap for the Newton scheme; the iteration also stops early on convergence or divergence.
        const int maxIterations = 30;

        var n = Dimensions;
        var metric = MetricMatrix;
        var metricInverse = MetricMatrixInverse;

        RealMatrix q = DenseMatrix.OfMatrix(x);
        var previousDifference = double.MaxValue;
        var scalingActive = true;

        for (var iteration = 0; iteration < maxIterations; iteration++)
        {
            // LU factorisation of Q. The log of |det Q| is accumulated from the pivots.
            var lu = q.LU();

            var logAbsDet = 0.0;
            var upper = lu.U;
            for (var i = 0; i < n; i++)
            {
                var pivot = Math.Abs(upper[i, i]);
                if (!(pivot > 0.0) || !double.IsFinite(pivot))
                    return null;

                logAbsDet += Math.Log(pivot);
            }

            // Reject the iterate when Q is too ill-conditioned for the step to be reliable.
            var qInverse = lu.Inverse();
            var qNorm = q.L1Norm();
            var qInverseNorm = qInverse.L1Norm();

            if (!double.IsFinite(qInverseNorm) || qNorm * qInverseNorm > 1.0 / Float64Utils.MachineEpsilon)
                return null;

            // Adjoint inverse M⁻¹·Q⁻ᵀ·M, which is the metric counterpart of Q⁻¹.
            var adjointInverse = metricInverse * qInverse.TransposeThisAndMultiply(metric);

            // Determinant scaling μ = exp(−log|det Q| / n), which is |det Q| to the power −1/n. It is switched off once it is close to 1.
            var mu = 1.0;
            if (scalingActive)
            {
                mu = Math.Exp(-logAbsDet / n);
                if (!double.IsFinite(mu) || Math.Abs(mu - 1.0) <= Tolerances.Equivalence)
                {
                    mu = 1.0;
                    scalingActive = false;
                }
            }

            // Newton step: average of μ·Q and μ⁻¹·M⁻¹·Q⁻ᵀ·M.
            var next = (q.Multiply(mu) + adjointInverse.Multiply(1.0 / mu)).Multiply(0.5);

            var difference = (next - q).FrobeniusNorm();
            if (!double.IsFinite(difference))
                return null;

            // Stop when the step is small relative to the size of the iterate.
            if (difference <= Tolerances.Convergence * Math.Max(1.0, next.FrobeniusNorm()))
                return next;

            // Stop with failure when the step has stopped shrinking after several iterations.
            if (difference >= previousDifference && iteration > 5)
                return null;

            previousDifference = difference;
            q = next;
        }

        return null;
    }

    // The Gram matrix uses the shared deterministic kernel, which keeps the result exactly symmetric. A plain
    // matrix product Bᵀ·(MB) would give a different rounding order and would not be guaranteed symmetric.
    /// <summary>
    /// Metric Gram matrix G = BᵀMB of the columns of a basis B. Entry G_ij = ⟨b_i, b_j⟩. The result is exactly
    /// symmetric. A basis with zero columns gives a 0 × 0 matrix.
    /// </summary>
    /// <param name="basisMatrix">Matrix B with n rows whose columns are the basis vectors.</param>
    /// <returns>The k × k Gram matrix of the k columns of B.</returns>
    /// <exception>ArgumentNullException: Thrown when <paramref name="basisMatrix"/> is null.</exception>
    /// <exception>ArgumentException: Thrown when the row count of <paramref name="basisMatrix"/> is not n.</exception>
    public RealMatrix GetMetricGramMatrix(RealMatrix basisMatrix)
    {
        if (IsEuclidean)
        {
            ArgumentNullException.ThrowIfNull(basisMatrix);

            if (basisMatrix.RowCount != Dimensions)
                throw new ArgumentException("Basis row count must match the space dimensions.", nameof(basisMatrix));

            var k1 = basisMatrix.ColumnCount;
            if (k1 == 0)
                return new DenseMatrix(0, 0);

            // M = I, so M·B = B: the shared kernel is called with B as both operands.
            var b1 = QuadraticSpacesUtils.ColumnMajorValuesOf(basisMatrix);

            return QuadraticSpacesUtils.SymmetricGram(b1, b1, Dimensions, k1);
        }

        ArgumentNullException.ThrowIfNull(basisMatrix);

        if (basisMatrix.RowCount != Dimensions)
            throw new ArgumentException("Basis row count must match the space dimensions.", nameof(basisMatrix));

        var k = basisMatrix.ColumnCount;
        if (k == 0)
            return new DenseMatrix(0, 0);

        // Store B and MB in column-major arrays, then form BᵀMB with the shared kernel.
        var b = QuadraticSpacesUtils.ColumnMajorValuesOf(basisMatrix);
        var mb = QuadraticSpacesUtils.ColumnMajorValuesOf(GetMetricWeightedColumnVectors(basisMatrix));

        return QuadraticSpacesUtils.SymmetricGram(b, mb, Dimensions, k);
    }

    /// <summary>
    /// Compares the Gram matrix AᵀMA of a square matrix with sign·M, entry by entry, on the lower triangle including
    /// the diagonal. The tolerance for each entry is the relative tolerance times the larger of |sign·M_ij| and
    /// μ‖a_i‖‖a_j‖, where μ is the largest entry of M.
    /// </summary>
    /// <param name="matrix">Square matrix A of size n × n.</param>
    /// <param name="sign">Either +1 for an isometry test or −1 for an anti-isometry test.</param>
    /// <returns>True when every entry matches sign·M to its tolerance.</returns>
    private bool GramMatchesMetric(RealMatrix matrix, double sign)
    {
        var n = Dimensions;
        var a = QuadraticSpacesUtils.ColumnMajorValuesOf(matrix);
        var ma = QuadraticSpacesUtils.ColumnMajorValuesOf(GetMetricWeightedColumnVectors(matrix));

        // Euclidean column norms of A, and the tolerance and entry scale used for each comparison.
        var norms = QuadraticSpacesUtils.ColumnNorms(a, n, n);
        var tol = MetricCheckTolerance;
        var mu = MetricEntryScale;
        var aSpan = a.AsSpan();
        var maSpan = ma.AsSpan();

        // Compare the lower triangle of AᵀMA with sign·M. The matrix is symmetric, so this covers every entry.
        for (var i = 0; i < n; i++)
        {
            var columnI = aSpan.Slice(i * n, n);

            for (var j = 0; j <= i; j++)
            {
                var g = QuadraticSpacesUtils.Dot(columnI, maSpan.Slice(j * n, n));
                var expected = sign * MetricMatrixItem(i, j);

                if (!(Math.Abs(g - expected) <= tol * Math.Max(Math.Abs(expected), mu * norms[i] * norms[j])))
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Checks the Gram matrix BᵀMB of a basis against the orthonormal pattern. In the strict case the diagonal
    /// entries must be 1 and the off-diagonal entries must be 0. In the pseudo case each diagonal entry must be 0
    /// or ±1, and the off-diagonal entries must be 0.
    /// </summary>
    /// <param name="basisMatrix">Matrix B with n rows whose columns are checked.</param>
    /// <param name="pseudo">True for the pseudo-orthonormal pattern, false for the strict pattern.</param>
    /// <returns>True when the Gram matrix matches the pattern to tolerance.</returns>
    private bool CheckColumnGram(RealMatrix basisMatrix, bool pseudo)
    {
        var n = Dimensions;
        var k = basisMatrix.ColumnCount;
        var b = QuadraticSpacesUtils.ColumnMajorValuesOf(basisMatrix);
        var mb = QuadraticSpacesUtils.ColumnMajorValuesOf(GetMetricWeightedColumnVectors(basisMatrix));

        // Euclidean column norms of B, with the tolerance and entry scale for each comparison.
        var norms = QuadraticSpacesUtils.ColumnNorms(b, n, k);
        var tol = MetricCheckTolerance;
        var mu = MetricEntryScale;
        var bSpan = b.AsSpan();
        var mbSpan = mb.AsSpan();

        for (var i = 0; i < k; i++)
        {
            var columnI = bSpan.Slice(i * n, n);
            var scale = mu * norms[i] * norms[i];

            // Diagonal entry: ⟨b_i, b_i⟩ is 1 for a strict basis, or 0 / ±1 for a pseudo basis.
            var g = QuadraticSpacesUtils.Dot(columnI, mbSpan.Slice(i * n, n));
            if (pseudo)
            {
                var absG = Math.Abs(g);
                var isNull = absG <= tol * scale;
                var isUnit = Math.Abs(absG - 1.0) <= tol * Math.Max(1.0, scale);
                if (!isNull && !isUnit)
                    return false;
            }
            else if (!(Math.Abs(g - 1.0) <= tol * Math.Max(1.0, scale)))
            {
                return false;
            }

            // Off-diagonal entries below the diagonal must vanish, which makes the Gram matrix diagonal.
            for (var j = 0; j < i; j++)
            {
                var gij = QuadraticSpacesUtils.Dot(columnI, mbSpan.Slice(j * n, n));
                if (!(Math.Abs(gij) <= tol * mu * norms[i] * norms[j]))
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Exp-image test for an isometry of M. For a definite metric the isometry is in the exp image exactly when its
    /// determinant is positive. For an indefinite metric, the real Schur form is used. Real eigenvalues that are negative
    /// are grouped into clusters of close values, and each cluster must have even size. A zero real eigenvalue or an
    /// odd cluster rejects the isometry. The determinant sign must be positive.
    /// </summary>
    /// <param name="isometry">Square isometry of M, of size n × n. Only the shape is checked here, not the isometry property.</param>
    /// <param name="definite">True when M is definite, so only the sign of the determinant matters.</param>
    /// <returns>True when the isometry is in the exp image of this space.</returns>
    /// <exception>ArgumentNullException: Thrown when <paramref name="isometry"/> is null.</exception>
    protected bool IsIsometryInExpImageCore(RealMatrix isometry, bool definite)
    {
        ArgumentNullException.ThrowIfNull(isometry);

        var n = Dimensions;
        if (isometry.RowCount != n || isometry.ColumnCount != n)
            return false;

        var a = DenseMatrix.OfMatrix(isometry);

        // Definite metric: the isometry group is connected, so the sign of det alone decides membership.
        if (definite)
            return a.Determinant() > 0.0;

        // Indefinite metric: compute the real Schur form, whose diagonal blocks give the eigenvalues.
        var aNorm = a.FrobeniusNorm();

        var schur = a.RealSchur(Float64Utils.MachineEpsilon);
        if (!schur.Success)
            return false;

        var t = schur.QuasiTriangularMatrix;
        var sizes = RealSchurReduction.GetElementaryBlockSizes(t);

        var determinantSign = 1;
        var negatives = new List<double>();
        var offBlockSq = 0.0;

        // Walk the diagonal blocks. For each block, add the squared entries above and to the right of it, which
        // measure how far the matrix is from block diagonal.
        for (int b = 0, k = 0; b < sizes.Count; k += sizes[b], b++)
        {
            var end = k + sizes[b];
            for (var r = k; r < end; r++)
                for (var c = end; c < n; c++)
                    offBlockSq += t[r, c] * t[r, c];

            // A 1×1 block is a real eigenvalue, which must be non-zero.
            if (sizes[b] == 1)
            {
                if (!RegisterRealEigenvalue(t[k, k]))
                    return false;

                continue;
            }

            // A 2×2 block with negative discriminant is a complex pair, which has positive modulus and so no sign effect.
            var ta = t[k, k];
            var tb = t[k, k + 1];
            var tc = t[k + 1, k];
            var td = t[k + 1, k + 1];

            var mid = 0.5 * (ta + td);
            var half = 0.5 * (ta - td);
            var disc = half * half + tb * tc;

            if (disc < 0.0)
                continue;       // complex pair: |λ|² > 0, contributes + to det

            // A 2×2 block with non-negative discriminant has two real eigenvalues.
            var root = Math.Sqrt(disc);
            if (!RegisterRealEigenvalue(mid + root) || !RegisterRealEigenvalue(mid - root))
                return false;
        }

        // A negative determinant means the isometry is not in the identity component.
        if (determinantSign < 0)
            return false;

        if (negatives.Count == 0)
            return true;

        // Group the negative real eigenvalues into clusters whose values agree to within a tolerance that also
        // covers the off-block rounding error. Each cluster must have even size.
        negatives.Sort();

        var defectTolerance = 4.0 * Math.Cbrt(Float64Utils.MachineEpsilon * aNorm * offBlockSq);

        var start = 0;
        while (start < negatives.Count)
        {
            var end = start + 1;
            while (end < negatives.Count &&
                   Math.Abs(negatives[end] - negatives[end - 1]) <=
                   Math.Max(Tolerances.Geometric * Math.Max(1.0, Math.Abs(negatives[end])), defectTolerance))
            {
                end++;
            }

            if ((end - start) % 2 != 0)
                return false;

            start = end;
        }

        return true;

        // Records a real eigenvalue: zero is rejected, and a negative value flips the determinant sign and is stored for the cluster test.
        bool RegisterRealEigenvalue(double lambda)
        {
            if (lambda == 0.0)
                return false;

            if (lambda < 0.0)
            {
                determinantSign = -determinantSign;
                negatives.Add(lambda);
            }

            return true;
        }
    }

    /// <summary>
    /// A coordinate transform T with TᵀT = M, which maps the space to Euclidean coordinates, or null when the
    /// concrete space has no such transform. The optimal frame methods use it for definite metrics.
    /// </summary>
    /// <returns>The transform T, or null when none is available.</returns>
    protected internal abstract RealMatrix? GetMetricCoordinateTransform();

    /// <summary>
    /// exp(L) for a bivector isometry generator L = C·M, computed without validation. Callers must pass a
    /// generator that is metric-skew by construction, so that exp(L) is an isometry of M.
    /// </summary>
    /// <param name="generator">Metric-skew generator L of size n × n.</param>
    /// <returns>The n × n isometry exp(L).</returns>
    protected internal abstract RealMatrix ExpOfIsometryGeneratorCore(RealMatrix generator);

    /// <summary>
    /// Exp-image test for a matrix that is already known to be an isometry of M. The concrete space decides whether
    /// the isometry is the exponential of a bivector generator.
    /// </summary>
    /// <param name="isometry">An isometry of M, of size n × n.</param>
    /// <returns>True when the isometry lies in the image of the bivector exponential.</returns>
    protected internal abstract bool IsIsometryInExpImage(RealMatrix isometry);

    /// <summary>True when the data stored by the concrete space is consistent with its metric representation.</summary>
    /// <returns>True when the representation of M is consistent.</returns>
    public abstract bool IsValid();

    /// <summary>Returns the entry M_ij of the metric matrix, with zero-based indices.</summary>
    /// <param name="i">Row index, from 0 to n − 1.</param>
    /// <param name="j">Column index, from 0 to n − 1.</param>
    /// <returns>The entry M_ij.</returns>
    public abstract double MetricMatrixItem(int i, int j);

    /// <summary>Returns the diagonal entry M_ii of the metric matrix.</summary>
    /// <param name="i">Zero-based index, from 0 to n − 1.</param>
    /// <returns>The diagonal entry M_ii.</returns>
    public abstract double MetricMatrixDiagonalItem(int i);

    /// <summary>Returns a copy of the metric matrix M, so the caller cannot change the space.</summary>
    /// <returns>A new n × n matrix equal to M.</returns>
    public RealMatrix GetMetricMatrix()
    {
        return MetricMatrix.Clone();
    }

    /// <summary>Returns a copy of the Moore–Penrose pseudo-inverse M⁺ of the metric matrix.</summary>
    /// <returns>A new n × n matrix equal to M⁺.</returns>
    public RealMatrix GetMetricMatrixInverse()
    {
        return MetricMatrixInverse.Clone();
    }

    /// <summary>Returns the diagonal of the metric matrix M, which holds the diagonal entries of M.</summary>
    /// <returns>A vector of length n whose i-th entry is M_ii.</returns>
    public abstract RealVector GetMetricMatrixDiagonal();

    /// <summary>Returns the metric-weighted vector Mv, which gives the inner products ⟨v, e_i⟩ as its entries.</summary>
    /// <param name="vector">Vector v of length n.</param>
    /// <returns>The vector Mv.</returns>
    public abstract RealVector GetMetricWeightedVector(RealVector vector);

    /// <summary>Returns the metric-weighted columns MA of a matrix A, column by column.</summary>
    /// <param name="columnVectorMatrix">Matrix A with n rows.</param>
    /// <returns>The n × k matrix MA.</returns>
    public abstract RealMatrix GetMetricWeightedColumnVectors(RealMatrix columnVectorMatrix);

    /// <summary>Metric inner product ⟨u, v⟩ = uᵀMv of two vectors.</summary>
    /// <param name="u">First vector of length n.</param>
    /// <param name="v">Second vector of length n.</param>
    /// <returns>The value of ⟨u, v⟩.</returns>
    public abstract double InnerProduct(RealVector u, RealVector v);

    /// <summary>Metric squared distance ⟨u − v, u − v⟩ between two points. It can be negative or zero for an indefinite metric.</summary>
    /// <param name="u">First point of length n.</param>
    /// <param name="v">Second point of length n.</param>
    /// <returns>The value of ⟨u − v, u − v⟩.</returns>
    public abstract double DistanceSquared(RealVector u, RealVector v);

    /// <summary>Metric distance between two points, √|⟨u − v, u − v⟩|.</summary>
    /// <param name="u">First point of length n.</param>
    /// <param name="v">Second point of length n.</param>
    /// <returns>The non-negative distance.</returns>
    public double Distance(RealVector u, RealVector v)
    {
        return DistanceSquared(u, v).SqrtOfAbs();
    }

    /// <summary>Metric norm √|⟨v, v⟩| of a vector.</summary>
    /// <param name="v">Vector of length n.</param>
    /// <returns>The non-negative norm of v.</returns>
    public double Norm(RealVector v)
    {
        return Math.Sqrt(Math.Abs(NormSquared(v)));
    }

    /// <summary>Metric squared norm ⟨v, v⟩ of a vector. It is zero for a null vector and can be negative.</summary>
    /// <param name="v">Vector of length n.</param>
    /// <returns>The value of ⟨v, v⟩.</returns>
    public abstract double NormSquared(RealVector v);

    /// <summary>
    /// Weight that converts the coefficient of the inverse pseudoscalar in this space. It is 1/det(M), negated when
    /// reversing the n-vector pseudoscalar changes its sign.
    /// </summary>
    /// <returns>The inverse pseudoscalar weight.</returns>
    public virtual double InversePseudoscalarWeight()
    {
        // Inverse of the determinant of M.
        var detInverse = MetricMatrixDeterminant.ValueInverse;

        // Reversing the grade-n pseudoscalar negates it in some dimensions, so the sign is flipped for those.
        return Dimensions.ReverseIsNegativeOfGrade()
            ? -detInverse
            : detInverse;
    }

    /// <summary>
    /// True when v is a null (isotropic) vector, meaning ⟨v, v⟩ is zero to tolerance. The Euclidean size of v is
    /// used as the reference, scaled by the largest entry of M. A vector whose Euclidean norm is below the zero
    /// tolerance is always null.
    /// </summary>
    /// <param name="v">Vector of length n.</param>
    /// <returns>True when v is null to tolerance.</returns>
    /// <exception>ArgumentNullException: Thrown when <paramref name="v"/> is null.</exception>
    public bool IsNullVector(RealVector v)
    {
        if (IsEuclidean)
        {
            ArgumentNullException.ThrowIfNull(v);

            if (v.Count != Dimensions)
                throw new ArgumentException("Vector dimension mismatch.");

            // ⟨v, v⟩ = ‖v‖² for the identity metric, so only the size test remains.
            var values1 = QuadraticSpacesUtils.ValuesOf(v);
            var normSq = QuadraticSpacesUtils.Dot(values1, values1);

            return normSq <= Tolerances.Zero * Tolerances.Zero;
        }

        ArgumentNullException.ThrowIfNull(v);

        // Euclidean squared size of v. A vector below the zero tolerance is treated as the zero vector, which is null.
        var values = QuadraticSpacesUtils.ValuesOf(v);
        var euclideanNormSq = QuadraticSpacesUtils.Dot(values, values);
        if (euclideanNormSq <= Tolerances.Zero * Tolerances.Zero)
            return true;

        return Math.Abs(InnerProduct(v, v)) <= Tolerances.Equivalence * MetricEntryScale * euclideanNormSq;
    }

    /// <summary>Standard basis vector e_i in the coordinates of this space. Its metric norm is ⟨e_i, e_i⟩ = M_ii.</summary>
    /// <param name="i">Zero-based index, from 0 to n − 1.</param>
    /// <returns>A sparse vector of length n with a single 1 at position i.</returns>
    /// <exception>ArgumentOutOfRangeException: Thrown when <paramref name="i"/> is outside 0 to n − 1.</exception>
    public RealVector BasisVector(int i)
    {
        if (i < 0 || i >= Dimensions)
            throw new ArgumentOutOfRangeException(nameof(i));

        return RealVector.Build.SparseOfIndexed(
            Dimensions,
            [(i, 1)]
        );
    }

    /// <summary>Two-column matrix whose columns are the standard basis vectors e_i and e_j.</summary>
    /// <param name="i">Zero-based index of the first column vector.</param>
    /// <param name="j">Zero-based index of the second column vector.</param>
    /// <returns>A sparse n × 2 matrix with columns e_i and e_j.</returns>
    /// <exception>ArgumentOutOfRangeException: Thrown when <paramref name="i"/> or <paramref name="j"/> is outside 0 to n − 1.</exception>
    public RealMatrix BasisColumnVectors(int i, int j)
    {
        if (i < 0 || i >= Dimensions)
            throw new ArgumentOutOfRangeException(nameof(i));

        if (j < 0 || j >= Dimensions)
            throw new ArgumentOutOfRangeException(nameof(j));

        return RealMatrix.Build.SparseOfIndexed(
            Dimensions,
            2,
            [(i, 0, 1d), (j, 1, 1d)]
        );
    }

    /// <summary>Matrix whose columns are the standard basis vectors selected by an index list.</summary>
    /// <param name="indexList">Zero-based indices of the basis vectors, in column order. Repeats are allowed.</param>
    /// <returns>A sparse n × k matrix with column c equal to e_(indexList[c]), where k is the list length.</returns>
    /// <exception>ArgumentOutOfRangeException: Thrown when an index is outside 0 to n − 1.</exception>
    public RealMatrix BasisColumnVectors(params int[] indexList)
    {
        if (indexList.Any(i => i < 0 || i >= Dimensions))
            throw new ArgumentOutOfRangeException(nameof(indexList));

        return RealMatrix.Build.SparseOfIndexed(
            Dimensions,
            indexList.Length,
            indexList.Select((row, col) => (row, col, 1d))
        );
    }

    /// <summary>Concatenates the bases of several subspaces of this space into one matrix, in argument order.</summary>
    /// <param name="subspaces">Subspaces of this space. At least one is required, and each must have n as its ambient dimension.</param>
    /// <returns>A dense n × (sum of subspace dimensions) matrix whose columns are the basis vectors of each subspace in turn.</returns>
    /// <exception>ArgumentException: Thrown when no subspace is given or a subspace has a different ambient dimension.</exception>
    public DenseMatrix ConcatenateBases(params QuadraticSubspaceBase[] subspaces)
    {
        if (subspaces == null || subspaces.Length == 0)
            throw new ArgumentException("At least one subspace is required.", nameof(subspaces));

        // Check the ambient dimension of every subspace and total the number of basis columns.
        var n = Dimensions;
        var totalCols = 0;
        foreach (var s in subspaces)
        {
            if (s.SpaceDimensions != n)
                throw new ArgumentException("All subspaces must belong to the same ambient space.");
            totalCols += s.SubspaceDimensions;
        }

        var combined = new DenseMatrix(n, totalCols);
        var col = 0;

        // Copy each subspace basis into its column block. Dense bases are copied as raw arrays.
        foreach (var s in subspaces)
        {
            var k = s.SubspaceDimensions;
            if (k == 0) continue;

            if (s.BasisMatrix is DenseMatrix denseSrc && combined.Values != null)
            {
                var src = denseSrc.Values;
                var dst = combined.Values;
                for (var c = 0; c < k; c++)
                    Array.Copy(src, c * n, dst, (col + c) * n, n);
            }
            else
            {
                combined.SetSubMatrix(0, col, s.BasisMatrix);
            }

            col += k;
        }

        return combined;
    }

    /// <summary>
    /// Metric reciprocal frame F* = F·(FᵀMF)⁺ of a frame F. When F has full column rank, F*ᵀMF = I, so the columns
    /// of F* are the dual basis of F under M.
    /// </summary>
    /// <param name="frame">Frame F with n rows.</param>
    /// <returns>The n × k reciprocal frame F*.</returns>
    public RealMatrix GetReciprocalFrame(RealMatrix frame)
    {
        // Gram matrix FᵀMF of the frame, then the pseudo-inverse of that Gram matrix.
        var gram = GetMetricGramMatrix(frame);

        return frame * gram.SymmetricPseudoInverse(Tolerances.Rank);
    }

    /// <summary>
    /// Rotation that best maps the subspace spanned by frameA onto the subspace spanned by frameB, in the metric
    /// M. Euclidean spaces use the Euclidean solver directly.
    /// </summary>
    /// <param name="frameA">Source frame with n rows.</param>
    /// <param name="frameB">Target frame with n rows.</param>
    /// <param name="weights">Optional weights for the columns. Passing null gives equal weights.</param>
    /// <returns>An n × n matrix R, the rotation between the two subspaces.</returns>
    public RealMatrix GetOptimalSubspaceRotationMatrix(RealMatrix frameA, RealMatrix frameB, double[] weights = null!)
    {
        if (IsEuclidean)
            return frameA.GetOptimalEuclideanSubspaceRotationMatrix(frameB, weights);

        // Orthonormalize the columns of each frame, then take the SVD of the cross-Gram UᵀV.
        var U = frameA.OrthonormalizeColumns();
        var V = frameB.OrthonormalizeColumns();

        var crossGram = U.TransposeThisAndMultiply(V);
        var svd = crossGram.Svd(computeVectors: true);

        var X = svd.U;
        var Y = svd.VT.Transpose();

        // Rotate both orthonormal frames into the principal directions of the cross-Gram matrix.
        var Uprime = U * X;
        var Vprime = V * Y;

        return GetOptimalFrameRotationMatrixViaNewton(Uprime, Vprime);
    }

    /// <summary>
    /// Rotation R that best maps the columns of frameA onto the columns of frameB in the metric M. For a
    /// positive definite metric the problem is solved in Euclidean coordinates; otherwise Newton polar iteration is used.
    /// </summary>
    /// <param name="frameA">Source frame with n rows.</param>
    /// <param name="frameB">Target frame with n rows.</param>
    /// <param name="weights">Optional weights for the columns. Passing null gives equal weights.</param>
    /// <returns>An n × n rotation matrix R.</returns>
    public RealMatrix GetOptimalFrameRotationMatrix(RealMatrix frameA, RealMatrix frameB, double[] weights = null!)
    {
        if (IsEuclidean)
            return frameA.GetOptimalEuclideanFrameRotationMatrix(frameB, weights);

        if (IsPositiveDefinite)
        {
            // Move both frames to Euclidean coordinates, solve the Euclidean problem, and map the result back.
            var LT = GetMetricCoordinateTransform();

            if (LT == null)
                return frameA.GetOptimalEuclideanFrameRotationMatrix(frameB, weights);

            var frameUprime = LT * frameA;
            var frameVprime = LT * frameB;

            var REuc =
                frameUprime.GetOptimalEuclideanFrameRotationMatrix(frameVprime, weights);

            return LT.Solve(REuc * LT);
        }

        return GetOptimalFrameRotationMatrixViaNewton(frameA, frameB);
    }

    /// <summary>
    /// Isometry S of M that best maps the columns of frameA onto the columns of frameB. Unlike the rotation
    /// methods, the result is not forced to be proper. For a positive definite metric the problem is solved in
    /// Euclidean coordinates; otherwise Newton polar iteration is used.
    /// </summary>
    /// <param name="frameA">Source frame with n rows.</param>
    /// <param name="frameB">Target frame with n rows.</param>
    /// <param name="weights">Optional weights for the columns. Passing null gives equal weights.</param>
    /// <returns>An n × n isometry matrix S of M.</returns>
    public RealMatrix GetOptimalFrameIsometryMatrix(RealMatrix frameA, RealMatrix frameB, double[] weights = null!)
    {
        if (IsEuclidean)
            return frameA.GetOptimalEuclideanFrameIsometryMatrix(frameB, weights);

        if (IsPositiveDefinite)
        {
            // Same reduction as the rotation case: solve in Euclidean coordinates and transform back.
            var LT = GetMetricCoordinateTransform();

            if (LT == null)
                return frameA.GetOptimalEuclideanFrameIsometryMatrix(frameB, weights);

            var frameUprime = LT * frameA;
            var frameVprime = LT * frameB;

            var REuc = frameUprime.GetOptimalEuclideanFrameIsometryMatrix(frameVprime, weights);

            return LT.Solve(REuc * LT);
        }

        return GetOptimalFrameIsometryMatrixViaNewton(frameA, frameB);
    }

    /// <summary>
    /// Checks that two frames have n rows and the same number of columns, and that neither is null.
    /// </summary>
    /// <param name="frameA">First frame.</param>
    /// <param name="frameB">Second frame.</param>
    /// <exception>ArgumentNullException: Thrown when a frame is null.</exception>
    /// <exception>ArgumentException: Thrown when a row count is not n, or the column counts differ.</exception>
    public void ValidateFramePair(RealMatrix frameA, RealMatrix frameB)
    {
        ArgumentNullException.ThrowIfNull(frameA);
        ArgumentNullException.ThrowIfNull(frameB);

        var n = Dimensions;
        if (frameA.RowCount != n || frameB.RowCount != n)
            throw new ArgumentException("Frame row count must match the space dimensions.");

        if (frameA.ColumnCount != frameB.ColumnCount)
            throw new ArgumentException("Frames must have the same column count.");
    }

    /// <summary>
    /// Metric rotation that maps frameA to frameB, computed by Newton polar iteration. The result is forced to
    /// have positive determinant when the metric is definite.
    /// </summary>
    /// <param name="frameA">Source frame with n rows.</param>
    /// <param name="frameB">Target frame with n rows.</param>
    /// <returns>An n × n rotation matrix.</returns>
    public RealMatrix GetOptimalFrameRotationMatrixViaNewton(RealMatrix frameA, RealMatrix frameB)
    {
        if (IsEuclidean)
        {
            ValidateFramePair(frameA, frameB);

            // Frames that already agree, relative to the frame size, have the identity as their optimal rotation.
            if ((frameB - frameA).FrobeniusNorm() <= Tolerances.Geometric * Math.Max(1.0, frameA.FrobeniusNorm()))
                return RealMatrix.Build.DenseIdentity(Dimensions);

            return frameA.GetOptimalEuclideanFrameRotationMatrix(frameB);
        }

        return GetOptimalFrameIsometryViaNewtonCore(
            frameA,
            frameB,
            static (a, b) => a.GetOptimalEuclideanFrameRotationMatrix(b),
            properRotation: true
        );
    }

    /// <summary>
    /// Metric isometry that maps frameA to frameB, computed by Newton polar iteration. The result is not forced to
    /// be proper.
    /// </summary>
    /// <param name="frameA">Source frame with n rows.</param>
    /// <param name="frameB">Target frame with n rows.</param>
    /// <returns>An n × n isometry matrix.</returns>
    public RealMatrix GetOptimalFrameIsometryMatrixViaNewton(RealMatrix frameA, RealMatrix frameB)
    {
        if (IsEuclidean)
        {
            ValidateFramePair(frameA, frameB);

            // Frames that already agree, relative to the frame size, have the identity as their optimal isometry.
            if ((frameB - frameA).FrobeniusNorm() <= Tolerances.Geometric * Math.Max(1.0, frameA.FrobeniusNorm()))
                return RealMatrix.Build.DenseIdentity(Dimensions);

            return frameA.GetOptimalEuclideanFrameIsometryMatrix(frameB);
        }

        return GetOptimalFrameIsometryViaNewtonCore(
            frameA,
            frameB,
            static (a, b) => a.GetOptimalEuclideanFrameIsometryMatrix(b),
            properRotation: false
        );
    }

    /// <summary>
    /// Checks the Gram matrix BᵀB of a basis against the orthonormal pattern. In the strict case the diagonal entries
    /// must be 1 and the off-diagonal entries must be 0. In the pseudo case each diagonal entry must be 0 or ±1, and
    /// the off-diagonal entries must be 0.
    /// </summary>
    /// <param name="basisMatrix">Matrix B with n rows whose columns are checked.</param>
    /// <param name="pseudo">True for the pseudo-orthonormal pattern, false for the strict pattern.</param>
    /// <returns>True when the Gram matrix matches the pattern to tolerance.</returns>
    public bool CheckColumnEuclideanGram(RealMatrix basisMatrix, bool pseudo)
    {
        var n = Dimensions;
        var k = basisMatrix.ColumnCount;
        var b = QuadraticSpacesUtils.ColumnMajorValuesOf(basisMatrix);

        // Euclidean column norms of B, with the relative tolerance for each comparison.
        var norms = QuadraticSpacesUtils.ColumnNorms(b, n, k);
        var tol = MetricCheckTolerance;
        var bSpan = b.AsSpan();

        for (var i = 0; i < k; i++)
        {
            var columnI = bSpan.Slice(i * n, n);
            var scale = norms[i] * norms[i];

            // Diagonal entry: b_i·b_i is 1 for a strict basis, or 0 / ±1 for a pseudo basis.
            var g = QuadraticSpacesUtils.Dot(columnI, bSpan.Slice(i * n, n));
            if (pseudo)
            {
                var absG = Math.Abs(g);
                var isNull = absG <= tol * scale;
                var isUnit = Math.Abs(absG - 1.0) <= tol * Math.Max(1.0, scale);
                if (!isNull && !isUnit)
                    return false;
            }
            else if (!(Math.Abs(g - 1.0) <= tol * Math.Max(1.0, scale)))
            {
                return false;
            }

            // Off-diagonal entries below the diagonal must vanish, which makes the Gram matrix diagonal.
            for (var j = 0; j < i; j++)
            {
                var gij = QuadraticSpacesUtils.Dot(columnI, bSpan.Slice(j * n, n));
                if (!(Math.Abs(gij) <= tol * norms[i] * norms[j]))
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// True when the columns of B are metric-orthonormal, that is BᵀMB = I. Every column then has metric norm +1.
    /// </summary>
    /// <param name="basisMatrix">Matrix B with n rows.</param>
    /// <returns>True when BᵀMB = I to tolerance. False when the row count is not n.</returns>
    /// <exception>ArgumentNullException: Thrown when <paramref name="basisMatrix"/> is null.</exception>
    public bool IsMetricOrthonormal(RealMatrix basisMatrix)
    {
        if (IsEuclidean) 
        {
            ArgumentNullException.ThrowIfNull(basisMatrix);
            if (basisMatrix.RowCount != Dimensions)
                return false;

            return CheckColumnEuclideanGram(basisMatrix, pseudo: false);
        }
        
        ArgumentNullException.ThrowIfNull(basisMatrix);
        
        if (basisMatrix.RowCount != Dimensions)
            return false;

        return CheckColumnGram(basisMatrix, pseudo: false);
    }


    /// <summary>
    /// True when the metric Gram matrix of a subspace equals sign·I to within the rounding
    /// noise of its own entries (128·eps·μ·n), i.e. when the stored Euclidean-orthonormal basis
    /// is already M-orthonormal. For two such subspaces the metric principal angles and the
    /// metric gap coincide with the Euclidean ones of the stored bases: the M-orthogonal
    /// projector Q·G⁻¹·QᵀM degenerates to the Euclidean projector, so the combined-span
    /// isometry machinery adds only rounding noise and cost. This holds for every subspace of
    /// an anti-Euclidean space (M = −I ⇒ G = −I ± eps) and for every pair constructed inside a
    /// definite ±1 block — the accuracy evaluator's definite-block cases.
    /// </summary>
    /// <param name="metricGramMatrix"></param>
    /// <param name="sign">The common definite sign (+1 or −1) of the two Gram matrices.</param>
    public bool IsMetricOrthonormalGramMatrix(RealMatrix metricGramMatrix, int sign)
    {
        var k = metricGramMatrix.Size();
        if (k == 0) return true;

        var g = metricGramMatrix;
        var tolerance = 128.0 * Float64Utils.MachineEpsilon * Math.Max(1.0, MetricEntryScale) * Dimensions;

        for (var i = 0; i < k; i++)
        for (var j = 0; j < k; j++)
        {
            var expected = i == j ? sign : 0.0;
            if (Math.Abs(g[i, j] - expected) > tolerance)
                return false;
        }

        return true;
    }
    
    /// <summary>
    /// True when the columns of B are metric-pseudo-orthonormal: BᵀMB is diagonal with entries in {−1, 0, +1}.
    /// Null columns have metric norm 0, and the other columns have norm ±1.
    /// </summary>
    /// <param name="basisMatrix">Matrix B with n rows.</param>
    /// <returns>True when BᵀMB is diagonal with entries in {−1, 0, +1} to tolerance.</returns>
    /// <exception>ArgumentNullException: Thrown when <paramref name="basisMatrix"/> is null.</exception>
    public bool IsMetricPseudoOrthonormal(RealMatrix basisMatrix)
    {
        if (IsEuclidean)
        {
            ArgumentNullException.ThrowIfNull(basisMatrix);
            if (basisMatrix.RowCount != Dimensions)
                return false;

            return CheckColumnEuclideanGram(basisMatrix, pseudo: true);
        }
        
        ArgumentNullException.ThrowIfNull(basisMatrix);
        
        if (basisMatrix.RowCount != Dimensions)
            return false;

        return CheckColumnGram(basisMatrix, pseudo: true);
    }

    /// <summary>
    /// Compares the Gram matrix AᵀA of a square matrix with sign·I, entry by entry, on the lower triangle including
    /// the diagonal. The tolerance for each entry is the relative tolerance times the larger of |sign·δ_ij| and
    /// ‖a_i‖‖a_j‖.
    /// </summary>
    /// <param name="matrix">Square matrix A of size n × n.</param>
    /// <param name="sign">Either +1 for an isometry test or −1 for an anti-isometry test.</param>
    /// <returns>True when every entry matches sign·I to its tolerance.</returns>
    public bool GramMatchesEuclidean(RealMatrix matrix, double sign)
    {
        var n = Dimensions;
        var a = QuadraticSpacesUtils.ColumnMajorValuesOf(matrix);

        // Euclidean column norms of A, and the relative tolerance used for each comparison.
        var norms = QuadraticSpacesUtils.ColumnNorms(a, n, n);
        var tol = MetricCheckTolerance;
        var aSpan = a.AsSpan();

        // Compare the lower triangle of AᵀA with sign·I. The Gram matrix is symmetric, so this covers every entry.
        for (var i = 0; i < n; i++)
        {
            var columnI = aSpan.Slice(i * n, n);

            for (var j = 0; j <= i; j++)
            {
                var g = QuadraticSpacesUtils.Dot(columnI, aSpan.Slice(j * n, n));
                var expected = i == j ? sign : 0.0;

                if (!(Math.Abs(g - expected) <= tol * Math.Max(Math.Abs(expected), norms[i] * norms[j])))
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// True when A is an isometry of M, that is AᵀMA = M. Each entry of the Gram matrix matches M to the relative
    /// tolerance, with the tolerance scaled by the entry of M and by the column norms of A.
    /// </summary>
    /// <param name="matrix">Square matrix A of size n × n.</param>
    /// <returns>True when AᵀMA = M to tolerance. False when the size is not n × n.</returns>
    /// <exception>ArgumentNullException: Thrown when <paramref name="matrix"/> is null.</exception>
    public bool IsMetricIsometry(RealMatrix matrix)
    {
        if (IsEuclidean)
        {
            ArgumentNullException.ThrowIfNull(matrix);

            if (matrix.RowCount != Dimensions || matrix.ColumnCount != Dimensions)
                return false;

            return GramMatchesEuclidean(matrix, 1.0);
        }
        
        ArgumentNullException.ThrowIfNull(matrix);

        var n = Dimensions;
        if (matrix.RowCount != n || matrix.ColumnCount != n)
            return false;

        return GramMatchesMetric(matrix, 1.0);
    }

    /// <summary>
    /// True when A is an isometry of M, that is AᵀMA = M. The check delegates to IsMetricIsometry and uses the
    /// same relative tolerance.
    /// </summary>
    /// <param name="matrix">Square matrix A of size n × n.</param>
    /// <returns>True when AᵀMA = M to tolerance.</returns>
    public bool IsIsometryMap(RealMatrix matrix)
        => IsMetricIsometry(matrix);

    /// <summary>
    /// True when A is an anti-isometry of M, that is AᵀMA = −M. Each entry of the Gram matrix is compared with −M,
    /// using the same relative tolerance as the isometry test.
    /// </summary>
    /// <param name="matrix">Square matrix A of size n × n.</param>
    /// <returns>True when AᵀMA = −M to tolerance. False when the size is not n × n.</returns>
    /// <exception>ArgumentNullException: Thrown when <paramref name="matrix"/> is null.</exception>
    public bool IsAntiIsometryMap(RealMatrix matrix)
    {
        if (IsEuclidean) 
        {
            ArgumentNullException.ThrowIfNull(matrix);

            if (matrix.RowCount != Dimensions || matrix.ColumnCount != Dimensions)
                return false;

            return GramMatchesEuclidean(matrix, -1.0);
        }
        
        ArgumentNullException.ThrowIfNull(matrix);

        var n = Dimensions;
        if (matrix.RowCount != n || matrix.ColumnCount != n)
            return false;

        return GramMatchesMetric(matrix, -1.0);
    }

    /// <summary>
    /// Residual of the best similarity fit. The scale σ is chosen to minimise ‖AᵀMA − σM‖_F, which gives
    /// σ = ⟨AᵀMA, M⟩_F / ‖M‖_F². The return value is the Frobenius norm of the residual at that σ. For a zero metric,
    /// σ is set to 1 and the return value is ‖AᵀMA‖_F.
    /// </summary>
    /// <param name="matrix">Square matrix A of size n × n.</param>
    /// <param name="sigma">Receives the best-fit scale σ, which is s² when A is a similarity.</param>
    /// <returns>The Frobenius norm of AᵀMA − σM.</returns>
    /// <exception>ArgumentNullException: Thrown when <paramref name="matrix"/> is null.</exception>
    /// <exception>ArgumentException: Thrown when <paramref name="matrix"/> is not n × n.</exception>
    public double GetSimilarityMapRatio(RealMatrix matrix, out double sigma)
    {
        if (IsEuclidean)
        {
            ArgumentNullException.ThrowIfNull(matrix);

            var n1 = Dimensions;
            if (matrix.RowCount != n1 || matrix.ColumnCount != n1)
                throw new ArgumentException("Matrix must be square and match the space dimensions.", nameof(matrix));

            var a1 = QuadraticSpacesUtils.ColumnMajorValuesOf(matrix);
            var aSpan1 = a1.AsSpan();

            // Build the symmetric Gram matrix AᵀA, and accumulate ⟨AᵀA, I⟩_F = tr(AᵀA) and ‖I‖²_F = n.
            var gram1 = new double[n1 * n1];
            double numerator1 = 0.0, numeratorC1 = 0.0, denominator1 = 0.0, denominatorC1 = 0.0;

            for (var i = 0; i < n1; i++)
            {
                var columnI = aSpan1.Slice(i * n1, n1);

                for (var j = 0; j <= i; j++)
                {
                    var g = QuadraticSpacesUtils.Dot(columnI, aSpan1.Slice(j * n1, n1));
                    gram1[j * n1 + i] = g;
                    gram1[i * n1 + j] = g;

                    if (i == j)
                    {
                        QuadraticSpacesUtils.NeumaierAdd(ref numerator1, ref numeratorC1, g);
                        QuadraticSpacesUtils.NeumaierAdd(ref denominator1, ref denominatorC1, 1.0);
                    }
                }
            }

            numerator1 += numeratorC1;
            denominator1 += denominatorC1;

            // A zero dimensional space has no scale to fit, so σ is fixed at 1 and the residual is the norm of AᵀA.
            if (!(denominator1 > 0.0))
            {
                sigma = 1.0;
                return Math.Sqrt(QuadraticSpacesUtils.Dot(gram1, gram1));
            }

            // Least-squares scale, then the Frobenius norm of the residual AᵀA − σI.
            sigma = numerator1 / denominator1;

            var residualSq1 = 0.0;
            for (var j = 0; j < n1; j++)
            for (var i = 0; i < n1; i++)
            {
                var r = gram1[j * n1 + i] - (i == j ? sigma : 0.0);
                residualSq1 += r * r;
            }

            return Math.Sqrt(residualSq1);
        }

        ArgumentNullException.ThrowIfNull(matrix);

        var n = Dimensions;
        if (matrix.RowCount != n || matrix.ColumnCount != n)
            throw new ArgumentException("Matrix must be square and match the space dimensions.", nameof(matrix));

        var a = QuadraticSpacesUtils.ColumnMajorValuesOf(matrix);
        var ma = QuadraticSpacesUtils.ColumnMajorValuesOf(GetMetricWeightedColumnVectors(matrix));
        var aSpan = a.AsSpan();
        var maSpan = ma.AsSpan();

        // Build the symmetric Gram matrix AᵀMA, and accumulate the Frobenius inner product ⟨AᵀMA, M⟩_F and ‖M‖_F².
        // Off-diagonal pairs count twice because both triangles of a symmetric matrix contribute.
        var gram = new double[n * n];
        double numerator = 0.0, numeratorC = 0.0, denominator = 0.0, denominatorC = 0.0;

        for (var i = 0; i < n; i++)
        {
            var columnI = aSpan.Slice(i * n, n);
            for (var j = 0; j <= i; j++)
            {
                var g = QuadraticSpacesUtils.Dot(columnI, maSpan.Slice(j * n, n));
                gram[j * n + i] = g;
                gram[i * n + j] = g;

                var m = MetricMatrixItem(i, j);
                var multiplicity = i == j ? 1.0 : 2.0;
                QuadraticSpacesUtils.NeumaierAdd(ref numerator, ref numeratorC, multiplicity * g * m);
                QuadraticSpacesUtils.NeumaierAdd(ref denominator, ref denominatorC, multiplicity * m * m);
            }
        }

        numerator += numeratorC;
        denominator += denominatorC;

        // A zero metric has no scale to fit, so σ is fixed at 1 and the residual is the norm of AᵀMA.
        if (!(denominator > 0.0))
        {
            sigma = 1.0;
            return Math.Sqrt(QuadraticSpacesUtils.Dot(gram, gram));
        }

        // Least-squares scale, then the squared Frobenius norm of the residual AᵀMA − σM.
        sigma = numerator / denominator;

        var residualSq = 0.0;
        for (var j = 0; j < n; j++)
        for (var i = 0; i < n; i++)
        {
            var r = gram[j * n + i] - sigma * MetricMatrixItem(i, j);
            residualSq += r * r;
        }

        return Math.Sqrt(residualSq);
    }

    /// <summary>
    /// Residual of the best similarity fit for the identity metric. The best-fit scale is σ = tr(AᵀA)/n = ‖A‖²_F/n,
    /// and the return value is the Frobenius norm of the residual AᵀA − σI. A zero dimensional space has no scale to
    /// fit: σ is 1 and the residual is ‖AᵀA‖_F.
    /// </summary>
    /// <param name="matrix">Square matrix A of size n × n.</param>
    /// <param name="sigma">Receives the best-fit scale σ, which is s² when A is a similarity.</param>
    /// <returns>The Frobenius norm of AᵀA − σI.</returns>
    /// <exception>ArgumentNullException: Thrown when <paramref name="matrix"/> is null.</exception>
    /// <exception>ArgumentException: Thrown when <paramref name="matrix"/> is not n × n.</exception>
    public double GetEuclideanSimilarityMapRatio(RealMatrix matrix, out double sigma)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        var n = Dimensions;
        if (matrix.RowCount != n || matrix.ColumnCount != n)
            throw new ArgumentException("Matrix must be square and match the space dimensions.", nameof(matrix));

        var a = QuadraticSpacesUtils.ColumnMajorValuesOf(matrix);
        var aSpan = a.AsSpan();

        // Build the symmetric Gram matrix AᵀA, and accumulate ⟨AᵀA, I⟩_F = tr(AᵀA) and ‖I‖²_F = n.
        var gram = new double[n * n];
        double numerator = 0.0, numeratorC = 0.0, denominator = 0.0, denominatorC = 0.0;

        for (var i = 0; i < n; i++)
        {
            var columnI = aSpan.Slice(i * n, n);

            for (var j = 0; j <= i; j++)
            {
                var g = QuadraticSpacesUtils.Dot(columnI, aSpan.Slice(j * n, n));
                gram[j * n + i] = g;
                gram[i * n + j] = g;

                if (i == j)
                {
                    QuadraticSpacesUtils.NeumaierAdd(ref numerator, ref numeratorC, g);
                    QuadraticSpacesUtils.NeumaierAdd(ref denominator, ref denominatorC, 1.0);
                }
            }
        }

        numerator += numeratorC;
        denominator += denominatorC;

        // A zero dimensional space has no scale to fit, so σ is fixed at 1 and the residual is the norm of AᵀA.
        if (!(denominator > 0.0))
        {
            sigma = 1.0;
            return Math.Sqrt(QuadraticSpacesUtils.Dot(gram, gram));
        }

        // Least-squares scale, then the Frobenius norm of the residual AᵀA − σI.
        sigma = numerator / denominator;

        var residualSq = 0.0;
        for (var j = 0; j < n; j++)
        for (var i = 0; i < n; i++)
        {
            var r = gram[j * n + i] - (i == j ? sigma : 0.0);
            residualSq += r * r;
        }

        return Math.Sqrt(residualSq);
    }

    /// <summary>
    /// True when A is a similarity of M, that is AᵀMA = s²M for some s &gt; 0. The residual from
    /// GetSimilarityMapRatio is compared with a relative bound, which uses the Frobenius norms of M and A
    /// and the fitted scale σ.
    /// </summary>
    /// <param name="matrix">Square matrix A of size n × n.</param>
    /// <param name="sigma">Receives the fitted scale σ, which equals s² when the test succeeds.</param>
    /// <returns>True when the residual is within the relative bound.</returns>
    public bool IsSimilarityMap(RealMatrix matrix, out double sigma)
    {
        if (IsEuclidean)
        {
            var error1 = GetEuclideanSimilarityMapRatio(matrix, out sigma);

            // Squared Frobenius norm of A, accumulated in column-major order.
            var frobeniusSq1 = 0.0;
            foreach (var x in QuadraticSpacesUtils.ColumnMajorValuesOf(matrix))
                frobeniusSq1 += x * x;

            // ‖M‖_F = √n and μ = 1 for the identity metric.
            var scale1 = Math.Max(Math.Abs(sigma) * Math.Sqrt(Dimensions), frobeniusSq1);

            return error1 <= MetricCheckTolerance * Math.Max(scale1, double.Epsilon);
        }

        var error = GetSimilarityMapRatio(matrix, out sigma);

        // Squared Frobenius norm of A.
        var frobeniusSq = 0.0;
        foreach (var x in QuadraticSpacesUtils.ColumnMajorValuesOf(matrix))
            frobeniusSq += x * x;

        // Frobenius norm of M.
        var metricFrobenius = 0.0;
        foreach (var x in MetricMatrix.Enumerate(Zeros.AllowSkip))
            metricFrobenius += x * x;
        metricFrobenius = Math.Sqrt(metricFrobenius);

        // The bound is the larger of |σ|‖M‖_F and μ‖A‖_F², scaled by the relative tolerance.
        var scale = Math.Max(Math.Abs(sigma) * metricFrobenius, MetricEntryScale * frobeniusSq);
        return error <= MetricCheckTolerance * Math.Max(scale, double.Epsilon);
    }

    /// <summary>
    /// Squared scale s² of a similarity A = s·R, where AᵀMA = s²M. It is computed as tr(M⁺AᵀMA)/rank(M), which is
    /// the same for every space. Only the non-zero entries of M⁺ contribute, and the sum uses compensated addition.
    /// Returns NaN for a zero metric.
    /// </summary>
    /// <param name="matrix">Square matrix A of size n × n.</param>
    /// <returns>The estimated value of s², or NaN when M is zero.</returns>
    /// <exception>ArgumentNullException: Thrown when <paramref name="matrix"/> is null.</exception>
    /// <exception>ArgumentException: Thrown when <paramref name="matrix"/> is not n × n.</exception>
    public double EstimateSimilarityScaleSquared(RealMatrix matrix)
    {
        if (IsEuclidean)
        {
            ArgumentNullException.ThrowIfNull(matrix);

            var n1 = Dimensions;
            if (matrix.RowCount != n1 || matrix.ColumnCount != n1)
                throw new ArgumentException("Matrix must be square and match the space dimensions.", nameof(matrix));

            var a1 = QuadraticSpacesUtils.ColumnMajorValuesOf(matrix);
            var aSpan1 = a1.AsSpan();

            // tr(AᵀA) = Σᵢ ‖aᵢ‖², accumulated with compensated summation.
            var sum1 = 0.0;
            var compensation1 = 0.0;

            for (var i = 0; i < n1; i++)
                QuadraticSpacesUtils.NeumaierAdd(
                    ref sum1,
                    ref compensation1,
                    QuadraticSpacesUtils.Dot(aSpan1.Slice(i * n1, n1), aSpan1.Slice(i * n1, n1))
                );

            // Divide by rank(M) = n. A zero dimensional space gives NaN from the division.
            return (sum1 + compensation1) / n1;
        }

        ArgumentNullException.ThrowIfNull(matrix);

        var n = Dimensions;
        if (matrix.RowCount != n || matrix.ColumnCount != n)
            throw new ArgumentException("Matrix must be square and match the space dimensions.", nameof(matrix));

        var rank = MetricRank;
        if (rank == 0)
            return double.NaN;

        var a = QuadraticSpacesUtils.ColumnMajorValuesOf(matrix);
        var ma = QuadraticSpacesUtils.ColumnMajorValuesOf(GetMetricWeightedColumnVectors(matrix));
        var inverse = MetricMatrixInverse;
        var aSpan = a.AsSpan();
        var maSpan = ma.AsSpan();

        var sum = 0.0;
        var compensation = 0.0;

        // tr(M⁺·AᵀMA) = Σᵢ M⁺ᵢᵢ·(AᵀMA)ᵢᵢ + 2·(sum of M⁺ᵢⱼ·(AᵀMA)ᵢⱼ over j < i). Zero entries of M⁺ are skipped.
        for (var i = 0; i < n; i++)
        {
            var columnI = aSpan.Slice(i * n, n);

            var mii = inverse[i, i];
            if (mii != 0.0)
                QuadraticSpacesUtils.NeumaierAdd(ref sum, ref compensation, mii * QuadraticSpacesUtils.Dot(columnI, maSpan.Slice(i * n, n)));

            for (var j = 0; j < i; j++)
            {
                var mij = inverse[i, j];
                if (mij == 0.0) continue;

                QuadraticSpacesUtils.NeumaierAdd(ref sum, ref compensation, 2.0 * mij * QuadraticSpacesUtils.Dot(columnI, maSpan.Slice(j * n, n)));
            }
        }

        // Divide by rank(M) because tr(M⁺·s²M) = s²·rank(M).
        return (sum + compensation) / rank;
    }

    /// <summary>
    /// Scale s of a similarity A = s·R, that is the square root of EstimateSimilarityScaleSquared. Returns NaN when
    /// the squared scale is not finite and positive.
    /// </summary>
    /// <param name="matrix">Square matrix A of size n × n.</param>
    /// <returns>The estimated scale s &gt; 0, or NaN when no positive scale can be estimated.</returns>
    public double EstimateSimilarityScale(RealMatrix matrix)
    {
        var scaleSquared = EstimateSimilarityScaleSquared(matrix);
        return double.IsFinite(scaleSquared) && scaleSquared > 0.0 ? Math.Sqrt(scaleSquared) : double.NaN;
    }

    /// <summary>
    /// True when the matrix is a metric isometry of M that is also the exponential of a bivector generator. This
    /// combines the isometry test with the exp-image test of the concrete space.
    /// </summary>
    /// <param name="matrix">Square matrix of size n × n.</param>
    /// <returns>True when the matrix is an isometry of M in the exp image.</returns>
    /// <exception>ArgumentNullException: Thrown when <paramref name="matrix"/> is null.</exception>
    public bool IsBivectorExp(RealMatrix matrix)
    {
        ArgumentNullException.ThrowIfNull(matrix);
        return IsMetricIsometry(matrix) && IsIsometryInExpImage(matrix);
    }

    /// <summary>
    /// True when L is metric-skew, that is ML + LᵀM = 0. This is the same as saying that K = ML is skew-symmetric.
    /// The test uses the relative tolerance of the space.
    /// </summary>
    /// <param name="matrix">Square matrix L of size n × n.</param>
    /// <returns>True when ML is skew-symmetric to tolerance. False when the size is not n × n.</returns>
    /// <exception>ArgumentNullException: Thrown when <paramref name="matrix"/> is null.</exception>
    public bool IsMetricSkewSymmetric(RealMatrix matrix)
    {
        if (IsEuclidean)
        {
            ArgumentNullException.ThrowIfNull(matrix);

            var n1 = Dimensions;
            if (matrix.RowCount != n1 || matrix.ColumnCount != n1)
                return false;

            // M = I, so K = ML is L itself.
            return QuadraticSpacesUtils.IsNearSkewSymmetric(
                QuadraticSpacesUtils.ColumnMajorValuesOf(matrix),
                n1, Tolerances.Zero
            );
        }

        ArgumentNullException.ThrowIfNull(matrix);

        var n = Dimensions;
        if (matrix.RowCount != n || matrix.ColumnCount != n)
            return false;

        // K = ML, then test K for skew-symmetry.
        var k = QuadraticSpacesUtils.ColumnMajorValuesOf(GetMetricWeightedColumnVectors(matrix));
        return QuadraticSpacesUtils.IsNearSkewSymmetric(k, n, Tolerances.Zero);
    }

    /// <summary>
    /// Metric-skew generator L = C·M of the bivector isometry with coefficient matrix C, where C is an ordinary
    /// skew-symmetric matrix. The exponential exp(L) is an isometry of M.
    /// </summary>
    /// <param name="bivector">Skew-symmetric coefficient matrix C of size n × n.</param>
    /// <returns>The generator L = C·M.</returns>
    public abstract RealMatrix BivectorIsometryGeneratorFromCoefficientsMatrix(RealMatrix bivector);

    /// <summary>
    /// Bivector coefficient matrix C recovered from a metric-skew isometry generator L. This inverts
    /// BivectorIsometryGeneratorFromCoefficientsMatrix.
    /// </summary>
    /// <param name="bivector">Metric-skew generator L of size n × n.</param>
    /// <returns>The skew-symmetric coefficient matrix C.</returns>
    public abstract RealMatrix BivectorCoefficientsFromIsometryGeneratorMatrix(RealMatrix bivector);

    /// <summary>
    /// Bivector coefficient matrix of the logarithm of a rotor. The rotor is first sent to its projected generator,
    /// and then the generator is converted to coefficients. Every space uses this same rule.
    /// </summary>
    /// <param name="rotor">Rotor, an isometry of M in the exp image, of size n × n.</param>
    /// <returns>The skew-symmetric coefficient matrix C of the projected logarithm.</returns>
    public RealMatrix BivectorCoefficientsMatrixFromRotorMatrix(RealMatrix rotor)
        => BivectorCoefficientsFromIsometryGeneratorMatrix(BivectorIsometryGeneratorMatrixFromRotorMatrix(rotor));

    /// <summary>
    /// Metric-skew isometry generator L of the projected logarithm of a rotor, so that exp(L) is the rotor.
    /// </summary>
    /// <param name="rotor">Rotor, an isometry of M in the exp image, of size n × n.</param>
    /// <returns>The metric-skew generator L of size n × n.</returns>
    public abstract RealMatrix BivectorIsometryGeneratorMatrixFromRotorMatrix(RealMatrix rotor);

    /// <summary>
    /// Random metric-skew generator of a bivector isometry. Its coefficients are drawn from the range given by
    /// minValue and maxValue, and the result is converted to a generator by multiplying by M.
    /// </summary>
    /// <param name="randomGenerator">Source of random numbers.</param>
    /// <param name="minValue">Lower bound of the coefficient range.</param>
    /// <param name="maxValue">Upper bound of the coefficient range.</param>
    /// <returns>A random metric-skew generator of size n × n.</returns>
    public abstract RealMatrix RandomBivectorIsometryGeneratorMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1);

    /// <summary>
    /// Random orthogonal matrix of size n × n, drawn from the random source of the concrete space. The subclass
    /// defines which inner product makes its columns orthonormal.
    /// </summary>
    /// <returns>A random n × n orthogonal matrix.</returns>
    public abstract RealMatrix RandomOrthonormalMatrix();

    /// <summary>
    /// Random orthogonal matrix of size n × n, drawn from the given random source with entries in the range given
    /// by minValue and maxValue. The subclass defines which inner product makes its columns orthonormal.
    /// </summary>
    /// <param name="randomGenerator">Source of random numbers.</param>
    /// <param name="minValue">Lower bound of the sampling range.</param>
    /// <param name="maxValue">Upper bound of the sampling range.</param>
    /// <returns>A random n × n orthogonal matrix.</returns>
    public abstract RealMatrix RandomOrthonormalMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1);

    /// <summary>
    /// Aligns a source basis to a target basis with a similarity that preserves M. Euclidean spaces use the
    /// orthonormal frame alignment. Other spaces apply the optimal frame isometry to the source basis.
    /// </summary>
    /// <param name="sourceBasis">Source basis with n rows.</param>
    /// <param name="targetBasis">Target basis with n rows.</param>
    /// <returns>
    /// The aligned basis, and the matrix S that produced it, so that alignedBasis = S·sourceBasis.
    /// </returns>
    public (RealMatrix alignedBasis, RealMatrix similitudeMatrix) AlignBases(RealMatrix sourceBasis, RealMatrix targetBasis)
    {
        if (IsEuclidean)
            return sourceBasis.AlignOrthonormalFrame(targetBasis, Tolerances.Zero);

        // Find the optimal isometry S, then apply it to the source basis.
        var similitudeMatrix = GetOptimalFrameIsometryMatrix(sourceBasis, targetBasis);
        var alignedBasis = similitudeMatrix * sourceBasis;

        return (alignedBasis, similitudeMatrix);
    }
}
