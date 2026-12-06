using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Blades;


namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Decoding;

public abstract class CGaFloat64BladeDecoderBase(CGaFloat64Blade blade)
{
    public CGaFloat64Blade Blade { get; } = blade;

    public CGaFloat64GeometricSpace GeometricSpace 
        => Blade.GeometricSpace;
}