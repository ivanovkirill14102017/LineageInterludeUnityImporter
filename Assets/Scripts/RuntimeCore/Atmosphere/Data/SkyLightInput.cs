using UnityEngine;

public struct SkyLightInput
{
    public Camera Viewer { get; set; }
    public Light SunLight { get; set; }
    public Light MoonLight { get; set; }
    public Vector3 SunDirection { get; set; }
    public float IndoorWeight { get; set; }
    public float DeltaTime { get; set; }
    public float OutdoorSunIntensity { get; set; }
    public float NightOutdoorIntensity { get; set; }
    public float MoonOutdoorIntensity { get; set; }
    public float IndoorSunIntensity { get; set; }
    public Color OutdoorSunColor { get; set; }
    public Color NightOutdoorColor { get; set; }
    public Color MoonColor { get; set; }
    public float SunTransitionSeconds { get; set; }
}
