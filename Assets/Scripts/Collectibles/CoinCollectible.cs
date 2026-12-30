using UnityEngine;

/// <summary>
/// Koin yang otomatis terambil saat kucing mendekat (dengan efek magnet).
/// Tidak perlu Rigidbody: jarak dicek setiap frame, jadi pasti terambil.
/// </summary>
public class CoinCollectible : MonoBehaviour
{
    [Header("Hadiah")]
    public int coinValue = 1;
    public int xpReward = 5;

    [Header("Pengambilan")]
    public float pickupRadius = 0.8f;
    public float magnetRadius = 2.5f;
    public float magnetSpeed = 8f;

    [Header("Animasi")]
    public float rotateSpeed = 180f;
    public float bobHeight = 0.1f;
    public float bobSpeed = 3f;

    [Header("Efek (opsional)")]
    public AudioClip collectSound;
    public GameObject collectEffect;

    Transform player;
    Vector3 startPos;
    bool collected;
    bool magnetActive;

    void Start()
    {
        startPos = transform.position;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    void Update()
    {
        if (collected) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);

        if (player != null)
        {
            Vector3 target = player.position + Vector3.up * 0.4f;
            float dist = Vector3.Distance(transform.position, target);

            if (dist <= pickupRadius) { Collect(); return; }
            if (dist <= magnetRadius) magnetActive = true;
            if (magnetActive)
            {
                transform.position = Vector3.MoveTowards(transform.position, target, magnetSpeed * Time.deltaTime);
                return;
            }
        }

        transform.position = startPos + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobHeight;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!collected && other.CompareTag("Player")) Collect();
    }

    void Collect()
    {
        collected = true;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddCoins(coinValue);
            GameManager.Instance.AddXP(xpReward);
        }
        if (MissionManager.Instance != null)
            MissionManager.Instance.ReportProgress(MissionType.CollectCoins, coinValue);

        if (collectSound != null) AudioSource.PlayClipAtPoint(collectSound, transform.position);
        if (collectEffect != null) Instantiate(collectEffect, transform.position, Quaternion.identity);

        Destroy(gameObject);
    }
}
