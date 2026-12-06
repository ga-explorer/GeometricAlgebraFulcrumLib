// =============================================================================================
//  CityMapMazeComposer.cs
// ---------------------------------------------------------------------------------------------
//  Synthesis of 2D obstacle segments from REAL city-scale map data (buildings, roads,
//  parcels, walls, fences, etc.), emitted as a bounding-volume hierarchy (BVH) of line
//  segments - the SAME obstacle representation consumed by VoronoiMazeSolver2D and the
//  PH-trajectory pipeline (UavTrajectoryOptimization) as the synthetic PolygonMazeComposer.
//
//  The composer is the map-data analogue of PolygonMazeComposer: where the synthetic
//  composer emits concentric polygon walls with random doors, this composer reads a
//  GeoJSON FeatureCollection (the de-facto interchange format for OSM, Microsoft Global
//  ML Building Footprints, Esri Hub exports, and most city open-data portals), projects
//  the WGS84 lat/lon coordinates to a local metric frame (origin at the data centroid),
//  flattens every Polygon/MultiPolygon/LineString/MultiLineString feature to a list of
//  Float64LineSegment2D walls, optionally simplifies them with Douglas-Peucker, drops
//  near-duplicate coincident segments (the common case for buildings sharing a party
//  wall), and wraps the result in a Float64LineSegment2DBvh - drop-in compatible with
//  the synthetic composer's output.
//
//  COORDINATE FRAME
//  ----------------
//  WGS84 lat/lon (EPSG:4326, the only CRS GeoJSON guarantees per RFC 7946) is projected
//  to a local tangent-plane metric frame. Two projections are supported:
//    * Equirectangular (default): fast, closed-form, sub-percent distortion for city
//      extents (<50 km). x = (lon - lon0) cos(lat0) R, y = (lat - lat0) R, with
//      R = 6378137 m (WGS84 semi-major axis).
//    * WGS84 ENU: ellipsoidal, millimetric at any city extent; uses the full WGS84
//      ECEF -> ENU rotation. Recommended when the composer output must align with
//      GPS/IMU measurements or other georeferenced data.
//  In both cases the ORIGIN (0, 0) is the data centroid (or the caller-supplied origin,
//  if any), so the produced walls live in a small-range metric frame ideal for the
//  downstream BVH/Voronoi numerics.
//
//  FEATURE SELECTION
//  -----------------
//  GeoJSON features are filtered by an optional predicate over their `properties`
//  object. Two conveniences are pre-built:
//    * LayerFilter.Buildings - keep features tagged `building` (OSM convention) or
//      `building_id` / `bf` (Microsoft footprints convention).
//    * LayerFilter.Roads - keep features tagged `highway` (OSM) or `route`/`class`
//      (some city exports).
//  LayerFilter.All (default) keeps every feature; LayerFilter.None keeps nothing.
//  A caller-supplied Func<JsonElement, bool> overrides the conveniences for custom
//  schemas (e.g. NYC OpenData PLUTO `landuse = "05"`).
//
//  GEOMETRY HANDLING
//  -----------------
//   * Polygon: the outer ring AND every interior ring (hole) become walls. Holes are
//     NOT discarded - for a UAV obstacle set the hole boundary is itself an obstacle
//     (the inner face of a courtyard wall). The RFC 7946 right-hand-rule orientation
//     is irrelevant here: we only emit segments, not oriented faces.
//   * MultiPolygon: each constituent polygon is processed independently.
//   * LineString: each consecutive vertex pair becomes a segment. Roads, rivers,
//     walls, and fences land here.
//   * MultiLineString: each constituent line is processed independently.
//   * Point / MultiPoint: ignored (zero-extent features produce no segments). They
//     remain available on the composer's RawFeatures for callers that want them.
//   * GeometryCollection: each child geometry is processed in turn.
//
//  POST-PROCESSING
//  ---------------
//   1. Douglas-Peucker simplification (optional, default tolerance 0.0 = off). When
//      enabled, every polygon ring and every polyline is independently simplified
//      to within `SimplifyToleranceMeters`; rings are kept closed (last vertex ==
//      first vertex after simplification).
//   2. Bounding-box clip (optional, default off). When `ClipBoundsMeters` is set,
//      segments whose midpoint falls outside the rectangle [-cx, cx] x [-cy, cy]
//      (in the projected frame, centered at the origin) are dropped. Midpoint
//      clipping is intentional: it avoids splitting segments at the clip boundary
//      (which would produce stub walls) at the cost of letting an out-of-bounds
//      segment's in-bounds tail survive - the right trade-off for a maze boundary
//      (you want clean edges, not T-junctions).
//   3. Near-duplicate deduplication. Coincident segments (identical endpoints
//      within MergeToleranceMeters, in either order) collapse to one. This removes
//      the doubled party walls between adjacent buildings, the doubled block edges
//      where a road polygon and a parcel polygon coincide, and the OSM convention
//      of emitting both a way and its mirror. Default tolerance 1e-6 m.
//   4. Wrap in Float64LineSegment2DBvh - identical to PolygonMazeComposer's output.
//
//  FILE ORGANIZATION (mirrors PolygonMazeComposer's groupings)
//  ----------------------------------------------------------------
//   §1  Static convenience factories (Generate x4: path / path+options /
//        text+options / stream+options)
//   §2  Configuration properties (immutable after construction)
//   §3  Constructor - GeoJSON load, centroid & projection precompute
//   §4  Composition (Compose + the Simplify / Clip / Dedup helpers)
//   §5  Local types & helpers (options, layer filter, projection, DP, GeoJSON walk)
// =============================================================================================

using System.Text.Json;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Polytopes.Space2D.Float64;

/// <summary>
/// A composer that turns a GeoJSON FeatureCollection of city-scale map features
/// (buildings, roads, parcels, walls, fences, ...) into a
/// <see cref="Float64LineSegment2DBvh"/> - the same obstacle representation
/// consumed by <c>VoronoiMazeSolver2D</c> and the PH-trajectory pipeline as the
/// synthetic <see cref="PolygonMazeComposer"/>.
/// </summary>
/// <remarks>
/// ADDITIONAL NOTES:
/// <list type="bullet">
/// <item><b>Role.</b> Real-data analogue of <see cref="PolygonMazeComposer"/>: same
/// output contract (a <c>Float64LineSegment2DBvh</c> over wall segments), fed by
/// real map data instead of procedurally-generated concentric polygons. Drop-in
/// replacement for environment construction in the UAV trajectory pipeline when
/// a real city scene is required.</item>
/// <item><b>Input format.</b> GeoJSON (RFC 7946) - the universal interchange format
/// for OpenStreetMap exports, Microsoft Global ML Building Footprints, Esri Hub
/// downloads, and virtually every city open-data portal. The composer uses only
/// <c>System.Text.Json</c> (no third-party GIS libraries) so it adds no NuGet
/// dependencies to the consuming project.</item>
/// <item><b>Reusability.</b> All configuration is immutable; <see cref="Compose"/>
/// reads only the cached parse tree and the configuration, so one composer can
/// produce many BVHs (e.g. at different simplification tolerances) without
/// re-reading the file. The raw feature list is exposed via <see cref="RawFeatures"/>
/// for callers that want to inspect or re-filter the source data.</item>
/// <item><b>Reproducibility.</b> Deterministic given the same input file and
/// options: there is no randomness in the composition pipeline (compare
/// <see cref="PolygonMazeComposer"/>, whose door positions are random).</item>
/// <item><b>Coordinate frame.</b> Output points are in a local tangent-plane metric
/// frame centered at the data centroid (or a caller-supplied origin). +X = East,
/// +Y = North. Choose <see cref="MapProjectionMode"/> for the projection family;
/// <see cref="MapProjectionMode.Equirectangular"/> is the fast default,
/// <see cref="MapProjectionMode.Wgs84Enu"/> is the ellipsoid-accurate option.</item>
/// <item><b>Validation gaps.</b> The composer does not validate that the input
/// file is a valid FeatureCollection (it throws <see cref="FormatException"/> with
/// a descriptive message instead) and does not check the CRS field - RFC 7946
/// deprecates the CRS field and mandates WGS84, so non-WGS84 inputs (rare) will be
/// silently mis-projected.</item>
/// </list>
/// </remarks>
public class CityMapMazeComposer
{
    // =========================================================================================
    // §1. STATIC CONVENIENCE FACTORIES
    //
    //  One-shot variants of the composer workflow (construct + compose in a single
    //  call), differing only in the input source (file path / in-memory text /
    //  stream) and the configuration shape (positional common knobs vs. a full
    //  options object). The composer itself is reusable; these exist for call-site
    //  brevity - the UavTrajectoryOptimization samples use the two-step form
    //  (composer + Compose) to keep the composer's properties accessible (e.g.
    //  OriginLatitude / OriginLongitude for log files).
    // =========================================================================================

    /// <summary>
    /// One-shot composition from a GeoJSON file on disk, default options (all
    /// features, equirectangular projection, no simplification, no clip).
    /// </summary>
    /// <param name="geoJsonPath">Path to a UTF-8 GeoJSON FeatureCollection file.</param>
    /// <returns>BVH over the extracted wall segments (the obstacle set).</returns>
    public static Float64LineSegment2DBvh Generate(string geoJsonPath)
    {
        var composer = new CityMapMazeComposer(geoJsonPath);
        return composer.Compose();
    }

    /// <summary>
    /// One-shot composition from a GeoJSON file on disk with explicit options.
    /// </summary>
    /// <param name="geoJsonPath">Path to a UTF-8 GeoJSON FeatureCollection file.</param>
    /// <param name="options">Composition options (filter, projection, simplification,
    /// clip, dedup tolerance). Pass <c>null</c> for defaults.</param>
    /// <returns>BVH over the extracted wall segments (the obstacle set).</returns>
    public static Float64LineSegment2DBvh Generate(string geoJsonPath, CityMapComposerOptions? options)
    {
        var composer = new CityMapMazeComposer(geoJsonPath, options);
        return composer.Compose();
    }

    /// <summary>
    /// One-shot composition from an in-memory GeoJSON text string. Useful when the
    /// GeoJSON was fetched from the Overpass API or constructed programmatically.
    /// </summary>
    /// <param name="geoJsonText">A complete GeoJSON FeatureCollection document.</param>
    /// <param name="options">Composition options. Pass <c>null</c> for defaults.</param>
    /// <returns>BVH over the extracted wall segments (the obstacle set).</returns>
    public static Float64LineSegment2DBvh GenerateFromText(string geoJsonText, CityMapComposerOptions? options = null)
    {
        var composer = new CityMapMazeComposer(geoJsonText, options, fromText: true);
        return composer.Compose();
    }

    /// <summary>
    /// One-shot composition from a GeoJSON stream. The stream is read to
    /// completion and disposed by this call.
    /// </summary>
    /// <param name="geoJsonStream">A readable stream containing a GeoJSON
    /// FeatureCollection document.</param>
    /// <param name="options">Composition options. Pass <c>null</c> for defaults.</param>
    /// <returns>BVH over the extracted wall segments (the obstacle set).</returns>
    public static Float64LineSegment2DBvh GenerateFromStream(Stream geoJsonStream, CityMapComposerOptions? options = null)
    {
        var composer = new CityMapMazeComposer(geoJsonStream, options);
        return composer.Compose();
    }


    // =========================================================================================
    // §2. CONFIGURATION PROPERTIES (immutable after construction)
    //
    //  Three groups: the input descriptor (where the GeoJSON came from), the
    //  composition knobs (filter / projection / simplification / clip / dedup), and
    //  the cached parse artifacts (raw feature list, data centroid - computed once
    //  in the constructor and reused across Compose() calls).
    // =========================================================================================

    /// <summary>
    /// Path of the source GeoJSON file, or <c>null</c> when the composer was built
    /// from in-memory text or a stream.
    /// </summary>
    public string? GeoJsonPath { get; }

    /// <summary>
    /// Composition options in effect. Never <c>null</c> - the constructor fills in
    /// defaults for any unset field.
    /// </summary>
    public CityMapComposerOptions Options { get; }

    /// <summary>
    /// Projection family used to map WGS84 lat/lon to the local metric frame.
    /// Convenience accessor for <c>Options.Projection</c>.
    /// </summary>
    public MapProjectionMode Projection => Options.Projection;

    /// <summary>
    /// Layer filter selecting which GeoJSON features become walls. Convenience
    /// accessor for <c>Options.Filter</c>.
    /// </summary>
    public LayerFilter Filter => Options.Filter;

    /// <summary>
    /// Douglas-Peucker tolerance in METERS (in the projected frame). Zero disables
    /// simplification. Convenience accessor for <c>Options.SimplifyToleranceMeters</c>.
    /// </summary>
    public double SimplifyToleranceMeters => Options.SimplifyToleranceMeters;

    /// <summary>
    /// Half-extents of the optional rectangular clip window in the projected frame,
    /// centered at the origin (data centroid). <c>null</c> disables clipping.
    /// Convenience accessor for <c>Options.ClipHalfExtentsMeters</c>.
    /// </summary>
    public (double HalfWidth, double HalfHeight)? ClipHalfExtentsMeters => Options.ClipHalfExtentsMeters;

    /// <summary>
    /// Tolerance (meters) for the near-duplicate segment dedup pass. Convenience
    /// accessor for <c>Options.MergeToleranceMeters</c>.
    /// </summary>
    public double MergeToleranceMeters => Options.MergeToleranceMeters;

    /// <summary>
    /// Latitude (degrees, WGS84) of the local-frame origin. Defaults to the centroid
    /// of the bounding box of all features in the input; can be overridden via
    /// <see cref="CityMapComposerOptions.OriginLatitude"/>.
    /// </summary>
    public double OriginLatitude { get; }

    /// <summary>
    /// Longitude (degrees, WGS84) of the local-frame origin. Defaults to the centroid
    /// of the bounding box of all features in the input; can be overridden via
    /// <see cref="CityMapComposerOptions.OriginLongitude"/>.
    /// </summary>
    public double OriginLongitude { get; }

    /// <summary>
    /// Identifier string "CityMap_{featureCount}f" - a stable name for labeling /
    /// persistence (the UAV samples construct their own file names from the same
    /// properties instead).
    /// </summary>
    public string MapName => $"CityMap_{RawFeatures.Count}f";

    /// <summary>
    /// The raw GeoJSON features extracted from the input, in document order. Each
    /// entry is a <c>JsonElement</c> over the cached <c>JsonDocument</c> - treat
    /// them as read-only. Exposed for callers that want to re-filter, log, or
    /// re-project the source data without re-reading the file.
    /// </summary>
    public IReadOnlyList<JsonElement> RawFeatures { get; }

    /// <summary>
    /// The cached GeoJSON document. Held for the lifetime of the composer so that
    /// <see cref="RawFeatures"/> entries remain valid across multiple
    /// <see cref="Compose"/> calls.
    /// </summary>
    internal JsonDocument GeoJsonDocument { get; }


    // =========================================================================================
    // §3. CONSTRUCTOR - GEOJSON LOAD, CENTROID & PROJECTION PRECOMPUTE
    //
    //  Three constructor overloads (file path / in-memory text / stream) all funnel
    //  through a single core that:
    //   1. parses the GeoJSON document (cached for the composer's lifetime);
    //   2. walks the top-level FeatureCollection (or a single Feature / Geometry,
    //      for callers who skipped the FeatureCollection wrapper) collecting the
    //      raw feature list exposed via RawFeatures;
    //   3. computes the data centroid - the (lat, lon) pair used as the local-frame
    //      origin - from the bounding box of ALL coordinate pairs in the document
    //      (independent of the layer filter: the origin should describe the data
    //      extent, not the filtered subset, so the same origin is stable across
    //      filter changes);
    //   4. applies the caller's explicit origin override (if any).
    //  The constructor does NOT pre-project any coordinates - projection happens
    //  lazily inside Compose() so a single composer can be re-composed at different
    //  projection modes / clip windows without re-parsing.
    // =========================================================================================

    /// <summary>
    /// Constructs the composer from a GeoJSON file on disk.
    /// </summary>
    /// <param name="geoJsonPath">Path to a UTF-8 GeoJSON file.</param>
    /// <param name="options">Composition options. Pass <c>null</c> for defaults.</param>
    public CityMapMazeComposer(string geoJsonPath, CityMapComposerOptions? options = null)
        : this(File.OpenRead(geoJsonPath), options)
    {
        GeoJsonPath = geoJsonPath;
    }

    /// <summary>
    /// Internal constructor for the in-memory-text variant. The <paramref name="fromText"/>
    /// flag is a sentinel that distinguishes this overload from the stream one (the
    /// runtime picks the stream overload by signature when both apply, so we mark
    /// this one explicitly when calling from <see cref="GenerateFromText"/>).
    /// </summary>
    /// <param name="geoJsonText">A complete GeoJSON document.</param>
    /// <param name="options">Composition options. Pass <c>null</c> for defaults.</param>
    /// <param name="fromText">Must be <c>true</c> - sentinel selecting this
    /// overload.</param>
    public CityMapMazeComposer(string geoJsonText, CityMapComposerOptions? options, bool fromText)
        : this(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(geoJsonText)), options)
    {
        if (!fromText)
            throw new ArgumentOutOfRangeException(nameof(fromText),
                "The fromText sentinel must be true; this constructor is intended only for in-memory GeoJSON text. Use the (string path) overload for files.");
    }

    /// <summary>
    /// Constructs the composer from a GeoJSON stream. The stream is read to
    /// completion and disposed.
    /// </summary>
    /// <param name="geoJsonStream">A readable stream containing a GeoJSON document.</param>
    /// <param name="options">Composition options. Pass <c>null</c> for defaults.</param>
    public CityMapMazeComposer(Stream geoJsonStream, CityMapComposerOptions? options = null)
    {
        Options = options ?? CityMapComposerOptions.Default;

        // Parse with the document left accessible (cacheMode.UnsafeUseStreamAfterCompletion
        // would be wrong - we dispose the stream). LeaveOpen defaults to false: we own
        // the stream and want it disposed.
        using (geoJsonStream)
        {
            GeoJsonDocument = JsonDocument.Parse(
                geoJsonStream,
                new JsonDocumentOptions
                {
                    AllowTrailingCommas = true,
                    CommentHandling = JsonCommentHandling.Skip,
                    MaxDepth = 256
                }
            );
        }

        // Walk the top-level node - accept a FeatureCollection, a single Feature,
        // or a bare Geometry (the last two are technically non-conformant GeoJSON
        // but commonly produced by quick exports).
        RawFeatures = ExtractFeatures(GeoJsonDocument.RootElement);

        if (RawFeatures.Count == 0)
            throw new FormatException(
                "CityMapMazeComposer: the GeoJSON document contained no features " +
                "(expected a FeatureCollection with a non-empty 'features' array, " +
                "a single Feature, or a bare Geometry).");

        // Compute the data centroid from ALL coordinates in the document (independent
        // of the layer filter - see the section banner). The centroid is the
        // bounding-box center, NOT a vertex average: vertex averaging is biased by
        // dense geometry (a single curvy road contributes thousands of vertices).
        var (minLat, minLon, maxLat, maxLon, hasAny) = ComputeBounds(RawFeatures);
        if (!hasAny)
            throw new FormatException(
                "CityMapMazeComposer: no coordinate pairs found in any feature's geometry.");

        OriginLatitude = Options.OriginLatitude ?? (minLat + maxLat) / 2.0;
        OriginLongitude = Options.OriginLongitude ?? (minLon + maxLon) / 2.0;
    }


    // =========================================================================================
    // §4. COMPOSITION
    //
    //  Single-pass construction:
    //   1. for each raw feature: apply the layer filter; if accepted, walk the
    //      feature's geometry and emit projected segments into a flat list;
    //   2. optional Douglas-Peucker simplification of every ring / line (run BEFORE
    //      the segment list is built, so the simplifier can work on closed rings
    //      and polylines rather than disconnected segments);
    //   3. optional bounding-box clip (midpoint test - see the file header);
    //   4. near-duplicate deduplication (set of normalized endpoint pairs);
    //   5. wrap in Float64LineSegment2DBvh - the same BVH type returned by
    //      PolygonMazeComposer, drop-in for VoronoiMazeSolver2D.
    //  The method reads only immutable configuration and the cached parse tree -
    //  the composer instance is untouched, so repeated calls yield identical output
    //  (the pipeline is deterministic: compare PolygonMazeComposer, whose
    //  GenerateMaze is random).
    // =========================================================================================

    /// <summary>
    /// Composes the city-map wall set as a BVH of line segments: every accepted
    /// feature's geometry is flattened to wall segments, projected to the local
    /// metric frame, optionally simplified, optionally clipped, deduplicated, and
    /// wrapped in a <see cref="Float64LineSegment2DBvh"/>. See the section banner
    /// and the file header for the full pipeline and the design choices behind each
    /// post-processing step.
    /// </summary>
    /// <returns>BVH over the extracted wall segments (the obstacle set).</returns>
    public Float64LineSegment2DBvh Compose()
    {
        // The flat output list. Capacity is a rough guess (one feature contributes
        // 4-N segments on average; buildings ~4, roads ~30); the list grows as
        // needed. Pre-sizing avoids the first few reallocations for typical inputs.
        var segments = new List<Float64LineSegment2D>(RawFeatures.Count * 8);

        // --- Pass 1: feature walk + projection + (optional) simplification ---
        // For each raw feature: apply the filter, extract its geometry, project
        // every coordinate to the local metric frame, optionally simplify, and
        // emit segments. The walk produces one independent list of projected
        // vertices per ring (Polygon) or per line (LineString); segments are then
        // emitted by adjacent-pair iteration.
        foreach (var feature in RawFeatures)
        {
            if (!Filter.Accepts(feature))
                continue;

            var geometry = GetGeometryOfFeature(feature);
            if (geometry.ValueKind == JsonValueKind.Undefined)
                continue;

            foreach (var vertexLoop in ExtractProjectedVertexLoops(geometry))
            {
                // vertexLoop is one closed ring (Polygon) or one open polyline
                // (LineString), already projected and (if enabled) simplified.
                if (vertexLoop.Count < 2)
                    continue;

                // Emit consecutive-pair segments. The same index range handles both
                // cases:
                //  * Closed ring (Polygon): GeoJSON closes the ring by repeating the
                //    first vertex, so vertexLoop[^1] == vertexLoop[0]; the segment
                //    [count-2, count-1] is the closing edge back to the start, giving
                //    a full perimeter.
                //  * Open polyline (LineString): no closing duplicate; the segments
                //    form an open chain.
                var limit = vertexLoop.Count - 1;
                for (var i = 0; i < limit; i++)
                    segments.Add(
                        new Float64LineSegment2D(vertexLoop[i], vertexLoop[i + 1])
                    );
            }
        }

        if (segments.Count == 0)
            throw new InvalidOperationException(
                "CityMapMazeComposer.Compose: no segments were produced. Check the " +
                "LayerFilter and the input file's geometry types (Point/MultiPoint " +
                "features are intentionally skipped).");

        // --- Pass 2: bounding-box clip (optional) ---
        // Midpoint test: drop segments whose midpoint lies outside the clip
        // rectangle. Cheaper than full segment-rectangle clipping and avoids
        // producing stub walls at the clip boundary. See the file header.
        if (ClipHalfExtentsMeters is { } clip)
        {
            var halfW = clip.HalfWidth;
            var halfH = clip.HalfHeight;
            var filtered = new List<Float64LineSegment2D>(segments.Count);
            foreach (var s in segments)
            {
                var (p1, p2) = s;
                var mx = (p1.X + p2.X) * 0.5;
                var my = (p1.Y + p2.Y) * 0.5;
                if (mx >= -halfW && mx <= halfW && my >= -halfH && my <= halfH)
                    filtered.Add(s);
            }
            segments = filtered;
        }

        // --- Pass 3: near-duplicate deduplication ---
        // Normalize each segment to a (low, high) endpoint ordering, round to the
        // merge tolerance, and keep the first segment per key. This collapses
        // coincident party walls, doubled OSM ways, and the doubled edges where a
        // road polygon and a parcel polygon coincide. O(N) expected via a HashSet.
        if (MergeToleranceMeters > 0)
            segments = DeduplicateSegments(segments, MergeToleranceMeters);

        // Wrap in the BVH consumed downstream - identical to PolygonMazeComposer's
        // return value, so the composer is a drop-in replacement for environment
        // construction in the UAV trajectory pipeline.
        return new Float64LineSegment2DBvh(segments);
    }

    // -----------------------------------------------------------------------------------------
    // §4.1 Local helpers - projection, simplification, deduplication.
    //
    //  All helpers are private - the public surface is the Compose method and the
    //  configuration properties. They are defined as local functions where possible
    //  to keep the algorithm description and its implementation on the same screen.
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// Projects a WGS84 lat/lon pair (degrees) to the local metric frame (meters,
    /// +X = East, +Y = North, origin = <see cref="OriginLatitude"/> /
    /// <see cref="OriginLongitude"/>). Dispatches on <see cref="Projection"/>.
    /// </summary>
    private LinFloat64Vector2D ProjectLatLon(double latDeg, double lonDeg)
    {
        // Convert to radians once.
        var lat = latDeg * Math.PI / 180.0;
        var lon = lonDeg * Math.PI / 180.0;
        var lat0 = OriginLatitude * Math.PI / 180.0;
        var lon0 = OriginLongitude * Math.PI / 180.0;

        switch (Projection)
        {
            case MapProjectionMode.Equirectangular:
            {
                // Closed-form, fast, sub-percent distortion for <50 km extents.
                // x = (lon - lon0) * cos(lat0) * R
                // y = (lat - lat0) * R
                // R = WGS84 semi-major axis.
                const double r = 6378137.0;
                var x = (lon - lon0) * Math.Cos(lat0) * r;
                var y = (lat - lat0) * r;
                return LinFloat64Vector2D.Create(x, y);
            }
            case MapProjectionMode.Wgs84Enu:
            {
                // Full ellipsoidal ECEF -> ENU rotation. Millimetric at any city
                // extent. Constants: WGS84 (a = 6378137, 1/f = 298.257223563).
                const double a = 6378137.0;
                const double f = 1.0 / 298.257223563;
                var e2 = f * (2.0 - f); // first eccentricity squared

                var sinLat0 = Math.Sin(lat0);
                var cosLat0 = Math.Cos(lat0);
                var sinLon0 = Math.Sin(lon0);
                var cosLon0 = Math.Cos(lon0);

                // Prime-vertical radius of curvature at the origin.
                var n0 = a / Math.Sqrt(1.0 - e2 * sinLat0 * sinLat0);

                // ECEF of the origin (so we can subtract it).
                var x0 = n0 * cosLat0 * cosLon0;
                var y0 = n0 * cosLat0 * sinLon0;
                var z0 = n0 * (1.0 - e2) * sinLat0;

                // ECEF of the input point.
                var sinLat = Math.Sin(lat);
                var cosLat = Math.Cos(lat);
                var n = a / Math.Sqrt(1.0 - e2 * sinLat * sinLat);
                var x = n * cosLat * Math.Cos(lon) - x0;
                var y = n * cosLat * Math.Sin(lon) - y0;
                var z = n * (1.0 - e2) * sinLat - z0;

                // ENU rotation: the standard R(-90 around Z, then -90 around E after
                // translating to origin) matrix multiplied by (x, y, z). Drop Up.
                //   E = -sin(lon0)*x + cos(lon0)*y
                //   N = -sin(lat0)*cos(lon0)*x - sin(lat0)*sin(lon0)*y + cos(lat0)*z
                var east = -sinLon0 * x + cosLon0 * y;
                var north = -sinLat0 * cosLon0 * x - sinLat0 * sinLon0 * y + cosLat0 * z;
                return LinFloat64Vector2D.Create(east, north);
            }
            default:
                throw new InvalidOperationException(
                    $"CityMapMazeComposer: unknown projection mode {Projection}.");
        }
    }

    /// <summary>
    /// Walks a geometry element and yields one projected, optionally-simplified
    /// vertex loop per ring (Polygon / MultiPolygon) or per line
    /// (LineString / MultiLineString). Each yielded loop is a fresh list owned by
    /// the caller. Point / MultiPoint geometries yield nothing.
    /// </summary>
    private IEnumerable<List<LinFloat64Vector2D>> ExtractProjectedVertexLoops(JsonElement geometry)
    {
        var type = geometry.GetProperty("type").GetString();
        switch (type)
        {
            case "Point":
            case "MultiPoint":
                yield break;

            case "LineString":
                yield return ProcessLine(geometry.GetProperty("coordinates"));
                yield break;

            case "MultiLineString":
                foreach (var line in geometry.GetProperty("coordinates").EnumerateArray())
                    yield return ProcessLine(line);
                yield break;

            case "Polygon":
                foreach (var ring in geometry.GetProperty("coordinates").EnumerateArray())
                    yield return ProcessRing(ring);
                yield break;

            case "MultiPolygon":
                foreach (var polygon in geometry.GetProperty("coordinates").EnumerateArray())
                    foreach (var ring in polygon.EnumerateArray())
                        yield return ProcessRing(ring);
                yield break;

            case "GeometryCollection":
                foreach (var child in geometry.GetProperty("geometries").EnumerateArray())
                    foreach (var loop in ExtractProjectedVertexLoops(child))
                        yield return loop;
                yield break;

            default:
                // Unknown geometry type - silently skip (the composer's contract is
                // to be permissive: a single bad feature should not abort the whole
                // composition).
                yield break;
        }

        // -------- local processors (capture SimplifyToleranceMeters) --------

        // Process a LineString coordinate array: project every vertex, optionally
        // simplify, return the open polyline.
        List<LinFloat64Vector2D> ProcessLine(JsonElement coords)
        {
            var pts = new List<LinFloat64Vector2D>(8);
            foreach (var c in coords.EnumerateArray())
                pts.Add(ProjectLatLon(c[1].GetDouble(), c[0].GetDouble()));

            return SimplifyToleranceMeters > 0
                ? DouglasPeucker(pts, SimplifyToleranceMeters, isRing: false)
                : pts;
        }

        // Process a Polygon ring coordinate array: project every vertex, optionally
        // simplify (preserving the closing duplicate), return the closed ring.
        List<LinFloat64Vector2D> ProcessRing(JsonElement coords)
        {
            var pts = new List<LinFloat64Vector2D>(8);
            foreach (var c in coords.EnumerateArray())
                pts.Add(ProjectLatLon(c[1].GetDouble(), c[0].GetDouble()));

            return SimplifyToleranceMeters > 0
                ? DouglasPeucker(pts, SimplifyToleranceMeters, isRing: true)
                : pts;
        }
    }

    /// <summary>
    /// Douglas-Peucker simplification. Iterative (no recursion stack risk on long
    /// roads). When <paramref name="isRing"/> is true, the algorithm runs on the
    /// ring with its closing duplicate removed and re-appends the first vertex at
    /// the end, so the output remains a closed ring. The first and last vertices
    /// (or first vertex only, for rings) are always kept.
    /// </summary>
    /// <param name="points">Input vertices.</param>
    /// <param name="tolerance">Maximum perpendicular distance (meters) a dropped
    /// vertex may have from the simplified polyline.</param>
    /// <param name="isRing"><c>true</c> if <paramref name="points"/> is a closed
    /// ring (first == last vertex). The closing duplicate is removed before
    /// simplification and re-appended after.</param>
    private static List<LinFloat64Vector2D> DouglasPeucker(
        List<LinFloat64Vector2D> points, double tolerance, bool isRing)
    {
        if (points.Count <= 2)
            return new List<LinFloat64Vector2D>(points);

        // For rings: drop the closing duplicate, run on the open chain, re-close.
        // The "anchor" endpoints of a ring are arbitrary; the algorithm picks
        // points[0] and points[^1] of the opened ring as the initial anchors.
        // The ring-detection test uses the same IsNearZero idiom as the original
        // PolygonMazeComposer's SimplifySegments helper - robust to projection
        // floating-point drift.
        List<LinFloat64Vector2D> work;
        bool reopen = false;
        if (isRing && (points[0] - points[^1]).IsNearZero())
        {
            work = new List<LinFloat64Vector2D>(points);
            work.RemoveAt(work.Count - 1);
            reopen = true;
        }
        else
        {
            work = points;
        }

        if (work.Count <= 2)
            return reopen ? CloseRing(work) : new List<LinFloat64Vector2D>(work);

        // keep[i] == true  => vertex i survives the simplification.
        var keep = new bool[work.Count];
        keep[0] = true;
        keep[work.Count - 1] = true;

        // Stack of (lo, hi) index ranges to refine.
        var stack = new Stack<(int lo, int hi)>();
        stack.Push((0, work.Count - 1));

        var tol2 = tolerance * tolerance;

        while (stack.Count > 0)
        {
            var (lo, hi) = stack.Pop();
            if (hi - lo < 2)
                continue;

            var a = work[lo];
            var b = work[hi];

            // Find the vertex farthest from segment (a, b) in the open range.
            var maxD2 = -1.0;
            var maxIdx = -1;
            var dx = b.X - a.X;
            var dy = b.Y - a.Y;
            var segLen2 = dx * dx + dy * dy;

            for (var i = lo + 1; i < hi; i++)
            {
                var p = work[i];
                double d2;
                if (segLen2 < 1e-20)
                {
                    // Degenerate anchor segment: distance is just to point a.
                    var ex = p.X - a.X;
                    var ey = p.Y - a.Y;
                    d2 = ex * ex + ey * ey;
                }
                else
                {
                    // Perpendicular distance squared from p to line (a, b).
                    var t = ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / segLen2;
                    double projX, projY;
                    if (t < 0.0) { projX = a.X; projY = a.Y; }
                    else if (t > 1.0) { projX = b.X; projY = b.Y; }
                    else { projX = a.X + t * dx; projY = a.Y + t * dy; }
                    var ex = p.X - projX;
                    var ey = p.Y - projY;
                    d2 = ex * ex + ey * ey;
                }

                if (d2 > maxD2)
                {
                    maxD2 = d2;
                    maxIdx = i;
                }
            }

            if (maxD2 > tol2 && maxIdx >= 0)
            {
                keep[maxIdx] = true;
                stack.Push((lo, maxIdx));
                stack.Push((maxIdx, hi));
            }
            // else: every vertex in (lo, hi) is within tolerance of (a, b) -
            // leave them all dropped.
        }

        var result = new List<LinFloat64Vector2D>(work.Count);
        for (var i = 0; i < work.Count; i++)
            if (keep[i])
                result.Add(work[i]);

        return reopen ? CloseRing(result) : result;

        // Re-append the first vertex to close the ring. If simplification collapsed
        // the ring to a single point (shouldn't happen for valid input - a degenerate
        // ring with all coincident vertices), the result is a 2-point "ring" with
        // zero-length segments, which the caller's < 2 check rejects upstream.
        static List<LinFloat64Vector2D> CloseRing(List<LinFloat64Vector2D> pts)
        {
            if (pts.Count == 0 || (pts[0] - pts[^1]).IsNearZero())
                return pts;
            var closed = new List<LinFloat64Vector2D>(pts.Count + 1);
            closed.AddRange(pts);
            closed.Add(pts[0]);
            return closed;
        }
    }

    /// <summary>
    /// Near-duplicate segment deduplication. Each segment is normalized to a
    /// (low, high) endpoint ordering, both endpoints are quantized to the
    /// merge-tolerance grid, and the resulting 4-tuple key is added to a set;
    /// segments whose key was already seen are dropped. O(N) expected.
    /// </summary>
    /// <param name="segments">Input segments.</param>
    /// <param name="tolerance">Grid size (meters) for endpoint quantization.</param>
    private static List<Float64LineSegment2D> DeduplicateSegments(
        IReadOnlyList<Float64LineSegment2D> segments, double tolerance)
    {
        if (segments.Count == 0)
            return new List<Float64LineSegment2D>();

        // 1/tolerance: multiplying a coordinate (meters) by this gives the grid
        // cell index. Rounding to long quantizes; coordinates within `tolerance`
        // of each other collapse to the same cell.
        var inv = 1.0 / tolerance;

        // ValueTuple<long, long, long, long> provides correct structural hashing
        // and equality - no manual bit packing, no sign-bit traps, no collision
        // risk. The set is keyed by the NORMALIZED (low, high) endpoint ordering
        // so segments stored as (A -> B) and (B -> A) collide.
        var seen = new HashSet<(long lx, long ly, long hx, long hy)>();
        var result = new List<Float64LineSegment2D>(segments.Count);

        foreach (var s in segments)
        {
            // Deconstruct via the same pattern the original PolygonMazeComposer
            // uses (`var (q1, q2) = segmentList[i];`).
            var (a, b) = s;

            long ax = (long)Math.Round(a.X * inv);
            long ay = (long)Math.Round(a.Y * inv);
            long bx = (long)Math.Round(b.X * inv);
            long by = (long)Math.Round(b.Y * inv);

            // Normalize to (low, high) endpoint ordering so A->B and B->A
            // share a key. Tie-break on Y when Xs match (lexicographic order).
            (long lx, long ly, long hx, long hy) key =
                (ax < bx) || (ax == bx && ay <= by)
                    ? (ax, ay, bx, by)
                    : (bx, by, ax, ay);

            if (seen.Add(key))
                result.Add(s);
        }

        return result;
    }


    // =========================================================================================
    // §5. GEOJSON WALK HELPERS
    //
    //  Pure-JsonElement utilities used by the constructor (and re-usable by callers
    //  who want to re-walk the cached document). They are private because they
    //  encode the composer's specific GeoJSON tolerance (accept FeatureCollection,
    //  bare Feature, or bare Geometry) - callers wanting a generic walker should
    //  use System.Text.Json's DOM directly.
    // =========================================================================================

    /// <summary>
    /// Walks the top-level GeoJSON node and returns the flat list of feature
    /// elements. Accepts (in order of preference) a FeatureCollection, a single
    /// Feature, or a bare Geometry - the last two are non-conformant per RFC 7946
    /// but commonly produced by quick exports. A GeometryCollection at the top
    /// level is treated as one feature per child geometry.
    /// </summary>
    private static List<JsonElement> ExtractFeatures(JsonElement root)
    {
        var result = new List<JsonElement>();

        // A conformant document has a "type" property at the top level.
        if (!root.TryGetProperty("type", out var typeEl))
        {
            // No type - assume it's a FeatureCollection by default (most common
            // export shape) and try to read its features array directly.
            if (root.TryGetProperty("features", out var featuresEl)
                && featuresEl.ValueKind == JsonValueKind.Array)
            {
                result.AddRange(featuresEl.EnumerateArray());
            }
            return result;
        }

        var type = typeEl.GetString();
        switch (type)
        {
            case "FeatureCollection":
                if (root.TryGetProperty("features", out var featuresEl)
                    && featuresEl.ValueKind == JsonValueKind.Array)
                {
                    result.AddRange(featuresEl.EnumerateArray());
                }
                break;

            case "Feature":
                result.Add(root);
                break;

            // Bare geometry - wrap as a synthetic feature element by adding it
            // directly. Downstream code looks up `.geometry` on a feature, so we
            // must pretend the root IS a feature. The simplest way: re-add the
            // root and let GetGeometryOfFeature handle it.
            case "Point":
            case "MultiPoint":
            case "LineString":
            case "MultiLineString":
            case "Polygon":
            case "MultiPolygon":
            case "GeometryCollection":
                result.Add(root);
                break;
        }

        return result;
    }

    /// <summary>
    /// Returns the geometry element of a feature. For a real GeoJSON Feature
    /// this is the <c>geometry</c> property; for a bare Geometry (accepted by
    /// <see cref="ExtractFeatures"/>) the feature IS the geometry and is returned
    /// as-is. Returns <c>Undefined</c> if no geometry is found.
    /// </summary>
    private static JsonElement GetGeometryOfFeature(JsonElement feature)
    {
        if (feature.TryGetProperty("geometry", out var geom)
            && geom.ValueKind != JsonValueKind.Null)
            return geom;

        // Maybe the feature IS a bare geometry (has a "type" that names a
        // geometry, plus a "coordinates" or "geometries" property).
        if (feature.TryGetProperty("type", out var typeEl))
        {
            var t = typeEl.GetString();
            if (t is "Point" or "MultiPoint" or "LineString" or "MultiLineString"
                    or "Polygon" or "MultiPolygon" or "GeometryCollection")
                return feature;
        }

        return default;
    }

    /// <summary>
    /// Computes the (lat, lon) bounding box of all coordinate pairs in all
    /// features, ignoring layer filters. Used by the constructor to compute the
    /// local-frame origin (centroid of the bounding box). Returns
    /// <c>hasAny = false</c> if no coordinate pair was found in any feature.
    /// </summary>
    /// <remarks>
    /// IMPLEMENTATION: a recursive walk over the geometry's coordinates tree.
    /// GeoJSON coordinate arrays nest arbitrarily deep (Polygon = array of rings,
    /// MultiPolygon = array of polygons, etc.), but every LEAF array of length
    /// &gt;= 2 whose elements are numbers is a (lon, lat[, alt]) position. The
    /// walker tests for the "leaf" shape (number elements) to terminate.
    /// </remarks>
    private static (double minLat, double minLon, double maxLat, double maxLon, bool hasAny)
        ComputeBounds(IReadOnlyList<JsonElement> features)
    {
        double minLat = double.PositiveInfinity, maxLat = double.NegativeInfinity;
        double minLon = double.PositiveInfinity, maxLon = double.NegativeInfinity;
        var hasAny = false;

        foreach (var feature in features)
        {
            var geometry = GetGeometryOfFeature(feature);
            if (geometry.ValueKind == JsonValueKind.Undefined)
                continue;

            WalkGeometryCoordinates(geometry);
        }

        return (minLat, minLon, maxLat, maxLon, hasAny);

        // Local recursive walker. JsonElement is a struct passed by value; the
        // captured locals (minLat, etc.) are mutated via closure.
        void WalkGeometryCoordinates(JsonElement geometry)
        {
            if (!geometry.TryGetProperty("type", out var typeEl))
                return;
            var t = typeEl.GetString();

            // GeometryCollection: recurse on each child geometry.
            if (t == "GeometryCollection")
            {
                if (geometry.TryGetProperty("geometries", out var geoms)
                    && geoms.ValueKind == JsonValueKind.Array)
                {
                    foreach (var child in geoms.EnumerateArray())
                        WalkGeometryCoordinates(child);
                }
                return;
            }

            // All other geometry types have a "coordinates" property of arbitrary
            // depth. Walk it.
            if (!geometry.TryGetProperty("coordinates", out var coords))
                return;

            WalkCoordinatesNode(coords);
        }

        void WalkCoordinatesNode(JsonElement node)
        {
            if (node.ValueKind != JsonValueKind.Array)
                return;

            // Empty array - skip (can happen for empty geometries).
            if (node.GetArrayLength() == 0)
                return;

            // Is this a LEAF position? A leaf is an array of 2+ numbers.
            if (IsPosition(node))
            {
                // GeoJSON positions are (lon, lat[, alt]).
                var lon = node[0].GetDouble();
                var lat = node[1].GetDouble();
                if (lat < minLat) minLat = lat;
                if (lat > maxLat) maxLat = lat;
                if (lon < minLon) minLon = lon;
                if (lon > maxLon) maxLon = lon;
                hasAny = true;
                return;
            }

            // Otherwise: a nested array of coordinates. Recurse on each child.
            foreach (var child in node.EnumerateArray())
                WalkCoordinatesNode(child);
        }

        // A JsonElement is a (lon, lat) position iff it's an array of >= 2 numbers.
        static bool IsPosition(JsonElement node)
        {
            if (node.ValueKind != JsonValueKind.Array)
                return false;
            var len = node.GetArrayLength();
            if (len < 2)
                return false;
            // The first two elements must be numbers. (Altitude, if present, may
            // be a number or null; we don't care.)
            return node[0].ValueKind == JsonValueKind.Number
                && node[1].ValueKind == JsonValueKind.Number;
        }
    }
}


// =============================================================================================
//  SUPPORTING TYPES - public, in the same namespace as the composer.
//
//  These are the configuration types referenced by CityMapMazeComposer's API.
//  They live in the same file (and namespace) for source-locality; the original
//  PolygonMazeComposer file similarly keeps its helpers local to its namespace.
// =============================================================================================

/// <summary>
/// Projection family used by <see cref="CityMapMazeComposer"/> to map WGS84
/// lat/lon to the local metric frame.
/// </summary>
public enum MapProjectionMode
{
    /// <summary>
    /// Equirectangular projection centered at the data centroid. Closed-form,
    /// fast, sub-percent distortion for &lt;50 km extents. The default.
    /// x = (lon - lon0) * cos(lat0) * R, y = (lat - lat0) * R, R = 6378137 m.
    /// </summary>
    Equirectangular = 0,

    /// <summary>
    /// Full ellipsoidal WGS84 ECEF -> ENU rotation, with the origin at the data
    /// centroid. Millimetric at any city extent; recommended when the output
    /// must align with GPS/IMU measurements or other georeferenced data. Slower
    /// than <see cref="Equirectangular"/> (a few trig calls per vertex).
    /// </summary>
    Wgs84Enu = 1
}

/// <summary>
/// Immutable composition options for <see cref="CityMapMazeComposer"/>. Construct
/// via the default constructor and set properties fluently, or via
/// <see cref="Default"/> for the all-defaults instance. Null-valued properties
/// fall back to defaults at composition time.
/// </summary>
public sealed class CityMapComposerOptions
{
    /// <summary>
    /// Default options: equirectangular projection, all features, no
    /// simplification, no clip, 1e-6 m dedup tolerance.
    /// </summary>
    public static CityMapComposerOptions Default => new();

    /// <summary>
    /// Projection family. Defaults to <see cref="MapProjectionMode.Equirectangular"/>.
    /// </summary>
    public MapProjectionMode Projection { get; init; } = MapProjectionMode.Equirectangular;

    /// <summary>
    /// Layer filter selecting which GeoJSON features become walls. Defaults to
    /// <see cref="LayerFilter.All"/> (every feature).
    /// </summary>
    public LayerFilter Filter { get; init; } = LayerFilter.All;

    /// <summary>
    /// Douglas-Peucker tolerance (meters, in the projected frame). Zero (default)
    /// disables simplification. Typical values: 0.5 m for clean building
    /// footprints, 2.0 m for road polylines, 5.0 m for very aggressive
    /// decimation.
    /// </summary>
    public double SimplifyToleranceMeters { get; init; } = 0.0;

    /// <summary>
    /// Optional rectangular clip window in the projected frame, centered at the
    /// origin (data centroid). <c>null</c> (default) disables clipping. The
    /// half-extents are in meters; e.g. (250, 250) clips to a 500 m x 500 m square
    /// centered on the origin. Segments whose MIDPOINT falls outside the window
    /// are dropped - see the file header for the rationale.
    /// </summary>
    public (double HalfWidth, double HalfHeight)? ClipHalfExtentsMeters { get; init; }

    /// <summary>
    /// Tolerance (meters) for the near-duplicate segment dedup pass. Default
    /// 1e-6 (micrometer - collapses only truly coincident segments). Set higher
    /// (e.g. 0.05) to also collapse near-coincident party walls whose endpoints
    /// differ by a few centimeters (common when merging OSM and Microsoft Building
    /// Footprints data).
    /// </summary>
    public double MergeToleranceMeters { get; init; } = 1e-6;

    /// <summary>
    /// Optional override for the local-frame origin latitude (degrees, WGS84).
    /// <c>null</c> (default) uses the centroid of the bounding box of all
    /// features in the input. Set this when the composer's output must align
    /// with another dataset's coordinate frame (e.g. a previously-loaded
    /// reference map).
    /// </summary>
    public double? OriginLatitude { get; init; }

    /// <summary>
    /// Optional override for the local-frame origin longitude (degrees, WGS84).
    /// See <see cref="OriginLatitude"/>.
    /// </summary>
    public double? OriginLongitude { get; init; }
}

/// <summary>
/// Filter selecting which GeoJSON features become walls in
/// <see cref="CityMapMazeComposer"/>. Use the static presets
/// (<see cref="All"/>, <see cref="None"/>, <see cref="Buildings"/>,
/// <see cref="Roads"/>) or construct a <see cref="LayerFilter.Custom"/> with a
/// caller-supplied predicate for non-OSM schemas.
/// </summary>
public readonly struct LayerFilter
{
    // Pre-built predicates for the OSM / Microsoft Building Footprints conventions
    // (property keys commonly seen in real-world exports). The predicate inspects
    // the feature's `properties` object and returns true if the feature should be
    // included as a wall.

    private readonly Func<JsonElement, bool>? _predicate;

    private LayerFilter(Func<JsonElement, bool>? predicate) => _predicate = predicate;

    /// <summary>
    /// Accept every feature regardless of properties. The default filter.
    /// </summary>
    public static LayerFilter All { get; } = new(_ => true);

    /// <summary>
    /// Accept no features. Useful for callers who want to set up a composer with
    /// a custom filter programmatically before composing.
    /// </summary>
    public static LayerFilter None { get; } = new(_ => false);

    /// <summary>
    /// Accept features tagged as buildings. Recognizes the OSM convention
    /// (property `building` exists) and the Microsoft Global ML Building
    /// Footprints convention (property `building_id` or `bf` exists).
    /// </summary>
    public static LayerFilter Buildings { get; } = new(feature =>
    {
        if (!feature.TryGetProperty("properties", out var props))
            return false;
        if (props.ValueKind != JsonValueKind.Object)
            return false;
        return props.TryGetProperty("building", out _)
            || props.TryGetProperty("building_id", out _)
            || props.TryGetProperty("bf", out _);
    });

    /// <summary>
    /// Accept features tagged as roads. Recognizes the OSM convention
    /// (property `highway` exists) and the city-export convention (property
    /// `route` or `class` exists).
    /// </summary>
    public static LayerFilter Roads { get; } = new(feature =>
    {
        if (!feature.TryGetProperty("properties", out var props))
            return false;
        if (props.ValueKind != JsonValueKind.Object)
            return false;
        return props.TryGetProperty("highway", out _)
            || props.TryGetProperty("route", out _)
            || props.TryGetProperty("class", out _);
    });

    /// <summary>
    /// Accept features matching a caller-supplied predicate. The predicate
    /// receives the feature element (an object with `type`, `geometry`,
    /// `properties`); typical implementation inspects `properties` for a custom
    /// schema key (e.g. NYC PLUTO `landuse = "05"` for commercial parcels).
    /// </summary>
    /// <param name="predicate">Returns <c>true</c> to accept the feature as a
    /// wall.</param>
    public static LayerFilter Custom(Func<JsonElement, bool> predicate)
        => new(predicate ?? throw new ArgumentNullException(nameof(predicate)));

    /// <summary>
    /// Tests whether a feature is accepted by this filter. Called once per
    /// feature during <see cref="CityMapMazeComposer.Compose"/>.
    /// </summary>
    public bool Accepts(JsonElement feature)
        => _predicate?.Invoke(feature) ?? true;
}
