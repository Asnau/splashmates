using UnityEngine;

[DisallowMultipleComponent]
public sealed class GameSettings : MonoBehaviour
{
    private const string SoundKey = "Splat.Settings.SoundEnabled";
    private const string VibrationKey = "Splat.Settings.VibrationEnabled";
    private const string TutorialKey = "Splat.Settings.TutorialSeen";
    private const string MotionKey = "Splat.Settings.ReducedMotion";
    private const string VolumeKey = "Splat.Settings.MasterVolume";
    [SerializeField] private GameAudio gameAudio;
    private bool soundEnabled = true;
    private bool vibrationEnabled;
    private bool tutorialSeen;
    private bool reducedMotion;
    private float masterVolume = 0.8f;
    private bool volumeSavePending;
    private double saveVolumeAt;

    public bool SoundEnabled => soundEnabled;
    public bool VibrationEnabled => vibrationEnabled;
    public bool TutorialSeen => tutorialSeen;
    public bool ReducedMotion => reducedMotion;
    public float MasterVolume => masterVolume;

    private void Awake()
    {
        soundEnabled = PlayerPrefs.GetInt(SoundKey, 1) != 0;
        vibrationEnabled = PlayerPrefs.GetInt(VibrationKey, 0) != 0;
        tutorialSeen = PlayerPrefs.GetInt(TutorialKey, 0) != 0;
        reducedMotion = PlayerPrefs.GetInt(MotionKey, 0) != 0;
        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 0.8f));
        if (gameAudio != null)
        {
            gameAudio.SetSoundEnabled(soundEnabled);
            gameAudio.SetMasterVolume(masterVolume);
        }
    }

    public void SetSoundEnabled(bool enabled)
    {
        soundEnabled = enabled;
        if (gameAudio != null)
            gameAudio.SetSoundEnabled(enabled);
        PlayerPrefs.SetInt(SoundKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void SetVibrationEnabled(bool enabled)
    {
        vibrationEnabled = enabled;
        PlayerPrefs.SetInt(VibrationKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void MarkTutorialSeen()
    {
        if (tutorialSeen)
            return;
        tutorialSeen = true;
        PlayerPrefs.SetInt(TutorialKey, 1);
        PlayerPrefs.Save();
    }

    public void SetReducedMotion(bool enabled)
    {
        reducedMotion = enabled;
        PlayerPrefs.SetInt(MotionKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void SetMasterVolume(float value)
    {
        masterVolume = Mathf.Clamp01(value);
        if (gameAudio != null) gameAudio.SetMasterVolume(masterVolume);
        PlayerPrefs.SetFloat(VolumeKey, masterVolume);
        volumeSavePending = true;
        saveVolumeAt = Time.unscaledTimeAsDouble + 0.5;
    }

    private void Update()
    {
        if (volumeSavePending && Time.unscaledTimeAsDouble >= saveVolumeAt) FlushVolume();
    }
    private void OnDisable() => FlushVolume();
    private void OnApplicationQuit() => FlushVolume();
    private void OnApplicationPause(bool paused) { if (paused) FlushVolume(); }
    private void FlushVolume()
    {
        if (!volumeSavePending) return;
        PlayerPrefs.Save();
        volumeSavePending = false;
    }
}
