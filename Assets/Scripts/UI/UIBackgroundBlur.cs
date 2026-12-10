using UnityEngine;
using UnityEngine.UI;

namespace Indigo.UI
{
    [RequireComponent(typeof(RawImage))]
    public class UIBackgroundBlur : MonoBehaviour
    {
        public Color tint = new Color(0.62f, 0.55f, 0.50f, 1f); // warm, darkened

        RawImage _image;
        RenderTexture _rt;

        void Awake() { _image = GetComponent<RawImage>(); }

        /// <summary>Full-screen blur behind everything else in <paramref name="parent"/>; call Capture() when the modal opens.</summary>
        public static UIBackgroundBlur Create(Transform parent)
        {
            var go = new GameObject("Blur", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            go.transform.SetParent(parent, false);
            go.transform.SetAsFirstSibling();
            UIFactory.StretchToParent((RectTransform)go.transform);
            return go.AddComponent<UIBackgroundBlur>();
        }

        public void Capture()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                _image.texture = null;
                _image.color = new Color(0.08f, 0.09f, 0.11f, 1f);
                return;
            }

            // Render at half size, then halve with bilinear blits: each step averages 2x2, so the result is a
            // soft blur instead of the blocky mosaic a single tiny render gives.
            int w = Mathf.Max(64, Screen.width / 2);
            int h = Mathf.Max(64, Screen.height / 2);
            var full = RenderTexture.GetTemporary(w, h, 16);
            var prev = cam.targetTexture;
            cam.targetTexture = full;
            cam.Render();
            cam.targetTexture = prev;

            var src = full;
            for (int i = 0; i < 3; i++)
            {
                var dst = RenderTexture.GetTemporary(Mathf.Max(16, src.width / 2), Mathf.Max(16, src.height / 2), 0);
                dst.filterMode = FilterMode.Bilinear;
                Graphics.Blit(src, dst);
                RenderTexture.ReleaseTemporary(src);
                src = dst;
            }

            if (_rt == null || _rt.width != src.width || _rt.height != src.height)
            {
                if (_rt != null) _rt.Release();
                _rt = new RenderTexture(src.width, src.height, 0) { filterMode = FilterMode.Bilinear };
            }
            Graphics.Blit(src, _rt);
            RenderTexture.ReleaseTemporary(src);

            _image.texture = _rt;
            _image.color   = tint;
        }

        void OnDestroy()
        {
            if (_rt != null) _rt.Release();
        }
    }
}
