using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;

// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64;

public abstract class Float64GeometricQuadraticSpace(QuadraticSpaceBasisSpecs basisSpecs)
{
    public QuadraticSpaceBasisSpecs BasisSpecs { get; } = basisSpecs;

    public CanonicalQuadraticSpace BaseSpaceBase
        => BasisSpecs.BaseSpaceBase;

    public EuclideanQuadraticSpace EuclideanSpaceBase
        => BasisSpecs.EuclideanSpaceBase;

    public NumericalLinearAlgebraTolerances Tolerances
        => BasisSpecs.BaseSpaceBase.Tolerances;

    public int VSpaceDimensions
        => BasisSpecs.VSpaceDimensions;


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsValidElement(CanonicalSubspace mv)
    {
        return mv.BaseSpace.IsSameMetric(BaseSpaceBase) &&
               mv.SpaceDimensions <= VSpaceDimensions;
    }

    
    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64Scalar ReflectOn(XGaFloat64Scalar mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectOn(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public RealVector ReflectOn(RealVector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectOn(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64Bivector ReflectOn(XGaFloat64Bivector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectOn(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64HigherKVector ReflectOn(XGaFloat64HigherKVector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectOn(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public DiagonalQuadraticSubspace ReflectOn(DiagonalQuadraticSubspace mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectOn(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64Multivector ReflectOn(XGaFloat64Multivector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectOn(subspace);
    //}


    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64Scalar ReflectOpnsOnOpns(XGaFloat64Scalar mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDirectOnDirect(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public RealVector ReflectOpnsOnOpns(RealVector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDirectOnDirect(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64Bivector ReflectOpnsOnOpns(XGaFloat64Bivector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDirectOnDirect(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64HigherKVector ReflectOpnsOnOpns(XGaFloat64HigherKVector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDirectOnDirect(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public DiagonalQuadraticSubspace ReflectOpnsOnOpns(DiagonalQuadraticSubspace mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDirectOnDirect(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64Multivector ReflectOpnsOnOpns(XGaFloat64Multivector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDirectOnDirect(subspace);
    //}


    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64Scalar ReflectOpnsOnIpns(XGaFloat64Scalar mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDirectOnDual(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public RealVector ReflectOpnsOnIpns(RealVector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDirectOnDual(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64Bivector ReflectOpnsOnIpns(XGaFloat64Bivector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDirectOnDual(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64HigherKVector ReflectOpnsOnIpns(XGaFloat64HigherKVector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDirectOnDual(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public DiagonalQuadraticSubspace ReflectOpnsOnIpns(DiagonalQuadraticSubspace mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDirectOnDual(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64Multivector ReflectOpnsOnIpns(XGaFloat64Multivector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDirectOnDual(subspace);
    //}


    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64Scalar ReflectIpnsOnOpns(XGaFloat64Scalar mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDualOnDirect(subspace, VSpaceDimensions);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public RealVector ReflectIpnsOnOpns(RealVector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDualOnDirect(subspace, VSpaceDimensions);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64Bivector ReflectIpnsOnOpns(XGaFloat64Bivector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDualOnDirect(subspace, VSpaceDimensions);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64HigherKVector ReflectIpnsOnOpns(XGaFloat64HigherKVector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDualOnDirect(subspace, VSpaceDimensions);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public DiagonalQuadraticSubspace ReflectIpnsOnOpns(DiagonalQuadraticSubspace mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDualOnDirect(subspace, VSpaceDimensions);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64Multivector ReflectIpnsOnOpns(XGaFloat64Multivector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDualOnDirect(subspace, VSpaceDimensions);
    //}


    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64Scalar ReflectIpnsOnIpns(XGaFloat64Scalar mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDualOnDual(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public RealVector ReflectIpnsOnIpns(RealVector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDualOnDual(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64Bivector ReflectIpnsOnIpns(XGaFloat64Bivector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDualOnDual(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64HigherKVector ReflectIpnsOnIpns(XGaFloat64HigherKVector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDualOnDual(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public DiagonalQuadraticSubspace ReflectIpnsOnIpns(DiagonalQuadraticSubspace mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDualOnDual(subspace);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64Multivector ReflectIpnsOnIpns(XGaFloat64Multivector mv, DiagonalQuadraticSubspace subspace)
    //{
    //    return mv.ReflectDualOnDual(subspace);
    //}


    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public DiagonalQuadraticSubspace Intersect(DiagonalQuadraticSubspace blade1, DiagonalQuadraticSubspace blade2)
    //{
    //    return blade1.Op(blade2);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public DiagonalQuadraticSubspace Intersect(DiagonalQuadraticSubspace blade1, DiagonalQuadraticSubspace blade2, DiagonalQuadraticSubspace blade3)
    //{
    //    return blade1.Op(blade2).Op(blade3);
    //}


    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64Scalar Project(XGaFloat64Scalar blade, DiagonalQuadraticSubspace subspace)
    //{
    //    var projectedBlade =
    //        blade
    //            .Fdp(subspace)
    //            .Gp(subspace)
    //            .GetScalarPart();

    //    var scalarFactor = subspace.SpSquared();

    //    return scalarFactor.IsNearZero()
    //        ? projectedBlade
    //        : projectedBlade.Divide(scalarFactor);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public RealVector Project(RealVector blade, DiagonalQuadraticSubspace subspace)
    //{
    //    var projectedBlade =
    //        blade
    //            .Fdp(subspace)
    //            .Gp(subspace)
    //            .GetVectorPart();

    //    var scalarFactor = subspace.SpSquared();

    //    return scalarFactor.IsNearZero()
    //        ? projectedBlade
    //        : projectedBlade / scalarFactor;
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64Bivector Project(XGaFloat64Bivector blade, DiagonalQuadraticSubspace subspace)
    //{
    //    var projectedBlade =
    //        blade
    //            .Fdp(subspace)
    //            .Gp(subspace)
    //            .GetBivectorPart();

    //    var scalarFactor = subspace.SpSquared();

    //    return scalarFactor.IsNearZero()
    //        ? projectedBlade
    //        : projectedBlade / scalarFactor;
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64HigherKVector Project(XGaFloat64HigherKVector blade, DiagonalQuadraticSubspace subspace)
    //{
    //    var projectedBlade =
    //        blade
    //            .Fdp(subspace)
    //            .Gp(subspace)
    //            .GetHigherKVectorPart(blade.Grade);

    //    var scalarFactor = subspace.SpSquared();

    //    return scalarFactor.IsNearZero()
    //        ? projectedBlade
    //        : projectedBlade / scalarFactor;
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public DiagonalQuadraticSubspace Project(DiagonalQuadraticSubspace blade, DiagonalQuadraticSubspace subspace)
    //{
    //    var projectedBlade =
    //        blade
    //            .Fdp(subspace)
    //            .Gp(subspace)
    //            .GetKVectorPart(blade.Grade);

    //    var scalarFactor = subspace.SpSquared();

    //    return scalarFactor.IsNearZero()
    //        ? projectedBlade
    //        : projectedBlade / scalarFactor;
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public XGaFloat64Multivector Project(XGaFloat64Multivector blade, DiagonalQuadraticSubspace subspace)
    //{
    //    var projectedBlade =
    //        blade
    //            .Fdp(subspace)
    //            .Gp(subspace);

    //    var scalarFactor = subspace.SpSquared();

    //    return scalarFactor.IsNearZero()
    //        ? projectedBlade
    //        : projectedBlade / scalarFactor;
    //}

}