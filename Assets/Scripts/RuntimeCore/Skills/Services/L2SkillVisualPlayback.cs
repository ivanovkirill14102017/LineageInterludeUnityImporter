using System;
using System.Collections;
using UnityEngine;

public sealed class L2SkillVisualPlayback
{
    private readonly ISkillVisualPlaybackHost _controller;
    private readonly L2SkillVisualInstances _instances;
    private readonly Action _finished;

    public L2SkillVisualPlayback(ISkillVisualPlaybackHost controller, L2SkillVisualInstances instances, Action finished)
    {
        _controller = controller;
        _instances = instances;
        _finished = finished;
    }

    public static void PlayParticleSystems(GameObject root)
    {
        L2SkillVisualInstances.PlayParticles(root);
    }

    private GameObject SpawnStageInstance(L2SkillVisualStageBinding binding, Vector3 position, Quaternion rotation)
    {
        if (binding?.StageRoot == null)
        {
            return null;
        }

        _controller.EnsureRuntimeContainer();
        var instance = UnityEngine.Object.Instantiate(binding.StageRoot, _controller.RuntimeContainer);
        instance.name = $"Runtime_{binding.StageRoot.name}";
        instance.transform.position = position;
        instance.transform.rotation = rotation;
        if (binding.Placement != null && L2SkillVisualPlacementResolver.IsNativeBoneRule(binding.Placement.NativeRule))
        {
            instance.transform.SetParent(_controller.PlacementResolver.ResolveNativeAttachment(binding), true);
        }
        instance.SetActive(true);
        PlayParticleSystems(instance);
        _instances.Register(instance, binding);
        return instance;
    }

    public IEnumerator PlaySelectedStageRoutine(L2SkillVisualStageBinding binding)
    {
        var duration = Mathf.Max(PlayStageBinding(binding), GetStageParticleLifetime(binding));
        yield return new WaitForSeconds(Mathf.Max(0.01f, duration));
        while (_controller.HasActiveProjectiles)
            yield return null;
        _instances.Clear(_controller.RuntimeContainer);

        _finished();
    }

    public IEnumerator PlayAllStagesRoutine(int startIndex)
    {
        var bindings = _controller.StageBindings ?? Array.Empty<L2SkillVisualStageBinding>();
        string visualReference = null;
        var visualElapsed = 0f;
        var sawCasting = false;
        for (var i = Mathf.Clamp(startIndex, 0, bindings.Length); i < bindings.Length;)
        {
            if (bindings[i] == null)
            {
                i++;
                continue;
            }

            var placement = bindings[i].Placement ?? throw new InvalidOperationException($"Stage '{bindings[i].StageName}' has no placement.");
            if (!string.Equals(visualReference, placement.VisualReference, StringComparison.OrdinalIgnoreCase))
            {
                visualReference = placement.VisualReference;
                visualElapsed = 0f;
                sawCasting = false;
            }

            L2SkillVisualTimeline.ValidateStandalonePhase(placement.Phase);
            if (placement.Phase == L2SkillVisualPhase.Casting)
            {
                sawCasting = true;
            }
            else if (placement.Phase == L2SkillVisualPhase.Shot && sawCasting)
            {
                var hitTime = L2SkillVisualTimeline.ResolveHitTime(_controller.Skill, visualReference, _controller.MobNpcId, _controller.MobSequenceName);
                if (hitTime > visualElapsed)
                {
                    yield return new WaitForSeconds(hitTime - visualElapsed);
                    visualElapsed = hitTime;
                }
            }

            if (placement.Phase == L2SkillVisualPhase.Shot)
            {
                _instances.StopCasting();
            }
            else if (placement.Phase == L2SkillVisualPhase.Explosion)
            {
                _instances.StopShot();
            }

            var phaseEnd = L2SkillVisualTimeline.FindPhaseEnd(bindings, i);
            var actions = L2SkillVisualTimeline.OrderPhaseActions(bindings, i, phaseEnd);
            var elapsed = 0f;
            var phaseDuration = 0f;
            foreach (var actionIndex in actions)
            {
                var binding = bindings[actionIndex];
                var delay = Mathf.Max(0f, binding.Placement.SpawnDelay);
                if (delay > elapsed)
                {
                    yield return new WaitForSeconds(delay - elapsed);
                    elapsed = delay;
                }

                phaseDuration = Mathf.Max(phaseDuration, delay + PlayStageBinding(binding));
            }

            if (phaseDuration > elapsed)
            {
                yield return new WaitForSeconds(phaseDuration - elapsed);
            }

            while (_controller.HasActiveProjectiles)
            {
                phaseDuration += Time.deltaTime;
                yield return null;
            }

            visualElapsed += phaseDuration;
            i = phaseEnd;
        }

        _finished();
    }

    public float PlayStageBinding(L2SkillVisualStageBinding binding)
    {
        if (binding == null)
        {
            return 0f;
        }

        if (binding.Role == L2SkillVisualStagePlaybackRole.Projectile)
        {
            return PlayProjectileStage(binding);
        }

        var instance = SpawnStageInstance(binding, _controller.PlacementResolver.ResolveStagePosition(binding), _controller.PlacementResolver.ResolveStageRotation(binding));
        var oneShot = L2SkillVisualStageBinding.IsOneShot(false, binding.Placement.Phase);
        var duration = oneShot && binding.StageRoot != null
            ? ResolveParticleLifetime(binding.StageRoot) : 0f;
        if (instance != null && Application.isPlaying)
        {
            var lifetime = oneShot
                ? duration + 0.05f
                : binding.Placement.Phase == L2SkillVisualPhase.Casting
                ? L2SkillVisualTimeline.ResolveHitTime(_controller.Skill, binding.Placement.VisualReference, _controller.MobNpcId, _controller.MobSequenceName) +
                  (binding.StageRoot != null ? ResolveParticleLifetime(binding.StageRoot) : 0f) + 0.05f
                : 0f;
            if (lifetime > 0f)
                UnityEngine.Object.Destroy(instance, lifetime);
        }

        return duration;
    }

    public static float GetStageParticleLifetime(L2SkillVisualStageBinding binding)
    {
        return binding?.StageRoot != null ? ResolveParticleLifetime(binding.StageRoot) : 0f;
    }

    private static float ResolveParticleLifetime(GameObject stageRoot)
    {
        var duration = 0f;
        foreach (var particle in stageRoot.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = particle.main;
            var emissionTime = !main.loop && particle.emission.rateOverTime.constantMax > 0f
                ? main.duration
                : 0f;
            duration = Mathf.Max(duration, main.startDelay.constantMax + emissionTime + main.startLifetime.constantMax);
        }
        return duration;
    }

    private float PlayProjectileStage(L2SkillVisualStageBinding binding)
    {
        var returnsToCaster = binding.Placement?.ReturnsToCaster == true;
        var origin = returnsToCaster ? _controller.PlacementResolver.ResolveProjectileTarget() : _controller.PlacementResolver.ResolveProjectileOrigin();
        var target = returnsToCaster ? _controller.PlacementResolver.ResolveProjectileOrigin() : _controller.PlacementResolver.ResolveProjectileTarget();
        var motion = binding.Placement?.ProjectileMotion;
        ProjectileFlight.ValidateMotion(motion, binding.StageName);
        var duration = motion.Kind == ProjectileMotionKind.Timed ? motion.Duration : 0f;
        var rotation = L2SkillVisualPlacementResolver.ResolveEffectRotation(origin, target);
        var instance = SpawnStageInstance(binding, origin, rotation);
        if (instance == null)
        {
            return duration;
        }

        _controller.InitializeProjectile(instance, origin,
            () => returnsToCaster ? _controller.PlacementResolver.ResolveProjectileOrigin()
                : _controller.PlacementResolver.ResolveProjectileTarget(), motion, returnsToCaster);

        return duration;
    }
}
