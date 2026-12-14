using System;
using UnityEngine;

namespace BorderCollieRanch
{
    public enum MarketGoods { Melon, MelonSeed, Meal, DogFood, WheatSeed, CornSeed, Feed, Sapling, Pumpkin }

    [Serializable]
    public sealed class RanchTownState
    {
        public const int Capacity = 6, CustomersPerSite = 3;
        public static readonly Vector2 Start = new(8, 3.1f);
        public static readonly string[] Sites = { "桂花小区", "南门街", "滨河公园" };
        public static readonly string[] Stalls = { "西瓜", "瓜种", "热饭", "狗粮", "麦种", "玉米种", "羊饲料", "树苗", "南瓜" };
        public static Vector2 Site(int i) => new(8 + 9 * i, 16);
        public static Vector2 Stall(int i) => i == (int)MarketGoods.Pumpkin ? new(54, 16) : new(35 + 4.3f * (i % 4) + (i % 4 >= 2 ? 1.8f : 0), 16 + 6 * (i / 4));

        // Cargo is the part of the farm's melon inventory physically on this trip.
        public int Cargo, PumpkinCargo;
        public int Load => Cargo + PumpkinCargo;
        public Vector2 Position = Start;
        public float Heading = 180, Minutes = 360;
        public int[] Served = new int[3];
        public float[] Closed = new float[3];
        public int Selling = -1, Patrol = -1;
        public float InspectionIn = -1, Approach, Arrival;
        public bool MarketOpen => Minutes >= 60 && Minutes < 240;
        public int SiteHere => Nearest(3, Site, 2.2f);
        public int StallHere => Nearest(Stalls.Length, Stall, 2.12f);
        public bool AtMarket => Position.x >= 31;
        public int Total => Served[0] + Served[1] + Served[2];
        public int Demand(int site) => Served[site] >= CustomersPerSite ? 0 : Served[site] == 1 ? 2 : 1;
        public int Price(int day, int site) => 3 + (day + site + Served[site]) % 3;

        int Nearest(int count, Func<int, Vector2> point, float range)
        {
            for (int i = 0; i < count; i++)
                if ((Position - point(i)).sqrMagnitude < range * range) return i;
            return -1;
        }

        public RanchTownState Copy()
        {
            var snapshot = (RanchTownState)MemberwiseClone();
            snapshot.Served = (int[])Served.Clone();
            snapshot.Closed = (float[])Closed.Clone();
            return snapshot;
        }

        public bool Valid(int stock, int pumpkins)
        {
            if (Served?.Length != 3 || Closed?.Length != 3 || Cargo < 0 || Cargo > Capacity || PumpkinCargo < 0 || PumpkinCargo > pumpkins || Load > Capacity || Cargo > stock ||
                Selling is < -1 or > 2 || Patrol is < -1 or > 2 || !(Minutes >= 0 && Minutes < 1440) ||
                !OnRoad(Position)) return false;
            for (int i = 0; i < 3; i++) if (Served[i] is < 0 or > CustomersPerSite || Closed[i] < 0) return false;
            return true;
        }

        public void Depart(int stock)
        {
            Cargo = Mathf.Min(stock, Capacity);
            PumpkinCargo = 0;
            Position = Start;
            Heading = 180;
            Selling = -1;
        }

        public static bool OnRoad(Vector2 p)
        {
            if (p.x >= 6.7f && p.x <= 9.3f && p.y >= 1.8f && p.y <= 16) return true;
            if (p.x >= 3 && p.x <= 55 && p.y >= 14.6f && p.y <= 17.1f) return true;
            if (p.x < 31 || p.x > 53 || p.y < 16 || p.y > 23.15f) return false;
            return p.y >= 20.65f || p.x <= 32.35f || p.x >= 52 || Mathf.Abs(p.x - 42.35f) < .91f;
        }

        public void Ride(Vector2 delta)
        {
            Vector2 old = Position;
            if (OnRoad(Position + Vector2.right * delta.x)) Position.x += delta.x;
            if (OnRoad(Position + Vector2.up * delta.y)) Position.y += delta.y;
            if (Position == old) return;
            Selling = -1;
            var d = Position - old;
            Heading = Mathf.Atan2(-d.x, -d.y) * Mathf.Rad2Deg;
        }

        public bool SetUp()
        {
            int i = SiteHere;
            if (i < 0 || Selling >= 0 || Closed[i] > 0 || Cargo < Demand(i) || Demand(i) == 0 || Patrol == i) return false;
            Selling = i;
            Position = Site(i);
            Heading = -68;
            Arrival = 1.1f;
            if (InspectionIn < 0) InspectionIn = UnityEngine.Random.Range(3.5f, 10.5f);
            return true;
        }

        // Only the vendor still set up when the inspector arrives is caught.
        internal bool Tick(float dt)
        {
            Minutes = Mathf.Repeat(Minutes + dt * 3, 1440);
            Arrival = Mathf.Max(0, Arrival - dt);
            for (int i = 0; i < Closed.Length; i++) Closed[i] = Mathf.Max(0, Closed[i] - dt);
            if (Patrol >= 0)
            {
                Approach = Mathf.Max(0, Approach - dt);
                if (Approach > 0) return false;
                Closed[Patrol] = 28;
                if (Selling == Patrol)
                {
                    Selling = -1;
                    Heading = -35;
                    Position = Site(Patrol) + new Vector2(.9f, -1.35f);
                    Patrol = -1;
                    return true;
                }
                Patrol = -1;
            }
            if (Selling < 0) return false;
            InspectionIn -= dt;
            if (InspectionIn <= 0)
            {
                Patrol = Selling;
                Approach = 2.5f;
                InspectionIn = UnityEngine.Random.Range(4f, 12f);
            }
            return false;
        }

        public void WaitForOpening()
        {
            if (!AtMarket || MarketOpen) return;
            Minutes = 60;
            Array.Clear(Closed, 0, Closed.Length);
            Patrol = -1;
        }
    }
}
