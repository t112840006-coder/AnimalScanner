using System.Collections;
using System.Collections.Generic;
using AnimalScanner.Actions;
using AnimalScanner.AI;
using AnimalScanner.Collection;
using AnimalScanner.Media;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalScanner.UI.Pages
{
    /// <summary>
    /// 分頁 1「辨識」：
    /// 程式 1 — 拍照 / 相簿 / 範例圖 → 圖片轉 base64 → Gemini 辨識 → 驗證 actions → 結果卡
    /// 程式 2 — 結果卡下方的追問聊天(帶入目前動物上下文)，AI 可透過 update_collection_entry 更新圖鑑
    /// </summary>
    public class IdentifyPage : Page, IActionUI
    {
        public override string Title => "動物辨識";

        // 狀態
        Texture2D _photo;
        bool _photoOwned;              // 是否由這個頁面建立(需自行 Destroy)
        AnimalInfo _currentAnimal;     // 追問的上下文
        readonly List<ChatTurn> _history = new List<ChatTurn>();
        bool _busy;
        int _sampleSeed = 1;

        // UI
        ScrollRect _scroll;
        RawImage _photoView;
        Text _photoHint;
        Button _btnCamera, _btnGallery, _btnSample, _btnIdentify;
        RectTransform _resultCard, _chatSection, _chatList, _suggestRow;
        InputField _input;
        Button _btnSend;
        readonly Dictionary<string, Text> _infoRows = new Dictionary<string, Text>();
        GameObject _typingBubble;

        protected override void Build()
        {
            var content = UIFactory.ScrollView(Root, out _scroll);

            // ---- 照片框 ----
            _photoView = UIFactory.PhotoFrame(content, 720, out var frame, out _photoHint, "");
            _photoHint.rectTransform.Stretch(60, 170, 60, 0); // 文字放在圖示下方
            _photoIcon = UIFactory.IconCircle(frame.transform, "+", 148, UITheme.PhotoIconBg, UITheme.Primary, 88);
            _photoIcon.rectTransform.anchoredPosition = new Vector2(0, 50);
            _photoIcon.transform.SetSiblingIndex(0);
            SetHint(HintEmpty);

            // ---- 取得照片的按鈕 ----
            var row = UIFactory.Rect("PhotoButtons", content);
            row.Size(UITheme.ButtonHeightSmall);
            UIFactory.HLayout(row.gameObject, UITheme.Space3);
            _btnCamera = UIFactory.SecondaryButton(row, "拍照", OnCameraClicked);
            _btnGallery = UIFactory.SecondaryButton(row, "相簿", OnGalleryClicked);
            _btnSample = UIFactory.SecondaryButton(row, "範例圖", OnSampleClicked);

            _btnIdentify = UIFactory.Button(content, "先選一張照片", OnIdentifyClicked, UITheme.Primary, UITheme.TextOnPrimary, UITheme.FontH2);
            _btnIdentify.Size(UITheme.ButtonHeight);
            _btnIdentify.interactable = false;

            // ---- 結果卡 ----
            UIFactory.Spacer(content, UITheme.Space1);
            _resultCard = UIFactory.Card(content, "ResultCard", 48, (int)UITheme.Space2);
            _resultCard.gameObject.SetActive(false);

            // ---- 追問聊天 ----
            _chatSection = UIFactory.Rect("ChatSection", content);
            UIFactory.VLayout(_chatSection.gameObject, UITheme.Space3);
            UIFactory.SectionHeader(_chatSection, "問問 AI", "想知道更多？點下面的問題或自己輸入");
            _chatList = UIFactory.Rect("ChatList", _chatSection);
            UIFactory.VLayout(_chatList.gameObject, UITheme.Space2);

            _suggestRow = UIFactory.Rect("Suggestions", _chatSection);
            var sv = UIFactory.VLayout(_suggestRow.gameObject, UITheme.Space2, 0, 0, 0, 0, TextAnchor.UpperLeft);
            sv.childForceExpandWidth = false; // chip 寬度貼合文字

            var inputRow = UIFactory.Rect("InputRow", _chatSection);
            inputRow.Size(UITheme.ButtonHeightSmall);
            UIFactory.HLayout(inputRow.gameObject, UITheme.Space2, 0, 0, 0, 0, TextAnchor.MiddleCenter, false);
            _input = UIFactory.Input(inputRow, "問牠吃什麼、住哪裡…", OnSubmit);
            _input.Size(-1, -1, 1);
            _btnSend = UIFactory.Button(inputRow, "送出", () => OnSubmit(_input.text));
            _btnSend.Size(-1, 200, 0);
            _chatSection.gameObject.SetActive(false);

            UIFactory.Spacer(content, UITheme.Space5);
        }

        const string HintEmpty = "拍一張動物照片，或從相簿選擇";
        Image _photoIcon;

        /// <summary>照片框中央的提示(圖示 + 文字)。傳空字串就整組隱藏。</summary>
        void SetHint(string text)
        {
            _photoHint.text = text;
            _photoIcon.gameObject.SetActive(text == HintEmpty);
        }

        public override void OnHide()
        {
            if (App.Cam.IsRunning) StopCamera();
        }

        // =========================================================
        // 程式 1：取得照片
        // =========================================================
        void OnCameraClicked()
        {
            if (_busy) return;
            if (App.Cam.IsRunning)
            {
                var tex = App.Cam.Capture();
                StopCamera();
                if (tex != null) SetPhoto(tex, true);
                return;
            }
            if (!CameraCapture.HasCamera)
            {
                App.ShowToast("找不到相機，先用「範例圖」或「相簿」試試看");
                return;
            }
            SetHint("相機啟動中…");
            _photoView.enabled = false;
            StartCoroutine(App.Cam.Begin(_photoView, (ok, err) =>
            {
                if (!ok)
                {
                    App.ShowToast(err);
                    SetHint(HintEmpty);
                    return;
                }
                _photoView.enabled = true;
                _btnCamera.SetLabel("拍下");
                _btnGallery.SetLabel("取消");
            }));
        }

        void StopCamera()
        {
            App.Cam.Stop();
            _btnCamera.SetLabel("拍照");
            _btnGallery.SetLabel("相簿");
            if (_photo != null) UIFactory.ShowTexture(_photoView, _photo);
            else { _photoView.enabled = false; SetHint(HintEmpty); }
        }

        void OnGalleryClicked()
        {
            if (_busy) return;
            if (App.Cam.IsRunning) { StopCamera(); return; } // 相機開啟時這顆是「取消」
            GalleryPicker.Pick(App.Config.maxImageSize * 2, (tex, err) =>
            {
                if (tex != null) SetPhoto(tex, true);
                else if (!string.IsNullOrEmpty(err)) App.ShowToast(err, 4f);
            });
        }

        void OnSampleClicked()
        {
            if (_busy) return;
            if (App.Cam.IsRunning) StopCamera();
            SetPhoto(ImageUtils.MakeSampleImage(_sampleSeed++), true);
            if (!App.IsMock) App.ShowToast("範例圖是色塊，Gemini 可能會說沒有動物喔");
        }

        void SetPhoto(Texture2D tex, bool owned)
        {
            ReleasePhoto();
            _photo = tex;
            _photoOwned = owned;
            SetHint("");
            UIFactory.ShowTexture(_photoView, tex);
            _btnIdentify.interactable = true;
            _btnIdentify.SetLabel("開始辨識");
        }

        void ReleasePhoto()
        {
            if (_photo != null && _photoOwned) Destroy(_photo);
            _photo = null;
            _photoOwned = false;
        }

        // =========================================================
        // 程式 1：辨識
        // =========================================================
        void OnIdentifyClicked()
        {
            if (_busy || _photo == null) return;
            _busy = true;
            App.ShowLoading("AI 辨識中");
            App.StartCoroutine(App.AI.Identify(_photo, OnIdentifyResult));
        }

        void OnIdentifyResult(AIResult r)
        {
            _busy = false;
            App.HideLoading();
            if (!r.ok)
            {
                App.ShowToast("辨識失敗：" + r.error, 4f);
                return;
            }

            var resp = r.response;
            var ctx = new ActionContext
            {
                mode = AIMode.Identify,
                responseAnimal = resp.animal,
                photo = _photo,
                minConfidenceToSave = App.Config.minConfidenceToSave
            };
            var validation = App.Validator.Validate(resp, ctx);

            // 新的辨識 → 重置結果卡與對話
            ResetResult();
            bool hasCard = validation.accepted.Exists(a => a.type == ActionTypes.ShowResultCard);
            _currentAnimal = hasCard ? resp.animal : null;

            App.Executor.Execute(validation.accepted, ctx, this);

            if (_currentAnimal != null)
            {
                _chatSection.gameObject.SetActive(true);
                AddBubble(false, resp.message);
                _history.Add(new ChatTurn(false, resp.message));
            }
            else
            {
                App.ShowToast(string.IsNullOrEmpty(resp.message) ? "沒有辨識到動物，換一張試試" : resp.message, 4f);
            }
            if (validation.HasRejections && Debug.isDebugBuild)
                App.ShowToast($"已擋下 {validation.rejected.Count} 個不合法的 AI 指令(詳見 Console)");

            _btnIdentify.SetLabel("重新辨識");
            RunWhileVisible(ScrollTo(_resultCard));
        }

        void ResetResult()
        {
            _currentAnimal = null;
            _history.Clear();
            _infoRows.Clear();
            UIFactory.ClearChildren(_resultCard);
            _resultCard.gameObject.SetActive(false);
            UIFactory.ClearChildren(_chatList);
            UIFactory.ClearChildren(_suggestRow);
            _chatSection.gameObject.SetActive(false);
            _input.text = "";
        }

        /// <summary>從圖鑑「繼續追問」進來。</summary>
        public void LoadFromCollection(CollectionEntry e)
        {
            if (App.Cam.IsRunning) StopCamera();
            ResetResult();
            var thumb = App.Store.GetThumbnail(e);
            if (thumb != null) SetPhoto(thumb, false); // 縮圖由 Store 快取管理，不能 Destroy
            _currentAnimal = e.ToAnimalInfo();
            ShowResultCard(_currentAnimal, true, false);
            _chatSection.gameObject.SetActive(true);
            var hello = $"想知道{e.commonName}的什麼呢？";
            AddBubble(false, hello);
            _history.Add(new ChatTurn(false, hello));
            ShowSuggestions(new[] { "牠吃什麼？", "牠住在哪裡？", "有什麼冷知識？" });
            _btnIdentify.SetLabel("重新辨識");
            RunWhileVisible(ScrollTo(_resultCard));
        }

        // =========================================================
        // 程式 2：追問
        // =========================================================
        void OnSubmit(string text)
        {
            text = text?.Trim();
            if (string.IsNullOrEmpty(text) || _busy || _currentAnimal == null) return;
            _busy = true;
            _input.text = "";
            UIFactory.ClearChildren(_suggestRow);
            AddBubble(true, text);
            _typingBubble = AddBubble(false, "思考中…").gameObject;

            var snapshot = new List<ChatTurn>(_history);
            var animal = _currentAnimal;
            App.StartCoroutine(App.AI.Ask(animal, snapshot, text, r =>
            {
                _busy = false;
                if (_typingBubble != null) { Destroy(_typingBubble); _typingBubble = null; }
                if (!r.ok)
                {
                    AddBubble(false, "抱歉，出了點問題：" + r.error);
                    return;
                }
                var ctx = new ActionContext { mode = AIMode.FollowUp, currentAnimal = animal };
                var validation = App.Validator.Validate(r.response, ctx);
                AddBubble(false, r.response.message);
                _history.Add(new ChatTurn(true, text));
                _history.Add(new ChatTurn(false, r.response.message));
                App.Executor.Execute(validation.accepted, ctx, this);
                if (validation.HasRejections && Debug.isDebugBuild)
                    App.ShowToast($"已擋下 {validation.rejected.Count} 個不合法的 AI 指令(詳見 Console)");
            }));
        }

        RectTransform AddBubble(bool fromUser, string text)
        {
            var row = UIFactory.Rect(fromUser ? "UserRow" : "AIRow", _chatList);
            // 用左右 padding 讓泡泡靠右(使用者)或靠左(AI)
            UIFactory.HLayout(row.gameObject, 0, fromUser ? 160 : 0, 0, fromUser ? 0 : 160, 0,
                fromUser ? TextAnchor.UpperRight : TextAnchor.UpperLeft);
            var bubble = UIFactory.Panel("Bubble", row, fromUser ? UITheme.BubbleUser : UITheme.BubbleAI, true);
            if (!fromUser) UIFactory.AddShadow(bubble, 4f);
            UIFactory.VLayout(bubble.gameObject, 0, 36, 24, 36, 24);
            UIFactory.Label(bubble.transform, text, UITheme.FontBody, fromUser ? UITheme.TextOnPrimary : UITheme.TextMain,
                fromUser ? TextAnchor.UpperRight : TextAnchor.UpperLeft);
            RunWhileVisible(ScrollToBottom());
            return row;
        }

        // =========================================================
        // IActionUI：Executor 呼叫這些方法呈現結果
        // =========================================================
        public void ShowResultCard(AnimalInfo a, bool savedToCollection, bool isNewEntry)
        {
            UIFactory.ClearChildren(_resultCard);
            _infoRows.Clear();
            _resultCard.gameObject.SetActive(true);

            // 狀態列放最上面：一眼看出有沒有存進圖鑑
            var status = UIFactory.Rect("Status", _resultCard);
            UIFactory.HLayout(status.gameObject, UITheme.Space2, 0, 0, 0, 0, TextAnchor.MiddleLeft, false);
            if (savedToCollection) UIFactory.Pill(status, isNewEntry ? "★ 新發現！已存入圖鑑" : "✓ 已在圖鑑中", UITheme.BadgeMockBg, UITheme.BadgeMockFg);
            else UIFactory.Pill(status, "信心不足，未存入圖鑑", UITheme.ProgressTrack, UITheme.TextSub);

            var name = UIFactory.Label(_resultCard, a.commonName.Or("未知動物"), UITheme.FontH1, UITheme.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold);
            name.Size(84);
            if (!string.IsNullOrEmpty(a.scientificName))
                UIFactory.Label(_resultCard, a.scientificName, UITheme.FontSmall, UITheme.TextSub, TextAnchor.MiddleLeft, FontStyle.Italic);

            var tags = UIFactory.Rect("Tags", _resultCard);
            UIFactory.HLayout(tags.gameObject, UITheme.Space2, 0, 0, 0, 0, TextAnchor.MiddleLeft, false);
            UIFactory.Pill(tags, a.category.Or("動物"), UITheme.ChipBg, UITheme.PrimaryDark);
            UIFactory.Pill(tags, $"信心 {Mathf.RoundToInt(a.confidence * 100)}%", UITheme.ChipBg, UITheme.PrimaryDark);

            // 信心度進度條
            var bar = UIFactory.ProgressBar(_resultCard, 12, a.confidence >= App.Config.minConfidenceToSave ? UITheme.Primary : UITheme.Accent);
            UIFactory.SetProgress(bar, a.confidence);

            if (!string.IsNullOrEmpty(a.summary))
            {
                UIFactory.Spacer(_resultCard, UITheme.Space1);
                UIFactory.Label(_resultCard, a.summary, UITheme.FontBody, UITheme.TextMain);
            }

            InfoRow("diet", "食性", a.diet);
            InfoRow("habitat", "棲息地", a.habitat);
            InfoRow("behavior", "習性", a.behavior);
            InfoRow("funFact", "冷知識", a.funFact);

            if (savedToCollection)
            {
                var id = a.id;
                UIFactory.Spacer(_resultCard, UITheme.Space1);
                var b = UIFactory.SecondaryButton(_resultCard, "在圖鑑中查看  ›", () => App.OpenDetail(id), UITheme.PrimaryDark, UITheme.FontSmall);
                b.Size(UITheme.ButtonHeightSmall);
            }
        }

        void InfoRow(string field, string title, string value)
        {
            UIFactory.Spacer(_resultCard, UITheme.Space1);
            UIFactory.Panel("Divider", _resultCard, UITheme.Divider).Size(2);
            UIFactory.Label(_resultCard, title, UITheme.FontCaption, UITheme.Primary, TextAnchor.MiddleLeft, FontStyle.Bold);
            bool empty = string.IsNullOrWhiteSpace(value);
            _infoRows[field] = UIFactory.Label(_resultCard, empty ? "尚無資料，可以問問 AI" : value, UITheme.FontBody,
                empty ? UITheme.NavInactive : UITheme.TextMain);
        }

        public void ShowSuggestions(IReadOnlyList<string> suggestions)
        {
            UIFactory.ClearChildren(_suggestRow);
            if (suggestions == null) return;
            foreach (var s in suggestions)
            {
                var q = s;
                UIFactory.Chip(_suggestRow, q, () => OnSubmit(q));
            }
            RunWhileVisible(ScrollToBottom());
        }

        public void OnCollectionEntryUpdated(string animalId, string field, string value)
        {
            if (_currentAnimal == null || _currentAnimal.id != animalId) return;
            switch (field)
            {
                case "diet": _currentAnimal.diet = value; break;
                case "habitat": _currentAnimal.habitat = value; break;
                case "behavior": _currentAnimal.behavior = value; break;
                case "funFact": _currentAnimal.funFact = value; break;
            }
            if (_infoRows.TryGetValue(field, out var t) && t != null) { t.text = value; t.color = UITheme.TextMain; }
            App.ShowToast("圖鑑已更新");
        }

        public void AskYesNo(string question) { }   // 此頁不使用
        public void ShowGuess(string guess) { }     // 此頁不使用

        // =========================================================
        IEnumerator ScrollToBottom()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            _scroll.verticalNormalizedPosition = 0f;
        }

        IEnumerator ScrollTo(RectTransform target)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            var content = _scroll.content;
            var viewport = _scroll.viewport;
            float contentH = content.rect.height, viewH = viewport.rect.height;
            if (contentH <= viewH) yield break;
            float y = -target.anchoredPosition.y - 20f; // target 頂端距離 content 頂端
            float normalized = 1f - Mathf.Clamp01(y / (contentH - viewH));
            _scroll.verticalNormalizedPosition = normalized;
        }

        void OnDestroy() => ReleasePhoto();
    }
}
