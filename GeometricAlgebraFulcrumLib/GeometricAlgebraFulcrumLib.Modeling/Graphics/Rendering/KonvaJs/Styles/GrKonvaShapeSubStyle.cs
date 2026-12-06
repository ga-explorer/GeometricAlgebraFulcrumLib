namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.KonvaJs.Styles;

public abstract class GrKonvaShapeSubStyle(GrKonvaShapeStyle parentStyle)
{
    protected GrKonvaShapeStyle ParentStyle { get; } = parentStyle;
}