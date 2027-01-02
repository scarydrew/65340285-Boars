using Incremental.Core;
using Incremental.Player;
using Incremental.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Incremental.UI
{
    /// <summary>
    /// Interactive [M] Elwynn Frontier World Map:
    /// - Procedural 256x256 terrain elevation + cleared-frontier texture at 3 zoom levels (500m / 2.4km / 23km)
    /// - Live ★ Starter Camp beacon, rotating ▲ Player arrow, coordinates, camp bearing, permanent clear counters,
    ///   and a one-click [H] Recall to Camp button!
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class WorldMapController : MonoBehaviour
    {
        private PanelRenderer _panelRenderer;
        private int _uiVersion = -1;

        public VisualElement Root { get; private set; }
        public bool IsOpen { get; private set; }

        private VisualElement _overlay;
        private VisualElement _mapTexElem;
        private VisualElement _markerCamp;
        private VisualElement _markerPlayer;
        private VisualElement _markerTrackedBoar;
        private VisualElement _markerDeathLoot;
        private readonly VisualElement[] _worldBossMarkers = new VisualElement[5];
        private readonly Label[] _worldBossIcons = new Label[5];
        private readonly Label[] _worldBossLabels = new Label[5];

        private Button _btnZoomCamp;
        private Button _btnZoomForest;
        private Button _btnZoomWorld;
        private Button _btnRecall;

        private Label _lblPos;
        private Label _lblCampDist;
        private Label _lblChunk;
        private Label _lblBoars;
        private Label _lblTrees;
        private Label _lblRocks;
        private Label _lblRecallHint;

        private Texture2D _mapTexture;
        private Color32[] _pixels;
        private const int TexRes = 256;
        private const float MapFramePx = 500f;

        // 0 = Camp 500m radius, 1 = Forest 2400m radius, 2 = Full Realm 11,580m radius
        private int _zoomMode;
        private float _refreshTimer;

        private void Awake()
        {
            _panelRenderer = GetComponent<PanelRenderer>();
        }

        private void OnEnable()
        {
            _panelRenderer.RegisterUIReloadCallback(OnUIReload);
            GameEvents.OnMenuStateChanged += HandleMenuStateChanged;
        }

        private void OnDisable()
        {
            if (_panelRenderer != null)
                _panelRenderer.UnregisterUIReloadCallback(OnUIReload);
            GameEvents.OnMenuStateChanged -= HandleMenuStateChanged;
        }

        private void OnDestroy()
        {
            if (_mapTexture != null)
            {
                Destroy(_mapTexture);
                _mapTexture = null;
            }
        }

        private void OnUIReload(PanelRenderer renderer, VisualElement rootElement, int version)
        {
            if (version == _uiVersion && Root != null) return;
            _uiVersion = version;
            Root = rootElement;
            if (Root == null) return;

            _overlay       = Root.Q<VisualElement>("map-overlay");
            _mapTexElem    = Root.Q<VisualElement>("map-texture");
            _markerCamp    = Root.Q<VisualElement>("marker-camp");
            _markerPlayer  = Root.Q<VisualElement>("marker-player");
            _markerTrackedBoar = Root.Q<VisualElement>("marker-tracked-boar");
            _markerDeathLoot   = Root.Q<VisualElement>("marker-death-loot");
            for (int i = 0; i < 5; i++)
            {
                _worldBossMarkers[i] = Root.Q<VisualElement>($"marker-wb-{i}");
                _worldBossIcons[i]   = Root.Q<Label>($"marker-wb-icon-{i}");
                _worldBossLabels[i]  = Root.Q<Label>($"marker-wb-lbl-{i}");
            }

            _btnZoomCamp   = Root.Q<Button>("btn-zoom-camp");
            _btnZoomForest = Root.Q<Button>("btn-zoom-forest");
            _btnZoomWorld  = Root.Q<Button>("btn-zoom-world");
            _btnRecall     = Root.Q<Button>("btn-map-recall");

            _lblPos        = Root.Q<Label>("lbl-map-pos");
            _lblCampDist   = Root.Q<Label>("lbl-map-campdist");
            _lblChunk      = Root.Q<Label>("lbl-map-chunk");
            _lblBoars      = Root.Q<Label>("lbl-map-boars");
            _lblTrees      = Root.Q<Label>("lbl-map-trees");
            _lblRocks      = Root.Q<Label>("lbl-map-rocks");
            _lblRecallHint = Root.Q<Label>("lbl-map-recall-hint");

            _btnZoomCamp?.RegisterCallback<ClickEvent>(_ => SetZoomMode(0));
            _btnZoomForest?.RegisterCallback<ClickEvent>(_ => SetZoomMode(1));
            _btnZoomWorld?.RegisterCallback<ClickEvent>(_ => SetZoomMode(2));
            Root.Q<Button>("btn-map-close")?.RegisterCallback<ClickEvent>(_ =>
            {
                GameEvents.RaiseUiClick();
                GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
            });

            _btnRecall?.RegisterCallback<ClickEvent>(_ =>
            {
                GameEvents.RaiseUiClick();
                if (PlayerCombatGatherer.Instance != null && PlayerCombatGatherer.Instance.TryTriggerCampRecall())
                    GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
                else
                    RefreshSidebar();
            });

            EnsureTexture();
            SyncVisibility();
        }

        private void Update()
        {
            if (!IsOpen) return;
            _refreshTimer += Time.unscaledDeltaTime;
            if (_refreshTimer >= 0.25f)
            {
                _refreshTimer = 0f;
                RefreshMarkersAndSidebar();
            }
        }

        private void HandleMenuStateChanged(ActiveMenu menu)
        {
            IsOpen = menu == ActiveMenu.WorldMap;
            SyncVisibility();
            if (IsOpen)
            {
                RebuildMapTexture();
                RefreshMarkersAndSidebar();
            }
        }

        private void SetZoomMode(int mode)
        {
            GameEvents.RaiseUiClick();
            _zoomMode = Mathf.Clamp(mode, 0, 2);
            _btnZoomCamp?.EnableInClassList("zoom-active", _zoomMode == 0);
            _btnZoomForest?.EnableInClassList("zoom-active", _zoomMode == 1);
            _btnZoomWorld?.EnableInClassList("zoom-active", _zoomMode == 2);
            RebuildMapTexture();
            RefreshMarkersAndSidebar();
        }

        private float GetViewHalfExtentMeters() => _zoomMode switch
        {
            0 => 320f,
            1 => 760f,
            _ => WorldSpawner.WorldHalfExtent
        };

        private Vector2 GetViewCenterWorld()
        {
            if (_zoomMode == 2) return Vector2.zero;
            Vector3 p = WorldSpawner.PlayerTransform != null ? WorldSpawner.PlayerTransform.position : Vector3.zero;
            // For Camp zoom when near camp, keep centered on camp so clearing looks grounded; otherwise follow player
            if (_zoomMode == 0 && new Vector2(p.x, p.z).magnitude < 240f)
                return Vector2.zero;
            return new Vector2(p.x, p.z);
        }

        private void EnsureTexture()
        {
            if (_mapTexture == null)
            {
                _mapTexture = new Texture2D(TexRes, TexRes, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                _pixels = new Color32[TexRes * TexRes];
            }
            if (_mapTexElem != null)
                _mapTexElem.style.backgroundImage = new StyleBackground(_mapTexture);
        }

        public void RebuildMapTexture()
        {
            EnsureTexture();
            var state = GameState.Instance;
            Vector2 center = GetViewCenterWorld();
            float half = GetViewHalfExtentMeters();

            Color lowGrass  = new Color(0.16f, 0.36f, 0.19f);
            Color midForest = new Color(0.24f, 0.48f, 0.22f);
            Color highGold  = new Color(0.46f, 0.58f, 0.27f);
            Color campDirt  = new Color(0.76f, 0.62f, 0.36f);
            Color cleared   = new Color(0.78f, 0.70f, 0.34f);

            for (int py = 0; py < TexRes; py++)
            {
                float vz = (py / (float)(TexRes - 1)) * 2f - 1f; // +Z is North (top of texture!)
                float wz = center.y + vz * half;
                int cz = Mathf.RoundToInt(wz / WorldSpawner.ChunkSize);

                for (int px = 0; px < TexRes; px++)
                {
                    float vx = (px / (float)(TexRes - 1)) * 2f - 1f;
                    float wx = center.x + vx * half;
                    int cx = Mathf.RoundToInt(wx / WorldSpawner.ChunkSize);

                    float h = WorldHeightField.SampleNormalized(wx, wz);
                    Color c = h < 0.5f
                        ? Color.Lerp(lowGrass, midForest, h * 2f)
                        : Color.Lerp(midForest, highGold, (h - 0.5f) * 2f);

                    // Subtle contour rings
                    float contour = Mathf.Abs(((h * 12f) % 1f) - 0.5f);
                    if (contour < 0.035f) c *= 0.90f;

                    // Subtle chunk grid lines on zoomed-in modes
                    if (_zoomMode <= 1)
                    {
                        float gx = Mathf.Abs(((wx + 20f) % WorldSpawner.ChunkSize + WorldSpawner.ChunkSize) % WorldSpawner.ChunkSize);
                        float gz = Mathf.Abs(((wz + 20f) % WorldSpawner.ChunkSize + WorldSpawner.ChunkSize) % WorldSpawner.ChunkSize);
                        if (gx < (half * 0.004f) || gz < (half * 0.004f))
                            c = Color.Lerp(c, Color.black, 0.12f);
                    }

                    // Highlight cleared chunks in bright sunlit meadow gold!
                    if (state != null && WorldSpawner.IsValidChunk(cx, cz))
                    {
                        int chunkIdx = WorldSpawner.ChunkCoordToIndex(cx, cz);
                        if (state.IsChunkClearedAny(chunkIdx))
                            c = Color.Lerp(c, cleared, 0.52f);
                    }

                    // Starter Camp clearing at (0, 0)
                    float distCampSq = wx * wx + wz * wz;
                    float campRad = Mathf.Max(22f, half * 0.025f);
                    if (distCampSq < campRad * campRad)
                        c = Color.Lerp(c, campDirt, 0.85f);

                    // Out-of-bounds world border dim
                    if (Mathf.Abs(wx) > WorldSpawner.WorldHalfExtent || Mathf.Abs(wz) > WorldSpawner.WorldHalfExtent)
                        c = new Color(0.08f, 0.10f, 0.13f);

                    _pixels[py * TexRes + px] = (Color32)c;
                }
            }

            _mapTexture.SetPixels32(_pixels);
            _mapTexture.Apply(false);
        }

        private void RefreshMarkersAndSidebar()
        {
            Vector2 center = GetViewCenterWorld();
            float half = GetViewHalfExtentMeters();

            // Position ★ Starter Camp at (0, 0)
            PositionWorldMarker(_markerCamp, 0f, 0f, center, half);

            // Position & rotate ▲ Player marker
            Transform pt = WorldSpawner.PlayerTransform;
            Vector3 pPos = pt != null ? pt.position : Vector3.zero;
            PositionWorldMarker(_markerPlayer, pPos.x, pPos.z, center, half);
            if (_markerPlayer != null && pt != null)
                _markerPlayer.style.rotate = new StyleRotate(new Rotate(new Angle(pt.eulerAngles.y, AngleUnit.Degree)));

            // Show ♦ Tracked Nearest Boar marker when [G] Boar-Sense Horn is active!
            var tracker = BoarTrackerController.Instance;
            if (_markerTrackedBoar != null)
            {
                bool active = tracker != null && tracker.IsTracking;
                _markerTrackedBoar.EnableInClassList("hidden", !active);
                if (active)
                    PositionWorldMarker(_markerTrackedBoar, tracker.TrackedWorldPos.x, tracker.TrackedWorldPos.z, center, half);
            }

            // Show ☠ Death Loot marker whenever the player has an unrecovered dropped pack!
            var deathPile = DeathLootPile.ActivePile;
            if (_markerDeathLoot != null)
            {
                bool hasPile = deathPile != null && deathPile.IsInteractAvailable;
                _markerDeathLoot.EnableInClassList("hidden", !hasPile);
                if (hasPile)
                    PositionWorldMarker(_markerDeathLoot, deathPile.transform.position.x, deathPile.transform.position.z, center, half);
            }

            // Position revealed or defeated Frontier World Bosses (T1..T5)
            // Players can still stumble upon unrevealed bosses in the world, while Derrick Hartman reveals & marks them!
            var bosses = Incremental.Progression.WorldBossCatalog.AllBosses;
            var state = GameState.Instance;
            for (int i = 0; i < bosses.Length && i < _worldBossMarkers.Length; i++)
            {
                if (_worldBossMarkers[i] == null) continue;
                bool slain = state != null && state.IsWorldBossDefeated(bosses[i].Id);
                bool revealed = state != null && state.IsWorldBossRevealed(bosses[i].Tier);
                bool showMarker = slain || revealed;
                _worldBossMarkers[i].EnableInClassList("hidden", !showMarker);
                if (!showMarker) continue;

                PositionWorldMarker(_worldBossMarkers[i], bosses[i].WorldPosition.x, bosses[i].WorldPosition.z, center, half);
                if (_worldBossIcons[i] != null)
                    _worldBossIcons[i].text = slain ? "✓" : "⚔";
                if (_worldBossLabels[i] != null)
                    _worldBossLabels[i].text = slain ? $"T{bosses[i].Tier} SLAIN" : $"T{bosses[i].Tier} {bosses[i].CreatureKey.ToUpperInvariant()}";
            }

            RefreshSidebar();
        }

        private static void PositionWorldMarker(VisualElement marker, float wx, float wz, Vector2 center, float half)
        {
            if (marker == null) return;
            float nx = (wx - center.x) / half; // -1..+1
            float nz = (wz - center.y) / half; // -1..+1 (+Z is North -> top of UI is y=0!)
            bool inBounds = Mathf.Abs(nx) <= 1.02f && Mathf.Abs(nz) <= 1.02f;
            marker.style.display = inBounds ? DisplayStyle.Flex : DisplayStyle.None;
            if (!inBounds) return;

            float uiX = (nx * 0.5f + 0.5f) * MapFramePx;
            float uiY = (0.5f - nz * 0.5f) * MapFramePx;
            marker.style.left = uiX;
            marker.style.top = uiY;
        }

        private void RefreshSidebar()
        {
            Vector3 pPos = WorldSpawner.PlayerTransform != null ? WorldSpawner.PlayerTransform.position : Vector3.zero;
            Vector2 toCamp = new Vector2(-pPos.x, -pPos.z);
            float dist = toCamp.magnitude;
            string bearing = dist < 12f ? "HERE" : HUDController.DegreesToCardinal(Mathf.Atan2(toCamp.x, toCamp.y) * Mathf.Rad2Deg);

            if (_lblPos != null) _lblPos.text = $"Coords: ({pPos.x:0}, {pPos.z:0})";
            if (_lblCampDist != null)
            {
                string dStr = dist >= 1000f ? $"{dist / 1000f:0.00} km" : $"{Mathf.RoundToInt(dist)}m";
                _lblCampDist.text = dist < 16f ? "Camp: Inside Starter Camp" : $"Camp: {dStr} {bearing}";
            }

            if (_lblChunk != null && WorldSpawner.Instance != null)
            {
                var c = WorldSpawner.Instance.CurrentPlayerChunk;
                _lblChunk.text = $"Chunk: ({c.x}, {c.y})";
            }

            var state = GameState.Instance;
            if (state != null)
            {
                var tier = Incremental.Progression.BoarEvolution.GetCurrentTier(state.DefeatedBoarCount);
                if (_lblBoars != null) _lblBoars.text = $"Boars Slain: {state.BoarsSlain:N0} / {WorldSpawner.ExactTargetBoars:N0} (Tier {tier.TierIndex}: {tier.CreditPerKill}x)";
                if (_lblTrees != null) _lblTrees.text = $"Trees Felled: {state.TreesChopped:N0}";
                if (_lblRocks != null) _lblRocks.text = $"Rocks Smashed: {state.StonesSmashed:N0}";
            }

            bool unlocked = StatCalculator.HasCampRecallUnlocked(state);
            float cd = PlayerCombatGatherer.Instance != null ? PlayerCombatGatherer.Instance.RecallCooldownRemaining : 0f;
            if (_btnRecall != null)
            {
                _btnRecall.SetEnabled(unlocked && cd <= 0.1f);
                _btnRecall.text = !unlocked
                    ? "Recall Locked (Camp Tent)"
                    : (cd > 0.1f ? $"Recall Ready in {Mathf.CeilToInt(cd)}s" : "Recall to Starter Camp [H]");
            }
            if (_lblRecallHint != null)
            {
                float maxCd = StatCalculator.GetCampRecallCooldown(state);
                _lblRecallHint.text = unlocked
                    ? $"Wayfarer's Hearthstone active ({Mathf.RoundToInt(maxCd)}s cooldown)."
                    : "Build Wayfarer's Hearthstone in the Camp Tent to fast-travel home!";
            }
        }

        private void SyncVisibility()
        {
            if (_overlay != null)
                _overlay.EnableInClassList("hidden", !IsOpen);
        }
    }
}
