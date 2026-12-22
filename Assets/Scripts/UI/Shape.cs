/*
╔═ Shape.cs ════════════════════════════════════════════════════════════════════════════
║  ui · icons
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Icons  →  every icon drawn by UIKit.IconImage
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;

namespace Driftward.UI
{
    /*
    ┏━ Shape ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  builds signed-distance shapes and combines them
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MakeCircle(float, float, float)             →  Sdf
    ┃      MakeBox(float, float, float, float, float)  →  Sdf
    ┃      MakePolygon(params float[])                 →  Sdf, convex, any winding
    ┃      MakeStar(float, float, float, float, int)   →  Sdf
    ┃      MakeUnion(Sdf, Sdf)                         →  Sdf
    ┃      MakeDifference(Sdf, Sdf)                    →  Sdf
    */
    public static class Shape
    {
        private const float MinimumLength = 1e-6f;
        private const float MinimumEllipseScale = 1e-4f;
        private const int CoordinatesPerVertex = 2;
        private const int FullTurnMultiplier = 2;
        private const int HalfSegmentDivisor = 2;
        private const float StarDistanceScaleAtPoint = 0.55f;
        private const float StarDistanceScaleBetweenPoints = 0.9f;
        private const float LeafOffsetX = 0.5f;
        private const float LeafOffsetY = 0.2f;
        private const float SmoothUnionMidpoint = 0.5f;
        private const float SmoothUnionSlope = 0.5f;

        private static float GetLength(float x, float y) => Mathf.Sqrt(x * x + y * y);

        public static Sdf MakeCircle(float cx, float cy, float radius) => (x, y) => GetLength(x - cx, y - cy) - radius;

        public static Sdf MakeBox(float cx, float cy, float hw, float hh, float cornerRadius) =>
            (x, y) => UISprites.GetRoundedBoxDistance(x - cx, y - cy, hw, hh, Mathf.Min(cornerRadius, Mathf.Min(hw, hh)));

        public static Sdf MakeCapsule(float ax, float ay, float bx, float by, float radius) => (x, y) =>
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
            float along = Mathf.Clamp01((pax * bax + pay * bay) / Mathf.Max(MinimumLength, bax * bax + bay * bay));
            return GetLength(pax - bax * along, pay - bay * along) - radius;
        };

        public static Sdf MakeRing(float cx, float cy, float radius, float halfWidth) => (x, y) => Mathf.Abs(GetLength(x - cx, y - cy) - radius) - halfWidth;

        /*
        ┌─ Shape ─────────────────────────────────────────
        │  outlines a tilted ellipse; the distance is approximate
        */
        public static Sdf MakeEllipseOutline(float cx, float cy, float rx, float ry, float halfWidth, float degrees)
        {
            float cosine = Mathf.Cos(degrees * Mathf.Deg2Rad), sine = Mathf.Sin(degrees * Mathf.Deg2Rad);
            return (x, y) =>
            {
                float dx = x - cx, dy = y - cy;
                float localX = dx * cosine + dy * sine, localY = -dx * sine + dy * cosine;
                float k = GetLength(localX / rx, localY / ry);
                // First-order distance: (k - 1) over the gradient's length.
                float gradient = GetLength(localX / (rx * rx), localY / (ry * ry)) / Mathf.Max(k, MinimumEllipseScale);
                return Mathf.Abs((k - 1f) / Mathf.Max(gradient, MinimumEllipseScale)) - halfWidth;
            };
        }

        public static Sdf MakeHalfPlaneAbove(float cx, float cy, float degrees)
        {
            float cosine = Mathf.Cos(degrees * Mathf.Deg2Rad), sine = Mathf.Sin(degrees * Mathf.Deg2Rad);
            return (x, y) => -(-(x - cx) * sine + (y - cy) * cosine);
        }

        public static Sdf MakePolygon(params float[] xy)
        {
            int vertexCount = xy.Length / CoordinatesPerVertex;
            float area = 0;
            for (int i = 0; i < vertexCount; i++)
            {
                int j = (i + 1) % vertexCount;
                area += xy[i * CoordinatesPerVertex] * xy[j * CoordinatesPerVertex + 1] - xy[j * CoordinatesPerVertex] * xy[i * CoordinatesPerVertex + 1];
            }

            float sign = area >= 0 ? 1f : -1f;
            return (x, y) =>
            {
                float inside = float.MinValue;
                float nearest = float.MaxValue;
                for (int i = 0; i < vertexCount; i++)
                {
                    int j = (i + 1) % vertexCount;
                    float ax = xy[i * CoordinatesPerVertex], ay = xy[i * CoordinatesPerVertex + 1], bx = xy[j * CoordinatesPerVertex], by = xy[j * CoordinatesPerVertex + 1];
                    float ex = bx - ax, ey = by - ay;
                    float len = Mathf.Max(MinimumLength, GetLength(ex, ey));
                    // Outward distance from this edge's line.
                    inside = Mathf.Max(inside, sign * ((x - ax) * ey - (y - ay) * ex) / len);
                    float along = Mathf.Clamp01(((x - ax) * ex + (y - ay) * ey) / (len * len));
                    nearest = Mathf.Min(nearest, GetLength(x - ax - ex * along, y - ay - ey * along));
                }

                return inside > 0 ? nearest : inside;
            };
        }

        /*
        ┌─ Shape ─────────────────────────────────────────
        │  makes a star with pointCount points
        ├─ in ────────────────────────────────────────────
        │      cx, cy, radius   float   centre and outer radius
        │      inner            float   inner radius as a share of radius
        │      pointCount       int     points
        */
        public static Sdf MakeStar(float cx, float cy, float radius, float inner, int pointCount) => (x, y) =>
        {
            float dx = x - cx, dy = y - cy;
            float angle = Mathf.Atan2(dx, dy); // 0 = straight up
            float seg = Mathf.PI * FullTurnMultiplier / pointCount;
            float offsetFromPoint = Mathf.Repeat(angle + seg / HalfSegmentDivisor, seg) - seg / HalfSegmentDivisor; // -seg/2..seg/2, 0 at a point
            float k = Mathf.Abs(offsetFromPoint) / (seg / HalfSegmentDivisor); // 0 at a point, 1 between points
            float edge = Mathf.Lerp(radius, radius * inner, k);
            return (GetLength(dx, dy) - edge) * Mathf.Lerp(StarDistanceScaleAtPoint, StarDistanceScaleBetweenPoints, k);
        };

        public static Sdf MakeLeaf(float cx, float cy, float radius) => MakeIntersection(MakeCircle(cx + radius * LeafOffsetX, cy - radius * LeafOffsetY, radius), MakeCircle(cx - radius * LeafOffsetX, cy + radius * LeafOffsetY, radius));

        public static Sdf MakeUnion(Sdf first, Sdf second) => (x, y) => Mathf.Min(first(x, y), second(x, y));

        public static Sdf MakeIntersection(Sdf first, Sdf second) => (x, y) => Mathf.Max(first(x, y), second(x, y));

        public static Sdf MakeDifference(Sdf shape, Sdf cutout) => (x, y) => Mathf.Max(shape(x, y), -cutout(x, y));

        public static Sdf MakeSmoothUnion(Sdf first, Sdf second, float k) => (x, y) =>
        {
            float da = first(x, y), db = second(x, y);
            float blend = Mathf.Clamp01(SmoothUnionMidpoint + SmoothUnionSlope * (db - da) / k);
            return Mathf.Lerp(db, da, blend) - k * blend * (1 - blend);
        };

        public static Sdf MakeRounded(Sdf shape, float radius) => (x, y) => shape(x, y) - radius;
    }
}
