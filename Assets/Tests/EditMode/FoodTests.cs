using NUnit.Framework;
using Tunisia.Core;
using Tunisia.Game.Food;
using Tunisia.World.City;

namespace Tunisia.Tests.EditMode
{
    public class FoodTests
    {
        static readonly PoiType[] Sellers = { PoiType.Cafe, PoiType.Restaurant, PoiType.Market, PoiType.FlowerKiosk };

        [Test]
        public void EveryMenuItemHasAPriceAndAName()
        {
            foreach (var type in Sellers)
            {
                Assert.IsTrue(StreetFood.Sells(type), type.ToString());
                foreach (var item in StreetFood.MenuFor(type))
                {
                    Assert.Greater(StreetFood.Price(item), 0, item);
                    Assert.IsTrue(Loc.Has(StreetFood.NameKey(item)), item);
                }
            }
            Assert.IsFalse(StreetFood.Sells(PoiType.Bank));
            Assert.IsFalse(StreetFood.Sells(PoiType.Mosque));
        }

        [Test]
        public void CafesSeatYouAndFoodCountersBurn()
        {
            foreach (var item in StreetFood.MenuFor(PoiType.Cafe))
            {
                Assert.IsTrue(StreetFood.Sits(item), item);
                Assert.IsFalse(StreetFood.Spicy(item), item);
            }
            foreach (var item in StreetFood.MenuFor(PoiType.Restaurant)) Assert.IsTrue(StreetFood.Spicy(item), item);
            Assert.IsFalse(StreetFood.Spicy("bambalouni"));   // sugar, not harissa
            Assert.IsFalse(StreetFood.Sits("brik"));
        }

        [Test]
        public void HarissaRefillsAndEasesOff()
        {
            Assert.AreEqual(StreetFood.HarissaSeconds, StreetFood.AfterMeal("lablabi", 0f));
            Assert.AreEqual(StreetFood.HarissaSeconds, StreetFood.AfterMeal("brik", 3f));
            Assert.AreEqual(12f, StreetFood.AfterMeal("capucin", 12f));
            Assert.AreEqual(1f, StreetFood.Boost(0f));
            Assert.AreEqual(StreetFood.HarissaBoost, StreetFood.Boost(20f), 1e-5f);
            Assert.AreEqual(StreetFood.HarissaBoost, StreetFood.Boost(5f), 1e-5f);
            float mid = StreetFood.Boost(2.5f);
            Assert.Greater(mid, 1f);
            Assert.Less(mid, StreetFood.HarissaBoost);
        }

        [Test]
        public void ObserverUnlocksOnceAtTenHours()
        {
            Assert.IsFalse(StreetFood.Observe(0, 599));
            Assert.IsTrue(StreetFood.Observe(599, 1));
            Assert.IsTrue(StreetFood.Observe(100, 900));
            Assert.IsFalse(StreetFood.Observe(600, 30));   // already had it
        }

        [Test]
        public void FoodTextExistsInEveryLanguage()
        {
            foreach (var key in new[] { "food.hint", "food.hint1", "food.bsa7a", "food.mechmoum", "food.seller", "food.seller.cafe",
                                        "food.seller.flowers", "food.broke", "food.harissa", "food.sit.hint", "food.observed" })
            {
                Assert.IsTrue(Loc.Has(key), key);
                foreach (Language l in System.Enum.GetValues(typeof(Language)))
                    Assert.IsNotEmpty(Loc.Get(key, l), key + " " + l);
            }
        }
    }
}
