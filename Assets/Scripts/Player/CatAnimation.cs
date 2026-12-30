using UnityEngine;

/// <summary>
/// CatAnimation mengirim status kucing ke Animator Controller.
/// Parameter Animator yang dipakai:
///   Speed (Float), IsGrounded (Bool), IsSitting (Bool), IsSleeping (Bool),
///   Jump (Trigger), Eat (Trigger)
/// Jika belum ada Animator (masih memakai kucing kotak-kotak/primitive),
/// script ini membuat animasi sederhana secara prosedural (goyang, napas, duduk, tidur).
/// </summary>
[RequireComponent(typeof(CatController))]
public class CatAnimation : MonoBehaviour
{
    [Header("Animator (opsional, otomatis dicari di child)")]
    public Animator animator;
    public float speedDampTime = 0.1f;

    [Header("Animasi Prosedural (dipakai jika belum ada Animator)")]
    public bool useProceduralAnimation = true;
    [Tooltip("Model visual kucing (child bernama CatModel)")]
    public Transform proceduralModel;
    public float smoothing = 12f;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    static readonly int IsSittingHash = Animator.StringToHash("IsSitting");
    static readonly int IsSleepingHash = Animator.StringToHash("IsSleeping");
    static readonly int JumpHash = Animator.StringToHash("Jump");
    static readonly int EatHash = Animator.StringToHash("Eat");

    CatController cat;
    bool animatorReady;
    bool hasSpeed, hasGrounded, hasSitting, hasSleeping, hasJump, hasEat;

    Vector3 baseLocalPos, baseLocalScale;
    Quaternion baseLocalRot;
    float jumpTimer;

    void Awake()
    {
        cat = GetComponent<CatController>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        CacheParameters();

        if (proceduralModel == null) proceduralModel = transform.Find("CatModel");
        if (proceduralModel != null)
        {
            baseLocalPos = proceduralModel.localPosition;
            baseLocalScale = proceduralModel.localScale;
            baseLocalRot = proceduralModel.localRotation;
        }
    }

    void CacheParameters()
    {
        animatorReady = animator != null && animator.runtimeAnimatorController != null;
        if (!animatorReady) return;

        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.nameHash == SpeedHash) hasSpeed = true;
            else if (p.nameHash == IsGroundedHash) hasGrounded = true;
            else if (p.nameHash == IsSittingHash) hasSitting = true;
            else if (p.nameHash == IsSleepingHash) hasSleeping = true;
            else if (p.nameHash == JumpHash) hasJump = true;
            else if (p.nameHash == EatHash) hasEat = true;
        }
    }

    void Update()
    {
        if (animatorReady)
        {
            if (hasSpeed) animator.SetFloat(SpeedHash, cat.CurrentSpeed, speedDampTime, Time.deltaTime);
            if (hasGrounded) animator.SetBool(IsGroundedHash, cat.IsGrounded);
            if (hasSitting) animator.SetBool(IsSittingHash, cat.IsSitting);
            if (hasSleeping) animator.SetBool(IsSleepingHash, cat.IsSleeping);
        }
        else if (useProceduralAnimation && proceduralModel != null)
        {
            UpdateProcedural();
        }
    }

    public void PlayJump()
    {
        if (animatorReady && hasJump) animator.SetTrigger(JumpHash);
        jumpTimer = 0.35f;
    }

    public void PlayEat()
    {
        if (animatorReady && hasEat) animator.SetTrigger(EatHash);
    }

    // Animasi sederhana untuk kucing primitive (tanpa file animasi)
    void UpdateProcedural()
    {
        float t = Time.time;
        Vector3 pos = baseLocalPos;
        Vector3 scale = baseLocalScale;
        Quaternion rot = baseLocalRot;

        if (cat.IsSleeping)
        {
            scale = new Vector3(baseLocalScale.x * 1.1f, baseLocalScale.y * 0.6f, baseLocalScale.z);
            pos.y -= 0.05f;
            scale.y *= 1f + Mathf.Sin(t * 1.5f) * 0.03f;         // napas pelan
        }
        else if (cat.IsSitting)
        {
            rot = baseLocalRot * Quaternion.Euler(-20f, 0f, 0f);  // badan tegak, ekor di bawah
            pos.y += 0.03f;
        }
        else if (cat.IsEating)
        {
            rot = baseLocalRot * Quaternion.Euler(15f + Mathf.Sin(t * 14f) * 6f, 0f, 0f); // menunduk makan
        }
        else if (cat.CurrentSpeed > 0.1f)
        {
            float freq = cat.IsRunning ? 16f : 10f;
            pos.y += Mathf.Abs(Mathf.Sin(t * freq)) * (cat.IsRunning ? 0.08f : 0.05f);    // jalan/lari
            rot = baseLocalRot * Quaternion.Euler(0f, 0f, Mathf.Sin(t * freq) * 3f);
        }
        else
        {
            scale.y *= 1f + Mathf.Sin(t * 2f) * 0.02f;           // idle: napas
        }

        if (jumpTimer > 0f)
        {
            jumpTimer -= Time.deltaTime;
            scale = Vector3.Scale(scale, new Vector3(0.9f, 1.15f, 0.9f)); // efek melar saat lompat
        }

        float k = smoothing * Time.deltaTime;
        proceduralModel.localPosition = Vector3.Lerp(proceduralModel.localPosition, pos, k);
        proceduralModel.localScale = Vector3.Lerp(proceduralModel.localScale, scale, k);
        proceduralModel.localRotation = Quaternion.Slerp(proceduralModel.localRotation, rot, k);
    }
}
