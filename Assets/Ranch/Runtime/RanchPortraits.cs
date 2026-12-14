using System.Collections.Generic;
using UnityEngine;

namespace BorderCollieRanch
{
    internal sealed class RanchPortraits
    {
        const int SpriteSize = 32;
        static readonly Vector2 ActorPivot = new(.5f, 6f / SpriteSize);

        readonly List<Object> generated = new();
        readonly Sprite[] dogs = new Sprite[4];
        readonly Sprite corn, wheat;
        public Sprite MerchantPortrait { get; }

        public RanchPortraits(Texture2D sprites)
        {
            dogs[0] = SpriteFrom(sprites, new Rect(0, 32, 32, 32), ActorPivot);
            wheat = SpriteFrom(sprites, new Rect(32, 0, 32, 32), ActorPivot);
            BuildDogPoses(sprites);
            corn = CornSprite();
            MerchantPortrait = MerchantSprite();
        }

        public Sprite DogPortrait(DogBreed breed) => dogs[(int)breed];
        public Sprite CropPortrait(CropKind crop) => crop == CropKind.Corn ? corn : wheat;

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

        public void Dispose()
        {
            for (int i = generated.Count - 1; i >= 0; i--)
                Object.Destroy(generated[i]);
            generated.Clear();
        }

        void BuildDogPoses(Texture2D source)
        {
            Texture2D variants = PixelTexture(SpriteSize, SpriteSize * 3);
            Color[] pixels = source.GetPixels(0, SpriteSize, SpriteSize, SpriteSize);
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
                variants.SetPixels(0, row, SpriteSize, SpriteSize, styled);
                dogs[breed] = SpriteFrom(variants, new Rect(0, row, SpriteSize, SpriteSize), ActorPivot);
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
                        'G' => new Color32(88, 128, 64, 255),
                        'g' => new Color32(153, 176, 92, 255),
                        'K' => new Color32(246, 204, 92, 255),
                        'k' => new Color32(205, 146, 54, 255),
                        _ => Color.clear
                    });
            texture.Apply(false, true);
            return SpriteFrom(texture, new Rect(0, 0, 12, rows.Length), new Vector2(.5f, 0));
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
                        'H' => new Color32(219, 163, 92, 255),
                        'D' => new Color32(91, 58, 54, 255),
                        'S' => new Color32(249, 196, 145, 255),
                        'F' => new Color32(134, 74, 60, 255),
                        'f' => new Color32(239, 163, 121, 255),
                        'T' => new Color32(113, 119, 74, 255),
                        'A' => new Color32(157, 92, 87, 255),
                        _ => new Color32(0, 0, 0, 0)
                    });
            texture.Apply(false, true);
            return SpriteFrom(texture, new Rect(0, 0, 16, rows.Length), new Vector2(.5f, 0));
        }

    }
}
