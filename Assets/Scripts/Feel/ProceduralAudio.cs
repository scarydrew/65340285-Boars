using Incremental.Core;
using Incremental.Player;
using Incremental.Progression;
using Incremental.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Feel
{
    /// <summary>
    /// Studio-Grade Fantasy RPG Audio Engine (v0.7.0):
    /// - Uses ALL owned sound pack assets with automatic active-RMS mastering + soft-knee tanh limiting (-1.6 dBFS)
    ///   so every hit, spell, boss roar, UI tick, and orchestral track sits cohesively with ZERO clipping!
    /// - Dynamic 3-State Music Crossfader:
    ///     1) Cozy Guild Tavern in peaceful Starter Camp
    ///     2) Rotating 4-Track Heroic Orchestral Frontier Exploration
    ///     3) Epic Boss Battle Theme ("We Fight For Glory") while The Dread Sovereign or Final Split Horde rages!
    /// - Full combat, retaliation, armor-deflect, collapse, death-pack recovery, boss phase/ability,
    ///   splitting cascade, menu foley, and speed-synced soft footsteps with anti-spam voice throttling.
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
        public AudioClip forestDayMusicClip;
        public AudioClip bossBattleMusicClip;

        [Header("Context-Accurate Combat, Gathering, Boss & UI SFX")]
        public AudioClip forestAmbienceClip;
        public AudioClip fistBoarHitClip;      // 15_Impact_flesh_02
        public AudioClip clubHitClip;          // BluntImpact-Wooden2-Free-1
        public AudioClip maceHitClip;          // Blunt6
        public AudioClip boarHitClip;          // Sword_hitting the body (3)
        public AudioClip fistWoodHitClip;      // SFX_impactwoodraw07
        public AudioClip woodHitClip;          // 17_cut on wood
        public AudioClip fistRockHitClip;      // SFX_impactraw02
        public AudioClip rockHitClip;          // s_ef_ce_mine_e
        public AudioClip playerHurtClip;       // SFX_impactpunchbag05
        public AudioClip spellCastClip;        // AMP_Cast_General_04
        public AudioClip depositChestClip;     // Drs_Chest_Open_01
        public AudioClip depositSackClip;      // Coins in Sack Dropped on Soft Surface
        public AudioClip upgradeCoinBagClip;   // Coins In Sack Dropped on Wood
        public AudioClip pickupItemClip;       // Wood Item Pickup
        public AudioClip backpackWarpClip;     // AMP_Cast_General_04 (legacy ref)
        public AudioClip tossWhooshClip;       // MOVEActv_ExtraFastLight_HA_WHOOSH_06
        public AudioClip equipGearClip;        // Leather_001
        public AudioClip bagRustleClip;        // Bag_Handling5
        public AudioClip levelUpClip;          // FX5 - LevelUp 1
        public AudioClip victoryFanfareClip;   // 3_Victory
        public AudioClip coinSparkleClip;      // coin_1_c
        public AudioClip forgeAnvilClip;       // Hit_Anvil
        public AudioClip recallTeleportClip;   // 88_Teleport_02
        public AudioClip uiClickClip;          // SFX_UI_Click_Organic_Plastic_Wooden_Thin_Generic_1

        [Header("Paid Studio Sound Pack Upgrades (Universal Sound FX + Ultimate Game Music — Auto-Fallback if Absent)")]
        public AudioClip[] boarGruntClips;       // ANIMAL_Pig_Grunt_01/02/03_mono
        public AudioClip boarDeepSquealClip;     // MONSTER_Squeel_Deep_mono
        public AudioClip[] monsterRoarClips;     // MONSTER_Roar_01/02_mono
        public AudioClip monsterHurtClip;        // MONSTER_Grunt_Deep_Hurt_mono
        public AudioClip[] playerHurtVoiceClips; // GRUNT_Male_B_Hurt_Short_01/02_mono
        public AudioClip playerCollapseClip;     // GROAN_Male_Hurt_Long_Pain_mono
        public AudioClip[] fireSpellCastClips;   // MAGIC_SPELL_Flame_02/04_mono
        public AudioClip aoeExplosionClip;       // MAGIC_SPELL_Gather_Blast_mono
        public AudioClip aoeImpactClip;          // EXPLOSION_Short_Implosion_Bright_with_small_Kickback_mono
        public AudioClip bossChargeWhooshClip;   // WHOOSH_Wide_Deep_Slow_mono
        public AudioClip swordGoreHitClip;       // SWORD_Swing_Stab_Body_Gore_mono
        public AudioClip armorDeflectClip;       // SWORD_Hit_Metal_Armor_RR7_mono
        public AudioClip[] footstepClips;        // FOOTSTEP_Gravel_Walk_01_RR01/02 + Run_02_RR04
        public AudioClip treasureCoinsClip;      // TREASURE_Gold_Coins_Rattle_04_mono
        public AudioClip chestOpenStudioClip;    // ACTION_Open_Chest_01_mono
        public AudioClip orchestraLevelUpClip;   // Level Up ORCHESTRA
        public AudioClip worldWinFanfareClip;    // Fanfare WORLD WIN
        public AudioClip bossSiegeBrassClip;     // New Location BRASS
        public AudioClip worldBossBlessingClip;  // PUZZLE_Success_Brass_Fanfare_Bright_Wet_stereo

        [Header("RMS/Peak-Calibrated Per-Clip Gain Trims")]
        [Range(0.05f, 1.0f)] public float campMusicTrim    = 0.966f;
        [Range(0.05f, 1.0f)] public float forestMusicTrim  = 0.813f;
        [Range(0.05f, 1.0f)] public float gloryMusicTrim   = 1.000f;
        [Range(0.05f, 1.0f)] public float humanMusicTrim   = 0.537f;
        [Range(0.05f, 1.0f)] public float dayMusicTrim     = 0.780f;
        [Range(0.05f, 1.0f)] public float ambienceTrim     = 1.000f;
        [Range(0.05f, 1.0f)] public float boarHitTrim      = 0.850f;
        [Range(0.05f, 1.0f)] public float woodHitTrim      = 0.850f;
        [Range(0.05f, 1.0f)] public float rockHitTrim      = 0.820f;
        [Range(0.05f, 1.0f)] public float playerHurtTrim   = 0.880f;
        [Range(0.05f, 1.0f)] public float spellCastTrim    = 0.840f;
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

        // Runtime soft-limited mastered buffers
        public AudioClip MasteredAmbience { get; private set; }
        public AudioClip MasteredFistBoarHit { get; private set; }
        public AudioClip MasteredClubHit { get; private set; }
        public AudioClip MasteredMaceHit { get; private set; }
        public AudioClip MasteredBoarHit { get; private set; }
        public AudioClip MasteredFistWoodHit { get; private set; }
        public AudioClip MasteredWoodHit { get; private set; }
        public AudioClip MasteredFistRockHit { get; private set; }
        public AudioClip MasteredRockHit { get; private set; }
        public AudioClip MasteredPlayerHurt { get; private set; }
        public AudioClip MasteredSpellCast { get; private set; }
        public AudioClip MasteredChestOpen { get; private set; }
        public AudioClip MasteredBagRustle { get; private set; }
        public AudioClip MasteredDeposit { get; private set; }
        public AudioClip MasteredUpgrade { get; private set; }
        public AudioClip MasteredPickup { get; private set; }
        public AudioClip MasteredWarp { get; private set; }
        public AudioClip MasteredToss { get; private set; }
        public AudioClip MasteredEquip { get; private set; }
        public AudioClip MasteredForgeAnvil { get; private set; }
        public AudioClip MasteredRecall { get; private set; }
        public AudioClip MasteredLevelUp { get; private set; }
        public AudioClip MasteredVictory { get; private set; }
        public AudioClip MasteredCoinSparkle { get; private set; }
        public AudioClip MasteredUiClick { get; private set; }
        public AudioClip MasteredCampfire { get; private set; }

        // Mastered Studio Sound Pack arrays/clips
        private AudioClip[] _mBoarGrunts;
        private AudioClip _mBoarSqueal;
        private AudioClip[] _mMonsterRoars;
        private AudioClip _mMonsterHurt;
        private AudioClip[] _mPlayerHurtVoices;
        private AudioClip _mPlayerCollapse;
        private AudioClip[] _mFireSpells;
        private AudioClip _mAoeExplosion;
        private AudioClip _mAoeImpact;
        private AudioClip _mBossChargeWhoosh;
        private AudioClip _mSwordGore;
        private AudioClip _mArmorDeflect;
        private AudioClip[] _mFootsteps;
        private AudioClip _mTreasureCoins;
        private AudioClip _mChestOpenStudio;
        private AudioClip _mOrchestraLevelUp;
        private AudioClip _mWorldWinFanfare;
        private AudioClip _mBossSiegeBrass;
        private AudioClip _mWorldBossBlessing;

        private AudioSource _campMusicSource;
        private AudioSource _forestMusicSource;
        private AudioSource _bossMusicSource;
        private AudioSource _ambientSource;
        private AudioSource _sfxSource;
        private AudioSource _sfxAccentSource;
        private AudioSource _sfxBossSource;
        private AudioSource _uiSource;
        private AudioSource _footstepSource;

        private AudioClip _critHit;
        private AudioClip _abilityChime;
        private AudioClip _exhaustedThud;
        private AudioClip _fallbackAmbient;
        private AudioClip _satchelWarpPop;
        private AudioClip _boarSnortClip;
        private AudioClip _bossHornClip;
        private AudioClip _bossRoarClip;
        private AudioClip _bossExplosionClip;
        private AudioClip _collapseClip;
        private AudioClip _splitPopClip;
        private AudioClip _footstepClip;

        private float _campMix = 1f;
        private float _bossMix = 0f;
        private int _forestTrackIndex;
        private float _forestTrackTimer;
        private bool _inCampMenu;
        private ActiveMenu _prevMenu = ActiveMenu.Title;
        private float _lastHitSfxTime = -10f;
        private float _lastDepositSfxTime = -10f;
        private float _lastLevelUpSfxTime = -10f;
        private float _lastBoarAggroSfxTime = -10f;
        private float _lastSplitPopSfxTime = -10f;
        private float _footstepTimer;
        private ThirdPersonController _playerCtrl;
        private readonly System.Collections.Generic.List<AudioClip> _ownedRuntimeClips =
            new System.Collections.Generic.List<AudioClip>(64);

        private void OnDestroy()
        {
            for (int i = 0; i < _ownedRuntimeClips.Count; i++)
                if (_ownedRuntimeClips[i] != null) Destroy(_ownedRuntimeClips[i]);
            _ownedRuntimeClips.Clear();
        }

        private AudioClip TrackOwned(AudioClip clip)
        {
            if (clip != null) _ownedRuntimeClips.Add(clip);
            return clip;
        }

        private const int SampleRate = 44100;
        private const float CampZoneRadius = 21f;

        private void Awake()
        {
            _campMusicSource   = Create2DSource(loop: true);
            _forestMusicSource = Create2DSource(loop: true);
            _bossMusicSource   = Create2DSource(loop: true);
            _ambientSource     = Create2DSource(loop: true);
            _sfxSource         = Create2DSource(loop: false);
            _sfxAccentSource   = Create2DSource(loop: false);
            _sfxBossSource     = Create2DSource(loop: false);
            _uiSource          = Create2DSource(loop: false);
            _footstepSource    = Create2DSource(loop: false);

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

        public void BuildMasteredClips()
        {
            MasteredAmbience    = MasterTracked(forestAmbienceClip, targetRawRmsDb: -21.0f, ceilingDb: -3.0f);
            MasteredFistBoarHit = MasterTracked(fistBoarHitClip,    targetRawRmsDb: -15.5f, ceilingDb: -1.6f);
            MasteredClubHit     = MasterTracked(clubHitClip,        targetRawRmsDb: -15.5f, ceilingDb: -1.6f);
            MasteredMaceHit     = MasterTracked(maceHitClip,        targetRawRmsDb: -15.5f, ceilingDb: -1.6f);
            MasteredBoarHit     = MasterTracked(boarHitClip,        targetRawRmsDb: -15.5f, ceilingDb: -1.6f);
            MasteredFistWoodHit = MasterTracked(fistWoodHitClip,    targetRawRmsDb: -16.0f, ceilingDb: -1.6f);
            MasteredWoodHit     = MasterTracked(woodHitClip,        targetRawRmsDb: -16.0f, ceilingDb: -1.6f);
            MasteredFistRockHit = MasterTracked(fistRockHitClip,    targetRawRmsDb: -16.0f, ceilingDb: -1.6f);
            MasteredRockHit     = MasterTracked(rockHitClip,        targetRawRmsDb: -16.0f, ceilingDb: -1.6f);
            MasteredPlayerHurt  = MasterTracked(playerHurtClip != null ? playerHurtClip : fistBoarHitClip, targetRawRmsDb: -14.8f, ceilingDb: -1.6f);
            MasteredSpellCast   = MasterTracked(spellCastClip != null ? spellCastClip : backpackWarpClip, targetRawRmsDb: -15.2f, ceilingDb: -1.8f);
            MasteredChestOpen   = MasterTracked(depositChestClip,   targetRawRmsDb: -17.0f, ceilingDb: -2.2f);
            MasteredBagRustle   = MasterTracked(bagRustleClip,      targetRawRmsDb: -18.5f, ceilingDb: -2.8f);
            MasteredDeposit     = MasterTracked(depositSackClip != null ? depositSackClip : depositChestClip, targetRawRmsDb: -16.5f, ceilingDb: -2.0f);
            MasteredUpgrade     = MasterTracked(upgradeCoinBagClip != null ? upgradeCoinBagClip : depositSackClip, targetRawRmsDb: -16.0f, ceilingDb: -2.0f);
            MasteredPickup      = MasterTracked(pickupItemClip,     targetRawRmsDb: -17.0f, ceilingDb: -2.2f);
            MasteredWarp        = _satchelWarpPop != null ? _satchelWarpPop : MasteredBagRustle;
            MasteredToss        = MasterTracked(tossWhooshClip,     targetRawRmsDb: -17.5f, ceilingDb: -2.2f);
            MasteredEquip       = MasterTracked(equipGearClip != null ? equipGearClip : bagRustleClip, targetRawRmsDb: -16.5f, ceilingDb: -2.0f);
            MasteredForgeAnvil  = MasterTracked(forgeAnvilClip,     targetRawRmsDb: -15.5f, ceilingDb: -1.6f);
            MasteredRecall      = MasterTracked(recallTeleportClip, targetRawRmsDb: -15.5f, ceilingDb: -1.6f);
            MasteredLevelUp     = MasterTracked(levelUpClip,        targetRawRmsDb: -13.5f, ceilingDb: -1.5f);
            MasteredVictory     = MasterTracked(victoryFanfareClip, targetRawRmsDb: -16.5f, ceilingDb: -2.2f);
            MasteredCoinSparkle = MasterTracked(coinSparkleClip,    targetRawRmsDb: -20.5f, ceilingDb: -4.0f);
            MasteredUiClick     = MasterTracked(uiClickClip,        targetRawRmsDb: -19.5f, ceilingDb: -4.0f);

            // Studio Sound Pack Auto-Mastering (gracefully null if Assets/PaidAssets absent)
            _mBoarGrunts        = AutoMasterArray(boarGruntClips, -17.0f, -2.0f);
            _mBoarSqueal        = MasterTracked(boarDeepSquealClip, -17.0f, -2.0f);
            _mMonsterRoars      = AutoMasterArray(monsterRoarClips, -14.0f, -1.6f);
            _mMonsterHurt       = MasterTracked(monsterHurtClip, -16.0f, -2.0f);
            _mPlayerHurtVoices  = AutoMasterArray(playerHurtVoiceClips, -15.5f, -1.8f);
            _mPlayerCollapse    = MasterTracked(playerCollapseClip, -14.5f, -1.6f);
            _mFireSpells        = AutoMasterArray(fireSpellCastClips, -15.0f, -1.8f);
            _mAoeExplosion      = MasterTracked(aoeExplosionClip, -13.8f, -1.5f);
            _mAoeImpact         = MasterTracked(aoeImpactClip, -14.5f, -1.6f);
            _mBossChargeWhoosh  = MasterTracked(bossChargeWhooshClip, -15.0f, -1.8f);
            _mSwordGore         = MasterTracked(swordGoreHitClip, -15.5f, -1.6f);
            _mArmorDeflect      = MasterTracked(armorDeflectClip, -17.5f, -2.2f);
            _mFootsteps         = AutoMasterArray(footstepClips, -24.5f, -6.0f);
            _mTreasureCoins     = MasterTracked(treasureCoinsClip, -16.5f, -2.2f);
            _mChestOpenStudio   = MasterTracked(chestOpenStudioClip, -16.5f, -2.2f);
            _mOrchestraLevelUp  = MasterTracked(orchestraLevelUpClip, -14.0f, -1.6f);
            _mWorldWinFanfare   = MasterTracked(worldWinFanfareClip, -13.5f, -1.5f);
            _mBossSiegeBrass    = MasterTracked(bossSiegeBrassClip, -14.0f, -1.6f);
            _mWorldBossBlessing = MasterTracked(worldBossBlessingClip, -14.0f, -1.6f);
        }

        private AudioClip MasterTracked(AudioClip src, float targetRawRmsDb, float ceilingDb)
        {
            return TrackIfNew(src, AutoMasterToTarget(src, targetRawRmsDb, ceilingDb));
        }

        private AudioClip[] AutoMasterArray(AudioClip[] src, float rmsDb, float ceilDb)
        {
            if (src == null || src.Length == 0) return null;
            var list = new System.Collections.Generic.List<AudioClip>(src.Length);
            for (int i = 0; i < src.Length; i++)
            {
                if (src[i] == null) continue;
                var m = MasterTracked(src[i], rmsDb, ceilDb);
                if (m != null) list.Add(m);
            }
            return list.Count > 0 ? list.ToArray() : null;
        }

        private static AudioClip PickRandom(AudioClip[] arr, AudioClip fallback)
        {
            if (arr != null && arr.Length > 0)
                return arr[Random.Range(0, arr.Length)];
            return fallback;
        }

        public static AudioClip AutoMasterToTarget(AudioClip src, float targetRawRmsDb, float ceilingDb)
        {
            if (src == null) return null;
            if (src.loadState != AudioDataLoadState.Loaded) src.LoadAudioData();
            int totalSamples = src.samples * System.Math.Max(1, src.channels);
            if (totalSamples <= 0) return src;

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

        private AudioClip TrackIfNew(AudioClip orig, AudioClip result)
        {
            if (result != null && result != orig) _ownedRuntimeClips.Add(result);
            return result;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            AudioListener.pause = !hasFocus && GameSettings.MuteWhenUnfocused;
        }

        private void OnEnable()
        {
            GameEvents.OnTargetHit += HandleTargetHit;
            GameEvents.OnPlayerDamaged += HandlePlayerDamaged;
            GameEvents.OnPlayerCollapsed += HandlePlayerCollapsed;
            GameEvents.OnDeathLootRecovered += HandleDeathLootRecovered;
            GameEvents.OnBoarAggroAttack += HandleBoarAggroAttack;
            GameEvents.OnBossSiegeTriggered += HandleBossSiegeTriggered;
            GameEvents.OnBossPhaseChanged += HandleBossPhaseChanged;
            GameEvents.OnBossAbilityTriggered += HandleBossAbilityTriggered;
            GameEvents.OnWorldBossDefeated += HandleWorldBossDefeated;
            GameEvents.OnVictoryAchieved += HandleVictoryAchieved;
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
            GameEvents.OnPlayerDamaged -= HandlePlayerDamaged;
            GameEvents.OnPlayerCollapsed -= HandlePlayerCollapsed;
            GameEvents.OnDeathLootRecovered -= HandleDeathLootRecovered;
            GameEvents.OnBoarAggroAttack -= HandleBoarAggroAttack;
            GameEvents.OnBossSiegeTriggered -= HandleBossSiegeTriggered;
            GameEvents.OnBossPhaseChanged -= HandleBossPhaseChanged;
            GameEvents.OnBossAbilityTriggered -= HandleBossAbilityTriggered;
            GameEvents.OnWorldBossDefeated -= HandleWorldBossDefeated;
            GameEvents.OnVictoryAchieved -= HandleVictoryAchieved;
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
            _playerCtrl = FindAnyObjectByType<ThirdPersonController>();

            if (campTavernMusicClip != null)
            {
                _campMusicSource.clip = campTavernMusicClip;
                _campMusicSource.Play();
            }

            StartForestTrack(0);

            AudioClip bossTrack = bossBattleMusicClip != null ? bossBattleMusicClip : forestGloryMusicClip;
            if (bossTrack != null)
            {
                _bossMusicSource.clip = bossTrack;
                _bossMusicSource.volume = 0f;
            }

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
                    MasteredCampfire = MasterTracked(fireSrc.clip, targetRawRmsDb: -24.0f, ceilingDb: -2.0f);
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
            Vector3 p = Vector3.zero;
            if (WorldSpawner.PlayerTransform != null)
            {
                p = WorldSpawner.PlayerTransform.position;
                if (!inCamp)
                    inCamp = (p.x * p.x + p.z * p.z) <= (CampZoneRadius * CampZoneRadius);
            }

            bool bossEncounterActive = WorldSpawner.Instance != null &&
                ((WorldSpawner.Instance.ActiveFinalBoss != null && WorldSpawner.Instance.ActiveFinalBoss.IsAlive) ||
                 WorldSpawner.Instance.IsSplitHordeActive) &&
                (p.x * p.x + p.z * p.z) <= 55f * 55f &&
                _prevMenu != ActiveMenu.Title;

            float targetCampMix = inCamp ? 1f : 0f;
            float targetBossMix = bossEncounterActive ? 1f : 0f;
            float dt = Time.unscaledDeltaTime;

            bool mixDirty = false;
            if (!Mathf.Approximately(_campMix, targetCampMix))
            {
                _campMix = Mathf.MoveTowards(_campMix, targetCampMix, dt * 0.55f);
                mixDirty = true;
            }
            if (!Mathf.Approximately(_bossMix, targetBossMix))
            {
                _bossMix = Mathf.MoveTowards(_bossMix, targetBossMix, dt * 0.65f);
                mixDirty = true;
            }
            if (mixDirty)
                ApplyCurrentMusicMix();

            if (_bossMix < 0.05f && _campMix < 0.05f && _forestMusicSource != null && _forestMusicSource.isPlaying)
            {
                _forestTrackTimer += dt;
                if (_forestTrackTimer >= 180f)
                {
                    _forestTrackTimer = 0f;
                    StartForestTrack((_forestTrackIndex + 1) % 4);
                }
            }

            UpdateFootsteps(Time.deltaTime);
        }

        private void UpdateFootsteps(float dt)
        {
            if (_playerCtrl == null) _playerCtrl = FindAnyObjectByType<ThirdPersonController>();
            if (_playerCtrl == null || !_playerCtrl.IsMovingOnGround || _playerCtrl.IsInputBlocked || SfxGain <= 0.01f)
            {
                _footstepTimer = 0.08f;
                return;
            }

            float spd = Mathf.Clamp(_playerCtrl.CurrentPlanarSpeed, 4f, 18f);
            float interval = Mathf.Clamp(2.35f / spd, 0.20f, 0.44f);
            _footstepTimer -= dt;
            if (_footstepTimer <= 0f)
            {
                _footstepTimer = interval;
                AudioClip stepClip = PickRandom(_mFootsteps, _footstepClip);
                if (_footstepSource != null && stepClip != null)
                {
                    _footstepSource.pitch = Random.Range(0.88f, 1.14f);
                    _footstepSource.PlayOneShot(stepClip, Mathf.Clamp01((_mFootsteps != null ? 0.34f : 0.24f) * SfxGain));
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
            StartForestTrack((_forestTrackIndex + 1) % 4);
            ApplyCurrentMusicMix();
        }

        private void StartForestTrack(int index)
        {
            _forestTrackIndex = index;
            AudioClip chosen = index switch
            {
                1 => forestDayMusicClip != null ? forestDayMusicClip : forestHeroMusicClip,
                2 => forestGloryMusicClip != null ? forestGloryMusicClip : forestHeroMusicClip,
                3 => forestHumanMusicClip != null ? forestHumanMusicClip : forestHeroMusicClip,
                _ => forestHeroMusicClip != null ? forestHeroMusicClip : forestGloryMusicClip
            };

            if (chosen != null && _forestMusicSource != null && _forestMusicSource.clip != chosen)
            {
                _forestMusicSource.clip = chosen;
                if (_campMix < 0.999f && _bossMix < 0.999f)
                    _forestMusicSource.Play();
            }
        }

        private float GetCurrentForestTrim() => _forestTrackIndex switch
        {
            1 => dayMusicTrim,
            2 => gloryMusicTrim,
            3 => humanMusicTrim,
            _ => forestMusicTrim
        };

        private static void SetMusicSourceVolumeAndActive(AudioSource src, float volume)
        {
            if (src == null || src.clip == null) return;
            if (volume <= 0.0005f)
            {
                src.volume = 0f;
                if (src.isPlaying) src.Pause();
            }
            else
            {
                src.volume = volume;
                if (!src.isPlaying)
                {
                    if (src.time > 0f) src.UnPause();
                    else src.Play();
                }
            }
        }

        private void ApplyCurrentMusicMix()
        {
            float campWeight = Mathf.Sin(_campMix * Mathf.PI * 0.5f);
            float forestWeight = Mathf.Cos(_campMix * Mathf.PI * 0.5f);
            float bossWeight = Mathf.Sin(_bossMix * Mathf.PI * 0.5f);
            float nonBossWeight = Mathf.Cos(_bossMix * Mathf.PI * 0.5f);
            float uiDuck = _inCampMenu ? 0.82f : 1.0f;

            SetMusicSourceVolumeAndActive(_campMusicSource,   MusicGain * campMusicTrim * campWeight * nonBossWeight * uiDuck);
            SetMusicSourceVolumeAndActive(_forestMusicSource, MusicGain * GetCurrentForestTrim() * forestWeight * nonBossWeight * uiDuck);
            SetMusicSourceVolumeAndActive(_bossMusicSource,   MusicGain * gloryMusicTrim * bossWeight * uiDuck);
        }

        private void HandleMenuStateChanged(ActiveMenu menu)
        {
            // Subtle menu foley when opening Inventory or World Map!
            if (menu != _prevMenu)
            {
                if (menu == ActiveMenu.Inventory && MasteredBagRustle != null)
                    PlayUiClip(MasteredBagRustle, 0.55f, Random.Range(0.96f, 1.05f));
                else if ((menu == ActiveMenu.Tent || menu == ActiveMenu.ArmorForge || menu == ActiveMenu.WeaponSmithy) && MasteredChestOpen != null)
                    PlayUiClip(MasteredChestOpen, 0.42f, 1.08f);
            }
            _prevMenu = menu;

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
            if (data.Kind == TargetKind.Boar && data.IsKill && _mBoarGrunts != null && Random.value < 0.35f)
                PlayAccentClip(PickRandom(_mBoarGrunts, _mBoarSqueal), 0.38f, Random.Range(0.88f, 1.14f));
            if (data.IsKill && data.IsGolden)
                PlayAccentClip(_mTreasureCoins != null ? _mTreasureCoins : MasteredCoinSparkle, 0.58f, Random.Range(0.98f, 1.10f));
        }

        private void HandlePlayerDamaged(double finalDamage, double rawDamage, float mitigatedFraction, Vector3 hitDir, string sourceName)
        {
            PlayClip(MasteredPlayerHurt != null ? MasteredPlayerHurt : _exhaustedThud, playerHurtTrim, Random.Range(0.90f, 1.06f));
            AudioClip hurtVoice = PickRandom(_mPlayerHurtVoices, null);
            if (hurtVoice != null)
                PlayAccentClip(hurtVoice, 0.62f, Random.Range(0.94f, 1.06f));
            // Authentic metallic armor deflection ping when Defense mitigates >= 30% of the blow!
            if (mitigatedFraction >= 0.30f)
            {
                AudioClip deflect = _mArmorDeflect != null ? _mArmorDeflect : MasteredForgeAnvil;
                if (deflect != null)
                    PlayAccentClip(deflect, _mArmorDeflect != null ? 0.52f : 0.28f, Random.Range(0.95f, 1.12f));
            }
        }

        private void HandlePlayerCollapsed(Vector3 deathPos, int droppedItems)
        {
            PlayBossClip(_mPlayerCollapse != null ? _mPlayerCollapse : _collapseClip, 0.92f, 1.0f);
            if (_mPlayerCollapse != null && _collapseClip != null)
                PlayClip(_collapseClip, 0.50f, 0.95f);
        }

        private void HandleDeathLootRecovered(int itemCount)
        {
            AudioClip chest = _mChestOpenStudio != null ? _mChestOpenStudio : MasteredChestOpen;
            if (chest != null) PlayClip(chest, 0.80f, 1.02f);
            if (_mTreasureCoins != null) PlayAccentClip(_mTreasureCoins, 0.72f, 1.0f);
            else if (MasteredBagRustle != null) PlayAccentClip(MasteredBagRustle, 0.65f, 1.0f);
            PlayUiClip(_abilityChime, 0.55f, 1.15f);
        }

        private void HandleBoarAggroAttack(Vector3 pos, bool isBoss)
        {
            if (!isBoss && Time.unscaledTime - _lastBoarAggroSfxTime < 0.26f) return;
            _lastBoarAggroSfxTime = Time.unscaledTime;

            AudioClip vocal = isBoss
                ? PickRandom(_mMonsterRoars, _boarSnortClip)
                : PickRandom(_mBoarGrunts, _boarSnortClip);
            PlayAccentClip(vocal, isBoss ? 0.82f : 0.52f, isBoss ? Random.Range(0.86f, 1.02f) : Random.Range(0.92f, 1.14f));
            if (MasteredToss != null)
                PlayClip(MasteredToss, isBoss ? 0.70f : 0.36f, isBoss ? 0.72f : Random.Range(0.92f, 1.08f));
        }

        private void HandleBossSiegeTriggered(string bossName)
        {
            PlayBossClip(_mBossSiegeBrass != null ? _mBossSiegeBrass : _bossHornClip, 0.95f, 1.0f);
        }

        private void HandleBossPhaseChanged(int phase, string phaseTitle)
        {
            if (phase >= 2)
                PlayBossClip(PickRandom(_mMonsterRoars, _bossRoarClip), 0.96f, phase == 2 ? 0.95f : 0.78f);
        }

        private void HandleBossAbilityTriggered(string abilityKind, Vector3 pos)
        {
            switch (abilityKind)
            {
                case "charge_warn":
                    PlayBossClip(PickRandom(_mMonsterRoars, _boarSnortClip), 0.82f, 0.82f);
                    break;
                case "charge_dash":
                    PlayBossClip(_mBossChargeWhoosh != null ? _mBossChargeWhoosh : (MasteredToss != null ? MasteredToss : _boarSnortClip), 0.92f, 0.86f);
                    break;
                case "fireball":
                    PlayBossClip(PickRandom(_mFireSpells, MasteredSpellCast != null ? MasteredSpellCast : _abilityChime), spellCastTrim, Random.Range(0.94f, 1.08f));
                    break;
                case "aoe_warn":
                    PlayBossClip(PickRandom(_mFireSpells, MasteredSpellCast != null ? MasteredSpellCast : _abilityChime), spellCastTrim * 0.78f, 0.78f);
                    break;
                case "aoe_blast":
                    PlayBossClip(_mAoeExplosion != null ? _mAoeExplosion : _bossExplosionClip, 0.92f, Random.Range(0.92f, 1.06f));
                    if (_mAoeImpact != null) PlayAccentClip(_mAoeImpact, 0.62f, Random.Range(0.92f, 1.05f));
                    break;
                case "split_burst":
                    PlayBossClip(_mAoeExplosion != null ? _mAoeExplosion : _bossExplosionClip, 0.96f, 0.84f);
                    PlayAccentClip(_mWorldBossBlessing != null ? _mWorldBossBlessing : (MasteredLevelUp != null ? MasteredLevelUp : _abilityChime), 0.78f, 1.0f);
                    break;
                case "split_pop":
                    if (Time.unscaledTime - _lastSplitPopSfxTime >= 0.06f)
                    {
                        _lastSplitPopSfxTime = Time.unscaledTime;
                        PlayAccentClip(_splitPopClip, 0.56f, Random.Range(0.92f, 1.24f));
                    }
                    break;
            }
        }

        private void HandleWorldBossDefeated(string bossId, string bossName, string rewardSummary)
        {
            PlayBossClip(_mWorldBossBlessing != null ? _mWorldBossBlessing : (MasteredLevelUp != null ? MasteredLevelUp : _abilityChime), 0.95f, 1.0f);
        }

        private void HandleVictoryAchieved()
        {
            if (_mWorldWinFanfare != null)
                PlayBossClip(_mWorldWinFanfare, 0.98f, 1.0f);
            else
            {
                PlayBossClip(MasteredLevelUp != null ? MasteredLevelUp : _abilityChime, 0.98f, 1.0f);
                if (MasteredVictory != null)
                    PlayAccentClip(MasteredVictory, 0.45f, 1.0f);
            }
        }

        private void HandleLevelUp(int _)
        {
            if (Time.unscaledTime - _lastLevelUpSfxTime < 0.45f) return;
            _lastLevelUpSfxTime = Time.unscaledTime;
            AudioClip lvl = _mOrchestraLevelUp != null ? _mOrchestraLevelUp : (MasteredLevelUp != null ? MasteredLevelUp : _abilityChime);
            PlayAccentClip(lvl, levelUpTrim, 1.0f);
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

        private void PlayBossClip(AudioClip clip, float calibratedVol, float pitch)
        {
            if (clip == null || _sfxBossSource == null || SfxGain <= 0.001f) return;
            _sfxBossSource.pitch = pitch;
            _sfxBossSource.PlayOneShot(clip, Mathf.Clamp01(calibratedVol * SfxGain));
        }

        private void PlayUiClip(AudioClip clip, float calibratedVol, float pitch)
        {
            if (clip == null || _uiSource == null || UiGain <= 0.001f) return;
            _uiSource.pitch = pitch;
            _uiSource.PlayOneShot(clip, Mathf.Clamp01(calibratedVol * UiGain));
        }

        private void GenerateSupplementaryClips()
        {
            _critHit           = TrackOwned(CreateSweepClip("CritHit", 0.14f, 520f, 880f, 0.30f, noiseMix: 0.14f));
            _exhaustedThud     = TrackOwned(CreateSweepClip("Exhausted", 0.14f, 130f, 75f, 0.28f, noiseMix: 0.15f));
            _abilityChime      = TrackOwned(CreateTriadClip("AbilityChime", new[] { 440f, 554.37f, 659.25f, 880f }, 0.09f, 0.28f));
            _fallbackAmbient   = TrackOwned(CreateAmbientBed("FallbackForestBed", 4.0f));
            _satchelWarpPop    = TrackOwned(CreateSatchelWarpClip("SatchelWarpPop"));
            _boarSnortClip     = TrackOwned(CreateBoarSnortClip("BoarSnort"));
            _bossHornClip      = TrackOwned(CreateBossHornClip("BossSiegeHorn"));
            _bossRoarClip      = TrackOwned(CreateBossRoarClip("BossPhaseRoar"));
            _bossExplosionClip = TrackOwned(CreateExplosionClip("BossAoeBlast"));
            _collapseClip      = TrackOwned(CreateCollapseClip("PlayerCollapse"));
            _splitPopClip      = TrackOwned(CreateSweepClip("SplitPop", 0.13f, 260f, 680f, 0.32f, noiseMix: 0.12f));
            _footstepClip      = TrackOwned(CreateFootstepClip("SoftFootstep"));
        }

        private static AudioClip CreateBoarSnortClip(string name)
        {
            const float dur = 0.22f;
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] samples = new float[len];
            var rng = new System.Random(8111);
            float phase = 0f, lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float freq = Mathf.Lerp(118f, 78f, t) + 18f * Mathf.Sin(t * 42f);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.80f + white * 0.20f;
                float env = Mathf.Sin(t * Mathf.PI) * Mathf.Pow(1f - t, 0.4f);
                float rasp = Mathf.Sin(phase) + 0.45f * Mathf.Sin(phase * 2.0f) + 0.35f * lp;
                samples[i] = Mathf.Clamp(rasp * 0.28f * env * FadeEnvelope(i, len), -0.75f, 0.75f);
            }
            var c = AudioClip.Create(name, len, 1, SampleRate, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip CreateBossHornClip(string name)
        {
            const float dur = 1.65f;
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] samples = new float[len];
            float p1 = 0f, p2 = 0f, p3 = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float f = Mathf.Lerp(73.4f, 65.4f, t * 0.35f);
                p1 += (2f * Mathf.PI * f) / SampleRate;
                p2 += (2f * Mathf.PI * f * 1.5f) / SampleRate;
                p3 += (2f * Mathf.PI * f * 2.0f) / SampleRate;
                float env = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t / 0.14f)) * Mathf.Pow(1f - t, 0.85f);
                float brass = Mathf.Sin(p1) * 0.55f + Mathf.Sin(p2) * 0.32f + Mathf.Sin(p3) * 0.22f + Mathf.Sin(p1 * 3f) * 0.12f;
                samples[i] = Mathf.Clamp((float)System.Math.Tanh(brass * 1.35f) * 0.46f * env * FadeEnvelope(i, len), -0.82f, 0.82f);
            }
            var c = AudioClip.Create(name, len, 1, SampleRate, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip CreateBossRoarClip(string name)
        {
            const float dur = 1.15f;
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] samples = new float[len];
            var rng = new System.Random(9001);
            float phase = 0f, lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float f = Mathf.Lerp(110f, 48f, t) + 12f * Mathf.Sin(t * 36f);
                phase += (2f * Mathf.PI * f) / SampleRate;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.84f + w * 0.16f;
                float env = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t / 0.08f)) * Mathf.Pow(1f - t, 0.75f);
                float sig = (Mathf.Sin(phase) * 0.55f + Mathf.Sin(phase * 1.5f) * 0.30f + lp * 0.75f);
                samples[i] = Mathf.Clamp((float)System.Math.Tanh(sig * 1.4f) * 0.48f * env * FadeEnvelope(i, len), -0.85f, 0.85f);
            }
            var c = AudioClip.Create(name, len, 1, SampleRate, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip CreateExplosionClip(string name)
        {
            const float dur = 0.68f;
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] samples = new float[len];
            var rng = new System.Random(5512);
            float phase = 0f, lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float f = Mathf.Lerp(95f, 34f, Mathf.Sqrt(t));
                phase += (2f * Mathf.PI * f) / SampleRate;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.86f + w * 0.14f;
                float env = Mathf.Pow(1f - t, 1.45f);
                float sig = Mathf.Sin(phase) * 0.65f + lp * 0.85f;
                samples[i] = Mathf.Clamp((float)System.Math.Tanh(sig * 1.5f) * 0.52f * env * FadeEnvelope(i, len), -0.85f, 0.85f);
            }
            var c = AudioClip.Create(name, len, 1, SampleRate, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip CreateCollapseClip(string name)
        {
            const float dur = 0.85f;
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] samples = new float[len];
            var rng = new System.Random(3031);
            float phase = 0f, lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float f = Mathf.Lerp(150f, 44f, t);
                phase += (2f * Mathf.PI * f) / SampleRate;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.90f + w * 0.10f;
                float env = Mathf.Pow(1f - t, 1.15f);
                samples[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.62f + lp * 0.45f) * 0.44f * env * FadeEnvelope(i, len), -0.80f, 0.80f);
            }
            var c = AudioClip.Create(name, len, 1, SampleRate, false);
            c.SetData(samples, 0);
            return c;
        }

        private static AudioClip CreateFootstepClip(string name)
        {
            const float dur = 0.085f;
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] samples = new float[len];
            var rng = new System.Random(1414);
            float lp = 0f, phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                phase += (2f * Mathf.PI * Mathf.Lerp(115f, 62f, t)) / SampleRate;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.84f + w * 0.16f;
                float env = Mathf.Pow(1f - t, 2.2f);
                samples[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.40f + lp * 0.65f) * 0.34f * env * FadeEnvelope(i, len), -0.60f, 0.60f);
            }
            var c = AudioClip.Create(name, len, 1, SampleRate, false);
            c.SetData(samples, 0);
            return c;
        }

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
                float f1 = t < 0.65f
                    ? Mathf.Lerp(230f, 540f, Mathf.SmoothStep(0f, 1f, t / 0.65f))
                    : Mathf.Lerp(540f, 410f, (t - 0.65f) / 0.35f);
                phase1 += (2f * Mathf.PI * f1) / SampleRate;
                phase2 += (2f * Mathf.PI * f1 * 1.5f) / SampleRate;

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
