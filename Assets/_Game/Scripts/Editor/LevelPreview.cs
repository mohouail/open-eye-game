using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OpenEye.EditorTools
{
    /// <summary>
    /// Shows the current level on the planet in the Game scene while not playing, so it's visible without
    /// pressing Play. It's a throwaway copy of the layout prefab: never saved, hidden in the Hierarchy and not
    /// clickable. To change the level, edit the layout prefab.
    /// Also makes the preview art in a layout prefab unclickable, so it doesn't get in the way of the items.
    /// </summary>
    [InitializeOnLoad]
    static class LevelPreview
    {
        static GameObject copy;
        static LevelLayout shownLayout;

        static LevelPreview()
        {
            EditorApplication.delayCall += Refresh;
            EditorApplication.hierarchyChanged += Refresh;   // a scene was opened, or the planet/spawner changed
            EditorApplication.projectChanged += Rebuild;     // assets changed outside prefab mode (e.g. a git pull)
            PrefabStage.prefabSaved += _ => Rebuild();       // the layout, or an item in it, was edited
            AssemblyReloadEvents.beforeAssemblyReload += Clear;
            EditorApplication.playModeStateChanged += change =>
            {
                if (change == PlayModeStateChange.ExitingEditMode) Clear();
                else if (change == PlayModeStateChange.EnteredEditMode) Refresh();
            };
            PrefabStage.prefabStageOpened += stage =>
            {
                if (stage.prefabContentsRoot.TryGetComponent(out LevelLayout layout) && layout.EditorPreview != null)
                    SceneVisibilityManager.instance.DisablePicking(layout.EditorPreview, true);
            };
        }

        static void Rebuild()
        {
            Clear();
            Refresh();
        }

        static void Refresh()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) return;

            var spawner = Object.FindAnyObjectByType<LevelSpawner>();
            var planet = Object.FindAnyObjectByType<Planet>();
            var layout = spawner != null && planet != null && spawner.Level != null ? spawner.Level.layoutPrefab : null;

            if (layout == null) { Clear(); return; }
            if (copy == null || shownLayout != layout) Create(layout, spawner.gameObject.scene);
            copy.transform.SetPositionAndRotation(planet.transform.position, planet.transform.rotation);
        }

        static void Create(LevelLayout layout, Scene scene)
        {
            Clear();
            shownLayout = layout;
            var instance = Object.Instantiate(layout);
            copy = instance.gameObject;
            SceneManager.MoveGameObjectToScene(copy, scene);
            copy.name = "Level preview (not saved)";
            if (instance.EditorPreview != null) instance.EditorPreview.SetActive(false);   // the scene has the real planet and robot
            foreach (var snap in copy.GetComponentsInChildren<PlanetSnap>(true)) snap.enabled = false;
            foreach (var t in copy.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
            SceneVisibilityManager.instance.DisablePicking(copy, true);
        }

        static void Clear()
        {
            if (copy != null) Object.DestroyImmediate(copy);
            copy = null;
            shownLayout = null;
        }
    }
}
