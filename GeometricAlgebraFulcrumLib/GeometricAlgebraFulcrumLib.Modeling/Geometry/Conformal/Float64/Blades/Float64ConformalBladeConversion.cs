using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space4D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;

using RealVector = Vector<double>;

public sealed partial record Float64ConformalBlade
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade OpnsToIpns()
    {
        return CGaDual();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade OpnsToPGa()
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            CGaDual().MinkowskiSubspaceBase.MapUsingCGaMusicalIsomorphism()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade IpnsToOpns()
    {
        return CGaUnDual();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade IpnsToPGa()
    {
        Debug.Assert(IsCGaInfBlade());

        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.MapUsingCGaMusicalIsomorphism()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PGaToOpns()
    {
        Debug.Assert(IsPGaBlade());

        var kVector =
            PGaToIpns().CGaUnDual().MinkowskiSubspaceBase;

        return new Float64ConformalBlade(
            GeometricSpace,
            kVector
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PGaToIpns()
    {
        Debug.Assert(IsPGaBlade());

        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.MapUsingCGaMusicalIsomorphism()
        );
    }


    public Float64ConformalBlade VGaVectorPart()
    {
        if (!IsVector)
            throw new InvalidOperationException("This operation is only valid for grade-1 subspaces.");

        // 1. Extract the true vector by combining the normalized basis vector and its geometric weight
        var vector = MinkowskiSubspaceBase.ToVector();

        // 2. Zero out the Minkowski basis components (assuming they are the last two indices)
        // Note: DenseVector allows direct modification. If using a sparse vector, 
        // you might want to create a new vector and copy only the first n elements.
        vector[VSpaceDimensions - 2] = 0.0; // e+
        vector[VSpaceDimensions - 1] = 0.0; // e-

        // 3. Re-wrap into a robust grade-1 subspace using your existing factory method
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSpaceBase.Vector(vector)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade VGaVectorToHGaPoint()
    {
        Debug.Assert(
            IsVGaVector()
        );

        var cgaGeometricSpace = GeometricSpace;

        return cgaGeometricSpace.Eo + this;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade VGaVectorToPGaPoint()
    {
        Debug.Assert(
            IsVGaVector()
        );

        var cgaGeometricSpace = GeometricSpace;

        return (cgaGeometricSpace.Eo + this).PGaUnDual();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade VGaVectorToOpnsFlatPoint()
    {
        Debug.Assert(
            IsVGaVector()
        );

        var kVector =
            GeometricSpace.Eoi.MinkowskiSubspaceBase +
            MinkowskiSubspaceBase.GaOp(GeometricSpace.Ei.MinkowskiSubspaceBase);

        return new Float64ConformalBlade(GeometricSpace, kVector);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade VGaVectorToIpnsPoint()
    {
        Debug.Assert(
            IsVGaVector()
        );

        var p = MinkowskiVector;

        var kVector =
            GeometricSpace.Eo.MinkowskiSubspaceBase +
            p +
            0.5d * p.L2NormSquared() * GeometricSpace.Ei.MinkowskiVector;

        return new Float64ConformalBlade(GeometricSpace, kVector);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D VGaToVector2D()
    {
        return DecodeVGaDirection.Vector2D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D VGaToVector3D()
    {
        return DecodeVGaDirection.Vector3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector4D VGaToVector4D()
    {
        return DecodeVGaDirection.Vector4D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector VGaToVectorNd()
    {
        return DecodeVGaDirection.VectorNd();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector VGaToVector()
    {
        return DecodeVGaDirection.Vector();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Bivector2D VGaToBivector2D()
    {
        return DecodeVGaDirection.Bivector2D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Bivector3D VGaToBivector3D()
    {
        return DecodeVGaDirection.Bivector3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Trivector3D VGaToTrivector3D()
    {
        return DecodeVGaDirection.Trivector3D();
    }

}