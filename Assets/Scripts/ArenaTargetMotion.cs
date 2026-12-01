using System;
using UnityEngine;

public enum ArenaMovementPattern { Roaming, Diagonal, Depth, Curved }

[Serializable]
public sealed class ArenaMovementTuning
{
    public ArenaMovementPattern pattern = ArenaMovementPattern.Curved;
    public float halfWidth = 3f, nearestDepth = 6f, farthestDepth = 10.5f;
    public float footprintRadius = .65f, turnDegreesPerSecond = 120f, waypointSeconds = 3.5f;
}

// Pure seeded path policy. The Rigidbody owner supplies safe bounds and accepts/rejects each step.
internal sealed class ArenaTargetMotion
{
    private uint random;
    private Vector2 goal, heading = Vector2.right;
    private float timer;
    private int lastDirection = 1;
    public Vector2 Position { get; private set; }
    public Vector2 Goal => goal;
    public void Reset(int roundId, int seed, Vector2 start)
    {
        random = unchecked((uint)seed ^ (uint)roundId * 1597334677u); if (random == 0) random = 1;
        Position = goal = start; heading = Vector2.right; timer = 0; lastDirection = 1;
    }
    public void Synchronize(Vector2 accepted) => Position = accepted;
    public void Replan() => timer = 0;
    public Vector2 Tick(bool playing, float dt, float speed, Vector2 minimum, Vector2 maximum,
        int direction, int difficulty, ArenaMovementTuning tuning)
    {
        if (!playing || dt <= 0 || speed <= 0 || minimum.x > maximum.x || minimum.y > maximum.y) return Position;
        timer -= dt;
        if (timer <= 0 || (goal - Position).sqrMagnitude < .16f || lastDirection != direction)
        {
            lastDirection = direction;
            float x = minimum.x + Next() * (maximum.x-minimum.x);
            float z = minimum.y + Next() * (maximum.y-minimum.y);
            if (tuning.pattern == ArenaMovementPattern.Depth) x = Position.x;
            if (tuning.pattern == ArenaMovementPattern.Diagonal)
            { x = Position.x < (minimum.x+maximum.x)*.5f ? maximum.x : minimum.x; z = Position.y < (minimum.y+maximum.y)*.5f ? maximum.y : minimum.y; }
            goal = new Vector2(x, z);
            timer = Math.Max(.8f, tuning.waypointSeconds * (difficulty == 2 ? .7f : difficulty == 1 ? .85f : 1));
        }
        Vector2 delta = goal-Position;
        float length = (float)Math.Sqrt(delta.sqrMagnitude);
        if (length < .001f) return Position;
        Vector2 wanted = delta/length;
        double current = Math.Atan2(heading.y, heading.x), desired = Math.Atan2(wanted.y, wanted.x);
        double angle = Math.Atan2(Math.Sin(desired-current), Math.Cos(desired-current));
        double rate = Math.Max(30, tuning.turnDegreesPerSecond) * Math.PI/180 * dt;
        // Curved roaming smoothly changes heading; other modes retain direct, readable traversals.
        if (tuning.pattern == ArenaMovementPattern.Curved)
        { current += Math.Max(-rate, Math.Min(rate, angle)); heading = new Vector2((float)Math.Cos(current), (float)Math.Sin(current)); }
        else heading = wanted;
        float step = Math.Min(Math.Min(3f, speed)*dt, length);
        Vector2 next = Position + heading*step;
        Position = new Vector2(Math.Max(minimum.x, Math.Min(maximum.x, next.x)), Math.Max(minimum.y, Math.Min(maximum.y, next.y)));
        if ((Position-next).sqrMagnitude > .000001f) timer = 0;
        return Position;
    }
    private float Next()
    { random ^= random << 13; random ^= random >> 17; random ^= random << 5; return (random & 0xFFFFFFu)/16777216f; }
}
