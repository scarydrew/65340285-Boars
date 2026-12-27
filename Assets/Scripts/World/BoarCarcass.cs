using Incremental.Core;
using Incremental.Player;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Physical fallen boar corpse left on the ground when a boar dies.
    /// No auto-pickup: player manually presses [E] to pick it up into their hands
    /// (with Wide Scoop grabbing nearby carcasses once unlocked!) and manually tosses it
    /// into the Meat Processor hopper!
    /// </summary>
    public sealed class BoarCarcass : MonoBehaviour, IInteractable
    {
        [SerializeField] private float despawnSeconds = 180f;

        private bool _isGolden;
        private float _age;
        private bool _consumed;
        private bool _wasThrown;
        private Rigidbody _rb;

        public bool IsGolden => _isGolden;
        public bool WasThrown => _wasThrown;
        public bool IsConsumed => _consumed;

        public string PromptText
        {
            get
            {
                var carry = PlayerCarryInventory.Instance;
                if (carry != null && !carry.CanCarryMore)
                    return $"Hands Full ({carry.TotalCarriedCount}/{carry.MaxCarryCapacity})! Toss at Processor or Chest ([Q] / RMB)";
                return _isGolden ? "[E] Pick Up Golden Boar" : "[E] Pick Up Boar";
            }
        }

        public Vector3 InteractPosition => transform.position;
        public bool IsInteractAvailable => !_consumed && _age >= 0.14f;

        public void Initialize(bool isGolden, Vector3 worldPos, Vector3 initialVelocity, bool thrown = false)
        {
            _isGolden = isGolden;
            _age = 0f;
            _consumed = false;
            _wasThrown = thrown;
            transform.position = worldPos;

            EnsurePhysics();
            if (_rb != null)
            {
                _rb.linearVelocity = initialVelocity;
                _rb.angularVelocity = new Vector3(Random.Range(-3f, 3f), Random.Range(-3f, 3f), Random.Range(-3f, 3f));
            }

            if (isGolden)
            {
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", Palette.GoldenBoar);
                mpb.SetColor("_EmissionColor", Palette.GoldenBoar * 0.35f);
                foreach (var r in GetComponentsInChildren<Renderer>(true))
                    r.SetPropertyBlock(mpb);
            }
        }

        public void Interact()
        {
            if (_consumed) return;
            var carry = PlayerCarryInventory.Instance;
            if (carry == null) return;

            if (!carry.TryPickupBoarWithScoop(this))
            {
                GameEvents.RaiseFloatingText(
                    carry.transform.position + Vector3.up * 2.2f,
                    "Hands Full! Toss at Processor or Chest",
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

        public void ConsumeByProcessor()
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

            // Safety floor clamp so physics never clips under terrain
            float floorY = WorldSpawner.SampleGroundHeight(transform.position.x, transform.position.z) + 0.32f;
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
            _rb.mass = 2.2f;
            _rb.linearDamping = 0.65f;
            _rb.angularDamping = 1.4f;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            var col = GetComponent<Collider>();
            if (col == null)
            {
                var sc = gameObject.AddComponent<SphereCollider>();
                sc.radius = 0.52f;
                sc.center = Vector3.up * 0.1f;
            }
        }
    }
}
