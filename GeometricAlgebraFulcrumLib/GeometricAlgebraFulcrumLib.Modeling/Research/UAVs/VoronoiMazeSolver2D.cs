// =============================================================================================
//  VoronoiMazeSolver2D.cs
// ---------------------------------------------------------------------------------------------
//  Stage-4 orchestrator of the UAV trajectory pipeline: converts a maze's wall segments
//  (a Float64LineSegment2DBvh) into a SEARCHABLE FREE-SPACE ROADMAP - the undirected
//  Euclidean adjacency graph consumed by the A* path finder of
//  UndirectedAStarPathFinderEuclidean2D.TryFindPath.
//
//  THE CONSTRUCTION PIPELINE (all four steps run EAGERLY in the constructor - the static
//  Solve factory is just construction; there is no separate "solving"):
//    Step 1  ConstructVoronoiSites: subdivide every wall segment into Voronoi sites
//            spaced ~MaxVoronoiSiteDistance apart (endpoints only for shorter walls);
//            shared wall vertices merge via the tolerance comparer.
//    Step 2  FreeEdges = VoronoiSites.ComposeObstacleAvoidingVoronoi(MazeSegments,
//            BoundingBox, Options) - EXTERNAL (the actual Voronoi machinery; consumes
//            MaxEdgeLength for edge subdivision and MinObstacleDistance for the
//            clearance filter). The Voronoi edges are loci locally maximally distant
//            from the walls - a medial-axis-like skeleton of the free space.
//    Step 3  AdjacencyGraph = ConstructAdjacencyGraph(FreeEdges, MinLeafEdgeLength):
//            the undirected Euclidean graph over the free-edge endpoints, then a
//            single-pass removal of leaf edges shorter than MinLeafEdgeLength
//            (dead-end stub pruning).
//    Step 4  FreeEdgeChains = AdjacencyGraph.GetEdgeChains() (the verified-correct
//            chain decomposition of the undirected graph reference).
//  A "finalized" variant of steps 3-4 (simplify chains -> rebuild edges -> rebuild
//  graph) is preserved commented-out in the constructor.
//
//  OPTIONS MAP (which of the five SolverOptions members is consumed where)
//  ---------------------------------------------------------------------
//   Tolerance ................. PointEqualityComparer - ONE comparer shared by wall-
//                               vertex dedup (MazePoints), Voronoi-site dedup, and the
//                               roadmap graph's node identity (consistent identity
//                               across the whole stage).
//   MaxVoronoiSiteDistance .... Step 1 (site spacing) - the only geometric use HERE.
//   MaxEdgeLength ............. Step 2 (external Voronoi composition).
//   MinObstacleDistance ....... Step 2 (external clearance filter) - the roadmap's
//                               BUILD-TIME clearance (the query-time clearance of
//                               TryFindPath is a separate knob - see the clearance
//                               consistency analysis in the Euclidean graphs
//                               reference §7).
//   MinLeafEdgeLength ......... Step 3 (leaf pruning) - also passed to the disabled
//                               simplification alternatives.
//
//  HEADLINE FINDINGS (full analyses in the reference document)
//  -----------------------------------------------------------
//   F1. LATENT CRASH VIA INHERITED GRAPH DEFECT: step 3's RemoveLeafEdges calls the
//       undirected graph's RemoveEdge -> RemoveEdgeAt, which throws
//       ArgumentOutOfRangeException when the first endpoint becomes isolated while
//       the second holds the highest node index (the stale-index defect of the
//       undirected graph reference §4.3). Because LeafEdges yields canonical
//       (min-index, max-index) pairs, the trigger is: the degree-1 endpoint has the
//       SMALLER index AND the other endpoint is the LAST node. Probabilistic over
//       many removals with swap-removal renumbering; when it fires, the exception
//       aborts the entire Solve construction. Fix: patch the graph's RemoveEdgeAt
//       (capture-before / re-locate-after) - which fixes this solver for free.
//   F2. FreeEdges (step 2 output, PRE-prune) vs AdjacencyGraph / FreeEdgeChains
//       (POST-prune) are INCONSISTENT: FreeEdges still contains the pruned short
//       leaf stubs, and the samples' console line pairs the post-prune chain count
//       with the pre-prune edge count. The disabled "finalized" pipeline would have
//       reconciled the three.
//   F3. Leaf pruning is SINGLE-PASS, NON-CASCADING (the graph's RemoveLeafEdges
//       semantics): a dead-end chain of k consecutive short edges loses only its
//       outermost tip per Solve - weaker pruning than the option name suggests.
//   F4. NO OPTIONS VALIDATION: MaxVoronoiSiteDistance <= 0 produces overflow/garbage
//       in the site count ((int)Math.Ceiling(+inf) etc.); cross-option sanity
//       (e.g. MinObstacleDistance vs maze corridor width) is unchecked.
//   F5. TOLERANCE-HASH CAVEAT: MazePoints and VoronoiSites dedup through HashSet
//       with the ToleranceComparer - correct only if the comparer's GetHashCode is
//       consistent with its Equals (bucketed); otherwise near-equal points can slip
//       through as duplicates (near-degenerate Voronoi cells).
//   F6. The bounding box carries a 5% margin (UpdateSizeByFactor(1.05)) - it serves
//       BOTH as the Voronoi ray-clipping domain (step 2) and the drawing view.
//
//  FILE ORGANIZATION (original order kept - it was already grouped)
//  ----------------------------------------------------------------
//   §1 SolverOptions (the options record)
//   §2 Static Solve factory
//   §3 Instance state and properties
//   §4 Constructor - the four-step pipeline (+ disabled alternatives)
//   §5 Drawing-board factories
//   §6 Step 1 - ConstructVoronoiSites
//   §7 Step 3 - ConstructAdjacencyGraph (graph build + leaf pruning)
// =============================================================================================

using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Bounding.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.DrawingBoard;
using GeometricAlgebraFulcrumLib.Modeling.Utilities.Structures;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Extensions;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using SixLabors.ImageSharp;

namespace GeometricAlgebraFulcrumLib.Modeling.Research.UAVs;

/// <summary>
/// Stage-4 orchestrator of the UAV pipeline: maze walls -> Voronoi sites ->
/// obstacle-avoiding free-space Voronoi edges -> pruned undirected Euclidean roadmap
/// graph -> edge chains. All work runs eagerly in the constructor (the static
/// <see cref="Solve"/> factory is construction). See the file banner for the options
/// map and findings F1-F6.
/// </summary>
public class VoronoiMazeSolver2D
{
    // =========================================================================================
    // §1. SOLVEROPTIONS - the options record
    //
    //  Five knobs; two are consumed in this file (MaxVoronoiSiteDistance: site spacing;
    //  MinLeafEdgeLength: leaf pruning), two flow to the external Voronoi composition
    //  (MaxEdgeLength, MinObstacleDistance), and Tolerance builds the shared point
    //  comparer. NO validation is performed anywhere (F4).
    // =========================================================================================

    /// <summary>
    /// The solver's configuration record (init-only, defaults: Tolerance =
    /// Float64Utils.DefaultTolerance; the four geometric knobs default to 0 and MUST
    /// be set by the caller - see the file banner's options map).
    /// </summary>
    public sealed record SolverOptions
    {
        /// <summary>Point-comparison tolerance - builds the single
        /// <see cref="LinFloat64Vector2D.ToleranceComparer"/> used for wall-vertex
        /// dedup, Voronoi-site dedup, and roadmap node identity.</summary>
        public double Tolerance { get; init; } = Float64Utils.DefaultTolerance;

        /// <summary>Target spacing of Voronoi sites along each wall segment (step 1);
        /// the maze units convention of the samples is km (values 1 and 0.5).</summary>
        public double MaxVoronoiSiteDistance { get; init; }

        /// <summary>Maximum free-edge length - consumed by the EXTERNAL
        /// obstacle-avoiding Voronoi composition (edge subdivision); the samples pass
        /// 100 (effectively unsubdivided).</summary>
        public double MaxEdgeLength { get; init; }
        
        /// <summary>The roadmap's BUILD-TIME obstacle clearance - consumed by the
        /// EXTERNAL composition (edge filtering); the samples pass 0.15 / 0.1. Query
        /// time clearances are a separate knob (TryFindPath).</summary>
        public double MinObstacleDistance { get; init; }

        /// <summary>Leaf edges (dead-end stubs) shorter than this are pruned in step 3
        /// - single-pass, non-cascading (F3); the samples pass 0.5 / 0.01.</summary>
        public double MinLeafEdgeLength { get; init; }
    }


    // =========================================================================================
    // §2. STATIC SOLVE FACTORY
    //
    //  Despite the name, "Solving" IS the construction: the factory builds the solver
    //  (running all four pipeline steps eagerly) and returns it. The parameterless-
    //  options form used by the full UAV example.
    // =========================================================================================

    /// <summary>
    /// Constructs the solver (running the full four-step pipeline) from inline
    /// options - the entry point used by the full UAV example
    /// (site spacing 1, max edge 100, clearance 0.15, leaf prune 0.5).
    /// </summary>
    public static VoronoiMazeSolver2D Solve(Float64LineSegment2DBvh mazeSegments, double maxVoronoiSiteDistance, double maxEdgeLength, double minObstacleDistance, double minLeafEdgeLength)
    {
        var solver = new VoronoiMazeSolver2D(
            mazeSegments, 
            new SolverOptions
            {
                MaxVoronoiSiteDistance = maxVoronoiSiteDistance,
                MaxEdgeLength = maxEdgeLength,
                MinObstacleDistance = minObstacleDistance,
                MinLeafEdgeLength = minLeafEdgeLength
            }
        );

        return solver;
    }


    // =========================================================================================
    // §3. INSTANCE STATE AND PROPERTIES
    //
    //  Configuration and step-2 output are set once in the constructor; the four
    //  pipeline outputs (VoronoiSites, FreeEdges, AdjacencyGraph, FreeEdgeChains)
    //  have private setters - effectively read-only after construction. NOTE: the
    //  AdjacencyGraph object itself is MUTABLE (public Add/Remove on the graph) -
    //  callers mutating it desynchronize FreeEdgeChains/FreeEdges (F2's
    //  inconsistency would deepen).
    // =========================================================================================

    /// <summary>The shared tolerance comparer (from Options.Tolerance) - one identity
    /// convention across vertex dedup, site dedup, and graph nodes.</summary>
    public LinFloat64Vector2D.ToleranceComparer PointEqualityComparer { get; }

    /// <summary>The solver configuration.</summary>
    public SolverOptions Options { get; }

    /// <summary>The maze walls (the constructor input, referenced as-is).</summary>
    public Float64LineSegment2DBvh MazeSegments { get; }

    /// <summary>
    /// The UNIQUE wall vertices (both endpoints of every wall segment, deduplicated
    /// through the tolerance comparer; hash-set order - unordered). Diagnostic
    /// property: consumed only by the samples' commented-out point-drawing block.
    /// </summary>
    public IReadOnlyList<LinFloat64Vector2D> MazePoints { get; }

    /// <summary>
    /// The maze's bounding box EXPANDED by a 5% size factor - the domain for the
    /// external Voronoi composition (clipping infinite rays/edges) and the world
    /// extent of the drawing boards.
    /// </summary>
    public Float64BoundingBox2D BoundingBox { get; }

    /// <summary>
    /// The Voronoi sites (step 1): wall segments subdivided at ~MaxVoronoiSiteDistance
    /// spacing, deduplicated (shared wall vertices merge). Hash-set order -
    /// unordered; the Voronoi diagram itself is order-independent.
    /// </summary>
    public IReadOnlyCollection<LinFloat64Vector2D> VoronoiSites { get; private set; }
    
    /// <summary>
    /// The free-space Voronoi edges (step 2 output, PRE-leaf-pruning - see F2: the
    /// AdjacencyGraph is built from these but then pruned, so short leaf stubs may be
    /// present here yet absent from the graph).
    /// </summary>
    public IReadOnlyList<Float64LineSegment2D> FreeEdges { get; private set; }
    
    /// <summary>
    /// The roadmap's edge chains (step 4): the graph's maximal chain decomposition -
    /// junction-to-junction / leaf-to-junction node sequences (pure cycles appear as
    /// open chains with an implicit closing edge). POST-prune (from the graph).
    /// </summary>
    public IReadOnlyList<IReadOnlyList<LinFloat64Vector2D>> FreeEdgeChains { get; private set; }

    /// <summary>
    /// THE ROADMAP (step 3): the undirected Euclidean adjacency graph over the
    /// free-edge endpoints (tolerance-based node identity), after single-pass leaf
    /// pruning. The object consumed by the path finder
    /// (GetAStarPathFinder -> TryFindPath) and by GetNearestNodePair.
    /// </summary>
    public UndirectedAdjacencyGraphEuclidean2D AdjacencyGraph { get; private set; }


    // =========================================================================================
    // §4. CONSTRUCTOR - THE FOUR-STEP PIPELINE (eager; the heavy stage of Solve)
    // =========================================================================================

    /// <summary>
    /// Runs the full pipeline: comparer + wall-vertex dedup + 5%-expanded bounding
    /// box, then sites (step 1), obstacle-avoiding Voronoi free edges (step 2, the
    /// external heavy computation - the stage the samples' DateTime timing
    /// brackets), the pruned roadmap graph (step 3), and the edge chains (step 4).
    /// </summary>
    /// <remarks>Subject to F1 (the RemoveLeafEdges latent crash of step 3, which
    /// aborts construction when it fires) and F4 (no options validation).</remarks>
    public VoronoiMazeSolver2D(Float64LineSegment2DBvh mazeSegments, SolverOptions options)
    {
        Options = options;

        // The single shared identity convention of the whole stage.
        PointEqualityComparer = 
            new LinFloat64Vector2D.ToleranceComparer(options.Tolerance);

        MazeSegments = mazeSegments;
            
        // Unique wall vertices: both endpoints of every wall segment, deduplicated
        // via the comparer's HashSet (F5: the tolerance-hash caveat).
        MazePoints = mazeSegments.SelectMany(
            s => s.GetItems()
        ).ToHashSet(PointEqualityComparer).ToArray();

        // The 5%-expanded maze bounding box (F6): the Voronoi domain and the drawing
        // view.
        BoundingBox = Float64BoundingBoxComposer2D
            .Containing(mazeSegments)
            .UpdateSizeByFactor(1.05)
            .GetBoundingBox();
            
        // Step 1: Construct Voronoi sites from maze segments
        VoronoiSites = ConstructVoronoiSites();

        // Step 2: Build free path edges of obstacle-avoiding Voronoi
        // (EXTERNAL: the actual Voronoi computation over the sites, clipped to
        //  BoundingBox, filtered by MinObstacleDistance and subdivided to
        //  MaxEdgeLength. This is the stage the samples time.)
        FreeEdges =
            VoronoiSites.ComposeObstacleAvoidingVoronoi(MazeSegments, BoundingBox, Options);

        // Step 3: Build undirected simple adjacency graph from free edges
        // (graph construction + single-pass short-leaf pruning - F1/F3.)
        AdjacencyGraph = 
            ConstructAdjacencyGraph(FreeEdges, options.MinLeafEdgeLength);

        // Step 4: Create and simplify polylines of connected path edges
        // (The chain decomposition of the POST-prune graph - F2: consistent with the
        //  graph, NOT with the pre-prune FreeEdges.)
        FreeEdgeChains = AdjacencyGraph.GetEdgeChains();

        ////FreeEdgeChains =
        ////    adjGraph
        ////        .GetEdgeChains()
        ////        .Select(c =>
        ////            c.SimplifyPolyline(mazeSegments, Options.MinObstacleDistance)
        ////        ).ToList();

        ////FreeEdgeChains =
        ////    adjGraph
        ////        .GetEdgeChains()
        ////        .Select(c =>
        ////            c.SimplifyZigzagPolyline(mazeSegments, 0, Options.MinObstacleDistance)
        ////        ).ToList();

        //// Create finalized free edges from simplified polyline paths
        //FreeEdges = FreeEdgeChains.SelectMany(
        //    c => c.ToLineSegments(false)
        //).ToArray();

        //// Re-create adjacency graph on finalized free edges
        //AdjacencyGraph = ConstructAdjacencyGraph(FreeEdges, 0);
    }


    // =========================================================================================
    // §5. DRAWING-BOARD FACTORIES
    //
    //  World-to-screen maps fitting the (5%-expanded) bounding box to the given
    //  screen width. The 2-argument overload uses screen margin 0; the 3-argument
    //  variant adds an explicit margin. The samples use the 2-argument form
    //  (3200 px / 4096 px boards).
    // =========================================================================================

    /// <summary>
    /// Creates a drawing board fitting <see cref="BoundingBox"/> to the given screen
    /// width with ZERO screen margin.
    /// </summary>
    public ImageSharpDrawingBoard CreateDrawingBoard(int width, Color backgroundColor)
    {
        return ImageSharpDrawingBoard.Create(
            WorldToScreenMap2D.FromScreenWidth(
                BoundingBox, 
                width, 
                0
            ),
            backgroundColor
        );
    }
    
    /// <summary>
    /// Creates a drawing board fitting <see cref="BoundingBox"/> to the given screen
    /// width with an explicit screen margin (pixels).
    /// </summary>
    public ImageSharpDrawingBoard CreateDrawingBoard(int width, int screenMargin, Color backgroundColor)
    {
        return ImageSharpDrawingBoard.Create(
            WorldToScreenMap2D.FromScreenWidth(
                BoundingBox, 
                width, 
                screenMargin
            ),
            backgroundColor
        );
    }

    // =========================================================================================
    // §6. STEP 1 - CONSTRUCTVORONOISITES
    //
    //  SITE SPACING MATHEMATICS (verified): for a wall segment of length L and site
    //  distance d = MaxVoronoiSiteDistance:
    //    * L <= d          -> the two ENDPOINTS only (spacing L <= d);
    //    * L >  d          -> n = 1 + ceil(L/d) evenly spaced points (t = k/(n-1)),
    //                          spacing L/ceil(L/d) in (d/2, d]
    //                          (ceil(x) < x+1 => spacing > L/(L/d+1) >= d/2 for L >= d).
    //  Endpoints are ALWAYS included, so wall-junction vertices are represented as
    //  sites from every incident segment - and the tolerance comparer's HashSet
    //  dedup merges them (adjacent walls share their junction sites). F4: d <= 0
    //  yields overflow/garbage counts ((int)Math.Ceiling(+inf), negative n).
    // =========================================================================================

    /// <summary>
    /// Define the sites (centers) of Voronoi cells (regions).
    /// Each line segment is divided into one or more sites. The
    /// distance between two sites on a single line segment is made
    /// close to maxSegmentLength
    /// </summary>
    /// <remarks>[Original summary preserved verbatim - "maxSegmentLength" refers to
    /// Options.MaxVoronoiSiteDistance. See the section banner for the verified
    /// spacing bound and the dedup/edge-case notes.]</remarks>
    private HashSet<LinFloat64Vector2D> ConstructVoronoiSites()
    {
        // Comparer-based set: shared/near-coincident sites from adjacent walls merge
        // (F5: contingent on the comparer's hash consistency).
        var voronoiSites = new HashSet<LinFloat64Vector2D>(
            PointEqualityComparer
        );

        foreach (var (p1, p2) in MazeSegments)
        {
            var length = p2.GetDistanceToPoint(p1);

            // Short wall: endpoints only (both added; a degenerate zero-length wall
            // adds the same point twice - merged by the set).
            if (length <= Options.MaxVoronoiSiteDistance)
            {
                voronoiSites.Add(p1);
                voronoiSites.Add(p2);
                continue;
            }

            // Long wall: n = 1 + ceil(L/d) evenly spaced points over t in [0, 1]
            // inclusive - spacing L/(n-1) = L/ceil(L/d) in (d/2, d].
            var n = 1 + (int)Math.Ceiling(length / Options.MaxVoronoiSiteDistance);

            voronoiSites.AddRange(
                0d.GetLinearRange(1d, n).Lerp(p1, p2)
            );
        }

        return voronoiSites;
    }

    // =========================================================================================
    // §7. STEP 3 - CONSTRUCTADJACENCYGRAPH (graph build + leaf pruning)
    //
    //  (a) Graph construction: the segment-list overload of the Euclidean graph's
    //      factory (segments cast to IPair - endpoints become edges; node identity is
    //      the SHARED tolerance comparer, so near-equal Voronoi edge endpoints merge
    //      into single junction nodes).
    //  (b) Leaf pruning (minLeafEdgeLength > 0): RemoveLeafEdges removes leaf edges
    //      (at least one endpoint of degree 1) whose length is STRICTLY LESS than the
    //      threshold, from a single pre-computed snapshot - NO CASCADE (F3): after
    //      removing a dead-end tip, the newly exposed leaf edge survives this pass;
    //      dead-end chains of k short edges lose only their outermost edge.
    //  (c) F1: each removal goes through RemoveEdge -> RemoveEdgeAt, which carries
    //      the undirected graph's stale-index defect: when the smaller-index endpoint
    //      of a removed leaf edge is the one that becomes isolated AND the other
    //      endpoint currently holds the highest node index, RemoveNodeAt's swap-
    //      removal renumbers the space and the subsequent check indexes out of
    //      range -> ArgumentOutOfRangeException, aborting the whole construction.
    //      Fix the graph's RemoveEdgeAt (undirected reference §4.3) and this solver
    //      is fixed with it.
    // =========================================================================================

    /// <summary>
    /// Build an undirected adjacency graph from the free path edges of obstacle-avoiding Voronoi roadmap
    /// </summary>
    /// <param name="freeEdges"></param>
    /// <param name="minLeafEdgeLength"></param>
    /// <returns></returns>
    /// <remarks>[See the section banner for the construction, the single-pass pruning
    /// semantics (F3), and the inherited RemoveEdgeAt crash path (F1).]</remarks>
    private UndirectedAdjacencyGraphEuclidean2D ConstructAdjacencyGraph(IReadOnlyList<Float64LineSegment2D> freeEdges, double minLeafEdgeLength)
    {
        // (a) The roadmap graph over the free-edge endpoints (shared comparer).
        var adjGraph = 
            UndirectedAdjacencyGraphEuclidean2D.Create(
                PointEqualityComparer,
                freeEdges
            );

        // (b) Single-pass dead-end stub pruning (F3 - no cascade; strictly-shorter
        //     filter; F1 - the defective removal path).
        if (minLeafEdgeLength > 0)
            adjGraph.RemoveLeafEdges(
                (p1, p2) => 
                    p1.GetDistanceToPoint(p2) < minLeafEdgeLength
            );

        return adjGraph;
    }



}