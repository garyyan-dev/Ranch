using UnityEngine;

namespace BorderCollieRanch
{
    public static class RanchMap
    {
        public const int OriginalWidth = 36;
        public const int Width = 56;
        public const int Height = 24;
        public const int Ppu = 16;
        public const int ViewWidthPixels = 416;
        public const int ViewHeightPixels = 234;
        public const int CropColumns = 6;
        public const int CropPlantCount = CropColumns * 4;
        const int GrassColumns = 11;
        const int EastGrassColumns = 17;
        const int GrassRows = 10;
        public const int OriginalGrassPatchCount = GrassColumns * GrassRows;
        public const int GrassPatchCount = OriginalGrassPatchCount + EastGrassColumns * GrassRows;
        public const float Lane = 12.25f;
        public const float WestBank = 17f;
        public const float EastBank = 21f;
        public const float PenEast = 9.5f;
        public const float PenSouth = 9.5f;
        public const float PenNorth = 16.5f;
        public const float BridgeHalf = 1.25f;
        public static readonly Vector2 Gate = new(PenEast, Lane);
        public static readonly Vector2 Trough = new(4.07f, 15.13f);
        public static readonly Vector2 Trike = new(11.85f, 6.3f);
        public static readonly Vector2 Market = new(8.1f, 6.75f);
        public static readonly Vector2 HouseDoor = new(5.65f, 17.25f);
        static readonly Rect HouseWall = Rect.MinMaxRect(3.56f, 17.28f, 7.75f, 19.02f);
        public static readonly Vector2 PlayerStart = new(10.65f, 11.3f);
        public static readonly Vector2 DogStart = new(10.5f, 10.15f);
        public static readonly Rect Field = Rect.MinMaxRect(11.2f, 14.35f, 15.8f, 17.8f);
        static readonly Rect FieldEdge = Rect.MinMaxRect(Field.xMin - .9f, Field.yMin - .9f, Field.xMax + .9f, Field.yMax + .9f);
        const float MeadowStart = 35.25f;
        public static readonly Rect Pasture = Rect.MinMaxRect(22.2f, 5.4f, Width - .75f, 21.55f);
        public static readonly Vector2 HillLookout = new(30f, 19.5f);
        public static readonly Vector2 PenSign = new(5.95f, 15.46f);
        public static readonly Vector2 FieldSign = new(13.5f, 18.16f);
        public static readonly Vector2 BridgeSign = new(19f, 13.83f);
        public static readonly Vector2 PastureSign = new(27.2f, 16.25f);
        public static readonly Vector2 MarketSign = new(8.1f, 9.05f);
        public static readonly Vector2 HillSign = new(29.7f, 21.55f);
        public static readonly Vector2 HillGate = new(HillSign.x, Pasture.yMin + Pasture.height * .8f);
        public static bool NearHillGate(Vector2 p) => (p - HillGate).sqrMagnitude <= 1.85f * 1.85f;
        public static Vector2 BelowHill(Vector2 at) => at.x >= EastBank ? new(at.x, Mathf.Min(at.y, HillGate.y - .5f)) : at;
        public static bool OnHill(int patch) => (patch < OriginalGrassPatchCount ? patch / GrassColumns :
            (patch - OriginalGrassPatchCount) / EastGrassColumns) >= 8;

        public static bool OnHill(Vector2 position)
        {
            int patch = GrassPatchAt(position);
            return patch >= 0 && OnHill(patch);
        }

        public static bool NearGate(Vector2 position) =>
            Mathf.Abs(position.x - PenEast) < 1.8f && Mathf.Abs(position.y - Lane) < 1.45f;

        public static bool NearField(Vector2 position) => FieldEdge.Contains(position);
        public static bool NearHouse(Vector2 position) => position.y >= PenNorth + .24f && position.y <= HouseDoor.y + .28f &&
            (position - HouseDoor).sqrMagnitude <= 1.1f * 1.1f;

        public static float PenWest(bool expanded) => expanded ? 1f : 2.4f;

        public static Vector2 CropPlantPosition(int index) =>
            new(11.62f + (index % CropColumns) * .72f, 14.69f + (index / CropColumns) * .83f);

        public static Vector2Int LandCell(Vector2 position) => Vector2Int.FloorToInt(position);
        public static Vector2 LandCenter(Vector2Int cell) => (Vector2)cell + new Vector2(.5f, .5f);
        public static bool BuildableLand(Vector2Int cell) => cell.x >= 28 && cell.x < Width - 1 &&
            cell.y >= 6 && cell.y <= 20;

        public static Vector2 GrassPatchPosition(int index)
        {
            bool east = index >= OriginalGrassPatchCount;
            int columns = east ? EastGrassColumns : GrassColumns;
            int relative = east ? index - OriginalGrassPatchCount : index;
            float min = east ? MeadowStart : Pasture.xMin;
            float max = east ? Pasture.xMax : MeadowStart;
            return new Vector2(min + (relative % columns + .5f) * (max - min) / columns,
                Pasture.yMin + (relative / columns + .5f) * Pasture.height / GrassRows);
        }

        public static int GrassPatchAt(Vector2 position)
        {
            if (!Pasture.Contains(position))
                return -1;
            bool east = position.x >= MeadowStart;
            int columns = east ? EastGrassColumns : GrassColumns;
            float min = east ? MeadowStart : Pasture.xMin;
            float max = east ? Pasture.xMax : MeadowStart;
            int column = Mathf.Min(columns - 1, (int)((position.x - min) / (max - min) * columns));
            int row = Mathf.Min(GrassRows - 1, (int)((position.y - Pasture.yMin) / Pasture.height * GrassRows));
            return (east ? OriginalGrassPatchCount : 0) + row * columns + column;
        }

        public static bool InPen(Vector2 point, bool expanded) =>
            point.x > PenWest(expanded) + .2f && point.x < PenEast - .27f &&
            point.y > PenSouth + .16f && point.y < PenNorth - .16f;

        public static bool Walkable(Vector2 pos, float radius, RanchSession session, bool sheep)
        {
            if (pos.x < radius + .35f || pos.x > Width - radius - .35f ||
                pos.y < radius + .35f || pos.y > Height - radius - .35f)
                return false;

            if (!session.HillUnlocked && pos.x >= EastBank && pos.y > HillGate.y - radius)
                return false;

            if (pos.x > WestBank - radius && pos.x < EastBank + radius &&
                Mathf.Abs(pos.y - Lane) > BridgeHalf - radius)
                return false;

            if (pos.x > HouseWall.xMin - radius && pos.x < HouseWall.xMax + radius &&
                pos.y > HouseWall.yMin - radius && pos.y < HouseWall.yMax + radius)
                return false;

            float margin = radius + .06f;
            float west = PenWest(session.Expanded);
            if (pos.y > PenSouth - margin && pos.y < PenNorth + margin)
            {
                if (Mathf.Abs(pos.x - west) < margin)
                    return false;
                if (Mathf.Abs(pos.x - PenEast) < margin &&
                    (!(session.GateOpen || !sheep && session.ServiceGateOpen) || Mathf.Abs(pos.y - Lane) > BridgeHalf - margin))
                    return false;
            }

            if (pos.x > west - margin && pos.x < PenEast + margin)
            {
                if (Mathf.Abs(pos.y - PenNorth) < margin)
                    return false;
                if (Mathf.Abs(pos.y - PenSouth) < margin && (sheep || Mathf.Abs(pos.x - 5f) > .52f - margin))
                    return false;
            }

            return true;
        }

        public static Vector2 Move(Vector2 pos, Vector2 offset, float radius, RanchSession session, bool sheep)
        {
            if (Walkable(pos + offset, radius, session, sheep))
                return pos + offset;

            Vector2 x = pos + new Vector2(offset.x, 0);
            if (Walkable(x, radius, session, sheep))
                pos = x;
            Vector2 y = pos + new Vector2(0, offset.y);
            return Walkable(y, radius, session, sheep) ? y : pos;
        }

        public static Vector2 ClearClosedGate(Vector2 position, float radius, RanchSession session)
        {
            float margin = radius + .06f;
            if (session.GateOpen || session.ServiceGateOpen || Mathf.Abs(position.y - Lane) > BridgeHalf - margin ||
                Mathf.Abs(position.x - PenEast) >= margin)
                return position;

            position.x = PenEast + (position.x < PenEast ? -1f : 1f) * (margin + .02f);
            return position;
        }

        public static bool DirectPath(Vector2 from, Vector2 to, RanchSession session, float radius = .24f)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(from, to) / (radius == 0f ? .09f : .18f));
            for (int i = 1; i <= steps; i++)
                if (!Walkable(Vector2.Lerp(from, to, (float)i / steps), radius, session, false))
                    return false;
            return true;
        }

        public static Vector2 DogWaypoint(Vector2 from, Vector2 to, RanchSession session)
        {
            if (DirectPath(from, to, session))
                return to;

            float west = PenWest(session.Expanded);
            Vector2[] nodes =
            {
                from, to,
                new(west - .4f, PenSouth - .4f), new(PenEast + .4f, PenSouth - .4f),
                new(west - .4f, PenNorth + .4f), new(PenEast + .4f, PenNorth + .4f),
                new(5f, PenSouth - .45f), new(5f, PenSouth + .45f),
                new(PenEast - .45f, Lane), new(PenEast + .45f, Lane),
                new(WestBank - .5f, Lane), new(EastBank + .5f, Lane),
                new(HouseWall.xMin - .35f, HouseWall.yMin - .28f), new(HouseWall.xMax + .35f, HouseWall.yMin - .28f),
                new(HouseWall.xMin - .35f, HouseWall.yMax + .35f), new(HouseWall.xMax + .35f, HouseWall.yMax + .35f)
            };
            float[] distance = new float[nodes.Length];
            bool[] visited = new bool[nodes.Length];
            int[] first = new int[nodes.Length];
            for (int i = 1; i < nodes.Length; i++)
                distance[i] = float.PositiveInfinity;

            for (int i = 0; i < nodes.Length; i++)
            {
                int closest = -1;
                for (int j = 0; j < nodes.Length; j++)
                    if (!visited[j] && (closest < 0 || distance[j] < distance[closest]))
                        closest = j;
                if (closest < 0 || float.IsPositiveInfinity(distance[closest]))
                    break;
                if (closest == 1)
                    return nodes[first[1]];

                visited[closest] = true;
                for (int j = 1; j < nodes.Length; j++)
                {
                    if (visited[j])
                        continue;
                    float candidate = distance[closest] + Vector2.Distance(nodes[closest], nodes[j]);
                    if (candidate >= distance[j] || !DirectPath(nodes[closest], nodes[j], session))
                        continue;
                    distance[j] = candidate;
                    first[j] = closest == 0 ? j : first[closest];
                }
            }

            return from;
        }
    }
}
