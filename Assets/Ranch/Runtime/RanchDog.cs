namespace BorderCollieRanch
{
    public enum DogBreed { BorderCollie, Corgi, GermanShepherd, Labrador }

    public readonly struct RanchDog
    {
        static readonly RanchDog[] Dogs =
        {
            new("边牧", 0, 8.5f, 3.4f, 3.45f, "速度、范围和驱赶力均衡。"),
            new("柯基", 20, 9.8f, 2.8f, 2.85f, "跑得最快，适合追单只掉队的羊。"),
            new("德牧", 36, 8.1f, 3.5f, 4.5f, "驱赶力最强，擅长把羊从墙边赶开。"),
            new("拉布拉多", 30, 8.8f, 4.25f, 3.25f, "驱赶范围最大，适合散开的羊群。")
        };

        public readonly string Name;
        public readonly int Price;
        public readonly float Speed, Range, Drive;
        public readonly string Description;

        RanchDog(string name, int price, float speed, float range, float drive, string description)
        {
            Name = name;
            Price = price;
            Speed = speed;
            Range = range;
            Drive = drive;
            Description = description;
        }

        internal static int BreedCount => Dogs.Length;
        public static bool IsValid(DogBreed breed) => (uint)breed < Dogs.Length;
        public static RanchDog For(DogBreed breed) => Dogs[(int)breed];

        internal static string DisplayName(DogBreed breed, string[] names)
        {
            int index = (int)breed;
            return names != null && index < names.Length && !string.IsNullOrEmpty(names[index]) ? names[index] : For(breed).Name;
        }
    }
}
