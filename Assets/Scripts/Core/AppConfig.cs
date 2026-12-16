using System;
using Newtonsoft.Json;
using UnityEngine;

namespace AnimalScanner.Core
{
    /// <summary>
    /// 從 Resources/Secrets/gemini_config.json 讀取設定。
    /// 這個檔案在 .gitignore 裡，不會進版控；請複製 gemini_config.example.json 改名後填入自己的 API key。
    /// 找不到檔案或 apiKey 為空時，自動使用 Mock 模式。
    /// </summary>
    [Serializable]
    public class AppConfig
    {
        public const string ResourcePath = "Secrets/gemini_config";

        public string apiKey = "";
        // 2026/12 實測(同一張狗照片)：gemini-3.8-flash 約 33 秒；gemini-3.6-flash + minimal 約 7 秒；
        // gemini-3.5-flash-lite 約 2~4 秒。預設用 flash-lite；想要更好的品質可改成 gemini-3.6-flash(thinkingLevel 填 minimal)。
        public string model = "gemini-3.5-flash-lite";
        public string apiBaseUrl = "https://generativelanguage.googleapis.com/v1beta";
        public bool useMock = false;
        public string language = "zh-TW";
        public float temperature = 0.4f;
        public string thinkingLevel = "";      // Gemini 思考層級：minimal / low / medium / high(依模型支援)，空字串 = 模型預設
        public int maxOutputTokens = 1024;      // 輸出上限，防止模型重複迴圈時一直寫下去
        public int timeoutSeconds = 60;
        public int maxImageSize = 512;          // 上傳前縮圖的最長邊(像素)，越小越快越省 token
        public float minConfidenceToSave = 0.5f; // 信心低於此值時，add_to_collection 會被擋下

        [JsonIgnore] public bool HasKey => !string.IsNullOrWhiteSpace(apiKey) && !apiKey.StartsWith("YOUR_");
        [JsonIgnore] public bool ShouldUseMock => useMock || !HasKey;
        [JsonIgnore] public bool LoadedFromFile { get; private set; }

        public static AppConfig Load()
        {
            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null)
            {
                Debug.Log("[AppConfig] 找不到 Resources/" + ResourcePath + ".json，使用 Mock 模式。");
                return new AppConfig { useMock = true };
            }
            try
            {
                var cfg = JsonConvert.DeserializeObject<AppConfig>(asset.text) ?? new AppConfig();
                cfg.LoadedFromFile = true;
                return cfg;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AppConfig] 設定檔格式錯誤，改用 Mock 模式：" + e.Message);
                return new AppConfig { useMock = true };
            }
        }
    }
}
