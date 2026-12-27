using UnityEngine;

internal sealed class StaticMeshPlacementAsset
{
    public StaticMeshPlacementAsset(
        Mesh renderMesh,
        Material[] materials,
        Texture2D[][] flipbooks,
        GameObject prefab)
    {
        RenderMesh = renderMesh;
        Materials = materials;
        Flipbooks = flipbooks;
        Prefab = prefab;
    }

    public Mesh RenderMesh { get; }
    public Material[] Materials { get; }
    public Texture2D[][] Flipbooks { get; }
    public GameObject Prefab { get; }
    public bool HasPrefab => Prefab != null;
}

