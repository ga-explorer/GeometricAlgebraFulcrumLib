using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes
{
    using RealMatrix = Matrix<double>;

    /// <summary>
    /// A similitude in a canonical quadratic space, whose metric is diagonal with entries ±1 or 0. Its reflections and
    /// all operations are inherited from <see cref="QuadraticSimilitude{TSpace,TSubspace,TBivector,TSimilitude}"/>, which
    /// takes the metric into account. This class adds only the typed operators and the internal constructor.
    /// </summary>
    public class CanonicalSimilitude :
        QuadraticSimilitude<CanonicalQuadraticSpace, CanonicalSubspace, CanonicalBivector, CanonicalSimilitude>
    {
        /// <summary>Returns the product of two canonical similitudes, left · right, by composing their reflections and scales.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static CanonicalSimilitude operator *(CanonicalSimilitude left, CanonicalSimilitude right)
        {
            return left.Compose(right);
        }

        /// <summary>Returns left · right⁻¹, the quotient of two canonical similitudes.</summary>
        /// <exception cref="DivideByZeroException">The right operand has a zero scale and is not invertible.</exception>
        public static CanonicalSimilitude operator /(CanonicalSimilitude left, CanonicalSimilitude right)
        {
            return left.Compose(right.GetInverse());
        }

        /// <summary>
        /// Creates a canonical similitude from a matrix of normals and a scale. Only the space creates these objects, so the
        /// constructor is internal.
        /// </summary>
        /// <param name="spaceBase">The canonical space that owns the similitude.</param>
        /// <param name="normalVectors">The reflection normals, one per column.</param>
        /// <param name="scalingFactor">The scale s.</param>
        internal CanonicalSimilitude(CanonicalQuadraticSpace spaceBase, RealMatrix normalVectors, double scalingFactor)
            : base(spaceBase, normalVectors, scalingFactor)
        {
        }
    }
}
