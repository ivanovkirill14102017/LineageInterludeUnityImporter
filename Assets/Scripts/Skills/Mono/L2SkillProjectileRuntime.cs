using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class L2SkillProjectileRuntime : MonoBehaviour
{
    public Vector3 Origin;
    public Vector3 Target;
    public bool FaceTravelDirection = true;
    public bool DestroyOnArrival = true;
    private readonly ProjectileFlight _flight = new ProjectileFlight();
    private Func<Vector3> _targetResolver;
    public bool IsFlying => _flight.IsActive;
#if UNITY_EDITOR
    private double _lastEditorUpdateTime;
#endif

    public void Initialize(
        Vector3 origin,
        Func<Vector3> target,
        ProjectileMotionData motion,
        bool returnsToCaster)
    {
        Origin = origin;
        _targetResolver = target ?? throw new ArgumentNullException(nameof(target));
        Target = target();
        _flight.Initialize(origin, Target, motion, returnsToCaster);
#if UNITY_EDITOR
        _lastEditorUpdateTime = EditorApplication.timeSinceStartup;
#endif
        transform.position = Origin;
        FaceTowards(Target - Origin);
    }

    private void Update()
    {
        if (!_flight.IsActive)
        {
            return;
        }

        var deltaTime = ResolveDeltaTime();
        Target = _targetResolver();
        var position = _flight.Step(deltaTime, Target, out var lookAheadPosition, out var arrived);
        if (FaceTravelDirection)
            FaceTowards(lookAheadPosition - transform.position);

        transform.position = position;

        if (arrived)
        {
            if (DestroyOnArrival)
            {
                DestroyRuntimeObject(gameObject);
            }
        }
    }

    private float ResolveDeltaTime()
    {
        if (Application.isPlaying)
        {
            return Time.deltaTime;
        }

#if UNITY_EDITOR
        var now = EditorApplication.timeSinceStartup;
        var delta = Mathf.Max(0f, (float)(now - _lastEditorUpdateTime));
        _lastEditorUpdateTime = now;
        return delta;
#else
        return Time.deltaTime;
#endif
    }

    private static void DestroyRuntimeObject(GameObject target)
    {
        if (target == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(target);
        }
        else
        {
            DestroyImmediate(target);
        }
    }

    private void FaceTowards(Vector3 direction)
    {
        if (direction.sqrMagnitude > 0.0001f)
        {
            transform.rotation = L2SkillVisualPlacementResolver.ResolveEffectRotation(Vector3.zero, direction);
        }
    }
}
