namespace GeometricAlgebraFulcrumLib.Modeling.Research.ConformalLayers
{
    public sealed class ConformalLinear : ILayer
    {
        private readonly int dim;
        private readonly double[,] W;
        private readonly double[,] gradW;
        private Vector lastInput;

        public ConformalLinear(int dimension, Random rng)
        {
            dim = dimension;
            W = new double[dim, dim];
            gradW = new double[dim, dim];

            for (int i = 0; i < dim; i++)
            for (int j = 0; j < dim; j++)
                W[i, j] = rng.NextDouble() * 0.05;
        }

        public Vector Forward(Vector input, bool training)
        {
            lastInput = input;
            var y = new Vector(dim);

            for (int i = 0; i < dim; i++)
            {
                double sum = 0;
                for (int j = 0; j < dim; j++)
                    sum += W[i, j] * input[j];
                y[i] = sum;
            }
            return y;
        }

        public Vector Backward(Vector gradOutput)
        {
            var gradInput = new Vector(dim);

            for (int i = 0; i < dim; i++)
            {
                for (int j = 0; j < dim; j++)
                {
                    gradW[i, j] += gradOutput[i] * lastInput[j];
                    gradInput[j] += W[i, j] * gradOutput[i];
                }
            }
            return gradInput;
        }

        public void Update(double lr)
        {
            for (int i = 0; i < dim; i++)
            for (int j = 0; j < dim; j++)
            {
                W[i, j] -= lr * gradW[i, j];
                gradW[i, j] = 0;
            }
        }
    }
}
