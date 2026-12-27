using UnityEngine;

public sealed class SharedSkyVisualRuntime
{
    private readonly SkyViewerBinding _viewer = new SkyViewerBinding();
    private readonly SkyVisualRenderer _renderer = new SkyVisualRenderer();
    private bool _validated;

    public Camera ViewerCamera => _viewer.Camera;
    public Vector3 SunDirection { get; private set; }

    public void Update(SkyVisualInput input)
    {
        if (!_validated)
        {
            SkyVisualRenderer.Validate(input);
            _validated = true;
        }
        var camera = _viewer.Bind();
        var hour = input.Hour;
        var profile = input.TimeProfiles.GetProfile(input.EnvironmentType);
        SunDirection = SkyOrbit.SunDirection(hour);
        _renderer.Render(input, camera, profile, SunDirection, Time.time);
    }

    public void Dispose() => _viewer.Restore();
}
