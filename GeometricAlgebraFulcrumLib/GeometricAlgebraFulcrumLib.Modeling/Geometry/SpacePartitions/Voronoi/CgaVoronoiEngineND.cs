using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.SpacePartitions.Voronoi
{
    /// <summary>
    /// Generalized implementation of paper:
    /// Constructing Voronoi Diagrams from Hollow Spheres Using Conformal Geometric Algebra
    /// </summary>
    public class CgaVoronoiEngineND
    {
        public int Dimensions { get; }

        public CanonicalQuadraticSpace SpaceBase { get; }

        private readonly DenseVector _eInf;
        private readonly DenseVector _e0;
        private Float64DynamicKdTree _kdTree;
        private readonly List<LinFloat64Vector> _superVertices = [];

        public IEnumerable<CgaVoronoiSphereND> ActiveSpheres 
            => _kdTree.Objects.Cast<CgaVoronoiSphereND>();


        public CgaVoronoiEngineND(int dimensions)
        {
            Dimensions = dimensions;

            // Conformal Space for n-D Euclidean requires an (n+2)-D space
            // Signature: n positive basis vectors, plus e+, e-
            var signature = new double[dimensions + 2];
            for (var i = 0; i < dimensions + 1; i++) signature[i] = 1.0;
            signature[dimensions + 1] = -1.0;

            SpaceBase = CanonicalQuadraticSpace.Canonical(signature);

            var ep = SpaceBase.BasisVector(dimensions);
            var em = SpaceBase.BasisVector(dimensions + 1);

            _eInf = (DenseVector)(em + ep);
            _e0 = (DenseVector)(0.5 * (em - ep));

            _kdTree = new Float64DynamicKdTree([], dimensions);
        }

        public void InitializeBoundingSimplex(LinFloat64Vector[] boundingPoints)
        {
            if (boundingPoints.Length != Dimensions + 1)
                throw new ArgumentException($"An {Dimensions}-D simplex requires {Dimensions + 1} points.");

            _superVertices.Clear();
            _superVertices.AddRange(boundingPoints);

            _kdTree = new Float64DynamicKdTree([], Dimensions);
            var initialSphere = CreateSphere(boundingPoints);
            _kdTree.Insert(initialSphere);
        }

        /// <summary>
        /// Efficiently computes an n-dimensional bounding "super-simplex" (n+1 points)
        /// that encompasses all input points and initializes the n-D Voronoi engine.
        /// </summary>
        /// <param name="points">The collection of n-dimensional points to be triangulated.</param>
        public void InitializeBoundingSimplex(IEnumerable<LinFloat64Vector> points)
        {
            var pointList = points as IReadOnlyList<LinFloat64Vector> ?? points.ToList();

            if (pointList.Count == 0)
                throw new ArgumentException("Cannot initialize bounding simplex from an empty point set.", nameof(points));

            // 1. Find the bounding box across all n dimensions
            var minCoords = new double[Dimensions];
            var maxCoords = new double[Dimensions];
            for (var i = 0; i < Dimensions; i++)
            {
                minCoords[i] = double.MaxValue;
                maxCoords[i] = double.MinValue;
            }

            foreach (var p in pointList)
            {
                for (var i = 0; i < Dimensions; i++)
                {
                    var val = p[i];
                    if (val < minCoords[i]) minCoords[i] = val;
                    if (val > maxCoords[i]) maxCoords[i] = val;
                }
            }

            // 2. Calculate center and maximum span (deltaMax)
            double deltaMax = 0;
            var center = new double[Dimensions];
            for (var i = 0; i < Dimensions; i++)
            {
                center[i] = (minCoords[i] + maxCoords[i]) / 2.0;
                var span = maxCoords[i] - minCoords[i];
                if (span > deltaMax) deltaMax = span;
            }

            if (deltaMax < 1e-12) deltaMax = 1.0;

            // 3. Construct a large bounding simplex
            // A robust way to create an n-simplex is to place vertices 
            // at a very large distance along each axis and one "top" vertex.
            // Scale k by a large factor to represent "mathematical infinity."
            var k = deltaMax * 100.0;
            var simplexPoints = new LinFloat64Vector[Dimensions + 1];

            // Create n vertices that extend far along each dimension
            for (var i = 0; i < Dimensions; i++)
            {
                var coords = (double[])center.Clone();
                coords[i] += 2.0 * Dimensions * k;
                simplexPoints[i] = LinFloat64Vector.Create(coords);
            }

            // Create the final (n+1)th vertex that balances the simplex in the opposite direction
            var lastCoords = new double[Dimensions];
            for (var i = 0; i < Dimensions; i++)
            {
                lastCoords[i] = center[i] - 2.0 * k;
            }
            simplexPoints[Dimensions] = LinFloat64Vector.Create(lastCoords);

            // 4. Initialize the engine
            InitializeBoundingSimplex(simplexPoints);
        }

        private CanonicalSubspace EncodePoint(LinFloat64Vector point)
        {
            var xVec = DenseVector.Build.Dense(SpaceBase.Dimensions);
            for (var i = 0; i < Dimensions; i++)
            {
                xVec[i] = point[i];
            }

            var xSq = point.L2NormSquared();
            var pVector = xVec + 0.5 * xSq * _eInf + _e0;

            return SpaceBase.Vector(pVector);
        }

        private CgaVoronoiSphereND CreateSphere(LinFloat64Vector[] points)
        {
            var opnsBlade = EncodePoint(points[0]);

            // Incrementally wedge (DirectSum) all points to construct the sphere
            for (var i = 1; i < points.Length; i++)
            {
                opnsBlade = opnsBlade.DirectSum(EncodePoint(points[i]));
            }

            return new CgaVoronoiSphereND(points, opnsBlade);
        }

        private bool IsPointInsideSphere(CanonicalSubspace cgaPoint, CgaVoronoiSphereND sphere)
        {
            var ipnsSphere = sphere.OpnsBlade.GaDual();

            var pVec = cgaPoint.ToVector();
            var sVec = ipnsSphere.ToVector();

            var dotProduct = SpaceBase.InnerProduct(pVec, sVec);
            return dotProduct > SpaceBase.Tolerances.Geometric;
        }

        public void InsertPoint(LinFloat64Vector q)
        {
            var cgaQ = EncodePoint(q);

            var candidateIndices = new List<int>();
            _kdTree.QueryPoint(q, candidateIndices);

            var affectedIndices = new List<int>();
            var facetCounts = new Dictionary<Facet, int>();

            // Narrow Phase
            foreach (var idx in candidateIndices)
            {
                var sphere = (CgaVoronoiSphereND)_kdTree.Objects[idx];

                if (IsPointInsideSphere(cgaQ, sphere))
                {
                    affectedIndices.Add(idx);

                    // Deconstruct the n-simplex into its (n-1)-simplex facets
                    foreach (var facet in GetFacets(sphere.Points))
                    {
                        if (facetCounts.TryGetValue(facet, out var count))
                            facetCounts[facet] = count + 1;
                        else
                            facetCounts[facet] = 1;
                    }
                }
            }

            if (affectedIndices.Count == 0) return;

            foreach (var idx in affectedIndices)
            {
                _kdTree.Remove(idx);
            }

            // Patch the n-dimensional hole
            foreach (var kvp in facetCounts)
            {
                if (kvp.Value == 1) // Boundary facet!
                {
                    var newPoints = new LinFloat64Vector[Dimensions + 1];
                    Array.Copy(kvp.Key.Vertices, newPoints, Dimensions);
                    newPoints[Dimensions] = q;

                    var newSphere = CreateSphere(newPoints);
                    _kdTree.Insert(newSphere);
                }
            }
        }
        
        ///// <summary>
        ///// Removes all n-simplices that share at least one vertex with 
        ///// the initial bounding super-simplex.
        ///// </summary>
        //public void RemoveSuperSimplexVertices(IEnumerable<LinFloat64Vector> superSimplexVertices)
        //{
        //    // Use a set with a custom comparer if your LinFloat64Vector doesn't implement 
        //    // structural equality, or rely on reference equality if points are reused.
        //    var superSet = new HashSet<LinFloat64Vector>(superSimplexVertices);

        //    // Identify simplices that are connected to "infinity"
        //    var simplicesToRemove = _kdTree.Objects
        //        .Cast<CgaVoronoiSphereND>()
        //        .Where(simplex => simplex.Points.Any(superSet.Contains))
        //        .ToList();

        //    // Clean up the spatial partition
        //    foreach (var simplex in simplicesToRemove)
        //    {
        //        _kdTree.Remove(simplex);
        //    }
        //}

        public void FinalizeTriangulation()
        {
            if (_superVertices.Count == 0) return;

            var toRemove =
                _kdTree.Objects
                    .Cast<CgaVoronoiSphereND>()
                    .Where(c => 
                        _superVertices.Any(sv => c.Points.Any(sv.Equals))
                    ).ToList();

            foreach (var c in toRemove)
                _kdTree.Remove(c);

            _superVertices.Clear();
        }

        /// <summary>
        /// Generates all (n-1)-dimensional facets for an n-dimensional simplex.
        /// Achieved by dropping one vertex at a time.
        /// </summary>
        private IEnumerable<Facet> GetFacets(LinFloat64Vector[] simplexPoints)
        {
            var numPoints = simplexPoints.Length;
            for (var skip = 0; skip < numPoints; skip++)
            {
                var facetPoints = new LinFloat64Vector[numPoints - 1];
                var idx = 0;
                for (var i = 0; i < numPoints; i++)
                {
                    if (i != skip) facetPoints[idx++] = simplexPoints[i];
                }
                yield return new Facet(facetPoints);
            }
        }

        /// <summary>
        /// An n-dimensional hyper-face. Sorts vertices lexicographically to ensure 
        /// structural equality regardless of vertex winding order.
        /// </summary>
        private readonly struct Facet : IEquatable<Facet>
        {
            public readonly LinFloat64Vector[] Vertices;
            private readonly int _hashCode;

            public Facet(LinFloat64Vector[] vertices)
            {
                // Sort vertices lexicographically for deterministic hashing
                Vertices = vertices.OrderBy(v => v, new LexicographicalComparer()).ToArray();

                // Precompute hash
                _hashCode = 17;
                foreach (var v in Vertices)
                {
                    for (var i = 0; i < v.VSpaceDimensions; i++)
                    {
                        _hashCode = HashCode.Combine(_hashCode, v[i]);
                    }
                }
            }

            public bool Equals(Facet other)
            {
                for (var i = 0; i < Vertices.Length; i++)
                {
                    for (var d = 0; d < Vertices[i].VSpaceDimensions; d++)
                    {
                        if (Math.Abs(Vertices[i][d] - other.Vertices[i][d]) > 1e-12)
                            return false;
                    }
                }
                return true;
            }

            public override int GetHashCode() => _hashCode;
        }

        private class LexicographicalComparer : IComparer<LinFloat64Vector>
        {
            public int Compare(LinFloat64Vector? x, LinFloat64Vector? y)
            {
                if (x == null || y == null) return 0;
                var dims = Math.Min(x.VSpaceDimensions, y.VSpaceDimensions);

                for (var i = 0; i < dims; i++)
                {
                    var cmp = x[i].CompareTo(y[i]);
                    if (cmp != 0) return cmp;
                }
                return 0;
            }
        }
    }
}