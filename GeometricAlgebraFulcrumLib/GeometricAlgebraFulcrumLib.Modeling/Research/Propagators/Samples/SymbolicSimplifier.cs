namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators.Samples;

public static class SymbolicSimplifier
{
    public static string Simplify(string expr)
    {
        expr = expr.Replace(" ", "");

        // Constant folding: (a - b)
        expr = System.Text.RegularExpressions.Regex.Replace(
            expr,
            @"\((\d+)\-(\d+)\)",
            m => (int.Parse(m.Groups[1].Value) -
                  int.Parse(m.Groups[2].Value)).ToString());

        // (*1 x) / (x*1)
        expr = expr.Replace("*1", "").Replace("1*", "");

        // (x/1)
        expr = expr.Replace("/1", "");

        return expr;
    }
}