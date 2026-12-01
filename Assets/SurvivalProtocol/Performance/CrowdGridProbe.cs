using System;
using RGame.RoguelikeKit;
using UnityEngine;

namespace SurvivalProtocol.Performance
{
    internal static class CrowdGridProbe
    {
        internal static void Run(string output)
        {
            var grid = new CrowdGrid(0.65f);
            var alone = new Vector2(-0.02f, -0.02f);
            grid.Add(alone);
            bool singleIsStationary = grid.GetSteering(alone, 1) == Vector2.zero;
            bool negativeCell = grid.GetCell(alone) == new Vector2Int(-1, -1);

            var acrossBoundary = new Vector2(0.02f, -0.02f);
            grid.Add(acrossBoundary);
            bool pushesAcrossBoundary = grid.GetSteering(alone, 1).x < 0f &&
                                        grid.GetSteering(acrossBoundary, 2).x > 0f;

            grid.Clear();
            grid.Add(alone);
            grid.Add(new Vector2(0.8f, -0.02f));
            bool outsideRadius = grid.GetSteering(alone, 1) == Vector2.zero;

            grid.Clear();
            for (int i = 0; i < 10_000; i++)
                grid.Add(Vector2.zero);
            Vector2 first = grid.GetSteering(Vector2.zero, 11);
            Vector2 second = grid.GetSteering(Vector2.zero, 12);
            bool boundedOverlap = first.sqrMagnitude > 0f &&
                                  first.sqrMagnitude <= 1.351f * 1.351f &&
                                  second.sqrMagnitude <= 1.351f * 1.351f && first != second;

            grid.Clear();
            grid.Add(acrossBoundary);
            bool rebuildDropsStaleCells = grid.GetSteering(acrossBoundary, 2) == Vector2.zero;

            var result = new Result
            {
                singleIsStationary = singleIsStationary,
                negativeCell = negativeCell,
                pushesAcrossBoundary = pushesAcrossBoundary,
                outsideRadius = outsideRadius,
                boundedOverlap = boundedOverlap,
                rebuildDropsStaleCells = rebuildDropsStaleCells,
                passed = singleIsStationary && negativeCell && pushesAcrossBoundary && outsideRadius &&
                         boundedOverlap && rebuildDropsStaleCells
            };
            CombatBenchmarkOptions.Finish(output, JsonUtility.ToJson(result, true), result.passed ? 0 : 1);
        }

        [Serializable]
        private sealed class Result
        {
            public bool singleIsStationary, negativeCell, pushesAcrossBoundary, outsideRadius;
            public bool boundedOverlap, rebuildDropsStaleCells, passed;
        }
    }
}
