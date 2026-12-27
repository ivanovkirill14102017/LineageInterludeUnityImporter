using System;
using UnityEngine;

public interface ISkillVisualPlaybackHost
{
    L2SkillVisualAsset Skill { get; }
    L2SkillVisualStageBinding[] StageBindings { get; }
    int MobNpcId { get; }
    string MobSequenceName { get; }
    Transform RuntimeContainer { get; }
    bool HasActiveProjectiles { get; }
    L2SkillVisualPlacementResolver PlacementResolver { get; }

    void EnsureRuntimeContainer();
    void InitializeProjectile(GameObject instance, Vector3 origin,
        Func<Vector3> target, ProjectileMotionData motion, bool returnsToCaster);
}
