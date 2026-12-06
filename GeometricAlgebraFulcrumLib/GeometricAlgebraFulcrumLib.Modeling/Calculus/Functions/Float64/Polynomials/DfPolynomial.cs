using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;

namespace GeometricAlgebraFulcrumLib.Modeling.Calculus.Functions.Float64.Polynomials;

[method: MethodImpl(MethodImplOptions.AggressiveInlining)]
public abstract class DfPolynomial(LinFloat64Vector scalarCoefficients) :
    DifferentialCustomFunction(false)
{
    public int Degree
        => Math.Max(ScalarCoefficients.LastIndex, 0);

    public LinFloat64Vector ScalarCoefficients { get; } = scalarCoefficients;

    public bool IsZero
        => ScalarCoefficients.IsZero;

    public override bool IsConstant
        => ScalarCoefficients.IsZero ||
           ScalarCoefficients.Count == 1 && ScalarCoefficients.FirstIndex == 0;


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override Tuple<bool, DifferentialFunction> TrySimplify()
    {
        return new Tuple<bool, DifferentialFunction>(false, this);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override DifferentialFunction Simplify()
    {
        return this;
    }
}