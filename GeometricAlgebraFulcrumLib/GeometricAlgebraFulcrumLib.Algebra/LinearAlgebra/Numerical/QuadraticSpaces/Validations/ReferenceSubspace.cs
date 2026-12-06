// =====================================================================================================
//  QuadraticSubspaceAccuracySuite — reference-based checks shared by the four subspace evaluators.
//
//  Every expected value is computed from the blade's stored representation (Weight, BasisMatrix) and the
//  independent ReferenceMetricContext (metric M, frame F with FᵀMF = J), never from another library routine:
//    * blades are compared through their Plücker coordinates p_S = w·det(Q[S, :]) (exact own LU), which
//      compares span, orientation and weight at once and is independent of the chosen basis;
//    * contractions use A⌋_M B = (M̃A)⌋_E B, M̃A = w·(Mq₁)∧…∧(Mq_k), with the Euclidean basis-blade rule
//      e_S⌋e_T = ε(S, T)·e_{T∖S} for S ⊆ T; A⌊B = (B̃⌋Ã)~; Hodge ⋆A = (−1)^(k(k−1)/2)·A⌋_E I;
//    * projectors are P = Q·(QᵀMQ)⁻¹·QᵀM from M_ref; distances and angles come from constructions with known
//      principal angles (including θ = 1e-12 … 1e-6, where acos-based formulas lose every digit).
//  Each check prints one line through the evaluator's PrintResults (shown only if max error > its tolerance).
//  An exception inside a check scores 10.
// =====================================================================================================

using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations;

using RealMatrix = MathNet.Numerics.LinearAlgebra.Matrix<double>;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator
/// <summary>Independent exterior-algebra reference (own determinants, no library routine).</summary>
internal static class ReferenceSubspace
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(int N, int K), (ulong[] Masks, Dictionary<ulong, int> Index)> Combinations = new();


    public static ulong[] Masks(int n, int k) => GetCombinations(n, k).Masks;

    public static Dictionary<ulong, int> Index(int n, int k) => GetCombinations(n, k).Index;

    private static (ulong[] Masks, Dictionary<ulong, int> Index) GetCombinations(int n, int k)
        => Combinations.GetOrAdd((n, k), key => BuildCombinations(key.N, key.K));

    // Gosper's hack: all n-bit masks with k set bits, increasing.
    private static (ulong[] Masks, Dictionary<ulong, int> Index) BuildCombinations(int n, int k)
    {
        if (n < 0 || n > 62 || k < 0 || k > n)
            throw new ArgumentOutOfRangeException(nameof(k), $"Invalid combination ({n} choose {k}).");

        var masks = new List<ulong>();
        if (k == 0)
        {
            masks.Add(0UL);
        }
        else
        {
            var limit = 1UL << n;
            var m = (1UL << k) - 1UL;
            while (m < limit)
            {
                masks.Add(m);
                var c = m & (~m + 1UL);
                var r = m + c;
                m = (((r ^ m) >> 2) / c) | r;
            }
        }

        var index = new Dictionary<ulong, int>(masks.Count);
        for (var i = 0; i < masks.Count; i++) index[masks[i]] = i;

        return (masks.ToArray(), index);
    }


    public static int ReverseSign(int k) => ((k * (k - 1) / 2) & 1) == 0 ? 1 : -1;

    public static int GradeInvolutionSign(int k) => (k & 1) == 0 ? 1 : -1;

    /// <summary>Sign of e_a·e_b → ±e_(a xor b) for an orthonormal Euclidean basis (reordering sign).</summary>
    public static int ReorderSign(ulong a, ulong b)
    {
        var swaps = 0;
        a >>= 1;
        while (a != 0)
        {
            swaps += System.Numerics.BitOperations.PopCount(a & b);
            a >>= 1;
        }

        return (swaps & 1) == 0 ? 1 : -1;
    }


    public static double Norm(double[] values)
    {
        var scale = 0.0;
        foreach (var v in values) scale = Math.Max(scale, Math.Abs(v));
        if (scale == 0.0 || !double.IsFinite(scale)) return scale;

        var sum = 0.0;
        foreach (var v in values)
        {
            var x = v / scale;
            sum += x * x;
        }

        return scale * Math.Sqrt(sum);
    }


    /// <summary>Determinant by LU with partial pivoting of a column-major m×m array (destroyed); 1 for m = 0.</summary>
    public static double Determinant(double[] a, int m)
    {
        var det = 1.0;

        for (var c = 0; c < m; c++)
        {
            var pivotRow = c;
            var best = Math.Abs(a[c * m + c]);
            for (var r = c + 1; r < m; r++)
            {
                var v = Math.Abs(a[c * m + r]);
                if (v > best)
                {
                    best = v;
                    pivotRow = r;
                }
            }

            if (best == 0.0) return 0.0;

            if (pivotRow != c)
            {
                for (var j = c; j < m; j++)
                    (a[j * m + c], a[j * m + pivotRow]) = (a[j * m + pivotRow], a[j * m + c]);
                det = -det;
            }

            var pivot = a[c * m + c];
            det *= pivot;

            for (var r = c + 1; r < m; r++)
            {
                var f = a[c * m + r] / pivot;
                if (f == 0.0) continue;
                for (var j = c + 1; j < m; j++)
                    a[j * m + r] -= f * a[j * m + c];
            }
        }

        return det;
    }

    public static double Determinant(RealMatrix a)
    {
        if (a.RowCount != a.ColumnCount)
            throw new ArgumentException("Square matrix required.", nameof(a));

        return Determinant(a.ToColumnMajorArray(), a.RowCount);
    }


    /// <summary>Plücker coordinates w·det(B[S, :]) of the blade w·b₁∧…∧b_k (any basis, orthonormal or not).</summary>
    public static ReferenceBlade Blade(RealMatrix basis, double weight)
    {
        var n = basis.RowCount;
        var k = basis.ColumnCount;
        if (k > n) return ReferenceBlade.Zero;

        var values = basis.ToColumnMajorArray();
        var masks = Masks(n, k);
        var coordinates = new double[masks.Length];
        var buffer = new double[k * k];
        var rows = new int[k];

        for (var t = 0; t < masks.Length; t++)
        {
            var mask = masks[t];
            var count = 0;
            for (var i = 0; i < n && count < k; i++)
                if ((mask & (1UL << i)) != 0) rows[count++] = i;

            for (var c = 0; c < k; c++)
                for (var r = 0; r < k; r++)
                    buffer[c * k + r] = values[c * n + rows[r]];

            coordinates[t] = weight * Determinant(buffer, k);
        }

        return new ReferenceBlade(k, coordinates);
    }

    public static ReferenceBlade Blade(QuadraticSubspaceBase subspace)
        => Blade(subspace.BasisMatrix, subspace.Weight);

    /// <summary>The unit pseudoscalar e₀∧…∧e_(n−1).</summary>
    public static ReferenceBlade Pseudoscalar(int n) => new(n, [1.0]);


    /// <summary>Euclidean left contraction of coordinate blades: Σ α_S β_T ε(S, T) e_(T∖S) over S ⊆ T.</summary>
    public static ReferenceBlade LeftContraction(int n, ReferenceBlade a, ReferenceBlade b)
    {
        if (a.Grade > b.Grade) return ReferenceBlade.Zero;

        var g = b.Grade - a.Grade;
        var masksB = Masks(n, b.Grade);
        var indexA = Index(n, a.Grade);
        var indexG = Index(n, g);
        var result = new double[Masks(n, g).Length];

        for (var tb = 0; tb < masksB.Length; tb++)
        {
            var beta = b.Coordinates[tb];
            if (beta == 0.0) continue;

            var t = masksB[tb];
            for (var s = t; ; s = (s - 1) & t)
            {
                if (System.Numerics.BitOperations.PopCount(s) == a.Grade)
                {
                    var alpha = a.Coordinates[indexA[s]];
                    if (alpha != 0.0)
                        result[indexG[t & ~s]] += ReorderSign(s, t) * alpha * beta;
                }

                if (s == 0) break;
            }
        }

        return new ReferenceBlade(g, result);
    }


    /// <summary>Plücker error relative to max(‖expected‖, scale); a grade mismatch counts both norms.</summary>
    public static double Error(ReferenceBlade actual, ReferenceBlade expected, double scale)
    {
        var denominator = Math.Max(Math.Max(expected.Norm, scale), double.Epsilon);

        if (actual.Grade != expected.Grade || actual.Coordinates.Length != expected.Coordinates.Length)
            return (actual.Norm + expected.Norm) / denominator;

        var diff = new double[actual.Coordinates.Length];
        for (var i = 0; i < diff.Length; i++) diff[i] = actual.Coordinates[i] - expected.Coordinates[i];

        return Norm(diff) / denominator;
    }


    public static DenseMatrix Concat(int rows, params RealMatrix[] blocks)
    {
        var columns = blocks.Sum(b => b.ColumnCount);
        var result = new DenseMatrix(rows, columns);
        var offset = 0;

        foreach (var block in blocks)
        {
            if (block.RowCount != rows)
                throw new ArgumentException("Row count mismatch.", nameof(blocks));

            for (var c = 0; c < block.ColumnCount; c++)
                for (var r = 0; r < rows; r++)
                    result[r, offset + c] = block[r, c];

            offset += block.ColumnCount;
        }

        return result;
    }

    public static DenseMatrix Columns(RealMatrix a, int start, int count)
    {
        var result = new DenseMatrix(a.RowCount, count);
        for (var c = 0; c < count; c++)
            for (var r = 0; r < a.RowCount; r++)
                result[r, c] = a[r, start + c];

        return result;
    }

    public static DenseMatrix Column(RealVector v)
        => DenseMatrix.OfColumnVectors(v);

    public static bool SameValues(RealMatrix a, RealMatrix b)
        => a.RowCount == b.RowCount && a.ColumnCount == b.ColumnCount && a.ToColumnMajorArray().SequenceEqual(b.ToColumnMajorArray());

    public static bool IsExactlySymmetric(RealMatrix a)
    {
        for (var i = 0; i < a.RowCount; i++)
            for (var j = i + 1; j < a.ColumnCount; j++)
                if (a[i, j] != a[j, i]) return false;

        return true;
    }

    /// <summary>max(1, σ_max/σ_min); +∞ for a singular matrix.</summary>
    public static double ConditionNumber(RealMatrix a)
    {
        if (a.RowCount == 0 || a.ColumnCount == 0) return 1.0;

        var s = a.Svd(computeVectors: false).S;
        var smallest = s[s.Count - 1];
        return smallest > 0.0 ? Math.Max(1.0, s[0] / smallest) : double.PositiveInfinity;
    }

    /// <summary>Euclidean projector onto the column span (orthonormal columns).</summary>
    public static RealMatrix SpanProjector(RealMatrix orthonormalColumns)
        => orthonormalColumns.ColumnCount == 0
            ? new DenseMatrix(orthonormalColumns.RowCount, orthonormalColumns.RowCount)
            : orthonormalColumns * orthonormalColumns.Transpose();
}