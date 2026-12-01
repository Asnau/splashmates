using UnityEngine;

[CreateAssetMenu(menuName = "Splat/Avatar target definition")]
public sealed class AvatarTargetDefinition : ScriptableObject
{
    public GameObject targetPrefab;
    [TextArea] public string assetProvenance;
    public bool usageRightsConfirmed;

    public bool IsReady
    {
        get
        {
            AvatarTarget target = targetPrefab != null ? targetPrefab.GetComponent<AvatarTarget>() : null;
            Animator animator = target != null ? target.VisualAnimator : null;
            Rigidbody body = target != null ? target.GetComponent<Rigidbody>() : null;
            bool rootReady = target != null && target.PoseReferencesReady && !targetPrefab.activeSelf && body != null && body.isKinematic && !body.useGravity &&
                target.GetComponentsInChildren<AvatarHitRegion>(true).Length >= 3;
            return TargetModeRules.CanUseAvatar(rootReady, animator != null && animator.avatar != null &&
                animator.avatar.isValid && animator.avatar.isHuman, animator != null && animator.runtimeAnimatorController != null,
                usageRightsConfirmed, !string.IsNullOrWhiteSpace(assetProvenance));
        }
    }
}
