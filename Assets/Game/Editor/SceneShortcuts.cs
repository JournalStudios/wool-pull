using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Editor-only hotkeys to jump between the game's scenes in edit mode.
/// F1 = Splash, F2 = MainMenu, F3 = Gameplay. Ignored while in Play Mode.
/// </summary>
public static class SceneShortcuts
{
    private const string MenuPath = "EditorUtilities/";

    private const string SplashPath = "Assets/Game/Scenes/Splash.unity";
    private const string MainMenuPath = "Assets/Game/Scenes/MainMenu.unity";
    private const string GameplayPath = "Assets/Game/Scenes/Gameplay.unity";

    [MenuItem(MenuPath + "Splash _F1")]
    private static void OpenSplash() => OpenScene(SplashPath);

    [MenuItem(MenuPath + "Main Menu _F2")]
    private static void OpenMainMenu() => OpenScene(MainMenuPath);

    [MenuItem(MenuPath + "Gameplay _F3")]
    private static void OpenGameplay() => OpenScene(GameplayPath);

    /// <summary>Opens a scene in edit mode after asking to save the open one (does nothing while playing).</summary>
    private static void OpenScene(string path)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            EditorSceneManager.OpenScene(path);
        }
    }
}
