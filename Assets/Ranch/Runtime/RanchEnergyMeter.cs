using UnityEngine;
using UnityEngine.UI;

namespace BorderCollieRanch
{
    internal sealed class RanchEnergyMeter
    {
        readonly Text text;
        readonly RectTransform fill;
        const float Width = 174f;

        public RanchEnergyMeter(RectTransform parent, Font font, Vector2 position, Color32 color)
        {
            text = RanchUi.Text(parent, font, "", position, new Vector2(Width, 20), 13, RanchUi.Cream, true);
            RectTransform bar = RanchUi.Paint(parent, "体力底条", RanchUi.Left, position + new Vector2(0, -22),
                new Vector2(Width, 5), RanchUi.Ink);
            fill = RanchUi.Paint(bar, "剩余体力", RanchUi.Left, Vector2.zero, new Vector2(Width, 5), color);
        }

        public void Refresh(string label, int energy)
        {
            string value = $"{label}  {energy}/{RanchEnergy.Full}";
            if (text.text == value)
                return;
            text.text = value;
            fill.sizeDelta = new Vector2(Width * energy / RanchEnergy.Full, 5);
        }
    }
}
