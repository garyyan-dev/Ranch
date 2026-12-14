using System;
using System.Collections.Generic;
using UnityEngine;

namespace BorderCollieRanch
{
    public enum LandTool { Till, Wheat, Corn, Tree, Harvest, RestoreGrass, Fertilize, Melon }

    public enum LandPlant { None, Wheat, Corn, Tree, Melon }

    [Serializable]
    public struct RanchLandTile
    {
        public Vector2Int Cell;
        public LandPlant Plant;
        public int ReadyDay;
        public bool Fertilized;

        public string Name => Plant switch
        {
            LandPlant.Wheat => "小麦", LandPlant.Corn => "玉米", LandPlant.Melon => "西瓜",
            LandPlant.Tree => "树木", _ => "空地"
        };

        public bool ReadyToHarvest(int day) => Plant is (LandPlant.Wheat or LandPlant.Corn or LandPlant.Melon) && day >= ReadyDay;
    }

    [Serializable]
    public sealed class RanchLandSave
    {
        public int Saplings, Fertilizer, Wood;
        public bool AdvancedHoe;
        public List<RanchLandTile> Tiles;
    }

    internal sealed class RanchLand
    {
        public const int TreePrice = 5;
        public const int TreeDays = 3;
        public const int CropYield = 12;
        public const int WoodYield = 3;
        public const int WoodPrice = 2;
        public const int HoePrice = 12;
        public const int FertilizerPrice = 4;
        readonly Dictionary<Vector2Int, RanchLandTile> tiles = new();

        public int Saplings { get; private set; } = 2;
        public int Fertilizer { get; private set; }
        public int Wood { get; private set; }
        public bool AdvancedHoe { get; private set; }
        public IReadOnlyDictionary<Vector2Int, RanchLandTile> Tiles => tiles;
        public bool Occupied(Vector2Int cell) => tiles.ContainsKey(cell);

        public bool NearbyCrop(Vector2 position, int day, out RanchLandTile choice)
        {
            choice = default;
            float best = float.MaxValue;
            foreach (var tile in tiles.Values)
            {
                if (tile.Plant is LandPlant.None or LandPlant.Tree) continue;
                float distance = (RanchMap.LandCenter(tile.Cell) - position).sqrMagnitude;
                if (distance > 1.85f * 1.85f) continue;
                if (!tile.ReadyToHarvest(day)) distance += 4;
                if (distance >= best) continue;
                choice = tile;
                best = distance;
            }
            return choice.Plant != LandPlant.None;
        }

        // Projected stems and fruits extend above the soil into the adjoining row.
        public Vector2Int PickHarvestCell(Vector2 point, int day)
        {
            Vector2Int cell = RanchMap.LandCell(point);
            Vector2Int below = cell + Vector2Int.down;
            if (tiles.TryGetValue(below, out var crop) && crop.ReadyToHarvest(day))
            {
                var offset = point - RanchMap.LandCenter(below);
                if (offset.y < .82f && Mathf.Abs(offset.x) < .39f) return below;
            }
            return cell;
        }

        public void AddSapling() => Saplings++;
        public void AddFertilizer() => Fertilizer++;
        public void ConsumeFertilizer() => Fertilizer--;
        public void UpgradeHoe() => AdvancedHoe = true;
        public void SellWood() => Wood--;

        public void Dig(Vector2Int cell) => tiles.Add(cell, new RanchLandTile { Cell = cell });

        public void Sow(Vector2Int cell, LandPlant plant, int readyDay) =>
            tiles[cell] = new RanchLandTile { Cell = cell, Plant = plant, ReadyDay = readyDay };

        public void PlantTree(Vector2Int cell, int day)
        {
            Saplings--;
            Sow(cell, LandPlant.Tree, day + TreeDays);
        }

        public void RestoreGrass(Vector2Int cell) => tiles.Remove(cell);

        public void CutTree(Vector2Int cell)
        {
            tiles.Remove(cell);
            Wood += WoodYield;
        }

        public void Fertilize(Vector2Int cell, int day)
        {
            RanchLandTile tile = tiles[cell];
            tile.ReadyDay = Mathf.Max(day, tile.ReadyDay - 1);
            tile.Fertilized = true;
            tiles[cell] = tile;
            ConsumeFertilizer();
        }

        public (int grain, int melons) ReadyYield(int day)
        {
            int grain = 0, melons = 0;
            foreach (RanchLandTile tile in tiles.Values)
            {
                if (!tile.ReadyToHarvest(day)) continue;
                if (tile.Plant == LandPlant.Melon) melons += RanchSession.MelonYield;
                else grain += CropYield;
            }
            return (grain, melons);
        }

        public RanchLandSave Capture() => new()
        {
            Saplings = Saplings, Fertilizer = Fertilizer, Wood = Wood, AdvancedHoe = AdvancedHoe,
            Tiles = new List<RanchLandTile>(tiles.Values)
        };

        public void Restore(RanchLandSave save)
        {
            if (save == null || save.Tiles == null)
                return;
            Saplings = Mathf.Max(0, save.Saplings);
            Fertilizer = Mathf.Max(0, save.Fertilizer);
            Wood = Mathf.Max(0, save.Wood);
            AdvancedHoe = save.AdvancedHoe;
            foreach (RanchLandTile tile in save.Tiles)
                if (RanchMap.BuildableLand(tile.Cell) && Enum.IsDefined(typeof(LandPlant), tile.Plant))
                    tiles.TryAdd(tile.Cell, tile);
        }
    }
}
