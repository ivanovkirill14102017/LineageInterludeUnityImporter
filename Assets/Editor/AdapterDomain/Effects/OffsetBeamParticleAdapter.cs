using System;
using L2Viewer.SceneDomain.Models;
using L2Viewer.UnrFile;
using UnityEngine;

internal static class OffsetBeamParticleAdapter
{
    public static void Configure(ParticleSystem particle, SceneBeamData beam, UnrRangeVector widthRange, bool receiveShadows, bool suppressSpecular)
    {
        var offset = OffsetBeamResourceAdapter.ResolveVerticalOffset(beam);

        var main = particle.main;
        var widthMin = Mathf.Min(widthRange.X.Min, widthRange.X.Max) * L2WorldScale.BakeUnrealToUnityScale;
        var widthMax = Mathf.Max(widthRange.X.Min, widthRange.X.Max) * L2WorldScale.BakeUnrealToUnityScale;
        if (float.IsNaN(widthMin) || float.IsInfinity(widthMin) ||
            float.IsNaN(widthMax) || float.IsInfinity(widthMax) || widthMin < 0f)
            throw new InvalidOperationException("Beam width must be finite and nonnegative.");
        main.startSize3D = true;
        main.startSizeX = widthMin == widthMax
            ? new ParticleSystem.MinMaxCurve(widthMin)
            : new ParticleSystem.MinMaxCurve(widthMin, widthMax);
        main.startSizeY = Mathf.Abs(offset.y);
        main.startSizeZ = 1f;
        if (beam.StartVelocityRange != null)
        {
            var velocity = particle.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = ConvertVelocity(beam.StartVelocityRange.X);
            velocity.y = ConvertVelocity(beam.StartVelocityRange.Z);
            velocity.z = ConvertVelocity(beam.StartVelocityRange.Y);
        }
        main.startRotation3D = false;
        main.startRotation = 0f;
        var shape = particle.shape;
        var centerOffset = beam.StartLocationOffset.TransformFromUnrealToUnityWithScale() + offset * 0.5f;
        if (!shape.enabled && centerOffset != Vector3.zero)
        {
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = Vector3.zero;
        }
        shape.position += centerOffset;

        var renderer = particle.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.VerticalBillboard;
        renderer.minParticleSize = 0f;
        renderer.maxParticleSize = 1f;
        renderer.mesh = null;
        renderer.sharedMaterial = OffsetBeamResourceAdapter.ResolveMaterial(renderer.sharedMaterial, beam, offset.y < 0f,
            receiveShadows, suppressSpecular);
        renderer.receiveShadows = receiveShadows;
        ConfigureEmission(particle, beam);
    }

    private static ParticleSystem.MinMaxCurve ConvertVelocity(UnrFloatRange range)
    {
        var min = Mathf.Min(range.Min, range.Max) * L2WorldScale.BakeUnrealToUnityScale;
        var max = Mathf.Max(range.Min, range.Max) * L2WorldScale.BakeUnrealToUnityScale;
        return min == max ? new ParticleSystem.MinMaxCurve(min) : new ParticleSystem.MinMaxCurve(min, max);
    }

    private static void ConfigureEmission(ParticleSystem particle, SceneBeamData beam)
    {
        var main = particle.main;
        var emission = particle.emission;
        if (beam.InitialParticlesPerSecond.HasValue)
        {
            var rate = beam.InitialParticlesPerSecond.Value;
            if (float.IsNaN(rate) || float.IsInfinity(rate) || rate < 0f)
                throw new InvalidOperationException("Beam initial particle rate must be finite and nonnegative.");
            emission.rateOverTime = rate;
        }
        if (beam.AutomaticInitialSpawning.HasValue)
        {
            if (beam.AutomaticInitialSpawning.Value && main.maxParticles > short.MaxValue)
                throw new NotSupportedException("Beam initial burst exceeds Unity's particle count limit.");
            emission.SetBursts(beam.AutomaticInitialSpawning.Value
                ? new[] { new ParticleSystem.Burst(0f, (short)main.maxParticles) }
                : Array.Empty<ParticleSystem.Burst>());
        }
        if (beam.RespawnDeadParticles == false)
        {
            main.loop = false;
            if (beam.AutomaticInitialSpawning == true)
                emission.rateOverTime = 0f;
            else if (beam.InitialParticlesPerSecond > 0f)
                main.duration = main.maxParticles / beam.InitialParticlesPerSecond.Value;
        }
        else if (beam.RespawnDeadParticles == true)
        {
            main.loop = true;
        }
    }
}
