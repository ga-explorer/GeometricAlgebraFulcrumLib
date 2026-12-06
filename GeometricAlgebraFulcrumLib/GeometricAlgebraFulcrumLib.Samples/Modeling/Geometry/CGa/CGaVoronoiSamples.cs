using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Bounding.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.SpacePartitions.Voronoi;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.DrawingBoard;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.DrawingStyles;
using SixLabors.ImageSharp;

namespace GeometricAlgebraFulcrumLib.Samples.Modeling.Geometry.CGa
{
    public class CGaVoronoiSamples
    {
        public static void Example2D()
        {
            // 1. Setup Canvas and Random Points
            const int width = 1024;
            const int height = 768;
            const int numPoints = 100;
            var rand = new Random(10);

            var sites = new List<LinFloat64Vector2D>();
            for (var i = 0; i < numPoints; i++)
            {
                sites.Add(LinFloat64Vector2D.Create(
                    rand.NextDouble() * width,
                    rand.NextDouble() * height)
                );
            }

            // 2. Initialize the CGA Voronoi Engine
            var engine = new CgaVoronoiEngine2D();

            //// Create a super-triangle large enough to encompass all points.
            //// Vertices of this triangle effectively act as the boundaries to "infinity".
            //var p1 = LinFloat64Vector2D.Create(-width * 10, -height * 10);
            //var p2 = LinFloat64Vector2D.Create(width * 10, -height * 10);
            //var p3 = LinFloat64Vector2D.Create(width / 2.0, height * 10);

            //engine.InitializeBoundingTriangle(p1, p2, p3);

            // Dynamically compute the perfect super-triangle from the point data
            engine.InitializeBoundingTriangle(sites);

            // 3. Insert Points Incrementally
            foreach (var site in sites)
            {
                engine.InsertPoint(site);
            }
            
            // 4. Extract Voronoi Edges
            // A Voronoi edge connects the circumcenters of two Delaunay triangles that share an edge.
            var edgeToCenters = new Dictionary<Edge, List<LinFloat64Vector2D>>();

            foreach (var circle in engine.ActiveCircles)
            {
                // In your implementation, the bounding box is perfectly tight to the circumcircle.
                // Therefore, the bounding box center IS the circumcenter.
                var circumcenter = circle.GetBoundingBox().Center;

                var e1 = new Edge(circle.P1, circle.P2);
                var e2 = new Edge(circle.P2, circle.P3);
                var e3 = new Edge(circle.P3, circle.P1);

                AddCenterToEdge(edgeToCenters, e1, circumcenter);
                AddCenterToEdge(edgeToCenters, e2, circumcenter);
                AddCenterToEdge(edgeToCenters, e3, circumcenter);
            }

            // Filter edges that are shared by exactly two triangles (internal Voronoi edges)
            var voronoiLines = new List<(LinFloat64Vector2D, LinFloat64Vector2D)>();
            foreach (var kvp in edgeToCenters)
            {
                if (kvp.Value.Count == 2)
                {
                    voronoiLines.Add((kvp.Value[0], kvp.Value[1]));
                }
            }

            // 5. Render to ImageSharp
            var worldBox = Float64BoundingBox2D.Containing(0, 0, width, height);
            using var board = ImageSharpDrawingBoard.FromScreenWidth(worldBox, width, screenMargin: 20, Color.White);

            // Define styles (Adjust constructor/properties based on your exact style classes)
            var voronoiStyle = new ImageSharpLineDrawingStyle(Color.DarkSlateBlue, 2);

            var siteStyle = new ImageSharpPointMarkerDrawingStyle(Color.Crimson, Color.Crimson, 1)
            {
                Shape = PointMarkerShape.Circle,
            };

            // Draw the extracted Voronoi graph
            board.DrawLines(voronoiLines, voronoiStyle);

            // Draw the original random sites
            board.DrawPoints(sites, siteStyle);

            // Save the result
            board.SavePngImage(@"D:\CgaVoronoiOutput");
            Console.WriteLine("Successfully rendered CgaVoronoiOutput.png!");
        }

        private static void AddCenterToEdge(Dictionary<Edge, List<LinFloat64Vector2D>> dict, Edge e, LinFloat64Vector2D center)
        {
            if (!dict.TryGetValue(e, out var list))
            {
                list = new List<LinFloat64Vector2D>();
                dict[e] = list;
            }
            list.Add(center);
        }

        /// <summary>
        /// A simple undirected edge struct to track shared Delaunay boundaries.
        /// </summary>
        private readonly struct Edge : IEquatable<Edge>
        {
            public readonly LinFloat64Vector2D A;

            public readonly LinFloat64Vector2D B;

            public Edge(LinFloat64Vector2D a, LinFloat64Vector2D b)
            {
                // Enforce strict order so Edge(A,B) has the same hash as Edge(B,A)
                if (a.X < b.X || (Math.Abs(a.X - b.X) < 1e-12 && a.Y < b.Y))
                {
                    A = a;
                    B = b;
                }
                else
                {
                    A = b;
                    B = a;
                }
            }

            public bool Equals(Edge other) =>
                Math.Abs(A.X - other.A.X) < 1e-12 && Math.Abs(A.Y - other.A.Y) < 1e-12 &&
                Math.Abs(B.X - other.B.X) < 1e-12 && Math.Abs(B.Y - other.B.Y) < 1e-12;

            public override int GetHashCode() => HashCode.Combine(Math.Round(A.X, 5), Math.Round(A.Y, 5), Math.Round(B.X, 5), Math.Round(B.Y, 5));
        }
    }
}