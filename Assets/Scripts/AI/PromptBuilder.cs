using System.Collections.Generic;
using System.Text;
using AnimalScanner.Actions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AnimalScanner.AI
{
    /// <summary>
    /// 產生 system prompt 與 Gemini responseSchema。
    /// 原則：AI 決定「做什麼」(actions)，Unity 決定「怎麼做」(ActionValidator + ActionExecutor)。
    /// </summary>
    public static class PromptBuilder
    {
        const string Common =
            "你是「Animal Scanner 動物相機」App 的動物知識助理，使用者多為學生與一般大眾。\n" +
            "一律使用繁體中文(台灣用語)回答，語氣親切、內容正確、簡短(message 最多 120 字)。\n" +
            "你只能輸出符合 schema 的 JSON：message 給使用者看，actions 是給 App 執行的指令。\n" +
            "只能使用本模式允許的 action type，不得自創 type；不確定時寧可少給 action。\n";

        public static string SystemPrompt(AIMode mode)
        {
            var sb = new StringBuilder(Common);
            switch (mode)
            {
                case AIMode.Identify:
                    sb.Append(
                        "【模式：照片辨識】\n" +
                        "辨識照片中最主要的動物，填寫 animal 物件：\n" +
                        "- id：英文小寫 snake_case 的物種代號(例如 domestic_cat、formosan_black_bear)，只能有 a-z、0-9、底線。\n" +
                        "- commonName 中文名、scientificName 學名、category 為 哺乳類/鳥類/爬蟲類/兩生類/魚類/昆蟲/其他 之一。\n" +
                        "- summary、diet、habitat、behavior、funFact 每個都要填，各 1 句、40 字以內，不要重複用詞。confidence 為 0~1 的信心值。\n" +
                        "如果照片中沒有動物，animal.id 填 \"none\"、category 填 \"none\"、其他文字欄位填空字串，並在 message 中請使用者重拍，actions 留空。\n" +
                        "允許的 actions：\n" +
                        "- show_result_card(animalId)：顯示結果卡。\n" +
                        "- add_to_collection(animalId)：存入使用者圖鑑；只有在確定是動物時才給。\n" +
                        "- show_suggestions(suggestions)：2~3 個使用者可能想追問的短問題(每個 20 字內)。\n");
                    break;
                case AIMode.FollowUp:
                    sb.Append(
                        "【模式：追問】使用者正在詢問下方「目前動物」的相關問題(食性、習性、棲息地等)。\n" +
                        "只回答與這隻動物或動物知識相關的問題；無關的問題請婉拒並引導回動物主題。\n" +
                        "允許的 actions：\n" +
                        "- update_collection_entry(animalId, field, value)：若你的回答補充了更完整的資訊，可更新圖鑑；" +
                        "field 只能是 diet / habitat / behavior / funFact，value 最多 150 字，animalId 必須等於目前動物的 id。\n" +
                        "- show_suggestions(suggestions)：2~3 個接下來可以問的短問題。\n" +
                        "animal 欄位請填 null。\n");
                    break;
                case AIMode.Guess:
                    sb.Append(
                        "【模式：猜動物】使用者心中想著一種動物，你要用「是/不是」問題猜出牠。\n" +
                        "根據問答紀錄，每次只做一件事：\n" +
                        "- ask_yes_no(question)：問一個能用是/不是回答的問題(30 字內)，盡量能排除一半候選。\n" +
                        "- make_guess(guess)：當你有把握時，猜一個具體動物的中文名稱。\n" +
                        "若紀錄中有「猜錯了」，代表上一個猜測錯誤，請換別的動物。超過 15 題時請直接猜。\n" +
                        "actions 只能有一個。animal 欄位請填 null。message 用一句話自然地帶出問題或猜測。\n");
                    break;
            }
            return sb.ToString();
        }

        public static string IdentifyUserText() =>
            "請辨識這張照片中的動物，並依 schema 回傳 JSON。";

        public static string FollowUpContext(AnimalInfo animal)
        {
            var json = JsonConvert.SerializeObject(animal, Formatting.None);
            return "目前動物(JSON)：" + json;
        }

        public static string GuessUserText(IReadOnlyList<GuessTurn> history)
        {
            if (history == null || history.Count == 0)
                return "我已經想好一種動物了，請開始問第一個問題。";
            var sb = new StringBuilder("目前的問答紀錄：\n");
            for (int i = 0; i < history.Count; i++)
                sb.Append(i + 1).Append(". 問：").Append(history[i].question).Append(" 答：").Append(history[i].answer).Append('\n');
            sb.Append("請決定下一步。");
            return sb.ToString();
        }

        /// <summary>Gemini generationConfig.responseSchema(OpenAPI 子集)。</summary>
        public static JObject ResponseSchema()
        {
            JObject Str(string desc = null)
            {
                var o = new JObject { ["type"] = "STRING" };
                if (desc != null) o["description"] = desc;
                return o;
            }

            var animal = new JObject
            {
                ["type"] = "OBJECT",
                ["nullable"] = true,
                ["properties"] = new JObject
                {
                    ["id"] = Str("snake_case species id, or none"),
                    ["commonName"] = Str("中文名"),
                    ["scientificName"] = Str("學名；沒有動物時留空"),
                    ["category"] = Str(),
                    ["summary"] = Str("一句話簡介，40 字以內，不要重複用詞"),
                    ["diet"] = Str("食性，1 句，40 字以內"),
                    ["habitat"] = Str("棲息地，1 句，40 字以內"),
                    ["behavior"] = Str("習性，1 句，40 字以內"),
                    ["funFact"] = Str("冷知識，1 句，40 字以內"),
                    ["confidence"] = new JObject { ["type"] = "NUMBER" }
                },
                // 全部必填：避免模型漏給食性/棲息地等欄位，結果卡才不會一直顯示「尚無資料」
                ["required"] = new JArray("id", "commonName", "scientificName", "category", "summary",
                    "diet", "habitat", "behavior", "funFact", "confidence"),
                ["propertyOrdering"] = new JArray("id", "commonName", "scientificName", "category", "confidence",
                    "summary", "diet", "habitat", "behavior", "funFact")
            };

            var action = new JObject
            {
                ["type"] = "OBJECT",
                ["properties"] = new JObject
                {
                    ["type"] = new JObject { ["type"] = "STRING", ["enum"] = new JArray(ActionTypes.All) },
                    ["animalId"] = Str(),
                    ["field"] = Str(),
                    ["value"] = Str(),
                    ["suggestions"] = new JObject { ["type"] = "ARRAY", ["items"] = Str() },
                    ["question"] = Str(),
                    ["guess"] = Str()
                },
                ["required"] = new JArray("type")
            };

            return new JObject
            {
                ["type"] = "OBJECT",
                ["properties"] = new JObject
                {
                    ["message"] = Str(),
                    ["animal"] = animal,
                    ["actions"] = new JObject { ["type"] = "ARRAY", ["items"] = action }
                },
                ["required"] = new JArray("message", "actions")
            };
        }
    }
}
