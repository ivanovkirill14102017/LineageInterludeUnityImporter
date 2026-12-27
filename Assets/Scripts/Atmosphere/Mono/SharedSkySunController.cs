using System;
using UnityEngine;

[DefaultExecutionOrder(110)]
[DisallowMultipleComponent]
public sealed class SharedSkySunController : MonoBehaviour
{
    public Light SunLight;
    public Light MoonLight;
    public float OutdoorSunIntensity = 4f;
    public float NightOutdoorIntensity = 0.8f;
    public float MoonOutdoorIntensity = 0.25f;
    public float IndoorSunIntensity;
    public Color OutdoorSunColor = new Color(1f, 0.95686275f, 0.8392157f, 1f);
    public Color NightOutdoorColor = new Color(0.55f, 0.7f, 1f, 1f);
    public Color MoonColor = new Color(0.55f, 0.68f, 1f, 1f);
    public float SunTransitionSeconds = 3f;

    private SharedSkyController _sky;
    private L2CameraAtmosphereProbe _probe;
    private SharedSkyLightRuntime _runtime;

    private void LateUpdate()
    {
        if (!Application.isPlaying) return;
        _sky ??= GetComponent<SharedSkyController>();
        if (_sky == null)
            throw new InvalidOperationException("SharedSkySunController requires SharedSkyController on the same object.");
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
        _runtime ??= new SharedSkyLightRuntime();
        _runtime.Update(new SkyLightInput
        {
            Viewer = viewer,
            SunLight = SunLight,
            MoonLight = MoonLight,
            SunDirection = _sky.SunDirection,
            IndoorWeight = _probe != null ? _probe.IndoorWeight : 0f,
            DeltaTime = Time.unscaledDeltaTime,
            OutdoorSunIntensity = OutdoorSunIntensity,
            NightOutdoorIntensity = NightOutdoorIntensity,
            MoonOutdoorIntensity = MoonOutdoorIntensity,
            IndoorSunIntensity = IndoorSunIntensity,
            OutdoorSunColor = OutdoorSunColor,
            NightOutdoorColor = NightOutdoorColor,
            MoonColor = MoonColor,
            SunTransitionSeconds = SunTransitionSeconds
        });
    }

    private void OnDisable() => _runtime?.Restore();
    private void OnDestroy() => _runtime?.Restore();
}
