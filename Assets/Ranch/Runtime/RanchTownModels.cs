using UnityEngine;

namespace BorderCollieRanch
{
    internal static class RanchTownModels
    {
        const int Wood = 0x9d5530, Cream = 0xffe6ae, Dark = 0x553832;

        public static void Melon(RanchModel m)
        {
            // Longitudinal bands follow the fruit's curved surface.
            Vector3 Point(int i, int j)
            {
                float a = i * Mathf.PI / 8, b = j * Mathf.PI / 8 - Mathf.PI / 2;
                return new Vector3(.37f * Mathf.Cos(a) * Mathf.Cos(b), .345f + .34f * Mathf.Sin(b), .37f * Mathf.Sin(a) * Mathf.Cos(b));
            }
            for (int i = 0; i < 16; i++)
                for (int j = 0; j < 8; j++)
                    m.Face(i % 2 == 0 ? 0x36804a : 0x98bc42, Point(i, j), Point(i, j + 1), Point(i + 1, j + 1), Point(i + 1, j));
            m.Beam(0x4f7731, new(0, .67f, 0), new(.075f, .79f, 0), .071f, .04f);
            m.Oval(0x6a9934, -.081f, .721f, 0, .22f, .054f, .135f);
        }

        public static void Pumpkin(RanchModel m) => PumpkinAt(m, 0, 0, 0);

        static void PumpkinAt(RanchModel m, float x, float y, float z)
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                m.Oval(i % 2 == 0 ? 0xff9229 : 0xf37916, x + .157f * Mathf.Cos(angle), y + .275f,
                    z + .157f * Mathf.Sin(angle), .411f, .53f, .411f, 8, 5);
            }
            m.Beam(0x4e7838, new(x, y + .42f, z), new(x + .06f, y + .68f, z), .12f, .061f);
            m.Oval(0x72983f, x - .09f, y + .55f, z, .24f, .055f, .125f);
        }

        public static GameObject Build(RanchStage stage)
        {
            var lights = RanchStage.Group("摊灯", stage.Root);
            stage.Place(stage.Shape("郊外公路", Road));
            stage.Place(stage.Shape("桂花小区", Residential));
            stage.Place(stage.Shape("南门街", Shops));
            stage.Place(stage.Shape("滨河公园", Park));
            stage.Place(stage.Shape("菜市场", Bazaar));
            var tree = stage.Shape("树木", RanchLandscape.Tree);
            void Tree(float x, float z, float size = 1)
            {
                var t = stage.Place(tree, at: new(x, .07f, z));
                t.localScale = Vector3.one * size;
                t.localRotation = Quaternion.Euler(0, x * 133, 0);
            }
            for (int i = 0; i < 5; i++)
            {
                Tree(4.33f, 1 + 2.55f * i, .78f);
                Tree(11.86f, 1.5f + 2.5f * i, .92f);
            }
            foreach (float x in new[] { 2.4f, 5.24f, 11.58f, 21.19f, 23.6f, 28.4f, 30.1f, 57.5f }) Tree(x, 19.86f);
            foreach (float x in new[] { 2.4f, 13.58f, 22.19f, 30.1f, 35.7f, 42.4f, 50.7f }) Tree(x, 10.94f, .84f);
            for (int i = 0; i < RanchTownState.Stalls.Length; i++)
            {
                var p = RanchTownState.Stall(i);
                stage.Place(stage.Shape("摊位" + i, m => Stand(m, i)), at: RanchStage.At(p + Vector2.up * 2.95f));
                var lamp = RanchStage.Group("暖灯", lights).gameObject.AddComponent<Light>();
                lamp.transform.localPosition = RanchStage.At(p + Vector2.up * 2.1f, 1.98f);
                lamp.type = LightType.Point;
                lamp.range = 4.15f;
                lamp.color = new Color(1, .77f, .49f);
                lamp.intensity = 4.4f;
                var merchant = RanchActor.Person(stage, "摊主" + i, i % 2 == 0 ? 0x479488 : 0xbc6947, i % 3 == 0 ? 0xca633d : 0x405c76, 0x985036);
                merchant.Root.localScale = Vector3.one * .88f;
                merchant.Move(p + new Vector2(.89f, 3.6f), Vector2.zero, -1, 0, .09f);
            }
            return lights.gameObject;
        }

        static void Road(RanchModel m)
        {
            m.Box(0x90b451, 29, -.29f, 15, 62, .58f, 33);
            m.Box(0xd6bf84, 8, .009f, 7, 5.64f, .018f, 15);
            m.Box(0x69767e, 8, .025f, 7, 4.73f, .022f, 15);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(Cream, 8 + s * 2.19f, .044f, 7, .069f, .012f, 15);
                for (int i = 0; i < 9; i++)
                {
                    float x = 8 + 2.63f * s;
                    m.Box(Wood, x, .39f, i * 1.54f, .14f, .79f, .14f);
                    m.Box(0xffd484, x, .8f, i * 1.54f, .17f, .093f, .17f);
                }
                m.Box(Wood, 8 + 2.63f * s, .48f, 6, .069f, .114f, 12);
                for (int j = 0; j < 8; j++)
                {
                    m.Box(0x81993d, 8 + s * 6.47f, .026f, 1.52f * j + .6f, 3.1f, .054f, 1.42f);
                    for (int k = 0; k < 9; k++) m.Oval(j % 2 == 0 ? 0xf7bf44 : 0x679439, 8 + s * (5.42f + k % 3 * .76f), .3f, 1.52f * j + .29f + k / 3 * .44f, .58f, .67f, .46f, 6, 4);
                }
            }
            for (int i = 0; i < 7; i++) m.Box(0xf5c450, 8, .044f, i * 2.1f, .1f, .012f, 1.08f);
            for (int i = 0; i < 2; i++)
                for (int s = -1; s <= 1; s += 2) m.Box(Cream, 8 + .34f * s, .052f, 7.55f + .59f * i, .82f, .013f, .16f, yaw: s * 33);

            m.Box(0xcab69a, 28, .015f, 16, 56, .038f, 7.5f);
            m.Box(0x727c82, 28, .037f, 16, 56, .02f, 4.72f);
            for (int j = 0; j < 56; j++)
            {
                if (j < 6 || j >= 10) m.Box(Cream, j + .5f, .067f, 13.61f, .974f, .097f, .21f);
                m.Box(Cream, j + .5f, .067f, 18.39f, .974f, .097f, .21f);
                if (j % 2 == 0) m.Box(0xfbe19e, j + .5f, .055f, 15.5f, 1, .01f, .074f);
                if (j % 8 == 1 || j % 8 == 4)
                {
                    if (j < 6 || j > 10) Planter(m, j, 12.93f);
                }
            }
            for (int i = 0; i < 3; i++)
            {
                float x = RanchTownState.Site(i).x;
                for (int j = 0; j < 8; j++) m.Box(0xf6ebca, x + 4.35f, .058f, 13.99f + j * .56f, 1.16f, .013f, .255f);
                m.Box(0x488b79, x, .058f, 16.41f, 3.46f, .015f, 2.97f);
                for (int s = -1; s <= 1; s += 2)
                {
                    m.Box(Cream, x + 1.67f * s, .069f, 16.41f, .069f, .012f, 2.95f);
                    m.Box(Cream, x, .069f, 16.41f + 1.44f * s, 3.4f, .012f, .06f);
                }
                Lamp(m, x - 2.9f, 18.88f);
                Lamp(m, x + 3, 12.51f);
            }
        }

        static void Planter(RanchModel m, float x, float z)
        {
            m.Box(0xa7643e, x, .23f, z, 2.44f, .41f, .78f);
            for (int i = -2; i <= 2; i++)
            {
                m.Oval(0x5d883c, x + i * .47f, .52f, z, .72f, .6f, .76f);
                m.Oval(i % 2 == 0 ? 0xff7254 : 0xffcc57, x + i * .47f, .796f, z, .238f, .273f, .26f);
            }
        }

        static void Lamp(RanchModel m, float x, float z)
        {
            m.Box(0x374451, x, 1.17f, z, .133f, 2.34f, .14f);
            m.Box(0x384952, x, .21f, z, .34f, .39f, .39f);
            m.Box(0xffdc87, x, 2.48f, z, .385f, .54f, .38f);
            m.Beam(0x365259, new(x, 2.72f, z), new(x, 3.04f, z), .89f, .061f, 4);
        }

        static void Residential(RanchModel m)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 8 + side * 4.05f;
                m.Box(0xe4ac78, x, 2.47f, 22.07f, 5.29f, 4.9f, 3.8f);
                for (int j = 0; j < 3; j++)
                {
                    m.Box(Cream, x, 1.45f * j + .34f, 20.14f, 5.33f, .178f, .45f);
                    for (int k = -1; k <= 1; k++) Window(m, x + 1.52f * k, 1.09f + j * 1.45f, 20.11f);
                }
                m.Box(0xb35239, x, 5, 22.07f, 5.66f, .33f, 4.15f);
                m.Box(Dark, 8 + side * 1.43f, 1.33f, 19.57f, .41f, 2.65f, .41f);
                Planter(m, 8 + side * 2.59f, 19.18f);
            }
            m.Box(0xa24634, 8, 2.67f, 19.57f, 3.92f, .37f, 1.05f);
            m.Box(Cream, 8, 2.4f, 19.57f, 3.64f, .16f, .98f);
            m.Box(0xc6ab7b, 8, .042f, 22.34f, 2.68f, .08f, 5.55f);
            for (int j = -4; j <= 4; j++) m.Box(0x40635b, 8 + j * .304f, .61f, 19.58f, .087f, 1.18f, .083f);
            m.Box(0x40635b, 8, 1.07f, 19.58f, 2.81f, .114f, .1f);
        }

        static void Window(RanchModel m, float x, float y, float z)
        {
            m.Box(Dark, x, y, z, 1.01f, .97f, .18f);
            m.Box(0x699aa9, x, y, z - .105f, .845f, .8f, .088f);
            m.Box(Cream, x, y, z - .18f, .062f, .91f, .057f);
            m.Box(Cream, x, y, z - .18f, .91f, .064f, .057f);
        }

        static void Shops(RanchModel m)
        {
            int[] colors = { 0xbc503b, 0x358580, 0xdc9136 };
            for (int i = 0; i < 3; i++)
            {
                float x = 13.84f + i * 3.18f;
                m.Box(i == 1 ? 0xffdb94 : 0xf2ba88, x, 1.84f, 21.39f, 3.16f, 3.67f, 3.52f);
                m.Box(colors[i], x, 3.66f, 21.39f, 3.24f, .34f, 3.74f);
                for (int s = -1; s <= 1; s += 2) Window(m, x + s * .691f, 2.81f, 19.59f);
                m.Box(Dark, x, .88f, 19.54f, 1.04f, 1.79f, .19f);
                m.Box(0x70989b, x, .88f, 19.41f, .92f, 1.49f, .091f);
                for (int j = -3; j <= 3; j++)
                {
                    int c = j % 2 == 0 ? Cream : colors[i];
                    m.Box(c, x + j * .451f, 2, 19.18f, .455f, .156f, 1.04f, -15);
                    m.Oval(c, x + j * .451f, 1.8f, 18.69f, .465f, .32f, .19f);
                }
            }
        }

        static void Park(RanchModel m)
        {
            m.Oval(0x5bb5c0, 26, .027f, 23.45f, 9.3f, .06f, 4.68f);
            for (int i = 0; i < 5; i++) m.Box(0xbcf2dd, 24 + i, .07f, 21.97f + i % 2 * .51f, .61f, .035f, .055f);
            for (int i = 0; i < 3; i++)
            {
                m.Box(Wood, 26, .5f, 19.43f + i * .19f, 2.45f, .1f, .16f);
                m.Box(Wood, 26, .7f + i * .18f, 19.94f, 2.45f, .155f, .08f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(Dark, 26 + s, .41f, 19.82f, .114f, .82f, .22f);
                Planter(m, 26 + s * 2.56f, 18.99f);
            }
            m.Box(Wood, 25.9f, .52f, 21.1f, 8.8f, .11f, .1f);
            for (int i = 0; i < 8; i++) m.Box(Dark, 21.8f + i * 1.19f, .36f, 21.1f, .124f, .72f, .13f);
        }

        static void Bazaar(RanchModel m)
        {
            m.Box(0x93816e, 44.5f, .029f, 22, 28, .041f, 16.78f);
            for (int i = 0; i < 28; i++) for (int j = 0; j < 15; j++)
                    m.Box((i + j) % 2 == 0 ? 0xcbb99e : 0xdccab1, 31 + i, .058f, 14 + j, .984f, .026f, .984f);
            foreach (float x in new[] { 31.2f, 42.35f, 52.87f })
            {
                Lamp(m, x, 25.35f);
                for (int s = -1; s <= 1; s += 2) m.Box(0xffdc6c, x + s * .29f, .083f, 17.75f, .76f, .02f, .11f, yaw: s * 34);
            }
            for (int i = 0; i < 10; i++) Planter(m, 31 + i * 2.58f, 27.39f);
        }

        static void Stand(RanchModel m, int index)
        {
            int[] colors = { 0x248c71, 0xbd503b, 0xe88b32, 0x4c76a5, 0x9d6732, 0xd9a631, 0x497556, 0x685884, 0xd86a21 };
            int trim = colors[index];
            m.Box(Dark, 0, .46f, 0, 3.81f, .78f, 1.04f);
            for (int j = -6; j <= 6; j++) m.Box(Wood, j * .29f, .469f, -.53f, .273f, .76f, .078f);
            m.Box(0xecaa5f, 0, .89f, 0, 3.94f, .167f, 1.31f);
            for (int s = -1; s <= 1; s += 2) m.Box(Dark, 1.79f * s, 1.24f, .42f, .127f, 2.42f, .135f);
            for (int j = -4; j <= 4; j++)
            {
                int c = j % 2 == 0 ? trim : Cream;
                m.Box(c, j * .448f, 2.51f, 1.15f, .45f, .19f, 1.32f, -11);
                m.Oval(c, j * .448f, 2.32f, .521f, .452f, .3f, .19f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                m.Oval(0xffbd44, 1.67f * s, 2.11f, .43f, .28f, .43f, .29f);
                m.Box(0xffde8e, 1.67f * s, 2.09f, .43f, .072f, .61f, .075f);
            }
            int[] goods = { 0x84b941, 0x413533, 0xffbd52, 0xb9673c, 0xe9be64, 0xffcb2e, 0xadb761, 0x66a13e };
            for (int j = -2; j <= 2; j++)
            {
                float x = j * .715f;
                if (index == (int)MarketGoods.Pumpkin) PumpkinAt(m, x, .98f, 0);
                else if (index == 0)
                {
                    m.Oval(0x338348, x, 1.31f, 0, .66f, .66f, .73f);
                    for (int k = -1; k <= 1; k++) m.Oval(0x9bca48, x + k * .168f, 1.34f, 0, .063f, .635f - .09f * Mathf.Abs(k), .72f - .08f * Mathf.Abs(k));
                }
                else if (index == 7)
                {
                    m.Beam(0xbc5c39, new(x, .98f, 0), new(x, 1.34f, 0), .39f, .56f);
                    m.Box(Wood, x, 1.5f, 0, .078f, .72f, .082f);
                    m.Oval(0x76a43f, x, 1.79f, 0, .655f, .695f, .64f);
                }
                else if (index == 5)
                {
                    for (int k = -1; k <= 1; k++) m.Oval(goods[index], x + k * .195f, 1.151f, 0, .2f, .225f, .924f);
                }
                else
                {
                    m.Beam(index == 2 ? Cream : 0xd19b62, new(x, .98f, 0), new(x, 1.32f, 0), .51f, .68f, 9);
                    m.Oval(goods[index], x, 1.33f, 0, .59f, .26f, .59f);
                    for (int k = -1; k <= 1; k++) m.Oval(index == 2 ? 0xf06434 : goods[index], x + k * .128f, 1.431f, k * .073f, .131f, .114f, .124f);
                }
            }
        }
    }
}
