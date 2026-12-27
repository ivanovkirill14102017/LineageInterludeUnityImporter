using System;
using System.Linq;
using L2Viewer.SceneDomain.Models;
using UnityEngine;

internal static class ParticleAssetBuilder
{
    public static void BuildParticles(SceneParticleEmitterData[] emitters, string clientPath,
        string outputDir, GameObject parent, Action<string> log)
    {
        var resources = new ParticleResourceContext(clientPath, receiveShadows: true, suppressSpecular: false, log);
        foreach (var emitter in emitters.OrderBy(value => value.ExportIndex))
        {
            var root = new GameObject(emitter.StableName);
            root.transform.SetParent(parent.transform, false);
            root.transform.localPosition = (emitter.WorldLocation ?? System.Numerics.Vector3.Zero)
                .TransformFromUnrealToUnityWithScale();
            if (emitter.WorldRotationEulerDegrees.HasValue)
                root.transform.localRotation = emitter.WorldRotationEulerDegrees.Value.ToEulerAngles();
            var scale = emitter.DrawScale3D;
            root.transform.localScale = new Vector3(
                Math.Max(0.0001f, Math.Abs(scale.X * emitter.DrawScale)),
                Math.Max(0.0001f, Math.Abs(scale.Z * emitter.DrawScale)),
                Math.Max(0.0001f, Math.Abs(scale.Y * emitter.DrawScale)));
            var layers = emitter.Layers.Cast<SceneParticleLayerData>()
                .Concat(emitter.MeshLayers).Concat(emitter.BeamLayers).Concat(emitter.VertMeshLayers);
            foreach (var layer in layers.OrderBy(value => value.ExportIndex))
                ParticleLayerBuilder.Build(layer, root.transform, layer.StableName, resources);
        }
    }
}
