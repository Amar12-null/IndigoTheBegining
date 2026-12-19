using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Indigo.UI
{
    public class SettingsPanel : MonoBehaviour
    {
        GameObject       _root;
        CanvasGroup      _cg;
        RectTransform    _cardRt;
        UIBackgroundBlur _blur;
        System.Action    _onBack;
        Coroutine        _animCo;
        bool             _open, _closing;

        public bool IsOpen => _open && !_closing;

        public void Build(RectTransform parent, System.Action onBack)
        {
            _onBack = onBack;

            var root = new GameObject("SettingsOverlay", typeof(RectTransform), typeof(CanvasGroup));
            root.transform.SetParent(parent, false);
            UIFactory.StretchToParent((RectTransform)root.transform);
            _root = root;
            _cg = root.GetComponent<CanvasGroup>();

            _blur = UIBackgroundBlur.Create(root.transform);

            var dim = UIFactory.Panel("Dim", root.transform, UITheme.Scrim);
            UIFactory.StretchToParent((RectTransform)dim.transform);

            _cardRt = UIFactory.Card("Card", root.transform, new Vector2(CardW, 668));

            var title = UIFactory.Label("Title", _cardRt, "Settings", UITheme.FontHeader, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            title.font = UITheme.UIFontBold;
            UIFactory.Place(title.rectTransform, 0f, 1f, new Vector2(Inset, -32), new Vector2(CardW - 2 * Inset, 44));

            AddSliderRow(_cardRt, "Master volume", -100, 0f, 1f, SettingsService.MasterVolume,
                v => SettingsService.MasterVolume = v, v => Mathf.RoundToInt(v * 100f) + "%");

            AddSliderRow(_cardRt, "Music volume", -164, 0f, 1f, SettingsService.MusicVolume,
                v => SettingsService.MusicVolume = v, v => Mathf.RoundToInt(v * 100f) + "%");

            AddSliderRow(_cardRt, "Effects volume", -228, 0f, 1f, SettingsService.SFXVolume,
                v => SettingsService.SFXVolume = v, v => Mathf.RoundToInt(v * 100f) + "%");

            AddSliderRow(_cardRt, "Mouse sensitivity", -292, 0.5f, 8f, SettingsService.MouseSensitivity,
                v => SettingsService.MouseSensitivity = v, v => v.ToString("0.0"));

            AddToggleRow(_cardRt, "Fullscreen", -356, SettingsService.Fullscreen,
                v => SettingsService.Fullscreen = v);

            // Button hints ("E  Take order") over the world; the guided tutorial below is separate
            AddToggleRow(_cardRt, "Show key hints", -420, SettingsService.ShowTutorial,
                v => SettingsService.ShowTutorial = v);

            AddTutorialRow(_cardRt, -484);

            var back = UIFactory.TextButton("BackButton", _cardRt, "Done", new Vector2(CardW - 2 * Inset, 56), primary: true);
            UIFactory.Place(back.GetComponent<RectTransform>(), 0.5f, 0f, new Vector2(0, 32), new Vector2(CardW - 2 * Inset, 56));
            back.onClick.AddListener(Close);

            _cg.alpha = 0f;
            _root.SetActive(false);
        }

        const float CardW = 560f, Inset = 36f, LabelW = 210f, ValueW = 64f, RowH = 52f;

        RectTransform Row(Transform parent, string name, float yOffset)
        {
            var row = new GameObject(name, typeof(RectTransform));
            row.transform.SetParent(parent, false);
            return UIFactory.Place((RectTransform)row.transform, 0.5f, 1f, new Vector2(0, yOffset), new Vector2(CardW - 2 * Inset, RowH));
        }

        static Text RowLabel(Transform row, string text)
        {
            var label = UIFactory.Label("Label", row, text, UITheme.FontBody, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            var rt = label.rectTransform;
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 0.5f);
            rt.anchoredPosition = Vector2.zero; rt.sizeDelta = new Vector2(LabelW, 0);
            return label;
        }

        void AddSliderRow(Transform parent, string labelText, float yOffset, float min, float max, float value,
                          System.Action<float> onChange, System.Func<float, string> formatter)
        {
            var row = Row(parent, labelText, yOffset);
            RowLabel(row, labelText);

            var valueLabel = UIFactory.Label("Value", row, formatter(value), UITheme.FontBody, UITheme.Accent, TextAnchor.MiddleRight);
            valueLabel.font = UITheme.UIFontBold;
            var vRt = valueLabel.rectTransform;
            vRt.anchorMin = new Vector2(1, 0); vRt.anchorMax = new Vector2(1, 1); vRt.pivot = new Vector2(1, 0.5f);
            vRt.anchoredPosition = Vector2.zero; vRt.sizeDelta = new Vector2(ValueW, 0);

            // Slider fills the space between label and value, so the two can never overlap
            var slider = UIFactory.HorizontalSlider("Slider", row, new Vector2(100, 32), min, max, value);
            var sRt = (RectTransform)slider.transform;
            sRt.anchorMin = new Vector2(0, 0.5f); sRt.anchorMax = new Vector2(1, 0.5f); sRt.pivot = new Vector2(0.5f, 0.5f);
            sRt.offsetMin = new Vector2(LabelW + 8, -16);
            sRt.offsetMax = new Vector2(-(ValueW + 16), 16);

            slider.onValueChanged.AddListener(v =>
            {
                onChange(v);
                valueLabel.text = formatter(v);
            });
        }

        void AddToggleRow(Transform parent, string labelText, float yOffset, bool value, System.Action<bool> onChange)
        {
            var row = Row(parent, labelText, yOffset);
            RowLabel(row, labelText);

            var toggle = UIFactory.CheckboxToggle("Toggle", row, labelText, value);
            UIFactory.Place((RectTransform)toggle.transform, 1f, 0.5f, Vector2.zero, new Vector2(32, 32));
            toggle.onValueChanged.AddListener(v => onChange(v));
        }

        void AddTutorialRow(Transform parent, float yOffset)
        {
            var row = Row(parent, "Tutorial", yOffset);
            RowLabel(row, "Tutorial");

            var btn = UIFactory.TextButton("ReplayTutorial", row, "Replay tutorial", new Vector2(220, 44));
            UIFactory.Place(btn.GetComponent<RectTransform>(), 1f, 0.5f, Vector2.zero, new Vector2(220, 44));
            var label = btn.GetComponentInChildren<Text>();
            btn.onClick.AddListener(() =>
            {
                bool now = Indigo.Game.TutorialHUD.Replay();
                label.text = now ? "Starts on resume" : "Plays next game";
                btn.interactable = false;
            });
        }

        public void Open()
        {
            if (_open) return;
            _open = true;
            _closing = false;
            _cg.alpha = 0f;
            _root.SetActive(true);
            if (_blur != null) _blur.Capture();
            if (_animCo != null) StopCoroutine(_animCo);
            _animCo = StartCoroutine(UIAnimator.FadeScaleIn(_cg, _cardRt, 0.18f));
        }

        public void Close()
        {
            if (!_open || _closing) return;
            _closing = true;
            if (_animCo != null) StopCoroutine(_animCo);
            _animCo = StartCoroutine(CloseRoutine());
        }

        IEnumerator CloseRoutine()
        {
            yield return UIAnimator.FadeScaleOut(_cg, _cardRt, 0.14f);
            _root.SetActive(false);
            _open = false;
            _closing = false;
            _onBack?.Invoke();
        }
    }
}
