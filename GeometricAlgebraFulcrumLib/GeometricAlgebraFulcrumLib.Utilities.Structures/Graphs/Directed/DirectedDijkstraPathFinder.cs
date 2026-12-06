namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Graphs.Directed
{
    // =========================================================================================
    // §D. DIRECTEDDIJKSTRAPATHFINDER - CLASSIC DIJKSTRA
    //
    //  Priority-queue Dijkstra with LAZY DELETION (no decrease-key: improved nodes are
    //  simply re-enqueued; stale queue entries are skipped by the gScore test). Optimal
    //  for non-negative weights. start == goal returns ([start], 0) (goal test on
    //  dequeue). Dictionaries are PRE-SIZED to the node count (unlike A*, §E).
    // =========================================================================================

    /// <summary>
    /// Computes the shortest path between two nodes in a directed graph
    /// using Dijkstra's algorithm.
    /// 
    /// Characteristics:
    /// - Works on graphs with non-negative edge weights.
    /// - Guarantees the optimal shortest path.
    /// - Time complexity: O((V + E) log V) using a priority queue.
    /// - Space complexity: O(V).
    /// 
    /// Recommended when no heuristic is available and edge weights are positive.
    /// </summary>
    public class DirectedDijkstraPathFinder<TNode>(DirectedAdjacencyGraph<TNode> graph, Func<TNode, TNode, double> edgeWeightFunc) : 
        DirectedPathFinder<TNode>(graph, edgeWeightFunc)
        where TNode : notnull
    {
        /// <summary>
        /// Dijkstra from <paramref name="start"/> until <paramref name="goal"/> is
        /// dequeued; then parent-chain reconstruction.
        /// </summary>
        /// <remarks>Returns ([], +inf) when unreachable. gScore/cameFrom use default
        /// TNode equality (see the base-class note).</remarks>
        public override (List<TNode> Path, double Cost) FindPath(TNode start, TNode goal)
        {
            var open = new PriorityQueue<TNode, double>();
            var cameFrom = new Dictionary<TNode, TNode>(Graph.Count);
            var gScore = new Dictionary<TNode, double>(Graph.Count)
            {
                [start] = 0.0
            };

            open.Enqueue(start, 0.0);

            while (open.Count > 0)
            {
                var current = open.Dequeue();
                if (Graph.NodeComparer.Equals(current, goal))
                {
                    var path = new List<TNode>();
                    var node = goal;
                    while (cameFrom.ContainsKey(node))
                    {
                        path.Add(node);
                        node = cameFrom[node];
                    }
                    path.Add(start);
                    path.Reverse();
                    return (path, gScore[goal]);
                }

                foreach (var (w, neighbor) in Graph.GetNodeWeightedOutNeighbors(current, EdgeWeightFunc))
                {
                    var tentative = gScore[current] + w;
                    // Skip when already settled-and-better (stale queue entries die
                    // here - lazy deletion).
                    if (gScore.TryGetValue(neighbor, out var prev) && !(tentative < prev)) 
                        continue;
                    
                    cameFrom[neighbor] = current;
                    gScore[neighbor] = tentative;
                    open.Enqueue(neighbor, tentative);
                }
            }

            return ([], double.PositiveInfinity);
        }
    }
}