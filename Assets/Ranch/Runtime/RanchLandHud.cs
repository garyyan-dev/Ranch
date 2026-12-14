using UnityEngine;
using UnityEngine.UI;

namespace BorderCollieRanch
{
    internal sealed class RanchLandHud
    {
        static readonly (LandTool Tool, string Label)[] Options =
        {
            (LandTool.Till, "开垦"), (LandTool.Tree, "种树"), (LandTool.Wheat, "种小麦"),
            (LandTool.Corn, "种玉米"), (LandTool.Harvest, "采收"), (LandTool.RestoreGrass, "恢复草地"), (LandTool.Fertilize, "施肥"), (LandTool.Melon, "种西瓜")
        };

        readonly RectTransform panel;
        readonly Button toggle;
        readonly Text toggleLabel, stocks, minePosition;
        readonly Button[] tools = new Button[Options.Length];

        public RanchLandHud(RanchGame game, RectTransform parent, Font font)
        {
            toggle = RanchUi.Button(parent, font, "M 开垦和种树", new Vector2(12, -304), new Vector2(202, 35), game.ToggleLandMode);
            toggleLabel = toggle.GetComponentInChildren<Text>();
            panel = RanchUi.Paint(parent, "草原地块工具", RanchUi.Left, new Vector2(12, -348), new Vector2(202, 220), RanchUi.Surface, true);
            for (int i = 0; i < Options.Length; i++)
            {
                var option = Options[i];
                tools[i] = RanchUi.Button(panel, font, option.Label, new Vector2(9 + i % 2 * 94, -8 - i / 2 * 33), new Vector2(89, 29),
                    () => game.SelectLandTool(option.Tool));
                tools[i].GetComponentInChildren<Text>().fontSize = 15;
            }
            Button hint = RanchUi.Button(panel, font, "金矿提示", new Vector2(9, -140), new Vector2(183, 29), game.ToggleMineHint);
            hint.GetComponentInChildren<Text>().fontSize = 15;
            stocks = RanchUi.Text(panel, font, "", new Vector2(10, -174), new Vector2(184, 20), 13, RanchUi.Cream);
            RanchUi.Text(panel, font, "Shift + 左键批量操作", new Vector2(10, -194), new Vector2(184, 20), 13, RanchUi.Soft);
            RectTransform pin = RanchUi.Paint(parent, "金矿坐标", RanchUi.Left, new Vector2(12, -574), new Vector2(202, 31), RanchUi.Ink);
            minePosition = RanchUi.Text(pin, font, "", new Vector2(9, -2), new Vector2(184, 27), 14, RanchUi.Gold, true);
            panel.gameObject.SetActive(false);
        }

        public void Refresh(RanchGame game, RanchSession run)
        {
            toggle.interactable = game.Work == RanchWork.None && !run.SeasonCompleted;
            panel.gameObject.SetActive(game.LandMode);
            toggleLabel.text = game.LandMode ? "M 退出开垦" : "M 开垦和种树";
            minePosition.transform.parent.gameObject.SetActive(game.ShowMineHint);
            if (game.ShowMineHint)
                minePosition.text = $"金矿 X {run.Mine.Cell.x}  Y {run.Mine.Cell.y}";
            if (!game.LandMode)
                return;
            for (int i = 0; i < tools.Length; i++)
            {
                bool selected = game.SelectedLandTool == Options[i].Tool;
                tools[i].image.color = selected ? RanchUi.Gold : RanchUi.Ink;
                tools[i].GetComponentInChildren<Text>().color = selected ? RanchUi.Ink : RanchUi.Cream;
            }
            stocks.text = $"麦{run.Seeds} 玉米{run.CornSeeds} 瓜{run.MelonSeeds} 树{run.Land.Saplings} 肥{run.Land.Fertilizer}";
        }
    }
}
