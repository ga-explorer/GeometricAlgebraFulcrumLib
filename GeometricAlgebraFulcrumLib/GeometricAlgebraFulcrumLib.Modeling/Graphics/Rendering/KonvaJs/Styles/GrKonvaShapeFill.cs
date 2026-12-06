namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.KonvaJs.Styles;

public abstract class GrKonvaShapeFill(GrKonvaShapeStyle parentStyle) :
    GrKonvaShapeSubStyle(parentStyle)
{
    public abstract GrKonvaShapeFillKind Kind { get; }
}