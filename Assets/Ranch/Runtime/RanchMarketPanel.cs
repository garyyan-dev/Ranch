using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BorderCollieRanch
{
    internal sealed class RanchMarketPanel
    {
        readonly RanchGame game;
        readonly Font font;
        readonly RectTransform listRoot;
        readonly RectTransform detail;
        readonly Text balance, grazingStatus, feedback, receipt;
        readonly Button buyTab, sellTab;
        readonly Text sellCount;
        readonly Text[] categoryCounts = new Text[6];
        readonly Button[] categoryTabs = new Button[6];
        readonly List<Listing> listings = new();
        RectTransform grid;
        RectTransform selection;
        string selectedKey;
        bool selling;
        int category;

        enum Category { All, Seeds, Livestock, Dogs, Food, Produce, Wool, Orders, Gold }

        static readonly (Category Value, string Label)[] BuyCategories =
        {
            (Category.All, "全部"), (Category.Seeds, "种子"), (Category.Livestock, "羊与设施"), (Category.Dogs, "牧犬"), (Category.Food, "口粮")
        };
        static readonly (Category Value, string Label)[] SellCategories =
        {
            (Category.All, "全部"), (Category.Produce, "作物"), (Category.Wool, "羊毛"),
            (Category.Livestock, "成年羊"), (Category.Orders, "订单"), (Category.Gold, "黄金")
        };

        sealed class Listing
        {
            public string Key, Name, Price, Badge, Description, ActionLabel, Blocked, Confirmation;
            public Sprite Picture;
            public Action<bool> Action;
        }

        public RanchMarketPanel(RanchGame game, RectTransform pane, Font font, Sprite rounded, UnityEngine.Events.UnityAction close)
        {
            this.game = game;
            this.font = font;
            RanchUi.Text(pane, font, "集市", new Vector2(25, -15), new Vector2(230, 56), 36, RanchUi.Cream, true);
            grazingStatus = RanchUi.Text(pane, font, "", new Vector2(170, -24), new Vector2(395, 36), 17, RanchUi.Soft);
            balance = RanchUi.Text(pane, font, "", new Vector2(671, -25), new Vector2(220, 42), 18, RanchUi.Gold, true,
                TextAnchor.MiddleRight);
            RanchUi.Button(pane, font, "离开集市", new Vector2(913, -25), new Vector2(116, 42), close);
            buyTab = RanchUi.Button(pane, font, "购买", new Vector2(26, -86), new Vector2(135, 43), () => ChangeTab(false));
            sellTab = RanchUi.Button(pane, font, "出售", new Vector2(171, -86), new Vector2(135, 43), () => ChangeTab(true));
            sellCount = RanchUi.CountBadge(sellTab, font, rounded);
            RanchUi.Paint(pane, "分隔", RanchUi.Left, new Vector2(26, -144), new Vector2(1004, 1), RanchUi.Line);
            for (int i = 0; i < categoryTabs.Length; i++)
            {
                int index = i;
                categoryTabs[i] = RanchUi.Button(pane, font, "", new Vector2(26 + i * 105, -153), new Vector2(97, 34),
                    () => ChangeCategory(index));
                categoryCounts[i] = RanchUi.CountBadge(categoryTabs[i], font, rounded);
            }
            listRoot = RanchUi.Rect(pane, "商品列表", RanchUi.Left, new Vector2(26, -190), new Vector2(630, 405));
            detail = RanchUi.Paint(pane, "商品详情", RanchUi.Left, new Vector2(674, -162), new Vector2(356, 305), RanchUi.Ink);
            RectTransform speech = RanchUi.Paint(pane, "售货员", RanchUi.Left, new Vector2(674, -482), new Vector2(356, 106), RanchUi.Surface);
            Picture(speech, game.MerchantPortrait, new Vector2(12, -11), new Vector2(52, 75));
            RanchUi.Text(speech, font, "林姨", new Vector2(75, -7), new Vector2(250, 28), 18, RanchUi.Gold, true);
            feedback = RanchUi.Text(speech, font, "", new Vector2(75, -31), new Vector2(264, 49), 16, RanchUi.Cream);
            feedback.verticalOverflow = VerticalWrapMode.Overflow;
            receipt = RanchUi.Text(speech, font, "", new Vector2(75, -81), new Vector2(264, 24), 14, RanchUi.Soft);
            Rebuild();
        }

        public void RefreshGrazing(RanchSession run)
        {
            string text = run.CanTradeWhileGrazing ? $"放牧继续中 · 已吃饱 {run.GrazedCount} / {run.Flock.Count} 只" : "";
            if (grazingStatus.text != text)
                grazingStatus.text = text;
        }

        public void Speak(string message, string transaction)
        {
            feedback.text = message;
            receipt.text = transaction;
        }

        void ChangeTab(bool toSell)
        {
            if (selling == toSell)
                return;
            selling = toSell;
            category = 0;
            selectedKey = null;
            Rebuild();
        }

        void ChangeCategory(int index)
        {
            if (index == category)
                return;
            category = index;
            selectedKey = null;
            Rebuild();
        }

        void Rebuild()
        {
            RanchSession run = game.Sim.Session;
            RanchConfig config = game.Sim.Config;
            RefreshGrazing(run);
            balance.text = $"金币 {run.Coins}    羊圈 {run.Flock.Count}/{run.Capacity}";
            StyleTab(buyTab, !selling);
            StyleTab(sellTab, selling);
            var categories = selling ? SellCategories : BuyCategories;
            RanchNoticeTree notices = game.Notices;
            notices.Update(run);
            RanchUi.SetBadge(sellCount, notices.Sell.Count);
            Category filter = categories[category].Value;
            for (int i = 0; i < categoryTabs.Length; i++)
            {
                Button tab = categoryTabs[i];
                tab.gameObject.SetActive(i < categories.Length);
                if (i < categories.Length)
                {
                    StyleTab(tab, i == category);
                    tab.GetComponentInChildren<Text>().text = categories[i].Label;
                    int count = !selling ? 0 : categories[i].Value switch
                    {
                        Category.All => notices.Sell.Count,
                        Category.Produce => notices.Crops.Count,
                        Category.Wool => notices.Wool.Count,
                        Category.Gold => notices.Gold.Count,
                        Category.Livestock => notices.Sheep.Count,
                        _ => 0
                    };
                    RanchUi.SetBadge(categoryCounts[i], count);
                }
            }
            listings.Clear();
            if (selling)
            {
                int orderWool = RanchSession.MarketOrderWool;
                string woolStock = $"现有 {run.Wool} 份，每次出售 1 份。";
                string orderComparison = $"{orderWool} 份直卖得 {orderWool * config.woolPrice} 金币，交单得 {RanchSession.MarketOrderReward} 金币。";
                string saleWarning = run.WoolSaleNeedsConfirmation
                    ? $"出售后剩 {run.Wool - 1} 份。林姨的订单需要 {orderWool} 份。" : null;
                TradeItem(Trade.SellWool, "羊毛", $"+{config.woolPrice} 金币", "毛",
                    run.MarketOrderDelivered ? woolStock : $"{woolStock}\n可留 {orderWool} 份给林姨。{orderComparison}", confirmation: saleWarning);
                TradeItem(Trade.SellCrop, "小麦", $"+{run.CropSalePrice} 金币", "麦", $"现有 {run.Produce} 株，卖出全部小麦。", game.CropPortrait(CropKind.Wheat));
                TradeItem(Trade.SellCorn, "玉米", $"+{run.CornSalePrice} 金币", "米", $"现有 {run.Corn} 株，卖出全部玉米。", game.CropPortrait(CropKind.Corn));
                TradeItem(Trade.SellPumpkin, "南瓜", $"+{RanchSession.PumpkinPrice} 金币", "瓜", $"现有 {run.Pumpkins} 个南瓜，每次出售 1 个。");
                TradeItem(Trade.SellGold, "黄金", $"+{RanchMineProgress.GoldPrice} 金币", "金", $"现有 {run.Gold} 块黄金，每次出售 1 块。");
                TradeItem(Trade.SellWood, "木材", $"+{RanchLand.WoodPrice} 金币", "木", $"现有 {run.Land.Wood} 份，每次出售 1 份。");
                TradeItem(Trade.KeepSeed, "小麦留种", $"−{RanchSession.SeedWheatCost} 株小麦", "种", "从库存小麦中留下 1 份种子。", game.CropPortrait(CropKind.Wheat));
                bool orderPreview = run.CanPreviewMarketOrder;
                if (Includes(Category.Orders) && !run.MarketOrderDelivered)
                    listings.Add(new Listing
                    {
                        Key = "order", Name = orderPreview ? $"第 {RanchSession.MarketOrderDay} 天订单" : "羊毛订单",
                        Price = $"+{RanchSession.MarketOrderReward} 金币", Badge = "单",
                        ActionLabel = orderPreview ? "待开放" : "交付订单",
                        Description = $"交给林姨 {orderWool} 份羊毛。{orderComparison}\n订单可选，未交付不扣分。",
                        Action = _ => game.DeliverMarketOrder(),
                        Blocked = run.MarketOrderBlock()
                    });
                if (Includes(Category.Livestock))
                {
                    foreach (Sheep sheep in run.Flock)
                        if (sheep.Adult && sheep.Breed != SheepBreed.Leader)
                            TradeItem(Trade.SellAdult, sheep.Name, $"+{config.adultPrice} 金币", "羊", "把这只成年羊卖给集市。", sheep: sheep);
                }
            }
            else
            {
                TradeItem(Trade.BuySeed, "小麦种子", $"{config.seedPrice} 金币", "麦", "播种日记为第 1 天，第 3 天成熟。", game.CropPortrait(CropKind.Wheat));
                TradeItem(Trade.BuyCornSeed, "玉米种子", $"{config.cornSeedPrice} 金币", "米", "在空的庄稼地播种。收获的玉米单独入包。", game.CropPortrait(CropKind.Corn));
                TradeItem(Trade.BuySapling, "树苗", $"{RanchLand.TreePrice} 金币", "树",
                    $"现有 {run.Land.Saplings} 株。用种树工具栽在空草地上，{RanchLand.TreeDays} 天后长成树。");
                TradeItem(Trade.BuyHoe, "高级锄头", run.Land.AdvancedHoe ? "已拥有" : $"{RanchLand.HoePrice} 金币", "锄",
                    "永久升级。开垦和播种各少消耗 2 点体力。按住 Shift 可批量开垦。");
                TradeItem(Trade.BuyFertilizer, "化肥", $"{RanchLand.FertilizerPrice} 金币", "肥",
                    $"现有 {run.Land.Fertilizer} 份。让庄稼提前一天成熟，每批作物可用一次。");
                TradeItem(Trade.BuySheepFeed, "羊饲料", $"{RanchSession.SheepFeedPrice} 金币", "饲",
                    $"现有 {run.SheepFeed} 份。在羊圈食槽喂一份，小羊增加一天成长。");
                TradeItem(Trade.BuyMeal, "餐食", $"{RanchEnergy.MealPrice} 金币", "餐",
                    $"现有 {run.Energy.Meals} 份。回屋在餐桌吃一份，恢复 {RanchEnergy.MealGain} 点体力。");
                TradeItem(Trade.BuyDogFood, "狗粮", $"{RanchEnergy.DogFoodPrice} 金币", "犬",
                    $"现有 {run.Energy.DogFood} 份。回屋在狗碗喂一份，给出勤的牧犬恢复 {RanchEnergy.MealGain} 点体力。");
                TradeItem(Trade.BuyLamb, "小羊", $"{config.lambPrice} 金币", "羊", "小羊买下后会立刻出现在羊圈。 ");
                TradeItem(Trade.Expand, "扩建羊圈", $"{config.expansionPrice} 金币", "栏", $"给羊圈增加 {config.expansionSlots} 个位置。 ");
                if (Includes(Category.Dogs))
                {
                    foreach (DogBreed breed in Enum.GetValues(typeof(DogBreed)))
                    {
                        RanchDog dog = RanchDog.For(breed);
                        bool active = run.ActiveDog == breed;
                        bool owned = run.OwnsDog(breed);
                        listings.Add(new Listing
                        {
                            Key = breed.ToString(), Name = dog.Name, Price = active ? "出勤中" : owned ? "已拥有" : $"{dog.Price} 金币",
                            Picture = game.DogPortrait(breed), ActionLabel = active ? "出勤中" : owned ? "设为伙伴" : "购买并出勤",
                            Description = $"{dog.Description}\n速度 {dog.Speed:0.#}    范围 {dog.Range:0.##}    驱赶力 {dog.Drive:0.##}",
                            Blocked = run.DogTradeBlock(breed), Action = _ => game.RecruitDog(breed)
                        });
                    }
                }
            }

            if (listings.Count == 0)
            {
                selectedKey = null;
                BuildList(-1);
                Retire(selection);
                selection = null;
                string empty = filter == Category.Orders ? "暂无可交付的订单。" : "暂无可以出售的成年羊。";
                RanchUi.Text(grid, font, empty, new Vector2(16, -21), new Vector2(595, 43), 18, RanchUi.Soft);
                return;
            }
            int selected = listings.FindIndex(item => item.Key == selectedKey);
            if (selected < 0)
                selected = 0;
            selectedKey = listings[selected].Key;
            BuildList(selected);
            Show(listings[selected]);

            bool Includes(Category value) => filter == Category.All || filter == value;

            void TradeItem(Trade trade, string name, string price, string badge, string description,
                Sprite picture = null, Sheep sheep = null, string confirmation = null)
            {
                Category group = trade switch
                {
                    Trade.BuySeed or Trade.BuyCornSeed or Trade.BuySapling or Trade.BuyHoe or Trade.BuyFertilizer => Category.Seeds,
                    Trade.BuyMeal or Trade.BuyDogFood or Trade.BuySheepFeed => Category.Food,
                    Trade.SellCrop or Trade.SellCorn or Trade.SellPumpkin or Trade.KeepSeed or Trade.SellWood => Category.Produce,
                    Trade.SellGold => Category.Gold,
                    Trade.SellWool => Category.Wool,
                    _ => Category.Livestock
                };
                if (!Includes(group))
                    return;
                string label = trade == Trade.KeepSeed ? "确认留种" : selling ? "确认出售" : "确认购买";
                listings.Add(new Listing
                {
                    Key = sheep == null ? trade.ToString() : $"sheep-{sheep.Id}", Name = name, Price = price, Badge = badge,
                    Description = description, Picture = picture, ActionLabel = label,
                    Blocked = run.TradeBlock(trade, sheep), Confirmation = confirmation,
                    Action = confirmed => game.MakeTrade(trade, sheep, confirmed)
                });
            }
        }

        static void StyleTab(Button button, bool active)
        {
            button.image.color = active ? RanchUi.Gold : RanchUi.Surface;
            button.GetComponentInChildren<Text>().color = active ? RanchUi.Ink : RanchUi.Cream;
        }

        void BuildList(int selected)
        {
            Retire(grid);
            grid = RanchUi.Paint(listRoot, "货架", RanchUi.Left, Vector2.zero, listRoot.sizeDelta, new Color32(34, 53, 42, 255), true);
            ScrollRect scroll = grid.gameObject.AddComponent<ScrollRect>();
            RectTransform view = RanchUi.Rect(grid, "可见区", RanchUi.Left, Vector2.zero, listRoot.sizeDelta);
            view.gameObject.AddComponent<RectMask2D>();
            int rows = (listings.Count + 1) / 2;
            RectTransform content = RanchUi.Rect(view, "商品", RanchUi.Left, Vector2.zero, new Vector2(630, Mathf.Max(405, rows * 77 + 10)));
            scroll.viewport = view;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35f;
            for (int i = 0; i < listings.Count; i++)
            {
                Listing item = listings[i];
                int index = i;
                Button row = RanchUi.Button(content, font, "", new Vector2(8 + (i % 2) * 309, -7 - (i / 2) * 77),
                    new Vector2(300, 69), () => Select(index));
                if (i == selected)
                    row.image.color = new Color32(90, 108, 66, 255);
                var rect = (RectTransform)row.transform;
                RanchUi.Paint(rect, "图框", RanchUi.Left, new Vector2(8, -8), new Vector2(53, 53), RanchUi.Ink);
                DrawIcon(rect, item, new Vector2(10, -8), new Vector2(48, 49));
                RanchUi.Text(rect, font, item.Name, new Vector2(74, -6), new Vector2(214, 28), 19, RanchUi.Cream, true);
                RanchUi.Text(rect, font, item.Price, new Vector2(74, -35), new Vector2(216, 25), 16,
                    item.Blocked == null ? RanchUi.Gold : RanchUi.Soft);
            }
        }

        void Select(int index)
        {
            Listing item = listings[index];
            selectedKey = item.Key;
            // Keep the scroll position on selection, updating only the row backgrounds.
            RectTransform content = grid.GetComponent<ScrollRect>().content;
            for (int i = 0; i < content.childCount; i++)
                content.GetChild(i).GetComponent<Image>().color = i == index ? new Color32(90, 108, 66, 255) : RanchUi.Surface;
            Show(item);
        }

        void Show(Listing item, bool confirming = false)
        {
            Retire(selection);
            selection = RanchUi.Rect(detail, "选中商品", RanchUi.Left, Vector2.zero, detail.sizeDelta);
            RanchUi.Paint(selection, "预览", RanchUi.Left, new Vector2(15, -15), new Vector2(91, 91), RanchUi.Surface);
            DrawIcon(selection, item, new Vector2(19, -18), new Vector2(83, 78));
            RanchUi.Text(selection, font, item.Name, new Vector2(121, -17), new Vector2(225, 48), 29, RanchUi.Cream, true);
            RanchUi.Text(selection, font, item.Price, new Vector2(123, -66), new Vector2(211, 34), 20, RanchUi.Gold, true);
            Text description = RanchUi.Text(selection, font, item.Description, new Vector2(16, -116), new Vector2(320, 78), 18, RanchUi.Cream);
            description.horizontalOverflow = HorizontalWrapMode.Wrap;
            RanchUi.Text(selection, font, item.Blocked ?? (confirming ? item.Confirmation : ""),
                new Vector2(18, -194), new Vector2(320, 31), 16, confirming ? RanchUi.Gold : RanchUi.Soft);
            Button checkout = RanchUi.Button(selection, font, confirming ? "仍然出售" : item.ActionLabel,
                new Vector2(16, -239), new Vector2(324, 48), () =>
                {
                    if (item.Confirmation != null && !confirming)
                    {
                        Show(item, true);
                        return;
                    }
                    item.Action(confirming);
                    Rebuild();
                }, true);
            checkout.interactable = item.Blocked == null;
        }

        void DrawIcon(RectTransform parent, Listing item, Vector2 offset, Vector2 size)
        {
            if (item.Picture != null)
                Picture(parent, item.Picture, offset, size);
            else
                RanchUi.Text(parent, font, item.Badge, offset, size, 23, RanchUi.Gold, true, TextAnchor.MiddleCenter);
        }

        static void Picture(RectTransform parent, Sprite sprite, Vector2 offset, Vector2 size)
        {
            Image image = RanchUi.Rect(parent, "像素图标", RanchUi.Left, offset, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        static void Retire(RectTransform rect)
        {
            if (rect == null)
                return;
            rect.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(rect.gameObject);
        }
    }
}
