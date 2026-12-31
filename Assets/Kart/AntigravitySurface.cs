using UnityEngine;

// Put this on a road's mesh collider and karts stick to it, even upside down.
[RequireComponent(typeof(MeshCollider))]
public class AntigravitySurface : MonoBehaviour
{
    Vector3[] normals;
    int[] triangles;

    void Awake()
    {
        Mesh mesh = GetComponent<MeshCollider>().sharedMesh;
        normals = mesh.normals;
        triangles = mesh.triangles;
    }

    // Blends the corners of the triangle, so "up" turns smoothly along the road.
    public Vector3 NormalAt(RaycastHit hit)
    {
        int corner = hit.triangleIndex * 3;
        Vector3 weights = hit.barycentricCoordinate;
        Vector3 normal = normals[triangles[corner]] * weights.x
            + normals[triangles[corner + 1]] * weights.y
            + normals[triangles[corner + 2]] * weights.z;
        return transform.TransformDirection(normal).normalized;
    }
}
