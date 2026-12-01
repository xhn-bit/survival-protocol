using System;
using System.Collections.Generic;
using UnityEngine;

namespace RGame.RoguelikeKit
{
    internal sealed class CombatPhysicsScope : IDisposable
    {
        private readonly float previousFixedStep = Time.fixedDeltaTime;
        private readonly PhysicsJobOptions2D previousJobOptions = Physics2D.jobOptions;
        private readonly List<(int First, int Second, bool WasIgnored)> changes = new(10);
        private readonly int enableJobsAt;
        private readonly int disableJobsBelow;
        private bool usingScopedJobs;
        private bool disposed;

        internal int SensorLayer { get; } = -1;
        internal int CrowdBodyLayer { get; } = -1;

        internal CombatPhysicsScope(int fixedHz, bool filterEnemySensors, bool ignoreEnemyBodies = false,
            bool useCrowdBodyLayer = false, int enableJobsAt = 0)
        {
            this.enableJobsAt = enableJobsAt;
            disableJobsBelow = enableJobsAt - enableJobsAt / 5;
            int meleeLayer = RequireLayer("Enemy");
            int rangedLayer = RequireLayer("RangeEnemy");
            if (filterEnemySensors)
                SensorLayer = RequireLayer("EnemySensors");
            if (useCrowdBodyLayer)
                CrowdBodyLayer = RequireLayer("CrowdEnemy");

            if (fixedHz > 0)
                Time.fixedDeltaTime = 1f / fixedHz;

            if (SensorLayer >= 0)
            {
                Ignore(SensorLayer, SensorLayer);
                Ignore(SensorLayer, meleeLayer);
                Ignore(SensorLayer, rangedLayer);
            }

            if (ignoreEnemyBodies)
            {
                Ignore(meleeLayer, meleeLayer);
                Ignore(rangedLayer, rangedLayer);
            }

            if (CrowdBodyLayer >= 0)
            {
                for (int other = 0; other < 32; other++)
                {
                    bool ignore = other == CrowdBodyLayer || Physics2D.GetIgnoreLayerCollision(meleeLayer, other);
                    SetIgnored(CrowdBodyLayer, other, ignore);
                }
            }
        }

        private static int RequireLayer(string name)
        {
            int layer = LayerMask.NameToLayer(name);
            if (layer < 0)
                throw new InvalidOperationException($"Combat physics requires the '{name}' layer.");
            return layer;
        }

        private void Ignore(int first, int second) => SetIgnored(first, second, true);

        private void SetIgnored(int first, int second, bool ignore)
        {
            bool wasIgnored = Physics2D.GetIgnoreLayerCollision(first, second);
            if (wasIgnored == ignore)
                return;

            changes.Add((first, second, wasIgnored));
            Physics2D.IgnoreLayerCollision(first, second, ignore);
        }

        internal void UpdateEnemyCount(int activeEnemies)
        {
            if (disposed || enableJobsAt <= 0 || previousJobOptions.useMultithreading)
                return;

            // Keep a lower exit threshold so deaths and spawns near the entry threshold don't thrash.
            bool enable = activeEnemies >= (usingScopedJobs ? disableJobsBelow : enableJobsAt);
            if (enable == usingScopedJobs)
                return;

            var options = previousJobOptions;
            if (enable)
            {
                options.useMultithreading = true;
                options.useConsistencySorting = true;
            }
            Physics2D.jobOptions = options;
            usingScopedJobs = enable;
        }

        public void Dispose()
        {
            if (disposed)
                return;

            disposed = true;
            if (usingScopedJobs)
                Physics2D.jobOptions = previousJobOptions;
            foreach (var pair in changes)
                Physics2D.IgnoreLayerCollision(pair.First, pair.Second, pair.WasIgnored);

            Time.fixedDeltaTime = previousFixedStep;
        }
    }
}
