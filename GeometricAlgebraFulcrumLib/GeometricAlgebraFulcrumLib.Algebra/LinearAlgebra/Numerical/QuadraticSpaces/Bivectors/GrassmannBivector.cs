using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Processors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors
{
    using RealMatrix = Matrix<double>;
    using RealVector = Vector<double>;

    /// <summary>
    /// A bivector B = Σ_{i&lt;j} Cᵢⱼ·eᵢ∧eⱼ in a Grassmann quadratic space, whose metric is the identity. It stores the
    /// exactly skew-symmetric coefficient matrix C. Because M = I, the isometry generator L = C·M is C itself, the inner
    /// product is ⟨B₁, B₂⟩ = −½ tr(C₁·C₂) = Σ_{i&lt;j} C₁ᵢⱼ·C₂ᵢⱼ, and the norm is the Euclidean norm of the upper triangle.
    /// <para>
    /// The real Schur form of C gives mutually orthogonal canonical planes C = Σₖ wₖ·(u1ₖ·u2ₖᵀ − u2ₖ·u1ₖᵀ). They are
    /// cached and drive the exponential (one exact reflection pair, or one closed-form rotation, per plane), the
    /// projection onto the support of B, and the minimum-norm solve of C·x = y.
    /// </para>
    /// </summary>
    public sealed class GrassmannBivector
    {

        /// <summary>Scratch buffers for <see cref="IsSimpleBlade"/>: a probe vector, the first three powers of C applied to it, the expected third power, and the residual.</summary>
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
        /// Writes X − Xᵀ into <paramref name="result"/>, which is then exactly skew-symmetric with a zero diagonal. Both
        /// entries of each pair are read before either is written, so <paramref name="x"/> and <paramref name="result"/>
        /// may be the same matrix.
        /// </summary>
        /// <param name="x">The n × n input matrix.</param>
        /// <param name="result">The n × n output matrix.</param>
        /// <param name="n">The matrix dimension.</param>
        private static void AntisymmetricPartTimesTwo(RealMatrix x, RealMatrix result, int n)
        {
            if (x is DenseMatrix denseX && result is DenseMatrix denseResult)
            {
                var xv = denseX.Values;
                var rv = denseResult.Values;

                for (var j = 0; j < n; j++)
                {
                    rv[j * n + j] = 0.0;
                    for (var i = 0; i < j; i++)
                    {
                        var d = xv[j * n + i] - xv[i * n + j];
                        rv[j * n + i] = d;
                        rv[i * n + j] = -d;
                    }
                }

                return;
            }

            for (var j = 0; j < n; j++)
            {
                result[j, j] = 0.0;
                for (var i = 0; i < j; i++)
                {
                    var d = x[i, j] - x[j, i];
                    result[i, j] = d;
                    result[j, i] = -d;
                }
            }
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

        /// <summary>Adds two Grassmann bivectors coefficient by coefficient.</summary>
        /// <exception cref="ArgumentException">The operands do not share the same metric.</exception>
        public static GrassmannBivector operator +(GrassmannBivector a, GrassmannBivector b)
        {
            if (!a.BaseSpace.IsSameMetric(b.BaseSpace))
                throw new ArgumentException("Cannot add bivectors from different metric spaces.");

            return new GrassmannBivector(a.BaseSpace, a.CoefficientsMatrix + b.CoefficientsMatrix);
        }

        /// <summary>Subtracts one Grassmann bivector from another coefficient by coefficient.</summary>
        /// <exception cref="ArgumentException">The operands do not share the same metric.</exception>
        public static GrassmannBivector operator -(GrassmannBivector a, GrassmannBivector b)
        {
            if (!a.BaseSpace.IsSameMetric(b.BaseSpace))
                throw new ArgumentException("Cannot subtract bivectors from different metric spaces.");

            return new GrassmannBivector(a.BaseSpace, a.CoefficientsMatrix - b.CoefficientsMatrix);
        }

        /// <summary>Multiplies a bivector by a real scalar on the right.</summary>
        public static GrassmannBivector operator *(GrassmannBivector bivectorBase, double scalar)
        {
            return new GrassmannBivector(bivectorBase.BaseSpace, bivectorBase.CoefficientsMatrix * scalar);
        }

        /// <summary>Multiplies a bivector by a real scalar on the left.</summary>
        public static GrassmannBivector operator *(double scalar, GrassmannBivector bivectorBase)
        {
            return new GrassmannBivector(bivectorBase.BaseSpace, scalar * bivectorBase.CoefficientsMatrix);
        }

        /// <summary>Divides every coefficient of a bivector by a real scalar.</summary>
        public static GrassmannBivector operator /(GrassmannBivector bivectorBase, double scalar)
        {
            return new GrassmannBivector(bivectorBase.BaseSpace, bivectorBase.CoefficientsMatrix / scalar);
        }

        /// <summary>Cached sparse skew-symmetric form of the coefficients; null until first requested and reset on mutation.</summary>
        private SparseSkewSymmetricMatrix? _sparseCache;

        /// <summary>Cached real Schur reduction of the bivector; null until first computed and reset on mutation.</summary>
        private SparseSkewSymmetricMatrixSchurReduction.Result? _schurCache;

        /// <summary>Cached list of orthonormal canonical planes (U1, U2) with positive weights; null until first computed.</summary>
        private List<(RealVector U1, RealVector U2, double Weight)>? _canonicalPlanes;

        /// <summary>
        /// Cached canonical planes whose weight is significant relative to the largest one. Their span is the support
        /// (the range) of C; null until first computed.
        /// </summary>
        private List<(RealVector U1, RealVector U2, double Weight)>? _supportPlanes;

        /// <summary>The coefficient matrix C as a flat column-major array.</summary>
        private double[] CoefficientValues => ((DenseMatrix)CoefficientsMatrix).Values;

        /// <summary>
        /// The Grassmann-orthonormal plane decomposition of the coefficient matrix, computed on first access.
        /// </summary>
        private List<(RealVector U1, RealVector U2, double Weight)> CanonicalPlanes =>
            _canonicalPlanes ??= SkewSymmetricPlanes.Decompose(CoefficientsMatrix);

        /// <summary>
        /// The canonical planes whose weight exceeds max(n·ε, Rank)·w_max. Their span is the numerical support (range)
        /// of C, and on that span C acts as a rotation-scaling in each plane. Computed once from the cached planes.
        /// </summary>
        private List<(RealVector U1, RealVector U2, double Weight)> SupportPlanes
            => _supportPlanes ??= ComputeSupportPlanes();

        /// <summary>
        /// The isometry generator L = C·M, which for the identity metric is the coefficient matrix itself. This is the
        /// live internal matrix, not a copy; it must only be read.
        /// </summary>
        internal DenseMatrix GeneratorMatrix
            => (DenseMatrix)CoefficientsMatrix;

        /// <summary>
        /// The cached orthonormal canonical planes (u1, u2, w) of C, with C = Σ w·(u1·u2ᵀ − u2·u1ᵀ) and w &gt; 0.
        /// Shared with the space so that exp(B) can be built without recomputing the Schur form.
        /// </summary>
        internal IReadOnlyList<(RealVector U1, RealVector U2, double Weight)> CanonicalPlaneList
            => CanonicalPlanes;

        /// <summary>The quadratic space that owns this bivector and supplies its metric.</summary>
        public GrassmannSpace BaseSpace { get; }

        /// <summary>The dimension n of the base space.</summary>
        public int Dimensions => BaseSpace.Dimensions;

        /// <summary>The grade of a bivector, which is always 2.</summary>
        public int Grade => 2;

        /// <summary>The numerical tolerances of the base space.</summary>
        public NumericalLinearAlgebraTolerances Tolerances => BaseSpace.Tolerances;

        /// <summary>
        /// The coefficient matrix C, stored as a dense matrix that is exactly skew-symmetric: the diagonal is zero, and
        /// Cⱼᵢ = −Cᵢⱼ bit for bit. This is the live internal matrix, so mutating it directly bypasses the caches.
        /// </summary>
        public RealMatrix CoefficientsMatrix { get; }

        /// <summary>
        /// Creates a bivector in the given Grassmann space from a coefficient matrix. The matrix is validated (square,
        /// the space's dimension, finite, and skew-symmetric within the equivalence tolerance), then projected onto
        /// exact skew-symmetry.
        /// </summary>
        /// <param name="spaceBase">The space the bivector lives in.</param>
        /// <param name="coefficientMatrix">The coefficient matrix C.</param>
        internal GrassmannBivector(GrassmannSpace spaceBase, RealMatrix coefficientMatrix)
        {
            BaseSpace = spaceBase;
            CoefficientsMatrix = spaceBase.ValidateBivectorMatrix(coefficientMatrix).ToExactSkewDense();
        }

        /// <summary>Clears every cached value derived from the coefficients.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void InvalidateCaches()
        {
            _sparseCache = null;
            _schurCache = null;
            _canonicalPlanes = null;
            _supportPlanes = null;
        }

        /// <summary>Returns a new bivector with the given coefficients in the same space.</summary>
        /// <param name="coefficients">The coefficient matrix.</param>
        private GrassmannBivector CopyOf(RealMatrix coefficients)
            => BaseSpace.Bivector(coefficients);

        /// <summary>
        /// Enumerates the canonical planes as Grassmann subspaces. Each plane's basis is its pair of orthonormal
        /// vectors, and the subspace weight is the plane's weight.
        /// </summary>
        private IEnumerable<GrassmannSubspace> EnumerateCanonicalPlanes()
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

        /// <summary>
        /// Computes the bracket [A, B] = X − Xᵀ, with X = A·B, of two skew coefficient matrices into
        /// <paramref name="outC"/>. The generator buffer <paramref name="outL"/> receives a copy, since L = C for the
        /// identity metric.
        /// </summary>
        private void Bracket(RealMatrix aC, RealMatrix bC, RealMatrix outC, RealMatrix outL, BchWorkspace workspace)
        {
            aC.Multiply(bC, workspace.TempA);
            AntisymmetricPartTimesTwo(workspace.TempA, outC, Dimensions);
            outC.CopyTo(outL);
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

        /// <summary>Selects the significant canonical planes for <see cref="SupportPlanes"/>.</summary>
        private List<(RealVector U1, RealVector U2, double Weight)> ComputeSupportPlanes()
        {
            var planes = CanonicalPlanes;

            var maxWeight = 0.0;
            foreach (var (_, _, w) in planes)
                maxWeight = Math.Max(maxWeight, w);

            var threshold = Math.Max(Dimensions * Float64Utils.MachineEpsilon, Tolerances.Rank) * maxWeight;

            var result = new List<(RealVector U1, RealVector U2, double Weight)>(planes.Count);
            foreach (var plane in planes)
                if (plane.Weight > threshold)
                    result.Add(plane);

            return result;
        }

        /// <summary>Adds another bivector to this one in place, then clears the caches.</summary>
        /// <param name="other">The bivector to add.</param>
        /// <exception cref="ArgumentException">The two bivectors do not share the same metric.</exception>
        public void AddInPlace(GrassmannBivector other)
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
        public void SubtractInPlace(GrassmannBivector other)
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
        /// Scales the bivector in place to unit magnitude by dividing by its magnitude. The zero bivector (the only
        /// null bivector of the identity metric) is left unchanged.
        /// </summary>
        public void NormalizeInPlace()
        {
            var magnitude = Magnitude();
            if (!(magnitude > 0.0) || !double.IsFinite(magnitude))
                return;

            CoefficientsMatrix.Divide(magnitude, CoefficientsMatrix);
            InvalidateCaches();
        }

        /// <summary>
        /// Returns a normalised copy of the bivector, with magnitude one. The original is unchanged. The zero bivector is
        /// returned as an unscaled copy.
        /// </summary>
        public GrassmannBivector Normalize()
        {
            var magnitude = Magnitude();
            return magnitude > 0.0 && double.IsFinite(magnitude)
                ? BaseSpace.Bivector(CoefficientsMatrix / magnitude)
                : BaseSpace.Bivector(CoefficientsMatrix);
        }

        /// <summary>
        /// Returns the squared norm ⟨B, B⟩ = −½ tr(C²) = Σ_{i&lt;j} Cᵢⱼ². C is exactly skew with a zero diagonal, so this is
        /// half the compensated sum of squares of all entries.
        /// </summary>
        public double NormSquared()
        {
            var c = CoefficientValues;
            return 0.5 * SimilitudeAccuracy.CompensatedDot(c, c);
        }

        /// <summary>
        /// Returns the magnitude √⟨B, B⟩ = ‖C‖_F/√2, computed with the overflow- and underflow-safe norm.
        /// </summary>
        public double Magnitude()
        {
            return QuadraticSpacesUtils.SafeNorm(CoefficientValues) * QuadraticSpacesUtils.InvSqrt2;
        }

        /// <summary>
        /// Returns the blade norm of the quadratic form of the bivector, 2·⟨B,B⟩² − tr(C⁴). Its value is zero when B is a
        /// simple bivector, because a simple bivector satisfies tr(C⁴) = 2·⟨B,B⟩².
        /// </summary>
        public double QuadBladeNormSquared()
        {
            var normSq = NormSquared();
            var dim = Dimensions;

            var square = DenseMatrix.OfMatrix(CoefficientsMatrix * CoefficientsMatrix);
            var values = square.Values;

            // tr(C⁴) = Σᵢⱼ (C²)ᵢⱼ·(C²)ⱼᵢ
            var trC4 = 0.0;
            for (var j = 0; j < dim; j++)
            {
                var colOffsetJ = j * dim;
                for (var i = 0; i < dim; i++)
                    trC4 += values[colOffsetJ + i] * values[i * dim + j];
            }

            return 2.0 * normSq * normSq - trC4;
        }

        /// <summary>
        /// Returns the inner product ⟨B₁, B₂⟩ = −½ tr(C₁·C₂) = ½ Σᵢⱼ C₁ᵢⱼ·C₂ᵢⱼ (because C₂ is exactly skew), evaluated as a
        /// compensated dot product of the two coefficient arrays.
        /// </summary>
        /// <param name="other">The second bivector.</param>
        /// <exception cref="ArgumentException">The two bivectors do not share the same metric.</exception>
        public double InnerProduct(GrassmannBivector other)
        {
            ArgumentNullException.ThrowIfNull(other);

            if (!BaseSpace.IsSameMetric(other.BaseSpace))
                throw new ArgumentException("Bivectors must belong to the same metric space.");

            return 0.5 * SimilitudeAccuracy.CompensatedDot(CoefficientValues, other.CoefficientValues);
        }

        /// <summary>
        /// Returns the metric distance √⟨B₁ − B₂, B₁ − B₂⟩ between this bivector and another. For the identity metric it
        /// equals <see cref="GrassmannDistanceTo"/>.
        /// </summary>
        /// <param name="other">The bivector to compare with.</param>
        /// <exception cref="ArgumentException">The two bivectors do not share the same metric.</exception>
        public double MetricDistanceTo(GrassmannBivector other)
        {
            ArgumentNullException.ThrowIfNull(other);

            if (!BaseSpace.IsSameMetric(other.BaseSpace))
                throw new ArgumentException("Bivectors must belong to the same metric space.");

            return GrassmannDistanceTo(other);
        }

        /// <summary>
        /// Computes the Grassmann distance between the coefficient matrices over the strictly upper triangle,
        /// √(Σ_{i&lt;j} (Cᵢⱼ − Dᵢⱼ)²). The difference of two exactly skew matrices is exactly skew, so this is
        /// ‖C − D‖_F/√2, evaluated with the overflow-safe norm.
        /// </summary>
        /// <param name="other">The bivector to compare with.</param>
        /// <exception cref="ArgumentException">The two bivectors have different dimensions.</exception>
        public double GrassmannDistanceTo(GrassmannBivector other)
        {
            ArgumentNullException.ThrowIfNull(other);

            if (other.Dimensions != Dimensions)
                throw new ArgumentException("Bivectors must have the same dimensions.");

            var a = CoefficientValues;
            var b = other.CoefficientValues;
            var difference = new double[a.Length];
            for (var i = 0; i < a.Length; i++)
                difference[i] = a[i] - b[i];

            return QuadraticSpacesUtils.SafeNorm(difference) * QuadraticSpacesUtils.InvSqrt2;
        }

        /// <summary>
        /// Returns the distance from this bivector to another. It is equivalent to <see cref="GrassmannDistanceTo"/>.
        /// </summary>
        /// <param name="b2">The bivector to compare with.</param>
        public double GetDistanceTo(GrassmannBivector b2)
            => GrassmannDistanceTo(b2);

        /// <summary>Returns a copy of the isometry generator L = C.</summary>
        public RealMatrix GetIsometryGeneratorMatrix()
            => CoefficientsMatrix.Clone();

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

            // The coefficients are stored densely: read the upper triangle directly from the column-major storage.
            var vals = CoefficientValues;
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

            if (useCache)
                _sparseCache = result;

            return result;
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
        /// Computes the determinant of the coefficient matrix as a log-sign pair, using the space's zero tolerance.
        /// </summary>
        public DeterminantData Determinant()
        {
            return CoefficientsMatrix.GetSquareMatrixDeterminantData(Tolerances.Zero);
        }

        /// <summary>
        /// Computes the Pfaffian of the coefficient matrix by skew-symmetric Gaussian elimination with partial pivoting.
        /// The computation takes O(n³) operations and accumulates the result in log-sign form to avoid overflow.
        /// Returns <see cref="DeterminantData.Zero"/> for odd dimensions.
        /// </summary>
        public DeterminantData Pfaffian()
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
        /// Returns the 2-form ω = M·C·M with both indices lowered. For the identity metric this is a copy of C, which is
        /// already exactly skew-symmetric.
        /// </summary>
        public RealMatrix Get2FormMatrix()
            => CoefficientsMatrix.Clone();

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

        /// <summary>Enumerates the coordinate blades Cᵢⱼ·eᵢ∧eⱼ for i &lt; j, in lexicographic order. Each basis is [eᵢ, eⱼ], which is always orthonormal.</summary>
        public IEnumerable<GrassmannSubspace> GetCanonicalSubspaces()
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

        /// <summary>Returns the canonical planes as commuting subspaces.</summary>
        public IEnumerable<GrassmannSubspace> GetCommutingSubspaces()
            => EnumerateCanonicalPlanes();

        /// <summary>Returns the canonical planes as invariant subspaces.</summary>
        public IEnumerable<GrassmannSubspace> GetInvariantSubspaces()
            => EnumerateCanonicalPlanes();

        /// <summary>Returns the canonical planes as blades.</summary>
        public IEnumerable<GrassmannSubspace> DecomposeToBlades()
            => EnumerateCanonicalPlanes();

        /// <summary>
        /// Returns the rotor R = exp(B) as a similitude. Each cached canonical plane contributes one exact pair of
        /// reflections, so no matrix exponential and no isometry factorisation is needed.
        /// </summary>
        public GrassmannSimilitude Exp()
            => BaseSpace.SimilitudeFromSkewPlanes(CanonicalPlanes, 1.0);

        /// <summary>
        /// Returns the orthogonal matrix exp(C), built in closed form from the cached canonical planes as
        /// I + Σₖ [sin wₖ·(u1ₖ·u2ₖᵀ − u2ₖ·u1ₖᵀ) − 2·sin²(wₖ/2)·(u1ₖ·u1ₖᵀ + u2ₖ·u2ₖᵀ)].
        /// </summary>
        public RealMatrix ExpAsMatrix()
            => GrassmannSpace.ExpMatrixFromSkewPlanes(CanonicalPlanes, Dimensions);

        /// <summary>
        /// Cayley transform R = (I + L)⁻¹(I − L) of the isometry generator L. The result is an isometry, but it is not
        /// exp(L). An eigenvalue iθ of L maps to e^(−2i·arctan θ), so R ≈ exp(−2L) for small L. This is the opposite
        /// orientation and twice the angle of <see cref="Exp"/>, which should be used for the library's rotor convention.
        /// Throws when −1 is an eigenvalue of L.
        /// </summary>
        /// <exception cref="InvalidOperationException">I + L is numerically singular.</exception>
        public RealMatrix GetCayleyTransformRotor()
        {
            var matrixL = CoefficientsMatrix;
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

        /// <summary>
        /// Spherical-linear-style interpolation between this bivector and another, at parameter t ∈ [0, 1]. The method
        /// forms the relative rotor R₀ᵀR₁ (the inverse of an orthogonal matrix is its transpose), scales its logarithm by
        /// t, and composes it back onto R₀ to give log(R₀·(R₀ᵀR₁)^t). If that step fails, it falls back to the BCH formula.
        /// </summary>
        /// <param name="other">The target bivector.</param>
        /// <param name="t">The interpolation parameter. Values at or below 0 return this bivector, and values at or above 1 return <paramref name="other"/>.</param>
        /// <param name="workspace">Optional scratch buffers for the BCH fallback.</param>
        /// <exception cref="ArgumentException">The two bivectors do not share the same metric.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The parameter t is not finite.</exception>
        public GrassmannBivector Slerp(GrassmannBivector other, double t, BchWorkspace? workspace = null)
        {
            ArgumentNullException.ThrowIfNull(other);

            if (!BaseSpace.IsSameMetric(other.BaseSpace))
                throw new ArgumentException("Bivectors must belong to the same metric space.");

            if (!double.IsFinite(t))
                throw new ArgumentOutOfRangeException(nameof(t), "Interpolation parameter must be finite.");

            // The endpoints are returned as copies.
            if (t <= 0.0) return CopyOf(CoefficientsMatrix);
            if (t >= 1.0) return CopyOf(other.CoefficientsMatrix);

            // Primary path: work with the rotors R₀ = exp(B) and R₁ = exp(other).
            try
            {
                var r0 = ExpAsMatrix();
                var r1 = other.ExpAsMatrix();

                // Relative rotor R₀ᵀR₁, taken as a generator and scaled by t.
                var relativeL = BaseSpace.BivectorMatrixFromRotorMatrix(r0.TransposeThisAndMultiply(r1));
                relativeL.Multiply(t, relativeL);

                // Interpolated rotor R₀·exp(t·log(R₀ᵀR₁)), converted back to a bivector.
                ArgumentNullException.ThrowIfNull(relativeL);

                if (relativeL.RowCount != BaseSpace.Dimensions || relativeL.ColumnCount != BaseSpace.Dimensions)
                    throw new ArgumentException("Generator must be square and match the space dimensions.", nameof(relativeL));
                var step = (RealMatrix)GrassmannSpace.ExpMatrixFromSkewPlanes(SkewSymmetricPlanes.Decompose(relativeL), BaseSpace.Dimensions);
                var resultL = BaseSpace.BivectorMatrixFromRotorMatrix(r0 * step);
                var result = BaseSpace.Bivector(resultL);

                if (double.IsFinite(QuadraticSpacesUtils.MaxAbs(result.CoefficientValues)))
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

            // Fallback path: with Z = log(e^(−X)·e^Y) computed by BCH, the interpolant is log(e^X·e^(tZ)).
            workspace ??= new BchWorkspace(Dimensions);

            var negated = BaseSpace.Bivector(CoefficientsMatrix * -1.0);
            var z = negated.BchCombinator(other, workspace);
            z.ScaleInPlace(t);

            return BchCombinator(z, workspace);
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
            var matrixA = DenseMatrix.OfMatrix(CoefficientsMatrix);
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
            var l = GeneratorMatrix;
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
                throw new ArgumentException("Result vector dimensions must match the space dimensions.");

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
        /// Returns the commutator [B, B₂] = C₁·C₂ − C₂·C₁. For skew-symmetric C₁ and C₂, C₂·C₁ = (C₁·C₂)ᵀ, so with
        /// X = C₁·C₂ the commutator is X − Xᵀ: one matrix product, and the result is exactly skew-symmetric.
        /// </summary>
        /// <param name="b2">The second bivector.</param>
        /// <exception cref="ArgumentException">The two bivectors do not share the same metric.</exception>
        public GrassmannBivector Commutator(GrassmannBivector b2)
        {
            ArgumentNullException.ThrowIfNull(b2);

            if (!BaseSpace.IsSameMetric(b2.BaseSpace))
                throw new ArgumentException("Bivectors must belong to the same metric space.");

            var product = CoefficientsMatrix * b2.CoefficientsMatrix;
            var result = new DenseMatrix(Dimensions, Dimensions);
            AntisymmetricPartTimesTwo(product, result, Dimensions);

            return BaseSpace.Bivector(result);
        }

        /// <summary>
        /// Writes the commutator [B, B₂] = X − Xᵀ, with X = C₁·C₂, into a caller-supplied buffer. The product is formed in
        /// <paramref name="tempBuffer"/>; the two buffers may be the same instance.
        /// </summary>
        /// <param name="b2">The second bivector.</param>
        /// <param name="resultBuffer">The output matrix.</param>
        /// <param name="tempBuffer">Scratch matrix of the same size.</param>
        public void Commutator(GrassmannBivector b2, RealMatrix resultBuffer, RealMatrix tempBuffer)
        {
            ArgumentNullException.ThrowIfNull(b2);

            CoefficientsMatrix.Multiply(b2.CoefficientsMatrix, tempBuffer);
            AntisymmetricPartTimesTwo(tempBuffer, resultBuffer, Dimensions);
        }

        /// <summary>Returns the adjoint action ad_B(target) = [B, target], which is the commutator.</summary>
        /// <param name="target">The bivector acted upon.</param>
        public GrassmannBivector AdjointAction(GrassmannBivector target)
        {
            return Commutator(target);
        }

        /// <summary>
        /// Returns the Killing form of the Lie algebra of bivectors, K(B₁, B₂) = −2(n − 2)·⟨B₁, B₂⟩. The form is zero when n ≤ 2.
        /// </summary>
        /// <param name="other">The second bivector.</param>
        public double KillingForm(GrassmannBivector other)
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
        public GrassmannBivector BchCombinator(GrassmannBivector y, BchWorkspace? workspace = null)
        {
            ArgumentNullException.ThrowIfNull(y);

            if (!BaseSpace.IsSameMetric(y.BaseSpace))
                throw new ArgumentException("Bivectors must belong to the same metric space.");

            var n = Dimensions;
            if (workspace is null || workspace.XY_C.RowCount != n)
                workspace = new BchWorkspace(n);

            var xC = CoefficientsMatrix;
            var yC = y.CoefficientsMatrix;

            // Build the nested brackets [X,Y], [X,[X,Y]], [Y,[X,Y]] and [Y,[X,[X,Y]]] in the workspace.
            Bracket(xC, yC, workspace.XY_C, workspace.XY_L, workspace);
            Bracket(xC, workspace.XY_C, workspace.X_XY_C, workspace.X_XY_L, workspace);
            Bracket(yC, workspace.XY_C, workspace.Y_XY_C, workspace.Y_XY_L, workspace);
            Bracket(yC, workspace.X_XY_C, workspace.Y_X_XY_C, workspace.Y_X_XY_L, workspace);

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

            return BaseSpace.Bivector(zC);
        }

        /// <summary>
        /// Returns the bivector mapped by a matrix M as M·C·Mᵀ, projected onto exact skew-symmetry. This is the action of a
        /// linear map on the bivector, with C transformed as a 2-tensor.
        /// </summary>
        /// <param name="matrixM">The mapping matrix.</param>
        public GrassmannBivector MapUsing(RealMatrix matrixM)
        {
            var dim = Dimensions;

            var temp = DenseMatrix.Build.Dense(dim, dim);
            matrixM.Multiply(CoefficientsMatrix, temp);

            var mappedMatrix = DenseMatrix.Build.Dense(dim, dim);
            temp.TransposeAndMultiply(matrixM, mappedMatrix);

            mappedMatrix.EnforceSkewSymmetryInPlace();
            return BaseSpace.Bivector(mappedMatrix);
        }

        /// <summary>Returns the bivector mapped by a similitude, using the similitude's similarity matrix.</summary>
        /// <param name="similitude">The similitude.</param>
        public GrassmannBivector MapUsing(GrassmannSimilitude similitude)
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
        public void MapUsing(GrassmannSimilitude similitude, RealMatrix resultBuffer, RealMatrix tempBuffer)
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
        public GrassmannBivector ReflectInHyperplane(RealVector normalVector)
        {
            ArgumentNullException.ThrowIfNull(normalVector);

            if (normalVector.Count != Dimensions)
                throw new ArgumentException("Normal vector dimension must match the space dimension.", nameof(normalVector));

            return BaseSpace.Similitude(normalVector.ToColumnMatrix(), 1.0).MapBivector(this);
        }

        /// <summary>
        /// Returns the bivector reflected through a subspace, computed as R·C·Rᵀ with R = 2P − I, where P = Q·Qᵀ is the
        /// orthogonal projector onto the subspace and Q its orthonormal basis. The result is C + (X − Xᵀ) with
        /// X = Q·(2V − 2Q·V₃)ᵀ, V = C·Q and V₃ = Qᵀ·V, which keeps it exactly skew-symmetric. When the subspace has
        /// dimension 0 or n, the reflection is ∓I and the bivector is copied unchanged.
        /// </summary>
        /// <param name="subspace">The subspace to reflect through.</param>
        /// <exception cref="ArgumentException">The subspace belongs to a different metric space.</exception>
        public GrassmannBivector ReflectInSubspace(GrassmannSubspace subspace)
        {
            ArgumentNullException.ThrowIfNull(subspace);

            if (!BaseSpace.IsSameMetric(subspace.BaseGrassmannSpace))
                throw new ArgumentException("Subspace must belong to the same metric space.", nameof(subspace));

            var n = Dimensions;
            var k = subspace.SubspaceDimensions;

            // The reflection through the zero-dimensional or whole space is ∓I, which leaves C unchanged.
            if (k == 0 || k == n)
                return CopyOf(CoefficientsMatrix);

            var q = subspace.BasisMatrix;

            // Compute V = C·Q, V₃ = Qᵀ·V, and then Y = 2V − 2Q·V₃.
            var v = CoefficientsMatrix * q;
            var v3 = q.TransposeThisAndMultiply(v);

            var y = v.Multiply(2.0);
            y.Subtract((q * v3).Multiply(2.0), y);

            // X = Q·Yᵀ. The correction C + (X − Xᵀ) is then added to C.
            var x = DenseMatrix.OfMatrix(q.TransposeAndMultiply(y));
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

            return BaseSpace.Bivector(result);
        }

        /// <summary>
        /// Applies the isometry generator L to a vector, computing y = L·v. The result is written into <paramref name="result"/>,
        /// which is allocated when null.
        /// </summary>
        /// <param name="vector">The input vector v.</param>
        /// <param name="result">Optional output buffer.</param>
        /// <exception cref="ArgumentException">A dimension does not match the space.</exception>
        public RealVector ApplyMatrix(RealVector vector, RealVector? result = null)
        {
            ArgumentNullException.ThrowIfNull(vector);

            var n = Dimensions;
            if (vector.Count != n)
                throw new ArgumentException("Vector dimensions must match the space dimensions.", nameof(vector));

            result ??= new DenseVector(n);
            if (result.Count != n)
                throw new ArgumentException("Result vector dimensions must match the space dimensions.", nameof(result));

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
        public void ApplyMatrix(ReadOnlySpan<double> input, Span<double> output)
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
        public RealVector LeftContractionWithVector(RealVector vector, RealVector? result = null)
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
        public RealVector RightContractionWithVector(RealVector vector, RealVector? result = null)
            => ApplyMatrix(vector, result);

        /// <summary>
        /// Projects a vector orthogonally onto the support of the bivector: P·v = Σₖ [(u1ₖ·v)·u1ₖ + (u2ₖ·v)·u2ₖ] over the
        /// support planes. For a simple blade this equals −C²·v/⟨B,B⟩. The cost per vector is O(n·p) for p planes.
        /// </summary>
        /// <param name="vector">The input vector v.</param>
        /// <param name="workspace">Ignored; retained for compatibility.</param>
        /// <exception cref="ArgumentException">The vector's dimension does not match the space.</exception>
        public RealVector ProjectVector(RealVector vector, ProjectionWorkspace? workspace = null)
        {
            ArgumentNullException.ThrowIfNull(vector);

            var n = Dimensions;
            if (vector.Count != n)
                throw new ArgumentException("Vector dimensions must match the space dimensions.", nameof(vector));

            var x = QuadraticSpacesUtils.ValuesOf(vector);
            var result = new DenseVector(n);
            var r = result.Values;

            foreach (var (u1, u2, _) in SupportPlanes)
            {
                var a = QuadraticSpacesUtils.ValuesOf(u1);
                var b = QuadraticSpacesUtils.ValuesOf(u2);
                var ca = QuadraticSpacesUtils.Dot(a, x);
                var cb = QuadraticSpacesUtils.Dot(b, x);

                for (var i = 0; i < n; i++)
                    r[i] += ca * a[i] + cb * b[i];
            }

            return result;
        }

        /// <summary>
        /// Returns the component of a vector orthogonal to the support of the bivector, computed as v − P(v), where P is the projection.
        /// </summary>
        /// <param name="vector">The input vector.</param>
        /// <param name="workspace">Optional scratch buffers.</param>
        public RealVector RejectionOfVector(RealVector vector, ProjectionWorkspace? workspace = null)
        {
            return vector - ProjectVector(vector, workspace);
        }

        /// <summary>
        /// Solves C·x = y for x in the support of C, returning the minimum-norm least-squares solution C⁺·y. In each
        /// support plane, C·u1 = −w·u2 and C·u2 = w·u1, so x = Σₖ [(u1ₖ·y)·u2ₖ − (u2ₖ·y)·u1ₖ] / wₖ. Components of y
        /// outside the support are ignored. For a simple blade this equals −C·y/⟨B,B⟩.
        /// </summary>
        /// <param name="y">The right-hand side.</param>
        /// <param name="result">Optional output buffer; it may be the same instance as <paramref name="y"/>.</param>
        /// <exception cref="ArgumentException">A dimension does not match the space.</exception>
        public RealVector SolveSupport(RealVector y, RealVector? result = null)
        {
            ArgumentNullException.ThrowIfNull(y);

            var n = Dimensions;
            if (y.Count != n)
                throw new ArgumentException("Vector dimensions must match the space dimensions.", nameof(y));

            result ??= new DenseVector(n);
            if (result.Count != n)
                throw new ArgumentException("Result dimensions must match the space dimensions.", nameof(result));

            var yValues = QuadraticSpacesUtils.ValuesOf(y);
            var solution = new double[n];

            foreach (var (u1, u2, w) in SupportPlanes)
            {
                var a = QuadraticSpacesUtils.ValuesOf(u1);
                var b = QuadraticSpacesUtils.ValuesOf(u2);
                var ca = QuadraticSpacesUtils.Dot(a, yValues) / w;
                var cb = QuadraticSpacesUtils.Dot(b, yValues) / w;

                for (var i = 0; i < n; i++)
                    solution[i] += ca * b[i] - cb * a[i];
            }

            // The solution is accumulated separately, so writing into an aliased result is safe.
            for (var i = 0; i < n; i++)
                result[i] = solution[i];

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
