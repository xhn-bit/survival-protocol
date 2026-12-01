using System.Collections.Generic;
using UnityEngine;

namespace RGame.RoguelikeKit
{
    public class ChainSkill : SkillBase
    {
        private const int MaxHits = 3;
        private const float MaxLifetime = 10f;

        private readonly List<BaseEnemy> _hitTargets = new List<BaseEnemy>(MaxHits);
        private readonly List<BaseEnemy> _candidates = new List<BaseEnemy>(1);
        private float _velocity;
        private float _remainingLifetime;
        private int _damage;
        private EnemySystem _enemySystem;
        private BaseEnemy _target;

        private void OnDisable()
        {
            _target = null;
            _enemySystem = null;
            _hitTargets.Clear();
            _candidates.Clear();
        }

        public void Init(float velocity, int damage, EnemySystem enemySystem)
        {
            _velocity = velocity;
            _damage = damage;
            _enemySystem = enemySystem;
            _remainingLifetime = MaxLifetime;
            FindTarget();
        }

        private void FixedUpdate()
        {
            if (!_enemySystem) return;

            _remainingLifetime -= Time.fixedDeltaTime;
            if (_remainingLifetime <= 0f)
            {
                OnDeath?.Invoke(this);
                return;
            }

            if ((!_target || !_target.IsTargetable) && !FindTarget()) return;

            Vector3 position = transform.position;
            Vector2 next = Vector2.MoveTowards(position, _target.MyHit.AimPosition, _velocity * Time.fixedDeltaTime);
            transform.position = new Vector3(next.x, next.y, position.z);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryHitTarget(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            // The next target may already overlap the projectile when a hop starts.
            TryHitTarget(other);
        }

        private void TryHitTarget(Collider2D other)
        {
            if (!isActiveAndEnabled || !_target || !_target.IsTargetable || other.gameObject != _target.MyHit.gameObject)
                return;

            var target = _target;
            _target = null;
            _hitTargets.Add(target);
            Attack(target);
            target.MyHit.Hit(_damage);
            if (_hitTargets.Count >= MaxHits)
                OnDeath?.Invoke(this);
        }

        private bool FindTarget()
        {
            _enemySystem.FillNearestEnemies(transform.position, 12, 8, _candidates, 1, _hitTargets);
            if (_candidates.Count == 0)
            {
                OnDeath?.Invoke(this);
                return false;
            }

            _target = _candidates[0];
            _candidates.Clear();
            return true;
        }
    }
}
