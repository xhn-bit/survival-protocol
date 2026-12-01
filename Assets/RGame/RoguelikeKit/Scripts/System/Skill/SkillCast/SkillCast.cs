using RGame.CommonStat;
using RGame.Framework;
using UnityEngine;

namespace RGame.RoguelikeKit
{
    public abstract class SkillCast : MonoBehaviour
    {
        public string Key;
        [SerializeField] protected PoolRuntimeSO _pool;
        [SerializeField] protected CommonStatRuntimeSO _stat;
        [SerializeField] protected GlobalConfigSO _globalConfig;
        [SerializeField] protected EnemySystem _enemySystem;
        public abstract void Cast(SkillDataSO skillData);

        public virtual void MixSkill(SkillDataSO skillData)
        {
            skillData.CurrentState = SkillCurrentState.Mixed;
        }
        
        protected void HandleSkillDeath(SkillBase skill)
        {
            if (skill != null)
            {
                skill.OnDeath -= HandleSkillDeath;
                _pool.Return(skill.gameObject);
            }
        }
    }
}
