using System;
using System.Linq;
using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class L2SkillVisualController : MonoBehaviour, ISkillVisualPlaybackHost
{
    public const float DefaultCreatureHeight = 2f;
    public L2SkillVisualAsset Skill;
    public Transform CastPoint;
    public Transform TargetPoint;
    public Transform StageContainer;
    public Transform RuntimeContainer;
    public L2CreatureWardrobe MobCasterWardrobe;
    public int MobNpcId;
    public string MobSequenceName;
    public L2SkillVisualStageBinding[] StageBindings = Array.Empty<L2SkillVisualStageBinding>();
    public int SelectedStageIndex;
    public bool PlayOnEnable;
    internal bool IsPlaying { get; set; }

    private readonly L2SkillVisualInstances _instances = new L2SkillVisualInstances();
    private Coroutine _playbackRoutine;
    private L2SkillVisualPlayback _playback;
    private L2SkillVisualPlayback Playback => _playback ??= new L2SkillVisualPlayback(this, _instances, FinishPlayback);
    private readonly SkillVisualPlacementContext _placementContext = new SkillVisualPlacementContext();
    private L2SkillVisualPlacementResolver _placementResolver;
    internal L2SkillVisualPlacementResolver PlacementResolver
    {
        get
        {
            _placementContext.Owner = transform;
            _placementContext.CastPoint = CastPoint;
            _placementContext.TargetPoint = TargetPoint;
            _placementContext.CreatureHeight = DefaultCreatureHeight;
            return _placementResolver ??= new L2SkillVisualPlacementResolver(_placementContext);
        }
    }
    L2SkillVisualAsset ISkillVisualPlaybackHost.Skill => Skill;
    L2SkillVisualStageBinding[] ISkillVisualPlaybackHost.StageBindings => StageBindings;
    int ISkillVisualPlaybackHost.MobNpcId => MobNpcId;
    string ISkillVisualPlaybackHost.MobSequenceName => MobSequenceName;
    Transform ISkillVisualPlaybackHost.RuntimeContainer => RuntimeContainer;
    internal bool HasActiveProjectiles => RuntimeContainer != null &&
        RuntimeContainer.GetComponentsInChildren<L2SkillProjectileRuntime>().Any(projectile => projectile.IsFlying);
    bool ISkillVisualPlaybackHost.HasActiveProjectiles => HasActiveProjectiles;
    L2SkillVisualPlacementResolver ISkillVisualPlaybackHost.PlacementResolver => PlacementResolver;
    void ISkillVisualPlaybackHost.EnsureRuntimeContainer() => EnsureRuntimeContainer();
    void ISkillVisualPlaybackHost.InitializeProjectile(GameObject instance, Vector3 origin,
        Func<Vector3> target, ProjectileMotionData motion, bool returnsToCaster)
    {
        var projectile = instance.GetComponent<L2SkillProjectileRuntime>();
        if (projectile == null)
            projectile = instance.AddComponent<L2SkillProjectileRuntime>();
        projectile.Initialize(origin, target, motion, returnsToCaster);
    }
#if UNITY_EDITOR
    private L2SkillVisualEditorPreview _editorPreview;
#endif

    public string[] GetStageDisplayNames()
    {
        return (StageBindings ?? Array.Empty<L2SkillVisualStageBinding>())
            .Select((x, i) => x == null ? $"Stage {i}" : x.GetDisplayName(i))
            .ToArray();
    }

    public void SetSelectedStage(int index, bool preview)
    {
        var maxIndex = Math.Max(0, (StageBindings?.Length ?? 1) - 1);
        SelectedStageIndex = Mathf.Clamp(index, 0, maxIndex);
        if (preview)
        {
            PreviewSelectedStage();
        }
    }

    public void PreviewSelectedStage()
    {
        Stop();
        var binding = GetSelectedBinding();
        if (binding?.StageRoot == null)
        {
            return;
        }

        if (binding.Role == L2SkillVisualStagePlaybackRole.Projectile)
        {
            PlayStageAt(SelectedStageIndex);
            return;
        }

        L2SkillVisualTemplate.Deactivate(StageBindings);
        binding.StageRoot.transform.position = PlacementResolver.ResolveStagePosition(binding);
        binding.StageRoot.transform.rotation = PlacementResolver.ResolveStageRotation(binding);
        binding.StageRoot.SetActive(true);
        PlayParticleSystems(binding.StageRoot);
    }

    public void PreviewStageAt(int index)
    {
        SetSelectedStage(index, preview: false);
        PreviewSelectedStage();
    }

    public void PlayStageAt(int index)
    {
        SetSelectedStage(index, preview: false);
        if (!Application.isPlaying)
        {
#if UNITY_EDITOR
            PreviewStagesInEditor(SelectedStageIndex, stopAfterCurrentStage: true);
#else
            PreviewSelectedStage();
#endif
            return;
        }

        PlaySelectedStage();
    }

    public void PlayAllStagesFrom(int index)
    {
        SetSelectedStage(index, preview: false);
        L2SkillVisualTimeline.ValidateStandaloneTimeline(Skill, StageBindings, SelectedStageIndex, MobNpcId, MobSequenceName);
        if (!Application.isPlaying)
        {
#if UNITY_EDITOR
            PreviewStagesInEditor(SelectedStageIndex, stopAfterCurrentStage: false);
#else
            PreviewSelectedStage();
#endif
            return;
        }

        Stop();
        PlayMobCasterAnimation();
        IsPlaying = true;
        _playbackRoutine = StartCoroutine(Playback.PlayAllStagesRoutine(SelectedStageIndex));
    }

    public void PlaySelectedStage()
    {
        if (!Application.isPlaying)
        {
            PreviewSelectedStage();
            return;
        }

        Stop();
        var binding = GetSelectedBinding();
        if (binding == null)
        {
            return;
        }

        IsPlaying = true;
        _playbackRoutine = StartCoroutine(Playback.PlaySelectedStageRoutine(binding));
    }

    public void PlayAllStages()
    {
        L2SkillVisualTimeline.ValidateStandaloneTimeline(Skill, StageBindings, 0, MobNpcId, MobSequenceName);
        if (!Application.isPlaying)
        {
#if UNITY_EDITOR
            PreviewStagesInEditor(0, stopAfterCurrentStage: false);
#else
            PreviewSelectedStage();
#endif
            return;
        }

        Stop();
        PlayMobCasterAnimation();
        IsPlaying = true;
        _playbackRoutine = StartCoroutine(Playback.PlayAllStagesRoutine(0));
    }

    private void PlayMobCasterAnimation()
    {
        if (MobCasterWardrobe != null)
        {
            MobCasterWardrobe.ApplyAnimation();
        }
    }

    public void Stop()
    {
        if (_playbackRoutine != null)
        {
            StopCoroutine(_playbackRoutine);
            _playbackRoutine = null;
        }

#if UNITY_EDITOR
        _editorPreview?.Stop();
#endif
        IsPlaying = false;
        ClearRuntimeInstances();
        L2SkillVisualTemplate.Deactivate(StageBindings);
    }

    public void RebuildStageBindingsFromChildren()
    {
        var sourceRoot = StageContainer != null ? StageContainer : transform;
        StageBindings = L2SkillVisualTemplate.ReadChildren(sourceRoot);
        SelectedStageIndex = Mathf.Clamp(SelectedStageIndex, 0, Math.Max(0, StageBindings.Length - 1));
    }

    public void ApplySkillTemplate(L2SkillVisualAsset skill)
    {
        Stop();
        Skill = skill;
        EnsureAuthoringContainers();
        L2SkillVisualTemplate.Clear(StageContainer);

        if (skill == null)
        {
            StageBindings = Array.Empty<L2SkillVisualStageBinding>();
            SelectedStageIndex = 0;
            return;
        }

        var templateController = skill.PreviewPrefab != null
            ? skill.PreviewPrefab.GetComponent<L2SkillVisualController>()
            : null;
        if (templateController != null && templateController != this)
        {
            StageBindings = L2SkillVisualTemplate.CopyPrefab(templateController, CastPoint, TargetPoint, StageContainer);
            SelectedStageIndex = Mathf.Clamp(SelectedStageIndex, 0, Math.Max(0, StageBindings.Length - 1));
            return;
        }

        StageBindings = L2SkillVisualTemplate.ReadAsset(skill);
        SelectedStageIndex = Mathf.Clamp(SelectedStageIndex, 0, Math.Max(0, StageBindings.Length - 1));
    }

    internal static void PlayParticleSystems(GameObject root) => L2SkillVisualInstances.PlayParticles(root);

    internal float PlayStageBinding(L2SkillVisualStageBinding binding) => Playback.PlayStageBinding(binding);

    internal static float GetStageParticleLifetime(L2SkillVisualStageBinding binding) => L2SkillVisualPlayback.GetStageParticleLifetime(binding);

    private void FinishPlayback()
    {
        IsPlaying = false;
        _playbackRoutine = null;
    }

#if UNITY_EDITOR
    public void PreviewStagesInEditor(int startIndex, bool stopAfterCurrentStage)
    {
        if (Application.isPlaying)
        {
            PlayAllStagesFrom(startIndex);
            return;
        }

        (_editorPreview ??= new L2SkillVisualEditorPreview(this)).Play(startIndex, stopAfterCurrentStage);
    }
#endif

    private L2SkillVisualStageBinding GetSelectedBinding()
    {
        var bindings = StageBindings ?? Array.Empty<L2SkillVisualStageBinding>();
        if (bindings.Length == 0)
        {
            return null;
        }

        SelectedStageIndex = Mathf.Clamp(SelectedStageIndex, 0, bindings.Length - 1);
        return bindings[SelectedStageIndex];
    }

    internal void EnsureRuntimeContainer()
    {
        if (RuntimeContainer != null)
        {
            return;
        }

        RuntimeContainer = L2SkillVisualTemplate.EnsureChild(transform, null, "Runtime");
    }

    private void EnsureAuthoringContainers()
    {
        CastPoint = L2SkillVisualTemplate.EnsureChild(transform, CastPoint, "CastPoint");
        TargetPoint = L2SkillVisualTemplate.EnsureChild(transform, TargetPoint, "TargetPoint");
        StageContainer = L2SkillVisualTemplate.EnsureChild(transform, StageContainer, "Stages");
        RuntimeContainer = L2SkillVisualTemplate.EnsureChild(transform, RuntimeContainer, "Runtime");
    }

    private void ClearRuntimeInstances()
    {
        _instances.Clear(RuntimeContainer);
    }

    internal void StopCastingEffects()
    {
        _instances.StopCasting();
    }

    internal void StopShotEffects()
    {
        _instances.StopShot();
    }

    private void OnEnable()
    {
        if (PlayOnEnable && Application.isPlaying)
        {
            PlayAllStages();
        }
    }

    private void OnDisable()
    {
        Stop();
    }

}

