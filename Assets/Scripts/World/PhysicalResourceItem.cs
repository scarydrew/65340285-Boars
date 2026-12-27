using Incremental.Core;
using Incremental.Player;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Physical ground/thrown resource drop (Meat, Wood Log, or Stone Chunk).
    /// No auto-magnet: the player manually presses [E] to pick it up into their hands
    /// (with Wide Scoop sweeping nearby items once upgraded!) and manually tosses it
    /// into the Camp Storage Chest!
    /// </summary>
    public sealed class PhysicalResourceItem : MonoBehaviour, IInteractable
    {
        [SerializeField] private ResourceType resourceType = ResourceType.Meat;
        [SerializeField] private float despawnSeconds = 240f;

        private double _value = 1.0;
        private float _age;
        private bool _consumed;
        private bool _wasThrown;
        private Rigidbody _rb;

        public ResourceType ResourceType => resourceType;
        public double Value => _value;
        public bool WasThrown => _wasThrown;
        public bool IsConsumed => _consumed;

        public string DisplayName => resourceType switch
        {
            ResourceType.Meat => "Meat",
            ResourceType.Wood => "Wood Log",
            _ => "Stone"
        };

        public string PromptText
        {
            get
            {
                var carry = PlayerCarryInventory.Instance;
                if (carry != null && !carry.CanCarryMore)
                    return $"Hands Full ({carry.TotalCarriedCount}/{carry.MaxCarryCapacity})! Toss into Storage Chest ([Q] / RMB)";

                return _value > 1.0
                    ? $"[E] Pick Up {DisplayName} (x{BigNum.Format(_value)})"
                    : $"[E] Pick Up {DisplayName}";
            }
        }

        public Vector3 InteractPosition => transform.position;
        public bool IsInteractAvailable => !_consumed && _age >= 0.14f;

        public void Initialize(ResourceType type, double value, Vector3 worldPos, Vector3 initialVelocity, bool thrown = false)
        {
            resourceType = type;
            _value = System.Math.Max(1.0, value);
            _age = 0f;
            _consumed = false;
            _wasThrown = thrown;
            transform.position = worldPos;

            EnsurePhysics();
            if (_rb != null)
            {
                _rb.linearVelocity = initialVelocity;
                _rb.angularVelocity = new Vector3(
                    Random.Range(-5f, 5f),
                    Random.Range(-5f, 5f),
                    Random.Range(-5f, 5f));
            }
        }

        public void Interact()
        {
            if (_consumed) return;
            var carry = PlayerCarryInventory.Instance;
            if (carry == null) return;

            if (!carry.TryPickupResourceWithScoop(this))
            {
                GameEvents.RaiseFloatingText(
                    carry.transform.position + Vector3.up * 2.2f,
                    "Hands Full! Toss into Storage Chest",
                    Palette.StaminaWarm,
                    false);
            }
        }

        public void MarkPickedUp()
        {
            if (_consumed) return;
            _consumed = true;
            Destroy(gameObject);
        }

        public void ConsumeByChest()
        {
            if (_consumed) return;
            _consumed = true;
            Destroy(gameObject);
        }

        private void Update()
        {
            if (_consumed) return;
            _age += Time.deltaTime;
            if (_age >= despawnSeconds)
            {
                Destroy(gameObject);
                return;
            }

            float floorY = WorldSpawner.SampleGroundHeight(transform.position.x, transform.position.z) + 0.22f;
            if (transform.position.y < floorY - 0.5f)
            {
                transform.position = new Vector3(transform.position.x, floorY, transform.position.z);
                if (_rb != null) _rb.linearVelocity = Vector3.zero;
            }
        }

        private void EnsurePhysics()
        {
            _rb = GetComponent<Rigidbody>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.mass = resourceType == ResourceType.Stone ? 1.6f : 1.0f;
            _rb.linearDamping = 0.55f;
            _rb.angularDamping = 1.25f;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            var col = GetComponent<Collider>();
            if (col == null)
            {
                var bc = gameObject.AddComponent<BoxCollider>();
                bc.size = resourceType == ResourceType.Wood
                    ? new Vector3(0.32f, 0.30f, 0.68f)
                    : new Vector3(0.46f, 0.28f, 0.38f);
            }
        }
    }
}
