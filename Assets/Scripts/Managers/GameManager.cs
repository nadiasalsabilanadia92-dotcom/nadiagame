using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Playing, Paused, GameOver, Victory }

/// <summary>
/// GameManager = pusat data game: koin, ikan, XP, level, dan status game.
/// Hanya boleh ada SATU di setiap scene game. Script lain memanggilnya
/// lewat GameManager.Instance.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Nama Scene")]
    public string mainMenuSceneName = "MainMenu";

    [Header("Sistem Level Kucing")]
    public int startLevel = 1;
    [Tooltip("XP untuk naik level = baseXpPerLevel x level sekarang")]
    public int baseXpPerLevel = 50;
    public float healthBonusPerLevel = 10f;
    public float energyBonusPerLevel = 10f;

    [Header("Referensi Pemain (otomatis dicari lewat tag Player)")]
    public CatHealth playerHealth;
    public CatEnergy playerEnergy;

    public GameState State { get; private set; } = GameState.Playing;
    public bool IsPlaying => State == GameState.Playing;
    public int Coins { get; private set; }
    public int Fish { get; private set; }
    public int Level { get; private set; }
    public int CurrentXP { get; private set; }
    public int XPToNextLevel => baseXpPerLevel * Level;
    public float PlayTime { get; private set; }

    public event Action<int> OnCoinsChanged;
    public event Action<int> OnFishChanged;
    public event Action<int, int, int> OnXPChanged;   // (xp, xpDibutuhkan, level)
    public event Action<int> OnLevelUp;
    public event Action<GameState> OnStateChanged;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        Level = Mathf.Max(1, startLevel);
        Time.timeScale = 1f;
        AudioListener.volume = PlayerPrefs.GetFloat("MasterVolume", 1f);

        if (playerHealth == null || playerEnergy == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                if (playerHealth == null) playerHealth = player.GetComponent<CatHealth>();
                if (playerEnergy == null) playerEnergy = player.GetComponent<CatEnergy>();
            }
            else Debug.LogWarning("GameManager: tidak ada GameObject dengan tag 'Player'!");
        }
    }

    void Start() => SetState(GameState.Playing);

    void Update()
    {
        if (IsPlaying) PlayTime += Time.deltaTime;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---------- Data ----------
    public void AddCoins(int amount)
    {
        Coins = Mathf.Max(0, Coins + amount);
        OnCoinsChanged?.Invoke(Coins);
    }

    public void AddFish(int amount)
    {
        Fish = Mathf.Max(0, Fish + amount);
        OnFishChanged?.Invoke(Fish);
    }

    public void AddXP(int amount)
    {
        if (amount <= 0) return;
        CurrentXP += amount;

        while (CurrentXP >= XPToNextLevel)
        {
            CurrentXP -= XPToNextLevel;
            Level++;
            if (playerHealth != null) playerHealth.IncreaseMax(healthBonusPerLevel);
            if (playerEnergy != null) playerEnergy.IncreaseMax(energyBonusPerLevel);
            if (UIManager.Instance != null)
                UIManager.Instance.ShowNotification($"LEVEL UP! Kucing sekarang Level {Level}");
            OnLevelUp?.Invoke(Level);
        }
        OnXPChanged?.Invoke(CurrentXP, XPToNextLevel, Level);
    }

    // ---------- Status Game ----------
    void SetState(GameState newState)
    {
        State = newState;
        Time.timeScale = newState == GameState.Playing ? 1f : 0f;

        bool lockCursor = newState == GameState.Playing;
        Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !lockCursor;

        OnStateChanged?.Invoke(newState);
    }

    public void Pause() { if (State == GameState.Playing) SetState(GameState.Paused); }
    public void Resume() { if (State == GameState.Paused) SetState(GameState.Playing); }

    public void GameOver()
    {
        if (State == GameState.GameOver || State == GameState.Victory) return;
        SetState(GameState.GameOver);
    }

    public void Victory()
    {
        if (State == GameState.GameOver || State == GameState.Victory) return;
        SetState(GameState.Victory);
    }

    // ---------- Pindah Scene ----------
    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
