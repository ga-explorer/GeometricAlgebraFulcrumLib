using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Visualizer;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Visualizer;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.BabylonJs.Composers;
using GeometricAlgebraFulcrumLib.Utilities.Web.LaTeX.KaTeX;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64;

/// <summary>
/// Conformal Geometric Algebra for 2D Euclidean Space
/// </summary>
public sealed class Float64ConformalSpace4D :
    Float64ConformalSpace
{
    public static Float64ConformalSpace4D Instance { get; }
        = new Float64ConformalSpace4D();


    public Float64ConformalVisualizer Visualizer { get; }
    
    public GrBabylonJsGeometryAnimationComposer VisualizerAnimationComposer 
        => Visualizer.AnimationComposer;
    
    public WclKaTeXComposer VisualizerKaTeXComposer 
        => Visualizer.AnimationComposer.KaTeXComposer;

    public GrBabylonJsSceneComposer VisualizerSceneComposer 
        => Visualizer.AnimationComposer.SceneComposer;


    private Float64ConformalSpace4D()
        : base(4)
    {
        Visualizer = new Float64ConformalVisualizer(this);
    }
}