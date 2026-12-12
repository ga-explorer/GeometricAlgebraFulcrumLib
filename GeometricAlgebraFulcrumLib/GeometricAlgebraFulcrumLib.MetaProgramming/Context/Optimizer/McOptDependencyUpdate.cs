namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer;

/// <summary>
/// Rebuilds the dependency data of all computed variables in a context: the cached
/// RHS atomics of each variable, the depending-variables list of every atomic, the
/// computation levels, and the computation order.
/// </summary>
/// <remarks>
/// <para>
/// This is a purely structural pass; it never calls the CAS. Run it after any change
/// that adds, removes or rewrites computed variables. Symbolic simplification is a
/// separate, explicit step (see <see cref="MetaContext.SimplifyRhsExpressions"/>).
/// </para>
/// <para>
/// The computation order is renumbered from 0 following the current order of
/// <see cref="MetaContext.GetComputedVariables"/>, so callers that reorder variables
/// must set the order (with <c>SetComputationOrder</c>) before running this pass.
/// </para>
/// </remarks>
internal sealed class McOptDependencyUpdate :
    MetaContextProcessorBase
{
    /// <summary>
    /// Rebuild the dependency data of <paramref name="context"/>
    /// </summary>
    /// <param name="context">The context to update in place</param>
    /// <param name="removeNotUsedAtomics">
    /// If true, numbers and variables that no output depends on are removed from the context
    /// </param>
    internal static void Process(MetaContext context, bool removeNotUsedAtomics = true)
    {
        var processor = new McOptDependencyUpdate(context, removeNotUsedAtomics);

        processor.BeginProcessing();
    }


    /// <summary>
    /// True if atomics that no output depends on are removed at the end of the pass
    /// </summary>
    public bool RemoveNotUsedAtomics { get; }


    private McOptDependencyUpdate(MetaContext context, bool removeNotUsedAtomics)
        : base(context)
    {
        RemoveNotUsedAtomics = removeNotUsedAtomics;
    }


    protected override void BeginProcessing()
    {
        //Clear dependency data of all atomics (numbers or variables) in the context
        Context.ClearDependencyData();

        //Fill dependency lists of all variables
        foreach (var computedVar in Context.GetComputedVariables())
        {
            //Iterate over all RHS numbers and variables used in this computed variable
            foreach (var rhsAtomic in computedVar.RhsAtomicExpressions)
            {
                //Add the RHS number or variable to the cache of RHS atomics of this computed variable
                computedVar.RhsAtomicsCache.Add(rhsAtomic);

                //Add this computed variables to the list of computed variables that depend on the RHS atomic
                rhsAtomic.AddDependingVariable(computedVar);
            }

            //Update the maximum computation level for this computed variable.
            computedVar.UpdateMaxComputationLevel();
        }

        //Remove all atomics not used in computing the outputs of this context
        if (RemoveNotUsedAtomics) Context.RemoveNotUsedAtomics();

        //Update ComputationOrder property for each computed variable in the block
        var i = 0;
        foreach (var computedVariable in Context.GetComputedVariables())
            computedVariable.SetComputationOrder(i++);
    }
}
