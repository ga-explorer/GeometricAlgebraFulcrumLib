// =============================================================================================
//  ProceduralCityPlanComposer.UsageExamples.cs
// ---------------------------------------------------------------------------------------------
//  Companion examples for ProceduralCityPlanComposer. Drop these snippets into
//  your own sample program (e.g. alongside the UavTrajectoryOptimization samples
//  that already consume PolygonMazeComposer / CityMapMazeComposer) to see the
//  full procedural pipeline in action.
//
//  Pipeline chain:
//
//     ProceduralCityPlanComposer        (this file - generates GeoJSON)
//                ↓
//     CityMapMazeComposer               (parses GeoJSON, projects, segments)
//                ↓
//     Float64LineSegment2DBvh           (drop-in replacement for the BVH
//                                       returned by PolygonMazeComposer)
//                ↓
//     VoronoiMazeSolver2D / PH-trajectory pipeline
// =============================================================================================

using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Polytopes.Space2D.Float64;

public static class ProceduralCityPlanComposerExamples
{
    // -----------------------------------------------------------------------------------------
    // EXAMPLE 1 - Minimum-viable pipeline: generate a Grid city plan, then feed
    // it straight into CityMapMazeComposer (no disk round-trip).
    //
    // The JsonDocument returned by Generate() plugs directly into CityMapMazeComposer's
    // GenerateFromText() factory - just serialize it to a string first.
    // -----------------------------------------------------------------------------------------

    public static Float64LineSegment2DBvh Example1_ChainedPipeline(int seed = 42)
    {
        // Stage 1: procedurally generate the city plan as GeoJSON.
        var planOptions = new CityPlanOptions
        {
            Style = CityStyle.Grid,
            ExtentKm = (2.0, 2.0),                  // 2 km x 2 km city
            ArterialSpacingMeters = 400.0,
            CollectorSpacingMeters = 150.0,
            LocalSpacingMeters = 60.0,
            TargetParcelAreaSqm = 800.0,
            CbdRadiusMeters = 300.0,
        };

        // Generate as JsonDocument (in-memory; no disk I/O).
        using var planJson = ProceduralCityPlanComposer.Generate(planOptions, seed);

        // Serialize to a string so we can hand it to CityMapMazeComposer.
        var geoJsonText = ProceduralCityPlanComposer.JsonSerialize(planJson);
        Console.WriteLine($"Generated plan: {geoJsonText.Length:N0} chars of GeoJSON");

        // Stage 2: feed the GeoJSON into CityMapMazeComposer.
        // IMPORTANT: the procedural composer emits coordinates in METERS (local
        // metric frame), not WGS84 degrees. To get an identity transform in
        // CityMapMazeComposer, override the origin to (0, 0) and use the
        // Equirectangular projection. The "lat/lon" in the GeoJSON are then
        // effectively meters, and the projection's R*cos(lat0) factor with
        // lat0 = 0 gives 1 meter per "degree" - exactly what we want.
        var mazeOptions = new CityMapComposerOptions
        {
            Filter = LayerFilter.All,
            Projection = MapProjectionMode.Equirectangular,
            SimplifyToleranceMeters = 0.5,
            MergeToleranceMeters = 0.05,
            // Override the origin to (0, 0) so the local frame is identity.
            OriginLatitude = 0.0,
            OriginLongitude = 0.0,
        };

        return CityMapMazeComposer.GenerateFromText(geoJsonText, mazeOptions);
    }


    // -----------------------------------------------------------------------------------------
    // EXAMPLE 2 - Generate a Radial (Paris-style) city, save to disk, then load
    // via CityMapMazeComposer. Useful when you want to inspect the GeoJSON in a
    // GIS tool (QGIS, geojson.io) before composing the BVH.
    // -----------------------------------------------------------------------------------------

    public static Float64LineSegment2DBvh Example2_RadialCityWithDiskRoundTrip(
        string geoJsonPath, int seed = 42)
    {
        var planOptions = new CityPlanOptions
        {
            Style = CityStyle.Radial,
            ExtentKm = (3.0, 3.0),
            CbdRadiusMeters = 500.0,
            RadialSpokeCount = 12,
            RadialRingCount = 6,
            LocalSpacingMeters = 80.0,        // looser suburban grid
            TargetParcelAreaSqm = 600.0,
        };

        var writtenPath = ProceduralCityPlanComposer.GenerateFile(
            geoJsonPath, planOptions, seed);
        Console.WriteLine($"Wrote plan to: {writtenPath}");

        // Now load it back via CityMapMazeComposer's file-path constructor.
        var mazeOptions = new CityMapComposerOptions
        {
            Filter = LayerFilter.All,
            Projection = MapProjectionMode.Equirectangular,
            SimplifyToleranceMeters = 0.5,
            MergeToleranceMeters = 0.05,
            OriginLatitude = 0.0,
            OriginLongitude = 0.0,
        };

        var composer = new CityMapMazeComposer(writtenPath, mazeOptions);
        Console.WriteLine(
            $"Loaded {composer.RawFeatures.Count} features from {writtenPath}, " +
            $"origin = ({composer.OriginLatitude:F4}, {composer.OriginLongitude:F4})");

        return composer.Compose();
    }


    // -----------------------------------------------------------------------------------------
    // EXAMPLE 3 - Buildings only (filter out roads), with a tight clip window
    // for a focused UAV obstacle scene. Useful for "urban canyon" trajectory
    // research.
    // -----------------------------------------------------------------------------------------

    public static Float64LineSegment2DBvh Example3_BuildingsOnlyClip(int seed = 42)
    {
        var planOptions = new CityPlanOptions
        {
            Style = CityStyle.Grid,
            ExtentKm = (2.0, 2.0),
            LocalSpacingMeters = 50.0,             // dense local grid for small parcels
            TargetParcelAreaSqm = 500.0,           // smaller parcels = more buildings
            CbdRadiusMeters = 400.0,
        };

        var geoJsonText = ProceduralCityPlanComposer.GenerateText(planOptions, seed);

        var mazeOptions = new CityMapComposerOptions
        {
            Filter = LayerFilter.Buildings,         // buildings only, no roads
            Projection = MapProjectionMode.Equirectangular,
            SimplifyToleranceMeters = 0.25,
            MergeToleranceMeters = 0.02,
            ClipHalfExtentsMeters = (250.0, 250.0), // 500 m x 500 m focus area
            OriginLatitude = 0.0,
            OriginLongitude = 0.0,
        };

        return CityMapMazeComposer.GenerateFromText(geoJsonText, mazeOptions);
    }


    // -----------------------------------------------------------------------------------------
    // EXAMPLE 4 - Generate multiple plans at different seeds, compare the
    // resulting BVHs. Demonstrates the deterministic reproducibility of the
    // composer.
    // -----------------------------------------------------------------------------------------

    public static void Example4_ReproducibilityCheck()
    {
        var options = new CityPlanOptions
        {
            Style = CityStyle.Grid,
            ExtentKm = (1.0, 1.0),
        };

        // Same seed -> same plan.
        var plan1 = ProceduralCityPlanComposer.GenerateText(options, 123);
        var plan2 = ProceduralCityPlanComposer.GenerateText(options, 123);
        Console.WriteLine($"Same-seed plans identical: {plan1 == plan2}");

        // Different seed -> different plan (but same statistical family).
        var plan3 = ProceduralCityPlanComposer.GenerateText(options, 456);
        Console.WriteLine($"Different-seed plans identical: {plan1 == plan3}");
        Console.WriteLine($"Plan 1 size: {plan1.Length:N0} chars");
        Console.WriteLine($"Plan 3 size: {plan3.Length:N0} chars");
    }


    // -----------------------------------------------------------------------------------------
    // EXAMPLE 5 - Reusable composer instance: generate multiple plans from one
    // composer, varying only the seed. Mirrors PolygonMazeComposer's reusability
    // contract.
    // -----------------------------------------------------------------------------------------

    public static IEnumerable<Float64LineSegment2DBvh> Example5_ReusableComposer(
        int count = 5, int baseSeed = 1000)
    {
        // Construct once - the configuration is immutable.
        var composer = new ProceduralCityPlanComposer(new CityPlanOptions
        {
            Style = CityStyle.Grid,
            ExtentKm = (1.5, 1.5),
            TargetParcelAreaSqm = 700.0,
        });

        var mazeOptions = new CityMapComposerOptions
        {
            Filter = LayerFilter.All,
            Projection = MapProjectionMode.Equirectangular,
            OriginLatitude = 0.0,
            OriginLongitude = 0.0,
        };

        // Generate many plans with fresh RNGs.
        for (int i = 0; i < count; i++)
        {
            using var plan = composer.ComposePlan(new Random(baseSeed + i));
            var text = ProceduralCityPlanComposer.JsonSerialize(plan);
            yield return CityMapMazeComposer.GenerateFromText(text, mazeOptions);
        }
    }


    // -----------------------------------------------------------------------------------------
    // EXAMPLE 6 - Custom typology distribution: override the default CBD band
    // with an all-industrial zoning profile for a "logistics district" plan.
    // Demonstrates how to subclass the composer for fine-grained control over
    // building typology selection.
    // -----------------------------------------------------------------------------------------

    public static Float64LineSegment2DBvh Example6_CustomTypologyDistribution(int seed = 42)
    {
        // For full custom-typology control you'd subclass ProceduralCityPlanComposer
        // and override the (private) PickTypology method. Since it's private, the
        // simplest path is to use the default composer with a small CBD radius
        // (so most parcels fall in the "outer" band, which is 35% industrial)
        // and accept the default distribution. The example below does that.
        //
        // For a true all-industrial plan, file an issue or fork the composer -
        // PickTypology is a small static method, easy to expose as overridable.
        var planOptions = new CityPlanOptions
        {
            Style = CityStyle.Grid,
            ExtentKm = (2.0, 2.0),
            CbdRadiusMeters = 100.0,    // very small CBD -> most of the city is "outer"
            TargetParcelAreaSqm = 2000.0, // larger parcels for industrial sheds
        };

        var geoJsonText = ProceduralCityPlanComposer.GenerateText(planOptions, seed);

        var mazeOptions = new CityMapComposerOptions
        {
            Filter = LayerFilter.Buildings,
            Projection = MapProjectionMode.Equirectangular,
            OriginLatitude = 0.0,
            OriginLongitude = 0.0,
        };

        return CityMapMazeComposer.GenerateFromText(geoJsonText, mazeOptions);
    }
}


// =============================================================================================
//  QUICK START
//  --------------------------------------------------------------------------------------------
//  1. Drop the three files into the project that hosts PolygonMazeComposer:
//       - CityMapMazeComposer.cs                (from the previous step)
//       - CityMapMazeComposer.UsageExamples.cs  (from the previous step)
//       - ProceduralCityPlanComposer.cs         (this file's main class)
//       - ProceduralCityPlanComposer.UsageExamples.cs  (this file)
//
//  2. Call Example1_ChainedPipeline() to see the full pipeline run end-to-end
//     with no disk I/O. The returned Float64LineSegment2DBvh is the same type
//     PolygonMazeComposer.GenerateMaze() returns - swap it in anywhere you
//     currently use the synthetic maze.
//
//  3. To inspect the GeoJSON, switch to Example2_RadialCityWithDiskRoundTrip
//     and open the saved file at https://geojson.io or in QGIS.
//
//  TUNING TIPS
//  -----------
//  * For denser obstacles: decrease LocalSpacingMeters (e.g. 40 m) and
//    TargetParcelAreaSqm (e.g. 400 m^2). More roads, smaller parcels, more
//    buildings.
//  * For more CBD-style density: increase CbdRadiusMeters (e.g. 1000 m) to
//    push more of the city into the high-rise/mid-rise zoning bands.
//  * For organic / non-grid feel: use CityStyle.Radial with high perturbation
//    (ArterialPerturbationMeters = 20, CollectorPerturbationMeters = 30).
//  * For a Barcelona-style diagonal grid: set GridRotationRadians = Math.PI / 4.
// =============================================================================================
