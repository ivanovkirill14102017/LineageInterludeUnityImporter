using System;
using L2Viewer.SceneDomain.Models;
using L2Viewer.UnrFile;

internal static class ParticleLayerAdapter
{
    public static ParticleLayerSettings Adapt(SceneParticleLayerData source)
    {
        if (!(source is SceneColorScaledParticleLayerData timed))
            throw new NotSupportedException($"Unsupported particle layer {source.GetType().Name}.");
        var result = new ParticleLayerSettings
        {
            Name = source.Name,
            Opacity = timed.Opacity, MaxParticles = timed.MaxParticles,
            LifetimeRange = timed.LifetimeRange, FadeOut = timed.FadeOut,
            FadeOutStartTime = timed.FadeOutStartTime, ColorScale = timed.ColorScale
        };
        if (source is SceneFadeInParticleLayerData fade)
        {
            result.FadeIn = fade.FadeIn;
            result.FadeInEndTime = fade.FadeInEndTime;
        }
        switch (source)
        {
            case SceneSpriteEmitterLayerData sprite:
                result.ColorScale = sprite.UseColorScale ? sprite.ColorScale : Array.Empty<UnrParticleColorScale>();
                result.TextureReference = sprite.TextureReference;
                result.DrawStyle = sprite.DrawStyle;
                result.UseDirectionAs = sprite.UseDirectionAs;
                result.Acceleration = sprite.Acceleration;
                result.StartSizeRange = sprite.StartSizeRange;
                result.StartVelocityRange = sprite.StartVelocityRange;
                result.StartSpinRange = sprite.StartSpinRange;
                result.SpinsPerSecondRange = sprite.SpinsPerSecondRange;
                result.SpinParticles = sprite.SpinParticles;
                result.SizeScale = sprite.UseSizeScale ? sprite.SizeScale : Array.Empty<UnrParticleSizeScale>();
                result.TextureUSubdivisions = sprite.TextureUSubdivisions;
                result.TextureVSubdivisions = sprite.TextureVSubdivisions;
                result.SubdivisionStart = sprite.SubdivisionStart;
                result.SubdivisionEnd = sprite.SubdivisionEnd;
                result.UseRandomSubdivision = sprite.UseRandomSubdivision;
                result.BlendBetweenSubdivisions = sprite.BlendBetweenSubdivisions;
                break;
            case SceneMeshEmitterLayerData mesh:
                result.IsMeshEmitter = true;
                result.StaticMeshReference = mesh.StaticMeshReference;
                result.DrawStyle = mesh.DrawStyle;
                result.UseMeshBlendMode = mesh.UseMeshBlendMode;
                result.RenderTwoSided = mesh.RenderTwoSided;
                result.StartSizeRange = mesh.StartSizeRange;
                result.StartVelocityRange = mesh.StartVelocityRange;
                result.StartSpinRange = mesh.StartSpinRange;
                result.SpinsPerSecondRange = mesh.SpinsPerSecondRange;
                result.SpinParticles = mesh.SpinParticles;
                result.SizeScale = mesh.SizeScale;
                break;
            case SceneBeamEmitterLayerData beam:
                result.TextureReference = beam.TextureReference;
                result.Beam = beam.Beam;
                result.StartSizeRange = beam.StartSizeRange;
                result.StartLocationRange = beam.StartLocationRange;
                result.SphereRadiusRange = beam.SphereRadiusRange;
                break;
            case SceneVertMeshEmitterLayerData vertex:
                throw new NotSupportedException($"Vertex mesh particle layer '{vertex.Name}' requires animated mesh support.");
            default:
                throw new NotSupportedException($"Unsupported particle layer {source.GetType().Name}.");
        }
        return result;
    }
}
