using Incremental.Core;
using Incremental.Progression;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Main Town NPC ("Derrick Hartman" — Stylized Warrior 06) permanently stationed in Starter Camp:
    /// - Floating golden "!" ONLY appears when the player reaches a new Boar Evolution Tier whose
    ///   corresponding World Boss hasn't yet been revealed or defeated.
    /// - Talking to Derrick Hartman voices his boss intel briefing and pins that World Boss on the
    ///   World Map [M] and top Compass (players can still stumble on any boss early without talking to him).
    /// - Holds a physical parchment paper prop during the Intro Cinematic's "65,340,285" reveal.
    /// </summary>
    public sealed class TownNpcController : MonoBehaviour, IInteractable
    {
        public const string NpcDisplayName = "DERRICK HARTMAN";

        [Header("Visual & Rig References")]
        public Animator npcAnimator;
        public Transform visualRoot;
        public Transform questMarkerRoot;
        public GameObject paperPropRoot;
        public Vector3 homePosition = new Vector3(3.4f, 0f, 8.8f);
        public float homeYawDeg = -168f;

        [Header("Voiced Boss Intel Briefings (Tier 1..5)")]
        public AudioClip[] bossIntelVoClips;

        private bool _underCinematicControl;
        private Vector3 _markerBaseLocalPos;
        private float _talkAnimTimer;
        private int _currentAnimHash;

        private static readonly int HashIdle      = Animator.StringToHash("Idle");
        private static readonly int HashWalk      = Animator.StringToHash("Walk");
        private static readonly int HashTalk      = Animator.StringToHash("Talk");
        private static readonly int HashCelebrate = Animator.StringToHash("Celebrate");

        public string PromptText
        {
            get
            {
                if (HasFinalBossRecoveryPending())
                    return $"[E] Talk to {NpcDisplayName} (! Summon Final Boss!)";
                if (HasFailsafeStragglerQuestPending())
                    return $"[E] Talk to {NpcDisplayName} (! Straggler Boars Spotted!)";
                int pending = GameState.Instance != null ? GameState.Instance.GetPendingHartmanBossTier() : 0;
                return pending > 0
                    ? $"[E] Talk to {NpcDisplayName} (! New Boss Intel)"
                    : $"[E] Talk to {NpcDisplayName}";
            }
        }

        private static bool HasFailsafeStragglerQuestPending()
        {
            var st = GameState.Instance;
            var sp = WorldSpawner.Instance;
            if (st == null || sp == null) return false;
            if (st.FinalBossDefeated || st.BoarsSlain >= BoarEvolution.RegularFrontierCreditTotal) return false;
            if (sp.HasActiveFailsafeStragglers) return false;
            long physLeft = sp.PhysicalBoarsRemaining;
            return physLeft > 0 && physLeft <= 100;
        }

        private static bool HasFinalBossRecoveryPending()
        {
            var st = GameState.Instance;
            var sp = WorldSpawner.Instance;
            if (st == null || sp == null) return false;
            if (st.FinalBossDefeated) return false;
            if (st.DefeatedBoarCount < BoarEvolution.TotalPhysicalFrontierBoars &&
                st.BoarsSlain < BoarEvolution.RegularFrontierCreditTotal)
                return false;
            return sp.ActiveFinalBoss == null && !sp.IsSplitHordeActive;
        }

        public Vector3 InteractPosition => transform.position;
        public bool IsInteractAvailable => !_underCinematicControl;

        private void OnEnable()
        {
            InteractableRegistry.Register(this);
        }

        private void OnDisable()
        {
            InteractableRegistry.Unregister(this);
        }

        private void Start()
        {
            if (npcAnimator == null)
                npcAnimator = GetComponentInChildren<Animator>(true);

            if (questMarkerRoot != null)
                _markerBaseLocalPos = questMarkerRoot.localPosition;

            SetPaperPropVisible(false);

            homePosition = WorldSpawner.SampleGroundPosition(transform.position);
            transform.position = homePosition;
            homeYawDeg = transform.eulerAngles.y;

            if (npcAnimator != null)
            {
                npcAnimator.applyRootMotion = false;
                npcAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                PlayAnim(HashIdle, 0.05f);
            }
        }

        private void Update()
        {
            if (questMarkerRoot != null)
            {
                int pendingTier = GameState.Instance != null ? GameState.Instance.GetPendingHartmanBossTier() : 0;
                bool showExclamation = !_underCinematicControl &&
                    (pendingTier > 0 || HasFailsafeStragglerQuestPending() || HasFinalBossRecoveryPending());
                if (questMarkerRoot.gameObject.activeSelf != showExclamation)
                    questMarkerRoot.gameObject.SetActive(showExclamation);

                if (showExclamation)
                {
                    float bob = Mathf.Sin(Time.time * 3.0f) * 0.13f;
                    questMarkerRoot.localPosition = _markerBaseLocalPos + new Vector3(0f, bob, 0f);
                    questMarkerRoot.Rotate(0f, 58f * Time.deltaTime, 0f, Space.Self);
                }
            }

            if (_underCinematicControl) return;

            if (_talkAnimTimer > 0f)
            {
                _talkAnimTimer -= Time.deltaTime;
                if (_talkAnimTimer <= 0f)
                    PlayAnim(HashIdle, 0.18f);
            }

            // Gently turn toward the hero when they approach in town
            Transform player = WorldSpawner.PlayerTransform;
            if (player != null)
            {
                Vector3 toPlayer = player.position - transform.position;
                toPlayer.y = 0f;
                float dSq = toPlayer.sqrMagnitude;
                if (dSq > 0.25f && dSq < 64f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 4.5f);
                }
                else
                {
                    Quaternion homeRot = Quaternion.Euler(0f, homeYawDeg, 0f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, homeRot, Time.deltaTime * 2.2f);
                }
            }
        }

        public void Interact()
        {
            if (_underCinematicControl) return;

            if (WorldSpawner.PlayerTransform != null)
                FacePoint(WorldSpawner.PlayerTransform.position);

            PlayTalkEmote(3.2f);

            var state = GameState.Instance;
            var spawner = WorldSpawner.Instance;

            // Failsafe A: Recover Final Boss Boar if 65,000,000 was reached without an active boss or split cascade
            if (HasFinalBossRecoveryPending() && spawner != null)
            {
                spawner.SpawnFinalBossInCamp(showSiegeAlert: true);
                if (CinematicDirector.Instance != null)
                {
                    CinematicDirector.Instance.PlayAmbientVoSubtitle(
                        NpcDisplayName,
                        "Hold on — THE DREAD SOVEREIGN is charging right into Starter Camp! Defeat all three of its health bars to shatter it!",
                        null,
                        6.0f);
                }
                return;
            }

            // Failsafe B: Straggler herd recovery if near 65,000,000 so no player can ever get stuck short of the Final Boss!
            if (HasFailsafeStragglerQuestPending() && state != null && spawner != null)
            {
                int needed = (int)System.Math.Clamp(spawner.PhysicalBoarsRemaining, 1L, 100L);
                spawner.SpawnFailsafeStragglerGroup(needed);

                GameEvents.RaiseFloatingText(
                    transform.position + Vector3.up * 2.9f,
                    $"SPAWNED {needed} STRAGGLER BOAR{(needed == 1 ? "" : "S")} — PRESS [G] TO TRACK!",
                    Palette.XpGold,
                    true);

                if (CinematicDirector.Instance != null)
                {
                    CinematicDirector.Instance.PlayAmbientVoSubtitle(
                        NpcDisplayName,
                        $"You're almost there! I think there's {(needed == 1 ? "1 more boar" : $"{needed} more boars")} huddled together out on the Frontier. Use [G] to track them down and finish the herd!",
                        null,
                        6.5f);
                }
                return;
            }

            int pendingTier = state != null ? state.GetPendingHartmanBossTier() : 0;

            if (pendingTier > 0 && state != null)
            {
                state.RevealWorldBossTier(pendingTier);
                var bossDef = WorldBossCatalog.GetByTier(pendingTier);
                string line = GetBossIntelLine(pendingTier);
                AudioClip vo = (bossIntelVoClips != null && pendingTier - 1 >= 0 && pendingTier - 1 < bossIntelVoClips.Length)
                    ? bossIntelVoClips[pendingTier - 1]
                    : null;

                string bossLabel = bossDef != null ? $"T{pendingTier} {bossDef.DisplayName}" : $"Tier {pendingTier} World Boss";
                GameEvents.RaiseFloatingText(
                    transform.position + Vector3.up * 2.9f,
                    $"⚔ {bossLabel} MARKED ON MAP [M] & COMPASS!",
                    Palette.XpGold,
                    true);

                if (CinematicDirector.Instance != null)
                    CinematicDirector.Instance.PlayAmbientVoSubtitle(NpcDisplayName, line, vo, 6.2f);
                return;
            }

            string greeting = BuildProgressDialogue(out _);
            if (CinematicDirector.Instance != null)
                CinematicDirector.Instance.PlayAmbientVoSubtitle(NpcDisplayName, greeting, null, 4.8f);
        }

        public void SetPaperPropVisible(bool visible)
        {
            if (paperPropRoot != null)
                paperPropRoot.SetActive(visible);
        }

        public void SetCinematicControl(bool active)
        {
            _underCinematicControl = active;
            if (!active)
            {
                SetPaperPropVisible(false);
                transform.position = WorldSpawner.SampleGroundPosition(homePosition);
                transform.rotation = Quaternion.Euler(0f, homeYawDeg, 0f);
                PlayAnim(HashIdle, 0.12f);
            }
        }

        public void PlaceForCinematic(Vector3 worldPos, Vector3 lookAtWorldPos)
        {
            transform.position = WorldSpawner.SampleGroundPosition(worldPos);
            FacePoint(lookAtWorldPos);
        }

        public void FacePoint(Vector3 worldPos)
        {
            Vector3 dir = worldPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0004f)
                transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        public void PlayIdle()      => PlayAnim(HashIdle, 0.14f);
        public void PlayWalk()      => PlayAnim(HashWalk, 0.10f);
        public void PlayTalk()      => PlayAnim(HashTalk, 0.12f);
        public void PlayCelebrate() => PlayAnim(HashCelebrate, 0.10f);

        public void PlayTalkEmote(float durationSec)
        {
            _talkAnimTimer = durationSec;
            PlayAnim(HashTalk, 0.12f);
        }

        private void PlayAnim(int stateHash, float fade)
        {
            if (npcAnimator == null || !npcAnimator.isActiveAndEnabled || npcAnimator.runtimeAnimatorController == null)
                return;
            if (_currentAnimHash == stateHash) return;
            if (npcAnimator.HasState(0, stateHash))
            {
                npcAnimator.CrossFade(stateHash, fade, 0);
                _currentAnimHash = stateHash;
            }
            else if (stateHash != HashIdle && npcAnimator.HasState(0, HashIdle))
            {
                npcAnimator.CrossFade(HashIdle, fade, 0);
                _currentAnimHash = HashIdle;
            }
        }

        private static string GetBossIntelLine(int tier) => tier switch
        {
            1 => "I caught wind of a dangerous foe out in the woods—an Alpha Werewolf carrying a powerful item that'll aid you in your journey. I marked it on your map and compass.",
            2 => "Listen up! I heard about a brutal Orc Warlord prowling the frontier with a powerful item that'll help you out. I marked his location on your map and compass.",
            3 => "I caught wind of a massive Cyclops out there hoarding a powerful relic that'll give you a huge edge. Check your map and compass—I pinned him for you.",
            4 => "Big news! Scouts spotted a deadly Hydra guarding a powerful item deeper in the frontier. I marked the exact spot on your map and compass.",
            _ => "This is the big one. A Demon Lord is holding an insanely powerful item out in the deep wilds. I put him on your map and compass. Go claim it. Don't let me down."
        };

        private static string BuildProgressDialogue(out string subHint)
        {
            var st = GameState.Instance;
            var sp = WorldSpawner.Instance;

            long remaining = sp != null ? sp.BoarsRemaining : WorldSpawner.ExactTargetBoars;
            long slain = System.Math.Max(0L, WorldSpawner.ExactTargetBoars - remaining);
            int level = st != null ? st.Level : 1;

            if (st != null && st.GrieferDefeated)
            {
                subHint = "The Lifeless One defeated · All 65,340,285 Boars cleared!";
                return "You actually wiped out all 65,340,285 boars AND humiliated The Lifeless One. Now you can finally play the game, legend.";
            }

            if (GrieferFinalBoss.ActiveInstance != null && GrieferFinalBoss.ActiveInstance.IsAlive)
            {
                subHint = "THE LIFELESS ONE IS RIGHT HERE IN CAMP!";
                return "Don't talk to me right now—THE LIFELESS ONE IS SWINGING AT US! Put him down!";
            }

            if (sp != null && (sp.ActiveFinalBoss != null || sp.IsSplitHordeActive))
            {
                subHint = "FINAL BOAR BOSS SIEGE ACTIVE IN CAMP!";
                return "THAT BOAR IS THE SIZE OF THE INN! Finish it off and you'll finally be strong enough to take down The Lifeless One!";
            }

            var activeBoss = st != null ? st.GetActiveTrackedRevealedBoss() : null;
            if (activeBoss != null)
            {
                subHint = $"Marked on Map [M] & Compass: T{activeBoss.Tier} {activeBoss.DisplayName}";
                return $"Don't forget about {activeBoss.DisplayName} out on the Frontier! Follow the sword marker on your compass—the relic it drops is huge.";
            }

            if (slain == 0L)
            {
                subHint = "Tip: Head past the fence to hunt boars, chop trees, and upgrade camp at the Frontier Inn.";
                return "What are you standing around for? There are 65,340,285 boars out there, and they aren't going to grind themselves.";
            }

            var tier = BoarEvolution.GetCurrentTier(st != null ? st.DefeatedBoarCount : 0L);
            if (tier.TierIndex < 5)
            {
                subHint = $"Herd Tier {tier.TierIndex}: {tier.DisplayName} · {remaining:N0} Boars Remaining · Level {level}";
                return $"{slain:N0} boars down already! Keep grinding—when the herd evolves to Tier {tier.TierIndex + 1}, come check back with me for intel on the next dangerous foe.";
            }

            subHint = $"Final Stretch! {remaining:N0} Boars Remaining";
            return $"You're at {slain:N0} boars! Only {remaining:N0} left until you're finally powerful enough to face The Lifeless One.";
        }
    }
}
