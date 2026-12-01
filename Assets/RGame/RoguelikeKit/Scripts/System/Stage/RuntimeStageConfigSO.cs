#region

using System;
using RGame.Framework;
using UnityEngine;

#endregion

namespace RGame.RoguelikeKit
{
    [CreateAssetMenu(menuName = "RGame/RoguelikeKit/Wave/SelectStageConfig")]
    public class RuntimeStageConfigSO : DescriptionBaseSO
    {
        public StageConfigSO SelectStageConfig;
        public Transform EnemyParent;
        internal Action OnCompleted;
        internal int EnemySensorLayer { get; set; } = -1;
        internal int CrowdBodyLayer { get; set; } = -1;
        internal CrowdSeparation CrowdSteering { get; set; }
        internal bool ContactDrivenMelee { get; set; }
    }
}
