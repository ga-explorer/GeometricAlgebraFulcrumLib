using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Versors
{
    public sealed record Float64ConformalVersor
    {
        public Float64ConformalSpace GeometricSpace { get; }

        public CanonicalSimilitude SimilitudeBase { get; }

        public QuadraticSpaceBasisSpecs BasisSpecs
            => GeometricSpace.BasisSpecs;

        public NumericalLinearAlgebraTolerances Tolerances
            => GeometricSpace.Tolerances;

        public CanonicalQuadraticSpace MinkowskiSpaceBase
            => GeometricSpace.MinkowskiSpaceBase;

        public EuclideanQuadraticSpace EuclideanSpaceBase
            => GeometricSpace.EuclideanSpaceBase;

        public CanonicalCGaGeometricSpace SpaceDecoder 
            => GeometricSpace.SpaceDecoder;
    
        public CanonicalCGaGeometricSpace SpaceEncoder 
            => GeometricSpace.SpaceEncoder;
        
        public int VSpaceDimensions
            => GeometricSpace.VSpaceDimensions;

        public int Grade
            => SimilitudeBase.Count;

        public RealVector this[int i]
            => SimilitudeBase[i];


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal Float64ConformalVersor(Float64ConformalSpace cgaGeometricSpace, CanonicalSimilitude similitudeBase)
        {
            SimilitudeBase = similitudeBase;
            GeometricSpace = cgaGeometricSpace;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Deconstruct(out Float64ConformalSpace cgaGeometricSpace, out CanonicalSimilitude similitudeBase)
        {
            cgaGeometricSpace = GeometricSpace;
            similitudeBase = SimilitudeBase;
        }
        

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal Float64ConformalBlade MapBlade(CanonicalSubspace blade)
        {
            return new Float64ConformalBlade(
                GeometricSpace, 
                SimilitudeBase.MapSubspace(blade)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64ConformalBlade MapBlade(Float64ConformalBlade blade)
        {
            return MapBlade(blade.MinkowskiSubspaceBase);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal Float64ConformalVersor MapVersor(CanonicalSimilitude versor)
        {
            return new Float64ConformalVersor(
                GeometricSpace, 
                SimilitudeBase.MapSimilitude(versor)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64ConformalVersor MapVersor(Float64ConformalVersor versor)
        {
            return MapVersor(versor.SimilitudeBase);
        }

        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64ConformalVersor TranslateBy(LinFloat64Vector2D egaTranslationVector)
        {
            return TranslateBy(
                GeometricSpace.EncodeVGa.Vector(egaTranslationVector)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64ConformalVersor TranslateBy(LinFloat64Vector3D egaTranslationVector)
        {
            return TranslateBy(
                GeometricSpace.EncodeVGa.Vector(egaTranslationVector)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64ConformalVersor TranslateBy(LinFloat64Vector egaTranslationVector)
        {
            return TranslateBy(
                GeometricSpace.EncodeVGa.Vector(egaTranslationVector)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64ConformalVersor TranslateBy(RealVector egaTranslationVector)
        {
            return TranslateBy(
                GeometricSpace.EncodeVGa.Vector(egaTranslationVector)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64ConformalVersor TranslateBy(Float64ConformalBlade egaTranslationVector)
        {
            Debug.Assert(
                egaTranslationVector.IsVGaVector()
            );

            var translator =
                SpaceEncoder.Translation(
                    egaTranslationVector.MinkowskiVector
                );

            return new Float64ConformalVersor(
                GeometricSpace, 
                translator.MapSimilitude(SimilitudeBase)
            );
        }

    }
}
