using System.Collections.Generic;
using AnimalScanner.Actions;
using AnimalScanner.AI;
using AnimalScanner.Collection;
using AnimalScanner.Media;
using AnimalScanner.UI;
using AnimalScanner.UI.Pages;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AnimalScanner.Core
{
    /// <summary>
    /// App 進入點：建立服務(AI、圖鑑、Validator、Executor)與整個手機 UI。
    /// Main 場景裡只有一個掛著這個元件的 GameObject；就算場景是空的，
    /// RuntimeInitializeOnLoadMethod 也會自動建立，所以按 Play 一定能跑。
    /// </summary>
    public class App : MonoBehaviour
    {
        public static App Instance { get; private set; }

        // ---- 服務 ----
        public AppConfig Config { get; private set; }
        public IAnimalAI AI { get; private set; }
        public CollectionStore Store { get; private set; }
        public ActionValidator Validator { get; private set; }
        public ActionExecutor Executor { get; private set; }
        public CameraCapture Cam { get; private set; }
        public bool IsMock => AI is MockAnimalAI;

        // ---- UI ----
        public Canvas Canvas { get; private set; }
        RectTransform _safe, _pageHost, _overlayHost;
        Text _headerTitle;
        readonly List<Page> _tabs = new List<Page>();
        readonly List<(Image bg, Text label, Image icon, Image bar)> _navItems = new List<(Image, Text, Image, Image)>();
        int _currentTab = -1;
        LoadingOverlay _loading;
        Toast _toast;
        AnimalDetailPage _detail;

        public IdentifyPage IdentifyPage { get; private set; }
        public CollectionPage CollectionPage { get; private set; }
        public GuessPage GuessPage { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            if (Compat.FindAny<App>() != null) return;
            new GameObject("App").AddComponent<App>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;

            Config = AppConfig.Load();
            AI = Config.ShouldUseMock ? new MockAnimalAI() : (IAnimalAI)new GeminiClient(Config);
            Store = new CollectionStore();
            Validator = new ActionValidator();
            Executor = new ActionExecutor(Store);
            Cam = gameObject.AddComponent<CameraCapture>();
            Debug.Log($"[App] AI = {AI.DisplayName}，圖鑑位置 = {Store.FolderPath}");

            EnsureCameraAndEventSystem();
            BuildUI();
            SwitchTab(0);

            if (IsMock) ShowToast(Config.LoadedFromFile && Config.useMock ? "Mock 模式(設定檔 useMock=true)" : "未設定 API key，使用 Mock 模式", 3f);
        }

        void EnsureCameraAndEventSystem()
        {
            if (UnityEngine.Camera.main == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                var cam = camGo.AddComponent<UnityEngine.Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = UITheme.Background;
            }
            if (Compat.FindAny<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                DontDestroyOnLoad(es);
            }
        }

        // ---------------- UI 建構 ----------------
        void BuildUI()
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.layer = 5;
            canvasGo.transform.SetParent(transform, false);
            Canvas = canvasGo.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 0;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = UITheme.ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // 全螢幕背景(含瀏海區)
            var outerBg = UIFactory.Panel("Background", canvasGo.transform, UITheme.Background);
            outerBg.rectTransform.Stretch();

            // Safe area
            var safeArea = UIFactory.Rect("SafeArea", canvasGo.transform).Stretch();
            safeArea.gameObject.AddComponent<SafeArea>();

            // 手機欄位：直式撐滿，橫式(例如編輯器 16:9)置中 9:16，版面不會被拉寬
            _safe = UIFactory.Rect("AppColumn", safeArea);
            UIFactory.Panel("ColumnBackground", _safe, UITheme.Background).rectTransform.Stretch();
            var column = _safe.gameObject.AddComponent<AspectColumn>();
            column.scaler = scaler;
            column.outerBackground = outerBg;

            // Header
            var header = UIFactory.Panel("Header", _safe, UITheme.Background);
            header.rectTransform.AnchorTop(UITheme.HeaderHeight);
            _headerTitle = UIFactory.Label(header.transform, "Animal Scanner", UITheme.FontTitle, UITheme.PrimaryDark, TextAnchor.MiddleLeft, FontStyle.Bold);
            _headerTitle.rectTransform.Stretch(UITheme.PagePadding, 0, 300, 0);
            // AI 模式徽章(右上角膠囊)
            var badgeHost = UIFactory.Rect("AIBadgeHost", header.transform);
            badgeHost.anchorMin = badgeHost.anchorMax = new Vector2(1, 0.5f);
            badgeHost.pivot = new Vector2(1, 0.5f);
            badgeHost.anchoredPosition = new Vector2(-UITheme.PagePadding, 0);
            badgeHost.sizeDelta = new Vector2(0, UITheme.PillHeight);
            UIFactory.HLayout(badgeHost.gameObject, 0, 0, 0, 0, 0, TextAnchor.MiddleRight, false);
            badgeHost.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            UIFactory.Pill(badgeHost, IsMock ? "● Mock 模式" : "● Gemini",
                IsMock ? UITheme.BadgeMockBg : UITheme.BadgeLiveBg, IsMock ? UITheme.BadgeMockFg : UITheme.PrimaryDark, name: "AIBadge");

            // Page host
            _pageHost = UIFactory.Rect("Pages", _safe).Stretch(0, UITheme.HeaderHeight, 0, UITheme.NavHeight);

            // Bottom nav
            BuildNav();

            // Tabs
            IdentifyPage = AddTab<IdentifyPage>("IdentifyPage");
            CollectionPage = AddTab<CollectionPage>("CollectionPage");
            GuessPage = AddTab<GuessPage>("GuessPage");

            // Overlays
            _overlayHost = UIFactory.Rect("Overlays", _safe).Stretch();
            _detail = UIFactory.Rect("AnimalDetailPage", _overlayHost).Stretch().gameObject.AddComponent<AnimalDetailPage>();
            _detail.Init(this);
            _detail.gameObject.SetActive(false);
            _loading = LoadingOverlay.Create(_overlayHost);
            _toast = Toast.Create(_overlayHost);
        }

        T AddTab<T>(string name) where T : Page
        {
            var rt = UIFactory.Rect(name, _pageHost).Stretch();
            var page = rt.gameObject.AddComponent<T>();
            page.Init(this);
            rt.gameObject.SetActive(false);
            _tabs.Add(page);
            return page;
        }

        void BuildNav()
        {
            var nav = UIFactory.Panel("BottomNav", _safe, UITheme.NavBg);
            nav.rectTransform.AnchorBottom(UITheme.NavHeight);
            UIFactory.Panel("TopLine", nav.transform, UITheme.Divider).rectTransform.AnchorTop(3);
            var row = UIFactory.Rect("Row", nav.transform).Stretch(0, 3, 0, 0);
            UIFactory.HLayout(row.gameObject, 0);

            string[] labels = { "辨識", "圖鑑", "猜動物" };
            string[] icons = { "nav_identify", "nav_collection", "nav_guess" };
            for (int i = 0; i < labels.Length; i++)
            {
                int idx = i;
                var bg = UIFactory.Panel("Tab_" + labels[i], row, new Color(1, 1, 1, 0));
                var btn = bg.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => SwitchTab(idx));

                // 目前分頁的膠囊底色(有圖示時包住圖示，沒圖示時包住文字)
                var sprite = UITheme.Icon(icons[i]);
                var bar = UIFactory.Panel("ActivePill", bg.transform, UITheme.NavActiveBg, true);
                bar.raycastTarget = false;
                var brt = bar.rectTransform;
                brt.anchorMin = brt.anchorMax = new Vector2(0.5f, sprite != null ? 1f : 0.5f);
                brt.pivot = new Vector2(0.5f, sprite != null ? 1f : 0.5f);
                brt.sizeDelta = sprite != null ? new Vector2(140, 72) : new Vector2(200, 88);
                brt.anchoredPosition = sprite != null ? new Vector2(0, -20) : Vector2.zero;
                bar.pixelsPerUnitMultiplier = 24f / (brt.sizeDelta.y * 0.5f);

                // 可替換圖示：Resources/UI/Icons/nav_*.png(Sprite)。沒有圖時只顯示文字。
                Image icon = null;
                if (sprite != null)
                {
                    icon = UIFactory.Panel("Icon", bg.transform, UITheme.NavInactive);
                    icon.sprite = sprite;
                    icon.preserveAspect = true;
                    icon.raycastTarget = false;
                    var irt = icon.rectTransform;
                    irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 1);
                    irt.pivot = new Vector2(0.5f, 1);
                    irt.sizeDelta = new Vector2(56, 56);
                    irt.anchoredPosition = new Vector2(0, -28);
                }
                var label = UIFactory.Label(bg.transform, labels[i], sprite != null ? UITheme.FontCaption : UITheme.FontNav,
                    UITheme.NavInactive, sprite != null ? TextAnchor.LowerCenter : TextAnchor.MiddleCenter, FontStyle.Bold);
                label.rectTransform.Stretch(0, 0, 0, sprite != null ? 22 : 0);
                _navItems.Add((bg, label, icon, bar));
            }
        }

        public void SwitchTab(int index)
        {
            if (index == _currentTab) return;
            CloseDetail();
            if (_currentTab >= 0)
            {
                _tabs[_currentTab].OnHide();
                _tabs[_currentTab].gameObject.SetActive(false);
            }
            _currentTab = index;
            _tabs[index].gameObject.SetActive(true);
            _tabs[index].OnShow();
            _headerTitle.text = _tabs[index].Title;
            for (int i = 0; i < _navItems.Count; i++)
            {
                bool on = i == index;
                var item = _navItems[i];
                item.label.color = on ? UITheme.PrimaryDark : UITheme.NavInactive;
                if (item.icon != null) item.icon.color = on ? UITheme.PrimaryDark : UITheme.NavInactive;
                item.bar.enabled = on;
            }
        }

        // ---------------- 共用功能 ----------------
        public void ShowLoading(string text = "AI 思考中") => _loading.Show(text);
        public void HideLoading() => _loading.Hide();
        public void ShowToast(string msg, float seconds = 2.5f) => _toast.Show(msg, seconds);

        public void OpenDetail(string animalId)
        {
            _detail.gameObject.SetActive(true);
            _detail.transform.SetAsFirstSibling(); // 在 loading / toast 之下
            _detail.Show(animalId);
        }

        public void CloseDetail()
        {
            if (_detail != null && _detail.gameObject.activeSelf) _detail.gameObject.SetActive(false);
        }

        /// <summary>從圖鑑「繼續追問」：切到辨識頁並載入該動物作為追問上下文。</summary>
        public void AskAbout(string animalId)
        {
            var e = Store.Get(animalId);
            if (e == null) return;
            SwitchTab(0);
            CloseDetail();
            IdentifyPage.LoadFromCollection(e);
        }

        void Update()
        {
            // Android 返回鍵：先關詳情頁，再回辨識頁
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_detail.gameObject.activeSelf) CloseDetail();
                else if (_currentTab != 0) SwitchTab(0);
            }
        }
    }
}
