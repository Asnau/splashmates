using UnityEngine;

[DisallowMultipleComponent]
public sealed class GameHaptics : MonoBehaviour
{
    [SerializeField] private GameSettings settings;
    [SerializeField] private GameSession session;
    [SerializeField, Range(10, 50)] private int durationMilliseconds = 25;
    [SerializeField, Min(0.1f)] private float cooldown = 0.25f;
#if UNITY_ANDROID && !UNITY_EDITOR
    private AndroidJavaObject vibrator;
    private AndroidJavaClass vibrationEffectClass;
    private bool initialized, supported, useEffect;
    private double nextPulseAt;
#endif

    public void PlayPhotoHit()
    {
        if (!isActiveAndEnabled || durationMilliseconds <= 0 || cooldown < 0f ||
            settings == null || !settings.VibrationEnabled ||
            (session != null && !session.IsPlaying))
            return;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (Time.unscaledTimeAsDouble < nextPulseAt)
            return;
        try
        {
            if (!initialized)
                InitializeDevice();
            if (!supported)
                return;
            long duration = Mathf.Clamp(durationMilliseconds, 10, 50);
            if (useEffect)
            {
                using (var effect = vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", duration, -1))
                    vibrator.Call("vibrate", effect);
            }
            else
                vibrator.Call("vibrate", duration);
            nextPulseAt = Time.unscaledTimeAsDouble + Mathf.Max(0.1f, cooldown);
        }
        catch (AndroidJavaException exception)
        {
            supported = false;
            initialized = true;
            Debug.LogWarning("Vibration unavailable; gameplay continues. " + exception.Message, this);
        }
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private void InitializeDevice()
    {
        initialized = true;
        using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
        {
            if (activity == null)
                return;
            vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
        }
        supported = vibrator != null && vibrator.Call<bool>("hasVibrator");
        if (!supported)
            return;
        using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
            useEffect = version.GetStatic<int>("SDK_INT") >= 26;
        if (useEffect)
            vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
    }
#endif

    private void OnDisable() => CancelPulse();
    private void OnApplicationPause(bool paused) { if (paused) CancelPulse(); }

    private void CancelPulse()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (vibrator == null || !supported)
            return;
        try { vibrator.Call("cancel"); }
        catch (AndroidJavaException) { supported = false; }
#endif
    }

    private void OnDestroy()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        vibrationEffectClass?.Dispose();
        vibrator?.Dispose();
#endif
    }
}
