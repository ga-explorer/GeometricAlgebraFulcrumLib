using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Visualizer;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.BabylonJs.Composers;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Animations;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Basic;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Curves;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Styles;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Surfaces;
using GeometricAlgebraFulcrumLib.Modeling.Signals;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Bivectors2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Bivectors3D;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Trivectors3D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors3D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors3D.Float64.Composers;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Extensions;
using GeometricAlgebraFulcrumLib.Utilities.Web.Colors;
using GeometricAlgebraFulcrumLib.Utilities.Web.LaTeX.KaTeX;
using SixLabors.ImageSharp;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Visualizer;

public class Float64ConformalVisualizer
{
    public Float64ConformalSpace GeometricSpace { get; }

    public Float64ConformalVisualizerDirectionStyle DirectionStyle { get; }

    public Float64ConformalVisualizerTangentStyle TangentStyle { get; }

    public Float64ConformalVisualizerFlatStyle FlatStyle { get; }

    public Float64ConformalVisualizerRoundStyle RoundStyle { get; }

    public GrBabylonJsGeometryAnimationComposer AnimationComposer { get; set; }

    public Float64SamplingSpecs SamplingSpecs 
        => AnimationComposer.SceneSamplingSpecs;

    public GrBabylonJsSceneComposer SceneComposer 
        => AnimationComposer.SceneComposer;

    public WclKaTeXComposer KaTeXComposer 
        => AnimationComposer.KaTeXComposer;


    internal Float64ConformalVisualizer(Float64ConformalSpace cgaGeometricSpace)
    {
        GeometricSpace = cgaGeometricSpace;

        DirectionStyle = new Float64ConformalVisualizerDirectionStyle(this, 0.08);
        TangentStyle = new Float64ConformalVisualizerTangentStyle(this, 0.08);
        FlatStyle = new Float64ConformalVisualizerFlatStyle(this, 0.08, 6);
        RoundStyle = new Float64ConformalVisualizerRoundStyle(this, 0.08);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected IReadOnlyList<int> GetInvalidFrameIndices(Float64ConformalParametricElement element, CGaBladeKind kind, int egaDirectionGrade)
    {
        return SamplingSpecs
            .GetSampleIndexValuePairs(element.GetElement)
            .Where(indexElement =>
                indexElement.Value.Specs.Kind != kind ||
                indexElement.Value.Specs.VGaDirectionGrade != egaDirectionGrade
            ).SelectToImmutableArray(
                indexElement => indexElement.Key
            );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected IReadOnlyList<int> GetDirectionPointInvalidFrameIndices(Float64ConformalParametricElement element)
    {
        return GetInvalidFrameIndices(
            element,
            CGaBladeKind.Direction,
            0
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected IReadOnlyList<int> GetDirectionLineInvalidFrameIndices(Float64ConformalParametricElement element)
    {
        return GetInvalidFrameIndices(
            element,
            CGaBladeKind.Direction,
            1
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected IReadOnlyList<int> GetDirectionPlaneInvalidFrameIndices(Float64ConformalParametricElement element)
    {
        return GetInvalidFrameIndices(
            element,
            CGaBladeKind.Direction,
            2
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected IReadOnlyList<int> GetDirectionVolumeInvalidFrameIndices(Float64ConformalParametricElement element)
    {
        return GetInvalidFrameIndices(
            element,
            CGaBladeKind.Direction,
            3
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected IReadOnlyList<int> GetTangentPointInvalidFrameIndices(Float64ConformalParametricElement element)
    {
        return GetInvalidFrameIndices(
            element,
            CGaBladeKind.Tangent,
            0
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected IReadOnlyList<int> GetTangentLineInvalidFrameIndices(Float64ConformalParametricElement element)
    {
        return GetInvalidFrameIndices(
            element,
            CGaBladeKind.Tangent,
            1
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected IReadOnlyList<int> GetTangentPlaneInvalidFrameIndices(Float64ConformalParametricElement element)
    {
        return GetInvalidFrameIndices(
            element,
            CGaBladeKind.Tangent,
            2
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected IReadOnlyList<int> GetTangentVolumeInvalidFrameIndices(Float64ConformalParametricElement element)
    {
        return GetInvalidFrameIndices(
            element,
            CGaBladeKind.Tangent,
            3
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected IReadOnlyList<int> GetFlatPointInvalidFrameIndices(Float64ConformalParametricElement element)
    {
        return GetInvalidFrameIndices(
            element,
            CGaBladeKind.Flat,
            0
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected IReadOnlyList<int> GetFlatLineInvalidFrameIndices(Float64ConformalParametricElement element)
    {
        return GetInvalidFrameIndices(
            element,
            CGaBladeKind.Flat,
            1
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected IReadOnlyList<int> GetFlatPlaneInvalidFrameIndices(Float64ConformalParametricElement element)
    {
        return GetInvalidFrameIndices(
            element,
            CGaBladeKind.Flat,
            2
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected IReadOnlyList<int> GetFlatVolumeInvalidFrameIndices(Float64ConformalParametricElement element)
    {
        return GetInvalidFrameIndices(
            element,
            CGaBladeKind.Flat,
            3
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected IReadOnlyList<int> GetRoundPointInvalidFrameIndices(Float64ConformalParametricElement element)
    {
        return GetInvalidFrameIndices(
            element,
            CGaBladeKind.Round,
            0
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected IReadOnlyList<int> GetRoundPointPairInvalidFrameIndices(Float64ConformalParametricElement element)
    {
        return GetInvalidFrameIndices(
            element,
            CGaBladeKind.Round,
            1
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected IReadOnlyList<int> GetRoundCircleInvalidFrameIndices(Float64ConformalParametricElement element)
    {
        return GetInvalidFrameIndices(
            element,
            CGaBladeKind.Round,
            2
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected IReadOnlyList<int> GetRoundSphereInvalidFrameIndices(Float64ConformalParametricElement element)
    {
        return GetInvalidFrameIndices(
            element,
            CGaBladeKind.Round,
            3
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVisualizer SetAnimationComposer(GrBabylonJsGeometryAnimationComposer animationComposer)
    {
        AnimationComposer = animationComposer;

        return this;
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVisualizer BeginDrawing2D(string workingFolder, Float64SamplingSpecs samplingSpecs)
    {
        return BeginDrawing2D(
            new GrBabylonJsGeometryAnimationComposer(workingFolder, samplingSpecs)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVisualizer BeginDrawing2D(string workingFolder, int samplingRate = 1, double maxTime = 1)
    {
        return BeginDrawing2D(
            new GrBabylonJsGeometryAnimationComposer(workingFolder, samplingRate, maxTime)
        );
    }

    public Float64ConformalVisualizer BeginDrawing2D(GrBabylonJsGeometryAnimationComposer animationComposer)
    {
        SetAnimationComposer(animationComposer);

        AnimationComposer.BeginDrawing2D();

        DirectionStyle.SetStyle(0.08);
        TangentStyle.SetStyle(0.08);
        FlatStyle.SetStyle(0.08, 6);
        RoundStyle.SetStyle(0.08);

        return this;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVisualizer BeginDrawing3D(string workingFolder, Float64SamplingSpecs samplingSpecs)
    {
        return BeginDrawing3D(
            new GrBabylonJsGeometryAnimationComposer(workingFolder, samplingSpecs)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVisualizer BeginDrawing3D(string workingFolder, int samplingRate = 1, double maxTime = 1)
    {
        return BeginDrawing3D(
            new GrBabylonJsGeometryAnimationComposer(workingFolder, samplingRate, maxTime)
        );
    }

    public Float64ConformalVisualizer BeginDrawing3D(GrBabylonJsGeometryAnimationComposer animationComposer)
    {
        SetAnimationComposer(animationComposer);

        AnimationComposer.BeginDrawing3D();

        DirectionStyle.SetStyle(0.08);
        TangentStyle.SetStyle(0.08);
        FlatStyle.SetStyle(0.08, 6);
        RoundStyle.SetStyle(0.08);

        return this;
    }


    public Float64ConformalVisualizer SetDirectionStyle(double thickness, bool drawPosition = true, double directionRadius = 1, double AttitudeNormalRadius = 1, double auxGeometryColorAlpha = 0.5)
    {
        DirectionStyle.SetStyle(
            thickness,
            drawPosition,
            directionRadius,
            AttitudeNormalRadius,
            auxGeometryColorAlpha
        );

        return this;
    }

    public Float64ConformalVisualizer SetTangentStyle(double thickness, bool drawPosition = true, double directionRadius = 1, double AttitudeNormalRadius = 1, double auxGeometryColorAlpha = 0.5)
    {
        TangentStyle.SetStyle(
            thickness,
            drawPosition,
            directionRadius,
            AttitudeNormalRadius,
            auxGeometryColorAlpha
        );

        return this;
    }

    public Float64ConformalVisualizer SetFlatStyle(double thickness, double radius, bool drawPosition = true, double directionRadius = 1, double AttitudeNormalRadius = 1, double auxGeometryColorAlpha = 0.5)
    {
        FlatStyle.SetStyle(
            thickness,
            radius,
            drawPosition,
            directionRadius,
            AttitudeNormalRadius,
            auxGeometryColorAlpha
        );

        return this;
    }

    public Float64ConformalVisualizer SetRoundStyle(double thickness, bool drawCenter = true, bool drawSphere = true, double directionRadius = 1, double AttitudeNormalRadius = 1, double auxGeometryColorAlpha = 0.5)
    {
        RoundStyle.SetStyle(
            thickness,
            drawCenter,
            drawSphere,
            directionRadius,
            AttitudeNormalRadius,
            auxGeometryColorAlpha
        );

        return this;
    }


    public Float64ConformalVisualizer DrawDirectionPoint2D(Color color, LinFloat64Vector2D position)
    {
        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("point"),
                DirectionStyle.GetPointVisualStyle(color),
                position.ToXyLinVector3D()
            )
        );

        return this;
    }

    public Float64ConformalVisualizer DrawDirectionPoint2D(Color color, Float64Path2D position)
    {
        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                DirectionStyle.GetPointVisualStyle(color),
                SamplingSpecs.CreateXyAnimatedVector3D(position)
            )
        );

        return this;
    }

    public Float64ConformalVisualizer DrawDirectionPoint2D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.PositionToParametricCurve2D()
            );

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                DirectionStyle.GetPointVisualStyle(color),
                animatedPosition
            )
        );

        return this;
    }


    public Float64ConformalVisualizer DrawDirectionPoint3D(Color color, LinFloat64Vector3D position)
    {
        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("point"),
                DirectionStyle.GetPointVisualStyle(color),
                position
            )
        );

        return this;
    }

    public Float64ConformalVisualizer DrawDirectionPoint3D(Color color, Float64Path3D position)
    {
        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                DirectionStyle.GetPointVisualStyle(color),
                SamplingSpecs.CreateAnimatedVector3D(position)
            )
        );

        return this;
    }

    public Float64ConformalVisualizer DrawDirectionPoint3D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(
                element.PositionToParametricCurve3D()
            );

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                DirectionStyle.GetPointVisualStyle(color),
                animatedPosition
            )
        );

        return this;
    }


    public Float64ConformalVisualizer DrawDirectionLine2D(Color color, LinFloat64Vector2D position, LinFloat64Vector2D direction)
    {
        if (DirectionStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    DirectionStyle.GetPointVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness * 1.5
                    ),
                    position.ToXyLinVector3D()
                )
            );
        }

        if (DirectionStyle.DrawDirection)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    position.ToXyLinVector3D(),
                    direction.SetLength(DirectionStyle.DirectionRadius).ToXyLinVector3D()
                )
            );
        }

        if (DirectionStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    position.ToXyLinVector3D(),
                    direction.ToXyLinVector3D(),
                    DirectionStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawDirectionLine2D(Color color, Float64Path2D position, Float64Path2D direction)
    {
        var animatedPosition =
            SamplingSpecs.CreateXyAnimatedVector3D(position);

        var animatedDirection =
            SamplingSpecs.CreateXyAnimatedVector3D(direction);

        if (DirectionStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    DirectionStyle.GetPointVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (DirectionStyle.DrawDirection)
        {
            var animatedScaledVector =
                SamplingSpecs.CreateAnimatedVector3D(t =>
                    direction.GetValue(t).SetLength(DirectionStyle.DirectionRadius).ToXyLinVector3D()
                );

            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    animatedPosition,
                    animatedScaledVector
                )
            );
        }

        if (DirectionStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    animatedPosition,
                    animatedDirection,
                    DirectionStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawDirectionLine2D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.PositionToParametricCurve2D()
            );

        var animatedDirection =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.DirectionToParametricCurve2D()
            );

        var animatedNormal =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.AttitudeNormalToParametricCurve2D()
            );

        if (DirectionStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    DirectionStyle.GetPointVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (DirectionStyle.DrawDirection)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    animatedPosition,
                    animatedDirection.SetLength(DirectionStyle.DirectionRadius)
                )
            );
        }

        if (DirectionStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal.SetLength(RoundStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }


    public Float64ConformalVisualizer DrawDirectionLine3D(Color color, LinFloat64Vector3D position, LinFloat64Vector3D direction)
    {
        if (DirectionStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    DirectionStyle.GetPointVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness * 1.5
                    ),
                    position
                )
            );
        }

        if (DirectionStyle.DrawDirection)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    position,
                    direction.SetLength(DirectionStyle.DirectionRadius)
                )
            );
        }

        if (DirectionStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    position,
                    direction,
                    DirectionStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawDirectionLine3D(Color color, Float64Path3D position, Float64Path3D direction)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(position);

        var animatedDirection =
            SamplingSpecs.CreateAnimatedVector3D(direction);

        if (DirectionStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    DirectionStyle.GetPointVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (DirectionStyle.DrawDirection)
        {
            var animatedScaledVector =
                SamplingSpecs.CreateAnimatedVector3D(t =>
                    direction.GetValue(t).SetLength(DirectionStyle.DirectionRadius)
                );

            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    animatedPosition,
                    animatedScaledVector
                )
            );
        }

        if (DirectionStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    animatedPosition,
                    animatedDirection,
                    DirectionStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawDirectionLine3D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(
                element.PositionToParametricCurve3D()
            );

        var animatedDirection =
            SamplingSpecs.CreateAnimatedVector3D(
                element.DirectionToParametricCurve3D()
            );

        if (DirectionStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    DirectionStyle.GetPointVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (DirectionStyle.DrawDirection)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    animatedPosition,
                    animatedDirection.SetLength(DirectionStyle.DirectionRadius)
                )
            );
        }

        if (DirectionStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    animatedPosition,
                    animatedDirection,
                    DirectionStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }


    public Float64ConformalVisualizer DrawDirectionPlane2D(Color color, LinFloat64Vector2D position, LinFloat64Bivector2D direction)
    {
        if (DirectionStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    DirectionStyle.GetPointVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness * 1.5
                    ),
                    position.ToXyLinVector3D()
                )
            );
        }

        var normal =
            direction.ToXyBivector3D().DirectionToUnitNormal3D(LinFloat64Vector3D.UnitSymmetric);

        if (DirectionStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    position.ToXyLinVector3D(),
                    normal,
                    DirectionStyle.AttitudeNormalRadius
                )
            );
        }

        if (DirectionStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    position.ToXyLinVector3D(),
                    normal.SetLength(DirectionStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawDirectionPlane2D(Color color, Float64Path2D position, IParametricBivector2D direction)
    {
        var animatedPosition =
            SamplingSpecs.CreateXyAnimatedVector3D(position);

        if (DirectionStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    DirectionStyle.GetPointVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        var animatedNormal =
            SamplingSpecs.CreateAnimatedVector3D(
                direction
                    .ToParametricCurve3D(b =>
                        b.ToXyBivector3D().DirectionToUnitNormal3D(LinFloat64Vector3D.UnitSymmetric)
                    )
            );

        if (DirectionStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal,
                    DirectionStyle.AttitudeNormalRadius
                )
            );
        }

        if (DirectionStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal.SetLength(DirectionStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawDirectionPlane2D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.PositionToParametricCurve2D()
            );

        var animatedNormal =
            SamplingSpecs.CreateAnimatedVector3D(
                element
                    .DirectionToParametricBivector2D()
                    .XyDirectionToNormal3D(LinFloat64Vector3D.UnitSymmetric)
            );

        if (DirectionStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    DirectionStyle.GetPointVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (DirectionStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal,
                    DirectionStyle.AttitudeNormalRadius
                )
            );
        }

        if (DirectionStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal.SetLength(DirectionStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }


    public Float64ConformalVisualizer DrawDirectionPlane3D(Color color, LinFloat64Vector3D position, LinFloat64Bivector3D direction)
    {
        var normal =
            direction.DirectionToUnitNormal3D(LinFloat64Vector3D.UnitSymmetric);

        if (DirectionStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    DirectionStyle.GetPointVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness * 1.5
                    ),
                    position
                )
            );
        }

        if (DirectionStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    DirectionStyle.GetBivectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    position,
                    normal,
                    DirectionStyle.AttitudeNormalRadius
                )
            );
        }

        if (DirectionStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    position,
                    normal.SetLength(DirectionStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawDirectionPlane3D(Color color, Float64Path3D position, IParametricBivector3D direction)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(position);

        var animatedNormal =
            SamplingSpecs.CreateAnimatedVector3D(
                direction.GetNormalVectorCurve()
            );

        if (DirectionStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    DirectionStyle.GetPointVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (DirectionStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    DirectionStyle.GetBivectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal,
                    DirectionStyle.AttitudeNormalRadius
                )
            );
        }

        if (DirectionStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal.SetLength(DirectionStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawDirectionPlane3D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(
                element.PositionToParametricCurve3D()
            );

        var animatedNormal =
            SamplingSpecs.CreateAnimatedVector3D(
                element.AttitudeNormalToParametricCurve3D()
            );

        if (DirectionStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    DirectionStyle.GetPointVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (DirectionStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal,
                    DirectionStyle.AttitudeNormalRadius
                )
            );
        }

        if (DirectionStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    DirectionStyle.GetVectorVisualStyle(
                        color.SetAlpha(DirectionStyle.AuxGeometryColorAlpha),
                        DirectionStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal.SetLength(DirectionStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }


    public Float64ConformalVisualizer DrawDirection(Color color, Float64ConformalDirection element)
    {
        if (GeometricSpace.Is4D)
            return element.Attitude.Grade switch
            {
                0 => DrawDirectionPoint2D(color, element.PositionToVector2D()),
                1 => DrawDirectionLine2D(color, element.PositionToVector2D(), element.AttitudeToVector2D()),
                2 => DrawDirectionPlane2D(color, element.PositionToVector2D(), element.AttitudeToBivector2D()),
                _ => this
            };

        if (GeometricSpace.Is5D)
            return element.Attitude.Grade switch
            {
                0 => DrawDirectionPoint3D(color, element.PositionToVector3D()),
                1 => DrawDirectionLine3D(color, element.PositionToVector3D(), element.AttitudeToVector3D()),
                2 => DrawDirectionPlane3D(color, element.PositionToVector3D(), element.AttitudeToBivector3D()),
                _ => this
            };

        throw new InvalidOperationException();
    }


    public Float64ConformalVisualizer DrawTangentPoint2D(Color color, LinFloat64Vector2D position)
    {
        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("point"),
                TangentStyle.GetPointVisualStyle(color),
                position.ToXyLinVector3D()
            )
        );

        return this;
    }

    public Float64ConformalVisualizer DrawTangentPoint2D(Color color, Float64Path2D position)
    {
        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                TangentStyle.GetPointVisualStyle(color),
                SamplingSpecs.CreateXyAnimatedVector3D(position)
            )
        );

        return this;
    }

    public Float64ConformalVisualizer DrawTangentPoint2D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.PositionToParametricCurve2D()
            );

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                TangentStyle.GetPointVisualStyle(color),
                animatedPosition
            )
        );

        return this;
    }


    public Float64ConformalVisualizer DrawTangentPoint3D(Color color, LinFloat64Vector3D position)
    {
        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("point"),
                TangentStyle.GetPointVisualStyle(color),
                position
            )
        );

        return this;
    }

    public Float64ConformalVisualizer DrawTangentPoint3D(Color color, Float64Path3D position)
    {
        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                TangentStyle.GetPointVisualStyle(color),
                SamplingSpecs.CreateAnimatedVector3D(position)
            )
        );

        return this;
    }

    public Float64ConformalVisualizer DrawTangentPoint3D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(
                element.PositionToParametricCurve3D()
            );

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                TangentStyle.GetPointVisualStyle(color),
                animatedPosition
            )
        );

        return this;
    }


    public Float64ConformalVisualizer DrawTangentLine2D(Color color, LinFloat64Vector2D position, LinFloat64Vector2D direction)
    {
        if (TangentStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    TangentStyle.GetPointVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness * 1.5
                    ),
                    position.ToXyLinVector3D()
                )
            );
        }

        if (TangentStyle.DrawDirection)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    position.ToXyLinVector3D(),
                    direction.SetLength(TangentStyle.DirectionRadius).ToXyLinVector3D()
                )
            );
        }

        if (TangentStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    position.ToXyLinVector3D(),
                    direction.ToXyLinVector3D(),
                    TangentStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawTangentLine2D(Color color, Float64Path2D position, Float64Path2D direction)
    {
        var animatedPosition =
            SamplingSpecs.CreateXyAnimatedVector3D(position);

        var animatedDirection =
            SamplingSpecs.CreateXyAnimatedVector3D(direction);

        if (TangentStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    TangentStyle.GetPointVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (TangentStyle.DrawDirection)
        {
            var animatedScaledVector =
                SamplingSpecs.CreateAnimatedVector3D(t =>
                    direction.GetValue(t).SetLength(TangentStyle.DirectionRadius).ToXyLinVector3D()
                );

            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    animatedPosition,
                    animatedScaledVector
                )
            );
        }

        if (TangentStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    animatedPosition,
                    animatedDirection,
                    TangentStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawTangentLine2D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.PositionToParametricCurve2D()
            );

        var animatedDirection =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.DirectionToParametricCurve2D()
            );

        var animatedNormal =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.AttitudeNormalToParametricCurve2D()
            );

        if (TangentStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    TangentStyle.GetPointVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (TangentStyle.DrawDirection)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    animatedPosition,
                    animatedDirection.SetLength(TangentStyle.DirectionRadius)
                )
            );
        }

        if (TangentStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal.SetLength(TangentStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }


    public Float64ConformalVisualizer DrawTangentLine3D(Color color, LinFloat64Vector3D position, LinFloat64Vector3D direction)
    {
        if (TangentStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    TangentStyle.GetPointVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness * 1.5
                    ),
                    position
                )
            );
        }

        if (TangentStyle.DrawDirection)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    position,
                    direction.SetLength(TangentStyle.DirectionRadius)
                )
            );
        }

        if (TangentStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    position,
                    direction,
                    TangentStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawTangentLine3D(Color color, Float64Path3D position, Float64Path3D direction)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(position);

        var animatedDirection =
            SamplingSpecs.CreateAnimatedVector3D(direction);

        if (TangentStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    TangentStyle.GetPointVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (TangentStyle.DrawDirection)
        {
            var animatedScaledVector =
                SamplingSpecs.CreateAnimatedVector3D(t =>
                    direction.GetValue(t).SetLength(TangentStyle.DirectionRadius)
                );

            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    animatedPosition,
                    animatedScaledVector
                )
            );
        }

        if (TangentStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    animatedPosition,
                    animatedDirection,
                    TangentStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawTangentLine3D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(
                element.PositionToParametricCurve3D()
            );

        var animatedDirection =
            SamplingSpecs.CreateAnimatedVector3D(
                element.DirectionToParametricCurve3D()
            );

        if (TangentStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    TangentStyle.GetPointVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (TangentStyle.DrawDirection)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    animatedPosition,
                    animatedDirection.SetLength(TangentStyle.AuxGeometryColorAlpha)
                )
            );
        }

        if (TangentStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    animatedPosition,
                    animatedDirection,
                    TangentStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }


    public Float64ConformalVisualizer DrawTangentPlane2D(Color color, LinFloat64Vector2D position, LinFloat64Bivector2D direction)
    {
        if (TangentStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    TangentStyle.GetPointVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness * 1.5
                    ),
                    position.ToXyLinVector3D()
                )
            );
        }

        var normal =
            direction.ToXyBivector3D().DirectionToUnitNormal3D(LinFloat64Vector3D.UnitSymmetric);

        if (TangentStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    position.ToXyLinVector3D(),
                    normal,
                    TangentStyle.AttitudeNormalRadius
                )
            );
        }

        if (TangentStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    position.ToXyLinVector3D(),
                    normal.SetLength(TangentStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawTangentPlane2D(Color color, Float64Path2D position, IParametricBivector2D direction)
    {
        var animatedPosition =
            SamplingSpecs.CreateXyAnimatedVector3D(position);

        var animatedNormal =
            SamplingSpecs.CreateAnimatedVector3D(
                direction
                    .ToParametricCurve3D(b =>
                        b.ToXyBivector3D().DirectionToUnitNormal3D(LinFloat64Vector3D.UnitSymmetric)
                    )
            );

        if (TangentStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    TangentStyle.GetPointVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (TangentStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal,
                    TangentStyle.AttitudeNormalRadius
                )
            );
        }

        if (TangentStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal.SetLength(TangentStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawTangentPlane2D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.PositionToParametricCurve2D()
            );

        var animatedNormal =
            SamplingSpecs.CreateAnimatedVector3D(
                element
                    .DirectionToParametricBivector2D()
                    .XyDirectionToNormal3D(LinFloat64Vector3D.UnitSymmetric)
            );

        if (TangentStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    TangentStyle.GetPointVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (TangentStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal,
                    TangentStyle.AttitudeNormalRadius
                )
            );
        }

        if (TangentStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal.SetLength(TangentStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }


    public Float64ConformalVisualizer DrawTangentPlane3D(Color color, LinFloat64Vector3D position, LinFloat64Bivector3D direction)
    {
        var normal =
            direction.DirectionToUnitNormal3D(LinFloat64Vector3D.UnitSymmetric);

        if (TangentStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    TangentStyle.GetPointVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness * 1.5
                    ),
                    position
                )
            );
        }

        if (TangentStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    position,
                    normal,
                    TangentStyle.AttitudeNormalRadius
                )
            );
        }

        if (TangentStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    position,
                    normal.SetLength(TangentStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawTangentPlane3D(Color color, Float64Path3D position, IParametricBivector3D direction)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(position);

        if (TangentStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    TangentStyle.GetPointVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        var animatedNormal =
            SamplingSpecs.CreateAnimatedVector3D(
                direction.GetNormalVectorCurve()
            );

        if (TangentStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal,
                    TangentStyle.AttitudeNormalRadius
                )
            );
        }

        if (TangentStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal.SetLength(TangentStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawTangentPlane3D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(
                element.PositionToParametricCurve3D()
            );

        var animatedNormal =
            SamplingSpecs.CreateAnimatedVector3D(
                element.AttitudeNormalToParametricCurve3D()
            );

        if (TangentStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    TangentStyle.GetPointVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (TangentStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal,
                    TangentStyle.AttitudeNormalRadius
                )
            );
        }

        if (TangentStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    TangentStyle.GetVectorVisualStyle(
                        color.SetAlpha(TangentStyle.AuxGeometryColorAlpha),
                        TangentStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal.SetLength(TangentStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }


    public Float64ConformalVisualizer DrawTangent(Color color, Float64ConformalTangent element)
    {
        if (GeometricSpace.Is4D)
            return element.Attitude.Grade switch
            {
                0 => DrawTangentPoint2D(color, element.PositionToVector2D()),
                1 => DrawTangentLine2D(color, element.PositionToVector2D(), element.AttitudeToVector2D()),
                2 => DrawTangentPlane2D(color, element.PositionToVector2D(), element.AttitudeToBivector2D()),
                _ => this
            };

        if (GeometricSpace.Is5D)
            return element.Attitude.Grade switch
            {
                0 => DrawTangentPoint3D(color, element.PositionToVector3D()),
                1 => DrawTangentLine3D(color, element.PositionToVector3D(), element.AttitudeToVector3D()),
                2 => DrawTangentPlane3D(color, element.PositionToVector3D(), element.AttitudeToBivector3D()),
                _ => this
            };

        throw new InvalidOperationException();
    }


    public Float64ConformalVisualizer DrawFlatPoint2D(Color color, LinFloat64Vector2D position)
    {
        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("point"),
                FlatStyle.GetPointVisualStyle(color),
                position.ToXyLinVector3D()
            )
        );

        return this;
    }

    public Float64ConformalVisualizer DrawFlatPoint2D(Color color, Float64Path2D position)
    {
        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                FlatStyle.GetPointVisualStyle(color),
                SamplingSpecs.CreateXyAnimatedVector3D(position)
            )
        );

        return this;
    }

    public Float64ConformalVisualizer DrawFlatPoint2D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.PositionToParametricCurve2D()
            );

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                FlatStyle.GetPointVisualStyle(color),
                animatedPosition
            )
        );

        return this;
    }


    public Float64ConformalVisualizer DrawFlatPoint3D(Color color, LinFloat64Vector3D position)
    {
        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("point"),
                FlatStyle.GetPointVisualStyle(color),
                position
            )
        );

        return this;
    }

    public Float64ConformalVisualizer DrawFlatPoint3D(Color color, Float64Path3D position)
    {
        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                FlatStyle.GetPointVisualStyle(color),
                SamplingSpecs.CreateAnimatedVector3D(position)
            )
        );

        return this;
    }

    public Float64ConformalVisualizer DrawFlatPoint3D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(
                element.PositionToParametricCurve3D()
            );

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                FlatStyle.GetPointVisualStyle(color),
                animatedPosition
            )
        );

        return this;
    }


    public Float64ConformalVisualizer DrawFlatLine2D(Color color, LinFloat64Vector2D position, LinFloat64Vector2D direction)
    {
        SceneComposer.AddLineSegment(
            GrVisualLineSegment3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("lineSegment"),
                FlatStyle.GetLineVisualStyle(color),
                (position - direction.SetLength(FlatStyle.Radius)).ToXyLinVector3D(),
                (position + direction.SetLength(FlatStyle.Radius)).ToXyLinVector3D()
            )
        );

        if (FlatStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    FlatStyle.GetPointVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness * 1.5
                    ),
                    position.ToXyLinVector3D()
                )
            );
        }

        if (FlatStyle.DrawDirection)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    position.ToXyLinVector3D(),
                    direction.SetLength(FlatStyle.DirectionRadius).ToXyLinVector3D()
                )
            );
        }

        if (FlatStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    position.ToXyLinVector3D(),
                    direction.ToXyLinVector3D(),
                    FlatStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawFlatLine2D(Color color, Float64Path2D position, Float64Path2D direction)
    {
        var animatedPosition =
            SamplingSpecs.CreateXyAnimatedVector3D(position);

        var animatedDirection =
            SamplingSpecs.CreateXyAnimatedVector3D(direction);

        var animatedPoint1 =
            SamplingSpecs.CreateAnimatedVector3D(t =>
                (position.GetValue(t) - direction.GetValue(t).SetLength(FlatStyle.Radius)).ToXyLinVector3D()
            );

        var animatedPoint2 =
            SamplingSpecs.CreateAnimatedVector3D(t =>
                (position.GetValue(t) + direction.GetValue(t).SetLength(FlatStyle.Radius)).ToXyLinVector3D()
            );

        SceneComposer.AddLineSegment(
            GrVisualLineSegment3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("lineSegment"),
                FlatStyle.GetLineVisualStyle(color),
                animatedPoint1,
                animatedPoint2
            )
        );

        if (FlatStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    FlatStyle.GetPointVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (FlatStyle.DrawDirection)
        {
            var animatedScaledVector =
                SamplingSpecs.CreateAnimatedVector3D(t =>
                    direction.GetValue(t).SetLength(FlatStyle.DirectionRadius).ToXyLinVector3D()
                );

            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    animatedPosition,
                    animatedScaledVector
                )
            );
        }

        if (FlatStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    animatedPosition,
                    animatedDirection,
                    FlatStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawFlatLine2D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.PositionToParametricCurve2D()
            );

        var animatedDirection =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.DirectionToParametricCurve2D()
            );

        var animatedNormal =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.AttitudeNormalToParametricCurve2D()
            //element.DirectionToParametricCurve2D().GetNormalCurve()
            );

        var animatedPoint1 =
            SamplingSpecs.CreateAnimatedVector3D(
                t =>
                {
                    var el =
                        element.GetElement(t);

                    return (el.PositionToVector2D() - el.AttitudeToVector2D(FlatStyle.Radius)).ToXyLinVector3D();
                }
            );

        var animatedPoint2 =
            SamplingSpecs.CreateAnimatedVector3D(
                t =>
                {
                    var el =
                        element.GetElement(t);

                    return (el.PositionToVector2D() + el.AttitudeToVector2D(FlatStyle.Radius)).ToXyLinVector3D();
                }
            );

        SceneComposer.AddLineSegment(
            GrVisualLineSegment3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("lineSegment"),
                FlatStyle.GetLineVisualStyle(color),
                animatedPoint1,
                animatedPoint2
            )
        );

        if (FlatStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    FlatStyle.GetPointVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (FlatStyle.DrawDirection)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    animatedPosition,
                    animatedDirection.SetLength(FlatStyle.DirectionRadius)
                )
            );
        }

        if (FlatStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal.SetLength(FlatStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }


    public Float64ConformalVisualizer DrawFlatLine3D(Color color, LinFloat64Vector3D position, LinFloat64Vector3D direction)
    {
        SceneComposer.AddLineSegment(
            GrVisualLineSegment3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("lineSegment"),
                FlatStyle.GetLineVisualStyle(color),
                position - direction.SetLength(FlatStyle.Radius),
                position + direction.SetLength(FlatStyle.Radius)
            )
        );

        if (FlatStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    FlatStyle.GetPointVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness * 1.5
                    ),
                    position
                )
            );
        }

        if (FlatStyle.DrawDirection)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    position,
                    direction.SetLength(FlatStyle.DirectionRadius)
                )
            );
        }

        if (FlatStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    position,
                    direction,
                    FlatStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawFlatLine3D(Color color, Float64Path3D position, Float64Path3D direction)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(position);

        var animatedDirection =
            SamplingSpecs.CreateAnimatedVector3D(direction);

        var animatedPoint1 =
            SamplingSpecs.CreateAnimatedVector3D(t =>
                position.GetValue(t) - direction.GetValue(t).SetLength(FlatStyle.Radius)
            );

        var animatedPoint2 =
            SamplingSpecs.CreateAnimatedVector3D(t =>
                position.GetValue(t) + direction.GetValue(t).SetLength(FlatStyle.Radius)
            );

        SceneComposer.AddLineSegment(
            GrVisualLineSegment3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("lineSegment"),
                FlatStyle.GetLineVisualStyle(color),
                animatedPoint1,
                animatedPoint2
            )
        );

        if (FlatStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    FlatStyle.GetPointVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (FlatStyle.DrawDirection)
        {
            var animatedScaledVector =
                SamplingSpecs.CreateAnimatedVector3D(t =>
                    direction.GetValue(t).SetLength(FlatStyle.DirectionRadius)
                );

            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    animatedPosition,
                    animatedScaledVector
                )
            );
        }

        if (FlatStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    animatedPosition,
                    animatedDirection,
                    FlatStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawFlatLine3D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(
                element.PositionToParametricCurve3D()
            );

        var animatedDirection =
            SamplingSpecs.CreateAnimatedVector3D(
                element.DirectionToParametricCurve3D()
            );

        var animatedPoint1 =
            SamplingSpecs.CreateAnimatedVector3D(
                t =>
                {
                    var el =
                        element.GetElement(t);

                    return el.PositionToVector3D() - el.AttitudeToVector3D(FlatStyle.Radius);
                }
            );

        var animatedPoint2 =
            SamplingSpecs.CreateAnimatedVector3D(
                t =>
                {
                    var el =
                        element.GetElement(t);

                    return el.PositionToVector3D() + el.AttitudeToVector3D(FlatStyle.Radius);
                }
            );

        SceneComposer.AddLineSegment(
            GrVisualLineSegment3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("lineSegment"),
                FlatStyle.GetLineVisualStyle(color),
                animatedPoint1,
                animatedPoint2
            )
        );

        if (FlatStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    FlatStyle.GetPointVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (FlatStyle.DrawDirection)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    animatedPosition,
                    animatedDirection.SetLength(FlatStyle.DirectionRadius)
                )
            );
        }

        if (FlatStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    animatedPosition,
                    animatedDirection,
                    FlatStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }


    public Float64ConformalVisualizer DrawFlatPlane2D(Color color, LinFloat64Vector2D position, LinFloat64Bivector2D direction)
    {
        var normal =
            direction.ToXyBivector3D().DirectionToUnitNormal3D(LinFloat64Vector3D.UnitSymmetric);

        if (FlatStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    FlatStyle.GetPointVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness * 1.5
                    ),
                    position.ToXyLinVector3D()
                )
            );
        }

        if (FlatStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    position.ToXyLinVector3D(),
                    normal,
                    FlatStyle.AttitudeNormalRadius
                )
            );
        }

        if (FlatStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    position.ToXyLinVector3D(),
                    normal.SetLength(FlatStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawFlatPlane2D(Color color, Float64Path2D position, IParametricBivector2D direction)
    {
        var animatedPosition =
            SamplingSpecs.CreateXyAnimatedVector3D(position);

        var animatedNormal =
            SamplingSpecs.CreateAnimatedVector3D(
                direction
                    .ToParametricCurve3D(b =>
                        b.ToXyBivector3D().DirectionToUnitNormal3D(LinFloat64Vector3D.UnitSymmetric)
                    )
            );

        if (FlatStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    FlatStyle.GetPointVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (FlatStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal,
                    FlatStyle.AttitudeNormalRadius
                )
            );
        }

        if (FlatStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal.SetLength(FlatStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawFlatPlane2D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.PositionToParametricCurve2D()
            );

        var animatedNormal =
            SamplingSpecs.CreateAnimatedVector3D(
                element
                    .DirectionToParametricBivector2D()
                    .XyDirectionToNormal3D(LinFloat64Vector3D.UnitSymmetric)
            );

        if (FlatStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    FlatStyle.GetPointVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (FlatStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal,
                    FlatStyle.AttitudeNormalRadius
                )
            );
        }

        if (FlatStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal.SetLength(FlatStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }


    public Float64ConformalVisualizer DrawFlatPlane3D(Color color, LinFloat64Vector3D position, LinFloat64Bivector3D direction)
    {
        var normal =
            direction.DirectionToUnitNormal3D(LinFloat64Vector3D.UnitSymmetric);

        SceneComposer.AddDisc(
            GrVisualCircleSurface3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("disc"),
                FlatStyle.GetPlaneVisualStyle(color),
                position,
                normal,
                FlatStyle.Radius,
                false
            )
        );

        if (FlatStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    FlatStyle.GetPointVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness * 1.5
                    ),
                    position
                )
            );
        }

        if (FlatStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    position,
                    normal,
                    FlatStyle.AttitudeNormalRadius
                )
            );
        }

        if (FlatStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    position,
                    normal.SetLength(FlatStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawFlatPlane3D(Color color, Float64Path3D position, IParametricBivector3D direction)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(position);

        var animatedNormal =
            SamplingSpecs.CreateAnimatedVector3D(
                direction.GetNormalVectorCurve()
            );

        SceneComposer.AddDisc(
            GrVisualCircleSurface3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("disc"),
                FlatStyle.GetPlaneVisualStyle(color),
                animatedPosition,
                animatedNormal,
                FlatStyle.Radius,
                false
            )
        );

        if (FlatStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    FlatStyle.GetPointVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (FlatStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal,
                    FlatStyle.AttitudeNormalRadius
                )
            );
        }

        if (FlatStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal.SetLength(FlatStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawFlatPlane3D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(
                element.PositionToParametricCurve3D()
            );

        var animatedNormal =
            SamplingSpecs.CreateAnimatedVector3D(
                element.AttitudeNormalToParametricCurve3D()
            );

        SceneComposer.AddDisc(
            GrVisualCircleSurface3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("disc"),
                FlatStyle.GetPlaneVisualStyle(color),
                animatedPosition,
                animatedNormal,
                FlatStyle.Radius,
                false
            )
        );

        if (FlatStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    FlatStyle.GetPointVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (FlatStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal,
                    FlatStyle.AttitudeNormalRadius
                )
            );
        }

        if (FlatStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    FlatStyle.GetVectorVisualStyle(
                        color.SetAlpha(FlatStyle.AuxGeometryColorAlpha),
                        FlatStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal.SetLength(FlatStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }


    public Float64ConformalVisualizer DrawFlat(Color color, Float64ConformalFlat element)
    {
        if (GeometricSpace.Is4D)
            return element.Attitude.Grade switch
            {
                0 => DrawFlatPoint2D(color, element.PositionToVector2D()),
                1 => DrawFlatLine2D(color, element.PositionToVector2D(), element.AttitudeToVector2D()),
                2 => DrawFlatPlane2D(color, element.PositionToVector2D(), element.AttitudeToBivector2D()),
                _ => this
            };
        
        if (GeometricSpace.Is5D)
            return element.Attitude.Grade switch
            {
                0 => DrawFlatPoint3D(color, element.PositionToVector3D()),
                1 => DrawFlatLine3D(color, element.PositionToVector3D(), element.AttitudeToVector3D()),
                2 => DrawFlatPlane3D(color, element.PositionToVector3D(), element.AttitudeToBivector3D()),
                _ => this
            };

        throw new InvalidOperationException();
    }


    public Float64ConformalVisualizer DrawRoundPoint2D(Color color, LinFloat64Vector2D center)
    {
        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("point"),
                RoundStyle.GetPointVisualStyle(color),
                center.ToXyLinVector3D()
            )
        );

        return this;
    }

    public Float64ConformalVisualizer DrawRoundPoint2D(Color color, Float64Path2D center)
    {
        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                RoundStyle.GetPointVisualStyle(color),
                SamplingSpecs.CreateAnimatedVector3D(center.ToXyParametricCurve3D())
            )
        );

        return this;
    }

    public Float64ConformalVisualizer DrawRoundPoint2D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.PositionToParametricCurve2D()
            );

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                RoundStyle.GetPointVisualStyle(color),
                animatedPosition
            )
        );

        return this;
    }


    public Float64ConformalVisualizer DrawRoundPoint3D(Color color, LinFloat64Vector3D center)
    {
        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("point"),
                RoundStyle.GetPointVisualStyle(color),
                center
            )
        );

        return this;
    }

    public Float64ConformalVisualizer DrawRoundPoint3D(Color color, Float64Path3D center)
    {
        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                RoundStyle.GetPointVisualStyle(color),
                SamplingSpecs.CreateAnimatedVector3D(center)
            )
        );

        return this;
    }

    public Float64ConformalVisualizer DrawRoundPoint3D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(
                element.PositionToParametricCurve3D()
            );

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                RoundStyle.GetPointVisualStyle(color),
                animatedPosition
            )
        );

        return this;
    }


    public Float64ConformalVisualizer DrawRoundPointPair2D(Color color, LinFloat64Vector2D center, LinFloat64Vector2D direction, double radius)
    {
        var point1 = (center - direction.SetLength(radius)).ToXyLinVector3D();
        var point2 = (center + direction.SetLength(radius)).ToXyLinVector3D();

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("point"),
                RoundStyle.GetPointPairVisualStyle(color),
                point1
            )
        );

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("point"),
                RoundStyle.GetPointPairVisualStyle(color),
                point2
            )
        );

        SceneComposer.AddLineSegment(
            GrVisualLineSegment3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("line"),
                color.SetAlpha(RoundStyle.AuxGeometryColorAlpha).CreateDashedLineCurveStyle(5, 3, 16),
                point1,
                point2
            )
        );

        if (RoundStyle.DrawSphere)
        {
            SceneComposer.AddSphere(
                GrVisualSphereSurface3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("sphere"),
                    RoundStyle.GetSphereVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha)
                    ),
                    center.ToXyLinVector3D(),
                    radius
                )
            );
        }

        if (RoundStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness * 1.5
                    ),
                    center.ToXyLinVector3D()
                )
            );
        }

        if (RoundStyle.DrawDirection)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    center.ToXyLinVector3D(),
                    direction.SetLength(RoundStyle.DirectionRadius).ToXyLinVector3D()
                )
            );
        }

        if (RoundStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    center.ToXyLinVector3D(),
                    direction.ToXyLinVector3D(),
                    RoundStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawRoundPointPair2D(Color color, Float64Path2D center, Float64Path2D direction, Float64ScalarSignal radius)
    {
        var animatedCenter =
            SamplingSpecs.CreateXyAnimatedVector3D(center);

        var animatedDirection =
            SamplingSpecs.CreateXyAnimatedVector3D(direction);

        var animatedRadius =
            SamplingSpecs.CreateAnimatedScalar(radius);

        var animatedPoint1 =
            SamplingSpecs.CreateXyAnimatedVector3D(t =>
                center.GetValue(t) - direction.GetValue(t).SetLength(radius.GetValue(t))
            );

        var animatedPoint2 =
            SamplingSpecs.CreateXyAnimatedVector3D(t =>
                center.GetValue(t) + direction.GetValue(t).SetLength(radius.GetValue(t))
            );

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                RoundStyle.GetPointPairVisualStyle(color),
                animatedPoint1
            )
        );

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                RoundStyle.GetPointPairVisualStyle(color),
                animatedPoint2
            )
        );

        SceneComposer.AddLineSegment(
            GrVisualLineSegment3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("line"),
                color.SetAlpha(RoundStyle.AuxGeometryColorAlpha).CreateDashedLineCurveStyle(5, 3, 16),
                animatedPoint1,
                animatedPoint2
            )
        );

        if (RoundStyle.DrawSphere)
        {
            SceneComposer.AddSphere(
                GrVisualSphereSurface3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("sphere"),
                    RoundStyle.GetSphereVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha)
                    ),
                    animatedCenter,
                    animatedRadius
                )
            );
        }

        if (RoundStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness * 1.5
                    ),
                    animatedCenter
                )
            );
        }

        if (RoundStyle.DrawDirection)
        {
            var animatedScaledDirection =
                SamplingSpecs.CreateXyAnimatedVector3D(
                    t =>
                        direction.GetValue(t).SetLength(RoundStyle.DirectionRadius)
                );

            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    animatedCenter,
                    animatedScaledDirection
                )
            );
        }

        if (RoundStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    animatedCenter,
                    animatedDirection,
                    RoundStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawRoundPointPair2D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.PositionToParametricCurve2D()
            );

        var animatedDirection =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.DirectionToParametricCurve2D()
            );

        var animatedNormal =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.AttitudeNormalToParametricCurve2D()
            );

        var animatedRadius =
            SamplingSpecs.CreateAnimatedScalar(
                element.RealRadiusToTemporalScalar()
            );

        var animatedPoint1 =
            SamplingSpecs.CreateXyAnimatedVector3D(t =>
                {
                    var el = element.GetElement(t);

                    return el.PositionToVector2D() - el.AttitudeToVector2D().SetLength(el.RealRadius);
                }
            );

        var animatedPoint2 =
            SamplingSpecs.CreateXyAnimatedVector3D(t =>
                {
                    var el = element.GetElement(t);

                    return el.PositionToVector2D() + el.AttitudeToVector2D().SetLength(el.RealRadius);
                }
            );

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                RoundStyle.GetPointPairVisualStyle(color),
                animatedPoint1
            )
        );

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                RoundStyle.GetPointPairVisualStyle(color),
                animatedPoint2
            )
        );

        SceneComposer.AddLineSegment(
            GrVisualLineSegment3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("line"),
                color.SetAlpha(RoundStyle.AuxGeometryColorAlpha).CreateDashedLineCurveStyle(5, 3, 16),
                animatedPoint1,
                animatedPoint2
            )
        );

        if (RoundStyle.DrawSphere)
        {
            SceneComposer.AddSphere(
                GrVisualSphereSurface3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("sphere"),
                    RoundStyle.GetSphereVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha)
                    ),
                    animatedPosition,
                    animatedRadius
                )
            );
        }

        if (RoundStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (RoundStyle.DrawDirection)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    animatedPosition,
                    animatedDirection.SetLength(RoundStyle.DirectionRadius)
                )
            );
        }

        if (RoundStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal.SetLength(RoundStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }


    public Float64ConformalVisualizer DrawRoundPointPair3D(Color color, LinFloat64Vector3D center, LinFloat64Vector3D direction, double radius)
    {
        var point1 = center - direction.SetLength(radius);
        var point2 = center + direction.SetLength(radius);

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("point"),
                RoundStyle.GetPointPairVisualStyle(color),
                point1
            )
        );

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("point"),
                RoundStyle.GetPointPairVisualStyle(color),
                point2
            )
        );

        SceneComposer.AddLineSegment(
            GrVisualLineSegment3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("line"),
                color.SetAlpha(RoundStyle.AuxGeometryColorAlpha).CreateDashedLineCurveStyle(5, 3, 16),
                point1,
                point2
            )
        );

        if (RoundStyle.DrawSphere)
        {
            SceneComposer.AddSphere(
                GrVisualSphereSurface3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("sphere"),
                    RoundStyle.GetSphereVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha)
                    ),
                    center,
                    radius
                )
            );
        }

        if (RoundStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness * 1.5
                    ),
                    center
                )
            );
        }

        if (RoundStyle.DrawDirection)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    center,
                    direction.SetLength(RoundStyle.DirectionRadius)
                )
            );
        }

        if (RoundStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    center,
                    direction,
                    RoundStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawRoundPointPair3D(Color color, Float64Path3D center, Float64Path3D direction, Float64ScalarSignal radius)
    {
        var animatedCenter =
            SamplingSpecs.CreateAnimatedVector3D(center);

        var animatedDirection =
            SamplingSpecs.CreateAnimatedVector3D(direction);

        var animatedRadius =
            SamplingSpecs.CreateAnimatedScalar(radius);

        var animatedPoint1 =
            SamplingSpecs.CreateAnimatedVector3D(t =>
                center.GetValue(t) - direction.GetValue(t).SetLength(radius.GetValue(t))
            );

        var animatedPoint2 =
            SamplingSpecs.CreateAnimatedVector3D(t =>
                center.GetValue(t) + direction.GetValue(t).SetLength(radius.GetValue(t))
            );

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                RoundStyle.GetPointPairVisualStyle(color),
                animatedPoint1
            )
        );

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                RoundStyle.GetPointPairVisualStyle(color),
                animatedPoint2
            )
        );

        SceneComposer.AddLineSegment(
            GrVisualLineSegment3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("line"),
                color.SetAlpha(RoundStyle.AuxGeometryColorAlpha).CreateDashedLineCurveStyle(5, 3, 16),
                animatedPoint1,
                animatedPoint2
            )
        );

        if (RoundStyle.DrawSphere)
        {
            SceneComposer.AddSphere(
                GrVisualSphereSurface3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("sphere"),
                    RoundStyle.GetSphereVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha)
                    ),
                    animatedCenter,
                    animatedRadius
                )
            );
        }

        if (RoundStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness * 1.5
                    ),
                    animatedCenter
                )
            );
        }

        if (RoundStyle.DrawDirection)
        {
            var animatedScaledDirection =
                SamplingSpecs.CreateAnimatedVector3D(
                    t =>
                        direction.GetValue(t).SetLength(RoundStyle.DirectionRadius)
                );

            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    animatedCenter,
                    animatedScaledDirection
                )
            );
        }

        if (RoundStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    animatedCenter,
                    animatedDirection,
                    RoundStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawRoundPointPair3D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(
                element.PositionToParametricCurve3D()
            );

        var animatedDirection =
            SamplingSpecs.CreateAnimatedVector3D(
                element.DirectionToParametricCurve3D()
            );

        var animatedRadius =
            SamplingSpecs.CreateAnimatedScalar(
                element.RealRadiusToParametricScalar()
            );

        var animatedPoint1 =
            SamplingSpecs.CreateAnimatedVector3D(t =>
                {
                    var el = element.GetElement(t);

                    return el.PositionToVector3D() - el.AttitudeToVector3D().SetLength(el.RealRadius);
                }
            );

        var animatedPoint2 =
            SamplingSpecs.CreateAnimatedVector3D(t =>
                {
                    var el = element.GetElement(t);

                    return el.PositionToVector3D() + el.AttitudeToVector3D().SetLength(el.RealRadius);
                }
            );

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                RoundStyle.GetPointPairVisualStyle(color),
                animatedPoint1
            )
        );

        SceneComposer.AddPoint(
            GrVisualPoint3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("point"),
                RoundStyle.GetPointPairVisualStyle(color),
                animatedPoint2
            )
        );

        SceneComposer.AddLineSegment(
            GrVisualLineSegment3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("line"),
                color.SetAlpha(RoundStyle.AuxGeometryColorAlpha).CreateDashedLineCurveStyle(5, 3, 16),
                animatedPoint1,
                animatedPoint2
            )
        );

        if (RoundStyle.DrawSphere)
        {
            SceneComposer.AddSphere(
                GrVisualSphereSurface3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("sphere"),
                    RoundStyle.GetSphereVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha)
                    ),
                    animatedPosition,
                    animatedRadius
                )
            );
        }

        if (RoundStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (RoundStyle.DrawDirection)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    animatedPosition,
                    animatedDirection.SetLength(RoundStyle.DirectionRadius)
                )
            );
        }

        if (RoundStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    animatedPosition,
                    animatedDirection,
                    RoundStyle.AttitudeNormalRadius
                )
            );
        }

        return this;
    }


    public Float64ConformalVisualizer DrawRoundCircle2D(Color color, LinFloat64Vector2D center, LinFloat64Bivector2D direction, double radius)
    {
        var normal =
            direction.ToXyBivector3D().DirectionToUnitNormal3D(LinFloat64Vector3D.UnitSymmetric);

        SceneComposer.AddCircleCurve(
            GrVisualCircleCurve3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("circle"),
                RoundStyle.GetCircleVisualStyle(color),
                center.ToXyLinVector3D(),
                normal,
                radius
            )
        );

        if (RoundStyle.DrawSphere)
        {
            SceneComposer.AddSphere(
                GrVisualSphereSurface3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("sphere"),
                    RoundStyle.GetSphereVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha)
                    ),
                    center.ToXyLinVector3D(),
                    radius
                )
            );
        }

        if (RoundStyle.DrawCenter)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha)
                    ),
                    center.ToXyLinVector3D()
                )
            );
        }

        if (RoundStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness * 1.5
                    ),
                    center.ToXyLinVector3D()
                )
            );
        }

        if (RoundStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    center.ToXyLinVector3D(),
                    normal,
                    RoundStyle.DirectionRadius
                )
            );
        }

        if (RoundStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    center.ToXyLinVector3D(),
                    normal
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawRoundCircle2D(Color color, Float64Path2D center, IParametricBivector2D direction, Float64ScalarSignal radius)
    {
        var animatedCenter =
            SamplingSpecs.CreateAnimatedVector3D(center.ToXyParametricCurve3D());

        var animatedNormal =
            SamplingSpecs.CreateAnimatedVector3D(
                direction
                .ToParametricCurve3D(b =>
                    b.ToXyBivector3D().DirectionToUnitNormal3D(LinFloat64Vector3D.UnitSymmetric)
                )
            );

        var animatedRadius =
            SamplingSpecs.CreateAnimatedScalar(radius);

        SceneComposer.AddCircleCurve(
            GrVisualCircleCurve3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("circle"),
                RoundStyle.GetCircleVisualStyle(color),
                animatedCenter,
                animatedNormal,
                animatedRadius
            )
        );

        if (RoundStyle.DrawSphere)
        {
            SceneComposer.AddSphere(
                GrVisualSphereSurface3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("sphere"),
                    RoundStyle.GetSphereVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha)
                    ),
                    animatedCenter,
                    animatedRadius
                )
            );
        }

        if (RoundStyle.DrawCenter)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha)
                    ),
                    animatedCenter
                )
            );
        }

        if (RoundStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness * 1.5
                    ),
                    animatedCenter
                )
            );
        }

        if (RoundStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    animatedCenter,
                    animatedNormal,
                    RoundStyle.DirectionRadius
                )
            );
        }

        if (RoundStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    animatedCenter,
                    animatedNormal.SetLength(RoundStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawRoundCircle2D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateXyAnimatedVector3D(
                element.PositionToParametricCurve2D()
            );

        var animatedNormal =
            SamplingSpecs.CreateAnimatedVector3D(
                element
                    .DirectionToParametricBivector2D()
                    .XyDirectionToNormal3D(LinFloat64Vector3D.UnitSymmetric)
            );

        var animatedRadius =
            SamplingSpecs.CreateAnimatedScalar(
                element.RealRadiusToParametricScalar()
            );

        SceneComposer.AddCircleCurve(
            GrVisualCircleCurve3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("circle"),
                RoundStyle.GetCircleVisualStyle(color),
                animatedPosition,
                animatedNormal,
                animatedRadius
            )
        );

        if (RoundStyle.DrawSphere)
        {
            SceneComposer.AddSphere(
                GrVisualSphereSurface3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("sphere"),
                    RoundStyle.GetSphereVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha)
                    ),
                    animatedPosition,
                    animatedRadius
                )
            );
        }

        if (RoundStyle.DrawCenter)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha)
                    ),
                    animatedPosition
                )
            );
        }

        if (RoundStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (RoundStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal,
                    RoundStyle.DirectionRadius
                )
            );
        }

        if (RoundStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal.SetLength(RoundStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }


    public Float64ConformalVisualizer DrawRoundCircle3D(Color color, LinFloat64Vector3D center, LinFloat64Bivector3D direction, double radius)
    {
        var normal =
            direction.DirectionToUnitNormal3D(LinFloat64Vector3D.UnitSymmetric);

        SceneComposer.AddCircleCurve(
            GrVisualCircleCurve3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("circle"),
                RoundStyle.GetCircleVisualStyle(color),
                center,
                normal,
                radius
            )
        );

        if (RoundStyle.DrawSphere)
        {
            SceneComposer.AddSphere(
                GrVisualSphereSurface3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("sphere"),
                    RoundStyle.GetSphereVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha)
                    ),
                    center,
                    radius
                )
            );
        }

        if (RoundStyle.DrawCenter)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha)
                    ),
                    center
                )
            );
        }

        if (RoundStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness * 1.5
                    ),
                    center
                )
            );
        }

        if (RoundStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    center,
                    normal,
                    RoundStyle.DirectionRadius
                )
            );
        }

        if (RoundStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    center,
                    normal
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawRoundCircle3D(Color color, Float64Path3D center, IParametricBivector3D direction, Float64ScalarSignal radius)
    {
        var animatedCenter =
            SamplingSpecs.CreateAnimatedVector3D(center);

        var animatedNormal =
            SamplingSpecs.CreateAnimatedVector3D(direction.GetNormalVectorCurve());

        var animatedRadius =
            SamplingSpecs.CreateAnimatedScalar(radius);

        SceneComposer.AddCircleCurve(
            GrVisualCircleCurve3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("circle"),
                RoundStyle.GetCircleVisualStyle(color),
                animatedCenter,
                animatedNormal,
                animatedRadius
            )
        );

        if (RoundStyle.DrawSphere)
        {
            SceneComposer.AddSphere(
                GrVisualSphereSurface3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("sphere"),
                    RoundStyle.GetSphereVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha)
                    ),
                    animatedCenter,
                    animatedRadius
                )
            );
        }

        if (RoundStyle.DrawCenter)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha)
                    ),
                    animatedCenter
                )
            );
        }

        if (RoundStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness * 1.5
                    ),
                    animatedCenter
                )
            );
        }

        if (RoundStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    animatedCenter,
                    animatedNormal,
                    RoundStyle.DirectionRadius
                )
            );
        }

        if (RoundStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    animatedCenter,
                    animatedNormal.SetLength(RoundStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawRoundCircle3D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(
                element.PositionToParametricCurve3D()
            );

        var animatedNormal =
            SamplingSpecs.CreateAnimatedVector3D(
                element.AttitudeNormalToParametricCurve3D()
            );

        var animatedRadius =
            SamplingSpecs.CreateAnimatedScalar(
                element.RealRadiusToParametricScalar()
            );

        SceneComposer.AddCircleCurve(
            GrVisualCircleCurve3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("circle"),
                RoundStyle.GetCircleVisualStyle(color),
                animatedPosition,
                animatedNormal,
                animatedRadius
            )
        );

        if (RoundStyle.DrawSphere)
        {
            SceneComposer.AddSphere(
                GrVisualSphereSurface3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("sphere"),
                    RoundStyle.GetSphereVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha)
                    ),
                    animatedPosition,
                    animatedRadius
                )
            );
        }

        if (RoundStyle.DrawCenter)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha)
                    ),
                    animatedPosition
                )
            );
        }

        if (RoundStyle.DrawPosition)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        if (RoundStyle.DrawDirection)
        {
            SceneComposer.AddBivector(
                GrVisualBivector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("bivector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal,
                    RoundStyle.DirectionRadius
                )
            );
        }

        if (RoundStyle.DrawAttitudeNormal)
        {
            SceneComposer.AddVector(
                GrVisualVector3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("vector"),
                    RoundStyle.GetVectorVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness
                    ),
                    animatedPosition,
                    animatedNormal.SetLength(RoundStyle.AttitudeNormalRadius)
                )
            );
        }

        return this;
    }


    public Float64ConformalVisualizer DrawRoundSphere3D(Color color, LinFloat64Vector3D center, LinFloat64Trivector3D direction, double radius)
    {
        SceneComposer.AddSphere(
            GrVisualSphereSurface3D.CreateStatic(
                AnimationComposer.GetNewSceneObjectName("sphere"),
                RoundStyle.GetSphereVisualStyle(color),
                center,
                radius
            )
        );

        if (RoundStyle.DrawCenter)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateStatic(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness * 1.5
                    ),
                    center
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawRoundSphere3D(Color color, Float64Path3D center, ILinFloat64Trivector3DTrajectory direction, Float64ScalarSignal radius)
    {
        var animatedCenter =
            SamplingSpecs.CreateAnimatedVector3D(center);

        var animatedRadius =
            SamplingSpecs.CreateAnimatedScalar(radius);

        SceneComposer.AddSphere(
            GrVisualSphereSurface3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("sphere"),
                RoundStyle.GetSphereVisualStyle(color),
                animatedCenter,
                animatedRadius
            )
        );

        if (RoundStyle.DrawCenter)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness * 1.5
                    ),
                    animatedCenter
                )
            );
        }

        return this;
    }

    public Float64ConformalVisualizer DrawRoundSphere3D(Color color, Float64ConformalParametricElement element)
    {
        var animatedPosition =
            SamplingSpecs.CreateAnimatedVector3D(
                element.PositionToParametricCurve3D()
            );

        var animatedRadius =
            SamplingSpecs.CreateAnimatedScalar(
                element.RealRadiusToParametricScalar()
            );

        SceneComposer.AddSphere(
            GrVisualSphereSurface3D.CreateAnimated(
                AnimationComposer.GetNewSceneObjectName("sphere"),
                RoundStyle.GetSphereVisualStyle(color),
                animatedPosition,
                animatedRadius
            )
        );

        if (RoundStyle.DrawCenter)
        {
            SceneComposer.AddPoint(
                GrVisualPoint3D.CreateAnimated(
                    AnimationComposer.GetNewSceneObjectName("point"),
                    RoundStyle.GetPointVisualStyle(
                        color.SetAlpha(RoundStyle.AuxGeometryColorAlpha),
                        RoundStyle.Thickness * 1.5
                    ),
                    animatedPosition
                )
            );
        }

        return this;
    }


    public Float64ConformalVisualizer DrawRound(Color color, Float64ConformalRound element)
    {
        if (GeometricSpace.Is4D)
            return element.Attitude.Grade switch
            {
                0 => DrawRoundPoint2D(color, element.PositionToVector2D()),
                1 => DrawRoundPointPair2D(color, element.PositionToVector2D(), element.AttitudeToVector2D(), element.RealRadius),
                2 => DrawRoundCircle2D(color, element.PositionToVector2D(), element.AttitudeToBivector2D(), element.RealRadius),
                _ => this
            };

        if (GeometricSpace.Is5D)
            return element.Attitude.Grade switch
            {
                0 => DrawRoundPoint3D(color, element.PositionToVector3D()),
                1 => DrawRoundPointPair3D(color, element.PositionToVector3D(), element.AttitudeToVector3D(), element.RealRadius),
                2 => DrawRoundCircle3D(color, element.PositionToVector3D(), element.AttitudeToBivector3D(), element.RealRadius),
                3 => DrawRoundSphere3D(color, element.PositionToVector3D(), element.AttitudeToTrivector3D(), element.RealRadius),
                _ => this
            };

        throw new InvalidOperationException();
    }


    public Float64ConformalVisualizer DrawElement(Color color, Float64ConformalElement element)
    {
        return element switch
        {
            Float64ConformalDirection direction => DrawDirection(color, direction),
            Float64ConformalTangent tangent => DrawTangent(color, tangent),
            Float64ConformalFlat flat => DrawFlat(color, flat),
            Float64ConformalRound round => DrawRound(color, round),
            _ => this
        };
    }


}