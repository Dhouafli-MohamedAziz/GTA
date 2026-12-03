using System;
using System.Collections.Generic;
using System.Globalization;

namespace Tunisia.Core
{
    /// Money in Tunisian dinars, kept as whole millimes (1 DT = 1000 millimes) so sums never drift.
    [Serializable]
    public sealed class Wallet
    {
        public int millimes;

        public Wallet(int startMillimes = 0) { millimes = Math.Max(0, startMillimes); }

        public bool CanAfford(int price) => price <= millimes;

        public bool TrySpend(int price, string reason = null)
        {
            if (price < 0 || price > millimes) return false;
            millimes -= price;
            EventBus.Publish(new WalletChanged { Millimes = millimes, Delta = -price, Reason = reason });
            return true;
        }

        public void Earn(int amount, string reason = null)
        {
            if (amount <= 0) return;
            millimes += amount;
            EventBus.Publish(new WalletChanged { Millimes = millimes, Delta = amount, Reason = reason });
        }

        /// "2,500 DT": three decimals with a comma, as on Tunisian price tags.
        public static string Format(int millimes)
        {
            var nf = new NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = " " };
            return (millimes / 1000m).ToString("#,0.000", nf) + " DT";
        }
    }

    public struct WalletChanged : IGameEvent { public int Millimes; public int Delta; public string Reason; }

    /// Everyday centre-ville prices (millimes, around 2026). Shops and jobs read these.
    public static class Prices
    {
        public const int Express = 1500, Capucin = 2000, Citronnade = 2500;
        public const int Brik = 2500, Fricasse = 1500, Kaskrout = 4000, Lablabi = 3500, Bambalouni = 1000;
        public const int Mechmoum = 1000;          // jasmine posy
        public const int Newspaper = 1000, Photocopy = 200, TimbreFiscal = 1000;   // the paperwork quest
        public const int TaxiFlagFall = 900, TaxiPerKm = 650;

        public static readonly IReadOnlyDictionary<string, int> ById = new Dictionary<string, int>
        {
            { "express", Express }, { "capucin", Capucin }, { "citronnade", Citronnade },
            { "brik", Brik }, { "fricasse", Fricasse }, { "kaskrout", Kaskrout }, { "lablabi", Lablabi },
            { "bambalouni", Bambalouni }, { "mechmoum", Mechmoum }, { "newspaper", Newspaper },
            { "photocopy", Photocopy }, { "timbre_fiscal", TimbreFiscal },
        };

        /// Taxi meter fare for a ride (flag fall plus distance, rounded up to 100 millimes).
        public static int TaxiFare(float kilometres)
        {
            int raw = TaxiFlagFall + (int)Math.Ceiling(Math.Max(0f, kilometres) * TaxiPerKm);
            return (raw + 99) / 100 * 100;
        }
    }
}
