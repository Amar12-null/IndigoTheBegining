using System;
using System.Collections.Generic;

namespace Indigo.Shop
{
    public enum UpgradeId
    {
        TipJar,
        ComfyChairs,
        ReputationSign,
        MarketingPosters,
        MenuCappuccino, // no longer sold (Cappuccino is on the menu from day one); kept so old saves parse
        MenuLatte,
        Interior2,
        Interior3,
        Decorations,
        Garden,
        RunningShoes,
        ServingTray,
        FastBrew,
        FastGrind,
    }

    public class UpgradeDef
    {
        public UpgradeId Id;
        public string Name;
        public string Description;
        public int Price;
        public int LevelRequired;
        public string Category;
    }

    public static class Upgrades
    {
        public static readonly UpgradeDef[] Catalog =
        {
            new UpgradeDef { Id = UpgradeId.TipJar,           Name = "Tip Jar",            Description = "+25% tips on every order", Price = 25,  LevelRequired = 1 },
            new UpgradeDef { Id = UpgradeId.ComfyChairs,      Name = "Comfy Chairs",       Description = "New guests wait 10 s longer", Price = 50,  LevelRequired = 2 },
            new UpgradeDef { Id = UpgradeId.ReputationSign,   Name = "Reputation Sign",    Description = "Guests stay happy longer", Price = 75,  LevelRequired = 3 },
            new UpgradeDef { Id = UpgradeId.MarketingPosters, Name = "Marketing Posters",  Description = "One more guest at a time", Price = 120, LevelRequired = 5 },
            new UpgradeDef { Id = UpgradeId.MenuLatte,        Name = "Menu: Latte",        Description = "Adds Latte to the menu ($6)", Price = 45,  LevelRequired = 3 },
            new UpgradeDef { Id = UpgradeId.RunningShoes,     Name = "Running Shoes",      Description = "Walk and run faster", Price = 100, LevelRequired = 1 },
            new UpgradeDef { Id = UpgradeId.ServingTray,      Name = "Serving Tray",       Description = "Carry several drinks at once", Price = 150, LevelRequired = 2 },
            new UpgradeDef { Id = UpgradeId.FastGrind,        Name = "Turbo Grinder",      Description = "Grinding is twice as fast", Price = 200, LevelRequired = 3 },
            new UpgradeDef { Id = UpgradeId.FastBrew,         Name = "Pro Espresso",       Description = "Brewing is twice as fast", Price = 250, LevelRequired = 3 },
            new UpgradeDef { Id = UpgradeId.Interior2,        Name = "Expand: Interior 2", Description = "Opens a new room with more tables", Price = 200, LevelRequired = 2, Category = "EXPANSION" },
            new UpgradeDef { Id = UpgradeId.Interior3,        Name = "Expand: Interior 3", Description = "Opens another room with more tables", Price = 200, LevelRequired = 2, Category = "EXPANSION" },
            new UpgradeDef { Id = UpgradeId.Garden,           Name = "Open: Cozy Garden",  Description = "Opens the garden in front of the café", Price = 350, LevelRequired = 4, Category = "EXPANSION" },
            new UpgradeDef { Id = UpgradeId.Decorations,      Name = "Cafe Decorations",   Description = "Plants and paintings around the café", Price = 400, LevelRequired = 5, Category = "VISUAL" },
        };

        private static readonly HashSet<UpgradeId> _owned = new HashSet<UpgradeId>();

        public static event Action<UpgradeId> OnPurchased;

        public static bool IsOwned(UpgradeId id) => _owned.Contains(id);

        public static UpgradeDef Get(UpgradeId id)
        {
            for (int i = 0; i < Catalog.Length; i++)
                if (Catalog[i].Id == id) return Catalog[i];
            return null;
        }

        public static bool CanAfford(UpgradeDef def) =>
            def != null
            && !IsOwned(def.Id)
            && Indigo.Progression.PlayerProgression.Level >= def.LevelRequired
            && Indigo.Customers.MoneyManager.Balance >= def.Price;

        public static bool TryPurchase(UpgradeId id)
        {
            var def = Get(id);
            if (def == null || IsOwned(id)) return false;
            if (Indigo.Progression.PlayerProgression.Level < def.LevelRequired) return false;
            if (!Indigo.Customers.MoneyManager.TrySpend(def.Price)) return false;
            _owned.Add(id);
            OnPurchased?.Invoke(id);
            return true;
        }

        public static float TipMultiplier()
        {
            return IsOwned(UpgradeId.TipJar) ? 1.25f : 1f;
        }

        public static float PatienceBonusSeconds()
        {
            return IsOwned(UpgradeId.ComfyChairs) ? 10f : 0f;
        }

        public static float HappyThresholdAdjust()
        {
            return IsOwned(UpgradeId.ReputationSign) ? -0.15f : 0f;
        }

        public static int ExtraConcurrentCustomers()
        {
            return IsOwned(UpgradeId.MarketingPosters) ? 1 : 0;
        }

        /// <summary>Espresso, Americano and Cappuccino are on the menu from day one; Latte is bought.
        /// UpgradeId.MenuCappuccino stays in the enum so older saves still load.</summary>
        public static bool IsOnMenu(Indigo.Customers.OrderType t)
        {
            switch (t)
            {
                case Indigo.Customers.OrderType.Latte:      return IsOwned(UpgradeId.MenuLatte);
                default: return true;
            }
        }

        public static float GrindTimeMultiplier() => IsOwned(UpgradeId.FastGrind) ? 0.5f : 1f;
        public static float BrewTimeMultiplier()  => IsOwned(UpgradeId.FastBrew) ? 0.5f : 1f;

        public static IEnumerable<UpgradeId> Owned => _owned;

        /// <summary>For loading a save: marks owned without paying or firing OnPurchased.</summary>
        public static void SetOwned(UpgradeId id) => _owned.Add(id);

        public static void ResetAll()
        {
            _owned.Clear();
        }
    }
}
