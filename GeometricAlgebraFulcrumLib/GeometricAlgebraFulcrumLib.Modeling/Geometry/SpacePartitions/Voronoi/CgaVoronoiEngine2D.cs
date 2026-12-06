using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra.Double;

// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.SpacePartitions.Voronoi
{
    /// <summary>
    /// Implementation of paper:
    /// Constructing Voronoi Diagrams from Hollow Spheres Using Conformal Geometric Algebra
    /// </summary>
    public class CgaVoronoiEngine2D
    {
        public CanonicalQuadraticSpace SpaceBase { get; }

        private readonly List<LinFloat64Vector2D> _superVertices = [];
        private readonly DenseVector _eInf;
        private readonly DenseVector _e0;

        // O(log n) Spatial Partitioning Tree for the hollow spheres
        private Float64DynamicKdTree2D _kdTree;

        public IEnumerable<CgaVoronoiCircle2D> ActiveCircles 
            => _kdTree.Objects.Cast<CgaVoronoiCircle2D>();


        public CgaVoronoiEngine2D()
        {
            // 4D Conformal Space for 2D Euclidean Geometry: {e1, e2, e+, e-}
            SpaceBase = CanonicalQuadraticSpace.Canonical([1.0, 1.0, 1.0, -1.0]);

            var ep = SpaceBase.BasisVector(2);
            var em = SpaceBase.BasisVector(3);

            _eInf = (em + ep).ToDense();
            _e0 = (0.5 * (em - ep)).ToDense();

            // Initialize the KD-Tree with an empty collection. 
            // The tree will expand dynamically as hollow spheres are added.
            _kdTree = new Float64DynamicKdTree2D([], dimensions: 2);
        }


        /// <summary>
        /// Initializes the diagram with a super-triangle that encompasses all points
        /// to be inserted. The vertices of this triangle are treated as boundaries to infinity.
        /// </summary>
        public void InitializeBoundingTriangle(LinFloat64Vector2D p1, LinFloat64Vector2D p2, LinFloat64Vector2D p3)
        {
            _superVertices.Clear();
            _superVertices.Add(p1);
            _superVertices.Add(p2);
            _superVertices.Add(p3);

            _kdTree = new Float64DynamicKdTree2D([], 2);
            var initialCircle = CreateCircle(p1, p2, p3);
            _kdTree.Insert(initialCircle);
        }
        
        /// <summary>
        /// Efficiently computes a bounding "super-triangle" that encompasses all input points
        /// and initializes the Voronoi engine with it.
        /// </summary>
        /// <param name="points">The collection of 2D points to be triangulated.</param>
        public void InitializeBoundingTriangle(IEnumerable<LinFloat64Vector2D> points)
        {
            var pointList = points as IReadOnlyList<LinFloat64Vector2D> ?? points.ToList();

            if (pointList.Count == 0)
                throw new ArgumentException("Cannot initialize bounding triangle from an empty point set.", nameof(points));

            var minX = double.MaxValue;
            var minY = double.MaxValue;
            var maxX = double.MinValue;
            var maxY = double.MinValue;

            // 1. O(N) pass to find the exact bounding box of the input points
            foreach (var p in pointList)
            {
                if (p.X < minX) minX = p.X;
                if (p.X > maxX) maxX = p.X;
                if (p.Y < minY) minY = p.Y;
                if (p.Y > maxY) maxY = p.Y;
            }

            // 2. Calculate the center and the maximum span of the bounding box
            var dx = maxX - minX;
            var dy = maxY - minY;
            var deltaMax = Math.Max(dx, dy);

            // Fallback safeguard in case all points are exactly the same
            if (deltaMax < 1e-12) deltaMax = 1.0;

            var midX = (minX + maxX) / 2.0;
            var midY = (minY + maxY) / 2.0;

            // 3. Construct a safe super-triangle
            // We multiply deltaMax by a very large constant to push the super-triangle vertices 
            // effectively to "infinity". This guarantees they strictly bound all Delaunay circumcircles 
            // without corrupting the internal Voronoi geometry.
            var k = deltaMax * 100.0;

            var p1 = LinFloat64Vector2D.Create(midX, midY + 3.0 * k);
            var p2 = LinFloat64Vector2D.Create(midX - 3.0 * k, midY - 3.0 * k);
            var p3 = LinFloat64Vector2D.Create(midX + 3.0 * k, midY - 3.0 * k);

            // 4. Delegate to the existing initialization method
            InitializeBoundingTriangle(p1, p2, p3);
        }

        /// <summary>
        /// Encodes a 2D Euclidean point into a 1-blade Conformal Point (Null Vector).
        /// P = x + 0.5 * x^2 * e_inf + e_0
        /// </summary>
        private CanonicalSubspace EncodePoint(LinFloat64Vector2D point)
        {
            var xVec = point.X * SpaceBase.BasisVector(0) + point.Y * SpaceBase.BasisVector(1);
            var xSq = point.X * point.X + point.Y * point.Y;
            var pVector = xVec + 0.5 * xSq * _eInf + _e0;

            return SpaceBase.Vector(pVector);
        }

        private CgaVoronoiCircle2D CreateCircle(LinFloat64Vector2D p1, LinFloat64Vector2D p2, LinFloat64Vector2D p3)
        {
            var cp1 = EncodePoint(p1);
            var cp2 = EncodePoint(p2);
            var cp3 = EncodePoint(p3);

            // Direct Sum constructs the OPNS 3-blade representing the circle passing through the points
            var opnsBlade = cp1.DirectSum(cp2).DirectSum(cp3);
            return new CgaVoronoiCircle2D(p1, p2, p3, opnsBlade);
        }

        /// <summary>
        /// The elegant CGA intersection check. 
        /// Determines if a point lies strictly inside a hollow sphere.
        /// </summary>
        private bool IsPointInsideCircle(CanonicalSubspace cgaPoint, CgaVoronoiCircle2D circle)
        {
            // Convert OPNS Circle (3-blade) to IPNS Sphere (1-blade vector) via Hodge Dual
            var ipnsSphere = circle.OpnsBlade.GaDual();

            var pVec = cgaPoint.ToVector();
            var sVec = ipnsSphere.ToVector();

            // In Conformal space, P . S > 0 means the point lies inside the sphere.
            var dotProduct = SpaceBase.InnerProduct(pVec, sVec);

            return dotProduct > SpaceBase.Tolerances.Geometric;
        }

        /// <summary>
        /// The incremental Bowyer-Watson point insertion augmented by KD-Tree + CGA.
        /// Complexity: O(log n) for broad-phase, locally O(1) for triangulation updates.
        /// </summary>
        public void InsertPoint(LinFloat64Vector2D q)
        {
            var cgaQ = EncodePoint(q);

            // 1. Broad Phase (KD-Tree): Find all circles whose Bounding Boxes enclose Q
            var candidateIndices = new List<int>();
            _kdTree.QueryPoint(q, candidateIndices);

            var affectedIndices = new List<int>();
            var polygonEdges = new Dictionary<Edge, int>();

            // 2. Narrow Phase (CGA): Check Exact Inclusion
            foreach (var idx in candidateIndices)
            {
                var circle = (CgaVoronoiCircle2D)_kdTree.Objects[idx];

                if (IsPointInsideCircle(cgaQ, circle))
                {
                    affectedIndices.Add(idx);

                    // Extract the edges of the affected circle to find the boundary hole
                    AddEdge(polygonEdges, circle.P1, circle.P2);
                    AddEdge(polygonEdges, circle.P2, circle.P3);
                    AddEdge(polygonEdges, circle.P3, circle.P1);
                }
            }

            if (affectedIndices.Count == 0) return;

            // 3. Delete the circles that violated the empty-sphere property.
            // (The Dynamic KD-Tree handles lazy deletion seamlessly without shifting active indices)
            foreach (var idx in affectedIndices)
            {
                _kdTree.Remove(idx);
            }

            // 4. Construct new hollow spheres to patch the "hole"
            // The boundary of the hole consists of edges that only belonged to exactly ONE deleted circle.
            foreach (var edgePair in polygonEdges)
            {
                if (edgePair.Value == 1) // Boundary edge!
                {
                    var edge = edgePair.Key;
                    var newCircle = CreateCircle(edge.A, edge.B, q);
                    _kdTree.Insert(newCircle);
                }
            }
        }
        
        ///// <summary>
        ///// Removes all triangles (circles) that share at least one vertex with 
        ///// the initial bounding super-triangle.
        ///// </summary>
        //public void RemoveSuperTriangleVertices(LinFloat64Vector2D p1, LinFloat64Vector2D p2, LinFloat64Vector2D p3)
        //{
        //    // Collect vertices of the super triangle into a set for fast lookup
        //    var superVertices = new HashSet<LinFloat64Vector2D> { p1, p2, p3 };

        //    // Find all active circles that share any vertex with the super-triangle
        //    var circlesToRemove = _kdTree.Objects
        //        .Cast<CgaVoronoiCircle2D>()
        //        .Where(circle =>
        //            superVertices.Contains(circle.P1) ||
        //            superVertices.Contains(circle.P2) ||
        //            superVertices.Contains(circle.P3))
        //        .ToList();

        //    // Remove them from the dynamic KD-Tree
        //    foreach (var circle in circlesToRemove)
        //    {
        //        _kdTree.Remove(circle);
        //    }
        //}

        public void FinalizeTriangulation()
        {
            if (_superVertices.Count == 0) return;

            var toRemove = 
                _kdTree.Objects
                    .Cast<CgaVoronoiCircle2D>()
                    .Where(c => _superVertices.Any(sv => sv.Equals(c.P1) || sv.Equals(c.P2) || sv.Equals(c.P3)))
                    .ToList();

            foreach (var c in toRemove) 
                _kdTree.Remove(c);

            _superVertices.Clear();
        }

        private static void AddEdge(Dictionary<Edge, int> edges, LinFloat64Vector2D a, LinFloat64Vector2D b)
        {
            var edge = new Edge(a, b);
            if (edges.TryGetValue(edge, out var count))
                edges[edge] = count + 1;
            else
                edges[edge] = 1;
        }

        /// <summary>
        /// Undirected edge to cleanly identify shared triangles for Bowyer-Watson logic.
        /// </summary>
        private readonly struct Edge : IEquatable<Edge>
        {
            public readonly LinFloat64Vector2D A;
            public readonly LinFloat64Vector2D B;

            public Edge(LinFloat64Vector2D a, LinFloat64Vector2D b)
            {
                // Enforce an absolute deterministic order for hashing
                if (a.X < b.X || (a.X == b.X && a.Y < b.Y))
                {
                    A = a;
                    B = b;
                }
                else
                {
                    A = b;
                    B = a;
                }
            }

            public bool Equals(Edge other) =>
                A.X == other.A.X && A.Y == other.A.Y &&
                B.X == other.B.X && B.Y == other.B.Y;

            public override int GetHashCode() => HashCode.Combine(A.X, A.Y, B.X, B.Y);
        }
    }
}