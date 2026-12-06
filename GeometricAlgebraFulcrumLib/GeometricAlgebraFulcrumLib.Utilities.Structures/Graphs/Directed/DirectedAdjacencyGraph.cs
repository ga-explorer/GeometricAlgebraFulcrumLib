// =============================================================================================
//  DirectedAdjacencyGraph.cs  (file also contains the directed path-finder family)
// ---------------------------------------------------------------------------------------------
//  Index-based directed adjacency graph with O(1) edge membership, O(1)-amortized node
//  insertion, swap-removal node deletion, chain decomposition, and a family of nine
//  shortest-path finders (BFS / Dijkstra / A* / bidirectional x2 / ALT / CH / HL over
//  a common abstract base).
//
//  REPRESENTATION (n nodes, m edges; node = arbitrary TNode with an IEqualityComparer)
//  ---------------------------------------------------------------------------
//   * _nodeToIndex           : TNode -> int          (hash map, comparer-based)
//   * _indexToNode           : int -> TNode          (dense array = IReadOnlyList order)
//   * _indexToNodeOut/In...  : int -> List<int>      (adjacency lists by index)
//   * _edgeIDs               : HashSet<ulong>        (packed (src,dst) pairs)
//  EDGES ARE PACKED into a single ulong: low 32 bits = source index, high 32 bits =
//  target index - O(1) membership, O(m) memory, no per-edge objects.
//
//  STRUCTURAL INVARIANTS (enforced by the mutators)
//  ------------------------------------------------
//   I1. No self-loops (AddEdge rejects comparer-equal endpoints; the ID packer
//       Debug.Asserts sourceIndex != targetIndex).
//   I2. No duplicate edges (HashSet.Add rejects; adjacency lists kept duplicate-free
//       via AddDistinct).
//   I3. No isolated nodes (RemoveEdge / RemoveNodeAt delete nodes that lose their
//       last incident edge) - every node in the graph has degree >= 1.
//   I4. Index-space coherence: _nodeToIndex, _indexToNode, both adjacency lists and
//       all packed edge IDs always refer to the same index space (maintained by the
//       swap-removal logic of RemoveNodeAt).
//
//  MUTATION MODEL - SWAP REMOVAL (the key performance trick, and the source of the
//  RemoveEdge bug documented below): RemoveNodeAt(i) overwrites slot i with the LAST
//  node, patches that node's dictionary entry, its neighbors' adjacency lists and all
//  its packed edge IDs, then drops the last slot. O(deg + deg(moved)) with no bulk
//  shifts - but it INVALIDATES every index > the removed index's new count, which
//  RemoveEdge forgets (see the [ANALYSIS NOTE] on RemoveEdge).
//
//  PATH-FINDER FAMILY (§B-§J below; all share the DirectedPathFinder<TNode> base)
//  ---------------------------------------------------------------------------
//   §B DirectedPathFinder               abstract base: graph + weight func + FindPath
//   §C BreadthFirst                     unweighted, O(V+E), optimal edge count
//   §D Dijkstra                         non-negative weights, optimal
//   §E A*                               heuristic-guided, optimal for admissible h
//   §F Bidirectional Dijkstra           correct (exhaustion argument) but no early stop
//   §G Bidirectional A*                 ditto + heuristic
//   §H ALT (A* + Landmarks)             PLACEHOLDER-QUALITY: constant heuristic bug
//   §I Contraction Hierarchies          STUB: identity order, no shortcuts, fake path
//   §J Hub Labeling                     STUB: self-labels only, returns +infinity
//  Correctness matrix and per-algorithm analysis in the reference document §5-§8.
//
//  GROUPING MAP (class blocks re-ordered - semantically neutral in C#; all code
//  identical). ORIGINAL ORDER: Graph, A*, ALT, BiA*, BiDijkstra, BFS, CH, Dijkstra,
//  HL, PathFinder(base, declared last). NEW ORDER: Graph (§A1-§A13), base (§B),
//  BFS (§C), Dijkstra (§D), A* (§E), BiDijkstra (§F), BiA* (§G), ALT (§H),
//  CH (§I), HL (§J).
// =============================================================================================

using GeometricAlgebraFulcrumLib.Utilities.Structures.Extensions;
using System.Buffers;
using System.Collections;
using System.Diagnostics;

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Graphs.Directed;

/// <summary>
/// A simple directed adjacency graph.
/// - No self-loops
/// - No duplicate edges
/// - No isolated nodes (removes them automatically)
/// </summary>
/// <typeparam name="TNode"></typeparam>
/// <remarks>
/// ADDITIONAL NOTES:
/// <list type="bullet">
/// <item><b>Thread safety.</b> None. All mutators (Add/Remove/Clear) and the
/// preprocessed path finders share mutable state; use external synchronization for
/// concurrent access.</item>
/// <item><b>Enumeration order.</b> <see cref="Nodes"/> and the indexer expose the
/// internal index order (insertion order, disturbed by swap-removals);
/// <see cref="Edges"/> follows <see cref="_edgeIDs"/> hash-set order (unordered).</item>
/// <item><b>Preprocessing invalidation.</b> ALT / CH / HL finders cache precomputed
/// state against the graph's index space; ANY subsequent mutation (Add/Remove)
/// silently invalidates it - re-run Preprocess after mutations.</item>
/// <item><b>Consumers.</b> The UAV pipeline (VoronoiMazeSolver2D roadmap);
/// the pipeline-facing parameterless GetAStarPathFinder / GetNearestNodePair /
/// obstacle-aware TryFindPath used by the samples are extension members defined
/// elsewhere.</item>
/// </list>
/// </remarks>
public class DirectedAdjacencyGraph<TNode>(IEqualityComparer<TNode> comparer) :
    IReadOnlyList<TNode> where TNode : notnull
{
    // =========================================================================================
    // §A1. STATIC ID-PACKING HELPERS
    //
    //  Edge identity = one ulong: source index in the LOW 32 bits, target index in the
    //  HIGH 32 bits. Both directions of a pair (u->v and v->u) get distinct IDs, as
    //  required for a DIRECTED graph. The packing assumes indices < 2^31 (the int cast
    //  in the unpacker would produce negatives beyond that) - always true for practical
    //  graphs, but an implicit capacity limit of ~2 billion nodes.
    // =========================================================================================

    /// <summary>
    /// Packs (sourceIndex, targetIndex) into a single edge ID.
    /// </summary>
    /// <remarks>Debug-asserts the graph invariants relevant here: non-negative indices
    /// and source != target (self-loops are structurally forbidden - invariant I1).
    /// The (uint) cast zero-extends the source index so the low half is always
    /// clean.</remarks>
    private static ulong NodeIndicesToEdgeId(int sourceIndex, int targetIndex)
    {
        Debug.Assert(
            sourceIndex >= 0 && targetIndex >= 0 && sourceIndex != targetIndex
        );

        return (uint)sourceIndex | (ulong)targetIndex << 32;
    }

    /// <summary>
    /// Unpacks an edge ID into (sourceIndex, targetIndex).
    /// </summary>
    /// <remarks>Mask = (1UL &lt;&lt; 32) - 1 = 0xFFFFFFFF extracts the low half (the
    /// parenthesized shift is evaluated first, then decremented - the intended
    /// full-low-word mask).</remarks>
    private static (int, int) EdgeIdToNodeIndices(ulong edgeId)
    {
        var sourceIndex = (int)(edgeId & (1UL << 32) - 1);
        var targetIndex = (int)(edgeId >> 32);

        Debug.Assert(sourceIndex >= 0 && targetIndex >= 0);

        return (sourceIndex, targetIndex);
    }


    // =========================================================================================
    // §A2. STATIC FACTORIES
    // =========================================================================================

    /// <summary>Creates an empty graph with the given node comparer.</summary>
    public static DirectedAdjacencyGraph<TNode> Create(IEqualityComparer<TNode> comparer)
        => new(comparer);

    /// <summary>Creates a graph from an edge list (nodes are implied by the edges;
    /// isolated nodes are never created - invariant I3).</summary>
    public static DirectedAdjacencyGraph<TNode> Create(IEqualityComparer<TNode> comparer, IEnumerable<(TNode, TNode)> edgeList)
    {
        var graph = new DirectedAdjacencyGraph<TNode>(comparer);
        graph.AddEdges(edgeList);
        return graph;
    }

    /// <summary>Params-array variant of the edge-list factory.</summary>
    public static DirectedAdjacencyGraph<TNode> Create(IEqualityComparer<TNode> comparer, params (TNode, TNode)[] edgeList)
    {
        var graph = new DirectedAdjacencyGraph<TNode>(comparer);
        graph.AddEdges(edgeList);
        return graph;
    }


    // =========================================================================================
    // §A3. INSTANCE STATE AND PROPERTIES
    //
    //  Five parallel containers form the representation; the primary-constructor
    //  parameter 'comparer' is captured by the field/property initializers (C# 12).
    // =========================================================================================

    /// <summary>Node -> dense index (hash map, uses the graph comparer).</summary>
    private readonly Dictionary<TNode, int> _nodeToIndex = new Dictionary<TNode, int>(comparer);

    /// <summary>Dense index -> node (the IReadOnlyList view; index order = insertion
    /// order, disturbed by swap-removals).</summary>
    private readonly List<TNode> _indexToNode = [];

    /// <summary>Dense index -> out-neighbor indices (adjacency lists, duplicate-free,
    /// unordered - swap-removal scrambles order).</summary>
    private readonly List<List<int>> _indexToNodeOutNeighborIndices = []; // outgoing neighbors

    /// <summary>Dense index -> in-neighbor indices (the transpose adjacency).</summary>
    private readonly List<List<int>> _indexToNodeInNeighborIndices = [];  // incoming neighbors

    /// <summary>Set of packed edge IDs - O(1) membership, the edge store proper.</summary>
    private readonly HashSet<ulong> _edgeIDs = [];

    /// <summary>The node equality comparer (never null - the constructor throws).
    /// NOTE: self-loop and duplicate detection are RELATIVE TO THIS COMPARER
    /// (e.g. a case-insensitive comparer makes "A"->"a" a rejected self-loop).</summary>
    public IEqualityComparer<TNode> NodeComparer { get; }
        = comparer ?? throw new ArgumentNullException(nameof(comparer));

    /// <summary>Node count (IReadOnlyList).</summary>
    public int Count 
        => _indexToNode.Count;
    
    /// <summary>Node count (alias of <see cref="Count"/>).</summary>
    public int NodeCount 
        => _indexToNode.Count;
    
    /// <summary>Edge count.</summary>
    public int EdgeCount 
        => _edgeIDs.Count;

    /// <summary>All nodes in index order.</summary>
    public IEnumerable<TNode> Nodes 
        => _indexToNode;
    
    /// <summary>
    /// Return all leaf nodes in the directed graph.
    /// A leaf node has exactly one incident edge total (in-degree + out-degree = 1).
    /// </summary>
    /// <remarks>Linear scan over the adjacency lists, O(V). By invariant I3 no node has
    /// degree 0, so leaves are exactly the degree-1 nodes (path endpoints and dead-end
    /// tips) - the structures pruned by the Voronoi solver's leaf-edge filter.</remarks>
    public IEnumerable<TNode> LeafNodes
    {
        get
        {
            for (var nodeIndex = 0; nodeIndex < _indexToNode.Count; nodeIndex++)
            {
                var degree = _indexToNodeInNeighborIndices[nodeIndex].Count + _indexToNodeOutNeighborIndices[nodeIndex].Count;
                
                if (degree == 1)
                    yield return _indexToNode[nodeIndex];
            }
        }
    }
    
    /// <summary>
    /// Return all leaf node indices in the directed graph.
    /// A leaf node has exactly one incident edge total (in-degree + out-degree = 1).
    /// </summary>
    /// <remarks>Index-space variant of <see cref="LeafNodes"/> (same scan).</remarks>
    public IEnumerable<int> LeafNodeIndices
    {
        get
        {
            for (var nodeIndex = 0; nodeIndex < _indexToNode.Count; nodeIndex++)
            {
                var degree = _indexToNodeInNeighborIndices[nodeIndex].Count + _indexToNodeOutNeighborIndices[nodeIndex].Count;
                
                if (degree == 1)
                    yield return nodeIndex;
            }
        }
    }

    /// <summary>All directed edges as (source, target) node pairs, in hash-set
    /// (unordered) iteration order.</summary>
    public IEnumerable<(TNode, TNode)> Edges
    {
        get
        {
            foreach (var edgeId in _edgeIDs)
            {
                var (src, dst) = EdgeIdToNodeIndices(edgeId);
                yield return (_indexToNode[src], _indexToNode[dst]);
            }
        }
    }

    /// <summary>
    /// Return all directed leaf edges.
    /// A directed edge (u→v) is a leaf edge if either u or v is a leaf node
    /// (in-degree + out-degree = 1).
    /// </summary>
    /// <remarks>An edge between TWO leaves is yielded once (single membership test per
    /// edge). One full pass over all edges with two degree lookups each, O(m).</remarks>
    public IEnumerable<(TNode, TNode)> LeafEdges
    {
        get
        {
            foreach (var edgeId in _edgeIDs)
            {
                var (srcIndex, dstIndex) = EdgeIdToNodeIndices(edgeId);

                var degSrc = _indexToNodeInNeighborIndices[srcIndex].Count + _indexToNodeOutNeighborIndices[srcIndex].Count;
                var degDst = _indexToNodeInNeighborIndices[dstIndex].Count + _indexToNodeOutNeighborIndices[dstIndex].Count;

                if (degSrc == 1 || degDst == 1)
                    yield return (_indexToNode[srcIndex], _indexToNode[dstIndex]);
            }
        }
    }

    /// <summary>The node at the given dense index (IReadOnlyList indexer; List bounds
    /// semantics - throws ArgumentOutOfRangeException when out of range).</summary>
    public TNode this[int index] 
        => _indexToNode[index];


    // =========================================================================================
    // §A4. NODE LIFECYCLE
    // =========================================================================================

    /// <summary>
    /// Returns the dense index of <paramref name="node"/>, inserting it (with empty
    /// adjacency lists) when absent.
    /// </summary>
    /// <remarks>The single node-insertion point: all five containers grow together,
    /// preserving invariant I4. O(1) amortized.</remarks>
    private int GetOrAddNodeIndex(TNode node)
    {
        if (_nodeToIndex.TryGetValue(node, out var nodeIndex))
            return nodeIndex;

        nodeIndex = _indexToNode.Count;
        _indexToNode.Add(node);
        _indexToNodeOutNeighborIndices.Add([]);
        _indexToNodeInNeighborIndices.Add([]);
        _nodeToIndex[node] = nodeIndex;

        return nodeIndex;
    }

    /// <summary>Removes ALL nodes and edges, returning the graph to the empty state.</summary>
    public void Clear()
    {
        _nodeToIndex.Clear();
        _indexToNode.Clear();
        _indexToNodeOutNeighborIndices.Clear();
        _indexToNodeInNeighborIndices.Clear();
        _edgeIDs.Clear();
    }


    // =========================================================================================
    // §A5. EDGE QUERY AND MUTATION
    // =========================================================================================

    /// <summary>O(1) edge membership test (two dictionary lookups + one set lookup);
    /// false when either endpoint is absent from the graph.</summary>
    public bool ContainsEdge(TNode source, TNode target)
    {
        if (!_nodeToIndex.TryGetValue(source, out var i)) return false;
        if (!_nodeToIndex.TryGetValue(target, out var j)) return false;

        var edgeId = NodeIndicesToEdgeId(i, j);
        return _edgeIDs.Contains(edgeId);
    }

    /// <summary>
    /// Adds the directed edge source -> target. Nodes are created on demand.
    /// </summary>
    /// <returns>True if added; false if the edge is a comparer-equal self-loop
    /// (invariant I1) or already present (invariant I2).</returns>
    /// <remarks>Cost: O(1) amortized for the map/set operations + O(deg(src)) for the
    /// duplicate-guarded adjacency append (AddDistinct is a linear-scan list
    /// insert).</remarks>
    public bool AddEdge(TNode source, TNode target)
    {
        if (NodeComparer.Equals(source, target))
            return false; // no self-loop

        var srcIndex = GetOrAddNodeIndex(source);
        var dstIndex = GetOrAddNodeIndex(target);

        var edgeId = NodeIndicesToEdgeId(srcIndex, dstIndex);
        if (!_edgeIDs.Add(edgeId))
            return false; // duplicate

        _indexToNodeOutNeighborIndices[srcIndex].AddDistinct(dstIndex);
        _indexToNodeInNeighborIndices[dstIndex].AddDistinct(srcIndex);

        return true;
    }

    /// <summary>Bulk edge insertion (nodes created on demand).</summary>
    public void AddEdges(IEnumerable<(TNode, TNode)> edgeList)
    {
        foreach (var (src, dst) in edgeList)
            AddEdge(src, dst);
    }


    /// <summary>
    /// Removes the directed edge source -> target, deleting either endpoint that
    /// becomes isolated (invariant I3).
    /// </summary>
    /// <returns>True if the edge existed and was removed; false if either endpoint is
    /// absent or the edge does not exist.</returns>
    /// <remarks>
    /// [ANALYSIS NOTE - STALE-INDEX BUG] The second isolation check reads
    /// <c>dstIndex</c> AFTER a potential <c>RemoveNodeAt(srcIndex)</c>. Swap-removal
    /// (see the file banner) moves the LAST node into slot srcIndex and drops the last
    /// slot - so every index equal to the old last index becomes INVALID, and the dst
    /// node may have MOVED. Trigger condition: the source becomes isolated and is
    /// removed while srcIndex != lastIdx AND dstIndex == lastIdx - then the second
    /// check indexes a shrunk list and throws ArgumentOutOfRangeException. This
    /// includes the minimal graph {A -> B}: removing the only edge isolates A
    /// (srcIndex 0, lastIdx 1), RemoveNodeAt(0) moves B into slot 0 and shrinks the
    /// count to 1, and the check of dstIndex = 1 throws. (When dstIndex &lt; lastIdx the
    /// dst node is unmoved and the method is correct.) Fix: capture the dst isolation
    /// flag BEFORE removing src, then re-locate the target:
    /// <code>
    /// var removeDst = _indexToNodeOutNeighborIndices[dstIndex].Count == 0 &amp;&amp;
    ///                 _indexToNodeInNeighborIndices[dstIndex].Count == 0;
    /// /* remove src if isolated ... */
    /// if (removeDst &amp;&amp; _nodeToIndex.TryGetValue(target, out var newDstIndex))
    ///     RemoveNodeAt(newDstIndex);
    /// </code>
    /// Full trace in the reference document, §4.3.
    /// </remarks>
    public bool RemoveEdge(TNode source, TNode target)
    {
        if (!_nodeToIndex.TryGetValue(source, out var srcIndex)) return false;
        if (!_nodeToIndex.TryGetValue(target, out var dstIndex)) return false;

        var edgeId = NodeIndicesToEdgeId(srcIndex, dstIndex);
        if (!_edgeIDs.Remove(edgeId))
            return false;

        // Drop the edge from both adjacency lists (swap-removal: O(deg) search,
        // order-scrambling).
        _indexToNodeOutNeighborIndices[srcIndex].RemoveBySwap(dstIndex);
        _indexToNodeInNeighborIndices[dstIndex].RemoveBySwap(srcIndex);

        // clean isolated nodes
        if (_indexToNodeOutNeighborIndices[srcIndex].Count == 0 && _indexToNodeInNeighborIndices[srcIndex].Count == 0)
            RemoveNodeAt(srcIndex);

        // [STALE dstIndex here - see the remarks above]
        if (_indexToNodeOutNeighborIndices[dstIndex].Count == 0 && _indexToNodeInNeighborIndices[dstIndex].Count == 0)
            RemoveNodeAt(dstIndex);

        return true;
    }
    
    
    /// <summary>Removes a node and all its incident edges (isolated or not).</summary>
    /// <returns>False when the node is absent.</returns>
    public bool RemoveNode(TNode node)
    {
        if (!_nodeToIndex.TryGetValue(node, out var nodeIndex))
            return false;

        RemoveNodeAt(nodeIndex);
        return true;
    }

    /// <summary>
    /// Removes the node at the given dense index with all its incident edges, using
    /// SWAP-REMOVAL: the last node is moved into the vacated slot, its bookkeeping is
    /// patched, and the last slot is dropped - O(deg(removed) + deg(moved)), no bulk
    /// shifting.
    /// </summary>
    /// <param name="index">Dense index to remove.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the index is out of
    /// range.</exception>
    /// <remarks>
    /// PATCHING SEQUENCE (invariant I4): (1) purge all out-edges (patch each target's
    /// in-list + the edge set); (2) purge all in-edges likewise; (3) drop the
    /// node->index mapping; (4) if not the last slot, move the last node into it and
    /// patch its dictionary entry plus, for every neighbor of the MOVED node, replace
    /// the old index lastIdx with the new index in the neighbor's lists and re-pack
    /// its edge IDs. The ToArray() snapshots iterate over lists being mutated.
    /// Self-referential patch cases cannot arise: self-loops are forbidden (I1), and
    /// the removed node's own entries were purged in steps (1)-(2) before the move.
    /// </remarks>
    public void RemoveNodeAt(int index)
    {
        if (index < 0 || index >= _indexToNode.Count)
            throw new ArgumentOutOfRangeException(nameof(index));

        var node = _indexToNode[index];

        // remove all outgoing edges
        foreach (var dst in _indexToNodeOutNeighborIndices[index].ToArray())
        {
            _indexToNodeInNeighborIndices[dst].RemoveBySwap(index);
            _edgeIDs.Remove(NodeIndicesToEdgeId(index, dst));
        }

        // remove all incoming edges
        foreach (var src in _indexToNodeInNeighborIndices[index].ToArray())
        {
            _indexToNodeOutNeighborIndices[src].RemoveBySwap(index);
            _edgeIDs.Remove(NodeIndicesToEdgeId(src, index));
        }

        // remove node mapping
        _nodeToIndex.Remove(node);

        var lastIdx = _indexToNode.Count - 1;
        if (index != lastIdx)
        {
            // Move the last node into the vacated slot ...
            var lastNode = _indexToNode[lastIdx];
            _indexToNode[index] = lastNode;
            _indexToNodeOutNeighborIndices[index] = _indexToNodeOutNeighborIndices[lastIdx];
            _indexToNodeInNeighborIndices[index] = _indexToNodeInNeighborIndices[lastIdx];
            _nodeToIndex[lastNode] = index;

            // update neighbors of moved node
            // (replace lastIdx by index in their lists; re-pack the edge IDs)
            foreach (var dst in _indexToNodeOutNeighborIndices[index].ToArray())
            {
                _indexToNodeInNeighborIndices[dst].RemoveBySwap(lastIdx);
                _indexToNodeInNeighborIndices[dst].AddDistinct(index);

                _edgeIDs.Remove(NodeIndicesToEdgeId(lastIdx, dst));
                _edgeIDs.Add(NodeIndicesToEdgeId(index, dst));
            }

            foreach (var src in _indexToNodeInNeighborIndices[index].ToArray())
            {
                _indexToNodeOutNeighborIndices[src].RemoveBySwap(lastIdx);
                _indexToNodeOutNeighborIndices[src].AddDistinct(index);

                _edgeIDs.Remove(NodeIndicesToEdgeId(src, lastIdx));
                _edgeIDs.Add(NodeIndicesToEdgeId(src, index));
            }
        }

        // Drop the (now duplicate/empty) last slots.
        _indexToNode.RemoveAt(lastIdx);
        _indexToNodeOutNeighborIndices.RemoveAt(lastIdx);
        _indexToNodeInNeighborIndices.RemoveAt(lastIdx);
    }


    // =========================================================================================
    // §A6. DEGREE QUERIES
    // =========================================================================================

    /// <summary>Out-degree of the node (0 when absent - absent nodes are silently
    /// treated as degree-0 throughout the query API).</summary>
    public int GetNodeOutDegree(TNode node)
    {
        return _nodeToIndex.TryGetValue(node, out var nodeIndex)
            ? _indexToNodeOutNeighborIndices[nodeIndex].Count
            : 0;
    }

    /// <summary>In-degree of the node (0 when absent).</summary>
    public int GetNodeInDegree(TNode node)
    {
        return _nodeToIndex.TryGetValue(node, out var nodeIndex)
            ? _indexToNodeInNeighborIndices[nodeIndex].Count
            : 0;
    }


    // =========================================================================================
    // §A7. PLAIN NEIGHBOR QUERIES (by node and by index; lazy projections)
    // =========================================================================================

    /// <summary>Out-neighbors of the node (empty when absent). Lazy LINQ projection of
    /// the index list - snapshot before mutating the graph.</summary>
    public IEnumerable<TNode> GetNodeOutNeighbors(TNode node)
    {
        return _nodeToIndex.TryGetValue(node, out var nodeIndex) 
            ? _indexToNodeOutNeighborIndices[nodeIndex].Select(i => _indexToNode[i]) 
            : [];
    }

    /// <summary>In-neighbors of the node (empty when absent).</summary>
    public IEnumerable<TNode> GetNodeInNeighbors(TNode node)
    {
        return _nodeToIndex.TryGetValue(node, out var nodeIndex) 
            ? _indexToNodeInNeighborIndices[nodeIndex].Select(i => _indexToNode[i]) 
            : [];
    }
    
    /// <summary>Out-neighbors by dense index (no existence check - indexer bounds
    /// semantics apply).</summary>
    public IEnumerable<TNode> GetNodeOutNeighborsAt(int nodeIndex)
    {
        return _indexToNodeOutNeighborIndices[nodeIndex]
            .Select(
                i => _indexToNode[i]
            );
    }
    
    /// <summary>In-neighbors by dense index.</summary>
    public IEnumerable<TNode> GetNodeInNeighborsAt(int nodeIndex)
    {
        return _indexToNodeInNeighborIndices[nodeIndex]
            .Select(
                i => _indexToNode[i]
            );
    }

    /// <summary>Out-neighbor INDICES by node (empty when absent). Returns the live
    /// internal list as IReadOnlyList - O(1), no copy; the order is adjacency-list
    /// order (scrambled by swap-removals).</summary>
    public IReadOnlyList<int> GetNodeOutNeighborIndices(TNode node)
    {
        return _nodeToIndex.TryGetValue(node, out var nodeIdx)
            ? _indexToNodeOutNeighborIndices[nodeIdx]
            : [];
    }
    
    /// <summary>In-neighbor INDICES by node (empty when absent; live internal list).</summary>
    public IReadOnlyList<int> GetNodeInNeighborIndices(TNode node)
    {
        return _nodeToIndex.TryGetValue(node, out var nodeIdx)
            ? _indexToNodeInNeighborIndices[nodeIdx]
            : [];
    }

    /// <summary>Out-neighbor INDICES by dense index (live internal list; no bounds
    /// check beyond the List indexer's).</summary>
    public IReadOnlyList<int> GetNodeOutNeighborIndicesAt(int nodeIndex)
    {
        return _indexToNodeOutNeighborIndices[nodeIndex];
    }
    
    /// <summary>In-neighbor INDICES by dense index (live internal list).</summary>
    public IReadOnlyList<int> GetNodeInNeighborIndicesAt(int nodeIndex)
    {
        return _indexToNodeInNeighborIndices[nodeIndex];
    }

    // =========================================================================================
    // §A8. WEIGHTED NEIGHBOR QUERIES
    //
    //  [ANALYSIS NOTE - WEIGHT-ARGUMENT CONVENTION] All four methods call
    //  edgeWeightFunc(queriedNode, neighbor):
    //    * OUT-neighbors: f(source, target)  - natural (source, target) order;
    //    * IN-neighbors:  f(head, source)    - the edge is neighbor -> queriedNode, so
    //      the function receives (target, source) - REVERSED relative to the edge.
    //  For SYMMETRIC weights (f(u,v) == f(v,u), e.g. Euclidean distance) both are
    //  correct. For ASYMMETRIC directed weights the in-neighbor queries read the wrong
    //  value - and the bidirectional path finders (§F/§G) relax backward edges through
    //  exactly these methods, so THEY ARE CORRECT ONLY FOR SYMMETRIC WEIGHT
    //  FUNCTIONS. See the reference document, §5.4/§11.9.
    // =========================================================================================

    /// <summary>
    /// In-neighbors of the node, each paired with
    /// <c>edgeWeightFunc(node, inNeighbor)</c> (see the section banner for the
    /// argument-order convention).
    /// </summary>
    public IEnumerable<(TWeight, TNode)> GetNodeWeightedInNeighbors<TWeight>(TNode node, Func<TNode, TNode, TWeight> edgeWeightFunc)
    {
        if (!_nodeToIndex.TryGetValue(node, out var nodeIndex))
            return [];

        return _indexToNodeInNeighborIndices[nodeIndex]
            .Select(
                i => (edgeWeightFunc(node, _indexToNode[i]), _indexToNode[i])
            );
    }
    
    /// <summary>
    /// Out-neighbors of the node, each paired with
    /// <c>edgeWeightFunc(node, outNeighbor)</c> = (source, target) order.
    /// </summary>
    public IEnumerable<(TWeight, TNode)> GetNodeWeightedOutNeighbors<TWeight>(TNode node, Func<TNode, TNode, TWeight> edgeWeightFunc)
    {
        if (!_nodeToIndex.TryGetValue(node, out var nodeIndex))
            return [];

        return _indexToNodeOutNeighborIndices[nodeIndex]
            .Select(
                i => (edgeWeightFunc(node, _indexToNode[i]), _indexToNode[i])
            );
    }

    /// <summary>In-neighbors by dense index, weighted (same convention as the by-node
    /// variant).</summary>
    public IEnumerable<(TWeight, TNode)> GetNodeWeightedInNeighborsAt<TWeight>(int nodeIndex, Func<TNode, TNode, TWeight> edgeWeightFunc)
    {
        var node = _indexToNode[nodeIndex];

        return _indexToNodeInNeighborIndices[nodeIndex]
            .Select(
                i => (edgeWeightFunc(node, _indexToNode[i]), _indexToNode[i])
            );
    }
    
    /// <summary>Out-neighbors by dense index, weighted.</summary>
    public IEnumerable<(TWeight, TNode)> GetNodeWeightedOutNeighborsAt<TWeight>(int nodeIndex, Func<TNode, TNode, TWeight> edgeWeightFunc)
    {
        var node = _indexToNode[nodeIndex];

        return _indexToNodeOutNeighborIndices[nodeIndex]
            .Select(
                i => (edgeWeightFunc(node, _indexToNode[i]), _indexToNode[i])
            );
    }

    
    // =========================================================================================
    // §A9. NEAREST-NODE QUERY
    // =========================================================================================

    /// <summary>
    /// Returns the node minimizing <paramref name="distanceFunc"/> to the query node.
    /// </summary>
    /// <remarks>[ANALYSIS NOTE] Delegates to the index variant, which returns -1 for
    /// an EMPTY graph - this wrapper then indexes [-1] and throws
    /// ArgumentOutOfRangeException. Ties resolve to the lowest index (strict
    /// &lt; comparison). O(V) distance evaluations.</remarks>
    public TNode GetNearestNode(TNode node, Func<TNode, TNode, double> distanceFunc)
    {
        var nodeIndex = GetNearestNodeIndex(node, distanceFunc);

        return _indexToNode[nodeIndex];
    }
    
    /// <summary>
    /// Returns the dense index of the node nearest to the query node under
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
    // §A10. TRY-GET QUERIES (node-based and index-based; snapshotting variants of §A7)
    // =========================================================================================

    /// <summary>Dense index of the node, if present.</summary>
    public bool TryGetNodeIndex(TNode node, out int index)
    {
        return _nodeToIndex.TryGetValue(node, out index);
    }
    
    /// <summary>Out-neighbors of the node, materialized to an array (unlike §A7's lazy
    /// projection). False (empty list) when the node is absent.</summary>
    public bool TryGetNodeOutNeighbors(TNode node, out IReadOnlyList<TNode> nodeNeighbors)
    {
        if (!_nodeToIndex.TryGetValue(node, out var nodeIndex))
        {
            nodeNeighbors = [];
            return false;
        }

        nodeNeighbors = GetNodeOutNeighborsAt(nodeIndex).ToArray();
        return true;
    }
    
    /// <summary>In-neighbors of the node, materialized (False/empty when absent).</summary>
    public bool TryGetNodeInNeighbors(TNode node, out IReadOnlyList<TNode> nodeNeighbors)
    {
        if (!_nodeToIndex.TryGetValue(node, out var nodeIndex))
        {
            nodeNeighbors = [];
            return false;
        }

        nodeNeighbors = GetNodeInNeighborsAt(nodeIndex).ToArray();
        return true;
    }

    /// <summary>Out-neighbors by dense index, materialized; False (empty) when the
    /// index is out of range.</summary>
    public bool TryGetNodeOutNeighborsAt(int nodeIndex, out IReadOnlyList<TNode> nodeNeighbors)
    {
        if (nodeIndex < 0 || nodeIndex >= _indexToNode.Count)
        {
            nodeNeighbors = [];
            return false;
        }

        nodeNeighbors = GetNodeOutNeighborsAt(nodeIndex).ToArray();
        return true;
    }
    
    /// <summary>In-neighbors by dense index, materialized; False (empty) when out of
    /// range.</summary>
    public bool TryGetNodeInNeighborsAt(int nodeIndex, out IReadOnlyList<TNode> nodeNeighbors)
    {
        if (nodeIndex < 0 || nodeIndex >= _indexToNode.Count)
        {
            nodeNeighbors = [];
            return false;
        }

        nodeNeighbors = GetNodeInNeighborsAt(nodeIndex).ToArray();
        return true;
    }


    // =========================================================================================
    // §A11. CHAIN DECOMPOSITION - GetEdgeChains
    //
    //  Partitions the edges into maximal "chains": node sequences whose interior
    //  nodes are INTERNAL (in-degree = out-degree = 1), started at non-internal
    //  nodes (sources/sinks/branches). Two passes:
    //   * PASS 1: for every non-internal, non-isolated node i, walk each out-edge
    //     (i -> next) and extend through internal nodes until a non-internal node is
    //     reached. Consumes (marks visited) every traversed edge.
    //   * PASS 2: the remaining unvisited edges (pure internal cycles and structures
    //     only reachable through them); walk following out-degree-1 nodes, breaking on
    //     visited edges or closure back to the start.
    //  CYCLE REPRESENTATION: a pure cycle is emitted as the open chain of ALL its
    //  nodes WITHOUT the closing edge - the wrap-around (last -> first) is implicit.
    //  A cycle through a branch node appears in pass 1 as a chain that starts and
    //  ends at the same node (closed walk).
    //  Buffers are rented from ArrayPool with capacity = node count; chain lengths are
    //  bounded by the node count under invariants I1/I2 (see the reference document
    //  §4.5 for the bound argument and a theoretical power-of-two corner in pass 2).
    //  Cost: O(V + E) with hash-set membership per edge; memory via ArrayPool.
    // =========================================================================================

    /// <summary>
    /// Decomposes the graph's edges into maximal chains (see the section banner for
    /// the algorithm and the cycle representation).
    /// </summary>
    /// <returns>One <c>List&lt;TNode&gt;</c> per chain; empty when the graph has no
    /// edges.</returns>
    public IReadOnlyList<List<TNode>> GetEdgeChains()
    {
        var chains = new List<List<TNode>>(EdgeCount);
        var visitedEdges = new HashSet<ulong>(EdgeCount);

        var n = _indexToNode.Count;

        // Local function to convert an index chain into a List<TNode>
        static List<TNode> ConvertToNodes(
            int[] buffer, int length, List<TNode> indexToNode)
        {
            var result = new List<TNode>(length);
            for (var k = 0; k < length; k++)
                result.Add(indexToNode[buffer[k]]);
            return result;
        }

        // ---- Step 1: Paths starting from end nodes ----
        // (End/branch nodes: anything that is not isolated and not internal.)
        for (var i = 0; i < n; i++)
        {
            var inDegree = _indexToNodeInNeighborIndices[i].Count;
            var outDegree = _indexToNodeOutNeighborIndices[i].Count;

            if (inDegree == 0 && outDegree == 0) continue; // isolated
            if (inDegree == 1 && outDegree == 1) continue; // internal node, skip

            // One chain per out-edge of the end/branch node.
            foreach (var next in _indexToNodeOutNeighborIndices[i])
            {
                var edgeId = NodeIndicesToEdgeId(i, next);
                if (!visitedEdges.Add(edgeId)) continue;

                var buffer = ArrayPool<int>.Shared.Rent(_indexToNode.Count);
                var len = 0;

                buffer[len++] = i;
                buffer[len++] = next;

                var currIndex = next;

                // Extend while the current node is INTERNAL (1-in, 1-out): the chain
                // consumes its unique out-edge and moves on. Stops at the next
                // non-internal node (which is appended as the chain's terminal).
                while (_indexToNodeOutNeighborIndices[currIndex].Count == 1 &&
                       _indexToNodeInNeighborIndices[currIndex].Count == 1)
                {
                    var nextIndex = _indexToNodeOutNeighborIndices[currIndex][0];
                    var nextEdgeId = NodeIndicesToEdgeId(currIndex, nextIndex);
                    if (!visitedEdges.Add(nextEdgeId)) break;

                    buffer[len++] = nextIndex;
                    currIndex = nextIndex;
                }

                chains.Add(ConvertToNodes(buffer, len, _indexToNode));
                ArrayPool<int>.Shared.Return(buffer);
            }
        }

        // ---- Step 2: Remaining cycles ----
        // (Edges no pass-1 chain consumed: pure internal cycles, plus tails feeding
        //  into them. NOTE: the extension test checks OUT-degree only, so the walk may
        //  pass through merge nodes with in-degree >= 2.)
        for (var i = 0; i < n; i++)
        {
            foreach (var next in _indexToNodeOutNeighborIndices[i])
            {
                var edgeId = NodeIndicesToEdgeId(i, next);
                if (!visitedEdges.Add(edgeId)) continue;

                var buffer = ArrayPool<int>.Shared.Rent(_indexToNode.Count);
                var len = 0;

                buffer[len++] = i;
                buffer[len++] = next;

                var currIndex = next;

                while (true)
                {
                    if (_indexToNodeOutNeighborIndices[currIndex].Count != 1)
                        break;

                    var nextIndex = _indexToNodeOutNeighborIndices[currIndex][0];
                    var nextEdgeId = NodeIndicesToEdgeId(currIndex, nextIndex);
                    if (!visitedEdges.Add(nextEdgeId)) break;

                    if (nextIndex == i) // closed cycle
                    {
                        // The closing edge is consumed but NOT appended: the cycle is
                        // returned as an open chain of all its nodes (implicit wrap).
                        break;
                    }

                    buffer[len++] = nextIndex;
                    currIndex = nextIndex;
                }

                chains.Add(ConvertToNodes(buffer, len, _indexToNode));
                ArrayPool<int>.Shared.Return(buffer);
            }
        }

        return chains;
    }

    
    // =========================================================================================
    // §A12. PATH-FINDER FACTORY FAMILY
    //
    //  Eight factories producing the finders of §B-§J bound to this graph. The three
    //  preprocessing-based finders (ALT / CH / HL) run their Preprocess step inside
    //  the factory; note that ANY subsequent graph mutation silently invalidates that
    //  preprocessing (see the class remarks). The pipeline-facing parameterless
    //  GetAStarPathFinder / GetNearestNodePair / obstacle-aware TryFindPath used by
    //  the UAV samples are extension members defined elsewhere.
    // =========================================================================================

    /// <summary>A* search with a caller-supplied heuristic (§E).</summary>
    public DirectedAStarPathFinder<TNode> GetAStarPathFinder(Func<TNode, TNode, double> edgeWeightFunc, Func<TNode, TNode, double> heuristic)
    {
        return new DirectedAStarPathFinder<TNode>(
            this,
            edgeWeightFunc,
            heuristic
        );
    }

    /// <summary>ALT (A* + landmarks) with preprocessing over the first
    /// <paramref name="landmarkCount"/> nodes (§H).</summary>
    public DirectedAStarWithLandmarksPathFinder<TNode> GetAStarWithLandmarksPathFinder(Func<TNode, TNode, double> edgeWeightFunc, int landmarkCount)
    {
        var pathFinder = new DirectedAStarWithLandmarksPathFinder<TNode>(
            this,
            edgeWeightFunc
        );

        pathFinder.Preprocess(landmarkCount);

        return pathFinder;
    }

    /// <summary>Bidirectional A* (§G).</summary>
    public DirectedBidirectionalAStarPathFinder<TNode> GetBidirectionalAStarPathFinder(Func<TNode, TNode, double> edgeWeightFunc, Func<TNode, TNode, double> heuristic)
    {
        return new DirectedBidirectionalAStarPathFinder<TNode>(
            this,
            edgeWeightFunc,
            heuristic
        );
    }

    /// <summary>Bidirectional Dijkstra (§F).</summary>
    public DirectedBidirectionalDijkstraPathFinder<TNode> GetBidirectionalDijkstraPathFinder(Func<TNode, TNode, double> edgeWeightFunc)
    {
        return new DirectedBidirectionalDijkstraPathFinder<TNode>(
            this,
            edgeWeightFunc
        );
    }

    /// <summary>Breadth-first (unweighted) search (§C).</summary>
    public DirectedBreadthFirstPathFinder<TNode> GetBreadthFirstPathFinder()
    {
        return new DirectedBreadthFirstPathFinder<TNode>(this);
    }

    /// <summary>Contraction-hierarchies finder with preprocessing (§I - currently a
    /// stub; see the class analysis there).</summary>
    public DirectedContractionHierarchiesPathFinder<TNode> GetContractionHierarchiesPathFinder(Func<TNode, TNode, double> edgeWeightFunc)
    {
        var pathFinder = new DirectedContractionHierarchiesPathFinder<TNode>(
            this,
            edgeWeightFunc
        );

        pathFinder.Preprocess();

        return pathFinder;
    }

    /// <summary>Dijkstra search (§D).</summary>
    public DirectedDijkstraPathFinder<TNode> GetDijkstraPathFinder(Func<TNode, TNode, double> edgeWeightFunc)
    {
        return new DirectedDijkstraPathFinder<TNode>(
            this, 
            edgeWeightFunc
        );
    }

    /// <summary>Hub-labeling finder with preprocessing (§J - currently a stub; see the
    /// class analysis there).</summary>
    public DirectedHubLabelingPathFinder<TNode> GetHubLabelingPathFinder(Func<TNode, TNode, double> edgeWeightFunc)
    {
        var pathFinder = new DirectedHubLabelingPathFinder<TNode>(
            this, 
            edgeWeightFunc
        );

        pathFinder.Preprocess();

        return pathFinder;
    }


    // =========================================================================================
    // §A13. ENUMERATION (IReadOnlyList<TNode> support)
    // =========================================================================================

    /// <summary>Enumerates the nodes in index order (IReadOnlyList support).</summary>
    public IEnumerator<TNode> GetEnumerator() 
        => _indexToNode.GetEnumerator();
    
    /// <summary>Non-generic enumeration support (delegates to the generic
    /// enumerator).</summary>
    IEnumerator IEnumerable.GetEnumerator() 
        => GetEnumerator();
}