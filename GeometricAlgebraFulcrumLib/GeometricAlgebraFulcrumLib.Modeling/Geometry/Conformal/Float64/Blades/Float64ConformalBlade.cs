using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Decoding;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Visualizer;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
//using Float64ConformalBladeDecoder = GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Decoding.Float64ConformalBladeDecoder;


namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;

using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

/// <summary>
/// This class is a CGA Blade that can be used to encode:
/// - Euclidean subspaces (scalars, vectors, 2-blades, etc.)
/// - Euclidean Projective GA flats (points, lines, planes, etc.)
///   (see paper Projective Geometric Algebra as a Subalgebra of Conformal Geometric algebra)
/// - Conformal GA Directions, Tangents, Flats, and Round (see chapter 14 in Geometric Algebra for Computer Science)
/// </summary>
public sealed partial record Float64ConformalBlade
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade operator -(Float64ConformalBlade blade)
    {
        return blade.Negative();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade operator +(Float64ConformalBlade blade1, CanonicalSubspace blade2)
    {
        return blade1.Add(blade2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade operator +(CanonicalSubspace blade1, Float64ConformalBlade blade2)
    {
        return blade2.Add(blade1);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade operator +(Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return blade1.Add(blade2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade operator -(Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return blade1.Subtract(blade2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade operator *(double scalar, Float64ConformalBlade blade)
    {
        return blade.Times(scalar);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade operator *(Float64ConformalBlade blade, double scalar)
    {
        return blade.Times(scalar);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade operator /(Float64ConformalBlade blade, double scalar)
    {
        return blade.Divide(scalar);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade operator /(double scalar, Float64ConformalBlade blade)
    {
        return blade.Inverse().Times(scalar);
    }


    public Float64ConformalSpace GeometricSpace { get; }

    public CanonicalSubspace MinkowskiSubspaceBase { get; }

    public QuadraticSpaceBasisSpecs BasisSpecs
        => GeometricSpace.BasisSpecs;

    public NumericalLinearAlgebraTolerances Tolerances
        => GeometricSpace.Tolerances;

    public CanonicalQuadraticSpace MinkowskiSpaceBase
        => GeometricSpace.MinkowskiSpaceBase;

    public CanonicalCGaGeometricSpace SpaceDecoder 
        => GeometricSpace.SpaceDecoder;

    public CanonicalCGaGeometricSpace SpaceEncoder 
        => GeometricSpace.SpaceDecoder;

    public int VSpaceDimensions
        => GeometricSpace.VSpaceDimensions;

    public int Grade
        => MinkowskiSubspaceBase.Grade;

    public Float64ConformalVisualizer Visualizer
        => GeometricSpace switch
        {
            Float64ConformalSpace4D space => space.Visualizer,
            Float64ConformalSpace5D space => space.Visualizer,
            _ => throw new InvalidOperationException()
        };

    public double ScalarSubspaceValue
        => MinkowskiSubspaceBase.Grade == 0
            ? MinkowskiSubspaceBase.Weight 
            : throw new InvalidOperationException(); // 0d;

    public RealVector MinkowskiVector
    {
        get
        {
            field ??= MinkowskiSubspaceBase.Grade == 1
                ? MinkowskiSubspaceBase.ToVector()
                : throw new InvalidOperationException(); // RealVector.Build.Dense(VSpaceDimensions);

            return field;
        }
    }

    public RealVector this[int i]
        => MinkowskiSubspaceBase.BasisVector(i);

    public bool IsScalar
        => MinkowskiSubspaceBase.Grade == 0;

    public bool IsVector
        => MinkowskiSubspaceBase.Grade == 1;

    public bool IsBivector
        => MinkowskiSubspaceBase.Grade == 2;

    public bool IsTrivector
        => MinkowskiSubspaceBase.Grade == 3;

    public bool IsPseudoVector
        => MinkowskiSubspaceBase.Grade == GeometricSpace.VSpaceDimensions - 1;

    public bool IsPseudoScalar
        => MinkowskiSubspaceBase.Grade == GeometricSpace.VSpaceDimensions;


    public Float64ConformalBladeDecoder Decode 
        => field ??= new Float64ConformalBladeDecoder(this);

    public Float64ConformalVGaDirectionBladeDecoder DecodeVGaDirection 
        => Decode.VGaDirection;
    
    public Float64ConformalPGaFlatBladeDecoder DecodePGaFlat
        => Decode.PGaFlat;
    
    public Float64ConformalIpnsDirectionBladeDecoder DecodeIpnsDirection 
        => Decode.IpnsDirection;
    
    public Float64ConformalIpnsTangentBladeDecoder DecodeIpnsTangent 
        => Decode.IpnsTangent;
    
    public Float64ConformalIpnsFlatBladeDecoder DecodeIpnsFlat 
        => Decode.IpnsFlat;
    
    public Float64ConformalIpnsRoundBladeDecoder DecodeIpnsRound 
        => Decode.IpnsRound;
    
    public Float64ConformalOpnsDirectionBladeDecoder DecodeOpnsDirection 
        => Decode.OpnsDirection;
    
    public Float64ConformalOpnsTangentBladeDecoder DecodeOpnsTangent 
        => Decode.OpnsTangent;
    
    public Float64ConformalOpnsFlatBladeDecoder DecodeOpnsFlat 
        => Decode.OpnsFlat;
    
    public Float64ConformalOpnsRoundBladeDecoder DecodeOpnsRound 
        => Decode.OpnsRound;


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Float64ConformalBlade(Float64ConformalSpace cgaGeometricSpace, RealVector kVector)
    {
        Debug.Assert(
            kVector.Count == cgaGeometricSpace.VSpaceDimensions
        );

        // This is to reduce some numerical errors by removing very small terms
        // relative to the max-magnitude scalar term of the k-vector
        MinkowskiSubspaceBase = cgaGeometricSpace.BaseSpaceBase.Vector(kVector);
        GeometricSpace = cgaGeometricSpace;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Float64ConformalBlade(Float64ConformalSpace cgaGeometricSpace, CanonicalSubspace subspaceBase)
    {
        Debug.Assert(
            subspaceBase.BaseSpace.IsSameMetric(cgaGeometricSpace.MinkowskiSpaceBase) &&
            cgaGeometricSpace.IsValidElement(subspaceBase)
        );

        // This is to reduce some numerical errors by removing very small terms
        // relative to the max-magnitude scalar term of the k-vector
        MinkowskiSubspaceBase = subspaceBase;
        GeometricSpace = cgaGeometricSpace;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out Float64ConformalSpace cgaGeometricSpace, out CanonicalSubspace subspaceBase)
    {
        cgaGeometricSpace = GeometricSpace;
        subspaceBase = MinkowskiSubspaceBase;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsZero()
    {
        return MinkowskiSubspaceBase.IsZero();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearZero()
    {
        return MinkowskiSubspaceBase.IsNearZero();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearEqual(Float64ConformalBlade blade2)
    {
        return MinkowskiSubspaceBase.SubtractSubspace(blade2.MinkowskiSubspaceBase).IsNearZero();
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double DecodeScalar()
    {
        return ScalarSubspaceValue;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade GetVGaPart(bool removeEi)
    {
        var internalKVector = removeEi 
            ? MinkowskiSubspaceBase.FactorOutVector(GeometricSpace.Ei.MinkowskiVector)
            : MinkowskiSubspaceBase;

        internalKVector = internalKVector.FilterBasisVectors(v =>
            v[VSpaceDimensions - 2].IsNearZero(Tolerances.Zero) &&
            v[VSpaceDimensions - 1].IsNearZero(Tolerances.Zero)
        );

        return new Float64ConformalBlade(GeometricSpace, internalKVector);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double VectorEoScalar()
    {
        return MinkowskiSubspaceBase.GetCGaVectorEoScalar();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double VectorEiScalar()
    {
        return MinkowskiSubspaceBase.GetCGaVectorEiScalar();
    }

    /// <summary>
    /// The Scalar Product of this blade with itself
    /// </summary>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double SpSquared()
    {
        return MinkowskiSubspaceBase.Squared();
    }

    /// <summary>
    /// The CGA Squared Norm of this blade (equal to blade.Sp(blade.Reverse))
    /// </summary>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double NormSquared()
    {
        return MinkowskiSubspaceBase.MagnitudeSquared();
    }

    /// <summary>
    /// The square root of the absolute value of the CGA Squared Norm of this blade
    /// </summary>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Norm()
    {
        return MinkowskiSubspaceBase.MagnitudeSquared().SqrtOfAbs();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Negative()
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.Negative()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Reverse()
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.GaReverse()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade GradeInvolution()
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.GaGradeInvolution()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade CliffordConjugate()
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.GaCliffordConjugate()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Inverse()
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.GaInverse()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Times(double scalar)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.Times(scalar)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Divide(double scalar)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.Times(1d / scalar)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade DivideByNorm()
    {
        var norm = MinkowskiSubspaceBase.Magnitude();

        return norm.IsNearZero()
            ? this
            : Divide(norm);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade SetNorm(double norm)
    {
        var oldNorm = Norm();

        return oldNorm.IsZero()
            ? this
            : Times(norm / oldNorm);
    }

    /// <summary>
    /// The EGA normal of this EGA blade (equal to blade.Inverse().Lcp(Ie))
    /// </summary>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade VGaNormal()
    {
        Debug.Assert(
            GeometricSpace.IsValidVGaElement(MinkowskiSubspaceBase)
        );

        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.GaInverse().GaLcp(GeometricSpace.Ie.MinkowskiSubspaceBase)
        );
    }

    /// <summary>
    /// The EGA un-normal of this EGA normal blade (equal to Ie.Rcp(blade.Inverse()))
    /// </summary>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade VGaUnNormal()
    {
        Debug.Assert(
            GeometricSpace.IsValidVGaElement(MinkowskiSubspaceBase)
        );

        return new Float64ConformalBlade(
            GeometricSpace,
            GeometricSpace.Ie.MinkowskiSubspaceBase.GaRcp(MinkowskiSubspaceBase.GaInverse())
        );
    }

    /// <summary>
    /// The EGA dual of this EGA blade (equal to blade.Lcp(Ie.Inverse()))
    /// </summary>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade VGaDual()
    {
        Debug.Assert(
            GeometricSpace.IsValidVGaElement(MinkowskiSubspaceBase)
        );

        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.GaDual()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace VGaDualKVector()
    {
        Debug.Assert(
            GeometricSpace.IsValidVGaElement(MinkowskiSubspaceBase)
        );

        return MinkowskiSubspaceBase.GaLcp(GeometricSpace.IeInv.MinkowskiSubspaceBase);
    }

    /// <summary>
    /// The EGA un-dual of this EGA blade (equal to blade.Lcp(Ie))
    /// </summary>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade VGaUnDual()
    {
        Debug.Assert(
            GeometricSpace.IsValidVGaElement(MinkowskiSubspaceBase)
        );

        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.GaLcp(GeometricSpace.Ie.MinkowskiSubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace VGaUnDualKVector()
    {
        Debug.Assert(
            GeometricSpace.IsValidVGaElement(MinkowskiSubspaceBase)
        );

        return MinkowskiSubspaceBase.GaLcp(GeometricSpace.Ie.MinkowskiSubspaceBase);
    }

    /// <summary>
    /// The Squared Norm of this PGA Blade (equal to blade.Sp(blade.CliffordConjugate()))
    /// </summary>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double PGaNormSquared()
    {
        Debug.Assert(IsPGaBlade());

        return MinkowskiSubspaceBase.InnerProduct(
            MinkowskiSubspaceBase.GaCliffordConjugate()
        );
    }

    /// <summary>
    /// The Squared Root of the Absolute Value of the Squared Norm of this PGA Blade
    /// </summary>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double PGaNorm()
    {
        return PGaNormSquared().SqrtOfAbs();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PGaNormalize()
    {
        return Divide(PGaNorm());
    }

    /// <summary>
    /// The PGA dual of this PGA Blade (equal to #[blade.Op(Ei).Lcp(Ic.Inverse())])
    /// </summary>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PGaDual()
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            PGaDualKVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace PGaDualKVector()
    {
        Debug.Assert(
            GeometricSpace.IsValidPGaElement(MinkowskiSubspaceBase)
        );

        // Also can be mv.Op(Ei).Lcp(Ic)
        return MinkowskiSubspaceBase
            .GaOp(GeometricSpace.Ei.MinkowskiSubspaceBase)
            .GaLcp(GeometricSpace.IcInv.MinkowskiSubspaceBase)
            .MapUsingCGaMusicalIsomorphism();
    }

    /// <summary>
    /// The PGA un-dual of this PGA Blade (equal to #[blade.Op(Ei).Lcp(Ic.Inverse())])
    /// </summary>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PGaUnDual()
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            PGaUnDualKVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace PGaUnDualKVector()
    {
        Debug.Assert(
            GeometricSpace.IsValidPGaElement(MinkowskiSubspaceBase)
        );

        // Also can be mv.Op(Ei).Lcp(Ic)
        return MinkowskiSubspaceBase
            .GaOp(GeometricSpace.Ei.MinkowskiSubspaceBase)
            .GaLcp(GeometricSpace.IcInv.MinkowskiSubspaceBase)
            .MapUsingCGaMusicalIsomorphism();
    }

    /// <summary>
    /// The CGA dual of this Blade
    /// </summary>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade CGaDual()
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.GaLcp(GeometricSpace.IcInv.MinkowskiSubspaceBase)
        );
    }

    /// <summary>
    /// The CGA un-dual of this Blade
    /// </summary>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade CGaUnDual()
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.GaLcp(GeometricSpace.Ic.MinkowskiSubspaceBase)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Add(CanonicalSubspace blade2)
    {
        if (MinkowskiSubspaceBase.Grade != blade2.Grade)
            throw new InvalidOperationException();

        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.AddSubspace(blade2)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Add(Float64ConformalBlade blade2)
    {
        if (MinkowskiSubspaceBase.Grade != blade2.MinkowskiSubspaceBase.Grade)
            throw new InvalidOperationException();

        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.AddSubspace(blade2.MinkowskiSubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Subtract(Float64ConformalBlade blade2)
    {
        if (MinkowskiSubspaceBase.Grade != blade2.MinkowskiSubspaceBase.Grade)
            throw new InvalidOperationException();

        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.SubtractSubspace(blade2.MinkowskiSubspaceBase)
        );
    }

    /// <summary>
    /// The scalar product of this blade with another
    /// </summary>
    /// <param name="blade2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Sp(Float64ConformalBlade blade2)
    {
        return MinkowskiSubspaceBase.InnerProduct(blade2.MinkowskiSubspaceBase);
    }

    /// <summary>
    /// The scalar product of this blade with another
    /// </summary>
    /// <param name="blade2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Sp(CanonicalSubspace blade2)
    {
        return MinkowskiSubspaceBase.InnerProduct(blade2);
    }

    /// <summary>
    /// The outer product of this blade with another
    /// </summary>
    /// <param name="blade2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Op(Float64ConformalBlade blade2)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.GaOp(blade2.MinkowskiSubspaceBase)
        );
    }

    /// <summary>
    /// The outer product of this blade with another
    /// </summary>
    /// <param name="blade2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Op(CanonicalSubspace blade2)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.GaOp(blade2)
        );
    }

    /// <summary>
    /// The left-contraction product of this blade with another
    /// </summary>
    /// <param name="blade2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Lcp(Float64ConformalBlade blade2)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.GaLcp(blade2.MinkowskiSubspaceBase)
        );
    }

    /// <summary>
    /// The left-contraction product of this blade with another
    /// </summary>
    /// <param name="blade2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Lcp(CanonicalSubspace blade2)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.GaLcp(blade2)
        );
    }

    /// <summary>
    /// The right-contraction product of this blade with another
    /// </summary>
    /// <param name="blade2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Rcp(Float64ConformalBlade blade2)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.GaRcp(blade2.MinkowskiSubspaceBase)
        );
    }

    /// <summary>
    /// The right-contraction product of this blade with another
    /// </summary>
    /// <param name="blade2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Rcp(CanonicalSubspace blade2)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.GaRcp(blade2)
        );
    }

    /// <summary>
    /// The fat-dot product (PGA inner product) of this blade with another
    /// </summary>
    /// <param name="blade2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Fdp(Float64ConformalBlade blade2)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.GaFdp(blade2.MinkowskiSubspaceBase)
        );
    }

    /// <summary>
    /// The fat-dot product (PGA inner product) of this blade with another
    /// </summary>
    /// <param name="blade2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Fdp(CanonicalSubspace blade2)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.GaFdp(blade2)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade GetEuclideanMeet(Float64ConformalBlade blade2)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.Meet(blade2.MinkowskiSubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade GetEuclideanJoin(Float64ConformalBlade blade2)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.Join(blade2.MinkowskiSubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Pair<Float64ConformalBlade> GetEuclideanMeetJoin(Float64ConformalBlade blade2)
    {
        var meet =
            GetEuclideanMeet(blade2);

        var join =
            GetEuclideanJoin(blade2);

        return new Pair<Float64ConformalBlade>(meet, join);
    }


    /// <summary>
    /// Get the IPNS distance of this blade with another (equal to -2 * blade1.Sp(blade2)
    /// Each of the two blades must be either a CGA vector or a pseudo-vector
    /// </summary>
    /// <param name="blade2"></param>
    /// <returns></returns>
    public double GetIpnsDistance(Float64ConformalBlade blade2)
    {
        Debug.Assert(
            (IsVector || IsPseudoVector) &&
            (blade2.IsVector || blade2.IsPseudoVector)
        );

        var vector1 = GeometricSpace.ZeroVectorBlade.MinkowskiSubspaceBase;
        var vector2 = GeometricSpace.ZeroVectorBlade.MinkowskiSubspaceBase;

        if (IsVector)
            vector1 = MinkowskiSubspaceBase;

        else if (IsPseudoVector)
            vector1 = MinkowskiSubspaceBase.GaLcp(GeometricSpace.IcInv.MinkowskiSubspaceBase);

        if (blade2.IsVector)
            vector2 = blade2.MinkowskiSubspaceBase;

        else if (blade2.IsPseudoVector)
            vector2 = blade2.MinkowskiSubspaceBase.GaLcp(GeometricSpace.IcInv.MinkowskiSubspaceBase);

        return -2 * vector1.InnerProduct(vector2);
    }

    /// <summary>
    /// Set the weight to 1 of a CGA IPNS vector (a IPNS hyper-sphere of a hyper-plane)
    /// </summary>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    public Float64ConformalBlade NormalizeIpnsVector()
    {
        Debug.Assert(IsVector);

        var eoScalar = MinkowskiSubspaceBase[0, 0] + MinkowskiSubspaceBase[1, 0];

        // IPNS vector encoding a sphere or point
        if (!eoScalar.IsNearZero())
            return new Float64ConformalBlade(
                GeometricSpace,
                MinkowskiSubspaceBase.Divide(eoScalar)
            );

        // IPNS vector encoding a hyper-plane
        var normal = MinkowskiSubspaceBase.FilterBasisVectors(v => 
            v[VSpaceDimensions - 2].IsNearZero(Tolerances.Zero) && 
            v[VSpaceDimensions - 1].IsNearZero(Tolerances.Zero)
        );
        var normalNorm = normal.Magnitude();

        if (normalNorm.IsNearZero())
            throw new InvalidOperationException();

        var normalNormInv = 1d / normalNorm;
        var distance = 0.5 * (MinkowskiSubspaceBase[0, 0] - MinkowskiSubspaceBase[1, 0]) * normalNormInv;

        return new Float64ConformalBlade(
            GeometricSpace,
            normal.Times(normalNormInv) + distance * GeometricSpace.Ei.MinkowskiSubspaceBase
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsVGaVector()
    {
        return GeometricSpace.IsValidVGaElement(MinkowskiSubspaceBase) &&
               MinkowskiSubspaceBase.Grade == 1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsVGaBivector()
    {
        return GeometricSpace.IsValidVGaElement(MinkowskiSubspaceBase) &&
               MinkowskiSubspaceBase.Grade == 2;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsVGaTrivector()
    {
        return GeometricSpace.IsValidVGaElement(MinkowskiSubspaceBase) &&
               MinkowskiSubspaceBase.Grade == 3;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsVGaBlade()
    {
        return GeometricSpace.IsValidVGaElement(MinkowskiSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsPGaBlade()
    {
        return GeometricSpace.IsValidPGaElement(MinkowskiSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsCGaInfBlade()
    {
        return GeometricSpace.IsValidCGaInfElement(MinkowskiSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsCGaDirection()
    {
        return SpaceDecoder.IsDirection(MinkowskiSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsCGaTangent()
    {
        return SpaceDecoder.IsTangent(MinkowskiSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsCGaFlat()
    {
        return SpaceDecoder.IsFlat(MinkowskiSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsCGaOpnsFlat()
    {
        return SpaceDecoder.IsOpnsFlat(MinkowskiSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsCGaIpnsFlat()
    {
        return SpaceDecoder.IsIpnsFlat(MinkowskiSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsCGaHyperPlane()
    {
        return SpaceDecoder.IsHyperPlane(MinkowskiSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsCGaOpnsHyperPlane()
    {
        return SpaceDecoder.IsOpnsHyperPlane(MinkowskiSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsCGaIpnsHyperPlane()
    {
        return SpaceDecoder.IsIpnsHyperPlane(MinkowskiSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsCGaRound()
    {
        return SpaceDecoder.IsRound(MinkowskiSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsCGaPointOrHyperSphere()
    {
        return SpaceDecoder.IsPointOrHyperSphere(MinkowskiSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsCGaOpnsPointOrHyperSphere()
    {
        return SpaceDecoder.IsOpnsPointOrHyperSphere(MinkowskiSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsCGaIpnsPointOrHyperSphere()
    {
        return SpaceDecoder.IsIpnsPointOrHyperSphere(MinkowskiSubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaBladeKind GetElementKind()
    {
        return SpaceDecoder.GetBladeKind(MinkowskiSubspaceBase);
    }

    public Float64ConformalElementSpecs GetElementSpecsOpns()
    {
        var cgaGeometricSpace = GeometricSpace;
        var isZeroEiOpX = cgaGeometricSpace.Ei.MinkowskiSubspaceBase.GaOp(MinkowskiSubspaceBase).IsNearZero();
        var isZeroEiIpX = cgaGeometricSpace.Ei.MinkowskiSubspaceBase.GaLcp(MinkowskiSubspaceBase).IsNearZero();

        if (!isZeroEiOpX && !isZeroEiIpX)
        {
            // OPNS Tangent
            if (SpSquared().IsNearZero())
                return new Float64ConformalElementSpecs(
                    cgaGeometricSpace,
                    CGaBladeKind.Tangent,
                    CGaBladeEncoding.Opns,
                    DecodeOpnsTangent.Attitude().Grade
                );

            // OPNS Round
            return new Float64ConformalElementSpecs(
                cgaGeometricSpace,
                CGaBladeKind.Round,
                CGaBladeEncoding.Opns,
                DecodeOpnsRound.Attitude().Grade
            );
        }

        // OPNS Direction
        if (isZeroEiOpX && isZeroEiIpX)
            return new Float64ConformalElementSpecs(
                cgaGeometricSpace,
                CGaBladeKind.Direction,
                CGaBladeEncoding.Opns,
                DecodeOpnsDirection.Attitude().Grade
            );

        // OPNS Flat
        if (isZeroEiOpX)
            return new Float64ConformalElementSpecs(
                cgaGeometricSpace,
                CGaBladeKind.Flat,
                CGaBladeEncoding.Opns,
                DecodeOpnsFlat.Attitude().Grade
            );

        // IPNS Flat
        return new Float64ConformalElementSpecs(
            cgaGeometricSpace,
            CGaBladeKind.Flat,
            CGaBladeEncoding.Ipns,
            DecodeIpnsFlat.Attitude().Grade
        );
    }

    public Float64ConformalElementSpecs GetElementSpecsIpns()
    {
        var cgaGeometricSpace = GeometricSpace;
        var isZeroEiOpX = cgaGeometricSpace.Ei.MinkowskiSubspaceBase.GaOp(MinkowskiSubspaceBase).IsNearZero();
        var isZeroEiIpX = cgaGeometricSpace.Ei.MinkowskiSubspaceBase.GaLcp(MinkowskiSubspaceBase).IsNearZero();

        if (!isZeroEiOpX && !isZeroEiIpX)
        {
            // IPNS Tangent
            if (SpSquared().IsNearZero())
                return new Float64ConformalElementSpecs(
                    cgaGeometricSpace,
                    CGaBladeKind.Tangent,
                    CGaBladeEncoding.Ipns,
                    DecodeIpnsTangent.Attitude().Grade
                );

            // IPNS Round
            return new Float64ConformalElementSpecs(
                cgaGeometricSpace,
                CGaBladeKind.Round,
                CGaBladeEncoding.Ipns,
                DecodeIpnsRound.Attitude().Grade
            );
        }

        // IPNS Direction
        if (isZeroEiOpX && isZeroEiIpX)
            return new Float64ConformalElementSpecs(
                cgaGeometricSpace,
                CGaBladeKind.Direction,
                CGaBladeEncoding.Ipns,
                DecodeIpnsDirection.Attitude().Grade
            );

        if (isZeroEiOpX)
            return new Float64ConformalElementSpecs(
                cgaGeometricSpace,
                CGaBladeKind.Flat,
                CGaBladeEncoding.Opns,
                DecodeOpnsFlat.Attitude().Grade
            );

        // IPNS Flat
        return new Float64ConformalElementSpecs(
            cgaGeometricSpace,
            CGaBladeKind.Flat,
            CGaBladeEncoding.Ipns,
            DecodeIpnsFlat.Attitude().Grade
        );
    }

    public Float64ConformalElementSpecs GetElementSpecs()
    {
        var cgaGeometricSpace = GeometricSpace;
        var isZeroEiOpX = cgaGeometricSpace.Ei.MinkowskiSubspaceBase.GaOp(MinkowskiSubspaceBase).IsNearZero();
        var isZeroEiIpX = cgaGeometricSpace.Ei.MinkowskiSubspaceBase.GaLcp(MinkowskiSubspaceBase).IsNearZero();

        if (!isZeroEiOpX && !isZeroEiIpX)
            return new Float64ConformalElementSpecs(
                cgaGeometricSpace,
                SpSquared().IsNearZero()
                    ? CGaBladeKind.Tangent
                    : CGaBladeKind.Round,
                CGaBladeEncoding.OpnsOrIpns
            );

        if (isZeroEiOpX && isZeroEiIpX)
            return new Float64ConformalElementSpecs(
                cgaGeometricSpace,
                CGaBladeKind.Direction,
                CGaBladeEncoding.OpnsOrIpns
            );

        return new Float64ConformalElementSpecs(
            cgaGeometricSpace,
            CGaBladeKind.Flat,
            isZeroEiOpX
                ? CGaBladeEncoding.Opns
                : CGaBladeEncoding.Ipns
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string ToLaTeX()
    {
        return BasisSpecs.ToLaTeX(MinkowskiSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string ToLaTeX(QuadraticSpaceBasisSpecs basisSpecs)
    {
        return basisSpecs.ToLaTeX(MinkowskiSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override string ToString()
    {
        return BasisSpecs.ToText(MinkowskiSubspaceBase);
    }
}