function polyCurve = phPolyCurve(polyline, phCache, obstacles, obstacleClearance)
    polyCurve = GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier.PhBernsteinPolyCurve2D.FromPolyline(polyline, phCache, obstacles, obstacleClearance);
end