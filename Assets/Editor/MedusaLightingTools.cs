using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public class MedusaLightingTools : EditorWindow
{
    [SerializeField] private bool includeChildren = true;
    [SerializeField] private bool includeLODRenderers = true;
    [SerializeField] private bool includeInactive = true;
    [SerializeField] private bool overrideGI = true;
    [SerializeField] private bool contributeGI = true;
    [SerializeField] private bool overrideReceiveGI = true;
    [SerializeField] private ReceiveGI receiveGI = ReceiveGI.Lightmaps;
    [SerializeField] private bool overrideScale = false;
    [SerializeField] private float lightmapScale = 1f;
    private enum TargetMode { SceneSelection, PrefabSelection, FolderSelection }
    [SerializeField] private TargetMode targetMode;
    private string result = "";
    [SerializeField] private bool matchInspectorScale = true;
    private static readonly MethodInfo LodScaleMethod = typeof(Editor).Assembly
        .GetType("UnityEditor.LightmapVisualization")?.GetMethod("GetLightmapLODLevelScale",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            null, new[] { typeof(Renderer) }, null);

    private static bool TryGetLodScale(MeshRenderer r, out float factor)
    {
        factor = 1f;
        if (LodScaleMethod == null) return false;
        try
        {
            factor = (float)LodScaleMethod.Invoke(null, new object[] { r });
            return factor > 0f && !float.IsInfinity(factor) && !float.IsNaN(factor);
        }
        catch (System.Exception) { return false; }
    }

    [MenuItem("MEDUSA/Lighting Tools")]
    private static void Open()
    {
        var window = GetWindow<MedusaLightingTools>("Lighting Tools");
        window.minSize = new Vector2(340, 440);
    }

    private void OnSelectionChange() { result = ""; Repaint(); }

    private static bool IsSceneObject(GameObject go)
    {
        return go != null && !EditorUtility.IsPersistent(go) &&
               go.scene.IsValid() && go.scene.isLoaded &&
               UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(go) == null;
    }

    private HashSet<MeshRenderer> Collect()
    {
        var renderers = new HashSet<MeshRenderer>();
        foreach (var root in Selection.gameObjects)
        {
            if (!IsSceneObject(root)) continue;
            var found = includeChildren ? root.GetComponentsInChildren<MeshRenderer>(includeInactive)
                                        : root.GetComponents<MeshRenderer>();
            foreach (var r in found)
                if (IsSceneObject(r.gameObject) && (includeInactive || r.gameObject.activeInHierarchy))
                    renderers.Add(r);
        }
        var groups = new HashSet<LODGroup>();
        foreach (var root in Selection.gameObjects)
        {
            if (!IsSceneObject(root)) continue;
            foreach (var g in root.GetComponentsInParent<LODGroup>(true)) groups.Add(g);
            if (includeChildren)
                foreach (var g in root.GetComponentsInChildren<LODGroup>(true)) groups.Add(g);
        }
        if (includeLODRenderers)
        {
            foreach (var g in groups)
                foreach (var lod in g.GetLODs())
                    foreach (var r in lod.renderers)
                        if (r is MeshRenderer mesh && IsSceneObject(mesh.gameObject) &&
                            (includeInactive || mesh.gameObject.activeInHierarchy))
                            renderers.Add(mesh);
        }
        else
        {
            foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (var lod in g.GetLODs())
                    foreach (var r in lod.renderers)
                        if (r is MeshRenderer mesh) renderers.Remove(mesh);
        }
        return renderers;
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("MEDUSA / Lighting Tools v1.3", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("LOD Groups and unrelated Static Flags are preserved. Prefab assets are saved directly.", MessageType.Info);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Selection", EditorStyles.boldLabel);
        targetMode = (TargetMode)EditorGUILayout.EnumPopup("Target Mode", targetMode);
        includeChildren = EditorGUILayout.ToggleLeft("Include Children", includeChildren);
        includeLODRenderers = EditorGUILayout.ToggleLeft("Include All LOD Levels", includeLODRenderers);
        includeInactive = EditorGUILayout.ToggleLeft("Include Inactive Objects", includeInactive);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Global Illumination", EditorStyles.boldLabel);
        overrideGI = EditorGUILayout.ToggleLeft("Override Contribute GI", overrideGI);
        using (new EditorGUI.DisabledScope(!overrideGI))
            contributeGI = EditorGUILayout.Toggle("Contribute GI", contributeGI);
        overrideReceiveGI = EditorGUILayout.ToggleLeft("Override Receive GI", overrideReceiveGI);
        using (new EditorGUI.DisabledScope(!overrideReceiveGI))
            receiveGI = (ReceiveGI)EditorGUILayout.EnumPopup("Receive GI", receiveGI);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Lightmapping", EditorStyles.boldLabel);
        overrideScale = EditorGUILayout.ToggleLeft("Override Scale In Lightmap", overrideScale);
        using (new EditorGUI.DisabledScope(!overrideScale))
        {
            matchInspectorScale = EditorGUILayout.ToggleLeft("Match Inspector Scale (all LODs)", matchInspectorScale);
            lightmapScale = Mathf.Max(0f, EditorGUILayout.FloatField("Scale In Lightmap", lightmapScale));
            using (new EditorGUILayout.HorizontalScope())
                foreach (float preset in new[] { 0.1f, 0.25f, 0.5f, 1f, 2f })
                    if (GUILayout.Button(preset.ToString("0.##"))) lightmapScale = preset;
        }
        if (overrideScale && matchInspectorScale && LodScaleMethod == null)
            EditorGUILayout.HelpBox("Unity LOD scale API unavailable. Scale changes will be skipped in Inspector mode.", MessageType.Warning);
        if (targetMode != TargetMode.SceneSelection)
        {
            DrawPrefabActions();
            if (!string.IsNullOrEmpty(result)) EditorGUILayout.HelpBox(result, MessageType.Info);
            return;
        }
        var targets = Collect();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField($"Target Mesh Renderers: {targets.Count}", EditorStyles.boldLabel);
        using (new EditorGUI.DisabledScope(targets.Count == 0))
            if (GUILayout.Button("Log Target Renderers"))
                foreach (var r in targets)
                    Debug.Log($"MEDUSA target: {r.name} | Active: {r.gameObject.activeInHierarchy} | GI: {GameObjectUtility.AreStaticEditorFlagsSet(r.gameObject, StaticEditorFlags.ContributeGI)} | Raw Scale: {r.scaleInLightmap} | Inspector Scale: {(TryGetLodScale(r, out float f) ? (r.scaleInLightmap * f).ToString("0.####") : "unknown")}", r);
        if (overrideGI && !contributeGI && (overrideReceiveGI || overrideScale))
            EditorGUILayout.HelpBox("Receive GI and lightmap scale are skipped when Contribute GI is off.", MessageType.Warning);
        using (new EditorGUI.DisabledScope(targets.Count == 0 || !(overrideGI || overrideReceiveGI || overrideScale)))
            if (GUILayout.Button("Apply to Selection", GUILayout.Height(32))) Apply(targets);
        if (!string.IsNullOrEmpty(result)) EditorGUILayout.HelpBox(result, MessageType.Info);
    }

    private List<string> PrefabPaths()
    {
        var paths = new HashSet<string>();
        foreach (var obj in Selection.objects)
        {
            string path = AssetDatabase.GetAssetPath(obj);
            if (string.IsNullOrEmpty(path)) continue;
            if (targetMode == TargetMode.FolderSelection && AssetDatabase.IsValidFolder(path))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { path }))
                    paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            }
            else if (targetMode == TargetMode.PrefabSelection && obj is GameObject)
                paths.Add(path);
        }
        var valid = new List<string>();
        foreach (string path in paths)
            if (path.StartsWith("Assets/") && path.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase))
                valid.Add(path);
        // Process dependencies first, so variants and nested prefabs see updated bases.
        valid.Sort(System.StringComparer.Ordinal);
        var ordered = new List<string>();
        var visited = new HashSet<string>();
        var allowed = new HashSet<string>(valid);
        foreach (string path in valid) VisitPrefab(path, allowed, visited, ordered);
        return ordered;
    }

    private static void VisitPrefab(string path, HashSet<string> allowed, HashSet<string> visited, List<string> ordered)
    {
        if (!visited.Add(path)) return;
        foreach (string dep in AssetDatabase.GetDependencies(path, false))
            if (dep != path && allowed.Contains(dep)) VisitPrefab(dep, allowed, visited, ordered);
        ordered.Add(path);
    }

    private HashSet<MeshRenderer> CollectPrefab(GameObject root)
    {
        var targets = new HashSet<MeshRenderer>();
        foreach (var r in includeChildren ? root.GetComponentsInChildren<MeshRenderer>(includeInactive) : root.GetComponents<MeshRenderer>())
            if (includeInactive || r.gameObject.activeInHierarchy) targets.Add(r);
        foreach (var g in root.GetComponentsInChildren<LODGroup>(true))
            foreach (var lod in g.GetLODs())
                foreach (var r in lod.renderers)
                    if (r is MeshRenderer mesh && (mesh.transform == root.transform || mesh.transform.IsChildOf(root.transform)))
                    {
                        if (!includeLODRenderers) targets.Remove(mesh);
                        else if ((includeChildren || g.gameObject == root) && (includeInactive || mesh.gameObject.activeInHierarchy)) targets.Add(mesh);
                    }
        return targets;
    }

    private void DrawPrefabActions()
    {
        var paths = PrefabPaths();
        EditorGUILayout.HelpBox("Select prefab assets or folders in Project. Only writable .prefab files under Assets are supported. Nested instances may receive overrides. Asset edits are not Undoable; use version control.", MessageType.Warning);
        EditorGUILayout.LabelField($"Target Prefab Assets: {paths.Count}", EditorStyles.boldLabel);
        using (new EditorGUI.DisabledScope(paths.Count == 0))
            if (GUILayout.Button("Log Target Prefabs"))
                foreach (string path in paths) Debug.Log("MEDUSA prefab: " + path);
        using (new EditorGUI.DisabledScope(paths.Count == 0 || !(overrideGI || overrideReceiveGI || overrideScale)))
            if (GUILayout.Button("Apply to Prefab Assets", GUILayout.Height(32)) &&
                EditorUtility.DisplayDialog("Modify Prefab Assets?", $"Save lighting changes to {paths.Count} prefab assets? Existing instances may inherit these changes. This cannot be undone with Ctrl+Z. Commit or back up first.", "Apply", "Cancel"))
                ApplyPrefabs(paths);
    }

    private void ApplyPrefabs(List<string> paths)
    {
        int saved = 0, unchanged = 0, failed = 0, skipped = 0, scaleSkipped = 0, changed = 0;
        try
        {
            for (int i = 0; i < paths.Count; i++)
            {
                string path = paths[i];
                if (EditorUtility.DisplayCancelableProgressBar("MEDUSA Lighting Tools", path, (float)i / paths.Count)) break;
                GameObject root = null;
                try
                {
                    if (!AssetDatabase.IsOpenForEdit(path)) throw new System.InvalidOperationException("Asset is not open for edit.");
                    root = PrefabUtility.LoadPrefabContents(path);
                    int localChanged = 0;
                    foreach (var r in CollectPrefab(root))
                        if (ApplyRenderer(r, false, ref skipped, ref scaleSkipped)) localChanged++;
                    if (localChanged == 0) { unchanged++; continue; }
                    PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
                    if (!success) throw new System.InvalidOperationException("Save failed.");
                    saved++; changed += localChanged;
                }
                catch (System.Exception ex) { failed++; Debug.LogError($"MEDUSA: {path}: {ex}"); }
                finally { if (root != null) PrefabUtility.UnloadPrefabContents(root); }
            }
        }
        finally { EditorUtility.ClearProgressBar(); }
        result = $"Saved {saved} prefabs ({changed} changed renderers). Unchanged: {unchanged}. Failed: {failed}. Not processed: {paths.Count - saved - unchanged - failed}. GI skips: {skipped}. Scale API skips: {scaleSkipped}.";
        SceneView.RepaintAll();
    }

    private void Apply(HashSet<MeshRenderer> targets)
    {
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("MEDUSA Lighting Settings");
        int changed = 0, skipped = 0, scaleSkipped = 0;
        foreach (var r in targets)
            if (ApplyRenderer(r, true, ref skipped, ref scaleSkipped))
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(r.gameObject.scene);
                changed++;
            }
        Undo.CollapseUndoOperations(group);
        result = $"Changed {changed} of {targets.Count} renderers. GI-dependent settings skipped on {skipped}. Scale API skips: {scaleSkipped}.";
        SceneView.RepaintAll();
    }
    private bool ApplyRenderer(MeshRenderer r, bool recordUndo, ref int skipped, ref int scaleSkipped)
    {
            var go = r.gameObject;
            var flags = GameObjectUtility.GetStaticEditorFlags(go);
            var next = overrideGI ? (contributeGI ? flags | StaticEditorFlags.ContributeGI : flags & ~StaticEditorFlags.ContributeGI) : flags;
            bool hasGI = (next & StaticEditorFlags.ContributeGI) != 0;
            bool dirty = false;
            if (flags != next)
            {
                if (recordUndo) Undo.RecordObject(go, "Contribute GI");
                GameObjectUtility.SetStaticEditorFlags(go, next);
                PrefabUtility.RecordPrefabInstancePropertyModifications(go);
                dirty = true;
            }
            if (hasGI)
            {
                bool setReceive = overrideReceiveGI && r.receiveGI != receiveGI;
                float desired = lightmapScale;
                bool canSetScale = overrideScale;
                if (overrideScale && matchInspectorScale)
                {
                    if (TryGetLodScale(r, out float factor)) desired /= factor;
                    else { canSetScale = false; scaleSkipped++; Debug.LogWarning($"MEDUSA: Cannot resolve LOD scale for {r.name}.", r); }
                }
                bool setScale = canSetScale && !Mathf.Approximately(r.scaleInLightmap, desired);
                if (setReceive || setScale)
                {
                    if (recordUndo) Undo.RecordObject(r, "Lightmapping Settings");
                    if (setReceive) r.receiveGI = receiveGI;
                    if (setScale) r.scaleInLightmap = desired;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                    dirty = true;
                }
            }
            else if (overrideReceiveGI || overrideScale) skipped++;
        return dirty;
    }
}
