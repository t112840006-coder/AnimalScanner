using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AnimalScanner.AI
{
    /// <summary>
    /// AI 後端介面。GeminiClient 呼叫真正的 Gemini API；MockAnimalAI 在沒有 API key 時用假資料跑通流程。
    /// 所有方法都是 coroutine，結束時呼叫 onDone。
    /// </summary>
    public interface IAnimalAI
    {
        string DisplayName { get; }

        /// <summary>程式 1：辨識照片中的動物。</summary>
        IEnumerator Identify(Texture2D photo, Action<AIResult> onDone);

        /// <summary>程式 2：針對目前的動物追問(帶入動物上下文與對話紀錄)。</summary>
        IEnumerator Ask(AnimalInfo context, IReadOnlyList<ChatTurn> history, string question, Action<AIResult> onDone);

        /// <summary>延伸：猜動物模式的下一步(AI 提問或猜測)。</summary>
        IEnumerator GuessStep(IReadOnlyList<GuessTurn> history, Action<AIResult> onDone);
    }
}
