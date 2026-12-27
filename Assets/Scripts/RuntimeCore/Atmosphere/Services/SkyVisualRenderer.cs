using System;
using UnityEngine;

public sealed class SkyVisualRenderer
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");

    private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

    public void Render(SkyVisualInput input, Camera viewer, SkyTimeProfileData.Profile profile,
        Vector3 sunDirection, float elapsedSeconds)
    {
        input.GeometryRoot.position = viewer.transform.position;
        input.GeometryRoot.localScale = Vector3.one *
            (0.1f * viewer.farClipPlane / input.MaxLayerRadius);
        viewer.backgroundColor = profile.Evaluate(SkyLayerRole.SkyBox, input.Hour);

        var cloudWave = CloudWave(input, elapsedSeconds);
        foreach (var layer in input.Layers)
        {
            if (layer.Renderer == null)
                throw new InvalidOperationException("SharedSky layer renderer was lost.");

            layer.Renderer.GetPropertyBlock(_properties);
            var color = profile.Evaluate(layer.Role, input.Hour);
            if (layer.Role == SkyLayerRole.Cloud1)
            {
                color *= Mathf.Lerp(input.CloudMinimumBrightness, 1f, cloudWave);
                color.a = Mathf.Lerp(input.CloudMinimumOpacity, input.CloudMaximumOpacity, cloudWave);
                _properties.SetVector(BaseMapStId,
                    new Vector4(1f, 1f, Mathf.Repeat(elapsedSeconds * input.CloudPanRate, 1f), 0f));
            }
            _properties.SetColor(BaseColorId, color);
            layer.Renderer.SetPropertyBlock(_properties);
        }

        PositionBody(input.Sun, sunDirection, 97f, new Color(1f, 0.9f, 0.72f, 1f));
        PositionBody(input.Moon, -sunDirection, 97.2f, new Color(0.75f, 0.84f, 1f, 1f));
    }

    private static float CloudWave(SkyVisualInput input, float elapsedSeconds)
    {
        var period = input.CloudVariationPeriodSeconds;
        return 0.5f + 0.25f * Mathf.Sin(elapsedSeconds * 2f * Mathf.PI / period)
            + 0.25f * Mathf.Sin(elapsedSeconds * 2f * Mathf.PI / (period * 1.73f));
    }

    private void PositionBody(SkyCelestialBody body,
        Vector3 direction, float radius, Color tint)
    {
        body.Transform.localPosition = direction * radius;
        body.Transform.localRotation = Quaternion.LookRotation(-direction, Vector3.up);
        var visibility = Mathf.Clamp01((direction.y + 0.05f) / 0.15f);
        body.Renderer.enabled = visibility > 0f;
        body.Renderer.GetPropertyBlock(_properties);
        tint.r *= visibility;
        tint.g *= visibility;
        tint.b *= visibility;
        tint.a = visibility;
        _properties.SetColor(BaseColorId, tint);
        body.Renderer.SetPropertyBlock(_properties);
    }

    public static void Validate(SkyVisualInput input)
    {
        if (input.TimeProfiles == null)
            throw new InvalidOperationException("SharedSky time profiles are missing. Import the sky scene.");
        input.TimeProfiles.Validate();
        if (input.GeometryRoot == null || input.MaxLayerRadius <= 0f ||
            input.Layers == null || input.Layers.Length == 0)
            throw new InvalidOperationException("SharedSky scene geometry is missing. Import the sky scene.");
        if (input.Sun.Transform == null || input.Sun.Renderer == null ||
            input.Moon.Transform == null || input.Moon.Renderer == null ||
            input.CloudVariationPeriodSeconds <= 0f ||
            input.CloudMinimumOpacity > input.CloudMaximumOpacity)
            throw new InvalidOperationException("SharedSky celestial bodies or cloud settings are invalid. Import the sky scene.");
    }
}
