using System;
using L2Viewer.SceneDomain.Models;
using UnityEngine;

internal static class ParticleMaterialAdapter
{
    internal static string BuildMaterialPath(string reference, SceneParticleDrawStyle style) =>
        ClientAssetPaths.BuildClientPackageAssetPath(ClientAssetPaths.ManagedParticleMaterialsRoot,
            $"{reference}_PTDS_{(byte)style}", "MAT", "mat", "Particles/Materials");

    internal static void ApplyShadowPolicy(Material material, bool receiveShadows)
    {
        if (material.HasProperty("_ReceiveShadows"))
            material.SetFloat("_ReceiveShadows", receiveShadows ? 1f : 0f);
        if (receiveShadows) material.DisableKeyword("_RECEIVE_SHADOWS_OFF");
        else material.EnableKeyword("_RECEIVE_SHADOWS_OFF");
    }
    internal static void ConfigureDrawStyle(Material material, SceneParticleDrawStyle drawStyle)
    {
        switch (drawStyle)
        {
            case SceneParticleDrawStyle.Regular: // PTDS_Regular
                L2MaterialUtility.ConfigureTransparent(material, UnityEngine.Rendering.BlendMode.One, UnityEngine.Rendering.BlendMode.Zero, false);
                return;
            case SceneParticleDrawStyle.AlphaBlend: // PTDS_AlphaBlend
                L2MaterialUtility.ConfigureTransparent(material, UnityEngine.Rendering.BlendMode.SrcAlpha, UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha, false);
                SetUrpBlendMode(material, 0f);
                return;
            case SceneParticleDrawStyle.Modulated: // PTDS_Modulated
                L2MaterialUtility.ConfigureTransparent(material, UnityEngine.Rendering.BlendMode.DstColor, UnityEngine.Rendering.BlendMode.Zero, false, true);
                SetUrpBlendMode(material, 3f);
                return;
            case SceneParticleDrawStyle.Translucent: // PTDS_Translucent: black source pixels are transparent.
                L2MaterialUtility.ConfigureTransparent(material, UnityEngine.Rendering.BlendMode.One, UnityEngine.Rendering.BlendMode.One, false);
                SetUrpBlendMode(material, 2f);
                return;
            case SceneParticleDrawStyle.AlphaModulate: // PTDS_AlphaModulate_MightNotFogCorrectly
                L2MaterialUtility.ConfigureTransparent(material, UnityEngine.Rendering.BlendMode.DstColor, UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha, false, true);
                return;
            case SceneParticleDrawStyle.Darken: // PTDS_Darken
                L2MaterialUtility.ConfigureTransparent(material, UnityEngine.Rendering.BlendMode.Zero, UnityEngine.Rendering.BlendMode.OneMinusSrcColor, false);
                return;
            case SceneParticleDrawStyle.Brighten: // PTDS_Brighten
                L2MaterialUtility.ConfigureTransparent(material, UnityEngine.Rendering.BlendMode.One, UnityEngine.Rendering.BlendMode.One, false);
                SetUrpBlendMode(material, 2f);
                return;
            default:
                throw new InvalidOperationException($"Unsupported Unreal EParticleDrawStyle value {(byte)drawStyle}.");
        }
    }

    private static void SetUrpBlendMode(Material material, float blendMode)
    {
        if (material.HasProperty("_Blend"))
        {
            material.SetFloat("_Blend", blendMode);
        }
    }

    internal static void SuppressSpecular(Material material)
    {
        SetFloat(material, "_SpecularHighlights", 0f);
        SetFloat(material, "_EnvironmentReflections", 0f);
        SetFloat(material, "_BlendModePreserveSpecular", 0f);
        SetFloat(material, "_EnableBlendModePreserveSpecularLighting", 0f);
        material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
    }

    internal static void ApplyMeshFaces(Material material, bool renderTwoSided)
    {
        if (renderTwoSided)
        {
            SetFloat(material, "_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            SetFloat(material, "_DoubleSidedEnable", 1f);
            material.doubleSidedGI = true;
        }
    }

    private static void SetFloat(Material material, string property, float value)
    {
        if (material.HasProperty(property))
            material.SetFloat(property, value);
    }
}
