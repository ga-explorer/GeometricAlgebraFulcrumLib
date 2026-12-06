using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Versors;

using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding;

public sealed class Float64ConformalEncoder :
    Float64ConformalEncoderBase
{
    public Float64ConformalVGaEncoder VGa { get; }

    public Float64ConformalHGaEncoder HGa { get; }

    public Float64ConformalPGaEncoder PGa { get; }

    public Float64ConformalOpnsDirectionEncoder OpnsDirection { get; }

    public Float64ConformalOpnsTangentEncoder OpnsTangent { get; }

    public Float64ConformalOpnsFlatEncoder OpnsFlat { get; }

    public Float64ConformalOpnsRoundEncoder OpnsRound { get; }
    
    public Float64ConformalIpnsDirectionEncoder IpnsDirection { get; }

    public Float64ConformalIpnsTangentEncoder IpnsTangent { get; }

    public Float64ConformalIpnsFlatEncoder IpnsFlat { get; }

    public Float64ConformalIpnsRoundEncoder IpnsRound { get; }


    internal Float64ConformalEncoder(Float64ConformalSpace geometricSpace)
        : base(geometricSpace)
    {
        VGa = new Float64ConformalVGaEncoder(geometricSpace);
        HGa = new Float64ConformalHGaEncoder(geometricSpace);
        PGa = new Float64ConformalPGaEncoder(geometricSpace);
        OpnsDirection = new Float64ConformalOpnsDirectionEncoder(geometricSpace);
        OpnsTangent = new Float64ConformalOpnsTangentEncoder(geometricSpace);
        OpnsFlat = new Float64ConformalOpnsFlatEncoder(geometricSpace);
        OpnsRound = new Float64ConformalOpnsRoundEncoder(geometricSpace);
        IpnsDirection = new Float64ConformalIpnsDirectionEncoder(geometricSpace);
        IpnsTangent = new Float64ConformalIpnsTangentEncoder(geometricSpace);
        IpnsFlat = new Float64ConformalIpnsFlatEncoder(geometricSpace);
        IpnsRound = new Float64ConformalIpnsRoundEncoder(geometricSpace);
    }

    
    /// <summary>
    /// Create a CGA 0-blade representing scalar
    /// </summary>
    /// <param name="s"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Scalar(int s)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSpaceBase.Scalar(s)
        );
    }
    
    /// <summary>
    /// Create a CGA 0-blade representing scalar
    /// </summary>
    /// <param name="s"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Scalar(double s)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSpaceBase.Scalar(s)
        );
    }

    /// <summary>
    /// Create a CGA 0-blade representing scalar
    /// </summary>
    /// <param name="s"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Scalar(Float64Scalar s)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSpaceBase.Scalar(s.ScalarValue)
        );
    }
    
    /// <summary>
    /// Create a CGA 0-blade representing scalar
    /// </summary>
    /// <param name="s"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Scalar(IFloat64Scalar s)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSpaceBase.Scalar(s.ScalarValue)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Blade(CanonicalSubspace kVector)
    {
        Debug.Assert(GeometricSpace.IsValidElement(kVector));

        return new Float64ConformalBlade(GeometricSpace, kVector);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(double pointX, double pointY)
    {
        return IpnsRound.Point(pointX, pointY);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(double pointX, double pointY, double pointZ)
    {
        return IpnsRound.Point(pointX, pointY, pointZ);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(params double[] egaPoint)
    {
        return IpnsRound.Point(egaPoint);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(LinFloat64Vector2D egaPoint)
    {
        return IpnsRound.Point(egaPoint);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(LinFloat64Vector3D egaPoint)
    {
        return IpnsRound.Point(egaPoint);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(LinFloat64Vector egaPoint)
    {
        return IpnsRound.Point(egaPoint);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(RealVector egaPoint)
    {
        return IpnsRound.Point(egaPoint);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor MusicalOutermorphism()
    {
        return SpaceEncoder
            .MusicalIsomorphism()
            .EncodeConformalVersor(GeometricSpace);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Translation(double vectorX, double vectorY)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 4);

        var vector = LinFloat64Vector2D.Create(vectorX, vectorY);

        return Translation(
            vector.ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Translation(double vectorX, double vectorY, double vectorZ)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 5);

        var vector = LinFloat64Vector3D.Create(vectorX, vectorY, vectorZ);

        return Translation(
            vector.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Translation(params double[] vgaTranslationVector)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= vgaTranslationVector.Length + 2);

        return Translation(
            vgaTranslationVector.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Translation(LinFloat64Vector2D vgaTranslationVector)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 4);

        return Translation(
            vgaTranslationVector.ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Translation(LinFloat64Vector3D vgaTranslationVector)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 5);

        return Translation(
            vgaTranslationVector.ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Translation(RealVector vgaTranslationVector)
    {
        return SpaceEncoder
            .Translation(vgaTranslationVector)
            .EncodeConformalVersor(GeometricSpace);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Translation(EuclideanSubspace vgaTranslationVector)
    {
        return Translation(
            vgaTranslationVector.ToVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Translation(Float64ConformalBlade vgaTranslationVector)
    {
        return Translation(
            vgaTranslationVector.VGaToVector()
        );
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Transversion(double vectorX, double vectorY)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 4);

        var vector = LinFloat64Vector2D.Create(vectorX, vectorY);

        return Transversion(
            vector.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Transversion(double vectorX, double vectorY, double vectorZ)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 5);

        var vector = LinFloat64Vector3D.Create(vectorX, vectorY, vectorZ);

        return Transversion(
            vector.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Transversion(params double[] vgaTransversionVector)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= vgaTransversionVector.Length + 2);

        return Transversion(
            vgaTransversionVector.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Transversion(LinFloat64Vector2D vgaTransversionVector)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 4);

        return Transversion(
            vgaTransversionVector.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Transversion(LinFloat64Vector3D vgaTransversionVector)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 5);

        return Transversion(
            vgaTransversionVector.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Transversion(RealVector vgaTransversionVector)
    {
        return SpaceEncoder
            .Transversion(vgaTransversionVector)
            .EncodeConformalVersor(GeometricSpace);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Transversion(EuclideanSubspace vgaTransversionVector)
    {
        return Transversion(
            vgaTransversionVector.ToVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Transversion(Float64ConformalBlade vgaTransversionVector)
    {
        return Transversion(
            vgaTransversionVector.VGaToVector()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Scaling(double scalingFactor)
    {
        return SpaceEncoder
            .Scaling(scalingFactor)
            .EncodeConformalVersor(GeometricSpace);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Dilation(double scalingFactor)
    {
        return SpaceEncoder
            .Scaling(scalingFactor)
            .EncodeConformalVersor(GeometricSpace);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Rotation2D(double angleRadians, double axisPointX, double axisPointY)
    {
        GeometricSpace.ValidateIs4D();
        
        var similitude = SpaceEncoder.EuclideanRotationAroundPoint2D(
            LinFloat64Vector2D.Create(axisPointX, axisPointY),
            LinFloat64PolarAngle.FromRadians(angleRadians)
        );
        
        return new Float64ConformalVersor(GeometricSpace, similitude);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Rotation2D(ILinFloat64Angle angle, ILinFloat64Vector2D axisPoint)
    {
        GeometricSpace.ValidateIs4D();
        
        var similitude = SpaceEncoder.EuclideanRotationAroundPoint2D(
            axisPoint,
            angle.ToPolarAngle()
        );
        
        return new Float64ConformalVersor(GeometricSpace, similitude);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Rotation3D(ILinFloat64Angle angle, ILinFloat64Vector3D axisPoint, ILinFloat64Vector3D axisVector)
    {
        GeometricSpace.ValidateIs5D();
        
        var similitude = SpaceEncoder.EuclideanRotationAroundAxis3D(
            axisPoint,
            axisVector,
            angle.ToPolarAngle()
        );
        
        return new Float64ConformalVersor(GeometricSpace, similitude);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Rotation(ILinFloat64Angle angle, EuclideanSubspace bivector)
    {
        if (bivector.Grade != 2)
            throw new InvalidOperationException();

        var similitude = SpaceEncoder.EuclideanRotationFromPlaneAngle(
            bivector,
            angle.ToPolarAngle()
        );
        
        return new Float64ConformalVersor(GeometricSpace, similitude);
    }
}