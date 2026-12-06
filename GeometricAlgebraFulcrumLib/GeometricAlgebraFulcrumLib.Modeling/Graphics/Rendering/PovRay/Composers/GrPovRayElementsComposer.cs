namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.PovRay.Composers;

public abstract class GrPovRayElementsComposer(GrPovRayScene sceneObject)
{
    public GrPovRayScene SceneObject { get; } = sceneObject;
}