using UnityEngine;

/// <summary>
/// Tempat makan kucing (bisa dipakai berulang kali, terisi lagi setelah beberapa detik).
/// Tekan E di dekatnya untuk makan. Dipakai untuk misi "Cari makanan".
/// </summary>
public class FoodBowl : MonoBehaviour, IInteractable
{
    public float healAmount = 40f;
    public float energyAmount = 40f;
    public int xpReward = 15;
    public float refillTime = 20f;

    [Tooltip("Objek makanan di dalam mangkuk (disembunyikan saat kosong)")]
    public GameObject foodVisual;
    public AudioClip eatSound;

    float refillTimer;
    public bool HasFood => refillTimer <= 0f;

    void Update()
    {
        if (refillTimer > 0f)
        {
            refillTimer -= Time.deltaTime;
            if (refillTimer <= 0f && foodVisual != null) foodVisual.SetActive(true);
        }
    }

    public string GetPrompt()
    {
        return HasFood
            ? "Tekan [E] untuk makan dari mangkuk"
            : $"Mangkuk kosong. Terisi lagi dalam {Mathf.CeilToInt(refillTimer)} detik";
    }

    public void Interact(CatController cat)
    {
        if (!HasFood) return;

        if (cat.Health != null) cat.Health.Heal(healAmount);
        if (cat.Energy != null) cat.Energy.Restore(energyAmount);
        cat.StartEating();

        if (GameManager.Instance != null) GameManager.Instance.AddXP(xpReward);
        if (MissionManager.Instance != null) MissionManager.Instance.ReportProgress(MissionType.EatFood, 1);
        if (UIManager.Instance != null) UIManager.Instance.ShowNotification($"Kenyang! +{xpReward} XP");
        if (eatSound != null) AudioSource.PlayClipAtPoint(eatSound, transform.position);

        refillTimer = refillTime;
        if (foodVisual != null) foodVisual.SetActive(false);
    }
}
