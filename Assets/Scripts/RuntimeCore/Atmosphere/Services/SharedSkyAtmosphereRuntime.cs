using System;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class SharedSkyAtmosphereRuntime
{
    private Camera _viewer;
    private bool _bound;
    private float _outdoorFogEnd;
    private bool _originalFogEnabled;
    private FogMode _originalFogMode;
    private float _originalFogStart;
    private float _originalFogEnd;
    private Color _originalFogColor;
    private AmbientMode _originalAmbientMode;
    private Color _originalAmbientLight;
    private float _originalAmbientIntensity;
    private float _originalReflectionIntensity;

    public void Update(SkyAtmosphereInput input)
    {
        if (input.Viewer == null)
            throw new InvalidOperationException("SharedSky has no viewer camera.");
        if (!_bound)
            Bind(input);
        else if (input.Viewer != _viewer)
            throw new InvalidOperationException("SharedSky viewer changed after atmosphere binding.");
        ApplyFog(input, false, input.DeltaTime);
    }

    private void Bind(SkyAtmosphereInput input)
    {
        ValidateSettings(input);
        _viewer = input.Viewer;
        _originalFogEnabled = RenderSettings.fog;
        _originalFogMode = RenderSettings.fogMode;
        _originalFogStart = RenderSettings.fogStartDistance;
        _originalFogEnd = RenderSettings.fogEndDistance;
        _originalFogColor = RenderSettings.fogColor;
        _originalAmbientMode = RenderSettings.ambientMode;
        _originalAmbientLight = RenderSettings.ambientLight;
        _originalAmbientIntensity = RenderSettings.ambientIntensity;
        _originalReflectionIntensity = RenderSettings.reflectionIntensity;
        if (_originalFogEnd <= _originalFogStart)
            throw new InvalidOperationException("The active scene has no valid outdoor fog distance.");
        _outdoorFogEnd = _originalFogEnd;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = input.AmbientColor;
        RenderSettings.ambientIntensity = input.AmbientIntensity;
        RenderSettings.reflectionIntensity = input.ReflectionIntensity;
        _bound = true;
        ApplyFog(input, true, 0f);
    }

    private static void ValidateSettings(SkyAtmosphereInput input)
    {
        if (input.AmbientIntensity < 0f || input.ReflectionIntensity < 0f ||
            input.IndoorFogAttenuationDistance <= 0f || input.IndoorFogDistanceMultiplier <= 0f ||
            input.GlobalFogDistanceMultiplier <= 0f || input.OutdoorFogDistanceMultiplier <= 0f ||
            input.FallbackAverageSourceFogEnd <= 0f || input.FogSourceScaleMin <= 0f ||
            input.FogSourceScaleMax < input.FogSourceScaleMin || input.OutdoorZoneSourceFogEnd <= 0f ||
            input.OutdoorZoneSourceFogEndTolerance < 0f || input.OutdoorZoneFogAttenuationDistance <= 0f ||
            input.SceneAmbientFogColorBlend < 0f || input.SceneAmbientFogColorBlend > 1f ||
            input.FogColorIntensity < 0f)
            throw new InvalidOperationException("SharedSky atmosphere settings contain an invalid fog or ambient value.");
    }

    private void ApplyFog(SkyAtmosphereInput input, bool immediate, float deltaTime)
    {
        var indoorWeight = input.HasProbe ? input.IndoorWeight : 0f;
        var averageFogEnd = input.HasProbe && input.MapAverageIndoorFogEnd > 0f
            ? input.MapAverageIndoorFogEnd : input.FallbackAverageSourceFogEnd;
        var sourceFogEnd = input.HasProbe && input.ActiveSourceFogEnd > 0f
            ? input.ActiveSourceFogEnd : averageFogEnd;
        var sourceScale = Mathf.Clamp(sourceFogEnd / Mathf.Max(1f, averageFogEnd),
            input.FogSourceScaleMin, input.FogSourceScaleMax);
        var worldScale = input.HasProbe ? input.WorldScaleFactor : 1f;
        var indoorEnd = input.IndoorFogAttenuationDistance * input.IndoorFogDistanceMultiplier *
            sourceScale * worldScale;
        var outdoorEnd = _outdoorFogEnd * input.OutdoorFogDistanceMultiplier;
        if (input.HasProbe && input.CurrentZoneHasInfo && input.CurrentDistanceFogEnabled &&
            !input.IsIndoor && Mathf.Abs(sourceFogEnd - input.OutdoorZoneSourceFogEnd) <=
            input.OutdoorZoneSourceFogEndTolerance)
            outdoorEnd = input.OutdoorZoneFogAttenuationDistance *
                input.OutdoorFogDistanceMultiplier * worldScale;
        var targetEnd = Mathf.Lerp(outdoorEnd, indoorEnd, indoorWeight) *
            input.GlobalFogDistanceMultiplier;
        if (targetEnd <= 0f)
            throw new InvalidOperationException("SharedSky computed a nonpositive fog distance.");

        var targetColor = Color.Lerp(input.OutdoorFogColor, input.IndoorFogColor, indoorWeight);
        targetColor = Color.Lerp(targetColor, input.AmbientColor,
            input.SceneAmbientFogColorBlend) * input.FogColorIntensity;
        targetColor.a = 1f;
        var duration = input.HasProbe ? input.BlendDurationSeconds : 0.01f;
        var maxDistanceStep = Mathf.Abs(outdoorEnd - indoorEnd) *
            input.GlobalFogDistanceMultiplier / Mathf.Max(0.01f, duration) * deltaTime;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 0f;
        RenderSettings.fogEndDistance = immediate ? targetEnd :
            Mathf.MoveTowards(RenderSettings.fogEndDistance, targetEnd,
                Mathf.Max(0.01f, maxDistanceStep));
        RenderSettings.fogColor = immediate ? targetColor :
            Color.Lerp(RenderSettings.fogColor, targetColor,
                Mathf.Clamp01(deltaTime / Mathf.Max(0.01f, duration)));
    }

    public void Restore()
    {
        if (!_bound) return;
        _bound = false;
        RenderSettings.fog = _originalFogEnabled;
        RenderSettings.fogMode = _originalFogMode;
        RenderSettings.fogStartDistance = _originalFogStart;
        RenderSettings.fogEndDistance = _originalFogEnd;
        RenderSettings.fogColor = _originalFogColor;
        RenderSettings.ambientMode = _originalAmbientMode;
        RenderSettings.ambientLight = _originalAmbientLight;
        RenderSettings.ambientIntensity = _originalAmbientIntensity;
        RenderSettings.reflectionIntensity = _originalReflectionIntensity;
    }
}
