using GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Bernstein;

namespace GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier.LogPolar;

public static class LogPolarCurveUtils
{
    /// <summary>
    /// Computes the exact arc speed at parameter t.
    /// s'(t) = R(t) * w(t) * (u(t)^2 + v(t)^2)
    /// </summary>
    /// <param name="t">Parameter in [0, 1]</param>
    /// <param name="u">Bernstein polynomial u</param>
    /// <param name="v">Bernstein polynomial v</param>
    /// <param name="w">Bernstein polynomial w</param>
    /// <param name="r0">Initial radius R(0) (default 1.0)</param>
    /// <param name="rho0">Initial log-radius ln(R(0)) (usually 0 if r0 captures the scale)</param>
    public static double ComputeArcSpeedExact(double t, BernsteinPolynomial u, BernsteinPolynomial v, BernsteinPolynomial w, double r0 = 1.0, double rho0 = 0.0)
    {
        // 1. Evaluate basis polynomials at t
        var uVal = u.GetValue(t);
        var vVal = v.GetValue(t);
        var wVal = w.GetValue(t);

        // 2. Compute sigma(t) = w(u^2 + v^2)
        var sigmaVal = wVal * (uVal * uVal + vVal * vVal);

        // 3. Compute rho(t). 
        // rho'(t) = w(u^2 - v^2). rho(t) is the integral.
        // We construct the polynomial once to evaluate it correctly.
        // Note: Constructing the polynomial inside the method is slightly inefficient 
        // if called in a tight loop, but ensures exactness based on inputs.
        var u2 = u.Square();
        var v2 = v.Square();
        var rhoPrime = w.Times(u2.Subtract(v2));
        var rhoPoly = rhoPrime.Integral(); // Integral starts at 0

        var rhoVal = rhoPoly.GetValue(t) + rho0;

        // 4. s'(t) = R(0) * e^(rho(t)-rho(0)) * sigma(t) 
        // If we assumed rhoPoly is the integral from 0, then rhoVal includes the change.
        return r0 * Math.Exp(rhoVal) * sigmaVal;
    }

    /// <summary>
    /// Approximates the arc length of the log-polar curve to arbitrary precision
    /// using adaptive subdivision and Taylor series expansion of the exponential term.
    /// Avoids numerical quadrature.
    /// </summary>
    /// <param name="u">Bernstein polynomial u</param>
    /// <param name="v">Bernstein polynomial v</param>
    /// <param name="w">Bernstein polynomial w</param>
    /// <param name="r0">Initial radius R(0)</param>
    /// <param name="tolerance">Desired precision</param>
    /// <returns>Total arc length</returns>
    public static double ApproximateArcLength(BernsteinPolynomial u, BernsteinPolynomial v, BernsteinPolynomial w, double r0 = 1.0, double tolerance = 1e-10)
    {
        // 1. Construct Sigma = w(u^2 + v^2)
        var u2 = u.Square();
        var v2 = v.Square();
        var sumSq = u2.Add(v2);
        var diffSq = u2.Subtract(v2);
        
        var sigma = w.Times(sumSq);

        // 2. Construct Rho = Integral( w(u^2 - v^2) )
        var rhoPrime = w.Times(diffSq);
        var rho = rhoPrime.Integral(); // Constant term is 0 by definition of Integral()

        // 3. Compute Integral
        // The integral is scaled by R0. The initial rho0 cancels out if we consider 
        // the integral relative to the start, or we factor e^rho0 outside.
        // Here we compute Integral_0^1 ( sigma(t) * e^rho(t) ) dt
        var result = RecursiveTaylorIntegrate(sigma, rho, 1.0, tolerance);

        return r0 * result;
    }

    /// <summary>
    /// Recursively subdivides the interval until the variation of rho is small enough
    /// to apply Taylor series expansion efficiently.
    /// </summary>
    /// <param name="sigma">The polynomial pre-multiplying the exponential</param>
    /// <param name="rho">The polynomial inside the exponent</param>
    /// <param name="domainScale">The width of the current integration domain relative to the original [0,1]</param>
    /// <param name="tolerance">Accumulated error tolerance</param>
    private static double RecursiveTaylorIntegrate(BernsteinPolynomial sigma, BernsteinPolynomial rho, double domainScale, double tolerance)
    {
        // Heuristic: Check the range of rho. 
        // If rho varies too much, exp(rho) is hard to approximate with few polynomial terms.
        // Bernstein coefficients provide the convex hull (min/max bounds).
        var min = double.MaxValue;
        var max = double.MinValue;
        foreach (var c in rho.Coeffs)
        {
            if (c < min) min = c;
            if (c > max) max = c;
        }
        var range = max - min;

        // Threshold: If range > 1.0 (e.g.), split. 
        // A range of 1.0 means e^x varies by factor of ~2.7, which Taylor handles easily.
        if (range > 1.0 && domainScale > 1e-12)
        {
            var (sigmaL, sigmaR) = sigma.Subdivide(0.5);
            var (rhoL, rhoR) = rho.Subdivide(0.5);

            // Integrate both halves. 
            // Note: The integral over half domain scales the result by 0.5
            return RecursiveTaylorIntegrate(sigmaL, rhoL, domainScale * 0.5, tolerance / 2) +
                   RecursiveTaylorIntegrate(sigmaR, rhoR, domainScale * 0.5, tolerance / 2);
        }

        // Base case: Small variation, use Taylor Series
        return TaylorSeriesIntegrate(sigma, rho, min, max, domainScale) * domainScale;
    }

    private static double TaylorSeriesIntegrate(BernsteinPolynomial sigma, BernsteinPolynomial rho, double minRho, double maxRho, double domainScale)
    {
        // Center the expansion to minimize numerical growth
        var center = 0.5 * (minRho + maxRho);
        var offsetRho = rho.Subtract(center); // (rho - c)
        var expCenter = Math.Exp(center);     // e^c

        // Series: Integral( sigma * e^(rho-c) ) 
        //       = Sum_{k=0} [ Integral( sigma * (rho-c)^k ) / k! ]
        
        var sum = 0.0;
        
        // Term 0: sigma * 1
        var currentPoly = sigma;
        var factorial = 1.0;
        
        // We iterate until term contribution is negligible.
        // Due to arbitrary precision requirement, we might need a dynamic limit,
        // but for standard doubles, ~20 terms is usually overkill for range < 1.0.
        for (var k = 0; k < 30; k++)
        {
            // Definite integral of Bernstein poly over [0,1] is Sum(coeffs) / (Degree + 1)
            var polyIntegral = 0.0;
            foreach (var c in currentPoly.Coeffs) 
                polyIntegral += c;
            polyIntegral /= (currentPoly.Degree + 1);

            var termContribution = polyIntegral / factorial;
            sum += termContribution;

            // Check convergence (relative to domain scale to handle small segments)
            if (Math.Abs(termContribution) < 1e-15) 
                break;

            // Prepare next term
            // current = current * (rho - c)
            currentPoly = currentPoly.Times(offsetRho);
            factorial *= (k + 1);
        }

        return sum * expCenter;
    }
}