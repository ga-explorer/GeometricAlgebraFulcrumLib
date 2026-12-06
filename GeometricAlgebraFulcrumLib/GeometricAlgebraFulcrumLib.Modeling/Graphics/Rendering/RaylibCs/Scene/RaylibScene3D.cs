using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Engine;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Materials;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Wrappers;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Scene;

public class RaylibScene3D(int screenWidth, int screenHeight) :
    IReadOnlyDictionary<string, RaylibRenderNode>,
    IDisposable
{
    private readonly Dictionary<string, RaylibRenderNode> _renderNodes = 
        new Dictionary<string, RaylibRenderNode>();
    
    public int ScreenWidth { get; } = screenWidth;

    public int ScreenHeight { get; } = screenHeight;

    public required RaylibCamera3D Camera { get; init; }

    public Vector3 LightPosition { get; set; }

    public int Count => _renderNodes.Count;

    public RaylibRenderNode this[string key] => _renderNodes[key];
    
    public IEnumerable<string> Keys => _renderNodes.Keys;
    
    public IEnumerable<RaylibRenderNode> Values => _renderNodes.Values;


    public RaylibScene3D ClearRenderNodes()
    {
        // Keep track of unloaded VaoIds to prevent double-freeing 
        // if multiple nodes share the same Mesh instance.
        var unloadedVaoIds = new HashSet<uint>();
        
        foreach (var node in _renderNodes.Values)
        {
            if (node.Mesh.VaoId != 0 && unloadedVaoIds.Add(node.Mesh.VaoId))
            {
                // Depending on your Raylib-cs version, this may require a ref parameter.
                // E.g., Mesh m = node.Mesh; Raylib.UnloadMesh(ref m);
                Raylib.UnloadMesh(node.Mesh);
            }
        }

        _renderNodes.Clear();
        return this;
    }
    
    public bool ContainsKey(string key)
    {
        return _renderNodes.ContainsKey(key);
    }

    public bool TryGetValue(string key, [MaybeNullWhen(false)] out RaylibRenderNode value)
    {
        return _renderNodes.TryGetValue(key, out value);
    }

    public RaylibScene3D AddRenderNode(string name, RaylibRenderNode renderNode)
    {
        _renderNodes.Add(name, renderNode);
        return this;
    }

    public RaylibScene3D AddMesh(string name, Mesh mesh, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var node = new RaylibRenderNode
        {
            Mesh = mesh,
            Material = material,
            Transform = transform,
            WorldBounds = mesh.GetBoundingBox(),
            BaseColor = baseColor
        };
        
        return AddRenderNode(name, node);
    }
    
    public RaylibScene3D AddCube(string name, float width, float height, float length, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.Cube(width, height, length);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddSphere(string name, float radius, int rings, int slices, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.Sphere(radius, rings, slices);
        return AddMesh(name, mesh, transform, baseColor, material);
    }
    
    public RaylibScene3D AddTorus(string name, float radius, float size, int radSeg, int sides, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.Torus(radius, size, radSeg, sides);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddCone(string name, float radius, float height, int slices, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.Cone(radius, height, slices);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddCylinder(string name, float radius, float height, int slices, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.Cylinder(radius, height, slices);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddHemiSphere(string name, float radius, int rings, int slices, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.HemiSphere(radius, rings, slices);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddTrefoilKnot(string name, float radius, float size, int radSeg, int sides, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.TrefoilKnot(radius, size, radSeg, sides);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddRectangle(string name, float width, float length, int resX, int resZ, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.Rectangle(width, length, resX, resZ);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddRegularPolygon(string name, int sides, float radius, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.RegularPolygon(sides, radius);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddGround(string name, float width, float length, int subdivisionsX, int subdivisionsZ, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.Ground(width, length, subdivisionsX, subdivisionsZ);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddDisc(string name, float radius, int tessellation, float arc, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.Disc(radius, tessellation, arc);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddDisc(string name, float radius, int tessellation, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        return AddDisc(name, radius, tessellation, MathF.PI * 2.0f, transform, baseColor, material);
    }

    public RaylibScene3D AddPolygon(string name, Vector2[] points, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.Polygon(points);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddCapsule(string name, float radius, float height, int slices, int rings, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.Capsule(radius, height, slices, rings);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddTorusKnot(string name, float radius, float tubeRadius, int tubularSegments, int radialSegments, int p, int q, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.TorusKnot(radius, tubeRadius, tubularSegments, radialSegments, p, q);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddLathe(string name, Vector2[] profile, int segments, float arc, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.Lathe(profile, segments, arc);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddLathe(string name, Vector2[] profile, int segments, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        return AddLathe(name, profile, segments, MathF.PI * 2.0f, transform, baseColor, material);
    }

    public RaylibScene3D AddTube(string name, Vector3[] path, float radius, int radialSegments, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.Tube(path, radius, radialSegments);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddExtrusion(string name, Vector2[] shape, Vector3[] path, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.Extrusion(shape, path);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddRibbon(string name, Vector3[][] paths, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.Ribbon(paths);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddTetrahedron(string name, float radius, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.Tetrahedron(radius);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddOctahedron(string name, float radius, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.Octahedron(radius);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddIcosahedron(string name, float radius, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.Icosahedron(radius);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddHeightMap(string name, Image heightmap, Vector3 size, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.HeightMap(heightmap, size);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public RaylibScene3D AddCubicMap(string name, Image cubicMap, Vector3 cubeSize, Matrix4x4 transform, Color baseColor, RaylibMaterial material)
    {
        var mesh = RaylibMeshUtils.CubicMap(cubicMap, cubeSize);
        return AddMesh(name, mesh, transform, baseColor, material);
    }

    public IEnumerator<KeyValuePair<string, RaylibRenderNode>> GetEnumerator()
    {
        return _renderNodes.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public void Dispose()
    {
        ClearRenderNodes();
        GC.SuppressFinalize(this);
    }
}