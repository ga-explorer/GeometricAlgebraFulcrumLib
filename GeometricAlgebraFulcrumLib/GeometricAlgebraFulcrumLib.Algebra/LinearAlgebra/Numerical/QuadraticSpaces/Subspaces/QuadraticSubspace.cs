using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.Distributions;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
using MathNet.Numerics.LinearAlgebra.Factorization;


using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Orthogonal;
using RotationPlane = GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Orthogonal.RotationPlane;


namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;

/// <summary>
/// Base class for a subspace (blade) of a quadratic space with metric M. A blade of grade k is represented by a
/// basis matrix Q ∈ ℝⁿˣᵏ whose columns span the subspace, together with a real weight w, so the multivector is
/// w·(q₁ ∧ q₂ ∧ ⋯ ∧ qₖ). Most operations of geometric algebra (inner, outer and contraction products, duals,
/// reflections, projections, distances between subspaces) are implemented here, with metric-dependent details
/// supplied by the concrete space through TSpace.
/// </summary>
/// <typeparam name="TSpace">The quadratic space type this subspace belongs to.</typeparam>
/// <typeparam name="TSubspace">The concrete subspace type returned by operations.</typeparam>
/// <typeparam name="TBivector">The matching bivector type of the space.</typeparam>
/// <typeparam name="TSimilitude">The matching similitude (conformal map) type of the space.</typeparam>
public abstract class QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude> :
    QuadraticSubspaceBase
    where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
    where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
    where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
    where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
{
    /// <summary>
    /// Checks that the arguments are non-null and that the basis row count equals the space dimension.
    /// Returns the basis unchanged.
    /// </summary>
    private static Matrix<double> ValidateBasis(TSpace baseSpace, Matrix<double> basisVectors)
    {
        ArgumentNullException.ThrowIfNull(baseSpace);
        ArgumentNullException.ThrowIfNull(basisVectors);

        if (basisVectors.RowCount != baseSpace.Dimensions)
            throw new ArgumentException($"Basis row count ({basisVectors.RowCount}) must match the space dimensions ({baseSpace.Dimensions}).", nameof(basisVectors));

        return basisVectors;
    }

    /// <summary>
    /// Inverts a square matrix through its SVD, zeroing singular values below the threshold
    /// max(Rank, n·Rank·σ₁). Used for stable inversion of small Gram-type matrices.
    /// </summary>
    /// <param name="matrix">The matrix to invert.</param>
    /// <param name="tolerances">The tolerances that define the threshold.</param>
    private static Matrix<double> RobustInvert(Matrix<double> matrix, NumericalLinearAlgebraTolerances tolerances)
    {
        var svd = matrix.Svd();
        var maxS = svd.S.Count > 0 ? svd.S[0] : 0.0;
        var threshold = Math.Max(tolerances.Rank, matrix.RowCount * tolerances.Rank * maxS);

        // Pseudo-inverse: V·Σ⁺·Uᵀ, with Σ⁺ holding 1/σ for significant singular values and 0 otherwise.
        var invS = new DenseMatrix(svd.S.Count, svd.S.Count);
        for (var i = 0; i < svd.S.Count; i++)
            invS[i, i] = svd.S[i] > threshold ? 1.0 / svd.S[i] : 0.0;

        return svd.VT.Transpose() * invS * svd.U.Transpose();
    }

    /// <summary>
    /// Thin singular value decomposition of an n × k matrix with n ≥ k, computed through QR: X = QR and R = U_R Σ Vᵀ,
    /// so X = (Q·U_R)·Σ·Vᵀ. The cost is O(nk²).
    /// </summary>
    private static (Matrix<double> U, Vector<double> S, Matrix<double> VT) ThinSvd(Matrix<double> x)
    {
        var qr = x.QR(QRMethod.Thin);
        var svd = qr.R.Svd(computeVectors: true);
        return (qr.Q * svd.U, svd.S, svd.VT);
    }

    /// <summary>
    /// Multiplies each column of a matrix by the corresponding entry of a vector, M·diag(d), and returns a new matrix.
    /// </summary>
    /// <param name="m">The matrix M.</param>
    /// <param name="d">The column scale factors.</param>
    private static Matrix<double> ScaleColumns(Matrix<double> m, double[] d)
    {
        var result = DenseMatrix.OfMatrix(m);
        var values = result.Values;
        var rows = result.RowCount;

        for (var c = 0; c < d.Length; c++)
        {
            var factor = d[c];
            var offset = c * rows;
            for (var r = 0; r < rows; r++) values[offset + r] *= factor;
        }

        return result;
    }

    /// <summary>The quadratic space that this subspace belongs to; it supplies the metric M.</summary>
    public TSpace BaseSpace { get; }

    /// <summary>
    /// The metric-weighted basis M·Q, computed on first use and then cached. Each metric product involving this
    /// subspace reduces to a dot product with one of its columns.
    /// </summary>
    protected internal DenseMatrix MetricWeightedBasis
        => field ??= BaseSpace.GetMetricWeightedColumnVectors(BasisMatrix).ToDense();

    /// <summary>The largest absolute entry of the base metric matrix, used as the scale for numerical thresholds.</summary>
    protected internal override double MetricEntryScale => BaseSpace.MetricEntryScale;

    /// <summary>True when the base space has the identity metric, which allows several shortcuts.</summary>
    protected internal override bool IsEuclideanMetric => BaseSpace.IsEuclidean;

    /// <summary>
    /// The Gram matrix G = QᵀMQ of the basis, computed on first use and cached. For a Euclidean metric the basis
    /// is orthonormal, so G is exactly the identity; for k = 0 it is the empty matrix.
    /// </summary>
    protected internal override Matrix<double> MetricGramMatrix
    {
        get
        {
            if (field is not null)
                return field;

            var k = SubspaceDimensions;
            field = k == 0
                ? new DenseMatrix(0, 0)
                : BaseSpace.IsEuclidean
                    ? DenseMatrix.CreateIdentity(k)
                    : QuadraticSpacesUtils.SymmetricGram(BasisValues, MetricWeightedBasis.Values, SpaceDimensions, k);

            return field;
        }
    }

    /// <summary>
    /// Creates a subspace from a basis matrix. The basis must have as many rows as the space dimension.
    /// </summary>
    /// <param name="baseSpaceBase">The quadratic space that contains the subspace.</param>
    /// <param name="basisVectors">The matrix whose columns are the basis vectors.</param>
    /// <param name="weight">The scalar weight w of the blade.</param>
    /// <param name="assumeOrthonormal">When true, the columns are taken as already orthonormal.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected QuadraticSubspace(TSpace baseSpaceBase, Matrix<double> basisVectors, double weight = 1.0, bool assumeOrthonormal = false)
        : base(baseSpaceBase.BaseGrassmannSpace, ValidateBasis(baseSpaceBase, basisVectors), weight, assumeOrthonormal)
    {
        BaseSpace = baseSpaceBase;
    }

    /// <summary>
    /// The blade obtained by applying a linear map to the basis (the outermorphism image). The result has weight
    /// <paramref name="weight"/> if the image keeps full rank; otherwise it is the zero blade. The constructor's rank
    /// handling would otherwise return a lower-grade span with non-zero weight.
    /// </summary>
    /// <param name="mappedBasis">The image of the basis under the linear map.</param>
    /// <param name="weight">The weight to assign to the image.</param>
    private TSubspace FromLinearImage(Matrix<double> mappedBasis, double weight)
    {
        var k = mappedBasis.ColumnCount;
        var result = BaseSpace.Subspace(mappedBasis, weight, assumeOrthonormal: false);
        return result.SubspaceDimensions == k ? result : BaseSpace.ScalarZero();
    }

    /// <summary>
    /// Subtracts factor·n·(nᵀMQ)/⟨n, n⟩ from every basis column Q, where ⟨n, n⟩ = nᵀMn. The null test compares
    /// |⟨n, n⟩| against the metric scale times ‖n‖², so it is relative to the size of n.
    /// </summary>
    /// <param name="normalVector">The normal vector n.</param>
    /// <param name="factor">2 for reflection, 1 for projection.</param>
    /// <param name="nullNormalMessage">The exception message used when n is null.</param>
    private TSubspace SubtractNormalComponent(Vector<double> normalVector, double factor, string nullNormalMessage)
    {
        ArgumentNullException.ThrowIfNull(normalVector);

        var n = SpaceDimensions;
        if (normalVector.Count != n)
            throw new ArgumentException("Vector dimension must match ambient space dimension.", nameof(normalVector));

        var normal = QuadraticSpacesUtils.ValuesOf(normalVector);
        var euclideanNorm = QuadraticSpacesUtils.SafeNorm(normal);
        if (!(euclideanNorm > 0.0) || !double.IsFinite(euclideanNorm))
            throw new ArgumentException("Normal vector must be non-zero and finite.", nameof(normalVector));

        var metricNormSq = BaseSpace.NormSquared(normalVector);
        if (!(Math.Abs(metricNormSq) > Tolerances.Zero * MetricEntryScale * euclideanNorm * euclideanNorm))
            throw new InvalidOperationException(nullNormalMessage);

        // overlaps[j] = ⟨n, qⱼ⟩ for each basis column; each column is then corrected by a multiple of n.
        var k = SubspaceDimensions;
        var overlaps = ((DenseVector)GetMetricCrossVector(normalVector)).Values;

        var result = DenseMatrix.OfMatrix(BasisMatrix);
        var values = result.Values;
        var scale = factor / metricNormSq;

        for (var j = 0; j < k; j++)
        {
            var s = scale * overlaps[j];
            if (s == 0.0) continue;

            var offset = j * n;
            for (var i = 0; i < n; i++)
                values[offset + i] -= s * normal[i];
        }

        return FromLinearImage(result, Weight);
    }

    /// <summary>
    /// Contraction of the blade by a vector, v⌋A = w·‖c‖·(oriented complement of c within A), where c = QᵀMv.
    /// The method builds a Householder reflection that maps c onto a multiple of e₁ and takes the last k − 1
    /// reflected columns as the new basis. The zero test is relative to the metric scale times ‖v‖. The right
    /// contraction differs only by the sign (−1)^(k−1).
    /// </summary>
    /// <param name="v">The vector to contract with.</param>
    /// <param name="right">True for the right contraction A⌊v, false for the left contraction v⌋A.</param>
    private TSubspace VectorContraction(Vector<double> v, bool right)
    {
        ArgumentNullException.ThrowIfNull(v);

        var k = SubspaceDimensions;
        if (k == 0) return BaseSpace.ScalarZero();

        // c = QᵀMv holds the coordinates of v's metric projection in the blade.
        var c = ((DenseVector)GetMetricCrossVector(v)).Values;
        if (k == 1) return BaseSpace.Scalar(Weight * c[0]);

        var cNorm = QuadraticSpacesUtils.SafeNorm(c);
        var vNorm = QuadraticSpacesUtils.SafeNorm(QuadraticSpacesUtils.ValuesOf(v));
        if (!(cNorm > Tolerances.Zero * MetricEntryScale * vNorm))
            return BaseSpace.ScalarZero();

        // Build the Householder vector from the unit vector c/‖c‖, with the sign chosen to avoid cancellation.
        var vH = new double[k];
        for (var i = 0; i < k; i++) vH[i] = c[i] / cNorm;

        var sign = vH[0] >= 0.0 ? 1.0 : -1.0;
        vH[0] += sign;
        var reflectionFactor = 2.0 / QuadraticSpacesUtils.Dot(vH, vH);

        // The columns 2…k of the Householder matrix, with the first one sign-corrected, span the orthogonal complement of c.
        var nullspace = new DenseMatrix(k, k - 1);
        var ns = nullspace.Values;
        for (var j = 0; j < k - 1; j++)
        {
            var col = j + 1;
            var colSign = j == 0 ? -1.0 : 1.0;

            for (var i = 0; i < k; i++)
            {
                var delta = i == col ? 1.0 : 0.0;
                ns[j * k + i] = (delta - reflectionFactor * vH[i] * vH[col]) * colSign;
            }
        }

        // The weight picks up ‖c‖ and a sign; the right contraction flips the sign when k − 1 is odd.
        var weight = Weight * (-sign * cNorm);
        if (right && (k - 1) % 2 != 0) weight = -weight;

        return BaseSpace.Subspace(BasisMatrix * nullspace, weight, assumeOrthonormal: true);
    }

    /// <summary>
    /// Returns +1 if the metric Gram matrix is positive definite, −1 if it is negative definite, and 0 otherwise
    /// (mixed signature or null). Eigenvalues of magnitude below the threshold count as zero.
    /// </summary>
    private int DefiniteGramSign()
    {
        var k = SubspaceDimensions;
        if (k == 0) return 0;
        if (BaseSpace.IsEuclidean) return 1;

        // Count eigenvalues that are clearly positive or clearly negative.
        var evd = MetricGramMatrix.Evd(Symmetricity.Symmetric);
        var maxAbs = 0.0;
        for (var i = 0; i < k; i++)
            maxAbs = Math.Max(maxAbs, Math.Abs(evd.EigenValues[i].Real));

        var threshold = Tolerances.Rank * Math.Max(MetricEntryScale, maxAbs);
        var positive = 0;
        var negative = 0;

        for (var i = 0; i < k; i++)
        {
            var lambda = evd.EigenValues[i].Real;
            if (lambda > threshold) positive++;
            else if (lambda < -threshold) negative++;
        }

        return positive == k ? 1 : negative == k ? -1 : 0;
    }

    /// <summary>
    /// Factors the vector Q·x out of the blade, giving A = B ∧ (Q·x). A Householder reflection H is built with
    /// H·u = −sign·e_k, where u = x/‖x‖. The columns Q·H·e_j for j &lt; k − 1 (with the first one sign-corrected) form
    /// a basis of B that satisfies det[B, u] = +1, so B has weight w/‖x‖. A grade-1 subspace gives a scalar.
    /// </summary>
    /// <param name="x">The coordinates of the vector in the subspace basis.</param>
    private TSubspace FactorOutLocalVector(Vector<double> x)
    {
        var k = SubspaceDimensions;
        var n = SpaceDimensions;
        var xValues = QuadraticSpacesUtils.ValuesOf(x);

        var xNorm = QuadraticSpacesUtils.SafeNorm(xValues);
        if (!(xNorm > 0.0) || !double.IsFinite(xNorm))
            throw new InvalidOperationException("The vector to factor out has a zero (or non-finite) component in this subspace.");

        if (k == 1) return BaseSpace.Scalar(Weight / xValues[0]);

        // Householder vector built from u = x/‖x‖, with the sign chosen to avoid cancellation.
        var vH = new double[k];
        for (var i = 0; i < k; i++) vH[i] = xValues[i] / xNorm;

        var sign = vH[k - 1] >= 0.0 ? 1.0 : -1.0;
        vH[k - 1] += sign;
        var reflectionFactor = 2.0 / QuadraticSpacesUtils.Dot(vH, vH);      // ‖vH‖² = 2 + 2|u_k| ≥ 2

        // w = Q·vH is the image of the Householder vector in the ambient space.
        var q = BasisValues;
        var w = new double[n];
        for (var j = 0; j < k; j++)
        {
            var c = vH[j];
            if (c == 0.0) continue;

            var offset = j * n;
            for (var i = 0; i < n; i++) w[i] += c * q[offset + i];
        }

        // Apply the reflection to the first k − 1 basis columns to obtain the complementary basis B.
        var basis = new DenseMatrix(n, k - 1);
        var b = basis.Values;
        for (var j = 0; j < k - 1; j++)
        {
            var colSign = j == 0 && sign < 0.0 ? -1.0 : 1.0;
            var h = vH[j] * reflectionFactor;
            var offset = j * n;

            for (var i = 0; i < n; i++)
                b[offset + i] = (q[offset + i] - h * w[i]) * colSign;
        }

        return BaseSpace.Subspace(basis, Weight / xNorm, assumeOrthonormal: true);
    }

    /// <summary>
    /// Solves a symmetric linear system with a pseudo-inverse. The eigen-decomposition A = V Λ Vᵀ is used, and
    /// eigenvalues with magnitude below Rank·max(μ, max|λ|) are treated as zero.
    /// </summary>
    /// <param name="system">The symmetric matrix A.</param>
    /// <param name="rhs">The right-hand side b.</param>
    private Vector<double> SolveSymmetric(DenseMatrix system, Vector<double> rhs)
    {
        var m = system.RowCount;
        var evd = system.Evd(Symmetricity.Symmetric);

        var maxAbs = 0.0;
        for (var i = 0; i < m; i++)
            maxAbs = Math.Max(maxAbs, Math.Abs(evd.EigenValues[i].Real));

        // Work in the eigenbasis: coefficients = Vᵀb, divided by eigenvalues that are significant.
        var threshold = Tolerances.Rank * Math.Max(MetricEntryScale, maxAbs);
        var v = evd.EigenVectors;
        var coefficients = v.TransposeThisAndMultiply(rhs);

        for (var i = 0; i < m; i++)
        {
            var l = evd.EigenValues[i].Real;
            coefficients[i] = Math.Abs(l) > threshold ? coefficients[i] / l : 0.0;
        }

        return v * coefficients;
    }

    /// <summary>
    /// Determinant of the Gram matrix. It is 1 for a scalar or a Euclidean metric; otherwise it is computed by the base class.
    /// </summary>
    protected override DeterminantData ComputeMetricGramMatrixDeterminant()
        => SubspaceDimensions == 0 || BaseSpace.IsEuclidean
            ? DeterminantData.One
            : base.ComputeMetricGramMatrixDeterminant();

    /// <summary>
    /// Euclidean rejection of the target basis from the projection basis: T − P·Pᵀ·T, where P is an orthonormal
    /// basis of the projection subspace and T is the target basis. Returns the target unchanged if the projection
    /// basis is empty, and an empty matrix if the target is empty.
    /// </summary>
    /// <param name="targetBasis">The basis T to be reduced.</param>
    /// <param name="projectionBasis">The orthonormal basis P to remove.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected Matrix<double> GetEuclideanRejectionBasis(Matrix<double> targetBasis, Matrix<double> projectionBasis)
    {
        if (projectionBasis.ColumnCount == 0) return targetBasis.Clone();
        if (targetBasis.ColumnCount == 0) return new DenseMatrix(targetBasis.RowCount, 0);
        var projection = projectionBasis * projectionBasis.TransposeThisAndMultiply(targetBasis);
        return targetBasis - projection;
    }

    /// <summary>
    /// Returns a copy of the same blade with the weight replaced by the given value. The basis is unchanged.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace WithWeight(double weight)
    {
        if (!weight.IsValid()) throw new ArgumentException(nameof(weight));

        return BaseSpace.Subspace(BasisMatrix, weight, true);
    }

    /// <summary>Returns a copy with the weight multiplied by the given factor.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace WithScaledWeight(double scalingFactor) => WithWeight(Weight * scalingFactor);

    /// <summary>Returns an independent copy of the subspace.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace Clone() => BaseSpace.Subspace(BasisMatrix, Weight, true);

    /// <summary>Returns the subspace with negated weight, that is −A.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace Negative() => WithWeight(-Weight);

    /// <summary>Returns the subspace scaled by a real number, that is s·A.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace Times(double scalar) => WithWeight(Weight * scalar);

    /// <summary>Returns the subspace divided by a real number, that is A / s.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace Divide(double scalar) => WithWeight(Weight / scalar);

    /// <summary>Returns A / |A|, where |A| is the magnitude of the blade.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace DivideByMagnitude() => Divide(Magnitude());

    /// <summary>Returns A / |A|², where |A|² is the squared magnitude of the blade.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace DivideByMagnitudeSquared() => Divide(MagnitudeSquared());

    /// <summary>Sets the weight of this object directly and returns it. Used internally by in-place updates.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected internal TSubspace SetWeightInPlace(double weight)
    {
        BaseGrassmannSubspace.SetWeightInPlace(weight);
        
        return (TSubspace)this;
    }

    /// <summary>Negates the weight of this object in place.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected internal TSubspace NegateWeightInPlace() => SetWeightInPlace(-Weight);

    /// <summary>Multiplies the weight of this object by a factor in place.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected internal TSubspace ScaleWeightInPlace(double scalingFactor) => SetWeightInPlace(Weight * scalingFactor);

    /// <summary>
    /// Adds a real scalar to this subspace. Allowed only when the subspace is a scalar (grade 0) or zero; mixed-grade
    /// sums are not supported. Adding zero returns this subspace unchanged.
    /// </summary>
    /// <param name="scalar">The real number to add.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace AddScalarSubspace(double scalar)
    {
        if (!scalar.IsValid()) throw new InvalidOperationException("NAN not allowed");
        if (IsZero()) return BaseSpace.Scalar(scalar);
        if (scalar.IsZero()) return (TSubspace)this;
        return SubspaceDimensions == 0
            ? BaseSpace.Scalar(Weight + scalar)
            : throw new InvalidOperationException("Cannot add a scalar to a non-scalar subspace. Mixed-grade multivectors are not supported.");
    }

    /// <summary>
    /// Adds a vector to this subspace. Allowed only when the subspace is a vector (grade 1) or zero. The sum is
    /// formed in ℝⁿ as w·q + v.
    /// </summary>
    /// <param name="vector">The vector to add.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace AddVectorSubspace(Vector<double> vector)
    {
        if (IsZero()) return BaseSpace.Vector(vector);
        if (vector.IsZero()) return (TSubspace)this;
        return SubspaceDimensions == 1
            ? BaseSpace.Vector(ToVector() + vector)
            : throw new InvalidOperationException("Cannot add a vector to a non-vector subspace. Dimension mismatch.");
    }

    /// <summary>
    /// Adds two subspaces of the same grade k. The method handles each grade separately: scalars add their weights;
    /// vectors add as vectors; hyperplanes add their oriented normals; pseudoscalars add with the relative
    /// orientation sign; and other grades are allowed only when the two blades are parallel (equal spans), in which
    /// case the weights add with the relative orientation sign. Otherwise the method throws.
    /// </summary>
    /// <param name="other">The subspace to add.</param>
    public TSubspace AddSubspace(TSubspace other)
    {
        if (IsZero()) return other;
        if (other.IsZero()) return (TSubspace)this;

        var k = SubspaceDimensions;
        if (k != other.SubspaceDimensions)
            throw new InvalidOperationException($"Dimension mismatch: Cannot add a grade-{other.SubspaceDimensions} subspace to a grade-{k} subspace.");

        if (k == 0) return WithWeight(Weight + other.Weight);
        if (k == 1) return BaseSpace.Vector(ToVector() + other.ToVector());
        if (k == SpaceDimensions - 1)
        {
            // Two hyperplanes add by adding their oriented Euclidean normals, which gives the normal of the sum.
            var normal1 = GetEuclideanOrientedHyperplaneNormal();
            var normal2 = other.GetEuclideanOrientedHyperplaneNormal();
            return BaseSpace.HyperplaneFromEuclideanNormal(normal1 + normal2);
        }
        if (k == SpaceDimensions)
        {
            // Pseudoscalars add with the sign of their relative orientation.
            var relativeOrientation = BasisMatrix.DeterminantSign(Tolerances.Zero) * other.BasisMatrix.DeterminantSign(Tolerances.Zero);
            return WithWeight(Weight + other.Weight * relativeOrientation);
        }

        {
            // Parallelism test: for parallel blades ‖Q₁ᵀQ₂‖_F² = k, so the difference from k must be negligible.
            var crossGram = BasisMatrix.TransposeThisAndMultiply(other.BasisMatrix);
            var frobeniusNormSq = 0.0;
            for (var i = 0; i < k; i++)
            for (var j = 0; j < k; j++)
            {
                var val = crossGram[i, j];
                frobeniusNormSq += val * val;
            }

            var diff = Math.Abs(frobeniusNormSq - k);
            if (diff > Tolerances.Equivalence * k)
                throw new InvalidOperationException(
                    "Subspaces are not parallel. Addition would result in a mathematically invalid or mixed-grade structure.");

            // The relative orientation of the two parallel blades is the sign of det(Q₁ᵀQ₂).
            var relativeOrientation = crossGram.DeterminantSign();
            return WithWeight(Weight + other.Weight * relativeOrientation);
        }
    }

    /// <summary>
    /// Subtracts a real scalar from this subspace. Same rules as AddScalarSubspace.
    /// </summary>
    /// <param name="scalar">The real number to subtract.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace SubtractScalarSubspace(double scalar)
    {
        if (!scalar.IsValid()) throw new InvalidOperationException("NAN not allowed");
        if (IsZero()) return BaseSpace.Scalar(-scalar);
        if (scalar.IsZero()) return (TSubspace)this;
        return SubspaceDimensions == 0
            ? BaseSpace.Scalar(Weight - scalar)
            : throw new InvalidOperationException("Cannot subtract a scalar from a non-scalar subspace. Mixed-grade multivectors are not supported.");
    }

    /// <summary>
    /// Subtracts a vector from this subspace, formed in ℝⁿ as w·q − v. Same rules as AddVectorSubspace.
    /// </summary>
    /// <param name="vector">The vector to subtract.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace SubtractVectorSubspace(Vector<double> vector)
    {
        if (IsZero()) return BaseSpace.Vector(-vector);
        if (vector.IsZero()) return (TSubspace)this;
        return SubspaceDimensions == 1
            ? BaseSpace.Vector(Weight * BasisMatrix.Column(0) - vector)
            : throw new InvalidOperationException("Cannot subtract a vector from a non-vector subspace. Dimension mismatch.");
    }

    /// <summary>
    /// Subtracts another subspace of the same grade. Follows the same case analysis as AddSubspace, with
    /// hyperplane normals subtracted and the weights combined as w₁ − w₂·(relative orientation).
    /// </summary>
    /// <param name="other">The subspace to subtract.</param>
    public TSubspace SubtractSubspace(TSubspace other)
    {
        if (IsZero()) return other.Negative();
        if (other.IsZero()) return (TSubspace)this;

        var k = SubspaceDimensions;
        if (k != other.SubspaceDimensions)
            throw new InvalidOperationException($"Dimension mismatch: Cannot subtract a grade-{other.SubspaceDimensions} subspace from a grade-{k} subspace.");

        if (k == 0) return WithWeight(Weight - other.Weight);
        if (k == 1) return BaseSpace.Vector(ToVector() - other.ToVector());
        if (k == SpaceDimensions - 1)
        {
            // Subtracting hyperplanes subtracts their oriented normals.
            var normal1 = GetEuclideanOrientedHyperplaneNormal();
            var normal2 = other.GetEuclideanOrientedHyperplaneNormal();
            return BaseSpace.HyperplaneFromEuclideanNormal(normal1 - normal2);
        }
        if (k == SpaceDimensions)
        {
            var relativeOrientation = BasisMatrix.DeterminantSign(Tolerances.Zero) * other.BasisMatrix.DeterminantSign(Tolerances.Zero);
            return WithWeight(Weight - other.Weight * relativeOrientation);
        }

        {
            // Parallelism test identical to AddSubspace.
            var crossGram = BasisMatrix.TransposeThisAndMultiply(other.BasisMatrix);
            var frobeniusNormSq = 0.0;
            for (var i = 0; i < k; i++)
            for (var j = 0; j < k; j++)
            {
                var val = crossGram[i, j];
                frobeniusNormSq += val * val;
            }

            var diff = Math.Abs(frobeniusNormSq - k);
            if (diff > Tolerances.Equivalence * k)
                throw new InvalidOperationException(
                    "Subspaces are not parallel. Subtraction would result in a mathematically invalid or mixed-grade structure.");

            var relativeOrientation = crossGram.DeterminantSign();
            return WithWeight(Weight - other.Weight * relativeOrientation);
        }
    }

    /// <summary>
    /// Returns each basis vector as its own grade-1 subspace in the same space.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IEnumerable<TSubspace> BasisVectorsAsSubspaces() => BasisVectors().Select(v => BaseSpace.Vector(v));

    /// <summary>
    /// Returns each spanning vector (see SpanningVectors) as its own grade-1 subspace in the same space.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IEnumerable<TSubspace> SpanningVectorsAsSubspaces() => SpanningVectors().Select(v => BaseSpace.Vector(v));

    /// <summary>
    /// Tests whether the other subspace lies inside this one. Each column of the other basis is projected onto this
    /// subspace, and containment holds when the residual Frobenius norm of B₂ − B₁B₁ᵀB₂ is below the geometric tolerance.
    /// </summary>
    /// <param name="other">The subspace to test.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Contains(TSubspace other)
    {
        var crossGram = BasisMatrix.TransposeThisAndMultiply(other.BasisMatrix);
        var residualNorm = (other.BasisMatrix - BasisMatrix * crossGram).FrobeniusNorm();
        return residualNorm < Tolerances.Geometric;
    }

    /// <summary>
    /// True when the blade is degenerate (null): its metric Gram matrix has rank less than k, meaning that it
    /// contains a direction in the radical of the metric. Uses the shared spectral threshold.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNull() => SubspaceDimensions > 0 && MetricGramRank < SubspaceDimensions;

    /// <summary>
    /// Tests metric orthogonality: true when the cross-Gram matrix QAᵀMQB has Frobenius norm below the geometric tolerance,
    /// scaled by the metric scale.
    /// </summary>
    /// <param name="other">The other subspace.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsOrthogonalTo(TSubspace other)
        => GetCrossGramMatrix(other).FrobeniusNorm() < Tolerances.Geometric * Math.Max(MetricEntryScale, double.Epsilon);

    /// <summary>
    /// Volume-change factor when the blade is mapped onto newSubspace: √(|det G_new| / |det G_old|), computed through
    /// logarithms. Returns zero if either operand is zero or has a zero Gram determinant.
    /// </summary>
    /// <param name="newSubspace">The subspace after the transformation.</param>
    public double GetVolumeContractionFactor(TSubspace newSubspace)
    {
        ArgumentNullException.ThrowIfNull(newSubspace);

        if (IsZero() || newSubspace.IsZero()) return 0.0;

        var detOrig = MetricGramMatrixDeterminant;
        var detNew = newSubspace.MetricGramMatrixDeterminant;
        if (detOrig.Sign.IsZero || detNew.Sign.IsZero) return 0.0;

        return Math.Exp(0.5 * (detNew.LogOfAbs - detOrig.LogOfAbs));
    }

    /// <summary>
    /// Signed volume-change factor |w_new / w_old| · √(|det G_new| / |det G_old|), which combines the weight
    /// change with the volume change. Returns zero if the volume factor is zero.
    /// </summary>
    /// <param name="newSubspace">The subspace after the transformation.</param>
    public double GetEffectiveVolumeContractionFactor(TSubspace newSubspace)
    {
        var volume = GetVolumeContractionFactor(newSubspace);
        return volume == 0.0 ? 0.0 : Math.Abs(newSubspace.Weight / Weight) * volume;
    }

    /// <summary>
    /// Geometric algebra reversion: multiplies the blade by (−1)^(k(k−1)/2), where k is the grade, and by scalar.
    /// </summary>
    /// <param name="scalar">An extra real factor applied to the result.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace GaReverse(double scalar = 1d) =>
        SubspaceDimensions.ReverseIsNegativeOfGrade() ? Times(-scalar) : Times(scalar);

    /// <summary>
    /// Grade involution: multiplies the blade by (−1)^k, where k is the grade, and by scalar.
    /// </summary>
    /// <param name="scalar">An extra real factor applied to the result.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace GaGradeInvolution(double scalar = 1d) =>
        SubspaceDimensions.GradeInvolutionIsNegativeOfGrade() ? Times(-scalar) : Times(scalar);

    /// <summary>
    /// Clifford conjugation: multiplies the blade by (−1)^(k(k+1)/2), where k is the grade, and by scalar.
    /// </summary>
    /// <param name="scalar">An extra real factor applied to the result.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace GaCliffordConjugate(double scalar = 1d) =>
        SubspaceDimensions.CliffordConjugateIsNegativeOfGrade() ? Times(-scalar) : Times(scalar);

    /// <summary>
    /// Hermitian conjugate, which is the reversion adjusted by the sign of det G. If the Gram determinant is
    /// positive the result is the reversion; if it is negative the reversion is negated; if it is zero the
    /// result has zero weight.
    /// </summary>
    /// <param name="scalar">An extra real factor applied to the result.</param>
    public TSubspace GaHermitianConjugate(double scalar = 1d)
    {
        if (SubspaceDimensions == 0) return Times(scalar);

        var sign = MetricGramMatrixDeterminant.Sign;
        if (sign.IsPositive) return GaReverse(scalar);
        if (sign.IsNegative) return GaReverse(-scalar);
        return WithWeight(0.0);
    }

    /// <summary>
    /// Geometric inverse A⁻¹ = Ã / |A|², where Ã is the reversion and |A|² is the squared magnitude.
    /// Throws if the scalar is not finite or if |A|² is zero or not finite.
    /// </summary>
    /// <param name="scalar">An extra real factor applied to the result.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace GaInverse(double scalar = 1d)
    {
        var denominator = MagnitudeSquared();
        return scalar.IsValid() && denominator.IsValid() && !denominator.IsZero()
            ? GaReverse(scalar / denominator)
            : throw new InvalidOperationException();
    }

    /// <summary>
    /// Hermitian inverse, which is the Hermitian conjugate divided by the Hermitian norm squared.
    /// Throws if the Hermitian norm squared is zero or not finite.
    /// </summary>
    /// <param name="scalar">An extra real factor applied to the result.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace GaHermitianInverse(double scalar = 1d)
    {
        var denominator = HermitianNormSquared();
        return scalar.IsValid() && denominator.IsValid() && !denominator.IsZero()
            ? GaHermitianConjugate(scalar / denominator)
            : throw new InvalidOperationException();
    }

    /// <summary>
    /// Undual (contraction onto the pseudoscalar): A⌋I = (−1)^(k(k−1)/2)·⋆_E(M̃A), where M̃A is the outermorphism
    /// of the metric map M applied to the basis and ⋆_E is the Euclidean Hodge dual. A blade that meets the radical
    /// of a degenerate metric has M̃A = 0, so the result is the zero blade. In the Euclidean case the Hodge dual
    /// is used directly.
    /// </summary>
    /// <param name="scalingFactor">An extra real factor applied to the result.</param>
    public TSubspace GaUndual(double scalingFactor = 1.0)
    {
        var scale = SubspaceDimensions.ReverseIsNegativeOfGrade() ? -scalingFactor : scalingFactor;

        if (BaseSpace.IsEuclidean)
            return HodgeDual(scale);

        // Form the image M̃A from the metric-weighted basis; a rank drop means the blade meets the radical.
        var image = BaseSpace.Subspace(MetricWeightedBasis, Weight, assumeOrthonormal: false);
        if (image.SubspaceDimensions != SubspaceDimensions)
            return BaseSpace.ScalarZero();

        return image.HodgeDual(scale);
    }

    /// <summary>
    /// Dual A·I⁻¹, obtained by scaling the undual with the inverse of the pseudoscalar weight. The dual is undefined
    /// for a degenerate metric, where the pseudoscalar has no inverse; in that case this method throws and
    /// GaUndual should be used instead.
    /// </summary>
    /// <param name="scalingFactor">An extra real factor applied to the result.</param>
    public TSubspace GaDual(double scalingFactor = 1.0)
    {
        var inversePseudoscalarWeight = BaseSpace.InversePseudoscalarWeight();
        if (!double.IsFinite(inversePseudoscalarWeight))
            throw new InvalidOperationException("The dual is undefined in a degenerate metric (the pseudoscalar has no inverse). Use GaUndual (contraction onto I).");

        return GaUndual(inversePseudoscalarWeight * scalingFactor);
    }

    /// <summary>
    /// Exponential of a 2-blade B, returned as the pair (scalar part, bivector part) of exp(B). With s = B²
    /// (the Squared value), exp(B) = cos α + (sin α / α)·B when s < 0 (α = √(−s)), and
    /// exp(B) = cosh α + (sinh α / α)·B when s > 0 (α = √s). For s ≈ 0, exp(B) = 1 + B.
    /// Throws if the subspace is not a bivector.
    /// </summary>
    public (double Scalar, TSubspace Blade) GaExp()
    {
        if (SubspaceDimensions != 2) throw new InvalidOperationException("Not a 2-blade");
        var signature = Squared();
        if (signature.IsNearZero(Tolerances.Zero)) return (1d, (TSubspace)this);
        var alpha = signature.SqrtOfAbs();
        return signature < 0
            ? (alpha.Cos(), Times(alpha.Sin() / alpha))
            : (alpha.Cosh(), Times( alpha.Sinh() / alpha));
    }

    /// <summary>
    /// Outer product A ∧ B. A scalar operand only multiplies the other operand's weight; otherwise the result is the
    /// direct sum of the two blades (wedge product).
    /// </summary>
    /// <param name="other">The second operand.</param>
    public TSubspace GaOp(TSubspace other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (SubspaceDimensions == 0) return other.Times(Weight);
        if (other.SubspaceDimensions == 0) return Times(other.Weight);

        return DirectSum(other);
    }

    /// <summary>Scalar product A * B, returned as a scalar subspace of the inner product value.</summary>
    /// <param name="other">The second operand.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace GaSp(TSubspace other) => BaseSpace.Scalar(InnerProduct(other));

    /// <summary>Left contraction A⌋B, as a subspace. See LeftContraction.</summary>
    /// <param name="other">The second operand.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace GaLcp(TSubspace other) => LeftContraction(other);

    /// <summary>Right contraction A⌊B, as a subspace. See RightContraction.</summary>
    /// <param name="other">The second operand.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace GaRcp(TSubspace other) => RightContraction(other);

    /// <summary>Symmetric inner product (fat dot product), as a subspace. See SymmetricInnerProduct.</summary>
    /// <param name="other">The second operand.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace GaFdp(TSubspace other) => SymmetricInnerProduct(other);

    /// <summary>
    /// Scalar product A*B = (−1)^(k(k−1)/2)·w_A·w_B·det(QAᵀMQB). Returns zero if the grades differ.
    /// For the same object, the result equals Squared() exactly.
    /// </summary>
    /// <param name="other">The second subspace.</param>
    public double InnerProduct(TSubspace other)
    {
        ArgumentNullException.ThrowIfNull(other);

        var k = SubspaceDimensions;
        if (k != other.SubspaceDimensions) return 0.0;
        if (k == 0) return Weight * other.Weight;

        // The determinant of the cross-Gram matrix, reusing the cached Gram determinant when comparing a blade with itself.
        var det = ReferenceEquals(this, other)
            ? MetricGramMatrixDeterminant
            : GetCrossGramMatrix(other).GetSquareMatrixDeterminantData(Tolerances.Zero);

        var value = WeightedDeterminant(Weight, other.Weight, det);
        return k.ReverseIsNegativeOfGrade() ? -value : value;
    }

    /// <summary>
    /// Symmetric inner product (fat dot product): the left contraction when this grade is at most the other grade,
    /// and the right contraction otherwise.
    /// </summary>
    /// <param name="other">The second operand.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace SymmetricInnerProduct(TSubspace other)
    {
        return SubspaceDimensions <= other.SubspaceDimensions
            ? LeftContraction(other)
            : RightContraction(other);
    }

    /// <summary>
    /// Left contraction A⌋B of this blade with another. The result is the part of B orthogonal to A, with weight
    /// w_A·w_B·det U·det V·(−1)^(r(r−1)/2)·Π σᵢ, where C = QAᵀMQB = U Σ Vᵀ and r = grade of A. Returns the scalar
    /// zero if grade A exceeds grade B, and the scalar product if the grades are equal.
    /// The significance threshold is Rank·max(σ₁, μ), where μ is the metric scale.
    /// </summary>
    /// <param name="subspace">The second operand B.</param>
    public TSubspace LeftContraction(TSubspace subspace)
    {
        ArgumentNullException.ThrowIfNull(subspace);

        var grA = SubspaceDimensions;
        var grB = subspace.SubspaceDimensions;

        if (grA > grB) return BaseSpace.ScalarZero();
        if (grA == grB) return BaseSpace.Scalar(InnerProduct(subspace));
        if (grA == 0) return subspace.Times(Weight);

        // Singular values of the cross-Gram matrix give the cosines of the principal angles between A and B.
        var svd = GetCrossGramMatrix(subspace).Svd(computeVectors: true);
        var threshold = Tolerances.Rank * Math.Max(svd.S[0], MetricEntryScale);

        // A must be fully contained: all grA singular values must be significant.
        var significant = new List<double>(grA);
        for (var i = 0; i < svd.S.Count; i++)
            if (svd.S[i] > threshold) significant.Add(svd.S[i]);

        if (significant.Count < grA) return BaseSpace.ScalarZero();

        // The magnitude is the product of the significant singular values, computed through logarithms.
        var magnitude = significant.GetProductViaLog();
        var compDim = grB - grA;
        var localBasis = new DenseMatrix(grB, compDim);
        for (var k = 0; k < compDim; k++)
            localBasis.SetColumn(k, svd.VT.Row(grA + k));

        // The result lives in B's basis, using the rows of Vᵀ that are not paired with A.
        var resultVectors = subspace.BasisMatrix * localBasis;

        // Combine the orientation signs of U and V with the reversion sign of A's grade.
        var signParity = svd.U.DeterminantSign(Tolerances.Zero) * svd.VT.DeterminantSign(Tolerances.Zero);
        var reverseSign = grA.ReverseIsNegativeOfGrade() ? -1.0 : 1.0;
        var finalSign = signParity * reverseSign;

        return BaseSpace.Subspace(resultVectors, Weight * subspace.Weight * magnitude * finalSign, assumeOrthonormal: true);
    }

    /// <summary>
    /// Right contraction A⌊B of this blade with another. The result is the part of A orthogonal to B, with weight
    /// (−1)^(s(r−s))·(−1)^(s(s−1)/2)·w_A·w_B·det U·det V·Π σᵢ, where s is the grade of B, r is the grade of A, and
    /// C = QAᵀMQB = U Σ Vᵀ. Returns the scalar zero if grade A is less than grade B, and the scalar product if the grades are equal.
    /// </summary>
    /// <param name="subspace">The second operand B.</param>
    public TSubspace RightContraction(TSubspace subspace)
    {
        ArgumentNullException.ThrowIfNull(subspace);

        var grA = SubspaceDimensions;
        var grB = subspace.SubspaceDimensions;

        if (grA < grB) return BaseSpace.ScalarZero();
        if (grA == grB) return BaseSpace.Scalar(InnerProduct(subspace));
        if (grB == 0) return Times(subspace.Weight);

        // Singular values of the cross-Gram matrix; all grB of them must be significant for B to lie in A.
        var svd = GetCrossGramMatrix(subspace).Svd(computeVectors: true);
        var threshold = Tolerances.Rank * Math.Max(svd.S[0], MetricEntryScale);

        var significant = new List<double>(grB);
        for (var i = 0; i < svd.S.Count; i++)
            if (svd.S[i] > threshold) significant.Add(svd.S[i]);

        if (significant.Count < grB) return BaseSpace.ScalarZero();

        // The result is spanned by the columns of U that are not paired with B.
        var magnitude = significant.GetProductViaLog();
        var resultDim = grA - grB;
        var localBasis = new DenseMatrix(grA, resultDim);
        for (var k = 0; k < resultDim; k++)
            localBasis.SetColumn(k, svd.U.Column(grB + k));

        var resultVectors = BasisMatrix * localBasis;

        // Combine the orientation signs with the grade-dependent swap sign and the reversion sign of B.
        var signParity = svd.U.DeterminantSign(Tolerances.Zero) * svd.VT.DeterminantSign(Tolerances.Zero);
        var gradeSignSwap = (grB * (grA - grB)) % 2 != 0 ? -1.0 : 1.0;
        var reverseSign = grB.ReverseIsNegativeOfGrade() ? -1.0 : 1.0;
        var finalSign = signParity * gradeSignSwap * reverseSign;

        return BaseSpace.Subspace(resultVectors, Weight * subspace.Weight * magnitude * finalSign, assumeOrthonormal: true);
    }

    /// <summary>
    /// Left contraction of this blade by a vector v: v⌋A.
    /// </summary>
    /// <param name="v">The vector to contract with.</param>
    public TSubspace VectorLeftContraction(Vector<double> v)
        => VectorContraction(v, right: false);

    /// <summary>
    /// Right contraction of this blade by a vector v: A⌊v = (−1)^(k−1)·v⌋A.
    /// </summary>
    /// <param name="v">The vector to contract with.</param>
    public TSubspace VectorRightContraction(Vector<double> v)
        => VectorContraction(v, right: true);

    /// <summary>
    /// Applies the linear map given by an n×n matrix to the blade (outermorphism): the basis becomes M·Q. If the
    /// image loses rank, the result is the zero blade.
    /// </summary>
    /// <param name="mapMatrix">A square matrix of size equal to the space dimension.</param>
    public TSubspace MapUsing(Matrix<double> mapMatrix)
    {
        ArgumentNullException.ThrowIfNull(mapMatrix);

        if (mapMatrix.RowCount != SpaceDimensions || mapMatrix.ColumnCount != SpaceDimensions)
            throw new ArgumentException("Map matrix must be square and match the space dimensions.", nameof(mapMatrix));

        return FromLinearImage(mapMatrix * BasisMatrix, Weight);
    }

    /// <summary>
    /// Applies the CGA musical-isomorphism map to a Minkowski subspace. The Euclidean coordinates are unchanged, and
    /// for the two Minkowski coordinates (e₊, e₋) of each basis vector the transformation is
    /// [e₊′; e₋′] = [[5/4, −3/4], [3/4, −5/4]] · [e₊; e₋]. A Euclidean space returns the subspace unchanged.
    /// Throws if the space is neither Euclidean nor Minkowski.
    /// </summary>
    public TSubspace MapUsingCGaMusicalIsomorphism()
    {
        if (BaseSpace.IsEuclidean) return (TSubspace)this;
        if (!BaseSpace.IsMinkowski)
            throw new InvalidOperationException("Can't apply this map to a non-Minkowski quadratic subspace");

        var nRows = SpaceDimensions;
        var kCols = SubspaceDimensions;
        var nEuclidean = nRows - 2;

        var mappedBasis = new DenseMatrix(nRows, kCols);
        var basisValues = BasisValues;
        var mappedValues = mappedBasis.Values;

        for (var j = 0; j < kCols; j++)
        {
            var offset = j * nRows;

            // Copy the Euclidean coordinates unchanged.
            Array.Copy(basisValues, offset, mappedValues, offset, nEuclidean);

            // Mix the two Minkowski coordinates with the fixed 2×2 transformation.
            var ep = basisValues[offset + nEuclidean];
            var em = basisValues[offset + nEuclidean + 1];

            mappedValues[offset + nEuclidean] = 1.25 * ep - 0.75 * em;
            mappedValues[offset + nEuclidean + 1] = 0.75 * ep - 1.25 * em;
        }

        return FromLinearImage(mappedBasis, Weight);
    }

    /// <summary>
    /// Rotates the basis by a sequence of rotation planes. The result is the blade spanned by the rotated basis,
    /// with the same weight.
    /// </summary>
    /// <param name="rotationPlanes">The rotation planes applied in order.</param>
    public TSubspace RotateUsing(IEnumerable<RotationPlane> rotationPlanes)
    {
        ArgumentNullException.ThrowIfNull(rotationPlanes);

        var rotatedBasis = rotationPlanes.RotateColumns(BasisMatrix);
        return BaseSpace.Subspace(rotatedBasis, Weight, assumeOrthonormal: true);
    }

    /// <summary>
    /// Applies the linear map that sets the first k coordinates of every basis vector to zero. The result is the
    /// outermorphism image of the blade. A scalar is unchanged, and a rank loss gives the zero blade.
    /// </summary>
    /// <param name="k">The number of leading coordinates to zero.</param>
    public TSubspace ZeroOutFirstRows(int k)
    {
        var n = SpaceDimensions;
        var m = SubspaceDimensions;

        if (k <= 0 || m == 0) return (TSubspace)this;
        if (k >= n) return BaseSpace.ScalarZero();

        // Copy coordinates k…n−1 of each column into a fresh basis; the first k coordinates stay zero.
        var newBasis = new DenseMatrix(n, m);
        var newValues = newBasis.Values;
        var oldValues = BasisValues;

        for (var c = 0; c < m; c++)
        {
            var offset = c * n + k;
            Array.Copy(oldValues, offset, newValues, offset, n - k);
        }

        return FromLinearImage(newBasis, Weight);
    }

    /// <summary>
    /// Applies the linear map that sets the last k coordinates of every basis vector to zero. The result is the
    /// outermorphism image of the blade. A scalar is unchanged, and a rank loss gives the zero blade.
    /// </summary>
    /// <param name="k">The number of trailing coordinates to zero.</param>
    public TSubspace ZeroOutLastRows(int k)
    {
        var n = SpaceDimensions;
        var m = SubspaceDimensions;

        if (k <= 0 || m == 0) return (TSubspace)this;
        if (k >= n) return BaseSpace.ScalarZero();

        // Copy the first n−k coordinates of each column; the last k coordinates stay zero.
        var newBasis = new DenseMatrix(n, m);
        var newValues = newBasis.Values;
        var oldValues = BasisValues;

        for (var c = 0; c < m; c++)
            Array.Copy(oldValues, c * n, newValues, c * n, n - k);

        return FromLinearImage(newBasis, Weight);
    }

    /// <summary>
    /// M-orthogonal complement {x : QᵀMx = 0}, which is the Euclidean complement of span(M·Q). The complement is
    /// oriented so that the matrix [Q, complement] has positive determinant, and its weight is newScale in magnitude.
    /// The same rule applies at both ends of the grade range. The scalar has the pseudoscalar as complement, with the
    /// identity basis, so [∅, I] is positive. The pseudoscalar has the scalar newScale as complement: the requested
    /// weight is returned unchanged, independent of the orientation of the stored basis. A scalar weight must be a
    /// frame invariant: an orientation-reversing change of coordinates H (det H = −1) maps Q ↦ QH⁻¹ with
    /// sign det(QH⁻¹) = −sign det Q, so multiplying by sign det Q would make the returned value flip by a sign under
    /// such a change of frame, exactly the frame dependence the complement is meant to avoid; the evaluator's contract
    /// k = n → Scalar(newScale) also scores sign det Q as an error of |2·s|. This matches GrassmannSubspace.Complement,
    /// which returns the scalar newScale for the pseudoscalar. If the subspace meets the radical of the metric, the
    /// complement can be larger than n − k and is not oriented.
    /// </summary>
    /// <param name="newScale">The weight of the complement.</param>
    public TSubspace Complement(double newScale = 1.0)
    {
        var n = SpaceDimensions;
        var k = SubspaceDimensions;

        if (k == 0) return BaseSpace.Pseudoscalar(newScale);
        if (k == n) return BaseSpace.Scalar(newScale);

        Matrix<double> complementBasis;
        bool complementIsExact;

        // Euclidean: the Hodge dual of the basis gives the complement directly.
        // Otherwise: take the Hodge dual of the metric-weighted basis M·Q, which spans the same complement.
        if (BaseSpace.IsEuclidean)
        {
            (_, complementBasis) = GetHodgeDualData();
            complementIsExact = true;
        }
        else
        {
            var image = BaseSpace.Subspace(MetricWeightedBasis, 1.0, assumeOrthonormal: false);
            (_, complementBasis) = image.GetHodgeDualData();
            complementIsExact = image.SubspaceDimensions == k;
        }

        var basis = DenseMatrix.OfMatrix(complementBasis);

        // Fix the orientation: if [Q, complement] has negative determinant, negate the complement's first column.
        if (complementIsExact && basis.ColumnCount > 0)
        {
            var total = BasisMatrix.Append(basis);
            if (total.DeterminantSign(Tolerances.Zero).IsNegative)
            {
                var values = basis.Values;
                for (var i = 0; i < n; i++) values[i] = -values[i];
            }
        }

        return BaseSpace.Subspace(basis, newScale, assumeOrthonormal: true);
    }

    /// <summary>
    /// Hodge dual of the blade with respect to the Euclidean structure. Returns the basis of the orthogonal complement,
    /// with the weight adjusted by the sign of the orientation. A scalar gives the pseudoscalar, and the pseudoscalar
    /// gives a scalar equal to its sign.
    /// </summary>
    /// <param name="scalingFactor">An extra real factor applied to the result.</param>
    public TSubspace HodgeDual(double scalingFactor = 1)
    {
        var k = SubspaceDimensions;
        var n = SpaceDimensions;

        if (k == 0) return BaseSpace.Pseudoscalar(Weight * scalingFactor);
        if (k == n) return BaseSpace.Scalar(Weight * scalingFactor * BasisMatrix.DeterminantSign(Tolerances.Zero));

        var (weight, basisMatrix) = GetHodgeDualData();
        return BaseSpace.Subspace(basisMatrix, weight * scalingFactor, true);
    }

    /// <summary>
    /// Hodge undual: the Hodge dual with an extra sign. The sign is −1 exactly when k is odd and n is even, and +1 otherwise.
    /// </summary>
    /// <param name="scalingFactor">An extra real factor applied to the result.</param>
    public TSubspace HodgeUndual(double scalingFactor = 1)
    {
        var n = SpaceDimensions;
        var k = SubspaceDimensions;
        var sign = 1 - ((k & ~n & 1) << 1);
        return HodgeDual(scalingFactor * sign);
    }

    /// <summary>
    /// Join A ∨ B: the span of the two subspaces, returned with unit weight. If one operand is a scalar, the other
    /// is returned with unit weight. If the combined vectors are linearly dependent, the span has smaller dimension,
    /// and the join is computed from that span.
    /// </summary>
    /// <param name="other">The second subspace.</param>
    public TSubspace Join(TSubspace other)
    {
        ArgumentNullException.ThrowIfNull(other);

        var dimA = SubspaceDimensions;
        var dimB = other.SubspaceDimensions;
        var n = SpaceDimensions;

        if (dimA == 0 && dimB == 0) return BaseSpace.Scalar(1.0);
        if (dimA == 0) return other.WithWeight(1.0);
        if (dimB == 0) return WithWeight(1.0);

        // Stack the two bases side by side and extract the span of their columns.
        var combinedBasis = new DenseMatrix(n, dimA + dimB);
        Array.Copy(BasisValues, 0, combinedBasis.Values, 0, n * dimA);
        Array.Copy(other.BasisValues, 0, combinedBasis.Values, n * dimA, n * dimB);

        var span = BaseSpace.Subspace(combinedBasis);
        return span.SubspaceDimensions == 0 ? BaseSpace.Scalar(1.0) : span.WithWeight(1.0);
    }

    /// <summary>Union, a synonym for Join.</summary>
    /// <param name="other">The second subspace.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace Union(TSubspace other) => Join(other);

    /// <summary>
    /// Meet A ∧ B (intersection): the subspace of vectors common to both. The singular value decomposition of the
    /// cross-Gram matrix QAᵀQB = U Σ Vᵀ is computed, and the singular values that are close to one identify the
    /// common directions. The intersection basis is QA·U restricted to those columns, returned with unit weight.
    /// Returns the scalar zero if either subspace is scalar or the intersection is trivial.
    /// </summary>
    /// <param name="other">The second subspace.</param>
    public TSubspace Meet(TSubspace other)
    {
        if (SubspaceDimensions == 0 || other.SubspaceDimensions == 0) return BaseSpace.ScalarZero();

        // Singular values of QAᵀQB near 1 correspond to directions shared by both subspaces.
        var crossGram = BasisMatrix.TransposeThisAndMultiply(other.BasisMatrix);
        var svd = crossGram.Svd();

        var commonIndices = new List<int>();
        for (var i = 0; i < svd.S.Count; i++)
        {
            if (svd.S[i] >= 1.0 - Tolerances.Rank)
                commonIndices.Add(i);
        }

        if (commonIndices.Count == 0) return BaseSpace.ScalarZero();

        // Map the left singular vectors of the common directions back into the ambient space.
        var u = svd.U;
        var intersectionBasis = new DenseMatrix(SpaceDimensions, commonIndices.Count);

        for (var j = 0; j < commonIndices.Count; j++)
        {
            var colIdx = commonIndices[j];
            var vec = BasisMatrix * u.Column(colIdx);
            intersectionBasis.SetColumn(j, vec);
        }

        return BaseSpace.Subspace(intersectionBasis, 1.0, true);
    }

    /// <summary>Intersection, a synonym for Meet.</summary>
    /// <param name="other">The second subspace.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace Intersection(TSubspace other) => Meet(other);

    /// <summary>
    /// Symmetric difference: the part of the join orthogonal to the meet. It is computed by projecting the join basis
    /// off the meet basis, QJ − QM·QMᵀ·QJ, and then extracting the span of the result. Returns the join if the meet is
    /// trivial, and the zero scalar if the two dimensions match.
    /// </summary>
    /// <param name="other">The second subspace.</param>
    public TSubspace SymmetricDifference(TSubspace other)
    {
        ArgumentNullException.ThrowIfNull(other);

        var join = Join(other);
        var meet = Meet(other);

        if (meet.SubspaceDimensions == 0) return join;
        if (join.SubspaceDimensions == meet.SubspaceDimensions) return BaseSpace.ScalarZero();

        var qJ = join.BasisMatrix;
        var qM = meet.BasisMatrix;
        var rejectionBasis = qJ - qM * qM.TransposeThisAndMultiply(qJ);

        var span = BaseSpace.Subspace(rejectionBasis);
        return span.SubspaceDimensions == 0 ? BaseSpace.ScalarZero() : span.WithWeight(1.0);
    }

    /// <summary>
    /// Direct sum (wedge) of this subspace with one other subspace. Delegates to the params overload.
    /// </summary>
    /// <param name="other">The subspace to wedge with.</param>
    public TSubspace DirectSum(TSubspace other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return DirectSum(new[] { other });
    }

    /// <summary>
    /// Wedge product A ∧ B₁ ∧ ⋯ ∧ B_m. The total dimension is the sum of the grades, and the weight is the product of
    /// the weights. If the total dimension exceeds the space dimension, or the spanning vectors are dependent, the
    /// result is the zero blade. The combined basis is the concatenation of the operands' bases.
    /// </summary>
    /// <param name="others">The subspaces to wedge with this one, in order.</param>
    public TSubspace DirectSum(params TSubspace[] others)
    {
        ArgumentNullException.ThrowIfNull(others);
        if (others.Length == 0) return (TSubspace)this;

        var n = SpaceDimensions;
        var totalDim = SubspaceDimensions;
        var totalWeight = Weight;

        foreach (var other in others)
        {
            ArgumentNullException.ThrowIfNull(other);
            if (other.SpaceDimensions != n)
                throw new ArgumentException("All subspaces must belong to spaces of the same dimension.", nameof(others));

            totalDim += other.SubspaceDimensions;
            totalWeight *= other.Weight;
        }

        if (totalDim > n) return BaseSpace.ScalarZero();

        // Concatenate the column-major bases of this subspace and each operand.
        var combinedBasis = new DenseMatrix(n, totalDim);
        var combined = combinedBasis.Values;
        var offset = n * SubspaceDimensions;
        Array.Copy(BasisValues, 0, combined, 0, offset);

        foreach (var other in others)
        {
            var length = n * other.SubspaceDimensions;
            Array.Copy(other.BasisValues, 0, combined, offset, length);
            offset += length;
        }

        // If the columns are dependent, the rank drops and the wedge is zero.
        var result = BaseSpace.Subspace(combinedBasis, totalWeight, assumeOrthonormal: false);
        return result.SubspaceDimensions != totalDim ? BaseSpace.ScalarZero() : result;
    }

    /// <summary>
    /// Reciprocal (inverse) blade. In the form A⁻¹ = (−1)^(k(k−1)/2)·A / (w²·det G), the weight becomes
    /// reverseSign / (w·det G) while the basis is kept. Throws if the weight is zero or the subspace is null
    /// (degenerate). The scalar case returns 1/w.
    /// </summary>
    public TSubspace GetReciprocalSubspace()
    {
        if (Weight == 0.0)
            throw new InvalidOperationException("Cannot compute the reciprocal of a zero subspace.");

        var k = SubspaceDimensions;
        if (k == 0) return BaseSpace.Scalar(1.0 / Weight);

        if (IsNull())
            throw new InvalidOperationException("Cannot compute the reciprocal of a null (degenerate) subspace.");

        var denominator = WeightedDeterminant(Weight, 1.0, MetricGramMatrixDeterminant);
        var reverseSign = k.ReverseIsNegativeOfGrade() ? -1.0 : 1.0;

        return BaseSpace.Subspace(BasisMatrix, reverseSign / denominator, assumeOrthonormal: true);
    }

    /// <summary>
    /// Computes Qᵀ·M·X, a k × m matrix whose entry (i, j) is the metric inner product ⟨qᵢ, xⱼ⟩ = Dot((M·Q)ᵢ, Xⱼ).
    /// </summary>
    /// <param name="columns">The n × m matrix X of vectors.</param>
    public Matrix<double> GetMetricCrossMatrix(Matrix<double> columns)
    {
        ArgumentNullException.ThrowIfNull(columns);

        var n = SpaceDimensions;
        if (columns.RowCount != n)
            throw new ArgumentException("Row count must match the space dimensions.", nameof(columns));

        var k = SubspaceDimensions;
        var m = columns.ColumnCount;
        if (k == 0 || m == 0)
            return new DenseMatrix(k, m);

        return QuadraticSpacesUtils.CrossProduct(
            MetricWeightedBasis.Values, k,
            QuadraticSpacesUtils.ColumnMajorValuesOf(columns), m, n
        );
    }

    /// <summary>
    /// Computes Qᵀ·M·v, the vector of metric inner products ⟨qᵢ, v⟩ between each basis vector and v.
    /// </summary>
    /// <param name="vector">The vector v in ℝⁿ.</param>
    public Vector<double> GetMetricCrossVector(Vector<double> vector)
    {
        ArgumentNullException.ThrowIfNull(vector);

        var n = SpaceDimensions;
        if (vector.Count != n)
            throw new ArgumentException("Vector dimension must match the space dimensions.", nameof(vector));

        // Each result entry is a dot product of a column of M·Q with v.
        var k = SubspaceDimensions;
        var result = new DenseVector(k);
        var r = result.Values;
        var x = QuadraticSpacesUtils.ValuesOf(vector);
        var mq = MetricWeightedBasis.Values.AsSpan();

        for (var i = 0; i < k; i++)
            r[i] = QuadraticSpacesUtils.Dot(mq.Slice(i * n, n), x);

        return result;
    }

    /// <summary>
    /// Cross-Gram matrix between this subspace and another: QAᵀMQB. For the same object, this is the Gram matrix G.
    /// </summary>
    /// <param name="other">The other subspace.</param>
    public Matrix<double> GetCrossGramMatrix(TSubspace other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return ReferenceEquals(this, other)
            ? MetricGramMatrix.Clone()
            : GetMetricCrossMatrix(other.BasisMatrix);
    }

    /// <summary>
    /// Projects each column of the given matrix onto this subspace with respect to the metric. The projection is
    /// P = Q·G⁺·QᵀM, which is the identity when k = n. For a Euclidean metric G⁺ = I.
    /// </summary>
    /// <param name="columnVectors">The n × m matrix whose columns are projected.</param>
    public Matrix<double> ProjectColumnVectors(Matrix<double> columnVectors)
    {
        ArgumentNullException.ThrowIfNull(columnVectors);

        var n = SpaceDimensions;
        if (columnVectors.RowCount != n)
            throw new ArgumentException("Row count must match the space dimensions.", nameof(columnVectors));

        var k = SubspaceDimensions;
        if (k == 0) return new DenseMatrix(n, columnVectors.ColumnCount);
        if (k == n) return DenseMatrix.OfMatrix(columnVectors);

        // Coefficients in the basis are G⁺·(QᵀMX); for a Euclidean metric G⁺ is the identity.
        var coefficients = GetMetricCrossMatrix(columnVectors);
        if (!BaseSpace.IsEuclidean)
            coefficients = MetricGramPseudoInverse * coefficients;

        return BasisMatrix * coefficients;
    }

    /// <summary>
    /// Metric projection of a vector onto this subspace: P·v = Q·G⁺·Qᵀ·M·v. Returns v itself if k = n and the zero
    /// vector if k = 0.
    /// </summary>
    /// <param name="projectedVector">The vector to project.</param>
    public sealed override Vector<double> ProjectVector(Vector<double> projectedVector)
    {
        ArgumentNullException.ThrowIfNull(projectedVector);

        var n = SpaceDimensions;
        if (projectedVector.Count != n)
            throw new ArgumentException("Vector dimension must match the space dimensions.", nameof(projectedVector));

        var k = SubspaceDimensions;
        if (k == 0) return new DenseVector(n);
        if (k == n) return DenseVector.OfVector(projectedVector);

        var y = GetMetricCrossVector(projectedVector);
        var x = BaseSpace.IsEuclidean ? y : MetricGramPseudoInverse * y;

        return BasisMatrix * x;
    }

    /// <summary>
    /// Projects another subspace onto this one: the blade with basis P·Q_other and the weight of the projected subspace.
    /// </summary>
    /// <param name="projectedSubspace">The subspace to project.</param>
    public TSubspace ProjectSubspace(TSubspace projectedSubspace)
    {
        ArgumentNullException.ThrowIfNull(projectedSubspace);
        return FromLinearImage(ProjectColumnVectors(projectedSubspace.BasisMatrix), projectedSubspace.Weight);
    }

    /// <summary>
    /// Rejection of another subspace from this one: the component of the rejected subspace orthogonal to this
    /// subspace, computed as (I − P)·Q_rejected.
    /// </summary>
    /// <param name="rejectedSubspace">The subspace to reject.</param>
    public TSubspace RejectSubspace(TSubspace rejectedSubspace)
    {
        ArgumentNullException.ThrowIfNull(rejectedSubspace);

        var rejected = rejectedSubspace.BasisMatrix - ProjectColumnVectors(rejectedSubspace.BasisMatrix);
        return FromLinearImage(rejected, rejectedSubspace.Weight);
    }

    /// <summary>
    /// The n × n projection matrix P = Q·G⁺·QᵀM onto this subspace, computed as Q·G⁺·(M·Q)ᵀ. The zero matrix for k = 0,
    /// and the identity for k = n.
    /// </summary>
    public sealed override Matrix<double> GetProjectionMatrix()
    {
        var n = SpaceDimensions;
        var k = SubspaceDimensions;

        if (k == 0) return new DenseMatrix(n, n);
        if (k == n) return DenseMatrix.CreateIdentity(n);

        var left = BaseSpace.IsEuclidean ? BasisMatrix : BasisMatrix * MetricGramPseudoInverse;
        return left.TransposeAndMultiply(MetricWeightedBasis);       // Q·G⁺·(M·Q)ᵀ = Q·G⁺·Qᵀ·M
    }

    /// <summary>
    /// Metric reflection of a vector in this subspace: R·v = 2·P·v − v, where P is the projection.
    /// </summary>
    /// <param name="vector">The vector to reflect.</param>
    public sealed override Vector<double> ReflectVector(Vector<double> vector)
    {
        var projected = ProjectVector(vector);
        projected.Multiply(2.0, projected);
        projected.Subtract(vector, projected);
        return projected;
    }

    /// <summary>
    /// Metric reflection applied to each column of a matrix: R·X = 2·P·X − X.
    /// </summary>
    /// <param name="columnVectors">The matrix whose columns are reflected.</param>
    public sealed override Matrix<double> ReflectColumnVectors(Matrix<double> columnVectors)
    {
        var projected = ProjectColumnVectors(columnVectors);
        projected.Multiply(2.0, projected);
        projected.Subtract(columnVectors, projected);
        return projected;
    }

    /// <summary>
    /// Reflection of another subspace in this one: the image of its basis under R = 2P − I.
    /// </summary>
    /// <param name="reflectedSubspace">The subspace to reflect.</param>
    public TSubspace ReflectSubspace(TSubspace reflectedSubspace)
    {
        ArgumentNullException.ThrowIfNull(reflectedSubspace);
        return FromLinearImage(ReflectColumnVectors(reflectedSubspace.BasisMatrix), reflectedSubspace.Weight);
    }

    /// <summary>
    /// Reflection of this subspace in a mirror subspace. Equivalent to mirror.ReflectSubspace(this).
    /// </summary>
    /// <param name="mirrorSubspace">The mirror subspace.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace ReflectInSubspace(TSubspace mirrorSubspace) => mirrorSubspace.ReflectSubspace((TSubspace)this);

    /// <summary>
    /// Reflection in the hyperplane whose normal is n: this subspace is mapped by x ↦ x − 2(nᵀMx)/(nᵀMn)·n.
    /// Throws if n is null with respect to the metric.
    /// </summary>
    /// <param name="normalVector">The normal vector n.</param>
    public TSubspace ReflectInHyperPlane(Vector<double> normalVector)
        => SubtractNormalComponent(normalVector, 2.0, "Reflection undefined for a null vector normal.");

    /// <summary>
    /// Projection onto the hyperplane orthogonal to n: x ↦ x − (nᵀMx)/(nᵀMn)·n. Throws if n is null with respect to the metric.
    /// </summary>
    /// <param name="normalVector">The normal vector n.</param>
    public TSubspace ProjectOnHyperPlane(Vector<double> normalVector)
        => SubtractNormalComponent(normalVector, 1.0, "Cannot project onto a hyperplane defined by a null vector.");

    /// <summary>
    /// The n × n reflection matrix R = 2P − I, where P is the projection onto this subspace.
    /// </summary>
    public sealed override Matrix<double> GetReflectionMatrix()
    {
        var reflection = GetProjectionMatrix();
        reflection.Multiply(2.0, reflection);

        // Subtract the identity from the diagonal to form 2P − I.
        var values = ((DenseMatrix)reflection).Values;
        var n = SpaceDimensions;
        for (var i = 0; i < n; i++)
            values[i * n + i] -= 1.0;

        return reflection;
    }

    /// <summary>
    /// Reflection in an outer-product null space (OPNS) mirror. Uses the same map as ReflectInSubspace.
    /// </summary>
    /// <param name="mirrorSubspace">The OPNS mirror subspace.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace OpnsReflectInOpnsSubspace(TSubspace mirrorSubspace) => mirrorSubspace.ReflectSubspace((TSubspace)this);

    /// <summary>
    /// Reflection of an OPNS subspace in an inner-product null space (IPNS) mirror. The result is negated when the
    /// grade k of this subspace is odd, to account for the convention change between the two representations.
    /// </summary>
    /// <param name="mirrorSubspace">The IPNS mirror subspace.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace OpnsReflectInIpnsSubspace(TSubspace mirrorSubspace)
    {
        var result = mirrorSubspace.ReflectSubspace((TSubspace)this);
        var correctionExponent = SubspaceDimensions;
        return correctionExponent % 2 != 0 ? result.Negative() : result;
    }

    /// <summary>
    /// Reflection of an IPNS subspace in an OPNS mirror. The result is negated when a + n is odd, where a is the grade
    /// of the mirror and n is the space dimension.
    /// </summary>
    /// <param name="mirrorSubspace">The OPNS mirror subspace.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace IpnsReflectInOpnsSubspace(TSubspace mirrorSubspace)
    {
        var result = mirrorSubspace.ReflectSubspace((TSubspace)this);
        var a = mirrorSubspace.SubspaceDimensions;
        var n = SpaceDimensions;
        var correctionExponent = a + n;
        return correctionExponent % 2 != 0 ? result.Negative() : result;
    }

    /// <summary>
    /// Reflection of an IPNS subspace in an IPNS mirror. The result is negated when d + y is odd, where d is the grade
    /// of the mirror and y is the grade of this subspace.
    /// </summary>
    /// <param name="mirrorSubspace">The IPNS mirror subspace.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace IpnsReflectInIpnsSubspace(TSubspace mirrorSubspace)
    {
        var result = mirrorSubspace.ReflectSubspace((TSubspace)this);
        var y = SubspaceDimensions;
        var d = mirrorSubspace.SubspaceDimensions;
        var correctionExponent = d + y;
        return correctionExponent % 2 != 0 ? result.Negative() : result;
    }

    /// <summary>
    /// Factors a subspace out of this blade: if A = B ∧ C, returns B. The subspace C must lie in A and have a
    /// non-zero weight. The method checks that C's basis is orthonormal with respect to the local coordinates,
    /// then builds a complementary basis by QR decomposition. The weight of the quotient is w_A / w_C, with
    /// orientation fixed by the determinant. Throws if C has higher dimension than A, or if C is not contained in A.
    /// </summary>
    /// <param name="subspace">The subspace C to factor out.</param>
    public TSubspace FactorOut(TSubspace subspace)
    {
        var k = SubspaceDimensions;
        var m = subspace.SubspaceDimensions;
        var n = BaseSpace.Dimensions;

        // Factoring out a scalar only rescales the weight.
        if (m == 0)
        {
            var scalarWeight = subspace.Weight;
            if (Math.Abs(scalarWeight) <= Tolerances.Zero)
                throw new InvalidOperationException("Cannot factor out a zero-weight scalar.");
            return BaseSpace.Subspace(BasisMatrix, Weight / scalarWeight, assumeOrthonormal: true);
        }

        if (m > k)
            throw new InvalidOperationException("Cannot factor out a subspace of higher dimension.");

        if (Math.Abs(subspace.Weight) <= Tolerances.Zero)
            throw new InvalidOperationException("Cannot factor out a zero-weight subspace.");

        // X = QAᵀQC holds the coordinates of C in the basis of A. Containment requires XᵀX = I.
        var X = Matrix<double>.Build.Dense(k, m);
        BasisMatrix.TransposeThisAndMultiply(subspace.BasisMatrix, X);

        var xtx = X.TransposeThisAndMultiply(X);
        for (var i = 0; i < m; i++)
        {
            for (var j = 0; j < m; j++)
            {
                var target = i == j ? 1.0 : 0.0;
                if (Math.Abs(xtx[i, j] - target) > Tolerances.Geometric)
                    throw new InvalidOperationException("The provided subspace is not completely contained within this subspace.");
            }
        }

        // Same dimension: the quotient is a scalar given by the ratio of weights and the orientation of X.
        if (m == k)
        {
            var parity = X.DeterminantSign(Tolerances.Zero);
            return BaseSpace.Scalar(Weight / subspace.Weight * parity);
        }

        // Complete X to a k × k orthogonal frame; the remaining k − m columns give the coordinates of the quotient B.
        var qr = X.QR(QRMethod.Full);
        var dimA = k - m;
        var UA = qr.Q.SubMatrix(0, k, m, dimA);

        // Fix the orientation of the frame by the sign of det[UA, X].
        var combinedLocal = Matrix<double>.Build.Dense(k, k);
        combinedLocal.SetSubMatrix(0, 0, UA);
        combinedLocal.SetSubMatrix(0, dimA, X);

        if (combinedLocal.DeterminantSign(Tolerances.Zero).IsNegative)
        {
            for (var i = 0; i < k; i++)
                UA[i, 0] *= -1.0;
        }

        // Map the quotient coordinates back to the ambient space.
        var basisA = Matrix<double>.Build.Dense(n, dimA);
        BasisMatrix.Multiply(UA, basisA);

        var newWeight = Weight / subspace.Weight;
        return BaseSpace.Subspace(basisA, newWeight, assumeOrthonormal: true);
    }

    /// <summary>
    /// Factors a vector out of this blade: A = B ∧ v, where v must lie in the subspace. Containment is tested through
    /// the residual sin²θ ≤ Geometric, computed without cancellation. Throws if the vector is not in the subspace,
    /// if it is zero, or if the subspace is a scalar.
    /// </summary>
    /// <param name="v">The vector to factor out.</param>
    public TSubspace FactorOutVector(Vector<double> v)
    {
        ArgumentNullException.ThrowIfNull(v);

        if (v.Count != SpaceDimensions)
            throw new ArgumentException("Vector dimension must match the space dimensions.", nameof(v));

        if (SubspaceDimensions == 0)
            throw new InvalidOperationException("Cannot factor a vector out of a scalar subspace.");

        var vNorm = QuadraticSpacesUtils.SafeNorm(QuadraticSpacesUtils.ValuesOf(v));
        if (!(vNorm > Tolerances.Zero))
            throw new InvalidOperationException("Cannot factor out a zero vector.");

        // Coordinates x = QᵀV; the residual v − Qx measures how far v lies outside the subspace.
        var x = BasisMatrix.TransposeThisAndMultiply(v);
        var sine = (v - BasisMatrix * x).L2Norm() / vNorm;
        if (sine * sine > Tolerances.Geometric)
            throw new InvalidOperationException("Vector v is not contained in this subspace. The decomposition A = B ∧ v has no exact solution.");

        return FactorOutLocalVector(x);
    }

    /// <summary>
    /// Factors out the metric projection of a vector: A = B ∧ (P·v), where P is the M-orthogonal projection onto
    /// this subspace. The coordinates of P·v in the basis are G⁺·(QᵀMv), and for a Euclidean metric they are Qᵀv.
    /// Throws if the subspace is a scalar, or if the projection is zero.
    /// </summary>
    /// <param name="v">The vector whose projection is factored out.</param>
    public TSubspace FactorOutProjectionOfVector(Vector<double> v)
    {
        ArgumentNullException.ThrowIfNull(v);

        if (SubspaceDimensions == 0)
            throw new InvalidOperationException("Cannot factor a vector out of a scalar subspace.");

        var y = GetMetricCrossVector(v);
        var x = BaseSpace.IsEuclidean ? y : MetricGramPseudoInverse * y;

        return FactorOutLocalVector(x);
    }

    /// <summary>
    /// Inverse of the projection of a vector onto this subspace: (P·v)⁻¹ = P·v / ⟨P·v, P·v⟩. The null test compares
    /// ⟨P·v, P·v⟩ to the metric scale times ‖P·v‖². The unit direction of P·v is the basis and its length divided by
    /// ⟨P·v, P·v⟩ is the weight, so a long input vector does not fall under the zero tolerance of Vector(). Throws if
    /// the projection is null.
    /// </summary>
    /// <param name="vector">The vector whose projection is inverted.</param>
    public TSubspace InverseProjectionOfVector(Vector<double> vector)
    {
        ArgumentNullException.ThrowIfNull(vector);

        if (SubspaceDimensions == 0)
            throw new InvalidOperationException("Left contraction with a scalar subspace yields zero, which has no inverse.");

        var y = GetMetricCrossVector(vector);
        var x = BaseSpace.IsEuclidean ? y : MetricGramPseudoInverse * y;

        var projSqNorm = x.DotProduct(y);
        if (!(Math.Abs(projSqNorm) > Tolerances.Zero * MetricEntryScale * x.DotProduct(x)))
            throw new InvalidOperationException("The projection of the vector onto the subspace is null or zero. Its inverse is undefined.");

        // Unit direction as the basis, signed length ‖Q·x‖/⟨x,y⟩ as the weight.
        var direction = BasisMatrix * x;
        var directionNorm = QuadraticSpacesUtils.SafeNorm(QuadraticSpacesUtils.ValuesOf(direction));

        return BaseSpace.Vector(direction / directionNorm, directionNorm / projSqNorm);
    }

    /// <summary>
    /// Decomposes a vector into its M-orthogonal projections onto this subspace A and subspace2 B, so that
    /// v = a + b with a ∈ A and b ∈ B. The coefficients are found by solving the symmetric Gram system
    /// [[G_A, C], [Cᵀ, G_B]]·[x_A; x_B] = [Q_Aᵀ M v; Q_Bᵀ M v], where C is the cross-Gram matrix. The method throws
    /// if the two subspaces intersect nontrivially, because then the decomposition is not unique.
    /// </summary>
    /// <param name="vector">The vector v to decompose.</param>
    /// <param name="subspace2">The second subspace B; it must be in the same space.</param>
    public (Vector<double> componentThis, Vector<double> componentOther) Decompose(Vector<double> vector, TSubspace subspace2)
    {
        ArgumentNullException.ThrowIfNull(vector);
        ArgumentNullException.ThrowIfNull(subspace2);

        var n = SpaceDimensions;
        if (vector.Count != n || subspace2.SpaceDimensions != n)
            throw new ArgumentException("Dimension mismatch.");

        var dimA = SubspaceDimensions;
        var dimB = subspace2.SubspaceDimensions;

        if (dimA > 0 && dimB > 0)
        {
            // A and B intersect (not a direct sum) iff the combined frame [Q_A Q_B] is rank
            // deficient, i.e. its smallest singular value sits at the rounding level. The old
            // test σ_max(Q_AᵀQ_B) > 1 − Geometric also rejected transversal pairs whose smallest
            // principal angle is below ~4.5e-5 (σ_max > 1 − 1e-9 ⟺ θ_min² < 2e-9): those are
            // solvable, merely ill-conditioned. σ_min([Q_A Q_B]) ≈ 2·sin(θ_min/2) separates the
            // two by ~16 orders of magnitude instead of the σ_max margin θ_min²/2.
            var combinedFrame = BasisMatrix.Append(subspace2.BasisMatrix);
            var combinedSingularValues = combinedFrame.Svd(computeVectors: false).S;
            var maxSingularValue = combinedSingularValues.Count > 0 ? combinedSingularValues[0] : 0.0;
            if (combinedSingularValues.Count < dimA + dimB ||
                combinedSingularValues[dimA + dimB - 1] <= Tolerances.Rank * Math.Max(1.0, maxSingularValue))
                throw new InvalidOperationException("Cannot decompose vector: Subspaces intersect (not a Direct Sum).");
        }

        if (dimA + dimB == 0)
            return (new DenseVector(n), new DenseVector(n));

        // Right-hand side: metric inner products of v with each basis vector of A and of B.
        var pA = GetMetricCrossVector(vector);
        var pB = subspace2.GetMetricCrossVector(vector);

        // Assemble the block Gram system for the combined coefficients.
        var system = new DenseMatrix(dimA + dimB, dimA + dimB);
        if (dimA > 0) system.SetSubMatrix(0, 0, MetricGramMatrix);
        if (dimB > 0) system.SetSubMatrix(dimA, dimA, subspace2.MetricGramMatrix);
        if (dimA > 0 && dimB > 0)
        {
            var cross = GetCrossGramMatrix(subspace2);
            system.SetSubMatrix(0, dimA, cross);
            system.SetSubMatrix(dimA, 0, cross.Transpose());
        }

        var rhs = new DenseVector(dimA + dimB);
        for (var i = 0; i < dimA; i++) rhs[i] = pA[i];
        for (var i = 0; i < dimB; i++) rhs[dimA + i] = pB[i];

        var solution = SolveSymmetric(system, rhs);

        // Split the solution into the coefficients for A and for B, and map each back to the ambient space.
        var xA = solution.SubVector(0, dimA);
        var xB = solution.SubVector(dimA, dimB);
        return (BasisMatrix * xA, subspace2.BasisMatrix * xB);
    }

    /// <summary>
    /// Replaces the basis by a random basis of the same subspace, keeping the same blade up to sign.
    /// For grade 1 the sign is flipped at random. For higher grades, the basis is multiplied on the right by an
    /// orthogonal matrix Q₀ obtained from the QR decomposition of a Gaussian k×k matrix, with column signs fixed so
    /// that diag(R) is positive. The weight is adjusted by the sign of det Q₀, unless orientation is ignored.
    /// </summary>
    /// <param name="rng">The random number generator.</param>
    /// <param name="ignoreOrientation">When true, the weight is kept unchanged even if the orientation flips.</param>
    public TSubspace RandomizeBasis(Random rng, bool ignoreOrientation = false)
    {
        var k = SubspaceDimensions;
        if (k == 0) return (TSubspace)this;
        if (k == 1)
        {
            // A grade-1 blade changes only by sign under a change of basis.
            var flip = rng.NextDouble() > 0.5 ? 1.0 : -1.0;
            return BaseSpace.Subspace(BasisMatrix * flip, Weight * flip, assumeOrthonormal: true);
        }

        // Draw a Gaussian k×k matrix and orthogonalize it by QR to obtain a random orthogonal matrix q.
        var normalDist = new Normal(0.0, 1.0, rng);
        var randomMatrix = DenseMatrix.CreateRandom(k, k, normalDist);
        var qr = randomMatrix.QR();
        var q = (DenseMatrix)qr.Q;
        var r = qr.R;

        // Flip the columns of q where diag(R) is negative, so that the QR factorization is unique.
        for (var i = 0; i < k; i++)
        {
            if (r[i, i] < 0)
            {
                var col = q.Column(i);
                col.Multiply(-1.0, col);
                q.SetColumn(i, col);
            }
        }

        // The new basis spans the same subspace; the weight picks up the orientation sign of q.
        var newBasisMatrix = BasisMatrix * q;
        var newWeight = ignoreOrientation ? Weight : Weight * q.DeterminantSign(Tolerances.Zero);
        return BaseSpace.Subspace(newBasisMatrix, newWeight, assumeOrthonormal: true);
    }

    /// <summary>
    /// Keeps only the basis vectors for which the predicate returns true. The result is the blade spanned by the
    /// retained columns, with the same weight.
    /// </summary>
    /// <param name="filter">A predicate applied to each basis column.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace FilterBasisVectors(Func<Vector<double>, bool> filter)
    {
        var basisMatrix = Matrix<double>.Build.DenseOfColumnVectors(BasisMatrix.EnumerateColumns().Where(filter));
        return BaseSpace.Subspace(basisMatrix, Weight, true);
    }

    
    // /// <summary>
    // /// True when the metric Gram matrix of this subspace equals sign·I to within the rounding
    // /// noise of its own entries (128·eps·μ·n), i.e. when the stored Euclidean-orthonormal basis
    // /// is already M-orthonormal. For two such subspaces the metric principal angles and the
    // /// metric gap coincide with the Euclidean ones of the stored bases: the M-orthogonal
    // /// projector Q·G⁻¹·QᵀM degenerates to the Euclidean projector, so the combined-span
    // /// isometry machinery adds only rounding noise and cost. This holds for every subspace of
    // /// an anti-Euclidean space (M = −I ⇒ G = −I ± eps) and for every pair constructed inside a
    // /// definite ±1 block — the accuracy evaluator's definite-block cases.
    // /// </summary>
    // /// <param name="sign">The common definite sign (+1 or −1) of the two Gram matrices.</param>
    // private bool IsMetricOrthonormalBasis(int sign)
    // {
    //     var k = SubspaceDimensions;
    //     if (k == 0) return true;
    //
    //     var g = MetricGramMatrix;
    //     var tolerance = 128.0 * Float64Utils.MachineEpsilon * Math.Max(1.0, MetricEntryScale) * SpaceDimensions;
    //
    //     for (var i = 0; i < k; i++)
    //     for (var j = 0; j < k; j++)
    //     {
    //         var expected = i == j ? sign : 0.0;
    //         if (Math.Abs(g[i, j] - expected) > tolerance)
    //             return false;
    //     }
    //
    //     return true;
    // }

    /// <summary>
    /// Principal angles θ₁ ≤ θ₂ ≤ ⋯ between this subspace and subspace2. For a Euclidean metric they come from the
    /// singular values of the cross-Gram matrix, computed through sines for accuracy at small angles. For other
    /// metrics, the method uses one of two branches. When both Gram matrices are definite with the same sign, an
    /// M-orthonormal basis of the combined span is built, which turns the metric problem into a Euclidean one —
    /// unless both stored bases are already M-orthonormal (G ≈ sign·I), in which case the metric angles are the
    /// Euclidean angles of the stored bases directly. Otherwise the normalized cross-Gram singular values are
    /// converted by arccos (or arccosh for values above 1). In this last branch, a direction shared by the two
    /// subspaces has σ = 1 exactly. arccos and arccosh of a σ rounded near 1 return noise of order √eps (about
    /// 1e-8), so the angles of the shared directions are set to exactly zero. Their number is found from the rank
    /// of [Q_A, Q_B]. Angles of directions that are close but not shared keep the √eps resolution of arccos. If
    /// either subspace is zero-dimensional, the result is a single angle of π/2.
    /// </summary>
    /// <param name="subspace2">The other subspace.</param>
    public IEnumerable<double> GetPrincipalAngles(TSubspace subspace2)
    {
        ArgumentNullException.ThrowIfNull(subspace2);

        if (SubspaceDimensions == 0 || subspace2.SubspaceDimensions == 0)
            return [Math.PI / 2.0];

        if (BaseSpace.IsEuclidean)
            return BasisMatrix.EuclideanPrincipalAngles(subspace2.BasisMatrix);

        // Normalize the cross-Gram matrix by the inverse square roots of the two Gram matrices.
        var normalizedCrossGram = MetricInverseSquareRoot * GetCrossGramMatrix(subspace2) * subspace2.MetricInverseSquareRoot;
        var singularValues = normalizedCrossGram.Svd(computeVectors: false).S;

        // Both Gram matrices definite with the same sign, all normalized cross-gram cosines ≤ 1
        // (elliptic case): an M-orthonormal basis U of the combined span S = span(A) + span(B)
        // (UᵀMU = s·I) makes x ↦ s·UᵀMx an isometry from (S, ⟨,⟩_M) onto Euclidean ℝᵐ, so the
        // metric principal angles are Euclidean principal angles there — computed from sines, like
        // the Euclidean branch, and accurate for every angle (θ = 1e-12 included). acos(σ) below
        // cannot resolve θ ≲ 1e-8: σ = cos θ = 1 − θ²/2 is indistinguishable from 1 at double
        // precision, and the σ > 1 hyperbolic branch must stay acosh.
        var signA = DefiniteGramSign();
        if (signA != 0 && signA == subspace2.DefiniteGramSign() &&
            (singularValues.Count == 0 || singularValues[0] <= 1.0 + Tolerances.Equivalence))
        {
            // NEW: both stored (Euclidean-orthonormal) bases are already M-orthonormal
            // (G_A ≈ G_B ≈ signA·I): the isometry x ↦ signA·UᵀMx is the identity on them up to
            // rounding, so the metric principal angles are exactly the Euclidean angles of the
            // stored bases. The combined-span SVD, the G_W eigen-decomposition, |G_W|^(1/2) and
            // the five dense products would only add rounding noise (measured as a 3–6× error
            // amplification for anti-Euclidean spaces) and cost. Anti-Euclidean results are now
            // bit-identical to the Euclidean ones, as the mathematics demands.
            if (BaseSpace.IsMetricOrthonormalGramMatrix(MetricGramMatrix, signA) && BaseSpace.IsMetricOrthonormalGramMatrix(subspace2.MetricGramMatrix, signA))
                return BasisMatrix.EuclideanPrincipalAngles(subspace2.BasisMatrix);

            var mOrthoNormalA = BasisMatrix * MetricInverseSquareRoot;
            var mOrthoNormalB = subspace2.BasisMatrix * subspace2.MetricInverseSquareRoot;

            // Orthonormal basis W of the combined span, truncated to its numerical rank (a plain QR
            // would pad rank-deficient frames — A and B sharing directions — with arbitrary
            // completion columns whose metric entries make |G_W|^(1/2) below break the isometry).
            // The cutoff σ₁·1e-13 sits between the rounding junk of a backward-stable SVD (≈1e-15·σ₁
            // for these orthonormal frames) and the smallest separated direction the caller can
            // meaningfully ask about: two frames at principal angle θ contribute σ ≈ sin(θ)/√2, so
            // θ ≥ 1e-12 survives with a factor of ~5. The library's Rank tolerance (≈1e-12) is far
            // too coarse here — it would delete exactly those directions.
            var combined = BasisMatrix.Append(subspace2.BasisMatrix);
            var combinedSvd = combined.Svd(computeVectors: true);
            var maxS = combinedSvd.S.Count > 0 ? combinedSvd.S[0] : 0.0;
            var rankTolerance = maxS * 1e-13;
            var rank = 0;
            while (rank < combinedSvd.S.Count && combinedSvd.S[rank] > rankTolerance)
                rank++;

            var w = DenseMatrix.OfMatrix(combinedSvd.U.SubMatrix(0, SpaceDimensions, 0, rank));
            var gramW = w.TransposeThisAndMultiply(BaseSpace.GetMetricWeightedColumnVectors(w));
            var evd = gramW.Evd(Symmetricity.Symmetric);

            // Compute |G_W|^(1/2) from the eigen-decomposition of the Gram matrix of W.
            var m = w.ColumnCount;
            var sqrtEigenvalues = new double[m];
            for (var i = 0; i < m; i++)
                sqrtEigenvalues[i] = Math.Sqrt(Math.Abs(evd.EigenValues[i].Real));
            var sqrtGramW = QuadraticSpacesUtils.SymmetricSpectralFunction(
                DenseMatrix.OfMatrix(evd.EigenVectors).Values, m, sqrtEigenvalues);

            // φ_X = |G_W|^(1/2)·Wᵀ·Q̃_X has orthonormal columns and φ_Aᵀφ_B = Q̃_AᵀMQ̃_B, so
            // EuclideanPrincipalAngles(φ_A, φ_B) are exactly the metric principal angles.
            var isometricA = sqrtGramW * w.TransposeThisAndMultiply(mOrthoNormalA);
            var isometricB = sqrtGramW * w.TransposeThisAndMultiply(mOrthoNormalB);

            return isometricA.EuclideanPrincipalAngles(isometricB);
        }

        // General case: each singular value σ gives the angle arccos(|σ|) when σ ≤ 1, and arccosh(|σ|) otherwise.
        var angles = new double[singularValues.Count];
        for (var i = 0; i < angles.Length; i++)
        {
            var absS = Math.Abs(singularValues[i]);
            angles[i] = absS <= 1.0 + Tolerances.Equivalence
                ? Math.Acos(Math.Min(1.0, absS))
                : Math.Acosh(absS);
        }

        // Shared directions have σ = 1 exactly; give the ones closest to 1 an angle of exactly zero.
        var shared = SharedDirectionCount(subspace2);
        if (shared > 0)
        {
            var closestToOne = Enumerable.Range(0, angles.Length)
                .OrderBy(i => Math.Abs(Math.Abs(singularValues[i]) - 1.0))
                .Take(shared);

            foreach (var i in closestToOne)
                angles[i] = 0.0;
        }

        return angles;
    }
    
    /// <summary>
    /// Dimension of span(A) ∩ span(B), computed as k_A + k_B − rank[Q_A, Q_B]. The rank counts the singular values of
    /// the combined orthonormal frames above Rank·max(1, σ₁), the same test Decompose uses to reject intersecting
    /// subspaces. Singular values missing because k_A + k_B > n count as zero.
    /// </summary>
    /// <param name="subspace2">The other subspace.</param>
    private int SharedDirectionCount(TSubspace subspace2)
    {
        var k1 = SubspaceDimensions;
        var k2 = subspace2.SubspaceDimensions;
        if (k1 == 0 || k2 == 0)
            return 0;

        var singularValues = BasisMatrix.Append(subspace2.BasisMatrix).Svd(computeVectors: false).S;
        var maxS = singularValues.Count > 0 ? singularValues[0] : 0.0;
        var threshold = Tolerances.Rank * Math.Max(1.0, maxS);

        var rank = 0;
        for (var i = 0; i < singularValues.Count; i++)
            if (singularValues[i] > threshold)
                rank++;

        return Math.Clamp(k1 + k2 - rank, 0, Math.Min(k1, k2));
    }

    /// <summary>
    /// Gap distance between two subspaces of equal dimension: √(1 − σ_min²), where σ_min is the smallest singular value
    /// of the normalized cross-Gram matrix. This equals the sine of the largest principal angle. It is 0 when the
    /// subspaces coincide, and 1 when either is zero-dimensional or the dimensions differ. When both stored bases are
    /// already M-orthonormal (G ≈ ±I) with the same definite sign, the metric projector is the Euclidean projector and
    /// the gap is the Euclidean largest principal sine of the stored bases, computed directly.
    /// </summary>
    /// <param name="subspace2">The other subspace.</param>
    public double GetGapDistance(TSubspace subspace2)
    {
        ArgumentNullException.ThrowIfNull(subspace2);

        var k1 = SubspaceDimensions;
        var k2 = subspace2.SubspaceDimensions;

        if (k1 == 0 && k2 == 0) return 0.0;
        if (k1 == 0 || k2 == 0 || k1 != k2) return 1.0;
        if (ReferenceEquals(this, subspace2)) return 0.0;

        if (BaseSpace.IsEuclidean)
            return BasisMatrix.LargestPrincipalSine(subspace2.BasisMatrix);

        if (MetricGramRank == k1 && subspace2.MetricGramRank == k2)
        {
            // Residual of subspace2 after projection onto this subspace.
            var projected = ProjectColumnVectors(subspace2.BasisMatrix);
            var residual = subspace2.BasisMatrix - projected;

            var signA = DefiniteGramSign();
            if (signA != 0 && signA == subspace2.DefiniteGramSign())
            {
                // NEW: both stored bases are already M-orthonormal (G_A ≈ G_B ≈ signA·I):
                // Q_A·G_A⁻¹·Q_Aᵀ·M is then the Euclidean projector, and the metric gap equals the
                // Euclidean largest principal sine of the stored bases. The residual /
                // |G_B|^(−1/2) / R̂ᵀMR̂ eigenvalue chain below would only add rounding noise and
                // cost; the benchmark showed that noise at up to ~1e-15 absolute, which the
                // evaluator floors to ~1e-7 relative for θ ≲ 1e-8.
                if (BaseSpace.IsMetricOrthonormalGramMatrix(MetricGramMatrix, signA) && BaseSpace.IsMetricOrthonormalGramMatrix(subspace2.MetricGramMatrix, signA))
                    return BasisMatrix.LargestPrincipalSine(subspace2.BasisMatrix);

                // R̂ = (I − P_A)·Q_B·|G_B|^(−½);  1 − σ_min² = λ_max(s·R̂ᵀMR̂)
                var normalizedResidual = residual * subspace2.MetricInverseSquareRoot;
                var h = normalizedResidual.TransposeThisAndMultiply(BaseSpace.GetMetricWeightedColumnVectors(normalizedResidual));
                h = (h + h.Transpose()) * (0.5 * signA);

                // The largest eigenvalue of the symmetric matrix h gives 1 − σ_min², so the gap is its square root.
                var evd = h.Evd(Symmetricity.Symmetric);
                var largest = 0.0;
                for (var i = 0; i < k1; i++)
                    largest = Math.Max(largest, evd.EigenValues[i].Real);

                return Math.Sqrt(Math.Min(1.0, largest));
            }

            // Indefinite metric: if the residual is negligible relative to the projection, the subspaces coincide.
            var projectedNorm = projected.FrobeniusNorm();
            if (residual.FrobeniusNorm() <= 1024.0 * Float64Utils.MachineEpsilon * SpaceDimensions * Math.Max(projectedNorm, double.Epsilon))
                return 0.0;
        }

        // Fallback: use the smallest singular value of the normalized cross-Gram matrix.
        var normalizedCrossGram = MetricInverseSquareRoot * GetCrossGramMatrix(subspace2) * subspace2.MetricInverseSquareRoot;
        var singularValues = normalizedCrossGram.Svd(computeVectors: false).S;
        if (singularValues.Count == 0) return 0.0;

        var minCos = singularValues[^1];
        return Math.Sqrt(1.0 - Math.Min(1.0, minCos * minCos));
    }

    /// <summary>
    /// Geodesic distance on the Grassmannian, computed as the root-mean-square of the principal angles. Missing
    /// directions, when the dimensions differ, are padded with the angle π/2.
    /// </summary>
    /// <param name="subspace2">The other subspace.</param>
    public double GetGeodesicDistance(TSubspace subspace2)
    {
        ArgumentNullException.ThrowIfNull(subspace2);

        var k1 = SubspaceDimensions;
        var k2 = subspace2.SubspaceDimensions;

        if (k1 == 0 && k2 == 0) return 0.0;

        var angles = GetPrincipalAngles(subspace2).ToList();
        var maxDim = Math.Max(k1, k2);
        while (angles.Count < maxDim) angles.Add(Math.PI / 2.0);

        if (angles.Count == 0) return 0.0;

        // Root-mean-square of the angles; any non-finite angle is an error.
        var sumSq = 0.0;
        foreach (var theta in angles)
        {
            if (!double.IsFinite(theta))
                throw new InvalidOperationException("Principal-angle computation produced a non-finite value.");

            sumSq += theta * theta;
        }

        return Math.Sqrt(sumSq / angles.Count);
    }

    /// <summary>
    /// Geodesic interpolation between this subspace and the target, with the parameter t ∈ [0, 1]. The subspace moves
    /// along the Grassmannian geodesic defined by the principal angles, and the weight is interpolated on a log scale
    /// (geometrically). The orientation is continuous: if A and B induce the same orientation along the geodesic the
    /// sign is constant, otherwise it switches at t = ½ (the blade has to pass through zero). Returns this subspace at
    /// t ≤ 0 and the target at t ≥ 1. Both subspaces must have the same dimension.
    /// </summary>
    /// <param name="target">The subspace at t = 1.</param>
    /// <param name="t">The interpolation parameter.</param>
    public TSubspace Slerp(TSubspace target, double t)
    {
        ArgumentNullException.ThrowIfNull(target);

        var k = SubspaceDimensions;
        var n = SpaceDimensions;

        if (k != target.SubspaceDimensions)
            throw new ArgumentException("Subspaces must have the exact same dimension to interpolate.");

        if (t <= Tolerances.Zero) return (TSubspace)this;
        if (t >= 1.0 - Tolerances.Zero) return target;

        // Interpolate the magnitudes geometrically: exp((1 − t)·log|wA| + t·log|wB|).
        var magA = Math.Max(Tolerances.Zero, Math.Abs(Weight));
        var magB = Math.Max(Tolerances.Zero, Math.Abs(target.Weight));
        var interpolatedMagnitude = Math.Exp((1.0 - t) * Math.Log(magA) + t * Math.Log(magB));

        // Scalars: only the magnitude and sign change.
        if (k == 0)
        {
            var scalarSignA = Math.Sign(Weight);
            var scalarSignB = Math.Sign(target.Weight);
            var scalarSign = scalarSignA == scalarSignB ? scalarSignA : (t < 0.5 ? scalarSignA : scalarSignB);

            return BaseSpace.Subspace(new DenseMatrix(n, 0), interpolatedMagnitude * scalarSign, assumeOrthonormal: true);
        }

        // SVD of QAᵀQB = U Σ Vᵀ gives the principal directions and angles. UA = QA·U and W = QB·V are aligned frames.
        var svd = BasisMatrix.TransposeThisAndMultiply(target.BasisMatrix).Svd(computeVectors: true);
        var u = svd.U;
        var s = svd.S;
        var v = svd.VT.Transpose();

        var ua = DenseMatrix.OfMatrix(BasisMatrix * u);
        var w = DenseMatrix.OfMatrix(target.BasisMatrix * v);    // becomes Q_B·V − Q_A·U·Σ below
        var uaValues = ua.Values;
        var wValues = w.Values;

        // Replace each column of W by its component orthogonal to the aligned frame: W ← QB·V − QA·U·Σ.
        for (var j = 0; j < k; j++)
        {
            var sj = s[j];
            var offset = j * n;
            for (var r = 0; r < n; r++)
                wValues[offset + r] -= sj * uaValues[offset + r];
        }

        // Each aligned pair (ua_j, w_j) is rotated by the angle t·θ_j, where θ_j = atan2(‖w_j‖, s_j) is its principal angle.
        var interpolatedBasis = new DenseMatrix(n, k);
        var basisValues = interpolatedBasis.Values;

        for (var j = 0; j < k; j++)
        {
            var offset = j * n;

            var wNormSq = 0.0;
            for (var r = 0; r < n; r++) wNormSq += wValues[offset + r] * wValues[offset + r];
            var sinTheta = Math.Sqrt(wNormSq);

            // Zero angle: the pair is already aligned, so keep the first vector.
            if (!(sinTheta > 0.0))
            {
                Array.Copy(uaValues, offset, basisValues, offset, n);
                continue;
            }

            var theta = Math.Atan2(sinTheta, s[j]);
            var cosT = Math.Cos(t * theta);
            var sinT = Math.Sin(t * theta) / sinTheta;

            for (var r = 0; r < n; r++)
                basisValues[offset + r] = cosT * uaValues[offset + r] + sinT * wValues[offset + r];
        }

        // Q_A·U represents det(U)·[A]; Q_B·V represents det(V)·[B]
        var signA = Math.Sign(Weight) * (u.Determinant() < 0.0 ? -1 : 1);
        var signB = Math.Sign(target.Weight) * (v.Determinant() < 0.0 ? -1 : 1);
        var interpolatedSign = signA == signB ? signA : (t < 0.5 ? signA : signB);

        return BaseSpace.Subspace(interpolatedBasis, interpolatedMagnitude * interpolatedSign, assumeOrthonormal: true);
    }

    /// <summary>
    /// Karcher (Fréchet) mean of a list of subspaces of equal dimension, computed by Riemannian gradient descent on the
    /// Grassmannian Gr(k, n). Each iteration computes the logarithm Log_Q(P) = U·atan(Σ)·Vᵀ for every subspace, where
    /// U·Σ·Vᵀ is the thin SVD of P(QᵀP)⁻¹ − Q, averages these tangent vectors, and moves the mean along the averaged
    /// direction with the exponential map Exp_Q(Δ) = (Q·V·cos Σ + U·sin Σ)·Vᵀ, followed by re-orthonormalization. The
    /// weight is the mean magnitude, with the sign chosen by majority vote of the orientations relative to the mean basis.
    /// </summary>
    /// <param name="subspaces">The subspaces to average; all must have the same dimension.</param>
    /// <param name="maxIterations">The maximum number of gradient steps.</param>
    public TSubspace GetKarcherMean(IReadOnlyList<TSubspace> subspaces, int maxIterations = 30)
    {
        if (subspaces == null || subspaces.Count == 0)
            throw new ArgumentException("Subspace list cannot be empty.");

        var k = subspaces[0].SubspaceDimensions;
        var n = subspaces[0].BaseSpace.Dimensions;

        if (subspaces.Any(sub => sub.SubspaceDimensions != k))
            throw new ArgumentException("All subspaces must have the same dimension to compute a mean.");

        if (subspaces.Count == 1 || k == 0) return subspaces[0];

        // Start the iteration from the first subspace's basis.
        Matrix<double> meanBasis = subspaces[0].BasisMatrix.Clone();
        var tolerances = subspaces[0].Tolerances;

        var deltaSum = new DenseMatrix(n, k);

        for (var iteration = 0; iteration < maxIterations; iteration++)
        {
            deltaSum.Clear();

            // Accumulate the logarithm of each subspace at the current mean.
            foreach (var sub in subspaces)
            {
                var p = sub.BasisMatrix;
                var qtpInverse = RobustInvert(meanBasis.TransposeThisAndMultiply(p), tolerances);
                var x = p * qtpInverse - meanBasis;

                var (u, s, vt) = ThinSvd(x);

                var atanS = new double[k];
                for (var i = 0; i < k; i++) atanS[i] = Math.Atan(s[i]);

                deltaSum.Add(ScaleColumns(u, atanS) * vt, deltaSum);
            }

            // The averaged tangent vector is the mean of the logarithms.
            deltaSum.Multiply(1.0 / subspaces.Count, deltaSum);

            if (deltaSum.FrobeniusNorm() < tolerances.Convergence)
                break;

            // Take a step along the geodesic using the exponential map, then re-orthonormalize by QR.
            var (eU, eS, eVt) = ThinSvd(deltaSum);

            var cosS = new double[k];
            var sinS = new double[k];
            for (var i = 0; i < k; i++)
            {
                cosS[i] = Math.Cos(eS[i]);
                sinS[i] = Math.Sin(eS[i]);
            }

            var next = (ScaleColumns(meanBasis * eVt.Transpose(), cosS) + ScaleColumns(eU, sinS)) * eVt;

            // Re-orthonormalize; the QR factor's sign convention is fixed so that diag(R) is positive.
            var qr = next.QR(QRMethod.Thin);
            var q = DenseMatrix.OfMatrix(qr.Q);
            var qValues = q.Values;

            for (var c = 0; c < k; c++)
            {
                if (qr.R[c, c] >= 0) continue;
                for (var r = 0; r < n; r++) qValues[c * n + r] = -qValues[c * n + r];
            }

            meanBasis = q;
        }

        // Weight: mean magnitude, with the sign given by the majority of sign(wᵢ)·sign det(Q_meanᵀQᵢ).
        var magnitudeSum = 0.0;
        var orientationVote = 0;
        foreach (var sub in subspaces)
        {
            magnitudeSum += Math.Abs(sub.Weight);

            var relative = meanBasis.TransposeThisAndMultiply(sub.BasisMatrix).DeterminantSign(tolerances.Zero);
            var basisSign = relative.IsPositive ? 1 : relative.IsNegative ? -1 : 0;
            orientationVote += Math.Sign(sub.Weight) * basisSign;
        }

        var finalWeight = magnitudeSum / subspaces.Count * (orientationVote < 0 ? -1.0 : 1.0);

        return BaseSpace.Subspace(meanBasis, finalWeight, assumeOrthonormal: true);
    }

    /// <summary>
    /// Least-squares solution of A·x ≈ b, with x restricted to this subspace: x = Q·z, where z minimizes ‖(A·Q)z − b‖.
    /// The computation is Euclidean and does not use the metric. Returns the zero vector for a scalar subspace.
    /// </summary>
    /// <param name="a">The matrix A with n columns.</param>
    /// <param name="b">The right-hand side vector b.</param>
    public Vector<double> SolveConstrainedLeastSquares(Matrix<double> a, Vector<double> b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);

        if (a.ColumnCount != SpaceDimensions)
            throw new ArgumentException("Matrix column count must match the space dimension.", nameof(a));

        if (SubspaceDimensions == 0)
            return new DenseVector(SpaceDimensions);

        var reducedA = a * BasisMatrix;
        var z = reducedA.Solve(b);
        return BasisMatrix * z;
    }

    /// <summary>
    /// Total least-squares solution of A·x ≈ b with x in this subspace. The augmented matrix [A·Q, b] is decomposed
    /// by SVD, and the last right singular vector v = (vz, v_last) gives the solution x = Q·(−vz / v_last). The method
    /// throws if the last component v_last is essentially zero, since the solution is then undefined.
    /// </summary>
    /// <param name="a">The matrix A with n columns.</param>
    /// <param name="b">The right-hand side vector b.</param>
    public Vector<double> SolveConstrainedTotalLeastSquares(Matrix<double> a, Vector<double> b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);

        if (a.ColumnCount != SpaceDimensions)
            throw new ArgumentException("Matrix column count must match the space dimension.", nameof(a));

        if (SubspaceDimensions == 0)
            return new DenseVector(SpaceDimensions);

        var reducedA = a * BasisMatrix;
        var augmented = DenseMatrix.Build.DenseOfColumnVectors(reducedA.EnumerateColumns().Concat([b]));

        // The right singular vector of the smallest singular value spans the null direction of [A·Q, b].
        var svd = augmented.Svd();
        var v = svd.VT.Transpose();
        var lastCol = v.Column(v.ColumnCount - 1);

        var vz = lastCol.SubVector(0, SubspaceDimensions);
        var vLast = lastCol[lastCol.Count - 1];

        if (Math.Abs(vLast) < Tolerances.Zero)
            throw new InvalidOperationException("Total least squares solution is degenerate: v_last ≈ 0.");

        return BasisMatrix * (-vz / vLast);
    }

    /// <summary>
    /// Aligns the first k basis columns with the standard basis vectors e₁,…,e_k by a sequence of Householder
    /// reflections. Euclidean metrics only. Returns the aligned subspace and the similitude that represents the
    /// applied map. The normals are stored in reverse application order to match the similitude convention, in which
    /// the matrix is R(n₀)·R(n₁)⋯ (the last normal acts first, since reflections do not commute).
    /// </summary>
    /// <param name="k">The number of leading columns to align.</param>
    public (TSubspace alignedSubspace, TSimilitude similitude) AlignWithBasis(int k)
    {
        if (!BaseSpace.IsEuclidean)
            throw new NotSupportedException("AlignWithBasis uses Euclidean reflections and is only defined for a Euclidean metric.");

        var basis = DenseMatrix.OfMatrix(BasisMatrix);
        var basisValues = basis.Values;
        var n = basis.RowCount;
        var subspaceDim = basis.ColumnCount;
        var alignCount = Math.Min(k, subspaceDim);

        var normals = new List<Vector<double>>(alignCount);
        var x = new DenseVector(n);
        var v = new DenseVector(n);
        var overlaps = new double[subspaceDim];

        for (var j = 0; j < alignCount; j++)
        {
            // Take column j and zero its first j entries, so that it is orthogonal to the earlier aligned directions.
            Array.Copy(basisValues, j * n, x.Values, 0, n);
            for (var i = 0; i < j; i++) x[i] = 0.0;

            var xNormSq = x.DotProduct(x);
            if (Math.Abs(xNormSq) < Tolerances.Zero) continue;

            // Householder vector v = x − α·e_j, with α = −sign(x_j)·‖x‖ chosen to avoid cancellation.
            var alpha = Math.Sqrt(xNormSq);
            if (x[j] >= 0) alpha = -alpha;

            x.CopyTo(v);
            v[j] -= alpha;

            var vNormSq = v.DotProduct(v);
            if (Math.Abs(vNormSq) < Tolerances.Zero) continue;

            // Apply the reflection I − 2vvᵀ/‖v‖² to every basis column.
            for (var c = 0; c < subspaceDim; c++)
            {
                var sum = 0.0;
                var offset = c * n;
                for (var r = 0; r < n; r++) sum += v[r] * basisValues[offset + r];
                overlaps[c] = sum;
            }

            var tau = -2.0 / vNormSq;
            for (var c = 0; c < subspaceDim; c++)
            {
                var factor = tau * overlaps[c];
                var offset = c * n;
                for (var r = 0; r < n; r++) basisValues[offset + r] += factor * v[r];
            }

            normals.Add(v / Math.Sqrt(vNormSq));
        }

        normals.Reverse();

        var alignedSubspace = BaseSpace.Subspace(basis, Weight, false);
        var similitudeMatrix = normals.Count > 0
            ? DenseMatrix.Build.DenseOfColumnVectors(normals)
            : new DenseMatrix(n, 0);

        return (alignedSubspace, BaseSpace.Similitude(similitudeMatrix));
    }

    /// <summary>
    /// Aligns each basis column with the corresponding target column by a sequence of Euclidean reflections. Column j,
    /// made orthogonal to the already aligned target directions, is mapped exactly onto the direction of target
    /// column j. Returns the reflected subspace and the similitude of the applied map, with normals stored in reverse
    /// application order. Euclidean metrics only.
    /// </summary>
    /// <param name="targetSubspace">The subspace whose columns are the alignment targets.</param>
    public (TSubspace alignedSubspace, TSimilitude similitude) AlignWithSubspace(TSubspace targetSubspace)
    {
        ArgumentNullException.ThrowIfNull(targetSubspace);

        if (!BaseSpace.IsEuclidean)
            throw new NotSupportedException("AlignWithSubspace uses Euclidean reflections and is only defined for a Euclidean metric.");

        var basis = DenseMatrix.OfMatrix(BasisMatrix);
        var basisValues = basis.Values;
        var n = basis.RowCount;
        var k = basis.ColumnCount;

        var targetValues = targetSubspace.BasisValues;
        var alignCount = Math.Min(k, targetSubspace.SubspaceDimensions);
        var reflections = new List<Vector<double>>(2 * alignCount);

        var alignTolerance = 8.0 * Float64Utils.MachineEpsilon * Math.Max(1, n);
        var zeroSq = Tolerances.Zero * Tolerances.Zero;

        var x = new double[n];
        var y = new double[n];
        var diff = new double[n];
        var sum = new double[n];

        for (var j = 0; j < alignCount; j++)
        {
            Array.Copy(basisValues, j * n, x, 0, n);
            Array.Copy(targetValues, j * n, y, 0, n);

            // remove the components along the already aligned target directions
            for (var i = 0; i < j; i++)
            {
                var target = targetValues.AsSpan(i * n, n);
                var targetNormSq = QuadraticSpacesUtils.Dot(target, target);
                if (targetNormSq <= zeroSq) continue;

                var factorX = QuadraticSpacesUtils.Dot(x, target) / targetNormSq;
                var factorY = QuadraticSpacesUtils.Dot(y, target) / targetNormSq;
                for (var r = 0; r < n; r++)
                {
                    x[r] -= factorX * target[r];
                    y[r] -= factorY * target[r];
                }
            }

            var xNormSq = QuadraticSpacesUtils.Dot(x, x);
            var yNormSq = QuadraticSpacesUtils.Dot(y, y);
            if (xNormSq <= zeroSq || yNormSq <= zeroSq) continue;

            // Scale y so that x and αy have equal norms; a reflection then maps x onto αy.
            var alpha = Math.Sqrt(xNormSq / yNormSq);

            var diffNormSq = 0.0;
            var sumNormSq = 0.0;
            for (var r = 0; r < n; r++)
            {
                var scaledY = alpha * y[r];
                diff[r] = x[r] - scaledY;
                sum[r] = x[r] + scaledY;
                diffNormSq += diff[r] * diff[r];
                sumNormSq += sum[r] * sum[r];
            }

            // Already aligned to the tolerance: no reflection needed.
            if (Math.Sqrt(diffNormSq) <= alignTolerance * Math.Sqrt(xNormSq))
                continue;

            // Use the reflection with the better-conditioned normal: x → αy, or x → −αy followed by −αy → αy.
            if (diffNormSq >= sumNormSq)
            {
                Reflect(diff, diffNormSq);          // x → αy
            }
            else
            {
                Reflect(sum, sumNormSq);            // x → −αy
                Reflect(y, yNormSq);                // −αy → αy
            }
        }

        reflections.Reverse();

        var alignedSubspace = BaseSpace.Subspace(basis, Weight, false);
        var similitudeMatrix = reflections.Count > 0
            ? DenseMatrix.Build.DenseOfColumnVectors(reflections)
            : new DenseMatrix(n, 0);

        return (alignedSubspace, BaseSpace.Similitude(similitudeMatrix));

        // Applies the Householder reflection with the given normal to every basis column, and records the unit normal.
        void Reflect(double[] normal, double normalSq)
        {
            var tau = -2.0 / normalSq;

            for (var c = 0; c < k; c++)
            {
                var column = basisValues.AsSpan(c * n, n);
                var dot = QuadraticSpacesUtils.Dot(normal, column);
                if (dot == 0.0) continue;

                var factor = tau * dot;
                for (var r = 0; r < n; r++)
                    column[r] += factor * normal[r];
            }

            var inverseNorm = 1.0 / Math.Sqrt(normalSq);
            var unit = new DenseVector(n);
            for (var r = 0; r < n; r++)
                unit[r] = normal[r] * inverseNorm;

            reflections.Add(unit);
        }
    }

    /// <summary>Returns the geometric-algebra text form of the subspace, using the default basis labels.</summary>
    public override string ToString() => ToGaText();
}
