using UnityEditor;
using UnityEditor.SceneManagement;

namespace ProjectRimba.Editor
{
    [InitializeOnLoad]
    public static class PlayModeStartLobby
    {
        private const string LobbyScenePath = "Assets/Project/Scenes/MainMenu.unity";
        private const string PrefKey = "ProjectRimba_AlwaysStartFromLobby";
        private const string MenuPath = "Project Rimba/Always Start Play From Lobby";

        static PlayModeStartLobby()
        {
            Apply();
            EditorApplication.delayCall += Apply;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                Apply();
            }
        }

        public static void Apply()
        {
            bool enabled = EditorPrefs.GetBool(PrefKey, true);
            if (enabled)
            {
                var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(LobbyScenePath);
                if (sceneAsset != null)
                {
                    EditorSceneManager.playModeStartScene = sceneAsset;
                }
            }
            else
            {
                EditorSceneManager.playModeStartScene = null;
            }
        }

        [MenuItem(MenuPath)]
        private static void ToggleAlwaysStartFromLobby()
        {
            bool next = !EditorPrefs.GetBool(PrefKey, true);
            EditorPrefs.SetBool(PrefKey, next);
            Apply();
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateToggleAlwaysStartFromLobby()
        {
            Menu.SetChecked(MenuPath, EditorPrefs.GetBool(PrefKey, true));
            return true;
        }
    }
}
