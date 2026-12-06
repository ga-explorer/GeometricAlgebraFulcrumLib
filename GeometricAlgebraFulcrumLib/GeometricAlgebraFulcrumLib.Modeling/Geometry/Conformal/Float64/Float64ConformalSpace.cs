using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Combinations;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64
{
    public partial class Float64ConformalSpace :
        Float64GeometricQuadraticSpace
    {
        public static Float64ConformalSpace4D Space4D
            => Float64ConformalSpace4D.Instance;

        public static Float64ConformalSpace5D Space5D
            => Float64ConformalSpace5D.Instance;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float64ConformalSpace Create(int vSpaceDimensions)
        {
            return vSpaceDimensions switch
            {
                < 4 => throw new ArgumentOutOfRangeException(nameof(vSpaceDimensions)),
                4 => Float64ConformalSpace4D.Instance,
                5 => Float64ConformalSpace5D.Instance,
                _ => new Float64ConformalSpace(vSpaceDimensions - 2)
            };
        }
        

        public CanonicalQuadraticSpace MinkowskiSpaceBase 
            => BasisSpecs.BaseSpaceBase;

        public CanonicalCGaGeometricSpace SpaceDecoder { get; }

        public CanonicalCGaGeometricSpace SpaceEncoder 
            => SpaceDecoder;

        public bool Is4D
            => VSpaceDimensions == 4;

        public bool Is5D
            => VSpaceDimensions == 5;

        /// <summary>
        /// The Unit Scalar CGA 0-Blade
        /// </summary>
        public Float64ConformalBlade OneScalarBlade { get; }

        /// <summary>
        /// The Zero Vector CGA 1-Blade
        /// </summary>
        public Float64ConformalBlade ZeroVectorBlade { get; }

        /// <summary>
        /// The CGA Negative Basis 1-Blade e_{-}
        /// </summary>
        public Float64ConformalBlade En { get; }

        /// <summary>
        /// The CGA Positive Basis 1-Blade  e_{+}
        /// </summary>
        public Float64ConformalBlade Ep { get; }

        /// <summary>
        /// The First EGA Basis 1-Blade e_{1}
        /// </summary>
        public Float64ConformalBlade E1 { get; }

        /// <summary>
        /// The Second EGA Basis 1-Blade e_{1}
        /// </summary>
        public Float64ConformalBlade E2 { get; }

        /// <summary>
        /// The CGA Origin Basis 1-Blade e_{o}
        /// </summary>
        public Float64ConformalBlade Eo { get; }

        public CanonicalSubspace EoVector 
            => Eo.MinkowskiSubspaceBase;

        /// <summary>
        /// The CGA Infinity Basis 1-Blade e_{\infty}
        /// </summary>
        public Float64ConformalBlade Ei { get; }

        public CanonicalSubspace EiVector
            => Ei.MinkowskiSubspaceBase;

        /// <summary>
        /// The CGA Basis 2-Blade e_{\infty} \wedge e_{o}
        /// </summary>
        public Float64ConformalBlade Eoi { get; }

        /// <summary>
        /// The EGA Basis 2-Blade e_{1} \wedge e_{2}
        /// </summary>
        public Float64ConformalBlade E12 { get; }

        /// <summary>
        /// The EGA Basis Pseudo-Scalar
        /// </summary>
        public Float64ConformalBlade Ie { get; }

        /// <summary>
        /// The Inverse of the EGA Basis Pseudo-Scalar
        /// </summary>
        public Float64ConformalBlade IeInv { get; }

        /// <summary>
        /// The Reverse of the EGA Basis Pseudo-Scalar
        /// </summary>
        public Float64ConformalBlade IeRev { get; }

        /// <summary>
        /// The PGA Origin point
        /// </summary>
        public Float64ConformalBlade EoIe { get; }

        /// <summary>
        /// The CGA Direction encoding the EGA Basis Pseudo-Scalar Subspace
        /// </summary>
        public Float64ConformalBlade IeEi { get; }

        /// <summary>
        /// The CGA Basis Pseudo-Scalar
        /// </summary>
        public Float64ConformalBlade Ic { get; }

        /// <summary>
        /// The Inverse of the CGA Basis Pseudo-Scalar
        /// </summary>
        public Float64ConformalBlade IcInv { get; }

        /// <summary>
        /// The Reverse of the CGA Basis Pseudo-Scalar
        /// </summary>
        public Float64ConformalBlade IcRev { get; }


        public Float64ConformalEncoder Encode { get; }

        public Float64ConformalVGaEncoder EncodeVGa
            => Encode.VGa;

        public Float64ConformalHGaEncoder EncodeHGa
            => Encode.HGa;

        public Float64ConformalPGaEncoder EncodePGa
            => Encode.PGa;

        public Float64ConformalOpnsDirectionEncoder EncodeOpnsDirection
            => Encode.OpnsDirection;

        public Float64ConformalOpnsTangentEncoder EncodeOpnsTangent
            => Encode.OpnsTangent;

        public Float64ConformalOpnsFlatEncoder EncodeOpnsFlat
            => Encode.OpnsFlat;

        public Float64ConformalOpnsRoundEncoder EncodeOpnsRound
            => Encode.OpnsRound;

        public Float64ConformalIpnsDirectionEncoder EncodeIpnsDirection
            => Encode.IpnsDirection;

        public Float64ConformalIpnsTangentEncoder EncodeIpnsTangent
            => Encode.IpnsTangent;

        public Float64ConformalIpnsFlatEncoder EncodeIpnsFlat
            => Encode.IpnsFlat;

        public Float64ConformalIpnsRoundEncoder EncodeIpnsRound
            => Encode.IpnsRound;


        protected Float64ConformalSpace(int euclideanDimensions)
            : base(QuadraticSpaceBasisSpecs.CreateCGa(euclideanDimensions + 2))
        {
            if (euclideanDimensions < 2)
                throw new ArgumentOutOfRangeException(nameof(euclideanDimensions));

            SpaceDecoder = CanonicalCGaGeometricSpace.Create(MinkowskiSpaceBase, EuclideanSpaceBase);

            OneScalarBlade = new Float64ConformalBlade(this, MinkowskiSpaceBase.Scalar());
            ZeroVectorBlade = new Float64ConformalBlade(this, MinkowskiSpaceBase.Vector(Enumerable.Repeat(0d, euclideanDimensions + 2).ToArray()));

            E1 = new Float64ConformalBlade(this, MinkowskiSpaceBase.BasisSubspace(0));
            E2 = new Float64ConformalBlade(this, MinkowskiSpaceBase.BasisSubspace(1));

            E12 = new Float64ConformalBlade(this, MinkowskiSpaceBase.BasisSubspace(0, 1));

            Ep = new Float64ConformalBlade(this, MinkowskiSpaceBase.BasisSubspace(euclideanDimensions));
            En = new Float64ConformalBlade(this, MinkowskiSpaceBase.BasisSubspace(euclideanDimensions + 1));
            
            Eo = (En - Ep) / 2;
            Ei = En + Ep;
            
            Eoi = Eo.Op(Ei);

            Ie = new Float64ConformalBlade(this, MinkowskiSpaceBase.BasisSubspace(euclideanDimensions.GetRange().ToArray()));
            IeInv = Ie.Inverse();
            IeRev = Ie.Reverse();

            EoIe = Eo.Op(Ie);
            IeEi = Ie.Op(Ei);

            Ic = new Float64ConformalBlade(this, MinkowskiSpaceBase.Pseudoscalar());
            IcInv = Ic.Inverse();
            IcRev = Ic.Reverse();

            Encode = new Float64ConformalEncoder(this);
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ValidateIs4D()
        {
            if (VSpaceDimensions != 4)
                throw new InvalidOperationException("Conformal space must be 5-dimensional");
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ValidateIs5D()
        {
            if (VSpaceDimensions != 5)
                throw new InvalidOperationException("Conformal space must be 5-dimensional");
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ValidateIs6D()
        {
            if (VSpaceDimensions != 6)
                throw new InvalidOperationException("Conformal space must be 5-dimensional");
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ValidateIs4DOrMore()
        {
            if (VSpaceDimensions < 4)
                throw new InvalidOperationException("Conformal space must be 5-dimensional");
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ValidateIs5DOrMore()
        {
            if (VSpaceDimensions < 5)
                throw new InvalidOperationException("Conformal space must be 5-dimensional");
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ValidateIs6DOrMore()
        {
            if (VSpaceDimensions < 6)
                throw new InvalidOperationException("Conformal space must be 5-dimensional");
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsValidVGaElement(CanonicalSubspace mv)
        {
            if (!IsValidElement(mv)) return false;

            // EGA elements only contain Euclidean basis vectors, but never E-, E+
            for (var j = 0; j < mv.Grade; j++)
            {
                if (!mv[VSpaceDimensions - 2, j].IsNearZero(Tolerances.Zero)) return false;
                if (!mv[VSpaceDimensions - 1, j].IsNearZero(Tolerances.Zero)) return false;
            }
            
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsValidPGaElement(CanonicalSubspace mv)
        {
            if (!IsValidElement(mv)) return false;

            // PGA (= CGAo) elements only contain Eo and Euclidean basis vectors, but never Ei
            return !mv.ContainsVector(Ei.MinkowskiVector);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsValidCGaInfElement(CanonicalSubspace mv)
        {
            if (!IsValidElement(mv)) return false;

            // CGAi elements only contain Ei and Euclidean basis vectors, but never Eo
            return !mv.ContainsVector(Eo.MinkowskiVector);
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64ConformalBlade Blade(CanonicalSubspace mv)
        {
            return new Float64ConformalBlade(this, mv);
        }

        public IEnumerable<Float64ConformalBlade> GetBasisBladesVGa()
        {
            yield return new Float64ConformalBlade(this, BaseSpaceBase.Scalar());

            var indices = (VSpaceDimensions - 2).GetRange().ToArray();

            for (var grade = 1; grade <= VSpaceDimensions; grade++)
            {
                var combinations =
                    indices.GetCombinationsDistinct(grade);

                foreach (var basisIndexList in combinations)
                {
                    var subspace = 
                        BaseSpaceBase.BasisSubspace(basisIndexList.ToArray());

                    yield return new Float64ConformalBlade(this, subspace);
                }
            }
        }

        //[MethodImpl(MethodImplOptions.AggressiveInlining)]
        //public IEnumerable<Float64ConformalBlade> GetBasisBladesPGa()
        //{
        //    return (1UL << VSpaceDimensions - 1)
        //        .GetRange()
        //        .OrderBy(id => id.Grade())
        //        .ThenBy(id => id)
        //        .Select(id =>
        //            BasisSpecs
        //                .BasisMapInverse
        //                .OmMapBasisBlade((IndexSet)id)
        //                .ToConformalBlade(this)
        //        );
        //}

        //[MethodImpl(MethodImplOptions.AggressiveInlining)]
        //public IEnumerable<Float64ConformalBlade> GetBasisBladesCGa()
        //{
        //    return GaSpaceDimensions
        //        .GetRange()
        //        .OrderBy(id => id.Grade())
        //        .ThenBy(id => id)
        //        .Select(id =>
        //            BasisSpecs
        //                .BasisMapInverse
        //                .OmMapBasisBlade((IndexSet)id)
        //                .ToConformalBlade(this)
        //        );
        //}

        //[MethodImpl(MethodImplOptions.AggressiveInlining)]
        //public IEnumerable<Float64ConformalBlade> GetBasisBladesCGaInf()
        //{
        //    return (1UL << VSpaceDimensions - 1)
        //        .GetRange(id => id << 1)
        //        .OrderBy(id => id.Grade())
        //        .ThenBy(id => id)
        //        .Select(id =>
        //            BasisSpecs
        //                .BasisMapInverse
        //                .OmMapBasisBlade((IndexSet)id)
        //                .ToConformalBlade(this)
        //        );
        //}


    }
}
