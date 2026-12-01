using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RGame.RoguelikeKit
{
    public class UpgradeSkillItem : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _description;
        [SerializeField] private TextMeshProUGUI _level;
        private SkillDataSO _skillData;
        
        public UnityAction<SkillDataSO> UpgradeSkillAction;
        
        public void SetUI(SkillDataSO skillData)
        {
            _icon.sprite = skillData.SkillIcon;
            _name.text = UiLabels.Skill(skillData.Key);
            
            _level.text = $"等级 {skillData.Level}";
            _skillData = skillData;
            
            switch (skillData.SkillType)
            {
                case SkillType.AttackSkill:
                    AttackSkillUI(skillData);
                    break;
                case SkillType.AttributeSkill:
                    _description.text = $"{UiLabels.Attribute(skillData.AttributeType.ToString())}提高 {skillData.UpgradeAttributeModValue[skillData.Level]}";
                    break;
                case SkillType.MoneyBag:
                    MoneyBagUI(skillData);
                    break;
            }
        }

        private void AttackSkillUI(SkillDataSO skillData)
        {
            if (skillData.Level == 0)
            {
                _description.text = "获得该武器";
                return;
            }
            
            switch (skillData.UpgradeAttribute[skillData.Level - 1].skillAttributeType)
            {
                case UpgradeSkillAttributeType.DamageAdd:
                    _description.text = $"伤害提高 {skillData.UpgradeAttribute[skillData.Level - 1].IntValue}%";
                    break;

                case UpgradeSkillAttributeType.CDLessPercent:
                    _description.text = $"冷却缩短 {skillData.UpgradeAttribute[skillData.Level - 1].IntValue}%";
                    break;

                case UpgradeSkillAttributeType.ProjectilesCountAdd:
                    _description.text = $"投射物增加 {skillData.UpgradeAttribute[skillData.Level - 1].IntValue} 个";
                    break;

                case UpgradeSkillAttributeType.VelocityAddPercent:
                    _description.text = $"弹速提高 {skillData.UpgradeAttribute[skillData.Level - 1].IntValue}%";
                    break;

                case UpgradeSkillAttributeType.AreaAddPercent:
                    _description.text = $"攻击范围扩大 {skillData.UpgradeAttribute[skillData.Level - 1].IntValue}%";
                    break;
            }
        }

        private void MoneyBagUI(SkillDataSO skillData)
        {
            _name.text = "金币袋";
            _level.text = ""; 
            _description.text = $"获得 {skillData.MoneyAmount} 金币";
        }

        public void UpgradeSkill()
        {
            UpgradeSkillAction?.Invoke(_skillData);
        }
    }
}