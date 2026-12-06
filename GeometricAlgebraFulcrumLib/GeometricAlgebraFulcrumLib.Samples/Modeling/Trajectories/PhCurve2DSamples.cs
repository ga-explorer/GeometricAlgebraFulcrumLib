// =============================================================================================
//  PhCurve2DSamples.cs
// ---------------------------------------------------------------------------------------------
//  Sample gallery for the planar Pythagorean-Hodograph (PH) curve library: twelve
//  self-contained driver methods exercising PhBezierCurve2D and its supporting types -
//  construction from explicit generators, constraint enforcement (positions / C1
//  tangents / C2 accelerations), shape analysis (cusp detection), area computation
//  between curves, and C2 line-joining (corner-blend) transitions.
//
//  MATHEMATICAL BACKDROP (full details in the companion references)
//  ---------------------------------------------------------------
//  A planar PH curve is stored through generator polynomials u, v, w with hodograph
//      x'(t) = w (u^2 - v^2),   y'(t) = 2 w u v,      (complex form: x' + iy' = w z^2)
//  giving the EXACT polynomial speed  sigma = w (u^2 + v^2)  and hence exact arc
//  length, and rational curvature  kappa = 2 (u v' - v u') / (w (u^2+v^2)^2).
//  Degree arithmetic: with deg u = deg v = m, deg w = k, the Bezier degree is
//  2m + k + 1. A CUSP is a parameter where sigma = 0, i.e. where u = v = 0
//  simultaneously OR w = 0.
//
//  CONSTRAINT LEVELS DEMONSTRATED (matching the SetEndPoints overload family)
//  ------------------------------------------------------------------------
//   Level       Overload                    Minimal u,v deg   Sample degrees
//   positions   (p0, p1)                    any (similarity)  (1,1,1); refs (2,2,3),(3,3,3)
//   C1          (p0, p1, T0, T1)            >= 2              (2..4, 2..4, 2) and (2,2,2)
//   C2          (..., A0, A1) / (..., A0)   >= 3              (3,3,3)
//  The position-only overload is EXACT (chord similarity); the C1/C2 overloads run the
//  algebraic-projection + similarity + Levenberg-Marquardt refit pipeline with internal
//  acceptance gates 1e-6 (position) / 1e-4 (tangent) / 1e-2 (acceleration). The samples
//  impose a STRICTER uniform 1e-5 acceptance on all measured quantities, so the
//  "Found N curves" counts are diagnostics of how often the pipeline beats its own
//  internal gates (in particular the 1e-2 acceleration gate).
//
//  SHARED CONVENTIONS
//  ------------------
//   * Every example seeds Random(10) - reproducible galleries.
//   * Output folder hard-coded to D:\ ; PNG encoder settings fixed
//     (RgbWithAlpha, NoCompression, TransparentColorMode.Clear).
//   * Drawing: ImageSharpDrawingBoard with WorldToScreenMap2D.FromScreenWidth(bbox, W)
//     fitting the world bounding box to W pixels (1600, or 8000 in one example);
//     curves are drawn via their cusp-aware ADAPTIVE tessellations.
//   * Verification-by-measurement: constraint examples DISCARD the SetEndPoints
//     success flag and instead print the ACHIEVED end data / error norms, filtering
//     acceptance on the measured 1e-5 thresholds.
//
//  GROUPING MAP (methods re-ordered into feature groups; original order was
//  Example1, Example2, GetAreaExample1, GetAreaExample2, CuspDetectionExample,
//  ConstrainedPositionsExample, ConstrainedTangentsExample,
//  ConstrainedAccelerationsExample1/2, LineJoinExample1/2, OptimizationExample)
//  -----------------------------------------------------------------------
//   §1  Basic construction, sampling, and drawing .......... Example1
//   §2  Shape analysis (engineered cusps) .................. CuspDetectionExample
//   §3  Position constraints ............................... ConstrainedPositionsExample
//   §4  C1 tangent constraints ............................. Example2,
//                                                          ConstrainedTangentsExample
//   §5  C2 acceleration constraints ........................ ConstrainedAccelerationsExample1,
//                                                          ConstrainedAccelerationsExample2,
//                                                          OptimizationExample
//   §6  Area between curves ............................... GetAreaExample1,
//                                                          GetAreaExample2
//   §7  C2 line-joining transitions ....................... LineJoinExample1,
//                                                          LineJoinExample2
// =============================================================================================

using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Bernstein;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Bounding.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.DrawingBoard;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.DrawingStyles;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Samplers;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Random;
using GeometricAlgebraFulcrumLib.Utilities.Text.Text;
using GeometricAlgebraFulcrumLib.Utilities.Web.Colors;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Png;

namespace GeometricAlgebraFulcrumLib.Samples.Modeling.Trajectories
{
    /// <summary>
    /// Sample gallery for the planar PH curve library: twelve reproducible driver
    /// methods covering explicit construction, position/C1/C2 constraint enforcement,
    /// cusp detection, area computation, and C2 line-joining transitions. See the file
    /// banner for the grouping map, the constraint-level table, and the shared
    /// conventions; see the companion reference document for the per-example
    /// mathematical analysis.
    /// </summary>
    public static class PhCurve2DSamples
    {
        // =========================================================================================
        // §1. BASIC CONSTRUCTION, SAMPLING, AND DRAWING
        // =========================================================================================

        /// <summary>
        /// Constructs a PH curve from EXPLICIT generator polynomials, samples it with
        /// the dedicated PH sampler, and renders the bounding box, the sampled polyline,
        /// and the sample points.
        /// </summary>
        /// <remarks>
        /// GENERATOR MATH: u = (1, 2, 3) and v = (-1, 1.5, 4) are degree-2 Bernstein
        /// polynomials (coefficient arrays, NOT monomial coefficients); w = 1 (degree 0)
        /// gives a standard polynomial PH curve with speed sigma = u^2 + v^2. The
        /// resulting Bezier degree is 2m + k + 1 = 2*2 + 0 + 1 = 5. P0 = origin and
        /// S0 = 0 set both integration constants.
        /// </remarks>
        public static void Example1()
        {
            const string workingFolder = @"D:\";

            // Explicit generators (Bernstein coefficient arrays; w constant => pure
            // polynomial PH curve, degree 5).
            var u = BernsteinPolynomial.Create(1, 2, 3);
            var v = BernsteinPolynomial.Create(-1, 1.5, 4);
            var w = BernsteinPolynomial.Constant(1);

            // Full PH curve construction (precomputes all derived polynomial/rational
            // forms exactly: coordinates, hodograph, accelerations, speed, arc length,
            // curvature, energy density).
            var phCurve = new PhBezierCurve2D(
                new PhBezierCurve2D.GeneratorData
                {
                    U = u, 
                    V = v, 
                    W = w, 
                    P0 = LinFloat64Vector2D.Zero, 
                    S0 = 0
                }, 
                false
            );

            // Tight axis-aligned bounding box (exact subdivision-based min/max of the
            // coordinate polynomials).
            var boundingBox = phCurve.GetBoundingBox();

            //var sampler = new Float64SampledGeneralPath2D(
            //    Float64ScalarRange.ZeroToOne,
            //    false
            //);

            // Dedicated PH sampler (disabled alternative above: the generic path
            // sampler). Generate performs the sampling of the given curve.
            var sampler = new SampledPhBezierCurve2D(false);

            sampler.Generate(phCurve);

            // Sampled points and segments (NOTE: segmentList is computed but never
            // used below - retained verbatim).
            var pointList = 
                sampler.Points.ToArray();

            var segmentList =
                sampler.Segments.ToArray();

            // Drawing board fitting the bounding box to 1600 px screen width.
            var drawingBoard = ImageSharpDrawingBoard.Create(
                WorldToScreenMap2D.FromScreenWidth(
                    boundingBox, 
                    1600
                ),
                Color.White
            );

            // Bounding box rectangle (thick), sampled polyline (thin), sample points
            // (markers) - chained fluent calls.
            drawingBoard.DrawRectangle(
                boundingBox,
                new ImageSharpLineDrawingStyle(Color.Black, 3)
            ).DrawPolyLine(
                pointList,
                new ImageSharpLineDrawingStyle(Color.Black)
            ).DrawPoints(
                pointList,
                new ImageSharpPointMarkerDrawingStyle(Color.Black, Color.Black, 7)
            );

            // PNG export with the sample-standard encoder settings.
            drawingBoard.Image.SaveAsPng(
                Path.Combine(workingFolder, "PH Curve.png"),
                new PngEncoder()
                {
                    ColorType = PngColorType.RgbWithAlpha,
                    CompressionLevel = PngCompressionLevel.NoCompression,
                    TransparentColorMode = TransparentColorMode.Clear
                }
            );

            Console.WriteLine("Bounding box: " + boundingBox);
            // "Corner count" = the number of sampled points.
            Console.WriteLine("Corner count: " + pointList.Length);
        }

        // =========================================================================================
        // §2. SHAPE ANALYSIS (ENGINEERED CUSPS)
        //
        //  The generators are constructed so the speed sigma = w (u^2 + v^2) vanishes at
        //  THREE engineered parameters:
        //    * t = 0.1 and t = 0.85: u and v share the common factor p (roots 0.1, 0.85),
        //      so z = u + iv = 0 there -> the pre-image vanishes -> "double-zero" cusps
        //      (hodograph ~ (t - t0)^2, tangent direction CONTINUOUS through the cusp);
        //    * t = 0.55: w has a simple root there (its random factor has positive
        //      coefficients in [0.1, 1], hence is positive on [0,1], so 0.55 is the ONLY
        //      w-root) -> "simple-zero" cusp (hodograph ~ (t - t0), direction REVERSES).
        //  Expected FindCuspTimeValues output: approximately {0.1, 0.55, 0.85}. Full
        //  analysis in the reference document §5.
        // =========================================================================================

        /// <summary>
        /// Demonstrates cusp detection on a curve with three engineered cusps: two from
        /// a shared root factor of u and v (pre-image zeros at 0.1 and 0.85) and one
        /// from a root of w (at 0.55). Prints the generator polynomials, the w roots,
        /// and the detected cusp parameters; renders the cusp-aware adaptive
        /// tessellation.
        /// </summary>
        public static void CuspDetectionExample()
        {
            const string workingFolder = @"D:\";

            var randGen = new Random(10);
             
            //var u = BernsteinPolynomial.CreateRandom(randGen, 3, -10, 10);
            //var v = BernsteinPolynomial.CreateRandom(randGen, 3, -10, 10);
            //var w = BernsteinPolynomial.FromRoots([0.1, 0.55, 0.85]);

            // Common factor of u and v: degree-2 Bernstein polynomial with roots at
            // parameter values 0.1 and 0.85.
            var p = BernsteinPolynomial.FromRoots([0.1, 0.85]);

            // u = p * (degree-1 random in [-1,1]) -> degree 3, sharing p's roots.
            var u = p * BernsteinPolynomial.CreateRandom(randGen, 1);
            // v likewise -> u and v vanish simultaneously at 0.1 and 0.85.
            var v = p * BernsteinPolynomial.CreateRandom(randGen, 1);
            // w = (degree-1 factor with root 0.55) * (degree-2 random with POSITIVE
            // coefficients in [0.1,1] -> positive on [0,1] by the convex-hull property)
            // -> degree 3, single interior root at 0.55.
            var w = BernsteinPolynomial.FromRoots([0.55]) * BernsteinPolynomial.CreateRandom(randGen, 2, 0.1);

            // Diagnostics: the generators, and the roots of w (expected: 0.55).
            Console.WriteLine("U: " + u);
            Console.WriteLine("V: " + v);
            Console.WriteLine("W: " + w);
            Console.WriteLine("W roots at: " + w.FindRoots().Concatenate(", "));
            Console.WriteLine();

            // Build the curve: generators (3,3,3) -> Bezier degree 2*3 + 3 + 1 = 10.
            var curve = new PhBezierCurve2D(
                new PhBezierCurve2D.GeneratorData
                {
                    U = u,
                    V = v,
                    W = w,
                    P0 = LinFloat64Vector2D.Zero,
                    S0 = 0
                }, 
                false
            );

            // Cusp detection: common roots of x'(t) and y'(t) - expected {0.1, 0.55, 0.85}.
            var cuspTimes = curve.FindCuspTimeValues();

            if (cuspTimes.Count > 0)
                Console.WriteLine("Cusps at: " + cuspTimes.Concatenate(", "));
            else
                Console.WriteLine("Cusps not found");

            Console.WriteLine();

            // Cusp-AWARE adaptive tessellation (cusps are forced as sample breakpoints,
            // so no segment straddles a cusp).
            var curvePolyLine =
                curve.ToAdaptivePolyline();
                //curve.ToUniformTimePolyline(2029);

            // Bounding box of the tessellation (used for the view fit).
            var boundingBox = curvePolyLine.GetBoundingBox();

            Console.WriteLine("Bounding box: " + boundingBox);
            
            var drawingBoard = ImageSharpDrawingBoard.Create(
                WorldToScreenMap2D.FromScreenWidth(
                    boundingBox, 
                    1600
                ),
                Color.White
            );

            drawingBoard.DrawPolyLine(
                curvePolyLine,
                new ImageSharpLineDrawingStyle(Color.Black)
            );

            drawingBoard.Image.SaveAsPng(
                Path.Combine(workingFolder, "Cusp Detection Example.png"),
                new PngEncoder()
                {
                    ColorType = PngColorType.RgbWithAlpha,
                    CompressionLevel = PngCompressionLevel.NoCompression,
                    TransparentColorMode = TransparentColorMode.Clear
                }
            );

        }

        // =========================================================================================
        // §3. POSITION CONSTRAINTS
        // =========================================================================================

        /// <summary>
        /// Generates 100 random PH curves with minimal (1,1,1) generators, maps each to
        /// the fixed end points (-5,0) -> (5,0) via the position-only SetEndPoints
        /// overload, and keeps those meeting the 1e-5 endpoint-error acceptance.
        /// </summary>
        /// <remarks>
        /// EXACTNESS: the position-only overload applies the exact chord similarity -
        /// the measured errors are at machine-epsilon level, so all 100 curves are
        /// expected to be accepted ("Found 100 curves"). The (1,1,1) generators give
        /// Bezier degree 2*1 + 1 + 1 = 4.
        /// </remarks>
        public static void ConstrainedPositionsExample()
        {
            const string workingFolder = @"D:\";

            var randGen = new Random(10);
            
            LinFloat64Vector2D point0 = (-5, 0);
            LinFloat64Vector2D point1 = (5, 0);

            //var originalCurve = PhBezierCurve2D.CreateRandom(
            //    randGen, 2, 2, 3
            //).SetEndPoints(point0, point1);

            Console.WriteLine("Original endpoint constraints:");
            Console.WriteLine($"       Positions: {point0.ToTupleString()}, {point1.ToTupleString()}");
            Console.WriteLine();

            var curveList = new List<PhBezierCurve2D>();

            for (var i = 0; i < 100; i++)
            {
                // Minimal generator degrees (commented variants would draw 3..5).
                var uDegree = 1; //randGen.GetInt32(3, 6);
                var vDegree = 1; //randGen.GetInt32(3, 6);
                var wDegree = 1; //randGen.GetInt32(3, 6);

                var curve = PhBezierCurve2D.CreateRandom(randGen, uDegree, vDegree, wDegree);

                // Exact chord-similarity placement onto the end points.
                curve = curve.SetEndPoints(
                    point0, 
                    point1
                );

                // Measured endpoint errors (expected ~1e-16).
                var p0 = (curve.GetPoint(0) - point0).L2Norm();
                var p1 = (curve.GetPoint(1) - point1).L2Norm();

                Console.WriteLine($"Curve {i} endpoint constraint errors:");
                Console.WriteLine($"       Positions: {p0}, {p1}");
                Console.WriteLine();

                // Uniform 1e-5 acceptance gate.
                if (p0 > 1e-5 || p1 > 1e-5)
                    continue;

                curveList.Add(curve);
            }

            Console.WriteLine($"Found {curveList.Count} curves");

            // Family bounding box + superimposed adaptive tessellations.
            var boundingBox = 
                Float64BoundingBox2D.Containing<IFloat64BoundedShape2D>(curveList);

            var drawingBoard = ImageSharpDrawingBoard.Create(
                WorldToScreenMap2D.FromScreenWidth(
                    boundingBox, 
                    1600
                ),
                Color.White
            );

            foreach (var curve2 in curveList)
                drawingBoard.DrawPolyLine(
                    curve2.ToAdaptivePolyline(),
                    new ImageSharpLineDrawingStyle(Color.Black)
                );

            drawingBoard.Image.SaveAsPng(
                Path.Combine(workingFolder, "Constrained Positions Example.png"),
                new PngEncoder()
                {
                    ColorType = PngColorType.RgbWithAlpha,
                    CompressionLevel = PngCompressionLevel.NoCompression,
                    TransparentColorMode = TransparentColorMode.Clear
                }
            );

            Console.WriteLine("Bounding box: " + boundingBox);
        }

        // =========================================================================================
        // §4. C1 TANGENT CONSTRAINTS
        // =========================================================================================

        /// <summary>
        /// Generates 10 random curves with randomized generator degrees (u, v drawn
        /// from the integer range of GetInt32(2, 5); w fixed at degree 2), applies the
        /// full C1 constraint pipeline to the hard-coded end data
        /// (-5,0)->(5,0) with tangents (20,10) and (-10,0), and prints the ACHIEVED
        /// end data per curve (verification by measurement - the success flag is
        /// discarded). Renders the superimposed family.
        /// </summary>
        /// <remarks>
        /// The tangent magnitudes prescribe the parametric end speeds (the half-angle
        /// projection sets w|z|^2 = |T| at each end): 10*|(2,1)| ~ 22.36 at the start,
        /// 10 at the end. C1 enforcement needs u, v degrees >= 2 - satisfied by the
        /// random draw. Tangents are restored EXACTLY by the pipeline's inverse-
        /// similarity endpoint step; the end positions are driven to tolerance by the
        /// Levenberg-Marquardt refit.
        /// </remarks>
        public static void Example2()
        {
            const string workingFolder = @"D:\";

            var randGen = new Random(10);
            
            LinFloat64Vector2D point0 = (-5, 0);
            LinFloat64Vector2D point1 = (5, 0);

            // Hard-coded C1 data: end positions and end tangent vectors (magnitude 10x).
            var tangent0 = 10 * LinFloat64Vector2D.Create(2, 1);
            var tangent1 = 10 * LinFloat64Vector2D.Create(-1, 0);
            
            Console.WriteLine("Original constraints:");
            Console.WriteLine(point0.ToTupleString());
            Console.WriteLine(point1.ToTupleString());
            Console.WriteLine(tangent0.ToTupleString());
            Console.WriteLine(tangent1.ToTupleString());
            Console.WriteLine();

            var curveList = new List<PhBezierCurve2D>();

            for (var i = 0; i < 10; i++)
            {
                // Create random curve
                // (random u/v degrees from the integer draw; w degree 2.)
                var curve2 = PhBezierCurve2D.CreateRandom(
                    randGen,
                    randGen.GetInt32(2, 5), 
                    randGen.GetInt32(2, 5), 
                    2
                );

                // Apply constraints to curve
                // (C1 pipeline: algebraic tangent projection -> chord similarity ->
                //  LM refit with inverse-similarity endpoint restoration. The success
                //  flag is discarded; the achieved data is printed below instead.)
                (_, curve2, _) = curve2.SetEndPoints(
                    point0, 
                    point1, 
                    tangent0, 
                    tangent1
                );
                
                // Achieved end data (compare against the constraints above).
                var p0 = curve2.GetPoint(0);
                var p1 = curve2.GetPoint(1);

                var t0 = curve2.GetTangentVector(0);
                var t1 = curve2.GetTangentVector(1);

                Console.WriteLine($"Actual curve {i}:");
                Console.WriteLine(p0.ToTupleString(7));
                Console.WriteLine(p1.ToTupleString(7));
                Console.WriteLine(t0.ToTupleString(7));
                Console.WriteLine(t1.ToTupleString(7));
                Console.WriteLine();

                curveList.Add(curve2);
            }

            // Family bounding box + superimposed adaptive tessellations.
            var boundingBox = 
                Float64BoundingBox2D.Containing<IFloat64BoundedShape2D>(curveList);

            var drawingBoard = ImageSharpDrawingBoard.Create(
                WorldToScreenMap2D.FromScreenWidth(
                    boundingBox, 
                    1600
                ),
                Color.White
            );

            //drawingBoard.DrawRectangle(
            //    boundingBox,
            //    new ImageSharpLineDrawingStyle(Color.Black, 3)
            //);
            
            //drawingBoard.DrawPolyLine(
            //    curve1.ToAdaptivePolyline(),
            //    new ImageSharpLineDrawingStyle(Color.Green, 1)
            //);

            //drawingBoard.DrawPolyLine(
            //    curve1.ToAdaptivePolyline().MapUsing(affineMap),
            //    new ImageSharpLineDrawingStyle(Color.LightGreen, 7)
            //);

            foreach (var curve2 in curveList)
                drawingBoard.DrawPolyLine(
                    curve2.ToAdaptivePolyline(),
                    new ImageSharpLineDrawingStyle(Color.Black)
                );

            drawingBoard.Image.SaveAsPng(
                Path.Combine(workingFolder, "PH Poly Curve.png"),
                new PngEncoder()
                {
                    ColorType = PngColorType.RgbWithAlpha,
                    CompressionLevel = PngCompressionLevel.NoCompression,
                    TransparentColorMode = TransparentColorMode.Clear
                }
            );

            Console.WriteLine("Bounding box: " + boundingBox);
            
        }

        /// <summary>
        /// C1 constraint study with FEASIBLE-BY-CONSTRUCTION data: a reference curve is
        /// created, position-constrained, and its ACTUAL end tangents are read off as
        /// the constraint data; then 100 random (2,2,2)-generator curves are pushed
        /// through the C1 pipeline and accepted on the uniform 1e-5 gate over all four
        /// measured quantities (positions + tangents).
        /// </summary>
        /// <remarks>
        /// The (2,2,2) degrees are the MINIMAL C1 choice (u, v >= 2; Bezier degree
        /// 2*2+2+1 = 7). Tangent errors are machine-level (exact algebraic
        /// restoration); position errors reflect the LM refit quality - the acceptance
        /// count measures how often the pipeline lands below 1e-5.
        /// </remarks>
        public static void ConstrainedTangentsExample()
        {
            const string workingFolder = @"D:\";

            var randGen = new Random(10);
            
            LinFloat64Vector2D point0 = (-5, 0);
            LinFloat64Vector2D point1 = (5, 0);

            // Reference curve: random (2,2,3) generators, position-constrained; its
            // actual end tangents become the (feasible) constraint data.
            var originalCurve = PhBezierCurve2D.CreateRandom(
                randGen, 2, 2, 3
            ).SetEndPoints(point0, point1);

            var tangent0 = originalCurve.GetTangentVector(0);
            var tangent1 = originalCurve.GetTangentVector(1);

            Console.WriteLine("Original endpoint constraints:");
            Console.WriteLine($"       Positions: {point0.ToTupleString()}, {point1.ToTupleString()}");
            Console.WriteLine($"        Tangents: {tangent0.ToTupleString()}, {tangent1.ToTupleString()}");
            Console.WriteLine();

            var curveList = new List<PhBezierCurve2D>();

            for (var i = 0; i < 100; i++)
            {
                // Minimal C1 degrees (commented variants would draw 3..5).
                var uDegree = 2; //randGen.GetInt32(3, 6);
                var vDegree = 2; //randGen.GetInt32(3, 6);
                var wDegree = 2; //randGen.GetInt32(3, 6);

                var curve = PhBezierCurve2D.CreateRandom(randGen, uDegree, vDegree, wDegree);

                // Full C1 pipeline (success flag discarded; errors measured below).
                (_, curve, _) = curve.SetEndPoints(
                    point0, 
                    point1, 
                    tangent0, 
                    tangent1
                );

                // Measured errors on all four C1 quantities.
                var p0 = (curve.GetPoint(0) - point0).L2Norm();
                var p1 = (curve.GetPoint(1) - point1).L2Norm();

                var t0 = (curve.GetTangentVector(0) - tangent0).L2Norm();
                var t1 = (curve.GetTangentVector(1) - tangent1).L2Norm();

                Console.WriteLine($"Curve {i} endpoint constraint errors:");
                Console.WriteLine($"       Positions: {p0}, {p1}");
                Console.WriteLine($"        Tangents: {t0}, {t1}");
                Console.WriteLine();

                // Uniform 1e-5 acceptance gate.
                if (p0 > 1e-5 || p1 > 1e-5 || t0 > 1e-5 || t1 > 1e-5)
                    continue;

                curveList.Add(curve);
            }

            Console.WriteLine($"Found {curveList.Count} curves");

            var boundingBox = 
                Float64BoundingBox2D.Containing<IFloat64BoundedShape2D>(curveList);

            var drawingBoard = ImageSharpDrawingBoard.Create(
                WorldToScreenMap2D.FromScreenWidth(
                    boundingBox, 
                    1600
                ),
                Color.White
            );

            foreach (var curve2 in curveList)
                drawingBoard.DrawPolyLine(
                    curve2.ToAdaptivePolyline(),
                    new ImageSharpLineDrawingStyle(Color.Black)
                );

            drawingBoard.Image.SaveAsPng(
                Path.Combine(workingFolder, "Constrained Tangents Example.png"),
                new PngEncoder()
                {
                    ColorType = PngColorType.RgbWithAlpha,
                    CompressionLevel = PngCompressionLevel.NoCompression,
                    TransparentColorMode = TransparentColorMode.Clear
                }
            );

            Console.WriteLine("Bounding box: " + boundingBox);
        }

        // =========================================================================================
        // §5. C2 ACCELERATION CONSTRAINTS
        //
        //  All three methods use (3,3,3) generators - the MINIMAL C2 choice (u, v >= 3;
        //  Bezier degree 2*3+3+1 = 10). DOF bookkeeping: the C2 algebraic projection
        //  fixes ALL FOUR coefficients of each degree-3 u and v (tangents via the end
        //  coefficients, accelerations via the second/penultimate ones), so the final
        //  Levenberg-Marquardt refit works with 6 interior parameters (u:1,2; v:1,2;
        //  w:1,2) against 6 effective residuals (end position x2 + both accelerations
        //  x4, the tangent rows being structural constants) - a SQUARE, generically
        //  solvable system.
        // =========================================================================================

        /// <summary>
        /// C2 constraint study with BOTH end accelerations: a reference curve supplies
        /// feasible tangent/acceleration data; 100 random (3,3,3) curves run the full
        /// C2 pipeline and are accepted on the uniform 1e-5 gate over all six measured
        /// quantities.
        /// </summary>
        /// <remarks>
        /// The sample's 1e-5 acceptance is MUCH tighter than the pipeline's internal
        /// acceleration gate (1e-2): converged refits (total residual target 1e-7)
        /// pass easily; non-converged ones fail - the "Found N" count is a direct
        /// diagnostic of LM convergence quality on this constraint set.
        /// </remarks>
        public static void ConstrainedAccelerationsExample1()
        {
            const string workingFolder = @"D:\";

            var randGen = new Random(10);
            
            LinFloat64Vector2D point0 = (-5, 0);
            LinFloat64Vector2D point1 = (5, 0);

            // Reference curve: random (3,3,3), position-constrained; its actual end
            // tangents AND accelerations become the (feasible) constraint data.
            var originalCurve = PhBezierCurve2D.CreateRandom(
                randGen, 3, 3, 3
            ).SetEndPoints(point0, point1);

            var tangent0 = originalCurve.GetTangentVector(0);
            var tangent1 = originalCurve.GetTangentVector(1);

            var acceleration0 = originalCurve.GetAccelerationVector(0);
            var acceleration1 = originalCurve.GetAccelerationVector(1);

            Console.WriteLine("Original endpoint constraints:");
            Console.WriteLine($"       Positions: {point0.ToTupleString()}, {point1.ToTupleString()}");
            Console.WriteLine($"        Tangents: {tangent0.ToTupleString()}, {tangent1.ToTupleString()}");
            Console.WriteLine($"   Accelerations: {acceleration0.ToTupleString()}, {acceleration1.ToTupleString()}");
            Console.WriteLine();

            var curveList = new List<PhBezierCurve2D>();

            for (var i = 0; i < 100; i++)
            {
                // Minimal C2 degrees (commented variants would draw 3..5).
                var uDegree = 3; //randGen.GetInt32(3, 6);
                var vDegree = 3; //randGen.GetInt32(3, 6);
                var wDegree = 3; //randGen.GetInt32(3, 6);

                var curve = PhBezierCurve2D.CreateRandom(randGen, uDegree, vDegree, wDegree);

                // Full C2 pipeline with BOTH end accelerations (success flag
                // discarded; errors measured below).
                (_, curve, _) = curve.SetEndPoints(
                    point0, 
                    point1, 
                    tangent0, 
                    tangent1, 
                    acceleration0, 
                    acceleration1
                );

                // Measured errors on all six C2 quantities.
                var p0 = (curve.GetPoint(0) - point0).L2Norm();
                var p1 = (curve.GetPoint(1) - point1).L2Norm();

                var t0 = (curve.GetTangentVector(0) - tangent0).L2Norm();
                var t1 = (curve.GetTangentVector(1) - tangent1).L2Norm();

                var a0 = (curve.GetAccelerationVector(0) - acceleration0).L2Norm();
                var a1 = (curve.GetAccelerationVector(1) - acceleration1).L2Norm();

                Console.WriteLine($"Curve {i} endpoint constraint errors:");
                Console.WriteLine($"       Positions: {p0}, {p1}");
                Console.WriteLine($"        Tangents: {t0}, {t1}");
                Console.WriteLine($"   Accelerations: {a0}, {a1}");
                Console.WriteLine();

                // Uniform 1e-5 acceptance gate (note: far tighter than the pipeline's
                // internal 1e-2 acceleration gate).
                if (p0 > 1e-5 || p1 > 1e-5 || t0 > 1e-5 || t1 > 1e-5 || a0 > 1e-5 || a1 > 1e-5)
                    continue;

                curveList.Add(curve);
            }

            Console.WriteLine($"Found {curveList.Count} curves");

            var boundingBox = 
                Float64BoundingBox2D.Containing<IFloat64BoundedShape2D>(curveList);

            var drawingBoard = ImageSharpDrawingBoard.Create(
                WorldToScreenMap2D.FromScreenWidth(
                    boundingBox, 
                    1600
                ),
                Color.White
            );

            foreach (var curve2 in curveList)
                drawingBoard.DrawPolyLine(
                    curve2.ToAdaptivePolyline(),
                    new ImageSharpLineDrawingStyle(Color.Black)
                );

            drawingBoard.Image.SaveAsPng(
                Path.Combine(workingFolder, "Constrained Accelerations Example.png"),
                new PngEncoder()
                {
                    ColorType = PngColorType.RgbWithAlpha,
                    CompressionLevel = PngCompressionLevel.NoCompression,
                    TransparentColorMode = TransparentColorMode.Clear
                }
            );

            Console.WriteLine("Bounding box: " + boundingBox);
        }

        /// <summary>
        /// C2 variant with ONLY the START acceleration constrained (the 6-argument
        /// SetEndPoints overload), PLUS quality gates: accepted curves must also be
        /// free of cusps and self-intersections. An unbounded while-loop collects
        /// exactly 100 accepted curves, counting all trials (j).
        /// </summary>
        /// <remarks>
        /// The cusp/loop gates (HasCusps: common-root matching on the hodograph;
        /// HasLoops: adaptive-tessellation self-intersection test) reject otherwise-
        /// valid fits - the trials-to-acceptance ratio j/100 measures how often the
        /// constrained solves produce REGULAR curves. NOTE: the console line "Curve {i}"
        /// prints the REMAINING count (counting down from 100), not the trial index.
        /// Renders on an 8000-px board (1600*5).
        /// </remarks>
        public static void ConstrainedAccelerationsExample2()
        {
            const string workingFolder = @"D:\";

            var randGen = new Random(10);
            
            LinFloat64Vector2D point0 = (-5, 0);
            LinFloat64Vector2D point1 = (5, 0);

            // Reference curve supplying feasible tangent + start-acceleration data.
            var originalCurve = PhBezierCurve2D.CreateRandom(
                randGen, 3, 3, 3
            ).SetEndPoints(point0, point1);

            var tangent0 = originalCurve.GetTangentVector(0);
            var tangent1 = originalCurve.GetTangentVector(1);

            var acceleration0 = originalCurve.GetAccelerationVector(0);
            var acceleration1 = originalCurve.GetAccelerationVector(1);

            Console.WriteLine("Original endpoint constraints:");
            Console.WriteLine($"       Positions: {point0.ToTupleString()}, {point1.ToTupleString()}");
            Console.WriteLine($"        Tangents: {tangent0.ToTupleString()}, {tangent1.ToTupleString()}");
            Console.WriteLine($"   Accelerations: {acceleration0.ToTupleString()}, {acceleration1.ToTupleString()}");
            Console.WriteLine();

            var curveList = new List<PhBezierCurve2D>();

            // Collect exactly 100 accepted curves (i counts DOWN on acceptance; j
            // counts ALL trials; the loop is unbounded - it relies on the randomized
            // solves eventually passing all gates).
            var i = 100;
            var j = 0;
            while (i > 0)
            {
                var uDegree = 3; //randGen.GetInt32(3, 6);
                var vDegree = 3; //randGen.GetInt32(3, 6);
                var wDegree = 3; //randGen.GetInt32(3, 6);

                var curve = PhBezierCurve2D.CreateRandom(randGen, uDegree, vDegree, wDegree);

                // C2 pipeline with START acceleration only (the 6-arg overload ->
                // the 8-residual refitter; the end acceleration is free).
                (_, curve, _) = curve.SetEndPoints(
                    point0, 
                    point1, 
                    tangent0, 
                    tangent1, 
                    acceleration0
                );

                var p0 = (curve.GetPoint(0) - point0).L2Norm();
                var p1 = (curve.GetPoint(1) - point1).L2Norm();

                var t0 = (curve.GetTangentVector(0) - tangent0).L2Norm();
                var t1 = (curve.GetTangentVector(1) - tangent1).L2Norm();

                var a0 = (curve.GetAccelerationVector(0) - acceleration0).L2Norm();

                Console.WriteLine($"Curve {i} endpoint constraint errors:");
                Console.WriteLine($"       Positions: {p0}, {p1}");
                Console.WriteLine($"        Tangents: {t0}, {t1}");
                Console.WriteLine($"   Accelerations: {a0}");
                Console.WriteLine();

                j++;

                // 1e-5 acceptance on the five constrained quantities.
                if (p0 > 1e-5 || p1 > 1e-5 || t0 > 1e-5 || t1 > 1e-5 || a0 > 1e-5)
                    continue;

                // REGULARITY gates: reject cusp-bearing or self-intersecting curves.
                var hasCusp = curve.HasCusps();
                var hasLoop = curve.HasLoops();

                if (hasCusp || hasLoop)
                    continue;

                curveList.Add(curve);
                i--;
            }

            Console.WriteLine($"Found {curveList.Count} curves from {j} curves");

            var boundingBox = 
                Float64BoundingBox2D.Containing<IFloat64BoundedShape2D>(curveList);

            // 8000-px wide board for the 100-curve family.
            var drawingBoard = ImageSharpDrawingBoard.Create(
                WorldToScreenMap2D.FromScreenWidth(
                    boundingBox, 
                    1600*5
                ),
                Color.White
            );

            foreach (var curve2 in curveList)
                drawingBoard.DrawPolyLine(
                    curve2.ToAdaptivePolyline(),
                    new ImageSharpLineDrawingStyle(Color.Black)
                );

            drawingBoard.Image.SaveAsPng(
                Path.Combine(workingFolder, "Constrained Accelerations Example.png"),
                new PngEncoder()
                {
                    ColorType = PngColorType.RgbWithAlpha,
                    CompressionLevel = PngCompressionLevel.NoCompression,
                    TransparentColorMode = TransparentColorMode.Clear
                }
            );

            Console.WriteLine("Bounding box: " + boundingBox);
        }

        /// <summary>
        /// [DUPLICATE] This method is byte-identical to
        /// <see cref="ConstrainedAccelerationsExample1"/> - including the output file
        /// name, so whichever runs later overwrites the other's PNG. The name suggests
        /// an intended optimization demo (e.g., energy/curvature minimization over the
        /// constrained family) that was never implemented; the body was left as a copy
        /// of the C2 example. Retained verbatim per the identical-regeneration
        /// requirement - see the reference document, Known Issues #1.
        /// </summary>
        public static void OptimizationExample()
        {
            const string workingFolder = @"D:\";

            var randGen = new Random(10);
            
            LinFloat64Vector2D point0 = (-5, 0);
            LinFloat64Vector2D point1 = (5, 0);

            var originalCurve = PhBezierCurve2D.CreateRandom(
                randGen, 3, 3, 3
            ).SetEndPoints(point0, point1);

            var tangent0 = originalCurve.GetTangentVector(0);
            var tangent1 = originalCurve.GetTangentVector(1);

            var acceleration0 = originalCurve.GetAccelerationVector(0);
            var acceleration1 = originalCurve.GetAccelerationVector(1);

            Console.WriteLine("Original endpoint constraints:");
            Console.WriteLine($"       Positions: {point0.ToTupleString()}, {point1.ToTupleString()}");
            Console.WriteLine($"        Tangents: {tangent0.ToTupleString()}, {tangent1.ToTupleString()}");
            Console.WriteLine($"   Accelerations: {acceleration0.ToTupleString()}, {acceleration1.ToTupleString()}");
            Console.WriteLine();

            var curveList = new List<PhBezierCurve2D>();

            for (var i = 0; i < 100; i++)
            {
                var uDegree = 3; //randGen.GetInt32(3, 6);
                var vDegree = 3; //randGen.GetInt32(3, 6);
                var wDegree = 3; //randGen.GetInt32(3, 6);

                var curve = PhBezierCurve2D.CreateRandom(randGen, uDegree, vDegree, wDegree);

                (_, curve, _) = curve.SetEndPoints(
                    point0, 
                    point1, 
                    tangent0, 
                    tangent1, 
                    acceleration0, 
                    acceleration1
                );

                var p0 = (curve.GetPoint(0) - point0).L2Norm();
                var p1 = (curve.GetPoint(1) - point1).L2Norm();

                var t0 = (curve.GetTangentVector(0) - tangent0).L2Norm();
                var t1 = (curve.GetTangentVector(1) - tangent1).L2Norm();

                var a0 = (curve.GetAccelerationVector(0) - acceleration0).L2Norm();
                var a1 = (curve.GetAccelerationVector(1) - acceleration1).L2Norm();

                Console.WriteLine($"Curve {i} endpoint constraint errors:");
                Console.WriteLine($"       Positions: {p0}, {p1}");
                Console.WriteLine($"        Tangents: {t0}, {t1}");
                Console.WriteLine($"   Accelerations: {a0}, {a1}");
                Console.WriteLine();

                if (p0 > 1e-5 || p1 > 1e-5 || t0 > 1e-5 || t1 > 1e-5 || a0 > 1e-5 || a1 > 1e-5)
                    continue;

                curveList.Add(curve);
            }

            Console.WriteLine($"Found {curveList.Count} curves");

            var boundingBox = 
                Float64BoundingBox2D.Containing<IFloat64BoundedShape2D>(curveList);

            var drawingBoard = ImageSharpDrawingBoard.Create(
                WorldToScreenMap2D.FromScreenWidth(
                    boundingBox, 
                    1600
                ),
                Color.White
            );

            foreach (var curve2 in curveList)
                drawingBoard.DrawPolyLine(
                    curve2.ToAdaptivePolyline(),
                    new ImageSharpLineDrawingStyle(Color.Black)
                );

            drawingBoard.Image.SaveAsPng(
                Path.Combine(workingFolder, "Constrained Accelerations Example.png"),
                new PngEncoder()
                {
                    ColorType = PngColorType.RgbWithAlpha,
                    CompressionLevel = PngCompressionLevel.NoCompression,
                    TransparentColorMode = TransparentColorMode.Clear
                }
            );

            Console.WriteLine("Bounding box: " + boundingBox);
        }

        // =========================================================================================
        // §6. AREA BETWEEN CURVES
        // =========================================================================================

        /// <summary>
        /// Computes the area between two hand-crafted polylines sharing the endpoints
        /// (0,0) and (2,0): a triangular arch (peak (1,2)) and a trapezoidal arch
        /// (plateau y = 1 over x in [0.5, 1.5]).
        /// </summary>
        /// <remarks>
        /// VERIFIED EXPECTED OUTPUT: 0.5. Both chains are graphs over [0,2]; the
        /// between-area is the integral of |y1 - y2|: zero on [0,0.5] and [1.5,2],
        /// and 0.25 on each of [0.5,1] and [1,1.5] - total 0.5. Equivalently, closing
        /// each chain with the shared chord gives enclosed areas 2 (triangle) and 1.5
        /// (trapezoid), and |2 - 1.5| = 0.5 since the regions are nested. Full
        /// computation in the reference document §6.
        /// </remarks>
        public static void GetAreaExample1()
        {
            // Example polylines with same endpoints
            // Arch 1: triangle (0,0) -> (1,2) -> (2,0).
            var polyline1 = new List<LinFloat64Vector2D>
            {
                LinFloat64Vector2D.Create(0, 0),
                LinFloat64Vector2D.Create(1, 2),
                LinFloat64Vector2D.Create(2, 0)
            }.ToPolyline();

            // Arch 2: trapezoid (0,0) -> (0.5,1) -> (1.5,1) -> (2,0).
            var polyline2 = new List<LinFloat64Vector2D>
            {
                LinFloat64Vector2D.Create(0, 0),
                LinFloat64Vector2D.Create(0.5, 1),
                LinFloat64Vector2D.Create(1.5, 1),
                LinFloat64Vector2D.Create(2, 0)
            }.ToPolyline();

            // Area between the two chains (position tolerance 1e-5).
            var area = polyline1.GetArea(polyline2, 1e-5);
            Console.WriteLine($"Area between polylines: {area}");
        }

        /// <summary>
        /// Collects exactly two position-constrained (3,3,3)-generator curves (degree
        /// 10) spanning the common endpoints (-5,0) -> (5,0), then computes the area
        /// between their adaptive tessellations. Because only POSITIONS are
        /// constrained, the two curves are different arches over the shared chord and
        /// the between-area is a well-defined geometric quantity.
        /// </summary>
        /// <remarks>
        /// The acceptance while-loop is expected to terminate after exactly 2 trials:
        /// the position-only constraint is exact (chord similarity), so the 1e-5 gate
        /// passes on the first attempts ("Found 2 curves from 2 trials"). Each curve
        /// is drawn in a fresh random color (randGen.GetColor()).
        /// </remarks>
        public static void GetAreaExample2()
        {
            const string workingFolder = @"D:\";

            var randGen = new Random(10);
            
            LinFloat64Vector2D point0 = (-5, 0);
            LinFloat64Vector2D point1 = (5, 0);

            Console.WriteLine("Original endpoint constraints:");
            Console.WriteLine($"   Positions: {point0.ToTupleString()}, {point1.ToTupleString()}");
            Console.WriteLine();

            var curveList = new List<PhBezierCurve2D>();

            // Collect exactly 2 accepted curves (i counts down; j counts trials).
            var i = 2;
            var j = 0;
            while (i > 0)
            {
                var uDegree = 3;
                var vDegree = 3;
                var wDegree = 3;

                var curve = PhBezierCurve2D.CreateRandom(randGen, uDegree, vDegree, wDegree);

                // Exact position-only constraint.
                curve = curve.SetEndPoints(
                    point0, 
                    point1
                );

                // Measured endpoint errors (expected ~machine epsilon).
                var p0 = (curve.GetPoint(0) - point0).L2Norm();
                var p1 = (curve.GetPoint(1) - point1).L2Norm();

                Console.WriteLine($"Curve {i} endpoint constraint errors:");
                Console.WriteLine($"       Positions: {p0}, {p1}");
                Console.WriteLine();

                j++;

                if (p0 > 1e-5 || p1 > 1e-5)
                    continue;

                curveList.Add(curve);
                i--;
            }

            Console.WriteLine($"Found {curveList.Count} curves from {j} trials");

            var boundingBox = 
                Float64BoundingBox2D.Containing<IFloat64BoundedShape2D>(curveList);

            var drawingBoard = ImageSharpDrawingBoard.Create(
                WorldToScreenMap2D.FromScreenWidth(
                    boundingBox, 
                    1600
                ),
                Color.White
            );

            // Each arch in a fresh random color.
            foreach (var curve2 in curveList)
                drawingBoard.DrawPolyLine(
                    curve2.ToAdaptivePolyline(),
                    new ImageSharpLineDrawingStyle(randGen.GetColor())
                );

            drawingBoard.Image.SaveAsPng(
                Path.Combine(workingFolder, "Get Area Example 2.png"),
                new PngEncoder()
                {
                    ColorType = PngColorType.RgbWithAlpha,
                    CompressionLevel = PngCompressionLevel.NoCompression,
                    TransparentColorMode = TransparentColorMode.Clear
                }
            );

            Console.WriteLine("Bounding box: " + boundingBox);
            
            // Area between the two arches' adaptive tessellations (tolerance 1e-5).
            var polyline1 = curveList[0].ToAdaptivePolyline();
            var polyline2 = curveList[1].ToAdaptivePolyline();

            var area = polyline1.GetArea(polyline2, 1e-5);
            Console.WriteLine($"Area between polylines: {area}");
        }

        // =========================================================================================
        // §7. C2 LINE-JOINING TRANSITIONS (CORNER BLENDS)
        // =========================================================================================

        /// <summary>
        /// Generates 100 random corners (three points drawn uniformly in [1,10]^2),
        /// rejects near-collinear ones (interior angle outside [1 deg, 359 deg]), and
        /// renders the C2 corner blend (TryJoinLinesC2, 3-point overload, generator
        /// degree 5 => Bezier degree 16) against its control polygon - one PNG per
        /// successfully blended corner.
        /// </summary>
        /// <remarks>
        /// COUNTER SEMANTICS: the angle filter runs BEFORE the counter decrement (so
        /// rejected corners don't count toward the 100), but a FAILED blend (found =
        /// false) is counted (i-- already happened) - the figure series can contain
        /// gaps, and fewer than 100 PNGs may result. File indices count DOWN
        /// ("…099.png" first, "…000.png" last) while the console angle counter counts
        /// UP. NOTE: the local constant scalingFactor (10) is never used in this
        /// method (dead constant; the companion LineJoinExample2 does use its own).
        /// </remarks>
        public static void LineJoinExample1()
        {
            const string workingFolder = @"D:\";
            const int degree = 5;
            const double scalingFactor = 10d;
            

            var randGen = new Random(10);

            var i = 100;
            while (i > 0)
            {
                // Random corner: outer points and vertex, uniform in [1,10]^2.
                var p1 = randGen.GetLinVector2D(1, 10);
                var p2 = randGen.GetLinVector2D(1, 10);
                var p3 = randGen.GetLinVector2D(1, 10);

                // Interior angle CCW from leg (p1 - p2) to leg (p3 - p2); reject
                // near-degenerate (nearly collinear same-direction) corners BEFORE
                // counting this draw toward the 100.
                var angle = (p1 - p2).GetAngleCCw(p3 - p2).DegreesValue;
                if (angle < 1 || angle > 359) continue;

                i--;

                Console.Write($"Angle {100 - i:D2}: {angle:G} degrees ");

                // C2 corner blend for the 3-point corner (degree-5 generators).
                var (found, phCurve) = 
                    PhBezierCurve2D.TryJoinLinesC2(randGen, degree, p1, p2, p3);

                if (!found)
                {
                    // Blend failed (100 internal trials exhausted) - this corner still
                    // consumed the counter; skip its figure.
                    Console.WriteLine($"not found");
                    continue;
                }

                // Cusp-aware adaptive tessellation of the blend.
                var phCurvePolyline = 
                    phCurve.ToAdaptivePolyline();

                // Control polygon p1 -> p2 -> p3 (the corner being blended).
                var controlPolygon = 
                    new Float64Polyline2D(p1, p2, p3);

                var boundingBox = 
                    Float64BoundingBox2D.Containing(phCurvePolyline.Concat(controlPolygon));

                var drawingBoard = ImageSharpDrawingBoard.Create(
                    WorldToScreenMap2D.FromScreenWidth(
                        boundingBox, 
                        1600
                    ),
                    Color.White
                );

                // Control polygon (thin black) + blend (thick blue).
                drawingBoard.DrawPolyLine(
                    controlPolygon, 
                    new ImageSharpLineDrawingStyle(Color.Black)
                );
                    
                drawingBoard.DrawPolyLine(
                    phCurvePolyline,
                    new ImageSharpLineDrawingStyle(Color.Blue, 3)
                );

                drawingBoard.Image.SaveAsPng(
                    Path.Combine(workingFolder, $"Line Join Example 1 {i:D3}.png"),
                    new PngEncoder()
                    {
                        ColorType = PngColorType.RgbWithAlpha,
                        CompressionLevel = PngCompressionLevel.NoCompression,
                        TransparentColorMode = TransparentColorMode.Clear
                    }
                );

                Console.WriteLine($"finished");
            }
        }

        /// <summary>
        /// Systematic angle sweep of the CANONICAL corner blend: for each integer
        /// angle from 5 deg to 355 deg (351 values), constructs the C2 blend via the
        /// ANGLE overload of TryJoinLinesC2 (unit legs, vertex at the origin,
        /// generator degree 5) and renders the legs, the vertex-to-midpoint segment,
        /// and the blend on a fixed [-1,1]^2 view - one PNG per successfully solved
        /// angle.
        /// </summary>
        /// <remarks>
        /// The sweep deliberately covers BOTH construction branches: angles &lt;= 180 deg
        /// are solved directly; angles > 180 deg (reflex corners) are solved through
        /// the internal mirror-and-reflect path (the canonical non-reflex corner
        /// 360 deg - alpha, with the result reflected across the x-axis - an exact PH
        /// operation). The drawn vertex-to-midpoint segment visualizes the interior
        /// guidance point direction (approximately the angle bisector). Failures are
        /// skipped silently (no figure, no log). scalingFactor = 1 defines the fixed
        /// [-1,1]^2 world view (the unit-leg canonical corner fits it).
        /// </remarks>
        public static void LineJoinExample2()
        {
            const string workingFolder = @"D:\";
            const int degree = 5;
            const double scalingFactor = 1d;

            var randGen = new Random(10);

            // Angle grid: 5..355 degrees inclusive, step 1 (351 values), converted to
            // polar angles.
            var angle1 = 5d;
            var angle2 = 360 - angle1;
            var angleCount = (angle2 - angle1 + 1).CeilingToInt32();
            var angleList = 
                angle1.GetLinearRange(angle2, angleCount)
                    .Select(a => a.DegreesToPolarAngle())
                    .ToArray();

            for (var i = 0; i < angleList.Length; i++)
            {
                var angle = angleList[i];

                // Canonical unit-leg C2 corner blend for this angle (direct branch for
                // alpha <= 180 deg, mirror+reflect branch for alpha > 180 deg).
                var (found,  phCurve) =
                    PhBezierCurve2D.TryJoinLinesC2(randGen, degree, angle);

                if (!found) continue;
                
                // Blend endpoints and midpoint (the legs run from the endpoints
                // through the origin vertex).
                var p0 = phCurve.GetPoint(0);
                var pMid = phCurve.GetPoint(0.5);
                var p1 = phCurve.GetPoint(1);
                
                Console.WriteLine($"Found solution for angle {i}: {angle.DegreesValue} degrees");
                    
                // Fixed [-1,1]^2 world view (scalingFactor = 1).
                var boundingBox = 
                    Float64BoundingBox2D.Containing(
                        (-scalingFactor, -scalingFactor), 
                        (scalingFactor, scalingFactor)
                    );

                var drawingBoard = ImageSharpDrawingBoard.Create(
                    WorldToScreenMap2D.FromScreenWidth(
                        boundingBox, 
                        1600
                    ),
                    Color.White
                );

                // The two legs: endpoint -> vertex (origin) -> endpoint.
                drawingBoard.DrawPolyLine(
                    [p0, LinFloat64Vector2D.Zero, p1], 
                    new ImageSharpLineDrawingStyle(Color.Black)
                );
                    
                // Vertex -> blend midpoint (approximately the bisector direction).
                drawingBoard.DrawLine(
                    (LinFloat64Vector2D.Zero, pMid),
                    new ImageSharpLineDrawingStyle(Color.Black)
                );

                // The C2 blend itself (thick blue).
                drawingBoard.DrawPolyLine(
                    phCurve.ToAdaptivePolyline(),
                    new ImageSharpLineDrawingStyle(Color.Blue, 3)
                );

                drawingBoard.Image.SaveAsPng(
                    Path.Combine(workingFolder, $"Line Join Example 2 {i:D3}.png"),
                    new PngEncoder()
                    {
                        ColorType = PngColorType.RgbWithAlpha,
                        CompressionLevel = PngCompressionLevel.NoCompression,
                        TransparentColorMode = TransparentColorMode.Clear
                    }
                );
            }
        }
    }
}