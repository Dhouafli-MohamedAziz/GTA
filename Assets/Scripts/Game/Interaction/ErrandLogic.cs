using System;
using Tunisia.World.City;
using UnityEngine;

namespace Tunisia.Game.Interaction
{
    /// The elder's errand: which shop to send you to and what to bring back.
    public static class ErrandLogic
    {
        public const float MinShopDistance = 40f, MaxShopDistance = 250f;
        public static readonly PoiType[] ShopTypes = { PoiType.Market, PoiType.Shop, PoiType.Supermarket, PoiType.FlowerKiosk };
        public static readonly string[] MarketItems = { "errand.item.mint", "errand.item.tomatoes" };
        public static readonly string[] ShopItems = { "errand.item.bread", "errand.item.milk", "errand.item.sugar" };
        public static readonly string[] KioskItems = { "errand.item.jasmine" };

        /// The nearest open market, shop or flower kiosk a short walk away (not the one next door), or null.
        public static CityPoi PickShop(PoiDatabase db, Vector3 from, DayOfWeek day, float hour)
        {
            if (db == null) return null;
            CityPoi best = null;
            float bestD = float.MaxValue;
            foreach (var p in db.pois)
            {
                if (Array.IndexOf(ShopTypes, p.type) < 0 || !p.IsOpen(day, hour)) continue;
                float d = Flat(p.position - from).magnitude;
                if (d < MinShopDistance || d > MaxShopDistance || d >= bestD) continue;
                best = p; bestD = d;
            }
            return best;
        }

        /// What to bring back from that kind of place. roll is uniform in [0, 1).
        public static string ItemKey(PoiType type, double roll)
        {
            var items = type == PoiType.Market ? MarketItems : type == PoiType.FlowerKiosk ? KioskItems : ShopItems;
            int i = Mathf.Clamp((int)(roll * items.Length), 0, items.Length - 1);
            return items[i];
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
