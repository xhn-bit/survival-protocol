using System;
using System.Collections.Generic;
using RGame.Framework;
using UnityEngine;

namespace RGame.RoguelikeKit
{
    public class EnemySystem : DescriptionBaseSO
    {
        internal const int MaxTargets = 10;
        private readonly List<BaseEnemy> _activeEnemies = new List<BaseEnemy>();

        private void OnEnable()
        {
            _activeEnemies.Clear();
        }

        public void AddEnemy(BaseEnemy meleeEnemy)
        {
            _activeEnemies.Add(meleeEnemy);
        }

        public bool RemoveEnemy(BaseEnemy meleeEnemy)
        {
            return _activeEnemies.Remove(meleeEnemy);
        }

        public List<BaseEnemy> GetEnemies()
        {
            List<BaseEnemy> enemies = new List<BaseEnemy>(_activeEnemies);

            return enemies;
        }

        public void ClearEnemies()
        {
            _activeEnemies.Clear();
        }

        public List<BaseEnemy> GetNearestEnemies(Vector3 position, float x, float y)
        {
            var targets = new List<BaseEnemy>(MaxTargets);
            FillNearestEnemies(position, x, y, targets);
            return targets;
        }

        internal void FillNearestEnemies(Vector2 position, float x, float y, List<BaseEnemy> targets,
            int limit = MaxTargets, List<BaseEnemy> excluded = null)
        {
            targets.Clear();
            limit = Mathf.Min(limit, MaxTargets);
            if (limit <= 0) return;

            Span<float> distances = stackalloc float[MaxTargets];
            foreach (var enemy in _activeEnemies)
            {
                if (!enemy || enemy.EnemyTransform is null) continue;

                Vector2 offset = (Vector2)enemy.EnemyTransform.position - position;
                if (!(Mathf.Abs(offset.x) < x && Mathf.Abs(offset.y) < y)) continue;
                if (!enemy.IsTargetable) continue;
                if (excluded != null && excluded.Contains(enemy)) continue;

                float distance = offset.sqrMagnitude;
                int index = targets.Count;
                // Equal distances keep registration order.
                while (index > 0 && distance < distances[index - 1])
                {
                    index--;
                }
                if (index == limit) continue;

                if (targets.Count == limit) targets.RemoveAt(limit - 1);
                for (int i = targets.Count; i > index; i--)
                {
                    distances[i] = distances[i - 1];
                }
                distances[index] = distance;
                targets.Insert(index, enemy);
            }
        }
    }
}
