using System;
using TMPro;
using UnityEngine;

namespace RGame.RoguelikeKit
{
    public class CoinCountInGame : MonoBehaviour
    {
        [SerializeField]
        private GlobalConfigSO _globalConfig;
        [SerializeField]
        private TextMeshProUGUI _coinCountText;

        private int displayedGold = int.MinValue;

        private void LateUpdate()
        {
            int gold = _globalConfig.CurrentGetGold;
            if (gold == displayedGold)
                return;

            displayedGold = gold;
            _coinCountText.text = gold.ToString();
        }
    }
}
