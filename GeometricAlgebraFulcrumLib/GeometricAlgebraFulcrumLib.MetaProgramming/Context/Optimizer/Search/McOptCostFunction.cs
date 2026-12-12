namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search;

/// <summary>
/// Scores a candidate context for search-based optimization; lower is better.
/// </summary>
/// <remarks>
/// Use one of the predefined cost functions, or <see cref="Create"/> for a custom
/// measure (for example a weighted operation count that charges divisions and
/// function calls more than additions).
/// </remarks>
public abstract class McOptCostFunction
{
    /// <summary>
    /// A cost function backed by a delegate (see <see cref="Create"/>)
    /// </summary>
    private sealed class DelegateCostFunction : McOptCostFunction
    {
        private readonly Func<MetaContext, double> _cost;

        public override string Name { get; }

        public DelegateCostFunction(string name, Func<MetaContext, double> cost)
        {
            Name = name;
            _cost = cost;
        }

        public override double ComputeCost(MetaContext context)
            => _cost(context);
    }


    /// <summary>
    /// <see cref="MetaContext.ComputationsCount"/>: the total number of operations in
    /// all computed variables. The default.
    /// </summary>
    public static McOptCostFunction ComputationsCount { get; }
        = Create("Computations count", context => context.ComputationsCount);

    /// <summary>
    /// The number of intermediate (temporary) variables
    /// </summary>
    public static McOptCostFunction IntermediateVariablesCount { get; }
        = Create("Intermediate variables count", context => context.GetIntermediateVariables().Count());

    /// <summary>
    /// A cost function from a delegate
    /// </summary>
    /// <param name="name">Name used in reports</param>
    /// <param name="cost">Cost of a context; lower is better</param>
    public static McOptCostFunction Create(string name, Func<MetaContext, double> cost)
        => new DelegateCostFunction(name, cost);


    /// <summary>
    /// Name used in reports
    /// </summary>
    public abstract string Name { get; }

    /// <summary>
    /// The cost of <paramref name="context"/>; lower is better. Must not modify the context.
    /// </summary>
    public abstract double ComputeCost(MetaContext context);

    /// <inheritdoc />
    public override string ToString()
        => Name;
}
