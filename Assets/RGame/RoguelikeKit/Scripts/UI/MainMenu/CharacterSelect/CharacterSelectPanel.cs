#region

using System;
using System.Collections.Generic;
using RGame.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

#endregion

namespace RGame.RoguelikeKit
{
    public class CharacterSelectPanel : MonoBehaviour
    {
        [SerializeField] private GameObject mSelectList;
        [SerializeField] private CharacterItem mCharacterPrefab;
        [SerializeField] private List<CharacterSelectConfigSO> mCharacterSos;
        [SerializeField] private CharacterSaveSO mCharacterSave;
        [SerializeField] private AttributeSO mAttributeSo;
        [SerializeField] private VoidEventChannelSO _saveGameChannel;
        [SerializeField] private TMP_Text characterDetails;
        [SerializeField] private Color idleColor = new Color32(22, 44, 51, 255);
        [SerializeField] private Color selectedColor = new Color32(30, 113, 115, 255);
        private List<CharacterItem> _characterItems = new List<CharacterItem>();
        public UnityAction Closed;
        public UnityAction Confirm;

        private void Start()
        {
            CreateCharacterItem();
        }

        private void CreateCharacterItem()
        {
            for (int i = 0; i < mCharacterSos.Count; i++)
            {
                bool isUnlocked = true;

                if (i == 1 || i == 2)
                {
                    isUnlocked = i == 1 ? mCharacterSave.CharacterTwo : mCharacterSave.CharacterThree;
                }
                var characterItem = Instantiate(mCharacterPrefab, mSelectList.transform);
                characterItem.Initialization(mCharacterSos[i], isUnlocked);
                characterItem.OnPointerEnterAction += PointerEnterAction;
                characterItem.OnPointerExitAction += PointerExitAction;
                characterItem.OnSelectAction += SelectCharacter;
                _characterItems.Add(characterItem);
                characterItem.CharacterID = i;
            }
            if (_characterItems.Count > 0)
                SelectCharacter(_characterItems[0]);
        }

        public void ClosedButton()
        {
            Closed.Invoke();
        }

        public void ConfirmButton()
        {
            Confirm.Invoke();
        }

        private void PointerEnterAction(CharacterItem item, bool isUnlocked)
        {
            item.BackgroundImage.color = selectedColor;
        }

        private void PointerExitAction(CharacterItem item, bool isUnlocked)
        {
            if (item.IsSelected) return;
            item.BackgroundImage.color = idleColor;
        }

        private void SelectCharacter(CharacterItem item)
        {
            if (!item.IsUnlocked)
            {
                if (item.SellPrice > mAttributeSo.GoldCount) return;

                mAttributeSo.SetAttribute("GoldCount", mAttributeSo.GoldCount - item.SellPrice);
                item.IsUnlocked = true;
                item.SellGameObject.SetActive(false);
                mCharacterSave.SaveCharacter(item.CharacterID == 1 || mCharacterSave.CharacterTwo,
                    item.CharacterID == 2 || mCharacterSave.CharacterThree);
                _saveGameChannel.RaiseEvent();
            }

            foreach (var character in _characterItems)
            {
                character.IsSelected = character == item;
                character.BackgroundImage.color = character.IsSelected ? selectedColor : idleColor;
            }
            item.Select();
            if (characterDetails) characterDetails.text = item.Config.Description;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _characterItems.Count; i++)
            {
                _characterItems[i].OnPointerEnterAction -= PointerEnterAction;
                _characterItems[i].OnPointerExitAction -= PointerExitAction;
                _characterItems[i].OnSelectAction -= SelectCharacter;
            }
        }
    }
}
