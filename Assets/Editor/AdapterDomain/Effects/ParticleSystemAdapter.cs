#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using L2Viewer.SceneDomain.Models;
using L2Viewer.SceneDomain.Services;
using L2Viewer.SceneDomain.Services.MaterialServices;
using L2Viewer.UnrFile;
using UnityEditor;
using UnityEngine;
using NumericsVector3 = System.Numerics.Vector3;
using Object = UnityEngine.Object;

internal static class ParticleSystemAdapter
{
    private const float UnrealToUnityScale = L2WorldScale.BakeUnrealToUnityScale;
    private const float NeutralParticleStartSize = 1f;

    internal static void ConfigureLayerParticleSystem(
        ParticleSystem particleSystem,
        ParticleLayerSettings layer,
        Material material,
        ParticleSystemRenderSpace alignment,
        bool oneShot,
        bool receiveShadows, bool suppressSpecular)
    {
        var isMeshEmitter = layer.IsMeshEmitter;
        var lifetimeMin = layer.LifetimeRange?.Min ?? 1f;
        var lifetimeMax = Math.Max(lifetimeMin, layer.LifetimeRange?.Max ?? lifetimeMin);
        var maxParticles = Math.Max(1, layer.MaxParticles ?? 32);

        var main = particleSystem.main;
        main.loop = !oneShot;
        main.playOnAwake = true;
        main.duration = Math.Max(0.1f, lifetimeMax);
        main.maxParticles = maxParticles;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Local;
        var minSeconds = Math.Max(0.01f, lifetimeMin);
        var maxSeconds = Math.Max(0.01f, lifetimeMax);
        main.startLifetime = minSeconds == maxSeconds
            ? new ParticleSystem.MinMaxCurve(minSeconds)
            : new ParticleSystem.MinMaxCurve(minSeconds, maxSeconds);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0f);
        ConfigureStartSize(main, layer.StartSizeRange, isMeshEmitter);
        ConfigureStartRotation(main, layer.StartSpinRange, isMeshEmitter);
        main.startColor = BuildStartColor(layer.Opacity, layer.ColorScale, applyOpacity: !ShouldDriveAlphaOverLifetime(layer));

        var emission = particleSystem.emission;
        emission.enabled = true;
        emission.rateOverTime = oneShot
            ? 0f
            : Math.Max(1f, maxParticles / Math.Max(0.1f, (lifetimeMin + lifetimeMax) * 0.5f));
        if (oneShot)
        {
            if (maxParticles > short.MaxValue)
                throw new NotSupportedException($"One-shot emitter '{layer.Name}' has {maxParticles} particles, which exceeds Unity's burst limit.");
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)maxParticles) });
        }

        ConfigureShape(particleSystem.shape, layer.StartLocationRange);
        if (layer.StartLocationRange == null && layer.SphereRadiusRange != null)
        {
            var shape = particleSystem.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = Math.Max(Math.Abs(layer.SphereRadiusRange.Min), Math.Abs(layer.SphereRadiusRange.Max)) * UnrealToUnityScale;
        }
        ConfigureVelocityOverLifetime(particleSystem.velocityOverLifetime, layer.StartVelocityRange);
        ConfigureForceOverLifetime(particleSystem.forceOverLifetime, layer.Acceleration);
        ParticleTextureSheetAdapter.Configure(particleSystem.textureSheetAnimation, layer);
        ConfigureColorOverLifetime(
            particleSystem.colorOverLifetime,
            layer.Opacity,
            layer.ColorScale,
            layer.FadeIn ? layer.FadeInEndTime : null,
            layer.FadeOut ? layer.FadeOutStartTime : null,
            lifetimeMax);
        ConfigureSizeOverLifetime(particleSystem.sizeOverLifetime, layer.SizeScale);
        ConfigureRotationOverLifetime(particleSystem.rotationOverLifetime, layer.SpinParticles ? layer.SpinsPerSecondRange : null, isMeshEmitter);

        var renderer = particleSystem.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.alignment = alignment;
        renderer.sortMode = ParticleSystemSortMode.Distance;
        renderer.minParticleSize = 0.0001f;
        renderer.maxParticleSize = 0.5f;
        if (layer.Beam != null)
        {
            OffsetBeamParticleAdapter.Configure(particleSystem, layer.Beam,
                layer.StartSizeRange ?? throw new InvalidOperationException("Beam has no width range."), receiveShadows, suppressSpecular);
        }
    }

    private static void ConfigureShape(ParticleSystem.ShapeModule shape, UnrRangeVector? startLocationRange)
    {
        if (startLocationRange == null)
        {
            shape.enabled = false;
            return;
        }

        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.position = ConvertUnrealPosition(new NumericsVector3(
            (startLocationRange.X.Min + startLocationRange.X.Max) * 0.5f,
            (startLocationRange.Y.Min + startLocationRange.Y.Max) * 0.5f,
            (startLocationRange.Z.Min + startLocationRange.Z.Max) * 0.5f));
        shape.scale = new Vector3(
            Math.Abs(startLocationRange.X.Max - startLocationRange.X.Min) * UnrealToUnityScale,
            Math.Abs(startLocationRange.Z.Max - startLocationRange.Z.Min) * UnrealToUnityScale,
            Math.Abs(startLocationRange.Y.Max - startLocationRange.Y.Min) * UnrealToUnityScale);
    }

    private static void ConfigureVelocityOverLifetime(ParticleSystem.VelocityOverLifetimeModule velocity, UnrRangeVector? startVelocityRange)
    {
        if (startVelocityRange == null)
        {
            velocity.enabled = false;
            return;
        }

        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(
            startVelocityRange.X.Min * UnrealToUnityScale,
            startVelocityRange.X.Max * UnrealToUnityScale);
        velocity.y = new ParticleSystem.MinMaxCurve(
            startVelocityRange.Z.Min * UnrealToUnityScale,
            startVelocityRange.Z.Max * UnrealToUnityScale);
        velocity.z = new ParticleSystem.MinMaxCurve(
            startVelocityRange.Y.Min * UnrealToUnityScale,
            startVelocityRange.Y.Max * UnrealToUnityScale);
    }

    private static void ConfigureForceOverLifetime(ParticleSystem.ForceOverLifetimeModule force, NumericsVector3? acceleration)
    {
        if (acceleration == null)
        {
            force.enabled = false;
            return;
        }

        var converted = ConvertUnrealPosition(acceleration.Value);
        force.enabled = true;
        force.space = ParticleSystemSimulationSpace.Local;
        force.x = converted.x;
        force.y = converted.y;
        force.z = converted.z;
    }

    private static void ConfigureColorOverLifetime(
        ParticleSystem.ColorOverLifetimeModule colorOverLifetime,
        float? opacity,
        UnrParticleColorScale[] colorScale,
        float? fadeInEndTime,
        float? fadeOutStartTime,
        float lifetimeMax)
    {
        if ((colorScale == null || colorScale.Length == 0) && !fadeInEndTime.HasValue && !fadeOutStartTime.HasValue)
        {
            colorOverLifetime.enabled = false;
            return;
        }

        var gradient = new Gradient();
        var sortedScale = (colorScale ?? Array.Empty<UnrParticleColorScale>())
            .Where(x => x.Color != null && x.RelativeTime.HasValue)
            .OrderBy(x => x.RelativeTime!.Value)
            .ToArray();

        var colorKeys = new List<GradientColorKey>();
        var alphaKeys = new List<GradientAlphaKey>();
        if (sortedScale.Length == 0)
        {
            colorKeys.Add(new GradientColorKey(Color.white, 0f));
            colorKeys.Add(new GradientColorKey(Color.white, 1f));
        }
        else
        {
            foreach (var entry in sortedScale)
            {
                var color = ToUnityColor(entry.Color!);
                colorKeys.Add(new GradientColorKey(new Color(color.r, color.g, color.b, 1f), Mathf.Clamp01(entry.RelativeTime!.Value)));
                alphaKeys.Add(new GradientAlphaKey(color.a * Mathf.Clamp01(opacity ?? 1f), Mathf.Clamp01(entry.RelativeTime!.Value)));
            }
        }

        if (alphaKeys.Count == 0)
        {
            alphaKeys.Add(new GradientAlphaKey(Mathf.Clamp01(opacity ?? 1f), 0f));
            alphaKeys.Add(new GradientAlphaKey(Mathf.Clamp01(opacity ?? 1f), 1f));
        }

        if (fadeInEndTime.HasValue && lifetimeMax > 0f)
        {
            var fadeInTime = Mathf.Clamp01(fadeInEndTime.Value / lifetimeMax);
            alphaKeys.Add(new GradientAlphaKey(0f, 0f));
            alphaKeys.Add(new GradientAlphaKey(Mathf.Clamp01(opacity ?? 1f), fadeInTime));
        }

        if (fadeOutStartTime.HasValue && lifetimeMax > 0f)
        {
            var fadeOutTime = Mathf.Clamp01(fadeOutStartTime.Value / lifetimeMax);
            alphaKeys.Add(new GradientAlphaKey(Mathf.Clamp01(opacity ?? 1f), fadeOutTime));
            alphaKeys.Add(new GradientAlphaKey(0f, 1f));
        }

        gradient.SetKeys(NormalizeGradientColorKeys(colorKeys), NormalizeGradientAlphaKeys(alphaKeys));
        colorOverLifetime.enabled = true;
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);
    }

    private static void ConfigureSizeOverLifetime(ParticleSystem.SizeOverLifetimeModule sizeOverLifetime, UnrParticleSizeScale[]? sizeScale)
    {
        var entries = (sizeScale ?? Array.Empty<UnrParticleSizeScale>())
            .Where(x => x.RelativeTime.HasValue && x.RelativeSize.HasValue)
            .OrderBy(x => x.RelativeTime!.Value)
            .ToArray();
        if (entries.Length == 0)
        {
            sizeOverLifetime.enabled = false;
            return;
        }

        var curve = new AnimationCurve(entries
            .Select(x => new Keyframe(Mathf.Clamp01(x.RelativeTime!.Value), Math.Max(0f, x.RelativeSize!.Value)))
            .ToArray());
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);
    }

    private static void ConfigureRotationOverLifetime(
        ParticleSystem.RotationOverLifetimeModule rotationOverLifetime,
        UnrRangeVector? spinsPerSecondRange,
        bool isMeshEmitter)
    {
        if (spinsPerSecondRange == null)
        {
            rotationOverLifetime.enabled = false;
            return;
        }

        var spin = new ParticleSystem.MinMaxCurve(
            ComputeDominantAxisValue(spinsPerSecondRange, useMax: false) * Mathf.PI * 2f,
            ComputeDominantAxisValue(spinsPerSecondRange, useMax: true) * Mathf.PI * 2f);

        rotationOverLifetime.enabled = true;
        rotationOverLifetime.separateAxes = isMeshEmitter;
        if (isMeshEmitter)
        {
            // The source X spin of horizontal skill meshes (for example m_u003_a) is around Unity's up axis.
            rotationOverLifetime.x = BuildAxisRotationCurve(spinsPerSecondRange.Z);
            rotationOverLifetime.y = BuildAxisRotationCurve(spinsPerSecondRange.X);
            rotationOverLifetime.z = BuildAxisRotationCurve(spinsPerSecondRange.Y);
        }
        else
        {
            rotationOverLifetime.z = spin;
        }
    }

    private static void ConfigureStartSize(
        ParticleSystem.MainModule main,
        UnrRangeVector? range,
        bool isMeshEmitter)
    {
        if (!isMeshEmitter)
        {
            main.startSize3D = false;
            main.startSize = BuildSizeCurve(range, NeutralParticleStartSize, NeutralParticleStartSize);
            return;
        }

        main.startSize3D = true;
        if (range == null)
        {
            main.startSizeX = new ParticleSystem.MinMaxCurve(NeutralParticleStartSize);
            main.startSizeY = new ParticleSystem.MinMaxCurve(NeutralParticleStartSize);
            main.startSizeZ = new ParticleSystem.MinMaxCurve(NeutralParticleStartSize);
            return;
        }

        // MeshEmitter StartSizeRange is a dimensionless mesh multiplier. The mesh
        // vertices already contain the Unreal-to-Unity world scale.
        main.startSizeX = BuildMeshSizeCurve(range.X);
        main.startSizeY = BuildMeshSizeCurve(range.Z);
        main.startSizeZ = BuildMeshSizeCurve(range.Y);
    }

    private static ParticleSystem.MinMaxCurve BuildMeshSizeCurve(UnrFloatRange range)
    {
        var first = Math.Max(0.001f, Math.Abs(range.Min));
        var second = Math.Max(0.001f, Math.Abs(range.Max));
        return new ParticleSystem.MinMaxCurve(Math.Min(first, second), Math.Max(first, second));
    }

    private static void ConfigureStartRotation(
        ParticleSystem.MainModule main,
        UnrRangeVector? range,
        bool isMeshEmitter)
    {
        if (!isMeshEmitter)
        {
            main.startRotation3D = false;
            main.startRotation = BuildRotationCurve(range);
            return;
        }

        main.startRotation3D = true;
        main.startRotationX = BuildAxisRotationCurve(range?.Z);
        main.startRotationY = BuildAxisRotationCurve(range?.X);
        main.startRotationZ = BuildAxisRotationCurve(range?.Y);
    }

    private static ParticleSystem.MinMaxCurve BuildSizeCurve(UnrRangeVector? range, float fallbackMin, float fallbackMax)
    {
        if (range == null)
        {
            return new ParticleSystem.MinMaxCurve(fallbackMin, fallbackMax);
        }

        return new ParticleSystem.MinMaxCurve(
            Math.Max(0.001f, ComputeScalarRangeValue(range, useMax: false) * UnrealToUnityScale),
            Math.Max(0.001f, ComputeScalarRangeValue(range, useMax: true) * UnrealToUnityScale));
    }

    private static ParticleSystem.MinMaxCurve BuildRotationCurve(UnrRangeVector? range)
    {
        if (range == null)
        {
            return new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        var min = ComputeDominantAxisValue(range, useMax: false) * Mathf.PI * 2f;
        var max = ComputeDominantAxisValue(range, useMax: true) * Mathf.PI * 2f;
        return new ParticleSystem.MinMaxCurve(min, max);
    }

    private static ParticleSystem.MinMaxCurve BuildAxisRotationCurve(UnrFloatRange? range)
    {
        return range == null
            ? new ParticleSystem.MinMaxCurve(0f)
            : new ParticleSystem.MinMaxCurve(-range.Max * Mathf.PI * 2f, -range.Min * Mathf.PI * 2f);
    }

    private static Color BuildStartColor(float? opacity, UnrParticleColorScale[] colorScale, bool applyOpacity)
    {
        var firstColor = colorScale != null && colorScale.Length > 0 ? colorScale[0].Color : null;
        if (firstColor != null)
        {
            var color = ToUnityColor(firstColor);
            if (applyOpacity)
            {
                color.a *= opacity ?? 1f;
            }

            return color;
        }

        return new Color(1f, 1f, 1f, applyOpacity ? Mathf.Clamp01(opacity ?? 1f) : 1f);
    }

    private static bool ShouldDriveAlphaOverLifetime(ParticleLayerSettings layer)
    {
        return (layer.ColorScale != null && layer.ColorScale.Length > 0) || layer.FadeInEndTime.HasValue || layer.FadeOutStartTime.HasValue;
    }

    private static GradientColorKey[] NormalizeGradientColorKeys(IEnumerable<GradientColorKey> keys)
    {
        var ordered = keys
            .GroupBy(x => Mathf.Clamp01(x.time))
            .OrderBy(x => x.Key)
            .Select(x => new GradientColorKey(x.Last().color, x.Key))
            .ToList();
        if (ordered.Count == 0)
        {
            ordered.Add(new GradientColorKey(Color.white, 0f));
            ordered.Add(new GradientColorKey(Color.white, 1f));
        }

        return DownsampleGradientKeys(
            ordered,
            maxKeys: 8,
            firstFactory: key => new GradientColorKey(key.color, key.time),
            lastFactory: key => new GradientColorKey(key.color, key.time),
            middleFactory: key => new GradientColorKey(key.color, key.time));
    }

    private static GradientAlphaKey[] NormalizeGradientAlphaKeys(IEnumerable<GradientAlphaKey> keys)
    {
        var ordered = keys
            .GroupBy(x => Mathf.Clamp01(x.time))
            .OrderBy(x => x.Key)
            .Select(x => new GradientAlphaKey(x.Last().alpha, x.Key))
            .ToList();
        if (ordered.Count == 0)
        {
            ordered.Add(new GradientAlphaKey(1f, 0f));
            ordered.Add(new GradientAlphaKey(1f, 1f));
        }

        return DownsampleGradientKeys(
            ordered,
            maxKeys: 8,
            firstFactory: key => new GradientAlphaKey(key.alpha, key.time),
            lastFactory: key => new GradientAlphaKey(key.alpha, key.time),
            middleFactory: key => new GradientAlphaKey(key.alpha, key.time));
    }

    private static TKey[] DownsampleGradientKeys<TKey>(
        IReadOnlyList<TKey> ordered,
        int maxKeys,
        Func<TKey, TKey> firstFactory,
        Func<TKey, TKey> lastFactory,
        Func<TKey, TKey> middleFactory)
    {
        if (ordered.Count <= maxKeys)
        {
            return ordered.ToArray();
        }

        var result = new List<TKey>(maxKeys)
        {
            firstFactory(ordered[0])
        };

        var middleSlots = maxKeys - 2;
        for (var i = 0; i < middleSlots; i++)
        {
            var sampleIndex = 1 + (int)Math.Round((ordered.Count - 3) * (i / (double)Math.Max(1, middleSlots - 1)));
            result.Add(middleFactory(ordered[sampleIndex]));
        }

        result.Add(lastFactory(ordered[ordered.Count - 1]));
        return result.ToArray();
    }

    private static float ComputeScalarRangeValue(UnrRangeVector range, bool useMax)
    {
        var x = useMax ? range.X.Max : range.X.Min;
        var y = useMax ? range.Y.Max : range.Y.Min;
        var z = useMax ? range.Z.Max : range.Z.Min;
        return Math.Max(Math.Abs(x), Math.Max(Math.Abs(y), Math.Abs(z)));
    }

    private static float ComputeDominantAxisValue(UnrRangeVector range, bool useMax)
    {
        var x = useMax ? range.X.Max : range.X.Min;
        var y = useMax ? range.Y.Max : range.Y.Min;
        var z = useMax ? range.Z.Max : range.Z.Min;

        var absX = Math.Abs(x);
        var absY = Math.Abs(y);
        var absZ = Math.Abs(z);
        if (absX >= absY && absX >= absZ)
        {
            return x;
        }

        if (absY >= absX && absY >= absZ)
        {
            return y;
        }

        return z;
    }

    private static Vector3 ConvertUnrealPosition(NumericsVector3 raw)
    {
        return new Vector3(raw.X * UnrealToUnityScale, raw.Z * UnrealToUnityScale, raw.Y * UnrealToUnityScale);
    }

    private static Color ToUnityColor(UnrFileColor color)
    {
        return new Color32(color.R, color.G, color.B, color.A);
    }

}
