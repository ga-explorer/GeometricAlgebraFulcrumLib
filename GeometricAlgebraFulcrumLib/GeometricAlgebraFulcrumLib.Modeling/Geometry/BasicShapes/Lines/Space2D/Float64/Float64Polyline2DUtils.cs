using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Graphs.Undirected;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using System.Runtime.CompilerServices;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64
{
    public static class Float64Polyline2DUtils
    {
        /// Create an adjacency graph from a set of separate line segments.
        /// The adjacency graph stores each unique point in the graph along
        /// with a set of neighbouring points connected by line segments from
        /// the input edge list.
        /// <param name="edgeList"></param>
        /// <param name="tolerance"></param>
        /// <returns></returns>
        public static UndirectedAdjacencyGraph<LinFloat64Vector2D> CreateAdjacencyGraph(this IReadOnlyList<IPair<LinFloat64Vector2D>> edgeList, double tolerance = Float64Utils.DefaultTolerance)
        {
            return UndirectedAdjacencyGraph<LinFloat64Vector2D>.Create(
                new LinFloat64Vector2D.ToleranceComparer(tolerance),
                edgeList
            );
        }

        /// <summary>
        /// Construct the adjacency graph of a set of edges then divide
        /// the graph into a list of polylines. Each polyline is a connected
        /// set of edges where each of the two end points of the chian is either
        /// a leaf (has one neighbor) or a junction (has more than two neighbors).
        /// Aside from the two end points, any other point inside a polyline chain
        /// has exactly two neighbors.
        /// </summary>
        /// <param name="edgeList"></param>
        /// <param name="tolerance"></param>
        /// <returns></returns>
        public static IReadOnlyList<List<LinFloat64Vector2D>> GetPolylines(this IReadOnlyList<IPair<LinFloat64Vector2D>> edgeList, double tolerance = Float64Utils.DefaultTolerance)
        {
            return edgeList.CreateAdjacencyGraph(tolerance).GetEdgeChains();
        }

        /// <summary>
        /// Get the total length of a polyline defined by its points
        /// </summary>
        /// <param name="chain"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double GetPolylineLength(this IReadOnlyList<LinFloat64Vector2D> chain)
        {
            var length = 0d;

            for (var i = 0; i < chain.Count - 1; i++)
                length += chain[i].GetDistanceToPoint(chain[i + 1]);

            return length;
        }

    
        /// <summary>
        /// Simplifies a polyline while maintaining clearance from obstacles.
        /// </summary>
        /// <param name="polyLine">
        /// The input polyline represented as a read-only list of 2D points.
        /// Must contain at least two points.
        /// </param>
        /// <param name="obstacles">
        /// A spatial structure (BVH) that defines obstacle regions for clearance checks.
        /// </param>
        /// <param name="obstacleClearance">
        /// The minimum required distance between the polyline and any obstacle.
        /// </param>
        /// <param name="minSegmentLength">
        /// The minimum allowable segment length when simplifying.
        /// </param>
        /// <returns>
        /// A simplified polyline as an <see cref="IReadOnlyList{LinFloat64Vector2D}"/>,
        /// preserving required obstacle clearance and geometric fidelity.
        /// </returns>
        /// <remarks>
        /// The simplification works in two stages:
        /// <list type="number">
        /// <item><description>
        /// Iteratively replaces each segment with a midpoint that maximizes clearance, 
        /// provided that it satisfies clearance and minimum segment length constraints.
        /// </description></item>
        /// <item><description>
        /// Performs a secondary pass to remove redundant points that violate clearance
        /// requirements or do not contribute to shape definition.
        /// </description></item>
        /// </list>
        /// </remarks>
        public static IReadOnlyList<LinFloat64Vector2D> SimplifyPolyline(this IReadOnlyList<LinFloat64Vector2D> polyLine, Float64LineSegment2DBvh obstacles, double obstacleClearance, double minSegmentLength)
        {
            // Early exit for degenerate polylines
            if (polyLine.Count < 3)
                return polyLine;

            var simplified = new List<LinFloat64Vector2D>(polyLine.Count)
            {
                polyLine[0]
            };

            // --- First pass: segment simplification ---
            for (var i = 0; i < polyLine.Count - 1; i++)
            {
                var p1 = polyLine[i];
                var p2 = polyLine[i + 1];
                var lastPoint = simplified[^1];

                var (midPoint, _) = obstacles.GetPointWithMaxClearanceViaDFs((p1, p2), minSegmentLength);

                // Case 1: If midpoint is distinct from p1
                if (!midPoint.GetDistanceToPoint(p1).IsNearZero())
                {
                    // Check obstacle clearance to last segment
                    var tooClose = obstacles.GetShortestDistanceToSegment(midPoint, lastPoint) < obstacleClearance;

                    if (tooClose)
                    {
                        // Add endpoints if they are not duplicates
                        if (!lastPoint.GetDistanceToPoint(p1).IsNearZero())
                            simplified.Add(p1);

                        if (!simplified[^1].GetDistanceToPoint(p2).IsNearZero())
                            simplified.Add(p2);
                    }
                    else
                    {
                        // Add the midpoint if it provides sufficient clearance
                        if (!lastPoint.GetDistanceToPoint(midPoint).IsNearZero())
                            simplified.Add(midPoint);
                    }
                }
                // Case 2: Midpoint too close to p1, directly use p2 if distinct
                else if (!lastPoint.GetDistanceToPoint(p2).IsNearZero())
                {
                    simplified.Add(p2);
                }
            }

            // Ensure the last polyline point is included
            if (!simplified[^1].GetDistanceToPoint(polyLine[^1]).IsNearZero())
                simplified.Add(polyLine[^1]);

            // --- Second pass: remove unnecessary points based on obstacle proximity ---
            var finalSimplified = new List<LinFloat64Vector2D>(simplified.Count);
            var currentIndex = 0;
            var currentPoint = simplified[currentIndex];
            finalSimplified.Add(currentPoint);

            for (var nextIndex = 1; nextIndex < simplified.Count; nextIndex++)
            {
                var nextPoint = simplified[nextIndex];
                var violatesClearance = obstacles.GetShortestDistanceToSegment(currentPoint, nextPoint) < obstacleClearance;

                if (!violatesClearance) continue;

                // Step back to the last safe point
                Debug.Assert(nextIndex > currentIndex + 1);

                currentIndex = nextIndex - 1;
                currentPoint = simplified[currentIndex];
                
                finalSimplified.Add(currentPoint);
            }

            // Always add the last point
            finalSimplified.Add(simplified[^1]);

            return finalSimplified;
        }


        public static Float64Polyline2D ToPolyline(this IEnumerable<LinFloat64Vector2D> pointList)
        {
            return new Float64Polyline2D(pointList);
        }


    }
}
