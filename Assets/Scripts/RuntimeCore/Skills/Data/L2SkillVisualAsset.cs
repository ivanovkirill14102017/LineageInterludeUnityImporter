using System;
using L2Viewer.SceneDomain.Models;
using UnityEngine;

[CreateAssetMenu(menuName = "L2/Imported Skill Visual", fileName = "L2SkillVisual")]
public sealed class L2SkillVisualAsset : ScriptableObject
{
    public int SkillId;
    public string DisplayName;
    public GameObject PreviewPrefab;
    public string ResolvedEffectStem;
    public string[] ResolvedEffectStems = Array.Empty<string>();
    public string[] Warnings = Array.Empty<string>();
    public L2SkillVisualTimingData[] Timings = Array.Empty<L2SkillVisualTimingData>();
    public float PreviewTargetDistance;
    public L2SkillSoundData[] Sounds = Array.Empty<L2SkillSoundData>();
    public L2MobSkillTriggerData[] MobTriggers = Array.Empty<L2MobSkillTriggerData>();
    public L2SkillVisualEffectData[] Effects = Array.Empty<L2SkillVisualEffectData>();
    public L2MobSkillVisualData[] MobVisuals = Array.Empty<L2MobSkillVisualData>();
    public L2SkillVisualStageData[] Stages = Array.Empty<L2SkillVisualStageData>();
}

[Serializable]
public sealed class L2SkillVisualTimingData
{
    public string VisualReference;
    public float HitTime;
}

[Serializable]
public sealed class L2SkillSoundData
{
    public int SkillLevel;
    public string[] SpellEffectSounds = Array.Empty<string>();
    public string[] ShotEffectSounds = Array.Empty<string>();
    public string[] ExpEffectSounds = Array.Empty<string>();
    public string[] CharacterSubSounds = Array.Empty<string>();
    public string[] CharacterThrowSounds = Array.Empty<string>();
    public float SoundVolume;
    public float SoundRadius;
}

[Serializable]
public sealed class L2MobSkillTriggerData
{
    public int NpcId;
    public int SkillId;
    public string SequenceName;
    public string SkillName;
    public string NpcName;
    public string NpcClass;
}

[Serializable]
public sealed class L2MobSkillVisualData
{
    public int NpcId;
    public string NpcClass;
    public string MeshReference;
    public string MeshPackagePath;
    public string SequenceName;
    public string SequenceCategory;
    public float SequenceDurationSeconds;
    public L2MobSkillNotifyData[] Notifies = Array.Empty<L2MobSkillNotifyData>();
}

[Serializable]
public sealed class L2MobSkillNotifyData
{
    public float Time;
    public string FunctionName;
    public string NotifyClassName;
    public string NotifyObjectName;
    public string ExtraText;
    public string EffectClassReference;
    public string EffectBone;
    public bool HasEffectAttach;
    public bool EffectAttach;
    public bool HasEffectOffsetLocation;
    public Vector3 RawEffectOffsetLocation;
    public bool HasEffectOffsetRotation;
    public Vector3 RawEffectOffsetRotation;
    public bool IsCombatImpact;
    public bool IsProjectileRelease;
    public bool IsSoundCue;
}

[Serializable]
public sealed class L2SkillVisualEffectData
{
    public string Stem;
    public L2SkillVisualPattern Pattern;
    public L2SkillVisualStageData[] Stages = Array.Empty<L2SkillVisualStageData>();
    public L2SkillVisualMechanismData[] Mechanisms = Array.Empty<L2SkillVisualMechanismData>();
    public L2SkillVisualRibbonData[] Ribbons = Array.Empty<L2SkillVisualRibbonData>();
}

public enum L2SkillVisualMechanismKind
{
    RepeatedModuleInstances,
    BoneAttachedEffect,
    TrailAttachedEffect,
    MultiTargetAction,
    DelayedAction,
    ChannelingAction,
    NativeWeaponRibbon,
    NativeReturningProjectile,
    NativePlacementRule
}

public enum L2SkillVisualMechanismOrigin
{
    SkillAction,
    NativeClientRule
}

[Serializable]
public sealed class L2SkillVisualMechanismData
{
    public L2SkillVisualMechanismKind Kind;
    public L2SkillVisualMechanismOrigin Origin;
    public string EffectReference;
    public int[] StageOrders = Array.Empty<int>();
}

public enum L2SkillVisualPattern
{
    ExplicitActionSequence,
    CasterOnly,
    CasterThenTarget,
    CasterThenTargets,
    TargetOnly,
    CasterProjectileImpact
}

[Serializable]
public sealed class L2SkillVisualRibbonData
{
    public string EffectClassName;
    public L2SkillVisualNativeRule Rule;
    public int AfterStageOrder;
    public float ScaleMultiplier;
}

[Serializable]
public sealed class L2SkillVisualStageData
{
    public int StageOrder;
    public L2SkillVisualStagePlaybackRole PlaybackRole;
    public L2SkillVisualPlacementData Placement;
    public string ObjectName;
    public string SuperClassName;
    public bool IsProjectile;
    public L2ResourceReferenceData StageReference;
    public L2ResourceLocationData StageResource;
    public L2ResourceReferenceData[] EmitterReferences = Array.Empty<L2ResourceReferenceData>();
    public L2ResourceLocationData[] EmitterResources = Array.Empty<L2ResourceLocationData>();
    public L2SkillVisualLayerData[] Layers = Array.Empty<L2SkillVisualLayerData>();
}

[Serializable]
public sealed class L2SkillVisualPlacementData
{
    public L2SkillVisualNativeRule NativeRule;
    public string VisualReference;
    public L2SkillVisualPhase Phase;
    public int SpecificStage;
    public L2SkillEffectAttachMethod AttachOn;
    public string AttachBoneName;
    public Vector3 Offset;
    public bool SpawnOnTarget;
    public bool ReturnsToCaster;
    public bool RelativeToCylinder;
    public bool UseCharacterRotation;
    public bool Absolute;
    public bool OnMultiTarget;
    public bool SizeScale;
    public float SpawnDelay;
    public ProjectileMotionData ProjectileMotion;
}

public enum L2SkillVisualNativeRule
{
    None,
    CasterRightHand,
    CasterLeftHand,
    TargetLeftArm,
    TargetOriginTowardCasterTwoRadii,
    CasterForwardRadiusOverOnePointFive,
    CasterRightHandRibbonSet,
    CasterForwardRadiusUpperThird
}

public enum L2SkillVisualPhase
{
    Casting = 0,
    Channeling = 1,
    Preshot = 2,
    Shot = 3,
    Explosion = 4
}

public enum L2SkillEffectAttachMethod : byte
{
    None = 0,
    RightHand = 1,
    LeftHand = 2,
    BoneSpecified = 3,
    AliasSpecified = 4,
    Trail = 5,
    RightFoot = 6,
    LeftFoot = 7
}

[Serializable]
public sealed class L2SkillVisualLayerData
{
    public int ExportIndex;
    public string ObjectName;
    public string ClassName;
    public string LayerName;
    public L2ResourceReferenceData LayerReference;
    public L2ResourceLocationData LayerResource;
    public string StaticMeshReference;
    public L2ResourceReferenceData StaticMeshResourceReference;
    public L2ResourceLocationData StaticMeshResource;
    public L2SkillVisualMeshPartData[] MeshParts = Array.Empty<L2SkillVisualMeshPartData>();
    public string TextureReference;
    public bool HasDrawStyle;
    public SceneParticleDrawStyle DrawStyle;
    public bool UseMeshBlendMode;
    public bool RenderTwoSided;
    public bool HasTextureUSubdivisions;
    public int TextureUSubdivisions;
    public bool HasTextureVSubdivisions;
    public int TextureVSubdivisions;
    public bool HasSubdivisionStart;
    public int SubdivisionStart;
    public bool HasSubdivisionEnd;
    public int SubdivisionEnd;
    public bool UseRandomSubdivision;
    public bool BlendBetweenSubdivisions;
    public L2ResourceReferenceData TextureResourceReference;
    public L2ResourceLocationData TextureResource;
    public bool HasOpacity;
    public float Opacity;
    public bool HasFadeOutStartTime;
    public float FadeOutStartTime;
    public bool FadeOut;
    public bool HasFadeInEndTime;
    public float FadeInEndTime;
    public bool FadeIn;
    public bool HasMaxParticles;
    public int MaxParticles;
    public bool HasLifetimeRange;
    public L2FloatRangeData LifetimeRange;
    public bool HasAcceleration;
    public Vector3 Acceleration;
    public bool HasStartLocationRange;
    public L2RangeVectorData StartLocationRange;
    public bool HasStartSizeRange;
    public L2RangeVectorData StartSizeRange;
    public bool HasStartVelocityRange;
    public L2RangeVectorData StartVelocityRange;
    public bool HasStartSpinRange;
    public L2RangeVectorData StartSpinRange;
    public bool HasSpinsPerSecondRange;
    public L2RangeVectorData SpinsPerSecondRange;
    public L2ParticleColorScaleData[] ColorScale = Array.Empty<L2ParticleColorScaleData>();
    public L2ParticleSizeScaleData[] SizeScale = Array.Empty<L2ParticleSizeScaleData>();
}

[Serializable]
public sealed class L2SkillVisualMeshPartData
{
    public int SubMeshIndex;
    public int MaterialId;
    public int TriangleCount;
    public string MaterialReference;
    public L2ResourceLocationData MaterialResource;
    public string PrimaryTextureReference;
    public L2ResourceLocationData PrimaryTextureResource;
}

[Serializable]
public sealed class L2ResourceReferenceData
{
    public string Reference;
    public string ClassName;
    public string PackageName;
    public string ObjectName;
}

[Serializable]
public sealed class L2ResourceLocationData
{
    public string Reference;
    public string ClassName;
    public string PackageName;
    public string ObjectName;
    public string PackagePath;
    public string ClientRelativePath;
    public string Uri;
}

[Serializable]
public sealed class L2FloatRangeData
{
    public float Min;
    public float Max;
}

[Serializable]
public sealed class L2RangeVectorData
{
    public L2FloatRangeData X;
    public L2FloatRangeData Y;
    public L2FloatRangeData Z;
}

[Serializable]
public sealed class L2ParticleColorScaleData
{
    public int ArrayIndex;
    public int Type;
    public string StructName;
    public bool HasRelativeTime;
    public float RelativeTime;
    public bool HasColor;
    public Color32 Color;
}

[Serializable]
public sealed class L2ParticleSizeScaleData
{
    public int ArrayIndex;
    public int Type;
    public string StructName;
    public bool HasRelativeTime;
    public float RelativeTime;
    public bool HasRelativeSize;
    public float RelativeSize;
}
