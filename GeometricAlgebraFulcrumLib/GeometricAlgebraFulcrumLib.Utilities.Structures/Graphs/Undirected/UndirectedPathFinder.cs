namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Graphs.Undirected
{
    // =========================================================================================
    // §J. UNDIRECTEDPATHFINDER - ABSTRACT BASE
    //
    //  The common contract for the finder family of §B-§I: a bound graph and an
    //  edge-weight function, both exposed as PUBLIC get-only properties with
    //  null-checking initializers (contrast the directed sibling DirectedPathFinder,
    //  which stores the same two dependencies as protected readonly fields - the
    //  public exposure here lets external code holding a finder inspect its
    //  Graph / EdgeWeightFunc, a harmless read-only convenience), plus the SINGLE
    //  abstract FindPath member. No further members exist: no TryFindPath, no
    //  multi-target or all-pairs variants - the family's entire surface is the two
    //  properties + FindPath, and all eight finders of §B-§I implement exactly this.
    //  Declared LAST in the original file (declaration order is semantically neutral
    //  in C#; the directed regeneration places its base ahead of the finders - either
    //  layout is valid).
    // =========================================================================================

    /// <summary>
    /// Abstract base class for shortest path search algorithms on an
    /// undirected adjacency graph. Stores the graph and edge weight
    /// function, and exposes a unified FindPath API.
    /// </summary>
    /// <typeparam name="TNode">The node type of the graph.</typeparam>
    /// <remarks>
    /// ADDITIONAL NOTES:
    /// <list type="bullet">
    /// <item><b>Dependencies.</b> Both primary-constructor arguments are null-checked
    /// in the property initializers (ArgumentNullException with the parameter
    /// name).</item>
    /// <item><b>Weight-function contract.</b> Implementations assume non-negative
    /// weights (the Dijkstra family) and - because an undirected edge is relaxed from
    /// both endpoints - a SYMMETRIC weight function (see §A10 of the graph
    /// class).</item>
    /// <item><b>FindPath semantics.</b> (empty list, +infinity) signals "no path";
    /// start == goal returns ([start], 0) in the complete finders (BFS / Dijkstra /
    /// A*) and is mishandled by the bidirectional pair (see the correctness matrix,
    /// reference §7).</item>
    /// <item><b>Preprocessing finders.</b> ALT / CH / HL add a Preprocess step bound
    /// to the graph's index space - any subsequent graph mutation silently
    /// invalidates it.</item>
    /// </list>
    /// </remarks>
    public abstract class UndirectedPathFinder<TNode>(UndirectedAdjacencyGraph<TNode> graph, Func<TNode, TNode, double> edgeWeightFunc)
        where TNode : notnull
    {
        /// <summary>The bound undirected graph (never null).</summary>
        public UndirectedAdjacencyGraph<TNode> Graph { get; } 
            = graph ?? throw new ArgumentNullException(nameof(graph));

        /// <summary>The edge-weight function (never null). Assumed non-negative by
        /// the Dijkstra-family finders and SYMMETRIC in its arguments by all of them
        /// (undirected edges are relaxed from both endpoints - see §A10).</summary>
        public Func<TNode, TNode, double> EdgeWeightFunc { get; } 
            = edgeWeightFunc ?? throw new ArgumentNullException(nameof(edgeWeightFunc));


        /// <summary>
        /// Find the shortest path between two nodes.
        /// Returns the path as a list of nodes and the path cost.
        /// </summary>
        /// <remarks>Implementations return (empty list, +infinity) when no path
        /// exists. The cost unit is that of the weight function (edge COUNT for the
        /// BFS finder, whose base receives the constant unit weight).</remarks>
        public abstract (List<TNode> Path, double Cost) FindPath(TNode start, TNode goal);
    }
}