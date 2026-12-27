using System;
using L2Viewer.SceneDomain.Models;

internal static class SkillProjectileMotionAdapter
{
    public static ProjectileMotionData Convert(SceneProjectileMotionData source)
    {
        if (source == null)
            return null;
        var scale = L2WorldScale.UnrealToUnityScale;
        var result = new ProjectileMotionData
        {
            Kind = source.Kind switch
            {
                SceneProjectileMotionKind.Timed => ProjectileMotionKind.Timed,
                SceneProjectileMotionKind.AcceleratedHoming => ProjectileMotionKind.AcceleratedHoming,
                _ => throw new NotSupportedException($"Unsupported projectile motion '{source.Kind}'.")
            },
            Duration = source.Duration,
            InitialSpeed = source.InitialSpeed * scale,
            Acceleration = source.Acceleration * scale,
            MaximumSpeed = source.MaximumSpeed * scale
        };
        ProjectileFlight.ValidateMotion(result, "Imported projectile");
        return result;
    }
}
