using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using L2Viewer.SceneDomain.Models;
using L2Viewer.SceneDomain.Services;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class SkyBuilderDomain
{
    private const string ScenePath = "Assets/Scenes/SharedSky.unity";

    public static void Build(string clientRoot, SceneSkyTimeEnvironmentData sourceTime, SkyTimeProfileData timeProfiles)
    {
        var resources = SkyAdapterDomain.Import(clientRoot, sourceTime, timeProfiles);
        var imported = resources.Layers;
        var diskMesh = resources.DiskMesh;
        var sunMaterial = resources.SunMaterial;
        var moonMaterial = resources.MoonMaterial;
        var cloudPanRate = resources.CloudPanRate;
        var scene = SceneManager.GetSceneByPath(ScenePath);
        var openedHere = !scene.isLoaded;
        if (openedHere)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var controller = scene.GetRootGameObjects()
                .Select(root => root.GetComponent<SharedSkyController>())
                .Single(component => component != null);
            var previous = controller.transform.Find("SkyLevelGeometry");
            if (previous != null)
                UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var geometry = new GameObject("SkyLevelGeometry").transform;
            SceneManager.MoveGameObjectToScene(geometry.gameObject, scene);
            geometry.SetParent(controller.transform, false);
            var layers = new SkyLayerBinding[imported.Length];
            var maxRadius = 0f;
            for (var i = 0; i < imported.Length; i++)
            {
                var item = imported[i];
                var child = new GameObject($"{item.Role}_{i:00}");
                SceneManager.MoveGameObjectToScene(child, scene);
                child.transform.SetParent(geometry, false);
                child.AddComponent<MeshFilter>().sharedMesh = item.Mesh;
                var renderer = child.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = item.Material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                layers[i] = new SkyLayerBinding { Role = item.Role, Renderer = renderer };
                maxRadius = Mathf.Max(maxRadius, item.Radius);
            }
            var sun = CreateCelestialBody("Sun", geometry, scene, diskMesh, sunMaterial, 24f);
            var moon = CreateCelestialBody("Moon", geometry, scene, diskMesh, moonMaterial, 30f);
            var initialSunDirection = new Vector3(0f, Mathf.Sin(55f * Mathf.Deg2Rad),
                -Mathf.Cos(55f * Mathf.Deg2Rad));
            sun.Transform.localPosition = initialSunDirection * 97f;
            sun.Transform.localRotation = Quaternion.LookRotation(-initialSunDirection);
            moon.Transform.localPosition = -initialSunDirection * 97.2f;
            moon.Transform.localRotation = Quaternion.LookRotation(initialSunDirection);
            moon.Renderer.enabled = false;
            var lightController = controller.GetComponent<SharedSkySunController>();
            if (lightController == null)
                throw new InvalidDataException("SharedSky scene has no light controller.");
            lightController.SunLight = GetOrCreateDirectionalLight("SunLight", controller.transform, scene);
            lightController.MoonLight = GetOrCreateDirectionalLight("MoonLight", controller.transform, scene);
            controller.GeometryRoot = geometry;
            controller.MaxLayerRadius = maxRadius;
            controller.Layers = layers;
            controller.Sun = sun;
            controller.Moon = moon;
            controller.CloudPanRate = cloudPanRate;
            controller.TimeProfiles = timeProfiles;
            geometry.localScale = Vector3.one * (100f / maxRadius);
            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(lightController);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }
        finally
        {
            if (openedHere)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static SkyCelestialBody CreateCelestialBody(string name,
        Transform parent, Scene scene, Mesh mesh, Material material, float diameter)
    {
        var body = new GameObject(name);
        SceneManager.MoveGameObjectToScene(body, scene);
        body.transform.SetParent(parent, false);
        body.transform.localScale = Vector3.one * diameter;
        body.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = body.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return new SkyCelestialBody { Transform = body.transform, Renderer = renderer };
    }

    private static Light GetOrCreateDirectionalLight(string name, Transform parent, Scene scene)
    {
        var child = parent.Find(name);
        if (child == null)
        {
            var lightObject = new GameObject(name);
            SceneManager.MoveGameObjectToScene(lightObject, scene);
            child = lightObject.transform;
            child.SetParent(parent, false);
        }
        var light = child.GetComponent<Light>();
        if (light == null)
            light = child.gameObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.shadows = name == "SunLight" ? LightShadows.Soft : LightShadows.None;
        light.enabled = false;
        return light;
    }


}
