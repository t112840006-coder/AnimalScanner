using System;
using UnityEngine;

namespace AnimalScanner.Media
{
    /// <summary>圖片工具：縮放、裁切、旋轉、轉 base64。</summary>
    public static class ImageUtils
    {
        /// <summary>縮到最長邊不超過 maxSize，編成 JPEG 再轉 base64(給 Gemini inlineData 用)。</summary>
        public static string ToBase64Jpeg(Texture2D src, int maxSize, int quality = 85)
        {
            if (src == null) throw new ArgumentNullException(nameof(src));
            var scaled = ScaleToFit(src, maxSize);
            try
            {
                var jpg = scaled.EncodeToJPG(quality);
                return Convert.ToBase64String(jpg);
            }
            finally
            {
                if (scaled != src) UnityEngine.Object.Destroy(scaled);
            }
        }

        /// <summary>等比例縮到最長邊 maxSize。若原本就夠小則回傳原圖(同一個物件)。</summary>
        public static Texture2D ScaleToFit(Texture2D src, int maxSize)
        {
            int w = src.width, h = src.height;
            float s = Mathf.Min(1f, (float)maxSize / Mathf.Max(w, h));
            if (s >= 1f && src.isReadable && src.format == TextureFormat.RGBA32) return src;
            return Resize(src, Mathf.Max(1, Mathf.RoundToInt(w * s)), Mathf.Max(1, Mathf.RoundToInt(h * s)));
        }

        /// <summary>用 GPU Blit 縮放(也能處理不可讀取的貼圖)。</summary>
        public static Texture2D Resize(Texture src, int width, int height)
        {
            var rt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return tex;
        }

        /// <summary>中央裁成正方形再縮成 size x size，作為圖鑑縮圖。</summary>
        public static Texture2D MakeSquareThumbnail(Texture2D src, int size)
        {
            int side = Mathf.Min(src.width, src.height);
            var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            var scale = new Vector2((float)side / src.width, (float)side / src.height);
            var offset = new Vector2((1f - scale.x) * 0.5f, (1f - scale.y) * 0.5f);
            Graphics.Blit(src, rt, scale, offset);
            RenderTexture.active = rt;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return tex;
        }

        /// <summary>把像素陣列順時針旋轉 angle (0/90/180/270)。用於修正 WebCamTexture 的方向。</summary>
        public static Color32[] Rotate(Color32[] px, int w, int h, int angle, out int newW, out int newH)
        {
            angle = ((angle % 360) + 360) % 360;
            newW = w; newH = h;
            if (angle == 0) return px;
            var dst = new Color32[px.Length];
            if (angle == 180)
            {
                for (int i = 0; i < px.Length; i++) dst[px.Length - 1 - i] = px[i];
                return dst;
            }
            newW = h; newH = w;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int nx, ny;
                if (angle == 90) { nx = y; ny = w - 1 - x; }      // 順時針 90
                else { nx = h - 1 - y; ny = x; }                  // 270
                dst[ny * newW + nx] = px[y * w + x];
            }
            return dst;
        }

        public static Color32[] FlipVertical(Color32[] px, int w, int h)
        {
            var dst = new Color32[px.Length];
            for (int y = 0; y < h; y++) Array.Copy(px, y * w, dst, (h - 1 - y) * w, w);
            return dst;
        }

        /// <summary>
        /// 讓 RawImage 以「填滿並裁切」(envelope) 的方式放進父物件(父物件需有 RectMask2D)。
        /// rotated90 = 畫面會再旋轉 90/270 度(相機預覽用)。
        /// </summary>
        public static void EnvelopeFit(RectTransform rt, int texW, int texH, bool rotated90 = false)
        {
            var parent = rt.parent as RectTransform;
            if (parent == null || texW <= 0 || texH <= 0) return;
            float pw = parent.rect.width, ph = parent.rect.height;
            float dispW = rotated90 ? texH : texW;
            float dispH = rotated90 ? texW : texH;
            float s = Mathf.Max(pw / dispW, ph / dispH);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(texW * s, texH * s); // 未旋轉前的尺寸
        }

        /// <summary>產生一張示範用的圖片(沒有相機時也能跑流程)。seed 不同會得到不同顏色 → Mock 會辨識成不同動物。</summary>
        public static Texture2D MakeSampleImage(int seed, int size = 512)
        {
            var rnd = new System.Random(seed);
            Color a = Color.HSVToRGB((float)rnd.NextDouble(), 0.5f, 0.9f);
            Color b = Color.HSVToRGB((float)rnd.NextDouble(), 0.6f, 0.5f);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];
            var c = new Vector2(size * (0.3f + 0.4f * (float)rnd.NextDouble()), size * 0.5f);
            float r = size * 0.25f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Color col = Color.Lerp(a, b, (float)y / size);
                if (Vector2.Distance(new Vector2(x, y), c) < r) col = Color.Lerp(col, Color.white, 0.35f);
                px[y * size + x] = col;
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
