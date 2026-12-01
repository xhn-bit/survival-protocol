using System;
using System.Collections.Generic;
using System.Linq;
using RGame.CommonStat;
using RGame.Framework;
using RGame.RoguelikeKit;
using UnityEngine;
using UnityEngine.Events;
using Object = UnityEngine.Object;

namespace SurvivalProtocol.Performance
{
    // Owns the mixed benchmark's pooled actors and its fixed-step projectile emitter.
    internal sealed class CombatWorkload : IDisposable
    {
        private const string EnemyKey = "Slime";
        private const string ProjectileKey = "BenchmarkPulse";
        private const int ShotsPerQuery = 3;
        private const int ContactActorsPerSecond = 4;
        private readonly PoolRuntimeSO pool;
        private readonly CommonStatRuntimeSO stats;
        private readonly List<BaseEnemy> enemies;
        private readonly EnemySystem enemySystem;
        private readonly Dictionary<BaseEnemy, int> slots;
        private readonly Queue<int> replacements;
        private readonly System.Random respawnRandom;
        private readonly UnityAction<SkillBase> returnProjectile;
        private readonly Collider2D playerHitbox;
        private int contactCursor;

        internal Player Player { get; }
        internal Transform MotionRoot { get; }
        internal int Shots { get; private set; }
        internal int Kills { get; private set; }
        internal int Respawns { get; private set; }
        internal int PendingRespawns => replacements.Count;
        internal int PlayerHealth => stats.GetValue("HP");
        internal int ActiveProjectiles => CountActive(ProjectileKey);
        internal int ActiveDamagePopups => CountActive("DamagePopup");
        internal int ActiveDrops => CountActive("Exp40");

        internal CombatWorkload(GameObject playerPrefab, ToNearestSkill projectile, PoolRuntimeSO pool,
            CommonStatRuntimeSO stats, List<BaseEnemy> enemies, EnemySystem enemySystem, int count, int seed)
        {
            this.pool = pool;
            this.stats = stats;
            this.enemies = enemies;
            this.enemySystem = enemySystem;
            slots = new Dictionary<BaseEnemy, int>(count);
            replacements = new Queue<int>(16);
            respawnRandom = new System.Random(seed);
            returnProjectile = skill => pool.Return(skill.gameObject);

            var root = new GameObject("Benchmark Combat Pool").transform;
            pool.Initialize(root);
            if (!pool.Register(new PoolDefinition(ProjectileKey, new SolePool(projectile.gameObject, 96))))
                throw new InvalidOperationException("Could not register the benchmark projectile.");

            var puppet = Object.Instantiate(playerPrefab);
            MotionRoot = puppet.transform;
            Player = puppet.GetComponentInChildren<Player>();
            Player.enabled = false;
            playerHitbox = puppet.GetComponentInChildren<PlayerHit>().GetComponent<Collider2D>();
            var movement = puppet.GetComponentInChildren<PlayerMovement>();
            movement.enabled = false;
            movement.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            // Keep the target hittable while preventing a game-over during the sample.
            stats.ModifyValue("HP", 1_000_000, true);
            stats.ModifyValue("HP", 1_000_000);
        }

        internal BaseEnemy Spawn(Vector3 position, int index)
        {
            var enemy = pool.Request(EnemyKey).GetComponent<BaseEnemy>();
            enemy.transform.position = position;
            enemy.MyRigidbody2D.position = position;
            slots.Add(enemy, index);
            enemy.OnDeath += OnEnemyDeath;
            return enemy;
        }

        internal bool TryGetReplacement(out int index, out Vector3 position)
        {
            position = default;
            if (!replacements.TryDequeue(out index))
                return false;

            double angle = respawnRandom.NextDouble() * Math.PI * 2d;
            position = Player.transform.position +
                       new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * 12f;
            Respawns++;
            return true;
        }

        internal void Fire(Vector3 origin, List<BaseEnemy> targets)
        {
            int count = Mathf.Min(ShotsPerQuery, targets.Count);
            for (int i = 0; i < count; i++)
            {
                var projectile = pool.Request(ProjectileKey).GetComponent<ToNearestSkill>();
                projectile.transform.position = origin;
                projectile.OnDeath += returnProjectile;
                projectile.Init(18f, 12, targets[i].MyHit.AimPosition);
                Shots++;
            }
        }

        internal void ExerciseMeleeContact()
        {
            Vector2 playerCenter = playerHitbox.transform.TransformPoint(playerHitbox.offset);
            int positioned = 0;
            for (int i = 0; i < enemies.Count && positioned < ContactActorsPerSecond; i++)
            {
                var enemy = enemies[contactCursor];
                contactCursor = (contactCursor + 1) % enemies.Count;
                if (!enemy || !enemy.IsTargetable || !enemy.MyWeapon.TryGetComponent<Collider2D>(out var weapon))
                    continue;

                Vector2 weaponCenter = weapon.transform.TransformPoint(weapon.offset);
                var position = enemy.MyRigidbody2D.position + playerCenter - weaponCenter;
                enemy.MyRigidbody2D.position = position;
                positioned++;
            }
        }

        private int CountActive(string key) => pool.GetActiveObjects(key).Count();

        private void OnEnemyDeath(BaseEnemy enemy)
        {
            if (!slots.Remove(enemy, out int index))
                return;

            enemy.OnDeath -= OnEnemyDeath;
            enemySystem.RemoveEnemy(enemy);
            enemies[index] = null;
            pool.Return(enemy.gameObject);
            // Re-activate only after the dissolve callback has completed.
            replacements.Enqueue(index);
            Kills++;
        }

        public void Dispose()
        {
            foreach (var enemy in slots.Keys)
            {
                if (enemy)
                    enemy.OnDeath -= OnEnemyDeath;
            }
            slots.Clear();
            replacements.Clear();
        }
    }
}
