using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;

/// <summary>
/// The set of numerical tolerances used by the numerical linear algebra routines.
/// <para>
/// Each tolerance is stored as an unscaled "base" value; the effective tolerance seen by
/// callers is base·Scale, where Scale = √n (n = number of dimensions, never below 1). The √n
/// factor models the expected growth √n of accumulated random rounding errors over n
/// coordinate operations, so the same base values stay statistically meaningful at any
/// dimension. The record is immutable: <see cref="SetScale"/> and <see cref="SetDimensions"/>
/// return modified copies.</para>
/// </summary>
public sealed record NumericalLinearAlgebraTolerances
{
    /// <summary>Double-precision machine epsilon 2⁻⁵². It scales the rounding-based tolerances of the space.</summary>
    private const double BaseMachineEpsilon = 2.220446049250313e-16;
    
    
    /// <summary>
    /// Dimension scale √n, never below 1 (so that n = 0, 1 leave tolerances unchanged).
    /// This is the expected growth factor of accumulated rounding errors over n
    /// independent coordinate roundings (√n for random-walk error accumulation).
    /// </summary>
    /// <param name="dimensions">The number of dimensions n; must be ≥ 0.</param>
    /// <returns>max(1, √n).</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when n &lt; 0.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double GetDimensionScale(int dimensions)
    {
        return dimensions < 0
            ? throw new ArgumentOutOfRangeException(nameof(dimensions), dimensions, "The number of dimensions must be non-negative.")
            : Math.Max(1.0, Math.Sqrt(dimensions));
    }

    /// <summary>
    /// Creates tolerances from a single zero tolerance; the remaining base values are derived
    /// from it with fixed factors. The dimension scale is √n.
    /// </summary>
    /// <param name="dimensions">The number of dimensions n, n ≥ 0.</param>
    /// <param name="zeroTolerance">Base zero tolerance: the magnitude below which a scalar is
    /// treated as 0. All other base tolerances are multiples of this value.</param>
    /// <returns>A new <see cref="NumericalLinearAlgebraTolerances"/> instance.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NumericalLinearAlgebraTolerances FromDimensions(int dimensions, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        // Base values derived from the single zero tolerance:
        // equivalence = rank = 100·zero, convergence = geometric = 10⁴·zero
        return FromDimensions(
            dimensions,
            zeroTolerance,
            100 * zeroTolerance,
            10000 * zeroTolerance,
            10000 * zeroTolerance,
            100 * zeroTolerance
        );
    }

    /// <summary>
    /// Creates tolerances with full control over every base value. The dimension scale is √n.
    /// </summary>
    /// <param name="dimensions">The number of dimensions n, n ≥ 0.</param>
    /// <param name="zero">Base zero tolerance (below base·√n a scalar counts as 0).</param>
    /// <param name="equivalence">Base equivalence tolerance for comparing two scalars.</param>
    /// <param name="convergence">Base convergence tolerance for iterative solvers.</param>
    /// <param name="geometric">Base tolerance for geometric predicates (orthogonality, projections).</param>
    /// <param name="rank">Base tolerance for rank determination (SVD / eigenvalue thresholds).</param>
    /// <returns>A new <see cref="NumericalLinearAlgebraTolerances"/> instance.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NumericalLinearAlgebraTolerances FromDimensions(int dimensions, double zero, double equivalence, double convergence, double geometric, double rank)
    {
        // Effective tolerances = base·√n via GetDimensionScale(dimensions)
        return new NumericalLinearAlgebraTolerances(
            zero,
            equivalence,
            convergence,
            geometric,
            rank,
            GetDimensionScale(dimensions)
        );
    }

    /// <summary>Base (unscaled) zero tolerance: below base·Scale a scalar is treated as 0.</summary>
    private readonly double _baseZero;

    /// <summary>Base (unscaled) equivalence tolerance for scalar comparisons.</summary>
    private readonly double _baseEquivalence;

    /// <summary>Base (unscaled) convergence tolerance for iterative solvers.</summary>
    private readonly double _baseConvergence;

    /// <summary>Base (unscaled) tolerance for geometric predicates (orthogonality, projections).</summary>
    private readonly double _baseGeometric;

    /// <summary>Base (unscaled) tolerance for rank determination (SVD / eigenvalue thresholds).</summary>
    private readonly double _baseRank;

    /// <summary>
    /// Dimension scale factor √n (finite and &gt; 0); every effective tolerance is
    /// base·Scale. Never below 1 so that n = 0, 1 leave the base values unchanged.
    /// </summary>
    public double Scale { get; }

    /// <summary>Effective zero tolerance = _baseZero·Scale: magnitudes below it count as 0.</summary>
    public double Zero => _baseZero * Scale;

    /// <summary>Effective equivalence tolerance = _baseEquivalence·Scale for scalar comparisons.</summary>
    public double Equivalence => _baseEquivalence * Scale;

    /// <summary>Effective convergence tolerance = _baseConvergence·Scale for iterative solvers.</summary>
    public double Convergence => _baseConvergence * Scale;

    /// <summary>Effective geometric tolerance = _baseGeometric·Scale for geometric predicates.</summary>
    public double Geometric => _baseGeometric * Scale;

    /// <summary>Effective rank tolerance = _baseRank·Scale for rank determination.</summary>
    public double Rank => _baseRank * Scale;

    /// <summary>
    /// Constructs a tolerance set from the five base values and a scale. Every base tolerance
    /// must be finite and ≥ 0, the scale must be finite and &gt; 0, and every product base·scale
    /// must be finite.
    /// </summary>
    /// <param name="zero">Base zero tolerance.</param>
    /// <param name="equivalence">Base equivalence tolerance.</param>
    /// <param name="convergence">Base convergence tolerance.</param>
    /// <param name="geometric">Base geometric tolerance.</param>
    /// <param name="rank">Base rank tolerance.</param>
    /// <param name="scale">Dimension scale factor, finite and &gt; 0 (normally √n).</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when any value violates the
    /// validity conditions above.</exception>
    private NumericalLinearAlgebraTolerances(double zero, double equivalence, double convergence, double geometric, double rank, double scale)
    {
        // Store the unscaled base values; effective tolerances are computed as base·Scale
        _baseZero = zero;
        _baseEquivalence = equivalence;
        _baseConvergence = convergence;
        _baseGeometric = geometric;
        _baseRank = rank;

        Scale = scale;

        // Validate: all base values finite and ≥ 0, scale finite and > 0, and every
        // base·scale product finite (guards against underflow/overflow of the effective values)
        if (!IsValid())
            throw new ArgumentOutOfRangeException(
                nameof(scale),
                $"Invalid tolerances: every base tolerance must be finite and ≥ 0, the scale finite and > 0, " +
                $"and base·scale finite (zero={zero}, equivalence={equivalence}, convergence={convergence}, " +
                $"geometric={geometric}, rank={rank}, scale={scale})."
            );
    }

    /// <summary>
    /// Validates this tolerance set: the scale must be finite and &gt; 0, and every base and
    /// effective (base·Scale) tolerance must be finite and ≥ 0.
    /// </summary>
    /// <returns>True when all conditions hold, false otherwise.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsValid()
    {
        // The scale multiplies every base value, so it must be finite and strictly positive
        if (!double.IsFinite(Scale) || !(Scale > 0))
            return false;

        // Both the stored base values and the effective products base·Scale must be usable
        // (finite and non-negative)
        return IsToleranceValid(_baseZero) && IsToleranceValid(Zero) &&
               IsToleranceValid(_baseEquivalence) && IsToleranceValid(Equivalence) &&
               IsToleranceValid(_baseConvergence) && IsToleranceValid(Convergence) &&
               IsToleranceValid(_baseGeometric) && IsToleranceValid(Geometric) &&
               IsToleranceValid(_baseRank) && IsToleranceValid(Rank);

        // A tolerance is valid when it is a finite number ≥ 0
        static bool IsToleranceValid(double tolerance)
        {
            return double.IsFinite(tolerance) && tolerance >= 0;
        }
    }

    /// <summary>
    /// Returns a copy of this tolerance set with the same base values but a new scale
    /// (all effective tolerances become base·scale).
    /// </summary>
    /// <param name="scale">The new scale factor, finite and &gt; 0.</param>
    /// <returns>A new <see cref="NumericalLinearAlgebraTolerances"/> instance.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NumericalLinearAlgebraTolerances SetScale(double scale)
    {
        return new NumericalLinearAlgebraTolerances(
            _baseZero,
            _baseEquivalence,
            _baseConvergence,
            _baseGeometric,
            _baseRank,
            scale
        );
    }

    /// <summary>
    /// Returns a copy of this tolerance set with the scale re-derived from a dimension count:
    /// scale = max(1, √n), the expected growth of accumulated rounding errors over n dimensions.
    /// </summary>
    /// <param name="dimensions">The number of dimensions n, n ≥ 0.</param>
    /// <returns>A new <see cref="NumericalLinearAlgebraTolerances"/> instance.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NumericalLinearAlgebraTolerances SetDimensions(int dimensions)
    {
        return SetScale(GetDimensionScale(dimensions));
    }
    
    /// <summary>
    /// Relative tolerance of all metric Gram tests. It is the larger of the geometric tolerance and
    /// 64 ε max(1, n), where ε is the double-precision machine epsilon. The second term covers the rounding
    /// error of a dot product of length n.
    /// </summary>
    public double MetricCheckTolerance(int dimensions)
        => Math.Max(Geometric, 64.0 * BaseMachineEpsilon * Math.Max(1, dimensions));
}
