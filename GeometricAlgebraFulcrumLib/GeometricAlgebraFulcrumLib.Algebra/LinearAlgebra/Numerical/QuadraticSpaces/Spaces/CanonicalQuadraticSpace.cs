using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;


namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;

// Real dense matrix type used throughout this file.
using RealMatrix = Matrix<double>;
// Real dense vector type used throughout this file (qualified because System.Numerics also defines Vector).
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

/// <summary>
/// A quadratic space whose metric matrix M is diagonal with entries η ∈ {−1, 0, +1}. Its signature (p, q, r) counts
/// p entries +1, q entries −1 and r zero entries. Inner products are ⟨u, v⟩ = Σ η_i·u_i·v_i. A zero entry makes the
/// corresponding basis vector a radical direction.
/// </summary>
public class CanonicalQuadraticSpace :
    QuadraticSpace<CanonicalQuadraticSpace, CanonicalSubspace, CanonicalBivector, CanonicalSimilitude>
{

    /// <summary>IEEE double machine epsilon, 2⁻⁵², used to scale numerical tolerances.</summary>
    private const double MachineEpsilon = 2.220446049250313e-16;

    /// <summary>Determinant of the principal submatrix of a column-major n × n matrix, taken over the listed indices.</summary>
    /// <param name="a">Column-major entries of the full matrix.</param>
    /// <param name="n">Dimension of the full matrix.</param>
    /// <param name="indices">Row and column indices to keep, in the order used for the submatrix.</param>
    /// <returns>The determinant of the submatrix.</returns>
    private static double SubmatrixDeterminant(double[] a, int n, List<int> indices)
    {
        var k = indices.Count;
        var sub = new DenseMatrix(k, k);
        var s = sub.Values;

        // Copy entry (indices[r], indices[c]) into position (r, c) of the new k × k matrix.
        for (var c = 0; c < k; c++)
        {
            var offset = indices[c] * n;
            for (var r = 0; r < k; r++)
                s[c * k + r] = a[offset + indices[r]];
        }

        return sub.Determinant();
    }

    /// <summary>Creates the Euclidean space of the given dimension, with η = (1, …, 1), using default tolerances for that dimension.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <returns>A space with M = I.</returns>
    public static CanonicalQuadraticSpace Euclidean(int dimensions)
    {
        // Every diagonal entry is +1, so M = I.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, _ => 1d);
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, NumericalLinearAlgebraTolerances.FromDimensions(dimensions));
    }

    /// <summary>Creates the Euclidean space of the given dimension with an explicit zero tolerance.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <param name="zeroTolerance">Tolerance used to decide whether a value counts as zero.</param>
    /// <returns>A space with M = I.</returns>
    public static CanonicalQuadraticSpace Euclidean(int dimensions, double zeroTolerance)
    {
        // Every diagonal entry is +1, so M = I.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, _ => 1d);
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance));
    }

    /// <summary>Creates the Euclidean space of the given dimension with the supplied tolerance set.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <param name="tolerances">Tolerance set, whose dimension is updated to match.</param>
    /// <returns>A space with M = I.</returns>
    public static CanonicalQuadraticSpace Euclidean(int dimensions, NumericalLinearAlgebraTolerances tolerances)
    {
        // Every diagonal entry is +1, so M = I.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, _ => 1d);
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, tolerances.SetDimensions(dimensions));
    }

    /// <summary>Creates the negative definite space of the given dimension, with η = (−1, …, −1), so M = −I.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <returns>A space with M = −I.</returns>
    public static CanonicalQuadraticSpace AntiEuclidean(int dimensions)
    {
        // Every diagonal entry is −1, so M = −I.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, _ => -1d);
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, NumericalLinearAlgebraTolerances.FromDimensions(dimensions));
    }

    /// <summary>Creates the negative definite space of the given dimension with an explicit zero tolerance.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <param name="zeroTolerance">Tolerance used to decide whether a value counts as zero.</param>
    /// <returns>A space with M = −I.</returns>
    public static CanonicalQuadraticSpace AntiEuclidean(int dimensions, double zeroTolerance)
    {
        // Every diagonal entry is −1, so M = −I.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, _ => -1d);
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance));
    }

    /// <summary>Creates the negative definite space of the given dimension with the supplied tolerance set.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <param name="tolerances">Tolerance set, whose dimension is updated to match.</param>
    /// <returns>A space with M = −I.</returns>
    public static CanonicalQuadraticSpace AntiEuclidean(int dimensions, NumericalLinearAlgebraTolerances tolerances)
    {
        // Every diagonal entry is −1, so M = −I.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, _ => -1d);
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, tolerances.SetDimensions(dimensions));
    }

    /// <summary>Creates a space with p entries +1 followed by q entries −1, so the signature is (p, q, 0). Both p and q must be at least 1.</summary>
    /// <param name="p">Number of +1 entries.</param>
    /// <param name="q">Number of −1 entries.</param>
    /// <returns>A non-degenerate indefinite space.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when p or q is less than 1.</exception>
    public static CanonicalQuadraticSpace SemiEuclidean(int p, int q)
    {
        if (p < 1 || q < 1) throw new ArgumentOutOfRangeException();
        var dimensions = p + q;
        // The first p entries are +1 and the remaining q entries are −1.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, i => i < p ? 1d : -1d);
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, NumericalLinearAlgebraTolerances.FromDimensions(dimensions));
    }

    /// <summary>Creates a space with p entries +1 followed by q entries −1, with an explicit tolerance.</summary>
    /// <param name="p">Number of +1 entries. Must be at least 1.</param>
    /// <param name="q">Number of −1 entries. Must be at least 1.</param>
    /// <param name="tolerance">Zero tolerance for the new space.</param>
    /// <returns>A non-degenerate indefinite space.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when p or q is less than 1.</exception>
    public static CanonicalQuadraticSpace SemiEuclidean(int p, int q, double tolerance)
    {
        if (p < 1 || q < 1) throw new ArgumentOutOfRangeException();
        var dimensions = p + q;
        // The first p entries are +1 and the remaining q entries are −1.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, i => i < p ? 1d : -1d);
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, NumericalLinearAlgebraTolerances.FromDimensions(dimensions, tolerance));
    }

    /// <summary>Creates a space with p entries +1 followed by q entries −1, with the supplied tolerance set.</summary>
    /// <param name="p">Number of +1 entries. Must be at least 1.</param>
    /// <param name="q">Number of −1 entries. Must be at least 1.</param>
    /// <param name="tolerances">Tolerance set, whose dimension is updated to p + q.</param>
    /// <returns>A non-degenerate indefinite space.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when p or q is less than 1.</exception>
    public static CanonicalQuadraticSpace SemiEuclidean(int p, int q, NumericalLinearAlgebraTolerances tolerances)
    {
        if (p < 1 || q < 1) throw new ArgumentOutOfRangeException();
        var dimensions = p + q;
        // The first p entries are +1 and the remaining q entries are −1.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, i => i < p ? 1d : -1d);
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, tolerances.SetDimensions(dimensions));
    }

    /// <summary>Creates a space with the first dimensions − 1 entries +1 and the last entry −1, so η = (+1, …, +1, −1).</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <returns>A space with one negative direction.</returns>
    public static CanonicalQuadraticSpace Minkowski(int dimensions)
    {
        // The last entry is −1 and every earlier entry is +1.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, i => i < dimensions - 1 ? 1d : -1);
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, NumericalLinearAlgebraTolerances.FromDimensions(dimensions));
    }

    /// <summary>Creates a space with η = (+1, …, +1, −1) and an explicit zero tolerance.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <param name="zeroTolerance">Tolerance used to decide whether a value counts as zero.</param>
    /// <returns>A space with one negative direction.</returns>
    public static CanonicalQuadraticSpace Minkowski(int dimensions, double zeroTolerance)
    {
        // The last entry is −1 and every earlier entry is +1.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, i => i < dimensions - 1 ? 1d : -1);
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance));
    }

    /// <summary>Creates a space with η = (+1, …, +1, −1) and the supplied tolerance set.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <param name="tolerances">Tolerance set, whose dimension is updated to match.</param>
    /// <returns>A space with one negative direction.</returns>
    public static CanonicalQuadraticSpace Minkowski(int dimensions, NumericalLinearAlgebraTolerances tolerances)
    {
        // The last entry is −1 and every earlier entry is +1.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, i => i < dimensions - 1 ? 1d : -1);
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, tolerances.SetDimensions(dimensions));
    }

    /// <summary>Creates a space with η = (+1, −1, …, −1): one positive direction first, then dimensions − 1 negative ones.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <returns>A space with one positive direction in the first position.</returns>
    public static CanonicalQuadraticSpace Lorentzian(int dimensions)
    {
        // The first entry is +1 and every later entry is −1.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, i => i == 0 ? 1d : -1d);
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, NumericalLinearAlgebraTolerances.FromDimensions(dimensions));
    }

    /// <summary>Creates a space with η = (+1, −1, …, −1) and an explicit zero tolerance.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <param name="zeroTolerance">Tolerance used to decide whether a value counts as zero.</param>
    /// <returns>A space with one positive direction in the first position.</returns>
    public static CanonicalQuadraticSpace Lorentzian(int dimensions, double zeroTolerance)
    {
        // The first entry is +1 and every later entry is −1.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, i => i == 0 ? 1d : -1d);
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance));
    }

    /// <summary>Creates a space with η = (+1, −1, …, −1) and the supplied tolerance set.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <param name="tolerances">Tolerance set, whose dimension is updated to match.</param>
    /// <returns>A space with one positive direction in the first position.</returns>
    public static CanonicalQuadraticSpace Lorentzian(int dimensions, NumericalLinearAlgebraTolerances tolerances)
    {
        // The first entry is +1 and every later entry is −1.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, i => i == 0 ? 1d : -1d);
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, tolerances.SetDimensions(dimensions));
    }

    /// <summary>Creates a degenerate space with η = (+1, …, +1, 0), so the last basis vector is a radical direction.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <returns>A space whose last basis vector spans the radical.</returns>
    public static CanonicalQuadraticSpace Galilean(int dimensions)
    {
        // The last entry is 0 and every earlier entry is +1.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, i => i < dimensions - 1 ? 1d : 0d);
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, NumericalLinearAlgebraTolerances.FromDimensions(dimensions));
    }

    /// <summary>Creates a degenerate space with η = (+1, …, +1, 0) and an explicit zero tolerance.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <param name="zeroTolerance">Tolerance used to decide whether a value counts as zero.</param>
    /// <returns>A space whose last basis vector spans the radical.</returns>
    public static CanonicalQuadraticSpace Galilean(int dimensions, double zeroTolerance)
    {
        // The last entry is 0 and every earlier entry is +1.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, i => i < dimensions - 1 ? 1d : 0d);
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance));
    }

    /// <summary>Creates a degenerate space with η = (+1, …, +1, 0) and the supplied tolerance set.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <param name="tolerances">Tolerance set, whose dimension is updated to match.</param>
    /// <returns>A space whose last basis vector spans the radical.</returns>
    public static CanonicalQuadraticSpace Galilean(int dimensions, NumericalLinearAlgebraTolerances tolerances)
    {
        // The last entry is 0 and every earlier entry is +1.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, i => i < dimensions - 1 ? 1d : 0d);
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, tolerances.SetDimensions(dimensions));
    }

    /// <summary>Creates the space with signature (p, q, r): p entries +1, then q entries −1, then r zero entries.</summary>
    /// <param name="p">Number of +1 entries.</param>
    /// <param name="q">Number of −1 entries.</param>
    /// <param name="r">Number of zero (radical) entries.</param>
    /// <returns>The canonical space with the given signature.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when any count is negative.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CanonicalQuadraticSpace FromSignature(int p, int q, int r)
        => FromSignature(p, q, r, NumericalLinearAlgebraTolerances.FromDimensions(p + q + r));

    /// <summary>Creates the space with signature (p, q, r) and an explicit zero tolerance.</summary>
    /// <param name="p">Number of +1 entries.</param>
    /// <param name="q">Number of −1 entries.</param>
    /// <param name="r">Number of zero (radical) entries.</param>
    /// <param name="tolerance">Zero tolerance for the new space.</param>
    /// <returns>The canonical space with the given signature.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CanonicalQuadraticSpace FromSignature(int p, int q, int r, double tolerance)
        => FromSignature(p, q, r, NumericalLinearAlgebraTolerances.FromDimensions(p + q + r, tolerance));

    /// <summary>Creates the space with signature (p, q, r) and the supplied tolerance set.</summary>
    /// <param name="p">Number of +1 entries.</param>
    /// <param name="q">Number of −1 entries.</param>
    /// <param name="r">Number of zero (radical) entries.</param>
    /// <param name="tolerances">Tolerance set, whose dimension is updated to p + q + r.</param>
    /// <returns>The canonical space with the given signature.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when any count is negative.</exception>
    public static CanonicalQuadraticSpace FromSignature(int p, int q, int r, NumericalLinearAlgebraTolerances tolerances)
    {
        if (p < 0 || q < 0 || r < 0) throw new ArgumentOutOfRangeException();
        var dimensions = p + q + r;
        // Entries are laid out as p copies of +1, then q copies of −1, then r zeros.
        var metricMatrixDiagonal = RealVector.Build.Dense(dimensions, i => i < p ? 1d : (i < p + q ? -1d : 0));
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, tolerances.SetDimensions(dimensions));
    }

    /// <summary>Creates a Witt-style diagonal space with signature (p, q, r) and default tolerances for p + q + r dimensions.</summary>
    /// <param name="p">Number of +1 entries.</param>
    /// <param name="q">Number of −1 entries.</param>
    /// <param name="r">Number of zero entries.</param>
    /// <returns>The diagonal space described in the three-argument overload with a tolerance.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CanonicalQuadraticSpace Witt(int p, int q, int r)
        => Witt(p, q, r, NumericalLinearAlgebraTolerances.FromDimensions(p + q + r));

    /// <summary>Creates a Witt-style diagonal space with signature (p, q, r) and an explicit zero tolerance.</summary>
    /// <param name="p">Number of +1 entries.</param>
    /// <param name="q">Number of −1 entries.</param>
    /// <param name="r">Number of zero entries.</param>
    /// <param name="zeroTolerance">Tolerance used to decide whether a value counts as zero.</param>
    /// <returns>The diagonal space with the given signature.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CanonicalQuadraticSpace Witt(int p, int q, int r, double zeroTolerance)
        => Witt(p, q, r, NumericalLinearAlgebraTolerances.FromDimensions(p + q + r, zeroTolerance));

    /// <summary>
    /// Creates a diagonal space with signature (p, q, r) in which the first min(p, q) pairs alternate +1, −1.
    /// The pairs are followed by p − min(p, q) entries +1, q − min(p, q) entries −1, and r zero entries.
    /// </summary>
    /// <param name="p">Number of +1 entries in total.</param>
    /// <param name="q">Number of −1 entries in total.</param>
    /// <param name="r">Number of zero entries.</param>
    /// <param name="tolerances">Tolerance set, whose dimension is updated to p + q + r.</param>
    /// <returns>The diagonal space with the given ordering.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when any count is negative.</exception>
    public static CanonicalQuadraticSpace Witt(int p, int q, int r, NumericalLinearAlgebraTolerances tolerances)
    {
        if (p < 0 || q < 0 || r < 0) throw new ArgumentOutOfRangeException();
        // Number of alternating (+1, −1) pairs.
        var m = Math.Min(p, q);
        var dim = p + q + r;
        var metricMatrixDiagonal = RealVector.Build.Dense(dim);
        var idx = 0;

        // Write the alternating pairs first.
        for (var i = 0; i < m; i++)
        {
            metricMatrixDiagonal[idx++] = 1.0;
            metricMatrixDiagonal[idx++] = -1.0;
        }
        // Then the unpaired +1 entries, then the unpaired −1 entries.
        for (var i = 0; i < p - m; i++) metricMatrixDiagonal[idx++] = 1.0;
        for (var i = 0; i < q - m; i++) metricMatrixDiagonal[idx++] = -1.0;
        // Finally the zero entries.
        for (var i = 0; i < r; i++) metricMatrixDiagonal[idx++] = 0.0;

        return new CanonicalQuadraticSpace(metricMatrixDiagonal, tolerances.SetDimensions(dim));
    }

    /// <summary>Creates the diagonal space with signature (p, q, 0), with default tolerances.</summary>
    /// <param name="p">Number of +1 entries.</param>
    /// <param name="q">Number of −1 entries.</param>
    /// <returns>The space produced by the three-argument Witt factory with r = 0.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CanonicalQuadraticSpace Witt(int p, int q)
        => Witt(p, q, 0, NumericalLinearAlgebraTolerances.FromDimensions(p + q));

    /// <summary>Creates the diagonal space with signature (p, q, 0) and an explicit zero tolerance.</summary>
    /// <param name="p">Number of +1 entries.</param>
    /// <param name="q">Number of −1 entries.</param>
    /// <param name="zeroTolerance">Tolerance used to decide whether a value counts as zero.</param>
    /// <returns>The space produced by the three-argument Witt factory with r = 0.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CanonicalQuadraticSpace Witt(int p, int q, double zeroTolerance)
        => Witt(p, q, 0, NumericalLinearAlgebraTolerances.FromDimensions(p + q, zeroTolerance));

    /// <summary>Creates the diagonal space with signature (p, q, 0) and the supplied tolerance set.</summary>
    /// <param name="p">Number of +1 entries.</param>
    /// <param name="q">Number of −1 entries.</param>
    /// <param name="tolerances">Tolerance set.</param>
    /// <returns>The space produced by the four-argument Witt factory with r = 0.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CanonicalQuadraticSpace Witt(int p, int q, NumericalLinearAlgebraTolerances tolerances)
        => Witt(p, q, 0, tolerances);

    /// <summary>Creates the Witt-ordered space with one −1 and dimensions − 1 entries +1, with default tolerances.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <returns>The space produced by Witt(dimensions − 1, 1, 0).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CanonicalQuadraticSpace WittMinkowski(int dimensions)
        => Witt(dimensions - 1, 1, 0, NumericalLinearAlgebraTolerances.FromDimensions(dimensions));

    /// <summary>Creates the Witt-ordered space with one −1 and dimensions − 1 entries +1, with an explicit zero tolerance.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <param name="zeroTolerance">Tolerance used to decide whether a value counts as zero.</param>
    /// <returns>The space produced by Witt(dimensions − 1, 1, 0).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CanonicalQuadraticSpace WittMinkowski(int dimensions, double zeroTolerance)
        => Witt(dimensions - 1, 1, 0, NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance));

    /// <summary>Creates the Witt-ordered space with one −1 and dimensions − 1 entries +1, with the supplied tolerance set.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <param name="tolerances">Tolerance set.</param>
    /// <returns>The space produced by Witt(dimensions − 1, 1, 0).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CanonicalQuadraticSpace WittMinkowski(int dimensions, NumericalLinearAlgebraTolerances tolerances)
        => Witt(dimensions - 1, 1, 0, tolerances);

    /// <summary>Creates the Witt-ordered space with one +1 and dimensions − 1 entries −1, with default tolerances.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <returns>The space produced by Witt(1, dimensions − 1, 0).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CanonicalQuadraticSpace WittLorentzian(int dimensions)
        => Witt(1, dimensions - 1, 0, NumericalLinearAlgebraTolerances.FromDimensions(dimensions));

    /// <summary>Creates the Witt-ordered space with one +1 and dimensions − 1 entries −1, with an explicit zero tolerance.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <param name="zeroTolerance">Tolerance used to decide whether a value counts as zero.</param>
    /// <returns>The space produced by Witt(1, dimensions − 1, 0).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CanonicalQuadraticSpace WittLorentzian(int dimensions, double zeroTolerance)
        => Witt(1, dimensions - 1, 0, NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance));

    /// <summary>Creates the Witt-ordered space with one +1 and dimensions − 1 entries −1, with the supplied tolerance set.</summary>
    /// <param name="dimensions">Number of basis vectors.</param>
    /// <param name="tolerances">Tolerance set.</param>
    /// <returns>The space produced by Witt(1, dimensions − 1, 0).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CanonicalQuadraticSpace WittLorentzian(int dimensions, NumericalLinearAlgebraTolerances tolerances)
        => Witt(1, dimensions - 1, 0, tolerances);

    /// <summary>Creates a space from an array of diagonal entries, with default tolerances for its length.</summary>
    /// <param name="metricMatrixDiagonalValues">Diagonal of M. Each entry should be −1, 0 or +1.</param>
    /// <returns>The space whose metric is diag(metricMatrixDiagonalValues).</returns>
    public static CanonicalQuadraticSpace Canonical(double[] metricMatrixDiagonalValues)
    {
        var metricMatrixDiagonal = RealVector.Build.DenseOfArray(metricMatrixDiagonalValues);
        var dimensions = metricMatrixDiagonal.Count;
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, NumericalLinearAlgebraTolerances.FromDimensions(dimensions));
    }

    /// <summary>Creates a space from an array of diagonal entries, with an explicit zero tolerance.</summary>
    /// <param name="metricMatrixDiagonalValues">Diagonal of M. Each entry should be −1, 0 or +1.</param>
    /// <param name="zeroTolerance">Tolerance used to decide whether a value counts as zero.</param>
    /// <returns>The space whose metric is diag(metricMatrixDiagonalValues).</returns>
    public static CanonicalQuadraticSpace Canonical(double[] metricMatrixDiagonalValues, double zeroTolerance)
    {
        var metricMatrixDiagonal = RealVector.Build.DenseOfArray(metricMatrixDiagonalValues);
        var dimensions = metricMatrixDiagonal.Count;
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance));
    }

    /// <summary>Creates a space from an array of diagonal entries, with the supplied tolerance set.</summary>
    /// <param name="metricMatrixDiagonalValues">Diagonal of M. Each entry should be −1, 0 or +1.</param>
    /// <param name="tolerances">Tolerance set, whose dimension is updated to the array length.</param>
    /// <returns>The space whose metric is diag(metricMatrixDiagonalValues).</returns>
    public static CanonicalQuadraticSpace Canonical(double[] metricMatrixDiagonalValues, NumericalLinearAlgebraTolerances tolerances)
    {
        var metricMatrixDiagonal = RealVector.Build.DenseOfArray(metricMatrixDiagonalValues);
        var dimensions = metricMatrixDiagonal.Count;
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, tolerances.SetDimensions(dimensions));
    }

    /// <summary>Creates a space from a vector of diagonal entries, with default tolerances for its length.</summary>
    /// <param name="metricMatrixDiagonal">Diagonal of M. Each entry should be −1, 0 or +1.</param>
    /// <returns>The space whose metric is diag(metricMatrixDiagonal).</returns>
    public static CanonicalQuadraticSpace Canonical(RealVector metricMatrixDiagonal)
    {
        var dimensions = metricMatrixDiagonal.Count;
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, NumericalLinearAlgebraTolerances.FromDimensions(dimensions));
    }

    /// <summary>Creates a space from a vector of diagonal entries, with an explicit zero tolerance.</summary>
    /// <param name="metricMatrixDiagonal">Diagonal of M. Each entry should be −1, 0 or +1.</param>
    /// <param name="zeroTolerance">Tolerance used to decide whether a value counts as zero.</param>
    /// <returns>The space whose metric is diag(metricMatrixDiagonal).</returns>
    public static CanonicalQuadraticSpace Canonical(RealVector metricMatrixDiagonal, double zeroTolerance)
    {
        var dimensions = metricMatrixDiagonal.Count;
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance));
    }

    /// <summary>Creates a space from a vector of diagonal entries, with the supplied tolerance set.</summary>
    /// <param name="metricMatrixDiagonal">Diagonal of M. Each entry should be −1, 0 or +1.</param>
    /// <param name="tolerances">Tolerance set, whose dimension is updated to the vector length.</param>
    /// <returns>The space whose metric is diag(metricMatrixDiagonal).</returns>
    public static CanonicalQuadraticSpace Canonical(RealVector metricMatrixDiagonal, NumericalLinearAlgebraTolerances tolerances)
    {
        var dimensions = metricMatrixDiagonal.Count;
        return new CanonicalQuadraticSpace(metricMatrixDiagonal, tolerances.SetDimensions(dimensions));
    }

    /// <summary>Cache for MetricMatrixDeterminant. It stays null until the determinant is first requested.</summary>
    private DeterminantData? _metricMatrixDeterminant;

    /// <summary>A private copy of the diagonal of M, as stored by the constructor.</summary>
    internal RealVector MetricMatrixDiagonal { get; }

    /// <summary>The diagonal of M as a plain array, used by the numerical kernels. It is computed once and then cached.</summary>
    internal double[] Eta => field ??= MetricMatrixDiagonal.ToArray();

    /// <summary>The metric matrix M, stored as a diagonal matrix built from the diagonal vector.</summary>
    protected internal override RealMatrix MetricMatrix { get; }

    /// <summary>The inverse of M in the Moore–Penrose sense. Because entries are −1, 0 or +1, this is the same diagonal matrix as M.</summary>
    protected internal override RealMatrix MetricMatrixInverse { get; }

    /// <summary>Reports that this space uses the diagonal metric kind.</summary>
    public override QuadraticSpaceMetricMatrixKind MetricMatrixKind
        => QuadraticSpaceMetricMatrixKind.Diagonal;

    /// <summary>True when every diagonal entry is +1.</summary>
    public override bool IsPositiveDefinite { get; }

    /// <summary>True when every diagonal entry is −1.</summary>
    public override bool IsNegativeDefinite { get; }

    /// <summary>True when the form is positive definite or negative definite.</summary>
    public sealed override bool IsDefinite { get; }

    /// <summary>True when the metric is the identity, that is, every diagonal entry is +1.</summary>
    public sealed override bool IsEuclidean { get; }

    /// <summary>True when the first n − 1 entries are +1 and the last entry is 0, where n is the dimension.</summary>
    public override bool IsGalilean { get; }

    /// <summary>True when the first n − 1 entries are +1 and the last entry is −1, where n is the dimension.</summary>
    public override bool IsMinkowski { get; }

    /// <summary>Always true, since the metric is diagonal.</summary>
    public override bool IsDiagonal => true;

    /// <summary>True when no diagonal entry is zero, so M is invertible and the space is non-degenerate.</summary>
    public override bool IsPseudoEuclidean { get; }

    /// <summary>Always true, since this class represents canonical spaces.</summary>
    public override bool IsCanonical => true;

    /// <summary>The determinant data of M, computed from the diagonal and cached after the first call.</summary>
    public override DeterminantData MetricMatrixDeterminant
    {
        get
        {
            // Compute the determinant once, using the zero tolerance of this space.
            _metricMatrixDeterminant ??= MetricMatrixDiagonal.GetDiagonalMatrixDeterminantData(Tolerances.Zero);
            return _metricMatrixDeterminant.Value;
        }
    }

    /// <summary>
    /// Private constructor. It clones the diagonal, builds M and its inverse, and sets all definiteness and
    /// degeneracy flags by scanning the diagonal once.
    /// </summary>
    /// <param name="metricMatrixDiagonal">Diagonal of M. Entries should be −1, 0 or +1.</param>
    /// <param name="tolerances">Tolerance set for this space.</param>
    private CanonicalQuadraticSpace(RealVector metricMatrixDiagonal, NumericalLinearAlgebraTolerances tolerances)
        : base(metricMatrixDiagonal.Count, tolerances)
    {
        // Debug-only check that every entry is 0, +1 or −1.
        Debug.Assert(metricMatrixDiagonal.All(x => x.IsZero() || x.Abs().IsOne()));

        // Keep a private copy so later changes to the argument do not affect this space.
        MetricMatrixDiagonal = metricMatrixDiagonal.Clone();
        MetricMatrix = RealMatrix.Build.DiagonalOfDiagonalVector(MetricMatrixDiagonal);

        // ±1 entries are self-inverse; zero entries give the Moore–Penrose pseudo-inverse.
        MetricMatrixInverse = RealMatrix.Build.DiagonalOfDiagonalVector(MetricMatrixDiagonal);

        var n = MetricMatrixDiagonal.Count;
        var dArr = MetricMatrixDiagonal.AsArray() ?? MetricMatrixDiagonal.ToArray();

        var allPositive = true;
        var allNegative = true;
        var nonDegenerate = true;

        // Single pass over the diagonal to decide the three flags.
        for (var i = 0; i < n; i++)
        {
            var d = dArr[i];
            if (d != 1d) allPositive = false;
            if (d != -1d) allNegative = false;
            if (d == 0d) nonDegenerate = false;
        }

        IsEuclidean = allPositive;
        IsPositiveDefinite = allPositive;
        IsNegativeDefinite = allNegative;
        IsDefinite = allPositive || allNegative;
        IsPseudoEuclidean = nonDegenerate;

        // Galilean: last entry 0 with all earlier entries +1. Minkowski: last entry −1 with all earlier entries +1.
        IsGalilean = n > 0 && dArr[n - 1] == 0d && IsPrefixAllOnes(dArr, n - 1);
        IsMinkowski = n > 0 && dArr[n - 1] == -1d && IsPrefixAllOnes(dArr, n - 1);

        Debug.Assert(IsValid());
        return;

        // <summary>Returns true when the first count entries of arr are all exactly +1.</summary>
        // <param name="arr">Diagonal values to test.</param>
        // <param name="count">How many leading entries to check.</param>
        // <returns>True when all checked entries equal +1 (vacuously true for count 0).</returns>
        static bool IsPrefixAllOnes(double[] arr, int count)
        {
            for (var i = 0; i < count; i++)
                if (arr[i] != 1d) return false;
            return true;
        }
    }

    /// <summary>
    /// Principal logarithm of an isometry of a degenerate diagonal metric that fixes the radical pointwise. The
    /// non-radical block gives the logarithm in the quotient metric, and the radical rows are solved from the coupling
    /// block. The method throws when the isometry does not fix the radical.
    /// </summary>
    /// <param name="rotor">Square isometry matrix A.</param>
    /// <returns>A metric-skew generator L of this space.</returns>
    /// <exception cref="InvalidOperationException">Thrown when a radical column of the rotor is not the corresponding basis vector.</exception>
    private RealMatrix LogOfRadicalFixingIsometry(RealMatrix rotor)
    {
        var dim = Dimensions;
        var eta = Eta;

        // Split the basis into non-radical and radical index lists.
        var nonRadical = new List<int>(dim);
        var radical = new List<int>(dim);
        for (var i = 0; i < dim; i++)
            (eta[i] != 0d ? nonRadical : radical).Add(i);

        var m = nonRadical.Count;
        var z = radical.Count;

        // Check that the radical columns of the rotor equal the basis vectors, within a tolerance scaled by the rotor size.
        var tolerance = MetricCheckTolerance * Math.Max(1.0, rotor.FrobeniusNorm());
        foreach (var r in radical)
            for (var i = 0; i < dim; i++)
            {
                var expected = i == r ? 1.0 : 0.0;
                if (!(Math.Abs(rotor[i, r] - expected) <= tolerance))
                    throw new InvalidOperationException(
                        "The isometry does not fix the radical (null) subspace pointwise; it has no bivector logarithm.");
            }

        var result = new DenseMatrix(dim, dim);
        if (m == 0)
            return result;

        // Restrict the rotor to the non-radical block, which is an isometry of the quotient metric.
        var quotientRotor = new DenseMatrix(m, m);
        for (var b = 0; b < m; b++)
            for (var a = 0; a < m; a++)
                quotientRotor[a, b] = rotor[nonRadical[a], nonRadical[b]];

        var quotientEta = new double[m];
        for (var a = 0; a < m; a++)
            quotientEta[a] = eta[nonRadical[a]];

        // Take the logarithm K of the quotient block in its own canonical space, and place it in the non-radical block.
        var quotientSpace = Canonical(quotientEta, Tolerances);
        var k = DenseMatrix.OfMatrix(quotientSpace.BivectorIsometryGeneratorMatrixFromRotorMatrix(quotientRotor));

        for (var b = 0; b < m; b++)
            for (var a = 0; a < m; a++)
                result[nonRadical[a], nonRadical[b]] = k[a, b];

        // No radical directions, so nothing else is needed.
        if (z == 0)
            return result;

        // W holds the coupling block A[Z, N] between the radical rows and the non-radical columns.
        var w = new DenseMatrix(z, m);
        for (var b = 0; b < m; b++)
            for (var c = 0; c < z; c++)
                w[c, b] = rotor[radical[c], nonRadical[b]];

        // If there is no coupling, the radical rows of the logarithm are zero.
        if (w.FrobeniusNorm() == 0.0)
            return result;

        // φ(K) = top-right m×m block of exp([[K, I], [0, 0]])
        var augmented = new DenseMatrix(2 * m, 2 * m);
        augmented.SetSubMatrix(0, 0, k);
        augmented.SetSubMatrix(0, m, DenseMatrix.CreateIdentity(m));

        var expAugmented = RealSchurMatrixFunctions.ExpViaPade(
            augmented,
            new RealSchurReduction.Config { Tolerance = Tolerances.Zero }
        );
        var phi = expAugmented.SubMatrix(0, m, m, m);

        // Solve ℓ·φ = W for the radical rows ℓ, using ℓ·φ = W ⇔ φᵀ·ℓᵀ = Wᵀ.
        var ell = phi.Transpose().Solve(w.Transpose()).Transpose();

        // Store the solved radical rows in the logarithm.
        for (var b = 0; b < m; b++)
            for (var c = 0; c < z; c++)
                result[radical[c], nonRadical[b]] = ell[c, b];

        return result;
    }

    /// <summary>
    /// Factors an isometry of this diagonal metric into a product of reflections in non-null normals. The input is
    /// the column-major isometry A, and the output is the list of normal vectors n₀, n₁, … such that
    /// A ≈ H(n₀)·H(n₁)·…, with H(n) = I − 2·n·(Mn)ᵀ / ⟨n, n⟩. The method throws when a column has no usable normal or
    /// when the radical is not fixed pointwise.
    /// </summary>
    /// <param name="a">Column-major entries of the isometry. The array is overwritten during the reduction.</param>
    /// <param name="eta">Diagonal of M, one entry per basis vector.</param>
    /// <param name="dim">Dimension of the space.</param>
    /// <returns>The normals, in the order in which they were applied.</returns>
    /// <exception cref="ArgumentException">Thrown when a is not finite.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the input is not an isometry, or does not fix the radical.</exception>
    internal static List<double[]> FactorizeIsometryIntoReflections(double[] a, double[] eta, int dim)
    {
        // Reject NaN and infinite entries up front.
        for (var i = 0; i < a.Length; i++)
            if (!double.IsFinite(a[i]))
                throw new ArgumentException("Matrix contains NaN or infinity.", nameof(a));

        // Process non-radical basis vectors first, then the radical ones. order lists the indices in that sequence.
        var order = new int[dim];
        var nonRadicalCount = 0;
        for (var i = 0; i < dim; i++)
            if (eta[i] != 0d) order[nonRadicalCount++] = i;

        var filled = nonRadicalCount;
        for (var i = 0; i < dim; i++)
            if (eta[i] == 0d) order[filled++] = i;

        var reflections = new List<double[]>(dim);
        // Scale-aware tolerances for "already aligned" and "numerically null".
        var alignTolerance = 8.0 * MachineEpsilon * dim;
        var nullTolerance = 64.0 * MachineEpsilon * dim;

        // Reduce each non-radical column, in order, so that it becomes the basis vector e_j.
        for (var t = 0; t < nonRadicalCount; t++)
        {
            var j = order[t];
            var colJ = j * dim;
            var vj = a[colJ + j];
            var etaJ = eta[j];

            // Sums over the not-yet-reduced rows: metric weight Σ η_i·v_i² and Euclidean weight Σ v_i².
            var tailMetric = 0.0;
            var tailEuclid = 0.0;
            for (var r = t + 1; r < dim; r++)
            {
                var i = order[r];
                var vi = a[colJ + i];
                var vi2 = vi * vi;
                tailEuclid += vi2;

                var d = eta[i];
                if (d > 0d) tailMetric += vi2;
                else if (d < 0d) tailMetric -= vi2;
            }

            // Head value chosen by sign so that the Householder-style step avoids cancellation.
            var dj = vj > 0.0 ? -etaJ * tailMetric / (vj + 1.0) : vj - 1.0;

            var diffEuclidSq = dj * dj + tailEuclid;
            var vNorm = Math.Sqrt(vj * vj + tailEuclid);

            // If the column is already e_j to working precision, record it exactly and skip reflections.
            if (Math.Sqrt(diffEuclidSq) <= alignTolerance * Math.Max(1.0, vNorm))
            {
                SnapColumnToUnit(a, dim, order, t);
                continue;
            }

            // Metric norm of the "difference" candidate n = (dj, tail) and of the "sum" candidate built with sj.
            var diffMetric = etaJ * dj * dj + tailMetric;

            var sj = vj < 0.0 ? -etaJ * tailMetric / (vj - 1.0) : vj + 1.0;
            var sumEuclidSq = sj * sj + tailEuclid;
            var sumMetric = etaJ * sj * sj + tailMetric;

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
                ApplyReflectionToActiveColumns(a, eta, dim, order, t, normal, Math.Sign(diffMetric));
                reflections.Add(normal);
            }
            else
            {
                // Two reflections: first in the sum normal, then in the coordinate vector e_j.
                var normal1 = BuildUnitNormal(a, dim, order, t, sj, sumMetric);
                ApplyReflectionToActiveColumns(a, eta, dim, order, t, normal1, Math.Sign(sumMetric));
                reflections.Add(normal1);

                var normal2 = new double[dim];
                normal2[j] = 1.0;
                ApplyReflectionToActiveColumns(a, eta, dim, order, t, normal2, etaJ);
                reflections.Add(normal2);
            }

            // Clean up rounding so column j is exactly e_j.
            SnapColumnToUnit(a, dim, order, t);
        }

        // Radical columns must already equal e_j after the reflections. Check this within a tolerance.
        var radicalTolerance = Math.Sqrt(MachineEpsilon);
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
        static void ApplyReflectionToActiveColumns(double[] values, double[] metric, int n, int[] order, int t, double[] normal, double normalMetricSq)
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
                    var d = metric[i];
                    if (d == 0d) continue;

                    var p = normal[i] * values[colOff + i];
                    overlap += d > 0d ? p : -p;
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
    /// <param name="eta">Diagonal of M.</param>
    /// <param name="dim">Dimension.</param>
    internal static void ProjectGeneratorInPlace(double[] values, double[] eta, int dim)
    {
        for (var j = 0; j < dim; j++)
        {
            var dj = eta[j];
            var colOffsetJ = j * dim;

            // A radical column is cleared, because L·e_r = 0 for a radical basis vector.
            if (dj == 0d)
            {
                Array.Clear(values, colOffsetJ, dim);
                continue;
            }

            // The diagonal of a non-radical column must be zero for metric-skew L.
            values[colOffsetJ + j] = 0d;

            // For each later row, replace the pair (L_ij, L_ji) by its metric-skew part.
            for (var i = j + 1; i < dim; i++)
            {
                var di = eta[i];
                if (di == 0d) continue;          // L[i,j] (radical row) is free; column i is cleared at its turn

                var idxIJ = colOffsetJ + i;
                var idxJI = i * dim + j;

                var skewVal = 0.5 * (values[idxIJ] * di - values[idxJI] * dj);
                values[idxIJ] = skewVal * di;
                values[idxJI] = -skewVal * dj;
            }
        }
    }

    /// <summary>
    /// Exponentiates a projected generator. A definite metric uses the skew-symmetric exponential, which is
    /// orthogonal. Any other metric uses a Padé approximant computed on the real Schur form.
    /// </summary>
    /// <param name="projected">Projected generator. It is changed in place for the definite case.</param>
    /// <param name="definite">True when the metric is definite.</param>
    /// <param name="tolerance">Tolerance passed to the exponential routine.</param>
    /// <returns>The matrix exp(projected).</returns>
    internal static RealMatrix ExpOfProjectedGenerator(DenseMatrix projected, bool definite, double tolerance)
    {
        if (definite)
        {
            // Make the matrix exactly skew before the skew-symmetric exponential.
            projected.EnforceSkewSymmetryInPlace();
            return projected.ExpOfSkewSymmetric(tolerance);
        }

        return RealSchurMatrixFunctions.ExpViaPade(
            projected,
            new RealSchurReduction.Config { Tolerance = tolerance }
        );
    }

    /// <summary>
    /// Factors an isometry into reflection normals. Column k of the result is the k-th normal, so the isometry equals
    /// H(column 0)·H(column 1)·…. The method returns null when the isometry is the identity, which needs no reflections.
    /// </summary>
    /// <param name="isometry">Isometry matrix. It is copied, so the caller's matrix is not changed.</param>
    /// <param name="eta">Diagonal of M.</param>
    /// <param name="dim">Dimension.</param>
    /// <returns>A dim × k matrix of normals, or null when no reflections are needed.</returns>
    internal static DenseMatrix? FactorizeIsometryToNormals(RealMatrix isometry, double[] eta, int dim)
    {
        // Work on a copy, since the factorisation overwrites its input.
        var current = DenseMatrix.OfMatrix(isometry);
        var reflections = FactorizeIsometryIntoReflections(current.Values, eta, dim);

        if (reflections.Count == 0)
            return null;

        // Pack the normals as columns of one matrix.
        var normals = new DenseMatrix(dim, reflections.Count);
        for (var k = 0; k < reflections.Count; k++)
            Array.Copy(reflections[k], 0, normals.Values, k * dim, dim);

        return normals;
    }

    /// <summary>Projects the generator and exponentiates it, using a zero tolerance.</summary>
    /// <param name="generator">Generator L. It is copied, so the caller's matrix is not changed.</param>
    /// <returns>The matrix exp(projection of L).</returns>
    internal RealMatrix ExpOfGeneratorCore(RealMatrix generator)
    {
        // Copy the generator, project it onto metric-skew matrices, then exponentiate.
        var projected = DenseMatrix.OfMatrix(generator);
        ProjectGeneratorInPlace(projected.Values, Eta, Dimensions);
        return ExpOfProjectedGenerator(projected, IsDefinite, Tolerances.Zero);
    }

    /// <summary>Builds a similitude from an isometry that is already known to be valid, with the given scale.</summary>
    /// <param name="isometry">Isometry matrix. It must already satisfy AᵀMA = M.</param>
    /// <param name="scale">Scale s of the similitude.</param>
    /// <returns>The similitude with the factorised normals, or the identity similitude when no reflections are needed.</returns>
    internal CanonicalSimilitude SimilitudeFromIsometryCore(RealMatrix isometry, double scale)
    {
        var normals = FactorizeIsometryToNormals(isometry, Eta, Dimensions);
        return normals is null ? IdentitySimilitude(scale) : new CanonicalSimilitude(this, normals, scale);
    }

    /// <summary>
    /// Returns the identity matrix as the metric coordinate transform when the metric is positive definite, and null
    /// otherwise.
    /// </summary>
    /// <returns>A diagonal identity matrix when positive definite, or null.</returns>
    protected internal override RealMatrix? GetMetricCoordinateTransform()
        => IsPositiveDefinite ? RealMatrix.Build.DiagonalIdentity(Dimensions) : null;

    /// <summary>
    /// Tests whether a matrix is an isometry of this space that also lies in the image of the exponential map. For a
    /// definite metric it checks det &gt; 0 and then calls the core test. For a degenerate metric it checks that the
    /// radical is fixed pointwise and that the non-radical block has the right sign pattern before calling the core test.
    /// </summary>
    /// <param name="isometry">Square matrix to test.</param>
    /// <returns>True when the matrix passes the exponential-image tests, otherwise false.</returns>
    /// <exception cref="ArgumentNullException">Thrown when isometry is null.</exception>
    protected internal override bool IsIsometryInExpImage(RealMatrix isometry)
    {
        ArgumentNullException.ThrowIfNull(isometry);

        // Definite case: the core test is applied directly.
        if (IsDefinite)
            return IsIsometryInExpImageCore(isometry, definite: true);

        // Shape check for the degenerate and indefinite cases.
        var n = Dimensions;
        if (isometry.RowCount != n || isometry.ColumnCount != n)
            return false;

        var eta = Eta;
        var a = QuadraticSpacesUtils.ColumnMajorValuesOf(isometry);
        var tol = MetricCheckTolerance;

        // Sort the basis vectors into positive, negative and radical groups.
        var positive = new List<int>(n);
        var negative = new List<int>(n);

        for (var r = 0; r < n; r++)
        {
            if (eta[r] > 0d) { positive.Add(r); continue; }
            if (eta[r] < 0d) { negative.Add(r); continue; }

            // Radical basis vector: its column must equal e_r to within a relative tolerance.
            var offset = r * n;
            var deviationSq = 0.0;
            var normSq = 0.0;
            for (var i = 0; i < n; i++)
            {
                var x = a[offset + i];
                normSq += x * x;
                var d = i == r ? x - 1.0 : x;
                deviationSq += d * d;
            }

            if (!(Math.Sqrt(deviationSq) <= tol * Math.Max(1.0, Math.Sqrt(normSq))))
                return false;
        }

        // Only one sign is present among the non-radical basis vectors: the quotient is definite, so the test is det > 0.
        if (positive.Count == 0 || negative.Count == 0)
        {
            var nonRadical = positive.Count == 0 ? negative : positive;
            return nonRadical.Count == 0 || SubmatrixDeterminant(a, n, nonRadical) > 0.0;
        }

        // Indefinite quotient: the positive and negative principal blocks must both have positive determinant.
        if (!(SubmatrixDeterminant(a, n, positive) > 0.0) || !(SubmatrixDeterminant(a, n, negative) > 0.0))
            return false;

        // Remaining checks are delegated to the shared core.
        return IsIsometryInExpImageCore(isometry, definite: false);
    }

    /// <summary>Exponentiates a generator through the shared projection and exponential core.</summary>
    /// <param name="generator">Generator L.</param>
    /// <returns>The matrix exp of the projected generator.</returns>
    protected internal override RealMatrix ExpOfIsometryGeneratorCore(RealMatrix generator)
        => ExpOfGeneratorCore(generator);

    /// <summary>Returns true when every diagonal entry is 0, +1 or −1.</summary>
    /// <returns>True when the diagonal is valid for a canonical space.</returns>
    public sealed override bool IsValid()
    {
        var arr = MetricMatrixDiagonal.AsArray() ?? MetricMatrixDiagonal.ToArray();
        for (var i = 0; i < arr.Length; i++)
        {
            var v = arr[i];
            if (v != 0d && v != 1d && v != -1d) return false;
        }
        return true;
    }

    /// <summary>Returns true when the other space has the same dimension and the same diagonal entries.</summary>
    /// <param name="metric">The space to compare with.</param>
    /// <returns>True when both diagonals are equal entry by entry.</returns>
    public override bool IsSameMetric(CanonicalQuadraticSpace metric)
    {
        if (ReferenceEquals(this, metric)) return true;
        if (Dimensions != metric.Dimensions) return false;

        var diagArr = MetricMatrixDiagonal.AsArray() ?? MetricMatrixDiagonal.ToArray();
        var otherDiagArr = metric.MetricMatrixDiagonal.AsArray() ?? metric.MetricMatrixDiagonal.ToArray();

        // Compare the diagonals entry by entry.
        for (var i = 0; i < Dimensions; i++)
            if (diagArr[i] != otherDiagArr[i])
                return false;

        return true;
    }

    /// <summary>Returns a copy of the diagonal of M.</summary>
    /// <returns>A new vector holding the diagonal entries.</returns>
    public override RealVector GetMetricMatrixDiagonal()
    {
        return MetricMatrixDiagonal.Clone();
    }

    /// <summary>Returns entry (i, j) of M, which is the diagonal value when i = j and zero otherwise.</summary>
    /// <param name="i">Row index, from 0 to Dimensions − 1.</param>
    /// <param name="j">Column index, from 0 to Dimensions − 1.</param>
    /// <returns>The entry of M at (i, j).</returns>
    /// <exception cref="IndexOutOfRangeException">Thrown when i or j is outside the valid range.</exception>
    public override double MetricMatrixItem(int i, int j)
    {
        return i < 0 || i >= Dimensions || j < 0 || j >= Dimensions
            ? throw new IndexOutOfRangeException()
            : i == j ? MetricMatrixDiagonal[i] : 0;
    }

    /// <summary>Returns the diagonal entry η at position i.</summary>
    /// <param name="i">Index of the basis vector.</param>
    /// <returns>The value η_i.</returns>
    public override double MetricMatrixDiagonalItem(int i)
    {
        return MetricMatrixDiagonal[i];
    }

    /// <summary>
    /// Computes the metric-weighted vector Mv, which multiplies each coordinate of v by its diagonal entry. For the
    /// Euclidean case this is a plain copy of v.
    /// </summary>
    /// <param name="vector">The vector v.</param>
    /// <returns>A new vector Mv.</returns>
    public override RealVector GetMetricWeightedVector(RealVector vector)
    {
        if (IsEuclidean) return vector.Clone();

        if (vector is DenseVector denseV)
        {
            var dim = denseV.Count;
            var result = (DenseVector)DenseVector.Build.Dense(dim);
            var resultArr = result.Values;
            var vArr = denseV.Values;
            var dArr = MetricMatrixDiagonal.AsArray() ?? MetricMatrixDiagonal.ToArray();

            // Process full SIMD-width blocks first, then handle the remaining tail one element at a time.
            var vecSize = System.Numerics.Vector<double>.Count;
            var limit = dim - dim % vecSize;

            for (var i = 0; i < limit; i += vecSize)
            {
                var v = new System.Numerics.Vector<double>(vArr, i);
                var d = new System.Numerics.Vector<double>(dArr, i);
                (v * d).CopyTo(resultArr, i);
            }
            for (var i = limit; i < dim; i++)
                resultArr[i] = vArr[i] * dArr[i];

            return result;
        }

        // Generic path for any other vector type.
        return vector.PointwiseMultiply(MetricMatrixDiagonal);
    }

    /// <summary>
    /// Computes M·Q for a matrix Q whose columns are vectors. Each row r is multiplied by η_r, so a zero row stays
    /// zero and a −1 row changes sign.
    /// </summary>
    /// <param name="columnVectorMatrix">Matrix Q with Dimensions rows, one column per vector.</param>
    /// <returns>A new matrix M·Q.</returns>
    /// <exception cref="ArgumentException">Thrown when the row count of Q does not match the dimension.</exception>
    public override RealMatrix GetMetricWeightedColumnVectors(RealMatrix columnVectorMatrix)
    {
        if (columnVectorMatrix.RowCount != Dimensions)
            throw new ArgumentException($"Matrix row count ({columnVectorMatrix.RowCount}) must match metric dimensions ({Dimensions}).");

        if (IsEuclidean) return columnVectorMatrix.Clone();

        var mQArray = columnVectorMatrix.AsColumnMajorArray();
        var dArray = MetricMatrixDiagonal.AsArray() ?? MetricMatrixDiagonal.ToArray();

        // Fast path for column-major storage: scale each row of each column by its η.
        if (mQArray != null && dArray != null)
        {
            var rows = columnVectorMatrix.RowCount;
            var cols = columnVectorMatrix.ColumnCount;

            var result = DenseMatrix.Build.Dense(rows, cols);
            var resultArray = result.AsColumnMajorArray();

            for (var c = 0; c < cols; c++)
            {
                var colOffset = c * rows;
                for (var r = 0; r < rows; r++)
                {
                    var d = dArray[r];
                    resultArray[colOffset + r] = d == 0 ? 0 : (d > 0 ? mQArray[colOffset + r] : -mQArray[colOffset + r]);
                }
            }
            return result;
        }

        // Fallback for matrices that do not expose column-major storage: edit a copy row by row.
        var mQ = columnVectorMatrix.Clone();
        for (var i = 0; i < Dimensions; i++)
        {
            var s = MetricMatrixDiagonal[i];
            // A +1 row is unchanged.
            if (s == 1d) continue;
            // A zero row is cleared.
            if (s == 0d)
            {
                for (var j = 0; j < mQ.ColumnCount; j++)
                    mQ[i, j] = 0d;
                continue;
            }
            // A −1 row changes sign.
            for (var j = 0; j < mQ.ColumnCount; j++)
                mQ[i, j] = -mQ[i, j];
        }
        return mQ;
    }

    /// <summary>Returns the squared norm ⟨v, v⟩, which can be negative or zero in an indefinite space.</summary>
    /// <param name="v">The vector.</param>
    /// <returns>The value of ⟨v, v⟩.</returns>
    public override double NormSquared(RealVector v)
        => InnerProduct(v, v);

    /// <summary>
    /// Computes the inner product ⟨u, v⟩ = Σ η_i·u_i·v_i. Definite metrics use the deterministic fixed-order kernel:
    /// every term has the same sign, so it is already accurate and stays bit-identical to the Euclidean and Sylvester
    /// kernels. Indefinite or degenerate mixed-sign metrics use the compensated kernel, because the sum cancels near
    /// the null cone. There the fixed-order kernel has an absolute error of about eps·Σ|u_i·v_i|, which can be far
    /// larger than the result.
    /// </summary>
    /// <param name="u">First vector. Its length must equal Dimensions.</param>
    /// <param name="v">Second vector. Its length must equal Dimensions.</param>
    /// <returns>The inner product of u and v.</returns>
    /// <exception cref="ArgumentNullException">Thrown when u or v is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the length of u or v differs from Dimensions.</exception>
    public override double InnerProduct(RealVector u, RealVector v)
    {
        ArgumentNullException.ThrowIfNull(u);
        ArgumentNullException.ThrowIfNull(v);

        // Check both lengths before reading any data.
        var n = Dimensions;
        if (u.Count != n || v.Count != n)
            throw new ArgumentException("Vector dimension mismatch.");

        var ua = QuadraticSpacesUtils.ValuesOf(u);
        var va = QuadraticSpacesUtils.ValuesOf(v);

        // Dot(a, b) == DiagonalDot(a, b, 1) bit for bit; the Euclidean branch is only a shortcut.
        if (IsEuclidean)
            return QuadraticSpacesUtils.Dot(ua, va);

        return IsDefinite
            ? QuadraticSpacesUtils.DiagonalDot(ua, va, Eta)
            : QuadraticSpacesUtils.DiagonalDot2(ua, va, Eta);
    }

    /// <summary>
    /// Computes the squared distance ⟨u − v, u − v⟩ in this metric. Definite metrics form u − v and use the fixed-order
    /// kernel, as before. Mixed-sign metrics use the compensated kernel. It keeps the rounding error of each difference
    /// u_i − v_i and of each square, which would otherwise dominate the result near the null cone.
    /// </summary>
    /// <param name="u">First point. Its length must equal Dimensions.</param>
    /// <param name="v">Second point. Its length must equal Dimensions.</param>
    /// <returns>The metric squared distance between u and v.</returns>
    /// <exception cref="ArgumentNullException">Thrown when u or v is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the length of u or v differs from Dimensions.</exception>
    public override double DistanceSquared(RealVector u, RealVector v)
    {
        ArgumentNullException.ThrowIfNull(u);
        ArgumentNullException.ThrowIfNull(v);

        // Check both lengths before reading any data.
        var n = Dimensions;
        if (u.Count != n || v.Count != n)
            throw new ArgumentException("Vector dimension mismatch.");

        var ua = QuadraticSpacesUtils.ValuesOf(u);
        var va = QuadraticSpacesUtils.ValuesOf(v);

        if (!IsDefinite)
            return QuadraticSpacesUtils.DiagonalDistanceSquared2(ua, va, Eta);

        // Use stack memory for small dimensions and the heap otherwise. The buffer holds u − v.
        Span<double> w = n <= QuadraticSpacesUtils.StackAllocThreshold ? stackalloc double[n] : new double[n];
        QuadraticSpacesUtils.Difference(ua, va, w);

        return IsEuclidean
            ? QuadraticSpacesUtils.Dot(w, w)
            : QuadraticSpacesUtils.DiagonalDot(w, w, Eta);
    }

    /// <summary>Creates the scalar subspace of this space. Its basis has no vectors, and the weight is stored with it.</summary>
    /// <param name="weight">Weight of the subspace element.</param>
    /// <returns>A canonical subspace with an empty basis.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override CanonicalSubspace Scalar(double weight = 1)
    {
        return new CanonicalSubspace(this, RealMatrix.Build.Dense(Dimensions, 0), weight, true);
    }

    /// <summary>Creates the pseudoscalar of this space, whose basis is the identity matrix, so it spans the whole space.</summary>
    /// <param name="weight">Weight of the pseudoscalar.</param>
    /// <returns>A canonical subspace spanned by all coordinate vectors.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override CanonicalSubspace Pseudoscalar(double weight = 1)
    {
        return new CanonicalSubspace(this, DenseMatrix.CreateIdentity(Dimensions), weight, true);
    }

    /// <summary>Creates a subspace of this space from the columns of a basis matrix.</summary>
    /// <param name="basisVectors">Matrix whose columns are the basis vectors.</param>
    /// <param name="weight">Weight of the subspace element.</param>
    /// <param name="assumeOrthonormal">When true, the basis is taken to be already orthonormal and is not re-checked.</param>
    /// <returns>A canonical subspace built from the basis.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override CanonicalSubspace Subspace(RealMatrix basisVectors, double weight = 1, bool assumeOrthonormal = false)
    {
        return new CanonicalSubspace(this, basisVectors, weight, assumeOrthonormal);
    }

    /// <summary>Wraps a bivector coefficient matrix C in a bivector of this space.</summary>
    /// <param name="coefficientMatrix">Ordinary skew-symmetric coefficient matrix C.</param>
    /// <returns>A canonical bivector with those coefficients.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override CanonicalBivector BivectorFromCoefficientsMatrix(RealMatrix coefficientMatrix)
    {
        return new CanonicalBivector(this, coefficientMatrix);
    }

    /// <summary>
    /// Converts a bivector coefficient matrix C into the generator L = C·M, so that L_ij = C_ij·η_j. Columns with
    /// η = 0 become zero. Sparse and dense inputs are handled separately.
    /// </summary>
    /// <param name="bivector">Square coefficient matrix C.</param>
    /// <returns>The generator L, as a sparse or dense matrix matching the input type.</returns>
    public override RealMatrix BivectorIsometryGeneratorFromCoefficientsMatrix(RealMatrix bivector)
    {
        // Sparse input: copy only the stored entries, scaling each by the η of its column.
        if (bivector is SparseMatrix sparseCoeff)
        {
            var matrixL = new SparseMatrix(Dimensions, Dimensions);
            foreach (var (i, j, value) in sparseCoeff.EnumerateIndexed())
            {
                var mj = MetricMatrixDiagonal[j];
                if (mj != 0d)
                    matrixL[i, j] = mj == 1d ? value : -value;
            }
            return matrixL;
        }

        // Dense input with direct column-major access.
        var denseMatrixL = (DenseMatrix)DenseMatrix.Build.Dense(Dimensions, Dimensions);
        var valuesL = denseMatrixL.Values;
        var dArr = MetricMatrixDiagonal.AsArray() ?? MetricMatrixDiagonal.ToArray();

        if (bivector is DenseMatrix coeffMatrix)
        {
            var coeffValues = coeffMatrix.Values;
            var dim = Dimensions;

            // Column j is copied with sign η_j, and columns with η_j = 0 stay zero.
            for (var j = 0; j < dim; j++)
            {
                var mj = dArr[j];
                if (mj == 0d) continue;

                var colOffset = j * dim;
                if (mj == 1d)
                {
                    for (var i = 0; i < dim; i++)
                        valuesL[colOffset + i] = coeffValues[colOffset + i];
                }
                else
                {
                    for (var i = 0; i < dim; i++)
                        valuesL[colOffset + i] = -coeffValues[colOffset + i];
                }
            }
        }
        else
        {
            // Generic matrix type: read entries through the indexer.
            var dim = Dimensions;
            for (var j = 0; j < dim; j++)
            {
                var mj = dArr[j];
                if (mj == 0d) continue;

                for (var i = 0; i < dim; i++)
                    denseMatrixL[i, j] = mj == 1d ? bivector[i, j] : -bivector[i, j];
            }
        }

        return denseMatrixL;
    }

    /// <summary>
    /// Projects a generator L onto bivector coefficients C, using C_ij = ½(η_j·L_ij − η_i·L_ji) for non-radical
    /// pairs. Pairs with a radical index are set from the single free entry that L still carries. A radical–radical
    /// pair is zero because L does not encode it.
    /// </summary>
    /// <param name="bivector">Square generator matrix L.</param>
    /// <returns>The skew-symmetric coefficient matrix C.</returns>
    /// <exception cref="ArgumentNullException">Thrown when bivector is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the matrix is not square of the space dimension.</exception>
    public override RealMatrix BivectorCoefficientsFromIsometryGeneratorMatrix(RealMatrix bivector)
    {
        ArgumentNullException.ThrowIfNull(bivector);

        var n = Dimensions;
        if (bivector.RowCount != n || bivector.ColumnCount != n)
            throw new ArgumentException("Matrix must be square and match the metric space dimensions.", nameof(bivector));

        var eta = Eta;
        var l = QuadraticSpacesUtils.ColumnMajorValuesOf(bivector);
        var result = new DenseMatrix(n, n);
        var c = result.Values;

        // Fill the strict lower triangle, then mirror it with a sign change so that C is skew-symmetric.
        for (var j = 0; j < n; j++)
        {
            var ej = eta[j];
            for (var i = 0; i < j; i++)
            {
                var ei = eta[i];
                double cij;

                if (ei != 0d && ej != 0d)
                    cij = 0.5 * (ej * l[j * n + i] - ei * l[i * n + j]);
                else if (ej != 0d)
                    cij = ej * l[j * n + i];          // i radical: row i of L is free and carries C_ij
                else if (ei != 0d)
                    cij = -ei * l[i * n + j];         // j radical: L_ji = C_ji·η_i
                else
                    cij = 0d;                         // radical–radical: not encoded in L

                c[j * n + i] = cij;
                c[i * n + j] = -cij;
            }
        }

        return result;
    }

    /// <summary>
    /// Computes the bivector generator L = log(rotor) for a rotor matrix. The method uses a matrix logarithm for
    /// definite metrics, a radical-fixing logarithm for degenerate metrics, and a metric-orthogonal logarithm
    /// followed by projection for non-degenerate indefinite metrics.
    /// </summary>
    /// <param name="rotor">Square isometry matrix whose logarithm is wanted.</param>
    /// <returns>A metric-skew generator L.</returns>
    /// <exception cref="ArgumentNullException">Thrown when rotor is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the rotor is not square of the space dimension.</exception>
    public override RealMatrix BivectorIsometryGeneratorMatrixFromRotorMatrix(RealMatrix rotor)
    {
        ArgumentNullException.ThrowIfNull(rotor);

        var dim = Dimensions;
        if (rotor.RowCount != dim || rotor.ColumnCount != dim)
            throw new ArgumentException("Rotor matrix must be square and match the space dimensions.", nameof(rotor));

        // Definite metric: the logarithm of an orthogonal matrix is skew, so enforce that exactly.
        if (IsPositiveDefinite || IsNegativeDefinite)
        {
            var log = rotor.LogOfOrthogonal(Tolerances.Zero);
            log.EnforceSkewSymmetryInPlace();
            return log;
        }

        // Degenerate metric: use the logarithm that acts on the non-radical block.
        if (!IsPseudoEuclidean)
            return LogOfRadicalFixingIsometry(rotor);

        // Non-degenerate indefinite metric: take a metric-orthogonal logarithm first.
        var matrixL = rotor.LogOfMetricOrthogonal(MetricMatrixDiagonal, IsPositiveDefinite, Tolerances.Rank);
        var source = matrixL as DenseMatrix ?? DenseMatrix.OfMatrix(matrixL);
        var lValues = source.Values;

        var projected = new DenseMatrix(dim, dim);
        var pValues = projected.Values;
        var eta = Eta;

        // Project the logarithm onto metric-skew matrices. Columns with η = 0 are left at zero.
        for (var j = 0; j < dim; j++)
        {
            var ej = eta[j];
            if (ej == 0d) continue;

            var colOffset = j * dim;
            for (var i = 0; i < dim; i++)
            {
                var ei = eta[i];
                var lij = lValues[colOffset + i];

                pValues[colOffset + i] = ei == 0d
                    ? lij
                    : 0.5 * (lij - ei * ej * lValues[i * dim + j]);
            }
        }

        return projected;
    }

    /// <summary>Creates a similitude of this space from its normal vectors (one per column) and its scale factor.</summary>
    /// <param name="normalVectors">Matrix whose columns are the normals of the reflections.</param>
    /// <param name="scalingFactor">Scale s of the similitude.</param>
    /// <returns>The similitude s·H(n₀)·H(n₁)·….</returns>
    public override CanonicalSimilitude Similitude(RealMatrix normalVectors, double scalingFactor = 1)
    {
        return new CanonicalSimilitude(this, normalVectors, scalingFactor);
    }

    /// <summary>
    /// Builds a similitude from a bivector coefficient matrix C. The method checks that C is skew-symmetric, converts
    /// it to the generator L = C·M, exponentiates L, and factors the result into reflections. The scale is 1.
    /// </summary>
    /// <param name="bivector">Square skew-symmetric coefficient matrix C.</param>
    /// <returns>The similitude whose linear map is exp(C·M), with scale 1.</returns>
    /// <exception cref="ArgumentNullException">Thrown when bivector is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the shape is wrong or the matrix is not skew-symmetric.</exception>
    public override CanonicalSimilitude SimilitudeFromBivectorCoefficientsMatrix(RealMatrix bivector)
    {
        ArgumentNullException.ThrowIfNull(bivector);

        // Shape check against this space's dimension.
        var dim = Dimensions;
        if (bivector.RowCount != dim || bivector.ColumnCount != dim)
            throw new ArgumentException("Bivector matrix must match the space dimensions.", nameof(bivector));

        // Check skew-symmetry with a relative test, then symmetrise the copy so later steps see an exact skew matrix.
        var coefficients = DenseMatrix.OfMatrix(bivector);
        if (!QuadraticSpacesUtils.IsNearSkewSymmetric(coefficients.Values, dim, Tolerances.Zero))
            throw new ArgumentException("Input matrix is not skew-symmetric", nameof(bivector));

        coefficients.EnforceSkewSymmetryInPlace();

        // Turn the coefficients into the metric-skew generator L = C·M, then exponentiate and factor.
        var generator = BivectorIsometryGeneratorFromCoefficientsMatrix(coefficients);
        return SimilitudeFromIsometryCore(ExpOfGeneratorCore(generator), 1.0);
    }

    /// <summary>
    /// Computes a bivector isometry from a metric-skew generator L. The method checks the shape and the metric-skew
    /// condition, then exponentiates the generator and converts the result into a similitude with scale 1.
    /// </summary>
    /// <param name="bivector">A square matrix L with ML + LᵀM = 0 (metric-skew), matching this space's dimension.</param>
    /// <returns>The similitude whose linear map is exp(L), with scale 1.</returns>
    /// <exception cref="ArgumentNullException">Thrown when bivector is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the matrix is not square of the right size, or is not metric-skew.</exception>
    public override CanonicalSimilitude SimilitudeFromBivectorIsometryGeneratorMatrix(RealMatrix bivector)
    {
        ArgumentNullException.ThrowIfNull(bivector);

        // Shape check against this space's dimension.
        var dim = Dimensions;
        if (bivector.RowCount != dim || bivector.ColumnCount != dim)
            throw new ArgumentException("Matrix must be square and match the metric space dimensions.", nameof(bivector));

        // Reject any input that is not metric-skew before exponentiating it.
        if (!IsMetricSkewSymmetric(bivector))
            throw new ArgumentException("Matrix is not a bivector isometry generator (metric skew-symmetric) of this space.", nameof(bivector));

        // Exponentiate the projected generator and factor the resulting isometry into reflections.
        return SimilitudeFromIsometryCore(ExpOfGeneratorCore(bivector), 1.0);
    }

    /// <summary>
    /// Builds a similitude from a matrix that is checked to be a metric isometry. The scale must be finite. The
    /// matrix is factorised into reflections when it is valid.
    /// </summary>
    /// <param name="matrix">Square matrix A that should satisfy AᵀMA = M.</param>
    /// <param name="scale">Scale s of the similitude. Must be finite.</param>
    /// <returns>The similitude whose linear map is s·A.</returns>
    /// <exception cref="ArgumentNullException">Thrown when matrix is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the shape is wrong, the scale is not finite, or the matrix is not a metric isometry.</exception>
    public override CanonicalSimilitude SimilitudeFromIsometryMatrix(RealMatrix matrix, double scale)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        // Shape check.
        var dim = Dimensions;
        if (matrix.RowCount != dim || matrix.ColumnCount != dim)
            throw new ArgumentException("Matrix must be square and match the metric space dimensions.", nameof(matrix));

        if (!double.IsFinite(scale))
            throw new ArgumentException("Scaling factor must be finite.", nameof(scale));

        // Verify the isometry condition before factorising.
        if (!IsMetricIsometry(matrix))
            throw new ArgumentException("Matrix is not a metric isometry of this space.", nameof(matrix));

        return SimilitudeFromIsometryCore(matrix, scale);
    }

    /// <summary>Returns the generalized eigenspaces of a linear map, keyed by complex eigenvalue. This forwards to the base computation.</summary>
    /// <param name="linearMap">Square matrix whose invariant eigenspaces are wanted.</param>
    /// <returns>A dictionary from each eigenvalue to its canonical subspace.</returns>
    public override Dictionary<Complex, CanonicalSubspace> GetInvariantEigenspaces(RealMatrix linearMap)
    {
        return GetGeneralizedEigenspaces(linearMap);
    }

    /// <summary>Generates a random metric-skew generator L for this space, with entries drawn from the given range.</summary>
    /// <param name="randomGenerator">Source of random numbers.</param>
    /// <param name="minValue">Lower bound of the sampled entries.</param>
    /// <param name="maxValue">Upper bound of the sampled entries.</param>
    /// <returns>A random matrix L with ML + LᵀM = 0.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealMatrix RandomBivectorIsometryGeneratorMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)
    {
        return randomGenerator.GetMathNetRealMetricSkewSymmetricDenseMatrix(MetricMatrixDiagonal, minValue, maxValue);
    }

    /// <summary>Generates a random isometry A of this space, with AᵀMA = M, using the default random source.</summary>
    /// <returns>A random metric-orthogonal matrix.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealMatrix RandomOrthonormalMatrix()
    {
        return MathNetNumericsRandomMatrixUtils.GetRandomMetricOrthogonalMatrix(MetricMatrixDiagonal);
    }

    /// <summary>Generates a random isometry A of this space, with AᵀMA = M, using the given random source.</summary>
    /// <param name="randomGenerator">Source of random numbers.</param>
    /// <param name="minValue">Lower bound used by the generator.</param>
    /// <param name="maxValue">Upper bound used by the generator.</param>
    /// <returns>A random metric-orthogonal matrix.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealMatrix RandomOrthonormalMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)
    {
        return randomGenerator.GetMathNetMetricOrthogonalMatrix(MetricMatrixDiagonal);
    }

    /// <summary>Converts this space to a Sylvester space with the given orthogonal matrix Q, or with the identity when Q is null.</summary>
    /// <param name="orthogonalMatrix">Orthogonal matrix Q, or null to use the identity.</param>
    /// <returns>The Sylvester space built from this metric and Q.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override SylvesterQuadraticSpace ToSylvesterSpace(RealMatrix? orthogonalMatrix = null)
    {
        if (orthogonalMatrix is null)
            return SylvesterQuadraticSpace.Sylvester(this, RealMatrix.Build.DiagonalIdentity(Dimensions));
        return SylvesterQuadraticSpace.Sylvester(this, orthogonalMatrix);
    }
}
