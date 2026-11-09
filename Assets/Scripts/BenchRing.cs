using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A ring drawn on the screen (the glow round a screw, a hole or a dirt spot; a tool's seat; "what's left"; the put-down
/// mark): a stroke of a fixed width in canvas units at any radius, solid or dashed 4 px on and 4 px off, and since 19 Oct
/// with an optional second band just inside it in another colour (the guide's ink inside its amber). Its mesh is built
/// again only when its shape or its colours change.
/// </summary>
public sealed class BenchRing : MaskableGraphic
{
    float radius = 20f, stroke = 3f, innerStroke;
    bool dashed;
    Color innerColour = Color.clear;

    /// <summary>The ring's radius (to the middle of its stroke, canvas units) and whether it is dashed, as last shaped (labs).</summary>
    public float Radius => radius;
    public bool Dashed => dashed;

    /// <summary>The ring's radius (to the middle of its stroke) and stroke, in canvas units, and whether it is dashed.</summary>
    public void Shape(float r, float s, bool d) => Shape(r, s, d, 0f, Color.clear);

    /// <summary>The same, with a band <paramref name="innerS"/> wide in <paramref name="innerC"/> just inside the stroke (its
    /// alpha follows the ring's colour alpha, so a breath or a fade takes both).</summary>
    public void Shape(float r, float s, bool d, float innerS, Color innerC)
    {
        r = Mathf.Max(1f, r);
        s = Mathf.Max(.5f, s);
        innerS = Mathf.Max(0f, innerS);
        if (Mathf.Abs(r - radius) < .1f && Mathf.Abs(s - stroke) < .05f && d == dashed && Mathf.Abs(innerS - innerStroke) < .05f && innerC == innerColour) return;
        radius = r;
        stroke = s;
        dashed = d;
        innerStroke = innerS;
        innerColour = innerC;
        float size = 2f * (r + s);
        rectTransform.sizeDelta = new Vector2(size, size);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        float inner = Mathf.Max(0f, radius - stroke * .5f), outer = radius + stroke * .5f;
        Band(vh, inner, outer, color);
        if (innerStroke > 0f)
        {
            Color c = innerColour;
            c.a *= color.a;
            Band(vh, Mathf.Max(0f, inner - innerStroke), inner, c);
        }
    }

    void Band(VertexHelper vh, float inner, float outer, Color32 c)
    {
        float mid = (inner + outer) * .5f;
        float circumference = 2f * Mathf.PI * Mathf.Max(1f, mid);
        if (!dashed)
        {
            int segments = Mathf.Clamp(Mathf.CeilToInt(circumference / 3f), 24, 180);
            for (int i = 0; i < segments; i++)
                Arc(vh, i * Mathf.PI * 2f / segments, (i + 1) * Mathf.PI * 2f / segments, inner, outer, c);
            return;
        }
        // 4 px on, 4 px off: a whole number of periods of about 8 px round the ring.
        int periods = Mathf.Max(6, Mathf.RoundToInt(circumference / 8f));
        float step = Mathf.PI * 2f / periods;
        for (int i = 0; i < periods; i++)
        {
            float a = i * step, m = a + step * .25f, b = a + step * .5f;
            Arc(vh, a, m, inner, outer, c);
            Arc(vh, m, b, inner, outer, c);
        }
    }

    static void Arc(VertexHelper vh, float a, float b, float inner, float outer, Color32 c)
    {
        Vector2 da = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), db = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
        int start = vh.currentVertCount;
        vh.AddVert(da * inner, c, Vector2.zero);
        vh.AddVert(da * outer, c, Vector2.zero);
        vh.AddVert(db * outer, c, Vector2.zero);
        vh.AddVert(db * inner, c, Vector2.zero);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start, start + 2, start + 3);
    }
}
