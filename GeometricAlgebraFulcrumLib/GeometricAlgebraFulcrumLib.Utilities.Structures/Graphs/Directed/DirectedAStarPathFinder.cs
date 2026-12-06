namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Graphs.Directed
{
    // =========================================================================================
    // §E. DIRECTEDASTARPATHFINDER - HEURISTIC-GUIDED SEARCH
    //
    //  Standard A*: priority = g + h(n, goal); goal test on dequeue. Two robustness
    //  properties worth noting:
    //   * LAZY DELETION as in Dijkstra (re-enqueue on improvement);
    //   * NO CLOSED SET: a node whose g improves later is re-expanded ("A* with
    //     re-opening"), which makes the search CORRECT even for heuristics that are
    //     admissible but NOT consistent (the classic textbook variant would need this
    //     too but often omits it).
    //  With h == 0 the algorithm degenerates exactly to Dijkstra (§D).
    // =========================================================================================

    /// <summary>
    /// Computes the shortest path between two nodes in a directed graph
    /// using the A* search algorithm.
    /// 
    /// Characteristics:
    /// - Works on graphs with non-negative edge weights.
    /// - Uses a heuristic to guide the search towards the goal.
    /// - Guarantees the optimal shortest path if the heuristic is admissible (never overestimates).
    /// - Falls back to Dijkstra's behavior if the heuristic always returns 0.
    /// - Time complexity: O((V + E) log V), depending on heuristic accuracy.
    /// 
    /// Recommended for pathfinding when a good heuristic (e.g., Euclidean distance) is available.
    /// </summary>
    public class DirectedAStarPathFinder<TNode>(DirectedAdjacencyGraph<TNode> graph, Func<TNode, TNode, double> edgeWeightFunc, Func<TNode, TNode, double> heuristic) : 
        DirectedPathFinder<TNode>(graph, edgeWeightFunc)
        where TNode : notnull
    {
        private readonly Func<TNode, TNode, double> _heuristic = heuristic ?? throw new ArgumentNullException(nameof(heuristic));

        /// <summary>
        /// A* from <paramref name="start"/>; goal test on dequeue, parent-chain
        /// reconstruction, cost = final gScore[goal].
        /// </summary>
        /// <remarks>Returns ([], +inf) when unreachable. start == goal returns
        /// ([start], 0). gScore/cameFrom use default TNode equality (base-class
        /// note).</remarks>
        public override (List<TNode> Path, double Cost) FindPath(TNode start, TNode goal)
        {
            var open = new PriorityQueue<TNode, double>();
            var cameFrom = new Dictionary<TNode, TNode>();
            var gScore = new Dictionary<TNode, double> { [start] = 0.0 };

            open.Enqueue(start, _heuristic(start, goal));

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
                    // Improvement test without a closed set: re-opening is allowed,
                    // hence correctness even for inconsistent (but admissible) h.
                    if (!gScore.TryGetValue(neighbor, out var prev) || tentative < prev)
                    {
                        cameFrom[neighbor] = current;
                        gScore[neighbor] = tentative;
                        open.Enqueue(neighbor, tentative + _heuristic(neighbor, goal));
                    }
                }
            }

            return (new List<TNode>(), double.PositiveInfinity);
        }
    }
}