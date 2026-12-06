namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.GeometricAlgebra.CGA5D;

public abstract class Cga5DkVectorGeometry(double[] scalars, MultivectorNullSpaceKind nullSpaceKind)
    : Cga5DMultivectorGeometry(scalars, nullSpaceKind)
{
    public abstract int Grade { get; }
}