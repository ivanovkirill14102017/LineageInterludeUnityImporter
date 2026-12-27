using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class DefaultFlame01Override : MonoBehaviour
{
    [Header("Preset")]
    public DefaultFlame01Preset Preset = DefaultFlame01Preset.Torch;
    public bool CastShadows = true;

    private DefaultFlameEffect _effect;

    private void OnEnable() => Apply();
    private void OnValidate() => Apply();
    private void FixedUpdate() => _effect?.Tick();

    [ContextMenu("Rebuild Effect Children")]
    private void RebuildEffectChildren() => Apply();

    private void Apply()
    {
        _effect ??= new DefaultFlameEffect(transform);
        _effect.Apply(Preset, CastShadows);
    }
}
