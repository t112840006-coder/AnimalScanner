using UnityEngine;

namespace AnimalScanner.Core
{
    /// <summary>讓同一份程式在 Unity 2022.3 與 Unity 6 都能編譯、不出現過時 API 警告。</summary>
    public static class Compat
    {
        public static T FindAny<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindFirstObjectByType<T>();
#else
            return Object.FindObjectOfType<T>();
#endif
        }
    }
}
