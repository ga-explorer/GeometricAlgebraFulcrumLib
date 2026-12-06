using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes
{
    using RealMatrix = Matrix<double>;

    /// <summary>
    /// A similitude in a Euclidean quadratic space, where the metric is the identity. Its reflections are the ordinary
    /// Householder reflections Rᵣ = I − 2·nᵣ·nᵣᵀ/‖nᵣ‖², and its operations are inherited from
    /// <see cref="QuadraticSimilitude{TSpace,TSubspace,TBivector,TSimilitude}"/>.
    /// </summary>
    public class EuclideanSimilitude :
        QuadraticSimilitude<EuclideanQuadraticSpace, EuclideanSubspace, EuclideanBivector, EuclideanSimilitude>
    {
        /// <summary>Returns the product of two Euclidean similitudes, left · right, by composing their reflections and scales.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static EuclideanSimilitude operator *(EuclideanSimilitude left, EuclideanSimilitude right)
        {
            return left.Compose(right);
        }

        /// <summary>Returns left · right⁻¹, the quotient of two Euclidean similitudes.</summary>
        /// <exception cref="DivideByZeroException">The right operand has a zero scale and is not invertible.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static EuclideanSimilitude operator /(EuclideanSimilitude left, EuclideanSimilitude right)
        {
            return left.Compose(right.GetInverse());
        }

        /// <summary>
        /// Creates a Euclidean similitude from a matrix of normals and a scale. Only the space creates these objects, so the
        /// constructor is internal.
        /// </summary>
        /// <param name="spaceBase">The Euclidean space that owns the similitude.</param>
        /// <param name="normalVectors">The reflection normals, one per column.</param>
        /// <param name="scalingFactor">The scale s.</param>
        internal EuclideanSimilitude(EuclideanQuadraticSpace spaceBase, RealMatrix normalVectors, double scalingFactor)
            : base(spaceBase, normalVectors, scalingFactor)
        {
        }

        /// <summary>
        /// Returns the principal rotation angle θ of the isometry part, in [0, π]. The angle is computed from the skew and
        /// symmetric parts of the matrix, using atan2, for dimensions up to three. The angle has no cancellation for small
        /// values, and it avoids the O(√ε) error of the acos-of-trace formula near 0 and π. For larger dimensions the angle
        /// is the largest rotation rate in the logarithm.
        /// </summary>
        /// <returns>
        /// The angle in radians. The result is NaN when the number of reflections is odd, since an odd product is not a
        /// rotation. It is 0 for dimension 0 or 1.
        /// </returns>
        public double GetPrimaryRotationAngle()
        {
            // An odd number of reflections has determinant −1, so it is not a rotation and has no rotation angle.
            if (Count % 2 != 0) return double.NaN;

            var dim = SpaceDimensions;

            // In dimension 0 or 1 there is no nontrivial rotation.
            if (dim <= 1)
                return 0.0;

            if (dim <= 3)
            {
                var r = GetIsometryMatrix();

                // In dimension 2, R = [[c, −s], [s, c]], so sin θ and cos θ are read from the skew and symmetric parts.
                // The result is the absolute value, which lies in [0, π].
                if (dim == 2)
                    return Math.Abs(Math.Atan2(0.5 * (r[1, 0] - r[0, 1]), 0.5 * (r[0, 0] + r[1, 1])));

                // In dimension 3, the skew part of R is sin θ times the unit axis, and the trace is 1 + 2 cos θ.
                // The sine is half the norm of the skew vector (sx, sy, sz), which is nonnegative.
                var sx = r[2, 1] - r[1, 2];
                var sy = r[0, 2] - r[2, 0];
                var sz = r[1, 0] - r[0, 1];
                var sin = 0.5 * Math.Sqrt(sx * sx + sy * sy + sz * sz);
                var cos = 0.5 * (r[0, 0] + r[1, 1] + r[2, 2] - 1.0);

                return Math.Atan2(sin, cos);
            }

            // In dimension four or more, the angle is the largest singular value of the logarithm, which is the
            // largest rotation rate among the planes. If the logarithm does not exist, the angle is taken to be π.
            try
            {
                var b = GetLogarithmMatrix();
                return b.Svd(false).S[0];
            }
            catch (InvalidOperationException)
            {
                return Math.PI;
            }
            catch (ArgumentException)
            {
                return Math.PI;
            }
        }
    }
}
