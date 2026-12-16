using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AnimalScanner.Actions;
using Newtonsoft.Json;
using UnityEngine;

namespace AnimalScanner.AI
{
    /// <summary>
    /// 沒有 API key 時使用的假 AI。資料來自 Resources/MockData/mock_animals.json，
    /// 輸出的 JSON 格式與 Gemini 完全相同，所以 Validator / Executor / UI 流程都能完整測試。
    /// 提示：在追問時輸入「測試」，Mock 會故意夾帶一個不合法的 action，可以看到 Validator 把它擋下。
    /// </summary>
    public class MockAnimalAI : IAnimalAI
    {
        [Serializable] class MockAnimal { public AnimalInfo info; public Dictionary<string, bool> traits; }
        [Serializable] class MockDb { public Dictionary<string, string> traitQuestions; public List<MockAnimal> animals; }

        readonly MockDb _db;
        readonly float _delay;

        public string DisplayName => "Mock (離線假資料)";

        public MockAnimalAI(float fakeDelaySeconds = 0.8f)
        {
            _delay = fakeDelaySeconds;
            var asset = Resources.Load<TextAsset>("MockData/mock_animals");
            _db = asset != null ? JsonConvert.DeserializeObject<MockDb>(asset.text) : null;
            if (_db == null || _db.animals == null || _db.animals.Count == 0)
            {
                Debug.LogWarning("[MockAI] 找不到 mock_animals.json，使用內建單筆資料。");
                _db = new MockDb
                {
                    traitQuestions = new Dictionary<string, string> { { "mammal", "牠是哺乳類嗎？" } },
                    animals = new List<MockAnimal>
                    {
                        new MockAnimal
                        {
                            info = new AnimalInfo { id = "domestic_cat", commonName = "家貓", scientificName = "Felis catus", category = "哺乳類",
                                summary = "常見寵物。", diet = "肉食性。", habitat = "住家。", behavior = "愛睡覺。", funFact = "會呼嚕。", confidence = 0.9f },
                            traits = new Dictionary<string, bool> { { "mammal", true } }
                        }
                    }
                };
            }
        }

        // ---------------- 辨識 ----------------
        public IEnumerator Identify(Texture2D photo, Action<AIResult> onDone)
        {
            yield return new WaitForSeconds(_delay);
            var animal = PickByImage(photo).info.Clone();
            var resp = new AIResponse
            {
                message = $"這看起來是{animal.commonName}！{animal.summary}(Mock 模式)",
                animal = animal,
                actions = new List<AIAction>
                {
                    new AIAction { type = ActionTypes.ShowResultCard, animalId = animal.id },
                    new AIAction { type = ActionTypes.AddToCollection, animalId = animal.id },
                    new AIAction { type = ActionTypes.ShowSuggestions, suggestions = new List<string> { "牠吃什麼？", "牠住在哪裡？", "有什麼冷知識？" } }
                }
            };
            onDone(Wrap(resp));
        }

        MockAnimal PickByImage(Texture2D photo)
        {
            // 用圖片平均顏色當作「雜湊」，同一張照片每次都得到同樣的動物
            int hash = 0;
            if (photo != null)
            {
                try
                {
                    var px = photo.GetPixels32();
                    long r = 0, g = 0, b = 0;
                    int step = Mathf.Max(1, px.Length / 512);
                    for (int i = 0; i < px.Length; i += step) { r += px[i].r; g += px[i].g; b += px[i].b; }
                    hash = (int)((r * 31 + g * 17 + b * 7) & 0x7fffffff);
                }
                catch { hash = UnityEngine.Random.Range(0, 1000); }
            }
            return _db.animals[hash % _db.animals.Count];
        }

        // ---------------- 追問 ----------------
        public IEnumerator Ask(AnimalInfo context, IReadOnlyList<ChatTurn> history, string question, Action<AIResult> onDone)
        {
            yield return new WaitForSeconds(_delay);
            var src = _db.animals.FirstOrDefault(a => a.info.id == context?.id)?.info ?? context;
            var q = question ?? "";
            string field, answer;
            if (Has(q, "吃", "食", "餵", "diet")) { field = "diet"; answer = src.diet; }
            else if (Has(q, "住", "哪裡", "棲息", "分布", "habitat")) { field = "habitat"; answer = src.habitat; }
            else if (Has(q, "習性", "行為", "睡", "個性", "behavior")) { field = "behavior"; answer = src.behavior; }
            else { field = "funFact"; answer = src.funFact; }

            var resp = new AIResponse
            {
                message = $"關於{src.commonName}：{answer}",
                animal = null,
                actions = new List<AIAction>
                {
                    new AIAction { type = ActionTypes.UpdateCollectionEntry, animalId = src.id, field = field, value = answer },
                    new AIAction { type = ActionTypes.ShowSuggestions, suggestions = NextSuggestions(field) }
                }
            };
            if (Has(q, "測試", "test"))
            {
                // 故意放入不合法的 action，示範 ActionValidator 會擋下
                resp.actions.Add(new AIAction { type = "delete_all_collection" });
                resp.actions.Add(new AIAction { type = ActionTypes.UpdateCollectionEntry, animalId = "other_animal", field = "password", value = "x" });
                resp.message += "\n(測試：已夾帶 2 個不合法 action，請看 Console)";
            }
            onDone(Wrap(resp));
        }

        static List<string> NextSuggestions(string answered)
        {
            var all = new List<(string f, string q)> { ("diet", "牠吃什麼？"), ("habitat", "牠住在哪裡？"), ("behavior", "牠有什麼習性？"), ("funFact", "有什麼冷知識？") };
            return all.Where(x => x.f != answered).Take(3).Select(x => x.q).ToList();
        }

        static bool Has(string s, params string[] keys) => keys.Any(k => s.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0);

        // ---------------- 猜動物 ----------------
        public IEnumerator GuessStep(IReadOnlyList<GuessTurn> history, Action<AIResult> onDone)
        {
            yield return new WaitForSeconds(_delay * 0.6f);
            var candidates = _db.animals.ToList();
            var asked = new HashSet<string>();

            foreach (var turn in history ?? new List<GuessTurn>())
            {
                if (turn.answer == "猜錯了")
                {
                    candidates.RemoveAll(a => turn.question.Contains(a.info.commonName));
                    continue;
                }
                var trait = _db.traitQuestions.FirstOrDefault(kv => kv.Value == turn.question).Key;
                if (trait == null) continue;
                asked.Add(trait);
                if (turn.answer == "是") candidates.RemoveAll(a => !GetTrait(a, trait));
                else if (turn.answer == "不是") candidates.RemoveAll(a => GetTrait(a, trait));
            }

            AIResponse resp;
            if (candidates.Count == 0)
            {
                resp = new AIResponse
                {
                    message = "我想不到了，你贏了！(Mock 題庫只有 " + _db.animals.Count + " 種動物)",
                    actions = new List<AIAction>()
                };
            }
            else if (candidates.Count == 1 || asked.Count >= _db.traitQuestions.Count)
            {
                var g = candidates[0].info.commonName;
                resp = new AIResponse
                {
                    message = $"我猜你想的是……{g}！",
                    actions = new List<AIAction> { new AIAction { type = ActionTypes.MakeGuess, guess = g } }
                };
            }
            else
            {
                // 選擇最能把候選分成兩半的問題
                string best = null; int bestScore = int.MaxValue;
                foreach (var kv in _db.traitQuestions)
                {
                    if (asked.Contains(kv.Key)) continue;
                    int yes = candidates.Count(a => GetTrait(a, kv.Key));
                    int score = Mathf.Abs(candidates.Count - 2 * yes);
                    if (yes == 0 || yes == candidates.Count) score += 1000;
                    if (score < bestScore) { bestScore = score; best = kv.Key; }
                }
                var q = _db.traitQuestions[best];
                resp = new AIResponse
                {
                    message = (history == null || history.Count == 0 ? "好，我們開始吧！" : "嗯……") + q,
                    actions = new List<AIAction> { new AIAction { type = ActionTypes.AskYesNo, question = q } }
                };
            }
            onDone(Wrap(resp));
        }

        static bool GetTrait(MockAnimal a, string trait) => a.traits != null && a.traits.TryGetValue(trait, out var v) && v;

        static AIResult Wrap(AIResponse r) => AIResult.Success(r, JsonConvert.SerializeObject(r));
    }
}
