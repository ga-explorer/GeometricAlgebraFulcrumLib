function [x, y] = getXyForPlot(lineSegments)
    xyArrayPair = GeometricAlgebraFulcrumLib.Modeling.Utilities.MatlabUtils.LineSegmentsXyToMatlabPlotArrayPair(lineSegments);
    
    x = double(xyArrayPair.Item1);
    y = double(xyArrayPair.Item2);
end