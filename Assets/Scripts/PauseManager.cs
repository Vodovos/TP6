using UnityEngine;

public class PauseManager : MonoBehaviour
{
    [Header("UI Opcional")]
    [Tooltip("Panel de UI que se activa al pausar (puede dejarse vacío).")]
    [SerializeField] private GameObject pausePanel;

    private bool isPaused = false;

    void Start()
    {
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    public void PauseGame()
    {
        isPaused = true;
        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (pausePanel != null)
        {
            pausePanel.SetActive(true);
        }

        Debug.Log("Juego pausado.");
    }

    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        Debug.Log("Juego reanudado.");
    }
}