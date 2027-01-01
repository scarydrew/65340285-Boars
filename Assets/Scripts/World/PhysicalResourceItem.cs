using Incremental.Core;
using Incremental.Player;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Pooled, No-Clip, Settled-Kinematic & Auto-Merging Physical Resource Drop (Meat, Wood Log, or Stone Chunk):
    /// - Lives on Layer 9 (GroundDrops) with Player<->Drops collision disabled so you NEVER clip on loose drops!
    /// - Freezes Rigidbody once settled on terrain (0.00ms PhysX cost) and auto-stacks nearby drops!
    /// - Distance-culled & pooled by WorldDropManager for rock-solid 60+ FPS!
    /// </summary>
    public sealed class PhysicalResourceItem : MonoBehaviour, IInteractable
    {
        [SerializeField] private ResourceType resourceType = ResourceType.Meat;
        [SerializeField] private float despawnSeconds = 150f;

        private double _value = 1.0;
        private float _age;
        private bool _consumed;
        private bool _wasThrown;
        private bool _countedAsThrown;
        private bool _settled;
        private bool _culled;
        private Rigidbody _rb;
        private Renderer[] _renderers;

        public ResourceType ResourceType => resourceType;
        public double Value => _value;
        public bool WasThrown => _wasThrown;
        public bool IsConsumed => _consumed;
        public float Age => _age;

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

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
        }

        public void Initialize(ResourceType type, double value, Vector3 worldPos, Vector3 initialVelocity, bool thrown = false)
        {
            WorldDropManager.EnsureNoClipLayersConfigured();
            WorldDropManager.ApplyLayerRecursively(gameObject, WorldDropManager.GroundDropsLayer);

            resourceType = type;
            _value = System.Math.Max(1.0, value);
            _age = 0f;
            _consumed = false;
            SetThrownFlag(thrown);
            _settled = false;
            SetVisualCulled(false);
            transform.position = worldPos;

            EnsurePhysics();
            if (_rb != null)
            {
                _rb.isKinematic = false;
                _rb.detectCollisions = true;
                _rb.linearVelocity = initialVelocity;
                _rb.angularVelocity = new Vector3(
                    Random.Range(-5f, 5f),
                    Random.Range(-5f, 5f),
                    Random.Range(-5f, 5f));
            }
        }

        private void SetThrownFlag(bool thrown)
        {
            _wasThrown = thrown;
            if (thrown && !_countedAsThrown)
            {
                _countedAsThrown = true;
                WorldDropManager.AdjustThrownResourceCount(1);
            }
            else if (!thrown && _countedAsThrown)
            {
                _countedAsThrown = false;
                WorldDropManager.AdjustThrownResourceCount(-1);
            }
        }

        public void AddStackedValue(double extra)
        {
            if (extra > 0.0)
            {
                _value += extra;
                _age = Mathf.Min(_age, 5f); // Refresh lifetime slightly when absorbing a nearby drop
            }
        }

        public void SetVisualCulled(bool culled)
        {
            if (_culled == culled) return;
            _culled = culled;
            if (_renderers == null) _renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _renderers[i].enabled = !culled;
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

        public void MarkPickedUp() => RecycleSilently();
        public void ConsumeByChest() => RecycleSilently();

        public void RecycleSilently()
        {
            if (_consumed) return;
            _consumed = true;
            SetThrownFlag(false);
            if (WorldDropManager.Instance != null)
                WorldDropManager.Instance.ReturnResource(this);
            else
                Destroy(gameObject);
        }

        internal void TickDrop(float dt)
        {
            if (_consumed) return;
            _age += dt;
            if (_age >= despawnSeconds)
            {
                RecycleSilently();
                return;
            }

            if (_settled) return;

            Vector3 pos = transform.position;
            float floorY = WorldSpawner.SampleGroundHeight(pos.x, pos.z) + 0.20f;
            if (pos.y < floorY)
            {
                transform.position = new Vector3(pos.x, floorY, pos.z);
                if (_rb != null && _rb.linearVelocity.y < 0f)
                {
                    var v = _rb.linearVelocity;
                    v.y = 0f;
                    _rb.linearVelocity = v;
                }
            }

            if (_age >= 1.05f && !_wasThrown && (_rb == null || _rb.linearVelocity.sqrMagnitude < 0.08f))
            {
                _settled = true;
                if (_rb != null)
                {
                    _rb.linearVelocity = Vector3.zero;
                    _rb.angularVelocity = Vector3.zero;
                    _rb.isKinematic = true;
                }
            }
            else if (_age >= 2.2f && _wasThrown)
            {
                SetThrownFlag(false);
            }
        }

        private void EnsurePhysics()
        {
            if (_rb == null) _rb = GetComponent<Rigidbody>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.mass = resourceType == ResourceType.Stone ? 1.6f : 1.0f;
            _rb.linearDamping = 0.75f;
            _rb.angularDamping = 1.5f;
            _rb.collisionDetectionMode = CollisionDetectionMode.Discrete;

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
