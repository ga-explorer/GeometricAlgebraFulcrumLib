// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

using System.Numerics;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations;

// =====================================================================================================================
// Shared accuracy harness for the quadratic-space evaluators (Spaces, Subspaces, Bivectors, Similitudes).
//
// Every representation (Witt, Sylvester, Canonical) is a contestant scored against an independent ground truth, the
// oracle, which evaluates the defining formula of each operation in double-double arithmetic (about 32 significant
// digits). The oracle's own error is about κ·1e-32, sixteen orders of magnitude below the double-precision errors being
// measured, so it ranks the contestants without favouring any of them. Coordinate changes between frames are applied in
// double-double with the exact Hadamard entries ±1/√2, so a transport adds no measurable error either.
//
// For each trial and operation the harness records, per contestant:
//   - the algorithmic error: the contestant's output against the truth for the input the contestant actually received
//     (rounded once into its own coordinates);
//   - the end-to-end error: against the truth for the exact problem (defined in the trial's home frame);
//   - the transport floor: the distance between those two truths, i.e. the cost of storing the problem in that frame;
//   - the condition number κ of the operation at that input, estimated by perturbing the input in the oracle;
//   - the κ-normalised error alg/(κ·eps), about 1 for a backward-stable algorithm.
// Decisions are scored against the oracle's decision; a decision whose decisive quantity lies within κ·eps of its
// threshold is reported as ambiguous instead of wrong. Throw/return behaviour is a decision against the oracle's
// domain. Non-unique results (eigenspace splits, bases) are compared through invariants only.
// =====================================================================================================================

/// <summary>Complex double-double kernels used by the eigen oracle: products, powers, rank/nullspace, trace of inverse.</summary>
public static class ComplexDDAlgebra
{
    /// <summary>A − shift·I as a complex matrix.</summary>
    public static Float128Complex[,] Shifted(Float128Matrix a, Float128Complex shift)
    {
        var n = a.Rows;
        var result = new Float128Complex[n, n];
        for (var i = 0; i < n; i++)
        for (var j = 0; j < n; j++)
            result[i, j] = i == j ? (Float128Complex)a[i, j] - shift : (Float128Complex)a[i, j];
        return result;
    }

    public static Float128Complex[,] Multiply(Float128Complex[,] a, Float128Complex[,] b)
    {
        var n = a.GetLength(0);
        var m = b.GetLength(1);
        var inner = a.GetLength(1);
        var result = new Float128Complex[n, m];
        for (var i = 0; i < n; i++)
        for (var j = 0; j < m; j++)
        {
            var s = Float128Complex.Zero;
            for (var k = 0; k < inner; k++)
                s += a[i, k] * b[k, j];
            result[i, j] = s;
        }

        return result;
    }

    public static Float128Complex[,] Power(Float128Complex[,] a, int m)
    {
        var result = a;
        for (var k = 1; k < m; k++)
            result = Multiply(result, a);
        return result;
    }

    private static double FrobeniusNorm(Float128Complex[,] a)
    {
        var s = Float128.Zero;
        foreach (var z in a)
            s += z.AbsSquared();
        return Float128.Sqrt(s).ToDouble();
    }

    /// <summary>
    /// Rank and nullspace by Gaussian elimination with complete pivoting. Pivots above 1e-20 of ‖A‖_F are kept. The
    /// decision is reported as ambiguous when a pivot falls between 1e-26 and 1e-12 of ‖A‖_F, where neither a zero nor
    /// a nonzero is resolved by double-double arithmetic for the matrices the oracles build.
    /// </summary>
    public static (int Rank, List<Float128Complex[]> Nullspace, bool Ambiguous) RankAndNullspace(Float128Complex[,] matrix)
    {
        const double keep = 1e-20, ambiguousLow = 1e-26, ambiguousHigh = 1e-12;

        var n = matrix.GetLength(0);
        var m = matrix.GetLength(1);
        var a = (Float128Complex[,])matrix.Clone();
        var columns = Enumerable.Range(0, m).ToArray();
        var scale = FrobeniusNorm(a);
        var rank = 0;
        var ambiguous = false;

        if (scale > 0.0)
        {
            for (var k = 0; k < Math.Min(n, m); k++)
            {
                var (pi, pj, best) = (k, k, -1.0);
                for (var i = k; i < n; i++)
                for (var j = k; j < m; j++)
                {
                    var v = a[i, j].AbsSquared().ToDouble();
                    if (v > best)
                        (pi, pj, best) = (i, j, v);
                }

                var relative = Math.Sqrt(Math.Max(best, 0.0)) / scale;
                if (relative > ambiguousLow && relative < ambiguousHigh)
                    ambiguous = true;

                if (!(relative > keep))
                    break;

                if (pi != k)
                    for (var j = 0; j < m; j++)
                        (a[k, j], a[pi, j]) = (a[pi, j], a[k, j]);

                if (pj != k)
                {
                    for (var i = 0; i < n; i++)
                        (a[i, k], a[i, pj]) = (a[i, pj], a[i, k]);
                    (columns[k], columns[pj]) = (columns[pj], columns[k]);
                }

                for (var i = k + 1; i < n; i++)
                {
                    var f = a[i, k] / a[k, k];
                    if (f.IsZero) continue;

                    for (var j = k; j < m; j++)
                        a[i, j] -= f * a[k, j];
                }

                rank++;
            }
        }

        // Nullspace: one vector per free (permuted) column, by back substitution through the leading r×r block.
        var nullspace = new List<Float128Complex[]>(m - rank);
        for (var f = rank; f < m; f++)
        {
            var x = new Float128Complex[m];
            for (var j = 0; j < m; j++)
                x[j] = Float128Complex.Zero;
            x[f] = Float128.One;

            for (var i = rank - 1; i >= 0; i--)
            {
                var s = a[i, f];
                for (var j = i + 1; j < rank; j++)
                    s += a[i, j] * x[j];
                x[i] = -(s / a[i, i]);
            }

            var v = new Float128Complex[m];
            for (var j = 0; j < m; j++)
                v[columns[j]] = x[j];
            nullspace.Add(v);
        }

        return (rank, nullspace, ambiguous);
    }

    /// <summary>tr(A⁻¹) by LU with partial pivoting; Singular when a pivot is exactly zero.</summary>
    public static (bool Singular, Float128Complex Trace) TraceOfInverse(Float128Complex[,] matrix)
    {
        var n = matrix.GetLength(0);
        var a = (Float128Complex[,])matrix.Clone();
        var perm = Enumerable.Range(0, n).ToArray();

        for (var k = 0; k < n; k++)
        {
            var p = k;
            var best = a[k, k].AbsSquared().ToDouble();
            for (var i = k + 1; i < n; i++)
            {
                var v = a[i, k].AbsSquared().ToDouble();
                if (v > best)
                {
                    best = v;
                    p = i;
                }
            }

            if (a[p, k].IsZero)
                return (true, Float128Complex.Zero);

            if (p != k)
            {
                for (var j = 0; j < n; j++)
                    (a[k, j], a[p, j]) = (a[p, j], a[k, j]);
                (perm[k], perm[p]) = (perm[p], perm[k]);
            }

            for (var i = k + 1; i < n; i++)
            {
                var l = a[i, k] / a[k, k];
                a[i, k] = l;
                for (var j = k + 1; j < n; j++)
                    a[i, j] -= l * a[k, j];
            }
        }

        var trace = Float128Complex.Zero;
        var y = new Float128Complex[n];
        for (var c = 0; c < n; c++)
        {
            // P·A = L·U, so A⁻¹·e_c solves L·U·x = P·e_c.
            for (var i = 0; i < n; i++)
            {
                var s = perm[i] == c ? (Float128Complex)Float128.One : Float128Complex.Zero;
                for (var j = 0; j < i; j++)
                    s -= a[i, j] * y[j];
                y[i] = s;
            }

            for (var i = n - 1; i >= 0; i--)
            {
                var s = y[i];
                for (var j = i + 1; j < n; j++)
                    s -= a[i, j] * y[j];
                y[i] = s / a[i, i];
            }

            trace += y[c];
        }

        return (false, trace);
    }
}


/// <summary>
/// One eigenvalue of a real matrix with its multiplicities and real bases of its standard and generalised eigenspaces
/// (for a complex pair λ, λ̄ the real invariant subspace, of dimension 2g and 2a). Ambiguous marks a structure that
/// double-double arithmetic does not resolve (an unexplained cluster, a near-real pair, a rank gap in the window).
/// </summary>
public sealed record EigenTruth(
    Float128Complex Lambda,
    bool IsReal,
    int Algebraic,
    int Geometric,
    Float128Matrix Standard,
    Float128Matrix Generalized,
    bool Ambiguous);


/// <summary>
/// Eigen oracle. The eigenvalues are seeded by MathNet's dense eigensolver (independent of the library under test),
/// clustered, and refined in double-double: a cluster at exactly ±1 (the generic multiple eigenvalue of an isometry,
/// from the fixed subspace of a reflection chain and from odd improper parts) is snapped and verified by rank; simple
/// eigenvalues are refined by Newton's method on det(A − zI), using p'/p = −tr((A − zI)⁻¹); other clusters use the
/// multiplicity-weighted Newton step and are marked ambiguous. Multiplicities and eigenspaces come from complete-pivot
/// rank and nullspace computations in double-double.
/// </summary>
public static class EigenOracle
{
    private const double ClusterTolerance = 1e-5;
    private const double RealTolerance = 1e-6;

    public static List<EigenTruth> Analyze(Float128Matrix a)
    {
        var n = a.Rows;
        var result = new List<EigenTruth>();
        if (n == 0)
            return result;

        var seeds = a.ToReal().Evd().EigenValues.ToArray();
        var clusters = new List<List<Complex>>();
        foreach (var z in seeds.OrderBy(z => z.Real).ThenBy(z => z.Imaginary))
        {
            var cluster = clusters.FirstOrDefault(c =>
                Complex.Abs(Mean(c) - z) <= ClusterTolerance * Math.Max(1.0, Complex.Abs(z)));
            if (cluster is null)
                clusters.Add([z]);
            else
                cluster.Add(z);
        }

        foreach (var cluster in clusters)
        {
            var c = Mean(cluster);
            var m = cluster.Count;
            var scale = Math.Max(1.0, Complex.Abs(c));

            // Conjugate clusters are represented by the member with positive imaginary part.
            if (c.Imaginary < -RealTolerance * scale)
                continue;

            var isReal = Math.Abs(c.Imaginary) <= RealTolerance * scale;
            var ambiguous = false;
            Float128Complex lambda;

            if (isReal)
            {
                var snapped = false;
                lambda = (Float128)c.Real;
                foreach (var candidate in new[] { 1.0, -1.0 })
                {
                    if (Math.Abs(c.Real - candidate) > RealTolerance) continue;

                    var (rank, _, _) = ComplexDDAlgebra.RankAndNullspace(
                        ComplexDDAlgebra.Power(ComplexDDAlgebra.Shifted(a, (Float128)candidate), m));
                    if (n - rank >= 1)
                    {
                        lambda = (Float128)candidate;
                        snapped = true;
                    }
                }

                // An unsnapped real cluster of size > 1 is a collision the refinement cannot resolve.
                if (!snapped)
                {
                    lambda = Refine(a, (Float128)c.Real, m, real: true);
                    ambiguous = m > 1;
                }
            }
            else
            {
                lambda = Refine(a, Float128Complex.FromComplex(c), m, real: false);
                ambiguous = m > 1;
                if (!(lambda.Im.High > 0.0))
                {
                    ambiguous = true;
                    lambda = new Float128Complex(lambda.Re, Float128.Abs(lambda.Im));
                }
            }

            var shifted = ComplexDDAlgebra.Shifted(a, lambda);
            var (rank1, null1, ambiguous1) = ComplexDDAlgebra.RankAndNullspace(shifted);
            var (rankM, nullM, ambiguousM) = ComplexDDAlgebra.RankAndNullspace(ComplexDDAlgebra.Power(shifted, m));
            var geometric = n - rank1;
            var algebraic = n - rankM;
            if (algebraic != m || geometric < 1)
                ambiguous = true;

            var standard = RealBasis(null1, isReal, n);
            var generalized = RealBasis(nullM, isReal, n);
            if (standard.Columns != (isReal ? geometric : 2 * geometric) ||
                generalized.Columns != (isReal ? algebraic : 2 * algebraic))
                ambiguous = true;

            result.Add(new EigenTruth(lambda, isReal, algebraic, geometric, standard, generalized,
                ambiguous || ambiguous1 || ambiguousM));
        }

        return result;
    }

    private static Complex Mean(List<Complex> values)
    {
        var sum = Complex.Zero;
        foreach (var v in values)
            sum += v;
        return sum / values.Count;
    }

    /// <summary>Newton on det(A − zI) with multiplicity m: z ← z + m/tr((A − zI)⁻¹).</summary>
    public static Float128Complex Refine(Float128Matrix a, Float128Complex z0, int multiplicity, bool real)
    {
        var z = z0;
        for (var it = 0; it < 60; it++)
        {
            var (singular, trace) = ComplexDDAlgebra.TraceOfInverse(ComplexDDAlgebra.Shifted(a, z));
            if (singular || trace.IsZero)
                break;

            var step = new Float128Complex(multiplicity, 0.0) / trace;
            if (real)
                step = new Float128Complex(step.Re, Float128.Zero);

            z += step;
            if (!z.Re.IsFinite() || !z.Im.IsFinite())
                return z0;

            if (step.AbsDouble() <= 1e-31 * Math.Max(1.0, z.AbsDouble()))
                break;
        }

        return z;
    }

    /// <summary>Real basis of the span of complex vectors (their real parts, and imaginary parts for a complex pair).</summary>
    private static Float128Matrix RealBasis(List<Float128Complex[]> vectors, bool isReal, int n)
    {
        var columns = new Float128Matrix(n, vectors.Count * (isReal ? 1 : 2));
        var c = 0;
        foreach (var v in vectors)
        {
            for (var i = 0; i < n; i++)
                columns[i, c] = v[i].Re;
            c++;

            if (isReal) continue;

            for (var i = 0; i < n; i++)
                columns[i, c] = v[i].Im;
            c++;
        }

        return columns.Orthonormalize();
    }
}


// ---------------------------------------------------------------------------------------------------------------------
// Oracle values and their comparators
// ---------------------------------------------------------------------------------------------------------------------

/// <summary>
/// Result of comparing an actual output with a truth. Error is the measured deviation (relative unless the kind says
/// otherwise). Structural names a mismatch that is not a rounding difference (a dimension, a count, a missing or
/// spurious element, a wrong decision). Ambiguous marks a structural mismatch that only concerns parts of the truth
/// the oracle itself could not resolve.
/// </summary>
public readonly record struct Score(double Error, string? Structural = null, bool Ambiguous = false);

/// <summary>Shared double-double kernels used by several evaluators.</summary>
public static class OracleKernels
{
    /// <summary>The row subsets of size k of {0, …, n − 1}, as bit masks in ascending order.</summary>
    public static List<ulong> Subsets(int n, int k)
    {
        var result = new List<ulong>();
        for (ulong mask = 0; mask < 1UL << n; mask++)
            if (System.Numerics.BitOperations.PopCount(mask) == k)
                result.Add(mask);
        return result;
    }

    private static int[] Indices(ulong mask)
    {
        var list = new List<int>();
        for (var i = 0; mask != 0; i++, mask >>= 1)
            if ((mask & 1) != 0) list.Add(i);
        return list.ToArray();
    }

    /// <summary>det of the submatrix of a with the given rows and columns.</summary>
    public static Float128 Minor(Float128Matrix a, int[] rows, int[] columns)
    {
        var k = rows.Length;
        if (k == 0) return Float128.One;

        var sub = new Float128Matrix(k, k);
        for (var j = 0; j < k; j++)
        for (var i = 0; i < k; i++)
            sub[i, j] = a[rows[i], columns[j]];
        return sub.Determinant();
    }

    /// <summary>
    /// Plücker coordinates w·det(B[rows, :]) of the blade w·b₀∧…∧b_{k−1}, over all row subsets of size k in ascending
    /// mask order. A grade-0 blade has the single coordinate w.
    /// </summary>
    public static Float128[] PluckerCoordinates(Float128Matrix basis, Float128 weight)
    {
        var n = basis.Rows;
        var k = basis.Columns;
        var columns = Enumerable.Range(0, k).ToArray();
        return Subsets(n, k).Select(mask => weight * Minor(basis, Indices(mask), columns)).ToArray();
    }

    /// <summary>The k-th compound matrix of t: entry (I, J) = det t[I, J], over the subsets in ascending mask order.</summary>
    public static Float128Matrix Compound(Float128Matrix t, int k)
    {
        var subsets = Subsets(t.Rows, k).Select(Indices).ToList();
        var result = new Float128Matrix(subsets.Count, subsets.Count);
        for (var j = 0; j < subsets.Count; j++)
        for (var i = 0; i < subsets.Count; i++)
            result[i, j] = Minor(t, subsets[i], subsets[j]);
        return result;
    }

    /// <summary>The row indices of a subset mask.</summary>
    public static int[] MaskIndices(ulong mask) => Indices(mask);
}

/// <summary>A value produced by the oracle (truth) or converted from a contestant's output (actual).</summary>
public abstract class OracleValue
{
    /// <summary>The truth lies so close to the boundary of the operation's domain that throwing is also acceptable.</summary>
    public bool DomainAmbiguous { get; init; }

    /// <summary>Compares an actual value with this truth.</summary>
    public abstract Score Compare(OracleValue actual);

    /// <summary>Distance between this truth and a truth of a perturbed input, in the units of Compare; NaN when not defined.</summary>
    public virtual double Distance(OracleValue perturbedTruth) => Compare(perturbedTruth).Error;

    public virtual string Describe() => GetType().Name;

    protected static Score TypeMismatch(OracleValue actual) => new(double.PositiveInfinity, $"unexpected output type {actual.GetType().Name}");
}

/// <summary>The operation is undefined for this input: the contestant must throw.</summary>
public sealed class UndefinedValue(string reason, bool ambiguous = false) : OracleValue
{
    public string Reason { get; } = reason;

    public bool Ambiguous { get; } = ambiguous;

    public override Score Compare(OracleValue actual) => new(double.PositiveInfinity, "returned where the oracle has no result");

    public override double Distance(OracleValue perturbedTruth) => double.NaN;

    public override string Describe() => $"undefined ({Reason}){(Ambiguous ? ", near the domain boundary" : "")}";
}

/// <summary>
/// A matrix or vector (n×1) result, compared normwise: ‖A − T‖_F/‖T‖_F, or ‖A − T‖_F/NaturalScale when a natural
/// scale is given (for results that can be much smaller than their inputs, such as Gram matrices of an indefinite
/// metric, whose rounding is proportional to the inputs, not to the result).
/// </summary>
public sealed class MatrixValue(Float128Matrix matrix, double naturalScale = double.NaN) : OracleValue
{
    public Float128Matrix Matrix { get; } = matrix;

    public double NaturalScale { get; } = naturalScale;

    public override Score Compare(OracleValue actual)
    {
        if (actual is not MatrixValue a) return TypeMismatch(actual);
        if (a.Matrix.Rows != Matrix.Rows || a.Matrix.Columns != Matrix.Columns)
            return new Score(double.PositiveInfinity, $"shape {a.Matrix.Rows}×{a.Matrix.Columns}, expected {Matrix.Rows}×{Matrix.Columns}");
        if (!a.Matrix.IsFinite())
            return new Score(double.PositiveInfinity, "non-finite result");

        return double.IsNaN(NaturalScale) || !(NaturalScale > 0.0)
            ? new Score(Float128Matrix.RelativeDistance(a.Matrix, Matrix))
            : new Score((a.Matrix - Matrix).Norm / NaturalScale);
    }

    public override string Describe() => $"matrix {Matrix}";
}

/// <summary>A scalar result, compared as |a − t|/NaturalScale (the size of the inputs that produce it), or |a − t|/|t|.</summary>
public sealed class ScalarValue(Float128 value, double naturalScale = double.NaN) : OracleValue
{
    public Float128 Value { get; } = value;

    public double NaturalScale { get; } = naturalScale;

    public override Score Compare(OracleValue actual)
    {
        if (actual is not ScalarValue a) return TypeMismatch(actual);
        if (!a.Value.IsFinite())
            return Value.IsFinite() ? new Score(double.PositiveInfinity, "non-finite result") : new Score(0.0);

        var difference = Float128.Abs(a.Value - Value).ToDouble();
        var scale = double.IsNaN(NaturalScale) || !(NaturalScale > 0.0) ? Math.Abs(Value.ToDouble()) : NaturalScale;
        return new Score(scale > 0.0 ? difference / scale : difference);
    }

    public override string Describe() => $"scalar {Value}";
}

/// <summary>A text result (for consensus operations, which have no oracle).</summary>
public sealed class TextValue(string text) : OracleValue
{
    public string Text { get; } = text;

    public override Score Compare(OracleValue actual)
        => actual is TextValue t && t.Text == Text ? new Score(0.0) : new Score(1.0, "different text");

    public override string Describe() => $"text \"{(Text.Length > 60 ? Text[..60] + "…" : Text)}\"";
}

/// <summary>
/// A truth scored by a residual of the actual result against the problem (fit residuals, isometry defects, defining
/// properties of random draws). The residual has no perturbation-based conditioning estimate; Kappa supplies the
/// condition number of the problem instead (1 for a backward error, cond(A) for a fit through an ill-conditioned frame).
/// </summary>
public sealed class ResidualValue(Func<OracleValue, Score> residual, string description, double kappa = 1.0) : OracleValue
{
    /// <summary>The condition number the residual is normalised by (at least 1).</summary>
    public double Kappa { get; } = double.IsFinite(kappa) && kappa > 1.0 ? kappa : 1.0;

    public override Score Compare(OracleValue actual) => residual(actual);

    public override double Distance(OracleValue perturbedTruth) => double.NaN;

    public override string Describe() => Kappa > 1.0 ? $"{description} (κ = {Kappa:G3})" : description;
}

/// <summary>
/// A blade (weighted subspace) compared through its Plücker coordinates w·det(B[rows, :]) over all row subsets of
/// its grade, in ascending mask order. The coordinates do not depend on the basis chosen for the span, so they compare
/// the weight, the orientation and the span at once. Unoriented compares up to sign.
/// </summary>
public sealed class BladeValue : OracleValue
{
    public BladeValue(int dimensions, int grade, Float128[] plucker, bool unoriented = false)
    {
        Dimensions = dimensions;
        Grade = grade;
        Plucker = plucker;
        Unoriented = unoriented;
    }

    public int Dimensions { get; }

    public int Grade { get; }

    public Float128[] Plucker { get; }

    public bool Unoriented { get; }

    public static BladeValue FromBasis(Float128Matrix basis, Float128 weight, bool unoriented = false)
        => new(basis.Rows, basis.Columns, OracleKernels.PluckerCoordinates(basis, weight), unoriented);

    public override Score Compare(OracleValue actual)
    {
        if (actual is not BladeValue a) return TypeMismatch(actual);
        if (a.Grade != Grade)
            return new Score(double.PositiveInfinity, $"grade {a.Grade}, expected {Grade}");

        var truthNorm = 0.0;
        var plus = Float128.Zero;
        var minus = Float128.Zero;
        for (var i = 0; i < Plucker.Length; i++)
        {
            truthNorm += Plucker[i].ToDouble() * Plucker[i].ToDouble();
            var d1 = a.Plucker[i] - Plucker[i];
            var d2 = a.Plucker[i] + Plucker[i];
            plus += d1 * d1;
            minus += d2 * d2;
        }

        var difference = Math.Sqrt(Unoriented ? Math.Min(plus.ToDouble(), minus.ToDouble()) : plus.ToDouble());
        if (!double.IsFinite(difference))
            return new Score(double.PositiveInfinity, "non-finite blade");

        truthNorm = Math.Sqrt(truthNorm);
        return new Score(truthNorm > 0.0 ? difference / truthNorm : difference);
    }

    public override string Describe() => $"blade of grade {Grade}";
}

/// <summary>A list of blades compared as a multiset: each actual blade must match a distinct truth blade.</summary>
public sealed class BladeListValue(IReadOnlyList<BladeValue> items) : OracleValue
{
    public IReadOnlyList<BladeValue> Items { get; } = items;

    public override Score Compare(OracleValue actual)
    {
        if (actual is not BladeListValue a) return TypeMismatch(actual);
        if (a.Items.Count != Items.Count)
            return new Score(double.PositiveInfinity, $"{a.Items.Count} blades, expected {Items.Count}");

        var used = new bool[Items.Count];
        var error = 0.0;
        foreach (var blade in a.Items)
        {
            var (best, bestError) = (-1, double.PositiveInfinity);
            for (var t = 0; t < Items.Count; t++)
            {
                if (used[t]) continue;
                var e = Items[t].Compare(blade).Error;
                if (e < bestError)
                    (best, bestError) = (t, e);
            }

            if (best < 0 || !double.IsFinite(bestError))
                return new Score(double.PositiveInfinity, "a blade has no counterpart");

            used[best] = true;
            error = Math.Max(error, bestError);
        }

        return new Score(error);
    }
}

/// <summary>A similitude given by its normals and scale. The normals are compared as stored vectors, not as directions.</summary>
public sealed class SimilitudeValue(Float128Matrix normals, Float128 scale) : OracleValue
{
    public Float128Matrix Normals { get; } = normals;

    public Float128 Scale { get; } = scale;

    public override Score Compare(OracleValue actual)
    {
        if (actual is not SimilitudeValue a) return TypeMismatch(actual);
        if (a.Normals.Columns != Normals.Columns || a.Normals.Rows != Normals.Rows)
            return new Score(double.PositiveInfinity, $"{a.Normals.Columns} reflections, expected {Normals.Columns}");

        var scaleError = Scale.IsZero()
            ? Math.Abs(a.Scale.ToDouble())
            : Float128.Abs((a.Scale - Scale) / Scale).ToDouble();
        var normalsError = Normals.Columns == 0 ? 0.0 : Float128Matrix.RelativeDistance(a.Normals, Normals);
        return new Score(Math.Max(scaleError, normalsError));
    }

    public override string Describe() => $"similitude k={Normals.Columns} s={Scale}";
}

/// <summary>A subspace compared by its span (weight and orientation are not part of this comparison).</summary>
public sealed class SpanValue : OracleValue
{
    public SpanValue(Float128Matrix basis, bool isZeroBlade)
    {
        Basis = basis.Orthonormalize();
        IsZeroBlade = isZeroBlade;
    }

    public Float128Matrix Basis { get; }

    public bool IsZeroBlade { get; }

    public override Score Compare(OracleValue actual)
    {
        if (actual is not SpanValue a) return TypeMismatch(actual);
        if (a.IsZeroBlade != IsZeroBlade)
            return new Score(double.PositiveInfinity, IsZeroBlade ? "expected the zero blade" : "unexpected zero blade");
        if (IsZeroBlade)
            return new Score(0.0);
        if (a.Basis.Columns != Basis.Columns)
            return new Score(double.PositiveInfinity, $"grade {a.Basis.Columns}, expected {Basis.Columns}");
        return new Score(Float128Matrix.SpanDistance(a.Basis, Basis));
    }

    public override string Describe() => IsZeroBlade ? "zero blade" : $"span of grade {Basis.Columns}";
}

/// <summary>An ordered list of spans (for example the reflection hyperplanes of every normal).</summary>
public sealed class SpanListValue(IReadOnlyList<SpanValue> items) : OracleValue
{
    public IReadOnlyList<SpanValue> Items { get; } = items;

    public override Score Compare(OracleValue actual)
    {
        if (actual is not SpanListValue a) return TypeMismatch(actual);
        if (a.Items.Count != Items.Count)
            return new Score(double.PositiveInfinity, $"{a.Items.Count} items, expected {Items.Count}");

        var error = 0.0;
        for (var i = 0; i < Items.Count; i++)
        {
            var s = Items[i].Compare(a.Items[i]);
            if (s.Structural is not null)
                return s with { Structural = $"item {i}: {s.Structural}" };
            error = Math.Max(error, s.Error);
        }

        return new Score(error);
    }
}

/// <summary>
/// A decision. Quantity and Threshold describe the decisive comparison in the oracle; the harness reports a wrong
/// decision as ambiguous when the quantity lies within the κ·eps band of the threshold, or when Ambiguous is set.
/// </summary>
public sealed class DecisionValue(bool value, double quantity, double threshold, bool ambiguous = false) : OracleValue
{
    public bool Value { get; } = value;

    public double Quantity { get; } = quantity;

    public double Threshold { get; } = threshold;

    public bool Ambiguous { get; } = ambiguous;

    public static DecisionValue Actual(bool value) => new(value, double.NaN, double.NaN);

    public override Score Compare(OracleValue actual)
    {
        if (actual is not DecisionValue a) return TypeMismatch(actual);
        return a.Value == Value ? new Score(0.0) : new Score(1.0, $"decided {a.Value}, oracle {Value}");
    }

    /// <summary>Relative change of the decisive quantity, used for its condition number.</summary>
    public override double Distance(OracleValue perturbedTruth)
    {
        if (perturbedTruth is not DecisionValue p || !double.IsFinite(Quantity) || !double.IsFinite(p.Quantity))
            return double.NaN;

        return Math.Abs(p.Quantity - Quantity) / Math.Max(Math.Max(Math.Abs(Quantity), Math.Abs(Threshold)), 1e-300);
    }

    public override string Describe() => $"{Value} (quantity {Quantity:G6} vs threshold {Threshold:G6}{(Ambiguous ? ", ambiguous" : "")})";
}

/// <summary>Index-defined data compared bit for bit; the error is the number of mismatching entries.</summary>
public sealed class StorageValue(double[] data) : OracleValue
{
    public double[] Data { get; } = data;

    public override Score Compare(OracleValue actual)
    {
        if (actual is not StorageValue a) return TypeMismatch(actual);
        if (a.Data.Length != Data.Length)
            return new Score(double.PositiveInfinity, $"{a.Data.Length} entries, expected {Data.Length}");

        var mismatches = 0;
        for (var i = 0; i < Data.Length; i++)
            if (BitConverter.DoubleToInt64Bits(a.Data[i]) != BitConverter.DoubleToInt64Bits(Data[i]))
                mismatches++;

        return new Score(mismatches);
    }

    public override double Distance(OracleValue perturbedTruth) => double.NaN;
}

/// <summary>An eigenvalue with a real basis of its (standard or generalised) eigenspace.</summary>
public sealed record EigenEntry(Float128Complex Lambda, Float128Matrix Basis, bool Ambiguous);

/// <summary>
/// Eigenvalues with eigenspaces. Each actual entry is matched with the truth eigenvalue nearest to it or to its
/// conjugate (so both key conventions for complex pairs are accepted); its eigenvalue error and the span distance of its
/// eigenspace are measured. Spurious, missing or wrongly-sized eigenspaces are structural.
/// </summary>
public sealed class EigenSetValue(IReadOnlyList<EigenEntry> entries) : OracleValue
{
    public const double MatchTolerance = 1e-6;

    public IReadOnlyList<EigenEntry> Entries { get; } = entries;

    public static double EigenvalueDistance(Float128Complex actual, Float128Complex truth)
    {
        var d1 = (actual - truth).AbsDouble();
        var d2 = (actual - truth.Conjugate()).AbsDouble();
        return Math.Min(d1, d2) / Math.Max(1.0, truth.AbsDouble());
    }

    public int Match(Float128Complex lambda, out double distance)
    {
        var best = -1;
        distance = double.PositiveInfinity;
        for (var t = 0; t < Entries.Count; t++)
        {
            var d = EigenvalueDistance(lambda, Entries[t].Lambda);
            if (d < distance)
            {
                distance = d;
                best = t;
            }
        }

        return distance <= MatchTolerance ? best : -1;
    }

    public override Score Compare(OracleValue actual)
    {
        if (actual is not EigenSetValue a) return TypeMismatch(actual);

        var error = 0.0;
        string? hard = null, soft = null;
        var matched = new bool[Entries.Count];

        foreach (var entry in a.Entries)
        {
            var t = Match(entry.Lambda, out var d);
            if (t < 0)
            {
                hard ??= $"spurious eigenvalue {entry.Lambda}";
                continue;
            }

            matched[t] = true;
            error = Math.Max(error, d);
            var truth = Entries[t];

            if (entry.Basis.Orthonormalize().Columns != truth.Basis.Columns)
            {
                var message = $"eigenspace of {truth.Lambda} has dimension {entry.Basis.Columns}, expected {truth.Basis.Columns}";
                if (truth.Ambiguous) soft ??= message; else hard ??= message;
                continue;
            }

            error = Math.Max(error, Float128Matrix.SpanDistance(entry.Basis, truth.Basis));
        }

        for (var t = 0; t < Entries.Count; t++)
        {
            if (matched[t]) continue;

            var message = $"missing eigenvalue {Entries[t].Lambda}";
            if (Entries[t].Ambiguous) soft ??= message; else hard ??= message;
        }

        return new Score(error, hard ?? soft, hard is null && soft is not null);
    }
}

/// <summary>An actual list of subspaces (lines or planes) returned by a contestant, as bases.</summary>
public sealed class SubspaceListValue(IReadOnlyList<Float128Matrix> bases) : OracleValue
{
    public IReadOnlyList<Float128Matrix> Bases { get; } = bases;

    public override Score Compare(OracleValue actual) => throw new NotSupportedException("An actual list is not a truth.");
}

/// <summary>
/// Truth for a list of invariant subspaces of fixed grade (lines of real eigenspaces, planes of complex pairs) whose
/// split of a multiple eigenspace is a choice of the implementation. Compared by count, by the containment of each
/// element in one truth eigenspace, and by the span of the union.
/// </summary>
public sealed class InvariantListValue(EigenSetValue source, IReadOnlyList<Float128Matrix> spaces, int grade, int expectedCount, bool anyAmbiguous)
    : OracleValue
{
    public EigenSetValue Source { get; } = source;

    public override Score Compare(OracleValue actual)
    {
        if (actual is not SubspaceListValue a) return TypeMismatch(actual);

        if (a.Bases.Count != expectedCount)
            return new Score(double.PositiveInfinity, $"{a.Bases.Count} subspaces, expected {expectedCount}", anyAmbiguous);

        if (expectedCount == 0)
            return new Score(0.0);

        var error = 0.0;
        Float128Matrix? union = null;
        foreach (var basis in a.Bases)
        {
            var q = basis.Orthonormalize();
            if (q.Columns != grade)
                return new Score(double.PositiveInfinity, $"element of grade {q.Columns}, expected {grade}", anyAmbiguous);

            var containment = spaces.Count == 0 ? 1.0 : spaces.Min(s => Float128Matrix.ContainmentResidual(s, q));
            error = Math.Max(error, containment);
            union = union is null ? q : union.Append(q);
        }

        var truthUnion = spaces.Aggregate((Float128Matrix?)null, (acc, s) => acc is null ? s : acc.Append(s));
        var unionDistance = truthUnion is null ? 1.0 : Float128Matrix.SpanDistance(union!, truthUnion);
        if (double.IsPositiveInfinity(unionDistance))
            return new Score(double.PositiveInfinity, "the union spans a space of the wrong dimension", anyAmbiguous);

        return new Score(Math.Max(error, unionDistance));
    }

    public override double Distance(OracleValue perturbedTruth)
        => perturbedTruth is InvariantListValue p ? Source.Compare(p.Source).Error : double.NaN;
}

/// <summary>An actual list of eigenpairs (λ, v) returned by a contestant.</summary>
public sealed class EigenpairListValue(IReadOnlyList<(Float128Complex Lambda, Float128Matrix Vector)> pairs) : OracleValue
{
    public IReadOnlyList<(Float128Complex Lambda, Float128Matrix Vector)> Pairs { get; } = pairs;

    public override Score Compare(OracleValue actual) => throw new NotSupportedException("An actual list is not a truth.");
}

/// <summary>
/// Truth for a list of eigenpairs: real entries v with A·v = λ·v, and complex pairs stored as consecutive entries
/// (a + ib, vRe), (a − ib, vIm) with A·(vRe + i·vIm) = (a + ib)·(vRe + i·vIm). Each entry's eigenvalue is matched
/// against the truth and its eigen-equation residual is measured in double-double against the truth matrix.
/// </summary>
public sealed class EigenpairTruthValue(Float128Matrix matrix, EigenSetValue source, IReadOnlyList<EigenTruth> truths) : OracleValue
{
    public EigenSetValue Source { get; } = source;

    public override Score Compare(OracleValue actual)
    {
        if (actual is not EigenpairListValue a) return TypeMismatch(actual);

        var anyAmbiguous = truths.Any(t => t.Ambiguous);
        var expectedReal = truths.Where(t => t.IsReal).Sum(t => t.Geometric);
        var expectedComplex = truths.Where(t => !t.IsReal).Sum(t => 2 * t.Geometric);
        var realCount = a.Pairs.Count(p => p.Lambda.Im.IsZero());
        var complexCount = a.Pairs.Count - realCount;
        if (realCount != expectedReal || complexCount != expectedComplex)
            return new Score(double.PositiveInfinity,
                $"{realCount} real and {complexCount} complex entries, expected {expectedReal} and {expectedComplex}", anyAmbiguous);

        var normA = matrix.FrobeniusNorm().ToDouble();
        var error = 0.0;
        for (var i = 0; i < a.Pairs.Count; i++)
        {
            var (mu, v) = a.Pairs[i];
            var t = Source.Match(mu, out var d);
            if (t < 0)
                return new Score(double.PositiveInfinity, $"eigenvalue {mu} has no match", anyAmbiguous);

            error = Math.Max(error, d);
            var lambda = Source.Entries[t].Lambda;

            if (mu.Im.IsZero())
            {
                var r = matrix * v - lambda.Re * v;
                error = Math.Max(error, r.Norm / ((normA + lambda.AbsDouble()) * Math.Max(v.Norm, 1e-300)));
                continue;
            }

            if (mu.Im.Sign() < 0)
                continue;

            if (i + 1 >= a.Pairs.Count || EigenSetValue.EigenvalueDistance(a.Pairs[i + 1].Lambda, mu.Conjugate()) > EigenSetValue.MatchTolerance)
                return new Score(double.PositiveInfinity, $"complex eigenvalue {mu} is not followed by its conjugate", anyAmbiguous);

            // λ with positive imaginary part: A·(x + iy) = (a + ib)(x + iy) ⇔ A·x = a·x − b·y and A·y = b·x + a·y.
            var x = v;
            var y = a.Pairs[i + 1].Vector;
            var lam = lambda.Im.Sign() < 0 ? lambda.Conjugate() : lambda;
            var r1 = matrix * x - (lam.Re * x - lam.Im * y);
            var r2 = matrix * y - (lam.Im * x + lam.Re * y);
            var scale = (normA + lam.AbsDouble()) * Math.Max(Math.Sqrt(x.Norm * x.Norm + y.Norm * y.Norm), 1e-300);
            error = Math.Max(error, Math.Sqrt(r1.Norm * r1.Norm + r2.Norm * r2.Norm) / scale);
        }

        return new Score(error);
    }

    public override double Distance(OracleValue perturbedTruth)
        => perturbedTruth is EigenpairTruthValue p ? Source.Compare(p.Source).Error : double.NaN;
}

/// <summary>
/// Truth for a logarithm of a rotor R. When the principal logarithm exists (no eigenvalue on the closed negative real
/// axis) the actual result is compared with it (Target, in generator or coefficient form). Otherwise a real logarithm
/// may still exist but is not unique, and the actual result is scored by the exponential residual ‖exp(L) − R‖/‖R‖,
/// where L = actual·ToGenerator (ToGenerator = M for coefficient form, null for generator form).
/// </summary>
public sealed class LogarithmValue(Float128Matrix rotor, Float128Matrix? target, Float128Matrix? toGenerator) : OracleValue
{
    public Float128Matrix Rotor { get; } = rotor;

    public Float128Matrix? Target { get; } = target;

    public override Score Compare(OracleValue actual)
    {
        if (actual is not MatrixValue a) return TypeMismatch(actual);

        if (Target is not null)
            return new Score(Float128Matrix.RelativeDistance(a.Matrix, Target));

        var generator = toGenerator is null ? a.Matrix : a.Matrix * toGenerator;
        return new Score(Float128Matrix.RelativeDistance(Float128Matrix.Exp(generator), Rotor));
    }

    public override double Distance(OracleValue perturbedTruth)
        => perturbedTruth is LogarithmValue { Target: { } t } && Target is not null
            ? Float128Matrix.RelativeDistance(t, Target)
            : double.NaN;

    public override string Describe() => Target is null ? "logarithm (exponential residual)" : $"principal logarithm {Target}";
}


// ---------------------------------------------------------------------------------------------------------------------
// Frames, contestants and operation descriptors
// ---------------------------------------------------------------------------------------------------------------------

/// <summary>
/// A coordinate frame: its metric and the orthogonal map from its coordinates to the reference (Witt) coordinates,
/// both in double-double with exact entries.
/// </summary>
public sealed class OracleFrame
{
    public OracleFrame(string name, Float128Matrix metric, Float128Matrix toReference)
    {
        Name = name;
        Metric = metric;
        ToReference = toReference;
        FromReference = toReference.Transpose();
        MetricEntryScale = metric.MaxAbs();
    }

    public string Name { get; }

    public Float128Matrix Metric { get; }

    public Float128Matrix ToReference { get; }

    public Float128Matrix FromReference { get; }

    public double MetricEntryScale { get; }

    private Float128Matrix? _metricInverse;

    public Float128Matrix MetricInverse => _metricInverse ??= Metric.Inverse();

    /// <summary>The map from this frame's coordinates to the target frame's coordinates.</summary>
    public Float128Matrix TransportTo(OracleFrame target)
        => ReferenceEquals(this, target) ? Float128Matrix.Identity(Metric.Rows) : target.FromReference * ToReference;
}

/// <summary>One implementation under test: its name, its coordinate frame and its space object (dispatched dynamically).</summary>
public sealed class Contestant(string name, string shortName, OracleFrame frame, object space)
{
    public string Name { get; } = name;

    public string ShortName { get; } = shortName;

    public OracleFrame Frame { get; } = frame;

    public dynamic Space { get; } = space;
}

public enum OperationKind
{
    /// <summary>A geometric result, scored by κ-normalised error.</summary>
    Value,

    /// <summary>A boolean decision, scored as right, wrong or ambiguous.</summary>
    Decision,

    /// <summary>Index-defined or self-consistency data, scored by bit mismatches; no conditioning.</summary>
    Consistency,

    /// <summary>
    /// No oracle exists (for example a text rendering whose format is a convention): the contestants are scored by
    /// agreement with the majority of their outputs. A tie leaves every contestant ambiguous.
    /// </summary>
    Consensus
}

/// <summary>
/// One shared API operation: how to invoke it on a contestant (with the problem rounded into the contestant's frame),
/// and how the oracle computes its truth (from the double-double problem in a frame). The oracle returns null when the
/// operation does not apply to this trial, and an <see cref="UndefinedValue"/> when the contestant must throw.
/// </summary>
public sealed class Operation<TInput, TProblem>
{
    public required string Name { get; init; }

    public required string Group { get; init; }

    public required string[] Covers { get; init; }

    public OperationKind Kind { get; init; } = OperationKind.Value;

    /// <summary>
    /// For <see cref="OperationKind.Consensus"/>: true when every contestant must agree (frame-invariant data), false
    /// when only contestants that share a coordinate frame are compared (data that depends on the representation).
    /// </summary>
    public bool ConsensusAcrossFrames { get; init; }

    public required Func<Contestant, TInput, OracleValue> Invoke { get; init; }

    public required Func<TProblem, OracleValue?> Oracle { get; init; }
}

public enum Outcome
{
    Accurate,
    Ambiguous,
    WrongDecision,
    Structural,
    MissingThrow,
    UnexpectedThrow,
    CorrectThrow,
    OracleFailure
}

public readonly record struct TrialRecord(
    int Trial,
    int Stratum,
    int Home,
    Outcome Outcome,
    double Algorithmic,
    double EndToEnd,
    double Floor,
    double Kappa,
    double Normalized,
    string? Detail);


// ---------------------------------------------------------------------------------------------------------------------
// Evaluator base: trial loop, scoring, statistics, reporting, coverage and replay
// ---------------------------------------------------------------------------------------------------------------------