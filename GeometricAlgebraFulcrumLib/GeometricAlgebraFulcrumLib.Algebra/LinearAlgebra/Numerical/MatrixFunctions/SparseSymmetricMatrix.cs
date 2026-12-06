// =============================================================================================
// File 1: SparseSymmetricMatrix.cs
// =============================================================================================

using System.Collections;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;
// ReSharper disable CompareOfFloatsByEqualityOperator
// ReSharper disable InconsistentNaming
// ReSharper disable ForCanBeConvertedToForeach

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;

using RealVector = Vector<double>;
using RealMatrix = Matrix<double>;
using RealDenseMatrix = MathNet.Numerics.LinearAlgebra.Double.DenseMatrix;
using RealSparseMatrix = MathNet.Numerics.LinearAlgebra.Double.SparseMatrix;

/// <summary>
/// Sparse coordinate representation of a real symmetric matrix.
///
/// Coefficients are stored with index pairs i ≤ j (including the diagonal).
/// The associated symmetric matrix satisfies:
///
///     A[i, j] = A[j, i] = coeff
///
/// No dense matrix is ever formed during construction or manipulation.
/// </summary>
public sealed class SparseSymmetricMatrix : 
    IReadOnlyCollection<double>
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static long MakeKey(int i, int j)
    {
        if (i > j) (i, j) = (j, i);
        return ((long)i << 32) | (uint)j;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static (int I, int J) SplitKey(long key) => ((int)(key >> 32), (int)(key & 0xFFFFFFFFL));


    public static SparseSymmetricMatrix FromMatrix(RealMatrix symmetricMatrix, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        var n = symmetricMatrix.RowCount;
        if (symmetricMatrix.ColumnCount != n)
            throw new ArgumentException("Matrix must be square.", nameof(symmetricMatrix));

        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
                if (Math.Abs(symmetricMatrix[i, j] - symmetricMatrix[j, i]) > zeroTolerance)
                    throw new ArgumentException("Matrix is not symmetric.", nameof(symmetricMatrix));

        var result = new SparseSymmetricMatrix(n);

        foreach (var (i, j, scalar) in symmetricMatrix.EnumerateIndexed())
            if (i <= j && !scalar.IsNaN() && !scalar.IsNearZero(zeroTolerance))
                result.Set(i, j, scalar);

        return result;
    }

    /// <summary>
    /// Create a random sparse symmetric matrix from a given set of real eigenvalues.
    /// </summary>
    /// <param name="eigenvalues"></param>
    /// <param name="minTerms"></param>
    /// <param name="zeroTolerance"></param>
    /// <returns></returns>
    public static SparseSymmetricMatrix RandomFromEigenvalues(IEnumerable<double> eigenvalues, int minTerms, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        var realEigenvalues = eigenvalues.ToArray();
        var n = realEigenvalues.Length;
        var maxTerms = 2 * n * (n - 1) + n;
        minTerms = int.Max(2, int.Min(minTerms, maxTerms));
        
        var matrix = realEigenvalues
            .GetRandomRealSparseMatrixFromEigenvalues(minTerms, zeroTolerance);
        
        var result = new SparseSymmetricMatrix(n);
        
        foreach (var (i, j, scalar) in matrix.EnumerateIndexed())
            if (i < j && !scalar.IsNaN() && !scalar.IsNearZero(zeroTolerance)) 
                result.Set(i, j, scalar);
        
        return result;
    }
    
    /// <summary>
    /// Creates a diagonal sparse symmetric matrix from the given diagonal values.
    /// </summary>
    public static SparseSymmetricMatrix FromDiagonal(IEnumerable<double> diagonal)
    {
        var list = diagonal.ToList();
        var result = new SparseSymmetricMatrix(list.Count);

        for (int i = 0; i < list.Count; i++)
            result.Set(i, i, list[i]);

        return result;
    }

    /// <summary>
    /// Creates an identity sparse symmetric matrix of the given dimension.
    /// </summary>
    public static SparseSymmetricMatrix Identity(int dimension)
    {
        var result = new SparseSymmetricMatrix(dimension);

        for (int i = 0; i < dimension; i++)
            result.Set(i, i, 1.0);

        return result;
    }


    private readonly Dictionary<long, double> _terms;
    private readonly Dictionary<int, List<int>> _neighbors;


    public int Dimension { get; }

    public int Count => _terms.Count;

    public double this[int i, int j]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Get(i, j);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set => Set(i, j, value);
    }

    public double SparsityFactor => Count / ((double)Dimension * Dimension);


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SparseSymmetricMatrix(int dimension)
    {
        if (dimension < 1)
            throw new ArgumentException("Dimension must be positive.");

        Dimension = dimension;
        _terms = new Dictionary<long, double>();
        _neighbors = new Dictionary<int, List<int>>();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private SparseSymmetricMatrix(int dimension, Dictionary<long, double> terms, Dictionary<int, List<int>> neighbors)
    {
        Dimension = dimension;
        _terms = terms;
        _neighbors = neighbors;
    }


    public bool IsTridiagonal(double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        foreach (var (i, j, _) in EnumerateIndexed(zeroTolerance))
            if (Math.Abs(i - j) > 1) return false;

        return true;
    }

    public bool IsDiagonal(double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        foreach (var (i, j, _) in EnumerateIndexed(zeroTolerance))
            if (i != j) return false;

        return true;
    }

    /// <summary>
    /// Sum of squares of all stored terms (upper triangle including diagonal).
    /// </summary>
    public double NormSquared()
    {
        var sum = 0.0;

        foreach (var value in _terms.Values)
            sum += value * value;

        return sum;
    }

    /// <summary>
    /// True Frobenius norm squared: Σ_i A[i,i]² + 2·Σ_{i&lt;j} A[i,j]²
    /// </summary>
    public double FrobeniusNormSquared()
    {
        var sum = 0.0;

        foreach (var kv in _terms)
        {
            var val = kv.Value;
            sum += val * val;

            var (i, j) = SplitKey(kv.Key);
            if (i != j) sum += val * val;
        }

        return sum;
    }

    public double DifferenceNormSquared(SparseSymmetricMatrix other)
    {
        if (other.Dimension != Dimension)
            throw new ArgumentException("Dimension mismatch.");

        var sum = 0.0;

        // Pass 1: elements present in this matrix
        foreach (var kv in _terms)
        {
            ref double bRef = ref CollectionsMarshal.GetValueRefOrNullRef(other._terms, kv.Key);
            double b = Unsafe.IsNullRef(ref bRef) ? 0.0 : bRef;

            var d = kv.Value - b;
            sum += d * d;

            var (i, j) = SplitKey(kv.Key);
            if (i != j) sum += d * d;
        }

        // Pass 2: elements ONLY in other matrix
        foreach (var kv in other._terms)
        {
            ref double aRef = ref CollectionsMarshal.GetValueRefOrNullRef(_terms, kv.Key);
            if (Unsafe.IsNullRef(ref aRef))
            {
                sum += kv.Value * kv.Value;

                var (i, j) = SplitKey(kv.Key);
                if (i != j) sum += kv.Value * kv.Value;
            }
        }

        return sum;
    }

    /// <summary>
    /// Returns the trace (sum of diagonal elements).
    /// </summary>
    public double Trace()
    {
        var sum = 0.0;

        for (int i = 0; i < Dimension; i++)
            sum += Get(i, i);

        return sum;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Get(int i, int j)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(i);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(i, Dimension);
        ArgumentOutOfRangeException.ThrowIfNegative(j);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(j, Dimension);

        ref double valRef = ref CollectionsMarshal.GetValueRefOrNullRef(_terms, MakeKey(i, j));
        return Unsafe.IsNullRef(ref valRef) ? 0.0 : valRef;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double GetDiagonal(int i)
    {
        ref double valRef = ref CollectionsMarshal.GetValueRefOrNullRef(_terms, MakeKey(i, i));
        return Unsafe.IsNullRef(ref valRef) ? 0.0 : valRef;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Set(int i, int j, double value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(i);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(i, Dimension);
        ArgumentOutOfRangeException.ThrowIfNegative(j);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(j, Dimension);

        if (double.IsNaN(value) || double.IsInfinity(value))
            throw new InvalidOperationException("Non-finite matrix coefficient encountered.");

        if (i == j)
        {
            var key = MakeKey(i, i);

            if (value == 0.0)
                _terms.Remove(key);
            else
            {
                ref double valRef = ref CollectionsMarshal.GetValueRefOrAddDefault(_terms, key, out _);
                valRef = value;
            }
        }
        else
        {
            if (i > j) (i, j) = (j, i);

            var key = MakeKey(i, j);

            if (value == 0.0)
            {
                if (_terms.Remove(key))
                    RemoveNeighbor(i, j);
            }
            else
            {
                ref double valRef = ref CollectionsMarshal.GetValueRefOrAddDefault(_terms, key, out bool exists);
                if (!exists) AddNeighbor(i, j);
                valRef = value;
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Add(int i, int j, double delta)
    {
        Set(i, j, Get(i, j) + delta);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void AddNeighbor(int i, int j)
    {
        ref List<int> si = ref CollectionsMarshal.GetValueRefOrAddDefault(_neighbors, i, out bool existsI)!;
        if (!existsI) si = [];
        si.Add(j);

        ref List<int> sj = ref CollectionsMarshal.GetValueRefOrAddDefault(_neighbors, j, out bool existsJ)!;
        if (!existsJ) sj = [];
        sj.Add(i);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void RemoveNeighbor(int i, int j)
    {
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void RemoveFromListFast(List<int> list, int value)
    {
        var span = CollectionsMarshal.AsSpan(list);
        for (int k = 0; k < span.Length; k++)
        {
            if (span[k] == value)
            {
                int last = span.Length - 1;
                if (k < last)
                    list[k] = span[last];

                list.RemoveAt(last);
                return;
            }
        }
    }

    public void RemoveSmallTerms(double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        if (zeroTolerance <= 0.0 || _terms.Count == 0)
            return;

        long[] removeKeys = System.Buffers.ArrayPool<long>.Shared.Rent(_terms.Count);
        int removeCount = 0;

        foreach (var kv in _terms)
        {
            if (Math.Abs(kv.Value) <= zeroTolerance)
                removeKeys[removeCount++] = kv.Key;
        }

        if (removeCount > 0)
        {
            for (int i = 0; i < removeCount; i++)
            {
                long key = removeKeys[i];
                var (u, v) = SplitKey(key);

                if (_terms.Remove(key))
                {
                    if (u != v)
                        RemoveNeighbor(u, v);
                }
            }
        }

        System.Buffers.ArrayPool<long>.Shared.Return(removeKeys);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ApplyPlaneRotation(int rowIndex, int colIndex, LinFloat64PolarAngle angle)
    {
        var (angleCos, angleSin) = angle;
        ApplyPlaneRotation(rowIndex, colIndex, angleCos, angleSin);
    }

    /// <summary>
    /// Applies a Givens similarity transformation A' = R · A · Rᵀ, where R is the
    /// rotation matrix in the (rowIndex, colIndex) plane with the given cosine and sine.
    ///
    /// For symmetric matrices, the one-sided row update is sufficient because
    /// the column update is implied by symmetry: A'[k,p] = A'[p,k].
    ///
    /// Unlike the skew-symmetric case, the 2×2 diagonal block (p,p), (q,q), (p,q)
    /// MUST be explicitly updated, as it is NOT invariant under rotation.
    /// </summary>
    public void ApplyPlaneRotation(int rowIndex, int colIndex, double angleCos, double angleSin)
    {
        if (rowIndex == colIndex) return;

        if (double.IsNaN(angleCos) || double.IsNaN(angleSin) ||
            double.IsInfinity(angleCos) || double.IsInfinity(angleSin))
            throw new InvalidOperationException("Non-finite rotation parameters.");

        var norm = Math.Sqrt(angleCos * angleCos + angleSin * angleSin);
        if (norm == 0.0) return;

        angleCos /= norm;
        angleSin /= norm;

        if (Math.Abs(angleSin) <= 1e-15 && Math.Abs(angleCos - 1.0) <= 1e-15)
            return;

        int p = rowIndex;
        int q = colIndex;
        if (p > q) (p, q) = (q, p);

        var c = angleCos;
        var s = angleSin;

        // Read the 2×2 block BEFORE any updates
        var alpha = GetFastInternal(p, p);
        var beta = GetFastInternal(q, q);
        var gamma = GetFastInternal(p, q);

        // Collect affected indices (neighbors of p or q, excluding p and q)
        _neighbors.TryGetValue(p, out var np);
        _neighbors.TryGetValue(q, out var nq);

        int countP = np?.Count ?? 0;
        int countQ = nq?.Count ?? 0;

        int[] affected = System.Buffers.ArrayPool<int>.Shared.Rent(countP + countQ);
        int affectedCount = 0;

        if (np != null)
        {
            foreach (int k in CollectionsMarshal.AsSpan(np))
            {
                if (k != q) affected[affectedCount++] = k;
            }
        }

        if (nq != null)
        {
            foreach (int k in CollectionsMarshal.AsSpan(nq))
            {
                if (k != p) affected[affectedCount++] = k;
            }
        }

        // Deduplicate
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

        // Update off-diagonal elements A[p,k] and A[q,k] for k ≠ p, q
        for (int i = 0; i < affectedCount; i++)
        {
            int k = affected[i];

            double apk = GetFastInternal(p, k);
            double aqk = GetFastInternal(q, k);

            var newApk = c * apk - s * aqk;
            var newAqk = s * apk + c * aqk;

            UpdateOrAddFast(p, k, newApk);
            UpdateOrAddFast(q, k, newAqk);
        }

        System.Buffers.ArrayPool<int>.Shared.Return(affected);

        // Update the 2×2 block: A[p,p], A[q,q], A[p,q]
        var newApp = c * c * alpha - 2.0 * s * c * gamma + s * s * beta;
        var newAqq = s * s * alpha + 2.0 * s * c * gamma + c * c * beta;
        var newApq = (c * c - s * s) * gamma + s * c * (alpha - beta);

        UpdateOrAddFast(p, p, newApp);
        UpdateOrAddFast(q, q, newAqq);
        UpdateOrAddFast(p, q, newApq);

        return;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        double GetFastInternal(int u, int v)
        {
            ref double valRef = ref CollectionsMarshal.GetValueRefOrNullRef(_terms, MakeKey(u, v));
            return Unsafe.IsNullRef(ref valRef) ? 0.0 : valRef;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void UpdateOrAddFast(int u, int v, double value)
        {
            bool isDiagonal = u == v;

            if (u > v) (u, v) = (v, u);

            var key = MakeKey(u, v);

            if (value == 0.0)
            {
                if (_terms.Remove(key))
                {
                    if (!isDiagonal)
                        RemoveNeighbor(u, v);
                }
            }
            else
            {
                ref double valRef = ref CollectionsMarshal.GetValueRefOrAddDefault(_terms, key, out bool exists);
                if (!exists && !isDiagonal) AddNeighbor(u, v);
                valRef = value;
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SparseSymmetricMatrix Clone()
    {
        var termsCopy = new Dictionary<long, double>(_terms);

        var neighborsCopy = new Dictionary<int, List<int>>(_neighbors.Count);
        foreach (var kv in _neighbors)
            neighborsCopy.Add(kv.Key, [..kv.Value]);

        return new SparseSymmetricMatrix(Dimension, termsCopy, neighborsCopy);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix ToMatrix(double sparsityThreshold = 0.2, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        return (SparsityFactor < sparsityThreshold)
            ? ToSparseMatrix(zeroTolerance)
            : ToDenseMatrix(zeroTolerance);
    }

    public RealDenseMatrix ToDenseMatrix(double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        var matrix = RealDenseMatrix.Create(Dimension, Dimension, 0d);

        foreach (var (i, j, scalar) in EnumerateIndexed(zeroTolerance))
        {
            matrix[i, j] = scalar;
            matrix[j, i] = scalar;
        }

        return matrix;
    }

    public RealSparseMatrix ToSparseMatrix(double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        var matrix = RealSparseMatrix.Create(Dimension, Dimension, 0d);

        foreach (var (i, j, scalar) in EnumerateIndexed(zeroTolerance))
        {
            matrix[i, j] = scalar;
            matrix[j, i] = scalar;
        }

        return matrix;
    }

    /// <summary>
    /// Computes a dimensionless Clustering Index (C ≥ 1) indicating the variance
    /// of eigenvalue magnitudes without computing an eigendecomposition.
    /// C near 1 indicates extreme clustering (magnitudes are identical).
    /// C ≈ Dimension indicates high dispersion.
    /// </summary>
    public double GetClusteringIndex()
    {
        var t1 = FrobeniusNormSquared();

        if (t1 <= 1e-15)
            return 1.0;

        double t2 = 0.0;
        var bRow = System.Buffers.ArrayPool<double>.Shared.Rent(Dimension);

        for (int i = 0; i < Dimension; i++)
        {
            Array.Clear(bRow, 0, Dimension);

            // Compute i-th row of A²: (A²)[i,j] = Σ_k A[i,k] * A[k,j] = Σ_k A[i,k] * A[j,k]

            // k = i (diagonal contribution)
            double aii = GetDiagonal(i);
            if (aii != 0.0)
            {
                bRow[i] += aii * aii;

                if (_neighbors.TryGetValue(i, out var ni))
                {
                    foreach (int j in CollectionsMarshal.AsSpan(ni))
                        bRow[j] += aii * GetFastInternal(i, j);
                }
            }

            // k ≠ i (off-diagonal contributions)
            if (_neighbors.TryGetValue(i, out var neighborsI))
            {
                foreach (int k in CollectionsMarshal.AsSpan(neighborsI))
                {
                    double aik = GetFastInternal(i, k);

                    // j = k: A[i,k] * A[k,k]
                    bRow[k] += aik * GetDiagonal(k);

                    // j in neighbors(k): A[i,k] * A[k,j]
                    // (includes j = i, giving A[i,k] * A[k,i] = A[i,k]²)
                    if (_neighbors.TryGetValue(k, out var neighborsK))
                    {
                        foreach (int j in CollectionsMarshal.AsSpan(neighborsK))
                            bRow[j] += aik * GetFastInternal(k, j);
                    }
                }
            }

            // Accumulate Frobenius norm of A²
            for (int j = 0; j < Dimension; j++)
            {
                double val = bRow[j];
                if (val != 0.0)
                    t2 += val * val;
            }
        }

        System.Buffers.ArrayPool<double>.Shared.Return(bRow);

        return (Dimension * t2) / (t1 * t1);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        double GetFastInternal(int u, int v)
        {
            ref double valRef = ref CollectionsMarshal.GetValueRefOrNullRef(_terms, MakeKey(u, v));
            return Unsafe.IsNullRef(ref valRef) ? 0.0 : valRef;
        }
    }

    /// <summary>
    /// Reduces the symmetric matrix to symmetric tridiagonal form using Householder reflections.
    /// Uses a dense flat-array internally to avoid dictionary hashing overhead from fill-in.
    /// </summary>
    public (SparseSymmetricMatrix TridiagonalMatrix, RealVector[] HouseholderVectors)
        ToTridiagonal(double tolerance = Float64Utils.DefaultTolerance)
    {
        var householderVectors = new List<RealVector>(Dimension);

        if (Dimension <= 2)
            return (Clone(), householderVectors.ToArray());

        double[] matrixA = new double[Dimension * Dimension];

        foreach (var kv in _terms)
        {
            var (i, j) = SplitKey(kv.Key);
            matrixA[i * Dimension + j] = kv.Value;
            matrixA[j * Dimension + i] = kv.Value;
        }

        for (int k = 0; k < Dimension - 2; k++)
        {
            // 1. Compute norm of the column below the subdiagonal
            double normX2 = 0.0;
            for (int i = k + 1; i < Dimension; i++)
            {
                double val = matrixA[i * Dimension + k];
                normX2 += val * val;
            }

            double normX = Math.Sqrt(normX2);
            if (normX <= tolerance) continue;

            // 2. Construct Householder vector
            double[] v = new double[Dimension];
            double x0 = matrixA[(k + 1) * Dimension + k];
            double sign = x0 >= 0.0 ? 1.0 : -1.0;

            double v0 = x0 + sign * normX;
            v[k + 1] = v0;

            double normV2 = v0 * v0;
            for (int i = k + 2; i < Dimension; i++)
            {
                v[i] = matrixA[i * Dimension + k];
                normV2 += v[i] * v[i];
            }

            double normV = Math.Sqrt(normV2);
            if (normV <= tolerance) continue;

            for (int i = k + 1; i < Dimension; i++)
                v[i] /= normV;

            // 3. Compute p = A * v (restricted to active submatrix)
            double[] p = new double[Dimension];
            for (int i = k + 1; i < Dimension; i++)
            {
                double sum = 0.0;
                for (int j = k + 1; j < Dimension; j++)
                    sum += matrixA[i * Dimension + j] * v[j];
                p[i] = sum;
            }

            // 4. Compute μ = vᵀ · p and w = 2·(p - μ·v)
            double mu = 0.0;
            for (int i = k + 1; i < Dimension; i++)
                mu += v[i] * p[i];

            double[] w = new double[Dimension];
            for (int i = k + 1; i < Dimension; i++)
                w[i] = 2.0 * (p[i] - mu * v[i]);

            // 5. Apply symmetric rank-2 update: A' = A - v·wᵀ - w·vᵀ
            for (int i = k + 1; i < Dimension; i++)
            {
                for (int j = i; j < Dimension; j++)
                {
                    double delta = v[i] * w[j] + w[i] * v[j];
                    double newVal = matrixA[i * Dimension + j] - delta;

                    matrixA[i * Dimension + j] = newVal;
                    matrixA[j * Dimension + i] = newVal;
                }
            }

            // 6. Set the tridiagonal border
            double newX0 = -sign * normX;
            matrixA[(k + 1) * Dimension + k] = newX0;
            matrixA[k * Dimension + (k + 1)] = newX0;

            for (int i = k + 2; i < Dimension; i++)
            {
                matrixA[i * Dimension + k] = 0.0;
                matrixA[k * Dimension + i] = 0.0;
            }

            householderVectors.Add(v.ToMathNetDenseVector());
        }

        // 7. Extract tridiagonal elements
        var tridiagonalMatrix = new SparseSymmetricMatrix(Dimension);

        for (int i = 0; i < Dimension; i++)
        {
            double diag = matrixA[i * Dimension + i];
            if (Math.Abs(diag) > tolerance)
                tridiagonalMatrix.Set(i, i, diag);

            if (i < Dimension - 1)
            {
                double off = matrixA[i * Dimension + (i + 1)];
                if (Math.Abs(off) > tolerance)
                    tridiagonalMatrix.Set(i, i + 1, off);
            }
        }

        Debug.Assert(tridiagonalMatrix.IsTridiagonal(tolerance));

        return (tridiagonalMatrix, householderVectors.ToArray());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SparseSymmetricMatrixEigenDecomposition.Result GetEigenDecomposition(
        SparseSymmetricMatrixEigenDecomposition.Config? options = null)
    {
        var decomposer = new SparseSymmetricMatrixEigenDecomposition(Dimension, options);
        return decomposer.Decompose(this);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix Exp(SparseSymmetricMatrixEigenDecomposition.Config? options = null)
    {
        return GetEigenDecomposition(options).GetExp();
    }

    /// <summary>
    /// Computes the square of the symmetric matrix directly via sparse coordinate multiplication.
    /// The resulting matrix is symmetric and positive semi-definite.
    /// </summary>
    public SparseSymmetricMatrix Square(double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        var result = new SparseSymmetricMatrix(Dimension);

        // Rent a buffer to compute A^2 row-by-row to remain GC-friendly
        var bRow = System.Buffers.ArrayPool<double>.Shared.Rent(Dimension);

        for (int i = 0; i < Dimension; i++)
        {
            Array.Clear(bRow, 0, Dimension);

            // 1. Diagonal contribution (k = i)
            double aii = GetDiagonal(i);
            if (aii != 0.0)
            {
                bRow[i] += aii * aii;

                if (_neighbors.TryGetValue(i, out var ni))
                {
                    foreach (int j in CollectionsMarshal.AsSpan(ni))
                        bRow[j] += aii * GetFastInternal(i, j);
                }
            }

            // 2. Off-diagonal contributions (k != i)
            if (_neighbors.TryGetValue(i, out var neighborsI))
            {
                foreach (int k in CollectionsMarshal.AsSpan(neighborsI))
                {
                    double aik = GetFastInternal(i, k);

                    // j = k contribution
                    bRow[k] += aik * GetDiagonal(k);

                    // j in neighbors(k) contribution
                    if (_neighbors.TryGetValue(k, out var neighborsK))
                    {
                        foreach (int j in CollectionsMarshal.AsSpan(neighborsK))
                            bRow[j] += aik * GetFastInternal(k, j);
                    }
                }
            }

            // Populate the resulting symmetric matrix. 
            // Optimization: A^2 is symmetric, so we only need to store the upper triangle (j >= i).
            for (int j = i; j < Dimension; j++)
            {
                double val = bRow[j];
                if (Math.Abs(val) > zeroTolerance)
                    result.Set(i, j, val);
            }
        }

        System.Buffers.ArrayPool<double>.Shared.Return(bRow);

        return result;

        // GC-friendly inner-loop structural lookup
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        double GetFastInternal(int u, int v)
        {
            ref double valRef = ref CollectionsMarshal.GetValueRefOrNullRef(_terms, MakeKey(u, v));
            return Unsafe.IsNullRef(ref valRef) ? 0.0 : valRef;
        }
    }

    /// <summary>
    /// Computes the negative square (-A^2) of the symmetric matrix directly via sparse coordinate multiplication.
    /// The resulting matrix is symmetric and negative semi-definite.
    /// </summary>
    public SparseSymmetricMatrix NegativeSquare(double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        var result = new SparseSymmetricMatrix(Dimension);

        // Rent a buffer to compute A^2 row-by-row to remain GC-friendly
        var bRow = System.Buffers.ArrayPool<double>.Shared.Rent(Dimension);

        for (int i = 0; i < Dimension; i++)
        {
            Array.Clear(bRow, 0, Dimension);

            // 1. Diagonal contribution (k = i)
            double aii = GetDiagonal(i);
            if (aii != 0.0)
            {
                bRow[i] += aii * aii;

                if (_neighbors.TryGetValue(i, out var ni))
                {
                    foreach (int j in CollectionsMarshal.AsSpan(ni))
                        bRow[j] += aii * GetFastInternal(i, j);
                }
            }

            // 2. Off-diagonal contributions (k != i)
            if (_neighbors.TryGetValue(i, out var neighborsI))
            {
                foreach (int k in CollectionsMarshal.AsSpan(neighborsI))
                {
                    double aik = GetFastInternal(i, k);

                    // j = k contribution
                    bRow[k] += aik * GetDiagonal(k);

                    // j in neighbors(k) contribution
                    if (_neighbors.TryGetValue(k, out var neighborsK))
                    {
                        foreach (int j in CollectionsMarshal.AsSpan(neighborsK))
                            bRow[j] += aik * GetFastInternal(k, j);
                    }
                }
            }

            // Populate the resulting symmetric matrix with negated values. 
            // Optimization: -A^2 is symmetric, so we only need to store the upper triangle (j >= i).
            for (int j = i; j < Dimension; j++)
            {
                double val = -bRow[j];
                if (Math.Abs(val) > zeroTolerance)
                    result.Set(i, j, val);
            }
        }

        System.Buffers.ArrayPool<double>.Shared.Return(bRow);

        return result;

        // GC-friendly inner-loop structural lookup
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        double GetFastInternal(int u, int v)
        {
            ref double valRef = ref CollectionsMarshal.GetValueRefOrNullRef(_terms, MakeKey(u, v));
            return Unsafe.IsNullRef(ref valRef) ? 0.0 : valRef;
        }
    }
    
    /// <summary>
    /// Computes A^power using exponentiation by squaring (consecutive matrix squaring).
    /// This reduces the time complexity to O(log(power)) sparse matrix multiplications.
    /// </summary>
    public RealMatrix Power(int power)
    {
        if (power < 0) throw new ArgumentOutOfRangeException(nameof(power), "Power must be non-negative.");
        if (power == 0) return RealSparseMatrix.CreateIdentity(Dimension);

        RealSparseMatrix result = RealSparseMatrix.CreateIdentity(Dimension);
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
    
    // [MethodImpl(MethodImplOptions.AggressiveInlining)]
    // public RealMatrix Power(int power, SparseSymmetricMatrixEigenDecomposition.Config? options = null)
    // {
    //     return GetEigenDecomposition(options).GetPower(power);
    // }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix SquareRoot(SparseSymmetricMatrixEigenDecomposition.Config? options = null)
    {
        return GetEigenDecomposition(options).GetSquareRoot();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix Inverse(SparseSymmetricMatrixEigenDecomposition.Config? options = null)
    {
        return GetEigenDecomposition(options).GetInverse();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix PseudoInverse(SparseSymmetricMatrixEigenDecomposition.Config? options = null)
    {
        return GetEigenDecomposition(options).GetPseudoInverse();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix AbsoluteValue(SparseSymmetricMatrixEigenDecomposition.Config? options = null)
    {
        return GetEigenDecomposition(options).GetAbsoluteValue();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix CayleyTransform(SparseSymmetricMatrixEigenDecomposition.Config? options = null)
    {
        return GetEigenDecomposition(options).GetCayleyTransform();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyCollection<double> Enumerate()
    {
        return _terms.Values;
    }

    public IEnumerable<(int I, int J, double Value)> EnumerateIndexed()
    {
        foreach (var kv in _terms)
        {
            var (i, j) = SplitKey(kv.Key);
            yield return (i, j, kv.Value);
        }
    }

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
    /// Enumerates only the off-diagonal terms (i ≠ j).
    /// </summary>
    public IEnumerable<(int I, int J, double Value)> EnumerateOffDiagonal()
    {
        foreach (var kv in _terms)
        {
            var (i, j) = SplitKey(kv.Key);
            if (i != j)
                yield return (i, j, kv.Value);
        }
    }

    /// <summary>
    /// Enumerates only the diagonal terms.
    /// </summary>
    public IEnumerable<(int Index, double Value)> EnumerateDiagonal()
    {
        for (int i = 0; i < Dimension; i++)
        {
            var val = GetDiagonal(i);
            if (val != 0.0)
                yield return (i, val);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Dictionary<long, double>.ValueCollection.Enumerator GetEnumerator()
    {
        return _terms.Values.GetEnumerator();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    IEnumerator<double> IEnumerable<double>.GetEnumerator()
    {
        return _terms.Values.GetEnumerator();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    IEnumerator IEnumerable.GetEnumerator()
    {
        return _terms.Values.GetEnumerator();
    }
    
    // ─────────────────────────────────────────────────────────────────────────────
    //  Inter-matrix operations (sparse × sparse, never densifies)
    // ─────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Element-wise sum of two symmetric matrices. Result is symmetric.
    /// </summary>
    public SparseSymmetricMatrix Add(SparseSymmetricMatrix b, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        if (b is null) throw new ArgumentNullException(nameof(b));
        if (Dimension != b.Dimension)
            throw new ArgumentException("Dimension mismatch.");

        var (big, small) = 
            Count >= b.Count ? (this, b) : (b, this);
        var result = big.Clone();

        foreach (var kv in small._terms)
        {
            long key = kv.Key;
            var (i, j) = SplitKey(key);
            bool isDiagonal = (i == j);

            ref double cur = ref CollectionsMarshal.GetValueRefOrNullRef(result._terms, key);
            double newVal = (Unsafe.IsNullRef(ref cur) ? 0.0 : cur) + kv.Value;

            if (newVal == 0.0)
            {
                if (!Unsafe.IsNullRef(ref cur))
                {
                    result._terms.Remove(key);
                    if (!isDiagonal)
                        result.RemoveNeighbor(i, j);
                }
            }
            else
            {
                if (Unsafe.IsNullRef(ref cur))
                {
                    ref double addRef = ref CollectionsMarshal.GetValueRefOrAddDefault(result._terms, key, out _);
                    addRef = newVal;
                    if (!isDiagonal)
                        result.AddNeighbor(i, j);
                }
                else
                {
                    cur = newVal;
                }
            }
        }

        result.RemoveSmallTerms(zeroTolerance);
        return result;
    }

    /// <summary>
    /// Element-wise difference a − b of two symmetric matrices. Result is symmetric.
    /// </summary>
    public SparseSymmetricMatrix Subtract(SparseSymmetricMatrix b, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        if (b is null) throw new ArgumentNullException(nameof(b));
        if (Dimension != b.Dimension)
            throw new ArgumentException("Dimension mismatch.");

        var result = Clone();

        foreach (var kv in b._terms)
        {
            long key = kv.Key;
            var (i, j) = SplitKey(key);
            bool isDiagonal = (i == j);

            ref double cur = ref CollectionsMarshal.GetValueRefOrNullRef(result._terms, key);
            double newVal = (Unsafe.IsNullRef(ref cur) ? 0.0 : cur) - kv.Value;

            if (newVal == 0.0)
            {
                if (!Unsafe.IsNullRef(ref cur))
                {
                    result._terms.Remove(key);
                    if (!isDiagonal)
                        result.RemoveNeighbor(i, j);
                }
            }
            else
            {
                if (Unsafe.IsNullRef(ref cur))
                {
                    ref double addRef = ref CollectionsMarshal.GetValueRefOrAddDefault(result._terms, key, out _);
                    addRef = newVal;
                    if (!isDiagonal)
                        result.AddNeighbor(i, j);
                }
                else
                {
                    cur = newVal;
                }
            }
        }

        result.RemoveSmallTerms(zeroTolerance);
        return result;
    }

    /// <summary>Scalar multiplication. Result is symmetric.</summary>
    public SparseSymmetricMatrix Scale(double scalar)
    {
        if (scalar == 0.0)
            return new SparseSymmetricMatrix(Dimension);

        var termsCopy = new Dictionary<long, double>(_terms.Count);
        var neighborsCopy = new Dictionary<int, List<int>>(_neighbors.Count);

        foreach (var kv in _terms)
            termsCopy.Add(kv.Key, kv.Value * scalar);

        foreach (var kv in _neighbors)
            neighborsCopy.Add(kv.Key, [..kv.Value]);

        return new SparseSymmetricMatrix(Dimension, termsCopy, neighborsCopy);
    }

    /// <summary>Negation.</summary>
    public SparseSymmetricMatrix Negate() => Scale(-1.0);

    /// <summary>Transpose. For a symmetric matrix this is a clone of itself.</summary>
    public SparseSymmetricMatrix Transpose() => Clone();

    /// <summary>In-place element-wise accumulation this += other. Handles self-addition.</summary>
    public void AddInPlace(SparseSymmetricMatrix other, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        if (other is null) throw new ArgumentNullException(nameof(other));
        if (other.Dimension != Dimension)
            throw new ArgumentException("Dimension mismatch.");

        if (ReferenceEquals(other, this))
        {
            ScaleInPlace(2.0);
            return;
        }

        foreach (var kv in other._terms)
        {
            long key = kv.Key;
            var (i, j) = SplitKey(key);
            bool isDiagonal = (i == j);

            ref double cur = ref CollectionsMarshal.GetValueRefOrNullRef(_terms, key);
            double newVal = (Unsafe.IsNullRef(ref cur) ? 0.0 : cur) + kv.Value;

            if (newVal == 0.0)
            {
                if (!Unsafe.IsNullRef(ref cur))
                {
                    _terms.Remove(key);
                    if (!isDiagonal)
                        RemoveNeighbor(i, j);
                }
            }
            else
            {
                if (Unsafe.IsNullRef(ref cur))
                {
                    ref double addRef = ref CollectionsMarshal.GetValueRefOrAddDefault(_terms, key, out _);
                    addRef = newVal;
                    if (!isDiagonal)
                        AddNeighbor(i, j);
                }
                else
                {
                    cur = newVal;
                }
            }
        }

        if (zeroTolerance > 0.0)
            RemoveSmallTerms(zeroTolerance);
    }

    /// <summary>In-place scalar multiplication this *= scalar.</summary>
    public void ScaleInPlace(double scalar)
    {
        if (scalar == 0.0)
        {
            _terms.Clear();
            _neighbors.Clear();
            return;
        }

        if (scalar == 1.0)
            return;

        var keys = System.Buffers.ArrayPool<long>.Shared.Rent(_terms.Count);
        _terms.Keys.CopyTo(keys, 0);
        
        for (int i = 0; i < _terms.Count; i++)
            _terms[keys[i]] *= scalar;

        System.Buffers.ArrayPool<long>.Shared.Return(keys);
    }

    // ─── Sparse matrix × sparse matrix (Gustavson row accumulator) ────────────────

    /// <summary>
    /// General matrix product C = A·B of two symmetric matrices.
    /// The result is, in general, not symmetric (unless A and B commute) and is returned
    /// as a MathNet <see cref="RealSparseMatrix"/>. No dense n×n matrix is ever formed.
    /// </summary>
    public RealSparseMatrix Multiply(SparseSymmetricMatrix other, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        if (other is null) throw new ArgumentNullException(nameof(other));
        if (other.Dimension != Dimension)
            throw new ArgumentException("Dimension mismatch.");

        var result = RealSparseMatrix.Create(Dimension, Dimension, 0d);

        var acc    = System.Buffers.ArrayPool<double>.Shared.Rent(Dimension);
        var stamp  = System.Buffers.ArrayPool<int>.Shared.Rent(Dimension);
        var filled = System.Buffers.ArrayPool<int>.Shared.Rent(Dimension);
        Array.Clear(stamp, 0, Dimension);
        
        int currentStamp = 0;
        int filledCount;
        int i;

        try
        {
            for (i = 0; i < Dimension; i++)
            {
                currentStamp++;
                filledCount = 0;

                AccumulateProduct(this, other, 1.0);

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

        void AddToAcc(int j, double v)
        {
            if (stamp[j] != currentStamp)
            {
                stamp[j] = currentStamp;
                acc[j] = 0.0;
                filled[filledCount++] = j;
            }
            acc[j] += v;
        }

        void AccumulateProduct(SparseSymmetricMatrix A, SparseSymmetricMatrix B, double sign)
        {
            double aii = GetDiag(A, i);
            if (aii != 0.0)
            {
                double bii = GetDiag(B, i);
                if (bii != 0.0) AddToAcc(i, sign * aii * bii);
                if (B._neighbors.TryGetValue(i, out var niB))
                {
                    var spanB = CollectionsMarshal.AsSpan(niB);
                    for (int s = 0; s < spanB.Length; s++)
                        AddToAcc(spanB[s], sign * aii * GetFast(B, i, spanB[s]));
                }
            }
            if (A._neighbors.TryGetValue(i, out var niA))
            {
                var spanA = CollectionsMarshal.AsSpan(niA);
                for (int t = 0; t < spanA.Length; t++)
                {
                    int k = spanA[t];
                    double aik = GetFast(A, i, k);
                    double bkk = GetDiag(B, k);
                    if (bkk != 0.0) AddToAcc(k, sign * aik * bkk);
                    if (B._neighbors.TryGetValue(k, out var nkB))
                    {
                        var spanB = CollectionsMarshal.AsSpan(nkB);
                        for (int s = 0; s < spanB.Length; s++)
                            AddToAcc(spanB[s], sign * aik * GetFast(B, k, spanB[s]));
                    }
                }
            }
        }
    }

    /// <summary>
    /// Commutator [A, B] = A·B − B·A of two symmetric matrices.
    /// The commutator of two symmetric matrices is skew-symmetric, so the result
    /// is stored in the canonical sparse skew form.
    /// </summary>
    public SparseSkewSymmetricMatrix Commutator(SparseSymmetricMatrix other, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        if (other is null) throw new ArgumentNullException(nameof(other));
        if (other.Dimension != Dimension)
            throw new ArgumentException("Dimension mismatch.");

        var result = new SparseSkewSymmetricMatrix(Dimension);

        var acc    = System.Buffers.ArrayPool<double>.Shared.Rent(Dimension);
        var stamp  = System.Buffers.ArrayPool<int>.Shared.Rent(Dimension);
        var filled = System.Buffers.ArrayPool<int>.Shared.Rent(Dimension);
        Array.Clear(stamp, 0, Dimension);
        
        int currentStamp = 0;
        int filledCount;
        int i;

        try
        {
            for (i = 0; i < Dimension; i++)
            {
                currentStamp++;
                filledCount = 0;

                // AB
                AccumulateProduct(this, other, 1.0);
                // -BA
                AccumulateProduct(other, this, -1.0);

                // Skew storage: keep only the strict upper triangle (j > i).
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

        void AddToAcc(int j, double v)
        {
            if (stamp[j] != currentStamp)
            {
                stamp[j] = currentStamp;
                acc[j] = 0.0;
                filled[filledCount++] = j;
            }
            acc[j] += v;
        }

        void AccumulateProduct(SparseSymmetricMatrix A, SparseSymmetricMatrix B, double sign)
        {
            double aii = GetDiag(A, i);
            if (aii != 0.0)
            {
                double bii = GetDiag(B, i);
                if (bii != 0.0) AddToAcc(i, sign * aii * bii);
                if (B._neighbors.TryGetValue(i, out var niB))
                {
                    var spanB = CollectionsMarshal.AsSpan(niB);
                    for (int s = 0; s < spanB.Length; s++)
                        AddToAcc(spanB[s], sign * aii * GetFast(B, i, spanB[s]));
                }
            }
            if (A._neighbors.TryGetValue(i, out var niA))
            {
                var spanA = CollectionsMarshal.AsSpan(niA);
                for (int t = 0; t < spanA.Length; t++)
                {
                    int k = spanA[t];
                    double aik = GetFast(A, i, k);
                    double bkk = GetDiag(B, k);
                    if (bkk != 0.0) AddToAcc(k, sign * aik * bkk);
                    if (B._neighbors.TryGetValue(k, out var nkB))
                    {
                        var spanB = CollectionsMarshal.AsSpan(nkB);
                        for (int s = 0; s < spanB.Length; s++)
                            AddToAcc(spanB[s], sign * aik * GetFast(B, k, spanB[s]));
                    }
                }
            }
        }
    }

    /// <summary>
    /// Anticommutator {A, B} = A·B + B·A of two symmetric matrices.
    /// The result is symmetric, so it is stored as a <see cref="SparseSymmetricMatrix"/>.
    /// </summary>
    public SparseSymmetricMatrix Anticommutator(SparseSymmetricMatrix other, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        if (other is null) throw new ArgumentNullException(nameof(other));
        if (other.Dimension != Dimension)
            throw new ArgumentException("Dimension mismatch.");

        var result = new SparseSymmetricMatrix(Dimension);

        var acc    = System.Buffers.ArrayPool<double>.Shared.Rent(Dimension);
        var stamp  = System.Buffers.ArrayPool<int>.Shared.Rent(Dimension);
        var filled = System.Buffers.ArrayPool<int>.Shared.Rent(Dimension);
        Array.Clear(stamp, 0, Dimension);
        
        int currentStamp = 0;
        int filledCount;
        int i;

        try
        {
            for (i = 0; i < Dimension; i++)
            {
                currentStamp++;
                filledCount = 0;

                // AB
                AccumulateProduct(this, other, 1.0);
                // BA
                AccumulateProduct(other, this, 1.0);

                // Symmetric storage: keep upper triangle including the diagonal (j >= i).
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

        void AddToAcc(int j, double v)
        {
            if (stamp[j] != currentStamp)
            {
                stamp[j] = currentStamp;
                acc[j] = 0.0;
                filled[filledCount++] = j;
            }
            acc[j] += v;
        }

        void AccumulateProduct(SparseSymmetricMatrix A, SparseSymmetricMatrix B, double sign)
        {
            double aii = GetDiag(A, i);
            if (aii != 0.0)
            {
                double bii = GetDiag(B, i);
                if (bii != 0.0) AddToAcc(i, sign * aii * bii);
                if (B._neighbors.TryGetValue(i, out var niB))
                {
                    var spanB = CollectionsMarshal.AsSpan(niB);
                    for (int s = 0; s < spanB.Length; s++)
                        AddToAcc(spanB[s], sign * aii * GetFast(B, i, spanB[s]));
                }
            }
            if (A._neighbors.TryGetValue(i, out var niA))
            {
                var spanA = CollectionsMarshal.AsSpan(niA);
                for (int t = 0; t < spanA.Length; t++)
                {
                    int k = spanA[t];
                    double aik = GetFast(A, i, k);
                    double bkk = GetDiag(B, k);
                    if (bkk != 0.0) AddToAcc(k, sign * aik * bkk);
                    if (B._neighbors.TryGetValue(k, out var nkB))
                    {
                        var spanB = CollectionsMarshal.AsSpan(nkB);
                        for (int s = 0; s < spanB.Length; s++)
                            AddToAcc(spanB[s], sign * aik * GetFast(B, k, spanB[s]));
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// Sparse matrix–vector product y = A·x.
    /// </summary>
    public RealVector MultiplyVector(RealVector vector)
    {
        if (vector is null) throw new ArgumentNullException(nameof(vector));
        if (vector.Count != Dimension)
            throw new ArgumentException("Dimension mismatch.");

        var result = RealVector.Build.Dense(Dimension);

        for (int i = 0; i < Dimension; i++)
        {
            double s = 0.0;
            
            double aii = GetDiag(this, i);
            if (aii != 0.0)
                s += aii * vector[i];

            if (_neighbors.TryGetValue(i, out var ni))
            {
                var span = CollectionsMarshal.AsSpan(ni);
                for (int t = 0; t < span.Length; t++)
                {
                    int k = span[t];
                    s += GetFast(this, i, k) * vector[k];
                }
            }
            result[i] = s;
        }

        return result;
    }

    // ─── Scalar products & comparisons ───────────────────────────────────────────

    /// <summary>
    /// Frobenius inner product ⟨A, B⟩_F = tr(AᵀB) = Σ_i A_ii·B_ii + 2·Σ_{i&lt;j} A_ij·B_ij
    /// </summary>
    public double FrobeniusInnerProduct(SparseSymmetricMatrix other)
    {
        if (other is null) throw new ArgumentNullException(nameof(other));
        if (other.Dimension != Dimension)
            throw new ArgumentException("Dimension mismatch.");

        double sum = 0.0;

        var (small, big) = Count <= other.Count ? (this, other) : (other, this);

        foreach (var kv in small._terms)
        {
            ref double v = ref CollectionsMarshal.GetValueRefOrNullRef(big._terms, kv.Key);
            if (!Unsafe.IsNullRef(ref v))
            {
                sum += kv.Value * v;
                var (i, j) = SplitKey(kv.Key);
                if (i != j) sum += kv.Value * v;
            }
        }

        return sum;
    }

    /// <summary>‖A − B‖_F ≤ tolerance, reusing the existing DifferenceNormSquared.</summary>
    public bool IsNear(SparseSymmetricMatrix other, double tolerance = Float64Utils.DefaultTolerance)
    {
        if (other.Dimension != Dimension) return false;
        if (tolerance <= 0.0)
            return DifferenceNormSquared(other) == 0.0;

        double d2 = DifferenceNormSquared(other);
        return d2 <= tolerance * tolerance;
    }

    /// <summary>True iff AB = BA, i.e. ‖[A, B]‖_F ≤ tolerance.</summary>
    public bool CommutesWith(SparseSymmetricMatrix other, double tolerance = Float64Utils.DefaultTolerance)
    {
        if (other is null) throw new ArgumentNullException(nameof(other));
        if (other.Dimension != Dimension)
            throw new ArgumentException("Dimension mismatch.");

        var comm = Commutator(other, tolerance);
        return comm.FrobeniusNormSquared() <= tolerance * tolerance;
    }

    /// <summary>Structural equality (same dimension and identical term set).</summary>
    public bool EqualsStructure(SparseSymmetricMatrix other)
    {
        if (other.Dimension != Dimension || other.Count != Count)
            return false;

        foreach (var kv in _terms)
        {
            ref double v = ref CollectionsMarshal.GetValueRefOrNullRef(other._terms, kv.Key);
            if (Unsafe.IsNullRef(ref v) || v != kv.Value)
                return false;
        }
        return true;
    }

    // ─── Operator overloads ──────────────────────────────────────────────────────

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SparseSymmetricMatrix operator +(SparseSymmetricMatrix a, SparseSymmetricMatrix b)
        => a.Add(b);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SparseSymmetricMatrix operator -(SparseSymmetricMatrix a, SparseSymmetricMatrix b)
        => b.Subtract(b);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SparseSymmetricMatrix operator -(SparseSymmetricMatrix a)
        => a.Negate();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SparseSymmetricMatrix operator *(double s, SparseSymmetricMatrix a)
        => a.Scale(s);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SparseSymmetricMatrix operator *(SparseSymmetricMatrix a, double s)
        => a.Scale(s);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealSparseMatrix operator *(SparseSymmetricMatrix a, SparseSymmetricMatrix b)
        => a.Multiply(b);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealVector operator *(SparseSymmetricMatrix a, RealVector v)
        => a.MultiplyVector(v);

    // ─── Shared hot-path accessors ───────────────────────────────────────────────

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double GetFast(SparseSymmetricMatrix m, int u, int v)
    {
        ref double valRef = ref CollectionsMarshal.GetValueRefOrNullRef(m._terms, MakeKey(u, v));
        return Unsafe.IsNullRef(ref valRef) ? 0.0 : valRef;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double GetDiag(SparseSymmetricMatrix m, int i)
    {
        ref double valRef = ref CollectionsMarshal.GetValueRefOrNullRef(m._terms, MakeKey(i, i));
        return Unsafe.IsNullRef(ref valRef) ? 0.0 : valRef;
    }
}

