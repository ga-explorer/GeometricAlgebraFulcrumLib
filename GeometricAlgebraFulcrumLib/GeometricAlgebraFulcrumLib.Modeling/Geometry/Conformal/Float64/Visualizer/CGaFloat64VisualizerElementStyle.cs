using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Visualizer;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Styles;
using SixLabors.ImageSharp;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Visualizer;

public abstract record Float64ConformalVisualizerElementStyle :
    GrBabylonJsGeometryVisualizerElementStyle
{
    public Float64ConformalVisualizer ConformalVisualizer { get; }

    public bool DrawPosition { get; protected set; }

    public bool DrawDirection
        => DirectionRadius > 0;

    public bool DrawAttitudeNormal
        => AttitudeNormalRadius > 0;

    public double DirectionRadius
    {
        get;
        protected set
        {
            if (!value.IsValid() || value < 0)
                throw new ArgumentOutOfRangeException(nameof(value));

            field = value;
        }
    }

    public double AttitudeNormalRadius
    {
        get;
        protected set
        {
            if (!value.IsValid() || value < 0)
                throw new ArgumentOutOfRangeException(nameof(value));

            field = value;
        }
    }

    public double AuxGeometryColorAlpha
    {
        get;
        protected set
        {
            if (!value.IsValid() || value < 0 || value > 1)
                throw new ArgumentOutOfRangeException(nameof(value));

            field = value;
        }
    } = 0.4;


    protected Float64ConformalVisualizerElementStyle(Float64ConformalVisualizer visualizer, double thickness, bool drawPosition = false, double directionRadius = 0, double normalDirectionRadius = 0, double auxGeometryColorAlpha = 0.4)
        : base(visualizer.AnimationComposer, thickness)
    {
        ConformalVisualizer = visualizer;
        DrawPosition = drawPosition;
        DirectionRadius = directionRadius;
        AttitudeNormalRadius = normalDirectionRadius;
        AuxGeometryColorAlpha = auxGeometryColorAlpha;
    }


    public GrVisualCurveTubeStyle3D GetVectorVisualStyle(Color color)
    {
        return new GrVisualCurveTubeStyle3D(
            AnimationComposer.SceneComposer.AddOrGetColorMaterial(color),
            Thickness
        );
    }

    public GrVisualCurveTubeStyle3D GetVectorVisualStyle(Color color, double thickness)
    {
        return new GrVisualCurveTubeStyle3D(
            AnimationComposer.SceneComposer.AddOrGetColorMaterial(color),
            thickness
        );
    }

    public GrVisualCurveTubeStyle3D GetBivectorVisualStyle(Color color, double thickness)
    {
        return new GrVisualCurveTubeStyle3D(
            AnimationComposer.SceneComposer.AddOrGetColorMaterial(color),
            thickness
        );
    }

    public GrVisualSurfaceThickStyle3D GetPointVisualStyle(Color color)
    {
        return new GrVisualSurfaceThickStyle3D(
            AnimationComposer.SceneComposer.AddOrGetColorMaterial(color),
            Thickness
        );
    }

    public GrVisualSurfaceThickStyle3D GetPointVisualStyle(Color color, double thickness)
    {
        return new GrVisualSurfaceThickStyle3D(
            AnimationComposer.SceneComposer.AddOrGetColorMaterial(color),
            thickness
        );
    }

    public GrVisualCurveTubeStyle3D GetLineVisualStyle(Color color)
    {
        return new GrVisualCurveTubeStyle3D(
            AnimationComposer.SceneComposer.AddOrGetColorMaterial(color),
            Thickness
        );
    }

    public GrVisualCurveTubeStyle3D GetLineVisualStyle(Color color, double thickness)
    {
        return new GrVisualCurveTubeStyle3D(
            AnimationComposer.SceneComposer.AddOrGetColorMaterial(color),
            thickness
        );
    }

    public GrVisualSurfaceThinStyle3D GetPlaneVisualStyle(Color color)
    {
        return new GrVisualSurfaceThinStyle3D(
            AnimationComposer.SceneComposer.AddOrGetColorMaterial(color)
        );
    }
}