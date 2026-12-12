using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Graph;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer;

/// <summary>
/// Entry point of context optimization, called by <see cref="MetaContext.OptimizeContext()"/>.
/// </summary>
/// <remarks>
/// Runs the graph optimizer (<see cref="McGraphOptimizer"/>) on the context in place
/// and records a <see cref="MetaContextOptimizationReport"/> in
/// <see cref="MetaContext.LastOptimizationReport"/>. Search-based post optimization
/// is a separate, optional step (see <see cref="Search.McOptMergeSearch"/>).
/// </remarks>
internal static class MetaContextOptimizer
{
    /// <summary>
    /// Optimize <paramref name="context"/> in place
    /// </summary>
    /// <returns>The report of this run, also stored in <see cref="MetaContext.LastOptimizationReport"/></returns>
    public static MetaContextOptimizationReport Process(MetaContext context)
    {
        var report = new MetaContextOptimizationReport(context, "Graph");

        report.Begin();

        McGraphOptimizer.Process(context, report);

        report.End();

        context.LastOptimizationReport = report;

        return report;
    }
}
