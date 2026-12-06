namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;


/// <summary>
/// exp(L) for a bivector generator L = C·M, where C = w(u vᵀ − v uᵀ) is the coefficient matrix of w·(u ∧ v).
/// The representation is computed from the Gram entries of (u, v) only.
/// <para>
/// Gram matrix of (u, v): G = [[g11, g12], [g12, g22]], with det G = g11·g22 − g12². The plane is elliptic
/// when det G &gt; 0 and hyperbolic when det G ≤ 0. The sine-type factor S is sinc for elliptic planes and
/// sinhc for hyperbolic ones.
/// </para>
/// <para>
/// ReflectionPair: exp(L) = R(n₁)·R(n₂). Let (P, Q) be the Jacobi basis of the plane. P and Q are
/// metric-orthogonal combinations of u and v, and P belongs to the Gram eigenvalue λ_P of larger magnitude,
/// with λ_Q = det G / λ_P. Then w·(u ∧ v) = ε·w·(P ∧ Q), where ε = ±1 is the orientation. Set
/// P̂ = P/√|λ_P|, ψ = ¼·ε·w·√|det G|, and σ = sign(λ_P). The normals are
///   n₁ = ch·P̂ − κ·Q,   n₂ = ch·P̂ + κ·Q,
/// where ch = cos ψ and κ = σ·ε·w·√|λ_P|·S(ψ)/4 for elliptic planes, and ch = cosh ψ with the same κ form
/// for hyperbolic planes. Both normals satisfy ⟨n, n⟩ = σ, so the reflections are defined. The pair is
/// symmetric about P̂, with ψ on each side, so the two normals differ by the total angle 2ψ.
/// </para>
/// <para>
/// ClosedForm, used when |λ_P| ≤ NearNullPlaneRatio·μ·E. Here E = ‖u‖² + ‖v‖² and μ = max|M_ij|, as supplied
/// by the caller. The form is exp(L) = I + F₁·L + F₂·L², where L³ = −w²·det G·L, F₁ = S(φ), and
/// F₂ = ½·S(φ/2)². Here φ = |w|·√|det G|. This form is used for nearly or fully null planes, where the
/// reflection pair loses accuracy.
/// </para>
/// </summary>
/// <param name="Kind">Which representation is stored; the other fields are meaningful only for that kind.</param>
/// <param name="N1U">Coefficient of u in the first normal n₁ (ReflectionPair).</param>
/// <param name="N1V">Coefficient of v in the first normal n₁ (ReflectionPair).</param>
/// <param name="N2U">Coefficient of u in the second normal n₂ (ReflectionPair).</param>
/// <param name="N2V">Coefficient of v in the second normal n₂ (ReflectionPair).</param>
/// <param name="F1">Coefficient F₁ of L in the closed form (ClosedForm).</param>
/// <param name="F2">Coefficient F₂ of L² in the closed form (ClosedForm).</param>
internal readonly record struct PlaneExponential(
    PlaneExponential.PlaneExponentialKind Kind,
    double N1U, double N1V, double N2U, double N2V,
    double F1, double F2)
{

    /// <summary>
    /// Representation chosen by PlaneExponential.Analyze.
    /// </summary>
    public enum PlaneExponentialKind
    {
        /// <summary>exp(L) is the identity. Used when the weight is zero or the Euclidean scale is not positive.</summary>
        Identity,

        /// <summary>exp(L) = R(n₁)·R(n₂), where R(n) is the reflection in a non-null normal n. Stored as the two normals.</summary>
        ReflectionPair,

        /// <summary>exp(L) = I + F₁·L + F₂·L². Stored as the two scalars F₁ and F₂.</summary>
        ClosedForm
    }

    /// <summary>
    /// Threshold factor 1/32. The closed form is used when |λ_P| ≤ NearNullPlaneRatio·μ·E.
    /// </summary>
    public const double NearNullPlaneRatio = 1.0 / 32.0;

    /// <summary>
    /// Computes the representation of exp(L) for the plane spanned by u and v, with weight w, from the Gram
    /// entries of (u, v). Throws ArgumentException when a Gram entry or the weight is not finite, and
    /// ArgumentOutOfRangeException when the exponential overflows double precision. A Euclidean scale that is
    /// not positive, or is NaN, returns the identity without an error.
    /// </summary>
    /// <param name="g11">⟨u, u⟩.</param>
    /// <param name="g12">⟨u, v⟩.</param>
    /// <param name="g22">⟨v, v⟩.</param>
    /// <param name="euclideanScale">E = ‖u‖² + ‖v‖², supplied by the caller.</param>
    /// <param name="metricEntryScale">μ = max|M_ij|, supplied by the caller.</param>
    /// <param name="weight">Bivector weight w of u ∧ v.</param>
    /// <returns>The stored representation of exp(L).</returns>
    public static PlaneExponential Analyze(double g11, double g12, double g22, double euclideanScale, double metricEntryScale, double weight)
    {
        // Reject non-finite Gram entries and weight
        if (!double.IsFinite(g11) || !double.IsFinite(g12) || !double.IsFinite(g22) || !double.IsFinite(weight))
            throw new ArgumentException("Bivector basis or weight is not finite.");

        // Zero weight, or a scale that is not positive: exp(L) = I
        if (weight == 0.0 || !(euclideanScale > 0.0))
            return new PlaneExponential(PlaneExponentialKind.Identity, 0, 0, 0, 0, 0, 0);

        // Determinant of the Gram matrix, and the plane type
        var det = QuadraticSpacesUtils.Determinant2x2Symmetric(g11, g22, g12);
        var elliptic = det > 0.0;

        // Eigenvalues of G are mean ± radius. The eigenvalue of larger magnitude is λ_P, and
        // pivotFirst records whether it is mean + radius
        var mean = 0.5 * (g11 + g22);
        var radius = double.Hypot(0.5 * (g11 - g22), g12);
        var pivotFirst = mean >= 0.0;
        var lambdaP = pivotFirst ? mean + radius : mean - radius;

        // Nearly or fully null plane: the closed form replaces the reflection pair
        if (!(Math.Abs(lambdaP) > NearNullPlaneRatio * metricEntryScale * euclideanScale))
        {
            // F₁ = S(φ) and F₂ = ½·S(φ/2)², with φ = |w|·√|det G|
            var phi = Math.Abs(weight) * Math.Sqrt(Math.Abs(det));
            var f1 = elliptic ? QuadraticSpacesUtils.Sinc(phi) : QuadraticSpacesUtils.Sinhc(phi);
            var half = elliptic ? QuadraticSpacesUtils.Sinc(0.5 * phi) : QuadraticSpacesUtils.Sinhc(0.5 * phi);
            var f2 = 0.5 * half * half;

            if (!double.IsFinite(f1) || !double.IsFinite(f2))
                throw new ArgumentOutOfRangeException(nameof(weight), "exp of the bivector overflows double precision.");

            return new PlaneExponential(PlaneExponentialKind.ClosedForm, 0, 0, 0, 0, f1, f2);
        }

        // Jacobi rotation. s = sin θ and c = cos θ with θ = ½·atan2(2g12, g11 − g22), so (c, s) is the
        // eigenvector for mean + radius. Then w1 = c·u + s·v and w2 = −s·u + c·v, with w1 ∧ w2 = u ∧ v
        var (s, c) = Math.SinCos(0.5 * Math.Atan2(2.0 * g12, g11 - g22));

        // Assign P to the eigenvector of λ_P, and Q to the other one. orientation is ε, with u ∧ v = ε·P ∧ Q
        double pu, pv, qu, qv, orientation;
        if (pivotFirst)
        {
            pu = c; pv = s; qu = -s; qv = c; orientation = 1.0;
        }
        else
        {
            pu = -s; pv = c; qu = c; qv = s; orientation = -1.0;
        }

        // √|λ_P|, σ = sign(λ_P), and ψ = ¼·ε·w·√|det G|
        var rP = Math.Sqrt(Math.Abs(lambdaP));
        var sigmaP = lambdaP > 0.0 ? 1.0 : -1.0;
        var halfAngle = 0.25 * orientation * weight * Math.Sqrt(Math.Abs(det));     // ψ, a quarter of the total angle

        // ch = cos ψ or cosh ψ, and sc = S(ψ) = sinc ψ or sinhc ψ
        double ch, sc;
        if (elliptic)
        {
            ch = Math.Cos(halfAngle);
            sc = QuadraticSpacesUtils.Sinc(halfAngle);
        }
        else
        {
            ch = Math.Cosh(halfAngle);
            sc = QuadraticSpacesUtils.Sinhc(halfAngle);
        }

        // Correction coefficient κ = σ·ε·w·√|λ_P|·S(ψ)/4, multiplying Q in the normals
        var kappa = sigmaP * 0.25 * orientation * weight * rP * sc;

        // Common part ch·P̂ of both normals, in (u, v) coefficients
        var headU = ch * pu / rP;
        var headV = ch * pv / rP;

        // Normals n₁ = ch·P̂ − κ·Q and n₂ = ch·P̂ + κ·Q
        var n1u = headU - kappa * qu;
        var n1v = headV - kappa * qv;
        var n2u = headU + kappa * qu;
        var n2v = headV + kappa * qv;

        // Reject overflow in the normals
        if (!double.IsFinite(n1u) || !double.IsFinite(n1v) || !double.IsFinite(n2u) || !double.IsFinite(n2v))
            throw new ArgumentOutOfRangeException(nameof(weight), "exp of the bivector overflows double precision.");

        return new PlaneExponential(PlaneExponentialKind.ReflectionPair, n1u, n1v, n2u, n2v, 0, 0);
    }

}
