using System.Collections.Generic;
using UnityEngine;

public sealed class L2SkillVisualInstances
{
    private readonly List<GameObject> _all = new List<GameObject>();
    private readonly List<GameObject> _casting = new List<GameObject>();
    private readonly List<GameObject> _shot = new List<GameObject>();

    public void Register(GameObject instance, L2SkillVisualStageBinding binding)
    {
        _all.Add(instance);
        if (binding.Placement?.Phase == L2SkillVisualPhase.Casting)
            _casting.Add(instance);
        else if (binding.Placement?.Phase == L2SkillVisualPhase.Shot &&
                 binding.Role != L2SkillVisualStagePlaybackRole.Projectile)
            _shot.Add(instance);
    }

    public void StopCasting()
    {
        StopEmitting(_casting);
        _casting.Clear();
    }

    public void StopShot()
    {
        StopEmitting(_shot);
        _shot.Clear();
    }

    public void Clear(Transform runtimeContainer)
    {
        for (var i = _all.Count - 1; i >= 0; i--)
            DestroyObject(_all[i]);
        _all.Clear();
        _casting.Clear();
        _shot.Clear();

        if (runtimeContainer == null)
            return;
        for (var i = runtimeContainer.childCount - 1; i >= 0; i--)
            DestroyObject(runtimeContainer.GetChild(i).gameObject);
    }

    public static void PlayParticles(GameObject root)
    {
        if (root == null)
            return;
        foreach (var particle in root.GetComponentsInChildren<ParticleSystem>(true))
        {
            particle.Clear(true);
            particle.Play(true);
        }
    }

    public static void DestroyObject(GameObject target)
    {
        if (target == null)
            return;
        if (Application.isPlaying)
            Object.Destroy(target);
        else
            Object.DestroyImmediate(target);
    }

    private static void StopEmitting(IEnumerable<GameObject> instances)
    {
        foreach (var instance in instances)
        {
            if (instance == null)
                continue;
            foreach (var particle in instance.GetComponentsInChildren<ParticleSystem>(true))
                particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
