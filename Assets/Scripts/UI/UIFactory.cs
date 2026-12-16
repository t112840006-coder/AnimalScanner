using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AnimalScanner.UI
{
    /// <summary>
    /// 用程式建立 uGUI 元件的小工具。所有頁面都用它組出來，
    /// 好處是不用手動拉 Inspector 引用、合併版控不會衝突；之後要換視覺只改 UITheme 即可。
    /// </summary>
    public static class UIFactory
    {
        // ---------------- 基本 ----------------
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static RectTransform AnchorTop(this RectTransform rt, float height, float top = 0)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(0, -top - height);
            rt.offsetMax = new Vector2(0, -top);
            return rt;
        }

        public static RectTransform AnchorBottom(this RectTransform rt, float height, float bottom = 0)
        {
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.offsetMin = new Vector2(0, bottom);
            rt.offsetMax = new Vector2(0, bottom + height);
            return rt;
        }

        public static LayoutElement Size(this Component c, float preferredHeight = -1, float preferredWidth = -1, float flexibleWidth = -1)
        {
            if (!c.TryGetComponent<LayoutElement>(out var le)) le = c.gameObject.AddComponent<LayoutElement>();
            if (preferredHeight >= 0) { le.preferredHeight = preferredHeight; le.minHeight = preferredHeight; }
            if (preferredWidth >= 0) { le.preferredWidth = preferredWidth; le.minWidth = preferredWidth; }
            if (flexibleWidth >= 0) le.flexibleWidth = flexibleWidth;
            return le;
        }

        public static Image Panel(string name, Transform parent, Color color, bool rounded = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (rounded)
            {
                img.sprite = UITheme.Rounded;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 24f / UITheme.CornerRadius; // 底圖圓角 24px → 顯示約 CornerRadius
            }
            return img;
        }

        public static Text Label(Transform parent, string text, int size = UITheme.FontBody, Color? color = null,
            TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal, string name = "Text")
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = UITheme.Font;
            t.text = text;
            t.fontSize = size;
            t.color = color ?? UITheme.TextMain;
            t.alignment = align;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.1f;
            t.raycastTarget = false;
            t.supportRichText = true;
            return t;
        }

        public static Button Button(Transform parent, string label, UnityAction onClick, Color? bg = null, Color? fg = null,
            int fontSize = UITheme.FontBody, string name = null)
        {
            var img = Panel(name ?? "Button_" + label, parent, bg ?? UITheme.Primary, true);
            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.6f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(onClick);
            var t = Label(img.transform, label, fontSize, fg ?? UITheme.TextOnPrimary, TextAnchor.MiddleCenter, FontStyle.Bold, "Label");
            t.rectTransform.Stretch(16, 0, 16, 0);
            return btn;
        }

        /// <summary>次要按鈕：白底、細外框、綠字。</summary>
        public static Button SecondaryButton(Transform parent, string label, UnityAction onClick, Color? fg = null,
            int fontSize = UITheme.FontBody, string name = null)
        {
            var b = Button(parent, label, onClick, UITheme.Surface, fg ?? UITheme.PrimaryDark, fontSize, name);
            AddOutline(b.GetComponent<Image>());
            return b;
        }

        /// <summary>柔和的下方陰影(讓卡片浮起來)。</summary>
        public static void AddShadow(Graphic g, float distance = 6f)
        {
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = UITheme.Shadow;
            s.effectDistance = new Vector2(0, -distance);
            s.useGraphicAlpha = true;
        }

        /// <summary>細外框(用 Outline 效果，不需要額外圖檔)。</summary>
        public static void AddOutline(Graphic g, float width = 2f)
        {
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = UITheme.Outline;
            o.effectDistance = new Vector2(width, -width);
            o.useGraphicAlpha = true;
        }

        /// <summary>膠囊標籤，寬度依文字自動調整(父物件需為 LayoutGroup 且不強制撐寬)。</summary>
        public static Image Pill(Transform parent, string text, Color bg, Color fg, int fontSize = UITheme.FontCaption,
            float height = UITheme.PillHeight, string name = "Pill")
        {
            var img = Panel(name, parent, bg, true);
            img.pixelsPerUnitMultiplier = 24f / (height * 0.5f); // 完整半圓
            var h = HLayout(img.gameObject, 0, 24, 0, 24, 0, TextAnchor.MiddleCenter, false);
            h.childForceExpandHeight = true;
            img.Size(height);
            var t = Label(img.transform, text, fontSize, fg, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return img;
        }

        /// <summary>圓形圖示(用文字符號代替圖檔，美術可換成 Sprite)。</summary>
        public static Image IconCircle(Transform parent, string glyph, float size, Color bg, Color fg, int fontSize = UITheme.FontH1)
        {
            var img = Panel("IconCircle", parent, bg);
            img.sprite = UITheme.Circle;
            img.raycastTarget = false;
            img.rectTransform.sizeDelta = new Vector2(size, size);
            var t = Label(img.transform, glyph, fontSize, fg, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.Stretch();
            return img;
        }

        /// <summary>區塊標題 + 一行說明。</summary>
        public static RectTransform SectionHeader(Transform parent, string title, string caption = null)
        {
            var rt = Rect("SectionHeader", parent);
            VLayout(rt.gameObject, 4, 4, (int)UITheme.Space2, 0, 0, TextAnchor.UpperLeft);
            Label(rt, title, UITheme.FontH2, UITheme.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold, "Title");
            if (!string.IsNullOrEmpty(caption))
                Label(rt, caption, UITheme.FontCaption, UITheme.TextSub, TextAnchor.MiddleLeft, FontStyle.Normal, "Caption");
            return rt;
        }

        /// <summary>進度條。回傳填色 RectTransform，用 SetProgress 更新。</summary>
        public static RectTransform ProgressBar(Transform parent, float height, Color fill)
        {
            var track = Panel("ProgressTrack", parent, UITheme.ProgressTrack, true);
            track.pixelsPerUnitMultiplier = 24f / (height * 0.5f);
            track.Size(height);
            var f = Panel("Fill", track.transform, fill, true);
            f.pixelsPerUnitMultiplier = track.pixelsPerUnitMultiplier;
            var rt = f.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(0, 1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static void SetProgress(RectTransform fill, float t)
        {
            t = Mathf.Clamp01(t);
            fill.anchorMax = new Vector2(t, 1);
            fill.GetComponent<Image>().enabled = t > 0.001f;
        }

        public static void SetLabel(this Button b, string text)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = text;
        }

        // ---------------- 版面 ----------------
        public static VerticalLayoutGroup VLayout(GameObject go, float spacing = 24, int padL = 0, int padT = 0, int padR = 0, int padB = 0,
            TextAnchor align = TextAnchor.UpperCenter)
        {
            if (!go.TryGetComponent<VerticalLayoutGroup>(out var v)) v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(padL, padR, padT, padB);
            v.childAlignment = align;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HLayout(GameObject go, float spacing = 24, int padL = 0, int padT = 0, int padR = 0, int padB = 0,
            TextAnchor align = TextAnchor.MiddleCenter, bool expandWidth = true)
        {
            if (!go.TryGetComponent<HorizontalLayoutGroup>(out var h)) h = go.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = new RectOffset(padL, padR, padT, padB);
            h.childAlignment = align;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = expandWidth;
            h.childForceExpandHeight = true;
            return h;
        }

        /// <summary>垂直卷軸。回傳 content，往 content 加子物件即可，高度自動。</summary>
        public static RectTransform ScrollView(Transform parent, out ScrollRect scroll, float spacing = 32, int pad = (int)UITheme.PagePadding)
        {
            var root = Rect("ScrollView", parent).Stretch();
            scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;

            var viewport = Rect("Viewport", root).Stretch();
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(0, 0, 0, 0); // 讓空白處也能拖曳

            var content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            VLayout(content.gameObject, spacing, pad, pad, pad, pad);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        /// <summary>白色圓角卡片，內含垂直排版。</summary>
        public static RectTransform Card(Transform parent, string name = "Card", int pad = 40, float spacing = 16)
        {
            var img = Panel(name, parent, UITheme.Surface, true);
            AddShadow(img);
            VLayout(img.gameObject, spacing, pad, pad, pad, pad, TextAnchor.UpperLeft);
            return img.rectTransform;
        }

        public static InputField Input(Transform parent, string placeholder, UnityAction<string> onSubmit = null)
        {
            var bg = Panel("Input", parent, UITheme.Surface, true);
            AddOutline(bg);
            var input = bg.gameObject.AddComponent<InputField>();

            var textRt = Rect("Text", bg.transform).Stretch(32, 8, 32, 8);
            var text = textRt.gameObject.AddComponent<Text>();
            text.font = UITheme.Font;
            text.fontSize = UITheme.FontBody;
            text.color = UITheme.TextMain;
            text.alignment = TextAnchor.MiddleLeft;
            text.supportRichText = false;

            var phRt = Rect("Placeholder", bg.transform).Stretch(32, 8, 32, 8);
            var ph = phRt.gameObject.AddComponent<Text>();
            ph.font = UITheme.Font;
            ph.fontSize = UITheme.FontBody;
            ph.color = UITheme.TextSub;
            ph.fontStyle = FontStyle.Normal; // 中文斜體是假斜體，看起來歪
            ph.alignment = TextAnchor.MiddleLeft;
            ph.text = placeholder;

            input.textComponent = text;
            input.placeholder = ph;
            input.lineType = InputField.LineType.SingleLine;
            input.characterLimit = 200;
            if (onSubmit != null) input.onEndEdit.AddListener(s =>
            {
                // 只有按 Enter/送出 時才送(避免點別處失焦就送出)
                if (UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter)
                    || (input.touchScreenKeyboard != null && input.touchScreenKeyboard.status == TouchScreenKeyboard.Status.Done))
                    onSubmit(s);
            });
            return input;
        }

        /// <summary>可放照片的框(有遮罩)，照片以 envelope 方式填滿。</summary>
        public static RawImage PhotoFrame(Transform parent, float height, out Image frame, out Text placeholder, string placeholderText)
        {
            frame = Panel("PhotoFrame", parent, UITheme.PhotoBg, true);
            frame.Size(height);
            frame.gameObject.AddComponent<Mask>(); // 用圓角圖做遮罩，照片四角也是圓的
            placeholder = Label(frame.transform, placeholderText, UITheme.FontBody, UITheme.TextSub, TextAnchor.MiddleCenter);
            placeholder.rectTransform.Stretch(60, 0, 60, 0);
            var raw = Rect("Photo", frame.transform).gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            raw.enabled = false;
            return raw;
        }

        public static void ShowTexture(RawImage raw, Texture tex)
        {
            raw.texture = tex;
            raw.enabled = tex != null;
            raw.rectTransform.localEulerAngles = Vector3.zero;
            raw.uvRect = new Rect(0, 0, 1, 1);
            if (tex != null)
            {
                Canvas.ForceUpdateCanvases();
                Media.ImageUtils.EnvelopeFit(raw.rectTransform, tex.width, tex.height);
            }
        }

        public static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        public static GameObject Spacer(Transform parent, float height)
        {
            var rt = Rect("Spacer", parent);
            rt.Size(height);
            return rt.gameObject;
        }

        /// <summary>建議問題 chip：寬度貼合文字、靠左排列(父物件需不強制撐寬)。</summary>
        public static Button Chip(Transform parent, string text, UnityAction onClick)
        {
            var img = Panel("Chip", parent, UITheme.ChipBg, true);
            img.pixelsPerUnitMultiplier = 24f / (UITheme.ChipHeight * 0.5f);
            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(onClick);
            var h = HLayout(img.gameObject, 0, 40, 0, 40, 0, TextAnchor.MiddleCenter, false);
            h.childForceExpandHeight = true;
            var t = Label(img.transform, text, UITheme.FontSmall, UITheme.PrimaryDark, TextAnchor.MiddleCenter, FontStyle.Bold, "Label");
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            img.Size(UITheme.ChipHeight);
            return btn;
        }

        public static string Or(this string s, string fallback) => string.IsNullOrWhiteSpace(s) ? fallback : s;
    }
}
