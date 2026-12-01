#region

using RGame.CommonStat;
using RGame.Framework;
using UnityEngine;
using UnityEngine.Serialization;

#endregion

namespace RGame.RoguelikeKit
{
    public class Player : MonoBehaviour
    {
        [SerializeField] private PlayerSpawnChannelSO mPlayerSpawn;
        [SerializeField] private StringEventChannelSO upgradeSkillChannel;
        [SerializeField] private string _beginSkillKey = "Skill1";
        [SerializeField] private CommonStatRuntimeSO startingStats;
        [SerializeField, Min(0)] private int bonusHealth;
        
        public Vector2 MoveDirection { get; set; } = Vector2.right;
        
        private void Start()
        {
            if (startingStats && bonusHealth > 0)
            {
                startingStats.ModifyValue("HP", bonusHealth, true);
                startingStats.ModifyValue("HP", bonusHealth);
            }
            mPlayerSpawn.RaiseEvent(this);
            upgradeSkillChannel.RaiseEvent(_beginSkillKey);
        }
    }
}
