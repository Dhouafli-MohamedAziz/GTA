using System;
using UnityEngine;

namespace Tunisia.Core
{
    /// Sun position for a place and local clock time (NOAA's low-precision formulas, error under 1°).
    /// Directions use the world convention: +X = east, +Y = up, +Z = north.
    public static class SolarMath
    {
        const double Deg = Math.PI / 180.0;

        /// Unit vector pointing from the ground towards the sun.
        public static Vector3 SunDirection(int dayOfYear, double localHour, double latitude, double longitude, double utcOffsetHours)
        {
            Terms(dayOfYear, localHour, out double eqTimeMin, out double decl);
            double trueSolarMin = localHour * 60.0 + eqTimeMin + 4.0 * longitude - 60.0 * utcOffsetHours;
            double hourAngle = (trueSolarMin / 4.0 - 180.0) * Deg;
            double lat = latitude * Deg;
            double east = -Math.Cos(decl) * Math.Sin(hourAngle);
            double north = Math.Sin(decl) * Math.Cos(lat) - Math.Cos(decl) * Math.Cos(hourAngle) * Math.Sin(lat);
            double up = Math.Sin(decl) * Math.Sin(lat) + Math.Cos(decl) * Math.Cos(hourAngle) * Math.Cos(lat);
            return new Vector3((float)east, (float)up, (float)north).normalized;
        }

        /// Sun elevation above the horizon in degrees.
        public static float Elevation(Vector3 sunDirection) => Mathf.Asin(Mathf.Clamp(sunDirection.y, -1f, 1f)) * Mathf.Rad2Deg;

        /// Local clock hours of sunrise and sunset (upper limb, with refraction).
        public static void SunriseSunset(int dayOfYear, double latitude, double longitude, double utcOffsetHours,
                                         out float sunrise, out float sunset)
        {
            Terms(dayOfYear, 12.0, out double eqTimeMin, out double decl);
            double lat = latitude * Deg;
            double cosH = Math.Cos(90.833 * Deg) / (Math.Cos(lat) * Math.Cos(decl)) - Math.Tan(lat) * Math.Tan(decl);
            double h = Math.Acos(Math.Max(-1.0, Math.Min(1.0, cosH))) / Deg;
            double noonMin = 720.0 - 4.0 * longitude - eqTimeMin + 60.0 * utcOffsetHours;
            sunrise = (float)((noonMin - 4.0 * h) / 60.0);
            sunset = (float)((noonMin + 4.0 * h) / 60.0);
        }

        static void Terms(int dayOfYear, double hour, out double eqTimeMin, out double decl)
        {
            double g = 2.0 * Math.PI / 365.0 * (dayOfYear - 1 + (hour - 12.0) / 24.0);
            eqTimeMin = 229.18 * (0.000075 + 0.001868 * Math.Cos(g) - 0.032077 * Math.Sin(g)
                                  - 0.014615 * Math.Cos(2 * g) - 0.040849 * Math.Sin(2 * g));
            decl = 0.006918 - 0.399912 * Math.Cos(g) + 0.070257 * Math.Sin(g) - 0.006758 * Math.Cos(2 * g)
                   + 0.000907 * Math.Sin(2 * g) - 0.002697 * Math.Cos(3 * g) + 0.00148 * Math.Sin(3 * g);
        }
    }
}
