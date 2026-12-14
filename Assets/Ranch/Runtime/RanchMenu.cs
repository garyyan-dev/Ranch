using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BorderCollieRanch
{
    internal static class RanchSceneFlow
    {
        static bool ranchRequested;
        static RanchSave requestedSave;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            ranchRequested = false;
            requestedSave = null;
        }

        public static bool TakeRanchRequest(out RanchSave save)
        {
            save = requestedSave;
            requestedSave = null;
            bool requested = ranchRequested;
            ranchRequested = false;
            return requested;
        }

        public static void OpenRanch(RanchSave save)
        {
            requestedSave = save;
            ranchRequested = true;
            SceneManager.LoadSceneAsync("Ranch", LoadSceneMode.Single);
        }

        public static void OpenMenu() => SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
    }

    public sealed class RanchMenu : MonoBehaviour
    {
        [SerializeField] Font chineseFont;
        [SerializeField] Texture2D hero;
        [SerializeField] RanchConfig config;
        RectTransform root;
        RectTransform main;
        RectTransform subpage;
        Text loading;
        RanchSave saved;
        bool leaving;

        void Awake()
        {
            saved = RanchSave.Read(out bool readFailed);
            Camera clear = new GameObject("Menu Camera", typeof(Camera)).GetComponent<Camera>();
            clear.transform.SetParent(transform, false);
            clear.clearFlags = CameraClearFlags.SolidColor;
            clear.backgroundColor = RanchUi.Ink;
            clear.cullingMask = 0;
            clear.allowHDR = false;
            clear.allowMSAA = false;
            root = RanchUi.CreateCanvas(transform);
            GameObject events = new("菜单输入", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            RanchUi.Stretch(RanchUi.Paint(root, "底色", RanchUi.Left, Vector2.zero, Vector2.zero, RanchUi.Ink));
            if (hero != null)
            {
                RectTransform backdrop = RanchUi.Rect(root, "山谷插画", RanchUi.Center, Vector2.zero, Vector2.zero);
                RawImage background = backdrop.gameObject.AddComponent<RawImage>();
                background.texture = hero;
                background.raycastTarget = false;
                AspectRatioFitter cover = backdrop.gameObject.AddComponent<AspectRatioFitter>();
                cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                cover.aspectRatio = (float)hero.width / hero.height;
            }

            main = RanchUi.Paint(root, "主菜单", new Vector2(0, .5f), new Vector2(58, 0), new Vector2(418, 630),
                new Color32(22, 43, 32, 242));
            main.pivot = new Vector2(0, .5f);
            RanchUi.Paint(main, "金色饰线", RanchUi.Left, new Vector2(28, -31), new Vector2(53, 3), RanchUi.Gold);
            Text title = RanchUi.Text(main, chineseFont, "我的牧场", new Vector2(28, -43), new Vector2(362, 96), 62, RanchUi.Cream, true);
            title.verticalOverflow = VerticalWrapMode.Overflow;
            RanchUi.Text(main, chineseFont, "带着牧犬，经营十天牧场。", new Vector2(31, -140), new Vector2(350, 37), 21, RanchUi.Soft);

            string detail = saved == null ? (readFailed ? "存档读取失败" : "从第 1 天开始") :
                saved.Session.Phase == DayPhase.Completed || saved.Session.Day > RanchSession.FinalDay ? "上次牧场已结算" :
                $"上次进度    第 {saved.Session.Day} 天    羊群 {saved.Session.Flock.Length} 只";
            RanchUi.Text(main, chineseFont, detail, new Vector2(32, -218), new Vector2(350, 32), 17, RanchUi.Soft);
            string primary = saved == null ? "开始新牧场" : "继续上次牧场";
            RanchUi.Button(main, chineseFont, primary, new Vector2(28, -263), new Vector2(362, 61), () => Enter(saved), true);
            if (saved != null)
                RanchUi.Button(main, chineseFont, "开始新牧场", new Vector2(28, -337), new Vector2(362, 52), () => Enter(null));
            RanchUi.Button(main, chineseFont, "背包", new Vector2(28, -414), new Vector2(172, 49), OpenInventory);
            RanchUi.Button(main, chineseFont, "玩法说明", new Vector2(218, -414), new Vector2(172, 49), OpenGuide);
            RanchUi.Button(main, chineseFont, "成绩排行", new Vector2(28, -477), new Vector2(362, 44), OpenRanking);
            if (!Application.isEditor)
                RanchUi.Button(main, chineseFont, "退出游戏", new Vector2(28, -563), new Vector2(132, 39), Application.Quit);
            loading = RanchUi.Text(main, chineseFont, "", new Vector2(177, -554), new Vector2(211, 48), 18, RanchUi.Gold);
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (leaving || keyboard == null)
                return;
            if (keyboard.escapeKey.wasPressedThisFrame && subpage != null)
                ClosePanel();
            else if (keyboard.enterKey.wasPressedThisFrame && subpage == null)
                Enter(saved);
        }

        void Enter(RanchSave save)
        {
            if (leaving)
                return;
            leaving = true;
            CanvasGroup group = main.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            loading.text = "正在进入牧场…";
            RanchSceneFlow.OpenRanch(save);
        }

        void OpenInventory()
        {
            subpage = NewPanel();
            RanchInventoryPanel.Build(subpage, chineseFont, saved?.Session, config, ClosePanel);
        }

        void OpenRanking()
        {
            subpage = NewPanel();
            RanchRankingPanel.Build(subpage, chineseFont, new RanchScoreBook(), saved?.Session.SeasonId, ClosePanel);
        }

        void OpenGuide()
        {
            subpage = NewPanel();
            RanchUi.Text(subpage, chineseFont, "玩法说明", new Vector2(35, -24), new Vector2(380, 60), 32, RanchUi.Cream, true);
            RanchUi.Button(subpage, chineseFont, "返回", new Vector2(748, -32), new Vector2(132, 43), ClosePanel);
            (string key, string detail)[] rules =
            {
                ("WASD / E", "移动和互动。清晨开门，傍晚羊群回齐后关门。"),
                ("H / 左键 / R", "赶羊、派出牧犬、召回牧犬。左键点田边可派狗守田。羊吃饱后按 H 收牧。"),
                ("放牧与集市", $"集市黄金每块卖 {RanchMineProgress.GoldPrice} 金币。C 骑车进城，E 摆摊，凌晨 1 至 4 点进货。"),
                ("羊毛订单", $"第 {RanchSession.MarketOrderDay} 天收牧后可交 {RanchSession.MarketOrderWool} 份羊毛，得 {RanchSession.MarketOrderReward} 金币。订单可选，未交付不扣分。"),
                ("耕作与羊毛", $"播种后第 {config.cropDays + 1} 天收割。成年羊完成 {config.woolDays} 天放牧后可剪毛。"),
                ("山坡钥匙", "三日结算向林姨领钥匙。过桥往东北走，到山坡门按 E 开锁。"),
                ("B / Esc", "查看羊群和库存，或者暂停并保存回主菜单。"),
                ("第 10 天结算", "每枚金币计 1 分，库存和牧场资产按市价计分。")
            };
            for (int i = 0; i < rules.Length; i++)
            {
                float y = -97 - i * 57;
                RanchUi.Paint(subpage, "规则分隔", RanchUi.Left, new Vector2(36, y), new Vector2(844, 1), RanchUi.Line);
                RanchUi.Text(subpage, chineseFont, rules[i].key, new Vector2(40, y - 10), new Vector2(188, 46), 19, RanchUi.Gold, true);
                RanchUi.Text(subpage, chineseFont, rules[i].detail, new Vector2(220, y - 10), new Vector2(656, 46), 18, RanchUi.Cream);
            }
        }

        RectTransform NewPanel()
        {
            main.gameObject.SetActive(false);
            RectTransform overlay = RanchUi.Paint(root, "菜单遮罩", RanchUi.Left, Vector2.zero, Vector2.zero, new Color32(15, 29, 23, 180), true);
            RanchUi.Stretch(overlay);
            return RanchUi.Paint(overlay, "菜单面板", RanchUi.Center, Vector2.zero, new Vector2(916, 572), RanchUi.Ink, true);
        }

        void ClosePanel()
        {
            if (subpage == null)
                return;
            Destroy(subpage.parent.gameObject);
            subpage = null;
            main.gameObject.SetActive(true);
        }
    }
}
