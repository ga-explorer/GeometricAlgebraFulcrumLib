using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations;

using RealMatrix = MathNet.Numerics.LinearAlgebra.Matrix<double>;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

// ReSharper disable InconsistentNaming

/// <summary>
/// A Sylvester space under test together with an independent description of its metric:
/// M = Q·diag(λ)·Qᵀ with Q orthogonal (columns = eigenvectors) and λ the exact intended eigenvalues.
/// Every reference quantity used by the Sylvester evaluators (metric, inverse, determinant, signature,
/// null / light-like directions, metric square-root factor) is derived from (Q, λ), not from the library.
/// </summary>
public sealed class SylvesterTestSpace
{
    public string Name { get; }

    public SylvesterQuadraticSpace Space { get; }

    /// <summary>Orthogonal eigenvector frame Q of the intended metric.</summary>
    public RealMatrix Frame { get; }

    /// <summary>Intended eigenvalues λ (exact zeros for the radical).</summary>
    public double[] Eigenvalues { get; }

    /// <summary>True if the space was built by SylvesterQuadraticSpace.Sylvester(M) (EVD path).</summary>
    public bool FromMatrix { get; }

    /// <summary>The intended metric matrix (exactly symmetric).</summary>
    public RealMatrix ReferenceMetric { get; }

    /// <summary>Moore–Penrose pseudo-inverse of the intended metric, Q·diag(1/λ or 0)·Qᵀ.</summary>
    public RealMatrix ReferenceMetricInverse { get; }

    public int Dimensions => Eigenvalues.Length;

    public int PositiveCount { get; }
    public int NegativeCount { get; }
    public int NullCount { get; }

    public IReadOnlyList<int> PositiveIndices { get; }
    public IReadOnlyList<int> NegativeIndices { get; }
    public IReadOnlyList<int> NullIndices { get; }

    /// <summary>‖M‖₂ = max |λ| (0 for the zero metric).</summary>
    public double MetricNorm { get; }

    /// <summary>min |λ| over the non-radical eigenvalues (0 if there are none).</summary>
    public double MinNonZeroEigenvalueMagnitude { get; }

    /// <summary>‖M‖₂ / min |λ≠0| (1 for the zero metric).</summary>
    public double MetricConditionNumber
        => MinNonZeroEigenvalueMagnitude > 0.0 ? MetricNorm / MinNonZeroEigenvalueMagnitude : 1.0;

    /// <summary>
    /// κ(T)² of the map to the base space T = √S·Qᵀ (S = |λ|, radical entries 1): max(S)/min(S).
    /// Round trips through T and T⁻¹ lose about this many digits.
    /// </summary>
    public double BaseMapConditionSquared { get; }


    public SylvesterTestSpace(string name, SylvesterQuadraticSpace space, RealMatrix frame, double[] eigenvalues, bool fromMatrix, RealMatrix? exactMetric = null)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(space);
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(eigenvalues);

        Name = name;
        Space = space;
        Frame = DenseMatrix.OfMatrix(frame);
        Eigenvalues = (double[])eigenvalues.Clone();
        FromMatrix = fromMatrix;

        var n = eigenvalues.Length;

        ReferenceMetric = exactMetric is not null
            ? DenseMatrix.OfMatrix(exactMetric)
            : SylvesterAccuracyTestSpaces.SymmetricCongruence(Frame, Eigenvalues);

        ReferenceMetricInverse = SylvesterAccuracyTestSpaces.SymmetricCongruence(
            Frame,
            Eigenvalues.Select(x => x == 0.0 ? 0.0 : 1.0 / x).ToArray()
        );

        var positive = new List<int>();
        var negative = new List<int>();
        var radical = new List<int>();
        for (var i = 0; i < n; i++)
        {
            if (Eigenvalues[i] > 0.0) positive.Add(i);
            else if (Eigenvalues[i] < 0.0) negative.Add(i);
            else radical.Add(i);
        }

        PositiveIndices = positive;
        NegativeIndices = negative;
        NullIndices = radical;
        PositiveCount = positive.Count;
        NegativeCount = negative.Count;
        NullCount = radical.Count;

        MetricNorm = Eigenvalues.Length == 0 ? 0.0 : Eigenvalues.Max(x => Math.Abs(x));
        MinNonZeroEigenvalueMagnitude = Eigenvalues.Where(x => x != 0.0).Select(x => Math.Abs(x)).DefaultIfEmpty(0.0).Min();

        var scalings = Eigenvalues.Select(x => x == 0.0 ? 1.0 : Math.Abs(x)).ToArray();
        BaseMapConditionSquared = scalings.Length == 0 ? 1.0 : scalings.Max() / scalings.Min();
    }


    public RealVector EigenVector(int index)
        => Frame.Column(index);

    /// <summary>
    /// F = Q·diag(1/√|λ|, or 1 on the radical): FᵀMF = diag(sign λ). Columns are a metric-pseudo-orthonormal
    /// frame (unit metric norms, mutually M-orthogonal).
    /// </summary>
    public RealMatrix PseudoOrthonormalFrame()
    {
        var n = Dimensions;
        var result = new DenseMatrix(n, n);
        for (var c = 0; c < n; c++)
        {
            var scale = Eigenvalues[c] == 0.0 ? 1.0 : 1.0 / Math.Sqrt(Math.Abs(Eigenvalues[c]));
            result.SetColumn(c, Frame.Column(c) * scale);
        }
        return result;
    }

    /// <summary>L = diag(√|λ|)·Qᵀ: LᵀL = |M| and, for a positive-definite metric, LᵀL = M.</summary>
    public RealMatrix MetricSquareRootFactor()
    {
        var n = Dimensions;
        var result = new DenseMatrix(n, n);
        for (var r = 0; r < n; r++)
        {
            var scale = Math.Sqrt(Math.Abs(Eigenvalues[r]));
            for (var c = 0; c < n; c++)
                result[r, c] = scale * Frame[c, r];
        }
        return result;
    }

    /// <summary>
    /// A light-like vector q_p/√λ_p + q_n/√|λ_n| (⟨v,v⟩ = 0, not in the radical), or null if the metric has no
    /// positive or no negative direction.
    /// </summary>
    public RealVector? LightLikeVector(double negativeWeight = 1.0)
    {
        if (PositiveCount == 0 || NegativeCount == 0)
            return null;

        var p = PositiveIndices[0];
        var q = NegativeIndices[0];

        return EigenVector(p) / Math.Sqrt(Eigenvalues[p]) + EigenVector(q) * (negativeWeight / Math.Sqrt(-Eigenvalues[q]));
    }

    public override string ToString()
        => $"{Name} (n={Dimensions}, signature=({PositiveCount},{NegativeCount},{NullCount}))";
}


/// <summary>
/// The catalogue of Sylvester spaces exercised by the Sylvester accuracy evaluators. It covers the factory
/// metrics (identity frame, unit scaling), diagonal metrics with non-unit scaling, dense metrics with a random
/// orthogonal frame (definite, Minkowski, general (p,q), degenerate (p,q,r)), axis permutations, metrics with
/// null-basis blocks (Witt pairs, the conformal e₀/e∞ block), metrics built from a matrix (eigendecomposition
/// path), ill-conditioned metrics, and uniformly small / large metrics (scale invariance).
/// </summary>
public static class SylvesterAccuracyTestSpaces
{
    public static List<SylvesterTestSpace> GetSpaces(int minDim, int maxDim, int seed = 42)
    {
        var result = new List<SylvesterTestSpace>();

        for (var n = Math.Max(2, minDim); n <= maxDim; n++)
            result.AddRange(GetSpaces(n, seed));

        return result;
    }

    /// <summary>All test spaces of one dimension (deterministic for a given (n, seed)).</summary>
    public static List<SylvesterTestSpace> GetSpaces(int n, int seed)
    {
        var rnd = new Random(unchecked(seed * 7919 + n * 104729));
        var list = new List<SylvesterTestSpace>();
        var identity = DenseMatrix.CreateIdentity(n);

        // ---- factory metrics (identity frame, unit scaling) -------------------------------------
        list.Add(FromFactory("Euclidean", SylvesterQuadraticSpace.Euclidean(n), Ones(n)));
        list.Add(FromFactory("Anti-Euclidean", SylvesterQuadraticSpace.Diagonal(Fill(n, -1.0)), Fill(n, -1.0)));

        if (n >= 3)
        {
            list.Add(FromFactory("Minkowski", SylvesterQuadraticSpace.Minkowski(n), Signature(n - 1, 1, 0)));
            list.Add(FromFactory("Lorentzian", SylvesterQuadraticSpace.Lorentzian(n), Enumerable.Range(0, n).Select(i => i == 0 ? 1.0 : -1.0).ToArray()));
            list.Add(FromFactory("Galilean", SylvesterQuadraticSpace.Galilean(n), Signature(n - 1, 0, 1)));

            var signs = RandomSigns(rnd, n);
            list.Add(FromFactory("Random Signature (diagonal)", SylvesterQuadraticSpace.Diagonal(signs), signs));
        }

        // ---- diagonal metrics with non-unit scaling ---------------------------------------------
        list.Add(FromBase("Scaled Diagonal (positive definite)", CanonicalQuadraticSpace.Euclidean(n), RandomScaling(rnd, n, 0.25, 4.0), identity));

        if (n >= 3)
        {
            var p = rnd.Next(1, n);
            list.Add(FromBase($"Scaled Diagonal (indefinite {p},{n - p})", CanonicalQuadraticSpace.SemiEuclidean(p, n - p), RandomScaling(rnd, n, 0.25, 4.0), identity));
        }

        // ---- dense metrics (random orthogonal frame) --------------------------------------------
        list.Add(FromBase("Rotated Euclidean (M = I, dense frame)", CanonicalQuadraticSpace.Euclidean(n), Ones(n), RandomFrame(rnd, n)));
        list.Add(FromBase("Dense Positive Definite", CanonicalQuadraticSpace.Euclidean(n), RandomScaling(rnd, n, 0.25, 4.0), RandomFrame(rnd, n)));
        list.Add(FromBase("Dense Negative Definite", CanonicalQuadraticSpace.AntiEuclidean(n), RandomScaling(rnd, n, 0.25, 4.0), RandomFrame(rnd, n)));

        if (n >= 3)
        {
            list.Add(FromBase("Dense Minkowski", CanonicalQuadraticSpace.Minkowski(n), RandomScaling(rnd, n, 0.25, 4.0), RandomFrame(rnd, n)));
            list.Add(FromBase("Permuted Minkowski (diag(-1,+1,…,+1))", CanonicalQuadraticSpace.Minkowski(n), Ones(n), CyclicPermutationFrame(n)));
            list.Add(FromBase("Dense Galilean", CanonicalQuadraticSpace.Galilean(n), RandomScaling(rnd, n, 0.25, 4.0), RandomFrame(rnd, n)));
        }

        if (n >= 4)
        {
            var p = rnd.Next(2, n - 1);
            list.Add(FromBase($"Dense Indefinite ({p},{n - p})", CanonicalQuadraticSpace.SemiEuclidean(p, n - p), RandomScaling(rnd, n, 0.25, 4.0), RandomFrame(rnd, n)));

            var q = rnd.Next(1, n - 2);
            var pp = n - 1 - q;
            list.Add(FromBase($"Dense Degenerate Indefinite ({pp},{q},1)", CanonicalQuadraticSpace.FromSignature(pp, q, 1), RandomScaling(rnd, n, 0.25, 4.0), RandomFrame(rnd, n)));
        }

        // ---- metrics with null-basis blocks (built from the matrix) ------------------------------
        list.Add(WittNullPairs(n));

        if (n >= 4)
            list.Add(ConformalNullBasis(n));

        // ---- metrics built from a matrix (eigendecomposition path) -------------------------------
        list.Add(FromMatrixEigen("Dense Positive Definite (from matrix)", RandomFrame(rnd, n), RandomScaling(rnd, n, 0.5, 2.0)));

        if (n >= 3)
        {
            var values = RandomScaling(rnd, n, 0.5, 2.0);
            var signs = RandomSigns(rnd, n);
            list.Add(FromMatrixEigen("Dense Indefinite (from matrix)", RandomFrame(rnd, n), values.Select((v, i) => v * signs[i]).ToArray()));

            var degenerate = RandomScaling(rnd, n, 0.5, 2.0).Select((v, i) => i == n - 1 ? 0.0 : (i == 0 ? v : v * signs[i])).ToArray();
            list.Add(FromMatrixEigen("Dense Degenerate (from matrix)", RandomFrame(rnd, n), degenerate));
        }

        // ---- ill-conditioned and scaled metrics -------------------------------------------------
        list.Add(FromBase("Ill-Conditioned Positive Definite (κ = 1e3)", CanonicalQuadraticSpace.Euclidean(n), LogSpacedScaling(rnd, n, 1e3), RandomFrame(rnd, n)));

        if (n >= 3)
        {
            list.Add(FromBase("Ill-Conditioned Minkowski (κ = 1e3)", CanonicalQuadraticSpace.Minkowski(n), LogSpacedScaling(rnd, n, 1e3), RandomFrame(rnd, n)));
            list.Add(FromBase("Small-Scale Minkowski (‖M‖ ~ 1e-2)", CanonicalQuadraticSpace.Minkowski(n), RandomScaling(rnd, n, 0.5e-2, 2e-2), RandomFrame(rnd, n)));
            list.Add(FromBase("Large-Scale Minkowski (‖M‖ ~ 1e2)", CanonicalQuadraticSpace.Minkowski(n), RandomScaling(rnd, n, 0.5e2, 2e2), RandomFrame(rnd, n)));
        }

        return list;
    }


    // =================================================================================================
    // Builders
    // =================================================================================================

    private static SylvesterTestSpace FromFactory(string name, SylvesterQuadraticSpace space, double[] eta)
        => new(name, space, DenseMatrix.CreateIdentity(eta.Length), eta, fromMatrix: false);

    /// <summary>Sylvester(base η, scaling s, frame Q): M = Q·diag(s∘η)·Qᵀ (radical scalings are irrelevant).</summary>
    private static SylvesterTestSpace FromBase(string name, CanonicalQuadraticSpace baseSpace, double[] scaling, RealMatrix frame)
    {
        var n = baseSpace.Dimensions;
        var eta = baseSpace.GetMetricMatrixDiagonal().ToArray();

        var s = (double[])scaling.Clone();
        for (var i = 0; i < n; i++)
            if (eta[i] == 0.0) s[i] = 1.0;

        var space = SylvesterQuadraticSpace.Sylvester(
            baseSpace,
            DenseVector.OfArray(s),
            frame,
            NumericalLinearAlgebraTolerances.FromDimensions(n)
        );

        var eigenvalues = eta.Select((e, i) => e * s[i]).ToArray();
        return new SylvesterTestSpace(name, space, frame, eigenvalues, fromMatrix: false);
    }

    /// <summary>Sylvester(M) for M = Q·diag(λ)·Qᵀ (exactly symmetrized before the call).</summary>
    private static SylvesterTestSpace FromMatrixEigen(string name, RealMatrix frame, double[] eigenvalues)
    {
        var metric = SymmetricCongruence(frame, eigenvalues);
        var space = SylvesterQuadraticSpace.Sylvester(metric);
        return new SylvesterTestSpace(name, space, frame, eigenvalues, fromMatrix: true, exactMetric: metric);
    }

    /// <summary>
    /// ⌊n/2⌋ null pairs [[0,1],[1,0]] followed by +1 (the Witt form). Eigenvectors (eᵢ ± eᵢ₊₁)/√2 with λ = ±1.
    /// </summary>
    private static SylvesterTestSpace WittNullPairs(int n)
    {
        var pairs = n / 2;
        var metric = new DenseMatrix(n, n);
        var frame = new DenseMatrix(n, n);
        var eigenvalues = new double[n];
        var h = 1.0 / Math.Sqrt(2.0);

        for (var k = 0; k < pairs; k++)
        {
            var a = 2 * k;
            var b = a + 1;
            metric[a, b] = 1.0;
            metric[b, a] = 1.0;

            frame[a, a] = h; frame[b, a] = h; eigenvalues[a] = 1.0;
            frame[a, b] = h; frame[b, b] = -h; eigenvalues[b] = -1.0;
        }

        for (var i = 2 * pairs; i < n; i++)
        {
            metric[i, i] = 1.0;
            frame[i, i] = 1.0;
            eigenvalues[i] = 1.0;
        }

        return new SylvesterTestSpace($"Witt Null Pairs ({pairs} pairs, from matrix)", SylvesterQuadraticSpace.Sylvester(metric), frame, eigenvalues, fromMatrix: true, exactMetric: metric);
    }

    /// <summary>
    /// Conformal metric in the null basis: I_{n−2} ⊕ [[0,−1],[−1,0]] (e₀·e∞ = −1). Eigenvectors of the block:
    /// (e₀ + e∞)/√2 with λ = −1 and (e₀ − e∞)/√2 with λ = +1.
    /// </summary>
    private static SylvesterTestSpace ConformalNullBasis(int n)
    {
        var metric = new DenseMatrix(n, n);
        var frame = new DenseMatrix(n, n);
        var eigenvalues = new double[n];
        var h = 1.0 / Math.Sqrt(2.0);

        for (var i = 0; i < n - 2; i++)
        {
            metric[i, i] = 1.0;
            frame[i, i] = 1.0;
            eigenvalues[i] = 1.0;
        }

        var a = n - 2;
        var b = n - 1;
        metric[a, b] = -1.0;
        metric[b, a] = -1.0;

        frame[a, a] = h; frame[b, a] = h; eigenvalues[a] = -1.0;
        frame[a, b] = h; frame[b, b] = -h; eigenvalues[b] = 1.0;

        return new SylvesterTestSpace("Conformal Null Basis (e0, einf; from matrix)", SylvesterQuadraticSpace.Sylvester(metric), frame, eigenvalues, fromMatrix: true, exactMetric: metric);
    }


    // =================================================================================================
    // Random ingredients
    // =================================================================================================

    internal static RealMatrix SymmetricCongruence(RealMatrix frame, double[] diagonal)
    {
        var n = diagonal.Length;
        var scaled = DenseMatrix.OfMatrix(frame);
        for (var c = 0; c < n; c++)
            for (var r = 0; r < n; r++)
                scaled[r, c] *= diagonal[c];

        var m = scaled.TransposeAndMultiply(frame);

        var result = new DenseMatrix(n, n);
        for (var j = 0; j < n; j++)
        {
            result[j, j] = m[j, j];
            for (var i = 0; i < j; i++)
            {
                var s = 0.5 * (m[i, j] + m[j, i]);
                result[i, j] = s;
                result[j, i] = s;
            }
        }

        return result;
    }

    private static RealMatrix RandomFrame(Random rnd, int n)
        => DenseMatrix.OfMatrix(rnd.GetMathNetOrthogonalMatrix(n));

    /// <summary>Permutation frame P with P·e_k = e_{(k+1) mod n}: the last base axis becomes the first user axis.</summary>
    private static RealMatrix CyclicPermutationFrame(int n)
    {
        var p = new DenseMatrix(n, n);
        for (var k = 0; k < n; k++)
            p[(k + 1) % n, k] = 1.0;
        return p;
    }

    private static double[] Ones(int n) => Fill(n, 1.0);

    private static double[] Fill(int n, double value) => Enumerable.Repeat(value, n).ToArray();

    private static double[] Signature(int p, int q, int r)
        => Enumerable.Range(0, p + q + r).Select(i => i < p ? 1.0 : i < p + q ? -1.0 : 0.0).ToArray();

    /// <summary>Random ±1 with at least one of each sign (n ≥ 2).</summary>
    private static double[] RandomSigns(Random rnd, int n)
    {
        var signs = Enumerable.Range(0, n).Select(_ => rnd.Next(2) == 0 ? -1.0 : 1.0).ToArray();
        if (n >= 2)
        {
            signs[0] = 1.0;
            signs[n - 1] = -1.0;
        }
        return signs;
    }

    /// <summary>Log-uniform random values in [min, max].</summary>
    private static double[] RandomScaling(Random rnd, int n, double min, double max)
    {
        var logMin = Math.Log(min);
        var logMax = Math.Log(max);
        return Enumerable.Range(0, n).Select(_ => Math.Exp(logMin + (logMax - logMin) * rnd.NextDouble())).ToArray();
    }

    /// <summary>Values log-spaced over [1/√κ, √κ] (exact condition number κ for n ≥ 2), in random order.</summary>
    private static double[] LogSpacedScaling(Random rnd, int n, double conditionNumber)
    {
        var half = 0.5 * Math.Log(conditionNumber);
        var values = Enumerable.Range(0, n)
            .Select(i => Math.Exp(n == 1 ? 0.0 : -half + 2.0 * half * i / (n - 1)))
            .ToArray();

        for (var i = n - 1; i > 0; i--)
        {
            var j = rnd.Next(i + 1);
            (values[i], values[j]) = (values[j], values[i]);
        }

        return values;
    }
}
