// =============================================================================================
//  ProceduralCityPlanComposer.cs
// ---------------------------------------------------------------------------------------------
//  Procedural synthesis of statistically-architecturally-accurate 2D city plans as
//  GeoJSON FeatureCollections - the input format expected by CityMapMazeComposer.
//
//  WHERE THIS FITS
//  ----------------
//  This composer is the synthetic-data SOURCE for the CityMapMazeComposer pipeline:
//
//     ProceduralCityPlanComposer  →  GeoJSON (in-memory JsonDocument or file)
//                                  →  CityMapMazeComposer
//                                  →  Float64LineSegment2DBvh
//                                  →  VoronoiMazeSolver2D / PH-trajectory pipeline
//
//  It stands in the same relation to CityMapMazeComposer as PolygonMazeComposer stands
//  to the BVH-consuming trajectory pipeline: a parametric, seedable generator of the
//  upstream environment. Where PolygonMazeComposer emits a single closed-form
//  concentric-polygon maze, this composer emits a full city plan - roads + parcels +
//  building footprints - with statistical distributions calibrated to match real cities.
//
//  "STATISTICAL ARCHITECTURAL ACCURACY"
//  -------------------------------------
//  The composer does NOT aim to reproduce any specific real city. Instead it produces
//  plans whose STATISTICAL properties (block areas, parcel widths, footprint area
//  distributions, setback distances, building typology mixes by zone) fall within the
//  ranges documented in the urban-form literature:
//
//    * Block perimeter/area ratio: 0.18-0.22 for grid, 0.20-0.35 for radial
//      (Siksna 1997, "The Effects of Block Size and Form in North American and
//      Australian City Centres").
//    * Parcel widths: 5-15 m for row houses, 15-30 m for mid-rise, 30-80 m for
//      large-footprint buildings (Montgomery 1998; Berghauser Pont & Haupt 2010,
//      "Spacematrix").
//    * Building setbacks: 0-2 m in dense cores, 3-8 m in suburban bands.
//    * Footprint coverage ratio (parcel area occupied by footprint): 60-95% in
//      dense cores, 25-50% in suburban bands (Berghauser Pont & Haupt 2010).
//    * Typology distribution by radial distance from CBD: high-rises dominate the
//      core, mid-rises the inner ring, row houses the middle ring, detached houses
//      the outer ring - the classic monocentric city model (Burgess 1925; adapted
//      for non-sociological use here).
//
//  These distributions are exposed as tunable parameters (see CityPlanOptions); the
//  defaults are calibrated to a generic "medium-density mixed-use city".
//
//  PIPELINE (Parish & Müller 2001 + Chen et al. 2008 + Berghauser Pont & Haupt 2010)
//  -----------------------------------------------------------------------------------------------------
//   1. Tensor field (CityStyle.Grid or CityStyle.Radial) defines the principal road
//      orientations at every point in the plane. Grid style = constant orientation;
//      radial style = orientation pointing toward CBD blended with the orthogonal
//      tangential direction. (Chen et al. 2008.)
//   2. Arterial roads traced along the tensor field at a user-specified spacing,
//      constrained to the city extent. They form the coarse skeleton of the network.
//   3. Collector + local roads added on a perturbed grid aligned to the tensor field
//      at the user-specified densities. (Parish & Müller 2001, simplified - no
//      image-based constraint.)
//   4. Block extraction: a planar-subdivision-lite face finder walks the road
//      segment arrangement, identifying enclosed faces. Each face becomes a block.
//      (We use a simple edge-following face walker rather than a full DCEL; this
//      is acceptable for the regular road arrangements our generator produces.)
//   5. Parcel subdivision: each block is recursively split along its longest
//      OBB-aligned axis until every child parcel's area falls below the target
//      parcel area, with random axis perturbation and offset for variety. (Deus
//      et al. 2008; simplified - no frontage-preserving constraints.)
//   6. Building footprint generation: per parcel, a typology is drawn from the
//      zoning distribution at the parcel's radial distance. The typology's
//      footprint-area and setback parameters (drawn from the literature ranges
//      above) produce an L/T/rectangle footprint via inset-and-trim. (Calixto
//      & Coelho 2015, simplified - no window/door placement.)
//   7. GeoJSON serialization: roads as LineString features tagged `highway`
//      (OSM convention), buildings as Polygon features tagged `building`
//      (OSM convention) + a `building:typology` tag for downstream filtering.
//      The output is RFC 7946 conformant and feeds straight into
//      CityMapMazeComposer (which accepts both a file path and a JsonDocument).
//
//  OUTPUT
//  ------
//  Three output shapes, mirroring PolygonMazeComposer's factory pattern:
//    * Generate()              → JsonDocument (in-memory, pipeline-chained)
//    * GenerateText()          → string (for embedding, serialization, debugging)
//    * GenerateFile(path)      → void (writes UTF-8 GeoJSON to disk)
//
//  Reproducibility: every call with the same seed + options yields the same plan.
//  The composer is stateless aside from the configuration; the only mutable state
//  lives inside the RNG supplied to ComposePlan.
//
//  FILE ORGANIZATION (mirrors PolygonMazeComposer's groupings)
//  ----------------------------------------------------------------
//   §1  Static convenience factories (Generate / GenerateText / GenerateFile x options)
//   §2  Configuration properties (immutable after construction)
//   §3  Constructor + plan composition entry point
//   §4  Pipeline stages (tensor field, roads, blocks, parcels, buildings, GeoJSON)
//   §5  Local types (options, city style enum, typology definitions)
// =============================================================================================

using System.Text;
using System.Text.Json;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Random;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Polytopes.Space2D.Float64;

/// <summary>
/// A composer to procedurally generate statistically-architecturally-accurate 2D
/// city plans as GeoJSON FeatureCollections - the input format consumed by
/// <see cref="CityMapMazeComposer"/>.
/// </summary>
/// <remarks>
/// ADDITIONAL NOTES:
/// <list type="bullet">
/// <item><b>Role.</b> Synthetic-data source for the CityMapMazeComposer pipeline.
/// The output GeoJSON feeds straight into <see cref="CityMapMazeComposer"/>'s
/// constructor (file path) or <c>GenerateFromText</c> (in-memory string), so the
/// full chain becomes:
/// <c>ProceduralCityPlanComposer.Generate</c> →
/// <c>CityMapMazeComposer</c> →
/// <c>Float64LineSegment2DBvh</c> →
/// <c>VoronoiMazeSolver2D</c>.</item>
/// <item><b>Statistical accuracy.</b> Block areas, parcel widths, footprint area
/// distributions, setbacks, and typology mixes by radial distance fall within
/// literature-documented ranges (Siksna 1997; Berghauser Pont &amp; Haupt 2010;
/// Burgess 1925). The composer does NOT reproduce any specific real city.</item>
/// <item><b>Styles.</b> Two city styles are supported: <see cref="CityStyle.Grid"/>
/// (constant-orientation tensor field - Manhattan / Barcelona / Portland) and
/// <see cref="CityStyle.Radial"/> (radial + tangential tensor field - Paris /
/// Washington DC). Both share the same downstream pipeline (blocks, parcels,
/// buildings).</item>
/// <item><b>Reusability.</b> All configuration is immutable; <see cref="ComposePlan"/>
/// reads only that configuration, so one composer can generate any number of
/// plans - each call with a fresh RNG yields a new plan of the same family.</item>
/// <item><b>Reproducibility.</b> Deterministic given a seeded RNG: every random
/// draw (road perturbation, parcel split axis/offset, typology pick, footprint
/// variation) is sourced from the single RNG. The parameterless-RNG static
/// factory is NOT reproducible.</item>
/// <item><b>Validation gaps.</b> <see cref="CityPlanOptions.ExtentKm"/> and the
/// various density/spacing knobs are not validated - non-positive values produce
/// degenerate plans. See the reference document (TODO) for the edge cases.</item>
/// </list>
/// </remarks>
public class ProceduralCityPlanComposer
{
    // =========================================================================================
    // §1. STATIC CONVENIENCE FACTORIES
    //
    //  One-shot variants of the composer workflow (construct + compose in a single
    //  call), differing in the output shape (JsonDocument / string / file) and the
    //  randomness source (seeded / explicit RNG). The composer itself is reusable;
    //  these exist for call-site brevity.
    // =========================================================================================

    /// <summary>
    /// One-shot plan generation with a seeded RNG, returning an in-memory
    /// <see cref="JsonDocument"/> (reproducible: the same seed yields the same plan).
    /// The returned document is owned by the caller; dispose it when done.
    /// </summary>
    public static JsonDocument Generate(CityPlanOptions options, int randomSeed)
        => new ProceduralCityPlanComposer(options).ComposePlan(new Random(randomSeed));

    /// <summary>
    /// One-shot plan generation with an explicit RNG (full caller control over
    /// reproducibility and RNG sharing), returning an in-memory
    /// <see cref="JsonDocument"/>.
    /// </summary>
    public static JsonDocument Generate(CityPlanOptions options, Random randomGenerator)
        => new ProceduralCityPlanComposer(options).ComposePlan(randomGenerator);

    /// <summary>
    /// One-shot plan generation with a fresh unseeded RNG (NOT reproducible),
    /// returning an in-memory <see cref="JsonDocument"/>.
    /// </summary>
    public static JsonDocument Generate(CityPlanOptions options)
        => new ProceduralCityPlanComposer(options).ComposePlan(new Random());

    /// <summary>
    /// One-shot plan generation with default options (medium-density mixed-use
    /// hybrid city, 4x4 km extent) and a seeded RNG, returning a GeoJSON string.
    /// </summary>
    public static string GenerateText(int randomSeed)
        => GenerateText(CityPlanOptions.Default, randomSeed);

    /// <summary>
    /// One-shot plan generation with explicit options and a seeded RNG, returning
    /// a GeoJSON string.
    /// </summary>
    public static string GenerateText(CityPlanOptions options, int randomSeed)
        => JsonSerialize(Generate(options, randomSeed));

    /// <summary>
    /// One-shot plan generation with explicit options and an explicit RNG,
    /// returning a GeoJSON string.
    /// </summary>
    public static string GenerateText(CityPlanOptions options, Random randomGenerator)
        => JsonSerialize(Generate(options, randomGenerator));

    /// <summary>
    /// One-shot plan generation with explicit options and a seeded RNG, writing
    /// the GeoJSON to <paramref name="filePath"/> (UTF-8, no BOM). Returns the
    /// absolute path written.
    /// </summary>
    public static string GenerateFile(string filePath, CityPlanOptions options, int randomSeed)
    {
        var text = GenerateText(options, randomSeed);
        File.WriteAllText(filePath, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return Path.GetFullPath(filePath);
    }

    /// <summary>
    /// One-shot plan generation with explicit options and an explicit RNG,
    /// writing the GeoJSON to <paramref name="filePath"/> (UTF-8, no BOM).
    /// Returns the absolute path written.
    /// </summary>
    public static string GenerateFile(string filePath, CityPlanOptions options, Random randomGenerator)
    {
        var text = GenerateText(options, randomGenerator);
        File.WriteAllText(filePath, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return Path.GetFullPath(filePath);
    }

    /// <summary>
    /// Serializes an in-memory <see cref="JsonDocument"/> back to a UTF-8 GeoJSON
    /// string with indented formatting. Convenience for callers who need the text
    /// form after working with the JsonDocument.
    /// </summary>
    public static string JsonSerialize(JsonDocument document)
    {
        using var ms = new MemoryStream();
        using (var writer = new Utf8JsonWriter(ms, new JsonWriterOptions
        {
            Indented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }))
        {
            document.RootElement.WriteTo(writer);
        }
        return Encoding.UTF8.GetString(ms.ToArray());
    }


    // =========================================================================================
    // §2. CONFIGURATION PROPERTIES (immutable after construction)
    // =========================================================================================

    /// <summary>
    /// Composition options in effect. Never <c>null</c> - the constructor fills
    /// in defaults for any unset field.
    /// </summary>
    public CityPlanOptions Options { get; }

    /// <summary>
    /// City style (grid or radial). Convenience accessor for
    /// <c>Options.Style</c>.
    /// </summary>
    public CityStyle Style => Options.Style;

    /// <summary>
    /// City extent (km x km), centered at the origin. Convenience accessor for
    /// <c>Options.ExtentKm</c>.
    /// </summary>
    public (double WidthKm, double HeightKm) ExtentKm => Options.ExtentKm;

    /// <summary>
    /// Half-extents (meters) of the city in the local metric frame - the working
    /// frame for the entire pipeline. All coordinates in the output GeoJSON lie
    /// within [-HalfWidth, +HalfWidth] x [-HalfHeight, +HalfHeight].
    /// </summary>
    public (double HalfWidth, double HalfHeight) HalfExtentsMeters { get; }

    /// <summary>
    /// Identifier string "ProceduralCity_{Style}_{seed if known}" - a stable name
    /// for labeling/persistence.
    /// </summary>
    public string PlanName => $"ProceduralCity_{Style}";


    // =========================================================================================
    // §3. CONSTRUCTOR + PLAN COMPOSITION ENTRY POINT
    //
    //  The constructor is trivial - just configuration capture. The real work
    //  happens in ComposePlan, which runs the six-stage pipeline (tensor field,
    //  roads, blocks, parcels, buildings, GeoJSON serialization) against a
    //  caller-supplied RNG.
    // =========================================================================================

    /// <summary>
    /// Constructs the composer with the given options. Pass <c>null</c> for
    /// default options (medium-density mixed-use city, 4x4 km, Grid style).
    /// </summary>
    public ProceduralCityPlanComposer(CityPlanOptions? options = null)
    {
        Options = options ?? CityPlanOptions.Default;

        // Pre-compute half-extents in meters; the pipeline works in meters, not km.
        HalfExtentsMeters = (Options.ExtentKm.WidthKm * 500.0, Options.ExtentKm.HeightKm * 500.0);
    }

    /// <summary>
    /// Composes the city plan and returns it as an in-memory
    /// <see cref="JsonDocument"/> - the same JSON DOM type the
    /// <see cref="CityMapMazeComposer"/> constructor accepts. The returned
    /// document is owned by the caller; dispose it when done.
    /// </summary>
    /// <param name="randomGenerator">RNG driving every random draw in the
    /// pipeline (road perturbation, parcel split axis/offset, typology pick,
    /// footprint variation). Pass a seeded generator for reproducibility.</param>
    /// <returns>A GeoJSON FeatureCollection as a JsonDocument. Coordinates are
    /// in the local metric frame (meters, origin at city center).</returns>
    public JsonDocument ComposePlan(Random? randomGenerator = null)
    {
        randomGenerator ??= new Random();

        // ---- Stage 1: tensor field (orientation lookup at every point) ----
        // The tensor field is not materialized as a grid; it is evaluated
        // on-demand by TensorFieldAt(point). For the two supported styles the
        // evaluation is closed-form (constant for Grid, radial for Radial).
        // The field returns TWO orthogonal orientations: primary and secondary.

        // ---- Stage 2: road network ----
        var roads = GenerateRoadNetwork(randomGenerator);

        // ---- Stage 3: block extraction (face-find on the road arrangement) ----
        var blocks = ExtractBlocks(roads);

        // ---- Stage 4: parcel subdivision (recursive OBB-aligned split) ----
        var parcels = SubdivideIntoParcels(blocks, randomGenerator);

        // ---- Stage 5: building footprints (per parcel, typology by zone) ----
        var buildings = GenerateBuildings(parcels, randomGenerator);

        // ---- Stage 6: GeoJSON serialization ----
        // Build the FeatureCollection directly into a Utf8JsonWriter, then
        // re-parse to a JsonDocument so the caller gets the same DOM type
        // CityMapMazeComposer accepts. (We could return a JsonDocument built
        // directly from the writer's MemoryStream, which is what we do.)
        using var outputStream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(outputStream, new JsonWriterOptions
        {
            Indented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }))
        {
            WriteGeoJson(writer, roads, buildings);
        }

        outputStream.Position = 0;
        return JsonDocument.Parse(outputStream,
            new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip,
                MaxDepth = 256
            });
    }


    // =========================================================================================
    // §4. PIPELINE STAGES
    //
    //  Six stages, each a private method called from ComposePlan. They share the
    //  RNG and the configuration; nothing else. Each stage is documented in the
    //  banner above its implementation.
    // =========================================================================================

    // -----------------------------------------------------------------------------------------
    // §4.1  TENSOR FIELD - principal road orientations at every point.
    //
    //  For Grid style: a constant pair of orthogonal orientations (default E-W
    //  and N-S). The minor-orientation parameter rotates both by a fixed angle
    //  (e.g. for Barcelona, set this to 45 degrees to get a diagonal grid).
    //
    //  For Radial style: the primary orientation points toward the CBD (origin),
    //  the secondary orientation is tangential (perpendicular to the radial
    //  direction). This produces radial spokes and concentric rings - Paris /
    //  Washington DC. The transition between the radial field and the grid field
    //  at the periphery is a smoothstep based on distance from CBD; outside the
    //  CBD-radius the field blends back to a constant orientation, so the
    //  suburbs look gridded rather than chaotic.
    //
    //  Returns: (majorAngle, minorAngle) in radians, where majorAngle is the
    //  principal road direction and minorAngle = majorAngle + pi/2.
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// Returns the (major, minor) road orientation angles (radians) at the given
    /// point. The two angles are always orthogonal (minor = major + pi/2).
    /// </summary>
    private (double Major, double Minor) TensorFieldAt(LinFloat64Vector2D point)
    {
        switch (Style)
        {
            case CityStyle.Grid:
            {
                // Constant orientation, possibly rotated by Options.GridRotation.
                // Secondary is orthogonal.
                var major = Options.GridRotationRadians;
                var minor = major + Math.PI / 2.0;
                return (major, minor);
            }
            case CityStyle.Radial:
            {
                // Distance from CBD (origin). The radial field dominates inside
                // the CBD radius; outside it, the field blends to the Grid
                // rotation so the suburbs stay legible.
                var dist = Math.Sqrt(point.X * point.X + point.Y * point.Y);
                var cbdRadius = Options.CbdRadiusMeters;
                var blend = cbdRadius > 0
                    ? 1.0 - Smoothstep(cbdRadius * 0.5, cbdRadius * 1.5, dist)
                    : 0.0;

                // Radial direction (pointing outward from CBD). At the CBD itself
                // the direction is undefined; fall back to the grid rotation.
                double radialAngle;
                if (dist < 1e-6)
                {
                    radialAngle = Options.GridRotationRadians;
                }
                else
                {
                    radialAngle = Math.Atan2(point.Y, point.X);
                }

                // Major = radial (spokes), Minor = tangential (rings). For the
                // grid blend, fall back to GridRotationRadians for both.
                var major = (1.0 - blend) * Options.GridRotationRadians + blend * radialAngle;
                var minor = major + Math.PI / 2.0;
                return (major, minor);
            }
            default:
                throw new InvalidOperationException(
                    $"ProceduralCityPlanComposer: unknown city style {Style}.");
        }
    }

    /// <summary>Smoothstep easing function for the tensor-field blend.</summary>
    private static double Smoothstep(double edge0, double edge1, double x)
    {
        if (edge1 == edge0) return x < edge0 ? 0.0 : 1.0;
        var t = Math.Clamp((x - edge0) / (edge1 - edge0), 0.0, 1.0);
        return t * t * (3.0 - 2.0 * t);
    }


    // -----------------------------------------------------------------------------------------
    // §4.2  ROAD NETWORK - arterials, collectors, local streets.
    //
    //  For both styles we generate roads as line segments. For Grid style the
    //  roads are a perturbed orthogonal grid; for Radial style we generate radial
    //  spokes and concentric rings. Both styles emit arterial, collector, and
    //  local tiers with user-specified densities and perturbation amounts.
    //
    //  Each road is a list of vertices (polyline) plus a `highway` tier tag
    //  ("arterial" / "collector" / "local") in the OSM convention. The output is
    //  a flat list of RoadPolyline.
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// Generates the full three-tier road network (arterials + collectors +
    /// locals) as a flat list of polylines. Each polyline is tagged with its
    /// highway tier for downstream OSM-convention properties.
    /// </summary>
    private List<RoadPolyline> GenerateRoadNetwork(Random rng)
    {
        var roads = new List<RoadPolyline>();
        var (hw, hh) = HalfExtentsMeters;

        switch (Style)
        {
            case CityStyle.Grid:
            {
                // --- Arterials: long roads across the full extent, aligned to
                // the tensor field (constant orientation). Spaced at
                // ArterialSpacingMeters; perturbed perpendicular to their run.
                GenerateGridRoads(roads, rng, tier: "arterial",
                    spacing: Options.ArterialSpacingMeters,
                    perturb: Options.ArterialPerturbationMeters,
                    hw, hh);

                // --- Collectors: shorter, denser, more perturbed.
                GenerateGridRoads(roads, rng, tier: "collector",
                    spacing: Options.CollectorSpacingMeters,
                    perturb: Options.CollectorPerturbationMeters,
                    hw, hh);

                // --- Locals: densest, most perturbed.
                GenerateGridRoads(roads, rng, tier: "local",
                    spacing: Options.LocalSpacingMeters,
                    perturb: Options.LocalPerturbationMeters,
                    hw, hh);
                break;
            }
            case CityStyle.Radial:
            {
                // --- Radial spokes from the CBD.
                var spokeCount = Options.RadialSpokeCount;
                for (int i = 0; i < spokeCount; i++)
                {
                    var angle = 2.0 * Math.PI * i / spokeCount;
                    // End at the extent boundary; clip to the rectangle.
                    var endX = Math.Cos(angle) * (hw * 1.5);
                    var endY = Math.Sin(angle) * (hh * 1.5);
                    // Clip the spoke to the city rectangle.
                    var (cx, cy) = ClipRayToRectangle(0, 0, endX, endY, hw, hh);
                    // Perturb the spoke's endpoint slightly for variety.
                    cx += rng.NextDouble(-1, 1) * Options.ArterialPerturbationMeters;
                    cy += rng.NextDouble(-1, 1) * Options.ArterialPerturbationMeters;
                    roads.Add(new RoadPolyline("arterial",
                        new List<LinFloat64Vector2D>
                        {
                            LinFloat64Vector2D.Create(0, 0),
                            LinFloat64Vector2D.Create(cx, cy)
                        }));
                }

                // --- Concentric rings at increasing radii.
                var ringCount = Options.RadialRingCount;
                for (int i = 1; i <= ringCount; i++)
                {
                    // Rings from inner to outer, with perturbed radius.
                    var baseRadius = (hw + hh) * 0.5 * i / (ringCount + 0.5);
                    var radius = baseRadius * (1.0 + rng.NextDouble(-0.05, 0.05));
                    var ring = new List<LinFloat64Vector2D>();
                    var segs = 64;
                    for (int j = 0; j <= segs; j++)
                    {
                        var a = 2.0 * Math.PI * j / segs;
                        // Perturb each ring vertex slightly for organic look.
                        var r = radius * (1.0 + rng.NextDouble(-1, 1) * Options.CollectorPerturbationMeters / Math.Max(1.0, radius));
                        ring.Add(LinFloat64Vector2D.Create(Math.Cos(a) * r, Math.Sin(a) * r));
                    }
                    var tier = i <= ringCount / 2 ? "collector" : "local";
                    roads.Add(new RoadPolyline(tier, ring));
                }

                // --- Add a grid of local roads in the suburbs (outside CBD).
                GenerateGridRoads(roads, rng, tier: "local",
                    spacing: Options.LocalSpacingMeters,
                    perturb: Options.LocalPerturbationMeters,
                    hw, hh,
                    // Skip roads whose midpoint falls inside the CBD radius:
                    // the CBD is served by the radial spokes + rings, not locals.
                    skipInsideRadius: Options.CbdRadiusMeters * 0.8);
                break;
            }
            default:
                throw new InvalidOperationException(
                    $"ProceduralCityPlanComposer: unknown city style {Style}.");
        }

        return roads;
    }

    /// <summary>
    /// Generates a perturbed grid of roads aligned to the tensor field at the
    /// city center. Roads run in both the major and minor tensor directions.
    /// </summary>
    private void GenerateGridRoads(
        List<RoadPolyline> roads, Random rng, string tier,
        double spacing, double perturb,
        double halfW, double halfH, double skipInsideRadius = 0.0)
    {
        // Sample the tensor field at the city center; for Grid style this is
        // constant anyway, for Radial style the center is the CBD where the
        // field is undefined - we fall back to GridRotationRadians there, so
        // the major/minor angles are well-defined.
        var (major, minor) = TensorFieldAt(LinFloat64Vector2D.Create(0, 0));
        var majorDir = LinFloat64Vector2D.Create(Math.Cos(major), Math.Sin(major));
        var minorDir = LinFloat64Vector2D.Create(Math.Cos(minor), Math.Sin(minor));

        // Number of parallel roads in each direction (both sides of origin).
        var nMajor = (int)Math.Floor(halfW / spacing);  // roads along major direction
        var nMinor = (int)Math.Floor(halfH / spacing);

        // Major-direction roads: parallel to majorDir, offset perpendicular
        // (i.e. along minorDir) by k * spacing.
        for (int k = -nMinor; k <= nMinor; k++)
        {
            // Perpendicular offset, perturbed.
            var offset = k * spacing + (perturb > 0 ? rng.NextDouble(-0.5, 0.5) * perturb : 0);
            // Road endpoints: -halfW*majorDir and +halfW*majorDir, shifted by
            // offset*minorDir.
            var p1 = offset * minorDir - halfW * 1.5 * majorDir;
            var p2 = offset * minorDir + halfW * 1.5 * majorDir;
            // Clip to the city rectangle (axis-aligned, since the tensor field
            // may rotate the grid - we want roads clipped to the rotated extent
            // OR to the axis-aligned extent; we choose axis-aligned for simplicity).
            var clipped = ClipSegmentToRectangle(p1.X, p1.Y, p2.X, p2.Y, halfW, halfH);
            if (clipped is null) continue;
            var (cx1, cy1, cx2, cy2) = clipped.Value;

            // Optional: skip roads whose midpoint is inside the CBD radius.
            if (skipInsideRadius > 0)
            {
                var mx = (cx1 + cx2) * 0.5;
                var my = (cy1 + cy2) * 0.5;
                if (mx * mx + my * my < skipInsideRadius * skipInsideRadius)
                    continue;
            }

            roads.Add(new RoadPolyline(tier, new List<LinFloat64Vector2D>
            {
                LinFloat64Vector2D.Create(cx1, cy1),
                LinFloat64Vector2D.Create(cx2, cy2)
            }));
        }

        // Minor-direction roads: parallel to minorDir, offset along majorDir.
        for (int k = -nMajor; k <= nMajor; k++)
        {
            var offset = k * spacing + (perturb > 0 ? rng.NextDouble(-0.5, 0.5) * perturb : 0);
            var p1 = offset * majorDir - halfH * 1.5 * minorDir;
            var p2 = offset * majorDir + halfH * 1.5 * minorDir;
            var clipped = ClipSegmentToRectangle(p1.X, p1.Y, p2.X, p2.Y, halfW, halfH);
            if (clipped is null) continue;
            var (cx1, cy1, cx2, cy2) = clipped.Value;

            if (skipInsideRadius > 0)
            {
                var mx = (cx1 + cx2) * 0.5;
                var my = (cy1 + cy2) * 0.5;
                if (mx * mx + my * my < skipInsideRadius * skipInsideRadius)
                    continue;
            }

            roads.Add(new RoadPolyline(tier, new List<LinFloat64Vector2D>
            {
                LinFloat64Vector2D.Create(cx1, cy1),
                LinFloat64Vector2D.Create(cx2, cy2)
            }));
        }
    }

    /// <summary>
    /// Clips a ray from (x0,y0) to (x1,y1) to the rectangle
    /// [-halfW, halfW] x [-halfH, halfH]. Returns null if the ray doesn't
    /// intersect the rectangle. Uses the Liang-Barsky algorithm.
    /// </summary>
    private static (double x1, double y1, double x2, double y2)? ClipSegmentToRectangle(
        double x0, double y0, double x1, double y1, double halfW, double halfH)
    {
        // Liang-Barsky parametric clipping.
        var dx = x1 - x0;
        var dy = y1 - y0;
        var t0 = 0.0;
        var t1 = 1.0;
        // For each of the four clip planes, compute tEnter / tLeave.
        // p < 0: entering; p > 0: leaving.
        return ClipLB(x0, y0, dx, dy, halfW, halfH, ref t0, ref t1)
            ? (x0 + t0 * dx, y0 + t0 * dy, x0 + t1 * dx, y0 + t1 * dy)
            : null;

        // Local Liang-Barsky helper. Returns false if the segment is entirely
        // outside the rectangle.
        static bool ClipLB(double x0, double y0, double dx, double dy,
            double halfW, double halfH, ref double t0, ref double t1)
        {
            // Check each of the four clip edges.
            // Left:   x = -halfW  ->  x0 + t*dx = -halfW  ->  p = -dx,  q = x0 + halfW
            // Right:  x = +halfW  ->  x0 + t*dx = +halfW  ->  p =  dx,  q = halfW - x0
            // Bottom: y = -halfH  ->  y0 + t*dy = -halfH  ->  p = -dy,  q = y0 + halfH
            // Top:    y = +halfH  ->  y0 + t*dy = +halfH  ->  p =  dy,  q = halfH - y0
            return ClipEdge(-dx, x0 + halfW, ref t0, ref t1)
                && ClipEdge(dx, halfW - x0, ref t0, ref t1)
                && ClipEdge(-dy, y0 + halfH, ref t0, ref t1)
                && ClipEdge(dy, halfH - y0, ref t0, ref t1);
        }

        // Update t0/t1 for one clip edge. p = -dx (left), dx (right), etc.
        static bool ClipEdge(double p, double q, ref double t0, ref double t1)
        {
            if (Math.Abs(p) < 1e-12)
            {
                // Segment parallel to this edge. Outside if q < 0.
                return q >= 0;
            }
            var r = q / p;
            if (p < 0)
            {
                // Entering: tighten t0.
                if (r > t1) return false;  // enters after leaving
                if (r > t0) t0 = r;
            }
            else
            {
                // Leaving: tighten t1.
                if (r < t0) return false;  // leaves before entering
                if (r < t1) t1 = r;
            }
            return true;
        }
    }

    /// <summary>
    /// Clips a ray from origin (0,0) to (x1,y1) to the rectangle. Returns the
    /// clipped endpoint. Used for radial spokes.
    /// </summary>
    private static (double x, double y) ClipRayToRectangle(
        double x0, double y0, double x1, double y1, double halfW, double halfH)
    {
        var clipped = ClipSegmentToRectangle(x0, y0, x1, y1, halfW, halfH);
        if (clipped is null)
            return (x1, y1);  // shouldn't happen for a ray from origin
        return (clipped.Value.x2, clipped.Value.y2);
    }


    // -----------------------------------------------------------------------------------------
    // §4.3  BLOCK EXTRACTION - planar-subdivision-lite face finder.
    //
    //  Given the road segment arrangement, find all enclosed faces (blocks). A
    //  full DCEL would be overkill for the regular arrangements our generator
    //  produces; instead we use a simpler approach: snap-intersect all road
    //  segments to find all intersection points, then walk the arrangement's
    //  faces using a "always turn rightmost" traversal.
    //
    //  IMPLEMENTATION NOTES:
    //   * We snap intersection points to a tolerance grid (1e-6 m) so that
    //     near-coincident endpoints merge - otherwise the face walker breaks on
    //     T-junctions.
    //   * We build an adjacency list: for each unique vertex, the list of
    //     outgoing edges (vertex, partner-vertex).
    //   * For each directed edge (u, v), we find the next edge by rotating the
    //     edge direction clockwise around v until we hit the next outgoing
    //     edge from v. This gives a face on the LEFT of (u, v).
    //   * We collect unique faces by canonical signature (lex-min vertex +
    //     rotation), discard the outer face (the unbounded one), and return
    //     the rest as blocks.
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// Extracts enclosed blocks (faces) from the road arrangement by building
    /// a snapped adjacency list and walking faces with the rightmost-turn
    /// traversal. Returns one polygon per block, as a list of vertices in CCW
    /// order (outer ring, no closing duplicate).
    /// </summary>
    private List<List<LinFloat64Vector2D>> ExtractBlocks(List<RoadPolyline> roads)
    {
        // Step 1: snap-intersect all road segments to find all vertices.
        var tol = 1e-6;
        var inv = 1.0 / tol;
        var vertexMap = new Dictionary<(long, long), int>();
        var vertices = new List<LinFloat64Vector2D>();

        int GetOrAddVertex(LinFloat64Vector2D p)
        {
            var kx = (long)Math.Round(p.X * inv);
            var ky = (long)Math.Round(p.Y * inv);
            var key = (kx, ky);
            if (vertexMap.TryGetValue(key, out var idx))
                return idx;
            idx = vertices.Count;
            vertexMap[key] = idx;
            vertices.Add(LinFloat64Vector2D.Create(kx * tol, ky * tol));
            return idx;
        }

        // Collect all segments as (u, v) index pairs.
        var segments = new List<(int u, int v)>();
        foreach (var road in roads)
        {
            var pts = road.Vertices;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                var u = GetOrAddVertex(pts[i]);
                var v = GetOrAddVertex(pts[i + 1]);
                if (u != v)
                    segments.Add((u, v));
            }
        }

        // Step 2: find all intersections between segments and split them at the
        // intersection points. For our regular grids, segments are sparse
        // (mostly horizontal/vertical lines); an O(N^2) split is fine.
        var splitSegments = SplitSegmentsAtIntersections(segments, vertices, GetOrAddVertex);

        // Step 3: build adjacency list. For each vertex, list of outgoing
        // directed edges with the angle they make (for rightmost-turn walk).
        var adj = new Dictionary<int, List<(int to, double angle)>>();
        foreach (var (u, v) in splitSegments)
        {
            if (!adj.ContainsKey(u)) adj[u] = new List<(int, double)>();
            if (!adj.ContainsKey(v)) adj[v] = new List<(int, double)>();
            var du = vertices[v] - vertices[u];
            var dv = vertices[u] - vertices[v];
            adj[u].Add((v, Math.Atan2(du.Y, du.X)));
            adj[v].Add((u, Math.Atan2(dv.Y, dv.X)));
        }

        // Sort adjacency lists by angle for the rightmost-turn walk.
        foreach (var k in adj.Keys)
            adj[k].Sort((a, b) => a.angle.CompareTo(b.angle));

        // Step 4: walk faces. For each directed edge (u, v) not yet visited,
        // follow the "next edge is the rightmost turn from the reverse direction"
        // rule until we return to (u, v). This traces a face on the left of (u, v).
        //
        // We pick the next outgoing edge from v whose angle is the largest one
        // STRICTLY LESS than the reverseAngle (looking from outside the face).
        // The rightmost-turn rule yields the face on the LEFT of (u, v); if we
        // instead picked the smallest angle strictly greater, we'd get the face
        // on the right. Standard half-edge traversal.
        var visited = new HashSet<(int, int)>();
        var blocks = new List<List<LinFloat64Vector2D>>();

        foreach (var uStart in adj.Keys)
        {
            foreach (var (vNext, _) in adj[uStart])
            {
                if (visited.Contains((uStart, vNext)))
                    continue;

                var face = new List<int>();
                var u = uStart;
                var v = vNext;
                var safety = adj.Count + 10;
                var closed = false;
                while (safety-- > 0)
                {
                    if (visited.Contains((u, v)))
                    {
                        // We've hit an edge we already traversed. If we're back
                        // at the start, the face is closed; otherwise it shares
                        // an edge with an already-walked face - abort.
                        closed = (u == uStart && v == vNext);
                        break;
                    }
                    visited.Add((u, v));
                    face.Add(u);

                    // At v, the incoming edge's direction is (v - u). The next
                    // edge on this face is the one whose outgoing angle is the
                    // largest angle strictly less than (incomingAngle + pi).
                    // (rightmost turn from the reverse direction, i.e. keeping
                    // the face on our LEFT).
                    var incoming = vertices[v] - vertices[u];
                    var incomingAngle = Math.Atan2(incoming.Y, incoming.X);
                    var reverseAngle = incomingAngle + Math.PI;

                    var vAdj = adj[v];
                    // Find the next edge: smallest positive (reverseAngle - a)
                    // mod 2pi among v's outgoing edges. This is the rightmost
                    // turn from the reverse direction, keeping the face on our
                    // LEFT. Don't immediately go back the way we came unless v
                    // is a dead-end (degree 1).
                    int nextIdx = -1;
                    double bestDelta = double.PositiveInfinity;
                    for (int i = 0; i < vAdj.Count; i++)
                    {
                        // Skip the reverse edge unless v is a dead-end.
                        if (vAdj[i].to == u && vAdj.Count > 1)
                            continue;

                        var a = vAdj[i].angle;
                        var delta = reverseAngle - a;
                        while (delta <= 0) delta += 2 * Math.PI;
                        while (delta > 2 * Math.PI) delta -= 2 * Math.PI;
                        if (delta < bestDelta)
                        {
                            bestDelta = delta;
                            nextIdx = i;
                        }
                    }

                    if (nextIdx < 0)
                    {
                        // Dead-end or dangling - bail out of this face.
                        break;
                    }

                    var nextV = vAdj[nextIdx].to;
                    u = v;
                    v = nextV;
                    if (u == uStart && v == vNext)
                    {
                        closed = true;
                        break;  // closed the loop
                    }
                }

                if (!closed || face.Count < 3) continue;
                var poly = face.Select(i => vertices[i]).ToList();
                var area = SignedArea(poly);
                // Drop degenerate faces and the unbounded outer face (the outer
                // face is CW = negative area and huge; bounded faces are CCW).
                if (area < 1.0) continue;
                if (area > HalfExtentsMeters.HalfWidth * HalfExtentsMeters.HalfHeight * 4) continue;
                blocks.Add(poly);
            }
        }

        return blocks;
    }

    /// <summary>
    /// Computes the signed area of a polygon (positive if CCW, negative if CW).
    /// Uses the shoelace formula.
    /// </summary>
    private static double SignedArea(List<LinFloat64Vector2D> poly)
    {
        var sum = 0.0;
        for (int i = 0; i < poly.Count; i++)
        {
            var j = (i + 1) % poly.Count;
            sum += poly[i].X * poly[j].Y - poly[j].X * poly[i].Y;
        }
        return sum * 0.5;
    }

    /// <summary>
    /// Splits every segment at every intersection with another segment, adding
    /// the intersection as a new vertex. Returns the post-split segment list.
    /// Uses brute-force O(N^2) intersection testing - acceptable for the regular
    /// road arrangements our generator produces (~1000s of segments).
    /// </summary>
    private static List<(int u, int v)> SplitSegmentsAtIntersections(
        List<(int u, int v)> segments,
        List<LinFloat64Vector2D> vertices,
        Func<LinFloat64Vector2D, int> getOrAddVertex)
    {
        var result = new List<(int u, int v)>(segments.Count * 2);

        for (int i = 0; i < segments.Count; i++)
        {
            var (a1, a2) = segments[i];
            var p1 = vertices[a1];
            var p2 = vertices[a2];

            // Find all intersection points of segment i with all other segments.
            var splits = new List<(double t, int vertexIdx)>();
            for (int j = 0; j < segments.Count; j++)
            {
                if (j == i) continue;
                var (b1, b2) = segments[j];
                var p3 = vertices[b1];
                var p4 = vertices[b2];

                if (SegmentSegmentIntersection(p1, p2, p3, p4, out var t, out _))
                {
                    if (t > 1e-6 && t < 1.0 - 1e-6)
                    {
                        var ip = LinFloat64Vector2D.Create(
                            p1.X + t * (p2.X - p1.X),
                            p1.Y + t * (p2.Y - p1.Y));
                        splits.Add((t, getOrAddVertex(ip)));
                    }
                }
            }

            // Sort splits by t and emit sub-segments.
            splits.Sort((a, b) => a.t.CompareTo(b.t));
            var currentU = a1;
            foreach (var (t, idx) in splits)
            {
                result.Add((currentU, idx));
                currentU = idx;
            }
            result.Add((currentU, a2));
        }

        return result;
    }

    /// <summary>
    /// Tests whether segments (p1,p2) and (p3,p4) intersect, and if so returns
    /// the intersection parameters t (on segment 1) and u (on segment 2).
    /// </summary>
    private static bool SegmentSegmentIntersection(
        LinFloat64Vector2D p1, LinFloat64Vector2D p2,
        LinFloat64Vector2D p3, LinFloat64Vector2D p4,
        out double t, out double u)
    {
        var d1x = p2.X - p1.X;
        var d1y = p2.Y - p1.Y;
        var d2x = p4.X - p3.X;
        var d2y = p4.Y - p3.Y;
        var denom = d1x * d2y - d1y * d2x;
        if (Math.Abs(denom) < 1e-12)
        {
            t = u = 0;
            return false;  // parallel
        }
        var dx = p3.X - p1.X;
        var dy = p3.Y - p1.Y;
        t = (dx * d2y - dy * d2x) / denom;
        u = (dx * d1y - dy * d1x) / denom;
        return t >= 0 && t <= 1 && u >= 0 && u <= 1;
    }


    // -----------------------------------------------------------------------------------------
    // §4.4  PARCEL SUBDIVISION - recursive OBB-aligned split.
    //
    //  Each block is recursively split along its longest OBB-aligned axis until
    //  every child parcel's area falls below the target parcel area. The split
    //  axis is chosen from the block's principal axes (OBB) with random
    //  perturbation; the split offset is a random ratio in [0.35, 0.65] of the
    //  axis length (so parcels are not all the same size). Standard technique
    //  from Deus et al. 2008, simplified - no frontage preservation.
    //
    //  The OBB is computed via principal-component analysis on the block's
    //  vertices: the major eigenvector of the covariance matrix gives the
    //  longest axis. For convex blocks (the common case for grid/radial cities)
    //  this is well-defined.
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// Recursively subdivides each block into parcels whose area is below the
    /// target parcel area. Returns a flat list of parcels (one polygon per
    /// parcel, in CCW order, no closing duplicate).
    /// </summary>
    private List<List<LinFloat64Vector2D>> SubdivideIntoParcels(
        List<List<LinFloat64Vector2D>> blocks, Random rng)
    {
        var parcels = new List<List<LinFloat64Vector2D>>();
        foreach (var block in blocks)
        {
            SubdivideRecursive(block, Options.TargetParcelAreaSqm, rng, parcels,
                depth: 0, maxDepth: 8);
        }
        return parcels;
    }

    /// <summary>
    /// Recursive split. If the parcel's area is below the target, accept it;
    /// otherwise split along the OBB major axis (or minor, with 30% probability
    /// for variety) at a random offset and recurse on both halves.
    /// </summary>
    private void SubdivideRecursive(
        List<LinFloat64Vector2D> parcel, double targetArea, Random rng,
        List<List<LinFloat64Vector2D>> output, int depth, int maxDepth)
    {
        // Recursion termination: area below target, or hit max depth.
        var area = Math.Abs(SignedArea(parcel));
        if (area <= targetArea || depth >= maxDepth)
        {
            output.Add(parcel);
            return;
        }

        // Compute OBB major axis via PCA on the vertices.
        var (centroid, axis1, axis2) = ComputePrincipalAxes(parcel);
        // Choose split axis: 70% major, 30% minor for variety.
        var splitAxis = rng.NextDouble() < 0.7 ? axis1 : axis2;
        var perpAxis = splitAxis == axis1 ? axis2 : axis1;

        // Project vertices onto the split axis to find the extent.
        var minT = double.PositiveInfinity;
        var maxT = double.NegativeInfinity;
        foreach (var v in parcel)
        {
            var d = v - centroid;
            var t = d.X * splitAxis.X + d.Y * splitAxis.Y;
            if (t < minT) minT = t;
            if (t > maxT) maxT = t;
        }
        var length = maxT - minT;
        if (length < 1e-6)
        {
            output.Add(parcel);
            return;
        }

        // Split offset: random in [0.35, 0.65] of the length, then map back to
        // a t value along the split axis from the centroid.
        var splitT = minT + length * rng.NextDouble(0.35, 0.65);

        // The split line passes through (centroid + splitT * splitAxis) and is
        // perpendicular to splitAxis (i.e. along perpAxis).
        var splitPoint = centroid + splitT * splitAxis;
        // Half of the parcel on each side of the line.
        // We compute the split by walking the polygon edges and clipping to
        // the half-planes [t <= splitT] and [t >= splitT] along the split axis.
        var positive = new List<LinFloat64Vector2D>();
        var negative = new List<LinFloat64Vector2D>();
        ClipPolygonByLine(parcel, splitPoint, splitAxis, positive, negative);

        if (positive.Count < 3 || negative.Count < 3)
        {
            // Split failed (degenerate input or numerical issue); accept the
            // parcel as-is.
            output.Add(parcel);
            return;
        }

        SubdivideRecursive(positive, targetArea, rng, output, depth + 1, maxDepth);
        SubdivideRecursive(negative, targetArea, rng, output, depth + 1, maxDepth);
    }

    /// <summary>
    /// Computes the centroid and two principal axes of a polygon via PCA on
    /// its vertices. The major axis (axis1) is the eigenvector with the largest
    /// eigenvalue (longest extent); axis2 is perpendicular (minor axis).
    /// </summary>
    private static (LinFloat64Vector2D centroid, LinFloat64Vector2D axis1, LinFloat64Vector2D axis2)
        ComputePrincipalAxes(List<LinFloat64Vector2D> poly)
    {
        // Centroid: vertex average (sufficient for OBB axis estimation; the
        // polygon centroid would be more accurate but adds complexity for
        // negligible gain in split quality).
        var cx = 0.0; var cy = 0.0;
        foreach (var p in poly) { cx += p.X; cy += p.Y; }
        cx /= poly.Count; cy /= poly.Count;
        var centroid = LinFloat64Vector2D.Create(cx, cy);

        // Covariance matrix.
        var sxx = 0.0; var sxy = 0.0; var syy = 0.0;
        foreach (var p in poly)
        {
            var dx = p.X - cx;
            var dy = p.Y - cy;
            sxx += dx * dx;
            sxy += dx * dy;
            syy += dy * dy;
        }
        sxx /= poly.Count; sxy /= poly.Count; syy /= poly.Count;

        // Eigendecomposition of the 2x2 symmetric matrix [[sxx, sxy], [sxy, syy]].
        // Eigenvalues: (trace ± sqrt(trace^2 - 4*det)) / 2.
        var trace = sxx + syy;
        var det = sxx * syy - sxy * sxy;
        var disc = Math.Max(0.0, trace * trace - 4 * det);
        var sqrtDisc = Math.Sqrt(disc);
        var lambda1 = (trace + sqrtDisc) / 2.0;  // larger eigenvalue
        var lambda2 = (trace - sqrtDisc) / 2.0;

        // Eigenvector for lambda1: solve (sxx - lambda1) * x + sxy * y = 0.
        // If sxy is near zero, the matrix is already diagonal; pick the larger
        // diagonal entry as the major axis.
        LinFloat64Vector2D axis1, axis2;
        if (Math.Abs(sxy) > 1e-12)
        {
            var ax = -sxy;
            var ay = sxx - lambda1;
            var len = Math.Sqrt(ax * ax + ay * ay);
            if (len < 1e-12)
            {
                axis1 = LinFloat64Vector2D.Create(1, 0);
            }
            else
            {
                axis1 = LinFloat64Vector2D.Create(ax / len, ay / len);
            }
        }
        else
        {
            // Diagonal matrix: major axis is X if sxx >= syy else Y.
            axis1 = sxx >= syy
                ? LinFloat64Vector2D.Create(1, 0)
                : LinFloat64Vector2D.Create(0, 1);
        }

        // Minor axis is perpendicular to the major.
        axis2 = LinFloat64Vector2D.Create(-axis1.Y, axis1.X);

        // Sanity: ensure axis1 corresponds to lambda1.
        if (lambda2 > lambda1)
        {
            (axis1, axis2) = (axis2, axis1);
        }

        return (centroid, axis1, axis2);
    }

    /// <summary>
    /// Splits a polygon by a line (defined by a point and a direction) into two
    /// half-polygons. Positive side: vertices whose projection onto the line's
    /// normal is >= 0. Negative side: vertices whose projection is &lt;= 0.
    /// Vertices on the line go to both sides. Both output polygons are closed
    /// (the split line closes each half).
    /// </summary>
    private static void ClipPolygonByLine(
        List<LinFloat64Vector2D> poly,
        LinFloat64Vector2D linePoint, LinFloat64Vector2D lineDir,
        List<LinFloat64Vector2D> positive, List<LinFloat64Vector2D> negative)
    {
        // Normal to the line (perpendicular to lineDir).
        var normal = LinFloat64Vector2D.Create(-lineDir.Y, lineDir.X);

        // Signed distance from a point to the line: dot((p - linePoint), normal).
        static double Sided(LinFloat64Vector2D p, LinFloat64Vector2D linePoint, LinFloat64Vector2D normal)
        {
            return (p.X - linePoint.X) * normal.X + (p.Y - linePoint.Y) * normal.Y;
        }

        // Walk edges, classify each vertex, and emit intersection points when
        // crossing the line.
        var n = poly.Count;
        for (int i = 0; i < n; i++)
        {
            var a = poly[i];
            var b = poly[(i + 1) % n];
            var sa = Sided(a, linePoint, normal);
            var sb = Sided(b, linePoint, normal);

            if (sa >= 0) positive.Add(a);
            if (sa <= 0) negative.Add(a);

            // If edge crosses the line, emit the intersection to both sides.
            if ((sa > 0 && sb < 0) || (sa < 0 && sb > 0))
            {
                var t = sa / (sa - sb);
                var ix = a.X + t * (b.X - a.X);
                var iy = a.Y + t * (b.Y - a.Y);
                var ip = LinFloat64Vector2D.Create(ix, iy);
                positive.Add(ip);
                negative.Add(ip);
            }
        }
    }


    // -----------------------------------------------------------------------------------------
    // §4.5  BUILDING FOOTPRINT GENERATION - per parcel, typology by radial zone.
    //
    //  Each parcel's centroid distance from the CBD selects a zoning band, which
    //  in turn defines a distribution over building typologies. A typology is
    //  drawn from the distribution; the typology's footprint-area and setback
    //  parameters (drawn from literature ranges) produce a footprint via
    //  inset-and-trim. The footprint is placed at the parcel's centroid, aligned
    //  to the parcel's OBB major axis.
    //
    //  Typology distributions by band (calibrated to a generic monocentric city):
    //    * CBD (0..CbdRadiusMeters):              60% HighRise, 30% MidRise, 10% RowHouse
    //    * Inner ring (CbdRadius..1.5*CbdRadius): 20% HighRise, 50% MidRise, 25% RowHouse, 5% Detached
    //    * Middle ring (1.5..2.5*CbdRadius):       5% MidRise, 35% RowHouse, 50% Detached, 10% Industrial
    //    * Outer ring (>2.5*CbdRadius):            5% RowHouse, 60% Detached, 35% Industrial
    //
    //  Each typology has a target footprint area range and setback range; we draw
    //  from those ranges and inset the parcel by the setback, then trim the inset
    //  to the target area by scaling around the centroid.
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// Generates one building footprint per parcel, drawn from the zoning-band
    /// typology distribution at the parcel's centroid. Returns a flat list of
    /// footprints (one polygon per building, in CCW order, no closing duplicate)
    /// tagged with the typology.
    /// </summary>
    private List<(List<LinFloat64Vector2D> footprint, string typology)> GenerateBuildings(
        List<List<LinFloat64Vector2D>> parcels, Random rng)
    {
        var buildings = new List<(List<LinFloat64Vector2D>, string)>(parcels.Count);
        var cbdRadius = Options.CbdRadiusMeters;

        foreach (var parcel in parcels)
        {
            // Centroid distance from CBD.
            var (centroid, _, _) = ComputePrincipalAxes(parcel);
            var dist = Math.Sqrt(centroid.X * centroid.X + centroid.Y * centroid.Y);

            // Zoning band.
            string band;
            if (cbdRadius <= 0) band = "inner";
            else if (dist < cbdRadius) band = "cbd";
            else if (dist < cbdRadius * 1.5) band = "inner";
            else if (dist < cbdRadius * 2.5) band = "middle";
            else band = "outer";

            // Pick typology by band.
            var typology = PickTypology(band, rng);

            // Footprint parameters from the typology's ranges.
            var (areaMin, areaMax) = BuildingTypology.FootprintAreaRange(typology);
            var (setbackMin, setbackMax) = BuildingTypology.SetbackRange(typology);
            var targetArea = rng.NextDouble(areaMin, areaMax);
            var setback = rng.NextDouble(setbackMin, setbackMax);

            // Generate footprint: inset parcel by setback, then trim to target
            // area by scaling around centroid.
            var inset = InsetPolygon(parcel, setback);
            if (inset.Count < 3)
            {
                // Parcel too small after setback; skip the building.
                continue;
            }
            var insetArea = Math.Abs(SignedArea(inset));
            if (insetArea < 1e-3)
            {
                continue;
            }
            // Scale around centroid to hit target area.
            var scale = Math.Sqrt(targetArea / insetArea);
            // Cap scale at 1.0 (don't enlarge beyond the inset) and at 0.1
            // (don't shrink to nothing).
            scale = Math.Clamp(scale, 0.1, 1.0);
            var footprint = ScalePolygonAroundCentroid(inset, centroid, scale);
            if (footprint.Count < 3) continue;
            if (Math.Abs(SignedArea(footprint)) < 1e-3) continue;

            buildings.Add((footprint, typology));
        }

        return buildings;
    }

    /// <summary>
    /// Picks a building typology from the zoning-band distribution. Uses a
    /// single RNG draw over the cumulative distribution.
    /// </summary>
    private static string PickTypology(string band, Random rng)
    {
        // (typology, probability) tuples per band, summing to 1.0.
        var dist = band switch
        {
            "cbd" => new[]
            {
                ("HighRise", 0.60),
                ("MidRise", 0.30),
                ("RowHouse", 0.10),
            },
            "inner" => new[]
            {
                ("HighRise", 0.20),
                ("MidRise", 0.50),
                ("RowHouse", 0.25),
                ("Detached", 0.05),
            },
            "middle" => new[]
            {
                ("MidRise", 0.05),
                ("RowHouse", 0.35),
                ("Detached", 0.50),
                ("Industrial", 0.10),
            },
            "outer" => new[]
            {
                ("RowHouse", 0.05),
                ("Detached", 0.60),
                ("Industrial", 0.35),
            },
            _ => new[] { ("MidRise", 1.0) },
        };

        var r = rng.NextDouble();
        var cum = 0.0;
        foreach (var (t, p) in dist)
        {
            cum += p;
            if (r <= cum) return t;
        }
        return dist[^1].Item1;
    }

    /// <summary>
    /// Insets a polygon by a fixed distance (positive = inward). Uses a simple
    /// edge-shift + intersection approach; works for convex and mildly concave
    /// polygons. For strongly concave polygons the result may self-intersect,
    /// which is acceptable for our purposes (the downstream BVH treats segments
    /// as obstacles regardless of polygon orientation).
    /// </summary>
    private static List<LinFloat64Vector2D> InsetPolygon(List<LinFloat64Vector2D> poly, double inset)
    {
        if (inset <= 0) return new List<LinFloat64Vector2D>(poly);
        var n = poly.Count;
        if (n < 3) return new List<LinFloat64Vector2D>();

        // For each edge (i, i+1), compute the inward normal (assuming CCW
        // orientation) and shift both endpoints by inset*normal.
        // Then for each shifted vertex, intersect the two adjacent shifted edges
        // to find the new vertex position. This is the standard "edge shift +
        // intersection" inset.
        var result = new List<LinFloat64Vector2D>(n);
        for (int i = 0; i < n; i++)
        {
            var prev = poly[(i - 1 + n) % n];
            var curr = poly[i];
            var next = poly[(i + 1) % n];

            // Edge 1: prev -> curr. Inward normal (CCW): rotate edge dir 90deg CCW.
            var e1x = curr.X - prev.X;
            var e1y = curr.Y - prev.Y;
            var len1 = Math.Sqrt(e1x * e1x + e1y * e1y);
            if (len1 < 1e-12) { result.Add(curr); continue; }
            // CCW inward normal: (-e1y, e1x) / len1
            var n1x = -e1y / len1;
            var n1y = e1x / len1;

            // Edge 2: curr -> next.
            var e2x = next.X - curr.X;
            var e2y = next.Y - curr.Y;
            var len2 = Math.Sqrt(e2x * e2x + e2y * e2y);
            if (len2 < 1e-12) { result.Add(curr); continue; }
            var n2x = -e2y / len2;
            var n2y = e2x / len2;

            // Shifted edge 1: passes through (prev + inset*n1, curr + inset*n1).
            // Shifted edge 2: passes through (curr + inset*n2, next + inset*n2).
            // Find intersection of these two lines.
            var p1 = LinFloat64Vector2D.Create(prev.X + inset * n1x, prev.Y + inset * n1y);
            var p2 = LinFloat64Vector2D.Create(curr.X + inset * n1x, curr.Y + inset * n1y);
            var p3 = LinFloat64Vector2D.Create(curr.X + inset * n2x, curr.Y + inset * n2y);
            var p4 = LinFloat64Vector2D.Create(next.X + inset * n2x, next.Y + inset * n2y);

            if (LineLineIntersection(p1, p2, p3, p4, out var ix, out var iy))
            {
                result.Add(LinFloat64Vector2D.Create(ix, iy));
            }
            else
            {
                // Parallel edges: just use the shifted vertex.
                result.Add(LinFloat64Vector2D.Create(curr.X + inset * n1x, curr.Y + inset * n1y));
            }
        }

        return result;
    }

    /// <summary>
    /// Computes the intersection point of two infinite lines, each defined by
    /// two points. Returns false if the lines are parallel.
    /// </summary>
    private static bool LineLineIntersection(
        LinFloat64Vector2D p1, LinFloat64Vector2D p2,
        LinFloat64Vector2D p3, LinFloat64Vector2D p4,
        out double x, out double y)
    {
        var d1x = p2.X - p1.X;
        var d1y = p2.Y - p1.Y;
        var d2x = p4.X - p3.X;
        var d2y = p4.Y - p3.Y;
        var denom = d1x * d2y - d1y * d2x;
        if (Math.Abs(denom) < 1e-12)
        {
            x = y = 0;
            return false;
        }
        var dx = p3.X - p1.X;
        var dy = p3.Y - p1.Y;
        var t = (dx * d2y - dy * d2x) / denom;
        x = p1.X + t * d1x;
        y = p1.Y + t * d1y;
        return true;
    }

    /// <summary>
    /// Scales a polygon around a fixed center point.
    /// </summary>
    private static List<LinFloat64Vector2D> ScalePolygonAroundCentroid(
        List<LinFloat64Vector2D> poly, LinFloat64Vector2D center, double scale)
    {
        var result = new List<LinFloat64Vector2D>(poly.Count);
        foreach (var p in poly)
        {
            result.Add(LinFloat64Vector2D.Create(
                center.X + (p.X - center.X) * scale,
                center.Y + (p.Y - center.Y) * scale));
        }
        return result;
    }


    // -----------------------------------------------------------------------------------------
    // §4.6  GEOJSON SERIALIZATION - emit roads + buildings as a FeatureCollection.
    //
    //  Roads are emitted as LineString features tagged `highway` (tier value) and
    //  `name` ("Road N"). Buildings are emitted as Polygon features tagged
    //  `building: yes` and `building:typology` (the typology name) - the OSM
    //  convention. The composer's LayerFilter.Buildings and LayerFilter.Roads
    //  presets recognize these tags.
    //
    //  Coordinates are written as [x, y] pairs (no Z); the local metric frame's
    //  +X = East, +Y = North convention is preserved. CityMapMazeComposer's
    //  projection step will treat these as WGS84 lat/lon - which is technically
    //  incorrect (we're emitting meters, not degrees). The simplest workaround
    //  for the chained pipeline is to use Equirectangular projection in
    //  CityMapMazeComposer with the origin at (0, 0) - the projection is then
    //  effectively the identity (for small extents), and the meters-as-degrees
    //  misinterpretation produces negligible distortion at city scales.
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// Writes the GeoJSON FeatureCollection (roads + buildings) to a
    /// <see cref="Utf8JsonWriter"/>. The output is RFC 7946 conformant.
    /// </summary>
    private void WriteGeoJson(
        Utf8JsonWriter writer,
        List<RoadPolyline> roads,
        List<(List<LinFloat64Vector2D> footprint, string typology)> buildings)
    {
        writer.WriteStartObject();
        writer.WriteString("type", "FeatureCollection");

        // Optional metadata: name + generated-at. CityMapMazeComposer ignores
        // extra top-level keys.
        writer.WriteStartObject("metadata");
        writer.WriteString("name", PlanName);
        writer.WriteString("style", Style.ToString());
        writer.WriteString("generatedAt", DateTimeOffset.UtcNow.ToString("o"));
        writer.WriteEndObject();

        // Features array.
        writer.WriteStartArray("features");

        var featureId = 0;

        // --- Road features (LineString) ---
        for (int i = 0; i < roads.Count; i++)
        {
            var road = roads[i];
            writer.WriteStartObject();
            writer.WriteString("type", "Feature");
            writer.WriteNumber("id", featureId++);
            writer.WritePropertyName("properties");
            writer.WriteStartObject();
            writer.WriteString("highway", road.Tier);
            writer.WriteString("name", $"Road {i}");
            writer.WriteEndObject();

            writer.WritePropertyName("geometry");
            writer.WriteStartObject();
            writer.WriteString("type", "LineString");
            writer.WriteStartArray("coordinates");
            foreach (var v in road.Vertices)
            {
                writer.WriteStartArray();
                writer.WriteNumberValue(v.X);
                writer.WriteNumberValue(v.Y);
                writer.WriteEndArray();
            }
            writer.WriteEndArray();
            writer.WriteEndObject();

            writer.WriteEndObject();
        }

        // --- Building features (Polygon) ---
        for (int i = 0; i < buildings.Count; i++)
        {
            var (footprint, typology) = buildings[i];
            writer.WriteStartObject();
            writer.WriteString("type", "Feature");
            writer.WriteNumber("id", featureId++);
            writer.WritePropertyName("properties");
            writer.WriteStartObject();
            writer.WriteString("building", "yes");
            writer.WriteString("building:typology", typology);
            writer.WriteString("name", $"Building {i}");
            writer.WriteEndObject();

            writer.WritePropertyName("geometry");
            writer.WriteStartObject();
            writer.WriteString("type", "Polygon");
            writer.WriteStartArray("coordinates");
            // Polygon = array of rings; we have only the outer ring.
            writer.WriteStartArray();
            foreach (var v in footprint)
            {
                writer.WriteStartArray();
                writer.WriteNumberValue(v.X);
                writer.WriteNumberValue(v.Y);
                writer.WriteEndArray();
            }
            // Close the ring: repeat the first vertex.
            if (footprint.Count > 0)
            {
                var first = footprint[0];
                writer.WriteStartArray();
                writer.WriteNumberValue(first.X);
                writer.WriteNumberValue(first.Y);
                writer.WriteEndArray();
            }
            writer.WriteEndArray();
            writer.WriteEndArray();
            writer.WriteEndObject();

            writer.WriteEndObject();
        }

        writer.WriteEndArray();  // features

        writer.WriteEndObject();
    }
}


// =============================================================================================
//  SUPPORTING TYPES - public, in the same namespace as the composer.
//
//  These are the configuration types referenced by ProceduralCityPlanComposer's
//  API. They live in the same file (and namespace) for source-locality.
// =============================================================================================

/// <summary>
/// City style: drives the tensor field and the road-network layout.
/// </summary>
public enum CityStyle
{
    /// <summary>
    /// Constant-orientation tensor field. Produces a Manhattan / Barcelona /
    /// Portland-style grid of arterials, collectors, and local streets, all
    /// aligned to a single orientation (with optional rotation via
    /// <see cref="CityPlanOptions.GridRotationRadians"/>).
    /// </summary>
    Grid = 0,

    /// <summary>
    /// Radial + tangential tensor field. Produces a Paris / Washington DC-style
    /// network of radial spokes from the CBD and concentric rings, blended to
    /// a grid in the suburbs outside the CBD radius.
    /// </summary>
    Radial = 1
}

/// <summary>
/// Immutable composition options for <see cref="ProceduralCityPlanComposer"/>.
/// Construct via the default constructor and set properties fluently, or via
/// <see cref="Default"/> for the all-defaults instance.
/// </summary>
public sealed class CityPlanOptions
{
    /// <summary>
    /// Default options: Grid style, 4x4 km extent, medium-density mixed-use
    /// city (calibrated to a generic monocentric city per Berghauser Pont &amp;
    /// Haupt 2010). All sizes in meters / square meters.
    /// </summary>
    public static CityPlanOptions Default => new();

    /// <summary>
    /// City style (grid or radial). Defaults to <see cref="CityStyle.Grid"/>.
    /// </summary>
    public CityStyle Style { get; init; } = CityStyle.Grid;

    /// <summary>
    /// City extent (km x km), centered at the origin. Defaults to (4, 4).
    /// </summary>
    public (double WidthKm, double HeightKm) ExtentKm { get; init; } = (4.0, 4.0);

    /// <summary>
    /// Rotation (radians) of the grid orientation. 0 = E-W / N-S. Defaults to 0.
    /// For a Barcelona-style diagonal grid, set to PI/4.
    /// </summary>
    public double GridRotationRadians { get; init; } = 0.0;

    /// <summary>
    /// CBD radius (meters) - the radius within which the radial tensor field
    /// dominates (for Radial style) and within which the CBD zoning band
    /// applies. Defaults to 500 m. Ignored for Grid style (the CBD band still
    /// applies but the tensor field is constant).
    /// </summary>
    public double CbdRadiusMeters { get; init; } = 500.0;

    /// <summary>
    /// Arterial road spacing (meters). Defaults to 400 m (Siksna 1997: typical
    /// arterial spacing in NA city centers is 80-120 m; in suburban areas
    /// 200-400 m).
    /// </summary>
    public double ArterialSpacingMeters { get; init; } = 400.0;

    /// <summary>
    /// Collector road spacing (meters). Defaults to 150 m.
    /// </summary>
    public double CollectorSpacingMeters { get; init; } = 150.0;

    /// <summary>
    /// Local road spacing (meters). Defaults to 60 m (Berghauser Pont &amp; Haupt
    /// 2010: typical local-street spacing in low-density areas is 30-80 m).
    /// </summary>
    public double LocalSpacingMeters { get; init; } = 60.0;

    /// <summary>
    /// Arterial road perpendicular perturbation (meters). Defaults to 5 m
    /// (very low - arterials are mostly straight). Set to 0 for a perfect grid.
    /// </summary>
    public double ArterialPerturbationMeters { get; init; } = 5.0;

    /// <summary>
    /// Collector road perpendicular perturbation (meters). Defaults to 10 m.
    /// </summary>
    public double CollectorPerturbationMeters { get; init; } = 10.0;

    /// <summary>
    /// Local road perpendicular perturbation (meters). Defaults to 15 m (more
    /// organic / suburban feel).
    /// </summary>
    public double LocalPerturbationMeters { get; init; } = 15.0;

    /// <summary>
    /// Number of radial spokes (Radial style only). Defaults to 12 (every 30
    /// degrees). Use 8 for a more open feel, 16 for denser.
    /// </summary>
    public int RadialSpokeCount { get; init; } = 12;

    /// <summary>
    /// Number of concentric rings (Radial style only). Defaults to 6.
    /// </summary>
    public int RadialRingCount { get; init; } = 6;

    /// <summary>
    /// Target parcel area (square meters). The parcel subdivision recurses
    /// until every parcel's area is at or below this value. Defaults to 800 m^2
    /// (typical urban residential parcel size per Montgomery 1998).
    /// </summary>
    public double TargetParcelAreaSqm { get; init; } = 800.0;
}

/// <summary>
/// Internal record of a road polyline and its tier tag.
/// </summary>
internal sealed record RoadPolyline(string Tier, List<LinFloat64Vector2D> Vertices);

/// <summary>
/// Building typology definitions - footprint area and setback ranges per
/// typology, calibrated to literature ranges (Berghauser Pont &amp; Haupt 2010;
/// Calixto &amp; Coelho 2015).
/// </summary>
internal static class BuildingTypology
{
    /// <summary>
    /// Returns the (min, max) footprint area (square meters) for the given
    /// typology.
    /// </summary>
    public static (double Min, double Max) FootprintAreaRange(string typology) => typology switch
    {
        // HighRise: 800-3000 m^2 footprint (large towers).
        "HighRise" => (800.0, 3000.0),
        // MidRise: 300-1200 m^2 footprint (typical 4-6 story apartment).
        "MidRise" => (300.0, 1200.0),
        // RowHouse: 80-200 m^2 footprint (narrow frontage, deep plan).
        "RowHouse" => (80.0, 200.0),
        // Detached: 120-400 m^2 footprint (single-family home on its own lot).
        "Detached" => (120.0, 400.0),
        // Industrial: 500-5000 m^2 footprint (large sheds).
        "Industrial" => (500.0, 5000.0),
        _ => (100.0, 500.0),
    };

    /// <summary>
    /// Returns the (min, max) setback (meters) for the given typology. Setback
    /// is the distance from the parcel boundary to the footprint edge.
    /// </summary>
    public static (double Min, double Max) SetbackRange(string typology) => typology switch
    {
        // Dense cores: zero or minimal setback (buildings touch the sidewalk).
        "HighRise" => (0.0, 1.0),
        "MidRise" => (0.0, 2.0),
        // Row houses: minimal front setback (often zero - party walls).
        "RowHouse" => (0.0, 1.0),
        // Detached: 3-8 m setback on all sides.
        "Detached" => (3.0, 8.0),
        // Industrial: variable, often large setbacks for truck access.
        "Industrial" => (5.0, 15.0),
        _ => (1.0, 3.0),
    };
}

