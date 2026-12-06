using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding;

public abstract class Float64ConformalEncoderBase(Float64ConformalSpace geometricSpace)
{
    public Float64ConformalSpace GeometricSpace { get; } = geometricSpace;

    public EuclideanQuadraticSpace EuclideanSpaceBase
        => GeometricSpace.EuclideanSpaceBase;

    public CanonicalQuadraticSpace MinkowskiSpaceBase
        => GeometricSpace.MinkowskiSpaceBase;
    
    public CanonicalCGaGeometricSpace SpaceDecoder 
        => GeometricSpace.SpaceDecoder;
    
    public CanonicalCGaGeometricSpace SpaceEncoder 
        => GeometricSpace.SpaceEncoder;
}