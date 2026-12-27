using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

public sealed class L2MapSceneLoader : MonoBehaviour
{
    [Serializable]
    public sealed class MapScene
    {
        public string ScenePath;
        public int GridX;
        public int GridZ;
        public Vector3 Center;
        public Vector3 Size;
    }

    public int NeighborRadius = 1;
    public Transform Viewer;
    public MapScene[] Maps = Array.Empty<MapScene>();

    private readonly HashSet<string> _requestedLoads = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private double _nextUpdateTime;

    private void Update()
    {
        if (!Application.isPlaying || Maps == null || Maps.Length == 0)
        {
            return;
        }

        if (!ShouldUpdateNow())
        {
            return;
        }

        var position = ResolveViewerPosition();
        UpdateMapScenes(position);
    }

    private bool ShouldUpdateNow()
    {
        var now = Time.realtimeSinceStartupAsDouble;
        if (now < _nextUpdateTime)
        {
            return false;
        }

        _nextUpdateTime = now + 0.35d;
        return true;
    }

    private Vector3 ResolveViewerPosition()
    {
        if (Viewer != null)
        {
            return Viewer.position;
        }

        var mainCamera = Camera.main;
        if (mainCamera != null)
        {
            return mainCamera.transform.position;
        }

        return transform.position;
    }

    private void UpdateMapScenes(Vector3 viewerPosition)
    {
        var desiredScenes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var mapIsActive = IsMapInStreamingRange(viewerPosition);
        if (mapIsActive)
        {
            foreach (var scene in EnumerateScenes(Maps))
            {
                desiredScenes.Add(scene.ScenePath);
            }

        }

        foreach (var scene in EnumerateScenes(Maps))
        {
            ApplySceneLoadState(scene.ScenePath, desiredScenes);
        }

    }

    private bool IsMapInStreamingRange(Vector3 viewerPosition)
    {
        var parent = transform.parent;
        var loaders = parent != null
            ? parent.GetComponentsInChildren<L2MapSceneLoader>(true)
            : new[] { this };
        var slots = new List<MapSceneSelection.MapSlot>();
        var ownIndex = -1;
        foreach (var loader in loaders)
        {
            if (loader == null || !loader.TryGetMapScene(out var map))
                continue;
            if (loader == this)
                ownIndex = slots.Count;
            slots.Add(new MapSceneSelection.MapSlot(
                map.ScenePath, map.GridX, map.GridZ, map.Center, map.Size));
        }
        return MapSceneSelection.ShouldStream(slots, ownIndex, viewerPosition, NeighborRadius);
    }

    private bool TryGetMapScene(out MapScene map)
    {
        map = EnumerateScenes(Maps).FirstOrDefault();
        return map != null;
    }

    private static IEnumerable<MapScene> EnumerateScenes(MapScene[] scenes)
    {
        foreach (var scene in scenes ?? Array.Empty<MapScene>())
        {
            if (scene != null &&
                !string.IsNullOrWhiteSpace(scene.ScenePath) &&
                SceneExists(scene.ScenePath))
            {
                yield return scene;
            }
        }
    }

    private static bool SceneExists(string scenePath)
    {
        if (IsSceneLoaded(scenePath))
        {
            return true;
        }

#if UNITY_EDITOR
        return AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) != null;
#else
        return Application.CanStreamedLevelBeLoaded(Path.GetFileNameWithoutExtension(scenePath));
#endif
    }

    private void ApplySceneLoadState(string scenePath, HashSet<string> desiredScenes)
    {
        if (desiredScenes.Contains(scenePath))
        {
            EnsureLoaded(scenePath);
        }
        else
        {
            EnsureUnloaded(scenePath);
        }
    }

    private void EnsureLoaded(string scenePath)
    {
        if (!SceneExists(scenePath) || IsSceneLoaded(scenePath) || !_requestedLoads.Add(scenePath))
        {
            return;
        }

#if UNITY_EDITOR
        var parameters = new LoadSceneParameters(LoadSceneMode.Additive);
        var editorLoad = EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath, parameters);
        if (editorLoad != null)
        {
            editorLoad.completed += _ => _requestedLoads.Remove(scenePath);
        }
        else
        {
            _requestedLoads.Remove(scenePath);
        }
        return;
#else
        var sceneName = Path.GetFileNameWithoutExtension(scenePath);
        SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive).completed += _ => _requestedLoads.Remove(scenePath);
#endif
    }

    private void EnsureUnloaded(string scenePath)
    {
        var scene = SceneManager.GetSceneByPath(scenePath);
        if (!scene.IsValid() || !scene.isLoaded)
        {
            return;
        }

        SceneManager.UnloadSceneAsync(scene);
    }

    private static bool IsSceneLoaded(string scenePath)
    {
        var scene = SceneManager.GetSceneByPath(scenePath);
        return scene.IsValid() && scene.isLoaded;
    }
}
