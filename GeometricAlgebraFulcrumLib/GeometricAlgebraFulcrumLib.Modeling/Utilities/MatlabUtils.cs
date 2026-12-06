using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier;

namespace GeometricAlgebraFulcrumLib.Modeling.Utilities
{
    public static class MatlabUtils
    {
        public static (double[,] xArray, double[,] yArray) LineSegmentsXyToMatlabPlotArrayPair(this IReadOnlyList<LinFloat64Vector2D> polyline)
        {
            var n = polyline.Count - 1;
            var xArray = new double[3, n];
            var yArray = new double[3, n];

            for (var i = 0; i < n; i++)
            {
                var point1 = polyline[i];
                var point2 = polyline[i + 1];

                xArray[0, i] = point1.X;
                xArray[1, i] = point2.X;
                xArray[2, i] = double.NaN;

                yArray[0, i] = point1.Y;
                yArray[1, i] = point2.Y;
                yArray[2, i] = double.NaN;
            }

            return (xArray, yArray);
        }
        
        public static (double[,] xArray, double[,] yArray) LineSegmentsXyToMatlabPlotArrayPair(this IReadOnlyList<Float64LineSegment2D> lineSegments)
        {
            var n = lineSegments.Count;
            var xArray = new double[3, n];
            var yArray = new double[3, n];

            for (var i = 0; i < n; i++)
            {
                var s = lineSegments[i];

                xArray[0, i] = s.Point1X;
                xArray[1, i] = s.Point2X;
                xArray[2, i] = double.NaN;

                yArray[0, i] = s.Point1Y;
                yArray[1, i] = s.Point2Y;
                yArray[2, i] = double.NaN;
            }

            return (xArray, yArray);
        }

        public static (double[,] xArray, double[,] yArray) LineSegmentsXyToMatlabPlotArrayPair(this PhBezierCurve2D curve)
        {
            return curve
                .ToAdaptivePolyline()
                .LineSegmentsXyToMatlabPlotArrayPair();
        }
        
        public static (double[,] xArray, double[,] yArray) LineSegmentsXyToMatlabPlotArrayPair(this PhBezierPolyCurve2D curve)
        {
            return curve
                .ToAdaptivePolyline()
                .LineSegmentsXyToMatlabPlotArrayPair();
        }
    }
}
