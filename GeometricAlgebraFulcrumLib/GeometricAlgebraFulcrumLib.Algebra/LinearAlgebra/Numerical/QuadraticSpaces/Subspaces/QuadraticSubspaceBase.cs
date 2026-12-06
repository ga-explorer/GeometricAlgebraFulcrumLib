using System.Buffers;
using System.Collections;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Processors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space4D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces
{
    using RealMatrix = Matrix<double>;
    using RealVector = Vector<double>;

    /// <summary>
    /// Non-generic base class of a subspace (blade) in a quadratic space. It stores a basis matrix Q ∈ ℝⁿˣᵏ, whose
    /// columns span the subspace, and a real weight w, so that the multivector is w·(q₁ ∧ ⋯ ∧ qₖ). It also exposes the
    /// metric Gram matrix G = QᵀMQ and its derived quantities, along with the geometric-algebra operations that do
    /// not depend on the concrete space type. The class is a read-only list of its basis vectors.
    /// </summary>
    public abstract class QuadraticSubspaceBase :
        IReadOnlyList<RealVector>
    {
        private DeterminantData? _metricGramMatrixDeterminant;

        private double[]? _gramEigenvectors;

        private double[]? _gramEigenvalues;

        private double _gramThreshold;

        public GrassmannSubspace BaseGrassmannSubspace { get; }

        public GrassmannSpace BaseGrassmannSpace => BaseGrassmannSubspace.BaseGrassmannSpace;
        
        /// <summary>The basis matrix Q ∈ ℝⁿˣᵏ. Its columns span the subspace and it is always stored densely.</summary>
        protected internal RealMatrix BasisMatrix => BaseGrassmannSubspace.BasisMatrix;

        /// <summary>The column-major values of the dense basis matrix. Read only.</summary>
        protected internal double[] BasisValues => BaseGrassmannSubspace.BasisValues;

        /// <summary>The scalar weight w of the blade. It can be set only by derived classes.</summary>
        public double Weight => BaseGrassmannSubspace.Weight;

        /// <summary>The absolute value |w| of the weight.</summary>
        public double AbsWeight => BaseGrassmannSubspace.AbsWeight;

        /// <summary>The numerical tolerances of the space, used by every threshold test.</summary>
        public NumericalLinearAlgebraTolerances Tolerances => BaseGrassmannSubspace.Tolerances;

        /// <summary>The dimension n of the ambient quadratic space, equal to the number of rows of the basis.</summary>
        public int SpaceDimensions => BaseGrassmannSubspace.SpaceDimensions;

        /// <summary>The dimension k of the subspace, equal to the number of basis columns.</summary>
        public int SubspaceDimensions => BaseGrassmannSubspace.SubspaceDimensions;

        /// <summary>The dimension n − k of the dual subspace.</summary>
        public int DualSubspaceDimensions => BaseGrassmannSubspace.DualSubspaceDimensions;

        /// <summary>The grade of the blade, which equals its subspace dimension k.</summary>
        public int Grade => BaseGrassmannSubspace.Grade;

        /// <summary>The number of basis vectors, equal to the subspace dimension.</summary>
        public int Count => BaseGrassmannSubspace.Count;

        /// <summary>The metric Gram matrix G = QᵀMQ, supplied by the derived class.</summary>
        protected internal abstract RealMatrix MetricGramMatrix { get; }

        /// <summary>The largest absolute entry μ = max |Mᵢⱼ| of the metric. It sets the scale of every Gram threshold.</summary>
        protected internal abstract double MetricEntryScale { get; }

        /// <summary>True if the metric matrix is the identity I. In that case the Gram matrix is taken to be exactly I.</summary>
        protected internal abstract bool IsEuclideanMetric { get; }

        /// <summary>
        /// The Gram matrix of the spanning vectors scaled by the weight: c²·G, with c = |w|^(1/k). If the weight is
        /// negative, the last row and column are negated, so that the orientation is kept. A scalar returns the empty
        /// matrix, and a unit weight returns G itself.
        /// </summary>
        public RealMatrix WeightedMetricGramMatrix
        {
            get
            {
                var k = SubspaceDimensions;
                var g = DenseMatrix.OfMatrix(MetricGramMatrix);
                if (k == 0 || Weight.IsOne())
                    return g;

                // Each spanning vector carries the factor c = |w|^(1/k), so the Gram matrix picks up c².
                var c2 = Math.Pow(Math.Abs(Weight), 2.0 / k);
                var gv = g.Values;
                for (var i = 0; i < gv.Length; i++)
                    gv[i] *= c2;

                // A negative weight flips the sign of the last spanning vector, which negates its row and column.
                if (Weight < 0.0)
                {
                    var last = k - 1;
                    for (var i = 0; i < last; i++)
                    {
                        gv[last * k + i] = -gv[last * k + i];
                        gv[i * k + last] = -gv[i * k + last];
                    }
                }

                return g;
            }
        }

        /// <summary>The determinant of the metric Gram matrix (its sign and the logarithm of its magnitude), cached.</summary>
        public DeterminantData MetricGramMatrixDeterminant
            => _metricGramMatrixDeterminant ??= ComputeMetricGramMatrixDeterminant();

        /// <summary>
        /// Numerical rank of the metric Gram matrix: the number of eigenvalues above the threshold. This equals k for a
        /// non-degenerate subspace.
        /// </summary>
        public int MetricGramRank
        {
            get
            {
                EnsureGramSpectrum();
                var rank = 0;
                foreach (var l in _gramEigenvalues!)
                    if (Math.Abs(l) > _gramThreshold) rank++;
                return rank;
            }
        }

        /// <summary>
        /// Moore–Penrose pseudo-inverse G⁺ of the Gram matrix, computed from the spectral decomposition with the shared
        /// threshold. It is exactly I for a Euclidean metric, and the empty matrix for k = 0.
        /// </summary>
        protected internal RealMatrix MetricGramPseudoInverse
        {
            get
            {
                if (field is not null)
                    return field;

                var k = SubspaceDimensions;
                if (k == 0)
                    return field = new DenseMatrix(0, 0);

                if (IsEuclideanMetric)
                    return field = DenseMatrix.CreateIdentity(k);

                // Invert the eigenvalues above the threshold and set the rest to zero: G⁺ = V·diag(1/λ)·Vᵀ.
                EnsureGramSpectrum();
                var f = new double[k];
                for (var i = 0; i < k; i++)
                {
                    var l = _gramEigenvalues![i];
                    f[i] = Math.Abs(l) > _gramThreshold ? 1.0 / l : 0.0;
                }

                return field = QuadraticSpacesUtils.SymmetricSpectralFunction(_gramEigenvectors!, k, f);
            }
        }

        /// <summary>
        /// The inverse square root |G|^(−½) of the absolute Gram matrix, restricted to its non-null eigenspace. It uses
        /// the same threshold as MetricGramPseudoInverse. It is the identity for a Euclidean metric.
        /// </summary>
        protected internal RealMatrix MetricInverseSquareRoot
        {
            get
            {
                if (field is not null)
                    return field;

                var k = SubspaceDimensions;
                if (k == 0)
                    return field = new DenseMatrix(0, 0);

                if (IsEuclideanMetric)
                    return field = DenseMatrix.CreateIdentity(k);

                // Apply f(λ) = 1/√|λ| to each eigenvalue above the threshold, and 0 to the others.
                EnsureGramSpectrum();
                var f = new double[k];
                for (var i = 0; i < k; i++)
                {
                    var l = Math.Abs(_gramEigenvalues![i]);
                    f[i] = l > _gramThreshold ? 1.0 / Math.Sqrt(l) : 0.0;
                }

                return field = QuadraticSpacesUtils.SymmetricSpectralFunction(_gramEigenvectors!, k, f);
            }
        }

        /// <summary>Returns the basis vector with the given index as a column of the basis matrix.</summary>
        /// <param name="index">The zero-based index of the basis vector.</param>
        public RealVector this[int index] => BaseGrassmannSubspace[index];

        /// <summary>Returns the entry at the given row and column of the basis matrix.</summary>
        /// <param name="row">The row index.</param>
        /// <param name="col">The column index.</param>
        public double this[int row, int col] => BaseGrassmannSubspace[row, col];

        /// <summary>
        /// Creates the subspace from a basis matrix and a weight. If assumeOrthonormal is false, the constructor
        /// orthonormalizes the columns and folds the resulting volume into the weight. Non-finite entries or weights throw.
        /// </summary>
        /// <param name="space"></param>
        /// <param name="basisVectors">The matrix whose columns are the spanning vectors.</param>
        /// <param name="weight">The scalar weight of the blade.</param>
        /// <param name="assumeOrthonormal">True if the columns are already orthonormal, so that no work is needed.</param>
        protected QuadraticSubspaceBase(GrassmannSpace space, RealMatrix basisVectors, double weight, bool assumeOrthonormal)
        {
            BaseGrassmannSubspace = space.Subspace(basisVectors, weight, assumeOrthonormal);
        }

        /// <summary>
        /// Computes and caches the eigen-decomposition of the Gram matrix G = QᵀMQ, and the threshold τ that separates
        /// zero from non-zero eigenvalues. An eigenvalue λ counts as zero if |λ| ≤ τ = Rank·max(μ, max|λ|), where μ is
        /// the metric scale. For a Euclidean metric G = I is used directly, with eigenvalues all equal to 1.
        /// </summary>
        private void EnsureGramSpectrum()
        {
            if (_gramEigenvalues is not null)
                return;

            var k = SubspaceDimensions;
            if (k == 0)
            {
                _gramEigenvectors = [];
                _gramEigenvalues = [];
                _gramThreshold = 0.0;
                return;
            }

            // Euclidean: the Gram matrix is the identity, so its eigenvectors are the standard basis.
            if (IsEuclideanMetric)
            {
                var identity = new double[k * k];
                for (var i = 0; i < k; i++) identity[i * k + i] = 1.0;

                var ones = new double[k];
                Array.Fill(ones, 1.0);

                _gramEigenvectors = identity;
                _gramEigenvalues = ones;
                _gramThreshold = Tolerances.Rank;
                return;
            }

            // Otherwise decompose the symmetric Gram matrix and set the threshold relative to the metric scale.
            var evd = MetricGramMatrix.Evd(Symmetricity.Symmetric);
            var lambda = new double[k];
            var maxAbs = 0.0;
            for (var i = 0; i < k; i++)
            {
                lambda[i] = evd.EigenValues[i].Real;
                maxAbs = Math.Max(maxAbs, Math.Abs(lambda[i]));
            }

            _gramEigenvectors = DenseMatrix.OfMatrix(evd.EigenVectors).Values;
            _gramEigenvalues = lambda;
            _gramThreshold = Tolerances.Rank * Math.Max(MetricEntryScale, maxAbs);
        }

        /// <summary>
        /// Computes w₁·w₂·det as a double. The direct product is used when it is finite and non-zero, which is exact
        /// for a unit determinant as in a Euclidean metric. Otherwise the product is computed through logarithms.
        /// This single routine serves MagnitudeSquared, HermitianNormSquared, InnerProduct and GetReciprocalSubspace,
        /// so that A*A, |A|² and A⁻¹ agree to the last bit.
        /// </summary>
        /// <param name="w1">The first weight.</param>
        /// <param name="w2">The second weight.</param>
        /// <param name="det">The determinant data, holding its sign and the logarithm of its magnitude.</param>
        protected static double WeightedDeterminant(double w1, double w2, DeterminantData det)
        {
            if (w1 == 0.0 || w2 == 0.0 || det.Sign.IsZero)
                return 0.0;

            var direct = w1 * w2 * det.Value;
            if (double.IsFinite(direct) && direct != 0.0)
                return direct;

            var totalSign = Math.Sign(w1) * Math.Sign(w2) * det.Sign;
            return totalSign * Math.Exp(Math.Log(Math.Abs(w1)) + Math.Log(Math.Abs(w2)) + det.LogOfAbs);
        }

        /// <summary>Computes the determinant of the Gram matrix with the library's square-matrix determinant routine. Derived classes may override this.</summary>
        protected virtual DeterminantData ComputeMetricGramMatrixDeterminant()
            => MetricGramMatrix.GetSquareMatrixDeterminantData(Tolerances.Zero);

        /// <summary>True if the weight is finite and the basis is orthonormal to the default tolerance.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsValid() => IsValid(Tolerances.Equivalence);

        /// <summary>
        /// Checks the structure of the subspace: the weight must be finite, and the basis must satisfy QᵀQ = I to the
        /// given tolerance. A scalar is always valid.
        /// </summary>
        /// <param name="tolerance">The tolerance for the orthonormality test.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsValid(double tolerance)
        {
            if (Weight.IsNaNOrInfinite()) return false;
            if (SubspaceDimensions == 0) return true;
            return BasisMatrix.TransposeThisAndMultiply(BasisMatrix).IsNearIdentity(tolerance);
        }

        /// <summary>True if the weight is exactly zero.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsZero() => Weight.IsZero();

        /// <summary>True if the absolute value of the weight is within the equivalence tolerance of one.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNearUnitWeight() => Weight.Abs().IsNearOne(Tolerances.Equivalence);

        /// <summary>True if the weight is near zero, using the zero tolerance.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNearZero() => Weight.IsNearZero(Tolerances.Zero);

        /// <summary>True if the weight is near zero, using the given tolerance.</summary>
        /// <param name="tolerance">The tolerance to compare against.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNearZero(double tolerance) => Weight.IsNearZero(tolerance);

        /// <summary>True if the grade is 0 (a scalar).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsScalar() => Grade == 0;

        /// <summary>True if the grade is 1 (a vector).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsVector() => Grade == 1;

        /// <summary>True if the grade is 2 (a bivector).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsBivector() => Grade == 2;

        /// <summary>True if the grade is 3 (a trivector).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsTrivector() => Grade == 3;

        /// <summary>True if the grade equals the given value.</summary>
        /// <param name="grade">The grade to test.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsOfGrade(int grade) => Grade == grade;

        /// <summary>
        /// Tests whether two subspaces are the same as unoriented sets of vectors, ignoring weight and orientation.
        /// The test computes the sum of the squared cosines of all pairs of basis vectors, Σᵢⱼ (qᵢ·pⱼ)², which equals k
        /// exactly when the spans coincide.
        /// </summary>
        /// <param name="other">The other subspace.</param>
        public bool IsSameSpan(QuadraticSubspaceBase other)
        {
            if (ReferenceEquals(this, other)) return true;

            var k = SubspaceDimensions;
            var n = SpaceDimensions;

            if (k != other.SubspaceDimensions || n != other.SpaceDimensions) return false;
            if (k == 0 || k == n) return true;

            var sumCosSq = 0.0;

            if (BasisMatrix is DenseMatrix denseA && other.BasisMatrix is DenseMatrix denseB)
            {
                var valuesA = denseA.Values;
                var valuesB = denseB.Values;

                // Accumulate the squared dot products of all column pairs.
                for (var i = 0; i < k; i++)
                {
                    var offsetA = i * n;
                    for (var j = 0; j < k; j++)
                    {
                        var offsetB = j * n;
                        var dot = 0.0;
                        for (var r = 0; r < n; r++)
                            dot += valuesA[offsetA + r] * valuesB[offsetB + r];
                        sumCosSq += dot * dot;
                    }
                }
            }
            else
            {
                for (var i = 0; i < k; i++)
                for (var j = 0; j < k; j++)
                {
                    var dot = 0.0;
                    for (var r = 0; r < n; r++)
                        dot += BasisMatrix[r, i] * other.BasisMatrix[r, j];
                    sumCosSq += dot * dot;
                }
            }

            // The spans coincide when the sum equals k, up to the geometric tolerance.
            return Math.Abs(k - sumCosSq) <= Tolerances.Geometric * k;
        }

        /// <summary>
        /// Tests whether two subspaces have the same span and the same orientation (the same blade up to positive scale).
        /// Scalars compare by the sign of their weights. Pseudoscalars use the sign of the determinant of the cross
        /// basis. For grades 1 and 2 the sign is taken from the dot product or the 2×2 minor of the cross-Gram matrix. For
        /// larger grades the sign comes from an LU-style determinant of the cross-Gram matrix.
        /// </summary>
        /// <param name="other">The other subspace.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsSameOrientedSpan(QuadraticSubspaceBase other)
        {
            ArgumentNullException.ThrowIfNull(other);
            if (ReferenceEquals(this, other)) return true;

            var k = SubspaceDimensions;
            var n = SpaceDimensions;

            if (k != other.SubspaceDimensions || n != other.SpaceDimensions) return false;
            if (k == 0) return Math.Sign(Weight) == Math.Sign(other.Weight);

            // Pseudoscalars: the relative orientation is the sign of the determinants of the two bases.
            if (k == n)
            {
                var relativeOrientation = BasisMatrix.DeterminantSign(Tolerances.Zero) * other.BasisMatrix.DeterminantSign(Tolerances.Zero);
                return Math.Sign(Weight) * Math.Sign(other.Weight) * relativeOrientation > 0.0;
            }

            var signA = Math.Sign(Weight);
            var signB = Math.Sign(other.Weight);
            if (signA == 0 || signB == 0) return false;

            if (!IsSameSpan(other)) return false;

            var a = BasisValues;
            var b = other.BasisValues;
            double orientationSign;

            // Grade 1: the sign of the dot product of the two vectors.
            if (k == 1)
            {
                orientationSign = Math.Sign(QuadraticSpacesUtils.Dot(a.AsSpan(0, n), b.AsSpan(0, n)));
            }
            // Grade 2: the sign of the 2×2 determinant of the cross-Gram matrix.
            else if (k == 2)
            {
                var g00 = QuadraticSpacesUtils.Dot(a.AsSpan(0, n), b.AsSpan(0, n));
                var g01 = QuadraticSpacesUtils.Dot(a.AsSpan(0, n), b.AsSpan(n, n));
                var g10 = QuadraticSpacesUtils.Dot(a.AsSpan(n, n), b.AsSpan(0, n));
                var g11 = QuadraticSpacesUtils.Dot(a.AsSpan(n, n), b.AsSpan(n, n));
                orientationSign = Math.Sign(g00 * g11 - g01 * g10);
            }
            // Higher grades: the sign of the determinant of the cross-Gram matrix.
            else
            {
                var crossSign = QuadraticSpacesUtils.CrossProduct(a, k, b, k, n).DeterminantSign(Tolerances.Zero);
                orientationSign = crossSign.IsPositive ? 1.0 : crossSign.IsZero ? 0.0 : -1.0;
            }

            // Same orientation when the weight signs and the basis orientation sign multiply to a positive number.
            return signA * signB * orientationSign > 0.0;
        }

        /// <summary>
        /// Tests equality of the two blades: same span, same orientation, and the same magnitude to within the geometric
        /// tolerance. Two zero-weight subspaces of the same shape are considered equal.
        /// </summary>
        /// <param name="other">The other subspace.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsSameSubspace(QuadraticSubspaceBase other)
        {
            if (ReferenceEquals(this, other)) return true;

            var k = SubspaceDimensions;
            var n = SpaceDimensions;
            if (k != other.SubspaceDimensions || n != other.SpaceDimensions) return false;

            var w1 = AbsWeight;
            var w2 = other.AbsWeight;

            if (w1 <= Tolerances.Zero && w2 <= Tolerances.Zero) return true;
            if (w1 <= Tolerances.Zero || w2 <= Tolerances.Zero) return false;
            if (!IsSameOrientedSpan(other)) return false;

            return w1.IsNearEqual(w2, Tolerances.Geometric * Math.Max(1, Math.Max(w1, w2)));
        }

        /// <summary>
        /// Tests whether this subspace is the negative of the other: the same span, but the opposite orientation
        /// with equal magnitude. The relative scale must be close to −1.
        /// </summary>
        /// <param name="other">The other subspace.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNegativeSubspace(QuadraticSubspaceBase other)
        {
            if (ReferenceEquals(this, other)) return false;

            var k = SubspaceDimensions;
            var n = SpaceDimensions;
            if (k != other.SubspaceDimensions || n != other.SpaceDimensions) return false;
            if (Math.Abs(Weight) <= Tolerances.Zero && Math.Abs(other.Weight) <= Tolerances.Zero) return false;
            if (Math.Abs(Weight) <= Tolerances.Zero || Math.Abs(other.Weight) <= Tolerances.Zero) return false;
            if (!IsSameSpan(other)) return false;

            return GetRelativeScale(other).IsNearMinusOne(Tolerances.Geometric);
        }

        /// <summary>
        /// Tests whether two subspaces are the same up to orientation: the same span, with the same magnitude and the
        /// relative scale ±1, regardless of orientation.
        /// </summary>
        /// <param name="other">The other subspace.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsSameUnorientedSubspace(QuadraticSubspaceBase other)
        {
            if (ReferenceEquals(this, other)) return true;

            var k = SubspaceDimensions;
            var n = SpaceDimensions;
            if (k != other.SubspaceDimensions || n != other.SpaceDimensions) return false;
            if (Math.Abs(Weight) <= Tolerances.Zero && Math.Abs(other.Weight) <= Tolerances.Zero) return true;
            if (Math.Abs(Weight) <= Tolerances.Zero || Math.Abs(other.Weight) <= Tolerances.Zero) return false;
            if (!IsSameSpan(other)) return false;

            return GetRelativeScale(other).Abs().IsNearOne(Tolerances.Geometric);
        }

        /// <summary>
        /// The scalar λ such that this blade equals λ times the other blade, where both have the same span. For k = n
        /// the relative scale is (wA/wB)·sign(det QA·det QB). For smaller grades the orientation sign is computed from
        /// the cross-Gram matrix, using the same rules as IsSameOrientedSpan. Throws if the shapes differ or the other
        /// weight is zero.
        /// </summary>
        /// <param name="other">The subspace to compare against.</param>
        public double GetRelativeScale(QuadraticSubspaceBase other)
        {
            if (other is null) throw new ArgumentNullException(nameof(other));

            var k = SubspaceDimensions;
            var n = SpaceDimensions;

            if (k != other.SubspaceDimensions || n != other.SpaceDimensions)
                throw new ArgumentException("Subspaces must share the same ambient and subspace dimensions.", nameof(other));

            if (Math.Abs(other.Weight) < Tolerances.Zero)
                throw new ArgumentException("Cannot compute relative scale against a zero-weight subspace.", nameof(other));

            if (k == 0) return Weight / other.Weight;

            if (k == n)
            {
                var detSign = BasisMatrix.DeterminantSign(Tolerances.Zero) * other.BasisMatrix.DeterminantSign(Tolerances.Zero);
                return (Weight / other.Weight) * detSign;
            }

            double orientationSign;

            // Grade 1: sign of the dot product.
            if (k == 1)
            {
                var dot = 0.0;
                if (BasisMatrix is DenseMatrix dA && other.BasisMatrix is DenseMatrix dB)
                {
                    var a = dA.Values; var b = dB.Values;
                    for (var r = 0; r < n; r++) dot += a[r] * b[r];
                }
                else
                {
                    for (var r = 0; r < n; r++) dot += BasisMatrix[r, 0] * other.BasisMatrix[r, 0];
                }
                orientationSign = Math.Sign(dot);
            }
            // Grade 2: sign of the 2×2 determinant of the cross-Gram matrix.
            else if (k == 2)
            {
                double g00 = 0, g01 = 0, g10 = 0, g11 = 0;
                if (BasisMatrix is DenseMatrix dA && other.BasisMatrix is DenseMatrix dB)
                {
                    var a = dA.Values; var b = dB.Values;
                    for (var r = 0; r < n; r++)
                    {
                        var a0 = a[r]; var a1 = a[r + n]; var b0 = b[r]; var b1 = b[r + n];
                        g00 += a0 * b0; g01 += a0 * b1; g10 += a1 * b0; g11 += a1 * b1;
                    }
                }
                else
                {
                    for (var r = 0; r < n; r++)
                    {
                        g00 += BasisMatrix[r, 0] * other.BasisMatrix[r, 0];
                        g01 += BasisMatrix[r, 0] * other.BasisMatrix[r, 1];
                        g10 += BasisMatrix[r, 1] * other.BasisMatrix[r, 0];
                        g11 += BasisMatrix[r, 1] * other.BasisMatrix[r, 1];
                    }
                }
                orientationSign = Math.Sign(g00 * g11 - g01 * g10);
            }
            // Higher grades: determinant of the k × k cross-Gram matrix by Gaussian elimination with partial pivoting.
            else
            {
                var buf = ArrayPool<double>.Shared.Rent(k * k);
                try
                {
                    if (BasisMatrix is DenseMatrix dA && other.BasisMatrix is DenseMatrix dB)
                    {
                        var a = dA.Values; var b = dB.Values;
                        for (var j = 0; j < k; j++)
                        {
                            var bOff = j * n; var dstOff = j * k;
                            for (var i = 0; i < k; i++)
                            {
                                var aOff = i * n; var dot = 0.0;
                                for (var r = 0; r < n; r++) dot += a[aOff + r] * b[bOff + r];
                                buf[dstOff + i] = dot;
                            }
                        }
                    }
                    else
                    {
                        for (var j = 0; j < k; j++)
                        for (var i = 0; i < k; i++)
                        {
                            var dot = 0.0;
                            for (var r = 0; r < n; r++) dot += BasisMatrix[r, i] * other.BasisMatrix[r, j];
                            buf[j * k + i] = dot;
                        }
                    }

                    // Elimination: each row swap flips the sign, and so does each negative pivot.
                    orientationSign = 1.0;
                    for (var col = 0; col < k; col++)
                    {
                        var pivotRow = col;
                        var maxAbs = Math.Abs(buf[col + col * k]);
                        for (var row = col + 1; row < k; row++)
                        {
                            var v = Math.Abs(buf[row + col * k]);
                            if (v > maxAbs) { maxAbs = v; pivotRow = row; }
                        }

                        if (maxAbs < Tolerances.Zero) return 0.0;

                        if (pivotRow != col)
                        {
                            for (var c = col; c < k; c++)
                            {
                                var i1 = col + c * k; var i2 = pivotRow + c * k;
                                (buf[i1], buf[i2]) = (buf[i2], buf[i1]);
                            }
                            orientationSign = -orientationSign;
                        }

                        var pivot = buf[col + col * k];
                        if (pivot < 0) orientationSign = -orientationSign;

                        for (var row = col + 1; row < k; row++)
                        {
                            var factor = buf[row + col * k] / pivot;
                            for (var c = col + 1; c < k; c++)
                                buf[row + c * k] -= factor * buf[col + c * k];
                        }
                    }
                }
                finally
                {
                    ArrayPool<double>.Shared.Return(buf);
                }
            }

            return (Weight / other.Weight) * orientationSign;
        }

        /// <summary>
        /// Tests whether two subspaces of equal dimension are isoclinic: all their principal angles are equal, so that
        /// the largest and smallest singular values of the cross-Gram matrix agree to within the geometric tolerance.
        /// </summary>
        /// <param name="other">The other subspace.</param>
        public bool IsIsoclinicTo(QuadraticSubspaceBase other)
        {
            if (SubspaceDimensions != other.SubspaceDimensions) return false;
            if (ReferenceEquals(this, other)) return true;

            var crossGram = BasisMatrix.TransposeThisAndMultiply(other.BasisMatrix);
            var svd = crossGram.Svd(computeVectors: false);

            if (svd.S.Count == 0) return true;
            var maxCos = svd.S[0];
            var minCos = svd.S[^1];

            return maxCos - minCos < Tolerances.Geometric;
        }

        /// <summary>
        /// Tests whether a vector lies in the subspace: the residual v − Q·Qᵀ·M·v must be small relative to ‖v‖.
        /// The zero vector is always contained, and no vector is contained in a scalar.
        /// </summary>
        /// <param name="vector">The vector to test.</param>
        public bool ContainsVector(RealVector vector)
        {
            ArgumentNullException.ThrowIfNull(vector);

            if (vector.Count != SpaceDimensions)
                throw new ArgumentException("Vector dimension must match ambient space dimension.", nameof(vector));

            var norm = QuadraticSpacesUtils.SafeNorm(QuadraticSpacesUtils.ValuesOf(vector));
            if (norm == 0.0) return true;
            if (SubspaceDimensions == 0) return false;

            var residual = vector - BasisMatrix * BasisMatrix.TransposeThisAndMultiply(vector);
            return residual.L2Norm() <= Tolerances.Geometric * norm;
        }

        /// <summary>
        /// The Hermitian norm squared |A|²_H = |w²·det G|. For a scalar it is w². It is computed through
        /// WeightedDeterminant, so a tiny but non-zero weight keeps its full scale.
        /// </summary>
        public double HermitianNormSquared()
        {
            if (SubspaceDimensions == 0)
                return Weight * Weight;

            return Math.Abs(WeightedDeterminant(Weight, Weight, MetricGramMatrixDeterminant));
        }

        /// <summary>The Hermitian norm, the square root of HermitianNormSquared.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double HermitianNorm() => HermitianNormSquared().SqrtOfAbs();

        /// <summary>
        /// The magnitude squared A·Ã = w²·det G, where Ã is the reversion of A. For a Euclidean metric det G = 1, so
        /// the value is exactly w². For a scalar it is w².
        /// </summary>
        public double MagnitudeSquared()
        {
            if (SubspaceDimensions == 0)
                return Weight * Weight;

            return WeightedDeterminant(Weight, Weight, MetricGramMatrixDeterminant);
        }

        /// <summary>
        /// The signed squared magnitude A*A = (−1)^(k(k−1)/2)·|A|². The sign follows the reversion rule for the grade.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double Squared()
        {
            var mag2 = MagnitudeSquared();
            return SubspaceDimensions.ReverseIsNegativeOfGrade() ? -mag2 : mag2;
        }

        /// <summary>The magnitude |A| = √|A·Ã|, the square root of the absolute squared magnitude.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double Magnitude() => MagnitudeSquared().SqrtOfAbs();

        /// <summary>
        /// The metric volume √|det G| of the blade, the factor by which the Gram determinant scales its volume.
        /// Returns 0 for a degenerate blade and +∞ if the logarithm overflows.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double MetricVolume()
        {
            var detData = MetricGramMatrixDeterminant;
            if (detData.Sign.IsZero) return 0.0;

            // Work with the logarithm to avoid overflow and underflow; the bounds are the largest and smallest exponentials.
            var logVolume = 0.5 * detData.LogOfAbs;
            if (logVolume > 709.78) return double.PositiveInfinity;
            if (logVolume < -708.39) return 0.0;

            return Math.Exp(logVolume);
        }

        /// <summary>
        /// The factor that multiplies the unit pseudoscalar to give this blade when it is a full-grade subspace:
        /// w·√|det G| with the sign of the orientation. Returns 0 if the orientation is zero or the volume is infinite
        /// with zero weight.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double PseudoscalarScalingFactor()
        {
            var orientation = PseudoscalarOrientation();
            if (orientation.IsZero) return 0d;

            var volume = MetricVolume();
            if (double.IsInfinity(volume) && Math.Abs(Weight) <= Tolerances.Zero) return 0d;

            var scalar = Weight * volume;
            return orientation.IsPositive ? scalar : -scalar;
        }

        /// <summary>
        /// The sign of the determinant of the basis of a full-grade subspace (k = n), which gives its orientation.
        /// Small dimensions use closed formulas. Larger ones use Gaussian elimination with partial pivoting. Throws if
        /// the subspace does not span the whole space.
        /// </summary>
        public IntegerSign PseudoscalarOrientation()
        {
            var n = SpaceDimensions;
            if (SubspaceDimensions != n)
                throw new InvalidOperationException("Subspace must span the full quadratic space (k = n) to evaluate relative orientation.");
            if (n == 0 || Math.Abs(Weight) <= Tolerances.Zero) return IntegerSign.Zero;
            if (n == 1) return BasisMatrix[0, 0].Sign();
            if (n == 2) return (BasisMatrix[0, 0] * BasisMatrix[1, 1] - BasisMatrix[0, 1] * BasisMatrix[1, 0]).Sign();
            if (n == 3)
            {
                // Expansion of the 3×3 determinant along the first row.
                var det =
                    BasisMatrix[0, 0] * (BasisMatrix[1, 1] * BasisMatrix[2, 2] - BasisMatrix[1, 2] * BasisMatrix[2, 1]) -
                    BasisMatrix[0, 1] * (BasisMatrix[1, 0] * BasisMatrix[2, 2] - BasisMatrix[1, 2] * BasisMatrix[2, 0]) +
                    BasisMatrix[0, 2] * (BasisMatrix[1, 0] * BasisMatrix[2, 1] - BasisMatrix[1, 1] * BasisMatrix[2, 0]);
                return det.Sign();
            }

            // Very large dimensions use the library's determinant routine.
            if (n > 64) return BasisMatrix.DeterminantSign(Tolerances.Zero);

            // Otherwise run Gaussian elimination on a copy, tracking the sign of each row swap and each negative pivot.
            var length = n * n;
            var buffer = ArrayPool<double>.Shared.Rent(length);

            try
            {
                if (BasisMatrix is DenseMatrix denseMatrix)
                {
                    Array.Copy(denseMatrix.Values, 0, buffer, 0, length);
                }
                else
                {
                    for (var c = 0; c < n; c++)
                        for (var r = 0; r < n; r++)
                            buffer[c * n + r] = BasisMatrix[r, c];
                }

                var detSign = IntegerSign.Positive;

                for (var c = 0; c < n; c++)
                {
                    var pivotRow = c;
                    var maxVal = Math.Abs(buffer[c * n + c]);

                    for (var r = c + 1; r < n; r++)
                    {
                        var val = Math.Abs(buffer[c * n + r]);
                        if (val > maxVal) { maxVal = val; pivotRow = r; }
                    }

                    if (maxVal <= Tolerances.Zero) return IntegerSign.Zero;

                    if (pivotRow != c)
                    {
                        for (var col = c; col < n; col++)
                        {
                            var idx1 = col * n + c; var idx2 = col * n + pivotRow;
                            (buffer[idx1], buffer[idx2]) = (buffer[idx2], buffer[idx1]);
                        }
                        detSign = -detSign;
                    }

                    var pivotVal = buffer[c * n + c];
                    if (pivotVal < 0) detSign = -detSign;

                    for (var r = c + 1; r < n; r++)
                    {
                        var factor = buffer[c * n + r] / pivotVal;
                        for (var col = c + 1; col < n; col++)
                            buffer[col * n + r] -= factor * buffer[col * n + c];
                    }
                }

                return detSign;
            }
            finally
            {
                ArrayPool<double>.Shared.Return(buffer);
            }
        }

        /// <summary>
        /// Returns the vector of a grade-1 subspace as a real vector, w·q₁. Throws if the subspace is not a vector.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RealVector ToVector() => IsVector() ? BasisMatrix.Column(0) * Weight : throw new InvalidOperationException();

        /// <summary>Converts a grade-1 subspace in two dimensions into a 2D vector, scaled by the weight.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public LinFloat64Vector2D ToVector2D()
        {
            if (!IsVector() || SpaceDimensions != 2) throw new InvalidOperationException();
            return LinFloat64Vector2D.Create(Weight * BasisMatrix[0, 0], Weight * BasisMatrix[1, 0]);
        }

        /// <summary>Converts a grade-1 subspace in three dimensions into a 3D vector, scaled by the weight.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public LinFloat64Vector3D ToVector3D()
        {
            if (!IsVector() || SpaceDimensions != 3) throw new InvalidOperationException();
            return LinFloat64Vector3D.Create(Weight * BasisMatrix[0, 0], Weight * BasisMatrix[1, 0], Weight * BasisMatrix[2, 0]);
        }

        /// <summary>Converts a grade-1 subspace in four dimensions into a 4D vector, scaled by the weight.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public LinFloat64Vector4D ToVector4D()
        {
            if (!IsVector() || SpaceDimensions != 4) throw new InvalidOperationException();
            return LinFloat64Vector4D.Create(Weight * BasisMatrix[0, 0], Weight * BasisMatrix[1, 0], Weight * BasisMatrix[2, 0], Weight * BasisMatrix[3, 0]);
        }

        /// <summary>Converts a grade-1 subspace into an n-dimensional vector object.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public LinFloat64Vector ToVectorNd() => ToVector().ToVectorNd();

        /// <summary>
        /// Returns the components w·vᵢ of a grade-1 subspace as a new array. Throws if the subspace is not a vector.
        /// </summary>
        public double[] ToVectorAsArray1D()
        {
            if (!IsVector()) throw new InvalidOperationException("Subspace must be of grade 1 to be converted to a vector.");
            var n = SpaceDimensions;
            var result = new double[n];
            var weight = Weight;

            if (BasisMatrix is DenseMatrix dense)
            {
                var values = dense.Values;
                for (var i = 0; i < n; i++) result[i] = weight * values[i];
            }
            else
            {
                for (var i = 0; i < n; i++) result[i] = weight * BasisMatrix[i, 0];
            }
            return result;
        }

        /// <summary>
        /// Copies the weighted components of a grade-1 subspace into an existing array, starting at the given offset.
        /// Throws if the length exceeds the space dimension or the destination is too small.
        /// </summary>
        /// <param name="destination">The array that receives the components.</param>
        /// <param name="offset">The index at which to start writing.</param>
        /// <param name="length">The number of components to copy.</param>
        public void ToVectorCopyToArray1D(double[] destination, int offset, int length)
        {
            if (!IsVector()) throw new InvalidOperationException("Subspace must be of grade 1 to be converted to a vector.");
            var n = SpaceDimensions;
            if (length > n) throw new ArgumentOutOfRangeException(nameof(length), "Length cannot exceed ambient dimensions.");
            if (offset + length > destination.Length) throw new ArgumentException("Destination array is too small for the requested offset and length.");

            var weight = Weight;
            if (BasisMatrix is DenseMatrix dense)
            {
                var values = dense.Values;
                for (var i = 0; i < length; i++) destination[offset + i] = weight * values[i];
            }
            else
            {
                for (var i = 0; i < length; i++) destination[offset + i] = weight * BasisMatrix[i, 0];
            }
        }

        /// <summary>Returns the vector form of a grade-1 subspace as a Geometric Algebra scalar-indexed vector.</summary>
        /// <param name="scalingFactor">An extra real factor applied to the coefficients.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public XGaFloat64Scalar ToVGaScalar(double scalingFactor = 1d)
        {
            if (!IsScalar()) throw new InvalidOperationException();
            return XGaFloat64Processor.Euclidean.Scalar(scalingFactor * Weight);
        }

        /// <summary>Returns the subspace as a Geometric Algebra vector, with coefficients taken from the basis-index dictionary.</summary>
        /// <param name="scalingFactor">An extra real factor applied to the coefficients.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public XGaFloat64Vector ToVGaVector(double scalingFactor = 1d)
        {
            if (!IsVector()) throw new InvalidOperationException();
            return XGaFloat64Processor.Euclidean.Vector(GetGaBasisScalarDictionary(scalingFactor));
        }

        /// <summary>Returns the subspace as a Geometric Algebra bivector, with coefficients from the basis-index dictionary.</summary>
        /// <param name="scalingFactor">An extra real factor applied to the coefficients.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public XGaFloat64Bivector ToVGaBivector(double scalingFactor = 1d)
        {
            if (!IsBivector()) throw new InvalidOperationException();
            return XGaFloat64Processor.Euclidean.Bivector(GetGaBasisScalarDictionary(scalingFactor));
        }

        /// <summary>Returns the subspace as a Geometric Algebra k-vector of its own grade.</summary>
        /// <param name="scalingFactor">An extra real factor applied to the coefficients.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public XGaFloat64KVector ToVGaKVector(double scalingFactor = 1d)
        {
            return XGaFloat64Processor.Euclidean.KVector(Grade, GetGaBasisScalarDictionary(scalingFactor));
        }

        /// <summary>Returns the subspace as a general graded multivector.</summary>
        /// <param name="scalingFactor">An extra real factor applied to the coefficients.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public XGaFloat64GradedMultivector ToVGaMultivector(double scalingFactor = 1d) => ToVGaKVector(scalingFactor).ToGradedMultivector();

        /// <summary>
        /// The n × n matrix of a bivector (a 2-dimensional subspace), B = w·(u vᵀ − v uᵀ), where u and v are the two
        /// basis vectors. Throws if the subspace does not have dimension 2.
        /// </summary>
        public RealMatrix GetBivectorMatrix()
        {
            var n = SpaceDimensions;
            if (SubspaceDimensions != 2)
                throw new InvalidOperationException("Bivector matrix extraction is strictly defined for 2-dimensional subspaces (planes).");

            var u = BasisMatrix.Column(0);
            var v = BasisMatrix.Column(1);
            var bivectorMatrix = new DenseMatrix(n, n);

            var uArr = (u as DenseVector)?.Values;
            var vArr = (v as DenseVector)?.Values;

            // Fill the antisymmetric matrix entry by entry, using the raw arrays when they are available.
            if (uArr != null && vArr != null)
            {
                for (var r = 0; r < n; r++)
                {
                    var u_r = uArr[r];
                    var v_r = vArr[r];
                    for (var c = 0; c < n; c++)
                        bivectorMatrix[r, c] = u_r * vArr[c] - v_r * uArr[c];
                }
            }
            else
            {
                for (var r = 0; r < n; r++)
                {
                    for (var c = 0; c < n; c++)
                        bivectorMatrix[r, c] = u[r] * v[c] - v[r] * u[c];
                }
            }

            // Apply the weight when it differs from one.
            if (Math.Abs(Weight - 1.0) > Tolerances.Zero)
                bivectorMatrix.Multiply(Weight, bivectorMatrix);

            return bivectorMatrix;
        }

        /// <summary>Returns a copy of the basis matrix.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RealMatrix GetBasisMatrix() => BasisMatrix.Clone();

        /// <summary>Returns the basis matrix multiplied by the weight, that is w·Q.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RealMatrix GetWeightedBasisMatrix() => Weight * BasisMatrix;

        /// <summary>Returns the basis vector with the given index.</summary>
        /// <param name="index">The zero-based index of the basis vector.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RealVector BasisVector(int index) => BasisMatrix.Column(index);

        /// <summary>Enumerates the basis vectors, one column at a time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IEnumerable<RealVector> BasisVectors() => BasisMatrix.EnumerateColumns();

        /// <summary>
        /// Enumerates k vectors whose wedge product is the blade, each scaled by |w|^(1/k), with the sign of the weight
        /// carried by the last vector. This gives a representation of the blade as an explicit product of vectors.
        /// A zero-scaled weight produces an empty sequence.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IEnumerable<RealVector> SpanningVectors()
        {
            var weight = Math.Pow(AbsWeight, 1d / Grade);
            if (weight.IsNearZero(Tolerances.Zero)) yield break;

            for (var i = 0; i < Grade; i++)
            {
                var w = i == Grade - 1 && Weight < 0 ? -weight : weight;
                yield return BasisMatrix.Column(i) * w;
            }
        }

        /// <summary>Returns an enumerator over the basis vectors, in column order.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IEnumerator<RealVector> GetEnumerator() => BasisMatrix.EnumerateColumns().GetEnumerator();

        /// <summary>Non-generic form of GetEnumerator, required by IEnumerable.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <summary>
        /// Reinterprets this subspace in a Euclidean space of the same dimension, keeping the basis and the weight.
        /// Throws if the dimensions differ.
        /// </summary>
        /// <param name="spaceBase">The target Euclidean space.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public EuclideanSubspace SetSpace(EuclideanQuadraticSpace spaceBase)
        {
            if (SpaceDimensions != spaceBase.Dimensions) throw new InvalidOperationException();
            return new EuclideanSubspace(spaceBase, BasisMatrix, Weight, true);
        }

        /// <summary>Reinterprets this subspace in a Euclidean space with the given weight.</summary>
        /// <param name="spaceBase">The target Euclidean space.</param>
        /// <param name="weight">The weight of the result.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public EuclideanSubspace SetSpace(EuclideanQuadraticSpace spaceBase, double weight)
        {
            if (SpaceDimensions != spaceBase.Dimensions) throw new InvalidOperationException();
            return new EuclideanSubspace(spaceBase, BasisMatrix, weight, true);
        }

        /// <summary>Reinterprets this subspace in a canonical space of the same dimension, keeping the basis and the weight.</summary>
        /// <param name="spaceBase">The target canonical space.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public CanonicalSubspace SetSpace(CanonicalQuadraticSpace spaceBase)
        {
            if (SpaceDimensions != spaceBase.Dimensions) throw new InvalidOperationException();
            return new CanonicalSubspace(spaceBase, BasisMatrix, Weight, true);
        }

        /// <summary>Reinterprets this subspace in a canonical space with the given weight.</summary>
        /// <param name="spaceBase">The target canonical space.</param>
        /// <param name="weight">The weight of the result.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public CanonicalSubspace SetSpace(CanonicalQuadraticSpace spaceBase, double weight)
        {
            if (SpaceDimensions != spaceBase.Dimensions) throw new InvalidOperationException();
            return new CanonicalSubspace(spaceBase, BasisMatrix, weight, true);
        }

        /// <summary>Reinterprets this subspace in a Witt space of the same dimension, keeping the basis and the weight.</summary>
        /// <param name="spaceBase">The target Witt space.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public WittSubspace SetSpace(WittQuadraticSpace spaceBase)
        {
            if (SpaceDimensions != spaceBase.Dimensions) throw new InvalidOperationException();
            return new WittSubspace(spaceBase, BasisMatrix, Weight, true);
        }

        /// <summary>Reinterprets this subspace in a Witt space with the given weight.</summary>
        /// <param name="spaceBase">The target Witt space.</param>
        /// <param name="weight">The weight of the result.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public WittSubspace SetSpace(WittQuadraticSpace spaceBase, double weight)
        {
            if (SpaceDimensions != spaceBase.Dimensions) throw new InvalidOperationException();
            return new WittSubspace(spaceBase, BasisMatrix, weight, true);
        }

        /// <summary>Reinterprets this subspace in a Sylvester space of the same dimension, keeping the basis and the weight.</summary>
        /// <param name="spaceBase">The target Sylvester space.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public SylvesterSubspace SetSpace(SylvesterQuadraticSpace spaceBase)
        {
            if (SpaceDimensions != spaceBase.Dimensions) throw new InvalidOperationException();
            return new SylvesterSubspace(spaceBase, BasisMatrix, Weight, true);
        }

        /// <summary>Reinterprets this subspace in a Sylvester space with the given weight.</summary>
        /// <param name="spaceBase">The target Sylvester space.</param>
        /// <param name="weight">The weight of the result.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public SylvesterSubspace SetSpace(SylvesterQuadraticSpace spaceBase, double weight)
        {
            if (SpaceDimensions != spaceBase.Dimensions) throw new InvalidOperationException();
            return new SylvesterSubspace(spaceBase, BasisMatrix, weight, true);
        }

        /// <summary>Metric reflection of a vector in the subspace. Implemented by the derived class for its metric.</summary>
        /// <param name="vector">The vector to reflect.</param>
        public abstract RealVector ReflectVector(RealVector vector);

        /// <summary>Metric reflection applied to each column of a matrix. Implemented by the derived class.</summary>
        /// <param name="columnVectors">The matrix whose columns are reflected.</param>
        public abstract RealMatrix ReflectColumnVectors(RealMatrix columnVectors);

        /// <summary>The n × n projection matrix onto the subspace. Implemented by the derived class.</summary>
        public abstract RealMatrix GetProjectionMatrix();

        /// <summary>The n × n reflection matrix in the subspace. Implemented by the derived class.</summary>
        public abstract RealMatrix GetReflectionMatrix();

        /// <summary>Metric projection of a vector onto the subspace. Implemented by the derived class.</summary>
        /// <param name="projectedVector">The vector to project.</param>
        public abstract RealVector ProjectVector(RealVector projectedVector);

        /// <summary>
        /// The rejection of a vector from the subspace, v − P·v. A rejection with negligible length, relative to ‖v‖,
        /// is replaced by the zero vector.
        /// </summary>
        /// <param name="vector">The vector to reject.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RealVector RejectVector(RealVector vector)
        {
            var projection = ProjectVector(vector);
            var rejection = vector - projection;

            return rejection.L2Norm() < Tolerances.Geometric * vector.L2Norm()
                ? new DenseVector(vector.Count)
                : rejection;
        }

        /// <summary>
        /// Coordinates of a world-space vector in the subspace's basis: Qᵀ·x. The vector must have the space dimension.
        /// </summary>
        /// <param name="worldVector">The vector in ℝⁿ.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RealVector ToLocalCoordinates(RealVector worldVector)
        {
            if (worldVector.Count != SpaceDimensions)
                throw new ArgumentException("Local vector dimension must match subspace dimension.");
            return BasisMatrix.TransposeThisAndMultiply(worldVector);
        }

        /// <summary>
        /// The world-space vector Q·c with local coordinates c. The coordinate vector must have length k.
        /// </summary>
        /// <param name="localVector">The coordinates c in the subspace basis.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RealVector ToWorldCoordinates(RealVector localVector)
        {
            if (localVector.Count != SubspaceDimensions)
                throw new ArgumentException("Local vector dimension must match subspace dimension.");
            return BasisMatrix * localVector;
        }

        /// <summary>
        /// The reciprocal basis Q·G⁺, which is dual to Q with respect to the metric. For a Euclidean metric it equals Q.
        /// </summary>
        public RealMatrix GetReciprocalBasis()
            => IsEuclideanMetric ? BasisMatrix.Clone() : BasisMatrix * MetricGramPseudoInverse;

        /// <summary>
        /// Computes the Euclidean Hodge dual data, which are a weight and a basis for the orthogonal complement. It uses
        /// Householder QR on the basis. The reflections give R and the accumulated reflectors V, from which the complement
        /// basis is formed by applying the reflections in reverse order to the trailing standard vectors. The weight is
        /// adjusted by the product of the signs of diag(R) and the parity of the reflections, which fixes the orientation.
        /// A scalar gives the identity (the full complement), and a pseudoscalar gives the zero basis.
        /// </summary>
        public (double weight, RealMatrix basisMatrix) GetHodgeDualData()
        {
            var n = SpaceDimensions;
            var k = SubspaceDimensions;

            if (k == 0) return (Weight, RealMatrix.Build.DenseIdentity(n));
            if (k == n)
            {
                var detSign = BasisMatrix.DeterminantSign(Tolerances.Zero);
                return (Weight * detSign, RealMatrix.Build.Dense(n, 0));
            }

            // Householder reduction of a copy of the basis to upper-triangular form R, storing each reflector in vMatrix.
            var rMatrix = BasisMatrix.Clone();
            var vMatrix = RealMatrix.Build.Dense(n, k);
            var reflectionApplied = new bool[k];
            var reflectionParity = 1.0;

            for (var i = 0; i < k; i++)
            {
                var normSq = 0.0;
                for (var r = i; r < n; r++) normSq += rMatrix[r, i] * rMatrix[r, i];
                var normX = Math.Sqrt(normSq);

                if (normX <= Tolerances.Zero) { reflectionApplied[i] = false; continue; }

                // Build the Householder vector v = x + sign(x₁)·‖x‖·e₁, with the sign chosen to avoid cancellation.
                var u1 = rMatrix[i, i];
                var tau = u1 >= 0.0 ? normX : -normX;
                var v1 = u1 + tau;

                vMatrix[i, i] = v1;
                var vNormSq = v1 * v1;

                for (var r = i + 1; r < n; r++)
                {
                    var val = rMatrix[r, i];
                    vMatrix[r, i] = val;
                    vNormSq += val * val;
                }

                // Normalize the reflector and apply the reflection I − 2vvᵀ to the remaining columns.
                var vNorm = Math.Sqrt(vNormSq);
                for (var r = i; r < n; r++) vMatrix[r, i] /= vNorm;

                for (var c = i; c < k; c++)
                {
                    var dot = 0.0;
                    for (var r = i; r < n; r++) dot += vMatrix[r, i] * rMatrix[r, c];

                    var twoDot = 2.0 * dot;
                    for (var r = i; r < n; r++) rMatrix[r, c] -= twoDot * vMatrix[r, i];

                    // The reflection zeros the entries below the diagonal in column i.
                    if (c == i)
                    {
                        for (var r = i + 1; r < n; r++) rMatrix[r, c] = 0.0;
                    }
                }

                reflectionApplied[i] = true;
                reflectionParity *= -1.0;
            }

            // The complement basis starts as the trailing standard vectors e_{k+1},…,e_n.
            var dualDim = n - k;
            var basisMatrix = RealMatrix.Build.Dense(n, dualDim);
            for (var j = 0; j < dualDim; j++) basisMatrix[k + j, j] = 1.0;

            // Apply the reflections in reverse order, which maps the trailing vectors to the orthogonal complement.
            for (var i = k - 1; i >= 0; i--)
            {
                if (!reflectionApplied[i]) continue;

                for (var c = 0; c < dualDim; c++)
                {
                    var dot = 0.0;
                    for (var r = i; r < n; r++) dot += vMatrix[r, i] * basisMatrix[r, c];

                    var twoDot = 2.0 * dot;
                    for (var r = i; r < n; r++) basisMatrix[r, c] -= twoDot * vMatrix[r, i];
                }
            }

            // The orientation of the complement is determined by the reflection parity and the signs of diag(R).
            var rSign = 1.0;
            for (var i = 0; i < k; i++) rSign *= Math.Sign(rMatrix[i, i]);

            var finalOrientationSign = Math.Sign(reflectionParity * rSign);
            return (Weight * finalOrientationSign, basisMatrix);
        }

        /// <summary>
        /// The oriented Euclidean normal of a hyperplane (a subspace of dimension n − 1). It is the first column of the
        /// Hodge dual basis, scaled by the dual weight, so that the orientation matches the blade. Throws if the subspace
        /// is not a hyperplane.
        /// </summary>
        public RealVector GetEuclideanOrientedHyperplaneNormal()
        {
            if (SubspaceDimensions != SpaceDimensions - 1)
                throw new InvalidOperationException("Subspace must be a hyperplane (dimension n-1).");

            var (weight, basisMatrix) = GetHodgeDualData();
            return basisMatrix.Column(0) * weight;
        }

        /// <summary>
        /// Blade distance ‖A − B‖ between two subspaces of the same grade, with the weights included. Using
        /// ‖A − B‖² = (w₁ − w₂)² + 2·w₁·w₂·(1 − det C), where C is the cross-Gram matrix, and 1 − det C is computed
        /// as 1 − Π cos θᵢ. For small angles the recurrence d ← d·(1 − uᵢ) + uᵢ with uᵢ = 2 sin²(θᵢ/2) avoids
        /// cancellation. Different grades give the Euclidean norm of the weights. Zero weights give the Hypot distance.
        /// </summary>
        /// <param name="other">The other blade.</param>
        public double GetBladeDistance(QuadraticSubspaceBase other)
        {
            ArgumentNullException.ThrowIfNull(other);

            var k = SubspaceDimensions;
            var w1 = Weight;
            var w2 = other.Weight;

            if (k != other.SubspaceDimensions) return double.Hypot(w1, w2);
            if (k == 0) return Math.Abs(w1 - w2);
            if (w1 == 0.0 || w2 == 0.0) return double.Hypot(w1, w2);

            var crossSign = BasisMatrix.TransposeThisAndMultiply(other.BasisMatrix).DeterminantSign(Tolerances.Zero);
            if (crossSign.IsZero) return double.Hypot(w1, w2);

            IReadOnlyList<double> angles = BasisMatrix.EuclideanPrincipalAngles(other.BasisMatrix);

            double oneMinusDet;
            if (crossSign.IsPositive)
            {
                // 1 − Π cos θᵢ by the recurrence d ← d·(1 − uᵢ) + uᵢ with uᵢ = 1 − cos θᵢ = 2 sin²(θᵢ/2):
                // every term is non-negative, so no cancellation at any angle scale.
                oneMinusDet = 0.0;
                foreach (var theta in angles)
                {
                    var halfSine = Math.Sin(0.5 * theta);
                    var u = 2.0 * halfSine * halfSine;
                    oneMinusDet = oneMinusDet * (1.0 - u) + u;
                }
            }
            else
            {
                // Opposite orientation: det C is negative, so 1 − det C = 1 + Π cos θᵢ.
                var productCos = 1.0;
                foreach (var theta in angles)
                    productCos *= Math.Cos(theta);
                oneMinusDet = 1.0 + productCos;
            }

            var diff = w1 - w2;
            var distanceSq = diff * diff + 2.0 * w1 * w2 * oneMinusDet;
            return Math.Sqrt(Math.Max(0.0, distanceSq));
        }

        /// <summary>
        /// Chordal distance between two subspaces of equal dimension: √(Σ sin²θᵢ), computed from the principal angles.
        /// It is zero for identical subspaces and throws if the dimensions differ.
        /// </summary>
        /// <param name="other">The other subspace.</param>
        public double GetChordalDistance(QuadraticSubspaceBase other)
        {
            ArgumentNullException.ThrowIfNull(other);

            if (SubspaceDimensions != other.SubspaceDimensions)
                throw new ArgumentException("Chordal distance requires subspaces of the exact same dimension.");

            if (ReferenceEquals(this, other) || SubspaceDimensions == 0) return 0.0;

            IReadOnlyList<double> angles = BasisMatrix.EuclideanPrincipalAngles(other.BasisMatrix);

            // Sum of squared sines; using sin θ directly keeps small angles accurate.
            var sumSq = 0.0;
            foreach (var theta in angles)
            {
                var s = Math.Sin(theta);
                sumSq += s * s;
            }

            return Math.Sqrt(sumSq);
        }

        /// <summary>
        /// The Fréchet variance of a list of subspaces around this one: the mean of the squared chordal distances.
        /// Returns 0 for an empty list.
        /// </summary>
        /// <param name="subspaces">The subspaces to measure against.</param>
        public double GetFrechetVariance(IReadOnlyList<QuadraticSubspaceBase> subspaces)
        {
            if (subspaces.Count == 0) return 0.0;
            var varianceSum = 0.0;
            foreach (var sub in subspaces)
            {
                var dist = GetChordalDistance(sub);
                varianceSum += dist * dist;
            }
            return varianceSum / subspaces.Count;
        }

        /// <summary>
        /// The volume overlap |det(QAᵀQB)| between two subspaces of equal dimension, computed through the logarithm of
        /// the determinant. Returns 0 if the dimensions differ.
        /// </summary>
        /// <param name="other">The other subspace.</param>
        public double GetVolumeOverlap(QuadraticSubspaceBase other)
        {
            if (SubspaceDimensions != other.SubspaceDimensions) return 0.0;
            var crossGram = BasisMatrix.TransposeThisAndMultiply(other.BasisMatrix);
            var logAbsDet = crossGram.GetSquareMatrixDeterminantData(Tolerances.Zero).LogOfAbs;
            return Math.Exp(logAbsDet);
        }

        /// <summary>
        /// Expands the blade into its coordinates on the standard basis of k-blades. The coefficient of the basis
        /// element e_{i₁}∧⋯∧e_{i_k} (for i₁ &lt; ⋯ &lt; i_k) is w·s·det(Q[{i₁…i_k}, :]), the k × k minor of Q. Terms
        /// whose magnitude is below the relative tolerance (Zero times the blade's scale) are dropped. Grades 1 to 3
        /// use closed formulas, and higher grades enumerate all index combinations and evaluate each minor.
        /// </summary>
        /// <param name="scalingFactor">An extra real factor s applied to every coefficient.</param>
        public Dictionary<IndexSet, double> GetGaBasisScalarDictionary(double scalingFactor = 1)
        {
            var dict = new Dictionary<IndexSet, double>();
            var n = SpaceDimensions;
            var k = SubspaceDimensions;

            // The coordinates are w·s·det(Q[S, :]) with |det(Q[S, :])| ≤ 1 for the orthonormal basis,
            // so the drop threshold is relative to the blade's own scale |w·s|. The old absolute
            // Tolerances.Zero floor silently deleted significant coordinates of small-|w| blades
            // (at |w| ≈ 1e-10 every coordinate of grade ≥ 2 went below it), so a rebuilt
            // Subspace(dictionary) lost the blade.
            var weightScale = Math.Abs(Weight * scalingFactor);
            var tol = Tolerances.Zero * weightScale;

            // Scalar: the only coefficient is the weight itself.
            if (k == 0)
            {
                if (weightScale > tol)
                    dict[IndexSet.EmptySet] = Weight * scalingFactor;
                return dict;
            }

            if (weightScale <= tol) return dict;

            var denseBasis = BasisMatrix as DenseMatrix;
            var values = denseBasis?.Values;

            // Grade 1: the coefficient of e_i is the i-th component of the weighted vector.
            if (k == 1)
            {
                for (var i = 0; i < n; i++)
                {
                    var coeff = Weight * scalingFactor * (values != null ? values[i] : BasisMatrix[i, 0]);
                    if (Math.Abs(coeff) > tol)
                        dict[IndexSet.Unit(i)] = coeff;
                }
                return dict;
            }

            // Grade 2: the coefficient of e_i∧e_j is the 2×2 minor, q_i0·q_j1 − q_i1·q_j0.
            if (k == 2)
            {
                for (var i = 0; i < n; i++)
                {
                    var q_i0 = values != null ? values[i] : BasisMatrix[i, 0];
                    var q_i1 = values != null ? values[i + n] : BasisMatrix[i, 1];

                    for (var j = i + 1; j < n; j++)
                    {
                        var q_j0 = values != null ? values[j] : BasisMatrix[j, 0];
                        var q_j1 = values != null ? values[j + n] : BasisMatrix[j, 1];

                        var coeff = Weight * scalingFactor * (q_i0 * q_j1 - q_i1 * q_j0);
                        if (Math.Abs(coeff) > tol)
                            dict[IndexSet.Pair(i, j)] = coeff;
                    }
                }
                return dict;
            }

            // Grade 3: the coefficient of e_i∧e_j∧e_l is the 3×3 minor, expanded along its first row.
            if (k == 3)
            {
                for (var i = 0; i < n; i++)
                {
                    var q_i0 = values != null ? values[i] : BasisMatrix[i, 0];
                    var q_i1 = values != null ? values[i + n] : BasisMatrix[i, 1];
                    var q_i2 = values != null ? values[i + 2 * n] : BasisMatrix[i, 2];

                    for (var j = i + 1; j < n; j++)
                    {
                        var q_j0 = values != null ? values[j] : BasisMatrix[j, 0];
                        var q_j1 = values != null ? values[j + n] : BasisMatrix[j, 1];
                        var q_j2 = values != null ? values[j + 2 * n] : BasisMatrix[j, 2];

                        for (var l = j + 1; l < n; l++)
                        {
                            var q_l0 = values != null ? values[l] : BasisMatrix[l, 0];
                            var q_l1 = values != null ? values[l + n] : BasisMatrix[l, 1];
                            var q_l2 = values != null ? values[l + 2 * n] : BasisMatrix[l, 2];

                            var det =
                                q_i0 * (q_j1 * q_l2 - q_j2 * q_l1) -
                                q_i1 * (q_j0 * q_l2 - q_j2 * q_l0) +
                                q_i2 * (q_j0 * q_l1 - q_j1 * q_l0);

                            var coeff = Weight * scalingFactor * det;
                            if (Math.Abs(coeff) > tol)
                                dict[IndexSet.Triplet(i, j, l)] = coeff;
                        }
                    }
                }
                return dict;
            }

            // Grade k ≥ 4: enumerate every k-element index set in lexicographic order and evaluate its minor.
            var comb = new int[k];
            for (var i = 0; i < k; i++) comb[i] = i;

            var kSq = k * k;
            var buffer = ArrayPool<double>.Shared.Rent(kSq);

            try
            {
                while (true)
                {
                    // Copy the rows indexed by the current combination into a k × k buffer.
                    for (var col = 0; col < k; col++)
                    {
                        var srcOff = col * n;
                        var dstOff = col * k;

                        if (values != null)
                        {
                            for (var row = 0; row < k; row++)
                                buffer[dstOff + row] = values[srcOff + comb[row]];
                        }
                        else
                        {
                            for (var row = 0; row < k; row++)
                                buffer[dstOff + row] = BasisMatrix[comb[row], col];
                        }
                    }

                    // Pivot tolerance for the k ≥ 4 determinant stays absolute: the buffer holds a
                    // k×k submatrix of the orthonormal basis (entries of magnitude ≤ 1), which does
                    // not scale with the weight; only the coefficient drop rule above is relative.
                    var det = ComputeDeterminant(buffer, k, Tolerances.Zero);
                    var coeff = Weight * scalingFactor * det;

                    if (Math.Abs(coeff) > tol)
                    {
                        IndexSet key;

                        // For n ≤ 64 the index set fits in a 64-bit mask; otherwise store the indices as an array.
                        if (n <= 64)
                        {
                            ulong bits = 0;
                            for (var i = 0; i < k; i++) bits |= 1UL << comb[i];
                            key = IndexSet.CreateFromUInt64Pattern(bits);
                        }
                        else
                        {
                            var idxArr = new int[k];
                            comb.CopyTo(idxArr, 0);
                            key = IndexSet.Create(idxArr);
                        }

                        dict[key] = coeff;
                    }

                    // Advance to the next combination in lexicographic order; stop when none is left.
                    var pos = k - 1;
                    while (pos >= 0 && comb[pos] == n - k + pos) pos--;

                    if (pos < 0) break;

                    comb[pos]++;
                    for (var i = pos + 1; i < k; i++) comb[i] = comb[i - 1] + 1;
                }
            }
            finally
            {
                ArrayPool<double>.Shared.Return(buffer);
            }

            return dict;

            // Determinant of a dim × dim column-major matrix by Gaussian elimination with partial pivoting. The
            // result is returned as sign · exp(log|det|), so overflow becomes ±∞ and underflow becomes 0.
            // A pivot with magnitude below the tolerance means the determinant is zero.
            static double ComputeDeterminant(double[] m, int dim, double tolerance)
            {
                if (dim == 1) return m[0];
                if (dim == 2) return m[0] * m[3] - m[2] * m[1];

                var logDet = 0.0;
                var sign = 1.0;

                for (var col = 0; col < dim; col++)
                {
                    var pivotRow = col;
                    var maxAbs = Math.Abs(m[col + col * dim]);

                    for (var row = col + 1; row < dim; row++)
                    {
                        var v = Math.Abs(m[row + col * dim]);
                        if (v > maxAbs) { maxAbs = v; pivotRow = row; }
                    }

                    if (maxAbs < tolerance) return 0.0;

                    if (pivotRow != col)
                    {
                        for (var c = col; c < dim; c++)
                        {
                            var i1 = col + c * dim; var i2 = pivotRow + c * dim;
                            (m[i1], m[i2]) = (m[i2], m[i1]);
                        }
                        sign = -sign;
                    }

                    var pivot = m[col + col * dim];
                    logDet += Math.Log(Math.Abs(pivot));
                    if (pivot < 0) sign = -sign;

                    for (var row = col + 1; row < dim; row++)
                    {
                        var factor = m[row + col * dim] / pivot;
                        for (var c = col + 1; c < dim; c++)
                            m[row + c * dim] -= factor * m[col + c * dim];
                    }
                }

                if (logDet > 709.78) return double.PositiveInfinity * sign;
                if (logDet < -708.39) return 0.0;
                return sign * Math.Exp(logDet);
            }
        }

        /// <summary>
        /// Formats the blade as plain text in the form c·<e₁,e₂,…> , with the terms in ascending order of grade
        /// and then by index set. Each basis element is labelled by the given subscripts; if none are given, the labels
        /// are 1, 2, …, n. Returns "0" when no coefficient survives the tolerance. Labels are checked against the dimension.
        /// </summary>
        /// <param name="basisSubscripts">Optional labels for the n basis vectors.</param>
        public string ToGaText(string[]? basisSubscripts = null)
        {
            var bs = basisSubscripts is null
                ? SpaceDimensions.GetRange(i => (i + 1).ToString()).ToArray()
                : basisSubscripts.Length == SpaceDimensions ? basisSubscripts : throw new InvalidOperationException();

            var newDict = GetGaBasisScalarDictionary();
            if (newDict.Count == 0) return "0";

            // Drop negligible terms and sort by grade, then by index set.
            var sortedTerms = newDict
                .Where(kv => Math.Abs(kv.Value) > Tolerances.Zero)
                .OrderBy(kv => kv.Key.Count)
                .ThenBy(kv => kv.Key)
                .ToList();

            if (sortedTerms.Count == 0) return "0";

            var sb = new StringBuilder();
            for (var t = 0; t < sortedTerms.Count; t++)
            {
                var (set, c) = sortedTerms[t];
                sb.Append(FormatTerm(set, c, isFirst: t == 0));
            }

            return sb.Length == 0 ? "0" : sb.ToString();

            // Formats a real number: NaN and infinity get placeholders, near-integers print without decimals,
            // and anything else uses six significant digits.
            string FormatNumber(double value)
            {
                if (double.IsNaN(value))  return @"\text{NaN}";
                if (double.IsInfinity(value)) return @"\infty";
                return value.IsNearInteger(Tolerances.Equivalence)
                    ? value.Round().ToString(CultureInfo.InvariantCulture)
                    : value.ToString("G6");
            }

            // Formats one term: sign, optional coefficient (omitted when it is ±1), and the blade label <…>.
            string FormatTerm(IndexSet set, double coeff, bool isFirst)
            {
                var absCoeff = Math.Abs(coeff);
                var grade = set.Count;

                string prefix;
                if (isFirst) prefix = coeff < 0 ? "-" : "";
                else prefix = coeff < 0 ? " - " : " + ";

                if (grade == 0) return prefix + FormatNumber(absCoeff);

                var coeffStr = absCoeff.IsNearOne(Tolerances.Equivalence) ? "" : FormatNumber(absCoeff) + " ";

                var blade = new StringBuilder();
                blade.Append("<");
                for (var i = 0; i < set.Count; i++)
                {
                    if (i > 0) blade.Append(",");
                    blade.Append(bs[set[i]]);
                }
                blade.Append(">");

                return prefix + coeffStr + blade;
            }
        }

        /// <summary>
        /// Formats the blade as LaTeX, with each term written as a coefficient times e with a subscript. Coefficients
        /// near simple fractions with denominator at most 20 are written as the fraction num/den. Otherwise the same ordering
        /// and labelling rules as ToGaText apply.
        /// </summary>
        /// <param name="basisSubscripts">Optional labels for the n basis vectors.</param>
        public string ToGaLaTeX(string[]? basisSubscripts = null)
        {
            var bs = basisSubscripts is null
                ? SpaceDimensions.GetRange(i => (i + 1).ToString()).ToArray()
                : basisSubscripts.Length == SpaceDimensions ? basisSubscripts : throw new InvalidOperationException();

            var newDict = GetGaBasisScalarDictionary();
            if (newDict.Count == 0) return "0";

            // Drop negligible terms and sort by grade, then by index set.
            var sortedTerms = newDict
                .Where(kv => Math.Abs(kv.Value) > Tolerances.Zero)
                .OrderBy(kv => kv.Key.Count)
                .ThenBy(kv => kv.Key)
                .ToList();

            if (sortedTerms.Count == 0) return "0";

            var sb = new StringBuilder();
            for (var t = 0; t < sortedTerms.Count; t++)
            {
                var (set, c) = sortedTerms[t];
                sb.Append(FormatTerm(set, c, isFirst: t == 0));
            }

            return sb.Length == 0 ? "0" : sb.ToString();

            // Formats a real number as LaTeX: NaN and infinity get placeholders, integers print directly, and
            // values near a simple fraction with denominator at most 20 print as the fraction num/den.
            string FormatNumber(double value)
            {
                if (double.IsNaN(value))  return @"\text{NaN}";
                if (double.IsInfinity(value)) return @"\infty";

                if (value.IsNearInteger(Tolerances.Equivalence))
                    return Math.Round(value).ToString(CultureInfo.InvariantCulture);

                // Check the common fractions first, then search denominators 2…20 for a close rational.
                if (value.IsNearEqual(1d / 2d, Tolerances.Equivalence)) return @"\frac{1}{2}";
                if (value.IsNearEqual(1d / 4d, Tolerances.Equivalence)) return @"\frac{1}{4}";
                if (value.IsNearEqual(3d / 4d, Tolerances.Equivalence)) return @"\frac{3}{4}";
                if (value.IsNearEqual(1d / 3d, Tolerances.Equivalence)) return @"\frac{1}{3}";
                if (value.IsNearEqual(2d / 3d, Tolerances.Equivalence)) return @"\frac{2}{3}";
                if (value.IsNearEqual(1d / 6d, Tolerances.Equivalence)) return @"\frac{1}{6}";
                if (value.IsNearEqual(5d / 6d, Tolerances.Equivalence)) return @"\frac{5}{6}";

                for (var den = 2; den <= 20; den++)
                {
                    var num = Math.Round(value * den);
                    if (value.IsNearEqual(num / den, Tolerances.Equivalence) && !num.IsNearZero(Tolerances.Zero))
                    {
                        return num.IsNearOne(Tolerances.Equivalence)
                            ? $"\\frac{{1}}{{{den}}}"
                            : $"\\frac{{{num}}}{{{den}}}";
                    }
                }

                return value.ToString("G6");
            }

            // Formats one term: sign, optional coefficient (omitted when it is ±1), and the blade written as e with a subscript.
            string FormatTerm(IndexSet set, double coeff, bool isFirst)
            {
                var absCoeff = Math.Abs(coeff);
                var grade = set.Count;

                string prefix;
                if (isFirst) prefix = coeff < 0 ? "-" : "";
                else prefix = coeff < 0 ? " - " : " + ";

                if (grade == 0) return prefix + FormatNumber(absCoeff);

                var coeffStr = absCoeff.IsNearOne(Tolerances.Equivalence) ? "" : FormatNumber(absCoeff) + " ";

                var blade = new StringBuilder();
                blade.Append(@"\boldsymbol{e}_{");
                for (var i = 0; i < set.Count; i++)
                {
                    if (i > 0) blade.Append(",");
                    blade.Append(bs[set[i]]);
                }
                blade.Append("}");

                return prefix + coeffStr + blade;
            }
        }
    }
}
