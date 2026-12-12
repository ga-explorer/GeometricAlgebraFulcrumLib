// =============================================================================================
//  UavTrajectoryOptimization.cs
// ---------------------------------------------------------------------------------------------
//  Sample driver for the complete UAV trajectory-optimization pipeline built on planar
//  Pythagorean-Hodograph (PH) curves. This file contains no numerical kernels of its
//  own - it ORCHESTRATES the library components documented in the companion references
//  (PhBezierCurve2D, PhBezierPolyCurve2D, PhBezierCurve2DRefitter, BezierCurve2D).
//
//  PIPELINE ARCHITECTURE (both examples follow the same stages)
//  -----------------------------------------------------------
//   STAGE 1  Configuration & reproducibility
//            Hard-coded output folder, PH generator degree (5 => corner Bezier degree
//            3*5 + 1 = 16), seeded RNG (seed 10) making every randomized stage
//            (maze doors, Monte-Carlo solves, random search) reproducible.
//
//   STAGE 2  PH C2 corner-blend cache  (PhBezierCurveC2Cache2D)
//            Memoized C2 corner blends for UNIT corners of the given degree, persisted
//            as gzip-compressed JSON ("CreateOrRead": built on first run, loaded
//            thereafter). This amortizes the expensive Monte-Carlo corner construction
//            (TryJoinLinesC2, 100 trials each) across runs of the whole application.
//
//   STAGE 3  Environment synthesis  (PolygonMazeComposer)
//            A synthetic 2D "maze": concentric hexagonal wall levels (sideCount = 6)
//            with a bounded number of random doors per level. The wall segments are
//            the obstacle set. Persisted as JSON.gz (full example) or CSV (illustrated
//            example). UNITS: environment coordinates are in KILOMETERS by convention.
//
//   STAGE 4  Free-space roadmap  (VoronoiMazeSolver2D)
//            Voronoi diagram over sites derived from the obstacle geometry; its edges
//            are loci locally maximally distant from the obstacles - a medial-axis-
//            like skeleton of the free space. Edges are filtered by clearance
//            (minObstacleDistance), subdivided (maxEdgeLength), their density governed
//            by maxVoronoiSiteDistance, and dead-end leaves shorter than
//            minLeafEdgeLength are pruned. The surviving free-edge network is exposed
//            as an adjacency graph (nodes = junction points) plus polyline chains.
//
//   STAGE 5  Graph search  (A* path finder on the roadmap)
//            The path finder is built ONCE and can serve multiple queries. Arbitrary
//            query points are snapped to the nearest roadmap node pair
//            (GetNearestNodePair); TryFindPath searches the graph (obstacle-aware
//            edge validation at a safety distance) and optionally simplifies the
//            resulting polyline (tolerance 1e-2; toggleable - see the illustrated
//            example, which computes both the raw and the simplified path).
//
//   STAGE 6  Path optimization  (gene-based random search - PLACEHOLDER)
//            A candidate path is encoded as a "gene" of 2 * (N - 2) doubles - one
//            (x, y) displacement per INTERIOR vertex of the simplified path. Random
//            genes are decoded (CreateFromGene, validated against obstacles at
//            safetyDistance), scored (GetMetrics: length + min obstacle distance),
//            and accepted only if clearance >= 0.1 AND strictly shorter than the
//            incumbent. Pure independent sampling around the A* path - flagged with a
//            TODO to replace by a real optimization method.
//
//   STAGE 7  Trajectory conversion  (PhBezierPolyCurve2D.FromPolyline, obstacle-aware)
//            The optimized polyline becomes a C2 PH chain: one cached corner blend per
//            interior vertex (leg length = min(4 * (clearance at vertex), quarter of
//            the shorter leg)), connected by Monte-Carlo C2 joins (generator degrees
//            3 / 4 / 3). See the PhBezierPolyCurve2D reference, §3.
//
//   STAGE 8  Physical analysis  (UAV flight layer)
//            PhysicalLengthScale = 1000 (1 curve unit = 1 km = 1000 m, consistent with
//            the km environment convention), PhysicalSpeed = 20 m/s (constant-speed
//            profile). The summary reports min/max/mean of curvature (1/m), lateral
//            acceleration (m/s^2), bank angle (DEGREES) and turn radius (m), sampled
//            at 0.1 s resolution with a 5-sample median filter on the scalar signals.
//
//   STAGE 9  Visualization & export
//            ImageSharp drawing board (world-to-screen auto-mapped PNG) for the maze,
//            roadmap, paths and the PH trajectory; OxyPlot time-series figures
//            (position / velocity / acceleration / lateral acceleration / curvature /
//            bank angle) saved as PNGs.
//
//  THE TWO EXAMPLES
//  ----------------
//   FullAlgorithmExample - the complete automated pipeline (12 maze levels, one query,
//      random-search optimization, single composite figure per path).
//   IllustratedExample   - a smaller staged variant (5 levels) that emits a SERIES of
//      intermediate figures (Maze1..Maze6) exposing each pipeline stage visually, plus
//      the six time-series plots; it also demonstrates the options-object solver API
//      and explicit Voronoi composition.
//
//  FILE ORGANIZATION: only two peer-level driver methods exist, so no member
//  re-grouping applies; the grouping below is expressed as stage banners INSIDE the
//  methods (§A = FullAlgorithmExample, §B = IllustratedExample).
// =============================================================================================

using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Polytopes.Space2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.DrawingStyles;
using GeometricAlgebraFulcrumLib.Modeling.Research.UAVs;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier;
using SixLabors.ImageSharp.Drawing;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Files;
using SixLabors.ImageSharp;

namespace GeometricAlgebraFulcrumLib.Samples.Research
{
    /// <summary>
    /// Sample drivers for the full UAV trajectory-optimization pipeline:
    /// maze synthesis -> Voronoi free-space roadmap -> A* path finding -> random-search
    /// path optimization -> C2 PH poly-curve conversion -> physical (flight) analysis
    /// -> visualization. See the file banner for the stage-by-stage description and the
    /// companion reference document for the mathematical/numerical details.
    /// </summary>
    public static class UavTrajectoryOptimization
    {
        // =========================================================================================
        // §A. FullAlgorithmExample — END-TO-END AUTOMATED PIPELINE
        // =========================================================================================

        /// <summary>
        /// Runs the complete UAV trajectory-optimization pipeline end to end:
        /// cache loading/creation, 12-level maze synthesis, Voronoi roadmap construction,
        /// A* path queries (nearest-node snapping), Monte-Carlo random-search path
        /// optimization, obstacle-aware C2 PH poly-curve conversion, physical-property
        /// summarization, and composite visualization - with wall-clock timings printed
        /// for the expensive stages. All randomized stages are driven by a single seeded
        /// RNG (seed 10), making the run reproducible.
        /// </summary>
        public static void FullAlgorithmExample()
        {
            // ── STAGE 1: configuration ───────────────────────────────────────────────
            // showMaze toggles the obstacle overlay in the final figure.
            const bool showMaze = true;
            const string workingFolder = @"D:\";
            // PH generator degree for the corner blends (degree 5 => Bezier degree 16).
            const int phcDegree = 5;
            
            // Single seeded RNG shared by ALL randomized stages (maze doors, Monte-Carlo
            // corner/join solves, random search) - the seed makes the run reproducible.
            var randGen = new Random(Seed: 10);

            // ── STAGE 2: PH C2 corner-blend cache ────────────────────────────────────
            // Construct/Read PH Curve C2 Cache
            // Memoized unit-leg C2 corner blends for the given degree; gzip-JSON
            // persisted next to the maze outputs, so the expensive Monte-Carlo corner
            // construction happens only on the very first run.
            var c2Cache =
                PhBezierCurveC2Cache2D.CreateOrRead(
                    degree: phcDegree, 
                    sideLength: 1, 
                    jsonFilePath: System.IO.Path.Combine(
                        path1: workingFolder,
                        path2: $"PhBezierCurveC2Cache2D_{phcDegree}-1.json.gz"
                    ), 
                    useCompression: true
                );

            // We assume environment size in km, and UAV speed around 20 m/s = 0.02 km/s

            // ── STAGE 3: environment synthesis (maze) ───────────────────────────────
            // Initialize maze composer and generate maze segments
            // Hexagonal maze (sideCount = 6), 12 concentric levels, up to 15 doors per
            // level; base outer radius 1 (km per level by the convention above - the
            // query points below, up to ~10 km from the center, fit the 12-level span).
            var mazeComposer =
                new PolygonMazeComposer(
                    baseOuterRadius: 1,
                    sideCount: 6,
                    levelCount: 12,
                    maxDoorsPerLevel: 15
                );

            var obstacles =
                mazeComposer.GenerateMaze(randomGenerator: randGen);
            
            // Persist the maze (compressed JSON) for reuse/inspection.
            obstacles.SaveSegmentsToJson(
                filePath: System.IO.Path.Combine(
                    path1: workingFolder,
                    path2: $"Maze_{mazeComposer.SideCount}-{mazeComposer.LevelCount}.json.gz"
                ), 
                compress: true
            );

            // ── STAGE 4: free-space roadmap (Voronoi solver) ─────────────────────────
            // Initialize maze solver and drawing board
            // Static-factory API with inline options: site density cap 1 (km), edge
            // subdivision cap 100, clearance floor 0.15 (km), leaf pruning at 0.5 (km).
            var time1 = DateTime.Now;

            var mazeSolver = VoronoiMazeSolver2D.Solve(
                mazeSegments: obstacles, 
                maxVoronoiSiteDistance: 1, 
                maxEdgeLength: 100, 
                minObstacleDistance: 0.15, 
                minLeafEdgeLength: 0.5
            );

            var time2 = DateTime.Now;

            // Roadmap by-products: free-edge polyline chains, the adjacency graph
            // (search domain), and the flat free-edge list (used only for the count).
            var freePolylines =
                mazeSolver.FreeEdgeChains;

            var adjGraph =
                mazeSolver.AdjacencyGraph;

            var freeEdges =
                mazeSolver.FreeEdges;

            Console.WriteLine(value: $"Built {freePolylines.Count} polyline chains containing {freeEdges.Count} free-space Voronoi edges in {time2 - time1} seconds.");
            
            // ── STAGE 5: path queries (A* on the roadmap) ───────────────────────────
            // Build complete roadmap once using A* search
            var pathFinder = adjGraph.GetAStarPathFinder();

            // Now we can handle multiple optimal path queries
            // Query endpoints are given as raw points (relying on the implicit
            // value-tuple -> LinFloat64Vector2D conversions) and snapped to the
            // nearest roadmap node pair; a single (center -> near-outer-ring) query is
            // configured here.
            var queries =
                new (LinFloat64Vector2D, LinFloat64Vector2D)[]
                {
                    ((0, 0), (-10, 0.5))
                }.Select(adjGraph.GetNearestNodePair).ToArray();

            var pathIndex = 0;
            foreach (var (start, goal) in queries)
            {
                pathIndex++;

                Console.WriteLine(value: $"Solving path {pathIndex} of {queries.Length}");

                // A* search with obstacle-aware validation at safety distance 0.2 and
                // path simplification at tolerance 1e-2 (signature inferred from the
                // illustrated example, which toggles simplification explicitly).
                time1 = DateTime.Now;
                var (pathFound, path) =
                    pathFinder.TryFindPath(
                        start, 
                        goal, 
                        obstacles, 
                        0.2, 
                        1e-2
                    );
                time2 = DateTime.Now;

                if (!pathFound)
                {
                    Console.WriteLine(value: $"No path found in {time2 - time1} seconds");
                }
                else
                {
                    Console.WriteLine(value: $"Path found with {path.Count} points in {time2 - time1} seconds");

                    // ── STAGE 6: path optimization (random search - PLACEHOLDER) ────
                    // Create a random path from the solution path
                    // Randomized initial incumbent (clearance 0.2), from which the
                    // Monte-Carlo loop below seeks shorter feasible variants.
                    var bestPath =
                        path.CreateRandom(obstacles, 0.2, randGen);

                    // TODO: Replace this random search loop with an optimization method
                    // 10000 independent random genes; each gene = 2 * (N - 2) doubles,
                    // i.e. one (x, y) displacement per interior vertex. Candidates are
                    // decoded from the ORIGINAL A* path (not from the incumbent), kept
                    // only when clearance >= 0.1 and strictly shorter than the best.
                    var itrCount = 10000;
                    while (itrCount > 0)
                    {
                        itrCount--;

                        var gene =
                            randGen.GetFloat64Array1D(size: 2 * (path.Count - 2));

                        var candidatePath =
                            path.CreateFromGene(
                                gene: gene,
                                obstacles: obstacles,
                                safetyDistance: 0.1
                            );

                        var candidatePathMetrics =
                            candidatePath.GetMetrics(obstacles);

                        // Feasibility gate: minimum obstacle distance.
                        if (candidatePathMetrics.GetMinObstacleDistance() < 0.1)
                            continue;

                        // Objective: polyline length (no smoothness/energy term - the
                        // PH conversion in stage 7 supplies the smoothness).
                        if (candidatePathMetrics.Length < bestPath.Length)
                            bestPath = candidatePath;
                    }

                    //randomPath = randomPath.IncreaseVertexAngles(obstacles, 0.1);

                    // ── STAGE 7: PH poly-curve conversion ──────────────────────────
                    // Convert the path into a PH poly-curve trajectory
                    // Obstacle-aware FromPolyline: cached corner blends at the interior
                    // vertices (leg sizing from the 0.2 clearance), C2 Monte-Carlo
                    // joins between them (see the PhBezierPolyCurve2D reference, §3).
                    time1 = DateTime.Now;
                    var polyCurve =
                        PhBezierPolyCurve2D.FromPolyline(bestPath, c2Cache, obstacles, 0.2, randGen);
                    time2 = DateTime.Now;
                    Console.WriteLine(value: $"Poly-curve found in {time2 - time1} seconds");

                    // ── STAGE 8: physical analysis (UAV layer) ─────────────────────
                    // Compute and display physical properties of solution trajectory
                    // Each 1 curve length unit = 1000 meters, with 20 m/s UAV speed
                    polyCurve.SetPhysicalProperties(physicalLengthScale: 1000, physicalSpeed: 20);

                    // Range summary at 0.1 s resolution with a 5-sample median filter
                    // on the scalar signals (curvature / lateral accel / bank angle).
                    var rangeSummary =
                        polyCurve.GetPhysicalQuantitiesSummary(timeResolution: 0.1, medianFilterSamples: 5);

                    foreach (var (quantity, range) in rangeSummary)
                        Console.WriteLine(value: $"{quantity}: {range}");

                    //Console.WriteLine($"Length: {polyCurve.TotalLength}");
                    //Console.WriteLine($"Max Curvature: {polyCurve.MaxCurvature}");
                    //Console.WriteLine($"Energy: {polyCurve.Energy}");
                    //Console.WriteLine($"Position error: {polyCurve.PositionError}");
                    //Console.WriteLine($"Tangent error: {polyCurve.TangentError}");
                    //Console.WriteLine($"Acceleration error: {polyCurve.AccelerationError}");

                    // ── STAGE 9: visualization & export ────────────────────────────
                    // Draw the maze and solution
                    // 3200-px board, beige background; the solver supplies the
                    // world-to-screen mapping of the maze extent.
                    using var drawingBoard =
                        mazeSolver.CreateDrawingBoard(width: 1600*2, backgroundColor: Color.Beige);

                    // Draw world border rectangle
                    drawingBoard.DrawRectangle(
                        center: LinFloat64Vector2D.Zero,
                        sizeX: drawingBoard.WorldSizeX,
                        sizeY: drawingBoard.WorldSizeY,
                        lineStyle: new ImageSharpLineDrawingStyle(strokeColor: Color.Black, strokeWidth: 3)
                    );

                    if (showMaze)
                    {
                        // Draw maze levels
                        //for (var i = 0; i < composer.LevelCount; i++)
                        //{
                        //    var polygon = composer.LevelPolygons[i];

                        //    drawingBoard.DrawSides(
                        //        polygon,
                        //        new ImageSharpLineDrawingStyle(Color.Black, 1)
                        //        {
                        //            StrokePattern = [4f, 2f, 1f, 2f]
                        //        }
                        //    );
                        //}

                        // Draw maze segments
                        // (Obstacle walls: thick blue, round end caps.)
                        drawingBoard.DrawLines(
                            pointPairs: obstacles,
                            style: new ImageSharpLineDrawingStyle(strokeColor: Color.Blue, strokeWidth: 7)
                            {
                                EndCapStyle = LineCap.Round
                            }
                        );

                        // Draw maze segment points
                        //drawingBoard.DrawPoints(
                        //    mazeSolver.MazePoints,
                        //    new ImageSharpPointMarkerDrawingStyle(Color.Black, Color.LightSalmon, 1)
                        //    {
                        //        Size = 7,
                        //        Shape = PointMarkerShape.Circle
                        //    }
                        //);

                        // Draw all nodes on adjacency graph
                        //drawingBoard.DrawPoints(
                        //    adjGraph.Nodes,
                        //    new ImageSharpPointMarkerDrawingStyle(Color.Black, Color.LightSalmon, 1)
                        //    {
                        //        Size = 7,
                        //        Shape = PointMarkerShape.Circle
                        //    }
                        //);

                        //Draw all points on simplified polyline paths
                        //drawingBoard.DrawPoints(
                        //    freePolylines.SelectMany(pl => pl),
                        //    new ImageSharpPointMarkerDrawingStyle(Color.Black, Color.LightSalmon, 1)
                        //    {
                        //        Size = 7,
                        //        Shape = PointMarkerShape.Circle
                        //    }
                        //);
                    }
                    
                    //drawingBoard.DrawPolyLine(
                    //    path1,
                    //    new ImageSharpLineDrawingStyle(Color.Blue, 5)
                    //);

                    // A* solution path: vertex markers (black circles) + green polyline.
                    drawingBoard.DrawPoints(
                        path,
                        new ImageSharpPointMarkerDrawingStyle(Color.Black, Color.Black, 1)
                        {
                            Size = 7,
                            Shape = PointMarkerShape.Circle
                        }
                    );

                    drawingBoard.DrawPolyLine(
                        path,
                        new ImageSharpLineDrawingStyle(Color.Green, 3)
                    );

                    var color = Color.DarkBlue; // randGen.GetColor();

                    //drawingBoard.DrawPolyLine(
                    //    randomPath,
                    //    new ImageSharpLineDrawingStyle(color, 1)
                    //);

                    // The final PH trajectory: adaptive (cusp-aware, exact-arc-length
                    // flatness test) tessellation of the poly-curve.
                    drawingBoard.DrawPolyLine(
                        points: polyCurve.ToAdaptivePolyline(),
                        lineStyle: new ImageSharpLineDrawingStyle(strokeColor: color, strokeWidth: 3)
                    );

                    //drawingBoard.DrawLines(
                    //    freeEdges,
                    //    new ImageSharpLineDrawingStyle(Color.LightGreen, 7)
                    //    {
                    //        EndCapStyle = EndCapStyle.Round
                    //    }
                    //);

                    //drawingBoard.DrawLines(
                    //    longestPolyline,
                    //    new ImageSharpLineDrawingStyle(Color.Green, 7)
                    //    {
                    //        EndCapStyle = EndCapStyle.Round
                    //    }
                    //);

                    //drawingBoard.DrawLines(
                    //    freeEdges,
                    //    new ImageSharpLineDrawingStyle(Color.DarkRed, 2)
                    //    {
                    //        EndCapStyle = EndCapStyle.Round
                    //    }
                    //);

                    // Composite figure: maze + A* path + PH trajectory.
                    drawingBoard.SavePngImage(
                        filePath: System.IO.Path.Combine(path1: workingFolder, path2: $"Maze Path {pathIndex}.png")
                    );

                    // Optional per-trajectory figure suites (6 geometric / 6+6 physical
                    // plots, see the PhBezierPolyCurve2D reference, §12):
                    //polyCurve.PlotCurveMetrics(workingFolder);
                    //polyCurve.PlotPhysicalMetricsVsTime(workingFolder);
                    //polyCurve.PlotPhysicalMetricsVsDistance(workingFolder);

                }
            }

        }

        // =========================================================================================
        // §B. IllustratedExample — STAGED PIPELINE WITH INTERMEDIATE FIGURES
        // =========================================================================================

        /// <summary>
        /// A smaller, staged variant of the pipeline (5 maze levels) that emits a SERIES
        /// of intermediate figures — Maze1 (obstacles), Maze2 (Voronoi cells/sites),
        /// Maze3 (free-space edges), Maze4 (raw A* path), Maze5 (raw vs simplified
        /// path), Maze6 (simplified path vs PH trajectory) — plus the six physical
        /// time-series plots. Demonstrates the options-object solver API (with explicit
        /// Voronoi composition), the unsimplified/simplified path pair, and the
        /// library's fluent drawing-board chaining.
        /// </summary>
        public static void IllustratedExample()
        {
            // ── STAGE 1: configuration ───────────────────────────────────────────────
            // NOTE: showMaze is declared but never read in this method (dead constant,
            // kept verbatim; every figure draws the obstacles unconditionally).
            const bool showMaze = true;
            const string workingFolder = @"D:\";
            const int degree = 5;
            
            // Same seed as the full example.
            var randGen = new Random(10);

            // ── STAGE 2: PH C2 corner-blend cache ────────────────────────────────────
            // Construct/Read PH Curve C2 Cache
            // Same cache file as the full example (degree 5, side length 1) - shared
            // across both drivers; positional-argument form of CreateOrRead.
            var c2Cache =
                PhBezierCurveC2Cache2D.CreateOrRead(
                    degree, 
                    1, 
                    System.IO.Path.Combine(
                        workingFolder,
                        $"PhBezierCurveC2Cache2D_{degree}-1.json.gz"
                    ), 
                    true
                );

            // We assume environment size in km, and UAV speed around 20 m/s = 0.02 km/s

            // ── STAGE 3: environment synthesis (maze) ───────────────────────────────
            // Initialize maze composer and generate maze segments
            // Smaller maze than the full example: 5 levels (vs. 12).
            var mazeComposer =
                new PolygonMazeComposer(
                    1,
                    6,
                    5,
                    15
                );

            var obstacles =
                mazeComposer.GenerateMaze(randGen);
            
            // Persist as CSV this time (uncompressed; the bool flag is passed through
            // to the serializer verbatim).
            obstacles.SaveSegmentsToCsv(
                System.IO.Path.Combine(
                    workingFolder,
                    $"Maze_{mazeComposer.SideCount}-{mazeComposer.LevelCount}.csv"
                ), 
                false
            );

            // ── STAGE 4: free-space roadmap (options-object API) ─────────────────────
            // Denser site sampling (0.5 vs. 1), tighter leaf pruning (0.01 vs. 0.5),
            // tighter clearance floor (0.1 vs. 0.15) than the full example.
            var mazeSolverOptions = new VoronoiMazeSolver2D.SolverOptions
            {
                MaxVoronoiSiteDistance = 0.5,
                MaxEdgeLength = 100,
                MinLeafEdgeLength = 0.01,
                MinObstacleDistance = 0.1
            };

            var mazeSolver =
                new VoronoiMazeSolver2D(obstacles, mazeSolverOptions);

            // Explicit Voronoi composition over the solver's sites (the Solve factory
            // of the full example performs this internally); the results (cell
            // centers, finite edges, and - in the commented figure - Delaunay edges
            // and infinite rays) feed the Maze2 figure.
            var voronoiResults = 
                mazeSolver.VoronoiSites.ComposeVoronoi();

            // All roadmap nodes, lexicographically sorted by (x, y) - printed to the
            // console as an inspection aid.
            var freePoints = 
                mazeSolver
                    .AdjacencyGraph
                    .Nodes
                    .OrderBy(n => n.X)
                    .ThenBy(n => n.Y)
                    .ToArray();


            foreach (var point in freePoints)
            {
                Console.WriteLine(point.ToTupleString());
            }
            
            // ── STAGE 5: path queries (raw + simplified) ────────────────────────────
            // Build complete roadmap once using A* search
            var pathFinder = mazeSolver.AdjacencyGraph.GetAStarPathFinder();

            // Now we can handle multiple optimal path queries
            // Hard-coded endpoints inside the 5-level maze (the commented variants
            // would use the lexicographic first/last free points instead).
            var startPoint = LinFloat64Vector2D.Create(-4, 1); // freePoints[0];
            var endPoint = LinFloat64Vector2D.Create(4, 2); // freePoints[^1];
            
            // Find path without simplification
            // (The trailing 'false' disables the polyline simplification - the 6th
            //  argument's default in the call below is evidently 'true'.)
            var (_, path1) = pathFinder.TryFindPath(
                startPoint,
                endPoint,
                obstacles,
                mazeSolverOptions.MinObstacleDistance / 2,
                1e-2, 
                false
            );

            // Find path with simplification
            // (Safety distance here is MinObstacleDistance / 2 = 0.05 - HALF the
            //  clearance later requested from the PH conversion in stage 7; see the
            //  reference document, Known Issues, for the implications.)
            var (pathFound, path) = pathFinder.TryFindPath(
                startPoint,
                endPoint,
                obstacles,
                mazeSolverOptions.MinObstacleDistance / 2,
                1e-2
            );

            if (!pathFound)
                Console.WriteLine("Path not found!");

            // ── STAGE 7: PH poly-curve conversion ────────────────────────────────────
            // (No random-search stage in this example - the simplified A* path is
            //  converted directly. Clearance = MinObstacleDistance = 0.1.)
            var polyCurve =
                PhBezierPolyCurve2D.FromPolyline(
                    path, 
                    c2Cache, 
                    obstacles, 
                    mazeSolverOptions.MinObstacleDistance, 
                    randGen
                );
            
            // ── STAGE 8: physical analysis (UAV layer) ──────────────────────────────
            // Compute and display physical properties of solution trajectory
            // Each 1 curve length unit = 1000 meters, with 20 m/s UAV speed
            polyCurve.SetPhysicalProperties(physicalLengthScale: 1000, physicalSpeed: 20);

            var rangeSummary =
                polyCurve.GetPhysicalQuantitiesSummary(timeResolution: 0.1, medianFilterSamples: 5);

            foreach (var (quantity, range) in rangeSummary)
                Console.WriteLine(value: $"{quantity}: {range}");

            //return;
            
            // ── STAGE 9: staged visualization & export ──────────────────────────────
            // Draw the maze and solution
            // 4096-px board reused for all six figures via the fluent
            // ClearBoard -> Draw... -> SavePngImage chain.
            using var drawingBoard =
                mazeSolver.CreateDrawingBoard(1024*4, Color.White);
            
            // Maze1: obstacles only.
            drawingBoard
                .ClearBoard(Color.White)
                .DrawLines(
                    obstacles,
                    new ImageSharpLineDrawingStyle(Color.Black, 9)
                ).SavePngImage(workingFolder.GetPngFilePath("Maze1"));
            
            // Maze2: obstacles + Voronoi cell centers + finite Voronoi edges + sites.
            drawingBoard
                .ClearBoard(Color.White)
                .DrawLines(
                    obstacles,
                    new ImageSharpLineDrawingStyle(Color.Black, 9)
                ).DrawPoints(
                    voronoiResults.CellCenters,
                    new ImageSharpPointMarkerDrawingStyle(Color.Black, Color.DarkRed, 3)
                    {
                        Shape = PointMarkerShape.Circle,
                        Size = 16
                    }
                ).DrawLines(
                    voronoiResults.CellFiniteEdges,
                    new ImageSharpLineDrawingStyle(Color.DarkSlateBlue, 3)
                ).DrawPoints(
                    mazeSolver.VoronoiSites,
                    new ImageSharpPointMarkerDrawingStyle(Color.Black, Color.Beige, 3)
                    {
                        Shape = PointMarkerShape.Circle,
                        Size = 36
                    }
                ).SavePngImage(workingFolder.GetPngFilePath("Maze2"));

            // Alternative Maze2 (disabled): adds the Delaunay edges (the dual graph of
            // the Voronoi diagram) and the infinite Voronoi rays clipped to length 1.
            //drawingBoard
            //    .ClearBoard(Color.White)
            //    .DrawLines(
            //        obstacles,
            //        new ImageSharpLineDrawingStyle(Color.Black, 9)
            //    ).DrawLines(
            //        voronoiResults.DelaunayEdges,
            //        new ImageSharpLineDrawingStyle(Color.Blue, 3)
            //    ).DrawPoints(
            //        voronoiResults.CellCenters,
            //        new ImageSharpPointMarkerDrawingStyle(Color.Black, Color.DarkRed, 3)
            //        {
            //            Shape = PointMarkerShape.Circle,
            //            Size = 23
            //        }
            //    ).DrawLines(
            //        voronoiResults.CellFiniteEdges,
            //        new ImageSharpLineDrawingStyle(Color.DarkOliveGreen, 3)
            //    ).DrawLines(
            //        voronoiResults.CellInfiniteRays.Select(r => r.ToLineSegment(-1)),
            //        new ImageSharpLineDrawingStyle(Color.DarkOrange, 7)
            //    ).DrawPoints(
            //        mazeSolver.VoronoiSites,
            //        new ImageSharpPointMarkerDrawingStyle(Color.Black, Color.Beige, 3)
            //        {
            //            Shape = PointMarkerShape.Circle,
            //            Size = 17
            //        }
            //    ).SavePngImage(workingFolder.GetPngFilePath("Maze2"));
            
            // Maze3: obstacles + the free-space (clearance-filtered, leaf-pruned)
            // Voronoi edge skeleton - the roadmap actually searched.
            drawingBoard
                .ClearBoard(Color.White)
                .DrawLines(
                    obstacles,
                    new ImageSharpLineDrawingStyle(Color.Black, 9)
                ).DrawLines(
                    mazeSolver.FreeEdges,
                    new ImageSharpLineDrawingStyle(Color.DarkSlateBlue, 13)
                ).SavePngImage(workingFolder.GetPngFilePath("Maze3"));
            
            // Maze4: roadmap + the UNSIMPLIFIED A* path (note how it hugs the roadmap).
            drawingBoard
                .ClearBoard(Color.White)
                .DrawLines(
                    obstacles,
                    new ImageSharpLineDrawingStyle(Color.Black, 9)
                ).DrawLines(
                    mazeSolver.FreeEdges,
                    new ImageSharpLineDrawingStyle(Color.Green, 7)
                ).DrawPolyLine(
                    path1,
                    new ImageSharpLineDrawingStyle(Color.DarkSlateBlue, 15)
                ).SavePngImage(workingFolder.GetPngFilePath("Maze4"));
            
            // Maze5: raw (green) vs simplified (blue) A* path - the effect of the
            // 1e-2-tolerance simplification pass.
            drawingBoard
                .ClearBoard(Color.White)
                .DrawLines(
                    obstacles,
                    new ImageSharpLineDrawingStyle(Color.Black, 9)
                ).DrawPolyLine(
                    path1,
                    new ImageSharpLineDrawingStyle(Color.Green, 7)
                ).DrawPolyLine(
                    path,
                    new ImageSharpLineDrawingStyle(Color.DarkSlateBlue, 15)
                ).SavePngImage(workingFolder.GetPngFilePath("Maze5"));
            
            // Maze6: simplified path (green) vs the final PH poly-curve trajectory
            // (blue) - the C2 smoothing achieved by the conversion stage.
            drawingBoard
                .ClearBoard(Color.White)
                .DrawLines(
                    obstacles,
                    new ImageSharpLineDrawingStyle(Color.Black, 9)
                ).DrawPolyLine(
                    path,
                    new ImageSharpLineDrawingStyle(Color.Green, 7)
                ).DrawPolyLine(
                    polyCurve.ToAdaptivePolyline(),
                    new ImageSharpLineDrawingStyle(Color.DarkSlateBlue, 15)
                ).SavePngImage(workingFolder.GetPngFilePath("Maze6"));

            // ── STAGE 9 (continued): physical time-series figures ───────────────────
            // The six OxyPlot figures (rendered via the SkiaSharp -> ImageSharp PNG
            // pipeline of the poly-curve class), saved directly with SaveAsPng.
            polyCurve.PlotPhysicalPositionVsTime().SaveAsPng(workingFolder.GetPngFilePath("Position"));
            polyCurve.PlotPhysicalVelocityVsTime().SaveAsPng(workingFolder.GetPngFilePath("Velocity"));
            polyCurve.PlotPhysicalAccelerationVsTime().SaveAsPng(workingFolder.GetPngFilePath("Acceleration"));
            polyCurve.PlotPhysicalLateralAccelerationVsTime().SaveAsPng(workingFolder.GetPngFilePath("Lateral Acceleration"));
            polyCurve.PlotPhysicalCurvatureVsTime().SaveAsPng(workingFolder.GetPngFilePath("Curvature"));
            polyCurve.PlotPhysicalBankAngleVsTime().SaveAsPng(workingFolder.GetPngFilePath("BankAngle"));
        }
    }
}