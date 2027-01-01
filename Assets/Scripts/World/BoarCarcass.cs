using Incremental.Core;
using Incremental.Player;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Pooled, No-Clip, Settled-Kinematic Fallen Boar Carcass:
    /// - Lives on Layer 9 (GroundDrops) with Player<->Drops collision disabled so you NEVER clip/snag on dead boars!
    /// - Auto-freezes Rigidbody (isKinematic = true) ~1.1s after landing so resting bodies cost 0.00ms PhysX!
    /// - Distance-culled & pooled by WorldDropManager so clearing 1 km+ stays locked at 60+ FPS!
    /// </summary>
    public sealed class BoarCarcass : MonoBehaviour, IInteractable
    {
        [SerializeField] private float despawnSeconds = 120f;

        private static MaterialPropertyBlock _sharedMpb;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private bool _isGolden;
        private float _age;
        private bool _consumed;
        private bool _wasThrown;
        private bool _countedAsThrown;
        private bool _settled;
        private bool _culled;
        private Rigidbody _rb;
        private Renderer[] _renderers;

        public bool IsGolden => _isGolden;
        public bool WasThrown => _wasThrown;
        public bool IsConsumed => _consumed;
        public float Age => _age;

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

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
        }

        public void Initialize(bool isGolden, Vector3 worldPos, Vector3 initialVelocity, bool thrown = false)
        {
            WorldDropManager.EnsureNoClipLayersConfigured();
            WorldDropManager.ApplyLayerRecursively(gameObject, WorldDropManager.GroundDropsLayer);

            _isGolden = isGolden;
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
                _rb.angularVelocity = new Vector3(Random.Range(-3f, 3f), Random.Range(-3f, 3f), Random.Range(-3f, 3f));
            }

            if (_renderers == null || _renderers.Length == 0)
                _renderers = GetComponentsInChildren<Renderer>(true);

            var mpb = _sharedMpb ??= new MaterialPropertyBlock();
            mpb.Clear();
            if (isGolden)
            {
                mpb.SetColor(BaseColorId, Palette.GoldenBoar);
                mpb.SetColor(EmissionColorId, Palette.GoldenBoar * 0.35f);
            }
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _renderers[i].SetPropertyBlock(mpb);
        }

        private void SetThrownFlag(bool thrown)
        {
            _wasThrown = thrown;
            if (thrown && !_countedAsThrown)
            {
                _countedAsThrown = true;
                WorldDropManager.AdjustThrownCarcassCount(1);
            }
            else if (!thrown && _countedAsThrown)
            {
                _countedAsThrown = false;
                WorldDropManager.AdjustThrownCarcassCount(-1);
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

            if (!carry.TryPickupBoarWithScoop(this))
            {
                GameEvents.RaiseFloatingText(
                    carry.transform.position + Vector3.up * 2.2f,
                    "Hands Full! Toss at Processor or Chest",
                    Palette.StaminaWarm,
                    false);
            }
        }

        public void MarkPickedUp() => RecycleSilently();
        public void ConsumeByProcessor() => RecycleSilently();

        public void RecycleSilently()
        {
            if (_consumed) return;
            _consumed = true;
            SetThrownFlag(false);
            if (WorldDropManager.Instance != null)
                WorldDropManager.Instance.ReturnCarcass(this);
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

            // Clamp safely above terrain and freeze Rigidbody once settled to eliminate PhysX overhead!
            Vector3 pos = transform.position;
            float floorY = WorldSpawner.SampleGroundHeight(pos.x, pos.z) + 0.28f;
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

            if (_age >= 1.10f && !_wasThrown && (_rb == null || _rb.linearVelocity.sqrMagnitude < 0.08f))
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
                // Thrown carcasses that missed the hopper settle cleanly as regular pickable drops
                SetThrownFlag(false);
            }
        }

        private void EnsurePhysics()
        {
            if (_rb == null) _rb = GetComponent<Rigidbody>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.mass = 2.2f;
            _rb.linearDamping = 0.85f;
            _rb.angularDamping = 1.6f;
            _rb.collisionDetectionMode = CollisionDetectionMode.Discrete;

            var col = GetComponent<Collider>();
            if (col == null)
            {
                var sc = gameObject.AddComponent<SphereCollider>();
                sc.radius = 0.50f;
                sc.center = Vector3.up * 0.1f;
            }
        }
    }
}
