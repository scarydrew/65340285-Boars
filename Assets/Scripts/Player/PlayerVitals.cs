using System;
using System.Collections;
using Incremental.Core;
using Incremental.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Player
{
    /// <summary>
    /// Manages player Health & Stamina pools, Armor Damage Mitigation,
    /// Campfire Sanctuary rapid restoration (Health + Stamina!), out-of-combat Health regen,
    /// and Collapse -> Drop Carried Loot -> Respawn at Starter Camp flow.
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class PlayerVitals : MonoBehaviour
    {
        public static PlayerVitals Instance { get; private set; }
        public static bool DevInfiniteStamina { get; set; }

        [Header("Stamina & Health")]
        [SerializeField] private float exhaustedWarningCooldown = 1.1f;

        public double MaxHealth => StatCalculator.GetMaxHealth(GameState.Instance);
        public double CurrentHealth { get; private set; } = 100.0;
        public float MaxMana { get; private set; } = 50f;
        public float CurrentMana { get; private set; } = 50f;

        public float MaxStamina => StatCalculator.GetMaxStamina(GameState.Instance);
        public float CurrentStamina { get; private set; }
        public bool IsRestingAtCampfire { get; private set; }
        public bool IsDead { get; private set; }
        public float PunchStaminaCost => StatCalculator.GetPunchStaminaCost(GameState.Instance);

        private float _lastWarningTime = -10f;
        private float _lastMaxStamina;
        private double _lastMaxHealth = 100.0;
        private float _invulnTimer;
        private float _timeSinceLastDamage = 99f;
        private Coroutine _collapseRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            GameEvents.OnCharacterUpgraded += OnUpgraded;
            GameEvents.OnEquipmentChanged += OnEquipmentOrSkillChanged;
            GameEvents.OnAbilityChanged += OnUpgraded;
            GameEvents.OnLevelUp += OnLevelUp;
        }

        private void OnDisable()
        {
            GameEvents.OnCharacterUpgraded -= OnUpgraded;
            GameEvents.OnEquipmentChanged -= OnEquipmentOrSkillChanged;
            GameEvents.OnAbilityChanged -= OnUpgraded;
            GameEvents.OnLevelUp -= OnLevelUp;
        }

        private void Start()
        {
            _lastMaxStamina = MaxStamina;
            _lastMaxHealth = MaxHealth;
            CurrentStamina = _lastMaxStamina;
            CurrentHealth = _lastMaxHealth;
            CurrentMana = MaxMana;
            GameEvents.RaiseStaminaChanged(CurrentStamina, _lastMaxStamina);
            GameEvents.RaiseHealthChanged(CurrentHealth, _lastMaxHealth);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_invulnTimer > 0f) _invulnTimer -= dt;
            _timeSinceLastDamage += dt;

            if (IsDead || IsRestingAtCampfire) return;

            float passiveStam = StatCalculator.GetPassiveStaminaRegenPerSec(GameState.Instance);
            // Boss Adrenaline: steady stamina recovery during active boss duels so early-game heroes
            // never run permanently dry of stamina mid-fight far from the Starter Campfire!
            bool inBossFight = WorldBossEntity.ActiveEngagedBossTier > 0 ||
                               GrieferFinalBoss.IsFightActive ||
                               (WorldSpawner.Instance != null && WorldSpawner.Instance.ActiveFinalBoss != null);
            if (inBossFight)
                passiveStam = Mathf.Max(passiveStam, 6.5f);

            if (passiveStam > 0.01f && CurrentStamina < MaxStamina)
            {
                CurrentStamina = Mathf.Min(MaxStamina, CurrentStamina + passiveStam * dt);
                GameEvents.RaiseStaminaChanged(CurrentStamina, MaxStamina);
            }

            // Gentle out-of-combat Health regeneration (kicks in 4.0s after taking damage)
            double maxHp = MaxHealth;
            if (_timeSinceLastDamage >= 4.0f && CurrentHealth < maxHp)
            {
                double hpRegen = StatCalculator.GetPassiveHealthRegenPerSec(GameState.Instance);
                CurrentHealth = Math.Min(maxHp, CurrentHealth + hpRegen * dt);
                GameEvents.RaiseHealthChanged(CurrentHealth, maxHp);
            }
        }

        public void RestoreFromUltimate(float dt, int priestUltRank = 1)
        {
            if (IsDead || priestUltRank <= 0) return;
            float rank = Mathf.Clamp(priestUltRank, 1, 5);
            double maxHp = MaxHealth;
            if (CurrentHealth < maxHp)
            {
                CurrentHealth = Math.Min(maxHp, CurrentHealth + maxHp * (0.02 * rank) * dt);
                GameEvents.RaiseHealthChanged(CurrentHealth, maxHp);
            }
            float maxStam = MaxStamina;
            if (CurrentStamina < maxStam)
            {
                float stamRate = maxStam * (0.02f * rank) + 6f * rank;
                CurrentStamina = Mathf.Min(maxStam, CurrentStamina + stamRate * dt);
                GameEvents.RaiseStaminaChanged(CurrentStamina, maxStam);
            }
        }

        public bool TakeDamage(double rawDamage, int attackerTier, Vector3 hitDir, string sourceName = "Wild Boar", bool bypassIframes = false)
        {
            if (IsDead || rawDamage <= 0.0 || StatCalculator.DevGodMode) return false;
            if (!bypassIframes && _invulnTimer > 0f) return false;

            // Starter Campfire sanctuary protects against normal forest boars, while Boss siege attacks (tier >= 6) still hit!
            if (IsRestingAtCampfire && attackerTier < 6) return false;

            float dr = StatCalculator.GetDamageReductionFraction(GameState.Instance, attackerTier);
            double finalDmg = Math.Max(1.0, Math.Round(rawDamage * (1.0 - dr)));

            CurrentHealth = Math.Max(0.0, CurrentHealth - finalDmg);
            _timeSinceLastDamage = 0f;
            _invulnTimer = attackerTier >= 6 ? 0.35f : 0.24f;

            GameEvents.RaiseHealthChanged(CurrentHealth, MaxHealth);
            GameEvents.RaisePlayerDamaged(finalDmg, rawDamage, dr, hitDir, sourceName);

            GameEvents.RaiseFloatingText(
                transform.position + Vector3.up * 2.15f,
                $"-{BigNum.Format(finalDmg)}",
                new Color(1.0f, 0.28f, 0.24f),
                attackerTier >= 6);

            // Subtle defensive knockback impulse on heavy boss hits
            if (hitDir.sqrMagnitude > 0.001f && attackerTier >= 6)
            {
                var cc = GetComponent<CharacterController>();
                if (cc != null && cc.enabled)
                {
                    Vector3 push = new Vector3(hitDir.x, 0f, hitDir.z).normalized * 1.15f;
                    cc.Move(push);
                }
            }

            if (CurrentHealth <= 0.0)
                TriggerCollapse();

            return true;
        }

        public void TriggerCollapse()
        {
            if (IsDead) return;
            if (_collapseRoutine != null) StopCoroutine(_collapseRoutine);
            _collapseRoutine = StartCoroutine(CollapseAndRespawnRoutine());
        }

        private IEnumerator CollapseAndRespawnRoutine()
        {
            IsDead = true;
            CurrentHealth = 0.0;
            GameEvents.RaiseHealthChanged(0.0, MaxHealth);

            Vector3 deathPos = transform.position;
            int droppedCount = 0;

            var carry = PlayerCarryInventory.Instance;
            if (carry != null && carry.TotalCarriedCount > 0)
            {
                var dropped = carry.ExtractAllCarriedEntries();
                droppedCount = dropped.Count;
                DeathLootPile.SpawnOrReplace(deathPos, dropped);
                GameState.Instance?.SaveActiveDeathLoot(deathPos, dropped);
            }

            GameEvents.RaisePlayerCollapsed(deathPos, droppedCount);

            // Collapse animation: slump hero briefly onto the ground before respawning at Starter Camp
            var visual = transform.Find("HeroVisualRoot") ?? (transform.childCount > 0 ? transform.GetChild(0) : null);
            Quaternion origLocalRot = visual != null ? visual.localRotation : Quaternion.identity;
            float elapsed = 0f;
            const float collapseDur = 0.45f;
            while (elapsed < collapseDur)
            {
                elapsed += Time.deltaTime;
                if (visual != null)
                {
                    float p = Mathf.Clamp01(elapsed / collapseDur);
                    visual.localRotation = Quaternion.Slerp(origLocalRot, origLocalRot * Quaternion.Euler(78f, 0f, 0f), p);
                }
                yield return null;
            }

            yield return new WaitForSeconds(1.65f);

            if (visual != null)
                visual.localRotation = origLocalRot;

            // Respawn safely at Starter Camp hearthstone spot with full Health & Stamina + brief spawn grace!
            var tpc = GetComponent<ThirdPersonController>();
            tpc?.TeleportTo(new Vector3(0f, 0.1f, -4.6f));
            PlayerCombatGatherer.Instance?.ResetCooldowns();

            IsDead = false;
            _invulnTimer = 2.5f;
            _timeSinceLastDamage = 99f;
            RefillFull();

            GameEvents.RaiseFloatingText(
                transform.position + Vector3.up * 2.35f,
                droppedCount > 0 ? "RESPAWNED AT CAMP · RECOVER YOUR PACK!" : "RESPAWNED AT STARTER CAMP",
                Palette.XpGold,
                true);

            _collapseRoutine = null;
        }

        public bool TryConsumeStamina(float amount)
        {
            if (IsDead) return false;
            if (DevInfiniteStamina) return true;
            if (CurrentStamina + 0.001f < amount)
            {
                if (Time.unscaledTime - _lastWarningTime >= exhaustedWarningCooldown)
                {
                    _lastWarningTime = Time.unscaledTime;
                    GameEvents.RaiseExhaustedSwing();
                    GameEvents.RaiseFloatingText(
                        transform.position + Vector3.up * 2.15f,
                        "Out of Stamina! Rest at Campfire",
                        Palette.StaminaLow,
                        true);
                }
                return false;
            }

            CurrentStamina = Mathf.Max(0f, CurrentStamina - amount);
            GameEvents.RaiseStaminaChanged(CurrentStamina, MaxStamina);
            return true;
        }

        public void SetRestingAtCampfire(bool resting)
        {
            if (IsRestingAtCampfire == resting) return;
            IsRestingAtCampfire = resting;
            GameEvents.RaiseCampfireRestChanged(resting);

            if (resting && (CurrentStamina < MaxStamina - 0.5f || CurrentHealth < MaxHealth - 0.5))
            {
                GameEvents.RaiseFloatingText(
                    transform.position + Vector3.up * 2.2f,
                    "Warming by Campfire (+HP & +Stamina)",
                    Palette.StaminaWarm,
                    false);
            }
        }

        public void RestoreAtCampfire(float deltaTime)
        {
            if (IsDead) return;

            float maxStam = MaxStamina;
            float stamRate = StatCalculator.GetCampfireStaminaRegenPerSec(GameState.Instance);

            if (CurrentStamina < maxStam)
            {
                CurrentStamina = Mathf.Min(maxStam, CurrentStamina + stamRate * deltaTime);
                GameEvents.RaiseStaminaChanged(CurrentStamina, maxStam);
            }

            double maxHp = MaxHealth;
            double hpRate = StatCalculator.GetCampfireHealthRegenPerSec(GameState.Instance);
            if (CurrentHealth < maxHp)
            {
                CurrentHealth = Math.Min(maxHp, CurrentHealth + hpRate * deltaTime);
                GameEvents.RaiseHealthChanged(CurrentHealth, maxHp);
            }

            if (CurrentMana < MaxMana)
                CurrentMana = Mathf.Min(MaxMana, CurrentMana + 12f * deltaTime);
        }

        public void RefillFull()
        {
            _lastMaxStamina = MaxStamina;
            _lastMaxHealth = MaxHealth;
            CurrentStamina = _lastMaxStamina;
            CurrentHealth = _lastMaxHealth;
            CurrentMana = MaxMana;
            GameEvents.RaiseStaminaChanged(CurrentStamina, _lastMaxStamina);
            GameEvents.RaiseHealthChanged(CurrentHealth, _lastMaxHealth);
        }

        private void OnEquipmentOrSkillChanged() => OnUpgraded(string.Empty);

        private void OnUpgraded(string id)
        {
            float newMaxStam = MaxStamina;
            if (newMaxStam > _lastMaxStamina)
                CurrentStamina = Mathf.Min(newMaxStam, CurrentStamina + (newMaxStam - _lastMaxStamina));
            else if (CurrentStamina > newMaxStam)
                CurrentStamina = newMaxStam;
            _lastMaxStamina = newMaxStam;
            GameEvents.RaiseStaminaChanged(CurrentStamina, newMaxStam);

            double newMaxHp = MaxHealth;
            if (!IsDead)
            {
                if (newMaxHp > _lastMaxHealth)
                    CurrentHealth = Math.Min(newMaxHp, CurrentHealth + (newMaxHp - _lastMaxHealth));
                else if (CurrentHealth > newMaxHp)
                    CurrentHealth = newMaxHp;
            }
            _lastMaxHealth = newMaxHp;
            GameEvents.RaiseHealthChanged(CurrentHealth, newMaxHp);
        }

        private void OnLevelUp(int newLevel)
        {
            // Reward level-up with a full Health & Stamina refresh!
            if (!IsDead)
                RefillFull();
        }
    }
}
