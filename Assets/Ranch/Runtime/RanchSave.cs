using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace BorderCollieRanch
{
    [Serializable]
    public sealed class SheepSave
    {
        public int Id, WoolDays, GrowthDays, FeedGrowth, LastFeedDay, GrazingPatchNumber, GrazingChoices;
        public bool Shorn;
        public string Name;
        public bool Adult, GrazedToday;
        public Vector2 Position, Velocity;
        public float GrazedSeconds, Facing, DriveTime, PanicTime, CropBiteProgress;
    }

    [Serializable]
    public sealed class RanchSessionSave
    {
        public string SeasonId;
        public RanchScore FinalScore;
        public int Day, Coins, Wool, Produce, Seeds, CropReadyDay, CropPlantsRemaining, CompletedRoundTrips;
        public int Corn, CornSeeds, OwnedDogs;
        public CropKind CropKind;
        public DogBreed ActiveDog;
        public string[] DogNames;
        public RanchEnergySave Energy;
        public RanchLandSave Land;
        public RanchMineSave Mine;
        public int SheepFeed, Gold, Melons, MelonSeeds, Pumpkins, FineDebt, CustomersServed;
        public bool HillUnlocked;
        public RanchTownState Town;
        public int NextId, MaturedLambCount, LambsBoughtTonight, LambsArrivedToday;
        public DayPhase Phase;
        public CropStage Crop;
        public float CropGrowth;
        public bool Expanded, RecoveredStray, Sheared, Harvested, Sold, Reinvested, CropFertilized;
        public bool ServiceGateOpen, MarketOrderDelivered, GrazingOnHill, StageIntroSeen;
        public bool[] CropPlants;
        public float[] PastureGrass, PastureWear;
        public SheepSave[] Flock;

        public bool IsValid()
        {
            if (Day < 1 || !Enum.IsDefined(typeof(DayPhase), Phase) || !Enum.IsDefined(typeof(CropStage), Crop) ||
                !Enum.IsDefined(typeof(CropKind), CropKind) || !RanchDog.IsValid(ActiveDog) ||
                Gold < 0 || Melons < 0 || MelonSeeds < 0 || CustomersServed < 0 || CustomersServed > 3 ||
                Pumpkins < 0 || FineDebt < 0 || Town != null && !Town.Valid(Melons, Pumpkins) ||
                Coins < 0 || Wool < 0 || Produce < 0 || Seeds < 0 || Corn < 0 || CornSeeds < 0 || Flock == null || Flock.Length == 0 ||
                CropPlants?.Length != RanchMap.CropPlantCount ||
                PastureGrass?.Length is not (RanchMap.OriginalGrassPatchCount or RanchMap.GrassPatchCount))
                return false;

            var ids = new System.Collections.Generic.HashSet<int>();
            foreach (SheepSave sheep in Flock)
                if (sheep == null || sheep.Id <= 0 || sheep.Id > NextId ||
                    string.IsNullOrWhiteSpace(sheep.Name) || !ids.Add(sheep.Id))
                    return false;

            return true;
        }
    }

    [Serializable]
    public sealed class RanchSave
    {
        const int CurrentVersion = 9;
        public int Version;
        public RanchSessionSave Session;
        public bool Indoors, DogStayedOutside;
        public bool InMine, InTown;
        public Vector2 Player, Dog, DogTarget;
        public float Time, PlayerFacing, DogFacing;
        public DogMode DogMode;
        public bool AwaitingReturnDog;
        public int CropRaidDay, CropRaiderId;
        public float CropRaidFeeding;
        public CropRaidStage CropRaidStage;
        // Read the original Day 1 detour in older saves.
        public bool StrayStarted, StrayReachedField, StrayReleased;

        static string PathToSave => Path.Combine(Application.persistentDataPath, "牧场存档.json");

        public static RanchSave Read(out bool failed)
        {
            failed = false;
            try
            {
                if (!File.Exists(PathToSave))
                    return null;
                string json = File.ReadAllText(PathToSave);
                RanchSave save = JsonUtility.FromJson<RanchSave>(json);
                if (save != null && save.Version is >= 1 and <= CurrentVersion && save.Session != null &&
                    save.Session.IsValid() && Enum.IsDefined(typeof(DogMode), save.DogMode))
                {
                    if (save.Version == 1 && save.Session.Crop == CropStage.Growing)
                        save.Session.CropReadyDay++;
                    if (save.Version < 4)
                    {
                        save.Session.Energy = null;
                        save.Indoors = false;
                    }
                    if (save.Version < 5)
                        save.Session.Land = null;
                    if (save.Version < 6)
                    {
                        save.Session.Mine = null;
                        save.InMine = false;
                    }
                    if (save.Version < 7)
                    {
                        // Keep access to existing hill farms and in-progress grazing trips.
                        var run = save.Session;
                        run.HillUnlocked = run.Day > RanchSession.OpeningDays &&
                            (run.GrazingOnHill || run.Land?.Tiles?.Exists(tile => RanchMap.OnHill(RanchMap.LandCenter(tile.Cell))) == true);
                        run.Melons = run.Phase == DayPhase.Completed ? 0 : 1;
                    }
                    if (save.Version < 8)
                        save.Session.Town = null;
                    if (string.IsNullOrWhiteSpace(save.Session.SeasonId))
                    {
                        using var hash = SHA256.Create();
                        save.Session.SeasonId = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(json))).Replace("-", "");
                    }
                    save.Version = CurrentVersion;
                    return save;
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning(error.Message);
            }
            failed = true;
            return null;
        }

        public bool TryWrite()
        {
            string temporary = PathToSave + ".tmp";
            try
            {
                Version = CurrentVersion;
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(temporary, JsonUtility.ToJson(this));
                if (File.Exists(PathToSave))
                    File.Replace(temporary, PathToSave, null);
                else
                    File.Move(temporary, PathToSave);
                return true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning(error.Message);
                return false;
            }
        }
    }
}
