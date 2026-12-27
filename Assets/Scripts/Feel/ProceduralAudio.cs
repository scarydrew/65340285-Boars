using Incremental.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Feel
{
    /// <summary>
    /// Full game audio manager combining imported free Unity Asset Store music, forest birds ambience,
    /// and high-quality impact/coin/victory SFX with clean procedural fallbacks for pickup scoop & toss whoosh.
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class ProceduralAudio : MonoBehaviour
    {
        public static float MusicGain { get; set; } = 0.22f;
        public static float AmbientGain { get; set; } = 0.24f;
        public static float SfxGain { get; set; } = 0.85f;

        [Header("Imported Asset Store Audio Clips")]
        public AudioClip musicLoopClip;
        public AudioClip forestAmbienceClip;
        public AudioClip boarHitClip;
        public AudioClip woodHitClip;
        public AudioClip rockHitClip;
        public AudioClip depositCoinClip;
        public AudioClip levelUpClip;

        private AudioSource _musicSource;
        private AudioSource _ambientSource;
        private AudioSource _sfxSource;

        private AudioClip _critHit;
        private AudioClip _pickupScoop;
        private AudioClip _tossWhoosh;
        private AudioClip _craftHammer;
        private AudioClip _uiClick;
        private AudioClip _exhaustedThud;
        private AudioClip _fallbackAmbient;

        private const int SampleRate = 44100;

        private void Awake()
        {
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
            _musicSource.spatialBlend = 0f;

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.playOnAwake = false;
            _ambientSource.loop = true;
            _ambientSource.spatialBlend = 0f;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            GenerateSupplementaryClips();
        }

        private void OnEnable()
        {
            GameEvents.OnTargetHit += HandleTargetHit;
            GameEvents.OnLevelUp += HandleLevelUp;
            GameEvents.OnCampUpgraded += HandleBuild;
            GameEvents.OnCharacterUpgraded += HandleUpgrade;
            GameEvents.OnItemCrafted += HandleBuild;
            GameEvents.OnUiClick += HandleUiClick;
            GameEvents.OnExhaustedSwing += HandleExhausted;
            GameEvents.OnBoarLoadedInProcessor += HandleBoarLoaded;
            GameEvents.OnResourceDeposited += HandleResourceDeposited;
            GameEvents.OnManualPickup += HandleManualPickup;
            GameEvents.OnManualToss += HandleManualToss;
        }

        private void OnDisable()
        {
            GameEvents.OnTargetHit -= HandleTargetHit;
            GameEvents.OnLevelUp -= HandleLevelUp;
            GameEvents.OnCampUpgraded -= HandleBuild;
            GameEvents.OnCharacterUpgraded -= HandleUpgrade;
            GameEvents.OnItemCrafted -= HandleBuild;
            GameEvents.OnUiClick -= HandleUiClick;
            GameEvents.OnExhaustedSwing -= HandleExhausted;
            GameEvents.OnBoarLoadedInProcessor -= HandleBoarLoaded;
            GameEvents.OnResourceDeposited -= HandleResourceDeposited;
            GameEvents.OnManualPickup -= HandleManualPickup;
            GameEvents.OnManualToss -= HandleManualToss;
        }

        private void Start()
        {
            if (musicLoopClip != null)
            {
                _musicSource.clip = musicLoopClip;
                _musicSource.volume = MusicGain;
                _musicSource.Play();
            }

            AudioClip amb = forestAmbienceClip != null ? forestAmbienceClip : _fallbackAmbient;
            if (amb != null)
            {
                _ambientSource.clip = amb;
                _ambientSource.volume = AmbientGain;
                _ambientSource.Play();
            }
        }

        public void SetVolumes(float music, float sfx, float ambient)
        {
            MusicGain = Mathf.Clamp01(music);
            SfxGain = Mathf.Clamp01(sfx);
            AmbientGain = Mathf.Clamp01(ambient);
            if (_musicSource != null) _musicSource.volume = MusicGain;
            if (_ambientSource != null) _ambientSource.volume = AmbientGain;
        }

        private void HandleTargetHit(HitEventData data)
        {
            AudioClip clip = data.Kind switch
            {
                TargetKind.Boar => boarHitClip != null ? boarHitClip : _exhaustedThud,
                TargetKind.Tree => woodHitClip != null ? woodHitClip : _exhaustedThud,
                _ => rockHitClip != null ? rockHitClip : _exhaustedThud
            };
            PlayClip(clip, data.IsKill ? 0.92f : 0.68f, Random.Range(0.90f, 1.10f));
            if (data.IsCrit)
                PlayClip(_critHit, 0.80f, Random.Range(0.96f, 1.06f));
        }

        private void HandleLevelUp(int _)
        {
            PlayClip(levelUpClip != null ? levelUpClip : _craftHammer, 0.78f, 1f);
        }

        private void HandleBuild(string id)
        {
            if (!string.IsNullOrEmpty(id))
                PlayClip(_craftHammer, 0.85f, 1f);
        }

        private void HandleUpgrade(string id)
        {
            if (!string.IsNullOrEmpty(id))
                PlayClip(depositCoinClip != null ? depositCoinClip : _pickupScoop, 0.72f, 1.18f);
        }

        private void HandleUiClick()
        {
            PlayClip(_uiClick, 0.48f, Random.Range(0.95f, 1.05f));
        }

        private void HandleExhausted()
        {
            PlayClip(_exhaustedThud, 0.65f, 0.85f);
        }

        private void HandleBoarLoaded(bool isGolden)
        {
            PlayClip(boarHitClip != null ? boarHitClip : _exhaustedThud, 0.85f, isGolden ? 1.15f : 0.78f);
        }

        private void HandleResourceDeposited(ResourceType type, double _)
        {
            float basePitch = type switch
            {
                ResourceType.Meat => 1.14f,
                ResourceType.Wood => 1.00f,
                _ => 0.92f
            };
            PlayClip(depositCoinClip != null ? depositCoinClip : _pickupScoop, 0.85f, basePitch + Random.Range(-0.06f, 0.06f));
        }

        private void HandleManualPickup()
        {
            PlayClip(_pickupScoop, 0.72f, Random.Range(0.94f, 1.08f));
        }

        private void HandleManualToss()
        {
            PlayClip(_tossWhoosh, 0.72f, Random.Range(0.92f, 1.08f));
        }

        private void PlayClip(AudioClip clip, float baseVol, float pitch)
        {
            if (clip == null || _sfxSource == null || SfxGain <= 0.001f) return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, baseVol * SfxGain);
        }

        private void GenerateSupplementaryClips()
        {
            _critHit         = CreateSweepClip("CritHit", 0.16f, 620f, 980f, 0.30f, noiseMix: 0.15f);
            _pickupScoop     = CreateSweepClip("PickupScoop", 0.11f, 340f, 760f, 0.28f, noiseMix: 0.10f);
            _tossWhoosh      = CreateSweepClip("TossWhoosh", 0.14f, 480f, 190f, 0.28f, noiseMix: 0.55f);
            _exhaustedThud   = CreateSweepClip("Exhausted", 0.14f, 130f, 75f, 0.25f, noiseMix: 0.15f);
            _uiClick         = CreateSweepClip("UiClick", 0.025f, 950f, 680f, 0.20f, noiseMix: 0.45f);
            _craftHammer     = CreateTriadClip("CraftHammer", new[] { 392f, 523.25f, 659.25f }, 0.11f, 0.28f);
            _fallbackAmbient = CreateAmbientBed("FallbackForestBed", 4.0f);
        }

        private static AudioClip CreateSweepClip(string name, float duration, float fStart, float fEnd, float amp, float noiseMix)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(duration * SampleRate));
            float[] samples = new float[len];
            var rng = new System.Random(name.GetHashCode());
            float phase = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float freq = Mathf.Lerp(fStart, fEnd, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float tone = Mathf.Sin(phase);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float env = Mathf.Pow(1f - t, 1.7f) * FadeEnvelope(i, len);
                samples[i] = Mathf.Lerp(tone, noise, noiseMix) * amp * env;
            }

            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateTriadClip(string name, float[] notes, float noteDur, float amp)
        {
            float step = noteDur * 0.78f;
            float totalDur = step * (notes.Length - 1) + noteDur * 1.4f;
            int len = Mathf.RoundToInt(totalDur * SampleRate);
            float[] samples = new float[len];

            for (int n = 0; n < notes.Length; n++)
            {
                int start = Mathf.RoundToInt(n * step * SampleRate);
                int noteLen = Mathf.RoundToInt(noteDur * 1.35f * SampleRate);
                float freq = notes[n];
                for (int i = 0; i < noteLen && start + i < len; i++)
                {
                    float t = i / (float)noteLen;
                    float env = Mathf.Pow(1f - t, 1.35f) * FadeEnvelope(i, noteLen);
                    float s = (Mathf.Sin(2f * Mathf.PI * freq * (i / (float)SampleRate)) * 0.75f +
                               Mathf.Sin(4f * Mathf.PI * freq * (i / (float)SampleRate)) * 0.25f) * amp * env;
                    samples[start + i] = Mathf.Clamp(samples[start + i] + s, -0.95f, 0.95f);
                }
            }

            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateAmbientBed(string name, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[len];
            var rng = new System.Random(777);
            float brown = 0f;
            for (int i = 0; i < len; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.985f + white * 0.03f, -1f, 1f);
                samples[i] = brown * 0.20f * FadeEnvelope(i, len, 0.06f);
            }
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float FadeEnvelope(int i, int len, float fadeFrac = 0.04f)
        {
            int fadeSamples = Mathf.Max(24, Mathf.Min(len / 4, Mathf.RoundToInt(SampleRate * 0.005f)));
            int tailSamples = Mathf.Max(fadeSamples, Mathf.RoundToInt(len * fadeFrac));
            float env = 1f;
            if (i < fadeSamples) env *= i / (float)fadeSamples;
            if (i > len - tailSamples) env *= Mathf.Max(0f, (len - i) / (float)tailSamples);
            return env;
        }
    }
}
