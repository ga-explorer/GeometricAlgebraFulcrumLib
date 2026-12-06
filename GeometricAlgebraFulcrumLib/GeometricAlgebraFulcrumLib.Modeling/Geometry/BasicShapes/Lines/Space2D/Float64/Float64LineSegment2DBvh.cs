// =============================================================================================
//  Float64LineSegment2DBvh.cs
// ---------------------------------------------------------------------------------------------
//  A segment bounding-volume hierarchy over explicit line segments - THE obstacle-set
//  representation of the UAV trajectory pipeline - with branch-and-bound distance
//  queries (point / segment / polyline), Lipschitz max-clearance optimization, and
//  segment-clearance validation.
//
//  ROLE AND CONSUMERS (why this file is load-bearing)
//  -------------------------------------------------
//   * PolygonMazeComposer.GenerateMaze ......... the maze walls (constructor input is
//        the simplified wall list).
//   * UavTrajectoryOptimization ................ passed as `obstacles` everywhere;
//        obstacles.GetShortestDistanceToPoint(vertex) (the PH corner-blend leg sizing,
//        via PhBezierPolyCurve2D.FromPolyline); TryFindPath(start, goal, obstacles, ...).
//   * UndirectedAdjacencyGraphEuclidean2D ..... TryGetNearestPoint's clear-connection
//        filter/ranking: GetShortestDistanceToSegment(point, node).
//   * Float64Polyline2D ....................... CreateRandom / CreateFromGene /
//        IncreaseVertexAngles (GetShortestDistanceToPoint / ToSegment);
//        GetShortestDistanceTo(bvhSegments) -> TraverseAgainst (the PathMetrics
//        feasibility gate).
//   * SaveSegmentsToJson / SaveSegmentsToCsv ... external extensions (on the list
//        interface this class implements) - the maze persistence of the samples.
//
//  REPRESENTATION (n segments; all built eagerly in the constructor)
//  ----------------------------------------------------------------
//   _segments : Float64LineSegment2D[] - an immutable snapshot of the input
//   _indices  : int[] - a permutation; leaf nodes index spans of this array
//   _nodes    : List<Node> - the BVH nodes (leaf: Start/Count span into _indices;
//               internal: Left/Right children)
//  BUILD: identical construction to Float64Polyline2D.PolylineBvh (the sibling BVH):
//  leaf buckets of up to MaxLeafSize = 4 segments; internal nodes split by the
//  CENTROID MEDIAN along the bounding box's longest axis (in-place slice sort with the
//  centroid comparer of §1). Differences from the sibling: explicit segment objects
//  (vs implicit point pairs), leaf Left/Right default to 0 (vs -1 - never
//  dereferenced, IsLeaf guards), and NO best-first ordering in the pair traversal
//  (see F2).
//
//  QUERY FAMILIES
//  --------------
//   §4 cross-BVH minimum distance vs a polyline BVH (TraverseAgainst)
//   §5 point queries: shortest distance, nearest point (branch-and-bound,
//      near-child-first ordering)
//   §6 segment queries: shortest distance (x2 overloads), nearest point PAIR
//   §7 max-clearance optimization on a query segment - three algorithms:
//      ViaLoop (uniform sampling), ViaBFs (best-first / priority queue),
//      ViaDFs (depth-first) - all maximizing the 1-Lipschitz obstacle-distance
//      field d(t) along the segment (Piyavskii-Shubert-style branch and bound for
//      the BFs/DFs variants; full analysis in the reference document §7)
//   §8 segment-clearance validation (early-exit branch and bound)
//
//  HEADLINE FINDINGS (full analyses in the reference document)
//  -----------------------------------------------------------
//   F1. UNITS INCONSISTENCY IN THE MAX-CLEARANCE STOPPING RULE: ViaBFs/ViaDFs stop
//       subdividing when `intervalLen < minSegmentLength * segLen`, which simplifies
//       to the PARAMETER-space test (tB - tA) < minSegmentLength - while the ViaLoop
//       sampling resolution, the 100000 guard (segLen / minSegmentLength), and the
//       pruning slack (bestDist + minSegmentLength) all treat minSegmentLength as a
//       WORLD length. Effective BFs/DFs resolution = segLen * minSegmentLength: 10x
//       coarser than requested for a length-10 segment, 10x finer (wasted work) for
//       length 0.1. Almost certainly intended: `intervalLen < minSegmentLength`.
//   F2. DEAD BRANCH + MISLEADING COMMENT in TraverseNodePair (§4): the
//       `if (nodeB.IsLeaf)` test inside the else-arm is unreachable (the leaf-leaf
//       case has already returned, so B is provably internal there); and the comment
//       "same traversal logic as the original BVH..." is inaccurate - this pair
//       traversal is a simpler UNORDERED variant (no best-first child-pair ordering,
//       unlike PolylineBvh.TraverseNodePair), with correspondingly weaker pruning.
//   F3. FOUR COPIES of the Ericson segment-distance algorithm now exist:
//       PolylineBvh.SegmentSegmentDistSq, the private SegmentSegmentDistSq below, a
//       full INLINE copy inside GetNearestPoints (§6), and the external
//       Float64LineSegment2DUtils.GetSegmentToSegmentDistanceSquared - which
//       ValidateSegmentClearance (§8) calls INSTEAD of the local copy.
//   F4. ValidateSegmentClearance's tolerance is subtracted in SQUARED units (from
//       minClearanceSq) - dimensionally inconsistent with a length tolerance.
//   F5. lineSegment.GetBoundingBox() is recomputed up to 3x per internal node in the
//       segment traversals (§6, §8).
//   F6. ViaLoop lacks the explicit empty-BVH guard of the BFs/DFs variants (it
//       returns (p1, +infinity) anyway - via the +inf of every sample - but only by
//       accident of the sampling path).
//   F7. `throw new ArgumentException(nameof(minSegmentLength))` passes the parameter
//       NAME as the message (the recurring pattern; 2 sites here).
//
//  MAX-CLEARANCE MATHEMATICS (full development in the reference §7): the obstacle
//  distance d(t) along a query segment is 1-Lipschitz in world distance; for any
//  interval [a, b] with endpoint values dA, dB:
//      d(t) <= min(dA + (t-a)L, dB + (b-t)L) <= max(dA, dB) + (b-a)L/2
//  (since min(t-a, b-t) <= (b-a)/2) - the standard Lipschitz cone bound. ViaBFs keeps
//  intervals in a max-heap (negated priorities on a min-heap) ordered by this
//  potential and terminates globally when the best potential <= bestDist + slack.
//
//  FILE ORGANIZATION (original order kept - it was already grouped)
//  ----------------------------------------------------------------
//   §1 Nested types (centroid comparer, Node)
//   §2 Instance state and properties
//   §3 Construction, build, and structural validation
//   §4 Cross-BVH minimum distance (TraverseAgainst, SegmentSegmentDistSq,
//      TraverseNodePair)
//   §5 Point queries (GetShortestDistanceToPoint, GetNearestPointToPoint)
//   §6 Segment queries (GetShortestDistanceToSegment x2, GetNearestPoints)
//   §7 Max-clearance optimization (ViaLoop, ViaBFs, ViaDFs)
//   §8 Clearance validation (ValidateSegmentClearance)
//   §9 Output and enumeration (ToArray2D, GetEnumerator x2)
//
//  PASTE ARTIFACT: the source as pasted ends with TWO closing braces; the file-scoped
//  namespace requires only the class brace - the second is the recurring paste
//  artifact (the file would not compile as pasted).
// =============================================================================================

using System.Collections;
using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;

/// <summary>
/// An immutable bounding-volume hierarchy over a set of 2D line segments (the
/// pipeline's obstacle representation), with branch-and-bound distance queries,
/// Lipschitz max-clearance optimization on query segments, and clearance validation.
/// See the file banner for the consumers, the sibling-BVH comparison, and findings
/// F1-F7.
/// </summary>
public sealed class Float64LineSegment2DBvh :
    IReadOnlyList<Float64LineSegment2D>
{
    // =========================================================================================
    // §1. NESTED TYPES
    // =========================================================================================

    /// <summary>
    /// Orders segment indices by their CENTROID coordinate along the chosen axis -
    /// the median-split comparer of the build (identical in structure to
    /// PolylineBvh.SegmentCentroidComparer, but over explicit segment objects).
    /// </summary>
    private sealed class Float64LineSegment2DCentroidComparer(bool splitX, Float64LineSegment2D[] segments) :
        IComparer<int>
    {
        /// <summary>Compares segment indices i1, i2 by their midpoints' coordinate
        /// along the split axis.</summary>
        public int Compare(int i1, int i2)
        {
            var s1 = segments[i1];
            var s2 = segments[i2];

            var c1 = (s1.Point1 + s1.Point2) * 0.5;
            var c2 = (s2.Point1 + s2.Point2) * 0.5;

            return splitX ? c1.X.CompareTo(c2.X) : c1.Y.CompareTo(c2.Y);
        }
    }

    /// <summary>
    /// BVH node: leaf = a span [Start, Start+Count) of the _indices permutation;
    /// internal = Left/Right children with Count = 0. Box is the AABB of the node's
    /// segments. NOTE: leaf Left/Right default to 0 (not -1 as in the sibling) -
    /// never dereferenced for leaves (IsLeaf guards all traversals).
    /// </summary>
    private struct Node
    {
        /// <summary>AABB of the node's segments.</summary>
        public SimpleAabb2D Box;

        /// <summary>Start index in the _indices permutation (leaf).</summary>
        public int Start;
        /// <summary>Number of segments (leaf); 0 for internal nodes.</summary>
        public int Count;
        /// <summary>Left child index (internal).</summary>
        public int Left;
        /// <summary>Right child index (internal).</summary>
        public int Right;

        /// <summary>True iff this is a leaf node.</summary>
        public bool IsLeaf
            => Count > 0;
    }


    // =========================================================================================
    // §2. INSTANCE STATE AND PROPERTIES (all readonly - the BVH is fully immutable
    //  after construction, hence thread-safe for concurrent reads)
    // =========================================================================================

    /// <summary>The segment snapshot (verbatim order; the IReadOnlyList view).</summary>
    private readonly Float64LineSegment2D[] _segments;

    /// <summary>Permutation of segment indices; leaves span sub-ranges of this
    /// array (the median splits sort sub-ranges in place).</summary>
    private readonly int[] _indices;

    /// <summary>The BVH nodes (index 0 = root; children always have indices greater
    /// than their parent - see the ValidateBvh analysis).</summary>
    private readonly List<Node> _nodes;

    /// <summary>Maximum number of segments per leaf bucket.</summary>
    private const int MaxLeafSize = 4;
    

    /// <summary>Segment count (IReadOnlyList).</summary>
    public int Count
        => _segments.Length;

    /// <summary>The segment at the given index, in ORIGINAL input order (the
    /// IReadOnlyList view is the un-permuted snapshot - not the BVH's sorted
    /// order).</summary>
    public Float64LineSegment2D this[int index]
        => _segments[index];


    // =========================================================================================
    // §3. CONSTRUCTION, BUILD, AND STRUCTURAL VALIDATION
    // =========================================================================================

    /// <summary>
    /// Builds the BVH from a segment list (copied - an immutable snapshot; the input
    /// list may be mutated freely afterwards). No empty-input rejection: an empty
    /// list yields an EMPTY node list, and every query handles it (the documented
    /// per-family empty semantics).
    /// </summary>
    public Float64LineSegment2DBvh(IReadOnlyList<Float64LineSegment2D> segments)
    {
        _segments = segments.ToArray();
        _indices = Enumerable.Range(0, _segments.Length).ToArray();
        _nodes = [];

        BuildRecursive(0, _segments.Length);

        //ValidateBvh();
    }


    /// <summary>
    /// Recursive build over _indices[start, start+count): AABB of the span's
    /// segments; leaf if count &lt;= MaxLeafSize; otherwise centroid-median split
    /// along the box's longest axis (in-place sort of the span) and recursion on the
    /// median halves. Returns the created node's index.
    /// </summary>
    private int BuildRecursive(int start, int count)
    {
        // NOTE: only Start is initialized here - Count/Left/Right default to 0 (see
        // the Node remarks); the leaf/internal assignments below set what matters.
        var node = new Node { Start = start };

        // Inverted sentinel box, extended by both endpoints of every segment in the
        // span.
        var box = SimpleAabb2D.Create(
            (double.PositiveInfinity, double.PositiveInfinity),
            (double.NegativeInfinity, double.NegativeInfinity)
        );

        for (var i = start; i < start + count; i++)
        {
            var s = _segments[_indices[i]];
            box.Extend(s.Point1);
            box.Extend(s.Point2);
        }
        node.Box = box;

        var nodeIndex = _nodes.Count;
        _nodes.Add(node);

        if (count <= MaxLeafSize)
        {
            // Leaf: record the span (Count > 0 marks leaf-ness).
            node.Count = count;
            _nodes[nodeIndex] = node;
            return nodeIndex;
        }

        // Longest-axis split decision.
        var dx = box.Max.X - box.Min.X;
        var dy = box.Max.Y - box.Min.Y;
        var splitX = dx >= dy;

        // Median-by-centroid: sorts the span of _indices in place.
        Array.Sort(
            _indices,
            start,
            count,
            new Float64LineSegment2DCentroidComparer(splitX, _segments)
        );

        var mid = start + count / 2;

        // Children are built AFTER the parent was added, so their indices are
        // strictly greater than nodeIndex (the property ValidateBvh's defensive
        // checks below rely on - they are unreachable for this build).
        node.Left = BuildRecursive(start, mid - start);
        node.Right = BuildRecursive(mid, count - (mid - start));
        node.Count = 0;

        _nodes[nodeIndex] = node;

        //// Defensive BVH validity checks
        // (Preserved commented-out predecessors of ValidateBvh's live checks - all
        //  structurally unreachable for this build: children indices are always >
        //  parentIndex and Left != Right by construction.)
        //if (node.Left == nodeIndex || node.Right == nodeIndex)
        //    throw new InvalidOperationException(
        //        $"BVH corruption: Node {nodeIndex} has a child pointing to itself."
        //    );

        //if (node.Left < 0 || node.Right < 0 ||
        //    node.Left >= _nodes.Count || node.Right >= _nodes.Count)
        //    throw new InvalidOperationException(
        //        $"BVH corruption: Node {nodeIndex} contains invalid child indices."
        //    );

        //if (node.Left == node.Right)
        //    throw new InvalidOperationException(
        //        $"BVH corruption: Node {nodeIndex} has identical left/right children."
        //    );

        return nodeIndex;
    }

    /// <summary>
    /// Full structural self-validation of the BVH: reachability (root walk, no
    /// cycles, no disconnected nodes), AABB sanity (Min &lt;= Max), leaf bounds
    /// (positive Count within the index range), and internal-child sanity (no
    /// self-reference, distinct children). Throws InvalidOperationException with a
    /// descriptive message on any violation.
    /// </summary>
    /// <remarks>
    /// [ANALYSIS NOTE] All checks are structurally UNREACHABLE for trees produced by
    /// <see cref="BuildRecursive"/>: children indices strictly exceed their parent's
    /// (children are appended after the parent), so no self-reference, no index
    /// aliasing, and Left != Right; the build always partitions spans into
    /// non-empty halves (count &gt; MaxLeafSize =&gt; both halves &gt;= 2), so no
    /// empty/disconnected subtrees. The method is a diagnostic tool for alternative
    /// builds (and its constructor call is commented out) - a correctness net, not a
    /// live invariant. The recursion depth is the tree height (~log2(n/MaxLeafSize));
    /// the visited-array reachability check requires O(nodes) memory.
    /// </remarks>
    public void ValidateBvh()
    {
        if (_nodes.Count == 0)
            return;

        var visited = new bool[_nodes.Count];
        ValidateNode(0);

        void ValidateNode(int idx)
        {
            if (idx < 0 || idx >= _nodes.Count)
                throw new InvalidOperationException($"Invalid node index {idx}");

            if (visited[idx])
                throw new InvalidOperationException(
                    $"Cycle detected in BVH: Node {idx} visited twice."
                );
            visited[idx] = true;

            var node = _nodes[idx];

            // Check AABB sanity
            if (node.Box.Min.X > node.Box.Max.X || node.Box.Min.Y > node.Box.Max.Y)
                throw new InvalidOperationException(
                    $"Malformed AABB in node {idx}: Min > Max."
                );

            if (node.IsLeaf)
            {
                // Leaf validity
                if (node.Count <= 0)
                    throw new InvalidOperationException(
                        $"Leaf node {idx} has invalid Count={node.Count}"
                    );

                if (node.Start < 0 || node.Start + node.Count > _segments.Length)
                    throw new InvalidOperationException(
                        $"Leaf {idx} (start={node.Start}, count={node.Count}) is out of bounds."
                    );

                return;
            }

            // Internal node validity
            if (node.Left == idx || node.Right == idx)
                throw new InvalidOperationException(
                    $"Self-cycle: Node {idx} references itself."
                );

            if (node.Left == node.Right)
                throw new InvalidOperationException(
                    $"Node {idx} has identical left/right children."
                );

            // Recursively validate children
            ValidateNode(node.Left);
            ValidateNode(node.Right);
        }

        // Final check: ensure all nodes were visited
        for (var i = 0; i < _nodes.Count; i++)
        {
            if (!visited[i])
                throw new InvalidOperationException(
                    $"Disconnected BVH node detected at index {i}."
                );
        }
    }


    // =========================================================================================
    // §4. CROSS-BVH MINIMUM DISTANCE (this BVH vs a polyline's BVH)
    //
    //  Branch-and-bound over node pairs with AABB lower-bound pruning. Entry: the two
    //  roots. PRECONDITION: the polyline BVH must be non-empty (its Nodes list
    //  non-empty) - guaranteed by construction, since Float64Polyline2D requires
    //  >= 2 points => >= 1 segment => >= 1 BVH node; this method checks only ITS OWN
    //  emptiness. Used by Float64Polyline2D.GetShortestDistanceTo(bvhSegments) - the
    //  PathMetrics feasibility gate of the UAV random search.
    // =========================================================================================

    /// <summary>
    /// Computes (into <paramref name="bestSq"/>) the minimum squared segment-segment
    /// distance between this BVH's segments and the polyline's implicit segments.
    /// Initialize bestSq to +infinity (the caller does); an empty obstacle BVH leaves
    /// it untouched.
    /// </summary>
    public void TraverseAgainst(Float64Polyline2D.PolylineBvh bvhPolyline, ref double bestSq)
    {
        if (_segments.Length == 0) return;

        TraverseNodePair(0, 0, bvhPolyline, ref bestSq);
    }


    /// <summary>
    /// squared distance between two segments p1q1 and p2q2
    /// </summary>
    /// <param name="p1"></param>
    /// <param name="q1"></param>
    /// <param name="p2"></param>
    /// <param name="q2"></param>
    /// <returns></returns>
    /// <remarks>
    /// The clamped-parameter closest-point formulation (equivalent to Ericson, RTCD
    /// §5.1.9 - the full verification is in the polyline reference §6.2): interior
    /// stationary s, clamp t via tNom = b*s + f, RE-DERIVE s from the clamped t;
    /// degenerate segments (squared length &lt;= 1e-12) handled as points; parallel
    /// (denom = 0) takes s = 0 - a valid minimizer for the overlap degeneracy.
    /// [F3] This is copy #2 of four in the codebase (PolylineBvh's, this one, the
    /// inline copy in GetNearestPoints, and Float64LineSegment2DUtils').
    /// </remarks>
    private static double SegmentSegmentDistSq(LinFloat64Vector2D p1, LinFloat64Vector2D q1, LinFloat64Vector2D p2, LinFloat64Vector2D q2)
    {
        // Algorithm: compute distance between two segments in 2D via standard param formulation
        var d1 = q1 - p1; // direction of segment1
        var d2 = q2 - p2; // direction of segment2
        var r = p1 - p2;
        var a = d1.VectorDot(d1); // squared length seg1
        var e = d2.VectorDot(d2); // squared length seg2
        var f = d2.VectorDot(r);

        double s, t;
        const double eps = 1e-12;

        if (a <= eps && e <= eps)
        {
            // both segments are points
            return p1.GetDistanceSquaredToPoint(p2);
        }

        if (a <= eps)
        {
            // first is a point, project p1 onto seg2
            t = Math.Clamp(f / e, 0.0, 1.0);
            var proj = p2 + t * d2;
            return p1.GetDistanceSquaredToPoint(proj);
        }

        if (e <= eps)
        {
            // second is a point
            s = Math.Clamp(-r.VectorDot(d1) / a, 0.0, 1.0);
            var proj = p1 + s * d1;
            return proj.GetDistanceSquaredToPoint(p2);
        }

        var c = d1.VectorDot(r);
        var b = d1.VectorDot(d2);
        var denom = a * e - b * b;

        s = denom != 0.0
            ? Math.Clamp((b * f - c * e) / denom, 0.0, 1.0)
            : 0.0; // parallel; choose s = 0 arbitrarily

        // compute t for the s we have
        var tNom = b * s + f;
        if (tNom <= 0.0)
        {
            t = 0.0;
            s = Math.Clamp(-c / a, 0.0, 1.0);
        }
        else if (tNom >= e)
        {
            t = 1.0;
            s = Math.Clamp((b - c) / a, 0.0, 1.0);
        }
        else
        {
            t = tNom / e;
        }

        var c1 = p1 + s * d1;
        var c2 = p2 + t * d2;

        return c1.GetDistanceSquaredToPoint(c2);
    }

    /// <summary>
    /// The node-pair recursion of the cross-BVH distance query: prune on the AABB
    /// lower bound; brute-force exact distances at leaf-leaf pairs; otherwise expand
    /// ONE side (the internal one) against the other node unchanged.
    /// </summary>
    /// <remarks>
    /// [F2 - DEAD BRANCH + MISLEADING COMMENT] (a) In the else-arm (nodeA is a
    /// leaf), nodeB is PROVABLY internal - the leaf-leaf case returned earlier - so
    /// the `if (nodeB.IsLeaf)` test is unreachable dead code (had it run, it would
    /// recurse with a leaf's default Left = 0 - a wrong index, not the sibling's
    /// -1). (b) The comment "same traversal logic as the original BVH..." is
    /// inaccurate: unlike PolylineBvh.TraverseNodePair (which orders child pairs by
    /// lower bound - best-first, shrinking bestSq early for harder pruning), this
    /// variant expands one whole side at a time in fixed order. COVERAGE is still
    /// complete (every leaf-leaf pair passing the bound is visited - correct
    /// results); only the pruning strength is reduced. (c) The nbL/nbR locals are
    /// computed before the dead test - harmless.
    /// </remarks>
    private void TraverseNodePair(int idxSeg, int idxPoly, Float64Polyline2D.PolylineBvh other, ref double bestSq)
    {
        var nodeA = _nodes[idxSeg];
        var nodeB = other.Nodes[idxPoly];
        var lowBound = nodeA.Box.GetDistanceSquared(in nodeB.Box);

        if (lowBound >= bestSq) return;

        if (nodeA.IsLeaf && nodeB.IsLeaf)
        {
            // Exact leaf-leaf pass: every segment pair across the two leaves
            // (<= MaxLeafSize^2 = 16 Ericson evaluations).
            for (var i = nodeA.Start; i < nodeA.Start + nodeA.Count; i++)
            {
                var seg = _segments[_indices[i]];
                for (var j = nodeB.Start; j < nodeB.Start + nodeB.Count; j++)
                {
                    var segBj = other.SegIndices[j];
                    var p1 = other.Points[segBj];
                    var p2 = other.Points[segBj + 1];
                    var d2 = SegmentSegmentDistSq(seg.Point1, seg.Point2, p1, p2);

                    if (d2 < bestSq)
                        bestSq = d2;
                }
            }

            return;
        }

        // same traversal logic as the original BVH...
        // [See the remarks: NOT the same - an unordered single-side expansion.]
        if (!nodeA.IsLeaf)
        {
            // A internal (B anything): expand A's children against the whole of B.
            TraverseNodePair(nodeA.Left, idxPoly, other, ref bestSq);
            TraverseNodePair(nodeA.Right, idxPoly, other, ref bestSq);
        }
        else
        {
            // A leaf => B internal (leaf-leaf returned above). Expand B's children
            // against the leaf.
            var nbL = nodeB.Left;
            var nbR = nodeB.Right;

            // [DEAD: nodeB.IsLeaf is impossible here - see the remarks]
            if (nodeB.IsLeaf)
                TraverseNodePair(idxSeg, nodeB.Left, other, ref bestSq);
            else
            {
                TraverseNodePair(idxSeg, nbL, other, ref bestSq);
                TraverseNodePair(idxSeg, nbR, other, ref bestSq);
            }
        }
    }


    // =========================================================================================
    // §5. POINT QUERIES (branch-and-bound; near-child-first ordering; degenerate
    //  segments handled as points)
    // =========================================================================================

    /// <summary>
    /// Shortest distance from a point to the segment set (branch-and-bound over the
    /// BVH: prune on the node-box lower bound; at leaves, clamped projection onto
    /// each segment - point-segment distance; near child first for earlier
    /// pruning). +infinity for an empty BVH.
    /// </summary>
    /// <remarks>THE hot obstacle query of the pipeline: the maze-leg sizing
    /// (FromPolyline), the clear-disk radii of CreateRandom/CreateFromGene, and the
    /// max-clearance samplers all call it. Degenerate (zero-length, squared length
    /// &lt;= 1e-12) segments are treated as points. The final IsPositiveInfinity
    /// check is redundant for non-empty BVHs (the root is never pruned against an
    /// infinite best, so at least one leaf updates it) - it only normalizes the
    /// empty case.</remarks>
    public double GetShortestDistanceToPoint(LinFloat64Vector2D point)
    {
        if (_segments.Length == 0)
            return double.PositiveInfinity;

        var bestSq = double.PositiveInfinity;

        TraversePointNode(0);

        return double.IsPositiveInfinity(bestSq)
            ? double.PositiveInfinity
            : Math.Sqrt(bestSq);

        // Local recursive traversal: prune (box bound >= best), leaf (exact
        // point-segment distances), internal (near child first, each re-checked
        // against the CURRENT best).
        void TraversePointNode(int nodeIndex)
        {
            var node = _nodes[nodeIndex];
            var lowBound = node.Box.GetDistanceSquared(in point);
            if (lowBound >= bestSq) return;

            if (node.IsLeaf)
            {
                for (var i = node.Start; i < node.Start + node.Count; i++)
                {
                    var seg = _segments[_indices[i]];
                    var a = seg.Point1;
                    var b = seg.Point2;
                    var ab = b - a;
                    var abLenSq = ab.VectorDot(ab);
                    const double eps = 1e-12;
                    if (abLenSq <= eps)
                    {
                        // segment is a point
                        var d2 = point.GetDistanceSquaredToPoint(a);
                        if (d2 < bestSq)
                        {
                            bestSq = d2;
                        }
                    }
                    else
                    {
                        // Clamped projection onto the segment.
                        var t = (point - a).VectorDot(ab) / abLenSq;
                        t = Math.Clamp(t, 0.0, 1.0);
                        var proj = a + t * ab;
                        var d2 = proj.GetDistanceSquaredToPoint(point);
                        if (d2 < bestSq)
                        {
                            bestSq = d2;
                        }
                    }
                }

                return;
            }

            // Not a leaf: traverse nearer child first to improve pruning
            var left = node.Left;
            var right = node.Right;
            var dl = _nodes[left].Box.GetDistanceSquared(in point);
            var dr = _nodes[right].Box.GetDistanceSquared(in point);

            if (dl < dr)
            {
                if (dl < bestSq) TraversePointNode(left);
                if (dr < bestSq) TraversePointNode(right);
            }
            else
            {
                if (dr < bestSq) TraversePointNode(right);
                if (dl < bestSq) TraversePointNode(left);
            }
        }
    }

    /// <summary>
    /// The nearest POINT of the segment set to the query point (the clamped
    /// projection point - or a degenerate segment's endpoint), with the same
    /// branch-and-bound traversal as <see cref="GetShortestDistanceToPoint"/>.
    /// </summary>
    /// <remarks>Returns default (the zero vector) for an EMPTY BVH - callers cannot
    /// distinguish that from a genuine nearest-point-at-origin result; pair with a
    /// Count check when it matters.</remarks>
    public LinFloat64Vector2D GetNearestPointToPoint(LinFloat64Vector2D point)
    {
        if (_segments.Length == 0)
            return default;

        var bestSq = double.PositiveInfinity;
        var bestPoint = default(LinFloat64Vector2D);

        TraversePointNode(0);

        return bestPoint;

        // Same traversal as GetShortestDistanceToPoint, additionally tracking the
        // argmin point (bestPoint = the projection, or the degenerate endpoint).
        void TraversePointNode(int nodeIndex)
        {
            var node = _nodes[nodeIndex];
            var lowBound = node.Box.GetDistanceSquared(in point);
            if (lowBound >= bestSq) return;

            if (node.IsLeaf)
            {
                for (var i = node.Start; i < node.Start + node.Count; i++)
                {
                    var seg = _segments[_indices[i]];
                    var a = seg.Point1;
                    var b = seg.Point2;
                    var ab = b - a;
                    var abLenSq = ab.VectorDot(ab);
                    const double eps = 1e-12;
                    if (abLenSq <= eps)
                    {
                        // segment is a point
                        var d2 = point.GetDistanceSquaredToPoint(a);
                        if (d2 < bestSq)
                        {
                            bestSq = d2;
                            bestPoint = a;
                        }
                    }
                    else
                    {
                        var t = (point - a).VectorDot(ab) / abLenSq;
                        t = Math.Clamp(t, 0.0, 1.0);
                        var proj = a + t * ab;
                        var d2 = proj.GetDistanceSquaredToPoint(point);
                        if (d2 < bestSq)
                        {
                            bestSq = d2;
                            bestPoint = proj;
                        }
                    }
                }

                return;
            }

            // Not a leaf: traverse nearer child first
            var left = node.Left;
            var right = node.Right;
            var dl = _nodes[left].Box.GetDistanceSquared(in point);
            var dr = _nodes[right].Box.GetDistanceSquared(in point);

            if (dl < dr)
            {
                if (dl < bestSq) TraversePointNode(left);
                if (dr < bestSq) TraversePointNode(right);
            }
            else
            {
                if (dr < bestSq) TraversePointNode(right);
                if (dl < bestSq) TraversePointNode(left);
            }
        }
    }


    // =========================================================================================
    // §6. SEGMENT QUERIES
    // =========================================================================================

    /// <summary>
    /// Shortest distance from a query segment (given as endpoints) to the segment
    /// set - delegates to the segment-object overload. [The commented-out block
    /// below is its brute-force predecessor, preserved verbatim.]
    /// </summary>
    public double GetShortestDistanceToSegment(LinFloat64Vector2D p, LinFloat64Vector2D q)
    {
        //if (_segments.Length == 0)
        //    return double.PositiveInfinity;

        //var bestSq = double.PositiveInfinity;

        //foreach (var (p2, q2) in _segments)
        //{
        //    var d = SegmentSegmentDistSq(p, q, p2, q2);

        //    if (bestSq > d) bestSq = d;
        //}

        //return double.IsPositiveInfinity(bestSq)
        //    ? double.PositiveInfinity
        //    : Math.Sqrt(bestSq);

        return GetShortestDistanceToSegment(Float64LineSegment2D.Create(p, q));
    }

    /// <summary>
    /// Shortest distance from a query segment to the segment set (branch-and-bound
    /// with the query segment's AABB as the pruning box; exact Ericson distances at
    /// leaves; near child first). +infinity for an empty BVH.
    /// </summary>
    /// <remarks>
    /// [F5] lineSegment.GetBoundingBox() is recomputed at EVERY bound evaluation -
    /// once at the node and once per child (3 constructions per internal node); a
    /// hoisted local would remove the redundancy. THE hot query of the pipeline's
    /// obstacle-aware snapping (TryGetNearestPoint's filter and - with the ranking
    /// defect documented there - its ranking) and the path-connection validations of
    /// CreateRandom/CreateFromGene.
    /// </remarks>
    public double GetShortestDistanceToSegment(Float64LineSegment2D lineSegment)
    {
        if (_segments.Length == 0)
            return double.PositiveInfinity;

        var bestSq = double.PositiveInfinity;
        var p1 = lineSegment.Point1;
        var p2 = lineSegment.Point2;

        TraverseNode(0);

        return double.IsPositiveInfinity(bestSq)
            ? double.PositiveInfinity
            : Math.Sqrt(bestSq);

        void TraverseNode(int nodeIndex)
        {
            var node = _nodes[nodeIndex];
            var lowBound = node.Box.GetDistanceSquared(lineSegment.GetBoundingBox());
            if (lowBound >= bestSq) return;

            if (node.IsLeaf)
            {
                for (var i = node.Start; i < node.Start + node.Count; i++)
                {
                    var seg = _segments[_indices[i]];
                    var d2 = SegmentSegmentDistSq(p1, p2, seg.Point1, seg.Point2);
                    if (d2 < bestSq)
                        bestSq = d2;
                }

                return;
            }

            var left = node.Left;
            var right = node.Right;

            var dl = _nodes[left].Box.GetDistanceSquared(lineSegment.GetBoundingBox());
            var dr = _nodes[right].Box.GetDistanceSquared(lineSegment.GetBoundingBox());

            if (dl < dr)
            {
                if (dl < bestSq) TraverseNode(left);
                if (dr < bestSq) TraverseNode(right);
            }
            else
            {
                if (dr < bestSq) TraverseNode(right);
                if (dl < bestSq) TraverseNode(left);
            }
        }
    }

    /// <summary>
    /// The closest PAIR of points (on the query segment, on the nearest obstacle
    /// segment) - the argmin variant of
    /// <see cref="GetShortestDistanceToSegment(Float64LineSegment2D)"/>, with the
    /// full Ericson closest-point-pair computation INLINED at the leaves (copy #3 of
    /// the algorithm - see F3) to track bestA (query side) and bestB (obstacle
    /// side).
    /// </summary>
    /// <remarks>Returns (default, default) for an empty BVH; same GetBoundingBox()
    /// recomputation as F5; degenerate segment cases handled explicitly (both point /
    /// query point / obstacle point) with the closest pair on the respective side.
    /// [The variable naming in the degenerate branches follows the original: "this
    /// segment" = the QUERY segment p1p2, "other segment" = the obstacle.]
    /// </remarks>
    public (LinFloat64Vector2D, LinFloat64Vector2D) GetNearestPoints(Float64LineSegment2D lineSegment)
    {
        if (_segments.Length == 0)
            return (default, default);

        var bestSq = double.PositiveInfinity;
        LinFloat64Vector2D bestA = default, bestB = default;
        var p1 = lineSegment.Point1;
        var p2 = lineSegment.Point2;

        TraverseNode(0);
        return (bestA, bestB);

        void TraverseNode(int nodeIndex)
        {
            var node = _nodes[nodeIndex];
            var lowBound = node.Box.GetDistanceSquared(lineSegment.GetBoundingBox());
            if (lowBound >= bestSq) return;

            if (node.IsLeaf)
            {
                for (var i = node.Start; i < node.Start + node.Count; i++)
                {
                    var seg = _segments[_indices[i]];

                    // Compute the closest points on two segments
                    // [INLINE copy of the Ericson formulation - see the method remarks]
                    var d1 = p2 - p1;
                    var d2 = seg.Point2 - seg.Point1;
                    var r = p1 - seg.Point1;

                    var a = d1.VectorDot(d1);
                    var e = d2.VectorDot(d2);
                    var f = d2.VectorDot(r);

                    const double eps = 1e-12;
                    double s, t;

                    if (a <= eps && e <= eps)
                    {
                        // both degenerate
                        var d2Sq = p1.GetDistanceSquaredToPoint(seg.Point1);
                        if (d2Sq < bestSq)
                        {
                            bestSq = d2Sq;
                            bestA = p1;
                            bestB = seg.Point1;
                        }
                        continue;
                    }

                    if (a <= eps)
                    {
                        // this segment is a point
                        t = Math.Clamp(f / e, 0.0, 1.0);
                        var c2 = seg.Point1 + t * d2;
                        var d2Sq = p1.GetDistanceSquaredToPoint(c2);
                        if (d2Sq < bestSq)
                        {
                            bestSq = d2Sq;
                            bestA = p1;
                            bestB = c2;
                        }
                        continue;
                    }

                    if (e <= eps)
                    {
                        // other segment is a point
                        s = Math.Clamp(-r.VectorDot(d1) / a, 0.0, 1.0);
                        var c1 = p1 + s * d1;
                        var d2Sq = c1.GetDistanceSquaredToPoint(seg.Point1);
                        if (d2Sq < bestSq)
                        {
                            bestSq = d2Sq;
                            bestA = c1;
                            bestB = seg.Point1;
                        }
                        continue;
                    }

                    var c = d1.VectorDot(r);
                    var b = d1.VectorDot(d2);
                    var denom = a * e - b * b;

                    s = denom != 0.0
                        ? Math.Clamp((b * f - c * e) / denom, 0.0, 1.0)
                        : 0.0;

                    var tNom = b * s + f;
                    if (tNom <= 0.0)
                    {
                        t = 0.0;
                        s = Math.Clamp(-c / a, 0.0, 1.0);
                    }
                    else if (tNom >= e)
                    {
                        t = 1.0;
                        s = Math.Clamp((b - c) / a, 0.0, 1.0);
                    }
                    else
                    {
                        t = tNom / e;
                    }

                    var c1Final = p1 + s * d1;
                    var c2Final = seg.Point1 + t * d2;
                    var distSq = c1Final.GetDistanceSquaredToPoint(c2Final);

                    if (distSq < bestSq)
                    {
                        bestSq = distSq;
                        bestA = c1Final;
                        bestB = c2Final;
                    }
                }

                return;
            }

            var left = node.Left;
            var right = node.Right;

            var dl = _nodes[left].Box.GetDistanceSquared(lineSegment.GetBoundingBox());
            var dr = _nodes[right].Box.GetDistanceSquared(lineSegment.GetBoundingBox());

            if (dl < dr)
            {
                if (dl < bestSq) TraverseNode(left);
                if (dr < bestSq) TraverseNode(right);
            }
            else
            {
                if (dr < bestSq) TraverseNode(right);
                if (dl < bestSq) TraverseNode(left);
            }
        }
    }
    

    // =========================================================================================
    // §7. MAX-CLEARANCE OPTIMIZATION (three algorithms)
    //
    //  PROBLEM: given a query segment p(t) = p1 + t*dir, t in [0, 1], find the point
    //  maximizing the obstacle-distance field d(t) = dist(p(t), this BVH). d is
    //  1-LIPSCHITZ in world distance (|d(t) - d(s)| <= |p(t) - p(s)| = |t-s|*segLen),
    //  giving the interval bound (proved in the reference §7):
    //      d(t) <= min(dA + (t-a)L, dB + (b-t)L) <= max(dA, dB) + (b-a)L/2
    //  for t in [a, b] (because min(t-a, b-t) <= (b-a)/2). The BFs/DFs variants are
    //  Piyavskii-Shubert-style branch and bound on this cone bound; ViaLoop is plain
    //  uniform sampling. All three: degenerate short segments return the MIDPOINT
    //  clearance; the count guard (segLen / minSegmentLength > 100000) rejects
    //  over-fine thresholds [F7: parameter name as message].
    //
    //  [F1 - UNITS BUG, applies to ViaBFs/ViaDFs] The stopping rule
    //      intervalLen < minSegmentLength * segLen
    //  simplifies to the PARAMETER-space test (tB - tA) < minSegmentLength, while
    //  everything else treats minSegmentLength as a WORLD length: ViaLoop's sample
    //  count, the 100000 guard, the pruning slack (bestDist + minSegmentLength), and
    //  the BFs potentials are all world-units. Effective BFs/DFs resolution =
    //  segLen * minSegmentLength - e.g. segLen = 10, delta = 1e-3 gives 1e-2 (10x
    //  coarser than requested); segLen = 0.1 gives 1e-4 (10x finer - wasted work).
    //  Intended (almost certainly): `intervalLen < minSegmentLength`.
    // =========================================================================================

    /// <summary>
    /// Max-clearance via UNIFORM SAMPLING: n = 1 + ceil(segLen / minSegmentLength)
    /// evenly spaced points (both endpoints included - the initial best is p1 and
    /// the loop covers t = 1), each evaluated with
    /// <see cref="GetShortestDistanceToPoint"/>; returns the best sample.
    /// </summary>
    /// <remarks>
    /// [F6] No explicit empty-BVH guard (unlike the BFs/DFs variants): an empty BVH
    /// yields +inf for every sample, so dBest stays +inf and (p1, +inf) is returned
    /// - consistent with the other variants' explicit empty result, but only by
    /// accident of the sampling path. Resolution is WORLD-space (spacing ~
    /// minSegmentLength) - the correct interpretation of the parameter. Cost: n
    /// point-distance queries.
    /// </remarks>
    public (LinFloat64Vector2D Point, double Distance) GetPointWithMaxClearanceViaLoop(Float64LineSegment2D lineSegment, double minSegmentLength)
    {
        // Debug-only validation of the threshold (release accepts NaN/negative).
        Debug.Assert(minSegmentLength.IsFinite() && minSegmentLength.IsPositive());

        var p1 = lineSegment.Point1;
        var p2 = lineSegment.Point2;
        var dir = p2 - p1;
        var segLen = Math.Sqrt(dir.VectorDot(dir));
        
        // Degenerate/short segment: the midpoint's clearance.
        if (segLen <= minSegmentLength)
        {
            var p = (p1 + p2) / 2;
            
            return (p, GetShortestDistanceToPoint(p));
        }

        var count = (segLen / minSegmentLength);

        // Over-fine threshold guard (world-space ratio; also recomputed below as the
        // ceiling for n - minor duplication). [F7: name-as-message exception.]
        if (count > 100000)
            throw new ArgumentException(nameof(minSegmentLength));

        // Uniform grid over t in [0, 1], n points inclusive.
        var n = 1 + (segLen / minSegmentLength).CeilingToInt32();
        var tValues = 0d.GetLinearRange(1d, n).ToArray();
        var dBest = GetShortestDistanceToPoint(p1);
        var pBest = p1;

        // Interior samples INCLUDING t = 1 (tValues[n-1] = 1 - the endpoint p2).
        for (var i = 1; i < n; i++)
        {
            var t = tValues[i];
            var p = p1 + t * dir;

            var d = GetShortestDistanceToPoint(p);

            if (dBest < d)
            {
                dBest = d;
                pBest = p;
            }
        }

        return (pBest, dBest);
    }

    /// <summary>
    /// Finds the point on the given <paramref name="lineSegment"/> that has the maximum distance 
    /// from the nearest obstacle in the BVH (Maximal Clearance) using a Best-First Search.
    /// </summary>
    /// <param name="lineSegment">The input segment to scan.</param>
    /// <param name="minSegmentLength">The precision threshold for the search (default 1e-6).</param>
    /// <returns>A tuple containing the point with max clearance and the distance value.</returns>
    /// <remarks>
    /// ADDITIONAL NOTES: Piyavskii-Shubert-style branch and bound. Intervals
    /// (tA, tB, dA, dB) live in a PRIORITY QUEUE with NEGATED theoretical-max
    /// priorities (a min-heap simulating a max-heap); the potential of an interval is
    /// the Lipschitz cone bound max(dA, dB) + intervalLen/2 (§7 banner). Per pop:
    /// GLOBAL TERMINATION when the best remaining potential &lt;= bestDist + slack
    /// (heap order guarantees every remaining interval is no better - the returned
    /// DISTANCE is then within the world-space slack of the true maximum); skip
    /// intervals below the resolution [F1 - parameter-space test]; otherwise evaluate
    /// the midpoint, update the best, and enqueue the promising halves (pot &gt;
    /// bestDist). Empty BVH: (Point1, +inf). Termination: the parameter length
    /// halves per level, so depth ~ log2(1/minSegmentLength).
    /// </remarks>
    public (LinFloat64Vector2D Point, double Distance) GetPointWithMaxClearanceViaBFs(Float64LineSegment2D lineSegment, double minSegmentLength)
    {
        Debug.Assert(minSegmentLength.IsFinite() && minSegmentLength.IsPositive());

        if (_segments.Length == 0)
            return (lineSegment.Point1, double.PositiveInfinity);

        var p1 = lineSegment.Point1;
        var p2 = lineSegment.Point2;
        var dir = p2 - p1;
        var segLen = Math.Sqrt(dir.VectorDot(dir));
        
        // Degenerate/short segment: the midpoint's clearance.
        if (segLen <= minSegmentLength)
        {
            var p = (p1 + p2) / 2;
            
            return (p, GetShortestDistanceToPoint(p));
        }

        var count = (segLen / minSegmentLength);

        // [F1-related: this world-space guard does not actually bound the BFs work,
        //  which is governed by the PARAMETER depth log2(1/minSegmentLength) - the
        //  guard is calibrated for the Loop variant's sample count.]
        if (count > 100000)
            throw new ArgumentException(nameof(minSegmentLength));

        // Get clearance at endpoints
        var d1 = GetShortestDistanceToPoint(p1);
        var d2 = GetShortestDistanceToPoint(p2);

        // Initialize Best Known Solution
        var bestDist = d1;
        var bestPoint = p1;

        if (d2 > bestDist)
        {
            bestDist = d2;
            bestPoint = p2;
        }

        // --- Priority Queue (Best-First Search) Implementation ---

        // Element: (tStart, tEnd, distStart, distEnd)
        // Priority: Negative Theoretical Max Clearance (to simulate Max-Heap with Min-Heap)
        var pq = new PriorityQueue<(double tA, double tB, double dA, double dB), double>();

        // Calculate initial potential max for the whole segment.
        // The factor 0.5 is the standard safe Lipschitz bound (K=1) for distance fields.
        // [Full interval [0, 1]: intervalLen = segLen, so the bound is
        //  max(d1, d2) + segLen/2 - the §7 cone bound.]
        var initialTheoreticalMax = Math.Max(d1, d2) + segLen * 0.5;
        pq.Enqueue((0.0, 1.0, d1, d2), -initialTheoreticalMax); // Note the negative priority

        while (pq.Count > 0)
        {
            if (!pq.TryDequeue(out var node, out var priority))
                break;

            // Recover positive max potential
            var currentMaxPotential = -priority;

            // GLOBAL PRUNING:
            // Since this is the best possible interval in the queue, if its potential
            // is worse than what we already found, we can terminate the search.
            // [World-space slack minSegmentLength; heap order makes this a valid
            //  global termination: trueMax <= bestDist + minSegmentLength (down to
            //  the resolution effect of the skipped small intervals).]
            if (currentMaxPotential <= bestDist + minSegmentLength)
                break;

            var (tA, tB, dA, dB) = node;
            var tLen = tB - tA;
            var intervalLen = segLen * tLen;

            // Relative stopping condition for current interval
            // [F1: parameter-space test - (tB - tA) < minSegmentLength; the world
            //  resolution is segLen * minSegmentLength. Intended:
            //  `intervalLen < minSegmentLength`.]
            if (intervalLen < minSegmentLength * segLen)
                continue;

            // Calculate Midpoint
            var tMid = 0.5 * (tA + tB);
            var pMid = p1 + tMid * dir;

            // The heaviest calculation
            var dMid = GetShortestDistanceToPoint(pMid);

            // Update Global Best
            if (dMid > bestDist)
            {
                bestDist = dMid;
                bestPoint = pMid;
            }

            // Calculate potential for child intervals
            var subIntervalLen = intervalLen * 0.5;

            // Left Child: [tA, tMid]
            var potLeft = Math.Max(dA, dMid) + subIntervalLen * 0.5;

            // Only enqueue if its potential is promising
            if (potLeft > bestDist)
            {
                pq.Enqueue((tA, tMid, dA, dMid), -potLeft);
            }

            // Right Child: [tMid, tB]
            var potRight = Math.Max(dMid, dB) + subIntervalLen * 0.5;

            // Only enqueue if its potential is promising
            if (potRight > bestDist)
            {
                pq.Enqueue((tMid, tB, dMid, dB), -potRight);
            }
        }

        return (bestPoint, bestDist);
    }

    /// <summary>
    /// Finds the point on the given <paramref name="lineSegment"/> that has the maximum distance 
    /// from the nearest obstacle in the BVH (Maximal Clearance) using a Depth-First Search.
    /// </summary>
    /// <param name="lineSegment">The input segment to scan.</param>
    /// <param name="minSegmentLength">The precision threshold for the search (default 1e-6).</param>
    /// <returns>A tuple containing the point with max clearance and the distance value.</returns>
    /// <remarks>
    /// ADDITIONAL NOTES: the same Lipschitz branch and bound as ViaBFs, but with an
    /// explicit LIFO STACK instead of a priority queue - no global termination (every
    /// promising interval is eventually expanded), per-interval pruning with the
    /// +slack margin (the inline comment "slightly more conservative" refers to this
    /// slack, which the BFs enqueue filter lacks), and higher-clearance-half-first
    /// exploration order (the higher-d half is pushed LAST so it pops FIRST -
    /// reaching good bestDist values early strengthens later pruning). Same F1
    /// parameter-space stopping rule; same empty/short-segment handling; stack depth
    /// bounded by the parameter resolution.
    /// </remarks>
    public (LinFloat64Vector2D Point, double Distance) GetPointWithMaxClearanceViaDFs(Float64LineSegment2D lineSegment, double minSegmentLength)
    {
        Debug.Assert(minSegmentLength.IsFinite() && minSegmentLength.IsPositive());

        if (_segments.Length == 0)
            return (lineSegment.Point1, double.PositiveInfinity);

        var p1 = lineSegment.Point1;
        var p2 = lineSegment.Point2;
        var dir = p2 - p1;
        var segLen = Math.Sqrt(dir.VectorDot(dir));
        
        // Degenerate/short segment: the midpoint's clearance.
        if (segLen <= minSegmentLength)
        {
            var p = (p1 + p2) / 2;
            
            return (p, GetShortestDistanceToPoint(p));
        }

        var count = (segLen / minSegmentLength);

        if (count > 100000)
            throw new ArgumentException(nameof(minSegmentLength));

        // Endpoint clearances seed the best.
        var d1 = GetShortestDistanceToPoint(p1);
        var d2 = GetShortestDistanceToPoint(p2);

        var bestDist = d1;
        var bestPoint = p1;

        if (d2 > bestDist)
        {
            bestDist = d2;
            bestPoint = p2;
        }

        var stack = new Stack<(double tA, double tB, double dA, double dB)>();
        stack.Push((0.0, 1.0, d1, d2));

        while (stack.Count > 0)
        {
            var (tA, tB, dA, dB) = stack.Pop();
            var tLen = tB - tA;
            var intervalLen = segLen * tLen;

            // Relative stopping condition
            // [F1: parameter-space test - see the §7 banner.]
            if (intervalLen < minSegmentLength * segLen)
                continue;

            // Lipschitz pruning — slightly more conservative
            // [The +minSegmentLength slack vs BFs's bare `potLeft > bestDist`
            //  enqueue filter.]
            var theoreticalMax = Math.Max(dA, dB) + intervalLen * 0.5;
            if (theoreticalMax <= bestDist + minSegmentLength)
                continue;

            var tMid = 0.5 * (tA + tB);
            var pMid = p1 + tMid * dir;
            var dMid = GetShortestDistanceToPoint(pMid);

            if (dMid > bestDist)
            {
                bestDist = dMid;
                bestPoint = pMid;
            }

            // Explore higher-clearance half first
            // (pushed LAST so it pops FIRST).
            if (dA > dB)
            {
                stack.Push((tMid, tB, dMid, dB));
                stack.Push((tA, tMid, dA, dMid));
            }
            else
            {
                stack.Push((tA, tMid, dA, dMid));
                stack.Push((tMid, tB, dMid, dB));
            }
        }

        return (bestPoint, bestDist);
    }


    // =========================================================================================
    // §8. CLEARANCE VALIDATION
    // =========================================================================================

    /// <summary>
    /// Check that every point on segment s is at least minClearance away from
    /// every obstacle segment. Uses the exact segment-segment closest-point
    /// calculation (distance >= minClearance).
    /// </summary>
    /// <param name="s"></param>
    /// <param name="minClearance"></param>
    /// <param name="tolerance"></param>
    /// <returns></returns>
    /// <remarks>
    /// ADDITIONAL NOTES: early-exit branch-and-bound - prune a subtree when its box
    /// is at squared distance >= minClearance^2 - tolerance from the query segment's
    /// box; at leaves, exact segment-segment distances (via the EXTERNAL
    /// Float64LineSegment2DUtils.GetSegmentToSegmentDistanceSquared - NOT the local
    /// SegmentSegmentDistSq; copy #4 of the algorithm, see F3), failing fast on the
    /// first violation; near child first. Empty BVH: vacuously clear (true).
    /// [F4 - SQUARED-UNITS TOLERANCE] the tolerance is subtracted from minClearanceSq
    /// (a squared quantity): the effective threshold is
    /// sqrt(minClearance^2 - tolerance), not minClearance - tolerance - for a
    /// length-semantics tolerance the subtraction should be applied before squaring,
    /// or the threshold compared as (d2 vs minClearanceSq) with tolerance handled in
    /// length units. With the default DefaultTolerance (~1e-12) the effect is
    /// negligible; it matters for caller-supplied tolerances.
    /// </remarks>
    public bool ValidateSegmentClearance(Float64LineSegment2D s, double minClearance, double tolerance = Float64Utils.DefaultTolerance)
    {
        if (_segments.Length == 0)
            return true;

        var minClearanceSq = minClearance * minClearance;
        var lineBox = s.GetBoundingBox();

        return TraverseNode(0);

        // Local recursive traversal: bool-returning (false = violation found, stops
        // the whole search); [F5: GetBoundingBox NOT recomputed here - lineBox is
        // hoisted, unlike the §6 traversals].
        bool TraverseNode(int nodeIndex)
        {
            var node = _nodes[nodeIndex];
            var lowBound = node.Box.GetDistanceSquared(lineBox);

            // Skip this branch if its box is farther than the clearance threshold
            if (lowBound >= minClearanceSq - tolerance)
                return true;

            if (node.IsLeaf)
            {
                for (var i = node.Start; i < node.Start + node.Count; i++)
                {
                    var obs = _segments[_indices[i]];
                    var d2 = Float64LineSegment2DUtils.GetSegmentToSegmentDistanceSquared(
                        s.Point1, s.Point2, obs.Point1, obs.Point2
                    );

                    if (d2 < minClearanceSq - tolerance)
                        return false; // early exit — clearance violated
                }

                return true;
            }

            // Recurse into children; stop early if a violation is found
            var left = node.Left;
            var right = node.Right;

            var dl = _nodes[left].Box.GetDistanceSquared(lineBox);
            var dr = _nodes[right].Box.GetDistanceSquared(lineBox);

            if (dl < dr)
            {
                if (!TraverseNode(left)) return false;
                if (!TraverseNode(right)) return false;
            }
            else
            {
                if (!TraverseNode(right)) return false;
                if (!TraverseNode(left)) return false;
            }

            return true;
        }
    }


    // =========================================================================================
    // §9. OUTPUT AND ENUMERATION
    // =========================================================================================

    /// <summary>
    /// The segments as an n x 4 array: one row per segment (x1, y1, x2, y2) - the
    /// flat format consumed by the drawing board's DrawLines (the maze rendering of
    /// the samples).
    /// </summary>
    public double[,] ToArray2D()
    {
        var array = new double[_segments.Length, 4];

        for (var i = 0; i < _segments.Length; i++)
        {
            var ((sx1, sy1), (sx2, sy2)) = _segments[i];

            array[i, 0] = sx1;
            array[i, 1] = sy1;
            array[i, 2] = sx2;
            array[i, 3] = sy2;
        }

        return array;
    }


    /// <summary>Enumerates the segments in ORIGINAL input order (IReadOnlyList
    /// support - not the BVH's sorted order).</summary>
    public IEnumerator<Float64LineSegment2D> GetEnumerator()
    {
        return ((IEnumerable<Float64LineSegment2D>)_segments).GetEnumerator();
    }

    /// <summary>Non-generic enumeration support (delegates to the generic
    /// enumerator).</summary>
    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}