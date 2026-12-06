// =============================================================================================
//  ObstacleAvoidingVoronoiComposer.cs
// ---------------------------------------------------------------------------------------------
//  THE SUPERSEDED PREDECESSOR of Voronoi2DUtils.cs - and, in its live portion, a DEAD-CODE
//  MUSEUM: despite the class summary "Main builder class", every builder method is
//  commented out. The live surface consists of:
//    * two MIConvexHull adapter types (Vertex, DelaunayCell) - public, externally
//      referenceable, but duplicating the successor's private Point2D/DelaunayCell;
//    * one constant (GeometricEpsilon) referenced by NOTHING (live or museum);
//    * three PRIVATE predicates (PointsCoincide, SegmentIntersectsAnyObstacle,
//      PointOnAnyObstacle) whose only callers are the commented-out blocks - i.e.
//      unreachable dead code (barring reflection).
//  No file in the documented set references this class; VoronoiMazeSolver2D step 2 uses
//  the successor's ComposeObstacleAvoidingVoronoi. The successor's method name echoes
//  this class's name - the lineage is explicit.
//
//  WHY THE MUSEUM MATTERS: the commented blocks are STRATIFIED - each active->dead cycle
//  adds one "//" to every line, so the code-line slash count dates the blocks:
//      6 slashes (commented 3x, OLDEST):  M4 BuildVoronoi; M5 BuildVoronoiAvoidingObstacles(4-arg)
//      4 slashes (commented 2x):          M6 BuildVoronoiAvoidingObstacles(clearance 5-arg)
//      2 slashes (commented 1x, NEWEST):  M1 ComputeVoronoiEdges; M2 ExtractFreeEdges;
//                                         M3 BuildVoronoiAvoidingObstacles(5-arg wrapper);
//                                         M7 SegmentIntersectsAnyObstacle v1
//  Content evolution corroborates the dating as a linear lineage M4 -> M5 -> M6 -> M1-M3
//  (M7 a side refactor), making this file the development record of the pipeline's
//  Voronoi stage (full genealogy in the reference document §3-§5).
//
//  HEADLINE FINDINGS (full analyses in the reference document)
//  -----------------------------------------------------------
//   F1. THE LIVE SURFACE IS DEAD CODE: the three private predicates have no live
//       callers; GeometricEpsilon is unused; only the public nested types are
//       externally reachable. The class is fully superseded by Voronoi2DUtils; zero
//       live consumers in the documented set.
//   F2. THE STRATIGRAPHY (above): four generations of the obstacle-avoiding Voronoi
//       builder, dated by slash counts and corroborated by content.
//   F3. THE OUTWARD-RAY GENEALOGY: M5/M6 (oldest) use an UNORIENTED perpendicular -
//       roughly half the hull rays point INTO the triangulation - and always start the
//       clipped ray at the circumcenter even when it lies outside the box. M1 (newest)
//       contains the "FIX STARTS HERE" block with the CORRECT dot-product orientation
//       (perpDir . toThirdVertex > 0 => flip) plus the tStart = max(0, tMin) clipping
//       logic. CROSS-FILE NOTE: the successor's TryGetOutwardDirection (Voronoi2DUtils
//       F1 - inverted condition, compensated by the call site's .Negative()) POSTDATES
//       this correct implementation: the rewrite regressed and self-compensated.
//   F4. THE MARCHING-CLASSIFIER HEAD BUG: the free-edge extraction generations sample
//       at t = i/steps. M2/M5 (and the successor's own dead ExtractFreeEdges copy)
//       start at i = 1 AND overwrite prevP = pm on the first free sample - the initial
//       L/steps sub-piece of every edge is silently dropped and t = 0 is never
//       classified. Only M6 (16 samples, i from 0, inclusive endpoints) fixed it; M2
//       re-introduced the bug. End conventions also differ: M2/M5 close a free run AT
//       the blocked sample (overshoot up to one interval); M6 closes at the PREVIOUS
//       sample (undershoot). Boundary accuracy O(L/steps) in all cases - no generation
//       refines the transition point.
//   F5. ENGINEERING REGRESSIONS IN THE SUCCESSOR, visible by comparison: the museum's
//       integer-tuple edge keys ((min, max) dictionary keys) vs the successor's
//       string keys (allocation-heavy, instance-identity-dependent); the museum's
//       first/second-visit emission (edgeToCell: an interior Delaunay edge is seen
//       exactly twice; the dual is emitted at the SECOND visit - no dedup set needed)
//       vs the successor's both-visit + string-set dedup; the museum's count-map hull
//       detection vs the successor's adjacency-null test (equivalent; the count map
//       costs an extra O(E) pass).
//   F6. API/DESIGN DIVERGENCE ACROSS GENERATIONS: the museum uses
//       DelaunayTriangulation.Create(vertices, 1e-8) (a flatness parameter!) while the
//       successor uses Triangulation.CreateDelaunay(points) - two MIConvexHull API
//       generations; NaN circumcenter sentinels (museum) vs +inf sentinels (successor);
//       the museum's EMPTY DelaunayCell + parallel circumcenter arrays vs the
//       successor's circumcenter-carrying cached-property cell.
//   F7. PointOnAnyObstacle TOLERANCE DECOUPLING: the 1e-9 epsilon sizes ONLY the BIH
//       query box (a 2e-9 square around the point, via a tiny diagonal segment's
//       AABB); the effective containment tolerance is whatever the external
//       SegmentContainsPoint uses - the two are unrelated.
//   F8. ASSORTED: Vertex.Id ("optional id to map back") is never used - the museum
//       builds vertexToIndex dictionaries instead; M5's prevT local is assigned and
//       never read (dead-inside-dead); M5/M6 reconstruct worldBox as a copy of the
//       input bounding box; M5's ray direction is unnormalized (harmless for the
//       clipping arithmetic); the segment-intersection predicate is the SAME external
//       GetSegmentIntersectionParameters used by the polyline's brute-force
//       HasSelfIntersection; the BIH (Float64Bih2D - a Bounding Interval Hierarchy,
//       from ...Geometry.SpacePartitions) is a SECOND acceleration structure alongside
//       the obstacle BVH - in SegmentIntersectsAnyObstacle the BVH serves only as the
//       backing LIST (indexer), its query machinery unused; the commented v1 (M7)
//       references a Float64LineSegmentBih2D type with a segment-based query that no
//       longer exists - evidence of a BIH refactor; the top-of-file ReSharper disable
//       suppresses nullable-analysis warnings for the museum's int[]-null pattern;
//       the pasted source ends with ONE EXTRA closing brace (the file-scoped namespace
//       needs only the class brace).
//
//  GROUPING MAP (live members grouped to the top; the museum follows in its ORIGINAL
//  internal order M1..M7 - the stratigraphic order is itself documentation. All code,
//  live and commented, is verbatim.)
//  ------------------------------------------------------------------
//   §1 Live adapters (Vertex, DelaunayCell)
//   §2 Live constant (GeometricEpsilon - unused)
//   §3 Live geometric predicates (PointsCoincide, SegmentIntersectsAnyObstacle,
//      PointOnAnyObstacle)
//   §4 THE MUSEUM (M1-M7, verbatim, original order, each with a dating mini-banner)
// =============================================================================================

using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.SpacePartitions;
using MIConvexHull;

// ReSharper disable ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract

namespace GeometricAlgebraFulcrumLib.Modeling.Research.UAVs;

/// <summary>
/// Main builder class
/// </summary>
/// <remarks>
/// ADDITIONAL NOTES: [Original summary preserved verbatim - historically accurate for
/// the commented-out generations, but the LIVE surface is two adapter types, one
/// unused constant, and three private predicates with no live callers: the class is
/// the superseded predecessor of <c>Voronoi2DUtils</c> and functions today as a
/// stratified dead-code museum. See the file banner for the stratigraphy and findings
/// F1-F8.] The <c>ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract</c>
/// suppression above covers the museum's nullable <c>int[]</c> pattern
/// (assign-then-test) and similar constructs.
/// </remarks>
public static class ObstacleAvoidingVoronoiComposer
{
    // =========================================================================================
    // §1. LIVE ADAPTERS (MIConvexHull plumbing - the only externally referenceable
    //  members; both duplicate the successor's private adapters, which enriched them)
    // =========================================================================================

    /// <summary>
    /// Vertex type for MIConvexHull
    /// </summary>
    /// <param name="x"></param>
    /// <param name="y"></param>
    /// <param name="id"></param>
    /// <remarks>[F8] The optional <see cref="Id"/> ("to map back") is NEVER used: the
    /// museum builds its own vertexToIndex dictionaries instead of reading it. The
    /// successor's private Point2D dropped the Id entirely.</remarks>
    public sealed class Vertex(double x, double y, int id = -1) : IVertex
    {
        /// <summary>The MIConvexHull position contract (dimension-2).</summary>
        public double[] Position { get; private set; } = [x, y];

        /// <summary>
        /// optional id to map back
        /// </summary>
        public int Id { get; } = id;
    }

    /// <summary>
    /// Triangulation cell type required by MIConvexHull
    /// </summary>
    /// <remarks>[F6] EMPTY by design: the museum computes circumcenters into PARALLEL
    /// ARRAYS (circumcenters[ci]) rather than on the cell - contrast the successor's
    /// DelaunayCell, which carries the lazily cached Circumcenter property (the design
    /// moved INTO the cell during the rewrite).</remarks>
    public sealed class DelaunayCell :
        TriangulationCell<Vertex, DelaunayCell>
    {

    }


    // =========================================================================================
    // §2. LIVE CONSTANT (UNUSED)
    // =========================================================================================

    /// <summary>
    /// Epsilon for geometric tests
    /// </summary>
    /// <remarks>[F1] Referenced by NO live member and no museum block (the museum uses
    /// the literals 1e-8, 1e-12, 1e-9 directly) - a dead constant, presumably the
    /// intended home for the scattered literals.</remarks>
    private const double GeometricEpsilon = 1e-9;


    // =========================================================================================
    // §3. LIVE GEOMETRIC PREDICATES (all PRIVATE with no live callers - the museum is
    //  their only client; unreachable dead code today, but each is documented for the
    //  day the museum is excavated)
    // =========================================================================================

    /// <summary>
    /// Utility: test if two points coincide within numerical tolerance.
    /// </summary>
    /// <remarks>Squared-distance comparison against eps^2 (eps default 1e-12 => the
    /// effective DISTANCE threshold is 1e-12) - avoids the square root. Called only by
    /// the museum blocks (dual-edge zero-length guards).</remarks>
    private static bool PointsCoincide(LinFloat64Vector2D p1, LinFloat64Vector2D p2, double eps = 1e-12)
    {
        return p1.GetDistanceSquaredToPoint(p2) < eps * eps;
    }

    /// <summary>
    /// Test whether a segment intersects any obstacle segment (coarse via BIH)
    /// </summary>
    /// <param name="seg"></param>
    /// <param name="bih"></param>
    /// <param name="obstacles"></param>
    /// <param name="tolerance"></param>
    /// <returns></returns>
    /// <remarks>
    /// TWO-STRUCTURE design: the BIH (Float64Bih2D - a bounding interval hierarchy,
    /// a second acceleration structure alongside the obstacle BVH) supplies the COARSE
    /// pass - candidate segment indices whose boxes overlap the query segment's
    /// bounding box - and the BVH parameter serves ONLY as the backing LIST
    /// (obstacles[oi]); its query machinery is unused here. The FINE pass is the
    /// external GetSegmentIntersectionParameters predicate (the same one behind the
    /// polyline's brute-force HasSelfIntersection), with early exit on the first hit.
    /// Allocates a candidates list per call. [Supersedes the museum's M7 (§4), which
    /// queried the BIH by the SEGMENT itself through a Float64LineSegmentBih2D type
    /// that no longer exists - the live signature reflects a BIH refactor.]
    /// </remarks>
    private static bool SegmentIntersectsAnyObstacle(Float64LineSegment2D seg, Float64Bih2D bih, Float64LineSegment2DBvh obstacles, double tolerance = Float64Utils.DefaultTolerance)
    {
        var candidates = new List<int>();
        bih.QueryCandidates(seg.GetBoundingBox(), candidates);
        foreach (var oi in candidates)
        {
            var (intFlag, _, _) =
                seg.GetSegmentIntersectionParameters(obstacles[oi], tolerance);

            if (intFlag) return true;
        }

        return false;
    }

    /// <summary>
    /// Test whether a point lies on any obstacle segment (within tolerance)
    /// </summary>
    /// <param name="p"></param>
    /// <param name="bih"></param>
    /// <param name="obstacles"></param>
    /// <returns></returns>
    /// <remarks>
    /// [F7 - TOLERANCE DECOUPLING] The 1e-9 epsilon builds a tiny DIAGONAL segment
    /// around the point; its AABB - a 2e-9 x 2e-9 square - is ONLY the BIH query box
    /// for candidate fetching. The actual containment decision is the external
    /// SegmentContainsPoint(p), whose (exact or tolerance-based) semantics determine
    /// the effective tolerance: a point within the box but off the segment is
    /// rejected by the predicate; a point on the segment is always a candidate (its
    /// own segment's box contains it). The 1e-9 and the predicate's tolerance are
    /// unrelated quantities.
    /// </remarks>
    private static bool PointOnAnyObstacle(LinFloat64Vector2D p, Float64Bih2D bih, Float64LineSegment2DBvh obstacles)
    {
        // create tiny box around point to fetch candidates
        const double eps = 1e-9;

        var tinySeg = new Float64LineSegment2D(
            LinFloat64Vector2D.Create(p.X - eps, p.Y - eps),
            LinFloat64Vector2D.Create(p.X + eps, p.Y + eps)
        );

        var candidates = new List<int>();
        bih.QueryCandidates(tinySeg.GetBoundingBox(), candidates);

        return candidates.Any(oi => obstacles[oi].SegmentContainsPoint(p));
    }

    // =========================================================================================
    // §4. THE MUSEUM - four generations of the obstacle-avoiding Voronoi builder,
    //  preserved verbatim in original stratigraphic order (newest first, as the file
    //  lays them out). Per-block mini-banners give the dating (slash count) and the
    //  generation's contribution. Every commented line below is EXACTLY as in the
    //  source.
    //
    //  THE LINEAGE (reference §3):
    //    Gen 1 (6 slashes, oldest): M4, M5
    //    Gen 2 (4 slashes):         M6
    //    Gen 3 (2 slashes, newest): M1, M2, M3   (+ M7, a side refactor)
    //    Successor (live):          Voronoi2DUtils (whole-edge filter; rays built but
    //                               discarded; the inverted+compensated direction F3)
    // =========================================================================================

    // -----------------------------------------------------------------------------------------
    // M1 - ComputeVoronoiEdges [Gen 3, NEWEST - 2-slash code, 5-slash doc]
    //  The most evolved museum construction: Delaunay-dual Voronoi edges + boundary
    //  rays CLIPPED TO THE BOUNDING BOX, with the "FIX STARTS HERE" block containing
    //  the CORRECT outward-ray orientation (dot-product test - F3) and the
    //  tStart = max(0, tMin) clipping for circumcenters outside the box. Engineering:
    //  integer-tuple edge keys; first/second-visit emission (edgeToCell - duals
    //  emitted at the second visit, no dedup set); count-map hull detection; NaN
    //  sentinels; DelaunayTriangulation.Create(vertices, 1e-8). This is the direct
    //  blueprint the successor rewrote.
    // -----------------------------------------------------------------------------------------

    ///// <summary>
    ///// Computes Voronoi cell edges for a given set of sites, clipped to the bounding box.
    ///// Returns only Voronoi edges — not triangulation edges.
    ///// </summary>
    //public static List<Float64LineSegment2D> ComputeVoronoiEdges(IReadOnlyCollection<LinFloat64Vector2D> sites, Float64BoundingBox2D boundingBox)
    //{
    //    if (sites.Count < 2)
    //        return [];

    //    // Convert sites to MIConvexHull vertices
    //    var vertices = sites
    //        .Select((s, i) => new Vertex(s.X, s.Y, i))
    //        .ToArray();

    //    // Delaunay triangulation (dual of Voronoi)
    //    var delaunay = DelaunayTriangulation<Vertex, DelaunayCell>.Create(vertices, 1e-8);
    //    var cells = delaunay.Cells.ToList();
    //    var cellCount = cells.Count;

    //    var circumcenters = new LinFloat64Vector2D[cellCount];
    //    var vertexToIndex = new Dictionary<Vertex, int>(vertices.Length);
    //    for (var i = 0; i < vertices.Length; i++)
    //        vertexToIndex[vertices[i]] = i;

    //    var cellVertexIndices = new int[cellCount][];

    //    for (var ci = 0; ci < cellCount; ci++)
    //    {
    //        var cell = cells[ci];
    //        var v = cell.Vertices;
    //        if (v.Length != 3)
    //        {
    //            circumcenters[ci] = LinFloat64Vector2D.Create(double.NaN, double.NaN);
    //            cellVertexIndices[ci] = null;
    //            continue;
    //        }

    //        var p0 = LinFloat64Vector2D.Create(v[0].Position[0], v[0].Position[1]);
    //        var p1 = LinFloat64Vector2D.Create(v[1].Position[0], v[1].Position[1]);
    //        var p2 = LinFloat64Vector2D.Create(v[2].Position[0], v[2].Position[1]);

    //        circumcenters[ci] = p0.GetCircumcenter(p1, p2);
    //        cellVertexIndices[ci] =
    //        [
    //            vertexToIndex[v[0]],
    //            vertexToIndex[v[1]],
    //            vertexToIndex[v[2]]
    //        ];
    //    }

    //    var result = new List<Float64LineSegment2D>();
    //    var edgeToCell = new Dictionary<(int a, int b), int>();

    //    // 1. Internal Voronoi edges
    //    for (var ci = 0; ci < cellCount; ci++)
    //    {
    //        var ids = cellVertexIndices[ci];
    //        if (ids == null) continue;

    //        for (var e = 0; e < 3; e++)
    //        {
    //            var i0 = ids[e];
    //            var i1 = ids[(e + 1) % 3];
    //            var key = (Math.Min(i0, i1), Math.Max(i0, i1));

    //            if (edgeToCell.TryGetValue(key, out var cj))
    //            {
    //                var c1 = circumcenters[ci];
    //                var c2 = circumcenters[cj];

    //                if (!c1.IsFinite() || !c2.IsFinite()) continue;
    //                if (PointsCoincide(c1, c2)) continue;

    //                result.Add(new Float64LineSegment2D(c1, c2));
    //            }
    //            else
    //            {
    //                edgeToCell[key] = ci;
    //            }
    //        }
    //    }

    //    // 2. Boundary (unbounded) Voronoi edges
    //    var edgeCount = new Dictionary<(int a, int b), int>();
    //    foreach (var ids in cellVertexIndices)
    //    {
    //        if (ids == null) continue;
    //        for (var e = 0; e < 3; e++)
    //        {
    //            var i0 = ids[e];
    //            var i1 = ids[(e + 1) % 3];
    //            var key = (Math.Min(i0, i1), Math.Max(i0, i1));
    //            edgeCount.TryGetValue(key, out var count);
    //            edgeCount[key] = count + 1;
    //        }
    //    }

    //    foreach (var (key, ci) in edgeToCell)
    //    {
    //        if (!edgeCount.TryGetValue(key, out var count) || count != 1)
    //            continue; // only boundary edges appear once

    //        var ids = cellVertexIndices[ci];
    //        if (ids == null) continue;

    //        var s0 = key.a;
    //        var s1 = key.b;

    //        // --- FIX STARTS HERE ---

    //        // 1. Identify the third vertex (the one "inside" the hull)
    //        // ids contains 3 indices; find the one that isn't s0 or s1.
    //        var s2 = ids.First(id => id != s0 && id != s1);

    //        var p0 = LinFloat64Vector2D.Create(vertices[s0].Position[0], vertices[s0].Position[1]);
    //        var p1 = LinFloat64Vector2D.Create(vertices[s1].Position[0], vertices[s1].Position[1]);
    //        var p2 = LinFloat64Vector2D.Create(vertices[s2].Position[0], vertices[s2].Position[1]);

    //        var cc = circumcenters[ci];
    //        if (!cc.IsFinite()) continue;

    //        // 2. Compute perpendicular direction to Delaunay edge
    //        var edgeDir = p1 - p0;
    //        var perpDir = LinFloat64Vector2D.Create(-edgeDir.Y, edgeDir.X).ToUnitLinVector2D();

    //        // 3. Determine correct orientation (pointing outward from the triangle)
    //        // The ray should point away from the third vertex p2.
    //        // We use a vector from the edge (p0) to the third vertex (p2).
    //        var toThirdVertex = p2 - p0;

    //        // If the normal points in the same general direction as the third vertex,
    //        // it is pointing "Inward". We want "Outward", so we flip it.
    //        if (perpDir.VectorDot(toThirdVertex) > 0)
    //            perpDir = -perpDir;

    //        // --- FIX ENDS HERE ---

    //        // Clip ray to bounding box
    //        if (boundingBox.TryIntersectRay(Float64Ray2D.Create(cc, perpDir), out var tMin, out var tMax))
    //        {
    //            // Important: Ensure we respect the ray starting at 'cc' (t=0)
    //            // If cc is inside the box, tMin is usually negative (behind ray start). We care about tMax.
    //            // If cc is outside the box, we might need tMin as the start point if tMin > 0.

    //            // Standard Voronoi logic: The edge starts at CC and goes outwards.
    //            // If CC is inside the box: Segment is [CC, Intersection]
    //            // If CC is outside the box: Segment is [Intersection1, Intersection2] (if ray passes through)
    //            // or empty if it points away.

    //            // Assuming you want the segment starting from CC clipped to box:
    //            if (tMax > 0)
    //            {
    //                // Handle case where CC is outside the box
    //                var tStart = Math.Max(0, tMin);
    //                var tEnd = tMax;

    //                if (tEnd > tStart)
    //                {
    //                    var pA = cc + perpDir * tStart;
    //                    var pB = cc + perpDir * tEnd;
    //                    result.Add(new Float64LineSegment2D(pA, pB));
    //                }
    //            }
    //        }
    //    }

    //    return result;

    //}
    
    // -----------------------------------------------------------------------------------------
    // M2 - ExtractFreeEdges [Gen 3 - 2-slash code, 5-slash doc]
    //  The newest marching-classifier extraction: 10 samples, threshold
    //  clearance + tolerance, STRICT > comparison. Carries the HEAD BUG (F4): sampling
    //  starts at i = 1 and prevP = pm overwrites p1 on the first free sample - the
    //  initial L/10 sub-piece is dropped and t = 0 is never classified. A free run
    //  closes AT the blocked sample (overshoot by up to one interval). This is the
    //  generation whose pattern the successor's own dead ExtractFreeEdges copied.
    // -----------------------------------------------------------------------------------------

    ///// <summary>
    ///// Extracts obstacle-free Voronoi edges.
    ///// </summary>
    ///// <param name="voronoiEdges"></param>
    ///// <param name="obstacles"></param>
    ///// <param name="obstaclesClearance"></param>
    ///// <param name="tolerance"></param>
    ///// <returns></returns>
    //public static List<Float64LineSegment2D> ExtractFreeEdges(IEnumerable<Float64LineSegment2D> voronoiEdges, Float64LineSegment2DBvh obstacles, double obstaclesClearance, double tolerance = Float64Utils.DefaultTolerance)
    //{
    //    var freePieces = new List<Float64LineSegment2D>();

    //    foreach (var seg in voronoiEdges)
    //    {
    //        if (obstacles.GetShortestDistanceToSegment(seg) > obstaclesClearance + tolerance)
    //        {
    //            freePieces.Add(seg);
    //            continue;
    //        }

    //        const int steps = 10;
    //        var p1 = seg.Item1;
    //        var p2 = seg.Item2;
    //        var dir = p2 - p1;

    //        var prevP = p1;
    //        var lastFree = false;

    //        for (var i = 1; i <= steps; i++)
    //        {
    //            var t = i / (double)steps;
    //            var pm = p1 + dir * t;
    //            var free = obstacles.GetShortestDistanceToPoint(pm) > obstaclesClearance + tolerance;

    //            if (free && !lastFree)
    //                prevP = pm;

    //            else if (!free && lastFree)
    //            {
    //                var segFree = new Float64LineSegment2D(prevP, pm);
    //                if (segFree.GetLength() > tolerance)
    //                    freePieces.Add(segFree);
    //            }

    //            lastFree = free;
    //        }

    //        if (lastFree)
    //        {
    //            var lastSeg = new Float64LineSegment2D(prevP, p2);
    //            if (lastSeg.GetLength() > tolerance)
    //                freePieces.Add(lastSeg);
    //        }
    //    }

    //    return freePieces;
    //}

    // -----------------------------------------------------------------------------------------
    // M3 - BuildVoronoiAvoidingObstacles (5-arg wrapper) [Gen 3 - 2-slash code,
    //  5-slash doc]
    //  The thin composition of M1 + M2 - the complete newest-generation pipeline
    //  (compose clipped Voronoi edges, then extract the free pieces). The successor's
    //  live ComposeObstacleAvoidingVoronoi is its whole-edge-filter simplification.
    // -----------------------------------------------------------------------------------------

    ///// <summary>
    ///// Build Voronoi edges and extract free-space segments.
    ///// </summary>
    ///// <param name="sites"></param>
    ///// <param name="obstacles"></param>
    ///// <param name="options"></param>
    ///// <returns></returns>
    //public static List<Float64LineSegment2D> BuildVoronoiAvoidingObstacles(IReadOnlyCollection<LinFloat64Vector2D> sites, Float64BoundingBox2D boundingBox, Float64LineSegment2DBvh obstacles, double obstacleClearance, double tolerance = Float64Utils.DefaultTolerance)
    //{
    //    if (sites.Count < 2) return [];

    //    var voronoiEdges =
    //        ComputeVoronoiEdges(sites, boundingBox);

    //    var freeEdges =
    //        ExtractFreeEdges(voronoiEdges, obstacles, obstacleClearance, tolerance);

    //    return freeEdges;
    //}


    // -----------------------------------------------------------------------------------------
    // M4 - BuildVoronoi [Gen 1, OLDEST - 6-slash code, 7-slash doc]
    //  The first generation: FINITE Voronoi duals only (no hull rays, no clipping, no
    //  extraction) - the minimal Delaunay-dual construction with NaN sentinels and
    //  tuple-key dedup.
    // -----------------------------------------------------------------------------------------

    /////// <summary>
    /////// 
    /////// </summary>
    /////// <param name="sites">list of points (voronoi sites)</param>
    /////// <returns>list of Voronoi segments</returns>
    //////public static List<Float64LineSegment2D> BuildVoronoi(IReadOnlyCollection<LinFloat64Vector2D> sites)
    //////{
    //////    if (sites.Count < 2) return [];

    //////    // Convert sites to MIConvexHull vertices
    //////    var vertices = sites.Select((s, i) => new Vertex(s.X, s.Y, i)).ToArray();

    //////    // Delaunay triangulation
    //////    var delaunay = DelaunayTriangulation<Vertex, DelaunayCell>.Create(vertices, 1e-8);

    //////    // Extract triangle cells
    //////    var cells = delaunay.Cells.ToList();
    //////    var cellCount = cells.Count;

    //////    var circumcenters = new LinFloat64Vector2D[cellCount];

    //////    // Map vertices to indices
    //////    var vertexToIndex = new Dictionary<Vertex, int>(vertices.Length);
    //////    for (var i = 0; i < vertices.Length; i++)
    //////        vertexToIndex[vertices[i]] = i;

    //////    // Cell -> site indices
    //////    var cellVertexIndices = new int[cellCount][];
    //////    for (var ci = 0; ci < cellCount; ci++)
    //////    {
    //////        var cell = cells[ci];
    //////        var v = cell.Vertices;
    //////        if (v.Length != 3)
    //////        {
    //////            cellVertexIndices[ci] = null;
    //////            circumcenters[ci] = LinFloat64Vector2D.Create(double.NaN, double.NaN);
    //////            continue;
    //////        }

    //////        var ids = new int[3];
    //////        for (var k = 0; k < 3; k++)
    //////            ids[k] = vertexToIndex[v[k]];
    //////        cellVertexIndices[ci] = ids;

    //////        // Compute circumcenter of triangle
    //////        var p0 = LinFloat64Vector2D.Create(v[0].Position[0], v[0].Position[1]);
    //////        var p1 = LinFloat64Vector2D.Create(v[1].Position[0], v[1].Position[1]);
    //////        var p2 = LinFloat64Vector2D.Create(v[2].Position[0], v[2].Position[1]);
    //////        circumcenters[ci] = p0.GetCircumcenter(p1, p2);
    //////    }

    //////    // Build adjacency map (edge -> cell)
    //////    var edgeMap = new Dictionary<(int a, int b), int>();
    //////    var voronoiCandidates = new List<Float64LineSegment2D>();

    //////    for (var ci = 0; ci < cellCount; ci++)
    //////    {
    //////        var ids = cellVertexIndices[ci];
    //////        if (ids == null) continue;

    //////        for (var e = 0; e < 3; e++)
    //////        {
    //////            var i0 = ids[e];
    //////            var i1 = ids[(e + 1) % 3];
    //////            var key = (a: Math.Min(i0, i1), b: Math.Max(i0, i1));

    //////            if (edgeMap.TryGetValue(key, out var otherCellIndex))
    //////            {
    //////                // Shared edge → Voronoi edge between circumcenters
    //////                var c1 = circumcenters[ci];
    //////                var c2 = circumcenters[otherCellIndex];
    //////                if (!c1.IsFinite() || !c2.IsFinite()) continue;
    //////                if (!PointsCoincide(c1, c2))
    //////                    voronoiCandidates.Add(new Float64LineSegment2D(c1, c2));
    //////            }
    //////            else
    //////            {
    //////                edgeMap[key] = ci;
    //////            }
    //////        }
    //////    }

    //////    return voronoiCandidates;
    //////}

    // -----------------------------------------------------------------------------------------
    // M5 - BuildVoronoiAvoidingObstacles (4-arg) [Gen 1, OLDEST - 6-slash code,
    //  8-slash doc comments]
    //  The first full pipeline: finite duals (M4's body) + hull rays + a 10-sample
    //  extraction. THREE generational defects, all fixed only in M1: (a) the hull-ray
    //  direction is the RAW perpendicular with NO orientation test - roughly half the
    //  rays point INTO the triangulation; (b) the clipped ray always starts at the
    //  circumcenter (pA = cc) even when cc lies outside the box - no tStart logic;
    //  (c) the extraction starts at i = 1 (the F4 head bug) and conflates tolerance
    //  with clearance (threshold is bare `tolerance`). Also: the dead prevT local
    //  (assigned, never read); the unnormalized ray direction (harmless for the
    //  clipping arithmetic); worldBox is a redundant reconstruction of the input box.
    // -----------------------------------------------------------------------------------------

    //////// Public API:
    //////// sites: list of points (voronoi sites)
    //////// obstacles: BVH of obstacle line segments
    //////// boundingBox: bounding box to clip unbounded edges
    //////// returns: list of free-space segments (each segment strictly not touching obstacles)
    //////public static List<Float64LineSegment2D> BuildVoronoiAvoidingObstacles(
    //////    IReadOnlyCollection<LinFloat64Vector2D> sites,
    //////    Float64LineSegment2DBvh obstacles,
    //////    Float64BoundingBox2D boundingBox,
    //////    double tolerance = Float64Utils.DefaultTolerance
    //////)
    //////{
    //////    if (sites.Count < 2) return [];

    //////    // Convert sites to MIConvexHull vertices
    //////    var vertices = sites.Select((s, i) => new Vertex(s.X, s.Y, i)).ToArray();

    //////    // Delaunay triangulation
    //////    var delaunay = DelaunayTriangulation<Vertex, DelaunayCell>.Create(vertices, 1e-8);

    //////    // Extract triangle cells
    //////    var cells = delaunay.Cells.ToList();
    //////    var cellCount = cells.Count;

    //////    var circumcenters = new LinFloat64Vector2D[cellCount];

    //////    // Map vertices to indices
    //////    var vertexToIndex = new Dictionary<Vertex, int>(vertices.Length);
    //////    for (var i = 0; i < vertices.Length; i++)
    //////        vertexToIndex[vertices[i]] = i;

    //////    // Cell -> site indices
    //////    var cellVertexIndices = new int[cellCount][];
    //////    for (var ci = 0; ci < cellCount; ci++)
    //////    {
    //////        var cell = cells[ci];
    //////        var v = cell.Vertices;
    //////        if (v.Length != 3)
    //////        {
    //////            cellVertexIndices[ci] = null;
    //////            circumcenters[ci] = LinFloat64Vector2D.Create(double.NaN, double.NaN);
    //////            continue;
    //////        }

    //////        var ids = new int[3];
    //////        for (var k = 0; k < 3; k++)
    //////            ids[k] = vertexToIndex[v[k]];
    //////        cellVertexIndices[ci] = ids;

    //////        // Compute circumcenter of triangle
    //////        var p0 = LinFloat64Vector2D.Create(v[0].Position[0], v[0].Position[1]);
    //////        var p1 = LinFloat64Vector2D.Create(v[1].Position[0], v[1].Position[1]);
    //////        var p2 = LinFloat64Vector2D.Create(v[2].Position[0], v[2].Position[1]);
    //////        circumcenters[ci] = p0.GetCircumcenter(p1, p2);
    //////    }

    //////    // Build adjacency map (edge -> cell)
    //////    var edgeMap = new Dictionary<(int a, int b), int>();
    //////    var voronoiCandidates = new List<Float64LineSegment2D>();

    //////    for (var ci = 0; ci < cellCount; ci++)
    //////    {
    //////        var ids = cellVertexIndices[ci];
    //////        if (ids == null) continue;

    //////        for (var e = 0; e < 3; e++)
    //////        {
    //////            var i0 = ids[e];
    //////            var i1 = ids[(e + 1) % 3];
    //////            var key = (a: Math.Min(i0, i1), b: Math.Max(i0, i1));

    //////            if (edgeMap.TryGetValue(key, out var otherCellIndex))
    //////            {
    //////                // Shared edge → Voronoi edge between circumcenters
    //////                var c1 = circumcenters[ci];
    //////                var c2 = circumcenters[otherCellIndex];
    //////                if (!c1.IsFinite() || !c2.IsFinite()) continue;
    //////                if (!PointsCoincide(c1, c2))
    //////                    voronoiCandidates.Add(new Float64LineSegment2D(c1, c2));
    //////            }
    //////            else
    //////            {
    //////                edgeMap[key] = ci;
    //////            }
    //////        }
    //////    }

    //////    // Build count map for boundary edges
    //////    var edgeCount = new Dictionary<(int a, int b), int>();
    //////    foreach (var arr in cellVertexIndices)
    //////    {
    //////        if (arr == null) continue;
    //////        for (var e = 0; e < 3; e++)
    //////        {
    //////            var i0 = arr[e];
    //////            var i1 = arr[(e + 1) % 3];
    //////            var key = (a: Math.Min(i0, i1), b: Math.Max(i0, i1));
    //////            edgeCount.TryGetValue(key, out var c);
    //////            edgeCount[key] = c + 1;
    //////        }
    //////    }

    //////    // Handle boundary edges (infinite Voronoi rays)
    //////    var worldBox = Float64BoundingBox2D.Containing(
    //////        boundingBox.MinX, boundingBox.MinY,
    //////        boundingBox.MaxX, boundingBox.MaxY
    //////    );

    //////    foreach (var (key, ci) in edgeMap)
    //////    {
    //////        if (!edgeCount.TryGetValue(key, out var cnt) || cnt != 1)
    //////            continue; // not boundary

    //////        var ids = cellVertexIndices[ci];
    //////        if (ids == null) continue;

    //////        var s0 = key.a;
    //////        var s1 = key.b;

    //////        var p0 = LinFloat64Vector2D.Create(vertices[s0].Position[0], vertices[s0].Position[1]);
    //////        var p1 = LinFloat64Vector2D.Create(vertices[s1].Position[0], vertices[s1].Position[1]);
    //////        var mid = (p0 + p1) * 0.5;
    //////        var de = p1 - p0;
    //////        var dir = LinFloat64Vector2D.Create(-de.Y, de.X);
    //////        var cc = circumcenters[ci];
    //////        if (!cc.IsFinite()) continue;

    //////        if (Math.Abs(dir.X) < 1e-12 && Math.Abs(dir.Y) < 1e-12)
    //////            continue;

    //////        if (worldBox.TryIntersectRay(new Float64Ray2D(cc, dir), out var tMin, out var tMax))
    //////        {
    //////            if (tMax < 0) continue;
    //////            var tStart = Math.Max(0.0, tMin);
    //////            var pA = cc;
    //////            var pB = cc + dir * tMax;

    //////            if (!PointsCoincide(pA, pB))
    //////                voronoiCandidates.Add(new Float64LineSegment2D(pA, pB));
    //////        }
    //////    }

    //////    // --- Replace BIH logic with BVH proximity checks ---
    //////    var freePieces = new List<Float64LineSegment2D>();

    //////    foreach (var seg in voronoiCandidates)
    //////    {
    //////        // Quick test: if segment has no intersection with any obstacle (within tolerance)
    //////        if (obstacles.GetShortestDistanceToSegment(seg) > tolerance)
    //////        {
    //////            freePieces.Add(seg);
    //////            continue;
    //////        }

    //////        // Otherwise, split by intersections (optional refinement)
    //////        // We can test subsegments by midpoint sampling
    //////        const int steps = 10;
    //////        var p1 = seg.Item1;
    //////        var p2 = seg.Item2;
    //////        var dir = p2 - p1;

    //////        var prevT = 0.0;
    //////        var lastFree = false;
    //////        var prevP = p1;

    //////        for (var i = 1; i <= steps; i++)
    //////        {
    //////            var t = i / (double)steps;
    //////            var pm = p1 + dir * t;
    //////            var free = obstacles.GetShortestDistanceToPoint(pm) > tolerance;

    //////            if (free && !lastFree)
    //////                prevP = pm;
    //////            else if (!free && lastFree)
    //////            {
    //////                var segFree = new Float64LineSegment2D(prevP, pm);
    //////                if (segFree.GetLength() > tolerance)
    //////                    freePieces.Add(segFree);
    //////            }

    //////            lastFree = free;
    //////            prevT = t;
    //////        }

    //////        // If last piece still free, keep it
    //////        if (lastFree)
    //////        {
    //////            var lastSeg = new Float64LineSegment2D(prevP, p2);
    //////            if (lastSeg.GetLength() > tolerance)
    //////                freePieces.Add(lastSeg);
    //////        }
    //////    }

    //////    return freePieces;
    //////}

    // -----------------------------------------------------------------------------------------
    // M6 - BuildVoronoiAvoidingObstacles (clearance 5-arg) [Gen 2 - 4-slash code,
    //  7-slash doc]
    //  The middle generation's contribution: a SEPARATE clearanceDistance parameter
    //  (deconflated from tolerance) and the 16-sample INCLUSIVE-ENDPOINT marching
    //  extraction (i from 0 - the only generation WITHOUT the F4 head bug; run-ends
    //  close at the PREVIOUS sample - undershoot rather than M2/M5's overshoot). The
    //  hull rays remain UNORIENTED and unclipped-at-start (the Gen-1 defects - the
    //  orientation fix arrived only in M1).
    // -----------------------------------------------------------------------------------------

    /////// <summary>
    /////// Builds a Voronoi roadmap that avoids obstacles and maintains a minimum clearance distance.
    /////// </summary>
    /////// <param name="sites">Input Voronoi sites.</param>
    /////// <param name="obstacles">BVH of obstacle line segments.</param>
    /////// <param name="boundingBox">World bounding box for clipping unbounded edges.</param>
    /////// <param name="tolerance">Numerical tolerance for intersection tests.</param>
    /////// <param name="clearanceDistance">Minimum distance Voronoi edges must keep from obstacles.</param>
    /////// <returns>List of free Voronoi edges (segments) that satisfy clearance constraints.</returns>
    ////public static List<Float64LineSegment2D> BuildVoronoiAvoidingObstacles(
    ////    IReadOnlyCollection<LinFloat64Vector2D> sites,
    ////    Float64LineSegment2DBvh obstacles,
    ////    Float64BoundingBox2D boundingBox,
    ////    double clearanceDistance,
    ////    double tolerance
    ////)
    ////{
    ////    if (sites.Count < 2) return [];

    ////    // --- Build Delaunay triangulation ---
    ////    var vertices = sites.Select((s, i) => new Vertex(s.X, s.Y, i)).ToArray();
    ////    var delaunay = DelaunayTriangulation<Vertex, DelaunayCell>.Create(vertices, 1e-8);

    ////    var cells = delaunay.Cells.ToList();
    ////    var cellCount = cells.Count;
    ////    var circumcenters = new LinFloat64Vector2D[cellCount];

    ////    var vertexToIndex = new Dictionary<Vertex, int>(vertices.Length);
    ////    for (var i = 0; i < vertices.Length; i++)
    ////        vertexToIndex[vertices[i]] = i;

    ////    var cellVertexIndices = new int[cellCount][];
    ////    for (var ci = 0; ci < cellCount; ci++)
    ////    {
    ////        var cell = cells[ci];
    ////        var v = cell.Vertices;

    ////        if (v.Length != 3)
    ////        {
    ////            cellVertexIndices[ci] = null;
    ////            circumcenters[ci] = LinFloat64Vector2D.Create(double.NaN, double.NaN);
    ////            continue;
    ////        }

    ////        var ids = new int[3];
    ////        for (var k = 0; k < 3; k++)
    ////            ids[k] = vertexToIndex[v[k]];
    ////        cellVertexIndices[ci] = ids;

    ////        // Compute circumcenter
    ////        var p0 = LinFloat64Vector2D.Create(v[0].Position[0], v[0].Position[1]);
    ////        var p1 = LinFloat64Vector2D.Create(v[1].Position[0], v[1].Position[1]);
    ////        var p2 = LinFloat64Vector2D.Create(v[2].Position[0], v[2].Position[1]);
    ////        circumcenters[ci] = p0.GetCircumcenter(p1, p2);
    ////    }

    ////    // --- Generate Voronoi edges ---
    ////    var edgeMap = new Dictionary<(int a, int b), int>();
    ////    var voronoiCandidates = new List<Float64LineSegment2D>();

    ////    for (var ci = 0; ci < cellCount; ci++)
    ////    {
    ////        var ids = cellVertexIndices[ci];
    ////        if (ids == null) continue;

    ////        for (var e = 0; e < 3; e++)
    ////        {
    ////            var i0 = ids[e];
    ////            var i1 = ids[(e + 1) % 3];
    ////            var key = (Math.Min(i0, i1), Math.Max(i0, i1));

    ////            if (edgeMap.TryGetValue(key, out var otherCellIndex))
    ////            {
    ////                var c1 = circumcenters[ci];
    ////                var c2 = circumcenters[otherCellIndex];
    ////                if (!c1.IsFinite() || !c2.IsFinite()) continue;
    ////                if (!PointsCoincide(c1, c2))
    ////                    voronoiCandidates.Add(new Float64LineSegment2D(c1, c2));
    ////            }
    ////            else
    ////                edgeMap[key] = ci;
    ////        }
    ////    }

    ////    // --- Add boundary rays (clipped to bounding box) ---
    ////    var edgeCount = new Dictionary<(int a, int b), int>();
    ////    foreach (var arr in cellVertexIndices)
    ////    {
    ////        if (arr == null) continue;
    ////        for (var e = 0; e < 3; e++)
    ////        {
    ////            var i0 = arr[e];
    ////            var i1 = arr[(e + 1) % 3];
    ////            var key = (Math.Min(i0, i1), Math.Max(i0, i1));
    ////            edgeCount.TryGetValue(key, out var c);
    ////            edgeCount[key] = c + 1;
    ////        }
    ////    }

    ////    var worldBox = Float64BoundingBox2D.Containing(
    ////        boundingBox.MinX, boundingBox.MinY,
    ////        boundingBox.MaxX, boundingBox.MaxY
    ////    );

    ////    foreach (var (key, ci) in edgeMap)
    ////    {
    ////        if (!edgeCount.TryGetValue(key, out var cnt) || cnt != 1)
    ////            continue;

    ////        var ids = cellVertexIndices[ci];
    ////        if (ids == null) continue;

    ////        int s0 = key.a, s1 = key.b;
    ////        var p0 = LinFloat64Vector2D.Create(vertices[s0].Position[0], vertices[s0].Position[1]);
    ////        var p1 = LinFloat64Vector2D.Create(vertices[s1].Position[0], vertices[s1].Position[1]);
    ////        var de = p1 - p0;
    ////        var dir = LinFloat64Vector2D.Create(-de.Y, de.X);
    ////        var cc = circumcenters[ci];
    ////        if (!cc.IsFinite()) continue;

    ////        if (worldBox.TryIntersectRay(new Float64Ray2D(cc, dir), out var tMin, out var tMax))
    ////        {
    ////            if (tMax < 0) continue;
    ////            var pA = cc;
    ////            var pB = cc + dir * tMax;
    ////            if (!PointsCoincide(pA, pB))
    ////                voronoiCandidates.Add(new Float64LineSegment2D(pA, pB));
    ////        }
    ////    }

    ////    // --- Filter Voronoi edges by obstacle clearance ---
    ////    var freePieces = new List<Float64LineSegment2D>();

    ////    foreach (var seg in voronoiCandidates)
    ////    {
    ////        // Step 1: quick distance check to see if entire segment is safely away
    ////        if (obstacles.GetShortestDistanceToSegment(seg) >= clearanceDistance + tolerance)
    ////        {
    ////            freePieces.Add(seg);
    ////            continue;
    ////        }

    ////        // Step 2: sample along segment to find safe subsegments
    ////        const int samples = 16; // number of sample points along each segment
    ////        var p1 = seg.Item1;
    ////        var p2 = seg.Item2;
    ////        var dir = p2 - p1;

    ////        LinFloat64Vector2D? start = null;
    ////        for (var i = 0; i <= samples; i++)
    ////        {
    ////            var t = i / (double)samples;
    ////            var pt = p1 + dir * t;

    ////            // Check local clearance
    ////            var d = obstacles.GetShortestDistanceToPoint(pt);
    ////            var safe = d >= clearanceDistance + tolerance;

    ////            if (safe && start == null)
    ////                start = pt;
    ////            else if ((!safe || i == samples) && start != null)
    ////            {
    ////                var end = safe ? pt : p1 + dir * ((i - 1.0) / samples);
    ////                if (!PointsCoincide(start.Value, end))
    ////                    freePieces.Add(new Float64LineSegment2D(start.Value, end));
    ////                start = null;
    ////            }
    ////        }
    ////    }

    ////    return freePieces;
    ////}

    // -----------------------------------------------------------------------------------------
    // M7 - SegmentIntersectsAnyObstacle v1 [Gen 3 side refactor - 2-slash code,
    //  5-slash doc]
    //  The predecessor of the LIVE §3 predicate: same coarse+fine structure, but the
    //  BIH type is Float64LineSegmentBih2D (no longer existing) and the candidate
    //  query takes the SEGMENT itself (not its bounding box) - the live signature
    //  reflects a BIH refactor that renamed the type and changed the query contract.
    // -----------------------------------------------------------------------------------------

    ///// <summary>
    ///// Test whether a segment intersects any obstacle segment (coarse via BIH)
    ///// </summary>
    ///// <param name="seg"></param>
    ///// <param name="bih"></param>
    ///// <param name="obstacles"></param>
    ///// <param name="tolerance"></param>
    ///// <returns></returns>
    //private static bool SegmentIntersectsAnyObstacle(Float64LineSegment2D seg, Float64LineSegmentBih2D bih, Float64LineSegment2DBvh obstacles, double tolerance = Float64Utils.DefaultTolerance)
    //{
    //    var candidates = new List<int>();
    //    bih.QueryCandidates(seg, candidates);
    //    foreach (var oi in candidates)
    //    {
    //        var (intFlag, _, _) =
    //            seg.GetSegmentIntersectionParameters(obstacles[oi], tolerance);

    //        if (intFlag) return true;
    //    }

    //    return false;
    //}
}