using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class AetherShape : MaskableGraphic
{
    public enum Geometry { Ring, Diamond, Hexagon, CutPanel }
    [Header("Geometria visual")]
    public Geometry geometry = Geometry.Ring;
    [Range(0f, 1f)] public float fill = 1f;
    [Range(0.01f, 1f)] public float thickness = 0.06f;
    [Range(8, 96)] public int segments = 64;
    public void SetFill(float value)
    {
        value = Mathf.Clamp01(value);
        if (Mathf.Abs(fill - value) < 0.001f) return;
        fill = value;
        SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        if (geometry == Geometry.CutPanel)
        {
            float cut = Mathf.Min(24f, Mathf.Min(r.width, r.height) * 0.2f);
            Vector2[] points = {
                new Vector2(r.xMin + cut, r.yMin), new Vector2(r.xMax - cut, r.yMin),
                new Vector2(r.xMax, r.yMin + cut), new Vector2(r.xMax, r.yMax - cut),
                new Vector2(r.xMax - cut, r.yMax), new Vector2(r.xMin + cut, r.yMax),
                new Vector2(r.xMin, r.yMax - cut), new Vector2(r.xMin, r.yMin + cut)
            };
            foreach (Vector2 point in points) vh.AddVert(point, color, Vector2.zero);
            for (int i = 1; i < points.Length - 1; i++) vh.AddTriangle(0, i, i + 1);
            return;
        }
        Vector2 center = r.center;
        float rx = r.width * 0.5f, ry = r.height * 0.5f;
        int n = geometry == Geometry.Diamond ? 4 : geometry == Geometry.Hexagon ? 6 : Mathf.Max(8, segments);
        float count = Mathf.Clamp01(fill) * n;
        for (int i = 0; i < n && i < count; i++)
        {
            float part = Mathf.Min(1f, count - i);
            float a = Mathf.PI * 0.5f - i * Mathf.PI * 2f / n;
            float b = Mathf.PI * 0.5f - (i + part) * Mathf.PI * 2f / n;
            Vector2 outerA = center + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
            Vector2 outerB = center + new Vector2(Mathf.Cos(b) * rx, Mathf.Sin(b) * ry);
            float inner = 1f - Mathf.Clamp(thickness, 0.01f, 1f);
            Vector2 innerA = center + (outerA - center) * inner;
            Vector2 innerB = center + (outerB - center) * inner;
            int start = vh.currentVertCount;
            vh.AddVert(outerA, color, Vector2.zero);
            vh.AddVert(outerB, color, Vector2.zero);
            vh.AddVert(innerB, color, Vector2.zero);
            vh.AddVert(innerA, color, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }
    }
}
