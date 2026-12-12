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
/// instance and is cleared automatically when the context's evaluator changes.
/// </para>
/// </remarks>
public sealed class MetaExpressionSimplificationCache
{
    private readonly Dictionary<string, IMetaExpression> _cache
        = new Dictionary<string, IMetaExpression>();

    private IMetaExpressionEvaluator? _evaluator;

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

    public int Count
        => _cache.Count;


    public IMetaExpression Simplify(IMetaExpressionEvaluator evaluator, IMetaExpression expr)
    {
        if (expr.IsAtomic)
        {
            SkippedAtomicCount++;
            return expr;
        }

        RequestCount++;

        if (!ReferenceEquals(_evaluator, evaluator))
        {
            _cache.Clear();
            _evaluator = evaluator;
        }

        if (!IsEnabled)
            return CallCas(evaluator, expr);

        var key = expr.ToString() ?? string.Empty;

        if (_cache.TryGetValue(key, out var result))
        {
            HitCount++;
            return result;
        }

        result = CallCas(evaluator, expr);

        _cache[key] = result;

        // The simplified form is a fixed point for the purposes of this cache
        var resultKey = result.ToString() ?? string.Empty;
        _cache.TryAdd(resultKey, result);

        return result;
    }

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

    public void Clear()
    {
        _cache.Clear();
    }

    public void ResetStatistics()
    {
        RequestCount = 0;
        HitCount = 0;
        SkippedAtomicCount = 0;
        CasCallCount = 0;
        _casStopwatch.Reset();
    }

    public override string ToString()
    {
        return $"CAS simplification: {RequestCount} requests, {CasCallCount} CAS calls, {HitCount} cache hits, {SkippedAtomicCount} atomic skips, CAS time {CasTime.TotalMilliseconds:0.0} ms";
    }
}
