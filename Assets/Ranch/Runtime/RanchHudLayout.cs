using UnityEngine;
using UnityEngine.UI;

namespace BorderCollieRanch
{
    // Scene-independent references for the authored uGUI layout.
    public sealed class RanchHudLayout : MonoBehaviour
    {
        public GameObject Gameplay;
        public Sprite PanelFrame;

        [Header("牧场状态")]
        public Text Day;
        public Text Coins;
        public Text Capacity;
        public Button Pause;

        [Header("当前任务")]
        public Text Objective;
        public Text Progress;
        public Text DogStatus;
        public Button Action;
        public Text ActionText;
        public Button Pasture;
        public Text PastureText;

        [Header("小地图和天气")]
        public RectTransform MapTerrain;
        public RawImage MapImage;
        public Image MapField;
        public RectTransform PlayerDot;
        public RectTransform DogDot;
        public Image SheepDot;
        public Text MapCrop;
        public Image WeatherIcon;
        public Sprite ClearIcon;
        public Sprite RainIcon;
        public Sprite WindIcon;
        public Sprite NightIcon;
        public Text WeatherStatus;

        [Header("库存和快捷操作")]
        public Text Wool;
        public Text Wheat;
        public Text Corn;
        public Text WheatSeeds;
        public Text CornSeeds;
        public Button Inventory;
        public Text InventoryCount;
        public Button Store;
        public Text StoreCount;
        public Button Herd;
        public Button Recall;
        public Text HerdText;
        public Button Ranking;
        public RectTransform Interaction;
        public Text InteractionText;
    }
}
