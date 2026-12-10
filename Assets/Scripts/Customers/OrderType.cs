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
                case OrderType.Latte:      return new UnityEngine.Color(0.98f, 0.80f, 0.36f, 1f); // yellow
                case OrderType.Americano:  return new UnityEngine.Color(0.66f, 0.45f, 0.92f, 1f); // purple
                default: return UnityEngine.Color.white;
            }
        }

        public static string ShortCode(this OrderType t) => t.ToString().Substring(0, 1);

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
                case Satisfaction.Happy:   return new UnityEngine.Color(0.40f, 0.85f, 0.55f, 1f);
                case Satisfaction.Neutral: return new UnityEngine.Color(0.36f, 0.78f, 0.95f, 1f);
                case Satisfaction.Annoyed: return new UnityEngine.Color(0.98f, 0.74f, 0.30f, 1f);
                case Satisfaction.Angry:   return new UnityEngine.Color(0.92f, 0.36f, 0.32f, 1f);
                default: return UnityEngine.Color.white;
            }
        }
    }
}
