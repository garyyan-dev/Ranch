using System.Collections.Generic;
using UnityEngine;

namespace BorderCollieRanch
{
    public enum DayPhase { Morning, Outbound, Returning, Evening, Completed }
    public enum CropStage { Empty, Growing, Ready }
    public enum CropKind { Wheat, Corn }
    public enum Trade { SellWool, SellCrop, SellAdult, BuySeed, BuyLamb, Expand, KeepSeed, BuyCornSeed, SellCorn, BuyMeal, BuyDogFood, BuySapling }
    public enum RanchWeather { Clear, Rain, Wind }
    public enum SheepBreed { Woolly, Leader, BlackHead, BareHead }
    public enum PenIdle { None, Lying, Grooming, Wandering }

    public sealed class Sheep
    {
        public const float MaturityGlowSeconds = 2.1f;
        public readonly int Id;
        public string Name { get; internal set; }
        public SheepBreed Breed => Id switch { 1 => SheepBreed.Leader, 2 => SheepBreed.BlackHead, 3 => SheepBreed.BareHead, _ => SheepBreed.Woolly };
        public bool Adult { get; private set; }
        public int GrowthDays { get; private set; }
        public int FeedGrowth { get; private set; }
        public int LastFeedDay { get; private set; }
        public float Growth => GrowthDays + FeedGrowth * .5f;
        public int WoolDays { get; private set; }
        public bool Shorn { get; private set; }
        public float GrazedSeconds { get; private set; }
        public bool GrazedToday { get; private set; }

        public Vector2 Position;
        public Vector2 Velocity;
        public float Facing = 1f;
        public float DriveTime;
        public float PanicTime;
        public bool Eating;
        public bool Resting;
        public float CropBiteProgress;
        public bool EatingCrop;
        public float MaturityGlow;
        public int GrazingPatch = -1;
        public int GrazingChoices;
        public PenIdle PenPose { get; internal set; }
        internal float PenIdleRemaining;
        internal Vector2 PenDestination;
        internal int PenIdleTurn;

        public Sheep(int id, string name, bool adult, int woolDays)
        {
            Id = id;
            Name = id switch { 1 => "大白", 2 => "黑头", 3 => "秃头", _ => name };
            Adult = adult;
            WoolDays = woolDays;
        }

        public Sheep(SheepSave save) : this(save.Id, save.Name, save.Adult, save.WoolDays)
        {
            GrowthDays = save.GrowthDays;
            FeedGrowth = save.FeedGrowth;
            LastFeedDay = save.LastFeedDay;
            Shorn = save.Shorn;
            GrazingPatch = Mathf.Clamp(save.GrazingPatchNumber, 0, RanchMap.GrassPatchCount) - 1;
            GrazingChoices = save.GrazingChoices;
            GrazedSeconds = save.GrazedSeconds;
            GrazedToday = save.GrazedToday;
            Position = save.Position;
            Velocity = save.Velocity;
            Facing = save.Facing;
            DriveTime = save.DriveTime;
            PanicTime = save.PanicTime;
            CropBiteProgress = save.CropBiteProgress;
        }

        public SheepSave Capture() => new()
        {
            Id = Id, Name = Name, Adult = Adult, WoolDays = WoolDays, GrowthDays = GrowthDays,
            FeedGrowth = FeedGrowth, LastFeedDay = LastFeedDay, Shorn = Shorn,
            GrazingPatchNumber = GrazingPatch + 1, GrazingChoices = GrazingChoices,
            GrazedSeconds = GrazedSeconds, GrazedToday = GrazedToday, Position = Position, Velocity = Velocity,
            Facing = Facing, DriveTime = DriveTime, PanicTime = PanicTime, CropBiteProgress = CropBiteProgress
        };

        public bool CanShear(RanchConfig config) => Adult && WoolDays >= config.woolDays;

        public bool Graze(float seconds, RanchConfig config)
        {
            if (GrazedToday)
                return false;

            GrazedSeconds += seconds;
            if (GrazedSeconds < config.grazingSeconds)
                return false;

            GrazedToday = true;
            if (Adult)
                WoolDays = Mathf.Min(WoolDays + 1, config.woolDays);
            else
            {
                GrowthDays++;
                return CheckMaturity(config);
            }
            return false;
        }

        public bool Feed(int day, RanchConfig config)
        {
            LastFeedDay = day;
            FeedGrowth++;
            return CheckMaturity(config);
        }

        bool CheckMaturity(RanchConfig config)
        {
            if (Growth < config.lambDays)
                return false;
            Adult = true;
            MaturityGlow = MaturityGlowSeconds;
            return true;
        }

        public void Shear()
        {
            WoolDays = 0;
            Shorn = true;
        }

        public void ResetDay(Vector2 position)
        {
            Position = position;
            Velocity = Vector2.zero;
            DriveTime = PanicTime = GrazedSeconds = 0;
            CropBiteProgress = MaturityGlow = 0f;
            GrazingPatch = -1;
            GrazingChoices = 0;
            Eating = Resting = EatingCrop = GrazedToday = false;
            PenPose = PenIdle.None;
            PenIdleRemaining = 0f;
        }
    }

    public sealed class RanchSession
    {
        public const int OpeningDays = 3;
        public const int FinalDay = 10;
        public const int SeedWheatCost = 6;
        public const int FeedWheatCost = 3;
        public const int MarketOrderDay = OpeningDays + 1;
        public const int MarketOrderWool = 2;
        public const int MarketOrderReward = 16;
        public const float GrassPerPatch = 4f;
        internal const int StartingSheepCount = 6;
        internal const int AnimalNameLimit = 8;
        readonly List<Sheep> flock = new();
        readonly List<Sheep> grewToday = new();
        readonly RanchConfig config;
        readonly bool[] cropPlants = new bool[RanchMap.CropPlantCount];
        readonly float[] pastureGrass = new float[RanchMap.GrassPatchCount];
        readonly float[] pastureWear = new float[RanchMap.GrassPatchCount];
        int nextId;
        bool purchaseUsed;
        int lambsBoughtTonight;
        float cropGrowth;

        public int Day { get; private set; } = 1;
        internal RanchEnergy Energy { get; } = new();
        internal RanchLand Land { get; } = new();
        public string SeasonId { get; private set; } = System.Guid.NewGuid().ToString("N");
        public RanchScore FinalScore { get; internal set; }
        public DayPhase Phase { get; private set; } = DayPhase.Morning;
        public bool CanReviewOpening => Day == OpeningDays && Phase == DayPhase.Evening;
        public bool CanPreviewMarketOrder => Day < MarketOrderDay && !MarketOrderDelivered;
        public bool WoolSaleNeedsConfirmation => !MarketOrderDelivered && Wool > 0 && Wool <= MarketOrderWool;
        public bool CanTradeWhileGrazing => Phase == DayPhase.Outbound && flock.Exists(sheep => sheep.GrazedSeconds > 0f);
        public bool MarketOpen => Phase == DayPhase.Evening || CanTradeWhileGrazing;
        public bool CanStartReturn => Phase == DayPhase.Outbound && GrazedCount == flock.Count;
        public bool CanFinishSeason => Day == FinalDay && Phase == DayPhase.Evening && HomeCount == flock.Count;
        public bool SeasonCompleted => Phase == DayPhase.Completed;
        public bool GateOpen => Phase is DayPhase.Outbound or DayPhase.Returning;
        public bool ServiceGateOpen { get; private set; }
        public bool HillUnlocked => Day > OpeningDays;
        public bool GrazingOnHill { get; private set; }
        public bool MarketOrderDelivered { get; private set; }
        public bool StageIntroSeen { get; private set; }
        public IReadOnlyList<Sheep> Flock => flock;
        public IReadOnlyList<Sheep> GrewToday => grewToday;
        public int MaturedLambCount { get; private set; }
        public RanchWeather Weather => (RanchWeather)((Day - 1) % 3);
        public int LambsArrivedToday { get; private set; }
        public int Coins { get; private set; }
        public int Wool { get; private set; }
        public int Produce { get; private set; }
        public int CropSalePrice => SalePrice(Produce, config.cropPrice);
        public int CornSalePrice => SalePrice(Corn, config.cornPrice);
        public int Corn { get; private set; }
        public int CornSeeds { get; private set; }
        public int Seeds { get; private set; }
        public CropKind CropKind { get; private set; }
        public string CropName => CropKind == CropKind.Corn ? "玉米" : "小麦";
        public DogBreed ActiveDog { get; private set; }
        int ownedDogs = 1;
        readonly string[] dogNames = new string[RanchDog.BreedCount];
        public int Capacity => config.startingCapacity + (Expanded ? config.expansionSlots : 0);
        public bool Expanded { get; private set; }
        public CropStage Crop { get; private set; } = CropStage.Ready;
        public bool CanSowToday => !SeasonCompleted && Day + config.cropDays <= FinalDay;
        public int CropPlantsRemaining { get; private set; }
        public int CropReadyDay { get; private set; }
        public float CropGrowth => Crop == CropStage.Ready ? 1f : cropGrowth;
        public int CompletedRoundTrips { get; private set; }
        public bool RecoveredStray { get; private set; }
        public bool Sheared { get; private set; }
        public bool Harvested { get; private set; }
        public bool Sold { get; private set; }
        public bool Reinvested => purchaseUsed;
        public int GrazedCount
        {
            get
            {
                int count = 0;
                foreach (Sheep sheep in flock)
                    if (sheep.GrazedToday) count++;
                return count;
            }
        }

        public int HomeCount
        {
            get
            {
                int count = 0;
                foreach (Sheep sheep in flock)
                    if (RanchMap.InPen(sheep.Position, Expanded)) count++;
                return count;
            }
        }

        public RanchSession(RanchConfig config, RanchSessionSave save = null)
        {
            this.config = config;
            if (save != null)
            {
                Restore(save);
                return;
            }
            RestoreCropPlants();
            Crop = CropStage.Growing;
            CropReadyDay = Day + config.cropDays;
            cropGrowth = .18f;
            System.Array.Fill(pastureGrass, GrassPerPatch);
            AddInitial("大白", true, 0);
            AddInitial("黑头", true, 0);
            AddInitial("秃头", true, 0);
            AddInitial("雪球", true, 0);
            AddInitial("奶泡", false, 0);
            AddInitial("小麦", false, 0);
            PlaceFlock();
        }

        public RanchSessionSave Capture() => new()
        {
            Day = Day, SeasonId = SeasonId, FinalScore = FinalScore, Phase = Phase, Coins = Coins, Wool = Wool, Produce = Produce, Seeds = Seeds,
            Corn = Corn, CornSeeds = CornSeeds, CropKind = CropKind, ActiveDog = ActiveDog, OwnedDogs = ownedDogs,
            DogNames = (string[])dogNames.Clone(), Energy = Energy.Capture(), Land = Land.Capture(),
            Expanded = Expanded, Crop = Crop, CropReadyDay = CropReadyDay, CropGrowth = cropGrowth,
            CropPlantsRemaining = CropPlantsRemaining, CropPlants = (bool[])cropPlants.Clone(),
            PastureGrass = (float[])pastureGrass.Clone(), CompletedRoundTrips = CompletedRoundTrips,
            PastureWear = (float[])pastureWear.Clone(), ServiceGateOpen = ServiceGateOpen,
            MarketOrderDelivered = MarketOrderDelivered, GrazingOnHill = GrazingOnHill, StageIntroSeen = StageIntroSeen,
            RecoveredStray = RecoveredStray, Sheared = Sheared, Harvested = Harvested, Sold = Sold,
            Reinvested = purchaseUsed,
            NextId = nextId, MaturedLambCount = MaturedLambCount,
            LambsBoughtTonight = lambsBoughtTonight, LambsArrivedToday = LambsArrivedToday,
            Flock = flock.ConvertAll(sheep => sheep.Capture()).ToArray()
        };

        void Restore(RanchSessionSave save)
        {
            Day = save.Day;
            if (!string.IsNullOrWhiteSpace(save.SeasonId))
                SeasonId = save.SeasonId;
            Phase = Day > FinalDay ? DayPhase.Completed : save.Phase;
            if (SeasonCompleted && save.FinalScore?.SeasonId == SeasonId)
                FinalScore = save.FinalScore;
            Coins = save.Coins;
            Energy.Restore(save.Energy);
            Land.Restore(save.Land);
            Wool = save.Wool;
            Produce = save.Produce;
            Seeds = save.Seeds;
            Corn = save.Corn;
            CornSeeds = save.CornSeeds;
            CropKind = save.CropKind;
            ownedDogs = save.OwnedDogs | 1;
            ActiveDog = OwnsDog(save.ActiveDog) ? save.ActiveDog : DogBreed.BorderCollie;
            if (save.DogNames != null)
                for (int i = 0; i < Mathf.Min(save.DogNames.Length, dogNames.Length); i++)
                    TryRenameDog((DogBreed)i, save.DogNames[i]);
            Expanded = save.Expanded;
            Crop = save.Crop;
            CropReadyDay = save.CropReadyDay;
            cropGrowth = save.CropGrowth;
            CropPlantsRemaining = save.CropPlantsRemaining;
            save.CropPlants.CopyTo(cropPlants, 0);
            System.Array.Fill(pastureGrass, GrassPerPatch);
            save.PastureGrass.CopyTo(pastureGrass, 0);
            if (save.PastureWear?.Length is RanchMap.OriginalGrassPatchCount or RanchMap.GrassPatchCount)
                save.PastureWear.CopyTo(pastureWear, 0);
            else
                for (int i = 0; i < pastureWear.Length; i++)
                    pastureWear[i] = 1f - GrassRemaining(i);
            ServiceGateOpen = save.ServiceGateOpen && Phase == DayPhase.Evening;
            MarketOrderDelivered = save.MarketOrderDelivered;
            GrazingOnHill = HillUnlocked && save.GrazingOnHill;
            StageIntroSeen = HillUnlocked && save.StageIntroSeen;
            CompletedRoundTrips = save.CompletedRoundTrips;
            RecoveredStray = save.RecoveredStray;
            Sheared = save.Sheared;
            Harvested = save.Harvested;
            Sold = save.Sold;
            purchaseUsed = save.Reinvested;
            nextId = save.NextId;
            MaturedLambCount = save.MaturedLambCount;
            lambsBoughtTonight = save.LambsBoughtTonight;
            LambsArrivedToday = save.LambsArrivedToday;
            foreach (SheepSave sheep in save.Flock)
                flock.Add(new Sheep(sheep));
        }

        void AddInitial(string name, bool adult, int woolDays) =>
            flock.Add(new Sheep(++nextId, name, adult, woolDays));

        void PlaceFlock()
        {
            for (int i = 0; i < flock.Count; i++)
                flock[i].ResetDay(PenSpot(i));
        }

        Vector2 PenSpot(int index) => new(
            Mathf.Max(RanchMap.PenWest(Expanded) + .65f, 8.55f - .9f * (index / 3)),
            11.25f + .85f * (index % 3));

        public bool OpenGate()
        {
            if (Phase != DayPhase.Morning)
                return false;
            Phase = DayPhase.Outbound;
            return true;
        }

        public bool ToggleServiceGate()
        {
            if (Phase != DayPhase.Evening)
                return false;
            ServiceGateOpen = !ServiceGateOpen;
            return true;
        }

        public bool ToggleGrazingGround()
        {
            if (!HillUnlocked || Phase is not (DayPhase.Morning or DayPhase.Outbound) || GrazedCount == flock.Count)
                return false;
            GrazingOnHill = !GrazingOnHill;
            foreach (Sheep sheep in flock)
                sheep.GrazingPatch = -1;
            return true;
        }

        public bool AtGrazingGround(Vector2 position) =>
            RanchMap.Pasture.Contains(position) && RanchMap.OnHill(position) == GrazingOnHill;

        public bool StartReturn()
        {
            if (!CanStartReturn)
                return false;
            Phase = DayPhase.Returning;
            foreach (Sheep sheep in flock)
                sheep.DriveTime = 4.5f;
            return true;
        }

        public bool CloseGate()
        {
            if (Phase != DayPhase.Returning || HomeCount != flock.Count)
                return false;
            Phase = DayPhase.Evening;
            CompletedRoundTrips++;
            return true;
        }

        public bool EndDay()
        {
            if (Day >= FinalDay || Phase != DayPhase.Evening || HomeCount != flock.Count)
                return false;
            Day++;
            Phase = DayPhase.Morning;
            ServiceGateOpen = false;
            LambsArrivedToday = lambsBoughtTonight;
            lambsBoughtTonight = 0;
            grewToday.Clear();
            PlaceFlock();
            float regrowth = GrassPerPatch * (Weather == RanchWeather.Rain ? .46f : .34f);
            for (int i = 0; i < pastureGrass.Length; i++)
            {
                pastureGrass[i] = Mathf.Min(GrassPerPatch, pastureGrass[i] + regrowth);
                pastureWear[i] = Mathf.Max(0f, pastureWear[i] - (Weather == RanchWeather.Rain ? .18f : .13f));
            }
            if (Crop == CropStage.Growing && Day >= CropReadyDay)
                Crop = CropStage.Ready;
            return true;
        }

        public bool FinishSeason()
        {
            if (!CanFinishSeason)
                return false;
            Phase = DayPhase.Completed;
            ServiceGateOpen = false;
            return true;
        }

        public void MarkStrayRecovered() => RecoveredStray = true;

        public void ObserveSheep(Sheep sheep)
        {
            if (sheep.Id > StartingSheepCount && sheep.GrazedToday)
                purchaseUsed = true;
        }

        public void Graze(Sheep sheep, float seconds)
        {
            float previousGrowth = sheep.Growth;
            if (sheep.Graze(seconds, config))
                MaturedLambCount++;
            if (sheep.Growth > previousGrowth)
                grewToday.Add(sheep);
        }

        public string FeedBlock(Sheep sheep)
        {
            if (SeasonCompleted)
                return "本季牧场已经结算。";
            if (sheep == null || !flock.Contains(sheep) || sheep.Adult || !RanchMap.InPen(sheep.Position, Expanded))
                return "等小羊回到羊圈，就能在食槽喂它。";
            if (sheep.LastFeedDay == Day)
                return "这只小羊今天已经吃过小麦了。";
            if (!Energy.CanWork(RanchWork.Feed))
                return "体力不足，回屋休息或吃饭。";
            return Produce < FeedWheatCost ? $"喂食需要 {FeedWheatCost} 株小麦。" : null;
        }

        public bool TryFeed(Sheep sheep)
        {
            if (FeedBlock(sheep) != null || !Energy.TryWork(RanchWork.Feed))
                return false;
            Produce -= FeedWheatCost;
            if (sheep.Feed(Day, config))
                MaturedLambCount++;
            grewToday.Add(sheep);
            return true;
        }

        public string MarketOrderBlock()
        {
            if (MarketOrderDelivered)
                return "订单已经交付。";
            if (Day < MarketOrderDay)
                return $"第 {MarketOrderDay} 天收牧后开放交付。";
            if (Phase != DayPhase.Evening)
                return "今天收牧关门后可以交付。";
            return Wool < MarketOrderWool ? $"现有 {Wool} 份羊毛，交付需要 {MarketOrderWool} 份。" : null;
        }

        public bool TryDeliverMarketOrder()
        {
            if (MarketOrderBlock() != null)
                return false;
            Wool -= MarketOrderWool;
            Coins += MarketOrderReward;
            MarketOrderDelivered = true;
            return true;
        }

        public void MarkStageIntroSeen() => StageIntroSeen = HillUnlocked;

        public void GrowCrops(float dt)
        {
            if (Crop == CropStage.Growing)
            {
                float cap = Day >= CropReadyDay - 1 ? .94f : .47f;
                cropGrowth = Mathf.Min(cap, cropGrowth + dt / (Weather == RanchWeather.Rain ? 20f : 28f));
            }
        }

        internal bool GrassCovered(int index) => Land.Occupied(RanchMap.LandCell(RanchMap.GrassPatchPosition(index)));
        public float GrassRemaining(int index) => pastureGrass[index] / GrassPerPatch;

        public (int River, int Hill) PastureGrassPercentages()
        {
            float river = 0f, hill = 0f;
            int hillPatches = 0;
            for (int i = 0; i < pastureGrass.Length; i++)
            {
                float remaining = GrassCovered(i) ? 0f : GrassRemaining(i);
                if (RanchMap.OnHill(i))
                {
                    hill += remaining;
                    hillPatches++;
                }
                else
                    river += remaining;
            }

            return (Mathf.RoundToInt(100f * river / (pastureGrass.Length - hillPatches)),
                Mathf.RoundToInt(100f * hill / hillPatches));
        }

        public float GrassWear(int index) => pastureWear[index];
        public bool GrazablePatch(int index) => index >= 0 && pastureGrass[index] > 0f &&
            (HillUnlocked || !RanchMap.OnHill(index)) && !GrassCovered(index);

        public bool GrazePasture(Sheep sheep, float seconds)
        {
            int patch = RanchMap.GrassPatchAt(sheep.Position);
            if (!GrazablePatch(patch))
                return false;
            float eaten = Mathf.Min(Mathf.Min(seconds, pastureGrass[patch]), config.grazingSeconds - sheep.GrazedSeconds);
            if (eaten <= 0f)
                return false;
            pastureGrass[patch] -= eaten;
            pastureWear[patch] = Mathf.Min(1f, pastureWear[patch] + eaten / GrassPerPatch);
            Graze(sheep, eaten);
            return true;
        }

        public Vector2 NearestGrass(Vector2 position)
        {
            Vector2 target = position;
            float distance = float.PositiveInfinity;
            for (int i = 0; i < pastureGrass.Length; i++)
            {
                if (!GrazablePatch(i))
                    continue;
                Vector2 candidate = RanchMap.GrassPatchPosition(i);
                float squared = (candidate - position).sqrMagnitude;
                if (squared < distance)
                {
                    target = candidate;
                    distance = squared;
                }
            }
            return target;
        }

        public int ChooseGrass(Sheep sheep)
        {
            int selected = -1;
            float best = float.PositiveInfinity;
            uint seed = unchecked((uint)(Day * 3079 + sheep.Id * 1951 + ++sheep.GrazingChoices * 10459));
            for (int i = 0; i < pastureGrass.Length; i++)
            {
                if (!GrazablePatch(i))
                    continue;
                uint random = unchecked((seed + (uint)i * 4799u) * 747796405u);
                random = (random ^ (random >> 16)) * 2246822519u;
                Vector2 position = RanchMap.GrassPatchPosition(i);
                float otherGround = RanchMap.OnHill(i) == GrazingOnHill ? 0f : 18f;
                float nearBridge = position.x < 24f && Mathf.Abs(position.y - RanchMap.Lane) < 4f ? 7f : 0f;
                float score = Vector2.Distance(sheep.Position, position) + (random & 1023u) / 192f + otherGround + nearBridge;
                if (score < best)
                {
                    best = score;
                    selected = i;
                }
            }
            return selected;
        }

        public bool HasCropPlant(int index) => Crop != CropStage.Empty && cropPlants[index];

        internal int ClosestCropPlant(Vector2 position)
        {
            if (Crop == CropStage.Empty)
                return -1;
            int closest = -1;
            float closestDistance = float.PositiveInfinity;
            for (int i = 0; i < cropPlants.Length; i++)
            {
                if (!cropPlants[i])
                    continue;
                float distance = (RanchMap.CropPlantPosition(i) - position).sqrMagnitude;
                if (distance < closestDistance)
                {
                    closest = i;
                    closestDistance = distance;
                }
            }
            return closest;
        }

        public void EatCropPlant(int index)
        {
            if (!HasCropPlant(index))
                return;
            cropPlants[index] = false;
            if (--CropPlantsRemaining == 0)
            {
                Crop = CropStage.Empty;
                CropReadyDay = 0;
                cropGrowth = 0f;
            }
        }

        void RestoreCropPlants()
        {
            System.Array.Fill(cropPlants, true);
            CropPlantsRemaining = cropPlants.Length;
        }

        public bool TryShear(Sheep sheep)
        {
            if (Phase != DayPhase.Evening || !flock.Contains(sheep) || !sheep.CanShear(config) ||
                !RanchMap.InPen(sheep.Position, Expanded) || !Energy.TryWork(RanchWork.Shear))
                return false;
            sheep.Shear();
            Wool++;
            Sheared = true;
            return true;
        }

        public bool TryFarm()
        {
            if (SeasonCompleted)
                return false;
            switch (Crop)
            {
                case CropStage.Ready:
                    if (!Energy.TryWork(RanchWork.Harvest))
                        return false;
                    Crop = CropStage.Empty;
                    if (CropKind == CropKind.Corn)
                        Corn += CropPlantsRemaining;
                    else
                        Produce += CropPlantsRemaining;
                    CropPlantsRemaining = 0;
                    Harvested = true;
                    if (CropReadyDay > 0)
                        purchaseUsed = true;
                    CropReadyDay = 0;
                    cropGrowth = 0f;
                    return true;
                case CropStage.Empty:
                    return TrySow(Seeds > 0 ? CropKind.Wheat : CropKind.Corn);
                default:
                    return false;
            }
        }

        public bool TrySow(CropKind kind)
        {
            if (!CanSowToday || Crop != CropStage.Empty || (kind == CropKind.Wheat ? Seeds : CornSeeds) == 0 || !Energy.TryWork(RanchWork.Sow))
                return false;
            if (kind == CropKind.Wheat)
                Seeds--;
            else
                CornSeeds--;
            CropKind = kind;
            Crop = CropStage.Growing;
            CropReadyDay = Day + config.cropDays;
            cropGrowth = 0f;
            RestoreCropPlants();
            return true;
        }

        static int SalePrice(int quantity, int maximum) => quantity == 0 ? 0 :
            (int)System.Math.Clamp((long)quantity * maximum / RanchMap.CropPlantCount, 1, int.MaxValue);

        static int LandCost(LandTool tool) => tool switch
        {
            LandTool.Till => 4,
            LandTool.Tree => 8,
            LandTool.Harvest => 5,
            LandTool.Wheat or LandTool.Corn => 6,
            _ => 0
        };

        internal string LandBlock(LandTool tool, Vector2Int cell)
        {
            if (SeasonCompleted)
                return "本季牧场已经结算。";
            if (!RanchMap.BuildableLand(cell))
                return "请选择桥东空旷的草地。";
            if (!HillUnlocked && RanchMap.OnHill(RanchMap.LandCenter(cell)))
                return "山坡草场第 4 天开放。";

            bool occupied = Land.Tiles.TryGetValue(cell, out RanchLandTile tile);
            string blocked = tool switch
            {
                LandTool.Till when occupied => "这格已经开垦或种了树。",
                LandTool.Tree when occupied => "树苗需要一格空草地。",
                LandTool.Tree when Land.Saplings == 0 => "树苗用完了，可到集市购买。",
                LandTool.Wheat or LandTool.Corn when !occupied || tile.Plant != LandPlant.None => "请先开垦一格空农田。",
                LandTool.Wheat or LandTool.Corn when !CanSowToday => "本季剩余天数不足，庄稼来不及成熟。",
                LandTool.Wheat when Seeds == 0 => "小麦种子用完了。",
                LandTool.Corn when CornSeeds == 0 => "玉米种子用完了。",
                LandTool.Harvest when !tile.ReadyToHarvest(Day) => tile.Plant is (LandPlant.Wheat or LandPlant.Corn)
                    ? $"第 {tile.ReadyDay} 天可以收割。" : "这格没有可收割的庄稼。",
                LandTool.RestoreGrass when !occupied || tile.Plant is (LandPlant.Wheat or LandPlant.Corn) => "空农田和树木可以恢复成草地。",
                _ => null
            };
            return blocked ?? (Energy.Player < LandCost(tool) ? "体力不足，回屋休息或吃饭。" : null);
        }

        internal bool TryUseLandTool(LandTool tool, Vector2Int cell)
        {
            if (LandBlock(tool, cell) != null || !Energy.TrySpendPlayer(LandCost(tool)))
                return false;
            switch (tool)
            {
                case LandTool.Till:
                    Land.Dig(cell);
                    break;
                case LandTool.Wheat:
                    Seeds--;
                    Land.Sow(cell, LandPlant.Wheat, Day + config.cropDays);
                    break;
                case LandTool.Corn:
                    CornSeeds--;
                    Land.Sow(cell, LandPlant.Corn, Day + config.cropDays);
                    break;
                case LandTool.Tree:
                    Land.PlantTree(cell, Day);
                    break;
                case LandTool.Harvest:
                    if (Land.Tiles[cell].Plant == LandPlant.Wheat)
                        Produce += RanchLand.CropYield;
                    else
                        Corn += RanchLand.CropYield;
                    Land.Sow(cell, LandPlant.None, 0);
                    Harvested = purchaseUsed = true;
                    break;
                case LandTool.RestoreGrass:
                    Land.RestoreGrass(cell);
                    break;
            }
            return true;
        }

        public bool OwnsDog(DogBreed breed) => RanchDog.IsValid(breed) && (ownedDogs & (1 << (int)breed)) != 0;

        internal string DogName(DogBreed breed) => RanchDog.DisplayName(breed, dogNames);
        internal string PurchasedSheepName(int id) => FindPurchasedSheep(id)?.Name;

        internal bool TryRenameSheep(int id, string value)
        {
            Sheep sheep = FindPurchasedSheep(id);
            if (sheep == null || !TryAnimalName(value, out string name))
                return false;
            sheep.Name = name;
            return true;
        }

        internal bool TryRenameDog(DogBreed breed, string value)
        {
            if (!OwnsDog(breed) || !TryAnimalName(value, out string name))
                return false;
            dogNames[(int)breed] = name;
            return true;
        }

        Sheep FindPurchasedSheep(int id) => id > StartingSheepCount ? flock.Find(sheep => sheep.Id == id) : null;

        static bool TryAnimalName(string value, out string name)
        {
            name = value?.Trim();
            if (string.IsNullOrEmpty(name) || name.Length > AnimalNameLimit)
                return false;
            foreach (char character in name)
                if (!char.IsLetterOrDigit(character) && character != ' ')
                    return false;
            return true;
        }

        public string DogTradeBlock(DogBreed breed)
        {
            if (Phase != DayPhase.Evening || !RanchDog.IsValid(breed))
                return "收牧关门后可以选购或更换牧犬。";
            if (breed == ActiveDog)
                return "这只牧犬已经在跟着你了。";
            return !OwnsDog(breed) && Coins < RanchDog.For(breed).Price ? "金币不足。" : null;
        }

        public bool SelectDog(DogBreed breed)
        {
            if (DogTradeBlock(breed) != null)
                return false;
            if (!OwnsDog(breed))
            {
                ownedDogs |= 1 << (int)breed;
                Coins -= RanchDog.For(breed).Price;
            }
            ActiveDog = breed;
            return true;
        }

        public string TradeBlock(Trade trade, Sheep sheep = null)
        {
            if (!MarketOpen)
                return "羊开始吃草后，或收牧关门后，可以交易。";
            if (Phase != DayPhase.Evening && trade is (Trade.SellAdult or Trade.BuyLamb or Trade.Expand))
                return "收牧关门后可以交易羊只和扩建羊圈。";

            switch (trade)
            {
                case Trade.SellWool:
                    return Wool == 0 ? "背包里没有羊毛。" : null;
                case Trade.SellCrop:
                    return Produce == 0 ? "背包里没有小麦。" : null;
                case Trade.SellCorn:
                    return Corn == 0 ? "背包里没有玉米。" : null;
                case Trade.SellAdult:
                    if (sheep == null || !sheep.Adult || !flock.Contains(sheep))
                        return "请选择一只成年羊。";
                    if (sheep.Breed == SheepBreed.Leader)
                        return "大白是头羊，要留下带队。";
                    if (flock.Count == 1)
                        return "明天放牧至少需要一只羊。";
                    return null;
                case Trade.BuySeed:
                    return Coins < config.seedPrice ? "金币不足。" : null;
                case Trade.BuyCornSeed:
                    return Coins < config.cornSeedPrice ? "金币不足。" : null;
                case Trade.BuyMeal:
                    return Coins < RanchEnergy.MealPrice ? "金币不足。" : null;
                case Trade.BuyDogFood:
                    return Coins < RanchEnergy.DogFoodPrice ? "金币不足。" : null;
                case Trade.BuySapling:
                    return Coins < RanchLand.TreePrice ? "金币不足。" : null;
                case Trade.KeepSeed:
                    return Produce < SeedWheatCost ? $"留种需要 {SeedWheatCost} 株小麦。" : null;
                case Trade.BuyLamb:
                    if (flock.Count >= Capacity)
                        return "羊圈已满。";
                    return Coins < config.lambPrice ? "金币不足。" : null;
                case Trade.Expand:
                    if (Expanded)
                        return "羊圈已经扩建。";
                    return Coins < config.expansionPrice ? "金币不足。" : null;
                default:
                    return "这笔交易无法完成。";
            }
        }

        public bool TryTrade(Trade trade, Sheep sheep = null, bool confirmedWoolSale = false)
        {
            if (TradeBlock(trade, sheep) != null || trade == Trade.SellWool && WoolSaleNeedsConfirmation && !confirmedWoolSale)
                return false;

            switch (trade)
            {
                case Trade.SellWool:
                    Wool--;
                    Coins += config.woolPrice;
                    Sold = true;
                    break;
                case Trade.SellCrop:
                    Coins += CropSalePrice;
                    Produce = 0;
                    Sold = true;
                    break;
                case Trade.SellCorn:
                    Coins += CornSalePrice;
                    Corn = 0;
                    Sold = true;
                    break;
                case Trade.SellAdult:
                    flock.Remove(sheep);
                    Coins += config.adultPrice;
                    Sold = true;
                    break;
                case Trade.BuySeed:
                    Coins -= config.seedPrice;
                    Seeds++;
                    break;
                case Trade.BuyCornSeed:
                    Coins -= config.cornSeedPrice;
                    CornSeeds++;
                    break;
                case Trade.BuyMeal:
                    Coins -= RanchEnergy.MealPrice;
                    Energy.AddMeal();
                    break;
                case Trade.BuyDogFood:
                    Coins -= RanchEnergy.DogFoodPrice;
                    Energy.AddDogFood();
                    break;
                case Trade.BuySapling:
                    Coins -= RanchLand.TreePrice;
                    Land.AddSapling();
                    break;
                case Trade.KeepSeed:
                    Produce -= SeedWheatCost;
                    Seeds++;
                    break;
                case Trade.BuyLamb:
                    Coins -= config.lambPrice;
                    int id = ++nextId;
                    Sheep lamb = new(id, $"小羊 {id - StartingSheepCount}", false, 0);
                    lamb.ResetDay(PenSpot(flock.Count));
                    flock.Add(lamb);
                    lambsBoughtTonight++;
                    break;
                case Trade.Expand:
                    Coins -= config.expansionPrice;
                    Expanded = true;
                    break;
            }

            return true;
        }
    }
}
