using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Material 3 Expressive wavy progress bar. The main colour is the moving wave.
[RequireComponent(typeof(CanvasRenderer))]
public class M3WavyProgress : MaskableGraphic
{
    public Color trackColor = Color.gray;
    [Range(0f, 1f)] public float progress;
    public float thickness = 10f;
    public float waveHeight = 7f;
    public float waveLength = 44f;
    public float waveSpeed = 40f;

    static readonly List<Vector2> points = new List<Vector2>();
    float phase;

    void Update()
    {
        phase = Mathf.Repeat(phase + waveSpeed * Time.unscaledDeltaTime, waveLength);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        float start = rect.xMin + thickness / 2f;
        float finish = rect.xMax - thickness / 2f;
        float head = Mathf.Lerp(start, finish, progress);

        float trackStart = head + thickness * 1.8f;
        if (trackStart < finish)
        {
            points.Clear();
            points.Add(new Vector2(trackStart, rect.center.y));
            points.Add(new Vector2(finish, rect.center.y));
            Stroke(mesh, trackColor);
        }

        // The wave flattens out at both ends of the bar.
        float height = waveHeight * Mathf.Clamp01(progress * 12f) * Mathf.Clamp01((1f - progress) * 12f);
        int steps = Mathf.Max(1, Mathf.CeilToInt((head - start) / 3f));
        points.Clear();
        for (int i = 0; i <= steps; i++)
        {
            float x = Mathf.Lerp(start, head + 0.01f, (float)i / steps);
            points.Add(new Vector2(x, rect.center.y + height * Mathf.Sin((x - start - phase) / waveLength * Mathf.PI * 2f)));
        }
        Stroke(mesh, color);
    }

    void Stroke(VertexHelper mesh, Color32 solid)
    {
        float soft = 0.6f / Mathf.Max(0.01f, canvas != null ? canvas.scaleFactor : 1f);
        float half = thickness / 2f;
        Color32 clear = solid;
        clear.a = 0;

        int first = mesh.currentVertCount;
        for (int i = 0; i < points.Count; i++)
        {
            Vector2 along = (points[Mathf.Min(i + 1, points.Count - 1)] - points[Mathf.Max(i - 1, 0)]).normalized;
            Vector2 side = new Vector2(-along.y, along.x);
            mesh.AddVert(points[i] + side * (half + soft), clear, Vector2.zero);
            mesh.AddVert(points[i] + side * (half - soft), solid, Vector2.zero);
            mesh.AddVert(points[i] - side * (half - soft), solid, Vector2.zero);
            mesh.AddVert(points[i] - side * (half + soft), clear, Vector2.zero);
            if (i == 0) continue;
            int b = first + i * 4;
            for (int k = 0; k < 3; k++)
            {
                mesh.AddTriangle(b - 4 + k, b + k, b + k + 1);
                mesh.AddTriangle(b - 4 + k, b + k + 1, b - 3 + k);
            }
        }
        Dot(mesh, points[0], half, soft, solid, clear);
        Dot(mesh, points[points.Count - 1], half, soft, solid, clear);
    }

    static void Dot(VertexHelper mesh, Vector2 centre, float radius, float soft, Color32 solid, Color32 clear)
    {
        const int Steps = 20;
        int first = mesh.currentVertCount;
        mesh.AddVert(centre, solid, Vector2.zero);
        for (int i = 0; i < Steps; i++)
        {
            float angle = Mathf.PI * 2f * i / Steps;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            mesh.AddVert(centre + direction * (radius - soft), solid, Vector2.zero);
            mesh.AddVert(centre + direction * (radius + soft), clear, Vector2.zero);
            int a = first + 1 + i * 2;
            int b = first + 1 + (i + 1) % Steps * 2;
            mesh.AddTriangle(first, a, b);
            mesh.AddTriangle(a, a + 1, b + 1);
            mesh.AddTriangle(a, b + 1, b);
        }
    }
}
