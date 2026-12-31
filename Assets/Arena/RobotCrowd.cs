using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Draws the cheering droids in big batches of one shared model, with a stadium wave.
// High quality opens the upper stands, fills them all, and shows the full model close to the camera.
[ExecuteAlways, DefaultExecutionOrder(1000)] // Runs after the camera has moved.
public class RobotCrowd : MonoBehaviour
{
    [Serializable]
    public struct Fan
    {
        public Vector3 position;
        public float turn;
        public float size;
        public int colour;
    }

    // Droids of one colour in one part of the stadium.
    class Group
    {
        public int paint;
        public Matrix4x4[] matrices;
        public float[] heights;
        public float[] angles;
        public Bounds bounds;
    }

    const int BatchSize = 1023; // The most Unity draws in one go.

    [Tooltip("Part 0 is the painted body. The other parts use the shared materials.")]
    public Mesh robot;
    public Mesh detailedRobot;
    public Material[] paints;
    public Material[] sharedParts;
    public Fan[] fans;
    public float bounce = 0.12f;
    public float waveHeight = 0.7f;
    public float waveSpeed = 0.9f;

    [Header("High quality")]
    public GameObject plainWalls;
    public MeshFilter upperStands;
    public float rowSpacing = 2.06f;
    public float seatSpacing = 1.65f;
    public float detailDistance = 40f;
    public int mostDetailed = 250;

    [Tooltip("Skips droids that the main camera can't see.")]
    public bool skipHidden = true;

    readonly List<Matrix4x4> detailed = new List<Matrix4x4>();
    readonly Plane[] view = new Plane[6];
    List<Group> normalGroups;
    List<Group> fullGroups;
    bool highQuality;

    public int Count { get; private set; }

    public bool HighQuality
    {
        get => highQuality;
        set
        {
            highQuality = value;
            if (plainWalls != null) plainWalls.SetActive(!value);
            if (upperStands != null) upperStands.gameObject.SetActive(value);
            if (value && fullGroups == null)
            {
                var everyone = new List<Fan>(fans);
                FillUpperStands(everyone);
                fullGroups = MakeGroups(everyone, 24);
            }
            Count = 0;
            foreach (Group group in value ? fullGroups : normalGroups) Count += group.matrices.Length;
        }
    }

    void OnEnable()
    {
        if (fans == null || paints == null) return;
        normalGroups = MakeGroups(fans, 4);
        fullGroups = null;
        HighQuality = false;
    }

    // Puts a droid on every seat of the upper stands. Each four corners of the mesh are one block of seats.
    void FillUpperStands(List<Fan> list)
    {
        var random = new System.Random(5);
        float Between(float a, float b) => a + (b - a) * (float)random.NextDouble();
        Vector3[] corners = upperStands.sharedMesh.vertices;
        Transform place = upperStands.transform;
        for (int i = 0; i + 3 < corners.Length; i += 4)
        {
            Vector3 frontRight = place.TransformPoint(corners[i]), backRight = place.TransformPoint(corners[i + 1]);
            Vector3 backLeft = place.TransformPoint(corners[i + 2]), frontLeft = place.TransformPoint(corners[i + 3]);
            int rowCount = Mathf.Max(1, Mathf.FloorToInt(Vector3.Distance(frontRight, backRight) / rowSpacing));
            int seats = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(frontRight, frontLeft) / seatSpacing));
            Vector3 facing = Vector3.ProjectOnPlane(frontRight + frontLeft - backRight - backLeft, Vector3.up);
            float turn = Quaternion.LookRotation(facing).eulerAngles.y;
            for (int r = 0; r < rowCount; r++)
            {
                float back = (r + 0.5f) / rowCount;
                Vector3 right = Vector3.Lerp(frontRight, backRight, back), left = Vector3.Lerp(frontLeft, backLeft, back);
                for (int s = 0; s < seats; s++)
                {
                    list.Add(new Fan
                    {
                        position = Vector3.Lerp(right, left, (s + Between(0.35f, 0.65f)) / seats),
                        turn = turn + Between(-15f, 15f),
                        size = Between(1.6f, 2f),
                        colour = random.Next(paints.Length)
                    });
                }
            }
        }
    }

    List<Group> MakeGroups(IReadOnlyList<Fan> everyone, int sectors)
    {
        var sorted = new List<int>[paints.Length * sectors];
        for (int i = 0; i < everyone.Count; i++)
        {
            int sector = Mathf.Min(sectors - 1, Mathf.FloorToInt((Angle(everyone[i]) / (2f * Mathf.PI) + 0.5f) * sectors));
            int key = everyone[i].colour * sectors + sector;
            if (sorted[key] == null) sorted[key] = new List<int>();
            sorted[key].Add(i);
        }

        var groups = new List<Group>();
        for (int key = 0; key < sorted.Length; key++)
        {
            if (sorted[key] == null) continue;
            for (int start = 0; start < sorted[key].Count; start += BatchSize)
            {
                int count = Mathf.Min(BatchSize, sorted[key].Count - start);
                var group = new Group
                {
                    paint = key / sectors,
                    matrices = new Matrix4x4[count],
                    heights = new float[count],
                    angles = new float[count]
                };
                for (int i = 0; i < count; i++)
                {
                    Fan fan = everyone[sorted[key][start + i]];
                    group.matrices[i] = Matrix4x4.TRS(fan.position, Quaternion.Euler(0f, fan.turn, 0f), Vector3.one * fan.size);
                    group.heights[i] = fan.position.y;
                    group.angles[i] = Angle(fan);
                    if (i == 0) group.bounds = new Bounds(fan.position, Vector3.zero);
                    group.bounds.Encapsulate(fan.position);
                }
                group.bounds.Expand(8f);
                groups.Add(group);
            }
        }
        return groups;
    }

    static float Angle(Fan fan) => Mathf.Atan2(fan.position.z, fan.position.x);

    void LateUpdate()
    {
        List<Group> groups = highQuality ? fullGroups : normalGroups;
        if (robot == null || groups == null) return;

        float time = Application.isPlaying ? Time.time : 0f;
        Camera eye = Application.isPlaying ? Camera.main : null;
        if (eye != null) GeometryUtility.CalculateFrustumPlanes(eye, view);
        int detailLeft = mostDetailed;

        foreach (Group group in groups)
        {
            if (eye != null && skipHidden && !GeometryUtility.TestPlanesAABB(view, group.bounds)) continue;

            bool near = (highQuality || PerformanceSettings.BestGraphics) && detailedRobot != null && eye != null && detailLeft > 0
                && group.bounds.SqrDistance(eye.transform.position) < detailDistance * detailDistance;
            detailed.Clear();
            for (int i = 0; i < group.matrices.Length; i++)
            {
                float size = group.matrices[i].m11;
                float wave = Mathf.Max(0f, Mathf.Sin(group.angles[i] * 2f - time * waveSpeed * 2f) - 0.75f) * 4f;
                float hop = Mathf.Abs(Mathf.Sin(time * 4f + i * 1.7f + group.angles[i] * 50f)) * bounce + wave * waveHeight;
                group.matrices[i].m13 = group.heights[i] + hop * size;

                if (!near || detailLeft == 0) continue;
                Vector3 position = group.matrices[i].GetColumn(3);
                if ((position - eye.transform.position).sqrMagnitude > detailDistance * detailDistance) continue;
                detailed.Add(group.matrices[i]);
                group.matrices[i].m13 = -5000f; // The full model takes this one's place.
                detailLeft--;
            }
            Draw(robot, group.paint, group.matrices, ShadowCastingMode.Off);
            if (detailed.Count > 0) Draw(detailedRobot, group.paint, detailed.ToArray(), ShadowCastingMode.On);
        }
    }

    void Draw(Mesh mesh, int paint, Matrix4x4[] where, ShadowCastingMode shadows)
    {
        Graphics.DrawMeshInstanced(mesh, 0, paints[paint], where, where.Length, null, shadows);
        for (int part = 0; part < sharedParts.Length; part++)
        {
            Graphics.DrawMeshInstanced(mesh, part + 1, sharedParts[part], where, where.Length, null, shadows);
        }
    }
}
