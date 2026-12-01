using System;
using System.Collections;
using System.Linq;
using RGame.Framework;
using RGame.RoguelikeKit;
using StageData = RGame.RoguelikeKit.RGame.RoguelikeKit;
using UnityEngine;

namespace SurvivalProtocol.Performance
{
    public sealed class LifecycleProbe : MonoBehaviour
    {
        [SerializeField] private StageManager stageManager;
        [SerializeField] private EnemySystem enemySystem;
        [SerializeField] private PoolRuntimeSO pool;
        [SerializeField] private BaseEnemy ghostPrefab;
        [SerializeField] private PlayerSpawnChannelSO playerSpawn;
        [SerializeField] private StartStageEventChannelSO startStage;
        [SerializeField] private VoidEventChannelSO gameWin;

        private const string EnemyKey = "LifecycleProbeGhost";

        internal IEnumerator Run(Player player)
        {
            pool.Register(new PoolDefinition(EnemyKey, new SolePool(ghostPrefab.gameObject, 1)));
            var set = ScriptableObject.CreateInstance<StageData.SpawnSet>();
            set.Pattern = StageData.SpawnPatternType.Circle;
            set.Count = 1;
            set.Entries.Add(new StageData.EnemySpawnInfo { PoolKey = EnemyKey });
            var config = ScriptableObject.CreateInstance<StageConfigSO>();
            config.SpawnSets.Add(set);
            var runtime = ScriptableObject.CreateInstance<RuntimeStageConfigSO>();
            runtime.SelectStageConfig = config;
            runtime.EnemyParent = stageManager.transform;
            int wins = 0;
            void OnWin() => wins++;

            var result = new ProbeResult { rounds = new Round[3] };
            gameWin.RegisterListener(OnWin);
            int passes = 0;
            for (int round = 0; round < result.rounds.Length; round++)
            {
                stageManager.gameObject.SetActive(true);
                playerSpawn.RaiseEvent(player);
                startStage.RaiseEvent(runtime);

                yield return new WaitForSeconds(0.12f);

                int spawned = pool.GetActiveObjects(EnemyKey).Count();
                int winsBefore = wins;
                // The original Ghost prefab returns itself after 15 simulated seconds.
                // Drive that timer quickly without substituting a fake enemy or callback.
                float cutoff = Time.time + 16f;
                Time.timeScale = 4f;
                while (pool.GetActiveObjects(EnemyKey).Any() && Time.time < cutoff)
                    yield return null;
                Time.timeScale = 1f;
                yield return null;

                int poolAfterExpiry = pool.GetActiveObjects(EnemyKey).Count();
                int trackedAfterExpiry = enemySystem.GetEnemies().Count;
                int winsThisRound = wins - winsBefore;
                stageManager.gameObject.SetActive(false);
                var first = pool.Request(EnemyKey);
                var second = pool.Request(EnemyKey);
                bool unique = first != second;
                if (first)
                    pool.Return(first);
                if (second && unique)
                    pool.Return(second);

                result.rounds[round] = new Round
                {
                    spawned = spawned,
                    trackedAfterExpiry = trackedAfterExpiry,
                    poolAfterExpiry = poolAfterExpiry,
                    distinctObjectsAfterReopen = unique,
                    winSignals = winsThisRound
                };
                if (spawned == 1 && trackedAfterExpiry == 0 && poolAfterExpiry == 0 && unique && winsThisRound == 1)
                    passes++;
            }

            gameWin.UnregisterListener(OnWin);
            pool.Unregister(EnemyKey);
            Destroy(runtime);
            Destroy(config);
            Destroy(set);
            result.passed = passes == result.rounds.Length;
            CombatBenchmarkOptions.Finish(CombatBenchmarkOptions.Read("-combat-output"), JsonUtility.ToJson(result, true), result.passed ? 0 : 1);
        }

        [Serializable]
        private sealed class ProbeResult
        {
            public bool passed;
            public Round[] rounds;
        }

        [Serializable]
        private struct Round
        {
            public int spawned, trackedAfterExpiry, poolAfterExpiry, winSignals;
            public bool distinctObjectsAfterReopen;
        }
    }
}
