using System.Collections.Generic;
using RGame.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace RGame.RoguelikeKit
{
    public class SkillIconPanel : MonoBehaviour
    {
        [SerializeField] private AddSkillChannel _addIconEventChannel;
        [SerializeField] private GameObject[] _skillIcons;

        private int _attributeSkillIndex;
        private const int ATTRIBUTE_INDEX_START = 6;

        private void Awake()
        {
            _attributeSkillIndex = ATTRIBUTE_INDEX_START;
        }

        private void OnEnable()
        {
            _addIconEventChannel.RegisterListener(AddIcon);
            _addIconEventChannel.AttackLoadoutChanged += ShowAttackLoadout;
        }

        private void OnDisable()
        {
            _addIconEventChannel.UnregisterListener(AddIcon);
            _addIconEventChannel.AttackLoadoutChanged -= ShowAttackLoadout;
        }

        private void AddIcon(SkillDataSO skillData)
        {
            if (skillData.SkillType == SkillType.AttributeSkill)
                SetSkillIcon(ref _attributeSkillIndex, skillData);
        }

        private void ShowAttackLoadout(IReadOnlyList<SkillDataSO> weapons)
        {
            for (int slot = 0; slot < ATTRIBUTE_INDEX_START && slot < _skillIcons.Length; slot++)
            {
                var image = _skillIcons[slot].GetComponent<Image>();
                if (!image)
                    continue;

                image.sprite = slot < weapons.Count ? weapons[slot].SkillIcon : null;
                image.color = image.sprite ? Color.white : Color.clear;
            }
        }

        private void SetSkillIcon(ref int index, SkillDataSO skillData)
        {
            if (index >= _skillIcons.Length)
            {
                Debug.LogWarning("SkillIconPanel: Not enough skill icon slots!");
                return;
            }

            Image image = _skillIcons[index].GetComponent<Image>();
            if (image != null)
            {
                image.sprite = skillData.SkillIcon;
                image.color = Color.white;
                index++;
            }
            else
            {
                Debug.LogError($"SkillIconPanel: Missing Image component on skill icon at index {index}");
            }
        }
    }
}
