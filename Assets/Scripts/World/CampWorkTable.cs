using System.Collections;
using Incremental.Core;
using Incremental.Progression;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// First Camp Upgrade station: hidden until unlocked at the Tent, then pops into place
    /// and lets the player craft Stone Axe, Stone Pickaxe, and Boar-Bone Club.
    /// Also toggles the optional Camp Supply Crates & Boar Feeding Trough props.
    /// </summary>
    public sealed class CampWorkTable : MonoBehaviour, IInteractable
    {
        [Header("Station Visuals")]
        public GameObject tableVisual;
        public GameObject buildSiteMarker;

        [Header("Additional Camp Props")]
        public GameObject boarLureProp;
        public GameObject supplyCratesProp;

        private bool _built;

        public string PromptText => "[E] Camp Work Table — Axes, Pickaxes & Backpacks";
        public Vector3 InteractPosition => transform.position;
        public bool IsInteractAvailable => _built;

        private void OnEnable()
        {
            InteractableRegistry.Register(this);
            GameEvents.OnCampUpgraded += HandleCampUpgraded;
        }

        private void OnDisable()
        {
            InteractableRegistry.Unregister(this);
            GameEvents.OnCampUpgraded -= HandleCampUpgraded;
        }

        private void Start()
        {
            SyncVisuals(animateNewBuild: false);
        }

        public void Interact()
        {
            if (!_built) return;
            GameEvents.RaiseMenuStateChanged(ActiveMenu.WorkTable);
        }

        private void HandleCampUpgraded(string id)
        {
            bool justBuiltTable = id == UpgradeCatalog.CampWorkTable && !_built;
            SyncVisuals(justBuiltTable);
        }

        private void SyncVisuals(bool animateNewBuild)
        {
            var state = GameState.Instance;
            _built = state != null && state.IsCampUpgradeUnlocked(UpgradeCatalog.CampWorkTable);

            if (buildSiteMarker != null)
                buildSiteMarker.SetActive(!_built);

            if (tableVisual != null)
            {
                tableVisual.SetActive(_built);
                if (_built && animateNewBuild)
                    StartCoroutine(PopInVisual(tableVisual.transform));
            }

            if (boarLureProp != null)
            {
                bool showLure = state != null && state.IsCampUpgradeUnlocked(UpgradeCatalog.CampBoarLure);
                bool newlyBuilt = showLure && !boarLureProp.activeSelf;
                boarLureProp.SetActive(showLure);
                if (newlyBuilt)
                    StartCoroutine(PopInVisual(boarLureProp.transform));
            }

            if (supplyCratesProp != null)
            {
                bool showCrates = state != null && state.IsCampUpgradeUnlocked(UpgradeCatalog.CampGathererStash);
                bool newlyBuilt = showCrates && !supplyCratesProp.activeSelf;
                supplyCratesProp.SetActive(showCrates);
                if (newlyBuilt)
                    StartCoroutine(PopInVisual(supplyCratesProp.transform));
            }
        }

        private static IEnumerator PopInVisual(Transform target)
        {
            Vector3 fullScale = target.localScale == Vector3.zero ? Vector3.one : target.localScale;
            target.localScale = Vector3.zero;
            yield return Ease.Tween(0.42f, t =>
            {
                if (target != null)
                    target.localScale = fullScale * t;
            }, Ease.OutBack, unscaled: true);
            if (target != null)
                target.localScale = fullScale;
        }
    }
}
