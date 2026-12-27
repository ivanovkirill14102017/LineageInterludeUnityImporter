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

internal static class SkillVisualAssetMapper
{
    private const SceneParticleDrawStyle DefaultParticleDrawStyle = SceneParticleDrawStyle.Translucent;

    internal static L2SkillVisualAsset CreateSkillVisualAsset(SceneSkillVisualData data)
    {
        return new L2SkillVisualAsset
        {
            SkillId = data.SkillId,
            DisplayName = ResolveDisplayName(data),
            ResolvedEffectStem = data.ResolvedEffectStem ?? string.Empty,
            ResolvedEffectStems = data.ResolvedEffectStems?.ToArray() ?? Array.Empty<string>(),
            Warnings = data.Warnings?.ToArray() ?? Array.Empty<string>(),
            Timings = BuildTimings(data),
            PreviewTargetDistance = ResolvePreviewTargetDistance(data),
            Sounds = data.Sounds?.Select(ConvertSound).ToArray() ?? Array.Empty<L2SkillSoundData>(),
            MobTriggers = data.MobTriggers?.Select(ConvertMobTrigger).ToArray() ?? Array.Empty<L2MobSkillTriggerData>(),
            Effects = data.Effects?.Select(ConvertEffect).ToArray() ?? Array.Empty<L2SkillVisualEffectData>(),
            MobVisuals = data.MobVisuals?.Select(ConvertMobVisual).ToArray() ?? Array.Empty<L2MobSkillVisualData>(),
            Stages = data.Stages?.Select(ConvertStage).ToArray() ?? Array.Empty<L2SkillVisualStageData>()
        };
    }

    private static L2SkillVisualTimingData[] BuildTimings(SceneSkillVisualData data)
    {
        return data.Effects.Select(effect =>
        {
            var native = string.Equals(effect.Stem, $"native.skill.{data.SkillId}", StringComparison.OrdinalIgnoreCase);
            var visualReference = native ? effect.Stem : $"skill.{effect.Stem}";
            var level = data.Levels
                .Where(x => native || string.Equals(x.DescriptionToken, visualReference, StringComparison.OrdinalIgnoreCase))
                .OrderBy(x => x.SkillLevel)
                .FirstOrDefault();
            if (level == null)
                throw new InvalidOperationException($"Skill {data.SkillId} visual '{visualReference}' has no matching skillgrp.dat entry.");
            return new L2SkillVisualTimingData
            {
                VisualReference = visualReference,
                HitTime = level.HitTime
            };
        }).ToArray();
    }

    internal static float ResolvePreviewTargetDistance(SceneSkillVisualData data)
    {
        var castRange = data.Levels
            .Where(x => x.CastRange > 0)
            .OrderBy(x => x.SkillLevel)
            .Select(x => x.CastRange)
            .FirstOrDefault();
        return castRange > 0
            ? Mathf.Clamp(castRange * L2WorldScale.BakeUnrealToUnityScale, 1.5f, 12f)
            : 0f;
    }

    private static L2SkillSoundData ConvertSound(SceneSkillSoundData value)
    {
        return new L2SkillSoundData
        {
            SkillLevel = value.SkillLevel,
            SpellEffectSounds = value.SpellEffectSounds?.ToArray() ?? Array.Empty<string>(),
            ShotEffectSounds = value.ShotEffectSounds?.ToArray() ?? Array.Empty<string>(),
            ExpEffectSounds = value.ExpEffectSounds?.ToArray() ?? Array.Empty<string>(),
            CharacterSubSounds = value.CharacterSubSounds?.ToArray() ?? Array.Empty<string>(),
            CharacterThrowSounds = value.CharacterThrowSounds?.ToArray() ?? Array.Empty<string>(),
            SoundVolume = value.SoundVolume,
            SoundRadius = value.SoundRadius
        };
    }

    private static L2MobSkillTriggerData ConvertMobTrigger(SceneMobSkillTriggerData value)
    {
        return new L2MobSkillTriggerData
        {
            NpcId = value.NpcId,
            SkillId = value.SkillId,
            SequenceName = value.SequenceName ?? string.Empty,
            SkillName = value.SkillName ?? string.Empty,
            NpcName = value.NpcName ?? string.Empty,
            NpcClass = value.NpcClass ?? string.Empty
        };
    }

    private static L2MobSkillVisualData ConvertMobVisual(SceneMobSkillVisualData value)
    {
        return new L2MobSkillVisualData
        {
            NpcId = value.NpcId,
            NpcClass = value.NpcClass ?? string.Empty,
            MeshReference = value.MeshReference ?? string.Empty,
            MeshPackagePath = value.MeshPackagePath ?? string.Empty,
            SequenceName = value.SequenceName ?? string.Empty,
            SequenceCategory = value.SequenceCategory ?? string.Empty,
            SequenceDurationSeconds = value.SequenceDurationSeconds,
            Notifies = value.Notifies.Select(notify => new L2MobSkillNotifyData
            {
                Time = notify.Time,
                FunctionName = notify.FunctionName ?? string.Empty,
                NotifyClassName = notify.NotifyClassName ?? string.Empty,
                NotifyObjectName = notify.NotifyObjectName ?? string.Empty,
                ExtraText = notify.ExtraText ?? string.Empty,
                EffectClassReference = notify.EffectClassReference ?? string.Empty,
                EffectBone = notify.EffectBone ?? string.Empty,
                HasEffectAttach = notify.EffectAttach.HasValue,
                EffectAttach = notify.EffectAttach ?? false,
                HasEffectOffsetLocation = notify.EffectOffsetLocation.HasValue,
                RawEffectOffsetLocation = notify.EffectOffsetLocation is { } location ? new Vector3(location.X, location.Y, location.Z) : default,
                HasEffectOffsetRotation = notify.EffectOffsetRotation.HasValue,
                RawEffectOffsetRotation = notify.EffectOffsetRotation is { } rotation ? new Vector3(rotation.X, rotation.Y, rotation.Z) : default,
                IsCombatImpact = notify.IsCombatImpact,
                IsProjectileRelease = notify.IsProjectileRelease,
                IsSoundCue = notify.IsSoundCue
            }).ToArray()
        };
    }

    private static L2SkillVisualEffectData ConvertEffect(SceneSkillVisualEffectData value)
    {
        return new L2SkillVisualEffectData
        {
            Stem = value.Stem ?? string.Empty,
            Pattern = value.Pattern switch
            {
                SceneSkillVisualPattern.ExplicitActionSequence => L2SkillVisualPattern.ExplicitActionSequence,
                SceneSkillVisualPattern.CasterOnly => L2SkillVisualPattern.CasterOnly,
                SceneSkillVisualPattern.CasterThenTarget => L2SkillVisualPattern.CasterThenTarget,
                SceneSkillVisualPattern.CasterThenTargets => L2SkillVisualPattern.CasterThenTargets,
                SceneSkillVisualPattern.TargetOnly => L2SkillVisualPattern.TargetOnly,
                SceneSkillVisualPattern.CasterProjectileImpact => L2SkillVisualPattern.CasterProjectileImpact,
                _ => throw new NotSupportedException($"Unsupported skill visual pattern '{value.Pattern}'.")
            },
            Stages = value.Stages?.Select(ConvertStage).ToArray() ?? Array.Empty<L2SkillVisualStageData>(),
            Mechanisms = value.Mechanisms.Select(x => new L2SkillVisualMechanismData
            {
                Kind = x.Kind switch
                {
                    SceneSkillVisualMechanismKind.RepeatedModuleInstances => L2SkillVisualMechanismKind.RepeatedModuleInstances,
                    SceneSkillVisualMechanismKind.BoneAttachedEffect => L2SkillVisualMechanismKind.BoneAttachedEffect,
                    SceneSkillVisualMechanismKind.TrailAttachedEffect => L2SkillVisualMechanismKind.TrailAttachedEffect,
                    SceneSkillVisualMechanismKind.MultiTargetAction => L2SkillVisualMechanismKind.MultiTargetAction,
                    SceneSkillVisualMechanismKind.DelayedAction => L2SkillVisualMechanismKind.DelayedAction,
                    SceneSkillVisualMechanismKind.ChannelingAction => L2SkillVisualMechanismKind.ChannelingAction,
                    SceneSkillVisualMechanismKind.NativeWeaponRibbon => L2SkillVisualMechanismKind.NativeWeaponRibbon,
                    SceneSkillVisualMechanismKind.NativeReturningProjectile => L2SkillVisualMechanismKind.NativeReturningProjectile,
                    SceneSkillVisualMechanismKind.NativePlacementRule => L2SkillVisualMechanismKind.NativePlacementRule,
                    _ => throw new NotSupportedException($"Unsupported skill visual mechanism '{x.Kind}'.")
                },
                Origin = x.Origin switch
                {
                    SceneSkillVisualMechanismOrigin.SkillAction => L2SkillVisualMechanismOrigin.SkillAction,
                    SceneSkillVisualMechanismOrigin.NativeClientRule => L2SkillVisualMechanismOrigin.NativeClientRule,
                    _ => throw new NotSupportedException($"Unsupported skill visual mechanism origin '{x.Origin}'.")
                },
                EffectReference = x.EffectReference,
                StageOrders = x.StageOrders.ToArray()
            }).ToArray(),
            Ribbons = value.Ribbons?.Select(x => new L2SkillVisualRibbonData
            {
                EffectClassName = x.EffectClassName,
                Rule = (L2SkillVisualNativeRule)x.Rule,
                AfterStageOrder = x.AfterStageOrder,
                ScaleMultiplier = x.ScaleMultiplier
            }).ToArray() ?? Array.Empty<L2SkillVisualRibbonData>()
        };
    }

    private static L2SkillVisualStageData ConvertStage(SceneSkillVisualStageData value)
    {
        var placement = ConvertPlacement(value.Placement);
        return new L2SkillVisualStageData
        {
            StageOrder = value.StageOrder,
            PlaybackRole = L2SkillVisualStageBinding.ResolveRole(value.IsProjectile, placement, value.ObjectName),
            Placement = placement,
            IsProjectile = value.IsProjectile,
            ObjectName = value.ObjectName ?? string.Empty,
            SuperClassName = value.SuperClassName ?? string.Empty,
            StageReference = ConvertResourceReference(value.StageReference),
            StageResource = ConvertResourceLocation(value.StageResource),
            EmitterReferences = value.EmitterReferences?.Select(ConvertResourceReference).ToArray() ?? Array.Empty<L2ResourceReferenceData>(),
            EmitterResources = value.EmitterResources?.Select(ConvertResourceLocation).ToArray() ?? Array.Empty<L2ResourceLocationData>(),
            Layers = value.Layers?.Select(ConvertLayer).ToArray() ?? Array.Empty<L2SkillVisualLayerData>()
        };
    }

    internal static L2SkillVisualPlacementData ConvertPlacement(SceneSkillVisualPlacementData value)
    {
        if (value == null)
        {
            throw new InvalidOperationException("Skill stage has no SkillAction_LocateEffect placement.");
        }

        if (value.Absolute)
        {
            throw new NotSupportedException($"SkillAction in phase '{value.Phase}' uses bAbsolute attachment, which is not supported by the Unity placement adapter.");
        }

        return new L2SkillVisualPlacementData
        {
            NativeRule = (L2SkillVisualNativeRule)value.NativeRule,
            VisualReference = value.VisualReference ?? string.Empty,
            Phase = ResolvePhase(value.Phase),
            SpecificStage = value.SpecificStage,
            AttachOn = (L2SkillEffectAttachMethod)value.AttachOn,
            AttachBoneName = value.AttachBoneName ?? string.Empty,
            Offset = new Vector3(value.Offset.X, value.Offset.Y, value.Offset.Z),
            SpawnOnTarget = value.SpawnOnTarget,
            ReturnsToCaster = value.ReturnsToCaster,
            RelativeToCylinder = value.RelativeToCylinder,
            UseCharacterRotation = value.UseCharacterRotation,
            Absolute = value.Absolute,
            OnMultiTarget = value.OnMultiTarget,
            SizeScale = value.SizeScale,
            SpawnDelay = value.SpawnDelay,
            ProjectileMotion = SkillProjectileMotionAdapter.Convert(value.ProjectileMotion)
        };
    }

    internal static L2SkillVisualPhase ResolvePhase(SceneSkillVisualPhase phase)
    {
        return phase switch
        {
            SceneSkillVisualPhase.Casting => L2SkillVisualPhase.Casting,
            SceneSkillVisualPhase.Channeling => L2SkillVisualPhase.Channeling,
            SceneSkillVisualPhase.Preshot => L2SkillVisualPhase.Preshot,
            SceneSkillVisualPhase.Shot => L2SkillVisualPhase.Shot,
            SceneSkillVisualPhase.Explosion => L2SkillVisualPhase.Explosion,
            _ => throw new NotSupportedException($"Unsupported skill visual action phase '{phase}'.")
        };
    }

    private static L2SkillVisualLayerData ConvertLayer(SceneSkillVisualLayerData value)
    {
        var parameters = ParticleLayerAdapter.Adapt(value.Particle);
        return new L2SkillVisualLayerData
        {
            ExportIndex = value.ExportIndex,
            ObjectName = value.ObjectName ?? string.Empty,
            ClassName = value.ClassName ?? string.Empty,
            LayerName = value.LayerName ?? string.Empty,
            LayerReference = ConvertResourceReference(value.LayerReference),
            LayerResource = ConvertResourceLocation(value.LayerResource),
            StaticMeshReference = value.StaticMeshReference ?? string.Empty,
            StaticMeshResourceReference = ConvertResourceReference(value.StaticMeshResourceReference),
            StaticMeshResource = ConvertResourceLocation(value.StaticMeshResource),
            MeshParts = value.MeshParts?.Select(ConvertMeshPart).ToArray() ?? Array.Empty<L2SkillVisualMeshPartData>(),
            TextureReference = value.TextureReference ?? string.Empty,
            HasDrawStyle = parameters.DrawStyle.HasValue,
            DrawStyle = parameters.DrawStyle ?? DefaultParticleDrawStyle,
            UseMeshBlendMode = parameters.UseMeshBlendMode,
            RenderTwoSided = parameters.RenderTwoSided,
            HasTextureUSubdivisions = parameters.TextureUSubdivisions.HasValue,
            TextureUSubdivisions = parameters.TextureUSubdivisions ?? 0,
            HasTextureVSubdivisions = parameters.TextureVSubdivisions.HasValue,
            TextureVSubdivisions = parameters.TextureVSubdivisions ?? 0,
            HasSubdivisionStart = parameters.SubdivisionStart.HasValue,
            SubdivisionStart = parameters.SubdivisionStart ?? 0,
            HasSubdivisionEnd = parameters.SubdivisionEnd.HasValue,
            SubdivisionEnd = parameters.SubdivisionEnd ?? 0,
            UseRandomSubdivision = parameters.UseRandomSubdivision,
            BlendBetweenSubdivisions = parameters.BlendBetweenSubdivisions,
            TextureResourceReference = ConvertResourceReference(value.TextureResourceReference),
            TextureResource = ConvertResourceLocation(value.TextureResource),
            HasOpacity = parameters.Opacity.HasValue,
            Opacity = parameters.Opacity ?? 1f,
            HasFadeOutStartTime = parameters.FadeOutStartTime.HasValue,
            FadeOutStartTime = parameters.FadeOutStartTime ?? 0f,
            FadeOut = parameters.FadeOut,
            HasFadeInEndTime = parameters.FadeInEndTime.HasValue,
            FadeInEndTime = parameters.FadeInEndTime ?? 0f,
            FadeIn = parameters.FadeIn,
            HasMaxParticles = parameters.MaxParticles.HasValue,
            MaxParticles = parameters.MaxParticles ?? 0,
            HasLifetimeRange = parameters.LifetimeRange != null,
            LifetimeRange = ConvertFloatRange(parameters.LifetimeRange),
            HasAcceleration = parameters.Acceleration.HasValue,
            Acceleration = parameters.Acceleration.HasValue ? ConvertRawVector(parameters.Acceleration.Value) : Vector3.zero,
            HasStartLocationRange = parameters.StartLocationRange != null,
            StartLocationRange = ConvertRangeVector(parameters.StartLocationRange),
            HasStartSizeRange = parameters.StartSizeRange != null,
            StartSizeRange = ConvertRangeVector(parameters.StartSizeRange),
            HasStartVelocityRange = parameters.StartVelocityRange != null,
            StartVelocityRange = ConvertRangeVector(parameters.StartVelocityRange),
            HasStartSpinRange = parameters.StartSpinRange != null,
            StartSpinRange = ConvertRangeVector(parameters.StartSpinRange),
            HasSpinsPerSecondRange = parameters.SpinsPerSecondRange != null,
            SpinsPerSecondRange = ConvertRangeVector(parameters.SpinsPerSecondRange),
            ColorScale = parameters.ColorScale?.Select(ConvertColorScale).ToArray() ?? Array.Empty<L2ParticleColorScaleData>(),
            SizeScale = parameters.SizeScale?.Select(ConvertSizeScale).ToArray() ?? Array.Empty<L2ParticleSizeScaleData>()
        };
    }

    private static L2SkillVisualMeshPartData ConvertMeshPart(SceneSkillVisualMeshPartData value)
    {
        return new L2SkillVisualMeshPartData
        {
            SubMeshIndex = value.SubMeshIndex,
            MaterialId = value.MaterialId,
            TriangleCount = value.TriangleCount,
            MaterialReference = value.MaterialReference ?? string.Empty,
            MaterialResource = ConvertResourceLocation(value.MaterialResource),
            PrimaryTextureReference = value.PrimaryTextureReference ?? string.Empty,
            PrimaryTextureResource = ConvertResourceLocation(value.PrimaryTextureResource)
        };
    }

    private static L2ResourceReferenceData? ConvertResourceReference(SceneResourceReference? value)
    {
        if (value == null)
        {
            return null;
        }

        return new L2ResourceReferenceData
        {
            Reference = value.Reference ?? string.Empty,
            ClassName = value.ClassName ?? string.Empty,
            PackageName = value.PackageName ?? string.Empty,
            ObjectName = value.ObjectName ?? string.Empty
        };
    }

    private static L2ResourceLocationData? ConvertResourceLocation(SceneResourceLocation? value)
    {
        if (value == null)
        {
            return null;
        }

        return new L2ResourceLocationData
        {
            Reference = value.Reference ?? string.Empty,
            ClassName = value.ClassName ?? string.Empty,
            PackageName = value.PackageName ?? string.Empty,
            ObjectName = value.ObjectName ?? string.Empty,
            PackagePath = value.PackagePath ?? string.Empty,
            ClientRelativePath = value.ClientRelativePath ?? string.Empty,
            Uri = value.Uri ?? string.Empty
        };
    }

    private static L2FloatRangeData? ConvertFloatRange(UnrFloatRange? value)
    {
        if (value == null)
        {
            return null;
        }

        return new L2FloatRangeData
        {
            Min = value.Min,
            Max = value.Max
        };
    }

    private static L2RangeVectorData? ConvertRangeVector(UnrRangeVector? value)
    {
        if (value == null)
        {
            return null;
        }

        return new L2RangeVectorData
        {
            X = ConvertFloatRange(value.X),
            Y = ConvertFloatRange(value.Y),
            Z = ConvertFloatRange(value.Z)
        };
    }

    private static L2ParticleColorScaleData ConvertColorScale(UnrParticleColorScale value)
    {
        return new L2ParticleColorScaleData
        {
            ArrayIndex = value.ArrayIndex,
            Type = value.Type,
            StructName = value.StructName ?? string.Empty,
            HasRelativeTime = value.RelativeTime.HasValue,
            RelativeTime = value.RelativeTime ?? 0f,
            HasColor = value.Color != null,
            Color = value.Color == null ? default : new Color32(value.Color.R, value.Color.G, value.Color.B, value.Color.A)
        };
    }

    private static L2ParticleSizeScaleData ConvertSizeScale(UnrParticleSizeScale value)
    {
        return new L2ParticleSizeScaleData
        {
            ArrayIndex = value.ArrayIndex,
            Type = value.Type,
            StructName = value.StructName ?? string.Empty,
            HasRelativeTime = value.RelativeTime.HasValue,
            RelativeTime = value.RelativeTime ?? 0f,
            HasRelativeSize = value.RelativeSize.HasValue,
            RelativeSize = value.RelativeSize ?? 0f
        };
    }

    internal static string ResolveDisplayName(SceneSkillVisualData data)
    {
        return data.Names?
                   .OrderBy(x => x.SkillLevel)
                   .Select(x => x.Name)
                   .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))
               ?? data.ResolvedEffectStem
               ?? $"Skill_{data.SkillId:D5}";
    }

    private static Vector3 ConvertRawVector(NumericsVector3 value)
    {
        return new Vector3(value.X, value.Y, value.Z);
    }

}
