
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

public static class TomatoSplatterEffect
{
    private const int SplatterVariantCount = 4;
    private static Material[] splatterMaterials;
    private static Texture2D[] splatterTextures;
    private static int lastVariantIndex = -1;
    private static Material materialTemplate;

    private static Queue<GameObject> activeSplatters =
    new Queue<GameObject>();

    private static Transform splatterContainer;
    private static SplatterContainerCleanup containerCleanup;

    private const int MaxSplatterCount = 40;
    private const float SurfaceOffset = 0.003f;
    public static bool Prepare(Material template = null)
    {
        if (template != null) materialTemplate = template;
        // Create the hierarchy container on demand, including after scene unloads.
        if (splatterContainer == null)
        {
            splatterContainer = new GameObject("SplatterContainer").transform;
            containerCleanup = splatterContainer.gameObject.AddComponent<SplatterContainerCleanup>();
            SplatterPlacement.ResetDiagnostics();
        }

        return EnsureSplatterMaterials();
    }

    public static void Create(Vector3 position, Vector3 normal, float impactStrength, Collider surface = null)
    {
        if (!Prepare()) return;

        MovingTarget target = surface != null && surface.attachedRigidbody != null
            ? surface.attachedRigidbody.GetComponent<MovingTarget>() : null;
        if (target != null) target.ToVisualContact(ref position, ref normal);

        // Edge contacts can have diagonal normals. Align the visual stamp with
        // the supported surface face before clipping it to that face.
        normal = SplatterPlacement.ResolveSurfaceNormal(surface, normal);
        normal.Normalize();

        // Remove the oldest splatter when the limit is reached.
        while (activeSplatters.Count >= MaxSplatterCount)
        {
            GameObject oldestSplatter = activeSplatters.Dequeue();

            if (oldestSplatter != null)
            {
                Object.Destroy(oldestSplatter);
            }
        }

        // Create a new splatter.
        GameObject splatter = GameObject.CreatePrimitive(
            PrimitiveType.Quad
        );

        activeSplatters.Enqueue(splatter);

        splatter.name = "TomatoSplatter";

        // We don't need a collider on the splatter.
        Collider decorativeCollider = splatter.GetComponent<Collider>();
        decorativeCollider.enabled = false;
        Object.Destroy(decorativeCollider);

        // Align the quad with the surface.
        Quaternion rotation = Quaternion.LookRotation(normal);

        // Give every splash a random rotation.
        rotation = Quaternion.AngleAxis(
            Random.Range(0f, 360f),
            normal
        ) * rotation;

        splatter.transform.position =
            position + normal * SurfaceOffset;

        splatter.transform.rotation = rotation;

        float strength01 = Mathf.InverseLerp(
             5f,
             60f,
             impactStrength
         );

        float size = Mathf.Lerp(
            0.65f,
            1.25f,
            strength01
        );

        size *= Random.Range(0.9f, 1.1f);

        splatter.transform.localScale = new Vector3(size, size, 1f);

        Mesh clippedMesh = SplatterPlacement.CreateClippedMesh(position, normal, rotation, size, surface);
        SplatterPlacement.LogPlacement(surface, clippedMesh);
        if (clippedMesh != null)
        {
            splatter.GetComponent<MeshFilter>().sharedMesh = clippedMesh;
            splatter.AddComponent<SplatterMeshCleanup>().Initialize(clippedMesh);
        }

        // Reuse a bounded set of patterns, avoiding consecutive repeats.
        int variantIndex = lastVariantIndex < 0
            ? Random.Range(0, SplatterVariantCount)
            : (lastVariantIndex + Random.Range(1, SplatterVariantCount))
                % SplatterVariantCount;

        lastVariantIndex = variantIndex;
        splatter.GetComponent<Renderer>().sharedMaterial =
            splatterMaterials[variantIndex];

        // Organize the hierarchy without changing the splatter's world transform.
        // Direct parenting shares the target's interpolated render pose: no follower update or one-frame lag.
        // Global queue/resource ownership is unchanged; container cleanup also destroys tracked external children.
        if (target != null) target.AttachSplatter(splatter.transform);
        else splatter.transform.SetParent(splatterContainer, true);
    }

    public static void Clear()
    {
        while (activeSplatters.Count > 0)
        {
            GameObject splatter = activeSplatters.Dequeue();
            if (splatter != null)
                Object.Destroy(splatter);
        }
        lastVariantIndex = -1;
    }

    internal static void OnContainerDestroyed(Transform container)
    {
        // An older container must not clear a newer container's cache.
        if (splatterContainer != container)
            return;

        // Normally these are children destroyed with the container. Also remove
        // tracked splatters that were manually reparented during Play Mode.
        while (activeSplatters.Count > 0)
        {
            GameObject splatter = activeSplatters.Dequeue();
            if (splatter != null && !splatter.transform.IsChildOf(container))
                Object.Destroy(splatter);
        }

        splatterMaterials = null;
        splatterTextures = null;
        lastVariantIndex = -1;
        splatterContainer = null;
        containerCleanup = null;
        materialTemplate = null;
    }


    private static bool EnsureSplatterMaterials()
    {
        // With Domain Reload disabled, the array can outlive its Unity objects.
        // Also recover if an earlier initialization stopped partway through.
        bool allMaterialsValid = splatterMaterials != null;
        if (allMaterialsValid)
        {
            for (int i = 0; i < SplatterVariantCount; i++)
            {
                if (splatterMaterials[i] == null ||
                    splatterMaterials[i].GetTexture("_BaseMap") == null)
                {
                    allMaterialsValid = false;
                    break;
                }
            }
        }

        if (allMaterialsValid)
            return true;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");

        if (shader == null)
        {
            Debug.LogError("URP Unlit shader not found.");
            return false;
        }

        if (splatterMaterials == null)
            splatterMaterials = new Material[SplatterVariantCount];
        if (splatterTextures == null)
            splatterTextures = new Texture2D[SplatterVariantCount];

        // Keep ownership on a scene component so Unity can release resources
        // even when static fields are reset during a script/domain reload.
        containerCleanup.SetResources(splatterMaterials, splatterTextures);

        for (int i = 0; i < SplatterVariantCount; i++)
        {
            Material existingMaterial = splatterMaterials[i];
            if (existingMaterial != null && existingMaterial.GetTexture("_BaseMap") != null)
                continue;

            Texture2D texture = GenerateSplatterTexture();
            texture.name = "TomatoSplatterPattern_" + (i + 1);
            if (splatterTextures[i] != null)
                Object.Destroy(splatterTextures[i]);
            splatterTextures[i] = texture;
            splatterMaterials[i] = CreateSplatterMaterial(shader, texture, i);

            if (existingMaterial != null)
                Object.Destroy(existingMaterial);
        }

        return true;
    }

    private static Material CreateSplatterMaterial(Shader shader, Texture2D texture, int variantIndex)
    {
        Material splatterMaterial = materialTemplate != null ? new Material(materialTemplate) : new Material(shader);
        splatterMaterial.name = "M_TomatoSplatter_" + (variantIndex + 1);


        // Assign procedural texture.
        splatterMaterial.SetTexture("_BaseMap", texture);
        splatterMaterial.SetColor("_BaseColor", Color.white);

        // Configure alpha transparency.
        splatterMaterial.SetFloat("_Surface", 1f);
        splatterMaterial.SetFloat("_Blend", 0f);
        splatterMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        splatterMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        splatterMaterial.SetFloat("_ZWrite", 0f);

        // Disable backface culling so both sides render.
        splatterMaterial.SetFloat("_Cull", (float)CullMode.Off);

        // Configure transparent rendering.
        splatterMaterial.SetOverrideTag("RenderType", "Transparent");

        splatterMaterial.renderQueue = (int)RenderQueue.Transparent;

        splatterMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

        splatterMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");

        // Apply material settings.
        splatterMaterial.SetShaderPassEnabled("ShadowCaster", false);
        return splatterMaterial;
    }




    private static Texture2D GenerateSplatterTexture()
    {
        UnityEngine.Profiling.Profiler.BeginSample("Splat.GeneratePattern");
        try
        {
        int textureSize = 256;

        Texture2D texture = new Texture2D(
            textureSize,
            textureSize,
            TextureFormat.RGBA32,
            false
        );

        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        int blobCount = Random.Range(20, 30);

        Vector4[] blobs = new Vector4[blobCount];
        float[] blobAngles = new float[blobCount];

        // Main impact blob.
        blobs[0] = new Vector4(
            0.5f,
            0.5f,
            Random.Range(0.22f, 0.28f),
            Random.Range(1.05f, 1.25f)
        );

        blobAngles[0] = Random.Range(0f, Mathf.PI * 2f);

        // Generate surrounding droplets.
        for (int i = 1; i < blobCount; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            // A few connected lobes form the sauce body; smaller drops sit outside it.
            bool isBodyLobe = i < 6;
            float distance = isBodyLobe
                ? Random.Range(0.10f, 0.20f)
                : Random.Range(0.24f, 0.43f);

            float x = 0.5f + Mathf.Cos(angle) * distance;
            float y = 0.5f + Mathf.Sin(angle) * distance;

            float radius = isBodyLobe
                ? Random.Range(0.07f, 0.12f)
                : Random.Range(0.012f, 0.04f);
            // Short outward trails avoid the previous needle-like spikes.
            float elongation = !isBodyLobe && Random.value < 0.2f
                ? Random.Range(1.8f, 2.8f)
                : Random.Range(1f, 1.5f);

            blobs[i] = new Vector4(
                x,
                y,
                radius,
                elongation
            );

            // Store a fixed rotation for this droplet.
            blobAngles[i] = angle;
        }

        // Bake rotation axes once rather than repeating trigonometry per pixel.
        Vector2[] blobAxes = new Vector2[blobCount];
        for (int i = 0; i < blobCount; i++)
            blobAxes[i] = new Vector2(Mathf.Cos(blobAngles[i]), Mathf.Sin(blobAngles[i]));

        float noiseOffsetX = Random.Range(0f, 100f);
        float noiseOffsetY = Random.Range(0f, 100f);

        // Compute on CPU, then upload once rather than crossing into native code per pixel.
        Color32[] pixels = new Color32[textureSize * textureSize];
        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float u = x / (float)textureSize;
                float v = y / (float)textureSize;

                // Texture-only variation: no extra per-frame work or materials.
                float sauceNoise = Mathf.PerlinNoise(noiseOffsetX + u * 12f, noiseOffsetY + v * 12f);
                float fineNoise = Mathf.PerlinNoise(noiseOffsetX + u * 48f, noiseOffsetY + v * 48f);
                float boundaryScale = Mathf.Lerp(0.78f, 1.22f, sauceNoise);
                float alpha = 0f;

                for (int i = 0; i < blobCount; i++)
                {
                    Vector2 pixelPosition = new Vector2(u, v);

                    Vector2 blobPosition = new Vector2(
                        blobs[i].x,
                        blobs[i].y
                    );

                    Vector2 difference = pixelPosition - blobPosition;

                    // Use the stored angle for consistent droplet rotation.
                    float cos = blobAxes[i].x;
                    float sin = blobAxes[i].y;

                    Vector2 rotated = new Vector2(
                        difference.x * cos - difference.y * sin,
                        difference.x * sin + difference.y * cos
                    );

                    float elongation = blobs[i].w;

                    float dx = rotated.x / elongation;
                    float dy = rotated.y * elongation;
                    float distanceSquared = dx * dx + dy * dy;
                    float radius = blobs[i].z * boundaryScale;
                    // Outside support alpha is exactly zero: avoid millions of
                    // unnecessary square roots and edge-fade evaluations.
                    if (distanceSquared >= radius * radius) continue;
                    float normalizedDistance = Mathf.Sqrt(distanceSquared) / radius;

                    // Unity SmoothStep interpolates values, rather than taking
                    // edge thresholds. Remap distance first so the core is opaque.
                    float edgeFade = Mathf.InverseLerp(0.80f, 1f, normalizedDistance);
                    float blobAlpha = 1f - Mathf.SmoothStep(0f, 1f, edgeFade);

                    alpha = Mathf.Max(alpha, blobAlpha);
                }


                // Thin sauce reveals some surface; thicker patches stay readable.
                float thickness = Mathf.Lerp(0.65f, 0.90f, sauceNoise);
                float colorBlend = Mathf.Clamp01(sauceNoise * 0.75f + fineNoise * 0.25f);

                Color tomatoColor = Color.Lerp(
                    new Color(0.30f, 0.045f, 0.018f),
                    new Color(0.62f, 0.12f, 0.045f),
                    colorBlend
                );

                tomatoColor.a = alpha * thickness;

                pixels[y * textureSize + x] = tomatoColor;

            }
        }

        // Upload once and release the CPU copy; patterns are never edited again.
        texture.SetPixels32(pixels);
        texture.Apply(false, true);

        return texture;
        }
        finally { UnityEngine.Profiling.Profiler.EndSample(); }
    }


}
