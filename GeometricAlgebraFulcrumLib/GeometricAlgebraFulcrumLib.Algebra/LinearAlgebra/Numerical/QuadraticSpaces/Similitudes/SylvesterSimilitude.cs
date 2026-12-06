using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra;


namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes
{
    using RealMatrix = Matrix<double>;

    /// <summary>
    /// A similitude in a Sylvester quadratic space, which is nondegenerate and indefinite. Its reflections are taken with
    /// respect to the indefinite metric, and all operations are inherited from
    /// <see cref="QuadraticSimilitude{TSpace,TSubspace,TBivector,TSimilitude}"/>. This class adds only the typed operators
    /// and the internal constructor.
    /// </summary>
    public class SylvesterSimilitude :
        QuadraticSimilitude<SylvesterQuadraticSpace, SylvesterSubspace, SylvesterBivector, SylvesterSimilitude>
    {
        /// <summary>Returns the product of two Sylvester similitudes, left · right, by composing their reflections and scales.</summary>
        public static SylvesterSimilitude operator *(SylvesterSimilitude left, SylvesterSimilitude right)
        {
            return left.Compose(right);
        }

        /// <summary>Returns left · right⁻¹, the quotient of two Sylvester similitudes.</summary>
        /// <exception cref="DivideByZeroException">The right operand has a zero scale and is not invertible.</exception>
        public static SylvesterSimilitude operator /(SylvesterSimilitude left, SylvesterSimilitude right)
        {
            return left.Compose(right.GetInverse());
        }

        /// <summary>
        /// Creates a Sylvester similitude from a matrix of normals and a scale. Only the space creates these objects, so the
        /// constructor is internal.
        /// </summary>
        /// <param name="spaceBase">The Sylvester space that owns the similitude.</param>
        /// <param name="normalVectors">The reflection normals, one per column.</param>
        /// <param name="scalingFactor">The scale s.</param>
        internal SylvesterSimilitude(SylvesterQuadraticSpace spaceBase, RealMatrix normalVectors, double scalingFactor)
            : base(spaceBase, normalVectors, scalingFactor)
        {
        }
    }
}
