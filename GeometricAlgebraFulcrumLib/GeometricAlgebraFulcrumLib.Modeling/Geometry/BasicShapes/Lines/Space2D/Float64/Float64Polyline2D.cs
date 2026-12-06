// =============================================================================================
//  Float64Polyline2D.cs
// ---------------------------------------------------------------------------------------------
//  An immutable, arc-length-parameterized 2D polyline with precomputed vertex tangents,
//  cumulative lengths, a lazily built segment BVH, and a family of geometric queries
//  (distance, intersection, self-intersection, area, circle intersection) plus
//  randomized/gene-based path construction and obstacle-aware corner rounding. One of
//  the most heavily consumed geometry types in the project:
//
//  CROSS-FILE CONSUMERS
//  --------------------
//   * PhBezierCurve2D / PhBezierPolyCurve2D: loop gates (HasSelfIntersection - the
//     BRUTE-FORCE path, see D1's scope correction below), RemoveShortSegments
//     (tessellation cleanup), GetShortestDistanceTo (obstacle distances),
//     tessellation outputs (this type).
//   * BezierCurve2D refit validation: GetArea(polyline, minSegmentLength) - the area
//     signature (hand-verified 0.5 on the samples' triangle/trapezoid case).
//   * UndirectedAStarPathFinderEuclidean2D: SimplifyPolyline (an EXTENSION method -
//     NOT in this file; see the completion note in the reference document).
//   * UavTrajectoryOptimization: GetVertexPoint/TangentVector (end constraints),
//     CreateRandom (search incumbent), CreateFromGene (gene decode), GetMetrics
//     (PathMetrics), Length; the maze persistence (SaveSegmentsToJson/Csv) lives on
//     the OBSTACLE BVH type, not here.
//   * PhCurve2DSamples: GetArea examples (verified value 0.5).
//
//  REPRESENTATION (n points, n-1 segments; all precomputed in the constructor)
//  ---------------------------------------------------------------------------
//   _pointArray         : the vertices (verbatim; IsClosed iff point[0] == point[^1]
//                         by EXACT equality)
//   _tangentArray       : SMOOTHED UNIT vertex tangents - endpoints take their single
//                         adjacent segment direction; interior vertices take the
//                         normalized sum of the two adjacent UNIT segment directions
//                         (the direction-angle bisector), zero-guarded
//   _segmentLengthArray : |p[i+1] - p[i]| per segment
//   _cumLengthArray     : prefix sums, c[0] = 0, c[i] = sum of first i lengths
//   Length              : total = c[n-1]
//  The polyline is ARC-LENGTH PARAMETERIZED on [0, Length]: GetPoint(s) is the exact
//  piecewise-linear position; GetTangentVector(s) linearly INTERPOLATES the vertex
//  tangents (non-unit in general - see D6); the Bvh (§1) indexes the implicit
//  segments (segment i = points[i] -> points[i+1]).
//
//  HEADLINE DEFECTS AND CORRECTIONS (full analyses in the reference document)
//  ------------------------------------------------------------------------
//   D1. BVH SELF-INTERSECTION TRAVERSALS MISS SAME-SUBTREE PAIRS (§1.7): the
//       (idxA == idxB) branch recurses only into (Left, Right); (Left, Left) and
//       (Right, Right) are never visited, so crossings between non-adjacent segments
//       in the SAME subtree are never tested (verified 5-segment counterexample).
//       SCOPE (correcting the previous revision of this file's documentation):
//       this affects ONLY GetSelfIntersections (§14, the collecting variant).
//       HasSelfIntersection (§14) is the O(n^2) BRUTE FORCE - its BVH call is
//       UNREACHABLE dead code below an unconditional return - and THAT is what the
//       PH pipeline's HasLoops gates use. The pipeline gates are therefore NOT
//       D1-affected; they are brute-force-correct for OPEN polylines (with a
//       closed-polyline false-positive caveat - see D1b).
//   D1b. The brute-force HasSelfIntersection tests ALL pairs (i, j >= i+2) with no
//        wraparound skip: for CLOSED polylines the first and last segments share the
//        closing vertex, so a closed polyline can false-positive (if the external
//        GetSegmentIntersectionParameters predicate reports endpoint touching).
//   D2. BVH leaf loops skip the wraparound pair (segment 0, last segment)
//       asymmetrically and unconditionally: closed polylines are not actually
//        protected (the reverse order is unskipped), and OPEN polylines risk false
//       negatives. With TrySegmentSegmentIntersection's semantics now known (§19:
//       touching = true), the skip is needed for closed polylines - but only in the
//       BVH path (GetSelfIntersections).
//   D3. CreateRandom (§11): the fallback branch and the final endpoint fallthrough
//       emit segments that are NOT clearance-validated; the UAV pipeline uses the
//       result as its (never re-validated) search incumbent.
//   D4. CreateFromGene (§11): after the disk-coverage TRUNCATION, the local
//       lastPoint is NOT updated to the new list end - all subsequent connection
//       validations (fallback check, endpoint early-exit) test segments from a point
//       that is NO LONGER ON THE PATH, while the actually emitted segments
//       (from the truncated list's last point) go unvalidated.
//   D5. CreateFromGene (§11): the gene branch adds its polar sample WITHOUT any
//       connection validation (contrast CreateRandom's rejection loop) - only the
//       sample point itself is clear-disk-guaranteed, and only if gene[j] is in
//       [0, 1] (r = maxRadius * gene[j] is UNCLAMPED - genes outside [0,1] place
//       points outside the clear disk). The UAV caller's post-hoc metric filter
//       (min obstacle distance >= 0.1) compensates. Additional design quirk: gene
//       pairs are consumed ONLY by vertices reaching the gene branch - skipped
//       vertices (fallback/truncation) do not consume theirs, so the gene-to-vertex
//       assignment SHIFTS with execution (a non-positional encoding).
//   D6. GetTangentVector's doc says "unit" but the vertex-tangent lerp is not
//       (norm dips to cos(theta/2) at mid-segment); GetUnitTangentVector is the
//       unit variant; GetAccelerationVector differentiates the non-unit field
//       (piecewise-exact nonetheless - reference §4).
//
//  FILE ORGANIZATION (grouping map: the original tail interleaved RemoveShortSegments
//  and GetArea INSIDE the intersection-query family; those two are moved after the
//  family so the six intersection queries are contiguous. Everything else keeps the
//  original order. All code verbatim.)
//  ----------------------------------------------------------------
//   §1  Nested PolylineBvh (segment BVH: distance + intersection traversals)
//   §2  VertexData record
//   §3  PathMetrics (path + obstacle metrics bundle)
//   §4  Instance state and properties
//   §5  Constructor and vertex-tangent precomputation
//   §6  Arc-length mapping helpers
//   §7  Evaluation (point, tangent, unit tangent, acceleration)
//   §8  Vertex queries and angle queries
//   §9  Segment access
//   §10 Mapping, reversal, sub-polylines, splitting
//   §11 Randomized construction (CreateRandom, CreateFromGene) + corner rounding
//       (IncreaseVertexAngles)
//   §12 Clipper2 conversion, metrics, enumeration (ToClipper2Path64, GetMetrics,
//       GetEnumerator x2)
//   §13 Intersection queries (HasSelfIntersection, GetSelfIntersections,
//       HasIntersectionWith, GetIntersectionsWith, HasIntersectionWithSegment,
//       GetIntersectionsWithSegment)
//   §14 Short-segment removal (RemoveShortSegments)
//   §15 Area computation (GetArea; the commented-out GetArea2 preserved)
//   §16 Distance queries (GetShortestDistanceTo x4)
//   §17 Circle intersections and low-level helpers (GetPointsAtDistance,
//       GetPointSegmentDistSq, GetCircleSegmentIntersections; a commented-out
//       extension preserved)
//   §18 Segment-segment intersection predicate (TrySegmentSegmentIntersection)
//   §19 Output helpers (ToArray2D, ToString)
// =============================================================================================

using Clipper2Lib;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.AffineMaps.Space2D;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Extensions;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using System.Collections;
using System.Text;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64
{
    /// <summary>
    /// An immutable 2D polyline over <see cref="LinFloat64Vector2D"/> points with
    /// arc-length parameterization, smoothed vertex tangents, a lazy segment BVH
    /// powering distance/intersection queries, Clipper2-based area computation, and
    /// randomized/gene-based obstacle-aware construction. See the file banner for the
    /// representation, consumers, and defects D1-D6.
    /// </summary>
    public sealed class Float64Polyline2D :
        IReadOnlyList<LinFloat64Vector2D>
    {
        // =========================================================================================
        // §1. NESTED PolylineBvh - SEGMENT BOUNDING VOLUME HIERARCHY
        //
        //  A binary BVH over the polyline's IMPLICIT segments (segment i = points[i] ->
        //  points[i+1]): leaf buckets of up to MaxLeafSize = 4 segments; internal nodes
        //  split by the CENTROID MEDIAN along the bounding box's longest axis. Supports:
        //    * min segment-segment DISTANCE between two polylines (branch-and-bound,
        //      best-first pair ordering) - used by GetShortestDistanceTo (§16)
        //    * SELF-intersection collection - §1.7 (defects D1/D2 - used ONLY by
        //      GetSelfIntersections; HasSelfIntersection is the brute force, §13)
        //    * polyline-polyline intersection tests/collection - §1.8
        //    * polyline-vs-single-segment queries - §1.9
        //  Pruning predicate: AABB lower-bound distance (min-distance traversals) or
        //  AABB overlap (intersection traversals). The segment-segment predicate used
        //  by all intersection traversals is TrySegmentSegmentIntersection (§18):
        //  proper and touching intersections reported; COLLINEAR OVERLAP not reported.
        // =========================================================================================

        /// <summary>
        /// Segment BVH over the polyline's implicit segments. Built lazily by the
        /// <see cref="Bvh"/> property; shares the point array (no copy).
        /// </summary>
        public sealed class PolylineBvh
        {
            // -------------------------------------------------------------------------------------
            // §1.1. MEDIAN-SPLIT COMPARER - orders segment indices by their CENTROID
            //  coordinate along the chosen axis; used by Array.Sort on SegIndices slices
            //  to realize the build's median split (the median segment lands at
            //  start + count/2, giving balanced-ish subtrees).
            // -------------------------------------------------------------------------------------

            /// <summary>
            /// comparer used for median split (centroid along chosen axis) - works on implicit segments
            /// </summary>
            /// <param name="points"></param>
            /// <param name="splitX"></param>
            private sealed class SegmentCentroidComparer(IReadOnlyList<LinFloat64Vector2D> points, bool splitX) :
                IComparer<int>
            {
                /// <summary>Compares segment indices ia and ib by their midpoints'
                /// coordinate along the split axis (segment i = points[i] ->
                /// points[i+1]).</summary>
                public int Compare(int ia, int ib)
                {
                    var pa1 = points[ia];
                    var pa2 = points[ia + 1];
                    var pb1 = points[ib];
                    var pb2 = points[ib + 1];

                    var ca = (pa1 + pa2) * 0.5;
                    var cb = (pb1 + pb2) * 0.5;

                    return splitX ? ca.X.CompareTo(cb.X) : ca.Y.CompareTo(cb.Y);
                }
            }


            // -------------------------------------------------------------------------------------
            // §1.2. SEGMENT-SEGMENT SQUARED DISTANCE
            //
            //  The clamped-parameter closest-point formulation (equivalent to Ericson,
            //  "Real-Time Collision Detection", section 5.1.9 - formulas verified in the
            //  reference document §6.2): minimize |p1 + s d1 - (p2 + t d2)|^2 over
            //  s, t in [0, 1] by solving for the interior stationary point, clamping t
            //  to the box, and RE-DERIVING s from the clamped t (the standard
            //  clamp-and-recompute pattern). Degenerate segments (squared length <=
            //  1e-12, i.e. length <= 1e-6) are handled as points; the parallel case
            //  (denom = 0) takes s = 0 and proceeds through the same clamping - the
            //  result is A valid closest pair (any minimizer for the overlapping
            //  degeneracy).
            // -------------------------------------------------------------------------------------

            /// <summary>
            /// squared distance between two segments p1q1 and p2q2
            /// </summary>
            /// <param name="p1"></param>
            /// <param name="q1"></param>
            /// <param name="p2"></param>
            /// <param name="q2"></param>
            /// <returns></returns>
            internal static double SegmentSegmentDistSq(LinFloat64Vector2D p1, LinFloat64Vector2D q1, LinFloat64Vector2D p2, LinFloat64Vector2D q2)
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
                    // (closest parameter on seg1 to p2: s = clamp(d1.(p2-p1)/a) =
                    //  clamp(-r.d1 / a).)
                    s = Math.Clamp(-r.VectorDot(d1) / a, 0.0, 1.0);
                    var proj = p1 + s * d1;
                    return proj.GetDistanceSquaredToPoint(p2);
                }

                var c = d1.VectorDot(r);
                var b = d1.VectorDot(d2);
                // denom = |d1 x d2|^2 (>= 0); zero iff parallel.
                var denom = a * e - b * b;

                // Interior stationary s (parallel: s = 0 arbitrarily).
                s = denom != 0.0
                    ? Math.Clamp((b * f - c * e) / denom, 0.0, 1.0)
                    : 0.0; // parallel; choose s = 0 arbitrarily

                // compute t for the s we have
                // (t = (b s + f) / e, then clamp t and RE-DERIVE s from the clamped t:
                //  t = 0 -> s = clamp(-c/a); t = 1 -> s = clamp((b-c)/a).)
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


            // -------------------------------------------------------------------------------------
            // §1.3. NODE STRUCTURE - Leaf: Count > 0, Start indexes SegIndices[start,
            //  start+count). Internal: Count = 0 with child indices Left/Right. Box is
            //  the AABB of the node's segments (internal: union of the children's).
            // -------------------------------------------------------------------------------------

            /// <summary>
            /// BVH Node 
            /// </summary>& builder (operates on implicit segments: segment i = points[i] -> points[i+1]) --------
            internal struct Node
            {
                /// <summary>AABB of the node's segments.</summary>
                public SimpleAabb2D Box;

                /// <summary>Start index in the SegIndices permutation (leaf).</summary>
                public int Start;   // start index in _segIndices array
                /// <summary>Number of segments (leaf); 0 for internal nodes.</summary>
                public int Count;   // number of segments (if leaf)
                /// <summary>Left child index (internal).</summary>
                public int Left;    // child index (if internal)
                /// <summary>Right child index (internal).</summary>
                public int Right;    // child index (if internal)

                /// <summary>True iff this is a leaf node.</summary>
                public bool IsLeaf
                    => Count > 0;
            }


            /// <summary>Maximum number of segments per leaf bucket.</summary>
            private const int MaxLeafSize = 4;

            /// <summary>
            /// reference to polyline points
            /// </summary>
            internal readonly IReadOnlyList<LinFloat64Vector2D> Points;

            /// <summary>
            /// permutation of segment indices used by nodes;
            /// each index refers to segment [i, i+1]
            /// </summary>
            internal readonly int[] SegIndices;
            private readonly int _segmentCount;
            internal readonly List<Node> Nodes;

            /// <summary>
            /// Builds the BVH over the given points (segment i = points[i] ->
            /// points[i+1]); the point list is referenced, not copied.
            /// </summary>
            internal PolylineBvh(IReadOnlyList<LinFloat64Vector2D> points)
            {
                Points = points ?? throw new ArgumentNullException(nameof(points));

                _segmentCount = Math.Max(0, points.Count - 1);
                SegIndices = new int[_segmentCount];
                for (var i = 0; i < _segmentCount; ++i) SegIndices[i] = i;

                Nodes = [];

                Build();
            }

            // -------------------------------------------------------------------------------------
            // §1.4. BUILD (recursive median-centroid split along the longest axis)
            // -------------------------------------------------------------------------------------

            private void Build()
            {
                Nodes.Clear();
                if (_segmentCount == 0) return;

                BuildRecursive(0, _segmentCount);
            }

            /// <summary>
            /// Builds the subtree over SegIndices[start, start+count): computes the
            /// node's AABB; leaf if count &lt;= MaxLeafSize; otherwise sorts the slice by
            /// segment centroid along the box's LONGEST axis and recurses on the median
            /// halves (left gets count/2, right gets the remainder).
            /// </summary>
            private int BuildRecursive(int start, int count)
            {
                var node = new Node
                {
                    Start = start,
                    Count = 0,
                    Left = -1,
                    Right = -1
                };

                // compute bounding box for segments [start, start+count)
                // (inverted sentinel box, extended by both endpoints of every segment)
                var box = SimpleAabb2D.Create(
                    (double.PositiveInfinity, double.PositiveInfinity),
                    (double.NegativeInfinity, double.NegativeInfinity)
                );

                for (var i = start; i < start + count; ++i)
                {
                    var segIdx = SegIndices[i];
                    var p = Points[segIdx];
                    var q = Points[segIdx + 1];
                    box.Extend(p);
                    box.Extend(q);
                }
                node.Box = box;

                var nodeIndex = Nodes.Count;
                Nodes.Add(node); // placeholder

                if (count <= MaxLeafSize)
                {
                    // Leaf: record the segment span.
                    node = Nodes[nodeIndex];
                    node.Count = count;
                    node.Start = start;
                    Nodes[nodeIndex] = node;
                    return nodeIndex;
                }

                // split by longest axis median
                var dx = box.Max.X - box.Min.X;
                var dy = box.Max.Y - box.Min.Y;
                var splitX = dx >= dy;

                var mid = start + count / 2;

                // median-by-centroid using Array.Sort on _segIndices slice with comparer
                // (sorts the sub-range [start, start+count) of SegIndices in place)
                Array.Sort(SegIndices, start, count, new SegmentCentroidComparer(Points, splitX));

                var leftChild = BuildRecursive(start, mid - start);
                var rightChild = BuildRecursive(mid, start + count - mid);

                node = Nodes[nodeIndex];
                node.Count = 0; // internal
                node.Left = leftChild;
                node.Right = rightChild;
                Nodes[nodeIndex] = node;

                // update parent's box to encompass children (should already be encompassed)
                // (Defensive re-derivation: the union of the children's boxes equals the
                //  box computed above, since the children partition the same segments.)
                var combined = Nodes[leftChild].Box;
                combined.Extend(Nodes[rightChild].Box.Min);
                combined.Extend(Nodes[rightChild].Box.Max);
                node.Box = combined;
                Nodes[nodeIndex] = node;

                return nodeIndex;
            }


            // -------------------------------------------------------------------------------------
            // §1.6. MIN-DISTANCE TRAVERSAL (this vs another polyline)
            //
            //  Branch-and-bound over node pairs: prune when the AABB lower-bound distance
            //  >= the running best; at leaf-leaf pairs, brute-force segment-segment
            //  distances; at internal pairs, visit child pairs in increasing
            //  lower-bound order (best-first) so bestSq shrinks early and later pairs
            //  prune against the UPDATED bound. The four-pair branch allocates and sorts
            //  a small array per internal-internal node (GC pressure - noted in the
            //  reference, §6.3).
            // -------------------------------------------------------------------------------------

            /// <summary>
            /// Computes (into <paramref name="bestSq"/>) the minimum squared
            /// segment-segment distance between this polyline and
            /// <paramref name="other"/>. Initialize bestSq to +infinity (callers do).
            /// </summary>
            internal void TraverseAgainst(PolylineBvh other, ref double bestSq)
            {
                if (_segmentCount == 0 || other._segmentCount == 0)
                    return;

                TraverseNodePair(0, 0, other, ref bestSq);
            }

            /// <summary>
            /// Pairwise traversal with prune
            /// </summary>
            /// <param name="idxA"></param>
            /// <param name="idxB"></param>
            /// <param name="other"></param>
            /// <param name="bestSq"></param>
            private void TraverseNodePair(int idxA, int idxB, PolylineBvh other, ref double bestSq)
            {
                var nodeA = Nodes[idxA];
                var nodeB = other.Nodes[idxB];

                // AABB lower bound prunes this whole pair.
                var lowBound = nodeA.Box.GetDistanceSquared(in nodeB.Box);
                if (lowBound >= bestSq) return; // prune

                if (nodeA.IsLeaf && nodeB.IsLeaf)
                {
                    // exact checks (iterate segment indices and compute segment-segment distances on-the-fly)
                    for (var i = nodeA.Start; i < nodeA.Start + nodeA.Count; ++i)
                    {
                        var segAi = SegIndices[i];
                        var aP1 = Points[segAi];
                        var aP2 = Points[segAi + 1];

                        for (var j = nodeB.Start; j < nodeB.Start + nodeB.Count; ++j)
                        {
                            var segBj = other.SegIndices[j];
                            var bP1 = other.Points[segBj];
                            var bP2 = other.Points[segBj + 1];

                            var d2 = SegmentSegmentDistSq(aP1, aP2, bP1, bP2);
                            if (d2 < bestSq) bestSq = d2;
                        }
                    }
                    return;
                }

                // Not both leaves: choose which to expand to get better pruning order.
                // We get the child pairs and their lower bounds, visit smaller bound first.
                if (!nodeA.IsLeaf && !nodeB.IsLeaf)
                {
                    // four combos: A.left vs B.left, A.left vs B.right, A.right vs B.left, A.right vs B.right
                    // (Best-first: sort the four pairs by lower bound; each pair is
                    //  re-checked against the CURRENT bestSq, which earlier pairs may
                    //  have shrunk.)
                    int aL = nodeA.Left, aR = nodeA.Right, bL = nodeB.Left, bR = nodeB.Right;
                    var node = Nodes[aL];
                    var otherNode = other.Nodes[bL];
                    var otherNode1 = other.Nodes[bR];
                    var node1 = Nodes[aR];
                    var pairs = new (int aIdx, int bIdx, double lb)[]
                    {
                (aL, bL, node.Box.GetDistanceSquared(in otherNode.Box)),
                (aL, bR, node.Box.GetDistanceSquared(in otherNode1.Box)),
                (aR, bL, node1.Box.GetDistanceSquared(in otherNode.Box)),
                (aR, bR, node1.Box.GetDistanceSquared(in otherNode1.Box))
                    };

                    Array.Sort(pairs, (x, y) => x.lb.CompareTo(y.lb));

                    foreach (var p in pairs)
                    {
                        if (p.lb >= bestSq) continue;
                        TraverseNodePair(p.aIdx, p.bIdx, other, ref bestSq);
                    }
                }
                else if (!nodeA.IsLeaf) // node A internal, node B leaf
                {
                    // Visit A's children in increasing lower-bound order against the leaf.
                    int aL = nodeA.Left, aR = nodeA.Right;
                    var node = Nodes[aL];
                    var lbL = node.Box.GetDistanceSquared(in nodeB.Box);
                    var node1 = Nodes[aR];
                    var lbR = node1.Box.GetDistanceSquared(in nodeB.Box);
                    if (lbL < lbR)
                    {
                        if (lbL < bestSq) TraverseNodePair(aL, idxB, other, ref bestSq);
                        if (lbR < bestSq) TraverseNodePair(aR, idxB, other, ref bestSq);
                    }
                    else
                    {
                        if (lbR < bestSq) TraverseNodePair(aR, idxB, other, ref bestSq);
                        if (lbL < bestSq) TraverseNodePair(aL, idxB, other, ref bestSq);
                    }
                }
                else // node A leaf, node B internal
                {
                    // Visit B's children in increasing lower-bound order against the leaf.
                    int bL = nodeB.Left, bR = nodeB.Right;
                    var otherNode = other.Nodes[bL];
                    var lbL = nodeA.Box.GetDistanceSquared(in otherNode.Box);
                    var node = other.Nodes[bR];
                    var lbR = nodeA.Box.GetDistanceSquared(in node.Box);
                    if (lbL < lbR)
                    {
                        if (lbL < bestSq) TraverseNodePair(idxA, bL, other, ref bestSq);
                        if (lbR < bestSq) TraverseNodePair(idxA, bR, other, ref bestSq);
                    }
                    else
                    {
                        if (lbR < bestSq) TraverseNodePair(idxA, bR, other, ref bestSq);
                        if (lbL < bestSq) TraverseNodePair(idxA, bL, other, ref bestSq);
                    }
                }
            }


            // -------------------------------------------------------------------------------------
            // §1.7. BVH SELF-INTERSECTION TRAVERSALS (single polyline against itself)
            //
            //  Entry: (root, root) - the idxA == idxB guard exists to avoid the redundant
            //  double traversal of (A, B) and (B, A). [DEFECT D1] The guard branch
            //  recurses ONLY into (Left, Right): the (Left, Left) and (Right, Right)
            //  self-pairs are NEVER visited, so a crossing between two non-adjacent
            //  segments placed in the SAME subtree by the median split is never tested.
            //  Correct only when the root is a leaf (segment count <= MaxLeafSize = 4).
            //  Affects BOTH variants below; USED ONLY by GetSelfIntersections (§13) -
            //  HasSelfIntersection is the brute force (its BVH call is dead code).
            //  Fix: also recurse into (nodeA.Left, nodeA.Left) and
            //  (nodeA.Right, nodeA.Right).
            //
            //  [DEFECT D2] The leaf loops skip the ordered pair (segment 0, last
            //  segment) as "wraparound adjacency" WITHOUT testing closure and in ONE
            //  order only: closed polylines are not actually protected when both orders
            //  are enumerated, and OPEN polylines risk false negatives (a genuine
            //  first/last-segment crossing in the skipped order). With
            //  TrySegmentSegmentIntersection (§18) reporting endpoint TOUCHING as an
            //  intersection, the skip is needed for closed polylines - symmetrically
            //  and conditionally.
            // -------------------------------------------------------------------------------------

            /// <summary>
            /// Recursive node-pair test for self-intersection: returns true at the first
            /// found intersection between non-adjacent segments. [Defects D1/D2 - see
            /// the section banner.]
            /// </summary>
            internal static bool TraverseNodePairForHasSelfIntersection(int idxA, int idxB, PolylineBvh bvh)
            {
                var nodeA = bvh.Nodes[idxA];
                var nodeB = bvh.Nodes[idxB];

                // Skip non-overlapping bounding boxes
                if (!nodeA.Box.Overlaps(nodeB.Box))
                    return false;

                // --- Leaf vs Leaf case ---
                if (nodeA.IsLeaf && nodeB.IsLeaf)
                {
                    for (var i = nodeA.Start; i < nodeA.Start + nodeA.Count; ++i)
                    {
                        var segAi = bvh.SegIndices[i];
                        var aP1 = bvh.Points[segAi];
                        var aP2 = bvh.Points[segAi + 1];

                        for (var j = nodeB.Start; j < nodeB.Start + nodeB.Count; ++j)
                        {
                            var segBj = bvh.SegIndices[j];
                            var bP1 = bvh.Points[segBj];
                            var bP2 = bvh.Points[segBj + 1];

                            // ✅ Skip adjacent or identical segments
                            // (identical index i == j has |diff| = 0; consecutive
                            //  segments share a vertex, |diff| = 1.)
                            if (Math.Abs(segAi - segBj) <= 1)
                                continue;

                            // Also skip wraparound adjacency in closed polylines
                            // [D2: asymmetric and unconditional - see the banner]
                            if (segAi == 0 && segBj == bvh.Points.Count - 2)
                                continue;

                            if (TrySegmentSegmentIntersection(aP1, aP2, bP1, bP2, out _))
                                return true; // Found first self-intersection
                        }
                    }

                    return false;
                }

                // --- Recursive descent ---
                if (!nodeA.IsLeaf && !nodeB.IsLeaf)
                {
                    // Avoid redundant double-traversal (A,B) and (B,A)
                    if (idxA == idxB)
                    {
                        // only traverse children combinations once
                        // [D1: (L, L) and (R, R) are MISSING here - see the banner]
                        return TraverseNodePairForHasSelfIntersection(nodeA.Left, nodeA.Right, bvh);
                    }

                    // Both internal nodes: recurse into all combinations
                    return
                        TraverseNodePairForHasSelfIntersection(nodeA.Left, nodeB.Left, bvh) ||
                        TraverseNodePairForHasSelfIntersection(nodeA.Left, nodeB.Right, bvh) ||
                        TraverseNodePairForHasSelfIntersection(nodeA.Right, nodeB.Left, bvh) ||
                        TraverseNodePairForHasSelfIntersection(nodeA.Right, nodeB.Right, bvh);
                }

                if (!nodeA.IsLeaf)
                {
                    return
                        TraverseNodePairForHasSelfIntersection(nodeA.Left, idxB, bvh) ||
                        TraverseNodePairForHasSelfIntersection(nodeA.Right, idxB, bvh);
                }

                return
                    TraverseNodePairForHasSelfIntersection(idxA, nodeB.Left, bvh) ||
                    TraverseNodePairForHasSelfIntersection(idxA, nodeB.Right, bvh);
            }

            /// <summary>
            /// Collecting variant of the self-intersection traversal: appends every
            /// distinct (1e-12-deduplicated) intersection point to
            /// <paramref name="results"/>. [Same defects D1/D2 as the boolean variant -
            /// see the §1.7 banner. This is the traversal ACTUALLY used by
            /// GetSelfIntersections (§13).]
            /// </summary>
            internal static void TraverseNodePairForSelfIntersections(
    int idxA, int idxB,
    PolylineBvh bvh,
    List<LinFloat64Vector2D> results)
            {
                var nodeA = bvh.Nodes[idxA];
                var nodeB = bvh.Nodes[idxB];

                // Skip if bounding boxes do not overlap
                if (!nodeA.Box.Overlaps(nodeB.Box))
                    return;

                // --- Leaf vs Leaf case ---
                if (nodeA.IsLeaf && nodeB.IsLeaf)
                {
                    for (var i = nodeA.Start; i < nodeA.Start + nodeA.Count; ++i)
                    {
                        var segAi = bvh.SegIndices[i];
                        var aP1 = bvh.Points[segAi];
                        var aP2 = bvh.Points[segAi + 1];

                        for (var j = nodeB.Start; j < nodeB.Start + nodeB.Count; ++j)
                        {
                            var segBj = bvh.SegIndices[j];
                            var bP1 = bvh.Points[segBj];
                            var bP2 = bvh.Points[segBj + 1];

                            // Skip same or adjacent segments (shared vertex)
                            if (Math.Abs(segAi - segBj) <= 1)
                                continue;

                            // Skip wrap-around adjacency in closed polylines
                            // [D2: asymmetric and unconditional - see the §1.7 banner]
                            if (segAi == 0 && segBj == bvh.Points.Count - 2)
                                continue;

                            if (TrySegmentSegmentIntersection(aP1, aP2, bP1, bP2, out var pt))
                            {
                                // Avoid duplicates (within tolerance)
                                if (!results.Any(p => p.GetDistanceToPoint(pt) < 1e-12))
                                    results.Add(pt);
                            }
                        }
                    }

                    return;
                }

                // --- Internal traversal ---
                if (!nodeA.IsLeaf && !nodeB.IsLeaf)
                {
                    if (idxA == idxB)
                    {
                        // [D1: (L, L) and (R, R) are MISSING here - see the §1.7 banner]
                        TraverseNodePairForSelfIntersections(nodeA.Left, nodeA.Right, bvh, results);
                    }
                    else
                    {
                        TraverseNodePairForSelfIntersections(nodeA.Left, nodeB.Left, bvh, results);
                        TraverseNodePairForSelfIntersections(nodeA.Left, nodeB.Right, bvh, results);
                        TraverseNodePairForSelfIntersections(nodeA.Right, nodeB.Left, bvh, results);
                        TraverseNodePairForSelfIntersections(nodeA.Right, nodeB.Right, bvh, results);
                    }

                    return;
                }

                if (!nodeA.IsLeaf)
                {
                    TraverseNodePairForSelfIntersections(nodeA.Left, idxB, bvh, results);
                    TraverseNodePairForSelfIntersections(nodeA.Right, idxB, bvh, results);
                }
                else
                {
                    TraverseNodePairForSelfIntersections(idxA, nodeB.Left, bvh, results);
                    TraverseNodePairForSelfIntersections(idxA, nodeB.Right, bvh, results);
                }
            }

            // -------------------------------------------------------------------------------------
            // §1.8. POLYLINE-POLYLINE INTERSECTION TRAVERSALS (two DISTINCT BVHs -
            //  no self-pair case, hence no D1/D2 concerns here)
            // -------------------------------------------------------------------------------------

            /// <summary>
            /// Collects all intersection points between two polylines' BVHs
            /// (AABB-overlap pruning; brute force at leaf-leaf pairs; no adjacency
            /// skips - all segment pairs are foreign to each other).
            /// </summary>
            internal static void TraverseNodePairForIntersections(int idxA, int idxB, PolylineBvh bvhA, PolylineBvh bvhB, List<LinFloat64Vector2D> results)
            {
                var nodeA = bvhA.Nodes[idxA];
                var nodeB = bvhB.Nodes[idxB];

                // prune if bounding boxes do not overlap
                if (!nodeA.Box.Overlaps(nodeB.Box))
                    return;

                if (nodeA.IsLeaf && nodeB.IsLeaf)
                {
                    // brute-force check inside leaf nodes
                    for (var i = nodeA.Start; i < nodeA.Start + nodeA.Count; ++i)
                    {
                        var segAi = bvhA.SegIndices[i];
                        var aP1 = bvhA.Points[segAi];
                        var aP2 = bvhA.Points[segAi + 1];

                        for (var j = nodeB.Start; j < nodeB.Start + nodeB.Count; ++j)
                        {
                            var segBj = bvhB.SegIndices[j];
                            var bP1 = bvhB.Points[segBj];
                            var bP2 = bvhB.Points[segBj + 1];

                            if (TrySegmentSegmentIntersection(aP1, aP2, bP1, bP2, out var p))
                                results.Add(p);
                        }
                    }
                    return;
                }

                // recursive traversal
                if (!nodeA.IsLeaf && !nodeB.IsLeaf)
                {
                    TraverseNodePairForIntersections(nodeA.Left, nodeB.Left, bvhA, bvhB, results);
                    TraverseNodePairForIntersections(nodeA.Left, nodeB.Right, bvhA, bvhB, results);
                    TraverseNodePairForIntersections(nodeA.Right, nodeB.Left, bvhA, bvhB, results);
                    TraverseNodePairForIntersections(nodeA.Right, nodeB.Right, bvhA, bvhB, results);
                }
                else if (!nodeA.IsLeaf)
                {
                    TraverseNodePairForIntersections(nodeA.Left, idxB, bvhA, bvhB, results);
                    TraverseNodePairForIntersections(nodeA.Right, idxB, bvhA, bvhB, results);
                }
                else // nodeB internal
                {
                    TraverseNodePairForIntersections(idxA, nodeB.Left, bvhA, bvhB, results);
                    TraverseNodePairForIntersections(idxA, nodeB.Right, bvhA, bvhB, results);
                }
            }

            /// <summary>
            /// Early-exit boolean variant of the two-polyline intersection traversal
            /// (returns at the first hit).
            /// </summary>
            internal static bool TraverseNodePairForHasIntersection(int idxA, int idxB, PolylineBvh bvhA, PolylineBvh bvhB)
            {
                var nodeA = bvhA.Nodes[idxA];
                var nodeB = bvhB.Nodes[idxB];

                // prune if bounding boxes do not overlap
                if (!nodeA.Box.Overlaps(nodeB.Box))
                    return false;

                if (nodeA.IsLeaf && nodeB.IsLeaf)
                {
                    // brute-force check inside leaf nodes
                    for (var i = nodeA.Start; i < nodeA.Start + nodeA.Count; ++i)
                    {
                        var segAi = bvhA.SegIndices[i];
                        var aP1 = bvhA.Points[segAi];
                        var aP2 = bvhA.Points[segAi + 1];

                        for (var j = nodeB.Start; j < nodeB.Start + nodeB.Count; ++j)
                        {
                            var segBj = bvhB.SegIndices[j];
                            var bP1 = bvhB.Points[segBj];
                            var bP2 = bvhB.Points[segBj + 1];

                            if (TrySegmentSegmentIntersection(aP1, aP2, bP1, bP2, out _))
                                return true; // stop at first hit
                        }
                    }
                    return false;
                }

                // recursive traversal
                if (!nodeA.IsLeaf && !nodeB.IsLeaf)
                {
                    return TraverseNodePairForHasIntersection(nodeA.Left, nodeB.Left, bvhA, bvhB) || TraverseNodePairForHasIntersection(nodeA.Left, nodeB.Right, bvhA, bvhB) || TraverseNodePairForHasIntersection(nodeA.Right, nodeB.Left, bvhA, bvhB) || TraverseNodePairForHasIntersection(nodeA.Right, nodeB.Right, bvhA, bvhB);
                }
                else if (!nodeA.IsLeaf)
                {
                    return TraverseNodePairForHasIntersection(nodeA.Left, idxB, bvhA, bvhB) || TraverseNodePairForHasIntersection(nodeA.Right, idxB, bvhA, bvhB);
                }
                else // nodeB internal
                {
                    return TraverseNodePairForHasIntersection(idxA, nodeB.Left, bvhA, bvhB) || TraverseNodePairForHasIntersection(idxA, nodeB.Right, bvhA, bvhB);
                }
            }

            // -------------------------------------------------------------------------------------
            // §1.9. POLYLINE-VS-SINGLE-SEGMENT TRAVERSALS (the segment's AABB is
            //  precomputed by the caller)
            // -------------------------------------------------------------------------------------

            /// <summary>
            /// Early-exit test of one segment against a polyline's BVH
            /// (AABB-overlap pruning against the precomputed segment box).
            /// </summary>
            internal static bool TraversePolylineAgainstSegmentForHasIntersection(
                int idx,
                PolylineBvh bvhPoly,
                LinFloat64Vector2D segP1,
                LinFloat64Vector2D segP2,
                SimpleAabb2D segBox)
            {
                var node = bvhPoly.Nodes[idx];

                if (!node.Box.Overlaps(segBox))
                    return false;

                if (node.IsLeaf)
                {
                    for (var i = node.Start; i < node.Start + node.Count; ++i)
                    {
                        var segIdx = bvhPoly.SegIndices[i];
                        var p1 = bvhPoly.Points[segIdx];
                        var p2 = bvhPoly.Points[segIdx + 1];

                        if (TrySegmentSegmentIntersection(segP1, segP2, p1, p2, out _))
                            return true;
                    }
                    return false;
                }

                return
                    TraversePolylineAgainstSegmentForHasIntersection(node.Left, bvhPoly, segP1, segP2, segBox) ||
                    TraversePolylineAgainstSegmentForHasIntersection(node.Right, bvhPoly, segP1, segP2, segBox);
            }

            /// <summary>
            /// Collecting variant of the polyline-vs-segment query (all intersection
            /// points appended).
            /// </summary>
            internal static void TraversePolylineAgainstSegment(
                int idx,
                PolylineBvh bvhPoly,
                LinFloat64Vector2D segP1,
                LinFloat64Vector2D segP2,
                SimpleAabb2D segBox,
                List<LinFloat64Vector2D> results)
            {
                var node = bvhPoly.Nodes[idx];

                // prune if bounding boxes do not overlap
                if (!node.Box.Overlaps(segBox))
                    return;

                if (node.IsLeaf)
                {
                    // check all segments in this leaf
                    for (var i = node.Start; i < node.Start + node.Count; ++i)
                    {
                        var segIdx = bvhPoly.SegIndices[i];
                        var p1 = bvhPoly.Points[segIdx];
                        var p2 = bvhPoly.Points[segIdx + 1];

                        if (TrySegmentSegmentIntersection(segP1, segP2, p1, p2, out var inter))
                            results.Add(inter);
                    }
                }
                else
                {
                    TraversePolylineAgainstSegment(node.Left, bvhPoly, segP1, segP2, segBox, results);
                    TraversePolylineAgainstSegment(node.Right, bvhPoly, segP1, segP2, segBox, results);
                }
            }

        }

        // =========================================================================================
        // §2. VERTEXDATA RECORD - per-vertex bundle (index, point, smoothed unit tangent,
        //  cumulative arc length at the vertex). Built by GetVertexData; consumed by the
        //  UAV pipeline's end-constraint extraction.
        // =========================================================================================

        /// <summary>
        /// Immutable per-vertex data bundle of a polyline vertex.
        /// </summary>
        public sealed record VertexData
        {
            /// <summary>Vertex index in the polyline.</summary>
            public int Index { get; }

            /// <summary>Vertex position.</summary>
            public LinFloat64Vector2D Point { get; }

            /// <summary>Smoothed UNIT vertex tangent (§5; zero at degenerate vertices).</summary>
            public LinFloat64Vector2D Tangent { get; }

            /// <summary>Cumulative arc length from the polyline start to this vertex.</summary>
            public double CumulativeLength { get; }


            internal VertexData(int index, LinFloat64Vector2D point, LinFloat64Vector2D tangent, double cumLength)
            {
                Index = index;
                Point = point;
                Tangent = tangent;
                CumulativeLength = cumLength;
            }
        }

        // =========================================================================================
        // §3. PATHMETRICS - path + obstacle metrics bundle: the return type of
        //  GetMetrics(obstacles) (§12) and the evaluation object of the UAV random-search
        //  stage (Length objective + GetMinObstacleDistance feasibility gate).
        // =========================================================================================

        /// <summary>
        /// Metrics bundle for a path evaluated against an obstacle set: point count,
        /// length, minimum obstacle distance, and maximum vertex angle.
        /// </summary>
        public sealed class PathMetrics
        {
            /// <summary>The evaluated path.</summary>
            public Float64Polyline2D Path { get; }

            /// <summary>The obstacle set the metrics are computed against.</summary>
            public Float64LineSegment2DBvh Obstacles { get; }

            /// <summary>Vertex count of the path.</summary>
            public int PointCount 
                => Path.Count;

            /// <summary>Total arc length of the path (the random-search objective).</summary>
            public double Length 
                => Path.Length;


            internal PathMetrics(Float64Polyline2D path, Float64LineSegment2DBvh obstacles)
            {
                Path = path;
                Obstacles = obstacles;
            }


            /// <summary>Minimum distance between the path and the obstacle set
            /// (cross-BVH; the random-search feasibility gate).</summary>
            public double GetMinObstacleDistance()
            {
                return Path.GetShortestDistanceTo(Obstacles);
            }

            /// <summary>
            /// Maximum TURNING (deflection) angle over the interior vertices, in radians.
            /// [ANALYSIS NOTE] Max over GetVertexTangentAngles() - an EMPTY sequence for
            /// 2-point paths (no interior vertices) - LINQ Max then throws
            /// InvalidOperationException.
            /// </summary>
            public double GetMaxVertexAngleRadians()
            {
                return Path
                    .GetVertexTangentAngles()
                    .Max(a => a.RadiansValue);
            }
            
            /// <summary>Degree variant of <see cref="GetMaxVertexAngleRadians"/> (same
            /// empty-sequence throw).</summary>
            public double GetMaxVertexAngleDegrees()
            {
                return Path
                    .GetVertexTangentAngles()
                    .Max(a => a.DegreesValue);
            }


            /// <summary>Human-readable metrics summary.</summary>
            public override string ToString()
            {
                return new StringBuilder()
                    .AppendLine($"Point count: {PointCount}")
                    .AppendLine($"Length: {Length:G}")
                    .AppendLine($"Min obstacle distance: {GetMinObstacleDistance():G}")
                    .AppendLine($"Max vertex angle: {GetMaxVertexAngleDegrees():G} degrees")
                    .AppendLine()
                    .ToString();
            }
        }


        // =========================================================================================
        // §4. INSTANCE STATE AND PROPERTIES
        // =========================================================================================

        /// <summary>The polyline vertices (verbatim order; shared with the lazy BVH).</summary>
        private readonly LinFloat64Vector2D[] _pointArray;

        /// <summary>Smoothed vertex tangents (one per vertex; §5 for the formula).</summary>
        private readonly LinFloat64Vector2D[] _tangentArray;

        /// <summary>Per-segment lengths |p[i+1] - p[i]|.</summary>
        private readonly double[] _segmentLengthArray;

        /// <summary>Cumulative lengths: c[0] = 0, c[i] = sum of the first i segment
        /// lengths (the arc-length knot vector of the binary search).</summary>
        private readonly double[] _cumLengthArray;


        /// <summary>True iff the first and last points are EXACTLY equal (tolerance-free
        /// detection - near-coincident endpoints leave the polyline open).</summary>
        public bool IsClosed { get; }

        /// <summary>Number of implicit segments (point count - 1).</summary>
        public int SegmentCount 
            => _pointArray.Length - 1;

        /// <summary>Number of vertices (IReadOnlyList).</summary>
        public int Count
            => _pointArray.Length;

        /// <summary>The vertex at the given index (IReadOnlyList indexer).</summary>
        public LinFloat64Vector2D this[int index]
            => _pointArray[index];

        /// <summary>Total arc length.</summary>
        public double Length { get; }

        /// <summary>
        /// The segment BVH (§1), built lazily ONCE on first access and cached
        /// (field-backed; the initialization race is benign - idempotent value).
        /// </summary>
        public PolylineBvh Bvh
        {
            get
            {
                field ??= new PolylineBvh(_pointArray);

                return field;
            }
        }


        // =========================================================================================
        // §5. CONSTRUCTOR AND VERTEX-TANGENT PRECOMPUTATION
        //
        //  Vertex tangent formula (ComputeVertexTangent):
        //    * first vertex:  normalize(p1 - p0)                (outgoing segment dir)
        //    * last vertex:   normalize(p[^1] - p[^2])          (incoming segment dir)
        //    * interior i:    normalize( u_{i-1} + u_i ),  u_k = unit segment direction
        //      - the bisector of the two adjacent segment DIRECTIONS (independent of
        //        the segment lengths)
        //    * every norm is zero-guarded: a degenerate (zero-length) direction yields
        //      the ZERO tangent (which then propagates into the §7 interpolations).
        // =========================================================================================

        /// <summary>Params-array constructor (delegates to the IEnumerable
        /// constructor).</summary>
        public Float64Polyline2D(params LinFloat64Vector2D[] pointList)
            : this((IEnumerable<LinFloat64Vector2D>)pointList)
        {
        }

        /// <summary>
        /// Main constructor: copies the points, requires at least 2, detects closure by
        /// EXACT first/last equality, and precomputes the tangent, segment-length and
        /// cumulative-length arrays in one pass.
        /// </summary>
        /// <exception cref="InvalidOperationException">Thrown when fewer than 2 points
        /// are supplied (parameterless message).</exception>
        public Float64Polyline2D(IEnumerable<LinFloat64Vector2D> pointList)
        {
            _pointArray = pointList.ToArray();

            if (_pointArray.Length < 2)
                throw new InvalidOperationException();

            IsClosed = _pointArray[0].Equals(_pointArray[^1]);

            _tangentArray = new LinFloat64Vector2D[_pointArray.Length];
            _tangentArray[0] = ComputeVertexTangent(_pointArray, 0);

            _segmentLengthArray = new double[_pointArray.Length - 1];

            _cumLengthArray = new double[_pointArray.Length];
            _cumLengthArray[0] = 0;

            var length = 0d;
            var p0 = _pointArray[0];
            for (var i = 1; i < _pointArray.Length; i++)
            {
                var p1 = _pointArray[i];
                var segmentLength = p1.GetDistanceToPoint(p0);
                length += segmentLength;

                _segmentLengthArray[i - 1] = segmentLength;
                _cumLengthArray[i] = length;
                _tangentArray[i] = ComputeVertexTangent(_pointArray, i);

                p0 = p1;
            }

            Length = length;
        }


        /// <summary>
        /// The smoothed vertex tangent at the given index (see the §5 banner for the
        /// formula and the zero-guard behavior).
        /// </summary>
        private static LinFloat64Vector2D ComputeVertexTangent(LinFloat64Vector2D[] pointArray, int index)
        {
            if (index == 0)
            {
                // First vertex: outgoing segment direction.
                var tangent = pointArray[1] - pointArray[0];
                var tangentNorm = tangent.L2Norm();

                return tangentNorm.IsNearZero()
                    ? LinFloat64Vector2D.Zero
                    : tangent / tangentNorm;
            }

            if (index == pointArray.Length - 1)
            {
                // Last vertex: incoming segment direction.
                var tangent = pointArray[^1] - pointArray[^2];
                var tangentNorm = tangent.L2Norm();

                return tangentNorm.IsNearZero()
                    ? LinFloat64Vector2D.Zero
                    : tangent / tangentNorm;
            }

            {
                // Interior vertex: normalized sum of the two adjacent UNIT segment
                // directions (the direction bisector).
                var tangent1 = pointArray[index + 1] - pointArray[index];
                var tangent2 = pointArray[index] - pointArray[index - 1];

                var norm1 = tangent1.L2Norm();
                var norm2 = tangent2.L2Norm();

                tangent1 = norm1.IsNearZero() ? LinFloat64Vector2D.Zero : tangent1 / norm1;
                tangent2 = norm2.IsNearZero() ? LinFloat64Vector2D.Zero : tangent2 / norm2;

                var tangent = tangent1 + tangent2;
                var tangentNorm = tangent.L2Norm();

                return tangentNorm.IsNearZero()
                    ? LinFloat64Vector2D.Zero
                    : tangent / tangentNorm;
            }
        }

        // =========================================================================================
        // §6. ARC-LENGTH MAPPING HELPERS
        // =========================================================================================

        /// <summary>
        /// Find segment index where s in [s_i, s_{i+1})
        /// </summary>
        /// <param name="distance"></param>
        /// <returns></returns>
        /// <remarks>Binary search on the cumulative-length knots (O(log n); zero-length
        /// segments have empty intervals and are skipped naturally; the final clamp is
        /// a defensive fallback).</remarks>
        private int FindSegmentIndex(double distance)
        {
            // binary search on _cumLengths
            var low = 0;
            var high = _cumLengthArray.Length - 2;
            while (low <= high)
            {
                var mid = (low + high) >> 1;

                if (distance < _cumLengthArray[mid])
                    high = mid - 1;
                else if (distance >= _cumLengthArray[mid + 1])
                    low = mid + 1;
                else
                    return mid;
            }

            return Math.Max(0, Math.Min(_cumLengthArray.Length - 2, low));
        }

        /// <summary>
        /// Clamp s and return segment and local u
        /// </summary>
        /// <param name="s"></param>
        /// <param name="u"></param>
        /// <returns></returns>
        /// <remarks>Domain clamping to [0, Length] with the local parameter
        /// u = (s - c_seg) / L_seg (0 for degenerate zero-length segments).</remarks>
        private int ClampSegmentIndexForS(double s, out double u)
        {
            if (s <= 0)
            {
                u = 0;
                return 0;
            }

            if (s >= Length)
            {
                u = 1;
                return _cumLengthArray.Length - 2;
            }

            var seg = FindSegmentIndex(s);
            var s0 = _cumLengthArray[seg];
            var length = _segmentLengthArray[seg];

            u = length > 0 ? (s - s0) / length : 0f;
            return seg;
        }


        // =========================================================================================
        // §7. EVALUATION
        //
        //  POSITION (GetPoint): exact piecewise-linear interpolation at arc length s.
        //
        //  TANGENT (GetTangentVector): linear interpolation of the VERTEX tangents:
        //      t(s) = (1-u) t_i + u t_{i+1},   u = local segment parameter.
        //  [ANALYSIS NOTE - NON-UNIT] The doc comment says "unit", but the lerp of two
        //  unit vectors is NOT unit: |t(u)|^2 = 1 - 2 u (1-u) (1 - cos(theta)), dipping
        //  to cos(theta/2) at mid-segment (theta = angle between the vertex tangents).
        //  GetUnitTangentVector is the unit variant. The commented-out alternative
        //  (rotating t0 by u * angle(t0, t1)) WOULD be unit - preserved below.
        //
        //  ACCELERATION (GetAccelerationVector): finite difference of the tangent field.
        //  [ANALYSIS NOTE - PIECEWISE EXACT] Within one segment, u is LINEAR in s and
        //  the lerp is linear in u, hence t(s) is LINEAR in s - so the central
        //  difference is EXACT there and equals the constant (t_{i+1} - t_i) / L_i
        //  (magnitude 2 sin(theta_i/2) / L_i ~ the discrete curvature). Only at
        //  vertices (the eps-window straddling a knot) does it average the two adjacent
        //  segment slopes. It differentiates the NON-unit tangent (§ tangent note), so
        //  the value couples direction change with the lerp's magnitude profile.
        // =========================================================================================

        /// <summary>
        /// Get exact polyline position at arc length s (clamped)
        /// </summary>
        /// <param name="s"></param>
        /// <returns></returns>
        public LinFloat64Vector2D GetPoint(double s)
        {
            if (s <= 0) return _pointArray[0];
            if (s >= Length) return _pointArray[^1];

            var segmentIndex = FindSegmentIndex(s);
            var s0 = _cumLengthArray[segmentIndex];
            var length = _segmentLengthArray[segmentIndex];
            // (0f is a float literal promoted to double 0 - harmless quirk.)
            var u = length > 0 ? (s - s0) / length : 0f;

            return u.Lerp(
                _pointArray[segmentIndex],
                _pointArray[segmentIndex + 1]
            );
        }

        /// <summary>
        /// Get smoothed tangent (unit) at arc length s
        /// </summary>
        /// <param name="s"></param>
        /// <returns></returns>
        /// <remarks>[NON-UNIT in general - see the §7 banner; use
        /// <see cref="GetUnitTangentVector"/> for the unit variant.]</remarks>
        public LinFloat64Vector2D GetTangentVector(double s)
        {
            var seg = ClampSegmentIndexForS(s, out var u);

            var t0 = _tangentArray[seg];
            var t1 = _tangentArray[seg + 1];

            //var angle = t0.GetAngleCCw(t1).AngleTimes(u);
            //return t0.RotateBy(angle);

            return u.Lerp(t0, t1);
        }

        /// <summary>
        /// Get smoothed tangent (unit) at arc length s
        /// </summary>
        /// <param name="s"></param>
        /// <returns></returns>
        /// <remarks>The genuinely unit variant: lerp of the vertex tangents, then
        /// normalized (zero-guarded).</remarks>
        public LinFloat64Vector2D GetUnitTangentVector(double s)
        {
            var seg = ClampSegmentIndexForS(s, out var u);

            var t0 = _tangentArray[seg];
            var t1 = _tangentArray[seg + 1];

            //var angle = t0.GetAngleCCw(t1).AngleTimes(u);
            //return t0.RotateBy(angle);

            var v = u.Lerp(t0, t1);
            var vNorm = v.L2Norm();

            return vNorm.IsNearZero() ? LinFloat64Vector2D.Zero : v / vNorm;
        }

        /// <summary>
        /// Numerical derivative of the (smoothed, non-unit) tangent field at arc length
        /// s - central difference in the interior, forward/backward near the ends,
        /// zero fallback for degenerate domains. See the §7 banner for the
        /// piecewise-exactness analysis.
        /// </summary>
        public LinFloat64Vector2D GetAccelerationVector(double s)
        {
            // Clamp s to polyline domain
            if (s <= 0) s = 0;
            if (s >= Length) s = Length;

            // Choose a step for numerical derivative.
            // Step size relative to overall polyline length to avoid absolute underflow/overflow.
            // Tunable constants: 1e-6 and 1e-9 are conservative choices.
            var eps = Math.Max(1e-8 * Math.Max(Length, 1.0), 1e-9);

            // If the polyline is very short, reduce eps to a small absolute value
            eps = Math.Min(eps, Length * 0.1); // never step more than 10% of length

            // Use central difference when possible, otherwise forward/backward
            LinFloat64Vector2D tPlus, tMinus;

            if (s - eps >= 0 && s + eps <= Length)
            {
                tPlus = GetTangentVector(s + eps);
                tMinus = GetTangentVector(s - eps);

                // central difference
                return (tPlus - tMinus) / (2.0 * eps);
            }

            if (s - eps < 0 && s + eps <= Length) // near start: forward difference
            {
                tPlus = GetTangentVector(s + eps);
                var t0 = GetTangentVector(s);

                return (tPlus - t0) / eps;
            }

            if (s + eps > Length && s - eps >= 0) // near end: backward difference
            {
                var t0 = GetTangentVector(s);
                tMinus = GetTangentVector(s - eps);

                return (t0 - tMinus) / eps;
            }

            // Fallback (degenerate): return zero vector
            return LinFloat64Vector2D.Zero;
        }


        // =========================================================================================
        // §8. VERTEX QUERIES AND ANGLE QUERIES
        //
        //  THREE angle families over the interior vertices (v_k = p_{k+1} - p_k, the
        //  segment direction vectors):
        //    * GetVertexTangentAngles: angle(v_{i-1}, v_i) - the TURNING (deflection)
        //      angle at vertex i (unsigned, via GetAngle);
        //    * GetVertexAngles: angle(p_{i-1} - p_i, p_{i+1} - p_i) - the INTERIOR
        //      angle at vertex i (incoming direction REVERSED);
        //    * GetHodographCcwAngles: angleCCW(v_{i-1}, v_i) - the SIGNED CCW turning
        //      angle in [0, 2*pi) (left/right turn discrimination).
        // =========================================================================================

        /// <summary>The vertex position at the given index.</summary>
        public LinFloat64Vector2D GetVertexPoint(int index)
        {
            return _pointArray[index];
        }
        
        /// <summary>The smoothed unit vertex tangent at the given index (§5 formula;
        /// zero at degenerate vertices).</summary>
        public LinFloat64Vector2D GetVertexTangentVector(int index)
        {
            return _tangentArray[index];
        }

        /// <summary>The per-vertex data bundle at the given index.</summary>
        public VertexData GetVertexData(int index)
        {
            return new VertexData(
                index,
                _pointArray[index],
                _tangentArray[index],
                _cumLengthArray[index]
            );
        }

        /// <summary>All per-vertex data bundles, in index order.</summary>
        public IReadOnlyList<VertexData> GetVertexData()
        {
            return Count.GetRange(GetVertexData).ToArray();
        }
        
        /// <summary>
        /// Get the angles between each two consecutive tangents at each vertex
        /// </summary>
        /// <returns></returns>
        /// <remarks>The TURNING (deflection) angles angle(v_{i-1}, v_i) at the interior
        /// vertices (empty for 2-point polylines).</remarks>
        public IEnumerable<LinFloat64PolarAngle> GetVertexTangentAngles()
        {
            for (var i = 1; i < _pointArray.Length - 1; i++)
            {
                var p1 = _pointArray[i - 1];
                var p2 = _pointArray[i];
                var p3 = _pointArray[i + 1];

                var v1 = p2 - p1;
                var v2 = p3 - p2;

                yield return v1.GetAngle(v2);
            }
        }

        /// <summary>
        /// The INTERIOR angles angle(p_{i-1} - p_i, p_{i+1} - p_i) at the interior
        /// vertices (incoming direction reversed - contrast
        /// <see cref="GetVertexTangentAngles"/>).
        /// </summary>
        public IEnumerable<LinFloat64PolarAngle> GetVertexAngles()
        {
            for (var i = 1; i < _pointArray.Length - 1; i++)
            {
                var p1 = _pointArray[i - 1];
                var p2 = _pointArray[i];
                var p3 = _pointArray[i + 1];

                var v1 = p1 - p2;
                var v2 = p3 - p2;

                yield return v1.GetAngle(v2);
            }
        }

        /// <summary>
        /// The SIGNED CCW turning angles angleCCW(v_{i-1}, v_i) in [0, 2*pi) at the
        /// interior vertices (left/right turn discrimination).
        /// </summary>
        public IEnumerable<LinFloat64PolarAngle> GetHodographCcwAngles()
        {
            for (var i = 1; i < _pointArray.Length - 1; i++)
            {
                var p1 = _pointArray[i - 1];
                var p2 = _pointArray[i];
                var p3 = _pointArray[i + 1];

                var v1 = p2 - p1;
                var v2 = p3 - p2;

                yield return v1.GetAngleCCw(v2);
            }
        }
        
        // =========================================================================================
        // §9. SEGMENT ACCESS
        // =========================================================================================

        /// <summary>The implicit segment at the given index as a line segment object.</summary>
        public Float64LineSegment2D GetSegment(int index)
        {
            var p1 = _pointArray[index];
            var p2 = _pointArray[index + 1];

            return Float64LineSegment2D.Create(p1, p2);
        }

        /// <summary>All implicit segments, in polyline order.</summary>
        public IEnumerable<Float64LineSegment2D> GetSegments()
        {
            var p1 = _pointArray[0];

            for (var i = 1; i < _pointArray.Length; i++)
            {
                var p2 = _pointArray[i];

                yield return Float64LineSegment2D.Create(p1, p2);

                p1 = p2;
            }
        }

        // =========================================================================================
        // §10. MAPPING, REVERSAL, SUB-POLYLINES, SPLITTING
        // =========================================================================================

        /// <summary>
        /// Maps all vertices through a general affine map (polylines are
        /// affine-invariant - any IFloat64AffineMap2D, not just similarities) and
        /// rebuilds (tangents/lengths recomputed).
        /// </summary>
        public Float64Polyline2D MapUsing(IFloat64AffineMap2D affineMap)
        {
            return new Float64Polyline2D(
                _pointArray.Select(
                    p => affineMap.MapPoint(p)
                )
            );
        }

        /// <summary>The reversed polyline (vertex order flipped; tangents/lengths
        /// recomputed for the new orientation).</summary>
        public Float64Polyline2D ReverseCurve()
        {
            return new Float64Polyline2D(
                _pointArray.ArrayReverse()
            );
        }

        /// <summary>
        /// The sub-polyline over the VERTEX range [index1, index2] (both inclusive).
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when index1 &lt; 0,
        /// index2 &gt; Count-1, or index1 &gt;= index2 (no parameter name).</exception>
        public Float64Polyline2D GetSubPolyline(int index1, int index2)
        {
            if (index1 < 0 || index2 > Count - 1 || index1 >= index2)
                throw new ArgumentOutOfRangeException();

            var n = index2 - index1 + 1;
            var pointArray = new LinFloat64Vector2D[n];

            Array.Copy(_pointArray, index1, pointArray, 0, n);

            return new Float64Polyline2D(pointArray);
        }

        /// <summary>
        /// Splits at a VERTEX boundary: [0..index] and [index..end] (the shared vertex
        /// appears in both pieces).
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when index &lt; 1 or
        /// index &gt; Count - 2 (endpoints cannot be split at).</exception>
        public Pair<Float64Polyline2D> SplitAtPoint(int index)
        {
            if (index < 1 || index > Count - 2)
                throw new ArgumentOutOfRangeException(nameof(index));

            var pointArray1 = new LinFloat64Vector2D[index + 1];
            var pointArray2 = new LinFloat64Vector2D[Count - index];

            Array.Copy(_pointArray, 0, pointArray1, 0, pointArray1.Length);
            Array.Copy(_pointArray, index, pointArray2, 0, pointArray2.Length);

            return new Pair<Float64Polyline2D>(
                new Float64Polyline2D(pointArray1),
                new Float64Polyline2D(pointArray2)
            );
        }

        /// <summary>
        /// Splits at ARC LENGTH <paramref name="length"/>: the interpolated split point
        /// is optionally snapped to a nearby existing vertex (within
        /// <paramref name="snapTolerance"/>, default 1e-3), with exact-equality
        /// deduplication at the seam.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when length &lt;= 0 or
        /// length &gt;= Length.</exception>
        /// <exception cref="InvalidOperationException">Thrown when no split location is
        /// found (unreachable for valid lengths - defensive).</exception>
        public Pair<Float64Polyline2D> SplitAtLength(double length, double snapTolerance = 1e-3)
        {
            if (length <= 0 || length >= Length)
                throw new ArgumentOutOfRangeException(nameof(length));

            var accumulated = 0d;
            var splitIndex = -1;
            LinFloat64Vector2D splitPoint = default;

            // Linear scan for the segment containing the split length.
            for (var i = 0; i < _pointArray.Length - 1; i++)
            {
                var p0 = _pointArray[i];
                var p1 = _pointArray[i + 1];
                var segLength = p0.GetDistanceToPoint(p1);

                if (accumulated + segLength >= length)
                {
                    var remaining = length - accumulated;
                    var t = remaining / segLength;

                    // Interpolated split point
                    splitPoint = p0 + t * (p1 - p0);

                    // Snap to existing vertices if close
                    if (splitPoint.GetDistanceToPoint(p0) <= snapTolerance)
                        splitPoint = p0;

                    else if (splitPoint.GetDistanceToPoint(p1) <= snapTolerance)
                        splitPoint = p1;

                    splitIndex = i;
                    break;
                }

                accumulated += segLength;
            }

            if (splitIndex < 0)
                throw new InvalidOperationException("Failed to split polyline.");

            // Build new point lists
            // (Exact-equality seam deduplication: the split point is appended to the
            //  first piece only if it differs from its last vertex, and prepended to
            //  the second piece only if it differs from its first vertex.)
            var firstPoints = new List<LinFloat64Vector2D>();
            for (var i = 0; i <= splitIndex; i++)
                firstPoints.Add(_pointArray[i]);

            if (!firstPoints[^1].Equals(splitPoint))
                firstPoints.Add(splitPoint);

            var secondPoints = new List<LinFloat64Vector2D>();
            if (!splitPoint.Equals(_pointArray[splitIndex + 1]))
                secondPoints.Add(splitPoint);

            for (var i = splitIndex + 1; i < _pointArray.Length; i++)
                secondPoints.Add(_pointArray[i]);

            return new Pair<Float64Polyline2D>(
                new Float64Polyline2D(firstPoints),
                new Float64Polyline2D(secondPoints)
            );
        }

        /// <summary>
        /// Splits into <paramref name="polylineCount"/> pieces of EQUAL length by
        /// iteratively splitting the remainder at Length / polylineCount.
        /// </summary>
        /// <remarks>Floating-point drift accumulates across the iterative splits; a
        /// degenerate zero-length polyline (two identical points) makes the split
        /// length 0 and throws inside SplitAtLength.</remarks>
        public IReadOnlyList<Float64Polyline2D> Split(int polylineCount)
        {
            var length = Length / polylineCount;
            var polylineArray = new Float64Polyline2D[polylineCount];

            var polyline = this;

            for (var i = 0; i < polylineCount - 1; i++)
            {
                (polylineArray[i], polyline) = polyline.SplitAtLength(length);
            }

            polylineArray[^1] = polyline;

            return polylineArray;
        }

        // =========================================================================================
        // §11. RANDOMIZED CONSTRUCTION (the UAV random-search stage) + CORNER ROUNDING
        //
        //  CLEAR-DISK LEMMA (the geometric core of CreateRandom/CreateFromGene): for a
        //  template vertex c with obstacle distance d(c), the open disk of radius
        //  maxRadius = d(c) - safety around c is entirely clear (any point p in it has
        //  d(p) >= d(c) - |p - c| > safety), and by CONVEXITY any segment between two
        //  points of the disk is clear. Hence sampling inside the disk needs only the
        //  CONNECTION from the previous accepted point validated, and if the previous
        //  accepted point lies inside the disk, the connection to c is automatically
        //  clear (the basis of the skip tests).
        // =========================================================================================

        /// <summary>
        /// Produces a randomized variant of this polyline: walks the interior vertices,
        /// replacing each (when possible) by a random point inside its clear disk (see
        /// the §11 banner), skipping vertices already reachable within a clear disk,
        /// and shortcutting to the endpoint as soon as a clear direct connection
        /// exists. [Subject to defect D3 - see the banner and the file header.]
        /// </summary>
        /// <param name="obstacles">Obstacle set (BVH).</param>
        /// <param name="safetyDistance">Required clearance.</param>
        /// <param name="randomGenerator">RNG (fresh unseeded when null).</param>
        public Float64Polyline2D CreateRandom(Float64LineSegment2DBvh obstacles, double safetyDistance, Random? randomGenerator = null)
        {
            randomGenerator ??= new Random();

            var pointList = new List<LinFloat64Vector2D>(Count) { _pointArray[0] };
            var endPoint = _pointArray[^1];
            var lastPoint = pointList[0];

            for (var i = 1; i < _pointArray.Length - 1; i++)
            {
                var center = _pointArray[i];
                // Clear-disk radius for this vertex (non-positive inside the safety
                // zone).
                var maxRadius = obstacles.GetShortestDistanceToPoint(center) - safetyDistance;

                // Fallback: no clear disk, OR the connection from the last accepted
                // point to the original vertex is blocked -> keep the original vertex
                // anyway [D3: the emitted segment may violate the safety distance].
                if (maxRadius <= 0 || obstacles.GetShortestDistanceToSegment(lastPoint, center) - safetyDistance < 0)
                {
                    pointList.Add(center);
                    lastPoint = center;
                    
                    // Early shortcut: clear direct connection to the endpoint exists.
                    if (obstacles.GetShortestDistanceToSegment(lastPoint, endPoint) - safetyDistance >= 0)
                    {
                        pointList.Add(endPoint);

                        return new Float64Polyline2D(pointList);
                    }

                    continue;
                }

                // Skip the vertex: the last accepted point is inside this vertex's
                // clear disk -> the connection is clear by convexity, and dropping the
                // waypoint simplifies the path.
                if (center.GetDistanceToPoint(lastPoint) <= maxRadius)
                    continue;

                // Rejection sampling: random points inside the clear disk until the
                // connection from the last accepted point is clear (unbounded loop -
                // termination is probabilistic).
                while (true)
                {
                    var point =
                        randomGenerator.GetPointInsideCircle(center, maxRadius);

                    if (obstacles.GetShortestDistanceToSegment(lastPoint, point) - safetyDistance < 0) 
                        continue;

                    pointList.Add(point);
                    lastPoint = point;
                    break;
                }

                // Early shortcut to the endpoint.
                if (obstacles.GetShortestDistanceToSegment(lastPoint, endPoint) - safetyDistance >= 0)
                {
                    pointList.Add(endPoint);

                    return new Float64Polyline2D(pointList);
                }
            }

            // Fallthrough: append the endpoint [D3: this final connection is not
            // validated].
            pointList.Add(endPoint);

            return new Float64Polyline2D(pointList);
        }
        
        /// <summary>
        /// Decodes a "gene" (a flat array of 2 * (vertexCount - 2) doubles) into a new
        /// obstacle-aware polyline variant of this polyline - the gene-based decode of
        /// the UAV random search.
        ///
        /// PER-VERTEX SEMANTICS (when the gene branch is reached): the gene pair
        /// (gene[j], gene[j+1]) parameterizes a polar sample around the template
        /// vertex:  r = maxRadius * gene[j]  (radius FRACTION of the clear disk) and
        /// a = Tau * gene[j+1]  (angle FRACTION of the full turn), i.e. the point
        /// center + r (cos a, sin a). For gene values in [0, 1] the sample lies inside
        /// the clear disk (clear by the §11 lemma); values OUTSIDE [0, 1] are NOT
        /// clamped (r can be negative or exceed the disk). [D5]
        ///
        /// DISK-COVERAGE TRUNCATION: if ANY previously accepted point lies inside the
        /// current vertex's clear disk, all points AFTER it are removed (they are
        /// shortcut-covered by the disk) and the vertex is skipped. [D4: lastPoint is
        /// NOT updated to the truncated list's new end - see the file header.]
        ///
        /// [D5] The gene branch performs NO connection validation (contrast
        /// CreateRandom's rejection loop) - the UAV caller's post-hoc metric filter
        /// (min obstacle distance) compensates. Gene pairs are consumed ONLY by
        /// vertices reaching the gene branch - skipped vertices (fallback/truncation)
        /// do not consume theirs, so the gene-to-vertex assignment SHIFTS with
        /// execution (a non-positional encoding).
        /// </summary>
        /// <param name="gene">Flat gene array (exactly 2 * (pointCount - 2) doubles,
        /// validated).</param>
        /// <param name="obstacles">Obstacle set (BVH).</param>
        /// <param name="safetyDistance">Required clearance.</param>
        public Float64Polyline2D CreateFromGene(double[] gene, Float64LineSegment2DBvh obstacles, double safetyDistance)
        {
            if (gene.Length != 2 * (_pointArray.Length - 2))
                throw new InvalidOperationException();

            // Precompute every vertex's clear-disk radius (including the endpoints'
            // entries, which are never used below).
            var radiusList = _pointArray.Select(
                center => 
                    obstacles.GetShortestDistanceToPoint(center) - safetyDistance
            ).ToArray();

            var pointList = new List<LinFloat64Vector2D>(Count) { _pointArray[0] };
            var endPoint = _pointArray[^1];
            var lastPoint = pointList[0];

            var j = 0;
            for (var i = 1; i < _pointArray.Length - 1; i++)
            {
                var center = _pointArray[i];
                var maxRadius = radiusList[i];
                
                // Fallback: same structure as CreateRandom [D3 applies here too].
                if (maxRadius <= 0 || obstacles.GetShortestDistanceToSegment(lastPoint, center) - safetyDistance < 0)
                {
                    pointList.Add(center);
                    lastPoint = center;
                    
                    if (obstacles.GetShortestDistanceToSegment(lastPoint, endPoint) - safetyDistance >= 0)
                    {
                        pointList.Add(endPoint);

                        return new Float64Polyline2D(pointList);
                    }

                    continue;
                }

                // Test all accepted points for being inside the current
                // point's circle
                // (Find the FIRST accepted point inside the current vertex's clear
                //  disk; newPointListSize records the prefix length just after it.)
                var newPointListSize = pointList.Count;
                for (var i1 = 0; i1 < pointList.Count; i1++)
                {
                    var acceptedPoint = pointList[i1];

                    if (center.GetDistanceToPoint(acceptedPoint) <= maxRadius)
                    {
                        newPointListSize = i1 + 1;
                        break;
                    }
                }

                // If a previously accepted point P is in inside the circle of the
                // current point, remove all points after the accepted point P.
                // [D4: lastPoint is NOT updated to the new list end - subsequent
                //  validations test segments from a point no longer on the path.]
                if (newPointListSize < pointList.Count)
                {
                    pointList = new List<LinFloat64Vector2D>(
                        pointList[..newPointListSize]
                    );
                    
                    continue;
                }

                //if (center.GetDistanceToPoint(lastPoint) <= maxRadius)
                //    continue;

                // Gene decode: polar sample around the vertex (radius fraction of the
                // clear disk x angle fraction of the full turn). [D5: unclamped; the
                // connection to lastPoint is NOT validated.]
                var r = maxRadius * gene[j];
                var a = Math.Tau * gene[j + 1];
                j += 2;

                var point = LinFloat64Vector2D.Create(
                    center.X + r * Math.Cos(a),
                    center.Y + r * Math.Sin(a)
                );

                pointList.Add(point);
                lastPoint = point;

                // Early shortcut to the endpoint.
                if (obstacles.GetShortestDistanceToSegment(lastPoint, endPoint) - safetyDistance >= 0)
                {
                    pointList.Add(endPoint);

                    return new Float64Polyline2D(pointList);
                }
            }

            // Fallthrough: append the endpoint [D3: unvalidated connection].
            pointList.Add(endPoint);

            return new Float64Polyline2D(pointList);
        }

        /// <summary>
        /// Rounds every interior vertex into TWO points on the adjacent legs (the
        /// classic corner-cutting pre-step for PH conversion; the commented-out call in
        /// the UAV sample).
        ///
        /// GEOMETRY: for vertex p2 with legs u12 (toward p1) and u32 (toward p3),
        /// turning angle theta = angle(u12, u32), and clear radius r =
        /// d(p2) - safetyDistance:
        ///      l = min( min(|u12|, |u32|), r / cos(theta/2) ) / 3,
        /// and the two new points are p2 + l*dir(u12) and p2 + l*dir(u32). The CHORD
        /// between them has its farthest point (its midpoint) at distance
        /// l*cos(theta/2) from p2, so the constraint l &lt;= r/cos(theta/2) keeps the
        /// chord inside p2's clear disk (the /3 is a one-third safety factor). The two
        /// remaining new segments are SUB-segments of the original legs (p1->A is part
        /// of p1->p2, B->p3 part of p2->p3), so clearance of the input implies
        /// clearance of the output. r &lt; 0 keeps the original vertex.
        /// </summary>
        /// <remarks>[NAMING] The method ROUNDS (softens) vertex angles and increases
        /// the vertex COUNT - the name suggests the opposite. Degenerate zero-length
        /// legs yield l = 0, i.e. duplicate points at p2.</remarks>
        public Float64Polyline2D IncreaseVertexAngles(Float64LineSegment2DBvh obstacles, double safetyDistance)
        {
            var pointArray = new List<LinFloat64Vector2D>(2 * Count)
            {
                _pointArray[0]
            };

            for (var i = 1; i < _pointArray.Length - 1; i++)
            {
                var p1 = _pointArray[i - 1];
                var p2 = _pointArray[i];
                var p3 = _pointArray[i + 1];

                var r = 
                    obstacles.GetShortestDistanceToPoint(p2) - safetyDistance;

                if (r < 0)
                {
                    pointArray.Add(_pointArray[i]);
                    continue;
                }

                var u12 = p1 - p2;
                var u32 = p3 - p2;

                // Corner-cut allowance: at most a third of the shorter leg, and never
                // more than the chord-clearance bound r / cos(theta/2).
                var l = Math.Min(
                    Math.Min(u12.L2Norm(), u32.L2Norm()), 
                    r / u12.GetAngle(u32).HalfPolarAngle().CosValue
                ) / 3;

                pointArray.Add(p2 + u12.SetLength(l));
                pointArray.Add(p2 + u32.SetLength(l));
            }

            pointArray.Add(_pointArray[^1]);

            return new Float64Polyline2D(pointArray);
        }

        // =========================================================================================
        // §12. CLIPPER2 CONVERSION, METRICS, ENUMERATION
        // =========================================================================================

        /// <summary>
        /// Converts the polyline to a Clipper2 <see cref="Path64"/> by scaling the
        /// coordinates by <paramref name="scalingFactor"/> (default 1e6) and casting to
        /// long (TRUNCATION toward zero, not rounding; world coordinates beyond
        /// ~9.2e12/scalingFactor would overflow the long range).
        /// </summary>
        public Path64 ToClipper2Path64(long scalingFactor = 1000000)
        {
            var path = new Path64();
            path.AddRange(
                _pointArray.Select(pt => 
                    new Point64(
                        (long)(pt.X * scalingFactor), 
                        (long)(pt.Y * scalingFactor)
                    )
                )
            );
            return path;
        }

        /// <summary>
        /// The metrics bundle of this path against the given obstacles (point count,
        /// length, min obstacle distance, max vertex angle) - the evaluation object of
        /// the UAV random-search stage.
        /// </summary>
        public PathMetrics GetMetrics(Float64LineSegment2DBvh obstacles)
        {
            return new PathMetrics(this, obstacles);
        }


        /// <summary>Enumerates the vertices in order (IReadOnlyList support).</summary>
        public IEnumerator<LinFloat64Vector2D> GetEnumerator()
        {
            return ((IEnumerable<LinFloat64Vector2D>)_pointArray).GetEnumerator();
        }

        /// <summary>Non-generic enumeration support (delegates to the generic
        /// enumerator).</summary>
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        // =========================================================================================
        // §13. INTERSECTION QUERIES
        //
        //  SELF-INTERSECTION: HasSelfIntersection is the O(n^2) BRUTE FORCE (all
        //  segment pairs (i, j >= i+2) via the external Float64LineSegment2D
        //  intersection predicate); the BVH traversal below its unconditional return is
        //  UNREACHABLE dead code. Consequences:
        //    * correct for OPEN polylines (this is what the PH pipeline's HasLoops
        //      gates use - NOT the D1-defective BVH);
        //    * no wraparound skip: a CLOSED polyline can false-positive on the shared
        //      closing vertex of the first and last segments (D1b) - if the external
        //      predicate reports endpoint touching;
        //    * O(n^2) - for large tessellations the (dead) BVH variant was presumably
        //      meant to replace it.
        //  GetSelfIntersections uses the BVH COLLECTING traversal (§1.7 - subject to
        //  D1/D2). The pairwise/segment queries (§1.8/§1.9) are D-free.
        // =========================================================================================

        /// <summary>
        /// Tests whether this polyline has any self-intersections.
        /// </summary>
        /// <remarks>
        /// [ANALYSIS NOTE] Implemented as the O(n^2) brute force over all segment
        /// pairs with index gap >= 2 (adjacent/identical pairs share vertices and are
        /// skipped). Everything below the unconditional <c>return false;</c> - the
        /// Count &lt; 4 guard and the BVH traversal - is UNREACHABLE dead code (a
        /// disabled faster variant; compiler warning CS0162). The brute force has NO
        /// wraparound skip: for CLOSED polylines the first/last segments share the
        /// closing vertex and may false-positive via the external
        /// GetSegmentIntersectionParameters predicate.
        /// </remarks>
        public bool HasSelfIntersection()
        {
            var segmentList = GetSegments().ToArray();

            for (var i = 0; i < segmentList.Length - 2; i++)
            {
                var s1 = segmentList[i];

                for (var j = i + 2; j < segmentList.Length; j++)
                {
                    var s2 = segmentList[j];

                    if (s1.GetSegmentIntersectionParameters(s2).Item1) 
                        return true;
                }
            }

            return false;

            // Empty or single-segment polylines cannot self-intersect
            if (Count < 4)
                return false;

            // Traverse BVH against itself
            return PolylineBvh.TraverseNodePairForHasSelfIntersection(0, 0, Bvh);
        }

        /// <summary>
        /// Finds all self-intersection points of this polyline.
        /// </summary>
        /// <remarks>Uses the BVH COLLECTING traversal of §1.7 - subject to defects D1
        /// (same-subtree pairs missed) and D2 (wraparound skip); see the file header.
        /// Polylines with &lt; 4 points cannot self-intersect (2-3 segments are all
        /// pairwise adjacent).</remarks>
        public IReadOnlyList<LinFloat64Vector2D> GetSelfIntersections()
        {
            var results = new List<LinFloat64Vector2D>();

            // Polylines with < 4 points can't self-intersect
            if (Count < 4)
                return results;

            var bvh = Bvh;

            PolylineBvh.TraverseNodePairForSelfIntersections(0, 0, bvh, results);

            return results;
        }

        /// <summary>
        /// Returns true if two polylines intersect (stops at first intersection).
        /// </summary>
        /// <remarks>Cross-BVH early-exit traversal (§1.8 - no self-pair concerns).
        /// Null/size validation of the ARGUMENT only (this polyline's size is
        /// constructor-guaranteed).</remarks>
        public bool HasIntersectionWith(Float64Polyline2D polyline2)
        {
            if (polyline2 == null)
                throw new ArgumentNullException();

            if (polyline2.Count < 2)
                throw new ArgumentException("Each polyline must contain at least two points.");

            return PolylineBvh.TraverseNodePairForHasIntersection(0, 0, Bvh, polyline2.Bvh);
        }

        /// <summary>
        /// Returns true if a polyline intersects a single segment (stops at first hit).
        /// </summary>
        /// <remarks>The query segment's AABB is built here (element-wise min/max of its
        /// endpoints) and used as the pruning box (§1.9).</remarks>
        public bool HasIntersectionWithSegment(Float64LineSegment2D segment)
        {
            var (segP1, segP2) = segment;

            var segBox = SimpleAabb2D.Create(
                segP1.ElementWiseMin(segP2),
                segP1.ElementWiseMax(segP2)
            );

            return PolylineBvh.TraversePolylineAgainstSegmentForHasIntersection(0, Bvh, segP1, segP2, segBox);
        }

        /// <summary>
        /// Finds all intersection points between two polylines.
        /// </summary>
        /// <remarks>Cross-BVH collecting traversal (§1.8).</remarks>
        public IEnumerable<LinFloat64Vector2D> GetIntersectionsWith(Float64Polyline2D polyline2)
        {
            if (polyline2 == null)
                throw new ArgumentNullException();

            if (polyline2.Count < 2)
                throw new ArgumentException("Each polyline must contain at least two points.");

            var results = new List<LinFloat64Vector2D>();
            PolylineBvh.TraverseNodePairForIntersections(0, 0, Bvh, polyline2.Bvh, results);
            return results;
        }

        /// <summary>
        /// Finds all intersection points between a polyline and a single segment.
        /// </summary>
        /// <remarks>Collecting polyline-vs-segment traversal (§1.9).</remarks>
        public IEnumerable<LinFloat64Vector2D> GetIntersectionsWithSegment(Float64LineSegment2D segment)
        {
            var (segP1, segP2) = segment;

            var results = new List<LinFloat64Vector2D>();

            // Manually create bounding box for the single segment
            var segBox = SimpleAabb2D.Create(
                segP1.ElementWiseMin(segP2),
                segP1.ElementWiseMax(segP2)
            );

            PolylineBvh.TraversePolylineAgainstSegment(0, Bvh, segP1, segP2, segBox, results);
            return results;
        }

        // =========================================================================================
        // §14. SHORT-SEGMENT REMOVAL
        // =========================================================================================

        /// <summary>
        /// Removes vertices so that every CONSECUTIVE-KEPT pair is at least
        /// <paramref name="minSegmentLength"/> apart (a greedy chain filter: each point
        /// is kept only if it is far enough from the last KEPT point).
        /// </summary>
        /// <remarks>
        /// [ANALYSIS NOTE] (i) The FINAL vertex can be dropped (if it is within the
        /// tolerance of the last kept point) - the result may not reach the original
        /// endpoint (for the poly-curve's 1e-5 cleanup this trims at most 1e-5);
        /// (ii) an input whose points are ALL within the tolerance collapses to a
        /// single point - the constructor then THROWS InvalidOperationException.
        /// Used by PhBezierPolyCurve2D.ToAdaptivePolyline (tolerance 1e-5).
        /// </remarks>
        public Float64Polyline2D RemoveShortSegments(double minSegmentLength)
        {
            var pointArray = new List<LinFloat64Vector2D>(Count);
            
            var p1 = _pointArray[0];
            pointArray.Add(p1);
            for (var i = 1; i < _pointArray.Length; i++)
            {
                var p2 = _pointArray[i];

                if (p1.GetDistanceToPoint(p2) < minSegmentLength) 
                    continue;

                pointArray.Add(p2);

                p1 = p2;
            }

            return new Float64Polyline2D(pointArray);
        }

        // =========================================================================================
        // §15. AREA COMPUTATION - GetArea (Clipper2-based)
        //
        //  Computes the area between two polylines sharing endpoints: builds ONE closed
        //  Clipper2 polygon = polyline1 (forward) + polyline2 (REVERSED) + closing edge,
        //  with a min-segment chain filter across the junction, and returns
        //  |Clipper.Area| / scaling^2 (integer-scaled area, descaled).
        //
        //  EXACTNESS: for NON-CROSSING chains sharing endpoints the closed path is a
        //  simple polygon and |Area| is exactly the between-area (hand-verified: the
        //  samples' triangle/trapezoid case yields exactly 0.5 - reference §13.2).
        //  For CROSSING chains the path is self-intersecting and Clipper.Area computes
        //  its ALGEBRAIC (signed, lobe-cancelling) area - NOT the geometric
        //  between-area (the CleanPolygons call that would resolve this is COMMENTED
        //  OUT). The min-segment filter doubles as a near-duplicate-vertex filter
        //  (callers pass their "tolerance" here - e.g. BezierCurve2D's refit
        //  validation passes maxPositionError).
        // =========================================================================================

        /// <summary>
        /// Calculates the absolute area between two polylines that share the same endpoints.
        /// </summary>
        /// <param name="polyline2">Second polyline</param>
        /// <param name="minSegmentLength"></param>
        /// <param name="scalingFactor">Factor to scale coordinates for integer precision (default 1000000)</param>
        /// <returns>Absolute area between the polylines</returns>
        /// <remarks>See the section banner for the pipeline, the exactness conditions,
        /// and the crossing-chain caveat. The Count == 0 guard below is dead code (the
        /// constructor guarantees >= 2 points).</remarks>
        public double GetArea(Float64Polyline2D polyline2, double minSegmentLength, long scalingFactor = 1000000)
        {
            var polyline1 = this;

            if (polyline1.Count == 0 || polyline2.Count == 0)
                return 0.0;

            // Create the closed path by combining polyline1 and reversed polyline2
            var path = new Path64();

            // Add points from polyline1
            // (Chain filter: each point is added only if it is at least minSegmentLength
            //  from the last ADDED point; the filter chain continues across the junction
            //  into polyline2's reversed points below.)
            var p1 = polyline1[0];
            
            path.Add(new Point64(
                (long)(p1.X * scalingFactor),
                (long)(p1.Y * scalingFactor)
            ));

            for (var i = 1; i < polyline1.Count; i++)
            {
                var p2 = polyline1[i];

                if (p1.GetDistanceToPoint(p2) < minSegmentLength) 
                    continue;

                path.Add(new Point64(
                    (long)(p2.X * scalingFactor),
                    (long)(p2.Y * scalingFactor)
                ));

                p1 = p2;
            }

            // Add points from polyline2 in reverse order
            // (closing the region between the two chains: polyline1 forward + polyline2
            //  backward traverses the between-region's boundary.)
            for (var i = polyline2.Count - 1; i >= 0; i--)
            {
                var p2 = polyline2[i];
                
                if (p1.GetDistanceToPoint(p2) < minSegmentLength) 
                    continue;

                path.Add(
                    new Point64(
                        (long)(p2.X * scalingFactor),
                        (long)(p2.Y * scalingFactor)
                    )
                );

                p1 = p2;
            }

            // Close the polygon if not already closed
            // (exact integer equality after scaling)
            if (path.Count > 2 && path[0] != path[^1]) 
                path.Add(path[0]);

            // Use Clipper to clean and calculate area
            var paths = new Paths64([path]);
            
            // Clean the path to remove self-intersections and collinear points
            //paths = Clipper.CleanPolygons(paths, 0); // Minimal distance for cleaning
            
            if (paths.Count == 0 || paths[0].Count < 3)
                return 0.0;

            // Calculate the area of the resulting polygon
            // Clipper2's Area function returns a signed area, so we take the absolute value
            var scaledArea = Math.Abs(Clipper.Area(paths[0]));
            
            // Convert back to original coordinate scale
            return scaledArea / (scalingFactor * scalingFactor);
        }
        
        // -----------------------------------------------------------------------------------------
        // §15 (continued). COMMENTED-OUT PREDECESSOR (GetArea2) - preserved verbatim.
        //  A pure-double shoelace variant: this polyline forward + the other REVERSED
        //  (dropping its last point to avoid duplication), closed implicitly by the
        //  modular shoelace loop. Same algebraic-area semantics for crossing chains,
        //  but no integer scaling and no min-segment filter. Superseded by the Clipper2
        //  version above.
        // -----------------------------------------------------------------------------------------

        ///// <summary>
        ///// Calculates the absolute area between this polyline and another polyline.
        ///// Both polylines should have the same start and end points for meaningful results.
        ///// </summary>
        ///// <param name="other">The other polyline to calculate area with</param>
        ///// <returns>The absolute area between the two polylines</returns>
        //public double GetArea2(Float64Polyline2D other)
        //{
        //    if (Count < 2 || other.Count < 2)
        //        return 0.0;

        //    // Create a closed polygon by combining this polyline with the reverse of the other polyline
        //    var combinedPolygon = new List<LinFloat64Vector2D>();
        
        //    // Add points from this polyline (forward direction)
        //    combinedPolygon.AddRange(_pointArray);
        
        //    // Add points from other polyline in reverse direction (excluding the last point to avoid duplication)
        //    for (var i = other.Count - 2; i >= 0; i--) 
        //        combinedPolygon.Add(other._pointArray[i]);

        //    // Calculate the area of the closed polygon using the shoelace formula
        //    return Math.Abs(CalculatePolygonArea(combinedPolygon));

        //    // <summary>
        //    // Calculates the signed area of a polygon using the shoelace formula.
        //    // </summary>
        //    // <param name="polygon">The vertices of the polygon</param>
        //    // <returns>The signed area of the polygon</returns>
        //    double CalculatePolygonArea(IList<LinFloat64Vector2D> polygon)
        //    {
        //        if (polygon.Count < 3)
        //            return 0.0;

        //        var area = 0.0;
        //        var n = polygon.Count;

        //        for (var i = 0; i < n; i++)
        //        {
        //            var j = (i + 1) % n;
        //            area += polygon[i].X * polygon[j].Y;
        //            area -= polygon[j].X * polygon[i].Y;
        //        }

        //        return area / 2.0;
        //    }
        //}


        // =========================================================================================
        // §16. DISTANCE QUERIES
        // =========================================================================================

        /// <summary>
        /// Shortest distance between a point and a polyline.
        /// </summary>
        /// <remarks>Linear O(n) scan with point-segment squared distances (§17) - no
        /// BVH. Degenerate (zero-length) segments yield NaN parameters, which simply
        /// never improve bestSq (benign unless ALL segments are degenerate: the result
        /// is then +infinity).</remarks>
        public double GetShortestDistanceTo(LinFloat64Vector2D point)
        {
            var bestSq = double.PositiveInfinity;

            for (var i = 0; i < _pointArray.Length - 1; i++)
            {
                var p1 = _pointArray[i];
                var p2 = _pointArray[i + 1];

                var distSq = GetPointSegmentDistSq(point, p1, p2);
                if (distSq < bestSq) bestSq = distSq;
            }

            return Math.Sqrt(bestSq);
        }

        /// <summary>
        /// Shortest distance between a set of segments and a polyline.
        /// </summary>
        /// <remarks>Builds a NEW obstacle BVH from the segment list on every call
        /// (O(m log m)) and delegates to the BVH overload.</remarks>
        public double GetShortestDistanceTo(IReadOnlyList<Float64LineSegment2D> segments)
        {
            if (segments == null)
                throw new ArgumentNullException();

            if (segments.Count == 0)
                throw new ArgumentException("Invalid input.");

            var bvhSegments = new Float64LineSegment2DBvh(segments);

            return GetShortestDistanceTo(bvhSegments);
        }

        /// <summary>
        /// Shortest distance between a set of segments and a polyline.
        /// </summary>
        /// <remarks>Cross-BVH branch-and-bound (§1.6): the obstacle BVH's TraverseAgainst
        /// against this polyline's lazy Bvh. The overload behind PathMetrics'
        /// GetMinObstacleDistance (the UAV feasibility gate).</remarks>
        public double GetShortestDistanceTo(Float64LineSegment2DBvh bvhSegments)
        {
            var bestSq = double.PositiveInfinity;
            bvhSegments.TraverseAgainst(Bvh, ref bestSq);

            return Math.Sqrt(bestSq);
        }


        /// <summary>
        /// Shortest distance between two polylines.
        /// polyline1 and polyline2 are sequences of vertices for polylines.
        /// There should be at least two points in each polyline.
        /// </summary>
        /// <remarks>Cross-BVH branch-and-bound (§1.6), seeded with +infinity.</remarks>
        public double GetShortestDistanceTo(Float64Polyline2D polyline2)
        {
            if (polyline2 == null)
                throw new ArgumentNullException();

            if (polyline2.Count < 2)
                throw new ArgumentException("Each polyline must contain at least two points.");

            var bestSq = double.PositiveInfinity;
            Bvh.TraverseAgainst(polyline2.Bvh, ref bestSq);

            return Math.Sqrt(bestSq);
        }


        /// <summary>
        /// Returns all points on the polyline at a given distance from a fixed point.
        /// </summary>
        /// <remarks>Per-segment circle-segment intersections (§17, the quadratic
        /// formula with parameter clamping to [0, 1]); the tangent case is deduplicated
        /// by exact double equality of the two roots.</remarks>
        public IEnumerable<LinFloat64Vector2D> GetPointsAtDistance(LinFloat64Vector2D point, double distance)
        {
            for (var i = 0; i < _pointArray.Length - 1; i++)
            {
                var p1 = _pointArray[i];
                var p2 = _pointArray[i + 1];

                foreach (var x in GetCircleSegmentIntersections(point, distance, p1, p2))
                    yield return x;
            }
        }


        // -----------------------------------------------------------------------------------------
        // §16 (continued). COMMENTED-OUT PREDECESSOR - a brute-force point-list
        //  intersection extension (preserved verbatim; superseded by the BVH queries).
        // -----------------------------------------------------------------------------------------

        ///// <summary>
        ///// Finds all intersection points between two polylines.
        ///// </summary>
        //public static IEnumerable<LinFloat64Vector2D> GetIntersectionsWith(this IReadOnlyList<LinFloat64Vector2D> polyline1, IReadOnlyList<LinFloat64Vector2D> polyline2)
        //{
        //    if (polyline1 == null || polyline2 == null)
        //        throw new ArgumentNullException();

        //    if (polyline1.Count < 2 || polyline2.Count < 2)
        //        throw new ArgumentException("Each polyline must contain at least two points.");

        //    for (var i = 0; i < polyline1.Count - 1; i++)
        //    {
        //        var a1 = polyline1[i];
        //        var a2 = polyline1[i + 1];

        //        for (var j = 0; j < polyline2.Count - 1; j++)
        //        {
        //            var b1 = polyline2[j];
        //            var b2 = polyline2[j + 1];

        //            if (TrySegmentSegmentIntersection(a1, a2, b1, b2, out var p))
        //                yield return p;
        //        }
        //    }
        //}

        // =========================================================================================
        // §17. LOW-LEVEL HELPERS (point-segment distance; circle-segment intersection)
        //
        //  [ANALYSIS NOTE - DEGENERATE SEGMENTS] Both helpers divide by the squared
        //  segment length WITHOUT a zero guard: for a zero-length segment (duplicate
        //  points) the parameter becomes NaN/+-infinity. Downstream this is mostly
        //  benign (NaN fails range tests and comparisons), but the values are formally
        //  undefined.
        // =========================================================================================

        /// <summary>
        /// Squared distance from point p to segment ab: clamped projection
        /// t = clamp(((p-a).(b-a)) / |b-a|^2, 0, 1), then |p - (a + t(b-a))|^2.
        /// [No zero-length guard - see the section banner.]
        /// </summary>
        private static double GetPointSegmentDistSq(LinFloat64Vector2D p, LinFloat64Vector2D a, LinFloat64Vector2D b)
        {
            var ab = b - a;
            var t = (p - a).VectorDot(ab) / ab.VectorDot(ab);
            t = Math.Clamp(t, 0.0, 1.0);
            var proj = a + t * ab;
            return p.GetDistanceSquaredToPoint(proj);
        }

        /// <summary>
        /// Intersections of the circle (c, r) with segment ab: the quadratic
        /// |a + t d - c|^2 = r^2 (d = b - a), roots t1 &lt;= t2 clamped to [0, 1];
        /// none when the discriminant is negative; the tangent case (t1 == t2 exactly)
        /// is yielded once. [No zero-length guard - see the section banner.]
        /// </summary>
        private static IEnumerable<LinFloat64Vector2D> GetCircleSegmentIntersections(LinFloat64Vector2D c, double r, LinFloat64Vector2D a, LinFloat64Vector2D b)
        {
            var d = b - a;
            var f = a - c;

            var A = d.VectorDot(d);
            var B = 2 * f.VectorDot(d);
            var C = f.VectorDot(f) - r * r;

            var disc = B * B - 4 * A * C;
            if (disc < 0) yield break;

            var sqrtD = Math.Sqrt(disc);
            var t1 = (-B - sqrtD) / (2 * A);
            var t2 = (-B + sqrtD) / (2 * A);

            if (t1 is >= 0 and <= 1)
                yield return a + t1 * d;

            if (t2 is >= 0 and <= 1 && !t2.Equals(t1))
                yield return a + t2 * d;
        }

        // =========================================================================================
        // §18. SEGMENT-SEGMENT INTERSECTION PREDICATE
        //
        //  The cross-product formulation: r = p2 - p, s = q2 - q; the intersection is
        //  p + t r with t = (q - p) x s / (r x s) and u = (q - p) x r / (r x s).
        //  SEMANTICS (used by ALL BVH intersection traversals):
        //    * COLLINEAR (|r x s| and |(q-p) x r| both < 1e-12) -> FALSE - overlapping
        //      collinear segments are NEVER reported as intersecting;
        //    * PARALLEL (|r x s| < 1e-12 only) -> FALSE;
        //    * proper crossing AND endpoint TOUCHING (t, u in [0, 1] inclusive) ->
        //      TRUE, with the intersection point.
        //  The 1e-12 threshold is an ABSOLUTE cross-product epsilon (scale-dependent:
        //  it corresponds to sin(angle) < 1e-12 / (|r||s|) - effectively exact for
        //  large segments, slightly lenient for tiny ones).
        // =========================================================================================

        /// <summary>
        /// Tests two segments for intersection (proper or endpoint-touching; NOT
        /// collinear overlap - see the section banner) and outputs the intersection
        /// point when found.
        /// </summary>
        internal static bool TrySegmentSegmentIntersection(LinFloat64Vector2D p, LinFloat64Vector2D p2, LinFloat64Vector2D q, LinFloat64Vector2D q2, out LinFloat64Vector2D intersection)
        {
            intersection = default;
            var r = p2 - p;
            var s = q2 - q;
            var rxs = r.VectorCross(s);
            var qpxr = (q - p).VectorCross(r);

            if (Math.Abs(rxs) < 1e-12 && Math.Abs(qpxr) < 1e-12)
                return false; // collinear

            if (Math.Abs(rxs) < 1e-12)
                return false; // parallel

            var t = (q - p).VectorCross(s) / rxs;
            var u = (q - p).VectorCross(r) / rxs;

            if (t is >= 0 and <= 1 && u is >= 0 and <= 1)
            {
                intersection = p + t * r;
                return true;
            }

            return false;
        }

        // =========================================================================================
        // §19. OUTPUT HELPERS
        // =========================================================================================

        /// <summary>
        /// The polyline as an (n-1) x 4 array: one row per segment
        /// (x1, y1, x2, y2) - the flat segment format consumed by the drawing board's
        /// DrawLines(pointPairs: ...).
        /// </summary>
        public double[,] ToArray2D()
        {
            var array = new double[_pointArray.Length - 1, 4];

            for (var i = 0; i < _pointArray.Length - 1; i++)
            {
                var (sx1, sy1) = _pointArray[i];
                var (sx2, sy2) = _pointArray[i + 1];

                array[i, 0] = sx1;
                array[i, 1] = sy1;
                array[i, 2] = sx2;
                array[i, 3] = sy2;
            }

            return array;
        }

        /// <summary>Format "[x1, y1; x2, y2; ...]" (the trailing "; " is trimmed;
        /// the length guard is dead code - the constructor guarantees >= 2
        /// points).</summary>
        public override string ToString()
        {
            var composer = new StringBuilder();

            composer.Append('[');

            foreach (var (x, y) in _pointArray)
                composer.Append($"{x:G}, {y:G}; ");

            if (_pointArray.Length > 0)
                composer.Length -= 2;

            composer.Append(']');

            return composer.ToString();
        }
    }
}