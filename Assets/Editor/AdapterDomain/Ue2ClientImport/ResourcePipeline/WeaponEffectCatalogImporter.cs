using System.Linq;
using L2Viewer.SceneDomain.Models;
using UnityEditor;
using UnityEngine;

internal static class WeaponEffectCatalogImporter
{
    public static L2WeaponEffectCatalogAsset Resolve(SceneWeaponEffectCatalogData source)
    {
        var folder = $"{MapImportPaths.OutputRoot}/Managed/WeaponEffects";
        ClientAssetPaths.EnsureFolderExists(folder);
        var path = $"{folder}/WeaponEffectCatalog.asset";
        var asset = AssetDatabase.LoadAssetAtPath<L2WeaponEffectCatalogAsset>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<L2WeaponEffectCatalogAsset>();
            AssetDatabase.CreateAsset(asset, path);
        }
        asset.CubeTextureReference = source.CubeTextureReference;
        asset.HeroWeaponTextureReference = source.HeroWeaponTextureReference;
        asset.HeroAuraTextureReference = source.HeroAuraTextureReference;
        asset.HeroAuraMeshReference = source.HeroAuraMeshReference;
        asset.EnchantMeshShow = source.EnchantMeshShow;
        asset.EnchantEffectShow = source.EnchantEffectShow;
        asset.EnchantProfiles = source.EnchantProfiles.Select(x => new L2WeaponEnchantProfile
        {
            Level = x.Level, R1 = x.R1, G1 = x.G1, B1 = x.B1,
            R2 = x.R2, G2 = x.G2, B2 = x.B2, Opacity = x.Opacity, Num = x.Num
        }).ToArray();
        asset.ShotSections = source.ShotSections.Select(section => new L2WeaponShotSection
        {
            Name = section.Name,
            Entries = section.Entries.Select(entry => new L2WeaponShotEntry
            {
                Key = entry.Key, Value = entry.Value
            }).ToArray()
        }).ToArray();
        EditorUtility.SetDirty(asset);
        return asset;
    }
}
