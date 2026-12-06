// =============================================================================================
//  Voronoi2DUtils.cs
// ---------------------------------------------------------------------------------------------
//  The Voronoi engine behind VoronoiMazeSolver2D's step 2 (and the illustrated sample's
//  Maze2 figures): Delaunay triangulation via MIConvexHull, dual construction of the
//  Voronoi diagram (finite edges between circumcenters + infinite rays at the hull),
//  and the obstacle-clearance filter producing the free-space roadmap edges.
//
//  MATHEMATICAL BACKDROP - DELAUNAY-VORONOI DUALITY
//  ------------------------------------------------
//  For a site set S:
//    * The VORONOI diagram partitions the plane into cells of nearest-site ownership;
//      cell boundaries are perpendicular bisectors of site pairs.
//    * The DELAUNAY triangulation connects site pairs whose Voronoi cells share an
//      boundary edge; its triangles have empty circumcircles.
//    * DUALITY: every Voronoi VERTEX is the circumcenter of a Delaunay triangle; every
//      Voronoi EDGE is dual to a Delaunay edge - it connects the circumcenters of the
//      (one or) two triangles sharing that Delaunay edge. At the convex hull, the dual
//      degenerates to a HALF-LINE (ray) from the single triangle's circumcenter,
//      perpendicular to the hull edge, extending to the exterior (there, the two hull
//      sites are the nearest sites forever).
//  ComposeVoronoi implements exactly this dual construction; the site set is the maze
//  walls' subdivided points (VoronoiMazeSolver2D step 1), so the diagram approximates
//  the free space's MEDIAL AXIS (the segment-medial axis is the Voronoi diagram of the
//  wall SEGMENTS; the point-site discretization approximates it with error
//  O(spacing^2 / corridorWidth) - second order in MaxVoronoiSiteDistance).
//
//  HEADLINE FINDINGS (full analyses in the reference document)
//  -----------------------------------------------------------
//   F1. TryGetOutwardDirection IS INVERTED (returns the INWARD normal): its flip
//       condition tests `cross < 0` where outward would require `cross > 0`; verified
//       for BOTH triangle windings on a worked example. The single call site then
//       applies .Negative(), cancelling the inversion - the emitted rays are genuinely
//       OUTWARD and geometrically CORRECT. Net-correct, but a refactoring hazard:
//       "fixing" the helper without removing the negation would invert every ray.
//       (The rays are currently DISCARDED by the pipeline filter anyway - see F3.)
//   F2. The author's `TODO: This still skips some exterior rays` DECODED: (a) hull
//       edges of DEGENERATE cells (non-finite circumcenter sentinel) emit no ray;
//       (b) INTERIOR edges whose neighbor cell is degenerate emit a SPURIOUS ray from
//       the finite side, crossing into the neighbor's territory - not a true Voronoi
//       edge. Both pollute/undermine CellInfiniteRays; the pipeline ignores rays.
//   F3. MaxEdgeLength IS A DEAD OPTION: the live filter (ComposeObstacleAvoidingVoronoi)
//       uses only MinObstacleDistance (whole-edge clearance) and the bounding box -
//       no subdivision or length rejection. The length logic exists solely in the
//       disabled ExtractFreeEdges block. [CORRECTS the options map of the
//       VoronoiMazeSolver2D reference: of its five options, MaxEdgeLength is consumed
//       NOWHERE in the live path.]
//   F4. Whole-edge filter semantics: an edge is kept only if its ENTIRE length clears
//       the obstacles by STRICTLY more than MinObstacleDistance AND lies entirely
//       inside the bounding box - partially-blocked or partially-outside edges are
//       DROPPED, not split/clipped. Roadmap connectivity therefore requires
//       MinObstacleDistance <~ half the narrowest corridor width (reference §6.3).
//   F5. String-key dedup: Delaunay edges and cell pairs are deduplicated through
//       round-trip ("R") coordinate strings - EXACT bit-level keys. This works because
//       both triangles of a shared edge reference the SAME vertex instances (and a
//       cell pair's circumcenters are the same objects) - bit-identical by
//       construction; but it is allocation-heavy and would silently fail to dedup any
//       re-derived (non-bit-identical) coordinates. Also: the processedEdges.Clear()
//       between the two passes is vestigial (the set is never reused).
//   F6. Degeneracy handling: |D| < 1e-18 (D = 4 x signed triangle area) marks
//       collinear triangles with a (+inf, +inf) circumcenter SENTINEL, filtered by
//       IsFinite. The threshold is ABSOLUTE (scale-dependent: for km-scale mazes it
//       only catches exactly-degenerate triangles; skinny triangles produce huge but
//       FINITE circumcenters that pass the filter - and are then usually dropped by
//       the bounding-box filter, F4).
//   F7. Assorted: the static mutable Trace hook (global state); the local IsFinite
//       helper coexists with the .IsFinite() extension used interchangeably;
//       `p1 == null || p2 == null` checks non-nullable vertices (defensive, from
//       MIConvexHull's TVertex[] contract); `len <= double.Epsilon` is a
//       zero-length-only test (double.Epsilon is the smallest subnormal, not a
//       tolerance); the sites.Count < 2 guard vs ComposeVoronoi's < 3 (consistent
//       outcome - Empty result either way).
//
//  FILE ORGANIZATION (original order kept - it was already grouped)
//  ----------------------------------------------------------------
//   §1 Diagnostics (the Trace hook)
//   §2 VoronoiResult (the output DTO)
//   §3 MIConvexHull adapters (Point2D vertex, DelaunayCell with the circumcenter)
//   §4 Key and finiteness helpers (IsFinite, FormatDoubleForKey, EdgeKey, CellKey)
//   §5 The ray-direction helper (TryGetOutwardDirection - F1!)
//   §6 ComposeVoronoi (the dual construction)
//   §7 The disabled ExtractFreeEdges (preserved verbatim - F3's archaeology)
//   §8 ComposeObstacleAvoidingVoronoi (the pipeline filter)
// =============================================================================================

using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Rays;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Bounding.Float64;
using MIConvexHull;

namespace GeometricAlgebraFulcrumLib.Modeling.Research.UAVs
{
    /// <summary>
    /// Delaunay/Voronoi construction utilities for the UAV maze pipeline: the dual
    /// Voronoi composition (<see cref="ComposeVoronoi"/>) and the obstacle-clearance
    /// roadmap filter (<see cref="ComposeObstacleAvoidingVoronoi"/>). See the file
    /// banner for the duality backdrop and findings F1-F7.
    /// </summary>
    public static class Voronoi2DUtils
    {
        // =========================================================================================
        // §1. DIAGNOSTICS
        // =========================================================================================

        /// <summary>
        /// Optional trace action for debugging. Set to Console.WriteLine or Trace.WriteLine from caller if you want logs.
        /// </summary>
        /// <remarks>[F7] Global mutable static state (thread-unsafe; leaks across
        /// callers). Used only for the two ray-skip warning paths of §6 - a warning
        /// channel, not a trace channel, despite the name.</remarks>
        public static Action<string>? Trace { get; set; } = null;

        // =========================================================================================
        // §2. VORONOIREULT - THE OUTPUT DTO
        //
        //  Four required views of one diagram: the Delaunay triangulation's edges, the
        //  Voronoi cell centers (= the finite circumcenters), the finite Voronoi edges
        //  (circumcenter-to-circumcenter across interior Delaunay edges), and the
        //  infinite Voronoi rays (hull-edge duals - plus the spurious rays of F2).
        //  Consumers: ComposeObstacleAvoidingVoronoi (CellFiniteEdges only!) and the
        //  illustrated sample's Maze2 figures (CellCenters, CellFiniteEdges; Delaunay
        //  edges and rays in the disabled figure variant).
        // =========================================================================================

        /// <summary>
        /// The result of a Voronoi composition: Delaunay edges, Voronoi cell centers,
        /// finite Voronoi edges, and infinite Voronoi rays. Immutable after
        /// construction (init-only).
        /// </summary>
        public class VoronoiResult
        {
            /// <summary>The empty result (all four lists empty) - returned for fewer
            /// than 3 input sites.</summary>
            public static VoronoiResult Empty { get; } = new VoronoiResult
            {
                DelaunayEdges = [],
                CellCenters = [],
                CellFiniteEdges = [],
                CellInfiniteRays = []
            };


            /// <summary>The Delaunay triangulation's edges (each shared edge once;
            /// coordinate-string dedup).</summary>
            public required IReadOnlyList<Float64LineSegment2D> DelaunayEdges { get; init; }

            /// <summary>The finite Voronoi cell centers (= finite triangle
            /// circumcenters; degenerate cells' +inf sentinels excluded).</summary>
            public required IReadOnlyList<LinFloat64Vector2D> CellCenters { get; init; }

            /// <summary>The FINITE Voronoi edges: circumcenter-to-circumcenter
            /// connections across interior Delaunay edges (each dual edge once; cell-
            /// pair dedup). THE input of the roadmap filter (§8).</summary>
            public required IReadOnlyList<Float64LineSegment2D> CellFiniteEdges { get; init; }

            /// <summary>The infinite Voronoi rays: hull-edge duals (outward from the
            /// hull triangle's circumcenter - net-correct via the F1 double
            /// negation), plus the spurious degenerate-neighbor rays of F2.
            /// Currently unused by the pipeline (discarded by §8).</summary>
            public required IReadOnlyList<Float64Ray2D> CellInfiniteRays { get; init; }
        }

        // =========================================================================================
        // §3. MICONVEXHULL ADAPTERS
        //
        //  The two plumbing types MIConvexHull requires: an IVertex point record and a
        //  TriangulationCell subclass carrying the (lazily cached) circumcenter - the
        //  geometric payload every subsequent step consumes.
        // =========================================================================================

        // Simple IVertex implementation for MIConvexHull
        /// <summary>
        /// The MIConvexHull vertex adapter: a 2D point exposing its coordinates as the
        /// position array MIConvexHull's IVertex contract requires, plus conversions
        /// back to the library's vector type.
        /// </summary>
        private record Point2D(double X, double Y) : IVertex
        {
            /// <summary>The MIConvexHull position contract (dimension-2).</summary>
            public double[] Position { get; } = [X, Y];

            /// <summary>Conversion back to the library's 2D vector type.</summary>
            public LinFloat64Vector2D ToLinVector2D()
            {
                return LinFloat64Vector2D.Create(X, Y);
            }

            /// <summary>Coordinate deconstruction.</summary>
            public void Deconstruct(out double x, out double y)
            {
                x = X;
                y = Y;
            }
        }

        // Delaunay triangle cell with lazy circumcenter caching
        /// <summary>
        /// A Delaunay triangle (MIConvexHull cell) carrying its Voronoi-relevant
        /// payload: the CIRCUMCENTER - the dual Voronoi vertex - computed once on
        /// first access and cached (each circumcenter is read up to ~4 times: once in
        /// the centers pass, up to 3 times in the edge/ray pass).
        /// </summary>
        private class DelaunayCell :
            TriangulationCell<Point2D, DelaunayCell>
        {
            private LinFloat64Vector2D? _circumcenter;

            /// <summary>
            /// The triangle's circumcenter (the dual Voronoi vertex), lazily computed
            /// and cached. Degenerate (nearly collinear) triangles carry the
            /// (+infinity, +infinity) SENTINEL - filtered downstream by IsFinite.
            /// </summary>
            public LinFloat64Vector2D Circumcenter
            {
                get
                {
                    _circumcenter ??= ComputeCircumcenter();
                    return _circumcenter.Value;
                }
            }

            /// <summary>
            /// The standard determinant circumcenter formula (VERIFIED against the
            /// classical form - reference §3.1): with squared norms a2, b2, c2 and
            ///     d = 2 (ax(by - cy) + bx(cy - ay) + cx(ay - by)) = 2 (b - a) x (c - a)
            ///       = 4 x signed area,
            ///     ux = (a2 (by - cy) + b2 (cy - ay) + c2 (ay - by)) / d,
            ///     uy = (a2 (cx - bx) + b2 (ax - cx) + c2 (bx - ax)) / d.
            /// (Derived from the equidistance linear system 2(B - A).u = |B|^2 - |A|^2
            ///  etc. via Cramer's rule.) Worked check: the right triangle
            ///  (0,0),(1,0),(0,1) yields d = 2 and circumcenter (0.5, 0.5) - the
            ///  hypotenuse midpoint. [F6] |d| &lt; 1e-18 (signed area &lt; 2.5e-19, an
            ///  ABSOLUTE, scale-dependent threshold) marks collinearity -> the
            ///  (+inf, +inf) sentinel.
            /// </summary>
            private LinFloat64Vector2D ComputeCircumcenter()
            {
                var (aX, aY) = Vertices[0];
                var (bX, bY) = Vertices[1];
                var (cX, cY) = Vertices[2];

                // Using perpendicular bisector intersection formula
                var d = 2.0 * (aX * (bY - cY) + bX * (cY - aY) + cX * (aY - bY));

                if (Math.Abs(d) < 1e-18)
                {
                    // degenerate / nearly collinear triangle -> mark as non-finite
                    return LinFloat64Vector2D.Create(double.PositiveInfinity, double.PositiveInfinity);
                }

                var a2 = aX * aX + aY * aY;
                var b2 = bX * bX + bY * bY;
                var c2 = cX * cX + cY * cY;

                var ux = (a2 * (bY - cY) + b2 * (cY - aY) + c2 * (aY - bY)) / d;
                var uy = (a2 * (cX - bX) + b2 * (aX - cX) + c2 * (bX - aX)) / d;

                return LinFloat64Vector2D.Create(ux, uy);
            }
        }


        // =========================================================================================
        // §4. KEY AND FINITENESS HELPERS
        //
        //  The dedup layer: exact, bit-level keys built from round-trip ("R")
        //  coordinate strings [F5]. Both dedups work because the two visitors of a
        //  shared entity reference the SAME object (shared vertex instances; the two
        //  circumcenters of a cell pair are the same cached values) - bit-identical
        //  strings, exact set semantics. Canonical undirected keys via ordinal string
        //  comparison (any consistent total order on the key strings suffices).
        // =========================================================================================

        /// <summary>
        /// Helper to check finite (no Infinity, no NaN) for LinFloat64Vector2D.
        /// Keep this local to avoid depending on external extension methods.
        /// </summary>
        /// <param name="v"></param>
        /// <returns></returns>
        /// <remarks>[F7] Despite the stated intent, the .IsFinite() EXTENSION is used
        /// interchangeably at several sites below - the local helper did not actually
        /// remove the dependency.</remarks>
        private static bool IsFinite(LinFloat64Vector2D v)
        {
            return !(double.IsInfinity(v.X) || double.IsInfinity(v.Y) || double.IsNaN(v.X) || double.IsNaN(v.Y));
        }

        /// <summary>
        /// Format double for stable keys
        /// </summary>
        /// <param name="d"></param>
        /// <returns></returns>
        /// <remarks>Round-trip ("R") formatting - the SHORTEST string that parses back
        /// to the identical double - so equal bit patterns always produce equal keys
        /// (and unequal bit patterns unequal keys: EXACT dedup, no tolerance).</remarks>
        private static string FormatDoubleForKey(double d)
        {
            return double.IsNaN(d)
                ? "nan"
                : double.IsInfinity(d)
                    ? (d > 0 ? "inf" : "-inf")
                    : d.ToString("R");
            // round-trip formatting
        }

        /// <summary>
        /// Stable key for an undirected edge between two points (using coordinates)
        /// </summary>
        /// <param name="p1"></param>
        /// <param name="p2"></param>
        /// <returns></returns>
        /// <remarks>"kMin:kMax" by ordinal string comparison - each interior Delaunay
        /// edge is visited from BOTH its triangles and must dedup to one key.</remarks>
        private static string EdgeKey(Point2D p1, Point2D p2)
        {
            var k1 = $"{FormatDoubleForKey(p1.X)},{FormatDoubleForKey(p1.Y)}";
            var k2 = $"{FormatDoubleForKey(p2.X)},{FormatDoubleForKey(p2.Y)}";

            return string.CompareOrdinal(k1, k2) < 0 ? $"{k1}:{k2}" : $"{k2}:{k1}";
        }

        /// <summary>
        /// Stable key for a pair of cells (using circumcenter coords)
        /// </summary>
        /// <param name="a"></param>
        /// <param name="b"></param>
        /// <returns></returns>
        /// <remarks>Same canonical pattern on the two circumcenters - each finite
        /// Voronoi edge is visited from both adjacent cells and must dedup to one key.
        /// (Four cocircular sites make adjacent circumcenters coincide -> a degenerate
        /// zero-length dual edge is emitted; harmless.)</remarks>
        private static string CellKey(DelaunayCell a, DelaunayCell b)
        {
            var ac = a.Circumcenter;
            var bc = b.Circumcenter;

            var k1 = $"{FormatDoubleForKey(ac.X)},{FormatDoubleForKey(ac.Y)}";
            var k2 = $"{FormatDoubleForKey(bc.X)},{FormatDoubleForKey(bc.Y)}";

            return string.CompareOrdinal(k1, k2) < 0 ? $"{k1}:{k2}" : $"{k2}:{k1}";
        }

        // =========================================================================================
        // §5. THE RAY-DIRECTION HELPER - TryGetOutwardDirection  [FINDING F1]
        //
        //  INTENT (per the name and doc): the unit normal of the triangle edge pointing
        //  AWAY from the interior vertex 'inner' - the direction a hull-edge Voronoi
        //  ray must extend in.
        //
        //  IMPLEMENTATION [INVERTED]: perp = (-dy, dx) is the CCW/left rotation of the
        //  edge direction. cross = d x (inner - start) > 0 means inner lies to the
        //  LEFT of the edge - exactly the case where the left-perp points TOWARD
        //  inner - yet the flip fires only when cross < 0 (inner on the right). Worked
        //  example (both windings) in the reference §4: for the triangle
        //  A(0,0), B(1,0), C(0,1) and the hull edge A->B with inner C (true outward =
        //  (0, -1)), the helper returns (0, +1) - TOWARD C; with the reversed winding
        //  B->A it ALSO returns (0, +1). Robustly, for BOTH windings the helper
        //  returns the INWARD normal.
        //
        //  COMPENSATION: the single call site (§6) applies .Negative(), cancelling the
        //  inversion - the emitted rays ARE outward and geometrically correct. Fix if
        //  refactoring: flip the condition to `if (cross > 0)` AND remove the
        //  .Negative() (or leave both as-is - but never "fix" only one).
        //
        //  The final guard `len <= double.Epsilon` rejects only EXACTLY zero-length
        //  edges (double.Epsilon is the smallest subnormal, not a tolerance) -
        //  duplicate-vertex edges only.
        // =========================================================================================

        /// <summary>
        /// Compute outward pointing normalized direction from a Delaunay triangle edge.
        /// edgeStart->edgeEnd is the edge on the triangle boundary; 'inner' is the
        /// triangle vertex opposite the edge.
        /// </summary>
        /// <param name="edgeStart"></param>
        /// <param name="edgeEnd"></param>
        /// <param name="inner"></param>
        /// <returns></returns>
        /// <remarks>[F1 - INVERTED] Despite the name and this summary, the
        /// implementation returns the INWARD unit normal (toward 'inner') for both
        /// triangle windings; the call site's .Negative() compensates. See the section
        /// banner.</remarks>
        private static (bool, LinFloat64Vector2D) TryGetOutwardDirection(Point2D edgeStart, Point2D edgeEnd, Point2D inner)
        {
            var dx = edgeEnd.X - edgeStart.X;
            var dy = edgeEnd.Y - edgeStart.Y;

            // left-hand perpendicular is (-dy, dx)
            var perpX = -dy;
            var perpY = dx;

            // cross of edge vector and vector from edgeStart -> inner
            var cross = dx * (inner.Y - edgeStart.Y) - dy * (inner.X - edgeStart.X);

            // If inner is on the right side (cross < 0), flip perpendicular
            // [INVERTED CONDITION - see the section banner: outward would require
            //  flipping when cross > 0 (inner on the LEFT, where the left-perp points
            //  toward inner). As written, the result ALWAYS points toward inner.]
            if (cross < 0)
            {
                perpX = -perpX;
                perpY = -perpY;
            }

            var len = Math.Sqrt(perpX * perpX + perpY * perpY);

            return len <= double.Epsilon
                ? (false, LinFloat64Vector2D.Zero)
                : (true, LinFloat64Vector2D.Create(perpX / len, perpY / len));
        }


        // =========================================================================================
        // §6. COMPOSEVORONOI - THE DUAL CONSTRUCTION
        //
        //  Pipeline (for >= 3 sites; fewer -> VoronoiResult.Empty):
        //   1. MIConvexHull Delaunay triangulation of the points.
        //   2. DELAUNAY EDGES: per cell, its 3 boundary edges, deduplicated by
        //      coordinate-string keys (interior edges are visited from both
        //      triangles); simultaneously collect the finite CIRCUMCENTERS (cell
        //      centers).
        //   3. VORONOI EDGES / RAYS: per cell, per edge i (MIConvexHull convention:
        //      Adjacency[i] is the cell across the edge OPPOSITE Vertices[i], i.e. the
        //      edge (Vertices[(i+1)%3], Vertices[(i+2)%3])):
        //        * neighbor present AND both circumcenters finite -> the FINITE dual
        //          edge between the two circumcenters (cell-pair dedup - each interior
        //          Delaunay edge visited from both sides);
        //        * else (hull edge, or a degenerate participant) -> a RAY: skipped
        //          when THIS cell's circumcenter is the +inf sentinel (F2a: the
        //          author's "still skips some exterior rays" TODO); otherwise emitted
        //          from this circumcenter, perpendicular to the boundary edge, in the
        //          direction TryGetOutwardDirection(...).Negative() [F1: net
        //          OUTWARD]. Interior edges with a degenerate NEIGHBOR also land here
        //          (F2b: a spurious ray crossing into the neighbor - not a true
        //          Voronoi edge).
        //  Rays are never deduplicated - correct for genuine hull edges (visited
        //  once, from the only incident cell); the F2b spurious rays are also visited
        //  exactly once (the degenerate side skips), so no duplication either.
        // =========================================================================================

        /// <summary>
        /// Composes the Voronoi diagram of a point set via its Delaunay triangulation
        /// (the dual construction - see the section banner). Extension on any point
        /// enumeration; fewer than 3 points yield <see cref="VoronoiResult.Empty"/>.
        /// </summary>
        /// <remarks>[F5] The processedEdges.Clear() below is vestigial - the second
        /// pass uses the separate processedCellPairs set; the cleared set is never
        /// reused. [F7] The p1/p2 null checks are defensive against MIConvexHull's
        /// TVertex[] contract (non-nullable Point2D is never null in practice).</remarks>
        public static VoronoiResult ComposeVoronoi(this IEnumerable<LinFloat64Vector2D> inputs)
        {
            var points = inputs.Select(p => new Point2D(p.X, p.Y)).ToList();

            if (points.Count < 3)
                return VoronoiResult.Empty;

            // Create Delaunay triangulation
            // (MIConvexHull: expected O(n log n); the cells carry Adjacency + the
            //  lazily cached circumcenters of §3.)
            var delaunayCells = Triangulation.CreateDelaunay<Point2D, DelaunayCell>(points);

            var delaunayEdges = new List<Float64LineSegment2D>();
            var cellCenters = new List<LinFloat64Vector2D>();
            var cellEdges = new List<Float64LineSegment2D>();
            var cellRays = new List<Float64Ray2D>();

            // --- Build Delaunay edges (vertex-edge dedup by coordinates) ---
            var processedEdges = new HashSet<string>();
            foreach (var cell in delaunayCells.Cells)
            {
                // Cell centers = the FINITE circumcenters (degenerate cells'
                // +inf sentinels excluded from the centers list).
                if (IsFinite(cell.Circumcenter))
                    cellCenters.Add(cell.Circumcenter);

                // The 3 boundary edges of the triangle (i, (i+1)%3), deduplicated.
                for (var i = 0; i < 3; i++)
                {
                    var p1 = cell.Vertices[i];
                    var p2 = cell.Vertices[(i + 1) % 3];
                    if (p1 == null || p2 == null) continue;

                    var eKey = EdgeKey(p1, p2);
                    if (!processedEdges.Add(eKey))
                        continue;

                    delaunayEdges.Add(Float64LineSegment2D.Create(p1.X, p1.Y, p2.X, p2.Y));
                }
            }

            // --- Build Voronoi edges & rays ---
            // [Vestigial Clear() - see the method remarks.]
            processedEdges.Clear();
            var processedCellPairs = new HashSet<string>();

            foreach (var cell in delaunayCells.Cells)
            {
                for (var i = 0; i < 3; i++)
                {
                    // The neighbor across the edge OPPOSITE Vertices[i] (the
                    // MIConvexHull adjacency convention the ray indexing below
                    // relies on).
                    var neighbor = cell.Adjacency[i];

                    if (neighbor != null && neighbor.Circumcenter.IsFinite() && IsFinite(cell.Circumcenter))
                    {
                        // treat as finite Voronoi edge between circumcenters
                        // (The textbook dual: the Voronoi edge dual to this interior
                        //  Delaunay edge connects the two triangles' circumcenters.
                        //  Visited from both cells -> string-key dedup.)
                        var key = CellKey(cell, neighbor);
                        if (!processedCellPairs.Add(key))
                            continue;

                        cellEdges.Add(Float64LineSegment2D.Create(cell.Circumcenter, neighbor.Circumcenter));
                    }
                    else
                    {
                        // TODO: This still skips some exterior rays, needs fixing
                        // [F2 - DECODED: (a) hull edges of DEGENERATE cells (this
                        //  circumcenter = +inf sentinel) are skipped below - the
                        //  "missing" exterior rays; (b) interior edges whose NEIGHBOR
                        //  is degenerate arrive here too and emit a SPURIOUS ray
                        //  crossing into the neighbor's territory.]

                        // boundary edge -> produce a ray outward from this triangle's circumcenter
                        if (!cell.Circumcenter.IsFinite())
                        {
                            // circumcenter invalid; skip but log for debugging
                            // [F2a: the skipped exterior rays.]
                            Trace?.Invoke($"Skipping ray: non-finite circumcenter for triangle with vertices " +
                                           $"{cell.Vertices[0].X},{cell.Vertices[0].Y} | " +
                                           $"{cell.Vertices[1].X},{cell.Vertices[1].Y} | " +
                                           $"{cell.Vertices[2].X},{cell.Vertices[2].Y}");
                            continue;
                        }

                        // The boundary edge OPPOSITE Vertices[i]; inner = the opposite
                        // vertex (consistent with the Adjacency[i] convention).
                        var p1 = cell.Vertices[(i + 1) % 3];
                        var p2 = cell.Vertices[(i + 2) % 3];
                        var inner = cell.Vertices[i];

                        var origin = cell.Circumcenter;

                        // [F1] The helper returns the INWARD normal; .Negative() makes
                        // the ray genuinely OUTWARD (away from the triangle interior)
                        // - the correct hull-edge dual direction.
                        var (found, direction) =
                            TryGetOutwardDirection(p1, p2, inner);

                        if (!found)
                        {
                            Trace?.Invoke($"Skipping ray: degenerate outward direction for edge {p1.X},{p1.Y} -> {p2.X},{p2.Y}");
                            continue;
                        }

                        cellRays.Add(
                            Float64Ray2D.Create(origin, direction.Negative())
                        );
                    }
                }
            }

            return new VoronoiResult
            {
                DelaunayEdges = delaunayEdges,
                CellCenters = cellCenters,
                CellFiniteEdges = cellEdges,
                CellInfiniteRays = cellRays
            };
        }
        
        // =========================================================================================
        // §7. THE DISABLED EXTRACTFREEEDGES - PRESERVED VERBATIM (F3's ARCHAEOLOGY)
        //
        //  The predecessor of the live filter of §8 - the abandoned attempt at
        //  PARTIAL-edge extraction: keep whole clear edges; otherwise sample 10 points
        //  along the edge and extract the free sub-pieces (the commented inner block).
        //  Two relics are noteworthy:
        //   * the method has an UNREACHABLE second return (after `return freePieces;`)
        //     carrying the intended final filter - length < MaxEdgeLength AND
        //     ValidateSegmentClearance - the ONLY place MaxEdgeLength ever appears;
        //   * with the inner sampling block commented out, the live part of the dead
        //     method degenerates to exactly the current §8 behavior (whole clear edges
        //  only). The partial-splitting design was abandoned mid-implementation,
        //  leaving MaxEdgeLength a dead option in the live path (F3).
        // =========================================================================================

        ///// <summary>
        ///// Extracts obstacle-free Voronoi edges.
        ///// </summary>
        ///// <param name="voronoiEdges"></param>
        ///// <param name="obstacles"></param>
        ///// <param name="options"></param>
        ///// <returns></returns>
        //public static IReadOnlyList<Float64LineSegment2D> ExtractFreeEdges(this IEnumerable<Float64LineSegment2D> voronoiEdges, Float64LineSegment2DBvh obstacles, VoronoiMazeSolver2D.SolverOptions options)
        //{
        //    var freePieces = new List<Float64LineSegment2D>();

        //    foreach (var seg in voronoiEdges)
        //    {
        //        if (obstacles.GetShortestDistanceToSegment(seg) > options.MinObstacleDistance)
        //        {
        //            freePieces.Add(seg);
        //            continue;
        //        }
        //        else
        //        {
        //            //const int steps = 10;
        //            //var p1 = seg.Item1;
        //            //var p2 = seg.Item2;
        //            //var dir = p2 - p1;

        //            //var prevP = p1;
        //            //var lastFree = false;

        //            //for (var i = 1; i <= steps; i++)
        //            //{
        //            //    var t = i / (double)steps;
        //            //    var pm = p1 + dir * t;
        //            //    var free = obstacles.GetShortestDistanceToPoint(pm) > options.MinObstacleDistance;

        //            //    if (free && !lastFree)
        //            //        prevP = pm;

        //            //    else if (!free && lastFree)
        //            //    {
        //            //        var segFree = new Float64LineSegment2D(prevP, pm);
        //            //        if (segFree.GetLength() > options.Tolerance)
        //            //            freePieces.Add(segFree);
        //            //    }

        //            //    lastFree = free;
        //            //}

        //            //if (lastFree)
        //            //{
        //            //    var lastSeg = new Float64LineSegment2D(prevP, p2);
        //            //    if (lastSeg.GetLength() > options.Tolerance)
        //            //        freePieces.Add(lastSeg);
        //            //}
        //        }
        //    }

        //    return freePieces;

        //    return freePieces.Where(e =>
        //        e.Item1.GetDistanceToPoint(e.Item2) < options.MaxEdgeLength &&
        //        obstacles.ValidateSegmentClearance(e, options.MinObstacleDistance)
        //    ).ToArray();
        //}

        // =========================================================================================
        // §8. COMPOSEOBSTACLEAVOIDINGVORONOI - THE PIPELINE FILTER (step 2 of
        //  VoronoiMazeSolver2D)
        //
        //  Composes the Voronoi diagram of the sites and keeps the FINITE Voronoi
        //  edges that (a) lie ENTIRELY inside the bounding box and (b) clear the
        //  obstacles by STRICTLY more than MinObstacleDistance over their ENTIRE
        //  length [F4: whole-edge semantics - drop, never split or clip].
        //
        //  WHAT IS DISCARDED: the infinite rays (hull duals - the bounding box, not
        //  the diagram, bounds the roadmap; the maze's outer wall supplies the
        //  boundary) and every partially-blocked / partially-outside finite edge.
        //
        //  CONNECTIVITY CONSTRAINT (derived, reference §6.3): the roadmap's corridor
        //  edges run along the corridor midlines at distance ~ levelOffset/2 from the
        //  walls; whole-edge survival requires MinObstacleDistance <~
        //  levelOffset/2 (the door openings impose the same bound). Both samples
        //  satisfy it comfortably (0.15 and 0.1 vs ~0.433).
        //
        //  [F3] MaxEdgeLength is NOT used here (nor anywhere in the live path) - the
        //  dead ExtractFreeEdges block is its only appearance. Options.Tolerance is
        //  likewise unused here (the solver's comparer handles identity upstream).
        // =========================================================================================

        /// <summary>
        /// Build Voronoi edges and extract free-space segments.
        /// </summary>
        /// <param name="sites"></param>
        /// <param name="obstacles"></param>
        /// <param name="options"></param>
        /// <returns></returns>
        /// <remarks>[F7] The &lt; 2 guard is looser than ComposeVoronoi's &lt; 3 - a
        /// 2-site input passes the guard and then yields Empty anyway (consistent
        /// outcome, quirk threshold). See the section banner for the filter semantics
        /// and the connectivity constraint.</remarks>
        public static IReadOnlyList<Float64LineSegment2D> ComposeObstacleAvoidingVoronoi(this IReadOnlyCollection<LinFloat64Vector2D> sites, Float64LineSegment2DBvh obstacles, Float64BoundingBox2D boundingBox, VoronoiMazeSolver2D.SolverOptions options)
        {
            if (sites.Count < 2) return [];

            return sites
                .ComposeVoronoi()
                .CellFiniteEdges
                .Where(seg => 
                    boundingBox.ContainsLineSegment(seg) &&
                    obstacles.GetShortestDistanceToSegment(seg) > options.MinObstacleDistance
                ).ToArray();
                //.ExtractFreeEdges(obstacles, options);
        }

    }
}