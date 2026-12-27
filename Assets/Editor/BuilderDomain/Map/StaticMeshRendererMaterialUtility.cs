using UnityEngine;

internal static class StaticMeshRendererMaterialUtility
{
    private static Material _fallbackMaterial;

    public static Material[] BuildRendererMaterials(
        string meshReference,
        Mesh mesh,
        StaticMeshMaterialCatalog materialCatalog)
    {
        if (mesh == null || mesh.subMeshCount <= 0)
        {
            return null;
        }

        var resolved = new Material[mesh.subMeshCount];
        materialCatalog.MaterialsByMeshReference.TryGetValue(meshReference, out var importedMaterials);
        var fallback = GetFallbackMaterial();

        for (var i = 0; i < resolved.Length; i++)
        {
            if (importedMaterials != null && i < importedMaterials.Length && importedMaterials[i] != null)
            {
                resolved[i] = importedMaterials[i];
            }
            else
            {
                resolved[i] = fallback;
            }
        }

        return resolved;
    }

    private static Material GetFallbackMaterial()
    {
        if (_fallbackMaterial != null)
        {
            return _fallbackMaterial;
        }

        var shader = L2MaterialUtility.FindBestLitShader();
        _fallbackMaterial = new Material(shader)
        {
            name = "StaticMeshFallbackMaterial",
            enableInstancing = true
        };
        return _fallbackMaterial;
    }
}
