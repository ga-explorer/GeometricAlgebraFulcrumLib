using System.Diagnostics;
using System.Text;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer;

/// <summary>
/// A summary of one optimization run of a <see cref="MetaContext"/>:
/// the stages that ran, their duration, and how the code changed.
/// </summary>
public sealed class MetaContextOptimizationReport
{
    public sealed record Stage(string Name, TimeSpan Elapsed, long CasCalls, string Details);


    private readonly List<Stage> _stages = new List<Stage>();

    private readonly MetaContext _context;

    private long _casCallsAtStart;


    public string OptimizerName { get; }

    public IReadOnlyList<Stage> Stages
        => _stages;

    public int ComputedVariablesBefore { get; private set; }

    public int ComputationsCountBefore { get; private set; }

    public int ComputedVariablesAfter { get; private set; }

    public int IntermediateVariablesAfter { get; private set; }

    public int ComputationsCountAfter { get; private set; }

    public long CasCalls { get; private set; }

    public long CasCacheHits { get; private set; }

    public TimeSpan TotalTime { get; private set; }


    internal MetaContextOptimizationReport(MetaContext context, string optimizerName)
    {
        _context = context;
        OptimizerName = optimizerName;
    }


    internal void Begin()
    {
        ComputedVariablesBefore = _context.GetComputedVariables().Count();
        ComputationsCountBefore = _context.ComputationsCount;
        _casCallsAtStart = _context.SimplificationCache.CasCallCount;
        CasCacheHits = -_context.SimplificationCache.HitCount;
    }

    internal T RunStage<T>(string name, Func<T> action, Func<T, string>? details = null)
    {
        var casCalls = _context.SimplificationCache.CasCallCount;
        var stopwatch = Stopwatch.StartNew();

        var result = action();

        stopwatch.Stop();

        _stages.Add(
            new Stage(
                name,
                stopwatch.Elapsed,
                _context.SimplificationCache.CasCallCount - casCalls,
                details?.Invoke(result) ?? string.Empty
            )
        );

        return result;
    }

    internal void RunStage(string name, Action action, Func<string>? details = null)
    {
        RunStage<bool>(
            name,
            () => { action(); return true; },
            details is null ? null : _ => details()
        );
    }

    internal void End()
    {
        ComputedVariablesAfter = _context.GetComputedVariables().Count();
        IntermediateVariablesAfter = _context.GetIntermediateVariables().Count();
        ComputationsCountAfter = _context.ComputationsCount;
        CasCalls = _context.SimplificationCache.CasCallCount - _casCallsAtStart;
        CasCacheHits += _context.SimplificationCache.HitCount;
        TotalTime = TimeSpan.FromTicks(_stages.Sum(s => s.Elapsed.Ticks));
    }

    public override string ToString()
    {
        var s = new StringBuilder();

        s.AppendLine($"Optimizer: {OptimizerName}");
        s.AppendLine($"  Computed variables: {ComputedVariablesBefore} -> {ComputedVariablesAfter} ({IntermediateVariablesAfter} temps)");
        s.AppendLine($"  Computations count: {ComputationsCountBefore} -> {ComputationsCountAfter}");
        s.AppendLine($"  CAS calls: {CasCalls} (cache hits: {CasCacheHits})");
        s.AppendLine($"  Total time: {TotalTime.TotalMilliseconds:0.0} ms");

        foreach (var stage in _stages)
        {
            s.Append($"    - {stage.Name}: {stage.Elapsed.TotalMilliseconds:0.0} ms, {stage.CasCalls} CAS calls");

            if (!string.IsNullOrEmpty(stage.Details))
                s.Append($"; {stage.Details}");

            s.AppendLine();
        }

        return s.ToString();
    }
}
