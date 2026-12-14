using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static BorderCollieRanch.RanchTownState;

namespace BorderCollieRanch
{
    public sealed class RanchTown : RanchInterior
    {
        RanchGame game;
        RanchSession Run => game.Sim.Session;
        RanchTownState Trip => Run.Town;
        Camera view;
        GameObject marketLights;
        readonly Image[] prices = new Image[Stalls.Length];
        Vector2 cartAt;
        RanchTrike trike;
        RanchActor officer;
        readonly RanchActor[] people = new RanchActor[3];
        readonly List<(RectTransform label, Vector2 point)> labels = new();
        readonly Text[] stops = new Text[3];
        Transform delivery;
        Text title, clock, stock, info, receipt, action, marketLine;
        Button deal, wait;
        RectTransform street, warning;
        Text alert;
        float sale, messageTime, nextDisplay;
        int lastSite = -1;
        Vector2 focus;
        bool Busy => sale > 0;
        bool AtExit => Trip.Position.y < 4.35f;

        internal override void Initialize(RanchGame ranch, Font font)
        {
            game = ranch;
            var canvas = CreateInteriorCanvas(RanchUi.Ink);
            var frame = RanchUi.Rect(canvas, "城区", RanchUi.Center, Vector2.zero, new(1120, 650));
            title = RanchUi.Text(frame, font, "", Vector2.zero, new(660, 53), 34, RanchUi.Cream, true);
            RanchUi.Text(frame, font, "WASD 骑行  ·  E 互动  ·  移动收摊  ·  Esc 回牧场", new(2, -54), new(759, 32), 17, RanchUi.Soft);
            clock = RanchUi.Text(frame, font, "", new(792, -5), new(314, 57), 31, RanchUi.Gold, true, TextAnchor.MiddleRight);
            RanchUi.Text(frame, font, "菜市场进货  01:00 至 04:00", new(780, -54), new(328, 32), 17, RanchUi.Soft, false, TextAnchor.MiddleRight);
            street = RanchUi.Rect(frame, "街市", RanchUi.Left, new(0, -96), new(768, 528));
            street.gameObject.AddComponent<RectMask2D>();
            view = CreateRoom(street, RanchUi.Ink);
            marketLights = RanchTownModels.Build(Stage);
            trike = new RanchTrike(Stage, true);
            officer = RanchActor.Person(Stage, "城管", 0x4e79a0, 0x273950, 0x263e52, uniform: true);
            people[0] = RanchActor.Person(Stage, "小区住户", 0x709646, 0xca5043, 0xd44436);
            people[1] = RanchActor.Person(Stage, "面包师", 0xbd7445, 0xffe1a6, 0x8b4933);
            people[2] = RanchActor.Person(Stage, "游客", 0x5d92ac, 0x48407a, 0x365687);
            delivery = Stage.Place(Stage.Shape("西瓜", RanchTownModels.Melon));
            Label("进城  ↑", new(8, 10.24f), 95);
            Label("↓  牧场", new(8, 1.51f), 95);
            for (int i = 0; i < 3; i++) Label(Sites[i] + " · 摆摊", Site(i) + Vector2.up * 4.34f, 135);
            Label("菜市场  →", new(30.52f, 17.88f), 110);
            for (int i = 0; i < Stalls.Length; i++)
                prices[i] = Label(Stalls[i] + " · " + Run.WholesalePrice((MarketGoods)i) + " 金币", Stall(i) + Vector2.up * 5.24f, 122);
            warning = RanchUi.Paint(street, "巡查", RanchUi.Left, new(166, -12), new(436, 41), new Color32(149, 53, 37, 255));
            alert = RanchUi.Text(warning, font, "", Vector2.zero, warning.sizeDelta, 18, RanchUi.Cream, true, TextAnchor.MiddleCenter);
            var panel = RanchUi.Paint(frame, "出摊", RanchUi.Left, new(793, -96), new(317, 528), RanchUi.Surface);
            stock = Line(1, 56, 16, RanchUi.Gold, true);
            RanchUi.Paint(panel, "分隔", RanchUi.Left, new(21, -58), new(275, 1), RanchUi.Line);
            for (int i = 0; i < 3; i++) stops[i] = Line(65 + i * 29, 29, 16, RanchUi.Soft);
            marketLine = Line(152, 31, 16, RanchUi.Soft);
            RanchUi.Paint(panel, "分隔", RanchUi.Left, new(21, -189), new(275, 1), RanchUi.Line);
            info = Line(197, 78, 17, RanchUi.Cream);
            receipt = Line(271, 50, 16, RanchUi.Gold);
            deal = RanchUi.Button(panel, font, "互动", new(21, -329), new(275, 43), Interact, true);
            action = deal.GetComponentInChildren<Text>();
            wait = RanchUi.Button(panel, font, "T 等到凌晨 01:00", new(21, -379), new(275, 39), WaitForMarket);
            RanchUi.Button(panel, font, "返回牧场", new(21, -426), new(275, 38), game.LeaveInterior);
            RanchUi.Button(panel, font, "保存并返回主菜单", new(21, -470), new(275, 39), game.SaveAndExit);
            cartAt = Trip.Position;
            focus = CameraTarget();
            view.orthographicSize = Size;
            Draw(0);
            Refresh();

            Text Line(float y, float height, int size, Color color, bool bold = false)
            {
                var line = RanchUi.Text(panel, font, "", new(21, -y), new(275, height), size, color, bold);
                line.horizontalOverflow = HorizontalWrapMode.Wrap;
                return line;
            }
            Image Label(string name, Vector2 at, int width)
            {
                var tag = RanchUi.Paint(street, name, RanchUi.Left, Vector2.zero, new(width, 28), RanchUi.Ink);
                RanchUi.Text(tag, font, name, Vector2.zero, tag.sizeDelta, 15, RanchUi.Cream, true, TextAnchor.MiddleCenter);
                labels.Add((tag, at));
                return tag.GetComponent<Image>();
            }
        }

        void Update()
        {
            if (game == null) return;
            float dt = Time.deltaTime;
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) { game.LeaveInterior(); return; }
            int patrol = Trip.Patrol;
            string penalty = Run.AdvanceTown(dt);
            if (penalty != null)
                ShowMessage(penalty);
            else if (Trip.Patrol < 0 && patrol >= 0)
                ShowMessage(Sites[patrol] + "暂停摆摊，请换个地方。");
            if (Trip.Patrol >= 0 && patrol < 0) game.PlayPatrol();
            if (messageTime > 0 && (messageTime -= dt) <= 0) receipt.text = "";
            sale = Mathf.Max(0, sale - dt);

            if (!Busy && keys != null)
            {
                Vector2 input = new(
                    (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1 : 0) - (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1 : 0),
                    (keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1 : 0) - (keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1 : 0));
                if (input.sqrMagnitude > 0) Trip.Ride(input.normalized * (Mathf.Min(dt, .1f) * 6.7f));
                if (keys.tKey.wasPressedThisFrame) WaitForMarket();
                else if (keys.eKey.wasPressedThisFrame) Interact();
            }
            Draw(dt);
            if (Time.time >= nextDisplay || Trip.Patrol != patrol)
                Refresh();
        }

        void WaitForMarket()
        {
            if (!Trip.AtMarket || Trip.MarketOpen || Busy) return;
            Trip.WaitForOpening();
            ShowMessage("凌晨开市了，骑到摊前按 E 进货。");
            Refresh();
        }

        void Interact()
        {
            if (Busy) return;
            if (AtExit) { game.LeaveInterior(); return; }
            int shop = Trip.StallHere;
            if (shop >= 0)
            {
                var goods = (MarketGoods)shop;
                if (!Run.BuyWholesale(goods)) { ShowMessage(Run.WholesaleBlock(goods)); return; }
                game.PlaySale();
                ShowMessage($"{Stalls[shop]} +1   ·   金币 −{Run.WholesalePrice(goods)}");
            }
            else if (Trip.Selling < 0)
            {
                if (!Trip.SetUp()) return;
                ShowMessage("摊位已摆好，顾客来了按 E 卖瓜。");
            }
            else
            {
                int site = Trip.Selling;
                int count = Trip.Demand(site);
                int coins = count * Trip.Price(Run.Day, site);
                if (!Run.ServeCustomer()) return;
                lastSite = site;
                sale = 1.1f;
                game.PlaySale();
                ShowMessage($"西瓜 −{count} 个   ·   金币 +{coins}");
            }
            Refresh();
        }

        internal override void ShowMessage(string value)
        {
            receipt.text = value;
            messageTime = 3.5f;
        }

        float MarketBlend => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(28, 35, Trip.Position.x));
        float Size => Mathf.Lerp(5.5f, 8.92f, MarketBlend);

        Vector2 CameraTarget()
        {
            var follow = new Vector2(Mathf.Clamp(Trip.Position.x + 1.28f, 8, 48), Mathf.Clamp(Trip.Position.y + 1.32f, 5.5f, 23.2f));
            return Vector2.Lerp(follow, new Vector2(44.4f, 20.35f), MarketBlend);
        }

        void Draw(float dt)
        {
            focus = Vector2.Lerp(focus, CameraTarget(), 1 - Mathf.Exp(-dt * 12));
            view.orthographicSize = Mathf.Lerp(view.orthographicSize, Size, 1 - Mathf.Exp(-dt * 12));
            float scale = 264 / view.orthographicSize;
            RanchStage.Aim(view, focus);
            bool night = Trip.Minutes < 330 || Trip.Minutes >= 1140;
            marketLights.SetActive(night);
            Stage.Material.SetVector("_Tint", night ? new Vector4(.35f, .45f, .72f, 1) : Vector4.one);
            foreach (var (label, point) in labels)
            {
                var offset = (point - focus) * scale;
                bool visible = Mathf.Abs(offset.x) < 384 - label.sizeDelta.x * .5f && Mathf.Abs(offset.y) < 251;
                label.gameObject.SetActive(visible);
                if (visible) label.anchoredPosition = new(384 + offset.x - label.sizeDelta.x * .5f, -264 + offset.y + 14);
            }
            var old = cartAt;
            cartAt = Vector2.MoveTowards(cartAt, Trip.Position, dt * 8.1f);
            float distance = Vector2.Distance(old, cartAt);
            trike.Draw(cartAt, Trip.Heading, Trip.Cargo, distance, Trip.Selling >= 0, Trip.PumpkinCargo);
            officer.Root.gameObject.SetActive(Trip.Patrol >= 0);
            if (Trip.Patrol >= 0)
            {
                Vector2 pos = Site(Trip.Patrol) + new Vector2(1.48f + Trip.Approach * 2.15f, -.77f);
                officer.Move(pos, Vector2.left, -1, Time.time, .08f);
            }
            delivery.gameObject.SetActive(Busy);
            for (int i = 0; i < 3; i++)
            {
                bool leaving = Busy && lastSite == i;
                bool arriving = Trip.Selling == i && Trip.Demand(i) > 0 && Trip.Cargo >= Trip.Demand(i);
                bool visible = arriving || leaving;
                var actor = people[i];
                actor.Root.gameObject.SetActive(visible);
                if (!visible) continue;
                float t = 1 - sale / 1.1f;
                float back = leaving ? Mathf.SmoothStep(0, 3.1f, (t - .39f) / .61f) : Mathf.Min(1, Trip.Arrival / 1.55f) * 3.1f;
                Vector2 buyer = Site(i) + new Vector2(-1.59f - back, -.78f);
                actor.Move(buyer, back > 0 ? (leaving ? Vector2.left : Vector2.right) : Vector2.zero, 1, Time.time, .078f);
                if (leaving)
                {
                    float pass = Mathf.Clamp01(t / .39f);
                    delivery.localPosition = Vector3.Lerp(RanchStage.At(Site(i) + Vector2.left * .61f, 1.12f), RanchStage.At(buyer + Vector2.down * .49f, .78f), pass) + Vector3.up * Mathf.Sin(pass * Mathf.PI) * .66f;
                }
            }
        }

        void Refresh()
        {
            nextDisplay = Time.time + .075f;
            int site = Trip.SiteHere, shop = Trip.StallHere;
            for (int i = 0; i < prices.Length; i++)
                prices[i].color = shop == i ? new Color32(183, 99, 30, 255) : RanchUi.Ink;
            title.text = Trip.AtMarket ? "城区 · 凌晨菜市场" : Trip.Position.y < 13 ? "牧区 · 进城公路" : site < 0 ? "城区 · 沿街骑行" : "城区 · " + Sites[site];
            int m = (int)Trip.Minutes;
            clock.text = $"城区时间   {m / 60:00}:{m % 60:00}";
            stock.text = $"金币 {Run.Coins}    载货 {Trip.Load}/{Capacity}\n西瓜 {Trip.Cargo}    南瓜 {Trip.PumpkinCargo}    瓜种 {Run.MelonSeeds}";
            for (int i = 0; i < 3; i++)
            {
                stops[i].color = site == i ? RanchUi.Gold : RanchUi.Soft;
                string status = Trip.Closed[i] > 0 ? $"巡查中 {Mathf.CeilToInt(Trip.Closed[i])} 秒" : Trip.Demand(i) == 0 ? "已收摊" : $"{Trip.Served[i]}/3 单   {Trip.Price(Run.Day, i)} 金币/个";
                stops[i].text = $"{(site == i ? "●" : "○")}  {Sites[i]}   {status}";
            }
            marketLine.text = Trip.MarketOpen ? "菜市场  ·  进货中，04:00 收市" : "菜市场  ·  最东侧，凌晨开市";
            marketLine.color = Trip.AtMarket ? RanchUi.Gold : RanchUi.Soft;
            wait.gameObject.SetActive(Trip.AtMarket && !Trip.MarketOpen);
            warning.gameObject.SetActive(Trip.Patrol >= 0);
            if (Trip.Patrol >= 0)
            {
                string risk = Run.Melons > 0 ? $"没收全部 {Run.Melons} 个西瓜" : $"罚款 {RanchSession.StreetFine} 金币";
                alert.text = Trip.Selling == Trip.Patrol
                    ? $"城管来了！{Mathf.CeilToInt(Trip.Approach)} 秒内收摊，否则{risk}"
                    : $"{Sites[Trip.Patrol]}正在巡查，请换个地方。";
            }
            string label = "骑到标记处互动";
            bool enabled = false;
            string hint;
            if (Trip.AtMarket)
            {
                hint = Trip.Position.y < 19 ? "下排有西瓜、瓜种、热饭、狗粮和南瓜。南瓜可以回牧场集市卖。" : "上排从左到右为麦种、玉米种、羊饲料、树苗。向下骑回西瓜摊。";
                if (shop >= 0)
                {
                    var goods = (MarketGoods)shop;
                    string block = Run.WholesaleBlock(goods);
                    label = $"E 买{Stalls[shop]} · {Run.WholesalePrice(goods)} 金币";
                    enabled = block == null;
                    if (block != null) hint = Trip.MarketOpen ? block : "现在不能进货。按 T 等到开市，再按 E 购买。";
                }
            }
            else if (site >= 0)
            {
                int quantity = Trip.Demand(site);
                if (Trip.Patrol == site)
                {
                    hint = Trip.Selling != site ? "已收摊，请换个地方。" :
                        Run.Melons > Trip.Cargo ? "马上骑走收摊！留在牧场的西瓜也会被没收。" :
                        Run.Melons > 0 ? "马上骑走收摊，保住车上的西瓜。" : "西瓜已卖完，马上骑走收摊，避免罚款。";
                }
                else if (Trip.Closed[site] > 0) hint = "此处暂时不能摆摊，请沿街换个位置。";
                else if (Trip.Total == 9) hint = "三个地方今天都卖完了。回牧场过一天再来。";
                else if (quantity == 0) hint = "这里的顾客都买到了西瓜，换个地方继续卖吧。";
                else if (Trip.Cargo < quantity) hint = $"下一单需要 {quantity} 个瓜。沿街向右去菜市场补货，或回牧场装车。";
                else if (Trip.Selling < 0)
                {
                    hint = $"这位顾客想买 {quantity} 个瓜。按 E 摆摊，留意城管巡查。";
                    enabled = true; label = "E 停车摆摊";
                }
                else
                {
                    hint = $"顾客要 {quantity} 个瓜，每个 {Trip.Price(Run.Day, site)} 金币。移动即可收摊。";
                    enabled = Trip.Arrival <= 0;
                    label = enabled ? $"E 卖瓜 · +{quantity * Trip.Price(Run.Day, site)} 金币" : "顾客正在走来";
                }
            }
            else if (Trip.Position.y < 13)
            {
                hint = "按住 W 进城，到小区后向右骑。沿街可摆摊，最东边是菜市场。";
                if (AtExit) { enabled = true; label = "E 返回牧场"; }
            }
            else hint = "街道从左到右依次是小区、南门街、公园、菜市场。";
            action.text = Busy ? "正在交货" : label;
            info.text = hint;
            deal.interactable = enabled && !Busy;
        }
    }
}
