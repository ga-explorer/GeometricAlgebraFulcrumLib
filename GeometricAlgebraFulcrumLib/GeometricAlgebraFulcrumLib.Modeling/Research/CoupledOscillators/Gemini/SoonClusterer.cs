namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators.Gemini
{
    public class SoonClusterer(SoonConfig config)
    {
        private List<OscillatorGroup> _groups;
        private readonly Random _rng = new Random();

        /// <summary>
        /// Runs the clustering algorithm on the provided dataset.
        /// </summary>
        /// <param name="data">List of feature vectors (normalized to [0,1] recommended).</param>
        /// <returns>A dictionary mapping original data indices to Cluster IDs.</returns>
        public Dictionary<int, int> Cluster(List<double[]> data)
        {
            Initialize(data);

            var stableIterations = 0;
            var lastGroupCount = _groups.Count;

            for (var iter = 0; iter < config.MaxIterations; iter++)
            {
                // 1. Identify the next oscillator(s) to fire (Highest Phase) [cite: 354]
                // We pick the single group with the maximum phase.
                var firingGroup = _groups.OrderByDescending(g => g.Phase).First();
                
                // 2. Bring firing group to threshold (Phase = 1.0)
                var timeToFire = 1.0 - firingGroup.Phase;
                
                // 3. Advance all phases by timeToFire
                foreach (var group in _groups)
                {
                    group.Phase += timeToFire;
                    // Numerical stability clamping
                    if (group.Phase > 1.000001) group.Phase = 1.0; 
                }

                // 4. Apply Coupling (Pulse) [cite: 367-369]
                // The firing group (source) affects all other groups (targets).
                ApplyCoupling(firingGroup);

                // 5. Reset firing group
                firingGroup.Phase = 0;

                // 6. Identify Synchronized Oscillators and Merge [cite: 370]
                // Any group that was pulled up to threshold (>= 1.0) by the coupling 
                // is now synchronized with the firing group.
                MergeSynchronizedGroups(firingGroup);

                // Stability Check: If number of groups hasn't changed for a while, we are phase-locked.
                if (_groups.Count == lastGroupCount)
                {
                    stableIterations++;
                    // Heuristic: If stable for N iterations (e.g., equal to number of groups), stop.
                    if (stableIterations > Math.Max(20, _groups.Count * 2)) 
                        break;
                }
                else
                {
                    stableIterations = 0;
                    lastGroupCount = _groups.Count;
                }

                // Optimization: If only 1 group remains, we are done.
                if (_groups.Count == 1) break;
            }

            return BuildResultMap();
        }

        private void Initialize(List<double[]> data)
        {
            _groups = [];
            for (var i = 0; i < data.Count; i++)
            {
                // Initialize phases randomly in [0, 1] [cite: 352]
                _groups.Add(new OscillatorGroup(i, i, data[i], _rng.NextDouble()));
            }
        }

        private void ApplyCoupling(OscillatorGroup source)
        {
            // We iterate backwards to allow safe modification if needed, 
            // though actual merging happens in the next step.
            foreach (var target in _groups)
            {
                if (target == source) continue;

                // Calculate distance between prototypes (centroids) [cite: 394]
                var dist = config.Metric.Calculate(source.Centroid, target.Centroid);
                
                // Calculate Coupling Strength Epsilon  (Eq 13)
                double epsilon = 0;

                if (dist <= config.Delta0)
                {
                    // Excitatory: Pull up
                    // Eq 13 Top: Ce * [1 - (r/delta)^2]
                    var ratio = dist / config.Delta0;
                    epsilon = config.Ce * (1.0 - (ratio * ratio));
                }
                else
                {
                    // Inhibitory: Push down
                    // Eq 13 Bottom: -Ci * [(r - delta)/(1 - delta)]
                    // Assuming max distance is roughly 1.0 for normalized data.
                    // If data isn't normalized, 1.0 should be max_dist.
                    var denom = 1.0 - config.Delta0;
                    if (denom < 0.0001) denom = 0.0001; // Avoid div by zero
                    
                    epsilon = -config.Ci * ((dist - config.Delta0) / denom);
                }

                // Apply dynamic update Eq 2: x_new = B(x_old + epsilon) [cite: 93]
                var x_old = target.GetStateVariable();
                var x_new = x_old + epsilon;

                // The function B(x) constrains x to [0,1] [cite: 127]
                // Note: If x > 1, it fires immediately (handled in Merge step)
                // If x < 0, it resets to basal level.
                if (x_new < 0) x_new = 0;
                
                // We allow x_new > 1 here temporarily to detect synchronization
                target.SetPhaseFromState(x_new);
            }
        }

        private void MergeSynchronizedGroups(OscillatorGroup source)
        {
            // Find all groups that reached threshold due to coupling
            // Note: SetPhaseFromState clamps to 1.0, so we check for 1.0
            var synchronized = _groups.Where(g => g != source && g.Phase >= 0.9999).ToList();

            foreach (var syncGroup in synchronized)
            {
                // Merge syncGroup INTO source [cite: 386]
                source.Merge(syncGroup);
                _groups.Remove(syncGroup);
            }

            // Reset source phase to 0 effectively starts the new cycle
            source.Phase = 0;
        }

        private Dictionary<int, int> BuildResultMap()
        {
            var result = new Dictionary<int, int>();
            var clusterId = 0;
            foreach (var group in _groups)
            {
                foreach (var memberIdx in group.MemberIndices)
                {
                    result[memberIdx] = clusterId;
                }
                clusterId++;
            }
            return result;
        }
    }
}