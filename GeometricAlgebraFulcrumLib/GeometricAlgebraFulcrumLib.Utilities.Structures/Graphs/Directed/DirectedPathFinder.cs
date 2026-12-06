namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Graphs.Directed
{
    // =========================================================================================
    // §B. DIRECTEDPATHFINDER - ABSTRACT BASE
    //
    //  The common contract: a bound graph, an edge-weight function (source, target)
    //  -> weight, and the abstract FindPath(start, goal) returning (path, cost);
    //  (empty list, +infinity) signals "no path". Null-checked primary-constructor
    //  captures. NOTE FOR DERIVED CLASSES: most implementations build their working
    //  dictionaries with the DEFAULT TNode equality while testing goals/membership via
    //  Graph.NodeComparer - consistent only when the two comparers agree (the standard
    //  pipeline case). See the reference document, §11.10.
    // =========================================================================================

    /// <summary>
    /// Abstract base class for shortest path search algorithms on a directed adjacency graph.
    /// Provides a unified API with algorithm-specific derived classes.
    /// </summary>
    /// <typeparam name="TNode">The node type of the graph.</typeparam>
    public abstract class DirectedPathFinder<TNode>(
        DirectedAdjacencyGraph<TNode> graph,
        Func<TNode, TNode, double> edgeWeightFunc)
        where TNode : notnull
    {
        /// <summary>The bound graph (never null).</summary>
        protected readonly DirectedAdjacencyGraph<TNode> Graph = graph ?? throw new ArgumentNullException(nameof(graph));

        /// <summary>The edge-weight function (source, target) -> weight (never null).
        /// Assumed non-negative by the Dijkstra-family finders.</summary>
        protected readonly Func<TNode, TNode, double> EdgeWeightFunc = edgeWeightFunc ?? throw new ArgumentNullException(nameof(edgeWeightFunc));

        /// <summary>
        /// Compute the shortest path between two nodes in the directed graph.
        /// Returns the path as a list of nodes and the total path cost.
        /// </summary>
        public abstract (List<TNode> Path, double Cost) FindPath(TNode start, TNode goal);
    }
}