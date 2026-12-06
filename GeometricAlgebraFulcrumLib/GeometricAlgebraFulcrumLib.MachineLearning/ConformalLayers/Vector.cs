namespace GeometricAlgebraFulcrumLib.Modeling.Research.ConformalLayers
{
    public sealed class Vector
    {
        public double[] Data;
        public int Dim => Data.Length;

        public Vector(int dim) => Data = new double[dim];
        public Vector(double[] data) => Data = data.ToArray();

        public double this[int i]
        {
            get => Data[i];
            set => Data[i] = value;
        }

        public static Vector operator +(Vector a, Vector b)
        {
            var r = new Vector(a.Dim);
            for (int i = 0; i < a.Dim; i++) r[i] = a[i] + b[i];
            return r;
        }

        public static Vector operator *(double s, Vector v)
        {
            var r = new Vector(v.Dim);
            for (int i = 0; i < v.Dim; i++) r[i] = s * v[i];
            return r;
        }

        public double Norm() => Math.Sqrt(Data.Sum(x => x * x));

        public Vector Normalize()
        {
            var n = Norm() + 1e-12;
            return (1.0 / n) * this;
        }
    }
}