namespace GeometricAlgebraFulcrumLib.Modeling.Research.ConformalLayers.Samples;

public static class TrainExample
{
    public static void Example1()
    {
        var rng = new Random(0);

        var net = new TrainableConformalNetwork();
        net.Add(new ConformalLinear(4, rng));
        net.Add(new ConformalActivation());
        net.Add(new Dropout(0.2, rng));
        net.Add(new ConformalLinear(4, rng));

        var loss = new MSELoss();

        for (int epoch = 0; epoch < 1000; epoch++)
        {
            var x = new Vector(new[] { 0.5, -0.2, 0.1, 0.9 });
            var target = new Vector(new[] { 0.1, 0.0, 0.0, 0.1 });

            var y = net.Forward(x, training: true);
            var l = loss.Forward(y, target);

            net.Backward(loss.Backward());
            net.Update(0.01);

            if (epoch % 100 == 0)
                Console.WriteLine($"Epoch {epoch}, Loss = {l:F6}");
        }
    }
}