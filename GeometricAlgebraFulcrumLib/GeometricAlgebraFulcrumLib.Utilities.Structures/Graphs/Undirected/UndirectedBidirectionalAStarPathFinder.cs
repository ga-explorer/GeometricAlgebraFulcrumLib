namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Graphs.Undirected
{
    // =========================================================================================
    // §D. UNDIRECTEDBIDIRECTIONALASTARPATHFINDER
    //
    //  Forward A* from start + backward A* from goal, alternating one expansion each;
    //  best total df(x) + db(x) tracked whenever a relaxed node is known to the other
    //  direction; reconstruction through the best meeting node. TERMINATION ANALYSIS
    //  (identical to the directed sibling): Step ALWAYS returns false - the
    //  "if (Step(...)) break" pattern never fires - so both searches run to FULL
    //  EXHAUSTION. This is CORRECT (both distance maps end up exact; for any node on
    //  an optimal path, whichever direction finalizes it second records OPT into
    //  best; every recorded total is a real walk length >= OPT; hence best = OPT)
    //  but forfeits the bidirectional speedup - the cost is that of TWO full
    //  Dijkstras, i.e. WORSE than one plain Dijkstra. Distances remain true
    //  g-values, so correctness holds for any heuristic (a poor h costs speed, not
    //  optimality). Caveats: start == goal is not special-cased (returns +inf or a
    //  suboptimal cycle); for value-type TNode, `meeting is null` is always false;
    //  symmetric weight function required (§A10).
    // =========================================================================================

    /// <summary>
    /// Computes the shortest path using Bidirectional A* search.
    /// 
    /// Characteristics:
    /// - Runs A* simultaneously from the source and the target.
    /// - Uses a heuristic to focus both searches towards each other.
    /// - Can be significantly faster than A* or Bidirectional Dijkstra when a good heuristic exists.
    /// - Time complexity: O((V + E) log V), often reduced in practice due to pruning.
    /// 
    /// Recommended for large spatial graphs when a good heuristic (e.g., Euclidean distance) is available.
    /// </summary>
    /// <remarks>[ANALYSIS NOTE] The claimed pruning is not realized - Step always
    /// returns false and both searches exhaust (see the section banner and reference
    /// §6.4).</remarks>
    public class UndirectedBidirectionalAStarPathFinder<TNode>(UndirectedAdjacencyGraph<TNode> graph, Func<TNode, TNode, double> edgeWeightFunc, Func<TNode, TNode, double> heuristic) : 
        UndirectedPathFinder<TNode>(graph, edgeWeightFunc)
        where TNode : notnull
    {
        private readonly Func<TNode, TNode, double> _heuristic = heuristic ?? throw new ArgumentNullException(nameof(heuristic));

        /// <summary>
        /// Alternating bidirectional A* to full exhaustion; path via the best-meeting
        /// node (see the class remarks).
        /// </summary>
        public override (List<TNode> Path, double Cost) FindPath(TNode start, TNode goal)
        {
            var forwardPq = new PriorityQueue<TNode, double>();
            var backwardPq = new PriorityQueue<TNode, double>();
            var forwardDist = new Dictionary<TNode, double>(Graph.Count) { [start] = 0 };
            var backwardDist = new Dictionary<TNode, double>(Graph.Count) { [goal] = 0 };
            var forwardParent = new Dictionary<TNode, TNode>();
            var backwardParent = new Dictionary<TNode, TNode>();

            // Seeds prioritized toward each search's own target.
            forwardPq.Enqueue(start, _heuristic(start, goal));
            backwardPq.Enqueue(goal, _heuristic(goal, start));

            var best = double.PositiveInfinity;
            TNode? meeting = default;

            while (forwardPq.Count > 0 && backwardPq.Count > 0)
            {
                if (Step(forwardPq, forwardDist, forwardParent, backwardDist, goal, ref best, ref meeting)) break;
                if (Step(backwardPq, backwardDist, backwardParent, forwardDist, start, ref best, ref meeting)) break;
            }

            if (meeting is null) return (new List<TNode>(), double.PositiveInfinity);

            var path = Reconstruct(forwardParent, backwardParent, start, goal, meeting);
            return (path, best);
        }

        /// <summary>
        /// One expansion of one direction: dequeue, relax all edges, update the best
        /// meeting total for neighbors known to the other direction. Always returns
        /// false (dead early-stop - see the section banner).
        /// </summary>
        private bool Step(
            PriorityQueue<TNode, double> pq,
            Dictionary<TNode, double> dist,
            Dictionary<TNode, TNode> parent,
            Dictionary<TNode, double> otherDist,
            TNode goal,
            ref double best,
            ref TNode? meeting)
        {
            if (pq.Count == 0) return false;

            var current = pq.Dequeue();
            var d = dist[current];

            foreach (var (w, neighbor) in Graph.GetNodeWeightedNeighbors(current, EdgeWeightFunc))
            {
                var nd = d + w;
                if (!dist.TryGetValue(neighbor, out var old) || nd < old)
                {
                    dist[neighbor] = nd;
                    parent[neighbor] = current;
                    // Priority toward THIS direction's target.
                    pq.Enqueue(neighbor, nd + _heuristic(neighbor, goal));
                }
                if (otherDist.TryGetValue(neighbor, out var otherD))
                {
                    var total = nd + otherD;
                    if (total < best)
                    {
                        best = total;
                        meeting = neighbor;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Reconstructs start -> meeting (forward parent chain, stack-reversed) then
        /// meeting -> goal (backward parent chain, which follows edges toward the
        /// goal).
        /// </summary>
        private List<TNode> Reconstruct(
            Dictionary<TNode, TNode> parentF,
            Dictionary<TNode, TNode> parentB,
            TNode start, TNode goal, TNode meeting)
        {
            var path = new List<TNode>();

            var stack = new Stack<TNode>();
            var cur = meeting;
            while (!Graph.NodeComparer.Equals(cur, start) && parentF.ContainsKey(cur))
            {
                stack.Push(cur);
                cur = parentF[cur];
            }
            stack.Push(start);
            while (stack.Count > 0) path.Add(stack.Pop());

            cur = meeting;
            while (!Graph.NodeComparer.Equals(cur, goal) && parentB.ContainsKey(cur))
            {
                cur = parentB[cur];
                path.Add(cur);
            }

            return path;
        }
    }
}
