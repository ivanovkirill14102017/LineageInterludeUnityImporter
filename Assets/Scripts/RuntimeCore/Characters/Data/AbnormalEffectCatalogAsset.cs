using System;
using UnityEngine;

public sealed class AbnormalEffectCatalogAsset : ScriptableObject
{
    public AbnormalEffectEntry[] Effects = Array.Empty<AbnormalEffectEntry>();
}

[Serializable]
public sealed class AbnormalEffectEntry
{
    public int Mask;
    public string ClientClassName;
    public AbnormalEffectEmitter[] Emitters = Array.Empty<AbnormalEffectEmitter>();
}

[Serializable]
public sealed class AbnormalEffectEmitter
{
    public string Reference;
    public GameObject Prefab;
}
