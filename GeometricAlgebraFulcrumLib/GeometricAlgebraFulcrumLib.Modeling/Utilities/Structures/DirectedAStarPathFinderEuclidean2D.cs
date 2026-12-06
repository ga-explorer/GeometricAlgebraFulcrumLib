using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Graphs.Directed;

namespace GeometricAlgebraFulcrumLib.Modeling.Utilities.Structures
{
    // =========================================================================================
    // §B. DIRECTEDASTARPATHFINDEREUCLIDEAN2D
    //
    //  The directed A* finder specialized for the Euclidean graph: the base receives
    //  DefaultDistanceFunction as BOTH the edge-weight function AND the heuristic
    //  (w(u,v) = |u-v|, h(n) = |n-goal|) - the admissible-and-consistent pairing that
    //  makes the search provably optimal (reference §4). Adds polyline output with
    //  endpoint stitching. NOTE: NO obstacle awareness in this class - the directed
    //  layer has no obstacle-aware TryFindPath; the pipeline's obstacle-aware query
    //  exists only on the undirected side (§D).
    // =========================================================================================

    /// <summary>
    /// Euclidean A* path finder over a <see cref="DirectedAdjacencyGraphEuclidean2D"/>:
    /// optimal shortest paths (Euclidean weight + admissible/consistent Euclidean
    /// heuristic), with polyline output and endpoint stitching via
    /// <see cref="FindPathPolyline(LinFloat64Vector2D, LinFloat64Vector2D)"/>.
    /// </summary>
    public class DirectedAStarPathFinderEuclidean2D(DirectedAdjacencyGraphEuclidean2D graph) :
        DirectedAStarPathFinder<LinFloat64Vector2D>(graph, DirectedAdjacencyGraphEuclidean2D.DefaultDistanceFunction,
            DirectedAdjacencyGraphEuclidean2D.DefaultDistanceFunction)
    {
        /// <summary>
        /// The bound graph re-exposed under its specific type - the SAME object
        /// reference as the inherited base Graph property (a typed convenience, not a
        /// second graph).
        /// </summary>
        public DirectedAdjacencyGraphEuclidean2D EuclideanGraph { get; } = graph;


        /// <summary>
        /// Coordinate convenience overload of
        /// <see cref="FindPathPolyline(LinFloat64Vector2D, LinFloat64Vector2D)"/>.
        /// </summary>
        public Float64Polyline2D FindPathPolyline(double startX, double startY, double goalX, double goalY)
        {
            return FindPathPolyline(
                LinFloat64Vector2D.Create(startX, startY),
                LinFloat64Vector2D.Create(goalX, goalY)
            );
        }

        /// <summary>
        /// Snaps start/goal to the (plain, non-obstacle-aware) nearest nodes, runs the
        /// underlying A*, and stitches the exact query points onto the ends - returning
        /// the result as a polyline.
        /// </summary>
        /// <remarks>
        /// STITCHING (insert-only - contrast §D's replace-or-insert): when the query
        /// point is NOT near-equal to its snapped node it is INSERTED/APPENDED, leaving
        /// the node in the path - so a point that is within the graph comparer's
        /// tolerance but outside IsNearEqual's tolerance produces a NEAR-DUPLICATE
        /// double point at that end; when it IS near-equal, the path keeps the NODE
        /// position (slightly off the exact query point).
        /// SILENT NO-PATH: the (empty) path returned when no route exists is stitched
        /// anyway - the caller receives a 2-point [start, goal] straight segment (or a
        /// degenerate 1-point polyline when start ~ p1) with NO failure signal and no
        /// obstacle checking. Also inherits the base GetNearestNode empty-graph throw.
        /// </remarks>
        public Float64Polyline2D FindPathPolyline(LinFloat64Vector2D start, LinFloat64Vector2D goal)
        {
            // Plain Euclidean snapping (no obstacles).
            var p1 = EuclideanGraph.GetNearestNode(start);
            var p2 = EuclideanGraph.GetNearestNode(goal);

            var (path, _) = base.FindPath(p1, p2);

            // Endpoint stitching (insert-only - see the remarks).
            if (!start.IsNearEqual(p1))
                path.Insert(0, start);

            if (!goal.IsNearEqual(p2))
                path.Add(goal);

            return path.ToPolyline();
        }
    }
}