using System.Diagnostics;
using System.Text;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using MathNet.Numerics.Distributions;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;

/// <summary>
/// Immutable Euclidean decomposition of a CGA blade.
/// </summary>
public readonly struct CanonicalCGaBladeComponents
{
    

    /// <summary>
    /// True when the (optionally normalised) attitude equals <paramref name="attitude"/>.
    /// </summary>
    /// <remarks>
    /// Fix: the normalisation condition was inverted. The argument was divided by its magnitude only when that magnitude
    /// was (near) zero, which produced Inf/NaN weights, and it was never normalised otherwise.
    /// </remarks>
    public bool IsAttitudeSameAs(EuclideanSubspace attitude, bool normalize = false)
    {
        ArgumentNullException.ThrowIfNull(attitude);

        if (normalize)
        {
            var attitudeWeight = attitude.Magnitude();

            if (!attitudeWeight.IsNearZero(Tolerances.Zero))
                attitude = attitude.Divide(attitudeWeight);
        }

        return GetVGaAttitude(normalize).IsSameSubspace(attitude);
    }

    /// <summary>
    /// The two endpoints c ± ρ·d̂ of a real point pair (or the doubled center of a zero-radius point pair / tangent).
    /// The order follows the attitude orientation: Item1 = c + ρ·d̂.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The blade is not a grade-1 round/tangent, or it is an imaginary point pair (which has no real endpoints; the old
    /// code silently returned real points at distance |ρ|).
    /// </exception>
    /// <remarks>
    /// The attitude basis is already Euclidean-orthonormal, so no norm or division is needed. The two returned vectors
    /// are independent copies (the old zero-radius path returned the same <see cref="Center"/> instance twice).
    /// </remarks>
    public Pair<Vector<double>> GetPointPairEndpoints()
    {
        if (Kind != CGaBladeKind.Round && Kind != CGaBladeKind.Tangent)
            throw new InvalidOperationException("Endpoints are defined only for point pairs (grade-1 rounds or tangents).");

        var attitude = GetVGaAttitude();
        if (attitude.SubspaceDimensions != 1)
            throw new InvalidOperationException("Endpoints are defined only for point pairs (1-dimensional attitude).");

        var radius = RealRadius;

        if (Kind == CGaBladeKind.Tangent || radius <= Tolerances.Zero)
            return new Pair<Vector<double>>(Center.Clone(), Center.Clone());

        if (IsImaginaryRound)
            throw new InvalidOperationException("An imaginary point pair has no real endpoints.");

        var n = EuclideanSpaceBase.Dimensions;
        var p1 = new DenseVector(n);
        var p2 = new DenseVector(n);
        var p1Vals = p1.Values;
        var p2Vals = p2.Values;

        // Unit direction from the orthonormal basis; the weight sign carries the orientation.
        var offsetScale = attitude.Weight < 0 ? -radius : radius;
        var q = attitude.BasisVector(0);

        if (Center is DenseVector cDense && q is DenseVector qDense)
        {
            var cVals = cDense.Values;
            var qVals = qDense.Values;

            for (var i = 0; i < n; i++)
            {
                var offset = offsetScale * qVals[i];
                p1Vals[i] = cVals[i] + offset;
                p2Vals[i] = cVals[i] - offset;
            }
        }
        else
        {
            for (var i = 0; i < n; i++)
            {
                var offset = offsetScale * q[i];
                var ci = Center[i];
                p1Vals[i] = ci + offset;
                p2Vals[i] = ci - offset;
            }
        }

        return new Pair<Vector<double>>(p1, p2);
    }

    /// <summary>
    /// Extracts <paramref name="pointCount"/> points on the element's carrier sphere (of the given radius, centred at
    /// <see cref="Center"/>, inside the attitude subspace). (k+1) points form a regular simplex; more points are
    /// distributed quasi-uniformly.
    /// </summary>
    /// <remarks>
    /// <para>k = 1: for a real point pair only the two endpoints exist, so they are alternated; for other kinds (lines,
    /// directions, tangents) points are spaced linearly on [−radius, +radius].</para>
    /// <para>k = 2: equal angles. k = 3: Fibonacci sphere.</para>
    /// <para>k ≥ 4: the old "recursive polar" angles φᵈ⁺¹·π(i+½)/N were not uniform (points clustered near the poles of
    /// the first coordinates; the point centroid sat ~0.46 from the center). They are replaced by a Halton sequence
    /// mapped through the inverse normal CDF and normalised, which is deterministic and quasi-uniform on S^(k−1).</para>
    /// </remarks>
    public Vector<double>[] GetSupportingPoints(int pointCount, double radius)
    {
        if (radius.IsNaNOrInfinite())
            throw new ArgumentException("Radius cannot be NaN or infinite.", nameof(radius));

        if (pointCount < 1)
            throw new ArgumentException("Point count must be at least 1.", nameof(pointCount));

        var vgaAttitude = GetVGaAttitude();
        var k = vgaAttitude.SubspaceDimensions;

        radius = Math.Abs(radius);

        if (k == 0 || radius <= Tolerances.Zero)
        {
            var pointsArray = new Vector<double>[pointCount];
            for (var i = 0; i < pointCount; i++)
                pointsArray[i] = Center.Clone();
            return pointsArray;
        }

        if (pointCount == k + 1)
            return GetSupportingSimplexPoints(radius);

        if (pointCount < 2)
            throw new ArgumentException("Point count must be at least 2 for dimensions >= 1 when not forming a minimal simplex.", nameof(pointCount));

        var n = EuclideanSpaceBase.Dimensions;

        // Orthonormal basis of the attitude, read once.
        var basis = new double[k][];
        for (var j = 0; j < k; j++)
        {
            var bv = vgaAttitude.BasisVector(j);
            basis[j] = bv is DenseVector dv ? dv.Values : bv.ToArray();
        }

        var centerVals = Center is DenseVector cd ? cd.Values : Center.ToArray();
        var points = new Vector<double>[pointCount];
        var local = new double[k];

        for (var i = 0; i < pointCount; i++)
        {
            if (k == 1)
            {
                local[0] = Kind == CGaBladeKind.Round && SquaredRadius > 0
                    ? (i % 2 == 0 ? 1.0 : -1.0)
                    : -1.0 + 2.0 * i / (pointCount - 1);
            }
            else if (k == 2)
            {
                var angle = 2.0 * Math.PI * i / pointCount;
                (local[1], local[0]) = Math.SinCos(angle);
            }
            else if (k == 3)
            {
                const double goldenRatio = 1.6180339887498949;
                var cosPhi = 1.0 - 2.0 * (i + 0.5) / pointCount;
                var sinPhi = Math.Sqrt(Math.Max(0.0, 1.0 - cosPhi * cosPhi));
                var theta = 2.0 * Math.PI * i / goldenRatio;
                var (sinTheta, cosTheta) = Math.SinCos(theta);

                local[0] = sinPhi * cosTheta;
                local[1] = sinPhi * sinTheta;
                local[2] = cosPhi;
            }
            else
            {
                FillQuasiUniformSpherePoint(local, i);
            }

            var point = new DenseVector(n);
            var pointVals = point.Values;
            Array.Copy(centerVals, pointVals, n);

            for (var j = 0; j < k; j++)
            {
                var coeff = radius * local[j];
                if (coeff == 0.0) continue;

                var bVals = basis[j];
                for (var d = 0; d < n; d++)
                    pointVals[d] += coeff * bVals[d];
            }

            points[i] = point;
        }

        return points;
    }

    /// <summary>
    /// NEW. i-th point of a Halton sequence (bases = first k primes) mapped to S^(k−1): zⱼ = Φ⁻¹(uⱼ), then z/‖z‖.
    /// Gaussian coordinates normalised to unit length are uniform on the sphere, and the Halton sequence makes the
    /// sample quasi-uniform and deterministic.
    /// </summary>
    private static void FillQuasiUniformSpherePoint(double[] local, int index)
    {
        var k = local.Length;
        var normSq = 0.0;
        var prime = 1;

        for (var j = 0; j < k; j++)
        {
            prime = NextPrime(prime);

            // Radical inverse of (index + 1) in base `prime`.
            var u = 0.0;
            var f = 1.0;
            for (var m = index + 1; m > 0; m /= prime)
            {
                f /= prime;
                u += f * (m % prime);
            }

            u = Math.Clamp(u, 1e-12, 1.0 - 1e-12);

            var z = Normal.InvCDF(0.0, 1.0, u);
            local[j] = z;
            normSq += z * z;
        }

        var norm = Math.Sqrt(normSq);
        if (norm > 0.0)
        {
            for (var j = 0; j < k; j++)
                local[j] /= norm;
        }
        else
        {
            Array.Clear(local);
            local[0] = 1.0;
        }
    }

    /// <summary>NEW. Smallest prime greater than <paramref name="p"/> (trial division; k is small).</summary>
    private static int NextPrime(int p)
    {
        for (var candidate = p + 1; ; candidate++)
        {
            var isPrime = candidate >= 2;
            for (var d = 2; d * d <= candidate && isPrime; d++)
                if (candidate % d == 0) isPrime = false;

            if (isPrime) return candidate;
        }
    }
    
    
    public static CanonicalCGaBladeComponents DirectionFromAttitude(CanonicalCGaGeometricSpace cgaSpace, EuclideanSubspace subspaceBase)
    {
        return new CanonicalCGaBladeComponents(
            cgaSpace,
            CGaBladeKind.Direction,
            subspaceBase,
            true,
            Vector<double>.Build.Sparse(cgaSpace.EuclideanSpaceBase.Dimensions, 0),
            0
        );
    }
        
    public static CanonicalCGaBladeComponents DirectionFromNormal(CanonicalCGaGeometricSpace cgaSpace, EuclideanSubspace subspaceBase)
    {
        return new CanonicalCGaBladeComponents(
            cgaSpace,
            CGaBladeKind.Direction,
            subspaceBase,
            false,
            Vector<double>.Build.Sparse(cgaSpace.EuclideanSpaceBase.Dimensions, 0),
            0
        );
    }

    public static CanonicalCGaBladeComponents FlatFromAttitude(CanonicalCGaGeometricSpace cgaSpace, EuclideanSubspace subspaceBase, Vector<double> center)
    {
        return new CanonicalCGaBladeComponents(
            cgaSpace,
            CGaBladeKind.Flat,
            subspaceBase,
            true,
            center,
            0
        );
    }

    public static CanonicalCGaBladeComponents FlatFromNormal(CanonicalCGaGeometricSpace cgaSpace, EuclideanSubspace subspaceBase, Vector<double> center)
    {
        return new CanonicalCGaBladeComponents(
            cgaSpace,
            CGaBladeKind.Flat,
            subspaceBase,
            false,
            center,
            0
        );
    }

    public static CanonicalCGaBladeComponents TangentFromAttitude(CanonicalCGaGeometricSpace cgaSpace, EuclideanSubspace subspaceBase, Vector<double> center)
    {
        return new CanonicalCGaBladeComponents(
            cgaSpace,
            CGaBladeKind.Tangent,
            subspaceBase,
            true,
            center,
            0
        );
    }

    public static CanonicalCGaBladeComponents TangentFromNormal(CanonicalCGaGeometricSpace cgaSpace, EuclideanSubspace subspaceBase, Vector<double> center)
    {
        return new CanonicalCGaBladeComponents(
            cgaSpace,
            CGaBladeKind.Tangent,
            subspaceBase,
            false,
            center,
            0
        );
    }

    public static CanonicalCGaBladeComponents RoundFromAttitude(CanonicalCGaGeometricSpace cgaSpace, EuclideanSubspace subspaceBase, Vector<double> center, double squaredRadius)
    {
        return new CanonicalCGaBladeComponents(
            cgaSpace,
            CGaBladeKind.Round,
            subspaceBase,
            true,
            center,
            squaredRadius
        );
    }

    public static CanonicalCGaBladeComponents RoundFromNormal(CanonicalCGaGeometricSpace cgaSpace, EuclideanSubspace subspaceBase, Vector<double> center, double squaredRadius)
    {
        return new CanonicalCGaBladeComponents(
            cgaSpace,
            CGaBladeKind.Round,
            subspaceBase,
            false,
            center,
            squaredRadius
        );
    }


    public CanonicalCGaGeometricSpace CGaSpace { get; } 
    
    public EuclideanQuadraticSpace EuclideanSpaceBase 
        => CGaSpace.EuclideanSpaceBase;

    public CanonicalQuadraticSpace MinkowskiSpaceBase
        => CGaSpace.MinkowskiSpaceBase;

    public CGaBladeKind Kind { get; }

    private readonly EuclideanSubspace _subspaceBase;
    private readonly bool _isAttitude;
        
    public Vector<double> Center { get; }

    public double SquaredRadius { get; }

    public double SignedRadius 
        => SquaredRadius < 0 
            ? -(-SquaredRadius).Sqrt() 
            : SquaredRadius.Sqrt();

    public double RealRadius 
        => SquaredRadius.SqrtOfAbs();

    public bool IsDirection 
        => Kind == CGaBladeKind.Direction;

    public bool IsFlat 
        => Kind == CGaBladeKind.Flat;

    public bool IsTangent 
        => Kind == CGaBladeKind.Tangent;

    public bool IsRound 
        => Kind == CGaBladeKind.Round;

    public bool IsRealRound 
        => Kind == CGaBladeKind.Round && SquaredRadius >= 0;

    public bool IsImaginaryRound
        => Kind == CGaBladeKind.Round && SquaredRadius < 0;

    public NumericalLinearAlgebraTolerances Tolerances 
        => MinkowskiSpaceBase.Tolerances;

        
    private CanonicalCGaBladeComponents(
        CanonicalCGaGeometricSpace cgaSpace,
        CGaBladeKind kind,
        EuclideanSubspace subspaceBase,
        bool isAttitude,
        Vector<double> center,
        double squaredRadius
    )
    {
        CGaSpace = cgaSpace;
        Kind = kind;
        _subspaceBase = subspaceBase;
        _isAttitude = isAttitude;
        Center = center;
        SquaredRadius = squaredRadius;
            
        Debug.Assert(IsValid());
    }


    public bool IsValid()
    {
        if (Kind != CGaBladeKind.Round && !SquaredRadius.IsZero()) return false; 
            
        return SquaredRadius.IsValid();
    }

    public bool IsSameAs(CanonicalCGaBladeComponents components, double tolerance = Float64Utils.DefaultTolerance)
    {
        return components.Kind == Kind &&
               components.Center.IsNearEqual(Center, tolerance) &&
               components.SquaredRadius.IsNearEqual(SquaredRadius, tolerance) &&
               components.GetVGaAttitude().IsSameSubspace(GetVGaAttitude());
    }

    public bool IsSameAs(CanonicalCGaBladeComponents components, bool normalize, double tolerance = Float64Utils.DefaultTolerance)
    {
        return components.Kind == Kind &&
               components.Center.IsNearEqual(Center, tolerance) &&
               components.SquaredRadius.IsNearEqual(SquaredRadius, tolerance) &&
               components.GetVGaAttitude(normalize).IsSameSubspace(GetVGaAttitude(normalize));
    }

    public bool IsSameAsUnoriented(CanonicalCGaBladeComponents components, bool normalize = false)
    {
        return components.Kind == Kind &&
               components.Center.IsNearEqual(Center, Tolerances.Equivalence) &&
               components.SquaredRadius.IsNearEqual(SquaredRadius, Tolerances.Equivalence) &&
               components.GetVGaAttitude(normalize).IsSameUnorientedSubspace(GetVGaAttitude(normalize));
    }

    public double GetWeight()
    {
        return _subspaceBase.Magnitude();
    }

    /// <summary>
    /// Returns the same element with the weight of its attitude (or normal) set to magnitude 1, keeping the orientation.
    /// A zero weight is left unchanged.
    /// </summary>
    /// <remarks>
    /// Fix: <c>_subspaceBase.WithWeight(1)</c> replaced a negative weight by +1, which reversed the orientation of every
    /// element whose stored weight was negative (about half of all decoded blades, because the QR factorisation in the
    /// subspace constructor chooses the sign). Dividing by the magnitude keeps the sign, so the result equals
    /// <c>GetVGaAttitude(normalize: true)</c>.
    /// </remarks>
    public CanonicalCGaBladeComponents Normalize()
    {
        var weight = GetWeight();

        var subspace = weight.IsNearZero(Tolerances.Zero)
            ? _subspaceBase
            : _subspaceBase.Divide(weight);

        return new CanonicalCGaBladeComponents(
            CGaSpace,
            Kind,
            subspace,
            _isAttitude,
            Center.Clone(),
            SquaredRadius
        );
    }


    public EuclideanSubspace GetVGaAttitude(bool normalize = false)
    {
        if (normalize)
        {
            var weight = GetWeight();

            if (!weight.IsNearZero(Tolerances.Zero))
                return _isAttitude 
                    ? _subspaceBase.Divide(weight) 
                    : _subspaceBase.GaUndual(1 / weight);
        }

        return _isAttitude ? _subspaceBase : _subspaceBase.GaUndual();
    }

    public CanonicalSubspace GetCGaAttitude(bool normalize = false)
    {
        return CGaSpace.EuclideanSubspace(GetVGaAttitude(normalize));
    }

    public EuclideanSubspace GetVGaNormal(bool normalize = false)
    {
        if (normalize)
        {
            var weight = GetWeight();

            if (!weight.IsNearZero(Tolerances.Zero))
                return _isAttitude
                    ? _subspaceBase.GaDual(1 / weight)
                    : _subspaceBase.Divide(weight);
        }

        return _isAttitude ? _subspaceBase.GaDual() : _subspaceBase;
    }
        
    public CanonicalSubspace GetCGaNormal(bool normalize = false)
    {
        return CGaSpace.EuclideanSubspace(GetVGaNormal(normalize));
    }

        
    /// <summary>
    /// Direct Direction: E ∧ e_∞
    /// <para>Table 14.1 condition: ∞∧X = 0, ∞⌋X = 0.</para>
    /// </summary>
    public CanonicalSubspace GetOpnsDirectionBlade()
    {
        return CGaSpace.OpnsDirection(GetVGaAttitude());
    }

    /// <summary>
    /// Direct Tangent: p ∧ E
    /// <para>Table 14.1 condition: ∞∧X ≠ 0, ∞⌋X ≠ 0, X² = 0.</para>
    /// </summary>
    public CanonicalSubspace GetOpnsTangentBlade()
    {
        return CGaSpace.OpnsTangent(Center, GetVGaAttitude());
    }

    /// <summary>
    /// Direct Flat: p ∧ E ∧ e_∞
    /// <para>Table 14.1 condition: ∞∧X = 0, ∞⌋X ≠ 0.</para>
    /// </summary>
    public CanonicalSubspace GetOpnsFlatBlade()
    {
        return CGaSpace.OpnsFlat(Center, GetVGaAttitude());
    }

    /// <summary>
    /// Direct Round: S ∧ E  where S = e_o + c + ½(|c|² + ρ²)e_∞
    /// <para>Table 14.1 condition: ∞∧X ≠ 0, ∞⌋X ≠ 0, X² ≠ 0.</para>
    /// </summary>
    public CanonicalSubspace GetOpnsRoundBlade()
    {
        return CGaSpace.OpnsRound(Center, GetVGaAttitude(), SquaredRadius);
    }
        
    /// <summary>
    /// Direct Round: S ∧ E  where S = e_o + c + ½(|c|² + ρ²)e_∞
    /// <para>Table 14.1 condition: ∞∧X ≠ 0, ∞⌋X ≠ 0, X² ≠ 0.</para>
    /// </summary>
    public CanonicalSubspace GetOpnsRoundBlade(double squaredRadius)
    {
        return CGaSpace.OpnsRound(Center, GetVGaAttitude(), squaredRadius);
    }

    /// <summary>
    /// IPNS Direction: dual of direct direction.
    /// <para>Table 14.1: dual direction.</para>
    /// </summary>
    public CanonicalSubspace GetIpnsDirectionBlade()
    {
        return CGaSpace.IpnsDirection(GetVGaAttitude());
    }
        
    /// <summary>
    /// IPNS Tangent: dual of direct tangent.
    /// <para>Table 14.1: dual tangent.</para>
    /// </summary>
    public CanonicalSubspace GetIpnsTangentBlade()
    {
        return CGaSpace.IpnsTangent(Center, GetVGaAttitude());
    }
        
    /// <summary>
    /// IPNS Flat: dual of direct flat.
    /// <para>Constructed directly as the wedge product of orthogonal IPNS hyperplanes.</para>
    /// </summary>
    public CanonicalSubspace GetIpnsFlatBlade()
    {
        return CGaSpace.IpnsFlat(Center, GetVGaAttitude());
    }
        
    public CanonicalSubspace GetIpnsRoundBlade()
    {
        return CGaSpace.IpnsRound(Center, GetVGaAttitude(), SquaredRadius);
    }
        
    public CanonicalSubspace GetIpnsRoundBlade(double squaredRadius)
    {
        return CGaSpace.IpnsRound(Center, GetVGaAttitude(), squaredRadius);
    }

    // =====================================================================
    // ROUND POINT EXTRACTION (OPNS)
    // =====================================================================

    /// <summary>
    /// Extracts a set of evenly spaced points acting as the support for this element.
    /// Returns the minimal regular simplex: 2 points for a point pair/line, 3 for a circle/plane,
    /// 4 for a sphere/volume, and in general (k+1) points for a k-dimensional round/flat.
    /// </summary>
    /// <param name="simplexRadius">The circumradius of the simplex (its absolute value is used).</param>
    /// <remarks>
    /// <para>
    /// The vertices are a regular simplex with unit circumradius in the local coordinates of the orthonormal attitude
    /// basis, scaled by <paramref name="simplexRadius"/> and translated to <see cref="Center"/>.
    /// </para>
    /// <para>
    /// Fix: offsets with |radius·coordinate| ≤ Tolerances.Zero were skipped. That test is absolute, so every vertex
    /// collapsed onto the center for small radii (e.g. a point pair of radius 10⁻¹³). Only exact zeros are skipped now,
    /// as in <see cref="GetSupportingPoints(int, double)"/>.
    /// </para>
    /// <para><b>Performance:</b> O(N·k²); the dense path reads the basis arrays directly.</para>
    /// </remarks>
    /// <returns>An array of k + 1 Euclidean points.</returns>
    /// <exception cref="ArgumentException">The radius is NaN or infinite.</exception>
    public Vector<double>[] GetSupportingSimplexPoints(double simplexRadius)
    {
        if (simplexRadius.IsNaNOrInfinite())
            throw new ArgumentException("Radius cannot be NaN or infinite.", nameof(simplexRadius));

        var vgaAttitude = GetVGaAttitude();
        var k = vgaAttitude.SubspaceDimensions;
        if (k == 0)
            return [Center.Clone()];

        simplexRadius = Math.Abs(simplexRadius);
        var numPoints = k + 1;
        var points = new Vector<double>[numPoints];

        // Orthonormal basis of the attitude, read once.
        var basisArrays = new double[k][];
        for (var j = 0; j < k; j++)
        {
            var bv = vgaAttitude.BasisVector(j);
            basisArrays[j] = bv is DenseVector dv ? dv.Values : bv.ToArray();
        }

        // Regular simplex with unit circumradius in R^k: vertex j has d_j on axis j and −c_j on axes of later vertices.
        var simplexCoords = new double[numPoints, k];
        var remaining = 1.0;
        for (var j = 0; j < k; j++)
        {
            var dj = Math.Sqrt(Math.Max(0.0, remaining));
            var cj = dj / (k - j);

            simplexCoords[j, j] = dj;
            for (var i = j + 1; i < numPoints; i++)
                simplexCoords[i, j] = -cj;

            remaining -= cj * cj;
        }

        var n = EuclideanSpaceBase.Dimensions;
        var centerValues = Center is DenseVector cd ? cd.Values : Center.ToArray();

        for (var i = 0; i < numPoints; i++)
        {
            var point = new DenseVector(n);
            var pointValues = point.Values;
            Array.Copy(centerValues, pointValues, n);

            for (var j = 0; j < k; j++)
            {
                var coeff = simplexRadius * simplexCoords[i, j];
                if (coeff == 0.0) continue;

                var bValues = basisArrays[j];
                for (var d = 0; d < n; d++)
                    pointValues[d] += coeff * bValues[d];
            }

            points[i] = point;
        }

        return points;
    }
    
    /// <summary>
    /// Extracts a set of evenly spaced points acting as the support for this element.
    /// Returns the minimal regular simplex: 2 points for a point pair/line, 3 for a circle/plane,
    /// 4 for a sphere/volume, and in general (k+1) points for a k-dimensional round/flat.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The points are computed by:
    /// 1. Decoding the round to get center, radius, and attitude (spanning subspace).
    /// 2. Constructing an orthonormal basis for the round's subspace from the attitude.
    /// 3. Generating regular simplex vertices on the unit sphere in that subspace.
    /// 4. Scaling by the real radius and translating to the center.
    /// </para>
    /// <para>
    /// <b>Performance:</b> O(N·k²) where N is the Euclidean dimension and k is the round dimension.
    /// Uses zero-allocation loops for the common dense-vector case.
    /// </para>
    /// </remarks>
    /// <returns>An array of Euclidean points forming a regular simplex on the round.</returns>
    /// <exception cref="ArgumentException">If the blade is not a valid OPNS round.</exception>
    /// <exception cref="InvalidOperationException">If the round is imaginary (negative squared radius).</exception>
    public Vector<double>[] GetSupportingSimplexPoints()
    {
        return GetSupportingSimplexPoints(
            RealRadius < Tolerances.Zero ? 1d : RealRadius
        );
    }

    /// <summary>
    /// Extracts a specified number of evenly spaced points on a round/flat/tangent/direction.
    /// For a k-dimensional object, if <paramref name="pointCount"/> equals (k+1), the points
    /// form a regular simplex. For larger counts, points are distributed using a
    /// deterministic spiral/phyllotaxis pattern on the element's surface.
    /// </summary>
    /// <remarks>
    /// <para>
    /// For 1D rounds (point pairs), <paramref name="pointCount"/> must be 2.
    /// For 2D rounds (circles), points are placed at equal angular intervals.
    /// For 3D+ rounds (spheres and higher), points are distributed via a generalized
    /// spherical spiral (Saff-Kuijlaars type) for quasi-uniform coverage.
    /// </para>
    /// </remarks>
    /// <param name="pointCount">Number of points to extract. Must be at least (roundDim+1).</param>
    /// <returns>An array of Euclidean points on the round.</returns>
    public Vector<double>[] GetSupportingPoints(int pointCount)
    {
        return GetSupportingPoints(
            pointCount,
            RealRadius < Tolerances.Zero ? 1d : RealRadius
        );
    }


    public override string ToString()
    {
        var kindText = Kind switch 
        {
            CGaBladeKind.Undefined => "Undefined",
            CGaBladeKind.Direction => "Direction",
            CGaBladeKind.Flat => "Flat",
            CGaBladeKind.Tangent => "Tangent",
            CGaBladeKind.Round => "Round",
            _ => "Undefined"
        };

        return new StringBuilder()
            .AppendLine("Euclidean Components of " + kindText)
            .AppendLine("   Squared Radius: " + SquaredRadius)
            .AppendLine("           Center: " + EuclideanSpaceBase.ToGaText(Center))
            .AppendLine("Weighted Attitude: " + GetVGaAttitude().ToGaText())
            .ToString();
    }
}