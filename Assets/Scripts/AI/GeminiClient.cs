using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using AnimalScanner.Core;
using AnimalScanner.Media;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace AnimalScanner.AI
{
    /// <summary>
    /// 呼叫 Gemini API (REST generateContent) 的用戶端，使用 UnityWebRequest。
    /// 文件：https://ai.google.dev/api/generate-content
    /// 注意：API key 會被打包進 App，正式上架請改走自己的後端 proxy。
    /// </summary>
    public class GeminiClient : IAnimalAI
    {
        readonly AppConfig _config;
        const int MaxHistoryTurns = 10;

        public GeminiClient(AppConfig config) { _config = config; }

        public string DisplayName => "Gemini (" + _config.model + ")";

        string Endpoint => $"{_config.apiBaseUrl.TrimEnd('/')}/models/{_config.model}:generateContent";

        // ---------------- 程式 1：辨識 ----------------
        public IEnumerator Identify(Texture2D photo, Action<AIResult> onDone)
        {
            string b64;
            try { b64 = ImageUtils.ToBase64Jpeg(photo, _config.maxImageSize, 85); }
            catch (Exception e) { onDone(AIResult.Fail("圖片處理失敗：" + e.Message)); yield break; }

            var parts = new JArray
            {
                new JObject { ["text"] = PromptBuilder.IdentifyUserText() },
                new JObject { ["inlineData"] = new JObject { ["mimeType"] = "image/jpeg", ["data"] = b64 } }
            };
            var contents = new JArray { new JObject { ["role"] = "user", ["parts"] = parts } };
            yield return Send(AIMode.Identify, contents, onDone);
        }

        // ---------------- 程式 2：追問 ----------------
        public IEnumerator Ask(AnimalInfo context, IReadOnlyList<ChatTurn> history, string question, Action<AIResult> onDone)
        {
            var contents = new JArray
            {
                UserContent(PromptBuilder.FollowUpContext(context)),
                ModelContent("{\"message\":\"好的，我會針對這隻動物回答。\",\"animal\":null,\"actions\":[]}")
            };
            if (history != null)
            {
                int start = Math.Max(0, history.Count - MaxHistoryTurns);
                for (int i = start; i < history.Count; i++)
                    contents.Add(history[i].fromUser ? UserContent(history[i].text) : ModelContent(history[i].text));
            }
            contents.Add(UserContent(question));
            yield return Send(AIMode.FollowUp, contents, onDone);
        }

        // ---------------- 延伸：猜動物 ----------------
        public IEnumerator GuessStep(IReadOnlyList<GuessTurn> history, Action<AIResult> onDone)
        {
            var contents = new JArray { UserContent(PromptBuilder.GuessUserText(history)) };
            yield return Send(AIMode.Guess, contents, onDone);
        }

        // ---------------- 共用 ----------------
        static JObject UserContent(string text) =>
            new JObject { ["role"] = "user", ["parts"] = new JArray { new JObject { ["text"] = text } } };

        static JObject ModelContent(string text) =>
            new JObject { ["role"] = "model", ["parts"] = new JArray { new JObject { ["text"] = text } } };

        IEnumerator Send(AIMode mode, JArray contents, Action<AIResult> onDone)
        {
            var body = new JObject
            {
                ["systemInstruction"] = new JObject
                {
                    ["parts"] = new JArray { new JObject { ["text"] = PromptBuilder.SystemPrompt(mode) } }
                },
                ["contents"] = contents,
                ["generationConfig"] = new JObject
                {
                    ["temperature"] = _config.temperature,
                    ["responseMimeType"] = "application/json",
                    ["responseSchema"] = PromptBuilder.ResponseSchema()
                }
            };
            // 思考層級：low 回得比較快(gemini-3.8-flash 最低就是 low)；留空則用模型預設
            if (_config.maxOutputTokens > 0)
                ((JObject)body["generationConfig"])["maxOutputTokens"] = _config.maxOutputTokens;
            if (!string.IsNullOrWhiteSpace(_config.thinkingLevel))
                ((JObject)body["generationConfig"])["thinkingConfig"] = new JObject { ["thinkingLevel"] = _config.thinkingLevel };

            var bytes = Encoding.UTF8.GetBytes(body.ToString(Newtonsoft.Json.Formatting.None));
            using (var req = new UnityWebRequest(Endpoint, UnityWebRequest.kHttpVerbPOST))
            {
                req.uploadHandler = new UploadHandlerRaw(bytes);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("x-goog-api-key", _config.apiKey);
                req.timeout = _config.timeoutSeconds;

                yield return req.SendWebRequest();

                var raw = req.downloadHandler != null ? req.downloadHandler.text : null;
                if (req.result != UnityWebRequest.Result.Success)
                {
                    // 4xx/5xx 時 Gemini 仍會回傳 {"error":{...}}，盡量顯示可讀訊息
                    string detail = req.error;
                    if (!string.IsNullOrEmpty(raw) && AIResponseParser.TryExtractText(raw, out _, out var apiErr) == false && apiErr != null)
                        detail = apiErr;
                    Debug.LogWarning($"[Gemini] {mode} 失敗 ({req.responseCode})：{detail}\n{raw}");
                    onDone(AIResult.Fail(FriendlyError(req.responseCode, detail), raw));
                    yield break;
                }

                if (!AIResponseParser.TryExtractText(raw, out var text, out var err))
                {
                    onDone(AIResult.Fail(err, raw));
                    yield break;
                }
                if (!AIResponseParser.TryParseResponse(text, out var response, out err))
                {
                    onDone(AIResult.Fail(err, text));
                    yield break;
                }
                Debug.Log($"[Gemini] {mode} 回應：{text}");
                onDone(AIResult.Success(response, text));
            }
        }

        static string FriendlyError(long code, string detail)
        {
            switch (code)
            {
                case 0:
                    return detail != null && detail.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0
                        ? "AI 回應逾時，請再試一次(可在 gemini_config.json 調高 timeoutSeconds)。"
                        : "無法連線，請檢查網路。(" + detail + ")";
                case 400: return "請求格式錯誤：" + detail;
                case 401:
                case 403: return "API key 無效或沒有權限，請檢查 gemini_config.json。";
                case 404: return "找不到模型，請檢查 gemini_config.json 的 model 名稱。";
                case 429: return "呼叫太頻繁或額度已用完，請稍後再試。";
                default: return code >= 500 ? "Gemini 伺服器忙碌，請稍後再試。" : detail;
            }
        }
    }
}
