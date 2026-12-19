using UnityEngine;

namespace Indigo.UI
{
    /// <summary>
    /// Warm café look: espresso-brown surfaces, cream text, one caramel accent.
    /// Every screen reads its colours, type sizes, radii and spacing from here.
    /// </summary>
    public static class UITheme
    {
        // Surfaces
        public static readonly Color Background    = Hex(0x231812, 0.93f); // HUD cards floating over the 3D scene
        public static readonly Color Panel         = Hex(0x2E2019, 0.98f); // modal cards
        public static readonly Color PanelLight    = Hex(0x47332A);        // rows, tracks, secondary buttons
        public static readonly Color PanelHover    = Hex(0x5A4235);
        public static readonly Color Scrim         = new Color(0.08f, 0.05f, 0.03f, 0.62f);

        // Accent (caramel) and the text that sits on it
        public static readonly Color Accent        = Hex(0xE8A15A);
        public static readonly Color AccentHover   = Hex(0xF3B979);
        public static readonly Color AccentPressed = Hex(0xC9823E);
        public static readonly Color OnAccent      = Hex(0x2A1A10);

        // Text
        public static readonly Color TextPrimary   = Hex(0xF7ECDF);
        public static readonly Color TextSecondary = Hex(0xCBB4A0);

        // Status
        public static readonly Color Success       = Hex(0x8FD18A);
        public static readonly Color Warning       = Hex(0xF2C14E);
        public static readonly Color Danger        = Hex(0xEC7A6A);

        public static readonly Color KeyCapBg      = Hex(0xF7ECDF);
        public static readonly Color KeyCapText    = Hex(0x2A1A10);

        // Type scale
        public const int FontTitle  = 88;
        public const int FontHeader = 34;
        public const int FontBody   = 22;
        public const int FontSmall  = 17;

        // Shape and spacing
        public const int RadiusCard    = 22;
        public const int RadiusControl = 14;
        public const int RadiusChip    = 10;
        public const float Margin      = 28f;  // distance of HUD cards from the screen edge
        public const float Pad         = 20f;  // inner padding of cards
        public const float Gap         = 12f;  // between sibling controls

        public static Font UIFont
        {
            get
            {
                if (_font == null) _font = Resources.Load<Font>("Fonts/Nunito");
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }
        private static Font _font;

        /// <summary>Real ExtraBold cut for headings, numbers and buttons (synthesised bold of the variable font is too faint).</summary>
        public static Font UIFontBold
        {
            get
            {
                if (_fontBold == null) _fontBold = Resources.Load<Font>("Fonts/Nunito-ExtraBold");
                return _fontBold != null ? _fontBold : UIFont;
            }
        }
        private static Font _fontBold;

        public static Color Hex(int rgb, float a = 1f) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, a);

        public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        // Names used by Amar's UI code (merged from main), mapped onto the warm café palette
        public static readonly Color PanelDark      = Hex(0x1E1510);
        public static readonly Color BackdropTop    = Hex(0x3A2A20);
        public static readonly Color BackdropBottom = Hex(0x150E0A);
        public static readonly Color AccentSoft     = WithAlpha(Accent, 0.18f);
        public static readonly Color Gold           = Accent;
        public static readonly Color GoldHover      = AccentHover;
        public static readonly Color TextMuted      = Hex(0x9C8574);
        public static readonly Color TextShadow     = new Color(0f, 0f, 0f, 0.45f);
        public static readonly Color Divider        = new Color(1f, 0.92f, 0.85f, 0.08f);
        public static readonly Color Stroke         = new Color(1f, 0.92f, 0.85f, 0.12f);
    }
}
