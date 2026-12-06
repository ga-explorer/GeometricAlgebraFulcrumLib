using System.Numerics;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;

public static class RaylibDraw3D
{
    //------------------------------------------------------------------------------------
    // Basic 3D Shapes Drawing Functions
    //------------------------------------------------------------------------------------

    public static void Line(Vector3 startPos, Vector3 endPos, Color color)
    {
        Raylib.DrawLine3D(startPos, endPos, color);
    }

    public static void Point(Vector3 position, Color color)
    {
        Raylib.DrawPoint3D(position, color);
    }

    public static void Circle(Vector3 center, float radius, Vector3 rotationAxis, float rotationAngle, Color color)
    {
        Raylib.DrawCircle3D(center, radius, rotationAxis, rotationAngle, color);
    }

    public static void Triangle(Vector3 v1, Vector3 v2, Vector3 v3, Color color)
    {
        Raylib.DrawTriangle3D(v1, v2, v3, color);
    }

    public static void TriangleStrip(Vector3[] points, int pointCount, Color color)
    {
        Raylib.DrawTriangleStrip3D(points, pointCount, color);
    }

    public static void Cube(Vector3 position, float width, float height, float length, Color color)
    {
        Raylib.DrawCube(position, width, height, length, color);
    }

    public static void Cube(Vector3 position, Vector3 size, Color color)
    {
        Raylib.DrawCubeV(position, size, color);
    }

    public static void CubeWires(Vector3 position, float width, float height, float length, Color color)
    {
        Raylib.DrawCubeWires(position, width, height, length, color);
    }

    public static void CubeWires(Vector3 position, Vector3 size, Color color)
    {
        Raylib.DrawCubeWiresV(position, size, color);
    }

    public static void Sphere(Vector3 centerPos, float radius, Color color)
    {
        Raylib.DrawSphere(centerPos, radius, color);
    }

    public static void Sphere(Vector3 centerPos, float radius, int rings, int slices, Color color)
    {
        Raylib.DrawSphereEx(centerPos, radius, rings, slices, color);
    }

    public static void SphereWires(Vector3 centerPos, float radius, int rings, int slices, Color color)
    {
        Raylib.DrawSphereWires(centerPos, radius, rings, slices, color);
    }

    public static void Cylinder(Vector3 position, float radiusTop, float radiusBottom, float height, int slices, Color color)
    {
        Raylib.DrawCylinder(position, radiusTop, radiusBottom, height, slices, color);
    }

    public static void Cylinder(Vector3 startPos, Vector3 endPos, float startRadius, float endRadius, int sides, Color color)
    {
        Raylib.DrawCylinderEx(startPos, endPos, startRadius, endRadius, sides, color);
    }

    public static void CylinderWires(Vector3 position, float radiusTop, float radiusBottom, float height, int slices, Color color)
    {
        Raylib.DrawCylinderWires(position, radiusTop, radiusBottom, height, slices, color);
    }

    public static void CylinderWires(Vector3 startPos, Vector3 endPos, float startRadius, float endRadius, int sides, Color color)
    {
        Raylib.DrawCylinderWiresEx(startPos, endPos, startRadius, endRadius, sides, color);
    }

    public static void Capsule(Vector3 startPos, Vector3 endPos, float radius, int slices, int rings, Color color)
    {
        Raylib.DrawCapsule(startPos, endPos, radius, slices, rings, color);
    }

    public static void CapsuleWires(Vector3 startPos, Vector3 endPos, float radius, int slices, int rings, Color color)
    {
        Raylib.DrawCapsuleWires(startPos, endPos, radius, slices, rings, color);
    }

    public static void Plane(Vector3 centerPos, Vector2 size, Color color)
    {
        Raylib.DrawPlane(centerPos, size, color);
    }

    public static void Ray(Ray ray, Color color)
    {
        Raylib.DrawRay(ray, color);
    }

    public static void Grid(int slices, float spacing)
    {
        Raylib.DrawGrid(slices, spacing);
    }

    //------------------------------------------------------------------------------------
    // Model Drawing Functions
    //------------------------------------------------------------------------------------

    public static void Model(Model model, Vector3 position, float scale, Color tint)
    {
        Raylib.DrawModel(model, position, scale, tint);
    }

    public static void Model(Model model, Vector3 position, Vector3 rotationAxis, float rotationAngle, Vector3 scale, Color tint)
    {
        Raylib.DrawModelEx(model, position, rotationAxis, rotationAngle, scale, tint);
    }

    public static void ModelWires(Model model, Vector3 position, float scale, Color tint)
    {
        Raylib.DrawModelWires(model, position, scale, tint);
    }

    public static void ModelWires(Model model, Vector3 position, Vector3 rotationAxis, float rotationAngle, Vector3 scale, Color tint)
    {
        Raylib.DrawModelWiresEx(model, position, rotationAxis, rotationAngle, scale, tint);
    }

    public static void BoundingBox(BoundingBox box, Color color)
    {
        Raylib.DrawBoundingBox(box, color);
    }

    public static void Billboard(Camera3D camera, Texture2D texture, Vector3 position, float size, Color tint)
    {
        Raylib.DrawBillboard(camera, texture, position, size, tint);
    }

    public static void Billboard(Camera3D camera, Texture2D texture, Rectangle source, Vector3 position, Vector2 size, Color tint)
    {
        Raylib.DrawBillboardRec(camera, texture, source, position, size, tint);
    }

    public static void Billboard(Camera3D camera, Texture2D texture, Rectangle source, Vector3 position, Vector3 up, Vector2 size, Vector2 origin, float rotation, Color tint)
    {
        Raylib.DrawBillboardPro(camera, texture, source, position, up, size, origin, rotation, tint);
    }
}