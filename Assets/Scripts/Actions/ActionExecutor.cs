using System.Collections.Generic;
using AnimalScanner.AI;
using AnimalScanner.Collection;
using UnityEngine;

namespace AnimalScanner.Actions
{
    /// <summary>
    /// UI 端實作這個介面，Executor 只負責「呼叫哪個功能」，畫面怎麼呈現由頁面決定。
    /// 美術或 UI 同學改版時只要維持這些方法即可。
    /// </summary>
    public interface IActionUI
    {
        void ShowResultCard(AnimalInfo animal, bool savedToCollection, bool isNewEntry);
        void ShowSuggestions(IReadOnlyList<string> suggestions);
        void OnCollectionEntryUpdated(string animalId, string field, string value);
        void AskYesNo(string question);
        void ShowGuess(string guess);
    }

    /// <summary>執行已經通過 ActionValidator 的 action。</summary>
    public class ActionExecutor
    {
        readonly CollectionStore _store;

        public ActionExecutor(CollectionStore store) { _store = store; }

        public void Execute(IReadOnlyList<AIAction> actions, ActionContext ctx, IActionUI ui)
        {
            if (actions == null) return;

            // add_to_collection 先做，結果卡才能顯示「已存入圖鑑 / 新發現」
            bool saved = false, isNew = false;
            foreach (var a in actions)
            {
                if (a.type != ActionTypes.AddToCollection) continue;
                isNew = _store.AddOrUpdate(ctx.responseAnimal, ctx.photo);
                saved = true;
            }

            foreach (var a in actions)
            {
                switch (a.type)
                {
                    case ActionTypes.ShowResultCard:
                        ui.ShowResultCard(ctx.responseAnimal, saved, isNew);
                        break;
                    case ActionTypes.AddToCollection:
                        break; // 已處理
                    case ActionTypes.UpdateCollectionEntry:
                        if (_store.UpdateField(a.animalId, a.field, a.value))
                            ui.OnCollectionEntryUpdated(a.animalId, a.field, a.value);
                        break;
                    case ActionTypes.ShowSuggestions:
                        ui.ShowSuggestions(a.suggestions);
                        break;
                    case ActionTypes.AskYesNo:
                        ui.AskYesNo(a.question);
                        break;
                    case ActionTypes.MakeGuess:
                        ui.ShowGuess(a.guess);
                        break;
                    default:
                        Debug.LogWarning("[ActionExecutor] 未處理的 action：" + a.type);
                        break;
                }
            }
        }
    }
}
