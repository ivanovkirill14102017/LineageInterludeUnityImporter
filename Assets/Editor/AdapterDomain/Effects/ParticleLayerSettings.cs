using System;
using System.Numerics;
using L2Viewer.SceneDomain.Models;
using L2Viewer.UnrFile;

internal sealed class ParticleLayerSettings
{
    public string Name { get; set; }
    public bool IsMeshEmitter { get; set; }
    public byte? UseDirectionAs { get; set; }
    public bool SpinParticles { get; set; }
    public string StaticMeshReference { get; set; }
    public string TextureReference { get; set; }
    public UnrFloatRange SphereRadiusRange { get; set; }
    public SceneParticleDrawStyle? DrawStyle { get; set; }
    public bool UseMeshBlendMode { get; set; }
    public bool RenderTwoSided { get; set; }
    public SceneBeamData? Beam { get; set; }
    public int? TextureUSubdivisions { get; set; }
    public int? TextureVSubdivisions { get; set; }
    public int? SubdivisionStart { get; set; }
    public int? SubdivisionEnd { get; set; }
    public bool UseRandomSubdivision { get; set; }
    public bool BlendBetweenSubdivisions { get; set; }
    public float? Opacity { get; set; }
    public float? FadeOutStartTime { get; set; }
    public bool FadeOut { get; set; }
    public float? FadeInEndTime { get; set; }
    public bool FadeIn { get; set; }
    public int? MaxParticles { get; set; }
    public UnrFloatRange? LifetimeRange { get; set; }
    public Vector3? Acceleration { get; set; }
    public UnrRangeVector? StartLocationRange { get; set; }
    public UnrRangeVector? StartSizeRange { get; set; }
    public UnrRangeVector? StartVelocityRange { get; set; }
    public UnrRangeVector? StartSpinRange { get; set; }
    public UnrRangeVector? SpinsPerSecondRange { get; set; }
    public UnrParticleColorScale[] ColorScale { get; set; } = Array.Empty<UnrParticleColorScale>();
    public UnrParticleSizeScale[] SizeScale { get; set; } = Array.Empty<UnrParticleSizeScale>();
}
