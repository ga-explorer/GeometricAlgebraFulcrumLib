namespace GeometricAlgebraFulcrumLib.Modeling.Research.ConformalLayers
{
    public sealed class TrainableConformalNetwork
    {
        private readonly List<ILayer> layers = new();

        public void Add(ILayer layer) => layers.Add(layer);

        public Vector Forward(Vector x, bool training)
        {
            foreach (var l in layers)
                x = l.Forward(x, training);
            return x;
        }

        public void Backward(Vector grad)
        {
            for (int i = layers.Count - 1; i >= 0; i--)
                grad = layers[i].Backward(grad);
        }

        public void Update(double lr)
        {
            foreach (var l in layers)
                l.Update(lr);
        }
    }
}
