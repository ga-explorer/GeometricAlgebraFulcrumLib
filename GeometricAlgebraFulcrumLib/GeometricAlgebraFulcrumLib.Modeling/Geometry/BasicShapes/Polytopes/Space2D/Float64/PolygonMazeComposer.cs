// =============================================================================================
//  PolygonMazeComposer.cs
// ---------------------------------------------------------------------------------------------
//  Synthesis of synthetic 2D "maze" environments for the UAV trajectory-optimization
//  pipeline: L concentric, identically-oriented regular polygon walls with randomized
//  door openings, emitted as a bounding-volume hierarchy (BVH) of line segments.
//
//  LEVEL GEOMETRY (n = SideCount, R0 = baseOuterRadius, l = 0-based level index,
//  rho = the base polygon's circumradius under the library's convention)
//  ------------------------------------------------------------------
//  Level l is the base convex regular n-gon scaled by (l + 1) * R0 and rotated by
//  HALF the central angle pi/n - the SAME rotation for every level, so corresponding
//  sides of all levels are PARALLEL. With a_l = inradius, s_l = side length:
//      a_l = (l+1) R0 rho cos(pi/n),      s_l = 2 (l+1) R0 rho sin(pi/n),
//      corridor width between consecutive walls = a_{l+1} - a_l = a_0 =: levelOffset
//  (the perpendicular gap between the parallel corresponding sides). levelOffset is
//  thus BOTH the annular corridor width AND the door width (doorSize = levelOffset/1
//  - the /1 is a placeholder scaling knob). A convenient derived quantity: the number
//  of door slots per side of level l is
//      floor(s_l / doorSize) = floor( 2 (l+1) tan(pi/n) )     - R0 and rho cancel.
//
//  LEVEL ROLES
//  -----------
//   * Level 0 (innermost): all sides except ONE randomly chosen side - a full-side
//     entry opening (much wider than a door; the intentional entrance).
//   * Levels 1 .. L-2 (intermediate): walls with randomly placed doors of width
//     doorSize (the machinery of GenerateMaze).
//   * Level L-1 (outermost): ALL sides - a fully closed outer boundary, so the maze
//     is a closed system (start/goal queries must lie inside).
//
//  DOOR MECHANICS (intermediate levels; full analysis in the reference document)
//  --------------
//   * Each side is discretized into floor(s_l / doorSize) adjacent slots of parameter
//     width tDelta = doorSize / s_l, tiling the CENTERED span [tMin, tMax] of the side
//     (equal margins at both vertices; tMin >= 0, tMax <= 1).
//   * doorCount = min(candidates - 2, MaxDoorsPerLevel) doors are drawn uniformly at
//     random (distinct slots; the LAST candidate is excluded) - NOTE: despite the
//     inline comment the COUNT is deterministic; only the POSITIONS are random.
//   * Each OPENED door also emits a PERPENDICULAR BAFFLE ("doorpost"): a segment of
//     length levelOffset along the side normal from the door start. Since the
//     corridor width is exactly levelOffset, the baffle exactly spans the corridor
//     and meets the adjacent level's wall - partitioning the corridor at the door
//     and forcing in/out zig-zag navigation (the actual maze-forming mechanism).
//   * WALL-WALK CAVEAT (see the [ANALYSIS NOTE] at the Case-A branch and reference
//     §5): the first selected door on each side OTHER THAN side 0 resumes the walk
//     at the door START (t1 = t2) rather than its end and emits no baffle - so that
//     door produces NO opening (the wall passes straight through the position and
//     SimplifySegments merges the collinear split away). Only doors following
//     another door on the SAME side (Case B) - and all doors on side 0, where the
//     walk starts - actually open. Materialized openings per level:
//         d_0 + sum_{s >= 1} max(0, d_s - 1)      (d_s = selected doors on side s)
//     which is always >= doorCount - (SideCount - 1), positive for the parameters
//     used by the UAV samples - the maze remains connected there.
//
//  OUTPUT
//  ------
//  SimplifySegments merges collinear connected wall runs (removing, among others,
//  the Case-A split points), and the simplified segment list is wrapped in a
//  Float64LineSegment2DBvh - the obstacle representation consumed by
//  VoronoiMazeSolver2D and the PH-trajectory pipeline (UavTrajectoryOptimization).
//
//  FILE ORGANIZATION (original order kept - it was already grouped)
//  ----------------------------------------------------------------
//   §1  Static convenience factories (Generate x3: unseeded / seeded / explicit RNG)
//   §2  Configuration properties
//   §3  Constructor - level polygon synthesis
//   §4  Maze generation (GenerateMaze + the local SimplifySegments helper)
// =============================================================================================

using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.AffineMaps.Space2D;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Random;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Polytopes.Space2D.Float64;

/// <summary>
/// A composer to construct a 2D maze of concentric regular polygons
/// </summary>
/// <remarks>
/// ADDITIONAL NOTES:
/// <list type="bullet">
/// <item><b>Role.</b> Environment generator for the UAV trajectory pipeline: the
/// returned <c>Float64LineSegment2DBvh</c> is the obstacle set for
/// <c>VoronoiMazeSolver2D</c> (see the UavTrajectoryOptimization samples).</item>
/// <item><b>Reusability.</b> All configuration is immutable; <see cref="GenerateMaze"/>
/// reads only that configuration, so one composer can generate any number of mazes -
/// each call with a fresh RNG yields a new maze of the same geometric family.</item>
/// <item><b>Reproducibility.</b> Deterministic given a seeded RNG: the only
/// randomness is the level-0 skipped side, the door-position draws, and (via the
/// caller) nothing else. The parameterless-RNG static factory is NOT
/// reproducible.</item>
/// <item><b>Level ordering.</b> <see cref="LevelPolygons"/>[0] is the INNERMOST
/// level; the outermost (last) level is fully sealed, making the maze a closed
/// system.</item>
/// <item><b>Validation gaps.</b> <paramref name="baseOuterRadius"/> (constructor) and
/// <see cref="MaxDoorsPerLevel"/> are not validated - see the reference document,
/// Known Issues.</item>
/// </list>
/// </remarks>
public class PolygonMazeComposer
{
    // =========================================================================================
    // §1. STATIC CONVENIENCE FACTORIES
    //
    //  One-shot variants of the composer workflow (construct + generate in a single
    //  call), differing only in the randomness source. The composer itself is
    //  reusable; these exist for call-site brevity - the UavTrajectoryOptimization
    //  samples use the two-step form (composer + GenerateMaze) to keep the composer's
    //  properties accessible (e.g. SideCount / LevelCount for file naming).
    // =========================================================================================

    /// <summary>
    /// One-shot maze generation with a fresh unseeded RNG (NOT reproducible).
    /// Parameters as in the constructor.
    /// </summary>
    public static Float64LineSegment2DBvh Generate(double baseOuterRadius, int sideCount, int levelCount, int maxDoorsPerLevel)
    {
        var composer = new PolygonMazeComposer(
            baseOuterRadius, 
            sideCount, 
            levelCount, 
            maxDoorsPerLevel
        );

        return composer.GenerateMaze();
    }
    
    /// <summary>
    /// One-shot maze generation with a seeded RNG (reproducible: the same seed yields
    /// the same maze). Parameters as in the constructor.
    /// </summary>
    public static Float64LineSegment2DBvh Generate(double baseOuterRadius, int sideCount, int levelCount, int maxDoorsPerLevel, int randomSeed)
    {
        var composer = new PolygonMazeComposer(
            baseOuterRadius, 
            sideCount, 
            levelCount, 
            maxDoorsPerLevel
        );

        return composer.GenerateMaze(new Random(randomSeed));
    }

    /// <summary>
    /// One-shot maze generation with an explicit RNG (full caller control over
    /// reproducibility and RNG sharing). Parameters as in the constructor.
    /// </summary>
    public static Float64LineSegment2DBvh Generate(double baseOuterRadius, int sideCount, int levelCount, int maxDoorsPerLevel, Random randomGenerator)
    {
        var composer = new PolygonMazeComposer(
            baseOuterRadius, 
            sideCount, 
            levelCount, 
            maxDoorsPerLevel
        );

        return composer.GenerateMaze(randomGenerator);
    }

    // =========================================================================================
    // §2. CONFIGURATION PROPERTIES (immutable after construction)
    // =========================================================================================

    /// <summary>
    /// Number od polygon sides
    /// </summary>
    /// <remarks>[Original summary preserved verbatim - "od" is a typo for "of".]
    /// The side count n of every level polygon; central angle 2*pi/n, inradius factor
    /// cos(pi/n), side-length factor 2 sin(pi/n). NOTE: n >= 13 leaves level 1 with
    /// zero door slots (slots per side = floor(2(l+1) tan(pi/n)) = 0 for l = 1) - see
    /// the reference document, Known Issues.</remarks>
    public int SideCount { get; }

    /// <summary>
    /// Number of maze levels (= number of polygons)
    /// </summary>
    /// <remarks>Validated >= 3: level 0 (entry side), at least one intermediate
    /// (doored) level, and the sealed outermost level.</remarks>
    public int LevelCount { get; }

    /// <summary>
    /// Max number of openings per level
    /// </summary>
    /// <remarks>Upper bound on the SELECTED doors per intermediate level; the actual
    /// selected count is min(candidateSlots - 2, this) - deterministic, despite the
    /// "random" phrasing used at the selection site. NOT validated (see the reference
    /// document for the &lt;= 0 edge case).</remarks>
    public int MaxDoorsPerLevel { get; }

    /// <summary>
    /// Identifier string "PolygonMaze_{SideCount}x{LevelCount}" - a stable name for
    /// labeling/persistence (the UAV samples construct their own file names from the
    /// same properties instead).
    /// </summary>
    public string MazeName 
        => $"PolygonMaze_{SideCount}x{LevelCount}";

    /// <summary>
    /// The geometric information of the maze polygons
    /// </summary>
    /// <remarks>Level polygons ordered INNERMOST (index 0) to outermost. The polygon
    /// objects are exposed as-is (their Transform is settable) - treat them as
    /// read-only. The commented-out drawing block in the UavTrajectoryOptimization
    /// sample consumes this list.</remarks>
    public IReadOnlyList<Float64RegularPolygon2D> LevelPolygons { get; }


    // =========================================================================================
    // §3. CONSTRUCTOR - LEVEL POLYGON SYNTHESIS
    //
    //  Level l = the base convex regular n-gon, scaled by (l+1)*R0 and rotated by
    //  half the central angle. The HALF-ANGLE rotation turns "first vertex at angle
    //  0" into "first side midpoint at angle 0" - and, being identical for all
    //  levels, makes corresponding sides of all levels parallel. That parallelism is
    //  the geometric precondition for both the constant corridor width
    //  (a_{l+1} - a_l = a_0 = levelOffset, used as the door size) and the
    //  corridor-spanning door baffles of GenerateMaze.
    // =========================================================================================

    /// <summary>
    /// Constructs the composer and synthesizes the level polygons (innermost first,
    /// circumradii (l+1)*<paramref name="baseOuterRadius"/>, common half-central-angle
    /// orientation - see the section banner).
    /// </summary>
    /// <param name="baseOuterRadius">Radial step between consecutive levels (level l
    /// has circumradius (l+1)*baseOuterRadius). NOT validated - non-positive values
    /// produce degenerate coincident polygons.</param>
    /// <param name="sideCount">Sides per polygon; must be >= 3.</param>
    /// <param name="levelCount">Number of nested levels; must be >= 3 (innermost,
    /// at least one intermediate, outermost).</param>
    /// <param name="maxDoorsPerLevel">Upper bound on selected doors per intermediate
    /// level. NOT validated.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown for sideCount &lt; 3 or
    /// levelCount &lt; 3 (parameter name only, no message).</exception>
    public PolygonMazeComposer(double baseOuterRadius, int sideCount, int levelCount, int maxDoorsPerLevel)
    {
        if (sideCount < 3)
            throw new ArgumentOutOfRangeException(nameof(sideCount));

        if (levelCount < 3)
            throw new ArgumentOutOfRangeException(nameof(levelCount));

        SideCount = sideCount;
        LevelCount = levelCount;
        MaxDoorsPerLevel = maxDoorsPerLevel;

        // Level polygon synthesis: common orientation, linearly growing scale.
        // (GetRange: the integer range extension producing lvlIdx = 0..L-1.)
        LevelPolygons = 
            levelCount.GetRange(lvlIdx =>
                {
                    // Base unit-scale convex regular polygon (first vertex at
                    // angle 0), then scale + rotate via a similarity transform.
                    var p = 
                        Float64RegularPolygon2D.Convex(sideCount);

                    // 2-argument Create(scale, rotation): translation defaults to
                    // zero - all levels share the center at the origin. Scale
                    // (lvlIdx + 1) * R0 gives circumradii R0, 2 R0, ..., L R0;
                    // rotation = CentralAngle/2 = pi/n (same for every level).
                    p.Transform = Float64SimilarityAffineMap2D.Create(
                        (lvlIdx + 1) * baseOuterRadius, 
                        p.CentralAngle.HalfPolarAngle()
                    );

                    return p;
                }
            ).ToArray();
    }


    // =========================================================================================
    // §4. MAZE GENERATION
    //
    //  Single-pass construction:
    //   1. level 0: all sides except one random side (full-side entry opening);
    //   2. each intermediate level: enumerate door slots, draw door positions, walk
    //      the polygon boundary emitting wall pieces and door baffles;
    //   3. level L-1: fully closed outer boundary;
    //   4. merge collinear wall runs (SimplifySegments) and wrap in a BVH.
    //  The method reads only immutable configuration - the composer instance is
    //  untouched, so repeated calls (with fresh RNGs) yield fresh mazes.
    // =========================================================================================

    /// <summary>
    /// Generates the maze walls as a BVH of line segments: an innermost polygon with
    /// one full side removed, intermediate polygons with randomized doors and
    /// corridor-spanning baffles, and a fully closed outermost polygon - after
    /// collinear-run simplification. See the section banners and the reference
    /// document for the full algorithm and the Case-A door analysis.
    /// </summary>
    /// <param name="randomGenerator">RNG driving the level-0 side choice and the
    /// door-position draws (fresh unseeded Random when null - pass a seeded
    /// generator for reproducibility).</param>
    /// <returns>BVH over the simplified wall segments (the obstacle set).</returns>
    public Float64LineSegment2DBvh GenerateMaze(Random? randomGenerator = null)
    {
        randomGenerator ??= new Random();

        var mazeSegments = new List<Float64LineSegment2D>();

        // --- Corridor / door metrics, taken from the INNERMOST level ---
        // levelOffset = innermost inradius = the perpendicular corridor width between
        // any two consecutive walls (see the file header for the derivation).
        // doorSize = corridor width; the /1 is a placeholder scaling factor (doors
        // exactly as wide as the corridor they open onto).
        var firstPolygon = LevelPolygons[0];
        var levelOffset = firstPolygon.InnerRadius;
        var doorSize = levelOffset / 1;

        // --- Level 0: all sides except one random side ---
        // Add all sides except one for first level
        // (A FULL side is removed - an entry opening far wider than a door; this is
        //  the intentional entrance of the maze. GetInt32(0, SideCount) yields a
        //  valid side index under the library's half-open convention.)
        var skipSideIndex = randomGenerator.GetInt32(0, SideCount);
        for (var i = 0; i < SideCount; i++)
            if (i != skipSideIndex)
                mazeSegments.Add(
                    new Float64LineSegment2D(
                        firstPolygon.GetVertexPoint(i),
                        firstPolygon.GetVertexPoint(i + 1)
                    )
                );

        // --- Intermediate levels: walled levels with doors ---
        // (Levels 1 .. LevelCount - 2; both bounds are exclusive of the special
        //  first/last levels.)
        for (var lvlIdx = 1; lvlIdx < LevelCount - 1; lvlIdx++)
        {
            // The polygon of this level
            var polygon = LevelPolygons[lvlIdx];

            // Door-width slots per side: floor keeps the slots within the side.
            // (= floor(2 (lvlIdx+1) tan(pi/n)) - independent of R0; zero for high
            //  side counts, see the reference document, Known Issues.)
            var maxDoorsPerSide = (int)Math.Floor(polygon.SideLength / doorSize);
                    
            // Slot parameter width (fraction of the side per door).
            var tDelta = doorSize / polygon.SideLength;

            // Centered slot span [tMin, tMax]: the slots tile the middle of the side
            // with equal margins at both vertices (tMin >= 0, tMax <= 1 since
            // maxDoorsPerSide * tDelta <= 1).
            var tMin = (1 - maxDoorsPerSide * tDelta) / 2;
            var tMax = tMin + tDelta * maxDoorsPerSide;

            // Slot START parameters: maxDoorsPerSide evenly spaced values from tMin
            // to tMax inclusive - spacing exactly tDelta, so adjacent slots share an
            // edge (two adjacent selected slots form a double-width door).
            var tList = 
                tMin.GetLinearRange(tMax, maxDoorsPerSide, true).ToArray();

            // List for allowed door positions for this level
            // All candidate slots as (side, t) pairs - SideCount x maxDoorsPerSide,
            // enumerated in canonical (side-ascending, t-ascending) order.
            var doorPosList = new List<(int, double)>(SideCount * tList.Length);

            for (var sideIdx = 0; sideIdx < SideCount; sideIdx++)
                doorPosList.AddRange(
                    tList.Select(t => (sideIdx, t))
                );
            
            // Randomly select number of doors for this level
            // [ANALYSIS NOTE] Misleading comment: the count is DETERMINISTIC -
            // min(candidates - 2, MaxDoorsPerLevel). The randomness is entirely in
            // the POSITION draw below. The -2 margin (together with the count - 1
            // selection bound below) guarantees at least two candidate slots remain
            // unselected, i.e. every level keeps some wall.
            var doorCount = Math.Min(doorPosList.Count - 2, MaxDoorsPerLevel);

            // Randomly select the door positions for this level
            // doorCount DISTINCT indices from [0, count - 1) - note the LAST
            // candidate is never selectable - mapped to positions and re-sorted into
            // canonical order (the wall walk below requires side- then
            // t-ascending input).
            doorPosList = 
                randomGenerator
                    .GetIndexSetOfSize(doorCount, doorPosList.Count - 1)
                    .Select(i => doorPosList[i])
                    .OrderBy(p => p.Item1)
                    .ThenBy(p => p.Item2)
                    .ToList();

            // Wall-walk state: (sideIndex1, t1) = start of the wall piece currently
            // being accumulated. Initialized at vertex 0 of the polygon.
            var sideIndex1 = 0;
            var t1 = 0d;
            
            foreach (var (sideIndex2, t2) in doorPosList)
            {
                if (sideIndex2 > sideIndex1)
                {
                    // CASE A: the door is on a LATER side than the walk's current
                    // position (the walk crosses at least one vertex to reach it) -
                    // in practice, the FIRST door on each side other than side 0.
                    // Emit: the remainder of side sideIndex1, the full intermediate
                    // sides, and the start of side sideIndex2 up to the door
                    // position.
                    mazeSegments.Add(
                        new Float64LineSegment2D(
                            polygon.GetSidePoint(sideIndex1, t1),
                            polygon.GetVertexPoint(sideIndex1 + 1)
                        )
                    );

                    for (var j = sideIndex1 + 1; j < sideIndex2; j++)
                        mazeSegments.Add(
                            new Float64LineSegment2D(
                                polygon.GetVertexPoint(j),
                                polygon.GetVertexPoint(j + 1)
                            )
                        );

                    mazeSegments.Add(
                        new Float64LineSegment2D(
                            polygon.GetVertexPoint(sideIndex2),
                            polygon.GetSidePoint(sideIndex2, t2)
                        )
                    );

                    // [ANALYSIS NOTE - see the reference document §5] The walk
                    // resumes AT THE DOOR START (t1 = t2), not at the door end
                    // (t2 + tDelta), and no baffle is emitted. Consequently the
                    // NEXT wall piece (the next door, or the closing block) starts
                    // at (sideIndex2, t2) and covers the door interval
                    // [t2, t2 + tDelta]: this door produces NO opening. Its only
                    // effect is a collinear split of the wall at the door position,
                    // which SimplifySegments merges away. Compare Case B below
                    // (resume at t2 + tDelta, plus a baffle). Doors on side 0 never
                    // pass through Case A (the walk starts there), so they open
                    // correctly; the intended fix for this branch is almost
                    // certainly  t1 = t2 + tDelta  (and, for symmetry with Case B,
                    // a baffle at the door start).
                    sideIndex1 = sideIndex2;
                    t1 = t2;

                    continue;
                }

                // CASE B: another door on the SAME side as the walk's current
                // position (post-sort, sideIndex2 == sideIndex1; the branch would
                // also absorb out-of-order input defensively). Wall from the current
                // position to the door start ...
                mazeSegments.Add(
                    new Float64LineSegment2D(
                        polygon.GetSidePoint(sideIndex1, t1),
                        polygon.GetSidePoint(sideIndex2, t2)
                    )
                );

                // ... then the door BAFFLE: a perpendicular segment of length
                // levelOffset (the exact corridor width) from the door start along
                // the side unit normal. Both neighboring corridors have width
                // levelOffset, so whichever normal orientation the library defines,
                // the baffle spans a corridor and meets the adjacent level's wall -
                // partitioning the corridor at the door and forcing zig-zag
                // navigation between corridors.
                var doorP1 = polygon.GetSidePoint(sideIndex2, t2);
                var doorP2 = doorP1 + levelOffset * polygon.GetSideUnitNormal(sideIndex2);

                mazeSegments.Add(
                    new Float64LineSegment2D(doorP1, doorP2)
                );

                //doorOpened = true;

                // The walk resumes at the DOOR END: the interval [t2, t2 + tDelta]
                // is the actual opening. (Two ADJACENT selected slots make the
                // inter-door wall zero-length here - harmless; the degenerate piece
                // is absorbed by the following baffle during simplification. See
                // the reference document §4.4.)
                sideIndex1 = sideIndex2;
                t1 = t2 + tDelta;
            }

            // Close the polygon level
            // Wall from the last resume point to the polygon start, wrapping through
            // vertex 0. NOTE: the wrap uses .Mod(SideCount) here while the loops
            // above rely on GetVertexPoint's own index wrapping - redundant but
            // harmless belt-and-braces.
            {
                mazeSegments.Add(
                    new Float64LineSegment2D(
                        polygon.GetSidePoint(sideIndex1, t1),
                        polygon.GetVertexPoint(sideIndex1 + 1)
                    )
                );

                for (var j = sideIndex1 + 1; j < SideCount; j++)
                    mazeSegments.Add(
                        new Float64LineSegment2D(
                            polygon.GetVertexPoint(j),
                            polygon.GetVertexPoint((j + 1).Mod(SideCount))
                        )
                    );
            }
        }
        
        // --- Last level: the fully closed outer boundary ---
        // Add all sides for last level
        // (All SideCount sides - the maze is a closed system; start/goal must lie
        //  inside. GetVertexPoint(i + 1) wraps for i = SideCount - 1.)
        var lastPolygon = LevelPolygons[^1];
        for (var i = 0; i < SideCount; i++)
            mazeSegments.Add(
                new Float64LineSegment2D(
                    lastPolygon.GetVertexPoint(i),
                    lastPolygon.GetVertexPoint(i + 1)
                )
            );

        // Simplify collinear wall runs, then wrap in the BVH consumed downstream.
        return new Float64LineSegment2DBvh(SimplifySegments(mazeSegments));

        // =====================================================================================
        // Local helper: sequential collinear-merge simplification of the wall list.
        //
        //  Sweeps the segments IN LIST ORDER, accumulating a run [p1, p2] while each
        //  next segment [q1, q2] is (a) CONNECTED to the run (q1 ~ p2, near-zero
        //  tolerance) and (b) COLLINEAR with it (the accumulated chord p1 -> q2 is
        //  nearly parallel to the new piece p2 -> q2, i.e. p1, p2, q2 share a line).
        //  Any violation flushes the run and restarts at the current segment; the
        //  final run is flushed after the loop.
        //
        //  Effects on the maze output: the collinear splits at Case-A door positions
        //  vanish (the wall continues straight through them); side runs emitted as
        //  several vertex-to-vertex pieces merge back into single segments; baffles
        //  never merge into walls (a baffle's end does not connect to the next wall
        //  piece, which resumes at t2 + tDelta). Only PHYSICALLY ADJACENT runs in
        //  emission order merge - this is a sequential sweep, not a global merge.
        //
        //  PRECONDITION: non-empty input (segmentList[0] is read unconditionally) -
        //  always satisfied here, since level 0 alone contributes SideCount - 1 >= 2
        //  segments.
        // =====================================================================================
        IReadOnlyList<Float64LineSegment2D> SimplifySegments(IReadOnlyList<Float64LineSegment2D> segmentList)
        {
            var result = new List<Float64LineSegment2D>(segmentList.Count);

            // Current accumulated run [p1, p2].
            var (p1, p2) = segmentList[0];

            for (var i = 1; i < segmentList.Count; i++)
            {
                var (q1, q2) = segmentList[i];

                // Merge condition: continuity (q1 ~ p2) AND collinearity
                // (p1 -> q2 parallel to p2 -> q2).
                if ((q1 - p2).IsNearZero() && (q2 - p1).IsNearParallelTo(q2 - p2))
                {
                    // Extend the run past q2.
                    p2 = q2;
                    continue;
                }

                // Flush the run; restart at the current segment.
                result.Add(
                    new Float64LineSegment2D(p1, p2)
                );

                p1 = q1;
                p2 = q2;
            }

            // Flush the final run.
            result.Add(
                new Float64LineSegment2D(p1, p2)
            );

            return result;
        }
    }


}