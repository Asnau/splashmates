using System;
using UnityEngine;

[Serializable]
internal sealed class ComboTracker
{
    [SerializeField] private int streak;
    [SerializeField] private int multiplier = 1;
    [SerializeField, HideInInspector] private double lastHitAt;

    public int Streak => streak;
    public int Multiplier => multiplier;

    public int RegisterHit(double now, float window, int hitsPerMultiplier, int maximumMultiplier)
    {
        Expire(now, window);
        streak++;
        multiplier = Math.Min(Math.Max(1, maximumMultiplier),
            1 + (streak - 1) / Math.Max(1, hitsPerMultiplier));
        lastHitAt = now;
        return multiplier;
    }

    public bool Expire(double now, float window)
    {
        return streak > 0 && now - lastHitAt >= Math.Max(0.1f, window) && Reset();
    }

    public bool Reset()
    {
        bool changed = streak != 0 || multiplier != 1;
        streak = 0;
        multiplier = 1;
        lastHitAt = 0.0;
        return changed;
    }
}
