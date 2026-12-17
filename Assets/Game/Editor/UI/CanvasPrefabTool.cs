using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.UI
{
    /// <summary>
    /// Keeps the rule "one Canvas = one prefab" (Assets/Game/Prefabs/UI/Canvas_Name.prefab), so two developers can work on
    /// two screens without touching the same file. "Make" turns loose scene canvases into prefabs (an existing prefab is
    /// never overwritten); "Check" lists loose canvases and screen edits that were left in the scene instead of the prefab.
    /// </summary>
    public static class CanvasPrefabTool
    {
        private const string Folder = "Assets/Game/Prefabs/UI";
        private const string ParentFolder = "Assets/Game/Prefabs";
        private const string FolderName = "UI";
        private const string ActiveProperty = "m_IsActive";

        [MenuItem("Thread Puzzle/UI/Canvas Prefabs/Make Prefabs From Loose Canvases")]
        private static void MakeFromMenu() => Debug.Log("[CanvasPrefabTool] " + Make());

        [MenuItem("Thread Puzzle/UI/Canvas Prefabs/Check Open Scene")]
        private static void CheckFromMenu()
        {
            List<string> problems = Check();
            if (problems.Count == 0)
            {
                Debug.Log("[CanvasPrefabTool] OK - every canvas is a prefab and no screen edits are left in the scene.");
                return;
            }

            Debug.LogWarning($"[CanvasPrefabTool] {problems.Count} problem(s):\n" + string.Join("\n", problems));
        }

        public static string Make()
        {
            if (Application.isPlaying)
            {
                return "stop Play mode first";
            }

            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder(ParentFolder, FolderName);
            }

            List<string> made = new();
            foreach (Canvas canvas in RootCanvases())
            {
                GameObject root = canvas.gameObject;
                string path = $"{Folder}/{root.name}.prefab";
                if (PrefabUtility.IsPartOfPrefabInstance(root) || AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                {
                    continue;
                }

                // The prefab is saved ACTIVE so the screen is visible when it is opened for editing; the scene instance
                // keeps its own state (every screen off except the HUD).
                bool active = root.activeSelf;
                if (!active)
                {
                    root.SetActive(true);
                }

                PrefabUtility.SaveAsPrefabAssetAndConnect(root, path, InteractionMode.AutomatedAction);
                if (!active)
                {
                    root.SetActive(false);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(root);
                }

                made.Add(root.name);
                EditorSceneManager.MarkSceneDirty(root.scene);
            }

            AssetDatabase.SaveAssets();
            return made.Count == 0 ? "nothing to do" : "made: " + string.Join(", ", made);
        }

        /// <summary>Allowed in the scene: on / off, the root's own transform, and links to other scene objects.</summary>
        public static List<string> Check()
        {
            List<string> problems = new();
            foreach (Canvas canvas in RootCanvases())
            {
                GameObject root = canvas.gameObject;
                if (!PrefabUtility.IsPartOfPrefabInstance(root))
                {
                    problems.Add($"{root.name}: loose canvas - run 'Make Prefabs From Loose Canvases'.");
                    continue;
                }

                foreach (AddedGameObject added in PrefabUtility.GetAddedGameObjects(root))
                {
                    problems.Add($"{root.name}: object '{added.instanceGameObject.name}' was added in the scene - apply it to the prefab.");
                }

                foreach (RemovedGameObject removed in PrefabUtility.GetRemovedGameObjects(root))
                {
                    problems.Add($"{root.name}: object '{removed.assetGameObject.name}' was deleted in the scene - apply it to the prefab.");
                }

                foreach (AddedComponent added in PrefabUtility.GetAddedComponents(root))
                {
                    problems.Add($"{root.name}: component '{added.instanceComponent.GetType().Name}' was added in the scene - apply it to the prefab.");
                }

                CheckValues(root, problems);
            }

            return problems;
        }

        private static void CheckValues(GameObject root, List<string> problems)
        {
            PropertyModification[] changes = PrefabUtility.GetPropertyModifications(root);
            Object rootAsset = PrefabUtility.GetCorrespondingObjectFromSource(root);
            Object rootTransform = PrefabUtility.GetCorrespondingObjectFromSource(root.transform);
            foreach (PropertyModification change in changes)
            {
                if (change.target == null || change.target == rootTransform || change.target == rootAsset)
                {
                    continue;
                }

                bool sceneLink = change.objectReference != null && !EditorUtility.IsPersistent(change.objectReference);
                if (!sceneLink)
                {
                    string what = change.propertyPath == ActiveProperty ? "on / off" : change.propertyPath;
                    problems.Add($"{root.name}: '{change.target.name}' {what} is changed only in the scene - apply it to the prefab.");
                }
            }
        }

        private static List<Canvas> RootCanvases()
        {
            List<Canvas> result = new();
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
            {
                // isRootCanvas is also true for a nested canvas while its screen is switched off: look at the parents instead.
                Transform parent = canvas.transform.parent;
                bool nested = parent != null && parent.GetComponentInParent<Canvas>(true) != null;
                if (!nested && canvas.gameObject.scene.IsValid())
                {
                    result.Add(canvas);
                }
            }

            return result;
        }
    }
}
