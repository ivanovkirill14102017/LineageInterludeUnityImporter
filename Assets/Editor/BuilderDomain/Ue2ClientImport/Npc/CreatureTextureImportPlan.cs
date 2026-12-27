using L2Viewer.PackageCore;
using L2Viewer.SceneDomain.Services.MaterialServices;

internal sealed class CreatureTextureImportPlan
{
    public CreatureTextureImportPlan(string textureReference, TextureData textureData, MaterialKnownTraits traits)
    {
        TextureReference = textureReference;
        TextureData = textureData;
        Traits = traits;
    }

    public string TextureReference { get; }
    public TextureData TextureData { get; }
    public MaterialKnownTraits Traits { get; }
}
