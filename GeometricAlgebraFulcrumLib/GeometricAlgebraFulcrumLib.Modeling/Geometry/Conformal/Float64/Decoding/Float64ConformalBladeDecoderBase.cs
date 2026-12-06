using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Decoding;

public abstract class Float64ConformalBladeDecoderBase(Float64ConformalBlade blade)
{
    public Float64ConformalBlade Blade { get; } = blade;

    public CanonicalSubspace SubspaceBase 
        => Blade.MinkowskiSubspaceBase;

    public Float64ConformalSpace GeometricSpace 
        => Blade.GeometricSpace;
    
    public CanonicalQuadraticSpace MinkowskiSpaceBase
        => GeometricSpace.MinkowskiSpaceBase;

    public EuclideanQuadraticSpace EuclideanSpaceBase
        => GeometricSpace.EuclideanSpaceBase;


    public CanonicalCGaGeometricSpace SubspaceDecoder 
        => GeometricSpace.SpaceDecoder;

}