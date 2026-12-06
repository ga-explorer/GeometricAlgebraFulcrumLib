using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Graphs.Undirected;

namespace GeometricAlgebraFulcrumLib.Modeling.Utilities.Structures;

// =========================================================================================
// §D. UNDIRECTEDASTARPATHFINDEREUCLIDEAN2D - THE PIPELINE PATH QUERY
//
//  Optimal Euclidean A* (weight = heuristic = Euclidean distance - reference §4) plus
//  the obstacle-aware query consumed by the UAV samples:
//
//      TryFindPath(start, goal, obstacles, clearance, minSegmentLength[, simplify])
//        1. snap start -> a node with a CLEAR connection (§C TryGetNearestPoint;
//           the ranking defect of §C4 applies to this snapping)
//        2. snap goal likewise
//        3. A* on the roadmap (optimal; Euclidean weights)
//        4. no path -> (false, [start, goal] 2-point polyline)
//        5. endpoint stitching: REPLACE path[0] / path[^1] with the EXACT query points
//           when near-equal (a refinement the directed §B lacks), else INSERT/APPEND
//        6. optional obstacle-aware polyline simplification
//           (SimplifyPolyline(obstacles, clearance, minSegmentLength)); else straight
//           ToPolyline
//
//  CLEARANCE SEMANTICS (reference §7): the caller's obstacleClearance is enforced on
//  the two CONNECTION segments (step 1-2 filter) and on the simplification (step 6) -
//  but NOT on the internal roadmap edges, whose clearance is whatever the roadmap
//  BUILD-time filter guaranteed (the Voronoi solver's MinObstacleDistance). When the
//  query clearance exceeds the build clearance, returned "clearance-c" paths may
//  contain roadmap edges with clearance in [build, query) - exactly the situation in
//  the UAV full example (build 0.15, query 0.2).
// =========================================================================================

/// <summary>
/// Euclidean A* path finder over an <see cref="UndirectedAdjacencyGraphEuclidean2D"/>
/// with obstacle-aware path queries: nearest-clear-node snapping, optimal roadmap
/// search, exact-endpoint stitching, and optional obstacle-aware simplification.
/// </summary>
public class UndirectedAStarPathFinderEuclidean2D(UndirectedAdjacencyGraphEuclidean2D graph) :
    UndirectedAStarPathFinder<LinFloat64Vector2D>(
        graph, 
        UndirectedAdjacencyGraphEuclidean2D.DefaultDistanceFunction,
        UndirectedAdjacencyGraphEuclidean2D.DefaultDistanceFunction
    )
{
    /// <summary>
    /// The bound graph re-exposed under its specific type - the SAME object reference
    /// as the inherited base Graph property.
    /// </summary>
    public UndirectedAdjacencyGraphEuclidean2D EuclideanGraph { get; } = graph;


    /// <summary>
    /// Never-failing path query: delegates to <see cref="TryFindPath(LinFloat64Vector2D,
    /// LinFloat64Vector2D, Float64LineSegment2DBvh, double, double, bool)"/> and, on
    /// failure, returns a 3-point fallback polyline [start, midpoint, goal].
    /// </summary>
    /// <remarks>
    /// [ANALYSIS NOTE - SILENT FALLBACK] The fallback is a straight start -> goal line
    /// (through the midpoint) that completely IGNORES the obstacles - the caller
    /// receives a "path" indistinguishable from a successful result. The midpoint
    /// makes it a 3-point/2-segment polyline (inconsistent with TryFindPath's 2-point
    /// failure polyline; possibly required by a downstream consumer). Prefer
    /// TryFindPath and handle the flag.
    /// </remarks>
    public Float64Polyline2D FindPath(double startX, double startY, double goalX, double goalY, Float64LineSegment2DBvh obstacles, double obstacleClearance, double minSegmentLength)
    {
        var start = LinFloat64Vector2D.Create(startX, startY);
        var goal = LinFloat64Vector2D.Create(goalX, goalY);

        var (pathFound, path) =
            TryFindPath(
                start,
                goal,
                obstacles, 
                obstacleClearance,
                minSegmentLength
            );

        // On failure: straight-line fallback through the midpoint (see the remarks).
        return pathFound
            ? path 
            : new Float64Polyline2D(start, (start + goal) / 2, goal);
    }

    /// <summary>Coordinate convenience overload of the tuple-returning
    /// TryFindPath.</summary>
    public (bool, Float64Polyline2D) TryFindPath(double startX, double startY, double goalX, double goalY, Float64LineSegment2DBvh obstacles, double obstacleClearance, double minSegmentLength)
    {
        return TryFindPath(
            LinFloat64Vector2D.Create(startX, startY),
            LinFloat64Vector2D.Create(goalX, goalY),
            obstacles, 
            obstacleClearance,
            minSegmentLength
        );
    }

    /// <summary>
    /// THE obstacle-aware pipeline query (see the section banner for the algorithm):
    /// clear-connection snapping of both endpoints, optimal A* on the roadmap,
    /// exact-endpoint stitching, and optional obstacle-aware simplification.
    /// </summary>
    /// <param name="start">Raw start point (need not be a graph node).</param>
    /// <param name="goal">Raw goal point (need not be a graph node).</param>
    /// <param name="obstacles">Obstacle set (BVH of line segments).</param>
    /// <param name="obstacleClearance">Clearance enforced on the CONNECTION segments
    /// and the simplification - NOT re-validated on roadmap edges (see the section
    /// banner and reference §7).</param>
    /// <param name="minSegmentLength">Minimum-segment-length parameter forwarded to
    /// the simplification (the UAV samples pass 1e-2).</param>
    /// <param name="simplify">Enables the obstacle-aware polyline simplification
    /// (default true; the illustrated UAV sample passes false to keep the raw
    /// path).</param>
    /// <returns>(true, path polyline) on success; (false, [start, goal] 2-point
    /// polyline) when either endpoint has no clear node connection or the roadmap has
    /// no route.</returns>
    /// <remarks>
    /// EDGE CASES: (i) when both endpoints snap to the SAME node, the underlying A*
    /// returns a single-node path and the stitching yields a degenerate 1-2 point
    /// "success" polyline; (ii) the REPLACE branches use IsNearEqual (the vector
    /// library's default tolerance), which may differ from the graph comparer's
    /// tolerance - a query point within the comparer tolerance but outside
    /// IsNearEqual's takes the INSERT branch and produces a NEAR-DUPLICATE double
    /// point at that end; (iii) the A* cost is discarded.
    /// </remarks>
    public (bool, Float64Polyline2D) TryFindPath(LinFloat64Vector2D start, LinFloat64Vector2D goal, Float64LineSegment2DBvh obstacles, double obstacleClearance, double minSegmentLength, bool simplify = true)
    {
        // 1. Snap the start to the nearest node with a CLEAR connection
        //    (subject to the §C4 ranking defect).
        var (found1, p1) =
            EuclideanGraph.TryGetNearestPoint(start, obstacles, obstacleClearance);

        if (!found1)
            return (false, new Float64Polyline2D(start, goal));

        // 2. Snap the goal likewise.
        var (found2, p2) =
            EuclideanGraph.TryGetNearestPoint(goal, obstacles, obstacleClearance);

        if (!found2)
            return (false, new Float64Polyline2D(start, goal));

        // 3. Optimal A* on the roadmap (Euclidean weight + consistent heuristic).
        var (path, _) = 
            base.FindPath(p1, p2);

        // 4. No roadmap route -> failure (2-point polyline).
        if (path.Count == 0)
            return (false, new Float64Polyline2D(start, goal));

        // 5. Endpoint stitching: REPLACE the snapped node with the exact query point
        //    when near-equal (refinement), otherwise INSERT/APPEND the query point in
        //    front of / behind the snapped node (contrast §B's insert-only stitching).
        if (start.IsNearEqual(p1))
            path[0] = start;
        else
            path.Insert(0, start);

        if (goal.IsNearEqual(p2))
            path[^1] = goal;
        else
            path.Add(goal);

        // 6. Optional obstacle-aware simplification (external routine: shortcutting
        //    subject to the obstacle clearance and a minimum segment length), or the
        //    plain stitched polyline.
        var polyline = simplify
            ? path.SimplifyPolyline(
                obstacles, 
                obstacleClearance, 
                minSegmentLength
            ).ToPolyline()
            : path.ToPolyline();

        return (true, polyline);
    }
}