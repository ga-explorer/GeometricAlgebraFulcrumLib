using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space4D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Decoding;

using RealVector = Vector<double>;

public sealed class Float64ConformalVGaDirectionBladeDecoder :
    Float64ConformalBladeDecoderBase
{
    internal Float64ConformalVGaDirectionBladeDecoder(Float64ConformalBlade blade) 
        : base(blade)
    {
    }

    
    public Float64ConformalDirection Element()
    {
        Debug.Assert(Blade.IsVGaBlade());
        
        return new Float64ConformalDirection(
            Blade.GeometricSpace,
            SubspaceDecoder.DecodeVGaDirection(SubspaceBase)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D Vector2D()
    {
        Debug.Assert(
            Blade.GeometricSpace.Is4D &&
            Blade.IsVGaVector()
        );

        return LinFloat64Vector2D.Create(
            Blade.MinkowskiVector[0],
            Blade.MinkowskiVector[1]
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D Vector3D()
    {
        Debug.Assert(
            Blade.GeometricSpace.Is5D &&
            Blade.IsVGaVector()
        );

        return LinFloat64Vector3D.Create(
            Blade.MinkowskiVector[0],
            Blade.MinkowskiVector[1],
            Blade.MinkowskiVector[2]
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector4D Vector4D()
    {
        Debug.Assert(
            Blade.VSpaceDimensions == 6 &&
            Blade.IsVGaVector()
        );
        
        return LinFloat64Vector4D.Create(
            Blade.MinkowskiVector[0],
            Blade.MinkowskiVector[1],
            Blade.MinkowskiVector[2],
            Blade.MinkowskiVector[3]
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector VectorNd()
    {
        Debug.Assert(
            Blade.IsVGaVector()
        );

        var vector = Blade.MinkowskiSubspaceBase.ToVector();

        var composer =
            LinFloat64VectorComposer.Create();

        foreach (var (index, scalar) in vector.GetIndexScalarTuples())
            composer.SetTerm(index, scalar);

        return composer.GetVector();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector Vector()
    {
        Debug.Assert(
            Blade.IsVGaVector()
        );

        Debug.Assert(
            Blade.MinkowskiSubspaceBase.IsVector() &&
            GeometricSpace.IsValidVGaElement(Blade.MinkowskiSubspaceBase)
        );

        return Blade.MinkowskiSubspaceBase.ToVector().TrimEnd(2);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace EuclideanSubspace()
    {
        Debug.Assert(
            Blade.IsVGaVector()
        );

        return GeometricSpace.SpaceDecoder.GetCGaEuclideanPart(
            Blade.MinkowskiSubspaceBase
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace MinkowskiSubspace()
    {
        Debug.Assert(
            Blade.IsVGaVector()
        );

        return Blade.MinkowskiSubspaceBase;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Bivector2D Bivector2D()
    {
        Debug.Assert(
            Blade.GeometricSpace.Is4D &&
            Blade.IsVGaBivector()
        );

        Debug.Assert(
            Blade.MinkowskiSubspaceBase.IsBivector() &&
            Blade.GeometricSpace.Is4D &&
            Blade.GeometricSpace.IsValidVGaElement(Blade.MinkowskiSubspaceBase)
        );

        Debug.Assert(
            Blade.MinkowskiSubspaceBase.IsBivector() &&
            Blade.GeometricSpace.IsValidVGaElement(Blade.MinkowskiSubspaceBase)
        );
        var bv = 
            GeometricSpace.SpaceDecoder.GetCGaEuclideanPart(
                Blade.MinkowskiSubspaceBase
            ).PseudoscalarScalingFactor();

        return LinFloat64Bivector2D.Create(bv);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Bivector3D Bivector3D()
    {
        Debug.Assert(
            Blade.GeometricSpace.Is5D &&
            Blade.IsVGaBivector()
        );

        Debug.Assert(
            Blade.MinkowskiSubspaceBase.IsBivector() &&
            Blade.GeometricSpace.Is5D &&
            Blade.GeometricSpace.IsValidVGaElement(Blade.MinkowskiSubspaceBase)
        );

        var bv = Blade.MinkowskiSubspaceBase.GetBivectorMatrix();
        
        return LinFloat64Bivector3D.Create(bv[0, 1], bv[0, 2], bv[1, 2]);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace Bivector()
    {
        Debug.Assert(
            Blade.MinkowskiSubspaceBase.IsBivector() &&
            Blade.GeometricSpace.IsValidVGaElement(Blade.MinkowskiSubspaceBase)
        );

        return GeometricSpace.SpaceDecoder.GetCGaEuclideanPart(
            Blade.MinkowskiSubspaceBase
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Trivector3D Trivector3D()
    {
        Debug.Assert(
            Blade.GeometricSpace.Is5D &&
            Blade.IsVGaTrivector()
        );

        return LinFloat64Trivector3D.Create(
            Blade.MinkowskiSubspaceBase.PseudoscalarScalingFactor()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector2D> BasisVectors2D()
    {
        return BasisVectors().Select(v => v.ToVector2D()).ToArray();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector3D> BasisVectors3D()
    {
        return BasisVectors().Select(v => v.ToVector3D()).ToArray();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector> BasisVectorsNd()
    {
        return BasisVectors().Select(v => v.ToVectorNd()).ToArray();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<RealVector> BasisVectors()
    {
        return EuclideanSubspace().BasisVectors().ToArray();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<EuclideanSubspace> BasisVectorsAsEuclideanSubspaces()
    {
        return EuclideanSubspace().BasisVectorsAsSubspaces().ToArray();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<Float64ConformalBlade> BasisVectorsAsVGaBlades()
    {
        return BasisVectors().Select(Blade.GeometricSpace.Encode.VGa.Vector).ToArray();
    }

}