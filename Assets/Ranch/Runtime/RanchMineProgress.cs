using System;
using UnityEngine;

namespace BorderCollieRanch
{
    [Serializable]
    public sealed class RanchMineSave
    {
        public Vector2Int Cell;
        public bool Discovered;
        public int MinedDay, MinedVeins; // Legacy daily mining saves.
        public int[] ReadyDays;
    }

    internal sealed class RanchMineProgress
    {
        public const int VeinCount = 3;
        public const int GoldPrice = 24;
        public const int FormationDays = 6;
        public const int MineCost = 10;
        readonly int[] readyDays = new int[VeinCount];

        public Vector2Int Cell { get; }
        public bool Discovered { get; private set; }

        public RanchMineProgress(string seasonId, RanchMineSave save = null, Func<Vector2Int, bool> occupied = null)
        {
            if (save != null && RanchMap.BuildableLand(save.Cell))
            {
                Cell = save.Cell;
                Discovered = save.Discovered;
                for (int i = 0; i < VeinCount; i++)
                    readyDays[i] = save.ReadyDays?.Length == VeinCount ? save.ReadyDays[i] :
                        (save.MinedVeins & (1 << i)) != 0 ? save.MinedDay + FormationDays : 1;
                return;
            }
            // Formation starts at the beginning of the season, even before discovery.
            Array.Fill(readyDays, 1 + FormationDays);
            const int columns = 15, rows = 9;
            int start = new System.Random(StableSeed(seasonId)).Next(columns * rows);
            for (int i = 0; i < columns * rows; i++)
            {
                int index = (start + i) % (columns * rows);
                Cell = new Vector2Int(37 + index % columns, 8 + index / columns);
                if (occupied == null || !occupied(Cell))
                    break;
            }
        }

        static int StableSeed(string id)
        {
            int hash = 17;
            foreach (char character in id)
                hash = unchecked(hash * 31 + character);
            return hash;
        }

        public bool RevealIfHere(Vector2Int cell)
        {
            if (Discovered || cell != Cell)
                return false;
            Discovered = true;
            return true;
        }

        public bool NearEntrance(Vector2 position) => Discovered && (position - RanchMap.LandCenter(Cell)).sqrMagnitude <= 1.35f * 1.35f;

        public bool CanMine(int vein, int day) => Discovered && (uint)vein < VeinCount && day >= readyDays[vein];

        public void ClaimVein(int vein, int day) => readyDays[vein] = day + FormationDays;

        public string Progress(int vein, int day) => readyDays[vein] > RanchSession.FinalDay
            ? "本季已采完" : $"第 {readyDays[vein]} 天可采，还需 {readyDays[vein] - day} 天";

        public RanchMineSave Capture() => new()
        {
            Cell = Cell, Discovered = Discovered, ReadyDays = (int[])readyDays.Clone()
        };
    }
}
