using UnityEngine;
using UnityEngine.UI;
using Indigo.UI;

namespace Indigo.Game
{
    public class EndOfDayPanel : MonoBehaviour
    {
        [Header("Player Reset")]
        [Tooltip("Igrač se vraća na ovu poziciju kad počne sljedeći dan (prazno = bez resetovanja).")]
        public GameObject playerObject;
        public Vector3 playerStartPositions = new Vector3(0f, 1f, 0f);
        public Vector3 playerStartRotation = Vector3.zero;

        private RectTransform _root;
        private CanvasGroup _cg;
        private UIBackgroundBlur _blur;
        private Text _dayLabel;
        private Text _ratingLabel;
        private Text _servedLabel;
        private Text _lostLabel;
        private Text _earnedLabel;
        private Button _nextDayButton;
        private RectTransform _cardRt;

        void Start()
        {
            BuildPanel();
            if (DayManager.Instance != null) DayManager.Instance.OnDayEnded += Show;
        }

        void OnDestroy()
        {
            if (DayManager.Instance != null) DayManager.Instance.OnDayEnded -= Show;
        }

        void BuildPanel()
        {
            var canvas = FindHudParent();
            if (canvas == null)
            {
                Debug.LogWarning("EndOfDayPanel: HUD layer not found.");
                return;
            }

            var dim = UIFactory.Panel("EndOfDayDim", canvas, UITheme.Scrim);
            UIFactory.StretchToParent((RectTransform)dim.transform);
            _root = (RectTransform)dim.transform;
            _cg = dim.AddComponent<CanvasGroup>();
            // Same backdrop as the pause menu: blurred scene, scrim on top
            _blur = UIBackgroundBlur.Create(_root);
            UIFactory.StretchToParent((RectTransform)UIFactory.Panel("Scrim", _root, UITheme.Scrim).transform);

            const float w = 520f, inset = 36f;
            var card = UIFactory.Card("EndOfDayPanel", _root, new Vector2(w, 446));
            _cardRt = card;

            _dayLabel = UIFactory.Label("Day", card, "Day 1 complete", UITheme.FontHeader, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            _dayLabel.font = UITheme.UIFontBold;
            UIFactory.Place(_dayLabel.rectTransform, 0f, 1f, new Vector2(inset, -36), new Vector2(w - 2 * inset - 80, 64));

            // Grade badge (S/A/B/C/D) next to the title
            var badge = UIFactory.Panel("RatingBadge", card, UITheme.Accent, 32);
            UIFactory.Place((RectTransform)badge.transform, 1f, 1f, new Vector2(-inset, -36), new Vector2(64, 64));
            _ratingLabel = UIFactory.Label("Rating", badge.transform, "A", UITheme.FontHeader, UITheme.OnAccent, TextAnchor.MiddleCenter);
            _ratingLabel.font = UITheme.UIFontBold;
            UIFactory.StretchToParent(_ratingLabel.rectTransform);

            float y = -124f;
            _servedLabel = AddStat(card, UIIcons.Check, UITheme.Success, "Guests served", y); y -= 56f;
            _lostLabel   = AddStat(card, UIIcons.Cross, UITheme.Danger,  "Guests lost",   y); y -= 56f;
            _earnedLabel = AddStat(card, UIIcons.Coin,  UITheme.Accent,  "Earned",        y);

            var note = UIFactory.Label("Saved", card, "Progress saved", UITheme.FontSmall, UITheme.TextSecondary, TextAnchor.MiddleCenter);
            UIFactory.Place(note.rectTransform, 0.5f, 0f, new Vector2(0, 100), new Vector2(w - 2 * inset, 22));

            var btn = UIFactory.TextButton("NextDayButton", card, "Start next day", new Vector2(w - 2 * inset, 56), primary: true);
            UIFactory.Place((RectTransform)btn.transform, 0.5f, 0f, new Vector2(0, 32), new Vector2(w - 2 * inset, 56));
            btn.onClick.AddListener(OnNextDay);
            _nextDayButton = btn;

            _root.gameObject.SetActive(false);
        }

        Text AddStat(Transform parent, Sprite icon, Color iconColor, string title, float y)
        {
            var row = UIFactory.Panel("StatRow_" + title, parent, UITheme.PanelLight, UITheme.RadiusChip);
            UIFactory.Place((RectTransform)row.transform, 0.5f, 1f, new Vector2(0, y), new Vector2(448, 48));

            var ic = UIFactory.Icon("Icon", row.transform, icon, iconColor, 24);
            UIFactory.Place(ic.rectTransform, 0f, 0.5f, new Vector2(16, 0), new Vector2(24, 24));

            var name = UIFactory.Label("Name", row.transform, title, UITheme.FontBody, UITheme.TextSecondary, TextAnchor.MiddleLeft);
            UIFactory.Place(name.rectTransform, 0f, 0.5f, new Vector2(52, 0), new Vector2(240, 40));

            var value = UIFactory.Label("Value", row.transform, "0", UITheme.FontBody, UITheme.TextPrimary, TextAnchor.MiddleRight);
            value.font = UITheme.UIFontBold;
            UIFactory.Place(value.rectTransform, 1f, 0.5f, new Vector2(-16, 0), new Vector2(140, 40));
            return value;
        }

        Transform FindHudParent()
        {
            var gameUI = GameUI.Instance;
            if (gameUI == null) return null;
            return gameUI.transform.Find("GameUI_Canvas/HUD");
        }

        void Show(DaySummary s)
        {
            if (_root == null) return;
            if (_blur != null) _blur.Capture();
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();

            if (_dayLabel    != null) _dayLabel.text    = "Day " + s.Day + " complete";
            if (_ratingLabel != null)
            {
                // The badge carries the grade colour; the letter stays dark on it ("—" = no guests: neutral)
                bool graded = !string.IsNullOrEmpty(s.Rating) && char.IsLetter(s.Rating[0]);
                _ratingLabel.text = s.Rating;
                _ratingLabel.color = graded ? UITheme.OnAccent : UITheme.TextSecondary;
                var badge = _ratingLabel.transform.parent.GetComponent<Image>();
                if (badge != null) badge.color = graded ? RatingColor(s.Rating) : UITheme.PanelLight;
            }
            if (_servedLabel != null) _servedLabel.text = s.CustomersServed.ToString();
            if (_lostLabel   != null) _lostLabel.text   = s.CustomersLost.ToString();
            if (_earnedLabel != null) _earnedLabel.text = "$" + s.Earned;
            var label = _nextDayButton != null ? _nextDayButton.GetComponentInChildren<Text>() : null;
            if (label != null) label.text = "Start day " + (s.Day + 1);
            if (_cardRt != null) StartCoroutine(UIAnimator.FadeScaleIn(_cg, _cardRt, 0.22f));

            UIEvents.SetPaused(true);
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        void OnNextDay()
        {
            if (_root != null) _root.gameObject.SetActive(false);
            UIEvents.SetPaused(false);
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;

            if (playerObject != null)
            {
                // A CharacterController overrides transform writes unless it is off for the teleport
                var controller = playerObject.GetComponent<CharacterController>();
                if (controller != null) controller.enabled = false;
                playerObject.transform.SetPositionAndRotation(playerStartPositions, Quaternion.Euler(playerStartRotation));
                if (controller != null) controller.enabled = true;
            }

            if (DayManager.Instance != null) DayManager.Instance.StartNextDay();
        }

        static Color RatingColor(string rating)
        {
            if (string.IsNullOrEmpty(rating)) return UITheme.Accent;
            switch (char.ToUpperInvariant(rating.Trim()[0]))
            {
                case 'S':
                case 'A': return UITheme.Success;
                case 'B': return UITheme.Accent;
                case 'C': return UITheme.Warning;
                default:  return UITheme.Danger;
            }
        }
    }
}
