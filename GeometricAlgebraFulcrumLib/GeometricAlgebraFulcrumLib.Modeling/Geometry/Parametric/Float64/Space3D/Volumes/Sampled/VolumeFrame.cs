using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Parametric.Float64.Space3D.Volumes.Sampled;

public readonly struct VolumeFrame(
    double u,
    double v,
    double w,
    LinFloat64Vector3D point,
    LinFloat64Vector3D gradient,
    double value)
{
    public readonly double ParamU = u;
    public readonly double ParamV = v;
    public readonly double ParamW = w;
    public readonly LinFloat64Vector3D Point = point;
    public readonly LinFloat64Vector3D Gradient = gradient;
    public readonly double Value = value;
}