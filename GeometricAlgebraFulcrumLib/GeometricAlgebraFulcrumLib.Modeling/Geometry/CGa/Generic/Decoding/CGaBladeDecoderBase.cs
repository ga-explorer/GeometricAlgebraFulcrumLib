using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Generic.Blades;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Generic.Decoding;

public abstract class CGaBladeDecoderBase<T>(CGaBlade<T> blade)
{
    public CGaBlade<T> Blade { get; } = blade;

    public CGaGeometricSpace<T> GeometricSpace 
        => Blade.GeometricSpace;
}