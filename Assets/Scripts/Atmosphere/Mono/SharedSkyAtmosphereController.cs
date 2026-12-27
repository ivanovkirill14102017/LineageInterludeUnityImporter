using System;
using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
public sealed class SharedSkyAtmosphereController : MonoBehaviour
{
    [Header("Ambient lighting")]
    public Color AmbientColor = new Color(0.161f, 0.224f, 0.322f, 0.35f);
    public float AmbientIntensity = 1f;
    public float ReflectionIntensity = 0.214f;

    [Header("Fog distances")]
    public float IndoorFogAttenuationDistance = 50f;
    public float IndoorFogDistanceMultiplier = 2.5f;
    public float GlobalFogDistanceMultiplier = 1.6f;
    public float OutdoorFogDistanceMultiplier = 1.4285715f;
    public float FallbackAverageSourceFogEnd = 12000f;
    public float FogSourceScaleMin = 0.35f;
    public float FogSourceScaleMax = 2.5f;
    public float OutdoorZoneSourceFogEnd = 15000f;
    public float OutdoorZoneSourceFogEndTolerance = 1f;
    public float OutdoorZoneFogAttenuationDistance = 300f;

    [Header("Fog color")]
    public Color IndoorFogColor = new Color(0.4f, 0.43f, 0.46f, 1f);
    public Color OutdoorFogColor = new Color(0.58f, 0.66f, 0.74f, 1f);
    [Range(0f, 1f)] public float SceneAmbientFogColorBlend = 0.35f;
    public float FogColorIntensity = 0.82f;

    private SharedSkyController _sky;
    private L2CameraAtmosphereProbe _probe;
    private SharedSkyAtmosphereRuntime _runtime;

    private void LateUpdate()
    {
        if (!Application.isPlaying) return;
        _sky ??= GetComponent<SharedSkyController>();
        if (_sky == null)
            throw new InvalidOperationException("SharedSkyAtmosphereController requires SharedSkyController on the same object.");
        var viewer = _sky.ViewerCamera;
        if (viewer == null)
            throw new InvalidOperationException("SharedSky has no viewer camera.");
        if (!_sky.IsStandalonePreview && _probe == null)
        {
            var rig = viewer.GetComponent<L2CameraAtmosphereRig>();
            _probe = rig != null ? rig.Probe : null;
            if (_probe == null)
                throw new InvalidOperationException("The main camera has no atmosphere probe.");
        }
        _runtime ??= new SharedSkyAtmosphereRuntime();
        _runtime.Update(new SkyAtmosphereInput
        {
            Viewer = viewer,
            DeltaTime = Time.unscaledDeltaTime,
            HasProbe = _probe != null,
            IndoorWeight = _probe != null ? _probe.IndoorWeight : 0f,
            MapAverageIndoorFogEnd = _probe != null ? _probe.MapAverageIndoorFogEnd : 0f,
            ActiveSourceFogEnd = _probe != null ? _probe.ActiveSourceFogEnd : 0f,
            WorldScaleFactor = _probe != null ? _probe.WorldScaleFactor : 1f,
            CurrentZoneHasInfo = _probe != null && _probe.CurrentZoneHasInfo,
            CurrentDistanceFogEnabled = _probe != null && _probe.CurrentDistanceFogEnabled,
            IsIndoor = _probe != null && _probe.IsIndoor,
            BlendDurationSeconds = _probe != null ? _probe.GetAtmosphereBlendDurationSeconds() : 0.01f,
            AmbientColor = AmbientColor,
            AmbientIntensity = AmbientIntensity,
            ReflectionIntensity = ReflectionIntensity,
            IndoorFogAttenuationDistance = IndoorFogAttenuationDistance,
            IndoorFogDistanceMultiplier = IndoorFogDistanceMultiplier,
            GlobalFogDistanceMultiplier = GlobalFogDistanceMultiplier,
            OutdoorFogDistanceMultiplier = OutdoorFogDistanceMultiplier,
            FallbackAverageSourceFogEnd = FallbackAverageSourceFogEnd,
            FogSourceScaleMin = FogSourceScaleMin,
            FogSourceScaleMax = FogSourceScaleMax,
            OutdoorZoneSourceFogEnd = OutdoorZoneSourceFogEnd,
            OutdoorZoneSourceFogEndTolerance = OutdoorZoneSourceFogEndTolerance,
            OutdoorZoneFogAttenuationDistance = OutdoorZoneFogAttenuationDistance,
            IndoorFogColor = IndoorFogColor,
            OutdoorFogColor = OutdoorFogColor,
            SceneAmbientFogColorBlend = SceneAmbientFogColorBlend,
            FogColorIntensity = FogColorIntensity
        });
    }

    private void OnDisable() => _runtime?.Restore();
    private void OnDestroy() => _runtime?.Restore();
}
