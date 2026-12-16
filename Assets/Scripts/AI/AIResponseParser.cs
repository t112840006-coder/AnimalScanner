using System;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AnimalScanner.AI
{
    /// <summary>把 Gemini generateContent 的回應解析成 AIResponse。</summary>
    public static class AIResponseParser
    {
        /// <summary>從 generateContent 的原始 JSON 取出模型輸出的文字(所有 text part 串起來)。</summary>
        public static bool TryExtractText(string apiJson, out string text, out string error)
        {
            text = null;
            error = null;
            JObject root;
            try { root = JObject.Parse(apiJson); }
            catch (Exception e) { error = "API 回應不是 JSON：" + e.Message; return false; }

            if (root["error"] != null)
            {
                error = "API 錯誤：" + (string)root["error"]?["message"];
                return false;
            }

            var candidates = root["candidates"] as JArray;
            if (candidates == null || candidates.Count == 0)
            {
                var block = (string)root["promptFeedback"]?["blockReason"];
                error = block != null ? "內容被安全機制擋下：" + block : "AI 沒有回傳任何結果";
                return false;
            }

            var parts = candidates[0]["content"]?["parts"] as JArray;
            if (parts == null)
            {
                error = "AI 回應沒有內容 (finishReason=" + (string)candidates[0]["finishReason"] + ")";
                return false;
            }

            var sb = new StringBuilder();
            foreach (var p in parts)
            {
                // 思考模型可能回傳 thought part，略過
                if (p["thought"] != null && (bool)p["thought"]) continue;
                var t = (string)p["text"];
                if (!string.IsNullOrEmpty(t)) sb.Append(t);
            }
            text = sb.ToString();
            if (string.IsNullOrWhiteSpace(text)) { error = "AI 回傳空白文字"; return false; }
            return true;
        }

        /// <summary>把模型輸出的 JSON 文字轉成 AIResponse。容忍 ```json 程式碼框。</summary>
        public static bool TryParseResponse(string modelText, out AIResponse response, out string error)
        {
            response = null;
            error = null;
            var json = StripCodeFence(modelText);
            try
            {
                response = JsonConvert.DeserializeObject<AIResponse>(json);
            }
            catch (Exception e)
            {
                error = "AI 回傳的 JSON 無法解析：" + e.Message;
                return false;
            }
            if (response == null) { error = "AI 回傳空的 JSON"; return false; }
            if (response.actions == null) response.actions = new System.Collections.Generic.List<AIAction>();
            if (response.message == null) response.message = "";
            return true;
        }

        public static string StripCodeFence(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            s = s.Trim();
            if (s.StartsWith("```"))
            {
                int firstNewline = s.IndexOf('\n');
                if (firstNewline >= 0) s = s.Substring(firstNewline + 1);
                if (s.EndsWith("```")) s = s.Substring(0, s.Length - 3);
            }
            // 保險：只取第一個 { 到最後一個 }
            int a = s.IndexOf('{'), b = s.LastIndexOf('}');
            if (a >= 0 && b > a) s = s.Substring(a, b - a + 1);
            return s.Trim();
        }
    }
}
