using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces
{
    using RealMatrix = Matrix<double>;
    using RealVector = Vector<double>;

    /// <summary>
    /// A subspace (blade) of a canonical quadratic space, whose metric is diagonal with entries ±1 (or 0 for a
    /// degenerate direction). The blade is stored as a basis matrix B together with a weight w, so the multivector is
    /// w·(b₁ ∧ ⋯ ∧ bₖ). For conformal geometric algebra (CGA) built on a Minkowski space, the last two coordinates
    /// correspond to the null basis vectors e₊ (index n−2, e₊² = +1) and e₋ (index n−1, e₋² = −1). The class also
    /// provides conversions to the origin/infinity basis (e₀, e∞) and to text or LaTeX.
    /// </summary>
    public sealed class CanonicalSubspace :
        QuadraticSubspace<CanonicalQuadraticSpace, CanonicalSubspace, CanonicalBivector, CanonicalSimilitude>
    {
        /// <summary>
        /// Creates a subspace from a matrix whose columns are the basis vectors.
        /// </summary>
        /// <param name="spaceBase">The canonical space the subspace lives in.</param>
        /// <param name="basisVectors">The basis matrix B; its row count must equal the space dimension.</param>
        /// <param name="weight">The scalar weight w multiplying the blade.</param>
        /// <param name="assumeOrthonormal">When true, the caller guarantees the columns are already orthonormal.</param>
        public static CanonicalSubspace FromColumnVectors(CanonicalQuadraticSpace spaceBase,  RealMatrix basisVectors, double weight = 1.0, bool assumeOrthonormal = false)
        {
            return new CanonicalSubspace(spaceBase, basisVectors, weight, assumeOrthonormal);
        }

        /// <summary>
        /// Creates a subspace spanned by a sequence of vectors, which become the columns of the basis matrix in order.
        /// </summary>
        /// <param name="spaceBase">The canonical space the subspace lives in.</param>
        /// <param name="vectors">The spanning vectors; each must have length equal to the space dimension.</param>
        /// <param name="weight">The scalar weight w multiplying the blade.</param>
        /// <param name="assumeOrthonormal">When true, the vectors are assumed to be orthonormal already.</param>
        public static CanonicalSubspace FromVectors(CanonicalQuadraticSpace spaceBase, IEnumerable<RealVector> vectors, double weight = 1.0, bool assumeOrthonormal = false)
        {
            var matrix = DenseMatrix.Build.DenseOfColumnVectors(vectors);
            return new CanonicalSubspace(spaceBase, matrix, weight, assumeOrthonormal);
        }

        /// <summary>Unary plus: returns the subspace unchanged.</summary>
        public static CanonicalSubspace operator +(CanonicalSubspace subspaceBase) => subspaceBase;

        /// <summary>Unary minus: returns the subspace with its weight negated.</summary>
        public static CanonicalSubspace operator -(CanonicalSubspace subspaceBase) => subspaceBase.Negative();

        /// <summary>Adds a real scalar to a scalar-grade subspace (see AddScalarSubspace).</summary>
        public static CanonicalSubspace operator +(CanonicalSubspace subspace1, double subspace2) => subspace1.AddScalarSubspace(subspace2);

        /// <summary>Adds a real scalar to a scalar-grade subspace; the scalar is on the left.</summary>
        public static CanonicalSubspace operator +(double subspace1, CanonicalSubspace subspace2) => subspace2.AddScalarSubspace(subspace1);

        /// <summary>Adds a vector to a vector-grade subspace (see AddVectorSubspace).</summary>
        public static CanonicalSubspace operator +(CanonicalSubspace subspace1, RealVector subspace2) => subspace1.AddVectorSubspace(subspace2);

        /// <summary>Adds a vector to a vector-grade subspace; the vector is on the left.</summary>
        public static CanonicalSubspace operator +(RealVector subspace1, CanonicalSubspace subspace2) => subspace2.AddVectorSubspace(subspace1);

        /// <summary>Adds two subspaces of the same grade (see AddSubspace).</summary>
        public static CanonicalSubspace operator +(CanonicalSubspace subspace1, CanonicalSubspace subspace2) => subspace1.AddSubspace(subspace2);

        /// <summary>Subtracts a real scalar from a scalar-grade subspace.</summary>
        public static CanonicalSubspace operator -(CanonicalSubspace subspace1, double subspace2) => subspace1.SubtractScalarSubspace(subspace2);

        /// <summary>Computes scalar minus subspace, obtained as (−subspace) + scalar.</summary>
        public static CanonicalSubspace operator -(double subspace1, CanonicalSubspace subspace2) => subspace2.Negative().AddScalarSubspace(subspace1);

        /// <summary>Subtracts a vector from a vector-grade subspace.</summary>
        public static CanonicalSubspace operator -(CanonicalSubspace subspace1, RealVector subspace2) => subspace1.SubtractVectorSubspace(subspace2);

        /// <summary>Computes vector minus subspace, obtained as (−subspace) + vector.</summary>
        public static CanonicalSubspace operator -(RealVector subspace1, CanonicalSubspace subspace2) => subspace2.Negative().AddVectorSubspace(subspace1);

        /// <summary>Subtracts one subspace from another of the same grade.</summary>
        public static CanonicalSubspace operator -(CanonicalSubspace subspace1, CanonicalSubspace subspace2) => subspace1.SubtractSubspace(subspace2);

        /// <summary>Scales the weight of the subspace by a real scalar, with the scalar on the left.</summary>
        public static CanonicalSubspace operator *(double scalar, CanonicalSubspace subspaceBase) => subspaceBase.Times(scalar);

        /// <summary>Scales the weight of the subspace by a real scalar, with the scalar on the right.</summary>
        public static CanonicalSubspace operator *(CanonicalSubspace subspaceBase, double scalar) => subspaceBase.Times(scalar);

        /// <summary>Divides the weight of the subspace by a real scalar.</summary>
        public static CanonicalSubspace operator /(CanonicalSubspace subspaceBase, double scalar) => subspaceBase.Divide(scalar);

        /// <summary>
        /// Internal constructor that forwards the space, basis, weight and orthonormality flag to the base class.
        /// </summary>
        internal CanonicalSubspace(CanonicalQuadraticSpace quadraticSpaceBase, RealMatrix basisVectors, double weight, bool assumeOrthonormal)
            : base(quadraticSpaceBase, basisVectors, weight, assumeOrthonormal) { }

        /// <summary>
        /// Computes Qᵀ·M·X for the metric M and the columns X. Kept for existing callers; delegates to
        /// GetMetricCrossMatrix, the deterministic kernel, so results do not depend on the CPU's SIMD width.
        /// </summary>
        /// <param name="otherMatrix">The matrix X whose columns are paired with the basis under the metric.</param>
        internal RealMatrix GetMetricCrossMatrixOptimized(RealMatrix otherMatrix)
            => GetMetricCrossMatrix(otherMatrix);

        /// <summary>
        /// Computes Qᵀ·M·v for a vector v. Kept for existing callers; delegates to GetMetricCrossVector.
        /// </summary>
        /// <param name="vector">The vector v paired with the basis under the metric.</param>
        internal RealVector GetMetricCrossVectorOptimized(RealVector vector)
            => GetMetricCrossVector(vector);

        /// <summary>
        /// Returns the e₀ (origin) coefficient of a CGA vector in the Minkowski plane. With e₀ = (e₋ − e₊)/2, the
        /// coefficient is w·(vₙ − vₚ), where vₚ and vₙ are the e₊ and e₋ components of the stored vector.
        /// Returns 0 in a Euclidean space. Throws if the subspace is not a vector or the metric is neither Euclidean nor Minkowski.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double GetCGaVectorEoScalar()
        {
            if (!IsVector()) throw new InvalidOperationException();
            if (BaseSpace.IsEuclidean) return 0d;

            // Locate the e₊ and e₋ components, which are the last two coordinates.
            var epIndex = SpaceDimensions - 2;
            var enIndex = SpaceDimensions - 1;

            if (BaseSpace.IsMinkowski)
                return Weight * (BasisMatrix[enIndex, 0] - BasisMatrix[epIndex, 0]);

            throw new InvalidOperationException();
        }

        /// <summary>
        /// Returns the e∞ (point-at-infinity) coefficient of a CGA vector in the Minkowski plane. With e∞ = e₋ + e₊,
        /// the coefficient is w·(vₙ + vₚ)/2, where vₚ and vₙ are the e₊ and e₋ components of the stored vector.
        /// Returns 0 in a Euclidean space. Throws if the subspace is not a vector or the metric is neither Euclidean nor Minkowski.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double GetCGaVectorEiScalar()
        {
            if (!IsVector()) throw new InvalidOperationException();
            if (BaseSpace.IsEuclidean) return 0d;

            // Locate the e₊ and e₋ components, which are the last two coordinates.
            var epIndex = SpaceDimensions - 2;
            var enIndex = SpaceDimensions - 1;

            if (BaseSpace.IsMinkowski)
                return Weight * (BasisMatrix[enIndex, 0] + BasisMatrix[epIndex, 0]) / 2;

            throw new InvalidOperationException();
        }

        /// <summary>
        /// Formats the blade in the standard CGA e₊/e₋ notation as plain text, using subscripts 1…n−2 for the
        /// Euclidean directions and p, n for the last two basis vectors.
        /// </summary>
        public string ToCGaEpnText()
        {
            // Label the Euclidean directions 1…n−2, then the two Minkowski directions as p and n.
            var basisSubscripts = SpaceDimensions.GetRange(i => (i + 1).ToString()).ToArray();
            basisSubscripts[SpaceDimensions - 2] = "p";
            basisSubscripts[SpaceDimensions - 1] = "n";
            return ToGaText(basisSubscripts);
        }

        /// <summary>
        /// Formats the blade in the standard CGA e₊/e₋ notation as LaTeX, using the same labels as ToCGaEpnText.
        /// </summary>
        public string ToCGaEpnLaTeX()
        {
            // Label the Euclidean directions 1…n−2, then the two Minkowski directions as p and n.
            var basisSubscripts = SpaceDimensions.GetRange(i => (i + 1).ToString()).ToArray();
            basisSubscripts[SpaceDimensions - 2] = "p";
            basisSubscripts[SpaceDimensions - 1] = "n";
            return ToGaLaTeX(basisSubscripts);
        }

        /// <summary>
        /// Rewrites the blade in the origin/infinity basis (e₀, e∞) and formats it as plain text. Requires a Minkowski
        /// space. The conversion uses e₊ = −e₀ + e∞/2 and e₋ = e₀ + e∞/2, so a term containing e₊ or e₋ is expanded
        /// into the new basis, and terms are sorted by grade and then by index set. Returns "0" when everything cancels.
        /// </summary>
        public string ToCGaEoiText()
        {
            if (!BaseSpace.IsMinkowski) throw new InvalidOperationException();

            var n = SpaceDimensions;
            var plusIndex = n - 2;
            var minusIndex = n - 1;

            // Expand every term of the blade into the (e₀, e∞) basis, starting from its scalar coefficients.
            var oldDict = GetGaBasisScalarDictionary();
            var newDict = new Dictionary<IndexSet, double>();

            foreach (var (indexSet, coeff) in oldDict)
            {
                var hasPlus = indexSet.SetContains(plusIndex);
                var hasMinus = indexSet.SetContains(minusIndex);

                // Strip the Minkowski indices to get the Euclidean part of the index set.
                var euclidSet = indexSet;
                if (hasPlus) euclidSet = euclidSet.TryRemove(plusIndex);
                if (hasMinus) euclidSet = euclidSet.TryRemove(minusIndex);

                // Euclidean-only term: unchanged.
                if (!hasPlus && !hasMinus)
                {
                    newDict.AddTerm(euclidSet, coeff, Tolerances.Zero);
                }
                // e₊ term: e₊ = −e₀ + e∞/2.
                else if (hasPlus && !hasMinus)
                {
                    newDict.AddTerm(euclidSet.TryInsert(plusIndex), -coeff, Tolerances.Zero);
                    newDict.AddTerm(euclidSet.TryInsert(minusIndex), 0.5 * coeff, Tolerances.Zero);
                }
                // e₋ term: e₋ = e₀ + e∞/2.
                else if (!hasPlus && hasMinus)
                {
                    newDict.AddTerm(euclidSet.TryInsert(plusIndex), coeff, Tolerances.Zero);
                    newDict.AddTerm(euclidSet.TryInsert(minusIndex), 0.5 * coeff, Tolerances.Zero);
                }
                // e₊ ∧ e₋ term: e₊ ∧ e₋ = −e₀ ∧ e∞.
                else
                {
                    newDict.AddTerm(euclidSet.TryInsert(plusIndex).TryInsert(minusIndex), -coeff, Tolerances.Zero);
                }
            }

            if (newDict.Count == 0) return "0";

            // Discard numerically zero terms and sort by grade, then by index set, for a stable output order.
            var sortedTerms = newDict
                .Where(kv => Math.Abs(kv.Value) > Tolerances.Zero)
                .OrderBy(kv => kv.Key.Count)
                .ThenBy(kv => kv.Key)
                .ToList();

            if (sortedTerms.Count == 0) return "0";

            var sb = new StringBuilder();
            for (var t = 0; t < sortedTerms.Count; t++)
            {
                var (set, c) = sortedTerms[t];
                sb.Append(FormatTextTerm(set, c, isFirst: t == 0));
            }

            return sb.Length == 0 ? "0" : sb.ToString();

            // Formats a real number: NaN and infinity get placeholders, near-integers print without decimals,
            // and anything else uses six significant digits.
            string FormatNumber(double value)
            {
                if (double.IsNaN(value)) return @"\text{NaN}";
                if (double.IsInfinity(value)) return @"\infty";
                return value.IsNearInteger(Tolerances.Equivalence)
                    ? Math.Round(value).ToString(CultureInfo.InvariantCulture)
                    : value.ToString("G6");
            }

            // Formats one term as sign, optional coefficient, and blade label such as <1,2,o,∞>. The sign is
            // written before the first term and as an infix " + " or " - " otherwise.
            string FormatTextTerm(IndexSet set, double coeff, bool isFirst)
            {
                var absCoeff = Math.Abs(coeff);
                var grade = set.Count;

                string prefix;
                if (isFirst) prefix = coeff < 0 ? "-" : "";
                else prefix = coeff < 0 ? " - " : " + ";

                // Scalars have no blade part.
                if (grade == 0) return prefix + FormatNumber(absCoeff);

                // A coefficient of ±1 is omitted in front of a blade.
                var coeffStr = Math.Abs(absCoeff - 1.0) < Tolerances.Equivalence ? "" : FormatNumber(absCoeff) + " ";

                // Build the blade label: index n−2 is written as o, index n−1 as ∞, and the rest as 1-based numbers.
                var blade = new StringBuilder();
                blade.Append("<");
                for (var i = 0; i < set.Count; i++)
                {
                    if (i > 0) blade.Append(",");
                    var idx = set[i];
                    if (idx == n - 2) blade.Append("o");
                    else if (idx == n - 1) blade.Append("∞");
                    else blade.Append(idx + 1);
                }
                blade.Append(">");

                return prefix + coeffStr + blade;
            }
        }

        /// <summary>
        /// Rewrites the blade in the origin/infinity basis (e₀, e∞) and formats it as LaTeX. Uses the same expansion
        /// as ToCGaEoiText, but writes coefficients as fractions where they are simple rationals.
        /// </summary>
        public string ToCGaEoiLaTeX()
        {
            if (!BaseSpace.IsMinkowski) throw new InvalidOperationException();

            var n = SpaceDimensions;
            var plusIndex = n - 2;
            var minusIndex = n - 1;

            // Expand every term of the blade into the (e₀, e∞) basis, starting from its scalar coefficients.
            var oldDict = GetGaBasisScalarDictionary();
            var newDict = new Dictionary<IndexSet, double>();

            foreach (var (indexSet, coeff) in oldDict)
            {
                var hasPlus = indexSet.SetContains(plusIndex);
                var hasMinus = indexSet.SetContains(minusIndex);

                // Strip the Minkowski indices to get the Euclidean part of the index set.
                var euclidSet = indexSet;
                if (hasPlus) euclidSet = euclidSet.TryRemove(plusIndex);
                if (hasMinus) euclidSet = euclidSet.TryRemove(minusIndex);

                // Euclidean-only term: unchanged.
                if (!hasPlus && !hasMinus)
                {
                    newDict.AddTerm(euclidSet, coeff, Tolerances.Zero);
                }
                // e₊ term: e₊ = −e₀ + e∞/2.
                else if (hasPlus && !hasMinus)
                {
                    newDict.AddTerm(euclidSet.TryInsert(plusIndex), -coeff, Tolerances.Zero);
                    newDict.AddTerm(euclidSet.TryInsert(minusIndex), 0.5 * coeff, Tolerances.Zero);
                }
                // e₋ term: e₋ = e₀ + e∞/2.
                else if (!hasPlus && hasMinus)
                {
                    newDict.AddTerm(euclidSet.TryInsert(plusIndex), coeff, Tolerances.Zero);
                    newDict.AddTerm(euclidSet.TryInsert(minusIndex), 0.5 * coeff, Tolerances.Zero);
                }
                // e₊ ∧ e₋ term: e₊ ∧ e₋ = −e₀ ∧ e∞.
                else
                {
                    newDict.AddTerm(euclidSet.TryInsert(plusIndex).TryInsert(minusIndex), -coeff, Tolerances.Zero);
                }
            }

            if (newDict.Count == 0) return "0";

            // Discard numerically zero terms and sort by grade, then by index set, for a stable output order.
            var sortedTerms = newDict
                .Where(kv => Math.Abs(kv.Value) > Tolerances.Zero)
                .OrderBy(kv => kv.Key.Count)
                .ThenBy(kv => kv.Key)
                .ToList();

            if (sortedTerms.Count == 0) return "0";

            var sb = new StringBuilder();
            for (var t = 0; t < sortedTerms.Count; t++)
            {
                var (set, c) = sortedTerms[t];
                sb.Append(FormatLaTeXTerm(set, c, isFirst: t == 0));
            }

            return sb.Length == 0 ? "0" : sb.ToString();

            // Formats a real number as LaTeX: NaN and infinity get placeholders, integers print directly, and
            // values near a simple fraction with denominator at most 20 print as the fraction num/den. Otherwise six significant digits.
            string FormatNumber(double value)
            {
                if (double.IsNaN(value)) return @"\text{NaN}";
                if (double.IsInfinity(value)) return @"\infty";

                if (value.IsNearInteger(Tolerances.Equivalence))
                    return Math.Round(value).ToString(CultureInfo.InvariantCulture);

                // Check the common fractions first, then search denominators 2…20 for a close rational.
                if (value.IsNearEqual(1d / 2d, Tolerances.Equivalence)) return @"\frac{1}{2}";
                if (value.IsNearEqual(1d / 4d, Tolerances.Equivalence)) return @"\frac{1}{4}";
                if (value.IsNearEqual(3d / 4d, Tolerances.Equivalence)) return @"\frac{3}{4}";
                if (value.IsNearEqual(1d / 3d, Tolerances.Equivalence)) return @"\frac{1}{3}";
                if (value.IsNearEqual(2d / 3d, Tolerances.Equivalence)) return @"\frac{2}{3}";
                if (value.IsNearEqual(1d / 6d, Tolerances.Equivalence)) return @"\frac{1}{6}";
                if (value.IsNearEqual(5d / 6d, Tolerances.Equivalence)) return @"\frac{5}{6}";

                for (var den = 2; den <= 20; den++)
                {
                    var num = Math.Round(value * den);
                    if (value.IsNearEqual(num / den, Tolerances.Equivalence) && !num.IsNearZero(Tolerances.Zero))
                    {
                        return num.IsNearOne(Tolerances.Equivalence)
                            ? $"\\frac{{1}}{{{den}}}"
                            : $"\\frac{{{num}}}{{{den}}}";
                    }
                }

                return value.ToString("G6");
            }

            // Formats one term as LaTeX: sign, optional coefficient, and the blade written as e with a subscript.
            string FormatLaTeXTerm(IndexSet set, double coeff, bool isFirst)
            {
                var absCoeff = Math.Abs(coeff);
                var grade = set.Count;

                string prefix;
                if (isFirst) prefix = coeff < 0 ? "-" : "";
                else prefix = coeff < 0 ? " - " : " + ";

                // Scalars have no blade part.
                if (grade == 0) return prefix + FormatNumber(absCoeff);

                // A coefficient of ±1 is omitted in front of a blade.
                var coeffStr = Math.Abs(absCoeff - 1.0) < Tolerances.Equivalence ? "" : FormatNumber(absCoeff) + " ";

                // Build the subscript: index n−2 is written as o, index n−1 as ∞, and the rest as 1-based numbers.
                var blade = new StringBuilder();
                blade.Append(@"\boldsymbol{e}_{");
                for (var i = 0; i < set.Count; i++)
                {
                    if (i > 0) blade.Append(",");
                    var idx = set[i];
                    if (idx == n - 2) blade.Append("o");
                    else if (idx == n - 1) blade.Append(@"\infty");
                    else blade.Append(idx + 1);
                }
                blade.Append("}");

                return prefix + coeffStr + blade;
            }
        }
    }
}
