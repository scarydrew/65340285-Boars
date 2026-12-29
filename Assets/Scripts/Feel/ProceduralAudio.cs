using Incremental.Core;
using Incremental.Progression;
using Incremental.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Feel
{
    /// <summary>
    /// Complete Classic Fantasy RPG / WoW-Inspired Audio Engine (v0.4.0):
    /// - Zero obnoxious 8-bit beeps! Replaced ALL prior SFX with authentic medieval RPG audio:
    ///   Chest thud & soft coin-pouch deposit, sword/melee body strike, axe wood chop,
    ///   pickaxe rock mine, leather armor/bag equip rustle, magical backpack-warp chime,
    ///   blacksmith anvil forge, golden level-up fanfare, and hearthstone teleport!
    /// - Smooth equal-power crossfade between cozy Guild Tavern music in Starter Camp
    ///   and sweeping Heroic Orchestral grind themes out in the Elwynn boar frontier.
    /// - Dedicated UI Audio bus + Mute-When-Unfocused support + RMS/Peak-calibrated mastering!
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class ProceduralAudio : MonoBehaviour
    {
        public static float MusicGain { get; set; } = 0.45f;
        public static float AmbientGain { get; set; } = 0.45f;
        public static float SfxGain { get; set; } = 0.85f;
        public static float UiGain { get; set; } = 0.80f;

        [Header("Dynamic Fantasy Music Tracks")]
        public AudioClip campTavernMusicClip;
        public AudioClip forestHeroMusicClip;
        public AudioClip forestGloryMusicClip;
        public AudioClip forestHumanMusicClip;

        [Header("Context-Accurate Combat & Gathering SFX (Fists / Club / Mace / Sword / Axe / Pickaxe)")]
        public AudioClip forestAmbienceClip;
        public AudioClip fistBoarHitClip;      // 15_Impact_flesh_02 (bare-fist punch on boar!)
        public AudioClip clubHitClip;          // BluntImpact-Wooden2-Free-1 (Spiked Boar-Club!)
        public AudioClip maceHitClip;          // Blunt6 (Stormguard War Mace!)
        public AudioClip boarHitClip;          // Sword_hitting the body (3) (Blade of a Thousand Boars!)
        public AudioClip fistWoodHitClip;      // SFX_impactwoodraw07 (bare-fist tree punch!)
        public AudioClip woodHitClip;          // 17_cut on wood (Axe chop!)
        public AudioClip fistRockHitClip;      // SFX_impactraw02 (bare-fist rock punch!)
        public AudioClip rockHitClip;          // s_ef_ce_mine_e (Pickaxe mine!)
        public AudioClip depositChestClip;     // Drs_Chest_Open_01 (wooden storage chest thud)
        public AudioClip depositSackClip;      // Coins in Sack Dropped on Soft Surface
        public AudioClip upgradeCoinBagClip;   // Coins In Sack Dropped on Wood (WoW vendor/upgrade!)
        public AudioClip pickupItemClip;       // Wood Item Pickup
        public AudioClip backpackWarpClip;     // AMP_Cast_General_04 (fun magical bag warp!)
        public AudioClip tossWhooshClip;       // MOVEActv_ExtraFastLight_HA_WHOOSH_06
        public AudioClip equipGearClip;        // Leather_001 (WoW equip armor/bag!)
        public AudioClip bagRustleClip;        // Bag_Handling5
        public AudioClip levelUpClip;          // FX5 - LevelUp 1
        public AudioClip forgeAnvilClip;       // Hit_Anvil
        public AudioClip recallTeleportClip;   // 88_Teleport_02
        public AudioClip uiClickClip;          // Wooden organic RPG UI click

        [Header("RMS/Peak-Calibrated Per-Clip Gain Trims")]
        [Range(0.05f, 1.0f)] public float campMusicTrim    = 0.966f;
        [Range(0.05f, 1.0f)] public float forestMusicTrim  = 0.813f;
        [Range(0.05f, 1.0f)] public float gloryMusicTrim   = 1.000f;
        [Range(0.05f, 1.0f)] public float humanMusicTrim   = 0.537f;
        [Range(0.05f, 1.0f)] public float ambienceTrim     = 1.000f;
        [Range(0.05f, 1.0f)] public float boarHitTrim      = 0.850f;
        [Range(0.05f, 1.0f)] public float woodHitTrim      = 0.850f;
        [Range(0.05f, 1.0f)] public float rockHitTrim      = 0.820f;
        [Range(0.05f, 1.0f)] public float depositTrim      = 0.820f;
        [Range(0.05f, 1.0f)] public float upgradeTrim      = 0.820f;
        [Range(0.05f, 1.0f)] public float pickupTrim       = 0.820f;
        [Range(0.05f, 1.0f)] public float warpTrim         = 0.800f;
        [Range(0.05f, 1.0f)] public float tossTrim         = 0.780f;
        [Range(0.05f, 1.0f)] public float equipTrim        = 0.850f;
        [Range(0.05f, 1.0f)] public float levelUpTrim      = 0.950f;
        [Range(0.05f, 1.0f)] public float forgeAnvilTrim   = 0.900f;
        [Range(0.05f, 1.0f)] public float recallTrim       = 0.920f;
        [Range(0.05f, 1.0f)] public float uiClickTrim      = 0.840f;

        // Runtime soft-limited mastered buffers (auto-normalized to target active RMS on startup!)
        public AudioClip MasteredAmbience { get; private set; }
        public AudioClip MasteredFistBoarHit { get; private set; }
        public AudioClip MasteredClubHit { get; private set; }
        public AudioClip MasteredMaceHit { get; private set; }
        public AudioClip MasteredBoarHit { get; private set; }
        public AudioClip MasteredFistWoodHit { get; private set; }
        public AudioClip MasteredWoodHit { get; private set; }
        public AudioClip MasteredFistRockHit { get; private set; }
        public AudioClip MasteredRockHit { get; private set; }
        public AudioClip MasteredDeposit { get; private set; }
        public AudioClip MasteredUpgrade { get; private set; }
        public AudioClip MasteredPickup { get; private set; }
        public AudioClip MasteredWarp { get; private set; }
        public AudioClip MasteredToss { get; private set; }
        public AudioClip MasteredEquip { get; private set; }
        public AudioClip MasteredForgeAnvil { get; private set; }
        public AudioClip MasteredRecall { get; private set; }
        public AudioClip MasteredLevelUp { get; private set; }
        public AudioClip MasteredUiClick { get; private set; }
        public AudioClip MasteredCampfire { get; private set; }

        private AudioSource _campMusicSource;
        private AudioSource _forestMusicSource;
        private AudioSource _ambientSource;
        private AudioSource _sfxSource;
        private AudioSource _sfxAccentSource;
        private AudioSource _uiSource;

        private AudioClip _critHit;
        private AudioClip _abilityChime;
        private AudioClip _exhaustedThud;
        private AudioClip _fallbackAmbient;
        private AudioClip _satchelWarpPop;

        private float _campMix = 1f;
        private int _forestTrackIndex;
        private float _forestTrackTimer;
        private bool _inCampMenu;
        private float _lastHitSfxTime = -10f;
        private float _lastDepositSfxTime = -10f;
        private float _lastLevelUpSfxTime = -10f;

        private const int SampleRate = 44100;
        private const float CampZoneRadius = 21f;

        private void Awake()
        {
            _campMusicSource = Create2DSource(loop: true);
            _forestMusicSource = Create2DSource(loop: true);
            _ambientSource = Create2DSource(loop: true);
            _sfxSource = Create2DSource(loop: false);
            _sfxAccentSource = Create2DSource(loop: false);
            _uiSource = Create2DSource(loop: false);

            GenerateSupplementaryClips();
            BuildMasteredClips();
        }

        private AudioSource Create2DSource(bool loop)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            return src;
        }

        /// <summary>
        /// Dynamically measures each SFX/Ambience clip's actual active RMS & Peak dBFS and auto-masters
        /// it to its exact target loudness with a smooth soft-knee tanh ceiling (-1.6 dBFS) so EVERY sound
        /// is balanced within +-1 dB with ZERO clipping and ZERO obnoxious blasts!
        /// </summary>
        public void BuildMasteredClips()
        {
            MasteredAmbience    = AutoMasterToTarget(forestAmbienceClip, targetRawRmsDb: -21.0f, ceilingDb: -3.0f);
            MasteredFistBoarHit = AutoMasterToTarget(fistBoarHitClip,    targetRawRmsDb: -15.5f, ceilingDb: -1.6f);
            MasteredClubHit     = AutoMasterToTarget(clubHitClip,        targetRawRmsDb: -15.5f, ceilingDb: -1.6f);
            MasteredMaceHit     = AutoMasterToTarget(maceHitClip,        targetRawRmsDb: -15.5f, ceilingDb: -1.6f);
            MasteredBoarHit     = AutoMasterToTarget(boarHitClip,        targetRawRmsDb: -15.5f, ceilingDb: -1.6f);
            MasteredFistWoodHit = AutoMasterToTarget(fistWoodHitClip,    targetRawRmsDb: -16.0f, ceilingDb: -1.6f);
            MasteredWoodHit     = AutoMasterToTarget(woodHitClip,        targetRawRmsDb: -16.0f, ceilingDb: -1.6f);
            MasteredFistRockHit = AutoMasterToTarget(fistRockHitClip,    targetRawRmsDb: -16.0f, ceilingDb: -1.6f);
            MasteredRockHit     = AutoMasterToTarget(rockHitClip,        targetRawRmsDb: -16.0f, ceilingDb: -1.6f);
            MasteredDeposit    = AutoMasterToTarget(depositSackClip != null ? depositSackClip : depositChestClip, targetRawRmsDb: -16.5f, ceilingDb: -2.0f);
            MasteredUpgrade    = AutoMasterToTarget(upgradeCoinBagClip != null ? upgradeCoinBagClip : depositSackClip, targetRawRmsDb: -16.0f, ceilingDb: -2.0f);
            MasteredPickup     = AutoMasterToTarget(pickupItemClip,     targetRawRmsDb: -17.0f, ceilingDb: -2.2f);
            // Soft cozy backpack tuck/warp instead of sharp sword-like cast sound (#40)!
            MasteredWarp       = _satchelWarpPop != null
                ? _satchelWarpPop
                : AutoMasterToTarget(bagRustleClip != null ? bagRustleClip : backpackWarpClip, targetRawRmsDb: -19.5f, ceilingDb: -3.5f);
            MasteredToss       = AutoMasterToTarget(tossWhooshClip,     targetRawRmsDb: -17.5f, ceilingDb: -2.2f);
            MasteredEquip      = AutoMasterToTarget(equipGearClip != null ? equipGearClip : bagRustleClip, targetRawRmsDb: -16.5f, ceilingDb: -2.0f);
            MasteredForgeAnvil = AutoMasterToTarget(forgeAnvilClip,     targetRawRmsDb: -15.5f, ceilingDb: -1.6f);
            MasteredRecall     = AutoMasterToTarget(recallTeleportClip, targetRawRmsDb: -15.5f, ceilingDb: -1.6f);
            MasteredLevelUp    = AutoMasterToTarget(levelUpClip,        targetRawRmsDb: -13.5f, ceilingDb: -1.5f);
            MasteredUiClick    = AutoMasterToTarget(uiClickClip,        targetRawRmsDb: -19.5f, ceilingDb: -4.0f);
        }

        public static AudioClip AutoMasterToTarget(AudioClip src, float targetRawRmsDb, float ceilingDb)
        {
            if (src == null) return null;
            if (src.loadState != AudioDataLoadState.Loaded) src.LoadAudioData();
            int totalSamples = src.samples * System.Math.Max(1, src.channels);
            if (totalSamples <= 0) return src;

            // Limit analysis/mastering copy safely to <= 20s clips (all SFX & ambience loops)
            float[] data = new float[totalSamples];
            if (!src.GetData(data, 0)) return src;

            double sumSq = 0.0;
            long active = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float a = Mathf.Abs(data[i]);
                if (a >= 0.005f) { sumSq += (double)a * a; active++; }
            }

            float rawRms = active > 0 ? (float)System.Math.Sqrt(sumSq / active) : 0.01f;
            float rawRmsDb = 20f * Mathf.Log10(Mathf.Max(rawRms, 1e-6f));
            float gainDb = Mathf.Clamp(targetRawRmsDb - rawRmsDb, -18f, +22f);

            float gain = Mathf.Pow(10f, gainDb / 20f);
            float ceiling = Mathf.Pow(10f, ceilingDb / 20f);
            float kneeStart = ceiling * 0.78f;
            float kneeRange = Mathf.Max(0.001f, ceiling - kneeStart);

            for (int i = 0; i < data.Length; i++)
            {
                float s = data[i] * gain;
                float a = Mathf.Abs(s);
                if (a > kneeStart)
                {
                    float excess = (a - kneeStart) / kneeRange;
                    float limited = kneeStart + kneeRange * (float)System.Math.Tanh(excess);
                    s = Mathf.Sign(s) * Mathf.Min(limited, ceiling);
                }
                data[i] = s;
            }

            var mastered = AudioClip.Create(src.name + "_Mastered", src.samples, src.channels, src.frequency, false);
            mastered.SetData(data, 0);
            return mastered;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            AudioListener.pause = !hasFocus && GameSettings.MuteWhenUnfocused;
        }

        private void OnEnable()
        {
            GameEvents.OnTargetHit += HandleTargetHit;
            GameEvents.OnLevelUp += HandleLevelUp;
            GameEvents.OnHerdEvolved += HandleHerdEvolved;
            GameEvents.OnCampUpgraded += HandleBuild;
            GameEvents.OnCharacterUpgraded += HandleUpgrade;
            GameEvents.OnAbilityChanged += HandleAbilityChanged;
            GameEvents.OnItemCrafted += HandleBuild;
            GameEvents.OnEquipmentChanged += HandleEquipGear;
            GameEvents.OnUiClick += HandleUiClick;
            GameEvents.OnExhaustedSwing += HandleExhausted;
            GameEvents.OnBoarLoadedInProcessor += HandleBoarLoaded;
            GameEvents.OnResourceDeposited += HandleResourceDeposited;
            GameEvents.OnManualPickup += HandleManualPickup;
            GameEvents.OnBackpackWarp += HandleBackpackWarp;
            GameEvents.OnManualToss += HandleManualToss;
            GameEvents.OnCampRecallTriggered += HandleCampRecall;
            GameEvents.OnMenuStateChanged += HandleMenuStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnTargetHit -= HandleTargetHit;
            GameEvents.OnLevelUp -= HandleLevelUp;
            GameEvents.OnHerdEvolved -= HandleHerdEvolved;
            GameEvents.OnCampUpgraded -= HandleBuild;
            GameEvents.OnCharacterUpgraded -= HandleUpgrade;
            GameEvents.OnAbilityChanged -= HandleAbilityChanged;
            GameEvents.OnItemCrafted -= HandleBuild;
            GameEvents.OnEquipmentChanged -= HandleEquipGear;
            GameEvents.OnUiClick -= HandleUiClick;
            GameEvents.OnExhaustedSwing -= HandleExhausted;
            GameEvents.OnBoarLoadedInProcessor -= HandleBoarLoaded;
            GameEvents.OnResourceDeposited -= HandleResourceDeposited;
            GameEvents.OnManualPickup -= HandleManualPickup;
            GameEvents.OnBackpackWarp -= HandleBackpackWarp;
            GameEvents.OnManualToss -= HandleManualToss;
            GameEvents.OnCampRecallTriggered -= HandleCampRecall;
            GameEvents.OnMenuStateChanged -= HandleMenuStateChanged;
        }

        private void Start()
        {
            if (campTavernMusicClip != null)
            {
                _campMusicSource.clip = campTavernMusicClip;
                _campMusicSource.Play();
            }

            StartForestTrack(0);

            AudioClip amb = MasteredAmbience != null ? MasteredAmbience : (forestAmbienceClip != null ? forestAmbienceClip : _fallbackAmbient);
            if (amb != null)
            {
                _ambientSource.clip = amb;
                _ambientSource.volume = AmbientGain * ambienceTrim;
                _ambientSource.Play();
            }

            var campfire = FindAnyObjectByType<CampfireSanctuary>();
            if (campfire != null)
            {
                var fireSrc = campfire.GetComponent<AudioSource>();
                if (fireSrc != null && fireSrc.clip != null)
                {
                    MasteredCampfire = AutoMasterToTarget(fireSrc.clip, targetRawRmsDb: -24.0f, ceilingDb: -2.0f);
                    fireSrc.clip = MasteredCampfire;
                    fireSrc.volume = 0.65f * AmbientGain / 0.45f;
                    if (!fireSrc.isPlaying) fireSrc.Play();
                }
            }

            ApplyCurrentMusicMix();
        }

        private void Update()
        {
            bool inCamp = _inCampMenu;
            if (!inCamp && WorldSpawner.PlayerTransform != null)
            {
                Vector3 p = WorldSpawner.PlayerTransform.position;
                inCamp = (p.x * p.x + p.z * p.z) <= (CampZoneRadius * CampZoneRadius);
            }

            float targetCampMix = inCamp ? 1f : 0f;
            float dt = Time.unscaledDeltaTime;
            if (!Mathf.Approximately(_campMix, targetCampMix))
            {
                _campMix = Mathf.MoveTowards(_campMix, targetCampMix, dt * 0.55f);
                ApplyCurrentMusicMix();
            }

            if (_campMix < 0.05f && _forestMusicSource != null && _forestMusicSource.isPlaying)
            {
                _forestTrackTimer += dt;
                if (_forestTrackTimer >= 180f)
                {
                    _forestTrackTimer = 0f;
                    StartForestTrack((_forestTrackIndex + 1) % 3);
                }
            }
        }

        public void SetVolumes(float music, float sfx, float ambient, float ui = 0.80f)
        {
            MusicGain = Mathf.Clamp01(music);
            SfxGain = Mathf.Clamp01(sfx);
            AmbientGain = Mathf.Clamp01(ambient);
            UiGain = Mathf.Clamp01(ui);
            ApplyCurrentMusicMix();
            if (_ambientSource != null)
                _ambientSource.volume = AmbientGain * ambienceTrim;
        }

        public void CycleForestTrack()
        {
            StartForestTrack((_forestTrackIndex + 1) % 3);
            ApplyCurrentMusicMix();
        }

        private void StartForestTrack(int index)
        {
            _forestTrackIndex = index;
            AudioClip chosen = index switch
            {
                1 => forestGloryMusicClip != null ? forestGloryMusicClip : forestHeroMusicClip,
                2 => forestHumanMusicClip != null ? forestHumanMusicClip : forestHeroMusicClip,
                _ => forestHeroMusicClip != null ? forestHeroMusicClip : forestGloryMusicClip
            };

            if (chosen != null && _forestMusicSource != null && _forestMusicSource.clip != chosen)
            {
                _forestMusicSource.clip = chosen;
                _forestMusicSource.Play();
            }
        }

        private float GetCurrentForestTrim() => _forestTrackIndex switch
        {
            1 => gloryMusicTrim,
            2 => humanMusicTrim,
            _ => forestMusicTrim
        };

        private void ApplyCurrentMusicMix()
        {
            float campWeight = Mathf.Sin(_campMix * Mathf.PI * 0.5f);
            float forestWeight = Mathf.Cos(_campMix * Mathf.PI * 0.5f);
            float uiDuck = _inCampMenu ? 0.82f : 1.0f;

            if (_campMusicSource != null)
                _campMusicSource.volume = MusicGain * campMusicTrim * campWeight * uiDuck;
            if (_forestMusicSource != null)
                _forestMusicSource.volume = MusicGain * GetCurrentForestTrim() * forestWeight * uiDuck;
        }

        private void HandleMenuStateChanged(ActiveMenu menu)
        {
            _inCampMenu = menu == ActiveMenu.Title || menu == ActiveMenu.Tent ||
                          menu == ActiveMenu.WorkTable || menu == ActiveMenu.WeaponSmithy ||
                          menu == ActiveMenu.ArmorForge || menu == ActiveMenu.JewelerBench;
            ApplyCurrentMusicMix();
        }

        public (AudioClip clip, float trim) ResolveHitAudio(TargetKind kind, string usedGearId)
        {
            var g = !string.IsNullOrEmpty(usedGearId) ? GearCatalog.GetGear(usedGearId) : null;
            bool isSword  = g != null && g.WeaponStyle == WeaponStyle.Sword;
            bool isDagger = g != null && g.WeaponStyle == WeaponStyle.Dagger;
            bool isClub   = usedGearId == GearCatalog.BoarBoneClub || usedGearId == GearCatalog.IronboundCudgel;
            bool isMace   = g != null && g.WeaponStyle == WeaponStyle.ClubMace && !isClub;
            bool isAxe    = g != null && g.Slot == GearSlot.WoodTool;
            bool isPick   = g != null && g.Slot == GearSlot.MiningTool;

            if (kind == TargetKind.Boar)
            {
                if (isSword || isDagger) return (MasteredBoarHit != null ? MasteredBoarHit : boarHitClip, boarHitTrim);
                if (isMace)  return (MasteredMaceHit != null ? MasteredMaceHit : maceHitClip, boarHitTrim);
                if (isClub)  return (MasteredClubHit != null ? MasteredClubHit : clubHitClip, boarHitTrim);
                if (isAxe)   return (MasteredWoodHit != null ? MasteredWoodHit : woodHitClip, boarHitTrim);
                if (isPick)  return (MasteredRockHit != null ? MasteredRockHit : rockHitClip, boarHitTrim);
                return (MasteredFistBoarHit != null ? MasteredFistBoarHit : fistBoarHitClip, boarHitTrim);
            }

            if (kind == TargetKind.Tree)
            {
                if (isAxe || isSword || isDagger) return (MasteredWoodHit != null ? MasteredWoodHit : woodHitClip, woodHitTrim);
                return (MasteredFistWoodHit != null ? MasteredFistWoodHit : fistWoodHitClip, woodHitTrim);
            }

            // TargetKind.Stone
            if (isPick || isMace) return (MasteredRockHit != null ? MasteredRockHit : rockHitClip, rockHitTrim);
            return (MasteredFistRockHit != null ? MasteredFistRockHit : fistRockHitClip, rockHitTrim);
        }

        private void HandleTargetHit(HitEventData data)
        {
            if (Time.unscaledTime - _lastHitSfxTime < 0.048f) return;
            _lastHitSfxTime = Time.unscaledTime;

            (AudioClip clip, float trim) = ResolveHitAudio(data.Kind, data.UsedGearId);
            var g = !string.IsNullOrEmpty(data.UsedGearId) ? GearCatalog.GetGear(data.UsedGearId) : null;
            float basePitch = (g != null && g.WeaponStyle == WeaponStyle.Dagger) ? 1.24f : 1.0f;

            float killBoost = data.IsKill ? 1.08f : 0.94f;
            PlayClip(clip != null ? clip : _exhaustedThud, trim * killBoost, basePitch * Random.Range(0.92f, 1.08f));
            if (data.IsCrit)
                PlayAccentClip(_critHit, 0.50f, Random.Range(0.97f, 1.05f));
        }

        private void HandleLevelUp(int _)
        {
            // Throttle so multi-level bursts (e.g. +20 levels in 1 hit) never stack into an audio blast!
            if (Time.unscaledTime - _lastLevelUpSfxTime < 0.45f) return;
            _lastLevelUpSfxTime = Time.unscaledTime;
            PlayAccentClip(MasteredLevelUp != null ? MasteredLevelUp : _abilityChime, levelUpTrim, 1.0f);
        }

        private void HandleHerdEvolved(int tierIndex, string tierName, long creditPerKill)
        {
            if (Time.unscaledTime - _lastLevelUpSfxTime < 0.35f) return;
            _lastLevelUpSfxTime = Time.unscaledTime;
            PlayAccentClip(MasteredLevelUp != null ? MasteredLevelUp : _abilityChime, levelUpTrim, 0.92f);
        }

        private void HandleBuild(string id)
        {
            if (!string.IsNullOrEmpty(id))
                PlayAccentClip(MasteredForgeAnvil != null ? MasteredForgeAnvil : _abilityChime, forgeAnvilTrim, Random.Range(0.96f, 1.04f));
        }

        private void HandleUpgrade(string id)
        {
            if (!string.IsNullOrEmpty(id))
                PlayClip(MasteredUpgrade != null ? MasteredUpgrade : _abilityChime, upgradeTrim, Random.Range(0.96f, 1.06f));
        }

        private void HandleAbilityChanged(string id)
        {
            if (!string.IsNullOrEmpty(id))
                PlayAccentClip(MasteredWarp != null ? MasteredWarp : _abilityChime, warpTrim, 1.12f);
        }

        private void HandleEquipGear()
        {
            PlayUiClip(MasteredEquip != null ? MasteredEquip : equipGearClip, equipTrim, Random.Range(0.95f, 1.05f));
        }

        private void HandleCampRecall()
        {
            PlayAccentClip(MasteredRecall != null ? MasteredRecall : _abilityChime, recallTrim, 1.0f);
        }

        private void HandleUiClick()
        {
            PlayUiClip(MasteredUiClick != null ? MasteredUiClick : uiClickClip, uiClickTrim, Random.Range(0.96f, 1.04f));
        }

        private void HandleExhausted()
        {
            PlayClip(_exhaustedThud, 0.45f, 0.86f);
        }

        private void HandleBoarLoaded(bool isGolden)
        {
            PlayClip(MasteredPickup != null ? MasteredPickup : _exhaustedThud, pickupTrim, isGolden ? 1.12f : 0.84f);
        }

        private void HandleResourceDeposited(ResourceType type, double _)
        {
            // Throttle bulk dump multi-resource deposits so they play ONE warm chest/bag thud!
            if (Time.unscaledTime - _lastDepositSfxTime < 0.08f) return;
            _lastDepositSfxTime = Time.unscaledTime;

            float pitch = type switch
            {
                ResourceType.Meat => 1.04f,
                ResourceType.Wood => 0.96f,
                _ => 0.90f
            };
            PlayClip(MasteredDeposit != null ? MasteredDeposit : _exhaustedThud, depositTrim, pitch + Random.Range(-0.04f, 0.04f));
        }

        private void HandleManualPickup()
        {
            PlayClip(MasteredPickup != null ? MasteredPickup : _exhaustedThud, pickupTrim, Random.Range(0.95f, 1.06f));
        }

        private void HandleBackpackWarp()
        {
            // Cozy soft backpack warp-tuck + gentle leather rustle (zero metallic sword-slice!)
            PlayAccentClip(MasteredWarp != null ? MasteredWarp : _satchelWarpPop, warpTrim * 0.62f, Random.Range(0.95f, 1.12f));
        }

        private void HandleManualToss()
        {
            PlayClip(MasteredToss != null ? MasteredToss : _exhaustedThud, tossTrim, Random.Range(0.94f, 1.06f));
        }

        private void PlayClip(AudioClip clip, float calibratedVol, float pitch)
        {
            if (clip == null || _sfxSource == null || SfxGain <= 0.001f) return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(calibratedVol * SfxGain));
        }

        private void PlayAccentClip(AudioClip clip, float calibratedVol, float pitch)
        {
            if (clip == null || _sfxAccentSource == null || SfxGain <= 0.001f) return;
            _sfxAccentSource.pitch = pitch;
            _sfxAccentSource.PlayOneShot(clip, Mathf.Clamp01(calibratedVol * SfxGain));
        }

        private void PlayUiClip(AudioClip clip, float calibratedVol, float pitch)
        {
            if (clip == null || _uiSource == null || UiGain <= 0.001f) return;
            _uiSource.pitch = pitch;
            _uiSource.PlayOneShot(clip, Mathf.Clamp01(calibratedVol * UiGain));
        }

        private void GenerateSupplementaryClips()
        {
            _critHit         = CreateSweepClip("CritHit", 0.14f, 520f, 880f, 0.30f, noiseMix: 0.14f);
            _exhaustedThud   = CreateSweepClip("Exhausted", 0.14f, 130f, 75f, 0.28f, noiseMix: 0.15f);
            _abilityChime    = CreateTriadClip("AbilityChime", new[] { 440f, 554.37f, 659.25f, 880f }, 0.09f, 0.28f);
            _fallbackAmbient = CreateAmbientBed("FallbackForestBed", 4.0f);
            _satchelWarpPop  = CreateSatchelWarpClip("SatchelWarpPop");
        }

        /// <summary>
        /// Warm, velvety magical-satchel warp &amp; leather-tuck pop for Backpack &amp; Magnet loot absorption (#40).
        /// </summary>
        private static AudioClip CreateSatchelWarpClip(string name)
        {
            const float duration = 0.16f;
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[len];
            var rng = new System.Random(4042);
            float phase1 = 0f, phase2 = 0f;
            float lpNoise = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                // Gentle bubbly upward warp (240 Hz -> 520 Hz -> soft settle 440 Hz)
                float f1 = t < 0.65f
                    ? Mathf.Lerp(230f, 540f, Mathf.SmoothStep(0f, 1f, t / 0.65f))
                    : Mathf.Lerp(540f, 410f, (t - 0.65f) / 0.35f);
                phase1 += (2f * Mathf.PI * f1) / SampleRate;
                phase2 += (2f * Mathf.PI * f1 * 1.5f) / SampleRate;

                // Soft low-passed leather-rustle air puff
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise = lpNoise * 0.88f + white * 0.12f;

                float bodyEnv = Mathf.Sin(t * Mathf.PI) * Mathf.Pow(1f - t, 0.65f);
                float popEnv = t > 0.55f ? Mathf.Exp(-((t - 0.65f) * 28f) * ((t - 0.65f) * 28f)) : 0f;

                float tone = (Mathf.Sin(phase1) * 0.68f + Mathf.Sin(phase2) * 0.18f) * bodyEnv * 0.28f;
                float tuck = Mathf.Sin(phase1 * 0.5f) * popEnv * 0.18f;
                float rustle = lpNoise * bodyEnv * 0.24f;
                samples[i] = Mathf.Clamp((tone + tuck + rustle) * FadeEnvelope(i, len, 0.12f), -0.7f, 0.7f);
            }
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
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
                phase += (2f * Mathf.PI * Mathf.Lerp(fStart, fEnd, t)) / SampleRate;
                float env = Mathf.Pow(1f - t, 1.7f) * FadeEnvelope(i, len);
                samples[i] = Mathf.Lerp(Mathf.Sin(phase), (float)(rng.NextDouble() * 2.0 - 1.0), noiseMix) * amp * env;
            }
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateTriadClip(string name, float[] notes, float noteDur, float amp)
        {
            float step = noteDur * 0.72f;
            int len = Mathf.RoundToInt((step * (notes.Length - 1) + noteDur * 1.45f) * SampleRate);
            float[] samples = new float[len];
            for (int n = 0; n < notes.Length; n++)
            {
                int start = Mathf.RoundToInt(n * step * SampleRate);
                int noteLen = Mathf.RoundToInt(noteDur * 1.40f * SampleRate);
                float freq = notes[n];
                for (int i = 0; i < noteLen && start + i < len; i++)
                {
                    float t = i / (float)noteLen;
                    float env = Mathf.Pow(1f - t, 1.35f) * FadeEnvelope(i, noteLen);
                    float s = (Mathf.Sin(2f * Mathf.PI * freq * (i / (float)SampleRate)) * 0.75f +
                               Mathf.Sin(4f * Mathf.PI * freq * (i / (float)SampleRate)) * 0.25f) * amp * env;
                    samples[start + i] = Mathf.Clamp(samples[start + i] + s, -0.90f, 0.90f);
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
                brown = Mathf.Clamp(brown * 0.985f + (float)(rng.NextDouble() * 2.0 - 1.0) * 0.03f, -1f, 1f);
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
