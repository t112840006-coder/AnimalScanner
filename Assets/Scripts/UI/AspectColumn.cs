using UnityEngine;
using UnityEngine.UI;

namespace AnimalScanner.UI
{
    /// <summary>
    /// 讓整個 App 維持「手機直式」的欄寬：
    /// 直式手機 → 撐滿整個寬度；橫式螢幕(例如編輯器 16:9) → 置中一條 9:16 的欄位，兩側留白。
    /// 同時切換 CanvasScaler：橫式時以高度為準，字和按鈕才不會被壓扁變小。
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class AspectColumn : MonoBehaviour
    {
        public CanvasScaler scaler;
        public Image outerBackground;   // 欄位外的底色(橫式時才看得到)
        public float maxAspect = 9f / 16f; // 欄位最寬 = 高 × 9/16

        RectTransform _rt;
        float _lastW = -1, _lastH = -1;

        void Awake() => _rt = (RectTransform)transform;

        void LateUpdate()
        {
            bool landscape = Screen.width > Screen.height;
            if (scaler != null) scaler.matchWidthOrHeight = landscape ? 1f : 0.5f;

            var parent = (RectTransform)_rt.parent;
            float pw = parent.rect.width, ph = parent.rect.height;
            if (Mathf.Approximately(pw, _lastW) && Mathf.Approximately(ph, _lastH)) return;
            _lastW = pw; _lastH = ph;

            float w = Mathf.Min(pw, ph * maxAspect);
            _rt.anchorMin = new Vector2(0.5f, 0f);
            _rt.anchorMax = new Vector2(0.5f, 1f);
            _rt.pivot = new Vector2(0.5f, 0.5f);
            _rt.sizeDelta = new Vector2(w, 0f);
            _rt.anchoredPosition = Vector2.zero;

            if (outerBackground != null)
                outerBackground.color = w < pw - 1f ? UITheme.OutsideBg : UITheme.Background;
        }
    }
}
