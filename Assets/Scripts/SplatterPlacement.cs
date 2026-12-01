using System.Collections.Generic;
using UnityEngine;

// Clip flat stamps to the simple rectangular surfaces used by this room.
// Unsupported geometry retains the existing quad placement.
internal static class SplatterPlacement
{
    private static Mesh builtinQuad;
#if UNITY_EDITOR
    private static bool photoDiagnosticLogged;
    private static bool frameDiagnosticLogged;
#endif

    internal static Vector3 ResolveSurfaceNormal(Collider surface, Vector3 impactNormal)
    {
        if (surface == null)
            return impactNormal;

        int normalAxis;
        if (surface.TryGetComponent<RectangularSplatterSurface>(out _))
            normalAxis = 2;
        else if (surface is BoxCollider)
            normalAxis = DominantAxis(surface.transform.InverseTransformDirection(impactNormal));
        else if (surface is MeshCollider meshCollider && meshCollider.sharedMesh != null &&
            TryGetMeshRectangleBounds(meshCollider.sharedMesh, out _, out int meshNormalAxis))
            normalAxis = meshNormalAxis;
        else
            return impactNormal;

        Vector3 localNormal = Vector3.zero;
        localNormal[normalAxis] = 1f;
        // Inverse transpose also handles nonuniform scale on a photo surface.
        Vector3 faceNormal = surface.transform.worldToLocalMatrix.transpose
            .MultiplyVector(localNormal).normalized;
        return OrientFaceNormal(faceNormal, impactNormal);
    }

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    internal static void ResetDiagnostics()
    {
#if UNITY_EDITOR
        photoDiagnosticLogged = false;
        frameDiagnosticLogged = false;
#endif
    }

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    internal static void LogPlacement(Collider surface, Mesh clippedMesh)
    {
#if UNITY_EDITOR
        if (surface == null)
            return;
        string meshName = clippedMesh != null ? clippedMesh.name : "Quad (interior or fallback)";
        if (!photoDiagnosticLogged && surface.gameObject.name == "PhotoSurface")
        {
            photoDiagnosticLogged = true;
            bool hasExplicitBounds = surface.TryGetComponent<RectangularSplatterSurface>(out _);
            Debug.Log($"Photo clipping: explicit bounds={hasExplicitBounds}; mesh={meshName}", surface);
        }
        if (!frameDiagnosticLogged && surface is BoxCollider &&
            surface.gameObject.name.StartsWith("Frame_", System.StringComparison.Ordinal))
        {
            frameDiagnosticLogged = true;
            Debug.Log($"Frame clipping: surface={surface.gameObject.name}; mesh={meshName}", surface);
        }
#endif
    }

    private static int DominantAxis(Vector3 normal)
    {
        int axis = 0;
        if (Mathf.Abs(normal.y) > Mathf.Abs(normal[axis])) axis = 1;
        if (Mathf.Abs(normal.z) > Mathf.Abs(normal[axis])) axis = 2;
        return axis;
    }

    private static Vector3 OrientFaceNormal(Vector3 faceNormal, Vector3 impactNormal)
    {
        return Vector3.Dot(faceNormal, impactNormal) > 0f ? faceNormal : -faceNormal;
    }

    private struct Vertex
    {
        public Vector3 localPosition;
        public Vector3 surfacePosition;
        public Vector2 uv;

        public static Vertex Lerp(Vertex a, Vertex b, float t)
        {
            return new Vertex
            {
                localPosition = Vector3.Lerp(a.localPosition, b.localPosition, t),
                surfacePosition = Vector3.Lerp(a.surfacePosition, b.surfacePosition, t),
                uv = Vector2.Lerp(a.uv, b.uv, t)
            };
        }
    }

    internal static Mesh CreateClippedMesh(Vector3 position, Vector3 normal,
        Quaternion rotation, float size, Collider surface)
    {
        if (!TryGetFaceBounds(surface, normal, out Bounds bounds, out int normalAxis))
            return null;

        int axisA = (normalAxis + 1) % 3;
        int axisB = (normalAxis + 2) % 3;
        var polygon = new List<Vertex>(8);
        // Clockwise when seen from the quad's front (-Z), matching Unity's Quad.
        AddCorner(polygon, new Vector2(0f, 0f), position, rotation, size, surface.transform);
        AddCorner(polygon, new Vector2(0f, 1f), position, rotation, size, surface.transform);
        AddCorner(polygon, new Vector2(1f, 1f), position, rotation, size, surface.transform);
        AddCorner(polygon, new Vector2(1f, 0f), position, rotation, size, surface.transform);

        bool needsClipping = false;
        foreach (Vertex vertex in polygon)
        {
            Vector3 p = vertex.surfacePosition;
            if (p[axisA] < bounds.min[axisA] || p[axisA] > bounds.max[axisA] ||
                p[axisB] < bounds.min[axisB] || p[axisB] > bounds.max[axisB])
                needsClipping = true;
        }

        // Interior hits keep the shared primitive mesh.
        if (!needsClipping)
            return null;

        var scratch = new List<Vertex>(8);
        Clip(ref polygon, ref scratch, axisA, bounds.min[axisA], true);
        Clip(ref polygon, ref scratch, axisA, bounds.max[axisA], false);
        Clip(ref polygon, ref scratch, axisB, bounds.min[axisB], true);
        Clip(ref polygon, ref scratch, axisB, bounds.max[axisB], false);

        var vertices = new Vector3[polygon.Count];
        var normals = new Vector3[polygon.Count];
        var uvs = new Vector2[polygon.Count];
        var triangles = new int[Mathf.Max(0, polygon.Count - 2) * 3];
        for (int i = 0; i < polygon.Count; i++)
        {
            vertices[i] = polygon[i].localPosition;
            normals[i] = Vector3.back;
            uvs[i] = polygon[i].uv;
        }
        for (int i = 0; i < polygon.Count - 2; i++)
        {
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = i + 2;
        }

        var mesh = new Mesh { name = "TomatoSplatter_Clipped" };
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddCorner(List<Vertex> polygon, Vector2 uv, Vector3 position,
        Quaternion rotation, float size, Transform surface)
    {
        Vector3 localPosition = new Vector3(uv.x - 0.5f, uv.y - 0.5f, 0f);
        polygon.Add(new Vertex
        {
            localPosition = localPosition,
            surfacePosition = surface.InverseTransformPoint(position + rotation * (localPosition * size)),
            uv = uv
        });
    }

    private static void Clip(ref List<Vertex> polygon, ref List<Vertex> scratch,
        int axis, float edge, bool keepGreater)
    {
        scratch.Clear();
        if (polygon.Count == 0)
            return;

        Vertex previous = polygon[polygon.Count - 1];
        float previousDistance = SignedDistance(previous, axis, edge, keepGreater);
        foreach (Vertex current in polygon)
        {
            float currentDistance = SignedDistance(current, axis, edge, keepGreater);
            bool previousInside = previousDistance >= 0f;
            bool currentInside = currentDistance >= 0f;
            if (previousInside != currentInside)
            {
                float t = previousDistance / (previousDistance - currentDistance);
                scratch.Add(Vertex.Lerp(previous, current, t));
            }
            if (currentInside)
                scratch.Add(current);
            previous = current;
            previousDistance = currentDistance;
        }

        List<Vertex> oldPolygon = polygon;
        polygon = scratch;
        scratch = oldPolygon;
    }

    private static float SignedDistance(Vertex vertex, int axis, float edge, bool keepGreater)
    {
        float distance = vertex.surfacePosition[axis] - edge;
        return keepGreater ? distance : -distance;
    }

    private static bool TryGetFaceBounds(Collider surface, Vector3 normal,
        out Bounds bounds, out int normalAxis)
    {
        bounds = default;
        normalAxis = 0;
        if (surface == null)
            return false;

        // Scene-authored image bounds take priority over collider type, cooked
        // mesh identity/readability, and diagonal contact-normal checks.
        if (surface.TryGetComponent<RectangularSplatterSurface>(out var rectangle))
        {
            bounds = rectangle.LocalBounds;
            normalAxis = 2;
            return true;
        }

        if (surface is BoxCollider box)
        {
            // Edge contacts still belong to a box face. Never fall back to an
            // unbounded quad merely because the original contact was diagonal.
            normalAxis = DominantAxis(surface.transform.InverseTransformDirection(normal));
            bounds = new Bounds(box.center, box.size);
            return true;
        }

        if (!(surface is MeshCollider meshCollider) || meshCollider.sharedMesh == null)
            return false;

        return TryGetMeshRectangleBounds(meshCollider.sharedMesh, out bounds, out normalAxis);
    }

    private static bool TryGetMeshRectangleBounds(Mesh mesh, out Bounds bounds, out int normalAxis)
    {
        bounds = default;
        normalAxis = 2;

        // The photo uses Unity's built-in Quad. Its render/collider bounds and
        // CPU readability need not describe a zero-thickness readable rectangle.
        // Identify the resource itself; do not rely on a mesh or object name.
        if (builtinQuad == null)
            builtinQuad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        if (mesh == builtinQuad)
        {
            bounds = new Bounds(Vector3.zero, new Vector3(1f, 1f, 0f));
            return true;
        }

        if (mesh.vertexCount != 4 || !mesh.isReadable)
            return false;

        Vector3[] vertices = mesh.vertices;
        bounds = new Bounds(vertices[0], Vector3.zero);
        for (int i = 1; i < vertices.Length; i++)
            bounds.Encapsulate(vertices[i]);
        // Derive the plane from geometry, never from a sphere/mesh edge normal.
        if (bounds.size.x < bounds.size[normalAxis]) normalAxis = 0;
        if (bounds.size.y < bounds.size[normalAxis]) normalAxis = 1;
        return TryGetRectangleBounds(vertices, normalAxis, out bounds);
    }

    private static bool TryGetRectangleBounds(Vector3[] vertices, int normalAxis, out Bounds bounds)
    {
        bounds = default;
        if (vertices == null || vertices.Length != 4)
            return false;

        // Mesh.bounds can include padding for culling. Only geometry defines the
        // physical image edges and whether the rectangle is actually planar.
        bounds = new Bounds(vertices[0], Vector3.zero);
        for (int i = 1; i < vertices.Length; i++)
            bounds.Encapsulate(vertices[i]);

        if (bounds.size[normalAxis] > 0.0001f)
            return false;

        // Confirm this is a rectangle rather than using arbitrary mesh bounds.
        int axisA = (normalAxis + 1) % 3;
        int axisB = (normalAxis + 2) % 3;
        if (bounds.size[axisA] <= 0f || bounds.size[axisB] <= 0f)
            return false;
        int cornerMask = 0;
        foreach (Vector3 vertex in vertices)
        {
            bool minA = Mathf.Abs(vertex[axisA] - bounds.min[axisA]) < 0.0001f;
            bool maxA = Mathf.Abs(vertex[axisA] - bounds.max[axisA]) < 0.0001f;
            bool minB = Mathf.Abs(vertex[axisB] - bounds.min[axisB]) < 0.0001f;
            bool maxB = Mathf.Abs(vertex[axisB] - bounds.max[axisB]) < 0.0001f;
            if ((!minA && !maxA) || (!minB && !maxB))
                return false;
            cornerMask |= 1 << ((maxA ? 1 : 0) + (maxB ? 2 : 0));
        }
        return cornerMask == 15;
    }
}
