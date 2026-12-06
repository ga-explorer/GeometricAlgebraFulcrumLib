namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Graphs.Undirected
{
    // =========================================================================================
    // §C. UNDIRECTEDASTARWITHLANDMARKSPATHFINDER - ALT
    //
    //  INTENDED design: preprocess k landmarks with Dijkstra distance fields d(L, .);
    //  query with the triangle-inequality lower bound
    //      h(n) = max_i | d(L_i, n) - d(L_i, goal) |  <=  d(n, goal).
    //
    //  [ANALYSIS NOTE - CONSTANT-HEURISTIC BUG, identical to the directed sibling]
    //  The implemented Heuristic(n) reads the START and GOAL distance rows and NEVER
    //  uses the query node n - a constant over the whole search, leaving the queue
    //  order identical to Dijkstra's (correct results, ZERO landmark speedup). Two
    //  further hazards: (i) nodes unreachable from a landmark get no dictionary entry
    //  (their per-node array defaults to 0 - corrupting any bound that did consult
    //  them); in a CONNECTED undirected graph every node is reachable from every
    //  landmark, so this hazard requires disconnection (mazes/roadmaps may be
    //  disconnected!); (ii) if start/goal is unreachable from every landmark,
    //  _distFromLandmarks[start] throws KeyNotFoundException. Landmark selection is
    //  the FIRST k nodes in index order (not the standard farthest-point heuristic).
    //  Fix: replace startVec with _distFromLandmarks[n] in the loop; handle missing
    //  entries conservatively. Full analysis in the reference document §8.
    // =========================================================================================

    /// <summary>
    /// Computes shortest paths using the ALT algorithm (A*, Landmarks, and Triangle inequality).
    /// 
    /// Characteristics:
    /// - Preprocesses the graph by selecting landmarks and computing the shortest path distances from them.
    /// - Heuristic is derived from the triangle inequality using landmark distances.
    /// - Provides stronger heuristics than plain A*, reducing explored nodes significantly.
    /// - Preprocessing time: O(k · (V + E) log V), where k is the number of landmarks.
    /// - Query time: O((V + E) log V), often much faster in practice.
    /// - Space complexity: O(k · V).
    /// 
    /// Recommended for repeated shortest-path queries on large graphs.
    /// </summary>
    /// <remarks>[ANALYSIS NOTE] The practical claims above are not realized: the
    /// implemented heuristic is constant (Dijkstra-equivalent behavior). See the
    /// section banner and reference §8.</remarks>
    public class UndirectedAStarWithLandmarksPathFinder<TNode>(UndirectedAdjacencyGraph<TNode> graph, Func<TNode, TNode, double> edgeWeightFunc) : 
        UndirectedPathFinder<TNode>(graph, edgeWeightFunc)
        where TNode : notnull
    {
        private List<TNode>? _landmarks;
        private Dictionary<TNode, double[]>? _distFromLandmarks;

        /// <summary>
        /// Selects the first <paramref name="landmarkCount"/> nodes (index order) as
        /// landmarks and computes each landmark's full Dijkstra distance field, stored
        /// per node as a k-vector (only REACHABLE nodes get entries - see the section
        /// banner).
        /// </summary>
        public void Preprocess(int landmarkCount)
        {
            _landmarks = [];
            _distFromLandmarks = new Dictionary<TNode, double[]>();

            var count = 0;
            foreach (var node in Graph.Nodes)
            {
                _landmarks.Add(node);
                count++;
                if (count >= landmarkCount) break;
            }

            for (var li = 0; li < _landmarks.Count; li++)
            {
                var landmark = _landmarks[li];
                var dists = RunSingleSourceDijkstra(landmark);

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
        /// Plain Dijkstra from <paramref name="source"/> (lazy deletion); returns the
        /// exact distance field of the reachable subgraph.
        /// </summary>
        private Dictionary<TNode, double> RunSingleSourceDijkstra(TNode source)
        {
            var dist = new Dictionary<TNode, double> { [source] = 0 };
            var pq = new PriorityQueue<TNode, double>();
            pq.Enqueue(source, 0);

            while (pq.Count > 0)
            {
                var u = pq.Dequeue();
                foreach (var (w, v) in Graph.GetNodeWeightedNeighbors(u, EdgeWeightFunc))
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
        /// <remarks>[Minor] The local variable is named <c>dijkstra</c> but constructs
        /// an A* finder - naming remnant.</remarks>
        public override (List<TNode> Path, double Cost) FindPath(TNode start, TNode goal)
        {
            if (_landmarks is null || _distFromLandmarks is null)
                throw new InvalidOperationException("ALT must be preprocessed first.");

            var dijkstra = new UndirectedAStarPathFinder<TNode>(Graph, EdgeWeightFunc, (n, g) => Heuristic(n));
            return dijkstra.FindPath(start, goal);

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
        }
    }
}