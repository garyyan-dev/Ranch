using System.Collections.Generic;
using UnityEngine;

namespace BorderCollieRanch
{
    public sealed class RanchWorldView
    {
        const int ActorSortSlots = 64;
        const int SpriteSize = 32;
        static readonly Vector2 ActorPivot = new(.5f, 6f / SpriteSize);
        readonly Transform root;
        readonly SpriteRenderer ground, meadow, landPreview;
        readonly SpriteRenderer player;
        readonly SpriteRenderer dog;
        readonly SpriteRenderer merchant;
        readonly SpriteRenderer marker;
        readonly SpriteRenderer[] plants = new SpriteRenderer[RanchMap.CropPlantCount];
        readonly SpriteRenderer[] grass = new SpriteRenderer[RanchMap.GrassPatchCount];
        readonly SpriteRenderer[] grazedGround = new SpriteRenderer[RanchMap.GrassPatchCount];
        readonly SpriteRenderer[] weatherMotes = new SpriteRenderer[42];
        readonly SpriteRenderer[] workMotes = new SpriteRenderer[9];
        readonly SpriteRenderer workTool;
        readonly Dictionary<int, SpriteRenderer> sheep = new();
        readonly List<int> sold = new();
        readonly List<SpriteRenderer> gates = new();
        readonly List<(SpriteRenderer renderer, Color32 color)> fencePieces = new();
        readonly List<(SpriteRenderer renderer, Color32 color)> landmarks = new();
        readonly Sprite[,] atlas = new Sprite[5, 8];
        readonly Sprite[,] dogs = new Sprite[4, 4];
        readonly List<Object> generated = new();
        readonly Sprite[] chewPoses = new Sprite[3];
        readonly Sprite[] blinkPoses = new Sprite[3];
        readonly Sprite[,,] adultPoses = new Sprite[4, 3, 9];
        readonly Sprite[] lambPenPoses = new Sprite[3];
        readonly List<SpriteRenderer> hillRope = new();
        readonly Material material;
        readonly Sprite pixel;
        readonly Sprite ring;
        readonly Sprite woolPuff;
        readonly Sprite fenceRope;
        readonly Sprite corn;
        readonly Sprite soilTile, plantedTree;
        readonly Dictionary<Vector2Int, (SpriteRenderer Soil, SpriteRenderer Plant)> landSprites = new();
        readonly List<Vector2Int> removedTiles = new();
        readonly Camera camera;
        public Sprite MerchantPortrait { get; }
        Vector2 cameraCenter;
        Vector2 cameraSpeed;
        Transform fences;
        bool expanded;
        float evening;
        float night;

        static Color32 WoodShadow => new(91, 65, 49, 255);
        static Color32 Wood => new(151, 106, 69, 255);
        static Color32 WoodLight => new(207, 155, 102, 255);

        public RanchWorldView(Camera camera, Texture2D terrain, Texture2D eastMeadow, Texture2D sprites, Shader spriteShader)
        {
            this.camera = camera;
            root = new GameObject("牧场地景").transform;
            material = new Material(spriteShader) { name = "Ranch Runtime Sprites" };
            generated.Add(material);
            pixel = SpriteFrom(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1);
            ring = CreateMarker();
            fenceRope = CreateFenceRope();

            ground = Add("牧场地图", SpriteFrom(terrain, new Rect(0, 0, terrain.width, terrain.height), Vector2.one * .5f), -900);
            ground.transform.position = new Vector3(RanchMap.OriginalWidth * .5f, RanchMap.Height * .5f, 0);
            meadow = Add("东侧草原", SpriteFrom(eastMeadow, new Rect(0, 0, eastMeadow.width, eastMeadow.height), Vector2.one * .5f), -900);
            meadow.transform.position = new Vector3((RanchMap.OriginalWidth + RanchMap.Width) * .5f, RanchMap.Height * .5f, 0);
            soilTile = LandTileSprite(false);
            plantedTree = LandTreeSprite();
            landPreview = Add("地块预览", LandTileSprite(true), 25900);
            landPreview.enabled = false;

            for (int row = 0; row < atlas.GetLength(0); row++)
            for (int column = 0; column < atlas.GetLength(1); column++)
                atlas[row, column] = SpriteFrom(sprites, new Rect(column * SpriteSize, (4 - row) * SpriteSize, SpriteSize, SpriteSize), ActorPivot);
            BuildSheepPoses(sprites);
            BuildDogPoses(sprites);
            corn = CornSprite();

            player = Add("牧羊人", atlas[0, 0], 0);
            dog = Add("边牧", atlas[3, 0], 0);
            MerchantPortrait = MerchantSprite();
            merchant = Add("集市商人林姨", MerchantPortrait, 0);
            marker = Add("边牧指令落点", ring, -400);
            Sprite tuft = SmallSprite(new[] { "....+...", ".+..#+..", ".#+.##..", "..####+.", ".######.", "..####.." });
            Sprite stubble = SmallSprite(new[] { "...##...", ".######.", "#++++++#", "##++++##", ".######.", "..####.." });
            woolPuff = SmallSprite(new[] { "..###...", ".#++##..", "##++++#.", "#++++++#", "#++++++#", ".######.", "..####.." });
            for (int i = 0; i < grass.Length; i++)
            {
                grass[i] = Add("草丛", tuft, -410);
                grass[i].transform.position = RanchMap.GrassPatchPosition(i);
                grazedGround[i] = Add("吃过的草地", stubble, -411);
                grazedGround[i].transform.position = RanchMap.GrassPatchPosition(i) - Vector2.up * .2f;
                grazedGround[i].transform.localScale = Vector3.one * 2.1f;
                grazedGround[i].enabled = false;
            }
            for (int i = 0; i < weatherMotes.Length; i++)
                weatherMotes[i] = Add("天气", pixel, 28000);
            for (int i = 0; i < workMotes.Length; i++)
                workMotes[i] = Add("收集动画", pixel, 27001);
            workTool = Add("工具", pixel, 27000);

            for (int i = 0; i < plants.Length; i++)
            {
                plants[i] = Add("麦苗", atlas[4, 0], -380);
                plants[i].transform.position = RanchMap.CropPlantPosition(i);
            }

            BuildFence(false);
            BuildLandmarks();
            ResetCamera(RanchMap.PlayerStart);
        }

        SpriteRenderer Add(string name, Sprite sprite, int order, Transform parent = null)
        {
            GameObject item = new(name);
            item.transform.SetParent(parent == null ? root : parent, false);
            SpriteRenderer renderer = item.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return renderer;
        }

        Sprite SpriteFrom(Texture2D texture, Rect rect, Vector2 pivot, int density = RanchMap.Ppu)
        {
            Sprite sprite = Sprite.Create(texture, rect, pivot, density, 0, SpriteMeshType.FullRect);
            generated.Add(sprite);
            return sprite;
        }

        Texture2D PixelTexture(int width, int height)
        {
            Texture2D texture = new(width, height, TextureFormat.RGBA32, false) { name = "Ranch Runtime Pixels", filterMode = FilterMode.Point };
            generated.Add(texture);
            return texture;
        }

        public Sprite DogPortrait(DogBreed breed) => dogs[(int)breed, 0];
        internal Sprite HousePlayerSprite(int frame) => atlas[0, frame];
        internal Sprite HouseDogSprite(DogBreed breed, int frame) => dogs[(int)breed, frame];
        public Sprite CropPortrait(CropKind crop) => crop == CropKind.Corn ? corn : atlas[4, 1];

        internal void SetVisible(bool visible) => root.gameObject.SetActive(visible);

        public void Dispose()
        {
            for (int i = generated.Count - 1; i >= 0; i--)
                Object.Destroy(generated[i]);
            generated.Clear();
        }

        Sprite LandTileSprite(bool outline)
        {
            Texture2D texture = PixelTexture(16, 16);
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                bool edge = x == 0 || y == 0 || x == 15 || y == 15;
                Color color = outline ? (edge ? Color.white : new Color(1f, 1f, 1f, .15f)) : edge
                    ? new Color32(133, 94, 59, 255)
                    : y % 4 == 0 ? new Color32(112, 74, 48, 255) : new Color32(154, 107, 68, 255);
                texture.SetPixel(x, y, color);
            }
            texture.Apply();
            return SpriteFrom(texture, new Rect(0, 0, 16, 16), Vector2.one * .5f);
        }

        Sprite LandTreeSprite()
        {
            Texture2D texture = PixelTexture(29, 32);
            var pixels = new Color32[29 * 32];
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 29; x++)
            {
                Color32 color = default;
                if (new Vector2((x - 14f) / 10f, (y - 3f) / 2.5f).sqrMagnitude <= 1f)
                    color = new Color32(43, 66, 38, 106);
                if (x is >= 12 and <= 16 && y is >= 3 and <= 18)
                    color = x < 14 ? new Color32(149, 103, 61, 255) : new Color32(98, 71, 47, 255);
                if (new Vector2((x - 14f) / 13f, (y - 19f) / 11.8f).sqrMagnitude <= 1f)
                    color = new Color32(54, 98, 57, 255);
                if (new Vector2((x - 13f) / 11.5f, (y - 21f) / 9.7f).sqrMagnitude <= 1f)
                    color = new Color32(82, 131, 64, 255);
                if (new Vector2((x - 10f) / 6.8f, (y - 25f) / 4.8f).sqrMagnitude <= 1f)
                    color = new Color32(120, 158, 71, 255);
                pixels[y * 29 + x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return SpriteFrom(texture, new Rect(0, 0, 29, 32), new Vector2(.5f, .13f));
        }

        internal void ShowLandPreview(Vector2Int? cell, bool allowed)
        {
            landPreview.enabled = cell.HasValue;
            if (!cell.HasValue)
                return;
            landPreview.transform.position = RanchMap.LandCenter(cell.Value);
            landPreview.color = allowed ? new Color32(195, 240, 130, 255) : new Color32(243, 128, 102, 255);
        }

        void RenderLand(RanchSession run, Color tint)
        {
            removedTiles.Clear();
            foreach (var entry in landSprites)
                if (!run.Land.Occupied(entry.Key))
                    removedTiles.Add(entry.Key);
            foreach (Vector2Int cell in removedTiles)
            {
                var pair = landSprites[cell];
                Object.Destroy(pair.Soil.gameObject);
                Object.Destroy(pair.Plant.gameObject);
                landSprites.Remove(cell);
            }

            foreach (RanchLandTile tile in run.Land.Tiles.Values)
            {
                Vector2 center = RanchMap.LandCenter(tile.Cell);
                if (!landSprites.TryGetValue(tile.Cell, out var pair))
                {
                    pair = (Add("开垦地块", soilTile, -700), Add("草原作物", atlas[4, 0], 0));
                    pair.Soil.transform.position = center;
                    landSprites.Add(tile.Cell, pair);
                }
                pair.Soil.enabled = tile.Plant != LandPlant.Tree;
                pair.Soil.color = tint;
                pair.Plant.enabled = tile.Plant != LandPlant.None;
                if (!pair.Plant.enabled)
                    continue;
                bool grown = run.Day >= tile.ReadyDay;
                Sprite sprite = tile.Plant == LandPlant.Tree ? plantedTree : tile.Plant == LandPlant.Corn ? corn : atlas[4, grown ? 1 : 0];
                float scale = tile.Plant == LandPlant.Tree ? (grown ? 1.27f : .52f) : (grown ? 1.04f : .65f);
                Pose(pair.Plant, sprite, center - Vector2.up * .25f, 1f, tint, 6, scale);
            }
        }

        void BuildDogPoses(Texture2D source)
        {
            Texture2D variants = PixelTexture(SpriteSize * 4, SpriteSize * 3);
            for (int frame = 0; frame < 4; frame++)
            {
                dogs[(int)DogBreed.BorderCollie, frame] = atlas[3, frame];
                Color[] pixels = source.GetPixels(frame * SpriteSize, SpriteSize, SpriteSize, SpriteSize);
                for (int breed = 1; breed < 4; breed++)
                {
                    var styled = new Color[pixels.Length];
                    for (int y = 0; y < SpriteSize; y++)
                    for (int x = 0; x < SpriteSize; x++)
                    {
                        Color32 color = pixels[y * SpriteSize + x];
                        if (color.a == 0)
                            continue;
                        int height = breed == 1 ? 5 + Mathf.RoundToInt((y - 5) * .77f) : y;
                        if (color.a < 245 || color.r < 38 && color.g < 40 && color.b < 40)
                            styled[height * SpriteSize + x] = color;
                        else
                        {
                            float light = color.r / 255f;
                            Color32 low = breed switch
                            {
                                1 => new(157, 89, 45, 255),
                                2 when y > 13 && x < 23 => new(61, 49, 43, 255),
                                2 => new(125, 82, 51, 255),
                                _ => new(171, 109, 49, 255)
                            };
                            Color32 high = breed == 1 ? new(255, 224, 173, 255) : breed == 2 ?
                                new(219, 169, 115, 255) : new(248, 203, 124, 255);
                            styled[height * SpriteSize + x] = Color.Lerp(low, high, light);
                        }
                    }
                    int row = (breed - 1) * SpriteSize;
                    variants.SetPixels(frame * SpriteSize, row, SpriteSize, SpriteSize, styled);
                    dogs[breed, frame] = SpriteFrom(variants, new Rect(frame * SpriteSize, row, SpriteSize, SpriteSize), ActorPivot);
                }
            }
            variants.Apply(false, true);
        }

        Sprite CornSprite()
        {
            string[] rows =
            {
                "....G.......", "...Gg..G....", "...gG.Gg....", "....GGGg....", ".....GkG....", "..g..kK..g..",
                "..Gg.KKKgG..", "...GgKkkG...", "....GKkGG...", "....GkKgg...", "....ggKGg...", ".....GGg....",
                "....gGG.....", "...g.GG.....", ".....G......", ".....Gg.....", "....gG......", "....GG......"
            };
            Texture2D texture = PixelTexture(12, rows.Length);
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < 12; x++)
                texture.SetPixel(x, rows.Length - y - 1, rows[y][x] switch
                {
                    'G' => new Color32(88, 128, 64, 255), 'g' => new Color32(153, 176, 92, 255),
                    'K' => new Color32(246, 204, 92, 255), 'k' => new Color32(205, 146, 54, 255), _ => Color.clear
                });
            texture.Apply(false, true);
            return SpriteFrom(texture, new Rect(0, 0, 12, rows.Length), new Vector2(.5f, 0));
        }

        Sprite SmallSprite(string[] pixels)
        {
            int width = pixels[0].Length;
            int height = pixels.Length;
            Texture2D texture = PixelTexture(width, height);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                texture.SetPixel(x, height - 1 - y, pixels[y][x] switch
                {
                    '+' => Color.white, '#' => new Color(.8f, .84f, .75f), _ => Color.clear
                });
            texture.Apply(false, true);
            return SpriteFrom(texture, new Rect(0, 0, width, height), new Vector2(.5f, 0));
        }

        void BuildSheepPoses(Texture2D source)
        {
            Texture2D poses = PixelTexture(SpriteSize * chewPoses.Length * 2, SpriteSize);
            for (int style = 0; style < chewPoses.Length; style++)
            {
                bool lamb = style == 0;
                int rowY = (lamb ? 2 : 3) * SpriteSize;
                int baseColumn = style == 2 ? SpriteSize * 4 : 0;
                Color[] chew = source.GetPixels(baseColumn + SpriteSize * 3, rowY, SpriteSize, SpriteSize);
                Color[] blink = source.GetPixels(baseColumn, rowY, SpriteSize, SpriteSize);

                // Work in the original cell's pixel coordinates, measured from the top.
                Color mouth = chew[SheepPixel(25, 23)];
                chew[SheepPixel(24, 22)] = mouth;
                chew[SheepPixel(25, 22)] = mouth;
                chew[SheepPixel(26, 23)] = new Color32(96, 129, 60, 255);
                chew[SheepPixel(27, 22)] = new Color32(146, 168, 85, 255);

                int eyeY = lamb ? 15 : 14;
                blink[SheepPixel(23, eyeY)] = blink[SheepPixel(22, eyeY)];
                Color eyelid = blink[SheepPixel(26, eyeY)];
                blink[SheepPixel(23, eyeY + 1)] = eyelid;
                blink[SheepPixel(24, eyeY + 1)] = eyelid;

                int frameX = style * SpriteSize * 2;
                poses.SetPixels(frameX, 0, SpriteSize, SpriteSize, chew);
                poses.SetPixels(frameX + SpriteSize, 0, SpriteSize, SpriteSize, blink);
            }
            poses.Apply(false, true);
            for (int style = 0; style < chewPoses.Length; style++)
            {
                int frameX = style * SpriteSize * 2;
                chewPoses[style] = SpriteFrom(poses, new Rect(frameX, 0, SpriteSize, SpriteSize), ActorPivot);
                blinkPoses[style] = SpriteFrom(poses, new Rect(frameX + SpriteSize, 0, SpriteSize, SpriteSize), ActorPivot);
            }

            Texture2D variants = PixelTexture(SpriteSize * adultPoses.GetLength(2), SpriteSize * 13);
            for (int breed = 0; breed < 4; breed++)
            for (int wool = 0; wool < 3; wool++)
            for (int frame = 0; frame < adultPoses.GetLength(2); frame++)
            {
                int rowY = 3 * SpriteSize;
                int column = (wool == 0 ? 4 : 0) + (frame == 4 ? 3 : frame >= 5 ? 0 : frame);
                Color[] pixels = source.GetPixels(column * SpriteSize, rowY, SpriteSize, SpriteSize);
                if (frame == 4)
                    pixels[SheepPixel(27, 22)] = new Color32(146, 168, 85, 255);
                if (frame == 5)
                    pixels[SheepPixel(23, 14)] = pixels[SheepPixel(22, 14)];
                Color[] result = StyleSheep(pixels, (SheepBreed)breed, wool);
                if (frame >= 6)
                    result = MakePenPose(result, frame - 6);
                int x = frame * SpriteSize;
                int y = (breed * 3 + wool) * SpriteSize;
                variants.SetPixels(x, y, SpriteSize, SpriteSize, result);
                adultPoses[breed, wool, frame] = SpriteFrom(variants, new Rect(x, y, SpriteSize, SpriteSize), ActorPivot);
            }
            Color[] lambStanding = source.GetPixels(0, 2 * SpriteSize, SpriteSize, SpriteSize);
            for (int i = 0; i < lambPenPoses.Length; i++)
            {
                int x = i * SpriteSize;
                int y = 12 * SpriteSize;
                variants.SetPixels(x, y, SpriteSize, SpriteSize, MakePenPose(lambStanding, i));
                lambPenPoses[i] = SpriteFrom(variants, new Rect(x, y, SpriteSize, SpriteSize), ActorPivot);
            }
            variants.Apply(false, true);
        }

        static Color[] MakePenPose(Color[] standing, int frame)
        {
            Color[] pose = new Color[standing.Length];
            if (frame == 0)
            {
                // Fold the legs and lower the body to the same ground line as the standing pose.
                for (int y = 8; y <= 25; y++)
                for (int x = 4; x < 30; x++)
                {
                    Color pixel = standing[SheepPixel(x, y)];
                    if (pixel.a > 0)
                        pose[SheepPixel(x, 25 - Mathf.RoundToInt((25 - y) * .62f))] = pixel;
                }
                return pose;
            }

            // Turn the head back towards the fleece, with a second frame for the lick.
            System.Array.Copy(standing, pose, standing.Length);
            for (int y = 10; y <= 20; y++)
            for (int x = 22; x < 30; x++)
                pose[SheepPixel(x, y)] = x < 24 ? standing[SheepPixel(17, y)] : Color.clear;
            for (int y = 10; y <= 20; y++)
            for (int x = 22; x < 30; x++)
            {
                Color face = standing[SheepPixel(x, y)];
                if (face.a > 0)
                    pose[SheepPixel(45 - x, y + (frame == 2 ? 3 : 1))] = face;
            }
            if (frame == 2)
                pose[SheepPixel(16, 20)] = new Color32(217, 127, 121, 255);
            return pose;
        }

        static int SheepPixel(int x, int yFromTop) => (SpriteSize - 1 - yFromTop) * SpriteSize + x;

        static Color[] StyleSheep(Color[] source, SheepBreed breed, int wool)
        {
            Color[] result = new Color[source.Length];
            for (int y = 0; y < SpriteSize; y++)
            for (int x = 0; x < SpriteSize; x++)
            {
                Color32 color = source[SheepPixel(x, y)];
                if (color.a == 0)
                    continue;
                bool fleece = color.a == 255 && color.r >= 174 && color.g >= 145 && color.b >= 112 && color.r - color.g < 36;
                if (!fleece)
                    result[SheepPixel(x, y)] = breed == SheepBreed.BlackHead && color.a == 255 &&
                        (x >= 19 && y < 23 || y >= 24) && color.r > 65
                        ? new Color32((byte)(color.r * .44f), (byte)(color.g * .47f), (byte)(color.b * .56f), 255) : color;
            }
            for (int y = 0; y < 23; y++)
            for (int x = 0; x < SpriteSize; x++)
            {
                Color32 color = source[SheepPixel(x, y)];
                bool fleece = color.a == 255 && color.r >= 174 && color.g >= 145 && color.b >= 112 && color.r - color.g < 36;
                if (!fleece || breed == SheepBreed.BareHead && x >= 18 && y < 13)
                    continue;
                int drawX = x;
                int drawY = y;
                if (wool > 0)
                {
                    drawX = 15 + Mathf.RoundToInt((x - 15) * (wool == 2 ? .81f : .94f));
                    drawY = 23 + Mathf.RoundToInt((y - 23) * (wool == 2 ? .67f : .92f));
                }
                if (wool == 2)
                {
                    color = color.r < 200 ? new Color32(158, 120, 105, 255) :
                        (x + y * 2) % 5 == 0 ? new Color32(192, 152, 132, 255) : new Color32(218, 179, 151, 255);
                }
                else if (breed == SheepBreed.Leader)
                    color = Color.Lerp(color, new Color32(255, 250, 226, 255), .3f);
                Color32 at = result[SheepPixel(drawX, drawY)];
                if (wool == 0 || at.a < 255)
                    result[SheepPixel(drawX, drawY)] = color;
            }
            if (breed == SheepBreed.Leader)
            {
                result[SheepPixel(20, 18)] = new Color32(126, 53, 40, 255);
                result[SheepPixel(21, 19)] = new Color32(126, 53, 40, 255);
                result[SheepPixel(20, 20)] = new Color32(247, 186, 73, 255);
                result[SheepPixel(21, 20)] = new Color32(255, 214, 115, 255);
                result[SheepPixel(20, 21)] = new Color32(181, 111, 52, 255);
            }
            if (breed == SheepBreed.BlackHead)
                result[SheepPixel(23, 13)] = new Color32(194, 167, 126, 255);
            return result;
        }

        Sprite SheepPose(Sheep animal, RanchConfig config, float time, bool shaving)
        {
            int frame;
            if (animal.Eating || animal.EatingCrop)
            {
                float beat = Mathf.Repeat(time + animal.Id * .17f, .84f);
                frame = beat < .27f ? 4 : 3;
            }
            else if (!shaving && animal.PenPose is PenIdle.Lying or PenIdle.Grooming)
            {
                float beat = Mathf.Repeat(time + animal.Id * .29f, 1.16f);
                frame = animal.PenPose == PenIdle.Lying ? 6 : beat < .3f ? 8 : 7;
            }
            else if (animal.Resting)
            {
                float beat = Mathf.Repeat(time + animal.Id * .74f, 4.1f);
                frame = beat < .18f ? 5 : 0;
            }
            else
                frame = StepFrame(animal.Velocity, time, animal.Id);
            if (!animal.Adult)
                return frame >= 6 ? lambPenPoses[frame - 6] : frame == 4 ? chewPoses[0] : frame == 5 ? blinkPoses[0] : atlas[2, frame];
            int wool = animal.CanShear(config) && !shaving ? 0 : shaving || animal.Shorn && animal.WoolDays == 0 ? 2 : 1;
            return adultPoses[(int)animal.Breed, wool, frame];
        }

        Sprite MerchantSprite()
        {
            string[] rows =
            {
                ".....HHHHH......", "....HHHHHHH.....", "...HHHHHHHHH....", "..DDDDDDDDDDD...",
                "..DSSSSSSSSD....", "...SSSffSSS.....", "...S.FSSF.S.....", "....SSSSSS......",
                "....SSFSFS......", ".....SSSS.......", "....TTTTTT......", "...TTTTTTTT.....",
                "..STTAAAAATS....", "..STTAAAAATS....", "..STTAAAAATS....", "...TTAAAAAT.....",
                "...TTAAAAAT.....", "....DTTTTD......", "....DTTTTD......", "....DD..DD......",
                "...DDD..DDD....."
            };
            Texture2D texture = PixelTexture(16, rows.Length);
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < 16; x++)
                texture.SetPixel(x, rows.Length - y - 1, rows[y][x] switch
                {
                    'H' => new Color32(219, 163, 92, 255), 'D' => new Color32(91, 58, 54, 255),
                    'S' => new Color32(249, 196, 145, 255), 'F' => new Color32(134, 74, 60, 255),
                    'f' => new Color32(239, 163, 121, 255), 'T' => new Color32(113, 119, 74, 255),
                    'A' => new Color32(157, 92, 87, 255), _ => new Color32(0, 0, 0, 0)
                });
            texture.Apply(false, true);
            return SpriteFrom(texture, new Rect(0, 0, 16, rows.Length), new Vector2(.5f, 0));
        }

        void BuildLandmarks()
        {
            Sign("羊圈", RanchMap.PenSign, new Color32(112, 79, 52, 255), new Color32(220, 180, 126, 255));
            Sign("庄稼地", RanchMap.FieldSign, new Color32(134, 91, 47, 255), new Color32(239, 182, 78, 255));
            Sign("草原", RanchMap.PastureSign, new Color32(63, 103, 62, 255), new Color32(150, 173, 89, 255));
            Sign("山坡", RanchMap.HillSign, new Color32(93, 105, 63, 255), new Color32(192, 175, 106, 255));
            Sign("集市", RanchMap.MarketSign, new Color32(141, 68, 54, 255), new Color32(247, 190, 112, 255), true);
            Vector2 stone = RanchMap.BridgeSign;
            Detail("桥桩石碑", stone + Vector2.down * .22f, new Vector2(1.56f, .8f), new Color32(76, 97, 91, 255));
            Detail("石碑平面", stone + Vector2.down * .08f, new Vector2(1.43f, .52f), new Color32(100, 124, 111, 255), 1);
            Detail("石碑帽檐", stone + Vector2.up * .24f, new Vector2(1.29f, .12f), new Color32(163, 172, 143, 255), 2);
            Detail("水纹刻线", stone + Vector2.down * .31f, new Vector2(.68f, .065f), new Color32(134, 162, 160, 255), 2);

            Vector2 trough = RanchMap.Trough;
            Detail("木食槽槽体", trough, new Vector2(1.88f, .68f), WoodShadow);
            Detail("食槽槽口", trough + Vector2.up * .09f, new Vector2(1.62f, .36f), new Color32(100, 79, 54, 255), 1);
            Detail("食槽木沿", trough + Vector2.down * .17f, new Vector2(1.75f, .15f), WoodLight, 2);
            for (int i = 0; i < 5; i++)
                Detail("槽中小麦", trough + new Vector2(-.56f + .27f * i, .093f), new Vector2(.1f, .08f), new Color32(228, 173, 83, 255), 2);

            Vector2 barrier = RanchMap.HillSign + new Vector2(-1.8f, -.45f);
            for (int i = 0; i < 3; i++)
            {
                Detail("山坡界桩", barrier + Vector2.right * (i * 1.7f), new Vector2(.15f, .67f), WoodLight);
                if (i < 2)
                {
                    SpriteRenderer rope = Detail("山坡封绳", barrier + new Vector2(.85f + i * 1.7f, .12f),
                        new Vector2(1.72f, .066f), new Color32(160, 108, 71, 255));
                    hillRope.Add(rope);
                }
            }
        }

        void Sign(string label, Vector2 position, Color32 face, Color32 trim, bool hanging = false)
        {
            Vector2 support = position + Vector2.up * (hanging ? .31f : -.39f);
            Detail(label + "支架", support, new Vector2(hanging ? 1.6f : .16f, hanging ? .12f : .77f), WoodShadow);
            Detail(label + "底板", position, new Vector2(1.58f, .53f), WoodShadow, 1);
            Detail(label + "牌面", position + Vector2.up * .015f, new Vector2(1.44f, .4f), face, 2);
            Detail(label + "描边", position + Vector2.up * .24f, new Vector2(1.44f, .067f), trim, 3);
            Detail(label + "铆钉", position + new Vector2(-.62f, .035f), new Vector2(.09f, .09f), trim, 3);
            Detail(label + "铆钉", position + new Vector2(.62f, .035f), new Vector2(.09f, .09f), trim, 3);
        }

        SpriteRenderer Detail(string name, Vector2 position, Vector2 size, Color32 color, int layer = 0)
        {
            SpriteRenderer part = Add(name, pixel, -365 + layer);
            part.transform.position = AlignToPixel(position);
            part.transform.localScale = size;
            landmarks.Add((part, color));
            part.color = color;
            return part;
        }

        Sprite CreateMarker()
        {
            Texture2D texture = PixelTexture(32, 32);
            Color32[] colors = new Color32[32 * 32];
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                int dx = Mathf.Abs(x - 15);
                int dy = Mathf.Abs(y - 15);
                int distance = dx + dy;
                if (distance >= 13 && distance <= 14 && (dx < 4 || dy < 4) || dx + dy <= 2)
                    colors[y * 32 + x] = new Color32(253, 225, 157, 255);
                else if (distance >= 12 && distance <= 15 && (dx < 5 || dy < 5))
                    colors[y * 32 + x] = new Color32(57, 86, 66, 235);
            }
            texture.SetPixels32(colors);
            texture.Apply(false, true);
            return SpriteFrom(texture, new Rect(0, 0, 32, 32), Vector2.one * .5f);
        }

        void BuildFence(bool isExpanded)
        {
            if (fences != null)
                Object.Destroy(fences.gameObject);
            gates.Clear();
            fencePieces.Clear();
            fences = new GameObject("羊圈围栏").transform;
            fences.SetParent(root, false);
            float west = RanchMap.PenWest(isExpanded);
            Horizontal(west, RanchMap.PenEast, RanchMap.PenNorth);
            Horizontal(west, 4.5f, RanchMap.PenSouth);
            Horizontal(5.5f, RanchMap.PenEast, RanchMap.PenSouth);
            Vertical(west, RanchMap.PenSouth, RanchMap.PenNorth);
            Vertical(RanchMap.PenEast, RanchMap.PenSouth, RanchMap.Lane - RanchMap.BridgeHalf);
            Vertical(RanchMap.PenEast, RanchMap.Lane + RanchMap.BridgeHalf, RanchMap.PenNorth);
            Vertical(RanchMap.PenEast, RanchMap.Lane - RanchMap.BridgeHalf + .12f, RanchMap.Lane + RanchMap.BridgeHalf - .12f, true);
            Color32 stone = new(128, 128, 93, 255);
            Bar(new Vector2(4.78f, 9.53f), new Vector2(.7f, .18f), stone, false);
            Bar(new Vector2(4.93f, 9.76f), new Vector2(.75f, .14f), new Color32(188, 169, 111, 255), false);
            if (isExpanded)
                Bar(new Vector2(1.7f, 13f), new Vector2(1.38f, 6.85f), new Color32(177, 166, 109, 255), false, -450);
        }

        Sprite CreateFenceRope()
        {
            const int width = RanchMap.Ppu;
            const int height = 6;
            Texture2D texture = PixelTexture(width, height);
            texture.SetPixels32(new Color32[width * height]);
            for (int x = 0; x < width; x++)
            {
                int y = 3 - Mathf.RoundToInt(Mathf.Sin(Mathf.PI * x / (width - 1)) * 2f);
                texture.SetPixel(x, y - 1, new Color32(77, 55, 39, 255));
                texture.SetPixel(x, y, new Color32(148, 112, 67, 255));
                texture.SetPixel(x, y + 1, x % 3 == 0 ? new Color32(225, 190, 119, 255) : new Color32(183, 145, 89, 255));
            }
            texture.Apply(false, true);
            return SpriteFrom(texture, new Rect(0, 0, width, height), Vector2.one * .5f);
        }

        void Horizontal(float start, float end, float y)
        {
            int spans = Mathf.CeilToInt((end - start) / 1.02f);
            float width = (end - start) / spans;
            for (int i = 0; i < spans; i++)
            {
                float x = start + (i + .5f) * width;
                Rope(x, y + .19f, width);
                Rope(x, y + .42f, width);
            }
            for (int i = 0; i <= spans; i++)
                Post(start + i * width, y, false);
        }

        void Rope(float x, float y, float width)
        {
            SpriteRenderer piece = Add("双层绳栏", fenceRope, -383, fences);
            piece.transform.position = AlignToPixel(new Vector2(x, y));
            piece.transform.localScale = new Vector3(width + .025f, 1f, 1f);
            fencePieces.Add((piece, Color.white));
        }

        void Vertical(float x, float start, float end, bool gate = false)
        {
            float length = end - start;
            float y = (end + start) * .5f;
            Bar(new Vector2(x, y + .16f), new Vector2(.23f, length), WoodShadow, gate);
            Bar(new Vector2(x - .07f, y + .16f), new Vector2(.08f, length), Wood, gate);
            int posts = Mathf.Max(1, Mathf.CeilToInt(length / .84f));
            for (int i = 0; i <= posts; i++)
                Post(x, Mathf.Lerp(start, end, (float)i / posts), gate);
        }

        void Post(float x, float y, bool gate)
        {
            Bar(new Vector2(x, y + .22f), new Vector2(.25f, .6f), WoodShadow, gate, -379);
            Bar(new Vector2(x - .045f, y + .25f), new Vector2(.12f, .5f), Wood, gate, -378);
            Bar(new Vector2(x - .065f, y + .3f), new Vector2(.045f, .34f), WoodLight, gate, -377);
            Bar(new Vector2(x, y + .49f), new Vector2(.25f, .095f), WoodLight, gate, -376);
            Bar(new Vector2(x, y + .39f), new Vector2(.27f, .054f), new Color32(123, 95, 60, 255), gate, -375);
        }

        void Bar(Vector2 position, Vector2 size, Color32 color, bool gate, int order = -380)
        {
            SpriteRenderer piece = Add("围栏", pixel, order, fences);
            piece.transform.position = position;
            piece.transform.localScale = new Vector3(size.x, size.y, 1f);
            piece.color = color;
            fencePieces.Add((piece, color));
            if (gate)
                gates.Add(piece);
        }

        static int StepFrame(Vector2 motion, float time, int offset = 0)
        {
            if (motion.sqrMagnitude < .17f)
                return 0;
            return 1 + (Mathf.FloorToInt(time * 9f + offset) % 2);
        }

        static Vector2 AlignToPixel(Vector2 position) => new(
            Mathf.Round(position.x * RanchMap.Ppu) / RanchMap.Ppu,
            Mathf.Round(position.y * RanchMap.Ppu) / RanchMap.Ppu);

        static void Pose(SpriteRenderer renderer, Sprite sprite, Vector2 position, float facing, Color tint,
            int orderInRow, float scale = 1f)
        {
            renderer.sprite = sprite;
            renderer.flipX = facing < 0;
            renderer.transform.position = AlignToPixel(position);
            renderer.transform.localScale = Vector3.one * scale;
            int row = RanchMap.Height * RanchMap.Ppu - Mathf.RoundToInt(position.y * RanchMap.Ppu);
            renderer.sortingOrder = row * ActorSortSlots + orderInRow;
            renderer.color = tint;
        }

        public void ResetCamera(Vector2 target)
        {
            cameraCenter = CameraTarget(target);
            cameraSpeed = Vector2.zero;
            SetCamera();
        }

        static Vector2 CameraTarget(Vector2 target) =>
            new(Mathf.Clamp(target.x + 1.2f, 13f, RanchMap.Width - 13f), Mathf.Clamp(target.y + .9f, 8.5f, 15.5f));

        void SetCamera()
        {
            Vector2 aligned = AlignToPixel(cameraCenter);
            camera.transform.position = new Vector3(aligned.x, aligned.y, -10f);
        }

        public void Render(HerdSimulation sim, float time, float deltaTime, RanchWork work, float workProgress, Sheep workSheep, float story)
        {
            RanchSession run = sim.Session;
            if (story >= 0f)
            {
                Vector2 focus = story < .52f
                    ? Vector2.Lerp(RanchMap.Market, new Vector2(18f, RanchMap.Lane), Mathf.SmoothStep(0f, 1f, story / .52f))
                    : Vector2.Lerp(new Vector2(18f, RanchMap.Lane), RanchMap.HillLookout, Mathf.SmoothStep(0f, 1f, (story - .52f) / .48f));
                cameraCenter = CameraTarget(focus);
            }
            else
                cameraCenter = Vector2.SmoothDamp(cameraCenter, CameraTarget(sim.Player), ref cameraSpeed, .27f, Mathf.Infinity, deltaTime);
            SetCamera();

            if (run.Expanded != expanded)
            {
                expanded = run.Expanded;
                BuildFence(expanded);
            }

            bool isNight = run.Phase is DayPhase.Evening or DayPhase.Completed;
            evening = Mathf.MoveTowards(evening, run.Phase == DayPhase.Returning ? 1f : 0f, deltaTime * .48f);
            night = Mathf.MoveTowards(night, isNight ? 1f : 0f, deltaTime * .58f);
            Color tint = Color.Lerp(Color.white, new Color(1f, .87f, .75f), evening);
            tint = Color.Lerp(tint, new Color(.73f, .79f, .91f), night);
            tint *= run.Weather == RanchWeather.Rain ? new Color(.86f, .94f, 1f) :
                run.Weather == RanchWeather.Wind ? new Color(.96f, .99f, .91f) : Color.white;
            ground.color = tint;
            meadow.color = tint;
            foreach (var (renderer, color) in fencePieces)
                renderer.color = tint * (Color)color;
            foreach (var (renderer, color) in landmarks)
                renderer.color = tint * (Color)color;
            foreach (SpriteRenderer gate in gates)
                gate.enabled = !(run.GateOpen || run.ServiceGateOpen);
            foreach (SpriteRenderer rope in hillRope)
                rope.enabled = !run.HillUnlocked && story < .72f;

            for (int i = 0; i < plants.Length; i++)
            {
                plants[i].enabled = run.HasCropPlant(i) &&
                    (work != RanchWork.Harvest || i >= plants.Length * Mathf.InverseLerp(.08f, .78f, workProgress));
                plants[i].sprite = run.CropKind == CropKind.Corn ? corn : atlas[4, run.CropGrowth > .56f ? 1 : 0];
                float height = run.Crop == CropStage.Ready ? 1f : Mathf.Lerp(.34f, .96f, run.CropGrowth);
                plants[i].transform.localScale = new Vector3(height, height, 1f);
                plants[i].color = tint * (run.Crop == CropStage.Ready ? Color.white :
                    Color.Lerp(new Color(.67f, 1f, .68f), new Color(.88f, 1f, .65f), run.CropGrowth));
            }

            for (int i = 0; i < grass.Length; i++)
            {
                bool covered = run.GrassCovered(i);
                grass[i].enabled = !covered;
                float remaining = run.GrassRemaining(i);
                float wear = run.GrassWear(i);
                Color fullGrass = RanchMap.OnHill(i) ? new Color(.56f, .72f, .45f, .92f) : new Color(.49f, .69f, .35f, .92f);
                grass[i].color = tint * Color.Lerp(new Color(.62f, .55f, .35f, .65f),
                    fullGrass, remaining);
                grass[i].transform.localScale = Vector3.one * Mathf.Lerp(.75f, 1.6f, remaining);
                grazedGround[i].enabled = !covered && wear > .045f;
                grazedGround[i].color = tint * new Color(.64f, .48f, .23f, wear * .62f);
            }
            RenderLand(run, tint);
            DrawWeather(run.Weather, time);
            DrawWork(sim.Player, work, workProgress, workSheep);

            Vector2 playerAt = sim.Player + (work == RanchWork.Sow ? new Vector2(Mathf.Sin(workProgress * 30f) * .09f, 0f) : Vector2.zero);
            Pose(player, atlas[0, StepFrame(sim.PlayerMotion, time)], playerAt, sim.PlayerFacing, tint, ActorSortSlots - 1);
            player.transform.localRotation = Quaternion.Euler(0f, 0f, work == RanchWork.Sow ? Mathf.Sin(workProgress * 24f) * 9f : 0f);
            float dogSize = run.ActiveDog switch { DogBreed.Corgi => .91f, DogBreed.GermanShepherd => 1.13f,
                DogBreed.Labrador => 1.06f, _ => .93f };
            Pose(dog, dogs[(int)run.ActiveDog, StepFrame(sim.DogMotion, time, 1)], sim.Dog, sim.DogFacing, tint, ActorSortSlots - 2, dogSize);
            Pose(merchant, MerchantPortrait, RanchMap.Market + new Vector2(.7f, .52f), 1f, tint, ActorSortSlots - 3, 1.16f);
            marker.enabled = sim.DogMode != DogMode.Follow;
            if (marker.enabled)
            {
                marker.transform.position = sim.DogTarget;
                marker.transform.localScale = Vector3.one * (sim.DogMode == DogMode.Stay ? .7f : 1f + Mathf.Sin(time * 8f) * .13f);
            }

            sold.Clear();
            foreach (int id in sheep.Keys)
            {
                bool active = false;
                foreach (Sheep animal in run.Flock)
                    if (animal.Id == id) active = true;
                if (!active)
                    sold.Add(id);
            }
            foreach (int id in sold)
            {
                Object.Destroy(sheep[id].gameObject);
                sheep.Remove(id);
            }

            foreach (Sheep animal in run.Flock)
            {
                if (!sheep.TryGetValue(animal.Id, out SpriteRenderer renderer))
                {
                    renderer = Add(animal.Name, atlas[1, 0], 0);
                    sheep.Add(animal.Id, renderer);
                }
                float glow = Mathf.Clamp01(animal.MaturityGlow / Sheep.MaturityGlowSeconds);
                Color animalTint = Color.Lerp(tint, new Color(1f, .83f, .43f), glow * .65f);
                int orderInRow = (animal.Id - 1) % (ActorSortSlots - 2);
                bool shaving = work == RanchWork.Shear && animal == workSheep && workProgress > .62f;
                Sprite sprite = SheepPose(animal, sim.Config, time, shaving);
                float size = animal.Breed == SheepBreed.Leader ? 1.24f : animal.Adult ? 1f :
                    Mathf.Lerp(.78f, .97f, animal.Growth / sim.Config.lambDays);
                Pose(renderer, sprite, animal.Position, animal.Facing, animalTint, orderInRow, size);
            }
        }

        void DrawWeather(RanchWeather weather, float time)
        {
            for (int i = 0; i < weatherMotes.Length; i++)
            {
                SpriteRenderer mote = weatherMotes[i];
                bool rain = weather == RanchWeather.Rain;
                mote.enabled = rain || weather == RanchWeather.Wind && i < 20;
                if (!mote.enabled)
                    continue;
                float x = Mathf.Repeat(i * 4.731f + time * (rain ? -3f : 6f), 27f) - 13.5f;
                float y = Mathf.Repeat(i * 3.721f - time * (rain ? 12f : .6f), 16f) - 8f;
                mote.transform.position = cameraCenter + new Vector2(x, y);
                mote.transform.rotation = Quaternion.Euler(0f, 0f, rain ? -15f : 23f);
                mote.transform.localScale = rain ? new Vector3(.055f, .48f, 1f) : new Vector3(.3f, .058f, 1f);
                mote.color = rain ? new Color(.67f, .84f, 1f, .58f) : new Color(.93f, .88f, .58f, .55f);
            }
        }

        void DrawWork(Vector2 playerPosition, RanchWork work, float progress, Sheep animal)
        {
            bool sowing = work == RanchWork.Sow;
            bool feeding = work == RanchWork.Feed;
            workTool.enabled = work != RanchWork.None;
            if (workTool.enabled)
            {
                Vector2 target = animal == null ? RanchMap.Field.ClosestPoint(playerPosition) : animal.Position;
                Vector2 reach = Vector2.ClampMagnitude(target - playerPosition, .7f);
                workTool.transform.position = playerPosition + reach + Vector2.up * .4f;
                workTool.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(progress * 23f) * 53f - 28f);
                workTool.transform.localScale = sowing || feeding ? new Vector3(.28f, .24f, 1f) : new Vector3(.45f, .075f, 1f);
                workTool.color = sowing || feeding ? new Color(.83f, .55f, .26f) : new Color(.9f, .93f, .85f);
            }
            for (int i = 0; i < workMotes.Length; i++)
            {
                SpriteRenderer mote = workMotes[i];
                bool wool = work == RanchWork.Shear;
                float step = progress - i * .028f;
                mote.enabled = work != RanchWork.None && step > (wool ? .36f : .08f);
                if (!mote.enabled)
                    continue;
                float lift = Mathf.Clamp01(Mathf.InverseLerp(wool ? .36f : .08f, 1f, step));
                Vector2 start = wool ? animal.Position + Vector2.up * .7f : RanchMap.CropPlantPosition(i * 2);
                Vector2 end = playerPosition + Vector2.up * .5f;
                if (sowing || feeding)
                {
                    start = end;
                    end = feeding ? animal.Position + Vector2.up * .42f : RanchMap.CropPlantPosition(i * 2);
                }
                Vector2 position = Vector2.Lerp(start, end, lift) + new Vector2((i % 3 - 1) * .19f, Mathf.Sin(lift * Mathf.PI) * .9f);
                mote.transform.position = position;
                mote.sprite = wool ? woolPuff : pixel;
                mote.transform.localScale = wool ? Vector3.one * .76f : new Vector3(.1f, sowing || feeding ? .095f : .29f, 1f);
                mote.color = wool ? new Color(1f, .95f, .81f, 1f - lift * .42f) : new Color(.98f, .73f, .28f, 1f - lift * .42f);
            }
        }
    }
}
