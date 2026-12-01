using System;
using System.Collections.Generic;
using UnityEngine;

namespace RGame.RoguelikeKit
{
    [Serializable]
    public sealed class WaveWeaponOffer
    {
        public SkillDataSO Weapon;
        public string DisplayName;
        [Min(1)] public int Price = 8;
    }

    [Serializable]
    public sealed class WaveShopSettings
    {
        public WaveWeaponOffer[] Catalog;
        [Min(1)] public int RefreshPrice = 4;
        [Min(0)] public int RefreshIncrease = 2;
        [Min(1)] public int FallbackWeaponPrice = 8;
        public bool UseFixedSeed;
        public int Seed = 2718;
    }

    internal sealed class WaveShop
    {
        internal const int OfferCount = 3;
        private readonly WaveShopSettings settings;
        private readonly SkillManager skills;
        private readonly GlobalConfigSO balance;
        private readonly System.Random random;
        private readonly List<WaveWeaponOffer> catalog = new List<WaveWeaponOffer>();
        private readonly List<WaveWeaponOffer> available = new List<WaveWeaponOffer>();
        private readonly WaveWeaponOffer[] stock = new WaveWeaponOffer[OfferCount];

        internal WaveShop(WaveShopSettings settings, SkillManager skills, GlobalConfigSO balance, int seed)
        {
            this.settings = settings;
            this.skills = skills;
            this.balance = balance;
            random = new System.Random(seed);

            var keys = new HashSet<string>();
            foreach (var offer in settings.Catalog)
            {
                if (offer != null && offer.Weapon && offer.Price > 0 &&
                    skills.HasAttackDefinition(offer.Weapon.Key) && keys.Add(offer.Weapon.Key))
                    catalog.Add(offer);
            }
        }

        internal bool HasCatalog => catalog.Count > 0;
        internal int Gold => balance.CurrentGetGold;
        internal int RefreshCost { get; private set; }
        internal IReadOnlyList<SkillDataSO> Weapons => skills.AttackWeapons;
        internal WaveWeaponOffer OfferAt(int slot) => stock[slot];

        internal void Open()
        {
            RefreshCost = Math.Max(1, settings.RefreshPrice);
            FillStock();
        }

        internal bool CanBuy(int slot) =>
            (uint)slot < stock.Length && stock[slot] != null &&
            Weapons.Count < SkillManager.AttackSlotCount && Gold >= stock[slot].Price;

        internal bool TryBuy(int slot)
        {
            if (!CanBuy(slot))
                return false;

            var offer = stock[slot];
            if (!skills.TryBuyAttack(offer.Weapon.Key))
                return false;

            balance.CurrentGetGold -= offer.Price;
            stock[slot] = null;
            return true;
        }

        internal bool CanRefresh => HasCatalog && Gold >= RefreshCost;

        internal bool TryRefresh()
        {
            if (!CanRefresh)
                return false;

            balance.CurrentGetGold -= RefreshCost;
            RefreshCost = (int)Math.Min(int.MaxValue, (long)RefreshCost + Math.Max(0, settings.RefreshIncrease));
            FillStock();
            return true;
        }

        internal string WeaponName(SkillDataSO weapon) =>
            OfferName(FindCatalogOffer(weapon.Key), weapon.Key);

        internal string OfferName(WaveWeaponOffer offer) => OfferName(offer, offer.Weapon.Key);

        private static string OfferName(WaveWeaponOffer offer, string fallback) =>
            offer != null && !string.IsNullOrWhiteSpace(offer.DisplayName) ? offer.DisplayName : UiLabels.Skill(fallback);

        internal int SellValue(SkillDataSO weapon)
        {
            if (!weapon)
                return 0;

            int price = FindCatalogOffer(weapon.Key)?.Price ?? Math.Max(1, settings.FallbackWeaponPrice);
            return (int)Math.Max(1, Math.Min(int.MaxValue, (long)price * weapon.Level / 2));
        }

        internal bool CanSell(SkillDataSO weapon)
        {
            if (!weapon || Gold > int.MaxValue - SellValue(weapon))
                return false;

            foreach (var owned in Weapons)
                if (owned == weapon)
                    return true;
            return false;
        }

        internal bool TrySell(SkillDataSO weapon)
        {
            if (!CanSell(weapon))
                return false;

            int refund = SellValue(weapon);
            if (!skills.TrySellAttack(weapon))
                return false;

            balance.CurrentGetGold += refund;
            return true;
        }

        internal SkillDataSO FindMatchingWeapon(SkillDataSO weapon)
        {
            foreach (var other in Weapons)
                if (skills.CanCombineAttacks(weapon, other))
                    return other;
            return null;
        }

        internal bool TryCombine(SkillDataSO weapon, SkillDataSO material) =>
            skills.TryCombineAttacks(weapon, material);

        private WaveWeaponOffer FindCatalogOffer(string key)
        {
            foreach (var offer in catalog)
                if (offer.Weapon.Key == key)
                    return offer;
            return null;
        }

        private void FillStock()
        {
            available.Clear();
            available.AddRange(catalog);
            for (int slot = 0; slot < stock.Length; slot++)
            {
                if (available.Count == 0)
                {
                    stock[slot] = null;
                    continue;
                }

                int pick = random.Next(available.Count);
                stock[slot] = available[pick];
                available.RemoveAt(pick);
            }
        }
    }
}
