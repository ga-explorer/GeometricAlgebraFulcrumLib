//namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators.Samples
//{
//    public static class Samples
//    {
//        public static void Example1()
//        {
//            int n = 20;
//            double[,] distances = GenerateDistanceMatrix(data);

//            var rng = new Random();
//            var oscillators = Enumerable
//                .Range(0, n)
//                .Select(i => new Oscillator(i, rng))
//                .ToList();

//            var phaseFunc = new ConcavePhaseFunction(3.0);
//            var coupling = new RelationalCoupling(
//                distances,
//                theta: 0.2,
//                ce: 0.1,
//                ci: 0.05);

//            var engine = new Soon1ClusteringEngine(
//                oscillators,
//                phaseFunc,
//                coupling);

//            var clusters = engine.Run();

//            foreach (var c in clusters)
//                Console.WriteLine($"Cluster: {string.Join(", ", c)}");

//        }
//    }
//}
