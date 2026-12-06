namespace GeometricAlgebraFulcrumLib.Modeling.Research.ConformalLayers.Samples;

public static class Samples1
{
    public static void Example1()
    {
        var net = new ConformalNetwork();
        net.Add(new AssociativeLayer(2));
        net.Add(new AssociativeLayer(2));

        var input = new Vector(new[] { 0.5, -0.3 });
        var output = net.Forward(input);

        Console.WriteLine($"Output: [{output[0]:F4}, {output[1]:F4}]");
    }

    public static void Example2()
    {
        var net = new ConformalNetwork();
        net.Add(new AssociativeLayer(3));
        net.Add(new AssociativeLayer(3));

        var clean = new Vector(new[] { 1.0, 0.0, 0.0 });
        var noisy = new Vector(new[] { 1.0, 0.2, -0.1 });

        var c = net.Forward(clean);
        var n = net.Forward(noisy);

        Console.WriteLine($"Clean norm: {c.Norm():F4}");
        Console.WriteLine($"Noisy norm: {n.Norm():F4}");
    }

    public static void Example3()
    {
        var net = new ConformalNetwork();
        for (int i = 0; i < 5; i++)
            net.Add(new AssociativeLayer(4));

        var x = new Vector(new[] { 0.2, 0.8, -0.4, 0.1 });
        var y = net.Forward(x);

        Console.WriteLine("Mapped vector:");
        for (int i = 0; i < y.Dim; i++)
            Console.WriteLine(y[i].ToString("F5"));
    }
}