using System;
using UnityEngine;

[Serializable]
public struct SkyLayerBinding
{
    public SkyLayerRole Role;
    public Renderer Renderer;
}

[Serializable]
public struct SkyCelestialBody
{
    public Transform Transform;
    public Renderer Renderer;
}

public readonly struct SkyVisualInput
{
    public SkyVisualInput(SkyTimeProfileData timeProfiles, Transform geometryRoot,
        float maxLayerRadius, SkyLayerBinding[] layers, SkyCelestialBody sun,
        SkyCelestialBody moon, float cloudPanRate, float cloudMinimumOpacity,
        float cloudMaximumOpacity, float cloudMinimumBrightness,
        float cloudVariationPeriodSeconds, int environmentType, float hour)
    {
        TimeProfiles = timeProfiles;
        GeometryRoot = geometryRoot;
        MaxLayerRadius = maxLayerRadius;
        Layers = layers;
        Sun = sun;
        Moon = moon;
        CloudPanRate = cloudPanRate;
        CloudMinimumOpacity = cloudMinimumOpacity;
        CloudMaximumOpacity = cloudMaximumOpacity;
        CloudMinimumBrightness = cloudMinimumBrightness;
        CloudVariationPeriodSeconds = cloudVariationPeriodSeconds;
        EnvironmentType = environmentType;
        Hour = hour;
    }

    public SkyTimeProfileData TimeProfiles { get; }
    public Transform GeometryRoot { get; }
    public float MaxLayerRadius { get; }
    public SkyLayerBinding[] Layers { get; }
    public SkyCelestialBody Sun { get; }
    public SkyCelestialBody Moon { get; }
    public float CloudPanRate { get; }
    public float CloudMinimumOpacity { get; }
    public float CloudMaximumOpacity { get; }
    public float CloudMinimumBrightness { get; }
    public float CloudVariationPeriodSeconds { get; }
    public int EnvironmentType { get; }
    public float Hour { get; }
}
