using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;

/// <summary>
/// A bivector B with coefficient matrix C in a quadratic space with metric M. Its isometry generator is L = C·M,
/// and its inner product is ⟨B₁, B₂⟩ = −½ tr(L₁·L₂). The class provides the metric-dependent operations on top of
/// <see cref="QuadraticBivectorBase"/>: inner products and norms, the group and Lie-algebra operations (exponential,
/// logarithm approximations, commutators), reflections, and projections onto the bivector's support.
/// </summary>
/// <typeparam name="TSpace">The quadratic space type.</typeparam>
/// <typeparam name="TSubspace">The subspace type of that space.</typeparam>
/// <typeparam name="TBivector">The concrete bivector type, returned by operations that produce bivectors.</typeparam>
/// <typeparam name="TSimilitude">The similitude type of that space.</typeparam>
public abstract class QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude> :
    QuadraticBivectorBase
    where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
    where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
    where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
    where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
{

    /// <summary>
    /// Checks that the coefficient matrix is non-null, square with the space's dimension, finite, and skew-symmetric
    /// relative to max|C| within the equivalence tolerance. Returns the matrix unchanged when it passes.
    /// </summary>
    /// <exception cref="ArgumentException">The matrix has the wrong shape, or it is not finite and skew-symmetric.</exception>
    private static Matrix<double> ValidateCoefficients(TSpace spaceBase, Matrix<double> coefficientMatrix)
    {
        ArgumentNullException.ThrowIfNull(spaceBase);
        ArgumentNullException.ThrowIfNull(coefficientMatrix);

        var n = spaceBase.Dimensions;
        if (coefficientMatrix.RowCount != n || coefficientMatrix.ColumnCount != n)
            throw new ArgumentException($"Bivector coefficient matrix must be {n}×{n}.", nameof(coefficientMatrix));

        var values = QuadraticSpacesUtils.ColumnMajorValuesOf(coefficientMatrix);
        if (!QuadraticSpacesUtils.IsNearSkewSymmetric(values, n, spaceBase.Tolerances.Equivalence))
            throw new ArgumentException("Bivector coefficient matrix must be finite and skew-symmetric.", nameof(coefficientMatrix));

        return coefficientMatrix;
    }

    /// <summary>
    /// Computes −½ Σᵢⱼ Aᵢⱼ·Bⱼᵢ = −½ tr(A·B) for two column-major n×n arrays. The products are summed with TwoProduct and
    /// Neumaier compensation, in a fixed order (column j outer, row i inner), so the result is deterministic.
    /// </summary>
    /// <param name="a">The first matrix as a column-major array.</param>
    /// <param name="b">The second matrix as a column-major array.</param>
    /// <param name="n">The matrix dimension.</param>
    private static double NegativeHalfTraceOfProduct(double[] a, double[] b, int n)
    {
        var sum = 0.0;
        var compensation = 0.0;

        for (var j = 0; j < n; j++)
        {
            var colJ = j * n;
            for (var i = 0; i < n; i++)
            {
                // Each product is split exactly into a rounded part p and an error term e, and both are accumulated.
                var (p, e) = SimilitudeAccuracy.TwoProduct(a[colJ + i], b[i * n + j]);
                SimilitudeAccuracy.NeumaierAdd(ref sum, ref compensation, p);
                SimilitudeAccuracy.NeumaierAdd(ref sum, ref compensation, e);
            }
        }

        return -0.5 * (sum + compensation);
    }

    /// <summary>
    /// Determines whether <paramref name="input"/> and <paramref name="output"/> occupy overlapping memory regions.
    /// Assumes both spans have length &gt; 0.
    /// </summary>
    private static bool SpansOverlap(ReadOnlySpan<double> input, Span<double> output)
    {
        ref var inStart = ref System.Runtime.InteropServices.MemoryMarshal.GetReference(input);
        ref var outStart = ref System.Runtime.InteropServices.MemoryMarshal.GetReference(output);

        var byteLength = (nuint)input.Length * sizeof(double);
        var inOffset = (nuint)System.Runtime.CompilerServices.Unsafe.ByteOffset(ref inStart, ref outStart);
        if (inOffset < byteLength)
            return true;

        var outOffset = (nuint)System.Runtime.CompilerServices.Unsafe.ByteOffset(ref outStart, ref inStart);
        return outOffset < byteLength;
    }

    
    /// <summary>Cached projector onto the support of the bivector; null until first computed and reset on mutation.</summary>
    private DenseMatrix? _supportProjector;

    /// <summary>Cached matrix U·(L·U)⁺, which solves L·x = y on the range of L; null until first computed.</summary>
    private DenseMatrix? _rangeSolver;

    /// <summary>Cached isometry generator L = C·M; null until first computed and reset on mutation.</summary>
    private DenseMatrix? _generator;

    /// <summary>Cached result of the simple-blade test; null until first computed and reset on mutation.</summary>
    private bool? _isSimple;

    /// <summary>Cached matrix (M·L²)⁺·M, used by <see cref="ProjectVector"/>; null until first computed.</summary>
    private DenseMatrix? _supportSolver;

    /// <summary>
    /// The matrix U·(L·U)⁺, where U is an orthonormal basis of range(L). Computed once and cached.
    /// See <see cref="SolveSupport"/>.
    /// </summary>
    private DenseMatrix RangeSolver => _rangeSolver ??= ComputeRangeSolver();

    /// <summary>The coefficient matrix C as a flat column-major array.</summary>
    private double[] CoefficientValues => ((DenseMatrix)CoefficientsMatrix).Values;

    /// <summary>Lazily computed, cached result of the metric-free simple-blade test.</summary>
    private bool IsSimpleCached => _isSimple ??= IsSimpleBlade();

    /// <summary>
    /// The cached support solver (M·L²)⁺·M. Singular values below max(n·eps, Rank)·σ₁ are dropped, which prevents
    /// division by round-off singular values when the support is not the whole space. Computed once in O(n³).
    /// </summary>
    private DenseMatrix SupportSolver => _supportSolver ??= ComputeSupportSolver();

    /// <summary>
    /// The isometry generator L = C·M, computed once and cached as a read-only matrix. The result is exact for diagonal
    /// metrics with entries ±1 or 0, and for Witt metrics.
    /// </summary>
    protected internal DenseMatrix GeneratorMatrix
        => _generator ??= DenseMatrix.OfMatrix(BaseSpace.BivectorIsometryGeneratorFromCoefficientsMatrix(CoefficientsMatrix));

    /// <summary>The quadratic space that owns this bivector and supplies its metric.</summary>
    public TSpace BaseSpace { get; }

    /// <summary>The dimension n of the base space.</summary>
    public override int Dimensions => BaseSpace.Dimensions;

    /// <summary>The numerical tolerances of the base space.</summary>
    public override NumericalLinearAlgebraTolerances Tolerances => BaseSpace.Tolerances;

    /// <summary>
    /// Creates a bivector from a coefficient matrix. In release builds the matrix is validated: it must be square with
    /// the space's dimension, finite, and skew-symmetric relative to max|C| within the equivalence tolerance. The base
    /// class then stores the exact skew projection of the matrix.
    /// </summary>
    /// <param name="spaceBase">The space the bivector lives in.</param>
    /// <param name="coefficientMatrix">The coefficient matrix C.</param>
    protected QuadraticBivector(TSpace spaceBase, Matrix<double> coefficientMatrix)
        : base(ValidateCoefficients(spaceBase, coefficientMatrix))
    {
        BaseSpace = spaceBase;
    }

    /// <summary>
    /// The projector onto the support (the range of L) along the kernel of L, computed once and cached.
    /// See <see cref="ComputeSupportProjector"/>.
    /// </summary>
    private DenseMatrix SupportProjector => _supportProjector ??= ComputeSupportProjector();

    /// <summary>
    /// Computes the projector onto range(L) along ker(L). L is skew-adjoint for the metric, so ker(L) is the
    /// metric-orthogonal complement of range(L). When the Gram matrix G = Kᵀ·M·K of an orthonormal kernel basis K is
    /// well conditioned, the projector is P = I − K·G⁻¹·Kᵀ·M. If L has full rank the support is the whole space and P
    /// is the identity exactly. The previous formula L·(M·L²)⁺·M·L squares the condition number of L, which gave
    /// errors of order κ(L)²·eps (1e-11 for n = 4 and 1e-9 for n = 6 on random bivectors) for a projection that is
    /// exactly the identity. The kernel form has error of order κ(L)·eps, or none in the full-rank case. When G is
    /// nearly singular (null blades, whose kernel meets their range, or a degenerate metric), the previous formula
    /// is kept.
    /// </summary>
    private DenseMatrix ComputeSupportProjector()
    {
        const double machineEpsilon = 2.220446049250313e-16;

        var n = Dimensions;
        var l = GeneratorMatrix;
        var relativeCut = Math.Max(n * machineEpsilon, Tolerances.Rank);

        // Numerical rank r of L, with the same threshold as the range solver
        var svd = l.Svd(computeVectors: true);
        var s = svd.S;
        var threshold = s.Count > 0 ? relativeCut * s[0] : 0.0;

        var rank = 0;
        while (rank < s.Count && s[rank] > threshold)
            rank++;

        // A zero generator has no support, and an invertible one has the whole space as support
        if (rank == 0)
            return new DenseMatrix(n, n);

        if (rank == n)
            return DenseMatrix.CreateIdentity(n);

        // K: orthonormal basis of ker(L), the right singular vectors of the dropped singular values
        var kernel = DenseMatrix.OfMatrix(svd.VT.SubMatrix(rank, n - rank, 0, n).Transpose());
        var metricKernel = DenseMatrix.OfMatrix(BaseSpace.GetMetricWeightedColumnVectors(kernel));   // M·K
        var gram = DenseMatrix.OfMatrix(kernel.TransposeThisAndMultiply(metricKernel));              // Kᵀ·M·K

        var gramSingularValues = gram.Svd(computeVectors: false).S;
        var gramMin = gramSingularValues[gramSingularValues.Count - 1];

        if (gramMin > Math.Sqrt(machineEpsilon) * BaseSpace.MetricEntryScale)
        {
            // P = I − K·G⁻¹·(M·K)ᵀ, where (M·K)ᵀ = Kᵀ·M because M is symmetric
            var correction = kernel * gram.Solve(metricKernel.Transpose());
            var projector = DenseMatrix.CreateIdentity(n);
            projector.Subtract(correction, projector);
            return projector;
        }

        // The kernel meets the range (nilpotent part) or the metric is degenerate: L·(M·L²)⁺·M·L
        return DenseMatrix.OfMatrix(l * SupportSolver * l);
    }
    
    /// <summary>
    /// Computes the matrix U·(L·U)⁺ used to solve L·x = y on the range of L. The method takes the SVD of L, keeps the
    /// singular values above the rank threshold to form U, and then pseudo-inverts the product L·U.
    /// </summary>
    private DenseMatrix ComputeRangeSolver()
    {
        const double machineEpsilon = 2.220446049250313e-16;

        var n = Dimensions;
        var l = GeneratorMatrix;
        var relativeCut = Math.Max(n * machineEpsilon, Tolerances.Rank);

        // Determine the numerical rank r of L: singular values at or below relativeCut·σ₁ are treated as zero.
        var svd = l.Svd(computeVectors: true);
        var s = svd.S;
        var threshold = s.Count > 0 ? relativeCut * s[0] : 0.0;

        var rank = 0;
        while (rank < s.Count && s[rank] > threshold)
            rank++;

        // A zero generator has an empty range, so the solver is the zero matrix.
        if (rank == 0)
            return new DenseMatrix(n, n);

        // U is the orthonormal basis of range(L), an n×r matrix. The product L·U is n×r.
        var u = svd.U.SubMatrix(0, n, 0, rank);
        var lu = l * u;

        // Pseudo-inverse of L·U: Σᵢ σᵢ⁻¹·vᵢ·uᵢᵀ over the singular values above the threshold, an r×n matrix.
        var svdLu = lu.Svd(computeVectors: true);
        var sLu = svdLu.S;
        var thresholdLu = relativeCut * sLu[0];

        // (L·U)⁺ = Σᵢ σᵢ⁻¹·vᵢ·uᵢᵀ  (r × n)
        var pseudoInverse = new DenseMatrix(rank, n);
        for (var i = 0; i < sLu.Count && sLu[i] > thresholdLu; i++)
            pseudoInverse.Add(svdLu.VT.Row(i).OuterProduct(svdLu.U.Column(i)) * (1.0 / sLu[i]), pseudoInverse);

        return DenseMatrix.OfMatrix(u * pseudoInverse);
    }

    /// <summary>
    /// Tests whether ⟨B, B⟩ is clearly nonzero, relative to the size of the coefficients. The test is
    /// |⟨B,B⟩| &gt; tol·μ²·½‖C‖², where μ = max|Mᵢⱼ| is the metric entry scale.
    /// </summary>
    /// <param name="normSquared">The value of ⟨B, B⟩.</param>
    private bool IsNonNullNorm(double normSquared)
    {
        var c = CoefficientValues;
        var coefficientNormSq = 0.5 * QuadraticSpacesUtils.Dot(c, c);
        var mu = BaseSpace.MetricEntryScale;
        return Math.Abs(normSquared) > Tolerances.Zero * mu * mu * coefficientNormSq;
    }

    /// <summary>
    /// Returns the inverse of an isometry R as the metric adjoint R⁻¹ = M⁻¹·Rᵀ·M. For the Euclidean metric this is simply Rᵀ.
    /// </summary>
    /// <param name="isometry">The isometry R.</param>
    private Matrix<double> IsometryInverse(Matrix<double> isometry)
    {
        if (BaseSpace.IsEuclidean)
            return isometry.Transpose();

        var rtM = BaseSpace.GetMetricWeightedColumnVectors(isometry).Transpose();
        return BaseSpace.MetricMatrixInverse * rtM;
    }

    /// <summary>
    /// Computes the bracket [A, B] of two bivectors given in coefficient and generator form. The coefficients are
    /// A_L·B_C − B_L·A_C, projected onto exact skew-symmetry. The generator of the result is then obtained through the
    /// space, which is exact for diagonal and Witt metrics.
    /// </summary>
    /// <param name="aC">Coefficients of A.</param>
    /// <param name="aL">Generator of A.</param>
    /// <param name="bC">Coefficients of B.</param>
    /// <param name="bL">Generator of B.</param>
    /// <param name="outC">Output coefficients of [A, B].</param>
    /// <param name="outL">Output generator of [A, B].</param>
    /// <param name="workspace">Scratch buffers.</param>
    private void Bracket(Matrix<double> aC, Matrix<double> aL, Matrix<double> bC, Matrix<double> bL, Matrix<double> outC, Matrix<double> outL, BchWorkspace workspace)
    {
        aL.Multiply(bC, outC);
        bL.Multiply(aC, workspace.TempA);
        outC.Subtract(workspace.TempA, outC);

        // Project onto exact skew-symmetry, writing each upper-triangle pair as its skew average and zeroing the diagonal.
        var n = Dimensions;
        for (var j = 0; j < n; j++)
        {
            outC[j, j] = 0.0;
            for (var i = 0; i < j; i++)
            {
                var s = 0.5 * (outC[i, j] - outC[j, i]);
                outC[i, j] = s;
                outC[j, i] = -s;
            }
        }

        BaseSpace.BivectorIsometryGeneratorFromCoefficientsMatrix(outC).CopyTo(outL);
    }

    /// <summary>
    /// Computes y = L·x as a column-oriented sum, y = Σⱼ xⱼ·(column j of L). Columns with xⱼ = 0 are skipped. The
    /// summation order is fixed, so the result is deterministic.
    /// </summary>
    /// <param name="x">The input span.</param>
    /// <param name="y">The output span, which must have length n.</param>
    private void ApplyGenerator(ReadOnlySpan<double> x, Span<double> y)
    {
        var n = Dimensions;
        var l = GeneratorMatrix.Values;
        y.Clear();

        for (var j = 0; j < n; j++)
        {
            var xj = x[j];
            if (xj == 0.0) continue;

            var column = l.AsSpan(j * n, n);
            for (var i = 0; i < n; i++)
                y[i] += column[i] * xj;
        }
    }

    /// <summary>
    /// Computes the support solver (M·L²)⁺·M. The method takes the SVD of M·L², inverts the singular values above the
    /// rank threshold, and multiplies by M on the right. The product is exact for diagonal and Witt metrics.
    /// </summary>
    private DenseMatrix ComputeSupportSolver()
    {
        var n = Dimensions;
        var l = GeneratorMatrix;
        var l2 = l * l;
        var ml2 = DenseMatrix.OfMatrix(BaseSpace.GetMetricWeightedColumnVectors(l2));

        // Truncated pseudo-inverse of M·L² = U·Σ·Vᵀ: pinv = V·Σ⁺·Uᵀ, with small singular values set to zero.
        var svd = ml2.Svd(computeVectors: true);
        var s = svd.S;
        var sMax = s.Count > 0 ? s[0] : 0.0;
        var threshold = Math.Max(n * 2.220446049250313e-16, Tolerances.Rank) * sMax;

        // pinv = V·Σ⁺·Uᵀ, built by scaling the rows of Uᵀ by 1/σᵢ for σᵢ above the threshold and by zero otherwise.
        var scaledUt = DenseMatrix.OfMatrix(svd.U.Transpose());
        var ut = scaledUt.Values;
        for (var i = 0; i < n; i++)
        {
            var factor = i < s.Count && s[i] > threshold ? 1.0 / s[i] : 0.0;
            for (var c = 0; c < n; c++)
                ut[c * n + i] *= factor;
        }

        var pinv = svd.VT.TransposeThisAndMultiply(scaledUt);

        // pinv·M = (M·pinvᵀ)ᵀ, which holds because M is symmetric.
        return DenseMatrix.OfMatrix(BaseSpace.GetMetricWeightedColumnVectors(pinv.Transpose()).Transpose());
    }

    /// <summary>Returns a new bivector with the given coefficients in the same space.</summary>
    /// <param name="coefficients">The coefficient matrix.</param>
    private TBivector CopyOf(Matrix<double> coefficients)
        => BaseSpace.BivectorFromCoefficientsMatrix(coefficients);

    /// <summary>
    /// Clears all cached values: the isometry generator, the simple-blade flag, the support solver, the support
    /// projector, the range solver, and the base-class caches.
    /// </summary>
    protected override void InvalidateCaches()
    {
        _generator = null;
        _isSimple = null;
        _supportSolver = null;
        _supportProjector = null;
        _rangeSolver = null;
        base.InvalidateCaches();
    }

    /// <summary>Adds another bivector to this one in place, then clears the caches.</summary>
    /// <param name="other">The bivector to add.</param>
    /// <exception cref="ArgumentException">The two bivectors do not share the same metric.</exception>
    public void AddInPlace(TBivector other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (!BaseSpace.IsSameMetric(other.BaseSpace))
            throw new ArgumentException("Bivectors must belong to the same metric space.");

        CoefficientsMatrix.Add(other.CoefficientsMatrix, CoefficientsMatrix);
        InvalidateCaches();
    }

    /// <summary>Subtracts another bivector from this one in place, then clears the caches.</summary>
    /// <param name="other">The bivector to subtract.</param>
    /// <exception cref="ArgumentException">The two bivectors do not share the same metric.</exception>
    public void SubtractInPlace(TBivector other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (!BaseSpace.IsSameMetric(other.BaseSpace))
            throw new ArgumentException("Bivectors must belong to the same metric space.");

        CoefficientsMatrix.Subtract(other.CoefficientsMatrix, CoefficientsMatrix);
        InvalidateCaches();
    }

    /// <summary>Multiplies every coefficient by a scalar in place, then clears the caches.</summary>
    /// <param name="scalar">A finite scale factor.</param>
    /// <exception cref="ArgumentException">The scale factor is NaN or infinite.</exception>
    public void ScaleInPlace(double scalar)
    {
        if (!double.IsFinite(scalar))
            throw new ArgumentException("Scale factor must be finite.", nameof(scalar));

        CoefficientsMatrix.Multiply(scalar, CoefficientsMatrix);
        InvalidateCaches();
    }

    /// <summary>
    /// Scales the bivector in place to unit magnitude, dividing by √|⟨B,B⟩|. A null bivector, one whose norm is zero
    /// within tolerance, is left unchanged.
    /// </summary>
    public void NormalizeInPlace()
    {
        var normSquared = NormSquared();
        if (IsNonNullNorm(normSquared))
            ScaleInPlace(1.0 / Math.Sqrt(Math.Abs(normSquared)));
    }

    /// <summary>
    /// Returns a normalised copy of the bivector, with magnitude one. The original is unchanged. A null bivector is
    /// returned as an unscaled copy.
    /// </summary>
    public TBivector Normalize()
    {
        var normSquared = NormSquared();
        return IsNonNullNorm(normSquared)
            ? BaseSpace.BivectorFromCoefficientsMatrix(CoefficientsMatrix / Math.Sqrt(Math.Abs(normSquared)))
            : BaseSpace.BivectorFromCoefficientsMatrix(CoefficientsMatrix);
    }

    /// <summary>
    /// Returns the squared norm ⟨B, B⟩ = −½ tr(L²) = Σ_{i&lt;j} ηᵢηⱼCᵢⱼ² for a diagonal metric with entries ηᵢ.
    /// The sum is evaluated with compensated summation.
    /// </summary>
    public sealed override double NormSquared()
        => NegativeHalfTraceOfProduct(GeneratorMatrix.Values, GeneratorMatrix.Values, Dimensions);

    /// <summary>
    /// Returns the inner product ⟨B₁, B₂⟩ = −½ tr(L₁·L₂), evaluated with compensated summation.
    /// </summary>
    /// <param name="other">The second bivector.</param>
    /// <exception cref="ArgumentException">The two bivectors do not share the same metric.</exception>
    public double InnerProduct(TBivector other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (!BaseSpace.IsSameMetric(other.BaseSpace))
            throw new ArgumentException("Bivectors must belong to the same metric space.");

        return NegativeHalfTraceOfProduct(GeneratorMatrix.Values, other.GeneratorMatrix.Values, Dimensions);
    }

    /// <summary>
    /// Returns the metric distance √|⟨B₁ − B₂, B₁ − B₂⟩| between this bivector and another.
    /// </summary>
    /// <param name="other">The bivector to compare with.</param>
    /// <exception cref="ArgumentException">The two bivectors do not share the same metric.</exception>
    public double MetricDistanceTo(TBivector other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (!BaseSpace.IsSameMetric(other.BaseSpace))
            throw new ArgumentException("Bivectors must belong to the same metric space.");

        // Form the generator difference L₁ − L₂ and take its self inner product.
        var a = GeneratorMatrix.Values;
        var b = other.GeneratorMatrix.Values;
        var difference = new double[a.Length];
        for (var i = 0; i < a.Length; i++)
            difference[i] = a[i] - b[i];

        return Math.Sqrt(Math.Abs(NegativeHalfTraceOfProduct(difference, difference, Dimensions)));
    }

    /// <summary>Returns a copy of the isometry generator L = C·M.</summary>
    public sealed override Matrix<double> GetIsometryGeneratorMatrix()
        => GeneratorMatrix.Clone();

    /// <summary>
    /// Returns the 2-form ω = M·C·M = M·L, with both indices lowered. The result is projected onto exact skew-symmetry.
    /// </summary>
    public Matrix<double> Get2FormMatrix()
    {
        var omega = DenseMatrix.OfMatrix(BaseSpace.GetMetricWeightedColumnVectors(GeneratorMatrix));
        var v = omega.Values;
        var n = Dimensions;

        // Project onto exact skew-symmetry, with each upper pair replaced by its skew average and the diagonal zeroed.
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

        return omega;
    }

    /// <summary>
    /// Enumerates the coordinate blades Cᵢⱼ·eᵢ∧eⱼ for i &lt; j, in lexicographic order. Each basis is [eᵢ, eⱼ], which is
    /// always orthonormal. A coefficient is skipped when its magnitude is at or below the zero tolerance relative to max|C|.
    /// </summary>
    public IEnumerable<TSubspace> GetCanonicalSubspaces()
    {
        var n = Dimensions;
        var c = CoefficientValues;
        var threshold = Tolerances.Zero * QuadraticSpacesUtils.MaxAbs(c);

        for (var i = 0; i < n; i++)
        {
            for (var j = i + 1; j < n; j++)
            {
                var weight = c[j * n + i];
                if (!(Math.Abs(weight) > threshold)) continue;

                var basis = new DenseMatrix(n, 2);
                basis[i, 0] = 1.0;
                basis[j, 1] = 1.0;

                yield return BaseSpace.Subspace(basis, weight, assumeOrthonormal: true);
            }
        }
    }

    /// <summary>Returns the invariant subspaces of the bivector, in the form the derived class defines.</summary>
    public abstract IEnumerable<TSubspace> GetInvariantSubspaces();

    /// <summary>Returns the subspaces that commute with the bivector, in the form the derived class defines.</summary>
    public abstract IEnumerable<TSubspace> GetCommutingSubspaces();

    /// <summary>Decomposes the bivector into blades, in the form the derived class defines.</summary>
    public abstract IEnumerable<TSubspace> DecomposeToBlades();

    /// <summary>
    /// Spherical-linear-style interpolation between this bivector and another, at parameter t ∈ [0, 1]. For
    /// pseudo-Euclidean metrics the method forms the relative rotor R₀⁻¹R₁, scales its logarithm by t, and composes it
    /// back onto R₀ to give log(R₀·(R₀⁻¹R₁)^t). Otherwise, or if that step fails, it falls back to the BCH formula.
    /// For an isometry the inverse R₀⁻¹ is the metric adjoint M⁻¹R₀ᵀM. For the Euclidean metric it is R₀ᵀ.
    /// </summary>
    /// <param name="other">The target bivector.</param>
    /// <param name="t">The interpolation parameter. Values at or below 0 return this bivector, and values at or above 1 return <paramref name="other"/>.</param>
    /// <param name="workspace">Optional scratch buffers for the BCH fallback.</param>
    /// <exception cref="ArgumentException">The two bivectors do not share the same metric.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The parameter t is not finite.</exception>
    public TBivector Slerp(TBivector other, double t, BchWorkspace? workspace = null)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (!BaseSpace.IsSameMetric(other.BaseSpace))
            throw new ArgumentException("Bivectors must belong to the same metric space.");

        if (!double.IsFinite(t))
            throw new ArgumentOutOfRangeException(nameof(t), "Interpolation parameter must be finite.");

        // The endpoints are returned as copies.
        if (t <= 0.0) return CopyOf(CoefficientsMatrix);
        if (t >= 1.0) return CopyOf(other.CoefficientsMatrix);

        // Primary path for pseudo-Euclidean metrics: work with the rotors R₀ = exp(B) and R₁ = exp(other).
        if (BaseSpace.IsPseudoEuclidean)
        {
            try
            {
                var r0 = ExpAsMatrix();
                var r1 = other.ExpAsMatrix();

                // Relative rotor R₀⁻¹R₁, taken as an isometry generator and scaled by t.
                var relativeL = BaseSpace.BivectorIsometryGeneratorMatrixFromRotorMatrix(IsometryInverse(r0) * r1);
                relativeL.Multiply(t, relativeL);

                // Interpolated rotor R₀·exp(t·log(R₀⁻¹R₁)), converted back to a bivector.
                var step = BaseSpace.ExpOfIsometryGeneratorCore(relativeL);
                var resultL = BaseSpace.BivectorIsometryGeneratorMatrixFromRotorMatrix(r0 * step);
                var result = BaseSpace.BivectorFromIsometryGeneratorMatrix(resultL);

                if (double.IsFinite(QuadraticSpacesUtils.MaxAbs(((DenseMatrix)result.CoefficientsMatrix).Values)))
                    return result;
            }
            catch (ArgumentException)
            {
                // Fall through to the BCH path.
            }
            catch (InvalidOperationException)
            {
                // Fall through to the BCH path.
            }
        }

        // Fallback path: with Z = log(e^(−X)·e^Y) computed by BCH, the interpolant is log(e^X·e^(tZ)).
        workspace ??= new BchWorkspace(Dimensions);

        var negated = BaseSpace.BivectorFromCoefficientsMatrix(CoefficientsMatrix * -1.0);
        var z = negated.BchCombinator(other, workspace);
        z.ScaleInPlace(t);

        return BchCombinator(z, workspace);
    }

    /// <summary>
    /// Returns the rotor R = exp(B) as a similitude, using the space's coefficient path. The coefficients are validated,
    /// and the exponential and factorisation are shared with the rest of the library.
    /// </summary>
    public TSimilitude Exp()
        => BaseSpace.SimilitudeFromBivectorCoefficientsMatrix(CoefficientsMatrix);

    /// <summary>Returns the matrix exponential exp(L) of the isometry generator, computed by the space's shared core.</summary>
    public Matrix<double> ExpAsMatrix()
        => BaseSpace.ExpOfIsometryGeneratorCore(GeneratorMatrix);

    /// <summary>
    /// Returns the commutator [B, B₂] with coefficients L₁·C₂ − L₂·C₁, projected onto exact skew-symmetry.
    /// </summary>
    /// <param name="b2">The second bivector.</param>
    /// <exception cref="ArgumentException">The two bivectors do not share the same metric.</exception>
    public TBivector Commutator(TBivector b2)
    {
        ArgumentNullException.ThrowIfNull(b2);

        if (!BaseSpace.IsSameMetric(b2.BaseSpace))
            throw new ArgumentException("Bivectors must belong to the same metric space.");

        var result = DenseMatrix.OfMatrix(GeneratorMatrix * b2.CoefficientsMatrix);
        result.Subtract(b2.GeneratorMatrix * CoefficientsMatrix, result);
        result.EnforceSkewSymmetryInPlace();

        return BaseSpace.BivectorFromCoefficientsMatrix(result);
    }

    /// <summary>
    /// Writes the commutator [B, B₂] into a caller-supplied buffer, using the isometry generators of both bivectors.
    /// The result is projected onto exact skew-symmetry.
    /// </summary>
    /// <param name="b2">The second bivector.</param>
    /// <param name="resultBuffer">The output matrix.</param>
    /// <param name="tempBuffer">Scratch matrix of the same size.</param>
    public void Commutator(TBivector b2, Matrix<double> resultBuffer, Matrix<double> tempBuffer)
    {
        var l1 = GetIsometryGeneratorMatrix();
        var l2 = b2.GetIsometryGeneratorMatrix();

        l1.Multiply(b2.CoefficientsMatrix, resultBuffer);
        l2.Multiply(CoefficientsMatrix, tempBuffer);
        resultBuffer.Subtract(tempBuffer, resultBuffer);
        resultBuffer.EnforceSkewSymmetryInPlace();
    }

    /// <summary>Returns the adjoint action ad_B(target) = [B, target], which is the commutator.</summary>
    /// <param name="target">The bivector acted upon.</param>
    public TBivector AdjointAction(TBivector target)
    {
        return Commutator(target);
    }

    /// <summary>
    /// Returns the Killing form of the Lie algebra of bivectors, K(B₁, B₂) = −2(n − 2)·⟨B₁, B₂⟩. The form is zero when n ≤ 2.
    /// </summary>
    /// <param name="other">The second bivector.</param>
    public double KillingForm(TBivector other)
    {
        var n = Dimensions;
        if (n <= 2) return 0.0;

        return -2.0 * (n - 2) * InnerProduct(other);
    }

    /// <summary>
    /// Returns the fourth-order Baker–Campbell–Hausdorff combination of this bivector X and y. The result is
    /// log(e^X·e^Y) ≈ X + Y + ½[X,Y] + 1/12·[X,[X,Y]] − 1/12·[Y,[X,Y]] − 1/24·[Y,[X,[X,Y]]]. It is accurate only when
    /// ‖X‖ and ‖Y‖ are small.
    /// </summary>
    /// <param name="y">The second bivector.</param>
    /// <param name="workspace">Optional scratch buffers. They are allocated when null or of the wrong size.</param>
    /// <exception cref="ArgumentException">The two bivectors do not share the same metric.</exception>
    public TBivector BchCombinator(TBivector y, BchWorkspace? workspace = null)
    {
        ArgumentNullException.ThrowIfNull(y);

        if (!BaseSpace.IsSameMetric(y.BaseSpace))
            throw new ArgumentException("Bivectors must belong to the same metric space.");

        var n = Dimensions;
        if (workspace is null || workspace.XY_C.RowCount != n)
            workspace = new BchWorkspace(n);

        var xC = CoefficientsMatrix;
        var xL = GeneratorMatrix;
        var yC = y.CoefficientsMatrix;
        var yL = y.GeneratorMatrix;

        // Build the nested brackets [X,Y], [X,[X,Y]], [Y,[X,Y]] and [Y,[X,[X,Y]]] in the workspace.
        Bracket(xC, xL, yC, yL, workspace.XY_C, workspace.XY_L, workspace);
        Bracket(xC, xL, workspace.XY_C, workspace.XY_L, workspace.X_XY_C, workspace.X_XY_L, workspace);
        Bracket(yC, yL, workspace.XY_C, workspace.XY_L, workspace.Y_XY_C, workspace.Y_XY_L, workspace);
        Bracket(yC, yL, workspace.X_XY_C, workspace.X_XY_L, workspace.Y_X_XY_C, workspace.Y_X_XY_L, workspace);

        // Sum the terms X + Y + ½[X,Y] + 1/12·[X,[X,Y]] − 1/12·[Y,[X,Y]] − 1/24·[Y,[X,[X,Y]]].
        var zC = DenseMatrix.OfMatrix(xC);
        zC.Add(yC, zC);

        workspace.XY_C.Multiply(1.0 / 2.0, workspace.TempA);
        zC.Add(workspace.TempA, zC);

        workspace.X_XY_C.Multiply(1.0 / 12.0, workspace.TempA);
        zC.Add(workspace.TempA, zC);

        workspace.Y_XY_C.Multiply(1.0 / 12.0, workspace.TempA);
        zC.Subtract(workspace.TempA, zC);

        workspace.Y_X_XY_C.Multiply(1.0 / 24.0, workspace.TempA);
        zC.Subtract(workspace.TempA, zC);

        return BaseSpace.BivectorFromCoefficientsMatrix(zC);
    }

    /// <summary>
    /// Returns the bivector mapped by a matrix M as M·C·Mᵀ, projected onto exact skew-symmetry. This is the action of a
    /// linear map on the bivector, with C transformed as a 2-tensor.
    /// </summary>
    /// <param name="matrixM">The mapping matrix.</param>
    public TBivector MapUsing(Matrix<double> matrixM)
    {
        var dim = Dimensions;

        var temp = DenseMatrix.Build.Dense(dim, dim);
        matrixM.Multiply(CoefficientsMatrix, temp);

        var mappedMatrix = DenseMatrix.Build.Dense(dim, dim);
        temp.TransposeAndMultiply(matrixM, mappedMatrix);

        mappedMatrix.EnforceSkewSymmetryInPlace();
        return BaseSpace.BivectorFromCoefficientsMatrix(mappedMatrix);
    }

    /// <summary>Returns the bivector mapped by a similitude, using the similitude's similarity matrix.</summary>
    /// <param name="similitude">The similitude.</param>
    public TBivector MapUsing(TSimilitude similitude)
    {
        return MapUsing(similitude.GetSimilarityMatrix());
    }

    /// <summary>
    /// Writes the bivector mapped by a similitude into a caller-supplied buffer, computing M·C·Mᵀ with
    /// <paramref name="tempBuffer"/> as scratch space. The result is projected onto exact skew-symmetry.
    /// </summary>
    /// <param name="similitude">The similitude.</param>
    /// <param name="resultBuffer">The output matrix.</param>
    /// <param name="tempBuffer">Scratch matrix, distinct from <paramref name="resultBuffer"/>.</param>
    /// <exception cref="ArgumentException">The two buffers are the same instance.</exception>
    public void MapUsing(TSimilitude similitude, Matrix<double> resultBuffer, Matrix<double> tempBuffer)
    {
        if (ReferenceEquals(resultBuffer, tempBuffer))
            throw new ArgumentException("resultBuffer and tempBuffer must be distinct to avoid aliasing.");

        var m = similitude.GetSimilarityMatrix();

        m.Multiply(CoefficientsMatrix, tempBuffer);

        tempBuffer.TransposeAndMultiply(m, resultBuffer);

        resultBuffer.EnforceSkewSymmetryInPlace();
    }

    /// <summary>
    /// Returns the bivector reflected in a hyperplane with normal n, computed as R·C·Rᵀ with the reflection
    /// R = I − 2·n·nᵀM/⟨n, n⟩. The reflection is applied through the one-reflection similitude, which acts on the bivector as an outermorphism.
    /// </summary>
    /// <param name="normalVector">The hyperplane normal n. It must satisfy ⟨n, n⟩ ≠ 0, because the reflection divides by it.</param>
    /// <exception cref="ArgumentException">The normal vector's dimension does not match the space.</exception>
    public TBivector ReflectInHyperplane(Vector<double> normalVector)
    {
        ArgumentNullException.ThrowIfNull(normalVector);

        if (normalVector.Count != Dimensions)
            throw new ArgumentException("Normal vector dimension must match the space dimension.", nameof(normalVector));

        return BaseSpace.Similitude(normalVector.ToColumnMatrix(), 1.0).MapBivector((TBivector)this);
    }

    /// <summary>
    /// Returns the bivector reflected through a subspace, computed as R·C·Rᵀ with R = 2P − I, where P = U·Wᵀ is the
    /// M-orthogonal projector onto the subspace. Here U = Q·G⁺ is the reciprocal frame and W = M·Q. The result is
    /// C + (X − Xᵀ) with X = U·(2V − 2U·V₃)ᵀ, V = C·W, and V₃ = Wᵀ·V. The method uses the subspace's cached M·Q and
    /// pseudo-inverse. When the subspace has dimension 0 or n, the reflection is the identity and the bivector is copied unchanged.
    /// </summary>
    /// <param name="subspace">The subspace to reflect through.</param>
    /// <exception cref="ArgumentException">The subspace belongs to a different metric space.</exception>
    public TBivector ReflectInSubspace(TSubspace subspace)
    {
        ArgumentNullException.ThrowIfNull(subspace);

        if (!BaseSpace.IsSameMetric(subspace.BaseSpace))
            throw new ArgumentException("Subspace must belong to the same metric space.", nameof(subspace));

        var n = Dimensions;
        var k = subspace.SubspaceDimensions;

        // The reflection through the zero-dimensional or whole space is the identity.
        if (k == 0 || k == n)
            return CopyOf(CoefficientsMatrix);

        var u = subspace.GetReciprocalBasis();          // Q·G⁺
        var w = subspace.MetricWeightedBasis;           // M·Q

        // Compute V = C·W, V₃ = Wᵀ·V, and then Y = 2V − 2U·V₃.
        var v = CoefficientsMatrix * w;
        var v3 = w.TransposeThisAndMultiply(v);

        var y = v.Multiply(2.0);
        y.Subtract((u * v3).Multiply(2.0), y);

        // X = U·Yᵀ. The correction C + (X − Xᵀ) is then added to C.
        var x = DenseMatrix.OfMatrix(u.TransposeAndMultiply(y));
        var xv = x.Values;

        var result = DenseMatrix.OfMatrix(CoefficientsMatrix);
        var values = result.Values;

        for (var j = 0; j < n; j++)
        {
            for (var i = 0; i < j; i++)
            {
                // Add (X − Xᵀ)ᵢⱼ to the upper entry and subtract it from the lower entry, which keeps the result skew.
                var delta = xv[j * n + i] - xv[i * n + j];
                values[j * n + i] += delta;
                values[i * n + j] -= delta;
            }
        }

        return BaseSpace.BivectorFromCoefficientsMatrix(result);
    }

    /// <summary>
    /// Applies the isometry generator to a vector, computing y = L·v. The result is written into <paramref name="result"/>,
    /// which is allocated when null.
    /// </summary>
    /// <param name="vector">The input vector v.</param>
    /// <param name="result">Optional output buffer.</param>
    /// <exception cref="ArgumentException">A dimension does not match the space.</exception>
    public sealed override Vector<double> ApplyMatrix(Vector<double> vector, Vector<double>? result = null)
    {
        ArgumentNullException.ThrowIfNull(vector);

        var n = Dimensions;
        if (vector.Count != n)
            throw new ArgumentException("Vector dimensions must match the space dimensions.", nameof(vector));

        result ??= new DenseVector(n);
        if (result.Count != n)
            throw new ArgumentException("Result dimensions must match the space dimensions.", nameof(result));

        // If the input and output alias, the input is copied first so that it is not overwritten during the product.
        var input = QuadraticSpacesUtils.ValuesOf(vector);
        if (ReferenceEquals(vector, result))
            input = (double[])input.Clone();

        if (result is DenseVector { Values: var output })
        {
            ApplyGenerator(input, output);
        }
        else
        {
            var buffer = new double[n];
            ApplyGenerator(input, buffer);
            for (var i = 0; i < n; i++) result[i] = buffer[i];
        }

        return result;
    }

    /// <summary>
    /// Applies the isometry generator L to an input span, writing y = L·x into <paramref name="output"/>.
    /// Handles overlapping input and output spans safely without corrupting entries during accumulation.
    /// </summary>
    /// <param name="input">The input span of length <see cref="Dimensions"/>.</param>
    /// <param name="output">The output span of length <see cref="Dimensions"/>.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="input"/> or <paramref name="output"/> does not match <see cref="Dimensions"/>.
    /// </exception>
    public sealed override void ApplyMatrix(ReadOnlySpan<double> input, Span<double> output)
    {
        var n = Dimensions;
        if (input.Length != n)
            throw new ArgumentException("Input span length must match the space dimensions.", nameof(input));

        if (output.Length != n)
            throw new ArgumentException("Output span length must match the space dimensions.", nameof(output));

        if (n == 0)
            return;

        if (SpansOverlap(input, output))
        {
            double[]? rented = null;
            Span<double> tempInput = n <= 256
                ? stackalloc double[n]
                : (rented = System.Buffers.ArrayPool<double>.Shared.Rent(n)).AsSpan(0, n);

            try
            {
                input.CopyTo(tempInput);
                ApplyGenerator(tempInput, output);
            }
            finally
            {
                if (rented is not null)
                    System.Buffers.ArrayPool<double>.Shared.Return(rented);
            }

            return;
        }

        ApplyGenerator(input, output);
    }

    /// <summary>
    /// Returns the left contraction v⌋B, which equals −L·v. The result is written into <paramref name="result"/> when supplied.
    /// </summary>
    /// <param name="vector">The input vector v.</param>
    /// <param name="result">Optional output buffer.</param>
    public sealed override Vector<double> LeftContractionWithVector(Vector<double> vector, Vector<double>? result = null)
    {
        var r = ApplyMatrix(vector, result);
        r.Multiply(-1.0, r);
        return r;
    }

    /// <summary>
    /// Returns the right contraction B⌊v, which equals L·v. The result is written into <paramref name="result"/> when supplied.
    /// </summary>
    /// <param name="vector">The input vector v.</param>
    /// <param name="result">Optional output buffer.</param>
    public sealed override Vector<double> RightContractionWithVector(Vector<double> vector, Vector<double>? result = null)
        => ApplyMatrix(vector, result);

    /// <summary>
    /// Projects a vector onto the support of the bivector. For a simple non-null blade the projection is −L²v/⟨B,B⟩.
    /// Otherwise the cached support projector is applied (see <see cref="ComputeSupportProjector"/>); it is the
    /// identity when L is invertible, so the projection of a generic bivector in even dimension returns the vector
    /// unchanged and its rejection is exactly zero. Simplicity is decided once per bivector by
    /// <see cref="IsSimpleBlade"/>, which is metric-free. The workspace is no longer needed and is ignored.
    /// </summary>
    /// <param name="vector">The input vector v.</param>
    /// <param name="workspace">Ignored; retained for compatibility.</param>
    /// <exception cref="ArgumentException">The vector's dimension does not match the space.</exception>
    public sealed override Vector<double> ProjectVector(Vector<double> vector, ProjectionWorkspace? workspace = null)
    {
        ArgumentNullException.ThrowIfNull(vector);

        var n = Dimensions;
        if (vector.Count != n)
            throw new ArgumentException("Vector dimensions must match the space dimensions.", nameof(vector));

        var normSquared = NormSquared();

        // Fast path for a simple non-null blade: the projection is −L²v/⟨B,B⟩.
        if (IsSimpleCached && IsNonNullNorm(normSquared))
        {
            var l2v = ApplyMatrix(ApplyMatrix(vector));
            l2v.Multiply(-1.0 / normSquared, l2v);
            return l2v;
        }

        // General path: the projector onto range(L) along ker(L). A new vector is always returned.
        return SupportProjector * vector;
    }

    /// <summary>
    /// Solves L·x = y for x in range(L), returning the least-squares solution. For a simple non-null blade this is
    /// −L·y/⟨B,B⟩. The solve is exact for y in range(L²). When L is nilpotent on part of its range (null blades, and
    /// degenerate metrics whose radical lies in range(L)), a vector in range(L) that is outside range(L²) has no exact
    /// solution in range(L). In that case the least-squares solution is returned.
    /// </summary>
    /// <param name="y">The right-hand side.</param>
    /// <param name="result">Optional output buffer.</param>
    /// <exception cref="ArgumentException">A dimension does not match the space.</exception>
    public Vector<double> SolveSupport(Vector<double> y, Vector<double>? result = null)
    {
        ArgumentNullException.ThrowIfNull(y);

        var n = Dimensions;
        if (y.Count != n)
            throw new ArgumentException("Vector dimensions must match the space dimensions.", nameof(y));

        result ??= new DenseVector(n);
        if (result.Count != n)
            throw new ArgumentException("Result dimensions must match the space dimensions.", nameof(result));

        var normSquared = NormSquared();

        // Closed form for a simple non-null blade: x = −L·y/⟨B,B⟩.
        if (IsSimpleCached && IsNonNullNorm(normSquared))
        {
            ApplyMatrix(y, result);
            result.Multiply(-1.0 / normSquared, result);
            return result;
        }

        // General case: multiply by the cached range solver U·(L·U)⁺.
        RangeSolver.Multiply(y, result);
        return result;
    }

}
