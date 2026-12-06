using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Processors;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Generic;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Generic.Encoding;

public abstract class CGaEncoderBase<T>(CGaGeometricSpace<T> geometricSpace)
{
    public CGaGeometricSpace<T> GeometricSpace { get; } = geometricSpace;

    public IScalarProcessor<T> ScalarProcessor 
        => GeometricSpace.ScalarProcessor;

    public XGaConformalProcessor<T> ConformalProcessor 
        => GeometricSpace.ConformalProcessor;
}