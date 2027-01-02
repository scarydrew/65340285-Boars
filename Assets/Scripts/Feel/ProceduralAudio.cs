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
        public static float MusicGain { get; set; } = 0.28f * 0.30f;
        public static float AmbientGain { get; set; } = 0.45f * 0.30f;
        public static float SfxGain { get; set; } = 0.85f * 0.30f;
        public static float UiGain { get; set; } = 0.80f * 0.30f;

        [Header("Dynamic Fantasy Music Tracks")]
        public AudioClip campTavernMusicClip;
        public AudioClip forestHeroMusicClip;
        public AudioClip forestGloryMusicClip;
        public AudioClip forestHumanMusicClip;
        public AudioClip forestDayMusicClip;
        public AudioClip[] outOfCampPlaylist;     // Medieval Market LOOP -> Forest Day Theme -> Village (back-to-back loop!)
        public AudioClip bossTier12MusicClip;     // Boss 1 & 2 engaged: Epic Combat LOOP
        public AudioClip bossTier3MusicClip;      // Boss 3 engaged: Boss Battle 1 Loop
        public AudioClip bossTier4MusicClip;      // Boss 4 engaged: Boss LOOP
        public AudioClip bossTier5MusicClip;      // Boss 5 engaged: Barren Boss LOOP
        public AudioClip bossBattleMusicClip;     // Final Boar Boss (overrides in-town music!): Boss LOOP
        public AudioClip bossGrieferMusicClip;    // Jerry Jankins Final Boss (overrides in-town music!): Boss Battle 2 Loop

        [Header("Context-Accurate Combat, Gathering, Boss & UI SFX")]
        public AudioClip forestAmbienceClip;
        public AudioClip fistBoarHitClip;      // 15_Impact_flesh_02
        public AudioClip clubHitClip;          // BluntImpact-Wooden2-Free-1
        public AudioClip maceHitClip;          // Blunt6
        public AudioClip boarHitClip;          // Sword_hitting the body (3)
        public AudioClip fistWoodHitClip;      // SFX_impactwoodraw07
        public AudioClip woodHitClip;          // AXE_Chop_Wood_01_RR3_mono
        public AudioClip treeDestroyClip;      // DEMOLISH_Wood_02_mono (ONLY this when tree destroyed!)
        public AudioClip fistRockHitClip;      // PICKAXE_Impact_Ore_01_RR2_mono
        public AudioClip rockHitClip;          // PICKAXE_Impact_Ore_01_RR2_mono
        public AudioClip rockDestroyClip;      // DEMOLISH_Stone_04_mono (ONLY this when rock destroyed!)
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
        public AudioClip chestDepositStudioClip; // ACTION_Open_Chest_03_mono (with anti-spam delay before bulk deposit!)
        public AudioClip deathChoirClip;         // Death CHOIR (on player death!)
        public AudioClip levelUpHarpClip;        // MUSIC_EFFECT_Solo_Harp_Positive_01_stereo
        public AudioClip hearthstoneClimbClip;   // MAGIC_SPELL_Bending_Synth_Climb_mono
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
        public AudioClip MasteredTreeDestroy { get; private set; }
        public AudioClip MasteredFistRockHit { get; private set; }
        public AudioClip MasteredRockHit { get; private set; }
        public AudioClip MasteredRockDestroy { get; private set; }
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
        private AudioClip _mChestDepositStudio;
        private AudioClip _mDeathChoir;
        private AudioClip _mLevelUpHarp;
        private AudioClip _mHearthstoneClimb;
        private AudioClip _mOrchestraLevelUp;
        private AudioClip _mWorldWinFanfare;
        private AudioClip _mBossSiegeBrass;
        private AudioClip _mWorldBossBlessing;

        private AudioSource _campMusicSource;
        private AudioSource _forestMusicSource;
        private AudioSource _bossMusicSource;
        private AudioSource _ambientSource;
        private AudioSource _fanfareSource;
        private AudioSource _footstepSource;
        private AudioSource _recallSource;
        private bool _recallSoundPlaying;
        private AudioClip _activeBossClip;

        // Dedicated voice pools: each voice owns its AudioSource so setting .pitch NEVER warps
        // already-playing sounds, and voice-stealing prevents cleave hit queuing!
        private AudioSource[] _hitVoices;
        private int _hitVoiceCursor;
        private AudioSource[] _sfxVoices;
        private int _sfxVoiceCursor;
        private AudioSource[] _bossVoices;
        private int _bossVoiceCursor;
        private AudioSource[] _uiVoices;
        private int _uiVoiceCursor;

        private const int HitVoiceCount  = 4;
        private const int SfxVoiceCount  = 6;
        private const int BossVoiceCount = 4;
        private const int UiVoiceCount   = 3;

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
        private bool _inCampMenu;
        private ActiveMenu _prevMenu = ActiveMenu.Title;
        private float _lastHitSfxTime = -10f;
        private float _lastBoarHitSfxTime = -10f;
        private float _lastTreeHitSfxTime = -10f;
        private float _lastRockHitSfxTime = -10f;
        private float _lastTreeBreakSfxTime = -10f;
        private float _lastRockBreakSfxTime = -10f;
        private float _lastBoarKillVoiceTime = -10f;
        private float _lastDepositSfxTime = -10f;
        private float _lastBoarLoadedSfxTime = -10f;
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
            _forestMusicSource = Create2DSource(loop: false); // Back-to-back out-of-camp playlist!
            _bossMusicSource   = Create2DSource(loop: true);
            _ambientSource     = Create2DSource(loop: true);
            _fanfareSource     = Create2DSource(loop: false);
            _footstepSource    = Create2DSource(loop: false);
            _recallSource      = Create2DSource(loop: false);

            _hitVoices  = CreateVoicePool(HitVoiceCount);
            _sfxVoices  = CreateVoicePool(SfxVoiceCount);
            _bossVoices = CreateVoicePool(BossVoiceCount);
            _uiVoices   = CreateVoicePool(UiVoiceCount);

            GenerateSupplementaryClips();
            BuildMasteredClips();
        }

        private AudioSource[] CreateVoicePool(int count)
        {
            var pool = new AudioSource[count];
            for (int i = 0; i < count; i++)
                pool[i] = Create2DSource(loop: false);
            return pool;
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
            MasteredAmbience    = MasterTracked(forestAmbienceClip, targetRawRmsDb: -21.0f, ceilingDb: -3.0f, trimSilence: false);
            MasteredFistBoarHit = MasterTracked(fistBoarHitClip,    targetRawRmsDb: -15.5f, ceilingDb: -1.6f, maxDurationSec: 0.48f);
            MasteredClubHit     = MasterTracked(clubHitClip,        targetRawRmsDb: -15.5f, ceilingDb: -1.6f, maxDurationSec: 0.45f);
            MasteredMaceHit     = MasterTracked(maceHitClip,        targetRawRmsDb: -15.5f, ceilingDb: -1.6f, maxDurationSec: 0.42f);
            MasteredBoarHit     = MasterTracked(boarHitClip,        targetRawRmsDb: -15.5f, ceilingDb: -1.6f, maxDurationSec: 0.48f);
            MasteredFistWoodHit = MasterTracked(fistWoodHitClip,    targetRawRmsDb: -16.0f, ceilingDb: -1.6f, maxDurationSec: 0.36f);
            // Crisp single-hit wood chop & rock mine (plus dedicated tree/rock destroy clips!)
            MasteredWoodHit     = MasterTracked(woodHitClip,        targetRawRmsDb: -16.0f, ceilingDb: -1.6f, maxDurationSec: 0.55f, fadeOutSec: 0.06f);
            MasteredTreeDestroy = MasterTracked(treeDestroyClip,    targetRawRmsDb: -15.0f, ceilingDb: -1.6f, maxDurationSec: 1.05f, fadeOutSec: 0.12f);
            MasteredFistRockHit = MasterTracked(fistRockHitClip,    targetRawRmsDb: -16.0f, ceilingDb: -1.6f, maxDurationSec: 0.50f, fadeOutSec: 0.06f);
            MasteredRockHit     = MasterTracked(rockHitClip,        targetRawRmsDb: -16.0f, ceilingDb: -1.6f, maxDurationSec: 0.52f, fadeOutSec: 0.06f);
            MasteredRockDestroy = MasterTracked(rockDestroyClip,    targetRawRmsDb: -15.0f, ceilingDb: -1.6f, maxDurationSec: 1.05f, fadeOutSec: 0.12f);
            MasteredPlayerHurt  = MasterTracked(playerHurtClip != null ? playerHurtClip : fistBoarHitClip, targetRawRmsDb: -14.8f, ceilingDb: -1.6f, maxDurationSec: 0.55f);
            MasteredSpellCast   = MasterTracked(spellCastClip != null ? spellCastClip : backpackWarpClip, targetRawRmsDb: -15.2f, ceilingDb: -1.8f, maxDurationSec: 0.85f);
            MasteredChestOpen   = MasterTracked(depositChestClip,   targetRawRmsDb: -17.0f, ceilingDb: -2.2f, maxDurationSec: 0.65f, fadeOutSec: 0.08f);
            MasteredBagRustle   = MasterTracked(bagRustleClip,      targetRawRmsDb: -18.5f, ceilingDb: -2.8f, maxDurationSec: 0.65f, fadeOutSec: 0.08f);
            MasteredDeposit     = MasterTracked(depositSackClip != null ? depositSackClip : depositChestClip, targetRawRmsDb: -16.5f, ceilingDb: -2.0f, maxDurationSec: 0.65f);
            MasteredUpgrade     = MasterTracked(upgradeCoinBagClip != null ? upgradeCoinBagClip : depositSackClip, targetRawRmsDb: -16.0f, ceilingDb: -2.0f, maxDurationSec: 0.65f);
            MasteredPickup      = MasterTracked(pickupItemClip,     targetRawRmsDb: -17.0f, ceilingDb: -2.2f, maxDurationSec: 0.35f);
            MasteredWarp        = _satchelWarpPop != null ? _satchelWarpPop : MasteredBagRustle;
            MasteredToss        = MasterTracked(tossWhooshClip,     targetRawRmsDb: -17.5f, ceilingDb: -2.2f, maxDurationSec: 0.40f);
            MasteredEquip       = MasterTracked(equipGearClip != null ? equipGearClip : bagRustleClip, targetRawRmsDb: -16.5f, ceilingDb: -2.0f, maxDurationSec: 0.45f);
            // Hit_Anvil.wav is 6.00s — keep the crisp metallic strike + clean 1.25s ring!
            MasteredForgeAnvil  = MasterTracked(forgeAnvilClip,     targetRawRmsDb: -15.5f, ceilingDb: -1.6f, maxDurationSec: 1.25f, fadeOutSec: 0.24f);
            // 88_Teleport_02.wav is 4.00s with long dead tail — trim cleanly to 1.50s!
            MasteredRecall      = MasterTracked(recallTeleportClip, targetRawRmsDb: -15.5f, ceilingDb: -1.6f, maxDurationSec: 1.50f, fadeOutSec: 0.20f);
            // FX5 - LevelUp 1.wav is a crisp 2.00s RPG level-up chime!
            MasteredLevelUp     = MasterTracked(levelUpClip,        targetRawRmsDb: -14.5f, ceilingDb: -1.8f, maxDurationSec: 2.00f, fadeOutSec: 0.15f);
            MasteredVictory     = MasterTracked(victoryFanfareClip, targetRawRmsDb: -16.5f, ceilingDb: -2.2f, maxDurationSec: 4.50f, fadeOutSec: 0.25f);
            MasteredCoinSparkle = MasterTracked(coinSparkleClip,    targetRawRmsDb: -20.5f, ceilingDb: -4.0f, maxDurationSec: 0.35f);
            MasteredUiClick     = MasterTracked(uiClickClip,        targetRawRmsDb: -19.5f, ceilingDb: -4.0f, maxDurationSec: 0.20f);

            // Studio Sound Pack Auto-Mastering (gracefully null if Assets/PaidAssets absent)
            _mBoarGrunts        = AutoMasterArray(boarGruntClips, -13.0f, -1.4f, maxDurationSec: 0.95f);
            _mBoarSqueal        = MasterTracked(boarDeepSquealClip, -13.0f, -1.4f, maxDurationSec: 1.10f);
            _mMonsterRoars      = AutoMasterArray(monsterRoarClips, -14.0f, -1.6f, maxDurationSec: 2.40f);
            _mMonsterHurt       = MasterTracked(monsterHurtClip, -16.0f, -2.0f, maxDurationSec: 0.70f);
            _mPlayerHurtVoices  = AutoMasterArray(playerHurtVoiceClips, -15.5f, -1.8f, maxDurationSec: 0.65f);
            _mPlayerCollapse    = MasterTracked(playerCollapseClip, -14.5f, -1.6f, maxDurationSec: 1.10f);
            _mFireSpells        = AutoMasterArray(fireSpellCastClips, -15.0f, -1.8f, maxDurationSec: 0.95f);
            _mAoeExplosion      = MasterTracked(aoeExplosionClip, -13.8f, -1.5f, maxDurationSec: 2.60f, fadeOutSec: 0.35f);
            _mAoeImpact         = MasterTracked(aoeImpactClip, -14.5f, -1.6f, maxDurationSec: 1.25f, fadeOutSec: 0.20f);
            _mBossChargeWhoosh  = MasterTracked(bossChargeWhooshClip, -15.0f, -1.8f, maxDurationSec: 0.85f);
            _mSwordGore         = MasterTracked(swordGoreHitClip, -15.5f, -1.6f, maxDurationSec: 0.55f, fadeOutSec: 0.08f);
            _mArmorDeflect      = MasterTracked(armorDeflectClip, -17.5f, -2.2f, maxDurationSec: 0.50f, fadeOutSec: 0.08f);
            _mFootsteps         = AutoMasterArray(footstepClips, -24.5f, -6.0f, maxDurationSec: 0.30f);
            _mTreasureCoins      = MasterTracked(treasureCoinsClip, -16.5f, -2.2f, maxDurationSec: 0.95f, fadeOutSec: 0.15f);
            _mChestOpenStudio    = MasterTracked(chestOpenStudioClip, -16.5f, -2.2f, maxDurationSec: 0.75f);
            _mChestDepositStudio = MasterTracked(chestDepositStudioClip, -16.0f, -2.0f, maxDurationSec: 0.95f, fadeOutSec: 0.10f);
            _mDeathChoir         = MasterTracked(deathChoirClip, -14.0f, -1.6f, maxDurationSec: 7.50f, fadeOutSec: 0.85f);
            _mLevelUpHarp        = MasterTracked(levelUpHarpClip, -14.5f, -1.6f, maxDurationSec: 2.20f, fadeOutSec: 0.18f);
            _mHearthstoneClimb   = MasterTracked(hearthstoneClimbClip, -15.5f, -1.8f, maxDurationSec: 2.50f, fadeOutSec: 0.18f);
            // Note: Level Up ORCHESTRA.wav (21s) & New Location BRASS.wav (18s) are full musical cues, NOT short SFX!
            // Trim cleanly with smooth fade-out when used as dramatic cues, and use crisp 2.0s FX5 / 1.23s Brass for regular level-ups!
            _mOrchestraLevelUp  = MasterTracked(orchestraLevelUpClip, -15.0f, -2.0f, maxDurationSec: 3.60f, fadeOutSec: 0.85f);
            _mWorldWinFanfare   = MasterTracked(worldWinFanfareClip, -13.5f, -1.5f, maxDurationSec: 6.50f, fadeOutSec: 0.45f);
            _mBossSiegeBrass    = MasterTracked(bossSiegeBrassClip, -14.5f, -1.8f, maxDurationSec: 4.20f, fadeOutSec: 0.95f);
            _mWorldBossBlessing = MasterTracked(worldBossBlessingClip, -14.0f, -1.6f, maxDurationSec: 1.60f, fadeOutSec: 0.15f);
        }

        private AudioClip MasterTracked(AudioClip src, float targetRawRmsDb, float ceilingDb, float maxDurationSec = 0f, float fadeOutSec = 0.04f, bool trimSilence = true)
        {
            return TrackIfNew(src, AutoMasterToTarget(src, targetRawRmsDb, ceilingDb, maxDurationSec, fadeOutSec, trimSilence));
        }

        private AudioClip[] AutoMasterArray(AudioClip[] src, float rmsDb, float ceilDb, float maxDurationSec = 0f)
        {
            if (src == null || src.Length == 0) return null;
            var list = new System.Collections.Generic.List<AudioClip>(src.Length);
            for (int i = 0; i < src.Length; i++)
            {
                if (src[i] == null) continue;
                var m = MasterTracked(src[i], rmsDb, ceilDb, maxDurationSec);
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

        public static AudioClip AutoMasterToTarget(AudioClip src, float targetRawRmsDb, float ceilingDb, float maxDurationSec = 0f, float fadeOutSec = 0.04f, bool trimSilence = true)
        {
            if (src == null) return null;
            if (src.loadState != AudioDataLoadState.Loaded) src.LoadAudioData();
            int ch = System.Math.Max(1, src.channels);
            int freq = System.Math.Max(8000, src.frequency);
            int totalSamples = src.samples * ch;
            if (totalSamples <= 0) return src;

            float[] data = new float[totalSamples];
            if (!src.GetData(data, 0)) return src;

            int startFrame = 0;
            int endFrame = src.samples;

            // Trim leading & trailing silence so impacts fire with 0ms latency and zero dead tail!
            if (trimSilence && src.samples > 128)
            {
                const float silThresh = 0.004f;
                for (int f = 0; f < src.samples; f++)
                {
                    bool loud = false;
                    int b = f * ch;
                    for (int c = 0; c < ch; c++)
                        if (Mathf.Abs(data[b + c]) >= silThresh) { loud = true; break; }
                    if (loud) { startFrame = Mathf.Max(0, f - 48); break; }
                }

                for (int f = src.samples - 1; f > startFrame; f--)
                {
                    bool loud = false;
                    int b = f * ch;
                    for (int c = 0; c < ch; c++)
                        if (Mathf.Abs(data[b + c]) >= silThresh) { loud = true; break; }
                    if (loud) { endFrame = Mathf.Min(src.samples, f + Mathf.RoundToInt(freq * 0.04f)); break; }
                }
            }

            bool wasHardCapped = false;
            if (maxDurationSec > 0.01f)
            {
                int maxFrames = Mathf.Max(64, Mathf.RoundToInt(maxDurationSec * freq));
                if (endFrame - startFrame > maxFrames)
                {
                    endFrame = startFrame + maxFrames;
                    wasHardCapped = true;
                }
            }

            int outFrames = Mathf.Max(64, endFrame - startFrame);
            int outSamples = outFrames * ch;
            float[] outData = (startFrame == 0 && outFrames == src.samples) ? data : new float[outSamples];
            if (!ReferenceEquals(outData, data))
                System.Array.Copy(data, startFrame * ch, outData, 0, outSamples);

            double sumSq = 0.0;
            long active = 0;
            for (int i = 0; i < outData.Length; i++)
            {
                float a = Mathf.Abs(outData[i]);
                if (a >= 0.005f) { sumSq += (double)a * a; active++; }
            }

            float rawRms = active > 0 ? (float)System.Math.Sqrt(sumSq / active) : 0.01f;
            float rawRmsDb = 20f * Mathf.Log10(Mathf.Max(rawRms, 1e-6f));
            float gainDb = Mathf.Clamp(targetRawRmsDb - rawRmsDb, -18f, +18f);

            float gain = Mathf.Pow(10f, gainDb / 20f);
            float ceiling = Mathf.Pow(10f, ceilingDb / 20f);
            float kneeStart = ceiling * 0.78f;
            float kneeRange = Mathf.Max(0.001f, ceiling - kneeStart);

            for (int i = 0; i < outData.Length; i++)
            {
                float s = outData[i] * gain;
                float a = Mathf.Abs(s);
                if (a > kneeStart)
                {
                    float excess = (a - kneeStart) / kneeRange;
                    float limited = kneeStart + kneeRange * (float)System.Math.Tanh(excess);
                    s = Mathf.Sign(s) * Mathf.Min(limited, ceiling);
                }
                outData[i] = s;
            }

            // Apply smooth anti-click fade-in (3ms) and fade-out (fadeOutSec when hard-capped, else 12ms)
            int fadeInFrames = Mathf.Min(outFrames / 8, Mathf.Max(16, Mathf.RoundToInt(freq * 0.003f)));
            int fadeOutFrames = Mathf.Min(outFrames / 2, Mathf.Max(24, Mathf.RoundToInt(freq * (wasHardCapped ? Mathf.Max(0.04f, fadeOutSec) : 0.012f))));
            for (int f = 0; f < fadeInFrames; f++)
            {
                float env = f / (float)fadeInFrames;
                int b = f * ch;
                for (int c = 0; c < ch; c++) outData[b + c] *= env;
            }
            for (int f = 0; f < fadeOutFrames; f++)
            {
                float env = 1f - (f / (float)fadeOutFrames);
                env *= env; // smooth cosine-like power fade-out
                int b = (outFrames - fadeOutFrames + f) * ch;
                for (int c = 0; c < ch; c++) outData[b + c] *= env;
            }

            var mastered = AudioClip.Create(src.name + "_Mastered", outFrames, ch, freq, false);
            mastered.SetData(outData, 0);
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
            GameEvents.OnCampRecallCastChanged += HandleCampRecallCastChanged;
            GameEvents.OnMenuStateChanged += HandleMenuStateChanged;
            GameEvents.OnAchievementUnlocked += HandleAchievementUnlocked;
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
            GameEvents.OnCampRecallCastChanged -= HandleCampRecallCastChanged;
            GameEvents.OnMenuStateChanged -= HandleMenuStateChanged;
            GameEvents.OnAchievementUnlocked -= HandleAchievementUnlocked;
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

            bool grieferBossActive = GrieferFinalBoss.IsFightActive && _prevMenu != ActiveMenu.Title;
            bool finalBossActive = WorldSpawner.Instance != null &&
                ((WorldSpawner.Instance.ActiveFinalBoss != null && WorldSpawner.Instance.ActiveFinalBoss.IsAlive) ||
                 WorldSpawner.Instance.IsSplitHordeActive) &&
                _prevMenu != ActiveMenu.Title;

            int engagedWorldBossTier = _prevMenu != ActiveMenu.Title ? WorldBossEntity.ActiveEngagedBossTier : 0;
            bool bossEncounterActive = grieferBossActive || finalBossActive || engagedWorldBossTier > 0;

            if (bossEncounterActive)
            {
                AudioClip desiredBossClip = ResolveBossMusicClip(grieferBossActive, finalBossActive, engagedWorldBossTier);
                if (desiredBossClip != null && _bossMusicSource != null && _activeBossClip != desiredBossClip)
                {
                    _activeBossClip = desiredBossClip;
                    _bossMusicSource.Stop();
                    _bossMusicSource.clip = desiredBossClip;
                    _bossMusicSource.time = 0f;
                    _bossMusicSource.Play();
                }
            }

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
                _bossMix = Mathf.MoveTowards(_bossMix, targetBossMix, dt * 0.85f);
                mixDirty = true;
            }
            if (mixDirty)
                ApplyCurrentMusicMix();

            // Back-to-back out-of-camp background music playlist (advances automatically when each song finishes!)
            if (_bossMix < 0.05f && _campMix < 0.95f && _forestMusicSource != null && _forestMusicSource.clip != null)
            {
                if (!_forestMusicSource.isPlaying && _forestMusicSource.volume > 0.001f)
                {
                    int len = GetOutOfCampTrackCount();
                    if (len > 0)
                    {
                        StartForestTrack((_forestTrackIndex + 1) % len, forceRestart: true);
                        ApplyCurrentMusicMix();
                    }
                }
            }

            UpdateFootsteps(Time.deltaTime);
        }

        private AudioClip ResolveBossMusicClip(bool grieferBossActive, bool finalBossActive, int worldBossTier)
        {
            if (grieferBossActive)
                return bossGrieferMusicClip != null ? bossGrieferMusicClip : bossBattleMusicClip;
            if (finalBossActive)
                return bossBattleMusicClip != null ? bossBattleMusicClip : forestGloryMusicClip;
            return worldBossTier switch
            {
                1 or 2 => bossTier12MusicClip != null ? bossTier12MusicClip : bossBattleMusicClip,
                3      => bossTier3MusicClip  != null ? bossTier3MusicClip  : bossBattleMusicClip,
                4      => bossTier4MusicClip  != null ? bossTier4MusicClip  : bossBattleMusicClip,
                5      => bossTier5MusicClip  != null ? bossTier5MusicClip  : bossBattleMusicClip,
                _      => bossBattleMusicClip != null ? bossBattleMusicClip : forestGloryMusicClip
            };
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
                    _footstepSource.Stop();
                    _footstepSource.clip = stepClip;
                    _footstepSource.pitch = Random.Range(0.88f, 1.14f);
                    _footstepSource.volume = Mathf.Clamp01((_mFootsteps != null ? 0.34f : 0.24f) * SfxGain);
                    _footstepSource.Play();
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
            int len = GetOutOfCampTrackCount();
            StartForestTrack((_forestTrackIndex + 1) % Mathf.Max(1, len), forceRestart: true);
            ApplyCurrentMusicMix();
        }

        private int GetOutOfCampTrackCount()
        {
            if (outOfCampPlaylist != null && outOfCampPlaylist.Length > 0)
            {
                int valid = 0;
                for (int i = 0; i < outOfCampPlaylist.Length; i++)
                    if (outOfCampPlaylist[i] != null) valid++;
                if (valid > 0) return outOfCampPlaylist.Length;
            }
            return 4;
        }

        private void StartForestTrack(int index, bool forceRestart = false)
        {
            _forestTrackIndex = index;
            AudioClip chosen = null;

            if (outOfCampPlaylist != null && outOfCampPlaylist.Length > 0)
            {
                for (int tries = 0; tries < outOfCampPlaylist.Length; tries++)
                {
                    int idx = (index + tries) % outOfCampPlaylist.Length;
                    if (outOfCampPlaylist[idx] != null)
                    {
                        _forestTrackIndex = idx;
                        chosen = outOfCampPlaylist[idx];
                        break;
                    }
                }
            }

            if (chosen == null)
            {
                chosen = index switch
                {
                    1 => forestDayMusicClip != null ? forestDayMusicClip : forestHeroMusicClip,
                    2 => forestGloryMusicClip != null ? forestGloryMusicClip : forestHeroMusicClip,
                    3 => forestHumanMusicClip != null ? forestHumanMusicClip : forestHeroMusicClip,
                    _ => forestHeroMusicClip != null ? forestHeroMusicClip : forestGloryMusicClip
                };
            }

            if (chosen != null && _forestMusicSource != null && (forceRestart || _forestMusicSource.clip != chosen))
            {
                _forestMusicSource.Stop();
                _forestMusicSource.clip = chosen;
                _forestMusicSource.time = 0f;
                if (_campMix < 0.999f && _bossMix < 0.999f)
                    _forestMusicSource.Play();
            }
        }

        private float GetCurrentForestTrim()
        {
            if (outOfCampPlaylist != null && outOfCampPlaylist.Length > 0)
                return 0.84f;
            return _forestTrackIndex switch
            {
                1 => dayMusicTrim,
                2 => gloryMusicTrim,
                3 => humanMusicTrim,
                _ => forestMusicTrim
            };
        }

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
            float musicBusTrim = 0.68f; // Keep music cozy underneath voice acting & combat SFX

            SetMusicSourceVolumeAndActive(_campMusicSource,   MusicGain * musicBusTrim * campMusicTrim * campWeight * nonBossWeight * uiDuck);
            SetMusicSourceVolumeAndActive(_forestMusicSource, MusicGain * musicBusTrim * GetCurrentForestTrim() * forestWeight * nonBossWeight * uiDuck);
            SetMusicSourceVolumeAndActive(_bossMusicSource,   MusicGain * musicBusTrim * gloryMusicTrim * bossWeight * uiDuck);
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
            bool isTorch  = g != null && g.WeaponStyle == WeaponStyle.Torch;
            bool isClub   = g != null && g.WeaponStyle == WeaponStyle.ClubMace &&
                            (usedGearId == GearCatalog.BoarBoneClub || usedGearId == GearCatalog.IronboundCudgel);
            bool isMace   = g != null && g.WeaponStyle == WeaponStyle.ClubMace && !isClub;
            bool isAxe    = g != null && g.Slot == GearSlot.WoodTool;
            bool isPick   = g != null && g.Slot == GearSlot.MiningTool;

            if (kind == TargetKind.Boar)
            {
                // Consistent authentic weapon sounds across ALL 5 tiers (T1..T5):
                // Swords & Daggers -> sword slash/impact; Clubs, Maces & Torch -> heavy blunt club impact;
                // Axes -> wood chop; Pickaxes -> pick strike; Bare Fists -> flesh punch.
                if (isSword || isDagger)
                {
                    AudioClip blade = MasteredBoarHit != null ? MasteredBoarHit
                                    : (boarHitClip != null ? boarHitClip : _mSwordGore);
                    return (blade, boarHitTrim);
                }
                if (isClub || isMace || isTorch)
                {
                    AudioClip blunt = MasteredClubHit != null ? MasteredClubHit
                                    : (clubHitClip != null ? clubHitClip
                                    : (MasteredMaceHit != null ? MasteredMaceHit : maceHitClip));
                    return (blunt, boarHitTrim);
                }
                if (isAxe)   return (MasteredWoodHit != null ? MasteredWoodHit : woodHitClip, boarHitTrim);
                if (isPick)  return (MasteredRockHit != null ? MasteredRockHit : rockHitClip, boarHitTrim);
                return (MasteredFistBoarHit != null ? MasteredFistBoarHit : fistBoarHitClip, boarHitTrim);
            }

            if (kind == TargetKind.Tree)
            {
                if (isAxe || isSword || isDagger)
                    return (MasteredWoodHit != null ? MasteredWoodHit : (MasteredFistWoodHit != null ? MasteredFistWoodHit : fistWoodHitClip), woodHitTrim);
                return (MasteredFistWoodHit != null ? MasteredFistWoodHit : fistWoodHitClip, woodHitTrim);
            }

            if (isPick || isMace)
                return (MasteredRockHit != null ? MasteredRockHit : (MasteredFistRockHit != null ? MasteredFistRockHit : fistRockHitClip), rockHitTrim);
            return (MasteredFistRockHit != null ? MasteredFistRockHit : fistRockHitClip, rockHitTrim);
        }

        private void HandleTargetHit(HitEventData data)
        {
            float now = Time.unscaledTime;
            // Per-target-kind + global throttle prevents rapid multi-target cleave bursts from piling up!
            if (now - _lastHitSfxTime < 0.065f) return;

            if (data.Kind == TargetKind.Tree)
            {
                float breakThrottle = PlayerUltimateController.IsUltimateTicking ? 0.24f : 0.11f;
                float hitThrottle   = PlayerUltimateController.IsUltimateTicking ? 0.20f : 0.095f;
                // When the tree is destroyed (including one-shots!), play ONLY DEMOLISH_Wood_02_mono — NEVER the hit clip!
                if (data.IsKill && MasteredTreeDestroy != null)
                {
                    if (now - _lastTreeBreakSfxTime < breakThrottle) return;
                    _lastTreeBreakSfxTime = now;
                    _lastTreeHitSfxTime = now;
                    _lastHitSfxTime = now;
                    PlayHitClip(MasteredTreeDestroy, woodHitTrim * 1.06f, Random.Range(0.94f, 1.06f));
                    return;
                }
                if (now - _lastTreeHitSfxTime < hitThrottle) return;
                _lastTreeHitSfxTime = now;
                _lastHitSfxTime = now;
                (AudioClip treeClip, float treeTrim) = ResolveHitAudio(TargetKind.Tree, data.UsedGearId);
                PlayHitClip(treeClip != null ? treeClip : _exhaustedThud, treeTrim, Random.Range(0.94f, 1.06f));
                return;
            }

            if (data.Kind == TargetKind.Stone)
            {
                float breakThrottle = PlayerUltimateController.IsUltimateTicking ? 0.24f : 0.11f;
                float hitThrottle   = PlayerUltimateController.IsUltimateTicking ? 0.20f : 0.095f;
                // When the rock is destroyed (including one-shots!), play ONLY DEMOLISH_Stone_04_mono — NEVER the rock hit clip!
                if (data.IsKill && MasteredRockDestroy != null)
                {
                    if (now - _lastRockBreakSfxTime < breakThrottle) return;
                    _lastRockBreakSfxTime = now;
                    _lastRockHitSfxTime = now;
                    _lastHitSfxTime = now;
                    PlayHitClip(MasteredRockDestroy, rockHitTrim * 1.08f, Random.Range(0.94f, 1.06f));
                    return;
                }
                if (now - _lastRockHitSfxTime < hitThrottle) return;
                _lastRockHitSfxTime = now;
                _lastHitSfxTime = now;
                (AudioClip rockClip, float rockTrim) = ResolveHitAudio(TargetKind.Stone, data.UsedGearId);
                PlayHitClip(rockClip != null ? rockClip : _exhaustedThud, rockTrim, Random.Range(0.94f, 1.06f));
                return;
            }

            float boarThrottle = PlayerUltimateController.IsUltimateTicking ? 0.18f : 0.080f;
            if (now - _lastBoarHitSfxTime < boarThrottle) return;
            _lastBoarHitSfxTime = now;
            _lastHitSfxTime = now;

            (AudioClip clip, float trim) = ResolveHitAudio(data.Kind, data.UsedGearId);
            var g = !string.IsNullOrEmpty(data.UsedGearId) ? GearCatalog.GetGear(data.UsedGearId) : null;
            float basePitch = 1.0f;
            if (g != null)
            {
                if (g.WeaponStyle == WeaponStyle.Dagger)
                    basePitch = 1.22f;
                else if (g.WeaponStyle == WeaponStyle.Sword)
                    basePitch = g.RequiredStationRank >= 3 ? 0.96f : 1.02f;
                else if (g.WeaponStyle == WeaponStyle.ClubMace)
                    basePitch = g.RequiredStationRank >= 3 ? 0.86f : 1.00f;
                else if (g.WeaponStyle == WeaponStyle.Torch)
                    basePitch = 1.06f;
            }

            float killBoost = data.IsKill ? 1.08f : 0.94f;
            PlayHitClip(clip != null ? clip : _exhaustedThud, trim * killBoost, basePitch * Random.Range(0.92f, 1.08f));
            if (data.IsCrit)
                PlayAccentClip(_critHit, 0.50f, Random.Range(0.97f, 1.05f));
            if (data.Kind == TargetKind.Boar && _mBoarGrunts != null &&
                now - _lastBoarKillVoiceTime >= (data.IsKill ? 0.24f : 0.42f))
            {
                if (data.IsKill && Random.value < 0.68f)
                {
                    _lastBoarKillVoiceTime = now;
                    AudioClip killVoice = (_mBoarSqueal != null && Random.value < 0.30f)
                        ? _mBoarSqueal
                        : PickRandom(_mBoarGrunts, _mBoarSqueal);
                    PlayAccentClip(killVoice, 0.78f, Random.Range(0.88f, 1.14f));
                }
                else if (!data.IsKill && Random.value < 0.36f)
                {
                    _lastBoarKillVoiceTime = now;
                    PlayAccentClip(PickRandom(_mBoarGrunts, _boarSnortClip), 0.64f, Random.Range(0.92f, 1.16f));
                }
            }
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
            PlayDeathChoirPublic();
        }

        public void PlayDeathChoirPublic()
        {
            AudioClip deathClip = _mDeathChoir != null ? _mDeathChoir
                                : (_mPlayerCollapse != null ? _mPlayerCollapse : _collapseClip);
            PlayFanfareClip(deathClip, 0.94f);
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
            PlayAccentClip(vocal, isBoss ? 0.95f : 0.82f, isBoss ? Random.Range(0.86f, 1.02f) : Random.Range(0.92f, 1.14f));
            if (MasteredToss != null)
                PlayClip(MasteredToss, isBoss ? 0.70f : 0.36f, isBoss ? 0.72f : Random.Range(0.92f, 1.08f));
        }

        private void HandleBossSiegeTriggered(string bossName)
        {
            PlayFanfareClip(_mBossSiegeBrass != null ? _mBossSiegeBrass : _bossHornClip, 0.92f);
        }

        public void PlayBossRoarPublic()
        {
            PlayBossClip(PickRandom(_mMonsterRoars, _bossRoarClip), 0.94f, 0.92f);
        }

        public void PlayPunchlineStingPublic()
        {
            AudioClip sting = _mWorldBossBlessing != null ? _mWorldBossBlessing
                            : (MasteredLevelUp != null ? MasteredLevelUp : _bossHornClip);
            PlayFanfareClip(sting, 0.85f);
        }

        public void PlayArmorClangPublic()
        {
            AudioClip clang = _mArmorDeflect != null ? _mArmorDeflect : MasteredForgeAnvil;
            PlayBossClip(clang != null ? clang : _critHit, 1.0f, 0.96f);
        }

        public void PlayCinematicFootstepPublic(bool heavy = false)
        {
            if (SfxGain <= 0.005f) return;
            AudioClip stepClip = PickRandom(_mFootsteps, _footstepClip);
            if (_footstepSource == null || stepClip == null) return;
            _footstepSource.Stop();
            _footstepSource.clip = stepClip;
            _footstepSource.pitch = heavy ? Random.Range(0.70f, 0.84f) : Random.Range(0.90f, 1.12f);
            _footstepSource.volume = Mathf.Clamp01((heavy ? 0.82f : 0.56f) * SfxGain);
            _footstepSource.Play();
        }

        public void PlayCinematicVillainGruntPublic()
        {
            AudioClip grunt = _mMonsterHurt != null ? _mMonsterHurt : PickRandom(_mMonsterRoars, _boarSnortClip);
            if (grunt != null)
                PlayAccentClip(grunt, 0.78f, Random.Range(0.76f, 0.88f));
        }

        public void PlayCinematicHeroGruntPublic(bool collapse = false)
        {
            AudioClip clip = collapse
                ? (_mPlayerCollapse != null ? _mPlayerCollapse : PickRandom(_mPlayerHurtVoices, MasteredPlayerHurt))
                : PickRandom(_mPlayerHurtVoices, MasteredPlayerHurt);
            if (clip != null)
                PlayAccentClip(clip, collapse ? 0.82f : 0.55f, collapse ? 0.96f : Random.Range(0.94f, 1.04f));
        }

        public void PlayCinematicSwingWhooshPublic()
        {
            AudioClip whoosh = _mBossChargeWhoosh != null ? _mBossChargeWhoosh : MasteredToss;
            if (whoosh != null)
                PlayAccentClip(whoosh, 0.84f, 0.80f);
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
            PlayFanfareClip(_mWorldBossBlessing != null ? _mWorldBossBlessing : (MasteredLevelUp != null ? MasteredLevelUp : _abilityChime), 0.92f);
        }

        private void HandleVictoryAchieved()
        {
            if (_mWorldWinFanfare != null)
                PlayFanfareClip(_mWorldWinFanfare, 0.95f);
            else
                PlayFanfareClip(MasteredVictory != null ? MasteredVictory : (MasteredLevelUp != null ? MasteredLevelUp : _abilityChime), 0.95f);
        }

        private void HandleLevelUp(int _)
        {
            if (Time.unscaledTime - _lastLevelUpSfxTime < 0.45f) return;
            _lastLevelUpSfxTime = Time.unscaledTime;
            // Dedicated pitch-locked fanfare channel playing MUSIC_EFFECT_Solo_Harp_Positive_01_stereo!
            AudioClip lvl = _mLevelUpHarp != null ? _mLevelUpHarp
                          : (MasteredLevelUp != null ? MasteredLevelUp : _abilityChime);
            PlayFanfareClip(lvl, levelUpTrim);
        }

        private void HandleHerdEvolved(int tierIndex, string tierName, long creditPerKill)
        {
            if (Time.unscaledTime - _lastLevelUpSfxTime < 0.35f) return;
            _lastLevelUpSfxTime = Time.unscaledTime;
            AudioClip evo = _mWorldBossBlessing != null ? _mWorldBossBlessing : (MasteredLevelUp != null ? MasteredLevelUp : _abilityChime);
            PlayFanfareClip(evo, levelUpTrim);
        }

        private void HandleAchievementUnlocked(string _, string __, string ___)
        {
            AudioClip chime = _mLevelUpHarp != null ? _mLevelUpHarp
                            : (MasteredCoinSparkle != null ? MasteredCoinSparkle : _abilityChime);
            PlayAccentClip(chime, 0.72f, 1.08f);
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

        private void HandleCampRecallCastChanged(bool active, float progress01, float remainingSec)
        {
            if (_recallSource == null) return;
            if (active && !_recallSoundPlaying)
            {
                AudioClip climb = _mHearthstoneClimb != null ? _mHearthstoneClimb
                                : (MasteredRecall != null ? MasteredRecall : _abilityChime);
                if (climb != null)
                {
                    _recallSource.Stop();
                    _recallSource.clip = climb;
                    _recallSource.pitch = 1.0f;
                    _recallSource.volume = Mathf.Clamp01(recallTrim * SfxGain);
                    _recallSource.Play();
                    _recallSoundPlaying = true;
                }
            }
            else if (!active && _recallSoundPlaying)
            {
                if (progress01 < 0.95f && remainingSec <= 0.01f)
                    _recallSource.Stop();
                _recallSoundPlaying = false;
            }
        }

        private void HandleCampRecall()
        {
            if (_recallSource != null && !_recallSource.isPlaying)
            {
                AudioClip climb = _mHearthstoneClimb != null ? _mHearthstoneClimb
                                : (MasteredRecall != null ? MasteredRecall : _abilityChime);
                PlayAccentClip(climb, recallTrim, 1.0f);
            }
            _recallSoundPlaying = false;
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
            // Prevent stacking when bulk-dumping or rapid-tossing multiple boars into the Meat Grinder!
            if (Time.unscaledTime - _lastBoarLoadedSfxTime < 0.38f) return;
            _lastBoarLoadedSfxTime = Time.unscaledTime;
            PlayClip(MasteredPickup != null ? MasteredPickup : _exhaustedThud, pickupTrim, isGolden ? 1.12f : 0.84f);
        }

        private void HandleResourceDeposited(ResourceType type, double _)
        {
            // Before bulk deposit-all is unlocked, enforce a 0.72s cooldown so spamming deposit doesn't spam chest audio!
            bool bulkUnlocked = StatCalculator.HasBulkDepositUnlocked(GameState.Instance);
            float minDelay = bulkUnlocked ? 0.25f : 0.72f;
            if (Time.unscaledTime - _lastDepositSfxTime < minDelay) return;
            _lastDepositSfxTime = Time.unscaledTime;

            AudioClip chestClip = _mChestDepositStudio != null ? _mChestDepositStudio
                                : (MasteredDeposit != null ? MasteredDeposit : _exhaustedThud);
            PlayAccentClip(chestClip, depositTrim, Random.Range(0.96f, 1.04f));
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

        private static void PlayPooledVoice(AudioSource[] pool, ref int cursor, AudioClip clip, float volume, float pitch)
        {
            if (clip == null || pool == null || pool.Length == 0 || volume <= 0.001f) return;

            // Prefer an idle voice; otherwise steal the oldest voice in round-robin order (zero queuing, zero pitch-warping!)
            AudioSource chosen = null;
            for (int i = 0; i < pool.Length; i++)
            {
                int idx = (cursor + i) % pool.Length;
                if (pool[idx] != null && !pool[idx].isPlaying)
                {
                    chosen = pool[idx];
                    cursor = (idx + 1) % pool.Length;
                    break;
                }
            }
            if (chosen == null)
            {
                chosen = pool[cursor];
                cursor = (cursor + 1) % pool.Length;
            }
            if (chosen == null) return;

            chosen.Stop();
            chosen.clip = clip;
            chosen.pitch = pitch;
            chosen.volume = Mathf.Clamp01(volume);
            chosen.Play();
        }

        private void PlayHitClip(AudioClip clip, float calibratedVol, float pitch)
        {
            if (SfxGain <= 0.001f) return;
            PlayPooledVoice(_hitVoices, ref _hitVoiceCursor, clip, calibratedVol * SfxGain, pitch);
        }

        private void PlayClip(AudioClip clip, float calibratedVol, float pitch)
        {
            if (SfxGain <= 0.001f) return;
            PlayPooledVoice(_sfxVoices, ref _sfxVoiceCursor, clip, calibratedVol * SfxGain, pitch);
        }

        private void PlayAccentClip(AudioClip clip, float calibratedVol, float pitch)
        {
            if (SfxGain <= 0.001f) return;
            PlayPooledVoice(_sfxVoices, ref _sfxVoiceCursor, clip, calibratedVol * SfxGain, pitch);
        }

        private void PlayBossClip(AudioClip clip, float calibratedVol, float pitch)
        {
            if (SfxGain <= 0.001f) return;
            PlayPooledVoice(_bossVoices, ref _bossVoiceCursor, clip, calibratedVol * SfxGain, pitch);
        }

        private void PlayFanfareClip(AudioClip clip, float calibratedVol)
        {
            if (clip == null || _fanfareSource == null || SfxGain <= 0.001f) return;
            _fanfareSource.Stop();
            _fanfareSource.clip = clip;
            _fanfareSource.pitch = 1.0f;
            _fanfareSource.volume = Mathf.Clamp01(calibratedVol * SfxGain);
            _fanfareSource.Play();
        }

        private void PlayUiClip(AudioClip clip, float calibratedVol, float pitch)
        {
            if (UiGain <= 0.001f) return;
            PlayPooledVoice(_uiVoices, ref _uiVoiceCursor, clip, calibratedVol * UiGain, pitch);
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
