using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes
{
    using RealMatrix = Matrix<double>;

    /// <summary>
    /// A similitude in a Witt quadratic space, whose metric is degenerate. Its reflections are defined only for normals
    /// that are non-null with respect to the degenerate metric, and all operations are inherited from
    /// <see cref="QuadraticSimilitude{TSpace,TSubspace,TBivector,TSimilitude}"/>. This class adds only the typed operators
    /// and the internal constructor.
    /// </summary>
    public class WittSimilitude :
        QuadraticSimilitude<WittQuadraticSpace, WittSubspace, WittBivector, WittSimilitude>
    {
        /// <summary>Returns the product of two Witt similitudes, left · right, by composing their reflections and scales.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static WittSimilitude operator *(WittSimilitude left, WittSimilitude right) => left.Compose(right);

        /// <summary>Returns left · right⁻¹, the quotient of two Witt similitudes.</summary>
        /// <exception cref="DivideByZeroException">The right operand has a zero scale and is not invertible.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static WittSimilitude operator /(WittSimilitude left, WittSimilitude right) => left.Compose(right.GetInverse());

        /// <summary>
        /// Creates a Witt similitude from a matrix of normals and a scale. Only the space creates these objects, so the
        /// constructor is internal.
        /// </summary>
        /// <param name="spaceBase">The Witt space that owns the similitude.</param>
        /// <param name="normalVectors">The reflection normals, one per column.</param>
        /// <param name="scalingFactor">The scale s.</param>
        internal WittSimilitude(WittQuadraticSpace spaceBase, RealMatrix normalVectors, double scalingFactor)
            : base(spaceBase, normalVectors, scalingFactor)
        {
        }
    }
}
