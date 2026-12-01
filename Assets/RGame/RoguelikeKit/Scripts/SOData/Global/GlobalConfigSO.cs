#region

using RGame.Framework;

#endregion

namespace RGame.RoguelikeKit
{
    public class GlobalConfigSO : DescriptionBaseSO
    {
        public float MoveSpeedBalanceFactor = 0.05f;
        public Player GlobalPlayer { get; set; }
        public int CurrentGetGold;
        public int CurrentGetKill;
        internal EndlessResult? EndlessSummary { get; set; }

        public void OnGameStart()
        {
            CurrentGetGold = 0;
            CurrentGetKill = 0;
            EndlessSummary = null;
        }
    }
}
