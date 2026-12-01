using System.Collections.Generic;
using UnityEngine;

namespace RGame.RoguelikeKit
{
    public class ToNearestSkillCast : SkillCast
    {
        private readonly List<BaseEnemy> _targets = new List<BaseEnemy>(EnemySystem.MaxTargets);

        public override void Cast(SkillDataSO skillData)
        {
            int amount = _stat.GetValue("Amount") + skillData.Amount;
            int damage = (int)(_stat.GetValue("Might") * skillData.Damage * 0.01f) + 1;
            float velocity = skillData.Velocity * _stat.GetValue("SkillSpeed") * 0.01f;

            Vector3 origin = _globalConfig.GlobalPlayer.transform.position;
            _enemySystem.FillNearestEnemies(origin, 12, 7, _targets, amount);

            foreach (var target in _targets)
            {
                var go = _pool.Request(Key);
                var skill = go.GetComponent<ToNearestSkill>();

                if (skillData.CurrentState is SkillCurrentState.Mixed)
                {
                    skill.GetComponent<SpriteRenderer>().color = Color.red;
                }

                skill.transform.localScale *= (_stat.GetValue("Area") + skillData.Area) * 0.01f;
                skill.transform.position = origin;
                skill.OnDeath += HandleSkillDeath;
                skill.Init(velocity, damage, target.MyHit.AimPosition);
            }
            _targets.Clear();
        }

        public override void MixSkill(SkillDataSO skillData)
        {
            base.MixSkill(skillData);
            skillData.CD = 0.15f;
            skillData.Damage = 5;
        }
    }
}
