using System;
using UnityEngine;

public sealed class SharedSkyLightRuntime
{
    private Camera _viewer;
    private Light _sun;
    private Light _moon;
    private Light _originalRenderSun;
    private float _indoorBlend;
    private bool _bound;

    public void Update(SkyLightInput input)
    {
        if (input.Viewer == null)
            throw new InvalidOperationException("SharedSky has no viewer camera.");
        if (!_bound)
            Bind(input);
        else if (input.Viewer != _viewer)
            throw new InvalidOperationException("SharedSky viewer changed after light binding.");
        _indoorBlend = Mathf.MoveTowards(_indoorBlend, input.IndoorWeight,
            input.DeltaTime / input.SunTransitionSeconds);
        ApplyLights(input);
    }

    private void Bind(SkyLightInput input)
    {
        if (input.SunLight == null || input.MoonLight == null ||
            input.SunLight.type != LightType.Directional ||
            input.MoonLight.type != LightType.Directional ||
            input.OutdoorSunIntensity <= 0f || input.NightOutdoorIntensity <= 0f ||
            input.MoonOutdoorIntensity < 0f || input.IndoorSunIntensity < 0f ||
            input.SunTransitionSeconds <= 0f)
            throw new InvalidOperationException("SharedSky light setup is invalid. Import the sky scene.");
        _viewer = input.Viewer;
        _sun = input.SunLight;
        _moon = input.MoonLight;
        _originalRenderSun = RenderSettings.sun;
        RenderSettings.sun = _sun;
        _indoorBlend = input.IndoorWeight;
        _bound = true;
        ApplyLights(input);
    }

    private void ApplyLights(SkyLightInput input)
    {
        var daylight = Mathf.SmoothStep(0f, 1f,
            Mathf.InverseLerp(-0.05f, 0.25f, input.SunDirection.y));
        var sunDirection = input.SunDirection;
        sunDirection.y = Mathf.Abs(sunDirection.y);
        _sun.transform.rotation = Quaternion.LookRotation(-sunDirection);
        _moon.transform.rotation = Quaternion.LookRotation(input.SunDirection);
        var outdoorIntensity = Mathf.Lerp(input.NightOutdoorIntensity,
            input.OutdoorSunIntensity, daylight);
        _sun.intensity = Mathf.Lerp(outdoorIntensity, input.IndoorSunIntensity, _indoorBlend);
        _sun.color = Color.Lerp(input.NightOutdoorColor, input.OutdoorSunColor, daylight);
        _sun.enabled = _sun.intensity > 0.001f;
        var moonVisibility = Mathf.Clamp01((-input.SunDirection.y + 0.05f) / 0.15f);
        _moon.intensity = input.MoonOutdoorIntensity * (1f - daylight) *
            moonVisibility * (1f - _indoorBlend);
        _moon.color = input.MoonColor;
        _moon.enabled = _moon.intensity > 0.001f;
    }

    public void Restore()
    {
        if (!_bound) return;
        _bound = false;
        RenderSettings.sun = _originalRenderSun;
        if (_sun != null) _sun.enabled = false;
        if (_moon != null) _moon.enabled = false;
    }
}
