using UnityEngine;

namespace BorderCollieRanch
{
    internal static class RanchRooms
    {
        const int Dark = 0x673723, Wood = 0xac633c, Oak = 0xe4a465, Cream = 0xffe2ac, Red = 0xad4631;
        static readonly Vector2[] Torches = { new(1.39f, 1.5f), new(5.94f, 6.86f), new(2.34f, 8) };

        static void Firelight(RanchStage stage, Vector3 position, float power)
        {
            var flame = RanchStage.Group("火光", stage.Root);
            flame.localPosition = position;
            var light = flame.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 4.3f;
            light.color = new Color(1, .66f, .32f);
            light.intensity = power;
        }

        public static void LightHouse(RanchStage stage) => Firelight(stage, new Vector3(7.29f, .87f, 6.94f), 1.55f);

        public static void LightCave(RanchStage stage)
        {
            stage.Material.SetVector("_Tint", new Vector4(.71f, .69f, .83f, 1));
            for (int s = -1; s <= 1; s += 2)
                foreach (var torch in Torches)
                    Firelight(stage, new Vector3(8 + s * torch.x, 1.52f, torch.y), 4.6f);
        }

        public static void House(RanchModel m)
        {
            m.Box(Dark, 8, -.18f, 5.12f, 14.94f, .32f, 9.53f);
            for (int i = 0; i < 19; i++)
                for (int j = 0; j < 5; j++)
                {
                    float x = 1.97f + j * 3, z = .75f + i * .456f;
                    m.Box((i + j) % 3 == 0 ? 0xcb8551 : 0xbd7847, x, 0, z, 2.982f, .049f, .445f);
                    m.Box(0x9a5a38, x - 1.38f, .031f, z, .049f, .02f, .048f);
                }
            m.Box(0x839768, 8, 1.27f, 8.73f, 14.89f, 2.54f, .52f);
            m.Box(Dark, 8, 2.52f, 8.73f, 14.97f, .16f, .56f);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(Dark, 8 + s * 7.24f, .39f, 4.59f, .36f, .79f, 8.66f);
                m.Box(Wood, 8 + s * 4.2f, .24f, .49f, 6.24f, .48f, .33f);
                float x = 8 + s * 3.87f;
                m.Box(Dark, x, 1.6f, 8.4f, 2, 1.62f, .199f);
                m.Box(0xa4d5c6, x, 1.6f, 8.27f, 1.71f, 1.33f, .129f);
                m.Box(Cream, x, 1.6f, 8.17f, .08f, 1.32f, .08f);
                m.Box(Cream, x, 1.6f, 8.17f, 1.74f, .09f, .08f);
                m.Box(Oak, x, .75f, 8.22f, 2.16f, .14f, .43f);
            }
            m.Box(Dark, 8, .05f, .94f, 2, .12f, .75f);
            m.Box(Oak, 8, .122f, .94f, 1.79f, .049f, .55f);
            m.Box(Red, 7.6f, .035f, 3.21f, 4.59f, .045f, 2.62f);
            m.Box(Cream, 7.6f, .061f, 3.21f, 4.34f, .019f, 2.4f);
            m.Box(Red, 7.6f, .073f, 3.21f, 4.19f, .018f, 2.25f);
            m.Box(Oak, 7.6f, .09f, 3.21f, 1.44f, .02f, 1.44f, yaw: 45);
            m.Box(Red, 7.6f, .11f, 3.21f, 1.21f, .022f, 1.21f, yaw: 45);

            // Hearth and mantel
            m.Box(0x79574a, 7.29f, 1.24f, 8, 1.93f, 2.52f, .9f);
            m.Box(0x362928, 7.29f, .54f, 7.51f, 1.37f, 1.12f, .31f);
            m.Box(Oak, 7.29f, 1.26f, 7.7f, 2.16f, .18f, 1);
            for (int j = -1; j <= 1; j++) Flame(m, 7.29f + j * .235f, .12f, 7.26f);
            // Bed, quilt and pillow
            m.Box(Dark, 3.55f, .295f, 6.33f, 2.57f, .59f, 2.79f);
            m.Box(Wood, 3.55f, .66f, 7.66f, 2.68f, 1.32f, .219f);
            m.Box(Cream, 3.55f, .655f, 6.32f, 2.39f, .29f, 2.58f);
            m.Oval(0xfff1ce, 3.55f, .869f, 7.1f, 1.9f, .379f, .78f);
            m.Box(0x839846, 3.55f, .756f, 5.86f, 2.479f, .344f, 1.73f);
            m.Box(0xbdd072, 3.55f, .921f, 6.56f, 2.491f, .1f, .25f);
            for (int i = -3; i <= 3; i++) m.Box(0xabb95b, 3.55f + i * .32f, .931f, 5.73f, .109f, .018f, 1.43f);
            // Meals and dog bowl
            for (int s = -1; s <= 1; s += 2)
            {
                float x = 10.99f + s * .99f;
                for (int k = -1; k <= 1; k += 2) m.Box(Dark, x, .45f, 6.48f + k * .68f, .189f, .9f, .198f);
                m.Beam(Cream, new(x, .972f, 6.48f), new(x, 1.07f, 6.48f), .64f, .77f, 12);
                m.Oval(0xe58d37, x, 1.115f, 6.48f, .49f, .23f, .53f);
            }
            m.Box(Wood, 10.99f, .888f, 6.48f, 3.17f, .21f, 1.9f);
            m.Oval(0x53816e, 10.99f, 1.18f, 6.66f, .54f, .61f, .56f);
            m.Beam(Red, new(11.5f, 0, 2.875f), new(11.5f, .33f, 2.875f), .96f, .78f, 12);
            m.Beam(Cream, new(11.5f, .33f, 2.875f), new(11.5f, .4f, 2.875f), .83f, .81f, 12);
            m.Oval(0x70412f, 11.5f, .399f, 2.875f, .65f, .029f, .64f);
            m.Beam(Wood, new(14, 0, 7.3f), new(14, .75f, 7.3f), .58f, .86f);
            for (int i = -1; i <= 1; i++) m.Oval(0x659541, 14 + i * .4f, 1.17f - i * i * .21f, 7.3f, .75f, .82f, .72f);
        }

        static void Flame(RanchModel m, float x, float h, float z)
        {
            m.Beam(0xff8124, new(x, h, z), new(x + .065f, h + .74f, z), .42f, 0);
            m.Beam(0xffdc65, new(x, h, z - .09f), new(x - .06f, h + .49f, z - .09f), .28f, 0);
        }

        public static void Cave(RanchModel m)
        {
            var rng = new System.Random(42);
            float R() => (float)rng.NextDouble();
            m.Oval(0x62554a, 8, -.097f, 5.09f, 15.32f, .21f, 9.96f, 28, 6);
            m.Box(0x62554a, 8, -.097f, 1.46f, 13.58f, .19f, 2.42f);
            for (int i = 0; i < 110; i++)
            {
                float x = 1.86f + R() * 12.36f, z = 1 + R() * 7.26f;
                m.Oval(0x887764, x, .01f, z, .079f + R() * .31f, .06f, .144f, 6, 3);
            }
            for (int i = 0; i < 60; i++)
            {
                float x = 0, z = 0, h = 0;
                if (i < 30)
                {
                    x = i % 2 == 0 ? .89f : 15.11f;
                    z = .67f + i / 2 * .55f;
                    h = .63f + R() * 1.21f;
                }
                else if (i < 46) { x = 1.1f + (i - 30) * .91f; z = 8.96f - .027f * (x - 8) * (x - 8); h = 1.72f + R() * 1.15f; }
                else { x = 1.22f + (i - 46) * 1.04f; z = .466f; h = .59f; if (Mathf.Abs(x - 8) < 1.37f) continue; }
                m.Oval(i % 2 == 0 ? 0x716966 : 0x524e50, x, .22f * h, z, 1.8f, 1.63f * h, 1.68f, 7, 4);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(0x928479, 8 + s * .44f, .065f, 1.29f, .081f, .11f, 2.15f);
                foreach (var torch in Torches)
                {
                    float x = 8 + s * torch.x;
                    float z = torch.y;
                    m.Box(Wood, x, .52f, z, .163f, 1.04f, .165f);
                    Flame(m, x, 1, z);
                }
            }
            for (int i = 0; i < 5; i++) m.Box(Dark, 8, .03f, .4f + i * .458f, 1.4f, .068f, .16f);
        }

        public static void Rock(RanchModel m) => m.Oval(0x928476, 0, .151f, 0, 2.24f, 1.28f, 1.4f, 8, 4);

        public static void Ore(RanchModel m)
        {
            for (int j = -2; j <= 2; j++)
            {
                float x = j * .303f;
                m.Beam(j % 2 == 0 ? 0xffc43e : 0xffdf73, new(x, .45f, 0), new(x * 1.31f, 1.25f - .139f * Mathf.Abs(j), -.16f), .44f, .227f, 5);
            }
        }
    }
}
