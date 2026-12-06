namespace GeometricAlgebraFulcrumLib.Modeling.Signals;

public static class Float64SignalErrorUtils
{
    
    /// <summary>
    /// Compute L2 norm of error array
    /// </summary>
    /// <param name="exact"></param>
    /// <param name="approx"></param>
    /// <returns></returns>
    public static double GetErrorL1Norm(this IReadOnlyList<double> exact, IReadOnlyList<double> approx)
    {
        var sum = 0.0;
        var n = exact.Count;
        
        for (var i = 0; i < n; i++) 
            sum += Math.Abs(approx[i] - exact[i]);

        return Math.Sqrt(sum / n);
    }

    /// <summary>
    /// Compute L2 norm of error array
    /// </summary>
    /// <param name="exact"></param>
    /// <param name="approx"></param>
    /// <returns></returns>
    public static double GetErrorL2Norm(this IReadOnlyList<double> exact, IReadOnlyList<double> approx)
    {
        var sum = 0.0;
        var n = exact.Count;
        
        for (var i = 0; i < n; i++)
        {
            var e = approx[i] - exact[i];
            sum += e * e;
        }

        return Math.Sqrt(sum / n);
    }

    /// <summary>
    /// Compute maximum absolute error of error array
    /// </summary>
    /// <param name="exact"></param>
    /// <param name="approx"></param>
    /// <returns></returns>
    public static double GetErrorLInfNorm(this IReadOnlyList<double> exact, IReadOnlyList<double> approx)
    {
        var maxError = double.NegativeInfinity;
        var n = exact.Count;
        
        for (var i = 0; i < n; i++)
        {
            var e = Math.Abs(approx[i] - exact[i]);

            if (maxError < e) maxError = e;
        }

        return maxError;
    }

    /// <summary>
    /// Compute observed convergence rates for sequence of grid errors
    /// hValues: grid spacings, e.g. [0.1, 0.05, 0.025]
    /// errors: L2 errors at each h
    /// </summary>
    /// <param name="hValues"></param>
    /// <param name="errors"></param>
    /// <returns></returns>
    public static double[] GetErrorL2NormConvergenceRates(IReadOnlyList<double> hValues, IReadOnlyList<double> errors)
    {
        var m = hValues.Count;
        var rates = new double[m - 1];

        for (var i = 0; i < m - 1; i++)
        {
            rates[i] = Math.Log(errors[i] / errors[i + 1]) /
                       Math.Log(hValues[i] / hValues[i + 1]);
        }

        return rates;
    }

    /// <summary>
    /// Full pipeline for providing lists of exact and approx arrays corresponding to decreasing h
    /// </summary>
    /// <param name="exactList"></param>
    /// <param name="approxList"></param>
    /// <param name="hValues"></param>
    /// <exception cref="ArgumentException"></exception>
    public static void RunErrorL2NormConvergenceTest(this IReadOnlyList<double> hValues, IReadOnlyList<IReadOnlyList<double>> exactList, IReadOnlyList<IReadOnlyList<double>> approxList)
    {
        if (exactList.Count != approxList.Count || 
            exactList.Count != hValues.Count)
            throw new ArgumentException("Input lists must have the same length.");

        var n = hValues.Count;
        var errors = new double[n];

        // Compute L2 errors for each grid
        for (var i = 0; i < n; i++)
            errors[i] = GetErrorL2Norm(exactList[i], approxList[i]);

        // Compute p-values
        var rates = GetErrorL2NormConvergenceRates(hValues, errors);

        // Print results
        Console.WriteLine("h-values:      " + string.Join(", ", hValues));
        Console.WriteLine("L2 errors:     " + string.Join(", ", errors));
        Console.WriteLine("Rates (p):     " + string.Join(", ", rates));
    }
    
    /// <summary>
    /// Full pipeline for providing lists of exact and approx arrays corresponding to decreasing h
    /// </summary>
    /// <param name="exactListFunc"></param>
    /// <param name="approxListFunc"></param>
    /// <param name="hValues"></param>
    /// <exception cref="ArgumentException"></exception>
    public static void RunErrorL2NormConvergenceTest(this IReadOnlyList<double> hValues, Func<double, IReadOnlyList<double>> exactListFunc, Func<double, IReadOnlyList<double>> approxListFunc)
    {
        var n = hValues.Count;
        var errors = new double[n];

        // Compute errors for each grid
        for (var i = 0; i < n; i++)
        {
            var h = hValues[i];
            var exact = exactListFunc(h);
            var approx = approxListFunc(h);

            errors[i] = exact.GetErrorL2Norm(approx);
        }

        // Compute p-values
        var rates = GetErrorL2NormConvergenceRates(hValues, errors);

        // Print results
        Console.WriteLine(" h-values: " + string.Join(", ", hValues));
        Console.WriteLine("L2 errors: " + string.Join(", ", errors));
        Console.WriteLine("Rates (p): " + string.Join(", ", rates));
    }
}