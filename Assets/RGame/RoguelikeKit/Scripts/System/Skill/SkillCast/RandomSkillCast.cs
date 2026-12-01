using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace RGame.RoguelikeKit
{
    public class RandomSkillCast : SkillCast
    {
        private readonly List<BaseEnemy> _targets = new List<BaseEnemy>(EnemySystem.MaxTargets);

        public override void Cast(SkillDataSO skillData)
        {
            int amount = _stat.GetValue("Amount") + skillData.Amount;
            int damage = (int)(_stat.GetValue("Might") * skillData.Damage * 0.01f) + 1;

            _enemySystem.FillNearestEnemies(_globalConfig.GlobalPlayer.transform.position, 12, 7, _targets);

            if (_targets.Count <= amount)
            {
                foreach (var target in _targets)
                {
                    SpawnSkill(damage, target);
                }
            }
            else
            {
                for (int i = 0; i < amount; i++)
                {
                    int index = Random.Range(0, _targets.Count);
                    var target = _targets[index];
                    _targets.RemoveAt(index);
                    SpawnSkill(damage, target);
                }
            }
            _targets.Clear();
        }

        private void SpawnSkill(int damage, BaseEnemy target)
        {
            if (!target.IsTargetable) return;

            var go = _pool.Request(Key);
            go.transform.position = target.MyHit.AimPosition;

            var spriteRenderer = go.GetComponentInChildren<SpriteRenderer>();
            var skill = go.GetComponent<SkillBase>();
            skill.ReturnTween = spriteRenderer.DOFade(0, 0.5f).OnComplete(() => _pool.Return(go));

            target.MyHit.Hit(damage);
        }

        public override void MixSkill(SkillDataSO skillData)
        {
            base.MixSkill(skillData);
            skillData.CD *= 0.3f;
        }
    }
}
