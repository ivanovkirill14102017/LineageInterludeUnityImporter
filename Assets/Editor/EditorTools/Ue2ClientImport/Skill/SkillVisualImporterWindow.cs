using System;
using System.Linq;
using L2Viewer.SceneDomain.Models;
using L2Viewer.SceneDomain.Services;
using UnityEditor;
using UnityEngine;

public sealed class SkillVisualImporterWindow : EditorWindow
{
    private SkillVisualImporterPanel _panel;
    private ImportDashboardStatus _status;

    [MenuItem("L2/Import Skill Visual")]
    private static void OpenWindow()
    {
        var window = GetWindow<SkillVisualImporterWindow>("Skill Visual Import");
        window.minSize = new Vector2(700f, 520f);
        window.Show();
    }

    private void OnEnable()
    {
        _status = new ImportDashboardStatus(Repaint);
        _panel = new SkillVisualImporterPanel(_status);
    }

    private void OnGUI()
    {
        _status ??= new ImportDashboardStatus(Repaint);
        _panel ??= new SkillVisualImporterPanel(_status);
        ImportDashboardFields.DrawPaths();
        _panel.OnGUI();
        _status.Draw();
    }
}

internal sealed class SkillVisualImporterPanel
{
    private readonly ImportDashboardStatus _status;
    private int _skillId = 1;
    private ScenePlayableSkillCatalogData _skillCatalog;
    private SceneMobSkillCatalogData _mobSkillCatalog;
    private int _skillSource;
    private int _selectedMobSkillIndex;
    private int _selectedMobTriggerIndex;
    private string[] _mobSkillOptions = Array.Empty<string>();
    private string[] _classOptions = Array.Empty<string>();
    private int _selectedClassIndex;
    private bool _showSelectedClassSkills;
    private ScenePlayableSkillData[] _visibleSkills = Array.Empty<ScenePlayableSkillData>();
    private string[] _skillOptions = Array.Empty<string>();
    private int _selectedSkillIndex;
    private int _visibleSkillsClassId = int.MinValue;
    private bool _catalogLoadAttempted;

    public SkillVisualImporterPanel(ImportDashboardStatus status)
    {
        _status = status;
    }

    public void OnGUI()
    {
        EnsureCatalogLoadedOnce();

        EditorGUILayout.LabelField("Import skill/ability visual data", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            DrawSkillCatalogSelector();
        }

        EditorGUILayout.Space();

        using (new EditorGUI.DisabledScope(EditorApplication.isCompiling || _skillId <= 0))
        {
            if (GUILayout.Button("Import Skill Visual", GUILayout.Height(34f)))
            {
                ImportCurrentSkill();
            }
        }

        using (new EditorGUI.DisabledScope(EditorApplication.isCompiling))
        {
            if (GUILayout.Button("Import Abnormal Effects", GUILayout.Height(34f)))
            {
                try
                {
                    var catalog = AbnormalEffectCatalogImporter.Import(ConstInfo.L2GameClientPath, Debug.Log);
                    _status.Set($"Abnormal effects imported: {catalog.Effects.Length} states.");
                }
                catch (Exception exception)
                {
                    _status.Set($"Abnormal effect import failed: {exception.Message}");
                    throw;
                }
            }
        }

    }

    private void EnsureCatalogLoadedOnce()
    {
        if (_catalogLoadAttempted)
        {
            return;
        }

        _catalogLoadAttempted = true;
        LoadSkillCatalog();
    }

    private void DrawSkillCatalogSelector()
    {
        var nextSource = EditorGUILayout.Popup("Skill Source", _skillSource, new[] { "Playable Class", "Mob" });
        if (nextSource != _skillSource)
        {
            _skillSource = nextSource;
            if (_skillSource == 1 && _mobSkillCatalog?.Skills.Count > 0)
            {
                _selectedMobSkillIndex = Math.Max(0, _mobSkillCatalog.Skills.ToList().FindIndex(x => x.SkillId == _skillId));
                _skillId = _mobSkillCatalog.Skills[_selectedMobSkillIndex].SkillId;
                _selectedMobTriggerIndex = 0;
            }
        }
        if (_skillSource == 1)
        {
            DrawMobSkillSelector();
            return;
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField("Skill Catalog", _skillCatalog == null ? "Not loaded" : $"{_skillCatalog.Classes.Count} classes", GUILayout.MinWidth(180f));
            if (GUILayout.Button("Reload", GUILayout.Width(90f)))
            {
                LoadSkillCatalog();
            }
        }

        if (_skillCatalog == null || _skillCatalog.Classes.Count == 0)
        {
            _skillId = EditorGUILayout.IntField("Skill Id", _skillId);
            return;
        }

        var nextClassIndex = EditorGUILayout.Popup("Playable Class", _selectedClassIndex, _classOptions);
        if (nextClassIndex != _selectedClassIndex)
        {
            _selectedClassIndex = nextClassIndex;
            _showSelectedClassSkills = false;
            _selectedSkillIndex = 0;
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Show Class Skills", GUILayout.Height(24f)))
            {
                _showSelectedClassSkills = true;
                RefreshVisibleSkills(force: true);
            }

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.IntField("Selected Skill Id", _skillId);
            }
        }

        if (!_showSelectedClassSkills)
        {
            return;
        }

        var selectedClass = GetSelectedClass();
        if (selectedClass == null)
        {
            return;
        }

        RefreshVisibleSkills(force: false);

        if (_visibleSkills.Length == 0)
        {
            EditorGUILayout.HelpBox("No skills found for the selected class/search.", MessageType.Info);
            return;
        }

        _selectedSkillIndex = Mathf.Clamp(_selectedSkillIndex, 0, _visibleSkills.Length - 1);
        var nextSkillIndex = EditorGUILayout.Popup("Skill", _selectedSkillIndex, _skillOptions);
        if (nextSkillIndex != _selectedSkillIndex)
        {
            _selectedSkillIndex = nextSkillIndex;
        }

        var selectedSkill = _visibleSkills[_selectedSkillIndex];
        _skillId = selectedSkill.SkillId;
        EditorGUILayout.LabelField("Selected", $"{selectedSkill.SkillName} ({selectedSkill.SkillId})");
    }

    private void DrawMobSkillSelector()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField("Mob Skills", _mobSkillCatalog == null ? "Not loaded" : $"{_mobSkillCatalog.Skills.Count} skills");
            if (GUILayout.Button("Reload", GUILayout.Width(90f)))
            {
                LoadMobSkillCatalog();
            }
        }

        _skillId = EditorGUILayout.IntField("Skill Id", _skillId);
        var skills = _mobSkillCatalog?.Skills;
        if (skills == null || skills.Count == 0)
        {
            return;
        }

        _selectedMobSkillIndex = Mathf.Clamp(_selectedMobSkillIndex, 0, skills.Count - 1);
        var nextSkillIndex = EditorGUILayout.Popup("Mob Skill", _selectedMobSkillIndex, _mobSkillOptions);
        if (nextSkillIndex != _selectedMobSkillIndex)
        {
            _selectedMobSkillIndex = nextSkillIndex;
            _selectedMobTriggerIndex = 0;
            _skillId = skills[nextSkillIndex].SkillId;
        }

        var selected = skills[_selectedMobSkillIndex];
        var matching = skills.FirstOrDefault(x => x.SkillId == _skillId);
        if (matching != null && matching.SkillId != selected.SkillId)
        {
            _selectedMobSkillIndex = skills.ToList().FindIndex(x => x.SkillId == matching.SkillId);
            _selectedMobTriggerIndex = 0;
            selected = matching;
        }
        if (selected.SkillId != _skillId)
        {
            return;
        }

        var triggers = selected.Triggers;
        var triggerOptions = triggers.Select(x => $"{x.NpcName} ({x.NpcId}) — {x.SequenceName}").ToArray();
        _selectedMobTriggerIndex = EditorGUILayout.Popup("NPC Animation", Mathf.Clamp(_selectedMobTriggerIndex, 0, triggerOptions.Length - 1), triggerOptions);
    }

    private void LoadSkillCatalog()
    {
        LoadMobSkillCatalog();
        try
        {
            _skillCatalog = new ScenePlayableSkillCatalogBuilder().Build(ConstInfo.L2DbRootPath);
            _classOptions = _skillCatalog.Classes
                .Select(x => $"{x.ClassName} ({x.ClassId})")
                .ToArray();
            _selectedClassIndex = Mathf.Clamp(_selectedClassIndex, 0, Math.Max(0, _classOptions.Length - 1));
            _showSelectedClassSkills = false;
            _visibleSkills = Array.Empty<ScenePlayableSkillData>();
            _skillOptions = Array.Empty<string>();
            _visibleSkillsClassId = int.MinValue;
            _status.Set($"Skill catalog loaded: {_skillCatalog.Classes.Count} playable classes.");
        }
        catch (Exception exception)
        {
            _skillCatalog = null;
            _classOptions = Array.Empty<string>();
            _status.Set($"Skill catalog load failed. Manual skill id input is still available.\n{exception}");
            Debug.LogException(exception);
        }
    }

    private void LoadMobSkillCatalog()
    {
        try
        {
            _mobSkillCatalog = new SceneMobSkillCatalogBuilder().Build(ConstInfo.L2GameClientPath);
            _mobSkillOptions = _mobSkillCatalog.Skills
                .Select(x => $"{x.SkillName} ({x.SkillId})")
                .ToArray();
            _selectedMobSkillIndex = Mathf.Clamp(_selectedMobSkillIndex, 0, Math.Max(0, _mobSkillOptions.Length - 1));
        }
        catch (Exception exception)
        {
            _mobSkillCatalog = null;
            _mobSkillOptions = Array.Empty<string>();
            _status.Set($"Mob skill catalog load failed. Manual skill id input is still available.\n{exception}");
            Debug.LogException(exception);
        }
    }

    private ScenePlayableClassSkillData GetSelectedClass()
    {
        if (_skillCatalog == null || _skillCatalog.Classes.Count == 0)
        {
            return null;
        }

        return _skillCatalog.Classes[Mathf.Clamp(_selectedClassIndex, 0, _skillCatalog.Classes.Count - 1)];
    }

    private void RefreshVisibleSkills(bool force)
    {
        var selectedClass = GetSelectedClass();
        if (selectedClass == null)
        {
            _visibleSkills = Array.Empty<ScenePlayableSkillData>();
            _skillOptions = Array.Empty<string>();
            return;
        }

        if (!force && _visibleSkillsClassId == selectedClass.ClassId)
        {
            return;
        }

        _visibleSkillsClassId = selectedClass.ClassId;

        var skills = (selectedClass.Skills ?? Array.Empty<ScenePlayableSkillData>()).ToArray();

        _visibleSkills = skills.ToArray();
        _skillOptions = _visibleSkills
            .Select(x => x.MinLevel > 0
                ? $"{x.SkillName} ({x.SkillId}) - level {x.MinLevel}"
                : $"{x.SkillName} ({x.SkillId})")
            .ToArray();
        _selectedSkillIndex = Mathf.Clamp(_selectedSkillIndex, 0, Math.Max(0, _visibleSkills.Length - 1));
        if (_visibleSkills.Length > 0)
        {
            _skillId = _visibleSkills[_selectedSkillIndex].SkillId;
        }
    }

    private void ImportCurrentSkill()
    {
        try
        {
            SceneMobSkillTriggerData selectedMobTrigger = null;
            if (_skillSource == 1)
            {
                var mobSkill = _mobSkillCatalog?.Skills.FirstOrDefault(x => x.SkillId == _skillId)
                    ?? throw new InvalidOperationException($"Skill {_skillId} is not mapped by MobSkillAnimgrp.dat.");
                selectedMobTrigger = mobSkill.Triggers[Mathf.Clamp(_selectedMobTriggerIndex, 0, mobSkill.Triggers.Count - 1)];
            }

            _status.Set($"Import started for skill id={_skillId}...");
            using var context = new MapImportExecutionContext("Import Skill Visual");
            var result = SkillVisualImportCoordinator.ImportBySkillId(
                ConstInfo.L2GameClientPath,
                _skillId,
                AppendStatus,
                context,
                selectedMobTrigger?.NpcId,
                selectedMobTrigger?.SequenceName);

            _status.Append(
                $"Done. Asset: {result.AssetPath}" +
                (string.IsNullOrWhiteSpace(result.PrefabPath) ? string.Empty : $"\nPrefab: {result.PrefabPath}") +
                $"\nTimings={result.TimingCount}, Sounds={result.SoundCount}, Stages={result.StageCount}, Layers={result.LayerCount}, MobTriggers={result.MobTriggerCount}, MobVisuals={result.MobVisualCount}, Warnings={result.WarningCount}.");
            if (selectedMobTrigger != null && result.StageCount == 0)
            {
                _status.Append("NPC animation was imported. skillgrp.dat has no separate effect reference for this skill.");
            }

            if (result.Asset != null && (result.StageCount > 0 || selectedMobTrigger != null))
            {
                var mobVisual = selectedMobTrigger == null ? null : result.Asset.MobVisuals.FirstOrDefault(x =>
                    x.NpcId == selectedMobTrigger.NpcId &&
                    string.Equals(x.SequenceName, selectedMobTrigger.SequenceName, StringComparison.OrdinalIgnoreCase));
                if (selectedMobTrigger != null && mobVisual == null)
                {
                    throw new InvalidOperationException($"NPC {selectedMobTrigger.NpcId} sequence '{selectedMobTrigger.SequenceName}' was not resolved for skill {_skillId}.");
                }
                var controller = SkillVisualScenePreviewFactory.Create(result.Asset, ConstInfo.L2GameClientPath, mobVisual, AppendStatus);
                _status.Append($"Scene preview rig created: {controller.transform.root.name}.");
            }
        }
        catch (OperationCanceledException)
        {
            _status.Append("Import cancelled by user.");
        }
        catch (Exception exception)
        {
            _status.Set(exception.ToString());
            Debug.LogException(exception);
        }
    }

    private void AppendStatus(string message)
    {
        _status.Append(message);
    }
}


