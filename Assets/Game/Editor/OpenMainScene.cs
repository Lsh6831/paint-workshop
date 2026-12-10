using UnityEditor;
using UnityEditor.SceneManagement;

namespace PaintWorkshop.EditorTools
{
    /// <summary>프로젝트를 열었을 때 빈 씬이면 Main 씬을 자동으로 연다.</summary>
    [InitializeOnLoad]
    static class OpenMainScene
    {
        const string ScenePath = "Assets/Game/Scenes/Main.unity";

        static OpenMainScene()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                var active = EditorSceneManager.GetActiveScene();
                if (string.IsNullOrEmpty(active.path) && !active.isDirty && AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                    EditorSceneManager.OpenScene(ScenePath);
            };
        }

        [MenuItem("Paint Workshop/Main 씬 열기")]
        static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
