using UnityEngine;

public class LoadScene : MonoBehaviour
{
    // Called from UI buttons. Goes through GameFlow so the game is never
    // left paused (Time.timeScale = 0) after leaving from the pause menu.
    public void LoadSceneByName(string sceneName)
    {
        GameFlow.LoadScene(sceneName);
    }
}
