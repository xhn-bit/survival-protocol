using System;
using RGame.CommonStat;
using RGame.Framework;
using UnityEngine;

namespace RGame.RoguelikeKit
{
    [CreateAssetMenu(menuName = "Survival Protocol/Wave Encounter")]
    public sealed class WaveEncounterConfig : ScriptableObject
    {
        public WaveDefinition[] Waves;
        public EndlessEncounterConfig Endless;
        [Tooltip("World-space half extents for an optional centered arena.")]
        public Vector2 ArenaHalfExtents;
        public Material ArenaBoundaryMaterial;
        [Min(0f)] public float PreparationSeconds = 2f;
        [Min(1)] public int RepairPrice = 10;
        [Min(1)] public int RepairHealth = 25;
        public WaveShopSettings Shop;
        [Tooltip("Fixed simulation rate for this encounter. Zero inherits the current rate.")]
        [Min(0)] public int FixedPhysicsHz;
        public bool FilterEnemySensors;
        public bool UseCrowdSeparation;
        public CrowdMovementMode CrowdMovement;
        public bool ContactDrivenMelee;
        [Tooltip("Use sorted Physics2D jobs at this many active enemies. Zero inherits the project settings.")]
        [Min(0)] public int PhysicsJobsEnemyThreshold;
        public CommonStatRuntimeSO PlayerStats;
        public GlobalConfigSO RunStats;
        public PoolRuntimeSO Pool;
        public VoidEventChannelSO ClearBuffs;
        public VoidEventChannelSO Win;
        public LoadEventChannelSO LoadMenu;
        public GameSceneSO MainMenu;
    }

    [Serializable]
    public sealed class WaveDefinition
    {
        public StageConfigSO Spawns;
        public LockdownEnemy Objective;
        [Tooltip("Survival duration for waves without an objective.")]
        [Min(1f)] public float DurationSeconds = 15f;
        [Min(0)] public int Reward;
    }
}
