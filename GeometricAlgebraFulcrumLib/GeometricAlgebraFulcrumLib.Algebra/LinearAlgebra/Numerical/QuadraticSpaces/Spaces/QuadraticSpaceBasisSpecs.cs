using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;

// Alias for the MathNet real matrix type used for the basis-change matrices.
using RealMatrix = MathNet.Numerics.LinearAlgebra.Matrix<double>;

/// <summary>
/// Holds the named bases of a quadratic space: the base canonical space that stores the metric, the Euclidean space of the vector part, the display labels used for LaTeX and plain-text output, and the matrices that convert between the base basis and the display basis.
/// Instances are created only by the static factories CreateVGa, CreateCGa and CreateCGaOrthogonal, and each factory caches one instance per dimension.
/// </summary>
public sealed class QuadraticSpaceBasisSpecs
{
    /// <summary>
    /// Builds the basis-change matrices between the diagonal conformal basis (e₁…eₙ, e₊, e₋) and the null conformal basis (e₀, e₁…eₙ, e∞), for a conformal space with n Euclidean dimensions.
    /// The forward matrix maps diagonal coordinates to null coordinates, and its columns are the null-basis images of the diagonal basis vectors. The inverse matrix maps null coordinates back to diagonal coordinates.
    /// </summary>
    /// <param name="n">The number of Euclidean basis vectors. The conformal space has n + 2 dimensions.</param>
    /// <returns>The forward matrix and its inverse, both of size (n + 2) × (n + 2).</returns>
    private static (RealMatrix Forward, RealMatrix Inverse) GetCgaBasisTransformMatrices(int n)
    {
        var dim = n + 2;

        // Zero sparse matrices; only the nonzero entries are set below
        var forward = RealMatrix.Build.Sparse(dim, dim);
        var inverse = RealMatrix.Build.Sparse(dim, dim);

        // Null-basis positions of e₀ (first) and e∞ (last)
        var eoIdxNull = 0;
        var eiIdxNull = dim - 1;

        // Diagonal-basis positions of e₊ and e₋, which follow the n Euclidean vectors
        var epIdxDiag = n;
        var emIdxDiag = n + 1;

        // Step 1. Euclidean vectors: each eₖ is the same vector in both bases, so only its position moves, from k in the diagonal basis to k + 1 in the null basis
        for (var k = 0; k < n; k++)
        {
            forward[k + 1, k] = 1.0;
            inverse[k, k + 1] = 1.0;
        }

        // Step 2. Forward matrix, diagonal to null: e₊ maps to e₀ − ½e∞
        forward[eoIdxNull, epIdxDiag] = 1.0;
        forward[eiIdxNull, epIdxDiag] = -0.5;

        // Step 2 (cont.). e₋ maps to e₀ + ½e∞
        forward[eoIdxNull, emIdxDiag] = 1.0;
        forward[eiIdxNull, emIdxDiag] = 0.5;

        // Step 3. Inverse matrix, null to diagonal: e₀ maps to ½e₊ + ½e₋
        inverse[epIdxDiag, eoIdxNull] = 0.5;
        inverse[emIdxDiag, eoIdxNull] = 0.5;

        // Step 3 (cont.). e∞ maps to −e₊ + e₋
        inverse[epIdxDiag, eiIdxNull] = -1.0;
        inverse[emIdxDiag, eiIdxNull] = 1.0;

        return (forward, inverse);
    }


    /// <summary>
    /// The base canonical space that stores the metric and the coefficients of multivectors. For conformal specifications its coordinates are in the diagonal basis.
    /// </summary>
    public CanonicalQuadraticSpace BaseSpaceBase { get; }

    /// <summary>
    /// The Euclidean space of the vector part. For conformal specifications it has n dimensions, which excludes the two extra conformal vectors.
    /// </summary>
    public EuclideanQuadraticSpace EuclideanSpaceBase { get; }

    /// <summary>
    /// The numerical tolerances of the base space.
    /// </summary>
    public NumericalLinearAlgebraTolerances Tolerances
        => BaseSpaceBase.Tolerances;

    /// <summary>
    /// The basis-vector labels for LaTeX output, in basis order.
    /// </summary>
    public IReadOnlyList<string> LaTeXVectorSubscripts { get; }

    /// <summary>
    /// The basis-vector labels for plain-text output, in basis order.
    /// </summary>
    public IReadOnlyList<string> TextVectorSubscripts { get; }

    /// <summary>
    /// The forward basis-change matrix. It maps base-basis coordinates to display-basis coordinates, and it is the identity for specifications that use the base basis as their display basis.
    /// </summary>
    public RealMatrix BasisMap { get; }

    /// <summary>
    /// The inverse of BasisMap, which maps display-basis coordinates back to base-basis coordinates.
    /// </summary>
    public RealMatrix BasisMapInverse { get; }

    /// <summary>
    /// The dimension of the vector space, which is the number of basis vectors. For conformal specifications this is n + 2.
    /// </summary>
    public int VSpaceDimensions
        => LaTeXVectorSubscripts.Count;

    /// <summary>
    /// The number of basis blades of the geometric algebra, which is 2 raised to the power VSpaceDimensions.
    /// </summary>
    public ulong GaSpaceDimensions
        => 1ul << VSpaceDimensions;


    /// <summary>
    /// Creates a specification from an explicit basis map and its inverse. This constructor is used for conformal specifications, whose display basis (e₀, e₁…eₙ, e∞) differs from the base basis (e₁…eₙ, e₊, e₋).
    /// </summary>
    /// <param name="processor">The base canonical space that stores the metric.</param>
    /// <param name="euclideanProcessor">The Euclidean space of the vector part.</param>
    /// <param name="laTeXVectorSubscripts">The basis-vector labels for LaTeX output.</param>
    /// <param name="textVectorSubscripts">The basis-vector labels for plain-text output.</param>
    /// <param name="basisMap">The forward basis-change matrix.</param>
    /// <param name="basisMapInverse">The inverse basis-change matrix.</param>
    private QuadraticSpaceBasisSpecs(CanonicalQuadraticSpace processor, EuclideanQuadraticSpace euclideanProcessor, IReadOnlyList<string> laTeXVectorSubscripts, IReadOnlyList<string> textVectorSubscripts, RealMatrix basisMap, RealMatrix basisMapInverse)
    {
        // Store the spaces, labels and basis maps as given
        BaseSpaceBase = processor;
        EuclideanSpaceBase = euclideanProcessor;
        LaTeXVectorSubscripts = laTeXVectorSubscripts;
        TextVectorSubscripts = textVectorSubscripts;
        BasisMap = basisMap;
        BasisMapInverse = basisMapInverse;
    }


    /// <summary>
    /// Returns the basis blades of the base space, each mapped through BasisMapInverse. The sequence is evaluated lazily, so the mapping runs as the caller enumerates it.
    /// </summary>
    /// <returns>One canonical subspace for each basis blade of the base space.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IEnumerable<CanonicalSubspace> GetBasisBlades()
    {
        return BaseSpaceBase
            .BasisSubspaces()
            .Select(s => s.MapUsing(BasisMapInverse));
    }


    /// <summary>
    /// Formats a nonzero coefficient as the signed prefix of a LaTeX term. A coefficient of exactly 1 or −1 becomes a bare sign, because the basis blade follows it. Any other value is written with eight significant digits, and a power-of-ten exponent is written as a multiplication by ten raised to that exponent.
    /// </summary>
    /// <param name="scalar">The nonzero coefficient.</param>
    /// <returns>A string that begins with a space, then a plus or minus sign, then the magnitude.</returns>
    private static string ScalarToLaTeX(double scalar)
    {
        Debug.Assert(scalar != 0);

        // A unit coefficient is shown as a bare sign
        if (scalar == 1)
            return " +";

        if (scalar == -1)
            return " -";

        // Magnitude with up to eight significant digits
        var scalarText =
            Math.Abs(scalar).ToString("G8");

        // Position of the exponent marker, if the value is in scientific notation
        var eIndex =
            scalarText.IndexOf(
                'E',
                StringComparison.InvariantCultureIgnoreCase
            );

        if (eIndex < 0)
            return scalar > 0
                ? " + " + scalarText
                : " - " + scalarText;

        // Split the scientific notation into mantissa and exponent
        var scalarTextPart1 =
            scalarText[..eIndex];

        var scalarTextPart2 =
            scalarText[(eIndex + 1)..];

        // Rewrite as mantissa multiplied by ten raised to the exponent
        scalarText = @$"{scalarTextPart1}\times10^{{{scalarTextPart2}}}";

        return scalar > 0
            ? " + " + scalarText
            : " - " + scalarText;
    }

    /// <summary>
    /// Formats a nonzero coefficient for a term that has no basis blade, which is the scalar part of a multivector. Unlike ScalarToLaTeX, a coefficient of 1 or −1 is still written as a number. Exponents are handled the same way.
    /// </summary>
    /// <param name="scalar">The nonzero coefficient.</param>
    /// <returns>A string that begins with a space, then a plus or minus sign, then the magnitude.</returns>
    private static string ScalarTermToLaTeX(double scalar)
    {
        Debug.Assert(scalar != 0);

        // Magnitude with up to eight significant digits
        var scalarText =
            Math.Abs(scalar).ToString("G8");

        // Position of the exponent marker, if the value is in scientific notation
        var eIndex =
            scalarText.IndexOf(
                'E',
                StringComparison.InvariantCultureIgnoreCase
            );

        if (eIndex < 0)
            return scalar > 0
                ? " + " + scalarText
                : " - " + scalarText;

        // Split the scientific notation into mantissa and exponent
        var scalarTextPart1 =
            scalarText[..eIndex];

        var scalarTextPart2 =
            scalarText[(eIndex + 1)..];

        // Rewrite as mantissa multiplied by ten raised to the exponent
        scalarText = @$"{scalarTextPart1}\times10^{{{scalarTextPart2}}}";

        return scalar > 0
            ? " + " + scalarText
            : " - " + scalarText;
    }

    /// <summary>
    /// Writes a basis blade as a bold letter e with a subscript made of its vector labels, separated by commas, in the order the index set enumerates them.
    /// </summary>
    /// <param name="id">A nonempty index set of basis-vector positions.</param>
    /// <returns>The LaTeX display string for the blade.</returns>
    private string BasisBladeToLaTeX(IndexSet id)
    {
        Debug.Assert(!id.IsEmptySet && id.ToUInt64() < GaSpaceDimensions);

        var subscriptText =
            id
                .Select(i => LaTeXVectorSubscripts[i])
                .ConcatenateText(",");

        return @$"\boldsymbol{{e}}_{{{subscriptText}}}";
    }

    /// <summary>
    /// Formats one LaTeX term. An empty index set gives the scalar term. Otherwise the term is a signed coefficient, a space, and the basis blade.
    /// </summary>
    /// <param name="id">The index set of the basis blade. Empty for the scalar part.</param>
    /// <param name="scalar">The coefficient of the term.</param>
    /// <returns>The LaTeX text of the term.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private string TermToLaTeX(IndexSet id, double scalar)
    {
        return id.IsEmptySet
            ? ScalarTermToLaTeX(scalar)
            : $"{ScalarToLaTeX(scalar)} {BasisBladeToLaTeX(id)}";
    }


    /// <summary>
    /// Formats a nonzero coefficient as the signed prefix of a plain-text term. A coefficient of exactly 1 or −1 becomes a bare sign. Any other value is written with eight significant digits, and a power-of-ten exponent is written as a star, then ten raised to that exponent with a caret.
    /// </summary>
    /// <param name="scalar">The nonzero coefficient.</param>
    /// <returns>A string that begins with a space, then a plus or minus sign, then the magnitude.</returns>
    private static string ScalarToText(double scalar)
    {
        Debug.Assert(scalar != 0);

        // A unit coefficient is shown as a bare sign
        if (scalar == 1)
            return " +";

        if (scalar == -1)
            return " -";

        // Magnitude with up to eight significant digits
        var scalarText =
            Math.Abs(scalar).ToString("G8");

        // Position of the exponent marker, if the value is in scientific notation
        var eIndex =
            scalarText.IndexOf(
                'E',
                StringComparison.InvariantCultureIgnoreCase
            );

        if (eIndex < 0)
            return scalar > 0
                ? " + " + scalarText
                : " - " + scalarText;

        // Split the scientific notation into mantissa and exponent
        var scalarTextPart1 =
            scalarText[..eIndex];

        var scalarTextPart2 =
            scalarText[(eIndex + 1)..];

        // Rewrite as mantissa, a star, ten, a caret and the exponent
        scalarText = $"{scalarTextPart1} * 10^{scalarTextPart2}";

        return scalar > 0
            ? " + " + scalarText
            : " - " + scalarText;
    }

    /// <summary>
    /// Formats a nonzero coefficient for a plain-text scalar term, which is a term with no basis blade. The term is marked with an empty pair of angle brackets. A coefficient of 1 or −1 is still written as a number.
    /// </summary>
    /// <param name="scalar">The nonzero coefficient.</param>
    /// <returns>A string that begins with a space, then a plus or minus sign, then the magnitude and the empty angle-bracket marker.</returns>
    private static string ScalarTermToText(double scalar)
    {
        Debug.Assert(scalar != 0);

        // Magnitude with up to eight significant digits
        var scalarText =
            Math.Abs(scalar).ToString("G8");

        // Position of the exponent marker, if the value is in scientific notation
        var eIndex =
            scalarText.IndexOf(
                'E',
                StringComparison.InvariantCultureIgnoreCase
            );

        if (eIndex < 0)
            return scalar > 0
                ? " + " + scalarText + "<>"
                : " - " + scalarText + "<>";

        // Split the scientific notation into mantissa and exponent
        var scalarTextPart1 =
            scalarText[..eIndex];

        var scalarTextPart2 =
            scalarText[(eIndex + 1)..];

        // Rewrite as mantissa, a star, ten, a caret and the exponent
        scalarText = $"{scalarTextPart1} * 10^{scalarTextPart2}";

        return scalar > 0
            ? " + " + scalarText + "<>"
            : " - " + scalarText + "<>";
    }

    /// <summary>
    /// Writes a basis blade as its vector labels inside angle brackets, separated by commas and a space.
    /// </summary>
    /// <param name="id">A nonempty index set of basis-vector positions.</param>
    /// <returns>The plain-text display string for the blade.</returns>
    private string BasisBladeToText(IndexSet id)
    {
        Debug.Assert(!id.IsEmptySet && id.ToUInt64() < GaSpaceDimensions);

        var subscriptText =
            id
                .Select(i => TextVectorSubscripts[i])
                .ConcatenateText(", ");

        return $"<{subscriptText}>";
    }

    /// <summary>
    /// Formats one plain-text term. An empty index set gives the scalar term. Otherwise the term is a signed coefficient, a space, and the basis blade.
    /// </summary>
    /// <param name="id">The index set of the basis blade. Empty for the scalar part.</param>
    /// <param name="scalar">The coefficient of the term.</param>
    /// <returns>The plain-text form of the term.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private string TermToText(IndexSet id, double scalar)
    {
        return id.IsEmptySet
            ? ScalarTermToText(scalar)
            : $"{ScalarToText(scalar)} {BasisBladeToText(id)}";
    }


    /// <summary>
    /// Formats a plain real number as a LaTeX expression in this specification's basis. The number is treated as a scalar multivector in the base space, and the result is formatted by ToLaTeX(CanonicalSubspace).
    /// </summary>
    /// <param name="mv">The real value to format.</param>
    /// <returns>The LaTeX text of the scalar.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string ToLaTeX(double mv)
    {
        return ToLaTeX(
            BaseSpaceBase.Scalar(mv)
        );
    }


    /// <summary>
    /// Formats a plain real number as plain text in this specification's basis. The number is treated as a scalar multivector in the base space, and the result is formatted by ToText(CanonicalSubspace).
    /// </summary>
    /// <param name="mv">The real value to format.</param>
    /// <returns>The plain-text form of the scalar.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string ToText(double mv)
    {
        return ToText(
            BaseSpaceBase.Scalar(mv)
        );
    }


    /// <summary>
    /// Yields the LaTeX labels for a conformal space. In the orthogonal case the labels are 1 to n, then one for e₊ and one for e₋. In the null case they are one for e₀, then 1 to n, then one for e∞.
    /// </summary>
    /// <param name="vSpaceDimensions">The total number of basis vectors, n + 2.</param>
    /// <param name="orthogonalBasis">True for the diagonal basis; false for the null basis.</param>
    /// <returns>The labels, in basis order.</returns>
    private static IEnumerable<string> GetCGaLaTeXVectorSubscripts(int vSpaceDimensions, bool orthogonalBasis = false)
    {
        if (orthogonalBasis)
        {
            for (var i = 0; i < vSpaceDimensions - 2; i++)
                yield return (i + 1).ToString();

            yield return "+";
            yield return "-";
        }
        else
        {
            yield return "o";

            for (var i = 0; i < vSpaceDimensions - 2; i++)
                yield return (i + 1).ToString();

            yield return @"\infty";
        }
    }

    /// <summary>
    /// Yields the plain-text labels for a conformal space, in the same order as the LaTeX labels. The label for e∞ is the infinity symbol.
    /// </summary>
    /// <param name="vSpaceDimensions">The total number of basis vectors, n + 2.</param>
    /// <param name="orthogonalBasis">True for the diagonal basis; false for the null basis.</param>
    /// <returns>The labels, in basis order.</returns>
    private static IEnumerable<string> GetCGaTextVectorSubscripts(int vSpaceDimensions, bool orthogonalBasis = false)
    {
        if (orthogonalBasis)
        {
            for (var i = 0; i < vSpaceDimensions - 2; i++)
                yield return (i + 1).ToString();

            yield return "+";
            yield return "-";
        }
        else
        {
            yield return "o";

            for (var i = 0; i < vSpaceDimensions - 2; i++)
                yield return (i + 1).ToString();

            yield return "∞";
        }
    }

    /// <summary>
    /// Cache of Euclidean specifications, keyed by the number of basis vectors. The concurrent dictionary lets the factories be called from several threads.
    /// </summary>
    private static readonly ConcurrentDictionary<int, QuadraticSpaceBasisSpecs> VGaCache =
        new ConcurrentDictionary<int, QuadraticSpaceBasisSpecs>();

    /// <summary>
    /// Cache of null-basis conformal specifications, keyed by the total number of basis vectors.
    /// </summary>
    private static readonly ConcurrentDictionary<int, QuadraticSpaceBasisSpecs> CGaCache =
        new ConcurrentDictionary<int, QuadraticSpaceBasisSpecs>();

    /// <summary>
    /// Cache of diagonal-basis conformal specifications, keyed by the total number of basis vectors.
    /// </summary>
    private static readonly ConcurrentDictionary<int, QuadraticSpaceBasisSpecs> CGaOrthoCache =
        new ConcurrentDictionary<int, QuadraticSpaceBasisSpecs>();

    /// <summary>
    /// Returns the cached specification of a Euclidean space with the given number of basis vectors. The base space and the Euclidean space are both Euclidean of that dimension, the basis map is the identity, and the labels are 1 to n.
    /// Throws ArgumentOutOfRangeException when vSpaceDimensions is less than 2.
    /// </summary>
    /// <param name="vSpaceDimensions">The number of basis vectors, at least 2.</param>
    /// <returns>The cached specification.</returns>
    public static QuadraticSpaceBasisSpecs CreateVGa(int vSpaceDimensions)
    {
        if (vSpaceDimensions < 2)
            throw new ArgumentOutOfRangeException(nameof(vSpaceDimensions));

        return VGaCache.GetOrAdd(vSpaceDimensions, static dimensions =>
        {
            // Labels 1 to n, shared by the LaTeX and plain-text lists
            var vectorSubscripts =
                dimensions
                    .GetRange(i => (i + 1).ToString())
                    .ToImmutableArray();

            return new QuadraticSpaceBasisSpecs(
                CanonicalQuadraticSpace.Euclidean(dimensions),
                EuclideanQuadraticSpace.Euclidean(dimensions),
                vectorSubscripts,
                vectorSubscripts
            );
        });
    }

    /// <summary>
    /// Returns the cached specification of a conformal space in the null basis (e₀, e₁…eₙ, e∞). The base space is Minkowski of the given total dimension, with signature (n + 1, 1, 0), and the Euclidean part has n = total − 2 dimensions. The basis map converts diagonal coordinates to null coordinates.
    /// Throws ArgumentOutOfRangeException when vSpaceDimensions is less than 4.
    /// </summary>
    /// <param name="vSpaceDimensions">The total number of basis vectors, at least 4.</param>
    /// <returns>The cached specification.</returns>
    public static QuadraticSpaceBasisSpecs CreateCGa(int vSpaceDimensions)
    {
        if (vSpaceDimensions < 4)
            throw new ArgumentOutOfRangeException(nameof(vSpaceDimensions));

        return CGaCache.GetOrAdd(vSpaceDimensions, static dimensions =>
        {
            // Basis change between the diagonal and null bases, built from the number of Euclidean dimensions
            var (basisMap, basisMapInverse) =
                GetCgaBasisTransformMatrices(dimensions - 2);

            return new QuadraticSpaceBasisSpecs(
                CanonicalQuadraticSpace.Minkowski(dimensions),
                EuclideanQuadraticSpace.Euclidean(dimensions - 2),
                GetCGaLaTeXVectorSubscripts(dimensions).ToImmutableArray(),
                GetCGaTextVectorSubscripts(dimensions).ToImmutableArray(),
                basisMap,
                basisMapInverse
            );
        });
    }

    /// <summary>
    /// Returns the cached specification of a conformal space in the diagonal basis (e₁…eₙ, e₊, e₋), where e₊ squares to +1 and e₋ squares to −1. The base space is Minkowski of the given total dimension, and no basis change is needed, so the basis map is the identity.
    /// Throws ArgumentOutOfRangeException when vSpaceDimensions is less than 4.
    /// </summary>
    /// <param name="vSpaceDimensions">The total number of basis vectors, at least 4.</param>
    /// <returns>The cached specification.</returns>
    public static QuadraticSpaceBasisSpecs CreateCGaOrthogonal(int vSpaceDimensions)
    {
        if (vSpaceDimensions < 4)
            throw new ArgumentOutOfRangeException(nameof(vSpaceDimensions));

        return CGaOrthoCache.GetOrAdd(vSpaceDimensions, static dimensions =>
            // Diagonal basis is the display basis, so the four-argument constructor sets the identity map
            new QuadraticSpaceBasisSpecs(
                CanonicalQuadraticSpace.Minkowski(dimensions),
                EuclideanQuadraticSpace.Euclidean(dimensions - 2),
                GetCGaLaTeXVectorSubscripts(dimensions, true).ToImmutableArray(),
                GetCGaTextVectorSubscripts(dimensions, true).ToImmutableArray()
            )
        );
    }

    /// <summary>
    /// Creates a specification whose display basis is the base basis. The basis map is the identity matrix of the base dimension, and its inverse is the same matrix.
    /// </summary>
    /// <param name="processor">The base canonical space that stores the metric.</param>
    /// <param name="euclideanProcessor">The Euclidean space of the vector part.</param>
    /// <param name="laTeXVectorSubscripts">The basis-vector labels for LaTeX output.</param>
    /// <param name="textVectorSubscripts">The basis-vector labels for plain-text output.</param>
    private QuadraticSpaceBasisSpecs(CanonicalQuadraticSpace processor, EuclideanQuadraticSpace euclideanProcessor, IReadOnlyList<string> laTeXVectorSubscripts, IReadOnlyList<string> textVectorSubscripts)
    {
        // Store the spaces and labels, then set the identity basis map
        BaseSpaceBase = processor;
        EuclideanSpaceBase = euclideanProcessor;
        LaTeXVectorSubscripts = laTeXVectorSubscripts;
        TextVectorSubscripts = textVectorSubscripts;
        BasisMap = RealMatrix.Build.SparseIdentity(processor.Dimensions);
        BasisMapInverse = BasisMap;
    }

    /// <summary>
    /// Formats a multivector given in base-space coordinates as LaTeX text in the display basis. The result is a sum of signed terms, each a coefficient followed by a bold e with a subscript of vector labels. Powers of ten use a multiplication sign and an exponent. Terms are ordered by grade, then by blade, and the leading sign is removed.
    /// </summary>
    /// <param name="mv">A multivector in the base space.</param>
    /// <returns>The LaTeX text, or the text 0 when the multivector is zero.</returns>
    public string ToLaTeX(CanonicalSubspace mv)
    {
        // A zero multivector has no terms
        if (mv.IsZero())
            return "0";

        // Convert to display coordinates and collect the nonzero coefficients per blade
        var terms =
            mv.MapUsing(BasisMap).GetGaBasisScalarDictionary();

        if (terms.Count == 0)
            return "0";

        // Order by grade, then by blade, and format each term
        var latexText =
            terms.OrderBy(p => p.Key.Grade())
                .ThenBy(p => p.Key)
                .Select(p => TermToLaTeX(p.Key, p.Value))
                .ConcatenateText();

        return StripLeadingSign(latexText);
    }

    /// <summary>
    /// Formats a multivector given in base-space coordinates as plain text in the display basis. The result is a sum of signed terms, each a coefficient followed by the blade's labels inside angle brackets. Powers of ten use a star and a caret. Terms are ordered by grade, then by blade, and the leading sign is removed.
    /// </summary>
    /// <param name="mv">A multivector in the base space.</param>
    /// <returns>The plain-text form, or the text 0 when the multivector is zero.</returns>
    public string ToText(CanonicalSubspace mv)
    {
        // A zero multivector has no terms
        if (mv.IsZero())
            return "0";

        // Convert to display coordinates and collect the nonzero coefficients per blade
        var terms =
            mv.MapUsing(BasisMap).GetGaBasisScalarDictionary();

        if (terms.Count == 0)
            return "0";

        // Order by grade, then by blade, and format each term
        var text =
            terms.OrderBy(p => p.Key.Grade())
                .ThenBy(p => p.Key)
                .Select(p => TermToText(p.Key, p.Value))
                .ConcatenateText();

        return StripLeadingSign(text);
    }

    /// <summary>
    /// Removes the sign prefix from the start of a concatenated sum of terms. A leading plus is dropped, and a leading minus stays in front of the number. Surrounding spaces are trimmed. Text shorter than two characters is only trimmed.
    /// </summary>
    /// <param name="text">The concatenated term text, in which every term starts with a space and a sign.</param>
    /// <returns>The expression with its leading sign resolved.</returns>
    private static string StripLeadingSign(string text)
    {
        if (text.Length < 2)
            return text.Trim();

        // Drop the leading space and sign character, keeping the rest of the first term
        var body = text.Length > 2 ? text[2..] : string.Empty;
        return (text[1] == '+' ? body : "-" + body).Trim();
    }
}
