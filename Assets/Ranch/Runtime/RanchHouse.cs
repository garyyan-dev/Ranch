using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BorderCollieRanch
{
    public sealed class RanchHouse : MonoBehaviour
    {
        [SerializeField] Texture2D interior;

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
        RanchWorldView sprites;
        Image player, dog;
        RanchEnergyMeter playerEnergy, dogEnergy;
        Text stocks, actionLabel, message;
        Button actionButton, exitButton, saveButton;
        Vector2 position = new(128f, 34f);
        Vector2 dogPosition = new(144f, 27f);
        float facing = 1f, dogFacing = 1f, restRemaining;
        RanchSession Session => game.Sim.Session;

        internal void Initialize(RanchGame ranch, Font font, RanchWorldView spriteSource)
        {
            game = ranch;
            sprites = spriteSource;
            Camera camera = new GameObject("室内相机", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(transform, false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = RanchUi.Ink;
            camera.cullingMask = 0;
            camera.allowHDR = camera.allowMSAA = false;

            RectTransform canvas = RanchUi.CreateCanvas(transform);
            RectTransform background = RanchUi.Paint(canvas, "室内底色", RanchUi.Left, Vector2.zero, Vector2.zero, RanchUi.Ink);
            RanchUi.Stretch(background);
            RectTransform frame = RanchUi.Rect(canvas, "牧场房屋画面", RanchUi.Center, Vector2.zero, new Vector2(1120, 650));
            RanchUi.Text(frame, font, "牧场房屋", new Vector2(0, 0), new Vector2(420, 53), 36, RanchUi.Cream, true);
            RanchUi.Text(frame, font, "WASD 移动 · E 互动 · Esc 出门", new Vector2(2, -54), new Vector2(670, 32), 17, RanchUi.Soft);

            RectTransform room = RanchUi.Rect(frame, "屋内", RanchUi.Left, new Vector2(0, -96), new Vector2(768, 528));
            RawImage floor = room.gameObject.AddComponent<RawImage>();
            floor.texture = interior;
            floor.color = Color.white;
            floor.raycastTarget = false;
            dog = CreateActor(room, "牧犬", sprites.HouseDogSprite(Session.ActiveDog, 0));
            player = CreateActor(room, "牧羊人", sprites.HousePlayerSprite(0));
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
            actionButton = RanchUi.Button(panel, font, "互动", new Vector2(22, -271), new Vector2(273, 48), Interact, true);
            actionLabel = actionButton.GetComponentInChildren<Text>();
            exitButton = RanchUi.Button(panel, font, "离开房屋", new Vector2(22, -408), new Vector2(273, 42), game.LeaveHouse);
            saveButton = RanchUi.Button(panel, font, "保存并返回主菜单", new Vector2(22, -465), new Vector2(273, 42), game.SaveAndExit);
            UpdateActors(false, false);
            Refresh();

            void Label(Vector2 at, string label) => RanchUi.Text(room, font, label,
                new Vector2(at.x * Scale - 36f, -(176f - at.y) * Scale - 4f), new Vector2(72f, 22f), 14,
                RanchUi.Cream, true, TextAnchor.MiddleCenter);
        }

        static Image CreateActor(RectTransform parent, string name, Sprite sprite)
        {
            RectTransform rect = RanchUi.Rect(parent, name, Vector2.zero, Vector2.zero, Vector2.one * 96f);
            rect.pivot = sprite.pivot / sprite.rect.size;
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        void Update()
        {
            if (game == null)
                return;
            if (restRemaining > 0f)
            {
                restRemaining = Mathf.Max(0f, restRemaining - Time.deltaTime);
                if (restRemaining == 0f)
                {
                    Session.Energy.Rest(Session.ActiveDog);
                    ShowMessage($"你和牧犬各恢复了最多 {RanchEnergy.RestGain} 点体力。");
                }
                Refresh();
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                game.LeaveHouse();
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
            bool playerMoving = next != position;
            bool dogMoving = nextDog != dogPosition;
            position = next;
            dogPosition = nextDog;
            UpdateActors(playerMoving, dogMoving);
            if (keyboard.eKey.wasPressedThisFrame)
                Interact();
            Refresh();
        }

        static Vector2 PixelPosition(Vector2 at) => new Vector2(Mathf.Round(at.x), Mathf.Round(at.y)) * Scale;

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

        void UpdateActors(bool playerMoving, bool dogMoving)
        {
            int walk = 1 + (Mathf.FloorToInt(Time.time * 8f) % 3);
            player.sprite = sprites.HousePlayerSprite(playerMoving ? walk : 0);
            dog.sprite = sprites.HouseDogSprite(Session.ActiveDog, dogMoving ? walk : 0);
            player.rectTransform.anchoredPosition = PixelPosition(position);
            dog.rectTransform.anchoredPosition = PixelPosition(dogPosition);
            player.rectTransform.localScale = new Vector3(facing, 1f, 1f);
            dog.rectTransform.localScale = new Vector3(dogFacing, 1f, 1f);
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
            if (restRemaining > 0f)
                return;
            RanchEnergy energy = Session.Energy;
            DogBreed activeDog = Session.ActiveDog;
            switch (Nearby())
            {
                case Place.Door:
                    game.LeaveHouse();
                    break;
                case Place.Bed:
                    if (energy.CanRest(activeDog))
                        restRemaining = RestSeconds;
                    else
                        ShowMessage("你和牧犬的体力都是满的。");
                    break;
                case Place.Table:
                    ShowMessage(energy.Eat() ? $"吃了一份餐食，恢复最多 {RanchEnergy.MealGain} 点体力。" :
                        energy.Player == RanchEnergy.Full ? "你的体力已满。" : "餐食用完了，可以去集市购买。");
                    break;
                case Place.Bowl:
                    ShowMessage(energy.FeedDog(activeDog) ? $"牧犬吃了一份狗粮，恢复最多 {RanchEnergy.MealGain} 点体力。" :
                        energy.Dog(activeDog) == RanchEnergy.Full ? "牧犬的体力已满。" : "狗粮用完了，可以去集市购买。");
                    break;
            }
            Refresh();
        }

        internal void ShowMessage(string value) => message.text = value;

        void Refresh()
        {
            RanchEnergy energy = Session.Energy;
            playerEnergy.Refresh("人物体力", energy.Player);
            dogEnergy.Refresh("牧犬体力", energy.Dog(Session.ActiveDog));
            stocks.text = $"餐食 {energy.Meals} 份    狗粮 {energy.DogFood} 份";
            bool resting = restRemaining > 0f;
            Place place = Nearby();
            actionLabel.text = resting ? $"休息中 {Mathf.CeilToInt(restRemaining)} 秒" : place switch
            {
                Place.Door => "E 出门",
                Place.Bed => "E 一起休息",
                Place.Table => "E 吃一份餐食",
                Place.Bowl => "E 喂一份狗粮",
                _ => "走近家具后互动"
            };
            actionButton.interactable = !resting && place != Place.None;
            exitButton.interactable = saveButton.interactable = !resting;
        }
    }
}
