using Incremental.Core;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Harvestable Respawning Stylized Ghibli Tree (80 HP -> drops physical Wood Logs)
    /// or Stylized Ghibli Rock (80 HP -> drops physical Stone Chunks).
    /// Wood & Stone must be manually picked up with [E] and tossed into the Camp Storage Chest!
    /// </summary>
    public sealed class ResourceNode : HitTargetBase
    {
        [Header("Physical Drop Prefabs")]
        public GameObject woodDropPrefab;
        public GameObject stoneDropPrefab;

        protected override bool AllowRespawn => true;

        protected override void Awake()
        {
            if (maxHp <= 0) maxHp = 80.0;
            popupHeight = kind == TargetKind.Tree ? 3.2f : 1.6f;
            base.Awake();
        }

        public void SetNodeKind(TargetKind nodeKind)
        {
            kind = nodeKind;
            maxHp = 80.0;
            respawnSeconds = nodeKind == TargetKind.Tree ? 16f : 18f;
            popupHeight = nodeKind == TargetKind.Tree ? 3.2f : 1.6f;
            CurrentHp = maxHp;
        }

        public void SetDropPrefabs(GameObject woodPrefab, GameObject stonePrefab)
        {
            woodDropPrefab = woodPrefab;
            stoneDropPrefab = stonePrefab;
        }

        protected override void SpawnDrops(ResourceType dropType, double dropCount)
        {
            // Cap physical ground pieces per harvest at 3 so high-yield late-game nodes drop chunky bundles!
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

                GameObject obj = prefab != null
                    ? Instantiate(prefab, spawnPos, Random.rotation)
                    : CreateFallbackDrop(spawnPos, dropType);

                var item = obj.GetComponent<PhysicalResourceItem>() ?? obj.AddComponent<PhysicalResourceItem>();
                item.Initialize(dropType, val, spawnPos, vel, thrown: false);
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
