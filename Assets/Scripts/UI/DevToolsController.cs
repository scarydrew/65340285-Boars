using Incremental.Core;
using Incremental.Feel;
using Incremental.Player;
using Incremental.Progression;
using Incremental.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Incremental.UI
{
    /// <summary>
    /// Expanded Best-Practice Developer Tools Console (F1 or `):
    /// Live Level & Ability Point editors, Camp & Gear unlockers, direct Stat Overrides
    /// (Damage/Swing/Yield/Move/Carry/Crit/ZeroCD/InfStamina), 24h Day/Night & Lighting,
    /// Audio track switcher, nearby boar clear, and 23km world teleports!
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class DevToolsController : MonoBehaviour
    {
        private PanelRenderer _panelRenderer;
        private int _uiVersion = -1;

        public VisualElement Root { get; private set; }
        public bool IsOpen { get; private set; }

        private static bool? _devToolsAllowedCache;
        public static bool IsDevToolsAllowed
        {
            get
            {
                if (_devToolsAllowedCache.HasValue) return _devToolsAllowedCache.Value;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                _devToolsAllowedCache = true;
#else
                bool allowed = false;
                try
                {
                    var args = System.Environment.GetCommandLineArgs();
                    for (int i = 0; i < args.Length; i++)
                    {
                        if (string.Equals(args[i], "-devtools", System.StringComparison.OrdinalIgnoreCase))
                        {
                            allowed = true;
                            break;
                        }
                    }
                }
                catch { }
                _devToolsAllowedCache = allowed;
#endif
                return _devToolsAllowedCache.Value;
            }
        }

        private VisualElement _drawerRoot;
        private Label _lblTelemetry, _lblBoars, _lblChar;

        private Toggle _tglAutoCycle, _tglGodMode, _tglStamina, _tglZeroCd, _tglBossGear;
        private Label _valClock, _valTime, _valCycleSpeed, _valSun, _valFog, _valExposure, _valShadow;
        private Label _valDmg, _valSwing, _valYield, _valSpeed, _valTimeScale;
        private Slider _sldTime, _sldCycleSpeed, _sldSun, _sldFog, _sldExposure, _sldShadow;
        private Slider _sldDmg, _sldSwing, _sldYield, _sldSpeed, _sldTimeScale;
        private Button _btnCarryOvr, _btnCritOvr, _btnSplitK;

        private bool _autoGearForBoss = true;
        private ThirdPersonController _cachedPlayer;
        private ProceduralAudio _cachedAudio;
        private bool _syncing;
        private float _telemetryTimer;

        private void Awake() => _panelRenderer = GetComponent<PanelRenderer>();

        private void OnEnable() => _panelRenderer.RegisterUIReloadCallback(OnUIReload);

        private void OnDisable()
        {
            if (_panelRenderer != null) _panelRenderer.UnregisterUIReloadCallback(OnUIReload);
        }

        private void OnUIReload(PanelRenderer renderer, VisualElement rootElement, int version)
        {
            if (version == _uiVersion && Root != null) return;
            _uiVersion = version;
            Root = rootElement;
            if (Root == null) return;

            _drawerRoot    = Root.Q<VisualElement>("devtools-root");
            _lblTelemetry  = Root.Q<Label>("lbl-dev-telemetry");
            _lblBoars      = Root.Q<Label>("lbl-dev-boars");
            _lblChar       = Root.Q<Label>("lbl-dev-char");

            _tglAutoCycle  = Root.Q<Toggle>("tgl-dev-autocycle");
            _valClock      = Root.Q<Label>("val-dev-clock");
            _sldTime       = Root.Q<Slider>("sld-dev-time");
            _valTime       = Root.Q<Label>("val-dev-time");
            _sldCycleSpeed = Root.Q<Slider>("sld-dev-cyclespeed");
            _valCycleSpeed = Root.Q<Label>("val-dev-cyclespeed");
            _sldSun        = Root.Q<Slider>("sld-dev-sun");
            _valSun        = Root.Q<Label>("val-dev-sun");
            _sldFog        = Root.Q<Slider>("sld-dev-fog");
            _valFog        = Root.Q<Label>("val-dev-fog");
            _sldExposure   = Root.Q<Slider>("sld-dev-exposure");
            _valExposure   = Root.Q<Label>("val-dev-exposure");
            _sldShadow     = Root.Q<Slider>("sld-dev-shadow");
            _valShadow     = Root.Q<Label>("val-dev-shadow");

            _tglGodMode    = Root.Q<Toggle>("tgl-dev-godmode");
            _tglStamina    = Root.Q<Toggle>("tgl-dev-stamina");
            _tglZeroCd     = Root.Q<Toggle>("tgl-dev-zerocd");
            _tglBossGear   = Root.Q<Toggle>("tgl-dev-boss-gear");
            _sldDmg        = Root.Q<Slider>("sld-dev-dmg");
            _valDmg        = Root.Q<Label>("val-dev-dmg");
            _sldSwing      = Root.Q<Slider>("sld-dev-swing");
            _valSwing      = Root.Q<Label>("val-dev-swing");
            _sldYield      = Root.Q<Slider>("sld-dev-yield");
            _valYield      = Root.Q<Label>("val-dev-yield");
            _sldSpeed      = Root.Q<Slider>("sld-dev-speed");
            _valSpeed      = Root.Q<Label>("val-dev-speed");
            _sldTimeScale  = Root.Q<Slider>("sld-dev-timescale");
            _valTimeScale  = Root.Q<Label>("val-dev-timescale");
            _btnCarryOvr   = Root.Q<Button>("btn-carry-ovr");
            _btnCritOvr    = Root.Q<Button>("btn-crit-ovr");
            _btnSplitK     = Root.Q<Button>("btn-dev-split-k");

            WireControls();
            SyncFromWorld();
            SyncVisibility();
        }

        private void Update()
        {
            if (!IsDevToolsAllowed) return;

            var kb = Keyboard.current;
            if (kb != null && (kb.f1Key.wasPressedThisFrame || kb.backquoteKey.wasPressedThisFrame))
                SetOpen(!IsOpen);

            if (!IsOpen) return;
            _telemetryTimer += Time.unscaledDeltaTime;
            if (_telemetryTimer >= 0.25f)
            {
                _telemetryTimer = 0f;
                RefreshTelemetryAndClock();
            }
        }

        public void SetOpen(bool open)
        {
            if (open && !IsDevToolsAllowed) return;
            if (IsOpen == open) return;
            IsOpen = open;
            SyncVisibility();
            if (IsOpen)
            {
                SyncFromWorld();
                RefreshTelemetryAndClock();
            }
            GameEvents.RaiseDevToolsToggled(IsOpen);
        }

        private void WireControls()
        {
            Root.Q<Button>("btn-dev-close")?.RegisterCallback<ClickEvent>(_ => SetOpen(false));

            // Levels, Skill Points & Progression
            Root.Q<Button>("btn-lv-1")?.RegisterCallback<ClickEvent>(_ => AddLevels(1));
            Root.Q<Button>("btn-lv-5")?.RegisterCallback<ClickEvent>(_ => AddLevels(5));
            Root.Q<Button>("btn-lv-20")?.RegisterCallback<ClickEvent>(_ => AddLevels(20));
            Root.Q<Button>("btn-ap-5")?.RegisterCallback<ClickEvent>(_ => { GameState.Instance?.DevAddAbilityPoints(5); RefreshTelemetryAndClock(); });
            Root.Q<Button>("btn-ap-25")?.RegisterCallback<ClickEvent>(_ => { GameState.Instance?.DevAddAbilityPoints(25); RefreshTelemetryAndClock(); });
            Root.Q<Button>("btn-ap-respec")?.RegisterCallback<ClickEvent>(_ => { GameState.Instance?.RespecAllAbilities(); RefreshTelemetryAndClock(); });
            Root.Q<Button>("btn-unlock-camp")?.RegisterCallback<ClickEvent>(_ => GameState.Instance?.DevUnlockAllCampMax());
            Root.Q<Button>("btn-craft-all")?.RegisterCallback<ClickEvent>(_ => GameState.Instance?.DevCraftAllGear());
            Root.Q<Button>("btn-max-skills")?.RegisterCallback<ClickEvent>(_ => { GameState.Instance?.DevMaxAllAbilities(); RefreshTelemetryAndClock(); });
            Root.Q<Button>("btn-max-char-upgrades")?.RegisterCallback<ClickEvent>(_ => { GameState.Instance?.DevMaxAllCharacterUpgrades(); RefreshTelemetryAndClock(); });

            // Granular Individual Resets (to 0 / Level 1)
            Root.Q<Button>("btn-rst-level")?.RegisterCallback<ClickEvent>(_ => { GameState.Instance?.DevResetLevelToOne(); RefreshTelemetryAndClock(); });
            Root.Q<Button>("btn-rst-skills")?.RegisterCallback<ClickEvent>(_ => { GameState.Instance?.DevResetAbilitiesToZero(); RefreshTelemetryAndClock(); });
            Root.Q<Button>("btn-rst-upgrades")?.RegisterCallback<ClickEvent>(_ => { GameState.Instance?.DevResetCharacterUpgradesToZero(); RefreshTelemetryAndClock(); });
            Root.Q<Button>("btn-rst-camp")?.RegisterCallback<ClickEvent>(_ => { GameState.Instance?.DevResetCampUpgradesToZero(); RefreshTelemetryAndClock(); });
            Root.Q<Button>("btn-rst-gear")?.RegisterCallback<ClickEvent>(_ => { GameState.Instance?.DevResetGearToZero(); RefreshTelemetryAndClock(); });
            Root.Q<Button>("btn-rst-boars")?.RegisterCallback<ClickEvent>(_ => { GameState.Instance?.DevResetBoarsToZero(); RefreshTelemetryAndClock(); });

            Root.Q<Button>("btn-grant-100")?.RegisterCallback<ClickEvent>(_ => GrantAllResources(100));
            Root.Q<Button>("btn-grant-10k")?.RegisterCallback<ClickEvent>(_ => GrantAllResources(10_000));
            Root.Q<Button>("btn-grant-1m")?.RegisterCallback<ClickEvent>(_ => GrantAllResources(1_000_000));

            // Live Stat Overrides
            _tglGodMode?.RegisterValueChangedCallback(e =>
            {
                if (_syncing) return;
                StatCalculator.DevGodMode = e.newValue;
                if (e.newValue) PlayerVitals.Instance?.RefillFull();
            });
            _tglStamina?.RegisterValueChangedCallback(e =>
            {
                if (_syncing) return;
                PlayerVitals.DevInfiniteStamina = e.newValue;
                if (e.newValue) PlayerVitals.Instance?.RefillFull();
            });
            _tglZeroCd?.RegisterValueChangedCallback(e =>
            {
                if (_syncing) return;
                StatCalculator.DevZeroRecallCooldown = e.newValue;
                if (e.newValue) PlayerCombatGatherer.Instance?.ResetCooldowns();
            });
            _sldDmg?.RegisterValueChangedCallback(e =>
            {
                if (_syncing) return;
                StatCalculator.DevDamageMultiplier = e.newValue;
                if (_valDmg != null) _valDmg.text = $"{e.newValue:0.0}x";
                GameEvents.RaiseCharacterUpgraded(string.Empty);
            });
            _sldSwing?.RegisterValueChangedCallback(e =>
            {
                if (_syncing) return;
                StatCalculator.DevSwingSpeedMultiplier = e.newValue;
                if (_valSwing != null) _valSwing.text = $"{e.newValue:0.0}x";
                GameEvents.RaiseCharacterUpgraded(string.Empty);
            });
            _sldYield?.RegisterValueChangedCallback(e =>
            {
                if (_syncing) return;
                StatCalculator.DevYieldMultiplier = e.newValue;
                if (_valYield != null) _valYield.text = $"{e.newValue:0.0}x";
                GameEvents.RaiseCharacterUpgraded(string.Empty);
            });
            _sldSpeed?.RegisterValueChangedCallback(e =>
            {
                if (_syncing) return;
                ThirdPersonController.DevMoveSpeedMultiplier = e.newValue;
                if (_valSpeed != null) _valSpeed.text = $"{e.newValue:0.0}x";
            });
            _sldTimeScale?.RegisterValueChangedCallback(e =>
            {
                if (_syncing) return;
                Time.timeScale = e.newValue;
                if (_valTimeScale != null) _valTimeScale.text = $"{e.newValue:0.00}x";
            });
            _btnCarryOvr?.RegisterCallback<ClickEvent>(_ =>
            {
                int[] steps = { 0, 50, 500, 5000 };
                int idx = System.Array.IndexOf(steps, StatCalculator.DevCarryOverride);
                StatCalculator.DevCarryOverride = steps[(idx + 1 + steps.Length) % steps.Length];
                GameEvents.RaiseCharacterUpgraded(string.Empty);
                SyncFromWorld();
            });
            _btnCritOvr?.RegisterCallback<ClickEvent>(_ =>
            {
                StatCalculator.DevCritChanceOverride = StatCalculator.DevCritChanceOverride < 0f ? 0.50f
                    : (StatCalculator.DevCritChanceOverride < 0.9f ? 1.0f : -1f);
                GameEvents.RaiseCharacterUpgraded(string.Empty);
                SyncFromWorld();
            });
            Root.Q<Button>("btn-dev-reset-stats")?.RegisterCallback<ClickEvent>(_ =>
            {
                StatCalculator.ResetDevOverrides();
                PlayerVitals.DevInfiniteStamina = false;
                ThirdPersonController.DevMoveSpeedMultiplier = 1f;
                Time.timeScale = 1f;
                GameEvents.RaiseCharacterUpgraded(string.Empty);
                SyncFromWorld();
            });

            // Day / Night & Lighting
            _tglAutoCycle?.RegisterValueChangedCallback(e => { if (!_syncing && DayNightController.Instance != null) DayNightController.Instance.AutoCycle = e.newValue; });
            _sldTime?.RegisterValueChangedCallback(e =>
            {
                if (_syncing || DayNightController.Instance == null) return;
                DayNightController.Instance.SetTimeOfDay(e.newValue);
                if (_valTime != null) _valTime.text = $"{e.newValue:0.0}h";
                if (_valClock != null) _valClock.text = DayNightController.Instance.FormatClock();
            });
            Root.Q<Button>("btn-time-dawn")?.RegisterCallback<ClickEvent>(_ => ApplyPresetTime(6.2f));
            Root.Q<Button>("btn-time-noon")?.RegisterCallback<ClickEvent>(_ => ApplyPresetTime(12.0f));
            Root.Q<Button>("btn-time-sunset")?.RegisterCallback<ClickEvent>(_ => ApplyPresetTime(17.6f));
            Root.Q<Button>("btn-time-night")?.RegisterCallback<ClickEvent>(_ => ApplyPresetTime(23.0f));

            _sldCycleSpeed?.RegisterValueChangedCallback(e => { if (!_syncing && DayNightController.Instance != null) { DayNightController.Instance.CycleSpeedMultiplier = e.newValue; if (_valCycleSpeed != null) _valCycleSpeed.text = $"{e.newValue:0.0}x"; } });
            _sldSun?.RegisterValueChangedCallback(e => { if (!_syncing && DayNightController.Instance != null) { DayNightController.Instance.SunIntensityMultiplier = e.newValue; if (_valSun != null) _valSun.text = $"{e.newValue:0.00}x"; } });
            _sldFog?.RegisterValueChangedCallback(e => { if (!_syncing && DayNightController.Instance != null) { DayNightController.Instance.FogDensityMultiplier = e.newValue; if (_valFog != null) _valFog.text = $"{e.newValue:0.00}x"; } });
            _sldExposure?.RegisterValueChangedCallback(e => { if (!_syncing && DayNightController.Instance != null) { DayNightController.Instance.ExposureOffset = e.newValue; if (_valExposure != null) _valExposure.text = $"{e.newValue:0.00}"; } });
            _sldShadow?.RegisterValueChangedCallback(e => { if (!_syncing && DayNightController.Instance != null) { DayNightController.Instance.ShadowStrength = e.newValue; if (_valShadow != null) _valShadow.text = $"{e.newValue:0.00}"; } });
            Root.Q<Button>("btn-dev-reset-light")?.RegisterCallback<ClickEvent>(_ => { DayNightController.Instance?.ResetLightingOverrides(); SyncFromWorld(); });

            // World & Audio (2.84 km Grand Frontier bounds: +-1,420m)
            Root.Q<Button>("btn-tp-camp")?.RegisterCallback<ClickEvent>(_ => TeleportPlayer(new Vector3(0f, 0.2f, -4.6f)));
            Root.Q<Button>("btn-tp-deep")?.RegisterCallback<ClickEvent>(_ => TeleportPlayer(new Vector3(0f, 0.2f, 450f)));
            Root.Q<Button>("btn-tp-far")?.RegisterCallback<ClickEvent>(_ => TeleportPlayer(new Vector3(0f, 0.2f, 1200f)));
            Root.Q<Button>("btn-clear-nearby")?.RegisterCallback<ClickEvent>(_ => ClearNearbyBoars(25f));
            Root.Q<Button>("btn-cycle-music")?.RegisterCallback<ClickEvent>(_ =>
            {
                if (_cachedAudio == null) _cachedAudio = FindAnyObjectByType<ProceduralAudio>();
                _cachedAudio?.CycleForestTrack();
            });

            // Boss Fight Test Suite
            _tglBossGear?.RegisterValueChangedCallback(e => { if (!_syncing) _autoGearForBoss = e.newValue; });

            Root.Q<Button>("btn-dev-respawn-wbs")?.RegisterCallback<ClickEvent>(_ =>
            {
                GameState.Instance?.DevResetWorldBosses();
                RefreshTelemetryAndClock();
                Vector3 pos = WorldSpawner.PlayerTransform != null ? WorldSpawner.PlayerTransform.position : Vector3.zero;
                GameEvents.RaiseFloatingText(pos + Vector3.up * 2.2f, "ALL 5 WORLD BOSSES RESPAWNED!", Palette.XpGold, true);
            });

            Root.Q<Button>("btn-dev-kill-all-boars")?.RegisterCallback<ClickEvent>(_ =>
            {
                var st = GameState.Instance;
                if (st != null)
                {
                    if (_autoGearForBoss) st.DevEquipTierLoadout(5);
                    TeleportPlayer(new Vector3(0f, 0.2f, -4.6f));
                    PlayerVitals.Instance?.RefillFull();
                    SetOpen(false);
                    st.DevTriggerFinalBoss();
                }
            });

            Root.Q<Button>("btn-dev-one-boar-left")?.RegisterCallback<ClickEvent>(_ =>
            {
                var st = GameState.Instance;
                if (st != null)
                {
                    if (_autoGearForBoss) st.DevEquipTierLoadout(5);
                    st.DevSetOneBoarBeforeFinalBoss();
                    TeleportPlayer(new Vector3(0f, 0.2f, 36f)); // Right outside camp facing live T5 boars!
                    PlayerVitals.Instance?.RefillFull();
                    SetOpen(false);
                    GameEvents.RaiseFloatingText(
                        new Vector3(0f, 2.4f, 36f),
                        "999,999 / 1,000,000 BOARS! SLAY 1 BOAR TO SUMMON FINAL BOSS!",
                        Palette.XpGold,
                        true);
                }
            });

            Root.Q<Button>("btn-dev-heal-full")?.RegisterCallback<ClickEvent>(_ =>
            {
                PlayerVitals.Instance?.RefillFull();
                RefreshTelemetryAndClock();
            });

            // Evolution Tier Preview & Final Boss Testing
            Root.Q<Button>("btn-dev-t1")?.RegisterCallback<ClickEvent>(_ => { GameState.Instance?.DevForceTier(1); RefreshTelemetryAndClock(); });
            Root.Q<Button>("btn-dev-t2")?.RegisterCallback<ClickEvent>(_ => { GameState.Instance?.DevForceTier(2); RefreshTelemetryAndClock(); });
            Root.Q<Button>("btn-dev-t3")?.RegisterCallback<ClickEvent>(_ => { GameState.Instance?.DevForceTier(3); RefreshTelemetryAndClock(); });
            Root.Q<Button>("btn-dev-t4")?.RegisterCallback<ClickEvent>(_ => { GameState.Instance?.DevForceTier(4); RefreshTelemetryAndClock(); });
            Root.Q<Button>("btn-dev-t5")?.RegisterCallback<ClickEvent>(_ => { GameState.Instance?.DevForceTier(5); RefreshTelemetryAndClock(); });
            Root.Q<Button>("btn-dev-spawn-boss")?.RegisterCallback<ClickEvent>(_ =>
            {
                if (_autoGearForBoss) GameState.Instance?.DevEquipTierLoadout(5);
                TeleportPlayer(new Vector3(0f, 0.2f, -4.6f));
                PlayerVitals.Instance?.RefillFull();
                SetOpen(false);
                GameState.Instance?.DevTriggerFinalBoss();
            });
            Root.Q<Button>("btn-dev-boss-phase")?.RegisterCallback<ClickEvent>(_ =>
            {
                WorldSpawner.Instance?.ActiveFinalBoss?.DevAdvancePhase();
                RefreshTelemetryAndClock();
            });
            Root.Q<Button>("btn-dev-slay-boss")?.RegisterCallback<ClickEvent>(_ =>
            {
                SetOpen(false);
                var boss = WorldSpawner.Instance?.ActiveFinalBoss;
                if (boss != null && boss.IsAlive)
                    boss.ApplyHit(boss.MaxHp * 2.0, true, Vector3.forward);
                else
                {
                    WorldSpawner.Instance?.StartBossSplitCascade(FinalBossBoar.CampSiegeAnchor);
                }
            });
            Root.Q<Button>("btn-dev-dmg-player")?.RegisterCallback<ClickEvent>(_ =>
            {
                var v = PlayerVitals.Instance;
                if (v != null) v.TakeDamage(v.MaxHealth * 0.35, 6, Vector3.back, "Dev Test", bypassIframes: true);
            });
            Root.Q<Button>("btn-dev-collapse")?.RegisterCallback<ClickEvent>(_ =>
            {
                SetOpen(false);
                PlayerVitals.Instance?.TriggerCollapse();
            });
            _btnSplitK?.RegisterCallback<ClickEvent>(_ =>
            {
                WorldSpawner.SplitHordeFactor = WorldSpawner.SplitHordeFactor == 5 ? 4 : (WorldSpawner.SplitHordeFactor == 4 ? 3 : 5);
                SyncFromWorld();
            });
            Root.Q<Button>("btn-dev-intro-cin")?.RegisterCallback<ClickEvent>(_ =>
            {
                SetOpen(false);
                CinematicDirector.Instance?.PlayIntroCinematic();
            });
            Root.Q<Button>("btn-dev-griefer-fight")?.RegisterCallback<ClickEvent>(_ =>
            {
                if (_autoGearForBoss) GameState.Instance?.DevEquipTierLoadout(5);
                PlayerVitals.Instance?.RefillFull();
                SetOpen(false);
                CinematicDirector.Instance?.PlayGrieferIntroCinematic();
            });
            Root.Q<Button>("btn-dev-griefer-phase")?.RegisterCallback<ClickEvent>(_ =>
            {
                GrieferFinalBoss.ActiveInstance?.DevAdvancePhase();
                RefreshTelemetryAndClock();
            });
            Root.Q<Button>("btn-dev-outro-cin")?.RegisterCallback<ClickEvent>(_ =>
            {
                SetOpen(false);
                CinematicDirector.Instance?.PlayOutroCinematic();
            });
            for (int i = 0; i < WorldBossCatalog.AllBosses.Length; i++)
            {
                int idx = i;
                Root.Q<Button>($"btn-tp-wb{idx + 1}")?.RegisterCallback<ClickEvent>(_ => JumpToWorldBoss(idx));
            }
        }

        private void JumpToWorldBoss(int bossIndex)
        {
            if (bossIndex < 0 || bossIndex >= WorldBossCatalog.AllBosses.Length) return;
            var def = WorldBossCatalog.AllBosses[bossIndex];
            var st = GameState.Instance;

            // If this boss was already slain, respawn world bosses so you can immediately re-test it!
            if (st != null && st.IsWorldBossDefeated(def.Id))
                st.DevResetWorldBosses();

            // Optionally equip a balanced Tier-matched kit so the fight feels authentic right away
            if (_autoGearForBoss && st != null)
                st.DevEquipTierLoadout(def.Tier);

            Vector3 arrivePos = def.WorldPosition + new Vector3(0f, 0.2f, -15f);
            TeleportPlayer(arrivePos);
            _cachedPlayer?.FaceToward(def.WorldPosition);
            PlayerVitals.Instance?.RefillFull();
            SetOpen(false);

            GameEvents.RaiseFloatingText(
                arrivePos + Vector3.up * 2.2f,
                $"BOSS {def.Tier}: {def.DisplayName} AHEAD!",
                def.AuraColor,
                true);
        }

        private void AddLevels(int delta)
        {
            if (GameState.Instance == null) return;
            GameState.Instance.DevSetLevel(GameState.Instance.Level + delta);
            RefreshTelemetryAndClock();
        }

        private static void ClearNearbyBoars(float radius)
        {
            Vector3 p = WorldSpawner.PlayerTransform != null ? WorldSpawner.PlayerTransform.position : Vector3.zero;
            float rSq = radius * radius;
            foreach (var b in FindObjectsByType<BoarEntity>())
            {
                if (!b.IsAlive) continue;
                Vector3 d = b.transform.position - p;
                if (d.x * d.x + d.z * d.z <= rSq)
                    b.ApplyHit(System.Math.Max(999999.0, b.MaxHp * 2.0), false, Vector3.forward);
            }
        }

        private void ApplyPresetTime(float hours)
        {
            if (DayNightController.Instance == null) return;
            DayNightController.Instance.SetTimeOfDay(hours);
            SyncFromWorld();
        }

        private static void GrantAllResources(double amount)
        {
            var state = GameState.Instance;
            if (state == null) return;
            state.AddResource(ResourceType.Meat, amount);
            state.AddResource(ResourceType.Wood, amount);
            state.AddResource(ResourceType.Stone, amount);
        }

        private void TeleportPlayer(Vector3 target)
        {
            if (_cachedPlayer == null) _cachedPlayer = FindAnyObjectByType<ThirdPersonController>();
            _cachedPlayer?.TeleportTo(target);
        }

        private void SyncFromWorld()
        {
            _syncing = true;
            var dn = DayNightController.Instance;
            if (dn != null)
            {
                if (_tglAutoCycle != null) _tglAutoCycle.value = dn.AutoCycle;
                if (_valClock != null) _valClock.text = dn.FormatClock();
                if (_sldTime != null) _sldTime.value = dn.TimeOfDay;
                if (_valTime != null) _valTime.text = $"{dn.TimeOfDay:0.0}h";
                if (_sldCycleSpeed != null) _sldCycleSpeed.value = dn.CycleSpeedMultiplier;
                if (_valCycleSpeed != null) _valCycleSpeed.text = $"{dn.CycleSpeedMultiplier:0.0}x";
                if (_sldSun != null) _sldSun.value = dn.SunIntensityMultiplier;
                if (_valSun != null) _valSun.text = $"{dn.SunIntensityMultiplier:0.00}x";
                if (_sldFog != null) _sldFog.value = dn.FogDensityMultiplier;
                if (_valFog != null) _valFog.text = $"{dn.FogDensityMultiplier:0.00}x";
                if (_sldExposure != null) _sldExposure.value = dn.ExposureOffset;
                if (_valExposure != null) _valExposure.text = $"{dn.ExposureOffset:0.00}";
                if (_sldShadow != null) _sldShadow.value = dn.ShadowStrength;
                if (_valShadow != null) _valShadow.text = $"{dn.ShadowStrength:0.00}";
            }

            if (_tglGodMode != null) _tglGodMode.value = StatCalculator.DevGodMode;
            if (_tglStamina != null) _tglStamina.value = PlayerVitals.DevInfiniteStamina;
            if (_tglBossGear != null) _tglBossGear.value = _autoGearForBoss;
            if (_btnSplitK != null) _btnSplitK.text = $"Split K: {WorldSpawner.SplitHordeFactor}";
            if (_tglZeroCd != null) _tglZeroCd.value = StatCalculator.DevZeroRecallCooldown;
            if (_sldDmg != null) _sldDmg.value = StatCalculator.DevDamageMultiplier;
            if (_valDmg != null) _valDmg.text = $"{StatCalculator.DevDamageMultiplier:0.0}x";
            if (_sldSwing != null) _sldSwing.value = StatCalculator.DevSwingSpeedMultiplier;
            if (_valSwing != null) _valSwing.text = $"{StatCalculator.DevSwingSpeedMultiplier:0.0}x";
            if (_sldYield != null) _sldYield.value = StatCalculator.DevYieldMultiplier;
            if (_valYield != null) _valYield.text = $"{StatCalculator.DevYieldMultiplier:0.0}x";
            if (_sldSpeed != null) _sldSpeed.value = ThirdPersonController.DevMoveSpeedMultiplier;
            if (_valSpeed != null) _valSpeed.text = $"{ThirdPersonController.DevMoveSpeedMultiplier:0.0}x";
            if (_sldTimeScale != null) _sldTimeScale.value = Time.timeScale;
            if (_valTimeScale != null) _valTimeScale.text = $"{Time.timeScale:0.00}x";
            if (_btnCarryOvr != null) _btnCarryOvr.text = StatCalculator.DevCarryOverride > 0 ? $"Carry: {StatCalculator.DevCarryOverride}" : "Carry: Auto";
            if (_btnCritOvr != null) _btnCritOvr.text = StatCalculator.DevCritChanceOverride >= 0f ? $"Crit: {Mathf.RoundToInt(StatCalculator.DevCritChanceOverride * 100f)}%" : "Crit: Auto";
            _syncing = false;
        }

        private void RefreshTelemetryAndClock()
        {
            float fps = 1f / Mathf.Max(0.0001f, Time.smoothDeltaTime);
            Vector3 pPos = WorldSpawner.PlayerTransform != null ? WorldSpawner.PlayerTransform.position : Vector3.zero;
            var sp = WorldSpawner.Instance;
            Vector2Int chunk = sp != null ? sp.CurrentPlayerChunk : Vector2Int.zero;

            int drops = WorldDropManager.ActiveCarcasses.Count + WorldDropManager.ActiveResources.Count;
            if (_lblTelemetry != null)
                _lblTelemetry.text = $"FPS: {fps:0}  ·  Pos: ({pPos.x:0}, {pPos.z:0})  ·  Drops: {drops}";

            var st = GameState.Instance;
            if (_lblBoars != null && sp != null)
            {
                long physDone = st != null ? st.DefeatedBoarCount : 0L;
                var tier = BoarEvolution.GetCurrentTier(physDone);
                _lblBoars.text = $"Left: {sp.BoarsRemaining:N0} · T{tier.TierIndex} ({tier.CreditPerKill}x) · Phys: {physDone:N0}/1M";
            }

            if (_lblChar != null && st != null)
                _lblChar.text = $"Level {st.Level}  ·  Unspent AP: {st.UnspentAbilityPoints}  ·  Dmg: {BigNum.Format(StatCalculator.GetBaseDamage(st))}";

            var dn = DayNightController.Instance;
            if (dn != null && dn.AutoCycle)
            {
                _syncing = true;
                if (_valClock != null) _valClock.text = dn.FormatClock();
                if (_sldTime != null) _sldTime.value = dn.TimeOfDay;
                if (_valTime != null) _valTime.text = $"{dn.TimeOfDay:0.0}h";
                _syncing = false;
            }
        }

        private void SyncVisibility()
        {
            if (_drawerRoot != null) _drawerRoot.EnableInClassList("hidden", !IsOpen);
        }
    }
}
