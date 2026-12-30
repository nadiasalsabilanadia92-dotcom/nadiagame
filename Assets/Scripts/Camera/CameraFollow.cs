using UnityEngine;

/// <summary>
/// Kamera orang ketiga sederhana yang mengikuti kucing.
/// - Mouse = memutar kamera, Scroll = zoom.
/// - Kamera maju otomatis jika terhalang tembok.
/// Pasang di "Main Camera". Jika kamu memakai Cinemachine, matikan script ini.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public Vector3 targetOffset = new Vector3(0f, 0.6f, 0f);

    [Header("Jarak & Zoom")]
    public float distance = 4f;
    public float minDistance = 1.5f;
    public float maxDistance = 8f;
    public float zoomSpeed = 4f;

    [Header("Rotasi Mouse")]
    public float mouseSensitivity = 3f;
    public bool invertY = false;
    public float minPitch = -20f;
    public float maxPitch = 60f;

    [Header("Kehalusan & Tabrakan")]
    public float followSmooth = 12f;
    public float collisionRadius = 0.25f;
    public LayerMask collisionMask = ~0;

    float yaw;
    float pitch = 20f;
    float currentDistance;
    Vector3 smoothFocus;

    void Start()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }

        // Sensitivitas dari menu Settings (MainMenu.cs)
        mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", mouseSensitivity);

        yaw = target != null ? target.eulerAngles.y : transform.eulerAngles.y;
        currentDistance = distance;
        if (target != null) smoothFocus = target.position + targetOffset;
    }

    void LateUpdate()
    {
        if (target == null) return;

        bool playing = GameManager.Instance == null || GameManager.Instance.IsPlaying;
        if (playing)
        {
            yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
            pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity * (invertY ? -1f : 1f);
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            distance -= Input.GetAxis("Mouse ScrollWheel") * zoomSpeed;
            distance = Mathf.Clamp(distance, minDistance, maxDistance);
        }

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        smoothFocus = Vector3.Lerp(smoothFocus, target.position + targetOffset, followSmooth * Time.deltaTime);
        Vector3 direction = rotation * Vector3.back;

        // Cek apakah ada tembok di antara kucing dan kamera
        float wanted = distance;
        RaycastHit[] hits = Physics.SphereCastAll(smoothFocus, collisionRadius, direction, distance,
            collisionMask, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            if (hit.transform.IsChildOf(target)) continue;   // abaikan tubuh kucing
            if (hit.distance > 0f && hit.distance < wanted) wanted = Mathf.Max(0.3f, hit.distance);
        }

        if (wanted < currentDistance) currentDistance = wanted;   // langsung maju jika terhalang
        else currentDistance = Mathf.Lerp(currentDistance, wanted, 5f * Time.deltaTime);

        transform.position = smoothFocus + direction * currentDistance;
        transform.rotation = rotation;
    }

    public void SetSensitivity(float value) => mouseSensitivity = value;
}
