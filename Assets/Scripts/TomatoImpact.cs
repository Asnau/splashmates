
using UnityEngine;

public class TomatoImpact : MonoBehaviour
{
    [Header("Missed Projectile Cleanup")]
    [SerializeField, Min(0.1f)]
    [Tooltip("Maximum seconds a tomato can remain alive without an impact. Uses gameplay time.")]
    private float maxLifetime = 8f;
    [SerializeField, Min(0f)]
    [Tooltip("Remove a tomato this far from its spawn position. Set to 0 to use lifetime cleanup only.")]
    private float maxTravelDistance = 60f;

    private bool hasImpacted;
    private double spawnedAt;
    private Vector3 spawnPosition;
    private GameScore scoreManager;
    private int launchRoundId;
    private GameAudio gameAudio;
    private GameHaptics gameHaptics;

    internal void SetHaptics(GameHaptics haptics)
    {
        gameHaptics = haptics;
    }

    internal void SetAudio(GameAudio audio)
    {
        gameAudio = audio;
    }

    internal void SetScoreManager(GameScore manager)
    {
        scoreManager = manager;
        launchRoundId = manager != null ? manager.CurrentRoundId : 0;
    }

    private void RegisterMiss()
    {
        if (scoreManager != null && scoreManager.AcceptsRound(launchRoundId))
            scoreManager.ResetCombo();
    }

    private void OnEnable()
    {
        hasImpacted = false;
        spawnedAt = Time.timeAsDouble;
        spawnPosition = transform.position;
    }

    private void Update()
    {
        if (hasImpacted)
            return;

        if (scoreManager != null && !scoreManager.IsRoundCurrent(launchRoundId))
        {
            hasImpacted = true;
            Destroy(gameObject);
            return;
        }
        // A paused round still owns this tomato. Preserve it for Resume.
        if (scoreManager != null && !scoreManager.CanAcceptHits)
            return;

        bool expired = Time.timeAsDouble - spawnedAt >= Mathf.Max(0.1f, maxLifetime);
        bool tooFar = maxTravelDistance > 0f &&
            (transform.position - spawnPosition).sqrMagnitude >= maxTravelDistance * maxTravelDistance;

        if (expired || tooFar)
        {
            // Expiry is not a hit. Block any further impact handling while
            // deferred destruction completes, without producing a fake splatter.
            hasImpacted = true;
            RegisterMiss();
            Destroy(gameObject);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasImpacted)
            return;

        if (scoreManager != null && !scoreManager.AcceptsRound(launchRoundId))
        {
            if (!scoreManager.IsRoundCurrent(launchRoundId))
            {
                hasImpacted = true;
                Destroy(gameObject);
            }
            return;
        }

        hasImpacted = true;

        ContactPoint contact = collision.GetContact(0);

        Vector3 impactPosition = contact.point;
        Vector3 impactNormal = contact.normal;

#if UNITY_EDITOR
        Debug.Log(
            $"Tomato hit: {collision.collider.name}"
        );
#endif

        float impactStrength = collision.relativeVelocity.magnitude;
        // Only an explicitly marked collider earns points. The first-impact
        // guard above prevents one tomato scoring through multiple contacts.
        bool scored = collision.collider.TryGetComponent<ScoreTarget>(out var scoreTarget) &&
            scoreTarget.RegisterHit(launchRoundId, impactPosition);
        if (!scored)
            RegisterMiss();

        if (gameAudio != null)
            gameAudio.PlayImpact(scored);
        if (scored && gameHaptics != null)
            gameHaptics.PlayPhotoHit();

        if (scored && collision.collider.TryGetComponent<PhotoHitFeedback>(out var hitFeedback))
            hitFeedback.Play();

        if (scored && collision.collider.attachedRigidbody != null &&
            collision.collider.attachedRigidbody.TryGetComponent<MovingTarget>(out var movement)) movement.NotifyHit();

        // Curved/skinned avatar surfaces use a short local burst, never floating rectangular stamps.
        collision.collider.TryGetComponent<AvatarHitRegion>(out var avatarRegion);
        AvatarTarget avatarOwner = collision.collider.attachedRigidbody != null
            ? collision.collider.attachedRigidbody.GetComponent<AvatarTarget>() : null;
        if (avatarRegion != null || avatarOwner != null)
        {
            if (scored && avatarRegion != null) avatarRegion.PlayHit(impactPosition, impactNormal);
            else if (scored && avatarOwner != null) avatarOwner.PlayHit(impactPosition, impactNormal);
            Destroy(gameObject);
            return;
        }

        // Generate splatter at the impact location.
        TomatoSplatterEffect.Create(
            impactPosition,
            impactNormal,
            impactStrength,
            collision.collider
        );

        // Remove the tomato after impact.
        Destroy(gameObject);
    }
}
