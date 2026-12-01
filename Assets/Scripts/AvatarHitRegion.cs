using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(ScoreTarget))]
public sealed class AvatarHitRegion : MonoBehaviour
{
    private AvatarTarget owner;
    internal void Configure(AvatarTarget avatar, GameScore score)
    {
        owner = avatar;
        GetComponent<ScoreTarget>().Configure(score, 10);
    }
    internal void PlayHit(Vector3 position, Vector3 normal)
    {
        if (owner != null) owner.PlayHit(position, normal);
    }
}
