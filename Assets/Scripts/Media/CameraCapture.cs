using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace AnimalScanner.Media
{
    /// <summary>
    /// 用 WebCamTexture 做 App 內相機：預覽 + 拍照。Android / iOS / Editor(電腦視訊鏡頭)都可用。
    /// 預覽會自動修正手機鏡頭的旋轉與鏡像。
    /// </summary>
    public class CameraCapture : MonoBehaviour
    {
        WebCamTexture _cam;
        RawImage _preview;

        public bool IsRunning => _cam != null && _cam.isPlaying;

        public static bool HasCamera => WebCamTexture.devices != null && WebCamTexture.devices.Length > 0;

        /// <summary>要求權限並開始預覽。onResult(true) 代表成功。</summary>
        public IEnumerator Begin(RawImage preview, Action<bool, string> onResult)
        {
            _preview = preview;

#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                Permission.RequestUserPermission(Permission.Camera);
                float t = 0f;
                // 等使用者回應權限對話框
                while (!Permission.HasUserAuthorizedPermission(Permission.Camera) && t < 15f)
                {
                    t += Time.unscaledDeltaTime;
                    yield return null;
                }
                if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
                {
                    onResult(false, "沒有相機權限，請到系統設定開啟。");
                    yield break;
                }
            }
#else
            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
                yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
            {
                onResult(false, "沒有相機權限，請到系統設定開啟。");
                yield break;
            }
#endif
            if (!HasCamera) { onResult(false, "找不到相機裝置。"); yield break; }

            // 優先使用後鏡頭
            string deviceName = WebCamTexture.devices[0].name;
            foreach (var d in WebCamTexture.devices)
                if (!d.isFrontFacing) { deviceName = d.name; break; }

            _cam = new WebCamTexture(deviceName, 1280, 720, 30);
            _cam.Play();

            // 等第一個畫面(有些裝置 width 一開始是 16)
            float wait = 0f;
            while (_cam.width <= 16 && wait < 5f) { wait += Time.unscaledDeltaTime; yield return null; }
            if (_cam.width <= 16) { Stop(); onResult(false, "相機啟動失敗。"); yield break; }

            _preview.texture = _cam;
            onResult(true, null);
        }

        void Update()
        {
            if (!IsRunning || _preview == null) return;
            int angle = _cam.videoRotationAngle;
            _preview.rectTransform.localEulerAngles = new Vector3(0, 0, -angle);
            _preview.uvRect = _cam.videoVerticallyMirrored ? new Rect(0, 1, 1, -1) : new Rect(0, 0, 1, 1);
            ImageUtils.EnvelopeFit(_preview.rectTransform, _cam.width, _cam.height, angle == 90 || angle == 270);
        }

        /// <summary>拍下目前畫面，回傳已修正方向的 Texture2D(可讀取)。</summary>
        public Texture2D Capture()
        {
            if (!IsRunning) return null;
            int w = _cam.width, h = _cam.height;
            var px = _cam.GetPixels32();
            if (_cam.videoVerticallyMirrored) px = ImageUtils.FlipVertical(px, w, h);
            px = ImageUtils.Rotate(px, w, h, _cam.videoRotationAngle, out int nw, out int nh);
            var tex = new Texture2D(nw, nh, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public void Stop()
        {
            if (_cam != null)
            {
                if (_cam.isPlaying) _cam.Stop();
                Destroy(_cam);
                _cam = null;
            }
            if (_preview != null)
            {
                _preview.rectTransform.localEulerAngles = Vector3.zero;
                _preview.uvRect = new Rect(0, 0, 1, 1);
            }
        }

        void OnDisable() => Stop();
    }
}
