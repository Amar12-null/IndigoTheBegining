using System.Collections.Generic;
using UnityEngine;
using Indigo.UI;

namespace Indigo.Interaction
{
    /// <summary>Anything the player can use with a key while standing in its trigger.</summary>
    public interface IInteractable
    {
        string PromptKey { get; }
        /// <summary>null = nothing to do here right now (it can't take focus).</summary>
        string PromptText { get; }
        Transform transform { get; }
    }

    /// <summary>
    /// Picks ONE interactable (closest, weighted toward where the player faces) among those whose
    /// trigger the player is in, so a single E press never fires several stations at once.
    /// Also drives the on-screen prompt for the focused one.
    /// </summary>
    public static class InteractionFocus
    {
        static readonly List<IInteractable> _near = new List<IInteractable>();
        static IInteractable _focused;
        static int _frame = -1;
        static PlayerMovement _player;

        // Keeps the prompt current every frame, even while no station is polling the key.
        class Runner : MonoBehaviour
        {
            void Update() { if (_near.Count > 0) Refresh(); }
        }
        static Runner _runner;

        public static void Enter(IInteractable i)
        {
            if (!_near.Contains(i)) _near.Add(i);
            _frame = -1;
            if (_runner == null)
            {
                var go = new GameObject("InteractionFocus") { hideFlags = HideFlags.HideInHierarchy };
                _runner = go.AddComponent<Runner>();
            }
        }

        public static void Exit(IInteractable i)
        {
            _near.Remove(i);
            _frame = -1;
            if (_focused == i) _focused = null;
            if (_near.Count == 0) ShowPrompt(null, null);
        }

        /// <summary>True while some nearby interactable owns the on-screen prompt.</summary>
        public static bool HasFocus => _near.Count > 0 && _focused != null;

        public static bool Is(IInteractable i)
        {
            if (UIEvents.IsPaused) return false;
            Refresh();
            return _focused == i;
        }

        static void Refresh()
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;

            if (_player == null) _player = Object.FindAnyObjectByType<PlayerMovement>();

            _focused = null;
            float best = float.MaxValue;
            for (int i = _near.Count - 1; i >= 0; i--)
            {
                var it = _near[i];
                if (it == null || (it as Object) == null) { _near.RemoveAt(i); continue; }
                if (string.IsNullOrEmpty(it.PromptText)) continue;
                float score = Score(it.transform);
                if (score < best) { best = score; _focused = it; }
            }

            if (_focused != null) ShowPrompt(_focused.PromptKey, _focused.PromptText);
            else ShowPrompt(null, null);
        }

        static float Score(Transform t)
        {
            if (_player == null) return 0f;
            var origin = _player.transform.position;
            var forward = _player.playerModel != null ? _player.playerModel.forward : _player.transform.forward;
            var to = t.position - origin;
            to.y = 0f;
            float d = to.magnitude;
            float facing = d > 0.01f ? Vector3.Dot(forward, to / d) : 1f;
            return d * (1.5f - 0.5f * facing);
        }

        static void ShowPrompt(string key, string text)
        {
            if (UIEvents.CurrentPromptText == text && UIEvents.CurrentPromptKey == key) return;
            if (string.IsNullOrEmpty(text)) UIEvents.ClearPrompt();
            else UIEvents.SetPrompt(key, text);
        }
    }
}
