using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BorderCollieRanch
{
    public sealed class RanchHouse : RanchInterior
    {
        const float Scale = 3f;
        const float RestSeconds = 3f;
        static readonly Vector2 Door = new(128f, 17f);
        static readonly Vector2 Bed = new(58f, 79f);
        static readonly Vector2 Table = new(174f, 81f);
        static readonly Vector2 Bowl = new(184f, 46f);
        static readonly Rect BedBounds = Rect.MinMaxRect(35f, 79f, 76f, 123f);
        static readonly Rect TableBounds = Rect.MinMaxRect(151f, 90f, 201f, 120f);

        enum Place { None, Door, Bed, Table, Bowl }

        RanchGame game;
        RanchActor player, dog;
        RanchEnergyMeter playerEnergy, dogEnergy;
        Text stocks, actionLabel, message, outside;
        bool WithDog => game.Sim.DogIndoors;
        Button actionButton, exitButton, saveButton;
        Vector2 position = new(128f, 34f);
        Vector2 dogPosition = new(144f, 27f);
        float facing = 1f, dogFacing = 1f, elapsed;
        Place activity;
        Transform kibble, spoon;
        float Duration => activity == Place.Bed ? RestSeconds : 2.4f;
        RanchSession Session => game.Sim.Session;

        internal override void Initialize(RanchGame ranch, Font font)
        {
            game = ranch;
            RectTransform canvas = CreateInteriorCanvas(RanchUi.Ink);
            RectTransform frame = RanchUi.Rect(canvas, "牧场房屋画面", RanchUi.Center, Vector2.zero, new Vector2(1120, 650));
            RanchUi.Text(frame, font, "牧场房屋", new Vector2(0, 0), new Vector2(420, 53), 36, RanchUi.Cream, true);
            RanchUi.Text(frame, font, "WASD 移动 · E 互动 · Esc 出门", new Vector2(2, -54), new Vector2(670, 32), 17, RanchUi.Soft);

            RectTransform room = RanchUi.Rect(frame, "屋内", RanchUi.Left, new Vector2(0, -96), new Vector2(768, 528));
            CreateRoom(room, RanchUi.Ink);
            RanchRooms.LightHouse(Stage);
            Stage.Place(Stage.Shape("木屋", RanchRooms.House));
            if (WithDog) dog = RanchActor.Dog(Stage, Session.ActiveDog);
            player = RanchActor.Farmer(Stage);
            kibble = Stage.Place(Stage.Shape("狗粮", m =>
            {
                for (int i = 0; i < 9; i++)
                    m.Oval(i % 2 == 0 ? 0xd88e43 : 0xf3ba71, (i % 3 - 1) * .16f, .067f, (i / 3 - 1) * .16f, .18f, .152f, .17f, 6, 4);
            }), at: new(11.5f, .419f, 2.875f));
            spoon = Stage.Place(Stage.Shape("餐勺", m =>
            {
                m.Box(0xb88351, 0, 0, -.13f, .061f, .061f, .33f);
                m.Oval(0xffe1a2, 0, 0, 0, .208f, .099f, .19f);
                m.Oval(0xf59841, 0, .055f, 0, .136f, .1f, .12f);
            }));
            kibble.gameObject.SetActive(false);
            spoon.gameObject.SetActive(false);
            Label(Bed, "床");
            Label(Table, "餐桌");
            Label(Bowl, "狗碗");

            RectTransform panel = RanchUi.Paint(frame, "休息和用餐", RanchUi.Left, new Vector2(793, -96), new Vector2(317, 528), RanchUi.Surface);
            RanchUi.Text(panel, font, "体力", new Vector2(22, -14), new Vector2(270, 43), 24, RanchUi.Cream, true);
            playerEnergy = new RanchEnergyMeter(panel, font, new Vector2(23, -63), RanchUi.Gold);
            dogEnergy = new RanchEnergyMeter(panel, font, new Vector2(23, -104), new Color32(147, 191, 119, 255));
            stocks = RanchUi.Text(panel, font, "", new Vector2(23, -144), new Vector2(268, 37), 16, RanchUi.Soft);
            RanchUi.Paint(panel, "分隔", RanchUi.Left, new Vector2(22, -190), new Vector2(273, 1), RanchUi.Line);
            message = RanchUi.Text(panel, font, "靠近床、餐桌或狗碗。", new Vector2(22, -204), new Vector2(273, 58), 17, RanchUi.Cream);
            message.horizontalOverflow = HorizontalWrapMode.Wrap;
            actionButton = RanchUi.Button(panel, font, "互动", new Vector2(22, -271), new Vector2(273, 48), Interact, true);
            actionLabel = actionButton.GetComponentInChildren<Text>();
            outside = RanchUi.Text(panel, font, "", new Vector2(22, -324), new Vector2(273, 75), 15, RanchUi.Soft);
            exitButton = RanchUi.Button(panel, font, "离开房屋", new Vector2(22, -408), new Vector2(273, 42), game.LeaveInterior);
            saveButton = RanchUi.Button(panel, font, "保存并返回主菜单", new Vector2(22, -465), new Vector2(273, 42), game.SaveAndExit);
            UpdateActors(Vector2.zero, Vector2.zero);
            Refresh();

            void Label(Vector2 at, string label) => RanchUi.Text(room, font, label,
                new Vector2(at.x * Scale - 36f, -(176f - at.y) * Scale - 4f), new Vector2(72f, 22f), 14,
                RanchUi.Cream, true, TextAnchor.MiddleCenter);
        }

        void Update()
        {
            if (game == null)
                return;
            if (activity != Place.None)
            {
                Animate(Time.deltaTime);
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                game.LeaveInterior();
                return;
            }
            Vector2 direction = new(
                (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0),
                (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0));
            if (direction.x != 0)
                facing = Mathf.Sign(direction.x);
            Vector2 next = Move(position, direction.normalized * (66f * Time.deltaTime));
            Vector2 toward = position - dogPosition;
            Vector2 nextDog = toward.sqrMagnitude > 17f * 17f
                ? Move(dogPosition, toward.normalized * (Mathf.Min(toward.magnitude - 17f, 69f * Time.deltaTime))) : dogPosition;
            if (Mathf.Abs(nextDog.x - dogPosition.x) > .01f)
                dogFacing = Mathf.Sign(nextDog.x - dogPosition.x);
            Vector2 motion = next - position;
            Vector2 dogMotion = nextDog - dogPosition;
            position = next;
            dogPosition = nextDog;
            UpdateActors(motion, dogMotion);
            if (keyboard.eKey.wasPressedThisFrame)
                Interact();
            Refresh();
        }

        static Vector2 Move(Vector2 from, Vector2 delta)
        {
            Vector2 next = new(Mathf.Clamp(from.x + delta.x, 18f, 239f), from.y);
            if (!BedBounds.Contains(next) && !TableBounds.Contains(next))
                from.x = next.x;
            next = new Vector2(from.x, Mathf.Clamp(from.y + delta.y, 14f, 125f));
            if (!BedBounds.Contains(next) && !TableBounds.Contains(next))
                from.y = next.y;
            return from;
        }

        void UpdateActors(Vector2 move, Vector2 dogMove)
        {
            player.Move(position / RanchMap.Ppu, move.normalized, facing, Time.time, .05f);
            dog?.Move(dogPosition / RanchMap.Ppu, dogMove.normalized, dogFacing, Time.time, .05f);
        }

        Place Nearby()
        {
            if ((position - Door).sqrMagnitude < 18f * 18f) return Place.Door;
            if ((position - Bed).sqrMagnitude < 21f * 21f) return Place.Bed;
            if ((position - Table).sqrMagnitude < 21f * 21f) return Place.Table;
            if ((position - Bowl).sqrMagnitude < 19f * 19f) return Place.Bowl;
            return Place.None;
        }

        void Interact()
        {
            if (activity != Place.None) return;
            Place place = Nearby();
            if (place == Place.None) return;
            if (place == Place.Door) { game.LeaveInterior(); return; }
            var energy = Session.Energy;
            string blocked = place switch
            {
                Place.Bed when !WithDog && energy.Player == RanchEnergy.Full => "你的体力已满，牧犬还在外面。",
                Place.Bowl when !WithDog => "牧犬在外面。出门后按 R 召回，再进屋喂食。",
                Place.Bed when !energy.CanRest(Session.ActiveDog) => "你和牧犬的体力都是满的。",
                Place.Table when energy.Player == RanchEnergy.Full => "你的体力已满。",
                Place.Table when energy.Meals == 0 => "餐食用完了，可以去集市购买。",
                Place.Bowl when energy.Dog(Session.ActiveDog) == RanchEnergy.Full => "牧犬的体力已满。",
                Place.Bowl when energy.DogFood == 0 => "狗粮用完了，可以去集市购买。",
                _ => null
            };
            if (blocked != null) { ShowMessage(blocked); return; }
            activity = place;
            elapsed = 0;
            ShowMessage(place == Place.Bed ? WithDog ? "牧犬在床边陪你休息。" : "你躺下休息，牧犬继续在外面工作。" :
                place == Place.Bowl ? "牧犬正在吃狗粮。" : "坐下来吃一份热饭。");
            Animate(0);
        }

        void Animate(float dt)
        {
            elapsed = Mathf.Min(Duration, elapsed + dt);
            float progress = elapsed / Duration;
            float blend = Mathf.SmoothStep(0, 1, Mathf.Min(progress, 1 - progress) * 4);
            UpdateActors(Vector2.zero, Vector2.zero);
            switch (activity)
            {
                case Place.Bed:
                    player.Rest(blend, elapsed);
                    dog?.Rest(blend, elapsed);
                    break;
                case Place.Bowl:
                    player.Move(Vector2.Lerp(position / RanchMap.Ppu, new Vector2(10.51f, 2.86f), blend),
                        Vector2.zero, 1, Time.time, .05f);
                    dog.Eat(new(12.38f, 2.875f), 90, blend, elapsed);
                    kibble.gameObject.SetActive(progress < .8f);
                    kibble.localScale = Vector3.one * Mathf.Min(blend, 1 - Mathf.InverseLerp(.29f, .8f, progress));
                    break;
                case Place.Table:
                    player.Eat(new(10.02f, 5.09f), 180, blend, elapsed);
                    float scoop = Mathf.Sin(Mathf.PI * Mathf.Repeat((progress - .2f) * 5, 1));
                    spoon.gameObject.SetActive(progress > .2f && progress < .8f);
                    spoon.localPosition = Vector3.Lerp(new(10, 1.21f, 6.44f), new(10, 1.37f, 5.63f), scoop);
                    break;
            }
            if (elapsed >= Duration)
            {
                var energy = Session.Energy;
                if (activity == Place.Bed)
                {
                    energy.Rest(Session.ActiveDog, WithDog);
                    ShowMessage(WithDog ? $"你和牧犬各恢复了最多 {RanchEnergy.RestGain} 点体力。" : $"你恢复了最多 {RanchEnergy.RestGain} 点体力。");
                }
                else if (activity == Place.Bowl && energy.FeedDog(Session.ActiveDog))
                    ShowMessage($"牧犬吃完了，恢复最多 {RanchEnergy.MealGain} 点体力。");
                else if (activity == Place.Table && energy.Eat())
                    ShowMessage($"吃完了，恢复最多 {RanchEnergy.MealGain} 点体力。");
                activity = Place.None;
            }
            Refresh();
        }

        internal override void ShowMessage(string value) => message.text = value;

        void Refresh()
        {
            RanchEnergy energy = Session.Energy;
            playerEnergy.Refresh("人物体力", energy.Player);
            dogEnergy.Refresh("牧犬体力", energy.Dog(Session.ActiveDog));
            stocks.text = $"餐食 {energy.Meals} 份    狗粮 {energy.DogFood} 份";
            var sim = game.Sim;
            string status = WithDog ? "牧犬在屋内" : sim.DogChasingRaider ? "牧犬在护田" :
                sim.DogMode == DogMode.Herd ? "牧犬在赶羊" : "牧犬在屋外";
            outside.text = $"{status}   ·   吃饱 {Session.GrazedCount}/{Session.Flock.Count} 只\n归圈 {Session.HomeCount}/{Session.Flock.Count} 只";
            bool busy = activity != Place.None;
            Place place = Nearby();
            actionLabel.text = busy ? $"{(activity == Place.Bed ? "休息中" : "用餐中")} {Mathf.CeilToInt(Duration - elapsed)} 秒" : place switch
            {
                Place.Door => "E 出门",
                Place.Bed => WithDog ? "E 一起休息" : "E 休息",
                Place.Table => "E 吃一份餐食",
                Place.Bowl => WithDog ? "E 喂一份狗粮" : "牧犬在屋外",
                _ => "走近家具后互动"
            };
            actionButton.interactable = !busy && place != Place.None;
            exitButton.interactable = saveButton.interactable = !busy;
        }
    }
}
