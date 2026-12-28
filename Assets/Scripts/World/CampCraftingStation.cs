using System.Collections;
using Incremental.Core;
using Incremental.Progression;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Reusable camp crafting station for Work Table, Armor Forge, and Jeweler's Bench!
    /// Hidden behind stakes until Rank 1 is built in the Camp Tent, then pops into place with OutBack animation.
    /// </summary>
    public sealed class CampCraftingStation : MonoBehaviour, IInteractable
    {
        [Header("Station Identity")]
        public CraftingStationKind stationKind = CraftingStationKind.ArmorForge;
        public string campUpgradeId = UpgradeCatalog.CampArmorForge;
        public ActiveMenu menuToOpen = ActiveMenu.ArmorForge;
        public string promptLabel = "[E] Armor Forge — Craft Armor";

        [Header("Station Visuals")]
        public GameObject stationVisual;
        public GameObject buildSiteMarker;

        private bool _built;

        public string PromptText => promptLabel;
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
            GameEvents.RaiseMenuStateChanged(menuToOpen);
        }

        private void HandleCampUpgraded(string id)
        {
            bool justBuilt = id == campUpgradeId && !_built;
            SyncVisuals(justBuilt);
        }

        private void SyncVisuals(bool animateNewBuild)
        {
            var state = GameState.Instance;
            _built = state != null && state.IsCampUpgradeUnlocked(campUpgradeId);

            if (buildSiteMarker != null)
                buildSiteMarker.SetActive(!_built);

            if (stationVisual != null)
            {
                stationVisual.SetActive(_built);
                if (_built && animateNewBuild)
                    StartCoroutine(PopInVisual(stationVisual.transform));
            }
        }

        private static IEnumerator PopInVisual(Transform target)
        {
            Vector3 fullScale = target.localScale == Vector3.zero ? Vector3.one : target.localScale;
            target.localScale = Vector3.zero;
            yield return Ease.Tween(0.42f, t =>
            {
                if (target != null) target.localScale = fullScale * t;
            }, Ease.OutBack, unscaled: true);
            if (target != null) target.localScale = fullScale;
        }
    }
}
