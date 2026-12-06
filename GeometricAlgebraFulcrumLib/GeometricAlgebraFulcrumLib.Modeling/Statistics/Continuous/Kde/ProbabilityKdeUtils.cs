using GeometricAlgebraFulcrumLib.Utilities.Web.Images.Plots;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;

namespace GeometricAlgebraFulcrumLib.Modeling.Statistics.Continuous.Kde
{
    public static class ProbabilityKdeUtils
    {
        //public static PlotModel PdfPlot(this IProbabilityKde kde, double xMin, double xMax, int points = 1024)
        //{
        //    var model = new PlotModel { Title = "Kernel Density Estimate (PDF)" };

        //    model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom });
        //    model.Axes.Add(new LinearAxis { Position = AxisPosition.Left });

        //    var series = new LineSeries { StrokeThickness = 2 };

        //    for (var i = 0; i < points; i++)
        //    {
        //        var x = xMin + (xMax - xMin) * i / (points - 1);
        //        series.Points.Add(new DataPoint(x, kde.Pdf(x)));
        //    }

        //    model.Series.Add(series);
        //    return model;
        //}

        //public static PlotModel CdfPlot(this IProbabilityKde kde, double xMin, double xMax, int points = 1024)
        //{
        //    var model = new PlotModel { Title = "Kernel Density Estimate (CDF)" };

        //    model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom });
        //    model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Minimum = 0, Maximum = 1 });

        //    var series = new LineSeries { StrokeThickness = 2 };

        //    for (var i = 0; i < points; i++)
        //    {
        //        var x = xMin + (xMax - xMin) * i / (points - 1);
        //        series.Points.Add(new DataPoint(x, kde.Cdf(x)));
        //    }

        //    model.Series.Add(series);
        //    return model;
        //}


        public static void SavePdfPlot(
            this IProbabilityKde kde,
            double xMin,
            double xMax,
            string filePath,
            int points = 512,
            int width = 1200,
            int height = 800,
            float dpi = 96)
        {
            kde.GetPdfPlotModel(xMin, xMax, points).ExportToPng(filePath, width, height, dpi);
        }
        
        public static void SavePdfLogPlot(
            this IProbabilityKde kde,
            double xMin,
            double xMax,
            string filePath,
            int points = 512,
            int width = 1200,
            int height = 800,
            float dpi = 96)
        {
            kde.GetPdfLogPlotModel(xMin, xMax, points).ExportToPng(filePath, width, height, dpi);
        }

        public static void SaveCdfPlot(
            this IProbabilityKde kde,
            double xMin,
            double xMax,
            string filePath,
            int points = 512,
            int width = 1200,
            int height = 800,
            float dpi = 96)
        {
            kde.GetCdfPlotModel(xMin, xMax, points).ExportToPng(filePath, width, height, dpi);
        }


        public static PlotModel GetPdfPlotModel(this IProbabilityKde kde, double xMin, double xMax, int points)
        {
            var model = new PlotModel
            {
                Title = "Kernel Density Estimate (PDF)"
            };

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Title = "x"
            });

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "Density"
            });

            var series = new LineSeries
            {
                StrokeThickness = 2
            };

            for (var i = 0; i < points; i++)
            {
                var x = xMin + (xMax - xMin) * i / (points - 1);
                series.Points.Add(new DataPoint(x, kde.Pdf(x)));
            }

            model.Series.Add(series);
            return model;
        }
        
        public static PlotModel GetPdfLogPlotModel(this IProbabilityKde kde, double xMin, double xMax, int points)
        {
            var model = new PlotModel
            {
                Title = "Kernel Density Estimate Log (PDF Log)"
            };

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Title = "x"
            });

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "Log Density"
            });

            var series = new LineSeries
            {
                StrokeThickness = 2
            };

            for (var i = 0; i < points; i++)
            {
                var x = xMin + (xMax - xMin) * i / (points - 1);
                series.Points.Add(new DataPoint(x, kde.PdfLog(x)));
            }

            model.Series.Add(series);
            return model;
        }

        public static PlotModel GetCdfPlotModel(this IProbabilityKde kde, double xMin, double xMax, int points)
        {
            var model = new PlotModel
            {
                Title = "Kernel Density Estimate (CDF)"
            };

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Title = "x"
            });

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "Probability",
                Minimum = 0,
                Maximum = 1
            });

            var series = new LineSeries
            {
                StrokeThickness = 2
            };

            for (var i = 0; i < points; i++)
            {
                var x = xMin + (xMax - xMin) * i / (points - 1);
                series.Points.Add(new DataPoint(x, kde.Cdf(x)));
            }

            model.Series.Add(series);
            return model;
        }

    }
}
