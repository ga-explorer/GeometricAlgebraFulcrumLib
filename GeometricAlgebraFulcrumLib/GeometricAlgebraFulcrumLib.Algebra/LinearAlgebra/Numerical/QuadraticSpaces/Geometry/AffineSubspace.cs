using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry
{
    using RealMatrix = Matrix<double>;
    using RealVector = Vector<double>;

    /// <summary>
    /// Represents an Affine Subspace: A linear subspace shifted by an origin vector.
    /// Definition: A = { Origin + v | v in LinearSubspace }.
    /// 
    /// <para>
    /// Application Note:
    /// In Manifold engineering, this represents a Tangent Space at a specific point (the Origin).
    /// The 'LinearSubspace' member holds the tangent vectors (basis) and the local density (ScalingFactor).
    /// </para>
    /// </summary>
    public class AffineSubspace
    {
        #region Factory Methods

        /// <summary>
        /// Creates an Affine Subspace that best fits a cloud of points (Affine PCA).
        /// 1. Computes Centroid (Origin) block-wise.
        /// 2. Computes SVD of data centered at origin.
        /// </summary>
        public static AffineSubspace CreateFromPoints(EuclideanQuadraticSpace metric, IEnumerable<RealVector> points, int subspaceDimension)
        {
            // 1. Build matrix explicitly to bypass IEnumerable multiple-enumeration overhead
            var pointMatrix = DenseMatrix.Build.DenseOfColumnVectors(points);
            if (pointMatrix.ColumnCount == 0)
                throw new ArgumentException("Point set cannot be empty.");

            var dim = pointMatrix.RowCount;
            var numPoints = pointMatrix.ColumnCount;

            // 2. Compute Centroid vector-wise
            // RowSums() sums each row across all columns internally via highly optimized loops
            var centroid = pointMatrix.RowSums() / numPoints;

            // 3. Center the data in-place to avoid GC thrashing
            var centeredMatrix = pointMatrix.Clone();
            for (var i = 0; i < numPoints; i++)
            {
                centeredMatrix.SetColumn(i, centeredMatrix.Column(i) - centroid);
            }

            // 4. Create Linear Subspace (SVD/PCA) directly on centered matrix
            // EuclideanQuadraticSubspace.FromPoints handles SVD rank-extraction optimally
            var linearPart = EuclideanSubspace.FromPoints(
                metric,
                centeredMatrix.EnumerateColumns(),
                subspaceDimension
            );

            return new AffineSubspace(centroid, linearPart);
        }

        #endregion

        /// <summary>
        /// The anchor point of the subspace (Point on the manifold).
        /// </summary>
        public RealVector Origin { get; }

        /// <summary>
        /// The directional component (Tangent Space).
        /// Contains the Basis, Dimensions, and ScalingFactor.
        /// </summary>
        public EuclideanSubspace LinearSubspaceBase { get; }

        public EuclideanQuadraticSpace BaseSpaceBase
            => LinearSubspaceBase.BaseSpace;

        public int AmbientDimension 
            => Origin.Count;
        
        public int SubspaceDimension 
            => LinearSubspaceBase.SubspaceDimensions;

        public AffineSubspace(RealVector origin, EuclideanSubspace linearSubspaceBase)
        {
            if (origin.Count != linearSubspaceBase.SpaceDimensions)
                throw new ArgumentException("Origin dimension must match subspace ambient dimension.");

            Origin = origin;
            LinearSubspaceBase = linearSubspaceBase;
        }

        // ---------------------------------------------------------------------
        // Coordinate Conversions (Manifold <-> Tangent Space)
        // ---------------------------------------------------------------------

        /// <summary>
        /// Converts a point in Global (World) coordinates to Local Affine coordinates.
        /// Returns a k-dimensional vector relative to the Origin.
        /// </summary>
        public RealVector ToLocalCoordinates(RealVector worldPoint)
        {
            // Local = Q^T * (P - Origin)
            var relativeVector = worldPoint - Origin;

            return LinearSubspaceBase.ToLocalCoordinates(relativeVector);
        }

        /// <summary>
        /// Converts a Local k-dimensional vector back to Global (World) coordinates.
        /// Result = Origin + Q * localVector
        /// </summary>
        public RealVector ToGlobalCoordinates(RealVector localVector)
        {
            // Global = Origin + (Basis * local)
            return Origin + LinearSubspaceBase.ToWorldCoordinates(localVector);
        }

        // ---------------------------------------------------------------------
        // Projections & Containment
        // ---------------------------------------------------------------------

        /// <summary>
        /// Projects a world point onto this affine subspace.
        /// </summary>
        public RealVector Project(RealVector point)
        {
            // P_affine(v) = Origin + P_linear(v - Origin)
            var relative = point - Origin;
            var projectedRelative = LinearSubspaceBase.ProjectVector(relative);
            return Origin + projectedRelative;
        }

        /// <summary>
        /// Computes the Euclidean distance from a point to this affine subspace.
        /// </summary>
        public double DistanceTo(RealVector point)
        {
            var projection = Project(point);
            return (point - projection).L2Norm();
        }

        /// <summary>
        /// Checks if a point lies on this affine subspace within tolerance.
        /// </summary>
        public bool Contains(RealVector point)
        {
            return DistanceTo(point) < LinearSubspaceBase.Tolerances.Geometric;
        }

        // ---------------------------------------------------------------------
        // Affine Intersections & Relations
        // ---------------------------------------------------------------------

        /// <summary>
        /// Computes the intersection of this Affine Subspace with another.
        /// Returns null if they are parallel/skew (do not intersect).
        /// <para>
        /// Algorithm:
        /// 1. Find intersection of linear parts (Directions).
        /// 2. Solve linear system to find a common meeting point (New Origin).
        /// </para>
        /// </summary>
        public AffineSubspace? Intersection(AffineSubspace other)
        {
            var tol = LinearSubspaceBase.Tolerances.Geometric;
            var dimA = SubspaceDimension;
            var dimB = other.SubspaceDimension;
            var ambient = AmbientDimension;

            // Build system matrix [BasisA | -BasisB]
            var sysMatrix = new DenseMatrix(ambient, dimA + dimB);
            sysMatrix.SetSubMatrix(0, 0, LinearSubspaceBase.GetBasisMatrix());
            sysMatrix.SetSubMatrix(0, dimA, other.LinearSubspaceBase.GetBasisMatrix().Multiply(-1.0));

            var rhs = other.Origin - Origin;

            // PRODUCTION FIX: Safe Least Squares via SVD Pseudo-Inverse
            // MathNet's standard Solve() throws or explodes on ill-conditioned/singular rectangular matrices.
            var svd = sysMatrix.Svd();

            // Create pseudo-inverse manually to inject our strict rank tolerance
            var sInv = new DenseMatrix(sysMatrix.ColumnCount, sysMatrix.RowCount);
            var rankTol = tol * svd.S[0];
            for (var i = 0; i < svd.S.Count; i++)
            {
                if (svd.S[i] > rankTol)
                    sInv[i, i] = 1.0 / svd.S[i];
            }

            var pseudoInverse = svd.VT.TransposeThisAndMultiply(sInv).Multiply(svd.U.Transpose());
            var solution = pseudoInverse * rhs;

            // Reconstruct the closest point on A
            var cA = solution.SubVector(0, dimA);
            var x1 = ToGlobalCoordinates(cA);

            // Verify it's a true intersection
            if (other.DistanceTo(x1) > tol)
            {
                return null;
            }

            var linearIntersection = LinearSubspaceBase.Intersection(other.LinearSubspaceBase);

            return new AffineSubspace(x1, linearIntersection);
        }

        //public AffineSubspace? Intersection(AffineSubspace other)
        //{
        //    var tol = LinearSubspace.Tolerances.Geometric;

        //    // 1. Solve for closest points between the two subspaces
        //    // We want to find x1 in A and x2 in B such that ||x1 - x2|| is minimized.
        //    // If min_dist approx 0, they intersect.
        //    // Equation: OriginA + BasisA * cA = OriginB + BasisB * cB + error
        //    // [BasisA, -BasisB] * [cA; cB]^T = OriginB - OriginA

        //    var dimA = SubspaceDimension;
        //    var dimB = other.SubspaceDimension;
        //    var ambient = AmbientDimension;

        //    // Build system matrix [BasisA | -BasisB]
        //    var sysMatrix = new DenseMatrix(ambient, dimA + dimB);
        //    sysMatrix.SetSubMatrix(0, 0, LinearSubspace.GetBasisMatrix());
        //    sysMatrix.SetSubMatrix(0, dimA, other.LinearSubspace.GetBasisMatrix().Multiply(-1.0));

        //    var rhs = other.Origin - Origin;

        //    // Solve using SVD (Pseudo-Inverse) to handle rank deficiency
        //    var solution = sysMatrix.Solve(rhs); // MathNet chooses robust solver for rectangular

        //    // Reconstruct the closest points
        //    var cA = solution.SubVector(0, dimA);
        //    var x1 = ToGlobalCoordinates(cA);

        //    // Check if it's a true intersection (residue is zero)
        //    // Note: We check the distance of x1 to the other subspace
        //    if (other.DistanceTo(x1) > tol)
        //    {
        //        // Subspaces are skew or parallel; no affine intersection.
        //        return null; 
        //    }

        //    // 2. The Linear part of the intersection is the intersection of the linear subspaces
        //    var linearIntersection = LinearSubspace.Intersection(other.LinearSubspace);

        //    if (linearIntersection.SubspaceDimensions == 0 && linearIntersection.Weight == 0)
        //    {
        //        // Point intersection
        //        // We create a 0-dimensional subspace centered at x1
        //        return new AffineSubspace(x1, linearIntersection);
        //    }

        //    // Line/Plane intersection
        //    return new AffineSubspace(x1, linearIntersection);
        //}

        /// <summary>
        /// Calculates the minimum distance (Gap) between two affine subspaces.
        /// For intersecting subspaces, this is 0.0.
        /// For parallel planes, this is the separation distance.
        /// For skew lines, this is the length of the mutual perpendicular.
        /// </summary>
        public double DistanceTo(AffineSubspace other)
        {
            // Distance is minimized along the direction orthogonal to both linear subspaces.
            // 1. Combine basis directions: Union(A, B)
            // 2. Project the difference vector (Origin2 - Origin1) onto the Complement of the Union.
            
            var diff = other.Origin - Origin;
            
            // Linear Union (Sum of spaces)
            var unionSubspace = 
                LinearSubspaceBase.Union(other.LinearSubspaceBase);
            
            // The distance is the magnitude of the component of 'diff' 
            // that CANNOT be explained by moving along A or B.
            var rejection = 
                unionSubspace.RejectVector(diff);
            
            return rejection.L2Norm();
        }

        // ---------------------------------------------------------------------
        // Transformations
        // ---------------------------------------------------------------------

        /// <summary>
        /// Translates the subspace by a vector.
        /// </summary>
        public AffineSubspace Translate(RealVector translation)
        {
            return new AffineSubspace(Origin + translation, LinearSubspaceBase);
        }

        /// <summary>
        /// Applies a rigid body transform (Rotation + Translation).
        /// </summary>
        public AffineSubspace Transform(RealMatrix rotation, RealVector translation)
        {
            var newOrigin = rotation * Origin + translation;
            var newLinear = LinearSubspaceBase.MapUsing(rotation); // MapUsing handles the basis rotation
            return new AffineSubspace(newOrigin, newLinear);
        }

        /// <summary>
        /// Returns the smallest Affine Subspace that contains both this subspace and another.
        /// (The Affine Hull of the union).
        /// </summary>
        public AffineSubspace Join(AffineSubspace other)
        {
            // The direction of the join is the union of the two linear directions,
            // PLUS the direction connecting their origins.
    
            var diff = other.Origin - Origin;
    
            // Gather all direction vectors: BasisA, BasisB, and (OriginB - OriginA)
            var allVectors = new List<RealVector>();
            allVectors.AddRange(LinearSubspaceBase.GetBasisVectors());
            allVectors.AddRange(other.LinearSubspaceBase.GetBasisVectors());
            allVectors.Add(diff);
    
            // Create new linear subspace from these vectors (SVD handles the redundancy automatically)
            var newLinear = EuclideanSubspace.FromVectors(BaseSpaceBase, allVectors);
    
            // Origin can be either (or the average), let's keep 'this' origin.
            return new AffineSubspace(Origin, newLinear);
        }

        /// <summary>
        /// Projects a point onto the subspace, but clamps the local coordinates to a hyper-rectangle.
        /// Useful for modeling finite patches (e.g., a rectangular sensor surface).
        /// </summary>
        public RealVector ProjectClamped(RealVector point, double[] minLocal, double[] maxLocal)
        {
            // 1. Get infinite projection
            var localCoords = ToLocalCoordinates(point); // Returns vector of size k
    
            // 2. Clamp coordinates
            for (var i = 0; i < localCoords.Count; i++)
            {
                if (localCoords[i] < minLocal[i]) localCoords[i] = minLocal[i];
                else if (localCoords[i] > maxLocal[i]) localCoords[i] = maxLocal[i];
            }
    
            // 3. Map back to global
            return ToGlobalCoordinates(localCoords);
        }

        /// <summary>
        /// Returns the Affine Subspace representing the orthogonal complement (the Normal Space).
        /// For a plane in 3D, this returns the Normal Line passing through the Origin.
        /// </summary>
        public AffineSubspace HodgeDual()
        {
            var rank = LinearSubspaceBase.SubspaceDimensions;
            if (rank >= AmbientDimension)
                throw new InvalidOperationException("Cannot compute dual of a full-rank space (it is empty).");

            // PRODUCTION FIX: Use the optimized $O(N^2 * k)$ in-place Householder reflection 
            // already implemented in EuclideanQuadraticSubspace instead of allocating a full SVD.
            var dualLinear = LinearSubspaceBase.GaDual();

            // The Origin remains the same (The normal space passes through the same anchor)
            return new AffineSubspace(Origin, dualLinear);
        }

        /// <summary>
        /// Checks if the linear direction of this affine space is parallel to another.
        /// </summary>
        public bool IsParallelTo(AffineSubspace other, double angleToleranceRadians = 1e-5)
        {
            // The max principal angle measures the largest deviation between the two spaces.
            // If it is near zero, one subspace is contained within or equals the other in terms of orientation.
            var maxAngle = LinearSubspaceBase.GetMaxPrincipalAngle(other.LinearSubspaceBase);
            return maxAngle < angleToleranceRadians;
        }

        /// <summary>
        /// Checks if this affine space is orthogonal to another (e.g., normal vector vs plane).
        /// </summary>
        public bool IsOrthogonalTo(AffineSubspace other, double angleToleranceRadians = 1e-5)
        {
            // Orthogonality means the projection of one basis onto the other is zero.
            // We can check if the smallest principal angle is near 90 degrees (Pi/2).
            var minAngle = LinearSubspaceBase.GetMinPrincipalAngle(other.LinearSubspaceBase);
            return Math.Abs(minAngle - (Math.PI / 2.0)) < angleToleranceRadians;
        }
    }
}