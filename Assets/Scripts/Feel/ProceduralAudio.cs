using Incremental.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Feel
{
    /// <summary>
    /// Runtime synthesized PCM sound effects + gentle ambient forest/campfire bed
    /// (5 ms fade-in/out envelopes so every clip is crisp with zero clicks).
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class ProceduralAudio : MonoBehaviour
    {
        public static float SfxGain { get; set; } = 0.85f;
        public static float AmbientGain { get; set; } = 0.22f;

        private AudioSource _sfxSource;
        private AudioSource _ambientSource;

        private AudioClip _boarHit;
        private AudioClip _woodHit;
        private AudioClip _rockHit;
        private AudioClip _critHit;
        private AudioClip _pickupBlip;
        private AudioClip _levelUpSting;
        private AudioClip _craftHammer;
        private AudioClip _uiClick;
        private AudioClip _exhaustedThud;
        private AudioClip _ambientBed;

        private const int SampleRate = 44100;

        private void Awake()
        {
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.playOnAwake = false;
            _ambientSource.loop = true;
            _ambientSource.spatialBlend = 0f;

            GenerateClips();
        }

        private void OnEnable()
        {
            GameEvents.OnTargetHit += HandleTargetHit;
            GameEvents.OnResourceChanged += HandleResourceChanged;
            GameEvents.OnLevelUp += HandleLevelUp;
            GameEvents.OnCampUpgraded += HandleBuild;
            GameEvents.OnCharacterUpgraded += HandleUpgrade;
            GameEvents.OnItemCrafted += HandleBuild;
            GameEvents.OnUiClick += HandleUiClick;
            GameEvents.OnExhaustedSwing += HandleExhausted;
        }

        private void OnDisable()
        {
            GameEvents.OnTargetHit -= HandleTargetHit;
            GameEvents.OnResourceChanged -= HandleResourceChanged;
            GameEvents.OnLevelUp -= HandleLevelUp;
            GameEvents.OnCampUpgraded -= HandleBuild;
            GameEvents.OnCharacterUpgraded -= HandleUpgrade;
            GameEvents.OnItemCrafted -= HandleBuild;
            GameEvents.OnUiClick -= HandleUiClick;
            GameEvents.OnExhaustedSwing -= HandleExhausted;
        }

        private void Start()
        {
            if (_ambientBed != null)
            {
                _ambientSource.clip = _ambientBed;
                _ambientSource.volume = AmbientGain;
                _ambientSource.Play();
            }
        }

        public void SetVolumes(float sfx, float ambient)
        {
            SfxGain = Mathf.Clamp01(sfx);
            AmbientGain = Mathf.Clamp01(ambient);
            if (_ambientSource != null)
                _ambientSource.volume = AmbientGain;
        }

        private void HandleTargetHit(HitEventData data)
        {
            AudioClip clip = data.Kind switch
            {
                TargetKind.Boar => _boarHit,
                TargetKind.Tree => _woodHit,
                _ => _rockHit
            };
            PlayClip(clip, data.IsKill ? 0.95f : 0.72f, Random.Range(0.91f, 1.09f));
            if (data.IsCrit)
                PlayClip(_critHit, 0.85f, Random.Range(0.96f, 1.06f));
        }

        private void HandleResourceChanged(ResourceType _, int __, int delta)
        {
            if (delta > 0)
                PlayClip(_pickupBlip, 0.65f, Random.Range(0.92f, 1.08f));
        }

        private void HandleLevelUp(int _)
        {
            PlayClip(_levelUpSting, 0.95f, 1f);
        }

        private void HandleBuild(string id)
        {
            if (!string.IsNullOrEmpty(id))
                PlayClip(_craftHammer, 0.9f, 1f);
        }

        private void HandleUpgrade(string id)
        {
            if (!string.IsNullOrEmpty(id))
                PlayClip(_pickupBlip, 0.8f, 1.2f);
        }

        private void HandleUiClick()
        {
            PlayClip(_uiClick, 0.55f, Random.Range(0.95f, 1.05f));
        }

        private void HandleExhausted()
        {
            PlayClip(_exhaustedThud, 0.7f, 0.85f);
        }

        private void PlayClip(AudioClip clip, float baseVol, float pitch)
        {
            if (clip == null || _sfxSource == null || SfxGain <= 0.001f) return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, baseVol * SfxGain);
        }

        private void GenerateClips()
        {
            _boarHit       = CreateSweepClip("BoarHit", 0.11f, 165f, 65f, 0.35f, noiseMix: 0.4f);
            _woodHit       = CreateSweepClip("WoodHit", 0.10f, 340f, 190f, 0.30f, noiseMix: 0.25f);
            _rockHit       = CreateSweepClip("RockHit", 0.11f, 1180f, 520f, 0.22f, noiseMix: 0.35f);
            _critHit       = CreateSweepClip("CritHit", 0.16f, 620f, 980f, 0.32f, noiseMix: 0.15f);
            _pickupBlip    = CreateSweepClip("PickupBlip", 0.09f, 880f, 1320f, 0.26f, noiseMix: 0f);
            _exhaustedThud = CreateSweepClip("Exhausted", 0.14f, 130f, 75f, 0.25f, noiseMix: 0.1f);
            _uiClick       = CreateSweepClip("UiClick", 0.025f, 950f, 680f, 0.20f, noiseMix: 0.45f);
            _craftHammer   = CreateTriadClip("CraftHammer", new[] { 392f, 523.25f, 659.25f }, 0.11f, 0.28f);
            _levelUpSting  = CreateTriadClip("LevelUp", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.13f, 0.32f);
            _ambientBed    = CreateAmbientBed("AmbientForestBed", 5.0f);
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
                float env = Mathf.Pow(1f - t, 1.8f) * FadeEnvelope(i, len);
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
                float t = i / (float)len;
                float windSwell = 0.65f + 0.35f * Mathf.Sin(t * Mathf.PI * 2f);
                samples[i] = brown * 0.24f * windSwell * FadeEnvelope(i, len, 0.06f);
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
            if (i < fadeSamples)
                env *= i / (float)fadeSamples;
            if (i > len - tailSamples)
                env *= Mathf.Max(0f, (len - i) / (float)tailSamples);
            return env;
        }
    }
}
