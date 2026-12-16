using System.Collections.Generic;
using AnimalScanner.Actions;
using AnimalScanner.AI;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalScanner.UI.Pages
{
    /// <summary>
    /// 分頁 3「猜動物」(延伸功能，類似 Akinator)：
    /// 使用者心裡想一種動物，AI 用 ask_yes_no 提問，有把握時用 make_guess 猜答案。
    /// </summary>
    public class GuessPage : Page, IActionUI
    {
        public override string Title => "猜動物";
        const int MaxQuestions = 20;

        readonly List<GuessTurn> _history = new List<GuessTurn>();
        string _pendingQuestion;   // 目前 AI 問的問題
        string _pendingGuess;      // 目前 AI 猜的答案
        bool _busy, _started, _finished;

        Text _counter, _question, _aiMessage;
        RectTransform _answerRow, _guessRow, _historyList;
        Button _btnStart;

        protected override void Build()
        {
            var content = UIFactory.ScrollView(Root, out _);

            // 題目卡：說明 + 大字問題 + 進度，全部置中
            var qCard = UIFactory.Card(content, "QuestionCard", 56, (int)UITheme.Space3);
            ((Image)qCard.GetComponent<Image>()).color = UITheme.Primary;
            qCard.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            qCard.Size(520);
            _aiMessage = UIFactory.Label(qCard, "", UITheme.FontSmall, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter);
            _question = UIFactory.Label(qCard, "", UITheme.FontH1, UITheme.TextOnPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            _counter = UIFactory.Label(qCard, "", UITheme.FontCaption, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleCenter);
            _progress = UIFactory.ProgressBar(qCard, 12, UITheme.Accent);
            _progress.parent.GetComponent<Image>().color = new Color(1, 1, 1, 0.2f);

            _answerRow = UIFactory.Rect("Answers", content);
            _answerRow.Size(UITheme.ButtonHeight);
            UIFactory.HLayout(_answerRow.gameObject, UITheme.Space3);
            UIFactory.Button(_answerRow, "是", () => Answer("是"), UITheme.Primary);
            UIFactory.Button(_answerRow, "不是", () => Answer("不是"), UITheme.Danger);
            UIFactory.SecondaryButton(_answerRow, "不知道", () => Answer("不知道"), UITheme.TextMain);

            _guessRow = UIFactory.Rect("GuessAnswers", content);
            _guessRow.Size(UITheme.ButtonHeight);
            UIFactory.HLayout(_guessRow.gameObject, UITheme.Space3);
            UIFactory.Button(_guessRow, "猜對了！", OnCorrect, UITheme.Accent);
            UIFactory.SecondaryButton(_guessRow, "猜錯了", OnWrong, UITheme.TextMain);

            _btnStart = UIFactory.Button(content, "開始", StartGame, UITheme.Accent, Color.white, UITheme.FontH2);
            _btnStart.Size(UITheme.ButtonHeight);

            UIFactory.Spacer(content, UITheme.Space2);
            UIFactory.SectionHeader(content, "問答紀錄", "最新的在最上面");
            _historyEmpty = UIFactory.Label(content, "還沒有問答，按「開始」來玩吧", UITheme.FontSmall, UITheme.NavInactive, TextAnchor.MiddleCenter);
            _historyEmpty.Size(120);
            _historyList = UIFactory.Rect("History", content);
            UIFactory.VLayout(_historyList.gameObject, UITheme.Space2);

            ResetGame();
        }

        RectTransform _progress;
        Text _historyEmpty;

        void ResetGame()
        {
            _history.Clear();
            _pendingGuess = _pendingQuestion = null;
            _started = _finished = false;
            UIFactory.ClearChildren(_historyList);
            _aiMessage.text = "在心裡想一種動物";
            _question.text = "我來猜猜看是什麼！";
            _answerRow.gameObject.SetActive(false);
            _guessRow.gameObject.SetActive(false);
            _btnStart.gameObject.SetActive(true);
            _btnStart.SetLabel("開始");
            UpdateCounter();
        }

        void StartGame()
        {
            ResetGame();
            _started = true;
            _aiMessage.text = "";
            UpdateCounter();
            _btnStart.gameObject.SetActive(false);
            NextStep();
        }

        void NextStep()
        {
            if (_busy) return;
            if (_history.Count >= MaxQuestions)
            {
                Finish("問了 " + MaxQuestions + " 題還猜不到，你贏了！");
                return;
            }
            _busy = true;
            _answerRow.gameObject.SetActive(false);
            _guessRow.gameObject.SetActive(false);
            _question.text = "思考中…";
            App.StartCoroutine(App.AI.GuessStep(_history, OnStepResult));
        }

        void OnStepResult(AIResult r)
        {
            _busy = false;
            if (!r.ok)
            {
                _question.text = "出了點問題";
                _aiMessage.text = r.error;
                _btnStart.gameObject.SetActive(true);
                _btnStart.SetLabel("重新開始");
                return;
            }
            var ctx = new ActionContext { mode = AIMode.Guess };
            var validation = App.Validator.Validate(r.response, ctx);
            _aiMessage.text = r.response.message;
            if (validation.accepted.Count == 0)
            {
                // AI 沒給合法的下一步(例如認輸)，結束遊戲
                Finish(r.response.message.Or("我想不到了，你贏了！"));
                return;
            }
            App.Executor.Execute(validation.accepted, ctx, this);
        }

        // ---- IActionUI ----
        public void AskYesNo(string question)
        {
            _pendingQuestion = question;
            _pendingGuess = null;
            _question.text = question;
            _answerRow.gameObject.SetActive(true);
            UpdateCounter();
        }

        public void ShowGuess(string guess)
        {
            _pendingGuess = guess;
            _pendingQuestion = null;
            _question.text = "你想的是「" + guess + "」嗎？";
            _guessRow.gameObject.SetActive(true);
        }

        public void ShowResultCard(AnimalInfo animal, bool saved, bool isNew) { }
        public void ShowSuggestions(IReadOnlyList<string> suggestions) { }
        public void OnCollectionEntryUpdated(string animalId, string field, string value) { }

        // ---- 使用者回答 ----
        void Answer(string answer)
        {
            if (_busy || _pendingQuestion == null || _finished) return;
            AddHistory(_pendingQuestion, answer);
            _pendingQuestion = null;
            NextStep();
        }

        void OnCorrect()
        {
            if (_busy || _pendingGuess == null) return;
            Finish("耶！我猜對了，答案是「" + _pendingGuess + "」！共問了 " + _history.Count + " 題。");
        }

        void OnWrong()
        {
            if (_busy || _pendingGuess == null) return;
            AddHistory("你想的是" + _pendingGuess + "嗎？", "猜錯了");
            _pendingGuess = null;
            NextStep();
        }

        void AddHistory(string q, string a)
        {
            _history.Add(new GuessTurn(q, a));
            // 每筆紀錄一張小卡：題號 + 問題 + 回答標籤
            var row = UIFactory.Panel("Turn", _historyList, UITheme.Surface, true);
            UIFactory.AddShadow(row, 3f);
            var h = UIFactory.HLayout(row.gameObject, UITheme.Space3, 32, 24, 32, 24, TextAnchor.MiddleLeft, false);
            h.childForceExpandHeight = false;
            var no = UIFactory.Label(row.transform, _history.Count.ToString(), UITheme.FontCaption, UITheme.NavInactive, TextAnchor.MiddleLeft, FontStyle.Bold);
            no.Size(-1, 48, 0);
            UIFactory.Label(row.transform, q, UITheme.FontSmall, UITheme.TextMain).Size(-1, -1, 1);
            Color bg = a == "是" ? UITheme.ChipBg : (a == "不知道" ? UITheme.ProgressTrack : UITheme.DangerSoft);
            Color fg = a == "是" ? UITheme.PrimaryDark : (a == "不知道" ? UITheme.TextSub : UITheme.Danger);
            UIFactory.Pill(row.transform, a, bg, fg);
            row.transform.SetAsFirstSibling(); // 最新的在最上面
            UpdateCounter();
        }

        void Finish(string msg)
        {
            _finished = true;
            _question.text = msg;
            _answerRow.gameObject.SetActive(false);
            _guessRow.gameObject.SetActive(false);
            _btnStart.gameObject.SetActive(true);
            _btnStart.SetLabel("再玩一次");
        }

        void UpdateCounter()
        {
            _counter.text = _started ? $"第 {_history.Count + 1} 題 / 最多 {MaxQuestions} 題" : "按「開始」後回答 是 / 不是 / 不知道";
            UIFactory.SetProgress(_progress, _started ? (float)_history.Count / MaxQuestions : 0f);
            _progress.parent.gameObject.SetActive(_started);
            _historyEmpty.gameObject.SetActive(_history.Count == 0);
        }
    }
}
