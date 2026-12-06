using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra.Factorization;
using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Orthogonal
{
    using RealDenseMatrix = MathNet.Numerics.LinearAlgebra.Double.DenseMatrix;
    using RealMatrix = Matrix<double>;
    using RealVector = Vector<double>;

    /// <summary>
    /// Utility methods for orthogonal matrices and rotations: validation of sets of
    /// rotation planes (pairwise orthogonality of the plane bases), application of
    /// plane rotations to vectors and column matrices, interpolation of rotation
    /// matrices and rotation-plane lists along geodesics, the principal-branch matrix
    /// logarithm of skew-symmetric matrices, the optimal Euclidean frame rotation and
    /// isometry from two orthonormal frames (weighted orthogonal Procrustes via the
    /// SVD of the cross-covariance matrix), Givens-rotation factorization of an
    /// orthogonal matrix into rotations plus a diagonal signature, conversion between
    /// rotation matrices and lists of rotation planes, the minimal (geodesic) subspace
    /// rotation mapping span(U) onto span(V) via principal vectors and principal
    /// angles, column orthonormalization via thin QR, and a near-skew-symmetry test.
    /// </summary>
    public static class OrthogonalUtils
    {
        /// <summary>
        /// Validates a set of rotation planes: each plane must be individually valid
        /// and the bases of any two distinct planes must be pairwise orthogonal, so
        /// that the planes act on mutually orthogonal 2-dimensional subspaces and the
        /// combined rotation decomposes exactly.
        /// </summary>
        /// <param name="planeRotations">The set of rotation planes to validate.</param>
        /// <returns>True if every plane is valid and all plane bases are mutually orthogonal; otherwise false.</returns>
        public static bool IsValid(this IEnumerable<RotationPlane> planeRotations)
        {
            var prList = planeRotations.ToArray();

            for (var i = 0; i < prList.Length; i++)
            {
                var r = prList[i];

                if (!r.IsValid()) return false;

                // Each basis vector of plane r must be orthogonal to both bases of every other plane s
                for (var j = i + 1; j < prList.Length; j++)
                {
                    var s = prList[j];

                    if (!r.BasisA.IsOrthogonalTo(s.BasisA)) return false;
                    if (!r.BasisA.IsOrthogonalTo(s.BasisB)) return false;
                    if (!r.BasisB.IsOrthogonalTo(s.BasisA)) return false;
                    if (!r.BasisB.IsOrthogonalTo(s.BasisB)) return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Validates a set of rotation planes using the weaker per-plane minimal check
        /// (<see cref="RotationPlane.IsValidMinimal"/>): each plane must satisfy the
        /// minimal validity conditions and the bases of any two distinct planes must
        /// still be pairwise orthogonal, ensuring mutually orthogonal rotation planes.
        /// </summary>
        /// <param name="planeRotations">The set of rotation planes to validate.</param>
        /// <returns>True if every plane is minimally valid and all plane bases are mutually orthogonal; otherwise false.</returns>
        public static bool IsValidMinimal(this IEnumerable<RotationPlane> planeRotations)
        {
            var prList = planeRotations.ToArray();

            for (var i = 0; i < prList.Length; i++)
            {
                var r = prList[i];

                if (!r.IsValidMinimal()) return false;

                // Pairwise orthogonality of all plane bases across distinct planes
                for (var j = i + 1; j < prList.Length; j++)
                {
                    var s = prList[j];

                    if (!r.BasisA.IsOrthogonalTo(s.BasisA)) return false;
                    if (!r.BasisA.IsOrthogonalTo(s.BasisB)) return false;
                    if (!r.BasisB.IsOrthogonalTo(s.BasisA)) return false;
                    if (!r.BasisB.IsOrthogonalTo(s.BasisB)) return false;
                }
            }

            return true;
        }


        /// <summary>
        /// Applies a sequence of plane rotations to a vector: the planes are folded left
        /// to right, so the result is pₘ(⋯p₂(p₁(v))⋯) where pᵢ is the i-th rotation plane.
        /// </summary>
        /// <param name="rotationPlanes">The rotation planes to apply, in order.</param>
        /// <param name="vector">The vector to rotate.</param>
        /// <returns>The vector after applying every plane rotation in sequence.</returns>
        public static RealVector Rotate(this IEnumerable<RotationPlane> rotationPlanes, RealVector vector)
        {
            return rotationPlanes.Aggregate(
                vector,
                (current, plane) => plane.Rotate(current)
            );
        }

        /// <summary>
        /// Applies a sequence of plane rotations to every column of a matrix: each plane
        /// rotation is applied to the column vectors, folding the planes left to right.
        /// </summary>
        /// <param name="rotationPlanes">The rotation planes to apply, in order.</param>
        /// <param name="columnVectors">Matrix whose columns are the vectors to rotate.</param>
        /// <returns>The column matrix after applying every plane rotation in sequence.</returns>
        public static RealMatrix RotateColumns(this IEnumerable<RotationPlane> rotationPlanes, RealMatrix columnVectors)
        {
            return rotationPlanes.Aggregate(
                columnVectors,
                (current, plane) => plane.RotateColumns(current)
            );
        }


        /// <summary>
        /// Interpolates a rotation matrix along its geodesic: computes R(t) = exp(t·log R)
        /// by taking the matrix logarithm, decomposing it into rotation planes, scaling
        /// each plane angle θₚ to t·θₚ, and rebuilding the matrix. The plane bases are
        /// kept fixed, so this is the shortest-path (geodesic) interpolation on SO(n).
        /// </summary>
        /// <param name="rotationMatrix">A proper rotation matrix (det = +1, orthogonal).</param>
        /// <param name="t">Interpolation parameter, must lie in [0, 1].</param>
        /// <returns>R(0) = I and R(1) = <paramref name="rotationMatrix"/>; for 0 &lt; t &lt; 1 the rotation along the geodesic.</returns>
        public static RealMatrix RotationMatrixInterpolate(this RealMatrix rotationMatrix, double t)
        {
            if (t.IsNaN() || t < 0.0 || t > 1.0)
                throw new ArgumentOutOfRangeException(nameof(t));

            if (t.IsZero())
                return RealMatrix.Build.DenseIdentity(rotationMatrix.RowCount);

            if (t.IsOne())
                return rotationMatrix.Clone();

            // R(t) = exp(t·log R): decompose log R into planes and scale each angle by t
            return rotationMatrix
                .RotationMatrixLog()
                .RotationMatrixLogToPlanes()
                .Select(p => p.InterpolateAngle(t))
                .RotationPlanesToMatrix(rotationMatrix.RowCount);
        }

        /// <summary>
        /// Interpolates a list of rotation planes at parameter t: each returned plane has
        /// the same basis vectors as the input plane but a scaled angle t·θ, so the plane
        /// bases stay fixed while each plane rotates by t·θ.
        /// </summary>
        /// <param name="planeRotations">The rotation planes to interpolate.</param>
        /// <param name="t">Interpolation parameter, must lie in [0, 1].</param>
        /// <returns>New rotation planes with angles t·θₚ and unchanged bases.</returns>
        public static IEnumerable<RotationPlane> RotationPlanesInterpolate(this IEnumerable<RotationPlane> planeRotations, double t)
        {
            if (t.IsNaN() || t is < 0 or > 1)
                throw new ArgumentOutOfRangeException(nameof(t));

            return planeRotations.Select(
                r => RotationPlane.FromRadians(
                    r.BasisA,
                    r.BasisB,
                    t * r.Angle.RadiansValue
                )
            );
        }


        /// <summary>
        /// Computes the principal-branch matrix logarithm of a skew-symmetric matrix:
        /// the round trip exp followed by log maps the spectrum back onto the principal
        /// branch, so every plane angle lands in (−π, π] instead of the branch returned
        /// by a direct logarithm.
        /// </summary>
        /// <param name="matrix">A skew-symmetric matrix (Aᵀ = −A).</param>
        /// <returns>The principal-branch skew-symmetric logarithm of exp(<paramref name="matrix"/>).</returns>
        public static RealMatrix GetPrincipalBranchRotationMatrixLog(this RealMatrix matrix)
        {
            Debug.Assert(matrix.IsSkewSymmetric());

            // log(exp(A)) with A skew-symmetric yields the principal branch of the logarithm
            return matrix.RotationMatrixLogExp().RotationMatrixLog();
        }

        /// <summary>
        /// Computes the optimal proper rotation R (det R = +1) mapping one orthonormal
        /// frame onto another: builds the weighted cross-covariance C = ∑ᵢ wᵢ·vᵢuᵢᵀ from
        /// the frame columns uᵢ, vᵢ and solves the weighted orthogonal Procrustes problem
        /// via the SVD C = W·Σ·Zᵀ, returning R = W·Zᵀ. If det(R) &lt; 0 the last column of W
        /// is negated so det(R) = +1. A small regularization ε is added to the diagonal
        /// of C (ε = ‖C‖F·DefaultTolerance) so that a zero or rank-deficient
        /// cross-covariance still yields a well-defined SVD.
        /// </summary>
        /// <param name="frameU">First orthonormal frame; its columns are the uᵢ.</param>
        /// <param name="frameV">Second orthonormal frame; its columns are the vᵢ.</param>
        /// <param name="weights">Optional per-column weights wᵢ ≥ 0; null or omitted means wᵢ = 1.</param>
        /// <returns>The proper rotation R minimizing ∑ᵢ wᵢ·‖R·uᵢ − vᵢ‖².</returns>
        public static RealMatrix GetOptimalEuclideanFrameRotationMatrix(this RealMatrix frameU, RealMatrix frameV, double[] weights = null!)
        {
            var n = frameU.RowCount;
            var m = frameU.ColumnCount;

            // Weighted cross-covariance C = ∑ᵢ wᵢ·vᵢuᵢᵀ
            var crossCovariance =
                RealMatrix.Build.Dense(n, n);

            for (var i = 0; i < m; i++)
            {
                var w = (weights != null) ? weights[i] : 1.0;

                crossCovariance.Rank1Update(w, frameV.Column(i), frameU.Column(i));
            }

            // Diagonal regularization ε ∝ ‖C‖F keeps the SVD well-defined for C ≈ 0
            var matrixScale = crossCovariance.FrobeniusNorm();

            if (matrixScale < 1e-16) matrixScale = 1.0;

            var epsilon = matrixScale * Float64Utils.DefaultTolerance;

            for (var i = 0; i < n; i++)
                crossCovariance[i, i] += epsilon;

            // Orthogonal Procrustes solution R = W·Zᵀ from the SVD C = W·Σ·Zᵀ
            var svd = crossCovariance.Svd();
            var matrixW = svd.U;
            var matrixZt = svd.VT;

            var rotationMatrix = matrixW * matrixZt;
            var det = rotationMatrix.Determinant();

            // Reflection correction: flip the last column of W so det(R) = +1
            if (det < 0)
            {
                var lastColIndex = n - 1;

                var col = matrixW.Column(lastColIndex);
                matrixW.SetColumn(lastColIndex, col * -1.0);

                rotationMatrix = matrixW * matrixZt;
            }

            return rotationMatrix;
        }

        /// <summary>
        /// Computes the optimal Euclidean isometry (orthogonal matrix, possibly improper,
        /// det = ±1) mapping one orthonormal frame onto another: builds the weighted
        /// cross-covariance C = ∑ᵢ wᵢ·vᵢuᵀ from the frame columns uᵢ, vᵢ, regularizes its
        /// diagonal with ε = ‖C‖F·DefaultTolerance, and returns W·Zᵀ from the SVD
        /// C = W·Σ·Zᵀ. Unlike the rotation variant, no det &lt; 0 correction is applied, so
        /// reflections are kept when they fit the frames better.
        /// </summary>
        /// <param name="frameU">First orthonormal frame; its columns are the uᵢ.</param>
        /// <param name="frameV">Second orthonormal frame; its columns are the vᵢ.</param>
        /// <param name="weights">Optional per-column weights wᵢ ≥ 0; null or omitted means wᵢ = 1.</param>
        /// <returns>The orthogonal matrix W·Zᵀ minimizing ∑ᵢ wᵢ·‖R·uᵢ − vᵢ‖², with det = ±1.</returns>
        public static RealMatrix GetOptimalEuclideanFrameIsometryMatrix(this RealMatrix frameU, RealMatrix frameV, double[] weights = null!)
        {
            var n = frameU.RowCount;
            var m = frameU.ColumnCount;

            // Weighted cross-covariance C = ∑ᵢ wᵢ·vᵢuᵢᵀ
            var crossCovariance = RealMatrix.Build.Dense(n, n);

            for (var i = 0; i < m; i++)
            {
                var w = (weights != null) ? weights[i] : 1.0;
                crossCovariance.Rank1Update(w, frameV.Column(i), frameU.Column(i));
            }

            // Diagonal regularization ε ∝ ‖C‖F keeps the SVD well-defined for C ≈ 0
            var matrixScale = crossCovariance.FrobeniusNorm();
            if (matrixScale < 1e-16) matrixScale = 1.0;

            var epsilon = matrixScale * Float64Utils.DefaultTolerance;

            for (var i = 0; i < n; i++)
                crossCovariance[i, i] += epsilon;

            // Isometry solution W·Zᵀ from the SVD C = W·Σ·Zᵀ; reflections are allowed
            var svd = crossCovariance.Svd();
            var matrixW = svd.U;
            var matrixZt = svd.VT;

            return matrixW * matrixZt;
        }


        /// <summary>
        /// Decomposes a skew-symmetric matrix into its principal-branch rotation planes:
        /// takes the principal-branch logarithm and splits it into mutually orthogonal
        /// planes with angles in (−π, π].
        /// </summary>
        /// <param name="matrix">A skew-symmetric matrix (Aᵀ = −A).</param>
        /// <returns>The list of principal-branch rotation planes of the matrix.</returns>
        public static IReadOnlyList<RotationPlane> GetPrincipalBranchRotationPlanes(this RealMatrix matrix)
        {
            Debug.Assert(matrix.IsSkewSymmetric());

            return matrix.RotationMatrixLogExp().RotationMatrixLog().RotationMatrixLogToPlanes();
        }

        /// <summary>
        /// Computes the optimal proper rotation mapping one orthonormal frame onto
        /// another (weighted orthogonal Procrustes, see
        /// <see cref="GetOptimalEuclideanFrameRotationMatrix"/>) and returns it as a
        /// list of mutually orthogonal rotation planes.
        /// </summary>
        /// <param name="frameU">First orthonormal frame; its columns are the uᵢ.</param>
        /// <param name="frameV">Second orthonormal frame; its columns are the vᵢ.</param>
        /// <param name="weights">Optional per-column weights wᵢ ≥ 0; null or omitted means wᵢ = 1.</param>
        /// <returns>The rotation planes of the optimal frame rotation.</returns>
        public static IReadOnlyList<RotationPlane> GetOptimalEuclideanFramePlaneRotations(this RealMatrix frameU, RealMatrix frameV, double[] weights = null!)
        {
            return frameU
                .GetOptimalEuclideanFrameRotationMatrix(frameV, weights)
                .RotationMatrixToPlanes();
        }

        /// <summary>
        /// Computes the minimal (geodesic) rotation mapping span(frameU) onto
        /// span(frameV) (see <see cref="GetOptimalEuclideanSubspaceRotationMatrix"/>)
        /// and returns it as a list of mutually orthogonal rotation planes.
        /// </summary>
        /// <param name="frameU">Frame spanning the source subspace; must have full column rank.</param>
        /// <param name="frameV">Frame spanning the target subspace; must have full column rank.</param>
        /// <param name="weights">Kept for source compatibility; ignored by the subspace method.</param>
        /// <returns>The rotation planes of the minimal subspace rotation.</returns>
        public static IReadOnlyList<RotationPlane> GetOptimalEuclideanSubspacePlaneRotations(this RealMatrix frameU, RealMatrix frameV, double[] weights = null!)
        {
            return frameU
                .GetOptimalEuclideanSubspaceRotationMatrix(frameV, weights)
                .RotationMatrixToPlanes();
        }


        /// <summary>
        /// Factorizes an orthogonal matrix Q into a product of Givens rotations and a
        /// diagonal signature: left-multiplies Q by Givens rotations G(i−1, i, c, s) that
        /// zero the sub-diagonal entries one column at a time, reducing Q to a diagonal
        /// matrix S = diag(±1, …, ±1). The collected rotations satisfy
        /// Q = G₁⁻¹·G₂⁻¹⋯Gₚ⁻¹·S with p ≤ n(n−1)/2 rotations.
        /// </summary>
        /// <param name="matrix">An orthogonal matrix (QᵀQ = I) of order n.</param>
        /// <returns>The list of Givens rotations and the diagonal signature entries (+1 or −1) of the factorization.</returns>
        public static (List<GivensRotation> Rotations, double[] DiagonalSignature) FactorizeOrthogonalMatrix(this RealMatrix matrix)
        {
            var n = matrix.RowCount;

            // Work directly on the column-major dense storage for speed
            var denseQ = matrix as RealDenseMatrix ?? RealDenseMatrix.OfMatrix(matrix);
            var qValues = ((RealDenseMatrix)denseQ.Clone()).Values;
            var rotations = new List<GivensRotation>(n * (n - 1) / 2);

            for (var j = 0; j < n - 1; j++)
            {
                // Sweep rows i = n−1 … j+1 so each Givens rotation only re-introduces
                // zeros above the entry it creates in column j
                for (var i = n - 1; i > j; i--)
                {
                    var a = qValues[j * n + (i - 1)];
                    var b = qValues[j * n + i];

                    if (Math.Abs(b) <= 1e-15)
                        continue;

                    // Givens coefficients with r = √(a² + b²): s·a + c·b = 0 zeroes b
                    var r = Hypot(a, b);
                    var c = a / r;
                    var s = -b / r;

                    // Apply G to rows i−1 and i across all remaining columns
                    for (var k = j; k < n; k++)
                    {
                        int colOffset = k * n;
                        int idx1 = colOffset + (i - 1);
                        int idx2 = colOffset + i;

                        var q1 = qValues[idx1];
                        var q2 = qValues[idx2];

                        qValues[idx1] = c * q1 - s * q2;
                        qValues[idx2] = s * q1 + c * q2;
                    }

                    rotations.Add(new GivensRotation(i - 1, i, c, s));
                }
            }

            // The reduced matrix is diagonal with entries ±1; record the signature
            var signature = new double[n];
            for (var i = 0; i < n; i++)
                signature[i] = qValues[i * n + i] < 0 ? -1.0 : 1.0;

            return (rotations, signature);

            // Overflow-safe √(a² + b²): factors out max(|a|, |b|) before squaring
            static double Hypot(double a, double b)
            {
                a = Math.Abs(a);
                b = Math.Abs(b);

                if (a > b)
                {
                    var t = b / a;
                    return a * Math.Sqrt(1.0 + t * t);
                }

                if (b > 0.0)
                {
                    var t = a / b;
                    return b * Math.Sqrt(1.0 + t * t);
                }

                return 0.0;
            }
        }


        /// <summary>
        /// Decomposes a proper rotation matrix into a list of mutually orthogonal
        /// rotation planes: computes the skew-symmetric matrix logarithm
        /// L = log R (with angles in the principal branch) and splits L into
        /// independent 2-dimensional planes, each contributing a rotation by θₚ in
        /// the plane span{u₁ₚ, u₂ₚ}.
        /// </summary>
        /// <param name="rotationMatrix">A proper rotation matrix (orthogonal, det = +1).</param>
        /// <returns>The list of minimal rotation planes of the matrix; empty for R = I.</returns>
        public static IReadOnlyList<RotationPlane> RotationMatrixToPlanes(this RealMatrix rotationMatrix)
        {
            Debug.Assert(rotationMatrix.IsProperRotation());

            var log = rotationMatrix.LogOfOrthogonal(Float64Utils.DefaultTolerance);

            // Each skew-symmetric eigen-plane (u₁, u₂, θ) becomes a minimal rotation plane
            var planes = new List<RotationPlane>();
            foreach (var (u1, u2, theta) in SkewSymmetricPlanes.Decompose(log))
                planes.Add(RotationPlane.MinimalFromRadians(u2, u1, theta));

            return planes;
        }

        /// <summary>
        /// Decomposes a (near) skew-symmetric matrix logarithm into a list of mutually
        /// orthogonal rotation planes: splits the matrix into independent 2-dimensional
        /// planes, each contributing a rotation by θₚ in the plane span{u₁ₚ, u₂ₚ}.
        /// </summary>
        /// <param name="rotationMatrixLog">A near-skew-symmetric matrix logarithm.</param>
        /// <returns>The list of rotation planes of the logarithm; empty for the zero matrix.</returns>
        public static IReadOnlyList<RotationPlane> RotationMatrixLogToPlanes(this RealMatrix rotationMatrixLog)
        {
            Debug.Assert(IsNearSkewSymmetric(rotationMatrixLog));

            // Each skew-symmetric eigen-plane (u₁, u₂, θ) becomes a rotation plane
            var planes = new List<RotationPlane>();
            foreach (var (u1, u2, theta) in SkewSymmetricPlanes.Decompose(rotationMatrixLog))
                planes.Add(RotationPlane.FromRadians(u2, u1, theta));

            return planes;
        }

        /// <summary>
        /// Computes the skew-symmetric matrix logarithm L = log R of a proper rotation
        /// matrix R, with the small asymmetric residue of the numerical logarithm
        /// explicitly removed so that Lᵀ = −L holds exactly.
        /// </summary>
        /// <param name="rotationMatrix">A proper rotation matrix (orthogonal, det = +1).</param>
        /// <returns>The exactly skew-symmetric logarithm of the rotation.</returns>
        public static RealMatrix RotationMatrixLog(this RealMatrix rotationMatrix)
        {
            Debug.Assert(rotationMatrix.IsProperRotation());

            var log = rotationMatrix.LogOfOrthogonal(Float64Utils.DefaultTolerance);
            log.EnforceSkewSymmetryInPlace();

            return log;
        }

        /// <summary>
        /// Computes the rotation matrix exp(L) from a (near) skew-symmetric matrix
        /// logarithm L; the result is a proper rotation (orthogonal, det = +1).
        /// </summary>
        /// <param name="rotationMatrixLog">A near-skew-symmetric matrix logarithm.</param>
        /// <returns>The orthogonal matrix exponential exp(<paramref name="rotationMatrixLog"/>).</returns>
        public static RealMatrix RotationMatrixLogExp(this RealMatrix rotationMatrixLog)
        {
            Debug.Assert(IsNearSkewSymmetric(rotationMatrixLog));

            return rotationMatrixLog.ExpOfSkewSymmetric(Float64Utils.DefaultTolerance);
        }

        /// <summary>
        /// Interpolates a skew-symmetric matrix logarithm at parameter t, returning
        /// t·L: combined with exp this gives the geodesic rotation exp(t·L) between
        /// I and exp(L).
        /// </summary>
        /// <param name="rotationMatrixLog">The skew-symmetric matrix logarithm to scale.</param>
        /// <param name="t">Interpolation parameter, must lie in [0, 1].</param>
        /// <returns>A clone for t = 1, otherwise the scaled matrix t·<paramref name="rotationMatrixLog"/>.</returns>
        public static RealMatrix RotationMatrixLogInterpolate(this RealMatrix rotationMatrixLog, double t)
        {
            ArgumentNullException.ThrowIfNull(rotationMatrixLog);

            if (double.IsNaN(t) || t < 0.0 || t > 1.0)
                throw new ArgumentOutOfRangeException(nameof(t));

            if (t == 1.0)
                return rotationMatrixLog.Clone();

            return rotationMatrixLog.Multiply(t);
        }

        /// <summary>
        /// Computes the minimal (geodesic) rotation R that maps the direction of
        /// vector1 onto the direction of vector2: R rotates by the angle
        /// θ = arccos(u·v) between the normalized directions u and v in the plane
        /// span{u, v} and is the identity on the orthogonal complement. The result
        /// is built as R = I + sin θ·(wuᵀ − uwᵀ) + (cos θ − 1)(uuᵀ + wwᵀ) with a unit
        /// vector w ⊥ u chosen so that R·u = v. For anti-parallel vectors (θ ≈ π) the
        /// formula degenerates and a safe axis w (a coordinate axis where u is
        /// smallest) is orthogonalized against u to produce the half turn.
        /// </summary>
        /// <param name="vector1">The source vector; must be non-zero and finite.</param>
        /// <param name="vector2">The target vector; must be non-zero and finite, same dimension as <paramref name="vector1"/>.</param>
        /// <param name="tolerance">Tolerance for the special-case handling; not used to alter the rotation itself.</param>
        /// <returns>The proper rotation R with R·u = v for the normalized directions; I when the directions coincide.</returns>
        public static RealMatrix GetOptimalEuclideanVectorRotationMatrix(this RealVector vector1, RealVector vector2, double tolerance = Float64Utils.DefaultTolerance)
        {
            ArgumentNullException.ThrowIfNull(vector1);
            ArgumentNullException.ThrowIfNull(vector2);

            var n = vector1.Count;
            if (vector2.Count != n)
                throw new ArgumentException("Vectors must have the same dimension.");

            var norm1 = vector1.L2Norm();
            var norm2 = vector2.L2Norm();
            if (!(norm1 > 0.0) || !(norm2 > 0.0) || !double.IsFinite(norm1) || !double.IsFinite(norm2))
                throw new ArgumentException("Vectors must be non-zero and finite.");

            // Normalize both vectors so only directions matter
            var u = new double[n];
            var v = new double[n];
            for (var i = 0; i < n; i++)
            {
                u[i] = vector1[i] / norm1;
                v[i] = vector2[i] / norm2;
            }

            // ‖u + v‖² and ‖v − u‖² give cos θ stably via
            // 4·u·v = ‖u + v‖² − ‖v − u‖² (since ‖u‖ = ‖v‖ = 1)
            var plusSq = 0.0;
            var minusSq = 0.0;
            for (var i = 0; i < n; i++)
            {
                var p = u[i] + v[i];
                var m = v[i] - u[i];
                plusSq += p * p;
                minusSq += m * m;
            }

            if (minusSq == 0.0)
                return RealMatrix.Build.DenseIdentity(n);

            var cosTheta = 0.25 * (plusSq - minusSq);

            // w = v − cos θ·u = (v − u) + ½‖v − u‖²·u — exact for cos θ ≥ 0, unlike 1 − cos θ;
            // for cos θ < 0 the algebraically equivalent w = (v + u) − ½‖u + v‖²·u is used
            var w = new double[n];
            if (cosTheta >= 0.0)
                for (var i = 0; i < n; i++) w[i] = (v[i] - u[i]) + 0.5 * minusSq * u[i];
            else
                for (var i = 0; i < n; i++) w[i] = (v[i] + u[i]) - 0.5 * plusSq * u[i];

            var sinTheta = Norm(w);
            double cosMinusOne;

            // Degenerate case θ ≈ π: sin θ underflows, so fall back to the half turn
            // I − 2(uuᵀ + wwᵀ) with w a coordinate axis where |u| is smallest
            if (sinTheta < 1e-150)
            {
                var minIndex = 0;
                for (var i = 1; i < n; i++)
                    if (Math.Abs(u[i]) < Math.Abs(u[minIndex]))
                        minIndex = i;

                Array.Clear(w);
                w[minIndex] = 1.0;
                sinTheta = 0.0;
                cosMinusOne = -2.0;
            }
            else
            {
                cosMinusOne = cosTheta >= 0.0 ? -0.5 * minusSq : cosTheta - 1.0;
            }

            // Two Gram–Schmidt passes: make w ⊥ u to working precision
            for (var pass = 0; pass < 2; pass++)
            {
                var projection = 0.0;
                for (var i = 0; i < n; i++) projection += w[i] * u[i];
                for (var i = 0; i < n; i++) w[i] -= projection * u[i];
            }

            var wNorm = Norm(w);
            for (var i = 0; i < n; i++) w[i] /= wNorm;

            // R = I + sin θ·(wuᵀ − uwᵀ) + (cos θ − 1)(uuᵀ + wwᵀ); then R·u = cos θ·u + sin θ·w = v
            var result = new RealDenseMatrix(n, n);
            var values = result.Values;
            for (var j = 0; j < n; j++)
            {
                var colOffset = j * n;
                for (var i = 0; i < n; i++)
                {
                    values[colOffset + i] =
                        sinTheta * (w[i] * u[j] - u[i] * w[j]) +
                        cosMinusOne * (u[i] * u[j] + w[i] * w[j]);
                }
                values[colOffset + j] += 1.0;
            }

            return result;

            // Overflow-safe Euclidean norm: factors out max|xᵢ| before squaring
            static double Norm(double[] x)
            {
                var scale = 0.0;
                foreach (var xi in x) scale = Math.Max(scale, Math.Abs(xi));
                if (scale == 0.0) return 0.0;

                var s = 0.0;
                foreach (var xi in x)
                {
                    var r = xi / scale;
                    s += r * r;
                }

                return scale * Math.Sqrt(s);
            }
        }

        /// <summary>
        /// Orthonormalizes the columns of a matrix via a thin QR decomposition,
        /// returning an orthonormal basis Q (n × m, QᵀQ = I) of the column space with
        /// the same number of columns as the input when the columns are linearly
        /// independent.
        /// </summary>
        /// <param name="frame">Matrix whose columns span the subspace to orthonormalize.</param>
        /// <returns>A column-orthonormal matrix spanning the same subspace.</returns>
        public static RealMatrix OrthonormalizeColumns(this RealMatrix frame)
        {
            ArgumentNullException.ThrowIfNull(frame);

            var q = frame.QR(QRMethod.Thin).Q;

            return q.ColumnCount == frame.ColumnCount
                ? q
                : q.SubMatrix(0, q.RowCount, 0, frame.ColumnCount);
        }

        /// <summary>
        /// Checks whether a matrix is skew-symmetric to within a relative tolerance:
        /// ‖A + Aᵀ‖F ≤ 10⁻¹⁰·max(1, ‖A‖F). This accepts matrices produced by
        /// numerical decompositions whose small asymmetric residue is pure rounding noise.
        /// </summary>
        /// <param name="matrix">The matrix to test.</param>
        /// <returns>True if the symmetric part is negligible relative to ‖A‖F; otherwise false.</returns>
        private static bool IsNearSkewSymmetric(RealMatrix matrix)
        {
            var norm = matrix.FrobeniusNorm();
            return (matrix + matrix.Transpose()).FrobeniusNorm() <= 1e-10 * Math.Max(1.0, norm);
        }



        /// <summary>
        /// Builds the rotation matrix R from a list of mutually orthogonal rotation
        /// planes: R = I + ∑ₚ [(cos θₚ − 1)(aₚaₚᵀ + bₚbₚᵀ) + sin θₚ(bₚaₚᵀ − aₚbₚᵀ)],
        /// where aₚ, bₚ are the plane bases. Because the planes are mutually
        /// orthogonal, the sum of the per-plane rotations is exact and no matrix
        /// products of the individual plane rotations are needed.
        /// </summary>
        /// <param name="rotationPlanes">A set of mutually orthogonal rotation planes (see <see cref="IsValid"/>).</param>
        /// <param name="vSpaceDimensions">Dimension n of the underlying vector space.</param>
        /// <returns>The proper rotation matrix implementing all plane rotations simultaneously.</returns>
        public static RealMatrix RotationPlanesToMatrix(this IEnumerable<RotationPlane> rotationPlanes, int vSpaceDimensions)
        {
            ArgumentNullException.ThrowIfNull(rotationPlanes);
            ArgumentOutOfRangeException.ThrowIfNegative(vSpaceDimensions);

            var planes = rotationPlanes as IReadOnlyList<RotationPlane> ?? rotationPlanes.ToArray();
            Debug.Assert(planes.IsValid());

            var n = vSpaceDimensions;
            var rotationMatrix = RealDenseMatrix.CreateIdentity(n);
            var r = rotationMatrix.Values;

            var a = new double[n];
            var b = new double[n];

            foreach (var plane in planes)
            {
                var basisA = plane.BasisA;
                var basisB = plane.BasisB;
                for (var i = 0; i < n; i++)
                {
                    a[i] = basisA[i];
                    b[i] = basisB[i];
                }

                var (c, s) = plane.Angle;
                var cMinus1 = c - 1.0;

                // Accumulate R += (cos θ − 1)(aaᵀ + bbᵀ) + sin θ (baᵀ − abᵀ) in place;
                // mutual orthogonality of the planes makes the accumulation exact
                for (var j = 0; j < n; j++)
                {
                    var aj = a[j];
                    var bj = b[j];
                    var colOffset = j * n;

                    for (var i = 0; i < n; i++)
                        r[colOffset + i] += cMinus1 * (a[i] * aj + b[i] * bj) + s * (b[i] * aj - a[i] * bj);
                }
            }

            Debug.Assert(rotationMatrix.IsProperRotation());

            return rotationMatrix;
        }

        /// <summary>
        /// Builds the skew-symmetric matrix logarithm L from a list of mutually
        /// orthogonal rotation planes: L = ∑ₚ θₚ·(bₚaₚᵀ − aₚbₚᵀ), where aₚ, bₚ are the
        /// plane bases and θₚ the plane angles. Because the planes are mutually
        /// orthogonal, the sum is exactly skew-symmetric and exp(L) reproduces the
        /// combined rotation.
        /// </summary>
        /// <param name="rotationPlanes">A set of mutually orthogonal rotation planes (see <see cref="IsValid"/>).</param>
        /// <param name="vSpaceDimensions">Dimension n of the underlying vector space.</param>
        /// <returns>The skew-symmetric matrix logarithm of the combined rotation; the zero matrix for an empty set.</returns>
        public static RealMatrix RotationPlanesToMatrixLog(this IEnumerable<RotationPlane> rotationPlanes, int vSpaceDimensions)
        {
            ArgumentNullException.ThrowIfNull(rotationPlanes);
            ArgumentOutOfRangeException.ThrowIfNegative(vSpaceDimensions);

            var planes = rotationPlanes as IReadOnlyList<RotationPlane> ?? rotationPlanes.ToArray();
            Debug.Assert(planes.IsValid());

            var n = vSpaceDimensions;
            var rotationMatrixLog = new RealDenseMatrix(n, n);
            var l = rotationMatrixLog.Values;

            var a = new double[n];
            var b = new double[n];

            foreach (var plane in planes)
            {
                var basisA = plane.BasisA;
                var basisB = plane.BasisB;
                for (var i = 0; i < n; i++)
                {
                    a[i] = basisA[i];
                    b[i] = basisB[i];
                }

                var theta = plane.Angle.RadiansValue;

                // Accumulate L += θ (baᵀ − abᵀ) in place
                for (var j = 0; j < n; j++)
                {
                    var aj = theta * a[j];
                    var bj = theta * b[j];
                    var colOffset = j * n;

                    for (var i = 0; i < n; i++)
                        l[colOffset + i] += b[i] * aj - a[i] * bj;
                }
            }

            Debug.Assert(IsNearSkewSymmetric(rotationMatrixLog));

            return rotationMatrixLog;
        }

        /// <summary>
        /// The minimal (geodesic) rotation R mapping span(frameU) onto span(frameV):
        /// it rotates every principal vector uᵢ of span(frameU) onto its partner vᵢ of
        /// span(frameV) by the principal angle θᵢ ∈ [0, π/2] in the plane span{uᵢ, vᵢ}
        /// and is the identity on the orthogonal complement of all those planes.
        /// Principal angles come from the SVD UᵀV = X·Σ·Yᵀ with cos θᵢ = σᵢ ≥ 0; each
        /// pair uᵢ = U·xᵢ, vᵢ = V·yᵢ is rotated in its plane via
        /// R += (cos θᵢ − 1)(uᵢuᵢᵀ + wᵢwᵢᵀ) + sin θᵢ(wᵢuᵢᵀ − uᵢwᵢᵀ) with wᵢ ⊥ uᵢ.
        /// R is basis-invariant, has det = +1, and minimizes ∑ θᵢ² among rotations with
        /// R·span(U) = span(V).
        /// <para>Both frames must have full column rank. <paramref name="weights"/> is
        /// kept for source compatibility and is ignored: principal vectors are
        /// combinations of all input columns, so per-column weights have no meaning
        /// here (use <see cref="GetOptimalEuclideanFrameRotationMatrix"/> for weighted
        /// vector-to-vector fitting).</para>
        /// </summary>
        /// <param name="frameU">Frame spanning the source subspace; must have full column rank.</param>
        /// <param name="frameV">Frame spanning the target subspace; must have full column rank and the same dimensions.</param>
        /// <param name="weights">Ignored; kept for source compatibility.</param>
        /// <returns>The minimal rotation R with R·span(frameU) = span(frameV).</returns>
        public static RealMatrix GetOptimalEuclideanSubspaceRotationMatrix(this RealMatrix frameU, RealMatrix frameV, double[] weights = null!)
        {
            ArgumentNullException.ThrowIfNull(frameU);
            ArgumentNullException.ThrowIfNull(frameV);

            if (frameU.RowCount != frameV.RowCount || frameU.ColumnCount != frameV.ColumnCount)
                throw new ArgumentException("Input frames must have identical dimensions.");

            var n = frameU.RowCount;
            var k = frameU.ColumnCount;

            if (k > n)
                throw new ArgumentException("A frame spanning a subspace cannot have more columns than rows.", nameof(frameU));

            var rotation = RealDenseMatrix.CreateIdentity(n);
            if (k == 0)
                return rotation;

            // Principal vectors from the SVD UᵀV = X·Σ·Yᵀ, cos θᵢ = σᵢ ≥ 0:
            // uᵢ = U·xᵢ (left vectors), vᵢ = V·yᵢ (right vectors)
            var U = frameU.OrthonormalizeColumns();
            var V = frameV.OrthonormalizeColumns();

            var svd = U.TransposeThisAndMultiply(V).Svd(computeVectors: true);
            var uPrime = U * svd.U;
            var vPrime = V * svd.VT.Transpose();

            var r = rotation.Values;
            var u = new double[n];
            var w = new double[n];

            for (var p = 0; p < k; p++)
            {
                // d = v − u, ‖d‖² = 2 − 2·cos θ (exact to rounding, unlike 1 − σ)
                var dSq = 0.0;
                for (var i = 0; i < n; i++)
                {
                    u[i] = uPrime[i, p];
                    var d = vPrime[i, p] - u[i];
                    w[i] = d;
                    dSq += d * d;
                }

                if (dSq == 0.0)
                    continue;

                // w = v − cos θ·u = (v − u) + ½‖v − u‖²·u — exact because cos θ ≥ 0 for principal angles
                for (var i = 0; i < n; i++)
                    w[i] += 0.5 * dSq * u[i];

                var sinTheta = ScaledNorm(w);
                if (sinTheta == 0.0)
                    continue;

                var cosMinusOne = -0.5 * dSq;

                // Two Gram–Schmidt passes: make w ⊥ u to working precision
                for (var pass = 0; pass < 2; pass++)
                {
                    var projection = 0.0;
                    for (var i = 0; i < n; i++) projection += w[i] * u[i];
                    for (var i = 0; i < n; i++) w[i] -= projection * u[i];
                }

                var wNorm = ScaledNorm(w);
                if (wNorm == 0.0)
                    continue;

                for (var i = 0; i < n; i++)
                    w[i] /= wNorm;

                // Accumulate R += (cos θ − 1)(uuᵀ + wwᵀ) + sin θ (wuᵀ − uwᵀ); then R·u = cos θ·u + sin θ·w = v
                for (var j = 0; j < n; j++)
                {
                    var uj = u[j];
                    var wj = w[j];
                    var colOffset = j * n;

                    for (var i = 0; i < n; i++)
                        r[colOffset + i] += cosMinusOne * (u[i] * uj + w[i] * wj) + sinTheta * (w[i] * uj - u[i] * wj);
                }
            }

            return rotation;

            // Overflow-safe Euclidean norm: factors out max|xᵢ| before squaring
            static double ScaledNorm(double[] x)
            {
                var scale = 0.0;
                foreach (var xi in x) scale = Math.Max(scale, Math.Abs(xi));
                if (scale == 0.0) return 0.0;

                var s = 0.0;
                foreach (var xi in x)
                {
                    var t = xi / scale;
                    s += t * t;
                }

                return scale * Math.Sqrt(s);
            }
        }
    }
}
