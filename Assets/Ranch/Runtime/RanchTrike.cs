using UnityEngine;
using static BorderCollieRanch.RanchStage;

namespace BorderCollieRanch
{
    internal sealed class RanchTrike
    {
        readonly Transform root, parasol;
        readonly Transform[] wheels = new Transform[3], cargo = new Transform[RanchTownState.Capacity];
        readonly RanchActor rider;
        readonly Mesh melon, pumpkin;
        readonly MeshFilter[] cargoMeshes = new MeshFilter[RanchTownState.Capacity];
        float rotation, yaw;

        public RanchTrike(RanchStage stage, bool riding)
        {
            root = Group("载货三轮车", stage.Root);
            const int Blue = 0x20818a, Light = 0x4cbcc1, Iron = 0x334154, Silver = 0xb6c5c4;
            stage.Place(stage.Shape("三轮车架", m =>
            {
                m.Box(Iron, 0, .38f, .14f, .21f, .15f, 2);
                m.Box(Blue, 0, .54f, .65f, 1.51f, .19f, 1.43f);
                for (int i = -2; i <= 2; i++) m.Box(0xd89a59, i * .27f, .65f, .65f, .253f, .061f, 1.32f);
                for (int s = -1; s <= 1; s += 2)
                {
                    m.Box(Blue, .73f * s, .79f, .65f, .09f, .42f, 1.46f);
                    m.Box(Light, .73f * s, 1, .65f, .1f, .064f, 1.46f);
                    m.Box(Blue, 0, .79f, .65f + s * .68f, 1.48f, .42f, .093f);
                    m.Box(Light, 0, 1, .65f + s * .68f, 1.53f, .055f, .093f);
                    m.Box(0xe34435, s * .53f, .7f, 1.39f, .19f, .14f, .054f);
                    m.Beam(Silver, new(s * .105f, .34f, -1.01f), new(s * .105f, 1.11f, -.84f), .063f);
                    m.Box(Iron, s * .36f, 1.12f, -.84f, .28f, .085f, .103f);
                    m.Box(Iron, s * .25f, .25f, -.55f, .27f, .054f, .14f);
                }
                m.Beam(Blue, new(0, .37f, -.39f), new(0, .82f, -.36f), .153f);
                m.Oval(0x583931, 0, .83f, -.34f, .56f, .17f, .39f);
                m.Box(Silver, 0, 1.12f, -.84f, .71f, .066f, .067f);
                m.Oval(Blue, 0, .92f, -1, .32f, .33f, .28f);
                m.Oval(0xffea98, 0, .92f, -1.11f, .251f, .255f, .095f);
            }), root);
            Mesh wheel = stage.Shape("车轮", m =>
            {
                m.Beam(0x242938, new(-.09f, 0, 0), new(.09f, 0, 0), .74f, .74f, 16);
                m.Beam(0x7c898e, new(-.1f, 0, 0), new(.1f, 0, 0), .53f, .53f, 16);
                for (int i = 0; i < 4; i++) m.Box(Silver, 0, 0, 0, .21f, .049f, .48f, pitch: i * 45);
                m.Beam(Iron, new(-.12f, 0, 0), new(.12f, 0, 0), .19f);
            });
            for (int i = 0; i < 3; i++) wheels[i] = stage.Place(wheel, root, new(i == 0 ? 0 : i == 1 ? -.77f : .77f, .37f, i == 0 ? -1.01f : .73f));
            melon = stage.Shape("西瓜", RanchTownModels.Melon);
            pumpkin = stage.Shape("南瓜", RanchTownModels.Pumpkin);
            for (int i = 0; i < cargo.Length; i++)
            {
                cargo[i] = stage.Place(melon, root, new((i % 3 - 1) * .45f, .705f, .365f + i / 3 * .54f));
                cargoMeshes[i] = cargo[i].GetComponent<MeshFilter>();
                cargo[i].localScale = Vector3.one * .64f;
            }
            if (!riding) return;
            yaw = 180;
            rider = RanchActor.Person(stage, "骑手", 0x41877b, 0x345674, 0x955334, riding: true);
            rider.Root.SetParent(root, false);
            rider.Root.localScale = Vector3.one * .92f;
            parasol = stage.Place(stage.Shape("瓜摊遮阳伞", m =>
            {
                m.Box(0x8f5435, .73f, 1.67f, .83f, .07f, 1.77f, .07f);
                for (int i = 0; i < 12; i++)
                {
                    Vector3 Edge(int j) => new(1.17f + 1.07f * Mathf.Cos(j * Mathf.PI / 6), 2.21f, .83f + 1.07f * Mathf.Sin(j * Mathf.PI / 6));
                    Vector3 tip = new(1.17f, 2.64f, .83f);
                    var a = Edge(i); var b = Edge(i + 1);
                    int c = i % 2 == 0 ? 0xec593f : 0xffedbb;
                    m.Face(c, b, a, tip, tip);
                    m.Face(c, a, b, b - Vector3.up * .17f, a - Vector3.up * .17f);
                }
                m.Oval(0xffc54e, 1.17f, 2.66f, .83f, .2f, .19f, .2f);
            }), root);
        }

        public void Draw(Vector2 at, float heading, int count, float distance, bool selling = false, int pumpkins = 0)
        {
            root.localPosition = At(at, .056f);
            yaw = rider == null ? heading : Mathf.MoveTowardsAngle(yaw, heading, Time.deltaTime * 600);
            root.localRotation = Quaternion.Euler(0, yaw, 0);
            rotation -= distance / .37f * Mathf.Rad2Deg;
            foreach (var w in wheels) w.localRotation = Quaternion.Euler(rotation, 0, 0);
            for (int i = 0; i < cargo.Length; i++)
            {
                cargo[i].gameObject.SetActive(i < count + pumpkins);
                var model = i < count ? melon : pumpkin;
                if (cargoMeshes[i].sharedMesh != model) cargoMeshes[i].sharedMesh = model;
            }
            if (rider == null) return;
            parasol.gameObject.SetActive(selling);
            rider.Ride(rotation, distance > 0);
        }
    }
}
