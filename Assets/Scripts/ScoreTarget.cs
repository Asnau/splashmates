using UnityEngine;

[DisallowMultipleComponent]
public sealed class ScoreTarget : MonoBehaviour
{
    [SerializeField] private GameScore scoreManager;
    [SerializeField, Min(0)] private int pointsPerHit = 10;
    public void Configure(GameScore score, int points)
    {
        scoreManager = score; pointsPerHit = Mathf.Max(0, points);
    }

    internal bool RegisterHit(int roundId, Vector3 hitPosition)
    {
        if (!isActiveAndEnabled || scoreManager == null || !scoreManager.AcceptsRound(roundId))
            return false;

        scoreManager.RegisterTargetHit(pointsPerHit, hitPosition);
        return true;
    }
}
