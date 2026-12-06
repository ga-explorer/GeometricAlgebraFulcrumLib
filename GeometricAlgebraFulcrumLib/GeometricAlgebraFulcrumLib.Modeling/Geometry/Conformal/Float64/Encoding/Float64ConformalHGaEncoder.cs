using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;

using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding;

public class Float64ConformalHGaEncoder :
    Float64ConformalEncoderBase
{
    internal Float64ConformalHGaEncoder(Float64ConformalSpace geometricSpace) 
        : base(geometricSpace)
    {
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(double egaPointX, double egaPointY)
    {
        return Point(
            GeometricSpace.Encode.VGa.Vector(egaPointX, egaPointY)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(double egaPointX, double egaPointY, double egaPointZ)
    {
        return Point(
            GeometricSpace.Encode.VGa.Vector(egaPointX, egaPointY, egaPointZ)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(params double[] egaPoint)
    {
        return Point(
            GeometricSpace.Encode.VGa.Vector(egaPoint)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(LinFloat64Vector2D egaPoint)
    {
        return Point(
            GeometricSpace.Encode.VGa.Vector(egaPoint)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(LinFloat64Vector3D egaPoint)
    {
        return Point(
            GeometricSpace.Encode.VGa.Vector(egaPoint)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(LinFloat64Vector egaPoint)
    {
        return Point(
            GeometricSpace.Encode.VGa.Vector(egaPoint)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(RealVector egaPoint)
    {
        return Point(
            GeometricSpace.Encode.VGa.Vector(egaPoint)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(Float64ConformalBlade egaPoint)
    {
        Debug.Assert(
            egaPoint.IsVGaVector()
        );

        return GeometricSpace.Eo + egaPoint;
    }
}