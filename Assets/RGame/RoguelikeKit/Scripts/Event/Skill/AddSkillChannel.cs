using System;
using System.Collections.Generic;
using RGame.Framework;
using UnityEngine;

namespace RGame.RoguelikeKit
{
    /// <summary>
    /// Event channel for adding new skills
    /// </summary>
    [CreateAssetMenu(menuName = "RGame/RoguelikeKit/Events/Skill/Add Skill Channel")]
    public class AddSkillChannel : ScriptableEventT<SkillDataSO>
    {
        internal event Action<IReadOnlyList<SkillDataSO>> AttackLoadoutChanged;

        internal void PublishAttackLoadout(IReadOnlyList<SkillDataSO> weapons) => AttackLoadoutChanged?.Invoke(weapons);
    }
}
