using UnityEngine;

namespace AnimalScanner.UI
{
    /// <summary>
    /// 視覺設定集中在這裡，美術同學可以直接改顏色/字級，或把圖片放進
    /// Assets/Resources/UI/ 下同名檔案來替換(見 Resources/UI/README.md)。
    /// </summary>
    public static class UITheme
    {
        // ---- 參考解析度(手機直式) ----
        public static readonly Vector2 ReferenceResolution = new Vector2(1080, 1920);

        // ---- 顏色 ----
        public static readonly Color Background = Hex("#F4F1EA");
        public static readonly Color Surface = Color.white;
        public static readonly Color Primary = Hex("#2E7D5B");       // 森林綠
        public static readonly Color PrimaryDark = Hex("#1F5A41");
        public static readonly Color Accent = Hex("#F2A541");        // 暖橘
        public static readonly Color TextMain = Hex("#22302A");
        public static readonly Color TextSub = Hex("#6B7A73");
        public static readonly Color TextOnPrimary = Color.white;
        public static readonly Color Divider = Hex("#E2DDD2");
        public static readonly Color Danger = Hex("#C94C4C");
        public static readonly Color ChipBg = Hex("#E6F2EC");
        public static readonly Color BubbleUser = Hex("#2E7D5B");
        public static readonly Color BubbleAI = Hex("#FFFFFF");
        public static readonly Color NavBg = Color.white;
        public static readonly Color NavInactive = Hex("#9AA8A1");
        public static readonly Color Overlay = new Color(0, 0, 0, 0.45f);
        public static readonly Color PhotoBg = Hex("#E4DED1");
        public static readonly Color PhotoIconBg = Hex("#F4F1EA");
        public static readonly Color Shadow = new Color(0.13f, 0.19f, 0.16f, 0.07f);   // 卡片陰影
        public static readonly Color Outline = Hex("#D9D3C6");                         // 次要按鈕外框
        public static readonly Color NavActiveBg = Hex("#E6F2EC");
        public static readonly Color BadgeMockBg = Hex("#FCEBD0");
        public static readonly Color BadgeMockFg = Hex("#A8640C");
        public static readonly Color BadgeLiveBg = Hex("#E6F2EC");
        public static readonly Color DangerSoft = Hex("#FBE9E9");
        public static readonly Color ProgressTrack = Hex("#E8E3D8");
        public static readonly Color OutsideBg = Hex("#DCD5C6");   // 橫式螢幕時 App 欄位兩側的底色

        // ---- 字級(以 1080 寬為準) ----
        public const int FontTitle = 54;
        public const int FontH1 = 64;
        public const int FontH2 = 44;
        public const int FontBody = 38;
        public const int FontSmall = 32;
        public const int FontCaption = 28;
        public const int FontNav = 32;

        // ---- 間距(8 的倍數) ----
        public const float Space1 = 8f;
        public const float Space2 = 16f;
        public const float Space3 = 24f;
        public const float Space4 = 32f;
        public const float Space5 = 48f;

        // ---- 尺寸 ----
        public const float HeaderHeight = 140f;
        public const float NavHeight = 160f;
        public const float PagePadding = 40f;
        public const float CornerRadius = 32f;
        public const float ButtonHeight = 128f;       // 主要按鈕
        public const float ButtonHeightSmall = 112f;  // 次要按鈕
        public const float ChipHeight = 88f;          // 建議問題 chip(觸控目標 ≥ 88px ≈ 48dp)
        public const float PillHeight = 64f;          // 標籤

        static Font _font;
        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
                // 美術可放自訂字型到 Resources/UI/Font (例如 Noto Sans TC)
                _font = Resources.Load<Font>("UI/Font");
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        static Sprite _rounded, _circle, _spinner;

        /// <summary>載入中轉圈用的圓弧(程式產生)。可用 Resources/UI/Spinner.png 取代。</summary>
        public static Sprite Spinner => _spinner != null ? _spinner : (_spinner = LoadOr("UI/Spinner", () => MakeArc(128, 14)));

        public static string HexOf(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        static Sprite MakeArc(int size, float thickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            float c = size * 0.5f, rOut = c - 1f, rIn = rOut - thickness;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - c, dy = y + 0.5f - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float ring = Mathf.Clamp01(Mathf.Min(rOut - d, d - rIn) + 0.5f);
                // 角度漸層：尾端淡出，形成「轉圈」的感覺
                float ang = Mathf.Repeat(Mathf.Atan2(dy, dx) / (Mathf.PI * 2f), 1f);
                float a = ring * Mathf.SmoothStep(0f, 1f, ang);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>程式產生的圓角 9-slice 底圖。可用 Resources/UI/Rounded.png 取代。</summary>
        public static Sprite Rounded => _rounded != null ? _rounded : (_rounded = LoadOr("UI/Rounded", () => MakeRounded(64, 24)));
        public static Sprite Circle => _circle != null ? _circle : (_circle = LoadOr("UI/Circle", () => MakeRounded(64, 32)));

        /// <summary>讀取可替換的圖示，例如 Icon("nav_identify") → Resources/UI/Icons/nav_identify.png。</summary>
        public static Sprite Icon(string name) => Resources.Load<Sprite>("UI/Icons/" + name);

        static Sprite LoadOr(string path, System.Func<Sprite> fallback)
        {
            var s = Resources.Load<Sprite>(path);
            return s != null ? s : fallback();
        }

        static Sprite MakeRounded(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                float dy = Mathf.Max(0, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(radius - d + 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            var border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
    }
}
