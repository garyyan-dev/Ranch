using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BorderCollieRanch
{
    public sealed class RanchHud
    {
        static readonly Color32 Ink = new(39, 56, 48, 255);
        static readonly Color32 Panel = new(47, 67, 55, 248);
        static readonly Color32 Edge = new(104, 121, 83, 255);
        static readonly Color32 Accent = new(241, 203, 133, 255);
        static readonly Color32 Bright = new(250, 236, 205, 255);
        static readonly Color32 Quiet = new(191, 200, 168, 255);
        static readonly Color32 Green = new(102, 126, 88, 255);
        static readonly Vector2 TopLeft = new(0, 1);
        static readonly Vector2 TopRight = Vector2.one;
        static readonly Vector2 BottomLeft = Vector2.zero;
        static readonly Vector2 BottomRight = new(1, 0);
        static readonly Vector2 Bottom = new(.5f, 0);
        static readonly Vector2 Center = Vector2.one * .5f;

        readonly RanchGame game;
        readonly Font font;
        readonly Canvas canvas;
        readonly Sprite rounded;
        readonly RectTransform root;
        readonly RanchHudLayout layout;
        readonly RanchEnergyMeter playerEnergy, dogEnergy;
        readonly RanchLandHud landHud;
        readonly RectTransform mineDot, keyDot;
        readonly Button town;
        readonly RectTransform growthCard;
        readonly Text growthTitle;
        readonly Text growthDetail;
        readonly Text toast;
        readonly Text toastTitle;
        readonly RectTransform toastBox;
        readonly RectTransform raidNotice;
        readonly RectTransform raidMarker;
        readonly Text raidText;
        readonly RectTransform overlay;
        readonly RectTransform dialogue;
        readonly RectTransform storyScreen;
        readonly Text storyHeading;
        readonly Text storyLine;
        readonly RectTransform storyProgress;
        readonly List<RectTransform> sheepDots = new();
        readonly GraphicRaycaster raycaster;
        readonly List<RaycastResult> hits = new();
        readonly List<(Text text, Vector2 world)> locationLabels = new();
        readonly RectTransform speechBox;
        readonly Text speechName;
        readonly Text speechLine;
        RanchSpeaker speaker;
        float speechUntil;
        RanchMarketPanel marketPanel;
        RectTransform modalBody;
        float messageUntil;
        float messageStart;
        float growthUntil;
        Modal panelParent;

        public enum Modal { None, Market, Pause, Summary, Inventory, Guide, Feed, Story, Sow, Result, FinalPreview, Ranking, AnimalName }
        public Modal ActiveModal { get; private set; }
        RanchInventoryPanel.Tab nameReturnTab;

        public RanchHud(RanchGame game, Font font, Texture2D terrain, Texture2D eastMeadow, RanchHudLayout prefab)
        {
            this.game = game;
            this.font = font;
            rounded = MakeRounded();
            layout = Object.Instantiate(prefab);
            layout.gameObject.name = prefab.name;
            canvas = layout.GetComponent<Canvas>();
            raycaster = layout.GetComponent<GraphicRaycaster>();
            root = (RectTransform)layout.transform;
            layout.MapImage.enabled = false;
            layout.MapTerrain.sizeDelta = new Vector2(120, 120f * RanchMap.Height / RanchMap.Width);
            float split = (float)RanchMap.OriginalWidth / RanchMap.Width;
            MinimapSection(terrain, 0f, split);
            MinimapSection(eastMeadow, split, 1f);
            mineDot = ImageAt(layout.MapTerrain, "小地图金矿", BottomLeft, Center, Vector2.zero, new Vector2(7, 7), Accent, true, false);
            keyDot = ImageAt(layout.MapTerrain, "山坡钥匙", BottomLeft, Center, MapPoint(RanchMap.HillGate), new Vector2(8, 8), Accent, true, false);
            town = ButtonAt((RectTransform)layout.Gameplay.transform, "C 骑车进城", TopRight, TopRight, new Vector2(-13, -222),
                new Vector2(157, 37), game.VisitTown, false, out _);
            layout.Inventory.onClick.AddListener(OpenInventory);
            layout.Store.onClick.AddListener(game.TryOpenMarket);
            layout.Herd.onClick.AddListener(game.ToggleHerding);
            layout.Recall.onClick.AddListener(game.RecallDog);
            layout.Ranking.onClick.AddListener(OpenRanking);
            layout.Pause.onClick.AddListener(() =>
            {
                if (ActiveModal == Modal.None && game.Work == RanchWork.None)
                    OpenPause();
            });
            layout.Action.onClick.AddListener(game.AdvancePhase);
            layout.Pasture.onClick.AddListener(game.SwitchGrazingGround);

            GameObject events = new("界面输入", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var inputModule = events.GetComponent<InputSystemUIInputModule>();
            inputModule.inputOverride = events.AddComponent<RanchImeInput>();
            inputModule.AssignDefaultActions();

            Location("羊圈", RanchMap.PenSign);
            Location("庄稼地", RanchMap.FieldSign);
            Location("木桥", RanchMap.BridgeSign);
            Location("草原", RanchMap.PastureSign);
            Location("集市", RanchMap.MarketSign);
            Location("进城", RanchMap.Trike + new Vector2(2.38f, .38f));
            Location("山坡", RanchMap.HillSign);
            Location("房屋", RanchMap.HouseDoor + Vector2.up * 2.3f);
            Location("东侧草原", new Vector2(47f, 17.6f));

            RectTransform energy = HudCard("体力", TopLeft, TopLeft, new Vector2(12, -221), new Vector2(202, 75));
            energy.SetParent(layout.Gameplay.transform, false);
            playerEnergy = new RanchEnergyMeter(energy, font, new Vector2(13, -6), Accent);
            dogEnergy = new RanchEnergyMeter(energy, font, new Vector2(13, -39), new Color32(147, 191, 119, 255));
            landHud = new RanchLandHud(game, (RectTransform)layout.Gameplay.transform, font);

            Vector2 topMiddle = new(.5f, 1f);
            growthCard = HudCard("成长提示", topMiddle, topMiddle, new Vector2(0, -65), new Vector2(314, 60));
            growthTitle = TextAt(growthCard, "", TopLeft, TopLeft, new Vector2(13, -5), new Vector2(287, 27), 17, Accent, true);
            growthDetail = TextAt(growthCard, "", TopLeft, TopLeft, new Vector2(13, -30), new Vector2(287, 22), 13, Bright);
            growthCard.gameObject.SetActive(false);

            toastBox = HudCard("提示面板", Bottom, Bottom, new Vector2(0, 93), new Vector2(355, 50));
            toastTitle = TextAt(toastBox, "牧场提示", TopLeft, TopLeft, new Vector2(12, -3), new Vector2(330, 20), 12, Accent, true);
            toast = TextAt(toastBox, "", TopLeft, TopLeft, new Vector2(12, -20), new Vector2(330, 27), 14, Bright);
            toast.horizontalOverflow = HorizontalWrapMode.Wrap;
            toastBox.gameObject.SetActive(false);

            Color32 alert = new(98, 48, 28, 252);
            Color32 alertText = new(255, 225, 165, 255);
            raidNotice = ImageAt(root, "庄稼警报", topMiddle, topMiddle, new Vector2(0, -12), new Vector2(325, 40), alert, true, false);
            ImageAt(raidNotice, "警报色条", TopLeft, TopLeft, new Vector2(8, -8), new Vector2(3, 24), alertText, false, false);
            raidText = TextAt(raidNotice, "", Center, Center, Vector2.zero, new Vector2(300, 35), 15, alertText, true, TextAnchor.MiddleCenter);
            raidNotice.gameObject.SetActive(false);
            raidMarker = ImageAt(root, "偷吃的羊标记", Center, Center, Vector2.zero, new Vector2(22, 22), alert, true, false);
            TextAt(raidMarker, "!", Center, Center, Vector2.zero, new Vector2(22, 22), 16, alertText, true, TextAnchor.MiddleCenter);
            raidMarker.gameObject.SetActive(false);

            speechBox = HudCard("角色气泡", Center, Bottom, Vector2.zero, new Vector2(262, 73));
            speechBox.GetComponent<Image>().raycastTarget = false;
            RectTransform point = ImageAt(speechBox, "气泡尖角", Bottom, Center, new Vector2(0f, -1f), new Vector2(13, 13), Panel, false, false);
            point.localRotation = Quaternion.Euler(0f, 0f, 45f);
            speechName = TextAt(speechBox, "", TopLeft, TopLeft, new Vector2(12, -4), new Vector2(235, 22), 14, Accent, true);
            speechLine = TextAt(speechBox, "", TopLeft, TopLeft, new Vector2(12, -25), new Vector2(235, 44), 15, Bright);
            speechLine.horizontalOverflow = HorizontalWrapMode.Wrap;
            speechBox.gameObject.SetActive(false);

            overlay = ImageAt(root, "弹窗遮罩", BottomLeft, BottomLeft, Vector2.zero, Vector2.zero, new Color32(28, 43, 36, 180), false, true);
            overlay.anchorMax = Vector2.one;
            overlay.offsetMax = Vector2.zero;
            overlay.offsetMin = Vector2.zero;
            dialogue = Card(overlay, "弹窗", Center, Center, Vector2.zero, new Vector2(744, 519));
            storyScreen = RectAt(overlay, "第二阶段过场", BottomLeft, BottomLeft, Vector2.zero, Vector2.zero);
            storyScreen.anchorMax = Vector2.one;
            RectTransform upperBar = ImageAt(storyScreen, "上方黑边", TopLeft, TopLeft, Vector2.zero, new Vector2(0, 62), Ink, false, false);
            upperBar.anchorMax = TopRight;
            RectTransform lowerBar = ImageAt(storyScreen, "下方黑边", BottomLeft, BottomLeft, Vector2.zero, new Vector2(0, 150), Ink, false, false);
            lowerBar.anchorMax = BottomRight;
            storyHeading = TextAt(upperBar, "第二阶段 · 山坡草场", Center, Center, Vector2.zero, new Vector2(550, 49), 26, Accent, true, TextAnchor.MiddleCenter);
            storyLine = TextAt(lowerBar, "", Bottom, Bottom, new Vector2(0, 68), new Vector2(760, 58), 23, Bright, false, TextAnchor.MiddleCenter);
            storyLine.horizontalOverflow = HorizontalWrapMode.Wrap;
            RectTransform track = ImageAt(lowerBar, "过场进度底", Bottom, Bottom, new Vector2(0, 32), new Vector2(300, 3), Green, false, false);
            storyProgress = ImageAt(track, "过场进度", BottomLeft, BottomLeft, Vector2.zero, new Vector2(0, 3), Accent, false, false);
            ButtonAt(lowerBar, "跳过过场", BottomRight, BottomRight, new Vector2(-36, 24), new Vector2(138, 41), game.FinishStory, false, out _);
            storyScreen.gameObject.SetActive(false);
            overlay.gameObject.SetActive(false);
            toastBox.SetAsLastSibling();
            toastBox.GetComponent<Image>().raycastTarget = false;
        }

        public void Dispose()
        {
            if (rounded != null)
            {
                Object.Destroy(rounded.texture);
                Object.Destroy(rounded);
            }
        }

        public void SayWorld(RanchSpeaker actor, string line, float duration = 3.7f)
        {
            speaker = actor;
            Set(speechLine, line);
            speechUntil = Time.unscaledTime + duration;
        }

        internal void SetVisible(bool visible) => root.gameObject.SetActive(visible);

        void MinimapSection(Texture2D texture, float start, float end)
        {
            RawImage section = RanchUi.Rect(layout.MapTerrain, texture.name, BottomLeft, Vector2.zero, Vector2.zero)
                .gameObject.AddComponent<RawImage>();
            section.rectTransform.anchorMin = new Vector2(start, 0f);
            section.rectTransform.anchorMax = new Vector2(end, 1f);
            section.rectTransform.offsetMin = section.rectTransform.offsetMax = Vector2.zero;
            section.rectTransform.SetAsFirstSibling();
            section.texture = texture;
            section.raycastTarget = false;
        }

        void RefreshSpeech(HerdSimulation sim, Camera camera)
        {
            Vector2 actor = speaker switch
            {
                RanchSpeaker.Dog => sim.Dog,
                RanchSpeaker.Merchant => RanchMap.Market + new Vector2(.7f, .52f),
                _ => sim.Player
            };
            Vector3 screen = camera.WorldToScreenPoint(RanchStage.World(actor + Vector2.up * 1.38f));
            Rect bounds = camera.pixelRect;
            bool visible = ActiveModal == Modal.None && Time.unscaledTime < speechUntil && bounds.Contains(screen);
            speechBox.gameObject.SetActive(visible);
            if (!visible)
                return;
            Set(speechName, speaker switch
            {
                RanchSpeaker.Dog => sim.Session.DogName(sim.Session.ActiveDog),
                RanchSpeaker.Merchant => "林姨",
                _ => "牧羊人"
            });
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, canvas.worldCamera, out Vector2 point);
            Rect whole = root.rect;
            speechBox.anchoredPosition = new Vector2(Mathf.Clamp(point.x, whole.xMin + 137f, whole.xMax - 137f),
                Mathf.Clamp(point.y, whole.yMin + 148f, whole.yMax - 75f));
        }

        public bool BlocksPointer(Vector2 position)
        {
            if (EventSystem.current == null)
                return false;
            hits.Clear();
            raycaster.Raycast(new PointerEventData(EventSystem.current) { position = position }, hits);
            return hits.Count > 0;
        }

        public void Notify(string message, bool milestone = false)
        {
            if (ActiveModal == Modal.Market)
            {
                Speak(message);
                return;
            }

            Vector2 anchor = ActiveModal == Modal.None ? Bottom : new Vector2(.5f, 1f);
            toastBox.anchorMin = toastBox.anchorMax = anchor;
            toastBox.anchoredPosition = new Vector2(0, ActiveModal == Modal.None ? 93 : -95);
            Set(toastTitle, milestone ? "牧场进展" : "牧场提示");
            Set(toast, message);
            toast.color = milestone ? Accent : Bright;
            messageStart = Time.unscaledTime;
            messageUntil = messageStart + (milestone ? 5.6f : 4f);
            toastBox.gameObject.SetActive(true);
        }

        public void ShowGrowth(IReadOnlyList<Sheep> sheep, int first, int growthDays)
        {
            Sheep animal = sheep[first];
            int count = sheep.Count - first;
            for (int i = first + 1; i < sheep.Count; i++)
                if (sheep[i].Adult)
                    animal = sheep[i];
            Set(growthTitle, animal.Adult ? $"{animal.Name}长大啦！" : $"{animal.Name} 长大进度 {animal.Growth:0.#}/{growthDays} 天");
            Set(growthDetail, count > 1 ? $"今天有 {count} 只小羊成长，背包可查看羊群。" :
                animal.Adult ? "已成为成年羊，接下来会长出羊毛。" : "体型变大了，可在背包查看成长进度。");
            growthUntil = Time.unscaledTime + 6.3f;
            growthCard.gameObject.SetActive(true);
        }

        public void Refresh(HerdSimulation sim, Camera camera, string nearby)
        {
            RanchSession run = sim.Session;
            marketPanel?.RefreshGrazing(run);
            bool showHud = ActiveModal == Modal.None;
            if (showHud)
            {
                game.Notices.Update(run);
                RanchUi.SetBadge(layout.InventoryCount, game.Notices.Goods.Count);
                RanchUi.SetBadge(layout.StoreCount, game.Notices.Store.Count);
            }
            growthCard.gameObject.SetActive(showHud && Time.unscaledTime < growthUntil);
            town.interactable = game.Work == RanchWork.None && !run.SeasonCompleted;
            layout.Pause.interactable = game.Work == RanchWork.None;
            layout.Pasture.gameObject.SetActive(run.HillUnlocked && (run.Phase is DayPhase.Morning or DayPhase.Outbound) &&
                run.GrazedCount < run.Flock.Count);
            Set(layout.PastureText, run.GrazingOnHill ? "去向 · 山坡草场" : "去向 · 河边草原");
            Set(layout.HerdText, sim.AwaitingReturnDog ? "H 取消收牧" : run.CanStartReturn ? "H 一键收牧" :
                sim.DogMode == DogMode.Herd ? "H 停止赶羊" : "H 一键赶羊");
            string phase = run.Phase switch
            {
                DayPhase.Morning => "清晨",
                DayPhase.Outbound => "白天",
                DayPhase.Returning => "傍晚",
                DayPhase.Completed => "已结算",
                _ => "夜间"
            };
            string dayNumber = run.Day <= RanchSession.OpeningDays
                ? $"第 {run.Day} / {RanchSession.OpeningDays} 天"
                : $"第 {run.Day} / {RanchSession.FinalDay} 天";
            Set(layout.Day, $"{dayNumber}  ·  {phase}");
            Set(layout.Coins, run.Coins.ToString("N0"));
            playerEnergy.Refresh("人物体力", run.Energy.Player);
            dogEnergy.Refresh("牧犬体力", run.Energy.Dog(run.ActiveDog));
            landHud.Refresh(game, run);
            Set(layout.Capacity, $"羊圈 {run.Flock.Count}/{run.Capacity}");
            Set(layout.Objective, (run.Phase switch
            {
                DayPhase.Morning when run.HasHillKey => "带钥匙过桥，向东北走。\n到金色标记按 E 开锁。",
                DayPhase.Outbound when run.HasHillKey && sim.Player.x >= RanchMap.EastBank => "北边山坡门有金色钥匙，走近按 E 开锁。",
                DayPhase.Morning when run.LambsArrivedToday > 0 => "打开羊圈，带昨晚买的小羊一起放牧。",
                DayPhase.Morning when run.Crop == CropStage.Ready && run.CropReadyDay == run.Day => $"补种的{run.CropName}成熟了，今天可以收割。",
                DayPhase.Morning when run.Crop == CropStage.Empty && (run.Seeds > 0 || run.CornSeeds > 0) => "手里还有种子，可以去庄稼地播种。",
                DayPhase.Morning when run.HillUnlocked => "草原北侧已开放，可带羊到山坡轮牧。",
                DayPhase.Morning => "左键派牧犬守田。\n按 E 开门，绕到羊群后面",
                DayPhase.Outbound when sim.AwaitingReturnDog => "牧犬正绕到羊群后方，羊群原地等待。",
                DayPhase.Outbound when run.GrazedCount == run.Flock.Count => "羊群已吃饱，准备把它们赶回家。",
                DayPhase.Outbound when run.CanTradeWhileGrazing => "羊在吃草，可以去田里忙，或打开集市。",
                DayPhase.Outbound when sim.Player.x >= RanchMap.EastBank => "到草原后召回牧犬，退开让羊吃草。",
                DayPhase.Outbound => "绕到羊群后方，往木桥赶。\n点地面可派牧犬绕后",
                DayPhase.Returning when run.HomeCount == run.Flock.Count => "羊已回齐，回羊圈门口关门。",
                DayPhase.Returning when run.HomeCount > 0 && sim.Player.x < 13f => "还有羊没回家，绕到它们后方继续赶。",
                DayPhase.Returning => "绕到羊群东侧，沿木桥把羊赶回羊圈。",
                DayPhase.Evening when run.CanFinishSeason => "还可以逛集市，准备好后点击十日结算。",
                DayPhase.Evening when run.HillUnlocked && !run.MarketOrderDelivered => "林姨的羊毛订单可在集市交付。",
                DayPhase.Completed => "十日牧场已结算。",
                _ => EveningObjective(run, sim.Config)
            }).TrimEnd('。'));
            Set(layout.Progress, TaskProgress(run));
            Set(layout.Wool, run.Wool.ToString());
            Set(layout.Wheat, run.Produce.ToString());
            Set(layout.Corn, run.Corn.ToString());
            Set(layout.WheatSeeds, run.Seeds.ToString());
            Set(layout.CornSeeds, run.CornSeeds.ToString());
            Set(layout.DogStatus, run.DogName(run.ActiveDog) + " · " + (sim.AwaitingReturnDog ? "赶往收牧位置" :
                sim.DogChasingRaider ? "赶走往田里跑的羊" : sim.DogGuardingField ? "正在守田" : sim.DogMode switch
            {
                DogMode.Run => "前往指定位置",
                DogMode.Stay => "原地等候",
                DogMode.Herd => "正在协助赶羊",
                _ => "跟在你身边"
            }));
            layout.WeatherIcon.sprite = run.Weather switch
            {
                RanchWeather.Rain => layout.RainIcon,
                RanchWeather.Wind => layout.WindIcon,
                _ when run.Phase is DayPhase.Evening or DayPhase.Completed => layout.NightIcon,
                _ => layout.ClearIcon
            };
            Set(layout.WeatherStatus, run.Weather switch
            {
                RanchWeather.Rain => "雨天",
                RanchWeather.Wind => "有风",
                _ => "晴天"
            });
            if (showHud)
                RefreshMinimap(sim);

            bool canAdvance = run.Phase == DayPhase.Evening || run.CanStartReturn && !sim.AwaitingReturnDog;
            layout.Action.gameObject.SetActive(canAdvance && showHud && game.Work == RanchWork.None);
            if (canAdvance)
            {
                Set(layout.ActionText, run.Phase switch
                {
                    DayPhase.Outbound => "手动收牧",
                    DayPhase.Evening when run.CanReviewOpening => "查看三日结算",
                    DayPhase.Evening when run.CanFinishSeason => "查看十日结算",
                    _ => $"开始第 {run.Day + 1} 天"
                });
            }

            if (game.Work != RanchWork.None)
                nearby = $"{(game.Work switch { RanchWork.Shear => "正在剪毛", RanchWork.Sow => "正在播种", RanchWork.Feed => "正在喂食", _ => "正在收割" })}  {Mathf.FloorToInt(game.WorkProgress * 100f)}%";
            bool showContext = !string.IsNullOrEmpty(nearby) && ActiveModal == Modal.None;
            layout.Interaction.gameObject.SetActive(showContext);
            if (showContext)
                Set(layout.InteractionText, nearby);
            if (toastBox.gameObject.activeSelf)
            {
                float left = messageUntil - Time.unscaledTime;
                if (left <= 0f)
                    toastBox.gameObject.SetActive(false);
                else
                    toastBox.localScale = Vector3.one * Mathf.Lerp(.92f, 1f, Mathf.Clamp01((Time.unscaledTime - messageStart) * 7f));
            }
            RefreshSpeech(sim, camera);
            RefreshRaidNotice(sim, camera, showHud);
            Vector2 focus = RanchStage.Ground(camera, camera.pixelRect.center);
            foreach (var (text, world) in locationLabels)
            {
                Vector3 screen = camera.WorldToScreenPoint(RanchStage.World(world));
                Vector2 offset = world - focus;
                bool onTerrain = Mathf.Abs(offset.x) < RanchMap.ViewWidthPixels / (2f * RanchMap.Ppu) - .8f &&
                    Mathf.Abs(offset.y) < RanchMap.ViewHeightPixels / (2f * RanchMap.Ppu) - .45f;
                bool visible = onTerrain && screen.x > 45 && screen.x < canvas.pixelRect.width - 45 &&
                    screen.y > 70 * canvas.scaleFactor && screen.y < canvas.pixelRect.height - 56 * canvas.scaleFactor;
                text.gameObject.SetActive(visible && ActiveModal is Modal.None or Modal.Story);
                if (visible)
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, canvas.worldCamera, out Vector2 point);
                    text.rectTransform.anchoredPosition = point;
                    text.fontSize = Mathf.Clamp(Mathf.RoundToInt(camera.pixelHeight / 36f / canvas.scaleFactor), 11, 18);
                }
            }
        }

        void RefreshRaidNotice(HerdSimulation sim, Camera camera, bool showHud)
        {
            bool active = showHud && sim.CropRaider != null &&
                sim.RaidStage is CropRaidStage.Approaching or CropRaidStage.Eating or CropRaidStage.Chasing or CropRaidStage.Retreating;
            raidNotice.gameObject.SetActive(active);
            if (!active)
            {
                raidMarker.gameObject.SetActive(false);
                return;
            }

            string sheep = sim.CropRaider.Name;
            Set(raidText, sim.RaidStage switch
            {
                CropRaidStage.Approaching => $"{sheep}跑向庄稼地 · 左键派狗守田",
                CropRaidStage.Eating => $"{sheep}正在偷吃庄稼！",
                CropRaidStage.Chasing => $"牧犬正赶去拦{sheep}",
                _ => $"牧犬正在把{sheep}赶回路上"
            });
            Vector3 screen = camera.WorldToScreenPoint(RanchStage.World(sim.CropRaider.Position + Vector2.up * 1.05f));
            Rect bounds = camera.pixelRect;
            bool visible = screen.x > bounds.xMin + 18 && screen.x < bounds.xMax - 18 &&
                screen.y > bounds.yMin + 18 && screen.y < bounds.yMax - 18;
            raidMarker.gameObject.SetActive(visible);
            if (visible)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, canvas.worldCamera, out Vector2 point);
                raidMarker.anchoredPosition = point;
            }
        }

        Vector2 MapPoint(Vector2 world)
        {
            Vector2 size = layout.MapTerrain.rect.size;
            return new Vector2(world.x * size.x / RanchMap.Width, world.y * size.y / RanchMap.Height);
        }

        void RefreshMinimap(HerdSimulation sim)
        {
            RanchSession run = sim.Session;
            Set(layout.MapCrop, $"{run.CropName} {run.CropPlantsRemaining} / {RanchMap.CropPlantCount} 株");
            Rect field = RanchMap.Field;
            layout.MapField.rectTransform.anchoredPosition = MapPoint(field.min);
            layout.MapField.rectTransform.sizeDelta = MapPoint(field.size);
            layout.MapField.color = run.Crop switch
            {
                CropStage.Empty => new Color32(87, 54, 42, 96),
                _ when sim.RaidStage is CropRaidStage.Approaching or CropRaidStage.Eating or CropRaidStage.Chasing or CropRaidStage.Retreating => new Color32(214, 99, 66, 190),
                CropStage.Ready => new Color32(224, 174, 74, 145),
                _ => new Color32(120, 166, 76, 165)
            };
            layout.PlayerDot.anchoredPosition = MapPoint(sim.Player);
            layout.DogDot.anchoredPosition = MapPoint(sim.Dog);
            keyDot.gameObject.SetActive(run.HasHillKey);
            keyDot.localScale = Vector3.one * (1 + .2f * Mathf.Sin(Time.time * 5));
            mineDot.gameObject.SetActive(run.Mine.Discovered || game.ShowMineHint);
            if (mineDot.gameObject.activeSelf)
                mineDot.anchoredPosition = MapPoint(RanchMap.LandCenter(run.Mine.Cell));
            while (sheepDots.Count < run.Flock.Count)
            {
                RectTransform dot = Object.Instantiate(layout.SheepDot, layout.MapTerrain).rectTransform;
                dot.gameObject.SetActive(true);
                dot.SetSiblingIndex(layout.DogDot.GetSiblingIndex());
                sheepDots.Add(dot);
            }
            for (int i = 0; i < sheepDots.Count; i++)
            {
                bool visible = i < run.Flock.Count;
                sheepDots[i].gameObject.SetActive(visible);
                if (visible)
                    sheepDots[i].anchoredPosition = MapPoint(run.Flock[i].Position);
            }
        }

        static string TaskProgress(RanchSession run)
        {
            if (run.HasHillKey && run.Phase == DayPhase.Morning) return "山坡钥匙  × 1";
            if (run.Phase == DayPhase.Morning && run.HillUnlocked)
            {
                var (river, hill) = run.PastureGrassPercentages();
                return $"草量  河边 {river}% · 山坡 {hill}%";
            }

            return run.Phase switch
            {
                DayPhase.Outbound => $"已放牧 {run.GrazedCount} / {run.Flock.Count}",
                DayPhase.Returning => $"已归圈 {run.HomeCount} / {run.Flock.Count}",
                DayPhase.Evening when run.CanPreviewMarketOrder && run.Day == RanchSession.OpeningDays =>
                    $"林姨明日收 {RanchSession.MarketOrderWool} 份羊毛 · {RanchSession.MarketOrderReward} 金币",
                DayPhase.Evening when run.CanPreviewMarketOrder => $"第 {RanchSession.MarketOrderDay} 天可交羊毛订单",
                _ => ""
            };
        }

        static string EveningObjective(RanchSession run, RanchConfig config)
        {
            if (run.Crop == CropStage.Ready && (!run.Harvested || run.CropReadyDay > 0))
                return $"{run.CropName}可以收割，靠近后按 E。";
            if (run.CanReviewOpening)
                return "可以逛集市，也可以查看三日结算。";
            foreach (Sheep sheep in run.Flock)
                if (sheep.CanShear(config))
                    return "有成年羊的羊毛长齐了，靠近后按 E 剪毛。";
            if (run.CanSowToday && run.Crop == CropStage.Empty && (run.Seeds > 0 || run.CornSeeds > 0))
                return "手里还有种子，可以回庄稼地播种。";
            if (run.Produce > 0 || run.Corn > 0 || run.Wool > 0)
                return "去集市出售收成，也可以留下小麦喂小羊。";
            if (run.Crop == CropStage.Growing)
                return $"{run.CropName}第{run.CropReadyDay}天成熟。\n可以开始下一天";
            return "去集市买种子或小羊，也可以留下金币。";
        }

        void Location(string label, Vector2 world)
        {
            Text text = TextAt(root, label, Center, Center, Vector2.zero, new Vector2(74, 26),
                15, Bright, true, TextAnchor.MiddleCenter);
            text.transform.SetAsFirstSibling();
            locationLabels.Add((text, world));
        }

        public void OpenStory()
        {
            StartModal(Modal.Story, Vector2.zero);
            dialogue.gameObject.SetActive(false);
            overlay.GetComponent<Image>().color = new Color32(20, 28, 24, 20);
            storyScreen.gameObject.SetActive(true);
            UpdateStory(0f);
        }

        public void UpdateStory(float progress)
        {
            storyHeading.color = Color.Lerp(Quiet, Accent, Mathf.Clamp01(progress * 8f));
            storyProgress.sizeDelta = new Vector2(300f * progress, 3f);
            Set(storyLine, progress < .33f ? "傍晚，林姨收起摊子，递给你一把山坡草场的钥匙。" :
                progress < .69f ? $"林姨：{RanchMerchantDialogue.Text(MerchantLine.HillStory)}" :
                "获得山坡钥匙 · 明早过桥向东北走，到山坡门按 E 开锁。");
        }

        public void OpenFeed(bool useFeed = false)
        {
            RanchSession run = game.Sim.Session;
            StartModal(Modal.Feed, new Vector2(630, 470));
            ModalTitle("羊圈食槽", "每只小羊每天可补喂一次。");
            ButtonAt(modalBody, $"小麦 {run.Produce} 株 · 加半天", TopLeft, TopLeft, new Vector2(37, -107),
                new Vector2(270, 36), () => OpenFeed(false), !useFeed, out _);
            ButtonAt(modalBody, $"羊饲料 {run.SheepFeed} 份 · 加一天", TopLeft, TopLeft, new Vector2(322, -107),
                new Vector2(270, 36), () => OpenFeed(true), useFeed, out _);
            int index = 0;
            foreach (Sheep sheep in run.Flock)
            {
                if (sheep.Adult)
                    continue;
                Sheep choice = sheep;
                string blocked = run.FeedBlock(choice, useFeed);
                string state = choice.LastFeedDay == run.Day ? "已喂" : RanchMap.InPen(choice.Position, run.Expanded) ?
                    $"成长 {choice.Growth:0.#}/{game.Sim.Config.lambDays}" : "还没回圈";
                Button button = ButtonAt(modalBody, $"{choice.Name} · {state}", TopLeft, TopLeft,
                    new Vector2(37 + index % 2 * 285, -151 - index / 2 * 46), new Vector2(270, 40),
                    () => game.FeedLamb(choice, useFeed), false, out _);
                button.interactable = blocked == null;
                index++;
            }
            if (index == 0)
                TextAt(modalBody, "羊圈里已经没有需要补食的小羊。", TopLeft, TopLeft, new Vector2(37, -158),
                    new Vector2(530, 30), 17, Quiet);
            ButtonAt(modalBody, "返回牧场", BottomRight, BottomRight, new Vector2(-36, 30), new Vector2(144, 42), Close, true, out _);
        }

        public void Speak(string line, string receipt = "") => marketPanel?.Speak(line, receipt);

        public void OpenMarket()
        {
            StartModal(Modal.Market, new Vector2(1056, 616));
            marketPanel = new RanchMarketPanel(game, modalBody, font, rounded, Close);
        }

        public void OpenSowing()
        {
            StartModal(Modal.Sow, new Vector2(540, 310));
            RanchSession run = game.Sim.Session;
            ModalTitle("播种", $"今天播种，第 {run.Day + game.Sim.Config.cropDays} 天可以收割。");
            ButtonAt(modalBody, $"种小麦   {run.Seeds} 份", TopLeft, TopLeft, new Vector2(37, -130), new Vector2(217, 50),
                () => game.Sow(CropKind.Wheat), true, out _).interactable = run.Seeds > 0;
            ButtonAt(modalBody, $"种玉米   {run.CornSeeds} 份", TopRight, TopRight, new Vector2(-37, -130), new Vector2(217, 50),
                () => game.Sow(CropKind.Corn), false, out _).interactable = run.CornSeeds > 0;
            ButtonAt(modalBody, "返回", BottomRight, BottomRight, new Vector2(-37, 35), new Vector2(135, 44), Close, false, out _);
        }

        internal void OpenFinalPreview(RanchPendingWork pending, RanchScore score)
        {
            StartModal(Modal.FinalPreview, new Vector2(736, 505));
            ModalTitle("十日结算预览", "每枚金币计 1 分，库存和牧场资产按市价计分。");
            RectTransform value = RanchUi.Paint(modalBody, "当前估值", RanchUi.Left, new Vector2(37, -126), new Vector2(662, 93), RanchUi.Ink);
            RanchUi.Text(value, font, "当前估值", new Vector2(23, -11), new Vector2(248, 41), 23, RanchUi.Soft, true);
            RanchUi.Text(value, font, $"金币 {score.Coins:N0} 分 · 其余资产 {score.Total - score.Coins:N0} 分",
                new Vector2(23, -52), new Vector2(330, 26), 16, RanchUi.Cream);
            RanchUi.Text(value, font, $"{score.Total:N0} 分", new Vector2(307, -8), new Vector2(322, 73), 38, RanchUi.Gold, true, TextAnchor.MiddleRight).verticalOverflow = VerticalWrapMode.Overflow;
            TextAt(modalBody, "售出货物已计入金币。未剪的羊毛和未收的作物须先入库。",
                TopLeft, TopLeft, new Vector2(38, -224), new Vector2(660, 25), 16, Bright);
            TextAt(modalBody, game.Sim.Session.MarketOrderDelivered ? "林姨订单已交付，奖励已计入金币。" : "林姨订单未交付，不扣分。可以返回牧场交付。",
                TopLeft, TopLeft, new Vector2(38, -251), new Vector2(660, 25), 16, Bright);
            DrawPending(pending, new Vector2(37, -291), 662);
            ButtonAt(modalBody, "返回牧场", BottomLeft, BottomLeft, new Vector2(37, 32), new Vector2(182, 48), Close, false, out _);
            ButtonAt(modalBody, "确认结算", BottomRight, BottomRight, new Vector2(-37, 32), new Vector2(194, 48), game.ConfirmSeasonEnd, true, out _);
        }

        void DrawPending(RanchPendingWork pending, Vector2 position, float width)
        {
            if (!pending.Any)
                return;
            RectTransform note = RanchUi.Paint(modalBody, "林姨的提醒", RanchUi.Left, position, new Vector2(width, 100), RanchUi.Ink);
            RanchUi.Text(note, font, "林姨提醒", new Vector2(14, -5), new Vector2(100, 27), 16, RanchUi.Gold, true);
            Text words = RanchUi.Text(note, font, RanchMerchantDialogue.Text(RanchMerchantDialogue.Reminder(pending)),
                new Vector2(14, -30), new Vector2(width - 28, 38), 16, RanchUi.Cream);
            words.verticalOverflow = VerticalWrapMode.Overflow;
            var items = new List<string>();
            if (pending.Shear > 0) items.Add($"待剪 {pending.Shear} 只");
            if (pending.Harvest > 0) items.Add($"待收 {pending.Harvest} 株");
            if (pending.Melons > 0) items.Add($"待收瓜 {pending.Melons} 个");
            if (pending.Grain > 0) items.Add($"待售粮食 {pending.Grain} 株");
            if (pending.Wool > 0) items.Add($"待售羊毛 {pending.Wool} 份");
            RanchUi.Text(note, font, string.Join("  ", items), new Vector2(14, -72),
                new Vector2(width - 28, 24), 15, RanchUi.Soft);
        }

        public void OpenSeasonResult(RanchSession run)
        {
            StartModal(Modal.Result, new Vector2(852, 566));
            RanchScore score = run.FinalScore ?? RanchScore.Calculate(run, game.Sim.Config);
            ModalTitle("十日牧场结算", game.RankRecorded ? "成绩已计入本机排行。" :
                run.Day == RanchSession.FinalDay ? "成绩暂未写入本机排行。" : "可以查看本季资产估值。");
            RanchUi.Text(modalBody, font, $"{score.Total:N0} 分", new Vector2(490, -22), new Vector2(326, 84), 43, RanchUi.Gold, true, TextAnchor.MiddleRight).verticalOverflow = VerticalWrapMode.Overflow;
            (string label, long value)[] stats =
            {
                ("金币", score.Coins), ("羊群", score.Sheep), ("羊毛", score.Wool), ("小麦", score.Wheat),
                ("玉米与瓜果", score.Corn + score.Melons), ("种子、木材与黄金", score.Seeds + score.Wood + score.Gold), ("牧犬", score.Dogs), ("羊圈扩建", score.Pen)
            };
            for (int i = 0; i < stats.Length; i++)
            {
                float x = 37 + i % 2 * 397;
                float y = -130 - i / 2 * 63;
                RectTransform row = RanchUi.Paint(modalBody, "计分明细", RanchUi.Left, new Vector2(x, y), new Vector2(381, 54), RanchUi.Ink);
                RanchUi.Text(row, font, stats[i].label, new Vector2(17, -8), new Vector2(173, 39), 19, RanchUi.Soft);
                RanchUi.Text(row, font, $"{stats[i].value:N0} 分", new Vector2(190, -8), new Vector2(174, 39), 20, RanchUi.Gold, true, TextAnchor.MiddleRight);
            }
            RanchUi.Text(modalBody, font, $"归圈 {run.CompletedRoundTrips} 次   ·   养大 {run.MaturedLambCount} 只小羊   ·   林姨订单{(run.MarketOrderDelivered ? "已交付" : "未交付（不扣分）")}",
                new Vector2(39, -408), new Vector2(774, 34), 17, RanchUi.Soft);
            RanchUi.Text(modalBody, font, "每枚金币计 1 分。已售货物算入金币，库存和牧场资产按市价计分。",
                new Vector2(39, -444), new Vector2(774, 29), 16, RanchUi.Soft);
            ButtonAt(modalBody, "再开一季", BottomLeft, BottomLeft, new Vector2(37, 35), new Vector2(148, 48), game.Restart, false, out _);
            ButtonAt(modalBody, "背包", BottomLeft, BottomLeft, new Vector2(200, 35), new Vector2(108, 48), OpenInventory, false, out _);
            ButtonAt(modalBody, "成绩排行", BottomLeft, BottomLeft, new Vector2(328, 35), new Vector2(164, 48), OpenRanking, false, out _);
            ButtonAt(modalBody, "保存并返回主菜单", BottomRight, BottomRight, new Vector2(-37, 35), new Vector2(213, 48), game.SaveAndExit, true, out _);
        }

        public void OpenRanking()
        {
            panelParent = ActiveModal;
            StartModal(Modal.Ranking, new Vector2(916, 572));
            RanchRankingPanel.Build(modalBody, font, game.ScoreBook, game.Sim.Session.SeasonId, BackFromPanel);
        }

        public void OpenPause()
        {
            StartModal(Modal.Pause, new Vector2(504, 345));
            ModalTitle("暂停", "牧场会等你回来。");
            ButtonAt(modalBody, "继续经营", TopLeft, TopLeft, new Vector2(37, -126), new Vector2(208, 46), Close, true, out _);
            ButtonAt(modalBody, "背包", TopRight, TopRight, new Vector2(-37, -126), new Vector2(206, 46), OpenInventory, false, out _);
            ButtonAt(modalBody, "玩法说明", TopLeft, TopLeft, new Vector2(37, -184), new Vector2(208, 46), OpenGuide, false, out _);
            ButtonAt(modalBody, "重新开始", TopRight, TopRight, new Vector2(-37, -184), new Vector2(206, 46), game.Restart, false, out _);
            ButtonAt(modalBody, "保存并返回主菜单", Bottom, Bottom, new Vector2(0, 34), new Vector2(430, 47), game.SaveAndExit, false, out _);
        }

        public void OpenInventory()
        {
            panelParent = ActiveModal;
            ShowInventory(RanchInventoryPanel.Tab.Flock);
        }

        void ShowInventory(RanchInventoryPanel.Tab tab)
        {
            StartModal(Modal.Inventory, new Vector2(916, 572));
            RanchSession run = game.Sim.Session;
            game.Notices.Update(run);
            RanchInventoryPanel.Build(modalBody, font, run.Capture(), game.Sim.Config, BackFromPanel, game.Notices, rounded, tab,
                id => OpenAnimalName(run.PurchasedSheepName(id), name => run.TryRenameSheep(id, name), RanchInventoryPanel.Tab.Flock),
                breed => OpenAnimalName(run.DogName(breed), name => run.TryRenameDog(breed, name), RanchInventoryPanel.Tab.Dogs));
        }

        public void CancelAnimalName() => ShowInventory(nameReturnTab);

        void OpenAnimalName(string currentName, System.Func<string, bool> rename, RanchInventoryPanel.Tab tab)
        {
            nameReturnTab = tab;
            StartModal(Modal.AnimalName, new Vector2(504, 305));
            ModalTitle("动物改名", $"最多 {RanchSession.AnimalNameLimit} 字，可用中英文、数字和空格。");
            RectTransform box = RanchUi.Paint(modalBody, "名字输入框", TopLeft, new Vector2(37, -123), new Vector2(430, 52), Ink, true);
            var input = box.gameObject.AddComponent<InputField>();
            input.targetGraphic = box.GetComponent<Image>();
            input.textComponent = RanchUi.Text(box, font, "", new Vector2(13, 0), new Vector2(403, 52), 22, Bright);
            input.textComponent.supportRichText = false;
            input.characterLimit = RanchSession.AnimalNameLimit;
            input.text = currentName;
            Text feedback = RanchUi.Text(modalBody, font, "", new Vector2(38, -185), new Vector2(425, 30), 16, Accent);
            ButtonAt(modalBody, "取消", BottomLeft, BottomLeft, new Vector2(37, 33), new Vector2(139, 45), CancelAnimalName, false, out _);
            ButtonAt(modalBody, "确认改名", BottomRight, BottomRight, new Vector2(-37, 33), new Vector2(161, 45), Confirm, true, out _);
            input.onSubmit.AddListener(_ => Confirm());
            input.ActivateInputField();

            void Confirm()
            {
                if (rename(input.text))
                    ShowInventory(tab);
                else
                {
                    feedback.text = "请输入有效的名字。";
                    input.ActivateInputField();
                }
            }
        }

        public void OpenGuide()
        {
            panelParent = ActiveModal;
            StartModal(Modal.Guide, new Vector2(625, 565));
            ModalTitle("玩法说明", "羊群开始吃草后，可以照料田地或逛集市。");
            string[] notes =
            {
                "WASD 移动，E 互动，晚上靠近羊圈门按 G 开侧闩。",
                "左键派牧犬，R 召回，H 赶羊和收牧，F 对话。",
                "左键点田边可让牧犬守田，提前拦住跑偏的羊。",
                $"第 {RanchSession.MarketOrderDay} 天起交 {RanchSession.MarketOrderWool} 份羊毛得 {RanchSession.MarketOrderReward} 金币，未交付不扣分。",
                $"食槽补喂需要 {RanchSession.FeedWheatCost} 株小麦，小羊长大进度加半天。",
                "三日结算领钥匙，过桥往东北走，到山坡门按 E 开锁。",
                "C 骑车进城，E 摆摊。菜市场凌晨 1 至 4 点进货。",
                "B 打开背包，Esc 暂停，可以保存后回到开始界面。"
            };
            for (int i = 0; i < notes.Length; i++)
                TextAt(modalBody, notes[i], TopLeft, TopLeft, new Vector2(38, -124 - i * 43), new Vector2(522, 30), 17, Bright);
            ButtonAt(modalBody, "返回", BottomRight, BottomRight, new Vector2(-37, 32), new Vector2(150, 44), BackFromPanel, true, out _);
        }

        public void BackFromPanel()
        {
            if (panelParent == Modal.Result)
                OpenSeasonResult(game.Sim.Session);
            else if (panelParent == Modal.Pause)
                OpenPause();
            else
                Close();
        }

        internal void OpenSummary(RanchSession run, RanchPendingWork pending)
        {
            StartModal(Modal.Summary, new Vector2(585, 600));
            ModalTitle("三日牧场记录", $"剩余金币 {run.Coins}   ·   羊群 {run.Flock.Count} / {run.Capacity} 只");
            TextAt(modalBody, $"库存   羊毛 {run.Wool}    小麦 {run.Produce}    种子 {run.Seeds}",
                TopLeft, TopLeft, new Vector2(38, -103), new Vector2(510, 25), 16, Quiet);
            (string label, bool completed)[] goals =
            {
                ($"完成 {run.CompletedRoundTrips} / {RanchSession.OpeningDays} 天放牧往返",
                    run.CompletedRoundTrips == RanchSession.OpeningDays), ("用牧犬接回掉队的羊", run.RecoveredStray),
                ("剪一次羊毛", run.Sheared), ("收割一次庄稼", run.Harvested),
                ("完成一笔出售", run.Sold), ("收获补种的庄稼，或带新小羊放牧", run.Reinvested),
                (run.MaturedLambCount > 0 ? $"养大 {run.MaturedLambCount} 只小羊" : "养大一只小羊", run.MaturedLambCount > 0)
            };
            for (int i = 0; i < goals.Length; i++)
            {
                var (label, complete) = goals[i];
                Vector2 at = new(37, -150 - i * 37);
                ImageAt(modalBody, "任务状态", TopLeft, TopLeft, at, new Vector2(24, 23), complete ? Accent : Green, true, false);
                TextAt(modalBody, complete ? "完" : "·", TopLeft, TopLeft, at, new Vector2(24, 23), 13, complete ? Ink : Bright, true, TextAnchor.MiddleCenter);
                TextAt(modalBody, label, TopLeft, TopLeft, at + new Vector2(39, 0), new Vector2(435, 25), 19, complete ? Bright : Quiet);
            }
            DrawPending(pending, new Vector2(37, -416), 511);
            ButtonAt(modalBody, "返回牧场", BottomLeft, BottomLeft, new Vector2(37, 32), new Vector2(152, 47), Close, false, out _);
            ButtonAt(modalBody, "再玩一次", Bottom, Bottom, new Vector2(0, 32), new Vector2(118, 47), game.Restart, false, out _);
            ButtonAt(modalBody, "向林姨领钥匙", BottomRight, BottomRight, new Vector2(-37, 32), new Vector2(174, 47),
                game.ContinueAfterSummary, true, out _);
        }

        void StartModal(Modal modal, Vector2 size)
        {
            game.StopDialogue();
            marketPanel = null;
            if (modalBody != null)
            {
                modalBody.gameObject.SetActive(false);
                Object.Destroy(modalBody.gameObject);
            }
            dialogue.sizeDelta = size;
            dialogue.gameObject.SetActive(true);
            storyScreen.gameObject.SetActive(false);
            overlay.GetComponent<Image>().color = new Color32(28, 43, 36, 180);
            modalBody = RectAt(dialogue, modal.ToString(), BottomLeft, BottomLeft, Vector2.zero, Vector2.zero);
            modalBody.anchorMax = Vector2.one;
            modalBody.offsetMin = modalBody.offsetMax = Vector2.zero;
            ActiveModal = modal;
            overlay.gameObject.SetActive(true);
            layout.Gameplay.SetActive(false);
            toastBox.gameObject.SetActive(false);
        }

        void ModalTitle(string heading, string subtitle)
        {
            TextAt(modalBody, heading, TopLeft, TopLeft, new Vector2(37, -22), new Vector2(390, 49), 32, Bright, true);
            TextAt(modalBody, subtitle, TopLeft, TopLeft, new Vector2(38, -74), new Vector2(520, 28), 17, Quiet);
        }

        public void Close()
        {
            if (ActiveModal is Modal.Market or Modal.Story or Modal.Summary or Modal.FinalPreview)
                game.StopDialogue();
            ActiveModal = Modal.None;
            marketPanel = null;
            overlay.gameObject.SetActive(false);
            layout.Gameplay.SetActive(true);
        }

        RectTransform HudCard(string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            RectTransform rect = ImageAt(root, name, anchor, pivot, position, size, Color.white, false, false);
            Image image = rect.GetComponent<Image>();
            image.sprite = layout.PanelFrame;
            image.type = Image.Type.Sliced;
            return rect;
        }

        RectTransform Card(RectTransform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            RectTransform outer = ImageAt(parent, name, anchor, pivot, position, size, Edge, true, true);
            RectTransform inner = ImageAt(outer, "底色", BottomLeft, BottomLeft, Vector2.zero, Vector2.zero, Panel, true, false);
            inner.anchorMax = Vector2.one;
            inner.offsetMin = new Vector2(1, 2);
            inner.offsetMax = new Vector2(-1, -1);
            return outer;
        }

        static RectTransform RectAt(RectTransform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        RectTransform ImageAt(RectTransform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
            Color32 color, bool sliced, bool target)
        {
            RectTransform rect = RectAt(parent, name, anchor, pivot, position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            if (sliced)
            {
                image.sprite = rounded;
                image.type = Image.Type.Sliced;
            }
            image.color = color;
            image.raycastTarget = target;
            return rect;
        }

        Text TextAt(RectTransform parent, string value, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
            int points, Color32 color, bool bold = false, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            RectTransform rect = RectAt(parent, value.Length > 0 ? value : "文字", anchor, pivot, position, size);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = points;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.text = value;
            return text;
        }

        Button ButtonAt(RectTransform parent, string value, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
            UnityEngine.Events.UnityAction listener, bool accent, out Text text)
        {
            RectTransform rect = ImageAt(parent, value, anchor, pivot, position, size, accent ? Accent : Green, true, true);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1f, 1f, .9f);
            colors.pressedColor = new Color(.79f, .8f, .69f);
            colors.disabledColor = new Color(.67f, .71f, .6f, .65f);
            button.colors = colors;
            button.onClick.AddListener(listener);
            text = TextAt(rect, value, Center, Center, Vector2.zero, size, 17, accent ? Ink : Bright, true, TextAnchor.MiddleCenter);
            return button;
        }

        static Sprite MakeRounded()
        {
            const int size = 24;
            const int radius = 6;
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            Color32[] colors = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - Mathf.Clamp(x, radius, size - radius - 1);
                float dy = y - Mathf.Clamp(y, radius, size - radius - 1);
                float alpha = Mathf.Clamp01(radius + .25f - Mathf.Sqrt(dx * dx + dy * dy));
                colors[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
            texture.SetPixels32(colors);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), Center, 100, 0, SpriteMeshType.FullRect, new Vector4(7, 7, 7, 7));
        }

        static void Set(Text text, string value)
        {
            if (text.text != value)
                text.text = value;
        }
    }
}
