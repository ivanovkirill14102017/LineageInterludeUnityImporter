using System;
using System.Linq;
using UnityEngine;

public static class L2SkillVisualTimeline
{
    public static float ResolveHitTime(L2SkillVisualAsset skill, string visualReference, int mobNpcId = 0, string mobSequenceName = null)
    {
        if (mobNpcId > 0)
        {
            var mob = skill?.MobVisuals?.SingleOrDefault(x => x != null && x.NpcId == mobNpcId &&
                string.Equals(x.SequenceName, mobSequenceName, StringComparison.OrdinalIgnoreCase));
            if (mob == null)
            {
                throw new InvalidOperationException($"Skill {skill?.SkillId} has no NPC {mobNpcId} animation '{mobSequenceName}'.");
            }

            var releases = (mob.Notifies ?? Array.Empty<L2MobSkillNotifyData>())
                .Where(x => x != null && x.IsProjectileRelease)
                .ToArray();
            if (releases.Length > 1)
            {
                throw new NotSupportedException($"NPC {mobNpcId} animation '{mobSequenceName}' has {releases.Length} projectile release notifies.");
            }
            if (releases.Length == 1)
            {
                var notify = releases[0];
                if (mob.SequenceDurationSeconds <= 0f || notify.Time < 0f || notify.Time > 1f)
                {
                    throw new InvalidOperationException($"NPC {mobNpcId} animation '{mobSequenceName}' has invalid release timing.");
                }
                return notify.Time * mob.SequenceDurationSeconds;
            }
        }

        var timing = skill?.Timings?.SingleOrDefault(x => x != null &&
            string.Equals(x.VisualReference, visualReference, StringComparison.OrdinalIgnoreCase));
        if (timing == null || timing.HitTime < 0f || float.IsNaN(timing.HitTime) || float.IsInfinity(timing.HitTime))
        {
            throw new InvalidOperationException($"Skill visual '{visualReference}' has no valid HitTime in skillgrp.dat.");
        }

        return timing.HitTime;
    }

    public static void ValidateStandalonePhase(L2SkillVisualPhase phase)
    {
        if (phase == L2SkillVisualPhase.Channeling || phase == L2SkillVisualPhase.Preshot)
        {
            throw new NotSupportedException($"Standalone timing for {phase} requires an explicit event time; skill.usk does not provide one.");
        }
    }

    public static void ValidateStandaloneTimeline(L2SkillVisualAsset skill, L2SkillVisualStageBinding[] stageBindings, int startIndex, int mobNpcId = 0, string mobSequenceName = null)
    {
        var bindings = stageBindings ?? Array.Empty<L2SkillVisualStageBinding>();
        string visualReference = null;
        var sawCasting = false;
        for (var i = Mathf.Clamp(startIndex, 0, bindings.Length); i < bindings.Length; i++)
        {
            var placement = bindings[i]?.Placement;
            if (placement == null)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(placement.VisualReference))
            {
                throw new InvalidOperationException($"Stage '{bindings[i].StageName}' has no visual reference. Reimport the skill visual.");
            }

            if (!string.Equals(visualReference, placement.VisualReference, StringComparison.OrdinalIgnoreCase))
            {
                visualReference = placement.VisualReference;
                sawCasting = false;
            }

            ValidateStandalonePhase(placement.Phase);
            if (bindings[i].Role == L2SkillVisualStagePlaybackRole.Projectile)
                ProjectileFlight.ValidateMotion(placement.ProjectileMotion, bindings[i].StageName);
            if (placement.Phase == L2SkillVisualPhase.Casting)
            {
                sawCasting = true;
            }
            else if (placement.Phase == L2SkillVisualPhase.Shot && sawCasting)
            {
                ResolveHitTime(skill, visualReference, mobNpcId, mobSequenceName);
            }
        }
    }

    public static int FindPhaseEnd(L2SkillVisualStageBinding[] bindings, int start)
    {
        var placement = bindings[start].Placement ?? throw new InvalidOperationException($"Stage '{bindings[start].StageName}' has no placement.");
        if (string.IsNullOrWhiteSpace(placement.VisualReference) || !Enum.IsDefined(typeof(L2SkillVisualPhase), placement.Phase))
        {
            throw new InvalidOperationException($"Stage '{bindings[start].StageName}' has no visual reference or action phase. Reimport the skill visual.");
        }

        var end = start + 1;
        while (end < bindings.Length && bindings[end]?.Placement != null &&
               string.Equals(bindings[end].Placement.VisualReference, placement.VisualReference, StringComparison.OrdinalIgnoreCase) &&
               bindings[end].Placement.Phase == placement.Phase)
        {
            end++;
        }

        return end;
    }

    public static int[] OrderPhaseActions(L2SkillVisualStageBinding[] bindings, int start, int end)
    {
        return Enumerable.Range(start, end - start)
            .OrderBy(index => Mathf.Max(0f, bindings[index].Placement.SpawnDelay))
            .ThenBy(index => index)
            .ToArray();
    }
}
