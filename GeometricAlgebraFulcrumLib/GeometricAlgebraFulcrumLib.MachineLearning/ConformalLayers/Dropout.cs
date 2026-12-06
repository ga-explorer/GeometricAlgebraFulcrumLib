namespace GeometricAlgebraFulcrumLib.Modeling.Research.ConformalLayers
{
    public sealed class Dropout : ILayer
    {
        private readonly double p;
        private readonly Random rng;
        private bool[] mask;

        public Dropout(double probability, Random rng)
        {
            p = probability;
            this.rng = rng;
        }

        public Vector Forward(Vector input, bool training)
        {
            if (!training) return input;

            mask = new bool[input.Dim];
            var y = new Vector(input.Dim);

            for (int i = 0; i < input.Dim; i++)
            {
                mask[i] = rng.NextDouble() > p;
                y[i] = mask[i] ? input[i] / (1 - p) : 0;
            }
            return y;
        }

        public Vector Backward(Vector gradOutput)
        {
            var grad = new Vector(gradOutput.Dim);
            for (int i = 0; i < grad.Dim; i++)
                grad[i] = mask[i] ? gradOutput[i] : 0;
            return grad;
        }

        public void Update(double lr) { }
    }
}
