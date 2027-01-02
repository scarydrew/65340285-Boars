using System;
using System.Collections;
using Incremental.Core;
using Incremental.Feel;
using Incremental.Player;
using Unity.Cinemachine;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Incremental.World
{
    /// <summary>
    /// Directs all fully-voiced Cinematics & sleek movie-style Subtitles (respecting GameSettings.SubtitlesEnabled):
    /// 1. Opening Cinematic: Extended peaceful town stroll -> Jerry Jankins (Stylized Warrior 04) one-shot ->
    ///    fade to black -> articulated stand-up -> Derrick Hartman (Stylized Warrior 06) pulls out paper -> "65,340,285."
    /// 2. Ascension & Jerry Jankins Confrontation Cinematic (after defeating Final Boar Boss + splits):
    ///    Player grows slightly & ignites golden-fiery Champion Aura -> "I'm finally powerful enough!" ->
    ///    Jerry Jankins storms into camp & swings -> metallic clang + sparks -> Player laughs -> 3-Phase Boss Battle 2 Loop fight!
    /// 3. Ending Cinematic (after defeating Jerry Jankins):
    ///    "I've finally defeated him and cleared all the boars. What do I do now?" -> "Now you can finally play the game." -> Victory Modal!
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class CinematicDirector : MonoBehaviour
    {
        public static CinematicDirector Instance { get; private set; }

        [Header("Scene Actor References")]
        public TownNpcController townNpc;
        public GameObject grieferRoot;
        public Animator grieferAnimator;
        public GrieferFinalBoss grieferBoss;
        public Transform playerTransform;

        [Header("Voiced AI Dialogue Clips (Assets/Audio/VO)")]
        public AudioClip[] introVoiceClips;   // [0]=P1, [1]=Hartman1, [2]=P2, [3]=Hartman "Yes.", [4]=Hartman "65,340,285."
        public AudioClip[] ascendVoiceClips;  // [0]="I'm finally powerful enough!", [1]=Hero laugh
        public AudioClip[] outroVoiceClips;   // [0]=Player outro, [1]=Hartman outro

        public bool IsPlayingCinematic { get; private set; }
        public bool IsNpcDialogueOpen { get; private set; }
        public bool IsPlayerAscended { get; private set; }

        private Camera _mainCam;
        private CinemachineBrain _cmBrain;
        private CinemachineCamera _playerVcam;
        private CinemachineOrbitalFollow _playerOrbital;
        private ThirdPersonController _tpc;
        private PlayerProceduralAnim _playerAnim;
        private ProceduralAudio _audio;

        // Sleek movie-style overlay (NO giant dialogue box during cinematics!)
        private Canvas _overlayCanvas;
        private Image _fadeCurtain;
        private Image _redFlash;
        private Image _goldFlash;
        private RectTransform _topBar;
        private RectTransform _bottomBar;
        private GameObject _subtitleWrap;
        private Text _subtitleText;
        private Text _skipHintText;

        // Interactive Town NPC Talk Panel (only for non-voiced casual chat in town)
        private GameObject _npcPanel;
        private Text _npcSpeakerText;
        private Text _npcBodyText;
        private Text _npcSubText;

        private Coroutine _activeRoutine;
        private Coroutine _ambientSubRoutine;
        private bool _skipRequested;
        private bool _advanceRequested;
        private Action _pendingOutroCallback;
        private AudioSource _voSource;
        private GameObject _championAuraRoot;
        private VoiceLipSyncAnimator _playerLipSync;

        private static readonly int HashGrieferIdle    = Animator.StringToHash("Idle");
        private static readonly int HashGrieferWalk    = Animator.StringToHash("Walk");
        private static readonly int HashGrieferRun     = Animator.StringToHash("Run");
        private static readonly int HashGrieferAttack1 = Animator.StringToHash("Attack1");

        private static readonly int HashPlayerIdle = Animator.StringToHash("Idle");
        private static readonly int HashPlayerWalk = Animator.StringToHash("Walk");
        private static readonly int HashPlayerJump = Animator.StringToHash("Jump");

        private readonly (bool isHero, string speaker, string line, bool pullPaper)[] _introLines =
        {
            (true,  "YOU",             "That guy's way too powerful! I can't even play the game. He's just gonna keep killing me.", false),
            (false, "DERRICK HARTMAN", "There might be one way. If you just stay in the forest killing boars, you can get strong enough to defeat him.", false),
            (true,  "YOU",             "Boars?! But they hardly give any experience! Do you know how many boars I would have to kill to get that strong?!", false),
            (false, "DERRICK HARTMAN", "Yes.", true),
            (false, "DERRICK HARTMAN", "Sixty-five million, three hundred forty thousand, two hundred and eighty-five.", true)
        };

        private readonly (bool isHero, string speaker, string line)[] _outroLines =
        {
            (true,  "YOU",             "I've finally done it. I've taken out the Lifeless One, defeated him, and all the boars are gone. What do I do now?"),
            (false, "DERRICK HARTMAN", "What do you mean? Now you can finally play the game.")
        };

        private void Awake()
        {
            Instance = this;
            _voSource = gameObject.AddComponent<AudioSource>();
            _voSource.spatialBlend = 0f;
            _voSource.playOnAwake = false;
            BuildOverlayUI();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            CacheSceneRefs();
            if (grieferRoot != null)
                grieferRoot.SetActive(false);
            HideAllOverlay();
        }

        private void CacheSceneRefs()
        {
            if (_mainCam == null) _mainCam = Camera.main;
            if (_cmBrain == null && _mainCam != null) _cmBrain = _mainCam.GetComponent<CinemachineBrain>();
            if (_playerVcam == null) _playerVcam = FindAnyObjectByType<CinemachineCamera>();
            if (_playerOrbital == null) _playerOrbital = FindAnyObjectByType<CinemachineOrbitalFollow>();
            if (_tpc == null) _tpc = FindAnyObjectByType<ThirdPersonController>();
            if (playerTransform == null && _tpc != null) playerTransform = _tpc.transform;
            if (_playerAnim == null && _tpc != null) _playerAnim = _tpc.GetComponent<PlayerProceduralAnim>();
            if (_playerLipSync == null && playerTransform != null)
                _playerLipSync = playerTransform.GetComponent<VoiceLipSyncAnimator>() ?? playerTransform.gameObject.AddComponent<VoiceLipSyncAnimator>();
            if (townNpc == null) townNpc = FindAnyObjectByType<TownNpcController>();
            if (grieferBoss == null && grieferRoot != null) grieferBoss = grieferRoot.GetComponent<GrieferFinalBoss>();
            if (_audio == null) _audio = FindAnyObjectByType<ProceduralAudio>();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (IsPlayingCinematic)
            {
                if (kb != null && kb.escapeKey.wasPressedThisFrame)
                    _skipRequested = true;

                if ((kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)) ||
                    (mouse != null && mouse.leftButton.wasPressedThisFrame))
                    _advanceRequested = true;
                return;
            }

            if (IsNpcDialogueOpen)
            {
                if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                    CloseNpcConversation();
            }
        }

        // =========================================================================
        //  PUBLIC ENTRY POINTS
        // =========================================================================

        public void PlayIntroCinematic()
        {
            CacheSceneRefs();
            StopAnyActiveCinematic();
            CloseNpcConversation(restoreMenu: false);
            _activeRoutine = StartCoroutine(IntroCinematicRoutine());
        }

        public void PlayGrieferIntroCinematic()
        {
            CacheSceneRefs();
            StopAnyActiveCinematic();
            CloseNpcConversation(restoreMenu: false);
            _activeRoutine = StartCoroutine(GrieferAscensionCinematicRoutine());
        }

        public void PlayOutroCinematic(Action onCompleted = null)
        {
            CacheSceneRefs();
            StopAnyActiveCinematic();
            CloseNpcConversation(restoreMenu: false);
            _pendingOutroCallback = onCompleted;
            _activeRoutine = StartCoroutine(OutroCinematicRoutine());
        }

        /// <summary>
        /// Plays a voiced line in live gameplay with sleek movie-style subtitle (when SubtitlesEnabled is ON).
        /// Used by Derrick Hartman's Boss Intel briefings without locking the player in a dialog box!
        /// </summary>
        public void PlayAmbientVoSubtitle(string speaker, string text, AudioClip voClip, float fallbackSeconds = 5.5f)
        {
            if (IsPlayingCinematic) return;
            if (_ambientSubRoutine != null) StopCoroutine(_ambientSubRoutine);
            _ambientSubRoutine = StartCoroutine(AmbientVoRoutine(speaker, text, voClip, fallbackSeconds));
        }

        private IEnumerator AmbientVoRoutine(string speaker, string text, AudioClip voClip, float fallbackSeconds)
        {
            CacheSceneRefs();
            float dur = fallbackSeconds;
            if (voClip != null && _voSource != null)
            {
                _voSource.Stop();
                _voSource.clip = voClip;
                _voSource.volume = Mathf.Clamp01(GameSettings.MasterVolume * Mathf.Max(0.75f, GameSettings.SfxVolume));
                _voSource.Play();
                dur = Mathf.Max(2.5f, voClip.length + 0.45f);
            }

            // Live-gameplay facial lip-sync whenever Derrick Hartman (or the Hero) speaks!
            bool isHeroSpeaker = string.Equals(speaker, "YOU", StringComparison.OrdinalIgnoreCase);
            var activeLip = isHeroSpeaker ? _playerLipSync : townNpc?.GetLipSync();
            activeLip?.BeginSpeaking(voClip != null ? _voSource : null);

            if (GameSettings.SubtitlesEnabled)
                ShowCinemaSubtitle(speaker, text, showSkipHint: false);

            yield return new WaitForSeconds(dur);
            activeLip?.StopSpeaking();
            if (!IsPlayingCinematic)
                HideSubtitle();
            _ambientSubRoutine = null;
        }

        public void OpenNpcConversation(string speaker, string message, string subHint)
        {
            if (IsPlayingCinematic) return;
            IsNpcDialogueOpen = true;
            if (_npcSpeakerText != null) _npcSpeakerText.text = speaker;
            if (_npcBodyText != null) _npcBodyText.text = message;
            if (_npcSubText != null) _npcSubText.text = subHint;
            if (_npcPanel != null) _npcPanel.SetActive(true);
            GameEvents.RaiseMenuStateChanged(ActiveMenu.NpcDialogue);
        }

        public void CloseNpcConversation(bool restoreMenu = true)
        {
            if (!IsNpcDialogueOpen) return;
            IsNpcDialogueOpen = false;
            if (_npcPanel != null) _npcPanel.SetActive(false);
            if (restoreMenu)
                GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
        }

        private void StopAnyActiveCinematic()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }
            if (_ambientSubRoutine != null)
            {
                StopCoroutine(_ambientSubRoutine);
                _ambientSubRoutine = null;
            }
            if (_voSource != null && _voSource.isPlaying)
                _voSource.Stop();
            _playerLipSync?.StopSpeaking();
            townNpc?.GetLipSync()?.StopSpeaking();
            IsPlayingCinematic = false;
        }

        // =========================================================================
        //  1. OPENING CINEMATIC (EXTENDED TOWN STROLL -> JERRY JANKINS -> DERRICK HARTMAN)
        // =========================================================================

        private IEnumerator IntroCinematicRoutine()
        {
            IsPlayingCinematic = true;
            _skipRequested = false;
            _advanceRequested = false;

            GameEvents.RaiseMenuStateChanged(ActiveMenu.Cinematic);
            if (_cmBrain != null) _cmBrain.enabled = false;
            townNpc?.SetCinematicControl(true);
            townNpc?.SetPaperPropVisible(false);

            Transform bodyVisual = _playerAnim != null && _playerAnim.bodyRoot != null ? _playerAnim.bodyRoot : null;
            Quaternion savedBodyLocalRot = bodyVisual != null ? bodyVisual.localRotation : Quaternion.identity;
            Vector3 savedBodyLocalPos = bodyVisual != null ? bodyVisual.localPosition : Vector3.zero;

            SetFade(1f);
            SetRedFlash(0f);
            SetGoldFlash(0f);
            SetLetterbox(1f);
            HideSubtitle();

            // Extended winding town stroll waypoints around Starter Camp before Jerry Jankins arrives!
            Vector3[] strollWaypoints =
            {
                WorldSpawner.SampleGroundPosition(new Vector3(-7.2f, 0f, -4.8f)),
                WorldSpawner.SampleGroundPosition(new Vector3(-5.8f, 0f, -9.2f)),
                WorldSpawner.SampleGroundPosition(new Vector3(-2.6f, 0f, -10.4f)),
                WorldSpawner.SampleGroundPosition(new Vector3(-0.5f, 0f, -8.3f))
            };
            Vector3 strollEnd     = strollWaypoints[strollWaypoints.Length - 1];
            Vector3 grieferStart  = WorldSpawner.SampleGroundPosition(new Vector3(7.4f,  0f, -6.4f));
            Vector3 grieferStrike = WorldSpawner.SampleGroundPosition(new Vector3(1.1f,  0f, -8.1f));

            Vector3 npcPos        = townNpc != null
                ? WorldSpawner.SampleGroundPosition(townNpc.homePosition)
                : WorldSpawner.SampleGroundPosition(new Vector3(3.4f, 0f, 8.8f));
            Vector3 npcFrontDir   = townNpc != null ? (Quaternion.Euler(0f, townNpc.homeYawDeg, 0f) * Vector3.forward) : Vector3.back;
            npcFrontDir.y = 0f;
            if (npcFrontDir.sqrMagnitude < 0.01f) npcFrontDir = Vector3.back;
            npcFrontDir.Normalize();
            Vector3 wakePos       = WorldSpawner.SampleGroundPosition(npcPos + npcFrontDir * 4.3f);
            Vector3 talkHeroPos   = WorldSpawner.SampleGroundPosition(npcPos + npcFrontDir * 2.15f);

            PlacePlayer(strollWaypoints[0], strollWaypoints[1]);
            SetPlayerAnim(HashPlayerWalk, 0.05f);

            if (grieferRoot != null)
            {
                grieferRoot.SetActive(false);
                grieferRoot.transform.position = grieferStart;
            }
            if (townNpc != null)
            {
                townNpc.PlaceForCinematic(npcPos, wakePos);
                townNpc.PlayIdle();
            }

            // --- BEAT 1: Extended peaceful stroll through Starter Town (~5.6s) ---
            float beat1Dur = 5.6f;
            float t = 0f;
            float stepTimer = 0.18f;
            while (t < beat1Dur && !_skipRequested)
            {
                float dt = Time.deltaTime;
                t += dt;
                float u = Mathf.Clamp01(t / beat1Dur);
                SetFade(Mathf.Clamp01(1f - t / 0.90f));

                stepTimer -= dt;
                if (stepTimer <= 0f)
                {
                    stepTimer = 0.43f;
                    _audio?.PlayCinematicFootstepPublic(heavy: false);
                }

                Vector3 curPos = EvaluatePolyline(strollWaypoints, u, out Vector3 tangent);
                PlacePlayer(curPos, curPos + tangent);
                SetPlayerAnim(HashPlayerWalk, 0.08f);

                // Smooth sweeping camera orbiting gently around the strolling hero & cozy town
                float camAngle = Mathf.Lerp(-38f, 24f, u) * Mathf.Deg2Rad;
                Vector3 camOffset = new Vector3(Mathf.Sin(camAngle) * 4.4f, 1.95f + Mathf.Sin(u * Mathf.PI) * 0.35f, -Mathf.Cos(camAngle) * 4.4f);
                SetCameraPose(curPos + camOffset, curPos + Vector3.up * 1.28f, 44f);
                yield return null;
            }

            // --- BEAT 2: Jerry Jankins (Stylized Warrior 04) storms into camp (~2.0s) ---
            if (!_skipRequested)
            {
                SetFade(0f);
                SetPlayerAnim(HashPlayerIdle, 0.12f);
                PlacePlayer(strollEnd, grieferStart);

                if (grieferRoot != null)
                {
                    grieferRoot.SetActive(true);
                    grieferRoot.transform.position = grieferStart;
                    FaceTransform(grieferRoot.transform, strollEnd);
                    PlayGrieferAnim(HashGrieferRun, 0.05f);
                }
                _audio?.PlayCinematicVillainGruntPublic();

                float beat2Dur = 1.95f;
                t = 0f;
                float villainStepTimer = 0.10f;
                while (t < beat2Dur && !_skipRequested)
                {
                    float dt = Time.deltaTime;
                    t += dt;
                    float u = Ease.OutCubic(Mathf.Clamp01(t / beat2Dur));

                    villainStepTimer -= dt;
                    if (villainStepTimer <= 0f && u < 0.94f)
                    {
                        villainStepTimer = u > 0.72f ? 0.38f : 0.25f;
                        _audio?.PlayCinematicFootstepPublic(heavy: true);
                    }

                    if (grieferRoot != null)
                    {
                        Vector3 gPos = Vector3.Lerp(grieferStart, grieferStrike, u);
                        grieferRoot.transform.position = WorldSpawner.SampleGroundPosition(gPos);
                        FaceTransform(grieferRoot.transform, strollEnd);
                        if (u > 0.78f) PlayGrieferAnim(HashGrieferWalk, 0.12f);
                    }
                    PlacePlayer(strollEnd, grieferStrike);

                    Vector3 camPos = strollEnd + new Vector3(-2.3f, 1.45f, -2.5f);
                    Vector3 lookTarget = grieferRoot != null
                        ? Vector3.Lerp(strollEnd + Vector3.up * 1.1f, grieferRoot.transform.position + Vector3.up * 1.45f, 0.68f)
                        : grieferStrike + Vector3.up * 1.4f;
                    SetCameraPose(camPos, lookTarget, 42f);
                    yield return null;
                }
            }

            // --- BEAT 3: The Brutal One-Shot (~1.9s) ---
            if (!_skipRequested)
            {
                if (grieferRoot != null)
                {
                    grieferRoot.transform.position = grieferStrike;
                    FaceTransform(grieferRoot.transform, strollEnd);
                    PlayGrieferAnim(HashGrieferAttack1, 0.04f);
                }
                _audio?.PlayCinematicSwingWhooshPublic();

                yield return WaitInterruptible(0.32f);

                if (!_skipRequested)
                {
                    _audio?.PlayBossRoarPublic();
                    _audio?.PlayCinematicHeroGruntPublic(collapse: true);
                    _audio?.PlayDeathChoirPublic();
                    GameEvents.RaiseTargetHit(new HitEventData
                    {
                        Position = strollEnd + Vector3.up * 1.2f,
                        Kind = TargetKind.Boar,
                        Damage = 999999,
                        IsCrit = true,
                        IsKill = true
                    });
                    GameEvents.RaiseFloatingText(strollEnd + Vector3.up * 2.1f, "-999,999 CRIT!", new Color(1f, 0.18f, 0.18f), true);

                    float impactDur = 1.05f;
                    t = 0f;
                    while (t < impactDur && !_skipRequested)
                    {
                        t += Time.deltaTime;
                        float u = Mathf.Clamp01(t / impactDur);
                        SetRedFlash(Mathf.Clamp01(1f - u * 2.2f) * 0.56f);

                        if (bodyVisual != null)
                        {
                            float fallU = Ease.OutCubic(Mathf.Clamp01(u * 1.85f));
                            bodyVisual.localRotation = savedBodyLocalRot * Quaternion.Euler(-86f * fallU, 0f, 0f);
                            bodyVisual.localPosition = savedBodyLocalPos + new Vector3(0f, 0.18f * fallU, -0.45f * fallU);
                        }

                        float shake = Mathf.Max(0f, 1f - u * 2.8f) * 0.22f;
                        Vector3 jitter = new Vector3(Mathf.Sin(t * 75f), Mathf.Cos(t * 62f), 0f) * shake;
                        Vector3 camPos = strollEnd + new Vector3(-2.4f, 1.85f + u * 0.65f, -3.1f - u * 0.4f) + jitter;
                        SetCameraPose(camPos, strollEnd + Vector3.up * 0.55f, 45f);
                        yield return null;
                    }
                    SetRedFlash(0f);

                    // Dramatic slow top-down crane pan-out above the hero's fallen body + slow fade to black!
                    Vector3 craneStart = strollEnd + new Vector3(-2.4f, 2.50f, -3.5f);
                    Vector3 craneEnd   = strollEnd + new Vector3(-0.35f, 7.20f, -1.35f);
                    float craneDur = 2.75f;
                    t = 0f;
                    while (t < craneDur && !_skipRequested)
                    {
                        t += Time.deltaTime;
                        float u = Mathf.Clamp01(t / craneDur);
                        float easeU = u * u * (3f - 2f * u);
                        Vector3 camPos = Vector3.Lerp(craneStart, craneEnd, easeU);
                        SetCameraPose(camPos, strollEnd + Vector3.up * 0.22f, Mathf.Lerp(45f, 52f, easeU));

                        // Begin slow fade to black in the second half of the top-down crane pan-out
                        float fadeU = Mathf.Clamp01((u - 0.42f) / 0.58f);
                        SetFade(fadeU * fadeU);
                        yield return null;
                    }
                }
            }

            // --- BEAT 4: Hold Black -> Slow Fade In -> Articulated Kneeling Stand-Up -> Walk Up to Derrick Hartman ---
            if (!_skipRequested)
            {
                SetFade(1f);
                yield return WaitInterruptible(1.25f);
                if (grieferRoot != null) grieferRoot.SetActive(false);

                PlacePlayer(wakePos, npcPos);
                SetPlayerAnim(HashPlayerJump, 0.02f); // Natural crouched-knee posture for push-up rise!
                if (townNpc != null)
                {
                    townNpc.PlaceForCinematic(npcPos, wakePos);
                    townNpc.PlayIdle();
                }

                Vector3 wakeCamPos = wakePos + new Vector3(-2.45f, 1.55f, -2.85f);
                SetCameraPose(wakeCamPos, Vector3.Lerp(wakePos, npcPos, 0.35f) + Vector3.up * 0.9f, 44f);

                // Slow fade in on the hero crouched on the dirt before pushing himself back up
                float fadeInDur = 1.25f;
                t = 0f;
                while (t < fadeInDur && !_skipRequested)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / fadeInDur);
                    SetFade(1f - (u * u * (3f - 2f * u)));
                    if (bodyVisual != null)
                    {
                        bodyVisual.localPosition = savedBodyLocalPos + new Vector3(0f, -0.56f, 0f);
                        bodyVisual.localRotation = savedBodyLocalRot * Quaternion.Euler(54f, 0f, 0f);
                    }
                    SetCameraPose(wakeCamPos, Vector3.Lerp(wakePos, npcPos, 0.35f) + Vector3.up * 0.85f, 44f);
                    yield return null;
                }
                SetFade(0f);

                // Multi-stage articulated stand-up:
                // 0.00-0.38: Push off hands/ground into crouched kneel (hip rises + forward lean)
                // 0.38-0.78: Rise from kneel to standing upright (Animator transitions into Idle + spine uncurls)
                // 0.78-1.00: Settle stance & shake off the dust!
                float standDur = 2.05f;
                t = 0f;
                bool switchedToIdle = false;
                bool playedStandGrunt = false;
                while (t < standDur && !_skipRequested)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / standDur);

                    if (u >= 0.18f && !playedStandGrunt)
                    {
                        playedStandGrunt = true;
                        _audio?.PlayCinematicHeroGruntPublic(collapse: false);
                    }
                    if (u >= 0.45f && !switchedToIdle)
                    {
                        switchedToIdle = true;
                        SetPlayerAnim(HashPlayerIdle, 0.32f);
                    }

                    if (bodyVisual != null)
                    {
                        if (u < 0.42f)
                        {
                            float p = Ease.OutCubic(u / 0.42f);
                            // Rise from low prone/crouch (-0.52m Y, pitched forward) up onto one knee (-0.28m Y, +32° forward lean)
                            float yOff = Mathf.Lerp(-0.56f, -0.26f, p);
                            float pitch = Mathf.Lerp(54f, 26f, p);
                            float roll = Mathf.Sin(p * Mathf.PI) * 8f;
                            bodyVisual.localPosition = savedBodyLocalPos + new Vector3(0f, yOff, 0f);
                            bodyVisual.localRotation = savedBodyLocalRot * Quaternion.Euler(pitch, 0f, roll);
                        }
                        else
                        {
                            float p = Ease.OutCubic((u - 0.42f) / 0.58f);
                            // Smoothly stand up from knee to full height + subtle settle bob
                            float yOff = Mathf.Lerp(-0.26f, 0f, p);
                            float pitch = Mathf.Lerp(26f, 0f, p);
                            float yawShift = Mathf.Sin(p * Mathf.PI) * -5f;
                            bodyVisual.localPosition = savedBodyLocalPos + new Vector3(0f, yOff, 0f);
                            bodyVisual.localRotation = savedBodyLocalRot * Quaternion.Euler(pitch, yawShift, 0f);
                        }
                    }

                    SetCameraPose(
                        wakeCamPos + new Vector3(0f, u * 0.35f, u * 0.40f),
                        Vector3.Lerp(wakePos, npcPos, 0.42f) + Vector3.up * Mathf.Lerp(0.85f, 1.32f, u),
                        43f);
                    yield return null;
                }
                SetFade(0f);
                if (bodyVisual != null)
                {
                    bodyVisual.localRotation = savedBodyLocalRot;
                    bodyVisual.localPosition = savedBodyLocalPos;
                }

                // Walk a few steps up to Derrick Hartman
                float walkDur = 1.10f;
                t = 0f;
                float walkStepTimer = 0.12f;
                SetPlayerAnim(HashPlayerWalk, 0.08f);
                while (t < walkDur && !_skipRequested)
                {
                    float dt = Time.deltaTime;
                    t += dt;
                    walkStepTimer -= dt;
                    if (walkStepTimer <= 0f)
                    {
                        walkStepTimer = 0.40f;
                        _audio?.PlayCinematicFootstepPublic(heavy: false);
                    }
                    float u = Mathf.Clamp01(t / walkDur);
                    Vector3 cur = Vector3.Lerp(wakePos, talkHeroPos, u);
                    PlacePlayer(cur, npcPos);
                    townNpc?.FacePoint(cur);
                    SetCameraPose(cur + new Vector3(-2.3f, 1.85f, -2.5f), Vector3.Lerp(cur, npcPos, 0.52f) + Vector3.up * 1.55f, 42f);
                    yield return null;
                }
                PlacePlayer(talkHeroPos, npcPos);
                SetPlayerAnim(HashPlayerIdle, 0.10f);
                townNpc?.FacePoint(talkHeroPos);
            }

            // --- BEAT 5: Fully Voiced Dialogue with Derrick Hartman & Hand-Held Paper Prop! ---
            Vector3 heroFacePt = _playerLipSync != null ? _playerLipSync.GetHeadWorldPosition(1.65f) : (talkHeroPos + Vector3.up * 1.65f);
            Vector3 npcFacePt  = townNpc != null ? townNpc.GetHeadWorldPosition() : (npcPos + Vector3.up * 1.90f);

            for (int i = 0; i < _introLines.Length && !_skipRequested; i++)
            {
                var line = _introLines[i];
                bool isYesBeat = i == 3;
                bool isFinalNumber = i == 4;

                if (line.isHero)
                    townNpc?.PlayIdle();
                else
                    townNpc?.PlayTalk();

                // Right on "Yes." -> Derrick Hartman raises his right arm & holds his folded parchment!
                if (line.pullPaper)
                    townNpc?.SetPaperPropVisible(true);

                Vector3 camStart, camEnd, lookPt;
                float fovStart = 40f, fovEnd = 39f;
                if (line.isHero)
                {
                    camStart = npcPos + new Vector3(0.45f, 1.82f, -1.55f);
                    camEnd   = npcPos + new Vector3(0.34f, 1.78f, -1.44f);
                    lookPt   = heroFacePt;
                }
                else if (isFinalNumber)
                {
                    // Frame Derrick Hartman's face AND his hand-held parchment cleanly (never zooming into his midsection!)
                    camStart = talkHeroPos + new Vector3(-0.62f, 1.88f, -0.82f);
                    camEnd   = Vector3.Lerp(talkHeroPos, npcPos, 0.24f) + new Vector3(-0.42f, 1.84f, -0.68f);
                    lookPt   = npcFacePt - Vector3.up * 0.14f;
                    fovStart = 40f;
                    fovEnd   = 35f;
                }
                else
                {
                    camStart = talkHeroPos + new Vector3(-1.05f, 1.90f, -1.25f);
                    camEnd   = talkHeroPos + new Vector3(-0.88f, 1.86f, -1.12f);
                    lookPt   = npcFacePt - Vector3.up * 0.06f;
                }

                if (isFinalNumber)
                    _audio?.PlayPunchlineStingPublic();

                AudioClip vo = (introVoiceClips != null && i < introVoiceClips.Length) ? introVoiceClips[i] : null;
                float fallbackDur = isYesBeat ? 1.3f : (isFinalNumber ? 4.2f : 4.6f);
                yield return RunVoicedLine(line.speaker, line.line, vo, fallbackDur, camStart, camEnd, lookPt, fovStart, fovEnd);

                // Dramatic beat after "Yes." as he unfolds and glances down at his paper!
                if (isYesBeat && !_skipRequested)
                    yield return WaitInterruptible(0.55f);
            }

            // Clean up actors & restore hero pose
            HideSubtitle();
            townNpc?.SetPaperPropVisible(false);
            if (grieferRoot != null) grieferRoot.SetActive(false);
            if (bodyVisual != null)
            {
                bodyVisual.localRotation = savedBodyLocalRot;
                bodyVisual.localPosition = savedBodyLocalPos;
            }
            PlacePlayer(talkHeroPos, npcPos);
            SetPlayerAnim(HashPlayerIdle, 0.08f);
            townNpc?.SetCinematicControl(false);

            // --- BEAT 6: Seamless Sweep Behind Player Into Live Gameplay! ---
            yield return SweepCameraBehindPlayerRoutine(talkHeroPos);

            IsPlayingCinematic = false;
            _activeRoutine = null;
            GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
        }

        // =========================================================================
        //  2. ASCENSION & JERRY JANKINS CONFRONTATION CINEMATIC (POST-BOAR-BOSS!)
        // =========================================================================

        private IEnumerator GrieferAscensionCinematicRoutine()
        {
            IsPlayingCinematic = true;
            _skipRequested = false;
            _advanceRequested = false;

            GameEvents.RaiseMenuStateChanged(ActiveMenu.Cinematic);
            if (_cmBrain != null) _cmBrain.enabled = false;
            townNpc?.SetCinematicControl(true);
            SetFade(0f);
            SetRedFlash(0f);
            SetGoldFlash(0f);
            HideSubtitle();

            Vector3 heroPos      = WorldSpawner.SampleGroundPosition(new Vector3(-1.2f, 0f, -5.2f));
            Vector3 grieferEnter = WorldSpawner.SampleGroundPosition(new Vector3(9.5f,  0f, -4.6f));
            Vector3 grieferDuel  = WorldSpawner.SampleGroundPosition(new Vector3(1.4f,  0f, -5.0f));

            PlacePlayer(heroPos, grieferEnter);
            SetPlayerAnim(HashPlayerIdle, 0.05f);

            // Smoothly raise letterbox bars
            float t = 0f;
            while (t < 0.45f && !_skipRequested)
            {
                t += Time.deltaTime;
                SetLetterbox(Mathf.Clamp01(t / 0.45f));
                SetCameraPose(heroPos + new Vector3(-2.6f, 1.75f, -3.4f), heroPos + Vector3.up * 1.35f, 44f);
                yield return null;
            }
            SetLetterbox(1f);

            // --- BEAT 1: Hero Ascension! Grows slightly larger + erupts with Golden-Fiery Champion Aura! ---
            ApplyPlayerAscensionVisuals();
            _audio?.PlayPunchlineStingPublic();

            t = 0f;
            while (t < 1.35f && !_skipRequested)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / 1.35f);
                SetGoldFlash(Mathf.Sin(u * Mathf.PI) * 0.42f);
                SetCameraPose(
                    heroPos + new Vector3(-2.4f + u * 0.5f, 1.45f + u * 0.35f, -3.1f + u * 0.4f),
                    heroPos + Vector3.up * 1.45f,
                    Mathf.Lerp(44f, 38f, u));
                yield return null;
            }
            SetGoldFlash(0f);

            // Hero: "I'm finally powerful enough!"
            if (!_skipRequested)
            {
                AudioClip voAscend = (ascendVoiceClips != null && ascendVoiceClips.Length > 0) ? ascendVoiceClips[0] : null;
                yield return RunVoicedLine(
                    "YOU",
                    "Yes! I'm finally powerful enough!",
                    voAscend, 2.4f,
                    heroPos + new Vector3(-1.9f, 1.78f, -2.5f),
                    heroPos + new Vector3(-1.6f, 1.82f, -2.1f),
                    heroPos + Vector3.up * 1.50f,
                    38f, 35f);
            }

            // --- BEAT 2: Jerry Jankins walks into Starter Camp & swings at the ascended Hero! ---
            if (grieferRoot != null)
            {
                grieferRoot.SetActive(true);
                grieferRoot.transform.position = grieferEnter;
                FaceTransform(grieferRoot.transform, heroPos);
                PlayGrieferAnim(HashGrieferWalk, 0.05f);
            }

            if (!_skipRequested)
            {
                float walkDur = 2.1f;
                t = 0f;
                float gStepTimer = 0.14f;
                while (t < walkDur && !_skipRequested)
                {
                    float dt = Time.deltaTime;
                    t += dt;
                    gStepTimer -= dt;
                    if (gStepTimer <= 0f)
                    {
                        gStepTimer = 0.42f;
                        _audio?.PlayCinematicFootstepPublic(heavy: true);
                    }
                    float u = Ease.OutCubic(Mathf.Clamp01(t / walkDur));
                    if (grieferRoot != null)
                    {
                        grieferRoot.transform.position = WorldSpawner.SampleGroundPosition(Vector3.Lerp(grieferEnter, grieferDuel, u));
                        FaceTransform(grieferRoot.transform, heroPos);
                    }
                    Vector3 camPos = heroPos + new Vector3(-2.5f, 1.75f, -3.4f);
                    SetCameraPose(camPos, Vector3.Lerp(heroPos, grieferRoot != null ? grieferRoot.transform.position : grieferDuel, 0.55f) + Vector3.up * 1.4f, 42f);
                    yield return null;
                }

                // Jerry Jankins swings his massive weapon right at the hero!
                if (grieferRoot != null)
                {
                    grieferRoot.transform.position = grieferDuel;
                    FaceTransform(grieferRoot.transform, heroPos);
                    PlayGrieferAnim(HashGrieferAttack1, 0.04f);
                }
                _audio?.PlayCinematicSwingWhooshPublic();

                yield return WaitInterruptible(0.34f);

                if (!_skipRequested)
                {
                    // CLANG!! Sword hitting metal armor — zero damage, golden spark burst!
                    _audio?.PlayArmorClangPublic();
                    SpawnMetallicClangSparks(heroPos + Vector3.up * 1.35f + (grieferDuel - heroPos).normalized * 0.45f);
                    GameEvents.RaiseFloatingText(heroPos + Vector3.up * 2.35f, "0 DMG · BLOCKED!", Palette.XpGold, true);
                    yield return WaitInterruptible(0.55f);
                }

                // Hero laughs right in Jerry Jankins' face!
                if (!_skipRequested)
                {
                    AudioClip voLaugh = (ascendVoiceClips != null && ascendVoiceClips.Length > 1) ? ascendVoiceClips[1] : null;
                    yield return RunVoicedLine(
                        "YOU",
                        "Ha ha ha! Is that really all you've got?!",
                        voLaugh, 2.6f,
                        grieferDuel + new Vector3(0.3f, 1.75f, -1.6f),
                        grieferDuel + new Vector3(0.15f, 1.72f, -1.35f),
                        heroPos + Vector3.up * 1.52f,
                        36f, 32f);
                }
            }

            // Ensure ascension visuals are applied even if skipped!
            ApplyPlayerAscensionVisuals();
            HideSubtitle();
            townNpc?.SetCinematicControl(false);

            // Launch live 3-Phase Jerry Jankins Final Boss Fight + Boss Battle 2 Loop!
            if (grieferRoot != null)
            {
                grieferRoot.SetActive(true);
                grieferRoot.transform.position = grieferDuel;
                FaceTransform(grieferRoot.transform, heroPos);
                if (grieferBoss == null) grieferBoss = grieferRoot.GetComponent<GrieferFinalBoss>() ?? grieferRoot.AddComponent<GrieferFinalBoss>();
                grieferBoss.BeginBossFight(grieferDuel);
            }

            PlayerVitals.Instance?.RefillFull();
            PlacePlayer(heroPos, grieferDuel);
            yield return SweepCameraBehindPlayerRoutine(heroPos);

            IsPlayingCinematic = false;
            _activeRoutine = null;
            GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
        }

        public void ApplyPlayerAscensionVisuals()
        {
            if (IsPlayerAscended || playerTransform == null) return;
            IsPlayerAscended = true;

            // Hero grows visibly stronger/larger (1.14x) with blazing golden-fiery Champion Aura!
            Transform bodyVisual = _playerAnim != null && _playerAnim.bodyRoot != null ? _playerAnim.bodyRoot : playerTransform;
            if (bodyVisual != null)
                bodyVisual.localScale *= 1.14f;

            if (_championAuraRoot != null) return;
            _championAuraRoot = new GameObject("ChampionAscensionAura");
            _championAuraRoot.transform.SetParent(playerTransform, false);
            _championAuraRoot.transform.localPosition = new Vector3(0f, 0.95f, 0f);

            var pt = _championAuraRoot.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1.0f, 0.78f, 0.24f);
            pt.intensity = 6.5f;
            pt.range = 8.5f;
            pt.shadows = LightShadows.None;

            var ps = _championAuraRoot.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.20f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.92f, 0.35f), new Color(1.0f, 0.42f, 0.08f));
            main.maxParticles = 48;
            var em = ps.emission;
            em.rateOverTime = 26f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = 0.55f;
            shape.angle = 14f;
            var psr = _championAuraRoot.GetComponent<ParticleSystemRenderer>();
            Shader sh = RuntimeShaderUtil.FindParticle();
            if (sh != null)
                psr.sharedMaterial = RuntimeShaderUtil.CreateSafeMaterial(sh, new Color(1.0f, 0.80f, 0.25f, 0.9f));
        }

        private static void SpawnMetallicClangSparks(Vector3 pos)
        {
            var go = new GameObject("MetallicClangSparks");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.duration = 0.45f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 10.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
            main.gravityModifier = 1.2f;
            main.startColor = new ParticleSystem.MinMaxGradient(Color.white, new Color(1.0f, 0.82f, 0.24f));
            var em = ps.emission;
            em.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;
            var psr = go.GetComponent<ParticleSystemRenderer>();
            Shader sh = RuntimeShaderUtil.FindParticle();
            if (sh != null) psr.sharedMaterial = RuntimeShaderUtil.CreateSafeMaterial(sh, new Color(1f, 0.92f, 0.55f, 1f));
            ps.Emit(42);
            Destroy(go, 1.2f);
        }

        // =========================================================================
        //  3. VOICED ENDING CINEMATIC ("Now you can finally play the game.")
        // =========================================================================

        private IEnumerator OutroCinematicRoutine()
        {
            IsPlayingCinematic = true;
            _skipRequested = false;
            _advanceRequested = false;

            GameEvents.RaiseMenuStateChanged(ActiveMenu.Cinematic);
            if (_cmBrain != null) _cmBrain.enabled = false;
            townNpc?.SetCinematicControl(true);

            SetRedFlash(0f);
            SetGoldFlash(0f);
            HideSubtitle();
            yield return FadeTo(1f, 0.55f);
            SetLetterbox(1f);

            Vector3 npcPos  = townNpc != null
                ? WorldSpawner.SampleGroundPosition(townNpc.homePosition)
                : WorldSpawner.SampleGroundPosition(new Vector3(3.4f, 0f, 8.8f));
            Vector3 npcFrontDir = townNpc != null ? (Quaternion.Euler(0f, townNpc.homeYawDeg, 0f) * Vector3.forward) : Vector3.back;
            npcFrontDir.y = 0f;
            if (npcFrontDir.sqrMagnitude < 0.01f) npcFrontDir = Vector3.back;
            npcFrontDir.Normalize();
            Vector3 heroPos = WorldSpawner.SampleGroundPosition(npcPos + npcFrontDir * 2.35f);

            PlacePlayer(heroPos, npcPos);
            SetPlayerAnim(HashPlayerIdle, 0.05f);
            if (townNpc != null)
            {
                townNpc.PlaceForCinematic(npcPos, heroPos);
                townNpc.PlayIdle();
            }

            Vector3 estabCam = Vector3.Lerp(heroPos, npcPos, 0.5f) + new Vector3(-2.8f, 1.9f, -3.4f);
            SetCameraPose(estabCam, Vector3.Lerp(heroPos, npcPos, 0.5f) + Vector3.up * 1.35f, 42f);
            yield return FadeTo(0f, 0.70f);

            Vector3 outroHeroFace = _playerLipSync != null ? _playerLipSync.GetHeadWorldPosition(1.65f) : (heroPos + Vector3.up * 1.65f);
            Vector3 outroNpcFace  = townNpc != null ? townNpc.GetHeadWorldPosition() : (npcPos + Vector3.up * 1.90f);

            for (int i = 0; i < _outroLines.Length && !_skipRequested; i++)
            {
                var line = _outroLines[i];
                if (line.isHero)
                    townNpc?.PlayIdle();
                else
                    townNpc?.PlayTalk();

                Vector3 camStart, camEnd, lookPt;
                float fovStart = 39f, fovEnd = 36f;
                if (line.isHero)
                {
                    camStart = npcPos + new Vector3(0.45f, 1.82f, -1.6f);
                    camEnd   = npcPos + new Vector3(0.30f, 1.78f, -1.42f);
                    lookPt   = outroHeroFace;
                }
                else
                {
                    camStart = heroPos + new Vector3(-0.75f, 1.92f, -1.15f);
                    camEnd   = heroPos + new Vector3(-0.48f, 1.88f, -0.88f);
                    lookPt   = outroNpcFace - Vector3.up * 0.05f;
                    fovStart = 38f;
                    fovEnd   = 34f;
                }

                AudioClip vo = (outroVoiceClips != null && i < outroVoiceClips.Length) ? outroVoiceClips[i] : null;
                yield return RunVoicedLine(line.speaker, line.line, vo, 4.4f, camStart, camEnd, lookPt, fovStart, fovEnd);
            }

            HideSubtitle();
            townNpc?.PlayCelebrate();
            yield return WaitInterruptible(0.65f);

            SetLetterbox(0f);
            SetFade(0f);
            townNpc?.SetCinematicControl(false);
            if (_cmBrain != null) _cmBrain.enabled = true;
            _tpc?.SnapCameraBehindPlayer();

            IsPlayingCinematic = false;
            _activeRoutine = null;

            Action cb = _pendingOutroCallback;
            _pendingOutroCallback = null;
            if (cb != null)
                cb.Invoke();
            else
                GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
        }

        // =========================================================================
        //  VOICED LINE RUNNER & CAMERA SWEEP HELPERS
        // =========================================================================

        private IEnumerator RunVoicedLine(
            string speaker,
            string fullText,
            AudioClip voClip,
            float fallbackHoldSec,
            Vector3 camStart,
            Vector3 camEnd,
            Vector3 lookTarget,
            float fovStart,
            float fovEnd)
        {
            _advanceRequested = false;

            float totalDur = fallbackHoldSec;
            if (voClip != null && _voSource != null)
            {
                _voSource.Stop();
                _voSource.clip = voClip;
                _voSource.volume = Mathf.Clamp01(GameSettings.MasterVolume * Mathf.Max(0.80f, GameSettings.SfxVolume));
                _voSource.Play();
                totalDur = Mathf.Max(0.95f, voClip.length + 0.35f);
            }

            // Real-time audio-amplitude jaw lip-sync on whichever character is speaking!
            bool isHeroSpeaker = string.Equals(speaker, "YOU", StringComparison.OrdinalIgnoreCase);
            var activeLip = isHeroSpeaker ? _playerLipSync : townNpc?.GetLipSync();
            var otherLip  = isHeroSpeaker ? townNpc?.GetLipSync() : _playerLipSync;
            otherLip?.StopSpeaking();
            activeLip?.BeginSpeaking(voClip != null ? _voSource : null);

            if (GameSettings.SubtitlesEnabled)
                ShowCinemaSubtitle(speaker, fullText, showSkipHint: true);
            else
                HideSubtitle();

            float elapsed = 0f;
            while (elapsed < totalDur && !_skipRequested)
            {
                elapsed += Time.deltaTime;
                float camU = Mathf.Clamp01(elapsed / totalDur);
                SetCameraPose(Vector3.Lerp(camStart, camEnd, camU), lookTarget, Mathf.Lerp(fovStart, fovEnd, camU));

                if (_advanceRequested)
                {
                    _advanceRequested = false;
                    if (_voSource != null && _voSource.isPlaying) _voSource.Stop();
                    GameEvents.RaiseUiClick();
                    break;
                }
                yield return null;
            }

            activeLip?.StopSpeaking();
        }

        private IEnumerator SweepCameraBehindPlayerRoutine(Vector3 heroPos)
        {
            float heroYaw = playerTransform != null ? playerTransform.eulerAngles.y : 0f;
            if (_playerOrbital != null)
            {
                _playerOrbital.HorizontalAxis.Value = heroYaw;
                _playerOrbital.VerticalAxis.Value = 18f;
                _playerOrbital.RadialAxis.Value = 1.0f;
            }

            if (!_skipRequested && _mainCam != null && playerTransform != null)
            {
                Vector3 fromPos = _mainCam.transform.position;
                Vector3 fromLook = fromPos + _mainCam.transform.forward * 2.5f;
                float fromFov = _mainCam.fieldOfView;

                float radius = _playerOrbital != null ? _playerOrbital.Radius * _playerOrbital.RadialAxis.Value : GameSettings.CameraDistance;
                Vector3 lookTarget = heroPos + Vector3.up * 1.55f;
                Quaternion orbitRot = Quaternion.Euler(18f, heroYaw, 0f);
                Vector3 toPos = lookTarget - (orbitRot * Vector3.forward) * radius;
                Vector3 sideVec = Quaternion.Euler(0f, heroYaw, 0f) * Vector3.right;
                float toFov = GameSettings.FieldOfView;

                float sweepDur = 1.05f;
                float t = 0f;
                while (t < sweepDur)
                {
                    t += Time.deltaTime;
                    float rawU = Mathf.Clamp01(t / sweepDur);
                    float u = rawU * rawU * (3f - 2f * rawU);
                    // Smooth elevated side-arc pulling cleanly back behind the hero (never clips through hero or dips into NPC!)
                    float arc = Mathf.Sin(u * Mathf.PI);
                    Vector3 curPos = Vector3.Lerp(fromPos, toPos, u) + sideVec * (arc * 1.35f) + Vector3.up * (arc * 0.55f);
                    Vector3 curLook = Vector3.Lerp(fromLook, lookTarget, u);
                    _mainCam.transform.position = curPos;
                    _mainCam.transform.rotation = Quaternion.LookRotation((curLook - curPos).normalized, Vector3.up);
                    _mainCam.fieldOfView = Mathf.Lerp(fromFov, toFov, u);
                    SetLetterbox(1f - u);
                    yield return null;
                }
            }

            SetFade(0f);
            SetRedFlash(0f);
            SetGoldFlash(0f);
            SetLetterbox(0f);
            if (_cmBrain != null) _cmBrain.enabled = true;
            _tpc?.SnapCameraBehindPlayer();
        }

        private static Vector3 EvaluatePolyline(Vector3[] pts, float u, out Vector3 tangent)
        {
            int segs = pts.Length - 1;
            float scaled = Mathf.Clamp01(u) * segs;
            int idx = Mathf.Min(segs - 1, Mathf.FloorToInt(scaled));
            float localU = scaled - idx;
            Vector3 a = pts[idx];
            Vector3 b = pts[idx + 1];
            tangent = (b - a).sqrMagnitude > 0.0001f ? (b - a).normalized : Vector3.forward;
            return Vector3.Lerp(a, b, localU);
        }

        private IEnumerator FadeTo(float targetAlpha, float duration)
        {
            if (_fadeCurtain == null) yield break;
            float startAlpha = _fadeCurtain.color.a;
            float t = 0f;
            while (t < duration && !_skipRequested)
            {
                t += Time.deltaTime;
                SetFade(Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(t / duration)));
                yield return null;
            }
            SetFade(targetAlpha);
        }

        private IEnumerator WaitInterruptible(float seconds)
        {
            float t = 0f;
            while (t < seconds && !_skipRequested)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        private void PlacePlayer(Vector3 worldPos, Vector3 lookTarget)
        {
            if (playerTransform == null) return;
            var cc = playerTransform.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            playerTransform.position = WorldSpawner.SampleGroundPosition(worldPos);
            FaceTransform(playerTransform, lookTarget);
            if (cc != null) cc.enabled = true;
        }

        private static void FaceTransform(Transform tr, Vector3 lookTarget)
        {
            if (tr == null) return;
            Vector3 d = lookTarget - tr.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.0004f)
                tr.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        }

        private void SetPlayerAnim(int stateHash, float fade)
        {
            if (_playerAnim == null || _playerAnim.characterAnimator == null) return;
            var anim = _playerAnim.characterAnimator;
            if (!anim.isActiveAndEnabled || anim.runtimeAnimatorController == null) return;
            if (anim.HasState(0, stateHash))
            {
                var st = anim.GetCurrentAnimatorStateInfo(0);
                if (st.shortNameHash != stateHash)
                    anim.CrossFade(stateHash, fade, 0);
            }
        }

        private void PlayGrieferAnim(int stateHash, float fade)
        {
            if (grieferAnimator == null || !grieferAnimator.isActiveAndEnabled || grieferAnimator.runtimeAnimatorController == null)
                return;
            if (grieferAnimator.HasState(0, stateHash))
            {
                var st = grieferAnimator.GetCurrentAnimatorStateInfo(0);
                if (st.shortNameHash != stateHash)
                    grieferAnimator.CrossFade(stateHash, fade, 0);
            }
            else if (grieferAnimator.HasState(0, HashGrieferIdle))
            {
                grieferAnimator.CrossFade(HashGrieferIdle, fade, 0);
            }
        }

        private void SetCameraPose(Vector3 pos, Vector3 lookAt, float fov)
        {
            if (_mainCam == null) return;
            _mainCam.transform.position = pos;
            _mainCam.transform.LookAt(lookAt, Vector3.up);
            _mainCam.fieldOfView = fov;
        }

        // =========================================================================
        //  SLEEK CINEMA SUBTITLE OVERLAY (NO GIANT DIALOGUE BOX!)
        // =========================================================================

        private void BuildOverlayUI()
        {
            var go = new GameObject("CinematicOverlayCanvas");
            go.transform.SetParent(transform, false);

            _overlayCanvas = go.AddComponent<Canvas>();
            _overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _overlayCanvas.sortingOrder = 260;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _redFlash = MakeFullScreenImage(go.transform, "RedFlash", new Color(0.85f, 0.08f, 0.08f, 0f));
            _redFlash.raycastTarget = false;

            _goldFlash = MakeFullScreenImage(go.transform, "GoldFlash", new Color(1.0f, 0.78f, 0.22f, 0f));
            _goldFlash.raycastTarget = false;

            _fadeCurtain = MakeFullScreenImage(go.transform, "FadeCurtain", new Color(0f, 0f, 0f, 0f));
            _fadeCurtain.raycastTarget = false;

            _topBar = MakeBar(go.transform, "LetterboxTop", top: true);
            _bottomBar = MakeBar(go.transform, "LetterboxBottom", top: false);

            // Sleek transparent movie subtitle overlay (bottom-center, crisp drop-shadow text ONLY!)
            _subtitleWrap = new GameObject("CinemaSubtitles");
            _subtitleWrap.transform.SetParent(go.transform, false);
            var subRt = _subtitleWrap.AddComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.12f, 0.025f);
            subRt.anchorMax = new Vector2(0.88f, 0.145f);
            subRt.offsetMin = Vector2.zero;
            subRt.offsetMax = Vector2.zero;

            _subtitleText = MakeText(_subtitleWrap.transform, "SubtitleText", uiFont, 31, FontStyle.Bold,
                new Color(0.98f, 0.98f, 1.0f), TextAnchor.MiddleCenter,
                new Vector2(0f, 0.18f), new Vector2(1f, 0.96f));
            _subtitleText.supportRichText = true;
            var subOut = _subtitleText.gameObject.AddComponent<Outline>();
            subOut.effectColor = new Color(0f, 0f, 0f, 0.95f);
            subOut.effectDistance = new Vector2(2.2f, -2.2f);
            var subShadow = _subtitleText.gameObject.AddComponent<Shadow>();
            subShadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            subShadow.effectDistance = new Vector2(0f, -3.5f);

            _skipHintText = MakeText(_subtitleWrap.transform, "SkipHint", uiFont, 15, FontStyle.Normal,
                new Color(0.70f, 0.76f, 0.85f, 0.75f), TextAnchor.LowerCenter,
                new Vector2(0f, 0f), new Vector2(1f, 0.22f));
            _skipHintText.text = "[Space] / Click: Next   ·   [Esc]: Skip";

            // Casual in-town NPC chat panel (when Derrick Hartman has no new boss quest)
            _npcPanel = new GameObject("TownNpcDialoguePanel");
            _npcPanel.transform.SetParent(go.transform, false);
            var npcRt = _npcPanel.AddComponent<RectTransform>();
            npcRt.anchorMin = new Vector2(0.24f, 0.07f);
            npcRt.anchorMax = new Vector2(0.76f, 0.30f);
            npcRt.offsetMin = Vector2.zero;
            npcRt.offsetMax = Vector2.zero;

            var npcBg = _npcPanel.AddComponent<Image>();
            npcBg.color = new Color(0.06f, 0.08f, 0.12f, 0.92f);
            var npcOut = _npcPanel.AddComponent<Outline>();
            npcOut.effectColor = new Color(0.98f, 0.78f, 0.28f, 0.75f);
            npcOut.effectDistance = new Vector2(2f, -2f);

            _npcSpeakerText = MakeText(_npcPanel.transform, "NpcSpeaker", uiFont, 24, FontStyle.Bold,
                new Color(0.98f, 0.80f, 0.30f), TextAnchor.UpperLeft,
                new Vector2(0.04f, 0.75f), new Vector2(0.70f, 0.94f));

            _npcBodyText = MakeText(_npcPanel.transform, "NpcBody", uiFont, 23, FontStyle.Normal,
                new Color(0.95f, 0.97f, 1.0f), TextAnchor.UpperLeft,
                new Vector2(0.04f, 0.30f), new Vector2(0.96f, 0.73f));

            _npcSubText = MakeText(_npcPanel.transform, "NpcSub", uiFont, 16, FontStyle.Italic,
                new Color(0.60f, 0.78f, 0.96f), TextAnchor.LowerLeft,
                new Vector2(0.04f, 0.08f), new Vector2(0.56f, 0.26f));

            MakeButton(_npcPanel.transform, "BtnReplayIntro", "Replay Intro", uiFont,
                new Color(0.18f, 0.28f, 0.42f, 1f), new Vector2(0.58f, 0.07f), new Vector2(0.77f, 0.26f),
                () => { GameEvents.RaiseUiClick(); PlayIntroCinematic(); });

            MakeButton(_npcPanel.transform, "BtnNpcClose", "Close [E]", uiFont,
                new Color(0.84f, 0.56f, 0.14f, 1f), new Vector2(0.79f, 0.07f), new Vector2(0.96f, 0.26f),
                () => { GameEvents.RaiseUiClick(); CloseNpcConversation(); });
        }

        private void HideAllOverlay()
        {
            SetFade(0f);
            SetRedFlash(0f);
            SetGoldFlash(0f);
            SetLetterbox(0f);
            HideSubtitle();
            if (_npcPanel != null) _npcPanel.SetActive(false);
        }

        private void ShowCinemaSubtitle(string speaker, string body, bool showSkipHint)
        {
            if (_subtitleWrap != null) _subtitleWrap.SetActive(true);
            if (_subtitleText != null)
            {
                string colorHex = speaker == "YOU" ? "#7DD3FC" : "#FBBF24";
                _subtitleText.text = $"<color={colorHex}><b>{speaker}:</b></color> {body}";
            }
            if (_skipHintText != null)
                _skipHintText.gameObject.SetActive(showSkipHint);
        }

        private void HideSubtitle()
        {
            if (_subtitleWrap != null) _subtitleWrap.SetActive(false);
        }

        private void SetFade(float alpha)
        {
            if (_fadeCurtain == null) return;
            var c = _fadeCurtain.color;
            c.a = Mathf.Clamp01(alpha);
            _fadeCurtain.color = c;
            _fadeCurtain.gameObject.SetActive(c.a > 0.002f);
        }

        private void SetRedFlash(float alpha)
        {
            if (_redFlash == null) return;
            var c = _redFlash.color;
            c.a = Mathf.Clamp01(alpha);
            _redFlash.color = c;
            _redFlash.gameObject.SetActive(c.a > 0.002f);
        }

        private void SetGoldFlash(float alpha)
        {
            if (_goldFlash == null) return;
            var c = _goldFlash.color;
            c.a = Mathf.Clamp01(alpha);
            _goldFlash.color = c;
            _goldFlash.gameObject.SetActive(c.a > 0.002f);
        }

        private void SetLetterbox(float amount01)
        {
            float h = Mathf.Clamp01(amount01) * 96f;
            if (_topBar != null)
            {
                _topBar.gameObject.SetActive(h > 1f);
                _topBar.sizeDelta = new Vector2(0f, h);
            }
            if (_bottomBar != null)
            {
                _bottomBar.gameObject.SetActive(h > 1f);
                _bottomBar.sizeDelta = new Vector2(0f, h);
            }
        }

        private static Image MakeFullScreenImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private static RectTransform MakeBar(Transform parent, string name, bool top)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, top ? 1f : 0f);
            rt.anchorMax = new Vector2(1f, top ? 1f : 0f);
            rt.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, 0f);
            var img = go.AddComponent<Image>();
            img.color = Color.black;
            img.raycastTarget = false;
            return rt;
        }

        private static Text MakeText(
            Transform parent, string name, Font font, int size, FontStyle style,
            Color color, TextAnchor align, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private static void MakeButton(
            Transform parent, string name, string label, Font font, Color bgColor,
            Vector2 anchorMin, Vector2 anchorMax, Action onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var txt = MakeText(go.transform, "Label", font, 18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
            txt.text = label;
        }
    }
}
