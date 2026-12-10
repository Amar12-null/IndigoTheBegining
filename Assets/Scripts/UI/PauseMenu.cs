using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Indigo.UI
{
    public class PauseMenu : MonoBehaviour
    {
        public string MainMenuScene = "MainMenu";

        GameObject       _root;
        CanvasGroup      _cg;
        RectTransform    _cardRt;
        UIBackgroundBlur _blur;
        SettingsPanel    _settings;
        Coroutine        _animCo;
        bool             _open, _closing;
        bool             _wasCursorVisible;
        CursorLockMode   _wasLockMode;

        public bool IsOpen => _open && !_closing;

        public void Build(RectTransform parent, SettingsPanel settings)
        {
            _settings = settings;

            var root = new GameObject("PauseOverlay", typeof(RectTransform), typeof(CanvasGroup));
            root.transform.SetParent(parent, false);
            UIFactory.StretchToParent((RectTransform)root.transform);
            _root = root;
            _cg = root.GetComponent<CanvasGroup>();

            var blurGo = new GameObject("Blur", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            blurGo.transform.SetParent(root.transform, false);
            UIFactory.StretchToParent((RectTransform)blurGo.transform);
            _blur = blurGo.AddComponent<UIBackgroundBlur>();

            var dim = UIFactory.Panel("Dim", root.transform, UITheme.Scrim);
            UIFactory.StretchToParent((RectTransform)dim.transform);

            const float w = 400f, btnH = 56f, top = 32f, titleH = 44f;
            float h = top + titleH + 24f + 4 * btnH + 3 * UITheme.Gap + 32f;
            _cardRt = UIFactory.Card("Card", root.transform, new Vector2(w, h));

            var title = UIFactory.Label("Title", _cardRt, "Paused", UITheme.FontHeader, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            title.font = UITheme.UIFontBold;
            UIFactory.Place(title.rectTransform, 0f, 1f, new Vector2(32, -top), new Vector2(w - 64, titleH));

            float y = -(top + titleH + 24f);
            AddButton(_cardRt, "Resume",    y, Resume, primary: true); y -= btnH + UITheme.Gap;
            AddButton(_cardRt, "Settings",  y, OpenSettings);          y -= btnH + UITheme.Gap;
            AddButton(_cardRt, "Main Menu", y, GoToMainMenu);          y -= btnH + UITheme.Gap;
            AddButton(_cardRt, "Quit Game", y, Quit);

            _cg.alpha = 0f;
            _root.SetActive(false);
        }

        void AddButton(Transform parent, string label, float yOffset, UnityEngine.Events.UnityAction onClick, bool primary = false)
        {
            var btn = UIFactory.TextButton(label + "Button", parent, label, new Vector2(336, 56), primary);
            UIFactory.Place(btn.GetComponent<RectTransform>(), 0.5f, 1f, new Vector2(0, yOffset), new Vector2(336, 56));
            btn.onClick.AddListener(onClick);
        }

        public void TogglePause()
        {
            if (IsOpen) Resume();
            else        Open();
        }

        public void Open()
        {
            if (_open) return;
            _open = true;
            _closing = false;
            _wasCursorVisible = Cursor.visible;
            _wasLockMode = Cursor.lockState;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            UIEvents.SetPaused(true);

            _cg.alpha = 0f;
            _root.SetActive(true);
            if (_blur != null) _blur.Capture();
            Time.timeScale = 0f;

            if (_animCo != null) StopCoroutine(_animCo);
            _animCo = StartCoroutine(UIAnimator.FadeScaleIn(_cg, _cardRt, 0.18f));
        }

        public void Resume()
        {
            if (!_open || _closing) return;
            if (_settings != null && _settings.IsOpen) _settings.Close();
            _closing = true;
            if (_animCo != null) StopCoroutine(_animCo);
            _animCo = StartCoroutine(CloseRoutine());
        }

        IEnumerator CloseRoutine()
        {
            yield return UIAnimator.FadeScaleOut(_cg, _cardRt, 0.14f);
            _root.SetActive(false);
            Cursor.visible = _wasCursorVisible;
            Cursor.lockState = _wasLockMode;
            Time.timeScale = 1f;
            UIEvents.SetPaused(false);
            _open = false;
            _closing = false;
        }

        void OpenSettings()
        {
            _settings?.Open();
        }

        void GoToMainMenu()
        {
            Time.timeScale = 1f;
            UIEvents.SetPaused(false);
            Cursor.visible   = true;
            Cursor.lockState = CursorLockMode.None;
            if (Application.CanStreamedLevelBeLoaded(MainMenuScene))
                SceneManager.LoadScene(MainMenuScene);
            else
                Debug.LogWarning($"PauseMenu: scene '{MainMenuScene}' is not in Build Settings.");
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_settings != null && _settings.IsOpen) _settings.Close();
                else                                       TogglePause();
            }
        }
    }
}
