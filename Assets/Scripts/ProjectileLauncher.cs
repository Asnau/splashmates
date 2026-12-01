
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public class ProjectileLauncher : MonoBehaviour
{
    [Header("Projectile")]
    [SerializeField] private GameObject projectilePrefab;

    [Header("Throw Settings")]
    [SerializeField] private float throwForce = 12f;
    [SerializeField] private float spawnDistance = 0.7f;
    [SerializeField] private float aimDistance = 30f;
    [SerializeField, Min(0f)]
    [Tooltip("Minimum seconds between throws. Set to 0 for unrestricted throwing.")]
    private float throwCooldown = 0.15f;
    [SerializeField]
    [Tooltip("Use a shallow gravity-compensated arc toward the clicked point. Disable to keep the original aim direction.")]
    private bool compensateForGravity = true;

    private double nextAllowedThrowTime;
    private EventSystem pointerEventSystem;
    private PointerEventData pointerData;
    private readonly List<RaycastResult> uiRaycasts = new List<RaycastResult>(8);
    private readonly TouchGestureGate touchGate = new TouchGestureGate();

    [Header("Camera")]
    [SerializeField] private Camera playerCamera;
    [Header("Scoring")]
    [SerializeField] private GameScore gameScore;
    [Header("Audio")]
    [SerializeField] private GameAudio gameAudio;
    [SerializeField] private GameHaptics gameHaptics;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = GetComponent<Camera>();
    }

    private void Update()
    {
        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen != null)
        {
            var primary = touchscreen.primaryTouch;
            bool began = primary.press.wasPressedThisFrame;
            bool active = primary.press.isPressed || began;
            if (active)
            {
                if (touchGate.TryBegin(1, began)) ThrowProjectile(primary.position.ReadValue());
                return;
            }
        }
        touchGate.TryBegin(0, false);
        // Android's compatibility mouse events must not duplicate a touch throw.
        Mouse mouse = Mouse.current;
        if ((!Application.isMobilePlatform || Application.isEditor) && mouse != null && mouse.leftButton.wasPressedThisFrame)
            ThrowProjectile(mouse.position.ReadValue());
    }

    private void OnDisable() => touchGate.Reset();
    private void OnApplicationPause(bool paused) { if (paused) touchGate.Reset(); }
    
private void ThrowProjectile(Vector2 screenPosition)
{
    if (projectilePrefab == null || playerCamera == null)
    {
        Debug.LogWarning("Projectile prefab or camera is missing.");
        return;
    }

    double now = Time.timeAsDouble;
    if (gameScore != null && !gameScore.CanAcceptHits)
        return;
    if (!Screen.safeArea.Contains(screenPosition) || IsPointerOverUI(screenPosition))
        return;
    if (throwCooldown > 0f && now < nextAllowedThrowTime)
        return;

    // Calculate ray from actual mouse position.
    Ray ray = playerCamera.ScreenPointToRay(screenPosition);

    Vector3 targetPoint = ray.origin + ray.direction * aimDistance;

    if (Physics.Raycast(ray, out RaycastHit hit, aimDistance))
    {
        targetPoint = hit.point;
    }

    // Spawn projectile in front of camera.
    Vector3 spawnPosition =
        playerCamera.transform.position +
        playerCamera.transform.forward * spawnDistance;

    Vector3 throwDirection =
        (targetPoint - spawnPosition).normalized;

    GameObject projectile = Instantiate(
        projectilePrefab,
        spawnPosition,
        Quaternion.identity
    );

    // Only a successful spawn starts the cooldown; rejected clicks are ignored.
    nextAllowedThrowTime = now + Mathf.Max(0f, throwCooldown);

    if (projectile.TryGetComponent<TomatoImpact>(out var impact))
    {
        impact.SetScoreManager(gameScore);
        impact.SetAudio(gameAudio);
        impact.SetHaptics(gameHaptics);
    }

    Rigidbody rb = projectile.GetComponent<Rigidbody>();

    if (rb != null)
    {
        if (compensateForGravity && rb.useGravity && throwForce > 0f &&
            ProjectileAim.TryGetLaunchDirection(targetPoint - spawnPosition,
                throwForce / rb.mass, Physics.gravity, out Vector3 compensatedDirection, out _))
        {
            throwDirection = compensatedDirection;
        }

        rb.AddForce(
            throwDirection * throwForce,
            ForceMode.Impulse
        );
    }
    if (gameAudio != null)
        gameAudio.PlayThrow();
}

    private bool IsPointerOverUI(Vector2 screenPosition)
    {
        EventSystem current = EventSystem.current;
        if (current == null)
            return false;
        if (pointerData == null || pointerEventSystem != current)
        {
            pointerEventSystem = current;
            pointerData = new PointerEventData(current);
        }
        pointerData.Reset();
        pointerData.position = screenPosition;
        uiRaycasts.Clear();
        current.RaycastAll(pointerData, uiRaycasts);
        foreach (RaycastResult hit in uiRaycasts)
        {
            // A future world PhysicsRaycaster must not block gameplay clicks.
            if (hit.module is GraphicRaycaster)
                return true;
        }
        return false;
    }

}
