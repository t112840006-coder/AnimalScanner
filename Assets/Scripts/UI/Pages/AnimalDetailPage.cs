using System;
using System.Globalization;
using AnimalScanner.Collection;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalScanner.UI.Pages
{
    /// <summary>圖鑑詳情頁(覆蓋在分頁上方)：大圖、名稱、各項資訊、繼續追問、刪除。</summary>
    public class AnimalDetailPage : Page
    {
        public override string Title => "圖鑑詳情";

        RectTransform _content;
        ScrollRect _scroll;
        string _animalId;
        bool _confirmDelete;
        Button _btnDelete;

        protected override void Build()
        {
            UIFactory.Panel("Background", Root, UITheme.Background).rectTransform.Stretch();

            // 頂部列
            var bar = UIFactory.Panel("TopBar", Root, UITheme.Background);
            bar.rectTransform.AnchorTop(UITheme.HeaderHeight);
            var back = UIFactory.Button(bar.transform, "‹ 返回", () => App.CloseDetail(), UITheme.NavActiveBg, UITheme.PrimaryDark, UITheme.FontSmall);
            var brt = (RectTransform)back.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0, 0.5f);
            brt.pivot = new Vector2(0, 0.5f);
            brt.sizeDelta = new Vector2(200, UITheme.ChipHeight);
            brt.anchoredPosition = new Vector2(UITheme.PagePadding, 0);
            back.GetComponent<Image>().pixelsPerUnitMultiplier = 24f / (UITheme.ChipHeight * 0.5f);
            var title = UIFactory.Label(bar.transform, Title, UITheme.FontH2, UITheme.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.Stretch(260, 0, 260, 0);

            var body = UIFactory.Rect("Body", Root).Stretch(0, UITheme.HeaderHeight, 0, 0);
            _content = UIFactory.ScrollView(body, out _scroll);
        }

        public void Show(string animalId)
        {
            _animalId = animalId;
            _confirmDelete = false;
            UIFactory.ClearChildren(_content);
            var e = App.Store.Get(animalId);
            if (e == null)
            {
                UIFactory.Label(_content, "找不到這筆資料", UITheme.FontBody, UITheme.TextSub, TextAnchor.MiddleCenter);
                return;
            }

            // 大圖
            var raw = UIFactory.PhotoFrame(_content, 720, out _, out var hint, "沒有照片");
            var tex = App.Store.GetThumbnail(e);
            if (tex != null)
            {
                hint.text = "";
                UIFactory.ShowTexture(raw, tex);
            }

            var card = UIFactory.Card(_content, "InfoCard", 48, (int)UITheme.Space2);
            UIFactory.Label(card, e.commonName, UITheme.FontH1, UITheme.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold).Size(84);
            if (!string.IsNullOrEmpty(e.scientificName))
                UIFactory.Label(card, e.scientificName, UITheme.FontSmall, UITheme.TextSub, TextAnchor.MiddleLeft, FontStyle.Italic);

            var meta = UIFactory.Rect("Meta", card);
            UIFactory.HLayout(meta.gameObject, UITheme.Space2, 0, 0, 0, 0, TextAnchor.MiddleLeft, false);
            UIFactory.Pill(meta, e.category.Or("動物"), UITheme.ChipBg, UITheme.PrimaryDark);
            UIFactory.Pill(meta, $"看過 {e.seenCount} 次", UITheme.ChipBg, UITheme.PrimaryDark);
            UIFactory.Pill(meta, $"首次發現 {FormatDate(e.firstSeenUtc)}", UITheme.ProgressTrack, UITheme.TextSub);

            if (!string.IsNullOrEmpty(e.summary))
            {
                UIFactory.Spacer(card, UITheme.Space1);
                UIFactory.Label(card, e.summary, UITheme.FontBody);
            }

            Section(card, "食性", e.diet);
            Section(card, "棲息地", e.habitat);
            Section(card, "習性", e.behavior);
            Section(card, "冷知識", e.funFact);

            UIFactory.Spacer(_content, UITheme.Space1);
            UIFactory.Button(_content, "繼續問 AI", () => App.AskAbout(_animalId)).Size(UITheme.ButtonHeight);
            _btnDelete = UIFactory.SecondaryButton(_content, "從圖鑑刪除", OnDelete, UITheme.Danger);
            _btnDelete.Size(UITheme.ButtonHeightSmall);
            UIFactory.Spacer(_content, UITheme.Space5);

            _scroll.verticalNormalizedPosition = 1f;
        }

        static void Section(Transform card, string title, string value)
        {
            UIFactory.Spacer(card, UITheme.Space1);
            UIFactory.Panel("Divider", card, UITheme.Divider).Size(2);
            UIFactory.Label(card, title, UITheme.FontCaption, UITheme.Primary, TextAnchor.MiddleLeft, FontStyle.Bold);
            bool empty = string.IsNullOrWhiteSpace(value);
            UIFactory.Label(card, empty ? "尚無資料" : value, UITheme.FontBody, empty ? UITheme.NavInactive : UITheme.TextMain);
        }

        void OnDelete()
        {
            if (!_confirmDelete)
            {
                _confirmDelete = true;
                _btnDelete.SetLabel("再按一次確認刪除");
                _btnDelete.GetComponent<Image>().color = UITheme.DangerSoft;
                return;
            }
            App.Store.Remove(_animalId);
            App.ShowToast("已刪除");
            App.CloseDetail();
        }

        static string FormatDate(string iso)
        {
            if (DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var d))
                return d.ToLocalTime().ToString("yyyy/MM/dd");
            return "-";
        }
    }
}
