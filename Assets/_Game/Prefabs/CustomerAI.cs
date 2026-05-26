// ============================================================
//  CustomerAI.cs
//  Waffle Wonder | Scripts/Gameplay/
//  Müşteri spawn, bekleme timer, animasyon tetikleyici.
//  GDD Bölüm 4.3 — Müşteri Tipleri ile uyumlu.
// ============================================================

using System;
using System.Collections;
using UnityEngine;

public class CustomerAI : MonoBehaviour
{
    // ─── Inspector ────────────────────────────────────────────────────────────
    [Header("Hareket")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float arriveThreshold = 0.05f;

    [Header("Animasyon")]
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;

    // ─── Animator Hash ────────────────────────────────────────────────────────
    private static readonly int AnimWalk    = Animator.StringToHash("Walk");
    private static readonly int AnimHappy   = Animator.StringToHash("Happy");
    private static readonly int AnimAngry   = Animator.StringToHash("Angry");
    private static readonly int AnimLeave   = Animator.StringToHash("Leave");
    private static readonly int AnimIdle    = Animator.StringToHash("Idle");

    // ─── Data ─────────────────────────────────────────────────────────────────
    public CustomerData Data   { get; private set; }
    public RecipeData   Recipe { get; private set; }
    public int          Hearts { get; private set; }

    // ─── State ────────────────────────────────────────────────────────────────
    private float      _patienceLeft;
    private bool       _waiting;
    private bool       _served;
    private Vector3    _targetPosition;
    private bool       _moving;
    private OrderCardUI _orderCard;

    // ─── Events ───────────────────────────────────────────────────────────────
    /// <summary>Sabır dolduğunda OrderManager'a bildirir.</summary>
    public event Action<CustomerAI> OnPatience;

    // ─── Başlatma ─────────────────────────────────────────────────────────────
    public void Initialize(CustomerData data, RecipeData recipe, LevelData level)
    {
        Data   = data;
        Recipe = recipe;
        Hearts = data.startingHearts;

        _patienceLeft = data.patienceSeconds;
        _served       = false;
        _waiting      = false;

        // Görsel
        if (spriteRenderer != null && data.idleSprite != null)
            spriteRenderer.sprite = data.idleSprite;

        if (animator != null && data.animatorController != null)
            animator.runtimeAnimatorController = data.animatorController;
    }

    public void AssignOrderCard(OrderCardUI card)
    {
        _orderCard = card;
    }

    // ─── Hareket ──────────────────────────────────────────────────────────────
    public void MoveTo(Vector3 target)
    {
        _targetPosition = target;
        _moving = true;
        animator?.SetBool(AnimWalk, true);
    }

    private void Update()
    {
        HandleMovement();
        if (_waiting && !_served) HandlePatience();
    }

    private void HandleMovement()
    {
        if (!_moving) return;

        transform.position = Vector3.MoveTowards(
            transform.position,
            _targetPosition,
            moveSpeed * Time.deltaTime
        );

        if (Vector3.Distance(transform.position, _targetPosition) < arriveThreshold)
        {
            transform.position = _targetPosition;
            _moving  = false;
            _waiting = true;
            animator?.SetBool(AnimWalk, false);
            animator?.SetTrigger(AnimIdle);
        }
    }

    // ─── Sabır Sayacı ─────────────────────────────────────────────────────────
    private void HandlePatience()
    {
        _patienceLeft -= Time.deltaTime;
        float normalizedPatience = Mathf.Clamp01(_patienceLeft / Data.patienceSeconds);

        // Sipariş kartı çubuğunu güncelle
        _orderCard?.UpdatePatienceBar(normalizedPatience);

        // Sabırsız animasyon eşiği — %30 kala kızgın yüz
        if (normalizedPatience < 0.3f)
        {
            if (spriteRenderer != null && Data.angrySprite != null)
                spriteRenderer.sprite = Data.angrySprite;
        }

        if (_patienceLeft <= 0f)
        {
            _waiting = false;
            OnPatience?.Invoke(this);
            Leave();
        }
    }

    // ─── Servis Tepkisi ───────────────────────────────────────────────────────
    /// <summary>
    /// OrderManager tarafından, servis başarılı veya başarısız olduğunda çağrılır.
    /// </summary>
    public void ReactToServe(bool correct)
    {
        _served  = true;
        _waiting = false;

        if (correct)
        {
            if (spriteRenderer != null && Data.happySprite != null)
                spriteRenderer.sprite = Data.happySprite;
            animator?.SetTrigger(AnimHappy);
        }
        else
        {
            if (spriteRenderer != null && Data.angrySprite != null)
                spriteRenderer.sprite = Data.angrySprite;
            animator?.SetTrigger(AnimAngry);
        }

        _orderCard?.PlayCompleteAnimation(correct);
        StartCoroutine(LeaveAfterDelay(1.2f));
    }

    // ─── Ayrılış ──────────────────────────────────────────────────────────────
    public void Leave()
    {
        _waiting = false;
        animator?.SetTrigger(AnimLeave);
        _orderCard?.Hide();
        StartCoroutine(LeaveAndDestroy());
    }

    private IEnumerator LeaveAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        Leave();
    }

    private IEnumerator LeaveAndDestroy()
    {
        // Sahne dışına yürü
        Vector3 exitPos = transform.position + Vector3.right * 12f;
        _moving = true;
        _targetPosition = exitPos;
        animator?.SetBool(AnimWalk, true);

        yield return new WaitUntil(() => !_moving);
        Destroy(gameObject);
    }

    // ─── Kalp Kaybı ───────────────────────────────────────────────────────────
    /// <summary>
    /// Yanlış malzeme gibi müşteri bazlı kalp kaybında çağrılır.
    /// </summary>
    public void LoseHeart(int amount = 1)
    {
        Hearts = Mathf.Max(0, Hearts - amount);
        _orderCard?.UpdateHearts(Hearts);
    }

    // ─── Erişim ───────────────────────────────────────────────────────────────
    public float PatienceNormalized =>
        Mathf.Clamp01(_patienceLeft / Data.patienceSeconds);

    public bool IsWaiting => _waiting;
    public bool IsServed  => _served;
}
