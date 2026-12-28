using Incremental.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Player
{
    /// <summary>
    /// Manages player Stamina (active in Milestone 1) plus Health and Mana pools
    /// ready for future aggressive enemies and RPG classes.
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class PlayerVitals : MonoBehaviour
    {
        public static PlayerVitals Instance { get; private set; }
        public static bool DevInfiniteStamina { get; set; }

        [Header("Stamina")]
        [SerializeField] private float exhaustedWarningCooldown = 1.1f;

        // Future-ready vitals for aggressive enemies & Mage/Cleric/Warrior/Rogue classes
        public float MaxHealth { get; private set; } = 100f;
        public float CurrentHealth { get; private set; } = 100f;
        public float MaxMana { get; private set; } = 50f;
        public float CurrentMana { get; private set; } = 50f;

        public float MaxStamina => StatCalculator.GetMaxStamina(GameState.Instance);
        public float CurrentStamina { get; private set; }
        public bool IsRestingAtCampfire { get; private set; }
        public float PunchStaminaCost => StatCalculator.GetPunchStaminaCost(GameState.Instance);

        private float _lastWarningTime = -10f;
        private float _lastMaxStamina;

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
            GameEvents.OnLevelUp += OnLevelUp;
        }

        private void OnDisable()
        {
            GameEvents.OnCharacterUpgraded -= OnUpgraded;
            GameEvents.OnLevelUp -= OnLevelUp;
        }

        private void Start()
        {
            _lastMaxStamina = MaxStamina;
            CurrentStamina = _lastMaxStamina;
            CurrentHealth = MaxHealth;
            CurrentMana = MaxMana;
            GameEvents.RaiseStaminaChanged(CurrentStamina, _lastMaxStamina);
        }

        private void Update()
        {
            if (IsRestingAtCampfire) return;
            float passive = StatCalculator.GetPassiveStaminaRegenPerSec(GameState.Instance);
            if (passive > 0.01f && CurrentStamina < MaxStamina)
            {
                CurrentStamina = Mathf.Min(MaxStamina, CurrentStamina + passive * Time.deltaTime);
                GameEvents.RaiseStaminaChanged(CurrentStamina, MaxStamina);
            }
        }

        public bool TryConsumeStamina(float amount)
        {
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

            if (resting && CurrentStamina < MaxStamina - 0.5f)
            {
                GameEvents.RaiseFloatingText(
                    transform.position + Vector3.up * 2.2f,
                    "Resting by Campfire",
                    Palette.StaminaWarm,
                    false);
            }
        }

        public void RestoreAtCampfire(float deltaTime)
        {
            float maxStam = MaxStamina;
            float regenRate = StatCalculator.GetCampfireStaminaRegenPerSec(GameState.Instance);

            if (CurrentStamina < maxStam)
            {
                CurrentStamina = Mathf.Min(maxStam, CurrentStamina + regenRate * deltaTime);
                GameEvents.RaiseStaminaChanged(CurrentStamina, maxStam);
            }

            // Future-ready: campfire will also restore Health and Mana
            if (CurrentHealth < MaxHealth)
                CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + 18f * deltaTime);
            if (CurrentMana < MaxMana)
                CurrentMana = Mathf.Min(MaxMana, CurrentMana + 12f * deltaTime);
        }

        public void RefillFull()
        {
            CurrentStamina = MaxStamina;
            CurrentHealth = MaxHealth;
            CurrentMana = MaxMana;
            GameEvents.RaiseStaminaChanged(CurrentStamina, MaxStamina);
        }

        private void OnUpgraded(string id)
        {
            float newMax = MaxStamina;
            if (newMax > _lastMaxStamina)
            {
                CurrentStamina = Mathf.Min(newMax, CurrentStamina + (newMax - _lastMaxStamina));
            }
            else if (CurrentStamina > newMax)
            {
                CurrentStamina = newMax;
            }
            _lastMaxStamina = newMax;
            GameEvents.RaiseStaminaChanged(CurrentStamina, newMax);
        }

        private void OnLevelUp(int newLevel)
        {
            // Reward level-up with a refreshing burst of stamina!
            RefillFull();
        }
    }
}
