namespace GeometricAlgebraFulcrumLib.Modeling.Research.ConformalLayers
{
    public sealed class AssociativeLayer : IConformalLayer
    {
        private readonly int dim;
        private readonly double[,] W;
        private readonly Random rng = new(1);

        public AssociativeLayer(int dimension)
        {
            dim = dimension;
            W = new double[dim, dim];

            for (int i = 0; i < dim; i++)
            for (int j = 0; j < dim; j++)
                W[i, j] = rng.NextDouble() * 0.1;
        }

        public Vector Forward(Vector x)
        {
            var y = new Vector(dim);

            for (int i = 0; i < dim; i++)
            {
                double sum = 0;
                for (int j = 0; j < dim; j++)
                    sum += W[i, j] * Math.Tanh(x[j]);

                y[i] = sum;
            }

            // Conformal normalization (angle-preserving locally)
            return (x + y).Normalize();
        }
    }
}