using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Processors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;


namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors
{
    using RealMatrix = Matrix<double>;
    using RealVector = Vector<double>;

    /// <summary>
    /// A bivector in a Euclidean quadratic space. Because the metric is the identity, the Euclidean-orthogonal
    /// Schur-based decomposition of the coefficient matrix gives its blades, and the exponential has a closed form
    /// in Schur coordinates.
    /// </summary>
    public sealed class EuclideanBivector :
        QuadraticBivector<EuclideanQuadraticSpace, EuclideanSubspace, EuclideanBivector, EuclideanSimilitude>
    {

        /// <summary>Adds two Euclidean bivectors coefficient by coefficient.</summary>
        /// <exception cref="ArgumentException">The operands do not share the same metric.</exception>
        public static EuclideanBivector operator +(EuclideanBivector a, EuclideanBivector b)
        {
            if (!a.BaseSpace.IsSameMetric(b.BaseSpace))
                throw new ArgumentException("Cannot add bivectors from different metric spaces.");

            return new EuclideanBivector(a.BaseSpace, a.CoefficientsMatrix + b.CoefficientsMatrix);
        }

        /// <summary>Subtracts one Euclidean bivector from another coefficient by coefficient.</summary>
        /// <exception cref="ArgumentException">The operands do not share the same metric.</exception>
        public static EuclideanBivector operator -(EuclideanBivector a, EuclideanBivector b)
        {
            if (!a.BaseSpace.IsSameMetric(b.BaseSpace))
                throw new ArgumentException("Cannot subtract bivectors from different metric spaces.");

            return new EuclideanBivector(a.BaseSpace, a.CoefficientsMatrix - b.CoefficientsMatrix);
        }

        /// <summary>Multiplies a bivector by a real scalar on the right.</summary>
        public static EuclideanBivector operator *(EuclideanBivector bivectorBase, double scalar)
        {
            return new EuclideanBivector(bivectorBase.BaseSpace, bivectorBase.CoefficientsMatrix * scalar);
        }

        /// <summary>Multiplies a bivector by a real scalar on the left.</summary>
        public static EuclideanBivector operator *(double scalar, EuclideanBivector bivectorBase)
        {
            return new EuclideanBivector(bivectorBase.BaseSpace, scalar * bivectorBase.CoefficientsMatrix);
        }

        /// <summary>Divides every coefficient of a bivector by a real scalar.</summary>
        public static EuclideanBivector operator /(EuclideanBivector bivectorBase, double scalar)
        {
            return new EuclideanBivector(bivectorBase.BaseSpace, bivectorBase.CoefficientsMatrix / scalar);
        }

        /// <summary>Cached real Schur reduction of the bivector; null until first computed and reset on mutation.</summary>
        private SparseSkewSymmetricMatrixSchurReduction.Result? _schurCache;

        /// <summary>Cached list of Euclidean-orthonormal planes (U1, U2) with weights; null until first computed.</summary>
        private List<(RealVector U1, RealVector U2, double Weight)>? _canonicalPlanes;

        /// <summary>
        /// The Euclidean-orthonormal plane decomposition of the coefficient matrix, computed on first access.
        /// </summary>
        private List<(RealVector U1, RealVector U2, double Weight)> CanonicalPlanes =>
            _canonicalPlanes ??= SkewSymmetricPlanes.Decompose(CoefficientsMatrix);

        /// <summary>Creates a bivector in the given Euclidean space from an already validated coefficient matrix.</summary>
        internal EuclideanBivector(EuclideanQuadraticSpace spaceBase, RealMatrix coefficientMatrix)
            : base(spaceBase, coefficientMatrix)
        {
        }

        /// <summary>
        /// Enumerates the canonical planes as Euclidean subspaces. Each plane's basis is its pair of orthonormal
        /// vectors, and the subspace weight is the plane's weight.
        /// </summary>
        private IEnumerable<EuclideanSubspace> EnumerateCanonicalPlanes()
        {
            var dim = BaseSpace.Dimensions;

            foreach (var (u1, u2, weight) in CanonicalPlanes)
            {
                var basis = new DenseMatrix(dim, 2);
                basis.SetColumn(0, u1);
                basis.SetColumn(1, u2);

                yield return BaseSpace.Subspace(basis, weight, true);
            }
        }

        /// <summary>Clears the Schur and plane caches in addition to the base-class caches whenever the coefficients change.</summary>
        protected override void InvalidateCaches()
        {
            _schurCache = null;
            _canonicalPlanes = null;
            base.InvalidateCaches();
        }

        /// <summary>
        /// Returns the sparse real Schur reduction of the bivector, computing and caching it on first use.
        /// The reduction supplies the Schur-coordinate transform and the list of rotation planes with their angular rates.
        /// </summary>
        /// <param name="options">Optional settings for the reduction; the defaults are used when null.</param>
        public SparseSkewSymmetricMatrixSchurReduction.Result GetSchurReduction(SparseSkewSymmetricMatrixSchurReduction.Config? options = null)
        {
            if (_schurCache is not null)
                return _schurCache;

            var decomposer = new SparseSkewSymmetricMatrixSchurReduction(Dimensions, options);

            _schurCache = decomposer.Decompose(AsSparseSkewSymmetric());
            return _schurCache;
        }

        /// <summary>
        /// Pfaffian of the coefficient matrix, returned in log-sign form. Computed by skew-symmetric Gaussian
        /// elimination with partial pivoting, so that the Pfaffian of an odd-dimensional bivector is zero.
        /// This hides the base-class method of the same name.
        /// </summary>
        public new DeterminantData Pfaffian()
        {
            var n = Dimensions;
            if ((n & 1) == 1)
                return DeterminantData.Zero;

            // Work on an exactly skew copy stored column-major in a flat array.
            var a = DenseMatrix.OfMatrix(CoefficientsMatrix);
            a.EnforceSkewSymmetryInPlace();
            var v = a.Values;

            var logAbs = 0.0;
            var negative = false;

            // Eliminate two rows and columns per step. Each step pivots on the largest entry in row k.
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

                // A zero pivot column means the Pfaffian vanishes.
                if (best == 0.0)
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

                // Compute the elimination multipliers τⱼ = a_{j,k} / pivot for the trailing indices.
                var tau = new double[n];
                for (var j = k + 2; j < n; j++)
                    tau[j] = v[j * n + k] / pivot;

                // Apply the congruence update that eliminates the trailing block while keeping it skew-symmetric.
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
        /// Returns true when the bivector is a simple blade to within a relative tolerance, meaning that at most one
        /// canonical plane carries a significant weight. The weight of each plane is compared against the largest weight.
        /// </summary>
        /// <param name="tolerance">Relative threshold; defaults to the space's zero tolerance.</param>
        public bool IsSimpleBladeDeterministic(double? tolerance = null)
        {
            var planes = CanonicalPlanes;
            if (planes.Count <= 1)
                return true;

            // Find the largest plane weight to scale the threshold.
            var maxWeight = 0.0;
            foreach (var (_, _, w) in planes)
                maxWeight = Math.Max(maxWeight, w);

            var threshold = (tolerance ?? Tolerances.Zero) * maxWeight;

            // Count planes whose weight exceeds the threshold; a second such plane means the bivector is not simple.
            var significant = 0;
            foreach (var (_, _, w) in planes)
                if (w > threshold && ++significant > 1)
                    return false;

            return true;
        }

        /// <summary>Returns the canonical planes as commuting subspaces.</summary>
        public override IEnumerable<EuclideanSubspace> GetCommutingSubspaces()
            => EnumerateCanonicalPlanes();

        /// <summary>Returns the canonical planes as invariant subspaces.</summary>
        public override IEnumerable<EuclideanSubspace> GetInvariantSubspaces()
            => EnumerateCanonicalPlanes();

        /// <summary>Returns the canonical planes as blades.</summary>
        public override IEnumerable<EuclideanSubspace> DecomposeToBlades()
            => EnumerateCanonicalPlanes();

        /// <summary>
        /// Applies the exponential exp(t·B) to a vector using the closed form in Schur coordinates. The vector is
        /// transformed into Schur coordinates, each rotation plane is rotated by the angle t·ω, and the result is transformed back.
        /// </summary>
        /// <param name="t">The exponent.</param>
        /// <param name="vector">The input vector; its length must equal the space dimension.</param>
        /// <param name="result">Optional output buffer of the space dimension; a new vector is allocated when null.</param>
        /// <returns>The transformed vector.</returns>
        public RealVector ApplyExponentialClosedForm(double t, RealVector vector, RealVector? result = null)
        {
            var dim = Dimensions;
            if (vector.Count != dim)
                throw new ArgumentException("Vector dimensions must match the space dimensions.");

            result ??= DenseVector.Build.Dense(dim);
            if (result.Count != dim)
                throw new ArgumentException("Result dimensions must match the space dimensions.");

            // Step 1: move the input into the Schur basis of the bivector.
            var schur = GetSchurReduction();
            var u = schur.ApplyForwardToVector(vector.ToArray());

            // Step 2: rotate each coordinate pair (uᵢ, uⱼ) by the angle θ = t·ω of its plane.
            foreach (var (i, j, omega) in schur.Planes)
            {
                var theta = t * omega;
                var c = Math.Cos(theta);
                var s = Math.Sin(theta);

                var ui = u[i];
                var uj = u[j];

                u[i] = c * ui + s * uj;
                u[j] = -s * ui + c * uj;
            }

            // Step 3: move the rotated coordinates back to the original basis and copy them into the output buffer.
            var vOut = schur.ApplyInverseToVector(u);
            for (var k = 0; k < dim; k++)
                result[k] = vOut[k];

            return result;
        }

        /// <summary>
        /// Converts the bivector to the XGa bivector type. Each upper-triangular coefficient Cᵢⱼ (i &lt; j) is written
        /// as the term scalingFactor·Cᵢⱼ on the basis blade eᵢ∧eⱼ.
        /// </summary>
        /// <param name="scalingFactor">A factor multiplying every coefficient; the default is 1.</param>
        public XGaFloat64Bivector ToXGaBivector(double scalingFactor = 1d)
        {
            var composer = XGaFloat64Processor.Euclidean.CreateBivectorComposer();

            for (var i = 0; i < Dimensions; i++)
            for (var j = i + 1; j < Dimensions; j++)
                composer.SetBivectorTerm(
                    i, j,
                    scalingFactor * CoefficientsMatrix[i, j]
                );

            return composer.GetBivector();
        }

        /// <summary>Converts the bivector to the XGa k-vector type; a bivector is a grade-2 k-vector, so this equals <see cref="ToXGaBivector"/>.</summary>
        /// <param name="scalingFactor">A factor multiplying every coefficient; the default is 1.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public XGaFloat64KVector ToXGaKVector(double scalingFactor = 1d)
        {
            return ToXGaBivector(scalingFactor);
        }

        /// <summary>Converts the bivector to a general XGa graded multivector containing only its grade-2 part.</summary>
        /// <param name="scalingFactor">A factor multiplying every coefficient; the default is 1.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public XGaFloat64GradedMultivector ToXGaMultivector(double scalingFactor = 1d)
        {
            return ToXGaBivector(scalingFactor).ToGradedMultivector();
        }

    }
}
