using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Processors;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Encoding;

public abstract class CGaFloat64EncoderBase(CGaFloat64GeometricSpace geometricSpace)
{
    public CGaFloat64GeometricSpace GeometricSpace { get; } = geometricSpace;

    public XGaFloat64ConformalProcessor ConformalProcessor 
        => GeometricSpace.ConformalProcessor;
}