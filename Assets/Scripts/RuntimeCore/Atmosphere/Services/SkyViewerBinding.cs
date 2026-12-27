using System;
using UnityEngine;

public sealed class SkyViewerBinding
{
    private Camera _camera;
    private CameraClearFlags _previousClearFlags;
    private Color _previousBackgroundColor;
    private bool _configured;

    public Camera Camera => _camera;

    public Camera Bind()
    {
        Camera found = null;
        foreach (var candidate in Camera.allCameras)
        {
            if (!candidate.CompareTag("MainCamera"))
                continue;
            if (found != null)
                throw new InvalidOperationException("SharedSky found multiple active MainCamera cameras.");
            found = candidate;
        }
        if (found == null)
            throw new InvalidOperationException("SharedSky requires one active camera tagged MainCamera.");
        if (found == _camera && _configured)
            return found;

        Restore();
        _camera = found;
        _previousClearFlags = found.clearFlags;
        _previousBackgroundColor = found.backgroundColor;
        found.clearFlags = CameraClearFlags.SolidColor;
        _configured = true;
        return found;
    }

    public void Restore()
    {
        if (_camera != null && _configured)
        {
            _camera.clearFlags = _previousClearFlags;
            _camera.backgroundColor = _previousBackgroundColor;
        }
        _configured = false;
        _camera = null;
    }
}
