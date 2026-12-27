using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using L2Viewer.SceneDomain.Models;
using L2Viewer.SceneDomain.Services;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class SkyImportedResources
{
    public SkyImportedResources((SkyLayerRole Role, Mesh Mesh, Material Material, float Radius)[] layers,
        Material sunMaterial, Material moonMaterial, Mesh diskMesh, float cloudPanRate)
    {
        Layers = layers; SunMaterial = sunMaterial; MoonMaterial = moonMaterial; DiskMesh = diskMesh;
        CloudPanRate = cloudPanRate;
    }
    public (SkyLayerRole Role, Mesh Mesh, Material Material, float Radius)[] Layers { get; }
    public Material SunMaterial { get; }
    public Material MoonMaterial { get; }
    public Mesh DiskMesh { get; }
    public float CloudPanRate { get; }
}

public static class SkyAdapterDomain
{
    private static readonly UnityClientResourceResolver Resources = new UnityClientResourceResolver();

    public static SkyImportedResources Import(string clientRoot, SceneSkyTimeEnvironmentData sourceTime, SkyTimeProfileData timeProfiles)
    {
        var sky = new SceneSkyEnvironmentBuilder().Load(clientRoot);
        var mapPath = sky.SourceMap?.PackagePath ?? throw new InvalidDataException("SkyLevel has no source map location.");
        if (sky.Layers == null || sky.Layers.Length == 0)
            throw new InvalidDataException("SkyLevel has no sky materials.");

        var sourceTracks = sourceTime.Profiles[0].Tracks
            .Where(track => track.Role != SceneSkyTimeLayerRole.SkyBox)
            .ToArray();
        if (sourceTracks.Length != 4)
            throw new InvalidDataException("Expected haze, cloud and two star layers in Env.int.");
        var sourceLayers = sourceTracks.Select(track => sky.Layers.First(layer =>
            string.Equals(layer.Geometry.MaterialObjectName, track.MaterialName,
                StringComparison.OrdinalIgnoreCase))).ToArray();

        var sunReference = sky.Suns.SelectMany(sun => sun.SkinReferences).Single();
        var moonReference = sky.Moons.Where(moon => !moon.EnvironmentType.HasValue)
            .SelectMany(moon => moon.SkinReferences).Single();

        var requests = sourceLayers.Select(layer => layer.MaterialReference)
            .Concat(new[] { sunReference, moonReference });
        var materials = new SceneSkyResourceResolver().ResolveMaterials(clientRoot, mapPath, requests);
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            throw new InvalidOperationException("Universal Render Pipeline/Unlit shader is missing.");
        var imported = new (SkyLayerRole Role, Mesh Mesh, Material Material, float Radius)[sourceTracks.Length];
        var firstProfile = sourceTime.Profiles[0];
        for (var i = 0; i < sourceTracks.Length; i++)
        {
            var layer = sourceLayers[i];
            var sourceTrack = sourceTracks[i];
            var role = ToUnityRole(sourceTrack.Role);
            if (!materials.TryGetValue(layer.MaterialReference, out var graph))
                throw new InvalidDataException($"Sky material was not resolved: {layer.MaterialReference}");
            var isStarLayer = role == SkyLayerRole.StarsLarge || role == SkyLayerRole.StarsSmall;
            if (isStarLayer && graph.OutputBlending != 3d)
                throw new InvalidDataException($"Unexpected star blending in {layer.MaterialReference}.");
            var texture = ImportTexture(graph);

            var mesh = BuildDome(role, 100f, out var radius);
            mesh = Resources.ResolveMesh(sky.SourceMap, $"Sky_{i:00}", () => mesh);

            var material = new Material(shader);
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", timeProfiles.GetProfile(firstProfile.EnvironmentType)
                .Evaluate(role, 12f));
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", isStarLayer ? 2f : 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetFloat("_SrcBlend", (float)(isStarLayer ? BlendMode.One : BlendMode.SrcAlpha));
            material.SetFloat("_DstBlend", (float)(isStarLayer ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.renderQueue = RenderQueueFor(role);
            material.SetShaderPassEnabled("DepthOnly", false);
            material.SetShaderPassEnabled("DepthNormalsOnly", false);
            material.SetShaderPassEnabled("GBuffer", false);
            material = Resources.ResolveMaterial(graph.MaterialLocation, $"Sky_{i:00}", () => material);
            imported[i] = (role, mesh, material, radius);
        }

        var sunMaterial = ImportCelestialMaterial(sunReference, materials, shader,
            "Sun", BlendMode.SrcAlpha, BlendMode.One, 3015);
        var moonMaterial = ImportCelestialMaterial(moonReference, materials, shader,
            "Moon", BlendMode.One, BlendMode.One, 3016);
        var diskMesh = Resources.ResolveMesh(sky.SourceMap, "Sky_CelestialDisk", BuildCelestialDisk);

        var cloudReference = sourceLayers[Array.FindIndex(sourceTracks,
            track => track.Role == SceneSkyTimeLayerRole.Cloud1)].MaterialReference;
        var cloudPanRate = materials[cloudReference].PanRate
            ?? throw new InvalidDataException($"Sky cloud material has no PanRate: {cloudReference}");
        return new SkyImportedResources(imported, sunMaterial, moonMaterial, diskMesh, (float)cloudPanRate);
    }

    private static Texture2D ImportTexture(SceneSkyMaterialResource resource)
    {
        return Resources.ResolveTexture(resource.TextureLocation, resource.Texture);
    }

    private static Material ImportCelestialMaterial(string reference,
        IReadOnlyDictionary<string, SceneSkyMaterialResource> materials, Shader shader,
        string name, BlendMode sourceBlend, BlendMode destinationBlend,
        int queue)
    {
        if (!materials.TryGetValue(reference, out var graph))
            throw new InvalidDataException($"Sky material was not resolved: {reference}");
        var texture = ImportTexture(graph);
        var material = new Material(shader);
        material.SetTexture("_BaseMap", texture);
        material.SetColor("_BaseColor", Color.white);
        material.SetOverrideTag("RenderType", "Transparent");
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 2f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetFloat("_SrcBlend", (float)sourceBlend);
        material.SetFloat("_DstBlend", (float)destinationBlend);
        material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.SetFloat("_Cull", (float)CullMode.Off);
        material.renderQueue = queue;
        material.SetShaderPassEnabled("DepthOnly", false);
        material.SetShaderPassEnabled("DepthNormalsOnly", false);
        material.SetShaderPassEnabled("GBuffer", false);
        return Resources.ResolveMaterial(graph.MaterialLocation, $"Sky_{name}", () => material);
    }

    private static Mesh BuildCelestialDisk()
    {
        var mesh = new Mesh();
        mesh.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
            new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f)
        };
        mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(0f, 1f), new Vector2(1f, 1f) };
        mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        mesh.RecalculateBounds();
        return mesh;
    }

    private static SkyLayerRole ToUnityRole(SceneSkyTimeLayerRole role) => role switch
    {
        SceneSkyTimeLayerRole.SkyBox => SkyLayerRole.SkyBox,
        SceneSkyTimeLayerRole.HazeRing => SkyLayerRole.HazeRing,
        SceneSkyTimeLayerRole.Cloud1 => SkyLayerRole.Cloud1,
        SceneSkyTimeLayerRole.Cloud2 => SkyLayerRole.StarsLarge,
        SceneSkyTimeLayerRole.Cloud3 => SkyLayerRole.StarsSmall,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, null)
    };

    private static int RenderQueueFor(SkyLayerRole role) => role switch
    {
        SkyLayerRole.StarsLarge => 3000,
        SkyLayerRole.StarsSmall => 3010,
        SkyLayerRole.Cloud1 => 3020,
        SkyLayerRole.HazeRing => 3030,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, null)
    };

    private static Mesh BuildDome(SkyLayerRole role, float baseRadius, out float radius)
    {
        const int segments = 48;
        const int rows = 16;
        var isHaze = role == SkyLayerRole.HazeRing;
        var minElevation = isHaze ? -10f : 0f;
        var maxElevation = isHaze ? 20f : 90f;
        radius = role switch
        {
            SkyLayerRole.HazeRing => baseRadius * 0.94f,
            SkyLayerRole.Cloud1 => baseRadius * 0.96f,
            SkyLayerRole.StarsLarge => baseRadius * 0.98f,
            SkyLayerRole.StarsSmall => baseRadius,
            _ => throw new ArgumentOutOfRangeException(nameof(role), role, null)
        };
        var vertices = new Vector3[(rows + 1) * (segments + 1)];
        var uvs = new Vector2[vertices.Length];
        var indices = new int[rows * segments * 6];
        for (var row = 0; row <= rows; row++)
        {
            var v = row / (float)rows;
            var elevation = Mathf.Lerp(minElevation, maxElevation, v) * Mathf.Deg2Rad;
            var horizontal = Mathf.Cos(elevation) * radius;
            var height = Mathf.Sin(elevation) * radius;
            for (var column = 0; column <= segments; column++)
            {
                var u = column / (float)segments;
                var azimuth = u * Mathf.PI * 2f;
                var index = row * (segments + 1) + column;
                vertices[index] = new Vector3(
                    Mathf.Cos(azimuth) * horizontal, height,
                    Mathf.Sin(azimuth) * horizontal);
                uvs[index] = new Vector2(u, v);
            }
        }
        var triangle = 0;
        for (var row = 0; row < rows; row++)
        for (var column = 0; column < segments; column++)
        {
            var lower = row * (segments + 1) + column;
            var upper = lower + segments + 1;
            indices[triangle++] = lower;
            indices[triangle++] = upper;
            indices[triangle++] = lower + 1;
            indices[triangle++] = lower + 1;
            indices[triangle++] = upper;
            indices[triangle++] = upper + 1;
        }
        var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = indices;
        mesh.RecalculateBounds();
        return mesh;
    }
}
