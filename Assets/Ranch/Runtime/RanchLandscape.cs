using UnityEngine;
using static BorderCollieRanch.RanchStage;
using static BorderCollieRanch.RanchMap;

namespace BorderCollieRanch
{
    internal static class RanchLandscape
    {
        const int Bark = 0x75432c, Wood = 0xb77643, Honey = 0xe8ac65, Gold = 0xffc241;
        const int Moss = 0x567b36, Leaf = 0x91b940, Stone = 0x868272;

        public static float Floor(Vector2 p)
        {
            if (p.x >= 16.8f && p.x <= 21.2f && Mathf.Abs(p.y - Lane) < BridgeHalf) return .13f;
            if (Field.Contains(p)) return .115f;
            return .043f;
        }

        public static void Build(RanchStage stage)
        {
            stage.Place(stage.Shape("河谷", m =>
            {
                m.Box(0x93b255, 8.5f, -.44f, 12, 17, .88f, 24, tag: 128);
                m.Box(0xa2bf64, 38.5f, -.44f, 12, 35, .88f, 24, tag: 128);
                m.Box(0x8aab53, 38.5f, .003f, 20.95f, 35, .01f, 6.1f, tag: 128);
                m.Box(0x348f9f, 19, -.32f, 12, 4, .16f, 24, tag: 0);
                m.Box(0xdab265, 8.5f, .008f, Lane, 17, .02f, 1.97f);
                m.Box(0xdab265, 22, .008f, Lane, 2, .02f, 1.97f);
                m.Oval(0xdab265, 23, 0, Lane, 3, .042f, 2);
                m.Box(0xdab265, 7.6f, .01f, 4.3f, 1.8f, .02f, 8.5f);
                m.Box(0xc6b26c, 5.94f, .018f, 13, 7.08f, .031f, 6.98f);
                m.Box(0xd8bc87,Trike.x,.016f,4.72f,3.18f,.024f,9.44f);
                m.Box(0x828688,Trike.x,.032f,4.72f,2.79f,.018f,9.44f);
                for(int i=0;i<5;i++) m.Box(0xfcd692,Trike.x,.046f,.48f+i*1.85f,.075f,.014f,.85f);
                for(int s=-1;s<=1;s+=2) m.Box(0xffe4ac,Trike.x+1.27f*s,.046f,4.72f,.065f,.014f,9.44f);
                var random = new System.Random(403);
                float R() => (float)random.NextDouble();
                for (int i = 0; i < 420; i++)
                {
                    float x = R() * 16.9f, z = Lane + (R() - .5f) * 2.1f;
                    if (i < 115) { x = 7.6f + (R() - .5f) * 1.9f; z = R() * 8; }
                    if (i >= 115 && i < 285) { x = 2.55f + R() * 6.8f; z = 9.65f + R() * 6.7f; }
                    m.Box(i % 3 == 0 ? 0xe7c482 : 0xc79859, x, .035f, z, .045f + .21f * R(), .009f, .037f + .075f * R(), yaw: R() * 30 - 15);
                }
                for (int i = 0; i < 24; i++)
                {
                    int s = i % 2 * 2 - 1;
                    float x = 19 + s * 1.99f;
                    m.Box(0x748343, x, .005f, i / 2 * 2 + 1, .16f, .09f, 2);
                }
            }));
            stage.Place(stage.Shape("浅滩和木桥", Bridge));
            stage.Place(stage.Shape("农舍", Cottage), at: At(new(5.65f, 18.16f)));
            stage.Place(stage.Shape("集市摊位", Stall), at: At(Market));
            stage.Place(stage.Shape("田垄", m =>
            {
                m.Box(0x784329, 13.5f, .041f, 16.075f, 4.61f, .084f, 3.45f);
                for (int j = 0; j < 4; j++)
                {
                    float z = CropPlantPosition(j * 6).y;
                    m.Box(0x995937, 13.5f, .097f, z, 4.4f, .073f, .62f);
                    m.Box(0xc4814e, 13.5f, .139f, z + .235f, 4.33f, .025f, .093f);
                    for (int i = 0; i < 20; i++)
                        m.Box(i % 2 == 0 ? 0x784832 : 0xb77445, 11.5f + i * .21f, .138f, z + .17f * Mathf.Sin(i * 52 + j), .093f, .028f, .058f);
                }
            }));
            stage.Place(stage.Shape("食槽和路牌", Landmarks));
            var rng = new System.Random(152);
            for (int strip = 0; strip < 7; strip++)
            {
                int left = strip * 8;
                stage.Place(stage.Shape("野花与灌木" + left, m => Scatter(m, left, rng)));
            }
            var tree = stage.Shape("榆树", Tree);
            for (int i = 0; i < 50; i++)
            {
                float x = .7f + (i % 25) * 2.27f + (float)rng.NextDouble() * .7f;
                if (x > 16 && x < 22 || i % 7 == 4 || i < 25 && Mathf.Abs(x-Trike.x)<2.32f) continue;
                float z = (i < 25 ? .55f : 21.65f) + (float)rng.NextDouble() * .87f;
                var t = stage.Place(tree, at: new(x, 0, z));
                t.localScale = Vector3.one * (.78f + .49f * (float)rng.NextDouble());
                t.localRotation = Quaternion.Euler(0, i * 57, 0);
            }
        }

        static void Scatter(RanchModel m, int left, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            for (int i = 0; i < 430; i++)
            {
                float x = left + R() * 8, z = R() * 24;
                if (Mathf.Abs(x-Trike.x)<1.87f && z < 10 || x > 16.87f && x < 21.13f || x < 10 && z > 9 && z < 20 ||
                   x < 23.8f && Mathf.Abs(z - Lane) < 1.19f || x > 6.55f && x < 8.7f && z < 9 ||
                   Field.Contains(new Vector2(x, z))) continue;
                if (i < 9 && !BuildableLand(new((int)x, (int)z)))
                {
                    m.Oval(Moss, x, .21f, z, 1.07f, .78f, .88f);
                    m.Oval(0x739a3b, x - .23f, .27f, z, .69f, .75f, .8f);
                    m.Oval(Leaf, x + .29f, .26f, z - .075f, .58f, .56f, .67f);
                }
                else if (i < 25)
                    m.Oval(i % 2 == 0 ? 0x9c956e : 0xb6af83, x, .025f, z, .12f + R() * .31f, .21f, .28f, 6, 3);
                else if (i < 78)
                {
                    for (int j = -1; j <= 1; j++)
                    {
                        float a = x + j * .092f, b = z + R() * .19f;
                        m.Box(0x749232, a, .077f, b, .04f, .18f, .043f);
                        m.Oval(i % 4 == 0 ? 0xff9461 : j == 0 ? Gold : 0xfff4bc, a, .166f, b, .102f, .092f, .103f, 5, 3);
                    }
                }
                else
                    m.Box(i % 3 == 0 ? 0xc4d868 : 0x8bae45, x, .014f, z, .04f + .133f * R(), .02f, .062f, yaw: R() * 90);
            }
        }

        static void Bridge(RanchModel m)
        {
            var rng = new System.Random(75);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 70; i++)
                {
                    float z = i * .342f;
                    if (Mathf.Abs(z - Lane) < 1.38f) continue;
                    float x = 19 + s * (1.846f + (float)rng.NextDouble() * .18f);
                    m.Oval(i % 3 == 0 ? 0xbaba96 : 0x7a8f78, x, -.127f, z, .25f + .06f * (i % 5), .42f, .51f, 7, 4);
                    if (i % 5 == 0)
                        for (int j = -1; j <= 1; j++)
                            m.Beam(j == 1 ? Leaf : Moss, new(x, 0, z), new(x + j * .125f, .47f + j * .11f, z), .105f, .014f, 4);
                }
                float edge = Lane + s * BridgeHalf;
                m.Box(Bark, 19, -.055f, edge, 4.6f, .24f, .18f);
                m.Box(Wood, 19, .4f, edge, 4.53f, .13f, .1f);
                for (int j = 0; j < 6; j++) Post(m, 16.85f + .86f * j, edge);
            }
            for (int i = 0; i < 16; i++)
            {
                float x = 16.89f + i * .28f;
                m.Box(i % 3 == 0 ? 0xcf8c50 : 0xe2a967, x, .046f, Lane, .268f, .17f, 2.45f);
                m.Box(0xbf8146, x + .042f, .134f, Lane + .32f * Mathf.Sin(i), .018f, .01f, 1.25f);
                for (int s = -1; s <= 1; s += 2) m.Box(Bark, x, .14f, Lane + s * 1.03f, .045f, .018f, .046f);
            }
        }

        static void Cottage(RanchModel m)
        {
            m.Occluder = true;
            m.Box(Bark, 0, .19f, 0, 4.26f, .38f, 1.83f);
            m.Box(0xffd898, 0, 1.02f, 0, 4.1f, 1.73f, 1.72f);
            for (int i = 0; i < 7; i++)
                m.Box(0xe5ad69, 0, .34f + i * .235f, -.862f, 4.1f, .035f, .025f);
            m.Box(Bark, 0, .78f, -.93f, 1, 1.56f, .16f);
            for (int j = -2; j <= 2; j++) m.Box(Wood, j * .161f, .732f, -1.023f, .152f, 1.43f, .06f);
            m.Oval(Gold, .26f, .69f, -1.09f, .125f, .13f, .12f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 1.27f;
                m.Box(Bark, s * 2, .99f, -.88f, .16f, 1.92f, .15f);
                m.Box(Bark, x, 1.09f, -.9f, .85f, .91f, .13f);
                m.Box(0x66979a, x, 1.09f, -.98f, .68f, .74f, .04f);
                m.Box(Honey, x, 1.09f, -1.02f, .06f, .76f, .06f);
                m.Box(Honey, x, 1.09f, -1.02f, .71f, .065f, .06f);
                m.Box(Wood, x, .62f, -1.02f, 1, .17f, .26f);
                for (int j = -2; j <= 2; j++)
                    m.Oval(j % 2 == 0 ? 0xe45438 : Leaf, x + j * .16f, .76f, -1.12f, .19f, .21f, .22f);
                m.Box(Bark, 0, 2.22f, .634f * s, 4.74f, .19f, 1.59f, s * 33);
                for (int i = 0; i < 14; i++)
                    for (int j = 0; j < 4; j++)
                        m.Box((i + j) % 4 == 0 ? 0xc55032 : 0xdb6839, (i - 6.5f) * .331f, 2.72f - j * .216f, s * (.19f + j * .325f), .324f, .14f, .405f, s * 33);
            }
            m.Box(0xfb9652, 0, 2.817f, 0, 4.74f, .18f, .18f);
            m.Box(Stone, 1.43f, 2.83f, .49f, .49f, 1.28f, .49f);
            m.Box(0x63574c, 1.43f, 3.48f, .49f, .65f, .19f, .62f);
            m.Box(0x473631, 1.43f, 3.58f, .49f, .41f, .02f, .39f);
        }

        static void Stall(RanchModel m)
        {
            m.Occluder = true;
            m.Box(Bark, 0, .34f, 0, 3.94f, .68f, .79f);
            for (int j = -7; j <= 7; j++) m.Box(Wood, j * .25f, .38f, -.395f, .224f, .68f, .06f);
            m.Box(Honey, 0, .735f, 0, 4.09f, .12f, 1);
            for (int s = -1; s <= 1; s += 2) m.Box(Bark, s * 1.83f, 1.08f, .69f, .14f, 2.16f, .14f);
            for (int i = -3; i <= 3; i++)
            {
                int stripe = i % 2 == 0 ? 0xffe6a0 : i == 1 ? 0x499494 : 0xd95640;
                m.Box(stripe, i * .595f, 2.37f, 1.34f, .596f, .14f, 1.57f, -19);
                m.Box(stripe, i * .595f, 2.02f, .592f, .594f, .31f, .126f);
                m.Oval(stripe, i * .595f, 1.884f, .592f, .59f, .203f, .13f);
            }
            for (int j = 0; j < 4; j++)
            {
                float x = -1.39f + .92f * j;
                m.Box(Bark, x, .84f, 0, .86f, .15f, .74f);
                for (int k = 0; k < 6; k++)
                    m.Oval(j == 0 ? Leaf : j == 2 ? 0xd94a28 : Gold, x + (k % 3 - 1) * .234f, .974f, k / 3 * .28f - .15f, .26f, .28f, .26f);
            }
        }

        static void Landmarks(RanchModel m)
        {
            Sign(PenSign, 0x855538); Sign(FieldSign, 0x99552e); Sign(PastureSign, 0x3a6c46);
            Sign(HillSign, 0x606836); Sign(BridgeSign, 0x506d70);
            Sign(Trike + new Vector2(2.38f, .38f), 0x327578);
            Sign(MarketSign, 0xa6402f, 2.1f);
            Sign(HouseDoor + Vector2.up * 2.3f, 0x855538, 2.52f);
            Sign(new Vector2(47, 17.6f), 0x3a6c46);
            void Sign(Vector2 p, int color, float lift = 0)
            {
                p.y -= lift * .6f;
                if (lift == 0) m.Box(Bark, p.x, .34f, p.y - .39f, .15f, .74f, .138f);
                m.Box(Honey, p.x, .72f + lift, p.y - .42f, 1.77f, .177f, .66f, -34);
                m.Box(color, p.x, .785f + lift, p.y - .47f, 1.65f, .116f, .544f, -34);
                for (int s = -1; s <= 1; s += 2) m.Oval(Gold, p.x + s * .72f, .85f + lift, p.y - .513f, .078f, .078f, .078f);
            }
            float x = Trough.x, z = Trough.y;
            m.Box(Bark, x, .23f, z, 1.83f, .46f, .61f);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(Honey, x, .51f, z + .28f * s, 1.85f, .12f, .084f);
                m.Box(Wood, x + s * .88f, .51f, z, .12f, .15f, .624f);
            }
            for (int i = -4; i <= 4; i++) m.Oval(Gold, x + i * .166f, .469f, z, .23f, .17f, .38f);
        }

        static void Post(RanchModel m, float x, float z)
        {
            m.Box(Wood, x, .356f, z, .203f, .79f, .197f);
            m.Box(Bark, x, .58f, z, .22f, .081f, .216f);
            m.Box(Honey, x, .759f, z, .214f, .066f, .212f);
        }

        public static void Fence(RanchModel m, bool expanded)
        {
            float west = PenWest(expanded);
            Edge(west, PenNorth, PenEast, PenNorth);
            Edge(west, PenSouth, 4.5f, PenSouth);
            Edge(5.5f, PenSouth, PenEast, PenSouth);
            Edge(west, PenSouth, west, PenNorth);
            Edge(PenEast, PenSouth, PenEast, Lane - BridgeHalf);
            Edge(PenEast, Lane + BridgeHalf, PenEast, PenNorth);
            m.Box(Stone, 5, .071f, PenSouth, .89f, .13f, .33f);
            if (expanded) m.Box(0xc6b26c, 1.69f, .02f, 13, 1.4f, .03f, 6.98f);
            void Edge(float x, float z, float endX, float endZ)
            {
                Vector3 start = new(x, 0, z), end = new(endX, 0, endZ);
                int n = Mathf.CeilToInt((end - start).magnitude / 1.02f);
                Vector3 step = (end - start) / n;
                for (int j = 0; j <= n; j++)
                {
                    Vector3 p = start + j * step;
                    Post(m, p.x, p.z);
                    if (j == n) break;
                    for (int k = 1; k <= 2; k++)
                    {
                        var a = p + k * .275f * Vector3.up;
                        var middle = a + step * .5f - Vector3.up * .087f;
                        m.Beam(0xbe8657, a, middle, .074f);
                        m.Beam(0xbe8657, middle, a + step, .074f);
                    }
                }
            }
        }

        public static void GatePanel(RanchModel m)
        {
            for (int i = -2; i <= 2; i++) m.Box(Wood, 0, .499f, i * .46f, .197f, .904f, .182f);
            m.Box(Bark, 0, .28f, 0, .218f, .146f, 2.34f);
            m.Box(Honey, 0, .81f, 0, .22f, .168f, 2.34f);
            m.Box(Gold, 0, .68f, 0, .285f, .141f, .24f);
        }

        public static void Tree(RanchModel m)
        {
            m.Occluder = true;
            m.Beam(Bark, Vector3.zero, new(0, 1.8f, 0), .35f, .197f, 8);
            for (int s = -1; s <= 1; s += 2)
                m.Beam(Wood, new(0, .71f, 0), new(.67f * s, 1.51f, 0), .18f, .12f);
            m.Oval(0x507733, 0, 1.61f, 0, 2.06f, 1.52f, 1.84f, 9);
            m.Oval(0x77a239, -.53f, 1.94f, .024f, 1.49f, 1.38f, 1.58f, 9);
            m.Oval(0x689337, .64f, 1.86f, -.025f, 1.33f, 1.21f, 1.52f, 9);
            m.Oval(Leaf, .084f, 2.31f, .081f, 1.62f, 1.21f, 1.49f, 9);
        }

        public static void Crop(RanchModel m, bool corn, bool ripe)
        {
            for (int j = -1; j <= 1; j++)
            {
                float x = j * .156f, h = j == 0 ? 1.06f : .84f, z = j * .103f;
                m.Beam(ripe && !corn ? Honey : Moss, new(x * .54f, 0, z), new(x, h, z), .065f, .04f, 5);
                for (int s = -1; s <= 1; s += 2)
                    m.Beam(ripe && !corn ? 0xf6ac31 : Leaf, new(x, .26f, z), new(x + .183f * s, .66f, z + .14f * s), .126f, .013f, 4);
                if (ripe)
                    m.Oval(j == 0 ? 0xffdc56 : Gold, x, h - .097f, z, corn ? .226f : .131f, .4f, .157f, 6, 4);
            }
        }

        public static void Entrance(RanchModel m)
        {
            m.Oval(0x38353a, 0, .16f, 0, 1.58f, .41f, 1.18f);
            for (int i = -3; i <= 3; i++)
            {
                float a = i * .48f;
                m.Oval(i % 2 == 0 ? Stone : 0x655d53, .796f * Mathf.Sin(a), .53f, .67f * Mathf.Cos(a), .62f, .94f, .54f);
            }
            m.Box(Honey, 0, .97f, .186f, 1.77f, .19f, .26f);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(Bark, .608f * s, .46f, .14f, .16f, .96f, .23f);
                m.Oval(Gold, s * .62f, .79f, -.02f, .18f, .23f, .22f);
            }
        }
    }
}
