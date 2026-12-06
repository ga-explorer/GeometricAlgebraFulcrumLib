using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Bounding.Float64;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.SpacePartitions.Voronoi
{
    public class CgaVoronoiSphereND(LinFloat64Vector[] points, CanonicalSubspace opnsBlade)
        : IFloat64BoundedShape
    {
        private readonly Float64BoundingBox _boundingBox = ComputeCircumsphereBoundingBox(points);

        // An n-simplex has n+1 points defining its circumscribed hollow sphere
        public LinFloat64Vector[] Points { get; } = points;

        public CanonicalSubspace OpnsBlade { get; } = opnsBlade;

        public bool IntersectionTestsEnabled => true;

        // Compute generic n-dimensional AABB

        public bool IsValid()
        {
            return !_boundingBox.IsEmpty;
        }

        public Float64BoundingBox GetBoundingBox()
        {
            return _boundingBox;
        }

        public Float64BoundingBoxComposer GetBoundingBoxComposer()
        {
            return _boundingBox.GetBoundingBoxComposer();
        }

        /// <summary>
        /// Generalized n-dimensional circumcenter calculation using Linear Algebra.
        /// Solves the system: 2 * (v_k - v_0) • c = ||v_k||^2 - ||v_0||^2
        /// </summary>
        private static Float64BoundingBox ComputeCircumsphereBoundingBox(LinFloat64Vector[] pts)
        {
            var n = pts.Length - 1; // Dimensions
            var p0 = pts[0];

            var a = DenseMatrix.Build.Dense(n, n);
            var b = DenseVector.Build.Dense(n);

            var p0Sq = p0.L2NormSquared();

            for (var i = 0; i < n; i++)
            {
                var pk = pts[i + 1];
                for (var j = 0; j < n; j++)
                {
                    a[i, j] = 2.0 * (pk[j] - p0[j]);
                }
                b[i] = pk.L2NormSquared() - p0Sq;
            }

            // Solve Ac = b for the circumcenter coordinates
            Vector<double> centerCoords;
            try
            {
                centerCoords = a.Solve(b);
            }
            catch
            {
                // Degenerate/coplanar points fallback
                return Float64BoundingBox.Containing(pts);
            }

            // Compute radius
            double radiusSq = 0;
            for (var i = 0; i < n; i++)
            {
                var diff = centerCoords[i] - p0[i];
                radiusSq += diff * diff;
            }
            var radius = Math.Sqrt(radiusSq);

            // Create n-dimensional Bounding Box
            var minCoords = new double[n];
            var maxCoords = new double[n];
            for (var i = 0; i < n; i++)
            {
                minCoords[i] = centerCoords[i] - radius;
                maxCoords[i] = centerCoords[i] + radius;
            }

            return Float64BoundingBox.Containing(
                LinFloat64Vector.Create(minCoords),
                LinFloat64Vector.Create(maxCoords)
            );
        }
    }
}