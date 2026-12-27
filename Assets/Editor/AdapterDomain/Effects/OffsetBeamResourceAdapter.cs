using System;
using System.Linq;
using L2Viewer.SceneDomain.Models;
using UnityEditor;
using UnityEngine;

internal static class OffsetBeamResourceAdapter
{
    public static Vector3 ResolveVerticalOffset(SceneBeamData beam)
    {
        if (beam.EndPointMode != SceneBeamEndPointMode.Offset)
            throw new NotSupportedException($"Beam endpoint mode {beam.EndPointMode} needs its own Unity renderer.");
        if (beam.EndPoints.Count == 0)
            throw new InvalidOperationException("Offset beam has no endpoints.");
        var points = beam.EndPoints.Where(point => point.Weight > 0f).ToArray();
        if (points.Length == 0)
            points = new[] { beam.EndPoints[0] };
        Vector3? result = null;
        foreach (var point in points)
        {
            var range = point.Offset;
            if (range.X.Min != range.X.Max || range.Y.Min != range.Y.Max || range.Z.Min != range.Z.Max)
                throw new NotSupportedException("Vertical Billboard requires a fixed beam endpoint offset.");
            var offset = new System.Numerics.Vector3(range.X.Min, range.Y.Min, range.Z.Min)
                .TransformFromUnrealToUnityWithScale();
            if (offset.x != 0f || offset.z != 0f || offset.y == 0f ||
                float.IsNaN(offset.y) || float.IsInfinity(offset.y))
                throw new NotSupportedException("Offset beam rendering currently supports finite, nonzero vertical offsets only.");
            if (result.HasValue && !result.Value.Equals(offset))
                throw new NotSupportedException("Different beam endpoint offsets require separate particle systems.");
            result = offset;
        }
        return result.Value;
    }

    public static Material ResolveMaterial(Material source, SceneBeamData beam, bool downward, bool receiveShadows, bool suppressSpecular)
    {
        var sourcePath = AssetDatabase.GetAssetPath(source);
        if (string.IsNullOrEmpty(sourcePath))
            throw new InvalidOperationException("Beam material must have an imported source asset.");
        var u = beam.TextureUScale ?? 1f;
        var v = beam.TextureVScale ?? 1f;
        if (float.IsNaN(u) || float.IsInfinity(u) || float.IsNaN(v) || float.IsInfinity(v))
            throw new InvalidOperationException("Beam texture scales must be finite.");
        var suffix = FormattableString.Invariant($"_OffsetBeam_{(downward ? "Down" : "Up")}_U{u:R}_V{v:R}_Shadows{receiveShadows}_SuppressSpecular{suppressSpecular}");
        var path = sourcePath.Substring(0, sourcePath.Length - ".mat".Length) + suffix + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
            return existing;
        var shader = Shader.Find("Importer/OffsetBeamParticles")
            ?? throw new InvalidOperationException("Offset beam particle shader was not found.");
        var material = new Material(shader) { name = source.name + suffix };
        var textureProperty = source.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
        material.SetTexture("_BaseMap", source.GetTexture(textureProperty));
        material.SetTextureScale("_BaseMap", Vector2.Scale(source.GetTextureScale(textureProperty), new Vector2(u, v)));
        material.SetTextureOffset("_BaseMap", source.GetTextureOffset(textureProperty));
        material.SetColor("_BaseColor", source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : Color.white);
        material.SetFloat("_BeamDownward", downward ? 1f : 0f);
        if (suppressSpecular)
            ParticleMaterialAdapter.SuppressSpecular(material);
        ParticleMaterialAdapter.ApplyShadowPolicy(material, receiveShadows);
        ParticleMaterialAdapter.ApplyMeshFaces(material, true);
        return UnityAssetDatabaseUtility.CreateAssetIfMissing(material, path);
    }
}
