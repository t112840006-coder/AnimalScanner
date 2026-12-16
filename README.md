# Animal Scanner 動物相機（G15）

AI 動物辨識 App：拍照或選照片 → Gemini 辨識動物並回傳基本資訊 → 追問食性、習性、棲息地 → 辨識過的動物自動存進個人圖鑑。另外有「猜動物」模式（AI 提問，使用者回答是／不是）。

畫面以**手機直式**設計（參考解析度 1080×1920，Canvas Scaler 設為 Scale With Screen Size，支援 safe area）。

---

## 版本與開啟步驟

- **Unity 6（6000.3.19f1，建議）**，也可以用 **Unity 2022.3 LTS**。
  - 用 2022.3 開啟時，請把 `Packages/manifest.json` 裡的 `"com.unity.ugui": "2.0.0"` 改成 `"1.0.0"`。
- 安裝 Android Build Support（或 iOS Build Support）模組。

1. Unity Hub → **Add** → **Add project from disk** → 選擇 `AnimalScanner` 資料夾。
2. 第一次開啟時會自動套用手機直式設定（公司 G15、Bundle ID `com.g15.animalscanner`、直式、IL2CPP/ARM64），並打開 `Assets/Scenes/Main.unity`。
   - 也可以手動執行選單 **Animal Scanner → Apply Mobile Portrait Settings**。
3. 在 Game 視窗選擇 1080×1920（或用 Device Simulator 選一支手機）。
4. 按 **Play**。沒有 API key 時會自動使用 **Mock 模式**，整個流程都能跑。
   - 在編輯器裡可以按「範例圖」或「相簿」（會開啟檔案選擇視窗）取得照片，有視訊鏡頭的話也可以按「拍照」。

### 接上 Gemini API

1. 選單 **Animal Scanner → Create gemini_config.json**（會從 `gemini_config.example.json` 複製一份）。
2. 在 `Assets/Resources/Secrets/gemini_config.json` 填入 `apiKey`（到 Google AI Studio 申請）。
3. 這個檔案已經寫在 `.gitignore` 裡，**不會進版控**。

```json
{
  "apiKey": "你的 KEY",
  "model": "gemini-3.8-flash",
  "useMock": false,
  "maxImageSize": 768,
  "minConfidenceToSave": 0.5
}
```

> `model` 預設是 `gemini-3.8-flash`（2026 年 12 月 Google 官方列出的穩定版 Flash 模型）。如果之後模型改名，只要改設定檔，不用改程式。
> 注意：API key 會跟著 App 一起打包，作業或展示用沒問題；正式上架要改成走自己的後端 proxy。

### 相簿選圖（手機上）

編輯器裡直接開檔案選擇視窗。手機上要用免費的 NativeGallery 外掛：

1. Package Manager → **Add package from git URL** → `https://github.com/yasirkula/UnityNativeGallery.git`
2. 選單 **Animal Scanner → Enable NativeGallery Define**

沒安裝這個外掛也能建置，只是手機上的「相簿」按鈕會提示改用拍照。

---

## 架構：AI 決定做什麼，Unity 決定怎麼做

Gemini 用 `responseSchema` 強制回傳結構化 JSON：

```json
{
  "message": "這是台灣黑熊！胸前有 V 字白斑…",
  "animal": { "id": "formosan_black_bear", "commonName": "台灣黑熊", "confidence": 0.88, "...": "..." },
  "actions": [
    { "type": "show_result_card", "animalId": "formosan_black_bear" },
    { "type": "add_to_collection", "animalId": "formosan_black_bear" },
    { "type": "show_suggestions", "suggestions": ["牠吃什麼？", "牠住在哪裡？"] }
  ]
}
```

`message` 顯示給使用者看，`actions` 給 Unity。每個 action 都要先通過 **ActionValidator**，再交給 **ActionExecutor** 執行。

| 模式 | 允許的 action |
|---|---|
| 辨識 Identify | `show_result_card`、`add_to_collection`、`show_suggestions` |
| 追問 FollowUp | `update_collection_entry`、`show_suggestions` |
| 猜動物 Guess | `ask_yes_no`、`make_guess`（一次只能一個） |

Validator 會擋下：不在白名單的 type、這個模式不允許的 type、animalId 跟目前動物對不上的、更新不允許的欄位（只能改 diet/habitat/behavior/funFact）、信心值低於設定門檻的存入、太長或空的參數、重複的 action，以及超過數量上限的 action。被擋下的 action 會印在 Console。
👉 在 Mock 模式追問時輸入「**測試**」，Mock 會故意夾帶兩個不合法的 action，可以直接示範 Validator 把它們擋下來。

---

## 專案結構

```
Assets/
  Scenes/Main.unity              只有 Main Camera + App 物件，UI 全部由程式產生
  Scripts/
    Core/      App.cs            進入點：建立服務、Canvas、底部導覽、分頁切換
               AppConfig.cs      讀取 Secrets/gemini_config.json，沒有 key 就用 Mock
               Compat.cs         讓 2022.3 / Unity 6 都能編譯
    AI/        IAnimalAI.cs      AI 介面（Identify / Ask / GuessStep）
               GeminiClient.cs   【程式 1+2】UnityWebRequest 呼叫 Gemini generateContent
               MockAnimalAI.cs   離線假 AI（資料在 Resources/MockData/mock_animals.json）
               PromptBuilder.cs  各模式的 system prompt 與 responseSchema
               AIResponseParser.cs 解析 API 回應 JSON
               AIModels.cs       AnimalInfo / AIAction / AIResponse
    Actions/   ActionTypes.cs    action 白名單與各模式允許清單
               ActionValidator.cs【程式 2】驗證 actions
               ActionExecutor.cs 【程式 2】執行 actions（IActionUI 由頁面實作）
    Collection/CollectionStore.cs【程式 2】個人圖鑑：本機 JSON + PNG 縮圖
    Media/     CameraCapture.cs  【程式 1】WebCamTexture 相機預覽與拍照（自動修正方向）
               GalleryPicker.cs  【程式 1】相簿選圖（編輯器 / NativeGallery）
               ImageUtils.cs     縮圖、轉 base64 JPEG、旋轉
    UI/        UITheme.cs        顏色、字級、尺寸（美術改這裡）
               UIFactory.cs      程式產生 uGUI 元件的工具
               SafeArea.cs、Overlays.cs（Loading / Toast）、Page.cs
               Pages/IdentifyPage.cs   辨識頁：照片、結果卡、追問聊天
               Pages/CollectionPage.cs 圖鑑列表（3 欄格狀）
               Pages/AnimalDetailPage.cs 圖鑑詳情（繼續追問、刪除）
               Pages/GuessPage.cs      猜動物
  Editor/ProjectSetup.cs         「Animal Scanner」選單：套用設定、重建場景、建立設定檔…
  Resources/
    Secrets/gemini_config.example.json
    MockData/mock_animals.json   10 種動物的假資料與猜動物用的特徵
    UI/                          美術替換用（見 UI/README.md）
  Prefabs/                       目前 UI 由程式產生（見 Prefabs/README.md）
```

圖鑑存在 `Application.persistentDataPath/collection/`（`collection.json` + `thumbs/*.png`），可以用選單 **Animal Scanner → Open Save Data Folder** 打開，或用 **Clear Collection Data** 清空。

## 給美術同學

- 顏色、字級、圓角、按鈕高度都在 `Assets/Scripts/UI/UITheme.cs`。
- 圖示、字型、圓角底圖放到 `Assets/Resources/UI/` 就會自動套用，不用改程式（見 `Resources/UI/README.md`）。

## 已知限制

- 相簿選圖在手機上需要安裝 NativeGallery（見上方說明）。
- 範例圖只是色塊，用來在沒有相機時測試流程；接上真的 Gemini 時，它可能會回答「沒有動物」。
