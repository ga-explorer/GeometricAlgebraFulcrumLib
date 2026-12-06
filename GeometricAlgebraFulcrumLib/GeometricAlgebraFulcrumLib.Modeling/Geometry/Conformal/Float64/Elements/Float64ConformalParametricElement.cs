using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Visualizer;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Bivectors2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Bivectors3D;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Quaternions.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Scalars.Float64.Angles;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Scalars.Float64.Basic;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Scalars.Float64.Parametric;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Trivectors3D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Basic;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors3D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors3D.Float64.Basic;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;

public sealed class Float64ConformalParametricElement :
    IAlgebraicElement
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalParametricElement Create(Float64ConformalSpace cgaGeometricSpace, Float64ScalarRange timeRange, Func<double, Float64ConformalElement> getElementFunc)
    {
        return new Float64ConformalParametricElement(
            cgaGeometricSpace,
            timeRange,
            getElementFunc
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalParametricElement Create(Float64ConformalElementSpecs specs, Float64ScalarRange timeRange, Func<double, Float64ConformalBlade> getBladeFunc, ILinFloat64Vector2D vgaProbePoint)
    {
        var egaProbePointBlade =
            vgaProbePoint.EncodeVGaVector(specs.GeometricSpace);

        return new Float64ConformalParametricElement(
            specs.GeometricSpace,
            timeRange,
            t =>
                getBladeFunc(t).Decode.Element(
                    egaProbePointBlade,
                    specs
                )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalParametricElement Create(Float64ConformalElementSpecs specs, Float64ScalarRange timeRange, Func<double, Float64ConformalBlade> getBladeFunc, ILinFloat64Vector3D vgaProbePoint)
    {
        var egaProbePointBlade =
            vgaProbePoint.EncodeVGaVector(specs.GeometricSpace);

        return new Float64ConformalParametricElement(
            specs.GeometricSpace,
            timeRange,
            t =>
                getBladeFunc(t).Decode.Element(
                    egaProbePointBlade,
                    specs
                )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalParametricElement Create(Float64ConformalElementSpecs specs, Float64ScalarRange timeRange, Func<double, Float64ConformalBlade> getBladeFunc, Float64Path2D egaProbePointCurve)
    {
        return new Float64ConformalParametricElement(
            specs.GeometricSpace,
            timeRange,
            t =>
                getBladeFunc(t).Decode.Element(
                    egaProbePointCurve.GetValue(t).EncodeVGaVector(specs.GeometricSpace),
                    specs
                )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalParametricElement Create(Float64ConformalElementSpecs specs, Float64ScalarRange timeRange, Func<double, Float64ConformalBlade> getBladeFunc, Float64Path3D egaProbePointCurve)
    {
        return new Float64ConformalParametricElement(
            specs.GeometricSpace,
            timeRange,
            t =>
                getBladeFunc(t).Decode.Element(
                    egaProbePointCurve.GetValue(t).EncodeVGaVector(specs.GeometricSpace),
                    specs
                )
        );
    }


    //public Float64ConformalElementSpecs Specs { get; }

    //public DiagonalCGaSubspaceDecoder.SubspaceKind Kind
    //    => Specs.Kind;

    //public int VGaDirectionGrade
    //    => Specs.VGaDirectionGrade;

    public Func<double, Float64ConformalElement> GetElementFunc { get; }

    public Float64ConformalSpace GeometricSpace { get; }

    public Float64ConformalVisualizer Visualizer
        => GeometricSpace switch
        {
            Float64ConformalSpace4D space => space.Visualizer,
            Float64ConformalSpace5D space => space.Visualizer,
            _ => throw new InvalidOperationException()
        };

    public Float64ScalarRange ParameterRange { get; }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Float64ConformalParametricElement(Float64ConformalSpace cgaGeometricSpace, Float64ScalarRange timeRange, Func<double, Float64ConformalElement> getBladeFunc)
    {
        if (timeRange.IsInfinite)
            throw new ArgumentException();

        //if (specs.Encoding == DiagonalCGaSubspaceDecoder.SubspaceEncoding.OpnsOrIpns)
        //    throw new ArgumentOutOfRangeException();

        //if (specs.VGaDirectionGrade < 0)
        //    throw new ArgumentOutOfRangeException();

        GeometricSpace = cgaGeometricSpace;
        ParameterRange = timeRange;
        GetElementFunc = getBladeFunc;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsValid()
    {
        return true;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalElement GetElement(double parameterValue)
    {
        var element =
            GetElementFunc(parameterValue);

        Debug.Assert(element.IsValid());

        //// TODO: Complete this
        //if (Specs.Kind == element.Specs.Kind)
        //{
        //    if (Specs.Encoding == DiagonalCGaSubspaceDecoder.SubspaceEncoding.Opns)
        //    {
        //        return element.Specs.Encoding switch
        //        {
        //            DiagonalCGaSubspaceDecoder.SubspaceEncoding.Opns => blade,
        //            DiagonalCGaSubspaceDecoder.SubspaceEncoding.Ipns => blade.IpnsToOpns(),
        //            DiagonalCGaSubspaceDecoder.SubspaceEncoding.PGa => blade.PGaToOpns(),
        //            _ => element
        //        };
        //    }

        //    if (Specs.Encoding == DiagonalCGaSubspaceDecoder.SubspaceEncoding.Ipns)
        //    {
        //        return element.Specs.Encoding switch
        //        {
        //            DiagonalCGaSubspaceDecoder.SubspaceEncoding.Opns => blade.OpnsToIpns(),
        //            DiagonalCGaSubspaceDecoder.SubspaceEncoding.Ipns => blade,
        //            DiagonalCGaSubspaceDecoder.SubspaceEncoding.PGa => blade.PGaToIpns(),
        //            _ => element
        //        };
        //    }
        //}

        return element;
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ScalarSignal GetTemporalScalar(Func<Float64ConformalElement, double> elementMapping)
    {
        return Float64ScalarSignal.FiniteComputed(ParameterRange, t => elementMapping(GetElementFunc(t)));
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ScalarSignal GetTemporalScalar(Func<Float64ConformalElement, LinFloat64PolarAngle> elementMapping)
    {
        return Float64ScalarSignal.FiniteComputed(ParameterRange, t => elementMapping(GetElementFunc(t)).RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ScalarComputedSignal GetParametricScalar(Func<Float64ConformalElement, double> elementMapping)
    {
        return Float64ScalarComputedSignal.Finite(
            ParameterRange,
            t => elementMapping(GetElementFunc(t))
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64PolarAngleTimeSignal GetParametricAngle(Func<Float64ConformalElement, double> elementMapping)
    {
        return Float64ScalarSignal.FiniteComputed(
            ParameterRange,
            t => elementMapping(GetElementFunc(t))
        ).ToPolarAngle();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath2D GetParametricCurve2D(Func<Float64ConformalElement, LinFloat64Vector2D> elementMapping)
    {
        return Float64ComputedPath2D.Finite(
            ParameterRange,
            t => elementMapping(GetElementFunc(t))
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath3D GetParametricCurve3D(Func<Float64ConformalElement, LinFloat64Vector3D> elementMapping)
    {
        return Float64ComputedPath3D.Finite(
            ParameterRange,
            t => elementMapping(GetElementFunc(t))
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ComputedParametricBivector2D GetParametricBivector2D(Func<Float64ConformalElement, LinFloat64Bivector2D> elementMapping)
    {
        return ComputedParametricBivector2D.Create(
            ParameterRange,
            t => elementMapping(GetElementFunc(t))
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ComputedParametricBivector3D GetParametricBivector3D(Func<Float64ConformalElement, LinFloat64Bivector3D> elementMapping)
    {
        return ComputedParametricBivector3D.Create(
            ParameterRange,
            t => elementMapping(GetElementFunc(t))
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Trivector3DComputedTrajectory GetParametricTrivector3D(Func<Float64ConformalElement, LinFloat64Trivector3D> elementMapping)
    {
        return LinFloat64Trivector3DComputedTrajectory.Finite(
            ParameterRange,
            t => elementMapping(GetElementFunc(t))
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ComputedParametricQuaternion GetParametricQuaternion(Func<Float64ConformalElement, LinFloat64Quaternion> elementMapping)
    {
        return ComputedParametricQuaternion.Create(
            ParameterRange,
            t => elementMapping(GetElementFunc(t))
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ScalarComputedSignal RadiusSquaredToParametricScalar()
    {
        return GetParametricScalar(
            element => element.RadiusSquared
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ScalarSignal RealRadiusToTemporalScalar()
    {
        return GetTemporalScalar(
            element => element.RealRadius
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ScalarComputedSignal RealRadiusToParametricScalar()
    {
        return GetParametricScalar(
            element => element.RealRadius
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ScalarComputedSignal RealRadiusSquaredToParametricScalar()
    {
        return GetParametricScalar(
            element => element.RealRadiusSquared
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath2D PositionToParametricCurve2D()
    {
        return GetParametricCurve2D(
            element => element.PositionToVector2D()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath3D PositionToParametricCurve3D()
    {
        return GetParametricCurve3D(
            element => element.PositionToVector3D()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath2D DirectionToParametricCurve2D()
    {
        return GetParametricCurve2D(
            element => element.AttitudeToVector2D()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath2D DirectionToParametricCurve2D(double length)
    {
        return GetParametricCurve2D(
            element => element.AttitudeToVector2D(length)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath2D DirectionToParametricCurve2D(Float64ScalarSignal length)
    {
        return Float64ComputedPath2D.Finite(
            ParameterRange,
            t => GetElement(t).AttitudeToVector2D(length.GetValue(t))
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath3D DirectionToParametricCurve3D()
    {
        return GetParametricCurve3D(
            element => element.AttitudeToVector3D()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath3D DirectionToParametricCurve3D(double length)
    {
        return GetParametricCurve3D(
            element => element.AttitudeToVector3D(length)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath3D DirectionToParametricCurve3D(Float64ScalarSignal length)
    {
        return Float64ComputedPath3D.Finite(
            ParameterRange,
            t => GetElement(t).AttitudeToVector3D(length.GetValue(t))
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ComputedParametricBivector2D DirectionToParametricBivector2D()
    {
        return GetParametricBivector2D(
            element => element.AttitudeToBivector2D()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ComputedParametricBivector3D DirectionToParametricBivector3D()
    {
        return GetParametricBivector3D(
            element => element.AttitudeToBivector3D()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Trivector3DComputedTrajectory DirectionToParametricTrivector3D()
    {
        return GetParametricTrivector3D(
            element => element.AttitudeToTrivector3D()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath2D AttitudeNormalToParametricCurve2D()
    {
        return GetParametricCurve2D(
            element => element.AttitudeNormalToVector2D()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath2D AttitudeNormalToParametricCurve2D(double length)
    {
        return GetParametricCurve2D(
            element => element.AttitudeNormalToVector2D(length)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath2D AttitudeNormalToParametricCurve2D(Float64ScalarSignal length)
    {
        return Float64ComputedPath2D.Finite(
            ParameterRange,
            t => GetElement(t).AttitudeNormalToVector2D(length.GetValue(t))
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath3D AttitudeNormalToParametricCurve3D()
    {
        return GetParametricCurve3D(
            element => element.AttitudeNormalToVector3D()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath3D AttitudeNormalToParametricCurve3D(double length)
    {
        return GetParametricCurve3D(
            element => element.AttitudeNormalToVector3D(length)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath3D AttitudeNormalToParametricCurve3D(Float64ScalarSignal length)
    {
        return Float64ComputedPath3D.Finite(
            ParameterRange,
            t => GetElement(t).AttitudeNormalToVector3D(length.GetValue(t))
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ComputedParametricBivector2D AttitudeNormalToParametricBivector2D()
    {
        return GetParametricBivector2D(
            element => element.AttitudeNormalToBivector2D()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ComputedParametricBivector3D AttitudeNormalToParametricBivector3D()
    {
        return GetParametricBivector3D(
            element => element.AttitudeNormalToBivector3D()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Trivector3DComputedTrajectory AttitudeNormalToParametricTrivector3D()
    {
        return GetParametricTrivector3D(
            element => element.AttitudeNormalToTrivector3D()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath2D GetRoundCenterCurve2D()
    {
        return GetParametricCurve2D(element =>
            element is Float64ConformalRound round
                ? round.CenterToVector2D()
                : LinFloat64Vector2D.Zero
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath3D GetRoundCenterCurve3D()
    {
        return GetParametricCurve3D(element =>
            element is Float64ConformalRound round
                ? round.CenterToVector3D()
                : LinFloat64Vector3D.Zero
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Pair<Float64ComputedPath2D> GetRoundPointPairCurves2D()
    {
        var point1Curve = GetParametricCurve2D(element =>
            element is Float64ConformalRound { IsRoundPointPair: true } round
                ? round.CenterToVector2D() - round.AttitudeToVector2D().SetLength(round.RealRadius)
                : LinFloat64Vector2D.Zero
        );

        var point2Curve = GetParametricCurve2D(element =>
            element is Float64ConformalRound { IsRoundPointPair: true } round
                ? round.CenterToVector2D() + round.AttitudeToVector2D().SetLength(round.RealRadius)
                : LinFloat64Vector2D.Zero
        );

        return new Pair<Float64ComputedPath2D>(point1Curve, point2Curve);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Pair<Float64ComputedPath3D> GetRoundPointPairCurves3D()
    {
        var point1Curve = GetParametricCurve3D(element =>
            element is Float64ConformalRound { IsRoundPointPair: true } round
                ? round.CenterToVector3D() - round.AttitudeToVector3D().SetLength(round.RealRadius)
                : LinFloat64Vector3D.Zero
        );

        var point2Curve = GetParametricCurve3D(element =>
            element is Float64ConformalRound { IsRoundPointPair: true } round
                ? round.CenterToVector3D() + round.AttitudeToVector3D().SetLength(round.RealRadius)
                : LinFloat64Vector3D.Zero
        );

        return new Pair<Float64ComputedPath3D>(point1Curve, point2Curve);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath2D GetRoundSurfacePointCurve2D(LinFloat64Vector2D egaProbeDirection, double distanceFromSurface)
    {
        return Float64ComputedPath2D.Finite(t =>
            {
                var el = GetElement(t);

                return el is Float64ConformalRound round
                    ? round.RoundSurfacePointToVector2D(
                        egaProbeDirection,
                        distanceFromSurface
                    )
                    : el.SurfacePointToVector2D(
                        egaProbeDirection,
                        0,
                        distanceFromSurface
                    );
            }
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath2D GetRoundSurfacePointCurve2D(Float64Path2D egaProbeDirection, Float64ScalarSignal distanceFromSurface)
    {
        return Float64ComputedPath2D.Finite(t =>
            {
                var el = GetElement(t);

                return el is Float64ConformalRound round
                    ? round.RoundSurfacePointToVector2D(
                        egaProbeDirection.GetValue(t),
                        distanceFromSurface.GetValue(t)
                    )
                    : el.SurfacePointToVector2D(
                        egaProbeDirection.GetValue(t),
                        0,
                        distanceFromSurface.GetValue(t)
                    );
            }
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath3D GetRoundSurfacePointCurve3D(LinFloat64Vector3D egaProbeDirection, double distanceFromSurface)
    {
        return Float64ComputedPath3D.Finite(t =>
            {
                var el = GetElement(t);

                return el is Float64ConformalRound round
                    ? round.RoundSurfacePointToVector3D(
                        egaProbeDirection,
                        distanceFromSurface
                    )
                    : el.SurfacePointToVector3D(
                        egaProbeDirection,
                        0,
                        distanceFromSurface
                    );
            }
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath3D GetRoundSurfacePointCurve3D(Float64Path3D egaProbeDirection, Float64ScalarSignal distanceFromSurface)
    {
        return Float64ComputedPath3D.Finite(t =>
            {
                var el = GetElement(t);

                return el is Float64ConformalRound round
                    ? round.RoundSurfacePointToVector3D(
                        egaProbeDirection.GetValue(t),
                        distanceFromSurface.GetValue(t)
                    )
                    : el.SurfacePointToVector3D(
                        egaProbeDirection.GetValue(t),
                        0,
                        distanceFromSurface.GetValue(t)
                    );
            }
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath2D GetSurfacePointCurve2D(LinFloat64Vector2D egaProbeDirection, double distanceFromPosition, double distanceFromSurface)
    {
        return Float64ComputedPath2D.Finite(t =>
            GetElement(t).SurfacePointToVector2D(
                    egaProbeDirection,
                    distanceFromPosition,
                    distanceFromSurface
                )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath2D GetSurfacePointCurve2D(Float64Path2D egaProbeDirection, Float64ScalarSignal distanceFromPosition, Float64ScalarSignal distanceFromSurface)
    {
        return Float64ComputedPath2D.Finite(t =>
            GetElement(t).SurfacePointToVector2D(
                    egaProbeDirection.GetValue(t),
                    distanceFromPosition.GetValue(t),
                    distanceFromSurface.GetValue(t)
                )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath3D GetSurfacePointCurve3D(LinFloat64Vector3D egaProbeDirection, double distanceFromPosition, double distanceFromSurface)
    {
        return Float64ComputedPath3D.Finite(t =>
                GetElement(t).SurfacePointToVector3D(
                    egaProbeDirection,
                    distanceFromPosition,
                    distanceFromSurface
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ComputedPath3D GetSurfacePointCurve3D(Float64Path3D egaProbeDirection, Float64ScalarSignal distanceFromPosition, Float64ScalarSignal distanceFromSurface)
    {
        return Float64ComputedPath3D.Finite(t =>
                GetElement(t).SurfacePointToVector3D(
                    egaProbeDirection.GetValue(t),
                    distanceFromPosition.GetValue(t),
                    distanceFromSurface.GetValue(t)
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TranslateBy(LinFloat64Vector2D egaVector)
    {
        return Create(
            GeometricSpace,
            ParameterRange,
            t => GetElement(t).TranslateBy(egaVector)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TranslateBy(LinFloat64Vector3D egaVector)
    {
        return Create(
            GeometricSpace,
            ParameterRange,
            t => GetElement(t).TranslateBy(egaVector)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TranslateBy(LinFloat64Vector egaVector)
    {
        return Create(
            GeometricSpace,
            ParameterRange,
            t => GetElement(t).TranslateBy(egaVector)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TranslateBy(EuclideanSubspace egaVector)
    {
        return Create(
            GeometricSpace,
            ParameterRange,
            t => GetElement(t).TranslateBy(egaVector)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TranslateBy(Float64Path3D egaVector)
    {
        return Create(
            GeometricSpace,
            ParameterRange.Intersect(egaVector.TimeRange),
            t => GetElement(t).TranslateBy(egaVector.GetValue(t))
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ScaleBy(double scalingFactor)
    {
        return Create(
            GeometricSpace,
            ParameterRange,
            t => GetElement(t).ScaleBy(scalingFactor)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ScaleBy(Float64ScalarSignal scalingFactor)
    {
        return Create(
            GeometricSpace,
            ParameterRange.Intersect(scalingFactor.TimeRange),
            t => GetElement(t).ScaleBy(scalingFactor.GetValue(t))
        );
    }


    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RotateUsing(ILinFloat64Angle angle, LinFloat64Vector2D egaAxisPoint)
    {
        return Create(
            GeometricSpace,
            ParameterRange,
            t =>
                GetElement(t).RotateUsing(
                    angle,
                    egaAxisPoint
                )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RotateUsing(ILinFloat64Angle angle, LinFloat64Vector3D egaAxisPoint, LinFloat64Vector3D egaAxisVector)
    {
        return Create(
            GeometricSpace,
            ParameterRange,
            t =>
                GetElement(t).RotateUsing(
                    angle,
                    egaAxisPoint,
                    egaAxisVector
                )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RotateUsing(LinFloat64PolarAngleTimeSignal angle, LinFloat64Vector2D egaAxisPoint)
    {
        return Create(
            GeometricSpace,
            ParameterRange
                .Intersect(angle.TimeRange),
            t =>
                GetElement(t).RotateUsing(
                    angle.GetAngle(t),
                    egaAxisPoint
                )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RotateUsing(LinFloat64PolarAngleTimeSignal angle, LinFloat64Vector3D egaAxisPoint, LinFloat64Vector3D egaAxisVector)
    {
        return Create(
            GeometricSpace,
            ParameterRange
                .Intersect(angle.TimeRange),
            t =>
                GetElement(t).RotateUsing(
                    angle.GetAngle(t),
                    egaAxisPoint,
                    egaAxisVector
                )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RotateUsing(LinFloat64PolarAngleTimeSignal angle, Float64Path2D egaAxisPoint)
    {
        return Create(
            GeometricSpace,
            ParameterRange
                .Intersect(angle.TimeRange)
                .Intersect(egaAxisPoint.TimeRange),
            t =>
                GetElement(t).RotateUsing(
                    angle.GetAngle(t),
                    egaAxisPoint.GetValue(t)
                )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RotateUsing(LinFloat64PolarAngleTimeSignal angle, Float64Path3D egaAxisPoint, Float64Path3D egaAxisVector)
    {
        return Create(
            GeometricSpace,
            ParameterRange
                .Intersect(angle.TimeRange)
                .Intersect(egaAxisPoint.TimeRange)
                .Intersect(egaAxisVector.TimeRange),
            t =>
                GetElement(t).RotateUsing(
                    angle.GetAngle(t),
                    egaAxisPoint.GetValue(t),
                    egaAxisVector.GetValue(t)
                )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ReflectOn(Float64ConformalElement element2)
    {
        return Create(
            GeometricSpace,
            ParameterRange,
            t => GetElement(t).ReflectOn(element2)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ReflectOn(Float64ConformalParametricElement element2)
    {
        return Create(
            GeometricSpace,
            ParameterRange.Intersect(element2.ParameterRange),
            t => GetElement(t).ReflectOn(element2.GetElement(t))
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ProjectOn(Float64ConformalElement element2)
    {
        return Create(
            GeometricSpace,
            ParameterRange,
            t => GetElement(t).ProjectOn(element2)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ProjectOn(Float64ConformalParametricElement element2)
    {
        return Create(
            GeometricSpace,
            ParameterRange.Intersect(element2.ParameterRange),
            t => GetElement(t).ProjectOn(element2.GetElement(t))
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64Path2D ProjectPositionOnFlat2D(Float64ConformalFlat flat)
    {
        return Float64ComputedPath2D.Finite(
            ParameterRange,
            t =>
                GetElement(t).ProjectPositionOnFlat2D(flat)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64Path2D ProjectPositionOnFlat2D(Float64ConformalParametricElement flat)
    {
        return Float64ComputedPath2D.Finite(
            ParameterRange.Intersect(flat.ParameterRange),
            t =>
            {
                var el = flat.GetElement(t);

                return el is Float64ConformalFlat flatElement
                    ? GetElement(t).ProjectPositionOnFlat2D(flatElement)
                    : LinFloat64Vector2D.Zero;
            }
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64Path3D ProjectPositionOnFlat3D(Float64ConformalFlat flat)
    {
        return Float64ComputedPath3D.Finite(
            ParameterRange,
            t =>
                GetElement(t).ProjectPositionOnFlat3D(flat)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64Path3D ProjectPositionOnFlat3D(Float64ConformalParametricElement flat)
    {
        return Float64ComputedPath3D.Finite(
            ParameterRange.Intersect(flat.ParameterRange),
            t =>
            {
                var el = flat.GetElement(t);

                return el is Float64ConformalFlat flatElement
                    ? GetElement(t).ProjectPositionOnFlat3D(flatElement)
                    : LinFloat64Vector3D.Zero;
            }
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement Meet(Float64ConformalElement element2)
    {
        return Create(
            GeometricSpace,
            ParameterRange,
            t => GetElement(t).Meet(element2)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement Meet(Float64ConformalParametricElement element2)
    {
        return Create(
            GeometricSpace,
            ParameterRange.Intersect(element2.ParameterRange),
            t => GetElement(t).Meet(element2.GetElement(t))
        );
    }





}