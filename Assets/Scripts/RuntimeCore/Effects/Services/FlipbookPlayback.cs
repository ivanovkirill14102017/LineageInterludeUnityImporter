using UnityEngine;

public sealed class FlipbookPlayback
{
    private readonly string _textureProperty;
    private readonly Material _blendMaterial;
    private readonly RenderTexture _renderTexture;
    private float _currentFrame;

    public FlipbookPlayback(Material target, Texture2D[] frames,
        string textureProperty, bool interpolate)
    {
        _textureProperty = textureProperty;
        if (!interpolate || frames.Length <= 1 || frames[0] == null)
            return;
        var shader = Shader.Find("Hidden/FlipbookBlend");
        if (shader == null)
            return;
        _blendMaterial = new Material(shader);
        _renderTexture = new RenderTexture(frames[0].width, frames[0].height, 0,
            RenderTextureFormat.ARGB32)
        {
            useMipMap = true,
            autoGenerateMips = true
        };
        target.SetTexture(_textureProperty, _renderTexture);
    }

    public bool CanInterpolate => _blendMaterial != null && _renderTexture != null;

    public void Step(Material target, Texture2D[] frames, float frameRate, float deltaTime)
    {
        if (frames == null || frames.Length == 0 || target == null)
            return;
        if (frames.Length == 1)
        {
            target.SetTexture(_textureProperty, frames[0]);
            return;
        }
        _currentFrame += deltaTime * frameRate;
        while (_currentFrame >= frames.Length)
            _currentFrame -= frames.Length;
        var first = Mathf.FloorToInt(_currentFrame) % frames.Length;
        var second = (first + 1) % frames.Length;
        if (CanInterpolate)
        {
            _blendMaterial.SetTexture("_NextTex", frames[second]);
            _blendMaterial.SetFloat("_Blend", _currentFrame - Mathf.Floor(_currentFrame));
            Graphics.Blit(frames[first], _renderTexture, _blendMaterial);
        }
        else
            target.SetTexture(_textureProperty, frames[first]);
    }

    public void Dispose()
    {
        if (_renderTexture != null)
        {
            if (RenderTexture.active == _renderTexture)
                RenderTexture.active = null;
            _renderTexture.Release();
            Destroy(_renderTexture);
        }
        if (_blendMaterial != null)
            Destroy(_blendMaterial);
    }

    private static void Destroy(Object target)
    {
        if (Application.isPlaying)
            Object.Destroy(target);
        else
            Object.DestroyImmediate(target);
    }
}
