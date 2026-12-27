using UnityEngine;

[ExecuteAlways]
public class FlipbookMaterialAnimator : MonoBehaviour
{
    public Material targetMaterial;
    public string texturePropertyName = "";
    public Texture2D[] frames;
    public float frameRate = 15f;
    public bool interpolate = true;

    private FlipbookPlayback _playback;

    private void Start()
    {
        if (frames == null || frames.Length == 0)
            return;
        if (targetMaterial == null)
        {
            var renderer = GetComponent<Renderer>();
            if (renderer != null && renderer.sharedMaterial != null)
            {
                targetMaterial = new Material(renderer.sharedMaterial);
                renderer.material = targetMaterial;
            }
        }
        if (targetMaterial == null)
            return;
        if (string.IsNullOrEmpty(texturePropertyName))
            texturePropertyName = L2MaterialUtility.GetPrimaryTexturePropertyName(targetMaterial);

        _playback = new FlipbookPlayback(targetMaterial, frames, texturePropertyName, interpolate);
        if (interpolate && frames.Length > 1 && frames[0] != null && !_playback.CanInterpolate)
            interpolate = false;
    }

    private void Update() => _playback?.Step(targetMaterial, frames, frameRate, Time.deltaTime);
    private void OnDestroy() => _playback?.Dispose();
}
