// =============================================================================================
//  PhBezierCurveC2Cache2D.cs
// ---------------------------------------------------------------------------------------------
//  Memoization cache of C2 PH corner blends ("line-joining transitions"), keyed by the
//  interior corner angle, with JSON/GZip persistence.
//
//  ROLE IN THE PH PIPELINE
//  -----------------------
//  The expensive step of PH corner rounding is the Monte-Carlo construction in
//  PhBezierCurve2D.TryJoinLinesC2: per corner, up to 100 randomized trials, each running
//  the full C2 constraint pipeline (algebraic tangent projection + chord similarity +
//  Levenberg-Marquardt refit) with cusp/loop rejection. This class removes that cost
//  from the runtime path:
//
//    * A corner (two rays meeting at a vertex) is classified, up to a SIMILARITY
//      (rotation + uniform scale + translation), by the single scalar
//          alpha = interior corner angle in (0 deg, 360 deg),
//      measured CCW from leg 1 (vertex -> p1 side) to leg 2 (vertex -> p3 side).
//    * Blends can therefore be PRECOMPUTED once on an angular grid of canonical unit
//      corners and later retrieved by nearest-neighbor lookup + EXACT similarity
//      placement (PH curves are closed under similarities - PhBezierCurve2D §12).
//
//  CONSTRUCTION (§1)
//  -----------------
//  Canonical corner for angle alpha (identical to TryJoinLinesC2's parameterization):
//      vertex at the origin,
//      leg 1 from the vertex toward sideLength * (+x),
//      leg 2 from the vertex toward sideLength * (cos alpha, sin alpha),
//  blended by a C2 PH curve whose end tangents lie along the legs and whose end
//  accelerations (hence end curvatures) are zero.
//
//  GRID DESIGN: the loops implement a DMS (degrees : minutes : seconds) grid,
//      angle = d + m/60 + s/3600 degrees,   d = 1..180, m = 0..59, s = 0..59,
//  but the minute/second loops are COMMENTED OUT (m = s = 0), so the live grid is
//  1 degree over (0 deg, 180 deg] - 180 canonical Monte-Carlo solves.
//
//  REFLECTION SYMMETRY (halving the work): reflecting a corner across the x-axis (the
//  canonical leg-1 axis) maps the angle alpha to its x-mirror angle 2*pi - alpha, and
//  reflecting a PH curve is an EXACT PH operation (generator transform
//  (u, v, w) -> (u, -v, w) - PhBezierCurve2D §12.1). Hence only alpha in (0 deg,
//  180 deg] is constructed; the mirrored entries for (180 deg, 360 deg) are stored as
//  curve.ReflectOnX() under the mirrored angle. Net coverage: the full circle at
//  1-degree resolution, keys 1 deg .. 359 deg (the 180 deg reflection duplicates the
//  180 deg key and is silently skipped by TryAdd).
//
//  PERSISTENCE (§2)
//  ----------------
//  Only the GENERATOR data is serialized (angle + U/V/W Bernstein coefficient arrays +
//  P0 + S0); the derived polynomial/rational forms are NOT stored, because the
//  generator data fully and exactly determines the curve - the PhBezierCurve2D
//  constructor recomputes them by exact Bernstein arithmetic on load. Format:
//  Newtonsoft.JSON (indented), UTF-8, optional GZip (CompressionLevel.Optimal).
//
//  LOOKUP & PLACEMENT (§4)
//  -----------------------
//  GetNearestCurve(angle): normalize the query into [0, 2*pi), binary-search the sorted
//  radian keys, resolve neighbors by CIRCULAR distance min(|delta|, 2*pi - |delta|).
//  JoinLines(p1, p2, p3): the cached equivalent of the 3-point
//  PhBezierCurve2D.TryJoinLinesC2 - fetch the blend for the nearest grid angle of the
//  corner at vertex p2 and place it with the similarity (scale = shorter leg length,
//  rotation aligning +x with leg 1, translation onto the vertex). Unlike the uncached
//  version it cannot fail (a nearest entry always exists) and needs no quality gates
//  (the cached blends were cusp/loop-screened at construction, and similarities
//  preserve regularity).
//
//  ACCURACY (full analysis in the reference document)
//  --------------------------------------------------
//  Nearest-neighbor lookup introduces at most HALF THE GRID STEP of corner-angle error
//  (0.5 deg at the current 1-degree grid; 0.5 arc-second at the full DMS grid): the
//  placed blend's leg-2 end tangent deviates from the actual leg-2 direction by
//  |alpha_nearest - alpha|, while the vertex, the leg-1 tangent and the zero end
//  curvature remain exact. This is benign for chain consistency - the poly-curve
//  factories read the ACTUAL end data of the placed curve for the C2 joins - it is
//  purely a fidelity loss with respect to the requested corner.
//
//  FILE ORGANIZATION (the original member order was already grouped; nothing moved)
//  --------------------------------------------------------------------------------
//   §1  Static construction - Create
//   §2  Persistence - serialization DTOs, SaveGeneratorsToJson, FromJson, CreateOrRead
//        (+ preserved, commented-out LEGACY serialization variants)
//   §3  Instance state, properties, and private constructor
//   §4  Cached lookup and placement - GetNearestCurve, JoinLines
// =============================================================================================

using System.IO.Compression;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Bernstein;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.AffineMaps.Space2D;
using Newtonsoft.Json;

namespace GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier
{
    /// <summary>
    /// An immutable memoization cache of C2 PH corner blends keyed by interior corner
    /// angle, persistable as (optionally gzipped) JSON. Converts the per-corner
    /// Monte-Carlo construction of <c>PhBezierCurve2D.TryJoinLinesC2</c> into an
    /// O(log n) nearest-neighbor lookup plus an exact similarity placement, at the
    /// cost of a bounded angular quantization error (half the grid step).
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item><b>Coverage.</b> Corner angles 1° … 359° at 1° resolution: entries in
    /// (0°, 180°] are Monte-Carlo constructions; entries in (180°, 360°) are exact
    /// x-axis reflections of them (reflection symmetry of corners + PH closure under
    /// reflection).</item>
    /// <item><b>Sortedness invariant.</b> <see cref="_curveCache"/> is sorted ascending
    /// by key (radians) - guaranteed by the <c>SortedDictionary</c> in
    /// <see cref="Create"/> and by the explicit <c>OrderBy</c> in <see cref="FromJson"/> -
    /// and is the precondition of the binary search in <see cref="GetNearestCurve"/>.</item>
    /// <item><b>Immutability.</b> No member mutates the cache after construction;
    /// concurrent <see cref="GetNearestCurve"/> / <see cref="JoinLines"/> calls are safe
    /// (JoinLines produces new curve objects; MapUsing never mutates).</item>
    /// <item><b>Consumers.</b> <c>PhBezierPolyCurve2D.FromPolyline</c> (obstacle-aware
    /// family, via <see cref="JoinLines"/>) and the <c>UavTrajectoryOptimization</c>
    /// samples (via <see cref="CreateOrRead"/>).</item>
    /// <item><b>Scale convention.</b> The cached canonical corners have legs of
    /// <see cref="SideLength"/>; <see cref="JoinLines"/> places legs of length
    /// (shorter leg) x SideLength - exact only for SideLength = 1 (see the annotation
    /// on JoinLines and the reference document, Known Issues).</item>
    /// </list>
    /// </remarks>
    public sealed class PhBezierCurveC2Cache2D
    {
        // =========================================================================================
        // §1. STATIC CONSTRUCTION
        //
        //  Builds the cache over the angular grid. For each grid angle alpha in
        //  (0 deg, 180 deg]:
        //    * a C2 blend is obtained from PhBezierCurve2D.TryJoinLinesC2, RETRIED
        //      INDEFINITELY until a cusp-free, loop-free blend is found (each call
        //      already retries up to 100 times internally);
        //    * the blend is stored under alpha (radians), and its exact x-axis
        //      reflection under the mirrored angle 2*pi - alpha (covering the second
        //      half of the circle).
        //  Keys avoid 0 deg (degenerate collinear corner) and include 180 deg
        //  (straight-line reversal).
        // =========================================================================================

        /// <summary>
        /// Builds the cache by Monte-Carlo construction over the angular grid of
        /// canonical corners (see the section banner and the file header for the grid
        /// design and the reflection symmetry).
        /// </summary>
        /// <param name="degree">PH generator degree of the corner blends
        /// (resulting Bezier degree 3*degree + 1; the samples use 5 => 16).</param>
        /// <param name="sideLength">Leg length of the canonical corners (the samples use 1).</param>
        /// <param name="randGen">Random generator driving the Monte-Carlo solves
        /// (a fresh unseeded one when null - pass a SEEDED generator for a
        /// reproducible cache).</param>
        /// <returns>A new cache covering the full circle at the grid resolution.</returns>
        /// <remarks>
        /// COST: 180 canonical solves at the live 1-degree grid (648,000 at the full DMS
        /// grid if the minute/second loops are re-enabled); each solve runs the full C2
        /// Monte-Carlo pipeline. Progress is logged to the console per grid angle in DMS
        /// format.
        /// </remarks>
        public static PhBezierCurveC2Cache2D Create(int degree, double sideLength, Random? randGen = null)
        {
            randGen ??= new Random();

            // Sorted-by-key (radians) storage - the source of the sortedness invariant
            // relied on by GetNearestCurve's binary search (materialized to a sorted
            // array at the end of this method).
            var result = new SortedDictionary<double, PhBezierCurve2D>();

            // Degrees loop: 1 .. 180 (0 deg = degenerate corner is excluded; 180 deg =
            // straight reversal is included).
            for (var d = 1; d <= 180; d++)
            {
                //for (var m = 0; m < 60; m++)
                // DMS design: the minute loop is disabled; the block braces below
                // preserve the loop structure so it can be re-enabled verbatim.
                var m = 0;
                {
                    //for (var s = 0; s < 60; s++)
                    // DMS design: the second loop is disabled as well.
                    var s = 0;
                    {
                        // Grid angle in DMS units: d degrees + m minutes + s seconds.
                        var angle = (d + m / 60d + s / 3600d).DegreesToPolarAngle();

                        // Monte-Carlo construction with UNBOUNDED outer retry: each
                        // TryJoinLinesC2 call runs up to 100 internal trials (random
                        // generators -> C2 projection -> cusp/loop rejection) and
                        // returns (false, lastCandidate) when all fail. With a
                        // per-trial success probability p, one call succeeds with
                        // probability 1 - (1 - p)^100 (>= 0.994 for p >= 0.05), so the
                        // outer loop almost never iterates - but if the angle/degree
                        // combination is structurally INFEASIBLE (p = 0), this loop
                        // never terminates (see the reference document, Known Issues).
                        var found = false;
                        PhBezierCurve2D curve = null!;
                        while (!found)
                        {
                            (found, curve) =
                                PhBezierCurve2D.TryJoinLinesC2(randGen, degree, angle, sideLength);
                        }

                        // Store the blend under its own angle...
                        result.TryAdd(angle.RadiansValue, curve);
                        // ...and its EXACT x-axis reflection under the mirrored angle
                        // 2*pi - alpha (the reflected blend is the C2 corner blend of
                        // the mirrored corner). TryAdd SILENTLY SKIPS duplicate keys -
                        // at the live grid this happens once, for the 180 deg
                        // reflection (the mirror of 180 deg is 180 deg itself).
                        result.TryAdd(angle.NegativeAngle().RadiansValue, curve.ReflectOnX());

                        // Progress log in DMS format (D3/D2 = zero-padded widths).
                        Console.WriteLine($"Finished C2 cache at {d:D3}:{m:D2}:{s:D2} degrees");
                    }

                    
                }

                
            }

            // Materialize the sorted dictionary into the sorted cache array.
            var curveCache = result.Select(
                p => (p.Key, p.Value)
            ).ToArray();

            return new PhBezierCurveC2Cache2D(degree, sideLength, curveCache);
        }

        // =========================================================================================
        // §2. PERSISTENCE
        //
        //  Only the GENERATOR data is serialized: the generator polynomials (U, V, W
        //  Bernstein coefficient arrays) plus the integration constants (P0, S0) plus
        //  the angle fully determine the curve - all derived forms (coordinates,
        //  hodograph, accelerations, speed, arc length, curvature, energy density) are
        //  recomputed EXACTLY by the PhBezierCurve2D constructor on load, so the
        //  save/load round-trip is geometrically lossless (up to JSON double
        //  formatting, which Newtonsoft performs round-trippably).
        //
        //  Current format (SerializableCache): { Degree, SideLength, Generators[] } -
        //  the metadata is stored explicitly. The LEGACY format preserved in the
        //  commented-out block below serialized only the entry array and had to
        //  ESTIMATE Degree/SideLength on load (the SideLength estimator was actually
        //  wrong - it used the blend's total ARC LENGTH instead of the leg length;
        //  a second legacy draft reconstructed the object via reflection).
        // =========================================================================================

        /// <summary>
        /// JSON DTO for ONE cache entry: the corner angle (radians) plus the complete
        /// generator data of the blend (Bernstein coefficient arrays of U, V, W and the
        /// integration constants P0, S0). Positional record - Newtonsoft binds by
        /// constructor parameter names.
        /// </summary>
        private record SerializableGenerator(
            double AngleRadians,
            double[] U,
            double[] V,
            double[] W,
            double P0X,
            double P0Y,
            double S0
        );

        /// <summary>
        /// JSON DTO for the WHOLE cache: the construction parameters (Degree,
        /// SideLength) plus all serialized entries. Replaces the legacy array-only
        /// format (which had to estimate the metadata on load).
        /// </summary>
        private record SerializableCache(
            int Degree,
            double SideLength,
            SerializableGenerator[] Generators
        );

        /// <summary>
        /// Serializes the generator data of all cached curves (not full curve geometry)
        /// into a JSON file using Newtonsoft.Json, with optional GZip compression.
        /// </summary>
        /// <param name="filePath">Output file path.</param>
        /// <param name="compress">True: GZip (CompressionLevel.Optimal); false: plain JSON.</param>
        /// <remarks>
        /// The ENTIRE JSON document is built in memory before writing (string + byte
        /// array) - fine at the 1-degree grid (~359 entries), but prohibitive at the
        /// full DMS grid (~1.3M entries, order 1 GB of indented JSON).
        /// </remarks>
        public void SaveGeneratorsToJson(string filePath, bool compress = false)
        {
            // Project each cache entry (angle, curve) into its generator-only DTO.
            var generatorData = _curveCache.Select(entry =>
            {
                var (angle, curve) = entry;
                var g = curve.Generators;
                return new SerializableGenerator(
                    angle,
                    g.U.Coeffs.ToArray(),
                    g.V.Coeffs.ToArray(),
                    g.W.Coeffs.ToArray(),
                    g.P0.X,
                    g.P0.Y,
                    g.S0
                );
            }).ToArray();

            // Indented JSON, UTF-8 encoded.
            var cacheObject = new SerializableCache(Degree, SideLength, generatorData);
            var json = JsonConvert.SerializeObject(cacheObject, Formatting.Indented);
            var bytes = System.Text.Encoding.UTF8.GetBytes(json);

            if (compress)
            {
                // GZip-compressed write (optimal compression level).
                using var fileStream = File.Create(filePath);
                using var gzip = new GZipStream(fileStream, CompressionLevel.Optimal);
                gzip.Write(bytes, 0, bytes.Length);
            }
            else
            {
                File.WriteAllText(filePath, json);
            }
        }

        /// <summary>
        /// Factory method to reconstruct the cache from a JSON file previously
        /// generated by SaveGeneratorsToJson. Automatically rebuilds all generators.
        /// </summary>
        /// <param name="filePath">Input file path.</param>
        /// <param name="compressed">True if the file was written GZip-compressed.</param>
        /// <exception cref="InvalidDataException">Thrown when the deserialized content
        /// is null (invalid or empty JSON).</exception>
        /// <remarks>
        /// Each entry is rebuilt into a FULL PhBezierCurve2D (the constructor recomputes
        /// all derived polynomial/rational forms by exact Bernstein arithmetic), and the
        /// entries are re-sorted by angle - restoring the sortedness invariant on which
        /// GetNearestCurve's binary search depends.
        /// </remarks>
        public static PhBezierCurveC2Cache2D FromJson(string filePath, bool compressed = false)
        {
            string json;

            // Read (optionally decompress) the JSON text.
            if (compressed)
            {
                using var fileStream = File.OpenRead(filePath);
                using var gzip = new GZipStream(fileStream, CompressionMode.Decompress);
                using var reader = new StreamReader(gzip);
                json = reader.ReadToEnd();
            }
            else
            {
                json = File.ReadAllText(filePath);
            }

            var cacheObject = 
                JsonConvert.DeserializeObject<SerializableCache>(json) 
                ?? throw new InvalidDataException("Invalid or empty JSON content");

            // Rebuild each curve from its generator DTO (exact reconstruction), then
            // sort by angle to restore the cache's sortedness invariant.
            var curves = cacheObject.Generators.Select(d =>
            {
                var gen = new PhBezierCurve2D.GeneratorData
                {
                    U = BernsteinPolynomial.Create(d.U),
                    V = BernsteinPolynomial.Create(d.V),
                    W = BernsteinPolynomial.Create(d.W),
                    P0 = LinFloat64Vector2D.Create(d.P0X, d.P0Y),
                    S0 = d.S0
                };

                var curve = new PhBezierCurve2D(gen, false);
                return (d.AngleRadians, curve);
            }).OrderBy(p => p.AngleRadians).ToArray();

            return new PhBezierCurveC2Cache2D(
                cacheObject.Degree,
                cacheObject.SideLength,
                curves
            );
        }

        /// <summary>
        /// Create-or-load entry point: if the JSON file does not exist, builds the cache
        /// with <see cref="Create"/> and persists it; otherwise loads it with
        /// <see cref="FromJson"/>. This amortizes the expensive Monte-Carlo grid
        /// construction to a single first run per (degree, sideLength) pair.
        /// </summary>
        /// <param name="degree">PH generator degree (used only when building).</param>
        /// <param name="sideLength">Canonical leg length (used only when building).
        /// NOTE: typed <c>int</c> here (vs. <c>double</c> in <see cref="Create"/>).</param>
        /// <param name="jsonFilePath">Cache file path (existence check).</param>
        /// <param name="useCompression">GZip flag, consistent between save and load.</param>
        /// <remarks>
        /// CAVEATS (see the reference document, Known Issues): (1) the file contents are
        /// NOT validated against the requested degree/sideLength - an existing file is
        /// loaded as-is, whatever parameters it was built with (the samples mitigate
        /// this by embedding the parameters in the file name); (2) no randGen is
        /// accepted/forwarded, so a first-run build uses an unseeded Random -
        /// first-run cache construction is not reproducible.
        /// </remarks>
        public static PhBezierCurveC2Cache2D CreateOrRead(int degree, int sideLength, string jsonFilePath, bool useCompression = false)
        {
            if (!File.Exists(jsonFilePath))
            {
                // First run: build the grid and persist it.
                var c2Cache = 
                    Create(degree, sideLength);

                c2Cache.SaveGeneratorsToJson(jsonFilePath, useCompression);

                return c2Cache;
            }
            else
            {
                // Subsequent runs: load the persisted grid.
                var c2Cache = 
                    FromJson(jsonFilePath, useCompression);

                return c2Cache;
            }
        }

        // =========================================================================================
        // §2 (continued). LEGACY SERIALIZATION VARIANTS - PRESERVED VERBATIM, COMMENTED OUT
        //
        //  Two superseded drafts of the persistence layer:
        //   * the first (single-slash) block: an older format serializing ONLY the entry
        //     array (no Degree/SideLength metadata), estimating them on load - the
        //     SideLength estimator used the first curve's total ARC LENGTH, which is NOT
        //     the canonical leg length (a blend around a corner is longer than its
        //     legs), so the estimate was incorrect - the motivation for the current
        //     SerializableCache format;
        //   * the second (double-slash) block: an even older draft that reconstructed
        //     the cache object WITHOUT invoking the constructor, via
        //     FormatterServices.GetUninitializedObject plus reflection writes into the
        //     private field and the properties (with SideLength hardcoded to 1.0).
        //  Both are dead code and must not be confused with the live §2 members above.
        // =========================================================================================

        //private record SerializableGenerator(
        //    double AngleRadians,
        //    double[] U,
        //    double[] V,
        //    double[] W,
        //    double P0X,
        //    double P0Y,
        //    double S0
        //);

        ///// <summary>
        ///// Private constructor for deserialization
        ///// </summary>
        ///// <param name="degree"></param>
        ///// <param name="sideLength"></param>
        ///// <param name="cacheData"></param>
        //private PhBezierCurveC2Cache2D(int degree, double sideLength, (double, PhBezierCurve2D)[] cacheData)
        //{
        //    Degree = degree;
        //    SideLength = sideLength;
        //    _curveCache = cacheData;
        //}

        ///// <summary>
        ///// Serializes the generator data of all cached curves (not full curve geometry)
        ///// into a JSON file using Newtonsoft.Json, with optional GZip compression.
        ///// </summary>
        //public void SaveGeneratorsToJson(string filePath, bool compress = false)
        //{
        //    var serializableData = _curveCache.Select(entry =>
        //    {
        //        var (angle, curve) = entry;
        //        var g = curve.Generators;
        //        return new SerializableGenerator(
        //            angle,
        //            g.U.Coeffs.ToArray(),
        //            g.V.Coeffs.ToArray(),
        //            g.W.Coeffs.ToArray(),
        //            g.P0.X,
        //            g.P0.Y,
        //            g.S0
        //        );
        //    }).ToArray();

        //    var json = JsonConvert.SerializeObject(serializableData, Formatting.Indented);
        //    var bytes = System.Text.Encoding.UTF8.GetBytes(json);

        //    if (compress)
        //    {
        //        using var fileStream = File.Create(filePath);
        //        using var gzip = new GZipStream(fileStream, CompressionLevel.Optimal);
                
        //        gzip.Write(bytes, 0, bytes.Length);
        //    }
        //    else
        //    {
        //        File.WriteAllText(filePath, json);
        //    }
        //}

        ///// <summary>
        ///// Factory method to reconstruct the cache from a JSON file previously
        ///// generated by SaveGeneratorsToJson. Automatically rebuilds all generators.
        ///// </summary>
        //public static PhBezierCurveC2Cache2D FromJson(string filePath, bool compressed = false)
        //{
        //    string json;

        //    if (compressed)
        //    {
        //        using var fileStream = File.OpenRead(filePath);
        //        using var gzip = new GZipStream(fileStream, CompressionMode.Decompress);
        //        using var reader = new StreamReader(gzip);
                
        //        json = reader.ReadToEnd();
        //    }
        //    else
        //    {
        //        json = File.ReadAllText(filePath);
        //    }

        //    var data = 
        //        JsonConvert.DeserializeObject<SerializableGenerator[]>(json) 
        //        ?? throw new InvalidDataException("Invalid JSON content");

        //    var cacheData = data.Select(d =>
        //    {
        //        var gen = new PhBezierCurve2D.GeneratorData
        //        {
        //            U = BernsteinPolynomial.Create(d.U),
        //            V = BernsteinPolynomial.Create(d.V),
        //            W = BernsteinPolynomial.Create(d.W),
        //            P0 = LinFloat64Vector2D.Create(d.P0X, d.P0Y),
        //            S0 = d.S0
        //        };

        //        var curve = new PhBezierCurve2D(gen, false);
        //        return (d.AngleRadians, curve);
        //    }).OrderBy(p => p.AngleRadians).ToArray();

        //    // Estimate Degree and SideLength from first curve (approx.)
        //    var firstCurve = cacheData.First().Item2;
        //    var degree = firstCurve.Generators.U.Degree;
        //    var sideLength = firstCurve.GetArcLength(1.0);

        //    return new PhBezierCurveC2Cache2D(degree, sideLength, cacheData);
        //}

        ////private record SerializableGenerator(
        ////    double AngleRadians,
        ////    double[] U,
        ////    double[] V,
        ////    double[] W,
        ////    double P0X,
        ////    double P0Y,
        ////    double S0
        ////);

        /////// <summary>
        /////// Serializes the generator data of all cached curves (not full curve geometry)
        /////// into a JSON file using Newtonsoft.Json, with optional GZip compression.
        /////// </summary>
        ////public void SaveGeneratorsToJson(string filePath, bool compress = false)
        ////{
        ////    var serializableData = _curveCache.Select(entry =>
        ////    {
        ////        var (angle, curve) = entry;
        ////        var g = curve.Generators;
        ////        return new SerializableGenerator(
        ////            angle,
        ////            g.U.Coeffs.ToArray(),
        ////            g.V.Coeffs.ToArray(),
        ////            g.W.Coeffs.ToArray(),
        ////            g.P0.X,
        ////            g.P0.Y,
        ////            g.S0
        ////        );
        ////    }).ToArray();

        ////    var json = JsonConvert.SerializeObject(serializableData, Formatting.Indented);
        ////    var bytes = System.Text.Encoding.UTF8.GetBytes(json);

        ////    if (compress)
        ////    {
        ////        using var fileStream = File.Create(filePath);
        ////        using var gzipStream = new GZipStream(fileStream, CompressionLevel.Optimal);
        ////        gzipStream.Write(bytes, 0, bytes.Length);
        ////    }
        ////    else
        ////    {
        ////        File.WriteAllText(filePath, json);
        ////    }
        ////}

        /////// <summary>
        /////// Factory method to reconstruct the cache from a JSON file previously
        /////// generated by SaveGeneratorsToJson. Automatically rebuilds all generators.
        /////// </summary>
        ////public static PhBezierCurveC2Cache2D FromJson(string filePath, bool compressed = false)
        ////{
        ////    string json;

        ////    if (compressed)
        ////    {
        ////        using var fileStream = File.OpenRead(filePath);
        ////        using var gzipStream = new GZipStream(fileStream, CompressionMode.Decompress);
        ////        using var reader = new StreamReader(gzipStream);
        ////        json = reader.ReadToEnd();
        ////    }
        ////    else
        ////    {
        ////        json = File.ReadAllText(filePath);
        ////    }

        ////    var data = JsonConvert.DeserializeObject<SerializableGenerator[]>(json)
        ////               ?? throw new InvalidDataException("Invalid JSON content");

        ////    var curves = data.Select(d =>
        ////    {
        ////        var g = new PhBezierCurve2D.GeneratorData
        ////        {
        ////            U = BernsteinPolynomial.Create(d.U),
        ////            V = BernsteinPolynomial.Create(d.V),
        ////            W = BernsteinPolynomial.Create(d.W),
        ////            P0 = LinFloat64Vector2D.Create(d.P0X, d.P0Y),
        ////            S0 = d.S0
        ////        };

        ////        var curve = new PhBezierCurve2D(g, false);
        ////        return (d.AngleRadians, curve);
        ////    }).OrderBy(t => t.AngleRadians).ToArray();

        ////    // Reconstruct object without invoking constructor
        ////    var cache = (PhBezierCurveC2Cache2D)FormatterServices.GetUninitializedObject(typeof(PhBezierCurveC2Cache2D));
        ////    typeof(PhBezierCurveC2Cache2D)
        ////        .GetField("_curveCache", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
        ////        .SetValue(cache, curves);

        ////    // Preserve basic fields (best-effort reconstruction)
        ////    typeof(PhBezierCurveC2Cache2D)
        ////        .GetProperty(nameof(Degree))?
        ////        .SetValue(cache, curves.First().Item2.Generators.U.Degree);

        ////    typeof(PhBezierCurveC2Cache2D)
        ////        .GetProperty(nameof(SideLength))?
        ////        .SetValue(cache, 1.0);

        ////    return cache;
        ////}



        // =========================================================================================
        // §3. INSTANCE STATE, PROPERTIES, AND PRIVATE CONSTRUCTOR
        // =========================================================================================

        /// <summary>
        /// The cache entries as (angleRadians, curve) pairs, SORTED ASCENDING by angle -
        /// the invariant required by the binary search in <see cref="GetNearestCurve"/>.
        /// Established by <see cref="Create"/> (SortedDictionary materialization) and by
        /// <see cref="FromJson"/> (explicit OrderBy).
        /// </summary>
        private readonly (double, PhBezierCurve2D)[] _curveCache;


        /// <summary>PH generator degree of the cached blends (Bezier degree 3·Degree + 1).</summary>
        public int Degree { get; }

        /// <summary>Leg length of the canonical corners the cache was built with
        /// (the samples use 1; see the scale caveat on <see cref="JoinLines"/>).</summary>
        public double SideLength { get; }


        /// <summary>
        /// Private constructor (use the static factories <see cref="Create"/>,
        /// <see cref="FromJson"/>, <see cref="CreateOrRead"/>). The caller is
        /// responsible for passing cacheData sorted ascending by angle.
        /// </summary>
        private PhBezierCurveC2Cache2D(int degree, double sideLength, (double, PhBezierCurve2D)[] cacheData)
        {
            Degree = degree;
            SideLength = sideLength;
            _curveCache = cacheData;
        }


        // =========================================================================================
        // §4. CACHED LOOKUP AND PLACEMENT
        // =========================================================================================

        /// <summary>
        /// Returns the cached blend whose corner angle is nearest (in CIRCULAR distance)
        /// to the given angle.
        /// </summary>
        /// <param name="angle">Query angle (normalized internally; see remarks).</param>
        /// <remarks>
        /// ALGORITHM: (1) normalize the query into [0, 2*pi) - a SINGLE wrap correction,
        /// so inputs must lie in [-2*pi, 2*pi) for correct normalization (pipeline
        /// inputs from GetAngleCCw are already in [0, 2*pi)); (2) binary-search the
        /// sorted radian keys (O(log n)) for an exact match; (3) on miss, compare the
        /// two bracketing neighbors (indices clamped to the array bounds) by circular
        /// distance min(|delta|, 2*pi - |delta|), which correctly handles the 0/2*pi
        /// boundary - ties resolve to the lower index. A 0-deg query (degenerate
        /// straight corner; no grid point at 0 deg) resolves to the 1-deg entry.
        /// </remarks>
        public PhBezierCurve2D GetNearestCurve(LinFloat64PolarAngle angle)
        {
            var radians = angle.RadiansValue;

            // Handle wrap-around (since input may be outside 0–2π range)
            // NOTE: single-shot - correct for inputs in [-2π, 2π) only.
            if (radians < 0)
                radians += 2 * Math.PI;
            else if (radians >= 2 * Math.PI)
                radians -= 2 * Math.PI;

            var low = 0;
            var high = _curveCache.Length - 1;

            // Binary search for the nearest angle
            while (low <= high)
            {
                var mid = (low + high) / 2;
                var midVal = _curveCache[mid].Item1;

                if (midVal < radians)
                    low = mid + 1;
                else if (midVal > radians)
                    high = mid - 1;
                else
                    return _curveCache[mid].Item2; // Exact match
            }

            // After loop: high < low
            // Determine which of the two neighbors (high, low) is closer
            // (index1 = largest key <= query, index2 = smallest key >= query,
            //  both clamped to the array bounds).
            var index1 = Math.Max(0, high);
            var index2 = Math.Min(_curveCache.Length - 1, low);

            var diff1 = Math.Abs(_curveCache[index1].Item1 - radians);
            var diff2 = Math.Abs(_curveCache[index2].Item1 - radians);

            // Also consider wrap-around difference (for 0 and 2π boundary)
            diff1 = Math.Min(diff1, 2 * Math.PI - diff1);
            diff2 = Math.Min(diff2, 2 * Math.PI - diff2);

            return diff1 <= diff2
                ? _curveCache[index1].Item2
                : _curveCache[index2].Item2;
        }

        /// <summary>
        /// The cached equivalent of the 3-point <c>PhBezierCurve2D.TryJoinLinesC2</c>:
        /// returns a C2 PH corner blend for the corner with VERTEX <paramref name="p2"/>
        /// and outer points <paramref name="p1"/> (leg 1) and <paramref name="p3"/>
        /// (leg 2), placed by an exact similarity.
        /// </summary>
        /// <param name="p1">Outer point on leg 1 (defines the leg-1 direction).</param>
        /// <param name="p2">The corner VERTEX (middle point).</param>
        /// <param name="p3">Outer point on leg 2.</param>
        /// <remarks>
        /// PLACEMENT: with u12 = p1 - p2, u32 = p3 - p2 (vertex -> outer):
        ///  * corner angle  alpha = angleCCW(u12, u32) in [0, 2*pi);
        ///  * cached blend C~ = GetNearestCurve(alpha) - the canonical blend for the
        ///    nearest grid angle alpha~ (vertex at the origin, leg 1 along +x, legs of
        ///    SideLength, zero end curvature);
        ///  * similarity M = (scale lambda = min(|u12|, |u32|),
        ///    rotation theta = angleCCW(+x, u12), translation p2);
        ///  * result = C~.MapUsing(M): vertex exactly at p2, leg-1 tangent exactly
        ///    along u12, both blend endpoints at distance lambda * SideLength from the
        ///    vertex on their legs, zero end curvature (similarity-invariant).
        ///
        /// SCALE CAVEAT: the uncached 3-point TryJoinLinesC2 scales by
        /// minLength / sideLength; this method omits the division, so the placed legs
        /// have length lambda * SideLength instead of lambda - correct only when
        /// SideLength = 1 (the sample convention). Latent bug for SideLength != 1
        /// (see the reference document, Known Issues).
        ///
        /// FAILURE SEMANTICS: unlike TryJoinLinesC2 this cannot fail - a nearest entry
        /// always exists - and needs no cusp/loop gates (the cached blends were screened
        /// at construction; similarities preserve regularity).
        /// </remarks>
        public PhBezierCurve2D JoinLines(LinFloat64Vector2D p1, LinFloat64Vector2D p2, LinFloat64Vector2D p3)
        {
            // Leg vectors from the vertex toward the two outer points.
            var u12 = p1 - p2;
            var u32 = p3 - p2;

            // Scale factor: the shorter leg length.
            var minLength = Math.Min(u12.L2Norm(), u32.L2Norm());

            // Nearest cached canonical blend for the interior corner angle
            // (CCW from leg 1 to leg 2 - left turns land in (0, 180 deg], right turns
            //  in (180 deg, 360 deg), i.e. the reflected half of the cache).
            var curve =
                GetNearestCurve(u12.GetAngleCCw(u32));

            // Exact similarity placement: rotate +x onto leg 1, scale by the shorter
            // leg, translate the vertex onto p2 (see the scale caveat in the remarks).
            return curve.MapUsing(
                Float64SimilarityAffineMap2D.Create(
                    minLength,
                    LinFloat64Vector2D.E1.GetAngleCCw(u12),
                    p2
                )
            );
        }

    }
}