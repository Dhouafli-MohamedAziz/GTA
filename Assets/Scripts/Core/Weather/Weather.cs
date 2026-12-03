using System;

namespace Tunisia.Core
{
    public enum WeatherKind { Clear, Cloudy, RainShower, Chehili }

    /// Today's weather. A rain shower falls between showerStart and showerEnd (clock hours).
    [Serializable]
    public struct DayWeather
    {
        public WeatherKind kind;
        public float showerStart, showerEnd;

        public bool IsRaining(float hour) => kind == WeatherKind.RainShower && hour >= showerStart && hour < showerEnd;
    }

    public struct WeatherChanged : IGameEvent { public DayWeather Weather; public WorldTime Time; }

    /// Deterministic daily weather for Tunis: sunny most days, winter showers (with the famous
    /// instant flooding), and the chehili (hot sirocco dust haze) mostly in summer.
    public static class WeatherForecast
    {
        // Chances (percent) of rain, cloud and chehili per season; the rest is clear sky.
        static readonly int[,] Odds =
        {
            // rain, cloudy, chehili
            { 25, 30, 0 },   // winter
            { 10, 20, 5 },   // spring
            { 2, 8, 15 },    // summer
            { 18, 20, 3 },   // autumn
        };

        public static DayWeather ForDay(int seed, int day, Season season)
        {
            var rng = new Random(unchecked(seed * 7919 + day * 104729));
            int roll = rng.Next(100);
            int s = (int)season;
            int rain = Odds[s, 0], cloud = rain + Odds[s, 1], dust = cloud + Odds[s, 2];
            var w = new DayWeather { kind = roll < rain ? WeatherKind.RainShower : roll < cloud ? WeatherKind.Cloudy : roll < dust ? WeatherKind.Chehili : WeatherKind.Clear };
            if (w.kind == WeatherKind.RainShower)
            {
                w.showerStart = 7f + (float)rng.NextDouble() * 11f;           // between 07:00 and 18:00
                w.showerEnd = w.showerStart + 0.5f + (float)rng.NextDouble() * 1.5f;   // 30 min to 2 h
            }
            return w;
        }
    }
}
