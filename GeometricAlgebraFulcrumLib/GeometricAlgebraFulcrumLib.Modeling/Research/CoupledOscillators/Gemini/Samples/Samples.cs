namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators.Gemini.Samples;

public static class Samples
{
    public static void Example1()
    {
        // 1. Generate Synthetic Data (Two clusters)
        var data = new List<double[]>();
        var rand = new Random(123);

        // Cluster A: Centered at (0.2, 0.2)
        for (var i = 0; i < 50; i++)
            data.Add([0.2 + (rand.NextDouble() - 0.5) * 0.1, 0.2 + (rand.NextDouble() - 0.5) * 0.1]);

        // Cluster B: Centered at (0.8, 0.8)
        for (var i = 0; i < 50; i++)
            data.Add([0.8 + (rand.NextDouble() - 0.5) * 0.1, 0.8 + (rand.NextDouble() - 0.5) * 0.1]);

        // 2. Configure SOON
        var config = new SoonConfig
        {
            Delta0 = 0.3,    // Resolution parameter [cite: 452]
            Ce = 0.1,        // Excitatory strength
            Ci = 0.05,       // Inhibitory strength [cite: 332]
            MaxIterations = 500,
            Metric = new EuclideanDistance()
        };

        // 3. Run Clustering
        var clusterer = new SoonClusterer(config);
        var labels = clusterer.Cluster(data);

        // 4. Display Results
        Console.WriteLine($"Total Data Points: {data.Count}");
        var distinctClusters = labels.Values.Distinct().Count();
        Console.WriteLine($"Clusters Found: {distinctClusters}");

        // Print first few assignments
        Console.WriteLine("\nSample Assignments:");
        for(var i=0; i<5; i++) Console.WriteLine($"Point {i} (Cluster A): Assigned to {labels[i]}");
        for(var i=50; i<55; i++) Console.WriteLine($"Point {i} (Cluster B): Assigned to {labels[i]}");
    }

    public static void Example2()
    {
        // 1. Generate Ellipsoidal Data
        // Cluster 1: Elongated along X axis
        var data = new List<double[]>();
        var rng = new Random();
        
        for(var i=0; i<100; i++)
            data.Add([rng.NextDouble() * 5.0, rng.NextDouble() * 0.5]);

        // Cluster 2: Elongated along Y axis, shifted
        for(var i=0; i<100; i++)
            data.Add([5.0 + rng.NextDouble() * 0.5, 5.0 + rng.NextDouble() * 5.0]);

        // 2. Run with Mahalanobis
        var clusterer = new ExtendedSoonClusterer(
            MetricType.Mahalanobis
        );
        
        // Mahalanobis distances are unitless (std devs). 
        // Delta0 = 2.0 or 3.0 covers ~95-99% of a Gaussian cluster.
        clusterer.Delta0 = 2.5; 
        
        var results = clusterer.Cluster(data);
        
        Console.WriteLine($"Found {results.Values.Distinct().Count()} clusters.");
    }
}