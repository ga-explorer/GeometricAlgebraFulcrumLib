using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors
{
    using RealMatrix = Matrix<double>;

    /// <summary>
    /// A bivector in a Sylvester quadratic space. Its blades are obtained by mapping the coefficients into the
    /// base metric space, decomposing them there, and mapping each blade's basis back to the Sylvester space.
    /// </summary>
    public sealed class SylvesterBivector :
        QuadraticBivector<SylvesterQuadraticSpace, SylvesterSubspace, SylvesterBivector, SylvesterSimilitude>
    {

        /// <summary>Adds two Sylvester bivectors coefficient by coefficient.</summary>
        /// <exception cref="ArgumentException">The operands do not share the same metric.</exception>
        public static SylvesterBivector operator +(SylvesterBivector a, SylvesterBivector b)
        {
            if (!a.BaseSpace.IsSameMetric(b.BaseSpace))
                throw new ArgumentException("Cannot add bivectors from different metric spaces.");

            return new SylvesterBivector(a.BaseSpace, a.CoefficientsMatrix + b.CoefficientsMatrix);
        }

        /// <summary>Subtracts one Sylvester bivector from another coefficient by coefficient.</summary>
        /// <exception cref="ArgumentException">The operands do not share the same metric.</exception>
        public static SylvesterBivector operator -(SylvesterBivector a, SylvesterBivector b)
        {
            if (!a.BaseSpace.IsSameMetric(b.BaseSpace))
                throw new ArgumentException("Cannot subtract bivectors from different metric spaces.");

            return new SylvesterBivector(a.BaseSpace, a.CoefficientsMatrix - b.CoefficientsMatrix);
        }

        /// <summary>Multiplies a bivector by a real scalar on the right.</summary>
        public static SylvesterBivector operator *(SylvesterBivector bivectorBase, double scalar)
        {
            return new SylvesterBivector(bivectorBase.BaseSpace, bivectorBase.CoefficientsMatrix * scalar);
        }

        /// <summary>Multiplies a bivector by a real scalar on the left.</summary>
        public static SylvesterBivector operator *(double scalar, SylvesterBivector bivectorBase)
        {
            return bivectorBase * scalar;
        }

        /// <summary>Divides every coefficient of a bivector by a real scalar.</summary>
        public static SylvesterBivector operator /(SylvesterBivector bivectorBase, double scalar)
        {
            return new SylvesterBivector(bivectorBase.BaseSpace, bivectorBase.CoefficientsMatrix / scalar);
        }

        /// <summary>Cached list of blades in the Sylvester space; null until first computed and reset on mutation.</summary>
        private List<SylvesterSubspace>? _bladesCache;

        /// <summary>Creates a bivector in the given Sylvester space from an already validated coefficient matrix.</summary>
        internal SylvesterBivector(SylvesterQuadraticSpace spaceBase, RealMatrix coefficientMatrix)
            : base(spaceBase, coefficientMatrix)
        {
        }

        /// <summary>
        /// Maps the coefficient matrix into the base metric space of this Sylvester space and wraps it as a
        /// <see cref="CanonicalBivector"/> there.
        /// </summary>
        private CanonicalBivector ToBaseBivector()
        {
            return BaseSpace.BaseMetricSpace.BivectorFromCoefficientsMatrix(
                BaseSpace.MapBivectorToBaseSpace(CoefficientsMatrix)
            );
        }

        /// <summary>
        /// Decomposes the bivector in the base metric space and maps each resulting blade's basis back into the
        /// Sylvester space. The weights are carried over unchanged; the mapped basis is not assumed orthonormal.
        /// </summary>
        private List<SylvesterSubspace> ComputeBlades()
        {
            var blades = new List<SylvesterSubspace>();

            foreach (var baseBlade in ToBaseBivector().DecomposeToBlades())
            {
                var basis = BaseSpace.MapColumnVectorsFromBaseSpace(baseBlade.GetBasisMatrix());
                blades.Add(BaseSpace.Subspace(basis, baseBlade.Weight, assumeOrthonormal: false));
            }

            return blades;
        }

        /// <summary>Clears the blade cache in addition to the base-class caches whenever the coefficients change.</summary>
        protected override void InvalidateCaches()
        {
            _bladesCache = null;
            base.InvalidateCaches();
        }

        /// <summary>Returns the blades of this bivector as invariant subspaces; identical to <see cref="DecomposeToBlades"/>.</summary>
        public override IEnumerable<SylvesterSubspace> GetInvariantSubspaces()
        {
            return DecomposeToBlades();
        }

        /// <summary>Returns the blades of this bivector as commuting subspaces; identical to <see cref="DecomposeToBlades"/>.</summary>
        public override IEnumerable<SylvesterSubspace> GetCommutingSubspaces()
        {
            return DecomposeToBlades();
        }

        /// <summary>Returns the blades of this bivector, computing and caching them on first use.</summary>
        public override IEnumerable<SylvesterSubspace> DecomposeToBlades()
        {
            return _bladesCache ??= ComputeBlades();
        }

    }
}
