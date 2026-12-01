using System;
using System.IO;
using RGame.CommonStat;
using RGame.Framework;
using RGame.RoguelikeKit;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SurvivalProtocol.Performance
{
    public static class CombatBenchmarkBuild
    {
        private const string ScenePath = "Assets/SurvivalProtocol/Performance/CombatBenchmark.unity";
        private const string Kit = "Assets/RGame/RoguelikeKit/";
        private const string Data = Kit + "ScriptableObjects/";

        [MenuItem("Survival Protocol/Performance/Build Windows Benchmark")]
        public static void BuildWindows()
        {
            string output = CombatBenchmarkOptionsForEditor.Read("-combat-player");
            if (string.IsNullOrEmpty(output) && !Application.isBatchMode)
                output = EditorUtility.SaveFilePanel("Windows benchmark", "Builds", "CombatBenchmark", "exe");

            if (string.IsNullOrEmpty(output))
            {
                if (Application.isBatchMode)
                    throw new ArgumentException("Set -combat-player to the desired .exe path.");
                return;
            }

            if (!File.Exists(ScenePath))
                CreateScene();

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            bool previousSetting = PlayerSettings.enableFrameTimingStats;
            try
            {
                PlayerSettings.enableFrameTimingStats = true;
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    target = BuildTarget.StandaloneWindows64,
                    locationPathName = output,
                    options = BuildOptions.Development
                };
                var report = BuildPipeline.BuildPlayer(options);
                Debug.Log($"COMBAT BENCHMARK BUILD {report.summary.result}, errors={report.summary.totalErrors}");
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("Benchmark player build failed.");
            }
            finally
            {
                PlayerSettings.enableFrameTimingStats = previousSetting;
            }
        }

        private static void CreateScene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                throw new OperationCanceledException();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var camera = new GameObject("Benchmark Camera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 9f;
            camera.transform.position = new Vector3(0, 0, -10f);

            var mapChannel = Load<GeneratorMapChannelSO>(Data + "LogicSO/EventChannels/Map/GeneratorMapChannel.asset");
            Configure(new GameObject("Original Map Generator").AddComponent<MapManager>(),
                ("mGeneratorMapChannelSo", mapChannel),
                ("mProp", Load<GameObject>(Kit + "Prefabs/DropOut/Prop.prefab")),
                ("mMapMaterial", Load<Material>(Kit + "Art/Matrials/Map.mat")));

            var global = Load<GlobalConfigSO>(Data + "RuntimeDataSO/Global/GlobalConfigSO.asset");
            var enemies = Load<EnemySystem>(Data + "LogicSO/EnemySystem/EnemySystem.asset");
            var pool = Load<PoolRuntimeSO>(Data + "RuntimeDataSO/Pool/Pool.asset");
            var spawn = Load<PlayerSpawnChannelSO>(Data + "LogicSO/EventChannels/Player/PlayerSpawnChannelSO.asset");
            var start = Load<StartStageEventChannelSO>(Data + "LogicSO/EventChannels/Stage/StartStageEventChannelSO.asset");
            var win = Load<VoidEventChannelSO>(Data + "LogicSO/EventChannels/UI/OnGameWin.asset");

            var stageObject = new GameObject("Original Stage - Lifecycle Probe");
            stageObject.SetActive(false);
            var stage = stageObject.AddComponent<StageManager>();
            Configure(stage, ("poolRuntime", pool), ("globalConfig", global), ("enemySystem", enemies),
                ("statRuntime", Load<CommonStatRuntimeSO>(Data + "DataSO/Player/PlayerRuntimeStat.asset")),
                ("playerSpawnSO", spawn), ("startStageChannelSO", start), ("gameWinChannelSO", win));

            var driver = new GameObject("Benchmark");
            var probe = driver.AddComponent<LifecycleProbe>();
            Configure(probe, ("stageManager", stage), ("enemySystem", enemies), ("pool", pool),
                ("ghostPrefab", Load<GameObject>(Kit + "Prefabs/Enemy/NewMonster/Ghost/Ghost.prefab").GetComponent<BaseEnemy>()),
                ("playerSpawn", spawn), ("startStage", start), ("gameWin", win));
            var benchmark = driver.AddComponent<CombatBenchmark>();
            Configure(benchmark,
                ("enemyPrefab", Load<GameObject>(Kit + "Prefabs/Enemy/NewMonster/Slime/Slime.prefab").GetComponent<BaseEnemy>()),
                ("globalConfig", global), ("enemySystem", enemies), ("generateMap", mapChannel),
                ("mapConfig", Load<MapConfigSO>(Data + "DataSO/Level/Map/Map1.asset")),
                ("benchmarkCamera", camera), ("lifecycleProbe", probe));
            ConfigureCombatWorkload(benchmark);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Could not save benchmark scene.");
        }

        private static void ConfigureCombatWorkload(CombatBenchmark benchmark)
        {
            Configure(benchmark,
                ("combatPlayerPrefab", Load<GameObject>(Kit + "Prefabs/Player/Fighter.prefab")),
                ("combatProjectilePrefab", Load<GameObject>(Kit + "Prefabs/Skill/ToNearestSkill.prefab").GetComponent<ToNearestSkill>()),
                ("combatPool", Load<PoolRuntimeSO>(Data + "RuntimeDataSO/Pool/Pool.asset")),
                ("combatPlayerStats", Load<CommonStatRuntimeSO>(Data + "DataSO/Player/PlayerRuntimeStat.asset")));
        }

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            return AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);
        }

        private static void Configure(Component component, params (string field, UnityEngine.Object value)[] references)
        {
            var serialized = new SerializedObject(component);
            foreach (var (field, value) in references)
            {
                var property = serialized.FindProperty(field) ?? throw new MissingFieldException(component.GetType().Name, field);
                property.objectReferenceValue = value ?? throw new ArgumentNullException(field);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static class CombatBenchmarkOptionsForEditor
        {
            internal static string Read(string key)
            {
                var args = Environment.GetCommandLineArgs();
                int index = Array.IndexOf(args, key);
                return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
            }
        }
    }
}
