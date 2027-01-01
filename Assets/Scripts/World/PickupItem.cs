using Incremental.Core;
using Incremental.Player;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Bouncing 3D drop orb for Wood & Stone (double-precision yield values, terrain-height aware).
    /// </summary>
    public sealed class PickupItem : MonoBehaviour
    {
        private static MaterialPropertyBlock _sharedMpb;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private ResourceType _resourceType;
        private double _amount = 1.0;
        private Vector3 _velocity;
        private float _age;
        private bool _collected;
        private Transform _player;
        private Renderer _renderer;

        public void Initialize(ResourceType type, double amount, Vector3 origin)
        {
            _resourceType = type;
            _amount = System.Math.Max(1.0, amount);
            transform.position = origin;

            Vector2 horizontal = Random.insideUnitCircle.normalized * Random.Range(1.4f, 2.8f);
            _velocity = new Vector3(horizontal.x, Random.Range(4.0f, 5.6f), horizontal.y);
            _age = 0f;
            _collected = false;

            _renderer = GetComponentInChildren<Renderer>();
            if (_renderer != null)
            {
                var mpb = _sharedMpb ??= new MaterialPropertyBlock();
                mpb.Clear();
                Color c = GetColorFor(type);
                mpb.SetColor(BaseColorId, c);
                mpb.SetColor(EmissionColorId, c * 0.55f);
                _renderer.SetPropertyBlock(mpb);
            }

            _player = WorldSpawner.PlayerTransform;
            if (_player == null)
            {
                var playerCtrl = FindAnyObjectByType<ThirdPersonController>();
                if (playerCtrl != null)
                    _player = playerCtrl.transform;
            }
        }

        private void Update()
        {
            if (_collected) return;

            float dt = Time.deltaTime;
            _age += dt;

            float groundY = WorldSpawner.SampleGroundHeight(transform.position.x, transform.position.z) + 0.34f;

            if (transform.position.y > groundY || _velocity.y > 0f)
            {
                _velocity.y -= 16f * dt;
                Vector3 pos = transform.position + _velocity * dt;
                if (pos.y <= groundY)
                {
                    pos.y = groundY;
                    _velocity.y = Mathf.Abs(_velocity.y) * 0.35f;
                    if (_velocity.y < 0.8f) _velocity.y = 0f;
                    _velocity.x *= 0.45f;
                    _velocity.z *= 0.45f;
                }
                transform.position = pos;
            }
            else
            {
                transform.position = new Vector3(
                    transform.position.x,
                    groundY + Mathf.Sin(_age * 5f) * 0.08f,
                    transform.position.z);
            }

            transform.Rotate(0f, 150f * dt, 0f, Space.World);

            if (_age >= 0.22f && _player != null)
            {
                Vector3 targetPos = _player.position + Vector3.up * 0.9f;
                Vector3 toPlayer = targetPos - transform.position;
                float dist = toPlayer.magnitude;
                float magnetRadius = StatCalculator.GetPickupMagnetRadius(GameState.Instance);

                if (dist <= magnetRadius)
                {
                    float pullSpeed = Mathf.Lerp(17f, 9f, dist / Mathf.Max(0.1f, magnetRadius));
                    transform.position = Vector3.MoveTowards(transform.position, targetPos, pullSpeed * dt);
                    if (dist <= 0.85f)
                        Collect();
                }
            }
        }

        private void Collect()
        {
            if (_collected) return;
            _collected = true;

            GameState.Instance?.AddResource(_resourceType, _amount);

            string amtStr = BigNum.Format(_amount);
            string label = _resourceType switch
            {
                ResourceType.Meat => $"+{amtStr} Meat",
                ResourceType.Wood => $"+{amtStr} Wood",
                _ => $"+{amtStr} Stone"
            };

            Vector3 popupPos = _player != null
                ? _player.position + Vector3.up * 2.1f + new Vector3(Random.Range(-0.4f, 0.4f), 0f, 0f)
                : transform.position + Vector3.up * 0.8f;

            GameEvents.RaiseFloatingText(popupPos, label, GetColorFor(_resourceType), _amount >= 5.0);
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
