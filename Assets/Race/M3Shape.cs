using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Draws Material 3 Expressive shapes: rounded boxes and pills, or lobed shapes that can morph into each other.
[RequireComponent(typeof(CanvasRenderer))]
public class M3Shape : MaskableGraphic
{
    public enum Form { Rounded, Circle, Cookie, Clover, Sunny, Burst }

    public Form form = Form.Rounded;
    [Header("Rounded")]
    public float topRadius = 28f;
    public float bottomRadius = 28f;
    [Header("Morph and spin (lobed shapes)")]
    public Form morphTo = Form.Circle;
    [Range(0f, 1f)] public float morph;
    public float spin;

    static readonly List<Vector2> outline = new List<Vector2>();

    public void Morph(Form from, Form to, float amount, float degrees)
    {
        form = from;
        morphTo = to;
        morph = amount;
        spin = degrees;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        outline.Clear();
        Rect rect = GetPixelAdjustedRect();
        if (form == Form.Rounded) AddRounded(rect);
        else AddLobed(rect);

        // A thin see-through rim keeps the edges smooth.
        float soft = 0.6f / Mathf.Max(0.01f, canvas != null ? canvas.scaleFactor : 1f);
        Color32 solid = color;
        Color32 clear = solid;
        clear.a = 0;

        int count = outline.Count;
        mesh.AddVert(rect.center, solid, Vector2.zero);
        for (int i = 0; i < count; i++)
        {
            Vector2 along = outline[(i + 1) % count] - outline[(i + count - 1) % count];
            Vector2 outward = new Vector2(along.y, -along.x).normalized;
            mesh.AddVert(outline[i] - outward * soft, solid, Vector2.zero);
            mesh.AddVert(outline[i] + outward * soft, clear, Vector2.zero);
        }
        for (int i = 0; i < count; i++)
        {
            int a = 1 + i * 2;
            int b = 1 + (i + 1) % count * 2;
            mesh.AddTriangle(0, a, b);
            mesh.AddTriangle(a, a + 1, b + 1);
            mesh.AddTriangle(a, b + 1, b);
        }
    }

    void AddRounded(Rect rect)
    {
        float limit = Mathf.Min(rect.width, rect.height) / 2f;
        float top = Mathf.Clamp(topRadius, 0.5f, limit);
        float bottom = Mathf.Clamp(bottomRadius, 0.5f, limit);
        AddCorner(new Vector2(rect.xMax - top, rect.yMax - top), top, 0f);
        AddCorner(new Vector2(rect.xMin + top, rect.yMax - top), top, 90f);
        AddCorner(new Vector2(rect.xMin + bottom, rect.yMin + bottom), bottom, 180f);
        AddCorner(new Vector2(rect.xMax - bottom, rect.yMin + bottom), bottom, 270f);
    }

    static void AddCorner(Vector2 centre, float radius, float startAngle)
    {
        const int Steps = 14;
        for (int i = 0; i <= Steps; i++)
        {
            float angle = (startAngle + 90f * i / Steps) * Mathf.Deg2Rad;
            outline.Add(centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
        }
    }

    void AddLobed(Rect rect)
    {
        const int Steps = 180;
        for (int i = 0; i < Steps; i++)
        {
            float angle = Mathf.PI * 2f * i / Steps;
            float size = Mathf.Lerp(Radius(form, angle), Radius(morphTo, angle), morph);
            float turned = angle + spin * Mathf.Deg2Rad;
            outline.Add(rect.center + new Vector2(Mathf.Cos(turned) * rect.width, Mathf.Sin(turned) * rect.height) * (size / 2f));
        }
    }

    static float Radius(Form form, float angle)
    {
        switch (form)
        {
            case Form.Cookie: return 1f - 0.12f * (0.5f - 0.5f * Mathf.Cos(9f * angle));
            case Form.Clover: return 1f - 0.26f * (0.5f - 0.5f * Mathf.Cos(4f * angle));
            case Form.Sunny: return 1f - 0.17f * Mathf.Abs(Mathf.Sin(4f * angle));
            case Form.Burst: return 1f - 0.22f * Mathf.Abs(Mathf.Sin(6f * angle));
            default: return 1f;
        }
    }
}
