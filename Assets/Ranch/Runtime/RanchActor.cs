using UnityEngine;
using static BorderCollieRanch.RanchStage;

namespace BorderCollieRanch
{
    internal sealed class RanchActor
    {
        public readonly Transform Root;
        readonly Transform body, head, tail, eyes;
        readonly Transform[] legs;
        readonly Transform[] coats;
        readonly Transform sparkles;
        readonly bool human;
        readonly float stride;
        bool posed;
        const int Ink = 0x31282a, Cream = 0xfff5dd, Skin = 0xffbd85;

        RanchActor(RanchStage stage, string name, bool human, Mesh torso, Mesh face, Mesh foot,
            float hip, float span, float length, Vector3 neck, float stride)
        {
            this.human = human;
            this.stride = stride;
            Root = Group(name, stage.Root);
            body = stage.Place(torso, Root);
            head = stage.Place(face, body, neck);
            legs = new Transform[human ? 2 : 4];
            for (int i = 0; i < legs.Length; i++)
                legs[i] = stage.Place(foot, body, new Vector3(i % 2 == 0 ? -span : span, hip, i < 2 ? -length : length));
        }

        public static RanchActor Farmer(RanchStage stage, bool merchant = false)
        {
            return merchant ? Person(stage, "林姨", 0x829255, 0xb45449, 0xb74836)
                : Person(stage, "牧羊人", 0x41877b, 0x345674, 0x955334);
        }

        public static RanchActor Person(RanchStage stage, string name, int jacket, int bib, int ribbon, bool uniform = false, bool riding = false)
        {
            var torso = stage.Shape(name + "衣服", m =>
            {
                m.Box(jacket, 0, .81f, 0, .57f, .63f, .4f);
                m.Box(bib, 0, .65f, -.02f, .6f, .35f, .44f);
                m.Box(bib, 0, .9f, -.22f, .4f, .3f, .06f);
                m.Box(0xffba4a, 0, 1.11f, 0, .6f, .105f, .44f);
                for (int s = -1; s <= 1; s += 2)
                {
                    if (riding)
                    {
                        m.Beam(jacket, new(.32f * s, .98f, 0), new(.37f * s, .79f, -.46f), .22f);
                        m.Oval(Skin, .37f * s, .79f, -.528f, .19f, .2f, .2f);
                    }
                    else
                    {
                        m.Box(jacket, .35f * s, .86f, 0, .18f, .4f, .34f, roll: s * 9);
                        m.Oval(Skin, .37f * s, .64f, -.06f, .2f, .23f, .23f);
                    }
                    m.Box(0xffcd64, .14f * s, 1, -.26f, .06f, .06f, .04f);
                }
            });
            var face = stage.Shape(name + "帽子", m =>
            {
                m.Oval(0x703d2c, 0, .27f, .045f, .83f, .75f, .74f, 10);
                m.Oval(Skin, 0, .23f, -.105f, .75f, .66f, .65f, 12, 7);
                for (int s = -1; s <= 1; s += 2)
                {
                    m.Box(Ink, s * .15f, .26f, -.409f, .066f, .115f, .06f);
                    m.Oval(0xf28a69, s * .227f, .153f, -.35f, .12f, .071f, .06f);
                    m.Oval(0x6a3826, s * .33f, .37f, -.17f, .14f, .33f, .24f);
                }
                m.Box(0x994e3f, 0, .13f, -.412f, .102f, .033f, .04f);
                if (uniform)
                {
                    m.Beam(0x19293e, new(0, .46f, 0), new(0, .73f, 0), .84f, .98f, 14);
                    m.Beam(0x345378, new(0, .73f, 0), new(0, .8f, 0), 1, .95f, 14);
                    m.Oval(0x191f2b, 0, .5f, -.36f, .79f, .07f, .66f);
                    m.Box(0xfcd063, 0, .634f, -.454f, .18f, .162f, .052f);
                    return;
                }
                m.Beam(0xb56935, new(0, .46f, 0), new(0, .51f, 0), 1.18f, 1.24f, 16);
                m.Beam(0xffca68, new(0, .51f, 0), new(0, .57f, 0), 1.24f, 1.17f, 16);
                m.Beam(0xf1aa4c, new(0, .55f, 0), new(0, .88f, 0), .83f, .64f, 12);
                m.Beam(ribbon, new(0, .56f, 0), new(0, .66f, 0), .85f, .78f, 12);
                m.Oval(0xffdb84, 0, .88f, 0, .63f, .08f, .63f, 12, 4);
            });
            var boot = stage.Shape("皮靴", m =>
            {
                m.Box(0x35455a, 0, -.155f, 0, .205f, .32f, .26f);
                m.Box(0x633d2c, 0, -.38f, -.05f, .23f, .22f, .37f);
                m.Box(Ink, 0, -.485f, -.06f, .24f, .06f, .39f);
            });
            return new RanchActor(stage, name, true, torso, face, boot, .52f, .15f, 0, new(0, 1.09f, -.17f), 32);
        }

        RanchActor(RanchStage stage, string name, SheepBreed breed, Mesh torso, Mesh face, Mesh foot)
            : this(stage, name, false, torso, face, foot, .42f, .22f, .32f, new(0, .75f, -.43f), 30)
        {
            sparkles = stage.Place(stage.Shape("成长金星", m =>
            {
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.PI * .4f;
                    float x = Mathf.Cos(a) * .8f, z = Mathf.Sin(a) * .8f;
                    m.Box(0xffbc2d, x, 0, z, .26f, .075f, .075f);
                    m.Box(0xffe970, x, 0, z, .075f, .34f, .12f);
                }
            }), Root, shadows: false);
            coats = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                bool bare = i == 0;
                int wool = bare ? 0xdda788 : breed == SheepBreed.Leader ? 0xfff9e6 : 0xffebc9;
                var fleece = stage.Shape("羊毛" + wool + "-" + i, m =>
                {
                    m.Oval(wool, 0, .64f, 0, .78f, .74f, 1.1f, 10, 6);
                    if (bare) return;
                    for (int k = 0; k < 9; k++)
                    {
                        float a = k * Mathf.PI * 2 / 9;
                        m.Oval(wool, .275f * Mathf.Cos(a), .66f, .39f * Mathf.Sin(a), .44f, .56f, .51f);
                    }
                    for (int k = -1; k <= 1; k++)
                        m.Oval(Cream, 0, .9f, k * .29f, .59f, .39f, .5f);
                });
                coats[i] = stage.Place(fleece, body);
                if (i == 2) coats[i].localScale = new(1.14f, 1.13f, 1.12f);
            }
            eyes = stage.Place(stage.Shape("羊眼", m =>
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    m.Oval(0x211d22, s * .17f, 0, 0, .095f, .12f, .09f);
                    m.Oval(Cream, s * .17f, .032f, -.035f, .035f, .04f, .04f, 5, 3);
                }
            }), head, new(0, .15f, -.398f));
        }

        public static RanchActor MakeSheep(RanchStage stage, Sheep sheep)
        {
            var breed = sheep.Breed;
            int faceColor = breed == SheepBreed.BlackHead ? 0x494046 : 0xbc815a;
            var torso = stage.Shape("羊身" + breed, m =>
            {
                m.Oval(Cream, 0, .62f, .57f, .235f, .27f, .26f);
                if (breed != SheepBreed.Leader) return;
                m.Box(0xb0392a, 0, .72f, -.47f, .86f, .29f, .16f);
                m.Oval(0xffb122, 0, .49f, -.62f, .22f, .24f, .18f);
            });
            var face = stage.Shape("羊头" + breed, m =>
            {
                m.Oval(faceColor, 0, .1f, -.17f, .58f, .62f, .56f, 10);
                m.Oval(breed == SheepBreed.BlackHead ? 0x79615a : 0xe9ae81, 0, .015f, -.39f, .36f, .25f, .29f);
                m.Oval(Ink, 0, .072f, -.52f, .115f, .069f, .072f);
                for (int s = -1; s <= 1; s += 2)
                {
                    m.Beam(faceColor, new(.22f * s, .25f, -.12f), new(.49f * s, .14f, -.12f), .2f, .11f);
                    if (breed != SheepBreed.BareHead)
                        m.Oval(Cream, .115f * s, .37f, -.15f, .39f, .28f, .5f);
                }
            });
            return new RanchActor(stage, sheep.Name, breed, torso, face, Foot(stage, faceColor, Ink));
        }

        static Mesh Foot(RanchStage stage, int fur, int paw) => stage.Shape("足" + fur + "/" + paw, m =>
        {
            m.Beam(fur, Vector3.zero, new(0, -.33f, 0), .18f, .13f);
            m.Box(paw, 0, -.345f, -.016f, .15f, .15f, .184f);
        });

        RanchActor(RanchStage stage, string name, Mesh torso, Mesh face, Mesh foot, Mesh brush)
            : this(stage, name, false, torso, face, foot, .42f, .18f, .34f, new(0, .72f, -.45f), 42)
        {
            tail = stage.Place(brush, body, new(0, .65f, .42f));
        }

        public static RanchActor Dog(RanchStage stage, DogBreed breed)
        {
            string name = RanchDog.For(breed).Name;
            bool collie = breed == DogBreed.BorderCollie, lab = breed == DogBreed.Labrador;
            int fur = collie ? 0x272736 : lab ? 0xe5a04d : breed == DogBreed.Corgi ? 0xc66b2b : 0x493427;
            int bib = lab ? 0xffcd74 : breed == DogBreed.GermanShepherd ? 0xd88c49 : Cream;
            var torso = stage.Shape(name + "身", m =>
            {
                m.Oval(fur, 0, .57f, 0, .63f, .63f, 1.21f, 10);
                m.Oval(bib, 0, .62f, -.33f, .71f, .7f, .47f);
                m.Oval(0xb84332, 0, .79f, -.4f, .69f, .18f, .53f);
            });
            var face = stage.Shape(name + "头", m =>
            {
                m.Oval(fur, 0, .16f, -.115f, .72f, .67f, .67f, 10, 7);
                m.Oval(bib, 0, .08f, -.391f, .43f, .32f, .43f);
                if (collie || breed == DogBreed.Corgi)
                    m.Oval(Cream, 0, .32f, -.272f, .15f, .39f, .42f);
                for (int s = -1; s <= 1; s += 2)
                {
                    if (lab) m.Oval(0xb67135, .335f * s, .08f, -.055f, .18f, .52f, .36f);
                    else
                    {
                        m.Beam(fur, new(.21f * s, .34f, -.07f), new(.32f * s, .73f, -.02f), .355f, 0, 5);
                        m.Beam(0xb4725c, new(.235f * s, .385f, -.195f), new(.308f * s, .65f, -.07f), .129f, 0, 4);
                    }
                    m.Oval(0xe8b069, s * .176f, .245f, -.389f, .116f, .126f, .077f);
                    m.Oval(Ink, s * .176f, .244f, -.414f, .083f, .095f, .072f);
                }
                m.Oval(0x251f26, 0, .15f, -.586f, .175f, .122f, .13f);
                m.Oval(0xf27672, 0, -.057f, -.498f, .125f, .17f, .09f);
            });
            var brush = stage.Shape(name + "尾", m =>
            {
                m.Beam(fur, Vector3.zero, new(0, .135f, .44f), .13f, .23f);
                m.Beam(bib, new(0, .135f, .44f), new(0, .28f, .64f), .23f, .055f);
            });
            var dog = new RanchActor(stage, name, torso, face, Foot(stage, fur, bib), brush);
            float size = breed switch { DogBreed.GermanShepherd => 1.08f, DogBreed.Labrador => 1.02f, _ => .93f };
            dog.Root.localScale = new Vector3(1, breed == DogBreed.Corgi ? .72f : 1, 1) * size;
            return dog;
        }

        public void Move(Vector2 position, Vector2 velocity, float facing, float time, float floor = 0)
        {
            bool walking = velocity.sqrMagnitude > .02f;
            float yaw = walking ? Mathf.Atan2(-velocity.x, -velocity.y) * Mathf.Rad2Deg : -facing * (human ? 21 : 62);
            Root.localPosition = At(position, floor);
            var direction = Quaternion.Euler(0, yaw, 0);
            Root.localRotation = posed ? Quaternion.RotateTowards(Root.localRotation, direction, Time.deltaTime * 650) : direction;
            posed = true;
            float step = walking ? Mathf.Sin(time * (human ? 13 : 17)) : 0;
            body.localPosition = Vector3.up * (walking ? .066f * Mathf.Abs(step) : .014f * (1 + Mathf.Sin(time * 3)));
            for (int i = 0; i < legs.Length; i++)
                legs[i].localRotation = Quaternion.Euler(step * stride * (i == 0 || i == 3 ? 1 : -1), 0, 0);
            if (tail) tail.localRotation = Quaternion.Euler(0, Mathf.Sin(time * 10) * 24, 0);
            head.localRotation = Quaternion.Euler(human ? 33 : 12, 0, 0);
        }

        public void Ride(float rotation, bool moving)
        {
            Root.localPosition = new Vector3(0, .4f, -.35f);
            Root.localRotation = Quaternion.identity;
            head.localRotation = Quaternion.Euler(23, 0, 0);
            float pedal = moving ? Mathf.Sin(rotation * Mathf.Deg2Rad * .48f) : 0;
            body.localPosition = Vector3.up * (.017f * Mathf.Abs(pedal));
            for (int i = 0; i < 2; i++)
                legs[i].localRotation = Quaternion.Euler(31 + (i == 0 ? 1 : -1) * 25 * pedal, 0, 0);
        }

        public void Rest(float blend, float t)
        {
            // Interpolate from the standing pose each frame, independent of the previous animation frame.
            posed = false;
            float breath = Mathf.Sin(t * 5f);
            if (human)
            {
                var pillow = new Vector3(3.55f, 1.24f + .026f * breath, 5.32f);
                Root.localPosition = Vector3.Lerp(Root.localPosition, pillow, blend);
                Root.localRotation = Quaternion.Slerp(Root.localRotation, Quaternion.Euler(90, 0, 0), blend);
                head.localRotation = Quaternion.Euler(Mathf.Lerp(33, 2, blend), 0, 0);
            }
            else
            {
                Root.localPosition = Vector3.Lerp(Root.localPosition, new Vector3(5.51f, .06f, 5.04f), blend);
                Root.localRotation = Quaternion.Slerp(Root.localRotation, Quaternion.Euler(0, 65, 0), blend);
                body.localPosition = Vector3.up * ((-.26f + breath * .019f) * blend);
                head.localRotation = Quaternion.Euler(Mathf.Lerp(12, -28, blend), 0, 0);
                if (tail) tail.localRotation = Quaternion.Slerp(tail.localRotation, Quaternion.Euler(14, 58 + breath * 3, 0), blend);
                for (int i = 0; i < legs.Length; i++)
                    legs[i].localRotation = Quaternion.Euler((i < 2 ? 78 : -78) * blend, 0, 0);
            }
        }

        public void Eat(Vector2 target, float yaw, float blend, float t)
        {
            posed = false;
            Root.localPosition = Vector3.Lerp(Root.localPosition, At(target, .05f), blend);
            Root.localRotation = Quaternion.Slerp(Root.localRotation, Quaternion.Euler(0, yaw, 0), blend);
            float bite = Mathf.Sin(t * 15);
            head.localRotation = Quaternion.Euler(Mathf.Lerp(human ? 33 : 12,
                human ? 9 + bite * 9 : -43 + bite * 10, blend), 0, 0);
            if (tail) tail.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 19) * 31, 0);
        }

        public void Graze(Sheep animal, RanchConfig config, float t, bool shaving, float floor)
        {
            t += animal.Id * .71f;
            Move(animal.Position, animal.Velocity, animal.Facing, t, floor);
            float size = animal.Breed == SheepBreed.Leader ? 1.13f : animal.Adult ? 1 :
                Mathf.Lerp(.73f, .95f, animal.Growth / config.lambDays);
            Root.localScale = new Vector3(.77f, .86f, .735f) * size;
            float glow = animal.MaturityGlow / Sheep.MaturityGlowSeconds;
            sparkles.gameObject.SetActive(glow > 0);
            if (glow > 0)
            {
                sparkles.localPosition = Vector3.up * (2.2f - glow);
                sparkles.localRotation = Quaternion.Euler(0, t * 137, 0);
                sparkles.localScale = Vector3.one * Mathf.Min(1, glow * 4);
            }
            int coat = shaving || animal.Shorn && animal.WoolDays == 0 ? 0 : animal.CanShear(config) ? 2 : 1;
            for (int i = 0; i < 3; i++) coats[i].gameObject.SetActive(i == coat);
            bool lying = !shaving && animal.PenPose == PenIdle.Lying;
            if (lying) body.localPosition = Vector3.down * .235f;
            foreach (var leg in legs) leg.gameObject.SetActive(!lying);
            eyes.gameObject.SetActive(!animal.Resting || Mathf.Repeat(t, 4.1f) > .18f);
            if (animal.Eating || animal.EatingCrop)
                head.localRotation = Quaternion.Euler(-65 + Mathf.Sin(t * 11) * 7, 0, 0);
            else if (!shaving && animal.PenPose == PenIdle.Grooming)
                head.localRotation = Quaternion.Euler(-18, 108 + Mathf.Sin(t * 7) * 10, 0);
        }
    }
}
