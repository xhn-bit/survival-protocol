using System;
using System.Collections;
using RGame.Framework;
using TMPro;
using UnityEngine;

namespace RGame.RoguelikeKit
{
    public class GameEndPanel : MonoBehaviour
    {
        [SerializeField] private VoidEventChannelSO _openGameOverPanel;
        [SerializeField] private GameSceneSO _mainMenuScene;
        [SerializeField] private LoadEventChannelSO _sceneLoader;
        [SerializeField] private VoidEventChannelSO _clearAllBuffs;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private GlobalConfigSO _globalConfig;
        [SerializeField] private VoidEventChannelSO _saveGame;
        [SerializeField] private AttributeSO _attributeSO;
        [SerializeField] private PoolRuntimeSO poolRuntime;
        [SerializeField] private TMP_Text resultTitle;
        [SerializeField] private TMP_Text endlessDetails;
        
        private void OnEnable()
        {
            _openGameOverPanel.RegisterListener(Show);
        }

        private void OnDisable()
        {
            _openGameOverPanel.UnregisterListener(Show);
        }

        private void Show()
        {
            if (endlessDetails)
            {
                var summary = _globalConfig.EndlessSummary;
                endlessDetails.gameObject.SetActive(summary.HasValue);
                resultTitle.text = summary.HasValue ? "无尽结算" : "行动失败";
                if (summary is { } result)
                    endlessDetails.text = $"存活时间  {EndlessResult.FormatTime(result.Seconds)}\n" +
                                          $"完成波数  {result.Waves}\n击败首领  {result.Bosses}";
            }
            Time.timeScale = 0;
            poolRuntime.RecycleAll();
            _clearAllBuffs.RaiseEvent();
            _canvasGroup.alpha = 1f;
            _canvasGroup.blocksRaycasts = true;

            StartCoroutine(DelayInteractable());
        }
        
        public void Exit()
        {
            Time.timeScale = 1;
            _attributeSO.SetAttribute("GoldCount",
                (int)Math.Min(int.MaxValue, (long)_attributeSO.GoldCount + _globalConfig.CurrentGetGold));
            _saveGame.RaiseEvent();
            _sceneLoader.RaiseEvent(_mainMenuScene);
        }

        private IEnumerator DelayInteractable()
        {
            yield return new WaitForSeconds(0.5f);
            _canvasGroup.interactable = true; 
        }
    }
}
