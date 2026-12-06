using GeometricAlgebraFulcrumLib.Utilities.Structures.Graphs.Undirected;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;

namespace GeometricAlgebraFulcrumLib.Modeling.Utilities.Structures
{
    // =========================================================================================
    // §C. UNDIRECTEDADJACENCYGRAPHEUCLIDEAN2D
    //
    //  The undirected generic graph specialized to 2D point nodes (tolerance-based
    //  identity, default comparer) PLUS the geometry-aware layer absent from the
    //  directed sibling: obstacle-aware node snapping (TryGetNearestPoint) and the
    //  parameterless Euclidean finder factories - including the GetAStarPathFinder()
    //  consumed by the UAV pipeline. This is the type the VoronoiMazeSolver2D roadmap
    //  must be built as (reference §8: it is the only class providing the sample's full
    //  call surface).
    // =========================================================================================

    /// <summary>
    /// Undirected adjacency graph over 2D vector nodes with tolerance-based identity,
    /// Euclidean nearest-node queries, obstacle-aware node snapping, and Euclidean
    /// path-finder factories. Inherits all base behavior - including the base's
    /// RemoveEdgeAt stale-index defect and LeafNodes/LeafNodeIndices LINQ defect
    /// (companion reference).
    /// </summary>
    public class UndirectedAdjacencyGraphEuclidean2D :
        UndirectedAdjacencyGraph<LinFloat64Vector2D>
    {
        // -------------------------------------------------------------------------------------
        // §C1. SHARED DISTANCE FUNCTION
        // -------------------------------------------------------------------------------------

        /// <summary>
        /// The Euclidean distance |p1 - p2| - weight function, A* heuristic, and
        /// nearest-node metric (see the optimality analysis, reference §4).
        /// </summary>
        public static double DefaultDistanceFunction(LinFloat64Vector2D p1, LinFloat64Vector2D p2)
            => p1.GetDistanceToPoint(p2);

        
        // -------------------------------------------------------------------------------------
        // §C2. STATIC FACTORIES
        //
        //  Nine overloads: the six tuple/comparer combinations of the directed sibling,
        //  PLUS the undirected-only IPair overloads and the Float64LineSegment2D
        //  overload (a graph built directly from geometry - e.g. a Voronoi free-edge
        //  list - since line segments implement IPair<LinFloat64Vector2D>).
        // -------------------------------------------------------------------------------------

        /// <summary>Creates an empty graph with the default tolerance comparer.</summary>
        public static UndirectedAdjacencyGraphEuclidean2D Create()
        {
            return new UndirectedAdjacencyGraphEuclidean2D();
        }

        /// <summary>Creates an empty graph with the given tolerance comparer.</summary>
        public static UndirectedAdjacencyGraphEuclidean2D Create(LinFloat64Vector2D.ToleranceComparer comparer)
        {
            return new UndirectedAdjacencyGraphEuclidean2D(comparer);
        }
        
        /// <summary>Creates a graph from a tuple edge list (default comparer).</summary>
        public static UndirectedAdjacencyGraphEuclidean2D Create(IEnumerable<(LinFloat64Vector2D, LinFloat64Vector2D)> edgeList)
        {
            var graph = new UndirectedAdjacencyGraphEuclidean2D();

            graph.AddEdges(edgeList);

            return graph;
        }

        /// <summary>Creates a graph from a tuple edge list and a tolerance comparer.</summary>
        public static UndirectedAdjacencyGraphEuclidean2D Create(LinFloat64Vector2D.ToleranceComparer comparer, IEnumerable<(LinFloat64Vector2D, LinFloat64Vector2D)> edgeList)
        {
            var graph = new UndirectedAdjacencyGraphEuclidean2D(comparer);

            graph.AddEdges(edgeList);

            return graph;
        }
        
        /// <summary>Params-array variant (default comparer).</summary>
        public static UndirectedAdjacencyGraphEuclidean2D Create(params (LinFloat64Vector2D, LinFloat64Vector2D)[] edgeList)
        {
            var graph = new UndirectedAdjacencyGraphEuclidean2D();

            graph.AddEdges(edgeList);

            return graph;
        }
        
        /// <summary>Params-array variant with a tolerance comparer.</summary>
        public static UndirectedAdjacencyGraphEuclidean2D Create(LinFloat64Vector2D.ToleranceComparer comparer, params (LinFloat64Vector2D, LinFloat64Vector2D)[] edgeList)
        {
            var graph = new UndirectedAdjacencyGraphEuclidean2D(comparer);

            graph.AddEdges(edgeList);

            return graph;
        }

        /// <summary>Creates a graph from an IPair edge list (default comparer).</summary>
        public static UndirectedAdjacencyGraphEuclidean2D Create(IEnumerable<IPair<LinFloat64Vector2D>> edgeList)
        {
            var graph = new UndirectedAdjacencyGraphEuclidean2D();

            graph.AddEdges(edgeList);

            return graph;
        }
        
        /// <summary>Creates a graph from an IPair edge list and a tolerance comparer.</summary>
        public static UndirectedAdjacencyGraphEuclidean2D Create(LinFloat64Vector2D.ToleranceComparer comparer, IEnumerable<IPair<LinFloat64Vector2D>> edgeList)
        {
            var graph = new UndirectedAdjacencyGraphEuclidean2D(comparer);

            graph.AddEdges(edgeList);

            return graph;
        }
        
        /// <summary>
        /// Creates a graph directly from GEOMETRY: line segments (e.g. Voronoi free
        /// edges) cast to IPair&lt;LinFloat64Vector2D&gt; (segment endpoints become the
        /// edge's node pair).
        /// </summary>
        public static UndirectedAdjacencyGraphEuclidean2D Create(LinFloat64Vector2D.ToleranceComparer comparer, IEnumerable<Float64LineSegment2D> edgeList)
        {
            var graph = new UndirectedAdjacencyGraphEuclidean2D(comparer);

            graph.AddEdges(edgeList.Cast<IPair<LinFloat64Vector2D>>());

            return graph;
        }


        // -------------------------------------------------------------------------------------
        // §C3. PRIVATE CONSTRUCTORS (funnel point of all factories)
        // -------------------------------------------------------------------------------------

        /// <summary>Default-comparer constructor (tolerance-based node identity).</summary>
        private UndirectedAdjacencyGraphEuclidean2D()
            : base(LinFloat64Vector2D.DefaultToleranceComparer)
        {
        }

        /// <summary>Custom-comparer constructor (interface-typed; factories expose only
        /// the ToleranceComparer subtype).</summary>
        private UndirectedAdjacencyGraphEuclidean2D(IEqualityComparer<LinFloat64Vector2D> comparer)
            : base(comparer)
        {
        }

        
        // -------------------------------------------------------------------------------------
        // §C4. OBSTACLE-AWARE NODE SNAPPING - TryGetNearestPoint
        //
        //  Intended semantics: among the graph nodes whose straight connection to the
        //  query point is CLEAR of the obstacles (segment-to-obstacle distance >
        //  obstacleClearance), return the one NEAREST to the query point.
        //
        //  [ANALYSIS NOTE - RANKING BUG] The filter is correct, but the ranking loop
        //  minimizes the SAME obstacle-segment distance it filtered on
        //  (obstacles.GetShortestDistanceToSegment(point, p2)) instead of the EUCLIDEAN
        //  distance |point - p2|. Consequences:
        //    * the returned node is the one whose connection hugs the obstacles (just
        //      above the clearance threshold), regardless of how FAR it is;
        //    * the actual nearest clear node is ignored;
        //    * among many candidates the winner is essentially arbitrary (the minimum
        //      obstacle clearance above the threshold).
        //  The method performs the start/goal snapping of every TryFindPath query
        //  (§D), so this distorts the entry/exit points of all pipeline paths - the
        //  connections remain CLEAR (the filter holds), so paths stay collision-free,
        //  but they may begin/end with long, obstacle-grazing segments instead of the
        //  short connection to the nearest node. One-line fix (reference §5):
        //      var distance = point.GetDistanceToPoint(p2);   // rank by Euclidean
        //  Further notes: (i) the lazy Where + loop body perform TWO BVH
        //  segment-distance queries per node (filter + ranking) - a single-pass
        //  restructure halves that; (ii) on failure the method returns
        //  (false, point) - the QUERY POINT as second element (callers must heed the
        //  flag); (iii) if the obstacle BVH is empty and returns +inf distances, the
        //  filter passes everything but the ranking never updates (min stays +inf)
        //  and the method reports failure despite everything being clear (contingent
        //  on the BVH's empty-set convention).
        // -------------------------------------------------------------------------------------

        /// <summary>
        /// Finds the graph node nearest to <paramref name="point"/> among those whose
        /// straight connecting segment clears <paramref name="obstacles"/> by more than
        /// <paramref name="obstacleClearance"/>. [See the section banner and reference
        /// §5 for the ranking defect - the returned node is currently selected by
        /// minimal obstacle clearance, not by Euclidean distance.]
        /// </summary>
        /// <returns>(found, nearestNode): found = false when no node has a clear
        /// connection (the second element is then the query point itself).</returns>
        public (bool, LinFloat64Vector2D) TryGetNearestPoint(LinFloat64Vector2D point, Float64LineSegment2DBvh obstacles, double obstacleClearance)
        {
            // Lazy filter: nodes whose connection to `point` clears the obstacles by
            // more than the requested clearance (BVH segment-distance query #1 per
            // node, re-evaluated during the enumeration below).
            var pointList =
                Nodes.Where(p2 => 
                    obstacles.GetShortestDistanceToSegment(point, p2) > obstacleClearance
                );

            var minDistance = double.PositiveInfinity;
            var point2 = point;
            foreach (var p2 in pointList)
            {
                // [RANKING BUG] This is the OBSTACLE distance of the connection (the
                // same quantity the filter used) - not the distance from `point` to
                // p2. Intended: point.GetDistanceToPoint(p2). See the section banner.
                var distance = obstacles.GetShortestDistanceToSegment(point, p2);

                if (minDistance > distance)
                {
                    minDistance = distance;
                    point2 = p2;
                } 
            }

            // Success flag: finite minimum <=> at least one candidate was found.
            return (minDistance.IsFinite(), point2);
        }

        // -------------------------------------------------------------------------------------
        // §C5. NEAREST-NODE QUERIES (plain Euclidean, no obstacles - as in §A4)
        // -------------------------------------------------------------------------------------

        /// <summary>
        /// The graph node nearest to <paramref name="node"/> under the Euclidean metric
        /// (O(V); throws on an empty graph - inherited base behavior).
        /// </summary>
        public LinFloat64Vector2D GetNearestNode(LinFloat64Vector2D node)
        {
            return base.GetNearestNode(
                node,
                DefaultDistanceFunction
            );
        }
        
        /// <summary>Snaps both query points to their nearest nodes (independent,
        /// non-obstacle-aware; used by the UAV sample's query pre-snapping - see
        /// reference §8 on its redundancy).</summary>
        public Pair<LinFloat64Vector2D> GetNearestNodePair(LinFloat64Vector2D node1, LinFloat64Vector2D node2)
        {
            return new Pair<LinFloat64Vector2D>(
                GetNearestNode(node1), 
                GetNearestNode(node2)
            );
        }
        
        /// <summary>IPair overload of the pair snapping.</summary>
        public Pair<LinFloat64Vector2D> GetNearestNodePair(IPair<LinFloat64Vector2D> nodePair)
        {
            return new Pair<LinFloat64Vector2D>(
                GetNearestNode(nodePair.Item1), 
                GetNearestNode(nodePair.Item2)
            );
        }

        /// <summary>Tuple overload of the pair snapping.</summary>
        public Pair<LinFloat64Vector2D> GetNearestNodePair((LinFloat64Vector2D, LinFloat64Vector2D) nodePair)
        {
            return new Pair<LinFloat64Vector2D>(
                GetNearestNode(nodePair.Item1), 
                GetNearestNode(nodePair.Item2)
            );
        }

        
        // -------------------------------------------------------------------------------------
        // §C6. PATH-FINDER FACTORY FAMILY (Euclidean, parameterless/short signatures)
        //
        //  Overload ADDITIONS to the base class's generic (weight-argument) factories:
        //  every finder is bound with DefaultDistanceFunction (and the same function as
        //  the A* heuristics) - the provably-optimal Euclidean pairing (reference §4).
        //  The ALT / CH / HL factories inherit the defects documented in the undirected
        //  sibling reference (constant ALT heuristic; CH/HL stubs returning fabricated
        //  paths) - the pipeline uses only GetAStarPathFinder().
        // -------------------------------------------------------------------------------------

        /// <summary>
        /// The pipeline's finder: an <see cref="UndirectedAStarPathFinderEuclidean2D"/>
        /// with Euclidean weight and heuristic (optimal A*).
        /// </summary>
        public UndirectedAStarPathFinderEuclidean2D GetAStarPathFinder()
        {
            return new UndirectedAStarPathFinderEuclidean2D(this);
        }

        /// <summary>ALT finder with Euclidean weights and preprocessing over the first
        /// <paramref name="landmarkCount"/> nodes (inherits the ALT constant-heuristic
        /// defect - see the sibling reference).</summary>
        public UndirectedAStarWithLandmarksPathFinder<LinFloat64Vector2D> GetAStarWithLandmarksPathFinder(int landmarkCount)
        {
            var pathFinder = new UndirectedAStarWithLandmarksPathFinder<LinFloat64Vector2D>(
                this,
                DefaultDistanceFunction
            );

            pathFinder.Preprocess(landmarkCount);

            return pathFinder;
        }

        /// <summary>Bidirectional A* with Euclidean weight and heuristic (inherits the
        /// dead early-stop: correct by exhaustion at ~2x Dijkstra cost).</summary>
        public UndirectedBidirectionalAStarPathFinder<LinFloat64Vector2D> GetBidirectionalAStarPathFinder()
        {
            return new UndirectedBidirectionalAStarPathFinder<LinFloat64Vector2D>(
                this,
                DefaultDistanceFunction,
                DefaultDistanceFunction
            );
        }

        /// <summary>Bidirectional Dijkstra with Euclidean weights (same dead
        /// early-stop caveat).</summary>
        public UndirectedBidirectionalDijkstraPathFinder<LinFloat64Vector2D> GetBidirectionalDijkstraPathFinder()
        {
            return new UndirectedBidirectionalDijkstraPathFinder<LinFloat64Vector2D>(
                this,
                DefaultDistanceFunction
            );
        }

        /// <summary>CH finder with Euclidean weights (inherits the CH stub - fabricated
        /// [start, goal] paths; do not use for results).</summary>
        public UndirectedContractionHierarchiesPathFinder<LinFloat64Vector2D> GetContractionHierarchiesPathFinder()
        {
            var pathFinder = new UndirectedContractionHierarchiesPathFinder<LinFloat64Vector2D>(
                this,
                DefaultDistanceFunction
            );

            pathFinder.Preprocess();

            return pathFinder;
        }

        /// <summary>Dijkstra finder with Euclidean weights (optimal).</summary>
        public UndirectedDijkstraPathFinder<LinFloat64Vector2D> GetDijkstraPathFinder()
        {
            return new UndirectedDijkstraPathFinder<LinFloat64Vector2D>(
                this,
                DefaultDistanceFunction
            );
        }

        /// <summary>HL finder with Euclidean weights (inherits the HL stub - +infinity
        /// for distinct pairs; do not use for results).</summary>
        public UndirectedHubLabelingPathFinder<LinFloat64Vector2D> GetHubLabelingPathFinder()
        {
            var pathFinder = new UndirectedHubLabelingPathFinder<LinFloat64Vector2D>(
                this,
                DefaultDistanceFunction
            );

            pathFinder.Preprocess();

            return pathFinder;
        }

    }
}