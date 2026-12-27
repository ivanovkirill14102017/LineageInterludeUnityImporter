using UnityEngine;

public struct SkyAtmosphereInput
{
    public Camera Viewer { get; set; }
    public float DeltaTime { get; set; }
    public bool HasProbe { get; set; }
    public float IndoorWeight { get; set; }
    public float MapAverageIndoorFogEnd { get; set; }
    public float ActiveSourceFogEnd { get; set; }
    public float WorldScaleFactor { get; set; }
    public bool CurrentZoneHasInfo { get; set; }
    public bool CurrentDistanceFogEnabled { get; set; }
    public bool IsIndoor { get; set; }
    public float BlendDurationSeconds { get; set; }
    public Color AmbientColor { get; set; }
    public float AmbientIntensity { get; set; }
    public float ReflectionIntensity { get; set; }
    public float IndoorFogAttenuationDistance { get; set; }
    public float IndoorFogDistanceMultiplier { get; set; }
    public float GlobalFogDistanceMultiplier { get; set; }
    public float OutdoorFogDistanceMultiplier { get; set; }
    public float FallbackAverageSourceFogEnd { get; set; }
    public float FogSourceScaleMin { get; set; }
    public float FogSourceScaleMax { get; set; }
    public float OutdoorZoneSourceFogEnd { get; set; }
    public float OutdoorZoneSourceFogEndTolerance { get; set; }
    public float OutdoorZoneFogAttenuationDistance { get; set; }
    public Color IndoorFogColor { get; set; }
    public Color OutdoorFogColor { get; set; }
    public float SceneAmbientFogColorBlend { get; set; }
    public float FogColorIntensity { get; set; }
}
