using System;
using UnityEngine;

/// <summary>
/// Energi (stamina) kucing.
/// - Dipakai saat lari dan lompat.
/// - Pulih otomatis saat tidak dipakai, jauh lebih cepat saat tidur (Z).
/// - Bertambah saat makan ikan / makan dari mangkuk.
/// </summary>
public class CatEnergy : MonoBehaviour
{
    public float maxEnergy = 100f;
    public float regenPerSecond = 8f;
    public float sleepRegenPerSecond = 30f;
    [Tooltip("Jeda (detik) sebelum energi mulai pulih setelah dipakai")]
    public float regenDelay = 1f;

    public float CurrentEnergy { get; private set; }
    public event Action<float, float> OnEnergyChanged; // (sekarang, maksimal)

    CatController cat;
    float regenTimer;

    void Awake()
    {
        CurrentEnergy = maxEnergy;
        cat = GetComponent<CatController>();
    }

    void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

        if (regenTimer > 0f)
        {
            regenTimer -= Time.deltaTime;
            return;
        }

        if (CurrentEnergy < maxEnergy)
        {
            float rate = (cat != null && cat.IsSleeping) ? sleepRegenPerSecond : regenPerSecond;
            SetEnergy(CurrentEnergy + rate * Time.deltaTime);
        }
    }

    public bool HasEnergy(float amount) => CurrentEnergy >= amount;

    /// <summary>Pakai energi jika cukup. Mengembalikan true jika berhasil.</summary>
    public bool TryUse(float amount)
    {
        if (CurrentEnergy < amount) return false;
        Drain(amount);
        return true;
    }

    public void Drain(float amount)
    {
        if (amount <= 0f) return;
        regenTimer = regenDelay;
        SetEnergy(CurrentEnergy - amount);
    }

    public void Restore(float amount)
    {
        if (amount <= 0f) return;
        SetEnergy(CurrentEnergy + amount);
    }

    public void IncreaseMax(float amount)
    {
        maxEnergy += amount;
        SetEnergy(maxEnergy);
    }

    void SetEnergy(float value)
    {
        CurrentEnergy = Mathf.Clamp(value, 0f, maxEnergy);
        OnEnergyChanged?.Invoke(CurrentEnergy, maxEnergy);
    }
}
