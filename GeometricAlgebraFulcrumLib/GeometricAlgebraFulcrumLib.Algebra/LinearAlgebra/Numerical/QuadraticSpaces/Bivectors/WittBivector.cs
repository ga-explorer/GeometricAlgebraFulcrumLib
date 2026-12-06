using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors
{
    using RealMatrix = Matrix<double>;

    /// <summary>
    /// A bivector in a Witt quadratic space. Its blades are obtained by mapping the coefficients into the
    /// canonical space of the Witt space, decomposing them there, and mapping each blade's basis back.
    /// </summary>
    public sealed class WittBivector :
        QuadraticBivector<WittQuadraticSpace, WittSubspace, WittBivector, WittSimilitude>
    {

        /// <summary>Adds two Witt bivectors coefficient by coefficient.</summary>
        /// <exception cref="ArgumentException">The operands do not share the same metric.</exception>
        public static WittBivector operator +(WittBivector a, WittBivector b)
        {
            if (!a.BaseSpace.IsSameMetric(b.BaseSpace))
                throw new ArgumentException("Cannot add bivectors from different metric spaces.");

            return new WittBivector(a.BaseSpace, a.CoefficientsMatrix + b.CoefficientsMatrix);
        }

        /// <summary>Subtracts one Witt bivector from another coefficient by coefficient.</summary>
        /// <exception cref="ArgumentException">The operands do not share the same metric.</exception>
        public static WittBivector operator -(WittBivector a, WittBivector b)
        {
            if (!a.BaseSpace.IsSameMetric(b.BaseSpace))
                throw new ArgumentException("Cannot subtract bivectors from different metric spaces.");

            return new WittBivector(a.BaseSpace, a.CoefficientsMatrix - b.CoefficientsMatrix);
        }

        /// <summary>Multiplies a bivector by a real scalar on the right.</summary>
        public static WittBivector operator *(WittBivector bivectorBase, double scalar)
        {
            return new WittBivector(bivectorBase.BaseSpace, bivectorBase.CoefficientsMatrix * scalar);
        }

        /// <summary>Multiplies a bivector by a real scalar on the left.</summary>
        public static WittBivector operator *(double scalar, WittBivector bivectorBase)
        {
            return new WittBivector(bivectorBase.BaseSpace, scalar * bivectorBase.CoefficientsMatrix);
        }

        /// <summary>Divides every coefficient of a bivector by a real scalar.</summary>
        public static WittBivector operator /(WittBivector bivectorBase, double scalar)
        {
            return new WittBivector(bivectorBase.BaseSpace, bivectorBase.CoefficientsMatrix / scalar);
        }

        /// <summary>Cached list of blades in the Witt space; null until first computed and reset on mutation.</summary>
        private List<WittSubspace>? _bladesCache;

        /// <summary>The blades of this bivector, computed on first access and then reused.</summary>
        private List<WittSubspace> CanonicalBlades => _bladesCache ??= ComputeCanonicalBlades();

        /// <summary>Creates a bivector in the given Witt space from an already validated coefficient matrix.</summary>
        internal WittBivector(WittQuadraticSpace spaceBase, RealMatrix coefficientMatrix)
            : base(spaceBase, coefficientMatrix)
        {
        }

        /// <summary>
        /// Maps the coefficient matrix into the canonical space of this Witt space and wraps it as a
        /// <see cref="CanonicalBivector"/> there.
        /// </summary>
        private CanonicalBivector ToCanonicalBivector()
        {
            return BaseSpace.CanonicalSpace.BivectorFromCoefficientsMatrix(
                BaseSpace.MapMatrixToCanonical(CoefficientsMatrix)
            );
        }

        /// <summary>
        /// Decomposes the bivector in the canonical space and maps each resulting blade's basis back into the
        /// Witt space. The weights are carried over unchanged; the mapped basis is not assumed orthonormal.
        /// </summary>
        private List<WittSubspace> ComputeCanonicalBlades()
        {
            var blades = new List<WittSubspace>();

            foreach (var canonicalBlade in ToCanonicalBivector().DecomposeToBlades())
            {
                var basis = BaseSpace.MapColumnVectorsFromCanonical(canonicalBlade.GetBasisMatrix());
                blades.Add(BaseSpace.Subspace(basis, canonicalBlade.Weight, assumeOrthonormal: false));
            }

            return blades;
        }

        /// <summary>Clears the blade cache in addition to the base-class caches whenever the coefficients change.</summary>
        protected override void InvalidateCaches()
        {
            _bladesCache = null;
            base.InvalidateCaches();
        }

        /// <summary>Returns the blades of this bivector as invariant subspaces.</summary>
        public override IEnumerable<WittSubspace> GetInvariantSubspaces() => CanonicalBlades;

        /// <summary>Returns the blades of this bivector as commuting subspaces.</summary>
        public override IEnumerable<WittSubspace> GetCommutingSubspaces() => CanonicalBlades;

        /// <summary>Returns the blades of this bivector.</summary>
        public override IEnumerable<WittSubspace> DecomposeToBlades() => CanonicalBlades;

    }
}
