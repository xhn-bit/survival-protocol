using System.Collections.Generic;
using RGame.CommonStat;
using RGame.Framework;
using UnityEngine;

namespace RGame.RoguelikeKit
{
    public class SkillManager : MonoBehaviour
    {
        [SerializeField] private PoolRuntimeSO _pool;
        [SerializeField] private CommonStatRuntimeSO _playerStat;
        [SerializeField] private SkillDataSO[] _skillData;
        [SerializeField] private GlobalConfigSO _globalConfig;  // Reference to global config for money
        [SerializeField] private Sprite _moneyBagIcon;  // Money bag icon sprite
        
        [SerializeField] private AddTimerChannel _addTimerChannel;
        [SerializeField] private StringEventChannelSO _upgradeSkillChannel;
        [SerializeField] private VoidEventChannelSO _levelUpgradeChannel;
        [SerializeField] private UpgradeSkillUIChannel _upgradeSkillUIChannel;
        [SerializeField] private AddSkillChannel _addSkillIconChannel;
        [SerializeField] private UpgradeSkillUIChannel _openTreasurePanelChannel;
        [SerializeField] private VoidEventChannelSO _openTreasureChannel;
        
        private Dictionary<string, SkillDataSO> _skillDataDictionary = new Dictionary<string, SkillDataSO>();
        private Dictionary<string, SkillCast> _skillCastDictionary = new Dictionary<string, SkillCast>();
        [SerializeField]private HashSet<string> _activeSkills = new HashSet<string>();

        internal const int AttackSlotCount = 6;
        private readonly List<SkillDataSO> attackWeapons = new List<SkillDataSO>(AttackSlotCount);
        private readonly Dictionary<string, SkillDataSO> attackDefinitions = new Dictionary<string, SkillDataSO>();
        internal IReadOnlyList<SkillDataSO> AttackWeapons => attackWeapons;
        private int _activeAttributeSkill;
        
        private void Awake()
        {
            var skillCasts = GetComponentsInChildren<SkillCast>();

            foreach (var cast in skillCasts)
            {
                _skillCastDictionary[cast.Key] = cast;
            }
            
            foreach (var skillDataSo in _skillData)
            {
                if (skillDataSo.SkillType is SkillType.AttributeSkill)
                    skillDataSo.Key = skillDataSo.AttributeType.ToString();
                _skillDataDictionary.Add(skillDataSo.Key, skillDataSo.Copy());
                if (skillDataSo.SkillType == SkillType.AttackSkill)
                    attackDefinitions.Add(skillDataSo.Key, skillDataSo);
            }
            
            _upgradeSkillChannel.RegisterListener(UpgradeSkill);
            _levelUpgradeChannel.RegisterListener(OnCharacterUpgrade);
            _openTreasureChannel.RegisterListener(OpenTreasurePanel);
        }

        public void UpgradeSkill(string key)
        {
            if (key == "MoneyBag")
            {
                _globalConfig.CurrentGetGold += 50;
                return;
            }

            if (!_skillDataDictionary.TryGetValue(key, out var skill))
                return;

            if (skill.SkillType == SkillType.AttackSkill)
            {
                if (skill.Level == 0)
                {
                    TryEquipAttack(skill);
                }
                else if (!skill.CheckLevelToMax())
                {
                    UpgradeAttack(skill);
                }
                else if (skill.CurrentState == SkillCurrentState.WaitMix)
                {
                    _skillCastDictionary[key].MixSkill(skill);
                    UpdateCooldown(skill);
                }
                return;
            }

            if (skill.CheckLevelToMax())
                return;

            bool isNew = skill.Level == 0;
            if (isNew && _activeAttributeSkill >= 6)
                return;

            if (isNew)
            {
                _activeSkills.Add(key);
                _activeAttributeSkill++;
            }
            UpgradeAttributeSkillAttribute(key);
            skill.Level++;
            if (skill.AttributeType == AttributeType.Cooldown)
            {
                float factor = _playerStat.GetValue("Cooldown") * 0.01f;
                foreach (var weapon in attackWeapons)
                    weapon.CurrentCD.Value *= factor;
            }
            RefreshEvolutionEligibility();
            if (isNew)
                _addSkillIconChannel.RaiseEvent(skill);
        }

        internal bool HasAttackDefinition(string key) =>
            !string.IsNullOrEmpty(key) && attackDefinitions.TryGetValue(key, out var definition) &&
            definition.SkillPrefab && definition.SkillPrefab.GetComponent<SkillBase>() && _skillCastDictionary.ContainsKey(key);

        internal bool TryBuyAttack(string key)
        {
            if (attackWeapons.Count >= AttackSlotCount || !HasAttackDefinition(key))
                return false;

            var current = _skillDataDictionary[key];
            if (current.Level == 0)
                return TryEquipAttack(current);

            var copy = attackDefinitions[key].Copy();
            if (TryEquipAttack(copy))
                return true;

            Destroy(copy);
            return false;
        }

        private bool TryEquipAttack(SkillDataSO skill)
        {
            if (attackWeapons.Count >= AttackSlotCount || !HasAttackDefinition(skill.Key) ||
                !_pool.Register(new PoolDefinition(skill.Key, new SolePool(skill.SkillPrefab, 1))))
                return false;

            skill.Level = 1;
            skill.CurrentCD = ScriptableObject.CreateInstance<FloatWrapper>();
            var cast = _skillCastDictionary[skill.Key];
            UpdateCooldown(skill);
            _activeSkills.Add(skill.Key);
            attackWeapons.Add(skill);
            _addTimerChannel.RaiseEvent(skill.CurrentCD, () => cast.Cast(skill));
            RefreshEvolutionEligibility();
            _addSkillIconChannel.PublishAttackLoadout(attackWeapons);
            return true;
        }

        internal bool TrySellAttack(SkillDataSO weapon)
        {
            if (!weapon || !attackWeapons.Contains(weapon))
                return false;

            RemoveAttack(weapon);
            _addSkillIconChannel.PublishAttackLoadout(attackWeapons);
            return true;
        }

        internal bool CanCombineAttacks(SkillDataSO first, SkillDataSO second) =>
            first && second && first != second && first.Key == second.Key &&
            first.Level == second.Level && !first.CheckLevelToMax() &&
            attackWeapons.Contains(first) && attackWeapons.Contains(second);

        internal bool TryCombineAttacks(SkillDataSO first, SkillDataSO second)
        {
            if (!CanCombineAttacks(first, second))
                return false;

            UpgradeAttack(first);
            RemoveAttack(second);
            if (first.Level > _skillDataDictionary[first.Key].Level)
                _skillDataDictionary[first.Key] = first;
            _addSkillIconChannel.PublishAttackLoadout(attackWeapons);
            return true;
        }

        private void RemoveAttack(SkillDataSO weapon)
        {
            attackWeapons.Remove(weapon);
            CancelAttackTimer(weapon);
            if (_skillDataDictionary[weapon.Key] == weapon)
            {
                SkillDataSO best = null;
                foreach (var remaining in attackWeapons)
                {
                    if (remaining.Key == weapon.Key && (!best || remaining.Level > best.Level))
                        best = remaining;
                }

                if (best)
                {
                    _skillDataDictionary[weapon.Key] = best;
                }
                else
                {
                    _activeSkills.Remove(weapon.Key);
                    _skillDataDictionary[weapon.Key] = attackDefinitions[weapon.Key].Copy();
                    _pool.RecycleAll(weapon.Key);
                }
            }
            Destroy(weapon);
        }

        private void CancelAttackTimer(SkillDataSO weapon)
        {
            _addTimerChannel.Cancel(weapon.CurrentCD);
            Destroy(weapon.CurrentCD);
            weapon.CurrentCD = null;
        }

        private void UpdateCooldown(SkillDataSO skill) =>
            skill.CurrentCD.Value = skill.CD * _playerStat.GetValue("Cooldown") * 0.01f;

        private void RefreshEvolutionEligibility()
        {
            foreach (var weapon in attackWeapons)
            {
                if (weapon.CurrentState == SkillCurrentState.Normal &&
                    weapon.CheckLevelToMax() && _activeSkills.Contains(weapon.MixAttributeSkillKey))
                    weapon.CurrentState = SkillCurrentState.WaitMix;
            }
        }

        private void UpgradeAttack(SkillDataSO skillData)
        {
            var attributeMod = skillData.UpgradeAttribute[skillData.Level - 1];
            switch (attributeMod.skillAttributeType)
            {
                case UpgradeSkillAttributeType.DamageAdd:
                    skillData.Damage += attributeMod.IntValue;
                    break;
                case UpgradeSkillAttributeType.CDLessPercent:
                    skillData.CD -= skillData.CD * attributeMod.IntValue * 0.01f;
                    break;
                case UpgradeSkillAttributeType.ProjectilesCountAdd:
                    skillData.Amount += attributeMod.IntValue;
                    break;
                case UpgradeSkillAttributeType.VelocityAddPercent:
                    skillData.Velocity += skillData.Velocity * attributeMod.IntValue * 0.01f;
                    break;
                case UpgradeSkillAttributeType.AreaAddPercent:
                    skillData.Area += attributeMod.IntValue;
                    break;
            }
            skillData.Level++;
            UpdateCooldown(skillData);
            RefreshEvolutionEligibility();
        }

        private void UpgradeAttributeSkillAttribute(string key)
        {
            var skillData = _skillDataDictionary[key];

            if (skillData.SkillType is SkillType.AttributeSkill)
            {
                var attributeMod = skillData.UpgradeAttributeModValue[skillData.Level];

                if (skillData.AttributeType is AttributeType.HPMax)
                {
                    _playerStat.ModifyValue("HP",attributeMod,true);
                }
                else
                {
                    _playerStat.ModifyValue(skillData.AttributeType.ToString(), attributeMod);
                }
            }
        }
        
        private void OnCharacterUpgrade()
        {
            List<SkillDataSO> skillDataList = new List<SkillDataSO>(3);
            List<SkillDataSO> availableSkills = new List<SkillDataSO>();
            
            // Collect available skills
            foreach (var skill in _skillDataDictionary.Values)
            {
                if (skill.CheckLevelToMax()) continue;
                if(skill.SkillType is SkillType.AttributeSkill && _activeAttributeSkill == 6 && !_activeSkills.Contains(skill.Key)) continue;
                if(skill.SkillType is SkillType.AttackSkill && attackWeapons.Count >= AttackSlotCount && !_activeSkills.Contains(skill.Key)) continue;
                
                availableSkills.Add(skill);
            }
            
            // Add random skills up to available skills count
            int count = Mathf.Min(3, availableSkills.Count);
            while (skillDataList.Count < count)
            {
                SkillDataSO randomSkill = availableSkills[UnityEngine.Random.Range(0, availableSkills.Count)];

                if (!skillDataList.Contains(randomSkill))
                {
                    skillDataList.Add(randomSkill);
                }
            }

            // Fill remaining slots with money bags if needed
            while (skillDataList.Count < 3)
            {
                SkillDataSO moneyBag = SkillDataSO.CreateMoneyBag(_moneyBagIcon);
                skillDataList.Add(moneyBag);
            }

            _upgradeSkillUIChannel.RaiseEvent(skillDataList);
        }

        private void OpenTreasurePanel()
        {
            int random = Random.Range(0, 6);

            int count = 0;

            if (random > 3)
            {
                count = 1;
            }
            else if (random > 0)
            {
                count = 3;
            }
            else
            {
                count = 5;
            }

            List<SkillDataSO> skillDataList = new List<SkillDataSO>(count);
            
            foreach (var skill in _skillDataDictionary.Values)
            {
                if (skill.CurrentState is SkillCurrentState.WaitMix)
                {
                    count--;
                    skillDataList.Add(skill);

                    if (count == 0) break;
                }
            }

            // 如果所有位置都被 WaitMix 技能占满，直接返回
            if (count == 0)
            {
                _openTreasurePanelChannel.RaiseEvent(skillDataList);
                return;
            }

            List<SkillDataSO> availableSkills = new List<SkillDataSO>();
            Dictionary<string, int> maxUpgradePossible = new Dictionary<string, int>();
            
            foreach (var skill in _skillDataDictionary.Values)
            {
                if (skill.CheckLevelToMax())
                {
                    continue;
                }
                
                if (skill.SkillType is SkillType.AttributeSkill && _activeAttributeSkill == 6 && !_activeSkills.Contains(skill.Key)) continue;
                if (skill.SkillType is SkillType.AttackSkill && attackWeapons.Count >= AttackSlotCount && !_activeSkills.Contains(skill.Key)) continue;

                if (_activeSkills.Contains(skill.Key))
                {
                    availableSkills.Add(skill);

                    // Calculate how many times this skill can still be upgraded
                    int maxLevel = 0;
                    if (skill.SkillType == SkillType.AttackSkill)
                    {
                        maxLevel = skill.UpgradeAttribute.Count + 1;
                    }
                    else if (skill.SkillType == SkillType.AttributeSkill)
                    {
                        maxLevel = skill.UpgradeAttributeModValue.Count;
                    }

                    int remainingUpgrades = maxLevel - skill.Level;
                    maxUpgradePossible[skill.Key] = remainingUpgrades;
                }
            }

            // Track how many times each skill has been selected
            Dictionary<string, int> skillSelectionCount = new Dictionary<string, int>();

            // 如果没有可用技能，用钱袋填充剩余位置
            if (availableSkills.Count == 0)
            {
                while (count > 0)
                {
                    count--;
                    SkillDataSO moneyBag = SkillDataSO.CreateMoneyBag(_moneyBagIcon);
                    skillDataList.Add(moneyBag);
                }
            }
            else
            {
                // Fill treasure panel with skills first, then money bags if needed
                while (count > 0 && availableSkills.Count > 0)
                {
                    count--;

                    // Select random skill from available list
                    SkillDataSO randomSkill = availableSkills[UnityEngine.Random.Range(0, availableSkills.Count)];
                    skillDataList.Add(randomSkill);

                    // Track how many times this skill has been selected
                    if (!skillSelectionCount.ContainsKey(randomSkill.Key))
                        skillSelectionCount[randomSkill.Key] = 0;
                    skillSelectionCount[randomSkill.Key]++;

                    // Check if this skill has reached its maximum possible upgrades
                    if (skillSelectionCount[randomSkill.Key] >= maxUpgradePossible[randomSkill.Key])
                    {
                        availableSkills.Remove(randomSkill);
                    }
                }

                // Fill remaining slots with money bags if no more skills available
                while (count > 0)
                {
                    count--;
                    SkillDataSO moneyBag = SkillDataSO.CreateMoneyBag(_moneyBagIcon);
                    skillDataList.Add(moneyBag);
                }
            }

            _openTreasurePanelChannel.RaiseEvent(skillDataList);
        }

        private void OnDestroy()
        {
            _upgradeSkillChannel.UnregisterListener(UpgradeSkill);
            _levelUpgradeChannel.UnregisterListener(OnCharacterUpgrade);
            _openTreasureChannel.UnregisterListener(OpenTreasurePanel);

            var runtimeData = new HashSet<SkillDataSO>(_skillDataDictionary.Values);
            foreach (var weapon in attackWeapons)
            {
                CancelAttackTimer(weapon);
                runtimeData.Add(weapon);
            }
            foreach (var skill in runtimeData)
                Destroy(skill);
        }
    }
}
