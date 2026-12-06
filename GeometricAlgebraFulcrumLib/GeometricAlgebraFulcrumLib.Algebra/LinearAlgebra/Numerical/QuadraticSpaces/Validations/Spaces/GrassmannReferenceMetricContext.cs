using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Spaces;

/// <summary>
/// Intended metric of a test space, independent of the library: M, a frame F (columns f_i) with
/// FᵀMF = J = diag(signs), signs ∈ {−1, 0, +1}, and F⁻¹. Canonical: F = I. Witt: F = H (the documented
/// Hadamard frame, built here). Sylvester: F = Q·diag(1/√|λ|) (1 on null eigen-directions).
/// </summary>
internal sealed class GrassmannReferenceMetricContext
{
    public int Dimensions { get; }

    public DenseMatrix Metric { get; }

    /// <summary>‖M‖₂ (0 for the zero metric).</summary>
    public double MetricNorm { get; }

    /// <summary>‖M‖₂ floored at 1 for a zero metric; the scale of every relative error.</summary>
    public double MetricScale => MetricNorm > 0.0 ? MetricNorm : 1.0;

    public DenseMatrix Frame { get; }

    public DenseMatrix FrameInverse { get; }

    public double[] Signs { get; }

    public int[] PositiveAxes { get; }

    public int[] NegativeAxes { get; }

    public int[] RadicalAxes { get; }

    public int PositiveCount => PositiveAxes.Length;

    public int NegativeCount => NegativeAxes.Length;

    public int RadicalCount => RadicalAxes.Length;

    public int Rank => PositiveAxes.Length + NegativeAxes.Length;

    public bool IsNonDegenerate => RadicalAxes.Length == 0;

    /// <summary>M⁺ = F·J·Fᵀ (Moore–Penrose for the three frame families used here).</summary>
    public DenseMatrix MetricPseudoInverse { get; }

    /// <summary>Euclidean orthogonal projector onto ker M (zero for a non-degenerate metric).</summary>
    public DenseMatrix RadicalProjector { get; }


    private GrassmannReferenceMetricContext(Matrix<double> metric, Matrix<double> frame, Matrix<double> frameInverse, double[] signs)
    {
        ArgumentNullException.ThrowIfNull(metric);
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(frameInverse);
        ArgumentNullException.ThrowIfNull(signs);

        var n = metric.RowCount;
        if (metric.ColumnCount != n ||
            frame.RowCount != n || frame.ColumnCount != n ||
            frameInverse.RowCount != n || frameInverse.ColumnCount != n ||
            signs.Length != n)
            throw new ArgumentException("Inconsistent reference metric dimensions.");

        if (signs.Any(s => s != 0.0 && s != 1.0 && s != -1.0))
            throw new ArgumentException("Reference signs must be in {-1, 0, +1}.", nameof(signs));

        Dimensions = n;
        Metric = DenseMatrix.OfMatrix(metric);
        Frame = DenseMatrix.OfMatrix(frame);
        FrameInverse = DenseMatrix.OfMatrix(frameInverse);
        Signs = (double[])signs.Clone();

        PositiveAxes = Enumerable.Range(0, n).Where(i => signs[i] > 0.0).ToArray();
        NegativeAxes = Enumerable.Range(0, n).Where(i => signs[i] < 0.0).ToArray();
        RadicalAxes = Enumerable.Range(0, n).Where(i => signs[i] == 0.0).ToArray();

        MetricNorm = n == 0 ? 0.0 : Metric.L2Norm();

        var j = DenseMatrix.OfDiagonalArray(Signs);
        MetricPseudoInverse = (DenseMatrix)(Frame * j * Frame.Transpose());

        if (RadicalAxes.Length == 0)
        {
            RadicalProjector = new DenseMatrix(n, n);
        }
        else
        {
            var fz = new DenseMatrix(n, RadicalAxes.Length);
            for (var c = 0; c < RadicalAxes.Length; c++)
                fz.SetColumn(c, Frame.Column(RadicalAxes[c]));

            RadicalProjector = (DenseMatrix)(fz * (fz.TransposeThisAndMultiply(fz)).Inverse() * fz.Transpose());
        }

        // Self-check of the reference data: a wrong frame would silently invalidate every expectation.
        var frameScale = Math.Max(1.0, Math.Pow(Frame.FrobeniusNorm(), 2) * MetricScale);
        var congruenceResidual = (Frame.TransposeThisAndMultiply(Metric) * Frame - j).FrobeniusNorm();
        if (!(congruenceResidual <= 1e-9 * frameScale))
            throw new InvalidOperationException($"Reference frame is inconsistent: ‖FᵀMF − J‖_F = {congruenceResidual:E3}.");

        var inverseResidual = (Frame * FrameInverse - DenseMatrix.CreateIdentity(n)).FrobeniusNorm();
        if (!(inverseResidual <= 1e-9 * Math.Max(1.0, Frame.FrobeniusNorm() * FrameInverse.FrobeniusNorm())))
            throw new InvalidOperationException($"Reference frame inverse is inconsistent: ‖F·F⁻¹ − I‖_F = {inverseResidual:E3}.");
    }


    /// <summary>Canonical diagonal metric diag(η), η ∈ {−1, 0, +1}: F = I.</summary>
    public static GrassmannReferenceMetricContext FromDiagonalSigns(IReadOnlyList<double> eta)
    {
        ArgumentNullException.ThrowIfNull(eta);

        var n = eta.Count;
        var signs = eta.ToArray();
        var identity = DenseMatrix.CreateIdentity(n);

        return new GrassmannReferenceMetricContext(DenseMatrix.OfDiagonalArray(signs), identity, identity, signs);
    }

    /// <summary>
    /// Witt metric of signature (p, q), built from its documented layout and independent of WittQuadraticSpace:
    /// r = min(p, q) blocks [[0, 1], [1, 0]], then |p − q| entries of sign (p ≥ q ? +1 : −1). Frame H: columns
    /// (e₂c + e₂c₊₁)/√2 (c &lt; r, sign +1), the tail axes (tail sign), (e₂c − e₂c₊₁)/√2 (sign −1). H is orthogonal.
    /// </summary>
    public static GrassmannReferenceMetricContext FromWitt(int positiveDimensions, int negativeDimensions)
    {
        if (positiveDimensions < 0 || negativeDimensions < 0 || positiveDimensions + negativeDimensions == 0)
            throw new ArgumentOutOfRangeException(nameof(positiveDimensions));

        var n = positiveDimensions + negativeDimensions;
        var r = Math.Min(positiveDimensions, negativeDimensions);
        var t = Math.Abs(positiveDimensions - negativeDimensions);
        var tailSign = positiveDimensions >= negativeDimensions ? 1.0 : -1.0;
        var h = Math.Sqrt(0.5);

        var metric = new DenseMatrix(n, n);
        for (var c = 0; c < r; c++)
        {
            metric[2 * c, 2 * c + 1] = 1.0;
            metric[2 * c + 1, 2 * c] = 1.0;
        }
        for (var c = 0; c < t; c++)
            metric[2 * r + c, 2 * r + c] = tailSign;

        var frame = new DenseMatrix(n, n);
        var signs = new double[n];

        for (var c = 0; c < r; c++)
        {
            frame[2 * c, c] = h;
            frame[2 * c + 1, c] = h;
            signs[c] = 1.0;

            frame[2 * c, r + t + c] = h;
            frame[2 * c + 1, r + t + c] = -h;
            signs[r + t + c] = -1.0;
        }

        for (var c = 0; c < t; c++)
        {
            frame[2 * r + c, r + c] = 1.0;
            signs[r + c] = tailSign;
        }

        return new GrassmannReferenceMetricContext(metric, frame, frame.Transpose(), signs);
    }

    /// <summary>
    /// M = Q·diag(λ)·Qᵀ with Q orthogonal: F = Q·diag(1/√|λ|) (1 for λ = 0), F⁻¹ = diag(√|λ|)·Qᵀ, J = sign λ.
    /// The eigenvalues must be the intended ones (exact zeros for the radical).
    /// </summary>
    public static GrassmannReferenceMetricContext FromEigenFrame(Matrix<double> metric, Matrix<double> orthogonalFrame, IReadOnlyList<double> eigenvalues)
    {
        ArgumentNullException.ThrowIfNull(metric);
        ArgumentNullException.ThrowIfNull(orthogonalFrame);
        ArgumentNullException.ThrowIfNull(eigenvalues);

        var n = eigenvalues.Count;
        var scale = new double[n];
        var inverseScale = new double[n];
        var signs = new double[n];

        for (var i = 0; i < n; i++)
        {
            var lambda = eigenvalues[i];
            var root = lambda == 0.0 ? 1.0 : Math.Sqrt(Math.Abs(lambda));
            scale[i] = 1.0 / root;
            inverseScale[i] = root;
            signs[i] = lambda > 0.0 ? 1.0 : lambda < 0.0 ? -1.0 : 0.0;
        }

        var frame = orthogonalFrame * DenseMatrix.OfDiagonalArray(scale);
        var frameInverse = DenseMatrix.OfDiagonalArray(inverseScale) * orthogonalFrame.Transpose();

        return new GrassmannReferenceMetricContext(metric, frame, frameInverse, signs);
    }


    /// <summary>F·D·F⁻¹: an operator given in canonical (J) coordinates, expressed in the user's coordinates.</summary>
    public Matrix<double> FromCanonicalOperator(Matrix<double> canonicalOperator)
        => Frame * canonicalOperator * FrameInverse;

    public Vector<double> Axis(int i)
        => Frame.Column(i);
}