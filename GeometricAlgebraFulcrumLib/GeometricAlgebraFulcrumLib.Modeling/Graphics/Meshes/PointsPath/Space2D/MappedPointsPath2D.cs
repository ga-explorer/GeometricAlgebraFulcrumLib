using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Sequences.Periodic1D;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Meshes.PointsPath.Space2D;

public sealed class MappedPointsPath2D(IPointsPath2D basePath, Func<LinFloat64Vector2D, LinFloat64Vector2D> mapping)
    : PSeqMapped1D<LinFloat64Vector2D>(basePath), IPointsPath2D
{
    public IPointsPath2D BasePath { get; } = basePath;

    public Func<LinFloat64Vector2D, LinFloat64Vector2D> Mapping { get; } = mapping;


    protected override LinFloat64Vector2D MappingFunction(LinFloat64Vector2D input)
    {
        return Mapping(input);
    }

        
    public bool IsValid()
    {
        return this.All(p => p.IsValid());
    }
        
    public IPointsPath2D MapPoints(Func<LinFloat64Vector2D, LinFloat64Vector2D> pointMapping)
    {
        return new MappedPointsPath2D(
            BasePath,
            p => pointMapping(Mapping(p))
        );
    }
}