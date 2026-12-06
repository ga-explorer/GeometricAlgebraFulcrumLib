using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;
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

/// <summary>
/// Abstract base of the quadratic spaces. A quadratic space is an n-dimensional real vector space with a symmetric,
/// possibly singular metric matrix M. This class holds the operations that do not depend on the concrete metric:
/// building subspaces (blades), vectors and bivectors, similitudes built from reflections, random objects, and the
/// spectral decomposition of a real linear map into eigenspaces. The concrete classes supply the metric-specific
/// parts as abstract members.
/// </summary>
/// <typeparam name="TSpace">The concrete space type. It is the metric type that IsSameMetric compares against.</typeparam>
/// <typeparam name="TSubspace">The subspace (blade) type that this space produces.</typeparam>
/// <typeparam name="TBivector">The bivector type that this space produces.</typeparam>
/// <typeparam name="TSimilitude">The similitude type that this space produces.</typeparam>
/// <param name="tolerances">The numerical tolerances that the methods of this space use.</param>
public abstract class QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>(
    int dimensions,
    NumericalLinearAlgebraTolerances tolerances
) : QuadraticSpaceBase(dimensions, tolerances)
    where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
    where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
    where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
    where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
{

    /// <summary>
    /// Lower bound on |⟨v, v⟩| / (‖v‖·‖Mv‖) for a candidate reflection normal v in RandomSimilitude. Because the accepted
    /// normals have unit |⟨n, n⟩|, this keeps the operator 2-norm of each reflection at most 1 + 2/ratio.
    /// </summary>
    private const double RandomNormalConditioningRatio = 1e-2;

    /// <summary>The number of candidate vectors tried for one random normal before that attempt is abandoned.</summary>
    private const int RandomNormalMaxDraws = 100;

    /// <summary>The number of complete attempts that RandomSimilitude makes before it gives up.</summary>
    private const int RandomSimilitudeMaxRestarts = 50;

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
    /// Tests whether the metric of this space is the same as the metric of another space of the same type.
    /// </summary>
    /// <param name="metric">The other space whose metric is compared with this one.</param>
    /// <returns>True if the two metrics are the same. The comparison itself is supplied by the concrete class.</returns>
    public abstract bool IsSameMetric(TSpace metric);

    /// <summary>
    /// Returns the Euclidean space with the same signature (n, 0, 0) and the same tolerances.
    /// </summary>
    /// <returns>A Euclidean quadratic space with n dimensions.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanQuadraticSpace ToEuclideanSpace()
        => IsEuclidean 
            ? EuclideanQuadraticSpace.Euclidean(Dimensions, Tolerances)
            : throw new InvalidOperationException();
    
    /// <summary>
    /// Expresses this metric in Sylvester form, M = Q·diag(s∘η)·Qᵀ with s &gt; 0, using an orthogonal matrix Q.
    /// </summary>
    /// <param name="orthogonalMatrix">
    /// The orthogonal matrix Q to use. When it is null the concrete class chooses Q.
    /// </param>
    /// <returns>The Sylvester space that is equivalent to this one.</returns>
    public abstract SylvesterQuadraticSpace ToSylvesterSpace(RealMatrix? orthogonalMatrix = null);

    /// <summary>The zero scalar: the grade-0 subspace with weight zero.</summary>
    /// <returns>The scalar subspace with weight zero.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace ScalarZero()
    {
        return Scalar(0);
    }

    /// <summary>
    /// The scalar subspace (grade 0) with the given weight. The concrete class supplies its representation.
    /// </summary>
    /// <param name="weight">The value of the scalar.</param>
    /// <returns>The scalar subspace.</returns>
    public abstract TSubspace Scalar(double weight = 1);

    /// <summary>
    /// The pseudoscalar, the top-grade blade that is the wedge of all basis vectors, with the given weight.
    /// The concrete class supplies its representation.
    /// </summary>
    /// <param name="weight">The weight of the pseudoscalar.</param>
    /// <returns>The pseudoscalar subspace.</returns>
    public abstract TSubspace Pseudoscalar(double weight = 1);

    /// <summary>
    /// The vector subspace of a given Euclidean vector. The basis is the unit direction of the vector, and the
    /// weight is the given weight times the Euclidean length, so the subspace equals weight·v.
    /// </summary>
    /// <param name="vector">The vector, whose length must equal the space dimension.</param>
    /// <param name="weight">A factor multiplying the vector.</param>
    /// <returns>The grade-1 subspace of the vector, or the zero vector when its length is at most the zero tolerance.</returns>
    public TSubspace Vector(MathNet.Numerics.LinearAlgebra.Vector<double> vector, double weight = 1d)
    {
        var n = vector.Count;
        // Euclidean length of the input.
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
    public TSubspace VectorZero()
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
    public TSubspace Vector(params double[] vector)
    {
        var n = Dimensions;
        var m = vector.Length;

        // More coordinates than the space has dimensions cannot be represented.
        if (m > n)
            throw new InvalidOperationException($"Vector dimension ({m}) cannot exceed space dimension ({n}).");

        // Full-length input is used directly.
        if (m == n)
            return Vector(MathNet.Numerics.LinearAlgebra.Vector<double>.Build.DenseOfArray(vector));

        // No coordinates give the zero vector.
        if (m == 0)
            return Vector(MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(n));

        // Pad the given coordinates with zeros up to the space dimension.
        var storage = new double[n];
        Array.Copy(vector, storage, m);
        return Vector(MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(storage));
    }

    /// <summary>The subspace of the i-th basis vector, with the given weight.</summary>
    /// <param name="i">Index of the basis vector, counted from zero.</param>
    /// <param name="weight">The weight of the subspace.</param>
    /// <returns>The grade-1 basis subspace.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace BasisSubspace(int i, double weight = 1D)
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
    public TSubspace BasisSubspace(int i, int j, double weight = 1)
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
    public TSubspace BasisSubspace(params int[] indexList)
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
    public IEnumerable<TSubspace> BasisSubspaces()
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
    public IEnumerable<TSubspace> BasisSubspaces(int grade)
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
    public TSubspace BivectorSubspace(MathNet.Numerics.LinearAlgebra.Vector<double> vector1, MathNet.Numerics.LinearAlgebra.Vector<double> vector2, double weight = 1)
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
    public TSubspace BivectorSubspace(double[] vector1, double[] vector2, double weight = 1)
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
    public TSubspace BivectorSubspace2D(double xy)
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
    public TSubspace BivectorSubspace2D(LinFloat64Bivector2D bv)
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
    public TSubspace BivectorSubspace3D(double xy, double xz, double yz)
    {
        if (Dimensions != 3)
            throw new InvalidOperationException();

        // Hodge dual of the bivector, as a vector.
        var normalVector = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.DenseOfArray([yz, -xz, xy]);

        return HyperplaneFromEuclideanNormal(normalVector);
    }

    /// <summary>
    /// The bivector subspace of a three-dimensional space for a three-dimensional bivector value. The plane is the one
    /// orthogonal to the Hodge dual vector (Yz, −Xz, Xy) of the bivector. Throws InvalidOperationException if the space
    /// is not three-dimensional.
    /// </summary>
    /// <param name="bv">The three-dimensional bivector value.</param>
    /// <returns>The hyperplane subspace whose normal is the Hodge dual of the bivector.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace BivectorSubspace3D(LinFloat64Bivector3D bv)
    {
        if (Dimensions != 3)
            throw new InvalidOperationException();

        // Hodge dual of the bivector, as a vector.
        var normalVector = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.DenseOfArray([bv.Yz, -bv.Xz, bv.Xy]);

        return HyperplaneFromEuclideanNormal(normalVector);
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
    public TSubspace BivectorSubspaceFromMatrix(RealMatrix bivectorMatrix)
    {
        ArgumentNullException.ThrowIfNull(bivectorMatrix);

        // The matrix must be square with the space dimension, and the space must have at least two dimensions.
        var n = Dimensions;
        if (bivectorMatrix.RowCount != n || bivectorMatrix.ColumnCount != n)
            throw new ArgumentException($"Bivector matrix must be a square matrix of ambient dimension ({n}x{n}).", nameof(bivectorMatrix));

        if (n < 2)
            throw new InvalidOperationException("A bivector requires at least two dimensions.");

        // A bivector coefficient matrix must be skew-symmetric.
        var values = QuadraticSpacesUtils.ColumnMajorValuesOf(bivectorMatrix);
        if (!QuadraticSpacesUtils.IsNearSkewSymmetric(values, n, Tolerances.Zero))
            throw new ArgumentException("Bivector matrix must be skew-symmetric.", nameof(bivectorMatrix));

        // Pivot: the entry of largest magnitude above the diagonal. Its row r and column c pick out the plane.
        var maxVal = 0.0;
        var r = -1;
        var c = -1;
        for (var j = 1; j < n; j++)
        {
            var colOffset = j * n;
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
        var basisMatrix = new DenseMatrix(n, 2);
        var basis = basisMatrix.Values;
        Array.Copy(values, r * n, basis, 0, n);
        Array.Copy(values, c * n, basis, n, n);

        var first = basis.AsSpan(0, n);
        var second = basis.AsSpan(n, n);

        // First basis vector: normalise column r.
        var normU = Math.Sqrt(QuadraticSpacesUtils.Dot(first, first));
        for (var i = 0; i < n; i++) first[i] /= normU;

        // Second basis vector: remove its component along the first, in two passes for numerical orthogonality.
        for (var pass = 0; pass < 2; pass++)
        {
            var dot = QuadraticSpacesUtils.Dot(first, second);
            for (var i = 0; i < n; i++) second[i] -= dot * first[i];
        }

        // Normalise the remainder. A zero remainder means the two columns were dependent, which is rejected.
        var normV = Math.Sqrt(QuadraticSpacesUtils.Dot(second, second));
        if (!(normV > 0.0))
            throw new ArgumentException("Bivector matrix is numerically degenerate.", nameof(bivectorMatrix));
        for (var i = 0; i < n; i++) second[i] /= normV;

        // Weight w = uᵀ·B·v, computed as u dotted with B·v.
        var bv = new double[n];
        for (var i = 0; i < n; i++)
        {
            var sum = 0.0;
            for (var j = 0; j < n; j++)
                sum += values[j * n + i] * second[j];
            bv[i] = sum;
        }
        var weight = QuadraticSpacesUtils.Dot(first, bv);

        // Simplicity test: B must equal w·(u vᵀ − v uᵀ). Accumulate the squared residual and the squared norm of B.
        var residualSq = 0.0;
        var normSq = 0.0;
        for (var j = 0; j < n; j++)
        {
            for (var i = 0; i < n; i++)
            {
                var b = values[j * n + i];
                var d = b - weight * (first[i] * second[j] - second[i] * first[j]);
                residualSq += d * d;
                normSq += b * b;
            }
        }

        // The relative residual must be within the geometric tolerance, or the rounding level scaled by the dimension.
        if (!(Math.Sqrt(residualSq) <= Math.Max(Tolerances.Geometric, 64.0 * QuadraticSpacesUtils.MachineEpsilon * n) * Math.Sqrt(normSq)))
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
    public TSubspace Trivector3D(LinFloat64Trivector3D tv)
    {
        if (Dimensions != 3)
            throw new InvalidOperationException();

        return Pseudoscalar(tv.Scalar123);
    }

    /// <summary>
    /// Builds a subspace of this space from the columns of a basis matrix, with the given weight. Set
    /// assumeOrthonormal only when the columns are already orthonormal. Otherwise the concrete class decides how the
    /// columns are handled.
    /// </summary>
    /// <param name="basisVectors">A matrix whose columns are the basis vectors, with one row per dimension.</param>
    /// <param name="weight">The scalar factor of the blade.</param>
    /// <param name="assumeOrthonormal">True if the columns are known to be orthonormal.</param>
    /// <returns>The subspace with the given basis and weight.</returns>
    public abstract TSubspace Subspace(RealMatrix basisVectors, double weight = 1.0, bool assumeOrthonormal = false);
    
    /// <summary>
    /// Wraps a subspace of the inner Grassmann space as a subspace of this space. A Grassmann subspace stores an
    /// orthonormal basis and carries the blade magnitude in its weight, so the wrapped subspace is the same blade
    /// of this space.
    /// </summary>
    /// <param name="subspace">The Grassmann subspace.</param>
    /// <returns>The same blade as a subspace of this space.</returns>
    /// <exception cref="ArgumentNullException">Thrown when subspace is null.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace Subspace(GrassmannSubspace subspace)
    {
        ArgumentNullException.ThrowIfNull(subspace);

        return Subspace(
            subspace.GetBasisMatrix(),
            subspace.Weight,
            true
        );
    }
    
    /// <summary>
    /// Builds a subspace from a rectangular array in which each row is one basis vector.
    /// </summary>
    /// <param name="vectors">The basis vectors, one per row.</param>
    /// <param name="weight">The scalar factor of the blade.</param>
    /// <param name="assumeOrthonormal">True if the rows are known to be orthonormal.</param>
    /// <returns>The subspace of those vectors.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace SubspaceFromRows(double[,] vectors, double weight = 1.0, bool assumeOrthonormal = false)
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
    public TSubspace SubspaceFromColumns(double[,] vectors, double weight = 1.0, bool assumeOrthonormal = false)
    {
        var matrix = DenseMatrix.Build.DenseOfArray(vectors);
        return Subspace(matrix, weight, assumeOrthonormal);
    }

    /// <summary>
    /// Builds a subspace from a sequence of vectors, each of which becomes one column of the basis matrix.
    /// </summary>
    /// <param name="vectors">The basis vectors, in order.</param>
    /// <param name="weight">The scalar factor of the blade.</param>
    /// <param name="assumeOrthonormal">True if the vectors are known to be orthonormal.</param>
    /// <returns>The subspace of those vectors.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace Subspace(IEnumerable<MathNet.Numerics.LinearAlgebra.Vector<double>> vectors, double weight = 1.0, bool assumeOrthonormal = false)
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
    public TSubspace Subspace(IReadOnlyDictionary<IndexSet, double> bladeTerms)
    {
        if (bladeTerms is null)
            throw new ArgumentNullException(nameof(bladeTerms));

        var tol = Tolerances.Zero;
        var n = Dimensions;

        var terms = new List<KeyValuePair<IndexSet, double>>(bladeTerms.Count);
        var k = -1;

        // Keep the non-negligible terms, and check their indices and grades.
        foreach (var kv in bladeTerms)
        {
            if (Math.Abs(kv.Value) <= tol)
                continue;

            var idxSet = kv.Key;

            if (idxSet.LastIndex >= n)
                throw new ArgumentException(
                    $"IndexSet {idxSet} contains indices outside the valid range [0, {n - 1}].",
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
            var vector = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(n);
            foreach (var (idxSet, coeff) in terms)
                vector[idxSet[0]] = coeff;

            return Vector(vector);
        }

        // Top grade: the blade is a multiple of the pseudoscalar.
        if (k == n)
        {
            return Pseudoscalar(pS);
        }

        // Intermediate grades: a basis with identity rows at the pivot indices.
        var basis = new DenseMatrix(n, k);
        var sArray = k <= 128 ? stackalloc int[k] : new int[k];
        for (var i = 0; i < k; i++)
            sArray[i] = S[i];

        for (var c = 0; c < k; c++)
            basis[sArray[c], c] = 1.0;

        // Fast path: index sets of spaces up to 64 dimensions are handled as 64-bit masks.
        if (n <= 64 && S.IsUInt64Set)
        {
            var sBits = S.ToUInt64();

            for (var r = 0; r < n; r++)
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
            for (var r = 0; r < n; r++)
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
    /// The hyperplane (grade n − 1 subspace) orthogonal to a Euclidean normal vector, with weight equal to the given
    /// weight times the length of the normal. The basis is the first n − 1 columns of a Householder reflection that
    /// maps the unit normal to a multiple of the last basis vector. Those columns are orthonormal and orthogonal to the
    /// normal. A zero normal gives a zero-weight subspace of the first n − 1 basis vectors.
    /// </summary>
    /// <param name="normal">The normal vector of the hyperplane, in Euclidean coordinates.</param>
    /// <param name="weight">A factor multiplying the length of the normal.</param>
    /// <returns>The hyperplane subspace.</returns>
    public TSubspace HyperplaneFromEuclideanNormal(MathNet.Numerics.LinearAlgebra.Vector<double> normal, double weight = 1d)
    {
        var n = Dimensions;
        var normMagnitude = normal.L2Norm();

        // A zero normal defines no hyperplane, so return a zero-weight subspace.
        if (normMagnitude < Tolerances.Zero)
        {
            var fallbackBasis = RealMatrix.Build.DenseIdentity(n, n).SubMatrix(0, n, 0, n - 1);
            return Subspace(fallbackBasis, 0.0, true);
        }

        // The length of the normal goes into the weight, and u is the unit normal.
        var finalWeight = weight * normMagnitude;
        var u = normal / normMagnitude;

        // Householder vector v = u + sign·e_last. The sign follows u's last component, which avoids cancellation.
        var sign = u[n - 1] >= 0.0 ? 1.0 : -1.0;
        var v = u.Clone();
        v[n - 1] += sign;

        var vSqNorm = v.L2Norm();
        vSqNorm *= vSqNorm;

        var basisData = new double[n * (n - 1)];

        // Householder reflection I − 2·v·vᵀ/‖v‖². It maps u to a multiple of the last basis vector, so its first n − 1
        // columns are orthonormal and orthogonal to u. The sign is applied to column 0 only.
        for (var j = 0; j < n - 1; j++)
        {
            var colSign = (j == 0) ? sign : 1.0;

            for (var i = 0; i < n; i++)
            {
                var delta = (i == j) ? 1.0 : 0.0;
                var h_ij = delta - (2.0 * v[i] * v[j]) / vSqNorm;

                basisData[j * n + i] = h_ij * colSign;
            }
        }

        var basisMatrix = RealMatrix.Build.Dense(n, n - 1, basisData);

        return Subspace(basisMatrix, finalWeight, assumeOrthonormal: true);
    }

    /// <summary>
    /// Builds the bivector whose skew-symmetric coefficient matrix is the given matrix C. The bivector of a plane with
    /// weight w and vectors u and v has coefficient matrix w(u vᵀ − v uᵀ). The concrete class supplies the representation.
    /// </summary>
    /// <param name="coefficientMatrix">The skew-symmetric coefficient matrix C.</param>
    /// <returns>The bivector with that coefficient matrix.</returns>
    public abstract TBivector BivectorFromCoefficientsMatrix(RealMatrix coefficientMatrix);

    /// <summary>
    /// Builds a bivector from a metric-skew isometry generator L, meaning M·L + Lᵀ·M = 0. The generator is first converted
    /// to a bivector coefficient matrix by the base helper, and the bivector is then built from that matrix.
    /// Throws ArgumentNullException for a null matrix.
    /// </summary>
    /// <param name="igMatrix">The metric-skew isometry generator.</param>
    /// <returns>The bivector of the generator.</returns>
    public TBivector BivectorFromIsometryGeneratorMatrix(RealMatrix igMatrix)
    {
        ArgumentNullException.ThrowIfNull(igMatrix);
        return BivectorFromCoefficientsMatrix(BivectorCoefficientsFromIsometryGeneratorMatrix(igMatrix));
    }

    /// <summary>
    /// Builds the bivector whose exponential is the given rotor matrix. The check that the matrix is the exponential of a
    /// bivector is a debug-only assertion, so it is not evaluated in release builds.
    /// </summary>
    /// <param name="rotor">The rotor matrix, the exponential of a bivector.</param>
    /// <returns>The bivector that the rotor matrix exponentiates.</returns>
    public TBivector BivectorFromRotorMatrix(RealMatrix rotor)
    {
        Debug.Assert(IsBivectorExp(rotor));

        return BivectorFromCoefficientsMatrix(
            BivectorCoefficientsMatrixFromRotorMatrix(rotor)
        );
    }

    /// <summary>
    /// Builds the bivector whose exponential is the given similitude. The similitude must be a proper rotation. Its
    /// logarithm matrix is taken, and that matrix is converted as an isometry generator. Throws ArgumentNullException for
    /// a null similitude and ArgumentException if it is not a proper rotation.
    /// </summary>
    /// <param name="similitude">The proper-rotation similitude.</param>
    /// <returns>The bivector whose exponential is the similitude.</returns>
    public TBivector BivectorFromRotorSimilitude(TSimilitude similitude)
    {
        ArgumentNullException.ThrowIfNull(similitude);

        // Only a proper rotation has a bivector logarithm.
        if (!similitude.IsProperRotation)
            throw new ArgumentException("Similitude must be a proper rotation to be mapped to a bivector.", nameof(similitude));

        var generator = similitude.GetLogarithmMatrix();
        return BivectorFromCoefficientsMatrix(BivectorCoefficientsFromIsometryGeneratorMatrix(generator));
    }

    /// <summary>The zero bivector, whose coefficient matrix is the n × n zero matrix.</summary>
    /// <returns>The zero bivector.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TBivector ZeroBivector()
    {
        return BivectorFromCoefficientsMatrix(DenseMatrix.Build.Dense(Dimensions, Dimensions, 0.0));
    }

    /// <summary>
    /// The bivector a ∧ b, with coefficient matrix a·bᵀ − b·aᵀ and weight one. Throws ArgumentException if either vector
    /// does not have the space dimension.
    /// </summary>
    /// <param name="a">The first vector.</param>
    /// <param name="b">The second vector.</param>
    /// <returns>The bivector of the two vectors.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TBivector BivectorFromOuterProduct(MathNet.Numerics.LinearAlgebra.Vector<double> a, MathNet.Numerics.LinearAlgebra.Vector<double> b)
    {
        if (a.Count != Dimensions || b.Count != Dimensions)
            throw new ArgumentException("Vector dimensions must match the space dimensions.");

        var matrix = a.ToColumnMatrix() * b.ToRowMatrix() - b.ToColumnMatrix() * a.ToRowMatrix();
        return BivectorFromCoefficientsMatrix(matrix);
    }

    /// <summary>
    /// The bivector of a grade-2 subspace, with coefficient matrix w(u vᵀ − v uᵀ). Here u and v are the first two basis
    /// vectors and w is the subspace weight. Throws ArgumentException if the subspace is not grade 2.
    /// </summary>
    /// <param name="subspace">The grade-2 subspace.</param>
    /// <returns>The bivector of the subspace.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TBivector BivectorFromSubspace(TSubspace subspace)
    {
        if (subspace.SubspaceDimensions != 2)
            throw new ArgumentException("Subspace must be exactly grade 2 (a 2-blade) to be converted to a bivector.");

        var u = subspace.BasisMatrix.Column(0);
        var v = subspace.BasisMatrix.Column(1);

        // Coefficient matrix of the 2-blade, scaled by the subspace weight.
        var matrix = (u.ToColumnMatrix() * v.ToRowMatrix() - v.ToColumnMatrix() * u.ToRowMatrix()) * subspace.Weight;

        return BivectorFromCoefficientsMatrix(matrix);
    }

    /// <summary>
    /// The sum of the bivectors of a sequence of grade-2 subspaces, starting from the zero bivector. Each blade must be grade 2.
    /// </summary>
    /// <param name="blades">The grade-2 subspaces to add.</param>
    /// <returns>The sum of their bivectors.</returns>
    public TBivector BivectorFromSubspaceSum(IEnumerable<TSubspace> blades)
    {
        TBivector result = ZeroBivector();

        // Add each blade's bivector into the running total.
        foreach (var blade in blades)
        {
            var bivector = BivectorFromSubspace(blade);
            result.AddInPlace(bivector);
        }

        return result;
    }

    /// <summary>
    /// Builds the similitude s·H(n₀)·H(n₁)·…·H(n(k−1)), where the reflection normals are the columns of
    /// <paramref name="normalVectors"/> and the scale is s. A matrix with no columns gives the scalar map s·I.
    /// The concrete class supplies the representation.
    /// </summary>
    /// <param name="normalVectors">The reflection normals, one per column.</param>
    /// <param name="scalingFactor">The scale s of the similitude.</param>
    /// <returns>The similitude.</returns>
    public abstract TSimilitude Similitude(RealMatrix normalVectors, double scalingFactor = 1);

    /// <summary>
    /// Builds the similitude exp(L) of a bivector from its coefficient matrix C, where L = C·M. The concrete class
    /// supplies the factorisation into reflections.
    /// </summary>
    /// <param name="bivector">The coefficient matrix C of the bivector.</param>
    /// <returns>The similitude of the bivector.</returns>
    public abstract TSimilitude SimilitudeFromBivectorCoefficientsMatrix(RealMatrix bivector);

    /// <summary>
    /// Builds the similitude of a metric-skew isometry generator L. The concrete class supplies the factorisation.
    /// The parameter name is bivector, but the argument is the generator matrix, as the method name says.
    /// </summary>
    /// <param name="bivector">The metric-skew isometry generator L.</param>
    /// <returns>The similitude exp(L).</returns>
    public abstract TSimilitude SimilitudeFromBivectorIsometryGeneratorMatrix(RealMatrix bivector);

    /// <summary>
    /// Builds the similitude s·R from an isometry R of this metric and a scale s. The concrete class supplies the
    /// factorisation of R into reflections.
    /// </summary>
    /// <param name="matrix">The isometry R.</param>
    /// <param name="scalingFactor">The scale s.</param>
    /// <returns>The similitude.</returns>
    public abstract TSimilitude SimilitudeFromIsometryMatrix(RealMatrix matrix, double scalingFactor);

    /// <summary>
    /// Builds the similitude of a matrix A that satisfies AᵀMA = s²M for some s &gt; 0. The scale s² is estimated by
    /// EstimateSimilarityScaleSquared, A is divided by s to give an isometry, and that isometry is passed to
    /// SimilitudeFromIsometryMatrix with the scale s. Throws ArgumentNullException for a null matrix, ArgumentException if
    /// the matrix is not square of the space dimension or if the estimated s² is not finite and positive.
    /// </summary>
    /// <param name="matrix">The similarity matrix A.</param>
    /// <returns>The similitude of A.</returns>
    public TSimilitude SimilitudeFromSimilarityMatrix(RealMatrix matrix)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        var n = Dimensions;
        if (matrix.RowCount != n || matrix.ColumnCount != n)
            throw new ArgumentException("Matrix must be square and match the space dimensions.", nameof(matrix));

        // Estimate s², which must be finite and positive for a similarity.
        var scaleSquared = EstimateSimilarityScaleSquared(matrix);
        if (!double.IsFinite(scaleSquared) || !(scaleSquared > 0.0))
            throw new ArgumentException("Matrix is not a similarity of this metric (s² is not positive).", nameof(matrix));

        // Divide by s to obtain the isometry part. A scale of exactly one needs no division.
        var scale = Math.Sqrt(scaleSquared);
        var isometry = scale == 1.0 ? matrix : matrix.Divide(scale);

        return SimilitudeFromIsometryMatrix(isometry, scale);
    }

    /// <summary>
    /// The similitude exp(L) of a grade-2 subspace B = w·(u ∧ v), where L = C·M and C = w(u vᵀ − v uᵀ), multiplied by the
    /// scale. The metric enters through the Gram entries ⟨u, u⟩, ⟨u, v⟩ and ⟨v, v⟩ and, in the general case, through
    /// Mu and Mv. The plane exponential is classified first. The identity gives the identity similitude, a reflection
    /// pair gives two reflections, and every other case uses the closed form exp(L) = I + F1·L + F2·L², which is then
    /// factorised. A bivector with weight zero gives the identity similitude. Throws InvalidOperationException if the
    /// subspace is not grade 2, and ArgumentException if the scale or the weight is not finite.
    /// </summary>
    /// <param name="bivector">The grade-2 subspace B.</param>
    /// <param name="scalingFactor">The scale multiplying the similitude.</param>
    /// <returns>The similitude exp(L) times the scale.</returns>
    public TSimilitude SimilitudeFromBivector(TSubspace bivector, double scalingFactor = 1d)
    {
        ArgumentNullException.ThrowIfNull(bivector);

        // Validate the grade, the scale and the weight.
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

        var n = Dimensions;
        var basis = bivector.BasisMatrix;
        var u = basis.Column(0);
        var v = basis.Column(1);
        var uValues = QuadraticSpacesUtils.ValuesOf(u);
        var vValues = QuadraticSpacesUtils.ValuesOf(v);

        // Metric Gram entries of the plane, and the Euclidean size of the basis, which sets the scale of the analysis.
        var g11 = InnerProduct(u, u);
        var g12 = InnerProduct(u, v);
        var g22 = InnerProduct(v, v);
        var euclideanScale = QuadraticSpacesUtils.Dot(uValues, uValues) + QuadraticSpacesUtils.Dot(vValues, vValues);

        // Classify the plane exponential from these numbers.
        var plane = PlaneExponential.Analyze(g11, g12, g22, euclideanScale, MetricEntryScale, weight);

        switch (plane.Kind)
        {
            // The plane exponential is the identity, so the similitude is the scaled identity.
            case PlaneExponential.PlaneExponentialKind.Identity:
                return IdentitySimilitude(scalingFactor);

            // The exponential is a product of two reflections, whose normals are combinations of u and v.
            case PlaneExponential.PlaneExponentialKind.ReflectionPair:
            {
                var normals = new DenseMatrix(n, 2);
                var values = normals.Values;

                for (var i = 0; i < n; i++)
                {
                    values[i] = plane.N1U * uValues[i] + plane.N1V * vValues[i];
                    values[n + i] = plane.N2U * uValues[i] + plane.N2V * vValues[i];
                }

                return Similitude(normals, scalingFactor);
            }

            // General case: build the closed-form matrix exp(L), then factorise it as an isometry.
            default:
            {
                var rotor = PlaneExponentialMatrix(u, v, uValues, vValues, g11, g12, g22, weight, plane.F1, plane.F2);
                return SimilitudeFromIsometryMatrix(rotor, scalingFactor);
            }
        }
    }

    /// <summary>
    /// The similitude of a bivector value. It is computed from the bivector's coefficient matrix by the abstract
    /// coefficient-matrix conversion.
    /// </summary>
    /// <param name="bivector">The bivector value.</param>
    /// <returns>The similitude of the bivector.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSimilitude SimilitudeFromBivector(TBivector bivector)
    {
        return SimilitudeFromBivectorCoefficientsMatrix(bivector.CoefficientsMatrix);
    }

    /// <summary>
    /// The identity similitude, which is the scalar map s·I with no reflections, where s is the scale.
    /// </summary>
    /// <param name="scalingFactor">The scale s.</param>
    /// <returns>The similitude with no reflection normals.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSimilitude IdentitySimilitude(double scalingFactor = 1.0)
    {
        return Similitude(new DenseMatrix(Dimensions, 0), scalingFactor);
    }

    /// <summary>
    /// The matrix exp(L) = I + F1·L + F2·L² for the plane generator L = w(u ṽᵀ − v ũᵀ), where ũ = Mu and ṽ = Mv. The
    /// squares are expanded through the Gram entries, so L² = w²[u(g12·ṽ − g22·ũ)ᵀ − v(g11·ṽ − g12·ũ)ᵀ]. The matrix is
    /// built with O(n²) operations.
    /// </summary>
    /// <param name="u">The first basis vector of the plane.</param>
    /// <param name="v">The second basis vector of the plane.</param>
    /// <param name="uValues">The coordinates of u as an array.</param>
    /// <param name="vValues">The coordinates of v as an array.</param>
    /// <param name="g11">The metric product ⟨u, u⟩.</param>
    /// <param name="g12">The metric product ⟨u, v⟩.</param>
    /// <param name="g22">The metric product ⟨v, v⟩.</param>
    /// <param name="weight">The bivector weight w.</param>
    /// <param name="f1">The coefficient F1 of the closed form.</param>
    /// <param name="f2">The coefficient F2 of the closed form.</param>
    /// <returns>The n × n matrix exp(L).</returns>
    private DenseMatrix PlaneExponentialMatrix(
        MathNet.Numerics.LinearAlgebra.Vector<double> u, MathNet.Numerics.LinearAlgebra.Vector<double> v,
        double[] uValues, double[] vValues,
        double g11, double g12, double g22, double weight, double f1, double f2)
    {
        var n = Dimensions;
        // Metric-weighted images ũ = Mu and ṽ = Mv.
        var mu = QuadraticSpacesUtils.ValuesOf(GetMetricWeightedVector(u));
        var mv = QuadraticSpacesUtils.ValuesOf(GetMetricWeightedVector(v));

        // Scaled coefficients of the linear term F1·L and the quadratic term F2·L².
        var a1 = f1 * weight;
        var a2 = f2 * weight * weight;

        // Coefficient vectors p and q, so that exp(L) = I + u·pᵀ + v·qᵀ.
        var p = new double[n];
        var q = new double[n];
        for (var j = 0; j < n; j++)
        {
            p[j] = a1 * mv[j] + a2 * (g12 * mv[j] - g22 * mu[j]);
            q[j] = -a1 * mu[j] - a2 * (g11 * mv[j] - g12 * mu[j]);
        }

        // Accumulate the rank-two correction onto the identity, column by column.
        var result = DenseMatrix.CreateIdentity(n);
        var values = result.Values;
        for (var j = 0; j < n; j++)
        {
            var offset = j * n;
            for (var i = 0; i < n; i++)
                values[offset + i] += uValues[i] * p[j] + vValues[i] * q[j];
        }

        return result;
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
    private sealed class SpectralAnalysis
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
    private void AddOrMerge(Dictionary<Complex, TSubspace> result, Complex key, RealMatrix basis)
    {
        // Merge with the existing basis for this key, or create a new entry.
        if (result.TryGetValue(key, out var existing))
            result[key] = Subspace(existing.GetBasisMatrix().Append(basis), 1.0, assumeOrthonormal: false);
        else
            result[key] = Subspace(basis, 1.0, assumeOrthonormal: true);
    }

    /// <summary>
    /// Abstract: the eigenspace decomposition of a real linear map on this space, keyed by complex eigenvalue. The
    /// concrete class supplies the method.
    /// </summary>
    /// <param name="linearMap">The square matrix of the linear map.</param>
    /// <returns>A dictionary from eigenvalue to the subspace of its eigenspace.</returns>
    public abstract Dictionary<Complex, TSubspace> GetInvariantEigenspaces(RealMatrix linearMap);

    /// <summary>
    /// The generalized eigenspaces of a real square matrix, keyed by the mean eigenvalue of each cluster. Complex pairs
    /// are keyed by the eigenvalue with positive imaginary part, and their subspace is the real invariant subspace of
    /// dimension twice the complex multiplicity. A zero map gives the whole space under key zero. Throws
    /// ArgumentNullException for a null matrix and ArgumentException for a non-square matrix.
    /// </summary>
    /// <param name="linearMap">The square matrix of the linear map.</param>
    /// <returns>A dictionary from eigenvalue to its generalized eigenspace.</returns>
    public Dictionary<Complex, TSubspace> GetGeneralizedEigenspaces(RealMatrix linearMap)
    {
        // if (IsEuclidean)
        // {
        //     // The Grassmann space runs the Schur-based spectral analysis and clustering
        //     var grassmannEigenspaces = 
        //         BaseGrassmannSpace.GetInvariantEigenspaces(linearMap);
        //
        //     var result1 = new Dictionary<Complex, TSubspace>(grassmannEigenspaces.Count);
        //
        //     foreach (var (eigenvalue, eigenspace) in grassmannEigenspaces)
        //         result1[eigenvalue] = Subspace(eigenspace);
        //
        //     return result1;
        // }
        
        ArgumentNullException.ThrowIfNull(linearMap);

        // The map must be square.
        var n = linearMap.RowCount;
        if (linearMap.ColumnCount != n)
            throw new ArgumentException("Matrix must be square");

        // An empty map has no eigenspaces.
        var result = new Dictionary<Complex, TSubspace>();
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
    public Dictionary<Complex, TSubspace> GetStandardEigenspaces(RealMatrix linearMap)
    {
        ArgumentNullException.ThrowIfNull(linearMap);

        // The map must be square.
        var n = linearMap.RowCount;
        if (linearMap.ColumnCount != n)
            throw new ArgumentException("Matrix must be square.");

        // An empty map has no eigenspaces.
        var results = new Dictionary<Complex, TSubspace>();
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
    /// One attempt at drawing k random normals. Each candidate is a random vector that is made metric-orthogonal to the
    /// normals already accepted, by Gram–Schmidt in two passes. A candidate is accepted when |⟨v, v⟩| is greater than
    /// the conditioning ratio times the product of ‖v‖ and ‖Mv‖, and it is then scaled to unit |⟨n, n⟩|. Returns false if some normal
    /// could not be drawn within the draw limit.
    /// </summary>
    /// <param name="rng">The random generator.</param>
    /// <param name="k">The number of normals to draw.</param>
    /// <param name="normals">Receives the dimension × k matrix whose columns are the normals. Its columns are valid only when the method returns true.</param>
    /// <returns>True if all k normals were drawn.</returns>
    private bool TryRandomOrthogonalNormals(Random rng, int k, out DenseMatrix normals)
    {
        var dim = Dimensions;
        normals = new DenseMatrix(dim, k);

        // Storage for the accepted normals, their metric norms ⟨n, n⟩, and one reusable candidate vector.
        var normData = normals.Values;
        var accepted = new DenseVector[k];
        var normSqs = new double[k];
        var v = new DenseVector(dim);

        for (var i = 0; i < k; i++)
        {
            var valid = false;

            for (var draw = 0; draw < RandomNormalMaxDraws && !valid; draw++)
            {
                // Random candidate, each coordinate uniform in [−1, 1).
                for (var j = 0; j < dim; j++)
                    v[j] = rng.NextDouble() * 2.0 - 1.0;

                // Metric Gram–Schmidt against the accepted normals, in two passes for numerical orthogonality.
                for (var pass = 0; pass < 2; pass++)
                {
                    for (var j = 0; j < i; j++)
                    {
                        var vj = accepted[j];
                        var tau = InnerProduct(v, vj) / normSqs[j];

                        for (var r = 0; r < dim; r++)
                            v[r] -= tau * vj[r];
                    }
                }

                // Conditioning test: the metric norm must not be small compared with the Euclidean and metric lengths.
                var sqNorm = NormSquared(v);
                var euclideanNorm = Math.Sqrt(QuadraticSpacesUtils.Dot(v.Values, v.Values));
                var weightedNorm = GetMetricWeightedVector(v).L2Norm();

                if (!(euclideanNorm > 0.0) || !(Math.Abs(sqNorm) > RandomNormalConditioningRatio * euclideanNorm * weightedNorm))
                    continue;

                // Scale so that |⟨n, n⟩| = 1, and store the candidate as column i.
                var invNorm = 1.0 / Math.Sqrt(Math.Abs(sqNorm));
                var offset = i * dim;
                for (var r = 0; r < dim; r++)
                    normData[offset + r] = v[r] * invNorm;

                // Record the accepted normal and its metric norm for the projections of later normals.
                accepted[i] = (DenseVector)normals.Column(i);
                normSqs[i] = NormSquared(accepted[i]);
                valid = true;
            }

            // No candidate passed the test for this normal within the draw limit.
            if (!valid)
                return false;
        }

        return true;
    }

    /// <summary>
    /// A random similitude s·H(n₀)·…·H(n(k−1)) with k random, mutually metric-orthogonal normals, each with |⟨n, n⟩| = 1.
    /// The number k must not exceed the rank of the metric, because a degenerate metric has no more mutually orthogonal
    /// non-null vectors. Throws ArgumentNullException for a null generator, ArgumentOutOfRangeException if k is outside
    /// 1 to the rank, and InvalidOperationException if no well-conditioned set of normals is found in the restart limit.
    /// </summary>
    /// <param name="rng">The random generator.</param>
    /// <param name="k">The number of reflections.</param>
    /// <param name="scale">The scale s of the similitude.</param>
    /// <returns>The random similitude.</returns>
    public TSimilitude RandomSimilitude(Random rng, int k, double scale = 1.0)
    {
        ArgumentNullException.ThrowIfNull(rng);

        // k must be between one and the space dimension.
        var dim = Dimensions;
        if (k < 1 || k > dim)
            throw new ArgumentOutOfRangeException(nameof(k), "k must be between 1 and the space dimensions.");

        // The number of mutually orthogonal non-null normals is limited by the rank of the metric.
        var rank = MetricRank;
        if (k > rank)
            throw new ArgumentOutOfRangeException(nameof(k), $"A metric of rank {rank} has at most {rank} mutually orthogonal non-null vectors (k = {k}).");

        // Retry the whole random draw until it yields a valid set of normals.
        for (var restart = 0; restart < RandomSimilitudeMaxRestarts; restart++)
        {
            if (TryRandomOrthogonalNormals(rng, k, out var normals))
                return Similitude(normals, scale);
        }

        throw new InvalidOperationException("Failed to generate well-conditioned, mutually metric-orthogonal non-null normals.");
    }

    /// <summary>
    /// A random scalar subspace whose weight is drawn from the range by the random generator.
    /// </summary>
    /// <param name="randomGenerator">The random generator.</param>
    /// <param name="minValue">The lower bound of the weight.</param>
    /// <param name="maxValue">The upper bound of the weight.</param>
    /// <returns>A random scalar subspace.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSubspace RandomScalar(Random randomGenerator, double minValue = -1, double maxValue = 1)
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
    public TSubspace RandomVector(Random randomGenerator, double minValue = -1, double maxValue = 1)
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
    public TSubspace RandomBivectorSubspace(Random randomGenerator, double minValue = -1, double maxValue = 1)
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
    public TSubspace RandomHyperplane(Random randomGenerator, double minValue = -1, double maxValue = 1)
    {
        var weight = randomGenerator.GetFloat64(minValue, maxValue);
        var normalVector = randomGenerator.GetMathNetRealVector(Dimensions, 1);
        return HyperplaneFromEuclideanNormal(normalVector, weight);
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
    public TSubspace RandomSubspace(int grade, Random randomGenerator, double minValue = -1, double maxValue = 1)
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
    public TBivector RandomBivector(Random randomGenerator, double minValue = -1, double maxValue = 1)
    {
        return BivectorFromCoefficientsMatrix(
            randomGenerator.GetMathNetRealSkewSymmetricDenseMatrix(Dimensions, minValue, maxValue)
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
    public string ToGaText(MathNet.Numerics.LinearAlgebra.Vector<double> vector, string[]? basisSubscripts = null)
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
    public string ToGaLaTeX(MathNet.Numerics.LinearAlgebra.Vector<double> vector, string[]? basisSubscripts = null)
    {
        return Vector(vector).ToGaLaTeX(basisSubscripts);
    }
}
