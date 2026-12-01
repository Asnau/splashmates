using UnityEngine;

[DisallowMultipleComponent]
public sealed class GameAudio : MonoBehaviour
{
    private const int VoiceCount = 4;
    private const float VoiceHeadroom = 0.7f;
    [SerializeField] private GameSession session;
    [SerializeField] private bool soundEnabled = true;
    [SerializeField, Range(0f, 1f)] private float masterVolume = 0.8f;
    [Header("Clips (replaceable)")]
    [SerializeField] private AudioClip throwClip;
    [SerializeField] private AudioClip impactClip;
    [SerializeField] private AudioClip photoHitClip;
    [Header("Levels")]
    [SerializeField, Range(0f, 1f)] private float throwVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float impactVolume = 0.85f;
    [SerializeField, Range(0f, 1f)] private float photoHitVolume = 1f;

    private readonly AudioSource[] voices = new AudioSource[VoiceCount];
    private readonly float[] voiceGains = new float[VoiceCount];
    private int nextVoice;
    private bool previouslyAllowed;
    private float previousMasterVolume = -1f;

    private bool CanPlay => isActiveAndEnabled && soundEnabled && masterVolume > 0f &&
        (session == null || session.IsPlaying);

    private void Awake()
    {
        for (int i = 0; i < VoiceCount; i++)
        {
            var voiceObject = new GameObject("SFXVoice_" + (i + 1));
            voiceObject.transform.SetParent(transform, false);
            AudioSource source = voiceObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            voices[i] = source;
        }
    }

    private void Update()
    {
        bool allowed = CanPlay;
        if (!allowed && previouslyAllowed)
            StopAll();
        if (masterVolume != previousMasterVolume)
        {
            for (int i = 0; i < VoiceCount; i++)
                voices[i].volume = Mathf.Clamp01(masterVolume) * voiceGains[i] * VoiceHeadroom;
            previousMasterVolume = masterVolume;
        }
        previouslyAllowed = allowed;
    }

    private void OnDisable() => StopAll();

    public void PlayThrow() => Play(throwClip, throwVolume);
    public void SetSoundEnabled(bool enabled)
    {
        soundEnabled = enabled;
        if (!enabled)
            StopAll();
    }

    public void SetMasterVolume(float value)
    {
        masterVolume = Mathf.Clamp01(value);
        for (int i = 0; i < VoiceCount; i++)
            if (voices[i] != null)
                voices[i].volume = masterVolume * voiceGains[i] * VoiceHeadroom;
    }

    public void PlayImpact(bool photoHit) => Play(photoHit ? photoHitClip : impactClip,
        photoHit ? photoHitVolume : impactVolume);

    private void Play(AudioClip clip, float gain)
    {
        if (!CanPlay || clip == null || gain <= 0f)
            return;

        int selected = nextVoice;
        for (int i = 0; i < VoiceCount; i++)
        {
            int candidate = (nextVoice + i) % VoiceCount;
            if (!voices[candidate].isPlaying)
            {
                selected = candidate;
                break;
            }
        }

        AudioSource source = voices[selected];
        source.Stop();
        source.clip = clip;
        voiceGains[selected] = Mathf.Clamp01(gain);
        source.volume = Mathf.Clamp01(masterVolume) * voiceGains[selected] * VoiceHeadroom;
        source.Play();
        nextVoice = (selected + 1) % VoiceCount;
    }

    private void StopAll()
    {
        foreach (AudioSource source in voices)
        {
            if (source == null)
                continue;
            source.Stop();
            source.clip = null;
        }
        nextVoice = 0;
    }
}
