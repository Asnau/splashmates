using UnityEngine;

// Added automatically to the runtime container; no scene setup is required.
[DisallowMultipleComponent]
public sealed class SplatterContainerCleanup : MonoBehaviour
{
    // Retain ownership through Editor script reloads as well as normal scene unloads.
    [SerializeField, HideInInspector] private Material[] generatedMaterials;
    [SerializeField, HideInInspector] private Texture2D[] generatedTextures;

    internal void SetResources(Material[] materials, Texture2D[] textures)
    {
        generatedMaterials = materials;
        generatedTextures = textures;
    }

    private void OnDestroy()
    {
        TomatoSplatterEffect.OnContainerDestroyed(transform);

        if (generatedMaterials != null)
        {
            foreach (Material material in generatedMaterials)
                DestroyGeneratedResource(material);
        }

        if (generatedTextures != null)
        {
            foreach (Texture2D texture in generatedTextures)
                DestroyGeneratedResource(texture);
        }

        generatedMaterials = null;
        generatedTextures = null;
    }

    private static void DestroyGeneratedResource(Object resource)
    {
        if (resource == null)
            return;

        if (Application.isPlaying)
            Object.Destroy(resource);
        else
            Object.DestroyImmediate(resource);
    }
}
