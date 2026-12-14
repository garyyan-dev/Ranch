using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace BorderCollieRanch
{
    internal static class RanchUi
    {
        public static readonly Vector2 Left = Vector2.up;
        public static readonly Vector2 Center = new(.5f, .5f);
        public static readonly Color32 Ink = new(24, 43, 34, 250);
        public static readonly Color32 Surface = new(38, 61, 47, 255);
        public static readonly Color32 Line = new(82, 111, 83, 255);
        public static readonly Color32 Gold = new(248, 207, 127, 255);
        public static readonly Color32 Cream = new(255, 240, 211, 255);
        public static readonly Color32 Soft = new(192, 207, 170, 255);

        public static RectTransform CreateCanvas(Transform parent)
        {
            GameObject sceneUi = new("全屏菜单", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            sceneUi.transform.SetParent(parent, false);
            sceneUi.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = sceneUi.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return sceneUi.GetComponent<RectTransform>();
        }

        public static RectTransform Rect(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.anchorMax = Vector2.one;
        }

        public static RectTransform Paint(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color32 color, bool target = false)
        {
            RectTransform rect = Rect(parent, name, anchor, pos, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = target;
            return rect;
        }

        public static Text Text(RectTransform parent, Font font, string content, Vector2 position, Vector2 size, int fontSize,
            Color32 color, bool bold = false, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            Text text = Rect(parent, string.IsNullOrEmpty(content) ? "文字" : content, Left, position, size).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.color = color;
            text.alignment = alignment;
            text.text = content;
            text.raycastTarget = false;
            return text;
        }

        public static Button Button(RectTransform parent, Font font, string label, Vector2 position, Vector2 size,
            UnityAction action, bool emphasis = false)
        {
            RectTransform rect = Paint(parent, label, Left, position, size, emphasis ? Gold : Surface, true);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 1f, .9f);
            colors.pressedColor = new Color(.74f, .81f, .7f);
            colors.disabledColor = new Color(.57f, .65f, .58f, .58f);
            button.colors = colors;
            button.onClick.AddListener(action);
            Text(rect, font, label, Vector2.zero, size, 19, emphasis ? Ink : Cream, true, TextAnchor.MiddleCenter);
            return button;
        }
        public static Text CountBadge(Button button, Font font, Sprite rounded)
        {
            Vector2 right = new(1f, .5f);
            RectTransform rect = Paint((RectTransform)button.transform, "红点数字", right,
                new Vector2(-6, 0), new Vector2(26, 24), new Color32(184, 52, 47, 255));
            Image image = rect.GetComponent<Image>();
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            return Text(rect, font, "", Vector2.zero, rect.sizeDelta, 13, Cream, true, TextAnchor.MiddleCenter);
        }

        public static void SetBadge(Text text, int count)
        {
            text.transform.parent.gameObject.SetActive(count > 0);
            if (count > 0)
                text.text = count > 999 ? "999+" : count.ToString();
        }
    }

    internal static class RanchRankingPanel
    {
        public static void Build(RectTransform panel, Font font, RanchScoreBook book, string currentSeason, UnityAction close)
        {
            RanchUi.Text(panel, font, "成绩排行", new Vector2(31, -23), new Vector2(350, 63), 34, RanchUi.Cream, true);
            RanchUi.Button(panel, font, "返回", new Vector2(752, -31), new Vector2(133, 43), close);
            RanchUi.Text(panel, font, $"本机记录 · 已完成 {book.Entries.Count} 季", new Vector2(33, -85), new Vector2(610, 33), 18, RanchUi.Soft);
            RectTransform shelf = RanchUi.Paint(panel, "排行内容", RanchUi.Left, new Vector2(30, -134), new Vector2(856, 405), RanchUi.Surface, true);
            if (book.Entries.Count == 0)
            {
                RanchUi.Text(shelf, font, book.ReadFailed ? "成绩文件读取失败。" : "完成一季十日牧场后，这里会显示成绩。",
                    new Vector2(27, -25), new Vector2(792, 46), 21, RanchUi.Cream);
                return;
            }

            int current = -1;
            ScrollRect scroll = shelf.gameObject.AddComponent<ScrollRect>();
            RectTransform view = RanchUi.Rect(shelf, "排行窗口", RanchUi.Left, Vector2.zero, shelf.sizeDelta);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = RanchUi.Rect(view, "成绩", RanchUi.Left, Vector2.zero,
                new Vector2(856, Mathf.Max(405, 16 + book.Entries.Count * 54)));
            scroll.viewport = view;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 34f;
            for (int i = 0; i < book.Entries.Count; i++)
            {
                RanchScore score = book.Entries[i];
                bool matching = score.SeasonId == currentSeason;
                if (matching)
                    current = i;
                RectTransform row = RanchUi.Paint(content, "成绩条目", RanchUi.Left, new Vector2(8, -8 - i * 54), new Vector2(840, 48),
                    matching ? RanchUi.Line : RanchUi.Ink);
                string date = DateTimeOffset.FromUnixTimeSeconds(score.FinishedUtc).ToLocalTime().ToString("yyyy-MM-dd");
                RanchUi.Text(row, font, $"第 {i + 1} 名", new Vector2(16, -3), new Vector2(157, 42), 20, RanchUi.Gold, true);
                RanchUi.Text(row, font, matching ? date + "  ·  本季" : date, new Vector2(179, -3),
                    new Vector2(423, 42), 18, RanchUi.Cream);
                RanchUi.Text(row, font, $"{score.Total:N0} 分", new Vector2(603, -3), new Vector2(215, 42),
                    21, RanchUi.Gold, true, TextAnchor.MiddleRight);
            }
            if (current >= 0)
                RanchUi.Text(panel, font, $"本季第 {current + 1} 名", new Vector2(616, -85), new Vector2(267, 33),
                    18, RanchUi.Gold, true, TextAnchor.MiddleRight);
        }
    }

    internal static class RanchInventoryPanel
    {
        internal enum Tab { Flock, Wool, Corn, Wheat, Dogs, Supplies }
        static readonly string[] Tabs = { "羊群", "羊毛", "玉米", "小麦", "牧犬", "农具物资" };

        public static void Build(RectTransform panel, Font font, RanchSessionSave save, RanchConfig config, UnityAction close,
            RanchNoticeTree notices = null, Sprite rounded = null, Tab initialTab = Tab.Flock,
            Action<int> renameSheep = null, Action<DogBreed> renameDog = null)
        {
            RanchUi.Paint(panel, "侧栏", RanchUi.Left, new Vector2(22, -105), new Vector2(198, 441), RanchUi.Surface);
            RanchUi.Text(panel, font, "背包", new Vector2(31, -25), new Vector2(230, 59), 36, RanchUi.Cream, true);
            RanchUi.Text(panel, font, save == null ? "暂无存档" : $"金币 {save.Coins - save.FineDebt}    牧场第 {save.Day} 天",
                new Vector2(442, -29), new Vector2(270, 48), 18, RanchUi.Gold, false, TextAnchor.MiddleRight);
            RanchUi.Button(panel, font, "返回", new Vector2(752, -31), new Vector2(133, 43), close);
            RanchUi.Paint(panel, "内容底", RanchUi.Left, new Vector2(235, -105), new Vector2(652, 441), RanchUi.Surface);
            RectTransform content = RanchUi.Rect(panel, "背包详情", RanchUi.Left, new Vector2(260, -125), new Vector2(606, 400));
            var buttons = new Button[Tabs.Length];
            var pages = new RectTransform[Tabs.Length];
            for (int i = 0; i < Tabs.Length; i++)
            {
                int index = i;
                buttons[i] = RanchUi.Button(panel, font, Tabs[i], new Vector2(32, -123 - i * 57), new Vector2(178, 48), () => Show(index));
                if (notices != null && i is >= (int)Tab.Wool and <= (int)Tab.Wheat)
                {
                    int count = i == 1 ? notices.Wool.Count : i == 2 ? notices.Corn.Count : notices.Wheat.Count;
                    RanchUi.SetBadge(RanchUi.CountBadge(buttons[i], font, rounded), count);
                }
                pages[i] = RanchUi.Rect(content, Tabs[i], RanchUi.Left, Vector2.zero, content.sizeDelta);
                RanchUi.Text(pages[i], font, Tabs[i], new Vector2(0, -3), new Vector2(560, 42), 24, RanchUi.Cream, true);
            }
            if (save == null)
                foreach (RectTransform page in pages)
                    RanchUi.Text(page, font, "开始牧场后可在这里查看。", new Vector2(0, -61), new Vector2(580, 42), 18, RanchUi.Soft);
            else
            {
                RanchUi.Text(pages[0], font, "小羊吃饱加 1 天长大进度，食槽补喂加半天。",
                    new Vector2(100, -3), new Vector2(498, 42), 16, RanchUi.Soft);
                for (int i = 0; i < save.Flock.Length; i++)
                {
                    SheepSave sheep = save.Flock[i];
                    int columns = save.Flock.Length > 10 ? 3 : 2;
                    int height = save.Flock.Length > 15 ? 43 : 62;
                    int width = 600 / columns;
                    bool canRename = renameSheep != null && sheep.Id > RanchSession.StartingSheepCount;
                    int labelWidth = width - (canRename ? 107 : 28);
                    Vector2 at = new(i % columns * width, -57 - i / columns * (height + 7));
                    RectTransform row = RanchUi.Paint(pages[0], sheep.Name, RanchUi.Left, at, new Vector2(width - 10, height), RanchUi.Ink);
                    string state = sheep.Adult ? $"羊毛生长 {sheep.WoolDays}/{config.woolDays} 天" :
                        $"长大进度 {sheep.GrowthDays + sheep.FeedGrowth * .5f:0.#}/{config.lambDays} 天";
                    Text name = RanchUi.Text(row, font, sheep.Id == 1 ? "大白 · 头羊" : sheep.Name,
                        new Vector2(13, -1), new Vector2(labelWidth, 32), 18, RanchUi.Gold, true);
                    name.resizeTextForBestFit = canRename;
                    name.resizeTextMinSize = 11;
                    name.resizeTextMaxSize = 18;
                    RanchUi.Text(row, font, state, new Vector2(13, -28), new Vector2(labelWidth, 24), 15, RanchUi.Cream);
                    if (canRename)
                        RanchUi.Button(row, font, "改名", new Vector2(width - 88, -8), new Vector2(66, 31), () => renameSheep(sheep.Id));
                }
                Stock(1, $"{save.Wool} 份羊毛", "可到集市出售，也可用来交付林姨的订单。");
                Stock(2, $"{save.Corn} 株玉米    ·    {save.CornSeeds} 份玉米种子", "玉米可在集市出售。种子在空地上播种。");
                Stock(3, $"{save.Produce} 株小麦    ·    {save.Seeds} 份小麦种子", "可出售、留种，也可带到羊圈食槽喂小羊。");
                Stock((int)Tab.Supplies, $"木材 {save.Land?.Wood ?? 0} 份 · 化肥 {save.Land?.Fertilizer ?? 0} 份 · 羊饲料 {save.SheepFeed} 份",
                    save.Land?.AdvancedHoe == true ? "高级锄头 · 已拥有" : "可到集市购买高级锄头。");
                var supplies = pages[(int)Tab.Supplies];
                RanchUi.Text(supplies, font, $"黄金 {save.Gold} 块  ·  西瓜 {save.Melons} 个  ·  南瓜 {save.Pumpkins} 个  ·  瓜种 {save.MelonSeeds} 份",
                    new Vector2(0, -189), new Vector2(590, 42), 22, RanchUi.Gold, true);
                RanchUi.Text(supplies, font, $"集市收黄金每块 {RanchMineProgress.GoldPrice} 金币，南瓜每个 {RanchSession.PumpkinPrice} 金币。按 C 进城卖西瓜。",
                    new Vector2(0, -238), new Vector2(590, 38), 17, RanchUi.Soft);
                RanchUi.Text(supplies, font, save.HillUnlocked ? "山坡钥匙 · 已使用，山坡草场已开放" :
                    save.StageIntroSeen ? "山坡钥匙 · 过桥向东北走，在山坡门按 E 开锁" : "三日结算后，林姨会送你山坡钥匙。",
                    new Vector2(0, -305), new Vector2(590, 58), 19, RanchUi.Cream, true);
                if (notices != null)
                    RanchUi.SetBadge(RanchUi.CountBadge(buttons[(int)Tab.Supplies], font, rounded), notices.Gold.Count + notices.Pumpkins.Count);
                int dogRow = 0;
                foreach (DogBreed breed in Enum.GetValues(typeof(DogBreed)))
                {
                    if (((save.OwnedDogs | 1) & (1 << (int)breed)) == 0)
                        continue;
                    RectTransform row = RanchUi.Paint(pages[(int)Tab.Dogs], "牧犬资料", RanchUi.Left,
                        new Vector2(0, -57 - dogRow++ * 69), new Vector2(590, 59), RanchUi.Ink);
                    RanchUi.Text(row, font, RanchDog.DisplayName(breed, save.DogNames), new Vector2(13, -2),
                        new Vector2(420, 31), 18, RanchUi.Gold, true);
                    RanchUi.Text(row, font, $"{RanchDog.For(breed).Name} · {(save.ActiveDog == breed ? "出勤中" : "休息中")}",
                        new Vector2(13, -28), new Vector2(420, 24), 15, RanchUi.Cream);
                    if (renameDog != null)
                        RanchUi.Button(row, font, "改名", new Vector2(479, -9), new Vector2(94, 40), () => renameDog(breed));
                }
            }
            Show((int)initialTab);

            void Show(int active)
            {
                for (int i = 0; i < Tabs.Length; i++)
                {
                    pages[i].gameObject.SetActive(i == active);
                    buttons[i].image.color = i == active ? RanchUi.Gold : RanchUi.Surface;
                    buttons[i].GetComponentInChildren<Text>().color = i == active ? RanchUi.Ink : RanchUi.Cream;
                }
            }

            void Stock(int page, string amount, string detail)
            {
                RanchUi.Text(pages[page], font, amount, new Vector2(0, -60), new Vector2(597, 58), 30, RanchUi.Gold, true);
                RanchUi.Text(pages[page], font, detail, new Vector2(0, -127), new Vector2(592, 52), 18, RanchUi.Soft);
            }
        }
    }
}
