using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum MissionType { CollectFish, CollectCoins, EatFood, ReachLevel }

/// <summary>Data satu misi. Bisa diatur langsung di Inspector.</summary>
[Serializable]
public class Mission
{
    public string title = "Misi Baru";
    [TextArea(2, 4)] public string description = "Deskripsi misi";
    public MissionType type = MissionType.CollectFish;
    public int targetAmount = 1;

    [Header("Hadiah")]
    public int rewardCoins = 10;
    public int rewardXP = 20;

    [Header("Buka Area Baru (opsional)")]
    public AreaGate[] gatesToUnlock;
    public GameObject[] objectsToActivate;
    public GameObject[] objectsToDeactivate;

    [HideInInspector] public int progress;
    [HideInInspector] public bool completed;
}

/// <summary>
/// Mengatur misi secara berurutan. Jika semua misi selesai -> Victory.
/// Script lain melapor lewat MissionManager.Instance.ReportProgress(...).
/// </summary>
public class MissionManager : MonoBehaviour
{
    public static MissionManager Instance { get; private set; }

    public List<Mission> missions = new List<Mission>();
    public bool victoryWhenAllComplete = true;
    public float victoryDelay = 1.5f;

    public int CurrentIndex { get; private set; }
    public Mission CurrentMission =>
        (CurrentIndex >= 0 && CurrentIndex < missions.Count) ? missions[CurrentIndex] : null;

    /// <summary>Dipanggil setiap misi berubah. Parameter null = semua misi selesai.</summary>
    public event Action<Mission> OnMissionUpdated;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;

        foreach (Mission m in missions)
        {
            m.progress = 0;
            m.completed = false;
        }
        CurrentIndex = 0;
    }

    void Start()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnLevelUp += HandleLevelUp;
        CheckLevelMission();
        OnMissionUpdated?.Invoke(CurrentMission);
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnLevelUp -= HandleLevelUp;
        if (Instance == this) Instance = null;
    }

    public void ReportProgress(MissionType type, int amount)
    {
        Mission m = CurrentMission;
        if (m == null || m.completed || m.type != type || type == MissionType.ReachLevel) return;

        m.progress = Mathf.Min(m.progress + amount, m.targetAmount);
        OnMissionUpdated?.Invoke(m);
        if (m.progress >= m.targetAmount) CompleteMission(m);
    }

    void HandleLevelUp(int level) => CheckLevelMission();

    void CheckLevelMission()
    {
        Mission m = CurrentMission;
        if (m == null || m.completed || m.type != MissionType.ReachLevel || GameManager.Instance == null) return;

        m.progress = Mathf.Min(GameManager.Instance.Level, m.targetAmount);
        OnMissionUpdated?.Invoke(m);
        if (m.progress >= m.targetAmount) CompleteMission(m);
    }

    void CompleteMission(Mission m)
    {
        m.completed = true;
        CurrentIndex++;

        if (UIManager.Instance != null) UIManager.Instance.ShowNotification($"Misi selesai: {m.title}!");

        // Buka area / objek baru
        if (m.gatesToUnlock != null)
            foreach (AreaGate g in m.gatesToUnlock) if (g != null) g.Unlock();
        if (m.objectsToActivate != null)
            foreach (GameObject go in m.objectsToActivate) if (go != null) go.SetActive(true);
        if (m.objectsToDeactivate != null)
            foreach (GameObject go in m.objectsToDeactivate) if (go != null) go.SetActive(false);

        // Hadiah (AddXP bisa memicu level up)
        if (GameManager.Instance != null)
        {
            if (m.rewardCoins > 0) GameManager.Instance.AddCoins(m.rewardCoins);
            if (m.rewardXP > 0) GameManager.Instance.AddXP(m.rewardXP);
        }

        if (CurrentMission == null)
        {
            OnMissionUpdated?.Invoke(null);
            if (victoryWhenAllComplete) StartCoroutine(VictoryRoutine());
        }
        else
        {
            OnMissionUpdated?.Invoke(CurrentMission);
            CheckLevelMission();
        }
    }

    IEnumerator VictoryRoutine()
    {
        yield return new WaitForSeconds(victoryDelay);
        if (GameManager.Instance != null) GameManager.Instance.Victory();
    }
}
