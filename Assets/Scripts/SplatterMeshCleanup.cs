using UnityEngine;

// Only edge-clipped splatters own a mesh. Interior hits use Unity's shared Quad.
[DisallowMultipleComponent]
public sealed class SplatterMeshCleanup : MonoBehaviour
{
    [SerializeField, HideInInspector] private Mesh generatedMesh;

    internal void Initialize(Mesh mesh)
    {
        generatedMesh = mesh;
    }

    private void OnDestroy()
    {
        if (generatedMesh == null)
            return;

        if (Application.isPlaying)
            Object.Destroy(generatedMesh);
        else
            Object.DestroyImmediate(generatedMesh);
        generatedMesh = null;
    }
}
