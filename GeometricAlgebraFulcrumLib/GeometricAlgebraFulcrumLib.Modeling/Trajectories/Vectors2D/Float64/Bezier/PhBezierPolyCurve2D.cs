// =============================================================================================
//  PhBezierPolyCurve2D.cs
// ---------------------------------------------------------------------------------------------
//  Multi-segment planar PH curves: a C2 chain of PhBezierCurve2D segments, arc-length
//  parameterized, with an attached constant-speed "physical" (UAV-style) motion layer.
//
//  1. GEOMETRIC CORE
//  -----------------
//  The chain stores N PH Bezier segments r_0 .. r_{N-1} (each parameterized on [0, 1];
//  see PhBezierCurve2D) together with
//      L_i = length of segment i,      c_i = L_0 + ... + L_{i-1}   (c_0 = 0).
//  The composite curve is parameterized by ARC LENGTH s on [0, TotalLength = c_N]:
//
//      R(s) = r_i( t_i(s) ),    c_i <= s < c_{i+1},
//             t_i(s) = LengthToTime_i( s - c_i )
//
//  where LengthToTime_i exactly inverts the segment's exact PH arc-length polynomial.
//  Because ds/dt = sigma_i(t) exactly for PH segments, |dR/ds| = 1 — the composite path
//  parameter IS the arc length. Consequently (see the evaluation overrides in §8):
//      R'(s)  = unit tangent vector T(s),
//      R''(s) = curvature vector    kappa(s) * N(s).
//
//  2. CONSTRUCTION (§2-§3)
//  -----------------------
//  FromPolyline builds a C2 chain from a polyline: a C2 corner blend (zero end
//  acceleration, hence zero end curvature) is created at every interior vertex, and the
//  blends are connected by C2 join segments from PhBezierCurve2D.TryCreateC2 (full
//  position/tangent/acceleration Hermite data at both ends). Junction residuals are
//  aggregated into PositionError / TangentError / AccelerationError.
//
//  3. PHYSICAL LAYER (§10-§21)
//  ---------------------------
//  A fixed scaling lambda = PhysicalLengthScale [meters per curve unit] and a constant
//  travel speed v = PhysicalSpeed [m/s] turn the geometry into a physical trajectory:
//      s_phys(t) = v * t                          (constant-speed time law),
//      s_curve   = s_phys / lambda,
//      position    [m]     = lambda * R(s_curve),
//      velocity    [m/s]   = v * T(s_curve),
//      acceleration[m/s^2] = (v^2 / lambda) * kappa_curve * N = v^2 * kappa_phys * N,
//      lateral accel. [m/s^2] = v^2 * |kappa_phys|,
//      turn radius  [m]     = 1 / |kappa_phys|,
//      bank angle   [rad]   = atan( v^2 * kappa_phys / g ),  g = 9.80665 (coordinated turn).
//  The layer also provides uniform sampling of every quantity (optionally
//  median-filtered) and (min, max, mean) range summaries.
//
//  4. VISUALIZATION AND ANALYSIS (§22-§30)
//  ----------------------------------------
//  Tessellation / point sampling, chain-level similarity transforms, obstacle
//  clearance query, an OxyPlot-based plotting suite (geometric quantities vs arc
//  length; physical quantities vs time / distance; multi-axis flight envelopes)
//  rendered via SkiaSharp PNG export and re-loaded as ImageSharp images, and a
//  flight-envelope table generator (bank angle, load factor, yaw rate, turn period
//  from a curvature grid).
//
//  FILE ORGANIZATION (the original member order is already grouped; section banners
//  were inserted and NOTHING was moved)
//  ------------------------------------------------------------------
//   §1  Static range helper (CreateRange)
//   §2  Static factories - FromPolyline, obstacle-aware corner blending (3 overloads)
//   §3  Static factory   - FromPolyline, plain corner blending
//   §4  Instance state and aggregate properties
//   §5  Constructor and statistics
//   §6  Path-mode conversion and validity
//   §7  Distance -> segment mapping (index / parameter / full data)
//   §8  Evaluation (position, unit tangent, curvature vector, curvature)
//   §9  Arc-length queries
//   §10 Physical scaling and sampling infrastructure
//   §11 Curve <-> physical time/distance conversions
//   §12 Physical position
//   §13 Physical velocity and speed
//   §14 Physical acceleration (vector)
//   §15 Physical lateral (centripetal) acceleration
//   §16 Physical curvature
//   §17 Physical turn radius
//   §18 Physical bank angle
//   §19 Combined physical geometry
//   §20 Nested types (PhysicalSignals, PhysicalQuantityRange)
//   §21  Physical quantity ranges and summary
//   §22  Physical signals access
//   §23  Obstacle clearance query
//   §24  Tessellation and point sampling
//   §25  Similarity transformations (chain level)
//   §26  Plot rendering infrastructure (OxyPlot -> ImageSharp)
//   §27  Geometric plots vs arc length (position / tangent / acceleration /
//        curvature / energy density / cumulative energy + bulk PNG export)
//   §28  Physical plots vs time and distance (kinematics, flight quantities,
//        multi-axis flight envelope + bulk PNG export)
//   §29  Flight envelope table (FlightEnvelopeRow, GenerateFlightEnvelopeTable)
//   §30  Enumeration (IReadOnlyList<PhBezierCurve2D> support)
// =============================================================================================

using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.AffineMaps.Space2D;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Signals.Filters;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Samplers;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using OxyPlot.SkiaSharp;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using System.Collections;
using SixLabors.ImageSharp.Formats;
using PngEncoder = SixLabors.ImageSharp.Formats.Png.PngEncoder;
// ReSharper disable InconsistentNaming

namespace GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier
{
    /// <summary>
    /// Represents a multi-segment PH curve (chain of PhBezierCurve2D).
    /// Fixed cumulative length handling, parameter mapping and robustness.
    /// </summary>
    /// <remarks>
    /// ADDITIONAL NOTES:
    /// <list type="bullet">
    /// <item><b>Parameterization.</b> The path parameter (the base-class "time") is the
    /// ARC LENGTH measured from the chain start: the time range is [0, TotalLength].
    /// As a consequence GetDerivative1Value returns the UNIT TANGENT and
    /// GetDerivative2Value returns the CURVATURE VECTOR (see §8).</item>
    /// <item><b>Segment access.</b> The class IS an IReadOnlyList of its segments
    /// (Count / indexer / enumeration — see §30).</item>
    /// <item><b>Aggregates.</b> TotalLength, Energy (total bending energy), MaxCurvature
    /// and the three junction-error sums are computed eagerly in the constructor.</item>
    /// <item><b>Physical layer.</b> A constant-speed, fixed-scale motion model
    /// (SetPhysicalProperties) exposes UAV-oriented quantities: position, velocity,
    /// acceleration, lateral acceleration, curvature, turn radius, bank angle, plus
    /// sampled signals and range summaries.</item>
    /// <item><b>Immutability caveat.</b> The geometric state is immutable, but
    /// PhysicalSpeed / PhysicalLengthScale are mutable via SetPhysicalProperties.</item>
    /// </list>
    /// </remarks>
    public sealed class PhBezierPolyCurve2D :
        Float64Path2D,
        IReadOnlyList<PhBezierCurve2D>
    {
        // =========================================================================================
        // §1. STATIC RANGE HELPER
        //
        //  Computes the path parameter range [0, totalLength] for a segment list. Called
        //  from the base-class constructor initializer, so it must be static and must
        //  perform its own null check. Segment lengths are taken from
        //  GetArcLength(1.0) (= S(1), INCLUDING the segment's S0 constant — the class
        //  implicitly assumes S0 = 0 per segment); non-finite or negative values are
        //  clamped to 0 defensively.
        // =========================================================================================

        /// <summary>
        /// Creates the parameter range [0, total length] of a segment chain, where the
        /// total length is the sum of the per-segment arc lengths (non-finite/negative
        /// lengths clamped to zero).
        /// </summary>
        /// <param name="curveList">The segment chain (must not be null).</param>
        private static Float64ScalarRange CreateRange(IReadOnlyList<PhBezierCurve2D> curveList)
        {
            if (curveList == null)
                throw new ArgumentNullException(nameof(curveList));

            // total length = sum of segment lengths
            var total = 0.0;
            foreach (var c in curveList)
            {
                var segLen = c.GetArcLength(1.0);
                if (!double.IsFinite(segLen) || segLen < 0.0) segLen = 0.0;
                total += segLen;
            }
            return Float64ScalarRange.Create(0.0, total);
        }

        // =========================================================================================
        // §2. STATIC FACTORIES — FROMPOLYLINE, OBSTACLE-AWARE CORNER BLENDING
        //
        //  Builds a C2 PH chain that follows a polyline while respecting an obstacle
        //  clearance. For each interior vertex B (with adjacent leg points A and C on the
        //  neighboring segments) the corner blend leg length is sized as
        //      distance = min( 4 * (distToObstacles(B) - obstacleClearance),
        //                       0.25 * min(len(legIn), len(legOut)) )
        //  i.e. up to four times the available clearance margin, capped at a quarter of
        //  the shorter adjacent leg (so the blend always fits inside its legs). A and C
        //  are then trimmed toward B to that distance and the C2 corner blend is obtained
        //  from the (memoizing) cache PhBezierCurveC2Cache2D.JoinLines. The resulting
        //  corner curves have ZERO end accelerations (hence zero end curvature), so the
        //  later C2 joins connect curvature-free ends and the whole chain has (near-)
        //  zero curvature at every junction.
        //
        //  NOTE: when the vertex lies inside the clearance envelope,
        //  4*(dist - clearance) < 0 and `distance` becomes NEGATIVE (no clamp to >= 0);
        //  the behavior then depends on GetPointAtDistance's semantics for negative
        //  distances (see the reference document, Known Issues).
        // =========================================================================================

        /// <summary>
        /// Obstacle-aware overload with a fresh unseeded random generator
        /// (delegates to the main overload).
        /// </summary>
        public static PhBezierPolyCurve2D FromPolyline(Float64Polyline2D polyline, PhBezierCurveC2Cache2D c2Cache, Float64LineSegment2DBvh obstacles, double obstacleClearance)
        {
            return FromPolyline(
                polyline, 
                c2Cache, 
                obstacles, 
                obstacleClearance, 
                new Random()
            );
        }
        
        /// <summary>
        /// Obstacle-aware overload with an explicit random seed (delegates to the main
        /// overload; seeding makes the Monte-Carlo construction reproducible).
        /// </summary>
        public static PhBezierPolyCurve2D FromPolyline(Float64Polyline2D polyline, PhBezierCurveC2Cache2D c2Cache, Float64LineSegment2DBvh obstacles, double obstacleClearance, int randomSeed)
        {
            return FromPolyline(
                polyline, 
                c2Cache, 
                obstacles, 
                obstacleClearance, 
                new Random(randomSeed)
            );
        }

        /// <summary>
        /// Main obstacle-aware factory: builds a C2 PH chain following the polyline,
        /// sizing each corner blend from the obstacle clearance (see the section banner).
        /// </summary>
        /// <param name="polyline">Input polyline (must have at least two segments).</param>
        /// <param name="c2Cache">Memoizing cache producing C2 corner blends for A-B-C corners.</param>
        /// <param name="obstacles">Bounding-volume hierarchy of line-segment obstacles.</param>
        /// <param name="obstacleClearance">Required clearance distance [same units as the geometry].</param>
        /// <param name="randGen">Random generator driving the Monte-Carlo Hermite solves.</param>
        /// <exception cref="ArgumentNullException">Thrown for a null polyline.</exception>
        /// <exception cref="ArgumentException">Thrown when the polyline has fewer than two segments.</exception>
        /// <exception cref="InvalidOperationException">Thrown when any join segment fails to
        /// be constructed (the TryCreateC2 Monte-Carlo itself already retries up to 100
        /// times internally before giving up).</exception>
        public static PhBezierPolyCurve2D FromPolyline(Float64Polyline2D polyline, PhBezierCurveC2Cache2D c2Cache, Float64LineSegment2DBvh obstacles, double obstacleClearance, Random randGen)
        {
            if (polyline == null) 
                throw new ArgumentNullException(nameof(polyline));
            
            var segCount = polyline.SegmentCount;
            if (segCount < 2) 
                throw new ArgumentException("polyline must have at least two segments", nameof(polyline));

            // --- Phase 1: one C2 corner blend per interior polyline vertex ---
            var cornerCurveList = new List<PhBezierCurve2D>(segCount - 1);

            for (var segmentIndex = 0; segmentIndex < segCount - 1; segmentIndex++)
            {
                // Adjacent polyline segments meeting at the vertex.
                var s1 = polyline.GetSegment(segmentIndex);
                var s2 = polyline.GetSegment(segmentIndex + 1);
                
                // Vertex ABC
                var pointA = s1.Point1;
                var pointB = s1.Point2; // s2.Point1;
                var pointC = s2.Point2;
                
                // Blend leg length: 4x the clearance margin, capped at a quarter of the
                // shorter adjacent leg.
                var distance = Math.Min(
                    4 * (obstacles.GetShortestDistanceToPoint(pointB) - obstacleClearance),
                    0.25 * Math.Min(s1.GetLength(), s2.GetLength())
                );

                // Trim A and C toward the vertex B to the blend leg length
                // (points at the given distance from B on the rays toward A / C).
                pointA = pointB.GetPointAtDistance(pointA, distance);
                pointC = pointB.GetPointAtDistance(pointC, distance);
                
                // C2 corner blend for the trimmed A-B-C corner (from the cache).
                var phCurve =
                    c2Cache.JoinLines(pointA, pointB, pointC);

                cornerCurveList.Add(phCurve);
            }

            // --- Phase 2: connect the corner blends with C2 join segments ---
            // Final chain layout (m = corner count = segCount - 1):
            //   [J_start][C_1][J_1][C_2] ... [C_m][J_end],  2m + 1 segments.
            var curveList = new List<PhBezierCurve2D>(cornerCurveList.Count * 2 + 2);

            var cornerCurve1 = cornerCurveList[0];

            // Initial join: polyline start (vertex tangent, ZERO acceleration — matching
            // a straight lead-in) -> first corner blend start (full C2 data).
            // Generator degree 3 => PH Bezier degree 3*3 + 1 = 10.
            {
                var (foundCurve, phCurve) =
                    PhBezierCurve2D.TryCreateC2(
                        randGen,
                        3,
                        polyline.GetVertexPoint(0),
                        cornerCurve1.GetPoint(0),
                        polyline.GetVertexTangentVector(0),
                        cornerCurve1.GetTangentVector(0),
                        LinFloat64Vector2D.Zero,
                        cornerCurve1.GetAccelerationVector(0)
                    );

                if (foundCurve)
                {
                    curveList.Add(phCurve);
                    curveList.Add(cornerCurve1);
                }
                else
                {
                    throw new InvalidOperationException("Failed to construct initial join segment");
                }
            }

            // Middle joins: corner_i end -> corner_{i+1} start, full C2 data from both
            // corners. Generator degree 4 => PH Bezier degree 3*4 + 1 = 13.
            for (var i = 1; i < cornerCurveList.Count; i++)
            {
                var cornerCurve2 = cornerCurveList[i];

                var (foundCurve, phCurve) =
                    PhBezierCurve2D.TryCreateC2(
                        randGen,
                        4,
                        cornerCurve1.GetPoint(1),
                        cornerCurve2.GetPoint(0),
                        cornerCurve1.GetTangentVector(1),
                        cornerCurve2.GetTangentVector(0),
                        cornerCurve1.GetAccelerationVector(1),
                        cornerCurve2.GetAccelerationVector(0)
                    );

                if (foundCurve)
                {
                    curveList.Add(phCurve);
                    curveList.Add(cornerCurve2);

                    cornerCurve1 = cornerCurve2;
                }
                else
                {
                    throw new InvalidOperationException("Failed to construct middle join segment");
                }
            }

            // Final join: last corner end -> polyline end (vertex tangent, ZERO
            // acceleration — matching a straight run-out). Generator degree 3.
            {
                var (foundCurve, phCurve) =
                    PhBezierCurve2D.TryCreateC2(
                        randGen,
                        3,
                        cornerCurve1.GetPoint(1),
                        polyline.GetVertexPoint(polyline.Count - 1),
                        cornerCurve1.GetTangentVector(1),
                        polyline.GetVertexTangentVector(polyline.Count - 1),
                        cornerCurve1.GetAccelerationVector(1),
                        LinFloat64Vector2D.Zero
                    );

                if (foundCurve)
                    curveList.Add(phCurve);
                else
                {
                    throw new InvalidOperationException("Failed to construct final join segment");
                }
            }

            return new PhBezierPolyCurve2D(curveList, false);
        }

        // =========================================================================================
        // §3. STATIC FACTORY — FROMPOLYLINE, PLAIN CORNER BLENDING
        //
        //  Same chain-assembly pipeline as §2, but without obstacles: each corner blend
        //  spans a FIXED quarter of each adjacent leg (start point at 75% of the incoming
        //  segment, end point at 25% of the outgoing segment) and is produced by
        //  PhBezierCurve2D.TryJoinLinesC2 with generator degree 5 (=> PH Bezier degree
        //  3*5 + 1 = 16). The vertex is the middle argument p2.
        // =========================================================================================

        /// <summary>
        /// Builds a C2 PH chain following the polyline using fixed-fraction corner blends
        /// (no obstacle awareness). Corner blends span the last quarter of each incoming
        /// segment and the first quarter of each outgoing segment; joins are identical to
        /// the obstacle-aware family (generator degrees 3 / 4 / 3).
        /// </summary>
        /// <param name="polyline">Input polyline (must have at least two segments).</param>
        /// <param name="randGen">Optional random generator (fresh unseeded one when null).</param>
        /// <exception cref="ArgumentNullException">Thrown for a null polyline.</exception>
        /// <exception cref="ArgumentException">Thrown when the polyline has fewer than two segments.</exception>
        /// <exception cref="InvalidOperationException">Thrown when any corner blend or join
        /// segment fails to be constructed.</exception>
        public static PhBezierPolyCurve2D FromPolyline(Float64Polyline2D polyline, Random? randGen = null)
        {
            if (polyline == null) 
                throw new ArgumentNullException(nameof(polyline));
            
            randGen ??= new Random();

            var segCount = polyline.SegmentCount;
            if (segCount < 2) 
                throw new ArgumentException("polyline must have at least two segments", nameof(polyline));

            // --- Phase 1: one C2 corner blend per interior vertex (fixed 25% trims) ---
            var cornerCurveList = new List<PhBezierCurve2D>(segCount - 1);

            for (var segmentIndex = 0; segmentIndex < segCount - 1; segmentIndex++)
            {
                var s1 = polyline.GetSegment(segmentIndex);
                var s2 = polyline.GetSegment(segmentIndex + 1);

                // Trim points: 75% along the incoming segment (25% before the vertex)
                // and 25% along the outgoing segment (25% after the vertex).
                var p1 = 0.75.Lerp(s1.Point1, s1.Point2);
                var p2 = s1.Point2;
                var p3 = 0.25.Lerp(s2.Point1, s2.Point2);

                // C2 corner blend at the vertex p2 (generator degree 5 => Bezier degree 16).
                var (foundCurve, phCurve) =
                    PhBezierCurve2D.TryJoinLinesC2(
                        randGen, 5, p1, p2, p3
                    );

                // The null check is defensive: TryJoinLinesC2 returns a (non-null) last
                // candidate on failure together with foundCurve = false.
                if (!foundCurve || phCurve == null)
                    throw new InvalidOperationException("Failed to construct corner PH curve");

                cornerCurveList.Add(phCurve);
            }

            // --- Phase 2: identical join assembly as the obstacle-aware family ---
            var curveList = new List<PhBezierCurve2D>(cornerCurveList.Count * 2 + 2);

            var cornerCurve1 = cornerCurveList[0];

            // Initial join (generator degree 3, zero start acceleration).
            {
                var (foundCurve, phCurve) =
                    PhBezierCurve2D.TryCreateC2(
                        randGen,
                        3,
                        polyline.GetVertexPoint(0),
                        cornerCurve1.GetPoint(0),
                        polyline.GetVertexTangentVector(0),
                        cornerCurve1.GetTangentVector(0),
                        LinFloat64Vector2D.Zero,
                        cornerCurve1.GetAccelerationVector(0)
                    );

                if (foundCurve)
                {
                    curveList.Add(phCurve);
                    curveList.Add(cornerCurve1);
                }
                else
                {
                    throw new InvalidOperationException("Failed to construct initial join segment");
                }
            }

            // Middle joins (generator degree 4, full C2 data from both corners).
            for (var i = 1; i < cornerCurveList.Count; i++)
            {
                var cornerCurve2 = cornerCurveList[i];

                var (foundCurve, phCurve) =
                    PhBezierCurve2D.TryCreateC2(
                        randGen,
                        4,
                        cornerCurve1.GetPoint(1),
                        cornerCurve2.GetPoint(0),
                        cornerCurve1.GetTangentVector(1),
                        cornerCurve2.GetTangentVector(0),
                        cornerCurve1.GetAccelerationVector(1),
                        cornerCurve2.GetAccelerationVector(0)
                    );

                if (foundCurve)
                {
                    curveList.Add(phCurve);
                    curveList.Add(cornerCurve2);

                    cornerCurve1 = cornerCurve2;
                }
                else
                {
                    throw new InvalidOperationException("Failed to construct middle join segment");
                }
            }

            // Final join (generator degree 3, zero end acceleration).
            {
                var (foundCurve, phCurve) =
                    PhBezierCurve2D.TryCreateC2(
                        randGen,
                        3,
                        cornerCurve1.GetPoint(1),
                        polyline.GetVertexPoint(polyline.Count - 1),
                        cornerCurve1.GetTangentVector(1),
                        polyline.GetVertexTangentVector(polyline.Count - 1),
                        cornerCurve1.GetAccelerationVector(1),
                        LinFloat64Vector2D.Zero
                    );

                if (foundCurve)
                    curveList.Add(phCurve);
                else
                {
                    throw new InvalidOperationException("Failed to construct final join segment");
                }
            }

            return new PhBezierPolyCurve2D(curveList, false);
        }

        // =========================================================================================
        // §4. INSTANCE STATE AND AGGREGATE PROPERTIES
        // =========================================================================================

        /// <summary>The segment chain (immutable after construction).</summary>
        private readonly IReadOnlyList<PhBezierCurve2D> _curveList;

        // segmentLengths[i] is length of segment i (0..N-1)
        /// <summary>Per-segment arc lengths L_i (non-finite/negative values clamped to 0
        /// at construction time).</summary>
        private readonly double[] _segmentLengthArray;

        // cumLengths length is N+1: cumLengths[0] = 0, cumLengths[i+1] = sum of lengths up to i
        /// <summary>Cumulative lengths c_0 = 0, c_{i+1} = L_0 + ... + L_i
        /// (prefix sums; c_N = TotalLength). The segment-lookup binary search of §7
        /// operates on this array.</summary>
        private readonly double[] _cumLengthArray;


        /// <summary>Total arc length of the chain (sum of the per-segment lengths);
        /// also the upper bound of the path parameter range.</summary>
        public double TotalLength { get; }

        /// <summary>Total bending energy of the chain: sum over segments of the segment's
        /// total bending energy (Euler-Bernoulli elastic energy, exact per PH segment).
        /// NOTE: a single NaN segment statistic propagates into this sum.</summary>
        public double Energy { get; }

        /// <summary>Maximum absolute curvature over all segments. NOTE: the per-segment
        /// query can return NaN (see PhBezierCurve2D.GetMaxCurvature) and
        /// Math.Max(x, NaN) = NaN, so one failing segment NaNs this aggregate.</summary>
        public double MaxCurvature { get; }

        /// <summary>SUM (not maximum) of the position gaps |r_i(1) - r_{i+1}(0)| over all
        /// junctions — an aggregate measure of how well the C2 joins actually close.
        /// Scales with the number of segments.</summary>
        public double PositionError { get; }

        /// <summary>SUM of the tangent-vector gaps over all junctions (vector distance,
        /// magnitudes included).</summary>
        public double TangentError { get; }

        /// <summary>SUM of the acceleration-vector gaps over all junctions.</summary>
        public double AccelerationError { get; }

        /// <summary>Constant physical travel speed [m/s] of the motion model
        /// (default 1 until <see cref="SetPhysicalProperties"/> is called).</summary>
        public double PhysicalSpeed { get; private set; } = 1;

        /// <summary>Physical length scale lambda [meters per curve unit] of the motion
        /// model (default 1 = identity until <see cref="SetPhysicalProperties"/> is
        /// called; the setter requires lambda >= 1).</summary>
        public double PhysicalLengthScale { get; private set; } = 1;

        /// <summary>Total physical length of the trajectory [m] = TotalLength * lambda.</summary>
        public double PhysicalTotalLength
            => TotalLength * PhysicalLengthScale;

        /// <summary>
        /// Total physical time to traverse the curve at constant physical speed (m/s),
        /// when curve-length units are scaled by PhysicalLengthScale (curveUnits -> meters).
        /// </summary>
        public double PhysicalTotalTime
            => (TotalLength * PhysicalLengthScale) / PhysicalSpeed;

        /// <summary>Number of PH segments in the chain (IReadOnlyList).</summary>
        public int Count
            => _curveList.Count;

        /// <summary>The i-th PH segment of the chain (IReadOnlyList indexer).</summary>
        /// <param name="index">Segment index in [0, Count).</param>
        public PhBezierCurve2D this[int index]
            => _curveList[index];

        // =========================================================================================
        // §5. CONSTRUCTOR AND STATISTICS
        //
        //  Pipeline:
        //   1. base(Float64ScalarRange [0, total], isPeriodic) — the total is computed
        //      TWICE (once here via CreateRange, once more below) by identical clamped
        //      sums; both must agree (they use the same formula).
        //   2. per-segment lengths L_i + cumulative prefix sums c_i;
        //   3. aggregates: TotalLength, Energy (sum), MaxCurvature (max);
        //   4. junction error sums (position / tangent / acceleration gaps).
        //  The per-segment statistics (GetMaxEnergy / GetMaxCurvature) each run a
        //  Bernstein root-finding inside the segment, so construction cost is
        //  O(N * root-finding).
        // =========================================================================================

        /// <summary>
        /// Constructs a poly-curve from a non-empty list of PH segments, computing the
        /// length bookkeeping arrays and the aggregate statistics (TotalLength, Energy,
        /// MaxCurvature, junction error sums).
        /// </summary>
        /// <param name="curveList">Segments in chain order (non-empty, non-null).</param>
        /// <param name="isPeriodic">Periodicity flag forwarded to the base path class
        /// (bookkeeping only — a C2 open chain assembled by the factories is not
        /// genuinely closed).</param>
        /// <exception cref="ArgumentNullException">Thrown for a null list (checked both
        /// in <see cref="CreateRange"/> — called first in the base initializer — and
        /// again here).</exception>
        /// <exception cref="ArgumentException">Thrown for an empty list.</exception>
        /// <remarks>
        /// SEGMENT LENGTH SEMANTICS: L_i = seg.GetArcLength(1.0) = S_i(1) INCLUDES the
        /// segment's arc-length constant S0. The class implicitly assumes S0 = 0 for
        /// every segment (true for all factory-produced segments; NOT true for segments
        /// obtained from PhBezierCurve2D.Subdivide, which carry S0 = s(t_split)).
        /// </remarks>
        public PhBezierPolyCurve2D(IReadOnlyList<PhBezierCurve2D> curveList, bool isPeriodic)
            : base(CreateRange(curveList), isPeriodic)
        {
            if (curveList == null) throw new ArgumentNullException(nameof(curveList));
            if (curveList.Count == 0) throw new ArgumentException("curveList must contain at least one segment", nameof(curveList));

            _curveList = curveList;
            var n = curveList.Count;

            _segmentLengthArray = new double[n];
            _cumLengthArray = new double[n + 1];
            _cumLengthArray[0] = 0.0;

            var length = 0.0;
            var energy = 0.0;
            var maxCurvature = 0.0;

            for (var i = 0; i < n; i++)
            {
                var seg = curveList[i];

                // Use GetArcLength(1) as length from 0 to 1 for segment (PhBezierCurve2D returns double)
                var segLength = seg.GetArcLength(1.0);

                // Defensive clamp: non-finite or negative lengths count as zero.
                if (!double.IsFinite(segLength) || segLength < 0.0) segLength = 0.0;

                _segmentLengthArray[i] = segLength;
                length += segLength;
                _cumLengthArray[i + 1] = length;

                // accumulate stats
                energy += seg.GetMaxEnergy();
                maxCurvature = Math.Max(maxCurvature, seg.GetMaxCurvature());
            }

            TotalLength = length;
            Energy = energy;
            MaxCurvature = maxCurvature;

            // compute join errors between consecutive curves
            // (SUMS of Euclidean vector distances at each junction, not maxima).
            var pointError = 0.0;
            var tangentError = 0.0;
            var accelerationError = 0.0;

            for (var i = 0; i < n - 1; i++)
            {
                var c1 = curveList[i];
                var c2 = curveList[i + 1];

                var pDist = c1.GetPoint(1).GetDistanceToPoint(c2.GetPoint(0));
                var tDist = c1.GetTangentVector(1).GetDistanceToPoint(c2.GetTangentVector(0));
                var aDist = c1.GetAccelerationVector(1).GetDistanceToPoint(c2.GetAccelerationVector(0));

                pointError += pDist;
                tangentError += tDist;
                accelerationError += aDist;
            }

            PositionError = pointError;
            TangentError = tangentError;
            AccelerationError = accelerationError;
        }

        // =========================================================================================
        // §6. PATH-MODE CONVERSION AND VALIDITY
        // =========================================================================================

        /// <summary>
        /// Returns this curve if it is already finite (non-periodic); otherwise returns a
        /// new PhBezierPolyCurve2D wrapping the same segments with periodicity disabled
        /// (all aggregate statistics are recomputed).
        /// </summary>
        public override Float64Path2D ToFinitePath() =>
            IsFinite ? this : new PhBezierPolyCurve2D(_curveList, false);

        /// <summary>
        /// Returns this curve if it is already periodic; otherwise returns a new
        /// PhBezierPolyCurve2D wrapping the same segments with periodicity enabled.
        /// </summary>
        public override Float64Path2D ToPeriodicPath() =>
            IsPeriodic ? this : new PhBezierPolyCurve2D(_curveList, true);

        /// <summary>
        /// Weak validity check: true iff the chain contains at least one segment
        /// (trivially true after construction, since the constructor rejects empty lists).
        /// </summary>
        public override bool IsValid()
        {
            return _curveList.Count > 0;
        }

        // =========================================================================================
        // §7. DISTANCE -> SEGMENT MAPPING
        //
        //  The core lookup of the arc-length parameterization: given a distance s in
        //  [0, TotalLength], find the owning segment i (c_i <= s < c_{i+1}) by BINARY
        //  SEARCH on the cumulative array (O(log N)), then convert the local distance
        //  s - c_i into the segment's own parameter via LengthToTime (the segment's
        //  safeguarded Newton inversion of its exact arc-length polynomial).
        // =========================================================================================

        /// <summary>
        /// Find segment index i such that cum[i] &lt;= distance &lt; cum[i+1]
        /// via binary search. Assumes distance is already in [0, Length].
        /// Returns last segment index (n-1) when distance == Length.
        /// </summary>
        /// <remarks>
        /// Edge behavior: fewer than 2 segments, NaN, or distance &lt;= 0 return 0;
        /// distance &gt;= TotalLength returns the last index. Interior distances are
        /// located by binary search over the cumulative-length array; zero-length
        /// segments are skipped implicitly (their empty intervals [c_i, c_i] contain no
        /// distance strictly less than c_{i+1}). The final clamp is a defensive fallback.
        /// </remarks>
        public int CurveDistanceToSegmentIndex(double distance)
        {
            if (_segmentLengthArray.Length < 2 || double.IsNaN(distance) || distance <= 0.0)
                return 0;

            if (distance >= TotalLength)
                return _segmentLengthArray.Length - 1;

            var nSegments = _segmentLengthArray.Length;
            
            // clamp distance to [0, Length]
            distance = distance.Clamp(0.0, TotalLength);

            var low = 0;
            var high = nSegments; // we search in cum array positions [0..nSegments]
            // We want i such that cum[i] <= distance < cum[i+1], with i in [0..nSegments-1]

            while (low <= high)
            {
                var mid = (low + high) >> 1;
                // mid corresponds to cum index; valid mid in [0..nSegments]
                if (mid == nSegments) // rightmost cum index (== Length)
                {
                    // if distance == Length -> last segment
                    if (distance >= _cumLengthArray[nSegments]) return nSegments - 1;
                    high = mid - 1;
                    continue;
                }

                var a = _cumLengthArray[mid];
                var b = _cumLengthArray[mid + 1];

                if (distance < a)
                {
                    high = mid - 1;
                }
                else if (distance >= b)
                {
                    low = mid + 1;
                }
                else
                {
                    return Math.Min(mid, nSegments - 1);
                }
            }

            // If loop fails, clamp result
            return Math.Max(0, Math.Min(_segmentLengthArray.Length - 1, low));
        }

        /// <summary>
        /// Clamp distance to [0, Length] and return segment + local segment parameter.
        /// </summary>
        /// <param name="distance"></param>
        /// <returns></returns>
        /// <remarks>
        /// The local parameter is obtained from the local distance via the segment's
        /// LengthToTime (exact inversion of the segment's arc-length polynomial), then
        /// clamped into the segment's time range. Edge cases: NaN or distance &lt;= 0
        /// return the FIRST segment at its MinTime; distance &gt;= TotalLength returns
        /// the LAST segment at its MaxTime.
        /// </remarks>
        public (PhBezierCurve2D segment, double localParameter) CurveDistanceToSegmentParameter(double distance)
        {
            if (_segmentLengthArray.Length == 0)
                throw new InvalidOperationException("Empty curve");

            if (double.IsNaN(distance) || distance <= 0.0)
            {
                var segment = _curveList[0];
                return (segment, segment.MinTime);
            }

            if (distance >= TotalLength)
            {
                var segment = _curveList[^1];
                return (segment, segment.MaxTime);
            }

            {
                var segmentIndex = CurveDistanceToSegmentIndex(distance);
                var segment = _curveList[segmentIndex];
                var segmentParameterRange = segment.TimeRange;

                var s0 = _cumLengthArray[segmentIndex];
                var segmentLength = _segmentLengthArray[segmentIndex];
                var localDistance = (distance - s0).Clamp(0, segmentLength);
                
                var localParameter = 
                    segmentParameterRange.Clamp(
                        segment.LengthToTime(localDistance)
                    );
                
                return (segment, localParameter);
            }
        }
        
        /// <summary>
        /// Clamp distance to [0, Length] and return segment index, segment,
        /// local segment parameter, local segment distance.
        /// </summary>
        /// <param name="distance"></param>
        /// <returns></returns>
        /// <remarks>
        /// Same mapping as <see cref="CurveDistanceToSegmentParameter"/> but additionally
        /// reports the segment index and the (clamped) LOCAL DISTANCE within the segment.
        /// Edge cases mirror the two-tuple variant; for distance &gt;= TotalLength the
        /// returned local distance is the last segment's TOTAL arc length.
        /// </remarks>
        public (int segmentIndex, PhBezierCurve2D segment, double localParameter, double localDistance) CurveDistanceToSegmentData(double distance)
        {
            if (_segmentLengthArray.Length == 0)
                throw new InvalidOperationException("Empty curve");

            if (double.IsNaN(distance) || distance <= 0.0)
            {
                var segment = _curveList[0];
                return (0, segment, segment.MinTime, 0);
            }

            if (distance >= TotalLength)
            {
                var segment = _curveList[^1];
                return (_curveList.Count - 1, segment, segment.MaxTime, segment.GetArcLength());
            }

            {
                var segmentIndex = CurveDistanceToSegmentIndex(distance);
                var segment = _curveList[segmentIndex];
                var segmentParameterRange = segment.TimeRange;

                var s0 = _cumLengthArray[segmentIndex];
                var segmentLength = _segmentLengthArray[segmentIndex];
                var localDistance = (distance - s0).Clamp(0, segmentLength);
                
                var localParameter = 
                    segmentParameterRange.Clamp(
                        segment.LengthToTime(localDistance)
                    );
                
                return (segmentIndex, segment, localParameter, localDistance);
            }
        }

        // =========================================================================================
        // §8. EVALUATION
        //
        //  Because the composite parameter IS the arc length s, the chain derivatives
        //  are the FRENET quantities:
        //      R'(s)  = dr/ds = v(t)/|v(t)|            (UNIT TANGENT, magnitude 1)
        //      R''(s) = d^2r/ds^2 = (sigma*v' - sigma'*v) / sigma^3   (CURVATURE VECTOR
        //               kappa*N with |R''| = kappa and direction = principal normal),
        //  where v = r'(t), sigma = |v|, sigma' = (v . v')/sigma, and t = t_i(s) is the
        //  local segment parameter. Derivation of R'':
        //      d/ds = (1/sigma) d/dt   =>   R'' = (1/sigma) * d/dt (v/sigma)
        //                                  = (sigma*v' - sigma'*v) / sigma^3 .
        //  NOTE: this differs fundamentally from the single-segment class, whose
        //  derivatives are taken with respect to the polynomial parameter t.
        // =========================================================================================

        /// <summary>
        /// Get position on curve using distance from first end point as
        /// the curve parameter
        /// </summary>
        /// <param name="distance"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        /// <remarks>R(s) = r_i(t_i(s)) — the arc-length parameterized position.</remarks>
        public override LinFloat64Vector2D GetValue(double distance)
        {
            var (curve, t) = CurveDistanceToSegmentParameter(distance);

            return curve.GetValue(t);
        }

        /// <summary>
        /// Get first derivative on curve using distance from first end point as
        /// the curve parameter
        /// </summary>
        /// <param name="distance"></param>
        /// <returns></returns>
        /// <remarks>
        /// Returns the UNIT TANGENT T(s) = v(t)/|v(t)| (magnitude exactly 1 for a regular
        /// segment, since the parameter is arc length). The zero vector is returned when
        /// the segment speed drops to the cusp guard threshold (|v| &lt;= 1e-14).
        /// </remarks>
        public override LinFloat64Vector2D GetDerivative1Value(double distance)
        {
            var (curve, t) = CurveDistanceToSegmentParameter(distance);

            var vDt = curve.GetDerivative1Value(t);
            var sDt = vDt.L2Norm();

            if (sDt <= 1e-14)
                return LinFloat64Vector2D.Zero;

            // vDs
            return vDt / sDt;
        }

        /// <summary>
        /// Get second derivative on curve using distance from first end point as
        /// the curve parameter
        /// </summary>
        /// <param name="distance"></param>
        /// <returns></returns>
        /// <remarks>
        /// Returns the CURVATURE VECTOR d^2r/ds^2 = kappa * N (magnitude = curvature,
        /// direction = principal normal):
        ///     d^2r/ds^2 = (sigma * v' - sigma' * v) / sigma^3,
        /// with sigma' = (v . v') / sigma (the code's sDt2). Zero is returned at cusps
        /// (sigma &lt;= 1e-14). Discontinuous at junctions up to the measured
        /// AccelerationError.
        /// </remarks>
        public override LinFloat64Vector2D GetDerivative2Value(double distance)
        {
            var (curve, t) = CurveDistanceToSegmentParameter(distance);

            var vDt1 = curve.GetDerivative1Value(t);
            var sDt1 = vDt1.L2Norm();
            
            if (sDt1 <= 1e-14)
                return LinFloat64Vector2D.Zero;
            
            var vDt2 = curve.GetDerivative2Value(t);
            var sDt2 = vDt1.VectorDot(vDt2) / sDt1;
            
            // vDs2
            return (sDt1 * vDt2 - sDt2 * vDt1) / sDt1.Cube();
        }

        /// <summary>
        /// Get curvature on curve using distance from first end point as
        /// the curve parameter
        /// </summary>
        /// <param name="distance"></param>
        /// <returns></returns>
        /// <remarks>Signed curvature from the owning segment's exact rational Bernstein
        /// form, evaluated at the local parameter (in 1/curve-units — divide by
        /// PhysicalLengthScale for 1/m).</remarks>
        public double GetCurvature(double distance)
        {
            var (curve, t) = CurveDistanceToSegmentParameter(distance);

            return curve.GetCurvature(t);
        }

        // =========================================================================================
        // §9. ARC-LENGTH QUERIES
        //
        //  GetArcLength() is the precomputed TotalLength. GetArcLength(a, b) implements a
        //  signed sub-arc length via the local helper CumLengthAt — see the reference
        //  document §7 for an analysis: since the path parameter IS arc length, the
        //  natural value would be simply b - a (after clamping), whereas the implemented
        //  CumLengthAt re-maps the distance through a length-fraction-as-parameter
        //  hybrid and coincides with the identity only for constant-speed segments.
        // =========================================================================================

        /// <summary>Total arc length of the chain (precomputed sum of segment lengths).</summary>
        public override double GetArcLength()
        {
            return TotalLength;
        }

        /// <summary>
        /// Signed arc length between parameter values a and b (both interpreted as
        /// distances from the chain start; both clamped to [0, TotalLength]; reversed
        /// order returns the negated value).
        /// </summary>
        /// <param name="a">Start distance.</param>
        /// <param name="b">End distance.</param>
        /// <remarks>
        /// IMPLEMENTATION SEMANTICS (see reference §7): the value is
        /// CumLengthAt(b) - CumLengthAt(a), where CumLengthAt(x) locates the segment i
        /// containing x and returns c_i + s_i(u) with u = (x - c_i)/L_i used DIRECTLY as
        /// the segment parameter. This equals x only when each segment's arc length is
        /// linear in its parameter (constant parametric speed); the mapping consistent
        /// with <see cref="GetValue"/> (which uses LengthToTime) would return exactly x.
        /// </remarks>
        public override double GetArcLength(double a, double b)
        {
            if (_curveList.Count == 0)
                return 0d;

            // Handle reversed input order
            if (b < a)
                return -GetArcLength(b, a);

            // Clamp to valid range
            a = Math.Max(0d, Math.Min(a, TotalLength));
            b = Math.Max(0d, Math.Min(b, TotalLength));

            if (Math.Abs(b - a) < 1e-15)
                return 0d;

            var sa = CumLengthAt(a);
            var sb = CumLengthAt(b);

            return sb - sa;

            // --- Helper to compute cumulative arc length S(x) ---
            double CumLengthAt(double x)
            {
                // clamp x
                x = Math.Max(0d, Math.Min(x, TotalLength));

                // last segment edge case
                if (x >= TotalLength)
                    return TotalLength;

                // find segment i where cum[i] ≤ x < cum[i+1]
                var i = CurveDistanceToSegmentIndex(x);
                var segLen = _segmentLengthArray[i];
                if (segLen <= 0d)
                    return _cumLengthArray[i];

                var local = x - _cumLengthArray[i];
                var u = local / segLen;
                u = Math.Max(0d, Math.Min(1d, u));

                // partial arc length within this segment
                // (u is the length FRACTION of the segment, used directly as the
                //  segment PARAMETER — see the remarks above)
                var segArc = _curveList[i].GetArcLength(u);
                return _cumLengthArray[i] + segArc;
            }
        }
        
        // =========================================================================================
        // §10. PHYSICAL SCALING AND SAMPLING INFRASTRUCTURE
        // =========================================================================================

        /// <summary>
        /// Number of samples for a given time resolution: 1 + ceil(totalTime / resolution)
        /// with totalTime = PhysicalTotalLength / PhysicalSpeed. DEGENERATE CASE: a
        /// zero-length curve yields sampleCount = 1, and the sampling loops of §11-§18
        /// then divide by (sampleCount - 1) = 0 (NaN propagation).
        /// </summary>
        private int GetSampleCount(double timeResolution)
        {
            return 1 + (PhysicalTotalLength / (timeResolution * PhysicalSpeed)).CeilingToInt32();
        }

        /// <summary>
        /// Set physical length scaling factor and fixed physical travel speed of curve
        /// </summary>
        /// <param name="physicalLengthScale"></param>
        /// <param name="physicalSpeed"></param>
        /// <exception cref="ArgumentException"></exception>
        /// <remarks>
        /// Validation: lambda must be finite and >= 1 (only UP-scaling from curve units
        /// to meters is allowed — one curve unit must be at least one meter); v must be
        /// finite and > 0. NOTE: the exceptions pass the parameter NAME as the message
        /// (not as the paramName argument) — minor API quirk. Defaults are lambda = 1,
        /// v = 1 until this method is called.
        /// </remarks>
        public void SetPhysicalProperties(double physicalLengthScale, double physicalSpeed)
        {
            if (!double.IsFinite(physicalLengthScale) || physicalLengthScale < 1)
                throw new ArgumentException(nameof(physicalLengthScale));

            if (!double.IsFinite(physicalSpeed) || physicalSpeed <= 0)
                throw new ArgumentException(nameof(physicalSpeed));

            PhysicalLengthScale = physicalLengthScale;
            PhysicalSpeed = physicalSpeed;
        }

        // =========================================================================================
        // §11. CURVE <-> PHYSICAL TIME/DISTANCE CONVERSIONS
        //
        //  Under the constant-speed model s_phys(t) = v*t and s_curve = s_phys / lambda:
        //      curve distance at time t        = v * t / lambda,
        //      curve distance at distance d_m  = d_m / lambda,
        //      physical distance at time t     = v * t,
        //      physical time at distance d_m   = d_m / v.
        //  All conversions clamp at the ends of the trajectory (0 and the totals).
        // =========================================================================================

        /// <summary>
        /// Get the total distance traveled in curve units at time t, given physical speed (m/s)
        /// and PhysicalLengthScale (meters per curve unit).
        /// </summary>
        public double GetCurveDistanceAtPhysicalTime(double time)
        {
            var totalTime = PhysicalTotalTime;
            if (time <= 0) return 0.0;
            if (time >= totalTime) return TotalLength;

            return PhysicalSpeed * time / PhysicalLengthScale;
        }

        /// <summary>
        /// Get the total distance traveled in curve units at time t, given physical speed (m/s)
        /// and PhysicalLengthScale (meters per curve unit).
        /// </summary>
        /// <remarks>(Summary above is a copy-paste from the time-based variant.) Actual
        /// behavior: converts a PHYSICAL DISTANCE d_m [m] into the corresponding curve
        /// distance d_m / lambda, clamped to [0, TotalLength].</remarks>
        public double GetCurveDistanceAtPhysicalDistance(double distance)
        {
            if (distance <= 0) return 0.0;
            if (distance >= PhysicalTotalLength) return TotalLength;

            return distance / PhysicalLengthScale;
        }


        /// <summary>
        /// Get the total distance traveled in physical units at time t, given physical speed (m/s)
        /// and PhysicalLengthScale (meters per curve unit).
        /// </summary>
        public double GetPhysicalDistanceAtTime(double time)
        {
            var totalTime = PhysicalTotalTime;
            if (time <= 0) return 0.0;
            if (time >= totalTime) return PhysicalTotalLength;

            // s_phys = speed * time (meters)
            return PhysicalSpeed * time;
        }

        /// <summary>
        /// Get the total time required in seconds to move on curve for a
        /// given distance in meters
        /// </summary>
        public double GetPhysicalTimeAtDistance(double distance)
        {
            var totalLength = PhysicalTotalLength;
            if (distance <= 0) return 0.0;
            if (distance >= totalLength) return PhysicalTotalTime;

            return distance / PhysicalSpeed;
        }
        
        /// <summary>
        /// Uniform time samples over the whole traversal: sample i lies at physical
        /// distance i * (L_phys / (N-1)), hence at time i * distanceResolution / v —
        /// uniform in BOTH distance and time (constant speed).
        /// </summary>
        /// <param name="timeResolution">Target time spacing [s] (drives the sample count
        /// via <see cref="GetSampleCount"/>).</param>
        public double[] GetPhysicalTimeSamples(double timeResolution = 0.1)
        {
            var sampleCount = GetSampleCount(timeResolution);
            var signalArray = new double[sampleCount];
            var distanceResolution = PhysicalTotalLength / (sampleCount - 1d);

            for (var i = 0; i < sampleCount; i++) 
                signalArray[i] = i * distanceResolution / PhysicalSpeed;

            return signalArray;
        }

        // =========================================================================================
        // §12. PHYSICAL POSITION
        // =========================================================================================

        /// <summary>
        /// Get the 2D physical position vector at time t (meters). lengthScale converts curve units -> meters.
        /// </summary>
        /// <remarks>p(t) = lambda * R(v*t/lambda) [m].</remarks>
        public LinFloat64Vector2D GetPhysicalPositionAtTime(double time)
        {
            var curveDistance = PhysicalSpeed * time / PhysicalLengthScale;

            return GetValue(curveDistance) * PhysicalLengthScale;
        }

        /// <summary>
        /// Get physical position (in meters) corresponding to a given physical distance (in meters)
        /// along the poly-curve. Converts to curve units internally.
        /// </summary>
        /// <remarks>p(d) = lambda * R(d/lambda) [m].</remarks>
        public LinFloat64Vector2D GetPhysicalPositionAtDistance(double distance)
        {
            // Convert physical distance (meters) -> curve distance (curve units)
            var curveDistance = distance / PhysicalLengthScale;

            // Evaluate in curve units, then scale coordinates to meters
            return GetValue(curveDistance) * PhysicalLengthScale;
        }
        
        /// <summary>
        /// Position samples at uniform physical distance spacing
        /// (i * L_phys / (N-1), N from <see cref="GetSampleCount"/>).
        /// </summary>
        public LinFloat64Vector2D[] GetPhysicalPositionSamples(double timeResolution = 0.1)
        {
            var sampleCount = GetSampleCount(timeResolution);
            var signalArray = new LinFloat64Vector2D[sampleCount];
            var distanceResolution = PhysicalTotalLength / (sampleCount - 1d);

            for (var i = 0; i < sampleCount; i++) 
                signalArray[i] = GetPhysicalPositionAtDistance(i * distanceResolution);

            return signalArray;
        }

        // =========================================================================================
        // §13. PHYSICAL VELOCITY AND SPEED
        // =========================================================================================

        /// <summary>
        /// Get the physical velocity vector at time t (m/s).
        /// Uses: v_vec = (dr/ds_curve) * (ds_curve/dt) where ds_curve/dt = speed / lengthScale
        /// and then converts coordinates to meters by multiplying dr/ds_curve (curve units -> curve units)
        /// and scaling by (1) lengthScale in dr and (2) ds/dt accordingly. The net factor is (speed / lengthScale) * lengthScale = speed.
        /// However, to be safe for arbitrary coordinate unit conventions we do the explicit math.
        /// </summary>
        /// <remarks>
        /// v_vec(t) = v * T(s) — magnitude exactly PhysicalSpeed, direction = unit tangent
        /// (GetDerivative1Value is the unit tangent under the arc-length parameterization).
        /// </remarks>
        public LinFloat64Vector2D GetPhysicalVelocityAtTime(double time)
        {
            var curveDistance = PhysicalSpeed * time / PhysicalLengthScale;

            return GetDerivative1Value(curveDistance) * PhysicalSpeed;
        }

        /// <summary>
        /// Get physical tangent vector (direction) at a given physical distance.
        /// Scales derivatives correctly to express components in meters.
        /// </summary>
        /// <remarks>v_vec(d) = v * T(d/lambda) — identical formula to the time variant.</remarks>
        public LinFloat64Vector2D GetPhysicalVelocityAtDistance(double distance)
        {
            var curveDistance = distance / PhysicalLengthScale;
            
            return GetDerivative1Value(curveDistance) * PhysicalSpeed;
        }
        
        /// <summary>Velocity samples at uniform physical distance spacing.</summary>
        public LinFloat64Vector2D[] GetPhysicalVelocitySamples(double timeResolution = 0.1)
        {
            var sampleCount = GetSampleCount(timeResolution);
            var signalArray = new LinFloat64Vector2D[sampleCount];
            var distanceResolution = PhysicalTotalLength / (sampleCount - 1d);

            for (var i = 0; i < sampleCount; i++) 
                signalArray[i] = GetPhysicalVelocityAtDistance(i * distanceResolution);

            return signalArray;
        }


        /// <summary>
        /// Get physical scalar speed at time t (m/s) — with constant-speed profile it equals input speed.
        /// Provided for completeness; remains constant.
        /// </summary>
        public double GetPhysicalSpeedAtTime(double time)
        {
            return PhysicalSpeed;
        }

        /// <summary>
        /// Get physical scalar speed at distance s (m) — with constant-speed profile it equals input speed.
        /// Provided for completeness; remains constant.
        /// </summary>
        public double GetPhysicalSpeedAtDistance(double distance)
        {
            return PhysicalSpeed;
        }
        
        /// <summary>
        /// Constant speed array (optionally median-filtered — a no-op on constant data,
        /// kept for signal-pipeline uniformity).
        /// </summary>
        public double[] GetPhysicalSpeedSamples(double timeResolution = 0.1, int medianFilterSamples = 0)
        {
            var sampleCount = GetSampleCount(timeResolution);
            var signalArray = new double[sampleCount];
            var distanceResolution = PhysicalTotalLength / (sampleCount - 1d);

            for (var i = 0; i < sampleCount; i++) 
                signalArray[i] = GetPhysicalSpeedAtDistance(i * distanceResolution);

            return medianFilterSamples < 1 
                ? signalArray 
                : MedianFilter.Filter(signalArray, medianFilterSamples).ToArray();
        }

        // =========================================================================================
        // §14. PHYSICAL ACCELERATION (VECTOR)
        // =========================================================================================

        /// <summary>
        /// Get the physical acceleration vector at time t (m/s^2).
        /// a = d^2r/dt^2 = d^2r/ds^2 * (ds/dt)^2, and convert coordinates to meters.
        /// </summary>
        /// <remarks>
        /// a(t) = (v^2 / lambda) * R''(s) = v^2 * kappa_phys * N — magnitude v^2*|kappa_phys|,
        /// direction = principal normal. R'' = GetDerivative2Value is the curvature vector
        /// (1/curve-units); the factor v^2/lambda converts it to m/s^2.
        /// </remarks>
        public LinFloat64Vector2D GetPhysicalAccelerationAtTime(double time)
        {
            var curveDistance = PhysicalSpeed * time / PhysicalLengthScale;

            return GetDerivative2Value(curveDistance) * PhysicalSpeed * PhysicalSpeed / PhysicalLengthScale;
        }

        /// <summary>
        /// Get physical acceleration (m/s²) at a given physical distance, assuming constant UAV speed (m/s).
        /// a = v² * curvature * normal, derived from the curvature vector.
        /// </summary>
        /// <remarks>Identical formula to the time variant, with s_curve = d/lambda.</remarks>
        public LinFloat64Vector2D GetPhysicalAccelerationAtDistance(double distance)
        {
            // d²r/ds² (curve units⁻¹)
            // Convert to meters: multiply spatial by lengthScale, divide by lengthScale² → 1/lengthScale
            var curveDistance = distance / PhysicalLengthScale;

            return GetDerivative2Value(curveDistance) * PhysicalSpeed * PhysicalSpeed / PhysicalLengthScale;
        }
        
        /// <summary>Acceleration samples at uniform physical distance spacing.</summary>
        public LinFloat64Vector2D[] GetPhysicalAccelerationSamples(double timeResolution = 0.1)
        {
            var sampleCount = GetSampleCount(timeResolution);
            var signalArray = new LinFloat64Vector2D[sampleCount];
            var distanceResolution = PhysicalTotalLength / (sampleCount - 1d);

            for (var i = 0; i < sampleCount; i++) 
                signalArray[i] = GetPhysicalAccelerationAtDistance(i * distanceResolution);

            return signalArray;
        }

        // =========================================================================================
        // §15. PHYSICAL LATERAL (CENTRIPETAL) ACCELERATION
        // =========================================================================================

        /// <summary>
        /// Compute the UAV’s physical lateral (centripetal) acceleration magnitude [m/s²]
        /// at a given physical time. Uses a_lat = v² * κ, where κ is curvature [1/m].
        /// </summary>
        public double GetPhysicalLateralAccelerationAtTime(double time)
        {
            // Get curvature in 1/m at the current time
            var curvature = GetPhysicalCurvatureAtTime(time).Abs();

            // Lateral (centripetal) acceleration magnitude = v² * κ
            return curvature * PhysicalSpeed * PhysicalSpeed;
        }

        /// <summary>
        /// Compute the UAV’s physical lateral (centripetal) acceleration magnitude [m/s²]
        /// at a given physical distance. Uses a_lat = v² * κ, where κ is curvature [1/m].
        /// </summary>
        public double GetPhysicalLateralAccelerationAtDistance(double distance)
        {
            var curvature = GetPhysicalCurvatureAtDistance(distance).Abs();

            return curvature * PhysicalSpeed * PhysicalSpeed;
        }
        
        /// <summary>Lateral acceleration samples (uniform distance spacing, optional median filter).</summary>
        public double[] GetPhysicalLateralAccelerationSamples(double timeResolution = 0.1, int medianFilterSamples = 0)
        {
            var sampleCount = GetSampleCount(timeResolution);
            var signalArray = new double[sampleCount];
            var distanceResolution = PhysicalTotalLength / (sampleCount - 1d);

            for (var i = 0; i < sampleCount; i++) 
                signalArray[i] = GetPhysicalLateralAccelerationAtDistance(i * distanceResolution);
            
            return medianFilterSamples < 1 
                ? signalArray 
                : MedianFilter.Filter(signalArray, medianFilterSamples).ToArray();
        }

        // =========================================================================================
        // §16. PHYSICAL CURVATURE
        // =========================================================================================

        /// <summary>
        /// Get physical curvature (1/m) at a given physical distance.
        /// </summary>
        /// <remarks>(Summary says "distance"; this is the TIME variant.) Actual behavior:
        /// kappa_phys(t) = kappa_curve(v*t/lambda) / lambda — the exact segment curvature
        /// converted from 1/curve-units to 1/m.</remarks>
        public double GetPhysicalCurvatureAtTime(double time)
        {
            var curveDistance =
                PhysicalSpeed * time / PhysicalLengthScale;

            // curvature in 1/curve-units -> 1/m
            return GetCurvature(curveDistance) / PhysicalLengthScale;
        }

        /// <summary>
        /// Get physical curvature (1/m) at a given physical distance.
        /// </summary>
        public double GetPhysicalCurvatureAtDistance(double distance)
        {
            var curveDistance = distance / PhysicalLengthScale;

            // curvature in 1/curve-units -> 1/m
            return GetCurvature(curveDistance) / PhysicalLengthScale;
        }

        /// <summary>Curvature samples (uniform distance spacing, optional median filter).</summary>
        public double[] GetPhysicalCurvatureSamples(double timeResolution = 0.1, int medianFilterSamples = 0)
        {
            var sampleCount = GetSampleCount(timeResolution);
            var signalArray = new double[sampleCount];
            var distanceResolution = PhysicalTotalLength / (sampleCount - 1d);

            for (var i = 0; i < sampleCount; i++) 
                signalArray[i] = GetPhysicalCurvatureAtDistance(i * distanceResolution);

            return medianFilterSamples < 1 
                ? signalArray 
                : MedianFilter.Filter(signalArray, medianFilterSamples).ToArray();
        }

        // =========================================================================================
        // §17. PHYSICAL TURN RADIUS
        // =========================================================================================

        /// <summary>
        /// Compute physical turn radius [m] at a given physical time.
        /// </summary>
        /// <remarks>R = 1/|kappa_phys|; +infinity when |kappa_phys| &lt; 1e-12 (straight).</remarks>
        public double GetPhysicalTurnRadiusAtTime(double time)
        {
            var curvature = GetPhysicalCurvatureAtTime(time);
            if (Math.Abs(curvature) < 1e-12) return double.PositiveInfinity;

            return 1.0 / Math.Abs(curvature);
        }

        /// <summary>
        /// Compute physical turn radius [m] at a given physical distance.
        /// </summary>
        public double GetPhysicalTurnRadiusAtDistance(double distance)
        {
            var curvature = GetPhysicalCurvatureAtDistance(distance);
            if (Math.Abs(curvature) < 1e-12) return double.PositiveInfinity;

            return 1.0 / Math.Abs(curvature);
        }

        /// <summary>Turn-radius samples (uniform distance spacing, optional median filter).</summary>
        public double[] GetPhysicalTurnRadiusSamples(double timeResolution = 0.1, int medianFilterSamples = 0)
        {
            var sampleCount = GetSampleCount(timeResolution);
            var signalArray = new double[sampleCount];
            var distanceResolution = PhysicalTotalLength / (sampleCount - 1d);

            for (var i = 0; i < sampleCount; i++) 
                signalArray[i] = GetPhysicalTurnRadiusAtDistance(i * distanceResolution);

            return medianFilterSamples < 1 
                ? signalArray 
                : MedianFilter.Filter(signalArray, medianFilterSamples).ToArray();
        }

        // =========================================================================================
        // §18. PHYSICAL BANK ANGLE
        //
        //  Coordinated level turn: the lift vector is banked by phi so that its
        //  horizontal component supplies the centripetal force,
        //      L*sin(phi) = m*v^2*kappa,   L*cos(phi) = m*g
        //  =>  tan(phi) = v^2 * kappa / g,  g = 9.80665 m/s^2 (standard gravity).
        //  The SIGN of the curvature carries into the bank direction.
        // =========================================================================================

        /// <summary>
        /// Compute required physical bank angle [rad] at a given physical time,
        /// assuming coordinated level flight.
        /// </summary>
        public double GetPhysicalBankAngleAtTime(double time)
        {
            var curvature = GetPhysicalCurvatureAtTime(time);
            const double g = 9.80665;
            var aLat = PhysicalSpeed * PhysicalSpeed * curvature;
            return Math.Atan(aLat / g);
        }

        /// <summary>
        /// Compute required physical bank angle [rad] at a given physical distance,
        /// assuming coordinated level flight.
        /// </summary>
        public double GetPhysicalBankAngleAtDistance(double distance)
        {
            var curvature = GetPhysicalCurvatureAtDistance(distance);
            const double g = 9.80665;
            var aLat = PhysicalSpeed * PhysicalSpeed * curvature;
            return Math.Atan(aLat / g);
        }

        /// <summary>Bank-angle samples in RADIANS (uniform distance spacing, optional median filter).</summary>
        public double[] GetPhysicalBankAngleSamples(double timeResolution = 0.1, int medianFilterSamples = 0)
        {
            var sampleCount = GetSampleCount(timeResolution);
            var signalArray = new double[sampleCount];
            var distanceResolution = PhysicalTotalLength / (sampleCount - 1d);

            for (var i = 0; i < sampleCount; i++) 
                signalArray[i] = GetPhysicalBankAngleAtDistance(i * distanceResolution);

            return medianFilterSamples < 1 
                ? signalArray 
                : MedianFilter.Filter(signalArray, medianFilterSamples).ToArray();
        }

        // =========================================================================================
        // §19. COMBINED PHYSICAL GEOMETRY
        // =========================================================================================

        /// <summary>
        /// Get full physical geometry (position, tangent, curvature, acceleration) at a given physical time.
        /// </summary>
        /// <remarks>Bundle of the four At-time accessors of §12/§13/§14/§16 (each performs
        /// its own distance mapping, so this makes four independent mappings).</remarks>
        public (LinFloat64Vector2D Position, LinFloat64Vector2D Velocity, double Curvature, LinFloat64Vector2D Acceleration) GetPhysicalGeometryAtPhysicalTime(double time)
        {
            var position = GetPhysicalPositionAtTime(time);
            var velocity = GetPhysicalVelocityAtTime(time);
            var curvature = GetPhysicalCurvatureAtTime(time);
            var acceleration = GetPhysicalAccelerationAtTime(time);

            return (position, velocity, curvature, acceleration);
        }

        /// <summary>
        /// Get full physical geometry (position, tangent, curvature, acceleration) at a given physical distance.
        /// </summary>
        public (LinFloat64Vector2D Position, LinFloat64Vector2D Velocity, double Curvature, LinFloat64Vector2D Acceleration) GetPhysicalGeometryAtPhysicalDistance(double distance)
        {
            var position = GetPhysicalPositionAtDistance(distance);
            var velocity = GetPhysicalVelocityAtDistance(distance);
            var curvature = GetPhysicalCurvatureAtDistance(distance);
            var acceleration = GetPhysicalAccelerationAtDistance(distance);

            return (position, velocity, curvature, acceleration);
        }

        // =========================================================================================
        // §20. NESTED TYPES
        // =========================================================================================

        /// <summary>
        /// Bundled physical signal arrays for the whole traversal (built once, then
        /// consumed by plotting/analysis code). All arrays share the same uniform
        /// physical-distance sample grid (hence uniform time grid at constant speed).
        /// </summary>
        /// <remarks>
        /// NOTE on <see cref="Distance"/>: it holds the RADIAL DISTANCE |position| from
        /// the coordinate ORIGIN — not the along-path distance (the along-path distance
        /// is i * distanceResolution of the underlying sampling).
        /// Median filtering (when medianFilterSamples &gt;= 1) is applied only to the
        /// scalar curvature / lateral acceleration / bank angle signals.
        /// </remarks>
        public sealed class PhysicalSignals
        {
            /// <summary>Time spacing [s] the signals were sampled at.</summary>
            public double TimeResolution { get; }

            /// <summary>Median filter width used for the scalar signals (0 = none).</summary>
            public int MedianFilterSamples { get; }

            /// <summary>Sample times [s] (uniform).</summary>
            public double[] Time { get; }

            /// <summary>x-positions [m].</summary>
            public double[] PositionX { get; }

            /// <summary>y-positions [m].</summary>
            public double[] PositionY { get; }

            /// <summary>Radial distance from the ORIGIN [m] (|position| — see class remarks).</summary>
            public double[] Distance { get; }
            
            /// <summary>Velocity x-components [m/s].</summary>
            public double[] VelocityX { get; }

            /// <summary>Velocity y-components [m/s].</summary>
            public double[] VelocityY { get; }

            /// <summary>Scalar speed [m/s] (constant = PhysicalSpeed).</summary>
            public double[] Speed { get; }

            /// <summary>Acceleration x-components [m/s^2].</summary>
            public double[] AccelerationX { get; }

            /// <summary>Acceleration y-components [m/s^2].</summary>
            public double[] AccelerationY { get; }

            /// <summary>Signed physical curvature [1/m] (optionally median-filtered).</summary>
            public double[] Curvature { get; }

            /// <summary>Lateral acceleration magnitude [m/s^2] (optionally median-filtered).</summary>
            public double[] LateralAcceleration { get; }

            /// <summary>Bank angle [rad] (optionally median-filtered).</summary>
            public double[] BankAngle { get; }


            /// <summary>
            /// Builds all signal arrays from the poly-curve (internal — use the
            /// poly-curve's API to obtain instances, use <see cref="GetPhysicalSignals"/>.
            /// </summary>
            internal PhysicalSignals(PhBezierPolyCurve2D curve, double timeResolution = 0.1d, int medianFilterSamples = 0)
            {
                TimeResolution = timeResolution;
                MedianFilterSamples = medianFilterSamples;

                Time = curve.GetPhysicalTimeSamples(timeResolution);

                var position = 
                    curve.GetPhysicalPositionSamples(timeResolution);

                PositionX = position.Select(p => p.X).ToArray();
                PositionY = position.Select(p => p.Y).ToArray();
                Distance = position.Select(p => p.L2Norm()).ToArray();

                var velocity =
                    curve.GetPhysicalVelocitySamples(timeResolution);

                VelocityX = velocity.Select(p => p.X).ToArray();
                VelocityY = velocity.Select(p => p.Y).ToArray();
                Speed = velocity.Select(p => p.L2Norm()).ToArray();

                var acceleration = 
                    curve.GetPhysicalAccelerationSamples(timeResolution);

                AccelerationX = acceleration.Select(p => p.X).ToArray();
                AccelerationY = acceleration.Select(p => p.Y).ToArray();

                Curvature = curve.GetPhysicalCurvatureSamples(timeResolution, medianFilterSamples);
                LateralAcceleration = curve.GetPhysicalLateralAccelerationSamples(timeResolution, medianFilterSamples);
                BankAngle = curve.GetPhysicalBankAngleSamples(timeResolution, medianFilterSamples);
            }
        }

        /// <summary>
        /// Represents the numerical range (min, max, mean) of a physical quantity.
        /// </summary>
        /// <remarks>
        /// NOTE ON THE MEAN: <see cref="Create(IEnumerable{double})"/> computes
        /// sum / (count - 1) — an off-by-one (unbiased-variance-style) denominator.
        /// A single finite input value (count = 1) therefore yields a division by zero
        /// (+infinity or NaN); an empty input yields the sentinel
        /// (+inf, +inf, +inf). Non-finite values are skipped entirely.
        /// </remarks>
        public readonly record struct PhysicalQuantityRange
        {
            /// <summary>
            /// Range of a raw signal: min, max and (count-1)-mean over the FINITE values
            /// (non-finite entries skipped); sentinel (+inf, +inf, +inf) when empty.
            /// </summary>
            public static PhysicalQuantityRange Create(IEnumerable<double> signalData)
            {
                var count = 0;
                var sum = 0.0;
                var min = double.PositiveInfinity;
                var max = double.NegativeInfinity;

                foreach (var value in signalData)
                {
                    if (!double.IsFinite(value)) continue;

                    min = Math.Min(min, value);
                    max = Math.Max(max, value);
                    sum += value;
                    count++;
                }

                return count > 0
                    ? new PhysicalQuantityRange(min, max, sum / (count - 1d))
                    : new PhysicalQuantityRange(double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity);
            }

            /// <summary>
            /// Range of a scaled signal: each value is multiplied by scalingFactor before
            /// the statistics (otherwise identical to the unscaled overload).
            /// </summary>
            public static PhysicalQuantityRange Create(IEnumerable<double> signalData, double scalingFactor)
            {
                var count = 0;
                var sum = 0.0;
                var min = double.PositiveInfinity;
                var max = double.NegativeInfinity;

                foreach (var value in signalData.Select(v => v * scalingFactor))
                {
                    if (!double.IsFinite(value)) continue;

                    min = Math.Min(min, value);
                    max = Math.Max(max, value);
                    sum += value;
                    count++;
                }

                return count > 0
                    ? new PhysicalQuantityRange(min, max, sum / (count - 1d))
                    : new PhysicalQuantityRange(double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity);
            }

            
            /// <summary>Minimum over the finite values.</summary>
            public double Min { get; }
            
            /// <summary>Maximum over the finite values.</summary>
            public double Max { get; }
            
            /// <summary>Sum / (count - 1) over the finite values (see the struct remarks).</summary>
            public double Mean { get; }


            /// <summary>
            /// Represents the numerical range (min, max, mean) of a physical quantity.
            /// </summary>
            private PhysicalQuantityRange(double min, double max, double mean)
            {
                Min = min;
                Max = max;
                Mean = mean;
            }
            
            /// <summary>Deconstructs into (min, max, mean).</summary>
            public void Deconstruct(out double min, out double max, out double mean)
            {
                min = Min;
                max = Max;
                mean = Mean;
            }

            /// <inheritdoc/>
            public override string ToString()
            {
                return $"Min={Min:F4}, Max={Max:F4}, Mean={Mean:F4}";
            }
        }

        // =========================================================================================
        // §21. PHYSICAL QUANTITY RANGES AND SUMMARY
        // =========================================================================================

        /// <summary>
        /// Compute min, max, and mean values of physical curvature (1/m).
        /// </summary>
        /// <remarks>|curvature| samples -> PhysicalQuantityRange (mind the mean
        /// off-by-one documented on the struct).</remarks>
        public PhysicalQuantityRange GetPhysicalCurvatureRange(double timeResolution = 0.1, int medianFilterSamples = 0)
        {
            var signalArray = 
                GetPhysicalCurvatureSamples(timeResolution, medianFilterSamples).Select(Math.Abs);

            return PhysicalQuantityRange.Create(signalArray);
        }

        /// <summary>
        /// Compute min, max, and mean of physical lateral acceleration (m/s²).
        /// </summary>
        public PhysicalQuantityRange GetPhysicalLateralAccelerationRange(double timeResolution = 0.1, int medianFilterSamples = 0)
        {
            var signalArray = 
                GetPhysicalLateralAccelerationSamples(timeResolution, medianFilterSamples);

            return PhysicalQuantityRange.Create(signalArray);
        }

        /// <summary>
        /// Compute min, max, and mean of required physical bank angle (radians).
        /// </summary>
        /// <remarks>
        /// UNITS CAVEAT: the scaling factor 180/pi converts the (radian) bank-angle
        /// samples to DEGREES, so the returned range is in degrees despite the summary
        /// saying radians.
        /// </remarks>
        public PhysicalQuantityRange GetPhysicalBankAngleRange(double timeResolution = 0.1, int medianFilterSamples = 0)
        {
            var signalArray = 
                GetPhysicalBankAngleSamples(timeResolution, medianFilterSamples);

            return PhysicalQuantityRange.Create(signalArray, 180 / Math.PI);
        }

        /// <summary>
        /// Compute min, max, and mean of physical turn radius (m).
        /// </summary>
        public PhysicalQuantityRange GetPhysicalTurnRadiusRange(double timeResolution = 0.1, int medianFilterSamples = 0)
        {
            var signalArray = 
                GetPhysicalTurnRadiusSamples(timeResolution, medianFilterSamples);

            return PhysicalQuantityRange.Create(signalArray);
        }

        /// <summary>
        /// Summarize all key physical ranges (for UAV trajectory optimization).
        /// </summary>
        /// <remarks>
        /// Four labeled range summaries. Note: the Bank Angle entry is in DEGREES (the
        /// range method applies the 180/pi scaling); Turn Radius samples may contain
        /// +Infinity (straight portions), which PhysicalQuantityRange.Create skips as
        /// non-finite — the radius statistics therefore cover the curved portions only.
        /// </remarks>
        public Dictionary<string, PhysicalQuantityRange> GetPhysicalQuantitiesSummary(double timeResolution = 0.1, int medianFilterSamples = 0)
        {
            return new Dictionary<string, PhysicalQuantityRange>
            {
                ["Curvature (1/m)"] = GetPhysicalCurvatureRange(timeResolution, medianFilterSamples),
                ["Lateral Accel (m/s²)"] = GetPhysicalLateralAccelerationRange(timeResolution, medianFilterSamples),
                ["Bank Angle (degrees)"] = GetPhysicalBankAngleRange(timeResolution, medianFilterSamples),
                ["Turn Radius (m)"] = GetPhysicalTurnRadiusRange(timeResolution, medianFilterSamples)
            };
        }

        // =========================================================================================
        // §22. PHYSICAL SIGNALS ACCESS
        // =========================================================================================

        /// <summary>
        /// Builds the bundled <see cref="PhysicalSignals"/> (all sampled signal arrays on
        /// the shared uniform grid) — the public entry point for the internal signal
        /// constructor of §20.
        /// </summary>
        public PhysicalSignals GetPhysicalSignals(double timeResolution = 0.1, int medianFilterSamples = 0)
        {
            return new PhysicalSignals(this, timeResolution, medianFilterSamples);
        }

        // =========================================================================================
        // §23. OBSTACLE CLEARANCE QUERY
        // =========================================================================================

        /// <summary>
        /// Minimum distance between the curve and any obstacle segment — computed on the
        /// ADAPTIVE TESSELLATION of each segment (chord approximation), i.e. approximate
        /// with accuracy governed by the adaptive sampling (default options). Takes a
        /// plain obstacle list (not the BVH used by the FromPolyline factory); returns
        /// +Infinity when the obstacle list is empty (minimum over an empty set).
        /// </summary>
        public double GetMinObstacleDistance(IReadOnlyList<Float64LineSegment2D> obstacleList)
        {
            if (obstacleList == null) throw new ArgumentNullException(nameof(obstacleList));

            var min = double.PositiveInfinity;
            foreach (var curve in _curveList)
            {
                // Tessellated per-segment distance to the obstacle list; keep the minimum.
                var d = curve.ToAdaptivePolyline().GetShortestDistanceTo(obstacleList);
                if (d < min) min = d;
            }
            return min;
        }

        // =========================================================================================
        // §24. TESSELLATION AND POINT SAMPLING
        // =========================================================================================

        /// <summary>
        /// Sample points across all segments (concatenated).
        /// </summary>
        /// <remarks>
        /// Uses the SampledPhBezierCurve2D sampler: a sampler is generated per segment
        /// and the per-segment point lists are concatenated. NOTE: despite the inline
        /// comment below, a NEW sampler instance is allocated per segment (the comment
        /// refers to the sampler being stateless across Generate calls).
        /// </remarks>
        public List<LinFloat64Vector2D> SamplePoints(SampledPhBezierCurve2D.SamplingOptions samplingOptions)
        {
            if (samplingOptions == null) throw new ArgumentNullException(nameof(samplingOptions));

            var pts = new List<LinFloat64Vector2D>();
            // reuse a sampler instance per segment to avoid repeated allocations (sampler currently stateless per Generate call)
            foreach (var seg in _curveList)
            {
                var sampler = new SampledPhBezierCurve2D(false, samplingOptions);
                sampler.Generate(seg);
                foreach (var p in sampler.Points)
                    pts.Add(LinFloat64Vector2D.Create(p.X, p.Y));
            }
            return pts;
        }

        /// <summary>
        /// Concatenates the per-segment adaptive polylines into a single polyline: each
        /// segment's first sample point is skipped (except for segment 0) so shared join
        /// points are emitted once; near-duplicate points are removed with a hard-coded
        /// short-segment tolerance of 1e-5.
        /// </summary>
        public Float64Polyline2D ToAdaptivePolyline(PhBezierCurve2D.SamplingOptions? samplingOptions = null)
        {
            samplingOptions ??= new PhBezierCurve2D.SamplingOptions();

            // Concatenate adaptive polylines from each segment into one polyline, without duplicating shared join points.
            var points = new List<LinFloat64Vector2D>();
            for (var i = 0; i < _curveList.Count; i++)
            {
                var poly = _curveList[i].ToAdaptivePolyline(samplingOptions);

                // avoid duplicate first point (shared with previous)
                points.AddRange(i == 0 ? poly : poly.Skip(1));
            }

            return new Float64Polyline2D(points).RemoveShortSegments(1e-5);
        }

        // =========================================================================================
        // §25. SIMILARITY TRANSFORMATIONS (CHAIN LEVEL)
        //
        //  PH chains are closed under similarities applied SEGMENT-WISE (each segment's
        //  generators are transformed exactly — see PhBezierCurve2D §12). Consequences
        //  for the chain:
        //   * speeds scale by lambda  =>  segment lengths L_i -> lambda*L_i, cumulative
        //     lengths c_i -> lambda*c_i, TotalLength -> lambda*TotalLength: the
        //     arc-length parameterization STRUCTURE is preserved (the distance->segment
        //     mapping commutes with the scaling);
        //   * reflections are isometries: all lengths unchanged (signed curvature flips);
        //   * statistics are recomputed by the constructor: curvature scales by 1/lambda
        //     (kappa -> kappa/lambda), so MaxCurvature -> MaxCurvature/lambda and the
        //     bending energy E = int kappa^2 ds -> E/lambda (ds -> lambda*ds); the
        //     junction error sums scale by lambda.
        //  NOTE: the PHYSICAL layer is NOT rescaled — PhysicalSpeed/PhysicalLengthScale
        //  keep their values, so a geometric scaling silently changes the physical
        //  interpretation (meters per curve unit). Degenerate similarity maps throw
        //  inside the per-segment MapUsing.
        // =========================================================================================

        /// <summary>
        /// Reflects the whole chain across the x-axis (exact segment-wise PH reflection).
        /// Returns a new poly-curve with recomputed statistics; lengths (hence the
        /// parameterization) are unchanged because reflections are isometries.
        /// </summary>
        public PhBezierPolyCurve2D ReflectOnX()
        {
            return new PhBezierPolyCurve2D(
                _curveList.Select(c => c.ReflectOnX()).ToArray(),
                IsPeriodic
            );
        }

        /// <summary>
        /// Uniformly scales the whole chain by the given factor (exact segment-wise PH
        /// scaling — the factor is absorbed into each segment's w generator). All lengths
        /// scale by the factor; statistics are recomputed (see the section banner).
        /// </summary>
        public PhBezierPolyCurve2D ScaleBy(double scalingFactor)
        {
            return new PhBezierPolyCurve2D(
                _curveList.Select(c => c.ScaleBy(scalingFactor)).ToArray(),
                IsPeriodic
            );
        }

        /// <summary>
        /// Applies an arbitrary similarity map (rotation + uniform scale + translation,
        /// possibly composed with a reflection) to the whole chain, exactly and
        /// segment-wise. Uniform scale lambda multiplies every length; the arc-length
        /// parameterization structure is preserved (see the section banner).
        /// </summary>
        public PhBezierPolyCurve2D MapUsing(Float64SimilarityAffineMap2D map)
        {
            return new PhBezierPolyCurve2D(
                _curveList.Select(c => c.MapUsing(map)).ToArray(),
                IsPeriodic
            );
        }

        // =========================================================================================
        // §26. PLOT RENDERING INFRASTRUCTURE
        //
        //  Pipeline: OxyPlot PlotModel -> SkiaSharp PngExporter -> PNG bytes in a memory
        //  stream -> ImageSharp Image<Rgba32> (decoded). All plot methods of §27-§28
        //  build a PlotModel (axes + LineSeries over sampleCount+1 uniform samples) and
        //  return the raster image through this helper. Note the PNG encode/decode
        //  round-trip (SkiaSharp rasterizes; ImageSharp re-decodes).
        // =========================================================================================

        /// <summary>
        /// Renders an OxyPlot model to a raster image via the SkiaSharp PNG exporter,
        /// re-decoded as an ImageSharp RGBA image. Default canvas 2049 x 600 pixels.
        /// </summary>
        private static Image<Rgba32> RenderPlotToImage(PlotModel model, int width = 2049, int height = 600)
        {
            using var stream = new MemoryStream();

            // Use SkiaSharp renderer for OxyPlot to a PNG stream
            var exporter = new PngExporter
            {
                Width = width,
                Height = height,
            };
            exporter.Export(model, stream);
            stream.Position = 0;

            // Load back into ImageSharp Image
            return Image.Load<Rgba32>(stream);
        }

        // =========================================================================================
        // §27. GEOMETRIC PLOTS VS ARC LENGTH
        //
        //  Each plot samples the arc-length parameterized chain at sampleCount + 1
        //  UNIFORM distances s in [0, TotalLength] (CURVE units, not physical units),
        //  builds OxyPlot line series, and renders via RenderPlotToImage. sampleCount
        //  must be >= 2 (ArgumentOutOfRangeException otherwise).
        //
        //  Under the arc-length parameterization the plotted quantities are the Frenet
        //  data: |T(s)| = 1 identically (a visual sanity check of the parameterization),
        //  |A(s)| = kappa(s), and the arc-length bending-energy density is EXACTLY
        //  dE/ds = kappa(s)^2 (the parameter-based density kappa^2 * sigma of the
        //  segment class reduces to kappa^2 when the parameter IS s).
        // =========================================================================================

        /// <summary>
        /// Plots the position components X(s), Y(s) and the radial norm |r(s)| versus
        /// the arc length s, in curve units.
        /// </summary>
        public Image<Rgba32> PlotCurvePositionVsLength(int sampleCount = 2049)
        {
            if (sampleCount < 2)
                throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var model = new PlotModel
            {
                Title = "Position Components vs Arc Length",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Arc Length (s)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Position (units)" });

            var xSeries = new LineSeries { Title = "X(s)", Color = OxyColors.Blue, StrokeThickness = 2 };
            var ySeries = new LineSeries { Title = "Y(s)", Color = OxyColors.Red, StrokeThickness = 2 };
            var normSeries = new LineSeries { Title = "|r(s)|", Color = OxyColors.DarkGreen, StrokeThickness = 2, LineStyle = LineStyle.Dash };

            for (var i = 0; i <= sampleCount; i++)
            {
                var s = i / (double)sampleCount * TotalLength;    // uniform arc-length sample
                var p = GetValue(s);
                var norm = Math.Sqrt(p.X * p.X + p.Y * p.Y);

                xSeries.Points.Add(new DataPoint(s, p.X));
                ySeries.Points.Add(new DataPoint(s, p.Y));
                normSeries.Points.Add(new DataPoint(s, norm));
            }

            model.Series.Add(xSeries);
            model.Series.Add(ySeries);
            model.Series.Add(normSeries);

            return RenderPlotToImage(model);
        }

        /// <summary>
        /// Plots the unit-tangent components Tx(s), Ty(s) and |T(s)| (dashed) versus the
        /// arc length. |T(s)| ≡ 1 by construction — the dashed series doubles as a visual
        /// sanity check of the arc-length parameterization (deviations appear only at
        /// cusps and junction gaps).
        /// </summary>
        public Image<Rgba32> PlotCurveTangentVsLength(int sampleCount = 2049)
        {
            if (sampleCount < 2)
                throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var model = new PlotModel
            {
                Title = "Tangent Components vs Arc Length",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Arc Length (s)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Tangent Components" });

            var txSeries = new LineSeries { Title = "Tx(s)", Color = OxyColors.Blue, StrokeThickness = 2 };
            var tySeries = new LineSeries { Title = "Ty(s)", Color = OxyColors.Red, StrokeThickness = 2 };
            var normSeries = new LineSeries { Title = "|T(s)|", Color = OxyColors.DarkGreen, StrokeThickness = 2, LineStyle = LineStyle.Dash };

            for (var i = 0; i <= sampleCount; i++)
            {
                var s = i / (double)sampleCount * TotalLength;
                var tVec = GetDerivative1Value(s);
                var norm = Math.Sqrt(tVec.X * tVec.X + tVec.Y * tVec.Y);

                txSeries.Points.Add(new DataPoint(s, tVec.X));
                tySeries.Points.Add(new DataPoint(s, tVec.Y));
                normSeries.Points.Add(new DataPoint(s, norm));
            }

            model.Series.Add(txSeries);
            model.Series.Add(tySeries);
            model.Series.Add(normSeries);

            return RenderPlotToImage(model);
        }

        /// <summary>
        /// Plots the curvature-vector components Ax(s), Ay(s) and |A(s)| = kappa(s)
        /// versus the arc length [1/curve-units] — GetDerivative2Value under the
        /// arc-length parameterization.
        /// </summary>
        public Image<Rgba32> PlotCurveAccelerationVsLength(int sampleCount = 2049)
        {
            if (sampleCount < 2)
                throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var model = new PlotModel
            {
                Title = "Acceleration Components vs Arc Length",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Arc Length (s)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Acceleration Components" });

            var axSeries = new LineSeries { Title = "Ax(s)", Color = OxyColors.Blue, StrokeThickness = 2 };
            var aySeries = new LineSeries { Title = "Ay(s)", Color = OxyColors.Red, StrokeThickness = 2 };
            var normSeries = new LineSeries { Title = "|A(s)|", Color = OxyColors.DarkGreen, StrokeThickness = 2, LineStyle = LineStyle.Dash };

            for (var i = 0; i <= sampleCount; i++)
            {
                var s = i / (double)sampleCount * TotalLength;
                var aVec = GetDerivative2Value(s);
                var norm = Math.Sqrt(aVec.X * aVec.X + aVec.Y * aVec.Y);

                axSeries.Points.Add(new DataPoint(s, aVec.X));
                aySeries.Points.Add(new DataPoint(s, aVec.Y));
                normSeries.Points.Add(new DataPoint(s, norm));
            }

            model.Series.Add(axSeries);
            model.Series.Add(aySeries);
            model.Series.Add(normSeries);

            return RenderPlotToImage(model);
        }

        /// <summary>
        /// Plots the signed curvature kappa(s) [1/curve-units] versus the arc length.
        /// </summary>
        public Image<Rgba32> PlotCurveCurvatureVsLength(int sampleCount = 2049)
        {
            if (sampleCount < 2)
                throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var model = new PlotModel
            {
                Title = "Curvature vs Arc Length",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Arc Length (s)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Curvature κ(s)" });

            var series = new LineSeries { Color = OxyColors.Blue, StrokeThickness = 2 };

            for (var i = 0; i <= sampleCount; i++)
            {
                var s = i / (double)sampleCount * TotalLength;

                var k = GetCurvature(s);
                series.Points.Add(new DataPoint(s, k));
            }

            model.Series.Add(series);
            return RenderPlotToImage(model);
        }

        /// <summary>
        /// Plots the arc-length bending-energy density e(s) = kappa(s)^2
        /// [1/curve-unit^2]. Under the arc-length parameterization dE/ds = kappa^2
        /// exactly (the parameter-based density kappa^2*sigma reduces to kappa^2 when
        /// the parameter IS s).
        /// </summary>
        public Image<Rgba32> PlotCurveEnergyDensityVsLength(int sampleCount = 2049)
        {
            if (sampleCount < 2)
                throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var model = new PlotModel
            {
                Title = "Energy Density vs Arc Length",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Arc Length (s)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Energy Density e(s)" });

            var series = new LineSeries { Color = OxyColors.Red, StrokeThickness = 2 };

            var totalLength = TotalLength;
            for (var i = 0; i <= sampleCount; i++)
            {
                var s = i / (double)sampleCount * totalLength;
                var k = GetCurvature(s);
                var e = k * k; // simple elastic bending energy density ∝ κ²
                series.Points.Add(new DataPoint(s, e));
            }

            model.Series.Add(series);
            return RenderPlotToImage(model);
        }

        /// <summary>
        /// Plots the cumulative bending energy E(s) = Integral_0^s kappa^2 dsigma,
        /// computed by TRAPEZOIDAL quadrature on the uniform sample grid (O(h^2)
        /// accurate; the endpoint value approximates the exact aggregate Energy). The
        /// initial prevE = 0 is harmless: the first interval has ds = 0.
        /// </summary>
        public Image<Rgba32> PlotCurveEnergyVsLength(int sampleCount = 2049)
        {
            if (sampleCount < 2)
                throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var model = new PlotModel
            {
                Title = "Cumulative Energy vs Arc Length",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Arc Length (s)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Cumulative Energy E(s)" });

            var series = new LineSeries { Color = OxyColors.DarkGreen, StrokeThickness = 2 };

            var cumulativeEnergy = 0d;
            var prevS = 0d;
            var prevE = 0d;

            for (var i = 0; i <= sampleCount; i++)
            {
                var s = i / (double)sampleCount * TotalLength;
                var k = GetCurvature(s);
                var e = k * k; // energy density
                var ds = s - prevS;
                cumulativeEnergy += 0.5 * (e + prevE) * ds; // trapezoidal integration

                series.Points.Add(new DataPoint(s, cumulativeEnergy));

                prevS = s;
                prevE = e;
            }

            model.Series.Add(series);
            return RenderPlotToImage(model);
        }

        /// <summary>
        /// Saves the six geometric plots (§27) as PNG files into the directory
        /// <paramref name="filePath"/> (which must already exist). Encoder settings:
        /// no compression, transparent-color mode Preserve, RGB with alpha.
        /// </summary>
        public void PlotCurveMetrics(string filePath, int sampleCount = 2049)
        {
            var encoder = new PngEncoder()
            {
                CompressionLevel = PngCompressionLevel.NoCompression,
                TransparentColorMode = TransparentColorMode.Preserve,
                ColorType = PngColorType.RgbWithAlpha
            };

            PlotCurvePositionVsLength(sampleCount).SaveAsPng(
                Path.Combine(filePath, "Curve Position vs arclength.png"),
                encoder
            );

            PlotCurveTangentVsLength(sampleCount).SaveAsPng(
                Path.Combine(filePath, "Curve Tangent vs arclength.png"),
                encoder
            );

            PlotCurveAccelerationVsLength(sampleCount).SaveAsPng(
                Path.Combine(filePath, "Curve Acceleration vs arclength.png"),
                encoder
            );

            PlotCurveCurvatureVsLength(sampleCount).SaveAsPng(
                Path.Combine(filePath, "Curve Curvature vs arclength.png"),
                encoder
            );

            PlotCurveEnergyDensityVsLength(sampleCount).SaveAsPng(
                Path.Combine(filePath, "Curve Energy Density vs arclength.png"),
                encoder
            );

            PlotCurveEnergyVsLength(sampleCount).SaveAsPng(
                Path.Combine(filePath, "Curve Energy vs arclength.png"),
                encoder
            );
        }

        // =========================================================================================
        // §28. PHYSICAL PLOTS VS TIME AND DISTANCE
        //
        //  Same rendering pattern with the PHYSICAL quantities of §11-§18: time plots
        //  sample t uniformly over [0, PhysicalTotalTime]; distance plots sample d
        //  uniformly over [0, PhysicalTotalLength]. All units SI (m, s). Under the
        //  constant-speed model the two abscissae are proportional (d = v*t), so the
        //  figure families are horizontally rescaled copies of each other.
        //
        //  NOTE (consistency): the flight-envelope plots compute the lateral acceleration
        //  inline as v^2 * kappa (SIGNED), whereas the dedicated lateral-acceleration
        //  plots show the MAGNITUDE |v^2 * kappa| — the two figure families differ in
        //  sign structure. The envelope bank angle duplicates the formula of
        //  GetPhysicalBankAngleAt*.
        // =========================================================================================

        /// <summary>
        /// Plots the physical position components X(t), Y(t) and |r(t)| [m] versus time;
        /// the title reports the constant speed.
        /// </summary>
        public Image<Rgba32> PlotPhysicalPositionVsTime(int sampleCount = 2049)
        {
            if (sampleCount < 2) throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var totalTime = PhysicalTotalTime;
            var model = new PlotModel
            {
                Title = $"UAV Position vs Time (v = {PhysicalSpeed:F2} m/s)",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Time (s)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Position (m)" });

            var xSeries = new LineSeries { Title = "X(t)", Color = OxyColors.Blue, StrokeThickness = 2 };
            var ySeries = new LineSeries { Title = "Y(t)", Color = OxyColors.Red, StrokeThickness = 2 };
            var normSeries = new LineSeries { Title = "|r(t)|", Color = OxyColors.DarkGreen, StrokeThickness = 2, LineStyle = LineStyle.Dash };

            for (var i = 0; i <= sampleCount; i++)
            {
                var t = i / (double)sampleCount * totalTime;    // uniform time sample
                var pos = GetPhysicalPositionAtTime(t);
                var norm = Math.Sqrt(pos.X * pos.X + pos.Y * pos.Y);

                xSeries.Points.Add(new DataPoint(t, pos.X));
                ySeries.Points.Add(new DataPoint(t, pos.Y));
                normSeries.Points.Add(new DataPoint(t, norm));
            }

            model.Series.Add(xSeries);
            model.Series.Add(ySeries);
            model.Series.Add(normSeries);

            return RenderPlotToImage(model);
        }

        /// <summary>
        /// Plot physical X, Y, and |r| vs physical distance.
        /// </summary>
        public Image<Rgba32> PlotPhysicalPositionVsDistance(int sampleCount = 2049)
        {
            if (sampleCount < 2) throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var totalDistance = PhysicalTotalLength;
            var model = new PlotModel
            {
                Title = "Physical Position Components vs Distance",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Distance (m)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Position (m)" });

            var xSeries = new LineSeries { Title = "X(s)", Color = OxyColors.Blue, StrokeThickness = 2 };
            var ySeries = new LineSeries { Title = "Y(s)", Color = OxyColors.Red, StrokeThickness = 2 };
            var normSeries = new LineSeries { Title = "|r(s)|", Color = OxyColors.DarkGreen, LineStyle = LineStyle.Dash, StrokeThickness = 2 };

            for (var i = 0; i <= sampleCount; i++)
            {
                var d = i / (double)sampleCount * totalDistance;    // uniform distance sample
                var pos = GetPhysicalPositionAtDistance(d);
                var norm = Math.Sqrt(pos.X * pos.X + pos.Y * pos.Y);

                xSeries.Points.Add(new DataPoint(d, pos.X));
                ySeries.Points.Add(new DataPoint(d, pos.Y));
                normSeries.Points.Add(new DataPoint(d, norm));
            }

            model.Series.Add(xSeries);
            model.Series.Add(ySeries);
            model.Series.Add(normSeries);

            return RenderPlotToImage(model);
        }


        /// <summary>
        /// Plots the physical velocity components Vx(t), Vy(t) and |v(t)| = v (dashed)
        /// versus time. |v| is constant under the constant-speed model — the dashed
        /// series is a visual sanity check.
        /// </summary>
        public Image<Rgba32> PlotPhysicalVelocityVsTime(int sampleCount = 2049)
        {
            if (sampleCount < 2) throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var totalTime = PhysicalTotalTime;
            var model = new PlotModel
            {
                Title = $"UAV Velocity Components vs Time (v = {PhysicalSpeed:F2} m/s)",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Time (s)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Velocity (m/s)" });

            var vxSeries = new LineSeries { Title = "Vx(t)", Color = OxyColors.Blue, StrokeThickness = 2 };
            var vySeries = new LineSeries { Title = "Vy(t)", Color = OxyColors.Red, StrokeThickness = 2 };
            var normSeries = new LineSeries { Title = "|v(t)|", Color = OxyColors.DarkGreen, StrokeThickness = 2, LineStyle = LineStyle.Dash };

            for (var i = 0; i <= sampleCount; i++)
            {
                var t = i / (double)sampleCount * totalTime;
                var vel = GetPhysicalVelocityAtTime(t);
                var norm = Math.Sqrt(vel.X * vel.X + vel.Y * vel.Y);

                vxSeries.Points.Add(new DataPoint(t, vel.X));
                vySeries.Points.Add(new DataPoint(t, vel.Y));
                normSeries.Points.Add(new DataPoint(t, norm));
            }

            model.Series.Add(vxSeries);
            model.Series.Add(vySeries);
            model.Series.Add(normSeries);

            return RenderPlotToImage(model);
        }

        /// <summary>
        /// Plot physical velocity components vs physical distance.
        /// </summary>
        /// <remarks>
        /// The velocity at distance d is obtained via the equivalent time d/PhysicalSpeed
        /// (identical under the constant-speed model; GetPhysicalVelocityAtDistance
        /// would be the direct call). NOTE: the `geo` variable below is computed but
        /// NEVER USED — dead evaluation retained verbatim from the source.
        /// </remarks>
        public Image<Rgba32> PlotPhysicalVelocityVsDistance(int sampleCount = 2049)
        {
            if (sampleCount < 2)
                throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var totalDistance = PhysicalTotalLength;
            var model = new PlotModel
            {
                Title = "Physical Velocity Components vs Distance",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Distance (m)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Velocity (m/s)" });

            var vxSeries = new LineSeries { Title = "Vx(s)", Color = OxyColors.Blue, StrokeThickness = 2 };
            var vySeries = new LineSeries { Title = "Vy(s)", Color = OxyColors.Red, StrokeThickness = 2 };
            var normSeries = new LineSeries { Title = "|v(s)|", Color = OxyColors.DarkGreen, LineStyle = LineStyle.Dash, StrokeThickness = 2 };

            for (var i = 0; i <= sampleCount; i++)
            {
                var d = i / (double)sampleCount * totalDistance;
                var geo = GetPhysicalGeometryAtPhysicalDistance(d);
                var vel = GetPhysicalVelocityAtTime(d / PhysicalSpeed);
                var norm = Math.Sqrt(vel.X * vel.X + vel.Y * vel.Y);

                vxSeries.Points.Add(new DataPoint(d, vel.X));
                vySeries.Points.Add(new DataPoint(d, vel.Y));
                normSeries.Points.Add(new DataPoint(d, norm));
            }

            model.Series.Add(vxSeries);
            model.Series.Add(vySeries);
            model.Series.Add(normSeries);

            return RenderPlotToImage(model);
        }


        /// <summary>
        /// Plots the physical acceleration components Ax(t), Ay(t) and |a(t)| = v^2*|kappa|
        /// [m/s^2] versus time.
        /// </summary>
        public Image<Rgba32> PlotPhysicalAccelerationVsTime(int sampleCount = 2049)
        {
            if (sampleCount < 2) throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var totalTime = PhysicalTotalTime;
            var model = new PlotModel
            {
                Title = $"UAV Acceleration Components vs Time (v = {PhysicalSpeed:F2} m/s)",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Time (s)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Acceleration (m/s²)" });

            var axSeries = new LineSeries { Title = "Ax(t)", Color = OxyColors.Blue, StrokeThickness = 2 };
            var aySeries = new LineSeries { Title = "Ay(t)", Color = OxyColors.Red, StrokeThickness = 2 };
            var normSeries = new LineSeries { Title = "|a(t)|", Color = OxyColors.DarkGreen, StrokeThickness = 2, LineStyle = LineStyle.Dash };

            for (var i = 0; i <= sampleCount; i++)
            {
                var t = i / (double)sampleCount * totalTime;
                var acc = GetPhysicalAccelerationAtTime(t);
                var norm = Math.Sqrt(acc.X * acc.X + acc.Y * acc.Y);

                axSeries.Points.Add(new DataPoint(t, acc.X));
                aySeries.Points.Add(new DataPoint(t, acc.Y));
                normSeries.Points.Add(new DataPoint(t, norm));
            }

            model.Series.Add(axSeries);
            model.Series.Add(aySeries);
            model.Series.Add(normSeries);

            return RenderPlotToImage(model);
        }

        /// <summary>
        /// Plot physical acceleration components vs physical distance.
        /// </summary>
        public Image<Rgba32> PlotPhysicalAccelerationVsDistance(int sampleCount = 2049)
        {
            if (sampleCount < 2)
                throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var totalDistance = PhysicalTotalLength;
            var model = new PlotModel
            {
                Title = "Physical Acceleration Components vs Distance",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Distance (m)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Acceleration (m/s²)" });

            var axSeries = new LineSeries { Title = "Ax(s)", Color = OxyColors.Blue, StrokeThickness = 2 };
            var aySeries = new LineSeries { Title = "Ay(s)", Color = OxyColors.Red, StrokeThickness = 2 };
            var normSeries = new LineSeries { Title = "|a(s)|", Color = OxyColors.DarkGreen, LineStyle = LineStyle.Dash, StrokeThickness = 2 };

            for (var i = 0; i <= sampleCount; i++)
            {
                var d = i / (double)sampleCount * totalDistance;
                var acc = GetPhysicalAccelerationAtDistance(d);
                var norm = Math.Sqrt(acc.X * acc.X + acc.Y * acc.Y);

                axSeries.Points.Add(new DataPoint(d, acc.X));
                aySeries.Points.Add(new DataPoint(d, acc.Y));
                normSeries.Points.Add(new DataPoint(d, norm));
            }

            model.Series.Add(axSeries);
            model.Series.Add(aySeries);
            model.Series.Add(normSeries);

            return RenderPlotToImage(model);
        }


        /// <summary>
        /// Plot the physical lateral (centripetal) acceleration magnitude [m/s²]
        /// versus physical time [s], using the GetPhysicalLateralAccelerationAtPhysicalTime()
        /// method for computation.
        /// </summary>
        /// <remarks>(The accessor name in the summary above is inexact; the code calls
        /// GetPhysicalLateralAccelerationAtTime — the magnitude |v²*kappa|.)</remarks>
        public Image<Rgba32> PlotPhysicalLateralAccelerationVsTime(int sampleCount = 2049)
        {
            if (sampleCount < 2)
                throw new ArgumentOutOfRangeException(nameof(sampleCount));

            // Determine total physical time (already set when PhysicalSpeed and PhysicalLengthScale are defined)
            var totalTime = PhysicalTotalTime;

            var model = new PlotModel
            {
                Title = $"Physical Lateral Acceleration vs Time (v = {PhysicalSpeed:F2} m/s)",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Title = "Time (s)"
            });

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "Lateral Acceleration (m/s²)"
            });

            var series = new LineSeries
            {
                Title = "a_lat(t) = v²·κ(t)",
                Color = OxyColors.Purple,
                StrokeThickness = 2
            };

            for (var i = 0; i <= sampleCount; i++)
            {
                var t = i / (double)sampleCount * totalTime;

                // Use the dedicated method for consistency and maintainability
                var aLat = GetPhysicalLateralAccelerationAtTime(t);

                series.Points.Add(new DataPoint(t, aLat));
            }

            model.Series.Add(series);

            return RenderPlotToImage(model);
        }

        /// <summary>
        /// Plots the lateral (centripetal) acceleration magnitude |v²*kappa| [m/s²]
        /// versus physical distance [m].
        /// </summary>
        public Image<Rgba32> PlotPhysicalLateralAccelerationVsDistance(int sampleCount = 2049)
        {
            if (sampleCount < 2)
                throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var totalDistance = PhysicalTotalLength;
            var model = new PlotModel
            {
                Title = "Lateral (Centripetal) Acceleration vs Physical Distance",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Distance (m)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Lateral Accel (m/s²)" });

            var series = new LineSeries { Color = OxyColors.Purple, StrokeThickness = 2 };

            for (var i = 0; i <= sampleCount; i++)
            {
                var d = i / (double)sampleCount * totalDistance;
                var aLat = GetPhysicalLateralAccelerationAtDistance(d);
                series.Points.Add(new DataPoint(d, aLat));
            }

            model.Series.Add(series);
            return RenderPlotToImage(model);
        }


        /// <summary>
        /// Plot physical curvature (1/m) vs physical distance.
        /// </summary>
        public Image<Rgba32> PlotPhysicalCurvatureVsDistance(int sampleCount = 2049)
        {
            if (sampleCount < 2) throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var totalDistance = PhysicalTotalLength;
            var model = new PlotModel
            {
                Title = "Physical Curvature vs Distance",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Distance (m)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Curvature (1/m)" });

            var series = new LineSeries { Title = "κ(s)", Color = OxyColors.Purple, StrokeThickness = 2 };

            for (var i = 0; i <= sampleCount; i++)
            {
                var d = i / (double)sampleCount * totalDistance;
                var kappa = GetPhysicalCurvatureAtDistance(d);
                series.Points.Add(new DataPoint(d, kappa));
            }

            model.Series.Add(series);
            return RenderPlotToImage(model);
        }

        /// <summary>
        /// Plot physical curvature (1/m) vs physical time.
        /// </summary>
        public Image<Rgba32> PlotPhysicalCurvatureVsTime(int sampleCount = 2049)
        {
            if (sampleCount < 2) throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var totalTime = PhysicalTotalTime;
            var model = new PlotModel
            {
                Title = "Physical Curvature vs Time",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Time (s)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Curvature (1/m)" });

            var series = new LineSeries { Title = "κ(t)", Color = OxyColors.Purple, StrokeThickness = 2 };

            for (var i = 0; i <= sampleCount; i++)
            {
                var t = i / (double)sampleCount * totalTime;
                var kappa = GetPhysicalCurvatureAtTime(t);
                series.Points.Add(new DataPoint(t, kappa));
            }

            model.Series.Add(series);
            return RenderPlotToImage(model);
        }


        /// <summary>
        /// Plot required bank angle (deg) vs physical time (s).
        /// </summary>
        /// <remarks>Computed via GetPhysicalBankAngleAtTime (radians) and converted to
        /// degrees for plotting.</remarks>
        public Image<Rgba32> PlotPhysicalBankAngleVsTime(int sampleCount = 2049)
        {
            if (sampleCount < 2) throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var totalTime = PhysicalTotalTime;
            var model = new PlotModel
            {
                Title = "Required Bank Angle vs Time",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Time (s)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Bank Angle (deg)" });

            var series = new LineSeries { Title = "φ(t)", Color = OxyColors.SteelBlue, StrokeThickness = 2 };

            for (var i = 0; i <= sampleCount; i++)
            {
                var t = i / (double)sampleCount * totalTime;
                var phiRad = GetPhysicalBankAngleAtTime(t);
                series.Points.Add(new DataPoint(t, phiRad * 180.0 / Math.PI));
            }

            model.Series.Add(series);
            return RenderPlotToImage(model);
        }

        /// <summary>
        /// Plot required bank angle (deg) vs physical distance (m).
        /// </summary>
        public Image<Rgba32> PlotPhysicalBankAngleVsDistance(int sampleCount = 2049)
        {
            if (sampleCount < 2) throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var totalDistance = PhysicalTotalLength;
            var model = new PlotModel
            {
                Title = "Required Bank Angle vs Distance",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Distance (m)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Bank Angle (deg)" });

            var series = new LineSeries { Title = "φ(s)", Color = OxyColors.SteelBlue, StrokeThickness = 2 };

            for (var i = 0; i <= sampleCount; i++)
            {
                var d = i / (double)sampleCount * totalDistance;
                var phiRad = GetPhysicalBankAngleAtDistance(d);
                series.Points.Add(new DataPoint(d, phiRad * 180.0 / Math.PI));
            }

            model.Series.Add(series);
            return RenderPlotToImage(model);
        }


        /// <summary>
        /// Plot turn radius (m) vs physical time (s).
        /// </summary>
        /// <remarks>R = 1/|kappa_phys|; straight portions plot as +Infinity (OxyPlot
        /// breaks the line there).</remarks>
        public Image<Rgba32> PlotPhysicalTurnRadiusVsTime(int sampleCount = 2049)
        {
            if (sampleCount < 2) throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var totalTime = PhysicalTotalTime;
            var model = new PlotModel
            {
                Title = "Turn Radius vs Time",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Time (s)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Turn Radius (m)" });

            var series = new LineSeries { Title = "R(t)", Color = OxyColors.DarkOrange, StrokeThickness = 2 };

            for (var i = 0; i <= sampleCount; i++)
            {
                var t = i / (double)sampleCount * totalTime;
                var R = GetPhysicalTurnRadiusAtTime(t);
                series.Points.Add(new DataPoint(t, R));
            }

            model.Series.Add(series);
            return RenderPlotToImage(model);
        }

        /// <summary>
        /// Plot turn radius (m) vs physical distance (m).
        /// </summary>
        public Image<Rgba32> PlotPhysicalTurnRadiusVsDistance(int sampleCount = 2049)
        {
            if (sampleCount < 2) throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var totalDistance = PhysicalTotalLength;
            var model = new PlotModel
            {
                Title = "Turn Radius vs Distance",
                Background = OxyColors.White
            };

            model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Distance (m)" });
            model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Turn Radius (m)" });

            var series = new LineSeries { Title = "R(s)", Color = OxyColors.DarkOrange, StrokeThickness = 2 };

            for (var i = 0; i <= sampleCount; i++)
            {
                var d = i / (double)sampleCount * totalDistance;
                var R = GetPhysicalTurnRadiusAtDistance(d);
                series.Points.Add(new DataPoint(d, R));
            }

            model.Series.Add(series);
            return RenderPlotToImage(model);
        }


        /// <summary>
        /// Plot curvature (1/m), lateral acceleration (m/s²), and bank angle (°) versus physical time (s).
        /// </summary>
        /// <remarks>
        /// Multi-axis figure: curvature on the LEFT axis (purple), lateral acceleration
        /// on the RIGHT axis (red, full height), bank angle on a SECOND right axis
        /// occupying the upper half of the right side (StartPosition 0, EndPosition 0.5 —
        /// OxyPlot fractional axis stacking; blue, dashed series). The lateral
        /// acceleration and bank angle are computed INLINE here (a_lat = v²*κ is SIGNED,
        /// unlike the magnitude shown by the dedicated lateral-acceleration plot; the
        /// bank formula duplicates GetPhysicalBankAngleAt*).
        /// </remarks>
        public Image<Rgba32> PlotPhysicalFlightEnvelopeVsTime(int sampleCount = 2049)
        {
            if (sampleCount < 2)
                throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var totalTime = PhysicalTotalTime;
            const double g = 9.80665;

            var model = new PlotModel
            {
                Title = "UAV Flight Envelope vs Time",
                Background = OxyColors.White
            };

            // --- Axes ---
            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Title = "Time (s)",
                Key = "TimeAxis"
            });

            // Curvature axis (left)
            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "Curvature (1/m)",
                Key = "CurvatureAxis",
                AxislineColor = OxyColors.Purple,
                TextColor = OxyColors.Purple,
                TitleColor = OxyColors.Purple
            });

            // Lateral acceleration axis (right)
            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Right,
                Title = "Lateral Accel (m/s²)",
                Key = "AccelAxis",
                AxislineColor = OxyColors.Red,
                TextColor = OxyColors.Red,
                TitleColor = OxyColors.Red
            });

            // Secondary right axis for bank angle
            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Right,
                StartPosition = 0,
                EndPosition = 0.5,
                Title = "Bank Angle (°)",
                Key = "BankAxis",
                AxislineColor = OxyColors.Blue,
                TextColor = OxyColors.Blue,
                TitleColor = OxyColors.Blue
            });

            // --- Data series ---
            var curvatureSeries = new LineSeries
            {
                Title = "κ(t)",
                Color = OxyColors.Purple,
                StrokeThickness = 2,
                YAxisKey = "CurvatureAxis"
            };

            var accelSeries = new LineSeries
            {
                Title = "a_lat(t)",
                Color = OxyColors.Red,
                StrokeThickness = 2,
                YAxisKey = "AccelAxis"
            };

            var bankSeries = new LineSeries
            {
                Title = "φ(t)",
                Color = OxyColors.Blue,
                StrokeThickness = 2,
                LineStyle = LineStyle.Dash,
                YAxisKey = "BankAxis"
            };

            for (var i = 0; i <= sampleCount; i++)
            {
                var t = i / (double)sampleCount * totalTime;

                var kappa = GetPhysicalCurvatureAtTime(t);
                var aLat = PhysicalSpeed * PhysicalSpeed * kappa;
                var phi = Math.Atan(aLat / g) * 180.0 / Math.PI;

                curvatureSeries.Points.Add(new DataPoint(t, kappa));
                accelSeries.Points.Add(new DataPoint(t, aLat));
                bankSeries.Points.Add(new DataPoint(t, phi));
            }

            model.Series.Add(curvatureSeries);
            model.Series.Add(accelSeries);
            model.Series.Add(bankSeries);

            return RenderPlotToImage(model);
        }

        /// <summary>
        /// Plot curvature (1/m), lateral acceleration (m/s²), and bank angle (°) versus physical distance (m).
        /// </summary>
        /// <remarks>Distance-domain twin of <see cref="PlotPhysicalFlightEnvelopeVsTime"/>
        /// (identical axis layout and inline formulas).</remarks>
        public Image<Rgba32> PlotPhysicalFlightEnvelopeVsDistance(int sampleCount = 2049)
        {
            if (sampleCount < 2)
                throw new ArgumentOutOfRangeException(nameof(sampleCount));

            var totalDistance = PhysicalTotalLength;
            const double g = 9.80665;

            var model = new PlotModel
            {
                Title = "UAV Flight Envelope vs Distance",
                Background = OxyColors.White
            };

            // --- Axes ---
            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Title = "Distance (m)",
                Key = "DistanceAxis"
            });

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "Curvature (1/m)",
                Key = "CurvatureAxis",
                AxislineColor = OxyColors.Purple,
                TextColor = OxyColors.Purple,
                TitleColor = OxyColors.Purple
            });

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Right,
                Title = "Lateral Accel (m/s²)",
                Key = "AccelAxis",
                AxislineColor = OxyColors.Red,
                TextColor = OxyColors.Red,
                TitleColor = OxyColors.Red
            });

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Right,
                StartPosition = 0,
                EndPosition = 0.5,
                Title = "Bank Angle (°)",
                Key = "BankAxis",
                AxislineColor = OxyColors.Blue,
                TextColor = OxyColors.Blue,
                TitleColor = OxyColors.Blue
            });

            // --- Data series ---
            var curvatureSeries = new LineSeries
            {
                Title = "κ(s)",
                Color = OxyColors.Purple,
                StrokeThickness = 2,
                YAxisKey = "CurvatureAxis"
            };

            var accelSeries = new LineSeries
            {
                Title = "a_lat(s)",
                Color = OxyColors.Red,
                StrokeThickness = 2,
                YAxisKey = "AccelAxis"
            };

            var bankSeries = new LineSeries
            {
                Title = "φ(s)",
                Color = OxyColors.Blue,
                StrokeThickness = 2,
                LineStyle = LineStyle.Dash,
                YAxisKey = "BankAxis"
            };

            for (var i = 0; i <= sampleCount; i++)
            {
                var d = i / (double)sampleCount * totalDistance;

                var kappa = GetPhysicalCurvatureAtDistance(d);
                var aLat = PhysicalSpeed * PhysicalSpeed * kappa;
                var phi = Math.Atan(aLat / g) * 180.0 / Math.PI;

                curvatureSeries.Points.Add(new DataPoint(d, kappa));
                accelSeries.Points.Add(new DataPoint(d, aLat));
                bankSeries.Points.Add(new DataPoint(d, phi));
            }

            model.Series.Add(curvatureSeries);
            model.Series.Add(accelSeries);
            model.Series.Add(bankSeries);

            return RenderPlotToImage(model);
        }


        /// <summary>
        /// Saves the six physical vs-time plots as PNG files into the directory
        /// <paramref name="filePath"/> (which must already exist); encoder settings as in
        /// <see cref="PlotCurveMetrics"/>.
        /// </summary>
        public void PlotPhysicalMetricsVsTime(string filePath, int sampleCount = 2049)
        {
            var encoder = new PngEncoder()
            {
                CompressionLevel = PngCompressionLevel.NoCompression,
                TransparentColorMode = TransparentColorMode.Preserve,
                ColorType = PngColorType.RgbWithAlpha
            };

            PlotPhysicalPositionVsTime(sampleCount).SaveAsPng(
                Path.Combine(filePath, "Physical Position vs time.png"),
                encoder
            );

            PlotPhysicalVelocityVsTime(sampleCount).SaveAsPng(
                Path.Combine(filePath, "Physical Velocity vs time.png"),
                encoder
            );

            PlotPhysicalAccelerationVsTime(sampleCount).SaveAsPng(
                Path.Combine(filePath, "Physical Acceleration vs time.png"),
                encoder
            );

            PlotPhysicalLateralAccelerationVsTime(sampleCount).SaveAsPng(
                Path.Combine(filePath, "Physical Lateral Acceleration vs time.png"),
                encoder
            );

            PlotPhysicalCurvatureVsTime(sampleCount).SaveAsPng(
                Path.Combine(filePath, "Physical Curvature vs time.png"),
                encoder
            );

            PlotPhysicalFlightEnvelopeVsTime(sampleCount).SaveAsPng(
                Path.Combine(filePath, "Physical Flight Envelope vs time.png"),
                encoder
            );
        }

        /// <summary>
        /// Saves the six physical vs-distance plots as PNG files into the directory
        /// <paramref name="filePath"/> (which must already exist); encoder settings as in
        /// <see cref="PlotCurveMetrics"/>.
        /// </summary>
        public void PlotPhysicalMetricsVsDistance(string filePath, int sampleCount = 2049)
        {
            var encoder = new PngEncoder()
            {
                CompressionLevel = PngCompressionLevel.NoCompression,
                TransparentColorMode = TransparentColorMode.Preserve,
                ColorType = PngColorType.RgbWithAlpha
            };

            PlotPhysicalPositionVsDistance(sampleCount).SaveAsPng(
                Path.Combine(filePath, "Physical Position vs distance.png"),
                encoder
            );

            PlotPhysicalVelocityVsDistance(sampleCount).SaveAsPng(
                Path.Combine(filePath, "Physical Velocity vs distance.png"),
                encoder
            );

            PlotPhysicalAccelerationVsDistance(sampleCount).SaveAsPng(
                Path.Combine(filePath, "Physical Acceleration vs distance.png"),
                encoder
            );

            PlotPhysicalLateralAccelerationVsDistance(sampleCount).SaveAsPng(
                Path.Combine(filePath, "Physical Lateral Acceleration vs distance.png"),
                encoder
            );

            PlotPhysicalCurvatureVsDistance(sampleCount).SaveAsPng(
                Path.Combine(filePath, "Physical Curvature vs distance.png"),
                encoder
            );

            PlotPhysicalFlightEnvelopeVsDistance(sampleCount).SaveAsPng(
                Path.Combine(filePath, "Physical Flight Envelope vs distance.png"),
                encoder
            );
        }

        // =========================================================================================
        // §29. FLIGHT ENVELOPE TABLE
        //
        //  Coordinated-turn flight mechanics for a given constant speed v and lateral
        //  load-factor limit n_max, tabulated over a curvature grid:
        //      a_lat   = v^2 * kappa                            (signed centripetal accel.)
        //      R       = 1 / |kappa|                            (turn radius)
        //      phi     = atan(a_lat / g)                        (bank angle; g = 9.80665)
        //      n       = 1/cos(phi) = sqrt(1 + (a_lat/g)^2)     (load factor)
        //      psi_dot = v * kappa                              (yaw / heading rate)
        //      T       = 2*pi / |psi_dot|                       (turn period)
        //  The g-limit constraint v^2 * kappa <= n_max * g yields the recommended
        //  curvature bound kappa* = n_max * g / v^2 and the minimum turn radius
        //  R_min = v^2 / (n_max * g). The generator uses NO instance state — it is a
        //  pure function of its arguments (kept as an instance method).
        // =========================================================================================

        /// <summary>
        /// One row in the flight-envelope table (for a given curvature κ).
        /// </summary>
        /// <remarks>Mutable POCO; LateralAcceleration, BankAngleDeg and YawRate are
        /// SIGNED (they carry the sign of kappa), TurnRadius and TurnPeriod use |kappa|,
        /// and LoadFactor is the coordinated-turn load factor 1/cos(phi) >= 1.</remarks>
        public sealed class FlightEnvelopeRow
        {
            public double Curvature { get; set; }            // 1/m

            public double TurnRadius { get; set; }           // m (1/|κ|)

            public double LateralAcceleration { get; set; }  // m/s^2 (v^2 * κ)

            public double BankAngleDeg { get; set; }         // degrees (atan(a_lat / g))

            public double LoadFactor { get; set; }           // g (dimensionless)

            public double YawRate { get; set; }              // rad/s (v * κ)

            public double TurnPeriod { get; set; }           // s (2π / yawRate) or +Inf if yawRate==0
        }

        /// <summary>
        /// Generate a flight-envelope table for the provided speed and g-limit.
        /// Returns: (rows, recommendedMaxCurvature, minTurnRadius)
        /// - rows: one FlightEnvelopeRow per curvature value
        /// - recommendedMaxCurvature: curvature limit (1/m) derived from maxLateralG
        /// - minTurnRadius: corresponding minimum turn radius (m)
        /// </summary>
        /// <remarks>
        /// Pure tabulation of coordinated-turn formulas (no curve state is used). The
        /// default curvature grid {0.005 .. 0.05} 1/m corresponds to turn radii
        /// 200 m .. 20 m. Example: v = 20 m/s, n_max = 2 g gives
        /// kappa* = 2*9.80665/400 ≈ 0.049 1/m, R_min ≈ 20.4 m.
        /// </remarks>
        public (List<FlightEnvelopeRow> Rows, double RecommendedMaxCurvature, double MinTurnRadius) GenerateFlightEnvelopeTable(double speed, double maxLateralG, IEnumerable<double>? curvatureValues = null)
        {
            if (!double.IsFinite(speed) || speed <= 0)
                throw new ArgumentOutOfRangeException(nameof(speed));

            if (!double.IsFinite(maxLateralG) || maxLateralG <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxLateralG));

            // Default representative curvature values (1/m) if none provided
            var defaultCurvatures = new double[] { 0.005, 0.01, 0.02, 0.03, 0.04, 0.05 };

            var curvList = (curvatureValues == null) ? defaultCurvatures : curvatureValues.ToArray();

            const double g = 9.80665; // m/s^2
            var aMax = maxLateralG * g;

            // Recommended maximum curvature so that v^2 * kappa <= aMax --> kappa <= aMax / v^2
            var recommendedMaxCurvature = aMax / (speed * speed);
            var minTurnRadius = recommendedMaxCurvature > 0.0 ? 1.0 / recommendedMaxCurvature : double.PositiveInfinity;

            var rows = new List<FlightEnvelopeRow>(curvList.Length);

            foreach (var k in curvList)
            {
                var absK = Math.Abs(k);
                var row = new FlightEnvelopeRow
                {
                    Curvature = k,
                    TurnRadius = absK > 0 ? 1.0 / absK : double.PositiveInfinity,
                    LateralAcceleration = speed * speed * k,
                    BankAngleDeg = Math.Atan((speed * speed * k) / g) * 180.0 / Math.PI,
                    LoadFactor = Math.Sqrt(1.0 + Math.Pow((speed * speed * k) / g, 2.0)),
                    YawRate = speed * k,
                    TurnPeriod = Math.Abs(speed * k) > 0.0 ? 2.0 * Math.PI / Math.Abs(speed * k) : double.PositiveInfinity
                };

                rows.Add(row);
            }

            return (rows, recommendedMaxCurvature, minTurnRadius);
        }

        // =========================================================================================
        // §30. ENUMERATION (IReadOnlyList<PhBezierCurve2D> SUPPORT)
        // =========================================================================================

        /// <summary>
        /// Enumerates the chain segments (IReadOnlyList&lt;PhBezierCurve2D&gt; support) —
        /// delegates directly to the underlying segment-list enumerator.
        /// </summary>
        public IEnumerator<PhBezierCurve2D> GetEnumerator()
            => _curveList.GetEnumerator();

        /// <summary>
        /// Non-generic enumeration support (delegates to the generic enumerator).
        /// </summary>
        IEnumerator IEnumerable.GetEnumerator()
            => GetEnumerator();
    }
}