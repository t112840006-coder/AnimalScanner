using System.Collections.Generic;
using AnimalScanner.AI;

namespace AnimalScanner.Actions
{
    /// <summary>所有 Unity 認得的 action type(白名單)。新增功能時在這裡加，並更新 Validator 與 Executor。</summary>
    public static class ActionTypes
    {
        public const string ShowResultCard = "show_result_card";
        public const string AddToCollection = "add_to_collection";
        public const string UpdateCollectionEntry = "update_collection_entry";
        public const string ShowSuggestions = "show_suggestions";
        public const string AskYesNo = "ask_yes_no";
        public const string MakeGuess = "make_guess";

        public static readonly string[] All =
        {
            ShowResultCard, AddToCollection, UpdateCollectionEntry, ShowSuggestions, AskYesNo, MakeGuess
        };

        /// <summary>各模式允許的 action。不在清單內的一律擋下。</summary>
        public static readonly Dictionary<AIMode, HashSet<string>> AllowedByMode = new Dictionary<AIMode, HashSet<string>>
        {
            { AIMode.Identify, new HashSet<string> { ShowResultCard, AddToCollection, ShowSuggestions } },
            { AIMode.FollowUp, new HashSet<string> { UpdateCollectionEntry, ShowSuggestions } },
            { AIMode.Guess,    new HashSet<string> { AskYesNo, MakeGuess } },
        };

        /// <summary>update_collection_entry 可以修改的欄位。</summary>
        public static readonly HashSet<string> UpdatableFields = new HashSet<string> { "diet", "habitat", "behavior", "funFact" };
    }
}
