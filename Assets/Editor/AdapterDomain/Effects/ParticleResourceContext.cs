using System;
using System.Collections.Generic;
using L2Viewer.SceneDomain.Models;
using L2Viewer.SceneDomain.Services.MaterialServices;
using UnityEditor;
using UnityEngine;

internal sealed class ParticleResourceContext
{
    private readonly BspTextureManager _textures;
    private readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
    public bool ReceiveShadows { get; }
    public bool SuppressSpecular { get; }
    public Action<string> Log { get; }

    public ParticleResourceContext(string clientRoot, bool receiveShadows, bool suppressSpecular, Action<string> log)
    {
        _textures = new BspTextureManager(clientRoot);
        ReceiveShadows = receiveShadows;
        SuppressSpecular = suppressSpecular;
        Log = log;
    }

    public Material ResolveMaterial(ParticleLayerSettings layer)
    {
        var style = layer.DrawStyle ?? SceneParticleDrawStyle.Translucent;
        var reference = layer.TextureReference;
        var key = $"{reference ?? "DefaultParticle"}_Shadows{ReceiveShadows}_SuppressSpecular{SuppressSpecular}";
        var path = ParticleMaterialAdapter.BuildMaterialPath(key, style);
        if (_materials.TryGetValue(path, out var cached))
            return cached;
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Particles/Standard Unlit")
                ?? L2MaterialUtility.FindBestUnlitShader()
                ?? throw new InvalidOperationException("Compatible particle shader was not found.");
            material = new Material(shader) { enableInstancing = true };
            ParticleMaterialAdapter.ConfigureDrawStyle(material, style);
            if (SuppressSpecular)
                ParticleMaterialAdapter.SuppressSpecular(material);
            ParticleMaterialAdapter.ApplyShadowPolicy(material, ReceiveShadows);
            L2MaterialUtility.SetBaseColor(material, Color.white);
            if (!string.IsNullOrWhiteSpace(reference))
            {
                var separator = reference.IndexOf('.');
                if (separator <= 0 || separator == reference.Length - 1)
                    throw new InvalidOperationException($"Invalid particle texture reference '{reference}'.");
                var request = new SceneTextureRequest(reference.Substring(0, separator), reference.Substring(separator + 1));
                var textures = _textures.ResolveMany(new[] { request });
                if (!textures.TryGetValue(reference, out var resolved) || resolved?.Texture == null)
                    throw new InvalidOperationException($"Particle texture '{reference}' could not be resolved.");
                var texture = ImportedTextureAssetUtility.LoadOrCreateTextureAsset(reference, resolved.Texture,
                    ClientAssetPaths.SharedTexturesRoot, "ParticleTextures", null, true);
                L2MaterialUtility.AssignMainTexture(material, texture);
            }
            material = UnityAssetDatabaseUtility.CreateAssetIfMissing(material, path);
        }
        _materials.Add(path, material);
        return material;
    }
}
