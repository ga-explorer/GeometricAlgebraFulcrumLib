using GeometricAlgebraFulcrumLib.MetaProgramming.Context;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Evaluators;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.UnitTests.Helpers;

/// <summary>
/// A symbolic evaluator that performs no simplification. It isolates the optimizer's
/// own transformations from CAS behavior.
/// </summary>
public sealed class IdentityMetaExpressionEvaluator :
    IMetaExpressionEvaluator
{
    public MetaContext Context { get; }


    public IdentityMetaExpressionEvaluator(MetaContext context)
    {
        Context = context;
    }


    public bool IsAffineCombination(IMetaExpression expr)
    {
        return false;
    }

    public IMetaExpression Enhance(IMetaExpression expr)
    {
        return expr;
    }

    public IMetaExpression Simplify(IMetaExpression expr)
    {
        return expr;
    }

    public IMetaExpression Simplify(MetaContext context, string exprText)
    {
        throw new NotSupportedException();
    }

    public double EvaluateToFloat64(IMetaExpression expr)
    {
        throw new NotSupportedException();
    }

    public double EvaluateToFloat64(string exprText)
    {
        throw new NotSupportedException();
    }

    public IMetaExpressionEvaluator GetEvaluatorCopy(MetaContext context)
    {
        return new IdentityMetaExpressionEvaluator(context);
    }
}
