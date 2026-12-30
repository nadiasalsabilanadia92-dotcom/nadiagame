using UnityEngine;

/// <summary>
/// Menu Pause. Tekan ESC untuk membuka/menutup.
/// Pasang di Canvas lalu isi "Pause Panel" di Inspector.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    public GameObject pausePanel;
    public KeyCode pauseKey = KeyCode.Escape;

    void Start()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (GameManager.Instance != null) GameManager.Instance.OnStateChanged += HandleStateChanged;
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnStateChanged -= HandleStateChanged;
    }

    void Update()
    {
        if (!Input.GetKeyDown(pauseKey) || GameManager.Instance == null) return;

        if (GameManager.Instance.State == GameState.Playing) GameManager.Instance.Pause();
        else if (GameManager.Instance.State == GameState.Paused) GameManager.Instance.Resume();
    }

    void HandleStateChanged(GameState state)
    {
        if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
    }

    // ---------- Tombol ----------
    public void ResumeGame() { if (GameManager.Instance != null) GameManager.Instance.Resume(); }
    public void RestartGame() { if (GameManager.Instance != null) GameManager.Instance.RestartGame(); }
    public void GoToMainMenu() { if (GameManager.Instance != null) GameManager.Instance.LoadMainMenu(); }
    public void QuitGame() { if (GameManager.Instance != null) GameManager.Instance.QuitGame(); }
}
