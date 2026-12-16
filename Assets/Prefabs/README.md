# Prefabs

目前所有畫面由 `UIFactory` 在執行時用程式產生，所以這裡暫時沒有 prefab。
如果美術想改用 prefab 做版面，建議做法：

1. 在 Play 模式下，從 Hierarchy 把 `App/Canvas` 底下想要的物件(例如 `IdentifyPage`)拖到這個資料夾存成 prefab 做參考。
2. 在對應的 Page 類別 `Build()` 裡改成 `Instantiate(Resources.Load<GameObject>("..."))`，再用 `transform.Find` 取得按鈕綁定事件。
