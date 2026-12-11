using UnityEngine;

/// Converts real-world GPS (lat/lon) into Unity meters around a chosen origin.
/// 1 Unity unit = 1 meter. +X = east, +Z = north.
public static class GeoUtils
{
    const double EarthRadius = 6378137.0;
    static double originLat = 36.7983;   // Zitouna Mosque area
    static double originLon = 10.1714;

    public static void SetOrigin(double lat, double lon)
    {
        originLat = lat;
        originLon = lon;
    }

    public static Vector3 ToWorld(double lat, double lon)
    {
        return ToWorld(lat, lon, originLat, originLon);
    }

    public static Vector3 ToWorld(double lat, double lon, double projectionOriginLat, double projectionOriginLon)
    {
        double x = (lon - projectionOriginLon) * System.Math.PI / 180.0 * EarthRadius
                   * System.Math.Cos(projectionOriginLat * System.Math.PI / 180.0);
        double z = (lat - projectionOriginLat) * System.Math.PI / 180.0 * EarthRadius;
        return new Vector3((float)x, 0f, (float)z);
    }
}
