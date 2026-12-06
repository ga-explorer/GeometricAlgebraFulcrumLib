namespace GeometricAlgebraFulcrumLib.Modeling.Research.ConformalLayers
{
    public sealed class AveragePooling : ILayer
    {
        private readonly int groupSize;
        private Vector lastInput;

        public AveragePooling(int groupSize)
        {
            this.groupSize = groupSize;
        }

        public Vector Forward(Vector input, bool training)
        {
            lastInput = input;
            int outDim = input.Dim / groupSize;
            var y = new Vector(outDim);

            for (int i = 0; i < outDim; i++)
            {
                double sum = 0;
                for (int j = 0; j < groupSize; j++)
                    sum += input[i * groupSize + j];
                y[i] = sum / groupSize;
            }
            return y;
        }

        public Vector Backward(Vector gradOutput)
        {
            var grad = new Vector(lastInput.Dim);
            for (int i = 0; i < gradOutput.Dim; i++)
            for (int j = 0; j < groupSize; j++)
                grad[i * groupSize + j] = gradOutput[i] / groupSize;
            return grad;
        }

        public void Update(double lr) { }
    }
}
