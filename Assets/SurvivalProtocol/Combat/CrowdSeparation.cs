using System.Collections.Generic;
using System.Diagnostics;
using Unity.Profiling;
using UnityEngine;

namespace RGame.RoguelikeKit
{
    public enum CrowdMovementMode
    {
        Individual,
        Batched,
        DistanceStaggered
    }

    // Take one position snapshot before the new steering is consumed.
    [DefaultExecutionOrder(-50)]
    internal sealed class CrowdSeparation : MonoBehaviour
    {
        private const float UpdateInterval = 1f / 30f;
        private const int MovementPhases = 4;
        internal const float NearMovementRadiusSquared = 9f * 9f;
        private static readonly ProfilerMarker UpdateMarker = new("SurvivalProtocol.CrowdSeparation");
        private readonly List<MeleeEnemy> agents = new();
        private readonly Dictionary<MeleeEnemy, int> indexes = new();
        private readonly CrowdGrid grid = new(0.65f);
        private readonly List<Vector2> positions = new();
        private float elapsed = UpdateInterval;
        private CrowdMovementMode movementMode;
        private Player movementPlayer;
        private Transform movementTarget;
        private int nextPhase;
        private int activePhase;

        internal int CompletedUpdates { get; private set; }
        internal int AgentCount => agents.Count;
        internal long ElapsedTicks { get; private set; }
        internal long MovementUpdates { get; private set; }
        internal bool DrivesMovement => movementMode != CrowdMovementMode.Individual;

        internal void ConfigureMovement(Player player, CrowdMovementMode mode)
        {
            movementMode = mode;
            movementPlayer = player;
            movementTarget = player.transform;
        }

        internal int Register(MeleeEnemy enemy)
        {
            int phase = nextPhase++ % MovementPhases;
            if (!indexes.TryAdd(enemy, agents.Count))
                return phase;

            agents.Add(enemy);
            positions.Add(Vector2.zero);
            return phase;
        }

        internal void Unregister(MeleeEnemy enemy)
        {
            if (!indexes.Remove(enemy, out int index))
                return;

            int last = agents.Count - 1;
            if (index != last)
            {
                agents[index] = agents[last];
                indexes[agents[index]] = index;
            }
            agents.RemoveAt(last);
            positions.RemoveAt(last);
        }

        private void FixedUpdate()
        {
            if (agents.Count == 0)
                return;

            float fixedDelta = Time.fixedDeltaTime;
            elapsed += fixedDelta;
            if (elapsed >= UpdateInterval * 0.999f)
            {
                // Spend at most one update per physics step even if the clock jumps.
                elapsed = Mathf.Max(0f, elapsed - UpdateInterval);
                long start = Stopwatch.GetTimestamp();
                using (UpdateMarker.Auto())
                    UpdateSteering();
                ElapsedTicks += Stopwatch.GetTimestamp() - start;
                CompletedUpdates++;
            }

            if (DrivesMovement && movementTarget)
                UpdateMovement(fixedDelta);
        }

        private void UpdateMovement(float fixedDelta)
        {
            using var sample = BaseEnemy.UpdateMarker.Auto();
            double now = Time.fixedTimeAsDouble;
            Vector3 position = movementTarget.position;
            bool stagger = movementMode == CrowdMovementMode.DistanceStaggered;
            for (int i = 0; i < agents.Count; i++)
            {
                if (agents[i].MoveByCrowd(movementPlayer, position, now, fixedDelta, activePhase, stagger))
                    MovementUpdates++;
            }
            activePhase = (activePhase + 1) % MovementPhases;
        }

        private void UpdateSteering()
        {
            grid.Clear();
            for (int i = 0; i < agents.Count; i++)
            {
                if (!agents[i].CanUseCrowdSteering)
                    continue;

                Vector2 position = agents[i].MyRigidbody2D.position;
                positions[i] = position;
                grid.Add(position);
            }

            for (int i = 0; i < agents.Count; i++)
            {
                var enemy = agents[i];
                enemy.CrowdSteering = enemy.CanUseCrowdSteering
                    ? grid.GetSteering(positions[i], enemy.GetInstanceID())
                    : Vector2.zero;
            }
        }
    }

    internal sealed class CrowdGrid
    {
        private struct Bucket
        {
            public Vector2 Sum;
            public int Count;
        }

        private readonly float cellSize;
        private readonly Dictionary<Vector2Int, Bucket> cells = new();

        internal CrowdGrid(float cellSize) => this.cellSize = cellSize;

        internal void Clear() => cells.Clear();

        internal Vector2Int GetCell(Vector2 position) =>
            new(Mathf.FloorToInt(position.x / cellSize), Mathf.FloorToInt(position.y / cellSize));

        internal void Add(Vector2 position)
        {
            var cell = GetCell(position);
            cells.TryGetValue(cell, out var bucket);
            bucket.Sum += position;
            bucket.Count++;
            cells[cell] = bucket;
        }

        internal Vector2 GetSteering(Vector2 position, int identity)
        {
            var home = GetCell(position);
            var steering = Vector2.zero;
            float radiusSquared = cellSize * cellSize;
            for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                if (!cells.TryGetValue(new Vector2Int(home.x + x, home.y + y), out var bucket))
                    continue;

                if (x == 0 && y == 0)
                {
                    bucket.Sum -= position;
                    bucket.Count--;
                }

                if (bucket.Count == 0)
                    continue;

                Vector2 delta = position - bucket.Sum / bucket.Count;
                float distanceSquared = delta.sqrMagnitude;
                if (distanceSquared >= radiusSquared)
                    continue;

                float distance = Mathf.Sqrt(distanceSquared);
                Vector2 direction = distance > 0.0001f ? delta / distance : GetOverlapDirection(identity);
                steering += direction * ((1f - distance / cellSize) * Mathf.Min(bucket.Count, 4));
            }

            return Vector2.ClampMagnitude(steering * 1.4f, 1.35f);
        }

        private static Vector2 GetOverlapDirection(int identity)
        {
            uint hash = unchecked((uint)identity * 2654435761u);
            float angle = (hash >> 16) * (2f * Mathf.PI / 65536f);
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }
    }
}
