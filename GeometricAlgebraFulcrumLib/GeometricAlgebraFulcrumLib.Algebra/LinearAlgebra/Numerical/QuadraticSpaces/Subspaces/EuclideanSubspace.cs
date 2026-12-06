using System.Numerics;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces
{
    using RealMatrix = Matrix<double>;
    using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

    /// <summary>
    /// A subspace (blade) of a Euclidean quadratic space, whose metric is the identity matrix I. The blade is
    /// stored as a basis matrix B ∈ ℝⁿˣᵏ whose columns b₁,…,bₖ span the subspace, together with a real weight w,
    /// so the represented multivector is w·(b₁ ∧ b₂ ∧ ⋯ ∧ bₖ). Inherits the weight, basis and GA operations
    /// from QuadraticSubspace. All metric-independent algorithms are delegated to the GrassmannSubspace object
    /// (<see cref="QuadraticSubspaceBase.BaseGrassmannSubspace"/>) held inside this instance, and to the static factories
    /// of <see cref="GrassmannSubspace"/> on the <see cref="QuadraticSpaceBase.BaseGrassmannSpace"/> of the base space.
    /// </summary>
    public sealed class EuclideanSubspace :
        QuadraticSubspace<EuclideanQuadraticSpace, EuclideanSubspace, EuclideanBivector, EuclideanSimilitude>
    {
        /// <summary>
        /// Wraps a Grassmann subspace as a Euclidean subspace of the given space. The Grassmann basis is already
        /// orthonormal and its weight already carries the orthonormalization volume, so the wrap is trusted and
        /// performs no further work.
        /// </summary>
        /// <param name="quadraticSpaceBase">The Euclidean space the subspace lives in.</param>
        /// <param name="grassmannSubspace">The Grassmann subspace holding the basis and the weight.</param>
        private static EuclideanSubspace FromGrassmannSubspace(EuclideanQuadraticSpace quadraticSpaceBase, GrassmannSubspace grassmannSubspace)
        {
            return new EuclideanSubspace(
                quadraticSpaceBase,
                grassmannSubspace.BasisMatrix,
                grassmannSubspace.Weight,
                assumeOrthonormal: true
            );
        }

        /// <summary>
        /// Creates a subspace from a matrix whose columns are the basis vectors. The construction and
        /// orthonormalization of the blade are performed by the Grassmann factory, and the result is wrapped
        /// as a Euclidean subspace.
        /// </summary>
        /// <param name="quadraticSpaceBase">The Euclidean space the subspace lives in.</param>
        /// <param name="basisVectors">The basis matrix B; its row count must equal the space dimension.</param>
        /// <param name="weight">The scalar weight w multiplying the blade.</param>
        /// <param name="assumeOrthonormal">When true, the caller guarantees the columns are orthonormal, so no orthogonalization is needed.</param>
        public static EuclideanSubspace FromColumnVectors(EuclideanQuadraticSpace quadraticSpaceBase, RealMatrix basisVectors, double weight = 1.0, bool assumeOrthonormal = false)
        {
            var grassmannSubspace = GrassmannSubspace.FromColumnVectors(
                quadraticSpaceBase.BaseGrassmannSpace,
                basisVectors,
                weight,
                assumeOrthonormal
            );

            return FromGrassmannSubspace(quadraticSpaceBase, grassmannSubspace);
        }

        /// <summary>
        /// Creates a subspace spanned by a sequence of vectors, which become the columns of the basis matrix in
        /// order. The construction and orthonormalization of the blade are performed by the Grassmann factory,
        /// and the result is wrapped as a Euclidean subspace.
        /// </summary>
        /// <param name="quadraticSpaceBase">The Euclidean space the subspace lives in.</param>
        /// <param name="vectors">The spanning vectors; each must have length equal to the space dimension.</param>
        /// <param name="weight">The scalar weight w multiplying the blade.</param>
        /// <param name="assumeOrthonormal">When true, the vectors are assumed to be orthonormal already.</param>
        public static EuclideanSubspace FromVectors(EuclideanQuadraticSpace quadraticSpaceBase, IEnumerable<RealVector> vectors, double weight = 1.0, bool assumeOrthonormal = false)
        {
            var grassmannSubspace = GrassmannSubspace.FromVectors(
                quadraticSpaceBase.BaseGrassmannSpace,
                vectors,
                weight,
                assumeOrthonormal
            );

            return FromGrassmannSubspace(quadraticSpaceBase, grassmannSubspace);
        }

        /// <summary>
        /// Fits a best-fit k-dimensional linear subspace to a point cloud by principal component analysis.
        /// The PCA algorithm is metric independent and is delegated to the Grassmann implementation on the
        /// Grassmannian of the space; the resulting blade is wrapped as a Euclidean subspace.
        /// </summary>
        /// <param name="quadraticSpaceBase">The Euclidean space the points live in.</param>
        /// <param name="points">The data points, each of length equal to the space dimension.</param>
        /// <param name="subspaceDimension">The requested dimension d of the fitted subspace; must be non-negative.</param>
        /// <param name="weight">The scalar weight w multiplying the resulting blade.</param>
        /// <returns>A subspace of dimension min(r, d) whose basis is orthonormal.</returns>
        public static EuclideanSubspace FromPoints(EuclideanQuadraticSpace quadraticSpaceBase, IEnumerable<RealVector> points, int subspaceDimension, double weight = 1.0)
        {
            var grassmannSubspace = GrassmannSubspace.FromPoints(
                quadraticSpaceBase.BaseGrassmannSpace,
                points,
                subspaceDimension,
                weight
            );

            return FromGrassmannSubspace(quadraticSpaceBase, grassmannSubspace);
        }

        /// <summary>
        /// Computes the invariant (generalized) eigenspaces of a linear map A on the Euclidean space. Each eigenvalue λ
        /// is mapped to the subspace where (A − λI)ᵏ vanishes, returned as a dictionary keyed by complex eigenvalue.
        /// The eigenspace decomposition is metric independent and is delegated to the Grassmann implementation on the
        /// Grassmannian of the space; each resulting blade is wrapped as a Euclidean subspace.
        /// </summary>
        /// <param name="quadraticSpaceBase">The Euclidean space on which the map acts.</param>
        /// <param name="linearMap">The matrix A representing the linear map.</param>
        public static Dictionary<Complex, EuclideanSubspace> GetInvariantEigenspaces(EuclideanQuadraticSpace quadraticSpaceBase, RealMatrix linearMap)
        {
            var eigenspaces = GrassmannSubspace.GetInvariantEigenspaces(
                quadraticSpaceBase.BaseGrassmannSpace,
                linearMap
            );

            return eigenspaces.ToDictionary(
                pair => pair.Key,
                pair => FromGrassmannSubspace(quadraticSpaceBase, pair.Value)
            );
        }

        /// <summary>Unary plus: returns the subspace unchanged.</summary>
        public static EuclideanSubspace operator +(EuclideanSubspace subspaceBase) => subspaceBase;

        /// <summary>Unary minus: returns the subspace with its weight negated.</summary>
        public static EuclideanSubspace operator -(EuclideanSubspace subspaceBase) => subspaceBase.Negative();

        /// <summary>Adds a real scalar to a scalar-grade subspace (see AddScalarSubspace).</summary>
        public static EuclideanSubspace operator +(EuclideanSubspace subspace1, double subspace2) => subspace1.AddScalarSubspace(subspace2);

        /// <summary>Adds a real scalar to a scalar-grade subspace; the scalar is on the left.</summary>
        public static EuclideanSubspace operator +(double subspace1, EuclideanSubspace subspace2) => subspace2.AddScalarSubspace(subspace1);

        /// <summary>Adds a vector to a vector-grade subspace (see AddVectorSubspace).</summary>
        public static EuclideanSubspace operator +(EuclideanSubspace subspace1, RealVector subspace2) => subspace1.AddVectorSubspace(subspace2);

        /// <summary>Adds a vector to a vector-grade subspace; the vector is on the left.</summary>
        public static EuclideanSubspace operator +(RealVector subspace1, EuclideanSubspace subspace2) => subspace2.AddVectorSubspace(subspace1);

        /// <summary>Adds two subspaces of the same grade (see AddSubspace).</summary>
        public static EuclideanSubspace operator +(EuclideanSubspace subspace1, EuclideanSubspace subspace2) => subspace1.AddSubspace(subspace2);

        /// <summary>Subtracts a real scalar from a scalar-grade subspace.</summary>
        public static EuclideanSubspace operator -(EuclideanSubspace subspace1, double subspace2) => subspace1.SubtractScalarSubspace(subspace2);

        /// <summary>Computes scalar minus subspace, obtained as (−subspace) + scalar.</summary>
        public static EuclideanSubspace operator -(double subspace1, EuclideanSubspace subspace2) => subspace2.Negative().AddScalarSubspace(subspace1);

        /// <summary>Subtracts a vector from a vector-grade subspace.</summary>
        public static EuclideanSubspace operator -(EuclideanSubspace subspace1, RealVector subspace2) => subspace1.SubtractVectorSubspace(subspace2);

        /// <summary>Computes vector minus subspace, obtained as (−subspace) + vector.</summary>
        public static EuclideanSubspace operator -(RealVector subspace1, EuclideanSubspace subspace2) => subspace2.Negative().AddVectorSubspace(subspace1);

        /// <summary>Subtracts one subspace from another of the same grade.</summary>
        public static EuclideanSubspace operator -(EuclideanSubspace subspace1, EuclideanSubspace subspace2) => subspace1.SubtractSubspace(subspace2);

        /// <summary>Scales the weight of the subspace by a real scalar, with the scalar on the left.</summary>
        public static EuclideanSubspace operator *(double scalar, EuclideanSubspace subspaceBase) => subspaceBase.Times(scalar);

        /// <summary>Scales the weight of the subspace by a real scalar, with the scalar on the right.</summary>
        public static EuclideanSubspace operator *(EuclideanSubspace subspaceBase, double scalar) => subspaceBase.Times(scalar);

        /// <summary>Divides the weight of the subspace by a real scalar.</summary>
        public static EuclideanSubspace operator /(EuclideanSubspace subspaceBase, double scalar) => subspaceBase.Divide(scalar);

        /// <summary>
        /// Internal constructor that forwards the basis, weight and orthonormality flag to the base class, which
        /// builds the internal Grassmann subspace object holding the basis and the weight.
        /// </summary>
        internal EuclideanSubspace(EuclideanQuadraticSpace quadraticSpaceBase, RealMatrix basisVectors, double weight, bool assumeOrthonormal)
            : base(quadraticSpaceBase, basisVectors, weight, assumeOrthonormal) { }

        /// <summary>
        /// Returns the columns of the basis matrix one at a time, as vectors in ℝⁿ. Delegated to the
        /// Grassmann subspace object held inside this instance.
        /// </summary>
        public IEnumerable<RealVector> GetBasisVectors() => BaseGrassmannSubspace.GetBasisVectors();

        /// <summary>
        /// Rotates this subspace's basis so that it is aligned with the target subspace, using the optimal
        /// orthogonal rotation R that maps the reflected basis onto the target basis. The new basis is R·B and the
        /// weight of the reflected subspace is kept. The alignment algorithm is metric independent and is delegated
        /// to the Grassmann subspace objects held inside the operands; the resulting blade is wrapped as a Euclidean
        /// subspace of the base space.
        /// </summary>
        /// <param name="reflectedSubspaceBase">The subspace whose basis is rotated.</param>
        /// <param name="target">The subspace to align with.</param>
        public EuclideanSubspace AlignTo(EuclideanSubspace reflectedSubspaceBase, EuclideanSubspace target)
        {
            var alignedSubspace = BaseGrassmannSubspace.AlignTo(
                reflectedSubspaceBase.BaseGrassmannSubspace,
                target.BaseGrassmannSubspace
            );

            return FromGrassmannSubspace(BaseSpace, alignedSubspace);
        }

        /// <summary>
        /// Returns the orthogonal matrix R that best rotates this subspace onto subspace2, judged at the level of
        /// the subspaces themselves (independent of the choice of basis). The computation is metric independent and
        /// is delegated to the Grassmann subspace objects held inside the operands.
        /// </summary>
        /// <param name="subspace2">The subspace to rotate towards.</param>
        /// <param name="weights">Optional per-direction weights; null means uniform weighting.</param>
        public RealMatrix GetOptimalSubspaceRotationMatrix(EuclideanSubspace subspace2, double[] weights = null!)
        {
            return BaseGrassmannSubspace.GetOptimalSubspaceRotationMatrix(subspace2.BaseGrassmannSubspace, weights);
        }

        /// <summary>
        /// Returns the orthogonal matrix R that best rotates this subspace's basis frame onto the basis frame of
        /// subspace2. Unlike GetOptimalSubspaceRotationMatrix, this is sensitive to the individual basis vectors.
        /// The computation is metric independent and is delegated to the Grassmann subspace objects held inside
        /// the operands.
        /// </summary>
        /// <param name="subspace2">The subspace whose basis frame is the target.</param>
        /// <param name="weights">Optional per-vector weights; null means uniform weighting.</param>
        public RealMatrix GetOptimalBasisRotationMatrix(EuclideanSubspace subspace2, double[] weights = null!)
        {
            return BaseGrassmannSubspace.GetOptimalBasisRotationMatrix(subspace2.BaseGrassmannSubspace, weights);
        }

        /// <summary>
        /// Returns the smallest principal angle θ₁ between this subspace and subspace2, the angle of the closest
        /// pair of directions. Principal angles come from the singular values of the cross-Gram matrix, and the
        /// sine-based computation keeps very small angles accurate. Returns π/2 if either subspace has dimension zero.
        /// The computation is metric independent and is delegated to the Grassmann subspace objects held inside
        /// the operands.
        /// </summary>
        /// <param name="subspace2">The other subspace.</param>
        public double GetMinPrincipalAngle(EuclideanSubspace subspace2)
        {
            return BaseGrassmannSubspace.GetMinPrincipalAngle(subspace2.BaseGrassmannSubspace);
        }

        /// <summary>
        /// Returns the largest principal angle θₘ between this subspace and subspace2, the angle of the most
        /// distant pair of directions. Returns π/2 if either subspace has dimension zero. The computation is
        /// metric independent and is delegated to the Grassmann subspace objects held inside the operands.
        /// </summary>
        /// <param name="subspace2">The other subspace.</param>
        public double GetMaxPrincipalAngle(EuclideanSubspace subspace2)
        {
            return BaseGrassmannSubspace.GetMaxPrincipalAngle(subspace2.BaseGrassmannSubspace);
        }
    }
}
