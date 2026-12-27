using UnityEngine;

public static class SkyOrbit
{
    public static Vector3 SunDirection(float hour)
    {
        var orbit = (Mathf.Repeat(hour, 24f) - 6f) * (Mathf.PI / 12f);
        const float inclination = 55f * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(orbit),
            Mathf.Sin(orbit) * Mathf.Sin(inclination),
            -Mathf.Sin(orbit) * Mathf.Cos(inclination));
    }
}
