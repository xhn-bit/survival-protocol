using System;
using RGame.Framework;
using UnityEngine;

namespace RGame.RoguelikeKit
{
    [CreateAssetMenu(menuName = "Survival Protocol/Endless Encounter")]
    public sealed class EndlessEncounterConfig : ScriptableObject
    {
        [Min(1f)] public float SurvivalSeconds = 30f;
        [Min(1)] public int SurvivalWavesPerBoss = 2;
        [Min(1f)] public float SecondsPerTier = 15f;
        [Min(0.1f)] public float InitialSpawnsPerSecond = 0.75f;
        [Min(0f)] public float AdditionalSpawnsPerTier = 0.16f;
        [Min(0.1f)] public float MaxSpawnsPerSecond = 4.5f;
        [Min(2)] public int ActiveEnemyLimit = 96;
        [Min(0)] public int StartingSupply = 18;
        [Min(0)] public int BossSupply = 42;
        public EndlessEnemyEntry[] Enemies;
        public LockdownEnemy[] Bosses;
        public VoidEventChannelSO Finish;

        internal bool IsBossWave(int wave) => (wave + 1L) % (SurvivalWavesPerBoss + 1L) == 0;
        internal LockdownEnemy BossFor(int wave) => Bosses[wave / (SurvivalWavesPerBoss + 1) % Bosses.Length];
        internal int Tier(double seconds) => 1 + (int)Math.Min(60, seconds / SecondsPerTier);
        internal float SpawnRate(int tier, bool boss) =>
            Mathf.Min(MaxSpawnsPerSecond, InitialSpawnsPerSecond + (tier - 1) * AdditionalSpawnsPerTier) *
            (boss ? 0.35f : 1f);
        internal int Reward(int tier, bool boss) =>
            boss ? BossSupply + Mathf.Min(60, (tier - 1) * 5) : StartingSupply + Mathf.Min(42, (tier - 1) * 3);

        internal EnemySpawnScaling Scaling(int tier) => new EnemySpawnScaling(
            Mathf.Min(600, (tier - 1) * 10), Mathf.Min(150, (tier - 1) * 4), Mathf.Min(42, (tier - 1) * 2));

        internal string PickEnemy(double seconds)
        {
            int count = 0;
            string key = null;
            foreach (var entry in Enemies)
            {
                if (seconds >= entry.UnlockSeconds && !string.IsNullOrEmpty(entry.PoolKey) &&
                    UnityEngine.Random.Range(0, ++count) == 0)
                    key = entry.PoolKey;
            }
            return key;
        }
    }

    [Serializable]
    public struct EndlessEnemyEntry
    {
        public string PoolKey;
        [Min(0f)] public float UnlockSeconds;
    }

    internal readonly struct EnemySpawnScaling
    {
        public readonly int Health;
        public readonly int Attack;
        public readonly int Speed;

        public EnemySpawnScaling(int health, int attack, int speed)
        {
            Health = health;
            Attack = attack;
            Speed = speed;
        }

        internal bool HasBonus => Health != 0 || Attack != 0 || Speed != 0;
        internal static int Bonus(int value, int percent) => Mathf.RoundToInt(value * (percent * 0.01f));
    }

    internal readonly struct EndlessResult
    {
        public readonly int Seconds;
        public readonly int Waves;
        public readonly int Bosses;

        public EndlessResult(int seconds, int waves, int bosses)
        {
            Seconds = seconds;
            Waves = waves;
            Bosses = bosses;
        }

        internal static string FormatTime(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";
    }
}
