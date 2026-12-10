using UnityEngine;

namespace Indigo.UI
{
    /// <summary>
    /// Lives on a panel whose drop shadow is a sibling (it must render behind the panel), and keeps that shadow
    /// shown, hidden and sized together with the panel. Without it a hidden card leaves its shadow on screen.
    /// </summary>
    [DisallowMultipleComponent]
    public class UIShadowLink : MonoBehaviour
    {
        public GameObject shadow;
        public Vector2 offset;
        public float expand;

        RectTransform _rt, _srt;

        void Awake() { _rt = (RectTransform)transform; }

        void OnEnable()  { if (shadow != null) shadow.SetActive(true); }
        void OnDisable() { if (shadow != null) shadow.SetActive(false); }
        void OnDestroy() { if (shadow != null) Destroy(shadow); }

        void LateUpdate()
        {
            if (shadow == null || _rt.anchorMin != _rt.anchorMax) return;
            if (_srt == null) _srt = (RectTransform)shadow.transform;
            // Cards that grow with their content (ContentSizeFitter) and punch-scale animations stay matched.
            _srt.anchorMin = _rt.anchorMin;
            _srt.anchorMax = _rt.anchorMax;
            _srt.pivot = _rt.pivot;
            _srt.sizeDelta = _rt.rect.size + new Vector2(expand, expand);
            // the extra size grows away from the pivot: shift by half of it so the shadow stays centred on the card
            _srt.anchoredPosition = _rt.anchoredPosition + offset + (_rt.pivot - new Vector2(0.5f, 0.5f)) * expand;
            _srt.localScale = _rt.localScale;
        }
    }
}
