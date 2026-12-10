using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Central place for moving between levels, win scenes and lose scenes.
///
/// Scene naming used by this project:
///   GameScene_easy   -> WinScene_1 / LooseScene_1
///   GameScene_medium -> WinScene_2 / LooseScene_2
///   GameScene_hard   -> WinScene_3 / LooseScene_3
/// </summary>
public static class GameFlow
{
    // Set once a level has ended so that several enemies reaching the field in the
    // same frame (or the timer running out at the same time) only load one scene.
    private static bool levelEnded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        levelEnded = false;
        SceneManager.sceneLoaded += (scene, mode) => levelEnded = false;
    }

    /// <summary>Returns 1 for easy, 2 for medium, 3 for hard (defaults to 1).</summary>
    public static int GetLevelNumber(string sceneName)
    {
        string name = sceneName.ToLowerInvariant();

        if (name.Contains("hard") || name.EndsWith("3")) return 3;
        if (name.Contains("medium") || name.EndsWith("2")) return 2;
        return 1;
    }

    public static int CurrentLevelNumber => GetLevelNumber(SceneManager.GetActiveScene().name);

    public static void LoadWinScene()
    {
        EndLevel("WinScene_" + CurrentLevelNumber);
    }

    public static void LoadLoseScene()
    {
        EndLevel("LooseScene_" + CurrentLevelNumber);
    }

    /// <summary>Loads a scene and makes sure the game is not left paused.</summary>
    public static void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    private static void EndLevel(string sceneName)
    {
        if (levelEnded) return;
        levelEnded = true;
        LoadScene(sceneName);
    }
}
