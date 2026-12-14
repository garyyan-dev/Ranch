using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BorderCollieRanch
{
    [Serializable]
    public sealed class RanchScore
    {
        public string SeasonId;
        public long FinishedUtc;
        public long Coins, Sheep, Wool, Wheat, Corn, Seeds, Dogs, Pen, Wood, Gold, Melons;
        public long Total => Coins + Sheep + Wool + Wheat + Corn + Seeds + Dogs + Pen + Wood + Gold + Melons;

        public static RanchScore Calculate(RanchSession run, RanchConfig config)
        {
            var score = new RanchScore
            {
                SeasonId = run.SeasonId,
                Gold = (long)run.Gold * RanchMineProgress.GoldPrice,
                Melons = (long)run.Melons * RanchSession.MelonCost + (long)run.Pumpkins * RanchSession.PumpkinPrice,
                Coins = run.Coins, Wool = (long)run.Wool * config.woolPrice,
                Wheat = run.CropSalePrice, Corn = run.CornSalePrice,
                Seeds = (long)run.Seeds * config.seedPrice + (long)run.CornSeeds * config.cornSeedPrice +
                    (long)run.MelonSeeds * RanchSession.MelonSeedCost,
                Pen = run.Expanded ? config.expansionPrice : 0, Wood = (long)run.Land.Wood * RanchLand.WoodPrice
            };
            foreach (Sheep sheep in run.Flock)
                score.Sheep += sheep.Adult ? config.adultPrice : config.lambPrice;
            foreach (DogBreed breed in Enum.GetValues(typeof(DogBreed)))
                if (run.OwnsDog(breed))
                    score.Dogs += RanchDog.For(breed).Price;
            return score;
        }
    }

    internal sealed class RanchScoreBook
    {
        [Serializable]
        sealed class ScoreFile
        {
            public List<RanchScore> Entries = new();
        }

        static string FilePath => Path.Combine(Application.persistentDataPath, "牧场成绩.json");
        readonly string path;
        readonly ScoreFile book;
        public bool ReadFailed { get; }
        public IReadOnlyList<RanchScore> Entries => book.Entries;

        public RanchScoreBook() : this(FilePath) { }

        internal RanchScoreBook(string path)
        {
            this.path = path;
            book = new ScoreFile();
            try
            {
                if (!File.Exists(path))
                    return;
                ScoreFile stored = JsonUtility.FromJson<ScoreFile>(File.ReadAllText(path));
                if (stored?.Entries == null)
                    throw new InvalidDataException("Ranch ranking has no entries collection.");
                var ids = new HashSet<string>();
                foreach (RanchScore entry in stored.Entries)
                    if (entry == null || string.IsNullOrEmpty(entry.SeasonId) || !ids.Add(entry.SeasonId) || entry.Total < 0 ||
                        entry.FinishedUtc <= 0 || entry.FinishedUtc > DateTimeOffset.MaxValue.ToUnixTimeSeconds())
                        throw new InvalidDataException("Ranch ranking contains an invalid result.");
                book = stored;
                Sort();
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning(error.Message);
                ReadFailed = true;
            }
        }

        public bool TryRecord(RanchScore candidate, out RanchScore recorded)
        {
            recorded = book.Entries.Find(entry => entry.SeasonId == candidate.SeasonId) ?? candidate;
            if (ReadFailed)
                return false;
            if (book.Entries.Contains(recorded))
                return true;

            if (candidate.FinishedUtc <= 0)
                candidate.FinishedUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            book.Entries.Add(candidate);
            string temporary = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temporary, JsonUtility.ToJson(book));
                if (File.Exists(path))
                    File.Replace(temporary, path, null);
                else
                    File.Move(temporary, path);
                Sort();
                return true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            {
                book.Entries.Remove(candidate);
                Debug.LogWarning(error.Message);
                return false;
            }
        }

        void Sort() => book.Entries.Sort((a, b) =>
        {
            int result = b.Total.CompareTo(a.Total);
            if (result != 0)
                return result;
            result = a.FinishedUtc.CompareTo(b.FinishedUtc);
            return result == 0 ? string.CompareOrdinal(a.SeasonId, b.SeasonId) : result;
        });
    }
}
