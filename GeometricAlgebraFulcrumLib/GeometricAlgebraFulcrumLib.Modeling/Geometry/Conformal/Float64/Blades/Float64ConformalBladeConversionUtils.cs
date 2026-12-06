using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;

public static class Float64ConformalBladeConversionUtils
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade ToConformalBlade(this CanonicalSubspace cgaKVector, Float64ConformalSpace cgaGeometricSpace)
    {
        return new Float64ConformalBlade(
            cgaGeometricSpace,
            cgaKVector
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalBlade ScalarPartToConformalBlade(this XGaFloat64Multivector cgaMultivector, Float64ConformalSpace cgaGeometricSpace)
    //{
    //    return new Float64ConformalBlade(
    //        cgaGeometricSpace,
    //        cgaMultivector.GetScalarPart()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalBlade VectorPartToConformalBlade(this XGaFloat64Multivector cgaMultivector, Float64ConformalSpace cgaGeometricSpace)
    //{
    //    return new Float64ConformalBlade(
    //        cgaGeometricSpace,
    //        cgaMultivector.GetVectorPart()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalBlade VectorPartToConformalVGaBlade(this XGaFloat64Multivector cgaMultivector, Float64ConformalSpace cgaGeometricSpace)
    //{
    //    return new Float64ConformalBlade(
    //        cgaGeometricSpace,
    //        cgaMultivector.GetVectorPart((int i) => i >= 2)
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalBlade BivectorPartToConformalBlade(this XGaFloat64Multivector cgaMultivector, Float64ConformalSpace cgaGeometricSpace)
    //{
    //    return new Float64ConformalBlade(
    //        cgaGeometricSpace,
    //        cgaMultivector.GetBivectorPart()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalBlade KVectorPartToConformalBlade(this XGaFloat64Multivector cgaMultivector, int grade, Float64ConformalSpace cgaGeometricSpace)
    //{
    //    return new Float64ConformalBlade(
    //        cgaGeometricSpace,
    //        cgaMultivector.GetKVectorPart(grade)
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalBlade FirstKVectorPartToConformalBlade(this XGaFloat64Multivector cgaMultivector, Float64ConformalSpace cgaGeometricSpace)
    //{
    //    return new Float64ConformalBlade(
    //        cgaGeometricSpace,
    //        cgaMultivector.GetFirstKVectorPart()
    //    );
    //}

}