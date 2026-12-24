using System.Collections.Generic;
using Incremental.Core;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Populates the forest surrounding the starter camp with teeming boars, pine trees, and granite rocks.
    /// Keeps the central camp clearing open and clean while filling the surrounding woods with hundreds of targets.
    /// </summary>
    public sealed class WorldSpawner : MonoBehaviour
    {
        [Header("Prefabs")]
        public GameObject boarPrefab;
        public GameObject treePrefab;
        public GameObject rockPrefab;
        public GameObject pickupPrefab;

        [Header("World Layout")]
        [SerializeField] private float campClearRadius = 13.5f;
        [SerializeField] private float innerBoarRingMax = 44f;
        [SerializeField] private float outerForestMax = 80f;

        [Header("Population Counts")]
        [SerializeField] private int boarCount = 110;
        [SerializeField] private int treeCount = 65;
        [SerializeField] private int rockCount = 50;

        private readonly List<Vector2> _occupiedStatic = new List<Vector2>(160);

        private void Start()
        {
            SpawnAll();
        }

        public void SpawnAll()
        {
            // Deterministic seed for a balanced, rich camp-to-forest layout every run
            var prevState = Random.state;
            Random.InitState(133742);

            _occupiedStatic.Clear();

            var treesRoot = new GameObject("Trees").transform;
            treesRoot.SetParent(transform, false);
            var rocksRoot = new GameObject("Rocks").transform;
            rocksRoot.SetParent(transform, false);
            var boarsRoot = new GameObject("Boars").transform;
            boarsRoot.SetParent(transform, false);

            // Guarantee a welcoming ring of starter targets right outside camp (15m - 22m)
            SpawnGuaranteedStarterRing(treesRoot, rocksRoot, boarsRoot);

            // Scatter forest trees
            for (int i = 0; i < treeCount; i++)
            {
                if (TryFindSpot(campClearRadius + 3.5f, outerForestMax, 4.4f, out Vector3 pos))
                {
                    SpawnNode(treePrefab, pos, TargetKind.Tree, treesRoot, Random.Range(0.88f, 1.22f));
                    _occupiedStatic.Add(new Vector2(pos.x, pos.z));
                }
            }

            // Scatter granite boulders
            for (int i = 0; i < rockCount; i++)
            {
                if (TryFindSpot(campClearRadius + 2.5f, outerForestMax - 6f, 3.6f, out Vector3 pos))
                {
                    SpawnNode(rockPrefab, pos, TargetKind.Stone, rocksRoot, Random.Range(0.85f, 1.25f));
                    _occupiedStatic.Add(new Vector2(pos.x, pos.z));
                }
            }

            // Teeming surrounding boar swarm ("Live to Win" South Park WoW density!)
            for (int i = 0; i < boarCount; i++)
            {
                float maxR = i < (boarCount * 0.6f) ? innerBoarRingMax : outerForestMax - 4f;
                if (TryFindSpot(campClearRadius + 1.2f, maxR, 2.2f, out Vector3 pos, checkStaticOnly: true))
                {
                    SpawnBoar(pos, boarsRoot);
                }
            }

            Random.state = prevState;
        }

        private void SpawnGuaranteedStarterRing(Transform treesRoot, Transform rocksRoot, Transform boarsRoot)
        {
            // 6 starter boars right in view outside the camp clearing
            for (int i = 0; i < 8; i++)
            {
                float angle = (i / 8f) * Mathf.PI * 2f + 0.15f;
                Vector3 pos = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Random.Range(15.5f, 19.5f);
                SpawnBoar(pos, boarsRoot);
            }

            // 5 starter trees and 5 starter rocks alternating around the clearing perimeter
            for (int i = 0; i < 5; i++)
            {
                float tAngle = (i / 5f) * Mathf.PI * 2f;
                Vector3 tPos = new Vector3(Mathf.Cos(tAngle), 0f, Mathf.Sin(tAngle)) * 18.5f;
                SpawnNode(treePrefab, tPos, TargetKind.Tree, treesRoot, 1.0f);
                _occupiedStatic.Add(new Vector2(tPos.x, tPos.z));

                float rAngle = tAngle + (Mathf.PI / 5f);
                Vector3 rPos = new Vector3(Mathf.Cos(rAngle), 0f, Mathf.Sin(rAngle)) * 17.0f;
                SpawnNode(rockPrefab, rPos, TargetKind.Stone, rocksRoot, 1.0f);
                _occupiedStatic.Add(new Vector2(rPos.x, rPos.z));
            }
        }

        private void SpawnBoar(Vector3 pos, Transform parent)
        {
            if (boarPrefab == null) return;
            var go = Instantiate(boarPrefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), parent);
            go.name = "WildBoar";
            var boar = go.GetComponent<BoarEntity>();
            if (boar != null)
            {
                Transform vis = go.transform.Find("Visual");
                boar.ConfigureRuntime(TargetKind.Boar, 7, 10f, vis != null ? vis : go.transform, pickupPrefab);
            }
        }

        private void SpawnNode(GameObject prefab, Vector3 pos, TargetKind kind, Transform parent, float scale)
        {
            if (prefab == null) return;
            var go = Instantiate(prefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), parent);
            go.transform.localScale = Vector3.one * scale;
            go.name = kind == TargetKind.Tree ? "PineTree" : "GraniteRock";
            var node = go.GetComponent<ResourceNode>();
            if (node != null)
            {
                Transform vis = go.transform.Find("Visual");
                int hp = kind == TargetKind.Tree ? 7 : 8;
                float respawn = kind == TargetKind.Tree ? 16f : 18f;
                node.ConfigureRuntime(kind, hp, respawn, vis != null ? vis : go.transform, pickupPrefab);
            }
        }

        private bool TryFindSpot(float minRadius, float maxRadius, float minSpacing, out Vector3 position, bool checkStaticOnly = false)
        {
            float minSq = minSpacing * minSpacing;
            for (int attempt = 0; attempt < 24; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                // Area-uniform distribution in ring
                float r = Mathf.Sqrt(Random.Range(minRadius * minRadius, maxRadius * maxRadius));
                Vector2 pt = new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r);

                bool clear = true;
                for (int j = 0; j < _occupiedStatic.Count; j++)
                {
                    if ((_occupiedStatic[j] - pt).sqrMagnitude < minSq)
                    {
                        clear = false;
                        break;
                    }
                }

                if (clear)
                {
                    position = new Vector3(pt.x, 0f, pt.y);
                    return true;
                }
            }

            position = Vector3.zero;
            return false;
        }
    }
}
