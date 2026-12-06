// =============================================================================================
//  AdjacencyGraphsEuclidean2D  (four classes - see the structural note below)
// ---------------------------------------------------------------------------------------------
//  Euclidean specializations of the generic adjacency graphs and their A* path finders
//  for 2D vector nodes (LinFloat64Vector2D): the concrete, geometry-aware layer the UAV
//  trajectory pipeline actually consumes. This is the file that supplies the
//  pipeline-facing API surface previously noted as "defined elsewhere":
//    * parameterless GetAStarPathFinder()  -> UndirectedAStarPathFinderEuclidean2D
//    * GetNearestNodePair(...)             -> snapping of raw query points to the graph
//    * TryFindPath(start, goal, obstacles, clearance, minSegLen[, simplify])
//        = the obstacle-aware path query invoked by the UavTrajectoryOptimization samples.
//
//  THE FOUR CLASSES (paste order kept - already grouped)
//  ----------------------------------------------------
//   §A DirectedAdjacencyGraphEuclidean2D     directed graph over 2D points; Euclidean
//                                            nearest-node queries (NO obstacle awareness)
//   §B DirectedAStarPathFinderEuclidean2D    A* with Euclidean WEIGHT and HEURISTIC;
//                                            polyline output with endpoint stitching
//   §C UndirectedAdjacencyGraphEuclidean2D   undirected graph over 2D points;
//                                            obstacle-aware node snapping
//                                            (TryGetNearestPoint - see the defect note);
//                                            parameterless Euclidean finder factories
//   §D UndirectedAStarPathFinderEuclidean2D  A* + obstacle-aware TryFindPath / FindPath -
//                                            THE pipeline query (roadmap path + connection
//                                            segments + optional simplification)
//
//  KEY MATHEMATICAL FACTS (full development in the reference document)
//  ------------------------------------------------------------------
//   * NODE IDENTITY IS TOLERANCE-BASED: both graphs default to
//     LinFloat64Vector2D.DefaultToleranceComparer - points within the comparer tolerance
//     are the SAME node; coincident insertions merge; edges between within-tolerance
//     points are silently rejected as self-loops.
//   * EUCLIDEAN A* IS PROVABLY OPTIMAL: w(u, v) = |u - v| (the straight-segment length
//     of roadmap edges) and h(n) = |n - goal|. Admissibility  h(n) <= d(n, goal)  and
//     consistency  h(u) <= w(u, v) + h(v)  are both instances of the triangle
//     inequality, so §B/§D return exact shortest paths - and, the heuristic being
//     consistent, never actually need the re-opening the base A* implementations
//     tolerate.
//
//  HEADLINE DEFECT (reference §5): TryGetNearestPoint (§C) filters candidates by the
//  obstacle clearance of the connecting segment (correct) but then RANKS them by the
//  SAME obstacle distance instead of the Euclidean distance to the query point - the
//  "nearest" node returned is the one whose connection hugs the obstacles (just above
//  the clearance threshold), no matter how far away it is, while the actual nearest
//  clear node is ignored. Affects the start/goal snapping of every TryFindPath query;
//  path safety is unaffected (the filter still guarantees clear connections), path
//  quality is not. One-line fix + worked example in reference §5.
//
//  STRUCTURAL NOTE: the pasted content carries four independent using-blocks and mixes
//  block-scoped namespace declarations (§A-§C) with a file-scoped one (§D). A
//  file-scoped namespace cannot follow other declarations within the same file, so
//  this content is almost certainly FOUR SEPARATE SOURCE FILES (one class each),
//  reproduced below verbatim in pasted order. If it must live in a single file,
//  convert §D's namespace to block scope.
// =============================================================================================

using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Graphs.Directed;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;

namespace GeometricAlgebraFulcrumLib.Modeling.Utilities.Structures
{
    // =========================================================================================
    // §A. DIRECTEDADJACENCYGRAPHEUCLIDEAN2D
    //
    //  The directed generic graph (DirectedAdjacencyGraph<TNode>, companion reference)
    //  specialized to 2D point nodes: nodes are LinFloat64Vector2D values with
    //  TOLERANCE-BASED identity (default LinFloat64Vector2D.DefaultToleranceComparer),
    //  and nearest-node queries use the Euclidean metric. Adds NO obstacle awareness
    //  and NO path-finder factories of its own - the obstacle-aware machinery lives on
    //  the undirected sibling (§C/§D).
    // =========================================================================================

    /// <summary>
    /// Directed adjacency graph over 2D vector nodes with tolerance-based node identity
    /// and Euclidean nearest-node queries. All mutation, degree/neighbor queries, chain
    /// decomposition and generic finder factories are inherited from
    /// <see cref="DirectedAdjacencyGraph{TNode}"/> (including its documented
    /// RemoveEdge stale-index defect and empty-graph GetNearestNode throw).
    /// </summary>
    public class DirectedAdjacencyGraphEuclidean2D :
        DirectedAdjacencyGraph<LinFloat64Vector2D>
    {
        // -------------------------------------------------------------------------------------
        // §A1. SHARED DISTANCE FUNCTION
        // -------------------------------------------------------------------------------------

        /// <summary>
        /// The Euclidean distance |p1 - p2|. The single metric reused as the edge WEIGHT
        /// function, the A* HEURISTIC, and the nearest-node metric throughout the
        /// Euclidean layer - see the optimality analysis in the file banner and
        /// reference §4.
        /// </summary>
        public static double DefaultDistanceFunction(LinFloat64Vector2D p1, LinFloat64Vector2D p2)
            => p1.GetDistanceToPoint(p2);


        // -------------------------------------------------------------------------------------
        // §A2. STATIC FACTORIES
        //
        //  Six overloads: empty / with comparer / from an edge list / comparer + edge
        //  list / params array / comparer + params array. All construction is funneled
        //  through the two private constructors; the factory surface exposes only
        //  LinFloat64Vector2D.ToleranceComparer (not the raw IEqualityComparer of the
        //  private constructor) - node identity is always tolerance-based here.
        // -------------------------------------------------------------------------------------

        /// <summary>Creates an empty graph with the DEFAULT tolerance comparer.</summary>
        public static DirectedAdjacencyGraphEuclidean2D Create()
        {
            return new DirectedAdjacencyGraphEuclidean2D();
        }

        /// <summary>Creates an empty graph with the given tolerance comparer.</summary>
        public static DirectedAdjacencyGraphEuclidean2D Create(LinFloat64Vector2D.ToleranceComparer comparer)
        {
            return new DirectedAdjacencyGraphEuclidean2D(comparer);
        }
        
        /// <summary>Creates a graph from a tuple edge list (default comparer; nodes
        /// implied by the edges - isolated nodes are never created).</summary>
        public static DirectedAdjacencyGraphEuclidean2D Create(IEnumerable<(LinFloat64Vector2D, LinFloat64Vector2D)> edgeList)
        {
            var graph = new DirectedAdjacencyGraphEuclidean2D();
            graph.AddEdges(edgeList);
            return graph;
        }

        /// <summary>Creates a graph from a tuple edge list and a tolerance comparer.</summary>
        public static DirectedAdjacencyGraphEuclidean2D Create(LinFloat64Vector2D.ToleranceComparer comparer, IEnumerable<(LinFloat64Vector2D, LinFloat64Vector2D)> edgeList)
        {
            var graph = new DirectedAdjacencyGraphEuclidean2D(comparer);
            graph.AddEdges(edgeList);
            return graph;
        }
        
        /// <summary>Params-array variant of the edge-list factory (default comparer).</summary>
        public static DirectedAdjacencyGraphEuclidean2D Create(params (LinFloat64Vector2D, LinFloat64Vector2D)[] edgeList)
        {
            var graph = new DirectedAdjacencyGraphEuclidean2D();
            graph.AddEdges(edgeList);
            return graph;
        }

        /// <summary>Params-array variant with a tolerance comparer.</summary>
        public static DirectedAdjacencyGraphEuclidean2D Create(LinFloat64Vector2D.ToleranceComparer comparer, params (LinFloat64Vector2D, LinFloat64Vector2D)[] edgeList)
        {
            var graph = new DirectedAdjacencyGraphEuclidean2D(comparer);
            graph.AddEdges(edgeList);
            return graph;
        }


        // -------------------------------------------------------------------------------------
        // §A3. PRIVATE CONSTRUCTORS (funnel point of all factories)
        // -------------------------------------------------------------------------------------

        /// <summary>Default-comparer constructor: node identity is
        /// LinFloat64Vector2D.DefaultToleranceComparer (points within its tolerance
        /// coincide).</summary>
        private DirectedAdjacencyGraphEuclidean2D()
            : base(LinFloat64Vector2D.DefaultToleranceComparer)
        {
        }

        /// <summary>Custom-comparer constructor (interface-typed; the factories expose
        /// only the ToleranceComparer subtype).</summary>
        private DirectedAdjacencyGraphEuclidean2D(IEqualityComparer<LinFloat64Vector2D> comparer) 
            : base(comparer)
        {
        }

        
        // -------------------------------------------------------------------------------------
        // §A4. NEAREST-NODE QUERIES
        //
        //  Plain Euclidean snapping with NO obstacle awareness (contrast §C's
        //  TryGetNearestPoint). All inherit the base defect: GetNearestNode throws
        /// (index -1) on an EMPTY graph.
        // -------------------------------------------------------------------------------------

        /// <summary>
        /// The graph node nearest to <paramref name="node"/> under the Euclidean metric
        /// (O(V) scan; ties -> lowest index; throws on an empty graph - inherited base
        /// behavior).
        /// </summary>
        public LinFloat64Vector2D GetNearestNode(LinFloat64Vector2D node)
        {
            return base.GetNearestNode(
                node,
                DefaultDistanceFunction
            );
        }
        
        /// <summary>
        /// Snaps both query points independently to their nearest graph nodes - the
        /// pre-snapping used by the UAV sample's query array (see reference §8 on why
        /// this pre-snap is redundant when the points are then passed to the
        /// obstacle-aware TryFindPath).
        /// </summary>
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

        /// <summary>Tuple overload of the pair snapping (the overload selected by the
        /// UAV sample's method-group use over its query array).</summary>
        public Pair<LinFloat64Vector2D> GetNearestNodePair((LinFloat64Vector2D, LinFloat64Vector2D) nodePair)
        {
            return new Pair<LinFloat64Vector2D>(
                GetNearestNode(nodePair.Item1), 
                GetNearestNode(nodePair.Item2)
            );
        }

    }
}