using System;
using UnityEngine;

public sealed class ProjectileFlight
{
    private const float ReturningArcHeight = 0.75f;

    private Vector3 _origin;
    private Vector3 _target;
    private float _duration;
    private float _arcHeight;
    private float _elapsed;
    private ProjectileMotionKind _kind;
    private readonly AcceleratedProjectileFlight _accelerated = new AcceleratedProjectileFlight();

    public bool IsActive { get; private set; }

    public static void ValidateMotion(ProjectileMotionData motion, string stageName)
    {
        if (motion == null)
            throw new NotSupportedException($"Projectile stage '{stageName}' has no resolved motion description. Reimport after updating SceneDomain.");
        switch (motion.Kind)
        {
            case ProjectileMotionKind.Timed:
                if (!Finite(motion.Duration) || motion.Duration <= 0f)
                    throw new InvalidOperationException($"Projectile stage '{stageName}' has an invalid source duration.");
                break;
            case ProjectileMotionKind.AcceleratedHoming:
                if (!Finite(motion.InitialSpeed) || motion.InitialSpeed < 0f ||
                    !Finite(motion.Acceleration) || motion.Acceleration <= 0f ||
                    !Finite(motion.MaximumSpeed) || motion.MaximumSpeed <= 0f || motion.InitialSpeed > motion.MaximumSpeed)
                    throw new InvalidOperationException($"Projectile stage '{stageName}' has invalid acceleration or speed limits.");
                break;
            default:
                throw new NotSupportedException($"Projectile stage '{stageName}' has unsupported motion '{motion.Kind}'.");
        }
    }

    public void Initialize(Vector3 origin, Vector3 target, ProjectileMotionData motion, bool returnsToCaster)
    {
        ValidateMotion(motion, "Flight");
        if (returnsToCaster && motion.Kind != ProjectileMotionKind.Timed)
            throw new NotSupportedException("Returning native projectiles need their own trajectory description.");
        _origin = origin;
        _target = target;
        _kind = motion.Kind;
        _duration = motion.Duration;
        _arcHeight = returnsToCaster ? ReturningArcHeight : 0f;
        _elapsed = 0f;
        if (_kind == ProjectileMotionKind.AcceleratedHoming)
            _accelerated.Initialize(origin, motion);
        IsActive = true;
    }

    public Vector3 Step(float deltaTime, Vector3 target, out Vector3 lookAheadPosition, out bool arrived)
    {
        if (!IsActive)
            throw new InvalidOperationException("Projectile flight was not initialized.");
        if (!Finite(deltaTime) || deltaTime < 0f)
            throw new ArgumentOutOfRangeException(nameof(deltaTime));
        if (_kind == ProjectileMotionKind.AcceleratedHoming)
        {
            var homingPosition = _accelerated.Step(target, deltaTime, out arrived);
            lookAheadPosition = target;
            if (arrived) IsActive = false;
            return homingPosition;
        }
        _elapsed += deltaTime;
        var t = Mathf.Clamp01(_elapsed / _duration);
        var position = PositionAt(t);
        var nextT = Mathf.Clamp01((_elapsed + deltaTime) / _duration);
        lookAheadPosition = PositionAt(nextT);
        arrived = t >= 1f;
        if (arrived) IsActive = false;
        return position;
    }

    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    private Vector3 PositionAt(float t)
    {
        var position = Vector3.Lerp(_origin, _target, t);
        if (_arcHeight > 0f)
            position.y += Mathf.Sin(t * Mathf.PI) * _arcHeight;
        return position;
    }
}
