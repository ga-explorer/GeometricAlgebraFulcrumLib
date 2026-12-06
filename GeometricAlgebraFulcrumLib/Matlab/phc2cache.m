function cache = phc2cache(phcDegree)
    cacheFilePath = fullfile(getCurrentFolder(), sprintf('\\PhBernsteinCurveC2Cache2D_%d-1.json.gz', phcDegree));
    cache = GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier.PhBernsteinCurveC2Cache2D.CreateOrRead(int32(phcDegree), 1, cacheFilePath, true);
end