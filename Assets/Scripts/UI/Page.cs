using AnimalScanner.Core;
using UnityEngine;

namespace AnimalScanner.UI
{
    /// <summary>所有分頁的基底。Build 時用 UIFactory 建出版面；切換分頁時會呼叫 OnShow / OnHide。</summary>
    public abstract class Page : MonoBehaviour
    {
        protected App App { get; private set; }
        public RectTransform Root => (RectTransform)transform;

        public abstract string Title { get; }

        public void Init(App app)
        {
            App = app;
            Build();
        }

        protected abstract void Build();
        /// <summary>
        /// 只在頁面顯示中才跑的 UI 協程(捲動等)。頁面被切走時直接略過，避免
        /// 「Coroutine couldn't be started because the game object is inactive」錯誤。
        /// AI 請求請改用 App.StartCoroutine，切換分頁也不會被中斷。
        /// </summary>
        protected void RunWhileVisible(System.Collections.IEnumerator routine)
        {
            if (isActiveAndEnabled) StartCoroutine(routine);
        }

        public virtual void OnShow() { }
        public virtual void OnHide() { }
    }
}
