namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Graphs.Directed
{
    // =========================================================================================
    // §H. DIRECTEDASTARWITHLANDMARKSPATHFINDER - ALT (A*, LANDMARKS, TRIANGLE INEQUALITY)
    //
    //  INTENDED design: preprocess k landmarks with their forward Dijkstra distance
    //  fields d(L, .); query with the lower-bound heuristic
    //      h(n) = max_i | d(L_i, n) - d(L_i, goal) |   <=  d(n, goal)
    //  (directed variant would also use distances TO the landmarks).
    //
    //  [ANALYSIS NOTE - CONSTANT-HEURISTIC BUG] The implemented Heuristic(n) below
    //  computes max_i | d(L_i, START) - d(L_i, GOAL) | - it reads the START and GOAL
    //  distance rows and NEVER uses the query node n. The heuristic is therefore a
    //  CONSTANT over the whole search, the A* priorities order exactly like Dijkstra,
    //  and the landmark machinery delivers NO speedup (results stay correct - it
    //  degenerates to plain Dijkstra with an offset priority). Two further hazards:
    //   * nodes unreachable from a landmark get no dictionary entry; the array default
    //     0 is then used as their "distance" (the conservative filler would need
    //     special handling), corrupting the bounds;
    //   * if START (or goal) is unreachable from every landmark,
    ///    _distFromLandmarks[start] throws KeyNotFoundException.
    //  Landmark selection is the first landmarkCount nodes in index order - not the
    //  standard farthest-point heuristic. Full analysis in the reference document §7.
    // =========================================================================================

    /// <summary>
    /// Computes shortest paths in a directed graph using the ALT algorithm (A*, Landmarks, Triangle inequality).
    /// 
    /// Characteristics:
    /// - Preprocesses the graph by selecting landmarks and computing the shortest path distances from them.
    /// - Heuristic is derived from the triangle inequality using landmark distances.
    /// - Provides stronger heuristics than plain A*, reducing explored nodes significantly.
    /// - Preprocessing time: O(k · (V + E) log V), where k is the number of landmarks.
    /// - Query time: O((V + E) log V), often much faster in practice.
    /// - Space complexity: O(k · V).
    /// 
    /// Recommended for repeated shortest-path queries on large directed graphs.
    /// </summary>
    /// <remarks>[ANALYSIS NOTE] As detailed in the section banner, the implemented
    /// heuristic ignores the query node and is constant - the practical claims in the
    /// summary above are not realized by this implementation. Correctness of RESULTS
    /// is preserved (Dijkstra-equivalent behavior).</remarks>
    public class DirectedAStarWithLandmarksPathFinder<TNode>(DirectedAdjacencyGraph<TNode> graph, Func<TNode, TNode, double> edgeWeightFunc) : 
        DirectedPathFinder<TNode>(graph, edgeWeightFunc)
        where TNode : notnull
    {
        private List<TNode>? _landmarks;
        private Dictionary<TNode, double[]>? _distFromLandmarks;

        /// <summary>
        /// Selects the first <paramref name="landmarkCount"/> nodes (index order) as
        /// landmarks and computes each landmark's full forward Dijkstra distance field,
        /// stored per node as a k-vector (only nodes REACHABLE from a landmark get
        /// entries - see the section banner).
        /// </summary>
        public void Preprocess(int landmarkCount)
        {
            _landmarks = new List<TNode>();
            _distFromLandmarks = new Dictionary<TNode, double[]>();

            // Landmark selection: first k nodes in index order.
            var count = 0;
            foreach (var node in Graph.Nodes)
            {
                _landmarks.Add(node);
                count++;
                if (count >= landmarkCount) break;
            }

            // One full Dijkstra per landmark; per-node rows are allocated with the
            // FINAL landmark count (the list is already complete here).
            for (var li = 0; li < _landmarks.Count; li++)
            {
                var landmark = _landmarks[li];
                var dists = RunDijkstra(landmark);

                foreach (var (n, d) in dists)
                {
                    if (!_distFromLandmarks.TryGetValue(n, out var arr))
                    {
                        arr = new double[_landmarks.Count];
                        _distFromLandmarks[n] = arr;
                    }
                    arr[li] = d;
                }
            }
        }

        /// <summary>
        /// Plain Dijkstra from <paramref name="source"/> over out-edges (lazy
        /// deletion); returns the exact distance field of the reachable subgraph.
        /// </summary>
        private Dictionary<TNode, double> RunDijkstra(TNode source)
        {
            var dist = new Dictionary<TNode, double> { [source] = 0 };
            var pq = new PriorityQueue<TNode, double>();
            pq.Enqueue(source, 0);

            while (pq.Count > 0)
            {
                var u = pq.Dequeue();
                foreach (var (w, v) in Graph.GetNodeWeightedOutNeighbors(u, EdgeWeightFunc))
                {
                    var nd = dist[u] + w;
                    if (!dist.TryGetValue(v, out var old) || nd < old)
                    {
                        dist[v] = nd;
                        pq.Enqueue(v, nd);
                    }
                }
            }

            return dist;
        }

        /// <summary>
        /// ALT query: builds a one-shot A* finder whose heuristic is the (constant -
        /// see the section banner) landmark lower bound, and delegates.
        /// </summary>
        /// <exception cref="InvalidOperationException">Thrown when Preprocess has not
        /// run.</exception>
        public override (List<TNode> Path, double Cost) FindPath(TNode start, TNode goal)
        {
            if (_landmarks is null || _distFromLandmarks is null)
                throw new InvalidOperationException("ALT must be preprocessed first.");

            // [CONSTANT-HEURISTIC BUG] startVec/goalVec are fixed rows; the loop never
            // consults n. Intended: h(n) = max_i | d(L_i, n) - d(L_i, goal) |.
            double Heuristic(TNode n)
            {
                double h = 0;
                var startVec = _distFromLandmarks[start];
                var goalVec = _distFromLandmarks[goal];
                for (var i = 0; i < _landmarks.Count; i++)
                    h = Math.Max(h, Math.Abs(startVec[i] - goalVec[i]));
                return h;
            }

            var astar = new DirectedAStarPathFinder<TNode>(Graph, EdgeWeightFunc, (n, g) => Heuristic(n));
            return astar.FindPath(start, goal);
        }
    }
}