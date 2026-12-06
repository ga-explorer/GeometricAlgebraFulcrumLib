// =============================================================================================
//  UndirectedAdjacencyGraph.cs  (file also contains the undirected path-finder family)
// ---------------------------------------------------------------------------------------------
//  Index-based undirected adjacency graph with O(1) edge membership, O(1)-amortized node
//  insertion, swap-removal node deletion, chain decomposition, and a family of eight
//  shortest-path finders (BFS / Dijkstra / A* / bidirectional x2 / ALT / CH / HL over a
//  common abstract base) - the undirected sibling of DirectedAdjacencyGraph.cs.
//
//  REPRESENTATION (n nodes, m edges)
//  ---------------------------------
//   * _nodeToIndex            : TNode -> int        (hash map, comparer-based)
//   * _indexToNode            : int -> TNode        (dense array = IReadOnlyList view)
//   * _indexToNodeNeighbor..  : int -> List<int>    (ONE symmetric adjacency list per node)
//   * _edgeIDs                : HashSet<ulong>      (packed CANONICAL (min,max) pairs)
//  EDGE IDS ARE ORDER-NORMALIZED: NodeIndicesToEdgeId puts the SMALLER index in the low
//  32 bits and the LARGER in the high 32 bits, so {u,v} and {v,u} pack to the SAME id -
//  the correct encoding of an undirected edge (contrast the directed sibling, where the
//  two directions are distinct ids). Consequently EdgeIdToNodeIndices always yields
//  (smaller, larger) and the Edges enumeration is in canonical endpoint order.
//
//  STRUCTURAL INVARIANTS (enforced by the mutators)
//  ------------------------------------------------
//   I1. No self-edges (AddEdge/AddEdgeAt reject equal endpoints; the packer
//       Debug.Asserts index1 != index2).
//   I2. No duplicate edges (HashSet rejection; adjacency lists kept duplicate-free via
//       AddDistinct).
//   I3. No isolated nodes (RemoveEdgeAt / RemoveNodeAt delete nodes that lose their
//       last incident edge) - every node has degree >= 1 in the steady state.
//   I4. Index-space coherence across all four containers, maintained by the
//       swap-removal patching of RemoveNodeAt.
//
//  MUTATION MODEL - SWAP REMOVAL: RemoveNodeAt(i) overwrites slot i with the LAST node,
//  patches that node's dictionary entry, its neighbors' lists and its packed edge ids,
//  then drops the last slot. O(deg + deg(moved)), no bulk shifts - but it INVALIDATES
//  the index lastIdx, which RemoveEdgeAt forgets (see the [ANALYSIS NOTE] there - the
//  same defect as the directed sibling's RemoveEdge).
//
//  PATH-FINDER FAMILY (§B-§J; all share the UndirectedPathFinder<TNode> base of §J)
//  -----------------------------------------------------------------------------------
//   §B A*                    heuristic-guided, optimal for admissible h (re-opening)
//   §C ALT (A*+Landmarks)    PLACEHOLDER-QUALITY: constant-heuristic bug (as directed)
//   §D Bidirectional A*      correct by exhaustion; dead early-stop (as directed)
//   §E Bidirectional Dijkstra ditto
//   §F BFS                   unweighted, O(V+E), optimal edge count
//   §G Contraction Hier.     STUB: identity order, no shortcuts, fake path
//   §H Dijkstra              classic, optimal for non-negative weights
//   §I Hub Labeling          STUB: self-labels only, returns +infinity
//   §J PathFinder base       abstract contract: PUBLIC Graph / EdgeWeightFunc properties
//                            (null-checked initializers) + the single abstract FindPath -
//                            no further members; declared LAST in the original file (the
//                            directed regeneration places its base ahead of the finders;
//                            C# class order is semantically neutral, and the original
//                            declaration order is retained here)
//  (Once the truncated base class is completed, it may be moved ahead of the finders,
//   mirroring the directed regeneration - C# class order is semantically neutral.)
//
//  HEADLINE DEFECT (full analysis in the reference document §5): LeafNodes and
//  LeafNodeIndices are broken - their LINQ Select-with-index runs AFTER Where, so the
//  index is the rank in the FILTERED sequence, not the original node index; they return
//  the first L nodes (L = leaf count) instead of the actual leaves. The directed
//  sibling's loop-based versions are correct. LeafEdges (edge-id based) IS correct, so
//  RemoveLeafEdges is unaffected.
//
//  FILE ORGANIZATION: original member order preserved verbatim (nothing moved);
//  grouping expressed through the section banners below.
// =============================================================================================

using GeometricAlgebraFulcrumLib.Utilities.Structures.Extensions;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using System.Buffers;
using System.Collections;
using System.Diagnostics;

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Graphs.Undirected;

/// <summary>
/// A simple undirected adjacency graph with no isolated nodes that stores
/// a list of nodes of generic type along with the neighbor nodes for each
/// node. The graph is undirected and ignores duplicate edges, self-edges,
/// and isolated nodes. Any update to the graph might render node indices
/// invalid for external use.
/// </summary>
/// <typeparam name="TNode"></typeparam>
/// <param name="comparer"></param>
/// <remarks>
/// ADDITIONAL NOTES:
/// <list type="bullet">
/// <item><b>Thread safety.</b> None. All mutators and the preprocessed finders share
/// mutable state; use external synchronization for concurrent access.</item>
/// <item><b>Enumeration order.</b> <see cref="Nodes"/> and the indexer expose internal
/// index order (insertion order, disturbed by swap-removals); <see cref="Edges"/>
/// follows hash-set order with each pair in canonical (smaller, larger) index
/// order.</item>
/// <item><b>Index invalidation.</b> As the original summary warns: any mutation may
/// renumber nodes (swap-removal) - external code holding indices across mutations must
/// re-resolve them.</item>
/// <item><b>Preprocessing invalidation.</b> ALT / CH / HL caches are bound to the index
/// space; any subsequent mutation silently invalidates them.</item>
/// <item><b>Leaf queries.</b> <see cref="LeafNodes"/>/<see cref="LeafNodeIndices"/> are
/// DEFECTIVE (see the file banner and reference §5); use with care until
/// fixed.</item>
/// </list>
/// </remarks>
public class UndirectedAdjacencyGraph<TNode>(IEqualityComparer<TNode> comparer) :
    IReadOnlyList<TNode> where TNode : notnull
{
    // =========================================================================================
    // §A1. STATIC ID-PACKING HELPERS
    //
    //  Canonical packing: smaller index low, larger index high - ONE id per unordered
    //  pair {u, v}. Assumes indices < 2^31 (the int cast on unpack would go negative
    //  beyond that); the Debug.Asserts are debug-only (release-mode callers of the
    //  ...At APIs get no bounds validation from the packer itself).
    // =========================================================================================

    /// <summary>
    /// Packs two node indices into a single order-normalized edge ID
    /// (min in the low 32 bits, max in the high 32 bits).
    /// </summary>
    private static ulong NodeIndicesToEdgeId(int nodeIndex1, int nodeIndex2)
    {
        Debug.Assert(
            nodeIndex1 >= 0 && nodeIndex2 >= 0 && nodeIndex1 != nodeIndex2
        );

        return nodeIndex1 < nodeIndex2
            ? (uint)nodeIndex1 | ((ulong)nodeIndex2 << 32)
            : (uint)nodeIndex2 | ((ulong)nodeIndex1 << 32);
    }

    /// <summary>
    /// Unpacks an edge ID into its (smaller, larger) node indices - the canonical
    /// endpoint order (also the order yielded by the Edges enumeration).
    /// </summary>
    private static (int, int) EdgeIdToNodeIndices(ulong edgeId)
    {
        var nodeIndex1 = (int)(edgeId & ((1UL << 32) - 1));
        var nodeIndex2 = (int)(edgeId >> 32);

        Debug.Assert(
            nodeIndex1 >= 0 && nodeIndex2 >= 0 && nodeIndex1 < nodeIndex2
        );

        return (nodeIndex1, nodeIndex2);
    }


    // =========================================================================================
    // §A2. STATIC FACTORIES (empty / tuple edge list / params array / IPair edge list)
    // =========================================================================================

    /// <summary>Creates an empty graph with the given node comparer.</summary>
    public static UndirectedAdjacencyGraph<TNode> Create(IEqualityComparer<TNode> comparer)
    {
        return new UndirectedAdjacencyGraph<TNode>(comparer);
    }

    /// <summary>Creates a graph from a tuple edge list (nodes implied by the edges -
    /// isolated nodes are never created, invariant I3).</summary>
    public static UndirectedAdjacencyGraph<TNode> Create(IEqualityComparer<TNode> comparer, IEnumerable<(TNode, TNode)> edgeList)
    {
        var graph = new UndirectedAdjacencyGraph<TNode>(comparer);

        graph.AddEdges(edgeList);

        return graph;
    }

    /// <summary>Params-array variant of the tuple edge-list factory.</summary>
    public static UndirectedAdjacencyGraph<TNode> Create(IEqualityComparer<TNode> comparer, params (TNode, TNode)[] edgeList)
    {
        var graph = new UndirectedAdjacencyGraph<TNode>(comparer);

        graph.AddEdges(edgeList);

        return graph;
    }

    /// <summary>IPair variant of the edge-list factory (the library's pair interface;
    /// unique to the undirected graph - the directed sibling accepts tuples only).</summary>
    public static UndirectedAdjacencyGraph<TNode> Create(IEqualityComparer<TNode> comparer, IEnumerable<IPair<TNode>> edgeList)
    {
        var graph = new UndirectedAdjacencyGraph<TNode>(comparer);

        graph.AddEdges(edgeList);

        return graph;
    }


    // =========================================================================================
    // §A3. INSTANCE STATE AND PROPERTIES
    // =========================================================================================

    /// <summary>Node -> dense index (hash map, uses the graph comparer).</summary>
    private readonly Dictionary<TNode, int> _nodeToIndex = new Dictionary<TNode, int>(comparer);

    /// <summary>Dense index -> node (the IReadOnlyList view; index order = insertion
    /// order, disturbed by swap-removals).</summary>
    private readonly List<TNode> _indexToNode = [];

    /// <summary>Dense index -> neighbor indices (the single symmetric adjacency list;
    /// duplicate-free, unordered).</summary>
    private readonly List<List<int>> _indexToNodeNeighborIndices = [];

    /// <summary>Set of canonical packed edge IDs - O(1) membership, the edge store.</summary>
    private readonly HashSet<ulong> _edgeIDs = [];
    
    /// <summary>The node equality comparer (never null). Self-edge and duplicate
    /// detection are RELATIVE TO THIS COMPARER (a case-insensitive comparer makes
    /// "A"-"a" a rejected self-edge).</summary>
    public IEqualityComparer<TNode> NodeComparer { get; } 
        = comparer ?? throw new ArgumentNullException(nameof(comparer));

    /// <summary>Node count (IReadOnlyList).</summary>
    public int Count
        => _indexToNode.Count;

    /// <summary>Node count (alias).</summary>
    public int NodeCount
        => _indexToNode.Count;

    /// <summary>Edge count (each undirected edge counted once).</summary>
    public int EdgeCount
        => _edgeIDs.Count;

    /// <summary>All nodes in index order.</summary>
    public IEnumerable<TNode> Nodes
        => _indexToNode;
    
    /// <summary>
    /// [DEFECTIVE - see the file banner and reference §5] Intended: all leaf nodes
    /// (degree 1). Actual: the FIRST L nodes in index order, where L = number of
    /// degree-&lt;2 nodes - the Select-with-index below runs AFTER Where, so idx is the
    /// rank in the filtered sequence, not the original node index.
    /// </summary>
    public IEnumerable<TNode> LeafNodes
        => _indexToNodeNeighborIndices.Where(
            indexList => indexList.Count < 2
        ).Select((_, idx) => _indexToNode[idx]);
    
    /// <summary>
    /// [DEFECTIVE - same bug as LeafNodes] Intended: leaf node indices (degree 1);
    /// actual: the range 0..L-1.
    /// </summary>
    public IEnumerable<int> LeafNodeIndices
        => _indexToNodeNeighborIndices.Where(
            indexList => indexList.Count < 2
        ).Select((_, idx) => idx);

    /// <summary>
    /// Enumerates all edges as unique (node1, node2) pairs.
    /// Each undirected edge appears once.
    /// </summary>
    /// <remarks>Pairs are in canonical (smaller index, larger index) order regardless
    /// of the insertion argument order; the sequence order itself is hash-set order
    /// (unordered across edges).</remarks>
    public IEnumerable<(TNode, TNode)> Edges
    {
        get
        {
            foreach (var edgeId in _edgeIDs)
            {
                var (nodeIndex1, nodeIndex2) = EdgeIdToNodeIndices(edgeId);

                yield return (
                    _indexToNode[nodeIndex1],
                    _indexToNode[nodeIndex2]
                );
            }
        }
    }

    /// <summary>
    /// Return all unique leaf edges in the graph.
    /// A leaf edge is one where at least one endpoint has degree = 1.
    /// An isolated edge (two nodes connected only to each other) also counts as a leaf edge.
    /// Each edge is returned only once.
    /// </summary>
    /// <remarks>UNLIKE the leaf-node queries above, this one is CORRECT: it iterates
    /// the edge-ID set and unpacks true indices. (Under invariant I3, degree 0 cannot
    /// occur in the steady state, so the degree-1 test is exact.)</remarks>
    public IEnumerable<(TNode, TNode)> LeafEdges
    {
        get
        {
            foreach (var edgeId in _edgeIDs)
            {
                var (i, j) = EdgeIdToNodeIndices(edgeId);

                var degI = _indexToNodeNeighborIndices[i].Count;
                var degJ = _indexToNodeNeighborIndices[j].Count;

                // If either endpoint is degree 1, this is a leaf edge
                if (degI == 1 || degJ == 1)
                    yield return (_indexToNode[i], _indexToNode[j]);
            }
        }
    }

    /// <summary>The node at the given dense index (List bounds semantics).</summary>
    public TNode this[int index]
        => _indexToNode[index];


    // =========================================================================================
    // §A4. NODE LIFECYCLE (insertion point, clear, capacity)
    // =========================================================================================

    /// <summary>
    /// Returns the dense index of <paramref name="node"/>, inserting it (with an empty
    /// adjacency list) when absent. The single node-insertion point; all four
    /// containers grow together (invariant I4). O(1) amortized.
    /// </summary>
    private int GetOrAddNodeIndex(TNode node)
    {
        // Node already in graph
        if (_nodeToIndex.TryGetValue(node, out var nodeIndex))
            return nodeIndex;

        // Add new node to graph
        nodeIndex = _indexToNode.Count;

        _indexToNode.Add(node);
        _indexToNodeNeighborIndices.Add([]);
        _nodeToIndex.Add(node, nodeIndex);

        return nodeIndex;
    }


    /// <summary>Removes all nodes and edges, returning the graph to the empty state.</summary>
    public void Clear()
    {
        _nodeToIndex.Clear();

        _indexToNode.Clear();
        _indexToNodeNeighborIndices.Clear();

        _edgeIDs.Clear();
    }

    /// <summary>
    /// Pre-sizes the node/edge containers for a bulk build (capacity hint only - never
    /// shrinks). NOTE: _nodeToIndex is NOT pre-sized (minor omission; the map rehashes
    /// on growth).
    /// </summary>
    public void EnsureCapacity(int nodeCount, int edgeCount)
    {
        if (nodeCount < 0) throw new ArgumentOutOfRangeException(nameof(nodeCount));
        if (edgeCount < 0) throw new ArgumentOutOfRangeException(nameof(edgeCount));

        _indexToNode.Capacity = Math.Max(_indexToNode.Capacity, nodeCount);
        _indexToNodeNeighborIndices.Capacity = Math.Max(_indexToNodeNeighborIndices.Capacity, nodeCount);
        _edgeIDs.EnsureCapacity(edgeCount);
    }


    // =========================================================================================
    // §A5. EDGE MEMBERSHIP QUERIES
    // =========================================================================================

    /// <summary>IPair overload of the edge membership test.</summary>
    public bool ContainsEdge(IPair<TNode> nodePair)
    {
        return ContainsEdge(nodePair.Item1, nodePair.Item2);
    }

    /// <summary>Tuple overload of the edge membership test.</summary>
    public bool ContainsEdge((TNode, TNode) nodePair)
    {
        return ContainsEdge(nodePair.Item1, nodePair.Item2);
    }

    /// <summary>O(1) edge membership test by nodes (two map lookups + one set
    /// lookup); false when either endpoint is absent.</summary>
    public bool ContainsEdge(TNode node1, TNode node2)
    {
        if (!_nodeToIndex.TryGetValue(node1, out var nodeIndex1)) return false;
        if (!_nodeToIndex.TryGetValue(node2, out var nodeIndex2)) return false;

        return ContainsEdgeAt(nodeIndex1, nodeIndex2);
    }

    /// <summary>
    /// O(1) edge membership test by dense indices (canonical packing makes the
    /// argument order irrelevant).
    /// </summary>
    /// <remarks>No release-mode bounds validation (the packer's asserts are
    /// debug-only); out-of-range indices simply probe an absent ID. The commented-out
    /// adjacency-list alternative (O(deg)) is preserved below.</remarks>
    public bool ContainsEdgeAt(int nodeIndex1, int nodeIndex2)
    {
        //return _indexToNodeNeighborIndices[nodeIndex1].Contains(nodeIndex2);

        var edgeId = NodeIndicesToEdgeId(nodeIndex1, nodeIndex2);
        return _edgeIDs.Contains(edgeId);
    }


    // =========================================================================================
    // §A6. EDGE INSERTION
    // =========================================================================================

    /// <summary>IPair overload of AddEdge.</summary>
    public bool AddEdge(IPair<TNode> nodePair)
    {
        return AddEdge(nodePair.Item1, nodePair.Item2);
    }

    /// <summary>Tuple overload of AddEdge.</summary>
    public bool AddEdge((TNode, TNode) nodePair)
    {
        return AddEdge(nodePair.Item1, nodePair.Item2);
    }

    /// <summary>
    /// Adds the undirected edge node1-node2 (nodes created on demand).
    /// </summary>
    /// <returns>True if added; false for comparer-equal endpoints (self-edge,
    /// invariant I1) or an existing edge (invariant I2).</returns>
    public bool AddEdge(TNode node1, TNode node2)
    {
        if (NodeComparer.Equals(node1, node2))
            return false; // self-edge not allowed

        var nodeIndex1 = GetOrAddNodeIndex(node1);
        var nodeIndex2 = GetOrAddNodeIndex(node2);

        return AddEdgeAt(nodeIndex1, nodeIndex2);
    }

    /// <summary>
    /// Adds the undirected edge between two dense indices (List-indexer bounds
    /// semantics; duplicate/self rejection as in AddEdge). Cost O(deg) due to the
    /// AddDistinct linear-scan inserts.
    /// </summary>
    public bool AddEdgeAt(int nodeIndex1, int nodeIndex2)
    {
        if (nodeIndex1 == nodeIndex2) return false;

        var edgeId = NodeIndicesToEdgeId(nodeIndex1, nodeIndex2);
        if (!_edgeIDs.Add(edgeId))
            return false;

        _indexToNodeNeighborIndices[nodeIndex1].AddDistinct(nodeIndex2);
        _indexToNodeNeighborIndices[nodeIndex2].AddDistinct(nodeIndex1);

        return true;
    }


    /// <summary>Bulk insertion from IPair edges.</summary>
    public void AddEdges(IEnumerable<IPair<TNode>> edgeList)
    {
        foreach (var nodePair in edgeList)
            AddEdge(nodePair.Item1, nodePair.Item2);
    }

    /// <summary>Bulk insertion from tuple edges.</summary>
    public void AddEdges(IEnumerable<(TNode, TNode)> edgeList)
    {
        foreach (var nodePair in edgeList)
            AddEdge(nodePair.Item1, nodePair.Item2);
    }

    /// <summary>Bulk insertion from a params array of tuple edges.</summary>
    public void AddEdges(params (TNode, TNode)[] edgeList)
    {
        foreach (var nodePair in edgeList)
            AddEdge(nodePair.Item1, nodePair.Item2);
    }

    /// <summary>
    /// Bulk insertion by dense indices (params array). Self-edges skipped silently;
    /// duplicates rejected by the set. Unique to the undirected graph. No bounds
    /// validation beyond the List indexer.
    /// </summary>
    public void AddEdgesAt(params (int, int)[] edgeList)
    {
        foreach (var (i, j) in edgeList)
        {
            if (i == j) continue;

            var edgeId = NodeIndicesToEdgeId(i, j);
            if (_edgeIDs.Add(edgeId))
            {
                _indexToNodeNeighborIndices[i].AddDistinct(j);
                _indexToNodeNeighborIndices[j].AddDistinct(i);
            }
        }
    }

    /// <summary>Bulk insertion by dense indices (IEnumerable).</summary>
    public void AddEdgesAt(IEnumerable<(int, int)> edgeList)
    {
        foreach (var (i, j) in edgeList)
        {
            if (i == j) continue;

            var edgeId = NodeIndicesToEdgeId(i, j);
            if (_edgeIDs.Add(edgeId))
            {
                _indexToNodeNeighborIndices[i].AddDistinct(j);
                _indexToNodeNeighborIndices[j].AddDistinct(i);
            }
        }
    }


    // =========================================================================================
    // §A7. EDGE REMOVAL AND LEAF-EDGE PRUNING
    // =========================================================================================

    /// <summary>IPair overload of RemoveEdge.</summary>
    public bool RemoveEdge(IPair<TNode> nodePair)
    {
        return RemoveEdge(nodePair.Item1, nodePair.Item2);
    }

    /// <summary>Tuple overload of RemoveEdge.</summary>
    public bool RemoveEdge((TNode, TNode) nodePair)
    {
        return RemoveEdge(nodePair.Item1, nodePair.Item2);
    }

    /// <summary>
    /// Removes the undirected edge node1-node2 by nodes (indices re-resolved on each
    /// call, so this overload is robust against index churn between calls); deletes
    /// either endpoint that becomes isolated (invariant I3).
    /// </summary>
    public bool RemoveEdge(TNode node1, TNode node2)
    {
        if (!_nodeToIndex.TryGetValue(node1, out var nodeIndex1)) return false;
        if (!_nodeToIndex.TryGetValue(node2, out var nodeIndex2)) return false;

        return RemoveEdgeAt(nodeIndex1, nodeIndex2);
    }

    /// <summary>
    /// Removes the undirected edge between two dense indices, deleting either endpoint
    /// that becomes isolated.
    /// </summary>
    /// <remarks>
    /// [ANALYSIS NOTE - STALE-INDEX BUG, same defect as the directed sibling's
    /// RemoveEdge] The second isolation check reads <c>nodeIndex2</c> AFTER a potential
    /// <c>RemoveNodeAt(nodeIndex1)</c>. Swap-removal moves the LAST node into slot
    /// nodeIndex1 and drops the last slot, so index lastIdx becomes INVALID - if
    /// nodeIndex2 == lastIdx, the check indexes the shrunk list and throws
    /// ArgumentOutOfRangeException. Trigger: nodeIndex1 becomes isolated AND
    /// nodeIndex1 != lastIdx AND nodeIndex2 == lastIdx. Minimal failing case: the
    /// two-node graph {A(0)-B(1)} - RemoveEdge(A, B) isolates A, RemoveNodeAt(0) moves
    /// B into slot 0 and shrinks the count to 1, and the check of nodeIndex2 = 1
    /// throws. Fix: capture the dst isolation flag BEFORE removing src, then re-locate
    /// the target node (see reference §4.3). When nodeIndex2 &lt; lastIdx the method is
    /// correct.
    /// </remarks>
    public bool RemoveEdgeAt(int nodeIndex1, int nodeIndex2)
    {
        var edgeId = NodeIndicesToEdgeId(nodeIndex1, nodeIndex2);
        if (!_edgeIDs.Remove(edgeId))
            return false;

        _indexToNodeNeighborIndices[nodeIndex1].RemoveBySwap(nodeIndex2);
        _indexToNodeNeighborIndices[nodeIndex2].RemoveBySwap(nodeIndex1);

        // Clean up isolated nodes
        if (_indexToNodeNeighborIndices[nodeIndex1].Count == 0) RemoveNodeAt(nodeIndex1);
        if (_indexToNodeNeighborIndices[nodeIndex2].Count == 0) RemoveNodeAt(nodeIndex2);

        return true;
    }

    /// <summary>
    /// Removes all leaf edges whose endpoints satisfy <paramref name="filterFunc"/>.
    /// </summary>
    /// <remarks>
    /// SINGLE PASS, NO CASCADE: the leaf edges are snapshotted once (via the CORRECT
    /// LeafEdges enumeration); edges that become leaf edges as a consequence of these
    /// removals are NOT removed. The snapshot holds NODE pairs (not indices), and
    /// RemoveEdge re-resolves indices per call - robust against the swap-removal churn
    /// between iterations; an edge whose endpoint node was already removed by an
    /// earlier iteration resolves to false and is silently skipped. NOTE: each
    /// RemoveEdge call is subject to the RemoveEdgeAt stale-index defect above.
    /// </remarks>
    public void RemoveLeafEdges(Func<TNode, TNode, bool> filterFunc)
    {
        var nodePairs =
            LeafEdges.Where(nodePair =>
                filterFunc(nodePair.Item1, nodePair.Item2)
            ).ToArray();

        foreach (var nodePair in nodePairs)
            RemoveEdge(nodePair);
    }


    // =========================================================================================
    // §A8. NODE MEMBERSHIP AND REMOVAL
    // =========================================================================================

    /// <summary>Node membership test (comparer-based).</summary>
    public bool ContainsNode(TNode node)
    {
        return _nodeToIndex.ContainsKey(node);
    }

    
    /// <summary>
    /// Removes a node and all its incident edges.
    /// </summary>
    /// <remarks>
    /// [ANALYSIS NOTE - REDUNDANT PRE-STRIP] This method strips the neighbors'
    /// adjacency references FIRST (but neither the node's own list nor the edge IDs),
    /// then delegates to <see cref="RemoveNodeAt"/>, which repeats the adjacency strip
    /// from the node's own (still intact) neighbor list and removes the edge IDs and
    /// the node. The second strip therefore calls RemoveBySwap with entries that were
    /// just removed - harmless only if the extension tolerates MISSING elements
    /// (guarded no-op). The pre-strip is redundant: RemoveNodeAt alone suffices (the
    /// directed sibling's RemoveNode delegates directly).
    /// </remarks>
    public bool RemoveNode(TNode node)
    {
        if (!_nodeToIndex.TryGetValue(node, out var nodeIndex))
            return false;

        // Remove all edges incident to this node
        var neighborIndices =
            _indexToNodeNeighborIndices[nodeIndex].ToArray();

        foreach (var neighbor in neighborIndices)
            _indexToNodeNeighborIndices[neighbor].RemoveBySwap(nodeIndex);

        RemoveNodeAt(nodeIndex);
        return true;
    }

    /// <summary>
    /// Removes the node at the given dense index with all its incident edges, using
    /// SWAP-REMOVAL (the last node moves into the vacated slot; its dictionary entry,
    /// its neighbors' lists and its packed edge IDs are patched; the last slot is
    /// dropped) - O(deg(removed) + deg(moved)), no bulk shifting.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the index is out of
    /// range.</exception>
    /// <remarks>
    /// PATCHING SEQUENCE (invariant I4): (1) purge all incident edges (reciprocal
    /// adjacency entries + edge IDs) from a snapshot of the node's own list; (2) drop
    /// the node->index mapping; (3) if not the last slot, move the last node in and
    /// patch its dictionary entry plus - for every neighbor of the MOVED node -
    /// replace lastIdx by index in the neighbor's list and re-pack the edge ID. The
    /// removed node cannot be among the moved node's neighbors (its edges were purged
    /// first), so no stale-index patch cases arise WITHIN this method. The
    /// "Only remove existing" comment is defensive: the old ID (lastIdx, neighbor) is
    /// always present when reached (the edge survives in the moved node's live list).
    /// </remarks>
    public void RemoveNodeAt(int index)
    {
        if (index < 0 || index >= _indexToNode.Count)
            throw new ArgumentOutOfRangeException(nameof(index));

        // Remove node and related edges
        var node = _indexToNode[index];

        // 1) Remove all edgeIDs incident to this node and remove neighbor references
        var neighborsToRemove = _indexToNodeNeighborIndices[index].ToArray(); // snapshot
        foreach (var neighbor in neighborsToRemove)
        {
            // Remove the neighbor reference to this node
            _indexToNodeNeighborIndices[neighbor].RemoveBySwap(index);

            // Remove the edge ID for (index, neighbor)
            var removedEdgeId = NodeIndicesToEdgeId(index, neighbor);
            _edgeIDs.Remove(removedEdgeId);
        }

        // Now remove the node mapping
        _nodeToIndex.Remove(node);

        var lastIdx = _indexToNode.Count - 1;
        if (index != lastIdx)
        {
            // Move last node into this slot
            var lastNode = _indexToNode[lastIdx];
            var lastNodeNeighbors = _indexToNodeNeighborIndices[lastIdx];

            // Place last node data into index slot
            _indexToNode[index] = lastNode;
            _indexToNodeNeighborIndices[index] = lastNodeNeighbors;

            // Update dictionary mapping for the moved node
            _nodeToIndex[lastNode] = index;

            // For every neighbor of the moved node, update their neighbor sets and update edge IDs:
            var neighborsOfMoved = lastNodeNeighbors.ToArray(); // snapshot
            foreach (var neighbor in neighborsOfMoved)
            {
                // Update neighbor sets: replace lastIdx with index
                var neighborSet = _indexToNodeNeighborIndices[neighbor];

                // remove old ref
                neighborSet.RemoveBySwap(lastIdx);

                // add new ref
                neighborSet.AddDistinct(index);

                // Update _edgeIDs: remove old entry (lastIdx, neighbor) and add new (index, neighbor)
                var oldEdgeId = NodeIndicesToEdgeId(lastIdx, neighbor);

                // Only remove existing; some edges may have been removed earlier
                _edgeIDs.Remove(oldEdgeId);

                var newEdgeId = NodeIndicesToEdgeId(index, neighbor);
                _edgeIDs.Add(newEdgeId);
            }
        }

        // Remove last node storage (either duplicated slot or the moved-from last)
        _indexToNode.RemoveAt(lastIdx);
        _indexToNodeNeighborIndices.RemoveAt(lastIdx);
    }


    // =========================================================================================
    // §A9. INDEX, DEGREE, AND NEIGHBOR QUERIES
    // =========================================================================================

    /// <summary>Dense index of the node - THROWS KeyNotFoundException when absent
    /// (use <see cref="TryGetNodeIndex"/> for the safe variant).</summary>
    public int GetNodeIndex(TNode node)
    {
        return _nodeToIndex[node];
    }

    /// <summary>Degree of the node (0 when absent - absent nodes are silently treated
    /// as degree-0 throughout the query API).</summary>
    public int GetNodeDegree(TNode node)
    {
        return _nodeToIndex.TryGetValue(node, out var nodeIndex)
            ? _indexToNodeNeighborIndices[nodeIndex].Count : 0;
    }

    /// <summary>Degree by dense index (List-indexer bounds semantics).</summary>
    public int GetNodeDegreeAt(int nodeIndex)
    {
        return _indexToNodeNeighborIndices[nodeIndex].Count;
    }
    
    /// <summary>Neighbor INDICES by node (empty when absent). Returns the LIVE
    /// internal list as IReadOnlyList - O(1), no copy; order is adjacency-list order
    /// (scrambled by swap-removals).</summary>
    public IReadOnlyList<int> GetNodeNeighborIndices(TNode node)
    {
        return _nodeToIndex.TryGetValue(node, out var nodeIdx)
            ? _indexToNodeNeighborIndices[nodeIdx]
            : [];
    }

    /// <summary>Neighbor INDICES by dense index (live internal list).</summary>
    public IReadOnlyList<int> GetNodeNeighborIndicesAt(int nodeIndex)
    {
        return _indexToNodeNeighborIndices[nodeIndex];
    }
    
    /// <summary>Neighbors of the node (empty when absent). Lazy LINQ projection -
    /// snapshot before mutating the graph.</summary>
    public IEnumerable<TNode> GetNodeNeighbors(TNode node)
    {
        if (!_nodeToIndex.TryGetValue(node, out var nodeIndex))
            return [];

        return _indexToNodeNeighborIndices[nodeIndex]
            .Select(
                i => _indexToNode[i]
            );
    }

    /// <summary>Neighbors by dense index (lazy projection).</summary>
    public IEnumerable<TNode> GetNodeNeighborsAt(int nodeIndex)
    {
        return _indexToNodeNeighborIndices[nodeIndex]
            .Select(
                i => _indexToNode[i]
            );
    }
    
    // =========================================================================================
    // §A10. WEIGHTED NEIGHBOR QUERIES
    //
    //  [ANALYSIS NOTE - SYMMETRIC-FUNCTION REQUIREMENT] Both variants call
    //  edgeWeightFunc(queriedNode, neighbor). For an undirected edge {u, v} the same
    //  edge is relaxed as f(u, v) when u expands and f(v, u) when v expands: an
    //  ASYMMETRIC weight function makes the two directions disagree, and every finder
    //  sees an inconsistent graph. Symmetric functions (e.g. Euclidean distance) are
    //  the intended and safe usage.
    // =========================================================================================

    /// <summary>Neighbors of the node, each paired with
    /// <c>edgeWeightFunc(node, neighbor)</c> (see the section banner).</summary>
    public IEnumerable<(TWeight, TNode)> GetNodeWeightedNeighbors<TWeight>(TNode node, Func<TNode, TNode, TWeight> edgeWeightFunc)
    {
        if (!_nodeToIndex.TryGetValue(node, out var nodeIndex))
            return [];

        return _indexToNodeNeighborIndices[nodeIndex]
            .Select(
                i => (edgeWeightFunc(node, _indexToNode[i]), _indexToNode[i])
            );
    }
    
    /// <summary>Neighbors by dense index, weighted (same convention).</summary>
    public IEnumerable<(TWeight, TNode)> GetNodeWeightedNeighborsAt<TWeight>(int nodeIndex, Func<TNode, TNode, TWeight> edgeWeightFunc)
    {
        var node = _indexToNode[nodeIndex];

        return _indexToNodeNeighborIndices[nodeIndex]
            .Select(
                i => (edgeWeightFunc(node, _indexToNode[i]), _indexToNode[i])
            );
    }
    
    /// <summary>
    /// Returns the node minimizing <paramref name="distanceFunc"/> to the query node.
    /// [ANALYSIS NOTE] Delegates to the index variant, which returns -1 for an EMPTY
    /// graph - this wrapper then indexes [-1] and throws. Ties resolve to the lowest
    /// index. O(V) distance evaluations.
    /// </summary>
    public TNode GetNearestNode(TNode node, Func<TNode, TNode, double> distanceFunc)
    {
        var nodeIndex = GetNearestNodeIndex(node, distanceFunc);

        return _indexToNode[nodeIndex];
    }
    
    /// <summary>
    /// Dense index of the node nearest to the query node under
    /// <paramref name="distanceFunc"/> (-1 when the graph is empty; ties -> lowest
    /// index). Linear scan, O(V).
    /// </summary>
    public int GetNearestNodeIndex(TNode node, Func<TNode, TNode, double> distanceFunc)
    {
        var nodeIndex = -1;
        var minDistance = double.PositiveInfinity;

        for (var i = 0; i < _indexToNode.Count; i++)
        {
            var distance = distanceFunc(node, _indexToNode[i]);

            if (minDistance <= distance) continue;

            nodeIndex = i;
            minDistance = distance;
        }

        return nodeIndex;
    }

    
    // =========================================================================================
    // §A11. TRY-GET / TRY-REMOVE QUERIES (snapshotting variants)
    // =========================================================================================

    /// <summary>Dense index of the node, if present.</summary>
    public bool TryGetNodeIndex(TNode node, out int index)
    {
        return _nodeToIndex.TryGetValue(node, out index);
    }

    /// <summary>Neighbors of the node, materialized to an array. False (empty) when
    /// the node is absent.</summary>
    public bool TryGetNodeNeighbors(TNode node, out IReadOnlyList<TNode> nodeNeighbors)
    {
        if (!_nodeToIndex.TryGetValue(node, out var nodeIndex))
        {
            nodeNeighbors = [];
            return false;
        }

        nodeNeighbors = GetNodeNeighborsAt(nodeIndex).ToArray();
        return true;
    }

    /// <summary>Neighbors by dense index, materialized; False (empty) when the index
    /// is out of range.</summary>
    public bool TryGetNodeNeighborsAt(int nodeIndex, out IReadOnlyList<TNode> nodeNeighbors)
    {
        if (nodeIndex < 0 || nodeIndex >= _indexToNode.Count)
        {
            nodeNeighbors = [];
            return false;
        }

        nodeNeighbors = GetNodeNeighborsAt(nodeIndex).ToArray();
        return true;
    }

    
    /// <summary>
    /// Removes a node, reporting its neighbors (captured BEFORE removal) through the
    /// out parameter. False (empty) when the node is absent. Unique to the undirected
    /// graph.
    /// </summary>
    public bool TryRemoveNode(TNode node, out IReadOnlyList<TNode> removedNeighbors)
    {
        if (!_nodeToIndex.TryGetValue(node, out var nodeIndex))
        {
            removedNeighbors = [];
            return false;
        }

        removedNeighbors = GetNodeNeighborsAt(nodeIndex).ToArray();

        RemoveNodeAt(nodeIndex);
        return true;
    }

    /// <summary>Index-based variant of <see cref="TryRemoveNode"/>; False (empty) when
    /// the index is out of range.</summary>
    public bool TryRemoveNodeAt(int nodeIndex, out IReadOnlyList<TNode> removedNeighbors)
    {
        if (nodeIndex < 0 || nodeIndex >= _indexToNode.Count)
        {
            removedNeighbors = [];
            return false;
        }

        removedNeighbors = GetNodeNeighborsAt(nodeIndex).ToArray();

        RemoveNodeAt(nodeIndex);
        return true;
    }


    // =========================================================================================
    // §A12. CHAIN DECOMPOSITION - GetEdgeChains
    //
    //  Partitions the edges into maximal chains whose INTERIOR nodes have degree
    //  exactly 2; chain endpoints are leaves (degree 1) or junctions (degree >= 3).
    //  Two passes:
    //   * PASS 1 (from end nodes): for every node of degree != 2 (> 0), walk each
    //     incident edge and extend through degree-2 nodes (choosing, at each step, the
    //     neighbor that is NOT the previous node) until a node of degree != 2 is
    //     reached. A cycle through a junction is emitted as a chain that STARTS AND
    //     ENDS at that junction (the junction is appended twice).
    //   * PASS 2 (cycles): every edge NOT consumed by pass 1 - necessarily an edge
    //     whose BOTH endpoints have degree 2 (any edge touching a degree-!=2 node is
    //     consumed in pass 1, since pass 1 iterates every end node and marks every one
    //     of its incident edges visited) - i.e. edges of pure all-degree-2 components
    //     (simple cycles). The walk extends via the same 2-neighbor rule and breaks on
    //     a visited edge or on closure back to the start.
    //  SAFETY OF PASS 2 (unlike the directed sibling's pass 2, which has no in-degree
    //  guard): every node the walk ENTERS is entered via a previously-unvisited edge;
    //  an unvisited edge at pass-2 time has both endpoints of degree 2; hence
    //  neighbors[] always has exactly two distinct entries and the
    //  "neighbors[0] == prev ? neighbors[1] : neighbors[0]" access cannot go out of
    //  range. (Full proof in the reference document §10.)
    //  CYCLE REPRESENTATION: a pure cycle is emitted as the open chain of ALL its
    //  nodes; the closing edge is consumed but implicit (wrap-around understood).
    //  Buffers are rented from ArrayPool with capacity = node count. Theoretical
    //  overflow corner: a pass-1 chain that appends its start node twice (a cycle
    //  through a junction carrying a CHORD, so that all n nodes lie on the cycle)
    //  reaches n+1 entries - one past the rented capacity when n is an exact power of
    //  two (ArrayPool buckets are powers of two). See reference §10/§12.
    //  Cost: O(V + E) with one hash-set membership per edge.
    // =========================================================================================

    /// <summary>
    /// Use the adjacency graph of a set of edges to divide the graph into
    /// a list of edge-chains. Each edge-chain is a connected set of edges
    /// where each of the two end nodes of the chian is either a leaf
    /// (has one neighbor) or a junction (has more than two neighbors).
    /// Aside from the two end nodes, any other node inside an edge chain
    /// has exactly two neighbors.
    /// </summary>
    /// <returns></returns>
    /// <remarks>[Original summary preserved verbatim - "chian" is a typo for "chain".
    /// See the section banner above for the algorithm, the pass-2 safety argument,
    /// and the buffer-corner caveat.]</remarks>
    public IReadOnlyList<List<TNode>> GetEdgeChains()
    {
        var chains = new List<List<TNode>>(EdgeCount);
        var visitedEdges = new HashSet<ulong>(EdgeCount);
        var n = _indexToNode.Count;

        // ---- Step 1: chains from leaves/junctions ----
        // End nodes: degree != 2 and > 0 (leaves and junctions; isolated excluded
        // defensively - impossible under invariant I3 in the steady state).
        var endNodes = Enumerable.Range(0, n)
            .Where(i =>
            {
                var deg = _indexToNodeNeighborIndices[i].Count;
                return deg != 2 && deg > 0; // exclude isolated nodes
            }).ToArray();

        foreach (var startIndex in endNodes)
        {
            // One chain per incident edge of the end node (each marked visited
            // immediately, whether or not the walk extends).
            foreach (var neighborIndex in _indexToNodeNeighborIndices[startIndex])
            {
                var edgeId = NodeIndicesToEdgeId(startIndex, neighborIndex);
                if (!visitedEdges.Add(edgeId)) continue;

                var buffer = ArrayPool<int>.Shared.Rent(n);
                var len = 0;
                buffer[len++] = startIndex;
                buffer[len++] = neighborIndex;

                int prevIndex = startIndex, currIndex = neighborIndex;

                // Extend while the current node is INTERNAL (degree exactly 2):
                // continue via the neighbor we did not come from.
                while (_indexToNodeNeighborIndices[currIndex].Count == 2)
                {
                    var neighbors = _indexToNodeNeighborIndices[currIndex];
                    var next = neighbors[0] == prevIndex ? neighbors[1] : neighbors[0];

                    var nextEdge = NodeIndicesToEdgeId(currIndex, next);
                    if (!visitedEdges.Add(nextEdge)) break;

                    buffer[len++] = next;
                    prevIndex = currIndex;
                    currIndex = next;
                }

                chains.Add(ToNodeList(buffer, len));
                ArrayPool<int>.Shared.Return(buffer);
            }
        }

        // ---- Step 2: cycles ----
        // Remaining unvisited edges: pure all-degree-2 components (see the section
        // banner for why nothing else can survive pass 1).
        foreach (var edgeId in _edgeIDs)
        {
            if (!visitedEdges.Add(edgeId)) continue;
            var (nodeIndex, neighborIndex) = EdgeIdToNodeIndices(edgeId);

            var buffer = ArrayPool<int>.Shared.Rent(n);
            var len = 0;
            buffer[len++] = nodeIndex;
            buffer[len++] = neighborIndex;

            int prevIndex = nodeIndex, currIndex = neighborIndex;

            while (true)
            {
                var neighbors = _indexToNodeNeighborIndices[currIndex];
                var next = neighbors[0] == prevIndex ? neighbors[1] : neighbors[0];

                var nextEdge = NodeIndicesToEdgeId(currIndex, next);
                if (!visitedEdges.Add(nextEdge)) break;
                if (next == nodeIndex) break; // closed cycle

                buffer[len++] = next;
                prevIndex = currIndex;
                currIndex = next;
            }

            chains.Add(ToNodeList(buffer, len));
            ArrayPool<int>.Shared.Return(buffer);
        }

        return chains;

        // helper: convert buffer to a List<TNode>
        List<TNode> ToNodeList(int[] buffer, int length)
        {
            var result = new List<TNode>(length);
            for (var k = 0; k < length; k++)
                result.Add(_indexToNode[buffer[k]]);
            return result;
        }
    }


    // =========================================================================================
    // §A13. PATH-FINDER FACTORY FAMILY
    //
    //  Eight factories producing the finders of §B-§I bound to this graph. The three
    //  preprocessing-based finders (ALT / CH / HL) run their Preprocess inside the
    //  factory; ANY subsequent graph mutation silently invalidates that
    //  preprocessing.
    // =========================================================================================

    /// <summary>A* search with a caller-supplied heuristic (§B).</summary>
    public UndirectedAStarPathFinder<TNode> GetAStarPathFinder(Func<TNode, TNode, double> edgeWeightFunc, Func<TNode, TNode, double> heuristic)
    {
        return new UndirectedAStarPathFinder<TNode>(
            this,
            edgeWeightFunc,
            heuristic
        );
    }

    /// <summary>ALT (A* + landmarks) with preprocessing over the first
    /// <paramref name="landmarkCount"/> nodes (§C).</summary>
    public UndirectedAStarWithLandmarksPathFinder<TNode> GetAStarWithLandmarksPathFinder(Func<TNode, TNode, double> edgeWeightFunc, int landmarkCount)
    {
        var pathFinder = new UndirectedAStarWithLandmarksPathFinder<TNode>(
            this,
            edgeWeightFunc
        );

        pathFinder.Preprocess(landmarkCount);

        return pathFinder;
    }

    /// <summary>Bidirectional A* (§D).</summary>
    public UndirectedBidirectionalAStarPathFinder<TNode> GetBidirectionalAStarPathFinder(Func<TNode, TNode, double> edgeWeightFunc, Func<TNode, TNode, double> heuristic)
    {
        return new UndirectedBidirectionalAStarPathFinder<TNode>(
            this,
            edgeWeightFunc,
            heuristic
        );
    }

    /// <summary>Bidirectional Dijkstra (§E).</summary>
    public UndirectedBidirectionalDijkstraPathFinder<TNode> GetBidirectionalDijkstraPathFinder(Func<TNode, TNode, double> edgeWeightFunc)
    {
        return new UndirectedBidirectionalDijkstraPathFinder<TNode>(
            this,
            edgeWeightFunc
        );
    }

    /// <summary>Breadth-first (unweighted) search (§F).</summary>
    public UndirectedBreadthFirstPathFinder<TNode> GetBreadthFirstPathFinder()
    {
        return new UndirectedBreadthFirstPathFinder<TNode>(this);
    }

    /// <summary>Contraction-hierarchies finder with preprocessing (§G - currently a
    /// stub; see the class analysis there).</summary>
    public UndirectedContractionHierarchiesPathFinder<TNode> GetContractionHierarchiesPathFinder(Func<TNode, TNode, double> edgeWeightFunc)
    {
        var pathFinder = new UndirectedContractionHierarchiesPathFinder<TNode>(
            this,
            edgeWeightFunc
        );

        pathFinder.Preprocess();

        return pathFinder;
    }

    /// <summary>Dijkstra search (§H).</summary>
    public UndirectedDijkstraPathFinder<TNode> GetDijkstraPathFinder(Func<TNode, TNode, double> edgeWeightFunc)
    {
        return new UndirectedDijkstraPathFinder<TNode>(
            this, 
            edgeWeightFunc
        );
    }

    /// <summary>Hub-labeling finder with preprocessing (§I - currently a stub; see
    /// the class analysis there).</summary>
    public UndirectedHubLabelingPathFinder<TNode> GetHubLabelingPathFinder(Func<TNode, TNode, double> edgeWeightFunc)
    {
        var pathFinder = new UndirectedHubLabelingPathFinder<TNode>(
            this, 
            edgeWeightFunc
        );

        pathFinder.Preprocess();

        return pathFinder;
    }


    // =========================================================================================
    // §A14. ENUMERATION (IReadOnlyList<TNode> support)
    // =========================================================================================

    /// <summary>Enumerates the nodes in index order (IReadOnlyList support).</summary>
    public IEnumerator<TNode> GetEnumerator()
    {
        return _indexToNode.GetEnumerator();
    }

    /// <summary>Non-generic enumeration support (delegates to the generic
    /// enumerator).</summary>
    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}