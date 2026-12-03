using UnityEngine;
using UnityEngine.UI;

namespace BorderCollieRanch
{
    internal sealed class RanchLandHud
    {
        static readonly (LandTool Tool, string Label)[] Options =
        {
            (LandTool.Till, "开垦"), (LandTool.Tree, "种树"), (LandTool.Wheat, "种小麦"),
            (LandTool.Corn, "种玉米"), (LandTool.Harvest, "收割"), (LandTool.RestoreGrass, "恢复草地")
        };

        readonly RectTransform panel;
        readonly Button toggle;
        readonly Text toggleLabel, stocks;
        readonly Button[] tools = new Button[Options.Length];

        public RanchLandHud(RanchGame game, RectTransform parent, Font font)
        {
            toggle = RanchUi.Button(parent, font, "M 开垦和种树", new Vector2(12, -304), new Vector2(202, 35), game.ToggleLandMode);
            toggleLabel = toggle.GetComponentInChildren<Text>();
            panel = RanchUi.Paint(parent, "草原地块工具", RanchUi.Left, new Vector2(12, -348), new Vector2(202, 161), RanchUi.Surface, true);
            for (int i = 0; i < Options.Length; i++)
            {
                var option = Options[i];
                tools[i] = RanchUi.Button(panel, font, option.Label, new Vector2(9 + i % 2 * 94, -8 - i / 2 * 33), new Vector2(89, 29),
                    () => game.SelectLandTool(option.Tool));
                tools[i].GetComponentInChildren<Text>().fontSize = 15;
            }
            stocks = RanchUi.Text(panel, font, "", new Vector2(10, -109), new Vector2(184, 20), 13, RanchUi.Cream);
            RanchUi.Text(panel, font, "走近目标格，左键操作", new Vector2(10, -132), new Vector2(184, 20), 13, RanchUi.Soft);
            panel.gameObject.SetActive(false);
        }

        public void Refresh(RanchGame game, RanchSession run)
        {
            toggle.interactable = game.Work == RanchWork.None && !run.SeasonCompleted;
            panel.gameObject.SetActive(game.LandMode);
            toggleLabel.text = game.LandMode ? "M 退出开垦" : "M 开垦和种树";
            if (!game.LandMode)
                return;
            for (int i = 0; i < tools.Length; i++)
            {
                bool selected = game.SelectedLandTool == Options[i].Tool;
                tools[i].image.color = selected ? RanchUi.Gold : RanchUi.Ink;
                tools[i].GetComponentInChildren<Text>().color = selected ? RanchUi.Ink : RanchUi.Cream;
            }
            stocks.text = $"麦种 {run.Seeds}  玉米种 {run.CornSeeds}  树苗 {run.Land.Saplings}";
        }
    }
}
