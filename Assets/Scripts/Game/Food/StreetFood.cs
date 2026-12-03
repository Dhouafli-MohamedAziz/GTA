using Tunisia.Core;
using Tunisia.World.City;

namespace Tunisia.Game.Food
{
    /// What each kind of place sells, and the two easter eggs that come with eating and sitting:
    /// harissa (spicy food gives a short burst of speed) and the Professional Observer (ten in-game
    /// hours spent at café tables, watching the street).
    public static class StreetFood
    {
        public const float HarissaSeconds = 30f, HarissaBoost = 1.35f;
        public const int ObserverMinutes = 600;          // ten in-game hours
        public const float SitTimeSpeed = 8f;            // the clock runs this much faster at a café table
        public const string ObserverCounter = "observer_min", EatenCounter = "food_eaten";

        static readonly string[] Cafe = { "capucin", "express", "citronnade" };
        static readonly string[] Food = { "lablabi", "brik", "kaskrout", "fricasse" };
        static readonly string[] Market = { "bambalouni", "fricasse" };
        static readonly string[] Flowers = { "mechmoum" };
        static readonly string[] None = new string[0];

        /// The menu, house special first. Empty for places that sell nothing to eat.
        public static string[] MenuFor(PoiType type)
        {
            switch (type)
            {
                case PoiType.Cafe: return Cafe;
                case PoiType.Restaurant: return Food;
                case PoiType.Market: return Market;
                case PoiType.FlowerKiosk: return Flowers;
                default: return None;
            }
        }

        public static bool Sells(PoiType type) => MenuFor(type).Length > 0;

        /// Harissa on everything (well, on these).
        public static bool Spicy(string item) => item == "lablabi" || item == "brik" || item == "kaskrout" || item == "fricasse";

        /// A café drink comes with a seat at a terrace table.
        public static bool Sits(string item) => item == "capucin" || item == "express" || item == "citronnade";

        public static int Price(string item) => Prices.ById.TryGetValue(item, out int p) ? p : 0;

        public static string NameKey(string item) => "food." + item;

        /// The remaining harissa time after a meal: a spicy dish refills it, anything else leaves it.
        public static float AfterMeal(string item, float remaining) => Spicy(item) ? HarissaSeconds : remaining;

        /// Speed multiplier while harissa burns: full boost, easing off over the last five seconds.
        public static float Boost(float remaining)
        {
            if (remaining <= 0f) return 1f;
            float t = remaining >= 5f ? 1f : remaining / 5f;
            return 1f + (HarissaBoost - 1f) * t;
        }

        /// Adds watched minutes; true the moment the total crosses ten hours.
        public static bool Observe(int before, int added) => before < ObserverMinutes && before + added >= ObserverMinutes;
    }
}
