namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Graphs.Directed
{
    // =========================================================================================
    // §F. DIRECTEDBIDIRECTIONALDIJKSTRAPATHFINDER
    //
    //  Forward Dijkstra from start + backward Dijkstra from goal (relaxing IN-edges
    //  via the weighted in-neighbor queries), alternating one expansion each; the
    //  best total is tracked whenever a relaxed node already has a distance in the
    //  other direction.
    //
    //  TERMINATION ANALYSIS: Step ALWAYS returns false - the "if (Step(...)) break"
    //  pattern is a never-firing early-stop - so both searches run to FULL EXHAUSTION
    //  of their queues. This is CORRECT (both distance maps end up exact; for any node
    //  x on the optimal path, whichever direction finalizes x second records
    //  df(x)+db(x) = OPT into best; every recorded total is a real walk length >= OPT;
    //  hence best = OPT, and the final parent chains have exactly that cost) - but it
    //  forfeits the classic bidirectional speedup (stop when topF + topB >= best).
    //  Symmetric-weight requirement: the backward relaxation reads weights through
    //  GetNodeWeightedInNeighbors, which calls f(head, source) - see §A8.
    //  start == goal is NOT special-cased and is mishandled (see §11.8).
    // =========================================================================================

    /// <summary>
    /// Computes the shortest path between two nodes in a directed graph
    /// using Bidirectional Dijkstra's algorithm.
    /// 
    /// Characteristics:
    /// - Runs Dijkstra simultaneously from the source and the target until searches meet.
    /// - Often faster than standard Dijkstra, especially for large sparse graphs.
    /// - Time complexity: approximately half of Dijkstra, O((V + E) log V / 2).
    /// - Space complexity: O(V).
    /// 
    /// Recommended when solving single-source single-target queries on large directed graphs.
    /// </summary>
    /// <remarks>[ANALYSIS NOTE] The claimed early meeting never happens in this
    /// implementation (Step always returns false; both searches exhaust) - correct
    /// results, but the practical speedup over plain Dijkstra is not realized. See
    /// the section banner and the reference document §5.4.</remarks>
    public class DirectedBidirectionalDijkstraPathFinder<TNode>(DirectedAdjacencyGraph<TNode> graph, Func<TNode, TNode, double> edgeWeightFunc) : 
        DirectedPathFinder<TNode>(graph, edgeWeightFunc)
        where TNode : notnull
    {
        /// <summary>
        /// Alternating bidirectional Dijkstra to full exhaustion; path via the
        /// best-meeting node.
        /// </summary>
        public override (List<TNode> Path, double Cost) FindPath(TNode start, TNode goal)
        {
            var forwardPq = new PriorityQueue<TNode, double>();
            var backwardPq = new PriorityQueue<TNode, double>();

            var forwardDist = new Dictionary<TNode, double> { [start] = 0 };
            var backwardDist = new Dictionary<TNode, double> { [goal] = 0 };

            var forwardParent = new Dictionary<TNode, TNode>();
            var backwardParent = new Dictionary<TNode, TNode>();

            forwardPq.Enqueue(start, 0);
            backwardPq.Enqueue(goal, 0);

            var best = double.PositiveInfinity;
            TNode? meeting = default;

            // NOTE: the break conditions never fire (Step returns false); the loop
            // ends when either queue empties. For value-type TNode, `meeting is null`
            // is always false - an unmet search would reconstruct through a bogus
            // default node (§11.12).
            while (forwardPq.Count > 0 && backwardPq.Count > 0)
            {
                if (Step(forwardPq, forwardDist, forwardParent, backwardDist, true, ref best, ref meeting)) break;
                if (Step(backwardPq, backwardDist, backwardParent, forwardDist, false, ref best, ref meeting)) break;
            }

            if (meeting is null) 
                return ([], double.PositiveInfinity);

            return (Reconstruct(forwardParent, backwardParent, start, goal, meeting), best);
        }

        /// <summary>
        /// One expansion step of one direction: dequeue, relax all (out- or in-) edges,
        /// and update the best meeting total whenever a relaxed neighbor is known to
        /// the other direction. Always returns false.
        /// </summary>
        private bool Step(
            PriorityQueue<TNode, double> pq,
            Dictionary<TNode, double> dist,
            Dictionary<TNode, TNode> parent,
            Dictionary<TNode, double> otherDist,
            bool forward,
            ref double best,
            ref TNode? meeting)
        {
            if (pq.Count == 0) return false;

            var current = pq.Dequeue();
            var d = dist[current];

            // Direction selects out-edges (forward) or in-edges (backward; weight
            // convention caveat of §A8 applies).
            var neighbors = forward
                ? Graph.GetNodeWeightedOutNeighbors(current, EdgeWeightFunc)
                : Graph.GetNodeWeightedInNeighbors(current, EdgeWeightFunc);

            foreach (var (w, neighbor) in neighbors)
            {
                var nd = d + w;

                if (!dist.TryGetValue(neighbor, out var old) || nd < old)
                {
                    dist[neighbor] = nd;
                    parent[neighbor] = current;
                    pq.Enqueue(neighbor, nd);
                }

                // Meeting bookkeeping: candidate total through this neighbor.
                if (otherDist.TryGetValue(neighbor, out var od))
                {
                    var total = nd + od;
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
        /// Reconstructs start -> meeting (forward parent chain, reversed via a stack)
        /// then meeting -> goal (backward parent chain - backwardParent[x] is the node
        /// x points TO, so following it walks forward toward the goal).
        /// </summary>
        private List<TNode> Reconstruct(
            Dictionary<TNode, TNode> forwardParent,
            Dictionary<TNode, TNode> backwardParent,
            TNode start, TNode goal, TNode meeting)
        {
            var path = new List<TNode>();

            var stack = new Stack<TNode>();
            var cur = meeting;
            while (!Graph.NodeComparer.Equals(cur, start) && forwardParent.ContainsKey(cur))
            {
                stack.Push(cur);
                cur = forwardParent[cur];
            }
            stack.Push(start);
            while (stack.Count > 0) path.Add(stack.Pop());

            cur = meeting;
            while (!Graph.NodeComparer.Equals(cur, goal) && backwardParent.ContainsKey(cur))
            {
                cur = backwardParent[cur];
                path.Add(cur);
            }

            return path;
        }
    }
}