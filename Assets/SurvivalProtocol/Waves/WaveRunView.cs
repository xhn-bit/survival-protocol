using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RGame.RoguelikeKit
{
    internal sealed class WaveRunView : MonoBehaviour
    {
        private static readonly Color PanelColor = new Color32(12, 27, 29, 242);
        private static readonly Color ButtonColor = new Color32(35, 98, 91, 255);
        private static readonly Color SelectedColor = new Color32(64, 139, 125, 255);
        private static readonly Color TextColor = new Color32(234, 248, 242, 255);

        private Font font;
        private Text timer;
        private Text title;
        private Text coins;
        private Text repairLabel;
        private Button repairButton;
        private Button nextButton;
        private Button refreshButton;
        private Button sellButton;
        private Button combineButton;
        private Button[] stockButtons;
        private Button[] loadoutButtons;
        private Text[] stockLabels;
        private Text[] loadoutLabels;
        private Image[] stockIcons;
        private Image[] loadoutIcons;
        private Text refreshLabel;
        private Text sellLabel;
        private Text loadoutTitle;
        private GameObject shopControls;
        private GameObject intermission;
        private GameObject hud;
        private int shownWave;
        private int shownSeconds = -1;
        private int shownElapsed = -1;
        private bool shownPreparing;
        private bool shownObjective;
        private GameObject objectivePanel;
        private Text objectiveTitle;
        private Text objectiveWarning;
        private Image objectiveHealth;
        private LockdownEnemy shownTarget;
        private int shownPhase = -1;

        internal void Initialize(UnityAction next, UnityAction repair, UnityAction abandon,
            Action<int> buy, UnityAction refresh, Action<int> selectWeapon, UnityAction sell, UnityAction combine)
        {
            font = Resources.Load<Font>("SurvivalChinese/SurvivalUi");
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            gameObject.AddComponent<GraphicRaycaster>();

            hud = Block("Wave timer", transform, new Vector2(320, 54), new Vector2(-176, -40),
                Vector2.one, PanelColor);
            timer = Label(hud.transform, string.Empty, new Vector2(310, 48), Vector2.zero, 24);
            MakeButton(transform, "结束本局", new Vector2(132, 40), new Vector2(-82, -98), Vector2.one, abandon);

            var panel = Block("Intermission", transform, new Vector2(440, 252), Vector2.zero,
                new Vector2(0.5f, 0.5f), PanelColor);
            intermission = panel;
            title = Label(panel.transform, string.Empty, new Vector2(404, 44), new Vector2(0, 86), 28);
            coins = Label(panel.transform, string.Empty, new Vector2(402, 34), new Vector2(0, 41), 21);
            repairButton = MakeButton(panel.transform, string.Empty, new Vector2(330, 46),
                new Vector2(0, -14), new Vector2(0.5f, 0.5f), repair);
            repairLabel = repairButton.GetComponentInChildren<Text>();
            nextButton = MakeButton(panel.transform, "下一波", new Vector2(330, 46), new Vector2(0, -76),
                new Vector2(0.5f, 0.5f), next);
            CreateShopControls(panel.transform, buy, refresh, selectWeapon, sell, combine);
        }

        private void CreateShopControls(Transform panel, Action<int> buy, UnityAction refresh,
            Action<int> selectWeapon, UnityAction sell, UnityAction combine)
        {
            Vector2 center = new Vector2(0.5f, 0.5f);
            shopControls = Rectangle("Weapon shop", panel, new Vector2(840, 385), Vector2.zero, center).gameObject;
            var root = shopControls.transform;
            Label(root, "在售武器", new Vector2(375, 36), new Vector2(-216, 154), 22);
            loadoutTitle = Label(root, string.Empty, new Vector2(375, 36), new Vector2(216, 154), 22);

            stockButtons = new Button[WaveShop.OfferCount];
            stockLabels = new Text[stockButtons.Length];
            stockIcons = new Image[stockButtons.Length];
            for (int i = 0; i < stockButtons.Length; i++)
            {
                int slot = i;
                stockButtons[i] = MakeButton(root, string.Empty, new Vector2(375, 53),
                    new Vector2(-216, 104 - i * 64), center, () => buy(slot));
                stockLabels[i] = stockButtons[i].GetComponentInChildren<Text>();
                stockIcons[i] = WeaponIcon(stockButtons[i], stockLabels[i], 375, 53, 38);
            }

            refreshButton = MakeButton(root, string.Empty, new Vector2(375, 45), new Vector2(-216, -90), center, refresh);
            refreshLabel = refreshButton.GetComponentInChildren<Text>();

            loadoutButtons = new Button[SkillManager.AttackSlotCount];
            loadoutLabels = new Text[loadoutButtons.Length];
            loadoutIcons = new Image[loadoutButtons.Length];
            for (int i = 0; i < loadoutButtons.Length; i++)
            {
                int slot = i;
                loadoutButtons[i] = MakeButton(root, string.Empty, new Vector2(375, 32),
                    new Vector2(216, 109 - i * 38), center, () => selectWeapon(slot));
                loadoutLabels[i] = loadoutButtons[i].GetComponentInChildren<Text>();
                loadoutIcons[i] = WeaponIcon(loadoutButtons[i], loadoutLabels[i], 375, 32, 24);
            }

            sellButton = MakeButton(root, string.Empty, new Vector2(180, 43), new Vector2(117, -136), center, sell);
            sellLabel = sellButton.GetComponentInChildren<Text>();
            combineButton = MakeButton(root, "合成", new Vector2(180, 43), new Vector2(315, -136), center, combine);
            Label(root, "合成需要两件同名同阶武器", new Vector2(390, 30),
                new Vector2(216, -179), 15);
        }

        internal void ShowCombatHud()
        {
            intermission.SetActive(false);
            hud.SetActive(true);
        }

        internal void SetTimer(int wave, int total, int seconds, bool preparing, bool objective)
        {
            if (wave == shownWave && seconds == shownSeconds && preparing == shownPreparing &&
                objective == shownObjective)
                return;

            shownWave = wave;
            shownSeconds = seconds;
            shownPreparing = preparing;
            shownObjective = objective;
            timer.text = preparing
                ? $"第 {wave}/{total} 波 · {seconds} 秒后开始"
                : objective ? $"第 {wave}/{total} 波 · 击败目标" : $"第 {wave}/{total} 波 · {seconds:00} 秒";
        }

        internal void SetEndlessTimer(int wave, int elapsed, int tier, int seconds, bool preparing, bool boss)
        {
            if (wave == shownWave && elapsed == shownElapsed && seconds == shownSeconds &&
                preparing == shownPreparing && boss == shownObjective)
                return;

            shownWave = wave;
            shownElapsed = elapsed;
            shownSeconds = seconds;
            shownPreparing = preparing;
            shownObjective = boss;
            string status = preparing ? $"{seconds} 秒后开始" : boss ? "首领战 · 击败目标" : $"首领 {seconds} 秒后出现";
            timer.fontSize = 19;
            timer.verticalOverflow = VerticalWrapMode.Overflow;
            timer.text = $"无尽 · 第 {wave} 波 · {EndlessResult.FormatTime(elapsed)}\n威胁 {tier} · {status}";
        }

        internal void SetObjective(LockdownEnemy enemy)
        {
            if (!enemy)
            {
                if (objectivePanel)
                    objectivePanel.SetActive(false);
                shownTarget = null;
                return;
            }

            if (!objectivePanel)
                CreateObjectivePanel();
            if (!objectivePanel.activeSelf)
                objectivePanel.SetActive(true);
            if (shownTarget != enemy || shownPhase != enemy.Phase)
            {
                shownTarget = enemy;
                shownPhase = enemy.Phase;
                objectiveTitle.text = enemy.PhaseCount > 1
                    ? $"{enemy.DisplayName} · 阶段 {enemy.Phase + 1}/{enemy.PhaseCount}"
                    : enemy.DisplayName;
            }
            objectiveWarning.text = enemy.Warning;
            objectiveHealth.rectTransform.anchorMax = new Vector2(enemy.HealthFraction, 1f);
        }

        private void CreateObjectivePanel()
        {
            var top = new Vector2(0.5f, 1f);
            objectivePanel = Block("Priority target", hud.transform.parent, new Vector2(414, 76),
                new Vector2(0, -54), top, PanelColor);
            objectivePanel.GetComponent<Image>().raycastTarget = false;
            var root = objectivePanel.transform;
            objectiveTitle = Label(root, string.Empty, new Vector2(400, 34), new Vector2(0, 22), 20);
            objectiveTitle.verticalOverflow = VerticalWrapMode.Overflow;
            objectiveWarning = Label(root, string.Empty, new Vector2(400, 22), new Vector2(0, -24), 16);
            objectiveWarning.color = new Color32(255, 202, 109, 255);
            var track = Block("Health track", root, new Vector2(380, 8), new Vector2(0, -5),
                new Vector2(0.5f, 0.5f), new Color32(55, 64, 68, 255));
            track.GetComponent<Image>().raycastTarget = false;
            var fill = Rectangle("Health fill", track.transform, Vector2.zero, Vector2.zero, Vector2.zero);
            fill.anchorMax = Vector2.one;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            objectiveHealth = fill.gameObject.AddComponent<Image>();
            objectiveHealth.color = new Color32(255, 116, 95, 255);
            objectiveHealth.raycastTarget = false;
        }

        internal void ShowIntermission(int wave, int reward, bool hasShop)
        {
            SetObjective(null);
            title.text = $"第 {wave} 波完成 · +{reward} 金币";
            hud.SetActive(false);
            shopControls.SetActive(hasShop);
            ((RectTransform)intermission.transform).sizeDelta = hasShop ? new Vector2(900, 552) : new Vector2(440, 252);
            title.rectTransform.anchoredPosition = new Vector2(0, hasShop ? 233 : 86);
            coins.rectTransform.anchoredPosition = new Vector2(0, hasShop ? 193 : 41);
            ((RectTransform)repairButton.transform).anchoredPosition = hasShop ? new Vector2(-216, -229) : new Vector2(0, -14);
            ((RectTransform)nextButton.transform).anchoredPosition = hasShop ? new Vector2(216, -229) : new Vector2(0, -76);
            intermission.SetActive(true);
        }

        internal void SetRepair(int balance, int price, int health, bool canRepair)
        {
            coins.text = $"补给资金 · {balance} 金币";
            repairLabel.text = $"修复 +{health} 生命 · {price} 金币";
            repairButton.interactable = canRepair;
        }

        internal void SetShop(WaveShop shop, SkillDataSO selected)
        {
            for (int i = 0; i < stockButtons.Length; i++)
            {
                var offer = shop.OfferAt(i);
                stockButtons[i].interactable = shop.CanBuy(i);
                stockLabels[i].text = offer == null ? "已售出" : $"{shop.OfferName(offer)} · {offer.Price} 金币";
                SetWeaponIcon(stockIcons[i], offer?.Weapon.SkillIcon);
            }

            var weapons = shop.Weapons;
            loadoutTitle.text = $"已装备 {weapons.Count}/{loadoutButtons.Length}";
            for (int i = 0; i < loadoutButtons.Length; i++)
            {
                var weapon = i < weapons.Count ? weapons[i] : null;
                loadoutButtons[i].interactable = weapon != null;
                loadoutButtons[i].targetGraphic.color = weapon && weapon == selected ? SelectedColor : ButtonColor;
                loadoutLabels[i].text = weapon ? $"{shop.WeaponName(weapon)} · {weapon.Level} 阶" : "空槽";
                SetWeaponIcon(loadoutIcons[i], weapon ? weapon.SkillIcon : null);
            }

            refreshLabel.text = $"刷新 · {shop.RefreshCost} 金币";
            refreshButton.interactable = shop.CanRefresh;
            sellLabel.text = selected ? $"出售 +{shop.SellValue(selected)}" : "出售";
            sellButton.interactable = shop.CanSell(selected);
            combineButton.interactable = shop.FindMatchingWeapon(selected) != null;
        }

        internal void Hide() => gameObject.SetActive(false);

        private static Image WeaponIcon(Button button, Text text, float width, float height, float iconSize)
        {
            const float padding = 12f;
            float indent = 50f;
            var rect = Rectangle("Weapon icon", button.transform, Vector2.one * iconSize,
                new Vector2(-width * 0.5f + padding + iconSize * 0.5f, 0f), new Vector2(0.5f, 0.5f));
            var icon = rect.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = false;
            float labelWidth = width - padding - indent;
            text.rectTransform.sizeDelta = new Vector2(labelWidth, height);
            text.rectTransform.anchoredPosition = new Vector2((indent - padding) * 0.5f, 0f);
            text.alignment = TextAnchor.MiddleLeft;
            return icon;
        }

        private static void SetWeaponIcon(Image icon, Sprite sprite)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
        }

        private Button MakeButton(Transform parent, string label, Vector2 size,
            Vector2 position, Vector2 anchor, UnityAction action)
        {
            var obj = Block("Button", parent, size, position, anchor, ButtonColor);
            var button = obj.AddComponent<Button>();
            button.targetGraphic = obj.GetComponent<Image>();
            button.onClick.AddListener(action);
            Label(obj.transform, label, size, Vector2.zero, 20);
            return button;
        }

        private Text Label(Transform parent, string label, Vector2 size, Vector2 position, int sizePt)
        {
            var rect = Rectangle("Label", parent, size, position, new Vector2(0.5f, 0.5f));
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = label;
            text.color = TextColor;
            text.fontSize = sizePt;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }

        private static GameObject Block(string name, Transform parent, Vector2 size,
            Vector2 position, Vector2 anchor, Color color)
        {
            var rect = Rectangle(name, parent, size, position, anchor);
            rect.gameObject.AddComponent<Image>().color = color;
            return rect.gameObject;
        }

        private static RectTransform Rectangle(string name, Transform parent, Vector2 size,
            Vector2 position, Vector2 anchor)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)obj.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }
    }
}
