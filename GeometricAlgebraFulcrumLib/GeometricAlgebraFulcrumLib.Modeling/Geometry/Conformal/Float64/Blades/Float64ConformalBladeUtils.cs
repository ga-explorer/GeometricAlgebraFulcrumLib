using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;

public static class Float64ConformalBladeUtils
{
    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static XGaFloat64Multivector Gp(this XGaFloat64Multivector mv, Float64ConformalBlade blade)
    //{
    //    return mv.Gp(blade.InternalKVector);
    //}

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade Op(this IEnumerable<Float64ConformalBlade> bladeList)
    {
        return new Float64ConformalBlade(
            bladeList.First().GeometricSpace,
            bladeList.Select(blade => blade.MinkowskiSubspaceBase).DirectSum()
        );
    }
}