using GeometricAlgebraFulcrumLib.Modeling.Graphics.Primitives;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Xeogl.Geometry.Builtin;

public abstract class XeoglBuiltinSolidGeometry : XeoglGeometry
{
    public GraphicsPrimitiveType3D PrimitiveType
    {
        get;
        set
        {
            switch (field)
            {
                case GraphicsPrimitiveType3D.PointList:
                case GraphicsPrimitiveType3D.LineList:
                case GraphicsPrimitiveType3D.TriangleList:
                    field = value;
                    return;
            }

            throw new InvalidOperationException();
        }
    } = GraphicsPrimitiveType3D.TriangleList;


    public string PrimitiveTypeName
        => PrimitiveType.GetName();
}