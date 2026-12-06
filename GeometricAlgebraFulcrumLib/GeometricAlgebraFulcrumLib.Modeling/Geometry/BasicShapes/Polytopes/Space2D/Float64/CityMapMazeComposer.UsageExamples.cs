// =============================================================================================
//  CityMapMazeComposer.UsageExamples.cs
// ---------------------------------------------------------------------------------------------
//  Companion examples for CityMapMazeComposer. NOT part of the library - drop these
//  snippets into your own sample program (e.g. alongside the UavTrajectoryOptimization
//  samples that consume PolygonMazeComposer) to see the city-map composer in action.
//
//  Each example is wrapped in a static method so you can copy-paste individually.
// =============================================================================================

using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Polytopes.Space2D.Float64;

public static class CityMapMazeComposerExamples
{
    // -----------------------------------------------------------------------------------------
    // EXAMPLE 1 - Minimum-viable call: load a GeoJSON file, default options.
    //
    //  Drop the GeoJSON file (e.g. an Overpass API export, see EXAMPLE 4 for the query)
    //  next to your sample binary and call:
    // -----------------------------------------------------------------------------------------

    public static Float64LineSegment2DBvh Example1_Defaults(string geoJsonPath)
    {
        // Same return type as PolygonMazeComposer.Generate - drop-in replacement
        // for the synthetic composer's call site in UavTrajectoryOptimization.
        return CityMapMazeComposer.Generate(geoJsonPath);
    }


    // -----------------------------------------------------------------------------------------
    // EXAMPLE 2 - Buildings only, equirectangular projection, mild simplification.
    //
    //  Loads a Microsoft Global ML Building Footprints export (GeoJSON) and produces
    //  a BVH over the simplified building-wall segments. Useful for a "city canyon"
    //  obstacle scene.
    // -----------------------------------------------------------------------------------------

    public static Float64LineSegment2DBvh Example2_BuildingsOnly(string geoJsonPath)
    {
        var options = new CityMapComposerOptions
        {
            Filter = LayerFilter.Buildings,
            Projection = MapProjectionMode.Equirectangular,
            SimplifyToleranceMeters = 0.5,  // half-meter DP tolerance
            MergeToleranceMeters = 0.05,    // collapse near-coincident party walls
        };

        var composer = new CityMapMazeComposer(geoJsonPath, options);
        Console.WriteLine(
            $"Loaded {composer.RawFeatures.Count} features, " +
            $"origin = ({composer.OriginLatitude:F6}, {composer.OriginLongitude:F6}) deg");

        return composer.Compose();
    }


    // -----------------------------------------------------------------------------------------
    // EXAMPLE 3 - Buildings + roads from an OSM extract, clipped to a 1 km square
    // around the data centroid, ellipsoidal WGS84 ENU projection for GPS alignment.
    //
    //  Use this when the BVH must align with UAV GPS/IMU telemetry (the WGS84 ENU
    //  frame is the standard local-tangent-plane used in robotics).
    // -----------------------------------------------------------------------------------------

    public static Float64LineSegment2DBvh Example3_OsmFull(string geoJsonPath)
    {
        var options = new CityMapComposerOptions
        {
            Filter = LayerFilter.All,                 // buildings + roads + everything
            Projection = MapProjectionMode.Wgs84Enu,  // millimetric, GPS-aligned
            SimplifyToleranceMeters = 1.0,            // 1 m DP - good for roads
            ClipHalfExtentsMeters = (500.0, 500.0),   // 1 km x 1 km centered on origin
            MergeToleranceMeters = 1e-6,
        };

        var composer = new CityMapMazeComposer(geoJsonPath, options);
        return composer.Compose();
    }


    // -----------------------------------------------------------------------------------------
    // EXAMPLE 4 - Fetch GeoJSON from the Overpass API at runtime, compose in-memory.
    //
    //  Builds an Overpass QL query for a bounding box, POSTs it to the Overpass
    //  endpoint, and feeds the response body directly into the composer via
    //  GenerateFromText (no intermediate file on disk).
    //
    //  Bounding box is (south, west, north, east) in WGS84 degrees - e.g. a slice
    //  of downtown Nairobi:
    //     south = -1.2950, west = 36.8150, north = -1.2830, east = 36.8300
    // -----------------------------------------------------------------------------------------

    public static async Task<Float64LineSegment2DBvh> Example4_OverpassApiAsync(
        double south, double west, double north, double east)
    {
        // Overpass QL: every building and every highway in the bbox, as a GeoJSON
        // FeatureCollection. `out geom;` asks for full geometry on each way;
        // `out:json` selects the JSON envelope (compatible with GenerateFromText).
        //
        // NOTE: `out:json` returns Overpass's JSON envelope, which is NOT GeoJSON
        // directly - you must convert it (e.g. via osmtogeojson, or the inline
        // conversion below). The easiest path is to use the `out:json` form and
        // convert with a tiny helper, OR query an endpoint that returns native
        // GeoJSON (e.g. overpass turbo's /convert endpoint, or the Overpass
        // `out:xml` + osmtogeojson CLI).
        //
        // The query below uses the Overpass-QL `out:json` form. To use it with
        // CityMapMazeComposer you can either:
        //   (a) pipe through `osmtogeojson` (npm install -g osmtogeojson) and
        //       save the output as .geojson, then use Example1/2/3; or
        //   (b) use a runtime converter like NetTopologySuite.IO.GeoJSON +
        //       OsmSharp to do the conversion in-process.
        //
        // For brevity, this example assumes you have a function OsmJsonToGeoJson
        // that converts Overpass JSON to a GeoJSON string.
        var overpassQl = $@"
[out:json][timeout:60];
(
  way[""building""]({south:F6},{west:F6},{north:F6},{east:F6});
  relation[""building""]({south:F6},{west:F6},{north:F6},{east:F6});
  way[""highway""]({south:F6},{west:F6},{north:F6},{east:F6});
);
out geom;
";

        using var http = new HttpClient();
        var content = new StringContent(overpassQl, System.Text.Encoding.UTF8);
        // Pick a public endpoint or self-host one for production load.
        var resp = await http.PostAsync("https://overpass-api.de/api/interpreter", content);
        resp.EnsureSuccessStatusCode();
        var osmJson = await resp.Content.ReadAsStringAsync();

        // Convert Overpass JSON to GeoJSON (use osmtogeojson, OsmSharp, or your own).
        var geoJson = OsmJsonToGeoJson(osmJson);

        var options = new CityMapComposerOptions
        {
            Filter = LayerFilter.All,
            Projection = MapProjectionMode.Wgs84Enu,
            SimplifyToleranceMeters = 0.5,
        };

        return CityMapMazeComposer.GenerateFromText(geoJson, options);
    }

    // Stub - replace with your preferred OSM-to-GeoJSON converter (OsmSharp +
    // NetTopologySuite.IO.GeoJSON is the standard .NET path; or shell out to
    // the `osmtogeojson` CLI).
    private static string OsmJsonToGeoJson(string osmJson) =>
        throw new NotImplementedException(
            "Plug in OsmSharp + NetTopologySuite.IO.GeoJSON, or shell out to the " +
            "`osmtogeojson` CLI (npm install -g osmtogeojson).");


    // -----------------------------------------------------------------------------------------
    // EXAMPLE 5 - Custom layer filter (NYC PLUTO parcels by land-use code).
    //
    //  Demonstrates LayerFilter.Custom for non-OSM schemas. NYC OpenData's PLUTO
    //  dataset (https://www.nyc.gov/site/planning/data-maps/open-data/dwn-pluto-mappluto.page)
    //  exposes parcel polygons with a `landuse` property whose values are
    //  two-character codes ("01" = one/two-family, "05" = commercial, etc.).
    // -----------------------------------------------------------------------------------------

    public static Float64LineSegment2DBvh Example5_NycPlutoCommercial(string geoJsonPath)
    {
        var options = new CityMapComposerOptions
        {
            Filter = LayerFilter.Custom(feature =>
            {
                if (!feature.TryGetProperty("properties", out var props))
                    return false;
                if (!props.TryGetProperty("landuse", out var lu))
                    return false;
                // "05" = commercial, "06" = industrial - keep both as obstacle walls.
                var code = lu.GetString();
                return code == "05" || code == "06";
            }),
            Projection = MapProjectionMode.Wgs84Enu,
            SimplifyToleranceMeters = 0.25,
        };

        var composer = new CityMapMazeComposer(geoJsonPath, options);
        return composer.Compose();
    }
}


// =============================================================================================
//  WHERE TO DOWNLOAD CITY MAP DATA
//  --------------------------------------------------------------------------------------------
//  Pick the source that best matches your scene and license constraints. All sources
//  below export to GeoJSON (or trivially convert to it) so they plug straight into
//  CityMapMazeComposer.
//
//  OPENSTREETMAP (OSM) - the universal default
//    * Overpass API (ad-hoc queries by bbox or area):
//        https://overpass-api.de/api/interpreter
//        Mirror: https://overpass.kumi.systems/api/interpreter
//        Self-host: https://github.com/rolandwalker/overpass_server (Docker)
//        Use the Query Wizard at https://overpass-turbo.eu/ to build queries
//        visually, then Export -> GeoJSON.
//    * Geofabrik bulk extracts (.osm.pbf + .shp.zip, by country / region):
//        https://download.geofabrik.de/
//        Convert .osm.pbf -> GeoJSON with `osmtogeojson` (npm) or `ogr2ogr`.
//    * License: ODbL 1.0 (attribution required; derivative DBs must stay open).
//
//  MICROSOFT GLOBAL ML BUILDING FOOTPRINTS - 1.8B buildings, global
//    * GitHub release (per-country GeoJSON / Parquet / ID-geometry pairs):
//        https://github.com/microsoft/GlobalMLBuildingFootprints
//      - License: ODbL 1.0 (Microsoft adopted ODbL in 2023; previously Open Data
//        Commons Attribution). Citation: "Microsoft Building Footprints."
//    * Cloud-native mirror (Parquet, Quadkey-partitioned):
//        https://source.coop/hdx/microsoft-open-buildings/geoparquet/
//      - Same license; great for Athena / DuckDB / Spark queries.
//
//  GOOGLE OPEN BUILDINGS - 1.8B buildings in Africa, South Asia, SE Asia, LATAM
//    * Direct download (per S2 cell, GeoJSON / CSV):
//        https://sites.research.google/open-buildings/
//      - License: CC BY 4.0 (attribution required).
//      - Coverage complements Microsoft (Microsoft's coverage in those regions
//        is thinner).
//
//  ESRI ARCGIS LIVING ATLAS / ARCGIS HUB - curated city datasets
//    * Living Atlas (global layers, ArcGIS Online accounts):
//        https://livingatlas.arcgis.com/
//    * ArcGIS Hub Open Data portals (per-city):
//        https://hub.arcgis.com/search?categories=demographics
//      - Most large cities expose their building footprints, road centerlines,
//        and parcel layers as ArcGIS REST endpoints with a GeoJSON export option.
//        Examples: NYC OpenData, LA Open Data, City of Calgary, City of Vienna.
//      - Licenses vary per dataset (most are CC0 / CC-BY / PDDL).
//
//  US CENSUS TIGER/LINE - US roads, rails, address ranges
//    * Direct download (.shp.zip, by county / state):
//        https://www2.census.gov/geo/tiger/TIGER2024/
//      - License: public domain (US Government work).
//      - Convert .shp -> GeoJSON with `ogr2ogr -f GeoJSON out.geojson in.shp`.
//
//  OPENADDRESSES - global address points (no footprints, but useful for centroids)
//    * Direct download (per-state / per-country CSV):
//        https://openaddresses.io/
//      - License: various per source (most CC0).
//      - Use as a sparse obstacle set for "house-scale" navigation.
//
//  OSMNX (Python) - the easiest ad-hoc OSM extraction
//    * `pip install osmnx` then `ox.graph_from_place("Nairobi, Kenya",
//       network_type="drive")` or `ox.features_from_place(..., tags={"building":True})`.
//       Export with `gdf.to_file("out.geojson", driver="GeoJSON")`.
//    * Great for one-shot extracts at research scale; for production, switch
//      to direct Overpass calls (EXAMPLE 4 above).
//
//  RECOMMENDED STARTING POINT
//    For UAV trajectory research: use overpass-turbo.eu to visually select a
//    city block, Export -> GeoJSON, then call Example1_Defaults above. The
//    composer handles the rest.
// =============================================================================================
