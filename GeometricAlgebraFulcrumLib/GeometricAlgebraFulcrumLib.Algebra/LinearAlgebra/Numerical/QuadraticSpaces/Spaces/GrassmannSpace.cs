using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Orthogonal;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Combinations;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Random;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;

using RealMatrix = Matrix<double>;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;


/// <summary>
/// A Grassmann quadratic space of dimension n: the quadratic space whose metric matrix is the identity, M = I.
/// The inner product is the ordinary dot product ⟨u, v⟩ = uᵀv, the metric is positive definite, no nonzero vector is
/// null, the radical is trivial, and the space is its own canonical form.
/// <para>
/// Because M = I, every metric construction collapses to its Euclidean form: metric-weighted vectors are the vectors
/// themselves, Gram matrices of orthonormal frames are identities, isometries are orthogonal matrices, the metric polar
/// factor is the ordinary orthogonal polar factor, and every isometry generator is an ordinary skew-symmetric matrix.
/// The space therefore never forms M explicitly in its algorithms. Exponentials of generators are computed from the
/// real Schur planes of the skew matrix, where each plane rotation is an exact pair of reflections, and isometries are
/// factorised into reflections by a Householder sweep.
/// </para>
/// <para>
/// The metric-describing members of the general quadratic-space API (MetricMatrix, MetricEntryScale, MetricRank, the
/// Is* flags, and so on) are kept with their constant values so that code written against that API keeps working.
/// </para>
/// </summary>
public sealed class GrassmannSpace
{
    /// <summary>The number of candidate vectors tried for one random normal before RandomSimilitude gives up.</summary>
    private const int RandomNormalMaxDraws = 100;

    /// <summary>
    /// Smallest fraction of a candidate's length that must survive orthogonalisation against the normals already
    /// accepted. Candidates that lie almost inside their span are redrawn, which keeps the normals orthogonal to
    /// working precision.
    /// </summary>
    private const double RandomNormalRetainedFraction = 1e-2;

    /// <summary>
    /// Orthonormal basis of the real generalized eigenspace of a real matrix for the eigenvalue re + i·im, with
    /// real dimension multiplicity. For a real eigenvalue the null space of a power of (A − re·I) is used. For a
    /// complex pair the null space of a power of (A − re·I)² + im²·I is used, which is the real invariant subspace
    /// of that pair. The power is raised one step at a time until the null space has dimension multiplicity, or
    /// until the power limit is reached.
    /// </summary>
    /// <param name="a">The matrix A. It is cloned before the shift, so the original is not modified.</param>
    /// <param name="re">Real part of the eigenvalue.</param>
    /// <param name="im">Imaginary part of the eigenvalue, zero for a real eigenvalue.</param>
    /// <param name="multiplicity">Real dimension of the requested subspace.</param>
    /// <returns>
    /// An n × multiplicity matrix with orthonormal columns. If the power limit is reached before the convergence
    /// test passes, the basis from the last power is returned without a further check.
    /// </returns>
    private static RealMatrix GeneralizedEigenspaceBasis(DenseMatrix a, double re, double im, int multiplicity)
    {
        var n = a.RowCount;
        // A subspace of full dimension is the whole space, so the identity is its basis.
        if (multiplicity >= n)
            return DenseMatrix.CreateIdentity(n);

        // Shift the diagonal by the real part: A − re·I.
        var shifted = (DenseMatrix)a.Clone();
        for (var i = 0; i < n; i++) shifted[i, i] -= re;

        RealMatrix p;
        int maxPower;

        if (im == 0.0)
        {
            // Real eigenvalue: the generalized eigenspace is the null space of a power of A − re·I.
            p = shifted;
            maxPower = multiplicity;
        }
        else
        {
            // Complex pair: (A − re·I)² + im²·I annihilates the real invariant subspace of the pair. Each power of
            // this polynomial raises the degree by two, so multiplicity / 2 powers are enough.
            p = shifted * shifted;
            for (var i = 0; i < n; i++) p[i, i] += im * im;
            maxPower = Math.Max(1, multiplicity / 2);
        }

        RealMatrix power = p;

        for (var exponent = 1; ; exponent++)
        {
            // Singular values of the current power (descending) and the matching right singular vectors.
            var svd = power.Svd(computeVectors: true);
            var s = svd.S;

            // Convergence: the smallest multiplicity singular values are negligible next to the largest one,
            // so the null space of this power has at least the required dimension.
            var largest = Math.Max(s[0], double.Epsilon);
            var converged = s[n - multiplicity] <= 1e-8 * largest;

            if (converged || exponent >= maxPower)
            {
                // The right singular vectors of the smallest multiplicity singular values span the null space.
                var basis = new DenseMatrix(n, multiplicity);
                for (var c = 0; c < multiplicity; c++)
                    basis.SetColumn(c, svd.VT.Row(n - multiplicity + c));

                return basis;
            }

            // Move to the next power, then rescale by its infinity norm so that repeated products neither overflow
            // nor underflow. Scaling does not change the null space.
            power = power * p;

            var norm = power.InfinityNorm();
            if (norm > 0.0 && double.IsFinite(norm))
                power.Multiply(1.0 / norm, power);
        }
    }

    /// <summary>
    /// The relative residual of invariance of a subspace under A. For an orthonormal basis B it is the Frobenius norm of
    /// A·B − B·(Bᵀ·A·B), divided by the larger of one and the Frobenius norm of A. It is zero when B spans an invariant subspace.
    /// </summary>
    /// <param name="a">The matrix A.</param>
    /// <param name="basis">An orthonormal basis B.</param>
    /// <returns>The relative invariance residual.</returns>
    private static double InvarianceResidual(DenseMatrix a, RealMatrix basis)
    {
        // A·B, and its coordinates Bᵀ·A·B in the basis B.
        var ab = a * basis;
        var coordinates = basis.TransposeThisAndMultiply(ab);
        return (ab - basis * coordinates).FrobeniusNorm() / Math.Max(1.0, a.FrobeniusNorm());
    }

    /// <summary>
    /// The largest distance, in the real or the imaginary part, between a member's eigenvalue and the cluster's mean.
    /// GetStandardEigenspaces compares it with a relative tolerance to decide whether a cluster is one eigenvalue.
    /// </summary>
    /// <param name="spectrum">The spectral analysis.</param>
    /// <param name="cluster">The cluster.</param>
    /// <returns>The largest member distance from the mean.</returns>
    private static double ClusterSpread(SpectralAnalysis spectrum, SpectralCluster cluster)
    {
        var spread = 0.0;
        foreach (var s in cluster.Entries)
        {
            var e = spectrum.Entries[s];
            spread = Math.Max(spread, Math.Max(Math.Abs(e.Re - cluster.Re), Math.Abs(e.Im - cluster.Im)));
        }

        return spread;
    }

    /// <summary>
    /// Summarises one cluster: its real dimension, its mean eigenvalue, and whether all its members are whole Schur blocks.
    /// The real part is the size-weighted mean of the members' real parts, which equals the trace of the cluster's blocks
    /// divided by the multiplicity. The imaginary part is zero if the cluster has a real member, and otherwise the mean
    /// imaginary part of its complex members. A mean imaginary part at or below the base tolerance is set to zero.
    /// </summary>
    /// <param name="spectrum">The spectral analysis.</param>
    /// <param name="clusterIndex">The index of the cluster.</param>
    /// <returns>The cluster summary.</returns>
    private static SpectralCluster SummarizeCluster(SpectralAnalysis spectrum, int clusterIndex)
    {
        var members = new List<int>();
        var multiplicity = 0;
        var weightedRe = 0.0;
        var weightedIm = 0.0;
        var complexDimension = 0;
        var hasReal = false;
        var reorderable = true;

        // Accumulate the members of this cluster.
        for (var s = 0; s < spectrum.Entries.Count; s++)
        {
            if (spectrum.Cluster[s] != clusterIndex) continue;

            var e = spectrum.Entries[s];
            members.Add(s);
            multiplicity += e.Size;
            weightedRe += e.Re * e.Size;

            if (e.Im == 0.0)
                hasReal = true;
            else
            {
                weightedIm += e.Im * e.Size;
                complexDimension += e.Size;
            }

            // A member that is not a whole Schur block prevents reordering.
            if (e.Start < 0)
                reorderable = false;
        }

        // Mean eigenvalue of the cluster. A negligible imaginary part is treated as real.
        var re = weightedRe / multiplicity;
        var im = hasReal || complexDimension == 0 ? 0.0 : weightedIm / complexDimension;
        if (im <= spectrum.BaseTolerance) im = 0.0;

        return new SpectralCluster(multiplicity, re, im, reorderable, members);
    }

    /// <summary>
    /// The Schur vector columns of a cluster's blocks, in block order. This is valid only when the Schur form is
    /// block-diagonal, which guarantees that every entry is a whole block. The result has one column per unit of real dimension.
    /// </summary>
    /// <param name="spectrum">The spectral analysis, whose Schur form must be block-diagonal.</param>
    /// <param name="cluster">The cluster.</param>
    /// <returns>An n × multiplicity matrix of Schur vectors.</returns>
    private static RealMatrix SchurColumns(SpectralAnalysis spectrum, SpectralCluster cluster)
    {
        var n = spectrum.Q.RowCount;
        var basis = new DenseMatrix(n, cluster.Multiplicity);
        var column = 0;

        // Copy the Schur columns of each member block, in order.
        foreach (var s in cluster.Entries)
        {
            var e = spectrum.Entries[s];
            for (var c = 0; c < e.Size; c++)
                basis.SetColumn(column++, spectrum.Q.Column(e.Start + c));
        }

        return basis;
    }

    /// <summary>
    /// Reorders the real Schur form so that the cluster's blocks come first. Returns the first m Schur vectors, where m
    /// is the multiplicity, and the leading m × m block T11 of the reordered form. The first m Schur vectors span the
    /// cluster's generalized eigenspace, and T11 is the restriction of the map to it. Returns false if the reordering
    /// throws InvalidOperationException. The cluster must be reorderable.
    /// </summary>
    /// <param name="spectrum">The spectral analysis.</param>
    /// <param name="cluster">The reorderable cluster.</param>
    /// <param name="basis">Receives the first m Schur vectors, or null on failure.</param>
    /// <param name="t11">Receives the leading m × m block, or null on failure.</param>
    /// <returns>True if the reordering succeeded.</returns>
    private static bool TryLeadingInvariantSubspace(SpectralAnalysis spectrum, SpectralCluster cluster, out RealMatrix basis, out RealMatrix t11)
    {
        var n = spectrum.T.RowCount;
        var m = cluster.Multiplicity;

        // Mark the starting index of each block of the cluster, so the reordering moves those blocks.
        var select = new bool[n];
        foreach (var s in cluster.Entries)
            select[spectrum.Entries[s].Start] = true;

        try
        {
            // Reorder the Schur form and its vectors with a tolerance set from the scale of T.
            var (schurVectors, quasiTriangular) = spectrum.T.OrderRealSchur(
                spectrum.Q,
                select,
                Float64Utils.MachineEpsilon * Math.Max(spectrum.TScale, double.Epsilon)
            );

            // The first m columns and the leading m × m block.
            basis = schurVectors.SubMatrix(0, n, 0, m);
            t11 = quasiTriangular.SubMatrix(0, m, 0, m);
            return true;
        }
        catch (InvalidOperationException)
        {
            // A rejected block exchange is reported as false rather than thrown.
            basis = null!;
            t11 = null!;
            return false;
        }
    }

    /// <summary>
    /// Orthonormal basis of the numerical null space of a small square matrix. The basis consists of the right singular
    /// vectors whose singular values are at most the threshold. The result is empty if no singular value is that small.
    /// </summary>
    /// <param name="p">The small square matrix.</param>
    /// <param name="threshold">The singular values at or below this value count as zero.</param>
    /// <returns>An m × nullity matrix with orthonormal columns.</returns>
    private static RealMatrix SmallNullSpaceBasis(RealMatrix p, double threshold)
    {
        var m = p.ColumnCount;
        var svd = p.Svd(computeVectors: true);
        var s = svd.S;

        // Singular values come in descending order, so the rank is the count of leading values above the threshold.
        var rank = 0;
        while (rank < s.Count && s[rank] > threshold)
            rank++;

        // The right singular vectors after the rank span the null space.
        var nullity = m - rank;
        var basis = new DenseMatrix(m, nullity);
        for (var i = 0; i < nullity; i++)
            basis.SetColumn(i, svd.VT.Row(rank + i));

        return basis;
    }

    
    /// <summary>
    /// Factors an isometry of this diagonal metric into a product of reflections in non-null normals. The input is
    /// the column-major isometry A, and the output is the list of normal vectors n₀, n₁, … such that
    /// A ≈ H(n₀)·H(n₁)·…, with H(n) = I − 2·n·(Mn)ᵀ / ⟨n, n⟩. The method throws when a column has no usable normal or
    /// when the radical is not fixed pointwise.
    /// </summary>
    /// <param name="a">Column-major entries of the isometry. The array is overwritten during the reduction.</param>
    /// <param name="dim">Dimension of the space.</param>
    /// <returns>The normals, in the order in which they were applied.</returns>
    /// <exception cref="ArgumentException">Thrown when a is not finite.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the input is not an isometry, or does not fix the radical.</exception>
    internal static List<double[]> FactorizeIsometryIntoReflections(double[] a, int dim)
    {
        // Reject NaN and infinite entries up front.
        for (var i = 0; i < a.Length; i++)
            if (!double.IsFinite(a[i]))
                throw new ArgumentException("Matrix contains NaN or infinity.", nameof(a));

        // Process non-radical basis vectors first, then the radical ones. order lists the indices in that sequence.
        var order = new int[dim];
        var nonRadicalCount = 0;
        for (var i = 0; i < dim; i++)
            order[nonRadicalCount++] = i;

        var reflections = new List<double[]>(dim);
        // Scale-aware tolerances for "already aligned" and "numerically null".
        var alignTolerance = 8.0 * Float64Utils.MachineEpsilon * dim;
        var nullTolerance = 64.0 * Float64Utils.MachineEpsilon * dim;

        // Reduce each non-radical column, in order, so that it becomes the basis vector e_j.
        for (var t = 0; t < nonRadicalCount; t++)
        {
            var j = order[t];
            var colJ = j * dim;
            var vj = a[colJ + j];

            // Sums over the not-yet-reduced rows: metric weight Σ η_i·v_i² and Euclidean weight Σ v_i².
            var tailMetric = 0.0;
            var tailEuclid = 0.0;
            for (var r = t + 1; r < dim; r++)
            {
                var i = order[r];
                var vi = a[colJ + i];
                var vi2 = vi * vi;
                tailEuclid += vi2;
                tailMetric += vi2;
            }

            // Head value chosen by sign so that the Householder-style step avoids cancellation.
            var dj = vj > 0.0 ? -1 * tailMetric / (vj + 1.0) : vj - 1.0;

            var diffEuclidSq = dj * dj + tailEuclid;
            var vNorm = Math.Sqrt(vj * vj + tailEuclid);

            // If the column is already e_j to working precision, record it exactly and skip reflections.
            if (Math.Sqrt(diffEuclidSq) <= alignTolerance * Math.Max(1.0, vNorm))
            {
                SnapColumnToUnit(a, dim, order, t);
                continue;
            }

            // Metric norm of the "difference" candidate n = (dj, tail) and of the "sum" candidate built with sj.
            var diffMetric = dj * dj + tailMetric;

            var sj = vj < 0.0 ? -1 * tailMetric / (vj - 1.0) : vj + 1.0;
            var sumEuclidSq = sj * sj + tailEuclid;
            var sumMetric = sj * sj + tailMetric;

            // A candidate is usable only if its metric norm is clearly away from zero relative to its Euclidean size.
            var differenceUsable = Math.Abs(diffMetric) > nullTolerance * diffEuclidSq;
            var sumUsable = Math.Abs(sumMetric) > nullTolerance * sumEuclidSq;

            if (!differenceUsable && !sumUsable)
                throw new InvalidOperationException("Cannot decompose isometry: a column is mapped (numerically) onto a null direction; input is not a metric isometry.");

            // Prefer the difference candidate when it is usable and at least as well conditioned as the sum candidate.
            var useDifference = differenceUsable && (
                !sumUsable ||
                Math.Abs(diffMetric) >= 0.5 * diffEuclidSq ||
                Math.Abs(diffMetric) >= Math.Abs(sumMetric));

            if (useDifference)
            {
                // One reflection in the difference normal maps this column onto a multiple of e_j.
                var normal = BuildUnitNormal(a, dim, order, t, dj, diffMetric);
                ApplyReflectionToActiveColumns(a, dim, order, t, normal, Math.Sign(diffMetric));
                reflections.Add(normal);
            }
            else
            {
                // Two reflections: first in the sum normal, then in the coordinate vector e_j.
                var normal1 = BuildUnitNormal(a, dim, order, t, sj, sumMetric);
                ApplyReflectionToActiveColumns(a, dim, order, t, normal1, Math.Sign(sumMetric));
                reflections.Add(normal1);

                var normal2 = new double[dim];
                normal2[j] = 1.0;
                ApplyReflectionToActiveColumns(a, dim, order, t, normal2, 1);
                reflections.Add(normal2);
            }

            // Clean up rounding so column j is exactly e_j.
            SnapColumnToUnit(a, dim, order, t);
        }

        // Radical columns must already equal e_j after the reflections. Check this within a tolerance.
        var radicalTolerance = Math.Sqrt(Float64Utils.MachineEpsilon);
        for (var t = nonRadicalCount; t < dim; t++)
        {
            var j = order[t];
            var colJ = j * dim;

            // Squared distance from e_j, and squared Euclidean norm of the column, for a relative test.
            var deviationSq = 0.0;
            var normSq = 0.0;
            for (var i = 0; i < dim; i++)
            {
                var x = a[colJ + i];
                normSq += x * x;

                var delta = i == j ? x - 1.0 : x;
                deviationSq += delta * delta;
            }

            if (Math.Sqrt(deviationSq) > radicalTolerance * Math.Max(1.0, Math.Sqrt(normSq)))
                throw new InvalidOperationException(
                    "Cannot decompose isometry: it does not fix the radical (null) subspace pointwise; such maps are not products of reflections.");
        }

        return reflections;

        // <summary>
        // Builds the unit-scale normal n with head entry headValue at position j and the active tail of column j
        // in the remaining positions. The result is divided by √|metricNormSq|, so it has metric norm ±1.
        // </summary>
        // <param name="values">Column-major working matrix.</param>
        // <param name="n">Dimension.</param>
        // <param name="order">Processing order of the basis vectors.</param>
        // <param name="t">Position of the pivot in order.</param>
        // <param name="headValue">Value placed at the pivot coordinate before scaling.</param>
        // <param name="metricNormSq">Metric norm ⟨n, n⟩ of the unscaled normal. Its absolute value sets the scale.</param>
        // <returns>A new normal vector.</returns>
        static double[] BuildUnitNormal(double[] values, int n, int[] order, int t, double headValue, double metricNormSq)
        {
            var j = order[t];
            var inv = 1.0 / Math.Sqrt(Math.Abs(metricNormSq));
            var normal = new double[n];
            normal[j] = headValue * inv;

            // Copy the tail of column j, which is still active, into the other coordinates.
            var colJ = j * n;
            for (var r = t + 1; r < n; r++)
            {
                var i = order[r];
                normal[i] = values[colJ + i] * inv;
            }

            return normal;
        }

        // <summary>
        // Applies the reflection H(normal) = I − factor·normal·(M·normal)ᵀ to every active column, where the factor
        // is −2 / ⟨normal, normal⟩. Only the active rows, which start at position t in order, are touched.
        // </summary>
        // <param name="values">Column-major working matrix, updated in place.</param>
        // <param name="metric">Diagonal of M.</param>
        // <param name="n">Dimension.</param>
        // <param name="order">Processing order of the basis vectors.</param>
        // <param name="t">First active position in order.</param>
        // <param name="normal">Normal vector of the reflection.</param>
        // <param name="normalMetricSq">Metric norm ⟨normal, normal⟩, used for the factor.</param>
        static void ApplyReflectionToActiveColumns(double[] values, int n, int[] order, int t, double[] normal, double normalMetricSq)
        {
            var factor = -2.0 / normalMetricSq;

            for (var rc = t; rc < n; rc++)
            {
                var colOff = order[rc] * n;

                // Metric inner product ⟨normal, column⟩ over the active rows, with the sign of η applied.
                var overlap = 0.0;
                for (var r = t; r < n; r++)
                {
                    var i = order[r];

                    var p = normal[i] * values[colOff + i];
                    overlap += p;
                }

                if (overlap == 0.0) continue;

                // Add the multiple of the normal that the reflection requires.
                var tau = factor * overlap;
                for (var r = t; r < n; r++)
                {
                    var i = order[r];
                    values[colOff + i] += tau * normal[i];
                }
            }
        }

        // <summary>
        // Sets the column of the basis vector order[t] to exactly e_j and zeroes the j-th row of the later active
        // columns, which removes rounding left by the reduction.
        // </summary>
        // <param name="values">Column-major working matrix, updated in place.</param>
        // <param name="n">Dimension.</param>
        // <param name="order">Processing order of the basis vectors.</param>
        // <param name="t">Position of the pivot in order.</param>
        static void SnapColumnToUnit(double[] values, int n, int[] order, int t)
        {
            var j = order[t];
            var colJ = j * n;
            Array.Clear(values, colJ, n);
            values[colJ + j] = 1.0;

            for (var rc = t + 1; rc < n; rc++)
                values[order[rc] * n + j] = 0.0;
        }
    }

    /// <summary>Projects a generator L onto the set of metric-skew matrices that vanish on the radical. The projection is done in place, in column-major order.</summary>
    /// <param name="values">Column-major entries of L, overwritten with the projection.</param>
    /// <param name="dim">Dimension.</param>
    internal static void ProjectGeneratorInPlace(double[] values, int dim)
    {
        for (var j = 0; j < dim; j++)
        {
            var colOffsetJ = j * dim;

            // The diagonal of a non-radical column must be zero for metric-skew L.
            values[colOffsetJ + j] = 0d;

            // For each later row, replace the pair (L_ij, L_ji) by its metric-skew part.
            for (var i = j + 1; i < dim; i++)
            {
                var idxIJ = colOffsetJ + i;
                var idxJI = i * dim + j;

                var skewVal = 0.5 * (values[idxIJ] - values[idxJI]);
                values[idxIJ] = skewVal;
                values[idxJI] = -skewVal;
            }
        }
    }

    /// <summary>
    /// Exponentiates a projected generator. A definite metric uses the skew-symmetric exponential, which is
    /// orthogonal. Any other metric uses a Padé approximant computed on the real Schur form.
    /// </summary>
    /// <param name="projected">Projected generator. It is changed in place for the definite case.</param>
    /// <param name="tolerance">Tolerance passed to the exponential routine.</param>
    /// <returns>The matrix exp(projected).</returns>
    internal static RealMatrix ExpOfProjectedGenerator(DenseMatrix projected, double tolerance)
    {
        // Make the matrix exactly skew before the skew-symmetric exponential.
        projected.EnforceSkewSymmetryInPlace();
        return projected.ExpOfSkewSymmetric(tolerance);
    }

    /// <summary>
    /// Factors an isometry into reflection normals. Column k of the result is the k-th normal, so the isometry equals
    /// H(column 0)·H(column 1)·…. The method returns null when the isometry is the identity, which needs no reflections.
    /// </summary>
    /// <param name="isometry">Isometry matrix. It is copied, so the caller's matrix is not changed.</param>
    /// <param name="dim">Dimension.</param>
    /// <returns>A dim × k matrix of normals, or null when no reflections are needed.</returns>
    internal static DenseMatrix? FactorizeIsometryToNormals(RealMatrix isometry, int dim)
    {
        // Work on a copy, since the factorisation overwrites its input.
        var current = DenseMatrix.OfMatrix(isometry);
        var reflections = FactorizeIsometryIntoReflections(current.Values, dim);

        if (reflections.Count == 0)
            return null;

        // Pack the normals as columns of one matrix.
        var normals = new DenseMatrix(dim, reflections.Count);
        for (var k = 0; k < reflections.Count; k++)
            Array.Copy(reflections[k], 0, normals.Values, k * dim, dim);

        return normals;
    }

    
    /// <summary>
    /// Creates a Grassmann space of the given dimension, using tolerances derived from the dimension.
    /// </summary>
    /// <param name="dimensions">The number of basis vectors. Values below 1 are rejected by the constructor.</param>
    /// <returns>A new space with metric matrix M = I.</returns>
    public static GrassmannSpace Grassmann(int dimensions)
    {
        return new GrassmannSpace(
            dimensions,
            NumericalLinearAlgebraTolerances.FromDimensions(dimensions)
        );
    }

    /// <summary>
    /// Creates a Grassmann space of the given dimension with a caller-chosen zero tolerance.
    /// </summary>
    /// <param name="dimensions">The number of basis vectors. Values below 1 are rejected by the constructor.</param>
    /// <param name="zeroTolerance">The threshold below which a quantity is treated as zero in numerical tests.</param>
    /// <returns>A new space with metric matrix M = I.</returns>
    public static GrassmannSpace Grassmann(int dimensions, double zeroTolerance)
    {
        return new GrassmannSpace(
            dimensions,
            NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance)
        );
    }

    /// <summary>
    /// Creates a Grassmann space of the given dimension using a supplied tolerance set, adjusted to that dimension.
    /// </summary>
    /// <param name="dimensions">The number of basis vectors. Values below 1 are rejected by the constructor.</param>
    /// <param name="tolerances">The tolerance set. Its dimension is replaced with the supplied dimension.</param>
    /// <returns>A new space with metric matrix M = I.</returns>
    public static GrassmannSpace Grassmann(int dimensions, NumericalLinearAlgebraTolerances tolerances)
    {
        return new GrassmannSpace(
            dimensions,
            tolerances.SetDimensions(dimensions)
        );
    }

    /// <summary>
    /// The metric matrix M = I, a diagonal identity of size n × n. It is created on first access only; no algorithm in
    /// the Grassmann classes multiplies by it.
    /// </summary>
    internal RealMatrix MetricMatrix
        => field ??= RealMatrix.Build.DiagonalIdentity(Dimensions);

    /// <summary>Dimension n of the space.</summary>
    public int Dimensions { get; }

    /// <summary>Tolerance set of the space, validated by the constructor. Every relative test in this class uses it.</summary>
    public NumericalLinearAlgebraTolerances Tolerances { get; }

    /// <summary>
    /// Relative tolerance of the Gram-based tests (orthonormality, isometry, similarity). It is the larger of the
    /// geometric tolerance and a multiple of the rounding error of a length-n dot product.
    /// </summary>
    public double MetricCheckTolerance { get; }

    /// <summary>
    /// Builds the space from a dimension and a finished tolerance set.
    /// </summary>
    /// <param name="dimensions">The number of basis vectors. Must be at least 1.</param>
    /// <param name="tolerances">The tolerance set used for all relative tests. Must pass its own validity check.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when dimensions is below 1, or tolerances is not valid.</exception>
    internal GrassmannSpace(int dimensions, NumericalLinearAlgebraTolerances tolerances)
    {
        if (dimensions < 1)
            throw new ArgumentOutOfRangeException(nameof(dimensions));

        if (!tolerances.IsValid())
            throw new ArgumentOutOfRangeException(nameof(tolerances));

        Dimensions = dimensions;
        Tolerances = tolerances;
        MetricCheckTolerance = Tolerances.MetricCheckTolerance(Dimensions);
    }

    /// <summary>
    /// One eigenvalue entry of the spectral analysis. Start is the Schur column of the first column of its block, or −1
    /// for one of two real eigenvalues split from a real 2×2 block, which is not a whole Schur block. Size is the real
    /// dimension the entry covers: 1 for a 1×1 block or a split real eigenvalue, and 2 for a 2×2 block.
    /// </summary>
    /// <param name="Start">The Schur column where the block starts, or −1 if the entry is not a whole block.</param>
    /// <param name="Size">The real dimension covered by the entry.</param>
    /// <param name="Re">The real part of the eigenvalue.</param>
    /// <param name="Im">The imaginary part of the eigenvalue, which is never negative.</param>
    /// <param name="BlockIndex">The index of the diagonal block of the Schur form that the entry came from.</param>
    private readonly record struct SpectralEntry(int Start, int Size, double Re, double Im, int BlockIndex);

    /// <summary>
    /// A group of linked eigenvalue entries. Multiplicity is the total real dimension of the members. Re and Im are the
    /// cluster mean (see SummarizeCluster). Reorderable is true when every member is a whole Schur block, so the cluster
    /// can be moved to the front of the form. Entries lists the indices of the members in the entry list.
    /// </summary>
    /// <param name="Multiplicity">The total real dimension of the members.</param>
    /// <param name="Re">The mean real part.</param>
    /// <param name="Im">The mean imaginary part, zero for a cluster that contains a real eigenvalue.</param>
    /// <param name="Reorderable">True if every member is a whole Schur block.</param>
    /// <param name="Entries">The indices of the members in the entry list.</param>
    private readonly record struct SpectralCluster(int Multiplicity, double Re, double Im, bool Reorderable, List<int> Entries);

    /// <summary>
    /// The result of AnalyzeSpectrum: the matrix, its real Schur form, the eigenvalue entries, and the cluster label of
    /// each entry.
    /// </summary>
    private class SpectralAnalysis
    {
        /// <summary>The input matrix as a dense matrix.</summary>
        public required DenseMatrix A { get; init; }

        /// <summary>The Frobenius norm of A.</summary>
        public required double ANorm { get; init; }

        /// <summary>The quasi-upper-triangular real Schur factor T, so that A = Q·T·Qᵀ.</summary>
        public required RealMatrix T { get; init; }

        /// <summary>The orthogonal Schur vectors Q.</summary>
        public required RealMatrix Q { get; init; }

        /// <summary>The largest absolute entry of T, which serves as a size scale for the tolerances.</summary>
        public required double TScale { get; init; }

        /// <summary>The eigenvalue entries, in the order of the diagonal blocks.</summary>
        public required List<SpectralEntry> Entries { get; init; }

        /// <summary>The cluster index of each entry, in the same order as Entries.</summary>
        public required int[] Cluster { get; init; }

        /// <summary>The number of clusters.</summary>
        public required int ClusterCount { get; init; }

        /// <summary>
        /// True when the Schur form is block-diagonal to within tolerance and has no coupling inside the 2×2 blocks, which for
        /// a real matrix means it is normal and therefore diagonalisable.
        /// </summary>
        public required bool IsBlockDiagonal { get; init; }

        /// <summary>The base linking tolerance: the equivalence tolerance times the larger of one and the largest eigenvalue modulus.</summary>
        public required double BaseTolerance { get; init; }
    }

    /// <summary>
    /// Multiplies a sequence of similitudes into one. factors[0] is applied first, so the combined matrix is F_last ⋯ F_0,
    /// its normals are laid out with the last factor's normals first, and the scales multiply.
    /// </summary>
    /// <param name="factors">The similitudes in application order. Each must have this space's dimension.</param>
    /// <returns>A single similitude whose normals are the concatenation of the factors' normals and whose scale is the product of the factors' scales.</returns>
    private GrassmannSimilitude ComposeAppliedInOrder(IReadOnlyList<GrassmannSimilitude> factors)
    {
        var totalCols = 0;
        var totalScale = 1.0;

        // Total number of normals, and the product of the scales
        foreach (var factor in factors)
        {
            totalCols += factor.ReflectionVectorsMatrix.ColumnCount;
            totalScale *= factor.ScalingFactor;
        }

        // No normals at all: the result is the identity matrix scaled by the product of scales
        if (totalCols == 0)
            return new GrassmannSimilitude(this, RealMatrix.Build.Dense(Dimensions, 0), totalScale);

        var combined = new DenseMatrix(Dimensions, totalCols);
        var combinedValues = combined.Values;

        // Fill columns from the right, so the first factor's normals end up last
        var currentCol = totalCols;

        foreach (var factor in factors)
        {
            var normals = factor.ReflectionVectorsMatrix;
            var cols = normals.ColumnCount;
            if (cols == 0) continue;

            currentCol -= cols;

            // Dense storage is column-major, so the block copies as one contiguous run
            if (normals is DenseMatrix)
            {
                Array.Copy(normals.Values, 0, combinedValues, currentCol * Dimensions, cols * Dimensions);
            }
            else
            {
                // Other matrix types are copied element by element
                for (var c = 0; c < cols; c++)
                    for (var r = 0; r < Dimensions; r++)
                        combinedValues[(currentCol + c) * Dimensions + r] = normals[r, c];
            }
        }

        return new GrassmannSimilitude(this, combined, totalScale);
    }

    /// <summary>
    /// Checks that two frames have n rows and the same number of columns, and that neither is null.
    /// </summary>
    /// <param name="frameA">First frame.</param>
    /// <param name="frameB">Second frame.</param>
    /// <exception>ArgumentNullException: Thrown when a frame is null.</exception>
    /// <exception>ArgumentException: Thrown when a row count is not n, or the column counts differ.</exception>
    private void ValidateFramePair(RealMatrix frameA, RealMatrix frameB)
    {
        ArgumentNullException.ThrowIfNull(frameA);
        ArgumentNullException.ThrowIfNull(frameB);

        if (frameA.RowCount != Dimensions || frameB.RowCount != Dimensions)
            throw new ArgumentException("Frame row count must match the space dimensions.");

        if (frameA.ColumnCount != frameB.ColumnCount)
            throw new ArgumentException("Frames must have the same column count.");
    }

    /// <summary>True when ‖B − A‖_F is within the geometric tolerance relative to max(1, ‖A‖_F).</summary>
    /// <param name="frameA">First frame.</param>
    /// <param name="frameB">Second frame, of the same shape.</param>
    private bool FramesAgree(RealMatrix frameA, RealMatrix frameB)
        => (frameB - frameA).FrobeniusNorm() <= Tolerances.Geometric * Math.Max(1.0, frameA.FrobeniusNorm());

    /// <summary>
    /// The standard eigenspace basis of one cluster, as a matrix with orthonormal columns. A normal (block-diagonal)
    /// map uses the Schur vectors of the cluster's blocks. A reorderable cluster uses the leading Schur vectors and the
    /// null space of the shifted reduced block. Otherwise the null space of the shifted full matrix is used. For a
    /// complex cluster the shift is the quadratic form (A − re·I)² + im²·I.
    /// </summary>
    /// <param name="spectrum">The spectral analysis of the matrix.</param>
    /// <param name="cluster">The cluster whose eigenspace is sought.</param>
    /// <param name="scale">The reference size used to set the rank threshold of the reduced block, at least one.</param>
    /// <returns>The basis of the standard eigenspace.</returns>
    private RealMatrix StandardEigenspaceBasis(SpectralAnalysis spectrum, SpectralCluster cluster, double scale)
    {
        var n = spectrum.A.RowCount;
        var isReal = cluster.Im == 0.0;

        // A normal map is diagonalisable, so the Schur vectors of the cluster's blocks are eigenvectors.
        if (spectrum.IsBlockDiagonal)
            return SchurColumns(spectrum, cluster);

        if (cluster.Reorderable && TryLeadingInvariantSubspace(spectrum, cluster, out var leadingBasis, out var t11))
        {
            // Shifted reduced block: T11 − re·I, or its quadratic form for a complex cluster.
            var m = cluster.Multiplicity;
            var shifted = t11 - cluster.Re * DenseMatrix.CreateIdentity(m);
            var p = isReal
                ? shifted
                : shifted * shifted + cluster.Im * cluster.Im * DenseMatrix.CreateIdentity(m);

            // Singular values below this threshold count as zero. It scales with the matrix, squared for a complex pair.
            var threshold = 10.0 * Tolerances.Rank * (isReal ? scale : scale * scale);
            // Map the null-space basis of the reduced block back to the full space.
            return leadingBasis * SmallNullSpaceBasis(p, threshold);
        }

        // Fallback: the null space of the shifted full matrix, or of its quadratic form for a complex cluster.
        var identity = DenseMatrix.CreateIdentity(n);
        var full = spectrum.A - cluster.Re * identity;
        var q = isReal
            ? full
            : full * full + cluster.Im * cluster.Im * identity;

        return q.GetNullSpaceBasis(Tolerances.Rank);
    }

    /// <summary>
    /// Spectral analysis of a real square matrix A. It computes a real Schur decomposition A = Q·T·Qᵀ with T
    /// quasi-upper-triangular, turns each diagonal block into eigenvalue entries, and groups the entries into clusters
    /// of nearby eigenvalues. Two entries are linked when they are within the base tolerance, or within a cube-root
    /// splitting scale 4·(ε·‖A‖·c²)^(1/3), where c is the coupling of their blocks. That scale is the size to which a
    /// perturbed defective structure can split eigenvalues, so a nearly defective eigenvalue stays in one cluster. A
    /// 2×2 block whose complex pair is closer than that scale is treated as a real double eigenvalue. The analysis also
    /// decides whether the Schur form is block-diagonal to within tolerance. Throws ArgumentException for entries that
    /// are NaN or infinite, and InvalidOperationException if the Schur decomposition fails.
    /// </summary>
    /// <param name="linearMap">The square matrix to analyse.</param>
    /// <returns>The spectral analysis.</returns>
    private SpectralAnalysis AnalyzeSpectrum(RealMatrix linearMap)
    {
        var n = linearMap.RowCount;

        var a = DenseMatrix.OfMatrix(linearMap);
        var aNorm = a.FrobeniusNorm();

        // Reject NaN and infinite entries before any decomposition.
        if (!double.IsFinite(aNorm))
            throw new ArgumentException("Matrix contains NaN or infinity.", nameof(linearMap));

        // A zero map is already in Schur form, with no eigenvalue spread to analyse.
        if (aNorm == 0.0)
        {
            return new SpectralAnalysis
            {
                A = a, ANorm = 0.0, T = a, Q = DenseMatrix.CreateIdentity(n), TScale = 0.0,
                Entries = [], Cluster = [], ClusterCount = 0, IsBlockDiagonal = true, BaseTolerance = 0.0
            };
        }

        // Real Schur decomposition A = Q·T·Qᵀ.
        var schur = a.RealSchur(Float64Utils.MachineEpsilon);
        if (!schur.Success)
            throw new InvalidOperationException("Schur decomposition failed!");

        var t = schur.QuasiTriangularMatrix;
        var q = schur.SchurVectors;

        // Largest entry of T, used as a size scale.
        var tScale = 0.0;
        for (var j = 0; j < n; j++)
            for (var i = 0; i < n; i++)
                tScale = Math.Max(tScale, Math.Abs(t[i, j]));

        // Diagonal blocks of T (size 1 or 2) and the starting index of each.
        var sizes = RealSchurReduction.GetElementaryBlockSizes(t);
        var blockCount = sizes.Count;
        var blockStarts = new int[blockCount];
        for (int b = 0, start = 0; b < blockCount; start += sizes[b], b++)
            blockStarts[b] = start;

        // Row coupling (entries to the right of the block) and column coupling (entries above the block) of each block.
        var rowCoupling = new double[blockCount];
        var columnCoupling = new double[blockCount];
        var offBlockSq = 0.0;

        for (var b = 0; b < blockCount; b++)
        {
            var s0 = blockStarts[b];
            var end = s0 + sizes[b];

            var rowSq = 0.0;
            for (var r = s0; r < end; r++)
                for (var c = end; c < n; c++)
                    rowSq += t[r, c] * t[r, c];

            var columnSq = 0.0;
            for (var c = s0; c < end; c++)
                for (var r = 0; r < s0; r++)
                    columnSq += t[r, c] * t[r, c];

            rowCoupling[b] = Math.Sqrt(rowSq);
            columnCoupling[b] = Math.Sqrt(columnSq);
            offBlockSq += rowSq;
        }

        var entries = new List<SpectralEntry>(n);
        var requiresGeneralPath = false;
        var withinBlockNonNormalSq = 0.0;

        // Eigenvalue entries from each diagonal block.
        for (var b = 0; b < blockCount; b++)
        {
            var k = blockStarts[b];

            // A 1×1 block is a real eigenvalue.
            if (sizes[b] == 1)
            {
                entries.Add(new SpectralEntry(k, 1, t[k, k], 0.0, b));
                continue;
            }

            // 2×2 block [[ta, tb], [tc, td]]: its eigenvalues are mid ± sqrt(disc).
            var ta = t[k, k];
            var tb = t[k, k + 1];
            var tc = t[k + 1, k];
            var td = t[k + 1, k + 1];

            var mid = 0.5 * (ta + td);
            var half = 0.5 * (ta - td);
            var disc = half * half + tb * tc;

            if (disc < 0.0)
            {
                // Complex pair. Its departure from normality is (tb + tc)² + (ta − td)², which is zero only for a normal block.
                var skewDeparture = tb + tc;
                withinBlockNonNormalSq += skewDeparture * skewDeparture + (ta - td) * (ta - td);

                var im = Math.Sqrt(-disc);
                // The splitting scale for this block, using its own coupling |tb| + |tc|.
                var withinBlockCoupling = Math.Abs(tb) + Math.Abs(tc);
                var defectSplitting = 4.0 * Math.Cbrt(Float64Utils.MachineEpsilon * aNorm * withinBlockCoupling * withinBlockCoupling);

                // The same test as AreLinked applies to two real eigenvalues of one block, whose distance is 2·im.
                // If the pair is closer than the splitting scale, it is kept as one real double eigenvalue.
                entries.Add(
                    2.0 * im <= defectSplitting
                        ? new SpectralEntry(k, 2, mid, 0.0, b)
                        : new SpectralEntry(k, 2, mid, im, b)
                );
            }
            else
            {
                // Two real eigenvalues. They are not a whole Schur block, so the general path is needed.
                var root = Math.Sqrt(disc);
                entries.Add(new SpectralEntry(-1, 1, mid + root, 0.0, b));
                entries.Add(new SpectralEntry(-1, 1, mid - root, 0.0, b));
                requiresGeneralPath = true;
            }
        }

        // ρ is the largest eigenvalue modulus, and the base tolerance scales with it.
        var rho = 0.0;
        foreach (var e in entries)
            rho = Math.Max(rho, Math.Sqrt(e.Re * e.Re + e.Im * e.Im));

        var baseTolerance = Tolerances.Equivalence * Math.Max(1.0, rho);

        // Clustering: depth-first search over the link graph gives one label per connected group of entries.
        var cluster = new int[entries.Count];
        Array.Fill(cluster, -1);
        var clusterCount = 0;
        var stack = new Stack<int>();

        for (var s = 0; s < entries.Count; s++)
        {
            if (cluster[s] >= 0) continue;

            cluster[s] = clusterCount;
            stack.Push(s);

            while (stack.Count > 0)
            {
                var current = stack.Pop();
                for (var c = 0; c < entries.Count; c++)
                {
                    if (cluster[c] >= 0 || !AreLinked(entries[current], entries[c])) continue;

                    cluster[c] = clusterCount;
                    stack.Push(c);
                }
            }

            clusterCount++;
        }

        // Normality test: skipped when a real 2×2 block exists. Otherwise the form is block-diagonal to within tolerance
        // if the off-block coupling and the within-block departure from normality are both negligible.
        var isBlockDiagonal = false;
        if (!requiresGeneralPath)
        {
            var normalTolerance = Math.Max(1e3 * Float64Utils.MachineEpsilon * n, Tolerances.Equivalence) * Math.Max(aNorm, 1.0);
            isBlockDiagonal = Math.Sqrt(offBlockSq + withinBlockNonNormalSq) <= normalTolerance;
        }

        return new SpectralAnalysis
        {
            A = a, ANorm = aNorm, T = t, Q = q, TScale = tScale,
            Entries = entries, Cluster = cluster, ClusterCount = clusterCount,
            IsBlockDiagonal = isBlockDiagonal, BaseTolerance = baseTolerance
        };

        // Two entries link when they are within the base tolerance, or within the cube-root splitting scale set by
        // the coupling of their blocks: the inner coupling of one block, or the coupling between two different blocks.
        bool AreLinked(SpectralEntry e1, SpectralEntry e2)
        {
            var distance = Math.Max(Math.Abs(e1.Re - e2.Re), Math.Abs(e1.Im - e2.Im));
            if (distance <= baseTolerance)
                return true;

            double coupling;
            if (e1.BlockIndex == e2.BlockIndex)
            {
                var k = blockStarts[e1.BlockIndex];
                coupling = Math.Abs(t[k, k + 1]) + Math.Abs(t[k + 1, k]);
            }
            else
            {
                // The coupling between two blocks is the larger of the row coupling of the earlier block and the column coupling of the later one.
                var (first, second) = e1.BlockIndex < e2.BlockIndex
                    ? (e1.BlockIndex, e2.BlockIndex)
                    : (e2.BlockIndex, e1.BlockIndex);

                coupling = Math.Max(rowCoupling[first], columnCoupling[second]);
            }

            return distance <= 4.0 * Math.Cbrt(Float64Utils.MachineEpsilon * aNorm * coupling * coupling);
        }
    }

    /// <summary>
    /// Stores a basis under an eigenvalue key. A new key receives the basis as an orthonormal subspace. An existing key
    /// receives the new columns appended to its basis, and the subspace is rebuilt without the orthonormal flag.
    /// </summary>
    /// <param name="result">The dictionary being built.</param>
    /// <param name="key">The eigenvalue key.</param>
    /// <param name="basis">The basis columns to store.</param>
    private void AddOrMerge(Dictionary<Complex, GrassmannSubspace> result, Complex key, RealMatrix basis)
    {
        // Merge with the existing basis for this key, or create a new entry.
        if (result.TryGetValue(key, out var existing))
            result[key] = Subspace(existing.GetBasisMatrix().Append(basis), 1.0, assumeOrthonormal: false);
        else
            result[key] = Subspace(basis, 1.0, assumeOrthonormal: true);
    }

    /// <summary>
    /// Builds s·exp(K) for K = Σ wₖ·(u1ₖ·u2ₖᵀ − u2ₖ·u1ₖᵀ), given its orthonormal canonical planes. The rotations in
    /// different planes commute, and each one is the product of two reflections:
    /// exp(w·(u1·u2ᵀ − u2·u1ᵀ)) = H(n₁)·H(n₂) with n₁ = cos(w/4)·u1 − sin(w/4)·u2 and n₂ = cos(w/4)·u1 + sin(w/4)·u2.
    /// The normals are unit vectors for every angle, so the construction is exact up to rounding for any weight.
    /// </summary>
    /// <param name="planes">The canonical planes (u1, u2, w), with u1 and u2 orthonormal and planes mutually orthogonal.</param>
    /// <param name="scale">The scale s of the similitude.</param>
    /// <returns>The similitude with 2·(number of planes) reflections.</returns>
    internal GrassmannSimilitude SimilitudeFromSkewPlanes(IReadOnlyList<(RealVector U1, RealVector U2, double Weight)> planes, double scale)
    {
        ArgumentNullException.ThrowIfNull(planes);

        var normals = new DenseMatrix(Dimensions, 2 * planes.Count);
        var values = normals.Values;

        for (var p = 0; p < planes.Count; p++)
        {
            var (u1, u2, weight) = planes[p];
            if (!double.IsFinite(weight))
                throw new ArgumentException("Plane weight must be finite.", nameof(planes));

            var u1Values = QuadraticSpacesUtils.ValuesOf(u1);
            var u2Values = QuadraticSpacesUtils.ValuesOf(u2);
            var (s, c) = Math.SinCos(0.25 * weight);

            var first = 2 * p * Dimensions;
            var second = first + Dimensions;
            for (var i = 0; i < Dimensions; i++)
            {
                var head = c * u1Values[i];
                var tail = s * u2Values[i];
                values[first + i] = head - tail;
                values[second + i] = head + tail;
            }
        }

        return new GrassmannSimilitude(this, normals, scale);
    }

    /// <summary>
    /// The closed form exp(K) = I + Σₖ [sin wₖ·(u1ₖ·u2ₖᵀ − u2ₖ·u1ₖᵀ) − 2·sin²(wₖ/2)·(u1ₖ·u1ₖᵀ + u2ₖ·u2ₖᵀ)] for a skew
    /// matrix given by its orthonormal canonical planes. The term 1 − cos w is written as 2·sin²(w/2), which has no
    /// cancellation for small angles. The cost is O(p·n²) for p planes.
    /// </summary>
    /// <param name="planes">The canonical planes (u1, u2, w) of K.</param>
    /// <param name="n">The dimension.</param>
    /// <returns>The n × n orthogonal matrix exp(K).</returns>
    internal static DenseMatrix ExpMatrixFromSkewPlanes(IReadOnlyList<(RealVector U1, RealVector U2, double Weight)> planes, int n)
    {
        var result = DenseMatrix.CreateIdentity(n);
        var values = result.Values;

        foreach (var (u1, u2, weight) in planes)
        {
            var a = QuadraticSpacesUtils.ValuesOf(u1);
            var b = QuadraticSpacesUtils.ValuesOf(u2);

            var sine = Math.Sin(weight);
            var halfSine = Math.Sin(0.5 * weight);
            var damping = -2.0 * halfSine * halfSine;

            for (var j = 0; j < n; j++)
            {
                var offset = j * n;
                var aj = a[j];
                var bj = b[j];

                for (var i = 0; i < n; i++)
                    values[offset + i] += sine * (a[i] * bj - b[i] * aj) + damping * (a[i] * aj + b[i] * bj);
            }
        }

        return result;
    }

    /// <summary>
    /// Tests whether an orthogonal matrix lies in the image of the exponential map. SO(n) is connected, so this holds
    /// exactly when the determinant is positive.
    /// </summary>
    /// <param name="isometry">A square matrix to be tested.</param>
    /// <returns>True when the matrix is n × n with positive determinant.</returns>
    /// <exception cref="ArgumentNullException">Thrown when isometry is null.</exception>
    internal bool IsIsometryInExpImage(RealMatrix isometry)
    {
        ArgumentNullException.ThrowIfNull(isometry);

        if (isometry.RowCount != Dimensions || isometry.ColumnCount != Dimensions)
            return false;

        return DenseMatrix.OfMatrix(isometry).Determinant() > 0.0;
    }

    /// <summary>Reports whether the space is valid. The identity metric is valid for every dimension.</summary>
    /// <returns>Always true.</returns>
    public bool IsValid()
    {
        return true;
    }

    /// <summary>
    /// Tests whether another space has the same metric. Two identity metrics are equal exactly when their dimensions match.
    /// </summary>
    /// <param name="metric">The other space.</param>
    /// <returns>True when both spaces have the same number of dimensions.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsSameMetric(GrassmannSpace metric)
    {
        return Dimensions == metric.Dimensions;
    }

    /// <summary>Returns a new identity matrix equal to M.</summary>
    /// <returns>A new n × n identity matrix.</returns>
    public RealMatrix GetMetricMatrix()
    {
        return RealMatrix.Build.DiagonalIdentity(Dimensions);
    }

    /// <summary>Returns a new identity matrix equal to M⁻¹ = M⁺.</summary>
    /// <returns>A new n × n identity matrix.</returns>
    public RealMatrix GetMetricMatrixInverse()
    {
        return RealMatrix.Build.DiagonalIdentity(Dimensions);
    }

    /// <summary>
    /// Sign that the reversion of a grade-n element carries. The unit pseudoscalar I satisfies I·Ĩ = det M = 1, so
    /// I⁻¹ = Ĩ = ±I and this value is the factor that turns the undual into the dual.
    /// </summary>
    /// <returns>−1 when the reversion of grade n is negative, otherwise +1.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double InversePseudoscalarWeight()
    {
        return Dimensions.ReverseIsNegativeOfGrade() ? -1.0 : 1.0;
    }

    /// <summary>Squared norm ‖v‖² = vᵀv.</summary>
    /// <param name="v">The vector.</param>
    /// <returns>The squared norm, which is non-negative and zero only for the zero vector.</returns>
    public double NormSquared(RealVector v)
        => InnerProduct(v, v);

    /// <summary>Inner product ⟨u, v⟩ = uᵀv, the ordinary dot product, evaluated in the fixed summation order.</summary>
    /// <param name="u">The first vector.</param>
    /// <param name="v">The second vector. Must have the same length as u.</param>
    /// <returns>The dot product of u and v.</returns>
    /// <exception cref="ArgumentNullException">Thrown when u or v is null.</exception>
    /// <exception cref="ArgumentException">Thrown when either vector's length differs from Dimensions.</exception>
    public double InnerProduct(RealVector u, RealVector v)
    {
        ArgumentNullException.ThrowIfNull(u);
        ArgumentNullException.ThrowIfNull(v);

        if (u.Count != Dimensions || v.Count != Dimensions)
            throw new ArgumentException("Vector dimension mismatch.");

        return QuadraticSpacesUtils.Dot(QuadraticSpacesUtils.ValuesOf(u), QuadraticSpacesUtils.ValuesOf(v));
    }

    /// <summary>Squared distance ‖u − v‖² between two points.</summary>
    /// <param name="u">The first point.</param>
    /// <param name="v">The second point. Must have the same length as u.</param>
    /// <returns>The squared Euclidean distance between u and v.</returns>
    /// <exception cref="ArgumentNullException">Thrown when u or v is null.</exception>
    /// <exception cref="ArgumentException">Thrown when either vector's length differs from Dimensions.</exception>
    public double DistanceSquared(RealVector u, RealVector v)
    {
        ArgumentNullException.ThrowIfNull(u);
        ArgumentNullException.ThrowIfNull(v);

        if (u.Count != Dimensions || v.Count != Dimensions)
            throw new ArgumentException("Vector dimension mismatch.");

        // Small vectors use stack memory for the difference, larger ones use the heap
        Span<double> w = Dimensions <= QuadraticSpacesUtils.StackAllocThreshold ? stackalloc double[Dimensions] : new double[Dimensions];

        QuadraticSpacesUtils.Difference(QuadraticSpacesUtils.ValuesOf(u), QuadraticSpacesUtils.ValuesOf(v), w);

        return QuadraticSpacesUtils.Dot(w, w);
    }

    /// <summary>Metric distance between two points, √|⟨u − v, u − v⟩|.</summary>
    /// <param name="u">First point of length n.</param>
    /// <param name="v">Second point of length n.</param>
    /// <returns>The non-negative distance.</returns>
    public double Distance(RealVector u, RealVector v)
    {
        return DistanceSquared(u, v).SqrtOfAbs();
    }

    /// <summary>Metric norm √|⟨v, v⟩| of a vector.</summary>
    /// <param name="v">Vector of length n.</param>
    /// <returns>The non-negative norm of v.</returns>
    public double Norm(RealVector v)
    {
        return Math.Sqrt(Math.Abs(NormSquared(v)));
    }

    /// <summary>
    /// True when v is null (isotropic). For the identity metric ⟨v, v⟩ = ‖v‖², so only the zero vector is null; a
    /// vector whose norm is at most the zero tolerance is treated as zero.
    /// </summary>
    /// <param name="v">Vector of length n.</param>
    /// <returns>True when ‖v‖ is at most the zero tolerance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when v is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the length of v differs from Dimensions.</exception>
    public bool IsNullVector(RealVector v)
    {
        ArgumentNullException.ThrowIfNull(v);

        if (v.Count != Dimensions)
            throw new ArgumentException("Vector dimension mismatch.");

        // The overflow-safe norm avoids a spurious "null" answer for vectors whose squared norm underflows.
        return QuadraticSpacesUtils.SafeNorm(QuadraticSpacesUtils.ValuesOf(v)) <= Tolerances.Zero;
    }

    /// <summary>Standard basis vector e_i in the coordinates of this space. Its metric norm is ⟨e_i, e_i⟩ = M_ii.</summary>
    /// <param name="i">Zero-based index, from 0 to n − 1.</param>
    /// <returns>A sparse vector of length n with a single 1 at position i.</returns>
    /// <exception>ArgumentOutOfRangeException: Thrown when <paramref name="i"/> is outside 0 to n − 1.</exception>
    public RealVector BasisVector(int i)
    {
        if (i < 0 || i >= Dimensions)
            throw new ArgumentOutOfRangeException(nameof(i));

        return RealVector.Build.SparseOfIndexed(
            Dimensions,
            [(i, 1)]
        );
    }

    /// <summary>Two-column matrix whose columns are the standard basis vectors e_i and e_j.</summary>
    /// <param name="i">Zero-based index of the first column vector.</param>
    /// <param name="j">Zero-based index of the second column vector.</param>
    /// <returns>A sparse n × 2 matrix with columns e_i and e_j.</returns>
    /// <exception>ArgumentOutOfRangeException: Thrown when <paramref name="i"/> or <paramref name="j"/> is outside 0 to n − 1.</exception>
    public RealMatrix BasisColumnVectors(int i, int j)
    {
        if (i < 0 || i >= Dimensions)
            throw new ArgumentOutOfRangeException(nameof(i));

        if (j < 0 || j >= Dimensions)
            throw new ArgumentOutOfRangeException(nameof(j));

        return RealMatrix.Build.SparseOfIndexed(
            Dimensions,
            2,
            [(i, 0, 1d), (j, 1, 1d)]
        );
    }

    /// <summary>Matrix whose columns are the standard basis vectors selected by an index list.</summary>
    /// <param name="indexList">Zero-based indices of the basis vectors, in column order. Repeats are allowed.</param>
    /// <returns>A sparse n × k matrix with column c equal to e_(indexList[c]), where k is the list length.</returns>
    /// <exception>ArgumentOutOfRangeException: Thrown when an index is outside 0 to n − 1.</exception>
    public RealMatrix BasisColumnVectors(params int[] indexList)
    {
        if (indexList.Any(i => i < 0 || i >= Dimensions))
            throw new ArgumentOutOfRangeException(nameof(indexList));

        return RealMatrix.Build.SparseOfIndexed(
            Dimensions,
            indexList.Length,
            indexList.Select((row, col) => (row, col, 1d))
        );
    }

    /// <summary>Concatenates the bases of several subspaces of this space into one matrix, in argument order.</summary>
    /// <param name="subspaces">Subspaces of this space. At least one is required, and each must have n as its ambient dimension.</param>
    /// <returns>A dense n × (sum of subspace dimensions) matrix whose columns are the basis vectors of each subspace in turn.</returns>
    /// <exception>ArgumentException: Thrown when no subspace is given or a subspace has a different ambient dimension.</exception>
    public DenseMatrix ConcatenateBases(params GrassmannSubspace[] subspaces)
    {
        if (subspaces == null || subspaces.Length == 0)
            throw new ArgumentException("At least one subspace is required.", nameof(subspaces));

        // Check the ambient dimension of every subspace and total the number of basis columns.
        var totalCols = 0;
        foreach (var s in subspaces)
        {
            if (s.SpaceDimensions != Dimensions)
                throw new ArgumentException("All subspaces must belong to the same ambient space.");
            totalCols += s.SubspaceDimensions;
        }

        var combined = new DenseMatrix(Dimensions, totalCols);
        var col = 0;

        // Copy each subspace basis into its column block. Dense bases are copied as raw arrays.
        foreach (var s in subspaces)
        {
            var k = s.SubspaceDimensions;
            if (k == 0) continue;

            if (s.BasisMatrix is DenseMatrix denseSrc && combined.Values != null)
            {
                var src = denseSrc.Values;
                var dst = combined.Values;
                for (var c = 0; c < k; c++)
                    Array.Copy(src, c * Dimensions, dst, (col + c) * Dimensions, Dimensions);
            }
            else
            {
                combined.SetSubMatrix(0, col, s.BasisMatrix);
            }

            col += k;
        }

        return combined;
    }

    /// <summary>Creates the grade-0 subspace (a scalar) with the given weight and no basis vectors.</summary>
    /// <param name="weight">The weight of the scalar subspace.</param>
    /// <returns>A subspace with a zero-column basis matrix of size n × 0.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace Scalar(double weight = 1)
    {
        return new GrassmannSubspace(
            this,
            new DenseMatrix(Dimensions, 0),
            weight,
            true
        );
    }

    /// <summary>Creates the grade-n subspace, which is the whole space, with the given weight.</summary>
    /// <param name="weight">The weight of the pseudoscalar.</param>
    /// <returns>A subspace whose basis is the identity matrix.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace Pseudoscalar(double weight = 1)
    {
        return new GrassmannSubspace(
            this,
            DenseMatrix.CreateIdentity(Dimensions),
            weight,
            true
        );
    }

    /// <summary>Creates a subspace spanned by the columns of the given basis matrix.</summary>
    /// <param name="basisVectors">An n × k matrix whose columns are the spanning vectors.</param>
    /// <param name="weight">The weight of the subspace.</param>
    /// <param name="assumeOrthonormal">True when the columns are already orthonormal, so they are stored unchanged.</param>
    /// <returns>The subspace spanned by the columns of basisVectors.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace Subspace(RealMatrix basisVectors, double weight = 1, bool assumeOrthonormal = false)
    {
        return new GrassmannSubspace(
            this, basisVectors, weight, assumeOrthonormal
        );
    }

    /// <summary>
    /// Builds a subspace from a sequence of vectors, each of which becomes one column of the basis matrix.
    /// </summary>
    /// <param name="vectors">The basis vectors, in order.</param>
    /// <param name="weight">The scalar factor of the blade.</param>
    /// <param name="assumeOrthonormal">True if the vectors are known to be orthonormal.</param>
    /// <returns>The subspace of those vectors.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace Subspace(IEnumerable<RealVector> vectors, double weight = 1.0, bool assumeOrthonormal = false)
    {
        var matrix = DenseMatrix.Build.DenseOfColumnVectors(vectors);
        return Subspace(matrix, weight, assumeOrthonormal);
    }

    /// <summary>
    /// Builds the subspace of a homogeneous multivector that is given as blade coefficients keyed by index sets. Each
    /// key lists the basis indices of one blade. Terms with negligible coefficients are ignored, and the remaining
    /// terms must all have the same grade. Input with no non-zero term gives the zero scalar. Grade 0 gives a scalar,
    /// grade 1 a vector, and the top grade the pseudoscalar. Any other grade gives a basis whose Plücker coordinates
    /// are the coefficients divided by the largest term, with that term as the weight. Throws ArgumentNullException
    /// for a null dictionary, and ArgumentException for an index outside the space or for mixed grades.
    /// </summary>
    /// <param name="bladeTerms">Map from index sets to blade coefficients.</param>
    /// <returns>The subspace of the multivector.</returns>
    public GrassmannSubspace Subspace(IReadOnlyDictionary<IndexSet, double> bladeTerms)
    {
        if (bladeTerms is null)
            throw new ArgumentNullException(nameof(bladeTerms));

        var tol = Tolerances.Zero;

        var terms = new List<KeyValuePair<IndexSet, double>>(bladeTerms.Count);
        var k = -1;

        // Keep the non-negligible terms, and check their indices and grades.
        foreach (var kv in bladeTerms)
        {
            if (Math.Abs(kv.Value) <= tol)
                continue;

            var idxSet = kv.Key;

            if (idxSet.LastIndex >= Dimensions)
                throw new ArgumentException(
                    $"IndexSet {idxSet} contains indices outside the valid range [0, {Dimensions - 1}].",
                    nameof(bladeTerms));

            var grade = idxSet.Count;
            if (k < 0)
                k = grade;
            else if (grade != k)
                throw new ArgumentException(
                    $"Mixed-grade multivectors are not supported. Expected grade {k}, found grade {grade}.",
                    nameof(bladeTerms));

            terms.Add(kv);
        }

        // No non-negligible term: the zero scalar.
        if (terms.Count == 0)
            return ScalarZero();

        // Grade 0: the scalar is the sum of the coefficients.
        if (k == 0)
        {
            var scalar = 0.0;
            foreach (var (_, coeff) in terms)
                scalar += coeff;

            return Scalar(scalar);
        }

        // Pivot: the term of largest magnitude. Its coefficient becomes the weight, and its index set fixes the identity rows.
        var pivot = terms[0];
        var maxAbs = Math.Abs(pivot.Value);

        for (var i = 1; i < terms.Count; i++)
        {
            var abs = Math.Abs(terms[i].Value);
            if (abs > maxAbs)
            {
                maxAbs = abs;
                pivot = terms[i];
            }
        }

        var pS = pivot.Value;
        var S = pivot.Key;

        if (maxAbs <= tol)
            return ScalarZero();

        // Grade 1: the components of the vector are its coefficients.
        if (k == 1)
        {
            var vector = RealVector.Build.Dense(Dimensions);
            foreach (var (idxSet, coeff) in terms)
                vector[idxSet[0]] = coeff;

            return Vector(vector);
        }

        // Top grade: the blade is a multiple of the pseudoscalar.
        if (k == Dimensions)
        {
            return Pseudoscalar(pS);
        }

        // Intermediate grades: a basis with identity rows at the pivot indices.
        var basis = new DenseMatrix(Dimensions, k);
        var sArray = k <= 128 ? stackalloc int[k] : new int[k];
        for (var i = 0; i < k; i++)
            sArray[i] = S[i];

        for (var c = 0; c < k; c++)
            basis[sArray[c], c] = 1.0;

        // Fast path: index sets of spaces up to 64 dimensions are handled as 64-bit masks.
        if (Dimensions <= 64 && S.IsUInt64Set)
        {
            var sBits = S.ToUInt64();

            for (var r = 0; r < Dimensions; r++)
            {
                // Pivot rows already hold the identity entries.
                if ((sBits & (1UL << r)) != 0)
                    continue;

                var maskBelowR = (1UL << r) - 1;

                for (var c = 0; c < k; c++)
                {
                    // The term in which pivot index s_c is replaced by r.
                    var s_c = sArray[c];
                    var tBits = (sBits & ~(1UL << s_c)) | (1UL << r);
                    var T = IndexSet.CreateFromUInt64Pattern(tBits);

                    // Sign: the number of other pivot indices below r sets the parity of moving r into sorted position.
                    var j = BitOperations.PopCount(sBits & maskBelowR);
                    if (s_c < r) j--;

                    var sign = ((c - j) & 1) == 0 ? 1.0 : -1.0;
                    var pT = bladeTerms.GetValueOrDefault(T, 0.0);

                    basis[r, c] = sign * pT / pS;
                }
            }
        }
        else
        {
            // General path: the same entries, computed with index-set operations.
            for (var r = 0; r < Dimensions; r++)
            {
                if (S.SetContains(r))
                    continue;

                for (var c = 0; c < k; c++)
                {
                    // The term in which pivot index s_c is replaced by r.
                    var s_c = sArray[c];
                    var T = S.TryRemove(s_c).TryInsert(r);

                    // Sign: the number of other pivot indices below r sets the parity of moving r into sorted position.
                    var j = 0;
                    for (var i = 0; i < k; i++)
                    {
                        if (i == c) continue;
                        if (sArray[i] < r) j++;
                    }

                    var sign = ((c - j) & 1) == 0 ? 1.0 : -1.0;
                    var pT = bladeTerms.GetValueOrDefault(T, 0.0);

                    basis[r, c] = sign * pT / pS;
                }
            }
        }

        return Subspace(basis, pS, assumeOrthonormal: false);
    }

    /// <summary>
    /// Builds a subspace from a rectangular array in which each row is one basis vector.
    /// </summary>
    /// <param name="vectors">The basis vectors, one per row.</param>
    /// <param name="weight">The scalar factor of the blade.</param>
    /// <param name="assumeOrthonormal">True if the rows are known to be orthonormal.</param>
    /// <returns>The subspace of those vectors.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace SubspaceFromRows(double[,] vectors, double weight = 1.0, bool assumeOrthonormal = false)
    {
        var matrix = DenseMatrix.Build.DenseOfArray(vectors).Transpose();
        return Subspace(matrix, weight, assumeOrthonormal);
    }

    /// <summary>
    /// Builds a subspace from a rectangular array in which each column is one basis vector.
    /// </summary>
    /// <param name="vectors">The basis vectors, one per column.</param>
    /// <param name="weight">The scalar factor of the blade.</param>
    /// <param name="assumeOrthonormal">True if the columns are known to be orthonormal.</param>
    /// <returns>The subspace of those vectors.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace SubspaceFromColumns(double[,] vectors, double weight = 1.0, bool assumeOrthonormal = false)
    {
        var matrix = DenseMatrix.Build.DenseOfArray(vectors);
        return Subspace(matrix, weight, assumeOrthonormal);
    }

    /// <summary>The zero scalar: the grade-0 subspace with weight zero.</summary>
    /// <returns>The scalar subspace with weight zero.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace ScalarZero()
    {
        return Scalar(0);
    }

    /// <summary>
    /// The vector subspace of a given Grassmann vector. The basis is the unit direction of the vector, and the
    /// weight is the given weight times the Grassmann length, so the subspace equals weight·v.
    /// </summary>
    /// <param name="vector">The vector, whose length must equal the space dimension.</param>
    /// <param name="weight">A factor multiplying the vector.</param>
    /// <returns>The grade-1 subspace of the vector, or the zero vector when its length is at most the zero tolerance.</returns>
    public GrassmannSubspace Vector(RealVector vector, double weight = 1d)
    {
        var n = vector.Count;
        // Grassmann length of the input.
        var norm = vector.L2Norm();

        // A zero vector has no direction, so it gives the zero vector subspace.
        if (norm <= Tolerances.Zero)
            return VectorZero();

        // Unit direction, computed with one reciprocal of the length. Dense storage is read directly.
        var basisMatrix = new DenseMatrix(n, 1);
        var dst = basisMatrix.Values;
        var invNorm = 1.0 / norm;

        if (vector is DenseVector { Values: not null } dv)
        {
            var src = dv.Values;
            for (var i = 0; i < n; i++)
                dst[i] = src[i] * invNorm;
        }
        else
        {
            for (var i = 0; i < n; i++)
                dst[i] = vector[i] * invNorm;
        }

        // The unit direction is the orthonormal basis; the length is carried by the weight.
        return Subspace(
            basisMatrix,
            weight * norm,
            assumeOrthonormal: true
        );
    }

    /// <summary>The zero vector: a grade-1 subspace with no basis columns and weight zero.</summary>
    /// <returns>The zero vector subspace.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace VectorZero()
    {
        return Subspace(
            new DenseMatrix(Dimensions, 0),
            0.0,
            true
        );
    }

    /// <summary>
    /// The vector subspace whose leading coordinates are the given values. Trailing coordinates that are not given
    /// are zero. Throws InvalidOperationException if more values than the space dimension are given.
    /// </summary>
    /// <param name="vector">Coordinates in the standard basis. There may be at most Dimensions of them.</param>
    /// <returns>The grade-1 subspace of the vector.</returns>
    public GrassmannSubspace Vector(params double[] vector)
    {
        var m = vector.Length;

        // More coordinates than the space has dimensions cannot be represented.
        if (m > Dimensions)
            throw new InvalidOperationException($"Vector dimension ({m}) cannot exceed space dimension ({Dimensions}).");

        // Full-length input is used directly.
        if (m == Dimensions)
            return Vector(RealVector.Build.DenseOfArray(vector));

        // No coordinates give the zero vector.
        if (m == 0)
            return Vector(RealVector.Build.Dense(Dimensions));

        // Pad the given coordinates with zeros up to the space dimension.
        var storage = new double[Dimensions];
        Array.Copy(vector, storage, m);
        return Vector(RealVector.Build.Dense(storage));
    }

    /// <summary>The subspace of the i-th basis vector, with the given weight.</summary>
    /// <param name="i">Index of the basis vector, counted from zero.</param>
    /// <param name="weight">The weight of the subspace.</param>
    /// <returns>The grade-1 basis subspace.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace BasisSubspace(int i, double weight = 1D)
    {
        return Subspace(
            BasisVector(i).ToColumnMatrix(),
            weight,
            true
        );
    }

    /// <summary>
    /// The subspace spanned by the i-th and j-th basis vectors, which is the blade of those two vectors, with the given weight.
    /// </summary>
    /// <param name="i">Index of the first basis vector.</param>
    /// <param name="j">Index of the second basis vector.</param>
    /// <param name="weight">The weight of the blade.</param>
    /// <returns>The subspace of the two basis vectors.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace BasisSubspace(int i, int j, double weight = 1)
    {
        return Subspace(
            BasisColumnVectors(i, j),
            weight,
            true
        );
    }

    /// <summary>
    /// The subspace spanned by the listed basis vectors, which is their wedge product, with weight 1.
    /// </summary>
    /// <param name="indexList">Indices of the basis vectors, counted from zero.</param>
    /// <returns>The basis blade of the listed vectors.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace BasisSubspace(params int[] indexList)
    {
        return Subspace(
            BasisColumnVectors(indexList),
            1d,
            true
        );
    }

    /// <summary>
    /// Enumerates the basis blades of every grade, from grade 0 up to the space dimension, in grade order.
    /// </summary>
    /// <returns>A sequence of all basis blades.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IEnumerable<GrassmannSubspace> BasisSubspaces()
    {
        for (var grade = 0; grade <= Dimensions; grade++)
            foreach (var basisSubspace in BasisSubspaces(grade))
                yield return basisSubspace;
    }

    /// <summary>
    /// Enumerates the basis blades of one grade. A grade outside 0 to the space dimension yields nothing. Grade 0
    /// yields the scalar, grade 1 yields the basis vectors, and the top grade yields the pseudoscalar. Every other
    /// grade yields one blade for each combination of distinct basis indices of that size, in combination order.
    /// </summary>
    /// <param name="grade">The grade of the blades.</param>
    /// <returns>A sequence of the basis blades of that grade.</returns>
    public IEnumerable<GrassmannSubspace> BasisSubspaces(int grade)
    {
        // Grades outside the space have no blades.
        if (grade < 0 || grade > Dimensions) yield break;

        if (grade == 0)
        {
            yield return Scalar();
            yield break;
        }

        if (grade == 1)
        {
            for (var i = 0; i < Dimensions; i++)
                yield return BasisSubspace(i);

            yield break;
        }

        if (grade == Dimensions)
        {
            yield return Pseudoscalar();
            yield break;
        }

        // Every other grade: all combinations of distinct indices from the range of the space.
        var indexListCombinations =
            Dimensions.GetRange().ToArray().GetCombinationsDistinct(grade);

        foreach (var indexList in indexListCombinations)
            yield return BasisSubspace(indexList);
    }

    /// <summary>
    /// The bivector subspace of the plane spanned by two vectors, u ∧ v, with the given weight. The two vectors are
    /// the columns of a basis matrix and are not orthonormalised.
    /// </summary>
    /// <param name="vector1">The first vector u of the plane.</param>
    /// <param name="vector2">The second vector v of the plane.</param>
    /// <param name="weight">The weight of the bivector.</param>
    /// <returns>The grade-2 subspace of the plane.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace BivectorSubspace(RealVector vector1, RealVector vector2, double weight = 1)
    {
        return Subspace(
            RealMatrix.Build.DenseOfColumnVectors(vector1, vector2),
            weight
        );
    }

    /// <summary>
    /// The bivector subspace of the plane spanned by two vectors, u ∧ v, with the given weight. The two vectors are
    /// the columns of a basis matrix and are not orthonormalised.
    /// </summary>
    /// <param name="vector1">The first vector u of the plane.</param>
    /// <param name="vector2">The second vector v of the plane.</param>
    /// <param name="weight">The weight of the bivector.</param>
    /// <returns>The grade-2 subspace of the plane.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace BivectorSubspace(double[] vector1, double[] vector2, double weight = 1)
    {
        return Subspace(
            RealMatrix.Build.DenseOfColumnArrays(vector1, vector2),
            weight
        );
    }

    /// <summary>
    /// The bivector of a two-dimensional space with the given coefficient, which is the pseudoscalar of the plane.
    /// Throws InvalidOperationException if the space is not two-dimensional.
    /// </summary>
    /// <param name="xy">The coefficient of the bivector of the two basis vectors.</param>
    /// <returns>The pseudoscalar subspace with weight xy.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace BivectorSubspace2D(double xy)
    {
        if (Dimensions != 2)
            throw new InvalidOperationException();

        return Pseudoscalar(xy);
    }

    /// <summary>
    /// The bivector subspace of a two-dimensional space for a two-dimensional bivector value, taken from its xy
    /// coefficient. Throws InvalidOperationException if the space is not two-dimensional.
    /// </summary>
    /// <param name="bv">The two-dimensional bivector value.</param>
    /// <returns>The pseudoscalar subspace with the weight of the bivector's xy coefficient.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace BivectorSubspace2D(LinFloat64Bivector2D bv)
    {
        if (Dimensions != 2)
            throw new InvalidOperationException();

        return Pseudoscalar(bv.Xy.ScalarValue);
    }

    /// <summary>
    /// The bivector subspace of a three-dimensional space with the given coefficients on the three basis pairs. The
    /// plane is the one orthogonal to the Hodge dual vector (yz, −xz, xy) of the bivector. Throws
    /// InvalidOperationException if the space is not three-dimensional.
    /// </summary>
    /// <param name="xy">The coefficient of the bivector on the first and second basis vectors.</param>
    /// <param name="xz">The coefficient of the bivector on the first and third basis vectors.</param>
    /// <param name="yz">The coefficient of the bivector on the second and third basis vectors.</param>
    /// <returns>The hyperplane subspace whose normal is the Hodge dual of the bivector.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace BivectorSubspace3D(double xy, double xz, double yz)
    {
        if (Dimensions != 3)
            throw new InvalidOperationException();

        // Hodge dual of the bivector, as a vector.
        var normalVector = RealVector.Build.DenseOfArray([yz, -xz, xy]);

        return HyperplaneFromNormal(normalVector);
    }

    /// <summary>
    /// The bivector subspace of a three-dimensional space for a three-dimensional bivector value. The plane is the one
    /// orthogonal to the Hodge dual vector (Yz, −Xz, Xy) of the bivector. Throws InvalidOperationException if the space
    /// is not three-dimensional.
    /// </summary>
    /// <param name="bv">The three-dimensional bivector value.</param>
    /// <returns>The hyperplane subspace whose normal is the Hodge dual of the bivector.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace BivectorSubspace3D(LinFloat64Bivector3D bv)
    {
        if (Dimensions != 3)
            throw new InvalidOperationException();

        // Hodge dual of the bivector, as a vector.
        var normalVector = RealVector.Build.DenseOfArray([bv.Yz, -bv.Xz, bv.Xy]);

        return HyperplaneFromNormal(normalVector);
    }

    /// <summary>
    /// The bivector subspace of a skew-symmetric matrix B that must be simple, that is, the coefficient matrix of a
    /// single plane. The result is B = w·(u ∧ v), with u and v orthonormal and the weight w = uᵀBv. A zero matrix
    /// gives the grade-2 subspace of the first two basis vectors with weight zero. Throws ArgumentNullException for a
    /// null matrix, ArgumentException if the matrix is not square of the space dimension, is not skew-symmetric, or is
    /// not simple, and InvalidOperationException if the space has fewer than two dimensions.
    /// </summary>
    /// <param name="bivectorMatrix">The square coefficient matrix of the bivector.</param>
    /// <returns>The grade-2 subspace of the plane of the bivector, with weight w.</returns>
    public GrassmannSubspace BivectorSubspaceFromMatrix(RealMatrix bivectorMatrix)
    {
        ArgumentNullException.ThrowIfNull(bivectorMatrix);

        // The matrix must be square with the space dimension, and the space must have at least two dimensions.
        if (bivectorMatrix.RowCount != Dimensions || bivectorMatrix.ColumnCount != Dimensions)
            throw new ArgumentException($"Bivector matrix must be a square matrix of ambient dimension ({Dimensions}x{Dimensions}).", nameof(bivectorMatrix));

        if (Dimensions < 2)
            throw new InvalidOperationException("A bivector requires at least two dimensions.");

        // A bivector coefficient matrix must be skew-symmetric.
        var values = QuadraticSpacesUtils.ColumnMajorValuesOf(bivectorMatrix);
        if (!QuadraticSpacesUtils.IsNearSkewSymmetric(values, Dimensions, Tolerances.Zero))
            throw new ArgumentException("Bivector matrix must be skew-symmetric.", nameof(bivectorMatrix));

        // Pivot: the entry of largest magnitude above the diagonal. Its row r and column c pick out the plane.
        var maxVal = 0.0;
        var r = -1;
        var c = -1;
        for (var j = 1; j < Dimensions; j++)
        {
            var colOffset = j * Dimensions;
            for (var i = 0; i < j; i++)
            {
                var absVal = Math.Abs(values[colOffset + i]);
                if (absVal > maxVal)
                {
                    maxVal = absVal;
                    r = i;
                    c = j;
                }
            }
        }

        // A zero matrix has no plane, so return the zero blade.
        if (maxVal <= Tolerances.Zero)
            return BasisSubspace(0, 1, 0.0);

        // Columns r and c of B both lie in the plane, and they are independent because the pivot is nonzero.
        var basisMatrix = new DenseMatrix(Dimensions, 2);
        var basis = basisMatrix.Values;
        Array.Copy(values, r * Dimensions, basis, 0, Dimensions);
        Array.Copy(values, c * Dimensions, basis, Dimensions, Dimensions);

        var first = basis.AsSpan(0, Dimensions);
        var second = basis.AsSpan(Dimensions, Dimensions);

        // First basis vector: normalise column r.
        var normU = Math.Sqrt(QuadraticSpacesUtils.Dot(first, first));
        for (var i = 0; i < Dimensions; i++) first[i] /= normU;

        // Second basis vector: remove its component along the first, in two passes for numerical orthogonality.
        for (var pass = 0; pass < 2; pass++)
        {
            var dot = QuadraticSpacesUtils.Dot(first, second);
            for (var i = 0; i < Dimensions; i++) second[i] -= dot * first[i];
        }

        // Normalise the remainder. A zero remainder means the two columns were dependent, which is rejected.
        var normV = Math.Sqrt(QuadraticSpacesUtils.Dot(second, second));
        if (!(normV > 0.0))
            throw new ArgumentException("Bivector matrix is numerically degenerate.", nameof(bivectorMatrix));
        for (var i = 0; i < Dimensions; i++) second[i] /= normV;

        // Weight w = uᵀ·B·v, computed as u dotted with B·v.
        var bv = new double[Dimensions];
        for (var i = 0; i < Dimensions; i++)
        {
            var sum = 0.0;
            for (var j = 0; j < Dimensions; j++)
                sum += values[j * Dimensions + i] * second[j];
            bv[i] = sum;
        }
        var weight = QuadraticSpacesUtils.Dot(first, bv);

        // Simplicity test: B must equal w·(u vᵀ − v uᵀ). Accumulate the squared residual and the squared norm of B.
        var residualSq = 0.0;
        var normSq = 0.0;
        for (var j = 0; j < Dimensions; j++)
        {
            for (var i = 0; i < Dimensions; i++)
            {
                var b = values[j * Dimensions + i];
                var d = b - weight * (first[i] * second[j] - second[i] * first[j]);
                residualSq += d * d;
                normSq += b * b;
            }
        }

        // The relative residual must be within the geometric tolerance, or the rounding level scaled by the dimension.
        if (!(Math.Sqrt(residualSq) <= Math.Max(Tolerances.Geometric, 64.0 * QuadraticSpacesUtils.MachineEpsilon * Dimensions) * Math.Sqrt(normSq)))
            throw new ArgumentException("Bivector matrix is not simple (not a 2-blade); it cannot be represented by a subspace.", nameof(bivectorMatrix));

        return Subspace(basisMatrix, weight, assumeOrthonormal: true);
    }

    /// <summary>
    /// The pseudoscalar subspace of a three-dimensional space, with the weight of a trivector value. Throws
    /// InvalidOperationException if the space is not three-dimensional.
    /// </summary>
    /// <param name="tv">The three-dimensional trivector value.</param>
    /// <returns>The pseudoscalar subspace with the trivector's coefficient as its weight.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace Trivector3D(LinFloat64Trivector3D tv)
    {
        if (Dimensions != 3)
            throw new InvalidOperationException();

        return Pseudoscalar(tv.Scalar123);
    }

    /// <summary>
    /// The hyperplane (grade n − 1 subspace) orthogonal to a Grassmann normal vector, with weight equal to the given
    /// weight times the length of the normal. The basis is the first n − 1 columns of a Householder reflection that
    /// maps the unit normal to a multiple of the last basis vector. Those columns are orthonormal and orthogonal to the
    /// normal. A zero normal gives a zero-weight subspace of the first n − 1 basis vectors.
    /// </summary>
    /// <param name="normal">The normal vector of the hyperplane, in Grassmann coordinates.</param>
    /// <param name="weight">A factor multiplying the length of the normal.</param>
    /// <returns>The hyperplane subspace.</returns>
    public GrassmannSubspace HyperplaneFromNormal(RealVector normal, double weight = 1d)
    {
        var normMagnitude = normal.L2Norm();

        // A zero normal defines no hyperplane, so return a zero-weight subspace.
        if (normMagnitude < Tolerances.Zero)
        {
            var fallbackBasis = RealMatrix.Build.DenseIdentity(Dimensions, Dimensions).SubMatrix(0, Dimensions, 0, Dimensions - 1);
            return Subspace(fallbackBasis, 0.0, true);
        }

        // The length of the normal goes into the weight, and u is the unit normal.
        var finalWeight = weight * normMagnitude;
        var u = normal / normMagnitude;

        // Householder vector v = u + sign·e_last. The sign follows u's last component, which avoids cancellation.
        var sign = u[Dimensions - 1] >= 0.0 ? 1.0 : -1.0;
        var v = u.Clone();
        v[Dimensions - 1] += sign;

        var vSqNorm = v.L2Norm();
        vSqNorm *= vSqNorm;

        var basisData = new double[Dimensions * (Dimensions - 1)];

        // Householder reflection I − 2·v·vᵀ/‖v‖². It maps u to a multiple of the last basis vector, so its first n − 1
        // columns are orthonormal and orthogonal to u. The sign is applied to column 0 only.
        for (var j = 0; j < Dimensions - 1; j++)
        {
            var colSign = (j == 0) ? sign : 1.0;

            for (var i = 0; i < Dimensions; i++)
            {
                var delta = (i == j) ? 1.0 : 0.0;
                var h_ij = delta - (2.0 * v[i] * v[j]) / vSqNorm;

                basisData[j * Dimensions + i] = h_ij * colSign;
            }
        }

        var basisMatrix = RealMatrix.Build.Dense(Dimensions, Dimensions - 1, basisData);

        return Subspace(basisMatrix, finalWeight, assumeOrthonormal: true);
    }
    
    /// <summary>
    /// Checks that the coefficient matrix is non-null, square with the space's dimension, finite, and skew-symmetric
    /// relative to max|C| within the equivalence tolerance. Returns the matrix unchanged when it passes.
    /// </summary>
    /// <exception cref="ArgumentException">The matrix has the wrong shape, or it is not finite and skew-symmetric.</exception>
    public RealMatrix ValidateBivectorMatrix(RealMatrix coefficientMatrix)
    {
        ArgumentNullException.ThrowIfNull(coefficientMatrix);

        var n = Dimensions;
        if (coefficientMatrix.RowCount != n || coefficientMatrix.ColumnCount != n)
            throw new ArgumentException($"Bivector coefficient matrix must be {n}×{n}.", nameof(coefficientMatrix));

        var values = QuadraticSpacesUtils.ColumnMajorValuesOf(coefficientMatrix);
        if (!QuadraticSpacesUtils.IsNearSkewSymmetric(values, n, Tolerances.Equivalence))
            throw new ArgumentException("Bivector coefficient matrix must be finite and skew-symmetric.", nameof(coefficientMatrix));

        return coefficientMatrix;
    }
    
    /// <summary>
    /// Wraps a coefficient matrix as a bivector of this space.
    /// </summary>
    /// <param name="coefficientMatrix">The coefficient matrix C.</param>
    /// <returns>A bivector with the given coefficients.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannBivector Bivector(RealMatrix coefficientMatrix)
    {
        return new GrassmannBivector(this, coefficientMatrix);
    }

    /// <summary>
    /// Builds a similitude directly from reflection normals and a scale.
    /// </summary>
    /// <param name="normalVectors">The matrix whose columns are the reflection normals.</param>
    /// <param name="scalingFactor">The scale s of the similitude. Defaults to 1.</param>
    /// <returns>The similitude s·H(n₀)⋯H(n_{k−1}).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSimilitude Similitude(RealMatrix normalVectors, double scalingFactor = 1)
    {
        return new GrassmannSimilitude(this, normalVectors, scalingFactor);
    }

    /// <summary>
    /// Fits a best-fit subspace of the given dimension through the origin to a set of points, without centring them.
    /// </summary>
    /// <param name="points">The points, each of length Dimensions. They become the columns of the data matrix.</param>
    /// <param name="subspaceDimension">The dimension of the subspace to return. Must not exceed the rank bound of the data.</param>
    /// <param name="weight">The weight of the returned subspace.</param>
    /// <returns>The subspace spanned by the leading left singular vectors of the data matrix.</returns>
    /// <exception cref="ArgumentException">Thrown when subspaceDimension exceeds the number of left singular vectors.</exception>
    public GrassmannSubspace SubspaceFromPoints(IEnumerable<RealVector> points, int subspaceDimension, double weight = 1.0)
    {
        // Stack the points as columns of a Dimensions × N data matrix
        var dataMatrix = DenseMatrix.Build.DenseOfColumnVectors(points);

        // Singular value decomposition of the data matrix
        var svd = dataMatrix.Svd();

        if (subspaceDimension > svd.U.ColumnCount)
            throw new ArgumentException("Requested dimension exceeds data rank/dimension.");

        // Keep the leading left singular vectors, which span the best-fit subspace
        var basis = svd.U.SubMatrix(0, dataMatrix.RowCount, 0, subspaceDimension);

        return new GrassmannSubspace(this, basis, weight, assumeOrthonormal: true);
    }

    /// <summary>
    /// Fits an affine flat to a set of points, returning its direction subspace and its centroid.
    /// A single point gives the scalar subspace at that point.
    /// </summary>
    /// <param name="points">The points to fit. Must not be null or empty.</param>
    /// <returns>
    /// Subspace is the span of the points relative to their centroid, which is the direction of the flat.
    /// Center is the centroid, the mean of the points.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when points is null or empty.</exception>
    public (GrassmannSubspace Subspace, RealVector Center) GetAffineFlatAttitudeCenter(IList<RealVector> points)
    {
        if (points == null || points.Count == 0)
            throw new ArgumentException("Point set cannot be empty.");

        var dimensions = points[0].Count;
        var pointsCount = points.Count;

        if (pointsCount == 1)
            return (Scalar(), points[0].Clone());

        // Centroid: the sum of the points divided by their count
        var center = RealVector.Build.Dense(dimensions);
        for (var i = 0; i < pointsCount; i++)
        {
            center.Add(points[i], center);
        }
        center.Divide(pointsCount, center);

        // Shift every point by the centroid so the flat passes through the origin
        var centeredPoints = new List<RealVector>(pointsCount);
        for (var i = 0; i < pointsCount; i++)
            centeredPoints.Add(points[i] - center);

        // The span of the centred points is the direction subspace of the flat
        var subspace = GrassmannSubspace.FromVectors(this, centeredPoints);

        return (subspace, center);
    }

    /// <summary>
    /// Fits an affine flat to a set of points, then returns the normal space of the flat and the signed distance from the origin to the flat.
    /// </summary>
    /// <param name="points">The points to fit. Must not be null or empty.</param>
    /// <returns>
    /// NormalSubspace is the orthogonal complement of the flat's direction.
    /// SignedDistance is the distance from the origin to the flat, signed by the first normal basis vector.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when points is null or empty.</exception>
    public (GrassmannSubspace NormalSubspace, double SignedDistance) GetAffineFlatNormalDistance(IList<RealVector> points)
    {
        if (points == null || points.Count == 0)
            throw new ArgumentException("Point set cannot be empty.");

        var (subspace, center) = GetAffineFlatAttitudeCenter(points);

        // The normal space is the orthogonal complement of the flat's direction
        var normalSubspace = subspace.GaDual();

        // Projecting the centroid onto the normal space gives the foot of the perpendicular from the origin to the flat
        var distanceVector = normalSubspace.ProjectVector(center);
        var distance = distanceVector.L2Norm();

        // Give the distance a sign by comparing the foot vector with the first normal basis vector
        if (distance > Tolerances.Zero && normalSubspace.SubspaceDimensions > 0)
        {
            var primaryNormal = normalSubspace.BasisVector(0);
            if (distanceVector.DotProduct(primaryNormal) < 0)
                distance = -distance;
        }

        return (normalSubspace, distance);
    }

    /// <summary>
    /// Fits a sphere through a set of points. The centre is found by least squares, the radius is the distance from the centre to the first point,
    /// and the subspace is the span of the differences from the first point.
    /// </summary>
    /// <param name="points">The points to fit. Must not be null or empty.</param>
    /// <returns>
    /// Subspace is the span of the vectors pᵢ₊₁ − p₀, which is the affine hull of the points relative to p₀.
    /// Center is the fitted centre, and Radius is its distance from p₀.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when points is null or empty.</exception>
    public (GrassmannSubspace Subspace, RealVector Center, double Radius) GetSubspaceSphere(IList<RealVector> points)
    {
        if (points == null || points.Count == 0)
            throw new ArgumentException("Point set cannot be empty.");

        var dimensions = points[0].Count;
        var equationsCount = points.Count - 1;

        if (equationsCount == 0)
            return (Scalar(), points[0].Clone(), 0.0);

        var matrixA = RealMatrix.Build.Dense(equationsCount, dimensions);
        var vectorB = RealVector.Build.Dense(equationsCount);
        var xVectors = new List<RealVector>(equationsCount);

        var p0 = points[0];

        // Each point pᵢ₊₁ gives the row 2(pᵢ₊₁ − p₀)ᵀ and the right-hand side ‖pᵢ₊₁ − p₀‖²,
        // which come from requiring the sphere through p₀ and pᵢ₊₁ with its centre c measured from p₀
        for (var i = 0; i < equationsCount; i++)
        {
            var xi = points[i + 1] - p0;
            xVectors.Add(xi);

            for (var j = 0; j < dimensions; j++)
                matrixA[i, j] = 2.0 * xi[j];

            vectorB[i] = xi.DotProduct(xi);
        }

        // Solve A·c = b in the least-squares, minimum-norm sense with the pseudo-inverse
        var centerLocal = matrixA.PseudoInverse() * vectorB;

        // Move the centre back to global coordinates
        var center = centerLocal + p0;

        // The radius is the distance from the centre to p₀, which is also ‖c‖
        var radius = centerLocal.L2Norm();

        var subspace = GrassmannSubspace.FromVectors(this, xVectors);

        return (subspace, center, radius);
    }

    /// <summary>
    /// Builds the rotation through an angle in a plane. The plane's bivector is weighted by the negative of the angle,
    /// and the similitude is built from that bivector with scale 1.
    /// </summary>
    /// <param name="plane">A grade-2 subspace of this space.</param>
    /// <param name="angle">The rotation angle.</param>
    /// <returns>The rotation in the plane, as a pair of reflections.</returns>
    /// <exception cref="ArgumentNullException">Thrown when plane is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the plane is not grade 2 or its ambient dimension differs.</exception>
    public GrassmannSimilitude Rotation(GrassmannSubspace plane, LinFloat64PolarAngle angle)
    {
        ArgumentNullException.ThrowIfNull(plane);

        if (plane.SubspaceDimensions != 2)
            throw new ArgumentException($"Rotation requires a grade-2 subspace (a plane). Received grade-{plane.SubspaceDimensions}.", nameof(plane));

        if (plane.SpaceDimensions != Dimensions)
            throw new ArgumentException($"Plane space dimension ({plane.SpaceDimensions}) must match ambient space dimension ({Dimensions}).", nameof(plane));

        // Weight the plane's bivector by −angle
        var bivector = Subspace(plane.BasisMatrix, -angle.RadiansValue, assumeOrthonormal: true);

        return SimilitudeFromBivector(bivector, scalingFactor: 1.0);
    }

    /// <summary>
    /// Builds the composite of rotations in the given planes, each with its own angle. The first pair is applied first.
    /// </summary>
    /// <param name="planeAnglePairs">The (plane, angle) pairs. Each plane must be a grade-2 subspace of this space.</param>
    /// <returns>The composite rotation.</returns>
    public GrassmannSimilitude CompositeRotation(params (GrassmannSubspace plane, LinFloat64PolarAngle angle)[] planeAnglePairs)
    {
        return CompositeRotation((IEnumerable<(GrassmannSubspace plane, LinFloat64PolarAngle angle)>)planeAnglePairs);
    }

    /// <summary>
    /// Builds the composite of rotations in the given planes, each with its own angle. The first pair is applied first.
    /// </summary>
    /// <param name="planeAnglePairs">The (plane, angle) pairs. Must contain at least one pair, and each plane must be a grade-2 subspace of this space.</param>
    /// <returns>The composite rotation, a single similitude built from the individual rotations.</returns>
    /// <exception cref="ArgumentNullException">Thrown when planeAnglePairs is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the sequence is empty, a plane is not grade 2, or a plane's ambient dimension differs.</exception>
    public GrassmannSimilitude CompositeRotation(IEnumerable<(GrassmannSubspace plane, LinFloat64PolarAngle angle)> planeAnglePairs)
    {
        ArgumentNullException.ThrowIfNull(planeAnglePairs);

        // Reuse the input as a list when it already is one, otherwise copy it
        var pairsList = planeAnglePairs as IReadOnlyList<(GrassmannSubspace, LinFloat64PolarAngle)>
            ?? planeAnglePairs.ToList();

        if (pairsList.Count == 0)
            throw new ArgumentException("At least one (plane, angle) pair is required to construct a composite rotation.", nameof(planeAnglePairs));

        var factors = new List<GrassmannSimilitude>(pairsList.Count);

        for (var i = 0; i < pairsList.Count; i++)
        {
            var (plane, angle) = pairsList[i];

            // Check each plane is a grade-2 subspace of this space
            if (plane.SubspaceDimensions != 2)
                throw new ArgumentException($"Plane at index {i} requires grade 2.", nameof(planeAnglePairs));

            if (plane.SpaceDimensions != Dimensions)
                throw new ArgumentException($"Plane at index {i} dimension mismatch.", nameof(planeAnglePairs));

            factors.Add(Rotation(plane, angle));
        }

        // Multiply the factors together in order
        return ComposeAppliedInOrder(factors);
    }

    /// <summary>
    /// Builds the reflection-type similitude that fixes the given subspace and negates its orthogonal complement.
    /// A full-dimensional subspace gives the identity, and a zero-dimensional subspace gives the reflection through the origin.
    /// </summary>
    /// <param name="subspaceBase">The subspace that is fixed. Must have the same ambient dimension as this space.</param>
    /// <returns>The similitude whose normals are the basis of the complement, with scale 1.</returns>
    /// <exception cref="ArgumentNullException">Thrown when subspaceBase is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the subspace's ambient dimension differs from this space.</exception>
    public GrassmannSimilitude Reflection(GrassmannSubspace subspaceBase)
    {
        ArgumentNullException.ThrowIfNull(subspaceBase);

        if (subspaceBase.SpaceDimensions != Dimensions)
            throw new ArgumentException($"Subspace dimension ({subspaceBase.SpaceDimensions}) must match ambient space dimension ({Dimensions}).", nameof(subspaceBase));

        var k = subspaceBase.SubspaceDimensions;

        // The whole space is fixed, so no reflection is needed and the result is the identity
        if (k == Dimensions)
            return new GrassmannSimilitude(this, RealMatrix.Build.Dense(Dimensions, 0), 1.0);

        // Reflection through the origin is the product of the n coordinate reflections, so its normals are the standard basis
        if (k == 0)
            return new GrassmannSimilitude(this, DenseMatrix.CreateIdentity(Dimensions), 1.0);

        // Reflect in the orthogonal complement, which fixes the subspace and negates the complement
        var complement = subspaceBase.GaDual();

        return Similitude(complement.BasisMatrix);
    }

    /// <summary>
    /// Builds the composite of reflections in the given subspaces. The first subspace is applied first.
    /// </summary>
    /// <param name="subspaces">The subspaces to reflect in. Each must have this space's ambient dimension.</param>
    /// <returns>The composite reflection.</returns>
    public GrassmannSimilitude CompositeReflection(params GrassmannSubspace[] subspaces)
    {
        return CompositeReflection((IEnumerable<GrassmannSubspace>)subspaces);
    }

    /// <summary>
    /// Builds the composite of reflections in the given subspaces. The first subspace is applied first.
    /// </summary>
    /// <param name="subspaces">The subspaces to reflect in. Must contain at least one subspace, and each must have this space's ambient dimension.</param>
    /// <returns>The composite reflection, a single similitude built from the individual reflections.</returns>
    /// <exception cref="ArgumentNullException">Thrown when subspaces is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the sequence is empty or a subspace's ambient dimension differs.</exception>
    public GrassmannSimilitude CompositeReflection(IEnumerable<GrassmannSubspace> subspaces)
    {
        ArgumentNullException.ThrowIfNull(subspaces);

        // Reuse the input as a list when it already is one, otherwise copy it
        var subspaceList = subspaces as IReadOnlyList<GrassmannSubspace>
            ?? subspaces.ToList();

        if (subspaceList.Count == 0)
            throw new ArgumentException("At least one subspace is required to construct a composite reflection.", nameof(subspaces));

        var factors = new List<GrassmannSimilitude>(subspaceList.Count);

        for (var i = 0; i < subspaceList.Count; i++)
        {
            var sub = subspaceList[i];
            if (sub.SpaceDimensions != Dimensions)
                throw new ArgumentException($"Subspace at index {i} dimension mismatch.", nameof(subspaces));

            factors.Add(Reflection(sub));
        }

        // Multiply the factors together in order
        return ComposeAppliedInOrder(factors);
    }

    /// <summary>
    /// Builds the similitude exp(C) from a bivector-coefficient matrix C. Because M = I, the coefficient matrix is also
    /// the isometry generator. The matrix must be skew-symmetric to the zero tolerance; it is projected onto exact skew
    /// symmetry before the exponential is taken, and the resulting isometry is factorised into reflections with the
    /// shared kernel that the canonical, Sylvester and Witt representations of the same metric also use.
    /// </summary>
    /// <param name="bivector">The coefficient matrix C.</param>
    /// <returns>The similitude of exp(C), with the reflection normals of the shared factorisation kernel.</returns>
    /// <exception cref="ArgumentNullException">Thrown when bivector is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the size is wrong or the matrix is not skew-symmetric.</exception>
    public GrassmannSimilitude SimilitudeFromBivectorMatrix(RealMatrix bivector)
    {
        ArgumentNullException.ThrowIfNull(bivector);

        if (bivector.RowCount != Dimensions || bivector.ColumnCount != Dimensions)
            throw new ArgumentException("Bivector matrix must match the space dimensions.", nameof(bivector));

        if (!QuadraticSpacesUtils.IsNearSkewSymmetric(QuadraticSpacesUtils.ColumnMajorValuesOf(bivector), Dimensions, Tolerances.Zero))
            throw new ArgumentException("Not a valid skew-symmetric matrix.", nameof(bivector));

        // Because M = I, the coefficient matrix is also the generator: project it onto exact
        // metric-skew form, exponentiate it, and factorise the isometry into reflections.
        var generator = DenseMatrix.OfMatrix(bivector);
        ProjectGeneratorInPlace(generator.Values, Dimensions);

        var rotor = ExpOfProjectedGenerator(generator, Tolerances.Zero);
        var normals = FactorizeIsometryToNormals(rotor, Dimensions);

        return normals is null
            ? IdentitySimilitude(1.0)
            : new GrassmannSimilitude(this, normals, 1.0);
    }

    /// <summary>
    /// Builds the similitude whose reflections reproduce a given orthogonal matrix, with the given scale.
    /// The matrix must be square with the space's size, the scale must be finite, and AᵀA ≈ I must hold.
    /// </summary>
    /// <param name="matrix">A square matrix A with AᵀA ≈ I.</param>
    /// <param name="scale">The scale s of the similitude. Must be finite.</param>
    /// <returns>A similitude with the action s·A, using at most n reflections.</returns>
    /// <exception cref="ArgumentNullException">Thrown when matrix is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the size is wrong, the scale is not finite, or the matrix is not orthogonal.</exception>
    public GrassmannSimilitude SimilitudeFromIsometryMatrix(RealMatrix matrix, double scale)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        if (matrix.RowCount != Dimensions || matrix.ColumnCount != Dimensions)
            throw new ArgumentException("Matrix must be square and match the space dimensions.", nameof(matrix));

        if (!double.IsFinite(scale))
            throw new ArgumentException("Scaling factor must be finite.", nameof(scale));

        // Check AᵀA ≈ I with the shared relative tolerance before factorising
        if (!IsIsometry(matrix))
            throw new ArgumentException("Matrix must be orthogonal to decompose into Grassmann reflections.", nameof(matrix));

        // Factorise with the shared kernel that the canonical, Sylvester and Witt representations
        // of the same metric also use; an isometry needing no reflections gives the identity.
        var normals = FactorizeIsometryToNormals(matrix, Dimensions);

        return normals is null
            ? IdentitySimilitude(scale)
            : new GrassmannSimilitude(this, normals, scale);
    }

    /// <summary>
    /// Builds the similitude of a matrix A that satisfies AᵀMA = s²M for some s &gt; 0. The scale s² is estimated by
    /// EstimateSimilarityScaleSquared, A is divided by s to give an isometry, and that isometry is passed to
    /// SimilitudeFromIsometryMatrix with the scale s. Throws ArgumentNullException for a null matrix, ArgumentException if
    /// the matrix is not square of the space dimension or if the estimated s² is not finite and positive.
    /// </summary>
    /// <param name="matrix">The similarity matrix A.</param>
    /// <returns>The similitude of A.</returns>
    public GrassmannSimilitude SimilitudeFromSimilarityMatrix(RealMatrix matrix)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        if (matrix.RowCount != Dimensions || matrix.ColumnCount != Dimensions)
            throw new ArgumentException("Matrix must be square and match the space dimensions.", nameof(matrix));

        // Estimate s², which must be finite and positive for a similarity.
        var scaleSquared = EstimateSimilarityScaleSquared(matrix);
        if (!double.IsFinite(scaleSquared) || !(scaleSquared > 0.0))
            throw new ArgumentException("Matrix is not a similarity of this metric (s² is not positive).", nameof(matrix));

        // Divide by s to obtain the isometry part. A scale of exactly one needs no division.
        var scale = Math.Sqrt(scaleSquared);
        var isometry = scale.IsOne() ? matrix : matrix.Divide(scale);

        return SimilitudeFromIsometryMatrix(isometry, scale);
    }

    /// <summary>
    /// The similitude s·exp(L) of a grade-2 subspace B = w·(u ∧ v), with L = w·(u·vᵀ − v·uᵀ). The rotation acts in the
    /// plane of (u, v) through the angle θ = w·‖u ∧ v‖. The pair (u, v) is orthonormalised by two-pass Gram–Schmidt,
    /// giving (e₁, e₂) and ‖u ∧ v‖ = ‖u‖·‖v⊥‖, and the rotation is returned as the exact reflection pair
    /// n₁ = cos(θ/4)·e₁ − sin(θ/4)·e₂, n₂ = cos(θ/4)·e₁ + sin(θ/4)·e₂. For the orthonormal basis that every subspace
    /// stores, θ = w. A zero weight or a degenerate plane gives the identity similitude.
    /// </summary>
    /// <param name="bivector">The grade-2 subspace B.</param>
    /// <param name="scalingFactor">The scale multiplying the similitude.</param>
    /// <returns>The similitude exp(L) times the scale.</returns>
    /// <exception cref="ArgumentNullException">Thrown when bivector is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the subspace is not grade 2.</exception>
    /// <exception cref="ArgumentException">Thrown when the scale or the weight is not finite.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the rotation angle overflows double precision.</exception>
    public GrassmannSimilitude SimilitudeFromBivector(GrassmannSubspace bivector, double scalingFactor = 1d)
    {
        ArgumentNullException.ThrowIfNull(bivector);

        if (bivector.SubspaceDimensions != 2)
            throw new InvalidOperationException("Bivector must have exactly grade 2.");

        if (!double.IsFinite(scalingFactor))
            throw new ArgumentException("Scaling factor must be finite.", nameof(scalingFactor));

        var weight = bivector.Weight;
        if (!double.IsFinite(weight))
            throw new ArgumentException("Bivector weight must be finite.", nameof(bivector));

        // A zero bivector generates no motion, so the exponential is the identity.
        if (weight == 0.0)
            return IdentitySimilitude(scalingFactor);

        var basis = bivector.BasisValues;

        // e₁ = u/‖u‖
        var e1 = new double[Dimensions];
        var e2 = new double[Dimensions];
        Array.Copy(basis, 0, e1, 0, Dimensions);
        Array.Copy(basis, Dimensions, e2, 0, Dimensions);

        var uNorm = QuadraticSpacesUtils.SafeNorm(e1);
        if (!(uNorm > 0.0))
            return IdentitySimilitude(scalingFactor);

        for (var i = 0; i < Dimensions; i++)
            e1[i] /= uNorm;

        // e₂ = v⊥/‖v⊥‖, with v⊥ = v − (e₁·v)·e₁ computed in two passes
        for (var pass = 0; pass < 2; pass++)
        {
            var projection = QuadraticSpacesUtils.Dot(e1, e2);
            for (var i = 0; i < Dimensions; i++)
                e2[i] -= projection * e1[i];
        }

        var vNorm = QuadraticSpacesUtils.SafeNorm(e2);
        if (!(vNorm > 0.0))
            return IdentitySimilitude(scalingFactor);

        for (var i = 0; i < Dimensions; i++)
            e2[i] /= vNorm;

        // Rotation angle θ = w·‖u ∧ v‖, and the reflection pair at ±θ/4 about e₁
        var angle = weight * uNorm * vNorm;
        if (!double.IsFinite(angle))
            throw new ArgumentOutOfRangeException(nameof(bivector), "exp of the bivector overflows double precision.");

        var (s, c) = Math.SinCos(0.25 * angle);

        var normals = new DenseMatrix(Dimensions, 2);
        var values = normals.Values;
        for (var i = 0; i < Dimensions; i++)
        {
            var head = c * e1[i];
            var tail = s * e2[i];
            values[i] = head - tail;
            values[Dimensions + i] = head + tail;
        }

        return Similitude(normals, scalingFactor);
    }

    /// <summary>
    /// The similitude exp(B) of a bivector value. The bivector's cached canonical planes are turned directly into
    /// reflection pairs, so no matrix exponential is formed.
    /// </summary>
    /// <param name="bivector">The bivector value.</param>
    /// <returns>The similitude of the bivector.</returns>
    /// <exception cref="ArgumentNullException">Thrown when bivector is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the bivector belongs to a space of another dimension.</exception>
    public GrassmannSimilitude SimilitudeFromBivector(GrassmannBivector bivector)
    {
        ArgumentNullException.ThrowIfNull(bivector);

        if (!IsSameMetric(bivector.BaseSpace))
            throw new ArgumentException("Bivector must belong to the same metric space.", nameof(bivector));

        return SimilitudeFromSkewPlanes(bivector.CanonicalPlaneList, 1.0);
    }

    /// <summary>
    /// The identity similitude, which is the scalar map s·I with no reflections, where s is the scale.
    /// </summary>
    /// <param name="scalingFactor">The scale s.</param>
    /// <returns>The similitude with no reflection normals.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSimilitude IdentitySimilitude(double scalingFactor = 1.0)
    {
        return Similitude(new DenseMatrix(Dimensions, 0), scalingFactor);
    }

    /// <summary>
    /// Gram matrix G = BᵀB of the columns of a basis B, with G_ij = b_i·b_j. The shared fixed-order kernel makes the
    /// result exactly symmetric. A basis with zero columns gives a 0 × 0 matrix.
    /// </summary>
    /// <param name="basisMatrix">Matrix B with n rows whose columns are the basis vectors.</param>
    /// <returns>The k × k Gram matrix of the k columns of B.</returns>
    /// <exception cref="ArgumentNullException">Thrown when basisMatrix is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the row count of basisMatrix is not n.</exception>
    public RealMatrix GetMetricGramMatrix(RealMatrix basisMatrix)
    {
        ArgumentNullException.ThrowIfNull(basisMatrix);

        if (basisMatrix.RowCount != Dimensions)
            throw new ArgumentException("Basis row count must match the space dimensions.", nameof(basisMatrix));

        var k = basisMatrix.ColumnCount;
        if (k == 0)
            return new DenseMatrix(0, 0);

        // M·B = B, so the symmetric kernel takes B as both operands.
        var b = QuadraticSpacesUtils.ColumnMajorValuesOf(basisMatrix);
        return QuadraticSpacesUtils.SymmetricGram(b, b, Dimensions, k);
    }

    /// <summary>
    /// Reciprocal frame F* = F·(FᵀF)⁺ of a frame F. When F has full column rank, F*ᵀF = I, so the columns of F* are
    /// the dual basis of F. For an orthonormal frame F* = F.
    /// </summary>
    /// <param name="frame">Frame F with n rows.</param>
    /// <returns>The n × k reciprocal frame F*.</returns>
    public RealMatrix GetReciprocalFrame(RealMatrix frame)
    {
        var gram = GetMetricGramMatrix(frame);

        return frame * gram.SymmetricPseudoInverse(Tolerances.Rank);
    }

    /// <summary>
    /// Checks the Gram matrix BᵀB of a basis against the orthonormal pattern. In the strict case the diagonal entries
    /// must be 1 and the off-diagonal entries must be 0. In the pseudo case each diagonal entry must be 0 or ±1, and
    /// the off-diagonal entries must be 0.
    /// </summary>
    /// <param name="basisMatrix">Matrix B with n rows whose columns are checked.</param>
    /// <param name="pseudo">True for the pseudo-orthonormal pattern, false for the strict pattern.</param>
    /// <returns>True when the Gram matrix matches the pattern to tolerance.</returns>
    public bool CheckColumnGrassmannGram(RealMatrix basisMatrix, bool pseudo)
    {
        var k = basisMatrix.ColumnCount;
        var b = QuadraticSpacesUtils.ColumnMajorValuesOf(basisMatrix);

        // Grassmann column norms of B, with the relative tolerance for each comparison.
        var norms = QuadraticSpacesUtils.ColumnNorms(b, Dimensions, k);
        var bSpan = b.AsSpan();

        for (var i = 0; i < k; i++)
        {
            var columnI = bSpan.Slice(i * Dimensions, Dimensions);
            var scale = norms[i] * norms[i];

            // Diagonal entry: b_i·b_i is 1 for a strict basis, or 0 / ±1 for a pseudo basis.
            var g = QuadraticSpacesUtils.Dot(columnI, bSpan.Slice(i * Dimensions, Dimensions));
            if (pseudo)
            {
                var absG = Math.Abs(g);
                var isNull = absG <= MetricCheckTolerance * scale;
                var isUnit = Math.Abs(absG - 1.0) <= MetricCheckTolerance * Math.Max(1.0, scale);
                if (!isNull && !isUnit)
                    return false;
            }
            else if (!(Math.Abs(g - 1.0) <= MetricCheckTolerance * Math.Max(1.0, scale)))
            {
                return false;
            }

            // Off-diagonal entries below the diagonal must vanish, which makes the Gram matrix diagonal.
            for (var j = 0; j < i; j++)
            {
                var gij = QuadraticSpacesUtils.Dot(columnI, bSpan.Slice(j * Dimensions, Dimensions));
                if (!(Math.Abs(gij) <= MetricCheckTolerance * norms[i] * norms[j]))
                    return false;
            }
        }

        return true;
    }

    /// <summary>True when the columns of B are orthonormal, that is BᵀB = I to tolerance.</summary>
    /// <param name="basisMatrix">Matrix B with n rows.</param>
    /// <returns>True when BᵀB = I to tolerance. False when the row count is not n.</returns>
    /// <exception cref="ArgumentNullException">Thrown when basisMatrix is null.</exception>
    public bool IsOrthonormal(RealMatrix basisMatrix)
    {
        ArgumentNullException.ThrowIfNull(basisMatrix);

        if (basisMatrix.RowCount != Dimensions)
            return false;

        return CheckColumnGrassmannGram(basisMatrix, pseudo: false);
    }

    /// <summary>
    /// True when BᵀB is diagonal with entries in {0, 1} to tolerance: the nonzero columns are orthonormal. (For the
    /// identity metric no nonzero vector has norm −1, and only the zero vector has norm 0.)
    /// </summary>
    /// <param name="basisMatrix">Matrix B with n rows.</param>
    /// <returns>True when BᵀB matches the pseudo-orthonormal pattern to tolerance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when basisMatrix is null.</exception>
    public bool IsPseudoOrthonormal(RealMatrix basisMatrix)
    {
        ArgumentNullException.ThrowIfNull(basisMatrix);

        if (basisMatrix.RowCount != Dimensions)
            return false;

        return CheckColumnGrassmannGram(basisMatrix, pseudo: true);
    }

    /// <summary>
    /// Compares the Gram matrix AᵀA of a square matrix with sign·I, entry by entry, on the lower triangle including
    /// the diagonal. The tolerance for each entry is the relative tolerance times the larger of |sign·δ_ij| and
    /// ‖a_i‖‖a_j‖.
    /// </summary>
    /// <param name="matrix">Square matrix A of size n × n.</param>
    /// <param name="sign">Either +1 for an isometry test or −1 for an anti-isometry test.</param>
    /// <returns>True when every entry matches sign·I to its tolerance.</returns>
    public bool GramMatchesGrassmann(RealMatrix matrix, double sign)
    {
        var a = QuadraticSpacesUtils.ColumnMajorValuesOf(matrix);

        // Grassmann column norms of A, and the relative tolerance used for each comparison.
        var norms = QuadraticSpacesUtils.ColumnNorms(a, Dimensions, Dimensions);
        var aSpan = a.AsSpan();

        // Compare the lower triangle of AᵀA with sign·I. The Gram matrix is symmetric, so this covers every entry.
        for (var i = 0; i < Dimensions; i++)
        {
            var columnI = aSpan.Slice(i * Dimensions, Dimensions);

            for (var j = 0; j <= i; j++)
            {
                var g = QuadraticSpacesUtils.Dot(columnI, aSpan.Slice(j * Dimensions, Dimensions));
                var expected = i == j ? sign : 0.0;

                if (!(Math.Abs(g - expected) <= MetricCheckTolerance * Math.Max(Math.Abs(expected), norms[i] * norms[j])))
                    return false;
            }
        }

        return true;
    }

    /// <summary>True when A is orthogonal, AᵀA = I, compared entry by entry with a tolerance relative to the column norms.</summary>
    /// <param name="matrix">Square matrix A of size n × n.</param>
    /// <returns>True when AᵀA = I to tolerance. False when the size is not n × n.</returns>
    /// <exception cref="ArgumentNullException">Thrown when matrix is null.</exception>
    public bool IsIsometry(RealMatrix matrix)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        if (matrix.RowCount != Dimensions || matrix.ColumnCount != Dimensions)
            return false;

        return GramMatchesGrassmann(matrix, 1.0);
    }

    /// <summary>
    /// True when AᵀA = −I to tolerance. For the identity metric AᵀA is positive semi-definite, so this holds only for
    /// n = 0; the test is kept for API completeness and is evaluated literally.
    /// </summary>
    /// <param name="matrix">Square matrix A of size n × n.</param>
    /// <returns>True when AᵀA = −I to tolerance. False when the size is not n × n.</returns>
    /// <exception cref="ArgumentNullException">Thrown when matrix is null.</exception>
    public bool IsAntiIsometry(RealMatrix matrix)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        if (matrix.RowCount != Dimensions || matrix.ColumnCount != Dimensions)
            return false;

        return GramMatchesGrassmann(matrix, -1.0);
    }

    /// <summary>
    /// True when A is a similarity, AᵀA = s²I for some s &gt; 0. The residual of <see cref="GetSimilarityMapRatio"/>
    /// is compared with a bound relative to |σ|·‖I‖_F = |σ|·√n and to ‖A‖²_F.
    /// </summary>
    /// <param name="matrix">Square matrix A of size n × n.</param>
    /// <param name="sigma">Receives the fitted scale σ, which equals s² when the test succeeds.</param>
    /// <returns>True when the residual is within the relative bound.</returns>
    public bool IsSimilarity(RealMatrix matrix, out double sigma)
    {
        var error = GetSimilarityMapRatio(matrix, out sigma);

        // ‖A‖²_F, accumulated in column-major order.
        var values = QuadraticSpacesUtils.ColumnMajorValuesOf(matrix);
        var frobeniusSq = QuadraticSpacesUtils.Dot(values, values);

        var scale = Math.Max(Math.Abs(sigma) * Math.Sqrt(Dimensions), frobeniusSq);
        return error <= MetricCheckTolerance * Math.Max(scale, double.Epsilon);
    }

    /// <summary>
    /// Residual of the best similarity fit for the identity metric. The best-fit scale is σ = tr(AᵀA)/n = ‖A‖²_F/n,
    /// and the return value is the Frobenius norm of the residual AᵀA − σI. A zero dimensional space has no scale to
    /// fit: σ is 1 and the residual is ‖AᵀA‖_F.
    /// </summary>
    /// <param name="matrix">Square matrix A of size n × n.</param>
    /// <param name="sigma">Receives the best-fit scale σ, which is s² when A is a similarity.</param>
    /// <returns>The Frobenius norm of AᵀA − σI.</returns>
    /// <exception>ArgumentNullException: Thrown when <paramref name="matrix"/> is null.</exception>
    /// <exception>ArgumentException: Thrown when <paramref name="matrix"/> is not n × n.</exception>
    public double GetSimilarityMapRatio(RealMatrix matrix, out double sigma)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        if (matrix.RowCount != Dimensions || matrix.ColumnCount != Dimensions)
            throw new ArgumentException("Matrix must be square and match the space dimensions.", nameof(matrix));

        var a = QuadraticSpacesUtils.ColumnMajorValuesOf(matrix);
        var aSpan = a.AsSpan();

        // Build the symmetric Gram matrix AᵀA, and accumulate ⟨AᵀA, I⟩_F = tr(AᵀA) and ‖I‖²_F = n.
        var gram = new double[Dimensions * Dimensions];
        double numerator = 0.0, numeratorC = 0.0, denominator = 0.0, denominatorC = 0.0;

        for (var i = 0; i < Dimensions; i++)
        {
            var columnI = aSpan.Slice(i * Dimensions, Dimensions);

            for (var j = 0; j <= i; j++)
            {
                var g = QuadraticSpacesUtils.Dot(columnI, aSpan.Slice(j * Dimensions, Dimensions));
                gram[j * Dimensions + i] = g;
                gram[i * Dimensions + j] = g;

                if (i == j)
                {
                    QuadraticSpacesUtils.NeumaierAdd(ref numerator, ref numeratorC, g);
                    QuadraticSpacesUtils.NeumaierAdd(ref denominator, ref denominatorC, 1.0);
                }
            }
        }

        numerator += numeratorC;
        denominator += denominatorC;

        // A zero dimensional space has no scale to fit, so σ is fixed at 1 and the residual is the norm of AᵀA.
        if (!(denominator > 0.0))
        {
            sigma = 1.0;
            return Math.Sqrt(QuadraticSpacesUtils.Dot(gram, gram));
        }

        // Least-squares scale, then the Frobenius norm of the residual AᵀA − σI.
        sigma = numerator / denominator;

        var residualSq = 0.0;
        for (var j = 0; j < Dimensions; j++)
        for (var i = 0; i < Dimensions; i++)
        {
            var r = gram[j * Dimensions + i] - (i == j ? sigma : 0.0);
            residualSq += r * r;
        }

        return Math.Sqrt(residualSq);
    }

    /// <summary>
    /// Squared scale s² of a similarity A = s·R, estimated as tr(AᵀA)/n = ‖A‖²_F / n with compensated summation of the
    /// column norms.
    /// </summary>
    /// <param name="matrix">Square matrix A of size n × n.</param>
    /// <returns>The estimated value of s².</returns>
    /// <exception cref="ArgumentNullException">Thrown when matrix is null.</exception>
    /// <exception cref="ArgumentException">Thrown when matrix is not n × n.</exception>
    public double EstimateSimilarityScaleSquared(RealMatrix matrix)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        if (matrix.RowCount != Dimensions || matrix.ColumnCount != Dimensions)
            throw new ArgumentException("Matrix must be square and match the space dimensions.", nameof(matrix));

        var a = QuadraticSpacesUtils.ColumnMajorValuesOf(matrix).AsSpan();

        // tr(AᵀA) = Σᵢ ‖aᵢ‖², accumulated with compensated summation.
        var sum = 0.0;
        var compensation = 0.0;
        for (var i = 0; i < Dimensions; i++)
        {
            var column = a.Slice(i * Dimensions, Dimensions);
            QuadraticSpacesUtils.NeumaierAdd(ref sum, ref compensation, QuadraticSpacesUtils.Dot(column, column));
        }

        return (sum + compensation) / Dimensions;
    }

    /// <summary>
    /// Scale s of a similarity A = s·R, that is the square root of EstimateSimilarityScaleSquared. Returns NaN when
    /// the squared scale is not finite and positive.
    /// </summary>
    /// <param name="matrix">Square matrix A of size n × n.</param>
    /// <returns>The estimated scale s &gt; 0, or NaN when no positive scale can be estimated.</returns>
    public double EstimateSimilarityScale(RealMatrix matrix)
    {
        var scaleSquared = EstimateSimilarityScaleSquared(matrix);
        return double.IsFinite(scaleSquared) && scaleSquared > 0.0 ? Math.Sqrt(scaleSquared) : double.NaN;
    }

    /// <summary>
    /// True when the matrix is an orthogonal matrix that is also the exponential of a skew generator, that is, a
    /// rotation in SO(n).
    /// </summary>
    /// <param name="matrix">Square matrix of size n × n.</param>
    /// <returns>True when the matrix is orthogonal with positive determinant.</returns>
    /// <exception cref="ArgumentNullException">Thrown when matrix is null.</exception>
    public bool IsBivectorExp(RealMatrix matrix)
    {
        ArgumentNullException.ThrowIfNull(matrix);
        return IsIsometry(matrix) && IsIsometryInExpImage(matrix);
    }

    /// <summary>
    /// True when L is metric-skew, which for M = I means that L is skew-symmetric. The test is relative to the largest
    /// entry of L and uses the zero tolerance.
    /// </summary>
    /// <param name="matrix">Square matrix L of size n × n.</param>
    /// <returns>True when L is skew-symmetric to tolerance. False when the size is not n × n.</returns>
    /// <exception cref="ArgumentNullException">Thrown when matrix is null.</exception>
    public bool IsSkewSymmetric(RealMatrix matrix)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        if (matrix.RowCount != Dimensions || matrix.ColumnCount != Dimensions)
            return false;

        return QuadraticSpacesUtils.IsNearSkewSymmetric(
            QuadraticSpacesUtils.ColumnMajorValuesOf(matrix),
            Dimensions, Tolerances.Zero
        );
    }

    /// <summary>
    /// Aligns a source basis to a target basis with an orthogonal map. The orthonormal frame alignment returns the
    /// aligned basis and the orthogonal matrix S with alignedBasis = S·sourceBasis.
    /// </summary>
    /// <param name="sourceBasis">Source basis with n rows.</param>
    /// <param name="targetBasis">Target basis with n rows.</param>
    /// <returns>The aligned basis, and the matrix S that produced it.</returns>
    public (RealMatrix alignedBasis, RealMatrix similitudeMatrix) AlignBases(RealMatrix sourceBasis, RealMatrix targetBasis)
        => sourceBasis.AlignOrthonormalFrame(targetBasis, Tolerances.Zero);

    /// <summary>
    /// Rotation that maps frameA to frameB. For the identity metric the metric polar factor is the ordinary
    /// orthogonal polar factor, so no Newton iteration is needed: frames that already agree give the identity, and
    /// otherwise the Euclidean frame rotation (with det = +1) is returned. The name is kept for API compatibility.
    /// </summary>
    /// <param name="frameA">Source frame with n rows.</param>
    /// <param name="frameB">Target frame with n rows.</param>
    /// <returns>An n × n rotation matrix.</returns>
    public RealMatrix GetOptimalFrameRotationMatrix(RealMatrix frameA, RealMatrix frameB)
    {
        ValidateFramePair(frameA, frameB);

        if (FramesAgree(frameA, frameB))
            return RealMatrix.Build.DenseIdentity(Dimensions);

        return frameA.GetOptimalEuclideanFrameRotationMatrix(frameB);
    }

    /// <summary>
    /// Orthogonal map that best maps frameA to frameB, not forced to be proper. See
    /// <see cref="GetOptimalFrameRotationMatrix"/> for why no iteration is needed.
    /// </summary>
    /// <param name="frameA">Source frame with n rows.</param>
    /// <param name="frameB">Target frame with n rows.</param>
    /// <returns>An n × n orthogonal matrix.</returns>
    public RealMatrix GetOptimalFrameIsometryMatrix(RealMatrix frameA, RealMatrix frameB)
    {
        ValidateFramePair(frameA, frameB);

        if (FramesAgree(frameA, frameB))
            return RealMatrix.Build.DenseIdentity(Dimensions);

        return frameA.GetOptimalEuclideanFrameIsometryMatrix(frameB);
    }

    /// <summary>
    /// Bivector coefficient matrix of the logarithm of a rotor. The rotor is first sent to its projected generator,
    /// and then the generator is converted to coefficients. Every space uses this same rule.
    /// </summary>
    /// <param name="rotor">Rotor, an isometry of M in the exp image, of size n × n.</param>
    /// <returns>The skew-symmetric coefficient matrix C of the projected logarithm.</returns>
    public RealMatrix BivectorMatrixFromRotorMatrix(RealMatrix rotor)
    {
        ArgumentNullException.ThrowIfNull(rotor);

        // Matrix logarithm of the orthogonal matrix, so that exp(log) reproduces the rotor
        var log = rotor.LogOfOrthogonal(Tolerances.Zero);

        // Force exact skew symmetry on the logarithm
        log.EnforceSkewSymmetryInPlace();
        return log;
    }

    /// <summary>
    /// Builds the bivector whose exponential is the given rotor matrix. The check that the matrix is the exponential of a
    /// bivector is a debug-only assertion, so it is not evaluated in release builds.
    /// </summary>
    /// <param name="rotor">The rotor matrix, the exponential of a bivector.</param>
    /// <returns>The bivector that the rotor matrix exponentiates.</returns>
    public GrassmannBivector BivectorFromRotorMatrix(RealMatrix rotor)
    {
        Debug.Assert(IsBivectorExp(rotor));

        return Bivector(
            BivectorMatrixFromRotorMatrix(rotor)
        );
    }

    /// <summary>
    /// Builds the bivector whose exponential is the given similitude. The similitude must be a proper rotation. Its
    /// logarithm matrix is taken, and that matrix is converted as an isometry generator. Throws ArgumentNullException for
    /// a null similitude and ArgumentException if it is not a proper rotation.
    /// </summary>
    /// <param name="similitude">The proper-rotation similitude.</param>
    /// <returns>The bivector whose exponential is the similitude.</returns>
    public GrassmannBivector BivectorFromRotorSimilitude(GrassmannSimilitude similitude)
    {
        ArgumentNullException.ThrowIfNull(similitude);

        // Only a proper rotation has a bivector logarithm.
        if (!similitude.IsProperRotation)
            throw new ArgumentException("Similitude must be a proper rotation to be mapped to a bivector.", nameof(similitude));

        var generator = similitude.GetLogarithmMatrix();
        return Bivector(generator);
    }

    /// <summary>The zero bivector, whose coefficient matrix is the n × n zero matrix.</summary>
    /// <returns>The zero bivector.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannBivector ZeroBivector()
    {
        return Bivector(DenseMatrix.Build.Dense(Dimensions, Dimensions, 0.0));
    }

    /// <summary>
    /// The bivector a ∧ b, with coefficient matrix a·bᵀ − b·aᵀ and weight one. Throws ArgumentException if either vector
    /// does not have the space dimension.
    /// </summary>
    /// <param name="a">The first vector.</param>
    /// <param name="b">The second vector.</param>
    /// <returns>The bivector of the two vectors.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannBivector BivectorFromOuterProduct(RealVector a, RealVector b)
    {
        if (a.Count != Dimensions || b.Count != Dimensions)
            throw new ArgumentException("Vector dimensions must match the space dimensions.");

        var matrix = a.ToColumnMatrix() * b.ToRowMatrix() - b.ToColumnMatrix() * a.ToRowMatrix();
        return Bivector(matrix);
    }

    /// <summary>
    /// The bivector of a grade-2 subspace, with coefficient matrix w(u vᵀ − v uᵀ). Here u and v are the first two basis
    /// vectors and w is the subspace weight. Throws ArgumentException if the subspace is not grade 2.
    /// </summary>
    /// <param name="subspace">The grade-2 subspace.</param>
    /// <returns>The bivector of the subspace.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannBivector BivectorFromSubspace(GrassmannSubspace subspace)
    {
        if (subspace.SubspaceDimensions != 2)
            throw new ArgumentException("Subspace must be exactly grade 2 (a 2-blade) to be converted to a bivector.");

        var u = subspace.BasisMatrix.Column(0);
        var v = subspace.BasisMatrix.Column(1);

        // Coefficient matrix of the 2-blade, scaled by the subspace weight.
        var matrix = (u.ToColumnMatrix() * v.ToRowMatrix() - v.ToColumnMatrix() * u.ToRowMatrix()) * subspace.Weight;

        return Bivector(matrix);
    }

    /// <summary>
    /// The sum of the bivectors of a sequence of grade-2 subspaces, starting from the zero bivector. Each blade must be grade 2.
    /// </summary>
    /// <param name="blades">The grade-2 subspaces to add.</param>
    /// <returns>The sum of their bivectors.</returns>
    public GrassmannBivector BivectorFromSubspaceSum(IEnumerable<GrassmannSubspace> blades)
    {
        GrassmannBivector result = ZeroBivector();

        // Add each blade's bivector into the running total.
        foreach (var blade in blades)
        {
            var bivector = BivectorFromSubspace(blade);
            result.AddInPlace(bivector);
        }

        return result;
    }

    /// <summary>
    /// Computes the invariant eigenspaces of a linear map, keyed by complex eigenvalue, using generalised eigenspaces.
    /// </summary>
    /// <param name="linearMap">A square linear map on this space.</param>
    /// <returns>A dictionary from each eigenvalue to the generalised eigenspace that it spans.</returns>
    public Dictionary<Complex, GrassmannSubspace> GetInvariantEigenspaces(RealMatrix linearMap)
    {
        return GetGeneralizedEigenspaces(linearMap);
    }

    /// <summary>
    /// The generalized eigenspaces of a real square matrix, keyed by the mean eigenvalue of each cluster. Complex pairs
    /// are keyed by the eigenvalue with positive imaginary part, and their subspace is the real invariant subspace of
    /// dimension twice the complex multiplicity. A zero map gives the whole space under key zero. Throws
    /// ArgumentNullException for a null matrix and ArgumentException for a non-square matrix.
    /// </summary>
    /// <param name="linearMap">The square matrix of the linear map.</param>
    /// <returns>A dictionary from eigenvalue to its generalized eigenspace.</returns>
    public Dictionary<Complex, GrassmannSubspace> GetGeneralizedEigenspaces(RealMatrix linearMap)
    {
        ArgumentNullException.ThrowIfNull(linearMap);

        // The map must be square.
        var n = linearMap.RowCount;
        if (linearMap.ColumnCount != n)
            throw new ArgumentException("Matrix must be square");

        // An empty map has no eigenspaces.
        var result = new Dictionary<Complex, GrassmannSubspace>();
        if (n == 0)
            return result;

        // Spectral analysis: real Schur form, eigenvalue entries and clusters.
        var spectrum = AnalyzeSpectrum(linearMap);

        // A zero map sends every vector to zero, so the whole space is the eigenspace of zero.
        if (spectrum.ANorm == 0.0)
        {
            result[Complex.Zero] = Subspace(DenseMatrix.CreateIdentity(n), 1.0, assumeOrthonormal: true);
            return result;
        }

        for (var cl = 0; cl < spectrum.ClusterCount; cl++)
        {
            var cluster = SummarizeCluster(spectrum, cl);

            // Choose the cheapest valid basis: Schur vectors for a normal map, the leading Schur vectors when the
            // cluster can be moved to the front, and otherwise the null space of powers of the shifted matrix.
            RealMatrix basis;
            if (spectrum.IsBlockDiagonal)
                basis = SchurColumns(spectrum, cluster);
            else if (cluster.Reorderable && TryLeadingInvariantSubspace(spectrum, cluster, out var leadingBasis, out _))
                basis = leadingBasis;
            else
                basis = GeneralizedEigenspaceBasis(spectrum.A, cluster.Re, cluster.Im, cluster.Multiplicity);

            AddOrMerge(result, new Complex(cluster.Re, cluster.Im), basis);
        }

        return result;
    }

    /// <summary>
    /// The standard (eigenvector) eigenspaces of a real square matrix. For a real eigenvalue λ this is the null space of
    /// A − λI. For a complex pair σ ± iω, keyed by σ + iω with ω &gt; 0, it is the real null space of (A − σI)² + ω²I.
    /// Clusters from the spectral analysis are split when their members do not share one eigenvalue, so an invariant sum
    /// of distinct eigenspaces becomes one eigenspace per eigenvalue. A single eigenvalue is keyed by the cluster mean,
    /// which is more accurate than the individual perturbed members. Throws ArgumentNullException for a null matrix and
    /// ArgumentException for a non-square matrix.
    /// </summary>
    /// <param name="linearMap">The square matrix of the linear map.</param>
    /// <returns>A dictionary from eigenvalue to its eigenspace.</returns>
    public Dictionary<Complex, GrassmannSubspace> GetStandardEigenspaces(RealMatrix linearMap)
    {
        ArgumentNullException.ThrowIfNull(linearMap);

        // The map must be square.
        var n = linearMap.RowCount;
        if (linearMap.ColumnCount != n)
            throw new ArgumentException("Matrix must be square.");

        // An empty map has no eigenspaces.
        var results = new Dictionary<Complex, GrassmannSubspace>();
        if (n == 0)
            return results;

        // Spectral analysis: real Schur form, eigenvalue entries and clusters.
        var spectrum = AnalyzeSpectrum(linearMap);

        // A zero map sends every vector to zero, so the whole space is the eigenspace of zero.
        if (spectrum.ANorm == 0.0)
        {
            results[Complex.Zero] = Subspace(DenseMatrix.CreateIdentity(n), 1.0, assumeOrthonormal: true);
            return results;
        }

        // Reference size for the absolute tolerances: the largest Schur entry, but at least one.
        var scale = Math.Max(1.0, spectrum.TScale);

        for (var cl = 0; cl < spectrum.ClusterCount; cl++)
        {
            var cluster = SummarizeCluster(spectrum, cl);
            var basis = StandardEigenspaceBasis(spectrum, cluster, scale);

            // The cluster is one eigenvalue when its spread is small relative to the scale.
            var spread = ClusterSpread(spectrum, cluster);
            var singleEigenvalue = spread <= 1e-3 * scale;

            // Keep the whole cluster as one eigenspace only if its members agree and the candidate is invariant under A.
            if (singleEigenvalue && basis.ColumnCount > 0 && InvarianceResidual(spectrum.A, basis) <= Tolerances.Geometric)
            {
                AddOrMerge(results, new Complex(cluster.Re, cluster.Im), basis);
                continue;
            }

            // The members do not share one eigenvalue, so each member is handled on its own with its own eigenvalue.
            foreach (var s in cluster.Entries)
            {
                var e = spectrum.Entries[s];
                var member = new SpectralCluster(e.Size, e.Re, e.Im, false, [s]);
                var memberBasis = StandardEigenspaceBasis(spectrum, member, scale);
                if (memberBasis.ColumnCount > 0)
                    AddOrMerge(results, new Complex(e.Re, e.Im), memberBasis);
            }
        }

        return results;
    }

    /// <summary>
    /// Generates a random skew-symmetric generator with entries in the given range. For the identity metric this is also a metric-skew generator.
    /// </summary>
    /// <param name="randomGenerator">The random source.</param>
    /// <param name="minValue">The lower bound of the entries.</param>
    /// <param name="maxValue">The upper bound of the entries.</param>
    /// <returns>A random skew-symmetric matrix of size Dimensions.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix RandomBivectorMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)
    {
        return randomGenerator.GetMathNetRealSkewSymmetricDenseMatrix(
            Dimensions,
            minValue,
            maxValue
        );
    }

    /// <summary>
    /// Generates a random orthogonal matrix of size Dimensions, drawn from the default random source of the
    /// numerical utilities with the shared metric-orthogonal kernel, using this space's identity metric diagonal.
    /// </summary>
    /// <returns>A random orthogonal matrix, which is an isometry of this space.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix RandomOrthonormalMatrix()
    {
        return MathNetNumericsRandomMatrixUtils.GetRandomMetricOrthogonalMatrix(
            RealVector.Build.Dense(Dimensions, 1d)
        );
    }

    /// <summary>
    /// Generates a random orthogonal matrix of size Dimensions using the supplied random source, drawn from the
    /// shared metric-orthogonal kernel with this space's identity metric diagonal, so that the same seed gives the
    /// same matrix as the canonical, Sylvester and Witt representations of the same metric.
    /// </summary>
    /// <param name="randomGenerator">The random source.</param>
    /// <param name="minValue">Accepted for signature compatibility. It is not used.</param>
    /// <param name="maxValue">Accepted for signature compatibility. It is not used.</param>
    /// <returns>A random orthogonal matrix of size Dimensions.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix RandomOrthonormalMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)
    {
        return randomGenerator.GetMathNetMetricOrthogonalMatrix(
            RealVector.Build.Dense(Dimensions, 1d)
        );
    }

    /// <summary>
    /// Builds a random similitude as a product of an even number of reflections in random unit normals, with a given scale.
    /// The even count makes the product a proper rotation with determinant +1, times the scale.
    /// </summary>
    /// <param name="random">The random source for the normal directions.</param>
    /// <param name="reflectionCount">The number of reflections. Must be even.</param>
    /// <param name="scalingFactor">The scale s. Must be strictly positive.</param>
    /// <returns>The random similitude with the given scale.</returns>
    /// <exception cref="ArgumentException">Thrown when reflectionCount is odd or scalingFactor is not strictly positive.</exception>
    public GrassmannSimilitude RandomSimilitudeWithLog(Random random, int reflectionCount, double scalingFactor)
    {
        if (reflectionCount % 2 != 0)
            throw new ArgumentException("Reflection count must be even to guarantee a proper rotation.", nameof(reflectionCount));

        if (scalingFactor <= 0)
            throw new ArgumentException("Scaling factor must be strictly positive to ensure a real logarithm.", nameof(scalingFactor));

        var normalsMatrix = DenseMatrix.Create(Dimensions, reflectionCount, 0.0);

        for (int j = 0; j < reflectionCount; j++)
        {
            bool validVector = false;

            // Rejection sampling: redraw until the squared norm is large enough to normalise safely
            while (!validVector)
            {
                // Fill column j with uniform samples from [−1, 1) and accumulate the squared norm
                double normSq = 0.0;
                for (int i = 0; i < Dimensions; i++)
                {
                    double val = random.NextDouble() * 2.0 - 1.0;
                    normalsMatrix[i, j] = val;
                    normSq += val * val;
                }

                if (normSq > Tolerances.Geometric)
                {
                    // Scale the column to unit length
                    double norm = Math.Sqrt(normSq);
                    for (int i = 0; i < Dimensions; i++)
                        normalsMatrix[i, j] /= norm;

                    validVector = true;
                }
            }
        }

        return Similitude(normalsMatrix, scalingFactor);
    }

    /// <summary>
    /// A random similitude s·H(n₀)⋯H(n_{k−1}) with k random, mutually orthogonal unit normals. Each candidate is drawn
    /// uniformly from [−1, 1)ⁿ, orthogonalised against the accepted normals by two-pass Gram–Schmidt, and normalised.
    /// </summary>
    /// <param name="rng">The random generator.</param>
    /// <param name="k">The number of reflections, from 1 to n.</param>
    /// <param name="scale">The scale s of the similitude.</param>
    /// <returns>The random similitude.</returns>
    /// <exception cref="ArgumentNullException">Thrown when rng is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when k is outside 1 to n.</exception>
    /// <exception cref="InvalidOperationException">Thrown when no acceptable normal is drawn within the draw limit.</exception>
    public GrassmannSimilitude RandomSimilitude(Random rng, int k, double scale = 1.0)
    {
        ArgumentNullException.ThrowIfNull(rng);

        if (k < 1 || k > Dimensions)
            throw new ArgumentOutOfRangeException(nameof(k), "k must be between 1 and the space dimensions.");

        var normals = new DenseMatrix(Dimensions, k);
        var values = normals.Values;
        var v = new double[Dimensions];

        for (var i = 0; i < k; i++)
        {
            var accepted = false;

            for (var draw = 0; draw < RandomNormalMaxDraws && !accepted; draw++)
            {
                // Random candidate, each coordinate uniform in [−1, 1).
                for (var j = 0; j < Dimensions; j++)
                    v[j] = rng.NextDouble() * 2.0 - 1.0;

                var initialNorm = QuadraticSpacesUtils.SafeNorm(v);
                if (!(initialNorm > 0.0))
                    continue;

                // Gram–Schmidt against the accepted unit normals, in two passes for numerical orthogonality.
                for (var pass = 0; pass < 2; pass++)
                {
                    for (var p = 0; p < i; p++)
                    {
                        var acceptedNormal = values.AsSpan(p * Dimensions, Dimensions);
                        var tau = QuadraticSpacesUtils.Dot(v, acceptedNormal);

                        for (var r = 0; r < Dimensions; r++)
                            v[r] -= tau * acceptedNormal[r];
                    }
                }

                var norm = QuadraticSpacesUtils.SafeNorm(v);
                if (!(norm > RandomNormalRetainedFraction * initialNorm))
                    continue;

                // Store the unit normal as column i.
                var offset = i * Dimensions;
                for (var r = 0; r < Dimensions; r++)
                    values[offset + r] = v[r] / norm;

                accepted = true;
            }

            if (!accepted)
                throw new InvalidOperationException("Failed to generate well-conditioned, mutually orthogonal normals.");
        }

        return Similitude(normals, scale);
    }

    /// <summary>
    /// A random scalar subspace whose weight is drawn from the range by the random generator.
    /// </summary>
    /// <param name="randomGenerator">The random generator.</param>
    /// <param name="minValue">The lower bound of the weight.</param>
    /// <param name="maxValue">The upper bound of the weight.</param>
    /// <returns>A random scalar subspace.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace RandomScalar(Random randomGenerator, double minValue = -1, double maxValue = 1)
    {
        var weight = randomGenerator.GetFloat64(minValue, maxValue);
        return Scalar(weight);
    }

    /// <summary>
    /// A random vector subspace. The weight is drawn from the range, and a random real vector of the space dimension is
    /// then produced with that weight passed to the generator helper, and wrapped as a vector.
    /// </summary>
    /// <param name="randomGenerator">The random generator.</param>
    /// <param name="minValue">The lower bound of the drawn weight.</param>
    /// <param name="maxValue">The upper bound of the drawn weight.</param>
    /// <returns>A random vector subspace.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace RandomVector(Random randomGenerator, double minValue = -1, double maxValue = 1)
    {
        var weight = randomGenerator.GetFloat64(minValue, maxValue);
        var basisVector = randomGenerator.GetMathNetRealVector(Dimensions, weight);
        return Vector(basisVector);
    }

    /// <summary>
    /// A random bivector subspace of a plane. The plane has an orthonormal basis of two vectors, taken from a random
    /// orthogonal matrix with two columns, and the weight is drawn from the range.
    /// </summary>
    /// <param name="randomGenerator">The random generator.</param>
    /// <param name="minValue">The lower bound of the drawn weight.</param>
    /// <param name="maxValue">The upper bound of the drawn weight.</param>
    /// <returns>A random grade-2 subspace.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace RandomBivectorSubspace(Random randomGenerator, double minValue = -1, double maxValue = 1)
    {
        var weight = randomGenerator.GetFloat64(minValue, maxValue);
        var basisMatrix = randomGenerator.GetMathNetOrthogonalMatrix(Dimensions, 2);
        return Subspace(basisMatrix, weight, true);
    }

    /// <summary>
    /// A random hyperplane. The normal is a random real vector of the space dimension, and the weight is drawn from the range.
    /// </summary>
    /// <param name="randomGenerator">The random generator.</param>
    /// <param name="minValue">The lower bound of the drawn weight.</param>
    /// <param name="maxValue">The upper bound of the drawn weight.</param>
    /// <returns>A random hyperplane subspace.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace RandomHyperplane(Random randomGenerator, double minValue = -1, double maxValue = 1)
    {
        var weight = randomGenerator.GetFloat64(minValue, maxValue);
        var normalVector = randomGenerator.GetMathNetRealVector(Dimensions, 1);
        return HyperplaneFromNormal(normalVector, weight);
    }

    /// <summary>
    /// A random subspace of the given grade, with a weight drawn from the range. Grade 0 gives a random scalar, grade 1 a
    /// random vector, and any other grade a random orthonormal basis with that many columns. Throws
    /// ArgumentOutOfRangeException if the grade is outside 0 to the space dimension.
    /// </summary>
    /// <param name="grade">The grade of the subspace.</param>
    /// <param name="randomGenerator">The random generator.</param>
    /// <param name="minValue">The lower bound of the drawn weight.</param>
    /// <param name="maxValue">The upper bound of the drawn weight.</param>
    /// <returns>A random subspace of the grade.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace RandomSubspace(int grade, Random randomGenerator, double minValue = -1, double maxValue = 1)
    {
        if (grade < 0 || grade > Dimensions)
            throw new ArgumentOutOfRangeException(nameof(grade));

        var weight = randomGenerator.GetFloat64(minValue, maxValue);

        if (grade == 0)
            return Scalar(weight);

        if (grade == 1)
        {
            var basisVector = randomGenerator.GetMathNetRealVector(Dimensions, weight);
            return Vector(basisVector);
        }

        var basisMatrix = randomGenerator.GetMathNetOrthogonalMatrix(Dimensions, grade);
        return Subspace(basisMatrix, weight, true);
    }

    /// <summary>
    /// A random bivector whose coefficient matrix is a random skew-symmetric matrix with entries drawn from the range.
    /// </summary>
    /// <param name="randomGenerator">The random generator.</param>
    /// <param name="minValue">The lower bound of the entries.</param>
    /// <param name="maxValue">The upper bound of the entries.</param>
    /// <returns>A random bivector.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannBivector RandomBivector(Random randomGenerator, double minValue = -1, double maxValue = 1)
    {
        return Bivector(
            randomGenerator.GetMathNetRealSkewSymmetricDenseMatrix(Dimensions, minValue, maxValue)
        );
    }

    /// <summary>
    /// Returns the equivalent canonical space, the Grassmann canonical space of the same dimension.
    /// </summary>
    /// <returns>A canonical space with metric matrix I.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanQuadraticSpace ToEuclideanSpace()
    {
        return EuclideanQuadraticSpace.Euclidean(Dimensions);
    }

    /// <summary>
    /// Returns the equivalent canonical space, the Grassmann canonical space of the same dimension.
    /// </summary>
    /// <returns>A canonical space with metric matrix I.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalQuadraticSpace ToCanonicalSpace()
    {
        return CanonicalQuadraticSpace.Euclidean(Dimensions);
    }

    /// <summary>
    /// Converts this space to a Sylvester space, using the supplied orthogonal matrix Q as the basis change.
    /// When Q is omitted, the identity is used.
    /// </summary>
    /// <param name="orthogonalMatrix">The orthogonal matrix Q, or null to use the identity.</param>
    /// <returns>A Sylvester space with metric matrix Q·Qᵀ.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SylvesterQuadraticSpace ToSylvesterSpace(RealMatrix? orthogonalMatrix = null)
    {
        // Without an orthogonal matrix, use the identity as the basis change
        if (orthogonalMatrix is null)
            return SylvesterQuadraticSpace.Sylvester(
                ToCanonicalSpace(),
                RealMatrix.Build.DiagonalIdentity(Dimensions)
            );

        return SylvesterQuadraticSpace.Sylvester(
            CanonicalQuadraticSpace.Euclidean(Dimensions),
            orthogonalMatrix
        );
    }

    /// <summary>
    /// The text form of a vector as a geometric-algebra expression. The vector is first made into a subspace, and that
    /// subspace's text conversion is applied with the given basis labels.
    /// </summary>
    /// <param name="vector">The vector.</param>
    /// <param name="basisSubscripts">Optional labels of the basis vectors, passed through unchanged.</param>
    /// <returns>The text of the expression.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string ToGaText(RealVector vector, string[]? basisSubscripts = null)
    {
        return Vector(vector).ToGaText(basisSubscripts);
    }

    /// <summary>
    /// The same expression as the text form, but written as a LaTeX-markup string. The vector is made into a subspace,
    /// and that subspace's LaTeX conversion is applied with the given basis labels.
    /// </summary>
    /// <param name="vector">The vector.</param>
    /// <param name="basisSubscripts">Optional labels of the basis vectors, passed through unchanged.</param>
    /// <returns>The LaTeX-markup string of the expression.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string ToGaLaTeX(RealVector vector, string[]? basisSubscripts = null)
    {
        return Vector(vector).ToGaLaTeX(basisSubscripts);
    }
}
