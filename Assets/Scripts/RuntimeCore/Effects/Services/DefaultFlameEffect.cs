using UnityEngine;

public sealed class DefaultFlameEffect
{
    private const string CoreName = "CoreFlame";
    private const string TonguesName = "FlameTongues";
    private const string EmbersName = "Embers";
    private const string SmokeName = "Smoke";
    private const string LightName = "FireLight";

    private readonly Transform _root;
    private DefaultFlame01Preset _preset;
    private bool _castShadows;
    private Light _fireLight;
    private FlamePresetSettings _settings;
    private DefaultFlameParticles _particles;


    public DefaultFlameEffect(Transform root) => _root = root;

    public void Apply(DefaultFlame01Preset preset, bool castShadows)
    {
        _preset = preset;
        _castShadows = castShadows;
        EnsureEffect();
        ApplyPreset();
    }

    public void Tick()
    {
        if (_fireLight == null)
        {
            CacheLight();
        }

        if (_fireLight == null || _fireLight.enabled == false)
        {
            return;
        }

        var flicker = 1f;
        if (_settings.FlickerAmplitude > 0f)
        {
            var time = GetEffectTime();
            flicker += Mathf.Sin(time * _settings.FlickerSpeed) * _settings.FlickerAmplitude * 0.35f;
            flicker += Mathf.Sin(time * (_settings.FlickerSpeed * 1.73f)) * _settings.FlickerAmplitude * 0.18f;
        }

        _fireLight.intensity = Mathf.Max(0f, _settings.LightIntensity * flicker);
    }

    private void CacheLight()
    {
        if (_fireLight != null)
        {
            return;
        }

        var lightTransform = _root.Find(LightName);
        if (lightTransform != null)
        {
            _fireLight = lightTransform.GetComponent<Light>();
        }
    }

    private static float GetEffectTime()
    {
        if (Application.isPlaying)
        {
            return Time.time;
        }

#if UNITY_EDITOR
        return (float)UnityEditor.EditorApplication.timeSinceStartup;
#else
        return 0f;
#endif
    }

    private void EnsureEffect()
    {
        _settings = BuildPresetSettings(_preset);
        _particles = new DefaultFlameParticles(_settings);

        var core = GetOrCreateChild(CoreName);
        var tongues = GetOrCreateChild(TonguesName);
        var embers = GetOrCreateChild(EmbersName);
        var smoke = GetOrCreateChild(SmokeName);
        var lightNode = GetOrCreateChild(LightName);

        DefaultFlameParticles.ConfigureEffectNodeTransform(core, Vector3.zero);
        DefaultFlameParticles.ConfigureEffectNodeTransform(tongues, Vector3.zero);
        DefaultFlameParticles.ConfigureEffectNodeTransform(embers, new Vector3(0f, _settings.FlameHeight * 0.08f, 0f));
        DefaultFlameParticles.ConfigureEffectNodeTransform(smoke, new Vector3(0f, _settings.FlameHeight * 0.22f, 0f));

        _particles.ConfigureCoreFlame(DefaultFlameParticles.GetOrAddParticleSystem(core));
        _particles.ConfigureTongues(DefaultFlameParticles.GetOrAddParticleSystem(tongues));
        _particles.ConfigureEmbers(DefaultFlameParticles.GetOrAddParticleSystem(embers));
        _particles.ConfigureSmoke(DefaultFlameParticles.GetOrAddParticleSystem(smoke));
        ConfigureLight(lightNode);
    }

    private void ConfigureLight(Transform lightTransform)
    {
        lightTransform.localPosition = new Vector3(0f, 0.54f, 0f);
        lightTransform.localRotation = Quaternion.identity;
        lightTransform.localScale = Vector3.one;

        _fireLight = lightTransform.GetComponent<Light>();
        if (_fireLight == null)
        {
            _fireLight = lightTransform.gameObject.AddComponent<Light>();
        }

        _fireLight.type = LightType.Point;
        ApplyStaticLightProperties();
        _fireLight.renderMode = LightRenderMode.Auto;
    }

    private void ApplyPreset()
    {
        _settings = BuildPresetSettings(_preset);
        CacheLight();
        ApplyStaticLightProperties();
    }

    private void ApplyStaticLightProperties()
    {
        if (_fireLight == null)
        {
            return;
        }

        _fireLight.color = new Color(1f, 0.56f, 0.22f, 1f);
        _fireLight.range = _settings.LightRange;
        _fireLight.intensity = _settings.LightIntensity;
        _fireLight.shadows = _castShadows ? LightShadows.Soft : LightShadows.None;
    }

    private Transform GetOrCreateChild(string childName)
    {
        var child = _root.Find(childName);
        if (child != null)
        {
            return child;
        }

        var go = new GameObject(childName);
        go.transform.SetParent(_root, false);
        return go.transform;
    }

    private static FlamePresetSettings BuildPresetSettings(DefaultFlame01Preset preset)
    {
        switch (preset)
        {
            case DefaultFlame01Preset.Campfire:
                return new FlamePresetSettings(
                    flameHeight: 4.2f,
                    flameWidth: 1.24f,
                    lightIntensity: 25.6f,
                    lightRange: 23.2f,
                    flickerAmplitude: 0.52f,
                    flickerSpeed: 5.6f,
                    emissionMultiplier: 3.7f,
                    particleSizeMultiplier: 5.2f,
                    particleSpeedMultiplier: 1.55f);
            default:
                return new FlamePresetSettings(
                    flameHeight: 2.4f,
                    flameWidth: 0.56f,
                    lightIntensity: 11.2f,
                    lightRange: 10.4f,
                    flickerAmplitude: 0.38f,
                    flickerSpeed: 8.2f,
                    emissionMultiplier: 1.64f,
                    particleSizeMultiplier: 3.2f,
                    particleSpeedMultiplier: 1.25f);
        }
    }

    internal readonly struct FlamePresetSettings
    {
        public FlamePresetSettings(
            float flameHeight,
            float flameWidth,
            float lightIntensity,
            float lightRange,
            float flickerAmplitude,
            float flickerSpeed,
            float emissionMultiplier,
            float particleSizeMultiplier,
            float particleSpeedMultiplier)
        {
            FlameHeight = flameHeight;
            FlameWidth = flameWidth;
            LightIntensity = lightIntensity;
            LightRange = lightRange;
            FlickerAmplitude = flickerAmplitude;
            FlickerSpeed = flickerSpeed;
            EmissionMultiplier = emissionMultiplier;
            ParticleSizeMultiplier = particleSizeMultiplier;
            ParticleSpeedMultiplier = particleSpeedMultiplier;
        }

        public float FlameHeight { get; }
        public float FlameWidth { get; }
        public float LightIntensity { get; }
        public float LightRange { get; }
        public float FlickerAmplitude { get; }
        public float FlickerSpeed { get; }
        public float EmissionMultiplier { get; }
        public float ParticleSizeMultiplier { get; }
        public float ParticleSpeedMultiplier { get; }
    }
}
