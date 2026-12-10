using UnityEngine;

// Note: the class name must keep matching what the scenes reference.
public class Pause_menu : MonoBehaviour
{
    public GameObject pauseMenuUI;

    [Tooltip("Keyboard key that opens/closes the pause menu.")]
    public KeyCode pauseKey = KeyCode.Escape;

    public bool IsPaused { get; private set; }

    private void Start()
    {
        ResumeGame();
    }

    private void Update()
    {
        if (Input.GetKeyDown(pauseKey))
        {
            TogglePause();
        }
    }

    public void TogglePause()
    {
        if (IsPaused) ResumeGame();
        else PauseGame();
    }

    public void PauseGame()
    {
        IsPaused = true;
        if (pauseMenuUI != null) pauseMenuUI.SetActive(true);
        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        IsPaused = false;
        if (pauseMenuUI != null) pauseMenuUI.SetActive(false);
        Time.timeScale = 1f;
    }

    private void OnDestroy()
    {
        // Leaving the scene while paused must not freeze the next scene.
        Time.timeScale = 1f;
    }
}
