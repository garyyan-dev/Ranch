using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BorderCollieRanch
{
    public sealed class RanchMine : RanchInterior
    {
        static readonly Vector2 Exit = new(128f, 17f);
        static readonly Vector2[] VeinPositions = { new(56f, 98f), new(128f, 119f), new(200f, 98f) };
        static readonly Color32 Dark = new(31, 33, 31, 255);
        readonly Transform[] deposits = new Transform[RanchMineProgress.VeinCount];
        RanchGame game;
        RanchEnergyMeter meter;
        RanchActor player;
        Text balance, feedback, actionLabel;
        readonly Text[] veinLabels = new Text[RanchMineProgress.VeinCount];
        Button actionButton;
        Vector2 position = new(128f, 30f);
        float facing = 1f;
        RanchSession Session => game.Sim.Session;

        internal override void Initialize(RanchGame ranch, Font font)
        {
            game = ranch;
            RectTransform canvas = CreateInteriorCanvas(Dark);
            RectTransform frame = RanchUi.Rect(canvas, "金矿画面", RanchUi.Center, Vector2.zero, new Vector2(1120, 650));
            RanchUi.Text(frame, font, "草原金矿", new Vector2(0, 0), new Vector2(420, 53), 36, RanchUi.Cream, true);
            RanchUi.Text(frame, font, "WASD 移动 · E 采矿或出洞 · Esc 返回草原", new Vector2(2, -54), new Vector2(670, 32), 17, RanchUi.Soft);
            RectTransform room = RanchUi.Rect(frame, "矿洞", RanchUi.Left, new Vector2(0, -96), new Vector2(768, 528));
            CreateRoom(room, Dark);
            RanchRooms.LightCave(Stage);
            Stage.Place(Stage.Shape("矿坑", RanchRooms.Cave));
            for (int i = 0; i < VeinPositions.Length; i++)
            {
                var at = RanchStage.At(VeinPositions[i] / RanchMap.Ppu);
                Stage.Place(Stage.Shape("矿石", RanchRooms.Rock), at: at);
                deposits[i] = Stage.Place(Stage.Shape("黄金", RanchRooms.Ore), at: at);
                var label = RanchUi.Paint(room, "矿脉进度", RanchUi.Left,
                    new Vector2(VeinPositions[i].x * 3 - 99, VeinPositions[i].y * 3 - 557), new Vector2(198, 28), RanchUi.Ink);
                veinLabels[i] = RanchUi.Text(label, font, "", Vector2.zero, label.sizeDelta, 15, RanchUi.Gold, true, TextAnchor.MiddleCenter);
            }
            player = RanchActor.Farmer(Stage);
            player.Move(position / RanchMap.Ppu, Vector2.zero, facing, Time.time);

            RectTransform panel = RanchUi.Paint(frame, "采矿面板", RanchUi.Left, new Vector2(793, -96), new Vector2(317, 528), RanchUi.Surface);
            RanchUi.Text(panel, font, "矿洞补给", new Vector2(22, -14), new Vector2(270, 43), 24, RanchUi.Cream, true);
            meter = new RanchEnergyMeter(panel, font, new Vector2(23, -63), RanchUi.Gold);
            balance = RanchUi.Text(panel, font, "", new Vector2(23, -107), new Vector2(268, 38), 17, RanchUi.Cream);
            RanchUi.Text(panel, font, $"每次消耗 {RanchMineProgress.MineCost} 点体力，获得 1 块黄金。",
                new Vector2(23, -156), new Vector2(273, 42), 16, RanchUi.Soft).horizontalOverflow = HorizontalWrapMode.Wrap;
            feedback = RanchUi.Text(panel, font, $"黄金每块 {RanchMineProgress.GoldPrice} 金币。每条矿脉需要 {RanchMineProgress.FormationDays} 天生成黄金。", new Vector2(23, -216), new Vector2(273, 54), 17, RanchUi.Cream);
            feedback.horizontalOverflow = HorizontalWrapMode.Wrap;
            actionButton = RanchUi.Button(panel, font, "互动", new Vector2(22, -288), new Vector2(273, 48), Interact, true);
            actionLabel = actionButton.GetComponentInChildren<Text>();
            RanchUi.Button(panel, font, "离开金矿", new Vector2(22, -408), new Vector2(273, 42), game.LeaveInterior);
            RanchUi.Button(panel, font, "保存并返回主菜单", new Vector2(22, -465), new Vector2(273, 42), game.SaveAndExit);
            Refresh();
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (game == null || keyboard == null)
                return;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                game.LeaveInterior();
                return;
            }
            Vector2 move = new(
                (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0),
                (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0));
            Vector2 next = position + move.normalized * (66f * Time.deltaTime);
            position = new Vector2(Mathf.Clamp(next.x, 30f, 226f), Mathf.Clamp(next.y, 14f, 127f));
            if (move.x != 0f)
                facing = Mathf.Sign(move.x);
            player.Move(position / RanchMap.Ppu, move, facing, Time.time, .045f);
            if (keyboard.eKey.wasPressedThisFrame)
                Interact();
            Refresh();
        }

        int NearbyVein()
        {
            for (int i = 0; i < VeinPositions.Length; i++)
                if ((position - VeinPositions[i]).sqrMagnitude <= 22f * 22f)
                    return i;
            return -1;
        }

        bool NearExit => (position - Exit).sqrMagnitude <= 18f * 18f;

        void Interact()
        {
            if (NearExit)
            {
                game.LeaveInterior();
                return;
            }
            int vein = NearbyVein();
            if (vein < 0)
                return;
            ShowMessage(Session.TryMineVein(vein) ? $"黄金 +1，集市每块可卖 {RanchMineProgress.GoldPrice} 金币。" :
                Session.Mine.CanMine(vein, Session.Day) ? "体力不足，回屋休息或吃饭。" : Session.Mine.Progress(vein, Session.Day));
            Refresh();
        }

        internal override void ShowMessage(string message) => feedback.text = message;

        void Refresh()
        {
            RanchSession run = Session;
            meter.Refresh("人物体力", run.Energy.Player);
            int available = 0;
            for (int i = 0; i < deposits.Length; i++)
            {
                bool fresh = run.Mine.CanMine(i, run.Day);
                deposits[i].gameObject.SetActive(fresh);
                veinLabels[i].text = fresh ? "可开采" : run.Mine.Progress(i, run.Day);
                if (fresh)
                    available++;
            }
            balance.text = $"黄金 {run.Gold} 块  ·  可开采 {available} 处";
            int vein = NearbyVein();
            actionLabel.text = NearExit ? "E 出洞" : vein < 0 ? "走近矿脉" : run.Mine.CanMine(vein, run.Day) ? "E 采矿" : run.Mine.Progress(vein, run.Day);
            actionButton.interactable = NearExit || vein >= 0 && run.Mine.CanMine(vein, run.Day);
        }
    }
}
