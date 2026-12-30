using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UIManager menampilkan semua data ke layar:
/// Health bar, Energy bar, XP bar, Level, Koin, Ikan, Misi,
/// teks petunjuk (prompt E), notifikasi, panel Game Over & Victory.
/// Pasang di objek Canvas.
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Referensi Pemain (otomatis jika kosong)")]
    public CatHealth playerHealth;
    public CatEnergy playerEnergy;

    [Header("HUD - Bar")]
    public Slider healthBar;
    public TMP_Text healthText;
    public Slider energyBar;
    public TMP_Text energyText;
    public Slider xpBar;
    public TMP_Text levelText;

    [Header("HUD - Counter")]
    public TMP_Text coinText;
    public TMP_Text fishText;

    [Header("Mission Tracker")]
    public TMP_Text missionTitleText;
    public TMP_Text missionDescText;
    public TMP_Text missionProgressText;

    [Header("Prompt & Notifikasi")]
    public GameObject promptPanel;
    public TMP_Text promptText;
    public TMP_Text notificationText;
    public float notificationDuration = 2.5f;

    [Header("Panel")]
    public GameObject hudPanel;
    public GameObject gameOverPanel;
    public TMP_Text gameOverStatsText;
    public GameObject victoryPanel;
    public TMP_Text victoryStatsText;

    GameManager gm;
    MissionManager missionManager;
    Coroutine notificationRoutine;
    string lastPrompt;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    void Start()
    {
        gm = GameManager.Instance;
        missionManager = MissionManager.Instance;

        if (gm != null)
        {
            if (playerHealth == null) playerHealth = gm.playerHealth;
            if (playerEnergy == null) playerEnergy = gm.playerEnergy;
            gm.OnCoinsChanged += UpdateCoins;
            gm.OnFishChanged += UpdateFish;
            gm.OnXPChanged += UpdateXP;
            gm.OnStateChanged += HandleStateChanged;
        }
        if (playerHealth != null) playerHealth.OnHealthChanged += UpdateHealth;
        if (playerEnergy != null) playerEnergy.OnEnergyChanged += UpdateEnergy;
        if (missionManager != null) missionManager.OnMissionUpdated += UpdateMission;

        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (notificationText != null) notificationText.text = "";
        ShowPrompt(null);

        RefreshAll();
    }

    void OnDestroy()
    {
        if (gm != null)
        {
            gm.OnCoinsChanged -= UpdateCoins;
            gm.OnFishChanged -= UpdateFish;
            gm.OnXPChanged -= UpdateXP;
            gm.OnStateChanged -= HandleStateChanged;
        }
        if (playerHealth != null) playerHealth.OnHealthChanged -= UpdateHealth;
        if (playerEnergy != null) playerEnergy.OnEnergyChanged -= UpdateEnergy;
        if (missionManager != null) missionManager.OnMissionUpdated -= UpdateMission;
        if (Instance == this) Instance = null;
    }

    void RefreshAll()
    {
        if (gm != null)
        {
            UpdateCoins(gm.Coins);
            UpdateFish(gm.Fish);
            UpdateXP(gm.CurrentXP, gm.XPToNextLevel, gm.Level);
        }
        if (playerHealth != null) UpdateHealth(playerHealth.CurrentHealth, playerHealth.maxHealth);
        if (playerEnergy != null) UpdateEnergy(playerEnergy.CurrentEnergy, playerEnergy.maxEnergy);
        if (missionManager != null) UpdateMission(missionManager.CurrentMission);
    }

    // ---------- Update tampilan ----------
    static void SetBar(Slider bar, float current, float max)
    {
        if (bar == null) return;
        bar.maxValue = Mathf.Max(1f, max);
        bar.value = current;
    }

    void UpdateHealth(float current, float max)
    {
        SetBar(healthBar, current, max);
        if (healthText != null) healthText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
    }

    void UpdateEnergy(float current, float max)
    {
        SetBar(energyBar, current, max);
        if (energyText != null) energyText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
    }

    void UpdateXP(int xp, int needed, int level)
    {
        SetBar(xpBar, xp, needed);
        if (levelText != null) levelText.text = $"Level {level}   (XP {xp}/{needed})";
    }

    void UpdateCoins(int coins) { if (coinText != null) coinText.text = $"Koin: {coins}"; }
    void UpdateFish(int fish) { if (fishText != null) fishText.text = $"Ikan: {fish}"; }

    void UpdateMission(Mission m)
    {
        if (m == null)
        {
            if (missionTitleText != null) missionTitleText.text = "Semua misi selesai!";
            if (missionDescText != null) missionDescText.text = "Kamu adalah kucing petualang hebat!";
            if (missionProgressText != null) missionProgressText.text = "";
            return;
        }
        if (missionTitleText != null) missionTitleText.text = m.title;
        if (missionDescText != null) missionDescText.text = m.description;
        if (missionProgressText != null) missionProgressText.text = $"Progres: {m.progress} / {m.targetAmount}";
    }

    // ---------- Prompt & Notifikasi ----------
    public void ShowPrompt(string text)
    {
        bool show = !string.IsNullOrEmpty(text);
        if (promptPanel != null && promptPanel.activeSelf != show) promptPanel.SetActive(show);
        if (show && promptText != null && text != lastPrompt) promptText.text = text;
        lastPrompt = text;
    }

    public void ShowNotification(string message)
    {
        if (notificationText == null) return;
        if (notificationRoutine != null) StopCoroutine(notificationRoutine);
        notificationRoutine = StartCoroutine(NotificationRoutine(message));
    }

    IEnumerator NotificationRoutine(string message)
    {
        notificationText.text = message;
        yield return new WaitForSecondsRealtime(notificationDuration);
        notificationText.text = "";
    }

    // ---------- Game Over / Victory ----------
    void HandleStateChanged(GameState state)
    {
        if (state != GameState.Playing) ShowPrompt(null);

        if (gameOverPanel != null) gameOverPanel.SetActive(state == GameState.GameOver);
        if (victoryPanel != null) victoryPanel.SetActive(state == GameState.Victory);
        if (hudPanel != null) hudPanel.SetActive(state == GameState.Playing || state == GameState.Paused);

        if (gm == null) return;
        string stats = $"Koin: {gm.Coins}\nIkan: {gm.Fish}\nLevel: {gm.Level}\nWaktu: {FormatTime(gm.PlayTime)}";
        if (state == GameState.GameOver && gameOverStatsText != null) gameOverStatsText.text = stats;
        if (state == GameState.Victory && victoryStatsText != null) victoryStatsText.text = stats;
    }

    static string FormatTime(float seconds)
    {
        int m = Mathf.FloorToInt(seconds / 60f);
        int s = Mathf.FloorToInt(seconds % 60f);
        return $"{m:00}:{s:00}";
    }

    // ---------- Tombol (hubungkan ke OnClick di Inspector) ----------
    public void OnRestartButton() { if (GameManager.Instance != null) GameManager.Instance.RestartGame(); }
    public void OnMainMenuButton() { if (GameManager.Instance != null) GameManager.Instance.LoadMainMenu(); }
    public void OnQuitButton() { if (GameManager.Instance != null) GameManager.Instance.QuitGame(); }
}
