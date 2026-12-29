using UnityEngine;

namespace Incremental.Player
{
    /// <summary>
    /// Attached to the Humanoid Animator GameObject so Unity's OnAnimatorIK callback
    /// routes cleanly back to PlayerProceduralAnim for skeleton-agnostic hand carrying & punching IK.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class HeroHandIKRelay : MonoBehaviour
    {
        public PlayerProceduralAnim owner;
        private Animator _animator;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (owner == null)
                owner = GetComponentInParent<PlayerProceduralAnim>();
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0 || owner == null || _animator == null) return;
            owner.ApplyHumanoidHandIK(_animator);
        }
    }
}
