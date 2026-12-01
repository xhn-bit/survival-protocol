using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using RGame.CommonStat;
using UnityEngine;
using RGame.Framework;
using RGame.RoguelikeKit.RGame.RoguelikeKit;
using Random = UnityEngine.Random;

namespace RGame.RoguelikeKit
{
    /// <summary>
    /// Reads a StageConfigSO asset and spawns enemies according to SpawnSegments / SpawnSets.
    /// Supports Random, Circle and Area patterns and curse-based spawn scaling.
    /// StageConfig.Segments are copied & sorted by StartTime at runtime (original asset is untouched).
    /// </summary>
    public class StageManager : MonoBehaviour
    {
        [Header("Context")]
        [SerializeField] private PoolRuntimeSO poolRuntime;
        [SerializeField] private GlobalConfigSO globalConfig;
        [SerializeField] private EnemySystem enemySystem;
        [SerializeField] private CommonStatRuntimeSO statRuntime;

        [Header("Events")]
        [SerializeField] private PlayerSpawnChannelSO playerSpawnSO;
        [SerializeField] private StartStageEventChannelSO startStageChannelSO;
        [SerializeField] private VoidEventChannelSO gameWinChannelSO;

        [Header("Spawn Distance (Random)")]
        [SerializeField] private float minSpawnRadius = 14f;
        [SerializeField] private float maxSpawnRadius = 16f;

        // Runtime state
        private List<SpawnSet> _spawnSets;          // sorted working copy
        private float _elapsed;
        private int _spawnSetIndex;
        private Transform _player;
        private int _aliveCount;
        private float _lastSpawnTime;
        private bool _running;
        private RuntimeStageConfigSO _runtime;

        internal int ActiveEnemyCount => _aliveCount;

        private void Awake()
        {
            DOTween.SetTweensCapacity(200, 200);
        }

        private void OnEnable()
        {
            playerSpawnSO.RegisterListener(OnPlayerSpawned);
            startStageChannelSO.RegisterListener(OnStageStart);
        }

        private void OnDisable()
        {
            playerSpawnSO.UnregisterListener(OnPlayerSpawned);
            startStageChannelSO.UnregisterListener(OnStageStart);
            _running = false;
            StopAllCoroutines();
            CleanupEnemies();
            _runtime = null;
        }

        private void OnPlayerSpawned(Player player) => _player = player.transform;

        private void OnStageStart(RuntimeStageConfigSO runtime) => BeginStage(runtime);

        internal void BeginStage(RuntimeStageConfigSO runtime)
        {
            BeginManualStage(runtime);
            // Make a sorted copy of segments so designer order is irrelevant
            StageConfigSO cfg = runtime.SelectStageConfig;
            _spawnSets = new List<SpawnSet>(cfg.SpawnSets);
            _spawnSets.Sort((a, b) => a.StartTime.CompareTo(b.StartTime));
            _elapsed = 0f;
            _spawnSetIndex = 0;
            _lastSpawnTime = 0f;
            foreach (var set in _spawnSets)
            {
                float end = set.Pattern == SpawnPatternType.Random ? set.EndTime : set.StartTime;
                _lastSpawnTime = Mathf.Max(_lastSpawnTime, end);
            }
            _running = _spawnSets.Count > 0;
        }

        internal void BeginManualStage(RuntimeStageConfigSO runtime)
        {
            _running = false;
            StopAllCoroutines();
            CleanupEnemies();
            _runtime = runtime;
        }

        internal void StopStage(RuntimeStageConfigSO runtime)
        {
            if (_runtime != runtime) return;

            _running = false;
            _runtime = null;
            StopAllCoroutines();
            CleanupEnemies();
        }

        private void Update()
        {
            if (!_running || Time.timeScale == 0f) return;
            _elapsed += Time.deltaTime;

            while (_spawnSetIndex < _spawnSets.Count &&
                   _elapsed >= _spawnSets[_spawnSetIndex].StartTime)
            {
                switch (_spawnSets[_spawnSetIndex].Pattern)
                {
                    case SpawnPatternType.Random:
                        StartCoroutine(RunSegment(_spawnSets[_spawnSetIndex]));
                        break;
                    case SpawnPatternType.Circle:
                        CircleSpawnEnemy(_spawnSets[_spawnSetIndex],_spawnSets[_spawnSetIndex].Count);
                        break;
                    case SpawnPatternType.Dense:
                        DenseSpawnEnemy(_spawnSets[_spawnSetIndex],_spawnSets[_spawnSetIndex].Count);
                        break;
                }

                _spawnSetIndex++;
            }

            if (_aliveCount == 0 && _spawnSetIndex == _spawnSets.Count && _elapsed >= _lastSpawnTime)
            {
                _running = false;
                if (_runtime.OnCompleted != null)
                    _runtime.OnCompleted();
                else
                    gameWinChannelSO.RaiseEvent();
            }
        }

        private IEnumerator RunSegment(SpawnSet spawnSet)
        {
            float budget = 0f;
            while (_elapsed < spawnSet.EndTime)
            {
                float t01 = Mathf.InverseLerp(spawnSet.StartTime, spawnSet.EndTime, _elapsed);
                float intensity = spawnSet.IntensityCurve.Evaluate(t01);
                float curseMul = statRuntime != null ? statRuntime.GetValue("Curse") * 0.01f : 1f;

                budget += spawnSet.BaseRatePerSecond * intensity * curseMul * Time.deltaTime;
                
                while (budget >= 1f)
                {
                    RandomSpawnEnemy(spawnSet);
                    budget -= 1f;
                }

                yield return null;
            }
        }

        private void RandomSpawnEnemy(SpawnSet set)
        {
            SpawnEnemy(set, GetSpawnPosition());
        }

        private void CircleSpawnEnemy(SpawnSet set, int count)
        {
            Vector3 center = _player ? _player.position : Vector3.zero;
            var positions = GetCirclePosition(center, set.CircleRadius, count);
            
            for (int i = 0; i < count; i++)
                SpawnEnemy(set, positions[i]);
        }

        private void DenseSpawnEnemy(SpawnSet set, int count)
        {
            var positions = GetDensePosition(count);
            
            for (int i = 0; i < count; i++)
                SpawnEnemy(set, positions[i]);
        }
        
        private void SpawnEnemy(SpawnSet set, Vector3 position)
        {
            EnemySpawnInfo info = PickRandom(set.Entries);
            if (info != null)
                SpawnEnemy(info.PoolKey, position);
        }

        internal LockdownEnemy SpawnObjective(LockdownEnemy prefab, Vector3 position, EnemySpawnScaling scaling = default)
        {
            if (!poolRuntime.Register(new PoolDefinition(prefab.name, new SolePool(prefab.gameObject, 1))))
                return null;
            return SpawnEnemy(prefab.name, position, scaling) as LockdownEnemy;
        }

        internal void SpawnEndlessSupport(string key, Vector3 position, EnemySpawnScaling scaling) =>
            SpawnEnemy(key, position, scaling);

        private BaseEnemy SpawnEnemy(string key, Vector3 position, EnemySpawnScaling scaling = default)
        {
            GameObject obj = poolRuntime.Request(key);
            if (!obj) return null;
            obj.transform.position = position;
            var enemy = obj.GetComponent<BaseEnemy>();
            if (scaling.HasBonus)
                enemy.ConfigureSpawnScaling(scaling);
            if (_runtime.EnemySensorLayer >= 0)
                enemy.SetSensorLayer(_runtime.EnemySensorLayer);
            if (_runtime.CrowdBodyLayer >= 0 && enemy is MeleeEnemy melee)
                melee.UseCrowdLayer(_runtime.CrowdBodyLayer, _runtime.CrowdSteering, _runtime.ContactDrivenMelee);
            enemy.OnDeath += ReleaseEnemy;
            enemy.DespawnRequested += ReleaseEnemy;
            enemySystem.AddEnemy(enemy);
            _aliveCount++;
            return enemy;
        }

        private void ReleaseEnemy(BaseEnemy enemy)
        {
            if (!enemy || !enemySystem.RemoveEnemy(enemy)) return;

            enemy.OnDeath -= ReleaseEnemy;
            enemy.DespawnRequested -= ReleaseEnemy;
            _aliveCount--;
            poolRuntime.Return(enemy.gameObject);
        }

        private Vector3 GetSpawnPosition()
        {
            Vector3 origin = _player ? _player.position : Vector3.zero;
            
            float angleR = Random.value * Mathf.PI * 2f;
            float radius = Random.Range(minSpawnRadius, maxSpawnRadius);
            Vector2 offset = new Vector2(Mathf.Cos(angleR), Mathf.Sin(angleR)) * radius;
            return origin + (Vector3)offset;
        }

        /// <summary>
        /// Returns evenly spaced points on a circle's circumference.
        /// </summary>
        /// <param name="center">World-space center position (x,y).</param>
        /// <param name="radius">Distance from center to each point.</param>
        /// <param name="count">Number of points (≥ 1).</param>
        /// <returns>List of Vector3 (z = 0) ordered counter-clockwise.</returns>
        private List<Vector3> GetCirclePosition(Vector2 center, float radius, int count)
        {
            var points = new List<Vector3>(count);
            if (count <= 0 || radius <= 0f) return points;

            float step = Mathf.PI * 2f / count;
            for (int i = 0; i < count; i++)
            {
                float angle = i * step;
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                points.Add(new Vector3(center.x + offset.x, center.y + offset.y, 0f));
            }
            return points;
        }

        private List<Vector3> GetDensePosition(int count)
        {
            Vector3 origin = _player ? _player.position : Vector3.zero;
            var list = new List<Vector3>(count);
            
            float angleR = Random.value * Mathf.PI * 2f;
            Vector2 center = new Vector2(Mathf.Cos(angleR), Mathf.Sin(angleR)) * maxSpawnRadius;
            
            const float spacing = 0.3f;
            
            int side = Mathf.CeilToInt(Mathf.Sqrt(count));
            float half = (side - 1) * 0.5f * spacing;

            for (int i = 0; i < count; i++)
            {
                int row = i / side;
                int col = i % side;
                
                float x = center.x + (col * spacing) - half;
                float y = center.y + (row * spacing) - half;

                list.Add(origin + new Vector3(x, y, 0f));
            }
            return list;
        }
        
        private static EnemySpawnInfo PickRandom(List<EnemySpawnInfo> list)
        {
            if (list == null || list.Count == 0) return null;
            float total = 0f;
            foreach (var e in list) total += Mathf.Max(0.0001f, e.Weight);
            float r = Random.value * total;
            float cum = 0f;
            foreach (var e in list)
            {
                cum += Mathf.Max(0.0001f, e.Weight);
                if (r <= cum) return e;
            }
            return list[0];
        }

        private void CleanupEnemies()
        {
            foreach (BaseEnemy e in enemySystem.GetEnemies())
                ReleaseEnemy(e);
            enemySystem.ClearEnemies();
            _aliveCount = 0;
        }
    }
}
