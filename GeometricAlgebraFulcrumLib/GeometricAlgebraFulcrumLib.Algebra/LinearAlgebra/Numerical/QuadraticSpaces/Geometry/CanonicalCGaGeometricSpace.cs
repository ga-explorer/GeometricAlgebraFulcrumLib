using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space4D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;

using RealVector = Vector<double>;
using RealMatrix = Matrix<double>;

/// <summary>
/// Production-ready encoder/decoder for Conformal Geometric Algebra (CGA) blades and versors represented in
/// a diagonal Minkowski space. Maps between algebraic CGA blades (OPNS/IPNS) and their
/// geometric Euclidean components (kind, weight, direction, center, squared radius).
/// </summary>
/// <remarks>
/// <para>
/// All decoding logic follows Table 14.1 (Dorst, Fontijne, Mann — Geometric Algebra for
/// Computer Science). Classification is based on the two topological invariants:
/// <c>∞ ∧ X</c> and <c>∞ ⌋ X</c>.
/// </para>
/// <para>
/// <b>Performance &amp; GC:</b> The class is designed for hot-loop usage in dimensions
/// up to and beyond n = 100 (Euclidean). Heavy operations (SVD, HodgeDual) are avoided
/// on the critical path for the most common cases (grade-1 IPNS, grade-(n‑1) OPNS) via
/// O(N) vector bypasses. Where HodgeDual is required (flats, directions), the operation
/// is O(N²·K) Householder-based and allocation-minimal.
/// </para>
/// </remarks>
public class CanonicalCGaGeometricSpace
{
    public static CanonicalCGaGeometricSpace Create(int euclideanDimensions)
    {
        var minkowskiSpace = CanonicalQuadraticSpace.Minkowski(euclideanDimensions + 2);
        var euclideanSpace = EuclideanQuadraticSpace.Euclidean(euclideanDimensions);

        return new CanonicalCGaGeometricSpace(minkowskiSpace, euclideanSpace);
    }

    public static CanonicalCGaGeometricSpace Create(EuclideanQuadraticSpace euclideanSpaceBase)
    {
        var minkowskiSpace = CanonicalQuadraticSpace.Minkowski(euclideanSpaceBase.Dimensions + 2);
        
        return new CanonicalCGaGeometricSpace(minkowskiSpace, euclideanSpaceBase);
    }

    public static CanonicalCGaGeometricSpace Create(CanonicalQuadraticSpace minkowskiSpaceBase)
    {
        var euclideanSpace = EuclideanQuadraticSpace.Euclidean(minkowskiSpaceBase.Dimensions - 2);
        
        return new CanonicalCGaGeometricSpace(minkowskiSpaceBase, euclideanSpace);
    }

    public static CanonicalCGaGeometricSpace Create(CanonicalQuadraticSpace minkowskiSpaceBase, EuclideanQuadraticSpace euclideanSpaceBase)
    {
        return new CanonicalCGaGeometricSpace(minkowskiSpaceBase, euclideanSpaceBase);
    }
    
    
    public CanonicalQuadraticSpace MinkowskiSpaceBase { get; }

    public EuclideanQuadraticSpace EuclideanSpaceBase { get; }
    
    public NumericalLinearAlgebraTolerances Tolerances 
        => MinkowskiSpaceBase.Tolerances;

    private readonly int _ePlusIndex;
    private readonly int _eMinusIndex;

    private readonly RealVector _cgaEoVector;
    private readonly RealVector _cgaEiNegVector;
    private readonly RealVector _cgaEoNegVector;
    private readonly CanonicalSubspace _cgaEi;


    private CanonicalCGaGeometricSpace(CanonicalQuadraticSpace minkowskiSpaceBase, EuclideanQuadraticSpace euclideanSpaceBase)
    {
        if (!minkowskiSpaceBase.IsMinkowski)
            throw new InvalidOperationException("Quadratic space has a non-Minkowski signature.");

        if (minkowskiSpaceBase.Dimensions - 2 != euclideanSpaceBase.Dimensions)
            throw new InvalidOperationException("Minkowski space dimensions must be Euclidean dimensions + 2.");

        MinkowskiSpaceBase = minkowskiSpaceBase;
        EuclideanSpaceBase = euclideanSpaceBase;

        _ePlusIndex = MinkowskiSpaceBase.Dimensions - 2;
        _eMinusIndex = MinkowskiSpaceBase.Dimensions - 1;

        // ∞ = e_plus + e_minus
        var cgaEiVector = new double[MinkowskiSpaceBase.Dimensions];
        cgaEiVector[_ePlusIndex] = 1.0;
        cgaEiVector[_eMinusIndex] = 1.0;

        var eiRaw = new DenseVector(cgaEiVector);
        //_cgaEiMetric = MinkowskiSpace.GetMetricWeightedVector(eiRaw);
        _cgaEiNegVector = eiRaw.Multiply(-1.0);

        // o = 0.5 * (e_minus - e_plus)
        var eoVector = new double[MinkowskiSpaceBase.Dimensions];
        eoVector[_ePlusIndex] = -0.5;
        eoVector[_eMinusIndex] = 0.5;

        _cgaEoVector = new DenseVector(eoVector);
        //_cgaEoMetric = MinkowskiSpace.GetMetricWeightedVector(_cgaEoVector);
        _cgaEoNegVector = _cgaEoVector.Multiply(-1.0);

        _cgaEi = MinkowskiSpaceBase.Vector(eiRaw);
        //var cgaEo = MinkowskiSpace.Vector(_cgaEoVector);
        //_cgaEiNeg = _cgaEi.Negative();
        //_cgaEoNeg = cgaEo.Negative();
    }


    /// <summary>
    /// Extracts the Euclidean part from a CGA blade by copying the first N Euclidean rows.
    /// The resulting subspace is properly orthonormalized in the Euclidean metric,
    /// with the weight adjusted to preserve the geometric magnitude.
    /// </summary>
    public EuclideanSubspace GetCGaEuclideanPart(CanonicalSubspace cgaBlade)
    {
        // Scalar blades have no spatial components
        if (cgaBlade.SubspaceDimensions == 0)
            return EuclideanSpaceBase.Scalar(cgaBlade.Weight);

        var n = EuclideanSpaceBase.Dimensions;
        var k = cgaBlade.SubspaceDimensions;
        var basis = new DenseMatrix(n, k);

        // Fast path: direct memory copy of the first n rows for each column
        if (cgaBlade.BasisMatrix is DenseMatrix denseSrc)
        {
            var src = denseSrc.Values;
            var dst = basis.Values;
            var srcStride = cgaBlade.SpaceDimensions;
            var dstStride = n;

            for (var col = 0; col < k; col++)
            {
                var srcOff = col * srcStride;
                var dstOff = col * dstStride;
                Array.Copy(src, srcOff, dst, dstOff, n);
            }
        }
        else
        {
            // Fallback for sparse or other matrix types
            for (var col = 0; col < k; col++)
                for (var row = 0; row < n; row++)
                    basis[row, col] = cgaBlade.BasisMatrix[row, col];
        }

        // CRITICAL: Pass false to re-orthonormalize in Euclidean metric.
        // The CGA-orthonormal basis projects to a generally non-orthonormal 
        // Euclidean basis, so SVD/QR is required for correct weight extraction.
        return EuclideanSpaceBase.Subspace(basis, cgaBlade.Weight, assumeOrthonormal: false);
    }

    /// <summary>
    /// Constructs the CGA Origin vector (e_o = 0.5(e_- - e_+)).
    /// </summary>
    public CanonicalSubspace Eo(double weight = 1d)
    {
        var vec = new DenseVector(MinkowskiSpaceBase.Dimensions);
        var vals = vec.Values;

        vals[MinkowskiSpaceBase.Dimensions - 2] = -0.5;
        vals[MinkowskiSpaceBase.Dimensions - 1] = 0.5;

        return MinkowskiSpaceBase.Vector(vec, weight);
    }

    /// <summary>
    /// Constructs the CGA Infinity vector (e_∞ = e_+ + e_-).
    /// </summary>
    public CanonicalSubspace Ei(double weight = 1d)
    {
        var vec = new DenseVector(MinkowskiSpaceBase.Dimensions);
        var vals = vec.Values;

        vals[MinkowskiSpaceBase.Dimensions - 2] = 1.0;
        vals[MinkowskiSpaceBase.Dimensions - 1] = 1.0;

        return MinkowskiSpaceBase.Vector(vec, weight);
    }
    
    public CanonicalSubspace EuclideanPseudoscalar(double weight = 1)
    {
        return new CanonicalSubspace(
            MinkowskiSpaceBase,
            SparseMatrix.CreateIdentity(MinkowskiSpaceBase.Dimensions - 2).AppendZeroRows(2),
            weight,
            true
        );
    }
    
    /// <summary>
    /// Safely embeds a purely Euclidean direction blade into the Minkowski space.
    /// The Euclidean basis vectors are copied into the first N rows; e_+, e_- remain zero.
    /// The original direction weight is preserved.
    /// </summary>
    public CanonicalSubspace EuclideanSubspace(EuclideanSubspace euclideanDirection, bool setUnitWeight = false)
    {
        var basisE = euclideanDirection.BasisMatrix;
        var k = basisE.ColumnCount;
        var weight = setUnitWeight ? 1 : euclideanDirection.Weight;

        if (k == 0)
            return MinkowskiSpaceBase.Scalar(weight); 
        
        var nEuclid = basisE.RowCount;
        var nMinkowski = MinkowskiSpaceBase.Dimensions;
                
        var minBasis = new DenseMatrix(nMinkowski, k);

        // Fast array copy to eliminate MathNet indexer overhead
        if (basisE is DenseMatrix denseE && minBasis.Values != null)
        {
            var src = denseE.Values;
            var dst = minBasis.Values;
            for (var col = 0; col < k; col++)
                Array.Copy(src, col * nEuclid, dst, col * nMinkowski, nEuclid);
        }
        else
        {
            minBasis.SetSubMatrix(0, 0, basisE);
        }

        return MinkowskiSpaceBase.Subspace(minBasis, weight, assumeOrthonormal: true);
    }
    
    /// <summary>
    /// Embeds a Euclidean vector into the Conformal model as a null point.
    /// <para>Formula: q = p + e_o + 0.5 * |p|² * e_∞</para>
    /// </summary>
    public CanonicalSubspace Point(LinFloat64Vector2D vgaPoint, double weight = 1d)
    {
        var n = MinkowskiSpaceBase.Dimensions;
        var nEuclid = n - 2;

        if (vgaPoint.Count != nEuclid)
            throw new ArgumentException($"Point dimension must be {nEuclid} to match the Euclidean subspace of this Minkowski space.");

        // Build the conformal null vector directly to avoid AppendZeros allocation.
        var normSq = vgaPoint.L2NormSquared();
        
        // e_o = -0.5 e_+ + 0.5 e_-   and   e_∞ = e_+ + e_-
        // q = p + (-0.5 + 0.5*|p|²) e_+ + (0.5 + 0.5*|p|²) e_-
        var vec = new DenseVector(n)
        {
            [0] = vgaPoint.X,
            [1] = vgaPoint.Y,
            
            [n - 2] = -0.5 + 0.5 * normSq,
            [n - 1] = 0.5 + 0.5 * normSq
        };
        
        return MinkowskiSpaceBase.Vector(vec, weight);
    }

    /// <summary>
    /// Embeds a Euclidean vector into the Conformal model as a null point.
    /// <para>Formula: q = p + e_o + 0.5 * |p|² * e_∞</para>
    /// </summary>
    public CanonicalSubspace Point(LinFloat64Vector3D vgaPoint, double weight = 1d)
    {
        var n = MinkowskiSpaceBase.Dimensions;
        var nEuclid = n - 2;

        if (vgaPoint.Count != nEuclid)
            throw new ArgumentException($"Point dimension must be {nEuclid} to match the Euclidean subspace of this Minkowski space.");

        // Build the conformal null vector directly to avoid AppendZeros allocation.
        var normSq = vgaPoint.L2NormSquared();
        
        // e_o = -0.5 e_+ + 0.5 e_-   and   e_∞ = e_+ + e_-
        // q = p + (-0.5 + 0.5*|p|²) e_+ + (0.5 + 0.5*|p|²) e_-
        var vec = new DenseVector(n)
        {
            [0] = vgaPoint.X,
            [1] = vgaPoint.Y,
            [2] = vgaPoint.Z,
            
            [n - 2] = -0.5 + 0.5 * normSq,
            [n - 1] = 0.5 + 0.5 * normSq
        };
        
        return MinkowskiSpaceBase.Vector(vec, weight);
    }

    /// <summary>
    /// Embeds a Euclidean vector into the Conformal model as a null point.
    /// <para>Formula: q = p + e_o + 0.5 * |p|² * e_∞</para>
    /// </summary>
    public CanonicalSubspace Point(LinFloat64Vector4D vgaPoint, double weight = 1d)
    {
        var n = MinkowskiSpaceBase.Dimensions;
        var nEuclid = n - 2;

        if (vgaPoint.Count != nEuclid)
            throw new ArgumentException($"Point dimension must be {nEuclid} to match the Euclidean subspace of this Minkowski space.");

        // Build the conformal null vector directly to avoid AppendZeros allocation.
        var normSq = vgaPoint.L2NormSquared();
        
        // e_o = -0.5 e_+ + 0.5 e_-   and   e_∞ = e_+ + e_-
        // q = p + (-0.5 + 0.5*|p|²) e_+ + (0.5 + 0.5*|p|²) e_-
        var vec = new DenseVector(n)
        {
            [0] = vgaPoint.X,
            [1] = vgaPoint.Y,
            [2] = vgaPoint.Z,
            [3] = vgaPoint.W,
            
            [n - 2] = -0.5 + 0.5 * normSq,
            [n - 1] = 0.5 + 0.5 * normSq
        };
        
        return MinkowskiSpaceBase.Vector(vec, weight);
    }

    /// <summary>
    /// Embeds a Euclidean vector into the Conformal model as a null point.
    /// <para>Formula: q = p + e_o + 0.5 * |p|² * e_∞</para>
    /// </summary>
    public CanonicalSubspace Point(double[] vgaPoint, double weight = 1d)
    {
        var n = MinkowskiSpaceBase.Dimensions;
        var nEuclid = n - 2;

        if (vgaPoint.Length != nEuclid)
            throw new ArgumentException($"Point dimension must be {nEuclid} to match the Euclidean subspace of this Minkowski space.");

        // Build the conformal null vector directly to avoid AppendZeros allocation.
        var vec = new DenseVector(n);
        var qValues = vec.Values;
        var normSq = 0.0;
        for (var i = 0; i < nEuclid; i++)
            normSq += vgaPoint[i] * vgaPoint[i];
        
        Array.Copy(vgaPoint, 0, qValues, 0, nEuclid);
        
        // e_o = -0.5 e_+ + 0.5 e_-   and   e_∞ = e_+ + e_-
        // q = p + (-0.5 + 0.5*|p|²) e_+ + (0.5 + 0.5*|p|²) e_-
        qValues[n - 2] = -0.5 + 0.5 * normSq;
        qValues[n - 1] = 0.5 + 0.5 * normSq;

        return MinkowskiSpaceBase.Vector(vec, weight);
    }

    /// <summary>
    /// Embeds a Euclidean vector into the Conformal model as a null point.
    /// <para>Formula: q = p + e_o + 0.5 * |p|² * e_∞</para>
    /// </summary>
    public CanonicalSubspace Point(RealVector vgaPoint, double weight = 1d)
    {
        var n = MinkowskiSpaceBase.Dimensions;
        var nEuclid = n - 2;

        if (vgaPoint.Count != nEuclid)
            throw new ArgumentException($"Point dimension must be {nEuclid} to match the Euclidean subspace of this Minkowski space.");

        // Build the conformal null vector directly to avoid AppendZeros allocation.
        var vec = new DenseVector(n);
        var qValues = vec.Values;
        var normSq = 0.0;

        if (vgaPoint is DenseVector denseP)
        {
            var pVals = denseP.Values;
            Array.Copy(pVals, 0, qValues, 0, nEuclid);
            for (var i = 0; i < nEuclid; i++)
                normSq += pVals[i] * pVals[i];
        }
        else
        {
            for (var i = 0; i < nEuclid; i++)
            {
                var val = vgaPoint[i];
                qValues[i] = val;
                normSq += val * val;
            }
        }

        // e_o = -0.5 e_+ + 0.5 e_-   and   e_∞ = e_+ + e_-
        // q = p + (-0.5 + 0.5*|p|²) e_+ + (0.5 + 0.5*|p|²) e_-
        qValues[n - 2] = -0.5 + 0.5 * normSq;
        qValues[n - 1] = 0.5 + 0.5 * normSq;

        return MinkowskiSpaceBase.Vector(vec, weight);
    }

    /// <summary>
    /// IPNS hyperplane π = n + δ·e_∞, the set of points with n·x = δ.
    /// </summary>
    public CanonicalSubspace IpnsHyperPlane(RealVector normal, double distance, double weight = 1.0)
    {
        ArgumentNullException.ThrowIfNull(normal);

        var dim = MinkowskiSpaceBase.Dimensions;
        var nEuc = dim - 2;

        if (normal.Count != nEuc)
            throw new ArgumentException($"Normal dimension must be {nEuc}.", nameof(normal));

        if (!double.IsFinite(distance))
            throw new ArgumentException("Distance must be finite.", nameof(distance));

        var piVec = new DenseVector(dim);
        var values = piVec.Values;

        for (var i = 0; i < nEuc; i++)
            values[i] = normal[i];

        // e_∞ = e₊ + e₋
        values[nEuc] = distance;
        values[nEuc + 1] = distance;

        return MinkowskiSpaceBase.Vector(piVec, weight);
    }

    
    /// <summary>
    /// Constructs the Conformal seed point required for generating OPNS rounds.
    /// <para>Formula: S = p + e_o + 0.5 * (|p|² + ρ²) * e_∞</para>
    /// <para>Matches Table 14.1 direct round standard form Tp[(o + ½ρ²∞) E].</para>
    /// </summary>
    public CanonicalSubspace OpnsRoundSeed(RealVector p, double squaredRadius, double weight = 1d)
    {
        var n = MinkowskiSpaceBase.Dimensions;
        var nEuclid = n - 2;

        if (p.Count != nEuclid)
            throw new ArgumentException($"Point dimension must be {nEuclid} to match the Euclidean subspace of this Minkowski space.");

        var vec = new DenseVector(n);
        var vecVals = vec.Values;
        var pSq = 0.0;

        if (p is DenseVector denseP)
        {
            var pVals = denseP.Values;
            for (var i = 0; i < nEuclid; i++)
            {
                var val = pVals[i];
                vecVals[i] = val;
                pSq += val * val;
            }
        }
        else
        {
            for (var i = 0; i < nEuclid; i++)
            {
                var val = p[i];
                vecVals[i] = val;
                pSq += val * val;
            }
        }

        // S = e_o + p + 0.5*(pSq + ρ²)*e_∞ mapped to {e_+, e_-} diagonal basis
        vecVals[n - 2] = 0.5 * (pSq - 1.0) + 0.5 * squaredRadius;
        vecVals[n - 1] = 0.5 * (pSq + 1.0) + 0.5 * squaredRadius;

        return MinkowskiSpaceBase.Vector(vec, weight);
    }

    /// <summary>
    /// Direct Direction: E ∧ e_∞
    /// <para>Table 14.1 condition: ∞∧X = 0, ∞⌋X = 0.</para>
    /// </summary>
    public CanonicalSubspace OpnsDirection(EuclideanSubspace attitude, double weight = 1)
    {
        var n = MinkowskiSpaceBase.Dimensions;
        var k = attitude.SubspaceDimensions;
        
        // 1. Pre-allocate exact-sized matrix for [E | e_∞]
        var matrix = new DenseMatrix(n, k + 1);
        var span = matrix.Values;
        
        // 2. Col 0..k-1: Euclidean attitude (E)
        if (attitude.BasisMatrix is DenseMatrix denseE)
        {
            var nEuc = n - 2;
            var src = denseE.Values;
            for (var col = 0; col < k; col++)
                Array.Copy(src, col * nEuc, span, col * n, nEuc);
        }
        else
        {
            var nEuc = n - 2;
            for (var col = 0; col < k; col++)
            for (var row = 0; row < nEuc; row++)
                span[col * n + row] = attitude.BasisMatrix[row, col];
        }

        // 3. Col k: e_∞ (Normalized for Euclidean SVD compliance)
        var colInf = k * n;
        var invSqrt2 = 1.0 / Math.Sqrt(2.0); 
        span[colInf + n - 2] = invSqrt2; // e_+
        span[colInf + n - 1] = invSqrt2; // e_-

        // E and e_∞ are disjoint in support, making the combined matrix strictly Euclidean orthonormal.
        // We fold the Euclidean magnitude of e_∞ (sqrt(2)) into the final geometric weight.
        var finalWeight = weight * attitude.Weight * Math.Sqrt(2.0);
        
        return MinkowskiSpaceBase.Subspace(matrix, finalWeight, assumeOrthonormal: true);
    }

    /// <summary>
    /// Constructs a Direct Flat (OPNS) from a set of Euclidean points.
    /// <para>Formula: p_1 ∧ p_2 ∧ ... ∧ p_k ∧ e_∞</para>
    /// </summary>
    public CanonicalSubspace OpnsFlat(EuclideanQuadraticSpace euclideanSpaceBase, params RealVector[] points)
    {
        var (attitude, center) = euclideanSpaceBase.GetAffineFlatAttitudeCenter(points);

        return OpnsFlat(center, attitude);
    }

    /// <summary>
    /// Direct Flat: p ∧ E ∧ e_∞
    /// <para>Table 14.1 condition: ∞∧X = 0, ∞⌋X ≠ 0.</para>
    /// </summary>
    public CanonicalSubspace OpnsFlat(RealVector center, EuclideanSubspace attitude, double weight = 1)
    {
        var n = MinkowskiSpaceBase.Dimensions;
        var nEuc = n - 2;
        var k = attitude.SubspaceDimensions;
        var matrix = new DenseMatrix(n, k + 2);
        var span = matrix.Values;

        // Col 0: point p
        var centerSqNorm = 0.0;
        if (center is DenseVector denseC)
        {
            var cVals = denseC.Values;
            for (var i = 0; i < nEuc; i++)
            {
                var val = cVals[i];
                span[i] = val;
                centerSqNorm += val * val;
            }
        }
        else
        {
            for (var i = 0; i < nEuc; i++)
            {
                var val = center[i];
                span[i] = val;
                centerSqNorm += val * val;
            }
        }
        // p = c + 0.5(|c|² - 1)e_+ + 0.5(|c|² + 1)e_-
        span[n - 2] = 0.5 * (centerSqNorm - 1.0);
        span[n - 1] = 0.5 * (centerSqNorm + 1.0);

        // Col 1..k: E (attitude)
        if (attitude.BasisMatrix is DenseMatrix denseE)
        {
            var src = denseE.Values;
            for (var col = 0; col < k; col++)
                Array.Copy(src, col * nEuc, span, (col + 1) * n, nEuc);
        }
        else
        {
            for (var col = 0; col < k; col++)
            for (var row = 0; row < nEuc; row++)
                span[(col + 1) * n + row] = attitude.BasisMatrix[row, col];
        }

        // Col k+1: e_∞
        var colInf = (k + 1) * n;
        span[colInf + n - 2] = 1.0;
        span[colInf + n - 1] = 1.0;

        // Let Subspace() handle the SVD. It extracts the proper Grassmannian volume factors.
        var baseWeight = attitude.Weight * weight;
        return MinkowskiSpaceBase.Subspace(matrix, baseWeight, assumeOrthonormal: false);
    }

    /// <summary>
    /// Direct Tangent: p ∧ E
    /// <para>Table 14.1 condition: ∞∧X ≠ 0, ∞⌋X ≠ 0, X² = 0.</para>
    /// </summary>
    public CanonicalSubspace OpnsTangent(RealVector center, EuclideanSubspace attitude, double weight = 1)
    {
        var n = MinkowskiSpaceBase.Dimensions;
        var nEuc = n - 2;
        var k = attitude.SubspaceDimensions;
        var matrix = new DenseMatrix(n, k + 1);
        var span = matrix.Values;

        var centerSpan = center is DenseVector denseC 
            ? denseC.Values.AsSpan() 
            : center.ToArray().AsSpan();

        // Col 0: point p
        var centerSqNorm = 0.0;
        for (var i = 0; i < nEuc; i++)
        {
            var val = centerSpan[i];
            span[i] = val;
            centerSqNorm += val * val;
        }
        span[n - 2] = 0.5 * (centerSqNorm - 1.0);
        span[n - 1] = 0.5 * (centerSqNorm + 1.0);

        // Col 1..k: T_p[E] (Translated attitude)
        if (attitude.BasisMatrix is DenseMatrix denseE)
        {
            var src = denseE.Values;
            for (var col = 0; col < k; col++)
            {
                var colOffsetA = col * nEuc;
                var colOffsetM = (col + 1) * n;
                
                var dist = 0.0;
                for (var row = 0; row < nEuc; row++)
                {
                    var ai = src[colOffsetA + row];
                    span[colOffsetM + row] = ai;
                    dist += centerSpan[row] * ai;
                }
                
                span[colOffsetM + n - 2] = dist; // e_+
                span[colOffsetM + n - 1] = dist; // e_-
            }
        }
        else
        {
            for (var col = 0; col < k; col++)
            {
                var colOffsetM = (col + 1) * n;
                var dist = 0.0;
                for (var row = 0; row < nEuc; row++)
                {
                    var ai = attitude.BasisMatrix[row, col];
                    span[colOffsetM + row] = ai;
                    dist += centerSpan[row] * ai;
                }
                
                span[colOffsetM + n - 2] = dist; // e_+
                span[colOffsetM + n - 1] = dist; // e_-
            }
        }

        var baseWeight = attitude.Weight * weight;
        return MinkowskiSpaceBase.Subspace(matrix, baseWeight, assumeOrthonormal: false);
    }

    /// <summary>
    /// Constructs a Direct Real Round (OPNS) from a set of Euclidean points on its surface.
    /// <para>Internally finds the center, subspace, and radius of the subspace sphere passing through the points</para>
    /// </summary>
    public CanonicalSubspace OpnsRealRound(EuclideanQuadraticSpace euclideanSpaceBase, params RealVector[] points)
    {
        var (attitude, center, radius) = euclideanSpaceBase.GetSubspaceSphere(points);

        return OpnsRound(center, attitude, radius * radius);
    }

    /// <summary>
    /// Constructs a Direct Imaginary Round (OPNS) from a set of Euclidean points on its surface.
    /// <para>Internally finds the center, subspace, and radius of the subspace sphere passing through the points</para>
    /// </summary>
    public CanonicalSubspace OpnsImaginaryRound(EuclideanQuadraticSpace euclideanSpaceBase, params RealVector[] points)
    {
        var (attitude, center, radius) = euclideanSpaceBase.GetSubspaceSphere(points);

        return OpnsRound(center, attitude, -radius * radius);
    }

    /// <summary>
    /// Direct Round: S ∧ E  where S = e_o + c + ½(|c|² + ρ²)e_∞
    /// <para>Table 14.1 condition: ∞∧X ≠ 0, ∞⌋X ≠ 0, X² ≠ 0.</para>
    /// </summary>
    public CanonicalSubspace OpnsRound(RealVector center, EuclideanSubspace attitude, double squaredRadius, double weight = 1)
    {
        var n = MinkowskiSpaceBase.Dimensions;
        var nEuc = n - 2;
        var k = attitude.SubspaceDimensions;
        var matrix = new DenseMatrix(n, k + 1);
        var span = matrix.Values;

        var centerSpan = center is DenseVector denseC 
            ? denseC.Values.AsSpan() 
            : center.ToArray().AsSpan();

        // Col 0: seed S
        var centerSqNorm = 0.0;
        for (var i = 0; i < nEuc; i++)
        {
            var val = centerSpan[i];
            span[i] = val;
            centerSqNorm += val * val;
        }
        // S = c + 0.5(|c|² + ρ² - 1)e_+ + 0.5(|c|² + ρ² + 1)e_-
        span[n - 2] = 0.5 * (centerSqNorm - 1.0) + 0.5 * squaredRadius;
        span[n - 1] = 0.5 * (centerSqNorm + 1.0) + 0.5 * squaredRadius;

        // Col 1..k: T_p[E] (Translated attitude)
        if (attitude.BasisMatrix is DenseMatrix denseE)
        {
            var src = denseE.Values;
            for (var col = 0; col < k; col++)
            {
                var colOffsetA = col * nEuc;
                var colOffsetM = (col + 1) * n;
                
                var dist = 0.0;
                for (var row = 0; row < nEuc; row++)
                {
                    var ai = src[colOffsetA + row];
                    span[colOffsetM + row] = ai;
                    dist += centerSpan[row] * ai;
                }
                
                span[colOffsetM + n - 2] = dist; // e_+
                span[colOffsetM + n - 1] = dist; // e_-
            }
        }
        else
        {
            for (var col = 0; col < k; col++)
            {
                var colOffsetM = (col + 1) * n;
                var dist = 0.0;
                for (var row = 0; row < nEuc; row++)
                {
                    var ai = attitude.BasisMatrix[row, col];
                    span[colOffsetM + row] = ai;
                    dist += centerSpan[row] * ai;
                }
                
                span[colOffsetM + n - 2] = dist; // e_+
                span[colOffsetM + n - 1] = dist; // e_-
            }
        }

        var baseWeight = weight * attitude.Weight;
        return MinkowskiSpaceBase.Subspace(matrix, baseWeight, assumeOrthonormal: false);
    }
    

    /// <summary>
    /// IPNS Direction: dual of direct direction.
    /// <para>Table 14.1: dual direction.</para>
    /// </summary>
    public CanonicalSubspace IpnsDirection(EuclideanSubspace attitude, double weight = 1.0)
    {
        var n = attitude.SpaceDimensions;
        var sign = n.IsOdd() ? -1 : 1;

        return OpnsDirection(
            attitude.GaDual(sign), 
            weight
        );
    }

    /// <summary>
    /// Constructs a Dual Flat (IPNS) from a set of Euclidean points.
    /// <para>Formula: Dual(p_1 ∧ p_2 ∧ ... ∧ p_k ∧ e_∞)</para>
    /// </summary>
    public CanonicalSubspace IpnsFlat(EuclideanQuadraticSpace euclideanSpaceBase, params RealVector[] points)
    {
        var (attitude, center) = 
            euclideanSpaceBase.GetAffineFlatAttitudeCenter(points);

        return IpnsFlat(center, attitude);

        //var (normal, distance) = euclideanSpace.GetAffineFlatNormalDistance(points);

        //return CGaIpnsFlat(distance, normal);
    }

    /// <summary>
    /// IPNS Flat: dual of direct flat.
    /// <para>Constructed directly as the wedge product of orthogonal IPNS hyperplanes.</para>
    /// <para>Matches Table 14.1 dual flat standard form: E^* + e_∞ ∧ (c ⌋ E^*).</para>
    /// </summary>
    public CanonicalSubspace IpnsFlat(RealVector center, EuclideanSubspace attitude, double weight = 1)
    {
        var n = MinkowskiSpaceBase.Dimensions - 2;

        // 1. Calculate the Euclidean dual of the attitude (E*)
        // To perfectly match the algebraic dual of OpnsFlat (p ∧ E ∧ ∞),
        // we must account for the parity shift caused by commuting E and o.
        var k = attitude.SubspaceDimensions;
        var parity = k.IsEven() ? -1 : 1;
        var attitudeStar = attitude.GaDual(parity);
        var kStar = attitudeStar.SubspaceDimensions;

        // Trivial case: If E is the full space, the flat is the full space.
        if (kStar == 0)
            return MinkowskiSpaceBase.Scalar(weight * attitudeStar.Weight);

        // 2. Pre-allocate the exact-sized matrix for the k* hyperplanes
        var matrix = new DenseMatrix(MinkowskiSpaceBase.Dimensions, kStar);
        var span = matrix.Values;

        var centerSpan = center is DenseVector denseCenter
            ? denseCenter.Values.AsSpan()
            : center.ToArray().AsSpan();

        // 3. Construct the IPNS hyperplanes: P_i = ai + (c · ai)e_∞
        if (attitudeStar.BasisMatrix is DenseMatrix denseE)
        {
            var aVals = denseE.Values;
            for (var col = 0; col < kStar; col++)
            {
                var colOffsetA = col * n;
                var colOffsetM = col * MinkowskiSpaceBase.Dimensions;

                var dist = 0.0;
                for (var row = 0; row < n; row++)
                {
                    var ai = aVals[colOffsetA + row];
                    span[colOffsetM + row] = ai;
                    dist += centerSpan[row] * ai;
                }

                // Map to the diagonal metric basis: e_∞ = e_+ + e_-
                span[colOffsetM + MinkowskiSpaceBase.Dimensions - 2] = dist; // e_+
                span[colOffsetM + MinkowskiSpaceBase.Dimensions - 1] = dist; // e_-
            }
        }
        else
        {
            // Fallback for non-dense/sparse matrices
            for (var col = 0; col < kStar; col++)
            {
                var colOffsetM = col * MinkowskiSpaceBase.Dimensions;
                var dist = 0.0;
                for (var row = 0; row < n; row++)
                {
                    var ai = attitudeStar.BasisMatrix[row, col];
                    span[colOffsetM + row] = ai;
                    dist += centerSpan[row] * ai;
                }

                span[colOffsetM + MinkowskiSpaceBase.Dimensions - 2] = dist; // e_+
                span[colOffsetM + MinkowskiSpaceBase.Dimensions - 1] = dist; // e_-
            }
        }

        // 4. Delegate to Subspace factory to extract volume and orthogonalize
        var baseWeight = attitudeStar.Weight * weight;
        return MinkowskiSpaceBase.Subspace(matrix, baseWeight, assumeOrthonormal: false);
    }

    /// <summary>
    /// IPNS Flat: dual of direct flat.
    /// <para>
    /// Constructed directly as the wedge product of orthogonal IPNS hyperplanes.
    /// For higher-codimension flats (grade > 1), the <paramref name="signedDistance"/> is applied 
    /// strictly along the primary normal direction (the first basis vector of the subspace). 
    /// This flawlessly pairs with the output of <see cref="EuclideanQuadraticSpace.GetSubspaceFlatNormalDistance"/>.
    /// </para>
    /// </summary>
    /// <param name="signedDistance">The orthogonal signed distance from the origin to the flat.</param>
    /// <param name="normal">The Euclidean subspace defining the flat's normal space.</param>
    /// <param name="weight">The optional scalar geometric weight.</param>
    /// <returns>A <see cref="CanonicalSubspace"/> representing the IPNS Flat.</returns>
    public CanonicalSubspace IpnsFlat(double signedDistance, EuclideanSubspace normal, double weight = 1.0)
    {
        var dim = MinkowskiSpaceBase.Dimensions;
        var nEuclid = dim - 2;
        var k = normal.SubspaceDimensions;

        // Trivial case: A scalar normal space implies the flat is the entire ambient space
        if (k == 0)
            return MinkowskiSpaceBase.Scalar(weight * normal.Weight);

        // Pre-allocate the exact-sized matrix for the k hyperplanes
        var matrix = new DenseMatrix(dim, k);
        var span = matrix.Values;

        // 1. Copy the Euclidean normal basis into the ambient Minkowski matrix
        // Fast path: Zero-allocation array transfer to bypass MathNet virtual indexers
        if (normal.BasisMatrix is DenseMatrix denseNormal)
        {
            var src = denseNormal.Values;
            for (var col = 0; col < k; col++)
            {
                Array.Copy(src, col * nEuclid, span, col * dim, nEuclid);
            }
        }
        else
        {
            // Fallback for non-dense/sparse matrices
            for (var col = 0; col < k; col++)
            {
                var colOffsetM = col * dim;
                for (var row = 0; row < nEuclid; row++)
                {
                    span[colOffsetM + row] = normal.BasisMatrix[row, col];
                }
            }
        }

        // 2. Apply the distance shift along the primary normal vector
        // The IPNS flat is the wedge product of hyperplanes.
        // P_0 = a_0 + d * e_inf  (Shifted hyperplane)
        // P_i = ai              (Hyperplanes passing through origin for i > 0)
        // Mapped to the diagonal metric basis: e_∞ = e_+ + e_-
        span[dim - 2] = signedDistance; // e_+ component of the first column
        span[dim - 1] = signedDistance; // e_- component of the first column

        // 3. Delegate to Subspace factory to extract volume and orthogonalize
        var baseWeight = normal.Weight * weight;

        return MinkowskiSpaceBase.Subspace(matrix, baseWeight, assumeOrthonormal: false);
    }

    /// <summary>
    /// Directly constructs an IPNS Tangent blade from a Euclidean point and an attitude subspace.
    /// <para>Formula: p ∧ E*</para>
    /// </summary>
    public CanonicalSubspace IpnsTangent(RealVector point, EuclideanSubspace attitude, double weight = 1.0)
    {
        return OpnsTangent(
            point,
            attitude.GaDual(-1),
            weight
        );
    }

    /// <summary>
    /// Constructs a Dual Real Round (IPNS) from a set of Euclidean points on its surface.
    /// <para>Internally finds the center, subspace, and radius of the subspace sphere passing through the points</para>
    /// </summary>
    public CanonicalSubspace IpnsRealRound(EuclideanQuadraticSpace euclideanSpaceBase, params RealVector[] points)
    {
        var (attitude, center, radius) = euclideanSpaceBase.GetSubspaceSphere(points);

        return IpnsRound(center, attitude, radius * radius);
    }

    /// <summary>
    /// Constructs a Dual Imaginary Round (IPNS) from a set of Euclidean points on its surface.
    /// <para>Internally finds the center, subspace, and radius of the subspace sphere passing through the points</para>
    /// </summary>
    public CanonicalSubspace IpnsImaginaryRound(EuclideanQuadraticSpace euclideanSpaceBase, params RealVector[] points)
    {
        var (attitude, center, radius) = euclideanSpaceBase.GetSubspaceSphere(points);

        return IpnsRound(center, attitude, -radius * radius);
    }

    /// <summary>
    /// IPNS Round: dual of direct round.
    /// <para>Table 14.1: dual round.</para>
    /// </summary>
    public CanonicalSubspace IpnsRound(RealVector center, EuclideanSubspace attitude, double squaredRadius, double weight = 1.0)
    {
        return OpnsRound(
            center,
            attitude.GaDual(-1),
            -squaredRadius,
            weight
        );
    }
    
    
    /// <summary>
    /// Creates the square matrix defining the musical isomorphism on a diagonal Minkowski basis.
    /// Formulated as: eo -> -ei, ei -> -eo mapped into the {e+, e-} diagonal basis.
    /// </summary>
    public RealMatrix MusicalIsomorphismMatrix()
    {
        var n = MinkowskiSpaceBase.Dimensions - 2;
        var matrix = new DenseMatrix(MinkowskiSpaceBase.Dimensions, MinkowskiSpaceBase.Dimensions);

        // The Euclidean basis vectors e_k map to themselves
        for (var i = 0; i < n; i++)
            matrix[i, i] = 1.0;

        // The basis vectors e_+ and e_- map according to the derived 2x2 block
        var epIndex = n;
        var emIndex = n + 1;

        matrix[epIndex, epIndex] = 1.25;
        matrix[emIndex, epIndex] = 0.75;

        matrix[epIndex, emIndex] = -0.75;
        matrix[emIndex, emIndex] = -1.25;

        return matrix;
    }

    /// <summary>
    /// Creates a DiagonalQuadraticSimilitude representing the musical isomorphism.
    /// Because the isomorphism is a perfect metric isometry with a determinant of -1, 
    /// the internal Cartan–Dieudonné decomposition will reduce this to a single metric reflection.
    /// </summary>
    public CanonicalSimilitude MusicalIsomorphism()
    {
        if (MinkowskiSpaceBase.IsEuclidean)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(MinkowskiSpaceBase.Dimensions, 0));

        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        // Allocate a single-column matrix for the one reflection vector
        var normals = new DenseMatrix(dim, 1);
        var values = normals.Values;

        var epIndex = n;
        var emIndex = n + 1;

        // v = e_+ + 3e_-
        values[epIndex] = 1.0;
        values[emIndex] = 3.0;

        return MinkowskiSpaceBase.Similitude(normals);
    }

    /// <summary>
    /// Creates a CGA Translation versor map.
    /// </summary>
    public CanonicalSimilitude Translation(RealVector vgaTranslationVector)
    {
        var aNorm = vgaTranslationVector.L2Norm();

        // Identity check: Translation by 0 generates an empty reflection list
        if (aNorm < Tolerances.Geometric)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(MinkowskiSpaceBase.Dimensions, 0));

        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        // Allocate exactly enough space for 2 vectors
        var normals = new DenseMatrix(dim, 2);
        var values = normals.Values;

        var epIndex = n;
        var emIndex = n + 1;
        var halfNorm = 0.5 * aNorm;

        for (var k = 0; k < n; k++)
        {
            var unitVal = vgaTranslationVector[k] / aNorm;
            values[k] = unitVal;             // Column 0: n1
            values[dim + k] = unitVal;       // Column 1: n2
        }

        // Inject the e_i = (e_+ + e_-) shift into the second reflection
        values[dim + epIndex] = -halfNorm;
        values[dim + emIndex] = -halfNorm;

        return MinkowskiSpaceBase.Similitude(normals);
    }

    /// <summary>
    /// Creates a CGA Transversion (Special Conformal Transformation) versor map.
    /// </summary>
    public CanonicalSimilitude Transversion(RealVector vgaTransversionVector)
    {
        var vNorm = vgaTransversionVector.L2Norm();

        if (vNorm < Tolerances.Geometric)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(MinkowskiSpaceBase.Dimensions, 0));

        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;
        var normals = new DenseMatrix(dim, 2);
        var values = normals.Values;

        var epIndex = n;
        var emIndex = n + 1;

        // BUG FIX: The transversion versor generator is K_v = 1 - v * e_o (not 1 - 0.5 * v * e_o).
        // The 0.5 factor from the translation versor T_v is canceled out by the conformal 
        // inversion S_0 e_inf S_0 = -2 e_o. 
        // Since e_o = -0.5 e_+ + 0.5 e_-, we need n_2 = v_hat - ||v|| e_o = v_hat + 0.5 ||v|| e_+ - 0.5 ||v|| e_-.
        var halfNorm = 0.5 * vNorm;

        for (var k = 0; k < n; k++)
        {
            var unitVal = vgaTransversionVector[k] / vNorm;
            values[k] = unitVal;          // Plane reflection
            values[dim + k] = unitVal;    // Sphere reflection
        }

        // Inject the -1.0 * e_o shift into the first applied reflection (Column 1)
        values[dim + epIndex] = halfNorm;
        values[dim + emIndex] = -halfNorm;

        return MinkowskiSpaceBase.Similitude(normals);
    }

    /// <summary>
    /// Creates a CGA Dilation versor map by inverting through two concentric spheres.
    /// </summary>
    public CanonicalSimilitude Scaling(RealVector center, double scalingFactor)
    {
        if (scalingFactor <= 0)
            throw new ArgumentException("Scale must be positive.");

        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        if (center == null || center.Count != n)
            throw new ArgumentException($"Center dimension must match the Euclidean base space ({n}).");

        // Return identity map if scale is essentially 1.0
        if (Math.Abs(scalingFactor - 1.0) < Tolerances.Geometric)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(dim, 0));

        var normals = new DenseMatrix(dim, 2);
        var values = normals.Values; // Accessing the 1D column-major array for performance

        var epIndex = n;
        var emIndex = n + 1;

        var centerSqNorm = 0.0;
        for (var i = 0; i < n; i++)
        {
            centerSqNorm += center[i] * center[i];
        }

        // Base offsets for columns in a 1D column-major array
        var col1Offset = 0;   // Index 0: Sphere 2
        var col2Offset = dim; // Index 1: Sphere 1 (Applied First)

        // Set Euclidean center components for both spheres
        for (var i = 0; i < n; i++)
        {
            values[col1Offset + i] = center[i];
            values[col2Offset + i] = center[i];
        }

        // Sphere 1: radiusSq = 1.0 (Applied FIRST -> Column 2)
        var eInf1 = 0.5 * (centerSqNorm - 1.0);
        values[col2Offset + epIndex] = eInf1 - 0.5;
        values[col2Offset + emIndex] = eInf1 + 0.5;

        // Sphere 2: radiusSq = scalingFactor (Applied SECOND -> Column 1)
        var eInf2 = 0.5 * (centerSqNorm - scalingFactor);
        values[col1Offset + epIndex] = eInf2 - 0.5;
        values[col1Offset + emIndex] = eInf2 + 0.5;

        return MinkowskiSpaceBase.Similitude(normals);
    }
    
    /// <summary>
    /// Creates a CGA Dilation versor map.
    /// </summary>
    public CanonicalSimilitude Scaling(double scalingFactor)
    {
        if (scalingFactor <= 0)
            throw new ArgumentException("Scale must be positive.");

        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        // Return identity map if scale is essentially 1.0
        if (Math.Abs(scalingFactor - 1.0) < Tolerances.Geometric)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(dim, 0));

        var normals = new DenseMatrix(dim, 2);
        var values = normals.Values; // Accessing the 1D column-major array for performance

        var epIndex = n;
        var emIndex = n + 1;

        // Base offsets for columns in a 1D column-major array
        var col1Offset = 0;   // Index 0: Sphere 2
        var col2Offset = dim; // Index 1: Sphere 1 (Applied First)

        // Sphere 1: radiusSq = 1.0 (Applied FIRST -> Column 2)
        var eInf1 = -0.5;
        values[col2Offset + epIndex] = eInf1 - 0.5;
        values[col2Offset + emIndex] = eInf1 + 0.5;

        // Sphere 2: radiusSq = scalingFactor (Applied SECOND -> Column 1)
        var eInf2 = -0.5 * scalingFactor;
        values[col1Offset + epIndex] = eInf2 - 0.5;
        values[col1Offset + emIndex] = eInf2 + 0.5;

        return MinkowskiSpaceBase.Similitude(normals);
    }
    
    /// <summary>
    /// Embeds a Euclidean similitude x ↦ s·R·x in CGA. The isometry R is embedded through its reflection normals; the
    /// scale is realised geometrically as a dilation about the origin (and, for s &lt; 0, a point reflection through the
    /// origin). Previously the Euclidean scale was copied into the CGA ScalingFactor, which only re-weights homogeneous
    /// points and therefore had no geometric effect.
    /// </summary>
    public CanonicalSimilitude EuclideanSimilitude(EuclideanSimilitude euclideanVersor)
    {
        ArgumentNullException.ThrowIfNull(euclideanVersor);

        var dim = MinkowskiSpaceBase.Dimensions;
        var euclideanNormals = euclideanVersor.ReflectionVectorsMatrix;
        var nEuclid = euclideanNormals.RowCount;
        var k = euclideanNormals.ColumnCount;

        if (nEuclid != dim - 2)
            throw new ArgumentException($"Euclidean versor dimensions ({nEuclid}) do not match the Euclidean subspace dimensions of this CGA space ({dim - 2}).", nameof(euclideanVersor));

        var scale = euclideanVersor.ScalingFactor;
        if (scale == 0.0)
            throw new ArgumentException("A similitude with zero scale has no conformal embedding.", nameof(euclideanVersor));

        var absScale = Math.Abs(scale);
        var needsDilation = Math.Abs(absScale - 1.0) > Tolerances.Geometric;
        var needsInversion = scale < 0.0;

        var colCount = k + (needsDilation ? 2 : 0) + (needsInversion ? 2 : 0);
        if (colCount == 0)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(dim, 0));

        var cgaNormals = new DenseMatrix(dim, colCount);
        var dst = cgaNormals.Values;
        var src = euclideanNormals.Values;

        // Euclidean reflections (e₊, e₋ rows stay zero). Origin-centred dilation and −I commute with them.
        for (var col = 0; col < k; col++)
            Array.Copy(src, col * nEuclid, dst, col * dim, nEuclid);

        var offset = k * dim;

        if (needsDilation)
        {
            WriteDilationReflectionPair(dst, offset, dim, ReadOnlySpan<double>.Empty, absScale);
            offset += 2 * dim;
        }

        if (needsInversion)
        {
            // x ↦ −x as reflections in e₊ and e₋ (see OriginReflection).
            dst[offset + dim - 2] = 1.0;
            dst[offset + dim + dim - 1] = 1.0;
        }

        return new CanonicalSimilitude(MinkowskiSpaceBase, cgaNormals, 1.0);
    }

    /// <summary>
    /// Creates a CGA Rotation versor map based on an NxN Euclidean rotation matrix.
    /// </summary>
    public CanonicalSimilitude EuclideanRotation(RealMatrix euclideanRotation)
    {
        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        if (euclideanRotation.RowCount != n || euclideanRotation.ColumnCount != n)
            throw new ArgumentException("Rotation matrix must match Euclidean dimensions.");

        var matrix = new DenseMatrix(dim, dim);

        // Embed Euclidean rotation
        matrix.SetSubMatrix(0, 0, euclideanRotation);

        // e+ and e- remain invariant under pure origin rotations
        matrix[n, n] = 1.0;
        matrix[n + 1, n + 1] = 1.0;

        return MinkowskiSpaceBase.SimilitudeFromIsometryMatrix(matrix, 1.0);
    }

    /// <summary>
    /// Improper conformal transformation: reflection in a hyperplane through the origin (versor n).
    /// </summary>
    public CanonicalSimilitude OriginHyperPlaneReflection(RealVector euclideanNormal)
    {
        ArgumentNullException.ThrowIfNull(euclideanNormal);

        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        if (euclideanNormal.Count != n)
            throw new ArgumentException($"Normal dimension must be {n}.", nameof(euclideanNormal));

        var normalsMatrix = new DenseMatrix(dim, 1);
        var span = normalsMatrix.Values;

        if (euclideanNormal is DenseVector denseNormal)
            Array.Copy(denseNormal.Values, span, n);
        else
            for (var i = 0; i < n; i++)
                span[i] = euclideanNormal[i];

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Creates an improper conformal transformation representing a reflection in a real\imaginary hypersphere (Spherical Inversion).
    /// Versor: $\sigma = c + o + \frac{1}{2}(c^2 - r^2)\infty$
    /// </summary>
    public CanonicalSimilitude SphericalInversion(RealVector euclideanCenter, double squaredRadius)
    {
        var sphereSubspace = IpnsHyperSphere(euclideanCenter, squaredRadius);
        return new CanonicalSimilitude(MinkowskiSpaceBase, sphereSubspace.BasisMatrix, 1.0);
    }
    
    /// <summary>
    /// Creates a proper conformal transformation representing a reflection in the origin.
    /// Versor: $o \wedge \infty$ (proportional to $e_+ e_-$).
    /// Implemented as the composition of two non-null reflections in the
    /// orthogonal Minkowski basis vectors $e_+$ and $e_-$.
    /// </summary>
    public CanonicalSimilitude OriginReflection()
    {
        var dim = MinkowskiSpaceBase.Dimensions;

        // Exactly 2 reflections: e_+ and e_-
        var normalsMatrix = DenseMatrix.Create(dim, 2, 0d);
        var span = normalsMatrix.Values;

        // Assuming CGA basis ordering: [e_1, ..., e_n, e_+, e_-]
        // Column 0: normal e_+  (index dim - 2)
        span[dim - 2] = 1.0;

        // Column 1: normal e_-  (index dim - 1)
        span[1 * dim + (dim - 1)] = 1.0;

        // The constructor will compute M-weighted co-normals and verify
        // that both e_+ and e_- are non-null (they are, since the metric
        // is diagonal with entries +1 and -1).
        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Reflection (inversion) in the circle σ ∩ π, as the product of reflections in a sphere and a hyperplane.
    /// </summary>
    /// <param name="sphereEuclideanCenter">Sphere center c.</param>
    /// <param name="sphereSquaredRadius">Sphere squared radius ρ².</param>
    /// <param name="planeBivector">
    /// The hyperplane, either as an (n−1)-blade (its oriented Euclidean normal is used) or, when n ≠ 2, as a 1-blade
    /// holding the normal. Previously column 0 of an (n−1)-blade was used as the normal, which is a vector IN the plane.
    /// </param>
    /// <param name="planeOriginDistance">Signed distance δ of the plane, n̂·x = δ.</param>
    /// <remarks>The product is a true circle reflection only when the plane passes through c (σ ⟂ π).</remarks>
    public CanonicalSimilitude CircleReflection(
        RealVector sphereEuclideanCenter,
        double sphereSquaredRadius,
        EuclideanSubspace planeBivector,
        double planeOriginDistance)
    {
        ArgumentNullException.ThrowIfNull(sphereEuclideanCenter);

        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        if (sphereEuclideanCenter.Count != n)
            throw new ArgumentException($"Center dimension must be {n}.", nameof(sphereEuclideanCenter));

        var unitNormal = GetPlaneUnitNormal(planeBivector);

        var normalsMatrix = new DenseMatrix(dim, 2);
        var span = normalsMatrix.Values;

        WriteIpnsSphereToSpan(span, 0, AsReadOnlySpan(sphereEuclideanCenter), sphereSquaredRadius, dim);
        WriteIpnsPlaneToSpan(span, dim, unitNormal, planeOriginDistance, dim);

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Proper conformal map x ↦ s·R(x) + t: R is a rotation by <paramref name="rotationAngle"/> in the oriented plane of
    /// <paramref name="rotationPlaneBivector"/> about the (n−2)-flat through δ·u (u = first plane basis vector,
    /// δ = <paramref name="rotationPlaneOriginDistance"/>), followed by a dilation about the origin and a translation.
    /// </summary>
    public CanonicalSimilitude ScaledRigidBodyMotion(
        double scalingFactor,
        RealVector euclideanTranslationVector,
        EuclideanSubspace rotationPlaneBivector,
        double rotationPlaneOriginDistance,
        LinFloat64PolarAngle rotationAngle)
    {
        ArgumentNullException.ThrowIfNull(euclideanTranslationVector);
        ArgumentNullException.ThrowIfNull(rotationPlaneBivector);

        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        if (!(scalingFactor > 0.0) || !double.IsFinite(scalingFactor))
            throw new ArgumentException("Scaling factor must be positive and finite.", nameof(scalingFactor));

        if (euclideanTranslationVector.Count != n)
            throw new ArgumentException($"Translation dimension must be {n}.", nameof(euclideanTranslationVector));

        if (!double.IsFinite(rotationPlaneOriginDistance))
            throw new ArgumentException("Rotation center distance must be finite.", nameof(rotationPlaneOriginDistance));

        var tNorm = euclideanTranslationVector.L2Norm();
        var needsScale = Math.Abs(scalingFactor - 1.0) > Tolerances.Geometric;
        var needsTranslation = tNorm > Tolerances.Geometric;
        var needsRotation = Math.Abs(rotationAngle.RadiansValue) > Tolerances.Geometric &&
                            rotationPlaneBivector.Weight != 0.0;

        if (needsRotation)
        {
            if (rotationPlaneBivector.SubspaceDimensions != 2)
                throw new ArgumentException("The rotation plane must be a grade-2 subspace.", nameof(rotationPlaneBivector));

            if (rotationPlaneBivector.SpaceDimensions != n)
                throw new ArgumentException($"Rotation plane ambient dimension must be {n}.", nameof(rotationPlaneBivector));
        }

        var colCount = (needsTranslation ? 2 : 0) + (needsScale ? 2 : 0) + (needsRotation ? 2 : 0);
        if (colCount == 0)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(dim, 0));

        var normalsMatrix = new DenseMatrix(dim, colCount);
        var span = normalsMatrix.Values;
        var offset = 0;

        // Applied last: translation.
        if (needsTranslation)
        {
            var direction = new double[n];
            for (var i = 0; i < n; i++)
                direction[i] = euclideanTranslationVector[i] / tNorm;

            WriteTranslationReflectionPair(span, offset, dim, direction, tNorm);
            offset += 2 * dim;
        }

        // Then: dilation about the origin.
        if (needsScale)
        {
            WriteDilationReflectionPair(span, offset, dim, ReadOnlySpan<double>.Empty, scalingFactor);
            offset += 2 * dim;
        }

        // Applied first: rotation about the flat through δ·u.
        if (needsRotation)
        {
            var u = AsReadOnlySpan(rotationPlaneBivector.BasisVector(0)).ToArray();
            var v = AsReadOnlySpan(rotationPlaneBivector.BasisVector(1)).ToArray();

            var (cosHalf, sinHalf) = rotationAngle.HalfPolarAngle();
            sinHalf *= Math.Sign(rotationPlaneBivector.Weight);

            var pivot = new double[n];
            for (var i = 0; i < n; i++)
                pivot[i] = rotationPlaneOriginDistance * u[i];

            WriteRotationReflectionPair(span, offset, dim, u, v, cosHalf, sinHalf, pivot);
        }

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Hyperbolic (dilation-type) loxodromic transformation with fixed points <paramref name="euclideanSourcePoint"/>
    /// (repelling for f &gt; 0) and <paramref name="euclideanSinkPoint"/> (attracting). It multiplies the Apollonian ratio
    /// |x − a| / |x − b| by e^f, so it scales by e^f near the source and by e^−f near the sink.
    /// </summary>
    /// <remarks>
    /// Built from reflections in two Apollonian spheres of a and b, σ_k = A − k²B (A, B the conformal points); a and
    /// b are inverse points of every such sphere, so they are fixed. The previous version composed two dilations whose
    /// factors cancel, which is a translation and fixes neither point. A rotational (elliptic) part needs a rotation
    /// plane, which this signature does not supply.
    /// </remarks>
    public CanonicalSimilitude LoxodromicTransformation(
        RealVector euclideanSourcePoint,
        RealVector euclideanSinkPoint,
        double dilationRotationFactor)
    {
        ArgumentNullException.ThrowIfNull(euclideanSourcePoint);
        ArgumentNullException.ThrowIfNull(euclideanSinkPoint);

        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        if (euclideanSourcePoint.Count != n || euclideanSinkPoint.Count != n)
            throw new ArgumentException($"Points must have dimension {n}.");

        if (!double.IsFinite(dilationRotationFactor))
            throw new ArgumentException("Factor must be finite.", nameof(dilationRotationFactor));

        var a = AsReadOnlySpan(euclideanSourcePoint);
        var b = AsReadOnlySpan(euclideanSinkPoint);

        double aSq = 0, bSq = 0, abSq = 0;
        for (var i = 0; i < n; i++)
        {
            aSq += a[i] * a[i];
            bSq += b[i] * b[i];
            var d = a[i] - b[i];
            abSq += d * d;
        }

        if (!(Math.Sqrt(abSq) > Tolerances.Geometric * Math.Max(1.0, Math.Sqrt(Math.Max(aSq, bSq)))))
            throw new ArgumentException("Source and sink points must be distinct.");

        if (Math.Abs(dilationRotationFactor) <= Tolerances.Geometric)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(dim, 0));

        // σ_k ∝ e^(−f/2)·A − e^(f/2)·B (k² = e^f), scaled symmetrically to keep the entries balanced.
        var alpha = Math.Exp(-0.5 * dilationRotationFactor);
        var beta = Math.Exp(0.5 * dilationRotationFactor);

        var normalsMatrix = new DenseMatrix(dim, 2);
        var span = normalsMatrix.Values;

        // Column 0 (applied second): σ_k.  Column 1 (applied first): σ₁ = A − B, the perpendicular bisector plane.
        for (var i = 0; i < n; i++)
        {
            span[i] = alpha * a[i] - beta * b[i];
            span[dim + i] = a[i] - b[i];
        }

        // Conformal point P = p + (−½ + ½p²)e₊ + (½ + ½p²)e₋
        span[dim - 2] = alpha * (-0.5 + 0.5 * aSq) - beta * (-0.5 + 0.5 * bSq);
        span[dim - 1] = alpha * (0.5 + 0.5 * aSq) - beta * (0.5 + 0.5 * bSq);
        span[dim + dim - 2] = 0.5 * (aSq - bSq);
        span[dim + dim - 1] = 0.5 * (aSq - bSq);

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// The map x ↦ s·x + d·ŵ: dilation about the origin by <paramref name="scalingFactor"/>, then translation by
    /// <paramref name="translationDist"/> along <paramref name="translationDir"/>. (Previously x ↦ x/s² − d·ŵ.)
    /// </summary>
    public CanonicalSimilitude LoxodromicTransformation(
        RealVector translationDir,
        double translationDist,
        double scalingFactor)
    {
        ArgumentNullException.ThrowIfNull(translationDir);

        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        if (translationDir.Count != n)
            throw new ArgumentException($"Direction dimension must be {n}.", nameof(translationDir));

        if (!(scalingFactor > 0.0) || !double.IsFinite(scalingFactor))
            throw new ArgumentException("Scaling factor must be positive and finite.", nameof(scalingFactor));

        if (!double.IsFinite(translationDist))
            throw new ArgumentException("Translation distance must be finite.", nameof(translationDist));

        var needsTranslation = Math.Abs(translationDist) > Tolerances.Geometric;
        var needsScale = Math.Abs(scalingFactor - 1.0) > Tolerances.Geometric;

        var direction = new double[n];
        if (needsTranslation)
        {
            var dirNorm = translationDir.L2Norm();
            if (!(dirNorm > Tolerances.Zero))
                throw new ArgumentException("Translation direction cannot be zero.", nameof(translationDir));

            for (var i = 0; i < n; i++)
                direction[i] = translationDir[i] / dirNorm;
        }

        var colCount = (needsTranslation ? 2 : 0) + (needsScale ? 2 : 0);
        if (colCount == 0)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(dim, 0));

        var normalsMatrix = new DenseMatrix(dim, colCount);
        var span = normalsMatrix.Values;
        var offset = 0;

        if (needsTranslation)
        {
            WriteTranslationReflectionPair(span, offset, dim, direction, translationDist);
            offset += 2 * dim;
        }

        if (needsScale)
            WriteDilationReflectionPair(span, offset, dim, ReadOnlySpan<double>.Empty, scalingFactor);

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Rotation by <paramref name="angle"/> around the circle σ ∩ π (generated by the dual circle). Points of the
    /// circle are fixed.
    /// </summary>
    /// <remarks>
    /// The second sphere of the pencil must be cos(θ/2)·σ̂ + sin(θ/2)·π̂ with σ̂, π̂ unit and metric-orthogonal; the old
    /// code used the unnormalised σ (σ² = ρ²), so the angle was only right for ρ = 1, and its column order reversed the
    /// sense. π is now orthogonalised against σ within the pencil, so any plane that cuts the sphere is accepted.
    /// </remarks>
    public CanonicalSimilitude CircularRotation(
        RealVector sphereEuclideanCenter,
        double sphereSquaredRadius,
        EuclideanSubspace planeBivector,
        double planeOriginDistance,
        LinFloat64PolarAngle angle)
    {
        ArgumentNullException.ThrowIfNull(sphereEuclideanCenter);

        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        if (sphereEuclideanCenter.Count != n)
            throw new ArgumentException($"Center dimension must be {n}.", nameof(sphereEuclideanCenter));

        var sphere = new double[dim];
        WriteIpnsSphereToSpan(sphere, 0, AsReadOnlySpan(sphereEuclideanCenter), sphereSquaredRadius, dim);

        var plane = new double[dim];
        WriteIpnsPlaneToSpan(plane, 0, GetPlaneUnitNormal(planeBivector), planeOriginDistance, dim);

        return CircularRotationCore(sphere, plane, angle);
    }
    
    /// <summary>
    /// Rotation by <paramref name="rotationAngle"/> around the circle of radius <paramref name="radius"/> centred at
    /// <paramref name="centerEuclidean"/>, lying in the hyperplane through the center with normal
    /// <paramref name="rotationPlaneNormal"/> (any non-zero length). Points of the circle are fixed.
    /// </summary>
    public CanonicalSimilitude CircularRotation(
        RealVector centerEuclidean,
        double radius,
        RealVector rotationPlaneNormal,
        LinFloat64PolarAngle rotationAngle)
    {
        ArgumentNullException.ThrowIfNull(centerEuclidean);
        ArgumentNullException.ThrowIfNull(rotationPlaneNormal);

        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        if (centerEuclidean.Count != n || rotationPlaneNormal.Count != n)
            throw new ArgumentException($"Center and normal must have dimension {n}.");

        if (!(Math.Abs(radius) > Tolerances.Zero) || !double.IsFinite(radius))
            throw new ArgumentException("Radius must be non-zero and finite.", nameof(radius));

        var center = AsReadOnlySpan(centerEuclidean);

        var normNorm = rotationPlaneNormal.L2Norm();
        if (!(normNorm > Tolerances.Zero))
            throw new ArgumentException("Plane normal cannot be zero.", nameof(rotationPlaneNormal));

        var unitNormal = new double[n];
        var distance = 0.0;
        for (var i = 0; i < n; i++)
        {
            unitNormal[i] = rotationPlaneNormal[i] / normNorm;
            distance += unitNormal[i] * center[i];
        }

        var sphere = new double[dim];
        WriteIpnsSphereToSpan(sphere, 0, center, radius * radius, dim);

        var plane = new double[dim];
        WriteIpnsPlaneToSpan(plane, 0, unitNormal, distance, dim);

        return CircularRotationCore(sphere, plane, rotationAngle);
    }

    #region General CGA Reflections

    /// <summary>
    /// Creates an improper conformal transformation representing a reflection in a hyperplane
    /// with arbitrary signed distance from the origin.
    /// </summary>
    /// <param name="euclideanNormal">The Euclidean normal vector of the hyperplane.</param>
    /// <param name="originDistance">The signed distance from the origin along the normal direction.</param>
    public CanonicalSimilitude HyperPlaneReflection(RealVector euclideanNormal, double originDistance)
    {
        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        if (euclideanNormal.Count != n)
            throw new ArgumentException($"Normal dimension must be {n}.");

        var normalsMatrix = DenseMatrix.Create(dim, 1, 0d);
        var span = normalsMatrix.Values;

        if (euclideanNormal is DenseVector denseNormal)
        {
            Array.Copy(denseNormal.Values, span, n);
        }
        else
        {
            for (var i = 0; i < n; i++)
                span[i] = euclideanNormal[i];
        }

        // IPNS plane: n + d * e_inf  =>  n + d * e_+ + d * e_-
        span[dim - 2] = originDistance;
        span[dim - 1] = originDistance;

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Creates a proper conformal transformation representing central inversion (point reflection)
    /// through an arbitrary Euclidean point.
    /// </summary>
    /// <remarks>
    /// In nD Euclidean space this is the composition of n reflections in orthogonal hyperplanes
    /// intersecting at the given point.
    /// </remarks>
    public CanonicalSimilitude PointReflection(RealVector euclideanPoint)
    {
        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        if (euclideanPoint.Count != n)
            throw new ArgumentException($"Point dimension must be {n}.");

        var normalsMatrix = DenseMatrix.Create(dim, n, 0d);
        var span = normalsMatrix.Values;

        // Plane i: normal e_i, passing through p  =>  IPNS: e_i + p_i * e_inf
        for (var i = 0; i < n; i++)
        {
            var offset = i * dim;
            span[offset + i] = 1.0;
            span[offset + dim - 2] = euclideanPoint[i];
            span[offset + dim - 1] = euclideanPoint[i];
        }

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    #endregion

    #region Dilation & Translation

    /// <summary>
    /// Creates a CGA Translation versor map that translates <paramref name="fromPoint"/> to <paramref name="toPoint"/>.
    /// </summary>
    public CanonicalSimilitude TranslationFromPoints(RealVector fromPoint, RealVector toPoint)
    {
        var n = MinkowskiSpaceBase.Dimensions - 2;
        if (fromPoint.Count != n || toPoint.Count != n)
            throw new ArgumentException($"Points must have dimension {n}.");

        return Translation(toPoint - fromPoint);
    }

    #endregion

    #region General nD Rotations
    
    /// <summary>
    /// Rotation in the plane spanned by the oriented 2-blade <paramref name="planeBivector"/> (u → v for a positive
    /// angle when the weight is positive). Works in any dimension n ≥ 2.
    /// </summary>
    public CanonicalSimilitude EuclideanRotationFromPlaneAngle(EuclideanSubspace planeBivector, LinFloat64PolarAngle angle)
    {
        ArgumentNullException.ThrowIfNull(planeBivector);

        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        if (planeBivector.SubspaceDimensions != 2)
            throw new ArgumentException("The subspace must be a 2D plane (grade 2).", nameof(planeBivector));

        if (planeBivector.SpaceDimensions != n)
            throw new ArgumentException($"Plane ambient dimension must be {n}.", nameof(planeBivector));

        var orientationSign = Math.Sign(planeBivector.Weight);
        if (orientationSign == 0 || Math.Abs(angle.RadiansValue) < Tolerances.Geometric)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(dim, 0));

        var u = AsReadOnlySpan(planeBivector.BasisVector(0));
        var v = AsReadOnlySpan(planeBivector.BasisVector(1));

        var (cosHalf, sinHalf) = angle.HalfPolarAngle();
        sinHalf *= orientationSign;

        var normalsMatrix = new DenseMatrix(dim, 2);
        WriteRotationReflectionPair(normalsMatrix.Values, 0, dim, u, v, cosHalf, sinHalf, ReadOnlySpan<double>.Empty);

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Rotation by <paramref name="angle"/> in the plane of <paramref name="u"/> and <paramref name="v"/>, taking u
    /// towards v. The pair is always Gram–Schmidt orthonormalised (previously only when off by more than 10⁻³, which
    /// left angle errors of that order).
    /// </summary>
    public CanonicalSimilitude EuclideanRotationFromPlaneAngle(RealVector u, RealVector v, LinFloat64PolarAngle angle)
    {
        ArgumentNullException.ThrowIfNull(u);
        ArgumentNullException.ThrowIfNull(v);

        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        if (u.Count != n || v.Count != n)
            throw new ArgumentException($"Vectors must have dimension {n}.");

        if (Math.Abs(angle.RadiansValue) < Tolerances.Geometric)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(dim, 0));

        var uNorm = u.L2Norm();
        if (!(uNorm > Tolerances.Zero))
            throw new ArgumentException("Vectors must span a 2D plane.", nameof(u));

        var uh = new double[n];
        var vh = new double[n];
        var dot = 0.0;
        for (var i = 0; i < n; i++)
        {
            uh[i] = u[i] / uNorm;
            dot += uh[i] * v[i];
        }

        var vNormSq = 0.0;
        for (var i = 0; i < n; i++)
        {
            vh[i] = v[i] - dot * uh[i];
            vNormSq += vh[i] * vh[i];
        }

        var vNorm = Math.Sqrt(vNormSq);
        if (!(vNorm > Tolerances.Geometric * Math.Max(1.0, v.L2Norm())))
            throw new ArgumentException("Vectors must span a 2D plane.", nameof(v));

        for (var i = 0; i < n; i++)
            vh[i] /= vNorm;

        var (cosHalf, sinHalf) = angle.HalfPolarAngle();

        var normalsMatrix = new DenseMatrix(dim, 2);
        WriteRotationReflectionPair(normalsMatrix.Values, 0, dim, uh, vh, cosHalf, sinHalf, ReadOnlySpan<double>.Empty);

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    #endregion

    #region 2D/3D Specializations

    /// <summary>
    /// Counter-clockwise rotation about the origin in 2D.
    /// </summary>
    public CanonicalSimilitude EuclideanRotation2D(LinFloat64PolarAngle angle)
    {
        var dim = MinkowskiSpaceBase.Dimensions;

        if (dim - 2 != 2)
            throw new InvalidOperationException("This method is only valid for 2D Euclidean spaces.");

        if (Math.Abs(angle.RadiansValue) < Tolerances.Geometric)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(dim, 0));

        var (cosHalf, sinHalf) = angle.HalfPolarAngle();

        var normalsMatrix = new DenseMatrix(dim, 2);
        WriteRotationReflectionPair(normalsMatrix.Values, 0, dim, [1.0, 0.0], [0.0, 1.0], cosHalf, sinHalf, ReadOnlySpan<double>.Empty);

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Counter-clockwise rotation about an arbitrary point in 2D.
    /// </summary>
    public CanonicalSimilitude EuclideanRotationAroundPoint2D(ILinFloat64Vector2D euclideanPoint, LinFloat64PolarAngle angle)
    {
        var dim = MinkowskiSpaceBase.Dimensions;

        if (dim - 2 != 2)
            throw new InvalidOperationException("This method is only valid for 2D Euclidean spaces.");

        if (Math.Abs(angle.RadiansValue) < Tolerances.Geometric)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(dim, 0));

        var (cosHalf, sinHalf) = angle.HalfPolarAngle();
        double pX = euclideanPoint.X;
        double pY = euclideanPoint.Y;

        var normalsMatrix = new DenseMatrix(dim, 2);
        WriteRotationReflectionPair(normalsMatrix.Values, 0, dim, [1.0, 0.0], [0.0, 1.0], cosHalf, sinHalf, [pX, pY]);

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Right-handed rotation about an axis through the origin in 3D.
    /// </summary>
    public CanonicalSimilitude EuclideanRotation3D(ILinFloat64Vector3D axisDirection, LinFloat64PolarAngle angle)
    {
        var dim = MinkowskiSpaceBase.Dimensions;

        if (dim - 2 != 3)
            throw new InvalidOperationException("This method is only valid for 3D Euclidean spaces.");

        if (Math.Abs(angle.RadiansValue) < Tolerances.Geometric)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(dim, 0));

        var (_, u, v) = GetAxisFrame3D(axisDirection);
        var (cosHalf, sinHalf) = angle.HalfPolarAngle();

        var normalsMatrix = new DenseMatrix(dim, 2);
        WriteRotationReflectionPair3D(normalsMatrix.Values, 0, dim, u, v, cosHalf, sinHalf, 0.0, 0.0);

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Right-handed rotation about an arbitrary axis in 3D.
    /// </summary>
    public CanonicalSimilitude EuclideanRotationAroundAxis3D(ILinFloat64Vector3D euclideanPoint, ILinFloat64Vector3D axisDirection, LinFloat64PolarAngle angle)
    {
        var dim = MinkowskiSpaceBase.Dimensions;

        if (dim - 2 != 3)
            throw new InvalidOperationException("This method is only valid for 3D Euclidean spaces.");

        if (Math.Abs(angle.RadiansValue) < Tolerances.Geometric)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(dim, 0));

        var (_, u, v) = GetAxisFrame3D(axisDirection);
        var (cosHalf, sinHalf) = angle.HalfPolarAngle();

        double uDotP = euclideanPoint.VectorDot(u);
        double vDotP = euclideanPoint.VectorDot(v);

        var normalsMatrix = new DenseMatrix(dim, 2);
        WriteRotationReflectionPair3D(normalsMatrix.Values, 0, dim, u, v, cosHalf, sinHalf, uDotP, vDotP);

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Right-handed rotation about an axis through the origin in 3D (same map as <see cref="EuclideanRotation3D"/>).
    /// </summary>
    public CanonicalSimilitude EuclideanRotationFromAxisAngle3D(ILinFloat64Vector3D axis, LinFloat64PolarAngle angle)
        => EuclideanRotation3D(axis, angle);

    /// <summary>
    /// Screw motion in 3D: right-handed rotation about the axis plus translation by
    /// <paramref name="translationDistance"/> along the axis direction. (The old translation pair moved by −distance.)
    /// </summary>
    public CanonicalSimilitude ScrewMotion3D(ILinFloat64Vector3D euclideanAxisPoint, ILinFloat64Vector3D axisDirection, LinFloat64PolarAngle rotationAngle, double translationDistance)
    {
        var dim = MinkowskiSpaceBase.Dimensions;

        if (dim - 2 != 3)
            throw new InvalidOperationException("Screw motion is only valid for 3D Euclidean spaces.");

        var needsRotation = Math.Abs(rotationAngle.RadiansValue) > Tolerances.Geometric;
        var needsTranslation = Math.Abs(translationDistance) > Tolerances.Geometric;

        if (!needsRotation && !needsTranslation)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(dim, 0));

        var (d, u, v) = GetAxisFrame3D(axisDirection);

        var colCount = (needsRotation ? 2 : 0) + (needsTranslation ? 2 : 0);
        var normalsMatrix = new DenseMatrix(dim, colCount);
        var span = normalsMatrix.Values;
        var offset = 0;

        // Rotation about the axis and translation along it commute, so the order of the two pairs is immaterial.
        if (needsRotation)
        {
            var (cosHalf, sinHalf) = rotationAngle.HalfPolarAngle();
            double uDotP = euclideanAxisPoint.VectorDot(u);
            double vDotP = euclideanAxisPoint.VectorDot(v);

            WriteRotationReflectionPair3D(span, offset, dim, u, v, cosHalf, sinHalf, uDotP, vDotP);
            offset += 2 * dim;
        }

        if (needsTranslation)
            WriteTranslationReflectionPair(span, offset, dim, [d[0], d[1], d[2]], translationDistance);

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }
    
    /// <summary>
    /// Creates a CGA Motor (rigid body transformation) from a 3D dual quaternion.
    /// The real part encodes rotation; the dual part encodes translation.
    /// </summary>
    /// <remarks>
    /// For a dual quaternion q = r + ε·d representing a rigid motion,
    /// the translation vector is t = 2·d·r̃ where r̃ is the quaternion conjugate of r.
    /// </remarks>
    public CanonicalSimilitude MotorFromDualQuaternion3D(in LinFloat64DualQuaternion dualQuaternion)
    {
        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        if (n != 3)
            throw new InvalidOperationException("This method is only valid for 3D Euclidean spaces.");

        // GetRotation() automatically normalizes the real part of the dual quaternion
        var r = dualQuaternion.GetRotation();

        // GetTranslation() natively extracts t = 2 * d * conjugate(r)
        var t = dualQuaternion.GetTranslation();

        var translation = 
            RealVector.Build.DenseOfArray([t.X, t.Y, t.Z]);

        // Map the components from LinFloat64Quaternion (Scalar = w, ScalarI = x, ScalarJ = y, ScalarK = z)
        var rotation = 
            EuclideanRotationFromQuaternion3D(r);

        // Motor = Translation ∘ Rotation  (rotation applied first, then translation)
        return Translation(translation).Compose(rotation);
    }

    #endregion

    #region PGA (CGA_0 Subalgebra) Versors

    public CanonicalSimilitude PGaTranslation(RealVector pgaTranslationVector)
        => Translation(pgaTranslationVector);

    public CanonicalSimilitude PGaHyperPlaneReflection(RealVector euclideanNormal, double originDistance)
        => HyperPlaneReflection(euclideanNormal, originDistance);

    public CanonicalSimilitude PGaEuclideanRotationAroundPoint2D(ILinFloat64Vector2D euclideanPoint, LinFloat64PolarAngle angle)
        => EuclideanRotationAroundPoint2D(euclideanPoint, angle);

    public CanonicalSimilitude PGaEuclideanRotationAroundAxis3D(ILinFloat64Vector3D euclideanPoint, ILinFloat64Vector3D axisDirection, LinFloat64PolarAngle angle)
        => EuclideanRotationAroundAxis3D(euclideanPoint, axisDirection, angle);

    public CanonicalSimilitude PGaScrewMotion3D(ILinFloat64Vector3D euclideanAxisPoint, ILinFloat64Vector3D axisDirection, LinFloat64PolarAngle rotationAngle, double translationDistance)
        => ScrewMotion3D(euclideanAxisPoint, axisDirection, rotationAngle, translationDistance);

    /// <summary>
    /// Base helper to map a Euclidean rotation matrix directly into a pure PGA rotation versor.
    /// Safely restricts e0 (and e_inf) invariance mappings.
    /// </summary>
    public CanonicalSimilitude PGaEuclideanRotation(RealMatrix euclideanRotation)
    {
        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        if (euclideanRotation.RowCount != n || euclideanRotation.ColumnCount != n)
            throw new ArgumentException("Rotation matrix must match Euclidean dimensions.");

        var matrix = new DenseMatrix(dim, dim);

        // Embed Euclidean rotation
        matrix.SetSubMatrix(0, 0, euclideanRotation);

        matrix[n, n] = 1.0;
        matrix[n + 1, n + 1] = 1.0;

        return MinkowskiSpaceBase.SimilitudeFromIsometryMatrix(matrix, 1.0);
    }

    /// <summary>
    /// Creates a PGA Motor (rigid body transformation) from a 3D dual quaternion.
    /// </summary>
    public CanonicalSimilitude PGaMotorFromDualQuaternion3D(in LinFloat64DualQuaternion dualQuaternion)
    {
        var r = dualQuaternion.GetRotation();
        var t = dualQuaternion.GetTranslation();
        
        var translation = t.ToMathNetVector();
        var rotation = PGaEuclideanRotationFromQuaternion3D(r);
        
        // Note: Translation Compose Rotation applies rotation first, then translation.
        return PGaTranslation(translation).Compose(rotation);
    }

    public CanonicalSimilitude PGaPointReflection(RealVector euclideanPoint)
        => PointReflection(euclideanPoint);

    /// <summary>
    /// Half-turn about a line in 3D: reflections in two orthogonal planes that contain the line.
    /// </summary>
    public CanonicalSimilitude PGaLineReflection3D(ILinFloat64Vector3D pointOnLine, ILinFloat64Vector3D lineDirection)
    {
        var dim = MinkowskiSpaceBase.Dimensions;

        if (dim - 2 != 3)
            throw new InvalidOperationException("Line reflection is only valid for 3D Euclidean spaces.");

        var (_, u, v) = GetAxisFrame3D(lineDirection);
        double uDotP = pointOnLine.VectorDot(u);
        double vDotP = pointOnLine.VectorDot(v);

        // A rotation by π: cos(π/2) = 0, sin(π/2) = 1, written exactly.
        var normalsMatrix = new DenseMatrix(dim, 2);
        WriteRotationReflectionPair3D(normalsMatrix.Values, 0, dim, u, v, 0.0, 1.0, uDotP, vDotP);

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Glide reflection: reflection in the plane n·x = δ combined with a translation parallel to it.
    /// </summary>
    public CanonicalSimilitude PGaGlideReflection(RealVector euclideanNormal, double originDistance, RealVector translationVector)
    {
        ArgumentNullException.ThrowIfNull(euclideanNormal);
        ArgumentNullException.ThrowIfNull(translationVector);

        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        if (euclideanNormal.Count != n || translationVector.Count != n)
            throw new ArgumentException($"Vectors must have dimension {n}.");

        var nNorm = euclideanNormal.L2Norm();
        if (!(nNorm > Tolerances.Zero))
            throw new ArgumentException("Plane normal cannot be zero.", nameof(euclideanNormal));

        var tNorm = translationVector.L2Norm();
        if (tNorm <= Tolerances.Geometric)
            return HyperPlaneReflection(euclideanNormal, originDistance);

        // Relative orthogonality test (the old test was absolute and scale dependent).
        if (Math.Abs(euclideanNormal.DotProduct(translationVector)) > Tolerances.Geometric * nNorm * tNorm)
            throw new ArgumentException("Translation vector must be orthogonal to the plane normal for a glide reflection.", nameof(translationVector));

        var normalsMatrix = new DenseMatrix(dim, 3);
        var span = normalsMatrix.Values;

        // Plane n + δ·e_∞; it commutes with the parallel translation.
        for (var i = 0; i < n; i++)
            span[i] = euclideanNormal[i];
        span[dim - 2] = originDistance;
        span[dim - 1] = originDistance;

        var direction = new double[n];
        for (var i = 0; i < n; i++)
            direction[i] = translationVector[i] / tNorm;

        WriteTranslationReflectionPair(span, dim, dim, direction, tNorm);

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Motor that maps the oriented plane A (n_A·x = d_A) onto the oriented plane B (n_B·x = d_B). Normals need not be
    /// unit. Generic case: reflect in A, then in the bisector of A and B. Antiparallel case: half-turn about a line in
    /// the mid-plane.
    /// </summary>
    /// <remarks>
    /// Fixes: the reflections were applied in the wrong order (bisector first), which mapped A to R_A(B) instead of B;
    /// normals were not normalised although the bisector formula assumes unit normals; and the antiparallel fallback
    /// reflected in A instead of the mid-plane.
    /// </remarks>
    public CanonicalSimilitude PGaMotorToAlignPlanes(RealVector normalA, double distA, RealVector normalB, double distB)
    {
        ArgumentNullException.ThrowIfNull(normalA);
        ArgumentNullException.ThrowIfNull(normalB);

        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        if (normalA.Count != n || normalB.Count != n)
            throw new ArgumentException($"Normals must have dimension {n}.");

        var normA = normalA.L2Norm();
        var normB = normalB.L2Norm();
        if (!(normA > Tolerances.Zero) || !(normB > Tolerances.Zero))
            throw new ArgumentException("Plane normals cannot be zero.");

        var nA = new double[n];
        var nB = new double[n];
        var bis = new double[n];
        var bisNormSq = 0.0;
        for (var i = 0; i < n; i++)
        {
            nA[i] = normalA[i] / normA;
            nB[i] = normalB[i] / normB;
            bis[i] = nA[i] + nB[i];
            bisNormSq += bis[i] * bis[i];
        }

        var deltaA = distA / normA;
        var deltaB = distB / normB;
        var bisNorm = Math.Sqrt(bisNormSq);

        var normalsMatrix = new DenseMatrix(dim, 2);
        var span = normalsMatrix.Values;

        if (bisNorm > Tolerances.Geometric)
        {
            // Column 1 (applied first): plane A.  Column 0: bisector (n̂_A + n̂_B)·x = δ_A + δ_B, normalised.
            for (var i = 0; i < n; i++)
                bis[i] /= bisNorm;

            WriteIpnsPlaneToSpan(span, 0, bis, (deltaA + deltaB) / bisNorm, dim);
            WriteIpnsPlaneToSpan(span, dim, nA, deltaA, dim);

            return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
        }

        // Antiparallel: B is n̂_A·x = −δ_B. The mid-plane is n̂_A·x = (δ_A − δ_B)/2.
        var midDistance = 0.5 * (deltaA - deltaB);

        if (n == 1)
        {
            // No room for a half-turn: translate A onto B (as sets).
            WriteIpnsPlaneToSpan(span, 0, nA, midDistance, dim);
            WriteIpnsPlaneToSpan(span, dim, nA, deltaA, dim);

            return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
        }

        // Plane through the origin orthogonal to n̂_A; with the mid-plane it gives a half-turn that maps n̂_A to −n̂_A.
        var tangent = new double[n];
        var maxIndex = 0;
        for (var i = 1; i < n; i++)
            if (Math.Abs(nA[i]) > Math.Abs(nA[maxIndex]))
                maxIndex = i;

        tangent[(maxIndex + 1) % n] = 1.0;
        var proj = nA[(maxIndex + 1) % n];
        var tNormSq = 0.0;
        for (var i = 0; i < n; i++)
        {
            tangent[i] -= proj * nA[i];
            tNormSq += tangent[i] * tangent[i];
        }

        var tNorm = Math.Sqrt(tNormSq);
        for (var i = 0; i < n; i++)
            tangent[i] /= tNorm;

        WriteIpnsPlaneToSpan(span, 0, nA, midDistance, dim);
        WriteIpnsPlaneToSpan(span, dim, tangent, 0.0, dim);

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Creates a PGA Rotation versor map from a 3D axis-angle specification.
    /// The rotation axis passes through the origin.
    /// </summary>
    public CanonicalSimilitude PGaEuclideanRotationFromAxisAngle3D(ILinFloat64Vector3D axis, LinFloat64PolarAngle angle)
    {
        // Rotation around the origin is identical in PGA and CGA.
        return EuclideanRotationFromAxisAngle3D(axis, angle);
    }

    public CanonicalSimilitude PGaRigidBodyMotion(
        RealVector euclideanTranslationVector,
        EuclideanSubspace rotationPlaneBivector,
        double rotationPlaneOriginDistance,
        LinFloat64PolarAngle rotationAngle)
        => ScaledRigidBodyMotion(1.0, euclideanTranslationVector, rotationPlaneBivector, rotationPlaneOriginDistance, rotationAngle);

    /// <summary>
    /// Creates a PGA Translation versor map that translates <paramref name="fromPoint"/> to <paramref name="toPoint"/>.
    /// </summary>
    public CanonicalSimilitude PGaTranslationFromPoints(RealVector fromPoint, RealVector toPoint)
    {
        var n = MinkowskiSpaceBase.Dimensions - 2;
        if (fromPoint.Count != n || toPoint.Count != n)
            throw new ArgumentException($"Points must have dimension {n}.");

        return PGaTranslation(toPoint - fromPoint);
    }

    /// <summary>
    /// Creates a PGA Rotation versor map for a rotation in the specified 2D Euclidean plane by the given angle.
    /// </summary>
    public CanonicalSimilitude PGaEuclideanRotationFromPlaneAngle(EuclideanSubspace planeBivector, LinFloat64PolarAngle angle)
    {
        return EuclideanRotationFromPlaneAngle(planeBivector, angle);
    }

    /// <summary>
    /// Creates a PGA Rotation versor map for a rotation in the plane spanned by two orthonormal
    /// Euclidean vectors <paramref name="u"/> and <paramref name="v"/> by the specified angle.
    /// </summary>
    public CanonicalSimilitude PGaEuclideanRotationFromPlaneAngle(RealVector u, RealVector v, LinFloat64PolarAngle angle)
    {
        return EuclideanRotationFromPlaneAngle(u, v, angle);
    }

    /// <summary>
    /// Creates a PGA Rotation versor map for a rotation around the origin in 2D.
    /// </summary>
    public CanonicalSimilitude PGaEuclideanRotation2D(LinFloat64PolarAngle angle)
    {
        return EuclideanRotation2D(angle);
    }

    /// <summary>
    /// Creates a PGA Rotation versor map for a rotation around an arbitrary axis through the origin in 3D.
    /// </summary>
    public CanonicalSimilitude PGaEuclideanRotation3D(ILinFloat64Vector3D axisDirection, LinFloat64PolarAngle angle)
    {
        return EuclideanRotation3D(axisDirection, angle);
    }

    /// <summary>
    /// Creates an improper PGA transformation representing a reflection in a hyperplane passing through the origin.
    /// </summary>
    public CanonicalSimilitude PGaOriginHyperPlaneReflection(RealVector euclideanNormal)
    {
        return OriginHyperPlaneReflection(euclideanNormal);
    }
    #endregion    
    
    
    /// <summary>
    /// Writes an IPNS Sphere directly into a specific column offset of a 1D matrix backing array.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WriteIpnsSphereToSpan(double[] span, int offset, RealVector center, double radiusSquared, int dim)
    {
        var nEuclid = dim - 2;
        var pSq = 0.0;

        for (var i = 0; i < nEuclid; i++)
        {
            var val = center[i];
            span[offset + i] = val;
            pSq += val * val;
        }
        span[offset + dim - 2] = 0.5 * (pSq - 1.0) - 0.5 * radiusSquared;
        span[offset + dim - 1] = 0.5 * (pSq + 1.0) - 0.5 * radiusSquared;
    }

    /// <summary>
    /// Writes an IPNS Sphere directly into a specific column offset of a 1D matrix backing array.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WriteIpnsSphereToSpan(double[] span, int offset, ReadOnlySpan<double> center, double radiusSquared, int dim)
    {
        var centerSqNorm = 0d;
        for (var i = 0; i < center.Length; i++)
        {
            var c = center[i];
            span[offset + i] = c;
            centerSqNorm += c * c;
        }

        // Convert to the diagonal e+, e- basis
        var eInfComp = 0.5 * (centerSqNorm - radiusSquared);
        span[offset + dim - 2] = eInfComp - 0.5; // e_+
        span[offset + dim - 1] = eInfComp + 0.5; // e_-
    }

    /// <summary>
    /// Writes an IPNS Plane directly into a specific column offset.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WriteIpnsPlaneToSpan(double[] span, int offset, ReadOnlySpan<double> normal, double distance, int dim)
    {
        for (var i = 0; i < normal.Length; i++)
            span[offset + i] = normal[i];

        span[offset + dim - 2] = distance; // e_+
        span[offset + dim - 1] = distance; // e_-
    }

    /// <summary>
    /// Writes two reflections whose product rotates by θ (from u towards v) about the (n−2)-flat through
    /// <paramref name="pivot"/> (empty = origin). Column <paramref name="offset"/> holds m = cos(θ/2)u + sin(θ/2)v and
    /// column offset + dim holds u, so u is applied first.
    /// </summary>
    private static void WriteRotationReflectionPair(
        double[] span, int offset, int dim,
        ReadOnlySpan<double> u, ReadOnlySpan<double> v,
        double cosHalf, double sinHalf,
        ReadOnlySpan<double> pivot)
    {
        var n = u.Length;
        var hasPivot = !pivot.IsEmpty;
        var mDot = 0.0;
        var uDot = 0.0;

        for (var i = 0; i < n; i++)
        {
            var ui = u[i];
            var mi = cosHalf * ui + sinHalf * v[i];

            span[offset + i] = mi;
            span[offset + dim + i] = ui;

            if (hasPivot)
            {
                mDot += mi * pivot[i];
                uDot += ui * pivot[i];
            }
        }

        // Plane through the pivot: n + (n·p)·e_∞
        span[offset + dim - 2] = mDot;
        span[offset + dim - 1] = mDot;
        span[offset + dim + dim - 2] = uDot;
        span[offset + dim + dim - 1] = uDot;
    }

    /// <summary>
    /// 3D variant of <see cref="WriteRotationReflectionPair"/> with precomputed u·p and v·p.
    /// </summary>
    private static void WriteRotationReflectionPair3D(
        double[] span, int offset, int dim,
        LinFloat64Vector3D u, LinFloat64Vector3D v,
        double cosHalf, double sinHalf,
        double uDotPivot, double vDotPivot)
    {
        for (var i = 0; i < 3; i++)
        {
            double ui = u[i];
            double vi = v[i];

            span[offset + i] = cosHalf * ui + sinHalf * vi;
            span[offset + dim + i] = ui;
        }

        var mDot = cosHalf * uDotPivot + sinHalf * vDotPivot;

        span[offset + dim - 2] = mDot;
        span[offset + dim - 1] = mDot;
        span[offset + dim + dim - 2] = uDotPivot;
        span[offset + dim + dim - 1] = uDotPivot;
    }

    /// <summary>
    /// Writes two parallel plane reflections whose product translates by distance·d̂ (d̂ unit). The column at
    /// offset is d̂·x = 0; the column at offset + dim is d̂·x = −distance/2 and is applied first (same as Translation).
    /// </summary>
    private static void WriteTranslationReflectionPair(double[] span, int offset, int dim, ReadOnlySpan<double> unitDirection, double distance)
    {
        var n = unitDirection.Length;
        for (var i = 0; i < n; i++)
        {
            span[offset + i] = unitDirection[i];
            span[offset + dim + i] = unitDirection[i];
        }

        span[offset + dim - 2] = 0.0;
        span[offset + dim - 1] = 0.0;
        span[offset + dim + dim - 2] = -0.5 * distance;
        span[offset + dim + dim - 1] = -0.5 * distance;
    }

    /// <summary>
    /// Writes two concentric sphere reflections whose product dilates by <paramref name="scale"/> about
    /// <paramref name="center"/> (empty = origin): radius² = scale at offset, radius² = 1 at offset + dim (applied first).
    /// </summary>
    private static void WriteDilationReflectionPair(double[] span, int offset, int dim, ReadOnlySpan<double> center, double scale)
    {
        WriteIpnsSphereToSpan(span, offset, center, scale, dim);
        WriteIpnsSphereToSpan(span, offset + dim, center, 1.0, dim);
    }

    /// <summary>
    /// Shared core of both CircularRotation overloads. σ is scaled to σ̂² = 1, π is orthogonalised against σ̂
    /// inside the pencil and normalised, and the second reflection is cos(θ/2)σ̂ + sin(θ/2)π̂.
    /// </summary>
    private CanonicalSimilitude CircularRotationCore(double[] sphere, double[] plane, LinFloat64PolarAngle angle)
    {
        var dim = MinkowskiSpaceBase.Dimensions;

        var sphereSq = MinkowskiInner(sphere, sphere, dim);
        if (!(sphereSq > Tolerances.Zero))
            throw new ArgumentException("Circular rotation requires a real sphere (positive squared radius).");

        var invSphere = 1.0 / Math.Sqrt(sphereSq);
        for (var i = 0; i < dim; i++)
            sphere[i] *= invSphere;

        var overlap = MinkowskiInner(plane, sphere, dim);
        for (var i = 0; i < dim; i++)
            plane[i] -= overlap * sphere[i];

        // With a unit plane normal, π'² = 1 − ((n̂·c − δ)/ρ)²; it is positive exactly when the plane cuts the sphere.
        var planeSq = MinkowskiInner(plane, plane, dim);
        if (!(planeSq > Tolerances.Geometric))
            throw new ArgumentException("The plane does not intersect the sphere in a real circle.");

        var invPlane = 1.0 / Math.Sqrt(planeSq);
        for (var i = 0; i < dim; i++)
            plane[i] *= invPlane;

        if (Math.Abs(angle.RadiansValue) < Tolerances.Geometric)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(dim, 0));

        var (cosHalf, sinHalf) = angle.HalfPolarAngle();

        var normalsMatrix = new DenseMatrix(dim, 2);
        var span = normalsMatrix.Values;
        for (var i = 0; i < dim; i++)
        {
            span[i] = cosHalf * sphere[i] + sinHalf * plane[i];
            span[dim + i] = sphere[i];
        }

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>⟨x, y⟩ in the CGA metric diag(1, …, 1, +1, −1).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double MinkowskiInner(double[] x, double[] y, int dim)
    {
        var sum = 0.0;
        for (var i = 0; i < dim - 1; i++)
            sum += x[i] * y[i];

        return sum - x[dim - 1] * y[dim - 1];
    }

    /// <summary>
    /// Robust orthonormal frame (d, u, v = d × u) for a 3D axis; d is the unit axis direction.
    /// </summary>
    private (LinFloat64Vector3D D, LinFloat64Vector3D U, LinFloat64Vector3D V) GetAxisFrame3D(ILinFloat64Vector3D axisDirection)
    {
        double axisNorm = axisDirection.L2Norm();
        if (!(axisNorm > Tolerances.Zero))
            throw new ArgumentException("Axis direction cannot be zero.", nameof(axisDirection));

        var d = axisDirection.VectorDivide(axisNorm);

        // u ⟂ d, built by zeroing the smallest component of d.
        LinFloat64Vector3D u;
        if (Math.Abs(d[0]) < Math.Abs(d[1]))
        {
            u = Math.Abs(d[0]) < Math.Abs(d[2])
                ? LinFloat64Vector3D.Create(0.0, -d[2], d[1])
                : LinFloat64Vector3D.Create(-d[1], d[0], 0.0);
        }
        else
        {
            u = Math.Abs(d[1]) < Math.Abs(d[2])
                ? LinFloat64Vector3D.Create(d[2], 0.0, -d[0])
                : LinFloat64Vector3D.Create(-d[1], d[0], 0.0);
        }
        u /= u.L2Norm();

        var v = LinFloat64Vector3D.Create(
            d[1] * u[2] - d[2] * u[1],
            d[2] * u[0] - d[0] * u[2],
            d[0] * u[1] - d[1] * u[0]
        );

        return (d, u, v);
    }

    /// <summary>Read-only view of a vector's values (no copy for dense vectors).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ReadOnlySpan<double> AsReadOnlySpan(RealVector vector)
        => vector is DenseVector dense ? dense.Values.AsSpan(0, dense.Count) : vector.ToArray();

    
    // =====================================================================
    // CGA BLADE CLASSIFICATION
    // =====================================================================

    /// <summary>
    /// X² = 0 test for tangents. Uses the library's own scale-invariant nullity test (numerical rank of the metric
    /// Gram matrix QᵀMQ, whose entries are bounded by 1), instead of comparing the weighted X² with an absolute tolerance.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsNullBlade(CanonicalSubspace cgaBlade)
        => cgaBlade.IsNull();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirection(CanonicalSubspace cgaBlade)
    {
        return IsEiWedgeZero(cgaBlade) && 
               IsEiContractionZero(cgaBlade);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsFlat(CanonicalSubspace cgaBlade)
    {
        return IsEiWedgeZero(cgaBlade) ^ 
               IsEiContractionZero(cgaBlade);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsTangent(CanonicalSubspace cgaBlade)
    {
        return !IsEiWedgeZero(cgaBlade) &&
               !IsEiContractionZero(cgaBlade) &&
               IsNullBlade(cgaBlade);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsPointOrHyperSphere(CanonicalSubspace cgaBlade)
    {
        var k = cgaBlade.SubspaceDimensions;

        return (k == 1 && !IsEiContractionZero(cgaBlade)) || 
               (k == MinkowskiSpaceBase.Dimensions - 1 && !IsEiWedgeZero(cgaBlade));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsRound(CanonicalSubspace cgaBlade)
    {
        return !IsEiWedgeZero(cgaBlade) &&
               !IsEiContractionZero(cgaBlade) &&
               !IsNullBlade(cgaBlade);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsRoundOrTangent(CanonicalSubspace cgaBlade)
    {
        return !IsEiWedgeZero(cgaBlade) &&
               !IsEiContractionZero(cgaBlade);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsOpnsDirection(CanonicalSubspace cgaBlade)
    {
        return IsEiWedgeZero(cgaBlade) && 
               IsEiContractionZero(cgaBlade);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsOpnsHyperPlane(CanonicalSubspace cgaBlade)
    {
        return cgaBlade.SubspaceDimensions == MinkowskiSpaceBase.Dimensions - 1 && 
               IsEiWedgeZero(cgaBlade) && 
               !IsEiContractionZero(cgaBlade);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsOpnsFlat(CanonicalSubspace cgaBlade)
    {
        return IsEiWedgeZero(cgaBlade) && 
               !IsEiContractionZero(cgaBlade);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsOpnsTangent(CanonicalSubspace cgaBlade)
        => IsTangent(cgaBlade);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsOpnsHyperSphere(CanonicalSubspace cgaBlade)
    {
        return cgaBlade.SubspaceDimensions == MinkowskiSpaceBase.Dimensions - 1 &&
               IsRound(cgaBlade);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsOpnsPointOrHyperSphere(CanonicalSubspace cgaBlade)
    {
        return cgaBlade.SubspaceDimensions == MinkowskiSpaceBase.Dimensions - 1 && 
               !IsEiWedgeZero(cgaBlade) && 
               !IsEiContractionZero(cgaBlade);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsOpnsRound(CanonicalSubspace cgaBlade)
        => IsRound(cgaBlade);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsOpnsRoundOrTangent(CanonicalSubspace cgaBlade)
    {
        return !IsEiWedgeZero(cgaBlade) &&
               !IsEiContractionZero(cgaBlade);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsIpnsDirection(CanonicalSubspace cgaBlade)
    {
        return IsEiWedgeZero(cgaBlade) && 
               IsEiContractionZero(cgaBlade);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsIpnsHyperPlane(CanonicalSubspace cgaBlade)
    {
        return cgaBlade.SubspaceDimensions == 1 && 
               IsEiContractionZero(cgaBlade) && 
               !IsEiWedgeZero(cgaBlade);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsIpnsFlat(CanonicalSubspace cgaBlade)
    {
        return IsEiContractionZero(cgaBlade) && 
               !IsEiWedgeZero(cgaBlade);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsIpnsTangent(CanonicalSubspace cgaBlade)
        => IsTangent(cgaBlade);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsIpnsHyperSphere(CanonicalSubspace cgaBlade)
    {
        return cgaBlade.SubspaceDimensions == 1 &&
               IsRound(cgaBlade);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsIpnsPointOrHyperSphere(CanonicalSubspace cgaBlade)
    {
        return cgaBlade.SubspaceDimensions == 1 &&
               !IsEiWedgeZero(cgaBlade) &&
               !IsEiContractionZero(cgaBlade);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsIpnsRound(CanonicalSubspace cgaBlade)
        => IsRound(cgaBlade);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsIpnsRoundOrTangent(CanonicalSubspace cgaBlade)
    {
        return !IsEiWedgeZero(cgaBlade) &&
               !IsEiContractionZero(cgaBlade);
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaBladeKind GetOpnsBladeKind(CanonicalSubspace cgaBlade)
    {
        var infinityWedgeZero = IsEiWedgeZero(cgaBlade);
        var infinityContrZero = IsEiContractionZero(cgaBlade);

        if (infinityWedgeZero && infinityContrZero)
            return CGaBladeKind.Direction;

        if (infinityWedgeZero)
            return CGaBladeKind.Flat;

        if (infinityContrZero)
            throw new InvalidOperationException("Unknown OPNS blade kind: ∞⌋X = 0 but ∞∧X ≠ 0 (this is an IPNS flat).");

        return IsNullBlade(cgaBlade)
            ? CGaBladeKind.Tangent
            : CGaBladeKind.Round;
    }

    public CGaBladeKind GetIpnsBladeKind(CanonicalSubspace cgaBlade)
    {
        var infinityWedgeZero = IsEiWedgeZero(cgaBlade);
        var infinityContrZero = IsEiContractionZero(cgaBlade);

        if (infinityWedgeZero && infinityContrZero)
            return CGaBladeKind.Direction;

        if (infinityContrZero)
            return CGaBladeKind.Flat;

        if (infinityWedgeZero)
            throw new InvalidOperationException("Unknown IPNS blade kind: ∞∧X = 0 but ∞⌋X ≠ 0 (this is an OPNS flat).");

        return IsNullBlade(cgaBlade)
            ? CGaBladeKind.Tangent
            : CGaBladeKind.Round;
    }

    public CGaBladeKind GetBladeKind(CanonicalSubspace cgaBlade)
    {
        var infinityWedgeZero = IsEiWedgeZero(cgaBlade);
        var infinityContrZero = IsEiContractionZero(cgaBlade);

        if (infinityWedgeZero && infinityContrZero)
            return CGaBladeKind.Direction;

        if (infinityWedgeZero ^ infinityContrZero)
            return CGaBladeKind.Flat;

        return IsNullBlade(cgaBlade)
            ? CGaBladeKind.Tangent
            : CGaBladeKind.Round;
    }

    // =====================================================================
    // Is Same Blade
    // =====================================================================

    public bool IsSameOpnsDirection(CanonicalSubspace cgaBlade1, CanonicalSubspace cgaBlade2, bool normalizeAttitudes = false, double tolerance = Float64Utils.DefaultTolerance)
    {
        var components1 = DecodeOpnsDirection(cgaBlade1);
        var components2 = DecodeOpnsDirection(cgaBlade2);

        return components1.IsSameAs(components2, normalizeAttitudes, tolerance);
    }

    public bool IsSameOpnsFlat(CanonicalSubspace cgaBlade1, CanonicalSubspace cgaBlade2, bool normalizeAttitudes = false, double tolerance = Float64Utils.DefaultTolerance)
    {
        var components1 = DecodeOpnsFlat(cgaBlade1);
        var components2 = DecodeOpnsFlat(cgaBlade2);

        return components1.IsSameAs(components2, normalizeAttitudes, tolerance);
    }

    public bool IsSameOpnsTangent(CanonicalSubspace cgaBlade1, CanonicalSubspace cgaBlade2, bool normalizeAttitudes = false, double tolerance = Float64Utils.DefaultTolerance)
    {
        var components1 = DecodeOpnsTangent(cgaBlade1);
        var components2 = DecodeOpnsTangent(cgaBlade2);

        return components1.IsSameAs(components2, normalizeAttitudes, tolerance);
    }

    public bool IsSameOpnsRound(CanonicalSubspace cgaBlade1, CanonicalSubspace cgaBlade2, bool normalizeAttitudes = false, double tolerance = Float64Utils.DefaultTolerance)
    {
        var components1 = DecodeOpnsRound(cgaBlade1);
        var components2 = DecodeOpnsRound(cgaBlade2);

        return components1.IsSameAs(components2, normalizeAttitudes, tolerance);
    }

    public bool IsSameOpnsBlade(CanonicalSubspace cgaBlade1, CanonicalSubspace cgaBlade2, bool normalizeAttitudes = false, double tolerance = Float64Utils.DefaultTolerance)
    {
        var components1 = DecodeOpnsBlade(cgaBlade1);
        var components2 = DecodeOpnsBlade(cgaBlade2);

        return components1.IsSameAs(components2, normalizeAttitudes, tolerance);
    }


    public bool IsSameIpnsDirection(CanonicalSubspace cgaBlade1, CanonicalSubspace cgaBlade2, bool normalizeAttitudes = false, double tolerance = Float64Utils.DefaultTolerance)
    {
        var components1 = DecodeIpnsDirection(cgaBlade1);
        var components2 = DecodeIpnsDirection(cgaBlade2);

        return components1.IsSameAs(components2, normalizeAttitudes, tolerance);
    }

    public bool IsSameIpnsFlat(CanonicalSubspace cgaBlade1, CanonicalSubspace cgaBlade2, bool normalizeAttitudes = false, double tolerance = Float64Utils.DefaultTolerance)
    {
        var components1 = DecodeIpnsFlat(cgaBlade1);
        var components2 = DecodeIpnsFlat(cgaBlade2);

        return components1.IsSameAs(components2, normalizeAttitudes, tolerance);
    }

    public bool IsSameIpnsTangent(CanonicalSubspace cgaBlade1, CanonicalSubspace cgaBlade2, bool normalizeAttitudes = false, double tolerance = Float64Utils.DefaultTolerance)
    {
        var components1 = DecodeIpnsTangent(cgaBlade1);
        var components2 = DecodeIpnsTangent(cgaBlade2);

        return components1.IsSameAs(components2, normalizeAttitudes, tolerance);
    }

    public bool IsSameIpnsRound(CanonicalSubspace cgaBlade1, CanonicalSubspace cgaBlade2, bool normalizeAttitudes = false, double tolerance = Float64Utils.DefaultTolerance)
    {
        var components1 = DecodeIpnsRound(cgaBlade1);
        var components2 = DecodeIpnsRound(cgaBlade2);

        return components1.IsSameAs(components2, normalizeAttitudes, tolerance);
    }

    public bool IsSameIpnsBlade(CanonicalSubspace cgaBlade1, CanonicalSubspace cgaBlade2, bool normalizeAttitudes = false, double tolerance = Float64Utils.DefaultTolerance)
    {
        var components1 = DecodeIpnsBlade(cgaBlade1);
        var components2 = DecodeIpnsBlade(cgaBlade2);

        return components1.IsSameAs(components2, normalizeAttitudes, tolerance);
    }

    // =====================================================================
    // BLADES (OPNS/IPNS)
    // =====================================================================

    public CanonicalCGaBladeComponents DecodeOpnsDirection(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsDirection(cgaBlade));
        
        var cgaAttitude = cgaBlade.VectorLeftContraction(_cgaEoNegVector);
        var vgaAttitude = GetCGaEuclideanPart(cgaAttitude);

        var k = vgaAttitude.SubspaceDimensions;
        if (k.IsOdd()) vgaAttitude.NegateWeightInPlace();

        return CanonicalCGaBladeComponents.DirectionFromAttitude(
            this, vgaAttitude
        );
    }

    public CanonicalCGaBladeComponents DecodeVGaDirection(CanonicalSubspace cgaBlade)
    {
        var vgaAttitude = GetCGaEuclideanPart(cgaBlade);
        
        return CanonicalCGaBladeComponents.DirectionFromAttitude(
            this, vgaAttitude
        );
    }

    public CanonicalCGaBladeComponents DecodeOpnsHyperPlane(CanonicalSubspace cgaBlade, RealVector? probePoint = null)
    {
        Debug.Assert(IsOpnsHyperPlane(cgaBlade));

        return DecodeIpnsHyperPlane(cgaBlade.GaDual(), probePoint);
    }

    public CanonicalCGaBladeComponents DecodeOpnsFlat(CanonicalSubspace cgaBlade, RealVector? probePoint = null)
    {
        Debug.Assert(IsOpnsFlat(cgaBlade));

        var cgaAttitude = cgaBlade.VectorLeftContraction(_cgaEiNegVector).VectorLeftContraction(_cgaEoNegVector); // Extracts E
        var vgaAttitude = GetCGaEuclideanPart(cgaAttitude);

        var k = cgaAttitude.Grade;
        if (k.IsOdd()) vgaAttitude.NegateWeightInPlace();

        // ALGORITHMIC FIX: (q ⌋ X)/X is precisely the Metric Projection. Bypasses Subspace instantiation.
        var qVector = probePoint == null ? _cgaEoVector : probePoint.ToCGaPointVector();
        var v = cgaBlade.ProjectVector(qVector);

        var w = v[_eMinusIndex] - v[_ePlusIndex];
        var center = ExtractEuclideanPoint(v, w);

        return CanonicalCGaBladeComponents.FlatFromAttitude(
            this, vgaAttitude, center
        );
    }

    public CanonicalCGaBladeComponents DecodeOpnsTangent(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsTangent(cgaBlade));

        var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);
        var vgaAttitude = GetCGaEuclideanPart(b);

        var cgaCenter =
            cgaBlade.GaRcp(b.GaInverse()); // cgaBlade.AlgebraicInverseProjectionOf(_cgaEiNegVector);
        
        var centerWeight = cgaCenter.GetCGaVectorEoScalar();
        var center = cgaCenter.ToVector().TrimEnd(2).Divide(centerWeight);

        return CanonicalCGaBladeComponents.TangentFromAttitude(
            this, vgaAttitude, center
        );
    }

    public CanonicalCGaBladeComponents DecodeOpnsHyperSphere(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsPointOrHyperSphere(cgaBlade));

        return DecodeIpnsHyperSphere(cgaBlade.GaDual());
    }

    public CanonicalCGaBladeComponents DecodeOpnsRound(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsRound(cgaBlade));

        var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);

        return CanonicalCGaBladeComponents.RoundFromAttitude(
            this,
            GetCGaEuclideanPart(b),
            DecodeRoundCenterCore(cgaBlade, b),
            DecodeRoundSquaredRadiusCore(cgaBlade, b, isIpns: false)
        );
    }

    public CanonicalCGaBladeComponents DecodeOpnsBlade(CanonicalSubspace cgaBlade, RealVector? probePoint = null)
    {
        return GetOpnsBladeKind(cgaBlade) switch
        {
            CGaBladeKind.Round => DecodeOpnsRound(cgaBlade),
            CGaBladeKind.Tangent => DecodeOpnsTangent(cgaBlade),
            CGaBladeKind.Flat => DecodeOpnsFlat(cgaBlade, probePoint),
            CGaBladeKind.Direction => DecodeOpnsDirection(cgaBlade),
            _ => throw new ArgumentException("Invalid OPNS subspace kind.", nameof(cgaBlade))
        };
    }


    public CanonicalCGaBladeComponents DecodeIpnsDirection(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsDirection(cgaBlade));

        // Bypasses GaUndual() completely
        var cgaNormal = cgaBlade.VectorLeftContraction(_cgaEoNegVector);
        var vgaNormal = GetCGaEuclideanPart(cgaNormal);

        var n = EuclideanSpaceBase.Dimensions;
        var k = n - vgaNormal.SubspaceDimensions;
        if (k.IsOdd()) vgaNormal.NegateWeightInPlace();

        return CanonicalCGaBladeComponents.DirectionFromNormal(
            this, vgaNormal
        );
    }

    public CanonicalCGaBladeComponents DecodeIpnsHyperPlane(CanonicalSubspace cgaBlade, RealVector? probePoint = null)
    {
        Debug.Assert(IsIpnsHyperPlane(cgaBlade));

        var sVector = cgaBlade.ToVector();

        return CanonicalCGaBladeComponents.FlatFromNormal(
            this,
            IpnsHyperPlaneVGaNormalCore(sVector),
            IpnsHyperPlaneCenterCore(sVector, probePoint)
        );
    }

    public CanonicalCGaBladeComponents DecodeIpnsFlat(CanonicalSubspace cgaBlade, RealVector? probePoint = null)
    {
        if (cgaBlade.SubspaceDimensions == 1)
            return DecodeIpnsHyperPlane(cgaBlade, probePoint);

        Debug.Assert(IsIpnsFlat(cgaBlade));

        // Bypasses GaUndual() completely, extracting E* via structural Euclidean projection
        var vgaNormal = GetCGaEuclideanPart(cgaBlade);

        var n = EuclideanSpaceBase.Dimensions;
        var k = n - vgaNormal.SubspaceDimensions;
        if (k.IsEven()) vgaNormal.NegateWeightInPlace();

        var center = DecodeIpnsFlatCenter(cgaBlade, probePoint);

        return CanonicalCGaBladeComponents.FlatFromNormal(
            this, vgaNormal, center
        );
    }

    public CanonicalCGaBladeComponents DecodeIpnsTangent(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsTangent(cgaBlade));

        var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);
        var inversePseudoscalarWeight = MinkowskiSpaceBase.InversePseudoscalarWeight();

        var n = EuclideanSpaceBase.Dimensions;
        var sign = ((n & 2) == 0) ? -1 : 1;
        var vgaNormal = GetCGaEuclideanPart(
            b.Times(sign * inversePseudoscalarWeight)
        );

        var cgaCenter =
            cgaBlade.GaRcp(b.GaInverse()); // cgaBlade.AlgebraicInverseProjectionOf(_cgaEiNegVector);

        var centerWeight = cgaCenter.GetCGaVectorEoScalar();
        var center = cgaCenter.ToVector().TrimEnd(2).Divide(centerWeight);

        return CanonicalCGaBladeComponents.TangentFromNormal(
            this, vgaNormal, center
        );
    }

    public CanonicalCGaBladeComponents DecodeIpnsRound(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsRound(cgaBlade));

        var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);
        var inversePseudoscalarWeight = MinkowskiSpaceBase.InversePseudoscalarWeight();

        var n = EuclideanSpaceBase.Dimensions;
        var sign = (n & 2) - 1;
        var vgaNormal = GetCGaEuclideanPart(
            b.Times(sign * inversePseudoscalarWeight)
        );

        return CanonicalCGaBladeComponents.RoundFromNormal(
            this,
            vgaNormal,
            DecodeRoundCenterCore(cgaBlade, b),
            DecodeRoundSquaredRadiusCore(cgaBlade, b, isIpns: true)
        );
    }

    public CanonicalCGaBladeComponents DecodeIpnsBlade(CanonicalSubspace cgaBlade, RealVector? probePoint = null)
    {
        return GetIpnsBladeKind(cgaBlade) switch
        {
            CGaBladeKind.Round => DecodeIpnsRound(cgaBlade),
            CGaBladeKind.Tangent => DecodeIpnsTangent(cgaBlade),
            CGaBladeKind.Flat => DecodeIpnsFlat(cgaBlade, probePoint),
            CGaBladeKind.Direction => DecodeIpnsDirection(cgaBlade),
            _ => throw new ArgumentException("Invalid IPNS subspace kind.", nameof(cgaBlade))
        };
    }

    // =====================================================================
    // Blade CGA Embedded Attitudes
    // =====================================================================

    public CanonicalSubspace DecodeOpnsDirectionCGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsDirection(cgaBlade));

        var cgaAttitude = cgaBlade.VectorLeftContraction(_cgaEoNegVector);
        
        var k = cgaAttitude.SubspaceDimensions;
        if (k.IsOdd()) cgaAttitude.NegateWeightInPlace();

        return cgaAttitude;
    }

    public CanonicalSubspace DecodeOpnsHyperPlaneCGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsHyperPlane(cgaBlade));

        return DecodeIpnsHyperPlaneCGaAttitude(cgaBlade.GaDual());
    }

    public CanonicalSubspace DecodeOpnsFlatCGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsFlat(cgaBlade));

        var cgaAttitude = cgaBlade
            .VectorLeftContraction(_cgaEiNegVector)
            .VectorLeftContraction(_cgaEoNegVector); // Extracts E
        
        var k = cgaAttitude.Grade;
        if (k.IsOdd()) cgaAttitude.NegateWeightInPlace();

        return cgaAttitude;
    }

    public CanonicalSubspace DecodeOpnsTangentCGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsTangent(cgaBlade));

        return EuclideanSubspace(DecodeOpnsTangentVGaAttitude(cgaBlade));
    }

    public CanonicalSubspace DecodeOpnsHyperSphereCGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsPointOrHyperSphere(cgaBlade));

        return EuclideanSubspace(DecodeOpnsHyperSphereVGaAttitude(cgaBlade));
    }

    public CanonicalSubspace DecodeOpnsRoundCGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsRound(cgaBlade));

        return EuclideanSubspace(DecodeOpnsRoundVGaAttitude(cgaBlade));
    }

    public CanonicalSubspace DecodeOpnsBladeCGaAttitude(CanonicalSubspace cgaBlade)
    {
        return GetOpnsBladeKind(cgaBlade) switch
        {
            CGaBladeKind.Round => cgaBlade.VectorLeftContraction(_cgaEiNegVector),
            CGaBladeKind.Tangent => cgaBlade.VectorLeftContraction(_cgaEiNegVector),
            CGaBladeKind.Flat => cgaBlade.VectorLeftContraction(_cgaEiNegVector).VectorLeftContraction(_cgaEoNegVector),
            CGaBladeKind.Direction => cgaBlade.VectorLeftContraction(_cgaEoNegVector),
            _ => throw new ArgumentException()
        };
    }


    public CanonicalSubspace DecodeIpnsDirectionCGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsDirection(cgaBlade));

        return EuclideanSubspace(DecodeIpnsDirectionVGaAttitude(cgaBlade));
    }

    public CanonicalSubspace DecodeIpnsHyperPlaneCGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsHyperPlane(cgaBlade));

        var vgaAttitude = DecodeIpnsHyperPlaneVGaAttitude(cgaBlade);
        return EuclideanSubspace(vgaAttitude);
    }

    public CanonicalSubspace DecodeIpnsFlatCGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsFlat(cgaBlade));

        return EuclideanSubspace(DecodeIpnsFlatVGaAttitude(cgaBlade));
    }

    public CanonicalSubspace DecodeIpnsTangentCGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsTangent(cgaBlade));

        // Fast bypass for Grade-1 Point Tangents
        if (cgaBlade.SubspaceDimensions == 1)
        {
            var sVector = cgaBlade.ToVector();
            var w = sVector[_eMinusIndex] - sVector[_ePlusIndex];

            return EuclideanPseudoscalar(-w);
        }
        else
        {
            // Extract normal attitude directly via contraction and inverse pseudoscalar mapping
            var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);
            var inversePseudoscalarWeight = MinkowskiSpaceBase.InversePseudoscalarWeight();
            var vgaNormal = GetCGaEuclideanPart(
                b.Times(inversePseudoscalarWeight)
            );

            // Normalize and apply orientation parity
            var n = EuclideanSpaceBase.Dimensions;
            if ((n & 2) == 0) vgaNormal.NegateWeightInPlace();

            return EuclideanSubspace(vgaNormal.GaUndual());
        }
    }

    public CanonicalSubspace DecodeIpnsHyperSphereCGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsPointOrHyperSphere(cgaBlade));

        var w = MinkowskiSpaceBase.InnerProduct(_cgaEiNegVector, cgaBlade.ToVector());
        return EuclideanPseudoscalar(-w);
    }

    public CanonicalSubspace DecodeIpnsRoundCGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsRound(cgaBlade));

        return EuclideanSubspace(DecodeIpnsRoundVGaAttitude(cgaBlade));
    }

    public CanonicalSubspace DecodeIpnsBladeCGaAttitude(CanonicalSubspace cgaBlade)
    {
        return GetIpnsBladeKind(cgaBlade) switch
        {
            CGaBladeKind.Round => DecodeIpnsRoundCGaAttitude(cgaBlade),
            CGaBladeKind.Tangent => DecodeIpnsTangentCGaAttitude(cgaBlade),
            CGaBladeKind.Flat => DecodeIpnsFlatCGaAttitude(cgaBlade),
            CGaBladeKind.Direction => DecodeIpnsDirectionCGaAttitude(cgaBlade),
            _ => throw new ArgumentException("Invalid or undefined IPNS subspace kind.", nameof(cgaBlade))
        };
    }

    // =====================================================================
    // Blade VGA Embedded Attitudes
    // =====================================================================

    public EuclideanSubspace DecodeOpnsDirectionVGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsDirection(cgaBlade));

        var cgaAttitude = cgaBlade.VectorLeftContraction(_cgaEoNegVector);
        var vgaAttitude = GetCGaEuclideanPart(cgaAttitude);

        var k = vgaAttitude.SubspaceDimensions;
        if (k.IsOdd()) vgaAttitude.NegateWeightInPlace();

        return vgaAttitude;
    }

    public EuclideanSubspace DecodeOpnsHyperPlaneVGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsHyperPlane(cgaBlade));

        return DecodeIpnsHyperPlaneVGaAttitude(cgaBlade.GaDual());
    }

    public EuclideanSubspace DecodeOpnsFlatVGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsFlat(cgaBlade));

        var cgaAttitude = cgaBlade.VectorLeftContraction(_cgaEiNegVector).VectorLeftContraction(_cgaEoNegVector); // Extracts E
        var vgaAttitude = GetCGaEuclideanPart(cgaAttitude);

        var k = cgaAttitude.Grade;
        if (k.IsOdd()) vgaAttitude.NegateWeightInPlace();

        return vgaAttitude;
    }

    public EuclideanSubspace DecodeOpnsTangentVGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsTangent(cgaBlade));

        // Redirect n-1 dimensions to IPNS handling
        if (cgaBlade.SubspaceDimensions == MinkowskiSpaceBase.Dimensions - 1)
        {
            // FIX: Use the metric-aware GaUndual() instead of the Euclidean Hodge Dual.
            // GetHodgeDualData() ignores the Minkowski signature when treating e+ and e-,
            // corrupting the conformal representation of the point.
            var sVector = cgaBlade.GaUndual().ToVector();
            var w = sVector[_eMinusIndex] - sVector[_ePlusIndex];

            var n = EuclideanSpaceBase.Dimensions;
            var sign = (n & 2) - 1;

            return EuclideanSpaceBase.Pseudoscalar(sign * w);
        }
        else
        {
            // Extract direction/attitude directly via contraction with negative infinity
            var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);
            return GetCGaEuclideanPart(b);
        }
    }

    public EuclideanSubspace DecodeOpnsHyperSphereVGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsPointOrHyperSphere(cgaBlade));

        return GetCGaEuclideanPart(
            cgaBlade.VectorLeftContraction(_cgaEiNegVector)
        );
    }

    public EuclideanSubspace DecodeOpnsRoundVGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsRound(cgaBlade));

        return GetCGaEuclideanPart(
            cgaBlade.VectorLeftContraction(_cgaEiNegVector)
        );
    }

    public EuclideanSubspace DecodeOpnsBladeVGaAttitude(CanonicalSubspace cgaBlade)
    {
        return GetOpnsBladeKind(cgaBlade) switch
        {
            CGaBladeKind.Round => DecodeOpnsRoundVGaAttitude(cgaBlade),
            CGaBladeKind.Tangent => DecodeOpnsTangentVGaAttitude(cgaBlade),
            CGaBladeKind.Flat => DecodeOpnsFlatVGaAttitude(cgaBlade),
            CGaBladeKind.Direction => DecodeOpnsDirectionVGaAttitude(cgaBlade),
            _ => throw new ArgumentException("Invalid or undefined OPNS subspace kind.", nameof(cgaBlade))
        };
    }


    public EuclideanSubspace DecodeIpnsDirectionVGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsDirection(cgaBlade));

        return DecodeIpnsDirectionVGaNormal(cgaBlade).GaUndual();
    }

    /// <summary>
    /// The attitude (direction space) of an IPNS hyperplane: the (n−1)-blade dual to its normal. Previously this
    /// returned the unit normal vector.
    /// </summary>
    public EuclideanSubspace DecodeIpnsHyperPlaneVGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsHyperPlane(cgaBlade));

        return IpnsHyperPlaneVGaNormalCore(cgaBlade.ToVector()).GaUndual();
    }

    public EuclideanSubspace DecodeIpnsFlatVGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsFlat(cgaBlade));

        return DecodeIpnsFlatVGaNormal(cgaBlade).GaUndual();
    }

    public EuclideanSubspace DecodeIpnsTangentVGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsTangent(cgaBlade));

        // Fast bypass for Grade-1 Point Tangents
        if (cgaBlade.SubspaceDimensions == 1)
        {
            var sVector = cgaBlade.ToVector();
            var w = sVector[_eMinusIndex] - sVector[_ePlusIndex];
            
            return EuclideanSpaceBase.Pseudoscalar(-w);
        }
        else
        {
            // Extract normal attitude directly via contraction and inverse pseudoscalar mapping
            var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);
            var inversePseudoscalarWeight = MinkowskiSpaceBase.InversePseudoscalarWeight();
            var vgaNormal = GetCGaEuclideanPart(
                b.Times(inversePseudoscalarWeight)
            );

            // Normalize and apply orientation parity
            var n = EuclideanSpaceBase.Dimensions;
            if ((n & 2) == 0) vgaNormal.NegateWeightInPlace();

            return vgaNormal.GaUndual();
        }
    }

    public EuclideanSubspace DecodeIpnsHyperSphereVGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsPointOrHyperSphere(cgaBlade));

        var w = MinkowskiSpaceBase.InnerProduct(_cgaEiNegVector, cgaBlade.ToVector());
        return EuclideanSpaceBase.Pseudoscalar(-w);
    }

    public EuclideanSubspace DecodeIpnsRoundVGaAttitude(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsRound(cgaBlade));

        return DecodeIpnsRoundVGaNormal(cgaBlade).GaUndual();
    }

    public EuclideanSubspace DecodeIpnsBladeVGaAttitude(CanonicalSubspace cgaBlade)
    {
        return GetIpnsBladeKind(cgaBlade) switch
        {
            CGaBladeKind.Round => DecodeIpnsRoundVGaAttitude(cgaBlade),
            CGaBladeKind.Tangent => DecodeIpnsTangentVGaAttitude(cgaBlade),
            CGaBladeKind.Flat => DecodeIpnsFlatVGaAttitude(cgaBlade),
            CGaBladeKind.Direction => DecodeIpnsDirectionVGaAttitude(cgaBlade),
            _ => throw new ArgumentException("Invalid or undefined IPNS subspace kind.", nameof(cgaBlade))
        };
    }

    // =====================================================================
    // Blade CGA Embedded Attitude Normals
    // =====================================================================

    public CanonicalSubspace DecodeOpnsDirectionCGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsDirection(cgaBlade));

        return EuclideanSubspace(DecodeOpnsDirectionVGaNormal(cgaBlade));
    }

    public CanonicalSubspace DecodeOpnsHyperPlaneCGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsHyperPlane(cgaBlade));

        return EuclideanSubspace(DecodeOpnsHyperPlaneVGaNormal(cgaBlade));
    }

    public CanonicalSubspace DecodeOpnsFlatCGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsFlat(cgaBlade));

        return EuclideanSubspace(DecodeOpnsFlatVGaNormal(cgaBlade));
    }

    public CanonicalSubspace DecodeOpnsTangentCGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsTangent(cgaBlade));

        // Redirect n-1 dimensions to IPNS handling
        if (cgaBlade.SubspaceDimensions == MinkowskiSpaceBase.Dimensions - 1)
        {
            // FIX: Use the metric-aware GaUndual() instead of the Euclidean Hodge Dual.
            // GetHodgeDualData() ignores the Minkowski signature when treating e+ and e-,
            // corrupting the conformal representation of the point.
            var sVector = cgaBlade.GaUndual().ToVector();
            var w = sVector[_eMinusIndex] - sVector[_ePlusIndex];

            var n = EuclideanSpaceBase.Dimensions;
            var sign = (n & 2) - 1;

            return MinkowskiSpaceBase.Scalar(sign * w);
        }
        else
        {
            // Extract direction/attitude directly via contraction with negative infinity
            return EuclideanSubspace(
                GetCGaEuclideanPart(
                    cgaBlade.VectorLeftContraction(_cgaEiNegVector)
                ).GaDual()
            );
        }
    }

    public CanonicalSubspace DecodeOpnsHyperSphereCGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsPointOrHyperSphere(cgaBlade));

        return EuclideanSubspace(DecodeOpnsHyperSphereVGaNormal(cgaBlade));
    }

    public CanonicalSubspace DecodeOpnsRoundCGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsRound(cgaBlade));

        return EuclideanSubspace(DecodeOpnsRoundVGaNormal(cgaBlade));
    }

    public CanonicalSubspace DecodeOpnsBladeCGaNormal(CanonicalSubspace cgaBlade)
    {
        return GetOpnsBladeKind(cgaBlade) switch
        {
            CGaBladeKind.Round => DecodeOpnsRoundCGaNormal(cgaBlade),
            CGaBladeKind.Tangent => DecodeOpnsTangentCGaNormal(cgaBlade),
            CGaBladeKind.Flat => DecodeOpnsFlatCGaNormal(cgaBlade),
            CGaBladeKind.Direction => DecodeOpnsDirectionCGaNormal(cgaBlade),
            _ => throw new ArgumentException("Invalid or undefined OPNS subspace kind.", nameof(cgaBlade))
        };
    }


    public CanonicalSubspace DecodeIpnsDirectionCGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsDirection(cgaBlade));

        var cgaNormal = cgaBlade.VectorLeftContraction(_cgaEoNegVector);
        
        var n = EuclideanSpaceBase.Dimensions;
        var k = n - cgaNormal.SubspaceDimensions;
        if (k.IsOdd()) cgaNormal.NegateWeightInPlace();

        return cgaNormal;
    }

    public CanonicalSubspace DecodeIpnsHyperPlaneCGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsHyperPlane(cgaBlade));

        return EuclideanSubspace(DecodeIpnsHyperPlaneVGaNormal(cgaBlade));
    }

    public CanonicalSubspace DecodeIpnsFlatCGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsFlat(cgaBlade));

        return EuclideanSubspace(DecodeIpnsFlatVGaNormal(cgaBlade));
    }

    public CanonicalSubspace DecodeIpnsTangentCGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsTangent(cgaBlade));

        // Fast bypass for Grade-1 Point Tangents
        if (cgaBlade.SubspaceDimensions == 1)
        {
            var sVector = cgaBlade.ToVector();
            var w = sVector[_eMinusIndex] - sVector[_ePlusIndex];

            return MinkowskiSpaceBase.Scalar(-w);
        }
        else
        {
            // Extract normal attitude directly via contraction and inverse pseudoscalar mapping
            var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);
            var inversePseudoscalarWeight = MinkowskiSpaceBase.InversePseudoscalarWeight();
            var vgaNormal = GetCGaEuclideanPart(
                b.Times(inversePseudoscalarWeight)
            );

            // Normalize and apply orientation parity
            var n = EuclideanSpaceBase.Dimensions;
            if ((n & 2) == 0) vgaNormal.NegateWeightInPlace();

            return EuclideanSubspace(vgaNormal);
        }
    }

    public CanonicalSubspace DecodeIpnsHyperSphereCGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsPointOrHyperSphere(cgaBlade));

        var w = MinkowskiSpaceBase.InnerProduct(_cgaEiNegVector, cgaBlade.ToVector());
        return MinkowskiSpaceBase.Scalar(-w);
    }

    public CanonicalSubspace DecodeIpnsRoundCGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsRound(cgaBlade));

        return EuclideanSubspace(DecodeIpnsRoundVGaNormal(cgaBlade));
    }

    public CanonicalSubspace DecodeIpnsBladeCGaNormal(CanonicalSubspace cgaBlade)
    {
        return GetIpnsBladeKind(cgaBlade) switch
        {
            CGaBladeKind.Round => DecodeIpnsRoundCGaNormal(cgaBlade),
            CGaBladeKind.Tangent => DecodeIpnsTangentCGaNormal(cgaBlade),
            CGaBladeKind.Flat => DecodeIpnsFlatCGaNormal(cgaBlade),
            CGaBladeKind.Direction => DecodeIpnsDirectionCGaNormal(cgaBlade),
            _ => throw new ArgumentException("Invalid or undefined IPNS subspace kind.", nameof(cgaBlade))
        };
    }

    // =====================================================================
    // Blade VGA Embedded Attitude Normals
    // =====================================================================

    public EuclideanSubspace DecodeOpnsDirectionVGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsDirection(cgaBlade));

        return DecodeOpnsDirectionVGaAttitude(cgaBlade).GaDual();
    }

    public EuclideanSubspace DecodeOpnsHyperPlaneVGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsHyperPlane(cgaBlade));

        return DecodeIpnsHyperPlaneVGaNormal(cgaBlade.GaDual());
    }

    public EuclideanSubspace DecodeOpnsFlatVGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsFlat(cgaBlade));

        return DecodeOpnsFlatVGaAttitude(cgaBlade).GaDual();
    }

    public EuclideanSubspace DecodeOpnsTangentVGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsTangent(cgaBlade));

        // Redirect n-1 dimensions to IPNS handling
        if (cgaBlade.SubspaceDimensions == MinkowskiSpaceBase.Dimensions - 1)
        {
            // FIX: Use the metric-aware GaUndual() instead of the Euclidean Hodge Dual.
            // GetHodgeDualData() ignores the Minkowski signature when treating e+ and e-,
            // corrupting the conformal representation of the point.
            var sVector = cgaBlade.GaUndual().ToVector();
            var w = sVector[_eMinusIndex] - sVector[_ePlusIndex];

            var n = EuclideanSpaceBase.Dimensions;
            var sign = (n & 2) - 1;

            return EuclideanSpaceBase.Scalar(sign * w);
        }
        else
        {
            // Extract direction/attitude directly via contraction with negative infinity
            var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);
            return GetCGaEuclideanPart(b).GaDual();
        }
    }

    public EuclideanSubspace DecodeOpnsHyperSphereVGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsPointOrHyperSphere(cgaBlade));

        return DecodeIpnsHyperSphereVGaNormal(cgaBlade.GaDual());
    }

    public EuclideanSubspace DecodeOpnsRoundVGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsRound(cgaBlade));

        return DecodeOpnsRoundVGaAttitude(cgaBlade).GaDual();
    }

    public EuclideanSubspace DecodeOpnsBladeVGaNormal(CanonicalSubspace cgaBlade)
    {
        return GetOpnsBladeKind(cgaBlade) switch
        {
            CGaBladeKind.Round => DecodeOpnsRoundVGaNormal(cgaBlade),
            CGaBladeKind.Tangent => DecodeOpnsTangentVGaNormal(cgaBlade),
            CGaBladeKind.Flat => DecodeOpnsFlatVGaNormal(cgaBlade),
            CGaBladeKind.Direction => DecodeOpnsDirectionVGaNormal(cgaBlade),
            _ => throw new ArgumentException("Invalid or undefined OPNS subspace kind.", nameof(cgaBlade))
        };
    }


    public EuclideanSubspace DecodeIpnsDirectionVGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsDirection(cgaBlade));

        var cgaNormal = cgaBlade.VectorLeftContraction(_cgaEoNegVector);
        var vgaNormal = GetCGaEuclideanPart(cgaNormal);

        var n = EuclideanSpaceBase.Dimensions;
        var k = n - vgaNormal.SubspaceDimensions;
        if (k.IsOdd()) vgaNormal.NegateWeightInPlace();

        return vgaNormal;
    }

    /// <summary>
    /// The normal of an IPNS hyperplane as a weighted Euclidean 1-blade, with the same orientation convention as
    /// <see cref="DecodeIpnsFlatVGaNormal"/>. Previously this returned the (n−1)-dimensional complement with weight ±1.
    /// </summary>
    public EuclideanSubspace DecodeIpnsHyperPlaneVGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsHyperPlane(cgaBlade));

        return IpnsHyperPlaneVGaNormalCore(cgaBlade.ToVector());
    }

    public EuclideanSubspace DecodeIpnsFlatVGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsFlat(cgaBlade));

        // IPNS Flat E* extraction natively drops e_infinity components 
        // bypassing GaUndual() completely.
        var vgaNormal = GetCGaEuclideanPart(cgaBlade);

        var n = EuclideanSpaceBase.Dimensions;
        var k = n - vgaNormal.SubspaceDimensions;
        if (k.IsEven()) vgaNormal.NegateWeightInPlace();

        return vgaNormal;
    }

    public EuclideanSubspace DecodeIpnsTangentVGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsTangent(cgaBlade));

        // Fast bypass for Grade-1 Point Tangents
        if (cgaBlade.SubspaceDimensions == 1)
        {
            var sVector = cgaBlade.ToVector();
            var w = sVector[_eMinusIndex] - sVector[_ePlusIndex];

            return EuclideanSpaceBase.Scalar(-w);
        }
        else
        {
            // Extract normal attitude directly via contraction and inverse pseudoscalar mapping
            var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);
            var inversePseudoscalarWeight = MinkowskiSpaceBase.InversePseudoscalarWeight();
            var vgaNormal = GetCGaEuclideanPart(
                b.Times(inversePseudoscalarWeight)
            );

            // Normalize and apply orientation parity
            var n = EuclideanSpaceBase.Dimensions;
            if ((n & 2) == 0) vgaNormal.NegateWeightInPlace();

            return vgaNormal;
        }
    }

    public EuclideanSubspace DecodeIpnsHyperSphereVGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsPointOrHyperSphere(cgaBlade));

        var w = MinkowskiSpaceBase.InnerProduct(_cgaEiNegVector, cgaBlade.ToVector());
        return EuclideanSpaceBase.Scalar(-w);
    }

    public EuclideanSubspace DecodeIpnsRoundVGaNormal(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsRound(cgaBlade));

        var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);
        var inversePseudoscalarWeight = MinkowskiSpaceBase.InversePseudoscalarWeight();

        var n = EuclideanSpaceBase.Dimensions;
        var sign = (n & 2) - 1;
        return GetCGaEuclideanPart(
            b.Times(sign * inversePseudoscalarWeight)
        );
    }

    public EuclideanSubspace DecodeIpnsBladeVGaNormal(CanonicalSubspace cgaBlade)
    {
        return GetIpnsBladeKind(cgaBlade) switch
        {
            CGaBladeKind.Round => DecodeIpnsRoundVGaNormal(cgaBlade),
            CGaBladeKind.Tangent => DecodeIpnsTangentVGaNormal(cgaBlade),
            CGaBladeKind.Flat => DecodeIpnsFlatVGaNormal(cgaBlade),
            CGaBladeKind.Direction => DecodeIpnsDirectionVGaNormal(cgaBlade),
            _ => throw new ArgumentException("Invalid or undefined IPNS subspace kind.", nameof(cgaBlade))
        };
    }

    // =====================================================================
    // Blade Weights
    // =====================================================================

    public double DecodeOpnsDirectionWeight(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsDirection(cgaBlade));

        return cgaBlade.VectorLeftContraction(_cgaEoNegVector).Magnitude();
    }

    public double DecodeOpnsHyperPlaneWeight(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsHyperPlane(cgaBlade));

        return DecodeIpnsHyperPlaneWeight(cgaBlade.GaDual());
    }

    public double DecodeOpnsFlatWeight(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsFlat(cgaBlade));

        return cgaBlade
            .VectorLeftContraction(_cgaEiNegVector)
            .VectorLeftContraction(_cgaEoNegVector)
            .Magnitude();
    }

    public double DecodeOpnsTangentWeight(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsTangent(cgaBlade));

        return cgaBlade.VectorLeftContraction(_cgaEiNegVector).Magnitude();
    }

    public double DecodeOpnsHyperSphereWeight(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsPointOrHyperSphere(cgaBlade));

        return cgaBlade.VectorLeftContraction(_cgaEiNegVector).Magnitude();
    }

    public double DecodeOpnsRoundWeight(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsRound(cgaBlade));

        return cgaBlade.VectorLeftContraction(_cgaEiNegVector).Magnitude();
    }

    public double DecodeOpnsBladeWeight(CanonicalSubspace cgaBlade)
    {
        return GetOpnsBladeKind(cgaBlade) switch
        {
            CGaBladeKind.Round => cgaBlade.VectorLeftContraction(_cgaEiNegVector).Magnitude(),
            CGaBladeKind.Tangent => cgaBlade.VectorLeftContraction(_cgaEiNegVector).Magnitude(),
            CGaBladeKind.Flat => cgaBlade.VectorLeftContraction(_cgaEiNegVector).VectorLeftContraction(_cgaEoNegVector).Magnitude(),
            CGaBladeKind.Direction => cgaBlade.VectorLeftContraction(_cgaEoNegVector).Magnitude(),
            _ => throw new ArgumentException()
        };
    }


    public double DecodeIpnsDirectionWeight(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsDirection(cgaBlade));

        return cgaBlade.VectorLeftContraction(_cgaEoNegVector).Magnitude();
    }

    public double DecodeIpnsHyperPlaneWeight(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsHyperPlane(cgaBlade));

        // For IPNS hyperplane π = n + d*e_∞, weight = |n|
        var sVector = cgaBlade.ToVector();
        var nNormSq = 0.0;

        if (sVector is DenseVector sDense)
        {
            var sVals = sDense.Values;
            for (var i = 0; i < EuclideanSpaceBase.Dimensions; i++)
                nNormSq += sVals[i] * sVals[i];
        }
        else
        {
            for (var i = 0; i < EuclideanSpaceBase.Dimensions; i++)
                nNormSq += sVector[i] * sVector[i];
        }

        return Math.Sqrt(nNormSq);
    }

    public double DecodeIpnsFlatWeight(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsFlat(cgaBlade));

        if (cgaBlade.SubspaceDimensions == 1)
        {
            var sVector = cgaBlade.ToVector();
            var nNormSq = 0.0;
            if (sVector is DenseVector sDense)
            {
                var sVals = sDense.Values;
                for (var i = 0; i < EuclideanSpaceBase.Dimensions; i++)
                    nNormSq += sVals[i] * sVals[i];
            }
            else
            {
                for (var i = 0; i < EuclideanSpaceBase.Dimensions; i++)
                    nNormSq += sVector[i] * sVector[i];
            }
            return Math.Sqrt(nNormSq);
        }

        // Bypasses GaUndual() -> (-e_i) -> (-e_o) entirely
        return GetCGaEuclideanPart(cgaBlade).Magnitude();
    }

    public double DecodeIpnsTangentWeight(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsTangent(cgaBlade));

        return cgaBlade.VectorLeftContraction(_cgaEiNegVector).Magnitude();
    }

    public double DecodeIpnsHyperSphereWeight(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsPointOrHyperSphere(cgaBlade));

        // Weight = |s · e_o| = |w| where w = s_- - s_+
        return cgaBlade.GetCGaVectorEoScalar().Abs();
    }

    public double DecodeIpnsRoundWeight(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsRound(cgaBlade));

        return cgaBlade.VectorLeftContraction(_cgaEiNegVector).Magnitude();
    }

    public double DecodeIpnsBladeWeight(CanonicalSubspace cgaBlade)
    {
        return GetIpnsBladeKind(cgaBlade) switch
        {
            CGaBladeKind.Round => DecodeIpnsRoundWeight(cgaBlade),
            CGaBladeKind.Tangent => DecodeIpnsTangentWeight(cgaBlade),
            CGaBladeKind.Flat => DecodeIpnsFlatWeight(cgaBlade),
            CGaBladeKind.Direction => DecodeIpnsDirectionWeight(cgaBlade),
            _ => throw new ArgumentException("Invalid or undefined IPNS subspace kind.", nameof(cgaBlade))
        };
    }

    
    public double DecodeDirectionWeight(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsDirection(cgaBlade));

        return cgaBlade.VectorLeftContraction(_cgaEoNegVector).Magnitude();
    }

    public double DecodeFlatWeight(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsFlat(cgaBlade));

        var eiWedgeZero = IsEiWedgeZero(cgaBlade);
        var eiContractionZero = IsEiContractionZero(cgaBlade);
        
        if (eiWedgeZero && !eiContractionZero) 
            return DecodeOpnsFlatWeight(cgaBlade);
        
        if (!eiWedgeZero && eiContractionZero) 
            return DecodeIpnsFlatWeight(cgaBlade);

        throw new InvalidOperationException("The CGA blade is not a flat!");
    }

    public double DecodeTangentWeight(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsTangent(cgaBlade));

        return cgaBlade.VectorLeftContraction(_cgaEiNegVector).Magnitude();
    }

    public double DecodeRoundWeight(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsRound(cgaBlade));

        return cgaBlade.VectorLeftContraction(_cgaEiNegVector).Magnitude();
    }

    public double DecodeBladeWeight(CanonicalSubspace cgaBlade)
    {
        var eiWedgeZero = IsEiWedgeZero(cgaBlade);
        var eiContrZero = IsEiContractionZero(cgaBlade);

        // It's a direction
        if (eiWedgeZero && eiContrZero)
            return cgaBlade.VectorLeftContraction(_cgaEoNegVector).Magnitude();
        
        // It's an OPNS flat
        if (eiWedgeZero && !eiContrZero) 
            return cgaBlade
                .VectorLeftContraction(_cgaEiNegVector)
                .VectorLeftContraction(_cgaEoNegVector)
                .Magnitude();
        
        // It's an IPNS flat
        if (!eiWedgeZero && eiContrZero) 
            return GetCGaEuclideanPart(cgaBlade).Magnitude();

        // It's a round or tangent
        return cgaBlade.VectorLeftContraction(_cgaEiNegVector).Magnitude();
    }

    // =====================================================================
    // Blade Centers
    // =====================================================================

    public RealVector DecodeOpnsHyperPlaneCenter(CanonicalSubspace cgaBlade, RealVector? probePoint = null)
    {
        Debug.Assert(IsOpnsHyperPlane(cgaBlade));

        return DecodeIpnsHyperPlaneCenter(cgaBlade.GaDual(), probePoint);
    }

    public RealVector DecodeOpnsFlatCenter(CanonicalSubspace cgaBlade, RealVector? probePoint = null)
    {
        Debug.Assert(IsOpnsFlat(cgaBlade));

        // ALGORITHMIC FIX: (q ⌋ X)/X is precisely the Metric Projection. 
        // Bypasses GaOp, FactorOut, and ToVector completely. O(N K^2).
        var qVector = probePoint == null ? _cgaEoVector : probePoint.ToCGaPointVector();
        var v = cgaBlade.ProjectVector(qVector);
        var w = v[_eMinusIndex] - v[_ePlusIndex];
        return ExtractEuclideanPoint(v, w);
    }

    public RealVector DecodeOpnsTangentCenter(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsTangent(cgaBlade));

        var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);
        var cgaCenter =
            cgaBlade.GaRcp(b.GaInverse()); // cgaBlade.AlgebraicInverseProjectionOf(_cgaEiNegVector);

        var centerWeight = cgaCenter.GetCGaVectorEoScalar();
        
        return cgaCenter.ToVector().TrimEnd(2).Divide(centerWeight);
    }

    public RealVector DecodeOpnsHyperSphereCenter(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsPointOrHyperSphere(cgaBlade));

        return DecodeIpnsHyperSphereCenter(cgaBlade.GaDual());
    }

    public RealVector DecodeOpnsRoundCenter(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsRound(cgaBlade));

        return DecodeRoundCenterCore(cgaBlade, null);
    }

    public RealVector DecodeOpnsBladeCenter(CanonicalSubspace cgaBlade, RealVector? probePoint = null)
    {
        return GetOpnsBladeKind(cgaBlade) switch
        {
            CGaBladeKind.Round => DecodeOpnsRoundCenter(cgaBlade),
            CGaBladeKind.Tangent => DecodeOpnsTangentCenter(cgaBlade),
            CGaBladeKind.Flat => DecodeOpnsFlatCenter(cgaBlade, probePoint),
            CGaBladeKind.Direction => RealVector.Build.Sparse(EuclideanSpaceBase.Dimensions),
            _ => throw new ArgumentException("Invalid or undefined OPNS subspace kind.", nameof(cgaBlade))
        };
    }


    public RealVector DecodeIpnsHyperPlaneCenter(CanonicalSubspace cgaBlade, RealVector? probePoint = null)
    {
        Debug.Assert(IsIpnsHyperPlane(cgaBlade));

        return IpnsHyperPlaneCenterCore(cgaBlade.ToVector(), probePoint);
    }

    public RealVector DecodeIpnsFlatCenter(CanonicalSubspace cgaBlade, RealVector? probePoint = null)
    {
        Debug.Assert(IsIpnsFlat(cgaBlade));

        // O(N) path for hyperplanes.
        if (cgaBlade.SubspaceDimensions == 1)
            return IpnsHyperPlaneCenterCore(cgaBlade.ToVector(), probePoint);

        // The rejection of q from the IPNS flat is its projection onto the OPNS flat: the foot point of q.
        var qVec = probePoint is null ? _cgaEoVector : probePoint.ToCGaPointVector();
        var v = cgaBlade.RejectVector(qVec);
        var w = v[_eMinusIndex] - v[_ePlusIndex];
        return ExtractEuclideanPoint(v, w);
    }

    public RealVector DecodeIpnsTangentCenter(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsTangent(cgaBlade));

        var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);
        var cgaCenter =
            cgaBlade.GaRcp(b.GaInverse()); // cgaBlade.AlgebraicInverseProjectionOf(_cgaEiNegVector);

        var centerWeight = cgaCenter.GetCGaVectorEoScalar();

        return cgaCenter.ToVector().TrimEnd(2).Divide(centerWeight);
    }

    public RealVector DecodeIpnsRoundCenter(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsRound(cgaBlade));

        return DecodeRoundCenterCore(cgaBlade, null);
    }

    public RealVector DecodeIpnsBladeCenter(CanonicalSubspace cgaBlade, RealVector? probePoint = null)
    {
        return GetIpnsBladeKind(cgaBlade) switch
        {
            CGaBladeKind.Round => DecodeIpnsRoundCenter(cgaBlade),
            CGaBladeKind.Tangent => DecodeIpnsTangentCenter(cgaBlade),
            CGaBladeKind.Flat => DecodeIpnsFlatCenter(cgaBlade, probePoint),
            CGaBladeKind.Direction => RealVector.Build.Sparse(EuclideanSpaceBase.Dimensions),
            _ => throw new ArgumentException("Invalid or undefined IPNS subspace kind.", nameof(cgaBlade))
        };
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (double Weight, RealVector Center) DecodeOpnsHyperSphereWeightAndCenter(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsPointOrHyperSphere(cgaBlade));

        return DecodeIpnsHyperSphereWeightAndCenter(cgaBlade.GaDual());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (RealVector Center, double SquaredRadius) DecodeOpnsHyperSphereCenterAndSquaredRadius(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsPointOrHyperSphere(cgaBlade));

        return DecodeIpnsHyperSphereCenterAndSquaredRadius(cgaBlade.GaDual());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (RealVector Center, double SquaredRadius) DecodeOpnsRoundCenterAndSquaredRadius(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsRound(cgaBlade));

        var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);

        return (DecodeRoundCenterCore(cgaBlade, b), DecodeRoundSquaredRadiusCore(cgaBlade, b, isIpns: false));
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (RealVector Center, double SquaredRadius) DecodeIpnsRoundCenterAndSquaredRadius(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsRound(cgaBlade));

        var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);

        return (DecodeRoundCenterCore(cgaBlade, b), DecodeRoundSquaredRadiusCore(cgaBlade, b, isIpns: true));
    }

    // =====================================================================
    // Round Radius
    // =====================================================================

    public double DecodeOpnsHyperSphereSquaredRadius(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsPointOrHyperSphere(cgaBlade));

        return DecodeIpnsHyperSphereSquaredRadius(cgaBlade.GaDual());
    }

    public double DecodeOpnsRoundSquaredRadius(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsOpnsRound(cgaBlade));

        return DecodeRoundSquaredRadiusCore(cgaBlade, cgaBlade.VectorLeftContraction(_cgaEiNegVector), isIpns: false);
    }

    public double DecodeOpnsBladeSquaredRadius(CanonicalSubspace cgaBlade)
    {
        return GetOpnsBladeKind(cgaBlade) switch
        {
            CGaBladeKind.Round => DecodeOpnsRoundSquaredRadius(cgaBlade),
            CGaBladeKind.Tangent => 0d,
            CGaBladeKind.Flat => 0d,
            CGaBladeKind.Direction => 0d,
            _ => throw new ArgumentException("Invalid or undefined OPNS subspace kind.", nameof(cgaBlade))
        };
    }


    public double DecodeIpnsRoundSquaredRadius(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsRound(cgaBlade));

        return DecodeRoundSquaredRadiusCore(cgaBlade, cgaBlade.VectorLeftContraction(_cgaEiNegVector), isIpns: true);
    }

    public double DecodeIpnsBladeSquaredRadius(CanonicalSubspace cgaBlade)
    {
        return GetIpnsBladeKind(cgaBlade) switch
        {
            CGaBladeKind.Round => DecodeIpnsRoundSquaredRadius(cgaBlade),
            CGaBladeKind.Tangent => 0d,
            CGaBladeKind.Flat => 0d,
            CGaBladeKind.Direction => 0d,
            _ => throw new ArgumentException("Invalid or undefined IPNS subspace kind.", nameof(cgaBlade))
        };
    }

    // =====================================================================
    // Distance Computations
    // =====================================================================

    public bool OpnsFlatContainsPoint(CanonicalSubspace cgaBlade, RealVector point)
    {
        Debug.Assert(IsOpnsFlat(cgaBlade));

        // Uses O(N) pure Euclidean projection, bypassing SVD entirely.
        return OpnsFlatDistanceToPoint(cgaBlade, point).IsNearZero(Tolerances.Geometric);
    }
    
    public bool OpnsRoundContainsPoint(CanonicalSubspace cgaBlade, RealVector point)
    {
        // Scale tolerance by the round's real radius to account for floating-point 
        // expansion on massive spheres.
        var radius = DecodeOpnsRoundSquaredRadius(cgaBlade).SqrtOfAbs();

        // Uses O(N) pure Euclidean projection, bypassing SVD entirely.
        return OpnsRoundDistanceToPoint(cgaBlade, point).IsNearZero(Tolerances.Geometric * Math.Max(1.0, radius));
    }


    public bool IpnsFlatContainsPoint(CanonicalSubspace cgaBlade, RealVector point)
    {
        Debug.Assert(IsIpnsFlat(cgaBlade));

        return IsPointMetricOrthogonalTo(cgaBlade, point);
    }

    public bool IpnsRoundContainsPoint(CanonicalSubspace cgaBlade, RealVector point)
    {
        Debug.Assert(IsIpnsRound(cgaBlade));

        return IsPointMetricOrthogonalTo(cgaBlade, point);
    }


    public double OpnsFlatDistanceToPoint(CanonicalSubspace cgaBlade, RealVector point)
    {
        // DecodeOpnsFlatCenter with a probe point inherently computes the orthogonal projection
        var projectedPoint = DecodeOpnsFlatCenter(cgaBlade, point);

        return point.EuclideanDistance(projectedPoint);
    }

    public double OpnsTangentDistanceToPoint(CanonicalSubspace cgaBlade, RealVector point)
    {
        var center = DecodeOpnsTangentCenter(cgaBlade);

        return point.EuclideanDistance(center);
    }

    public double OpnsRoundDistanceToPoint(CanonicalSubspace cgaBlade, RealVector point)
    {
        var (center, squaredRadius) = DecodeOpnsRoundCenterAndSquaredRadius(cgaBlade);

        // Clamp negative (imaginary) radii to 0 to safely degrade to center-point distance
        var radius = squaredRadius > 0d ? Math.Sqrt(squaredRadius) : 0d;

        var vgaAttitude = DecodeOpnsRoundVGaAttitude(cgaBlade);
        var v = point - center;

        // Project onto the round's carrier subspace
        var vParallel = vgaAttitude.ProjectVector(v);
        var vPerpSq = 0.0;

        // O(N) allocation-free extraction of perpendicular squared length
        if (v is DenseVector dv && vParallel is DenseVector dp)
        {
            var vVals = dv.Values;
            var pVals = dp.Values;
            for (var i = 0; i < vVals.Length; i++)
            {
                var diff = vVals[i] - pVals[i];
                vPerpSq += diff * diff;
            }
        }
        else
        {
            for (var i = 0; i < v.Count; i++)
            {
                var diff = v[i] - vParallel[i];
                vPerpSq += diff * diff;
            }
        }

        var dParallel = vParallel.L2Norm();
        var distToBoundary = dParallel - radius;

        return Math.Sqrt(vPerpSq + distToBoundary * distToBoundary);
    }


    public double IpnsFlatDistanceToPoint(CanonicalSubspace cgaBlade, RealVector point)
    {
        // DecodeIpnsFlatCenter with a probe point inherently computes the orthogonal projection
        var projectedPoint = DecodeIpnsFlatCenter(cgaBlade, point);

        return point.EuclideanDistance(projectedPoint);
    }

    public double IpnsTangentDistanceToPoint(CanonicalSubspace cgaBlade, RealVector point)
    {
        var center = DecodeIpnsTangentCenter(cgaBlade);

        return point.EuclideanDistance(center);
    }

    public double IpnsRoundDistanceToPoint(CanonicalSubspace cgaBlade, RealVector point)
    {
        var (center, squaredRadius) = DecodeIpnsRoundCenterAndSquaredRadius(cgaBlade);

        // Clamp negative (imaginary) radii to 0 to safely degrade to center-point distance
        var radius = squaredRadius > 0d ? Math.Sqrt(squaredRadius) : 0d;

        // For IPNS, extracting the Normal avoids calculating an O(N^2) Hodge Dual
        var vgaNormal = DecodeIpnsRoundVGaNormal(cgaBlade);
        var v = point - center;

        // Projecting onto the normal isolates the perpendicular component natively
        var vPerp = vgaNormal.ProjectVector(v);
        var vParallelSq = 0.0;

        // O(N) allocation-free extraction of parallel squared length
        if (v is DenseVector dv && vPerp is DenseVector dp)
        {
            var vVals = dv.Values;
            var pVals = dp.Values;
            for (var i = 0; i < vVals.Length; i++)
            {
                var diff = vVals[i] - pVals[i];
                vParallelSq += diff * diff;
            }
        }
        else
        {
            for (var i = 0; i < v.Count; i++)
            {
                var diff = v[i] - vPerp[i];
                vParallelSq += diff * diff;
            }
        }

        var dParallel = Math.Sqrt(vParallelSq);
        var dPerpSq = vPerp.DotProduct(vPerp);

        var distToBoundary = dParallel - radius;

        return Math.Sqrt(dPerpSq + distToBoundary * distToBoundary);
    }

    // =====================================================================
    // Supporting Simplex
    // =====================================================================

    public RealVector[] DecodeOpnsFlatSimplexPoints(CanonicalSubspace cgaBlade)
    {
        return DecodeOpnsFlat(cgaBlade).GetSupportingSimplexPoints();
    }

    public RealVector[] DecodeOpnsRoundSimplexPoints(CanonicalSubspace cgaBlade)
    {
        return DecodeOpnsRound(cgaBlade).GetSupportingSimplexPoints();
    }
    
    
    public RealVector[] DecodeIpnsFlatSimplexPoints(CanonicalSubspace cgaBlade)
    {
        return DecodeIpnsFlat(cgaBlade).GetSupportingSimplexPoints();
    }

    public RealVector[] DecodeIpnsRoundSimplexPoints(CanonicalSubspace cgaBlade)
    {
        return DecodeIpnsRound(cgaBlade).GetSupportingSimplexPoints();
    }

    // =====================================================================
    // Blade Conversion
    // =====================================================================

    public CanonicalSubspace OpnsDirectionToFlat(CanonicalSubspace cgaBlade, RealVector center)
    {
        var components = DecodeOpnsDirection(cgaBlade);

        return OpnsFlat(center, components.GetVGaAttitude());
    }
    
    public CanonicalSubspace OpnsDirectionToTangent(CanonicalSubspace cgaBlade, RealVector center)
    {
        var components = DecodeOpnsDirection(cgaBlade);

        return OpnsTangent(center, components.GetVGaAttitude());
    }

    public CanonicalSubspace OpnsDirectionToRound(CanonicalSubspace cgaBlade, RealVector center, double squaredRadius)
    {
        var components = DecodeOpnsDirection(cgaBlade);

        return OpnsRound(center, components.GetVGaAttitude(), squaredRadius);
    }

    
    public CanonicalSubspace OpnsFlatToDirection(CanonicalSubspace cgaBlade)
    {
        var attitude = DecodeOpnsFlatVGaAttitude(cgaBlade);
        
        return OpnsDirection(attitude);
    }

    public CanonicalSubspace OpnsFlatToTangent(CanonicalSubspace cgaBlade, RealVector? probePoint = null)
    {
        var components = DecodeOpnsFlat(cgaBlade, probePoint);
        
        return components.GetOpnsTangentBlade();
    }

    public CanonicalSubspace OpnsFlatToRound(CanonicalSubspace cgaBlade, double squaredRadius, RealVector? probePoint = null)
    {
        var components = DecodeOpnsFlat(cgaBlade, probePoint);
        
        return OpnsRound(components.Center, components.GetVGaAttitude(), squaredRadius);
    }

    
    public CanonicalSubspace OpnsTangentToDirection(CanonicalSubspace cgaBlade)
    {
        var attitude = DecodeOpnsTangentVGaAttitude(cgaBlade);
        
        return OpnsDirection(attitude);
    }

    public CanonicalSubspace OpnsTangentToFlat(CanonicalSubspace cgaBlade)
    {
        var components = DecodeOpnsTangent(cgaBlade);
        
        return components.GetOpnsFlatBlade();
    }

    public CanonicalSubspace OpnsTangentToRound(CanonicalSubspace cgaBlade, double squaredRadius)
    {
        var components = DecodeOpnsTangent(cgaBlade);
        
        return OpnsRound(components.Center, components.GetVGaAttitude(), squaredRadius);
    }

    
    public CanonicalSubspace OpnsRoundToDirection(CanonicalSubspace cgaBlade)
    {
        var attitude = DecodeOpnsRoundVGaAttitude(cgaBlade);
        
        return OpnsDirection(attitude);
    }

    public CanonicalSubspace OpnsRoundToFlat(CanonicalSubspace cgaBlade)
    {
        var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);

        return OpnsFlat(DecodeRoundCenterCore(cgaBlade, b), GetCGaEuclideanPart(b));
    }

    public CanonicalSubspace OpnsRoundToTangent(CanonicalSubspace cgaBlade)
    {
        var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);

        return OpnsTangent(DecodeRoundCenterCore(cgaBlade, b), GetCGaEuclideanPart(b));
    }

    
    public CanonicalSubspace IpnsDirectionToFlat(CanonicalSubspace cgaBlade, RealVector center)
    {
        var components = DecodeIpnsDirection(cgaBlade);

        return IpnsFlat(center, components.GetVGaAttitude());
    }
    
    public CanonicalSubspace IpnsDirectionToTangent(CanonicalSubspace cgaBlade, RealVector center)
    {
        var components = DecodeIpnsDirection(cgaBlade);

        return IpnsTangent(center, components.GetVGaAttitude());
    }

    public CanonicalSubspace IpnsDirectionToRound(CanonicalSubspace cgaBlade, RealVector center, double squaredRadius)
    {
        var components = DecodeIpnsDirection(cgaBlade);

        return IpnsRound(center, components.GetVGaAttitude(), squaredRadius);
    }

    
    public CanonicalSubspace IpnsFlatToDirection(CanonicalSubspace cgaBlade)
    {
        var attitude = DecodeIpnsFlatVGaAttitude(cgaBlade);
        
        return IpnsDirection(attitude);
    }

    public CanonicalSubspace IpnsFlatToTangent(CanonicalSubspace cgaBlade, RealVector? probePoint = null)
    {
        var components = DecodeIpnsFlat(cgaBlade, probePoint);
        
        return components.GetIpnsTangentBlade();
    }

    public CanonicalSubspace IpnsFlatToRound(CanonicalSubspace cgaBlade, double squaredRadius, RealVector? probePoint = null)
    {
        var components = DecodeIpnsFlat(cgaBlade, probePoint);
        
        return IpnsRound(components.Center, components.GetVGaAttitude(), squaredRadius);
    }

    
    public CanonicalSubspace IpnsTangentToDirection(CanonicalSubspace cgaBlade)
    {
        var attitude = DecodeIpnsTangentVGaAttitude(cgaBlade);
        
        return IpnsDirection(attitude);
    }

    public CanonicalSubspace IpnsTangentToFlat(CanonicalSubspace cgaBlade)
    {
        var components = DecodeIpnsTangent(cgaBlade);
        
        return components.GetIpnsFlatBlade();
    }

    public CanonicalSubspace IpnsTangentToRound(CanonicalSubspace cgaBlade, double squaredRadius)
    {
        var components = DecodeIpnsTangent(cgaBlade);
        
        return IpnsRound(components.Center, components.GetVGaAttitude(), squaredRadius);
    }

    
    public CanonicalSubspace IpnsRoundToDirection(CanonicalSubspace cgaBlade)
    {
        var attitude = DecodeIpnsRoundVGaAttitude(cgaBlade);
        
        return IpnsDirection(attitude);
    }

    public CanonicalSubspace IpnsRoundToFlat(CanonicalSubspace cgaBlade)
    {
        var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);

        return IpnsFlat(DecodeRoundCenterCore(cgaBlade, b), IpnsRoundAttitudeFromContraction(b));
    }

    public CanonicalSubspace IpnsRoundToTangent(CanonicalSubspace cgaBlade)
    {
        var b = cgaBlade.VectorLeftContraction(_cgaEiNegVector);

        return IpnsTangent(DecodeRoundCenterCore(cgaBlade, b), IpnsRoundAttitudeFromContraction(b));
    }

    // =====================================================================
    // Normalize
    // =====================================================================

    public CanonicalSubspace NormalizeOpnsDirection(CanonicalSubspace cgaBlade)
    {
        var weight = DecodeOpnsDirectionWeight(cgaBlade);
        return weight.IsNearZero(Tolerances.Zero) 
            ? cgaBlade 
            : cgaBlade.Divide(weight);
    }
    
    public CanonicalSubspace NormalizeOpnsFlat(CanonicalSubspace cgaBlade)
    {
        var weight = DecodeOpnsFlatWeight(cgaBlade);
        return weight.IsNearZero(Tolerances.Zero) 
            ? cgaBlade 
            : cgaBlade.Divide(weight);
    }

    public CanonicalSubspace NormalizeOpnsTangent(CanonicalSubspace cgaBlade)
    {
        var weight = DecodeOpnsTangentWeight(cgaBlade);
        return weight.IsNearZero(Tolerances.Zero) 
            ? cgaBlade 
            : cgaBlade.Divide(weight);
    }

    public CanonicalSubspace NormalizeOpnsRound(CanonicalSubspace cgaBlade)
    {
        var weight = DecodeOpnsRoundWeight(cgaBlade);
        return weight.IsNearZero(Tolerances.Zero) 
            ? cgaBlade 
            : cgaBlade.Divide(weight);
    }

    public CanonicalSubspace NormalizeOpnsBlade(CanonicalSubspace cgaBlade)
    {
        var weight = DecodeOpnsBladeWeight(cgaBlade);
        return weight.IsNearZero(Tolerances.Zero) 
            ? cgaBlade 
            : cgaBlade.Divide(weight);
    }
    
    
    public CanonicalSubspace NormalizeIpnsDirection(CanonicalSubspace cgaBlade)
    {
        var weight = DecodeIpnsDirectionWeight(cgaBlade);
        return weight.IsNearZero(Tolerances.Zero) 
            ? cgaBlade 
            : cgaBlade.Divide(weight);
    }
    
    public CanonicalSubspace NormalizeIpnsFlat(CanonicalSubspace cgaBlade)
    {
        var weight = DecodeIpnsFlatWeight(cgaBlade);
        return weight.IsNearZero(Tolerances.Zero) 
            ? cgaBlade 
            : cgaBlade.Divide(weight);
    }

    public CanonicalSubspace NormalizeIpnsTangent(CanonicalSubspace cgaBlade)
    {
        var weight = DecodeIpnsTangentWeight(cgaBlade);
        return weight.IsNearZero(Tolerances.Zero) 
            ? cgaBlade 
            : cgaBlade.Divide(weight);
    }

    public CanonicalSubspace NormalizeIpnsRound(CanonicalSubspace cgaBlade)
    {
        var weight = DecodeIpnsRoundWeight(cgaBlade);
        return weight.IsNearZero(Tolerances.Zero) 
            ? cgaBlade 
            : cgaBlade.Divide(weight);
    }

    public CanonicalSubspace NormalizeIpnsBlade(CanonicalSubspace cgaBlade)
    {
        var weight = DecodeIpnsBladeWeight(cgaBlade);
        return weight.IsNearZero(Tolerances.Zero) 
            ? cgaBlade 
            : cgaBlade.Divide(weight);
    }

    
    public CanonicalSubspace NormalizeDirection(CanonicalSubspace cgaBlade)
    {
        var weight = DecodeDirectionWeight(cgaBlade);
        return weight.IsNearZero(Tolerances.Zero) 
            ? cgaBlade 
            : cgaBlade.Divide(weight);
    }
    
    public CanonicalSubspace NormalizeFlat(CanonicalSubspace cgaBlade)
    {
        var weight = DecodeFlatWeight(cgaBlade);
        return weight.IsNearZero(Tolerances.Zero) 
            ? cgaBlade 
            : cgaBlade.Divide(weight);
    }

    public CanonicalSubspace NormalizeTangent(CanonicalSubspace cgaBlade)
    {
        var weight = DecodeTangentWeight(cgaBlade);
        return weight.IsNearZero(Tolerances.Zero) 
            ? cgaBlade 
            : cgaBlade.Divide(weight);
    }

    public CanonicalSubspace NormalizeRound(CanonicalSubspace cgaBlade)
    {
        var weight = DecodeRoundWeight(cgaBlade);
        return weight.IsNearZero(Tolerances.Zero) 
            ? cgaBlade 
            : cgaBlade.Divide(weight);
    }

    public CanonicalSubspace NormalizeBlade(CanonicalSubspace cgaBlade)
    {
        var weight = DecodeBladeWeight(cgaBlade);
        return weight.IsNearZero(Tolerances.Zero) 
            ? cgaBlade 
            : cgaBlade.Divide(weight);
    }

    // =====================================================================
    // INTERNAL HELPERS
    // =====================================================================

    /// <summary>
    /// ∞ ∧ X = 0  ⇔  e_∞ lies in span(X). Because the stored basis Q is Euclidean-orthonormal, this is the relative
    /// residual ‖ê_∞ − QQᵀê_∞‖ (ê_∞ = e_∞/√2), which is independent of the blade weight. A zero blade is treated as
    /// satisfying both ∞-tests.
    /// </summary>
    private bool IsEiWedgeZero(CanonicalSubspace cgaBlade)
    {
        var dim = MinkowskiSpaceBase.Dimensions;
        var k = cgaBlade.SubspaceDimensions;

        if (k >= dim || cgaBlade.Weight == 0.0) return true;
        if (k == 0) return false;

        var q = cgaBlade.BasisValues;
        var ep = _ePlusIndex;
        var em = _eMinusIndex;

        // Residual r = e_∞ − Q(Qᵀe_∞). Forming r explicitly avoids the cancellation of ‖e_∞‖² − ‖Qᵀe_∞‖².
        Span<double> r = dim <= 256 ? stackalloc double[dim] : new double[dim];
        r.Clear();
        r[ep] = 1.0;
        r[em] = 1.0;

        for (var j = 0; j < k; j++)
        {
            var offset = j * dim;
            var c = q[offset + ep] + q[offset + em]; // Euclidean qⱼᵀe_∞
            if (c == 0.0) continue;

            for (var i = 0; i < dim; i++)
                r[i] -= c * q[offset + i];
        }

        var residualSq = 0.0;
        for (var i = 0; i < dim; i++)
            residualSq += r[i] * r[i];

        return Math.Sqrt(residualSq) <= Tolerances.Geometric * Math.Sqrt(2.0);
    }

    /// <summary>
    /// ∞ ⌋ X = 0  ⇔  e_∞ is metric-orthogonal to span(X)  ⇔  QᵀMe_∞ = 0. Since v⌋X = w·‖QᵀMv‖·(unit blade), the ratio
    /// ‖QᵀMê_∞‖ is the weight-free measure of the contraction. With η₊ = +1 and η₋ = −1, ⟨qⱼ, e_∞⟩ = qⱼ₊ − qⱼ₋.
    /// </summary>
    private bool IsEiContractionZero(CanonicalSubspace cgaBlade)
    {
        var dim = MinkowskiSpaceBase.Dimensions;
        var k = cgaBlade.SubspaceDimensions;

        if (k == 0 || cgaBlade.Weight == 0.0) return true;

        var q = cgaBlade.BasisValues;
        var ep = _ePlusIndex;
        var em = _eMinusIndex;

        var sumSq = 0.0;
        for (var j = 0; j < k; j++)
        {
            var offset = j * dim;
            var c = q[offset + ep] - q[offset + em];
            sumSq += c * c;
        }

        return Math.Sqrt(sumSq) <= Tolerances.Geometric * Math.Sqrt(2.0);
    }

    /// <summary>
    /// Normal 1-blade of an IPNS hyperplane vector s = n + δe_∞ (weighted), oriented like DecodeIpnsFlatVGaNormal.
    /// </summary>
    private EuclideanSubspace IpnsHyperPlaneVGaNormalCore(RealVector sVector)
    {
        var n = EuclideanSpaceBase.Dimensions;
        var dir = new DenseVector(n);
        var dirVals = dir.Values;

        for (var i = 0; i < n; i++)
            dirVals[i] = sVector[i];

        var sign = (n - 1).IsEven() ? -1d : 1d;
        var normal = EuclideanSpaceBase.Vector(dir, sign);

        if (normal.SubspaceDimensions != 1)
            throw new InvalidOperationException("Degenerate hyperplane: zero Euclidean normal component.");

        return normal;
    }

    /// <summary>
    /// Foot point of an IPNS hyperplane s = n + δe_∞ (plane n·x = δ): the point closest to the origin, or to
    /// <paramref name="probePoint"/> when given, computed as q − ((n·q − δ)/|n|²)·n. Guards the |n| → 0 case that the old
    /// probe path divided by.
    /// </summary>
    private DenseVector IpnsHyperPlaneCenterCore(RealVector sVector, RealVector? probePoint)
    {
        var n = EuclideanSpaceBase.Dimensions;
        var s = sVector as DenseVector ?? DenseVector.OfVector(sVector);
        var sv = s.Values;

        var nNormSq = 0.0;
        for (var i = 0; i < n; i++)
            nNormSq += sv[i] * sv[i];

        var delta = 0.5 * (sv[_ePlusIndex] + sv[_eMinusIndex]);

        if (!(Math.Sqrt(nNormSq) > Tolerances.Zero * Math.Max(1.0, Math.Abs(delta))))
            throw new InvalidOperationException("Degenerate hyperplane: zero Euclidean normal component.");

        var center = new DenseVector(n);
        var c = center.Values;

        if (probePoint is null)
        {
            var f = delta / nNormSq;
            for (var i = 0; i < n; i++)
                c[i] = f * sv[i];

            return center;
        }

        if (probePoint.Count != n)
            throw new ArgumentException($"Probe point dimension must be {n}.", nameof(probePoint));

        var nDotQ = 0.0;
        for (var i = 0; i < n; i++)
            nDotQ += sv[i] * probePoint[i];

        var g = (nDotQ - delta) / nNormSq;
        for (var i = 0; i < n; i++)
            c[i] = probePoint[i] - g * sv[i];

        return center;
    }

    /// <summary>
    /// ρ² = ±(−1)^k·X² / (∞⌋X)²: + for OPNS (direct) rounds, − for IPNS (dual) rounds (Dorst et al., Table 14.1).
    /// </summary>
    private static double DecodeRoundSquaredRadiusCore(CanonicalSubspace cgaBlade, CanonicalSubspace b, bool isIpns)
    {
        var bSquared = b.Squared();
        if (!(Math.Abs(bSquared) > 0.0) || !double.IsFinite(bSquared))
            throw new InvalidOperationException("Degenerate round: ∞⌋X vanishes.");

        var sign = cgaBlade.Grade.GradeInvolutionIsNegativeOfGrade() ? -1d : 1d;
        if (isIpns) sign = -sign;

        return sign * cgaBlade.Squared() / bSquared;
    }

    /// <summary>
    /// Attitude of an IPNS round from b = −∞⌋X (same convention as DecodeIpnsRound / DecodeIpnsRoundVGaNormal).
    /// </summary>
    private EuclideanSubspace IpnsRoundAttitudeFromContraction(CanonicalSubspace b)
    {
        var inversePseudoscalarWeight = MinkowskiSpaceBase.InversePseudoscalarWeight();
        var sign = (EuclideanSpaceBase.Dimensions & 2) - 1;

        return GetCGaEuclideanPart(b.Times(sign * inversePseudoscalarWeight)).GaUndual();
    }

    /// <summary>
    /// ‖QᵀM·P(x)‖ ≤ tol·‖P(x)‖ for the unit-weight conformal point P(x); independent of the blade weight.
    /// A scalar blade (grade 0) contains every point: x ⌋ s = 0 for any vector x.
    /// </summary>
    private bool IsPointMetricOrthogonalTo(CanonicalSubspace cgaBlade, RealVector point)
    {
        ArgumentNullException.ThrowIfNull(point);

        // The IPNS of a scalar is the whole space (x ⌋ s = 0 for every vector x).
        if (cgaBlade.SubspaceDimensions == 0)
            return true;

        var p = Point(point).ToVector();
        var cross = cgaBlade.GetMetricCrossVector(p);

        return cross.L2Norm() <= Tolerances.Geometric * p.L2Norm();
    }
    
    // -----------------------------------------------------------------------------------------------------------------
    //  NEW: relative threshold for the e_o coefficient of a homogeneous conformal vector
    // -----------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// Relative threshold for treating the e_o coefficient w of a homogeneous conformal vector v as zero:
    /// |w| ≤ 64·ε·‖v‖∞. It does not depend on the weight of v, unlike the previous absolute test |w| ≤ Zero,
    /// which rejected validly encoded blades with small weights and accepted badly conditioned ones with large weights.
    /// </summary>
    private const double OriginWeightRelativeTolerance = 64.0 * 2.220446049250313e-16;

    /// <summary>NEW. True when the e_o coefficient <paramref name="w"/> of <paramref name="v"/> is significant relative to v.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsOriginWeightSignificant(double w, RealVector v)
        => double.IsFinite(w) && Math.Abs(w) > OriginWeightRelativeTolerance * v.InfinityNorm();


    // -----------------------------------------------------------------------------------------------------------------
    //  Construction
    // -----------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// IPNS (dual) hypersphere σ = w·(c + e_o + ½(|c|² − ρ²)·e_∞), the set of points X with X·σ = 0. For a unit weight
    /// X·σ = −½(|x − c|² − ρ²), which is positive inside the sphere.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Fix: the weight was negated when the conformal dimension was even. The intent was to match the dual of the OPNS
    /// sphere, but that dual is −(c + e_o + …) in every dimension, so the flip was wrong for odd Euclidean dimensions and
    /// the orientation of the result depended on the dimension. The vector is now always the documented formula, which
    /// follows the same convention as <see cref="IpnsHyperPlane"/> (π = n + δe_∞).
    /// </para>
    /// <para>
    /// In every dimension, IpnsHyperSphere(c, ρ², w) = −IpnsRound(c, I_E, ρ², w) = −(OpnsRound(c, I_E, ρ², w))*.
    /// In 3D (conformal dimension 5) the result is unchanged.
    /// </para>
    /// </remarks>
    public CanonicalSubspace IpnsHyperSphere(RealVector p, double squaredRadius, double weight = 1d)
    {
        ArgumentNullException.ThrowIfNull(p);

        var dim = MinkowskiSpaceBase.Dimensions;
        var nEuclid = dim - 2;

        if (p.Count != nEuclid)
            throw new ArgumentException($"Point dimension must be {nEuclid} to match the Euclidean subspace of this Minkowski space.", nameof(p));

        if (!double.IsFinite(squaredRadius))
            throw new ArgumentException("Squared radius must be finite.", nameof(squaredRadius));

        var vec = new DenseVector(dim);
        WriteIpnsSphereToSpan(vec.Values, 0, AsReadOnlySpan(p), squaredRadius, dim);

        return MinkowskiSpaceBase.Vector(vec, weight);
    }


    // -----------------------------------------------------------------------------------------------------------------
    //  Versors
    // -----------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// Dilation x ↦ c + α·(x − c) about an arbitrary center, as reflections in two concentric spheres: radius² = 1 is
    /// applied first, then radius² = α.
    /// </summary>
    /// <remarks>
    /// Fix: the columns were in the opposite order (radius² = α applied first), which produced the dilation by 1/α.
    /// The pair is now written by <see cref="WriteDilationReflectionPair"/>, the same helper that the
    /// EuclideanSimilitude embedding and <see cref="ScaledRigidBodyMotion"/> use.
    /// </remarks>
    /// <param name="alpha">The uniform scale factor (positive and finite).</param>
    /// <param name="euclideanCenter">The center of dilation.</param>
    public CanonicalSimilitude Dilation(double alpha, RealVector euclideanCenter)
    {
        ArgumentNullException.ThrowIfNull(euclideanCenter);

        if (!(alpha > 0.0) || !double.IsFinite(alpha))
            throw new ArgumentException("Scale must be positive and finite.", nameof(alpha));

        var dim = MinkowskiSpaceBase.Dimensions;
        var n = dim - 2;

        if (euclideanCenter.Count != n)
            throw new ArgumentException($"Center dimension must be {n}.", nameof(euclideanCenter));

        if (Math.Abs(alpha - 1.0) < Tolerances.Geometric)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(dim, 0));

        var normalsMatrix = new DenseMatrix(dim, 2);
        WriteDilationReflectionPair(normalsMatrix.Values, 0, dim, AsReadOnlySpan(euclideanCenter), alpha);

        return new CanonicalSimilitude(MinkowskiSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Right-handed rotation about an axis through the origin in 3D, from a quaternion q = (cos θ/2, sin θ/2·â).
    /// Non-unit quaternions are accepted; q and −q give the same rotation.
    /// </summary>
    /// <remarks>
    /// The axis and angle are read directly from q (θ = 2·atan2(|v|, w), â = v/|v|), and the versor is the minimal pair
    /// of reflections from <see cref="EuclideanRotation3D"/>. The old path built the 5×5 isometry matrix and factorised
    /// it with Householder reflections, which costs more, can return more than two reflections, and fails the isometry
    /// test for quaternions that are only approximately unit.
    /// </remarks>
    public CanonicalSimilitude EuclideanRotationFromQuaternion3D(LinFloat64Quaternion quaternion)
    {
        if (MinkowskiSpaceBase.Dimensions - 2 != 3)
            throw new InvalidOperationException("This method is only valid for 3D Euclidean spaces.");

        double w = quaternion.Scalar;
        double x = quaternion.ScalarI;
        double y = quaternion.ScalarJ;
        double z = quaternion.ScalarK;

        if (!double.IsFinite(w) || !double.IsFinite(x) || !double.IsFinite(y) || !double.IsFinite(z))
            throw new ArgumentException("Quaternion components must be finite.", nameof(quaternion));

        var vNorm = Math.Sqrt(x * x + y * y + z * z);
        var qNorm = Math.Sqrt(w * w + vNorm * vNorm);

        if (!(qNorm > Tolerances.Zero))
            throw new ArgumentException("Quaternion cannot be zero.", nameof(quaternion));

        // A pure scalar quaternion is the identity rotation.
        if (vNorm == 0.0)
            return MinkowskiSpaceBase.Similitude(new DenseMatrix(MinkowskiSpaceBase.Dimensions, 0));

        // atan2 keeps small angles accurate (no acos of a value near 1).
        var radians = 2.0 * Math.Atan2(vNorm, w);
        var axis = LinFloat64Vector3D.Create(x / vNorm, y / vNorm, z / vNorm);

        return EuclideanRotation3D(axis, LinFloat64PolarAngle.FromRadians(radians));
    }

    /// <summary>
    /// Pure Euclidean rotations about the origin are the same versor in CGA and in its PGA subalgebra
    /// (Hrdina et al. 2021, Prop. 3.5), so this delegates to <see cref="EuclideanRotationFromQuaternion3D"/>.
    /// </summary>
    public CanonicalSimilitude PGaEuclideanRotationFromQuaternion3D(LinFloat64Quaternion quaternion)
        => EuclideanRotationFromQuaternion3D(quaternion);


    // -----------------------------------------------------------------------------------------------------------------
    //  Classification
    // -----------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// True for an IPNS hyperplane (grade 1, ∞⌋X = 0, ∞∧X ≠ 0) or an OPNS hyperplane (grade N−1, ∞∧X = 0, ∞⌋X ≠ 0).
    /// </summary>
    /// <remarks>Fix: directions passed the test (e.g. e_∞ itself), because only one of the two ∞-conditions was checked.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsHyperPlane(CanonicalSubspace cgaBlade)
    {
        var k = cgaBlade.SubspaceDimensions;

        if (k == 1)
            return IsEiContractionZero(cgaBlade) && !IsEiWedgeZero(cgaBlade);

        if (k == MinkowskiSpaceBase.Dimensions - 1)
            return IsEiWedgeZero(cgaBlade) && !IsEiContractionZero(cgaBlade);

        return false;
    }


    // -----------------------------------------------------------------------------------------------------------------
    //  IPNS hypersphere decoders (shared core)
    // -----------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// NEW. Decodes σ = w·(c + e_o + β·e_∞): w = σ₋ − σ₊, c = σ_E / w, and ρ² = |c|² − 2β = |c|² − (σ₊ + σ₋)/w.
    /// Returns false when w is not significant relative to σ (σ is a hyperplane or a direction).
    /// </summary>
    /// <remarks>
    /// The old code computed ρ² = |c|² + v₊² − v₋², whose two squares are each ≈ β²; for a sphere at distance R from the
    /// origin this loses about R⁴·ε (ρ² = 2 decoded as 0 at R = 10⁶). The sum form loses only about R²·ε, which is the
    /// accuracy that the homogeneous representation itself allows.
    /// </remarks>
    private bool TryDecodeIpnsHyperSphereCore(RealVector sVector, out double w, out DenseVector center, out double squaredRadius)
    {
        var n = EuclideanSpaceBase.Dimensions;
        var s = sVector is DenseVector dense ? dense.Values : sVector.ToArray();

        var sPlus = s[_ePlusIndex];
        var sMinus = s[_eMinusIndex];
        w = sMinus - sPlus;

        center = new DenseVector(n);
        squaredRadius = 0.0;

        if (!IsOriginWeightSignificant(w, sVector))
            return false;

        var scale = 1.0 / w;
        var c = center.Values;
        var cSq = 0.0;

        for (var i = 0; i < n; i++)
        {
            var ci = s[i] * scale;
            c[i] = ci;
            cSq += ci * ci;
        }

        var rSq = cSq - (sPlus + sMinus) * scale;

        // Clamp only rounding noise, relative to the magnitude that cancelled; true negatives (imaginary spheres) remain.
        squaredRadius = Math.Abs(rSq) <= Tolerances.Zero * Math.Max(1.0, cSq) ? 0.0 : rSq;
        return true;
    }

    public CanonicalCGaBladeComponents DecodeIpnsHyperSphere(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsPointOrHyperSphere(cgaBlade));

        if (!TryDecodeIpnsHyperSphereCore(cgaBlade.ToVector(), out var w, out var center, out var squaredRadius))
            throw new InvalidOperationException("Degenerate hypersphere: its e_o coefficient is zero.");

        // Same weighted attitude as DecodeIpnsHyperSphereVGaAttitude and DecodeIpnsRound (−w·I_E).
        var vgaAttitude = EuclideanSpaceBase.Pseudoscalar(-w);

        // A zero-radius sphere is a point, which GetIpnsBladeKind classifies as a Tangent.
        return squaredRadius == 0.0
            ? CanonicalCGaBladeComponents.TangentFromAttitude(this, vgaAttitude, center)
            : CanonicalCGaBladeComponents.RoundFromAttitude(this, vgaAttitude, center, squaredRadius);
    }

    public RealVector DecodeIpnsHyperSphereCenter(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsPointOrHyperSphere(cgaBlade));

        if (!TryDecodeIpnsHyperSphereCore(cgaBlade.ToVector(), out _, out var center, out _))
            throw new InvalidOperationException("Degenerate hypersphere: cannot extract center from zero weight.");

        return center;
    }

    public (double Weight, RealVector Center) DecodeIpnsHyperSphereWeightAndCenter(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsPointOrHyperSphere(cgaBlade));

        if (!TryDecodeIpnsHyperSphereCore(cgaBlade.ToVector(), out var w, out var center, out _))
            throw new InvalidOperationException("Degenerate hypersphere: weight is zero.");

        return (Math.Abs(w), center);
    }

    public (RealVector Center, double SquaredRadius) DecodeIpnsHyperSphereCenterAndSquaredRadius(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsPointOrHyperSphere(cgaBlade));

        if (!TryDecodeIpnsHyperSphereCore(cgaBlade.ToVector(), out _, out var center, out var squaredRadius))
            throw new InvalidOperationException("Degenerate hypersphere: weight is zero.");

        return (center, squaredRadius);
    }

    public double DecodeIpnsHyperSphereSquaredRadius(CanonicalSubspace cgaBlade)
    {
        Debug.Assert(IsIpnsPointOrHyperSphere(cgaBlade));

        // A blade with no e_o component is a hyperplane; its radius is reported as 0, as before.
        return TryDecodeIpnsHyperSphereCore(cgaBlade.ToVector(), out _, out _, out var squaredRadius)
            ? squaredRadius
            : 0.0;
    }


    // -----------------------------------------------------------------------------------------------------------------
    //  Internal helpers
    // -----------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// Euclidean center of a round or tangent blade X (OPNS or IPNS), as X ⌊ b⁻¹ with b = −∞⌋X.
    /// </summary>
    /// <remarks>
    /// <para>
    /// For X = S ∧ T_c[E] (OPNS round, S = c + e_o + ½(|c|² + ρ²)e_∞), and likewise for IPNS rounds and for tangents, b is
    /// ±T_c[E], and S·T_c[e] = 0, so X ⌊ b⁻¹ = ±S. Its e_o-normalised Euclidean part is the center, for every radius.
    /// </para>
    /// <para>
    /// Fix: non-null rounds used the reflection of e_∞ in X, which inverts the metric Gram matrix of X. That matrix
    /// becomes singular as ρ → 0 (condition number ≈ |P|²/ρ²), so small rounds lost accuracy (center error 10⁻⁵ at
    /// ρ = 10⁻⁷, |c| ≈ 9), and the switch to the null branch depended on the IsNull() eigen-decomposition. X ⌊ b⁻¹ only
    /// inverts b, whose metric Gram matrix is the Euclidean Gram matrix of E, so it is well conditioned for all radii,
    /// and the eigen-decomposition is no longer needed.
    /// </para>
    /// </remarks>
    /// <param name="cgaBlade">The round or tangent.</param>
    /// <param name="b">−∞⌋X if already computed; otherwise null.</param>
    private RealVector DecodeRoundCenterCore(CanonicalSubspace cgaBlade, CanonicalSubspace? b)
    {
        b ??= cgaBlade.VectorLeftContraction(_cgaEiNegVector);

        var cgaCenter = cgaBlade.GaRcp(b.GaInverse());
        if (cgaCenter.SubspaceDimensions != 1)
            throw new InvalidOperationException("Degenerate round: X ⌊ (∞⌋X)⁻¹ is not a vector.");

        var v = cgaCenter.ToVector();
        return ExtractEuclideanPoint(v, v[_eMinusIndex] - v[_ePlusIndex]);
    }

    /// <summary>
    /// Euclidean point x = v_E / w of a homogeneous conformal vector v with e_o coefficient w.
    /// </summary>
    /// <remarks>Fix: the zero test was absolute (|w| ≤ Zero), so it depended on the weight of v. It is now relative to ‖v‖∞.</remarks>
    private RealVector ExtractEuclideanPoint(RealVector v, double w)
    {
        if (!IsOriginWeightSignificant(w, v))
            throw new InvalidOperationException("CGA element is a pure direction with no center.");

        var n = EuclideanSpaceBase.Dimensions;
        var center = new DenseVector(n);
        var cValues = center.Values;
        var scale = 1.0 / w;

        if (v is DenseVector dv)
        {
            var vValues = dv.Values;
            for (var i = 0; i < n; i++)
                cValues[i] = vValues[i] * scale;
        }
        else
        {
            for (var i = 0; i < n; i++)
                cValues[i] = v[i] * scale;
        }

        return center;
    }

    /// <summary>
    /// Unit normal of a hyperplane given as an (n−1)-blade, or (when n ≠ 2) as a 1-blade holding the normal.
    /// </summary>
    /// <remarks>
    /// Fix: the (n−1)-blade branch used <c>GetEuclideanOrientedHyperplaneNormal()</c> (the Hodge complement), which is
    /// (−1)^(n−1)·n̂ for H = n̂.GaUndual(). In even dimensions it therefore returned −n̂, so CircleReflection and
    /// CircularRotation used the plane −n̂·x = δ instead of n̂·x = δ. The normal is now H.GaDual(), the inverse of
    /// GaUndual and the same convention as <see cref="CanonicalCGaBladeComponents.GetVGaNormal"/>.
    /// </remarks>
    private double[] GetPlaneUnitNormal(EuclideanSubspace plane)
    {
        ArgumentNullException.ThrowIfNull(plane);

        var n = EuclideanSpaceBase.Dimensions;
        if (plane.SpaceDimensions != n)
            throw new ArgumentException($"Plane ambient dimension must be {n}.", nameof(plane));

        if (plane.Weight == 0.0)
            throw new ArgumentException("Plane blade has zero weight.", nameof(plane));

        RealVector normal;
        if (plane.SubspaceDimensions == n - 1)
            normal = plane.GaDual().ToVector();
        else if (plane.SubspaceDimensions == 1)
            normal = plane.ToVector();
        else
            throw new ArgumentException("Expected a hyperplane (grade n−1) or its normal (grade 1).", nameof(plane));

        var norm = normal.L2Norm();
        if (!(norm > Tolerances.Zero))
            throw new ArgumentException("Plane normal is degenerate.", nameof(plane));

        var result = new double[n];
        for (var i = 0; i < n; i++)
            result[i] = normal[i] / norm;

        return result;
    }
}