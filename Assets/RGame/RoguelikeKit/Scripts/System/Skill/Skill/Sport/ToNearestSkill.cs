using UnityEngine;

namespace RGame.RoguelikeKit
{
    public class ToNearestSkill : SkillBase
    {
        private int _damage;
        private Vector3 _moveDir;
        private float _velocity;
        private float _timer;

        private void OnEnable()
        {
            _timer = 0f;
        }

        private void FixedUpdate()
        {
            _timer += Time.fixedDeltaTime;
            if (_timer > 5f)
            {
                OnDeath?.Invoke(this);
                return;
            }

            transform.position += _moveDir * (_velocity * Time.fixedDeltaTime);
        }

        public void Init(float velocity, int damage, Vector3 targetPos)
        {
            _damage = damage;
            _velocity = velocity;
            _moveDir = ((Vector2)(targetPos - transform.position)).normalized;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!isActiveAndEnabled || !other.CompareTag("EnemyHit") ||
                !other.TryGetComponent<EnemyHit>(out var hit) || !hit.CanReceiveHit)
                return;

            var target = other.GetComponentInParent<BaseEnemy>();
            if (!target || !target.IsTargetable) return;

            Attack(target);
            hit.Hit(_damage);
            OnDeath?.Invoke(this);
        }
    }
}
