namespace GeometricAlgebraFulcrumLib.Modeling.Research.ConformalLayers
{
    public sealed class ConformalNetwork
    {
        private readonly List<IConformalLayer> layers = new();

        public void Add(IConformalLayer layer) => layers.Add(layer);

        public Vector Forward(Vector input)
        {
            var x = input;
            foreach (var layer in layers)
                x = layer.Forward(x);
            return x;
        }
    }
}
