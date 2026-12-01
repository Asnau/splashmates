using UnityEngine;

// Visual clipping bounds in this object's local XY plane; never changes physics.
[DisallowMultipleComponent]
public sealed class RectangularSplatterSurface : MonoBehaviour
{
    [SerializeField] private Vector2 localCenter = Vector2.zero;
    [SerializeField] private Vector2 localSize = Vector2.one;

    internal Bounds LocalBounds => new Bounds(
        new Vector3(localCenter.x, localCenter.y, 0f),
        new Vector3(Mathf.Max(0.001f, localSize.x), Mathf.Max(0.001f, localSize.y), 0f));
}
