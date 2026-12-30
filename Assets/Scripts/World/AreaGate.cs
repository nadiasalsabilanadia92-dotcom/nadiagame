using UnityEngine;

/// <summary>
/// Gerbang yang mengunci area baru (contoh: Desa).
/// Terbuka jika kucing mencapai level tertentu ATAU dibuka oleh MissionManager.
/// </summary>
public class AreaGate : MonoBehaviour
{
    public string areaName = "Desa";
    public bool unlockByLevel = true;
    public int requiredLevel = 3;

    [Tooltip("Objek penghalang yang akan dihilangkan saat terbuka")]
    public GameObject barrier;
    public float hintDistance = 4f;

    public bool IsUnlocked { get; private set; }

    Transform player;
    float hintCooldown;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnLevelUp += HandleLevelUp;
            HandleLevelUp(GameManager.Instance.Level);
        }
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnLevelUp -= HandleLevelUp;
    }

    void HandleLevelUp(int level)
    {
        if (unlockByLevel && level >= requiredLevel) Unlock();
    }

    public void Unlock()
    {
        if (IsUnlocked) return;
        IsUnlocked = true;
        if (barrier != null) barrier.SetActive(false);
        if (UIManager.Instance != null) UIManager.Instance.ShowNotification($"Area {areaName} terbuka!");
    }

    void Update()
    {
        if (IsUnlocked || player == null) return;

        hintCooldown -= Time.deltaTime;
        if (hintCooldown <= 0f && Vector3.Distance(player.position, transform.position) < hintDistance)
        {
            hintCooldown = 5f;
            string msg = unlockByLevel
                ? $"{areaName} terkunci! Selesaikan misi atau capai Level {requiredLevel}"
                : $"{areaName} terkunci! Selesaikan misi untuk membukanya";
            if (UIManager.Instance != null) UIManager.Instance.ShowNotification(msg);
        }
    }
}
