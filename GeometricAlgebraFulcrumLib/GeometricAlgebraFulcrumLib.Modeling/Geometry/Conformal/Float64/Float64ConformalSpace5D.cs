using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Visualizer;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Visualizer;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.BabylonJs.Composers;
using GeometricAlgebraFulcrumLib.Utilities.Web.LaTeX.KaTeX;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64;

/// <summary>
/// 5D Conformal Geometric Algebra for 3D Euclidean Space
/// </summary>
public sealed class Float64ConformalSpace5D :
    Float64ConformalSpace
{
    public static Float64ConformalSpace5D Instance { get; }
        = new Float64ConformalSpace5D();


    public Float64ConformalBlade E3 { get; }

    public Float64ConformalBlade E13 { get; }

    public Float64ConformalBlade E23 { get; }

    public Float64ConformalVisualizer Visualizer { get; }

    public GrBabylonJsGeometryAnimationComposer VisualizerAnimationComposer 
        => Visualizer.AnimationComposer;
    
    public WclKaTeXComposer VisualizerKaTeXComposer 
        => Visualizer.AnimationComposer.KaTeXComposer;

    public GrBabylonJsSceneComposer VisualizerSceneComposer 
        => Visualizer.AnimationComposer.SceneComposer;


    private Float64ConformalSpace5D()
        : base(5)
    {
        E3 = new Float64ConformalBlade(this, this.BaseSpaceBase.BasisSubspace(2));

        E13 = new Float64ConformalBlade(this, this.BaseSpaceBase.BasisSubspace(0, 2));
        E23 = new Float64ConformalBlade(this, this.BaseSpaceBase.BasisSubspace(1, 2));

        Visualizer = new Float64ConformalVisualizer(this);
    }
}