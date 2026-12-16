using System;
using System.IO;
using UnityEngine;

namespace AnimalScanner.Media
{
    /// <summary>
    /// 從相簿選圖。
    /// - Unity Editor：開啟檔案選擇視窗(png/jpg)。
    /// - 手機：使用 yasirkula 的 NativeGallery 外掛(免費、MIT)。
    ///   安裝：Package Manager → Add package from git URL →
    ///   https://github.com/yasirkula/UnityNativeGallery.git
    ///   安裝後到 Player Settings → Scripting Define Symbols 加上 ANIMALSCANNER_NATIVEGALLERY
    ///   (或使用選單 Animal Scanner → Enable NativeGallery Define)。
    /// 沒安裝時，手機上會提示改用拍照或範例圖片。
    /// </summary>
    public static class GalleryPicker
    {
        public static bool IsSupported
        {
            get
            {
#if UNITY_EDITOR || ANIMALSCANNER_NATIVEGALLERY
                return true;
#else
                return false;
#endif
            }
        }

        /// <param name="onPicked">選到的圖片(可讀取)，取消或失敗時為 null 並附上原因。</param>
        public static void Pick(int maxSize, Action<Texture2D, string> onPicked)
        {
#if UNITY_EDITOR
            var path = UnityEditor.EditorUtility.OpenFilePanel("選擇動物照片", "", "png,jpg,jpeg");
            if (string.IsNullOrEmpty(path)) { onPicked(null, null); return; }
            try
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!tex.LoadImage(File.ReadAllBytes(path))) { onPicked(null, "無法讀取圖片"); return; }
                var scaled = ImageUtils.ScaleToFit(tex, maxSize);
                if (scaled != tex) UnityEngine.Object.Destroy(tex);
                onPicked(scaled, null);
            }
            catch (Exception e) { onPicked(null, "讀取圖片失敗：" + e.Message); }
#elif ANIMALSCANNER_NATIVEGALLERY
            NativeGallery.GetImageFromGallery(path =>
            {
                if (string.IsNullOrEmpty(path)) { onPicked(null, null); return; }
                // markTextureNonReadable = false，才能讀取像素轉成 JPEG
                var tex = NativeGallery.LoadImageAtPath(path, maxSize, false, false);
                if (tex == null) { onPicked(null, "無法讀取圖片"); return; }
                onPicked(tex, null);
            }, "選擇動物照片", "image/*");
#else
            onPicked(null, "相簿功能需要安裝 NativeGallery 外掛(見 README)，目前請先用拍照或範例圖片。");
#endif
        }
    }
}
