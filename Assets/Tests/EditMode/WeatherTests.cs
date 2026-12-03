using System.Linq;
using NUnit.Framework;
using Tunisia.Core;

/// Daily weather: deterministic, mostly sunny, rain in winter and the chehili in summer.
public class WeatherTests
{
    static int Count(Season season, WeatherKind kind) =>
        Enumerable.Range(0, 2000).Count(d => WeatherForecast.ForDay(2026, d, season).kind == kind);

    [Test]
    public void Forecast_IsDeterministicPerSeedAndDay()
    {
        for (int d = 0; d < 50; d++)
            Assert.AreEqual(WeatherForecast.ForDay(7, d, Season.Winter).kind, WeatherForecast.ForDay(7, d, Season.Winter).kind);
    }

    [Test]
    public void Tunis_IsMostlySunny_WithWinterRainAndSummerChehili()
    {
        Assert.Greater(Count(Season.Summer, WeatherKind.Clear), 1400, "Summer is mostly clear.");
        Assert.Greater(Count(Season.Winter, WeatherKind.RainShower), Count(Season.Summer, WeatherKind.RainShower) * 5);
        Assert.Greater(Count(Season.Summer, WeatherKind.Chehili), Count(Season.Winter, WeatherKind.Chehili));
        Assert.AreEqual(0, Count(Season.Winter, WeatherKind.Chehili));
    }

    [Test]
    public void RainShower_FallsInADaytimeWindow()
    {
        foreach (int d in Enumerable.Range(0, 3000))
        {
            var w = WeatherForecast.ForDay(1, d, Season.Winter);
            if (w.kind != WeatherKind.RainShower) continue;
            Assert.That(w.showerStart, Is.InRange(7f, 18f));
            Assert.That(w.showerEnd - w.showerStart, Is.InRange(0.5f, 2f));
            Assert.IsTrue(w.IsRaining((w.showerStart + w.showerEnd) / 2f));
            Assert.IsFalse(w.IsRaining(w.showerEnd + 0.01f));
        }
    }
}
