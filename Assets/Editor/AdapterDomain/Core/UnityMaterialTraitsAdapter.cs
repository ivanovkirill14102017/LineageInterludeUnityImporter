using UnityEngine;

internal static class UnityMaterialTraitsAdapter
{
    public static void ApplyMaterialTraits(Material material, L2Viewer.SceneDomain.Services.MaterialServices.MaterialKnownTraits traits)
    {
        material.enableInstancing = true;

        var pipeline = L2MaterialUtility.DetectPipeline(material.shader);

        if (pipeline == L2MaterialUtility.PipelineKind.HighDefinition)
        {
            material.SetFloat("_Smoothness", traits.HasSpecularInput ? 0.75f : 0.25f);
        }
        else
        {
            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", traits.HasSpecularInput ? 0.75f : 0.25f);
            }

            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", traits.HasSpecularInput ? 0.75f : 0.25f);
            }
        }

        if (traits == null || traits.BlendModeHint == L2Viewer.SceneDomain.Services.MaterialServices.MaterialBlendModeHint.Unknown)
            return;

        if (traits.TwoSided == true)
        {
            if (material.HasProperty("_DoubleSidedEnable"))
            {
                material.SetFloat("_DoubleSidedEnable", 1f);
            }

            if (material.HasProperty("_Cull"))
            {
                material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            }

            material.doubleSidedGI = true;
        }

        if (traits.BlendModeHint == L2Viewer.SceneDomain.Services.MaterialServices.MaterialBlendModeHint.Masked || traits.HasMaskInput)
        {
            L2MaterialUtility.ConfigureCutout(material);
        }

        if (traits.BlendModeHint == L2Viewer.SceneDomain.Services.MaterialServices.MaterialBlendModeHint.Translucent)
        {
            L2MaterialUtility.ConfigureTransparent(
                material,
                UnityEngine.Rendering.BlendMode.SrcAlpha,
                UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha,
                premultiplyKeyword: pipeline == L2MaterialUtility.PipelineKind.Legacy);
        }
        else if (traits.BlendModeHint == L2Viewer.SceneDomain.Services.MaterialServices.MaterialBlendModeHint.Additive)
        {
            L2MaterialUtility.ConfigureTransparent(
                material,
                UnityEngine.Rendering.BlendMode.SrcAlpha,
                UnityEngine.Rendering.BlendMode.One,
                premultiplyKeyword: pipeline == L2MaterialUtility.PipelineKind.Legacy);
        }
        else if (traits.BlendModeHint == L2Viewer.SceneDomain.Services.MaterialServices.MaterialBlendModeHint.Modulated)
        {
            L2MaterialUtility.ConfigureTransparent(
                material,
                UnityEngine.Rendering.BlendMode.DstColor,
                UnityEngine.Rendering.BlendMode.Zero,
                premultiplyKeyword: pipeline == L2MaterialUtility.PipelineKind.Legacy,
                modulateKeyword: pipeline == L2MaterialUtility.PipelineKind.Universal);
        }

        if (pipeline == L2MaterialUtility.PipelineKind.HighDefinition)
        {
            if (traits.BlendModeHint == L2Viewer.SceneDomain.Services.MaterialServices.MaterialBlendModeHint.Translucent ||
                traits.BlendModeHint == L2Viewer.SceneDomain.Services.MaterialServices.MaterialBlendModeHint.Modulated)
            {
                material.SetFloat("_BlendMode", 0f);
            }

            if (traits.BlendModeHint == L2Viewer.SceneDomain.Services.MaterialServices.MaterialBlendModeHint.Additive)
            {
                material.SetFloat("_BlendMode", 2f);
                material.EnableKeyword("_BLENDMODE_ADD");
            }

            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

            if (traits.BlendModeHint == L2Viewer.SceneDomain.Services.MaterialServices.MaterialBlendModeHint.Translucent &&
                material.HasProperty("_EnableBlendModePreserveSpecularLighting"))
            {
                material.SetFloat("_EnableBlendModePreserveSpecularLighting", 0f);
            }
        }

        if (traits.HasSelfIlluminationInput)
        {
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            material.EnableKeyword("_EMISSION");
            if (material.HasProperty("_UseEmissiveIntensity"))
            {
                material.SetFloat("_UseEmissiveIntensity", 1f);
            }
        }
    }}
