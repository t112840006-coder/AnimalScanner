using AnimalScanner.Collection;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalScanner.UI.Pages
{
    /// <summary>分頁 2「圖鑑」：辨識過的動物列表(3 欄格狀)，點擊進入詳情頁。</summary>
    public class CollectionPage : Page
    {
        public override string Title => "我的圖鑑";

        RectTransform _content, _grid;
        Text _summary;
        GameObject _empty;
        bool _dirty = true;

        protected override void Build()
        {
            _content = UIFactory.ScrollView(Root, out _);

            _summary = UIFactory.Label(_content, "", UITheme.FontBody, UITheme.TextSub);
            _summary.Size(56);

            // 空狀態：圖示 + 說明 + 行動按鈕
            var emptyCard = UIFactory.Card(_content, "Empty", 64, (int)UITheme.Space3);
            emptyCard.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            var iconHost = UIFactory.Rect("IconHost", emptyCard);
            iconHost.Size(180);
            UIFactory.IconCircle(iconHost, "?", 180, UITheme.ChipBg, UITheme.Primary, 96);
            UIFactory.Label(emptyCard, "圖鑑還是空的", UITheme.FontH2, UITheme.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Label(emptyCard, "到「辨識」頁拍下第一隻動物，\n牠就會自動收進這裡！", UITheme.FontBody, UITheme.TextSub, TextAnchor.MiddleCenter);
            UIFactory.Spacer(emptyCard, UITheme.Space1);
            UIFactory.Button(emptyCard, "去辨識", () => App.SwitchTab(0)).Size(UITheme.ButtonHeight);
            _empty = emptyCard.gameObject;

            _grid = UIFactory.Rect("Grid", _content);
            var grid = _grid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(316, 420);
            grid.spacing = new Vector2(26, 32);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.UpperLeft;

            App.Store.Changed += () => _dirty = true;
        }

        public override void OnShow()
        {
            if (_dirty) Refresh();
        }

        void Refresh()
        {
            _dirty = false;
            UIFactory.ClearChildren(_grid);
            var entries = App.Store.Entries;
            _summary.text = $"已收集 <b><color={UITheme.HexOf(UITheme.Primary)}>{entries.Count}</color></b> 種動物";
            _empty.SetActive(entries.Count == 0);
            _summary.gameObject.SetActive(entries.Count > 0);
            foreach (var e in entries) AddCell(e);
        }

        void AddCell(CollectionEntry e)
        {
            var cell = UIFactory.Panel("Cell_" + e.animalId, _grid, UITheme.Surface, true);
            UIFactory.AddShadow(cell);
            var btn = cell.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.pressedColor = new Color(0.9f, 0.9f, 0.9f);
            btn.colors = colors;
            var id = e.animalId;
            btn.onClick.AddListener(() => App.OpenDetail(id));

            // 縮圖
            var frame = UIFactory.Panel("Thumb", cell.transform, UITheme.PhotoBg, true);
            var frt = frame.rectTransform;
            frt.anchorMin = new Vector2(0, 1);
            frt.anchorMax = new Vector2(1, 1);
            frt.pivot = new Vector2(0.5f, 1);
            frt.offsetMin = new Vector2(16, -16 - 284);
            frt.offsetMax = new Vector2(-16, -16);
            frame.raycastTarget = false;
            frame.pixelsPerUnitMultiplier = 24f / 20f; // 縮圖圓角小一點
            frame.gameObject.AddComponent<Mask>();      // 圓角遮罩
            var tex = App.Store.GetThumbnail(e);
            if (tex != null)
            {
                var raw = UIFactory.Rect("Image", frame.transform).Stretch().gameObject.AddComponent<RawImage>();
                raw.texture = tex;
                raw.raycastTarget = false;
            }
            else
            {
                UIFactory.Label(frame.transform, "無照片", UITheme.FontSmall, UITheme.TextSub, TextAnchor.MiddleCenter).rectTransform.Stretch();
            }

            var name = UIFactory.Label(cell.transform, e.commonName, UITheme.FontBody, UITheme.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 24;
            name.resizeTextMaxSize = UITheme.FontBody;
            name.verticalOverflow = VerticalWrapMode.Truncate;
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            name.rectTransform.AnchorBottom(64, 50);
            name.rectTransform.offsetMin = new Vector2(12, 50);
            name.rectTransform.offsetMax = new Vector2(-12, 114);

            var sub = UIFactory.Label(cell.transform, $"{e.category.Or("動物")} · 看過 {e.seenCount} 次", UITheme.FontCaption - 2, UITheme.TextSub, TextAnchor.MiddleCenter);
            sub.rectTransform.AnchorBottom(44, 12);
        }
    }
}
