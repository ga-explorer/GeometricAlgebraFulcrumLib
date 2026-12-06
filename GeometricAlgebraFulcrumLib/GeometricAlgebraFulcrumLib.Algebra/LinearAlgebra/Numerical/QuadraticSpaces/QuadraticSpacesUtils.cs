using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces;

/// <summary>
/// Numerical kernels shared by the quadratic-space representations. Metric products are written Dot(a, M·b):
/// M·b is formed first and passed as the second operand. Every reduction uses one fixed summation order
/// (four interleaved lanes, combined as (l0 + l1) + (l2 + l3), then the tail), so the result does not depend
/// on the width of the hardware vector unit. The 256-bit vector path and the scalar path use the same lane
/// assignment and combine order, so they agree bit for bit. For diagonal metrics with entries in {−1, 0, +1}
/// and for the Witt metric, M·b involves only copies, swaps and sign flips and is exact. Spaces with equal
/// metric matrices therefore give identical inner products, Gram matrices and decisions.
/// </summary>
internal static class QuadraticSpacesUtils
{
    /// <summary>Double-precision machine epsilon, 2⁻⁵² (about 2.22 × 10⁻¹⁶).</summary>
    public const double MachineEpsilon = 2.220446049250313e-16;

    /// <summary>1/√2 as the correctly rounded double, equal to Math.Sqrt(0.5).</summary>
    public const double InvSqrt2 = 0.70710678118654752440;

    /// <summary>
    /// Dimension limit of 1024 doubles (8 KB) for stack-allocated scratch buffers. Defined here only;
    /// this file does not use it.
    /// </summary>
    public const int StackAllocThreshold = 1024;

    /// <summary>
    /// Returns the entries of v as an array. Uses the vector's own storage when MathNet exposes it, and a
    /// copy otherwise. Writing into the result can change v when the storage is shared.
    /// </summary>
    /// <param name="v">The vector to read.</param>
    /// <returns>The entries of v in order.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double[] ValuesOf(Vector<double> v)
        => v.AsArray() ?? v.ToArray();

    /// <summary>
    /// Returns the entries of m in column-major order. Uses the matrix's own storage when MathNet exposes it,
    /// and a copy otherwise. Writing into the result can change m when the storage is shared.
    /// </summary>
    /// <param name="m">The matrix to read.</param>
    /// <returns>The entries of m, column by column.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double[] ColumnMajorValuesOf(Matrix<double> m)
        => m.AsColumnMajorArray() ?? m.ToColumnMajorArray();


    /// <summary>
    /// Σ aᵢ·bᵢ in the fixed lane order. Element i goes to lane i mod 4, the lanes are combined as
    /// (l0 + l1) + (l2 + l3), and the last n mod 4 products are added one at a time. Throws ArgumentException
    /// when the lengths differ.
    /// </summary>
    /// <param name="a">First operand.</param>
    /// <param name="b">Second operand, with the same length as a.</param>
    /// <returns>The dot product rounded in the fixed order.</returns>
    public static double Dot(ReadOnlySpan<double> a, ReadOnlySpan<double> b)
    {
        // Reject mismatched lengths before any reduction
        var n = a.Length;
        if (b.Length != n)
            throw new ArgumentException("Vector lengths differ.");

        var i = 0;
        double l0 = 0.0, l1 = 0.0, l2 = 0.0, l3 = 0.0;

        // Vector path: lane k of acc accumulates the products with index ≡ k (mod 4)
        if (Vector256.IsHardwareAccelerated && n >= 4)
        {
            ref var ra = ref MemoryMarshal.GetReference(a);
            ref var rb = ref MemoryMarshal.GetReference(b);
            var acc = Vector256<double>.Zero;

            for (; i <= n - 4; i += 4)
                acc += Vector256.LoadUnsafe(ref ra, (nuint)i) * Vector256.LoadUnsafe(ref rb, (nuint)i);

            l0 = acc.GetElement(0);
            l1 = acc.GetElement(1);
            l2 = acc.GetElement(2);
            l3 = acc.GetElement(3);
        }
        // Scalar path: the same lane assignment, one element at a time
        else
        {
            for (; i <= n - 4; i += 4)
            {
                l0 += a[i] * b[i];
                l1 += a[i + 1] * b[i + 1];
                l2 += a[i + 2] * b[i + 2];
                l3 += a[i + 3] * b[i + 3];
            }
        }

        // Combine the four lanes in the fixed order (l0 + l1) + (l2 + l3)
        var sum = (l0 + l1) + (l2 + l3);

        // Tail: the remaining n mod 4 products
        for (; i < n; i++)
            sum += a[i] * b[i];

        return sum;
    }

    /// <summary>
    /// Σ aᵢ·(dᵢ·bᵢ) in the same lane order as Dot. When every dᵢ is in {−1, 0, +1}, the product dᵢ·bᵢ is exact,
    /// so the result equals Dot(a, d∘b). Throws ArgumentException when the lengths differ.
    /// </summary>
    /// <param name="a">First operand.</param>
    /// <param name="b">Second operand.</param>
    /// <param name="d">Diagonal weights, applied to b before the product with a.</param>
    /// <returns>The weighted dot product rounded in the fixed order.</returns>
    public static double DiagonalDot(ReadOnlySpan<double> a, ReadOnlySpan<double> b, ReadOnlySpan<double> d)
    {
        // Reject mismatched lengths before any reduction
        var n = a.Length;
        if (b.Length != n || d.Length != n)
            throw new ArgumentException("Vector lengths differ.");

        var i = 0;
        double l0 = 0.0, l1 = 0.0, l2 = 0.0, l3 = 0.0;

        // Vector path: lane k of acc accumulates the products with index ≡ k (mod 4)
        if (Vector256.IsHardwareAccelerated && n >= 4)
        {
            ref var ra = ref MemoryMarshal.GetReference(a);
            ref var rb = ref MemoryMarshal.GetReference(b);
            ref var rd = ref MemoryMarshal.GetReference(d);
            var acc = Vector256<double>.Zero;

            for (; i <= n - 4; i += 4)
                acc += Vector256.LoadUnsafe(ref ra, (nuint)i) *
                       (Vector256.LoadUnsafe(ref rd, (nuint)i) * Vector256.LoadUnsafe(ref rb, (nuint)i));

            l0 = acc.GetElement(0);
            l1 = acc.GetElement(1);
            l2 = acc.GetElement(2);
            l3 = acc.GetElement(3);
        }
        // Scalar path: the same lane assignment, one element at a time
        else
        {
            for (; i <= n - 4; i += 4)
            {
                l0 += a[i] * (d[i] * b[i]);
                l1 += a[i + 1] * (d[i + 1] * b[i + 1]);
                l2 += a[i + 2] * (d[i + 2] * b[i + 2]);
                l3 += a[i + 3] * (d[i + 3] * b[i + 3]);
            }
        }

        // Combine the four lanes in the fixed order (l0 + l1) + (l2 + l3)
        var sum = (l0 + l1) + (l2 + l3);

        // Tail: the remaining n mod 4 products
        for (; i < n; i++)
            sum += a[i] * (d[i] * b[i]);

        return sum;
    }

    /// <summary>
    /// Computes y = M_Witt·x for the Witt metric. Each of the first nullPairs pairs (2k, 2k+1) has its two
    /// entries swapped, and every later entry is multiplied by tailSign. Every step is an exact copy, swap or
    /// sign flip. Throws ArgumentException when the lengths differ.
    /// </summary>
    /// <param name="x">Input vector.</param>
    /// <param name="y">Output vector, written in full.</param>
    /// <param name="nullPairs">Number of null pairs at the start of the coordinates.</param>
    /// <param name="tailSign">Sign applied to each coordinate after the null pairs (±1).</param>
    public static void ApplyWittMetric(ReadOnlySpan<double> x, Span<double> y, int nullPairs, double tailSign)
    {
        // Reject mismatched lengths before writing
        var n = x.Length;
        if (y.Length != n)
            throw new ArgumentException("Vector lengths differ.");

        // Null pairs: swap the two coordinates of each pair (2k, 2k+1)
        for (var k = 0; k < nullPairs; k++)
        {
            var idx = 2 * k;
            y[idx] = x[idx + 1];
            y[idx + 1] = x[idx];
        }

        // Tail: multiply each remaining coordinate by tailSign
        for (var i = 2 * nullPairs; i < n; i++)
            y[i] = tailSign * x[i];
    }

    /// <summary>
    /// y = M·x for a symmetric n×n matrix M stored column-major. Row i of M equals column i, so each entry
    /// is Dot(row i, x). Throws ArgumentException when the lengths differ.
    /// </summary>
    /// <param name="m">Column-major entries of M, length n × n.</param>
    /// <param name="n">Dimension of M and x.</param>
    /// <param name="x">Input vector of length n.</param>
    /// <param name="y">Output vector of length n, written in full.</param>
    public static void SymmetricMultiply(double[] m, int n, ReadOnlySpan<double> x, Span<double> y)
    {
        // Reject mismatched lengths before writing
        if (x.Length != n || y.Length != n)
            throw new ArgumentException("Vector lengths differ.");

        var mSpan = m.AsSpan();
        for (var i = 0; i < n; i++)
            y[i] = Dot(mSpan.Slice(i * n, n), x);
    }

    /// <summary>
    /// Returns Q·diag(d)·Qᵀ as a DenseMatrix, where Q is a column-major n×n matrix and d holds the diagonal
    /// entries. Only the lower triangle is computed and then mirrored, so the result is exactly symmetric.
    /// </summary>
    /// <param name="q">Column-major entries of Q, length n × n.</param>
    /// <param name="n">Dimension.</param>
    /// <param name="d">Diagonal entries, length n.</param>
    /// <returns>The n×n symmetric matrix Q·diag(d)·Qᵀ.</returns>
    public static DenseMatrix SymmetricCongruence(double[] q, int n, ReadOnlySpan<double> d)
    {
        // Row-major copy qt, so that row i of Q is contiguous
        var qt = new double[n * n];
        for (var k = 0; k < n; k++)
        for (var i = 0; i < n; i++)
            qt[i * n + k] = q[k * n + i];

        var result = new DenseMatrix(n, n);
        var r = result.Values;
        var scaledRow = new double[n];
        var qtSpan = qt.AsSpan();

        for (var i = 0; i < n; i++)
        {
            // Scaled row i: Q[i,k]·d[k]
            for (var k = 0; k < n; k++)
                scaledRow[k] = qt[i * n + k] * d[k];

            // Entry (i, j) = Σₖ Q[i,k]·d[k]·Q[j,k], computed for j ≤ i and mirrored
            for (var j = 0; j <= i; j++)
            {
                var value = Dot(scaledRow, qtSpan.Slice(j * n, n));
                r[j * n + i] = value;
                r[i * n + j] = value;
            }
        }

        return result;
    }

    /// <summary>
    /// Writes the entrywise difference a − b into result. Throws ArgumentException when the lengths differ.
    /// </summary>
    /// <param name="a">Minuend.</param>
    /// <param name="b">Subtrahend, with the same length as a.</param>
    /// <param name="result">Output of the same length, written in full.</param>
    public static void Difference(ReadOnlySpan<double> a, ReadOnlySpan<double> b, Span<double> result)
    {
        // Reject mismatched lengths before writing
        var n = a.Length;
        if (b.Length != n || result.Length != n)
            throw new ArgumentException("Vector lengths differ.");

        for (var i = 0; i < n; i++)
            result[i] = a[i] - b[i];
    }

    /// <summary>
    /// Euclidean norm of each column of a column-major rows × cols array, computed as √⟨c, c⟩ with the
    /// fixed-order Dot.
    /// </summary>
    /// <param name="values">Column-major entries, length rows × cols.</param>
    /// <param name="rows">Number of rows, which is the length of each column.</param>
    /// <param name="cols">Number of columns.</param>
    /// <returns>An array of length cols holding the column norms.</returns>
    public static double[] ColumnNorms(double[] values, int rows, int cols)
    {
        var norms = new double[cols];
        var span = values.AsSpan();

        for (var c = 0; c < cols; c++)
        {
            var column = span.Slice(c * rows, rows);
            norms[c] = Math.Sqrt(Dot(column, column));
        }

        return norms;
    }

    /// <summary>
    /// max|xᵢ| over the span, computed with Math.Max so that a NaN entry makes the result NaN.
    /// Returns 0 for an empty span.
    /// </summary>
    /// <param name="values">Values to scan.</param>
    /// <returns>The largest absolute value, or NaN when an entry is NaN.</returns>
    public static double MaxAbs(ReadOnlySpan<double> values)
    {
        var max = 0.0;
        foreach (var x in values)
            max = Math.Max(max, Math.Abs(x));

        return max;
    }

    /// <summary>
    /// Tests whether the n×n column-major matrix A is skew-symmetric to a relative tolerance:
    /// |Aᵢⱼ + Aⱼᵢ| ≤ relativeTolerance·max|A| for every i ≤ j, diagonal included. Returns false when an entry
    /// is not finite, and true for the zero matrix.
    /// </summary>
    /// <param name="values">Column-major entries of A, length n × n.</param>
    /// <param name="n">Dimension of A.</param>
    /// <param name="relativeTolerance">Tolerance relative to the largest absolute entry.</param>
    /// <returns>True when A is skew-symmetric within the tolerance.</returns>
    public static bool IsNearSkewSymmetric(double[] values, int n, double relativeTolerance)
    {
        // Scale of the matrix, and rejection of non-finite input
        var maxAbs = MaxAbs(values.AsSpan(0, n * n));
        if (!double.IsFinite(maxAbs))
            return false;

        if (maxAbs == 0.0)
            return true;

        var threshold = relativeTolerance * maxAbs;

        // Compare each pair (Aᵢⱼ, Aⱼᵢ) with i ≤ j
        for (var j = 0; j < n; j++)
        for (var i = 0; i <= j; i++)
            if (Math.Abs(values[j * n + i] + values[i * n + j]) > threshold)
                return false;

        return true;
    }

    /// <summary>
    /// One step of Neumaier's compensated summation. Adds value to the running sum, and adds the rounding
    /// error of that addition to compensation. The exact total is sum + compensation, up to rounding.
    /// </summary>
    /// <param name="sum">Running sum, updated to the rounded total.</param>
    /// <param name="compensation">Running total of rounding errors, updated.</param>
    /// <param name="value">Term to add.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void NeumaierAdd(ref double sum, ref double compensation, double value)
    {
        // Rounded total of the two operands
        var t = sum + value;

        // Recover the rounding error from whichever operand has the larger magnitude
        if (Math.Abs(sum) >= Math.Abs(value))
            compensation += (sum - t) + value;
        else
            compensation += (value - t) + sum;

        sum = t;
    }

    /// <summary>
    /// a·d − b² for the symmetric 2×2 matrix [[a, b], [b, d]], which is its determinant. Uses Kahan's
    /// fused-multiply-add scheme. The stated bound is a relative error of at most 2 ulp.
    /// </summary>
    /// <param name="a">Upper-left entry.</param>
    /// <param name="d">Lower-right entry.</param>
    /// <param name="b">Off-diagonal entry.</param>
    /// <returns>The determinant a·d − b².</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Determinant2x2Symmetric(double a, double d, double b)
    {
        // Rounded square of b, and the exact rounding error of that square
        var w = b * b;
        var e = Math.FusedMultiplyAdd(-b, b, w);

        // a·d − w, rounded once by the fused multiply-add
        var f = Math.FusedMultiplyAdd(a, d, -w);

        // Add the error term back
        return f + e;
    }

    /// <summary>Unnormalised sinc, sin x / x, with the value 1 at x = 0.</summary>
    /// <param name="x">Argument.</param>
    /// <returns>sin x / x, or 1 when x is 0.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Sinc(double x)
        => x == 0.0 ? 1.0 : Math.Sin(x) / x;

    /// <summary>Hyperbolic sinc, sinh x / x, with the value 1 at x = 0. Used in place of Sinc for hyperbolic planes.</summary>
    /// <param name="x">Argument.</param>
    /// <returns>sinh x / x, or 1 when x is 0.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Sinhc(double x)
        => x == 0.0 ? 1.0 : Math.Sinh(x) / x;

    /// <summary>
    /// Euclidean norm of x without spurious overflow or underflow. When the plain sum of squares is finite and
    /// greater than 10⁻²⁸⁰, returns its square root. Otherwise it scales by the largest magnitude. Returns 0
    /// for the zero vector, and propagates NaN and infinity.
    /// </summary>
    /// <param name="x">Vector to measure.</param>
    /// <returns>The Euclidean norm of x.</returns>
    public static double SafeNorm(ReadOnlySpan<double> x)
    {
        // Plain sum of squares, used when it is finite and safely above underflow
        var sumSq = Dot(x, x);
        if (double.IsFinite(sumSq) && sumSq > 1e-280)
            return Math.Sqrt(sumSq);

        // Otherwise scale by the largest magnitude, and return zero, NaN or infinity directly
        var scale = MaxAbs(x);
        if (!(scale > 0.0) || !double.IsFinite(scale))
            return scale;

        // Sum the squares of the scaled entries, then restore the scale
        var acc = 0.0;
        foreach (var v in x)
        {
            var r = v / scale;
            acc += r * r;
        }

        return scale * Math.Sqrt(acc);
    }

    /// <summary>
    /// Exactly symmetric k×k Gram matrix with Gᵢⱼ = Dot((M·B)ᵢ, Bⱼ) = Bᵢᵀ·M·Bⱼ. Entries are computed for
    /// i ≥ j and mirrored. b and mb are column-major n×k arrays holding B and M·B.
    /// </summary>
    /// <param name="b">Column-major entries of B, length n × k.</param>
    /// <param name="mb">Column-major entries of M·B, length n × k.</param>
    /// <param name="n">Number of rows, the length of each column.</param>
    /// <param name="k">Number of columns.</param>
    /// <returns>The k×k symmetric Gram matrix.</returns>
    public static DenseMatrix SymmetricGram(double[] b, double[] mb, int n, int k)
    {
        var g = new DenseMatrix(k, k);
        var gv = g.Values;
        var bSpan = b.AsSpan();
        var mbSpan = mb.AsSpan();

        // Entry (i, j), for j ≤ i, is the metric product of column i of M·B with column j of B
        for (var i = 0; i < k; i++)
        {
            var mbi = mbSpan.Slice(i * n, n);
            for (var j = 0; j <= i; j++)
            {
                var value = Dot(mbi, bSpan.Slice(j * n, n));
                gv[j * k + i] = value;
                gv[i * k + j] = value;
            }
        }

        return g;
    }

    /// <summary>
    /// Cross products Cᵢⱼ = Dot(Aᵢ, Xⱼ) between the columns of a column-major n×kA matrix A and an n×m matrix X.
    /// The result is not symmetrised.
    /// </summary>
    /// <param name="a">Column-major entries of A, length n × kA.</param>
    /// <param name="kA">Number of columns of A.</param>
    /// <param name="x">Column-major entries of X, length n × m.</param>
    /// <param name="m">Number of columns of X.</param>
    /// <param name="n">Number of rows of A and X.</param>
    /// <returns>The kA×m matrix C.</returns>
    public static DenseMatrix CrossProduct(double[] a, int kA, double[] x, int m, int n)
    {
        var c = new DenseMatrix(kA, m);
        var cv = c.Values;
        var aSpan = a.AsSpan();
        var xSpan = x.AsSpan();

        // Column j of C holds the products of every column of A with column j of X
        for (var j = 0; j < m; j++)
        {
            var xj = xSpan.Slice(j * n, n);
            for (var i = 0; i < kA; i++)
                cv[j * kA + i] = Dot(aSpan.Slice(i * n, n), xj);
        }

        return c;
    }

    /// <summary>
    /// V·diag(f)·Vᵀ for a k×k column-major matrix V whose columns are eigenvectors, with f the values of a
    /// spectral function. Entry (i, j) is Σₘ Vᵢₘ·fₘ·Vⱼₘ. The result is exactly symmetric.
    /// </summary>
    /// <param name="v">Column-major entries of V, length k × k.</param>
    /// <param name="k">Dimension of V.</param>
    /// <param name="f">Spectral values, length k.</param>
    /// <returns>The k×k symmetric matrix V·diag(f)·Vᵀ.</returns>
    public static DenseMatrix SymmetricSpectralFunction(double[] v, int k, ReadOnlySpan<double> f)
    {
        // Row-major copy vt, so that row i of V is contiguous: vt[i·k + m] = Vᵢₘ
        var vt = new double[k * k];
        for (var m = 0; m < k; m++)
        for (var i = 0; i < k; i++)
            vt[i * k + m] = v[m * k + i];

        var result = new DenseMatrix(k, k);
        var r = result.Values;
        var scaledRow = new double[k];
        var vtSpan = vt.AsSpan();

        for (var i = 0; i < k; i++)
        {
            // Scaled row i: Vᵢₘ·fₘ
            for (var m = 0; m < k; m++)
                scaledRow[m] = vt[i * k + m] * f[m];

            // Entry (i, j), for j ≤ i, mirrored
            for (var j = 0; j <= i; j++)
            {
                var value = Dot(scaledRow, vtSpan.Slice(j * k, k));
                r[j * k + i] = value;
                r[i * k + j] = value;
            }
        }

        return result;
    }

    // ------------------------------------------------------------------------------------------------------------
    // Additions used by the identity-metric (Grassmann) classes. They are metric-free kernels and change nothing above.
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// Determinant of a dim × dim column-major matrix by Gaussian elimination with partial pivoting, done in place.
    /// Returns the sign (−1, 0 or +1) and writes log|det| to <paramref name="logAbs"/>. Each row swap and each
    /// negative pivot flips the sign. A pivot column whose largest magnitude is not above
    /// <paramref name="pivotTolerance"/> (or is NaN) makes the matrix singular: the sign is 0 and logAbs is −∞.
    /// The entries below the diagonal are left as scratch values; the input is destroyed.
    /// </summary>
    /// <param name="m">Column-major entries, at least dim × dim long. Overwritten.</param>
    /// <param name="dim">Matrix dimension. A 0 × 0 matrix has determinant +1.</param>
    /// <param name="pivotTolerance">Absolute threshold below which a pivot counts as zero.</param>
    /// <param name="logAbs">Receives log|det|, or −∞ when the sign is 0.</param>
    /// <returns>The sign of the determinant.</returns>
    public static int DeterminantSignInPlace(Span<double> m, int dim, double pivotTolerance, out double logAbs)
    {
        logAbs = 0.0;
        var sign = 1;

        for (var col = 0; col < dim; col++)
        {
            var colOffset = col * dim;

            // Partial pivoting: the largest magnitude in the current column at or below the diagonal
            var pivotRow = col;
            var maxAbs = Math.Abs(m[colOffset + col]);
            for (var row = col + 1; row < dim; row++)
            {
                var v = Math.Abs(m[colOffset + row]);
                if (v > maxAbs)
                {
                    maxAbs = v;
                    pivotRow = row;
                }
            }

            if (!(maxAbs > pivotTolerance))
            {
                logAbs = double.NegativeInfinity;
                return 0;
            }

            // Swap the pivot row into place over the trailing columns; the swap flips the sign
            if (pivotRow != col)
            {
                for (var c = col; c < dim; c++)
                {
                    var i1 = c * dim + col;
                    var i2 = c * dim + pivotRow;
                    (m[i1], m[i2]) = (m[i2], m[i1]);
                }

                sign = -sign;
            }

            var pivot = m[colOffset + col];
            logAbs += Math.Log(Math.Abs(pivot));
            if (pivot < 0.0)
                sign = -sign;

            // Eliminate below the pivot; only the trailing columns are needed for the determinant
            for (var row = col + 1; row < dim; row++)
            {
                var factor = m[colOffset + row] / pivot;
                if (factor == 0.0) continue;

                for (var c = col + 1; c < dim; c++)
                    m[c * dim + row] -= factor * m[c * dim + col];
            }
        }

        return sign;
    }

    /// <summary>
    /// Exactly symmetric n × n matrix B·Bᵀ for a column-major n × k array B, so (B·Bᵀ)ᵢⱼ = Dot(row i of B, row j of B).
    /// Only the lower triangle is computed and then mirrored. For an orthonormal B this is the orthogonal projector
    /// onto span(B). A matrix with no columns gives the n × n zero matrix.
    /// </summary>
    /// <param name="b">Column-major entries of B, length n × k.</param>
    /// <param name="n">Number of rows of B.</param>
    /// <param name="k">Number of columns of B.</param>
    /// <returns>The n × n symmetric matrix B·Bᵀ.</returns>
    public static DenseMatrix SymmetricOuterGram(double[] b, int n, int k)
    {
        var result = new DenseMatrix(n, n);
        if (k == 0 || n == 0)
            return result;

        // Row-major copy bt, so that row i of B is contiguous: bt[i·k + c] = B[i, c]
        var bt = new double[n * k];
        for (var c = 0; c < k; c++)
        for (var i = 0; i < n; i++)
            bt[i * k + c] = b[c * n + i];

        var r = result.Values;
        var btSpan = bt.AsSpan();

        for (var i = 0; i < n; i++)
        {
            var rowI = btSpan.Slice(i * k, k);
            for (var j = 0; j <= i; j++)
            {
                var value = Dot(rowI, btSpan.Slice(j * k, k));
                r[j * n + i] = value;
                r[i * n + j] = value;
            }
        }

        return result;
    }
    
    /// <summary>
    /// Σ aᵢ·(dᵢ·bᵢ) evaluated as if in twice the working precision (the Dot2 scheme of Ogita, Rump and Oishi). Each
    /// product is split exactly into product + error with a fused multiply-add, and the sum is accumulated with TwoSum,
    /// so the result is accurate to about eps·|result| + eps²·Σ|aᵢ·bᵢ|. Use it for indefinite diagonal metrics, where
    /// Σ aᵢ·dᵢ·bᵢ cancels near the null cone and DiagonalDot loses up to eps·Σ|aᵢ·bᵢ| in absolute terms. dᵢ·bᵢ is exact
    /// for dᵢ ∈ {−1, 0, +1}. About three times the cost of DiagonalDot. It does not reproduce DiagonalDot's rounding.
    /// Throws ArgumentException when the lengths differ.
    /// </summary>
    /// <param name="a">First operand.</param>
    /// <param name="b">Second operand.</param>
    /// <param name="d">Diagonal weights, applied to b before the product with a.</param>
    /// <returns>The weighted dot product, rounded once from a double-double accumulation.</returns>
    public static double DiagonalDot2(ReadOnlySpan<double> a, ReadOnlySpan<double> b, ReadOnlySpan<double> d)
    {
        var n = a.Length;
        if (b.Length != n || d.Length != n)
            throw new ArgumentException("Vector lengths differ.");

        var sum = 0.0;
        var compensation = 0.0;

        for (var i = 0; i < n; i++)
        {
            // Exact product split: product + productError = aᵢ·(dᵢ·bᵢ)
            var db = d[i] * b[i];
            var product = a[i] * db;
            var productError = Math.FusedMultiplyAdd(a[i], db, -product);

            // TwoSum: the rounding error of sum + product, recovered exactly
            var next = sum + product;
            var z = next - sum;
            compensation += (sum - (next - z)) + (product - z) + productError;
            sum = next;
        }

        return sum + compensation;
    }

    /// <summary>
    /// Σ dᵢ·(aᵢ − bᵢ)² evaluated as if in twice the working precision. Each difference is split exactly into
    /// x + xError with TwoSum, so the rounding of aᵢ − bᵢ is not lost. Each square is expanded as
    /// x² + 2·x·xError, with the rounding error of x² recovered by a fused multiply-add. The terms are accumulated with
    /// TwoSum. Terms with dᵢ = 0 are skipped. Use it for indefinite diagonal metrics. Throws ArgumentException when the
    /// lengths differ.
    /// </summary>
    /// <param name="a">First point.</param>
    /// <param name="b">Second point.</param>
    /// <param name="d">Diagonal weights in {−1, 0, +1}.</param>
    /// <returns>The metric squared distance, rounded once from a double-double accumulation.</returns>
    public static double DiagonalDistanceSquared2(ReadOnlySpan<double> a, ReadOnlySpan<double> b, ReadOnlySpan<double> d)
    {
        var n = a.Length;
        if (b.Length != n || d.Length != n)
            throw new ArgumentException("Vector lengths differ.");

        var sum = 0.0;
        var compensation = 0.0;

        for (var i = 0; i < n; i++)
        {
            var di = d[i];
            if (di == 0d) continue;

            // TwoSum: x + xError = aᵢ − bᵢ exactly
            var ai = a[i];
            var minusBi = -b[i];
            var x = ai + minusBi;
            var z0 = x - ai;
            var xError = (ai - (x - z0)) + (minusBi - z0);

            // (x + xError)² = x² + 2·x·xError + O(xError²), with the rounding error of x² recovered exactly
            var square = x * x;
            var squareError = Math.FusedMultiplyAdd(x, x, -square) + 2.0 * x * xError;

            if (di < 0d)
            {
                square = -square;
                squareError = -squareError;
            }

            // TwoSum accumulation
            var next = sum + square;
            var z = next - sum;
            compensation += (sum - (next - z)) + (square - z) + squareError;
            sum = next;
        }

        return sum + compensation;
    }
}
