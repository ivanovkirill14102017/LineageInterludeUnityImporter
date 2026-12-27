using L2Viewer.SceneDomain.Services.MaterialServices;

internal static class UnityMaterialImportPolicy
{
    public static bool NeedsAlpha(MaterialKnownTraits traits)
    {
        if (traits == null)
        {
            return false;
        }

        return traits.BlendModeHint == MaterialBlendModeHint.Translucent ||
               traits.BlendModeHint == MaterialBlendModeHint.Additive ||
               traits.BlendModeHint == MaterialBlendModeHint.Modulated;
    }

}
