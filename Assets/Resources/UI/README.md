# 美術替換說明

UI 由程式產生(`Assets/Scripts/UI`)，顏色與字級集中在 `UITheme.cs`。
把下列檔案放到 `Assets/Resources/UI/`，並在 Inspector 把 Texture Type 設為 **Sprite (2D and UI)**，App 會自動改用：

| 檔案 | 用途 |
|---|---|
| `Rounded.png` | 所有卡片與按鈕的圓角底圖(請設定 Sprite Border 做 9-slice) |
| `Circle.png` | 圓形底圖 |
| `Font.ttf` / `Font.otf` | 全 App 字型(建議 Noto Sans TC，檔名改成 Font) |
| `Icons/nav_identify.png` | 底部導覽「辨識」圖示 |
| `Icons/nav_collection.png` | 底部導覽「圖鑑」圖示 |
| `Icons/nav_guess.png` | 底部導覽「猜動物」圖示 |

圖示建議 128x128 白色透明底 PNG(程式會自動上色)。
