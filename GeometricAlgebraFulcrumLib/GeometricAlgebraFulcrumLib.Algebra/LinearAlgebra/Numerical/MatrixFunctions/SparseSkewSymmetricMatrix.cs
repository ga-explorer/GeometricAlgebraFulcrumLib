using System.Collections;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Processors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;
// ReSharper disable CompareOfFloatsByEqualityOperator
// ReSharper disable forControlEvents

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;

using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;
using RealMatrix = Matrix<double>;
using RealDenseMatrix = MathNet.Numerics.LinearAlgebra.Double.DenseMatrix;
using RealSparseMatrix = MathNet.Numerics.LinearAlgebra.Double.SparseMatrix;

/// <summary>
/// Sparse coordinate representation of a real n×n skew-symmetric matrix A (Aᵀ = −A),
/// i.e. the coefficient matrix of a Euclidean bivector.
///
/// Only strictly upper-triangular entries are stored, in canonical orientation i &lt; j.
/// A stored coefficient c for the pair (i, j) represents
///
///     A[i,j] =  c
///     A[j,i] = −c
///
/// and the diagonal is identically zero. Storage is a dictionary from packed (i, j) keys to
/// values, plus per-row adjacency lists. No dense matrix is formed unless a conversion is requested.
/// Enumeration yields the stored (upper-triangular) coefficients only.
/// </summary>
public sealed class SparseSkewSymmetricMatrix : IReadOnlyCollection<double>
{
    /// <summary>
    /// Packs an index pair into a 64-bit dictionary key as (i &lt;&lt; 32) | (uint)j.
    /// </summary>
    /// <param name="i">Row index, stored in the high 32 bits.</param>
    /// <param name="j">Column index, stored in the low 32 bits.</param>
    /// <returns>The 64-bit key identifying the ordered pair (i, j).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static long MakeKey(int i, int j) => ((long)i << 32) | (uint)j;

    /// <summary>
    /// Inverts <see cref="MakeKey"/>: recovers (i, j) from a packed 64-bit key.
    /// </summary>
    /// <param name="key">Key produced by <see cref="MakeKey"/>.</param>
    /// <returns>The tuple (I, J) with I = key >> 32 and J = key &amp; 0xFFFFFFFF.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static (int I, int J) SplitKey(long key) => ((int)(key >> 32), (int)(key & 0xFFFFFFFFL));


    /// <summary>
    /// Builds a sparse skew-symmetric matrix from a dense/sparse MathNet matrix.
    /// Entries with i &lt; j that are finite and not within <paramref name="zeroTolerance"/> of zero
    /// are copied; the lower triangle is implied by skew-symmetry.
    /// </summary>
    /// <param name="skewSymmetricMatrix">Source matrix; must be skew-symmetric up to <paramref name="zeroTolerance"/>.</param>
    /// <param name="zeroTolerance">Threshold below which an entry is treated as zero and skipped.</param>
    /// <returns>A new sparse matrix of the same dimension.</returns>
    /// <exception cref="ArgumentException">Thrown when the source is not skew-symmetric within the tolerance.</exception>
    public static SparseSkewSymmetricMatrix FromMatrix(RealMatrix skewSymmetricMatrix, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        // Reject inputs that are not skew-symmetric within the tolerance
        if (!skewSymmetricMatrix.IsSkewSymmetric(zeroTolerance))
            throw new ArgumentException(nameof(skewSymmetricMatrix));

        var result = new SparseSkewSymmetricMatrix(skewSymmetricMatrix.Size());

        // Copy only the strict upper triangle; the mirror entries follow from A[j,i] = −A[i,j]
        foreach (var (i, j, scalar) in skewSymmetricMatrix.EnumerateIndexed())
            if (i < j && !scalar.IsNaN() && !scalar.IsNearZero(zeroTolerance))
                result.SetSigned(i, j, scalar);

        return result;
    }

    /// <summary>
    /// Builds a sparse skew-symmetric matrix from a Euclidean bivector. The dimension is the
    /// bivector's vector-space dimension, but at least 2. Terms that are NaN or near zero are skipped.
    /// </summary>
    /// <param name="bivector">Source bivector.</param>
    /// <param name="zeroTolerance">Threshold below which a coefficient is treated as zero.</param>
    /// <returns>A new sparse matrix of dimension max(2, VSpaceDimensions).</returns>
    public static SparseSkewSymmetricMatrix FromBivector(XGaFloat64Bivector bivector, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        // A skew-symmetric matrix needs at least two basis directions
        var dimensions = int.Max(2, bivector.VSpaceDimensions);
        var result = new SparseSkewSymmetricMatrix(dimensions);

        // SetSigned normalizes the orientation of each (i, j) pair
        foreach (var (i, j, scalar) in bivector.IndexScalarTuples)
            if (!scalar.IsNaN() && !scalar.IsNearZero(zeroTolerance))
                result.SetSigned(i, j, scalar);

        return result;
    }

    /// <summary>
    /// Builds a sparse skew-symmetric matrix from a Euclidean bivector embedded in an explicitly
    /// given dimension. Terms that are NaN or near zero are skipped.
    /// </summary>
    /// <param name="bivector">Source bivector.</param>
    /// <param name="dimensions">Target dimension; must be at least the bivector's vector-space dimension.</param>
    /// <param name="zeroTolerance">Threshold below which a coefficient is treated as zero.</param>
    /// <returns>A new sparse matrix of the given dimension.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="dimensions"/> is smaller than the bivector's dimension.</exception>
    public static SparseSkewSymmetricMatrix FromBivector(XGaFloat64Bivector bivector, int dimensions, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        // The target space must contain the bivector's space
        if (dimensions < bivector.VSpaceDimensions)
            throw new ArgumentOutOfRangeException(nameof(dimensions));

        var result = new SparseSkewSymmetricMatrix(dimensions);

        foreach (var (i, j, scalar) in bivector.IndexScalarTuples)
            if (!scalar.IsNaN() && !scalar.IsNearZero(zeroTolerance))
                result.SetSigned(i, j, scalar);

        return result;
    }

    /// <summary>
    /// Builds a sparse skew-symmetric matrix from a general quadratic-space bivector.
    /// Terms that are NaN or near zero are skipped.
    /// </summary>
    /// <param name="bivector">Source bivector.</param>
    /// <param name="zeroTolerance">Threshold below which a coefficient is treated as zero.</param>
    /// <returns>A new sparse matrix with the bivector's dimension.</returns>
    public static SparseSkewSymmetricMatrix FromBivector(QuadraticBivectorBase bivector, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        var result = new SparseSkewSymmetricMatrix(bivector.Dimensions);

        foreach (var (i, j, scalar) in bivector.EnumerateIndexed())
            if (!scalar.IsNaN() && !scalar.IsNearZero(zeroTolerance))
                result.SetSigned(i, j, scalar);

        return result;
    }

    /// <summary>
    /// Creates a random sparse skew-symmetric matrix having the given imaginary eigenvalues.
    /// Each non-zero eigenvalue σ contributes the conjugate pair ±iσ; the resulting spectrum is
    /// then randomized by a random sequence of plane rotations, producing a matrix with a
    /// random sparsity pattern but exactly the prescribed eigenvalue magnitudes.
    /// </summary>
    /// <param name="eigenvalues">Imaginary parts σ of the eigenvalues ±iσ; near-zero values are ignored and duplicates are merged.</param>
    /// <param name="minTerms">Minimum number of non-zero terms requested; clamped to [2, 2n(n − 1)].</param>
    /// <param name="zeroTolerance">Threshold below which a coefficient is treated as zero.</param>
    /// <returns>A random sparse skew-symmetric matrix of dimension n = number of complex eigenvalues.</returns>
    public static SparseSkewSymmetricMatrix RandomFromEigenvalues(IEnumerable<double> eigenvalues, int minTerms, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        // Keep distinct, non-negligible magnitudes σ
        var imaginaryEigenvalues =
            eigenvalues.Where(v => !v.IsNearZero(zeroTolerance)).Distinct();

        var complexEigenvalues = new List<Complex>();

        // Build the spectrum: ±iσ for each σ (a zero value would add a single zero eigenvalue)
        foreach (var v in imaginaryEigenvalues)
        {
            if (v.IsZero())
            {
                complexEigenvalues.Add(Complex.Zero);
                continue;
            }

            complexEigenvalues.Add(new Complex(0, v));
            complexEigenvalues.Add(new Complex(0, -v));
        }

        // n is the resulting dimension; at most 2n(n − 1) upper-triangular terms can exist
        var n = complexEigenvalues.Count;
        var maxTerms = 2 * n * (n - 1);
        minTerms = int.Max(2, int.Min(minTerms, maxTerms));

        // Generate a random real matrix with the desired spectrum and sparsity
        var matrix =
            complexEigenvalues
                .ToArray()
                .GetRandomRealSparseMatrixFromEigenvalues(minTerms, zeroTolerance);

        var result = new SparseSkewSymmetricMatrix(n);

        // Keep the strict upper triangle of the generated matrix
        foreach (var (i, j, scalar) in matrix.EnumerateIndexed())
            if (i < j && !scalar.IsNaN() && !scalar.IsNearZero(zeroTolerance))
                result.SetSigned(i, j, scalar);

        return result;
    }


    /// <summary>
    /// Stored coefficients, keyed by <see cref="MakeKey"/>(i, j) with i &lt; j (canonical orientation).
    /// The value is A[i,j]; A[j,i] = −A[i,j] is implicit. Entries are never exactly zero.
    /// </summary>
    private readonly Dictionary<long, double> _terms;

    /// <summary>
    /// Adjacency lists: for each index i, the indices j such that (i, j) is a stored term in either
    /// orientation (j &gt; i or j &lt; i). Lists are unordered; removal overwrites the removed slot with the
    /// final element to avoid shifting. An index is present only while its list is non-empty.
    /// </summary>
    private readonly Dictionary<int, List<int>> _neighbors;


    /// <summary>
    /// Dimension n of the n×n matrix.
    /// </summary>
    public int Size { get; }

    /// <summary>
    /// Number of stored terms, i.e. the count of non-zero strictly upper-triangular entries.
    /// The dense matrix has 2·Count non-zero entries.
    /// </summary>
    public int Count => _terms.Count;

    /// <summary>
    /// Signed access to the dense entry A[i,j] without materializing the matrix.
    /// </summary>
    /// <param name="i">Row index.</param>
    /// <param name="j">Column index.</param>
    /// <param name="value">Value to assign to A[i,j] (and −value to A[j,i]); ignored when i = j.</param>
    /// <returns>A[i,j]: 0 on the diagonal, the stored coefficient for i &lt; j, its negation for i &gt; j.</returns>
    /// <exception cref="InvalidOperationException">Thrown by the setter when <paramref name="value"/> is NaN or infinite.</exception>
    public double this[int i, int j]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => GetSigned(i, j);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set => SetSigned(i, j, value);
    }

    /// <summary>
    /// Fraction of dense storage actually used: SparsityFactor = Count / Size²
    /// (stored upper-triangular terms over total dense entries).
    /// </summary>
    public double SparsityFactor => Count / ((double)Size * Size);

    /// <summary>
    /// Creates an empty n×n sparse skew-symmetric matrix.
    /// </summary>
    /// <param name="dimension">Dimension n; must be at least 1.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="dimension"/> is less than 1.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SparseSkewSymmetricMatrix(int dimension)
    {
        if (dimension < 1)
            throw new ArgumentException("Dimension must be positive.");

        Size = dimension;
        _terms = new Dictionary<long, double>();
        _neighbors = new Dictionary<int, List<int>>();
    }

    /// <summary>
    /// Creates a sparse skew-symmetric matrix that takes ownership of pre-built term and
    /// adjacency dictionaries (used by <see cref="Clone"/> and <see cref="Scale"/>).
    /// </summary>
    /// <param name="dimension">Dimension n.</param>
    /// <param name="terms">Term dictionary keyed by <see cref="MakeKey"/>; must be consistent with <paramref name="neighbors"/>.</param>
    /// <param name="neighbors">Adjacency lists consistent with <paramref name="terms"/>.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private SparseSkewSymmetricMatrix(int dimension, Dictionary<long, double> terms, Dictionary<int, List<int>> neighbors)
    {
        Size = dimension;
        _terms = terms;
        _neighbors = neighbors;
    }


    /// <summary>
    /// Checks whether every non-negligible stored term lies on the first super-diagonal, i.e.
    /// A[i,j] ≠ 0 only when j = i + 1.
    /// </summary>
    /// <param name="zeroTolerance">Threshold below which a term is ignored.</param>
    /// <returns>True when the matrix is tridiagonal (skew-tridiagonal: only super/sub-diagonals are non-zero).</returns>
    public bool IsTridiagonal(double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        // Any non-zero term outside the first super-diagonal disqualifies the matrix
        foreach (var (i, j, _) in EnumerateIndexed(zeroTolerance))
            if (i + 1 != j) return false;

        return true;
    }

    /// <summary>
    /// Sums the squares of the stored coefficients: Σᵢ&lt;ⱼ aᵢⱼ².
    /// Because each term appears twice in the dense matrix, this equals ‖A‖F² / 2.
    /// </summary>
    /// <returns>The value ‖A‖F² / 2.</returns>
    public double NormSquared()
    {
        var sum = 0.0;

        // Single pass over the values only
        foreach (var value in _terms.Values)
            sum += value * value;

        return sum;
    }

    /// <summary>
    /// Squared distance between two sparse matrices, computed over the stored
    /// upper-triangular terms: Σ over all keys k of (A[k] − B[k])², where a missing term is 0.
    /// This equals ‖A − B‖F² / 2.
    /// </summary>
    /// <param name="other">Matrix of the same dimension to compare against.</param>
    /// <returns>‖A − B‖F² / 2.</returns>
    /// <exception cref="ArgumentException">Thrown when the dimensions differ.</exception>
    public double DifferenceNormSquared(SparseSkewSymmetricMatrix other)
    {
        if (other.Size != Size)
            throw new ArgumentException("Dimension mismatch.");

        var sum = 0.0;

        // Pass 1: every term of this matrix contributes (a − b)², with b = 0 when the key is absent in other.
        // CollectionsMarshal gives a direct ref into the dictionary's storage, avoiding a value copy.
        foreach (var kv in _terms)
        {
            ref double bRef = ref CollectionsMarshal.GetValueRefOrNullRef(other._terms, kv.Key);
            double b = Unsafe.IsNullRef(ref bRef) ? 0.0 : bRef;

            var d = kv.Value - b;
            sum += d * d;
        }

        // Pass 2: terms present only in other contribute b² (terms already visited in pass 1 are skipped)
        foreach (var kv in other._terms)
        {
            ref double aRef = ref CollectionsMarshal.GetValueRefOrNullRef(_terms, kv.Key);
            if (Unsafe.IsNullRef(ref aRef))
            {
                sum += kv.Value * kv.Value;
            }
        }

        return sum;
    }

    /// <summary>
    /// Squared Frobenius norm ‖A‖F² = 2·Σᵢ&lt;ⱼ aᵢⱼ² = 2·<see cref="NormSquared"/>,
    /// since every stored term appears twice in the dense matrix.
    /// </summary>
    /// <returns>‖A‖F².</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double FrobeniusNormSquared()
    {
        return 2.0 * NormSquared();
    }

    /// <summary>
    /// Sums value² over the stored terms (i, j) for which pair[i] ≠ j, i.e. entries that do not
    /// couple index i with its designated partner. The result is half the dense squared norm
    /// of the off-block part.
    /// </summary>
    /// <param name="pair">Partner array: pair[i] is the index expected to be paired with i. Must have length ≥ Size.</param>
    /// <returns>Σ over terms with pair[i] ≠ j of aᵢⱼ².</returns>
    public double OffBlockSquared(int[] pair)
    {
        var sum = 0.0;

        // Every stored term is tested against the pairing; matched terms are skipped
        foreach (var (i, j, value) in EnumerateIndexed())
        {
            if (pair[i] != j)
                sum += value * value;
        }

        return sum;
    }

    /// <summary>
    /// Returns the signed dense entry A[i,j].
    /// </summary>
    /// <param name="i">Row index.</param>
    /// <param name="j">Column index.</param>
    /// <returns>0 when i = j; the stored coefficient when i &lt; j; −coefficient when i &gt; j.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double GetSigned(int i, int j)
    {
        // Diagonal is identically zero; the orientation decides the sign
        if (i == j) return 0.0;
        if (i < j) return GetUnsigned(i, j);
        return -GetUnsigned(j, i);
    }

    /// <summary>
    /// Looks up the stored coefficient for a canonically oriented pair (i, j) with i &lt; j.
    /// </summary>
    /// <param name="i">Smaller index.</param>
    /// <param name="j">Larger index.</param>
    /// <returns>The stored value, or 0 when the pair is absent.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private double GetUnsigned(int i, int j)
    {
        // Ref-based lookup avoids Dictionary<K,V>.TryGetValue value copying
        ref double valRef = ref CollectionsMarshal.GetValueRefOrNullRef(_terms, MakeKey(i, j));
        return Unsafe.IsNullRef(ref valRef) ? 0.0 : valRef;
    }

    /// <summary>
    /// Assigns A[i,j] = value and A[j,i] = −value. The pair is normalized to the canonical
    /// orientation (i &lt; j) by swapping the indices and negating the value; a value of exactly 0
    /// removes the term (and its adjacency entries) instead of storing it.
    /// </summary>
    /// <param name="i">Row index.</param>
    /// <param name="j">Column index; the assignment is a no-op when i = j.</param>
    /// <param name="value">Finite coefficient to store.</param>
    /// <exception cref="InvalidOperationException">Thrown when <paramref name="value"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetSigned(int i, int j, double value)
    {
        // Diagonal entries are always zero for a skew-symmetric matrix, so nothing is stored
        if (i == j) return;

        // Non-finite coefficients would silently corrupt every computation; refuse them
        if (double.IsNaN(value) || double.IsInfinity(value))
            throw new InvalidOperationException("Non-finite bivector coefficient encountered.");

        // Canonical orientation: A[j,i] = −A[i,j]
        if (i > j)
        {
            (i, j) = (j, i);
            value = -value;
        }

        var key = MakeKey(i, j);

        if (value == 0.0)
        {
            // Exact zero: drop the term and keep the adjacency lists consistent
            if (_terms.Remove(key))
                RemoveNeighbor(i, j);
        }
        else
        {
            // Single hash lookup for both insert and update
            ref double valRef = ref CollectionsMarshal.GetValueRefOrAddDefault(_terms, key, out bool exists);
            if (!exists) AddNeighbor(i, j);
            valRef = value;
        }
    }

    /// <summary>
    /// Adds delta to A[i,j] (and −delta to A[j,i]); the result is stored via <see cref="SetSigned"/>,
    /// so cancellation to exactly 0 removes the term.
    /// </summary>
    /// <param name="i">Row index.</param>
    /// <param name="j">Column index.</param>
    /// <param name="delta">Increment to add.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AddSigned(int i, int j, double delta)
    {
        SetSigned(i, j, GetSigned(i, j) + delta);
    }

    /// <summary>
    /// Registers the pair (i, j) in both adjacency lists: j is appended to the list of i and
    /// i to the list of j. Lists are created on demand.
    /// </summary>
    /// <param name="i">First index.</param>
    /// <param name="j">Second index.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void AddNeighbor(int i, int j)
    {
        // Ref-based access creates the list lazily when the index is seen for the first time
        ref List<int> si = ref CollectionsMarshal.GetValueRefOrAddDefault(_neighbors, i, out bool existsI)!;
        if (!existsI) si = [];
        si.Add(j);

        ref List<int> sj = ref CollectionsMarshal.GetValueRefOrAddDefault(_neighbors, j, out bool existsJ)!;
        if (!existsJ) sj = [];
        sj.Add(i);
    }

    /// <summary>
    /// Unregisters the pair (i, j) from both adjacency lists. Empty lists are removed from the
    /// dictionary so that a missing key always means "no stored terms in this row".
    /// </summary>
    /// <param name="i">First index.</param>
    /// <param name="j">Second index.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void RemoveNeighbor(int i, int j)
    {
        // Each side is handled independently; either may already be absent
        if (_neighbors.TryGetValue(i, out var si))
        {
            RemoveFromListFast(si, j);
            if (si.Count == 0) _neighbors.Remove(i);
        }

        if (_neighbors.TryGetValue(j, out var sj))
        {
            RemoveFromListFast(sj, i);
            if (sj.Count == 0) _neighbors.Remove(j);
        }
    }

    /// <summary>
    /// Removes the first occurrence of a value from a list in O(len) time without shifting:
    /// the matching slot is overwritten with the final element and the last slot is removed.
    /// The list order is not preserved.
    /// </summary>
    /// <param name="list">List to modify.</param>
    /// <param name="value">Value to remove; ignored when absent.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void RemoveFromListFast(List<int> list, int value)
    {
        var span = CollectionsMarshal.AsSpan(list);
        for (int k = 0; k < span.Length; k++)
        {
            if (span[k] == value)
            {
                int last = span.Length - 1;
                // Overwrite the match with the final element, then drop the final slot
                if (k < last)
                    list[k] = span[last];

                list.RemoveAt(last);
                return;
            }
        }
    }

    /// <summary>
    /// Deletes every stored term whose magnitude |aᵢⱼ| ≤ zeroTolerance.
    /// </summary>
    /// <param name="zeroTolerance">Inclusive magnitude threshold; the call is a no-op when ≤ 0.</param>
    public void RemoveSmallTerms(double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        // Nothing to prune with a non-positive tolerance or an empty matrix
        if (zeroTolerance <= 0.0 || _terms.Count == 0)
            return;

        // The dictionary cannot be mutated while enumerating, so collect keys first
        long[] removeKeys = System.Buffers.ArrayPool<long>.Shared.Rent(_terms.Count);
        int removeCount = 0;

        // Pass 1: collect the keys of the small terms
        foreach (var kv in _terms)
        {
            if (Math.Abs(kv.Value) <= zeroTolerance)
                removeKeys[removeCount++] = kv.Key;
        }

        // Pass 2: delete the collected terms and update the adjacency lists
        if (removeCount > 0)
        {
            for (int i = 0; i < removeCount; i++)
            {
                long key = removeKeys[i];
                var (u, v) = SplitKey(key);

                if (_terms.Remove(key))
                    RemoveNeighbor(u, v);
            }
        }

        System.Buffers.ArrayPool<long>.Shared.Return(removeKeys);
    }

    /// <summary>
    /// Applies the plane rotation given by a polar angle θ (cos θ, sin θ) in the (rowIndex, colIndex) plane.
    /// </summary>
    /// <param name="rowIndex">First index p of the rotation plane.</param>
    /// <param name="colIndex">Second index q of the rotation plane.</param>
    /// <param name="angle">Polar angle θ supplying cos θ and sin θ.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ApplyPlaneRotation(int rowIndex, int colIndex, LinFloat64PolarAngle angle)
    {
        var (angleCos, angleSin) = angle;
        ApplyPlaneRotation(rowIndex, colIndex, angleCos, angleSin);
    }

    /// <summary>
    /// Applies the orthogonal similarity transform A' = Rᵀ·A·R, where R is the plane rotation in
    /// the (p, q) = (rowIndex, colIndex) plane with R[p,p] = R[q,q] = cos θ, R[p,q] = −sin θ, R[q,p] = sin θ.
    /// Only rows/columns p and q change: for every k ∉ {p, q},
    /// A'[p,k] = cos θ·A[p,k] − sin θ·A[q,k] and A'[q,k] = sin θ·A[p,k] + cos θ·A[q,k];
    /// A'[p,q] = A[p,q]. The result is skew-symmetric.
    /// </summary>
    /// <param name="rowIndex">First index p of the rotation plane.</param>
    /// <param name="colIndex">Second index q of the rotation plane; the call is a no-op when equal to <paramref name="rowIndex"/>.</param>
    /// <param name="angleCos">Cosine of θ (or a value proportional to it; the pair is normalized).</param>
    /// <param name="angleSin">Sine of θ (or a value proportional to it; the pair is normalized).</param>
    /// <exception cref="InvalidOperationException">Thrown when either parameter is NaN or infinite.</exception>
    public void ApplyPlaneRotation(int rowIndex, int colIndex, double angleCos, double angleSin)
    {
        // A rotation in a degenerate plane is the identity
        if (rowIndex == colIndex) return;

        // Non-finite parameters cannot produce a meaningful rotation
        if (double.IsNaN(angleCos) || double.IsNaN(angleSin) || double.IsInfinity(angleCos) || double.IsInfinity(angleSin))
            throw new InvalidOperationException("Non-finite rotation parameters.");

        // Normalize (cos θ, sin θ) to unit length; a zero pair is the identity as well
        var norm = Math.Sqrt(angleCos * angleCos + angleSin * angleSin);
        if (norm == 0.0) return;

        angleCos /= norm;
        angleSin /= norm;

        // Identity rotation within 1e-15: skip the work
        if (Math.Abs(angleSin) <= 1e-15 && Math.Abs(angleCos - 1.0) <= 1e-15)
            return;

        // Only indices adjacent to p or q are affected
        _neighbors.TryGetValue(rowIndex, out var np);
        _neighbors.TryGetValue(colIndex, out var nq);

        int countP = np?.Count ?? 0;
        int countQ = nq?.Count ?? 0;

        // No stored terms in either row: nothing changes
        if (countP == 0 && countQ == 0)
            return;

        // Rent a buffer sized to the upper bound of affected indices
        int[] affected = System.Buffers.ArrayPool<int>.Shared.Rent(countP + countQ);
        int affectedCount = 0;

        // Collect neighbors of p, excluding q itself (the entry A[p,q] is invariant)
        if (np != null)
        {
            foreach (int k in CollectionsMarshal.AsSpan(np))
            {
                if (k != colIndex) affected[affectedCount++] = k;
            }
        }

        // Collect neighbors of q, excluding p itself (may introduce duplicates with the list above)
        if (nq != null)
        {
            foreach (int k in CollectionsMarshal.AsSpan(nq))
            {
                if (k != rowIndex) affected[affectedCount++] = k;
            }
        }

        // Sort and deduplicate in place so that each index k is processed exactly once
        if (affectedCount > 1)
        {
            Array.Sort(affected, 0, affectedCount);
            int uniqueCount = 1;
            for (int i = 1; i < affectedCount; i++)
            {
                if (affected[i] != affected[i - 1])
                    affected[uniqueCount++] = affected[i];
            }
            affectedCount = uniqueCount;
        }

        // Rotate the two entries of each affected column k:
        //   a = A[p,k], b = A[q,k] (signed values)
        //   A'[p,k] = cos θ·a − sin θ·b,  A'[q,k] = sin θ·a + cos θ·b
        for (int i = 0; i < affectedCount; i++)
        {
            int k = affected[i];

            double a = GetUnsignedFast(rowIndex, k);
            double b = GetUnsignedFast(colIndex, k);

            var newA = angleCos * a - angleSin * b;
            var newB = angleSin * a + angleCos * b;

            UpdateOrAddFast(rowIndex, k, newA);
            UpdateOrAddFast(colIndex, k, newB);
        }

        System.Buffers.ArrayPool<int>.Shared.Return(affected);
        return;

        // Reads the signed entry A[u,v] via a ref lookup (0 when absent); the name is historical,
        // the returned value carries the sign of the orientation.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        double GetUnsignedFast(int u, int v)
        {
            // Canonical orientation reads the stored value directly
            if (u < v)
            {
                ref double valRef = ref CollectionsMarshal.GetValueRefOrNullRef(_terms, MakeKey(u, v));
                return Unsafe.IsNullRef(ref valRef) ? 0.0 : valRef;
            }
            // Reverse orientation negates the stored value
            else
            {
                ref double valRef = ref CollectionsMarshal.GetValueRefOrNullRef(_terms, MakeKey(v, u));
                return Unsafe.IsNullRef(ref valRef) ? 0.0 : -valRef;
            }
        }

        // Writes A[u,v] = value: re-canonicalizes the orientation (swap + negate when u > v),
        // removes the term on an exact zero, and keeps the adjacency lists in sync.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void UpdateOrAddFast(int u, int v, double value)
        {
            if (u > v)
            {
                (u, v) = (v, u);
                value = -value;
            }

            var key = MakeKey(u, v);

            if (value == 0.0)
            {
                // Cancellation: drop the term and its adjacency entries
                if (_terms.Remove(key))
                    RemoveNeighbor(u, v);
            }
            else
            {
                // Insert or update with a single lookup; new terms register their adjacency
                ref double valRef = ref CollectionsMarshal.GetValueRefOrAddDefault(_terms, key, out bool exists);
                if (!exists) AddNeighbor(u, v);
                valRef = value;
            }
        }
    }


    /// <summary>
    /// Creates a deep copy: the term dictionary is copied and every adjacency list is
    /// replicated into a new list.
    /// </summary>
    /// <returns>An independent matrix with the same Size, terms and adjacency structure.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SparseSkewSymmetricMatrix Clone()
    {
        var termsCopy = new Dictionary<long, double>(_terms);

        // Pre-size the dictionary and copy each list explicitly
        var neighborsCopy = new Dictionary<int, List<int>>(_neighbors.Count);
        foreach (var kv in _neighbors)
            neighborsCopy.Add(kv.Key, [..kv.Value]);

        return new SparseSkewSymmetricMatrix(Size, termsCopy, neighborsCopy);
    }

    /// <summary>
    /// Converts to a MathNet matrix, choosing dense storage when the matrix is not sufficiently
    /// sparse: returns <see cref="ToSparseMatrix"/> when SparsityFactor &lt; sparsityThreshold,
    /// otherwise <see cref="ToDenseMatrix"/>.
    /// </summary>
    /// <param name="sparsityThreshold">Sparsity factor below which sparse storage is used.</param>
    /// <param name="zeroTolerance">Threshold below which a term is omitted.</param>
    /// <returns>The dense or sparse n×n matrix.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix ToMatrix(double sparsityThreshold = 0.2, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        return (SparsityFactor < sparsityThreshold)
            ? ToSparseMatrix(zeroTolerance)
            : ToDenseMatrix(zeroTolerance);
    }

    /// <summary>
    /// Materializes the full dense n×n matrix A, writing both A[i,j] = c and A[j,i] = −c
    /// for each stored term with |c| &gt; zeroTolerance.
    /// </summary>
    /// <param name="zeroTolerance">Threshold below which a term is treated as zero.</param>
    /// <returns>The dense skew-symmetric matrix.</returns>
    public RealDenseMatrix ToDenseMatrix(double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        var matrix = RealDenseMatrix.Create(Size, Size, 0d);

        foreach (var (i, j, scalar) in EnumerateIndexed(zeroTolerance))
        {
            matrix[i, j] = scalar;
            matrix[j, i] = -scalar;
        }

        return matrix;
    }

    /// <summary>
    /// Converts to a MathNet sparse matrix, writing both A[i,j] = c and A[j,i] = −c
    /// for each stored term with |c| &gt; zeroTolerance.
    /// </summary>
    /// <param name="zeroTolerance">Threshold below which a term is treated as zero.</param>
    /// <returns>The sparse skew-symmetric matrix.</returns>
    public RealSparseMatrix ToSparseMatrix(double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        var matrix = RealSparseMatrix.Create(Size, Size, 0d);

        foreach (var (i, j, scalar) in EnumerateIndexed(zeroTolerance))
        {
            matrix[i, j] = scalar;
            matrix[j, i] = -scalar;
        }

        return matrix;
    }

    /// <summary>
    /// Converts to a Euclidean XGa bivector using the default Euclidean processor.
    /// </summary>
    /// <param name="zeroTolerance">Threshold below which a term is omitted.</param>
    /// <returns>The bivector Σ aᵢⱼ·eᵢ∧eⱼ over the stored terms.</returns>
    public XGaFloat64Bivector ToXGaBivector(double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        var composer = XGaFloat64EuclideanProcessor.Instance.CreateBivectorComposer();

        foreach (var (i, j, scalar) in EnumerateIndexed(zeroTolerance))
        {
            composer.SetBivectorTerm(i, j, scalar);
        }

        return composer.GetBivector();
    }

    /// <summary>
    /// Converts to an XGa bivector for the given processor.
    /// </summary>
    /// <param name="processor">Geometric algebra processor defining the basis.</param>
    /// <param name="zeroTolerance">Threshold below which a term is omitted.</param>
    /// <returns>The bivector Σ aᵢⱼ·eᵢ∧eⱼ over the stored terms.</returns>
    public XGaFloat64Bivector ToBivector(XGaFloat64Processor processor, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        var composer = processor.CreateBivectorComposer();

        foreach (var (i, j, scalar) in EnumerateIndexed(zeroTolerance))
        {
            composer.SetBivectorTerm(i, j, scalar);
        }

        return composer.GetBivector();
    }

    /// <summary>
    /// Converts to a Euclidean bivector by way of the (dense or sparse) coefficient matrix.
    /// </summary>
    /// <param name="space">Target Euclidean quadratic space.</param>
    /// <param name="zeroTolerance">Threshold below which a term is omitted.</param>
    /// <returns>The bivector in <paramref name="space"/> with this coefficient matrix.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanBivector ToBivector(EuclideanQuadraticSpace space, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        return space.BivectorFromCoefficientsMatrix(ToMatrix(zeroTolerance));
    }

    /// <summary>
    /// Converts to a canonical bivector by way of the (dense or sparse) coefficient matrix.
    /// </summary>
    /// <param name="space">Target canonical quadratic space.</param>
    /// <param name="zeroTolerance">Threshold below which a term is omitted.</param>
    /// <returns>The bivector in <paramref name="space"/> with this coefficient matrix.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalBivector ToBivector(CanonicalQuadraticSpace space, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        return space.BivectorFromCoefficientsMatrix(ToMatrix(zeroTolerance));
    }

    /// <summary>
    /// Converts to a Sylvester bivector by way of the (dense or sparse) coefficient matrix.
    /// </summary>
    /// <param name="space">Target Sylvester quadratic space.</param>
    /// <param name="zeroTolerance">Threshold below which a term is omitted.</param>
    /// <returns>The bivector in <paramref name="space"/> with this coefficient matrix.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SylvesterBivector ToBivector(SylvesterQuadraticSpace space, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        return space.BivectorFromCoefficientsMatrix(ToMatrix(zeroTolerance));
    }

    /// <summary>
    /// Computes a dimensionless clustering index of the eigenvalue magnitudes without an
    /// eigendecomposition. The eigenvalues of a real skew-symmetric matrix are ±iσₖ (k = 1..m,
    /// m = ⌊Size/2⌋), and
    ///
    ///     C = (2·m·‖A²‖F²) / (‖A‖F²)² = (mean of σₖ⁴) / (mean of σₖ²)² ≥ 1.
    ///
    /// C ≈ 1 means the magnitudes σₖ are (nearly) identical — perfectly clustered; large C means
    /// they are widely dispersed.
    /// </summary>
    /// <returns>C; 1 when the matrix is (numerically) zero.</returns>
    public double GetClusteringIndex()
    {
        // T1 = ‖A‖F²
        var t1 = FrobeniusNormSquared();

        // A zero (or numerically negligible) matrix is treated as perfectly clustered
        if (t1 <= 1e-15)
            return 1.0;

        double t2 = 0.0; // T2 = ‖A²‖F², accumulated row by row

        // Rent a dense scratch row of length Size
        var bRow = System.Buffers.ArrayPool<double>.Shared.Rent(Size);

        for (int i = 0; i < Size; i++)
        {
            // Rows without stored terms contribute nothing to A²
            if (!_neighbors.TryGetValue(i, out var neighborsI))
                continue;

            // Reset only the active part of the scratch row
            Array.Clear(bRow, 0, Size);

            // Row i of A²: (A²)ᵢⱼ = Σₖ aᵢₖ·aₖⱼ, visiting only k adjacent to i and j adjacent to k
            foreach (int k in CollectionsMarshal.AsSpan(neighborsI))
            {
                double aik = GetSigned(i, k);

                if (_neighbors.TryGetValue(k, out var neighborsK))
                {
                    foreach (int j in CollectionsMarshal.AsSpan(neighborsK))
                    {
                        double akj = GetSigned(k, j);
                        bRow[j] += aik * akj;
                    }
                }
            }

            // Add this row's contribution Σⱼ (A²)ᵢⱼ² to T2
            for (int j = 0; j < Size; j++)
            {
                double val = bRow[j];
                if (val != 0.0)
                    t2 += val * val;
            }
        }

        System.Buffers.ArrayPool<double>.Shared.Return(bRow);

        // m = ⌊Size/2⌋ is the maximum number of canonical planes (eigenvalue pairs)
        int m = Size / 2;

        return (2.0 * m * t2) / (t1 * t1);
    }


    /// <summary>
    /// Runs the Schur reduction of this matrix, which exposes the matrix functions
    /// (Exp, power, absolute value, pseudo-inverse, Cayley transform) on the result.
    /// </summary>
    /// <param name="options">Optional reduction configuration; null selects the defaults.</param>
    /// <returns>The decomposition result wrapping the orthogonal transformation and the reduced form.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SparseSkewSymmetricMatrixSchurReduction.Result GetSchurReduction(SparseSkewSymmetricMatrixSchurReduction.Config? options = null)
    {
        var composer = new SparseSkewSymmetricMatrixSchurReduction(Size, options);

        return composer.Decompose(this);
    }

    /// <summary>
    /// Reduces the skew-symmetric matrix to skew-tridiagonal form T = Qᵀ·A·Q by a sequence of
    /// Householder reflections H = I − 2·v·vᵀ applied as A ← H·A·H. The work is done on a dense
    /// row-major copy because the reflections cause complete fill-in of the active submatrix,
    /// which would be prohibitive in sparse storage.
    /// </summary>
    /// <param name="tolerance">Tolerance for zero checks: columns with ‖x‖ ≤ tolerance are skipped and near-zero super-diagonal entries are dropped.</param>
    /// <returns>The tridiagonal matrix T and the Householder vectors v (length Size, one per applied reflection); Q = H₁·H₂·…·Hₖ.</returns>
    public (SparseSkewSymmetricMatrix TridiagonalMatrix, RealVector[] HouseholderVectors)
        ToTridiagonal(double tolerance = Float64Utils.DefaultTolerance)
    {
        var householderVectors = new List<RealVector>(Size);

        // A matrix of dimension ≤ 2 is already tridiagonal
        if (Size <= 2)
            return (Clone(), householderVectors.ToArray());

        // Flatten to a row-major array of length Size²; entry A[i,j] lives at index i·Size + j
        double[] matrixA = new double[Size * Size];

        // Expand both triangles from the stored terms
        foreach (var kv in _terms)
        {
            var (i, j) = SplitKey(kv.Key);
            matrixA[i * Size + j] = kv.Value;
            matrixA[j * Size + i] = -kv.Value;
        }

        // Sweep columns 0 .. Size − 3; the last two columns are already in tridiagonal position
        for (int k = 0; k < Size - 2; k++)
        {
            // Stage 1: ‖x‖ where x = A[k+1..n−1, k] is the part of column k below the sub-diagonal
            double normX2 = 0.0;
            for (int i = k + 1; i < Size; i++)
            {
                double val = matrixA[i * Size + k];
                normX2 += val * val;
            }

            double normX = Math.Sqrt(normX2);
            if (normX <= tolerance)
                continue; // Nothing below the sub-diagonal: column k is already reduced

            // Stage 2: Householder vector v = x + sign(x₀)·‖x‖·e₁ (e₁ = unit vector at index k+1).
            // Choosing sign(x₀) (with sign(0) = +1) makes v₀ = x₀ + sign·‖x‖ never cancel, which
            // avoids the loss of accuracy that would occur for x₀ < 0 with the minus sign.
            double[] v = new double[Size];
            double x0 = matrixA[(k + 1) * Size + k];
            double sign = x0 >= 0.0 ? 1.0 : -1.0;

            double v0 = x0 + sign * normX;
            v[k + 1] = v0;

            double normV2 = v0 * v0;
            for (int i = k + 2; i < Size; i++)
            {
                v[i] = matrixA[i * Size + k];
                normV2 += v[i] * v[i];
            }

            double normV = Math.Sqrt(normV2);
            if (normV <= tolerance)
                continue;

            // Normalize v so that H = I − 2·v·vᵀ is orthogonal
            for (int i = k + 1; i < Size; i++)
            {
                v[i] /= normV;
            }

            // Stage 3: w = 2·A_sub·v over the active submatrix A_sub = A[k+1.., k+1..]
            double[] w = new double[Size];
            for (int i = k + 1; i < Size; i++)
            {
                double sum = 0.0;
                for (int j = k + 1; j < Size; j++)
                {
                    sum += matrixA[i * Size + j] * v[j];
                }
                w[i] = 2.0 * sum;
            }

            // Stage 4: rank-2 skew update A_sub ← A_sub + v·wᵀ − w·vᵀ.
            // For skew A, vᵀ·A·v = 0, hence H·A·H = A + v·wᵀ − w·vᵀ. Only the strict upper
            // triangle is computed; the lower triangle is filled by skew-symmetry.
            for (int i = k + 1; i < Size; i++)
            {
                for (int j = i + 1; j < Size; j++)
                {
                    double delta = v[i] * w[j] - w[i] * v[j];
                    double newVal = matrixA[i * Size + j] + delta;

                    matrixA[i * Size + j] = newVal;
                    matrixA[j * Size + i] = -newVal;
                }
            }

            // Stage 5: the reflection maps x to −sign(x₀)·‖x‖·e₁; write that value into the
            // sub-diagonal/super-diagonal and zero the rest of column k and row k explicitly.
            double newX0 = -sign * normX;
            matrixA[(k + 1) * Size + k] = newX0;
            matrixA[k * Size + (k + 1)] = -newX0;

            for (int i = k + 2; i < Size; i++)
            {
                matrixA[i * Size + k] = 0.0;
                matrixA[k * Size + i] = 0.0;
            }

            householderVectors.Add(v.ToMathNetDenseVector());
        }

        // Stage 6: extract the super-diagonal entries into a fresh sparse matrix
        var tridiagonalMatrix = new SparseSkewSymmetricMatrix(Size);
        for (int i = 0; i < Size - 1; i++)
        {
            double val = matrixA[i * Size + (i + 1)];
            if (Math.Abs(val) > tolerance)
                tridiagonalMatrix.SetSigned(i, i + 1, val);
        }

        Debug.Assert(tridiagonalMatrix.IsTridiagonal(tolerance));

        return (tridiagonalMatrix, householderVectors.ToArray());
    }

    /// <summary>
    /// Computes the matrix exponential exp(A) via the Schur reduction.
    /// </summary>
    /// <param name="options">Optional reduction configuration; null selects the defaults.</param>
    /// <returns>The orthogonal matrix exp(A).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix Exp(SparseSkewSymmetricMatrixSchurReduction.Config? options = null)
    {
        return GetSchurReduction(options).GetExp();
    }

    /// <summary>
    /// Computes the square A² directly in sparse form. Since (A²)ᵀ = Aᵀ·Aᵀ = (−A)·(−A) = A²,
    /// the result is symmetric and is stored as a <see cref="SparseSymmetricMatrix"/>.
    /// </summary>
    /// <param name="zeroTolerance">Threshold below which an entry of A² is omitted.</param>
    /// <returns>The symmetric matrix A².</returns>
    public SparseSymmetricMatrix Square(double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        var result = new SparseSymmetricMatrix(Size);

        // Rent a dense scratch row of length Size
        var bRow = System.Buffers.ArrayPool<double>.Shared.Rent(Size);

        for (int i = 0; i < Size; i++)
        {
            // Rows without stored terms give a zero row of A²
            if (!_neighbors.TryGetValue(i, out var neighborsI))
                continue;

            // Reset only the active part of the scratch row
            Array.Clear(bRow, 0, Size);

            // Row i of A²: (A²)ᵢⱼ = Σₖ aᵢₖ·aₖⱼ, visiting only k adjacent to i and j adjacent to k.
            // A² is symmetric, so only j ≥ i is accumulated.
            foreach (int k in CollectionsMarshal.AsSpan(neighborsI))
            {
                double aik = GetSigned(i, k);

                if (_neighbors.TryGetValue(k, out var neighborsK))
                {
                    foreach (int j in CollectionsMarshal.AsSpan(neighborsK))
                    {
                        // Upper triangle only (j ≥ i); the symmetric matrix fills the mirror entry
                        if (j >= i)
                        {
                            double akj = GetSigned(k, j);
                            bRow[j] += aik * akj;
                        }
                    }
                }
            }

            // Store the non-negligible entries of row i (columns j ≥ i)
            for (int j = i; j < Size; j++)
            {
                double val = bRow[j];
                if (Math.Abs(val) > zeroTolerance)
                    result.Set(i, j, val);
            }
        }

        System.Buffers.ArrayPool<double>.Shared.Return(bRow);

        return result;
    }

    /// <summary>
    /// Computes −A² directly in sparse form. For real skew-symmetric A, −A² = Aᵀ·A is symmetric
    /// positive semi-definite, so the result is stored as a <see cref="SparseSymmetricMatrix"/>.
    /// </summary>
    /// <param name="zeroTolerance">Threshold below which an entry of −A² is omitted.</param>
    /// <returns>The symmetric positive semi-definite matrix −A².</returns>
    public SparseSymmetricMatrix NegativeSquare(double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        var result = new SparseSymmetricMatrix(Size);

        // Rent a dense scratch row of length Size
        var bRow = System.Buffers.ArrayPool<double>.Shared.Rent(Size);

        for (int i = 0; i < Size; i++)
        {
            // Rows without stored terms give a zero row of A²
            if (!_neighbors.TryGetValue(i, out var neighborsI))
                continue;

            // Reset only the active part of the scratch row
            Array.Clear(bRow, 0, Size);

            // Row i of A²: (A²)ᵢⱼ = Σₖ aᵢₖ·aₖⱼ; only j ≥ i is accumulated because −A² is symmetric
            foreach (int k in CollectionsMarshal.AsSpan(neighborsI))
            {
                double aik = GetSigned(i, k);

                if (_neighbors.TryGetValue(k, out var neighborsK))
                {
                    foreach (int j in CollectionsMarshal.AsSpan(neighborsK))
                    {
                        // Upper triangle only (j ≥ i)
                        if (j >= i)
                        {
                            double akj = GetSigned(k, j);
                            bRow[j] += aik * akj;
                        }
                    }
                }
            }

            // Store the negated non-negligible entries of row i (columns j ≥ i)
            for (int j = i; j < Size; j++)
            {
                double val = -bRow[j];
                if (Math.Abs(val) > zeroTolerance)
                    result.Set(i, j, val);
            }
        }

        System.Buffers.ArrayPool<double>.Shared.Return(bRow);

        return result;
    }

    /// <summary>
    /// Computes −A² via the Schur reduction as a general MathNet matrix.
    /// </summary>
    /// <param name="options">Optional reduction configuration; null selects the defaults.</param>
    /// <returns>The matrix −A².</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix NegativeSquare(SparseSkewSymmetricMatrixSchurReduction.Config? options = null)
    {
        return GetSchurReduction(options).GetNegativeSquare();
    }

    /// <summary>
    /// Computes Aᵖᵒʷᵉʳ via the Schur reduction and returns it immediately.
    /// </summary>
    /// <param name="power">Exponent; semantics are defined by the Schur reduction.</param>
    /// <param name="options">Optional reduction configuration; null selects the defaults.</param>
    /// <returns>The matrix Aᵖᵒʷᵉʳ.</returns>
    public RealMatrix Power(int power, SparseSkewSymmetricMatrixSchurReduction.Config? options = null)
    {
        return GetSchurReduction(options).GetPower(power);

        // Unreachable: exponentiation by squaring kept for reference.
        // It computes Aᵖᵒʷᵉʳ from the sparse matrix in O(log(power)) sparse products, starting from
        // the identity and squaring the base after each bit of the exponent.
        if (power < 0) throw new ArgumentOutOfRangeException(nameof(power), "Power must be non-negative.");
        if (power == 0) return RealSparseMatrix.CreateIdentity(Size);

        RealSparseMatrix result = RealSparseMatrix.CreateIdentity(Size);
        RealSparseMatrix baseVal = ToSparseMatrix();

        while (power > 0)
        {
            if ((power & 1) != 0)
                result = (RealSparseMatrix)result.Multiply(baseVal);

            power >>= 1;
            if (power > 0)
                baseVal = (RealSparseMatrix)baseVal.Multiply(baseVal);
        }

        return result;
    }

    /// <summary>
    /// Computes the absolute value |A| = √(Aᵀ·A) = √(−A²) via the Schur reduction.
    /// </summary>
    /// <param name="options">Optional reduction configuration; null selects the defaults.</param>
    /// <returns>The symmetric positive semi-definite matrix |A|.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix AbsoluteValue(SparseSkewSymmetricMatrixSchurReduction.Config? options = null)
    {
        return GetSchurReduction(options).GetAbsoluteValue();
    }

    /// <summary>
    /// Computes the Moore–Penrose pseudo-inverse A⁺ via the Schur reduction.
    /// </summary>
    /// <param name="options">Optional reduction configuration; null selects the defaults.</param>
    /// <returns>The matrix A⁺.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix PseudoInverse(SparseSkewSymmetricMatrixSchurReduction.Config? options = null)
    {
        return GetSchurReduction(options).GetPseudoInverse();
    }

    /// <summary>
    /// Computes the Cayley transform (I − A)·(I + A)⁻¹ via the Schur reduction.
    /// </summary>
    /// <param name="options">Optional reduction configuration; null selects the defaults.</param>
    /// <returns>The orthogonal matrix (I − A)·(I + A)⁻¹.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix CayleyTransform(SparseSkewSymmetricMatrixSchurReduction.Config? options = null)
    {
        return GetSchurReduction(options).GetCayleyTransform();
    }


    /// <summary>
    /// Enumerates the stored coefficients (strictly upper-triangular entries only, no mirror copies).
    /// </summary>
    /// <returns>A read-only view of the stored values.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyCollection<double> Enumerate()
    {
        return _terms.Values;
    }

    /// <summary>
    /// Enumerates all stored terms as (I, J, Value) with I &lt; J.
    /// </summary>
    /// <returns>Lazy sequence of (i, j, A[i,j]).</returns>
    public IEnumerable<(int I, int J, double Value)> EnumerateIndexed()
    {
        foreach (var kv in _terms)
        {
            var (i, j) = SplitKey(kv.Key);
            yield return (i, j, kv.Value);
        }
    }

    /// <summary>
    /// Enumerates the stored terms as (I, J, Value) with I &lt; J, skipping values within
    /// <paramref name="zeroTolerance"/> of zero.
    /// </summary>
    /// <param name="zeroTolerance">Threshold below which a term is skipped.</param>
    /// <returns>Lazy sequence of (i, j, A[i,j]) for the non-negligible terms.</returns>
    public IEnumerable<(int I, int J, double Value)> EnumerateIndexed(double zeroTolerance)
    {
        foreach (var kv in _terms)
        {
            if (kv.Value.IsNearZero(zeroTolerance)) continue;

            var (i, j) = SplitKey(kv.Key);
            yield return (i, j, kv.Value);
        }
    }

    /// <summary>
    /// Returns the dictionary's struct enumerator over the stored values, so that a
    /// duck-typed foreach avoids boxing and interface dispatch.
    /// </summary>
    /// <returns>Enumerator over the stored coefficients.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Dictionary<long, double>.ValueCollection.Enumerator GetEnumerator()
    {
        return _terms.Values.GetEnumerator();
    }

    /// <summary>
    /// Explicit IEnumerable&lt;double&gt; implementation: enumerates the stored coefficients.
    /// </summary>
    /// <returns>Enumerator over the stored coefficients.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    IEnumerator<double> IEnumerable<double>.GetEnumerator()
    {
        return _terms.Values.GetEnumerator();
    }

    /// <summary>
    /// Explicit IEnumerable implementation: enumerates the stored coefficients.
    /// </summary>
    /// <returns>Enumerator over the stored coefficients.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    IEnumerator IEnumerable.GetEnumerator()
    {
        return _terms.Values.GetEnumerator();
    }

    /// <summary>
    /// Element-wise sum this + b of two skew-symmetric matrices. Result is skew-symmetric.
    /// The term dictionaries are merged key by key; sums that cancel to exactly 0 remove the term.
    /// </summary>
    /// <param name="b">Summand of the same dimension.</param>
    /// <param name="zeroTolerance">Threshold applied to the result by <see cref="RemoveSmallTerms"/>.</param>
    /// <returns>The skew-symmetric matrix this + b.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="b"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the dimensions differ.</exception>
    public SparseSkewSymmetricMatrix Add(SparseSkewSymmetricMatrix b, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        if (b is null) throw new ArgumentNullException(nameof(b));
        if (Size != b.Size)
            throw new ArgumentException("Dimension mismatch.");

        // Seed the result from the operand with more terms so that fewer insertions are needed
        var (big, small) =
            Count >= b.Count ? (this, b) : (b, this);

        var result = big.Clone();

        // Merge each term of the smaller operand into the result
        foreach (var kv in small._terms)
        {
            long key = kv.Key;
            ref double cur = ref CollectionsMarshal.GetValueRefOrNullRef(result._terms, key);
            double newVal = (Unsafe.IsNullRef(ref cur) ? 0.0 : cur) + kv.Value;

            if (newVal == 0.0)
            {
                // Exact cancellation: remove the existing term and its adjacency entries
                if (!Unsafe.IsNullRef(ref cur))
                {
                    result._terms.Remove(key);
                    var (i, j) = SplitKey(key);
                    result.RemoveNeighbor(i, j);
                }
            }
            else
            {
                if (Unsafe.IsNullRef(ref cur))
                {
                    // New term: the earlier null ref may be invalidated by an insertion, so fetch a fresh ref
                    ref double addRef = ref CollectionsMarshal.GetValueRefOrAddDefault(result._terms, key, out _);
                    addRef = newVal;
                    var (i, j) = SplitKey(key);
                    result.AddNeighbor(i, j);
                }
                else
                {
                    // Existing term: overwrite in place through the ref
                    cur = newVal;
                }
            }
        }

        // Drop numerically negligible entries according to the tolerance
        result.RemoveSmallTerms(zeroTolerance);
        return result;
    }

    /// <summary>
    /// Element-wise difference this − b of two skew-symmetric matrices. Result is skew-symmetric.
    /// The term dictionaries are merged key by key; differences that cancel to exactly 0 remove the term.
    /// </summary>
    /// <param name="b">Subtrahend of the same dimension.</param>
    /// <param name="zeroTolerance">Threshold applied to the result by <see cref="RemoveSmallTerms"/>.</param>
    /// <returns>The skew-symmetric matrix this − b.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="b"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the dimensions differ.</exception>
    public SparseSkewSymmetricMatrix Subtract(SparseSkewSymmetricMatrix b, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        if (b is null) throw new ArgumentNullException(nameof(b));
        if (Size != b.Size)
            throw new ArgumentException("Dimension mismatch.");

        var result = Clone();

        // Subtract each term of b from the result
        foreach (var kv in b._terms)
        {
            long key = kv.Key;
            ref double cur = ref CollectionsMarshal.GetValueRefOrNullRef(result._terms, key);
            double newVal = (Unsafe.IsNullRef(ref cur) ? 0.0 : cur) - kv.Value;

            if (newVal == 0.0)
            {
                // Exact cancellation: remove the existing term and its adjacency entries
                if (!Unsafe.IsNullRef(ref cur))
                {
                    result._terms.Remove(key);
                    var (i, j) = SplitKey(key);
                    result.RemoveNeighbor(i, j);
                }
            }
            else
            {
                if (Unsafe.IsNullRef(ref cur))
                {
                    // New term (−b): insert it and register its adjacency
                    ref double addRef = ref CollectionsMarshal.GetValueRefOrAddDefault(result._terms, key, out _);
                    addRef = newVal;
                    var (i, j) = SplitKey(key);
                    result.AddNeighbor(i, j);
                }
                else
                {
                    // Existing term: overwrite in place through the ref
                    cur = newVal;
                }
            }
        }

        // Drop numerically negligible entries according to the tolerance
        result.RemoveSmallTerms(zeroTolerance);
        return result;
    }

    /// <summary>
    /// Scalar multiplication s·A. Result is skew-symmetric.
    /// </summary>
    /// <param name="scalar">Scale factor s.</param>
    /// <returns>The skew-symmetric matrix s·A (empty when s = 0).</returns>
    public SparseSkewSymmetricMatrix Scale(double scalar)
    {
        // Scaling by zero annihilates every term
        if (scalar == 0.0)
            return new SparseSkewSymmetricMatrix(Size);

        var termsCopy = new Dictionary<long, double>(_terms.Count);
        var neighborsCopy = new Dictionary<int, List<int>>(_neighbors.Count);

        // Copy terms with the scaled values
        foreach (var kv in _terms)
            termsCopy.Add(kv.Key, kv.Value * scalar);

        // The sparsity pattern is unchanged, so the adjacency lists are copied as-is
        foreach (var kv in _neighbors)
            neighborsCopy.Add(kv.Key, [..kv.Value]);

        return new SparseSkewSymmetricMatrix(Size, termsCopy, neighborsCopy);
    }

    /// <summary>
    /// Negation −A. For a skew-symmetric matrix this coincides with the transpose.
    /// </summary>
    /// <returns>The skew-symmetric matrix −A.</returns>
    public SparseSkewSymmetricMatrix Negate() => Scale(-1.0);

    /// <summary>
    /// Transpose Aᵀ. For a skew-symmetric matrix Aᵀ = −A.
    /// </summary>
    /// <returns>The skew-symmetric matrix Aᵀ = −A.</returns>
    public SparseSkewSymmetricMatrix Transpose() => Negate();

    /// <summary>
    /// In-place element-wise accumulation this += other. Terms that cancel to exactly 0 are removed.
    /// Self-addition (a += a) is handled as scaling by 2 so that the dictionary is not mutated while enumerated.
    /// </summary>
    /// <param name="other">Summand of the same dimension (may be this instance).</param>
    /// <param name="zeroTolerance">Threshold applied afterwards by <see cref="RemoveSmallTerms"/> when positive.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="other"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the dimensions differ.</exception>
    public void AddInPlace(SparseSkewSymmetricMatrix other, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        if (other is null) throw new ArgumentNullException(nameof(other));
        if (other.Size != Size)
            throw new ArgumentException("Dimension mismatch.");

        // a += a  ⟺  a *= 2; avoids mutating _terms while iterating it.
        if (ReferenceEquals(other, this))
        {
            ScaleInPlace(2.0);
            return;
        }

        // Merge each term of other into this instance
        foreach (var kv in other._terms)
        {
            long key = kv.Key;
            ref double cur = ref CollectionsMarshal.GetValueRefOrNullRef(_terms, key);
            double newVal = (Unsafe.IsNullRef(ref cur) ? 0.0 : cur) + kv.Value;

            if (newVal == 0.0)
            {
                // Exact cancellation: remove the existing term and its adjacency entries
                if (!Unsafe.IsNullRef(ref cur))
                {
                    _terms.Remove(key);
                    var (i, j) = SplitKey(key);
                    RemoveNeighbor(i, j);
                }
            }
            else
            {
                if (Unsafe.IsNullRef(ref cur))
                {
                    // New term: insert it and register its adjacency
                    ref double addRef = ref CollectionsMarshal.GetValueRefOrAddDefault(_terms, key, out _);
                    addRef = newVal;
                    var (i, j) = SplitKey(key);
                    AddNeighbor(i, j);
                }
                else
                {
                    // Existing term: overwrite in place through the ref
                    cur = newVal;
                }
            }
        }

        // Prune only when a positive tolerance is given
        if (zeroTolerance > 0.0)
            RemoveSmallTerms(zeroTolerance);
    }

    /// <summary>
    /// In-place scalar multiplication this *= scalar.
    /// </summary>
    /// <param name="scalar">Scale factor; 0 clears the matrix, 1 is a no-op.</param>
    public void ScaleInPlace(double scalar)
    {
        // Scaling by zero removes every term
        if (scalar == 0.0)
        {
            _terms.Clear();
            _neighbors.Clear();
            return;
        }

        // Multiplying by 1 changes nothing
        if (scalar == 1.0)
            return;

        // Dictionary<,>.ValueCollection exposes no writable span, so the keys are snapshotted
        // into a list and each value is updated through the indexer.
        List<long> keys = new List<long>(_terms.Keys);
        foreach (var key in keys)
            _terms[key] *= scalar;
    }

    /// <summary>
    /// General matrix product C = A·B of two skew-symmetric matrices. The result is in general
    /// neither symmetric nor skew-symmetric and is returned as a MathNet <see cref="RealSparseMatrix"/>.
    /// No dense n×n matrix is formed.
    ///
    /// Uses Gustavson's sparse row accumulator: for each row i of A, the rows of B indexed by the
    /// non-zero columns of row i are scaled by aᵢₖ and accumulated into a dense scratch row, guarded
    /// by a "filled" list and version stamps so that no O(n) clearing per row is needed. The cost per
    /// row is O(nnz(rowᵢ(A)) · avg nnz(row(B))).
    /// </summary>
    /// <param name="other">Right factor B of the same dimension.</param>
    /// <param name="zeroTolerance">Threshold below which an accumulated entry is omitted.</param>
    /// <returns>The sparse matrix C = A·B with Cᵢⱼ = Σₖ aᵢₖ·bₖⱼ.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="other"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the dimensions differ.</exception>
    public RealSparseMatrix Multiply(SparseSkewSymmetricMatrix other, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        if (other is null) throw new ArgumentNullException(nameof(other));
        if (other.Size != Size)
            throw new ArgumentException("Dimension mismatch.");

        var result = RealSparseMatrix.Create(Size, Size, 0d);

        // Sparse accumulator (SPA): acc[j] holds the running value, stamp[j] records the row for
        // which acc[j] was last reset, filled[] lists the touched columns of the current row.
        var acc    = System.Buffers.ArrayPool<double>.Shared.Rent(Size);
        var stamp  = System.Buffers.ArrayPool<int>.Shared.Rent(Size);
        var filled = System.Buffers.ArrayPool<int>.Shared.Rent(Size);
        Array.Clear(stamp, 0, Size);
        int currentStamp = 0;

        try
        {
            for (int i = 0; i < Size; i++)
            {
                // Row i of A is empty ⇒ row i of C is empty
                if (!_neighbors.TryGetValue(i, out var niA))
                    continue;

                // A fresh stamp marks every acc[j] as "not yet touched" for this row
                currentStamp++;
                int filledCount = 0;

                // For each non-zero aᵢₖ, add aᵢₖ · (row k of B) into the accumulator
                var spanA = CollectionsMarshal.AsSpan(niA);
                for (int t = 0; t < spanA.Length; t++)
                {
                    int k = spanA[t];
                    double aik = GetSignedFast(this, i, k);
                    if (aik == 0.0) continue;

                    if (!other._neighbors.TryGetValue(k, out var nkB))
                        continue;

                    var spanB = CollectionsMarshal.AsSpan(nkB);
                    for (int s = 0; s < spanB.Length; s++)
                    {
                        int j = spanB[s];
                        double bkj = GetSignedFast(other, k, j);
                        if (bkj == 0.0) continue;

                        double v = aik * bkj;
                        // First touch of column j in this row: reset and record it
                        if (stamp[j] != currentStamp)
                        {
                            stamp[j] = currentStamp;
                            acc[j] = 0.0;
                            filled[filledCount++] = j;
                        }
                        acc[j] += v;
                    }
                }

                // Scatter the accumulated row into the result, skipping negligible entries
                for (int f = 0; f < filledCount; f++)
                {
                    int j = filled[f];
                    double v = acc[j];
                    if (Math.Abs(v) > zeroTolerance)
                        result[i, j] = v;
                }
            }
        }
        finally
        {
            System.Buffers.ArrayPool<double>.Shared.Return(acc);
            System.Buffers.ArrayPool<int>.Shared.Return(stamp);
            System.Buffers.ArrayPool<int>.Shared.Return(filled);
        }

        return result;
    }

    /// <summary>
    /// Commutator [A, B] = A·B − B·A of two skew-symmetric matrices.
    /// Since (A·B)ᵀ = Bᵀ·Aᵀ = B·A, the commutator equals A·B − (A·B)ᵀ, which is skew-symmetric,
    /// so the result is stored in the canonical sparse skew form. The two products are accumulated
    /// into one shared sparse row accumulator per row rather than formed separately; only the strict
    /// upper triangle (j &gt; i) is stored.
    /// </summary>
    /// <param name="other">Right operand B of the same dimension.</param>
    /// <param name="zeroTolerance">Threshold below which an accumulated entry is omitted.</param>
    /// <returns>The skew-symmetric matrix [A, B].</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="other"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the dimensions differ.</exception>
    public SparseSkewSymmetricMatrix Commutator(SparseSkewSymmetricMatrix other, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        if (other is null) throw new ArgumentNullException(nameof(other));
        if (other.Size != Size)
            throw new ArgumentException("Dimension mismatch.");

        var result = new SparseSkewSymmetricMatrix(Size);

        // Sparse accumulator with version stamps (same scheme as Multiply)
        var acc    = System.Buffers.ArrayPool<double>.Shared.Rent(Size);
        var stamp  = System.Buffers.ArrayPool<int>.Shared.Rent(Size);
        var filled = System.Buffers.ArrayPool<int>.Shared.Rent(Size);
        Array.Clear(stamp, 0, Size);
        int currentStamp = 0;

        try
        {
            for (int i = 0; i < Size; i++)
            {
                // Row i needs work only if row i of A or of B is non-empty
                bool hasA = _neighbors.TryGetValue(i, out var niA);
                bool hasB = other._neighbors.TryGetValue(i, out var niB);
                if (!hasA && !hasB)
                    continue;

                currentStamp++;
                int filledCount = 0;

                // Pass 1: (AB)ᵢⱼ = Σₖ aᵢₖ·bₖⱼ  ⟹  acc[j] += aᵢₖ·bₖⱼ
                if (hasA)
                {
                    var spanA = CollectionsMarshal.AsSpan(niA);
                    for (int t = 0; t < spanA.Length; t++)
                    {
                        int k = spanA[t];
                        double aik = GetSignedFast(this, i, k);
                        if (aik == 0.0) continue;

                        if (!other._neighbors.TryGetValue(k, out var nkB))
                            continue;

                        var spanB = CollectionsMarshal.AsSpan(nkB);
                        for (int s = 0; s < spanB.Length; s++)
                        {
                            int j = spanB[s];
                            double bkj = GetSignedFast(other, k, j);
                            if (bkj == 0.0) continue;

                            double v = aik * bkj;
                            if (stamp[j] != currentStamp)
                            {
                                stamp[j] = currentStamp;
                                acc[j] = 0.0;
                                filled[filledCount++] = j;
                            }
                            acc[j] += v;
                        }
                    }
                }

                // Pass 2: −(BA)ᵢⱼ = −Σₖ bᵢₖ·aₖⱼ  ⟹  acc[j] −= bᵢₖ·aₖⱼ
                if (hasB)
                {
                    var spanB = CollectionsMarshal.AsSpan(niB);
                    for (int t = 0; t < spanB.Length; t++)
                    {
                        int k = spanB[t];
                        double bik = GetSignedFast(other, i, k);
                        if (bik == 0.0) continue;

                        if (!_neighbors.TryGetValue(k, out var nkA))
                            continue;

                        var spanA = CollectionsMarshal.AsSpan(nkA);
                        for (int s = 0; s < spanA.Length; s++)
                        {
                            int j = spanA[s];
                            double akj = GetSignedFast(this, k, j);
                            if (akj == 0.0) continue;

                            double v = bik * akj;
                            if (stamp[j] != currentStamp)
                            {
                                stamp[j] = currentStamp;
                                acc[j] = 0.0;
                                filled[filledCount++] = j;
                            }
                            acc[j] -= v;
                        }
                    }
                }

                // acc[j] now holds [A,B]ᵢⱼ; store only the strict upper triangle (j > i)
                for (int f = 0; f < filledCount; f++)
                {
                    int j = filled[f];
                    if (j <= i) continue;
                    double v = acc[j];
                    if (Math.Abs(v) > zeroTolerance)
                        result.SetSigned(i, j, v);
                }
            }
        }
        finally
        {
            System.Buffers.ArrayPool<double>.Shared.Return(acc);
            System.Buffers.ArrayPool<int>.Shared.Return(stamp);
            System.Buffers.ArrayPool<int>.Shared.Return(filled);
        }

        return result;
    }

    /// <summary>
    /// Anticommutator {A, B} = A·B + B·A of two skew-symmetric matrices.
    /// Since (A·B)ᵀ = B·A, the anticommutator equals A·B + (A·B)ᵀ, which is symmetric, so the
    /// result is stored as a <see cref="SparseSymmetricMatrix"/>. The two products are accumulated
    /// into one shared sparse row accumulator per row; the upper triangle including the diagonal
    /// (j ≥ i) is stored.
    /// </summary>
    /// <param name="other">Right operand B of the same dimension.</param>
    /// <param name="zeroTolerance">Threshold below which an accumulated entry is omitted.</param>
    /// <returns>The symmetric matrix {A, B}.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="other"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the dimensions differ.</exception>
    public SparseSymmetricMatrix Anticommutator(SparseSkewSymmetricMatrix other, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        if (other is null) throw new ArgumentNullException(nameof(other));
        if (other.Size != Size)
            throw new ArgumentException("Dimension mismatch.");

        var result = new SparseSymmetricMatrix(Size);

        // Sparse accumulator with version stamps (same scheme as Multiply)
        var acc    = System.Buffers.ArrayPool<double>.Shared.Rent(Size);
        var stamp  = System.Buffers.ArrayPool<int>.Shared.Rent(Size);
        var filled = System.Buffers.ArrayPool<int>.Shared.Rent(Size);
        Array.Clear(stamp, 0, Size);
        int currentStamp = 0;

        try
        {
            for (int i = 0; i < Size; i++)
            {
                // Row i needs work only if row i of A or of B is non-empty
                bool hasA = _neighbors.TryGetValue(i, out var niA);
                bool hasB = other._neighbors.TryGetValue(i, out var niB);
                if (!hasA && !hasB)
                    continue;

                currentStamp++;
                int filledCount = 0;

                // Pass 1: (AB)ᵢⱼ = Σₖ aᵢₖ·bₖⱼ  ⟹  acc[j] += aᵢₖ·bₖⱼ
                if (hasA)
                {
                    var spanA = CollectionsMarshal.AsSpan(niA);
                    for (int t = 0; t < spanA.Length; t++)
                    {
                        int k = spanA[t];
                        double aik = GetSignedFast(this, i, k);
                        if (aik == 0.0) continue;

                        if (!other._neighbors.TryGetValue(k, out var nkB))
                            continue;

                        var spanB = CollectionsMarshal.AsSpan(nkB);
                        for (int s = 0; s < spanB.Length; s++)
                        {
                            int j = spanB[s];
                            double bkj = GetSignedFast(other, k, j);
                            if (bkj == 0.0) continue;

                            double v = aik * bkj;
                            if (stamp[j] != currentStamp)
                            {
                                stamp[j] = currentStamp;
                                acc[j] = 0.0;
                                filled[filledCount++] = j;
                            }
                            acc[j] += v;
                        }
                    }
                }

                // Pass 2: (BA)ᵢⱼ = Σₖ bᵢₖ·aₖⱼ  ⟹  acc[j] += bᵢₖ·aₖⱼ
                if (hasB)
                {
                    var spanB = CollectionsMarshal.AsSpan(niB);
                    for (int t = 0; t < spanB.Length; t++)
                    {
                        int k = spanB[t];
                        double bik = GetSignedFast(other, i, k);
                        if (bik == 0.0) continue;

                        if (!_neighbors.TryGetValue(k, out var nkA))
                            continue;

                        var spanA = CollectionsMarshal.AsSpan(nkA);
                        for (int s = 0; s < spanA.Length; s++)
                        {
                            int j = spanA[s];
                            double akj = GetSignedFast(this, k, j);
                            if (akj == 0.0) continue;

                            double v = bik * akj;
                            if (stamp[j] != currentStamp)
                            {
                                stamp[j] = currentStamp;
                                acc[j] = 0.0;
                                filled[filledCount++] = j;
                            }
                            acc[j] += v;
                        }
                    }
                }

                // acc[j] now holds {A,B}ᵢⱼ; store the upper triangle including the diagonal (j ≥ i)
                for (int f = 0; f < filledCount; f++)
                {
                    int j = filled[f];
                    if (j < i) continue;
                    double v = acc[j];
                    if (Math.Abs(v) > zeroTolerance)
                        result.Set(i, j, v);
                }
            }
        }
        finally
        {
            System.Buffers.ArrayPool<double>.Shared.Return(acc);
            System.Buffers.ArrayPool<int>.Shared.Return(stamp);
            System.Buffers.ArrayPool<int>.Shared.Return(filled);
        }

        return result;
    }

    /// <summary>
    /// Sparse matrix–vector product y = A·x with yᵢ = Σₖ aᵢₖ·xₖ, iterating the adjacency lists.
    /// </summary>
    /// <param name="vector">Vector x of length Size.</param>
    /// <returns>The dense vector y = A·x.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="vector"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the vector length differs from Size.</exception>
    public RealVector MultiplyVector(RealVector vector)
    {
        if (vector is null) throw new ArgumentNullException(nameof(vector));
        if (vector.Count != Size)
            throw new ArgumentException("Dimension mismatch.");

        var result = RealVector.Build.Dense(Size);

        for (int i = 0; i < Size; i++)
        {
            // Rows without stored terms yield yᵢ = 0
            if (!_neighbors.TryGetValue(i, out var ni))
                continue;

            // Dot product of row i with x over the stored entries only
            double s = 0.0;
            var span = CollectionsMarshal.AsSpan(ni);
            for (int t = 0; t < span.Length; t++)
            {
                int k = span[t];
                s += GetSigned(i, k) * vector[k];
            }
            result[i] = s;
        }

        return result;
    }

    /// <summary>
    /// Frobenius inner product ⟨A, B⟩F = tr(Aᵀ·B) = Σᵢⱼ aᵢⱼ·bᵢⱼ = 2·Σᵢ&lt;ⱼ aᵢⱼ·bᵢⱼ;
    /// the factor 2 accounts for the mirror entries A[j,i] = −A[i,j].
    /// </summary>
    /// <param name="other">Matrix B of the same dimension.</param>
    /// <returns>The scalar ⟨A, B⟩F.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="other"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the dimensions differ.</exception>
    public double FrobeniusInnerProduct(SparseSkewSymmetricMatrix other)
    {
        if (other is null) throw new ArgumentNullException(nameof(other));
        if (other.Size != Size)
            throw new ArgumentException("Dimension mismatch.");

        double sum = 0.0;

        // Iterate the smaller dictionary so that fewer lookups are needed
        var (small, big) = Count <= other.Count ? (this, other) : (other, this);

        foreach (var kv in small._terms)
        {
            ref double v = ref CollectionsMarshal.GetValueRefOrNullRef(big._terms, kv.Key);
            if (!Unsafe.IsNullRef(ref v))
                sum += kv.Value * v;
        }

        return 2.0 * sum;
    }

    /// <summary>
    /// Proximity test based on <see cref="DifferenceNormSquared"/>, which is ‖A − B‖F² / 2:
    /// returns true when Σ over stored terms of (a − b)² ≤ tolerance² (exact equality of all
    /// stored terms when tolerance ≤ 0). Matrices of different dimension are never near.
    /// </summary>
    /// <param name="other">Matrix to compare with; must not be null.</param>
    /// <param name="tolerance">Threshold compared against the squared half-norm.</param>
    /// <returns>True when the matrices are within the threshold.</returns>
    public bool IsNear(SparseSkewSymmetricMatrix other, double tolerance = Float64Utils.DefaultTolerance)
    {
        if (other.Size != Size) return false;
        // Non-positive tolerance means exact comparison
        if (tolerance <= 0.0)
            return DifferenceNormSquared(other) == 0.0;

        double d2 = DifferenceNormSquared(other);
        return d2 <= tolerance * tolerance;
    }

    /// <summary>
    /// Checks whether A and B commute: computes the <see cref="Commutator"/> (with terms below
    /// <paramref name="tolerance"/> dropped) and tests its <see cref="NormSquared"/> (= ‖[A,B]‖F² / 2)
    /// against tolerance².
    /// </summary>
    /// <param name="other">Matrix B of the same dimension.</param>
    /// <param name="tolerance">Threshold for both term dropping and the final norm test.</param>
    /// <returns>True when [A, B] is negligible.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="other"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the dimensions differ.</exception>
    public bool CommutesWith(SparseSkewSymmetricMatrix other, double tolerance = Float64Utils.DefaultTolerance)
    {
        if (other is null) throw new ArgumentNullException(nameof(other));
        if (other.Size != Size)
            throw new ArgumentException("Dimension mismatch.");

        var comm = Commutator(other, tolerance);
        return comm.NormSquared() <= tolerance * tolerance;
    }

    /// <summary>
    /// Exact structural equality: same dimension, same term count and identical key/value pairs
    /// (bitwise comparison of the stored coefficients). <paramref name="other"/> must not be null.
    /// </summary>
    /// <param name="other">Matrix to compare with.</param>
    /// <returns>True when both matrices store exactly the same terms.</returns>
    public bool EqualsStructure(SparseSkewSymmetricMatrix other)
    {
        // Different dimension or term count ⇒ not equal
        if (other.Size != Size || other.Count != Count)
            return false;

        // Every term of this matrix must be present with the identical value in other
        foreach (var kv in _terms)
        {
            ref double v = ref CollectionsMarshal.GetValueRefOrNullRef(other._terms, kv.Key);
            if (Unsafe.IsNullRef(ref v) || v != kv.Value)
                return false;
        }
        return true;
    }

    /// <summary>
    /// Element-wise sum a + b.
    /// </summary>
    /// <param name="a">Left summand.</param>
    /// <param name="b">Right summand.</param>
    /// <returns>a.Add(b).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SparseSkewSymmetricMatrix operator +(SparseSkewSymmetricMatrix a, SparseSkewSymmetricMatrix b)
        => a.Add(b);

    /// <summary>
    /// Element-wise difference a − b.
    /// </summary>
    /// <param name="a">Minuend.</param>
    /// <param name="b">Subtrahend.</param>
    /// <returns>a.Subtract(b).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SparseSkewSymmetricMatrix operator -(SparseSkewSymmetricMatrix a, SparseSkewSymmetricMatrix b)
        => a.Subtract(b);

    /// <summary>
    /// Unary negation −a.
    /// </summary>
    /// <param name="a">Operand.</param>
    /// <returns>a.Negate().</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SparseSkewSymmetricMatrix operator -(SparseSkewSymmetricMatrix a)
        => a.Negate();

    /// <summary>
    /// Left scalar multiplication s·a.
    /// </summary>
    /// <param name="s">Scalar.</param>
    /// <param name="a">Matrix.</param>
    /// <returns>a.Scale(s).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SparseSkewSymmetricMatrix operator *(double s, SparseSkewSymmetricMatrix a)
        => a.Scale(s);

    /// <summary>
    /// Right scalar multiplication a·s.
    /// </summary>
    /// <param name="a">Matrix.</param>
    /// <param name="s">Scalar.</param>
    /// <returns>a.Scale(s).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SparseSkewSymmetricMatrix operator *(SparseSkewSymmetricMatrix a, double s)
        => a.Scale(s);

    /// <summary>
    /// Matrix product a·b (neither operand is modified; the result is a general sparse matrix).
    /// </summary>
    /// <param name="a">Left factor.</param>
    /// <param name="b">Right factor.</param>
    /// <returns>a.Multiply(b).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealSparseMatrix operator *(SparseSkewSymmetricMatrix a, SparseSkewSymmetricMatrix b)
        => a.Multiply(b);

    /// <summary>
    /// Matrix–vector product a·v.
    /// </summary>
    /// <param name="a">Matrix.</param>
    /// <param name="v">Vector.</param>
    /// <returns>a.MultiplyVector(v).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealVector operator *(SparseSkewSymmetricMatrix a, RealVector v)
        => a.MultiplyVector(v);

    /// <summary>
    /// Signed access to m[u,v] for any instance (used by the row-accumulator products so the
    /// operand can be passed explicitly). Returns 0 on the diagonal and for absent terms,
    /// the stored coefficient for u &lt; v and its negation for u &gt; v.
    /// </summary>
    /// <param name="m">Matrix to read.</param>
    /// <param name="u">Row index.</param>
    /// <param name="v">Column index.</param>
    /// <returns>The signed entry m[u,v].</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double GetSignedFast(SparseSkewSymmetricMatrix m, int u, int v)
    {
        if (u == v) return 0.0;

        // Look up the canonically oriented key and apply the orientation sign afterwards
        long key = u < v ? MakeKey(u, v) : MakeKey(v, u);
        ref double valRef = ref CollectionsMarshal.GetValueRefOrNullRef(m._terms, key);
        if (Unsafe.IsNullRef(ref valRef))
            return 0.0;

        return u < v ? valRef : -valRef;
    }
}
