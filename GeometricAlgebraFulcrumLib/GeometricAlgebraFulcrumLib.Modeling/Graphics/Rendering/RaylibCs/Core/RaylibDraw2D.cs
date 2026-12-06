using System.Numerics;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;

public static class RaylibDraw2D
{
    //------------------------------------------------------------------------------------
    // Basic Shapes Drawing Functions
    //------------------------------------------------------------------------------------

    public static void Pixel(int posX, int posY, Color color)
    {
        Raylib.DrawPixel(posX, posY, color);
    }

    public static void Pixel(Vector2 position, Color color)
    {
        Raylib.DrawPixelV(position, color);
    }

    public static void Line(int startPosX, int startPosY, int endPosX, int endPosY, Color color)
    {
        Raylib.DrawLine(startPosX, startPosY, endPosX, endPosY, color);
    }

    public static void Line(Vector2 startPos, Vector2 endPos, Color color)
    {
        Raylib.DrawLineV(startPos, endPos, color);
    }

    public static void Line(Vector2 startPos, Vector2 endPos, float thick, Color color)
    {
        Raylib.DrawLineEx(startPos, endPos, thick, color);
    }

    public static void LineStrip(Vector2[] points, int pointCount, Color color)
    {
        Raylib.DrawLineStrip(points, pointCount, color);
    }

    public static void LineBezier(Vector2 startPos, Vector2 endPos, float thick, Color color)
    {
        Raylib.DrawLineBezier(startPos, endPos, thick, color);
    }

    public static void LineDashed(Vector2 startPos, Vector2 endPos, int dashSize, int spaceSize, Color color)
    {
        Raylib.DrawLineDashed(startPos, endPos, dashSize, spaceSize, color);
    }

    public static void Circle(int centerX, int centerY, float radius, Color color)
    {
        Raylib.DrawCircle(centerX, centerY, radius, color);
    }

    public static void Circle(Vector2 center, float radius, Color color)
    {
        Raylib.DrawCircleV(center, radius, color);
    }

    public static void CircleGradient(Vector2 center, float radius, Color inner, Color outer)
    {
        Raylib.DrawCircleGradient(center, radius, inner, outer);
    }

    public static void CircleSector(Vector2 center, float radius, float startAngle, float endAngle, int segments, Color color)
    {
        Raylib.DrawCircleSector(center, radius, startAngle, endAngle, segments, color);
    }

    public static void CircleSectorLines(Vector2 center, float radius, float startAngle, float endAngle, int segments, Color color)
    {
        Raylib.DrawCircleSectorLines(center, radius, startAngle, endAngle, segments, color);
    }

    public static void CircleLines(int centerX, int centerY, float radius, Color color)
    {
        Raylib.DrawCircleLines(centerX, centerY, radius, color);
    }

    public static void CircleLines(Vector2 center, float radius, Color color)
    {
        Raylib.DrawCircleLinesV(center, radius, color);
    }

    public static void Ellipse(int centerX, int centerY, float radiusH, float radiusV, Color color)
    {
        Raylib.DrawEllipse(centerX, centerY, radiusH, radiusV, color);
    }

    public static void Ellipse(Vector2 center, float radiusH, float radiusV, Color color)
    {
        Raylib.DrawEllipseV(center, radiusH, radiusV, color);
    }

    public static void EllipseLines(int centerX, int centerY, float radiusH, float radiusV, Color color)
    {
        Raylib.DrawEllipseLines(centerX, centerY, radiusH, radiusV, color);
    }

    public static void EllipseLines(Vector2 center, float radiusH, float radiusV, Color color)
    {
        Raylib.DrawEllipseLinesV(center, radiusH, radiusV, color);
    }

    public static void Ring(Vector2 center, float innerRadius, float outerRadius, float startAngle, float endAngle, int segments, Color color)
    {
        Raylib.DrawRing(center, innerRadius, outerRadius, startAngle, endAngle, segments, color);
    }

    public static void RingLines(Vector2 center, float innerRadius, float outerRadius, float startAngle, float endAngle, int segments, Color color)
    {
        Raylib.DrawRingLines(center, innerRadius, outerRadius, startAngle, endAngle, segments, color);
    }

    public static void Rectangle(int posX, int posY, int width, int height, Color color)
    {
        Raylib.DrawRectangle(posX, posY, width, height, color);
    }

    public static void Rectangle(Vector2 position, Vector2 size, Color color)
    {
        Raylib.DrawRectangleV(position, size, color);
    }

    public static void Rectangle(Rectangle rec, Color color)
    {
        Raylib.DrawRectangleRec(rec, color);
    }

    public static void Rectangle(Rectangle rec, Vector2 origin, float rotation, Color color)
    {
        Raylib.DrawRectanglePro(rec, origin, rotation, color);
    }

    public static void RectangleGradientV(int posX, int posY, int width, int height, Color top, Color bottom)
    {
        Raylib.DrawRectangleGradientV(posX, posY, width, height, top, bottom);
    }

    public static void RectangleGradientH(int posX, int posY, int width, int height, Color left, Color right)
    {
        Raylib.DrawRectangleGradientH(posX, posY, width, height, left, right);
    }

    public static void RectangleGradient(Rectangle rec, Color topLeft, Color bottomLeft, Color topRight, Color bottomRight)
    {
        Raylib.DrawRectangleGradientEx(rec, topLeft, bottomLeft, topRight, bottomRight);
    }

    public static void RectangleLines(int posX, int posY, int width, int height, Color color)
    {
        Raylib.DrawRectangleLines(posX, posY, width, height, color);
    }

    public static void RectangleLines(Rectangle rec, float lineThick, Color color)
    {
        Raylib.DrawRectangleLinesEx(rec, lineThick, color);
    }

    public static void RectangleRounded(Rectangle rec, float roundness, int segments, Color color)
    {
        Raylib.DrawRectangleRounded(rec, roundness, segments, color);
    }

    public static void RectangleRoundedLines(Rectangle rec, float roundness, int segments, Color color)
    {
        Raylib.DrawRectangleRoundedLines(rec, roundness, segments, color);
    }

    public static void RectangleRoundedLines(Rectangle rec, float roundness, int segments, float lineThick, Color color)
    {
        Raylib.DrawRectangleRoundedLinesEx(rec, roundness, segments, lineThick, color);
    }

    public static void Triangle(Vector2 v1, Vector2 v2, Vector2 v3, Color color)
    {
        Raylib.DrawTriangle(v1, v2, v3, color);
    }

    public static void TriangleLines(Vector2 v1, Vector2 v2, Vector2 v3, Color color)
    {
        Raylib.DrawTriangleLines(v1, v2, v3, color);
    }

    public static void TriangleFan(Vector2[] points, int pointCount, Color color)
    {
        Raylib.DrawTriangleFan(points, pointCount, color);
    }

    public static void TriangleStrip(Vector2[] points, int pointCount, Color color)
    {
        Raylib.DrawTriangleStrip(points, pointCount, color);
    }

    public static void Poly(Vector2 center, int sides, float radius, float rotation, Color color)
    {
        Raylib.DrawPoly(center, sides, radius, rotation, color);
    }

    public static void PolyLines(Vector2 center, int sides, float radius, float rotation, Color color)
    {
        Raylib.DrawPolyLines(center, sides, radius, rotation, color);
    }

    public static void PolyLines(Vector2 center, int sides, float radius, float rotation, float lineThick, Color color)
    {
        Raylib.DrawPolyLinesEx(center, sides, radius, rotation, lineThick, color);
    }

    //------------------------------------------------------------------------------------
    // Splines Drawing Functions
    //------------------------------------------------------------------------------------

    public static void SplineLinear(Vector2[] points, int pointCount, float thick, Color color)
    {
        Raylib.DrawSplineLinear(points, pointCount, thick, color);
    }

    public static void SplineBasis(Vector2[] points, int pointCount, float thick, Color color)
    {
        Raylib.DrawSplineBasis(points, pointCount, thick, color);
    }

    public static void SplineCatmullRom(Vector2[] points, int pointCount, float thick, Color color)
    {
        Raylib.DrawSplineCatmullRom(points, pointCount, thick, color);
    }

    public static void SplineBezierQuadratic(Vector2[] points, int pointCount, float thick, Color color)
    {
        Raylib.DrawSplineBezierQuadratic(points, pointCount, thick, color);
    }

    public static void SplineBezierCubic(Vector2[] points, int pointCount, float thick, Color color)
    {
        Raylib.DrawSplineBezierCubic(points, pointCount, thick, color);
    }

    public static void SplineSegmentLinear(Vector2 p1, Vector2 p2, float thick, Color color)
    {
        Raylib.DrawSplineSegmentLinear(p1, p2, thick, color);
    }

    public static void SplineSegmentBasis(Vector2 p1, Vector2 p2, Vector2 p3, Vector2 p4, float thick, Color color)
    {
        Raylib.DrawSplineSegmentBasis(p1, p2, p3, p4, thick, color);
    }

    public static void SplineSegmentCatmullRom(Vector2 p1, Vector2 p2, Vector2 p3, Vector2 p4, float thick, Color color)
    {
        Raylib.DrawSplineSegmentCatmullRom(p1, p2, p3, p4, thick, color);
    }

    public static void SplineSegmentBezierQuadratic(Vector2 p1, Vector2 c2, Vector2 p3, float thick, Color color)
    {
        Raylib.DrawSplineSegmentBezierQuadratic(p1, c2, p3, thick, color);
    }

    public static void SplineSegmentBezierCubic(Vector2 p1, Vector2 c2, Vector2 c3, Vector2 p4, float thick, Color color)
    {
        Raylib.DrawSplineSegmentBezierCubic(p1, c2, c3, p4, thick, color);
    }

    //------------------------------------------------------------------------------------
    // Texture Drawing Functions
    //------------------------------------------------------------------------------------

    public static void Texture(Texture2D texture, int posX, int posY, Color tint)
    {
        Raylib.DrawTexture(texture, posX, posY, tint);
    }

    public static void Texture(Texture2D texture, Vector2 position, Color tint)
    {
        Raylib.DrawTextureV(texture, position, tint);
    }

    public static void Texture(Texture2D texture, Vector2 position, float rotation, float scale, Color tint)
    {
        Raylib.DrawTextureEx(texture, position, rotation, scale, tint);
    }

    public static void Texture(Texture2D texture, Rectangle source, Vector2 position, Color tint)
    {
        Raylib.DrawTextureRec(texture, source, position, tint);
    }

    public static void Texture(Texture2D texture, Rectangle source, Rectangle dest, Vector2 origin, float rotation, Color tint)
    {
        Raylib.DrawTexturePro(texture, source, dest, origin, rotation, tint);
    }

    public static void TextureNPatch(Texture2D texture, NPatchInfo nPatchInfo, Rectangle dest, Vector2 origin, float rotation, Color tint)
    {
        Raylib.DrawTextureNPatch(texture, nPatchInfo, dest, origin, rotation, tint);
    }
}