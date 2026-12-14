using UnityEngine;
using static BorderCollieRanch.RanchStage;

namespace BorderCollieRanch
{
    internal sealed class RanchHillGate
    {
        readonly Transform key, lockBody, barriers;
        readonly Transform[] doors = new Transform[2];
        float opened;
        const int Brass = 0xffc239;

        public RanchHillGate(RanchStage stage)
        {
            var gate = RanchMap.HillGate;
            barriers = stage.Place(stage.Shape("北坡围绳", m =>
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float start = gate.x + s * 1.68f;
                    float end = s < 0 ? RanchMap.EastBank : RanchMap.Width;
                    int count = Mathf.CeilToInt(Mathf.Abs(end - start) / 1.55f);
                    for (int i = 0; i < count; i++)
                    {
                        float x = Mathf.Lerp(start, end, (i + 1f) / count);
                        m.Box(0x96542e, x, .34f, gate.y, .13f, .68f, .13f);
                        m.Box(0xe1ac58, x, .69f, gate.y, .16f, .08f, .16f);
                    }
                    m.Box(0xe2b761, (start + end) * .5f, .49f, gate.y, Mathf.Abs(end - start), .078f, .076f);
                }
            }));
            var leaf = stage.Shape("山坡木门", m =>
            {
                for (int j = 0; j < 5; j++) m.Box(0xb77135, .18f + j * .32f, .62f, 0, .267f, 1.12f, .128f);
                m.Box(0x724433, .83f, .26f, 0, 1.63f, .14f, .18f);
                m.Box(0xf0b75c, .83f, 1.01f, 0, 1.63f, .14f, .18f);
                m.Box(0x97532d, .83f, .66f, -.117f, 1.66f, .14f, .08f, roll: 25);
                m.Box(0x70432d, 0, .71f, 0, .22f, 1.44f, .23f);
                m.Box(Brass, 0, 1.47f, 0, .28f, .12f, .28f);
            });
            for (int i = 0; i < 2; i++)
            {
                doors[i] = stage.Place(leaf, at: At(gate + Vector2.right * (i == 0 ? -1.68f : 1.68f)));
                doors[i].localScale = new Vector3(i == 0 ? 1 : -1, 1, 1);
            }
            lockBody = stage.Place(stage.Shape("黄铜锁", m =>
            {
                m.Oval(0x45352f, 0, .94f, 0, .47f, .64f, .24f);
                m.Box(Brass, 0, .64f, -.08f, .66f, .58f, .4f);
                m.Box(0x432b23, 0, .7f, -.29f, .106f, .25f, .05f);
            }), at: At(gate - Vector2.up * .19f));
            key = stage.Place(stage.Shape("林姨的钥匙", m =>
            {
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6;
                    m.Box(Brass, -.43f + .304f * Mathf.Cos(a), 0, .304f * Mathf.Sin(a), .134f, .17f, .197f, yaw: -30 * i);
                }
                m.Box(Brass, .3f, 0, 0, .917f, .17f, .149f);
                m.Box(Brass, .67f, 0, -.16f, .15f, .18f, .34f);
                m.Box(Brass, .4f, 0, -.112f, .11f, .18f, .22f);
            }), shadows: false);
        }

        public void Draw(RanchSession run, float story, float t, float dt)
        {
            opened = run.HillUnlocked ? Mathf.MoveTowards(opened, 1, dt * 1.45f) : 0;
            float angle = Mathf.SmoothStep(0, 95, opened * 1.6f);
            doors[0].localRotation = Quaternion.Euler(0, -angle, 0);
            doors[1].localRotation = Quaternion.Euler(0, angle, 0);
            // Clear the planting grid once the gate has swung open.
            foreach (Transform door in doors)
            {
                door.localScale = new Vector3(door.localScale.x, 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.66f, 1, opened)), 1);
                door.gameObject.SetActive(opened < 1);
            }
            lockBody.gameObject.SetActive(!run.HillUnlocked);
            barriers.gameObject.SetActive(opened < 1);
            barriers.localPosition = Vector3.down * opened;
            bool giving = story >= 0 && story < .35f;
            key.gameObject.SetActive(giving || story > .7f || run.HasHillKey);
            Vector2 p = giving ? RanchMap.Market + new Vector2(Mathf.Lerp(.72f, -.9f, Mathf.SmoothStep(0, 1, story / .28f)), -.59f)
                : RanchMap.HillGate - Vector2.up * .68f;
            key.localPosition = At(p, 2.56f + .16f * Mathf.Sin(t * 4));
            key.localRotation = Quaternion.Euler(-32, 0, 9 * Mathf.Sin(t * 3));
        }
    }
}
