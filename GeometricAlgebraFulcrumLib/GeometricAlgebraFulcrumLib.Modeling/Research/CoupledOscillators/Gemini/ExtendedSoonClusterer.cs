namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators.Gemini
{
    
    
    
    // ==================================================================================
    // 4. CLUSTERING ALGORITHM (UPDATED)
    // ==================================================================================
    public class ExtendedSoonClusterer(MetricType metricType)
    {
        private List<ExtendedOscillatorGroup> _groups;
        private List<double[]> _rawData; // Needed for covariance updates
        private DistanceCalculator _distCalc = new DistanceCalculator(metricType);
        private Random _rng = new Random();
        
        // Configuration
        public double Delta0 { get; set; } = 2.0; // Mahalanobis distances are often larger (Chi-sq scale)
        public double Ce { get; set; } = 0.1;
        public double Ci { get; set; } = 0.05;
        public int MaxIterations { get; set; } = 1000;

        public Dictionary<int, int> Cluster(List<double[]> data)
        {
            _rawData = data;
            Initialize();

            for (var iter = 0; iter < MaxIterations; iter++)
            {
                // 1. Identify firing group (Max Phase)
                var firingGroup = _groups.OrderByDescending(g => g.Phase).First();
                var timeToFire = 1.0 - firingGroup.Phase;

                // 2. Advance all
                foreach (var g in _groups)
                {
                    g.Phase += timeToFire;
                    if (g.Phase > 1.0) g.Phase = 1.0;
                }

                // 3. Apply Coupling
                ApplyCoupling(firingGroup);

                // 4. Reset & Merge
                firingGroup.Phase = 0;
                MergeSynchronizedGroups(firingGroup);

                // Stop condition optimization
                if (_groups.Count == 1) break;
            }

            return BuildResultMap();
        }

        private void Initialize()
        {
            _groups = [];
            for (var i = 0; i < _rawData.Count; i++)
            {
                // Init with random phase
                _groups.Add(new ExtendedOscillatorGroup(i, i, _rawData[i], _rng.NextDouble()));
            }
        }

        private void ApplyCoupling(ExtendedOscillatorGroup source)
        {
            foreach (var target in _groups)
            {
                if (target == source) continue;

                // CRITICAL: For Mahalanobis, distance depends on the TARGET's shape
                // Eq 17 context: The firing oscillator excites neighbors based on 
                // how well the firing oscillator fits into the neighbor's cluster distribution.
                // However, symmetric coupling is usually preferred.
                // In prototype clustering, we usually check: dist(source_mean, target_mean)
                
                // Using target's covariance to measure distance from source
                var dist = _distCalc.Calculate(source.Mean, target);

                double epsilon = 0;
                if (dist <= Delta0)
                {
                    var ratio = dist / Delta0;
                    epsilon = Ce * (1.0 - ratio * ratio);
                }
                else
                {
                    // Linear inhibition
                    epsilon = -Ci * ((dist - Delta0) / (1.0 + dist)); 
                }

                var x_old = target.GetStateVariable();
                var x_new = Math.Max(0, x_old + epsilon);
                target.SetPhaseFromState(x_new);
            }
        }

        private void MergeSynchronizedGroups(ExtendedOscillatorGroup source)
        {
            var synchronized = _groups.Where(g => g != source && g.Phase >= 0.9999).ToList();
            
            if (synchronized.Any())
            {
                // Merge indices
                foreach (var syncGroup in synchronized)
                {
                    source.AddMembers(syncGroup.MemberIndices);
                    _groups.Remove(syncGroup);
                }

                // CRITICAL STEP: Recompute Mean and Covariance
                // This allows the cluster to learn its ellipsoidal shape
                source.UpdateStatistics(_rawData);
            }
        }

        private Dictionary<int, int> BuildResultMap()
        {
            var map = new Dictionary<int, int>();
            for (var i = 0; i < _groups.Count; i++)
            {
                foreach (var idx in _groups[i].MemberIndices) map[idx] = i;
            }
            return map;
        }
    }
}