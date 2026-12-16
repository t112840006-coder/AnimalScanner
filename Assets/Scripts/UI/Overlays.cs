using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalScanner.UI
{
    /// <summary>「AI 思考中…」遮罩，顯示時擋住所有點擊。</summary>
    public class LoadingOverlay : MonoBehaviour
    {
        Text _label;
        float _t;
        string _baseText = "AI 思考中";

        public static LoadingOverlay Create(Transform parent)
        {
            var bg = UIFactory.Panel("LoadingOverlay", parent, UITheme.Overlay);
            bg.rectTransform.Stretch();
            var box = UIFactory.Panel("Box", bg.transform, UITheme.Surface, true);
            box.rectTransform.anchorMin = box.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            box.rectTransform.sizeDelta = new Vector2(600, 400);
            var o = bg.gameObject.AddComponent<LoadingOverlay>();

            // 轉圈圖示
            o._spinner = UIFactory.Panel("Spinner", box.transform, UITheme.Primary);
            o._spinner.sprite = UITheme.Spinner;
            o._spinner.raycastTarget = false;
            var srt = o._spinner.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 1);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.sizeDelta = new Vector2(112, 112);
            srt.anchoredPosition = new Vector2(0, -116);

            o._label = UIFactory.Label(box.transform, "", UITheme.FontH2, UITheme.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            o._label.rectTransform.Stretch(24, 200, 24, 110);
            var sub = UIFactory.Label(box.transform, "通常只要幾秒鐘", UITheme.FontCaption, UITheme.TextSub, TextAnchor.MiddleCenter);
            sub.rectTransform.Stretch(24, 290, 24, 40);
            bg.gameObject.SetActive(false);
            return o;
        }

        Image _spinner;

        public void Show(string text = "AI 思考中")
        {
            _baseText = text;
            _t = 0;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            int dots = (int)(_t * 3) % 4;
            // 補空白讓文字寬度固定，點點跳動時不會左右晃
            _label.text = _baseText + new string('.', dots) + new string(' ', 3 - System.Math.Min(3, dots));
            _spinner.rectTransform.localEulerAngles = new Vector3(0, 0, -_t * 360f);
        }
    }

    /// <summary>畫面下方的短暫提示。</summary>
    public class Toast : MonoBehaviour
    {
        Text _label;
        CanvasGroup _group;
        Coroutine _co;

        public static Toast Create(Transform parent)
        {
            var bg = UIFactory.Panel("Toast", parent, new Color(0.13f, 0.19f, 0.16f, 0.92f), true);
            var rt = bg.rectTransform;
            rt.anchorMin = new Vector2(0.08f, 0);
            rt.anchorMax = new Vector2(0.92f, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.anchoredPosition = new Vector2(0, UITheme.NavHeight + 40);
            rt.sizeDelta = new Vector2(0, 0);
            bg.raycastTarget = false;
            var fitter = bg.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            UIFactory.VLayout(bg.gameObject, 0, 40, 28, 40, 28);
            var t = bg.gameObject.AddComponent<Toast>();
            t._label = UIFactory.Label(bg.transform, "", UITheme.FontSmall, Color.white, TextAnchor.MiddleCenter);
            t._group = bg.gameObject.AddComponent<CanvasGroup>();
            t._group.blocksRaycasts = false;
            bg.gameObject.SetActive(false);
            return t;
        }

        public void Show(string msg, float seconds = 2.5f)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            _label.text = msg;
            if (_co != null) StopCoroutine(_co);
            _co = StartCoroutine(Run(seconds));
        }

        IEnumerator Run(float seconds)
        {
            _group.alpha = 1;
            yield return new WaitForSecondsRealtime(seconds);
            for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                _group.alpha = 1 - t / 0.3f;
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
