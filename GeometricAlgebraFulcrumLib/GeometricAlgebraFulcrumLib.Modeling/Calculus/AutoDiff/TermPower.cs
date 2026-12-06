namespace GeometricAlgebraFulcrumLib.Modeling.Calculus.AutoDiff;
#if DOTNET
    [Serializable]
#endif
public class TermPower(Term baseTerm, Term exponent) : Term
{
    /// <summary>
    /// Gets the base term of the power function
    /// </summary>
    public Term Base { get; } = baseTerm;

    /// <summary>
    /// Gets the exponent term of the power function.
    /// </summary>
    public Term Exponent { get; } = exponent;

    /// <inheritdoc />
    public override void Accept(ITermVisitor visitor)
    {
        Guard.NotNull(visitor, nameof(visitor));
        visitor.Visit(this);
    }

    /// <inheritdoc />
    public override TResult Accept<TResult>(ITermVisitor<TResult> visitor)
    {
        Guard.NotNull(visitor, nameof(visitor));


        return visitor.Visit(this);
    }
}