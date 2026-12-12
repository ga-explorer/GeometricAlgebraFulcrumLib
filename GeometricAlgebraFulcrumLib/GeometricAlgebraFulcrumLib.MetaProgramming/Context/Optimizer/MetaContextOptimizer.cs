using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Graph;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Legacy;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer;

/// <summary>
/// Entry point of context optimization. Selects the optimization pipeline
/// according to <see cref="MetaContextOptions.UseLegacyOptimizer"/> and records a
/// <see cref="MetaContextOptimizationReport"/> in <see cref="MetaContext.LastOptimizationReport"/>.
/// </summary>
internal static class MetaContextOptimizer
{
    public static MetaContextOptimizationReport Process(MetaContext context)
    {
        var report = new MetaContextOptimizationReport(
            context,
            context.ContextOptions.UseLegacyOptimizer
                ? "Legacy"
                : "Graph"
        );

        report.Begin();

        if (context.ContextOptions.UseLegacyOptimizer)
            ProcessLegacy(context, report);
        else
            McGraphOptimizer.Process(context, report);

        report.End();

        context.LastOptimizationReport = report;

        return report;
    }

    private static void ProcessLegacy(MetaContext context, MetaContextOptimizationReport report)
    {
        report.RunStage(
            "Simplify RHS expressions (CAS)",
            context.SimplifyRhsExpressions
        );

        var inputsWithTestValues =
            context.GetParameterVariables()
                .ToDictionary(
                    binding => binding.InternalName,
                    binding => binding
                );

        report.RunStage(
            "Legacy optimization pipeline",
            () => MetaContextLegacyOptimizer.Process(context, inputsWithTestValues)
        );
    }
}
