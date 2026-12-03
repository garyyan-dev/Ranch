using System;
using System.Collections.Generic;
using UnityEngine;

namespace BorderCollieRanch
{
    public enum LandTool { Till, Wheat, Corn, Tree, Harvest, RestoreGrass }

    public enum LandPlant { None, Wheat, Corn, Tree }

    [Serializable]
    public struct RanchLandTile
    {
        public Vector2Int Cell;
        public LandPlant Plant;
        public int ReadyDay;

        public bool ReadyToHarvest(int day) => Plant is (LandPlant.Wheat or LandPlant.Corn) && day >= ReadyDay;
    }

    [Serializable]
    public sealed class RanchLandSave
    {
        public int Saplings;
        public List<RanchLandTile> Tiles;
    }

    internal sealed class RanchLand
    {
        public const int TreePrice = 5;
        public const int TreeDays = 3;
        public const int CropYield = 12;
        readonly Dictionary<Vector2Int, RanchLandTile> tiles = new();

        public int Saplings { get; private set; } = 2;
        public IReadOnlyDictionary<Vector2Int, RanchLandTile> Tiles => tiles;
        public bool Occupied(Vector2Int cell) => tiles.ContainsKey(cell);

        public void AddSapling() => Saplings++;

        public void Dig(Vector2Int cell) => tiles.Add(cell, new RanchLandTile { Cell = cell });

        public void Sow(Vector2Int cell, LandPlant plant, int readyDay) =>
            tiles[cell] = new RanchLandTile { Cell = cell, Plant = plant, ReadyDay = readyDay };

        public void PlantTree(Vector2Int cell, int day)
        {
            Saplings--;
            Sow(cell, LandPlant.Tree, day + TreeDays);
        }

        public void RestoreGrass(Vector2Int cell) => tiles.Remove(cell);

        public int ReadyYield(int day)
        {
            int quantity = 0;
            foreach (RanchLandTile tile in tiles.Values)
                if (tile.ReadyToHarvest(day))
                    quantity += CropYield;
            return quantity;
        }

        public RanchLandSave Capture() => new() { Saplings = Saplings, Tiles = new List<RanchLandTile>(tiles.Values) };

        public void Restore(RanchLandSave save)
        {
            if (save == null || save.Tiles == null)
                return;
            Saplings = Mathf.Max(0, save.Saplings);
            foreach (RanchLandTile tile in save.Tiles)
                if (RanchMap.BuildableLand(tile.Cell) && Enum.IsDefined(typeof(LandPlant), tile.Plant))
                    tiles.TryAdd(tile.Cell, tile);
        }
    }
}
