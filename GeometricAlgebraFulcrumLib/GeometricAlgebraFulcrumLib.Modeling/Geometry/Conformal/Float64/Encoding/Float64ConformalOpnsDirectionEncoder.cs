using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;

using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding;

public class Float64ConformalOpnsDirectionEncoder :
    Float64ConformalEncoderBase
{
    internal Float64ConformalOpnsDirectionEncoder(Float64ConformalSpace geometricSpace) 
        : base(geometricSpace)
    {
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Vector(double vectorX, double vectorY)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Vector(vectorX, vectorY)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Vector(double vectorX, double vectorY, double vectorZ)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Vector(vectorX, vectorY, vectorZ)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Vector(params double[] vector)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Vector(vector)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Vector(LinFloat64Vector2D vector)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Vector(vector)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Vector(LinFloat64Vector3D vector)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Vector(vector)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Vector(LinFloat64Vector vector)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Vector(vector)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Vector(RealVector vector)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Vector(vector)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Bivector(LinFloat64Bivector2D egaDirectionBlade)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Bivector(egaDirectionBlade)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Bivector(LinFloat64Bivector3D egaDirectionBlade)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Bivector(egaDirectionBlade)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Bivector(EuclideanSubspace bivector)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Bivector(bivector)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Trivector(LinFloat64Trivector3D egaDirectionBlade)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Trivector(egaDirectionBlade)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Blade(EuclideanSubspace egaDirectionBlade)
    {
        return Blade(
            GeometricSpace.Encode.VGa.Blade(egaDirectionBlade)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Blade(Float64ConformalBlade egaDirectionBlade)
    {
        return egaDirectionBlade.Op(GeometricSpace.Ei);
    }

}