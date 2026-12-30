using UnityEngine;

/// <summary>
/// Area berbahaya (genangan air, duri, dll). Mengurangi darah kucing saat berada di dalamnya.
/// Pasang pada objek yang memiliki Collider (sebaiknya Is Trigger = true).
/// </summary>
[RequireComponent(typeof(Collider))]
public class DamageZone : MonoBehaviour
{
    public float damage = 10f;
    public string message = "Aduh! Kucing tidak suka air!";

    Collider zone;
    CatHealth player;

    void Start()
    {
        zone = GetComponent<Collider>();
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.GetComponent<CatHealth>();
    }

    void Update()
    {
        if (player == null || zone == null) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

        Bounds b = zone.bounds;
        b.Expand(new Vector3(0f, 2f, 0f)); // area dicek sedikit lebih tinggi
        if (b.Contains(player.transform.position))
        {
            float before = player.CurrentHealth;
            player.TakeDamage(damage);
            if (player.CurrentHealth < before && UIManager.Instance != null)
                UIManager.Instance.ShowNotification(message);
        }
    }
}
