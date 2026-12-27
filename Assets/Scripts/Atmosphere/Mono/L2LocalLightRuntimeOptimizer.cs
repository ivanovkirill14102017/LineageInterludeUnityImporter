using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class L2LocalLightRuntimeOptimizer : MonoBehaviour
{
    [Header("Budgets")]
    public int MaxActiveLights = 70;
    public int MaxShadowLights = 2;

    [Header("Distances")]
    public float MaxLightDistance = 200f;
    public float MaxShadowDistance = 12f;

    [Header("Refresh")]
    public float EvaluationIntervalSeconds = 2f;
    public float DiscoveryIntervalSeconds = 4f;
    public bool AffectBakedLights = false;

    [Header("Editor Preview")]
    public bool PreviewInEditMode = true;
    public float EditorEvaluationIntervalSeconds = 2f;
    public float EditorDiscoveryIntervalSeconds = 4f;

    private readonly List<ManagedLight> _managedLights = new List<ManagedLight>(128);
    private float _nextEvaluationTime;
    private float _nextDiscoveryTime;
    private double _nextEditorEvaluationTime;
    private double _nextEditorDiscoveryTime;

    private void OnEnable()
    {
        if (Application.isPlaying)
        {
            _nextEvaluationTime = 0f;
            _nextDiscoveryTime = 0f;
            DiscoverLights();
            EvaluateLights(force: true);
        }
#if UNITY_EDITOR
        EditorApplication.update -= EditorTick;
        EditorApplication.update += EditorTick;
        _nextEditorEvaluationTime = 0d;
        _nextEditorDiscoveryTime = 0d;
        if (!Application.isPlaying && PreviewInEditMode)
        {
            DiscoverLights();
            EvaluateLights(force: true);
        }
#endif
    }

    private void Update()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        var now = Time.unscaledTime;
        if (now >= _nextDiscoveryTime)
        {
            DiscoverLights();
            _nextDiscoveryTime = now + Mathf.Max(0.25f, DiscoveryIntervalSeconds);
        }

        if (now >= _nextEvaluationTime)
        {
            EvaluateLights(force: false);
            _nextEvaluationTime = now + Mathf.Max(0.05f, EvaluationIntervalSeconds);
        }
    }

    private void OnDisable()
    {
        if (Application.isPlaying)
        {
            RestoreLights();
        }
#if UNITY_EDITOR
        EditorApplication.update -= EditorTick;
        if (!Application.isPlaying)
        {
            RestoreLights();
        }
#endif
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            return;
        }

        if (PreviewInEditMode)
        {
            DiscoverLights();
            EvaluateLights(force: true);
            return;
        }

        RestoreLights();
    }

    [ContextMenu("Refresh Managed Lights")]
    public void RefreshManagedLights()
    {
        DiscoverLights();
        EvaluateLights(force: true);
    }

#if UNITY_EDITOR
    private void EditorTick()
    {
        if (Application.isPlaying || this == null || !isActiveAndEnabled)
        {
            return;
        }

        if (!PreviewInEditMode)
        {
            return;
        }

        var now = EditorApplication.timeSinceStartup;
        if (now >= _nextEditorDiscoveryTime)
        {
            DiscoverLights();
            _nextEditorDiscoveryTime = now + System.Math.Max(0.25d, EditorDiscoveryIntervalSeconds);
        }

        if (now >= _nextEditorEvaluationTime)
        {
            EvaluateLights(force: false);
            _nextEditorEvaluationTime = now + System.Math.Max(0.1d, EditorEvaluationIntervalSeconds);
        }
    }
#endif

    private void DiscoverLights()
    {
        var previousLights = new Dictionary<int, ManagedLight>(_managedLights.Count);
        for (var i = 0; i < _managedLights.Count; i++)
        {
            var managed = _managedLights[i];
            if (managed.Light == null)
            {
                continue;
            }

            previousLights[managed.Light.GetInstanceID()] = managed;
        }

        _managedLights.Clear();

        var lights = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (var i = 0; i < lights.Length; i++)
        {
            var light = lights[i];
            if (!ShouldManage(light))
            {
                continue;
            }

            if (previousLights.TryGetValue(light.GetInstanceID(), out var managed))
            {
                _managedLights.Add(managed);
                continue;
            }

            _managedLights.Add(new ManagedLight(light, light.enabled, light.shadows));
        }
    }

    private void EvaluateLights(bool force)
    {
        if (_managedLights.Count == 0)
            return;
        var slots = new List<LightBudgetPlanner.LightSlot>(_managedLights.Count);
        var indices = new List<int>(_managedLights.Count);
        for (var i = 0; i < _managedLights.Count; i++)
        {
            var managed = _managedLights[i];
            if (managed.Light == null)
                continue;
            slots.Add(new LightBudgetPlanner.LightSlot(
                managed.Light.transform.position, managed.OriginalEnabled, managed.OriginalShadows));
            indices.Add(i);
        }
        var decisions = LightBudgetPlanner.Plan(slots, transform.position,
            MaxActiveLights, MaxShadowLights, MaxLightDistance, MaxShadowDistance);
        for (var i = 0; i < indices.Count; i++)
        {
            var light = _managedLights[indices[i]].Light;
            ApplyLightState(light, decisions[i].Enabled, decisions[i].Shadows, force);
        }
    }

    private void RestoreLights()
    {
        for (var i = 0; i < _managedLights.Count; i++)
        {
            var managed = _managedLights[i];
            if (managed.Light == null)
            {
                continue;
            }

            managed.Light.enabled = managed.OriginalEnabled;
            managed.Light.shadows = managed.OriginalShadows;
        }
    }

    private bool ShouldManage(Light light)
    {
        if (light == null || !light.gameObject.scene.IsValid())
        {
            return false;
        }

        if (light.type != LightType.Point && light.type != LightType.Spot)
        {
            return false;
        }

        if (!AffectBakedLights && light.lightmapBakeType == LightmapBakeType.Baked)
        {
            return false;
        }

        return true;
    }

    private static void ApplyLightState(Light light, bool enabled, LightShadows shadows, bool force)
    {
        if (light == null)
        {
            return;
        }

        if (force || light.enabled != enabled)
        {
            light.enabled = enabled;
        }

        if (force || light.shadows != shadows)
        {
            light.shadows = shadows;
        }
    }

    private readonly struct ManagedLight
    {
        public ManagedLight(Light light, bool originalEnabled, LightShadows originalShadows)
        {
            Light = light;
            OriginalEnabled = originalEnabled;
            OriginalShadows = originalShadows;
        }

        public Light Light { get; }
        public bool OriginalEnabled { get; }
        public LightShadows OriginalShadows { get; }
    }

}
