using System;
using UnityEngine;

/// <summary>
/// Darah (Health) kucing.
/// - Berkurang pelan karena lapar (harus mencari makanan).
/// - Berkurang lebih cepat jika energi habis.
/// - Berkurang saat terkena DamageZone atau jatuh dari map.
/// - Jika 0 -> GameManager.GameOver().
/// </summary>
public class CatHealth : MonoBehaviour
{
    [Header("Darah")]
    public float maxHealth = 100f;

    [Header("Lapar & Kelelahan")]
    [Tooltip("Darah berkurang per detik karena lapar")]
    public float hungerDamagePerSecond = 0.35f;
    [Tooltip("Tambahan pengurangan darah per detik jika energi 0")]
    public float exhaustedDamagePerSecond = 2f;

    [Header("Lainnya")]
    public float invincibleTime = 1f;
    [Tooltip("Jika posisi Y kucing di bawah nilai ini, kucing dianggap jatuh")]
    public float fallDeathY = -20f;

    public float CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }

    public event Action<float, float> OnHealthChanged; // (sekarang, maksimal)
    public event Action OnDamaged;

    CatEnergy energy;
    float invincibleTimer;

    void Awake()
    {
        CurrentHealth = maxHealth;
        energy = GetComponent<CatEnergy>();
    }

    void Update()
    {
        if (IsDead) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

        if (invincibleTimer > 0f) invincibleTimer -= Time.deltaTime;

        float drain = hungerDamagePerSecond;
        if (energy != null && energy.CurrentEnergy <= 0.01f) drain += exhaustedDamagePerSecond;
        if (drain > 0f) ChangeHealth(-drain * Time.deltaTime);

        if (transform.position.y < fallDeathY) Die();
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f || invincibleTimer > 0f) return;
        invincibleTimer = invincibleTime;
        ChangeHealth(-amount);
        OnDamaged?.Invoke();
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;
        ChangeHealth(amount);
    }

    /// <summary>Dipanggil GameManager saat naik level.</summary>
    public void IncreaseMax(float amount)
    {
        maxHealth += amount;
        CurrentHealth = maxHealth;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    void ChangeHealth(float delta)
    {
        CurrentHealth = Mathf.Clamp(CurrentHealth + delta, 0f, maxHealth);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        if (CurrentHealth <= 0f) Die();
    }

    void Die()
    {
        if (IsDead) return;
        IsDead = true;
        CurrentHealth = 0f;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        if (GameManager.Instance != null) GameManager.Instance.GameOver();
    }
}
