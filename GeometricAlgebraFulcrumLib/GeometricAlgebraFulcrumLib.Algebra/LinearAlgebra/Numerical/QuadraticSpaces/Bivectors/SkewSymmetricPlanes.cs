using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors
{
    using RealMatrix = Matrix<double>;
    using RealVector = Vector<double>;

    /// <summary>
    /// Real decomposition of a skew-symmetric matrix into a sum of weighted simple planes. Shared by the
    /// canonical bivector code (definite metrics and its fallback path) and by the Euclidean bivector code.
    /// </summary>
    internal static class SkewSymmetricPlanes
    {

        /// <summary>The IEEE 754 double-precision machine epsilon, 2⁻⁵².</summary>
        private const double MachineEpsilon = 2.220446049250313e-16;

        /// <summary>
        /// Decomposes a real skew-symmetric m×m matrix K as K = Σₖ wₖ (u1ₖ·u2ₖᵀ − u2ₖ·u1ₖᵀ), with weights wₖ &gt; 0
        /// and orthonormal vectors u1ₖ, u2ₖ. When <paramref name="frame"/> (an n×m matrix with orthonormal columns)
        /// is supplied, the planes of frame·K·frameᵀ are returned instead, expressed in the n-dimensional space.
        /// All thresholds are relative to ‖K‖_F, so the result is invariant under scaling of K.
        /// </summary>
        public static List<(RealVector U1, RealVector U2, double Weight)> Decompose(RealMatrix skew, RealMatrix? frame = null)
        {
            var m = skew.RowCount;
            var planes = new List<(RealVector U1, RealVector U2, double Weight)>(Math.Max(1, m / 2));

            if (m < 2)
                return planes;

            // Work on an exactly skew copy so that round-off asymmetry in the input does not leak into the Schur form.
            var k = DenseMatrix.OfMatrix(skew);
            k.EnforceSkewSymmetryInPlace();

            var scale = k.FrobeniusNorm();
            if (!double.IsFinite(scale))
                throw new ArgumentException("Matrix contains NaN or infinity.", nameof(skew));

            if (scale == 0.0)
                return planes;

            // A 2×2 subdiagonal entry at or below this threshold is treated as zero, i.e. the block is decoupled.
            var blockTolerance = 64.0 * MachineEpsilon * scale;

            RealMatrix q;
            RealMatrix t;

            // For a 2×2 matrix the Schur form is the matrix itself; otherwise compute the real Schur form K = Q·T·Qᵀ.
            if (m == 2)
            {
                q = DenseMatrix.CreateIdentity(2);
                t = k;
            }
            else
            {
                var schur = k.RealSchur(MachineEpsilon * scale);
                if (!schur.Success)
                    throw new InvalidOperationException("Real Schur decomposition of the bivector failed.");

                q = schur.SchurVectors;
                t = schur.QuasiTriangularMatrix;
            }

            // Scan the quasi-triangular factor. Each 2×2 diagonal block that carries a nonzero subdiagonal entry
            // corresponds to one plane spanned by two consecutive Schur vectors; all other 1×1 blocks contribute nothing.
            var i = 0;
            while (i < m)
            {
                if (i + 1 < m && Math.Abs(t[i + 1, i]) > blockTolerance)
                {
                    // For a skew block [[0, b], [−b, 0]] the average of the off-diagonal entries gives the plane weight b.
                    var weight = 0.5 * (t[i, i + 1] - t[i + 1, i]);

                    RealVector u1 = q.Column(i);
                    RealVector u2 = q.Column(i + 1);

                    // Map the planes from the Schur basis into the ambient space when a frame is supplied.
                    if (frame is not null)
                    {
                        u1 = frame * u1;
                        u2 = frame * u2;
                    }

                    // Enforce a positive weight by swapping the two vectors, which flips the sign of the wedge.
                    if (weight < 0.0)
                    {
                        (u1, u2) = (u2, u1);
                        weight = -weight;
                    }

                    if (weight > blockTolerance)
                        planes.Add((u1, u2, weight));

                    i += 2;
                }
                else
                {
                    i++;
                }
            }

            return planes;
        }

    }
}
