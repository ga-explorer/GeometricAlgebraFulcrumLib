using System.Diagnostics;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Evaluators;

/// <summary>
/// Memoizes CAS simplification results of a <see cref="MetaContext"/>.
/// </summary>
/// <remarks>
/// <para>
/// The CAS (Mathematica, AngouriMath, ...) is by far the most expensive component of
/// the engine. The text form of a meta-expression (<c>expr.ToString()</c>) is exactly
/// what is sent to the CAS, so it is used as the cache key: two expressions with the
/// same text always simplify to the same result.
/// </para>
/// <para>
/// Atomic expressions are never sent to the CAS. The cache is bound to one evaluator
/// type and is cleared automatically when the context's evaluator type changes.
/// </para>
/// <para>
/// One cache can be shared by several contexts (see <see cref="MetaContext.GetContextCopy"/>),
/// which matters for search based optimizers that decode thousands of context copies.
/// CAS simplification treats every variable as an opaque symbol, so a cached result is
/// valid in any context; when a result produced in another context is reused, it is
/// rebound to the requesting context by symbol name. If a symbol of the result is
/// missing from the requesting context, the request is treated as a cache miss.
/// </para>
/// </remarks>
public sealed class MetaExpressionSimplificationCache
{
    private readonly Dictionary<string, IMetaExpression> _cache
        = new Dictionary<string, IMetaExpression>();

    private Type? _evaluatorType;

    private readonly Stopwatch _casStopwatch = new Stopwatch();


    /// <summary>
    /// When false every request is forwarded to the CAS (useful for measurements).
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Number of simplification requests received for composite expressions
    /// </summary>
    public long RequestCount { get; private set; }

    /// <summary>
    /// Number of requests answered from the cache
    /// </summary>
    public long HitCount { get; private set; }

    /// <summary>
    /// Number of requests for atomic expressions, answered without calling the CAS
    /// </summary>
    public long SkippedAtomicCount { get; private set; }

    /// <summary>
    /// Number of actual CAS simplification calls
    /// </summary>
    public long CasCallCount { get; private set; }

    /// <summary>
    /// Total time spent inside the CAS
    /// </summary>
    public TimeSpan CasTime
        => _casStopwatch.Elapsed;

    /// <summary>
    /// Number of cached entries
    /// </summary>
    public int Count
        => _cache.Count;

    /// <summary>
    /// Number of cache hits whose result was produced in another context and had to
    /// be rebound to the requesting context
    /// </summary>
    public long ReboundHitCount { get; private set; }


    /// <summary>
    /// The simplified form of <paramref name="expr"/>, from the cache when possible
    /// </summary>
    /// <param name="evaluator">The CAS used on a cache miss; the cache is cleared when its type changes</param>
    /// <param name="expr">The expression; atomic expressions are returned unchanged</param>
    /// <returns>An expression of <paramref name="expr"/>'s context</returns>
    public IMetaExpression Simplify(IMetaExpressionEvaluator evaluator, IMetaExpression expr)
    {
        if (expr.IsAtomic)
        {
            SkippedAtomicCount++;
            return expr;
        }

        RequestCount++;

        var evaluatorType = evaluator.GetType();
        if (_evaluatorType != evaluatorType)
        {
            _cache.Clear();
            _evaluatorType = evaluatorType;
        }

        if (!IsEnabled)
            return CallCas(evaluator, expr);

        var key = expr.ToString() ?? string.Empty;

        if (_cache.TryGetValue(key, out var result))
        {
            if (ReferenceEquals(result.Context, expr.Context))
            {
                HitCount++;
                return result;
            }

            var rebound = TryRebind(result, expr.Context);
            if (rebound is not null)
            {
                HitCount++;
                ReboundHitCount++;
                return rebound;
            }
        }

        result = CallCas(evaluator, expr);

        _cache[key] = result;

        // The simplified form is a fixed point for the purposes of this cache
        var resultKey = result.ToString() ?? string.Empty;
        _cache.TryAdd(resultKey, result);

        return result;
    }

    /// <summary>
    /// Rebuild an expression of another context inside the given context, matching
    /// numbers by value and variables by name. Returns null if a variable is missing.
    /// </summary>
    private static IMetaExpression? TryRebind(IMetaExpression expr, MetaContext context)
    {
        switch (expr)
        {
            case Numbers.IMetaExpressionNumber number:
                return context.GetOrDefineNumber(number.NumberHeadSpecs);

            case Variables.IMetaExpressionVariable variable:
                return context.TryGetVariable(variable.InternalName, out var v) ? v : null;

            case Composite.MetaExpressionCompositeBase composite:
            {
                var args = new List<IMetaExpression>(composite.Count);
                foreach (var arg in composite.Arguments)
                {
                    var newArg = TryRebind(arg, context);
                    if (newArg is null) return null;
                    args.Add(newArg);
                }

                var copy = composite.GetEmptyExpressionCopy(context);
                copy.AppendArguments(args);
                return copy;
            }

            default:
                return null;
        }
    }

    /// <summary>
    /// One timed CAS call
    /// </summary>
    private IMetaExpression CallCas(IMetaExpressionEvaluator evaluator, IMetaExpression expr)
    {
        CasCallCount++;

        _casStopwatch.Start();
        try
        {
            return evaluator.Simplify(expr);
        }
        finally
        {
            _casStopwatch.Stop();
        }
    }

    /// <summary>
    /// Remove all cached results (statistics are kept)
    /// </summary>
    public void Clear()
    {
        _cache.Clear();
    }

    /// <summary>
    /// Reset the counters and the CAS timer (cached results are kept)
    /// </summary>
    public void ResetStatistics()
    {
        RequestCount = 0;
        HitCount = 0;
        ReboundHitCount = 0;
        SkippedAtomicCount = 0;
        CasCallCount = 0;
        _casStopwatch.Reset();
    }

    /// <summary>
    /// A one-line summary of the statistics
    /// </summary>
    public override string ToString()
    {
        return $"CAS simplification: {RequestCount} requests, {CasCallCount} CAS calls, {HitCount} cache hits ({ReboundHitCount} from other contexts), {SkippedAtomicCount} atomic skips, CAS time {CasTime.TotalMilliseconds:0.0} ms";
    }
}
