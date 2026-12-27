using System;
using UnityEngine;

public sealed class L2WeaponEffectCatalogAsset : ScriptableObject
{
    public string CubeTextureReference;
    public string HeroWeaponTextureReference;
    public string HeroAuraTextureReference;
    public string HeroAuraMeshReference;
    public int EnchantMeshShow;
    public int EnchantEffectShow;
    public L2WeaponEnchantProfile[] EnchantProfiles = Array.Empty<L2WeaponEnchantProfile>();
    public L2WeaponShotSection[] ShotSections = Array.Empty<L2WeaponShotSection>();
}

[Serializable]
public sealed class L2WeaponEnchantProfile
{
    public int Level;
    public int R1, G1, B1, R2, G2, B2;
    public float Opacity, Num;
}

[Serializable]
public sealed class L2WeaponShotSection
{
    public string Name;
    public L2WeaponShotEntry[] Entries = Array.Empty<L2WeaponShotEntry>();
}

[Serializable]
public sealed class L2WeaponShotEntry
{
    public string Key;
    public string Value;
}
