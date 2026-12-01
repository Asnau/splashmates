using UnityEngine;

[DisallowMultipleComponent]
public sealed class PhotoHitFeedback : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private GameSession session;
    [SerializeField] private GameSettings settings;
    [SerializeField, Min(0.01f)] private float pulseDuration = 0.14f;
    [SerializeField, Range(0f, 0.5f)] private float brightnessBoost = 0.25f;

    private MaterialPropertyBlock originalBlock;
    private MaterialPropertyBlock pulseBlock;
    private Color originalColor;
    private bool originalWasEmpty;
    private bool active;
    private double startedAt;

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponent<Renderer>();
        originalBlock = new MaterialPropertyBlock();
        pulseBlock = new MaterialPropertyBlock();
    }

    internal void Play()
    {
        if (!isActiveAndEnabled || (settings != null && settings.ReducedMotion) || brightnessBoost <= 0f || targetRenderer == null ||
            (session != null && !session.IsPlaying))
            return;

        Material material = targetRenderer.sharedMaterial;
        if (material == null || !material.HasProperty(BaseColorId))
            return;

        // Repeated hits restart the fade, without sampling an already boosted
        // color or accumulating brightness. Never modify the shared photo asset.
        if (!active)
        {
            targetRenderer.GetPropertyBlock(originalBlock);
            targetRenderer.GetPropertyBlock(pulseBlock);
            originalWasEmpty = originalBlock.isEmpty;
            originalColor = originalBlock.HasColor(BaseColorId)
                ? originalBlock.GetColor(BaseColorId) : material.GetColor(BaseColorId);
        }
        startedAt = Time.timeAsDouble;
        active = true;
        ApplyPulse(0f);
    }

    private void Update()
    {
        if (!active)
            return;
        float elapsed = (float)(Time.timeAsDouble - startedAt);
        float duration = Mathf.Max(0.01f, pulseDuration);
        if (targetRenderer == null || elapsed >= duration || (settings != null && settings.ReducedMotion) ||
            (session != null && !session.IsPlaying))
        {
            Restore();
            return;
        }
        ApplyPulse(elapsed / duration);
    }

    private void ApplyPulse(float progress)
    {
        float fade = 1f - Mathf.Clamp01(progress);
        Color color = originalColor * (1f + brightnessBoost * fade * fade);
        color.a = originalColor.a;
        pulseBlock.SetColor(BaseColorId, color);
        targetRenderer.SetPropertyBlock(pulseBlock);
    }

    private void OnDisable() => Restore();

    private void Restore()
    {
        if (active && targetRenderer != null)
            targetRenderer.SetPropertyBlock(originalWasEmpty ? null : originalBlock);
        active = false;
    }
}
