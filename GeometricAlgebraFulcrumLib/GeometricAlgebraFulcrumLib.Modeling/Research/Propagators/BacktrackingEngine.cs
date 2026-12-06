namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    public sealed class BacktrackingEngine(AssumptionContext context)
    {
        public bool Resolve(NumericContradiction contradiction)
        {
            // Choose an assumption to retract (simple heuristic)
            var toRetract = contradiction.Causes.LastOrDefault();
            if (toRetract == null)
                return false;

            context.Disable(toRetract);
            return true;
        }
    }
}