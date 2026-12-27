using System;
using System.Linq;
using UnityEngine;

public sealed class SkillVisualPlacementContext
{
    public Transform Owner;
    public Transform CastPoint;
    public Transform TargetPoint;
    public float CreatureHeight;
}

public sealed class L2SkillVisualPlacementResolver
{
    private readonly SkillVisualPlacementContext _context;
    private Transform CastPoint => _context.CastPoint;
    private Transform TargetPoint => _context.TargetPoint;

    public L2SkillVisualPlacementResolver(SkillVisualPlacementContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    private Vector3 ResolveStagePosition(L2SkillVisualStagePlaybackRole role)
    {
        if (role == L2SkillVisualStagePlaybackRole.Projectile)
        {
            return ResolveProjectileOrigin();
        }

        if (IsTargetLikeRole(role))
        {
            return TargetPoint != null ? TargetPoint.position : _context.Owner.position + _context.Owner.forward * 4f;
        }

        return CastPoint != null ? CastPoint.position : _context.Owner.position;
    }

    public Vector3 ResolveStagePosition(L2SkillVisualStageBinding binding)
    {
        if (binding.Role == L2SkillVisualStagePlaybackRole.Projectile)
        {
            return binding.Placement?.ReturnsToCaster == true ? ResolveProjectileTarget() : ResolveProjectileOrigin();
        }

        var placement = binding.Placement ?? throw new InvalidOperationException($"Stage '{binding.StageName}' has no SkillAction placement.");
        if (IsNativeBoneRule(placement.NativeRule))
        {
            return ResolveNativeAttachment(binding).position;
        }
        if (placement.NativeRule == L2SkillVisualNativeRule.TargetOriginTowardCasterTwoRadii)
        {
            var target = RequireActor(TargetPoint, binding.StageName);
            var caster = RequireActor(CastPoint, binding.StageName);
            var targetOrigin = RequireActorOrigin(target, binding.StageName);
            var casterOrigin = RequireActorOrigin(caster, binding.StageName);
            var targetDirection = (targetOrigin - casterOrigin).normalized;
            return targetOrigin - targetDirection * (2f * RequireRadius(target, binding.StageName));
        }
        if (placement.NativeRule == L2SkillVisualNativeRule.CasterForwardRadiusOverOnePointFive)
        {
            var caster = RequireActor(CastPoint, binding.StageName);
            return RequireActorOrigin(caster, binding.StageName) + caster.forward * (RequireRadius(caster, binding.StageName) / 1.5f);
        }
        if (placement.NativeRule == L2SkillVisualNativeRule.CasterForwardRadiusUpperThird)
        {
            var caster = RequireActor(CastPoint, binding.StageName);
            var capsule = RequireCapsule(caster, binding.StageName);
            if (capsule.direction != 1)
                throw new NotSupportedException($"Stage '{binding.StageName}' requires a vertical capsule for native placement.");
            // Unreal Location is the cylinder center; CollisionHeight is its half-height.
            var halfHeight = capsule.height * Mathf.Abs(caster.lossyScale.y) * 0.5f;
            return RequireActorOrigin(caster, binding.StageName)
                + caster.forward * RequireRadius(caster, binding.StageName)
                + Vector3.up * (halfHeight / 3f);
        }
        if (placement.NativeRule != L2SkillVisualNativeRule.None)
        {
            throw new NotSupportedException($"Unsupported native placement rule '{placement.NativeRule}' for '{binding.StageName}'.");
        }
        if (placement.Absolute)
        {
            throw new NotSupportedException($"Absolute attachment for stage '{binding.StageName}' is not implemented.");
        }

        var point = placement.SpawnOnTarget ? TargetPoint : CastPoint;
        if (point == null)
        {
            throw new InvalidOperationException($"Stage '{binding.StageName}' requires a {(placement.SpawnOnTarget ? "TargetPoint" : "CastPoint")}.");
        }

        var attachment = ResolveAttachment(point, placement, binding.StageName);
        var rawOffset = placement.Offset;
        var scale = L2WorldScale.UnrealToUnityScale;
        var horizontalScale = scale;
        var verticalScale = scale;
        if (placement.RelativeToCylinder)
        {
            var collider = point.parent != null ? point.parent.GetComponent<CapsuleCollider>() : null;
            if (collider == null)
            {
                throw new InvalidOperationException($"Stage '{binding.StageName}' requires a capsule collider for bRelativeToCylinder.");
            }

            horizontalScale = collider.radius * Mathf.Max(Mathf.Abs(collider.transform.lossyScale.x), Mathf.Abs(collider.transform.lossyScale.z));
            verticalScale = collider.height * Mathf.Abs(collider.transform.lossyScale.y) * 0.5f;
        }

        var direction = ResolveTravelRotation(ResolveStagePosition(L2SkillVisualStagePlaybackRole.Caster), ResolveStagePosition(L2SkillVisualStagePlaybackRole.Target));
        var forward = direction * Vector3.forward;
        var right = direction * Vector3.right;
        return attachment.position + forward * (rawOffset.x * horizontalScale) + Vector3.up * (rawOffset.y * verticalScale) + right * (rawOffset.z * scale);
    }

    public Quaternion ResolveStageRotation(L2SkillVisualStageBinding binding)
    {
        if (binding.Role == L2SkillVisualStagePlaybackRole.Projectile)
        {
            return binding.Placement?.ReturnsToCaster == true
                ? ResolveEffectRotation(ResolveProjectileTarget(), ResolveProjectileOrigin())
                : ResolveEffectRotation(ResolveProjectileOrigin(), ResolveProjectileTarget());
        }

        var placement = binding.Placement ?? throw new InvalidOperationException($"Stage '{binding.StageName}' has no SkillAction placement.");
        if (IsNativeBoneRule(placement.NativeRule))
        {
            return ResolveNativeAttachment(binding).rotation;
        }
        if (placement.UseCharacterRotation)
        {
            var point = placement.SpawnOnTarget ? TargetPoint : CastPoint;
            var actorRotation = point != null && point.parent != null ? point.parent.rotation : _context.Owner.rotation;
            return actorRotation * Quaternion.Euler(0f, -90f, 0f);
        }

        var caster = ResolveStagePosition(L2SkillVisualStagePlaybackRole.Caster);
        var target = ResolveStagePosition(L2SkillVisualStagePlaybackRole.Target);
        if ((target - caster).sqrMagnitude <= 0.0001f)
        {
            var actor = CastPoint != null && CastPoint.parent != null ? CastPoint.parent : _context.Owner;
            return actor.rotation * Quaternion.Euler(0f, -90f, 0f);
        }
        return placement.SpawnOnTarget
            ? ResolveEffectRotation(target, caster)
            : ResolveEffectRotation(caster, target);
    }

    private static Transform ResolveAttachment(Transform point, L2SkillVisualPlacementData placement, string stageName)
    {
        var nativeRule = placement.NativeRule;
        var method = nativeRule switch
        {
            L2SkillVisualNativeRule.CasterRightHand or L2SkillVisualNativeRule.CasterRightHandRibbonSet => L2SkillEffectAttachMethod.RightHand,
            L2SkillVisualNativeRule.CasterLeftHand => L2SkillEffectAttachMethod.LeftHand,
            _ => placement.AttachOn
        };
        if ((method == L2SkillEffectAttachMethod.None && nativeRule != L2SkillVisualNativeRule.TargetLeftArm) ||
            method == L2SkillEffectAttachMethod.Trail)
        {
            return point;
        }

        var actor = point.parent != null ? point.parent : point;
        var animator = actor.GetComponentInChildren<Animator>();
        HumanBodyBones? humanoidBone = nativeRule == L2SkillVisualNativeRule.TargetLeftArm
            ? HumanBodyBones.LeftUpperArm
            : method switch
        {
            L2SkillEffectAttachMethod.RightHand => HumanBodyBones.RightHand,
            L2SkillEffectAttachMethod.LeftHand => HumanBodyBones.LeftHand,
            L2SkillEffectAttachMethod.RightFoot => HumanBodyBones.RightFoot,
            L2SkillEffectAttachMethod.LeftFoot => HumanBodyBones.LeftFoot,
            _ => null
        };
        if (humanoidBone.HasValue && animator != null && animator.isHuman)
        {
            var bone = animator.GetBoneTransform(humanoidBone.Value);
            if (bone != null)
            {
                return bone;
            }
        }

        var name = nativeRule == L2SkillVisualNativeRule.TargetLeftArm
            ? "LeftArm"
            : method switch
        {
            L2SkillEffectAttachMethod.RightHand => "RightHand",
            L2SkillEffectAttachMethod.LeftHand => "LeftHand",
            L2SkillEffectAttachMethod.RightFoot => "RightFoot",
            L2SkillEffectAttachMethod.LeftFoot => "LeftFoot",
            L2SkillEffectAttachMethod.BoneSpecified or L2SkillEffectAttachMethod.AliasSpecified => placement.AttachBoneName,
            _ => throw new NotSupportedException($"Stage '{stageName}' uses unknown AttachOn={placement.AttachOn}.")
        };
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException($"Stage '{stageName}' has no attachment bone name.");
        }

        var normalized = NormalizeBoneName(name);
        foreach (var candidate in actor.GetComponentsInChildren<Transform>(true))
        {
            var candidateName = NormalizeBoneName(candidate.name);
            if (candidateName == normalized || MatchesStandardAttachmentName(method, candidateName))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException($"Stage '{stageName}' requires attachment bone '{name}' on '{actor.name}'.");
    }

    public Transform ResolveNativeAttachment(L2SkillVisualStageBinding binding)
    {
        var placement = binding.Placement ?? throw new InvalidOperationException($"Stage '{binding.StageName}' has no placement.");
        if (!IsNativeBoneRule(placement.NativeRule))
        {
            throw new InvalidOperationException($"Stage '{binding.StageName}' has no native bone attachment.");
        }
        var point = placement.NativeRule == L2SkillVisualNativeRule.TargetLeftArm ? TargetPoint : CastPoint;
        if (point == null)
        {
            throw new InvalidOperationException($"Stage '{binding.StageName}' requires an actor anchor.");
        }
        return ResolveAttachment(point, placement, binding.StageName);
    }

    public static bool IsNativeBoneRule(L2SkillVisualNativeRule rule) =>
        rule == L2SkillVisualNativeRule.CasterRightHand || rule == L2SkillVisualNativeRule.CasterLeftHand ||
        rule == L2SkillVisualNativeRule.TargetLeftArm || rule == L2SkillVisualNativeRule.CasterRightHandRibbonSet;

    private static Transform RequireActor(Transform point, string stageName) =>
        point != null && point.parent != null ? point.parent : throw new InvalidOperationException($"Stage '{stageName}' requires an actor transform.");

    private static float RequireRadius(Transform actor, string stageName)
    {
        var capsule = RequireCapsule(actor, stageName);
        return capsule.radius * Mathf.Max(Mathf.Abs(actor.lossyScale.x), Mathf.Abs(actor.lossyScale.z));
    }

    private static Vector3 RequireActorOrigin(Transform actor, string stageName)
    {
        var capsule = RequireCapsule(actor, stageName);
        return actor.TransformPoint(capsule.center);
    }

    private static CapsuleCollider RequireCapsule(Transform actor, string stageName) =>
        actor.GetComponent<CapsuleCollider>() ?? throw new InvalidOperationException($"Stage '{stageName}' requires a CapsuleCollider for native radius placement.");

    private static string NormalizeBoneName(string name)
    {
        return new string(name.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    }

    private static bool MatchesStandardAttachmentName(L2SkillEffectAttachMethod method, string candidate)
    {
        return method switch
        {
            L2SkillEffectAttachMethod.RightHand => candidate == "rhand" || candidate == "handr" || candidate == "bip01rhand" || candidate == "bip01righthand",
            L2SkillEffectAttachMethod.LeftHand => candidate == "lhand" || candidate == "handl" || candidate == "bip01lhand" || candidate == "bip01lefthand",
            L2SkillEffectAttachMethod.RightFoot => candidate == "rfoot" || candidate == "bip01rfoot" || candidate == "bip01rightfoot",
            L2SkillEffectAttachMethod.LeftFoot => candidate == "lfoot" || candidate == "bip01lfoot" || candidate == "bip01leftfoot",
            _ => false
        };
    }

    public Vector3 ResolveProjectileOrigin()
    {
        return ResolveProjectileCenter(CastPoint, "Projectile origin");
    }

    public Vector3 ResolveProjectileTarget()
    {
        return ResolveProjectileCenter(TargetPoint, "Projectile target");
    }

    private Vector3 ResolveProjectileCenter(Transform point, string stageName)
    {
        if (point == null)
        {
            throw new InvalidOperationException($"{stageName} requires an actor anchor.");
        }

        var actor = point.parent;
        var capsule = actor != null ? actor.GetComponent<CapsuleCollider>() : null;
        return capsule != null
            ? actor.TransformPoint(capsule.center)
            : point.position + Vector3.up * (_context.CreatureHeight * 0.5f);
    }

    public static Quaternion ResolveTravelRotation(Vector3 origin, Vector3 target)
    {
        var delta = target - origin;
        return delta.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(delta.normalized, Vector3.up)
            : Quaternion.identity;
    }

    public static Quaternion ResolveEffectRotation(Vector3 origin, Vector3 target)
    {
        // Unreal effects face local +X; the imported mesh keeps that axis while Unity's LookRotation faces +Z.
        return ResolveTravelRotation(origin, target) * Quaternion.Euler(0f, -90f, 0f);
    }

    private static bool IsTargetLikeRole(L2SkillVisualStagePlaybackRole role)
    {
        return role == L2SkillVisualStagePlaybackRole.Target ||
               role == L2SkillVisualStagePlaybackRole.Impact;
    }
}
