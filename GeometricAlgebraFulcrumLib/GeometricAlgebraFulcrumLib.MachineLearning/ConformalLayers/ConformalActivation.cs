namespace GeometricAlgebraFulcrumLib.Modeling.Research.ConformalLayers
{
    public sealed class ConformalActivation : ILayer
    {
        private Vector lastInput;
        private double lastNorm;

        public Vector Forward(Vector input, bool training)
        {
            lastInput = input;
            lastNorm = input.Norm() + 1e-8;

            var y = new Vector(input.Dim);
            for (int i = 0; i < input.Dim; i++)
                y[i] = Math.Tanh(input[i]) / lastNorm;

            return y;
        }

        public Vector Backward(Vector gradOutput)
        {
            var grad = new Vector(gradOutput.Dim);

            for (int i = 0; i < grad.Dim; i++)
            {
                double dtanh = 1.0 - Math.Tanh(lastInput[i]) * Math.Tanh(lastInput[i]);
                grad[i] = gradOutput[i] * dtanh / lastNorm;
            }
            return grad;
        }

        public void Update(double lr) { }
    }
}
