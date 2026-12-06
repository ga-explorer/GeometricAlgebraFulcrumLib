using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Bounding.Float64;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.SpacePartitions.Voronoi
{
    /// <summary>
    /// Represents a Hollow Sphere (Circle in 2D) acting as a face in the Delaunay dual graph.
    /// Implements IFloat64BoundedShape2D to allow highly optimized O(log n) spatial queries 
    /// via the Dynamic KD-Tree.
    /// </summary>
    public class CgaVoronoiCircle2D(
        LinFloat64Vector2D p1,
        LinFloat64Vector2D p2,
        LinFloat64Vector2D p3,
        CanonicalSubspace opnsBlade)
        :
            IFloat64BoundedShape2D
    {
        private readonly Float64BoundingBox2D _boundingBox = ComputeCircumcircleBoundingBox(p1, p2, p3);
        
        public LinFloat64Vector2D P1 { get; } = p1;

        public LinFloat64Vector2D P2 { get; } = p2;

        public LinFloat64Vector2D P3 { get; } = p3;

        /// <summary>
        /// The Outer Product Null Space (OPNS) Blade: P1 ^ P2 ^ P3
        /// </summary>
        public CanonicalSubspace OpnsBlade { get; } = opnsBlade;

        public bool IntersectionTestsEnabled 
            => true;


        // Pre-compute the Axis-Aligned Bounding Box (AABB) using the Euclidean circumcircle.
        // This is required for the KD-Tree broad-phase spatial partition.


        public bool IsValid()
        {
            return !_boundingBox.IsEmpty;
        }

        private static Float64BoundingBox2D ComputeCircumcircleBoundingBox(LinFloat64Vector2D a, LinFloat64Vector2D b, LinFloat64Vector2D c)
        {
            var d = 2 * (a.X * (b.Y - c.Y) + b.X * (c.Y - a.Y) + c.X * (a.Y - b.Y));

            // Fallback for nearly collinear points
            if (Math.Abs(d) < 1e-12)
                return Float64BoundingBox2D.Containing(a);

            var aSq = a.X * a.X + a.Y * a.Y;
            var bSq = b.X * b.X + b.Y * b.Y;
            var cSq = c.X * c.X + c.Y * c.Y;

            var ux = (aSq * (b.Y - c.Y) + bSq * (c.Y - a.Y) + cSq * (a.Y - b.Y)) / d;
            var uy = (aSq * (c.X - b.X) + bSq * (a.X - c.X) + cSq * (b.X - a.X)) / d;

            var center = LinFloat64Vector2D.Create(ux, uy);
            var radius = (center - a).L2Norm();

            return Float64BoundingBox2D.Containing(
                ux - radius, uy - radius,
                ux + radius, uy + radius
            );
        }


        public Float64BoundingBox2D GetBoundingBox()
        {
            return _boundingBox;
        }

        public Float64BoundingBoxComposer2D GetBoundingBoxComposer()
        {
            return _boundingBox.GetBoundingBoxComposer();
        }
    }
}