using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Orthogonal;

/// <summary>
/// A plane of rotation in n-dimensional Euclidean space, stored as a pair of orthonormal basis
/// vectors (a, b) together with a turn angle θ. The object represents the proper rotation that
/// fixes the orthogonal complement of the plane and rotates the plane itself by θ: it maps
/// a ↦ cos θ·a + sin θ·b and b ↦ −sin θ·a + cos θ·b.
/// <para>A plane is "minimal" when 0 ≤ θ ≤ π (no equivalent representation with a smaller
/// angle magnitude).</para>
/// </summary>
public sealed class RotationPlane
{
    /// <summary>
    /// Creates a minimal rotation plane from an angle in radians: if θ &lt; 0 the bases are
    /// swapped and the angle negated, so the stored angle is 0 ≤ θ ≤ π (a rotation by −θ in
    /// the (b, a) plane is the same map as a rotation by θ in the (a, b) plane).
    /// </summary>
    /// <param name="basisA">First unit basis vector a of the plane.</param>
    /// <param name="basisB">Second unit basis vector b, orthogonal to a.</param>
    /// <param name="radians">The rotation angle θ in radians; sign fixes the orientation.</param>
    /// <returns>A new minimal <see cref="RotationPlane"/>.</returns>
    public static RotationPlane MinimalFromRadians(Vector<double> basisA, Vector<double> basisB, double radians)
    {
        if (radians < 0)
            return new RotationPlane(
                basisB,
                basisA,
                LinFloat64TurnAngle.MinimalFromRadians(-radians)
            );

        return new RotationPlane(
            basisA,
            basisB,
            LinFloat64TurnAngle.MinimalFromRadians(radians)
        );
    }

    /// <summary>
    /// Creates a minimal rotation plane from an angle in degrees: if the angle is negative the
    /// bases are swapped and the angle negated, so the stored angle is 0 ≤ θ ≤ 180°.
    /// </summary>
    /// <param name="basisA">First unit basis vector a of the plane.</param>
    /// <param name="basisB">Second unit basis vector b, orthogonal to a.</param>
    /// <param name="degrees">The rotation angle in degrees; sign fixes the orientation.</param>
    /// <returns>A new minimal <see cref="RotationPlane"/>.</returns>
    public static RotationPlane MinimalFromDegrees(Vector<double> basisA, Vector<double> basisB, double degrees)
    {
        if (degrees < 0)
            return new RotationPlane(
                basisB,
                basisA,
                LinFloat64TurnAngle.MinimalFromDegrees(-degrees)
            );

        return new RotationPlane(
            basisA,
            basisB,
            LinFloat64TurnAngle.MinimalFromDegrees(degrees)
        );
    }

    /// <summary>
    /// Creates a rotation plane from an angle in radians; the angle is kept as given (not
    /// reduced to the minimal range).
    /// </summary>
    /// <param name="basisA">First unit basis vector a of the plane.</param>
    /// <param name="basisB">Second unit basis vector b, orthogonal to a.</param>
    /// <param name="radians">The rotation angle θ in radians.</param>
    /// <returns>A new <see cref="RotationPlane"/>.</returns>
    public static RotationPlane FromRadians(Vector<double> basisA, Vector<double> basisB, double radians)
    {
        return new RotationPlane(
            basisA,
            basisB,
            LinFloat64TurnAngle.FromRadians(radians)
        );
    }

    /// <summary>
    /// Creates a rotation plane from an angle in degrees; the angle is kept as given (not
    /// reduced to the minimal range).
    /// </summary>
    /// <param name="basisA">First unit basis vector a of the plane.</param>
    /// <param name="basisB">Second unit basis vector b, orthogonal to a.</param>
    /// <param name="degrees">The rotation angle θ in degrees.</param>
    /// <returns>A new <see cref="RotationPlane"/>.</returns>
    public static RotationPlane FromDegrees(Vector<double> basisA, Vector<double> basisB, double degrees)
    {
        return new RotationPlane(
            basisA,
            basisB,
            LinFloat64TurnAngle.FromDegrees(degrees)
        );
    }

    /// <summary>First unit basis vector a of the rotation plane.</summary>
    public Vector<double> BasisA { get; }

    /// <summary>Second unit basis vector b of the plane, orthogonal to a.</summary>
    public Vector<double> BasisB { get; }

    /// <summary>The turn angle θ of the rotation in the (a, b) plane.</summary>
    public LinFloat64TurnAngle Angle { get; }

    /// <summary>
    /// Constructs a rotation plane from two orthonormal basis vectors and an angle. In debug
    /// builds the constructor asserts validity (unit bases, a ⟂ b, valid angle).
    /// </summary>
    /// <param name="basisA">First unit basis vector a.</param>
    /// <param name="basisB">Second unit basis vector b, orthogonal to a.</param>
    /// <param name="angle">The turn angle θ.</param>
    private RotationPlane(Vector<double> basisA, Vector<double> basisB, LinFloat64TurnAngle angle)
    {
        BasisA = basisA;
        BasisB = basisB;
        Angle = angle;

        Debug.Assert(IsValid());
    }

    /// <summary>
    /// Validates this plane: the angle must be valid and the two bases orthonormal
    /// (‖a‖ = ‖b‖ = 1 and ⟨a, b⟩ = 0).
    /// </summary>
    /// <returns>True when both conditions hold.</returns>
    public bool IsValid()
    {
        return Angle.IsValid() &&
               BasisA.IsOrthonormalWith(BasisB);
    }

    /// <summary>
    /// Validates this plane as a minimal rotation: the angle must be valid with
    /// 0 ≤ θ ≤ π and the two bases orthonormal.
    /// </summary>
    /// <returns>True when both conditions hold.</returns>
    public bool IsValidMinimal()
    {
        return Angle.IsValid() &&
               Angle.RadiansValue is >= 0 and <= Math.PI &&
               BasisA.IsOrthonormalWith(BasisB);
    }

    /// <summary>
    /// Returns true when the stored angle is in the minimal range 0 ≤ θ ≤ π.
    /// </summary>
    /// <returns>True when 0 ≤ θ ≤ π.</returns>
    public bool IsMinimal()
    {
        return Angle.RadiansValue is >= 0 and <= Math.PI;
    }

    /// <summary>
    /// Returns the same rotation expressed with the bases swapped: a rotation by −θ in the
    /// (b, a) plane is identical to a rotation by θ in the (a, b) plane.
    /// </summary>
    /// <returns>A new <see cref="RotationPlane"/> with bases (b, a) and angle −θ.</returns>
    public RotationPlane SwapBasis()
    {
        return new RotationPlane(
            BasisB,
            BasisA,
            (LinFloat64TurnAngle)Angle.NegativeAngle()
        );
    }

    /// <summary>
    /// Returns the same rotation plane with a new turn angle, keeping the bases fixed.
    /// </summary>
    /// <param name="angle">The new turn angle θ.</param>
    /// <returns>A new <see cref="RotationPlane"/>.</returns>
    public RotationPlane SetAngle(LinFloat64TurnAngle angle)
    {
        return new RotationPlane(
            BasisA,
            BasisB,
            angle
        );
    }

    /// <summary>
    /// Interpolates the rotation angle towards the identity: the new angle is t·θ with
    /// t ∈ [0, 1] (t = 0 gives the identity, t = 1 this plane's rotation). This is the
    /// geodesic (constant-speed) interpolation of the rotation in this plane.
    /// </summary>
    /// <param name="t">The interpolation parameter, 0 ≤ t ≤ 1.</param>
    /// <returns>A new <see cref="RotationPlane"/> with angle t·θ.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when t is NaN or outside [0, 1].</exception>
    public RotationPlane InterpolateAngle(double t)
    {
        if (t.IsNaN() || t is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(t));

        return new RotationPlane(
            BasisA,
            BasisB,
            (Angle.RadiansValue * t).RadiansToTurnAngle()
        );
    }

    /// <summary>
    /// Rotates a single vector x in this plane (Rodrigues formula restricted to the plane):
    /// with xₐ = ⟨x, a⟩ and x_b = ⟨x, b⟩,
    /// x′ = x + (cos θ − 1)·(xₐ·a + x_b·b) + sin θ·(xₐ·b − x_b·a).
    /// The component of x orthogonal to the plane is left unchanged.
    /// </summary>
    /// <param name="vector">The vector x to rotate.</param>
    /// <returns>The rotated vector x′.</returns>
    public Vector<double> Rotate(Vector<double> vector)
    {
        var (cos, sin) = Angle;

        // Plane coordinates of x: xₐ = ⟨x, a⟩, x_b = ⟨x, b⟩
        var dotA = BasisA.DotProduct(vector);
        var dotB = BasisB.DotProduct(vector);

        // Coefficients of the in-plane correction, gathered so the result is a single
        // linear combination: x′ = x + coeffA·a + coeffB·b
        var coeffA = (cos - 1.0) * dotA - sin * dotB;
        var coeffB = (cos - 1.0) * dotB + sin * dotA;

        return vector + coeffA * BasisA + coeffB * BasisB;
    }

    /// <summary>
    /// Rotates every column of a matrix column-by-column in this plane. For a frame Q whose
    /// columns are vectors qᵢ, each column is replaced by
    /// qᵢ + (cos θ − 1)·(⟨qᵢ, a⟩·a + ⟨qᵢ, b⟩·b) + sin θ·(⟨qᵢ, a⟩·b − ⟨qᵢ, b⟩·a);
    /// in matrix form Q′ = Q + a·cᵀ + b·dᵀ with the coefficient rows computed from the
    /// projections aᵀQ and bᵀQ all at once.
    /// </summary>
    /// <param name="columnVectors">The matrix Q whose columns are the vectors to rotate.</param>
    /// <returns>The rotated frame Q′.</returns>
    public Matrix<double> RotateColumns(Matrix<double> columnVectors)
    {
        var (cos, sin) = Angle;

        // Projection rows: xₐ = aᵀ·Q and x_b = bᵀ·Q (one dot product per column of Q)
        var dotA = BasisA * columnVectors;
        var dotB = BasisB * columnVectors;

        // Coefficient rows of the correction, applied to all columns at once:
        // c = (cos θ − 1)·xₐ − sin θ·x_b, d = (cos θ − 1)·x_b + sin θ·xₐ
        var coeffA = (cos - 1.0) * dotA - sin * dotB;
        var coeffB = (cos - 1.0) * dotB + sin * dotA;

        // Displacement as an outer-product update: Q′ = Q + a·cᵀ + b·dᵀ
        return columnVectors +
            BasisA.OuterProduct(coeffA) +
            BasisB.OuterProduct(coeffB);
    }
}
