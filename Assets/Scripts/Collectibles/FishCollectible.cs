using UnityEngine;

/// <summary>
/// Ikan yang bisa dimakan kucing dengan menekan E.
/// Memberi: +1 ikan, darah, energi, XP, dan progres misi.
/// GameObject ikan wajib memiliki Collider (boleh Is Trigger).
/// </summary>
public class FishCollectible : MonoBehaviour, IInteractable
{
    [Header("Hadiah")]
    public int fishValue = 1;
    public float healAmount = 10f;
    public float energyAmount = 20f;
    public int xpReward = 10;

    [Header("Animasi Melayang")]
    public float rotateSpeed = 90f;
    public float bobHeight = 0.15f;
    public float bobSpeed = 2f;

    [Header("Efek (opsional)")]
    public AudioClip eatSound;
    public GameObject eatEffect;

    Vector3 startPos;
    bool collected;

    void Start() => startPos = transform.position;

    void Update()
    {
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
        transform.position = startPos + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobHeight;
    }

    public string GetPrompt() => "Tekan [E] untuk makan ikan";

    public void Interact(CatController cat)
    {
        if (collected) return;
        collected = true;

        if (cat.Health != null) cat.Health.Heal(healAmount);
        if (cat.Energy != null) cat.Energy.Restore(energyAmount);
        cat.StartEating();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddFish(fishValue);
            GameManager.Instance.AddXP(xpReward);
        }
        if (MissionManager.Instance != null)
            MissionManager.Instance.ReportProgress(MissionType.CollectFish, fishValue);
        if (UIManager.Instance != null)
            UIManager.Instance.ShowNotification($"Nyam! +{fishValue} Ikan  +{xpReward} XP");

        if (eatSound != null) AudioSource.PlayClipAtPoint(eatSound, transform.position);
        if (eatEffect != null) Instantiate(eatEffect, transform.position, Quaternion.identity);

        Destroy(gameObject);
    }
}
