// =================================================================================================
//
//  WittMetricConverter.cs
//  ─────────────────────────────────────────────────────────────────────────────────────────────
//
//  PURPOSE
//  =======
//  Exact, structure-preserving coordinate converter between the three standard
//  representations of one and the same non-degenerate real quadratic space of signature
//  (p, q) — p positive (spacelike) and q negative (timelike) dimensions, n = p + q:
//
//    • WITT basis      (WittQuadraticSpace)      — hyperbolic "null-pair" basis:
//          r = min(p, q) isotropic pairs (e_i, f_i) with B(e_i, f_i) = 1,
//          B(e_i, e_i) = B(f_i, f_i) = 0, plus t = |p − q| definite tail vectors u_j
//          with B(u_j, u_j) = σ (σ = +1 if p ≥ q, otherwise −1).
//
//    • METRIC basis    (CanonicalQuadraticSpace) — canonical orthonormal basis with
//          Gram matrix G_m = diag(I_p, −I_q) (p spacelike slots first, then q timelike).
//
//    • QUADRATIC basis (SylvesterQuadraticSpace) — Sylvester representation of the same
//          form; constructed from the Witt space with the identical basis ordering, so
//          its coordinates coincide with Witt coordinates (identity mapping).
//
//  MATHEMATICAL CORE
//  =================
//  Every conversion is built from the normalized 2×2 Hadamard matrix
//          H₂ = (1/√2)·[[1, 1], [1, −1]]
//  (symmetric, orthogonal, involutory: H₂² = I) applied to each null pair, together with
//  a coordinate permutation P.  The composite change-of-basis matrix
//          S = P · H
//  is orthogonal (SᵀS = I) and satisfies the fundamental congruence
//          G_m = S · G_w · Sᵀ,
//  so that the indefinite metric inner product is invariant:
//          B_w(x, y) = B_m(S·x, S·y)   for all vectors x, y.
//  Because S is orthogonal, vectors convert as v ↦ S·v while every two-sided object
//  (operators, similarity matrices, bivector coefficient matrices, Gram matrices)
//  converts with the single rule X ↦ S·X·Sᵀ.
//
//  All formulas are closed-form; no general matrix products, no divisions, and no
//  tolerance-driven decisions are involved, so the conversions are fast (O(n) for
//  vectors, O(n·k) for column matrices, O(n²) for two-sided matrix and bivector
//  conversions), deterministic, and numerically pristine (S is an isometry — errors
//  are never amplified).
//
//  See the companion reference document "WittMetricConverter.md" for the full
//  mathematical, numerical, and computational description of this class.
//
// =================================================================================================

using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
// ReSharper disable InconsistentNaming

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Converters;

// File-scoped aliases binding the Math.NET generic containers to double once, so that
// the readable names RealVector / RealMatrix can be used throughout this file.
using RealVector = Vector<double>;
using RealMatrix = Matrix<double>;

/// <summary>
/// A stateless, exact coordinate converter between the three standard representations of a
/// single non-degenerate real quadratic space of signature (p, q):
/// <list type="bullet">
/// <item><b>Witt basis</b> — <see cref="WittQuadraticSpace"/>: the hyperbolic (null-pair)
/// basis of r = min(p, q) isotropic pairs (e_i, f_i) with B(e_i, f_i) = 1 and
/// B(e_i, e_i) = B(f_i, f_i) = 0, followed by t = |p − q| definite tail vectors u_j with
/// B(u_j, u_j) = σ.  Witt coordinates are pair-interleaved:
/// (e₀, f₀, e₁, f₁, …, u₀, …, u_{t−1}).</item>
/// <item><b>Metric basis</b> — <see cref="CanonicalQuadraticSpace"/>: the canonical
/// orthonormal basis with Gram matrix G_m = diag(I_p, −I_q).  Metric coordinates are laid
/// out as (s₀ … s_{r−1}, u₀ … u_{t−1}, τ₀ … τ_{r−1}) — spacelike slots first, tail second,
/// timelike slots last.</item>
/// <item><b>Quadratic (Sylvester) basis</b> — <see cref="SylvesterQuadraticSpace"/>: the
/// Sylvester representation of the same form, sharing coordinates with the Witt basis, so
/// that Witt ↔ Quadratic conversions are exact identity maps (protective copies).</item>
/// </list>
/// </summary>
/// <remarks>
/// <para><b>The bridge.</b> All conversions are composed from the normalized 2×2 Hadamard
/// matrix H₂ = (1/√2)·[[1, 1], [1, −1]] and the coordinate permutation P; the composite
/// S = P·H is orthogonal (SᵀS = I) and maps the Witt Gram matrix onto the metric Gram
/// matrix: G_m = S·G_w·Sᵀ.  Consequently B_w(x, y) = B_m(S·x, S·y) for all vectors — norms,
/// nullity, orthogonality, and orthonormality of bases with respect to the indefinite
/// metric are preserved exactly (in exact arithmetic), and Euclidean inner products are
/// preserved as well since S is simultaneously a Euclidean isometry.</para>
/// <para><b>Index map</b> (r = null-pair count, t = tail size, ts = r + t = max(p, q),
/// c = 1/√2):
/// <code>
///     forward (Witt → Metric):               inverse (Metric → Witt):
///     v_m[i]      = (v_w[2i] + v_w[2i+1])·c   v_w[2i]     = (v_m[i] + v_m[ts+i])·c
///     v_m[ts + i] = (v_w[2i] − v_w[2i+1])·c   v_w[2i+1]   = (v_m[i] − v_m[ts+i])·c
///     v_m[r + j]  =  v_w[2r + j]              v_w[2r + j] =  v_m[r + j]
/// </code>
/// The inverse is structurally identical to the forward transform because H₂ is involutory
/// (H₂² = I); only the permutation direction is reversed.</para>
/// <para><b>Objects.</b> Vectors and reflection normals convert as v ↦ S·v.  Because S is
/// orthogonal, every tensorial object converts with the same two-sided rule
/// X ↦ S·X·Sᵀ — operators and similarity matrices, bivector coefficient matrices, and
/// Gram matrices alike.  Similitudes keep their scalar scale factor unchanged, since a
/// reflection conjugates to a reflection: S·R(n)·Sᵀ = R(S·n).</para>
/// <para><b>Complexity.</b> Vectors: O(n).  Column-vector matrices (n×k): O(n·k).
/// Two-sided matrix and bivector coefficient conversions: O(n²) — the block structure of S
/// is exploited directly instead of performing O(n³) general matrix products.</para>
/// <para><b>Purity and thread safety.</b> All conversions are pure functions: inputs are
/// never modified, results are always freshly allocated (and always dense), and the class
/// holds no mutable state — only readonly cached spaces and signature counts.  A single
/// instance may therefore be used concurrently from multiple threads.</para>
/// </remarks>
public class WittMetricConverter
{
    // ===============================================================================================
    //  § 1 · STATIC FACTORY METHODS
    //
    //  Convenience constructors for the standard signatures.  Each signature is available
    //  in three tolerance flavors:
    //      (…)                     — library-default tolerances derived from the dimension,
    //      (…, zeroTolerance)      — default tolerances with an explicit zero tolerance,
    //      (…, tolerances)         — a user-supplied tolerance object, re-bound to the
    //                                dimension of the space.
    //  The tolerances are consumed by the underlying space objects (orthonormalization,
    //  rank/signature decisions, membership tests); the converter's own arithmetic is
    //  closed-form and never consults them.
    // ===============================================================================================

    /// <summary>
    /// Creates a converter for the positive-definite Euclidean space of signature
    /// (p, q) = (dimensions, 0).  Here r = 0 (no null pairs), the Witt basis coincides with
    /// the metric basis, and every conversion degenerates to an exact copy.
    /// </summary>
    /// <param name="dimensions">The dimension n of the space (p = n, q = 0).</param>
    /// <returns>A converter for the Euclidean space of the given dimension.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittMetricConverter Euclidean(int dimensions)
    {
        return new WittMetricConverter(
            dimensions,
            0,
            NumericalLinearAlgebraTolerances.FromDimensions(dimensions)
        );
    }

    /// <summary>
    /// Creates a converter for the Euclidean space of signature (dimensions, 0) using
    /// library-default tolerances with an explicit zero tolerance.
    /// </summary>
    /// <param name="dimensions">The dimension n of the space (p = n, q = 0).</param>
    /// <param name="zeroTolerance">The zero-comparison tolerance used by the space objects.</param>
    /// <returns>A converter for the Euclidean space of the given dimension.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittMetricConverter Euclidean(int dimensions, double zeroTolerance)
    {
        return new WittMetricConverter(
            dimensions,
            0,
            NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance)
        );
    }

    /// <summary>
    /// Creates a converter for the Euclidean space of signature (dimensions, 0) using a
    /// user-supplied tolerance object (re-bound to the space dimension).
    /// </summary>
    /// <param name="dimensions">The dimension n of the space (p = n, q = 0).</param>
    /// <param name="tolerances">The numerical tolerances to hand to the space objects.</param>
    /// <returns>A converter for the Euclidean space of the given dimension.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittMetricConverter Euclidean(int dimensions, NumericalLinearAlgebraTolerances tolerances)
    {
        return new WittMetricConverter(
            dimensions,
            0,
            tolerances.SetDimensions(dimensions)
        );
    }


    /// <summary>
    /// Creates a converter for the negative-definite anti-Euclidean space of signature
    /// (p, q) = (0, dimensions).  Here r = 0 (no null pairs), the Witt basis coincides with
    /// the metric basis, and every conversion degenerates to an exact copy.
    /// </summary>
    /// <param name="dimensions">The dimension n of the space (p = 0, q = n).</param>
    /// <returns>A converter for the anti-Euclidean space of the given dimension.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittMetricConverter AntiEuclidean(int dimensions)
    {
        return new WittMetricConverter(
            0,
            dimensions,
            NumericalLinearAlgebraTolerances.FromDimensions(dimensions)
        );
    }

    /// <summary>
    /// Creates a converter for the anti-Euclidean space of signature (0, dimensions) using
    /// library-default tolerances with an explicit zero tolerance.
    /// </summary>
    /// <param name="dimensions">The dimension n of the space (p = 0, q = n).</param>
    /// <param name="zeroTolerance">The zero-comparison tolerance used by the space objects.</param>
    /// <returns>A converter for the anti-Euclidean space of the given dimension.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittMetricConverter AntiEuclidean(int dimensions, double zeroTolerance)
    {
        return new WittMetricConverter(
            0,
            dimensions,
            NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance)
        );
    }

    /// <summary>
    /// Creates a converter for the anti-Euclidean space of signature (0, dimensions) using
    /// a user-supplied tolerance object (re-bound to the space dimension).
    /// </summary>
    /// <param name="dimensions">The dimension n of the space (p = 0, q = n).</param>
    /// <param name="tolerances">The numerical tolerances to hand to the space objects.</param>
    /// <returns>A converter for the anti-Euclidean space of the given dimension.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittMetricConverter AntiEuclidean(int dimensions, NumericalLinearAlgebraTolerances tolerances)
    {
        return new WittMetricConverter(
            0,
            dimensions,
            tolerances.SetDimensions(dimensions)
        );
    }


    /// <summary>
    /// Creates a converter for Minkowski space of signature (p, q) = (dimensions − 1, 1)
    /// with the "time-last" convention: the final metric slot (index n − 1) is the timelike
    /// direction.  The Witt basis consists of a single null pair (e₀, f₀) followed by
    /// n − 2 spacelike tail vectors.
    /// </summary>
    /// <param name="dimensions">Total dimension n of the space (p = n − 1, q = 1).</param>
    /// <returns>A converter for the (n − 1, 1) Minkowski space.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittMetricConverter Minkowski(int dimensions)
    {
        return new WittMetricConverter(
            dimensions - 1,
            1,
            NumericalLinearAlgebraTolerances.FromDimensions(dimensions)
        );
    }

    /// <summary>
    /// Creates a converter for Minkowski space of signature (dimensions − 1, 1) using
    /// library-default tolerances with an explicit zero tolerance.
    /// </summary>
    /// <param name="dimensions">Total dimension n of the space (p = n − 1, q = 1).</param>
    /// <param name="zeroTolerance">The zero-comparison tolerance used by the space objects.</param>
    /// <returns>A converter for the (n − 1, 1) Minkowski space.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittMetricConverter Minkowski(int dimensions, double zeroTolerance)
    {
        return new WittMetricConverter(
            dimensions - 1,
            1,
            NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance)
        );
    }

    /// <summary>
    /// Creates a converter for Minkowski space of signature (dimensions − 1, 1) using a
    /// user-supplied tolerance object (re-bound to the space dimension).
    /// </summary>
    /// <param name="dimensions">Total dimension n of the space (p = n − 1, q = 1).</param>
    /// <param name="tolerances">The numerical tolerances to hand to the space objects.</param>
    /// <returns>A converter for the (n − 1, 1) Minkowski space.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittMetricConverter Minkowski(int dimensions, NumericalLinearAlgebraTolerances tolerances)
    {
        return new WittMetricConverter(
            dimensions - 1,
            1,
            tolerances.SetDimensions(dimensions)
        );
    }


    /// <summary>
    /// Creates a converter for a general Witt space of signature (p, q):
    /// r = min(p, q) null pairs followed by t = |p − q| definite tail vectors whose sign is
    /// σ = +1 if p ≥ q and σ = −1 otherwise.
    /// </summary>
    /// <param name="positiveDimensions">p — number of positive (spacelike) dimensions.</param>
    /// <param name="negativeDimensions">q — number of negative (timelike) dimensions.</param>
    /// <returns>A converter for the (p, q) Witt space.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittMetricConverter Witt(int positiveDimensions, int negativeDimensions)
    {
        return new WittMetricConverter(
            positiveDimensions,
            negativeDimensions,
            NumericalLinearAlgebraTolerances.FromDimensions(positiveDimensions + negativeDimensions)
        );
    }

    /// <summary>
    /// Creates a converter for a general Witt space of signature (p, q) using
    /// library-default tolerances with an explicit zero tolerance.
    /// </summary>
    /// <param name="positiveDimensions">p — number of positive (spacelike) dimensions.</param>
    /// <param name="negativeDimensions">q — number of negative (timelike) dimensions.</param>
    /// <param name="zeroTolerance">The zero-comparison tolerance used by the space objects.</param>
    /// <returns>A converter for the (p, q) Witt space.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittMetricConverter Witt(int positiveDimensions, int negativeDimensions, double zeroTolerance)
    {
        return new WittMetricConverter(
            positiveDimensions,
            negativeDimensions,
            NumericalLinearAlgebraTolerances.FromDimensions(positiveDimensions + negativeDimensions, zeroTolerance)
        );
    }

    /// <summary>
    /// Creates a converter for a general Witt space of signature (p, q) using a
    /// user-supplied tolerance object (re-bound to the space dimension).
    /// </summary>
    /// <param name="positiveDimensions">p — number of positive (spacelike) dimensions.</param>
    /// <param name="negativeDimensions">q — number of negative (timelike) dimensions.</param>
    /// <param name="tolerances">The numerical tolerances to hand to the space objects.</param>
    /// <returns>A converter for the (p, q) Witt space.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittMetricConverter Witt(int positiveDimensions, int negativeDimensions, NumericalLinearAlgebraTolerances tolerances)
    {
        return new WittMetricConverter(
            positiveDimensions,
            negativeDimensions,
            tolerances.SetDimensions(positiveDimensions + negativeDimensions)
        );
    }


    // ===============================================================================================
    //  § 2 · CACHED SIGNATURE STATE (PRIVATE FIELDS)
    //
    //  Cached dimensions and derived signature quantities — computed once in the
    //  constructor, never mutated.  Hoisting them into readonly fields avoids repeated
    //  property getters and virtual calls in the hot conversion loops.
    // ===============================================================================================

    /// <summary>p — number of positive (spacelike) dimensions of the signature.</summary>
    private readonly int _positiveDimensions;   // p

    /// <summary>q — number of negative (timelike) dimensions of the signature.</summary>
    private readonly int _negativeDimensions;   // q

    /// <summary>
    /// r = min(p, q) — the Witt index: the number of hyperbolic null pairs, i.e. the number
    /// of [[0,1],[1,0]] blocks in the Witt Gram matrix.
    /// </summary>
    private readonly int _nullPairCount;         // r = min(p, q)  — number of [[0,1],[1,0]] blocks

    /// <summary>
    /// t = |p − q| — the number of definite (tail) basis vectors beyond the null pairs,
    /// i.e. the number of [±1] tail entries.
    /// </summary>
    private readonly int _tailDim;               // t = |p - q|    — number of [±1] tail entries

    /// <summary>
    /// σ = +1 if p ≥ q, else −1 — the sign carried by the tail entries in BOTH bases.
    /// The tail is copied verbatim by every conversion (its slots carry the same sign in
    /// the metric layout, which places the tail inside the region matching σ), so this
    /// field is descriptive only and is not used by the conversion formulas.
    /// </summary>
    private readonly double _tailSign;           // σ = +1 if p ≥ q, else -1

    /// <summary>
    /// max(p, q) = r + t — the index of the first timelike slot of the metric layout;
    /// the timelike partner of null pair i sits at metric index (timelikeStart + i).
    /// </summary>
    private readonly int _timelikeStart;         // max(p, q) = r + t — offset of timelike block in metric basis

    /// <summary>
    /// |p − q| — kept under its historical (backward-compatibility) name; it is exactly
    /// <see cref="_tailDim"/> and is not used by the conversion formulas.
    /// </summary>
    private readonly int _euclideanDimensions;  // |p - q| (kept for backward-compat name; equals _tailDim)

    /// <summary>n = p + q — the total dimension of the space.</summary>
    private readonly int _dimensions;           // n = p + q

    /// <summary>
    /// Precomputed 1/√2 for the Hadamard transform. Static readonly so it is
    /// JIT-hoisted and shared across all converter instances.  The SAME rounded constant
    /// is used by both the forward and the inverse transforms, which keeps round-trip
    /// errors at the single-rounding level.
    /// </summary>
    private static readonly double InvSqrt2 = 1.0 / Math.Sqrt(2.0);


    // ===============================================================================================
    //  § 3 · PUBLIC PROPERTIES
    //  The three linked representations of the underlying space plus its signature.
    // ===============================================================================================

    /// <summary>
    /// The underlying space in its Witt (null-pair) representation — the converter's
    /// reference representation: all object-level conversions validate membership
    /// against this instance.
    /// </summary>
    public WittQuadraticSpace BaseWittSpace { get; }

    /// <summary>
    /// The same underlying space in its canonical diagonal (metric) representation with
    /// Gram matrix diag(I_p, −I_q).
    /// </summary>
    public CanonicalQuadraticSpace BaseMetricSpace { get; }

    /// <summary>
    /// The same underlying space in its Sylvester (quadratic) representation; shares
    /// coordinates (and basis ordering) with <see cref="BaseWittSpace"/>.
    /// </summary>
    public SylvesterQuadraticSpace BaseQuadraticSpace { get; }

    /// <summary>Total dimension n = p + q of the underlying space.</summary>
    public int Dimensions => BaseWittSpace.Dimensions;

    /// <summary>Number of positive (spacelike) dimensions p.</summary>
    public int PositiveDimensions => BaseWittSpace.PositiveDimensions;

    /// <summary>Number of negative (timelike) dimensions q.</summary>
    public int NegativeDimensions => BaseWittSpace.NegativeDimensions;


    // ===============================================================================================
    //  § 4 · CONSTRUCTOR
    // ===============================================================================================

    /// <summary>
    /// Constructs a converter for the signature (positiveBasisCount, negativeBasisCount).
    /// Creates the three linked representations of the space (Witt, metric, Sylvester)
    /// and caches every derived signature quantity used by the conversion hot paths.
    /// The static factory methods (<see cref="Euclidean"/>, <see cref="AntiEuclidean"/>,
    /// <see cref="Minkowski"/>, <see cref="Witt"/>) are the recommended entry points.
    /// </summary>
    /// <param name="positiveBasisCount">p — number of positive (spacelike) dimensions.</param>
    /// <param name="negativeBasisCount">q — number of negative (timelike) dimensions.</param>
    /// <param name="tolerances">Numerical tolerances handed to the constructed spaces.</param>
    public WittMetricConverter(
        int positiveBasisCount,
        int negativeBasisCount,
        NumericalLinearAlgebraTolerances tolerances
    )
    {
        // Build the three representations of the SAME quadratic space.  The metric space
        // is the canonical diagonalization diag(I_p, −I_q) of the Witt Gram matrix, and
        // the Sylvester space wraps the identical basis (hence the identity bridges).
        BaseWittSpace = WittQuadraticSpace.Witt(
            positiveBasisCount,
            negativeBasisCount,
            tolerances
        );

        BaseMetricSpace = BaseWittSpace.ToCanonicalSpace();
        BaseQuadraticSpace = BaseWittSpace.ToSylvesterSpace();

        // Cache the signature data (see § 2 for the meaning of each quantity).
        _positiveDimensions = positiveBasisCount;
        _negativeDimensions = negativeBasisCount;
        _nullPairCount      = Math.Min(positiveBasisCount, negativeBasisCount);
        _tailDim            = Math.Abs(positiveBasisCount - negativeBasisCount);
        _tailSign           = positiveBasisCount >= negativeBasisCount ? 1.0 : -1.0;
        _timelikeStart      = _nullPairCount + _tailDim;   // = Math.Max(p, q)
        _euclideanDimensions = _tailDim;                    // backward-compat name
        _dimensions         = positiveBasisCount + negativeBasisCount;
    }


    // ===============================================================================================
    //  § 5 · SINGLE-VECTOR COORDINATE CONVERSIONS
    //
    //  Core routines: WittToMetricVector / MetricToWittVector implement v_m = S·v_w and
    //  v_w = Sᵀ·v_m directly on the coordinate arrays.  The Quadratic bridges exploit the
    //  fact that Sylvester coordinates are identical to Witt coordinates.
    // ===============================================================================================

    /// <summary>
    /// Converts a single vector from Witt (null-pair) basis coordinates to canonical
    /// diagonal-metric basis coordinates:  v_m = S · v_w,  S = P · H.
    /// </summary>
    /// <remarks>
    /// <para><b>Index map</b> (r null pairs, t tail entries, ts = r + t = max(p, q),
    /// c = 1/√2):</para>
    /// <list type="bullet">
    /// <item>v_m[i]      = (v_w[2i] + v_w[2i+1]) · c — spacelike slot of null pair i (+1)</item>
    /// <item>v_m[r + j]  = v_w[2r + j] — tail slot j, verbatim copy (carries the sign σ)</item>
    /// <item>v_m[ts + i] = (v_w[2i] − v_w[2i+1]) · c — timelike slot of null pair i (−1)</item>
    /// </list>
    /// <para>
    /// Each null pair (e_i, f_i) is thereby replaced by the B-orthonormal hyperbolic pair
    /// (s_i, τ_i) = ((e_i + f_i)/√2, (e_i − f_i)/√2).  Cost: O(n) time with 4 flops per
    /// pair plus one block copy for the tail; O(n) memory for the result.  The map is
    /// orthogonal (SᵀS = I), so Euclidean norms/inner products are preserved to rounding
    /// level and B_m(S·x, S·y) = B_w(x, y) exactly in exact arithmetic.  The input is never
    /// modified; a freshly allocated dense vector is returned.
    /// </para>
    /// </remarks>
    /// <param name="vector">Vector of length n in Witt basis coordinates.</param>
    /// <returns>The equivalent vector in metric basis coordinates (new dense storage).</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="vector"/> does not have length n.
    /// </exception>
    public RealVector WittToMetricVector(RealVector vector)
    {
        // ── Validation: the coordinate count must match the space dimension. ──
        var dim = _dimensions;

        if (vector.Count != dim)
            throw new ArgumentException(
                $"Vector dimension ({vector.Count}) must match space dimension ({dim}).",
                nameof(vector)
            );

        // ── Hoist the cached signature data into locals for the hot loops below:
        //    locals guarantee register residency in both branches. ──
        var nullPairs    = _nullPairCount;
        var tailDim      = _tailDim;
        var timelikeStart = _timelikeStart;
        var invSqrt2     = InvSqrt2;

        // The output is always a freshly allocated dense vector.
        var result = RealVector.Build.Dense(dim);

        // ── Fast path: dense input (the common case). ──
        // Direct access to the backing arrays (DenseVector.Values is a zero-copy view)
        // avoids the bounds-checked, virtual indexer of the generic Vector<double>.
        // The result type is also checked defensively in case a custom linear-algebra
        // provider returns a non-dense implementation from the builder.
        if (vector is DenseVector denseSrc && result is DenseVector denseDst)
        {
            var src = denseSrc.Values;
            var dst = denseDst.Values;

            // Null-pair loop: Witt slots (2i, 2i+1) hold the coordinates (a, b) on the
            // isotropic pair (e_i, f_i).  The metric coordinates on the associated
            // B-orthonormal hyperbolic pair (s_i, τ_i) are the Hadamard combinations
            //     s_i = (a + b) / √2   →  metric slot i          (spacelike, +1)
            //     τ_i = (a − b) / √2   →  metric slot ts + i     (timelike,  −1)
            for (var i = 0; i < nullPairs; i++)
            {
                var idx = 2 * i;
                var a = src[idx];
                var b = src[idx + 1];
                dst[i]                  = (a + b) * invSqrt2;  // Spacelike (+1)
                dst[timelikeStart + i]  = (a - b) * invSqrt2;  // Timelike (-1)
            }

            // Tail: Witt slots 2r .. n−1 already hold σ-signed orthonormal vectors, and the
            // metric basis reserves the contiguous slots r .. r+t−1 for them, so a verbatim
            // block copy (with index shift) is both exact and bit-preserving.
            if (tailDim > 0)
            {
                var twoR = 2 * nullPairs;
                Array.Copy(src, twoR, dst, nullPairs, tailDim);
            }
        }
        else
        {
            // ── Generic path: any storage scheme (e.g. sparse vectors), via indexers. ──
            // Identical formulas, element-at-a-time.
            for (var i = 0; i < nullPairs; i++)
            {
                var idx = 2 * i;
                var a = vector[idx];
                var b = vector[idx + 1];
                result[i]                  = (a + b) * invSqrt2;
                result[timelikeStart + i] = (a - b) * invSqrt2;
            }

            var twoR = 2 * nullPairs;
            for (var j = 0; j < tailDim; j++)
                result[nullPairs + j] = vector[twoR + j];
        }

        return result;
    }

    /// <summary>
    /// Converts a single vector from canonical diagonal-metric basis coordinates to Witt
    /// (null-pair) basis coordinates:  v_w = Sᵀ · v_m  (the inverse of the forward map).
    /// </summary>
    /// <remarks>
    /// <para><b>Index map</b> (r null pairs, t tail entries, ts = r + t = max(p, q),
    /// c = 1/√2):</para>
    /// <list type="bullet">
    /// <item>v_w[2i]     = (v_m[i] + v_m[ts + i]) · c — "e" coordinate of null pair i</item>
    /// <item>v_w[2i + 1] = (v_m[i] − v_m[ts + i]) · c — "f" coordinate of null pair i</item>
    /// <item>v_w[2r + j] = v_m[r + j] — tail slot j, verbatim copy</item>
    /// </list>
    /// <para>
    /// Because H₂ is involutory (H₂² = I) and P is a permutation, the inverse map
    /// S⁻¹ = Sᵀ = H·Pᵀ is computed by formulas structurally identical to the forward
    /// transform — only the permutation direction is reversed.  Cost: O(n) time, O(n)
    /// memory; inputs are never modified; a freshly allocated dense result is returned.
    /// </para>
    /// </remarks>
    /// <param name="vector">Vector of length n in metric basis coordinates.</param>
    /// <returns>The equivalent vector in Witt basis coordinates (new dense storage).</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="vector"/> does not have length n.
    /// </exception>
    public RealVector MetricToWittVector(RealVector vector)
    {
        // ── Validation: the coordinate count must match the space dimension. ──
        var dim = _dimensions;

        if (vector.Count != dim)
            throw new ArgumentException(
                $"Vector dimension ({vector.Count}) must match space dimension ({dim}).",
                nameof(vector)
            );

        // ── Hoist the cached signature data into locals. ──
        var nullPairs    = _nullPairCount;
        var tailDim      = _tailDim;
        var timelikeStart = _timelikeStart;
        var invSqrt2     = InvSqrt2;

        // The output is always a freshly allocated dense vector.
        var result = RealVector.Build.Dense(dim);

        // ── Fast path: dense input with direct backing-array access. ──
        if (vector is DenseVector denseSrc && result is DenseVector denseDst)
        {
            var src = denseSrc.Values;
            var dst = denseDst.Values;

            // Null-pair loop (inverse): gather the spacelike and timelike components of
            // pair i from their scattered metric slots and undo the Hadamard mixing:
            //     e_i-coord = (s + τ) / √2    →  Witt slot 2i
            //     f_i-coord = (s − τ) / √2    →  Witt slot 2i + 1
            for (var i = 0; i < nullPairs; i++)
            {
                var s = src[i];
                var t = src[timelikeStart + i];
                var idx = 2 * i;
                dst[idx]     = (s + t) * invSqrt2;
                dst[idx + 1] = (s - t) * invSqrt2;
            }

            // Tail: move the t contiguous metric slots r .. r+t−1 back to Witt slots
            // 2r .. n−1 (verbatim, bit-preserving copy).
            if (tailDim > 0)
            {
                var twoR = 2 * nullPairs;
                Array.Copy(src, nullPairs, dst, twoR, tailDim);
            }
        }
        else
        {
            // ── Generic path via indexers (any storage scheme). ──
            for (var i = 0; i < nullPairs; i++)
            {
                var s = vector[i];
                var t = vector[timelikeStart + i];
                var idx = 2 * i;
                result[idx]     = (s + t) * invSqrt2;
                result[idx + 1] = (s - t) * invSqrt2;
            }

            var twoR = 2 * nullPairs;
            for (var j = 0; j < tailDim; j++)
                result[twoR + j] = vector[nullPairs + j];
        }

        return result;
    }

    /// <summary>
    /// Identity bridge: converts a vector from Witt to Quadratic (Sylvester) coordinates.
    /// The Sylvester space is built from the Witt space with the identical basis ordering,
    /// so the two coordinate systems coincide and only a protective copy is returned.
    /// </summary>
    /// <param name="vector">Vector in Witt basis coordinates.</param>
    /// <returns>An independent copy, interpreted as Quadratic (Sylvester) coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector WittToQuadraticVector(RealVector vector)
    {
        // Coordinates coincide — return an independent copy so callers can never observe
        // aliasing between the two representations.
        return vector.Clone();
    }

    /// <summary>
    /// Converts a vector from metric basis coordinates to Quadratic (Sylvester)
    /// coordinates.  Equivalent to the metric→Witt transform followed by the (identity)
    /// Witt→Quadratic reinterpretation; implemented directly as the metric→Witt transform.
    /// </summary>
    /// <param name="vector">Vector in metric basis coordinates.</param>
    /// <returns>The equivalent vector in Quadratic (Sylvester) coordinates.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="vector"/> does not have length n.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector MetricToQuadraticVector(RealVector vector)
    {
        // Metric → Witt (Sᵀ), then reinterpret as Sylvester coordinates (identity map).
        return MetricToWittVector(vector);
    }

    /// <summary>
    /// Identity bridge: converts a vector from Quadratic (Sylvester) to Witt coordinates
    /// (the two coordinate systems coincide; a protective copy is returned).
    /// </summary>
    /// <param name="vector">Vector in Quadratic (Sylvester) coordinates.</param>
    /// <returns>An independent copy, interpreted as Witt coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector QuadraticToWittVector(RealVector vector)
    {
        // Coordinates coincide — protective copy only.
        return vector.Clone();
    }

    /// <summary>
    /// Converts a vector from Quadratic (Sylvester) to metric basis coordinates.
    /// Since Sylvester coordinates are identical to Witt coordinates, this is exactly the
    /// Witt→Metric transform (S).
    /// </summary>
    /// <param name="vector">Vector in Quadratic (Sylvester) coordinates.</param>
    /// <returns>The equivalent vector in metric basis coordinates.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="vector"/> does not have length n.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector QuadraticToMetricVector(RealVector vector)
    {
        // Quadratic → Witt is the identity, so compose directly with Witt → Metric (S).
        return WittToMetricVector(vector);
    }


    // ===============================================================================================
    //  § 6 · COLUMN-VECTOR MATRIX (BASIS) CONVERSIONS
    //
    //  Applies the vector transform S (or Sᵀ) to every column of an n×k matrix — the
    //  standard representation of a family of k vectors (bases, spanning sets, reflection
    //  normals).  Preserves both the Euclidean Gram and the metric Gram of the columns.
    // ===============================================================================================

    /// <summary>
    /// Converts the columns of a matrix from Witt basis coordinates to diagonal-metric
    /// basis coordinates.
    /// 
    /// <para>
    /// Applies the orthogonal Hadamard transform and permutation to each column vector
    /// in the matrix. This preserves the Euclidean inner product between any two columns
    /// exactly (in exact arithmetic; to rounding level in floating point), maintaining the
    /// numerical integrity of spans, projections, and orthonormalness.
    /// </para>
    /// <para>
    /// The metric Gram matrix of the column family is likewise invariant:
    /// (S·X)ᵀ·G_m·(S·X) = Xᵀ·G_w·X, so B-orthonormality, Gram determinants, and the
    /// signature of the restricted form are preserved.  Cost: O(n·k) time, one n×k
    /// allocation; the input matrix is never modified.
    /// </para>
    /// </summary>
    /// <param name="columnVectors">A matrix whose columns are vectors in Witt basis coordinates.</param>
    /// <returns>A matrix with the same dimensions whose columns are in diagonal-metric basis coordinates.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when the row count of <paramref name="columnVectors"/> differs from n.
    /// </exception>
    public RealMatrix WittToMetricColumnVectors(RealMatrix columnVectors)
    {
        // ── Validation and shape extraction. ──
        var n = _dimensions;
        var k = columnVectors.ColumnCount;

        if (columnVectors.RowCount != n)
            throw new ArgumentException(
                $"Matrix row count ({columnVectors.RowCount}) must match space dimension ({n}).",
                nameof(columnVectors)
            );

        // ── Hoist the cached signature data into locals. ──
        var nullPairs    = _nullPairCount;
        var tailDim      = _tailDim;
        var timelikeStart = _timelikeStart;
        var invSqrt2     = InvSqrt2;

        // Fresh n×k output (always dense).
        var result = RealMatrix.Build.Dense(n, k);

        // ── Fast path: dense input. ──
        // Math.NET DenseMatrix.Values is a COLUMN-MAJOR contiguous array: element
        // (row, col) lives at Values[col·n + row]; column c occupies the slice
        // [c·n, (c+1)·n).  This gives unit-stride access per column.
        if (columnVectors is DenseMatrix denseSrc && result is DenseMatrix denseDst)
        {
            var src = denseSrc.Values;
            var dst = denseDst.Values;
            var twoR = 2 * nullPairs;

            // Transform each column independently with the Witt→Metric vector formulas.
            for (int c = 0; c < k; c++)
            {
                var colOffset = c * n;

                // Hadamard step on the null pairs of column c.
                for (int i = 0; i < nullPairs; i++)
                {
                    var idx = 2 * i;
                    var a = src[colOffset + idx];
                    var b = src[colOffset + idx + 1];

                    dst[colOffset + i]                  = (a + b) * invSqrt2;  // spacelike slot
                    dst[colOffset + timelikeStart + i]  = (a - b) * invSqrt2;  // timelike slot
                }

                // Verbatim tail copy (Witt rows 2r.. → metric rows r..r+t−1).
                if (tailDim > 0)
                    Array.Copy(src, colOffset + twoR, dst, colOffset + nullPairs, tailDim);
            }
        }
        else
        {
            // ── Generic path via indexers (any storage scheme, e.g. sparse matrices). ──
            for (int c = 0; c < k; c++)
            {
                for (int i = 0; i < nullPairs; i++)
                {
                    var idx = 2 * i;
                    var a = columnVectors[idx, c];
                    var b = columnVectors[idx + 1, c];

                    result[i, c]                  = (a + b) * invSqrt2;
                    result[timelikeStart + i, c] = (a - b) * invSqrt2;
                }

                var twoR = 2 * nullPairs;
                for (int j = 0; j < tailDim; j++)
                    result[nullPairs + j, c] = columnVectors[twoR + j, c];
            }
        }

        return result;
    }

    /// <summary>
    /// Converts the columns of a matrix from diagonal-metric basis coordinates to Witt
    /// basis coordinates.
    /// 
    /// <para>
    /// Applies the inverse permutation and inverse Hadamard transform to each column vector.
    /// Since the Hadamard matrix is involutory (H² = I), the inverse transform is structurally
    /// identical to the forward transform.
    /// </para>
    /// <para>
    /// Cost: O(n·k) time, one n×k allocation; the input matrix is never modified.
    /// </para>
    /// </summary>
    /// <param name="columnVectors">A matrix whose columns are vectors in diagonal-metric basis coordinates.</param>
    /// <returns>A matrix with the same dimensions whose columns are in Witt basis coordinates.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when the row count of <paramref name="columnVectors"/> differs from n.
    /// </exception>
    public RealMatrix MetricToWittColumnVectors(RealMatrix columnVectors)
    {
        // ── Validation and shape extraction. ──
        var n = _dimensions;
        var k = columnVectors.ColumnCount;

        if (columnVectors.RowCount != n)
            throw new ArgumentException(
                $"Matrix row count ({columnVectors.RowCount}) must match space dimension ({n}).",
                nameof(columnVectors)
            );

        // ── Hoist the cached signature data into locals. ──
        var nullPairs    = _nullPairCount;
        var tailDim      = _tailDim;
        var timelikeStart = _timelikeStart;
        var invSqrt2     = InvSqrt2;

        // Fresh n×k output (always dense).
        var result = RealMatrix.Build.Dense(n, k);

        // ── Fast path: dense input with column-major direct access. ──
        if (columnVectors is DenseMatrix denseSrc && result is DenseMatrix denseDst)
        {
            var src = denseSrc.Values;
            var dst = denseDst.Values;
            var twoR = 2 * nullPairs;

            // Transform each column independently with the Metric→Witt vector formulas.
            for (int c = 0; c < k; c++)
            {
                var colOffset = c * n;

                // Inverse Hadamard step: gather spacelike/timelike slots of pair i.
                for (int i = 0; i < nullPairs; i++)
                {
                    var s = src[colOffset + i];
                    var t = src[colOffset + timelikeStart + i];
                    var idx = 2 * i;

                    dst[colOffset + idx]     = (s + t) * invSqrt2;  // "e" coordinate
                    dst[colOffset + idx + 1] = (s - t) * invSqrt2;  // "f" coordinate
                }

                // Verbatim tail copy (metric rows r..r+t−1 → Witt rows 2r..n−1).
                if (tailDim > 0)
                    Array.Copy(src, colOffset + nullPairs, dst, colOffset + twoR, tailDim);
            }
        }
        else
        {
            // ── Generic path via indexers. ──
            for (int c = 0; c < k; c++)
            {
                for (int i = 0; i < nullPairs; i++)
                {
                    var s = columnVectors[i, c];
                    var t = columnVectors[timelikeStart + i, c];
                    var idx = 2 * i;

                    result[idx, c]     = (s + t) * invSqrt2;
                    result[idx + 1, c] = (s - t) * invSqrt2;
                }

                var twoR = 2 * nullPairs;
                for (int j = 0; j < tailDim; j++)
                    result[twoR + j, c] = columnVectors[nullPairs + j, c];
            }
        }

        return result;
    }

    /// <summary>
    /// Identity bridge: converts the columns of a matrix from Witt to Quadratic (Sylvester)
    /// coordinates (the coordinate systems coincide; a protective copy is returned).
    /// </summary>
    /// <param name="columnVectors">Matrix whose columns are in Witt basis coordinates.</param>
    /// <returns>An independent copy, interpreted as Sylvester coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix WittToQuadraticColumnVectors(RealMatrix columnVectors)
    {
        // Coordinates coincide — protective copy only.
        return columnVectors.Clone();
    }

    /// <summary>
    /// Converts the columns of a matrix from metric to Quadratic (Sylvester) coordinates:
    /// the metric→Witt transform followed by the identity Witt→Quadratic reinterpretation.
    /// </summary>
    /// <param name="columnVectors">Matrix whose columns are in metric basis coordinates.</param>
    /// <returns>The equivalent matrix in Sylvester coordinates.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when the row count of <paramref name="columnVectors"/> differs from n.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix MetricToQuadraticColumnVectors(RealMatrix columnVectors)
    {
        // Metric → Witt (Sᵀ), then reinterpret as Sylvester coordinates.
        return MetricToWittColumnVectors(columnVectors);
    }   
    
    /// <summary>
    /// Converts the columns of a matrix from Quadratic (Sylvester) to metric coordinates:
    /// since Sylvester coordinates equal Witt coordinates, this is exactly the Witt→Metric
    /// column transform (S).
    /// </summary>
    /// <param name="columnVectors">Matrix whose columns are in Sylvester coordinates.</param>
    /// <returns>The equivalent matrix in metric basis coordinates.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when the row count of <paramref name="columnVectors"/> differs from n.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix QuadraticToMetricColumnVectors(RealMatrix columnVectors)
    {
        // Quadratic → Witt is the identity; compose with Witt → Metric (S).
        return WittToMetricColumnVectors(columnVectors);
    }   
    
    /// <summary>
    /// Identity bridge: converts the columns of a matrix from Quadratic (Sylvester) to Witt
    /// coordinates (protective copy only).
    /// </summary>
    /// <param name="columnVectors">Matrix whose columns are in Sylvester coordinates.</param>
    /// <returns>An independent copy, interpreted as Witt coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix QuadraticToWittColumnVectors(RealMatrix columnVectors)
    {
        // Coordinates coincide — protective copy only.
        return columnVectors.Clone();
    }


    // ===============================================================================================
    //  § 7 · TWO-SIDED (OPERATOR / SIMILARITY) MATRIX CONVERSIONS
    //
    //  Implements X ↦ S·X·Sᵀ (forward) and X ↦ Sᵀ·X·S (inverse) for square n×n matrices:
    //  operators, similarity matrices, and Gram matrices all transform by this same
    //  two-sided rule because S is orthogonal.
    // ===============================================================================================

    /// <summary>
    /// Converts a similarity matrix from Witt basis coordinates to diagonal-metric
    /// basis coordinates via the two-sided change of basis A' = S · A · Sᵀ, where
    /// S = P · H is the orthogonal change-of-basis matrix composed of the Hadamard
    /// transform H and the index permutation P.
    /// 
    /// <para>
    /// <b>Mathematical basis:</b> A similarity matrix A = scale · Q (where Q is
    /// metric-orthogonal) transforms covariantly under the orthogonal change of basis S.
    /// The transform A' = S · A · Sᵀ preserves the similarity structure exactly,
    /// mapping scale · Q_witt → scale · Q_metric.
    /// </para>
    /// <para>
    /// Both passes (left-multiply by S and right-multiply by Sᵀ) apply the same
    /// index mapping, so the computation is performed in two structurally identical
    /// O(N²) passes — one on rows, one on columns — bypassing the O(N³) cost of
    /// general matrix multiplication.
    /// </para>
    /// <para>
    /// The resulting matrix can be passed to
    /// <see cref="CanonicalQuadraticSpace.SimilitudeFromSimilarityMatrix"/> to obtain the
    /// equivalent metric similitude. This is numerically preferable for purely
    /// hyperbolic spaces (p = q) where the Witt-basis scale extraction fails
    /// because null-pair columns have zero metric norm.
    /// </para>
    /// </summary>
    /// <param name="matrix">A square similarity matrix in Witt basis coordinates.</param>
    /// <returns>The equivalent similarity matrix in diagonal-metric basis coordinates.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="matrix"/> is not a square n×n matrix.
    /// </exception>
    public RealMatrix WittToMetricMatrix(RealMatrix matrix)
    {
        // ── Validation: the matrix must be square of the space dimension. ──
        var n = _dimensions;

        if (matrix.RowCount != n || matrix.ColumnCount != n)
            throw new ArgumentException(
                $"Matrix must be square ({n}×{n}).",
                nameof(matrix)
            );

        // ── Hoist the cached signature data into locals. ──
        var nullPairs    = _nullPairCount;
        var tailDim      = _tailDim;
        var timelikeStart = _timelikeStart;
        var invSqrt2     = InvSqrt2;
        var twoR         = 2 * nullPairs;

        // Fresh n×n output (always dense).
        var result = RealMatrix.Build.Dense(n, n);

        // Fast path: no null pairs (pure Euclidean OR pure anti-Euclidean).
        // Witt basis = metric basis; S = I.
        if (nullPairs == 0)
        {
            matrix.CopyTo(result);
            return result;
        }

        // ── Dense path: two O(n²) passes over column-major backing arrays. ──
        if (matrix is DenseMatrix denseSrc && result is DenseMatrix denseDst)
        {
            var src = denseSrc.Values;
            var dst = denseDst.Values;

            // Scratch buffer holding the intermediate product S · A (column-major).
            var temp = new double[n * n];

            // ── Pass 1: Left multiply by S — transform rows within each column ──
            // After this pass, temp = S · src: every column has been mapped through the
            // forward vector transform (Hadamard on pair rows + tail shift).
            for (var c = 0; c < n; c++)
            {
                var off = c * n;

                for (var i = 0; i < nullPairs; i++)
                {
                    var idx = 2 * i;
                    var a = src[off + idx];
                    var b = src[off + idx + 1];
                    temp[off + i]                  = (a + b) * invSqrt2;  // spacelike row
                    temp[off + timelikeStart + i]  = (a - b) * invSqrt2;  // timelike row
                }

                if (tailDim > 0)
                    Array.Copy(src, off + twoR, temp, off + nullPairs, tailDim);
            }

            // ── Pass 2: Right multiply by Sᵀ — transform columns ──
            // (A·Sᵀ)[r, i] = Σ_j A[r, j]·S[i, j], so the new column i is the Hadamard
            // combination of old columns (2i, 2i+1); the tail columns shift verbatim.
            // After this pass, dst = (S · src) · Sᵀ = S · A · Sᵀ.
            for (var i = 0; i < nullPairs; i++)
            {
                var srcOff0    = (2 * i) * n;        // offset of source column 2i
                var srcOff1    = srcOff0 + n;        // offset of source column 2i+1
                var dstOffSpace = i * n;             // offset of destination spacelike column
                var dstOffTime  = (timelikeStart + i) * n; // ... timelike column

                for (var r = 0; r < n; r++)
                {
                    var a = temp[srcOff0 + r];
                    var b = temp[srcOff1 + r];
                    dst[dstOffSpace + r] = (a + b) * invSqrt2;
                    dst[dstOffTime + r]  = (a - b) * invSqrt2;
                }
            }

            // Tail columns: verbatim block copy of t whole columns.
            if (tailDim > 0)
                Array.Copy(temp, twoR * n, dst, nullPairs * n, tailDim * n);
        }
        else
        {
            // ── Generic path via indexers (rectangular scratch buffer). ──
            var temp = new double[n, n];

            // Pass 1: row transform (left multiplication by S).
            for (var c = 0; c < n; c++)
            {
                for (var i = 0; i < nullPairs; i++)
                {
                    var idx = 2 * i;
                    var a = matrix[idx, c];
                    var b = matrix[idx + 1, c];
                    temp[i, c]                  = (a + b) * invSqrt2;
                    temp[timelikeStart + i, c]  = (a - b) * invSqrt2;
                }

                for (var k = 0; k < tailDim; k++)
                    temp[nullPairs + k, c] = matrix[twoR + k, c];
            }

            // Pass 2: column transform (right multiplication by Sᵀ).
            for (var i = 0; i < nullPairs; i++)
            {
                var c0 = 2 * i;
                var c1 = c0 + 1;

                for (var r = 0; r < n; r++)
                {
                    var a = temp[r, c0];
                    var b = temp[r, c1];
                    result[r, i]                  = (a + b) * invSqrt2;
                    result[r, timelikeStart + i]  = (a - b) * invSqrt2;
                }
            }

            // Tail columns: verbatim copy.
            for (var k = 0; k < tailDim; k++)
                for (var r = 0; r < n; r++)
                    result[r, nullPairs + k] = temp[r, twoR + k];
        }

        return result;
    }

    /// <summary>
    /// Converts a similarity matrix from diagonal-metric basis coordinates to Witt
    /// basis coordinates via the inverse two-sided change of basis A' = Sᵀ · A · S,
    /// where S = P · H is the orthogonal change-of-basis matrix.
    /// 
    /// <para>
    /// The inverse index mapping applies the inverse Hadamard transform and inverse
    /// permutation. Since the Hadamard matrix H is involutory (H² = I), the Hadamard
    /// portion is structurally identical to the forward transform; only the permutation
    /// direction differs (Metric indices → Witt indices).
    /// </para>
    /// <para>
    /// The resulting matrix can be passed to
    /// <see cref="WittQuadraticSpace.SimilitudeFromSimilarityMatrix"/> to obtain the equivalent
    /// Witt similitude.
    /// </para>
    /// </summary>
    /// <param name="matrix">A square similarity matrix in diagonal-metric basis coordinates.</param>
    /// <returns>The equivalent similarity matrix in Witt basis coordinates.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="matrix"/> is not a square n×n matrix.
    /// </exception>
    public RealMatrix MetricToWittMatrix(RealMatrix matrix)
    {
        // ── Validation: the matrix must be square of the space dimension. ──
        var n = _dimensions;

        if (matrix.RowCount != n || matrix.ColumnCount != n)
            throw new ArgumentException(
                $"Matrix must be square ({n}×{n}).",
                nameof(matrix)
            );

        // ── Hoist the cached signature data into locals. ──
        var nullPairs    = _nullPairCount;
        var tailDim      = _tailDim;
        var timelikeStart = _timelikeStart;
        var invSqrt2     = InvSqrt2;
        var twoR         = 2 * nullPairs;

        // Fresh n×n output (always dense).
        var result = RealMatrix.Build.Dense(n, n);

        // Fast path: no null pairs (pure Euclidean OR pure anti-Euclidean).
        // S = I, so the two-sided transform is the identity.
        if (nullPairs == 0)
        {
            matrix.CopyTo(result);
            return result;
        }

        // ── Dense path: two O(n²) passes over column-major backing arrays. ──
        if (matrix is DenseMatrix denseSrc && result is DenseMatrix denseDst)
        {
            var src = denseSrc.Values;
            var dst = denseDst.Values;

            // Scratch buffer holding the intermediate product Sᵀ · A (column-major).
            var temp = new double[n * n];

            // ── Pass 1: Left multiply by Sᵀ — transform rows within each column ──
            // Every column is mapped through the INVERSE vector transform: the pair
            // coordinates are re-interleaved from the scattered metric slots.
            for (var c = 0; c < n; c++)
            {
                var off = c * n;

                for (var i = 0; i < nullPairs; i++)
                {
                    var a = src[off + i];                    // spacelike row of pair i
                    var b = src[off + timelikeStart + i];    // timelike row of pair i
                    temp[off + 2 * i]     = (a + b) * invSqrt2;  // "e" row
                    temp[off + 2 * i + 1] = (a - b) * invSqrt2;  // "f" row
                }

                if (tailDim > 0)
                    Array.Copy(src, off + nullPairs, temp, off + twoR, tailDim);
            }

            // ── Pass 2: Right multiply by S — transform columns ──
            // The new columns (2i, 2i+1) are the Hadamard combinations of the source
            // columns (i, ts+i).  After this pass, dst = Sᵀ · A · S.
            for (var i = 0; i < nullPairs; i++)
            {
                var srcOff0 = i * n;                        // source spacelike column
                var srcOff1 = (timelikeStart + i) * n;      // source timelike column
                var dstOff0 = (2 * i) * n;                  // destination "e" column
                var dstOff1 = dstOff0 + n;                  // destination "f" column

                for (var r = 0; r < n; r++)
                {
                    var a = temp[srcOff0 + r];
                    var b = temp[srcOff1 + r];
                    dst[dstOff0 + r] = (a + b) * invSqrt2;
                    dst[dstOff1 + r] = (a - b) * invSqrt2;
                }
            }

            // Tail columns: verbatim block copy of t whole columns.
            if (tailDim > 0)
                Array.Copy(temp, nullPairs * n, dst, twoR * n, tailDim * n);
        }
        else
        {
            // ── Generic path via indexers (rectangular scratch buffer). ──
            var temp = new double[n, n];

            // Pass 1: row transform (inverse).
            for (var c = 0; c < n; c++)
            {
                for (var i = 0; i < nullPairs; i++)
                {
                    var a = matrix[i, c];
                    var b = matrix[timelikeStart + i, c];
                    temp[2 * i, c]     = (a + b) * invSqrt2;
                    temp[2 * i + 1, c] = (a - b) * invSqrt2;
                }

                for (var k = 0; k < tailDim; k++)
                    temp[twoR + k, c] = matrix[nullPairs + k, c];
            }

            // Pass 2: column transform (inverse).
            for (var i = 0; i < nullPairs; i++)
            {
                for (var r = 0; r < n; r++)
                {
                    var a = temp[r, i];
                    var b = temp[r, timelikeStart + i];
                    result[r, 2 * i]     = (a + b) * invSqrt2;
                    result[r, 2 * i + 1] = (a - b) * invSqrt2;
                }
            }

            // Tail columns: verbatim copy.
            for (var k = 0; k < tailDim; k++)
                for (var r = 0; r < n; r++)
                    result[r, twoR + k] = temp[r, nullPairs + k];
        }

        return result;
    }

    /// <summary>
    /// Identity bridge: converts a square matrix from Witt to Quadratic (Sylvester)
    /// coordinates (protective copy only — the coordinate systems coincide).
    /// </summary>
    /// <param name="matrix">A square matrix in Witt basis coordinates.</param>
    /// <returns>An independent copy, interpreted as Sylvester coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix WittToQuadraticMatrix(RealMatrix matrix)
    {
        // Coordinates coincide — protective copy only.
        return matrix.Clone();
    }

    /// <summary>
    /// Converts a square matrix from metric to Quadratic (Sylvester) coordinates:
    /// the metric→Witt two-sided transform followed by the identity reinterpretation.
    /// </summary>
    /// <param name="matrix">A square matrix in metric basis coordinates.</param>
    /// <returns>The equivalent matrix in Sylvester coordinates.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="matrix"/> is not a square n×n matrix.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix MetricToQuadraticMatrix(RealMatrix matrix)
    {
        // Metric → Witt (Sᵀ·A·S), then reinterpret as Sylvester coordinates.
        return MetricToWittMatrix(matrix);
    }

    /// <summary>
    /// Converts a square matrix from Quadratic (Sylvester) to metric coordinates:
    /// since Sylvester coordinates equal Witt coordinates, this is exactly the Witt→Metric
    /// two-sided transform S·A·Sᵀ.
    /// </summary>
    /// <param name="matrix">A square matrix in Sylvester coordinates.</param>
    /// <returns>The equivalent matrix in metric basis coordinates.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="matrix"/> is not a square n×n matrix.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix QuadraticToMetricMatrix(RealMatrix matrix)
    {
        // Quadratic → Witt is the identity; compose with Witt → Metric (S·A·Sᵀ).
        return WittToMetricMatrix(matrix);
    }

    /// <summary>
    /// Identity bridge: converts a square matrix from Quadratic (Sylvester) to Witt
    /// coordinates (protective copy only).
    /// </summary>
    /// <param name="matrix">A square matrix in Sylvester coordinates.</param>
    /// <returns>An independent copy, interpreted as Witt coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix QuadraticToWittMatrix(RealMatrix matrix)
    {
        // Coordinates coincide — protective copy only.
        return matrix.Clone();
    }


    // ===============================================================================================
    //  § 8 · BIVECTOR COEFFICIENT-MATRIX CONVERSIONS
    //
    //  A bivector is stored as an n×n (skew-symmetric) coefficient matrix C.  Under the
    //  change of basis it transforms as a rank-2 contravariant tensor:
    //          C_m = S · C_w · Sᵀ          (forward)
    //          C_w = Sᵀ · C_m · S          (inverse)
    //  Because S = P·H with H block-diagonal, this is computed in O(n²) by four closed-form
    //  block loops instead of O(n³) matrix products.
    // ===============================================================================================

    /// <summary>
    /// Converts a bivector coefficient matrix from Witt basis coordinates to metric basis
    /// coordinates:  C_m = S · C_w · Sᵀ  (= P·(H·C_w·H)·Pᵀ).
    /// </summary>
    /// <remarks>
    /// <para><b>Precondition:</b> the input must be an n×n matrix (not re-validated here;
    /// malformed inputs surface as index exceptions from the storage layer).</para>
    /// <para>
    /// The matrix is partitioned into four block types by (null-pair / tail) rows and
    /// columns, each handled by a closed-form loop:
    /// <list type="number">
    /// <item><b>pair × pair</b> — 2×2 two-sided Hadamard blocks, scattered to the permuted
    /// metric slots: with c_ab = C_w[2i+a, 2j+b],
    /// C_m[i, j] = ½(c00+c01+c10+c11), C_m[i, ts+j] = ½(c00−c01+c10−c11),
    /// C_m[ts+i, j] = ½(c00+c01−c10−c11), C_m[ts+i, ts+j] = ½(c00−c01−c10+c11).</item>
    /// <item><b>pair rows × tail cols</b> — row-side Hadamard only:
    /// C_m[i, r+k] = (c0+c1)/√2, C_m[ts+i, r+k] = (c0−c1)/√2 with c0 = C_w[2i, 2r+k],
    /// c1 = C_w[2i+1, 2r+k].</item>
    /// <item><b>tail rows × pair cols</b> — column-side Hadamard only:
    /// C_m[r+k, j] = (c0+c1)/√2, C_m[r+k, ts+j] = (c0−c1)/√2 with c0 = C_w[2r+k, 2j],
    /// c1 = C_w[2r+k, 2j+1].</item>
    /// <item><b>tail × tail</b> — verbatim copy with index shift.</item>
    /// </list>
    /// </para>
    /// <para>
    /// Total cost: O(n²) — 16r² + 8rt flops plus t² copies — instead of the O(n³) cost of
    /// two general matrix products.  Skew-symmetry is preserved analytically by these
    /// formulas (transposed entries are exact algebraic negations of one another and the
    /// structural zeros remain exactly zero), so no post-hoc symmetrization is required.
    /// The input matrix is never modified; a freshly allocated dense result is returned.
    /// </para>
    /// </remarks>
    /// <param name="bivectorCoefficientMatrix">An n×n coefficient matrix in Witt coordinates.</param>
    /// <returns>The equivalent n×n coefficient matrix in metric coordinates.</returns>
    public RealMatrix WittToMetricBivectorCoefficients(RealMatrix bivectorCoefficientMatrix)
    {
        var Cw = bivectorCoefficientMatrix;
        var n = _dimensions;
        // Hoisted signature data.
        var nullPairs    = _nullPairCount;
        var tailDim      = _tailDim;
        var timelikeStart = _timelikeStart;
        var twoR         = 2 * nullPairs;

        // Fresh dense output.
        var Cm = DenseMatrix.Build.Dense(n, n);

        // ── Dense path: direct column-major access.  Element (row, col) is at
        //    Values[col·n + row]. ──
        if (Cw is DenseMatrix denseW && Cm is DenseMatrix denseM)
        {
            var wVals = denseW.Values;
            var mVals = denseM.Values;
            var invSqrt2 = InvSqrt2;

            // Block 1: 2x2 Hadamard blocks for null pairs.
            // Rows and columns both belong to null pairs: apply the two-sided 2×2
            // Hadamard transform and scatter the four results to the permuted metric
            // slots (spacelike i / timelike ts+i on each side).
            for (int i = 0; i < nullPairs; i++)
            {
                for (int j = 0; j < nullPairs; j++)
                {
                    // Source Witt slots: rows (2i, 2i+1), columns (2j, 2j+1).
                    int w_row_0 = 2 * i;
                    int w_row_1 = 2 * i + 1;
                    int w_col_0 = 2 * j;
                    int w_col_1 = 2 * j + 1;

                    // 2×2 source sub-block c_ab = Cw[2i+a, 2j+b].
                    double c_00 = wVals[w_col_0 * n + w_row_0];
                    double c_01 = wVals[w_col_1 * n + w_row_0];
                    double c_10 = wVals[w_col_0 * n + w_row_1];
                    double c_11 = wVals[w_col_1 * n + w_row_1];

                    // Destination metric slots: rows (i, ts+i), columns (j, ts+j).
                    int m_row_0 = i;
                    int m_row_1 = timelikeStart + i;
                    int m_col_0 = j;
                    int m_col_1 = timelikeStart + j;

                    // Two-sided Hadamard combinations (entries of H₂·C·H₂, scaled by ½).
                    mVals[m_col_0 * n + m_row_0] = 0.5 * (c_00 + c_01 + c_10 + c_11);
                    mVals[m_col_1 * n + m_row_0] = 0.5 * (c_00 - c_01 + c_10 - c_11);
                    mVals[m_col_0 * n + m_row_1] = 0.5 * (c_00 + c_01 - c_10 - c_11);
                    mVals[m_col_1 * n + m_row_1] = 0.5 * (c_00 - c_01 - c_10 + c_11);
                }
            }

            // Block 2: Witt null-pair rows, tail columns.
            // The Hadamard factor is the identity on the tail, so only the row side is
            // transformed; the column permutation maps Witt tail col 2r+k to metric
            // tail col r+k.
            for (int i = 0; i < nullPairs; i++)
            {
                for (int k = 0; k < tailDim; k++)
                {
                    int w_col = twoR + k;
                    int m_col = nullPairs + k;

                    double c_0 = wVals[w_col * n + 2 * i];
                    double c_1 = wVals[w_col * n + 2 * i + 1];

                    mVals[m_col * n + i]                  = (c_0 + c_1) * invSqrt2;
                    mVals[m_col * n + timelikeStart + i]  = (c_0 - c_1) * invSqrt2;
                }
            }

            // Block 3: tail rows, Witt null-pair columns.
            // Mirror image of Block 2: only the column side is transformed.
            for (int k = 0; k < tailDim; k++)
            {
                int w_row = twoR + k;
                int m_row = nullPairs + k;

                for (int j = 0; j < nullPairs; j++)
                {
                    double c_0 = wVals[(2 * j) * n + w_row];
                    double c_1 = wVals[(2 * j + 1) * n + w_row];

                    mVals[j * n + m_row]                          = (c_0 + c_1) * invSqrt2;
                    mVals[(timelikeStart + j) * n + m_row]       = (c_0 - c_1) * invSqrt2;
                }
            }

            // Block 4: tail rows, tail columns (simple copy).
            // Both Hadamard factors are the identity here — pure index shift.
            for (int k = 0; k < tailDim; k++)
            {
                for (int l = 0; l < tailDim; l++)
                {
                    int w_row = twoR + k;
                    int w_col = twoR + l;
                    int m_row = nullPairs + k;
                    int m_col = nullPairs + l;

                    mVals[m_col * n + m_row] = wVals[w_col * n + w_row];
                }
            }
        }
        else
        {
            // ── Fallback for sparse / non-dense matrices via the generic indexer. ──
            // Same four block formulas, element-at-a-time.

            // Block 1: pair × pair — two-sided 2×2 Hadamard blocks.
            for (int i = 0; i < nullPairs; i++)
            {
                for (int j = 0; j < nullPairs; j++)
                {
                    double c_00 = Cw[2 * i, 2 * j];
                    double c_01 = Cw[2 * i, 2 * j + 1];
                    double c_10 = Cw[2 * i + 1, 2 * j];
                    double c_11 = Cw[2 * i + 1, 2 * j + 1];

                    Cm[i, j]                       = 0.5 * (c_00 + c_01 + c_10 + c_11);
                    Cm[i, timelikeStart + j]       = 0.5 * (c_00 - c_01 + c_10 - c_11);
                    Cm[timelikeStart + i, j]       = 0.5 * (c_00 + c_01 - c_10 - c_11);
                    Cm[timelikeStart + i, timelikeStart + j] = 0.5 * (c_00 - c_01 - c_10 + c_11);
                }
            }

            // Block 2: pair rows × tail columns — row-side Hadamard only.
            for (int i = 0; i < nullPairs; i++)
            {
                for (int k = 0; k < tailDim; k++)
                {
                    double c_0 = Cw[2 * i, twoR + k];
                    double c_1 = Cw[2 * i + 1, twoR + k];
                    Cm[i, nullPairs + k]                  = (c_0 + c_1) * InvSqrt2;
                    Cm[timelikeStart + i, nullPairs + k]  = (c_0 - c_1) * InvSqrt2;
                }
            }

            // Block 3: tail rows × pair columns — column-side Hadamard only.
            for (int k = 0; k < tailDim; k++)
            {
                for (int j = 0; j < nullPairs; j++)
                {
                    double c_0 = Cw[twoR + k, 2 * j];
                    double c_1 = Cw[twoR + k, 2 * j + 1];
                    Cm[nullPairs + k, j]                       = (c_0 + c_1) * InvSqrt2;
                    Cm[nullPairs + k, timelikeStart + j]       = (c_0 - c_1) * InvSqrt2;
                }
            }

            // Block 4: tail × tail — verbatim copy with index shift.
            for (int k = 0; k < tailDim; k++)
            {
                for (int l = 0; l < tailDim; l++)
                {
                    Cm[nullPairs + k, nullPairs + l] = Cw[twoR + k, twoR + l];
                }
            }
        }

        return Cm;
    }

    /// <summary>
    /// Converts a bivector coefficient matrix from metric basis coordinates to Witt basis
    /// coordinates:  C_w = Sᵀ · C_m · S  (= Pᵀ·(H·C_m·H)·P).
    /// </summary>
    /// <remarks>
    /// <para><b>Precondition:</b> the input must be an n×n matrix (not re-validated here;
    /// malformed inputs surface as index exceptions from the storage layer).</para>
    /// <para>
    /// Structurally identical to the forward conversion — the four block formulas are the
    /// same Hadamard combinations with source and destination index maps exchanged, a
    /// consequence of H₂ being symmetric and involutory and of P being a permutation.
    /// Cost: O(n²); skew-symmetry is preserved analytically; inputs are never modified;
    /// a freshly allocated dense result is returned.
    /// </para>
    /// </remarks>
    /// <param name="bivectorCoefficientMatrix">An n×n coefficient matrix in metric coordinates.</param>
    /// <returns>The equivalent n×n coefficient matrix in Witt coordinates.</returns>
    public RealMatrix MetricToWittBivectorCoefficients(RealMatrix bivectorCoefficientMatrix)
    {
        var Cm = bivectorCoefficientMatrix;
        var n = _dimensions;
        // Hoisted signature data.
        var nullPairs    = _nullPairCount;
        var tailDim      = _tailDim;
        var timelikeStart = _timelikeStart;
        var twoR         = 2 * nullPairs;

        // Fresh dense output.
        var Cw = DenseMatrix.Build.Dense(n, n);

        // ── Dense path: direct column-major access (element (row, col) at
        //    Values[col·n + row]). ──
        if (Cm is DenseMatrix denseM && Cw is DenseMatrix denseW)
        {
            var mVals = denseM.Values;
            var wVals = denseW.Values;
            var invSqrt2 = InvSqrt2;

            // Block 1: 2x2 Hadamard blocks.
            // Gather the four metric slots of the (pair i, pair j) block, apply the
            // two-sided Hadamard combination, and interleave the results into the Witt
            // pair slots (rows 2i/2i+1, columns 2j/2j+1).
            for (int i = 0; i < nullPairs; i++)
            {
                for (int j = 0; j < nullPairs; j++)
                {
                    // Source metric slots: rows (i, ts+i), columns (j, ts+j).
                    int m_row_0 = i;
                    int m_row_1 = timelikeStart + i;
                    int m_col_0 = j;
                    int m_col_1 = timelikeStart + j;

                    // 2×2 source sub-block c_ab = Cm[(pair-i slot a), (pair-j slot b)].
                    double c_00 = mVals[m_col_0 * n + m_row_0];
                    double c_01 = mVals[m_col_1 * n + m_row_0];
                    double c_10 = mVals[m_col_0 * n + m_row_1];
                    double c_11 = mVals[m_col_1 * n + m_row_1];

                    // Destination Witt slots: rows (2i, 2i+1), columns (2j, 2j+1).
                    int w_row_0 = 2 * i;
                    int w_row_1 = 2 * i + 1;
                    int w_col_0 = 2 * j;
                    int w_col_1 = 2 * j + 1;

                    // Two-sided Hadamard combinations (entries of H₂·C·H₂, scaled by ½).
                    wVals[w_col_0 * n + w_row_0] = 0.5 * (c_00 + c_01 + c_10 + c_11);
                    wVals[w_col_1 * n + w_row_0] = 0.5 * (c_00 - c_01 + c_10 - c_11);
                    wVals[w_col_0 * n + w_row_1] = 0.5 * (c_00 + c_01 - c_10 - c_11);
                    wVals[w_col_1 * n + w_row_1] = 0.5 * (c_00 - c_01 - c_10 + c_11);
                }
            }

            // Block 2: Metric null-pair rows, tail columns.
            // Row-side inverse Hadamard: gather the spacelike/timelike rows of pair i
            // and re-interleave them into Witt rows (2i, 2i+1); the tail column shifts
            // from metric slot r+k to Witt slot 2r+k.
            for (int i = 0; i < nullPairs; i++)
            {
                for (int k = 0; k < tailDim; k++)
                {
                    int m_col = nullPairs + k;
                    int w_col = twoR + k;

                    double c_0 = mVals[m_col * n + i];
                    double c_1 = mVals[m_col * n + timelikeStart + i];

                    wVals[w_col * n + 2 * i]     = (c_0 + c_1) * invSqrt2;
                    wVals[w_col * n + 2 * i + 1] = (c_0 - c_1) * invSqrt2;
                }
            }

            // Block 3: tail rows, Metric null-pair columns.
            // Column-side inverse Hadamard — mirror image of Block 2.
            for (int k = 0; k < tailDim; k++)
            {
                int m_row = nullPairs + k;
                int w_row = twoR + k;

                for (int j = 0; j < nullPairs; j++)
                {
                    double c_0 = mVals[j * n + m_row];
                    double c_1 = mVals[(timelikeStart + j) * n + m_row];

                    wVals[(2 * j) * n + w_row]     = (c_0 + c_1) * invSqrt2;
                    wVals[(2 * j + 1) * n + w_row] = (c_0 - c_1) * invSqrt2;
                }
            }

            // Block 4: tail rows, tail columns.
            // Identity on both sides — verbatim copy with index shift.
            for (int k = 0; k < tailDim; k++)
            {
                for (int l = 0; l < tailDim; l++)
                {
                    int m_row = nullPairs + k;
                    int m_col = nullPairs + l;
                    int w_row = twoR + k;
                    int w_col = twoR + l;

                    wVals[w_col * n + w_row] = mVals[m_col * n + m_row];
                }
            }
        }
        else
        {
            // ── Fallback for sparse / non-dense matrices via the generic indexer. ──

            // Block 1: pair × pair — two-sided 2×2 Hadamard blocks.
            for (int i = 0; i < nullPairs; i++)
            {
                for (int j = 0; j < nullPairs; j++)
                {
                    double c_00 = Cm[i, j];
                    double c_01 = Cm[i, timelikeStart + j];
                    double c_10 = Cm[timelikeStart + i, j];
                    double c_11 = Cm[timelikeStart + i, timelikeStart + j];

                    Cw[2 * i, 2 * j]         = 0.5 * (c_00 + c_01 + c_10 + c_11);
                    Cw[2 * i, 2 * j + 1]     = 0.5 * (c_00 - c_01 + c_10 - c_11);
                    Cw[2 * i + 1, 2 * j]     = 0.5 * (c_00 + c_01 - c_10 - c_11);
                    Cw[2 * i + 1, 2 * j + 1] = 0.5 * (c_00 - c_01 - c_10 + c_11);
                }
            }

            // Block 2: pair rows × tail columns — row-side inverse Hadamard only.
            for (int i = 0; i < nullPairs; i++)
            {
                for (int k = 0; k < tailDim; k++)
                {
                    double c_0 = Cm[i, nullPairs + k];
                    double c_1 = Cm[timelikeStart + i, nullPairs + k];
                    Cw[2 * i, twoR + k]     = (c_0 + c_1) * InvSqrt2;
                    Cw[2 * i + 1, twoR + k] = (c_0 - c_1) * InvSqrt2;
                }
            }

            // Block 3: tail rows × pair columns — column-side inverse Hadamard only.
            for (int k = 0; k < tailDim; k++)
            {
                for (int j = 0; j < nullPairs; j++)
                {
                    double c_0 = Cm[nullPairs + k, j];
                    double c_1 = Cm[nullPairs + k, timelikeStart + j];
                    Cw[twoR + k, 2 * j]     = (c_0 + c_1) * InvSqrt2;
                    Cw[twoR + k, 2 * j + 1] = (c_0 - c_1) * InvSqrt2;
                }
            }

            // Block 4: tail × tail — verbatim copy with index shift.
            for (int k = 0; k < tailDim; k++)
            {
                for (int l = 0; l < tailDim; l++)
                {
                    Cw[twoR + k, twoR + l] = Cm[nullPairs + k, nullPairs + l];
                }
            }
        }

        return Cw;
    }


    // ===============================================================================================
    //  § 9 · SUBSPACE CONVERSIONS
    // ===============================================================================================

    /// <summary>
    /// Converts a Witt subspace to a metric subspace.
    /// <para>
    /// The basis matrix (columns = spanning vectors) is converted column-by-column with
    /// the orthogonal map S.  Because X_m = S·X_w satisfies
    /// X_mᵀ·G_m·X_m = X_wᵀ·G_w·X_w, the restricted bilinear form — and hence the metric
    /// character of the span (B-orthonormality, Gram determinant, induced signature) — is
    /// preserved exactly; the subspace weight is a plain scalar and is carried over
    /// unchanged.  The trailing Boolean argument marks the converted basis as final
    /// (already orthonormal/validated), so the receiving space does not re-process it.
    /// </para>
    /// </summary>
    /// <param name="subspace">A subspace of <see cref="BaseWittSpace"/>.</param>
    /// <returns>The equivalent subspace of <see cref="BaseMetricSpace"/>.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="subspace"/> does not belong to this converter's
    /// <see cref="BaseWittSpace"/> instance (reference equality).
    /// </exception>
    public CanonicalSubspace WittToMetricSubspace(WittSubspace subspace)
    {
        // Membership check: object-level conversions only make sense between the three
        // linked space instances created by this converter.
        if (subspace.BaseSpace != BaseWittSpace)
            throw new ArgumentException("Subspace does not belong to the base Witt space.");

        // Convert the basis columns (S), carry over the weight unchanged, and flag the
        // basis as final — S preserves B-orthonormality exactly, so no re-processing is
        // needed in the target space.
        return BaseMetricSpace.Subspace(
            WittToMetricColumnVectors(subspace.BasisMatrix), 
            subspace.Weight, 
            true
        );
    }

    /// <summary>
    /// Converts a metric subspace to a Witt subspace.
    /// <para>
    /// The basis matrix is converted column-by-column with the inverse orthogonal map Sᵀ;
    /// the metric Gram of the basis is invariant, the weight is carried over unchanged,
    /// and the trailing Boolean marks the converted basis as final.
    /// </para>
    /// </summary>
    /// <param name="subspace">A subspace of <see cref="BaseMetricSpace"/>.</param>
    /// <returns>The equivalent subspace of <see cref="BaseWittSpace"/>.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="subspace"/> does not belong to this converter's
    /// <see cref="BaseMetricSpace"/> instance (reference equality).
    /// </exception>
    public WittSubspace MetricToWittSubspace(CanonicalSubspace subspace)
    {
        // Membership check against the linked metric space instance.
        if (subspace.BaseSpace != BaseMetricSpace)
            throw new ArgumentException("Subspace does not belong to the base metric space.");

        // Convert the basis columns (Sᵀ), carry over the weight, flag the basis as final.
        return BaseWittSpace.Subspace(
            MetricToWittColumnVectors(subspace.BasisMatrix), 
            subspace.Weight, 
            true
        );
    }


    // ===============================================================================================
    //  § 10 · BIVECTOR OBJECT CONVERSIONS
    // ===============================================================================================

    /// <summary>
    /// Converts a Witt bivector to a metric bivector.
    /// 
    /// <para>
    /// <b>Mathematical basis:</b> The bivector coefficient matrix C transforms as a rank-2
    /// contravariant tensor under the change of basis: C_m = S · C_w · Sᵀ, which for the
    /// block-diagonal Hadamard factor H reduces to operating directly on the 2×2
    /// sub-blocks of C (with the permutation P folded into the destination indices).
    /// This applies the transformation in O(N²) time, bypassing the O(N³) cost of
    /// general dense matrix multiplication.
    /// </para>
    /// <para>
    /// The strict skew-symmetry of C is analytically preserved by these formulas (each
    /// pair of transposed output entries are exact algebraic negations of one another,
    /// and the structural zeros remain exactly zero), eliminating the need to call
    /// <c>EnforceSkewSymmetryInPlace()</c>.
    /// </para>
    /// </summary>
    /// <param name="bivector">A bivector of <see cref="BaseWittSpace"/>.</param>
    /// <returns>The equivalent bivector of <see cref="BaseMetricSpace"/>.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="bivector"/> does not belong to this converter's
    /// <see cref="BaseWittSpace"/> instance.
    /// </exception>
    public CanonicalBivector WittToMetricBivector(WittBivector bivector)
    {
        // Membership check against the linked Witt space instance.
        if (bivector.BaseSpace != BaseWittSpace)
            throw new ArgumentException("Bivector does not belong to the base Witt space.");

        // Convert the skew-symmetric coefficient matrix C_w ↦ S·C_w·Sᵀ, then re-wrap it
        // as a metric-space bivector object.
        var Cm = WittToMetricBivectorCoefficients(bivector.CoefficientsMatrix);

        return BaseMetricSpace.BivectorFromCoefficientsMatrix(Cm);
    }

    /// <summary>
    /// Converts a metric bivector to a Witt bivector.
    /// 
    /// <para>
    /// Applies the inverse two-sided transform C_w = Sᵀ · C_m · S. Since H is involutory
    /// (H² = I), the inverse transform formulas are structurally identical to the forward
    /// transform.
    /// </para>
    /// </summary>
    /// <param name="bivector">A bivector of <see cref="BaseMetricSpace"/>.</param>
    /// <returns>The equivalent bivector of <see cref="BaseWittSpace"/>.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="bivector"/> does not belong to this converter's
    /// <see cref="BaseMetricSpace"/> instance.
    /// </exception>
    public WittBivector MetricToWittBivector(CanonicalBivector bivector)
    {
        // Membership check against the linked metric space instance.
        if (bivector.BaseSpace != BaseMetricSpace)
            throw new ArgumentException("Bivector does not belong to the base metric space.");

        // Convert the coefficient matrix C_m ↦ Sᵀ·C_m·S, then re-wrap as a Witt bivector.
        var Cw = MetricToWittBivectorCoefficients(bivector.CoefficientsMatrix);

        return BaseWittSpace.BivectorFromCoefficientsMatrix(Cw);
    }

    /// <summary>
    /// Identity bridge: converts a Witt bivector to a Quadratic (Sylvester) bivector by
    /// re-wrapping the identical coefficient matrix in the Sylvester space (the two
    /// coordinate systems coincide).
    /// </summary>
    /// <param name="bivector">A bivector of <see cref="BaseWittSpace"/>.</param>
    /// <returns>The equivalent bivector of <see cref="BaseQuadraticSpace"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SylvesterBivector WittToQuadraticBivector(WittBivector bivector)
    {
        // Coordinates coincide — reinterpret the coefficient matrix directly.
        return BaseQuadraticSpace.BivectorFromCoefficientsMatrix(bivector.CoefficientsMatrix);
    }
    
    /// <summary>
    /// Identity bridge: converts a Quadratic (Sylvester) bivector to a Witt bivector by
    /// re-wrapping the identical coefficient matrix in the Witt space.
    /// </summary>
    /// <param name="bivector">A bivector of <see cref="BaseQuadraticSpace"/>.</param>
    /// <returns>The equivalent bivector of <see cref="BaseWittSpace"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public WittBivector QuadraticToWittBivector(SylvesterBivector bivector)
    {
        // Coordinates coincide — reinterpret the coefficient matrix directly.
        return BaseWittSpace.BivectorFromCoefficientsMatrix(bivector.CoefficientsMatrix);
    }


    // ===============================================================================================
    //  § 11 · SIMILITUDE CONVERSIONS
    //
    //  A similitude is a uniform scaling composed with a product of metric reflections
    //  (Cartan–Dieudonné).  It is stored as a matrix of reflection normal vectors plus a
    //  scalar scale factor; converting the normals with S (resp. Sᵀ) converts the whole
    //  similitude, because reflections conjugate to reflections under orthogonal maps.
    // ===============================================================================================

    /// <summary>
    /// Converts a Witt similitude to a metric similitude.
    /// 
    /// <para>
    /// <b>Mathematical basis:</b> A similarity transformation is composed of a sequence of 
    /// metric reflections and a uniform scaling factor. Because the change of basis matrix H 
    /// is orthogonal, it preserves the metric inner product exactly. Applying H to the 
    /// reflection normal vectors yields a sequence of reflections that acts identically in the 
    /// new coordinate system without requiring re-normalization.
    /// </para>
    /// <para>
    /// Concretely, the reflection with normal n has matrix R(n) = I − 2·n·nᵀ·G/(nᵀ·G·n);
    /// conjugation by the orthogonal S gives S·R(n)·Sᵀ = R(S·n), and the scale factor — a
    /// plain scalar — is unaffected.  Hence converting the normal columns and copying the
    /// scale converts the similitude exactly.
    /// </para>
    /// </summary>
    /// <param name="similitude">A similitude of <see cref="BaseWittSpace"/>.</param>
    /// <returns>The equivalent similitude of <see cref="BaseMetricSpace"/>.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="similitude"/> does not belong to this converter's
    /// <see cref="BaseWittSpace"/> instance.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSimilitude WittToMetricSimilitude(WittSimilitude similitude)
    {
        // Membership check against the linked Witt space instance.
        if (similitude.BaseSpace != BaseWittSpace)
            throw new ArgumentException("Similitude does not belong to the base Witt space.", nameof(similitude));
    
        // Alternative construction route (kept for reference): rebuild the full similarity
        // matrix in Witt coordinates and transport it with the two-sided transform, then
        // let the metric space factor it again.  Useful e.g. for purely hyperbolic spaces
        // (p = q) where null-pair columns have zero metric norm and direct scale
        // extraction in the Witt basis fails.  See WittToMetricMatrix.
        // return BaseMetricSpace.SimilitudeFromSimilarityMatrix(
        //     ToMetricSimilarityMatrix(wittSimilitude.GetSimilarityMatrix())
        // );
        
        // Preferred route: convert each reflection normal with S (reflections conjugate
        // to reflections; normalization status is preserved exactly) and carry over the
        // scalar scale factor unchanged.
        return BaseMetricSpace.Similitude(
            WittToMetricColumnVectors(similitude.ReflectionVectorsMatrix), 
            similitude.ScalingFactor
        );
    }
    
    /// <summary>
    /// Converts a metric similitude to a Witt similitude.
    /// 
    /// <para>
    /// Applies the inverse coordinate transformation to the reflection normals. The inverse 
    /// Hadamard transform is used, which is structurally identical to the forward transform 
    /// due to the involutory property of H (H² = I).
    /// </para>
    /// <para>
    /// As in the forward direction, the scalar scale factor is invariant and is copied
    /// unchanged.
    /// </para>
    /// </summary>
    /// <param name="similitude">A similitude of <see cref="BaseMetricSpace"/>.</param>
    /// <returns>The equivalent similitude of <see cref="BaseWittSpace"/>.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="similitude"/> does not belong to this converter's
    /// <see cref="BaseMetricSpace"/> instance.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public WittSimilitude MetricToWittSimilitude(CanonicalSimilitude similitude)
    {
        // Membership check against the linked metric space instance.
        if (similitude.BaseSpace != BaseMetricSpace)
            throw new ArgumentException("Similitude does not belong to the base metric space.", nameof(similitude));
        
        // Alternative construction route (kept for reference): transport the full
        // similarity matrix with the inverse two-sided transform.  See MetricToWittMatrix.
        // return BaseWittSpace.SimilitudeFromSimilarityMatrix(
        //     ToWittSimilarityMatrix(metricSimilitude.GetSimilarityMatrix())
        // );
        
        // Preferred route: convert each reflection normal with Sᵀ and copy the scale.
        return BaseWittSpace.Similitude(
            MetricToWittColumnVectors(similitude.ReflectionVectorsMatrix), 
            similitude.ScalingFactor
        );
    }
    
}