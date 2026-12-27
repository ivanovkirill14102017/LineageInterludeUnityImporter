using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using L2Viewer.SceneDomain.Models;
using L2Viewer.SceneDomain.Services;
using L2Viewer.SceneDomain.Services.CharacterServices;
using L2Viewer.SceneDomain.Services.MaterialServices;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

internal static class CreaturePrefabImportCoordinator
{
    internal sealed class PreparedBuildData
    {
        public PreparedBuildData(
            string referenceText,
            string prefabRoot,
            string assetRoot,
            string characterName,
            string characterAssetPath,
            SceneSkeletalAsset sharedAsset,
            L2SkeletalCharacterAsset characterAsset,
            Material[] materials,
            BuildContext context)
        {
            ReferenceText = referenceText;
            PrefabRoot = prefabRoot;
            AssetRoot = assetRoot;
            CharacterName = characterName;
            CharacterAssetPath = characterAssetPath;
            SharedAsset = sharedAsset;
            CharacterAsset = characterAsset;
            Materials = materials ?? Array.Empty<Material>();
            Context = context;
        }

        public string ReferenceText { get; }
        public string PrefabRoot { get; }
        public string AssetRoot { get; }
        public string CharacterName { get; }
        public string CharacterAssetPath { get; }
        public SceneSkeletalAsset SharedAsset { get; }
        public L2SkeletalCharacterAsset CharacterAsset { get; }
        public Material[] Materials { get; }
        public BuildContext Context { get; }
    }

    internal sealed class BuildContext
    {
        public BuildContext(string clientRoot)
        {
            ClientRoot = clientRoot ?? string.Empty;
            TextureManager = new BspTextureManager(ClientRoot);
            MaterialResolver = new SceneMaterialResolver(ClientRoot, TextureManager);
        }

        public string ClientRoot { get; }
        public BspTextureManager TextureManager { get; }
        public SceneMaterialResolver MaterialResolver { get; }
        public Dictionary<string, Texture2D> ImportedTextureCache { get; } = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, CreatureTextureImportPlan> TexturePlanCache { get; } =
            new Dictionary<string, CreatureTextureImportPlan>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, object> ExactBindingCache { get; } = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
    }

    internal readonly struct BuildResult
    {
        public BuildResult(string prefabPath, GameObject prefab, L2SkeletalCharacterAsset characterAsset, Mesh sourceMesh, RuntimeAnimatorController controller)
        {
            PrefabPath = prefabPath;
            Prefab = prefab;
            CharacterAsset = characterAsset;
            SourceMesh = sourceMesh;
            Controller = controller;
        }

        public string PrefabPath { get; }
        public GameObject Prefab { get; }
        public L2SkeletalCharacterAsset CharacterAsset { get; }
        public Mesh SourceMesh { get; }
        public RuntimeAnimatorController Controller { get; }
    }

    public static BuildContext CreateBuildContext(string clientRoot)
    {
        return new BuildContext(clientRoot);
    }

    public static BuildResult BuildFromResolvedAsset(
        string clientRoot,
        SceneSkeletalAsset sharedAsset,
        string prefabRoot,
        string assetRoot,
        string referenceText,
        string prefabNameSuffix,
        string displayLabel,
        Action<string> log,
        BuildContext context = null,
        bool finalizeAssets = true,
        IReadOnlyList<SceneCreatureAttachedEffectData> attachedEffects = null)
    {
        if (sharedAsset == null)
        {
            throw new ArgumentNullException(nameof(sharedAsset));
        }

        var activeContext = context ?? new BuildContext(clientRoot);
        var prepared = PrepareFromResolvedAsset(
            clientRoot,
            sharedAsset,
            prefabRoot,
            assetRoot,
            referenceText,
            log,
            activeContext,
            includeMaterials: true);

        return CompletePreparedBuild(
            prepared,
            prefabNameSuffix,
            displayLabel,
            log,
            finalizeAssets,
            attachedEffects: attachedEffects);
    }

    public static PreparedBuildData PrepareFromResolvedAsset(
        string clientRoot,
        SceneSkeletalAsset sharedAsset,
        string prefabRoot,
        string assetRoot,
        string referenceText,
        Action<string> log,
        BuildContext context = null,
        bool includeMaterials = true,
        string assetObjectRootSuffix = null)
    {
        if (sharedAsset == null)
        {
            throw new ArgumentNullException(nameof(sharedAsset));
        }

        var characterName = string.IsNullOrWhiteSpace(sharedAsset.MeshObjectName)
            ? "L2SkeletalCharacter"
            : sharedAsset.MeshObjectName;
        var activeContext = context ?? new BuildContext(clientRoot);
        var assetObjectRoot = ResolveSkeletalAssetObjectRoot(assetRoot, sharedAsset, characterName);
        if (!string.IsNullOrWhiteSpace(assetObjectRootSuffix))
        {
            assetObjectRoot = $"{assetObjectRoot}/{ClientAssetPaths.SanitizePathSegment(assetObjectRootSuffix)}";
        }

        ClientAssetPaths.EnsureFolderExists(assetObjectRoot);
        ClientAssetPaths.EnsureFolderExists(prefabRoot);

        var characterAsset = L2SkeletalCharacterAssetFactory.Build(characterName, sharedAsset);
        var characterAssetPath = ClientAssetPaths.BuildAssetPathInFolder(
            assetObjectRoot,
            "NPC",
            sharedAsset.MeshObjectName ?? characterName,
            "asset",
            "skeleton");
        characterAsset = UnityAssetDatabaseUtility.CreateAssetIfMissing(characterAsset, characterAssetPath);
        log?.Invoke($"[CreatureAnimator] Character asset ready: {characterAssetPath}");

        var materials = includeMaterials
             ? CreatureSkeletalMaterialImporter.CreateMaterials(
                 characterAsset,
                 referenceText,
                 log,
                 activeContext)
            : Array.Empty<Material>();
        return new PreparedBuildData(
            referenceText,
            prefabRoot,
            assetObjectRoot,
            characterName,
            characterAssetPath,
            sharedAsset,
            characterAsset,
            materials,
            activeContext);
    }

    public static PreparedBuildData MaterializePreparedBuildMaterials(
        PreparedBuildData prepared,
        Action<string> log)
    {
        if (prepared == null)
        {
            throw new ArgumentNullException(nameof(prepared));
        }

        var materials = CreatureSkeletalMaterialImporter.CreateMaterials(
            prepared.CharacterAsset,
            prepared.ReferenceText,
            log,
            prepared.Context);
        return new PreparedBuildData(
            prepared.ReferenceText,
            prepared.PrefabRoot,
            prepared.AssetRoot,
            prepared.CharacterName,
            prepared.CharacterAssetPath,
            prepared.SharedAsset,
            prepared.CharacterAsset,
            materials,
            prepared.Context);
    }

    public static BuildResult CompletePreparedBuild(
        PreparedBuildData prepared,
        string prefabNameSuffix,
        string displayLabel,
        Action<string> log,
        bool finalizeAssets = true,
        string archetypeNameSuffix = null,
        IReadOnlyList<L2CharacterSlotCatalogData> extraSlots = null,
        IReadOnlyList<SceneCreatureAttachedEffectData> attachedEffects = null)
    {
        if (prepared == null)
        {
            throw new ArgumentNullException(nameof(prepared));
        }

        var characterAsset = prepared.CharacterAsset;
        var materials = prepared.Materials ?? Array.Empty<Material>();
        var meshPath = ClientAssetPaths.BuildClientPackageAssetPath(
            ClientAssetPaths.SharedSkeletalMeshesRoot,
            prepared.ReferenceText,
            "SM",
            "asset",
            "SkeletalMeshes");
        var skinnedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (skinnedMesh == null)
        {
            skinnedMesh = CreatureSkinnedMeshBuilder.Build(characterAsset, materials, log, out _);
            skinnedMesh = UnityAssetDatabaseUtility.CreateAssetIfMissing(skinnedMesh, meshPath);
        }

        log?.Invoke($"[CreatureAnimator] Skinned mesh ready: {meshPath}");

        var sequenceNames = CreatureAnimationImportUtility.GetAllSequenceNames(characterAsset);
        var clips = CreatureAnimationClipBuilder.Build(characterAsset, sequenceNames, log, out _);
        var controller = CreatureAnimatorControllerBuilder.Build(characterAsset, prepared.ReferenceText, prepared.PrefabRoot, clips, log, out _);
        var archetype = ScriptableObject.CreateInstance<L2CreatureCharacterArchetypeAsset>();
        archetype.ArchetypeName = prepared.CharacterName;
        archetype.DisplayName = string.IsNullOrWhiteSpace(displayLabel) ? prepared.CharacterName : displayLabel;
        archetype.SkeletonReference = characterAsset.MeshObjectName;
        archetype.SkeletonUri = characterAsset.SourcePackagePath;
        archetype.BaseAsset = characterAsset;
        archetype.AnimatorController = controller;
        var slots = new List<L2CharacterSlotCatalogData>
        {
            new L2CharacterSlotCatalogData
            {
                SlotName = "Body",
                DefaultVariantIndex = 0,
                Variants = new[]
                {
                    new L2CharacterVariantData
                    {
                        VariantKey = "body_base",
                        DisplayName = "<Base>",
                        Parts = new[]
                        {
                            new L2CharacterVariantPartData
                            {
                                Name = "Body_00",
                                Mesh = skinnedMesh,
                                Materials = materials,
                                BoneNames = characterAsset.Bones.Select(x => x.Name).ToArray(),
                                BoneParentIndices = characterAsset.Bones.Select(x => x.ParentIndex).ToArray()
                            }
                        }
                    }
                }
            }
        };
        if (extraSlots != null)
        {
            slots.AddRange(extraSlots.Where(x => x != null));
        }

        archetype.Slots = slots.ToArray();
        var archetypeAssetPath = ClientAssetPaths.BuildAssetPathInFolder(
            $"{prepared.PrefabRoot}/Archetypes",
            "NCA",
            characterAsset.MeshObjectName ?? prepared.CharacterName,
            "asset",
            string.IsNullOrWhiteSpace(archetypeNameSuffix)
                ? "archetype"
                : $"archetype_{archetypeNameSuffix}");
        archetype = UnityAssetDatabaseUtility.CreateOrReplaceAsset(archetype, archetypeAssetPath);
        var prefabPath = ClientAssetPaths.BuildClientPackageAssetPath(
            prepared.PrefabRoot,
            prepared.ReferenceText,
            "PF",
            "prefab",
            "CreaturePrefabs",
            prefabNameSuffix);
        CreatureSkeletalPrefabFactory.Create(
            archetype,
            prefabPath,
            string.IsNullOrWhiteSpace(displayLabel) ? prepared.CharacterName : displayLabel,
            attachedEffects == null || attachedEffects.Count == 0
                ? null
                : new CreatureSkeletalPrefabFactory.EffectDecoration(
                    attachedEffects,
                    prepared.Context.ClientRoot,
                    prepared.AssetRoot,
                    prepared.CharacterName,
                    log));

        if (finalizeAssets)
        {
            AssetDatabase.SaveAssets();
        }

        var prefab = finalizeAssets ? AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) : null;
        return new BuildResult(prefabPath, prefab, characterAsset, skinnedMesh, controller);
    }

    private static string ResolveSkeletalAssetObjectRoot(string assetRoot, SceneSkeletalAsset sharedAsset, string fallbackObjectName)
    {
        var packageName = Path.GetFileNameWithoutExtension(sharedAsset?.PackagePath);
        var objectName = sharedAsset?.MeshObjectName ?? fallbackObjectName;
        return ClientAssetPaths.BuildClientPackageObjectRoot(
            assetRoot,
            packageName,
            objectName,
            "SkeletalCharacters");
    }

}
