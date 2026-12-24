using Incremental.Core;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Harvestable Pine Tree (7 HP, drops Wood) or Granite Stone (8 HP, drops Stone).
    /// </summary>
    public sealed class ResourceNode : HitTargetBase
    {
        protected override void Awake()
        {
            popupHeight = kind == TargetKind.Tree ? 2.4f : 1.5f;
            base.Awake();
        }

        public void SetNodeKind(TargetKind nodeKind)
        {
            kind = nodeKind;
            maxHp = nodeKind == TargetKind.Tree ? 7 : 8;
            respawnSeconds = nodeKind == TargetKind.Tree ? 16f : 18f;
            popupHeight = nodeKind == TargetKind.Tree ? 2.4f : 1.5f;
            CurrentHp = maxHp;
        }
    }
}
