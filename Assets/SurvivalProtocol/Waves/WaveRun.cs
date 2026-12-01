using System;
using UnityEngine;

namespace RGame.RoguelikeKit
{
    public sealed class WaveRun : MonoBehaviour
    {
        private enum State { Preparing, Fighting, Intermission, Ended }

        private WaveEncounterConfig config;
        private StageManager stage;
        private RuntimeStageConfigSO runtime;
        private PlayerHit playerHit;
        private Transform playerTransform;
        private WaveRunView view;
        private WaveShop shop;
        private SkillDataSO selectedWeapon;
        private CombatPhysicsScope physicsScope;
        private State state;
        private int waveIndex;
        private float remaining;
        private LockdownEnemy objective;
        private bool objectiveDefeated;
        private double survivalTime;
        private double waveStartedAt;
        private float spawnBudget;
        private int bossKills;
        private bool IsEndless => config.Endless;
        private bool IsEndlessBoss => IsEndless && config.Endless.IsBossWave(waveIndex);
        private WaveDefinition CurrentWave => config.Waves[waveIndex];

        internal void Initialize(WaveEncounterConfig encounter, StageManager stageManager,
            RuntimeStageConfigSO runtimeStage, Player player)
        {
            config = encounter;
            stage = stageManager;
            runtime = runtimeStage;
            if (config.FixedPhysicsHz > 0 || config.FilterEnemySensors || config.UseCrowdSeparation ||
                config.PhysicsJobsEnemyThreshold > 0)
            {
                physicsScope = new CombatPhysicsScope(config.FixedPhysicsHz, config.FilterEnemySensors,
                    useCrowdBodyLayer: config.UseCrowdSeparation, enableJobsAt: config.PhysicsJobsEnemyThreshold);
                runtime.EnemySensorLayer = physicsScope.SensorLayer;
                runtime.CrowdBodyLayer = physicsScope.CrowdBodyLayer;
                runtime.ContactDrivenMelee = config.ContactDrivenMelee;
                if (config.UseCrowdSeparation)
                {
                    runtime.CrowdSteering = gameObject.AddComponent<CrowdSeparation>();
                    runtime.CrowdSteering.ConfigureMovement(player, config.CrowdMovement);
                }
            }
            runtime.OnCompleted = CompleteWave;
            playerTransform = player.transform;
            if (config.ArenaHalfExtents.x > 0f && config.ArenaHalfExtents.y > 0f)
            {
                player.GetComponent<PlayerMovement>().SetArenaBounds(config.ArenaHalfExtents);
                CreateArenaBoundary();
            }
            playerHit = player.GetComponentInChildren<PlayerHit>();
            playerHit.OnDie += OnPlayerDeath;
            view = new GameObject("Wave HUD").AddComponent<WaveRunView>();
            view.transform.SetParent(transform);
            var skills = FindFirstObjectByType<SkillManager>();
            if (skills && config.Shop?.Catalog != null)
            {
                int seed = config.Shop.UseFixedSeed ? config.Shop.Seed : Guid.NewGuid().GetHashCode();
                shop = new WaveShop(config.Shop, skills, config.RunStats, seed);
                if (!shop.HasCatalog)
                    shop = null;
            }
            view.Initialize(BeginPreparation, Repair, Abandon, Buy, Refresh, SelectWeapon, Sell, Combine);
            BeginPreparation();
        }

        private void BeginPreparation()
        {
            if (state == State.Intermission)
                Time.timeScale = 1f;

            state = State.Preparing;
            remaining = config.PreparationSeconds;
            view.ShowCombatHud();
            UpdateHud();
        }

        private void Update()
        {
            if (state != State.Preparing && state != State.Fighting)
                return;

            if (IsEndless)
            {
                UpdateEndless(Time.deltaTime);
                return;
            }

            if (state == State.Fighting && CurrentWave.Objective)
            {
                if (objectiveDefeated)
                    CompleteWave();
                else
                    view.SetObjective(objective);
                return;
            }

            remaining = Mathf.Max(0f, remaining - Time.deltaTime);
            UpdateHud();
            if (remaining > 0f)
                return;

            if (state == State.Preparing)
                BeginWave();
            else
                CompleteWave();
        }

        private void UpdateHud()
        {
            bool preparing = state == State.Preparing;
            if (IsEndless)
            {
                var rules = config.Endless;
                int untilBoss = IsEndlessBoss ? 0 : Mathf.CeilToInt(
                    (rules.SurvivalWavesPerBoss - 1 - waveIndex % (rules.SurvivalWavesPerBoss + 1)) *
                    rules.SurvivalSeconds + (preparing ? rules.SurvivalSeconds : remaining));
                view.SetEndlessTimer(waveIndex + 1, (int)survivalTime, rules.Tier(survivalTime),
                    preparing ? Mathf.CeilToInt(remaining) : untilBoss, preparing, IsEndlessBoss);
                return;
            }

            view.SetTimer(waveIndex + 1, config.Waves.Length, Mathf.CeilToInt(remaining), preparing,
                !preparing && CurrentWave.Objective);
        }

        private void UpdateEndless(float elapsed)
        {
            if (elapsed <= 0f)
                return;

            if (state == State.Preparing)
            {
                remaining = Mathf.Max(0f, remaining - elapsed);
                if (remaining == 0f)
                    BeginWave();
                else
                    UpdateHud();
                return;
            }

            bool boss = IsEndlessBoss;
            if (boss)
                survivalTime += elapsed;
            else
            {
                remaining = Mathf.Max(0f, remaining - elapsed);
                survivalTime = waveStartedAt + (config.Endless.SurvivalSeconds - remaining);
            }
            if (boss ? objectiveDefeated : remaining == 0f)
            {
                CompleteWave();
                return;
            }

            var rules = config.Endless;
            int tier = rules.Tier(survivalTime);
            if (stage.ActiveEnemyCount >= rules.ActiveEnemyLimit)
                spawnBudget = 0f;
            else
                spawnBudget += rules.SpawnRate(tier, boss) * elapsed;
            while (spawnBudget >= 1f && stage.ActiveEnemyCount < rules.ActiveEnemyLimit)
            {
                spawnBudget -= 1f;
                string key = rules.PickEnemy(survivalTime);
                if (key != null)
                    stage.SpawnEndlessSupport(key, EndlessSpawnPosition(), rules.Scaling(tier));
            }
            if (boss)
                view.SetObjective(objective);
            UpdateHud();
        }

        private Vector3 EndlessSpawnPosition()
        {
            Vector2 origin = playerTransform.position;
            float angle = UnityEngine.Random.value * Mathf.PI * 2f;
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * UnityEngine.Random.Range(6f, 8f);
            Vector2 bounds = config.ArenaHalfExtents - Vector2.one * 0.5f;
            if (bounds.x <= 0f || bounds.y <= 0f)
                return origin + offset;

            Vector2 Clamp(Vector2 point) => new Vector2(Mathf.Clamp(point.x, -bounds.x, bounds.x),
                Mathf.Clamp(point.y, -bounds.y, bounds.y));
            Vector2 position = Clamp(origin + offset);
            return (position - origin).sqrMagnitude < 16f ? Clamp(origin - offset) : position;
        }

        private void LateUpdate()
        {
            physicsScope?.UpdateEnemyCount(state == State.Fighting ? stage.ActiveEnemyCount : 0);
        }

        private void BeginWave()
        {
            state = State.Fighting;
            objectiveDefeated = false;
            if (IsEndless)
            {
                remaining = config.Endless.SurvivalSeconds;
                waveStartedAt = survivalTime;
                spawnBudget = 0f;
                stage.BeginManualStage(runtime);
                if (IsEndlessBoss)
                {
                    var rules = config.Endless;
                    SpawnObjective(rules.BossFor(waveIndex), rules.Scaling(rules.Tier(survivalTime)));
                }
            }
            else
            {
                var wave = CurrentWave;
                remaining = wave.DurationSeconds;
                runtime.SelectStageConfig = wave.Spawns;
                stage.BeginStage(runtime);
                if (wave.Objective)
                    SpawnObjective(wave.Objective);
            }
            UpdateHud();
        }

        private void SpawnObjective(LockdownEnemy prefab, EnemySpawnScaling scaling = default)
        {
            Vector3 origin = playerTransform.position;
            Vector2 limit = config.ArenaHalfExtents;
            float offsetX = limit.x > 0f && origin.x + 6f > limit.x ? -6f : 6f;
            var position = new Vector3(origin.x + offsetX,
                limit.y > 0f ? Mathf.Min(origin.y + 1f, limit.y) : origin.y + 1f, origin.z);
            objective = stage.SpawnObjective(prefab, position, scaling);
            if (!objective)
            {
                Debug.LogError($"Could not spawn wave objective {prefab.name}.");
                Abandon();
                return;
            }
            objective.OnDeath += OnObjectiveDeath;
            if (IsEndlessBoss || objective.PhaseCount > 1)
                GetComponent<SceneMusic>()?.PlayBoss();
            view.SetObjective(objective);
        }

        private void OnObjectiveDeath(BaseEnemy enemy)
        {
            if (enemy != objective) return;
            ClearObjective();
            objectiveDefeated = true;
            if (IsEndless)
                bossKills++;
        }

        private void CreateArenaBoundary()
        {
            var line = new GameObject("Arena boundary").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = config.ArenaBoundaryMaterial;
            line.useWorldSpace = true;
            line.loop = true;
            line.positionCount = 4;
            line.widthMultiplier = 0.075f;
            line.sortingOrder = -5;
            line.startColor = line.endColor = new Color32(93, 166, 171, 255);
            Vector2 bounds = config.ArenaHalfExtents;
            line.SetPosition(0, new Vector3(-bounds.x, -bounds.y, 0f));
            line.SetPosition(1, new Vector3(-bounds.x, bounds.y, 0f));
            line.SetPosition(2, new Vector3(bounds.x, bounds.y, 0f));
            line.SetPosition(3, new Vector3(bounds.x, -bounds.y, 0f));
        }

        private void CompleteWave()
        {
            bool boss = IsEndlessBoss;
            if (state != State.Fighting || ((IsEndless ? boss : CurrentWave.Objective != null) && !objectiveDefeated))
                return;

            int reward = IsEndless ? config.Endless.Reward(config.Endless.Tier(survivalTime), boss) : CurrentWave.Reward;
            config.RunStats.CurrentGetGold = (int)Math.Min(int.MaxValue, (long)config.RunStats.CurrentGetGold + reward);
            ClearWave();
            if (boss)
                GetComponent<SceneMusic>()?.PlayBackground();

            if (!IsEndless && waveIndex + 1 >= config.Waves.Length)
            {
                state = State.Ended;
                physicsScope?.Dispose();
                view.Hide();
                config.Win.RaiseEvent();
                return;
            }

            int completed = ++waveIndex;
            state = State.Intermission;
            Time.timeScale = 0f;
            shop?.Open();
            selectedWeapon = null;
            view.ShowIntermission(completed, reward, shop != null);
            UpdateIntermission();
        }

        private void Repair()
        {
            if (state != State.Intermission || !CanRepair())
                return;

            config.RunStats.CurrentGetGold -= config.RepairPrice;
            config.PlayerStats.ModifyValue("HP", config.RepairHealth);
            UpdateIntermission();
        }

        private bool CanRepair()
        {
            return config.RunStats.CurrentGetGold >= config.RepairPrice &&
                   config.PlayerStats.GetValue("HP") < config.PlayerStats.GetMaxValue("HP");
        }

        private void UpdateIntermission()
        {
            view.SetRepair(config.RunStats.CurrentGetGold, config.RepairPrice, config.RepairHealth, CanRepair());
            if (shop != null)
                view.SetShop(shop, selectedWeapon);
        }

        private void Buy(int slot)
        {
            if (state == State.Intermission && shop != null && shop.TryBuy(slot))
                UpdateIntermission();
        }

        private void Refresh()
        {
            if (state == State.Intermission && shop != null && shop.TryRefresh())
                UpdateIntermission();
        }

        private void SelectWeapon(int slot)
        {
            if (state != State.Intermission || shop == null || (uint)slot >= shop.Weapons.Count)
                return;

            selectedWeapon = shop.Weapons[slot] == selectedWeapon ? null : shop.Weapons[slot];
            UpdateIntermission();
        }

        private void Sell()
        {
            if (state != State.Intermission || shop == null || !shop.TrySell(selectedWeapon))
                return;

            selectedWeapon = null;
            UpdateIntermission();
        }

        private void Combine()
        {
            if (state == State.Intermission && shop != null &&
                shop.TryCombine(selectedWeapon, shop.FindMatchingWeapon(selectedWeapon)))
                UpdateIntermission();
        }

        private void OnPlayerDeath()
        {
            state = State.Ended;
            RecordEndlessResult();
            ClearWave();
            physicsScope?.Dispose();
            view.Hide();
        }

        private void Abandon()
        {
            if (state == State.Ended)
                return;

            Time.timeScale = 1f;
            state = State.Ended;
            RecordEndlessResult();
            ClearWave();
            physicsScope?.Dispose();
            view.Hide();
            if (IsEndless)
                config.Endless.Finish.RaiseEvent();
            else
                config.LoadMenu.RaiseEvent(config.MainMenu);
        }

        private void RecordEndlessResult()
        {
            if (IsEndless)
                config.RunStats.EndlessSummary = new EndlessResult((int)survivalTime, waveIndex, bossKills);
        }

        private void ClearWave()
        {
            ClearObjective();
            config.ClearBuffs.RaiseEvent();
            stage.StopStage(runtime);
            config.Pool.RecycleAll();
        }

        private void ClearObjective()
        {
            if (objective)
                objective.OnDeath -= OnObjectiveDeath;
            objective = null;
        }

        private void OnDestroy()
        {
            if (runtime == null)
                return;
            ClearObjective();
            if (playerHit != null)
                playerHit.OnDie -= OnPlayerDeath;
            if (stage != null)
                stage.StopStage(runtime);
            physicsScope?.Dispose();
            if (state == State.Intermission)
                Time.timeScale = 1f;
            runtime.OnCompleted = null;
            Destroy(runtime);
        }
    }
}
