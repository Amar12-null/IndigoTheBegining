namespace Indigo.Customers
{
    public enum OrderType
    {
        Espresso,
        Cappuccino,
        Latte,
        Americano,
    }

    public enum Satisfaction
    {
        Happy,
        Neutral,
        Annoyed,
        Angry,
    }

    public static class OrderTypeExtensions
    {
        public static string DisplayName(this OrderType t)
        {
            switch (t)
            {
                case OrderType.Espresso:   return "Espresso";
                case OrderType.Cappuccino: return "Cappuccino";
                case OrderType.Latte:      return "Latte";
                case OrderType.Americano:  return "Americano";
                default: return t.ToString();
            }
        }

        /// <summary>Signature colour: cup tint, bubble icon and ticket dot all use it, so a drink reads at a glance.</summary>
        public static UnityEngine.Color Color(this OrderType t)
        {
            switch (t)
            {
                case OrderType.Espresso:   return new UnityEngine.Color(0.86f, 0.30f, 0.24f, 1f); // red
                case OrderType.Cappuccino: return new UnityEngine.Color(0.33f, 0.60f, 0.95f, 1f); // blue
                case OrderType.Latte:      return new UnityEngine.Color(1.00f, 0.62f, 0.12f, 1f); // amber (yellow reads olive on the grey porcelain under the café light)
                case OrderType.Americano:  return new UnityEngine.Color(0.66f, 0.45f, 0.92f, 1f); // purple
                default: return UnityEngine.Color.white;
            }
        }

        public static string ShortCode(this OrderType t) => t.ToString().Substring(0, 1);

        /// <summary>Drink silhouette (small cup, mug, foamed cup, layered glass); tint it with <see cref="Color"/>.</summary>
        public static UnityEngine.Sprite Icon(this OrderType t) => Indigo.UI.UIIcons.Drink(t.ToString());

        /// <summary>How to make it, shown to the player.</summary>
        public static string Recipe(this OrderType t)
        {
            switch (t)
            {
                case OrderType.Espresso:   return "Espresso from the machine";
                case OrderType.Americano:  return "Espresso + hot water";
                case OrderType.Cappuccino: return "Espresso + milk foam";
                case OrderType.Latte:      return "Espresso + steamed milk";
                default: return "";
            }
        }

        public static int BasePrice(this OrderType t)
        {
            switch (t)
            {
                case OrderType.Espresso:   return 3;
                case OrderType.Americano:  return 4;
                case OrderType.Cappuccino: return 5;
                case OrderType.Latte:      return 6;
                default: return 3;
            }
        }
    }

    public static class SatisfactionExtensions
    {
        public static float TipMultiplier(this Satisfaction s)
        {
            switch (s)
            {
                case Satisfaction.Happy:   return 1.6f;
                case Satisfaction.Neutral: return 1.0f;
                case Satisfaction.Annoyed: return 0.5f;
                case Satisfaction.Angry:   return 0f;
                default: return 1f;
            }
        }

        public static UnityEngine.Color Color(this Satisfaction s)
        {
            switch (s)
            {
                // green → yellow → orange → red, from the UI palette
                case Satisfaction.Happy:   return Indigo.UI.UITheme.Success;
                case Satisfaction.Neutral: return Indigo.UI.UITheme.Warning;
                case Satisfaction.Annoyed: return Indigo.UI.UITheme.Accent;
                case Satisfaction.Angry:   return Indigo.UI.UITheme.Danger;
                default: return UnityEngine.Color.white;
            }
        }
    }
}
