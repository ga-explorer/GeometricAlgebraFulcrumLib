using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces
{
    using RealMatrix = Matrix<double>;
    using RealVector = Vector<double>;

    /// <summary>
    /// A subspace (blade) of a Witt quadratic space, a real space whose metric is expressed in a Witt basis and
    /// can contain null (isotropic) directions. The blade is stored as a basis matrix B whose columns span it,
    /// together with a weight w, so the multivector is w·(b₁ ∧ ⋯ ∧ bₖ). Inherits the weight, basis and GA
    /// operations from QuadraticSubspace.
    /// </summary>
    public sealed class WittSubspace :
        QuadraticSubspace<WittQuadraticSpace, WittSubspace, WittBivector, WittSimilitude>
    {
        /// <summary>
        /// Creates a subspace from a matrix whose columns are the basis vectors.
        /// </summary>
        /// <param name="spaceBase">The Witt space the subspace lives in.</param>
        /// <param name="basisVectors">The basis matrix B; its row count must equal the space dimension.</param>
        /// <param name="weight">The scalar weight w multiplying the blade.</param>
        /// <param name="assumeOrthonormal">When true, the caller guarantees the columns are already orthonormal.</param>
        public static WittSubspace FromColumnVectors(WittQuadraticSpace spaceBase, RealMatrix basisVectors, double weight = 1.0, bool assumeOrthonormal = false)
        {
            return new WittSubspace(spaceBase, basisVectors, weight, assumeOrthonormal);
        }

        /// <summary>
        /// Creates a subspace spanned by a sequence of vectors, which become the columns of the basis matrix in order.
        /// </summary>
        /// <param name="spaceBase">The Witt space the subspace lives in.</param>
        /// <param name="vectors">The spanning vectors; each must have length equal to the space dimension.</param>
        /// <param name="weight">The scalar weight w multiplying the blade.</param>
        /// <param name="assumeOrthonormal">When true, the vectors are assumed to be orthonormal already.</param>
        public static WittSubspace FromVectors(WittQuadraticSpace spaceBase, IEnumerable<RealVector> vectors, double weight = 1.0, bool assumeOrthonormal = false)
        {
            var matrix = DenseMatrix.Build.DenseOfColumnVectors(vectors);
            return new WittSubspace(spaceBase, matrix, weight, assumeOrthonormal);
        }

        
        /// <summary>Unary plus: returns the subspace unchanged.</summary>
        public static WittSubspace operator +(WittSubspace subspaceBase) => subspaceBase;

        /// <summary>Unary minus: returns the subspace with its weight negated.</summary>
        public static WittSubspace operator -(WittSubspace subspaceBase) => subspaceBase.Negative();

        /// <summary>Adds a real scalar to a scalar-grade subspace (see AddScalarSubspace).</summary>
        public static WittSubspace operator +(WittSubspace subspace1, double subspace2) => subspace1.AddScalarSubspace(subspace2);

        /// <summary>Adds a real scalar to a scalar-grade subspace; the scalar is on the left.</summary>
        public static WittSubspace operator +(double subspace1, WittSubspace subspace2) => subspace2.AddScalarSubspace(subspace1);

        /// <summary>Adds a vector to a vector-grade subspace (see AddVectorSubspace).</summary>
        public static WittSubspace operator +(WittSubspace subspace1, RealVector subspace2) => subspace1.AddVectorSubspace(subspace2);

        /// <summary>Adds a vector to a vector-grade subspace; the vector is on the left.</summary>
        public static WittSubspace operator +(RealVector subspace1, WittSubspace subspace2) => subspace2.AddVectorSubspace(subspace1);

        /// <summary>Adds two subspaces of the same grade (see AddSubspace).</summary>
        public static WittSubspace operator +(WittSubspace subspace1, WittSubspace subspace2) => subspace1.AddSubspace(subspace2);

        /// <summary>Subtracts a real scalar from a scalar-grade subspace.</summary>
        public static WittSubspace operator -(WittSubspace subspace1, double subspace2) => subspace1.SubtractScalarSubspace(subspace2);

        /// <summary>Computes scalar minus subspace, obtained as (−subspace) + scalar.</summary>
        public static WittSubspace operator -(double subspace1, WittSubspace subspace2) => subspace2.Negative().AddScalarSubspace(subspace1);

        /// <summary>Subtracts a vector from a vector-grade subspace.</summary>
        public static WittSubspace operator -(WittSubspace subspace1, RealVector subspace2) => subspace1.SubtractVectorSubspace(subspace2);

        /// <summary>Computes vector minus subspace, obtained as (−subspace) + vector.</summary>
        public static WittSubspace operator -(RealVector subspace1, WittSubspace subspace2) => subspace2.Negative().AddVectorSubspace(subspace1);

        /// <summary>Subtracts one subspace from another of the same grade.</summary>
        public static WittSubspace operator -(WittSubspace subspace1, WittSubspace subspace2) => subspace1.SubtractSubspace(subspace2);

        /// <summary>Scales the weight of the subspace by a real scalar, with the scalar on the left.</summary>
        public static WittSubspace operator *(double scalar, WittSubspace subspaceBase) => subspaceBase.Times(scalar);

        /// <summary>Scales the weight of the subspace by a real scalar, with the scalar on the right.</summary>
        public static WittSubspace operator *(WittSubspace subspaceBase, double scalar) => subspaceBase.Times(scalar);

        /// <summary>Divides the weight of the subspace by a real scalar.</summary>
        public static WittSubspace operator /(WittSubspace subspaceBase, double scalar) => subspaceBase.Divide(scalar);

        
        /// <summary>
        /// Internal constructor that forwards the space, basis, weight and orthonormality flag to the base class.
        /// </summary>
        internal WittSubspace(WittQuadraticSpace quadraticSpaceBase, RealMatrix basisVectors, double weight, bool assumeOrthonormal)
            : base(quadraticSpaceBase, basisVectors, weight, assumeOrthonormal) { }
    }

}
