using Incremental.Core;
using Incremental.Player;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Bouncing 3D drop orb (Meat, Wood, or Stone) that pops out of defeated targets
    /// and magnet-zips into the player for crisp incremental pickup dopamine.
    /// </summary>
    public sealed class PickupItem : MonoBehaviour
    {
        private ResourceType _resourceType;
        private int _amount = 1;
        private Vector3 _velocity;
        private float _age;
        private bool _collected;
        private Transform _player;
        private Renderer _renderer;

        private const float GroundY = 0.32f;

        public void Initialize(ResourceType type, int amount, Vector3 origin)
        {
            _resourceType = type;
            _amount = Mathf.Max(1, amount);
            transform.position = origin;

            Vector2 horizontal = Random.insideUnitCircle.normalized * Random.Range(1.4f, 2.8f);
            _velocity = new Vector3(horizontal.x, Random.Range(4.0f, 5.6f), horizontal.y);
            _age = 0f;
            _collected = false;

            _renderer = GetComponentInChildren<Renderer>();
            if (_renderer != null)
            {
                var mpb = new MaterialPropertyBlock();
                Color c = GetColorFor(type);
                mpb.SetColor("_BaseColor", c);
                mpb.SetColor("_EmissionColor", c * 0.55f);
                _renderer.SetPropertyBlock(mpb);
            }

            var playerCtrl = FindAnyObjectByType<ThirdPersonController>();
            if (playerCtrl != null)
                _player = playerCtrl.transform;
        }

        private void Update()
        {
            if (_collected) return;

            float dt = Time.deltaTime;
            _age += dt;

            // Arc bounce onto ground
            if (transform.position.y > GroundY || _velocity.y > 0f)
            {
                _velocity.y -= 16f * dt;
                Vector3 pos = transform.position + _velocity * dt;
                if (pos.y <= GroundY)
                {
                    pos.y = GroundY;
                    _velocity.y = Mathf.Abs(_velocity.y) * 0.35f;
                    if (_velocity.y < 0.8f) _velocity.y = 0f;
                    _velocity.x *= 0.45f;
                    _velocity.z *= 0.45f;
                }
                transform.position = pos;
            }
            else
            {
                // Gentle hover & spin
                transform.position = new Vector3(
                    transform.position.x,
                    GroundY + Mathf.Sin(_age * 5f) * 0.08f,
                    transform.position.z);
            }

            transform.Rotate(0f, 150f * dt, 0f, Space.World);

            // Magnet toward player after a brief pop-out delay
            if (_age >= 0.22f && _player != null)
            {
                Vector3 targetPos = _player.position + Vector3.up * 0.9f;
                Vector3 toPlayer = targetPos - transform.position;
                float dist = toPlayer.magnitude;
                float magnetRadius = StatCalculator.GetPickupMagnetRadius(GameState.Instance);

                if (dist <= magnetRadius)
                {
                    float pullSpeed = Mathf.Lerp(16f, 8f, dist / Mathf.Max(0.1f, magnetRadius));
                    transform.position = Vector3.MoveTowards(transform.position, targetPos, pullSpeed * dt);
                    if (dist <= 0.75f)
                        Collect();
                }
            }
        }

        private void Collect()
        {
            if (_collected) return;
            _collected = true;

            GameState.Instance?.AddResource(_resourceType, _amount);

            string label = _resourceType switch
            {
                ResourceType.Meat => $"+{_amount} Meat",
                ResourceType.Wood => $"+{_amount} Wood",
                _ => $"+{_amount} Stone"
            };

            Vector3 popupPos = _player != null
                ? _player.position + Vector3.up * 2.0f + new Vector3(Random.Range(-0.4f, 0.4f), 0f, 0f)
                : transform.position + Vector3.up * 0.8f;

            GameEvents.RaiseFloatingText(popupPos, label, GetColorFor(_resourceType), _amount >= 3);
            Destroy(gameObject);
        }

        public static Color GetColorFor(ResourceType type) => type switch
        {
            ResourceType.Meat => Palette.MeatRed,
            ResourceType.Wood => Palette.WoodBrown,
            _ => Palette.StoneGray
        };

        public static GameObject CreateRuntimePickup(Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "PickupOrb";
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.34f;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.AddComponent<PickupItem>();
            return go;
        }
    }
}
