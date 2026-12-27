using System.Collections.Generic;
using L2Viewer.SceneDomain.Models;

internal static class StaticMeshMaterialIndex
{
    public static List<int> CollectMaterialIds(SceneTriangleMeshData meshData)
    {
        var materialIds = new List<int>();
        var seen = new HashSet<int>();

        foreach (var triangle in meshData.Triangles)
        {
            if (seen.Add(triangle.MaterialId))
            {
                materialIds.Add(triangle.MaterialId);
            }
        }

        return materialIds;
    }}
