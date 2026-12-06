using OxyPlot;
using OxyPlot.SkiaSharp;

namespace GeometricAlgebraFulcrumLib.Utilities.Web.Images.Plots
{
    public static class PlotUtils
    {
        public static void ExportToPng(this PlotModel model, string filePath, int width, int height, float dpi)
        {
            using var stream = File.Create(filePath);

            PngExporter.Export(model, stream, width, height, dpi);
        }
    }
}
