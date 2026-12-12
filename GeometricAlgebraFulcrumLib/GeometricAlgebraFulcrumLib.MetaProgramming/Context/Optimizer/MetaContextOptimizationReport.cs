using System.Diagnostics;
using System.Text;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer;

/// <summary>
/// A summary of one optimization run of a <see cref="MetaContext"/>:
/// the stages that ran, their duration, and how the code changed.
/// </summary>
/// <remarks>
/// The report of the latest run is available from
/// <see cref="MetaContext.LastOptimizationReport"/>; <see cref="ToString"/> prints it
/// in a readable form.
/// </remarks>
public sealed class MetaContextOptimizationReport
{
    /// <summary>
    /// One optimizer stage
    /// </summary>
    /// <param name="Name">The stage name</param>
    /// <param name="Elapsed">Wall clock time of the stage</param>
    /// <param name="CasCalls">CAS simplification calls made by the stage (cache hits excluded)</param>
    /// <param name="Details">Stage-specific statistics, such as rewrite counts</param>
    public sealed record Stage(string Name, TimeSpan Elapsed, long CasCalls, string Details);


    private readonly List<Stage> _stages = new List<Stage>();

    private readonly MetaContext _context;

    private long _casCallsAtStart;


    /// <summary>
    /// The name of the optimizer that produced this report
    /// </summary>
    public string OptimizerName { get; }

    /// <summary>
    /// The stages that ran, in order
    /// </summary>
    public IReadOnlyList<Stage> Stages
        => _stages;

    /// <summary>
    /// Number of computed variables (outputs and temps) before optimization
    /// </summary>
    public int ComputedVariablesBefore { get; private set; }

    /// <summary>
    /// <see cref="MetaContext.ComputationsCount"/> before optimization
    /// </summary>
    public int ComputationsCountBefore { get; private set; }

    /// <summary>
    /// Number of computed variables (outputs and temps) after optimization
    /// </summary>
    public int ComputedVariablesAfter { get; private set; }

    /// <summary>
    /// Number of intermediate (temporary) variables after optimization
    /// </summary>
    public int IntermediateVariablesAfter { get; private set; }

    /// <summary>
    /// <see cref="MetaContext.ComputationsCount"/> after optimization
    /// </summary>
    public int ComputationsCountAfter { get; private set; }

    /// <summary>
    /// CAS simplification calls made during the run (cache hits excluded)
    /// </summary>
    public long CasCalls { get; private set; }

    /// <summary>
    /// Simplification requests answered by <see cref="MetaContext.SimplificationCache"/> during the run
    /// </summary>
    public long CasCacheHits { get; private set; }

    /// <summary>
    /// Sum of the stage times
    /// </summary>
    public TimeSpan TotalTime { get; private set; }


    /// <summary>
    /// Created by <see cref="MetaContextOptimizer"/> for each run
    /// </summary>
    internal MetaContextOptimizationReport(MetaContext context, string optimizerName)
    {
        _context = context;
        OptimizerName = optimizerName;
    }


    /// <summary>
    /// Record the state of the context before the run
    /// </summary>
    internal void Begin()
    {
        ComputedVariablesBefore = _context.GetComputedVariables().Count();
        ComputationsCountBefore = _context.ComputationsCount;
        _casCallsAtStart = _context.SimplificationCache.CasCallCount;
        CasCacheHits = -_context.SimplificationCache.HitCount;
    }

    /// <summary>
    /// Run one stage, measuring its time and CAS calls
    /// </summary>
    /// <param name="name">Stage name</param>
    /// <param name="action">The stage</param>
    /// <param name="details">Optional formatter of the stage result for <see cref="Stage.Details"/></param>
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

    /// <summary>
    /// Run one stage that returns no result
    /// </summary>
    internal void RunStage(string name, Action action, Func<string>? details = null)
    {
        RunStage<bool>(
            name,
            () => { action(); return true; },
            details is null ? null : _ => details()
        );
    }

    /// <summary>
    /// Record the state of the context after the run
    /// </summary>
    internal void End()
    {
        ComputedVariablesAfter = _context.GetComputedVariables().Count();
        IntermediateVariablesAfter = _context.GetIntermediateVariables().Count();
        ComputationsCountAfter = _context.ComputationsCount;
        CasCalls = _context.SimplificationCache.CasCallCount - _casCallsAtStart;
        CasCacheHits += _context.SimplificationCache.HitCount;
        TotalTime = TimeSpan.FromTicks(_stages.Sum(s => s.Elapsed.Ticks));
    }

    /// <summary>
    /// A readable multi-line summary of the run and its stages
    /// </summary>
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
