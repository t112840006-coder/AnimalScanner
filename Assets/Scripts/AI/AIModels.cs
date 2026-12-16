using System;
using System.Collections.Generic;

namespace AnimalScanner.AI
{
    /// <summary>AI 呼叫的模式。每種模式允許的 action 不同(見 ActionValidator)。</summary>
    public enum AIMode
    {
        Identify,   // 程式 1：照片辨識
        FollowUp,   // 程式 2：針對目前動物追問
        Guess       // 延伸：猜動物 (Akinator 模式)
    }

    /// <summary>Gemini 回傳的動物資訊。欄位名稱與 responseSchema 一致 (camelCase)。</summary>
    [Serializable]
    public class AnimalInfo
    {
        public string id;              // 英文小寫 snake_case，例如 "formosan_black_bear"
        public string commonName;      // 中文名稱
        public string scientificName;  // 學名
        public string category;        // 哺乳類 / 鳥類 / 爬蟲類 / 兩生類 / 魚類 / 昆蟲 / 其他 / none
        public string summary;         // 一兩句基本介紹
        public string diet;            // 食性
        public string habitat;         // 棲息地
        public string behavior;        // 習性
        public string funFact;         // 冷知識
        public float confidence;       // 0~1

        public bool IsNoAnimal => string.IsNullOrEmpty(id) || category == "none" || id == "none";

        public AnimalInfo Clone() => (AnimalInfo)MemberwiseClone();
    }

    /// <summary>
    /// AI 決定「做什麼」的指令。Unity 只執行白名單內、參數合法的 action。
    /// 欄位攤平(不用巢狀 params)，方便用 Gemini responseSchema 約束。
    /// </summary>
    [Serializable]
    public class AIAction
    {
        public string type;              // 見 ActionTypes
        public string animalId;          // show_result_card / add_to_collection / update_collection_entry
        public string field;             // update_collection_entry：diet / habitat / behavior / funFact
        public string value;             // update_collection_entry 的新內容
        public List<string> suggestions; // show_suggestions：建議追問的問題
        public string question;          // ask_yes_no：猜動物模式的問題
        public string guess;             // make_guess：猜測的動物名稱

        public override string ToString() => $"{type}(animalId={animalId}, field={field})";
    }

    /// <summary>Gemini 回傳的最上層 JSON：給使用者的 message + 給 Unity 的 actions。</summary>
    [Serializable]
    public class AIResponse
    {
        public string message;
        public AnimalInfo animal;
        public List<AIAction> actions = new List<AIAction>();
    }

    /// <summary>一次 AI 呼叫的結果(成功或失敗)。</summary>
    public class AIResult
    {
        public bool ok;
        public string error;
        public AIResponse response;
        public string rawText;

        public static AIResult Fail(string error, string raw = null) => new AIResult { ok = false, error = error, rawText = raw };
        public static AIResult Success(AIResponse r, string raw) => new AIResult { ok = true, response = r, rawText = raw };
    }

    /// <summary>追問對話紀錄。</summary>
    [Serializable]
    public class ChatTurn
    {
        public bool fromUser;
        public string text;
        public ChatTurn(bool fromUser, string text) { this.fromUser = fromUser; this.text = text; }
    }

    /// <summary>猜動物模式的一問一答。answer: "是" / "不是" / "不知道" / "猜錯了"。</summary>
    [Serializable]
    public class GuessTurn
    {
        public string question;
        public string answer;
        public GuessTurn(string q, string a) { question = q; answer = a; }
    }
}
