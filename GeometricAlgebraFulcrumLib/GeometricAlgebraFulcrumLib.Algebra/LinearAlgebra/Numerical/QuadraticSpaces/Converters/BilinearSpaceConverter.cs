using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Converters;

using RealMatrix = Matrix<double>;
using RealVector = Vector<double>;

/// <summary>
/// A universal converter that maps geometric objects between any two Bilinear Spaces
/// using a general invertible linear transformation.
/// </summary>
public class BilinearSpaceConverter
{
    public SylvesterQuadraticSpace SourceSpaceBase { get; }

    public SylvesterQuadraticSpace TargetSpaceBase { get; }

    /// <summary>
    /// The forward transformation matrix A mapping Source -> Target.
    /// </summary>
    public RealMatrix ForwardMap { get; }

    /// <summary>
    /// The reverse transformation matrix A^-1 mapping Target -> Source.
    /// </summary>
    public RealMatrix ReverseMap { get; }

    /// <summary>
    /// Indicates if the transformation preserves the metric properties (distances and angles).
    /// True if M_source == A^T * M_target * A.
    /// </summary>
    public bool IsIsometry { get; }

    /// <summary>
    /// Initializes a new instance of the general Bilinear Space Converter.
    /// </summary>
    /// <param name="source">The source metric space.</param>
    /// <param name="target">The target metric space.</param>
    /// <param name="forwardMap">The invertible N x N transformation matrix.</param>
    public BilinearSpaceConverter(SylvesterQuadraticSpace source, SylvesterQuadraticSpace target, RealMatrix forwardMap)
    {
        if (source.Dimensions != forwardMap.ColumnCount || target.Dimensions != forwardMap.RowCount)
            throw new ArgumentException("Map dimensions must match the source and target space dimensions.");

        SourceSpaceBase = source;
        TargetSpaceBase = target;
        ForwardMap = forwardMap;

        // 1. Compute the Reverse Map safely
        if (forwardMap.IsNumericallyDegenerate(source.Tolerances.Rank))
            throw new ArgumentException("The forward map must be strictly invertible.", nameof(forwardMap));

        ReverseMap = forwardMap.Inverse();

        // 2. Validate the Isometry Condition: M_1 = A^T * M_2 * A
        var m1 = SourceSpaceBase.GetMetricMatrix();
        var m2 = TargetSpaceBase.GetMetricMatrix();

        var pulledBackM2 = ForwardMap.TransposeThisAndMultiply(m2) * ForwardMap;
        var diff = pulledBackM2 - m1;

        IsIsometry = diff.FrobeniusNorm() < source.Tolerances.Geometric * Math.Sqrt(source.Dimensions);
    }

    // -------------------------------------------------------------------------
    // Vector Transformations (v_target = A * v_source)
    // -------------------------------------------------------------------------

    public RealVector ToTarget(RealVector sourceVector)
        => ForwardMap * sourceVector;

    public RealVector ToSource(RealVector targetVector)
        => ReverseMap * targetVector;

    // -------------------------------------------------------------------------
    // Subspace / Subspace Transformations (B_target = A * B_source)
    // -------------------------------------------------------------------------

    public SylvesterSubspace ToTarget(SylvesterSubspace sourceSubspaceBase)
    {
        var targetBasis = ForwardMap * sourceSubspaceBase.BasisMatrix;

        // If it's an isometry, the geometric weight is perfectly preserved.
        // If it's a deformation, the volume changes, but we pass the original weight 
        // and let the TargetSpace.CreateSubspace compute the new metric Gram determinant.
        return TargetSpaceBase.Subspace(
            targetBasis,
            sourceSubspaceBase.Weight,
            assumeOrthonormal: false // The map likely destroyed Euclidean orthonormality
        );
    }

    public SylvesterSubspace ToSource(SylvesterSubspace targetSubspaceBase)
    {
        var sourceBasis = ReverseMap * targetSubspaceBase.BasisMatrix;

        return SourceSpaceBase.Subspace(
            sourceBasis,
            targetSubspaceBase.Weight,
            assumeOrthonormal: false
        );
    }

    // -------------------------------------------------------------------------
    // Linear Map / Transformation Conjugation (S_target = A * S_source * A^-1)
    // -------------------------------------------------------------------------

    /// <summary>
    /// Maps a raw linear transformation matrix from the Source space to the Target space.
    /// </summary>
    public RealMatrix MapTransformationToTarget(RealMatrix sourceTransformation)
    {
        // Conjugation: S_2 = A * S_1 * A^-1
        return ForwardMap * sourceTransformation * ReverseMap;
    }

    /// <summary>
    /// Maps a raw linear transformation matrix from the Target space to the Source space.
    /// </summary>
    public RealMatrix MapTransformationToSource(RealMatrix targetTransformation)
    {
        // Conjugation: S_1 = A^-1 * S_2 * A
        return ReverseMap * targetTransformation * ForwardMap;
    }

    // -------------------------------------------------------------------------
    // Similarity Map / Rotor Integrations
    // -------------------------------------------------------------------------

    /// <summary>
    /// Converts a SymmetricSimilarityMap to the target space by mapping its 
    /// underlying transformation matrix and performing a Cartan-Dieudonne 
    /// decomposition in the target metric.
    /// </summary>
    public SylvesterSimilitude ToTargetSymmetricSimilarity(SylvesterSimilitude sourceMap)
    {
        var targetMatrix = MapTransformationToTarget(sourceMap.GetSimilarityMatrix());

        // The FromSimilarityMatrix method robustly re-extracts the reflection sequence 
        // and scaling factor relative to the new Target metric.
        return TargetSpaceBase.SimilitudeFromSimilarityMatrix(targetMatrix);
    }
}