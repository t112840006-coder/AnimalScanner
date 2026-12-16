using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AnimalScanner.AI;

namespace AnimalScanner.Actions
{
    /// <summary>執行 action 時需要的上下文。</summary>
    public class ActionContext
    {
        public AIMode mode;
        public AnimalInfo responseAnimal;   // 這次回應帶的 animal (Identify 模式)
        public AnimalInfo currentAnimal;    // 目前正在追問的動物 (FollowUp 模式)
        public UnityEngine.Texture2D photo; // 這次辨識的照片 (存縮圖用)
        public float minConfidenceToSave = 0.5f;
    }

    public class ValidationResult
    {
        public readonly List<AIAction> accepted = new List<AIAction>();
        public readonly List<string> rejected = new List<string>();
        public bool HasRejections => rejected.Count > 0;
    }

    /// <summary>
    /// 「AI 決定做什麼，Unity 決定怎麼做」的守門員：
    /// 1. type 必須在白名單內，且是目前模式允許的
    /// 2. 參數必須存在、格式正確、長度合理
    /// 3. animalId 必須對得上目前的動物(防止 AI 改到別的圖鑑資料)
    /// 4. 數量上限與去重
    /// 不合法的 action 直接丟棄並記錄原因，不會讓整個回應失敗。
    /// </summary>
    public class ActionValidator
    {
        public const int MaxActions = 6;
        public const int MaxSuggestions = 4;
        public const int MaxSuggestionLength = 30;
        public const int MaxValueLength = 300;
        public const int MaxQuestionLength = 80;
        public const int MaxGuessLength = 30;

        static readonly Regex IdPattern = new Regex("^[a-z0-9_]{1,48}$");

        public static bool IsValidAnimalId(string id) => !string.IsNullOrEmpty(id) && IdPattern.IsMatch(id);

        public ValidationResult Validate(AIResponse response, ActionContext ctx)
        {
            var result = new ValidationResult();
            if (response?.actions == null) return result;

            var allowed = ActionTypes.AllowedByMode[ctx.mode];
            var seen = new HashSet<string>();

            foreach (var a in response.actions)
            {
                if (a == null || string.IsNullOrEmpty(a.type)) { result.rejected.Add("空的 action"); continue; }

                if (!ActionTypes.All.Contains(a.type)) { result.rejected.Add($"{a.type}：不在白名單"); continue; }
                if (!allowed.Contains(a.type)) { result.rejected.Add($"{a.type}：{ctx.mode} 模式不允許"); continue; }

                if (result.accepted.Count >= MaxActions) { result.rejected.Add($"{a.type}：超過 {MaxActions} 個 action 上限"); continue; }

                var key = a.type + "|" + a.animalId + "|" + a.field;
                if (!seen.Add(key)) { result.rejected.Add($"{a.type}：重複"); continue; }

                var reason = CheckParams(a, ctx);
                if (reason != null) { result.rejected.Add($"{a.type}：{reason}"); continue; }

                result.accepted.Add(a);
            }

            // 猜動物模式一次只能做一件事
            if (ctx.mode == AIMode.Guess && result.accepted.Count > 1)
            {
                for (int i = 1; i < result.accepted.Count; i++) result.rejected.Add($"{result.accepted[i].type}：猜動物模式一次只能一個 action");
                result.accepted.RemoveRange(1, result.accepted.Count - 1);
            }

            if (result.HasRejections)
                UnityEngine.Debug.LogWarning("[ActionValidator] 擋下 " + result.rejected.Count + " 個 action：\n- " + string.Join("\n- ", result.rejected));
            return result;
        }

        /// <summary>回傳 null 代表合法，否則回傳原因。</summary>
        string CheckParams(AIAction a, ActionContext ctx)
        {
            switch (a.type)
            {
                case ActionTypes.ShowResultCard:
                case ActionTypes.AddToCollection:
                {
                    var animal = ctx.responseAnimal;
                    if (animal == null) return "回應中沒有 animal 資料";
                    if (animal.IsNoAnimal) return "照片中沒有辨識到動物";
                    if (!IsValidAnimalId(animal.id)) return $"animal.id 格式錯誤 ({animal.id})";
                    if (string.IsNullOrWhiteSpace(animal.commonName)) return "缺少 commonName";
                    if (a.animalId != animal.id) return $"animalId ({a.animalId}) 與回應的動物 ({animal.id}) 不一致";
                    if (animal.confidence < 0f || animal.confidence > 1f) return "confidence 超出 0~1";
                    if (a.type == ActionTypes.AddToCollection && animal.confidence < ctx.minConfidenceToSave)
                        return $"信心值 {animal.confidence:0.00} 太低，不自動存入圖鑑";
                    return null;
                }
                case ActionTypes.UpdateCollectionEntry:
                    if (ctx.currentAnimal == null) return "目前沒有正在追問的動物";
                    if (a.animalId != ctx.currentAnimal.id) return $"只能更新目前的動物 ({ctx.currentAnimal.id})，不能改 {a.animalId}";
                    if (!ActionTypes.UpdatableFields.Contains(a.field ?? "")) return $"field '{a.field}' 不可修改";
                    if (string.IsNullOrWhiteSpace(a.value)) return "value 為空";
                    if (a.value.Length > MaxValueLength) return $"value 超過 {MaxValueLength} 字";
                    return null;

                case ActionTypes.ShowSuggestions:
                    if (a.suggestions == null || a.suggestions.Count == 0) return "沒有 suggestions";
                    a.suggestions = a.suggestions
                        .Where(s => !string.IsNullOrWhiteSpace(s) && s.Length <= MaxSuggestionLength)
                        .Distinct().Take(MaxSuggestions).ToList();
                    return a.suggestions.Count == 0 ? "suggestions 都不合法" : null;

                case ActionTypes.AskYesNo:
                    if (string.IsNullOrWhiteSpace(a.question)) return "question 為空";
                    if (a.question.Length > MaxQuestionLength) return "question 太長";
                    return null;

                case ActionTypes.MakeGuess:
                    if (string.IsNullOrWhiteSpace(a.guess)) return "guess 為空";
                    if (a.guess.Length > MaxGuessLength) return "guess 太長";
                    return null;
            }
            return "未知的 action";
        }
    }
}
