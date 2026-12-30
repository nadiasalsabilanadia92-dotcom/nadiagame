using System.Collections;
using UnityEngine;

/// <summary>
/// Interface untuk semua objek yang bisa dipakai kucing dengan tombol E
/// (contoh: ikan, mangkuk makanan). Script lain cukup "implements" interface ini.
/// </summary>
public interface IInteractable
{
    string GetPrompt();                 // Teks petunjuk, contoh: "Tekan [E] untuk makan ikan"
    void Interact(CatController cat);   // Dipanggil saat pemain menekan E
}

/// <summary>
/// CatController = otak pergerakan kucing.
/// WASD = gerak, Shift = lari, Space = lompat, E = makan/ambil,
/// C = duduk, Z = tidur. Memakai komponen CharacterController.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class CatController : MonoBehaviour
{
    [Header("Kecepatan Gerak")]
    public float walkSpeed = 2.5f;
    public float runSpeed = 5.5f;
    public float rotationSpeed = 12f;

    [Header("Lompat & Gravitasi")]
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("Pemakaian Energi")]
    public float runEnergyPerSecond = 12f;
    public float jumpEnergyCost = 8f;

    [Header("Tombol Tambahan")]
    public KeyCode interactKey = KeyCode.E;
    public KeyCode sitKey = KeyCode.C;
    public KeyCode sleepKey = KeyCode.Z;

    [Header("Interaksi (tombol E)")]
    public float interactRadius = 1.5f;
    public float eatDuration = 1.2f;

    [Header("Kamera (otomatis memakai Main Camera jika kosong)")]
    public Transform cameraTransform;

    // Status yang dibaca oleh script lain (CatAnimation, CatEnergy, dll)
    public float CurrentSpeed { get; private set; }
    public bool IsGrounded { get; private set; }
    public bool IsRunning { get; private set; }
    public bool IsSitting { get; private set; }
    public bool IsSleeping { get; private set; }
    public bool IsEating { get; private set; }
    public CatHealth Health { get; private set; }
    public CatEnergy Energy { get; private set; }

    CharacterController controller;
    CatAnimation catAnimation;
    Vector3 velocity;
    readonly Collider[] overlapBuffer = new Collider[16];

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        catAnimation = GetComponent<CatAnimation>();
        Health = GetComponent<CatHealth>();
        Energy = GetComponent<CatEnergy>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    void Update()
    {
        // Jangan bergerak saat pause / game over / victory
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
        if (Health != null && Health.IsDead) return;

        IsGrounded = controller.isGrounded;
        if (IsGrounded && velocity.y < 0f) velocity.y = -2f; // tetap menempel ke tanah

        // 1. Baca input WASD
        Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (input.sqrMagnitude > 1f) input.Normalize();
        bool hasInput = input.sqrMagnitude > 0.01f;

        // 2. Duduk & tidur
        HandleSitAndSleep(hasInput);
        bool canMove = !IsEating && !IsSitting && !IsSleeping;

        // 3. Arah gerak relatif terhadap kamera
        Vector3 moveDir = Vector3.zero;
        if (canMove && hasInput)
        {
            Vector3 camForward = Vector3.forward;
            Vector3 camRight = Vector3.right;
            if (cameraTransform != null)
            {
                camForward = cameraTransform.forward; camForward.y = 0f; camForward.Normalize();
                camRight = cameraTransform.right; camRight.y = 0f; camRight.Normalize();
            }
            moveDir = (camForward * input.y + camRight * input.x).normalized;

            Quaternion targetRot = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }

        // 4. Lari (Shift) memakai energi
        bool wantRun = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        IsRunning = canMove && hasInput && wantRun && (Energy == null || Energy.CurrentEnergy > 0.5f);
        if (IsRunning && Energy != null) Energy.Drain(runEnergyPerSecond * Time.deltaTime);

        float speed = IsRunning ? runSpeed : walkSpeed;
        Vector3 horizontal = moveDir * speed;
        CurrentSpeed = horizontal.magnitude;

        // 5. Lompat (Space)
        if (canMove && IsGrounded && Input.GetKeyDown(KeyCode.Space))
        {
            if (Energy == null || Energy.TryUse(jumpEnergyCost))
            {
                velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                if (catAnimation != null) catAnimation.PlayJump();
            }
            else if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowNotification("Energi habis! Tidur (Z) untuk istirahat");
            }
        }

        // 6. Gravitasi + gerakkan CharacterController
        velocity.y += gravity * Time.deltaTime;
        controller.Move((horizontal + Vector3.up * velocity.y) * Time.deltaTime);

        // 7. Interaksi dengan tombol E
        HandleInteraction(canMove);
    }

    void HandleSitAndSleep(bool hasInput)
    {
        // Bergerak otomatis membatalkan duduk/tidur
        if (hasInput && (IsSitting || IsSleeping))
        {
            IsSitting = false;
            IsSleeping = false;
        }

        if (IsEating || !IsGrounded) return;

        if (Input.GetKeyDown(sitKey))
        {
            IsSitting = !IsSitting;
            IsSleeping = false;
        }
        if (Input.GetKeyDown(sleepKey))
        {
            IsSleeping = !IsSleeping;
            IsSitting = false;
            if (IsSleeping && UIManager.Instance != null)
                UIManager.Instance.ShowNotification("Zzz... energi pulih lebih cepat");
        }
    }

    void HandleInteraction(bool canMove)
    {
        IInteractable target = canMove ? FindNearestInteractable() : null;

        if (UIManager.Instance != null)
            UIManager.Instance.ShowPrompt(target != null ? target.GetPrompt() : null);

        if (target != null && Input.GetKeyDown(interactKey))
            target.Interact(this);
    }

    IInteractable FindNearestInteractable()
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, interactRadius,
            overlapBuffer, ~0, QueryTriggerInteraction.Collide);

        IInteractable nearest = null;
        float nearestDist = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            IInteractable found = overlapBuffer[i].GetComponentInParent<IInteractable>();
            if (found == null) continue;
            if (found is Behaviour b && !b.isActiveAndEnabled) continue;

            float dist = Vector3.Distance(transform.position, ((Component)found).transform.position);
            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest = found;
            }
        }
        return nearest;
    }

    /// <summary>Dipanggil oleh FishCollectible / FoodBowl saat kucing makan.</summary>
    public void StartEating()
    {
        if (!IsEating) StartCoroutine(EatRoutine());
    }

    IEnumerator EatRoutine()
    {
        IsEating = true;
        IsSitting = false;
        IsSleeping = false;
        if (catAnimation != null) catAnimation.PlayEat();
        yield return new WaitForSeconds(eatDuration);
        IsEating = false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}
