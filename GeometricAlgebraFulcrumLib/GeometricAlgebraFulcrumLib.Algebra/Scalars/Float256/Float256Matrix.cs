using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256;

/// <summary>
/// Dense quad-double matrix (column-major) with the operations the oracles need: products, solves, orthonormal
/// bases, span distances and the matrix exponential and principal logarithm.
/// </summary>
public sealed class Float256Matrix(int rows, int columns)
{
    private const double OrthonormalTolerance = 1e-60;

    private readonly Float256[] _values = new Float256[rows * columns];

    public int Rows { get; } = rows;

    public int Columns { get; } = columns;

    public Float256 this[int i, int j]
    {
        get => _values[j * Rows + i];
        set => _values[j * Rows + i] = value;
    }

    public static Float256Matrix Identity(int n)
    {
        var result = new Float256Matrix(n, n);
        for (var i = 0; i < n; i++)
            result[i, i] = Float256.One;
        return result;
    }

    public static Float256Matrix FromReal(Matrix<double> matrix)
    {
        var result = new Float256Matrix(matrix.RowCount, matrix.ColumnCount);
        for (var j = 0; j < matrix.ColumnCount; j++)
        for (var i = 0; i < matrix.RowCount; i++)
            result[i, j] = matrix[i, j];
        return result;
    }

    public static Float256Matrix FromVector(Vector<double> vector)
    {
        var result = new Float256Matrix(vector.Count, 1);
        for (var i = 0; i < vector.Count; i++)
            result[i, 0] = vector[i];
        return result;
    }

    /// <summary>Each entry rounded to the nearest double.</summary>
    public Matrix<double> ToReal()
    {
        var result = new DenseMatrix(Rows, Columns);
        for (var j = 0; j < Columns; j++)
        for (var i = 0; i < Rows; i++)
            result[i, j] = this[i, j].ToDouble();
        return result;
    }

    /// <summary>The first column rounded to the nearest doubles.</summary>
    public Vector<double> ToRealVector()
    {
        var result = new DenseVector(Rows);
        for (var i = 0; i < Rows; i++)
            result[i] = this[i, 0].ToDouble();
        return result;
    }

    public Float256Matrix Clone()
    {
        var result = new Float256Matrix(Rows, Columns);
        Array.Copy(_values, result._values, _values.Length);
        return result;
    }

    public Float256Matrix Map(Func<Float256, Float256> f)
    {
        var result = new Float256Matrix(Rows, Columns);
        for (var k = 0; k < _values.Length; k++)
            result._values[k] = f(_values[k]);
        return result;
    }

    public Float256Matrix Transpose()
    {
        var result = new Float256Matrix(Columns, Rows);
        for (var j = 0; j < Columns; j++)
        for (var i = 0; i < Rows; i++)
            result[j, i] = this[i, j];
        return result;
    }

    public static Float256Matrix operator +(Float256Matrix a, Float256Matrix b)
    {
        CheckSameShape(a, b);
        var result = new Float256Matrix(a.Rows, a.Columns);
        for (var k = 0; k < a._values.Length; k++)
            result._values[k] = a._values[k] + b._values[k];
        return result;
    }

    public static Float256Matrix operator -(Float256Matrix a, Float256Matrix b)
    {
        CheckSameShape(a, b);
        var result = new Float256Matrix(a.Rows, a.Columns);
        for (var k = 0; k < a._values.Length; k++)
            result._values[k] = a._values[k] - b._values[k];
        return result;
    }

    public static Float256Matrix operator -(Float256Matrix a) => a.Map(x => -x);

    public static Float256Matrix operator *(Float256 s, Float256Matrix a) => a.Map(x => s * x);

    public static Float256Matrix operator *(Float256Matrix a, Float256Matrix b)
    {
        if (a.Columns != b.Rows)
            throw new ArgumentException($"Shape mismatch {a.Rows}×{a.Columns} · {b.Rows}×{b.Columns}.");

        var result = new Float256Matrix(a.Rows, b.Columns);
        for (var j = 0; j < b.Columns; j++)
        for (var k = 0; k < a.Columns; k++)
        {
            var bkj = b[k, j];
            if (bkj.IsZero()) continue;

            for (var i = 0; i < a.Rows; i++)
                result[i, j] += a[i, k] * bkj;
        }

        return result;
    }

    private static void CheckSameShape(Float256Matrix a, Float256Matrix b)
    {
        if (a.Rows != b.Rows || a.Columns != b.Columns)
            throw new ArgumentException($"Shape mismatch {a.Rows}×{a.Columns} vs {b.Rows}×{b.Columns}.");
    }

    public Float256Matrix Column(int j) => SubColumns(j, 1);

    public Float256Matrix SubColumns(int start, int count)
    {
        var result = new Float256Matrix(Rows, count);
        Array.Copy(_values, start * Rows, result._values, 0, count * Rows);
        return result;
    }

    public Float256Matrix Append(Float256Matrix other)
    {
        if (other.Rows != Rows)
            throw new ArgumentException("Row counts differ.");

        var result = new Float256Matrix(Rows, Columns + other.Columns);
        Array.Copy(_values, result._values, _values.Length);
        Array.Copy(other._values, 0, result._values, _values.Length, other._values.Length);
        return result;
    }

    /// <summary>The columns in reverse order.</summary>
    public Float256Matrix ReverseColumns()
    {
        var result = new Float256Matrix(Rows, Columns);
        for (var j = 0; j < Columns; j++)
            Array.Copy(_values, j * Rows, result._values, (Columns - 1 - j) * Rows, Rows);
        return result;
    }

    public Float256 FrobeniusNormSquared()
    {
        var sum = Float256.Zero;
        foreach (var x in _values)
            sum += x * x;
        return sum;
    }

    public Float256 FrobeniusNorm() => Float256.Sqrt(FrobeniusNormSquared());

    public double Norm => FrobeniusNorm().ToDouble();

    public double MaxAbs()
    {
        var max = 0.0;
        foreach (var x in _values)
            max = Math.Max(max, Math.Abs(x.ToDouble()));
        return max;
    }

    /// <summary>Largest column sum of absolute values (1-norm), in double.</summary>
    public double OneNorm()
    {
        var max = 0.0;
        for (var j = 0; j < Columns; j++)
        {
            var sum = 0.0;
            for (var i = 0; i < Rows; i++)
                sum += Math.Abs(this[i, j].ToDouble());
            max = Math.Max(max, sum);
        }

        return max;
    }

    public bool IsFinite() => _values.All(x => x.IsFinite());

    /// <summary>Solves this·X = B by LU with partial pivoting. Throws when a pivot is exactly zero.</summary>
    public Float256Matrix Solve(Float256Matrix b)
    {
        if (Rows != Columns || b.Rows != Rows)
            throw new ArgumentException("Solve needs a square matrix and a matching right-hand side.");

        var n = Rows;
        var a = Clone();
        var x = b.Clone();

        for (var k = 0; k < n; k++)
        {
            var p = k;
            var best = Math.Abs(a[k, k].ToDouble());
            for (var i = k + 1; i < n; i++)
            {
                var v = Math.Abs(a[i, k].ToDouble());
                if (v > best)
                {
                    best = v;
                    p = i;
                }
            }

            if (a[p, k].IsZero())
                throw new InvalidOperationException("Singular matrix in the quad-double solve.");

            if (p != k)
            {
                for (var j = 0; j < n; j++)
                    (a[k, j], a[p, j]) = (a[p, j], a[k, j]);
                for (var j = 0; j < x.Columns; j++)
                    (x[k, j], x[p, j]) = (x[p, j], x[k, j]);
            }

            for (var i = k + 1; i < n; i++)
            {
                var l = a[i, k] / a[k, k];
                if (l.IsZero()) continue;

                for (var j = k + 1; j < n; j++)
                    a[i, j] -= l * a[k, j];
                for (var j = 0; j < x.Columns; j++)
                    x[i, j] -= l * x[k, j];
            }
        }

        for (var c = 0; c < x.Columns; c++)
        for (var i = n - 1; i >= 0; i--)
        {
            var s = x[i, c];
            for (var j = i + 1; j < n; j++)
                s -= a[i, j] * x[j, c];
            x[i, c] = s / a[i, i];
        }

        return x;
    }

    public Float256Matrix Inverse() => Solve(Identity(Rows));

    /// <summary>Determinant by LU with partial pivoting; 1 for a 0×0 matrix, 0 when a pivot is exactly zero.</summary>
    public Float256 Determinant()
    {
        if (Rows != Columns)
            throw new ArgumentException("Determinant needs a square matrix.");

        var n = Rows;
        var a = Clone();
        var det = Float256.One;
        for (var k = 0; k < n; k++)
        {
            var p = k;
            var best = Math.Abs(a[k, k].ToDouble());
            for (var i = k + 1; i < n; i++)
            {
                var v = Math.Abs(a[i, k].ToDouble());
                if (v > best)
                {
                    best = v;
                    p = i;
                }
            }

            if (a[p, k].IsZero())
                return Float256.Zero;

            if (p != k)
            {
                for (var j = 0; j < n; j++)
                    (a[k, j], a[p, j]) = (a[p, j], a[k, j]);
                det = -det;
            }

            det *= a[k, k];
            for (var i = k + 1; i < n; i++)
            {
                var l = a[i, k] / a[k, k];
                if (l.IsZero()) continue;
                for (var j = k + 1; j < n; j++)
                    a[i, j] -= l * a[k, j];
            }
        }

        return det;
    }

    /// <summary>
    /// Orthonormal basis of the column span (Euclidean), by modified Gram–Schmidt applied twice. A column whose
    /// remainder is at or below 1e-60 of its original norm is treated as dependent and dropped.
    /// </summary>
    public Float256Matrix Orthonormalize()
    {
        var basis = new List<Float256[]>(Columns);
        for (var j = 0; j < Columns; j++)
        {
            var v = new Float256[Rows];
            for (var i = 0; i < Rows; i++)
                v[i] = this[i, j];

            var norm0 = NormOf(v);
            if (norm0.IsZero()) continue;

            for (var pass = 0; pass < 2; pass++)
                foreach (var q in basis)
                {
                    var d = Float256.Zero;
                    for (var i = 0; i < Rows; i++)
                        d += q[i] * v[i];
                    for (var i = 0; i < Rows; i++)
                        v[i] -= d * q[i];
                }

            var norm = NormOf(v);
            if (!(norm.ToDouble() > OrthonormalTolerance * norm0.ToDouble()))
                continue;

            for (var i = 0; i < Rows; i++)
                v[i] /= norm;
            basis.Add(v);
        }

        var result = new Float256Matrix(Rows, basis.Count);
        for (var j = 0; j < basis.Count; j++)
        for (var i = 0; i < Rows; i++)
            result[i, j] = basis[j][i];
        return result;

        static Float256 NormOf(Float256[] v)
        {
            var s = Float256.Zero;
            foreach (var x in v)
                s += x * x;
            return Float256.Sqrt(s);
        }
    }

    /// <summary>‖X − Q·Qᵀ·X‖_F/‖X‖_F for an orthonormal Q: how far span(X) lies outside span(Q).</summary>
    public static double ContainmentResidual(Float256Matrix orthonormal, Float256Matrix x)
    {
        var normX = x.FrobeniusNorm().ToDouble();
        if (normX == 0.0)
            return 0.0;

        if (orthonormal.Columns == 0)
            return 1.0;

        var rejection = x - orthonormal * (orthonormal.Transpose() * x);
        return rejection.FrobeniusNorm().ToDouble() / normX;
    }

    /// <summary>
    /// Distance between the spans of two bases: the larger of the two containment residuals of their orthonormal
    /// bases (an RMS sine of the principal angles). +∞ when the dimensions differ.
    /// </summary>
    public static double SpanDistance(Float256Matrix a, Float256Matrix b)
    {
        var qa = a.Orthonormalize();
        var qb = b.Orthonormalize();
        if (qa.Columns != qb.Columns)
            return double.PositiveInfinity;

        if (qa.Columns == 0)
            return 0.0;

        return Math.Max(ContainmentResidual(qb, qa), ContainmentResidual(qa, qb));
    }

    /// <summary>‖A − T‖_F/‖T‖_F, or ‖A‖_F when T = 0; +∞ on a shape mismatch.</summary>
    public static double RelativeDistance(Float256Matrix actual, Float256Matrix truth)
    {
        if (actual.Rows != truth.Rows || actual.Columns != truth.Columns)
            return double.PositiveInfinity;

        var normT = truth.FrobeniusNorm().ToDouble();
        var diff = (actual - truth).FrobeniusNorm().ToDouble();
        return normT == 0.0 ? diff : diff / normT;
    }

    /// <summary>exp(A) by scaling and squaring of the Taylor series, in quad-double.</summary>
    public static Float256Matrix Exp(Float256Matrix a)
    {
        var n = a.Rows;
        var norm = a.OneNorm();
        var s = norm > 0.5 ? (int)Math.Ceiling(Math.Log2(norm / 0.5)) : 0;
        var x = a.Map(v => Float256.ScaleB(v, -s));

        var sum = Identity(n);
        var term = Identity(n);
        for (var k = 1; k <= 120; k++)
        {
            var k1 = k;
            term = (term * x).Map(v => v / k1);
            sum += term;
            if (term.MaxAbs() <= 1e-62 * Math.Max(sum.MaxAbs(), 1e-300))
                break;
        }

        for (var i = 0; i < s; i++)
            sum *= sum;

        return sum;
    }

    /// <summary>
    /// Principal square root by the Denman–Beavers iteration. Throws when it does not converge (an eigenvalue on
    /// or near the closed negative real axis).
    /// </summary>
    public static Float256Matrix PrincipalSqrt(Float256Matrix a)
    {
        var y = a.Clone();
        var z = Identity(a.Rows);
        for (var it = 0; it < 120; it++)
        {
            var yInv = y.Inverse();
            var zInv = z.Inverse();
            var yNext = Float256.Half * (y + zInv);
            var zNext = Float256.Half * (z + yInv);
            var change = (yNext - y).FrobeniusNorm().ToDouble();
            y = yNext;
            z = zNext;

            if (!y.IsFinite())
                break;

            if (change <= 1e-60 * y.FrobeniusNorm().ToDouble())
                return y;
        }

        throw new InvalidOperationException("Denman–Beavers square root did not converge.");
    }

    /// <summary>
    /// Principal logarithm by inverse scaling and squaring: repeated principal square roots until ‖X − I‖_F ≤ 1/4,
    /// then the series log(I + E) = E − E²/2 + E³/3 − ⋯ to quad-double precision, then multiplication by 2^s.
    /// </summary>
    public static Float256Matrix PrincipalLog(Float256Matrix a)
    {
        var n = a.Rows;
        var identity = Identity(n);
        var x = a.Clone();
        var s = 0;
        while ((x - identity).FrobeniusNorm().ToDouble() > 0.25)
        {
            if (++s > 80)
                throw new InvalidOperationException("Too many square roots in the principal logarithm.");
            x = PrincipalSqrt(x);
        }

        var e = x - identity;
        var sum = new Float256Matrix(n, n);
        var power = e.Clone();
        for (var k = 1; k <= 800; k++)
        {
            var kk = k;
            var term = power.Map(v => v / kk);
            sum = k % 2 == 1 ? sum + term : sum - term;
            if (term.MaxAbs() <= 1e-62 * Math.Max(sum.MaxAbs(), 1e-300))
                break;
            power *= e;
        }

        return sum.Map(v => Float256.ScaleB(v, s));
    }

    public override string ToString() => $"{Rows}×{Columns} ‖·‖_F={Norm:G6}";
}
