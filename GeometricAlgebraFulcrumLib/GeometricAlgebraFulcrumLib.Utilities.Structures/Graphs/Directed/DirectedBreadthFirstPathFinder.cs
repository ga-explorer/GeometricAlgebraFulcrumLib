namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Graphs.Directed
{
    // =========================================================================================
    // §C. DIRECTEDBREADTHFIRSTPATHFINDER - UNWEIGHTED SHORTEST PATH (BFS)
    //
    //  Textbook BFS: FIFO queue, visit-on-enqueue, parent map; the first dequeue of
    //  the goal yields the minimum-EDGE-COUNT path. The base class receives the
    //  constant unit weight (_, _) => 1.0, so the reported cost equals the edge count
    //  (path.Count - 1). start == goal returns ([start], 0). Correct only when all
    //  edges should count equally.
    // =========================================================================================

    /// <summary>
    /// Computes the shortest path in a directed graph with unit weights
    /// using Breadth-First Search (BFS).
    /// 
    /// Characteristics:
    /// - Assumes all edges have equal weight (treated as 1).
    /// - Returns the path with the minimum number of edges.
    /// - Time complexity: O(V + E).
    /// - Space complexity: O(V).
    /// 
    /// Recommended when all edges are unweighted or equally weighted.
    /// </summary>
    public class DirectedBreadthFirstPathFinder<TNode>(DirectedAdjacencyGraph<TNode> graph) : 
        DirectedPathFinder<TNode>(graph, (_, _) => 1.0)
        where TNode : notnull
    {
        /// <summary>
        /// BFS from <paramref name="start"/>; on the first dequeue of
        /// <paramref name="goal"/> reconstructs the parent chain.
        /// </summary>
        /// <remarks>visited is comparer-based (NodeComparer); cameFrom uses default
        /// TNode equality (see the base-class note). Returns ([], +inf) when the goal
        /// is unreachable.</remarks>
        public override (List<TNode> Path, double Cost) FindPath(TNode start, TNode goal)
        {
            var q = new Queue<TNode>();
            var visited = new HashSet<TNode>(Graph.NodeComparer);
            var cameFrom = new Dictionary<TNode, TNode>();

            q.Enqueue(start);
            visited.Add(start);

            while (q.Count > 0)
            {
                var current = q.Dequeue();
                if (Graph.NodeComparer.Equals(current, goal))
                {
                    // Reconstruct start -> goal by walking the parent chain backwards.
                    var path = new List<TNode>();
                    var node = goal;
                    while (cameFrom.ContainsKey(node))
                    {
                        path.Add(node);
                        node = cameFrom[node];
                    }
                    path.Add(start);
                    path.Reverse();
                    return (path, path.Count - 1);
                }

                foreach (var neighbor in Graph.GetNodeOutNeighbors(current))
                {
                    if (visited.Add(neighbor))
                    {
                        cameFrom[neighbor] = current;
                        q.Enqueue(neighbor);
                    }
                }
            }

            return (new List<TNode>(), double.PositiveInfinity);
        }
    }
}