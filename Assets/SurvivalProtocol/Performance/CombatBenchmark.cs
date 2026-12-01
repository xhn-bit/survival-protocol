using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using RGame.CommonStat;
using RGame.Framework;
using RGame.RoguelikeKit;
using Unity.Profiling;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace SurvivalProtocol.Performance
{
    [DefaultExecutionOrder(-100)]
    public sealed class CombatBenchmark : MonoBehaviour
    {
        [SerializeField] private BaseEnemy enemyPrefab;
        [SerializeField] private GlobalConfigSO globalConfig;
        [SerializeField] private EnemySystem enemySystem;
        [SerializeField] private GeneratorMapChannelSO generateMap;
        [SerializeField] private MapConfigSO mapConfig;
        [SerializeField] private Camera benchmarkCamera;
        [SerializeField] private LifecycleProbe lifecycleProbe;
        [SerializeField] private GameObject combatPlayerPrefab;
        [SerializeField] private ToNearestSkill combatProjectilePrefab;
        [SerializeField] private PoolRuntimeSO combatPool;
        [SerializeField] private CommonStatRuntimeSO combatPlayerStats;
        [SerializeField, Range(0, 10000)] private int enemyCount = 100;

        private const int QueriesPerSimulationSecond = 30;
        private const int TargetFrameRate = 240;
        private static readonly ProfilerMarker QueryMarker = new ProfilerMarker("SurvivalProtocol.TargetQuery");

        private readonly FrameTiming[] frameTimings = new FrameTiming[1];
        private readonly List<BaseEnemy> enemies = new List<BaseEnemy>();
        private readonly List<BaseEnemy> queryTargets = new List<BaseEnemy>(EnemySystem.MaxTargets);
        private Player target;
        private Transform targetMotionRoot;
        private CombatWorkload combat;
        private bool contactDrivenWeapon;
        private string detection;
        private string sensors;
        private int fixedSteps;
        private int frameFixedSteps;
        private int lastFrameFixedSteps;
        private int queryInterval;
        private int frameQueries;
        private long frameQueryTicks;
        private int queryHits;
        private bool running;
        private CombatPhysicsScope physicsScope;
        private CrowdSeparation crowd;
        private Vector2[] densitySnapshot;
        private int densityStep;
        private bool sampledDensity;
        private PhysicsJobOptions2D? previousJobOptions;

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-combat-crowd-probe") >= 0)
            {
                CrowdGridProbe.Run(CombatBenchmarkOptions.Read("-combat-output"));
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-combat-physics-jobs-probe") >= 0)
            {
                ProbePhysicsJobs(CombatBenchmarkOptions.Read("-combat-output"));
                yield break;
            }

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFrameRate;
            Time.timeScale = 1f;
            int fixedHz = CombatBenchmarkOptions.ReadInt("-combat-fixed-hz", 240, 60, 240);
            if (fixedHz % QueriesPerSimulationSecond != 0)
                throw new ArgumentException("-combat-fixed-hz must be a multiple of 30 between 60 and 240.");

            bool filterSensors = Array.IndexOf(Environment.GetCommandLineArgs(), "-combat-filter-sensors") >= 0;
            bool ignoreBodies = Array.IndexOf(Environment.GetCommandLineArgs(), "-combat-ignore-bodies") >= 0;
            string crowdMode = CombatBenchmarkOptions.Read("-combat-crowd") ?? "off";
            if (crowdMode != "off" && crowdMode != "no-bodies" && crowdMode != "separation")
                throw new ArgumentException("-combat-crowd must be off, no-bodies or separation.");
            if (ignoreBodies && crowdMode != "off")
                throw new ArgumentException("Use either -combat-ignore-bodies or -combat-crowd.");
            physicsScope = new CombatPhysicsScope(fixedHz, filterSensors, ignoreBodies, crowdMode != "off");
            if (crowdMode == "separation")
                crowd = gameObject.AddComponent<CrowdSeparation>();
            queryInterval = fixedHz / QueriesPerSimulationSecond;
            densityStep = fixedHz * 4;

            var targetObject = new GameObject("Benchmark Target");
            target = targetObject.AddComponent<Player>();
            target.enabled = false;
            globalConfig.GlobalPlayer = target;
            targetMotionRoot = target.transform;

            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-combat-lifecycle") >= 0)
            {
                yield return lifecycleProbe.Run(target);
                yield break;
            }

            int count = CombatBenchmarkOptions.ReadInt("-combat-count", enemyCount, 0, 10000);
            int seed = CombatBenchmarkOptions.ReadInt("-combat-seed", 2718, int.MinValue, int.MaxValue);
            int warmupSeconds = CombatBenchmarkOptions.ReadInt("-combat-warmup", 10, 1, 120);
            int sampleSeconds = CombatBenchmarkOptions.ReadInt("-combat-sample", 30, 1, 120);
            string output = CombatBenchmarkOptions.Read("-combat-output");
            detection = ReadVariant("-combat-detection", "prefab", "discrete");
            sensors = ReadVariant("-combat-sensors", "both", "hit-only", "none");
            string meleeWeapons = ReadVariant("-combat-melee-weapon", "fixed", "contact");
            string workload = ReadVariant("-combat-workload", "pursuit", "mixed");
            contactDrivenWeapon = meleeWeapons == "contact";
            string jobs = ReadVariant("-combat-physics-jobs", "project", "sorted", "unsorted");
            string movement = ReadVariant("-combat-movement", "individual", "batched", "staggered");
            if (workload == "mixed")
            {
                if (sensors != "both")
                    throw new ArgumentException("-combat-workload mixed requires both enemy sensors.");
                Destroy(targetObject);
                combat = new CombatWorkload(combatPlayerPrefab, combatProjectilePrefab, combatPool,
                    combatPlayerStats, enemies, enemySystem, count, seed);
                target = combat.Player;
                targetMotionRoot = combat.MotionRoot;
                globalConfig.GlobalPlayer = target;
            }

            if (crowd)
                crowd.ConfigureMovement(target, movement switch
                {
                    "batched" => CrowdMovementMode.Batched,
                    "staggered" => CrowdMovementMode.DistanceStaggered,
                    _ => CrowdMovementMode.Individual
                });
            else if (movement != "individual")
                throw new ArgumentException("-combat-movement requires -combat-crowd separation.");
            if (meleeWeapons == "contact" && physicsScope.CrowdBodyLayer < 0)
                throw new ArgumentException("-combat-melee-weapon contact requires a crowd body layer.");
            if (jobs != "project")
            {
                var options = Physics2D.jobOptions;
                previousJobOptions = options;
                options.useMultithreading = true;
                options.useConsistencySorting = jobs == "sorted";
                Physics2D.jobOptions = options;
            }
            densitySnapshot = new Vector2[count];

            var map = new GameObject("Benchmark Map");
            UnityEngine.Random.InitState(seed);
            var setup = Stopwatch.StartNew();
            generateMap.RaiseEvent(mapConfig, map.transform);
            double mapMilliseconds = setup.Elapsed.TotalMilliseconds;
            int tiles = map.transform.childCount;

            setup.Restart();
            SpawnEnemies(count, seed);
            double spawnMilliseconds = setup.Elapsed.TotalMilliseconds;

            var frames = new List<FrameSample>(sampleSeconds * (TargetFrameRate + 5));
            using var enemyUpdate = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, BaseEnemy.UpdateMarkerName);
            using var meleeUpdate = ProfilerRecorder.StartNew(EnemyMeleeWeapon.UpdateMarker);
            using var allocation = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            using var memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            using var drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var physics = ProfilerRecorder.StartNew(ProfilerCategory.Physics2D, "Physics2D.Simulate");
            using var contacts = ProfilerRecorder.StartNew(ProfilerCategory.Physics2D, "Total Contacts");
            using var addedContacts = ProfilerRecorder.StartNew(ProfilerCategory.Physics2D, "Added Contacts");
            using var callbacks = ProfilerRecorder.StartNew(ProfilerCategory.Physics2D, "Total Callbacks");
            using var shapes = ProfilerRecorder.StartNew(ProfilerCategory.Physics2D, "Total Shapes");
            using var broadphaseUpdates = ProfilerRecorder.StartNew(ProfilerCategory.Physics2D, "Broadphase Updates");
            using var broadphasePairs = ProfilerRecorder.StartNew(ProfilerCategory.Physics2D, "Broadphase Pairs");
            using var syncColliders = ProfilerRecorder.StartNew(ProfilerCategory.Physics2D, "Transform Sync Colliders");

            running = true;
            yield return new WaitForSecondsRealtime(warmupSeconds);
            ResetFrameTotals();
            yield return null;

            int startCount = AliveCount();
            int startPending = combat?.PendingRespawns ?? 0;
            int startShots = combat?.Shots ?? 0;
            int startKills = combat?.Kills ?? 0;
            int startRespawns = combat?.Respawns ?? 0;
            int startHealth = combat?.PlayerHealth ?? 0;
            int startCrowdUpdates = crowd ? crowd.CompletedUpdates : 0;
            long startCrowdTicks = crowd ? crowd.ElapsedTicks : 0L;
            long startMovementUpdates = crowd ? crowd.MovementUpdates : 0L;
            double start = Time.realtimeSinceStartupAsDouble;
            ulong previousTimestamp = 0;
            while (Time.realtimeSinceStartupAsDouble - start < sampleSeconds)
            {
                FrameTimingManager.CaptureFrameTimings();
                double cpu = -1d;
                double gpu = -1d;
                if (FrameTimingManager.GetLatestTimings(1, frameTimings) > 0 &&
                    frameTimings[0].frameStartTimestamp != previousTimestamp)
                {
                    var timing = frameTimings[0];
                    previousTimestamp = timing.frameStartTimestamp;
                    cpu = timing.cpuMainThreadFrameTime > 0d ? timing.cpuMainThreadFrameTime : -1d;
                    gpu = timing.gpuFrameTime > 0d ? timing.gpuFrameTime : -1d;
                }

                frames.Add(new FrameSample
                {
                    frameMs = Time.unscaledDeltaTime * 1000f,
                    cpuMainThreadMs = cpu,
                    gpuMs = gpu,
                    enemyUpdateMs = lastFrameFixedSteps > 0 ? ReadMilliseconds(enemyUpdate) : 0d,
                    meleeWeaponMs = !meleeUpdate.Valid ? -1d :
                        lastFrameFixedSteps > 0 ? Math.Max(0d, ReadMilliseconds(meleeUpdate)) : 0d,
                    physics2DMs = lastFrameFixedSteps > 0 ? ReadMilliseconds(physics) : 0d,
                    profiledFixedSteps = lastFrameFixedSteps,
                    totalContacts = Read(contacts),
                    addedContacts = Read(addedContacts),
                    physicsCallbacks = Read(callbacks),
                    physicsShapes = Read(shapes),
                    broadphaseUpdates = Read(broadphaseUpdates),
                    broadphasePairs = Read(broadphasePairs),
                    transformSyncColliders = Read(syncColliders),
                    activeProjectiles = combat?.ActiveProjectiles ?? 0,
                    activeDamagePopups = combat?.ActiveDamagePopups ?? 0,
                    activeDrops = combat?.ActiveDrops ?? 0,
                    queryMs = frameQueryTicks * (1000d / Stopwatch.Frequency),
                    queries = frameQueries,
                    fixedSteps = frameFixedSteps,
                    gcBytes = Read(allocation),
                    usedMemoryBytes = Read(memory),
                    drawCalls = Read(drawCalls)
                });
                ResetFrameTotals();
                yield return null;
            }

            double elapsed = Time.realtimeSinceStartupAsDouble - start;
            running = false;
            int crowdUpdates = crowd ? crowd.CompletedUpdates - startCrowdUpdates : 0;
            long crowdTicks = crowd ? crowd.ElapsedTicks - startCrowdTicks : 0L;
            var (closePairs, overlappingCenters) = CountNearbyPairs();
            var result = new BenchmarkResult
            {
                enemyPrefab = enemyPrefab.name,
                requestedEnemies = count,
                liveAtSampleStart = startCount,
                liveAtSampleEnd = AliveCount(),
                tiles = tiles,
                seed = seed,
                warmupSeconds = warmupSeconds,
                elapsedSeconds = elapsed,
                frameCount = frames.Count,
                mapGenerationMs = mapMilliseconds,
                enemySpawnMs = spawnMilliseconds,
                averageFps = frames.Count / elapsed,
                queryHitsIncludingWarmup = queryHits,
                fixedDeltaTime = Time.fixedDeltaTime,
                fixedHz = fixedHz,
                filterEnemySensors = filterSensors,
                ignoreEnemyBodies = ignoreBodies,
                crowdMode = crowdMode,
                movementMode = movement,
                batchedMovementUpdates = crowd ? crowd.MovementUpdates - startMovementUpdates : 0L,
                collisionDetection = detection,
                sensorMode = sensors,
                meleeWeaponMode = meleeWeapons,
                workload = workload,
                pendingRespawnsAtStart = startPending,
                pendingRespawnsAtEnd = combat?.PendingRespawns ?? 0,
                shotsDuringSample = (combat?.Shots ?? 0) - startShots,
                killsDuringSample = (combat?.Kills ?? 0) - startKills,
                respawnsDuringSample = (combat?.Respawns ?? 0) - startRespawns,
                playerDamageDuringSample = startHealth - (combat?.PlayerHealth ?? 0),
                physicsJobs = jobs,
                physicsMultithreading = Physics2D.jobOptions.useMultithreading,
                physicsConsistencySorting = Physics2D.jobOptions.useConsistencySorting,
                crowdUpdates = crowdUpdates,
                averageCrowdUpdateMs = crowdUpdates > 0 ? crowdTicks * (1000d / Stopwatch.Frequency / crowdUpdates) : 0d,
                densitySampleSimSeconds = sampledDensity ? densityStep / (double)fixedHz : -1d,
                closePairs = closePairs,
                overlappingCenters = overlappingCenters,
                screenWidth = Screen.width,
                screenHeight = Screen.height,
                quality = QualitySettings.names[QualitySettings.GetQualityLevel()],
                graphicsApi = SystemInfo.graphicsDeviceType.ToString(),
                graphicsDevice = SystemInfo.graphicsDeviceName,
                processor = SystemInfo.processorType,
                systemMemoryMiB = SystemInfo.systemMemorySize,
                unityVersion = Application.unityVersion,
                developmentBuild = Debug.isDebugBuild,
                frames = frames.ToArray()
            };
            bool healthyPopulation = result.liveAtSampleStart + result.pendingRespawnsAtStart == count &&
                                     result.liveAtSampleEnd + result.pendingRespawnsAtEnd == count;
            bool combatRan = combat == null || (result.shotsDuringSample > 0 && result.killsDuringSample > 0 &&
                result.respawnsDuringSample > 0 && result.playerDamageDuringSample > 0 &&
                frames.Any(frame => frame.activeDamagePopups > 0) && frames.Any(frame => frame.activeDrops > 0));
            CombatBenchmarkOptions.Finish(output, JsonUtility.ToJson(result), healthyPopulation && combatRan ? 0 : 1);
        }

        private void FixedUpdate()
        {
            if (!running)
                return;

            fixedSteps++;
            frameFixedSteps++;
            if (combat != null)
            {
                while (combat.TryGetReplacement(out int index, out Vector3 position))
                    enemies[index] = SpawnEnemy(position, null, index);
            }
            if (fixedSteps == densityStep)
            {
                for (int i = 0; i < enemies.Count; i++)
                    densitySnapshot[i] = enemies[i] ? enemies[i].MyRigidbody2D.position : Vector2.positiveInfinity;
                sampledDensity = true;
            }
            float angle = fixedSteps * Time.fixedDeltaTime * 0.4f;
            targetMotionRoot.position = new Vector3(Mathf.Sin(angle) * 8f, Mathf.Cos(angle) * 5f, 0f);
            if (combat != null && fixedSteps % (queryInterval * QueriesPerSimulationSecond) == 0)
                combat.ExerciseMeleeContact();

            if (fixedSteps % queryInterval == 0)
            {
                long start = Stopwatch.GetTimestamp();
                using (QueryMarker.Auto())
                    enemySystem.FillNearestEnemies(target.transform.position, 12f, 7f, queryTargets);
                queryHits += queryTargets.Count;
                frameQueryTicks += Stopwatch.GetTimestamp() - start;
                frameQueries++;
                combat?.Fire(target.transform.position, queryTargets);
            }
        }

        private void LateUpdate()
        {
            if (running)
            {
                var position = target.transform.position;
                benchmarkCamera.transform.position = new Vector3(position.x, position.y, -10f);
            }
        }

        private void SpawnEnemies(int count, int seed)
        {
            enemies.Capacity = count;
            var random = new System.Random(seed);
            var root = new GameObject("Benchmark Enemies").transform;
            for (int i = 0; i < count; i++)
            {
                float angle = (float)(random.NextDouble() * Math.PI * 2d);
                float radius = Mathf.Sqrt(Mathf.Lerp(36f, 1225f, (float)random.NextDouble()));
                var position = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
                enemies.Add(SpawnEnemy(position, root, i));
            }
        }

        private BaseEnemy SpawnEnemy(Vector3 position, Transform root, int index)
        {
            var enemy = combat == null
                ? Instantiate(enemyPrefab, position, Quaternion.identity, root)
                : combat.Spawn(position, index);
            if (physicsScope.SensorLayer >= 0)
                enemy.SetSensorLayer(physicsScope.SensorLayer);
            if (physicsScope.CrowdBodyLayer >= 0 && enemy is MeleeEnemy melee)
                melee.UseCrowdLayer(physicsScope.CrowdBodyLayer, crowd, contactDrivenWeapon);
            if (detection == "discrete")
                enemy.MyRigidbody2D.collisionDetectionMode = CollisionDetectionMode2D.Discrete;
            if (sensors != "both" && enemy.MyWeapon && enemy.MyWeapon.TryGetComponent<Collider2D>(out var weapon))
                weapon.enabled = false;
            if (sensors == "none" && enemy.MyHit && enemy.MyHit.TryGetComponent<Collider2D>(out var hit))
                hit.enabled = false;
            enemySystem.AddEnemy(enemy);
            return enemy;
        }

        private int AliveCount() => enemies.Count(enemy => enemy && enemy.gameObject.activeInHierarchy);

        private (int closePairs, int overlappingCenters) CountNearbyPairs()
        {
            if (!sampledDensity)
                return (-1, -1);

            int closePairs = 0;
            int overlappingCenters = 0;
            for (int i = 0; i < densitySnapshot.Length; i++)
            {
                for (int j = i + 1; j < densitySnapshot.Length; j++)
                {
                    float distanceSquared = (densitySnapshot[i] - densitySnapshot[j]).sqrMagnitude;
                    if (distanceSquared < 0.35f * 0.35f)
                        closePairs++;
                    if (distanceSquared < 0.05f * 0.05f)
                        overlappingCenters++;
                }
            }

            return (closePairs, overlappingCenters);
        }

        private void ResetFrameTotals()
        {
            lastFrameFixedSteps = frameFixedSteps;
            frameFixedSteps = 0;
            frameQueries = 0;
            frameQueryTicks = 0;
        }

        private void OnDestroy()
        {
            combat?.Dispose();
            physicsScope?.Dispose();
            if (previousJobOptions.HasValue)
                Physics2D.jobOptions = previousJobOptions.Value;
            if (globalConfig.GlobalPlayer == target)
                globalConfig.GlobalPlayer = null;

            foreach (var enemy in enemies)
                enemySystem.RemoveEnemy(enemy);
        }

        private static long Read(ProfilerRecorder recorder) => recorder.Valid && recorder.Count > 0 ? recorder.LastValue : -1L;

        private static string ReadVariant(string option, params string[] values)
        {
            string value = CombatBenchmarkOptions.Read(option) ?? values[0];
            if (!values.Contains(value))
                throw new ArgumentException($"{option} must be one of {string.Join(", ", values)}.");
            return value;
        }

        private static void ProbePhysicsJobs(string output)
        {
            var original = Physics2D.jobOptions;
            var singleThread = original;
            singleThread.useMultithreading = false;
            singleThread.useConsistencySorting = false;
            var result = new PhysicsJobsProbeResult();
            try
            {
                Physics2D.jobOptions = singleThread;
                using (var scope = new CombatPhysicsScope(0, false, enableJobsAt: 10))
                {
                    scope.UpdateEnemyCount(9);
                    result.belowThresholdInherits = Physics2D.jobOptions.Equals(singleThread);
                    scope.UpdateEnemyCount(10);
                    result.thresholdEnablesSortedJobs = Physics2D.jobOptions.useMultithreading &&
                                                        Physics2D.jobOptions.useConsistencySorting;
                    scope.UpdateEnemyCount(8);
                    result.exitBandKeepsJobs = Physics2D.jobOptions.useMultithreading;
                    scope.UpdateEnemyCount(7);
                    result.belowExitBandRestores = Physics2D.jobOptions.Equals(singleThread);
                    scope.UpdateEnemyCount(10);
                    result.secondActivationWorks = Physics2D.jobOptions.useMultithreading;
                }
                result.disposeRestores = Physics2D.jobOptions.Equals(singleThread);

                var parallel = singleThread;
                parallel.useMultithreading = true;
                Physics2D.jobOptions = parallel;
                using (var scope = new CombatPhysicsScope(0, false, enableJobsAt: 10))
                    scope.UpdateEnemyCount(20);
                result.existingParallelConfigPreserved = Physics2D.jobOptions.Equals(parallel);
            }
            finally
            {
                Physics2D.jobOptions = original;
            }
            result.passed = result.belowThresholdInherits && result.thresholdEnablesSortedJobs &&
                            result.exitBandKeepsJobs && result.belowExitBandRestores && result.secondActivationWorks &&
                            result.disposeRestores && result.existingParallelConfigPreserved;
            CombatBenchmarkOptions.Finish(output, JsonUtility.ToJson(result, true), result.passed ? 0 : 1);
        }

        private static double ReadMilliseconds(ProfilerRecorder recorder)
        {
            long value = Read(recorder);
            return value >= 0 ? value / 1_000_000d : -1d;
        }

        [Serializable]
        private sealed class PhysicsJobsProbeResult
        {
            public bool belowThresholdInherits, thresholdEnablesSortedJobs, exitBandKeepsJobs, belowExitBandRestores;
            public bool secondActivationWorks, disposeRestores, existingParallelConfigPreserved, passed;
        }

        [Serializable]
        private struct FrameSample
        {
            public double frameMs, cpuMainThreadMs, gpuMs, enemyUpdateMs, physics2DMs, queryMs, meleeWeaponMs;
            public int queries, fixedSteps, profiledFixedSteps;
            public int activeProjectiles, activeDamagePopups, activeDrops;
            public long totalContacts, addedContacts, physicsCallbacks, physicsShapes;
            public long broadphaseUpdates, broadphasePairs, transformSyncColliders;
            public long gcBytes, usedMemoryBytes, drawCalls;
        }

        [Serializable]
        private sealed class BenchmarkResult
        {
            public int requestedEnemies, liveAtSampleStart, liveAtSampleEnd, tiles, seed, warmupSeconds, frameCount;
            public int queryHitsIncludingWarmup, screenWidth, screenHeight, systemMemoryMiB;
            public double elapsedSeconds, mapGenerationMs, enemySpawnMs, averageFps, fixedDeltaTime;
            public string enemyPrefab, quality, graphicsApi, graphicsDevice, processor, unityVersion;
            public bool developmentBuild;
            public bool filterEnemySensors, ignoreEnemyBodies;
            public int fixedHz;
            public string crowdMode;
            public string movementMode;
            public long batchedMovementUpdates;
            public string collisionDetection, sensorMode, physicsJobs, meleeWeaponMode;
            public string workload;
            public int pendingRespawnsAtStart, pendingRespawnsAtEnd;
            public int shotsDuringSample, killsDuringSample, respawnsDuringSample, playerDamageDuringSample;
            public bool physicsMultithreading, physicsConsistencySorting;
            public int crowdUpdates, closePairs, overlappingCenters;
            public double averageCrowdUpdateMs, densitySampleSimSeconds;
            public FrameSample[] frames;
        }
    }

    internal static class CombatBenchmarkOptions
    {
        internal static string Read(string option)
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, option);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }

        internal static int ReadInt(string option, int fallback, int min, int max)
        {
            return int.TryParse(Read(option), out int value) ? Mathf.Clamp(value, min, max) : fallback;
        }

        internal static void Finish(string output, string json, int exitCode)
        {
            if (!string.IsNullOrEmpty(output))
            {
                string path = Path.GetFullPath(output);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, json);
                Debug.Log($"Benchmark wrote {path} (exit {exitCode})");
            }

            if (!Application.isEditor)
                Application.Quit(exitCode);
            else if (string.IsNullOrEmpty(output))
                Debug.Log(json);
        }
    }
}
