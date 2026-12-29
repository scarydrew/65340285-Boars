using Incremental.Core;
using Incremental.Progression;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Harvestable, PERMANENTLY CLEARABLE Stylized Oak Tree (drops physical Wood Logs)
    /// or Stylized Rock (drops physical Stone Chunks).
    /// Trees and Rocks NEVER respawn — clearing them carves a permanent open frontier around camp!
    /// </summary>
    public sealed class ResourceNode : HitTargetBase
    {
        [Header("Physical Drop Prefabs")]
        public GameObject woodDropPrefab;
        public GameObject stoneDropPrefab;

        protected override bool AllowRespawn => false;

        protected override void Awake()
        {
            if (maxHp <= 0) maxHp = 80.0;
            popupHeight = kind == TargetKind.Tree ? 3.2f : 1.6f;
            base.Awake();
        }

        public void SetNodeKind(TargetKind nodeKind)
        {
            kind = nodeKind;
            maxHp = 72.0;
            respawnSeconds = 0f;
            popupHeight = nodeKind == TargetKind.Tree ? 3.2f : 1.6f;
            CurrentHp = maxHp;
        }

        public void ApplyEvolutionTier(BoarEvolutionTier tier)
        {
            double targetHp = kind == TargetKind.Tree ? tier.TreeHp : tier.RockHp;
            if (targetHp <= 0.0) targetHp = 72.0;
            maxHp = targetHp;
            CurrentHp = maxHp;
        }

        public void SetDropPrefabs(GameObject woodPrefab, GameObject stonePrefab)
        {
            woodDropPrefab = woodPrefab;
            stoneDropPrefab = stonePrefab;
        }

        protected override void OnPermanentlyDefeated()
        {
            if (SpawnRecordId >= 0)
                WorldSpawner.Instance?.NotifyNodeCleared(kind, SpawnRecordId);
        }

        protected override void SpawnDrops(ResourceType dropType, double dropCount)
        {
            int pieces = dropCount < 3.0 ? (int)System.Math.Max(1.0, System.Math.Round(dropCount)) : 3;
            double baseVal = System.Math.Floor(dropCount / pieces);
            double rem = dropCount - baseVal * pieces;

            GameObject prefab = dropType == ResourceType.Wood ? woodDropPrefab : stoneDropPrefab;
            Vector3 origin = WorldSpawner.SampleGroundPosition(transform.position) + Vector3.up * 0.95f;

            for (int i = 0; i < pieces; i++)
            {
                double val = baseVal + (i == 0 ? rem : 0.0);
                if (val <= 0) continue;

                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 spawnPos = origin + dir * Random.Range(0.25f, 0.75f);
                Vector3 vel = dir * Random.Range(1.8f, 3.4f) + Vector3.up * Random.Range(2.8f, 4.2f);

                if (WorldDropManager.Instance != null)
                {
                    WorldDropManager.Instance.SpawnResource(prefab, dropType, val, spawnPos, vel, thrown: false);
                }
                else
                {
                    GameObject obj = prefab != null
                        ? Instantiate(prefab, spawnPos, Random.rotation)
                        : CreateFallbackDrop(spawnPos, dropType);
                    var item = obj.GetComponent<PhysicalResourceItem>() ?? obj.AddComponent<PhysicalResourceItem>();
                    item.Initialize(dropType, val, spawnPos, vel, thrown: false);
                }
            }
        }

        private static GameObject CreateFallbackDrop(Vector3 pos, ResourceType type)
        {
            var go = GameObject.CreatePrimitive(type == ResourceType.Wood ? PrimitiveType.Cylinder : PrimitiveType.Sphere);
            go.transform.position = pos;
            go.transform.localScale = type == ResourceType.Wood
                ? new Vector3(0.26f, 0.36f, 0.26f)
                : new Vector3(0.42f, 0.32f, 0.38f);
            return go;
        }
    }
}
