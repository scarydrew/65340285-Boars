using Incremental.Core;
using UnityEngine;

namespace Incremental.Player
{
    /// <summary>
    /// Juicy spiral warp-in animation that launches picked-up boars, hams, logs, and stones
    /// in a spinning, glowing arc straight into the Hero's equipped 3D Backpack!
    /// </summary>
    public sealed class BackpackWarpEffect : MonoBehaviour
    {
        private Vector3 _startPos;
        private Vector3 _startScale;
        private HeroEquipmentVisuals _targetHero;
        private float _age;
        private float _duration = 0.34f;
        private float _arcHeight = 1.35f;
        private float _spiralDir = 1f;
        private Vector3 _spinAxis;

        public static void SpawnWarp(GameObject visualClone, Vector3 startPos, HeroEquipmentVisuals targetHero)
        {
            if (visualClone == null || targetHero == null) return;
            foreach (var c in visualClone.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var rb in visualClone.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);
            foreach (var mb in visualClone.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(mb);

            visualClone.transform.position = startPos;
            var fx = visualClone.AddComponent<BackpackWarpEffect>();
            fx._startPos = startPos;
            fx._startScale = visualClone.transform.localScale;
            fx._targetHero = targetHero;
            fx._duration = Random.Range(0.28f, 0.40f);
            fx._arcHeight = Random.Range(1.05f, 1.65f);
            fx._spiralDir = Random.value > 0.5f ? 1f : -1f;
            fx._spinAxis = new Vector3(Random.Range(-1f, 1f), 1.5f, Random.Range(-1f, 1f)).normalized;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / _duration);
            if (_targetHero == null)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 endPos = _targetHero.GetBackpackWorldPoint();
            float ease = Ease.OutCubic(t);
            Vector3 p = Vector3.Lerp(_startPos, endPos, ease);

            // Playful upward parabola + tightening spiral vortex into the backpack mouth!
            float bell = Mathf.Sin(t * Mathf.PI);
            p.y += bell * _arcHeight;
            float spiralR = bell * 0.45f * (1f - t);
            float ang = t * Mathf.PI * 3.5f * _spiralDir;
            p.x += Mathf.Cos(ang) * spiralR;
            p.z += Mathf.Sin(ang) * spiralR;

            transform.position = p;
            transform.Rotate(_spinAxis, 720f * Time.deltaTime, Space.Self);

            // Brief pop-up then rapid shrink as it warps inside the pack!
            float scaleMult = t < 0.2f ? Mathf.Lerp(1f, 1.18f, t / 0.2f) : Mathf.Lerp(1.18f, 0.04f, (t - 0.2f) / 0.8f);
            transform.localScale = _startScale * scaleMult;

            if (t >= 1f)
            {
                _targetHero.PulseBackpackBounce();
                Destroy(gameObject);
            }
        }
    }
}
