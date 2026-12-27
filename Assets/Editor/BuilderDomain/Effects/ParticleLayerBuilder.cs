using System;
using L2Viewer.SceneDomain.Models;
using UnityEditor;
using UnityEngine;

internal static class ParticleLayerBuilder
{
    public static ParticleSystem Build(SceneParticleLayerData source, Transform parent, string name,
        ParticleResourceContext resources, bool oneShot = false)
    {
        var settings = ParticleLayerAdapter.Adapt(source);
        var gameObject = new GameObject(name);
        gameObject.transform.SetParent(parent, false);
        var particle = gameObject.AddComponent<ParticleSystem>();
        var renderer = gameObject.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = settings.IsMeshEmitter ? ParticleSystemRenderMode.Mesh
            : settings.Beam != null ? ParticleSystemRenderMode.VerticalBillboard
            : settings.UseDirectionAs == 4 ? ParticleSystemRenderMode.HorizontalBillboard
            : ParticleSystemRenderMode.Billboard;
        var material = resources.ResolveMaterial(settings);
        ParticleSystemAdapter.ConfigureLayerParticleSystem(particle, settings, material,
            settings.UseDirectionAs == 4 ? ParticleSystemRenderSpace.World : ParticleSystemRenderSpace.Local,
            oneShot, resources.ReceiveShadows, resources.SuppressSpecular);
        renderer.receiveShadows = resources.ReceiveShadows;
        if (settings.IsMeshEmitter)
        {
            // All material parts belong to the same emitted particles.
            particle.useAutoRandomSeed = false;
            particle.randomSeed = unchecked((uint)source.ExportIndex + 1u);
            BuildMeshParts(particle, settings, resources, material);
        }
        return particle;
    }

    private static void BuildMeshParts(ParticleSystem particle, ParticleLayerSettings layer,
        ParticleResourceContext resources, Material fallback)
    {
        if (!ParticleMeshResourceAdapter.TryResolveMeshEmitterAsset(layer.StaticMeshReference,
            out var mesh, out var materials, out _))
            throw new InvalidOperationException($"Particle mesh '{layer.StaticMeshReference}' has not been imported.");
        for (var index = 0; index < mesh.subMeshCount; index++)
        {
            var part = particle;
            if (index > 0)
            {
                var child = new GameObject($"{particle.name}_Submesh{index:D2}");
                child.transform.SetParent(particle.transform.parent, false);
                part = child.AddComponent<ParticleSystem>();
                EditorUtility.CopySerialized(particle, part);
                EditorUtility.CopySerialized(particle.GetComponent<ParticleSystemRenderer>(), part.GetComponent<ParticleSystemRenderer>());
            }
            var renderer = part.GetComponent<ParticleSystemRenderer>();
            renderer.mesh = ParticleMeshResourceAdapter.EnsureParticleEmitterMesh(mesh, layer.StaticMeshReference, index, resources.Log);
            var sourceMaterial = ParticleMeshResourceAdapter.ResolveMeshEmitterMaterial(materials, index, fallback);
            renderer.sharedMaterial = ParticleMeshResourceAdapter.CreateOrUpdateMeshEmitterMaterial(sourceMaterial,
                layer.StaticMeshReference, index, layer.DrawStyle ?? SceneParticleDrawStyle.Translucent,
                layer.RenderTwoSided, layer.UseMeshBlendMode, resources.ReceiveShadows, resources.SuppressSpecular);
        }
    }
}
