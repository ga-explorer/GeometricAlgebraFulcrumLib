using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Blades;


namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Encoding;

public class CGaFloat64OpnsDirectionEncoder :
    CGaFloat64EncoderBase
{
    internal CGaFloat64OpnsDirectionEncoder(CGaFloat64GeometricSpace geometricSpace) 
        : base(geometricSpace)
    {
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Vector(double vectorX, double vectorY)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Vector(vectorX, vectorY)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Vector(double vectorX, double vectorY, double vectorZ)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Vector(vectorX, vectorY, vectorZ)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Vector(params double[] vector)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Vector(vector)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Vector(LinFloat64Vector2D vector)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Vector(vector)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Vector(LinFloat64Vector3D vector)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Vector(vector)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Vector(LinFloat64Vector vector)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Vector(vector)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Vector(XGaFloat64Vector vector)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Vector(vector)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Bivector(LinFloat64Bivector2D egaDirectionBlade)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Bivector(egaDirectionBlade)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Bivector(LinFloat64Bivector3D egaDirectionBlade)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Bivector(egaDirectionBlade)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Bivector(XGaFloat64Bivector bivector)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Bivector(bivector)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Trivector(LinFloat64Trivector3D egaDirectionBlade)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Trivector(egaDirectionBlade)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Blade(XGaFloat64KVector egaDirectionBlade)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Blade(egaDirectionBlade)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Blade(CGaFloat64Blade egaDirectionBlade)
    {
        return egaDirectionBlade.Op(GeometricSpace.Ei);
    }

}