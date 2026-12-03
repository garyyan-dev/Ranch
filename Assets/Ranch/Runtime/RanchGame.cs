using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BorderCollieRanch
{
    public enum RanchSpeaker { Farmer, Merchant, Dog }

    public sealed class RanchGame : MonoBehaviour
    {
        [SerializeField] RanchConfig config;
        [SerializeField] Camera worldCamera;
        [SerializeField] Texture2D terrain;
        [SerializeField] Texture2D eastMeadow;
        [SerializeField] Texture2D sprites;
        [SerializeField] Font chineseFont;
        [SerializeField] RanchHudLayout hudPrefab;
        [SerializeField] Shader spriteShader;

        RanchHud hud;
        RanchWorldView world;
        RanchAudio audioCues;
        RanchHouse house;
        bool houseTransition;
        const string HouseScene = "Assets/Ranch/Scenes/RanchHouse.unity";
        float tickDebt;
        int lastGrazed;
        Sheep nearbySheep;
        Sheep workSheep;
        float workTime;
        float storyTime;
        CropKind sowing;
        bool leaving, storyVoicePlayed;
        int farmerLine, merchantLine, dogLine;
        const float StoryDuration = 12f;
        static readonly MerchantLine[] MerchantGreetings = { MerchantLine.GreetFlock, MerchantLine.RestPasture, MerchantLine.SeedAdvice };
        static readonly FarmerLine[] FarmerGreetings = { FarmerLine.FindFlock, FarmerLine.BringHome, FarmerLine.AskMerchant };
        internal RanchNoticeTree Notices { get; } = new();
        internal RanchScoreBook ScoreBook { get; private set; }
        internal bool RankRecorded { get; private set; }
        public float StoryProgress => hud.ActiveModal == RanchHud.Modal.Story ? Mathf.Clamp01(storyTime / StoryDuration) : -1f;
        public RanchWork Work { get; private set; }
        public float WorkProgress => Work == RanchWork.None ? 0f : Mathf.Clamp01(workTime / (Work switch
        {
            RanchWork.Shear => 1.25f,
            RanchWork.Sow => 1.65f,
            RanchWork.Feed => .9f,
            _ => 1f
        }));
        public Sheep WorkSheep => workSheep;
        public Sprite MerchantPortrait => world.MerchantPortrait;
        public Sprite DogPortrait(DogBreed breed) => world.DogPortrait(breed);
        public Sprite CropPortrait(CropKind crop) => world.CropPortrait(crop);

        enum Interaction { None, House, Open, Close, ServiceGate, SheepStillOut, Shear, FleeceGrowing, Harvest, Plant, Growing, NeedSeed, SeasonTooLate, Feed, Market, MarketClosed }
        public HerdSimulation Sim { get; private set; }
        internal bool LandMode { get; private set; }
        internal LandTool SelectedLandTool { get; private set; }

        void Awake()
        {
            if (!RanchSceneFlow.TakeRanchRequest(out RanchSave save))
            {
                RanchSceneFlow.OpenMenu();
                return;
            }
            world = new RanchWorldView(worldCamera, terrain, eastMeadow, sprites, spriteShader);
            ScoreBook = new RanchScoreBook();
            hud = new RanchHud(this, chineseFont, terrain, eastMeadow, hudPrefab);
            audioCues = new RanchAudio(gameObject);
            Resume(new HerdSimulation(config, save));
            if (Sim.Session.SeasonCompleted)
            {
                ArchiveScore();
                hud.OpenSeasonResult(Sim.Session);
            }
            else if (save?.Indoors == true)
                EnterHouse();
            else if (save != null && Sim.Session.HillUnlocked && !Sim.Session.StageIntroSeen)
                OpenStageStory();
            else
                hud.Notify(save == null ? "左键点田边可派狗守田，按 E 开羊圈门。" : $"已读档，回到第 {Sim.Session.Day} 天。");
        }

        void OnDestroy()
        {
            audioCues?.Dispose();
            hud?.Dispose();
            world?.Dispose();
        }

        void Update()
        {
            if (hud == null || leaving || houseTransition || house != null)
                return;
            Keyboard keyboard = Keyboard.current;
            if (hud.ActiveModal == RanchHud.Modal.Story)
            {
                storyTime += Time.unscaledDeltaTime;
                hud.UpdateStory(StoryProgress);
                if (StoryProgress >= 1f || keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                    FinishStory();
                else if (!storyVoicePlayed && StoryProgress >= .33f)
                {
                    storyVoicePlayed = true;
                    audioCues.PlayMerchant(MerchantLine.HillStory);
                }
                return;
            }
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                switch (hud.ActiveModal)
                {
                    case RanchHud.Modal.None when LandMode: LandMode = false; break;
                    case RanchHud.Modal.None when Work == RanchWork.None: hud.OpenPause(); break;
                    case RanchHud.Modal.Inventory:
                    case RanchHud.Modal.Guide:
                    case RanchHud.Modal.Ranking: hud.BackFromPanel(); break;
                    case RanchHud.Modal.AnimalName: hud.CancelAnimalName(); break;
                    case RanchHud.Modal.Market:
                    case RanchHud.Modal.Sow:
                    case RanchHud.Modal.Feed:
                    case RanchHud.Modal.Summary:
                    case RanchHud.Modal.FinalPreview:
                    case RanchHud.Modal.Pause: hud.Close(); break;
                }
            }
            if (hud.ActiveModal != RanchHud.Modal.None)
            {
                if (hud.ActiveModal is (RanchHud.Modal.Market or RanchHud.Modal.Sow) && Sim.Session.CanTradeWhileGrazing)
                    TickRanch(Vector2.zero);
                return;
            }
            if (keyboard != null && keyboard.mKey.wasPressedThisFrame)
                ToggleLandMode();
            if (keyboard != null && Work == RanchWork.None && keyboard.bKey.wasPressedThisFrame)
            {
                hud.OpenInventory();
                return;
            }

            Vector2 move = Vector2.zero;
            if (keyboard != null)
            {
                if (keyboard.rKey.wasPressedThisFrame)
                    RecallDog();
                if (keyboard.hKey.wasPressedThisFrame)
                    ToggleHerding();
                if (keyboard.fKey.wasPressedThisFrame)
                    Talk();
                if (Work == RanchWork.None)
                {
                    move.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
                        - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
                    move.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f)
                        - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
                    if (keyboard.gKey.wasPressedThisFrame && RanchMap.NearGate(Sim.Player))
                        UseGateShortcut();
                    else if (keyboard.eKey.wasPressedThisFrame)
                        Interact();
                }
            }
            if (hud.ActiveModal != RanchHud.Modal.None || houseTransition)
                return;

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                HandleWorldClick(mouse.position.ReadValue());

            TickRanch(move);
        }

        void HandleWorldClick(Vector2 screenPoint)
        {
            if (hud.BlocksPointer(screenPoint) || !worldCamera.pixelRect.Contains(screenPoint))
                return;
            Vector2 target = worldCamera.ScreenToWorldPoint(screenPoint);
            if (LandMode)
                ApplyLandTool(RanchMap.LandCell(target));
            else if (Sim.SendDog(target))
            {
                audioCues.Command();
                if (RanchMap.NearField(Sim.DogTarget))
                    hud.Notify("牧犬会在田边守候，提前拦住偷吃的羊。");
            }
            else
                hud.Notify(Sim.Session.Energy.Dog(Sim.Session.ActiveDog) < RanchEnergy.SendDogCost
                    ? "牧犬体力不足，回屋休息或喂它。" : "牧犬需要一个能站住的位置。");
        }

        internal void ToggleLandMode()
        {
            if (Work == RanchWork.None && !Sim.Session.SeasonCompleted)
                LandMode = !LandMode;
        }

        internal void SelectLandTool(LandTool tool) => SelectedLandTool = tool;

        string LandTargetBlock(Vector2Int cell)
        {
            if ((RanchMap.LandCenter(cell) - Sim.Player).sqrMagnitude > 3f * 3f)
                return "走近目标格再操作。";
            return Sim.Session.LandBlock(SelectedLandTool, cell);
        }

        void ApplyLandTool(Vector2Int cell)
        {
            if (Work != RanchWork.None)
                return;
            string blocked = LandTargetBlock(cell);
            if (blocked != null)
            {
                hud.Notify(blocked);
                return;
            }
            if (!Sim.Session.TryUseLandTool(SelectedLandTool, cell))
                return;
            if (SelectedLandTool == LandTool.Harvest)
                hud.Notify($"收割完成，背包加入 {RanchLand.CropYield} 株庄稼。");
            audioCues.Work(SelectedLandTool == LandTool.Harvest ? RanchWork.Harvest : RanchWork.Sow);
        }

        void TickRanch(Vector2 move)
        {
            RanchSession run = Sim.Session;
            bool waitingForDog = Sim.AwaitingReturnDog;
            CropRaidStage previousRaid = Sim.RaidStage;
            int growthBefore = run.GrewToday.Count;
            if (Work != RanchWork.None)
            {
                move = Vector2.zero;
                workTime += Time.deltaTime;
                if (WorkProgress >= 1f)
                    CompleteWork();
            }
            tickDebt += Mathf.Min(Time.deltaTime, .1f);
            while (tickDebt >= HerdSimulation.Step)
            {
                Sim.Tick(move, HerdSimulation.Step, workSheep);
                tickDebt -= HerdSimulation.Step;
            }
            if (waitingForDog && run.Phase == DayPhase.Returning)
            {
                hud.Notify("牧犬已就位，羊群开始沿木桥回圈。");
                hud.SayWorld(RanchSpeaker.Dog, "汪！走，回羊圈。");
            }
            else if (waitingForDog && !Sim.AwaitingReturnDog)
                hud.Notify("牧犬没能到达收牧位置。可以重新派它，或手动收牧。");

            if (Sim.RaidStage != previousRaid)
            {
                if (Sim.RaidStage == CropRaidStage.Approaching)
                    audioCues.CropRaidAlert();
                else if (Sim.RaidStage == CropRaidStage.Retreating)
                    audioCues.SheepCall(Sim.CropRaider, Sim.Player, startled: true);
            }

            int grazed = run.GrazedCount;
            if (run.GrewToday.Count > growthBefore)
                hud.ShowGrowth(run.GrewToday, growthBefore, config.lambDays);
            if (grazed > lastGrazed && grazed == run.Flock.Count)
            {
                if (Sim.DogMode == DogMode.Herd && !Sim.AwaitingReturnDog)
                    Sim.RecallDog();
                if (hud.ActiveModal == RanchHud.Modal.None)
                    hud.Notify("羊群都吃饱了。按 H 可以让牧犬收牧。", true);
            }
            if (run.GrewToday.Count > growthBefore || grazed > lastGrazed && grazed == run.Flock.Count)
                audioCues.Reward();
            audioCues.UpdateHerdBark(Sim);
            audioCues.UpdateSheepCalls(Sim);
            lastGrazed = grazed;
        }

        void LateUpdate()
        {
            if (world == null)
                return;
            if (houseTransition || house != null)
            {
                audioCues.SetWeather(Sim.Session.Weather, false);
                return;
            }
            world.Render(Sim, Time.time, Time.deltaTime, Work, WorkProgress, workSheep, StoryProgress);
            Vector2? mouse = Mouse.current?.position.ReadValue();
            if (LandMode && mouse.HasValue && hud.ActiveModal == RanchHud.Modal.None &&
                worldCamera.pixelRect.Contains(mouse.Value) && !hud.BlocksPointer(mouse.Value))
            {
                Vector2Int cell = RanchMap.LandCell(worldCamera.ScreenToWorldPoint(mouse.Value));
                world.ShowLandPreview(cell, Work == RanchWork.None && LandTargetBlock(cell) == null);
            }
            else
                world.ShowLandPreview(null, false);
            audioCues.SetWeather(Sim.Session.Weather, !leaving);
            hud.Refresh(Sim, worldCamera, Work == RanchWork.None ? Prompt(FindInteraction()) : null);
        }

        Interaction FindInteraction()
        {
            RanchSession run = Sim.Session;
            Vector2 position = Sim.Player;
            nearbySheep = null;
            if (RanchMap.NearHouse(position))
                return Interaction.House;
            if (RanchMap.NearGate(position))
            {
                if (run.Phase == DayPhase.Morning)
                    return Interaction.Open;
                if (run.Phase == DayPhase.Returning)
                    return run.HomeCount == run.Flock.Count ? Interaction.Close : Interaction.SheepStillOut;
            }

            if (RanchMap.InPen(position, run.Expanded) && Vector2.Distance(position, RanchMap.Trough) < 1.4f)
                return Interaction.Feed;

            if (run.Phase == DayPhase.Evening)
            {
                float closest = 1.9f * 1.9f;
                Sheep growing = null;
                float growingDistance = closest;
                foreach (Sheep sheep in run.Flock)
                {
                    float distance = (sheep.Position - position).sqrMagnitude;
                    if (sheep.CanShear(config) && distance < closest)
                    {
                        closest = distance;
                        nearbySheep = sheep;
                    }
                    else if (sheep.Adult && distance < growingDistance)
                    {
                        growingDistance = distance;
                        growing = sheep;
                    }
                }
                if (nearbySheep != null && RanchMap.InPen(position, run.Expanded))
                    return Interaction.Shear;
                if (RanchMap.NearGate(position))
                    return Interaction.ServiceGate;
                if (growing != null && RanchMap.InPen(position, run.Expanded))
                {
                    nearbySheep = growing;
                    return Interaction.FleeceGrowing;
                }
            }

            Vector2 plotEdge = RanchMap.Field.ClosestPoint(position);
            if (Vector2.Distance(position, plotEdge) < 1.1f)
                return run.Crop switch
                {
                    CropStage.Ready => Interaction.Harvest,
                    CropStage.Growing => Interaction.Growing,
                    _ when !run.CanSowToday => Interaction.SeasonTooLate,
                    _ => run.Seeds > 0 || run.CornSeeds > 0 ? Interaction.Plant : Interaction.NeedSeed
                };

            if (Vector2.Distance(position, RanchMap.Market) < 1.9f)
                return run.MarketOpen ? Interaction.Market : Interaction.MarketClosed;
            return Interaction.None;
        }

        string Prompt(Interaction interaction) => interaction switch
        {
            Interaction.House => "进入房屋 · 休息和用餐",
            Interaction.Open => "打开羊圈",
            Interaction.Close => "关闭羊圈",
            Interaction.ServiceGate => Sim.Session.ServiceGateOpen ? "关侧闩 · G / E" : "开侧闩 · G / E",
            Interaction.Feed => "食槽 · 喂小羊",
            Interaction.SheepStillOut => "还有羊没回家",
            Interaction.Shear => $"给{nearbySheep.Name}剪毛",
            Interaction.FleeceGrowing => $"查看{nearbySheep.Name}的羊毛",
            Interaction.Harvest => $"收割{Sim.Session.CropName} · {Sim.Session.CropPlantsRemaining} 株",
            Interaction.Plant => "播种",
            Interaction.Growing => $"查看{Sim.Session.CropName}",
            Interaction.NeedSeed => "查看庄稼地",
            Interaction.SeasonTooLate => "查看庄稼地",
            Interaction.Market => "和林姨交易",
            Interaction.MarketClosed => "和林姨交谈",
            _ => null
        };

        void Interact()
        {
            RanchSession run = Sim.Session;
            switch (FindInteraction())
            {
                case Interaction.House:
                    EnterHouse();
                    break;
                case Interaction.Open:
                    run.OpenGate();
                    audioCues.Wood();
                    hud.Notify("从羊群西侧靠近，把它们往小路赶。");
                    SpeakFarmer(FarmerLine.LeadOut);
                    break;
                case Interaction.Close:
                    run.CloseGate();
                    audioCues.Wood();
                    hud.Notify($"第 {run.Day} 天放牧完成，羊群已全部归圈。");
                    break;
                case Interaction.ServiceGate:
                    UseGateShortcut();
                    break;
                case Interaction.Feed:
                    hud.OpenFeed();
                    break;
                case Interaction.SheepStillOut:
                    hud.Notify($"还有 {run.Flock.Count - run.HomeCount} 只羊在外面。");
                    break;
                case Interaction.Shear:
                    BeginWork(RanchWork.Shear, nearbySheep);
                    break;
                case Interaction.FleeceGrowing:
                    hud.Notify($"{nearbySheep.Name}的羊毛长了 {nearbySheep.WoolDays}/{config.woolDays} 天。 ");
                    break;
                case Interaction.Harvest:
                    BeginWork(RanchWork.Harvest);
                    break;
                case Interaction.Plant:
                    if (run.Seeds > 0 && run.CornSeeds > 0)
                        hud.OpenSowing();
                    else
                        Sow(run.Seeds > 0 ? CropKind.Wheat : CropKind.Corn);
                    break;
                case Interaction.Growing:
                    hud.Notify($"{run.CropName}正在生长，第 {run.CropReadyDay} 天可以收割。");
                    break;
                case Interaction.NeedSeed:
                    hud.Notify("庄稼地空了。可以去集市买小麦种或玉米种。");
                    break;
                case Interaction.SeasonTooLate:
                    hud.Notify("本季剩余天数不足，庄稼来不及成熟。 ");
                    break;
                case Interaction.Market:
                    TryOpenMarket();
                    break;
                case Interaction.MarketClosed:
                    hud.Notify("羊开始吃草后，或收牧关门后，可以和林姨交易。");
                    break;
            }
        }

        public void Sow(CropKind crop)
        {
            if (Work != RanchWork.None || Sim.Session.Crop != CropStage.Empty || !Sim.Session.CanSowToday)
                return;
            hud.Close();
            sowing = crop;
            if (BeginWork(RanchWork.Sow))
                SpeakFarmer(FarmerLine.Sow);
        }

        void EnterHouse()
        {
            if (houseTransition || house != null || Work != RanchWork.None || leaving)
                return;
            houseTransition = true;
            LandMode = false;
            StartCoroutine(LoadHouse());
        }

        IEnumerator LoadHouse()
        {
            int index = SceneUtility.GetBuildIndexByScenePath(HouseScene);
            if (index >= 0)
            {
                yield return SceneManager.LoadSceneAsync(index, LoadSceneMode.Additive);
                Scene scene = SceneManager.GetSceneByBuildIndex(index);
                foreach (GameObject sceneRoot in scene.GetRootGameObjects())
                    if (sceneRoot.TryGetComponent(out house))
                        break;

                if (house != null)
                {
                    StopDialogue();
                    SceneManager.SetActiveScene(scene);
                    worldCamera.enabled = false;
                    world.SetVisible(false);
                    hud.SetVisible(false);
                    house.Initialize(this, chineseFont, world);
                    audioCues.Wood();
                }
                else if (scene.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(scene);
            }
            if (house == null)
                hud.Notify("房屋暂时无法进入。");
            houseTransition = false;
        }

        internal void LeaveHouse()
        {
            if (houseTransition || house == null || leaving)
                return;
            houseTransition = true;
            StartCoroutine(UnloadHouse());
        }

        IEnumerator UnloadHouse()
        {
            Scene scene = house.gameObject.scene;
            SceneManager.SetActiveScene(gameObject.scene);
            yield return SceneManager.UnloadSceneAsync(scene);
            house = null;
            Sim.ReturnFromHouse();
            world.ResetCamera(Sim.Player);
            tickDebt = 0f;
            world.SetVisible(true);
            worldCamera.enabled = true;
            hud.SetVisible(true);
            audioCues.Wood();
            houseTransition = false;
        }

        void Talk()
        {
            if ((Sim.Player - RanchMap.Market).sqrMagnitude < 2.1f * 2.1f)
                SpeakMerchant(MerchantGreetings[merchantLine++ % MerchantGreetings.Length]);
            else if ((Sim.Player - Sim.Dog).sqrMagnitude < 2.3f * 2.3f)
            {
                StopDialogue();
                string[] lines = { "汪！我准备好了。", "汪汪！我会盯住掉队的那只。", "呜……歇一会儿再出发？" };
                hud.SayWorld(RanchSpeaker.Dog, lines[dogLine++ % lines.Length]);
            }
            else
                SpeakFarmer(FarmerGreetings[farmerLine++ % FarmerGreetings.Length]);
        }

        public void TryOpenMarket()
        {
            if (hud.ActiveModal != RanchHud.Modal.None || Work != RanchWork.None)
                return;
            if (Sim.AwaitingReturnDog)
            {
                hud.Notify("牧犬正在准备收牧。羊群归圈后可以继续交易。");
                return;
            }
            if (!Sim.Session.MarketOpen)
            {
                hud.Notify("羊开始吃草后，或收牧关门后，集市开放。");
                return;
            }
            Notices.Update(Sim.Session);
            hud.OpenMarket();
            SpeakMerchant(MerchantLine.Welcome);
        }

        void SpeakFarmer(FarmerLine line)
        {
            float duration = audioCues.PlayFarmer(line);
            hud.SayWorld(RanchSpeaker.Farmer, RanchMerchantDialogue.Text(line), Mathf.Max(3.7f, duration + .3f));
        }

        void SpeakMerchant(MerchantLine line, string receipt = "")
        {
            string subtitle = RanchMerchantDialogue.Text(line);
            float duration = audioCues.PlayMerchant(line);
            if (hud.ActiveModal == RanchHud.Modal.Market)
                hud.Speak(subtitle, receipt);
            else
                hud.SayWorld(RanchSpeaker.Merchant, subtitle, Mathf.Max(3.7f, duration + .3f));
        }

        internal void StopDialogue() => audioCues.StopDialogue();

        void UseGateShortcut()
        {
            RanchSession run = Sim.Session;
            if (run.ToggleServiceGate())
            {
                audioCues.Wood();
                hud.Notify(run.ServiceGateOpen ? "侧闩已打开，牧羊人和牧犬可以通行。" : "侧闩已关上。");
            }
            else if (run.Phase is DayPhase.Morning or DayPhase.Returning)
                Interact();
        }

        public void FeedLamb(Sheep sheep)
        {
            string blocked = Sim.Session.FeedBlock(sheep);
            if (blocked != null)
            {
                hud.Notify(blocked);
                return;
            }
            hud.Close();
            BeginWork(RanchWork.Feed, sheep);
        }

        bool BeginWork(RanchWork work, Sheep sheep = null)
        {
            if (!Sim.Session.Energy.CanWork(work))
            {
                hud.Notify("体力不足，回屋休息或吃饭。");
                return false;
            }
            Work = work;
            if (sheep != null)
                sheep.Eating = work == RanchWork.Feed;
            workSheep = sheep;
            workTime = 0f;
            tickDebt = 0f;
            audioCues.Work(work);
            return true;
        }

        void CompleteWork()
        {
            RanchSession run = Sim.Session;
            if (Work == RanchWork.Shear && run.TryShear(workSheep))
            {
                hud.Notify($"收起{workSheep.Name}的羊毛，背包加入 1 份。");
                audioCues.Reward();
            }
            else if (Work == RanchWork.Harvest)
            {
                int harvested = run.CropPlantsRemaining;
                if (run.Crop == CropStage.Ready && run.TryFarm())
                {
                    hud.Notify($"收割 {harvested} 株{run.CropName}，已放进背包。");
                    audioCues.Reward();
                }
            }
            else if (Work == RanchWork.Sow && run.TrySow(sowing))
            {
                hud.Notify($"播种完成，第 {run.CropReadyDay} 天可以收割。");
                audioCues.Reward();
            }
            else if (Work == RanchWork.Feed && run.TryFeed(workSheep))
                hud.Notify($"{workSheep.Name}吃了 {RanchSession.FeedWheatCost} 株小麦，成长增加半天。", true);
            if (workSheep != null)
                workSheep.Eating = false;
            Work = RanchWork.None;
            workSheep = null;
        }

        public void RecallDog()
        {
            Sim.RecallDog();
            audioCues.Whistle();
        }

        public void ToggleHerding()
        {
            if (hud.ActiveModal != RanchHud.Modal.None)
                return;
            if (Sim.AwaitingReturnDog)
            {
                Sim.RecallDog();
                audioCues.Whistle();
                hud.Notify("已取消一键收牧，牧犬回到你身边。");
                return;
            }
            if (Sim.Session.CanStartReturn)
            {
                if (Sim.StartGuidedReturn())
                {
                    audioCues.Whistle();
                    hud.Notify(Sim.AwaitingReturnDog ? "牧犬正绕到羊群后方，羊群将在原地等候。" : "羊已回齐，回羊圈门口关门。");
                }
                else
                    hud.Notify(Sim.Session.Energy.Dog(Sim.Session.ActiveDog) < RanchEnergy.ReturnCost
                        ? "牧犬体力不足。可以手动收牧，或回屋恢复。" : "牧犬暂时找不到收牧位置，你也可以手动收牧。");
                return;
            }
            if (!Sim.ToggleHerding())
            {
                hud.Notify("牧犬体力不足，回屋休息或喂它。");
                return;
            }
            audioCues.Whistle();
            if (Sim.DogMode == DogMode.Herd)
                hud.SayWorld(RanchSpeaker.Dog, "汪！我去把它们拢起来。");
            string dog = Sim.Session.DogName(Sim.Session.ActiveDog);
            hud.Notify(Sim.DogMode == DogMode.Herd
                ? $"{dog}开始协助赶羊。按 H 可以停止。" : $"{dog}回到你身边。");
        }

        public void AdvancePhase()
        {
            if (hud.ActiveModal != RanchHud.Modal.None || Work != RanchWork.None || Sim.AwaitingReturnDog)
                return;

            RanchSession run = Sim.Session;
            if (run.StartReturn())
            {
                hud.Notify("从羊群东侧往回赶，过桥后沿小路归圈。");
                audioCues.Wood();
                return;
            }
            if (run.CanReviewOpening)
            {
                var pending = new RanchPendingWork(run, config);
                hud.OpenSummary(run, pending);
                PlayStageReminder(pending);
                return;
            }

            if (run.CanFinishSeason)
            {
                var pending = new RanchPendingWork(run, config, includeSales: false);
                hud.OpenFinalPreview(pending, RanchScore.Calculate(run, config));
                PlayStageReminder(pending);
                return;
            }

            StartNextDay();
        }

        void PlayStageReminder(RanchPendingWork pending)
        {
            if (pending.Any)
                audioCues.PlayMerchant(RanchMerchantDialogue.Reminder(pending));
        }

        public void ConfirmSeasonEnd()
        {
            RanchSession run = Sim.Session;
            if (hud.ActiveModal != RanchHud.Modal.FinalPreview || !run.FinishSeason())
                return;
            Sim.RecallDog();
            ArchiveScore();
            hud.OpenSeasonResult(run);
            audioCues.Reward();
        }

        void ArchiveScore()
        {
            RanchSession run = Sim.Session;
            if (run.Day != RanchSession.FinalDay)
                return;
            RanchScore candidate = run.FinalScore ?? RanchScore.Calculate(run, config);
            RankRecorded = ScoreBook.TryRecord(candidate, out RanchScore recorded);
            run.FinalScore = recorded;
        }

        public void SwitchGrazingGround()
        {
            if (hud.ActiveModal != RanchHud.Modal.None || !Sim.Session.ToggleGrazingGround())
                return;
            hud.Notify(Sim.Session.GrazingOnHill ? "目的地改为北侧山坡。按 H 可以请牧犬带队。" :
                "目的地改为河边草原。按 H 可以请牧犬带队。");
        }

        public void ContinueAfterSummary()
        {
            if (hud.ActiveModal != RanchHud.Modal.Summary || !Sim.Session.CanReviewOpening)
                return;
            OpenStageStory();
        }

        void OpenStageStory()
        {
            storyTime = 0f;
            storyVoicePlayed = false;
            hud.OpenStory();
            audioCues.Reward();
        }

        public void FinishStory()
        {
            if (hud.ActiveModal != RanchHud.Modal.Story)
                return;
            if (Sim.Session.CanReviewOpening)
                StartNextDay();
            else
            {
                hud.Close();
                world.ResetCamera(Sim.Player);
                hud.Notify("山坡草场已开放。晚上可以向林姨交付羊毛订单。", true);
            }
            Sim.Session.MarkStageIntroSeen();
        }

        void StartNextDay()
        {
            RanchSession run = Sim.Session;
            if (!run.EndDay())
                return;

            hud.Close();
            Sim.ResetPositions();
            world.ResetCamera(Sim.Player);
            tickDebt = 0;
            lastGrazed = 0;
            string morning = run.Day == RanchSession.OpeningDays + 1
                ? "山坡草场已开放。晚上可以向林姨交付羊毛订单。" : $"第 {run.Day} 天开始了。";
            if (run.LambsArrivedToday > 0)
                morning += $" 带昨晚买的 {run.LambsArrivedToday} 只小羊去放牧。";
            if (run.Crop == CropStage.Ready && run.CropReadyDay == run.Day)
                morning += $" {run.CropName}已经成熟。";
            hud.Notify(morning);
            audioCues.Reward();
        }

        public void MakeTrade(Trade trade, Sheep sheep = null, bool confirmedWoolSale = false)
        {
            RanchSession run = Sim.Session;
            string reason = run.TradeBlock(trade, sheep);
            if (reason != null)
            {
                hud.Speak(reason);
                return;
            }
            int wheat = run.Produce;
            int cropPrice = run.CropSalePrice;
            int corn = run.Corn;
            int cornPrice = run.CornSalePrice;
            if (!run.TryTrade(trade, sheep, confirmedWoolSale))
                return;
            (MerchantLine line, string receipt) = trade switch
            {
                Trade.SellWool => (MerchantLine.SellWool, $"羊毛 1 份  ·  +{config.woolPrice} 金币"),
                Trade.SellCrop => (MerchantLine.SellWheat, $"小麦 {wheat} 株  ·  +{cropPrice} 金币"),
                Trade.SellCorn => (MerchantLine.SellCorn, $"玉米 {corn} 株  ·  +{cornPrice} 金币"),
                Trade.SellAdult => (MerchantLine.SellSheep, $"{sheep.Name}  ·  +{config.adultPrice} 金币"),
                Trade.BuySeed => (MerchantLine.BuyWheatSeed, $"小麦种子 1 份  ·  −{config.seedPrice} 金币"),
                Trade.BuyCornSeed => (MerchantLine.BuyCornSeed, $"玉米种子 1 份  ·  −{config.cornSeedPrice} 金币"),
                Trade.BuyMeal => (MerchantLine.Welcome, $"餐食 1 份  ·  −{RanchEnergy.MealPrice} 金币"),
                Trade.BuyDogFood => (MerchantLine.Welcome, $"狗粮 1 份  ·  −{RanchEnergy.DogFoodPrice} 金币"),
                Trade.BuySapling => (MerchantLine.Welcome, $"树苗 1 株  ·  −{RanchLand.TreePrice} 金币"),
                Trade.KeepSeed => (MerchantLine.KeepSeed, $"小麦剩余 {run.Produce} 株  ·  种子 +1"),
                Trade.BuyLamb => (MerchantLine.BuyLamb, $"小羊 1 只  ·  −{config.lambPrice} 金币"),
                _ => (MerchantLine.ExpandPen, $"羊圈可住 {run.Capacity} 只  ·  −{config.expansionPrice} 金币")
            };
            SpeakMerchant(line, receipt);
            audioCues.Reward();
        }

        public void RecruitDog(DogBreed breed)
        {
            RanchSession run = Sim.Session;
            string blocked = run.DogTradeBlock(breed);
            if (blocked != null)
            {
                hud.Speak(blocked);
                return;
            }
            bool owned = run.OwnsDog(breed);
            if (!run.SelectDog(breed))
                return;
            Sim.RecallDog();
            RanchDog dog = RanchDog.For(breed);
            string dogName = run.DogName(breed);
            SpeakMerchant(owned ? MerchantLine.SwitchDog : MerchantLine.RecruitDog,
                owned ? $"{dogName}出勤" : $"{dogName}出勤  ·  −{dog.Price} 金币");
            audioCues.Reward();
        }

        public void DeliverMarketOrder()
        {
            RanchSession run = Sim.Session;
            string blocked = run.MarketOrderBlock();
            if (blocked != null)
            {
                hud.Speak(blocked);
                return;
            }
            if (!run.TryDeliverMarketOrder())
                return;
            SpeakMerchant(MerchantLine.OrderDone, $"交付订单  ·  +{RanchSession.MarketOrderReward} 金币");
            audioCues.Reward();
        }

        public void Restart()
        {
            Resume(new HerdSimulation(config));
            hud.Notify("左键点田边可派狗守田，按 E 开羊圈门。");
        }

        void Resume(HerdSimulation simulation)
        {
            Sim = simulation;
            LandMode = false;
            SelectedLandTool = LandTool.Till;
            RankRecorded = false;
            Work = RanchWork.None;
            workSheep = null;
            world.ResetCamera(Sim.Player);
            lastGrazed = Sim.Session.GrazedCount;
            tickDebt = 0f;
            hud.Close();
        }

        public void SaveAndExit()
        {
            if (Work != RanchWork.None || leaving || houseTransition)
                return;
            if (Sim.Session.SeasonCompleted && !RankRecorded)
                ArchiveScore();
            RanchSave save = Sim.Capture();
            save.Indoors = house != null;
            if (!save.TryWrite())
            {
                if (house != null)
                    house.ShowMessage("保存失败，请重试。");
                else
                    hud.Notify("保存失败，牧场仍在运行。");
                return;
            }
            leaving = true;
            hud.Notify("牧场已保存，正在返回主菜单。 ");
            RanchSceneFlow.OpenMenu();
        }
    }

    static class RectExtensions
    {
        public static Vector2 ClosestPoint(this Rect rect, Vector2 position) =>
            new(Mathf.Clamp(position.x, rect.xMin, rect.xMax), Mathf.Clamp(position.y, rect.yMin, rect.yMax));
    }
}
