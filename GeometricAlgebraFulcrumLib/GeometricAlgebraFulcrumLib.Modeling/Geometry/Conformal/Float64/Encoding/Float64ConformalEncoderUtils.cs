using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Versors;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding
{
    using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

    public static class Float64ConformalEncoderUtils
    {
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float64ConformalBlade EncodeVGaVector(this double[] egaKVector, Float64ConformalSpace cgaGeometricSpace)
        {
            return cgaGeometricSpace.Encode.VGa.Vector(egaKVector);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float64ConformalBlade EncodeVGaVector(this IEnumerable<double> egaKVector, Float64ConformalSpace cgaGeometricSpace)
        {
            return cgaGeometricSpace.Encode.VGa.Vector(egaKVector);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float64ConformalBlade EncodeVGaVector(this ILinFloat64Vector2D egaKVector, Float64ConformalSpace cgaGeometricSpace)
        {
            return cgaGeometricSpace.Encode.VGa.Vector(egaKVector);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float64ConformalBlade EncodeVGaVector(this ILinFloat64Vector3D egaKVector, Float64ConformalSpace cgaGeometricSpace)
        {
            return cgaGeometricSpace.Encode.VGa.Vector(egaKVector);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float64ConformalBlade EncodeVGaVector(this LinFloat64Vector egaKVector, Float64ConformalSpace cgaGeometricSpace)
        {
            return cgaGeometricSpace.Encode.VGa.Vector(egaKVector);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float64ConformalBlade EncodeVGaVector(this RealVector egaKVector, Float64ConformalSpace cgaGeometricSpace)
        {
            return cgaGeometricSpace.Encode.VGa.Vector(egaKVector);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float64ConformalBlade EncodeVGaVector(this EuclideanSubspace egaKVector, Float64ConformalSpace cgaGeometricSpace)
        {
            return cgaGeometricSpace.Encode.VGa.Vector(egaKVector);
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float64ConformalBlade EncodeVGaBivector(this LinFloat64Bivector2D egaKVector, Float64ConformalSpace cgaGeometricSpace)
        {
            return cgaGeometricSpace.Encode.VGa.Bivector(egaKVector);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float64ConformalBlade EncodeVGaBivector(this LinFloat64Bivector3D egaKVector, Float64ConformalSpace cgaGeometricSpace)
        {
            return cgaGeometricSpace.Encode.VGa.Bivector(egaKVector);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float64ConformalBlade EncodeVGaBivector(this EuclideanSubspace egaKVector, Float64ConformalSpace cgaGeometricSpace)
        {
            return cgaGeometricSpace.Encode.VGa.Bivector(egaKVector);
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float64ConformalBlade EncodeVGaTrivector(this LinFloat64Trivector3D egaKVector, Float64ConformalSpace cgaGeometricSpace)
        {
            return cgaGeometricSpace.Encode.VGa.Trivector(egaKVector);
        }

        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float64ConformalBlade EncodeVGaBlade(this LinFloat64Vector egaVector, Float64ConformalSpace cgaGeometricSpace)
        {
            return cgaGeometricSpace.Encode.VGa.Blade(egaVector.ToMathNetVector());
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float64ConformalBlade EncodeVGaBlade(this EuclideanSubspace egaKVector, Float64ConformalSpace cgaGeometricSpace)
        {
            return cgaGeometricSpace.Encode.VGa.Blade(egaKVector);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float64ConformalVersor EncodeConformalVersor(this CanonicalSimilitude cgaSimilitudeBase, Float64ConformalSpace cgaGeometricSpace)
        {
            return new Float64ConformalVersor(cgaGeometricSpace, cgaSimilitudeBase);
        }
    }
}
