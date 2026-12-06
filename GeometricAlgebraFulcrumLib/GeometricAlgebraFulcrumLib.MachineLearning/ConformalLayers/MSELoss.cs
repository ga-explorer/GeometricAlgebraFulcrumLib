namespace GeometricAlgebraFulcrumLib.Modeling.Research.ConformalLayers
{
    public sealed class MSELoss
    {
        private Vector lastDiff;

        public double Forward(Vector pred, Vector target)
        {
            lastDiff = pred + (-1.0 * target);
            return 0.5 * lastDiff.Data.Sum(x => x * x);
        }

        public Vector Backward()
        {
            return lastDiff;
        }
    }
}
