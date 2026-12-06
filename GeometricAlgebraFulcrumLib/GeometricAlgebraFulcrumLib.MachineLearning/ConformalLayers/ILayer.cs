namespace GeometricAlgebraFulcrumLib.Modeling.Research.ConformalLayers
{
    public interface ILayer
    {
        Vector Forward(Vector input, bool training);
        Vector Backward(Vector gradOutput);
        void Update(double lr);
    }
}
