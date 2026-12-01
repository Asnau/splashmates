using System;
using UnityEngine;

// Fixed-speed, low-arc ballistic aim. This changes direction, never impulse size.
// Uses ideal continuous gravity; damping and discrete physics can shift impact.
internal static class ProjectileAim
{
    internal static bool TryGetLaunchDirection(Vector3 displacement, float speed,
        Vector3 gravity, out Vector3 direction, out float flightTime)
    {
        direction = Vector3.zero;
        flightTime = 0f;
        double distanceSquared = displacement.sqrMagnitude;
        if (speed <= 0f || distanceSquared < 0.00000001)
            return false;

        // Solve |displacement - gravity * t² / 2|² = speed² * t².
        // The smaller positive t² gives the shallow/fast arc. This stable form
        // avoids subtracting almost equal numbers for short, high-speed throws.
        double speedSquared = (double)speed * speed;
        double a = speedSquared + Vector3.Dot(displacement, gravity);
        double discriminant = a * a - gravity.sqrMagnitude * distanceSquared;
        if (a <= 0.0 || discriminant < 0.0)
            return false;

        double timeSquared = 2.0 * distanceSquared / (a + Math.Sqrt(discriminant));
        flightTime = (float)Math.Sqrt(timeSquared);
        direction = (displacement - gravity * (float)(0.5 * timeSquared)).normalized;
        return true;
    }
}
