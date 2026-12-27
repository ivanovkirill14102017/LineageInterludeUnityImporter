using System;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class SharedSkyController : MonoBehaviour
{
    public SkyTimeProfileData TimeProfiles = new SkyTimeProfileData();
    public Transform GeometryRoot;
    public float MaxLayerRadius;
    public SkyLayerBinding[] Layers = Array.Empty<SkyLayerBinding>();
    public SkyCelestialBody Sun;
    public SkyCelestialBody Moon;
    public float CloudPanRate;
    [Range(0f, 1f)] public float CloudMinimumOpacity = 0.55f;
    [Range(0f, 1f)] public float CloudMaximumOpacity = 0.85f;
    [Range(0f, 1f)] public float CloudMinimumBrightness = 0.7f;
    public float CloudVariationPeriodSeconds = 75f;
    public int EnvironmentType;
    [Range(0f, 24f)] public float TimeOfDayHours = 12f;
    public bool ShowTimeSlider = true;

    private SharedSkyVisualRuntime _runtime;

    public Camera ViewerCamera => _runtime?.ViewerCamera;
    public Vector3 SunDirection => _runtime?.SunDirection ?? Vector3.zero;
    public Vector3 MoonDirection => -SunDirection;
    public bool IsStandalonePreview => SceneManager.GetActiveScene().handle == gameObject.scene.handle;

    private void LateUpdate()
    {
        if (!Application.isPlaying) return;
        _runtime ??= new SharedSkyVisualRuntime();
        _runtime.Update(new SkyVisualInput(TimeProfiles, GeometryRoot, MaxLayerRadius,
            Layers, Sun, Moon, CloudPanRate, CloudMinimumOpacity, CloudMaximumOpacity,
            CloudMinimumBrightness, CloudVariationPeriodSeconds, EnvironmentType,
            TimeOfDayHours));
    }

    private void OnGUI() => SkyTimeSlider.Draw(this);
    private void OnDestroy() => _runtime?.Dispose();
}
